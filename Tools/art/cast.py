#!/usr/bin/env python3
"""Customer cast for «مائدة عم إبراهيم», drawn as SVG in the look of the supplied character art:
thick dark-brown outline, big round eyes with a highlight, heavy brows, two-tone flat shading, large heads.

Every figure lives in a 170x330 box, feet on y=322, centred on x=85. person(spec) returns the SVG body.
Light comes from the left, so the darker tone sits on the viewer's right.
"""

OUT = "#27100e"   # outline colour sampled from the character art
SWO = 2.6         # outline width at scale 1
BOX_W, BOX_H, GROUND, CX = 170, 330, 322, 85
MOUTH = "#5a2318"
TONGUE = "#e2807a"
WHITE = "#ffffff"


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


def C(cx, cy, r, fill="none", stroke=None, sw=2, op=None):
    return f'<circle cx="{f(cx)}" cy="{f(cy)}" r="{f(r)}" fill="{fill}"{_st(stroke, sw)}{_op(op)}></circle>'


def E(cx, cy, rx, ry, fill="none", stroke=None, sw=2, op=None):
    return f'<ellipse cx="{f(cx)}" cy="{f(cy)}" rx="{f(rx)}" ry="{f(ry)}" fill="{fill}"{_st(stroke, sw)}{_op(op)}></ellipse>'


def Gt(x, y, s, body):
    return f'<g transform="translate({f(x)} {f(y)}) scale({f(s, 3)})">{body}</g>'


def Gx(x, y, sx, sy, body):
    return f'<g transform="translate({f(x)} {f(y)}) scale({f(sx, 3)} {f(sy, 3)})">{body}</g>'


def pts(*xy):
    """Formats numbers for a path: pts(1, 2.5, 3) -> '1 2.5 3'."""
    return " ".join(f(v) for v in xy)


def shade(hexc, k=0.84):
    r, g, b = (int(hexc[i:i + 2], 16) for i in (1, 3, 5))
    return "#%02x%02x%02x" % (int(r * k), int(g * k), int(b * k))


def tint(hexc, k=0.3):
    r, g, b = (int(hexc[i:i + 2], 16) for i in (1, 3, 5))
    return "#%02x%02x%02x" % (int(r + (255 - r) * k), int(g + (255 - g) * k), int(b + (255 - b) * k))


def lum(hexc):
    r, g, b = (int(hexc[i:i + 2], 16) / 255 for i in (1, 3, 5))
    return 0.2126 * r + 0.7152 * g + 0.0722 * b


def line_tone(col, k=0.76):
    """Colour for fold and seam lines: darker on light cloth, lighter on dark cloth."""
    return tint(col, 0.26) if lum(col) < 0.3 else shade(col, k)


# ---------------------------------------------------------------- head

HEAD = {
    "man": "M-38 -4C-38 -30 -22 -44 0 -44C22 -44 38 -30 38 -4C38 18 31 33 18 40C9 45 -9 45 -18 40C-31 33 -38 18 -38 -4Z",
    "soft": "M-37 -4C-37 -30 -22 -44 0 -44C22 -44 37 -30 37 -4C37 16 29 31 15 39C7 44 -7 44 -15 39C-29 31 -37 16 -37 -4Z",
    "kid": "M-39 0C-39 -28 -23 -42 0 -42C23 -42 39 -28 39 0C39 20 30 33 17 39C8 43.5 -8 43.5 -17 39C-30 33 -39 20 -39 0Z",
}
HEAD_SHADE = {
    "man": "M38 -4C38 18 31 33 18 40C9 45 -9 45 -18 40C-5 40 13 36 23 26C31 17 35 7 38 -4Z",
    "soft": "M37 -4C37 16 29 31 15 39C7 44 -7 44 -15 39C-3 39 12 35 21 25C29 16 34 7 37 -4Z",
    "kid": "M39 0C39 20 30 33 17 39C8 43.5 -8 43.5 -17 39C-4 39 13 35 23 25C31 17 36 9 39 0Z",
}
BEARD = "M-37.5 2C-37.5 25 -24 44 0 47.5C24 44 37.5 25 37.5 2C33 14 27 19.5 19 19C13 14.5 6 16 0 18C-6 16 -13 14.5 -19 19C-27 19.5 -33 14 -37.5 2Z"
STUBBLE = "M-36 5C-36 24 -24 40 0 43C24 40 36 24 36 5C32 15 26 19.5 18 18.5C12 14.5 5 16 0 18C-5 16 -12 14.5 -18 18.5C-26 19.5 -32 15 -36 5Z"
HIJAB_OPEN = "M-31 -6C-31 -24 -18 -33.5 0 -33.5C18 -33.5 31 -24 31 -6C31 14 26 30 14 38.5C7 43 -7 43 -14 38.5C-26 30 -31 14 -31 -6Z"
TARHA_OPEN = "M-32 -6C-32 -27 -18 -39 0 -39C18 -39 32 -27 32 -6C32 14 26 30 14 38.5C7 43 -7 43 -14 38.5C-26 30 -32 14 -32 -6Z"
HIJAB_OUT = ("M0 -51.5C27 -51.5 46 -32 46 -4C46 14 44 26 48 37C52 48 61 54 64 64C52 71 30 75 0 75C-30 75 -52 71 -64 64"
             "C-61 54 -52 48 -48 37C-44 26 -46 14 -46 -4C-46 -32 -27 -51.5 0 -51.5Z")
KHIMAR_OUT = ("M0 -51.5C27 -51.5 46 -32 46 -4C46 14 45 26 50 38C58 56 74 84 80 122C56 134 28 138 0 138C-28 138 -56 134 -80 122"
              "C-74 84 -58 56 -50 38C-45 26 -46 14 -46 -4C-46 -32 -27 -51.5 0 -51.5Z")


def eye(x, y, rx, ry, iris, sw, side, lash=False, lid=None, look=(0.0, 0.3), detail=1):
    if not detail:
        return E(x, y + 1, rx * 0.5, ry * 0.62, OUT)
    s = E(x, y, rx, ry, WHITE, OUT, sw)
    ix, iy = x + look[0], y + look[1]
    s += C(ix, iy, rx * 0.62, iris) + C(ix, iy, rx * 0.47, "#150a06") + C(ix - rx * 0.25, iy - rx * 0.29, rx * 0.19, WHITE)
    if lash:
        s += P(f"M{pts(x - rx, y - 0.6)}A{pts(rx, ry)} 0 0 1 {pts(x + rx, y - 0.6)}", "none", OUT, sw + 1.1)
        s += P(f"M{pts(x + side * rx * 0.84, y - ry * 0.66)}l{pts(side * 4.4, -3.2)}", "none", OUT, sw * 0.85)
    if lid:
        s += P(f"M{pts(x - rx * 0.78, y + ry + 2.4)}q{pts(rx * 0.78, 3.2, rx * 1.56, 0)}", "none", lid, 1.3)
    return s


def mouth(kind, sw, y=0.0, w=1.0, lip="#c9605f", detail=1):
    a = 15 * w
    if not detail:
        return P(f"M{pts(-a * 0.7, 25 + y)}Q{pts(0, 33 + y, a * 0.7, 25 + y)}", "none", OUT, sw)
    if kind in ("open", "gap"):
        d = (f"M{pts(-a, 22 + y)}Q{pts(0, 27 + y, a, 22 + y)}Q{pts(a * 0.9, 37 + y, 0, 37.6 + y)}"
             f"Q{pts(-a * 0.9, 37 + y, -a, 22 + y)}Z")
        s = P(d, MOUTH)
        s += P(f"M{pts(-a + 1.6, 23.2 + y)}Q{pts(0, 27.9 + y, a - 1.6, 23.2 + y)}L{pts(a - 2.8, 27 + y)}"
               f"Q{pts(0, 31.6 + y, -a + 2.8, 27 + y)}Z", WHITE)
        if kind == "gap":
            s += P(f"M{pts(-5.6, 24 + y)}h4.8v7h-4.8z", MOUTH)
        s += P(f"M{pts(-a * 0.5, 34.8 + y)}Q{pts(0, 30.8 + y, a * 0.5, 34.8 + y)}Q{pts(a * 0.3, 37.2 + y, 0, 37.3 + y)}"
               f"Q{pts(-a * 0.3, 37.2 + y, -a * 0.5, 34.8 + y)}Z", TONGUE)
        return s + P(d, "none", OUT, sw)
    if kind == "grin":
        d = f"M{pts(-a, 23 + y)}Q{pts(0, 28 + y, a, 23 + y)}Q{pts(a * 0.72, 34 + y, 0, 34.4 + y)}Q{pts(-a * 0.72, 34 + y, -a, 23 + y)}Z"
        return (P(d, WHITE) + P(f"M{pts(-a + 3.4, 28 + y)}Q{pts(0, 32 + y, a - 3.4, 28 + y)}", "none", "#c9bfb6", 1.3)
                + P(d, "none", OUT, sw))
    s = P(f"M{pts(-a * 0.9, 24 + y)}Q{pts(0, 34 + y, a * 0.9, 24 + y)}", "none", OUT, sw + 0.3)
    if kind == "lips":
        s = (P(f"M{pts(-a * 0.5, 29.8 + y)}Q{pts(0, 37.6 + y, a * 0.5, 29.8 + y)}Q{pts(0, 33.4 + y, -a * 0.5, 29.8 + y)}Z", lip)
             + s)
    return s


