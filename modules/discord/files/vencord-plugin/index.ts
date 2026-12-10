/*
 * Ascandir Sidekick – Vencord-Begleitplugin für die Ascandir Xeneon Toolsuite (Modul „Discord Sidekick“).
 * Schickt der Toolsuite, was Discord selbst über seine offizielle Schnittstelle nicht herausgibt:
 * Serverleiste mit Ordnern und Reihenfolge, Kanäle mit Kategorien (auch zugeklappte), Threads, Ungelesenes,
 * Erwähnungen, alle Sprachkanäle samt Beitrittszeit, Direktnachrichten. Führt Befehle aus dem Widget aus
 * (Nachricht senden, Kanal öffnen, Sprachkanal betreten).
 * SPDX-License-Identifier: GPL-3.0-or-later
 */

import { sendMessage } from "@utils/discord";
import definePlugin, { PluginNative } from "@utils/types";
import { findByPropsLazy, findStoreLazy } from "@webpack";
import {
    ActiveJoinedThreadsStore, ChannelStore, GuildChannelStore, GuildMemberStore, GuildReadStateStore, GuildScheduledEventStore,
    GuildStore, IconUtils, NavigationRouter, PrivateChannelSortStore, ReadStateStore, SelectedChannelStore, SelectedGuildStore,
    SortedGuildStore, UserGuildSettingsStore, UserStore, VoiceStateStore
} from "@webpack/common";

const Native = VencordNative.pluginHelpers.AscandirSidekick as PluginNative<typeof import("./native")>;

const CategoryCollapseStore = findStoreLazy("CategoryCollapseStore");
const SpeakingStore = findStoreLazy("SpeakingStore");
const VoiceActions = findByPropsLazy("selectVoiceChannel", "disconnect");

const VIEW_CHANNEL = 1n << 10n;
const CONNECT = 1n << 20n;

let timer: ReturnType<typeof setInterval> | undefined;
let quick: ReturnType<typeof setTimeout> | undefined;
let lastStructure = "", lastLive = "", lastSent = 0, lastStructureBuild = 0;
let needStructure = true;
let busy = false;
let speakingListener: (() => void) | undefined;

function safe<T>(fn: () => T, fallback: T): T {
    try { return fn(); } catch { return fallback; }
}

function avatarOf(user: any, size = 64): string {
    if (!user) return "";
    return safe(() => IconUtils.getUserAvatarURL(user, false, size, "png"), "") || "";
}

function displayName(guildId: string | null, user: any, userId: string): string {
    const nick = guildId ? safe(() => GuildMemberStore.getNick(guildId, userId), null) : null;
    return nick || user?.globalName || user?.global_name || user?.username || "?";
}

function kindOf(type: number): string | null {
    switch (type) {
        case 0: return "text";
        case 5: return "announce";
        case 15: case 16: return "forum";
        case 2: return "voice";
        case 13: return "stage";
        case 4: return "cat";
        case 10: case 11: case 12: return "thread";
        default: return null;
    }
}

function isLocked(ch: any, guildId: string): boolean {
    const ow = safe(() => ch.permissionOverwrites?.[guildId], null) as any;
    if (!ow) return false;
    const deny = typeof ow.deny === "bigint" ? ow.deny : BigInt(ow.deny ?? 0);
    const bit = ch.type === 2 || ch.type === 13 ? CONNECT : VIEW_CHANNEL;
    return (deny & bit) !== 0n || (deny & VIEW_CHANNEL) !== 0n;
}

function channelEntry(ch: any, guildId: string) {
    const kind = kindOf(ch.type);
    const e: any = { id: ch.id, name: ch.name ?? "", kind, parent: ch.parent_id ?? null };
    if (isLocked(ch, guildId)) e.locked = true;
    if (ch.nsfw) e.nsfw = true;
    if (kind === "cat") {
        if (safe(() => CategoryCollapseStore.isCollapsed(ch.id), false)) e.collapsed = true;
        if (safe(() => UserGuildSettingsStore.isChannelMuted(guildId, ch.id), false)) e.muted = true;
    } else {
        if (safe(() => UserGuildSettingsStore.isChannelMuted(guildId, ch.id), false)) e.muted = true;
        if (ch.userLimit) e.limit = ch.userLimit;
        if (ch.iconEmoji?.name && !ch.iconEmoji?.id) e.emoji = ch.iconEmoji.name;
    }
    return e;
}

