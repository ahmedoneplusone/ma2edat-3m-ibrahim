"""Looks: cart decorations and the market's «الشكل» tab (titles, state buttons, tabs).
Usage: python3 gen_looks.py <Resources/Art dir>"""
import math, sys
art = sys.argv[1]
sys.argv[:] = [sys.argv[0], art]
import gen_ui as u
import gen_text as T
T.OUT = art
INK = u.INK
R = u.render

def lantern():
    """A Ramadan fanoos: brass frame, red/green/yellow glass, a warm glow, hanging from a short chain."""
    g, gd = u.grad("#ffe08a", "#c58a1c")
    glow = '<radialGradient id="lg" cx="0.5" cy="0.55" r="0.5"><stop offset="0" stop-color="#fff2b0" stop-opacity="0.85"/><stop offset="1" stop-color="#ffd166" stop-opacity="0"/></radialGradient>'
    s = '<ellipse cx="22" cy="58" rx="24" ry="24" fill="url(#lg)"/>'
    s += f'<path d="M22 0V16" stroke="{INK}" stroke-width="1.6"/>'
    s += f'<circle cx="22" cy="17" r="3" fill="none" stroke="url(#{g})" stroke-width="2.2"/>'
    s += f'<path d="M14 26L22 19L30 26Z" fill="url(#{g})" stroke="{INK}" stroke-width="1.6" stroke-linejoin="round"/>'
    s += f'<rect x="11" y="26" width="22" height="4" rx="1.5" fill="url(#{g})" stroke="{INK}" stroke-width="1.4"/>'
    # body: three glass panes, widest in the middle
    body = "M12 30L32 30L36 50L32 70L12 70L8 50Z"
    s += f'<path d="{body}" fill="#f6d36a" stroke="{INK}" stroke-width="2" stroke-linejoin="round"/>'
    s += '<path d="M12.5 31L19 31L18 69L12.5 69L9 50Z" fill="#e2463a" opacity="0.85"/>'
    s += '<path d="M25 31L31.5 31L35 50L31.5 69L26 69Z" fill="#2f9e5b" opacity="0.85"/>'
    s += '<path d="M19 31H25L26 69H18Z" fill="#ffe9a0"/>'
    s += f'<path d="M19 30L18 70M25 30L26 70M8 50H36" stroke="{INK}" stroke-width="1.3"/>'
    s += '<ellipse cx="22" cy="46" rx="3" ry="5" fill="#fffbe6"/>'
    s += f'<rect x="10" y="70" width="24" height="4" rx="1.5" fill="url(#{g})" stroke="{INK}" stroke-width="1.4"/>'
    s += f'<path d="M14 74L22 82L30 74Z" fill="url(#{g})" stroke="{INK}" stroke-width="1.6" stroke-linejoin="round"/>'
    s += f'<circle cx="22" cy="84" r="2" fill="#e2463a" stroke="{INK}" stroke-width="1"/>'
    R("Looks/deco_lantern", 44, 88, s, gd + glow, pad=6)

def lights(W=844, swags=8, name="Looks/deco_lights"):
    """Ramadan string lights in swags along the canopy edge: bulbs alternating colours, with soft glows."""
    H = 30
    cols = ["#ffd166", "#e2463a", "#3fb26b", "#4aa3df", "#f08fb4"]
    s = ""
    pts = []
    for k in range(swags):
        x0, x1 = k * W / swags, (k + 1) * W / swags
        s += f'<path d="M{x0:.1f} 2Q{(x0 + x1) / 2:.1f} 30 {x1:.1f} 2" fill="none" stroke="{INK}" stroke-width="1.4"/>'
        for j in range(1, 6):
            t = j / 6
            x = (1 - t) ** 2 * x0 + 2 * (1 - t) * t * (x0 + x1) / 2 + t * t * x1
            y = (1 - t) ** 2 * 2 + 2 * (1 - t) * t * 30 + t * t * 2
            pts.append((x, y))
    glow = "".join(f'<radialGradient id="b{i}" cx="0.5" cy="0.5" r="0.5"><stop offset="0" stop-color="{c}" stop-opacity="0.7"/><stop offset="1" stop-color="{c}" stop-opacity="0"/></radialGradient>' for i, c in enumerate(cols))
    for i, (x, y) in enumerate(pts):
        c = i % len(cols)
        s += f'<circle cx="{x:.1f}" cy="{y + 4:.1f}" r="7" fill="url(#b{c})"/>'
        s += f'<rect x="{x - 1.6:.1f}" y="{y - 1:.1f}" width="3.2" height="2.6" fill="#5d564d"/>'
        s += f'<ellipse cx="{x:.1f}" cy="{y + 4:.1f}" rx="2.8" ry="3.6" fill="{cols[c]}" stroke="{INK}" stroke-width="0.9"/>'
        s += f'<ellipse cx="{x - 0.8:.1f}" cy="{y + 2.8:.1f}" rx="0.9" ry="1.3" fill="#fff" fill-opacity="0.8"/>'
    R(name, W, H, s, glow, pad=4)

