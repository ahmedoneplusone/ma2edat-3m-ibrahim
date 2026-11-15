"""The street behind the foul cart: a morning in old Cairo near al-Hussein.

Seen from behind the cart, looking across the lane: a far skyline of domes and minarets in the morning haze, then a
row of old buildings with shops at street level (a spice shop, a coffee house, a mosque gate in striped ablaq stone,
a juice stand, a bakery), bunting strung across, and the pavement where the customers stand.

Readability rules this drawing follows (the customers stand in front of it):
- softer, thinner outlines than the foreground (1.4 in a warm brown instead of 2.5 in ink), so people pop;
- lighter and less saturated the further back; strongest detail low and at the sides, calm behind the heads (y 50-130);
- every Arabic sign is real Lalezar text, read right to left.

Usage: python3 gen_street.py <out png> [scale=4]   (design 844 x 390, the visible lane is y 40-214)
"""
import math
import random
import subprocess
import sys

OUT = sys.argv[1]
SCALE = float(sys.argv[2]) if len(sys.argv) > 2 else 4
W, H = 844, 214
rng = random.Random(11)

LINE = "#6b4a32"      # background outline
LW = 1.4
FONT = "Lalezar"


def f(v):
    return f"{v:.2f}".rstrip("0").rstrip(".")


def path(d, fill="none", stroke=LINE, sw=LW, extra=""):
    st = f' stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round" stroke-linecap="round"' if stroke else ""
    return f'<path d="{d}" fill="{fill}"{st}{extra}/>'


def rect(x, y, w, h, fill, stroke=LINE, sw=LW, rx=0, extra=""):
    st = f' stroke="{stroke}" stroke-width="{sw}"' if stroke else ""
    return f'<rect x="{f(x)}" y="{f(y)}" width="{f(w)}" height="{f(h)}" rx="{f(rx)}" fill="{fill}"{st}{extra}/>'


def ell(cx, cy, rx, ry, fill, stroke=LINE, sw=LW, extra=""):
    st = f' stroke="{stroke}" stroke-width="{sw}"' if stroke else ""
    return f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(rx)}" ry="{f(ry)}" fill="{fill}"{st}{extra}/>'


def text(x, y, s, size, fill, stroke=None, sw=0, anchor="middle"):
    st = f' stroke="{stroke}" stroke-width="{sw}" paint-order="stroke"' if stroke else ""
    return (f'<text x="{f(x)}" y="{f(y)}" font-family="{FONT}" font-size="{f(size)}" fill="{fill}" text-anchor="{anchor}"'
            f' direction="rtl"{st}>{s}</text>')


DEFS = """
<linearGradient id="sky" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#9fd3e6"/><stop offset="0.55" stop-color="#f6e6c4"/><stop offset="1" stop-color="#f9dcae"/>
</linearGradient>
<linearGradient id="haze" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#fff6e2" stop-opacity="0"/><stop offset="1" stop-color="#fff3dc" stop-opacity="0.55"/>
</linearGradient>
<linearGradient id="wallshade" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#000" stop-opacity="0"/><stop offset="0.7" stop-color="#000" stop-opacity="0"/>
  <stop offset="1" stop-color="#3b2414" stop-opacity="0.22"/>
</linearGradient>
<linearGradient id="sun" x1="0" y1="0" x2="1" y2="0.6">
  <stop offset="0" stop-color="#fff2c4" stop-opacity="0.55"/><stop offset="0.5" stop-color="#fff2c4" stop-opacity="0.12"/>
  <stop offset="1" stop-color="#fff2c4" stop-opacity="0"/>
</linearGradient>
<linearGradient id="pave" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#cdb79a"/><stop offset="1" stop-color="#b59c7d"/>
</linearGradient>
<linearGradient id="shopdark" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#5e4332"/><stop offset="1" stop-color="#7f5f48"/>
</linearGradient>
<linearGradient id="glass" x1="0" y1="0" x2="1" y2="1">
  <stop offset="0" stop-color="#7fa8b4"/><stop offset="1" stop-color="#4f7480"/>
</linearGradient>
<linearGradient id="awnR" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#d4523a"/><stop offset="1" stop-color="#a83a26"/>
</linearGradient>
<linearGradient id="awnG" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#3f8f5a"/><stop offset="1" stop-color="#2b6b40"/>
</linearGradient>
<radialGradient id="lampglow" cx="0.5" cy="0.5" r="0.5">
  <stop offset="0" stop-color="#ffe9a8" stop-opacity="0.9"/><stop offset="1" stop-color="#ffe9a8" stop-opacity="0"/>
</radialGradient>
"""