/** Kanäle eines Servers in der Reihenfolge des Clients: erst ohne Kategorie, dann je Kategorie (Text vor Sprache), Threads unter ihrem Kanal. */
function guildChannels(guildId: string) {
    const all = safe(() => GuildChannelStore.getChannels(guildId), null) as any;
    if (!all) return [];
    const byCmp = (a: any, b: any) => a.comparator - b.comparator;
    const cats = [...(all[4] ?? [])].sort(byCmp).map((x: any) => x.channel).filter((c: any) => c && c.id !== "null");
    const selectable = [...(all.SELECTABLE ?? [])].sort(byCmp).map((x: any) => x.channel).filter(Boolean);
    const vocal = [...(all.VOCAL ?? [])].sort(byCmp).map((x: any) => x.channel).filter(Boolean);
    const catIds = new Set(cats.map((c: any) => c.id));
    const out: any[] = [];
    const pushWithThreads = (ch: any) => {
        out.push(channelEntry(ch, guildId));
        const threads = safe(() => ActiveJoinedThreadsStore.getActiveJoinedThreadsForParent(guildId, ch.id), {}) as any;
        Object.values(threads ?? {}).map((t: any) => t.channel).filter(Boolean)
            .sort((a: any, b: any) => (b.lastMessageId ?? "").localeCompare(a.lastMessageId ?? ""))
            .forEach((t: any) => out.push({ ...channelEntry(t, guildId), kind: "thread", parent: ch.id }));
    };
    const inCat = (id: string | null) => (c: any) => (id === null ? !c.parent_id || !catIds.has(c.parent_id) : c.parent_id === id);
    selectable.filter(inCat(null)).forEach(pushWithThreads);
    vocal.filter(inCat(null)).forEach(pushWithThreads);
    for (const cat of cats) {
        out.push(channelEntry(cat, guildId));
        selectable.filter(inCat(cat.id)).forEach(pushWithThreads);
        vocal.filter(inCat(cat.id)).forEach(pushWithThreads);
    }
    return out;
}

function buildStructure() {
    const me = safe(() => UserStore.getCurrentUser(), null) as any;
    const tree: any[] = [];
    const roots = safe(() => SortedGuildStore.getGuildsTree().getRoots(), []) as any[];
    if (roots.length) {
        for (const n of roots) {
            if (n.type === "folder") tree.push({ type: "folder", id: String(n.id), name: n.name ?? "", color: n.color ?? null, expanded: !!n.expanded, guilds: (n.children ?? []).map((c: any) => String(c.id)) });
            else tree.push({ type: "guild", id: String(n.id) });
        }
    } else {
        for (const f of safe(() => SortedGuildStore.getGuildFolders(), []) as any[]) {
            if (f.folderId == null && f.guildIds.length === 1) tree.push({ type: "guild", id: f.guildIds[0] });
            else tree.push({ type: "folder", id: String(f.folderId), name: f.folderName ?? "", color: f.folderColor ?? null, expanded: false, guilds: f.guildIds });
        }
    }
    const guilds: Record<string, any> = {};
    const channels: Record<string, any[]> = {};
    const ids = safe(() => SortedGuildStore.getFlattenedGuildIds(), []) as string[];
    for (const id of ids) {
        const g = safe(() => GuildStore.getGuild(id), null) as any;
        if (!g) continue;
        const events = safe(() => GuildScheduledEventStore.getGuildScheduledEventsForGuild(id).length, 0);
        guilds[id] = {
            name: g.name,
            icon: g.icon ? safe(() => IconUtils.getGuildIconURL({ id, icon: g.icon, size: 96, canAnimate: false }), "") : "",
            events,
            muted: safe(() => UserGuildSettingsStore.isMuted(id), false)
        };
        channels[id] = guildChannels(id);
    }
    return {
        me: me ? { id: me.id, name: me.globalName || me.username, avatar: avatarOf(me) } : null,
        tree, guilds, channels
    };
}