def nose(kind, skin, sw, detail=1):
    if not detail:
        return ""
    sh = shade(skin, 0.86)
    if kind == "big":
        return (P("M-2.5 -5C-4 4 -9.5 9 -9.5 14.5C-9.5 18 -7 20.2 -4 21C-5.5 15 -3 6 -2.5 -5Z", sh)
                + P("M-2.5 -5C-4 4 -9.5 9 -9.5 14.5C-9.5 19.5 -4.5 21.5 0 21.5C5 21.5 9.5 19.5 9.5 15", "none", OUT, sw))
    if kind == "med":
        return (P("M-2 1C-3 7 -7.6 10 -7.6 14.5C-7.6 17.6 -5.6 19.4 -3 20C-4.2 15 -2.4 8 -2 1Z", sh)
                + P("M-2 1C-3 7 -7.6 10 -7.6 14.5C-7.6 18.6 -3.6 20.2 0 20.2C4 20.2 7.6 18.6 7.6 15", "none", OUT, sw))
    if kind == "small":
        return P("M-4.6 13Q0 19.4 4.6 13", "none", OUT, sw)
    return P("M-3.4 12.4Q0 17 3.4 12.4", "none", OUT, sw)


def hair_front(style, col, sw, detail=1):
    """Hair that sits on top of the head (drawn after the face)."""
    sh = shade(col, 0.8)
    if style == "short":
        d = ("M-39.5 -2C-42 -32 -23 -49 0 -49C23 -49 42 -32 39.5 -2C37.5 -12 35 -20 31 -25"
             "C20 -31 -20 -31 -31 -25C-35 -20 -37.5 -12 -39.5 -2Z")
        return P(d, col) + P("M0 -49C23 -49 42 -32 39.5 -2C37.5 -12 35 -20 31 -25C26 -27.8 20 -29 13 -29.6C22 -36 16 -46 0 -49Z", sh) + P(d, "none", OUT, sw)
    if style == "fringe":
        d = ("M-39.5 0C-42 -32 -23 -49 0 -49C23 -49 42 -32 39.5 0C38 -9 36 -16 33 -21"
             "C27 -19 22 -23 19 -28C14 -21 6 -21 2 -27C-3 -20 -12 -20 -16 -27C-20 -21 -28 -20 -33 -21C-36 -16 -38 -9 -39.5 0Z")
        return P(d, col) + P("M0 -49C23 -49 42 -32 39.5 0C38 -9 36 -16 33 -21C29 -20 25 -21 22 -24C26 -34 18 -46 0 -49Z", sh) + P(d, "none", OUT, sw)
    if style == "side":
        d = ("M-39.5 -2C-42 -32 -23 -49 0 -49C23 -49 42 -32 39.5 -2C38 -12 36 -19 32 -24"
             "C24 -30 6 -33 -14 -31C-22 -30 -30 -27 -33 -22C-36 -17 -38 -10 -39.5 -2Z")
        s = P(d, col) + P("M0 -49C23 -49 42 -32 39.5 -2C38 -12 36 -19 32 -24C28 -27 22 -29 15 -30.6C24 -36 17 -46 0 -49Z", sh)
        if detail:
            s += P("M-14 -31Q-11 -41 -5 -48", "none", sh, 1.6)
        return s + P(d, "none", OUT, sw)
    if style == "receding":
        d = ("M-39.5 -2C-42 -30 -25 -48 0 -48C25 -48 42 -30 39.5 -2C38 -12 36 -19 32 -24"
             "C27 -34 18 -40 10 -37C5 -41 -5 -41 -10 -37C-18 -40 -27 -34 -32 -24C-36 -19 -38 -12 -39.5 -2Z")
        return P(d, col) + P("M0 -48C25 -48 42 -30 39.5 -2C38 -12 36 -19 32 -24C29 -30 25 -34 20 -36.6C22 -41 14 -46 0 -48Z", sh) + P(d, "none", OUT, sw)
    if style == "tufts":
        s = ""
        for k in (-1, 1):
            d = f"M{pts(k * 39, 0)}C{pts(k * 42.5, -14, k * 39.5, -28, k * 30, -34)}C{pts(k * 33.5, -24, k * 33.5, -12, k * 34.5, -2)}Z"
            s += P(d, col if k < 0 else sh, OUT, sw)
        return s
    if style == "curly":
        blobs = [(-33, -14, 9), (-33, -27, 11), (-24, -39, 12), (-9, -46, 12.5), (8, -46, 12.5), (23, -39, 12), (33, -27, 11),
                 (33, -14, 9), (-14, -31, 11), (2, -33, 11), (17, -31, 11)]
        s = "".join(C(x, y, r, col, OUT, sw * 2) for x, y, r in blobs)
        s += "".join(C(x, y, r, sh if x > 12 else col) for x, y, r in blobs)
        if detail:
            s += P("M-22 -40q5 -5 10 -1M-2 -46q5 -4 10 0M18 -38q5 -3 9 2M-30 -24q4 -4 8 0", "none", shade(col, 0.6), 1.5)
        return s
    if style == "part":  # centre parting, used with braids, puffs, bun and ponytail
        d = ("M-39.5 2C-42 -32 -23 -49 0 -49C23 -49 42 -32 39.5 2C38 -8 35 -17 30 -23"
             "C22 -27 8 -31 0 -36C-8 -31 -22 -27 -30 -23C-35 -17 -38 -8 -39.5 2Z")
        s = P(d, col) + P("M0 -49C23 -49 42 -32 39.5 2C38 -8 35 -17 30 -23C26 -25 21 -27 16 -29C24 -36 17 -46 0 -49Z", sh)
        if detail:
            s += P("M0 -48V-36", "none", sh, 1.6)
        return s + P(d, "none", OUT, sw)
    if style == "sweep":  # fringe swept to the viewer's right
        d = ("M-39.5 2C-42 -32 -23 -49 0 -49C23 -49 42 -32 39.5 2C38.5 -8 36 -16 32 -22"
             "C16 -22 -8 -27 -24 -38C-28 -30 -33 -22 -35 -14C-37 -9 -38.5 -4 -39.5 2Z")
        s = P(d, col) + P("M0 -49C23 -49 42 -32 39.5 2C38.5 -8 36 -16 32 -22C27 -22 21 -22.6 15 -24C24 -32 17 -45 0 -49Z", sh)
        return s + P(d, "none", OUT, sw)
    return ""


def hair_back(style, col, sw, bow=None):
    """Hair behind the head (drawn before the body)."""
    sh = shade(col, 0.8)
    if style == "ponytail":
        d = "M26 -34C50 -40 66 -14 60 18C57 32 52 42 45 49C48 32 44 12 34 -6Z"
        return P(d, sh, OUT, sw)
    if style == "bun":
        return C(0, -53, 13.5, col, OUT, sw) + P("M-8 -58q8 -5 16 0", "none", sh, 1.6)
    if style == "puffs":
        s = ""
        for k in (-1, 1):
            s += C(k * 41, -31, 15, col if k < 0 else sh, OUT, sw)
        return s
    if style == "bob":
        d = "M-45 0C-48 -36 -26 -53 0 -53C26 -53 48 -36 45 0C46.5 16 45 28 41 38L-41 38C-45 28 -46.5 16 -45 0Z"
        return P(d, col) + P("M0 -53C26 -53 48 -36 45 0C46.5 16 45 28 41 38L24 38C34 20 34 -30 0 -53Z", sh) + P(d, "none", OUT, sw)
    return ""


def braids(col, sw, bow):
    s = ""
    sh = shade(col, 0.8)
    for k in (-1, 1):
        c = col if k < 0 else sh
        for i, (x, y) in enumerate(((40, 16), (43, 30), (44.5, 44), (45, 58))):
            s += E(k * x, y, 7.6 - i * 0.5, 8.4, c, OUT, sw)
        s += P(f"M{pts(k * 45, 64)}l{pts(-6, 11)}h12z", c, OUT, sw)
        if bow:
            s += P(f"M{pts(k * 45, 63)}l-8.5 -5.5v11zM{pts(k * 45, 63)}l8.5 -5.5v11z", bow, OUT, sw * 0.8) + C(k * 45, 63, 2.6, shade(bow), OUT, sw * 0.7)
    return s


def bows(col, sw):
    s = ""
    for k in (-1, 1):
        x, y = k * 33, -24
        s += P(f"M{pts(x, y)}l-8 -5.5v11zM{pts(x, y)}l8 -5.5v11z", col, OUT, sw * 0.8) + C(x, y, 2.8, shade(col), OUT, sw * 0.7)
    return s


