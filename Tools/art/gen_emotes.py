"""Mood marks over the customers' heads, and the iOS launch image.
Usage: python3 gen_emotes.py <Resources/Art dir> <launch png>
"""
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFont

ART, LAUNCH = sys.argv[1], sys.argv[2]
K = 8
INK = (0x2B, 0x1A, 0x10, 255)
RED = (0xD2, 0x3A, 0x26, 255)
CREAM = (0xFF, 0xF4, 0xDC, 255)
BLUE = (0x6C, 0xC4, 0xF0, 255)
YEL = (0xFF, 0xC9, 0x4A, 255)
d = os.path.join(ART, "Fx")
os.makedirs(d, exist_ok=True)


def canvas(w, h):
    im = Image.new("RGBA", (w * K, h * K), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def P(pts):
    return [(x * K, y * K) for x, y in pts]


# heart
im, dr = canvas(24, 22)
pts = []
for k in range(120):
    t = k / 120 * math.tau
    x = 16 * math.sin(t) ** 3
    y = -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))
    pts.append((12 + x * 0.62, 10.5 + y * 0.62))
dr.polygon(P(pts), fill=RED, outline=INK, width=int(1.6 * K))
dr.ellipse(P([(6.5, 5), (9.5, 8)]), fill=(255, 255, 255, 190))
im.save(os.path.join(d, "emote_heart.png"))

# sweat drop
im, dr = canvas(16, 22)
pts = [(8, 1.5)]
for k in range(0, 181, 6):
    a = math.radians(k)
    pts.append((8 + 6 * math.cos(a), 14 + 6 * math.sin(a)))
pts = [(8, 1.5)] + [(8 + 6 * math.cos(math.radians(a)), 14 + 6 * math.sin(math.radians(a))) for a in range(0, 181, 6)][::-1]
pts = [(8, 1.5), (14, 14)] + [(8 + 6 * math.cos(math.radians(a)), 14 + 6 * math.sin(math.radians(a))) for a in range(0, 181, 6)] + [(2, 14)]
dr.polygon(P(pts), fill=BLUE, outline=INK, width=int(1.5 * K))
dr.ellipse(P([(9.5, 12), (11.5, 16)]), fill=(255, 255, 255, 200))
im.save(os.path.join(d, "emote_sweat.png"))

# anger mark (four bent strokes)
im, dr = canvas(22, 22)
for q in range(4):
    a = q * math.pi / 2 + math.pi / 4
    cx, cy = 11 + 5.2 * math.cos(a), 11 + 5.2 * math.sin(a)
    # an L-shaped arc in each quadrant
    box = [cx - 4.5, cy - 4.5, cx + 4.5, cy + 4.5]
    start = math.degrees(a) + 90
    dr.arc(P([(box[0], box[1]), (box[2], box[3])]), start, start + 180, fill=INK, width=int(3.6 * K))
    dr.arc(P([(box[0], box[1]), (box[2], box[3])]), start, start + 180, fill=RED, width=int(2.0 * K))
im.save(os.path.join(d, "emote_angry.png"))

# thinking dots (waiting for the order)
im, dr = canvas(30, 14)
dr.rounded_rectangle(P([(1, 1), (29, 13)]), 6 * K, fill=CREAM, outline=INK, width=int(1.5 * K))
for i in range(3):
    dr.ellipse(P([(7.5 + i * 7 - 2, 5), (7.5 + i * 7 + 2, 9)]), fill=INK)
im.save(os.path.join(d, "emote_dots.png"))

# glow under a station that can take the selected plate's next step
im = Image.new("RGBA", (256, 96), (0, 0, 0, 0))
px = im.load()
for y in range(96):
    for x in range(256):
        dx, dy = (x - 128) / 128, (y - 48) / 48
        r = math.sqrt(dx * dx + dy * dy)
        a = max(0.0, 1 - r) ** 1.6
        px[x, y] = (255, 214, 90, int(255 * a))
im.save(os.path.join(d, "glow.png"))

# launch image: the cart's crown sign with the game's name
W, H = 1200, 520
im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
dr = ImageDraw.Draw(im)
font = ImageFont.truetype(os.path.join(os.environ.get("MAEDA_FONTS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "fonts"), "lalezar-arabic-400.ttf"), 150, layout_engine=ImageFont.Layout.RAQM)
text = "مائدة عم إبراهيم"
l, t, r, b = font.getbbox(text, direction="rtl", language="ar")
tw = r - l
bw = tw + 160
x0 = (W - bw) // 2
dr.rounded_rectangle((x0, 150, x0 + bw, 400), 36, fill=(0xB8, 0x32, 0x1F, 255), outline=INK, width=14)
dr.rounded_rectangle((x0 + 22, 172, x0 + bw - 22, 378), 24, outline=YEL, width=10)
dr.text(((W - tw) // 2 - l, 190 - t + 8), text, font=font, fill=CREAM, direction="rtl", language="ar")
for cx in (x0 + 40, x0 + bw - 40):
    dr.ellipse((cx - 30, 92, cx + 30, 152), fill=RED, outline=INK, width=10)
dr.rectangle((x0 + 30, 140, x0 + bw - 30, 156), fill=INK)
os.makedirs(os.path.dirname(LAUNCH), exist_ok=True)
im.save(LAUNCH)
