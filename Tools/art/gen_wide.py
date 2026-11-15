#!/usr/bin/env python3
"""Generates the landscape (844x390) artboards for the Maeda canvas.

Usage: python3 gen_wide.py <project_dir>
All art is composed from small original SVG sprites defined below.
"""
import math
import os
import sys
from html.parser import HTMLParser

OUT = sys.argv[1]

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import cast  # noqa: E402  (customer cast drawn in the look of the supplied character art)

INK = "#2b1a10"
CREAM = "#fff4dc"
RED = "#b8321f"
RED_D = "#8f2416"
YEL = "#ffc94a"
YEL_D = "#e0a520"
TEAL = "#0f8f8a"
TEAL_D = "#0a6f6b"
WOOD = "#c98a4b"
WOOD_D = "#a56a33"
WOOD_DD = "#8a5a2e"
COP = "#c9772e"
COP_D = "#a85d1f"
COP_L = "#e9a35a"
STEEL = "#dfe5e8"
STEEL_D = "#b7c1c6"
STEEL_L = "#f3f6f7"
MUTED = "#5e4e38"
BLUE = "#2b6aa8"
DISPLAY = "'Lalezar', 'Baloo Bhaijaan 2', 'Segoe UI', sans-serif"
STAR = "M20 4L24.2 15.2L36.2 15.8L26.9 23.2L30 34.8L20 28.2L10 34.8L13.1 23.2L3.8 15.8L15.8 15.2Z"
HEART = "M12 21L3.5 12.2a5 5 0 0 1 8.5-5a5 5 0 0 1 8.5 5z"

# Character art supplied by the user (uploaded to the canvas as assets): url, pixel width, pixel height
ASSETS = {
    "stand": ("/_blob/1104539361042240c2f37446725ca9e4", 438, 952),
    "walk": ("/_blob/70a7778e584cee94e338bb5e5b5733e3", 334, 652),
    "point": ("/_blob/ae14d4517c4c79e586d2c3ee92a4a670", 388, 500),
    "carry": ("/_blob/a25ba45e2dc5557766fa4ae900c192d6", 430, 848),
    "cheer": ("/_blob/0eca18a35633b9dacf1ae167b79fa4bc", 476, 704),
    "avatar": ("/_blob/ec8d845d512be81ec3af5184ba467f9c", 334, 334),
    "face_point": ("/_blob/939e80097c4a1c498bf28e328ad1a044", 276, 276),
    "face_cheer": ("/_blob/5dc334cfa32b723b43b21120d344019d", 240, 240),
}

SKELETON = """<!doctype html>
<html lang="ar">
<head>
<meta charset="utf-8">
<title>@@TITLE@@</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Baloo+Bhaijaan+2:wght@500;700;800&amp;family=Lalezar&amp;display=swap">
<style>
body{margin:0}
</style>
</helmet>
<div dir="rtl" style="position: relative; width: @@W@@px; height: @@H@@px; overflow: hidden; box-sizing: border-box; font-family: 'Baloo Bhaijaan 2', 'Segoe UI', Tahoma, sans-serif; color: #2b1a10; background: @@BG@@">
@@BODY@@
</div>
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{"$preview":{"width":@@W@@,"height":@@H@@}}'>
class Component extends DCLogic {
renderVals() {
return {};
}
}
</script>
</body>
</html>
"""


# ---------- low level helpers ----------

def f(v, nd=2):
    s = f"{v:.{nd}f}".rstrip("0").rstrip(".")
    return "0" if s in ("-0", "") else s


def _st(stroke, sw):
    if not stroke:
        return ""
    return f' stroke="{stroke}" stroke-width="{f(sw)}" stroke-linejoin="round" stroke-linecap="round"'


def _op(op):
    return f' fill-opacity="{f(op)}"' if op is not None else ""


def P(d, fill="none", stroke=None, sw=2, op=None, extra=""):
    return f'<path d="{d}" fill="{fill}"{_st(stroke, sw)}{_op(op)}{extra}></path>'


def C(cx, cy, r, fill="none", stroke=None, sw=2, op=None, extra=""):
    return f'<circle cx="{f(cx)}" cy="{f(cy)}" r="{f(r)}" fill="{fill}"{_st(stroke, sw)}{_op(op)}{extra}></circle>'


def E(cx, cy, rx, ry, fill="none", stroke=None, sw=2, op=None, extra=""):
    return (f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(rx)}" ry="{f(ry)}" fill="{fill}"'
            f'{_st(stroke, sw)}{_op(op)}{extra}></ellipse>')


def R(x, y, w, h, fill="none", stroke=None, sw=2, rx=None, op=None, extra=""):
    r = f' rx="{f(rx)}"' if rx is not None else ""
    return (f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(h)}"{r} fill="{fill}"'
            f'{_st(stroke, sw)}{_op(op)}{extra}></rect>')


def G(x, y, s, body, flip=False):
    sc = f"{f(-s, 3)} {f(s, 3)}" if flip else f(s, 3)
    return f'<g transform="translate({f(x)} {f(y)}) scale({sc})">{body}</g>'


def img(key, left, top, height, alt, flip=False):
    url, w, h = ASSETS[key]
    fl = "; transform: scaleX(-1)" if flip else ""
    return (f'<img src="{url}" alt="{alt}" style="position: absolute; left: {f(left)}px; top: {f(top)}px; '
            f'width: {f(w * height / h)}px; height: {f(height)}px; display: block{fl}">')


def img_inline(key, height, alt, extra=""):
    url, w, h = ASSETS[key]
    return (f'<img src="{url}" alt="{alt}" style="width: {f(w * height / h)}px; height: {f(height)}px; display: block; '
            f'flex-shrink: 0{extra}">')


def avatar_img(size):
    url = ASSETS["avatar"][0]
    return (f'<img src="{url}" alt="" style="width: {size}px; height: {size}px; border-radius: {size // 2}px; '
            f'object-fit: cover; object-position: 50% 30%; display: block">')


class _Balance(HTMLParser):
    VOID = {"link", "meta", "img", "br", "input", "hr"}

    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.stack, self.bad = [], []

    def handle_starttag(self, tag, attrs):
        if tag not in self.VOID:
            self.stack.append(tag)

    def handle_endtag(self, tag):
        if tag in self.VOID:
            return
        if self.stack and self.stack[-1] == tag:
            self.stack.pop()
        else:
            self.bad.append(tag)


def write_board(name, title, bg, body):
    """Writes one artboard file; refuses to write markup with unclosed elements (they fail silently on the canvas)."""
    doc = (SKELETON.replace("@@TITLE@@", title).replace("@@W@@", "844").replace("@@H@@", "390")
           .replace("@@BG@@", bg).replace("@@BODY@@", body))
    b = _Balance()
    b.feed(doc)
    b.close()
    if b.bad or b.stack:
        raise SystemExit(f"{name}: unclosed markup {b.bad[:5]} {b.stack[-5:]}")
    with open(os.path.join(OUT, name), "w", encoding="utf-8") as fh:
        fh.write(doc)
    print(name, len(doc.encode("utf-8")), "bytes")


def svg(w, h, vb, body, style="display: block; flex-shrink: 0", label=None):
    a = f'role="img" aria-label="{label}"' if label else 'aria-hidden="true"'
    return f'<svg {a} width="{f(w)}" height="{f(h)}" viewBox="{vb}" style="{style}">{body}</svg>'


def crescent(cx, cy, rx, ry):
    return (f"M{f(cx)} {f(cy - ry)}A{f(rx)} {f(ry)} 0 0 1 {f(cx)} {f(cy + ry)}"
            f"A{f(rx * 1.62)} {f(ry * 1.64)} 0 0 0 {f(cx)} {f(cy - ry)}Z")


def star8(cx, cy, ro, ri, rot=0.0):
    pts = []
    for k in range(16):
        a = math.radians(rot + k * 22.5)
        r = ro if k % 2 == 0 else ri
        pts.append(f"{f(cx + r * math.cos(a))} {f(cy + r * math.sin(a))}")
    return "M" + "L".join(pts) + "Z"


def scallops(x, y, w, n, depth, fill, sw=1.8):
    st = w / n
    d = f"M{f(x)} {f(y)}" + "".join(f"q{f(st / 2)} {f(depth * 2)} {f(st)} 0" for _ in range(n)) + "Z"
    return P(d, fill, INK, sw)


def sparkle(cx, cy, r, fill="#fff0b8"):
    k = r * 0.24
    d = (f"M{f(cx)} {f(cy - r)}L{f(cx + k)} {f(cy - k)}L{f(cx + r)} {f(cy)}L{f(cx + k)} {f(cy + k)}"
         f"L{f(cx)} {f(cy + r)}L{f(cx - k)} {f(cy + k)}L{f(cx - r)} {f(cy)}L{f(cx - k)} {f(cy - k)}Z")
    return P(d, fill, INK, 1.5)


# ---------- khayamiya (tent applique) pattern ----------

def kh_tile(t):
    c = t / 2
    r = t * 0.2
    s = P(star8(c, c, t * 0.42, t * 0.32), CREAM, INK, 1)
    s += P(star8(c, c, t * 0.27, t * 0.2, 22.5), BLUE)
    s += C(c, c, t * 0.085, YEL, INK, 1)
    q = (f"M0 0H{f(r)}A{f(r)} {f(r)} 0 0 1 0 {f(r)}Z"
         f"M{f(t)} 0V{f(r)}A{f(r)} {f(r)} 0 0 1 {f(t - r)} 0Z"
         f"M{f(t)} {f(t)}H{f(t - r)}A{f(r)} {f(r)} 0 0 1 {f(t)} {f(t - r)}Z"
         f"M0 {f(t)}V{f(t - r)}A{f(r)} {f(r)} 0 0 1 {f(r)} {f(t)}Z")
    s += P(q, YEL_D, CREAM, 1)
    return s