def hat(kind, col, sw, detail=1, band=None):
    sh = shade(col, 0.88)
    if kind == "taqiyah":
        d = "M-37.5 -17C-39 -40 -22 -53 0 -53C22 -53 39 -40 37.5 -17C24 -24.5 -24 -24.5 -37.5 -17Z"
        s = P(d, col) + P("M0 -53C22 -53 39 -40 37.5 -17C33 -19.4 28 -21 22.5 -22C30 -34 22 -48 0 -53Z", sh)
        if detail:
            s += P("M-37 -24.5C-24 -31.5 24 -31.5 37 -24.5", "none", shade(col, 0.78), 1.6)
            v = ""
            for x in (-24, -12, 0, 12, 24):
                for row, y0 in enumerate((-45, -37)):
                    y = y0 + abs(x) * (0.2 + row * 0.07)
                    v += f"M{pts(x - 2.6, y)}l2.6 3 2.6 -3"
            s += P(v, "none", shade(col, 0.74), 1.4)
        return s + P(d, "none", OUT, sw)
    if kind == "cap":
        d = "M-38 -18C-39 -41 -22 -53 0 -53C22 -53 39 -41 38 -18C24 -24 -24 -24 -38 -18Z"
        vis = "M-40 -19.5C-28 -26 22 -26.5 38 -19C30 -12.5 -22 -9.5 -47 -10.5C-51.5 -13 -47 -17 -40 -19.5Z"
        s = P(d, col) + P("M0 -53C22 -53 39 -41 38 -18C33 -20 28 -21.4 22.5 -22.4C30 -34 22 -48 0 -53Z", sh)
        if detail:
            s += P("M0 -53C-7 -44 -9 -34 -8 -24M0 -53C7 -44 9 -34 8 -24", "none", shade(col, 0.76), 1.5)
        s += P(d, "none", OUT, sw) + P(vis, shade(col, 0.8), OUT, sw) + C(0, -53, 2.8, shade(col, 0.8), OUT, sw * 0.7)
        return s
    if kind == "helmet":
        d = ("M-44 2C-48 -34 -26 -56 0 -56C26 -56 48 -34 44 2C44 9 39.5 9.5 39 4C38 -7 34 -16 30 -20.5"
             "C18 -26.5 -18 -26.5 -30 -20.5C-34 -16 -38 -7 -39 4C-39.5 9.5 -44 9 -44 2Z")
        s = P(d, col) + P("M0 -56C26 -56 48 -34 44 2C44 9 39.5 9.5 39 4C38 -7 34 -16 30 -20.5C27 -22 23.6 -23 20 -23.8C30 -36 22 -50 0 -56Z", sh)
        if detail and band:
            s += P("M-7 -55.6C-9 -44 -9 -34 -8 -24.6L8 -24.6C9 -34 9 -44 7 -55.6Z", band)
        s += P(d, "none", OUT, sw)
        s += P("M-30 -20.5C-18 -26.5 18 -26.5 30 -20.5C20 -16.5 -20 -16.5 -30 -20.5Z", shade(col, 0.7), OUT, sw * 0.8)
        return s
    return ""


_CLIP = [0]


def _scale_x(d, k):
    """Scales every x of an absolute M/C/L/Z path (numbers come in x y pairs)."""
    import re as _re
    out, nums = [], []
    for tok in _re.findall(r"[MCLZ]|-?\d*\.?\d+", d):
        if tok in "MCLZ":
            out.append(tok)
        else:
            nums.append(tok)
            out.append(tok)
    res, idx = [], 0
    for tok in out:
        if tok in "MCLZ":
            res.append(tok)
        else:
            v = float(tok)
            res.append(f"{v * k:.3f}" if idx % 2 == 0 else f"{v:.3f}")
            res.append(" ")
            idx += 1
    return "".join(res).replace(" M", "M").replace(" C", "C").replace(" L", "L").replace(" Z", "Z")


def head(sp, sw, detail=1, look=(0.0, 0.3)):
    """Returns (back, drape, front): hair behind the body, the scarf drape over the shoulders, and the head itself."""
    skin = sp["skin"]
    sh = shade(skin, 0.86)
    age = sp.get("age", "young")
    shape = sp.get("shape", "man")
    hs_style = sp.get("hair")           # (style, colour) or None
    scarf = sp.get("scarf")             # (kind, colour[, under colour]) or None
    hatspec = sp.get("hat")             # (kind, colour[, band]) or None
    fem = sp.get("lash", False)
    swi = sw * 0.8
    back = drape = ""
    front = ""
    default_lines = {"old": ("forehead", "crow", "under", "smile", "chin"), "mid": ("smile",) if fem else ("under", "smile", "chin")}
    lines = sp.get("lines", default_lines.get(age, ())) if detail else ()

    if hs_style:
        back += hair_back(hs_style[0], hs_style[1], sw)
    # neck (a headscarf wraps under the chin and covers it)
    if not scarf:
        front += P("M-11.5 30L-11.5 54Q0 58.5 11.5 54L11.5 30Z", sh, OUT, sw)
    # scarf: back shape first (it also covers the shoulders), the frame goes on after the face
    if scarf:
        kind, sc = scarf[0], scarf[1]
        outer = KHIMAR_OUT if kind == "khimar" else HIJAB_OUT
        ssh = shade(sc, 0.86)
        drape += P(outer, sc)
        if kind == "khimar":
            drape += P("M0 -51.5C27 -51.5 46 -32 46 -4C46 14 45 26 50 38C58 56 74 84 80 122C66 129 50 133.5 34 136C44 96 40 60 30 44C40 20 40 -30 0 -51.5Z", ssh)
            if detail:
                drape += P("M-20 60Q-30 96 -36 132M22 62Q28 96 30 134M-2 70V136", "none", line_tone(sc, 0.86), 1.6)
        else:
            drape += P("M0 -51.5C27 -51.5 46 -32 46 -4C46 14 44 26 48 37C52 48 61 54 64 64C54 70 40 73 24 74.4C36 60 34 48 31 40C40 20 40 -30 0 -51.5Z", ssh)
            if detail:
                drape += P("M-30 52Q-8 70 26 60M-44 62Q-30 70 -12 72", "none", line_tone(sc, 0.84), 1.6)
        drape += P(outer, "none", OUT, sw)
    # ears
    if not scarf and not (hatspec and hatspec[0] == "helmet"):
        ex = 39.5 if shape != "kid" else 40.5
        for k in (-1, 1):
            front += E(k * ex, 6, 7.6, 10.2, skin if k < 0 else sh, OUT, sw)
            if detail:
                front += P(f"M{pts(k * (ex + 1.6), 1)}q{pts(k * 3.6, 5, 0, 10)}", "none", shade(skin, 0.72), 1.5)
    # head
    front += P(HEAD[shape], skin) + P(HEAD_SHADE[shape], sh, op=0.75)
    fh = sp.get("facial")
    if fh and fh[0] == "stubble" and detail:
        front += P(STUBBLE, "#2a1a12", op=0.17)
    if "forehead" in lines:
        front += P("M-14 -27Q0 -30.5 14 -27M-10 -21.5Q0 -24 10 -21.5", "none", shade(skin, 0.84), 1.4)
    if sp.get("blush") and detail:
        front += C(-26, 19, 6.2, "#e8705f", op=0.32) + C(26, 19, 6.2, "#e8705f", op=0.32)
    front += P(HEAD[shape], "none", OUT, sw)
    if fh and fh[0] == "beard":
        front += P(BEARD, fh[1]) + P("M0 47.5C24 44 37.5 25 37.5 2C33 14 27 19.5 19 19C24 30 18 42 0 47.5Z", shade(fh[1], 0.9)) + P(BEARD, "none", OUT, sw)
    # face
    ex = sp.get("eye_x", 19.0 if not scarf else 17.6)
    kid = shape == "kid"
    rx, ry = (10.2, 10.0) if kid else ((9.7, 9.2) if fem else (9.8, 8.6))
    ey = 3.0 if kid else 2.0
    iris = sp.get("iris", "#3f2114")
    lid = shade(skin, 0.84) if "under" in lines else None
    for k in (-1, 1):
        front += eye(k * ex, ey, rx, ry, iris, swi, k, lash=fem and bool(detail), lid=lid if detail else None, look=look, detail=detail)
    # brows
    bc = sp.get("brow", OUT)
    bw = sp.get("brow_w", 5.0 if not fem and not kid else 2.9)
    by = ey - ry - (7.8 if not fem and not kid else 6.0)
    if detail:
        for k in (-1, 1):
            front += P(f"M{pts(k * (ex - 9.5), by + 2.6)}Q{pts(k * ex, by - 4.4, k * (ex + 9.5), by + 3.2)}", "none", bc, bw)
    if "crow" in lines:
        for k in (-1, 1):
            front += P(f"M{pts(k * 30.5, ey - 3)}l{pts(k * 3.8, -1.8)}M{pts(k * 31, ey + 1.6)}l{pts(k * 4.2, 0.4)}", "none", shade(skin, 0.82), 1.3)
    nk = sp.get("nose", "med")
    front += nose(nk, skin, swi, detail)
    if "smile" in lines:
        for k in (-1, 1):
            front += P(f"M{pts(k * 15.5, 14.5)}Q{pts(k * 21.5, 22, k * 18.5, 30)}", "none", shade(skin, 0.82), 1.4)
    mk = sp.get("mouth", "smile")
    if fh and fh[0] in ("moustache", "walrus"):
        mc = fh[1]
        front += mouth(mk, swi, y=3.2 if mk in ("smile", "lips") else 2.6, w=0.62 if mk in ("smile", "lips") else 0.72, detail=detail)
        if fh[0] == "walrus":
            md = "M-19 22C-14 12.5 -4 14.5 0 17.5C4 14.5 14 12.5 19 22C13 27 5 26 0 23.5C-5 26 -13 27 -19 22Z"
        else:
            md = "M-15 20.8C-10 14 -3 16 0 18.4C3 16 10 14 15 20.8C10 24 4 23.4 0 22C-4 23.4 -10 24 -15 20.8Z"
        front += P(md, mc, OUT, sw * 0.72)
    else:
        front += mouth(mk, swi, w=sp.get("mouth_w", 1.0 if not kid else 0.86), detail=detail)
    if "chin" in lines and not (fh and fh[0] == "beard"):
        front += P("M-5.5 41q5.5 2.2 11 0", "none", shade(skin, 0.82), 1.4)
    # hair, scarf frame, hat
    if hs_style:
        front += hair_front(hs_style[0] if hs_style[0] not in ("ponytail", "bun", "puffs", "braids", "bob") else sp.get("fringe", "part"),
                            hs_style[1], sw, detail)
        if hs_style[0] == "braids":
            front += braids(hs_style[1], sw, sp.get("bow"))
        if hs_style[0] == "puffs" and sp.get("bow"):
            front += bows(sp["bow"], sw)
        if hs_style[0] == "ponytail" and detail:
            front += C(33, -27, 3.6, sp.get("bow", "#d6402f"), OUT, sw * 0.7)
    if scarf:
        kind, sc = scarf[0], scarf[1]
        opening = TARHA_OPEN if kind == "tarha" else HIJAB_OPEN
        ring = "M-47 -6C-47 -33 -27 -52.5 0 -52.5C27 -52.5 47 -33 47 -6C47 16 42 34 30 46L-30 46C-42 34 -47 16 -47 -6Z"
        if len(scarf) > 2 and detail:
            front += P("M-31 -8C-31 -24 -18 -33.5 0 -33.5C18 -33.5 31 -24 31 -8C24 -22 12 -27.5 0 -27.5C-12 -27.5 -24 -22 -31 -8Z", scarf[2])
        front += P(ring + opening, sc, extra=' fill-rule="evenodd"')
        front += P("M0 -52.5C27 -52.5 47 -33 47 -6C47 16 42 34 30 46L20 46C28 36 31 14 31 -6C31 -24 18 -33.5 0 -33.5Z", shade(sc, 0.86), op=0.9)
        front += P(opening, "none", OUT, sw)
        front += P("M-47 -6C-47 -33 -27 -52.5 0 -52.5C27 -52.5 47 -33 47 -6", "none", OUT, sw)
        # the ring's sides, down to where the drape (drawn under the head, 0.93 as wide) comes out from behind it:
        # clipped to outside the drape so no stray line crosses the cloth below
        outer = KHIMAR_OUT if kind == "khimar" else HIJAB_OUT
        _CLIP[0] += 1
        cid = f"ringclip{_CLIP[0]}"
        front += (f'<clipPath id="{cid}"><path clip-rule="evenodd" d="M-300 -300H300V300H-300Z{_scale_x(outer, 0.93)}"/></clipPath>'
                  f'<g clip-path="url(#{cid})">' + P("M-47 -6C-47 16 -42 34 -30 46M47 -6C47 16 42 34 30 46", "none", OUT, sw) + "</g>")
        if detail:
            front += P("M-13 41.5Q0 50 13 41.5", "none", line_tone(sc), 1.6)
    if hatspec:
        front += hat(hatspec[0], hatspec[1], sw, detail, hatspec[2] if len(hatspec) > 2 else None)
        if hatspec[0] == "helmet" and detail:
            front += P("M-37.5 7C-35 28 -22 42 0 45.6C22 42 35 28 37.5 7", "none", "#3b3b3b", 2.4)
    if sp.get("glasses") and detail:
        gy = ey
        front += C(-ex, gy, 12.6, WHITE, op=0.1) + C(ex, gy, 12.6, WHITE, op=0.1)
        front += C(-ex, gy, 12.6, "none", OUT, 2.1) + C(ex, gy, 12.6, "none", OUT, 2.1)
        front += P(f"M{pts(-ex + 12.4, gy - 1.4)}Q{pts(0, gy - 5.6, ex - 12.4, gy - 1.4)}", "none", OUT, 2.1)
        if not scarf:
            front += P(f"M{pts(-ex - 12.4, gy - 2)}L-39 {f(gy - 3.4)}M{pts(ex + 12.4, gy - 2)}L39 {f(gy - 3.4)}", "none", OUT, 2.1)
    return back, drape, front