# ------------------------------------------------------------------ far: skyline in the haze

def minaret(x, base, h, w=9, col="#d9c3a6"):
    """A Cairo minaret: square shaft, octagonal middle with a balcony, a slim top and the 'mabkhara' cap."""
    s = rect(x - w / 2, base - h * 0.5, w, h * 0.5, col, None)
    s += rect(x - w / 2 - 2, base - h * 0.5 - 2, w + 4, 2.5, col, None)
    s += rect(x - w * 0.38, base - h * 0.8, w * 0.76, h * 0.3, col, None)
    s += rect(x - w * 0.38 - 2, base - h * 0.8 - 2, w * 0.76 + 4, 2.2, col, None)
    s += rect(x - w * 0.24, base - h * 0.94, w * 0.48, h * 0.14, col, None)
    s += path(f"M{f(x - w * 0.34)} {f(base - h * 0.94)}Q{f(x)} {f(base - h * 1.08)} {f(x + w * 0.34)} {f(base - h * 0.94)}Z", col, None)
    s += path(f"M{f(x)} {f(base - h * 1.04)}V{f(base - h * 1.13)}", "none", col, 1)
    s += ell(x, base - h * 1.135, 1.1, 1.1, col, None)
    return s


def dome(cx, base, r, col):
    s = path(f"M{f(cx - r)} {f(base)}Q{f(cx - r)} {f(base - r * 1.25)} {f(cx)} {f(base - r * 1.35)}Q{f(cx + r)} {f(base - r * 1.25)} {f(cx + r)} {f(base)}Z", col, None)
    s += rect(cx - r - 3, base, 2 * r + 6, 6, col, None)
    s += path(f"M{f(cx)} {f(base - r * 1.35)}v-6", "none", col, 1)
    s += path(f"M{f(cx - 2)} {f(base - r * 1.35 - 7)}a2 2 0 1 0 4 0", "none", col, 0.9)
    return s


def skyline():
    s = rect(0, 0, W, H, "url(#sky)", None)
    # sun glow from the upper left (morning)
    s += ell(90, 20, 160, 70, "url(#lampglow)", None, extra=' opacity="0.55"')
    far = "#cdb9a8"
    s += path("M0 120 L0 98 L40 98 L40 90 L86 90 L86 100 L130 100 L130 86 L190 86 L190 96 L250 96 L250 82 L300 82 L300 94 "
              "L360 94 L360 84 L420 84 L420 92 L470 92 L470 80 L530 80 L530 94 L600 94 L600 86 L650 86 L650 96 L720 96 L720 88 "
              "L780 88 L780 98 L844 98 L844 120 Z", far, None)
    s += dome(410, 84, 22, far) + minaret(372, 84, 58, 8, far) + minaret(452, 84, 50, 7, far)
    s += dome(170, 86, 13, far) + minaret(640, 86, 46, 7, far) + dome(700, 88, 15, far) + minaret(60, 90, 40, 6, far)
    s += rect(0, 40, W, 90, "url(#haze)", None)
    return s


# ------------------------------------------------------------------ mid: the row of buildings

def window_shutters(x, y, w, h, col="#3f7d6a", frame="#e8d6b4"):
    s = rect(x - 2, y - 2, w + 4, h + 4, frame, LINE, 1.2)
    s += rect(x, y, w, h, "url(#shopdark)", LINE, 1)
    s += rect(x - w * 0.42, y, w * 0.42, h, col, LINE, 1.1)
    s += rect(x + w, y, w * 0.42, h, col, LINE, 1.1)
    for k in range(1, 4):
        yy = y + h * k / 4
        s += path(f"M{f(x - w * 0.4)} {f(yy)}h{f(w * 0.38)}M{f(x + w + 0.6)} {f(yy)}h{f(w * 0.38)}", "none", "#2c5a4b", 0.8)
    return s


def mashrabiya(x, y, w, h):
    s = path(f"M{f(x - 3)} {f(y)}h{f(w + 6)}l-3 -5h{f(-w)}z", "#7a4b2c", LINE, 1.2)
    s += rect(x, y, w, h, "#8a5732", LINE, 1.3)
    lattice = ""
    step = 4.2
    xx = x + 3
    while xx < x + w - 2:
        lattice += f"M{f(xx)} {f(y + 3)}V{f(y + h - 3)}"
        xx += step
    yy = y + 3
    while yy < y + h - 2:
        lattice += f"M{f(x + 3)} {f(yy)}H{f(x + w - 3)}"
        yy += step
    s += rect(x + 3, y + 3, w - 6, h - 6, "#4a2e1c", None)
    s += path(lattice, "none", "#c79a63", 1.1)
    s += path(f"M{f(x - 2)} {f(y + h)}h{f(w + 4)}l-4 6h{f(-w + 4)}z", "#7a4b2c", LINE, 1.2)
    return s


