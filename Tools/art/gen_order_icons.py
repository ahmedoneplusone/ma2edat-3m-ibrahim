"""Order icons: what a customer asks for, drawn big and bold on a tinted card.

The old order papers showed the food on its steel plate, shrunk to about 28 design units. Every plate then looked
like the same grey oval and the player had to guess. These drop the plate, blow the food up to fill the card, and
give each dish its own background tint, so one glance is enough.

One file per orderable thing: Food/order_<name>.png, drawn in a 72x56 card.
Usage: python3 gen_order_icons.py <Resources/Art dir>
"""
import os
import subprocess
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
ART = sys.argv[1]
import gen_wide as k  # noqa: E402  (kitchen2_block's drawings, with the shared palette)

K = 4                       # px per design unit, as everywhere else
INK = k.INK
W, H = 72, 56

# each dish family gets its own card colour, so the shape is not the only thing telling them apart
TINT = {
    "foul": ("#f6e3c0", "#e4c995"),
    "taameya": ("#e4efcd", "#cbdfa8"),
    "eggs": ("#e7eef6", "#c9dbea"),
    "eggplant": ("#e8ddf2", "#d2c1e6"),
    "pickle": ("#fadeea", "#f3c2d9"),
    "salad": ("#dcefdc", "#bedfc0"),
    "tea": ("#f7e7cf", "#e9cfa4"),
    "cheese": ("#e9f1f6", "#cfe0ea"),
    "bread": ("#fbf0d8", "#f0ddb0"),
    "sandwich": ("#fdf6e6", "#f2e4c6"),
}


def card(tint):
    """The rounded card every order icon sits on: soft tint, thick ink edge, a gloss along the top."""
    top, bottom = TINT[tint]
    s = (f'<defs><linearGradient id="cg" x1="0" y1="0" x2="0" y2="1">'
         f'<stop offset="0" stop-color="{top}"/><stop offset="1" stop-color="{bottom}"/></linearGradient></defs>')
    s += f'<rect x="1.5" y="3" width="{W - 3}" height="{H - 3}" rx="13" fill="{INK}" fill-opacity="0.2"/>'
    s += f'<rect x="1.5" y="1.5" width="{W - 3}" height="{H - 3}" rx="13" fill="url(#cg)" stroke="{INK}" stroke-width="2.6"/>'
    s += f'<path d="M7 12Q7 6 14 6H{W - 14}" fill="none" stroke="#fff" stroke-width="2.6" stroke-linecap="round" stroke-opacity="0.75"/>'
    return s


def food(kind, n=1, top=None, scale=1.62, dy=0.0):
    """The food of kitchen2_block's plate, without the plate, blown up to fill the card."""
    body = k.plate_food(kind, n, top)
    cx, cy = 32.0, 27.5                       # the middle of what plate_food draws
    tx = W / 2 - cx * scale
    ty = H / 2 + dy - cy * scale
    return f'<g transform="translate({tx:.2f} {ty:.2f}) scale({scale})">{body}</g>'


def render(name, body, pad=5):
    path = os.path.join(ART, name + ".png")
    os.makedirs(os.path.dirname(path), exist_ok=True)
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{int((W + 2 * pad) * K)}" height="{int((H + 2 * pad) * K)}"'
           f' viewBox="{-pad} {-pad} {W + 2 * pad} {H + 2 * pad}" font-family="Baloo Bhaijaan 2">{body}</svg>')
    open("/tmp/order.svg", "w", encoding="utf-8").write(svg)
    subprocess.run(["rsvg-convert", "/tmp/order.svg", "-o", path], check=True)


def tea_glass():
    """كوباية شاي: the small Egyptian glass, deep amber tea, a saucer and a spoon. Drawn in the card's own 72x56."""
    s = ""
    for x in (28, 38, 48):                                        # steam
        s += k.P(f"M{x} 14q3.5-5 7-1", "none", "#b9a894", 2.2, op=.7)
    s += k.E(36, 50, 20, 3.6, INK, op=.18)                        # shadow
    s += k.P("M50 26L57 44", "none", "#cfd6da", 3.4) + k.E(57.4, 45, 2.8, 1.9, "#cfd6da", INK, 1.6)   # spoon
    glass = "M23 22H49L45.6 46Q36 49.6 26.4 46Z"
    s += k.P(glass, "#f6f1e6", INK, 2.6)
    s += k.P("M25.6 27.4H46.4L43.6 44.4Q36 47.2 28.4 44.4Z", "#9a4714")   # the tea
    s += k.P("M26.2 31H45.8", "none", "#bd6827", 1.6, op=.85)
    s += k.P("M28.4 25.6q7.6-2.2 15.2 0", "none", "#e0a85e", 2, op=.75)
    s += k.P("M29.4 30q-1 8 1.4 13.6", "none", "#ffffff", 2.4, op=.4)
    s += k.P("M23 22H49", "none", INK, 2.6)
    s += k.E(36, 50.4, 15.6, 3.4, "#e8e0cf", INK, 2.2)            # saucer
    return s