# ---------------------------------------------------------------- body (origin: neck base; shoulders y=5; hips y=100; ankles y=194; ground y=212)

def hand(x, y, k, skin, sw, detail=1):
    return f'<g transform="translate({f(x)} {f(y - 4)}) scale(1.3) translate({f(-x)} {f(-y)})">' + _hand(x, y, k, skin, sw / 1.3, detail) + "</g>"


def _hand(x, y, k, skin, sw, detail=1):
    t = -k  # thumb points to the body
    s = P(f"M{pts(x + t * 7.5, y - 7)}C{pts(x + t * 14.5, y - 4, x + t * 14.5, y + 5.5, x + t * 8.5, y + 7.5)}Z", skin, OUT, sw)
    d = (f"M{pts(x - 9, y - 12)}C{pts(x - 11.6, y - 2, x - 11, y + 9, x - 5, y + 13.6)}C{pts(x, y + 16.6, x + 7, y + 15, x + 9.6, y + 8)}"
         f"C{pts(x + 11, y + 2, x + 10, y - 6, x + 9, y - 12)}Z")
    s += P(d, skin, OUT, sw)
    if detail:
        s += P(f"M{pts(x - 3.6, y + 6.6)}v6.6M{pts(x + 1.6, y + 7.6)}v6.4", "none", shade(skin, 0.58), sw * 0.62)
    return s


def sleeve(k, kind, col, skin, sw, detail=1, cuff=None):
    """One arm with its hand. k=-1 is the viewer's left. kind: bell | long | short."""
    c = col if k < 0 else shade(col, 0.88)
    if kind == "bell":
        s = hand(k * 60, 111, k, skin if k < 0 else shade(skin, 0.92), sw, detail)
        d = f"M{pts(k * 35, 5)}C{pts(k * 50, 5, k * 60, 13, k * 63, 28)}L{pts(k * 76, 96)}L{pts(k * 45, 103)}L{pts(k * 42, 38)}Z"
        s += P(d, c, OUT, sw)
        if cuff:
            s += P(f"M{pts(k * 74.4, 87)}L{pts(k * 76, 96)}L{pts(k * 45, 103)}L{pts(k * 44.5, 94)}Z", cuff if k < 0 else shade(cuff, 0.88), OUT, sw * 0.8)
        elif detail:
            s += P(f"M{pts(k * 73, 90)}L{pts(k * 47, 96.5)}", "none", line_tone(col, 0.72), 1.6)
        if detail and lum(col) < 0.3:
            s += P(f"M{pts(k * 52, 22)}Q{pts(k * 61, 52, k * 62.5, 84)}", "none", line_tone(col), 1.5)
        return s
    if kind == "long":
        s = hand(k * 57, 110, k, skin if k < 0 else shade(skin, 0.92), sw, detail)
        d = f"M{pts(k * 35, 5)}C{pts(k * 49, 5, k * 58, 13, k * 60, 27)}L{pts(k * 67, 98)}L{pts(k * 47, 102)}L{pts(k * 43, 38)}Z"
        s += P(d, c, OUT, sw)
        if cuff:
            s += P(f"M{pts(k * 66.2, 90)}L{pts(k * 67, 98)}L{pts(k * 47, 102)}L{pts(k * 46.4, 94)}Z", cuff if k < 0 else shade(cuff, 0.88), OUT, sw)
        return s
    # short sleeve: bare forearm
    sk = skin if k < 0 else shade(skin, 0.92)
    s = hand(k * 56.5, 110, k, sk, sw, detail)
    s += P(f"M{pts(k * 61, 44)}L{pts(k * 66, 99)}L{pts(k * 47.5, 102)}L{pts(k * 44.5, 48)}Z", sk, OUT, sw)
    s += P(f"M{pts(k * 35, 5)}C{pts(k * 49, 5, k * 58, 13, k * 60, 27)}L{pts(k * 64.5, 52)}L{pts(k * 44, 56)}L{pts(k * 43, 38)}Z", c, OUT, sw)
    return s