def ac_unit(x, y):
    s = rect(x, y, 22, 14, "#e8e4da", LINE, 1.1, rx=1.5)
    s += path(f"M{f(x + 3)} {f(y + 4)}h16M{f(x + 3)} {f(y + 7)}h16M{f(x + 3)} {f(y + 10)}h16", "none", "#a9a49a", 0.8)
    return s


def facade(x, w, top, col, dark):
    """A building front from its roofline down to the pavement, with soft shading near the ground."""
    s = rect(x, top, w, H - top, col, LINE, LW)
    s += rect(x, top, w, 4, dark, LINE, 1)                     # cornice
    s += rect(x, top + 4, w, H - top - 4, "url(#wallshade)", None)
    return s


def spice_shop(x, w):
    s = facade(x, w, 92, "#e5c48f", "#c9a06a")
    s += window_shutters(x + 24, 104, 22, 24) + window_shutters(x + w - 46, 104, 22, 24)
    # shop opening
    s += rect(x + 8, 146, w - 16, 62, "url(#shopdark)", LINE, LW)
    s += path(f"M{f(x + 4)} {f(146)}h{f(w - 8)}l-6 -14h{f(-w + 20)}z", "url(#awnR)", LINE, 1.2)
    stripes = "".join(f"M{f(x + 10 + k * 12)} 132l-2 14" for k in range(int((w - 20) / 12) + 1))
    s += path(stripes, "none", "#f3e3c8", 3)
    # sign
    s += rect(x + w / 2 - 34, 133.5, 68, 13, "#f7e7c6", LINE, 1.1, rx=2)
    s += text(x + w / 2, 144, "عطارة", 11, "#9b2f1d")
    # sacks with spice mounds
    for k, (col, top) in enumerate((("#c4402a", "#d9573c"), ("#e2a12a", "#f0b93a"), ("#6f8f3a", "#86a64a"), ("#8a4a2a", "#a5603a"))):
        sx = x + 18 + k * ((w - 36) / 3.2)
        s += path(f"M{f(sx - 9)} 206q-2 -16 3 -20h12q5 4 3 20z", "#cbb08a", LINE, 1.1)
        s += path(f"M{f(sx - 7)} 187q7 -9 14 0z", top, LINE, 1)
        s += path(f"M{f(sx - 5)} 186.5q5 -5 10 0", "none", col, 1.2)
    # jars on a shelf
    s += rect(x + 12, 158, w - 24, 2.4, "#8a6440", None)
    for k in range(6):
        jx = x + 18 + k * (w - 36) / 5.5
        s += rect(jx - 3, 150, 6, 8, ["#d9a13a", "#b2452c", "#7a9a4a", "#e8d3a6"][k % 4], LINE, 0.8, rx=1)
    return s


def coffee_house(x, w):
    s = facade(x, w, 84, "#d9b9a3", "#b9917a")
    s += mashrabiya(x + w / 2 - 22, 94, 44, 34)
    s += rect(x + 10, 148, w - 20, 60, "url(#shopdark)", LINE, LW)
    s += path(f"M{f(x + 6)} 148h{f(w - 12)}l-5 -12h{f(-w + 22)}z", "url(#awnG)", LINE, 1.2)
    s += path("".join(f"M{f(x + 12 + k * 11)} 136l-1.6 12" for k in range(int((w - 22) / 11) + 1)), "none", "#e9e2c4", 2.6)
    s += rect(x + w / 2 - 30, 137, 60, 12, "#2c5a3e", "#f3d58a", 1.2, rx=2)
    s += text(x + w / 2, 147, "قهوة الحسين", 9.5, "#ffe7a0")
    # a hanging lantern with glow
    lx = x + w - 26
    s += ell(lx, 170, 16, 16, "url(#lampglow)", None)
    s += path(f"M{f(lx)} 150v8", "none", LINE, 1)
    s += path(f"M{f(lx - 5)} 162l5 -4 5 4v9l-5 4 -5 -4z", "#f6c445", LINE, 1)
    # inside: a table with tea glasses and two chairs, warm and dim
    s += rect(x + 22, 186, 30, 3, "#8d6a4a", None) + rect(x + 35, 189, 3, 17, "#6e5038", None)
    for gx in (x + 27, x + 45):
        s += rect(gx, 180, 3.4, 6, "#e3b25c", None, rx=0.6)
    s += path(f"M{f(x + 14)} 206v-14h8v14M{f(x + 56)} 206v-14h8v14", "none", "#6e5038", 2)
    return s


