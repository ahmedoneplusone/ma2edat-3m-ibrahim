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
