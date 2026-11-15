"""The street behind the cart in العتبة at night: Khedivial-era buildings with balconies and a domed corner in the
skyline, a clock tower, a moon, lit windows, shop signs (سوق العتبة، مكتبة، أدوات منزلية، كبدة) and warm light
spilling from the shops under a deep night tint. Built from gen_street's shops.
Usage: python3 gen_street_ataba.py <out png> [scale=4]"""
import random
import subprocess
import sys

out = sys.argv[1]
scale = sys.argv[2] if len(sys.argv) > 2 else "4"
sys.argv = [sys.argv[0], "/tmp/unused.png", scale]
import gen_street as G

rng = random.Random(5)
SIGNS = {"عطارة": "سوق العتبة", "قهوة الحسين": "مكتبة", "عصير قصب": "عصير قصب", "فرن بلدي": "كبدة"}

NIGHT = """
<linearGradient id="nightsky" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#141a3a"/><stop offset="0.6" stop-color="#2b2f5e"/><stop offset="1" stop-color="#4a3d6a"/>
</linearGradient>
<linearGradient id="nighttint" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#1c2048" stop-opacity="0.45"/><stop offset="1" stop-color="#2a1f3a" stop-opacity="0.32"/>
</linearGradient>
<radialGradient id="warm" cx="0.5" cy="0.5" r="0.5">
  <stop offset="0" stop-color="#ffcf6a" stop-opacity="0.85"/><stop offset="1" stop-color="#ffb347" stop-opacity="0"/>
</radialGradient>
<radialGradient id="neon" cx="0.5" cy="0.5" r="0.5">
  <stop offset="0" stop-color="#7ff0ff" stop-opacity="0.55"/><stop offset="1" stop-color="#7ff0ff" stop-opacity="0"/>
</radialGradient>
<radialGradient id="moonglow" cx="0.5" cy="0.5" r="0.5">
  <stop offset="0" stop-color="#fff6d8" stop-opacity="0.5"/><stop offset="1" stop-color="#fff6d8" stop-opacity="0"/>
</radialGradient>
"""


def skyline():
    W, H = G.W, G.H
    s = G.rect(0, 0, W, H, "url(#nightsky)", None)
    for _ in range(40):
        x, y = rng.uniform(0, W), rng.uniform(4, 70)
        s += G.ell(x, y, 0.9, 0.9, "#fff6dc", None, extra=f' opacity="{rng.uniform(0.4, 0.95):.2f}"')
    s += G.ell(120, 34, 40, 40, "url(#moonglow)", None) + G.ell(120, 34, 13, 13, "#fff3c8", None)
    s += G.ell(125, 31, 11, 11, "#2b2f5e", None)                                        # crescent
    far = "#3e3a63"
    # Khedivial blocks: flat roofs, a domed corner building, a clock tower
    s += G.path("M0 120 L0 92 L70 92 L70 84 L150 84 L150 96 L230 96 L230 80 L300 80 L300 92 L560 92 L560 78 L640 78 "
                "L640 90 L720 90 L720 82 L844 82 L844 120 Z", far, None)
    s += G.path("M318 92Q318 62 346 58Q374 62 374 92Z", far, None) + G.rect(342, 46, 8, 13, far, None)
    s += G.rect(470, 44, 26, 52, far, None) + G.path("M466 46L483 30L500 46Z", far, None)
    s += G.ell(483, 58, 8, 8, "#ffe9a8", "#2b1a10", 1) + G.path("M483 58V53M483 58L487 60", "none", "#2b1a10", 1.2)
    s += G.ell(483, 58, 16, 16, "url(#warm)", None, extra=' opacity="0.6"')
    # lit windows in the far blocks
    for x0, x1, y0 in ((8, 64, 98), (156, 224, 100), (236, 294, 86), (566, 634, 84), (726, 838, 88)):
        for x in range(int(x0), int(x1), 12):
            for y in range(int(y0), 112, 10):
                if rng.random() < 0.45:
                    s += G.rect(x, y, 5, 5, "#ffd88a", None, extra=f' opacity="{rng.uniform(0.5, 0.95):.2f}"')
    return s


def street():
    s = skyline()
    s += G.spice_shop(-6, 150)
    s += G.coffee_house(144, 176)
    s += G.mosque_gate(320, 128)
    s += G.juice_stand(448, 160)
    s += G.bakery(608, 150)
    s += G.facade(758, 92, 80, "#e1c7a0", "#c3a57b") + G.mashrabiya(772, 92, 44, 36)
    s += G.rect(764, 148, 80, 60, "url(#shopdark)", G.LINE, G.LW)
    s += G.bunting(58, 18, -10, 330) + G.bunting(54, 22, 300, 640) + G.bunting(60, 16, 620, 860)
    s += G.rect(0, 70, G.W, 144, "url(#nighttint)", None)
    # shop light and neon glows over the night tint
    for x, y, rx, ry in ((70, 178, 74, 34), (232, 180, 84, 34), (384, 176, 52, 40), (528, 178, 76, 34), (683, 178, 72, 34), (804, 180, 42, 30)):
        s += G.ell(x, y, rx, ry, "url(#warm)", None, extra=' opacity="0.7"')
    for x, y in ((69, 140), (232, 142), (528, 140), (683, 141)):
        s += G.ell(x, y, 46, 14, "url(#neon)", None)
    for x in (120, 300, 470, 640, 800):
        s += G.ell(x, 124, 18, 18, "url(#warm)", None, extra=' opacity="0.9"')
        s += G.ell(x, 124, 3, 3.6, "#fff0b8", "#6b4a32", 0.8)
    s += G.pavement()
    s += G.CART_POST
    for a, b in SIGNS.items():
        s = s.replace(f">{a}<", f">{b}<")
    return s


svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{int(G.W * float(scale))}" height="{int(390 * float(scale))}" viewBox="0 0 {G.W} 390">'
       f'<defs>{G.DEFS}{NIGHT}</defs><g>{street()}</g></svg>')
open("/tmp/street_a.svg", "w").write(svg)
subprocess.run(["rsvg-convert", "/tmp/street_a.svg", "-o", out], check=True)
print("ataba street written")