def mosque_gate(x, w):
    """Mamluk-style entrance: ablaq (striped) stone, a pointed arch with a lantern, a muqarnas hint above."""
    s = rect(x, 66, w, H - 66, "#efe0c4", LINE, LW)
    # ablaq courses
    for k, y in enumerate(range(70, 214, 9)):
        if k % 2 == 0:
            s += rect(x + 1, y, w - 2, 4.5, "#d28c5c", None, extra=' opacity="0.55"')
    s += rect(x, 66, w, 6, "#cdb48e", LINE, 1)
    # crenellations
    s += "".join(path(f"M{f(x + 4 + k * 12)} 66v-6l4 -4 4 4v6z", "#efe0c4", LINE, 1) for k in range(int((w - 6) / 12)))
    # the portal recess with a pointed arch
    cx = x + w / 2
    pw = w * 0.56
    s += path(f"M{f(cx - pw / 2)} 214V120Q{f(cx - pw / 2)} 88 {f(cx)} 80Q{f(cx + pw / 2)} 88 {f(cx + pw / 2)} 120V214Z", "#e2cba6", LINE, 1.4)
    # muqarnas: little niches
    for row in range(3):
        n = 5 - row
        for k in range(n):
            nx = cx - (n - 1) * 6 + k * 12
            ny = 96 + row * 9
            s += path(f"M{f(nx - 5)} {f(ny + 8)}V{f(ny + 3)}Q{f(nx)} {f(ny - 2)} {f(nx + 5)} {f(ny + 3)}V{f(ny + 8)}", "#d6bb91", LINE, 0.9)
    # door
    dw = pw * 0.62
    s += path(f"M{f(cx - dw / 2)} 214V156Q{f(cx)} 136 {f(cx + dw / 2)} 156V214Z", "#6b3f22", LINE, 1.4)
    s += path(f"M{f(cx)} 147V214", "none", "#4a2a16", 1.4)
    s += "".join(ell(cx + sx, 166 + sy * 12, 1.2, 1.2, "#e3b25c", None) for sx in (-9, -5, 5, 9) for sy in range(4))
    # inscription band
    s += rect(cx - pw / 2 + 4, 126, pw - 8, 9, "#2f6f7a", LINE, 1)
    s += "".join(path(f"M{f(cx - pw / 2 + 10 + k * 9)} 130.5l3 -3 3 3 -3 3z", "#f3d58a", None) for k in range(int((pw - 16) / 9)))
    # hanging lantern in front of the door
    s += ell(cx, 150, 16, 16, "url(#lampglow)", None)
    s += path(f"M{f(cx)} 135v8", "none", LINE, 0.9)
    s += path(f"M{f(cx - 5)} 147l5 -4 5 4v9l-5 4 -5 -4z", "#f6c445", LINE, 1)
    return s