def shoe(k, col, sw, detail=1, sandal=None, y=0.0):
    """Foot pointing slightly outward. sandal=(skin, strap colour) draws a sandal instead of a shoe."""
    d = (f"M{pts(k * 8, 195 + y)}L{pts(k * 38, 195 + y)}C{pts(k * 50, 197 + y, k * 53, 210 + y, k * 44, 211 + y)}"
         f"L{pts(k * 11, 211 + y)}C{pts(k * 6, 211 + y, k * 5.6, 199 + y, k * 8, 195 + y)}Z")
    if sandal:
        skin, strap = sandal
        s = P(d, skin, OUT, sw)
        s += P(f"M{pts(k * 12, 196.5 + y)}L{pts(k * 34, 196.5 + y)}L{pts(k * 40, 205 + y)}L{pts(k * 12, 205 + y)}Z", strap, OUT, sw * 0.8)
        if detail:
            s += P(f"M{pts(k * 43.5, 204 + y)}v5.4M{pts(k * 47, 204.6 + y)}v4.4", "none", shade(skin, 0.6), 1.3)
        return s
    s = P(d, col, OUT, sw)
    if detail:
        s += P(f"M{pts(k * 8.5, 207 + y)}L{pts(k * 48.5, 207 + y)}", "none", tint(col, 0.45), 1.6)
    return s


