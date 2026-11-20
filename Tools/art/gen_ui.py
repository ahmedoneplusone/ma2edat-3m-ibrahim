"""The game's UI kit, second version: raised, glossy pieces in the cart's colours, drawn as SVG and rendered with
rsvg (Pango shapes the Arabic). Replaces the flat chips, buttons and panel of gen_text.py with the same file names,
so the game picks them up without code changes; adds the HUD pieces and the order bubble.

Every piece has: a dark outline, a body gradient (light top, deeper bottom), a soft white gloss on the upper half, and
a drop shadow under it. Text is cream with a dark outline and a small shadow, so it reads on any background.
Usage: python3 gen_ui.py <Resources/Art dir>
"""
import os
import subprocess
import sys

ART = sys.argv[1]
K = 4                      # px per design unit, as everywhere else
INK = "#2b1a10"
FONT = "Lalezar"
BODY_FONT = "Baloo Bhaijaan 2"

PALETTE = {   # name: (top, bottom, edge) of a raised button
    "red": ("#e8553b", "#b8321f", "#7d1f12"),
    "green": ("#3fae63", "#1f7a40", "#12512a"),
    "teal": ("#25b3ab", "#0f7f79", "#0a5652"),
    "yellow": ("#ffd866", "#f0ad25", "#a8700e"),
    "cream": ("#fffaf0", "#f1dfba", "#b99a6a"),
    "grey": ("#dcd6cb", "#b5ada0", "#7f776b"),
}

_id = [0]


def uid(p):
    _id[0] += 1
    return f"{p}{_id[0]}"


def grad(top, bottom):
    g = uid("g")
    return g, f'<linearGradient id="{g}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{top}"/><stop offset="1" stop-color="{bottom}"/></linearGradient>'


def render(name, w, h, body, defs="", pad=6):
    path = os.path.join(ART, name + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{int((w + 2 * pad) * K)}" height="{int((h + 2 * pad) * K)}"'
           f' viewBox="{-pad} {-pad} {w + 2 * pad} {h + 2 * pad}"><defs>{defs}</defs>{body}</svg>')
    open("/tmp/ui.svg", "w").write(svg)
    subprocess.run(["rsvg-convert", "/tmp/ui.svg", "-o", path], check=True)


def raised(w, h, r, colour, depth=4.0, outline=2.6):
    """A raised rounded block: edge (depth) below, body with gradient, gloss on top, drop shadow under."""
    top, bottom, edge = PALETTE[colour]
    g, gdef = grad(top, bottom)
    gl, gldef = grad("#ffffff", "#ffffff")
    gloss = uid("gl")
    gloss_def = (f'<linearGradient id="{gloss}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#fff" stop-opacity="0.55"/>'
                 f'<stop offset="1" stop-color="#fff" stop-opacity="0.05"/></linearGradient>')
    body_h = h - depth
    s = f'<rect x="1.5" y="{depth + 2.5}" width="{w - 3}" height="{body_h}" rx="{r}" fill="{INK}" fill-opacity="0.28"/>'     # shadow
    s += f'<rect x="0" y="{depth}" width="{w}" height="{body_h}" rx="{r}" fill="{edge}" stroke="{INK}" stroke-width="{outline}"/>'
    s += f'<rect x="0" y="0" width="{w}" height="{body_h}" rx="{r}" fill="url(#{g})" stroke="{INK}" stroke-width="{outline}"/>'
    inset = outline * 0.9 + 1.2
    s += (f'<rect x="{inset}" y="{inset}" width="{w - 2 * inset}" height="{body_h * 0.46}" rx="{max(1, r - inset)}"'
          f' fill="url(#{gloss})"/>')
    return s, gdef + gloss_def + gldef, body_h