def juice_stand(x, w):
    s = facade(x, w, 88, "#e7cfa0", "#c9ab79")
    s += window_shutters(x + 18, 100, 20, 22, "#b4552f") + window_shutters(x + w - 40, 100, 20, 22, "#b4552f")
    s += ac_unit(x + w / 2 - 11, 104)
    s += rect(x + 8, 146, w - 16, 62, "url(#shopdark)", LINE, LW)
    s += path(f"M{f(x + 4)} 146h{f(w - 8)}l-6 -13h{f(-w + 20)}z", "#f0b93a", LINE, 1.2)
    s += path("".join(f"M{f(x + 10 + k * 12)} 133l-2 13" for k in range(int((w - 20) / 12) + 1)), "none", "#fff4d6", 3)
    s += rect(x + w / 2 - 30, 134, 60, 12, "#2c5a3e", "#f3d58a", 1.2, rx=2)
    s += text(x + w / 2, 144, "عصير قصب", 9.5, "#ffe7a0")
    # bundles of sugar cane leaning at both sides of the stand
    for bx, lean in ((x + 14, 1), (x + w - 14, -1)):
        for k in range(5):
            x0 = bx + (k - 2) * 2.4
            d = f"M{f(x0)} 206L{f(x0 + lean * (6 + k))} 150"
            s += path(d, "none", LINE, 3.6) + path(d, "none", ["#9fbf4a", "#b8c95a", "#8fae3e"][k % 3], 2.2)
            for j in range(1, 5):
                t = j / 5
                nx, ny = x0 + lean * (6 + k) * t, 206 - 56 * t
                s += path(f"M{f(nx - 1.6)} {f(ny)}h3.2", "none", "#6b7f2a", 0.9)
        s += path(f"M{f(bx + lean * 8)} 150q{f(lean * 6)} -8 {f(lean * 12)} -6M{f(bx + lean * 6)} 151q{f(-lean * 4)} -9 {f(lean * 2)} -12", "none", "#7da53f", 1.6)
    # counter with glasses of juice and a pile of oranges and mangoes
    s += rect(x + 14, 184, w - 28, 22, "#b9875a", LINE, 1.2)
    s += rect(x + 14, 184, w - 28, 3, "#d9a873", None)
    for k in range(5):
        gx = x + 24 + k * (w - 48) / 4
        s += path(f"M{f(gx - 3.2)} 174h6.4l-0.8 9.6h-4.8z", "#e9eed8", LINE, 0.8)
        s += path(f"M{f(gx - 2.8)} 177h5.6l-0.6 6.2h-4.4z", ["#e7b33a", "#9fc14a", "#e7b33a", "#c75a2c", "#9fc14a"][k], None)
    for k in range(7):
        ox = x + 22 + k * 8.5
        s += ell(ox, 194 + (k % 2) * 3, 4.2, 4, "#f08a24", LINE, 0.8)
    return s


def bakery(x, w):
    s = facade(x, w, 96, "#dcb991", "#bb956b")
    s += window_shutters(x + w / 2 - 12, 106, 24, 24, "#6b7f9a")
    # laundry line from the window
    s += path(f"M{f(x)} 102Q{f(x + w / 2)} 112 {f(x + w)} 101", "none", "#8a7a66", 0.8)
    for k, col in enumerate(("#d9573c", "#f3e3c8", "#4f8fb4", "#e2a12a")):
        cx = x + 10 + k * (w - 20) / 3.4
        cy = 102 + 9 * math.sin(math.pi * (cx - x) / w) * 0.8
        s += path(f"M{f(cx - 4)} {f(cy)}h8l1 9h-10z", col, LINE, 0.8)
    s += rect(x + 8, 148, w - 16, 60, "url(#shopdark)", LINE, LW)
    s += rect(x + w / 2 - 26, 136, 52, 12, "#7a2c1e", "#f3d58a", 1.2, rx=2)
    s += text(x + w / 2, 146, "فرن بلدي", 9.5, "#ffe7a0")
    # bread rack: rows of baladi loaves
    for row in range(3):
        y = 160 + row * 15
        s += rect(x + 14, y + 8, w - 28, 2, "#8d6a4a", None)
        for k in range(int((w - 30) / 13)):
            s += ell(x + 22 + k * 13, y + 5, 6, 3.6, "#e2b06e", LINE, 0.8)
    return s


def bunting(y0, sag, x0, x1, colors=("#d9573c", "#f0b93a", "#3f8f5a", "#4f8fb4", "#f3e3c8")):
    s = ""
    n = int((x1 - x0) / 13)
    pts = []
    for k in range(n + 1):
        t = k / n
        x = x0 + (x1 - x0) * t
        y = y0 + sag * 4 * t * (1 - t)
        pts.append((x, y))
    s += path("M" + " L".join(f"{f(x)} {f(y)}" for x, y in pts), "none", "#7a6a56", 0.8)
    for k in range(n):
        (xa, ya), (xb, yb) = pts[k], pts[k + 1]
        mx, my = (xa + xb) / 2, (ya + yb) / 2
        s += path(f"M{f(xa + 1)} {f(ya)}L{f(xb - 1)} {f(yb)}L{f(mx)} {f(my + 9)}Z", colors[k % len(colors)], LINE, 0.6)
    return s


def pavement():
    s = rect(0, 198, W, 16, "url(#pave)", None)
    s += path("M0 198H844", "none", "#8d7458", 1.4)
    s += path("".join(f"M{x} 198l-6 16" for x in range(30, W, 46)), "none", "#a58c6e", 0.9)
    return s