def kh_band(x, y, w, h, bg=RED):
    n = int(w // h)
    off = (w - n * h) / 2
    s = R(x, y, w, h, bg)
    for i in range(n):
        s += G(x + off + i * h, y, 1, kh_tile(h))
    s += P(f"M{f(x)} {f(y + 1.5)}h{f(w)}M{f(x)} {f(y + h - 1.5)}h{f(w)}", "none", YEL, 3)
    s += P(f"M{f(x)} {f(y + h)}h{f(w)}", "none", INK, 2)
    return s


# ---------- small environment sprites ----------

def lantern():  # 24x54
    s = P("M12 0v4", "none", INK, 1.5)
    s += P("M2 12h20l-3 26h-14z", YEL, INK, 2) + P("M8 15h8l-1.5 20h-5z", CREAM)
    s += P("M4 12l8-9 8 9z", YEL_D, INK, 2) + P("M4 38h16l-3 6h-10z", YEL_D, INK, 2)
    s += P("M12 44v8", "none", RED, 2.5)
    return s


def bunting(x1, y1, x2, y2, sag, n, size=12, colors=(RED, YEL, TEAL, CREAM)):
    cx, cy = (x1 + x2) / 2, (y1 + y2) / 2 + sag * 2
    s = P(f"M{f(x1)} {f(y1)}Q{f(cx)} {f(cy)} {f(x2)} {f(y2)}", "none", INK, 1.5)
    for i in range(n):
        t = (i + 0.5) / n
        px = (1 - t) ** 2 * x1 + 2 * t * (1 - t) * cx + t * t * x2
        py = (1 - t) ** 2 * y1 + 2 * t * (1 - t) * cy + t * t * y2
        s += P(f"M{f(px - size / 2)} {f(py)}h{f(size)}l{f(-size / 2)} {f(size * 1.1)}z", colors[i % len(colors)], INK, 1.2)
    return s


def mashrabiya(x, y, w, h):
    s = P(f"M{x - 5} {y}h{w + 10}l-5 -9H{x}z", "#6b4321", INK, 2)
    s += R(x, y, w, h, WOOD_DD, INK, 2.5) + R(x + 7, y + 7, w - 14, h - 14, "#e9c98a")
    d = ""
    xi = x + 15
    while xi < x + w - 7:
        d += f"M{xi} {y + 7}v{h - 14}"
        xi += 8
    yi = y + 15
    while yi < y + h - 7:
        d += f"M{x + 7} {yi}h{w - 14}"
        yi += 8
    s += P(d, "none", "#7a4a1e", 2) + R(x + 7, y + 7, w - 14, h - 14, "none", INK, 2)
    s += P(f"M{x + 5} {y + h}h{w - 10}l-7 11h{-(w - 24)}z", "#6b4321", INK, 2)
    return s


def palm():  # 64x70, trunk base at (28,66)
    s = E(30, 66, 18, 3, INK, op=.15)
    s += P("M28 66q-2-22 4-40", "none", INK, 8) + P("M28 66q-2-22 4-40", "none", WOOD_D, 4)
    s += P("M32 26q-16-12-28-2q14-2 28 2zM32 26q-10-18-26-16q16 4 26 16zM32 26q2-20 18-22q-10 8-18 22z"
           "M32 26q14-14 28-6q-16-2-28 6zM32 26q18-4 24 8q-10-8-24-8z", "#2e9e5b", INK, 1.5)
    s += C(30, 29, 2.5, RED, INK, 1) + C(35, 30, 2.5, RED, INK, 1)
    return s


def cat(col="#f08a2e", cs="#cf6f1a"):  # 64x58
    s = E(30, 54, 24, 3.5, INK, op=.2)
    s += P("M44 50q14 0 12-14", "none", INK, 7) + P("M44 50q14 0 12-14", "none", col, 3.5)
    s += P("M12 54q-6-22 10-28q16-4 22 8q4 10 0 20z", col, INK, 2.5)
    s += P("M16 38q4-2 7 0M15 45q4-2 8 0", "none", cs, 2)
    s += P("M13 14l-2-11 10 5zM35 14l2-11-10 5z", col, INK, 2.5)
    s += C(24, 20, 12.5, col, INK, 2.5) + P("M20 9q4 3 8 0", "none", cs, 2)
    s += E(19.5, 20, 1.7, 2.5, INK) + E(28.5, 20, 1.7, 2.5, INK)
    s += P("M22.8 24.2h2.4l-1.2 1.6z", RED) + P("M24 25.8q-2 2.2-4 .2M24 25.8q2 2.2 4 .2", "none", INK, 1.2)
    s += P("M12 22l-8-1M12 25l-8 2M36 22l8-1M36 25l8 2", "none", INK, 1)
    return s


def jug(cx):
    s = R(cx - 7, 5, 14, 17, COP, INK, 2.5) + E(cx, 38, 16, 19, COP)
    s += P(crescent(cx, 38, 16, 19), COP_D) + P(f"M{cx - 10} 36q0-9 5-13", "none", COP_L, 3)
    s += E(cx, 38, 16, 19, "none", INK, 2.5) + E(cx, 5, 9, 3, COP_D, INK, 2)
    return s


def jug_stand():  # 100x112
    s = E(50, 106, 42, 5, INK, op=.15)
    s += R(13, 60, 6, 44, WOOD_DD, INK, 2) + R(81, 60, 6, 44, WOOD_DD, INK, 2) + P("M17 98L83 70", "none", "#6b4321", 3)
    s += jug(32) + jug(68) + R(8, 56, 84, 8, WOOD_DD, INK, 2.5)
    return s


def wheel(cx, cy, r):
    k = r * 0.7
    s = C(cx, cy, r, "#7a4a1e", INK, 2.5)
    s += P(f"M{cx} {cy - r}v{2 * r}M{cx - r} {cy}h{2 * r}M{f(cx - k)} {f(cy - k)}l{f(2 * k)} {f(2 * k)}"
           f"M{f(cx + k)} {f(cy - k)}l{f(-2 * k)} {f(2 * k)}", "none", "#54300f", 1.8)
    s += C(cx, cy, r * 0.28, YEL_D, INK, 1.2)
    return s


def walker(body, kind="man", skin="#d99a66"):  # 28x62
    s = E(14, 60, 10, 2.5, INK, op=.15)
    s += E(9, 58, 5, 2.5, "#5a3a22", INK, 1.2) + E(19, 58, 5, 2.5, "#5a3a22", INK, 1.2)
    s += P("M6 24l-3 16M22 24l3 16", "none", INK, 5) + P("M6 24l-3 16M22 24l3 16", "none", body, 2.6)
    s += P("M6 22q8-5 16 0l3 34H3z", body, INK, 1.8)
    if kind == "woman":
        s += P("M5 13q0-12 9-12t9 12q0 8-3 12H8q-3-4-3-12z", YEL_D, INK, 1.8) + E(14, 12.5, 5.5, 6.5, skin, INK, 1.2)
    else:
        s += C(14, 11, 7.5, skin, INK, 1.8) + P("M6.5 9q1-8 7.5-8t7.5 8q-7.5-3-15 0z", "#f4f1ea", INK, 1.5)
    s += C(11.5, 12.5, .9, INK) + C(16.5, 12.5, .9, INK)
    return s


# ---------- people ----------

def cust_base(c, cs, x0=8, x1=102, top=86):
    body = f"M{x0} 150V{top + 28}Q{x0} {top + 4} 38 {top}H72Q{x1} {top + 4} {x1} {top + 28}V150"
    s = P(body + "Z", c)
    s += P(f"M80 {top + 1}Q{x1} {top + 6} {x1} {top + 28}V150H86Q92 {top + 32} 80 {top + 1}Z", cs)
    s += P(body, "none", INK, 2.5)
    return s


def cust_hands(c, cs, skin, sk2, xa=10, xb=72):
    s = R(xa, 128, 28, 13, c, INK, 2, rx=5) + R(xb, 128, 28, 13, cs, INK, 2, rx=5)
    s += E(xa + 14, 144, 12, 7, skin, INK, 2.5) + E(xb + 14, 144, 12, 7, skin, INK, 2.5)
    s += P(f"M{xa + 8} 143v5M{xa + 14} 144v5M{xa + 20} 143v5M{xb + 8} 143v5M{xb + 14} 144v5M{xb + 20} 143v5", "none", sk2, 1.5)
    return s


def cust_head(skin, sk2):
    s = C(29, 56, 6, skin, INK, 2) + C(81, 56, 6, skin, INK, 2)
    s += E(55, 52, 26, 28, skin) + P(crescent(55, 52, 26, 28), sk2, op=.6) + E(55, 52, 26, 28, "none", INK, 2.5)
    return s


def cust_face(sk2, brow=INK, mouth="smile"):
    s = P("M38 52q7-5 13-1M59 51q6-4 13 1", "none", brow, 3)
    s += E(45, 59, 3.2, 4, INK) + E(65, 59, 3.2, 4, INK) + C(46, 57.5, 1.1, "#ffffff") + C(66, 57.5, 1.1, "#ffffff")
    s += P("M55 60q4 5 0 8", "none", sk2, 2)
    if mouth == "smile":
        s += P("M48 74q7 5 14 0", "none", INK, 2)
    elif mouth == "o":
        s += E(55, 75, 5, 4, "#7a2a1e", INK, 1.5)
    s += C(36, 66, 4.5, "#e87f6a", op=.45) + C(74, 66, 4.5, "#e87f6a", op=.45)
    return s


def cust_oldman():  # 110x150
    skin, sk2 = "#d99a66", "#c07f4d"
    s = cust_base("#7189a8", "#5c7392")
    s += P("M45 86L55 104L65 86Z", CREAM, INK, 2) + P("M55 104V150", "none", "#5c7392", 2)
    s += C(55, 114, 1.8, INK) + C(55, 128, 1.8, INK) + R(46, 70, 18, 18, sk2)
    s += cust_head(skin, sk2)
    s += P("M29 46Q30 20 55 18Q80 20 81 46Q55 37 29 46Z", "#f4f1ea", INK, 2.5)
    s += P("M38 30Q55 24 72 30M33 38Q55 31 77 38", "none", "#cfc8b8", 1.5)
    s += cust_face(sk2, brow="#8a8a86", mouth=None)
    s += P("M41 72Q55 64 69 72Q62 76 55 73Q48 76 41 72Z", "#ecebe6", INK, 1.5) + P("M50 78q5 3 10 0", "none", INK, 2)
    s += cust_hands("#7189a8", "#5c7392", skin, sk2)
    return s


def cust_woman():
    skin, sk2 = "#e9b07a", "#d2925c"
    veil = "M22 98Q55 122 88 98Q95 72 86 50Q80 20 55 18Q30 20 24 50Q15 72 22 98Z"
    s = cust_base("#8a4f7d", "#733f68", x0=10, x1=100, top=88)
    s += P(veil, YEL_D) + P("M55 18Q80 20 86 50Q95 72 88 98Q78 106 68 109Q80 82 75 52Q71 28 55 18Z", "#c58d15")
    s += P(veil, "none", INK, 2.5) + E(55, 57, 19, 22, skin, INK, 2.5)
    s += P("M38 50Q55 33 72 50", "none", CREAM, 4) + P("M42 53q5-3 9-1M59 52q4-2 9 1", "none", INK, 2)
    s += E(47, 60, 3, 4, INK) + E(63, 60, 3, 4, INK) + C(48, 58.5, 1.1, "#ffffff") + C(64, 58.5, 1.1, "#ffffff")
    s += P("M43 57l-3-2M67 57l3-2", "none", INK, 1.5) + P("M55 61q3 5 0 8", "none", sk2, 2) + P("M48 72q7 6 14 0", "none", INK, 2)
    s += C(42, 68, 4.5, "#e87f6a", op=.5) + C(68, 68, 4.5, "#e87f6a", op=.5)
    s += cust_hands("#8a4f7d", "#733f68", skin, sk2, xa=12, xb=70)
    return s


def cust_youth():
    skin, sk2 = "#c98a58", "#ad713f"
    s = cust_base("#f08a2e", "#cf6f1a", top=88) + R(46, 70, 18, 18, sk2)
    s += P("M30 92Q55 78 80 92Q70 106 55 106Q40 106 30 92Z", "#cf6f1a", INK, 2) + P("M49 104v14M61 104v14", "none", CREAM, 2.5)
    s += P("M24 102L30 150M86 102L80 150", "none", INK, 9) + P("M24 102L30 150M86 102L80 150", "none", "#2b4a8a", 5)
    s += cust_head(skin, sk2)
    s += P("M28 47Q22 24 40 19Q46 8 58 14Q72 6 78 20Q90 27 82 47Q76 35 66 37Q58 29 48 37Q38 33 28 47Z", INK)
    s += cust_face(sk2, mouth="o") + cust_hands("#f08a2e", "#cf6f1a", skin, sk2)
    return s


def chef(feet=True):  # 200x330 costume figure, face left blank
    arm = "M58 114Q34 132 36 168Q46 186 64 184"
    arm2 = "M142 116L168 154L176 114"
    robe = "M52 130Q52 104 78 100H122Q148 104 148 130L156 300Q100 314 44 300Z"
    apron = "M76 118h48v42h12l6 108Q100 276 58 268l6-108h12z"
    cup = "M164 72h26v30q0 6-6 6h-14q-6 0-6-6z"
    cap = "M64 44Q66 10 100 8Q134 10 136 44Q100 32 64 44Z"
    s = ""
    if feet:
        s += E(100, 318, 62, 8, INK, op=.2) + E(78, 311, 20, 8, "#5a3a22", INK, 2.5) + E(122, 311, 20, 8, "#5a3a22", INK, 2.5)
    s += P(robe, "#b89a72") + P("M124 100Q148 104 148 130L156 300Q140 305 124 307Q134 200 124 100Z", "#9d8059")
    s += P("M80 270Q84 290 78 305M118 268Q114 288 122 306", "none", "#9d8059", 2) + P(robe, "none", INK, 2.5)
    s += P(arm, "none", INK, 25) + P(arm, "none", "#b89a72", 20) + C(66, 184, 10, "#e3c9a3", INK, 2.5)
    s += P("M80 118Q100 98 120 118", "none", INK, 9) + P("M80 118Q100 98 120 118", "none", "#1f7a6e", 5)
    s += P(apron, "#1f7a6e") + P("M112 118h12v42h12l6 108q-14 3-28 5q8-80-2-155z", "#176358")
    s += P("M62 232h78M61 245h80", "none", YEL, 5) + R(86, 186, 28, 22, "none", "#0f4a42", 2, rx=4) + P(apron, "none", INK, 2.5)
    s += P(arm2, "none", INK, 25) + P(arm2, "none", "#b89a72", 20)
    s += P("M190 84q10 4 8 14q-2 8-10 8", "none", INK, 6) + P("M190 84q10 4 8 14q-2 8-10 8", "none", "#cfd6d9", 2.5)
    s += P(cup, STEEL) + P("M181 74v32", "none", STEEL_D, 5) + P(cup, "none", INK, 2.5)
    s += E(177, 72, 13, 4, STEEL_L, INK, 2.5) + P("M172 62q-4-6 0-12M182 60q4-6 0-12", "none", "#aab8c0", 2.5)
    s += C(176, 112, 10, "#e3c9a3", INK, 2.5) + R(90, 86, 20, 18, "#cdb38b")
    s += C(64, 60, 7, "#e3c9a3", INK, 2.5) + C(136, 60, 7, "#e3c9a3", INK, 2.5) + E(100, 56, 36, 40, "#e3c9a3", INK, 2.5)
    s += E(100, 64, 22, 22, "none", "#9c8a66", 2, extra=' stroke-dasharray="4 4"')
    s += P(cap, "#dfe9ee") + P("M100 8Q134 10 136 44Q124 40 112 38Q122 22 100 8Z", "#c3d3dc")
    s += P("M72 26Q100 16 128 26M67 36Q100 25 133 36M84 13l-3 20M100 9v20M116 13l3 20", "none", "#aebfc9", 1.8)
    s += P(cap, "none", INK, 2.5)
    return s


def cast_fig(key, cx, feet, s, sw=None, detail=1, look=(0.0, 0.3)):
    """A cast member standing with the feet centre at (cx, feet), scaled by s."""
    return G(cx - cast.CX * s, feet - cast.GROUND * s, s, cast.person(cast.BY_KEY[key], sw=sw or cast.SWO, detail=detail, look=look))


def cast_mini(key, cx, feet, s=0.21):
    """Small passer-by: same person, fewer details and a heavier line so it holds at map size."""
    return cast_fig(key, cx, feet, s, sw=1.6 / s, detail=0)


def cast_bust(key, size):
    """Head-and-shoulders drawing scaled into a size x size box (the caller's svg clips it)."""
    sp = cast.BY_KEY[key]
    x0, y0, side, _ = (float(v) for v in cast.bust_box(sp).split())
    k = size / side
    return f'<g transform="scale({f(k, 4)}) translate({f(-x0)} {f(-y0)})">' + cast.person(sp, sw=1.9 / k) + "</g>"


def cast_avatar(key, size, bg=YEL):
    return svg(size, size, f"0 0 {size} {size}", R(0, 0, size, size, bg) + cast_bust(key, size),
               f"display: block; flex-shrink: 0; border-radius: {f(size / 2)}px")


def av_blank():  # 36x36
    return P("M6 36v-4q0-8 12-8t12 8v4z", "#cdbf9f") + C(18, 15, 8, "#cdbf9f") + P("M10 12a8 8 0 0 1 16 0z", "#dfe9ee")


def av_kid():
    return (P("M6 36v-3q0-8 12-8t12 8v3z", "#2fa9bd") + C(18, 15, 8.5, "#e9b07a", INK, 1.5)
            + P("M9.5 14Q9 5 18 5T26.5 14Q22 9 18 10T9.5 14Z", INK)
            + C(15, 16, 1.1, INK) + C(21, 16, 1.1, INK) + P("M15 20q3 2.5 6 0", "none", INK, 1.3))


# ---------- food stations (mostly 100x84) ----------

def bread_basket():
    s = "".join(E(cx, cy, 22, 9, "#e9c98a", INK, 2.5) for cx, cy in ((36, 32), (64, 29), (50, 20)))
    s += P("M34 18q8-5 18-4M56 28q8-3 14 0M26 32q6-3 12-2", "none", CREAM, 2)
    s += "".join(C(cx, cy, r, "#b07f2a") for cx, cy, r in ((44, 23, 1.6), (58, 21, 1.4), (70, 31, 1.5), (30, 35, 1.4)))
    s += P("M14 46q9-12 18-5q9-11 19-2q10-9 19 0q8-5 14 7z", CREAM, INK, 2)
    s += P("M12 46h76l-8 30q-30 8-60 0z", "#d9a441") + P("M66 46h22l-8 30q-9 3-18 4z", "#b98a2f")
    s += P("M17 56q33 8 66 0M20 66q30 8 60 0M30 47l3 31M43 47l2 34M57 47l-2 34M70 47l-3 31", "none", "#a8792a", 2)
    s += P("M12 46h76l-8 30q-30 8-60 0z", "none", INK, 2.5)
    s += P("M10 46h80", "none", INK, 9) + P("M10 46h80", "none", "#e3b455", 4.5)
    return s


def pot_cup(c=COP, cd=COP_D, cl=COP_L, cup=True, steam=True, dent=False):
    body = "M32 20h22v10q22 8 22 26q0 20-33 20T10 56q0-18 22-26z"
    s = R(22, 75, 42, 7, "#3d3a38", INK, 2, rx=3)
    s += P(body, c) + P("M54 30q22 8 22 26q0 20-33 20q22-6 22-22q0-14-11-24z", cd)
    s += P("M18 54q0-12 12-18", "none", cl, 3.5)
    if dent:
        s += P("M40 44q6 8 0 16M28 60l9 5", "none", cd, 2.5)
    s += P(body, "none", INK, 2.5) + P("M32 29h22", "none", INK, 2) + E(43, 20, 13, 4.5, cd, INK, 2.5)
    if steam:
        s += P("M38 12q-4-5 0-10M48 12q4-5 0-10", "none", "#aab8c0", 2.5)
    if cup:
        s += R(80, 40, 13, 24, STEEL, INK, 2.5, rx=3) + R(88, 43, 3, 18, STEEL_D) + P("M80 46q-8 5 0 13", "none", INK, 2.5)
    return s


def fries_pan(ring=False):
    d = "M24 49l15 7M30 43l17 5M45 57l15-7M50 44l11 8M35 55l13-10M22 54l9-3"
    s = P("M76 56l18 7", "none", INK, 9) + P("M76 56l18 7", "none", "#6b625c", 4.5)
    s += E(44, 52, 36, 19, "#3d3a38", INK, 2.5) + E(44, 50, 30, 14, YEL_D) + E(36, 46, 14, 5, "#f3c552")
    s += P(d, "none", INK, 7) + P(d, "none", "#ffe08a", 4)
    s += C(64, 57, 2.5, "none", CREAM, 1.5) + C(20, 46, 2, "none", CREAM, 1.5)
    if ring:
        s += C(86, 18, 10, CREAM, "#e3d3b3", 4) + P("M86 8A10 10 0 1 1 76.5 21.1", "none", RED, 4)
    return s


def egg_basin():
    body = "M8 42h84l-10 30q-32 8-64 0z"
    s = P(body, "#2fa9bd") + P("M68 42h24l-10 30q-11 3-22 4z", "#238a9b") + P(body, "none", INK, 2.5)
    s += E(50, 42, 42, 10, "#56c6d8", INK, 2.5) + E(50, 43, 35, 6.5, "#bfeaf2")
    s += "".join(E(cx, cy, 8, ry, "#fffdf6", INK, 2) for cx, cy, ry in ((30, 37, 10), (47, 33, 10), (64, 37, 10), (39, 44, 9), (57, 45, 9)))
    s += P("M35 41q-2 4-6 4M52 37q-2 4-6 4M69 41q-2 4-6 4M44 48q-2 3-5 3M62 49q-2 3-5 3", "none", "#d8d2c2", 2)
    return s


def tahini_bowl():
    body = "M16 42h68q0 34-34 34T16 42z"
    s = E(50, 77, 30, 4, INK, op=.12)
    s += P("M70 40l14-24", "none", INK, 7) + P("M70 40l14-24", "none", STEEL_D, 3)
    s += P(body, CREAM) + P("M62 42h22q0 30-28 34q14-10 6-34z", "#e6d8ba") + P(body, "none", INK, 2.5)
    s += E(50, 42, 34, 9, "#efe0b8", INK, 2.5) + P("M30 42q10-5 20 0t20 0", "none", "#d2bb85", 2.5)
    return s


def shatta_bottle():  # 64x84
    body = "M12 30q-10 6-10 18v20q0 8 8 8h24q8 0 8-8V48q0-12-10-18z"
    s = E(22, 78, 22, 3.5, INK, op=.12)
    s += P(body, "#f6c9b8") + P("M3 50v18q0 7 7 7h24q7 0 7-7V50z", "#d6402f") + P("M30 50h11v18q0 7-7 7h-6q4-12 2-25z", RED)
    s += "".join(C(cx, cy, r, YEL) for cx, cy, r in ((12, 58, 1.6), (20, 66, 1.6), (26, 56, 1.4), (16, 70, 1.3)))
    s += P("M8 44v22", "none", "#ffffff", 3, extra=' stroke-opacity=".7"') + P(body, "none", INK, 2.5)
    s += R(12, 18, 20, 13, "#f6c9b8", INK, 2.5) + R(9, 9, 26, 10, "#2e9e5b", INK, 2.5, rx=3)
    s += P("M50 40q10 2 10 14q0 12-8 18q2-10-1-18t-1-14z", "#d6402f", INK, 2) + P("M50 40q-1-6 4-8", "none", "#2e9e5b", 3)
    return s


def zeit_bottle():  # 44x84
    body = "M14 30v-4h16v4q10 6 10 18v22q0 6-6 6H10q-6 0-6-6V48q0-12 10-18z"
    s = E(22, 78, 18, 3.5, INK, op=.12)
    s += P(body, "#efe2b0") + P("M5 48q0-9 7-13h20q7 4 7 13v22q0 5-5 5H10q-5 0-5-5z", YEL_D)
    s += P("M30 36q9 4 9 12v22q0 5-5 5h-5q3-20 1-39z", "#b8860b") + R(8, 52, 26, 12, CREAM, INK, 1.5, rx=2)
    s += P(body, "none", INK, 2.5) + R(15, 12, 14, 15, "#efe2b0", INK, 2.5) + R(13, 4, 18, 9, WOOD_D, INK, 2.5, rx=3)
    return s


def salad_bowl():
    body = "M12 44h76q0 30-38 30T12 44z"
    s = E(50, 75, 34, 4, INK, op=.12)
    s += P(body, STEEL) + P("M66 44h22q0 26-30 30q14-10 8-30z", STEEL_D) + P(body, "none", INK, 2.5)
    s += E(50, 44, 38, 10, STEEL_L, INK, 2.5)
    s += P("M18 44q4-16 18-14q8-10 20-4q14-4 18 8q6 4 6 10z", "#6f9a3a", INK, 2)
    s += "".join(R(x, y, 9, 8, "#d6402f", INK, 1.5, rx=2) for x, y in ((28, 32), (48, 26), (62, 34)))
    s += "".join(C(cx, cy, r, "#b8dc8a", INK, 1.5) for cx, cy, r in ((42, 38, 4.5), (58, 40, 4), (74, 40, 3.5)))
    s += P("M24 42q3-3 6 0M36 44q3-3 6 0", "none", CREAM, 2)
    return s


def eggplant_plate():
    sl = ((34, 50, 13, 8, "#5b2a6b"), (56, 46, 13, 8, "#6d3780"), (50, 58, 13, 8, "#5b2a6b"), (70, 54, 11, 7, "#6d3780"))
    s = E(50, 73, 38, 5, INK, op=.12) + E(50, 54, 42, 20, STEEL, INK, 2.5) + E(50, 52, 33, 14, STEEL_L)
    s += "".join(E(cx, cy, rx, ry, col, INK, 2) for cx, cy, rx, ry, col in sl)
    s += "".join(E(cx, cy, rx - 5, ry - 3.5, "#c9a86a") for cx, cy, rx, ry, col in sl)
    s += "".join(C(cx - 2, cy - 1, 1.4, CREAM) + C(cx + 3, cy + 1, 1.3, "#2e9e5b") for cx, cy, rx, ry, col in sl)
    return s


def pickle_jar():  # 70x84
    s = E(35, 79, 26, 3.5, INK, op=.12)
    s += R(15, 26, 40, 50, "#e6f2d6", rx=9) + R(18, 40, 34, 33, "#cfe6b8", rx=6)
    s += E(28, 55, 4.5, 11, "#6f9a3a", INK, 1.5, extra=' transform="rotate(-12 28 55)"')
    s += E(41, 58, 4.5, 11, "#f08a2e", INK, 1.5, extra=' transform="rotate(14 41 58)"')
    s += P("M31 44q8-6 15 2q-8 1-15-2z", "#e26a9a", INK, 1.5)
    s += P("M21 34v32", "none", "#ffffff", 3, extra=' stroke-opacity=".8"') + R(15, 26, 40, 50, "none", INK, 2.5, rx=9)
    s += R(17, 14, 36, 13, RED, INK, 2.5, rx=4) + P("M22 19h26", "none", "#d9503a", 2)
    s += P("M61 58q10 2 9 12q-9 4-14-4q0-6 5-8z", "#f3c552", INK, 2)
    return s


def kettle():  # 84x84
    body = "M14 46q0-16 22-16t22 16v18q0 12-22 12T14 64z"
    s = P("M18 36q18-28 36 0", "none", INK, 7) + P("M18 36q18-28 36 0", "none", "#5d6a75", 3)
    s += P("M56 46l17-11 5 7-20 13z", "#9aa7b2", INK, 2.5)
    s += P(body, "#9aa7b2") + P("M46 32q12 4 12 14v18q0 9-12 11q6-10 6-22t-6-21z", "#7d8a95")
    s += P("M21 44q2-8 9-10", "none", "#c9d3da", 3) + P(body, "none", INK, 2.5)
    s += E(36, 30, 12, 4, "#7d8a95", INK, 2) + C(36, 25, 3, INK)
    s += P("M64 54h13l-2 22h-9z", COP, INK, 2) + P("M64.5 55h12l-.4 5h-11.2z", COP_L)
    return s


def tray():  # 124x56
    return R(2, 8, 120, 44, STEEL_D, INK, 2.5, rx=12) + R(8, 12, 108, 34, STEEL, rx=9) + P("M16 18h56", "none", "#ffffff", 3)


def bin_basket():  # 56x60
    body = "M4 18h48l-6 36q-18 6-36 0z"
    s = E(28, 57, 22, 3, INK, op=.15) + P("M8 16q-6-10 4-12M48 16q6-10-4-12", "none", INK, 2.5)
    s += P(body, "#d9a441") + P("M40 18h12l-6 36q-5 2-10 3z", "#b98a2f")
    s += P("M7 28q21 6 42 0M9 38q19 6 38 0M11 47q17 5 34 0M16 19l3 37M28 19v39M40 19l-3 37", "none", "#a8792a", 1.8)
    s += P(body, "none", INK, 2.5) + E(28, 18, 24, 6, "#6b4321", INK, 2.5)
    return s


def charity():  # 70x62
    s = E(35, 59, 30, 3, INK, op=.15)
    s += R(6, 30, 58, 26, "#f6ead0", INK, 2.5, rx=5) + P("M6 43h58M35 30v26", "none", RED, 2.5)
    s += R(12, 8, 46, 24, "#fffaf0", INK, 2.5, rx=5) + P("M12 20h46M35 8v24", "none", RED, 2.5)
    s += G(24, 9, 0.92, P(HEART, "#d6402f", INK, 1.6))
    return s


def jugdrink(col):  # 28x32
    return (P("M20 12q8 0 8 7t-8 7", "none", INK, 2.5) + P("M4 8h16v18q0 6-6 6h-4q-6 0-6-6z", "#eaf6f8", INK, 2)
            + P("M5.5 13h13v13q0 4.5-4.5 4.5h-4q-4.5 0-4.5-4.5z", col)
            + P("M8 16v9", "none", "#ffffff", 2, extra=' stroke-opacity=".6"') + R(3, 5, 18, 4, STEEL, INK, 1.5, rx=2))


# ---------- 24x24 order icons ----------

def ic_foul(top=None):
    s = P("M3 11h18q0 9-9 9t-9-9z", STEEL, INK, 1.5) + E(12, 11, 9, 3, "#8a5a22", INK, 1.5)
    if top == "tahini":
        s += P("M6.5 11q2.5-2 5 0t5 0", "none", "#fffdf6", 1.8)
    elif top == "shatta":
        s += P("M6.5 11q2.5-2 5 0t5 0", "none", "#ff6a4d", 1.8) + C(9, 9.8, .9, "#e2351f") + C(14.5, 12.2, .9, "#e2351f")
    return s


def ic_bread():
    return E(12, 13, 9.5, 6, "#e9c98a", INK, 1.5) + P("M6 11.5q3-2.5 7-2", "none", CREAM, 1.5) + C(10, 14.5, .9, "#b07f2a") + C(15, 13, .9, "#b07f2a")


def ic_egg():
    return E(12, 13, 6.5, 8, "#fffdf6", INK, 1.5) + P("M15 16q-1 3-4 3", "none", "#d8d2c2", 1.5)


def ic_fries():
    d = "M6 15l8-5M8 17l9-4M10 12l7 4M7 12l6 4"
    return E(12, 17, 10, 4, STEEL, INK, 1.5) + P(d, "none", INK, 3.8) + P(d, "none", "#ffe08a", 2.2)


def ic_salad():
    return (E(12, 14, 10, 6, CREAM, INK, 1.5) + C(8, 13, 2, "#d6402f") + C(13, 15, 2, "#6f9a3a")
            + C(16, 12.5, 1.8, "#d6402f") + C(11, 11.5, 1.6, "#6f9a3a"))


def ic_eggplant():
    return (E(12, 14, 10, 6, CREAM, INK, 1.5) + E(8.5, 13.5, 3, 2.2, "#5b2a6b", INK, 1)
            + E(13, 15, 3, 2.2, "#5b2a6b", INK, 1) + E(15.5, 12, 2.8, 2, "#6d3780", INK, 1))


def ic_pickle():
    return (E(12, 14, 10, 6, CREAM, INK, 1.5) + P("M6 13l4 2", "none", "#e26a9a", 3)
            + P("M11 12l4 1.5", "none", "#f08a2e", 3) + P("M12 16.5l4-1", "none", "#6f9a3a", 3))


# ---------- map sprites ----------

def tent():  # 190x150
    roof = "M4 44L58 12H132L186 44Z"
    s = E(95, 146, 88, 5, INK, op=.15)
    s += R(12, 58, 7, 88, WOOD_DD, INK, 2) + R(171, 58, 7, 88, WOOD_DD, INK, 2) + R(19, 60, 152, 52, RED_D)
    s += P("".join(f"M{x} 86l8-8 8 8-8 8z" for x in (30, 60, 90, 120, 150)), CREAM, op=.9)
    s += "".join(C(x + 8, 86, 2.5, BLUE) for x in (30, 60, 90, 120, 150))
    s += P(roof, RED) + P("M70.3 12H82.7L64.7 44H34.3ZM95 12H107.3L125.3 44H95ZM119.7 12H132L186 44H155.7Z", CREAM)
    s += P(roof, "none", INK, 2.5) + C(95, 9, 4, YEL, INK, 1.5) + R(4, 44, 182, 13, YEL, INK, 2)
    s += P("".join(f"M{x} 50.5l5-4 5 4-5 4z" for x in range(14, 176, 20)), BLUE)
    s += scallops(4, 57, 182, 13, 5, YEL) + G(132, 60, 0.7, lantern())
    s += P("M24 106h142l8 10H16z", CREAM, INK, 2) + R(16, 116, 158, 26, "#d6402f", INK, 2.5)
    s += P("".join(f"M{x} 117v24" for x in range(30, 170, 14)) + "M17 129h156", "none", CREAM, 1.5, extra=' stroke-opacity=".75"')
    s += P("M84 106q-7-16 5-21v-4h12v4q12 5 5 21z", COP, INK, 2) + E(95, 81, 7, 2.5, COP_D, INK, 1.5)
    s += P("M91 74q-3-5 0-9M99 74q3-5 0-9", "none", "#aab8c0", 2)
    for cx in (40, 62, 128, 150):
        s += E(cx, 110, 11, 3.5, STEEL, INK, 1.5) + E(cx, 109.5, 7, 2, "#8a5a22")
    return s


def cart():  # 130x120
    can = "M6 34Q66 -18 126 34Z"
    s = E(65, 116, 56, 4, INK, op=.15) + P("M66 30V72", "none", INK, 4)
    s += P(can, TEAL) + P("M66 8L36 34H66ZM66 8L96 34H126Z", CREAM) + P(can, "none", INK, 2.5)
    s += P("M66 8L36 34M66 8V34M66 8L96 34", "none", INK, 1.5) + scallops(6, 34, 120, 8, 4, TEAL_D) + C(66, 7, 3.5, YEL, INK, 1.5)
    s += R(14, 72, 102, 26, RED) + R(88, 72, 28, 26, RED_D) + R(14, 72, 102, 26, "none", INK, 2.5)
    s += P("M30 85l7-7 7 7-7 7zM58 85l7-7 7 7-7 7zM86 85l7-7 7 7-7 7z", YEL, INK, 1.5)
    s += P("M24 64q-5-14 7-17v-4h14v4q12 3 7 17z", COP, INK, 2) + E(38, 43, 8, 2.5, COP_D, INK, 1.5)
    s += "".join(E(92, y, 14, 3.5, "#e9c98a", INK, 1.5) for y in (60, 56, 52))
    s += R(8, 64, 114, 9, WOOD, INK, 2.5) + wheel(36, 102, 13) + wheel(94, 102, 13)
    return s


def kiosk():  # 120x125
    roof = "M4 40h112l-12-18H16z"
    s = E(60, 121, 50, 4, INK, op=.15)
    s += R(14, 40, 92, 80, TEAL) + R(84, 40, 22, 80, TEAL_D) + R(14, 40, 92, 80, "none", INK, 2.5)
    s += R(24, 50, 72, 34, "#27323a", INK, 2.5)
    s += E(40, 78, 10, 4, "#e9c98a", INK, 1.2) + E(58, 78, 10, 4, "#e9c98a", INK, 1.2)
    s += R(74, 62, 12, 20, "#cfe6b8", INK, 1.5, rx=3) + R(74, 58, 12, 5, RED, INK, 1.2)
    s += P("M48 50v8", "none", INK, 1.5) + C(48, 62, 4, YEL, INK, 1.2) + R(18, 84, 84, 8, WOOD, INK, 2)
    s += P("M60 98l10 8-10 8-10-8z", YEL, INK, 1.5) + P("M30 98l8 8-8 8-8-8zM90 98l8 8-8 8-8-8z", CREAM, INK, 1.2)
    s += P(roof, YEL) + P("M38 22H60V40H32ZM82 22H104L116 40H88Z", RED) + P(roof, "none", INK, 2.5)
    s += scallops(4, 40, 112, 8, 4, YEL)
    return s


def shop():  # 150x130
    aw = "M10 50h130l8 18H2z"
    s = E(75, 126, 66, 4, INK, op=.15) + R(6, 20, 138, 106, "#e9c98a") + R(120, 20, 24, 106, "#d9b06a")
    s += R(18, 72, 114, 54, "#3a2a1e", INK, 2.5) + R(24, 78, 102, 26, YEL, op=.35)
    s += P("M100 72v10", "none", INK, 1.5) + C(100, 86, 5, YEL, INK, 1.5)
    s += P("M52 104q-5-14 7-17v-4h14v4q12 3 7 17z", COP, INK, 2) + E(66, 83, 8, 2.5, COP_D, INK, 1.5)
    s += R(18, 104, 114, 22, WOOD, INK, 2.5) + P("M40 115l6-6 6 6-6 6zM70 115l6-6 6 6-6 6zM100 115l6-6 6 6-6 6z", YEL, INK, 1.2)
    s += R(6, 20, 138, 106, "none", INK, 2.5)
    s += R(14, 26, 122, 20, RED, INK, 2.5, rx=3) + P("M24 36h30M62 36h26M96 36h30", "none", CREAM, 3)
    s += P(aw, CREAM) + P("M10 50H36L31.2 68H2ZM62 50H88L89.6 68H60.4ZM114 50H140L148 68H118.8Z", "#2e7d5b") + P(aw, "none", INK, 2.5)
    s += scallops(2, 68, 146, 10, 4, CREAM)
    return s


def cyclist():  # 84x96
    fr = "M18 80L34 58H56L66 80M34 58L44 80H18M56 58L53 49"
    s = E(42, 93, 34, 3, INK, op=.15)
    for cx in (18, 66):
        s += C(cx, 80, 13, "none", INK, 3) + P(f"M{cx} 67v26M{cx - 13} 80h26", "none", "#8a8a86", 1.2) + C(cx, 80, 2.5, INK)
    s += P(fr, "none", INK, 5) + P(fr, "none", RED, 2.5) + P("M50 49h10", "none", INK, 3) + P("M27 56h13", "none", INK, 4)
    s += P("M36 56L45 70L42 80", "none", INK, 6.5) + P("M36 56L45 70L42 80", "none", "#2b4a8a", 3.8)
    s += P("M30 30h14l4 27H28z", "#f08a2e", INK, 2)
    s += P("M42 36L55 49", "none", INK, 5.5) + P("M42 36L55 49", "none", "#e9b07a", 3)
    s += P("M33 34L30 15", "none", INK, 5.5) + P("M33 34L30 15", "none", "#e9b07a", 3)
    s += C(38, 22, 8, "#e9b07a", INK, 2) + P("M30 20q2-9 9-8q7 0 7 8q-8-4-16 0z", INK)
    s += C(41, 23, 1.1, INK) + P("M38 26.5q2 2 4 0", "none", INK, 1.2)
    s += R(6, 8, 70, 6, WOOD, INK, 2, rx=2) + "".join(E(cx, 5, 8, 3.5, "#e9c98a", INK, 1.5) for cx in (15, 29, 43, 57, 69))
    return s


def bataata():  # 100x84
    s = E(46, 80, 40, 3.5, INK, op=.15)
    s += C(64, 0, 4, "#efe9dd") + C(70, -6, 5, "#efe9dd") + C(79, -11, 6, "#efe9dd")
    s += R(60, 4, 7, 17, "#4a4643", INK, 2) + R(50, 20, 26, 23, "#4a4643", INK, 2.5) + R(56, 26, 14, 10, "#f08a2e", INK, 1.5, rx=2)
    s += "".join(E(cx, cy, 9, 5, "#b5651d", INK, 1.5) for cx, cy in ((20, 38), (34, 37), (27, 31)))
    s += R(8, 42, 72, 24, "#2e7d5b") + R(60, 42, 20, 24, "#236248") + R(8, 42, 72, 24, "none", INK, 2.5)
    s += P("M20 54l6-6 6 6-6 6zM42 54l6-6 6 6-6 6z", YEL, INK, 1.2) + P("M80 48h13v-8", "none", INK, 3)
    s += wheel(24, 70, 10) + wheel(64, 70, 10)
    return s


def lock_glyph():  # 30x30
    return P("M9 13V9a6 6 0 0 1 12 0v4", "none", INK, 3) + R(6, 13, 18, 13, "#8f816a", INK, 2.5, rx=3)


def lock_badge(cx, cy, r=13):
    return C(cx, cy, r, CREAM, INK, 2) + G(cx - r * 0.75, cy - r * 0.78, r / 20, lock_glyph())


def tray_node(state):  # 64x64 copper tray used as a level marker
    base, dark, lite = {"done": (COP, COP_D, COP_L), "current": (YEL, YEL_D, "#fff0b8"),
                        "locked": ("#a79a84", "#8f816a", "#c9bda6")}[state]
    s = C(32, 32, 28, base) + P(crescent(32, 32, 28, 28), dark, op=.55) + C(32, 32, 28, "none", INK, 2.5)
    s += C(32, 32, 22, "none", dark, 2) + P(star8(32, 32, 19, 14.5), "none", dark, 1.5)
    s += C(32, 32, 12.5, lite, dark, 1.5) + P("M12 24q4-10 14-13", "none", lite, 3)
    return s


def building(x0, x1, top, wall, shade, idx, base=250):
    w = x1 - x0
    s = R(x0, top, w, base - top, wall) + R(x1 - w * 0.16, top, w * 0.16, base - top, shade)
    cols = max(2, int((w - 14) // 40))
    gap = (w - cols * 24) / (cols + 1)
    row, y = 0, top + 14
    while y + 30 < base - 52:
        for c in range(cols):
            wx = x0 + gap + c * (24 + gap)
            lit = (idx * 7 + row * 3 + c * 5) % 3 != 0
            if (idx + row + c) % 4 == 0:
                s += R(wx - 7, y, 7, 30, "#2e7d5b", INK, 1.5) + R(wx + 24, y, 7, 30, "#2e7d5b", INK, 1.5)
            s += R(wx, y, 24, 30, YEL if lit else "#27456f", INK, 2, rx=2)
            if lit:
                s += P(f"M{f(wx + 12)} {y}v30M{f(wx)} {y + 15}h24", "none", YEL_D, 1.5)
            if (idx + row * 2 + c) % 5 == 1:
                s += R(wx - 5, y + 25, 34, 11, shade, INK, 2)
                s += P("".join(f"M{f(wx + 1 + k * 8)} {y + 25}v11" for k in range(4)), "none", INK, 1.2)
        y += 46
        row += 1
    gy = base - 44
    kind = idx % 3
    if kind == 0:
        s += P(f"M{x0 + 14} {base}V{gy + 14}a12 12 0 0 1 24 0V{base}z", "#54300f", INK, 2)
        s += R(x0 + 50, gy + 4, w - 64, 40, "#6f787c", INK, 2)
        s += P("".join(f"M{x0 + 50} {gy + 4 + k}h{w - 64}" for k in range(8, 40, 8)), "none", "#4f575b", 1.5)
    elif kind == 1:
        s += R(x0 + 12, gy + 8, w - 24, 36, "#3a2a1e", INK, 2) + R(x0 + 18, gy + 14, w - 36, 24, YEL, op=.55)
        kt, kb = (w - 16) / 5, (w - 4) / 5
        s += P(f"M{x0 + 8} {gy - 2}h{w - 16}l6 12H{x0 + 2}z", CREAM)
        s += P("".join(f"M{f(x0 + 8 + i * kt)} {gy - 2}L{f(x0 + 8 + (i + 1) * kt)} {gy - 2}"
                       f"L{f(x0 + 2 + (i + 1) * kb)} {gy + 10}L{f(x0 + 2 + i * kb)} {gy + 10}Z" for i in (0, 2, 4)), RED)
        s += P(f"M{x0 + 8} {gy - 2}h{w - 16}l6 12H{x0 + 2}z", "none", INK, 2)
    else:
        aw2 = w / 2 - 22
        for ax in (x0 + 14, x0 + w / 2 + 8):
            s += P(f"M{f(ax)} {base}V{gy + 16}q0 -12 {f(aw2 / 2)} -12t{f(aw2 / 2)} 12V{base}z", YEL, INK, 2, op=.9)
    s += R(x0, top, w, base - top, "none", INK, 2.5) + R(x0 - 2, top - 5, w + 4, 8, shade, INK, 2)
    if idx % 2 == 0:
        dx = x0 + w * 0.3
        s += P(f"M{f(dx)} {top - 5}v-6", "none", INK, 1.5)
        s += E(dx, top - 14, 9, 5, STEEL_D, INK, 1.5, extra=f' transform="rotate(-20 {f(dx)} {top - 14})"')
    if idx % 3 == 1:
        tx = x0 + w * 0.55
        s += P(f"M{f(tx + 3)} {top - 5}v-5M{f(tx + 19)} {top - 5}v-5", "none", INK, 2) + R(tx, top - 26, 22, 16, "#8f816a", INK, 2, rx=3)
    return s


# ---------- furniture / wardrobe ----------

def chair():  # 56x64
    s = P("M10 4v56M46 4v56", "none", INK, 6) + P("M10 4v56M46 4v56", "none", WOOD_D, 3)
    s += R(10, 6, 36, 18, WOOD, INK, 2, rx=3) + P("M18 10v10M28 10v10M38 10v10", "none", WOOD_DD, 2)
    s += P("M6 40v22M50 40v22", "none", INK, 6) + P("M6 40v22M50 40v22", "none", WOOD_D, 3)
    s += P("M6 32h44l4 8H2z", "#e3b455", INK, 2) + P("M12 34l32 4M12 38l32-4", "none", "#a8792a", 1.2)
    return s


def crate(col, cd):  # 60x44
    s = R(0, 0, 60, 44, col, rx=3) + R(44, 2, 14, 40, cd, rx=2)
    s += P("M8 12h44M8 22h44M8 32h44", "none", INK, 3) + R(0, 0, 60, 44, "none", INK, 2.5, rx=3)
    return s


def basil():  # 40x56
    s = P("M8 30h24l-4 24H12z", COP, INK, 2) + P("M26 31h5l-3.5 22h-4z", COP_D)
    s += "".join(E(cx, cy, 8, 6, "#2e9e5b", INK, 1.5) for cx, cy in ((12, 22), (28, 22), (20, 12), (20, 26), (10, 12), (30, 13)))
    return s


def hat_knit(c, cs, ln):
    o = "M18 62Q20 18 50 16Q80 18 82 62Q50 46 18 62Z"
    return (P(o, c) + P("M50 16Q80 18 82 62Q72 56 62 53Q74 32 50 16Z", cs)
            + P("M26 38Q50 24 74 38M22 50Q50 36 78 50M36 22l-4 26M50 18v26M64 22l4 26", "none", ln, 2) + P(o, "none", INK, 2.5))


def hat_tarboosh():
    o = "M30 64l7-42h26l7 42z"
    return (P(o, "#c0281c") + P("M54 22h9l7 42H58q4-22-4-42z", "#8f1d14") + P(o, "none", INK, 2.5)
            + E(50, 22, 13, 4, "#d9402f", INK, 2) + P("M50 22q14 4 18 20", "none", INK, 2) + P("M68 42v13", "none", INK, 4.5))


def hat_straw():
    return (E(50, 58, 42, 10, "#e3b455", INK, 2.5) + P("M28 56q0-28 22-28t22 28z", "#d9a441", INK, 2.5)
            + P("M29 51q21 8 42 0", "none", RED, 4.5) + P("M36 36q14 5 28 0M32 44q18 6 36 0", "none", "#a8792a", 1.5))


def hat_turban():
    return (P("M20 56q-2-26 30-28q32 2 30 28q-30 12-60 0z", "#fffaf0", INK, 2.5)
            + P("M24 46q26-14 52 0M22 54q28-10 56 0M34 33q16 6 32 0", "none", "#cfc8b8", 2)
            + P("M44 30q6-10 14-4q-4 8-14 4z", "#fffaf0", INK, 2))


# ---------- html helpers ----------

CHIP = ("box-sizing: border-box; display: flex; align-items: center; justify-content: center; gap: 6px; padding: 0 10px; "
        "border: 2.5px solid #2b1a10; border-radius: 18px; background: #fff4dc; box-shadow: 0 3px 0 rgba(43, 26, 16, 0.3); "
        "font-weight: 800; font-size: 14px; line-height: 20px; white-space: nowrap")


def chip(left, top, w, inner, h=36, extra=""):
    return (f'<div style="position: absolute; left: {f(left)}px; top: {f(top)}px; width: {f(w)}px; height: {h}px; '
            f'{CHIP}{extra}">{inner}</div>')


def rbtn(left, top, size, label, inner, bg=CREAM, extra=""):
    return (f'<button type="button" aria-label="{label}" style="position: absolute; left: {f(left)}px; top: {f(top)}px; '
            f'width: {size}px; height: {size}px; padding: 0; box-sizing: border-box; display: flex; align-items: center; '
            f'justify-content: center; border: 2.5px solid #2b1a10; border-radius: {size // 2}px; background: {bg}; '
            f'box-shadow: 0 3px 0 rgba(43, 26, 16, 0.3); color: #2b1a10; cursor: pointer{extra}">{inner}</button>')


def bar(pct, color, w=None):
    ws = f"width: {w}px; " if w else "flex-grow: 1; "
    return (f'<span style="{ws}height: 10px; box-sizing: border-box; display: block; border: 1.5px solid #2b1a10; '
            f'border-radius: 5px; background: #e3d3b3; overflow: hidden"><span style="display: block; width: {pct}%; '
            f'height: 7px; background: {color}"></span></span>')


def coin_svg(sz=18):
    return svg(sz, sz, "0 0 20 20", E(10, 13, 7.5, 4, YEL_D, INK, 1.5) + E(10, 9, 7.5, 4, YEL, INK, 1.5))


def star_svg(sz=16, fill="#f0b400"):
    return svg(sz, sz, "0 0 40 40", P(STAR, fill, INK, 3))


def heart_svg(sz=14, fill="#d6402f"):
    return svg(sz, sz, "0 0 24 24", P(HEART, fill, INK, 1.8))


def hourglass_svg(sz=16):
    return svg(sz, sz, "0 0 24 24", P("M7 3h10q0 6-5 9q5 3 5 9H7q0-6 5-9q-5-3-5-9z", "#eaf6f8", INK, 2)
               + P("M9.5 19q1-3 2.5-4q1.5 1 2.5 4z", YEL_D) + P("M5 3h14M5 21h14", "none", INK, 2.5))


def gear_svg(sz=22):
    return svg(sz, sz, "0 0 22 22", C(11, 11, 3.2, "none", INK, 2)
               + P("M11 2v3M11 17v3M2 11h3M17 11h3M4.6 4.6l2.2 2.2M15.2 15.2l2.2 2.2M17.4 4.6l-2.2 2.2M6.8 15.2l-2.2 2.2", "none", INK, 2))


def chev_svg():
    return svg(18, 18, "0 0 18 18", P("M7 3l6 6-6 6", "none", INK, 3))


def x_svg():
    return svg(16, 16, "0 0 16 16", P("M3 3l10 10M13 3L3 13", "none", INK, 3))


def sbtn(label, spr, lw, lh, x, bottom, s):
    w, h = lw * s, lh * s
    bw, bh = max(w, 44), max(h, 44)
    return (f'<button type="button" aria-label="{label}" style="position: absolute; left: {f(x - (bw - w) / 2)}px; '
            f'top: {f(bottom - bh)}px; width: {f(bw)}px; height: {f(bh)}px; padding: 0; border: 0; background: transparent; '
            f'display: flex; align-items: flex-end; justify-content: center; cursor: pointer">'
            f'{svg(w, h, f"0 0 {lw} {lh}", spr)}</button>')


def locked(x, bottom, spr, lw, lh, s, label):
    w, h = lw * s, lh * s
    body = f'<g opacity=".55">{spr}</g>' + lock_badge(lw / 2, lh / 2, 11 / s)
    return svg(w, h, f"0 0 {lw} {lh}", body, f"position: absolute; left: {f(x)}px; top: {f(bottom - h)}px; display: block", label=label)


def avatar_btn(left, top, label, level):
    return (f'<button type="button" aria-label="{label}" style="position: absolute; left: {left}px; top: {top}px; width: 48px; '
            f'height: 48px; padding: 0; box-sizing: border-box; display: flex; align-items: center; justify-content: center; '
            f'border: 2.5px solid #2b1a10; border-radius: 24px; background: #8f2416; box-shadow: 0 3px 0 rgba(43, 26, 16, 0.3); cursor: pointer">'
            f'{avatar_img(43)}'
            f'<span style="position: absolute; left: -6px; bottom: -6px; width: 22px; height: 22px; box-sizing: border-box; display: flex; '
            f'align-items: center; justify-content: center; border: 2px solid #2b1a10; border-radius: 11px; background: #ffc94a; '
            f'color: #2b1a10; font-weight: 800; font-size: 12px; line-height: 16px">{level}</span></button>')


def full_scene(body, w=844, h=390):
    return svg(w, h, f"0 0 {w} {h}", body, "position: absolute; left: 0; top: 0; display: block")


# >>> kitchen2 sprites (sandwich gameplay on the foul cart): bread halves, cooked-food plates, cookers, prep plates, cart
BREAD, BREAD_D, BREAD_L = "#e2b469", "#c2903f", "#f6e3b4"
FOUL, FOUL_L, FOUL_D, FOUL_OIL = "#9c6a33", "#c59458", "#6b4520", "#edc25a"
EGG_W, EGG_Y = "#fffdf6", "#f5c842"
TAAM, TAAM_L, TAAM_D = "#9a6428", "#c08a46", "#6f4518"
FRY = "#ffe08a"
ENAMEL, ENAMEL_RIM = "#fbfaf4", "#2b4a8a"
ALU, ALU_D, ALU_L = "#cfd6da", "#aab4ba", "#eef2f4"
PAN_K = "#3d3a38"
OK_GREEN, OK_GREEN_D = "#2e9e5b", "#1f6b3d"
CART_G, CART_GD, CART_GL = "#1f6b3a", "#165030", "#2f8a4c"   # the cart's painted wood
ZINC, ZINC_L, ZINC_D = "#bcc7cc", "#cfd8dc", "#98a5ab"       # the zinc sheet of its worktop
SIGN_FONT = "Lalezar, 'Baloo Bhaijaan 2', 'Segoe UI', sans-serif"
FILLINGS = ("foul", "egg", "taameya", "fries")


_sid = [0]


def _clip(shape):
    """A clipPath holding one shape; returns (id, markup)."""
    _sid[0] += 1
    i = f"k2c{_sid[0]}"
    return i, f'<clipPath id="{i}">{shape}</clipPath>'


def egg(cx, cy, rx, ry, sw=2):
    """A boiled egg with hand shading: a warm shadow crescent low-right, a lit body up-left and a gloss spot."""
    i, cp = _clip(f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(rx)}" ry="{f(ry)}"/>')
    s = cp + E(cx, cy, rx, ry, "#e2d6bd")
    s += f'<g clip-path="url(#{i})">' + E(cx - rx * .2, cy - ry * .18, rx * .96, ry * .96, EGG_W)
    s += E(cx + rx * .35, cy + ry * .78, rx * .9, ry * .35, "#cdbf9f", op=.55) + "</g>"
    s += E(cx - rx * .38, cy - ry * .42, rx * .26, ry * .2, "#ffffff")
    s += E(cx, cy, rx, ry, "none", INK, sw)
    return s


def shaded_disc(cx, cy, rx, ry, col, lit, dark, sw=2, specks=True):
    """A fried disc (ta'meya) with a dark underside crescent, a lit top and crunchy specks."""
    i, cp = _clip(f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(rx)}" ry="{f(ry)}"/>')
    s = cp + E(cx, cy, rx, ry, dark)
    s += f'<g clip-path="url(#{i})">' + E(cx - rx * .06, cy - ry * .14, rx * .98, ry * .94, col)
    s += E(cx - rx * .2, cy - ry * .5, rx * .62, ry * .34, lit, op=.9) + "</g>"
    if specks:
        for dx, dy, c in ((-.35, .25, dark), (.3, .1, dark), (.05, .45, dark), (-.1, -.2, "#f6e2a8"), (.42, -.3, "#f6e2a8"), (-.5, -.05, "#3f7a2a")):
            s += C(cx + rx * dx, cy + ry * dy, max(0.55, rx * .085), c)
    s += E(cx, cy, rx, ry, "none", INK, sw)
    return s


def fry_stick(d, sw, burnt=False):
    """Fries along path d: outline, golden body, a deeper underside line and a pale top line."""
    body, under, top = ("#4a3524", "#2e2118", "#5c4430") if burnt else (FRY, "#e6a93a", "#fff3c4")
    return (P(d, "none", INK, sw * 1.75) + P(d, "none", under, sw) + P(d, "none", body, sw * .72, extra=' transform="translate(0 -.35)"')
            + P(d, "none", top, sw * .22, extra=' transform="translate(-.3 -.9)"'))


def T(x, y, s, size=10, fill=INK, weight=800):
    return (f'<text x="{f(x)}" y="{f(y)}" font-size="{f(size)}" font-weight="{weight}" fill="{fill}" '
            f'text-anchor="middle">{s}</text>')


def TS(x, y, s, size=12, fill=CREAM):
    """Sign-painter text: the display face, for the phrases painted on the cart."""
    return (f'<text x="{f(x)}" y="{f(y)}" font-family="{SIGN_FONT}" font-size="{f(size)}" font-weight="400" fill="{fill}" '
            f'text-anchor="middle" direction="rtl">{s}</text>')


def timer_ring(cx, cy, pct, color=RED, r=10):
    """Small round timer: a cream disc with an arc that grows clockwise from the top; a tick when full."""
    s = C(cx, cy, r, CREAM, "#e3d3b3", 4)
    if pct >= 1:
        return s + C(cx, cy, r, "none", OK_GREEN, 4) + P(f"M{f(cx - 4.5)} {f(cy + 0.5)}l3 3L{f(cx + 5)} {f(cy - 3.5)}", "none", OK_GREEN_D, 2.5)
    if pct > 0:
        a = math.radians(360 * pct - 90)
        x, y = cx + r * math.cos(a), cy + r * math.sin(a)
        s += P(f"M{f(cx)} {f(cy - r)}A{r} {r} 0 {1 if pct > 0.5 else 0} 1 {f(x)} {f(y)}", "none", color, 4)
    return s


def bean(cx, cy, rot=0, k=1.0):
    """One fava bean in the foul: a pale oval with its dark seam."""
    return (f'<g transform="rotate({rot} {f(cx)} {f(cy)})">' + E(cx, cy, 3.5 * k, 2.2 * k, FOUL_L, FOUL_D, 0.9)
            + P(f"M{f(cx - 1.8 * k)} {f(cy)}h{f(3.6 * k)}", "none", FOUL_D, 0.9) + "</g>")


def half_loaf(fill=(), sw=2.5):
    """64x46: half a baladi loaf lying open towards the viewer, the way it is handed over: the top layer lifted,
    the filling on the bottom layer. Fillings are a set: any of foul, egg (crumbled), taameya, fries."""
    whole = "M3 28.5C8 14.5 20 7.5 32 7.5C44 7.5 56 14.5 61 28.5C55 39.5 44 43.5 32 43.5C20 43.5 9 39.5 3 28.5Z"
    lip_up = "M3 28.5C13 21 22 18 32 18C42 18 51 21 61 28.5"
    lip_dn = "M3 28.5C13 36.6 22 39.6 32 39.6C42 39.6 51 36.6 61 28.5"
    s = E(32, 43.4, 24, 3.2, INK, op=.14)
    # the whole half as one almond; what shows below the lower lip is the crust of the bottom layer
    s += P(whole, BREAD, INK, sw) + P("M61 28.5C55 39.5 44 43.5 32 43.5C41 42 50 37.4 55.5 31Z", BREAD_D)
    # the open mouth: crumb of the bottom layer, darker at the back under the lifted layer
    s += P(lip_up + "C51 36.6 42 39.6 32 39.6C22 39.6 13 36.6 3 28.5Z", "#f1dcaa")
    s += P(lip_up + "C51 25 42 23.4 32 23.4C22 23.4 13 25 3 28.5Z", "#a8742f")
    s += P(lip_dn, "none", INK, sw * 0.7)
    if "foul" in fill:
        s += P("M8.5 29C16 24.6 24 23 32 23C40 23 48 24.6 55.5 29C48 35.6 41 37.8 32 37.8C23 37.8 16 35.6 8.5 29Z", FOUL, FOUL_D, 1.2)
        s += bean(19, 30, -12) + bean(30, 33.8, 8) + bean(42, 31.8, -6) + bean(35.5, 27.2, 14) + bean(25, 26.6, -4, 0.9)
        s += P("M46 28q3 .6 4.4 2.2M13.5 29.2q2-1.6 4.4-1.8", "none", FOUL_OIL, 1.4)
    if "egg" in fill:   # crumbled boiled egg: white chunks and yolk bits, on the left
        for d in ("M10.5 28.2l5.4-3.4 4.2 2.2-.8 4.4-5.6 1.2z", "M19.6 24.4l5.2-1 2.8 3-2.6 3.4-5-.8z", "M17 32.6l4.6-1.8 3.8 2.6-2.4 3.2-5 -1z",
                  "M26.4 28.8l4.2.6 1 3.6-3.6 1.8-3-2.2z"):
            s += P(d, EGG_W, INK, 1.1)
        s += C(15.4, 29.2, 2.2, EGG_Y, "#c9951f", 0.8) + C(23.4, 26.6, 1.9, EGG_Y, "#c9951f", 0.8) + C(21.2, 34, 1.7, EGG_Y, "#c9951f", 0.8)
        s += C(28.6, 31.4, 1.4, EGG_Y)
    if "taameya" in fill:   # two fried discs, in the middle
        for cx, cy, rx, ry in ((36.5, 28.4, 7, 5.4), (45.5, 30.8, 6.4, 4.8)):
            s += shaded_disc(cx, cy, rx, ry, TAAM, TAAM_L, TAAM_D, 1.6)
    if "fries" in fill:   # fingers of fries sticking out over the lip, on the right
        d = "M41 28L57.5 35.5M45.5 31.4L58 41M39.5 32L50.5 42.5"
        s += fry_stick(d, sw * 1.25)
    # the lifted top layer, with its cut edge
    flap = "M3 28.5C8 14.5 20 7.5 32 7.5C44 7.5 56 14.5 61 28.5C51 21 42 18 32 18C22 18 13 21 3 28.5Z"
    s += P(flap, BREAD) + P("M61 28.5C51 21 42 18 32 18C41 16.6 51 19 57 23.4Q59.6 26 61 28.5Z", BREAD_D, op=.75)
    s += E(21, 14, 6, 2.2, "#c98f3f", op=.55) + E(37, 11.6, 5, 1.8, "#c98f3f", op=.5) + E(47, 16.4, 3.6, 1.5, "#c98f3f", op=.5)
    s += P("M9.5 20.6Q17 12.4 28 10.4", "none", BREAD_L, 2.2)
    s += P("M5.6 28C14 22 23 19.8 32 19.8C41 19.8 50 22 58.4 28", "none", "#f6e7bd", 1.8)
    s += P(lip_up, "none", INK, sw * 0.7) + P(whole, "none", INK, sw)
    return s


def loaf(sw=2.5):  # 64x40: a whole puffed baladi loaf
    s = E(32, 36, 26, 3.5, INK, op=.14)
    s += E(32, 22, 29, 13, BREAD) + P("M61 22A29 13 0 0 1 22 34.2Q46 33 61 22Z", BREAD_D)
    s += E(24, 17, 8, 3, "#c98f3f", op=.5) + E(41, 21, 6, 2.4, "#c98f3f", op=.5)
    s += P("M11 19Q23 10 40 11", "none", BREAD_L, 3)
    s += C(24, 24, 1.3, BREAD_D) + C(36, 19, 1.3, BREAD_D) + C(45, 26, 1.3, BREAD_D) + C(30, 29, 1.1, BREAD_D)
    s += E(32, 22, 29, 13, "none", INK, sw)
    return s


def cutting_board(on="half"):  # 100x60: board with the knife; on = "loaf" | "half" | None
    s = E(50, 56, 44, 3.5, INK, op=.14)
    s += R(4, 24, 92, 30, WOOD, INK, 2.5, rx=7) + P("M6 46H94V48Q94 54 88 54H12Q6 54 6 48Z", WOOD_D)
    s += R(4, 24, 92, 30, "none", INK, 2.5, rx=7)
    s += P("M22 31h26M18 38h40M56 31h14", "none", WOOD_D, 1.5) + C(13, 39, 3, WOOD_DD, INK, 1.5)
    if on == "loaf":
        s += G(10, 6, 0.86, loaf())
    elif on == "half":
        s += P("M44 13A20 15 0 0 0 44 43Z", BREAD, INK, 2.5) + P("M43 16V40", "none", BREAD_L, 3)
        s += E(33, 27, 5, 6, "#c98f3f", op=.45)
        s += C(34, 24, 1.2, BREAD_D) + C(37, 33, 1.2, BREAD_D) + C(31, 31, 1.1, BREAD_D)
    # knife lying across the right half of the board: blade, then the handle
    s += P("M52 30L80 16L84 22L58 38Q52 37 52 30Z", STEEL_L, INK, 2) + P("M57 31L80 20", "none", "#ffffff", 1.6)
    s += P("M82 18L95 11", "none", INK, 8.5) + P("M82 18L95 11", "none", "#5a3a22", 4.8)
    return s


def boil_pot(state="boil", pct=0.6, timer=True, eggs=2):  # 76x70: aluminium pot; state = "idle" | "boil" | "ready"
    s = E(38, 66, 30, 3.6, INK, op=.14) + R(14, 59, 48, 6, PAN_K, INK, 2, rx=3)
    body = "M10 28V50Q10 61 38 61T66 50V28Z"
    s += P(body, ALU) + P("M52 28V59.6Q66 57.6 66 50V28Z", ALU_D) + P("M15.5 33V50", "none", ALU_L, 3) + P(body, "none", INK, 2.5)
    s += P("M10 35H3.5V43H10M66 35H72.5V43H66", ALU_D, INK, 2.2)
    s += E(38, 28, 28, 8, ALU_D, INK, 2.5) + E(38, 28.6, 24, 6, "#8fc7d8")
    if state != "idle":
        if eggs >= 3:
            s += egg(24, 27.5, 6, 7.4) + egg(38, 25.8, 6, 7.4) + egg(52, 27.5, 6, 7.4)
        else:
            s += egg(30, 26.5, 6, 7.4) + egg(46, 27.5, 6, 7.4)
        s += P("M15 30.6Q38 38.6 61 30.6Q38 35.4 15 30.6Z", "#8fc7d8") + P("M20 31.4Q38 36.6 56 31.4", "none", "#bfe3ee", 1.6)
        s += E(38, 28, 28, 8, "none", INK, 2.5)
    if state == "boil":
        s += C(22, 29.5, 1.5, "none", "#ffffff", 1.2) + C(54, 30, 1.4, "none", "#ffffff", 1.2) + C(38, 32.4, 1.3, "none", "#ffffff", 1.2)
        s += P("M28 14q-4 -5 0 -10M40 14q4 -5 0 -10", "none", "#aab8c0", 2.5)
        if timer:
            s += timer_ring(63, 12, pct, TEAL)
    elif state == "ready" and timer:
        s += timer_ring(63, 12, 1.0)
    return s


def taameya_disc(cx, cy, rx=8, ry=5.6, col=TAAM, top=TAAM_L, sw=2):
    if col == TAAM:
        return shaded_disc(cx, cy, rx, ry, TAAM, TAAM_L, TAAM_D, sw)
    return shaded_disc(cx, cy, rx, ry, col, top, "#1c130d", sw, specks=False)


def fry_pan(kind, state="idle", pct=0.0, timer=True):  # 100x84: kind = "taameya" | "fries"; state = "idle" | "cook" | "ready" | "burnt"
    s = E(44, 73, 34, 3.6, INK, op=.14)
    s += P("M76 56l18 7", "none", INK, 9) + P("M76 56l18 7", "none", "#6b625c", 4.5)
    s += E(44, 52, 36, 19, PAN_K, INK, 2.5) + P("M10 55A36 19 0 0 0 78 55A36 15 0 0 1 10 55Z", "#262422")
    s += P("M14 46Q22 36 40 34", "none", "#6e6a66", 1.8)
    s += E(44, 50, 30, 14, YEL_D) + E(44, 52.5, 28, 11, "#d9921c", op=.45) + E(36, 46, 14, 5, "#f3c552")
    s += E(30, 44, 5, 1.4, "#fff3c4", op=.8) + E(56, 57, 3, 1, "#fff3c4", op=.6)
    if state != "idle":
        if kind == "fries":
            d = "M24 49l15 7M30 43l17 5M45 57l15-7M50 44l11 8M35 55l13-10M22 54l9-3"
            s += fry_stick(d, 4, state == "burnt")
        else:
            col, top = (TAAM, TAAM_L) if state != "burnt" else ("#2e2118", "#4a3524")
            for cx, cy in ((31, 46), (48, 44), (57, 53), (39, 56)):
                s += taameya_disc(cx, cy, 8, 5.6, col, top)
        s += C(66, 45, 2, "none", CREAM, 1.5) + C(20, 47, 1.8, "none", CREAM, 1.5)
    if state == "cook" and timer:
        s += timer_ring(86, 18, pct, RED)
    elif state == "ready" and timer:
        s += timer_ring(86, 18, 1.0)
    return s


def hold_plate(kind, n=0):  # 64x44: enamel plate that keeps cooked food; kind = "egg" | "taameya" | "fries"
    s = E(32, 40, 26, 3.2, INK, op=.14)
    s += E(32, 29, 29, 11.5, ENAMEL_RIM, INK, 2.5) + E(32, 28, 26, 9.6, ENAMEL) + E(32, 29.6, 17, 5.4, "#ecebe6")
    if n == 0:
        ghost, dash = "#a9a393", ' stroke-dasharray="3 2.4"'
        if kind == "egg":
            s += E(24, 24, 5.6, 7.2, "none", ghost, 1.6, extra=dash) + E(40, 24, 5.6, 7.2, "none", ghost, 1.6, extra=dash)
        elif kind == "taameya":
            s += E(23, 27, 7.4, 5, "none", ghost, 1.6, extra=dash) + E(41, 27, 7.4, 5, "none", ghost, 1.6, extra=dash)
        else:
            s += P("M17 30l10 -8M24 31l9 -8M33 31l9 -8M40 30l8 -7", "none", ghost, 2.2, extra=dash)
    for i in range(n):
        cx = 32 + (i - (n - 1) / 2) * (18 if n < 3 else 16)
        if kind == "egg":
            s += egg(cx, 22, 6.6, 8.6)
        elif kind == "taameya":
            s += taameya_disc(cx - 1, 26.5) + taameya_disc(cx + 2, 20.5, 7.4, 5.2)
        else:
            d = f"M{f(cx - 7)} 28l11 -9M{f(cx - 2)} 29.5l9 -7M{f(cx - 7)} 23.5l13 3.5M{f(cx + 2)} 19l4 9"
            s += fry_stick(d, 3)
    return s


def plate_food(kind, n=1, top=None):
    """What lies on a plate, drawn for a plate whose well is centred on (32, 30.5) and about 42 wide.
    kind = foul | taameya | eggs | eggplant | pickle | salad | None."""
    s = ""
    if kind == "foul":   # beans in their sauce, with a sheen of oil
        s += P("M12.5 30C13 21.6 22 19 32 19C42 19 51 21.6 51.5 30C46 35.4 39 37 32 37C25 37 18 35.4 12.5 30Z", FOUL, INK, 2)
        s += bean(20, 29, -14) + bean(29.5, 32.6, 6) + bean(41, 31, -8) + bean(36, 25.4, 12) + bean(26, 24.6, -2) + bean(45, 26.6, 20, 0.9)
        s += P("M16.5 26q3-2.6 6.4-3M43.6 33.4q2.6-.6 4.2-2.2", "none", FOUL_OIL, 1.5)
        s += P("M15 31.6C20 35 26 36.2 32 36.2C38 36.2 44 35 49 31.6", "none", FOUL_D, 1.6, op=.7)
        s += E(24, 23.6, 4.2, 1.3, "#ffffff", op=.45) + E(39, 22.8, 2.6, 0.9, "#ffffff", op=.4)
        if top == "tahini":
            s += P("M19 27.6q6.5 -5 13 0t13 0", "none", "#fffdf6", 3.4) + P("M19 27.6q6.5 -5 13 0t13 0", "none", "#e9dfc8", 0.8)
        elif top == "shatta":
            s += P("M19 27.6q6.5 -5 13 0t13 0", "none", "#f0492c", 3.2) + C(25, 31.4, 1.4, "#d6331c") + C(39, 22.8, 1.3, "#d6331c") + C(33, 33.6, 1.2, "#d6331c")
        elif top == "zeit":   # hot chili oil: a glossy orange-red pool spread on top, with chili flakes
            s += P("M17 27C20 23.2 26 22.4 32 22.6C38 22.4 44 23.2 47 27C43 30.6 38 31.6 32 31.6C26 31.6 21 30.6 17 27Z", "#e8541c", op=.82)
            s += P("M20 26.4C24 24.4 28 24 32 24.2", "none", "#ffb05a", 1.6, op=.9)
            for x, y in ((22, 27.4), (27, 25.4), (31, 29.2), (36, 25.8), (41, 28.2), (44, 26), (34.5, 27.4)):
                s += E(x, y, 0.9, 0.6, "#8e1d10")
            s += E(28, 24.6, 2.6, 0.8, "#ffffff", op=.55)
    elif kind == "taameya":
        s += taameya_disc(21.5, 28.4, 8.6, 6) + taameya_disc(42.5, 28.4, 8.6, 6) + taameya_disc(32, 31.4, 8.6, 6) + taameya_disc(32, 21.8, 8.6, 6)
    elif kind == "eggs":
        spots = {1: ((32, 23),), 2: ((24, 23), (40, 23)), 3: ((20, 25), (44, 25), (32, 20)),
                 4: ((16, 25), (48, 25), (27, 20), (38, 21))}[max(1, min(n, 4))]
        for cx, cy in spots:
            s += egg(cx, cy, 6.6, 8.6)
    elif kind == "eggplant":   # fried slices with red pepper and garlic
        for cx, cy, rot in ((20.5, 28.6, -12), (33.5, 31, 6), (44, 27, -6), (30, 23.4, 10)):
            s += (f'<g transform="rotate({rot} {cx} {cy})">' + E(cx, cy, 8, 4.8, "#4a2358", INK, 1.8) + E(cx, cy + .2, 5, 2.5, "#c9a86a")
                  + P(f"M{cx - 3} {cy + .2}h6", "none", "#a8854a", 0.9) + "</g>")
        s += P("M24 26.4l5 1.6M38 25l4.6-1.4M27 32.4l4.4.8", "none", "#d6331c", 2.2) + C(36.6, 28, 1.1, "#f6efd8") + C(23, 23.6, 1, "#f6efd8")
    elif kind == "pickle":   # pink turnip fingers, a green pepper
        for d, col in (("M15.5 29.4l13.5 -6", "#e8679a"), ("M22 33l15 -4", "#f08fb4"), ("M31 22.6l12.5 5", "#e8679a"), ("M19 23.4l9.5 5.4", "#f3a8c4")):
            s += P(d, "none", INK, 6.4) + P(d, "none", col, 3.8)
        s += P("M36 33.4q6 1.4 11-3.4", "none", INK, 5.6) + P("M36 33.4q6 1.4 11-3.4", "none", "#7da53f", 3.2)
    elif kind == "salad":   # tomato and cucumber dice, a wedge of lemon
        for cx, cy, col in ((21, 28, "#d6402f"), (29, 23.6, "#7da53f"), (37.6, 29, "#d6402f"), (44.6, 25, "#7da53f"),
                            (30.4, 31.4, "#7da53f"), (23.4, 22, "#d6402f"), (38, 22.4, "#d6402f")):
            s += R(cx - 3.4, cy - 3, 6.8, 6, col, INK, 1.5, rx=1.5)
        s += P("M41.5 33.6a5 5 0 0 1 8.6-3.6z", "#f5d34a", INK, 1.4)
    return s


def steel_plate(sw=2.5):
    """The round stainless plate of the cart, drawn in the 64x44 dish box (well centred on 32, 30.5)."""
    s = E(32, 41, 26, 3.2, INK, op=.14)
    s += E(32, 30, 29.5, 11.5, STEEL, INK, sw) + P("M3.4 32.6A29.5 11.5 0 0 0 60.6 32.6A29.5 9.6 0 0 1 3.4 32.6Z", STEEL_D)
    s += E(32, 30.2, 26, 9.6, "none", "#aab6bc", 0.9)
    s += E(32, 30.8, 22.5, 7.8, "#a3b0b7") + E(32, 31.8, 21.5, 6.8, "#ccd6db")
    s += P("M7 26.4q7.5 -6.2 19 -7", "none", "#ffffff", 2.2) + P("M40 20.2q7 .8 11.6 3.6", "none", "#ffffff", 1.4)
    return s


def dish(kind, n=1, top=None, sw=2.5):  # 64x44: food served on the steel plate
    return steel_plate(sw) + plate_food(kind, n, top)


def prep_spot(content="", selected=False, matched=False, locked_spot=False):
    """96x70: a prep plate, the round steel plate everything is put together on. content is drawn over it."""
    s = E(48, 64.4, 41, 4, INK, op=.14)
    if selected:
        s += E(48, 54, 47, 16.6, TEAL, op=.22) + E(48, 54, 47, 16.6, "none", TEAL, 3)
    if matched:
        s += E(48, 54, 47, 16.6, YEL, op=.55) + E(48, 54, 47, 16.6, "none", YEL_D, 3)
    body = (E(48, 54, 42, 13.4, STEEL, INK, 2.5) + P("M6.4 56.6A42 13.4 0 0 0 89.6 56.6A42 11.4 0 0 1 6.4 56.6Z", STEEL_D)
            + E(48, 54.2, 37.4, 11.4, "none", "#aab6bc", 0.9) + E(48, 55, 32, 9.2, "#a3b0b7") + E(48, 56.2, 31, 8, "#ccd6db")
            + P("M11.5 49.6q11 -7.4 28 -8.4", "none", "#ffffff", 2.6) + P("M58 42.4q10 1 17 4.4", "none", "#ffffff", 1.6))
    if locked_spot:
        return s + f'<g opacity=".5">{body}</g>' + lock_badge(48, 47, 12)
    s += body + content
    if matched:
        s += sparkle(9, 26, 7, YEL) + sparkle(88, 20, 6, YEL)
        s += C(83, 45, 9, "#d9f2d6", INK, 2) + P("M78.5 45.5l3.2 3.2L88 42", "none", OK_GREEN_D, 2.5)
    return s


def on_spot_sandwich(fill):
    return G(16, 8, 1, half_loaf(fill))


def on_spot_dish(kind, n=1, top=None):
    return G(8, 17.4, 1.25, plate_food(kind, n, top))


def ic_sandwich(fill):  # 24x24 order-paper picture of a half-loaf sandwich
    return G(0, 3.4, 0.375, half_loaf(fill, sw=4))


def ic_dish(kind, n=1, top=None):  # 24x24 order-paper picture of a plate
    return G(0, 3.75, 0.375, dish(kind, n, top, sw=4))


def ticket2_art(items, pat, color, guest=False):
    """Order paper, 52x168. Each item is a 24x24 picture, or (picture, count) to add a count badge."""
    s = P("M26 0V42", "none", INK, 1.5)
    s += P("M2 40H50V158L44 164L38 158L32 164L26 158L20 164L14 158L8 164L2 158Z", "#fffaf0",
           RED if guest else INK, 2.5 if guest else 2)
    s += R(21, 31, 10, 18, WOOD, INK, 1.5, rx=2) + P("M26 34v11", "none", WOOD_DD, 1.5)
    s += R(6, 50, 6, 102, "#efe4cc", INK, 1, rx=3) + R(6.5, 50 + 102 * (1 - pat), 5, 102 * pat, color, rx=2.5)
    for i, it in enumerate(items):
        pic, count = it if isinstance(it, tuple) else (it, None)
        s += G(16, 50 + i * 36, 1.25, pic)
        if count:
            s += C(42, 77 + i * 36, 7.5, YEL, INK, 1.5) + T(42, 80.8 + i * 36, count, 10.5)
    if guest:
        s += C(44, 44, 9, YEL, INK, 1.5) + G(37.5, 37.5, 0.54, P(HEART, "#d6402f"))
    return s


def ticket2(x, label, items, pat, color, guest=False):
    return svg(52, 168, "0 0 52 168", ticket2_art(items, pat, color, guest),
               f"position: absolute; left: {x}px; top: 46px; display: block", label=label)


# ---- the cart: painted panels, wheels and the pieces of the play screen that belong to it

def sign_panel(x, y, w, h, text, size, frame=2, fill=None, ink=None):
    """A painted panel of the cart: red, framed in yellow, with a phrase in cream."""
    fill, ink = fill or RED, ink or CREAM
    return (R(x, y, w, h, fill, YEL, frame, rx=min(3, h / 5)) + R(x - frame / 2, y - frame / 2, w + frame, h + frame, "none", INK, 1, rx=min(4, h / 4))
            + TS(x + w / 2, y + h / 2 + size * 0.25, text, size, ink))


def lozenge(cx, cy, r=3.2, fill=None):
    return P(f"M{f(cx - r)} {f(cy)}L{f(cx)} {f(cy - r)}L{f(cx + r)} {f(cy)}L{f(cx)} {f(cy + r)}Z", fill or YEL)


RAIL_Y, RAIL_H = 208, 28
RAIL_SIGNS = ((16, 104, "صلّي على النبي"), (150, 124, "الصبر مفتاح الفرج"), (304, 100, "يا ولي النعم"),
              (434, 104, "بالهنا والشفا"), (568, 100, "رزقي على الله"))


def cart_rail(W=844):
    """The cart's painted back board, between the customers and the worktop."""
    y, h = RAIL_Y, RAIL_H
    s = R(0, y, W, h, CART_G) + P(f"M0 {y + 3.6}H{W}M0 {y + h - 3.6}H{W}", "none", YEL, 1.4)
    prev = None
    for x, w, text in RAIL_SIGNS:
        s += sign_panel(x, y + 6, w, h - 12, text, 12)
        if prev is not None:
            s += lozenge((prev + x) / 2, y + h / 2, 3.4)
        prev = x + w
    s += lozenge(prev + 15, y + h / 2, 3.4) + lozenge(prev + 30, y + h / 2, 2.4, CREAM)
    s += P(f"M0 {y}H{W}M0 {y + h}H{W}", "none", INK, 2.5)
    return s


def cart_canopy(W=844):
    """The board over the cart, behind the HUD: painted green boards with a yellow scalloped edge."""
    s = R(0, 0, W, 40, CART_G) + P("".join(f"M{x} 0V40" for x in range(56, W, 56)), "none", CART_GD, 1.5)
    s += P(f"M0 3.4H{W}M0 36.6H{W}", "none", YEL, 1.4)
    return s + scallops(0, 40, W, 42, 6, YEL)


def play2_front(marks, W=844):
    """Front layer of the play screen: the cart's top board, its painted back board and its zinc worktop.
    marks = (centre x, half width) of the sprites that need a shadow on the worktop."""
    top = RAIL_Y + RAIL_H
    sc = cart_canopy(W)
    sc += R(0, top, W, 390 - top, ZINC)
    sc += P(f"M211 {top}V384M422 {top}V384M633 {top}V384", "none", ZINC_D, 1.5)
    sc += "".join(C(x, y, 1.6, ZINC_D) for x in (211, 422, 633) for y in (252, 288, 324, 360))
    sc += cart_rail(W)
    sc += R(0, 383, W, 7, CART_G) + P("M0 386.6H844", "none", YEL, 1.4) + P("M0 383H844", "none", INK, 2.5)
    for cx, rx in marks:
        sc += E(cx, 299, rx, 4.5, INK, op=.16)
    return sc


def spoked_wheel(cx, cy, r, spokes=12):
    """A cart wheel: red rim, yellow spokes, green hub."""
    s = C(cx, cy, r, RED, INK, 3) + C(cx, cy, r * 0.8, CREAM, INK, 2) + C(cx, cy, r * 0.8, "#f4e3bd")
    d = ""
    for i in range(spokes):
        a = math.pi * 2 * i / spokes + 0.13
        d += f"M{f(cx + r * 0.2 * math.cos(a))} {f(cy + r * 0.2 * math.sin(a))}L{f(cx + r * 0.74 * math.cos(a))} {f(cy + r * 0.74 * math.sin(a))}"
    s += P(d, "none", INK, r * 0.13) + P(d, "none", YEL, r * 0.07)
    s += C(cx, cy, r * 0.8, "none", INK, 2) + C(cx, cy, r * 0.9, "none", "#8f2416", 1.2)
    s += C(cx, cy, r * 0.24, CART_G, INK, 2.5) + C(cx, cy, r * 0.1, YEL, INK, 1.5)
    return s


# ---- cart drawing (from cart_block.py)
def produce_tomato(cx, by, r=6):
    return (C(cx, by - r, r, "#d6402f", INK, 1.6) + P(f"M{f(cx - 2.6)} {f(by - 2 * r + .6)}l2.6 1.8 2.6-1.8", "none", "#3f7a36", 1.6)
            + C(cx - r * .35, by - r * 1.25, r * .22, "#f08a7a"))


def produce_lemon(cx, by):
    return E(cx, by - 4.6, 6, 4.6, "#f5d34a", INK, 1.6) + P(f"M{f(cx - 3)} {f(by - 6.4)}q2.6-1.4 5-.4", "none", "#fff0a8", 1.4)


def produce_onion(cx, by):
    return (P(f"M{f(cx)} {f(by - 12.4)}q6.4 3.4 5.6 8.4q-1 4-5.6 4t-5.6-4q-.8-5 5.6-8.4z", "#c0629a", INK, 1.6)
            + P(f"M{f(cx)} {f(by - 12)}v11", "none", "#e3a4c8", 1.2) + P(f"M{f(cx - 1.6)} {f(by - 15)}l1.6 3 1.6-3", "none", "#8a6a3a", 1.4))


def produce_pepper(cx, by, flip=1):
    d = f"M{f(cx - 7 * flip)} {f(by - 3)}q{f(4 * flip)} -7 {f(13 * flip)} -6.4"
    return P(d, "none", INK, 6.4) + P(d, "none", "#5f9a3a", 3.8) + P(f"M{f(cx + 6 * flip)} {f(by - 9.4)}l{f(2.4 * flip)} -2.6", "none", "#3f7a36", 2)


def foul_cart():
    """340x270: the foul cart whole, seen from the street. An original drawing of the traditional cart:
    green painted wood, red panels framed in yellow with phrases, spoked wheels, a shelf of produce over the worktop."""
    s = E(170, 263, 150, 6.5, INK, op=.14)
    # push handle, then the under beam
    s += P("M296 144H327", "none", INK, 8) + P("M296 144H327", "none", WOOD, 4.4) + R(322, 139.5, 12, 9, RED, INK, 2, rx=4)
    s += R(58, 190, 224, 8, WOOD_DD, INK, 2)
    # uprights with red rings and finials, the top board with its scalloped edge and the name sign
    for x in (48, 284):
        s += R(x, 34, 8, 84, YEL, INK, 2) + R(x - 1.5, 50, 11, 4, RED, INK, 1.2) + R(x - 1.5, 96, 11, 4, RED, INK, 1.2)
        s += P(f"M{x + 2} 34V116", "none", "#ffe9a8", 1.5)
        s += C(x + 4, 19, 5, RED, INK, 2) + P(f"M{x + 4} 14v-5", "none", INK, 2)
    s += R(38, 24, 264, 10, CART_G, INK, 2.5) + P("M40 27.6H300", "none", YEL, 1.4) + scallops(44, 34, 252, 21, 3.2, YEL, 1.6)
    s += sign_panel(108, 2, 124, 21, "مائدة عم إبراهيم", 14.5)
    # lantern on a bracket at the left end
    s += P("M40 29H26v4", "none", INK, 2) + G(20.5, 32, 0.46, lantern())
    # the shelf and what stands on it
    s += R(44, 66, 252, 6, YEL, INK, 2) + P("M46 68.4H294", "none", "#ffe9a8", 1.2)
    s += produce_tomato(72, 66) + produce_tomato(85, 66) + produce_tomato(78.5, 56.4)
    s += produce_lemon(104, 66) + produce_lemon(117, 66) + produce_lemon(110.5, 58.6)
    s += produce_onion(136, 66) + produce_onion(149, 66)
    s += produce_pepper(170, 66) + produce_pepper(192, 66)
    s += R(206, 60, 62, 6, "#b9a98a", INK, 1.6, rx=2) + "".join(E(213 + i * 9.6, 57, 4, 5.2, EGG_W, INK, 1.4) for i in range(6))
    # what stands on the worktop: the boiling pot, the foul pot with its cup, loaves, plates, the pickle jar
    s += G(60, 116 - 70 * 0.56, 0.56, boil_pot("idle")) + G(104, 116 - 84 * 0.6, 0.6, pot_cup())
    for i in range(3):
        s += G(172, 116 - 40 * 0.52 - i * 5.4, 0.52, loaf())
    for i in range(3):
        s += G(208, 118 - 44 * 0.5 - i * 3.6, 0.5, steel_plate())
    s += G(248, 116 - 84 * 0.5, 0.5, pickle_jar())
    # the zinc worktop, then the painted body with its signs
    s += R(34, 116, 272, 10, ZINC, INK, 2.5, rx=2) + P("M38 119.4H302", "none", ZINC_L, 1.6)
    s += R(44, 126, 252, 64, CART_G, INK, 2.5) + R(48.5, 130.5, 243, 55, "none", YEL, 1.2, rx=2)
    s += scallops(44, 126, 252, 28, 2.6, YEL, 1.4)
    s += sign_panel(64, 135.5, 212, 21, "يا ولي النعم", 15.5)
    s += lozenge(86, 146, 4) + lozenge(254, 146, 4) + lozenge(98, 146, 2.4, CREAM) + lozenge(242, 146, 2.4, CREAM)
    s += sign_panel(215, 163, 71, 19, "صلّي على النبي", 10.5, 1.6) + sign_panel(148, 163, 61, 19, "بالهنا والشفا", 10.5, 1.6)
    s += sign_panel(54, 163, 88, 19, "الصبر مفتاح الفرج", 10.5, 1.6)
    # wheels
    s += spoked_wheel(96, 224, 38) + spoked_wheel(244, 224, 38)
    return s


def cart_part_post():  # 80x82: an upright of the cart with its red rings, the top board and the finial
    return (R(36, 26, 8, 54, YEL, INK, 2) + P("M38 26V80", "none", "#ffe9a8", 1.5) + R(34.5, 40, 11, 4, RED, INK, 1.2) + R(34.5, 66, 11, 4, RED, INK, 1.2)
            + C(40, 12, 6, RED, INK, 2) + P("M40 6V1", "none", INK, 2) + R(14, 18, 52, 9, CART_G, INK, 2.2) + P("M16 21.4H64", "none", YEL, 1.3))


def cart_part_edge():  # 80x82: the two scalloped edges, under the top board and under the worktop
    return (R(2, 16, 76, 12, CART_G, INK, 2.2) + P("M4 20H76", "none", YEL, 1.4) + scallops(4, 28, 72, 6, 4, YEL, 1.6)
            + R(2, 50, 76, 9, ZINC, INK, 2.2, rx=2) + P("M5 53H75", "none", ZINC_L, 1.5) + R(6, 59, 68, 14, CART_G, INK, 2.2) + scallops(6, 59, 68, 8, 2.6, YEL, 1.4))


def cart_part_shelf():  # 80x82: a length of the yellow shelf with produce on it
    return (R(2, 56, 76, 6, YEL, INK, 2) + P("M4 58.4H76", "none", "#ffe9a8", 1.2) + produce_tomato(14, 56) + produce_tomato(27, 56)
            + produce_tomato(20.5, 46.4) + produce_lemon(42, 56) + produce_onion(57, 56) + produce_pepper(69, 56, -1))
# ---- end of cart drawing


def play2_layout():
    """Everything that sits on the worktop: (label, sprite, design w, design h, x, scale).
    Cooking row on y=300, right to left: the cooker, then the plate its food comes out on. Prep row on y=382."""
    cook = [
        ("طبق البيض: فاضي", hold_plate("egg", 0), 64, 44, 10, 0.9),
        ("حلّة السلق: بيضتين على النار", boil_pot("boil", 0.6), 76, 70, 70, 1),
        ("طبق الطعمية: فيه حصة", hold_plate("taameya", 1), 64, 44, 150, 0.9),
        ("طاسة الطعمية: فاضية، المسها تبدأ القلي", fry_pan("taameya", "idle"), 100, 84, 210, 0.8),
        ("طبق البطاطس: فاضي", hold_plate("fries", 0), 64, 44, 294, 0.9),
        ("طاسة البطاطس: استوت، المسها تطلّع الحصتين في الطبق", fry_pan("fries", "ready"), 100, 84, 354, 0.8),
        ("طشت البتنجان", eggplant_plate(), 100, 84, 435, 0.66),
        ("برطمان المخلل", pickle_jar(), 70, 84, 503, 0.7),
        ("السلطة", salad_bowl(), 100, 84, 554, 0.62),
        ("الطحينة", tahini_bowl(), 100, 84, 617, 0.58),
        ("الشطة بزيت", shatta_bottle(), 64, 84, 677, 0.66),
        ("قدرة الفول والكوز", pot_cup(), 100, 84, 724, 1.1),
    ]
    prep = [
        ("ارمي الغلط أو المحروق", bin_basket(), 56, 60, 24, 1),
        ("وجبات الخير، باقي ٣", charity(), 70, 62, 118, 1),
        ("لوح التقطيع: نص رغيف مستني طبق فاضي، والسكينة تقسم الرغيف نصّين", cutting_board("half"), 100, 60, 636, 1),
        ("سبت العيش: المسه ينزل رغيف على اللوح", bread_basket(), 100, 84, 746, 0.86),
    ]
    spots = [  # x, label, sprite, selected
        (336, "طبق فول بالطحينة جاهز ومطابق لطلب جدّو، المسه يتقدّم", prep_spot(on_spot_dish("foul", top="tahini"), matched=True), False),
        (434, "طبق فيه بيضتين من تلاتة لطلب الضيفة", prep_spot(on_spot_dish("eggs", 2)), False),
        (532, "طبق التحضير المختار: نص رغيف فيه طعمية، ناقصه بيض", prep_spot(on_spot_sandwich(("taameya",)), selected=True), True),
    ]
    return cook, prep, spots


PREP_BOTTOM, PREP_TOP, LOCKED_SPOT_X = 382, 312, 234


def play2_tickets():  # x, label, items, patience 0..1, patience colour, guest
    return [
        (64, "طلب جدّو: طبق فول بالطحينة ورغيفين", [ic_dish("foul", top="tahini"), (ic_bread(), "٢")], 0.7, "#2e9e5b", False),
        (244, "طلب الضيفة: طبق تلات بيضات وأربع أرغفة", [(ic_dish("eggs", 2), "٣"), (ic_bread(), "٤")], 0.9, "#2e9e5b", True),
        (424, "طلب التلميذ: نص بيض بالطعمية", [ic_sandwich(("egg", "taameya"))], 0.35, "#f08a2e", False),
    ]


def play2():
    W = 844
    cook, prep, spots = play2_layout()
    sc = play_wall(W)
    for key, cxp in (("geddo", 180.5), ("sitt", 360.5), ("telmeez", 540.5)):  # they look towards the cook on the right
        sc += cast_fig(key, cxp, 302, 0.78, look=(1.8, 0.4))
    front = play2_front([(x + lw * s / 2, lw * s * 0.42) for label, spr, lw, lh, x, s in cook[6:]], W)

    h = full_scene(sc) + img("point", 680, 62, 204, "عم إبراهيم بينادي على الزباين", flip=True) + full_scene(front)
    for x, label, items, pat, color, guest in play2_tickets():
        h += ticket2(x, label, items, pat, color, guest)
    for label, spr, lw, lh, x, s in cook:
        h += sbtn(label, spr, lw, lh, x, 300, s)
    for label, spr, lw, lh, x, s in prep:
        h += sbtn(label, spr, lw, lh, x, PREP_BOTTOM, s)
    h += (f'<span style="position: absolute; left: 176px; top: 314px; height: 22px; padding: 0 7px; box-sizing: border-box; '
          f'display: flex; align-items: center; border: 2px solid {INK}; border-radius: 11px; background: {YEL}; font-weight: 800; '
          f'font-size: 12px; line-height: 16px; direction: ltr">×٣</span>')
    h += svg(96, 70, "0 0 96 70", prep_spot(locked_spot=True),
             f"position: absolute; left: {LOCKED_SPOT_X}px; top: {PREP_TOP}px; display: block", label="طبق تحضير رابع، يتفتح بالترقية")
    for x, label, spr, sel in spots:
        h += (f'<button type="button" aria-label="{label}" aria-pressed="{"true" if sel else "false"}" style="position: absolute; '
              f'left: {x}px; top: {PREP_TOP}px; width: 96px; height: 70px; padding: 0; border: 0; background: transparent; cursor: pointer">'
              f'{svg(96, 70, "0 0 96 70", spr)}</button>')
    h += rbtn(784, 2, 44, "إيقاف مؤقت", svg(18, 18, "0 0 18 18", P("M5 3v12M13 3v12", "none", INK, 4)))
    h += chip(676, 4, 100, coin_svg(18) + "<span>١٢٠</span>")
    h += chip(506, 4, 162, hourglass_svg(16) + bar(60, YEL_D))
    h += chip(352, 4, 146, '<span>اتأكّلوا</span><span style="direction: ltr">٧/٢٠</span>')
    h += chip(216, 4, 128, heart_svg(14) + '<span>ضيوف</span><span style="direction: ltr">٢/٥</span>')
    h += chip(16, 4, 192, "<span>البركة</span>" + bar(70, TEAL_D))
    h += (f'<div style="position: absolute; left: 566px; top: 50px; height: 34px; padding: 0 12px; box-sizing: border-box; '
          f'display: flex; align-items: center; border: 2.5px solid {INK}; border-radius: 14px; background: {CREAM}; color: {RED}; '
          f'font-family: {DISPLAY}; font-size: 18px; line-height: 26px; white-space: nowrap">يا ولي النعم!</div>')
    return "L-Play.dc.html", "مائدة عم إبراهيم: اللعب بالعرض", "#ecd9ae", h
# <<< kitchen2 sprites


# ---------- board 1: gameplay ----------

def ticket(x, label, icons, pat, color, guest=False):
    s = P("M26 0V42", "none", INK, 1.5)
    s += P("M2 40H50V158L44 164L38 158L32 164L26 158L20 164L14 158L8 164L2 158Z", "#fffaf0",
           RED if guest else INK, 2.5 if guest else 2)
    s += R(21, 31, 10, 18, WOOD, INK, 1.5, rx=2) + P("M26 34v11", "none", WOOD_DD, 1.5)
    s += R(6, 50, 6, 102, "#efe4cc", INK, 1, rx=3) + R(6.5, 50 + 102 * (1 - pat), 5, 102 * pat, color, rx=2.5)
    for i, ic in enumerate(icons):
        s += G(16, 50 + i * 36, 1.25, ic)
    if guest:
        s += C(44, 44, 9, YEL, INK, 1.5) + G(37.5, 37.5, 0.54, P(HEART, "#d6402f"))
    return svg(52, 168, "0 0 52 168", s, f"position: absolute; left: {x}px; top: 46px; display: block", label=label)


def tray_btn(x, label, icons, done=False):
    s = tray()
    for i, ic in enumerate(icons):
        if ic is None:
            s += C(26 + i * 36, 29, 12, "none", "#6f787c", 2, extra=' stroke-dasharray="4 4"')
        else:
            s += G(11 + i * 36, 14, 1.25, ic)
    if done:
        s += C(112, 12, 10, "#d9f2d6", INK, 2) + P("M107 12.5l3.5 3.5L117 9", "none", "#1f6b3d", 2.5)
    return (f'<button type="button" aria-label="{label}" style="position: absolute; left: {x}px; top: 328px; width: 124px; '
            f'height: 56px; padding: 0; border: 0; background: transparent; cursor: pointer">{svg(124, 56, "0 0 124 56", s)}</button>')


def play_stations():
    """The stations on the counter: label, sprite, design width, design height, x, scale (all sit on y=300)."""
    return [
        ("سبت العيش", bread_basket(), 100, 84, 8, 0.84),
        ("طاسة البطاطس", fries_pan(ring=True), 100, 84, 98, 0.84),
        ("طشت البيض", egg_basin(), 100, 84, 188, 0.84),
        ("السلطة", salad_bowl(), 100, 84, 278, 0.68),
        ("البتنجان", eggplant_plate(), 100, 84, 350, 0.68),
        ("المخلل", pickle_jar(), 70, 84, 424, 0.72),
        ("الطحينة", tahini_bowl(), 100, 84, 480, 0.62),
        ("الشطة بزيت", shatta_bottle(), 64, 84, 548, 0.7),
        ("قدرة الفول والكوز", pot_cup(), 100, 84, 640, 1.16),
    ]


def play_wall(W=844):
    """Back layer of the play screen: the wall and its props, without people."""
    sc = R(0, 0, W, 214, "#ecd9ae")
    sc += P("".join(f"M0 {y}h{W}v11H0z" for y in range(52, 214, 22)), "#e3c99f")
    j = ""
    for i, y in enumerate(range(41, 214, 11)):
        for x in range(18 + (30 if i % 2 else 0), W, 60):
            j += f"M{x} {y}v11"
    sc += P(j, "none", "#d2b687", 1.2)
    sc += R(18, 40, 9, 176, WOOD_DD, INK, 2) + G(36, 46, 1, lantern()) + G(4, 156, 0.52, jug_stand())
    sc += mashrabiya(608, 100, 74, 72)
    return sc


def play_front(back, W=844):
    """Front layer of the play screen: the tent band on top and the counter that hides the customers' legs."""
    sc = kh_band(0, 0, W, 40) + scallops(0, 40, W, 42, 6, YEL)
    sc += R(0, 214, W, 176, "#d6a05a") + P("M0 262h844M0 304h844M0 346h844", "none", "#b9823f", 2)
    sc += P("M40 240q20-6 40 0M300 282q24-7 48 0M560 244q18-6 36 0M120 326q22-6 44 0M430 368q20-6 40 0M700 330q20-6 40 0"
            "M240 370q16-5 32 0", "none", "#b9823f", 1.5)
    sc += R(0, 214, W, 11, RED) + P("".join(f"M{x} 219.5l5-4 5 4-5 4z" for x in range(9, W, 26)), YEL)
    sc += P("M0 214h844M0 225h844", "none", INK, 2.5)
    for label, spr, lw, lh, x, s in back:
        sc += E(x + lw * s / 2, 299, lw * s * 0.42, 4.5, INK, op=.16)
    sc += R(742, 338, 76, 42, "#fffaf0", INK, 2, rx=4)
    sc += P("M742 352h76M742 366h76M761 338v42M780 338v42M799 338v42", "none", "#d6402f", 2, extra=' stroke-opacity=".8"')
    return sc


def play():
    W = 844
    back = play_stations()
    sc = play_wall(W)
    for key, cxp in (("geddo", 180.5), ("sitt", 360.5), ("telmeez", 540.5)):  # they look towards the cook on the right
        sc += cast_fig(key, cxp, 302, 0.78, look=(1.8, 0.4))
    back_scene = sc
    sc = play_front(back, W)

    h = full_scene(back_scene) + img("point", 680, 62, 204, "عم إبراهيم بينادي على الزباين", flip=True) + full_scene(sc)
    h += ticket(64, "طلب الزبون الأول: فول بطحينة، رغيف عيش، مخلل", [ic_foul("tahini"), ic_bread(), ic_pickle()], 0.7, "#2e9e5b")
    h += ticket(244, "طلب الضيفة: فول بشطة، بيضة، سلطة", [ic_foul("shatta"), ic_egg(), ic_salad()], 0.9, "#2e9e5b", guest=True)
    h += ticket(424, "طلب الزبون التالت: بطاطس، رغيف عيش، بتنجان", [ic_fries(), ic_bread(), ic_eggplant()], 0.3, "#f08a2e")
    for label, spr, lw, lh, x, s in back:
        h += sbtn(label, spr, lw, lh, x, 300, s)
    h += locked(600, 300, zeit_bottle(), 44, 84, 0.66, "زيت حار، لسه مقفول")
    h += locked(770, 300, kettle(), 84, 84, 0.6, "الشاي، لسه مقفول")
    h += sbtn("ارمي الطلب الغلط", bin_basket(), 56, 60, 16, 384, 1)
    h += tray_btn(118, "صينية الزبون الأول: فول ورغيف، ناقصها طحينة ومخلل", [ic_foul(), ic_bread(), None])
    h += tray_btn(298, "صينية الضيفة جاهزة، قدّمها", [ic_foul("shatta"), ic_egg(), ic_salad()], done=True)
    h += tray_btn(478, "صينية الزبون التالت فاضية", [None, None, None])
    h += sbtn("وجبات الخير، باقي ٣", charity(), 70, 62, 636, 384, 1)
    h += (f'<span style="position: absolute; left: 694px; top: 316px; height: 22px; padding: 0 7px; box-sizing: border-box; '
          f'display: flex; align-items: center; border: 2px solid {INK}; border-radius: 11px; background: {YEL}; font-weight: 800; '
          f'font-size: 12px; line-height: 16px; direction: ltr">×٣</span>')
    h += rbtn(784, 2, 44, "إيقاف مؤقت", svg(18, 18, "0 0 18 18", P("M5 3v12M13 3v12", "none", INK, 4)))
    h += chip(676, 4, 100, coin_svg(18) + "<span>١٢٠</span>")
    h += chip(506, 4, 162, hourglass_svg(16) + bar(60, YEL_D))
    h += chip(352, 4, 146, '<span>اتأكّلوا</span><span style="direction: ltr">٧/٢٠</span>')
    h += chip(216, 4, 128, heart_svg(14) + '<span>ضيوف</span><span style="direction: ltr">٢/٥</span>')
    h += chip(16, 4, 192, "<span>البركة</span>" + bar(70, TEAL_D))
    h += (f'<div style="position: absolute; left: 566px; top: 50px; height: 34px; padding: 0 12px; box-sizing: border-box; '
          f'display: flex; align-items: center; border: 2.5px solid {INK}; border-radius: 14px; background: {CREAM}; color: {RED}; '
          f'font-family: {DISPLAY}; font-size: 18px; line-height: 26px; white-space: nowrap">يا ولي النعم!</div>')
    return "L-Play.dc.html", "مائدة عم إبراهيم: اللعب بالعرض", "#ecd9ae", h


# ---------- board 2: neighbourhood map ----------

def mapb():
    W = 844
    sc = R(0, 0, W, 130, "#bfe3ee") + C(560, 44, 27, "#fff0b8", op=.35) + C(560, 44, 20, "#fff0b8")
    for cx, cy in ((250, 30), (440, 22), (668, 72)):
        sc += P(f"M{cx} {cy}q4-12 18-8q8-10 20 0q14-2 12 10q4 8-8 8h-40q-12-2-2-10z", "#ffffff", op=.85)
    sky = [(0, 60, 40), (60, 50, 62), (110, 70, 34), (180, 50, 70), (230, 70, 48), (300, 40, 30), (340, 80, 58),
           (420, 50, 76), (470, 70, 44), (540, 60, 64), (600, 60, 36), (660, 80, 54), (740, 50, 72), (790, 54, 46)]
    sc += P("M150 128V44l5-12 5 12v84zM505 128V32l5-12 5 12v96z", "#c2b08a")
    sc += P("M146 62h18M146 66h18M501 52h18M501 56h18", "none", "#b09c74", 2)
    sc += P("M184 58a21 21 0 0 1 42 0zM425 52a20 20 0 0 1 40 0z", "#c2b08a")
    for i, (x, w, hh) in enumerate(sky):
        top = 128 - hh
        sc += R(x, top, w, hh + 4, "#d9c7a3" if i % 2 == 0 else "#cdb893")
        d = ""
        for wy in range(top + 8, 118, 13):
            for wx in range(x + 7, x + w - 9, 13):
                d += f"M{wx} {wy}h5v7h-5z"
        if d:
            sc += P(d, "#b7a27e")
        if i % 3 == 0:
            sc += E(x + w * 0.3, top - 4, 6, 4, "#b7a27e") + P(f"M{f(x + w * 0.3)} {top - 1}v3", "none", "#b09c74", 1.5)
    sc += P("M752 56l9-24h4l9 24z", "#b9a27c") + P("M757 46h10M755 52h14M759 40h6", "none", "#8f7c58", 1.5)
    sc += R(0, 124, W, 266, "#f1dfb6") + R(0, 124, W, 8, "#e3cf9f")
    sc += P("M40 170h18M300 150h14M520 160h16M720 150h14M90 360h20M380 356h18M700 362h20M250 322h14", "none", "#dcc592", 3)
    road = "M-20 330C160 330 240 250 420 262S700 300 864 236"
    sc += P(road, "none", INK, 52) + P(road, "none", "#8f8a84", 47) + P(road, "none", CREAM, 2.5, extra=' stroke-dasharray="14 12"')
    sc += G(25, 130, 1, tent()) + G(206, 184, 1, palm()) + G(412, 162, 1, palm()) + G(612, 174, 1, palm())
    sc += '<g opacity=".72">' + G(265, 112, 1, cart()) + G(485, 115, 1, kiosk()) + G(670, 106, 1, shop()) + "</g>"
    for cx, cy in ((330, 178), (545, 182), (745, 176)):
        sc += lock_badge(cx, cy, 15)
    sc += G(226, 240, 0.7, cyclist()) + G(590, 304, 0.9, bataata()) + G(300, 334, 0.6, cat())
    sc += cast_mini("taleb", 444, 378) + cast_mini("sitt", 476, 382) + cast_mini("bannouta", 509, 378)
    sc += "".join(G(x, y, 1, P("M0 5q3-6 9-3l4-1-3 3q-1 5-7 5z", "#9aa7b2", INK, 1)) for x, y in ((182, 354), (198, 360), (540, 350)))
    sc += P("M30 386V372", "none", INK, 5) + R(16, 340, 150, 34, BLUE, INK, 2.5, rx=5) + R(20, 344, 142, 26, "none", CREAM, 1.5, rx=3)

    def sign(cx, top, name, sub, active=False):
        bg, col = (RED, CREAM) if active else (CREAM, INK)
        return (f'<div style="position: absolute; left: {cx - 62}px; top: {top}px; width: 124px; padding: 2px 6px 3px; box-sizing: border-box; '
                f'display: flex; flex-direction: column; align-items: center; border: 2.5px solid {INK}; border-radius: 12px; '
                f'background: {bg}; color: {col}; box-shadow: 0 3px 0 rgba(43, 26, 16, 0.3)">'
                f'<span style="font-weight: 800; font-size: 14px; line-height: 20px; white-space: nowrap">{name}</span>'
                f'<span style="display: flex; align-items: center; gap: 3px; font-weight: 700; font-size: 12px; line-height: 16px; '
                f'white-space: nowrap">{sub}</span></div>')

    h = full_scene(sc)
    h += sign(120, 84, "مائدة الحسين", star_svg(12) + '<span style="direction: ltr">٢٥/٧٢</span>', active=True)
    h += sign(330, 64, "السيدة زينب", "<span>بعد المرحلة ٢٤</span>")
    h += sign(545, 68, "العتبة", "<span>بعد السيدة زينب</span>")
    h += sign(745, 58, "شبرا", "<span>بعد العتبة</span>")
    h += (f'<button type="button" style="position: absolute; left: 80px; top: 246px; width: 80px; height: 44px; padding: 0; '
          f'box-sizing: border-box; border: 2.5px solid {INK}; border-radius: 14px; background: {YEL}; box-shadow: 0 3px 0 {INK}; '
          f'color: {INK}; font-family: {DISPLAY}; font-size: 20px; line-height: 28px; cursor: pointer">ادخل</button>')
    h += (f'<div style="position: absolute; left: 16px; top: 340px; width: 150px; height: 34px; display: flex; align-items: center; '
          f'justify-content: center; color: {CREAM}; font-weight: 800; font-size: 15px; line-height: 20px">حيّ الحسين</div>')
    h += avatar_btn(780, 6, "ملف اللاعب، مستوى ٥", "٥")
    h += chip(628, 12, 142, "<span>البركة</span>" + bar(70, TEAL_D))
    h += rbtn(16, 6, 44, "الإعدادات", gear_svg())
    h += chip(68, 10, 96, coin_svg(18) + "<span>٤١٠</span>")
    h += chip(172, 10, 104, star_svg(16) + '<span style="direction: ltr">٢٥/٧٢</span>')
    return "L-Map.dc.html", "مائدة عم إبراهيم: خريطة الحي", "#f1dfb6", h


# ---------- board 3: limited-time event street ----------

def event():
    W = 844
    sc = R(0, 0, W, 390, "#1f3b6f") + R(0, 150, W, 100, "#3a5a94", op=.6)
    for i in range(46):
        sc += C((i * 97 + 31) % W, (i * 53 + 17) % 120 + 4, 0.9 + (i % 3) * 0.4, CREAM, op=.85)
    sc += C(284, 86, 18, "#fff0b8") + C(292, 80, 15, "#1f3b6f")
    sc += P("M598 250V70h-6v-8h6V40l10-22 10 22v22h6v8h-6v180z", "#16305c") + P("M592 62h32M592 70h32", "none", "#4fd08a", 2.5)
    specs = [(-4, 116, 104, "#c79a5e", "#a87e47"), (116, 236, 76, "#b97a6a", "#9a6255"), (236, 330, 118, "#cdb08a", "#b0936e"),
             (330, 468, 72, "#7f93ad", "#677b95"), (468, 580, 100, "#9a9a6a", "#7f7f55"), (580, 700, 82, "#c79a5e", "#a87e47"),
             (700, 848, 110, "#b97a6a", "#9a6255")]
    for i, (x0, x1, top, wall, shade) in enumerate(specs):
        sc += building(x0, x1, top, wall, shade, i)
    sc += bunting(0, 128, 236, 110, 18, 9) + bunting(236, 110, 468, 100, 20, 9) + bunting(468, 100, 700, 114, 18, 9)
    sc += bunting(700, 114, 844, 104, 12, 5)
    sc += C(352, 160, 34, YEL, op=.18) + G(106, 137, 1, lantern()) + G(334, 124, 1.5, lantern()) + G(572, 124, 1, lantern())
    sc += R(0, 250, W, 20, "#8a8fa3") + P("M0 250h844M0 270h844", "none", INK, 2)
    sc += R(0, 270, W, 62, "#3d4354") + P("M0 301h844", "none", CREAM, 2.5, extra=' stroke-dasharray="18 14" stroke-opacity=".6"')
    sc += R(0, 332, W, 58, "#8a8fa3") + P("M0 332h844", "none", INK, 2)
    sc += C(590, 262, 38, YEL, op=.3)
    for cx in (730, 590, 450, 310, 170):
        legs = f"M{cx - 12} 284L{cx - 18} 308M{cx + 12} 284L{cx + 18} 308M{cx} 286V310"
        sc += E(cx, 310, 24, 4, INK, op=.25) + P(legs, "none", INK, 5.5) + P(legs, "none", WOOD_D, 2.8)
    sc += P("M158 338h574l8 12H150z", CREAM, INK, 2.5) + R(150, 350, 590, 44, "#fffaf0", INK, 2.5)
    sc += P("".join(f"M{x} 351v39" for x in range(170, 740, 20)) + "M151 370h588", "none", "#d6402f", 2, extra=' stroke-opacity=".7"')
    for cx in (200, 320, 440, 560, 690):
        sc += E(cx, 343, 17, 4.5, STEEL, INK, 1.5) + "".join(E(cx + dx, 342, 3, 1.8, "#6b3a1a") for dx in (-8, -2, 4, 9))
    for cx, col in ((260, "#a3123a"), (380, "#f08a2e"), (500, "#8a4b1c"), (625, "#a3123a")):
        sc += G(cx - 12, 312, 1, jugdrink(col))

    h = full_scene(sc)
    nodes = [(730, "done", "١"), (590, "current", "٢"), (450, "locked", "٣"), (310, "locked", "٤"), (170, "locked", "٥")]
    for cx, stt, num in nodes:
        inner = svg(64, 64, "0 0 64 64", tray_node(stt), "position: absolute; left: 0; top: 0; display: block")
        if stt == "locked":
            inner += svg(20, 20, "0 0 30 30", lock_glyph(), "position: relative; display: block")
            lab = f"المرحلة {num} مقفولة"
        else:
            inner += (f'<span style="position: relative; font-family: {DISPLAY}; font-size: 22px; line-height: 26px; '
                      f'color: {INK}">{num}</span>')
            lab = f"المرحلة {num}" + ("، ثلاث نجوم" if stt == "done" else "، العب")
        h += (f'<button type="button" aria-label="{lab}" style="position: absolute; left: {cx - 32}px; top: 230px; width: 64px; '
              f'height: 64px; padding: 0; border: 0; background: transparent; display: flex; align-items: center; '
              f'justify-content: center; cursor: pointer">{inner}</button>')
    h += (f'<div style="position: absolute; left: 706px; top: 212px; width: 48px; display: flex; justify-content: center; gap: 1px; '
          f'direction: ltr">{star_svg(15)}{star_svg(15)}{star_svg(15)}</div>')
    h += (f'<div style="position: absolute; left: 564px; top: 200px; width: 52px; height: 26px; box-sizing: border-box; display: flex; '
          f'align-items: center; justify-content: center; border: 2.5px solid {INK}; border-radius: 13px; background: {RED}; '
          f'color: {CREAM}; font-weight: 800; font-size: 13px; line-height: 18px">العب</div>')
    h += (f'<h1 style="position: absolute; left: 312px; top: 2px; width: 220px; margin: 0; text-align: center; font-family: {DISPLAY}; '
          f'font-weight: 400; font-size: 28px; line-height: 36px; color: {CREAM}; text-shadow: 0 2px 0 {INK}">ليالي رمضان</h1>')
    h += (f'<p style="position: absolute; left: 312px; top: 38px; width: 220px; margin: 0; text-align: center; font-weight: 700; '
          f'font-size: 13px; line-height: 18px; color: {CREAM}; text-shadow: 0 1px 0 {INK}">حدث لوقت محدود</p>')
    h += avatar_btn(780, 6, "ملف اللاعب، مستوى ٥", "٥")
    h += chip(628, 12, 142, "<span>البركة</span>" + bar(70, TEAL_D))
    h += rbtn(16, 6, 44, "الإعدادات", gear_svg())
    h += chip(68, 10, 92, svg(9, 20, "0 0 24 54", lantern()) + "<span>٢٠٥</span>")
    h += chip(168, 10, 128, hourglass_svg(16) + "<span>٦ س ٢٤ د</span>")
    h += (f'<button type="button" aria-label="رجوع للمائدة" style="position: absolute; left: 772px; top: 324px; width: 56px; '
          f'height: 56px; padding: 0; box-sizing: border-box; display: flex; align-items: center; justify-content: center; '
          f'border: 2.5px solid {INK}; border-radius: 16px; background: {YEL}; box-shadow: 0 3px 0 {INK}; cursor: pointer">'
          f'{svg(40, 33.6, "0 0 100 84", pot_cup(cup=False))}</button>')
    h += (f'<button type="button" style="position: absolute; left: 16px; top: 336px; height: 44px; padding: 0 12px; '
          f'box-sizing: border-box; display: flex; align-items: center; gap: 6px; border: 2.5px solid {INK}; border-radius: 22px; '
          f'background: {CREAM}; box-shadow: 0 3px 0 {INK}; color: {INK}; font-family: inherit; font-weight: 800; font-size: 14px; '
          f'white-space: nowrap; cursor: pointer">{star_svg(16)}<span>ترتيبك ١٤</span></button>')
    return "L-Event.dc.html", "مائدة عم إبراهيم: حدث ليالي رمضان", "#1f3b6f", h


# ---------- board 4: before / after renovation ----------

def customize():
    # AFTER on the left (RTL reading order: before on the right, after on the left)
    sc = R(0, 0, 440, 236, "#f1dfb6") + R(0, 178, 440, 58, "#e3c99f") + P("M0 178h440M0 207h440", "none", "#d2b687", 2)
    sc += kh_band(0, 0, 420, 42) + scallops(0, 42, 420, 20, 5, YEL)
    t = ""
    for r, y in enumerate(range(236, 390, 31)):
        for c, x in enumerate(range(0, 450, 31)):
            if (r + c) % 2 == 0:
                t += f"M{x} {y}h31v31h-31z"
    sc += R(0, 236, 450, 154, "#f6ead0") + P(t, COP, op=.5) + P("M0 236h450", "none", INK, 2.5)
    sc += G(112, 54, 1.3, lantern()) + G(318, 54, 1.3, lantern())
    sc += R(62, 276, 10, 30, WOOD_DD, INK, 2) + R(338, 276, 10, 30, WOOD_DD, INK, 2) + R(56, 222, 298, 56, "#f6ead0")
    for r in range(2):
        for c in range(10):
            x0, y0 = 56 + c * 29.8, 222 + r * 28
            cx, cy = x0 + 14.9, y0 + 14
            sc += P(f"M{f(cx)} {f(y0 + 3)}L{f(x0 + 26.8)} {f(cy)}L{f(cx)} {f(y0 + 25)}L{f(x0 + 3)} {f(cy)}Z", COP, INK, 1)
            sc += C(cx, cy, 4, TEAL_D)
    sc += P("M56 250h298" + "".join(f"M{f(56 + c * 29.8)} 222v56" for c in range(1, 10)), "none", INK, 1.2)
    sc += R(56, 222, 298, 56, "none", INK, 2.5)
    sc += P("M70 206h270l14 16H56z", "#fffaf0", INK, 2.5) + P("M84 212h110", "none", "#ffffff", 3)
    sc += G(150, 124, 1, pot_cup()) + G(262, 150, 0.7, bread_basket())
    sc += sparkle(268, 132, 9) + sparkle(136, 150, 6) + sparkle(374, 120, 8) + sparkle(36, 190, 6)
    sc += G(96, 262, 1, chair()) + G(258, 262, 1, chair()) + G(8, 268, 1, basil())
    # BEFORE on the right
    sc += P("M406 0H844V236H422.9Z", "#c8bc9c") + P("M422.9 236H844V390H434Z", "#b9a37c") + P("M422.9 236H844", "none", "#8f7c58", 2)
    sc += P("M520 18l10 26-8 18 12 30M772 10l-8 22 10 16-6 24M470 120l8 14-6 12", "none", "#a39672", 2)
    sc += P("M690 70q30-14 56 4q10 26-14 38q-34 8-46-12q-8-18 4-30z", "#b5a988")
    sc += E(560, 340, 60, 9, "#a8926b") + E(760, 304, 44, 7, "#a8926b")
    sc += P("M634 0v46", "none", INK, 1.5) + R(630, 42, 8, 7, "#4a4643") + C(634, 57, 9, "#fff0b8", INK, 2)
    lg = "M494 236v70M764 236v70"
    sc += P(lg, "none", INK, 9) + P(lg, "none", "#8f7048", 5) + R(480, 222, 298, 14, "#8f7048", INK, 2.5)
    sc += P("M494 206h270l14 16H480z", "#a8875a", INK, 2.5)
    sc += P("M560 207l-6 14M640 207l4 14M710 207l-3 14M604 208l9 12", "none", "#7a5f3a", 1.5)
    sc += G(574, 124, 1, pot_cup("#aab4b9", "#8b969c", "#cfd6d9", cup=False, steam=False, dent=True))
    sc += G(514, 278, 1, crate("#d6402f", RED)) + G(684, 282, 1, crate(BLUE, "#1f4f80")) + G(788, 270, 0.8, cat("#8a8a86", "#6b6b68"))
    sc += P("M398 0h16l28 390h-16z", WOOD_DD, INK, 2.5) + P("M405 6l27 376", "none", WOOD, 3)
    sc += P("M492 172H408V146L352 190L408 234V208H492Z", YEL, INK, 3) + P("M484 181H412", "none", "#fff0b8", 4)

    def up(left, name, sub, price, icon):
        return (f'<button type="button" aria-label="{name}، {price} جنيه" style="position: absolute; left: {left}px; top: 326px; '
                f'width: 256px; height: 56px; padding: 0 10px; box-sizing: border-box; display: flex; align-items: center; gap: 10px; '
                f'border: 2.5px solid {INK}; border-radius: 16px; background: {CREAM}; box-shadow: 0 3px 0 {INK}; color: {INK}; '
                f'font-family: inherit; cursor: pointer">{icon}'
                f'<span style="flex-grow: 1; display: flex; flex-direction: column; align-items: flex-start">'
                f'<span style="font-weight: 800; font-size: 15px; line-height: 20px; white-space: nowrap">{name}</span>'
                f'<span style="font-weight: 700; font-size: 12px; line-height: 16px; color: {MUTED}; white-space: nowrap">{sub}</span></span>'
                f'<span style="height: 30px; padding: 0 9px; box-sizing: border-box; display: flex; align-items: center; gap: 4px; '
                f'border: 2px solid {INK}; border-radius: 15px; background: {YEL}; font-weight: 800; font-size: 14px; line-height: 20px">'
                f'{coin_svg(16)}<span>{price}</span></span></button>')

    tile = P("M14 2L26 14L14 26L2 14Z", COP, INK, 1.5) + C(14, 14, 4, TEAL_D)
    h = full_scene(sc)
    h += chip(24, 58, 64, "<span>بعد</span>", h=34)
    h += chip(756, 58, 64, "<span>قبل</span>", h=34)
    h += (f'<h1 style="position: absolute; left: 342px; top: 4px; width: 160px; height: 40px; margin: 0; {CHIP}; '
          f'font-family: {DISPLAY}; font-weight: 400; font-size: 22px; line-height: 30px">جدّد المائدة</h1>')
    h += rbtn(784, 4, 44, "رجوع", chev_svg())
    h += chip(16, 6, 110, coin_svg(18) + "<span>٤١٠ جنيه</span>")
    h += up(20, "رخامة سنجابي", "بقشيش أكتر من الزباين", "٣٠٠", svg(36, 36, "0 0 28 28", tile))
    h += up(294, "خيامية وفوانيس", "الزباين تصبر أكتر", "١٨٠", svg(16, 36, "0 0 24 54", lantern()))
    h += up(568, "قدرة نحاس", "الفول يتغرف أسرع", "٢٢٠", svg(40, 33.6, "0 0 100 84", pot_cup(cup=False)))
    return "L-Customize.dc.html", "مائدة عم إبراهيم: جدّد المائدة", "#f1dfb6", h


# ---------- board 5: character wardrobe ----------

def wardrobe():
    W = 844
    d = "".join(f"M{x} 0l-390 390" for x in range(40, 1300, 46)) + "".join(f"M{x} 0l390 390" for x in range(-400, 844, 46))
    sc = R(0, 0, W, 390, "#f1dfb6") + P(d, "none", "#e6d2a6", 1.5) + kh_band(0, 356, W, 34)
    sc += R(28, 100, 290, 264, WOOD_DD, INK, 2.5, rx=6) + R(38, 108, 270, 248, "#e9c98a", INK, 2)
    sc += P("M22 100h302l-8-12H30z", WOOD_D, INK, 2.5) + P("M38 232h270", "none", WOOD_DD, 4)
    for r in range(2):
        for c in range(3):
            sc += R(46 + c * 88, 116 + r * 122, 80, 80, "#f6ead0", INK, 2, rx=8)
    sc += R(219, 113, 86, 86, "none", YEL, 4, rx=10)
    sc += E(455, 336, 78, 15, COP_D, INK, 2.5) + E(455, 330, 78, 15, COP, INK, 2.5) + E(455, 330, 60, 10, "none", COP_L, 2)

    h = full_scene(sc) + img("stand", 397.5, 84, 250, "عم إبراهيم واقف")
    tabs = [("طواقي", P("M3 17Q4 5 12 5T21 17Q12 12 3 17Z", "#dfe9ee", INK, 1.8), True),
            ("مرايل", P("M9 4h6v5h3l1.5 11h-15L6 9h3z", "#1f7a6e", INK, 1.8), False),
            ("جلاليب", P("M8 4h8l5 5-3 2v9H6v-9L3 9z", "#b89a72", INK, 1.8), False),
            ("أكواز", P("M6 6h10v11q0 2-2 2H8q-2 0-2-2z", STEEL, INK, 1.8) + P("M16 9q4 0 4 3.5T16 16", "none", INK, 1.8), False)]
    for i, (name, glyph, on) in enumerate(tabs):
        left = 262 - i * 64
        h += (f'<button type="button" aria-label="{name}" aria-pressed="{"true" if on else "false"}" style="position: absolute; '
              f'left: {left}px; top: 42px; width: 56px; height: 44px; padding: 0; box-sizing: border-box; display: flex; '
              f'align-items: center; justify-content: center; border: 2.5px solid {INK}; border-radius: 14px; '
              f'background: {YEL if on else CREAM}; box-shadow: 0 3px 0 {INK}; cursor: pointer">{svg(26, 26, "0 0 24 24", glyph)}</button>')
    items = [("طاقية تريكو بيضا", hat_knit("#dfe9ee", "#c3d3dc", "#aebfc9"), "on", ""),
             ("طاقية مخططة", hat_knit(TEAL, TEAL_D, CREAM), "buy", "١٥٠"),
             ("طاقية صوف بني", hat_knit(WOOD_DD, "#6b4321", WOOD), "buy", "٢٠٠"),
             ("طربوش", hat_tarboosh(), "buy", "٣٥٠"),
             ("برنيطة خوص", hat_straw(), "lock", ""),
             ("عِمّة", hat_turban(), "lock", "")]
    lab_style = ("width: 80px; height: 26px; box-sizing: border-box; display: flex; align-items: center; justify-content: center; gap: 4px; "
                 f"border: 2px solid {INK}; border-radius: 13px; font-weight: 800; font-size: 13px; line-height: 18px")
    for i, (name, spr, st, price) in enumerate(items):
        r, c = divmod(i, 3)
        x, y = 46 + (2 - c) * 88, 116 + r * 122
        if st == "on":
            lab = f'<span style="{lab_style}; background: {TEAL_D}; color: {CREAM}">لابسها</span>'
            al = f"{name}، لابسها"
        elif st == "buy":
            lab = f'<span style="{lab_style}; background: {YEL}; color: {INK}">{coin_svg(14)}<span>{price}</span></span>'
            al = f"{name}، {price} جنيه"
        else:
            lab = (f'<span style="{lab_style}; background: #d8ccb0; color: {INK}">{svg(14, 14, "0 0 30 30", lock_glyph())}'
                   f'<span>مقفولة</span></span>')
            al = f"{name}، مقفولة"
        h += (f'<button type="button" aria-label="{al}" style="position: absolute; left: {x}px; top: {y}px; width: 80px; height: 110px; '
              f'padding: 0; border: 0; background: transparent; display: flex; flex-direction: column; align-items: center; '
              f'justify-content: space-between; color: {INK}; font-family: inherit; cursor: pointer">'
              f'<span style="width: 80px; height: 80px; display: flex; align-items: center; justify-content: center">'
              f'{svg(72, 60.5, "0 0 100 84", spr)}</span>{lab}</button>')
    h += rbtn(16, 6, 44, "إقفال", x_svg())
    h += chip(68, 4, 110, coin_svg(18) + "<span>٤١٠ جنيه</span>", h=34)
    h += (f'<h1 style="position: absolute; left: 556px; top: 6px; width: 204px; margin: 0; font-family: {DISPLAY}; font-weight: 400; '
          f'font-size: 26px; line-height: 40px; color: {INK}">دولاب عم إبراهيم</h1>')
    h += (f'<div style="position: absolute; left: 556px; top: 54px; width: 204px; display: flex; flex-direction: column; gap: 4px">'
          f'<div style="display: flex; align-items: center; justify-content: space-between; font-weight: 800; font-size: 14px; '
          f'line-height: 20px"><span>مستوى ٣ من ١٠</span><span style="direction: ltr">٧٠/١٠٠</span></div>{bar(70, TEAL_D, 204)}</div>')
    h += (f'<div style="position: absolute; left: 556px; top: 104px; width: 204px; padding: 10px 12px; box-sizing: border-box; '
          f'display: flex; flex-direction: column; gap: 4px; border: 2.5px solid {INK}; border-radius: 16px; background: #ffe9b0">'
          f'<span style="font-weight: 800; font-size: 15px; line-height: 22px">مهارته: الكوز السريع</span>'
          f'<span style="font-weight: 700; font-size: 13px; line-height: 20px; color: {MUTED}">يغرف طبقين فول في غرفة واحدة.</span></div>')
    h += (f'<button type="button" style="position: absolute; left: 556px; top: 204px; width: 204px; height: 48px; padding: 0; '
          f'box-sizing: border-box; border: 2.5px solid {INK}; border-radius: 16px; background: {TEAL_D}; box-shadow: 0 3px 0 {INK}; '
          f'color: {CREAM}; font-family: inherit; font-weight: 800; font-size: 16px; cursor: pointer">المهارات</button>')
    sel = [("عم إبراهيم، مختار", avatar_img(51), "#8f2416", f"; box-shadow: 0 0 0 4px {YEL}"),
           ("الصبي", cast_avatar("saby", 51), CREAM, ""),
           ("شخصية مقفولة", svg(22, 22, "0 0 30 30", lock_glyph()), "#d8ccb0", ""),
           ("شخصية مقفولة", svg(22, 22, "0 0 30 30", lock_glyph()), "#d8ccb0", "")]
    for i, (lab, inner, bg, ex) in enumerate(sel):
        h += (f'<button type="button" aria-label="{lab}" style="position: absolute; left: 776px; top: {58 + i * 68}px; width: 56px; '
              f'height: 56px; padding: 0; box-sizing: border-box; display: flex; align-items: center; justify-content: center; '
              f'border: 2.5px solid {INK}; border-radius: 28px; background: {bg}; cursor: pointer{ex}">{inner}</button>')
    return "L-Wardrobe.dc.html", "مائدة عم إبراهيم: دولاب الشخصية", "#f1dfb6", h


def main():
    for fn in (play2, mapb, event, customize, wardrobe):
        write_board(*fn())


if __name__ == "__main__":
    main()