def body(sp, sw, detail=1):
    """Returns (back, main, collar) in body coordinates."""
    skin = sp["skin"]
    top, tc = sp["top"][0], sp["top"][1]
    tsh = shade(tc, 0.87)
    bottom = sp.get("bottom")
    extras = sp.get("extras", {})
    belly = sp.get("belly", 0)
    back = main = collar = ""
    feet = sp.get("feet", ("shoes", "#3a2a22"))
    sleeves = sp.get("sleeves", "bell" if top == "robe" else "long")

    # things behind the body
    if "box" in extras:  # delivery box carried on the back
        bc = extras["box"]
        back += P("M-58 -30H58V44H-58Z", bc, OUT, sw) + P("M30 -30H58V44H30Z", shade(bc, 0.86)) + P("M-58 -30H58V44H-58Z", "none", OUT, sw)
        back += P("M-58 -12H58", "none", shade(bc, 0.7), 1.8)
    if "pack" in extras:  # schoolbag seen from the front: its sides and top
        pc = extras["pack"]
        back += P("M-47 6C-47 -6 -38 -11 -28 -11H28C38 -11 47 -6 47 6V78H-47Z", pc, OUT, sw) + P("M30 -11C39 -10 47 -6 47 6V78H34Z", shade(pc, 0.84))

    # feet first, then legs or the long garment over them
    for k in (-1, 1):
        if feet[0] == "sandals":
            main += shoe(k, None, sw, detail, sandal=(skin if k < 0 else shade(skin, 0.92), feet[1]))
        else:
            main += shoe(k, feet[1] if k < 0 else shade(feet[1], 0.86), sw, detail)

    b = belly
    if top in ("robe", "dress"):
        hem = sp.get("hem", 52)
        d = (f"M-35 5C-26 0 -15 -3 -12 -3L12 -3C15 -3 26 0 35 5L44 34C{pts(46 + b, 60, 46 + b, 84, 45 + b * 0.6, 104)}"
             f"L{pts(hem, 191)}Q{pts(0, 199, -hem, 191)}L{pts(-45 - b * 0.6, 104)}C{pts(-46 - b, 84, -46 - b, 60, -44, 34)}Z")
        main += P(d, tc)
        main += P(f"M35 5L44 34C{pts(46 + b, 60, 46 + b, 84, 45 + b * 0.6, 104)}L{pts(hem, 191)}Q{pts(hem * 0.62, 195.6, hem * 0.34, 197)}"
                  f"C{pts(hem * 0.5, 140, 30, 60, 26, 14)}Z", tsh)
        if detail:
            main += P(f"M{pts(-hem * 0.86, 176)}Q{pts(0, 185, hem * 0.86, 176)}", "none", line_tone(tc, 0.87), 1.8)
            if lum(tc) < 0.3:
                main += P("M-19 62Q-23 126 -27 172M17 70Q21 128 23 174", "none", line_tone(tc), 1.5)
            if sp.get("trim"):
                main += P("M-3 6V194M3 6V194", "none", sp["trim"], 1.7)
            if sp.get("dots"):
                dc = sp["dots"]
                dd = ""
                for i, (x, y) in enumerate(((-26, 52), (-6, 70), (16, 50), (30, 84), (-30, 96), (-10, 120), (14, 104), (34, 130),
                                             (-34, 146), (-8, 164), (18, 150), (38, 172), (-24, 30), (6, 28))):
                    dd += f"M{pts(x - 2.4, y)}a2.4 2.4 0 1 0 4.8 0a2.4 2.4 0 1 0 -4.8 0"
                main += P(dd, dc)
        main += P(d, "none", OUT, sw)
    else:
        # legs
        if bottom[0] == "trousers":
            bc = bottom[1]
            d = "M-43 96L-41 194L-9 194L-2 128L2 128L9 194L41 194L43 96Z"
            main += P(d, bc) + P("M43 96L41 194L26 194L28 96Z", shade(bc, 0.86)) + P(d, "none", OUT, sw)
            if detail:
                main += P("M0 104V128", "none", shade(bc, 0.72), 1.6)
        elif bottom[0] == "shorts":
            bc = bottom[1]
            for k in (-1, 1):
                main += P(f"M{pts(k * 37, 140)}L{pts(k * 36, 196)}L{pts(k * 12, 196)}L{pts(k * 10, 140)}Z", skin if k < 0 else shade(skin, 0.92), OUT, sw)
                if "socks" in extras:
                    main += P(f"M{pts(k * 36.4, 176)}L{pts(k * 36, 196)}L{pts(k * 12, 196)}L{pts(k * 11.4, 176)}Z", extras["socks"], OUT, sw)
            d = "M-43 96L-45 148L-7 148L-2 122L2 122L7 148L45 148L43 96Z"
            main += P(d, bc) + P("M43 96L45 148L30 148L29 96Z", shade(bc, 0.86)) + P(d, "none", OUT, sw)
        elif bottom[0] == "skirt":
            bc = bottom[1]
            ln = bottom[2] if len(bottom) > 2 else 191
            if ln < 180:
                for k in (-1, 1):
                    main += P(f"M{pts(k * 33, ln - 8)}L{pts(k * 33, 196)}L{pts(k * 12, 196)}L{pts(k * 11, ln - 8)}Z", skin if k < 0 else shade(skin, 0.92), OUT, sw)
                    if "socks" in extras:
                        main += P(f"M{pts(k * 33, 174)}L{pts(k * 33, 196)}L{pts(k * 12, 196)}L{pts(k * 11.6, 174)}Z", extras["socks"], OUT, sw)
            hw = 52 if ln >= 180 else 56
            d = f"M-41 94L{pts(-hw, ln)}Q{pts(0, ln + 8, hw, ln)}L41 94Z"
            main += P(d, bc) + P(f"M41 94L{pts(hw, ln)}Q{pts(hw * 0.64, ln + 4.4, hw * 0.36, ln + 6)}L24 94Z", shade(bc, 0.86)) + P(d, "none", OUT, sw)
            if detail and ln >= 180:
                main += P(f"M-14 110L-18 {f(ln)}M12 110L16 {f(ln + 1)}", "none", shade(bc, 0.8), 1.6)
        # torso
        wy = 104
        d = (f"M-35 5C-26 0 -15 -3 -12 -3L12 -3C15 -3 26 0 35 5L44 34C{pts(46 + b, 58, 46 + b, 82, 43.5 + b * 0.5, wy)}"
             f"L{pts(-43.5 - b * 0.5, wy)}C{pts(-46 - b, 82, -46 - b, 58, -44, 34)}Z")
        main += P(d, tc)
        main += P(f"M35 5L44 34C{pts(46 + b, 58, 46 + b, 82, 43.5 + b * 0.5, wy)}L{pts(27 + b * 0.3, wy)}C{pts(31, 70, 30, 40, 26, 14)}Z", tsh)
        if sp.get("stripes") and detail:
            stc = sp["stripes"]
            dd = d2 = ""
            for y in range(16, 100, 14):
                dd += f"M-43.5 {y}H43.5V{y + 6}H-43.5Z"
                d2 += f"M28 {y}H43.5V{y + 6}H28Z"
            main += P(dd, stc) + P(d2, shade(stc, 0.86))
        main += P(d, "none", OUT, sw)
        if top == "hoodie" and detail:
            main += P("M-22 70H22L26 96H-26Z", tsh, OUT, sw * 0.8)
        if bottom and bottom[0] == "trousers" and "belt" in extras:
            main += P(f"M{pts(-43.5 - b * 0.5, 97)}H{pts(43.5 + b * 0.5)}V105H{pts(-43.5 - b * 0.5)}Z", extras["belt"], OUT, sw * 0.8) + P("M-5 97H5V105H-5Z", "#d9b24a", OUT, sw * 0.7)

    # overlays on the torso
    if "bib" in extras:  # overalls
        oc = extras["bib"]
        main += P("M-24 34H24L27 100H-27Z", oc) + P("M13 34H24L27 100H16Z", shade(oc, 0.86)) + P("M-24 34H24L27 100H-27Z", "none", OUT, sw)
        main += P("M-24 36L-30 3L-21 0L-14 34ZM24 36L30 3L21 0L14 34Z", oc, OUT, sw)
        if detail:
            main += C(-19, 38, 2.6, "#d9b24a", OUT, 1.2) + C(19, 38, 2.6, "#d9b24a", OUT, 1.2) + P("M-11 58H11V76Q0 80 -11 76Z", shade(oc, 0.9), OUT, sw * 0.7)
    if "apron" in extras:  # short apron like the cook's
        ac, st = extras["apron"]
        main += P("M-26 30H26L31 132H-31Z", ac) + P("M14 30H26L31 132H18Z", shade(ac, 0.87))
        main += P("M-30.4 104H30.4V111H-30.4ZM-30.9 117H30.9V124H-30.9Z", st)
        main += P("M-26 30H26L31 132H-31Z", "none", OUT, sw) + P("M-26 32L-17 0M26 32L17 0", "none", OUT, sw * 2.3) + P("M-26 32L-17 0M26 32L17 0", "none", ac, sw * 1.1)
    if "pinafore" in extras:
        pc = extras["pinafore"]
        main += P("M-22 30H22V96H-22Z", pc) + P("M10 30H22V96H10Z", shade(pc, 0.86)) + P("M-22 30H22V96H-22Z", "none", OUT, sw)
        main += P("M-22 32L-28 3L-19 0L-12 32ZM22 32L28 3L19 0L12 32Z", pc, OUT, sw)
        if detail:
            main += C(-17, 36, 2.4, WHITE, OUT, 1.1) + C(17, 36, 2.4, WHITE, OUT, 1.1)
    if "coat" in extras:  # open white coat over the top
        cc = extras["coat"]
        for k in (-1, 1):
            c = cc if k < 0 else shade(cc, 0.9)
            main += P(f"M{pts(k * 35, 5)}L{pts(k * 44, 34)}C{pts(k * 46, 60, k * 46, 100, k * 47, 150)}L{pts(k * 14, 150)}L{pts(k * 10, 40)}L{pts(k * 13, -2)}Z", c, OUT, sw)
            main += P(f"M{pts(k * 13, -2)}L{pts(k * 24, 28)}L{pts(k * 10, 46)}Z", c, OUT, sw * 0.8)
            if detail:
                main += P(f"M{pts(k * 20, 112)}h{pts(k * 20)}v20h{pts(-k * 20)}z", "none", shade(cc, 0.74), 1.5)
    if "vest" in extras:
        vc = extras["vest"]
        for k in (-1, 1):
            c = vc if k < 0 else shade(vc, 0.87)
            main += P(f"M{pts(k * 33, 4)}L{pts(k * 43, 36)}C{pts(k * 45, 60, k * 45, 84, k * 43, 106)}L{pts(k * 3, 106)}L{pts(k * 3, 30)}L{pts(k * 14, -2)}Z", c, OUT, sw)
            if detail:
                main += P(f"M{pts(k * 5, 62)}H{pts(k * 44.4)}V70H{pts(k * 5)}Z", "#f4f1ea", op=0.9)
    if "blazer" in extras:
        zc = extras["blazer"]
        for k in (-1, 1):
            c = zc if k < 0 else shade(zc, 0.87)
            main += P(f"M{pts(k * 35, 5)}L{pts(k * 44, 34)}C{pts(k * 46, 60, k * 46, 84, k * 45, 112)}L{pts(k * 4, 112)}L{pts(k * 8, 56)}L{pts(k * 13, -2)}Z", c, OUT, sw)
            main += P(f"M{pts(k * 13, -2)}L{pts(k * 25, 30)}L{pts(k * 8, 56)}Z", shade(zc, 0.8), OUT, sw * 0.8)
        if detail:
            main += C(0, 78, 2.6, shade(zc, 0.6)) + C(0, 94, 2.6, shade(zc, 0.6))

    # arms and hands
    armcol = extras.get("coat") or extras.get("blazer") or sp.get("sleeve_col") or tc
    for k in (-1, 1):
        main += sleeve(k, sleeves, armcol, skin, sw, detail, cuff=sp.get("cuff"))

    # straps, bags and neck things go over the arms
    if "pack" in extras:
        pc = shade(extras["pack"], 0.9)
        main += P("M-31 2L-21 -1L-24 70L-34 70ZM31 2L21 -1L24 70L34 70Z", pc, OUT, sw)
    if "bag" in extras:  # shoulder bag: strap across the chest and the bag at the hip
        gc = extras["bag"]
        main += P("M27 1L35 5L-37 104L-45 99Z", gc, OUT, sw * 0.8)
        main += P("M-66 98H-28Q-25 98 -25 101V128Q-25 132 -29 132H-65Q-69 132 -69 128V101Q-69 98 -66 98Z", gc, OUT, sw)
        if detail:
            main += P("M-69 108H-25", "none", shade(gc, 0.72), 1.6) + C(-47, 108, 2.6, "#d9b24a", OUT, 1.1)
    if "tote" in extras:  # shopping bag held in the viewer's left hand
        gc, leaf = extras["tote"]
        main += P("M-70 124C-70 110 -50 110 -50 124", "none", OUT, sw * 2) + P("M-70 124C-70 110 -50 110 -50 124", "none", shade(gc, 0.8), sw * 0.9)
        if leaf and detail:
            main += P("M-66 126q-3 -13 5 -15q3 7 0 15zM-58 126q-1 -15 7 -17q4 8 -1 17z", leaf, OUT, sw * 0.7)
        main += P("M-76 124H-44L-47 164H-73Z", gc) + P("M-52 124H-44L-47 164H-54Z", shade(gc, 0.86)) + P("M-76 124H-44L-47 164H-73Z", "none", OUT, sw)
    if "basket" in extras:  # wicker basket with greens, held in the viewer's left hand
        gc, leaf = extras["basket"]
        main += P("M-75 128C-75 104 -45 104 -45 128", "none", OUT, sw * 2.1) + P("M-75 128C-75 104 -45 104 -45 128", "none", shade(gc, 0.82), sw * 0.95)
        if detail:
            main += P("M-72 129q-4 -15 5 -18q4 9 0 18zM-62 129q-1 -18 7 -20q5 10 -1 20zM-53 129q2 -13 8 -13q2 8 -3 13z", leaf, OUT, sw * 0.7)
        bd = "M-82 127H-38L-43 160Q-60 166 -77 160Z"
        main += P(bd, gc) + P("M-47 127H-38L-43 160Q-48 162 -53 163Z", shade(gc, 0.86))
        if detail:
            main += P("M-80.6 137H-39.4M-79 148H-41M-70 127L-67 162M-60 127V164M-50 127L-53 162", "none", shade(gc, 0.74), 1.4)
        main += P(bd, "none", OUT, sw)
    if "purse" in extras:  # handbag held in the viewer's right hand
        gc = extras["purse"]
        main += P("M50 126C50 112 70 112 70 126", "none", OUT, sw * 2) + P("M50 126C50 112 70 112 70 126", "none", shade(gc, 0.8), sw * 0.9)
        main += P("M44 126H76Q79 126 79 129V152Q79 156 75 156H45Q41 156 41 152V129Q41 126 44 126Z", gc, OUT, sw)
        if detail:
            main += P("M41 136H79", "none", shade(gc, 0.72), 1.6) + C(60, 136, 2.6, "#d9b24a", OUT, 1.1)

    # collars (drawn after the neck)
    ck = sp.get("collar", "placket" if top == "robe" else "round")
    if ck == "placket":
        collar += P("M-12 -3Q0 4 12 -3L12 4Q0 10 -12 4Z", tsh, OUT, sw * 0.8) + P("M-6 5H6V34H-6Z", tsh, OUT, sw * 0.8)
        if detail:
            collar += P("M0 6V34", "none", OUT, sw * 0.6)
    elif ck == "round":
        collar += P("M-13 -3.5Q0 9 13 -3.5", "none", OUT, sw * 2.2) + P("M-13 -3.5Q0 9 13 -3.5", "none", shade(tc, 0.78), sw * 0.9)
    elif ck == "shirt":
        cc = sp.get("collar_col", tint(tc, 0.35))
        collar += P("M-13 -4L-1 12L-17 18L-21 2Z", cc, OUT, sw * 0.8) + P("M13 -4L1 12L17 18L21 2Z", shade(cc, 0.9), OUT, sw * 0.8)
        if detail and "tie" not in extras and "noplacket" not in extras:
            collar += P("M0 12V100", "none", shade(tc, 0.74), 1.6) + C(0, 34, 1.9, shade(tc, 0.6)) + C(0, 54, 1.9, shade(tc, 0.6)) + C(0, 74, 1.9, shade(tc, 0.6))
    elif ck == "hood":
        collar += P("M-30 2C-24 -14 24 -14 30 2C22 14 10 18 0 18C-10 18 -22 14 -30 2Z", tsh, OUT, sw)
        collar += P("M-13 -4Q0 10 13 -4", "none", OUT, sw * 0.9)
        if detail:
            collar += P("M-7 15V42M7 15V42", "none", OUT, sw * 1.5) + P("M-7 15V42M7 15V42", "none", "#f4f1ea", sw * 0.6)
    elif ck == "peter":  # rounded white collar on a child's dress
        cc = sp.get("collar_col", "#f4f1ea")
        collar += P("M-13 -4Q-22 6 -14 14Q-4 12 0 4Q4 12 14 14Q22 6 13 -4Q0 6 -13 -4Z", cc, OUT, sw * 0.8)
    if "tie" in extras:
        collar += P("M-4.6 9H4.6L6.4 16L3.4 62L0 68L-3.4 62L-6.4 16Z", extras["tie"], OUT, sw * 0.8)
    if "shawl" in extras:  # scarf over the shoulders with two ends in front
        wc = extras["shawl"]
        collar += P("M-33 3C-22 -9 22 -9 33 3C36 10 34 14 30 16L26 78L12 78L14 20C6 24 -6 24 -14 20L-12 78L-26 78L-30 16C-34 14 -36 10 -33 3Z", wc)
        collar += P("M14 20L26 16L26 78L12 78Z", shade(wc, 0.88))
        collar += P("M-33 3C-22 -9 22 -9 33 3C36 10 34 14 30 16L26 78L12 78L14 20C6 24 -6 24 -14 20L-12 78L-26 78L-30 16C-34 14 -36 10 -33 3Z", "none", OUT, sw)
        if detail:
            collar += P("M-26 70H-12M12 70H26", "none", shade(wc, 0.7), 1.6)
    if "steth" in extras:
        collar += P("M-14 0C-18 30 -6 44 0 44C6 44 18 30 14 0", "none", OUT, sw * 1.6) + P("M-14 0C-18 30 -6 44 0 44C6 44 18 30 14 0", "none", extras["steth"], sw * 0.7)
        collar += P("M0 44V56", "none", OUT, sw * 1.2) + C(0, 60, 5, "#c9d2d6", OUT, sw * 0.8)
    return back, main, collar