def flowers(W=844, swags=6, name="Looks/deco_flowers"):
    """A jasmine (فل) garland in swags along the rail, with a few red roses."""
    H = 22
    s = ""
    for k in range(swags):
        x0, x1 = k * W / swags, (k + 1) * W / swags
        s += f'<path d="M{x0:.1f} 3Q{(x0 + x1) / 2:.1f} 22 {x1:.1f} 3" fill="none" stroke="#3f7a2a" stroke-width="2"/>'
        for j in range(1, 14):
            t = j / 14
            x = (1 - t) ** 2 * x0 + 2 * (1 - t) * t * (x0 + x1) / 2 + t * t * x1
            y = (1 - t) ** 2 * 3 + 2 * (1 - t) * t * 22 + t * t * 3
            if j == 7:
                s += f'<circle cx="{x:.1f}" cy="{y:.1f}" r="4.2" fill="#d6332a" stroke="{INK}" stroke-width="1"/>'
                s += f'<path d="M{x - 2:.1f} {y:.1f}q2 -2.5 4 0" fill="none" stroke="#8e1d16" stroke-width="1"/>'
            else:
                for a in range(5):
                    ang = a * 72 + j * 20
                    px, py = x + 2.1 * math.cos(math.radians(ang)), y + 2.1 * math.sin(math.radians(ang))
                    s += f'<circle cx="{px:.1f}" cy="{py:.1f}" r="1.5" fill="#fffdf3" stroke="#b9b29a" stroke-width="0.4"/>'
                s += f'<circle cx="{x:.1f}" cy="{y:.1f}" r="0.9" fill="#f2cf5b"/>'
    R(name, W, H, s, pad=4)

def flag():
    """A small Egyptian flag on a stick."""
    s = f'<path d="M3 0V60" stroke="{INK}" stroke-width="4" stroke-linecap="round"/><path d="M3 0V60" stroke="#8a5a2b" stroke-width="2" stroke-linecap="round"/>'
    s += f'<circle cx="3" cy="0" r="2.6" fill="#f0ad25" stroke="{INK}" stroke-width="1"/>'
    wave = lambda y: f"M4 {y}Q14 {y - 3} 24 {y}T44 {y}"
    s += f'<path d="M4 3Q14 0 24 3T44 3V13Q34 10 24 13T4 13Z" fill="#ce1126"/>'
    s += f'<path d="M4 13Q14 10 24 13T44 13V23Q34 20 24 23T4 23Z" fill="#ffffff"/>'
    s += f'<path d="M4 23Q14 20 24 23T44 23V33Q34 30 24 33T4 33Z" fill="#1a1a1a"/>'
    s += f'<path d="M20 14.5h7l-1 5h-5z" fill="#c09300"/>'
    s += f'<path d="M4 3Q14 0 24 3T44 3V33Q34 30 24 33T4 33Z" fill="none" stroke="{INK}" stroke-width="1.6"/>'
    R("Looks/deco_flag", 46, 60, s, pad=4)

lantern(); lights(); flowers(); flag()
# market previews: one or two swags, big enough to see
lights(110, 1, "Looks/icon_lights"); flowers(140, 1, "Looks/icon_flowers")

# market tabs and look states
for name, txt, col in (("tab_upgrades_on", "الترقيات", "yellow"), ("tab_upgrades_off", "الترقيات", "cream"),
                       ("tab_looks_on", "الشكل", "yellow"), ("tab_looks_off", "الشكل", "cream")):
    s, d, bh = u.raised(130, 44, 14, col, depth=4)
    fill = "#fff6e0" if col == "yellow" else "#7a5a3a"
    s += u.label(65, bh / 2 + 8, txt, 23, fill=fill, sw=3.2 if col == "yellow" else 0.01)
    R("Text/" + name, 130, 44, s, d)
for name, txt, col in (("btn_wear", "البسه", "green"), ("btn_put", "ركّبه", "green"), ("btn_remove", "شيله", "grey")):
    s, d, bh = u.raised(88, 32, 15, col, depth=3.5, outline=2.2)
    s += u.label(44, bh / 2 + 7.5, txt, 19)
    R("Text/" + name, 88, 32, s, d)
T.save("look_wearing", T.text_img("لابسه", T.BODY, 14, (0x2E, 0x9E, 0x5B, 255)))
T.save("look_on_label", T.text_img("اللبس", T.BODY, 16, T.INK))
T.save("look_deco_label", T.text_img("زينة العربية", T.BODY, 16, T.INK))
NAMES = {"orig": "الأصلي", "red": "المريلة الحمرا", "navy": "المريلة الكحلي", "green": "الطقم الأخضر", "eid": "طقم العيد",
         "lantern": "فانوس", "lights": "زينة رمضان", "flowers": "عقد فل", "flag": "علم مصر"}
for k, v in NAMES.items():
    T.save("look_" + k, T.text_img(v, T.DISPLAY, 15, (0xB8, 0x32, 0x1F, 255)))
print("looks written")

# settings: a small link to the privacy policy page
s, d, bh = u.raised(150, 28, 13, "cream", depth=3, outline=2)
s += u.label(75, bh / 2 + 6.5, "سياسة الخصوصية", 16, fill="#1f6b3a", sw=0.01)
R("Text/btn_privacy", 150, 28, s, d)
