"""Combo popups for back-to-back serves: a sunburst badge with an outlined Lalezar word.
Text/combo_2..combo_5. Usage: python3 gen_combo.py <Resources/Art dir>"""
import math, sys
sys.argv = [sys.argv[0], sys.argv[1]]
import gen_ui as u

WORDS = {2: ("حلو!", "#fff6e0", "#e8553b", "#b8321f"),
         3: ("تحفة!", "#fff6e0", "#3fae63", "#1f7a40"),
         4: ("يا معلّم!", "#2b1a10", "#ffd866", "#f0ad25"),
         5: ("ملك الفول!", "#ffd866", "#7b3fb8", "#4f2287")}

for n, (txt, fill, top, bottom) in WORDS.items():
    size = 30 + (n - 2) * 3
    tw = size * len(txt) * 0.5 + 40
    th = size * 1.9
    cx, cy = tw / 2, th / 2
    rx, ry = tw / 2 - 2, th / 2 - 2
    pts = []
    spikes = 14
    for i in range(spikes * 2):
        a = math.pi * i / spikes
        k = 1.0 if i % 2 == 0 else 0.8
        pts.append(f"{cx + rx * k * math.cos(a):.1f},{cy + ry * k * math.sin(a):.1f}")
    g, gd = u.grad(top, bottom)
    s = f'<polygon points="{" ".join(pts)}" transform="translate(2 3)" fill="{u.INK}" fill-opacity="0.3"/>'
    s += f'<polygon points="{" ".join(pts)}" fill="url(#{g})" stroke="{u.INK}" stroke-width="2.6" stroke-linejoin="round"/>'
    s += f'<ellipse cx="{cx}" cy="{cy - ry * 0.35}" rx="{rx * 0.62}" ry="{ry * 0.28}" fill="#fff" fill-opacity="0.25"/>'
    s += u.label(cx, cy + size * 0.36, txt, size, fill, sw=size * 0.15 if fill != u.INK else 0.01)
    u.render(f"Text/combo_{n}", tw, th, s, gd, pad=4)