function buildLive() {
    const unreadGuilds: Record<string, any> = {};
    const unread: Record<string, any> = {};
    const ids = safe(() => SortedGuildStore.getFlattenedGuildIds(), []) as string[];
    for (const gid of ids) {
        const u = safe(() => GuildReadStateStore.hasUnread(gid), false);
        const m = safe(() => GuildReadStateStore.getMentionCount(gid), 0);
        if (u || m) unreadGuilds[gid] = { u, m };
        if (!u && !m) continue;
        const all = safe(() => GuildChannelStore.getChannels(gid), null) as any;
        const list = [...(all?.SELECTABLE ?? []), ...(all?.VOCAL ?? [])].map((x: any) => x.channel?.id).filter(Boolean);
        for (const cid of list) {
            const cu = safe(() => ReadStateStore.hasUnread(cid), false), cm = safe(() => ReadStateStore.getMentionCount(cid), 0);
            if (cu || cm) unread[cid] = { u: cu, m: cm };
        }
        const threads = safe(() => ActiveJoinedThreadsStore.getActiveJoinedThreadsForGuild(gid), {}) as any;
        for (const parent of Object.values(threads ?? {}) as any[])
            for (const tid of Object.keys(parent ?? {})) {
                const cu = safe(() => ReadStateStore.hasUnread(tid), false), cm = safe(() => ReadStateStore.getMentionCount(tid), 0);
                if (cu || cm) unread[tid] = { u: cu, m: cm };
            }
    }

    // Sprachkanäle aller Server
    const voice: Record<string, any[]> = {};
    const allStates = safe(() => VoiceStateStore.getAllVoiceStates(), {}) as any;
    for (const [gid, users] of Object.entries(allStates ?? {}) as any[]) {
        for (const [uid, vs] of Object.entries(users ?? {}) as any[]) {
            if (!vs?.channelId) continue;
            const user = safe(() => UserStore.getUser(uid), null);
            (voice[vs.channelId] ??= []).push({
                id: uid, name: displayName(gid === "@me" ? null : gid, user, uid), avatar: avatarOf(user),
                selfMute: !!vs.selfMute, selfDeaf: !!vs.selfDeaf, mute: !!(vs.mute || vs.suppress), deaf: !!vs.deaf,
                stream: !!vs.selfStream, video: !!vs.selfVideo, since: vs.connectedAt ?? null,
                speaking: safe(() => SpeakingStore.isSpeaking(uid), false), bot: !!user?.bot
            });
        }
    }
    for (const list of Object.values(voice)) list.sort((a, b) => (a.since ?? 0) - (b.since ?? 0));

    // Direktnachrichten in Discords Reihenfolge
    const dms: any[] = [];
    for (const cid of (safe(() => PrivateChannelSortStore.getPrivateChannelIds(), []) as string[]).slice(0, 25)) {
        const ch = safe(() => ChannelStore.getChannel(cid), null) as any;
        if (!ch) continue;
        let name = ch.name, icon = "";
        if (ch.type === 1) {
            const uid = safe(() => ch.getRecipientId(), undefined);
            const user = uid ? safe(() => UserStore.getUser(uid), null) : null;
            name = displayName(null, user, uid ?? "");
            icon = avatarOf(user);
        } else {
            if (!name) name = (ch.recipients ?? []).map((id: string) => displayName(null, safe(() => UserStore.getUser(id), null), id)).join(", ");
            icon = ch.icon ? safe(() => IconUtils.getChannelIconURL({ id: ch.id, icon: ch.icon, size: 64 }), "") ?? "" : "";
        }
        dms.push({ id: cid, name, icon, type: ch.type, u: safe(() => ReadStateStore.hasUnread(cid), false), m: safe(() => ReadStateStore.getMentionCount(cid), 0) });
    }

    return {
        unreadGuilds, unread, voice, dms,
        selectedGuild: safe(() => SelectedGuildStore.getGuildId(), null),
        selectedChannel: safe(() => SelectedChannelStore.getChannelId(), null),
        myVoice: safe(() => SelectedChannelStore.getVoiceChannelId(), null) ?? null
    };
}

async function runCommand(c: any) {
    let ok = true, error: string | undefined;
    try {
        switch (c.type) {
            case "send":
                if (!c.content || !String(c.content).trim()) throw new Error("Leere Nachricht");
                await sendMessage(c.channelId, { content: String(c.content) });
                break;
            case "navigate": {
                const ch = ChannelStore.getChannel(c.channelId) as any;
                NavigationRouter.transitionTo(`/channels/${ch?.guild_id ?? "@me"}/${c.channelId}`);
                break;
            }
            case "join":
                VoiceActions.selectVoiceChannel(c.channelId);
                break;
            case "leave":
                VoiceActions.disconnect();
                break;
            default:
                ok = false; error = "Unbekannter Befehl";
        }
    } catch (e: any) {
        ok = false; error = String(e?.message ?? e);
    }
    Native.report(JSON.stringify({ id: c.id, ok, error }));
}

async function tick(force = false) {
    if (busy) return;
    busy = true;
    try {
        const now = Date.now();
        let structure: string | null = null;
        if (needStructure || now - lastStructureBuild > 3000) {
            lastStructureBuild = now;
            const s = JSON.stringify(buildStructure());
            if (needStructure || s !== lastStructure) { structure = s; lastStructure = s; }
        }
        const live = JSON.stringify(buildLive());
        if (!force && !structure && live === lastLive && now - lastSent < 3000) return;
        lastLive = live; lastSent = now;
        const body = '{"v":1' + (structure ? ',"structure":' + structure : "") + ',"live":' + live + "}";
        const res = await Native.push(body);
        if (!res) { needStructure = true; return; }
        needStructure = false;
        let r: any = null;
        try { r = JSON.parse(res); } catch { }
        if (r?.needStructure) needStructure = true;
        for (const c of r?.commands ?? []) runCommand(c);
    } catch (e) {
        console.warn("[AscandirSidekick]", e);
    } finally {
        busy = false;
    }
}

export default definePlugin({
    name: "AscandirSidekick",
    description: "Begleitplugin für das Xeneon-Edge-Widget „Discord Sidekick“ der Ascandir Xeneon Toolsuite: zeigt Serverordner, Kanäle mit Kategorien, Ungelesenes und Sprachkanäle genau wie im Client und erlaubt das Schreiben vom Widget aus.",
    authors: [{ name: "Ascandir", id: 0n }],
    enabledByDefault: true,

    start() {
        needStructure = true;
        timer = setInterval(() => tick(), 700);
        speakingListener = () => {
            clearTimeout(quick);
            quick = setTimeout(() => tick(true), 120);
        };
        safe(() => SpeakingStore.addChangeListener(speakingListener), undefined);
        tick(true);
    },

    stop() {
        clearInterval(timer);
        clearTimeout(quick);
        if (speakingListener) safe(() => SpeakingStore.removeChangeListener(speakingListener), undefined);
    }
});
