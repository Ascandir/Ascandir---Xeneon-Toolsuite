"""Erzeugt suite/app.ico (Toolsuite-Symbol)."""
import os
from PIL import Image, ImageDraw
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
S = 256
im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.rounded_rectangle((8, 8, S - 8, S - 8), radius=50, fill=(22, 24, 30, 255))
# Edge-Bildschirm
d.rounded_rectangle((28, 70, S - 28, 140), radius=12, fill=(255, 200, 40, 255))
d.rounded_rectangle((38, 80, S - 38, 130), radius=6, fill=(32, 36, 48, 255))
for i, x in enumerate((50, 102, 154)):
    d.rounded_rectangle((x, 89, x + 44, 121), radius=5, fill=(255, 200, 40, 255) if i == 0 else (90, 96, 112, 255))
# Werkzeugkasten-Module (drei Blöcke)
for i, x in enumerate((44, 104, 164)):
    col = [(255, 200, 40, 255), (230, 232, 238, 255), (120, 200, 140, 255)][i]
    d.rounded_rectangle((x, 166, x + 48, 214), radius=10, fill=col)
im.save(os.path.join(ROOT, "suite", "app.ico"), sizes=[(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)])
im.save(os.path.join(ROOT, "build", "icon_preview.png")) if os.path.isdir(os.path.join(ROOT, "build")) else None
