"""The street behind the cart in السيدة زينب: the same old-Cairo lane drawn at sunset. Built from gen_street's
buildings with other shops on them (koshary, sweets, a coffee house named for the quarter), the mosque's green dome
in the skyline, an evening sky, warm lit shop fronts and street lamps, and a cool dusk tint over the walls.
Usage: python3 gen_street_zeinab.py <out png> [scale=4]"""
import subprocess
import sys

out = sys.argv[1]
scale = sys.argv[2] if len(sys.argv) > 2 else "4"
sys.argv = [sys.argv[0], "/tmp/unused.png", scale]
import gen_street as G

SIGNS = {"عطارة": "كشري", "قهوة الحسين": "قهوة السيدة", "فرن بلدي": "حلواني"}

DUSK = """
<linearGradient id="dusksky" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#3b3f7a"/><stop offset="0.45" stop-color="#b8607a"/><stop offset="0.8" stop-color="#f29a5a"/><stop offset="1" stop-color="#ffc77a"/>
</linearGradient>
<linearGradient id="dusktint" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#4b3a78" stop-opacity="0.30"/><stop offset="1" stop-color="#7a3a50" stop-opacity="0.16"/>
</linearGradient>
<radialGradient id="warm" cx="0.5" cy="0.5" r="0.5">
  <stop offset="0" stop-color="#ffcf6a" stop-opacity="0.75"/><stop offset="1" stop-color="#ffb347" stop-opacity="0"/>
</radialGradient>
<linearGradient id="greendome" x1="0" y1="0" x2="1" y2="1">
  <stop offset="0" stop-color="#5fae7e"/><stop offset="1" stop-color="#2f6f4c"/>
</linearGradient>
"""


def skyline():
    W, H = G.W, G.H
    s = G.rect(0, 0, W, H, "url(#dusksky)", None)
    s += G.ell(720, 110, 190, 60, "url(#warm)", None, extra=' opacity="0.7"')          # the sun setting low on the right
    s += G.ell(735, 92, 16, 16, "#ffe2a0", None, extra=' opacity="0.9"')
    far = "#7d5a6e"
    s += G.path("M0 120 L0 96 L50 96 L50 88 L110 88 L110 100 L170 100 L170 84 L230 84 L230 96 L290 96 L290 86 L350 86 "
                "L350 98 L560 98 L560 84 L620 84 L620 94 L680 94 L680 88 L760 88 L760 100 L844 100 L844 120 Z", far, None)
    # the mosque: a big green dome flanked by two minarets
    s += G.path("M392 98Q392 50 450 44Q508 50 508 98Z", "url(#greendome)", "#26402f", 1.2)
    s += G.path("M450 44v-9M446 31a4 4 0 1 0 8 0", "none", "#d9b45a", 1.4)
    s += G.minaret(372, 98, 72, 9, far) + G.minaret(530, 98, 66, 8, far)
    s += G.dome(140, 88, 12, far) + G.minaret(660, 88, 44, 7, far) + G.minaret(80, 90, 38, 6, far)
    # the first stars
    for x, y in ((60, 18), (150, 30), (250, 12), (610, 22), (790, 14), (330, 26)):
        s += G.ell(x, y, 1.2, 1.2, "#fff6dc", None, extra=' opacity="0.85"')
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
    # dusk over the walls, then the warm light of the shops and lamps on top
    s += G.rect(0, 70, G.W, 144, "url(#dusktint)", None)
    for x, y, rx, ry in ((70, 176, 70, 34), (232, 178, 80, 34), (384, 172, 50, 40), (528, 176, 72, 34), (683, 176, 68, 34), (804, 178, 40, 30)):
        s += G.ell(x, y, rx, ry, "url(#warm)", None, extra=' opacity="0.55"')
    for x in (120, 300, 470, 640, 800):
        s += G.ell(x, 124, 16, 16, "url(#warm)", None, extra=' opacity="0.8"')
        s += G.ell(x, 124, 3, 3.6, "#fff0b8", "#6b4a32", 0.8)
    s += G.pavement()
    s += G.CART_POST
    for a, b in SIGNS.items():
        s = s.replace(f">{a}<", f">{b}<")
    return s


svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{int(G.W * float(scale))}" height="{int(390 * float(scale))}" viewBox="0 0 {G.W} 390">'
       f'<defs>{G.DEFS}{DUSK}</defs><g>{street()}</g></svg>')
open("/tmp/street_z.svg", "w").write(svg)
subprocess.run(["rsvg-convert", "/tmp/street_z.svg", "-o", out], check=True)
print("zeinab street written")