def cheese_plate():
    """طبق جبنة بالطماطم: white cubes, tomato wedges, a drizzle of oil."""
    s = ""
    for cx, cy in ((22, 30), (33, 25.6), (31, 35), (43, 31)):
        s += k.R(cx - 6, cy - 5.4, 12, 10.8, "#fdfaf0", INK, 2, rx=2)
        s += k.P(f"M{cx - 4} {cy - 2.6}h8", "none", "#e6dcc4", 1.4)
    for cx, cy, rot in ((46, 22, 18), (19.5, 21.4, -14), (46.5, 40, -8)):
        s += (f'<g transform="rotate({rot} {cx} {cy})">' + k.P(f"M{cx - 7} {cy + 3.4}a7.6 7.6 0 0 1 14 0z", "#d6402f", INK, 1.8)
              + k.P(f"M{cx - 4} {cy + 2.6}a4.4 4.4 0 0 1 8 0z", "#f2705c") + "</g>")
    s += k.P("M18 37q10 4 22 1", "none", "#7da53f", 2.2, op=.85)
    return s


def whole_loaf():
    """رغيف عيش بلدي: the puffed round loaf, seen from above."""
    s = k.E(32, 38, 22, 3.6, INK, op=.16)
    s += k.E(32, 28, 23, 15.4, "#d9a254", INK, 2.8)
    s += k.P("M11 30.6A23 15.4 0 0 0 53 30.6A23 13 0 0 1 11 30.6Z", "#b57f33")
    s += k.E(32, 26.4, 18, 11, "#e8bd77")
    for cx, cy, r in ((24, 24, 1.5), (38, 23.4, 1.3), (32, 29.6, 1.4), (29, 21.4, 1.1), (42, 28, 1.2), (20.6, 29, 1.1)):
        s += k.C(cx, cy, r, "#a9742c", op=.5)
    s += k.P("M17 22.6q7-5 16-5", "none", "#fbe3b4", 2.4, op=.8)
    return s


def main():
    made = []

    def put(name, tint, body):
        render("Food/order_" + name, card(tint) + body)
        made.append(name)

    for nm, top in (("foul", None), ("foul_tahini", "tahini"), ("foul_shatta", "shatta"), ("foul_zeit", "zeit")):
        put(nm, "foul", food("foul", 1, top, 1.46, dy=-1))
    put("taameya", "taameya", food("taameya", 1, None, 1.5))
    for n in range(1, 5):
        put(f"eggs_{n}", "eggs", food("eggs", n, None, (1.5, 1.45, 1.3, 1.12)[n - 1], dy=(5, 5, 4, 4)[n - 1]))
    put("eggplant", "eggplant", food("eggplant", 1, None, 1.5))
    put("pickle", "pickle", food("pickle", 1, None, 1.5))
    put("salad", "salad", food("salad", 1, None, 1.5))
    put("tea", "tea", tea_glass())
    put("cheese", "cheese", f'<g transform="translate({W / 2 - 33 * 1.22:.2f} {H / 2 - 29 * 1.22:.2f}) scale(1.22)">{cheese_plate()}</g>')
    put("bread", "bread", f'<g transform="translate({W / 2 - 32 * 1.3:.2f} {H / 2 - 28 * 1.3:.2f}) scale(1.3)">{whole_loaf()}</g>')
    # the sandwiches: the half loaf with every set of fillings, drawn big on its own card
    for mask in range(16):
        fill = tuple(nm for i, nm in enumerate(k.FILLINGS) if mask >> i & 1)
        name = "half_" + ("_".join(fill) if fill else "plain")
        art = k.half_loaf(fill, sw=2.2)
        put(name, "sandwich", f'<g transform="translate({W / 2 - 32 * 1.08:.2f} {H / 2 - 24 * 1.08:.2f}) scale(1.08)">{art}</g>')
    print("order icons:", len(made))


main()
