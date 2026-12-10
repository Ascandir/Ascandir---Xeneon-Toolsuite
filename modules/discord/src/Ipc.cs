// Discord Sidekick – Verbindung zur Discord-Desktop-App über deren lokale Schnittstelle (IPC, Named Pipe discord-ipc-N).
// Protokoll: je Nachricht 4 Byte Opcode + 4 Byte Länge (Little Endian) + JSON. Opcodes: 0 Handshake, 1 Frame, 2 Close, 3 Ping, 4 Pong.
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;

namespace DiscordSidekick
{
    public class RpcException : Exception
    {
        public int Code;
        public RpcException(int code, string msg) : base(msg) { Code = code; }
    }

    public class Ipc : IDisposable
    {
        NamedPipeClientStream pipe;
        Thread reader;
        readonly object writeLock = new object();
        readonly Dictionary<string, Pending> pending = new Dictionary<string, Pending>();
        volatile bool closed;
        long nonceCounter;

        class Pending { public ManualResetEvent Done = new ManualResetEvent(false); public Dictionary<string, object> Frame; }

        /// <summary>Discord meldet sich (READY). Daten: config, user.</summary>
        public event Action<Dictionary<string, object>> Ready;
        /// <summary>Abonniertes Ereignis: (evt, data).</summary>
        public event Action<string, Dictionary<string, object>> Dispatch;
        /// <summary>Verbindung beendet (Grund).</summary>
        public event Action<string> Closed;

        public bool IsOpen { get { return pipe != null && pipe.IsConnected && !closed; } }

        /// <summary>Verbindet mit der ersten erreichbaren Discord-Instanz. Liefert false, wenn Discord nicht läuft.</summary>
        public bool Connect(string clientId)
        {
            for (int i = 0; i < 10; i++)
            {
                var p = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut, PipeOptions.Asynchronous);
                try { p.Connect(300); }
                catch { p.Dispose(); continue; }
                pipe = p;
                break;
            }
            if (pipe == null) return false;
            closed = false;
            Write(0, Json.Write(new Dictionary<string, object> { { "v", 1 }, { "client_id", clientId } }));
            reader = new Thread(ReadLoop) { IsBackground = true, Name = "Discord-IPC" };
            reader.Start();
            return true;
        }

        void Write(int op, string json)
        {
            var body = Encoding.UTF8.GetBytes(json);
            var buf = new byte[8 + body.Length];
            BitConverter.GetBytes(op).CopyTo(buf, 0);
            BitConverter.GetBytes(body.Length).CopyTo(buf, 4);
            body.CopyTo(buf, 8);
            lock (writeLock)
            {
                pipe.Write(buf, 0, buf.Length);
                pipe.Flush();
            }
        }

        static bool ReadExact(Stream s, byte[] buf, int len)
        {
            int got = 0;
            while (got < len)
            {
                int n = s.Read(buf, got, len - got);
                if (n <= 0) return false;
                got += n;
            }
            return true;
        }

        void ReadLoop()
        {
            string reason = "Verbindung zu Discord getrennt";
            try
            {
                var head = new byte[8];
                while (!closed)
                {
                    if (!ReadExact(pipe, head, 8)) break;
                    int op = BitConverter.ToInt32(head, 0), len = BitConverter.ToInt32(head, 4);
                    if (len < 0 || len > 64 * 1024 * 1024) { reason = "Ungültige Daten von Discord"; break; }
                    var body = new byte[len];
                    if (!ReadExact(pipe, body, len)) break;
                    string text = Encoding.UTF8.GetString(body);
                    if (op == 3) { Write(4, text); continue; }       // Ping -> Pong
                    if (op == 2)
                    {
                        var c = Json.Parse(text);
                        reason = "Discord hat die Verbindung beendet: " + Json.S(c, "message") + " (" + Json.S(c, "code") + ")";
                        break;
                    }
                    if (op != 1) continue;
                    var frame = Json.Parse(text);
                    if (frame == null) continue;
                    HandleFrame(frame);
                }
            }
            catch (Exception e) { if (!closed) reason = "Verbindung zu Discord getrennt: " + e.Message; }
            bool wasClosed = closed;
            Close();
            lock (pending) { foreach (var p in pending.Values) p.Done.Set(); }
            if (!wasClosed) { var h = Closed; if (h != null) h(reason); }
        }

        void HandleFrame(Dictionary<string, object> frame)
        {
            string cmd = Json.S(frame, "cmd"), evt = Json.S(frame, "evt"), nonce = Json.S(frame, "nonce");
            var data = Json.O(frame, "data");
            if (cmd == "DISPATCH")
            {
                if (evt == "READY") { var r = Ready; if (r != null) ThreadPool.QueueUserWorkItem(_ => r(data)); return; }
                var d = Dispatch;
                if (d != null) { try { d(evt, data ?? new Dictionary<string, object>()); } catch { } }
                return;
            }
            if (nonce == null) return;
            Pending p;
            lock (pending) { if (pending.TryGetValue(nonce, out p)) pending.Remove(nonce); }
            if (p != null) { p.Frame = frame; p.Done.Set(); }
        }

        /// <summary>Befehl senden und auf die Antwort warten. Wirft RpcException bei Fehlern.</summary>
        public Dictionary<string, object> Call(string cmd, Dictionary<string, object> args = null, int timeoutMs = 8000, string evt = null)
        {
            if (!IsOpen) throw new RpcException(0, "Nicht mit Discord verbunden");
            string nonce = Interlocked.Increment(ref nonceCounter) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            var p = new Pending();
            lock (pending) pending[nonce] = p;
            var msg = new Dictionary<string, object> { { "cmd", cmd }, { "nonce", nonce }, { "args", args ?? new Dictionary<string, object>() } };
            if (evt != null) msg["evt"] = evt;
            try { Write(1, Json.Write(msg)); }
            catch (Exception e) { lock (pending) pending.Remove(nonce); throw new RpcException(0, e.Message); }
            if (!p.Done.WaitOne(timeoutMs))
            {
                lock (pending) pending.Remove(nonce);
                throw new RpcException(-1, cmd + ": keine Antwort von Discord");
            }
            if (p.Frame == null) throw new RpcException(0, "Verbindung zu Discord getrennt");
            var data = Json.O(p.Frame, "data");
            if (Json.S(p.Frame, "evt") == "ERROR")
            {
                int code; int.TryParse(Json.S(data, "code"), out code);
                throw new RpcException(code, Json.S(data, "message") ?? "Fehler");
            }
            return data;
        }

        public void Subscribe(string evt, Dictionary<string, object> args = null)
        {
            Call("SUBSCRIBE", args, 5000, evt);
        }

        public void Unsubscribe(string evt, Dictionary<string, object> args = null)
        {
            try { Call("UNSUBSCRIBE", args, 3000, evt); } catch { }
        }

        public void Close()
        {
            closed = true;
            try { if (pipe != null) pipe.Dispose(); } catch { }
        }

        public void Dispose() { Close(); }
    }
}