def person(sp, sw=SWO, detail=1, look=(0.0, 0.3)):
    """The whole figure in the 170x330 box."""
    bs, hs = sp.get("bs", 1.0), sp.get("hs", 1.0)
    neck_y = GROUND - 212 * bs
    head_cy = neck_y - 47 * hs
    bx = sp.get("bx", 0.88 if bs > 0.7 else 0.96) * bs
    hb, drape, hf = head(sp, sw / hs, detail, look)
    bb, bm, bc = body(sp, sw / bs, detail)
    s = E(CX, GROUND, 52 * bx, 5.5, OUT, op=0.13)
    s += Gt(CX, head_cy, hs, hb) if hb else ""
    s += Gx(CX, neck_y, bx, bs, bb + bm)
    # the neck belongs to the head group but must sit under the collar, so the head group is split around it
    s += Gt(CX, head_cy, hs, P("M-11.5 30L-11.5 54Q0 58.5 11.5 54L11.5 30Z", shade(sp["skin"], 0.86), OUT, sw / hs))
    s += Gx(CX, neck_y, bx, bs, bc)
    if drape:
        s += Gx(CX, head_cy, hs * 0.93, hs, drape)
    s += Gt(CX, head_cy, hs, hf)
    return s


def top_y(sp):
    """Top of the figure (hair or hat) in box coordinates."""
    bs, hs = sp.get("bs", 1.0), sp.get("hs", 1.0)
    return GROUND - 212 * bs - 47 * hs - 57 * hs


def bust_box(sp):
    """A square viewBox around the head, for avatars."""
    bs, hs = sp.get("bs", 1.0), sp.get("hs", 1.0)
    cy = GROUND - 212 * bs - 47 * hs
    half = 58 * hs
    return f"{f(CX - half)} {f(cy - half - 4 * hs)} {f(half * 2)} {f(half * 2)}"


# ---------------------------------------------------------------- the cast

SKIN = {"light": "#e0aa80", "wheat": "#d59a70", "tan": "#c98a62", "brown": "#b9764e", "deep": "#9c5f3e"}
BLACK, DBROWN, GREY, WHITEH = "#2f2019", "#4a2e1f", "#b9b3a8", "#efece6"
ABAYA = "#3b3742"  # soft black, light enough for the outline and folds to show