CART_POST = '<rect x="18" y="40" width="9" height="176" fill="#8a5a2e" stroke="#2b1a10" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"></rect><g transform="translate(36 46) scale(1)"><path d="M12 0v4" fill="none" stroke="#2b1a10" stroke-width="1.5" stroke-linejoin="round" stroke-linecap="round"></path><path d="M2 12h20l-3 26h-14z" fill="#ffc94a" stroke="#2b1a10" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"></path><path d="M8 15h8l-1.5 20h-5z" fill="#fff4dc"></path><path d="M4 12l8-9 8 9z" fill="#e0a520" stroke="#2b1a10" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"></path><path d="M4 38h16l-3 6h-10z" fill="#e0a520" stroke="#2b1a10" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"></path><path d="M12 44v8" fill="none" stroke="#b8321f" stroke-width="2.5" stroke-linejoin="round" stroke-linecap="round"></path></g><g transform="translate(4 156) scale(0.52)"><ellipse cx="50" cy="106" rx="42" ry="5" fill="#2b1a10" fill-opacity="0.15"></ellipse><rect x="13" y="60" width="6" height="44" fill="#8a5a2e" stroke="#2b1a10" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"></rect><rect x="81" y="60" width="6" height="44" fill="#8a5a2e" stroke="#2b1a10" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"></rect><path d="M17 98L83 70" fill="none" stroke="#6b4321" stroke-width="3" stroke-linejoin="round" stroke-linecap="round"></path><rect x="25" y="5" width="14" height="17" fill="#c9772e" stroke="#2b1a10" stroke-width="2.5" stroke-linejoin="round" stroke-linecap="round"></rect><ellipse cx="32" cy="38" rx="16" ry="19" fill="#c9772e"></ellipse><path d="M32 19A16 19 0 0 1 32 57A25.92 31.16 0 0 0 32 19Z" fill="#a85d1f"></path><path d="M22 36q0-9 5-13" fill="none" stroke="#e9a35a" stroke-width="3" stroke-linejoin="round" stroke-linecap="round"></path><ellipse cx="32" cy="38" rx="16" ry="19" fill="none" stroke="#2b1a10" stroke-width="2.5" stroke-linejoin="round" stroke-linecap="round"></ellipse><ellipse cx="32" cy="5" rx="9" ry="3" fill="#a85d1f" stroke="#2b1a10" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"></ellipse><rect x="61" y="5" width="14" height="17" fill="#c9772e" stroke="#2b1a10" stroke-width="2.5" stroke-linejoin="round" stroke-linecap="round"></rect><ellipse cx="68" cy="38" rx="16" ry="19" fill="#c9772e"></ellipse><path d="M68 19A16 19 0 0 1 68 57A25.92 31.16 0 0 0 68 19Z" fill="#a85d1f"></path><path d="M58 36q0-9 5-13" fill="none" stroke="#e9a35a" stroke-width="3" stroke-linejoin="round" stroke-linecap="round"></path><ellipse cx="68" cy="38" rx="16" ry="19" fill="none" stroke="#2b1a10" stroke-width="2.5" stroke-linejoin="round" stroke-linecap="round"></ellipse><ellipse cx="68" cy="5" rx="9" ry="3" fill="#a85d1f" stroke="#2b1a10" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"></ellipse><rect x="8" y="56" width="84" height="8" fill="#8a5a2e" stroke="#2b1a10" stroke-width="2.5" stroke-linejoin="round" stroke-linecap="round"></rect></g>'


def street():
    s = skyline()
    s += spice_shop(-6, 150)
    s += coffee_house(144, 176)
    s += mosque_gate(320, 128)
    s += juice_stand(448, 160)
    s += bakery(608, 150)
    s += facade(758, 92, 80, "#e1c7a0", "#c3a57b") + mashrabiya(772, 92, 44, 36)
    s += rect(764, 148, 80, 60, "url(#shopdark)", LINE, LW)
    # strings across the lane, high up
    s += bunting(58, 18, -10, 330) + bunting(54, 22, 300, 640) + bunting(60, 16, 620, 860)
    s += pavement()
    # morning light from the left
    s += rect(0, 40, W, 174, "url(#sun)", None)
    s += CART_POST
    return s


def svg(scale):
    body = street()
    return (f'<svg xmlns="http://www.w3.org/2000/svg" width="{int(W * scale)}" height="{int(390 * scale)}" viewBox="0 0 {W} 390">'
            f'<defs>{DEFS}</defs><g>{body}</g></svg>')


if __name__ == "__main__":
    open("/tmp/street.svg", "w").write(svg(SCALE))
    subprocess.run(["rsvg-convert", "/tmp/street.svg", "-o", OUT], check=True)