def label(cx, cy, txt, size, fill="#fff6e0", stroke=INK, sw=None, font=FONT):
    sw = sw if sw is not None else size * 0.16
    shadow = (f'<text x="{cx}" y="{cy + size * 0.07}" font-family="{font}" font-size="{size}" text-anchor="middle" direction="rtl"'
              f' fill="{INK}" fill-opacity="0.35" stroke="{INK}" stroke-opacity="0.35" stroke-width="{sw}">{txt}</text>')
    main = (f'<text x="{cx}" y="{cy}" font-family="{font}" font-size="{size}" text-anchor="middle" direction="rtl"'
            f' fill="{fill}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round" paint-order="stroke">{txt}</text>')
    return shadow + main


def button(name, txt, w=150, h=50, colour="red", size=23):
    s, d, bh = raised(w, h, 12, colour)
    s += label(w / 2, bh / 2 + size * 0.36, txt, size)
    render("Text/" + name, w, h, s, d)


def toggle(name, txt, on):
    button(name, txt, 216, 50, "green" if on else "grey", 21)


def main():
    # buttons (same names as before, so the game uses them as they are)
    button("btn_start", "يلّا بينا")
    button("btn_next", "اللي بعده")
    button("btn_retry", "تاني")
    button("btn_map", "الخريطة", colour="teal")
    button("btn_resume", "كمّل")
    button("btn_extra", "دقيقة زيادة", w=176, colour="green")
    button("btn_ok", "تمام")
    button("btn_shop", "السوق", w=112, h=44, colour="teal", size=20)
    toggle("tog_music_on", "الموسيقى شغالة", True)
    toggle("tog_music_off", "الموسيقى مقفولة", False)
    toggle("tog_sound_on", "الأصوات شغالة", True)
    toggle("tog_sound_off", "الأصوات مقفولة", False)
    toggle("tog_vib_on", "الاهتزاز شغال", True)
    toggle("tog_vib_off", "الاهتزاز مقفول", False)

    # the big panel: cream card with a wooden frame and a cart-green header strip
    w, h = 384, 274
    s, d, bh = raised(w, h, 24, "cream", depth=6, outline=3.2)
    # the header: a band of the cart's green across the top, with its own gloss, a gold piping and brass studs
    hb = 50
    g, gd = grad("#2f8a4c", "#1a5c33")
    d += gd
    s += (f'<path d="M1.6 {hb}V24Q1.6 1.6 24 1.6H{w - 24}Q{w - 1.6} 1.6 {w - 1.6} 24V{hb}Z" fill="url(#{g})"/>'
          f'<path d="M8 {hb * 0.45}Q8 8 26 8H{w - 26}Q{w - 8} 8 {w - 8} {hb * 0.45}" fill="none" stroke="#ffffff" stroke-opacity="0.22" stroke-width="5" stroke-linecap="round"/>'
          f'<rect x="1.6" y="{hb}" width="{w - 3.2}" height="3.2" fill="#f0ad25" stroke="{INK}" stroke-width="1.6"/>')
    for x in (16, w - 16):
        s += (f'<circle cx="{x}" cy="{hb / 2 + 2}" r="5" fill="#f0ad25" stroke="{INK}" stroke-width="1.6"/>'
              f'<circle cx="{x - 1.4}" cy="{hb / 2 + 0.6}" r="1.6" fill="#fff" fill-opacity="0.8"/>')
    s += f'<rect x="1.6" y="1.6" width="{w - 3.2}" height="{bh - 3.2}" rx="23" fill="none" stroke="{INK}" stroke-width="3.2"/>'
    s += f'<rect x="12" y="{hb + 12}" width="{w - 24}" height="{bh - hb - 22}" rx="14" fill="none" stroke="#e0a520" stroke-width="2" stroke-dasharray="1 5" stroke-linecap="round"/>'
    render("Text/panel", w, h, s, d, pad=8)

    # HUD pills: a cream pill with an inset well for numbers
    for name, pw in (("chip", 120), ("chip_wide", 172)):
        s, d, bh = raised(pw, 34, 17, "cream", depth=3, outline=2.4)
        s += f'<rect x="7" y="6" width="{pw - 44}" height="{bh - 12}" rx="{(bh - 12) / 2}" fill="#3b2414" fill-opacity="0.08"/>'
        render("Text/" + name, pw, 34, s, d)
    s, d, bh = raised(46, 46, 23, "cream", depth=3.5)
    render("Text/round_btn", 46, 46, s, d)

    # level button tiles for the map
    for name, colour in (("lvl_open", "cream"), ("lvl_next", "yellow"), ("lvl_locked", "grey")):
        s, d, bh = raised(56, 58, 14, colour, depth=5)
        if name == "lvl_locked":
            c = 28
            s += (f'<rect x="{c - 9}" y="24" width="18" height="15" rx="3" fill="#7f776b" stroke="{INK}" stroke-width="1.6"/>'
                  f'<path d="M{c - 6} 24v-5a6 6 0 0 1 12 0v5" fill="none" stroke="{INK}" stroke-width="2.6"/>'
                  f'<path d="M{c - 6} 24v-5a6 6 0 0 1 12 0v5" fill="none" stroke="#7f776b" stroke-width="1.2"/>')
        render("Text/" + name, 56, 58, s, d)

    # market card and price buttons
    s, d, bh = raised(180, 136, 16, "cream", depth=5, outline=2.6)
    render("Text/card", 180, 136, s, d)
    for name, colour in (("price_btn", "green"), ("price_btn_off", "grey")):
        s, d, bh = raised(88, 32, 15, colour, depth=3.5, outline=2.2)
        render("Text/" + name, 88, 32, s, d)

    # titles with outline and shadow
    for name, txt, size, fill in (("title_win", "تسلم إيدك يا معلّم", 38, "#ffd866"), ("title_lose", "الوقت خلص", 40, "#ffb199"),
                                  ("title_pause", "استراحة", 40, "#fff6e0"), ("title_settings", "الإعدادات", 38, "#fff6e0"),
                                  ("title_shop", "السوق", 42, "#ffd866"), ("level_word", "المرحلة", 30, "#fff6e0"),
                                  ("map_note", "حي الحسين", 30, "#ffd866")):
        tw = size * len(txt) * 0.55 + 20
        th = size * 1.5
        render("Text/" + name, tw, th, label(tw / 2, th * 0.7, txt, size, fill, sw=size * 0.14), pad=4)

    # the order bubble: a tall speech bubble whose tail points right, to the customer
    # one bubble per number of items still wanted (1, 2, 3); the tail stays at the bottom, the top comes down
    for n, name in ((3, "bubble"), (2, "bubble_2"), (1, "bubble_1")):
        w, h = 84, 176 - (3 - n) * 46
        b = h - 14
        g, gd = grad("#ffffff", "#f3ead8")
        bubble = (f'M14 2H70Q82 2 82 14V{b - 12}Q82 {b} 70 {b}H64L74 {h - 1}L50 {b}H14Q2 {b} 2 {b - 12}V14Q2 2 14 2Z')
        s = f'<path d="{bubble}" transform="translate(1.5 3)" fill="{INK}" fill-opacity="0.25"/>'
        s += f'<path d="{bubble}" fill="url(#{g})" stroke="{INK}" stroke-width="2.6" stroke-linejoin="round"/>'
        s += f'<path d="M8 10Q8 6 14 6H68" fill="none" stroke="#fff" stroke-width="2.4" stroke-linecap="round" stroke-opacity="0.9"/>'
        render("UI/" + name, w, h, s, gd, pad=4)

    # the HUD's progress track and fill (stretched in x by the game), and a clock face
    s, d, bh = raised(140, 18, 9, "cream", depth=2.5, outline=2.2)
    s += f'<rect x="4" y="4" width="132" height="{bh - 8}" rx="{(bh - 8) / 2}" fill="#3b2414" fill-opacity="0.18"/>'
    render("UI/bar_track", 140, 18, s, d, pad=4)
    g, gd = grad("#7fdc6a", "#2e9e5b")
    s = (f'<rect x="0" y="0" width="100" height="10" rx="5" fill="url(#{g})"/>'
         f'<rect x="3" y="1.6" width="94" height="3" rx="1.5" fill="#fff" fill-opacity="0.45"/>')
    render("UI/bar_fill", 100, 10, s, gd, pad=0)


if __name__ == "__main__":
    main()