CAST = [
    # ---- men
    dict(key="geddo", name="جدّو", group="men", age="old", shape="man", skin=SKIN["tan"], bs=0.96, bx=0.9,
         hat=("taqiyah", "#f4f1ea"), hair=("tufts", WHITEH), brow=GREY, facial=("moustache", WHITEH), mouth="smile", nose="big",
         top=("robe", "#6f8fb3"), feet=("sandals", "#6b4a2f")),
    dict(key="hagg", name="الحاج", group="men", age="old", shape="man", skin=SKIN["brown"], bs=0.93, bx=0.9,
         hair=("tufts", WHITEH), brow=GREY, facial=("beard", WHITEH), mouth="grin", mouth_w=0.8, nose="big", glasses=True,
         top=("robe", "#8a6f52"), extras={"shawl": "#efe6d2"}, feet=("sandals", "#4a3626")),
    dict(key="mowazaf", name="الموظف", group="men", age="mid", shape="man", skin=SKIN["wheat"], belly=5, bs=0.96, bx=0.94,
         hair=("receding", BLACK), facial=("moustache", BLACK), mouth="smile", nose="med",
         top=("shirt", "#a9c6e2"), collar="shirt", cuff="#c4d9ee", bottom=("trousers", "#4a4a52"),
         extras={"tie": "#b8321f", "belt": "#3a2a22"}, feet=("shoes", "#3a2a22")),
    dict(key="osta", name="الأسطى", group="men", age="mid", shape="man", skin=SKIN["deep"], belly=2, bs=0.98, bx=0.92,
         hat=("cap", "#c0392b"), hair=("tufts", BLACK), facial=("walrus", BLACK), mouth="open", nose="big",
         top=("tee", "#e4dcc8"), sleeves="short", collar="round", bottom=("trousers", "#3d5f8a"),
         extras={"bib": "#3d5f8a"}, feet=("shoes", "#5a4632")),
    dict(key="taleb", name="الطالب", group="men", age="young", shape="soft", skin=SKIN["wheat"], bs=1.02, bx=0.84,
         hair=("curly", BLACK), mouth="open", nose="med", brow_w=3.6,
         top=("hoodie", "#e07b39"), collar="hood", bottom=("trousers", "#3d4f73"),
         extras={"pack": "#4a4a52"}, feet=("shoes", "#f4f1ea")),
    dict(key="delivery", name="الدليفري", group="men", age="young", shape="man", skin=SKIN["tan"],
         hat=("helmet", "#f0b400", "#2b1a10"), facial=("stubble",), mouth="grin", nose="med", brow_w=3.6,
         top=("shirt", "#8d9299"), collar="round", bottom=("trousers", "#3a3f4a"),
         extras={"vest": "#2e7d5b", "box": "#f0b400"}, feet=("shoes", "#3a2a22")),
    # ---- women
    dict(key="teta", name="تيتة", group="women", age="old", shape="soft", skin=SKIN["wheat"], bs=0.86, bx=0.92, lash=False,
         scarf=("hijab", "#3a3338"), brow=GREY, brow_w=2.8, mouth="smile", nose="med", glasses=True,
         top=("robe", "#6d4a6f"), dots="#efd9a8", collar="round", feet=("shoes", "#3a3338")),
    dict(key="hagga", name="الحاجة", group="women", age="mid", shape="soft", skin=SKIN["tan"], bs=0.9, bx=0.94, lash=True,
         scarf=("khimar", "#f4f1ea"), mouth="grin", mouth_w=0.82, nose="small",
         top=("robe", "#3f6f5a"), collar="round", extras={"purse": "#8a5a2e"}, feet=("shoes", "#3a2a22")),
    dict(key="sitt", name="ست البيت", group="women", age="mid", lines=(), shape="soft", skin=SKIN["light"], bs=0.94, bx=0.9, lash=True, blush=True,
         scarf=("hijab", "#e3b23c"), mouth="lips", nose="small",
         top=("robe", "#8a4f7d"), collar="round", extras={"tote": ("#d9c7a3", "#2e9e5b")}, feet=("shoes", "#3a2a22")),
    dict(key="mowazafa", name="الموظفة", group="women", age="young", shape="soft", skin=SKIN["wheat"], bs=0.96, bx=0.84, lash=True, blush=True,
         scarf=("hijab", "#d98a9a", "#b8566b"), mouth="lips", nose="small",
         top=("shirt", "#f1e9d8"), collar="round", bottom=("skirt", "#7b8794"),
         extras={"blazer": "#3d4f73", "bag": "#8a5a2e"}, feet=("shoes", "#3a2a22")),
    dict(key="taleba", name="الطالبة", group="women", age="young", shape="soft", skin=SKIN["light"], bs=0.97, bx=0.82, lash=True, blush=True,
         hair=("ponytail", DBROWN), fringe="sweep", mouth="open", mouth_w=0.9, nose="small",
         top=("tee", "#f4f1ea"), stripes="#e06b5a", sleeves="short", collar="round", bottom=("trousers", "#5a78a8"),
         extras={"pack": "#2e7d5b"}, feet=("shoes", "#f4f1ea")),
    dict(key="doctora", name="الدكتورة", group="women", age="young", shape="soft", skin=SKIN["brown"], bs=0.98, bx=0.84, lash=True,
         scarf=("hijab", "#a8cbe0", "#6f9fc0"), mouth="grin", mouth_w=0.84, nose="small",
         top=("shirt", "#8f86c9"), collar="round", bottom=("trousers", "#4a5a78"),
         extras={"coat": "#f7f5ef", "steth": "#4a4a52"}, feet=("shoes", "#f4f1ea")),
    # ---- women in black abayas, older and younger
    dict(key="khala", name="الخالة", group="abaya", age="old", shape="soft", skin=SKIN["tan"], bs=0.88, bx=0.96, lash=False,
         scarf=("khimar", "#47434f"), brow=GREY, brow_w=2.8, mouth="smile", nose="med",
         top=("robe", ABAYA), collar="round", extras={"basket": ("#c9a15a", "#2e9e5b")}, feet=("shoes", "#2a262c")),
    dict(key="omm", name="أم العيال", group="abaya", age="mid", shape="soft", skin=SKIN["wheat"], bs=0.93, bx=0.97, lash=True,
         scarf=("hijab", "#2f2c36"), mouth="grin", mouth_w=0.82, nose="small",
         top=("robe", ABAYA), collar="round", extras={"purse": "#7a4a2a"}, feet=("shoes", "#2a262c")),
    dict(key="abla", name="الأبلة", group="abaya", age="young", shape="soft", skin=SKIN["light"], bs=0.97, bx=0.86, lash=True, blush=True,
         scarf=("hijab", "#d9c7a3", "#b9a27c"), glasses=True, mouth="lips", nose="small",
         top=("robe", ABAYA), trim="#d9b24a", cuff="#d9b24a", collar="round", extras={"bag": "#8a5a2e"}, feet=("shoes", "#2a262c")),
    dict(key="anesa", name="الآنسة", group="abaya", age="young", shape="soft", skin=SKIN["brown"], bs=0.95, bx=0.84, lash=True, blush=True,
         scarf=("hijab", "#b9a3d6", "#8f78b8"), mouth="open", mouth_w=0.86, nose="small",
         top=("robe", ABAYA), cuff="#b9a3d6", collar="round", extras={"purse": "#b9a3d6"}, feet=("shoes", "#f4f1ea")),
    # ---- السيدة زينب (evening)
    dict(key="halawany", name="الحلواني", group="men", age="mid", shape="man", skin=SKIN["tan"], belly=6, bs=0.97, bx=0.95,
         hat=("taqiyah", "#f4f1ea"), hair=("tufts", BLACK), facial=("moustache", BLACK), mouth="grin", nose="big",
         top=("tee", "#f4f1ea"), sleeves="short", collar="round", bottom=("trousers", "#5a4632"),
         extras={"bib": "#d98a9a"}, feet=("shoes", "#3a2a22")),
    dict(key="sheikh", name="الشيخ", group="men", age="old", shape="man", skin=SKIN["wheat"], bs=0.95, bx=0.92,
         hat=("taqiyah", "#f4f1ea"), hair=("tufts", WHITEH), brow=GREY, facial=("beard", WHITEH), mouth="smile", nose="big",
         top=("robe", "#f1ece0"), extras={"shawl": "#2e7d5b"}, feet=("sandals", "#6b4a2f")),
    dict(key="fatma", name="فاطمة", group="women", age="mid", shape="soft", skin=SKIN["tan"], bs=0.93, bx=0.92, lash=True, blush=True,
         scarf=("hijab", "#e07b39", "#b85a24"), mouth="grin", mouth_w=0.84, nose="small",
         top=("robe", "#2f7f86"), collar="round", extras={"tote": ("#e8d9b6", "#d6402f")}, feet=("shoes", "#3a2a22")),
    # ---- العتبة (night)
    dict(key="kotobgy", name="بياع الكتب", group="men", age="mid", shape="man", skin=SKIN["light"], belly=3, bs=0.96, bx=0.9,
         hair=("receding", DBROWN), facial=("moustache", DBROWN), glasses=True, mouth="smile", nose="med",
         top=("shirt", "#e9e0c8"), collar="shirt", cuff="#d8cdb0", bottom=("trousers", "#4a4a52"),
         extras={"blazer": "#7a4a2a", "belt": "#3a2a22"}, feet=("shoes", "#3a2a22")),
    dict(key="sawa2", name="السوّاق", group="men", age="young", shape="man", skin=SKIN["brown"], bs=0.99, bx=0.9,
         hat=("cap", "#2f5f9a"), hair=("tufts", BLACK), facial=("stubble",), mouth="open", nose="med", brow_w=3.6,
         top=("tee", "#c9302c"), sleeves="short", collar="round", bottom=("trousers", "#2f3640"), feet=("shoes", "#3a2a22")),
    dict(key="nada", name="ندى", group="women", age="young", shape="soft", skin=SKIN["wheat"], bs=0.96, bx=0.84, lash=True, blush=True,
         scarf=("hijab", "#c9302c", "#962320"), mouth="lips", nose="small",
         top=("shirt", "#f1e9d8"), collar="round", bottom=("trousers", "#3a3f4a"),
         extras={"blazer": "#2b2b33", "bag": "#d9b24a"}, feet=("shoes", "#f4f1ea")),
    # ---- children and the helper
    dict(key="saby", name="الصبي", group="kids", age="young", shape="soft", skin=SKIN["tan"], bs=0.8, hs=0.96,
         hair=("fringe", BLACK), mouth="grin", mouth_w=0.86, nose="kid", brow_w=3.2,
         top=("tee", "#f4f1ea"), sleeves="short", collar="round", bottom=("trousers", "#5a6470"),
         extras={"apron": ("#3a807e", "#dec743")}, feet=("shoes", "#3a2a22")),
    dict(key="telmeez", name="التلميذ", group="kids", age="kid", shape="kid", skin=SKIN["tan"], bs=0.6, hs=0.93, blush=True,
         hair=("fringe", BLACK), mouth="gap", nose="kid",
         top=("shirt", "#a9c6e2"), sleeves="short", collar="shirt", bottom=("shorts", "#34466b"),
         extras={"pack": "#c0392b", "socks": "#f4f1ea", "noplacket": 1}, feet=("shoes", "#3a2a22")),
    dict(key="telmeeza", name="التلميذة", group="kids", age="kid", shape="kid", skin=SKIN["light"], bs=0.6, hs=0.93, blush=True, lash=True,
         hair=("braids", DBROWN), bow="#d6402f", mouth="open", nose="kid",
         top=("shirt", "#f4f1ea"), sleeves="short", collar="shirt", bottom=("skirt", "#34466b", 150),
         extras={"pinafore": "#34466b", "socks": "#f4f1ea", "noplacket": 1}, feet=("shoes", "#3a2a22")),
    dict(key="soghayar", name="الصغيّر", group="kids", age="kid", shape="kid", skin=SKIN["wheat"], bs=0.5, hs=0.88, blush=True,
         hair=("short", DBROWN), mouth="open", mouth_w=0.74, nose="kid",
         top=("tee", "#ffc94a"), stripes="#e07b39", sleeves="short", collar="round", bottom=("shorts", "#5a78a8"),
         feet=("sandals", "#6b4a2f")),
    dict(key="bannouta", name="البنّوتة", group="kids", age="kid", shape="kid", skin=SKIN["brown"], bs=0.5, hs=0.88, blush=True, lash=True,
         hair=("puffs", BLACK), bow="#f0b400", mouth="smile", nose="kid",
         top=("dress", "#d98a9a"), sleeves="short", collar="peter", hem=58, feet=("shoes", "#f4f1ea")),
]
BY_KEY = {c["key"]: c for c in CAST}


if __name__ == "__main__":
    import subprocess
    import sys

    out = sys.argv[1]
    keys = sys.argv[2].split(",") if len(sys.argv) > 2 and sys.argv[2] else [c["key"] for c in CAST]
    scale = float(sys.argv[3]) if len(sys.argv) > 3 else 1.0
    cols = int(sys.argv[4]) if len(sys.argv) > 4 else 6
    rows = (len(keys) + cols - 1) // cols
    W, H = cols * BOX_W, rows * BOX_H
    body_svg = f'<rect width="{W}" height="{H}" fill="#f1dfb6"></rect>'
    for i, k in enumerate(keys):
        body_svg += Gt((i % cols) * BOX_W, (i // cols) * BOX_H, 1, person(BY_KEY[k]))
    doc = f'<svg xmlns="http://www.w3.org/2000/svg" width="{f(W * scale)}" height="{f(H * scale)}" viewBox="0 0 {W} {H}">{body_svg}</svg>'
    with open(out + ".svg", "w", encoding="utf-8") as fh:
        fh.write(doc)
    subprocess.run(["rsvg-convert", out + ".svg", "-o", out + ".png"], check=True)
    print(out + ".png", W * scale, H * scale)
