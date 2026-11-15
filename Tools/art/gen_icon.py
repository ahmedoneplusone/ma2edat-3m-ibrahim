"""App icon (1024, no transparency, as the App Store wants) and a few small effect sprites.
Usage: python3 gen_icon.py <Resources/Art dir> <icon out png>
"""
import math
import os
import subprocess
import sys

ART, ICON = sys.argv[1], sys.argv[2]
sys.argv[1] = "/tmp/gw-scratch"
os.makedirs("/tmp/gw-scratch", exist_ok=True)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_wide as gw  # noqa: E402
from PIL import Image, ImageDraw, ImageFilter  # noqa: E402

INK = "#2b1a10"


def icon():
    rays = []
    for k in range(16):
        a0 = k * math.tau / 16
        a1 = a0 + math.tau / 32
        x0, y0 = 50 + 90 * math.cos(a0), 58 + 90 * math.sin(a0)
        x1, y1 = 50 + 90 * math.cos(a1), 58 + 90 * math.sin(a1)
        rays.append(f'<path d="M50 58L{x0:.1f} {y0:.1f}L{x1:.1f} {y1:.1f}Z" fill="#e0a520" opacity="0.55"/>')
    scallops = "".join(f'<circle cx="{4 + i * 9.2:.1f}" cy="13" r="5.2" fill="#ffc94a" stroke="{INK}" stroke-width="1.6"/>'
                       for i in range(12))
    body = (
        '<rect x="0" y="0" width="100" height="100" fill="#b8321f"/>'
        + "".join(rays)
        + '<circle cx="50" cy="60" r="30" fill="#ffc94a" opacity="0.35"/>'
        + scallops
        + f'<rect x="-2" y="0" width="104" height="13" fill="#1f6b3a" stroke="{INK}" stroke-width="1.6"/>'
        + '<rect x="-2" y="9" width="104" height="2.4" fill="#ffc94a"/>'
        + f'<ellipse cx="50" cy="90" rx="38" ry="5" fill="{INK}" opacity="0.25"/>'
        + gw.G(16, 24, 0.68, gw.pot_cup())
        + gw.G(6, 54, 0.62, gw.half_loaf(("foul", "egg", "taameya")))
    )
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 100 100">{body}</svg>'
    open("/tmp/icon.svg", "w").write(svg)
    subprocess.run(["rsvg-convert", "/tmp/icon.svg", "-o", "/tmp/icon_rgba.png"], check=True)
    im = Image.open("/tmp/icon_rgba.png").convert("RGBA")
    bg = Image.new("RGB", im.size, (0xB8, 0x32, 0x1F))
    bg.paste(im, mask=im.split()[3])
    os.makedirs(os.path.dirname(ICON), exist_ok=True)
    bg.save(ICON)


def fx():
    d = os.path.join(ART, "Fx")
    os.makedirs(d, exist_ok=True)
    # soft round puff (steam, smoke, sparkles are tinted copies of it)
    s = 128
    im = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    dr.ellipse((14, 14, s - 14, s - 14), fill=(255, 255, 255, 255))
    im = im.filter(ImageFilter.GaussianBlur(10))
    im.save(os.path.join(d, "puff.png"))
    # hard dot (coins trail, confetti)
    im = Image.new("RGBA", (64, 64), (0, 0, 0, 0))
    ImageDraw.Draw(im).ellipse((4, 4, 60, 60), fill=(255, 255, 255, 255))
    im.save(os.path.join(d, "dot.png"))
    # tutorial arrow, pointing down, cream with ink outline
    K = 4
    im = Image.new("RGBA", (36 * K, 46 * K), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    pts = [(12, 2), (24, 2), (24, 22), (33, 22), (18, 43), (3, 22), (12, 22)]
    pts = [(x * K, y * K) for x, y in pts]
    dr.polygon(pts, fill=(0xFF, 0xC9, 0x4A, 255), outline=(0x2B, 0x1A, 0x10, 255), width=int(2.6 * K))
    im.save(os.path.join(d, "arrow.png"))
    # gear for the settings button
    im = Image.new("RGBA", (24 * 8, 24 * 8), (0, 0, 0, 0))
    dr = ImageDraw.Draw(im)
    c = 12 * 8
    teeth = []
    for k in range(16):
        a = k * math.tau / 16
        r = 10.5 * 8 if k % 2 == 0 else 8 * 8
        teeth.append((c + r * math.cos(a), c + r * math.sin(a)))
    dr.polygon(teeth, fill=(0x2B, 0x1A, 0x10, 255))
    dr.ellipse((c - 7.5 * 8, c - 7.5 * 8, c + 7.5 * 8, c + 7.5 * 8), fill=(0x2B, 0x1A, 0x10, 255))
    dr.ellipse((c - 3.4 * 8, c - 3.4 * 8, c + 3.4 * 8, c + 3.4 * 8), fill=(0, 0, 0, 0))
    im.save(os.path.join(d, "gear.png"))


icon()
fx()
