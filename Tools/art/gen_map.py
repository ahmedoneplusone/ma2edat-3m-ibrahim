"""Map and market screen art: the street floor under the cart, and the wooden menu board that holds the level tiles.

- Backgrounds/map_ground.png  design 844 x 176 (sits under play_wall, y 214-390): a stone curb, then old Cairo
  cobbles in perspective (small and pale at the back, bigger and warmer at the front), worn tracks, a drain grate,
  a soft shadow under the cart, and a darker vignette at the bottom so buttons read on it.
- UI/level_board.png         design 372 x 316: a café menu board in walnut with brass studs and a cart-green felt
  inside, an inset bevel so the tiles look set into it.
- UI/shop_floor.png is not needed: the market reuses map_ground.

Usage: python3 gen_map.py <Resources/Art dir>
"""
import os
import random
import subprocess
import sys

ART = sys.argv[1]
K = 4
INK = "#2b1a10"
LINE = "#6b4a32"
rng = random.Random(7)


def render(name, w, h, body, defs="", pad=0):
    path = os.path.join(ART, name + ".png")
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{int((w + 2 * pad) * K)}" height="{int((h + 2 * pad) * K)}"'
           f' viewBox="{-pad} {-pad} {w + 2 * pad} {h + 2 * pad}"><defs>{defs}</defs>{body}</svg>')
    open("/tmp/map.svg", "w").write(svg)
    subprocess.run(["rsvg-convert", "/tmp/map.svg", "-o", path], check=True)


def ground():
    W, H = 844, 176
    defs = """
<linearGradient id="road" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#9f8566"/><stop offset="1" stop-color="#806449"/>
</linearGradient>
<linearGradient id="curb" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#e3d3b8"/><stop offset="1" stop-color="#c4ad8c"/>
</linearGradient>
<linearGradient id="vig" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#3a2414" stop-opacity="0"/><stop offset="0.6" stop-color="#3a2414" stop-opacity="0.05"/>
  <stop offset="1" stop-color="#3a2414" stop-opacity="0.32"/>
</linearGradient>
<radialGradient id="shadow" cx="0.5" cy="0.5" r="0.5">
  <stop offset="0" stop-color="#2b1a10" stop-opacity="0.6"/><stop offset="1" stop-color="#2b1a10" stop-opacity="0"/>
</radialGradient>
<linearGradient id="topshade" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#2b1a10" stop-opacity="0.28"/><stop offset="1" stop-color="#2b1a10" stop-opacity="0"/>
</linearGradient>
"""
    s = f'<rect x="0" y="0" width="{W}" height="{H}" fill="url(#road)"/>'
    # cobbles: small rounded setts, rows growing slowly toward the viewer; each stone is an irregular rounded
    # quad (jittered corners), a lit top-left and a darker lower lip, set in sandy mortar
    y = 1.0
    row = 0
    stones = ["#cdb795", "#c6ad8a", "#bfa580", "#d2bd9c", "#c3a984", "#b89d7a", "#d6c3a3"]
    while y < H:
        rh = 3.6 + row * 0.75
        x = -rng.uniform(0, rh * 1.5)
        while x < W:
            w = rh * rng.uniform(1.0, 1.9)
            g = 0.55 + row * 0.03                     # mortar gap
            j = rh * 0.16
            x0, x1 = x + g, x + w - g
            y0, y1 = y + g, y + rh - g
            p = [(x0 + rng.uniform(0, j), y0 + rng.uniform(0, j)), (x1 - rng.uniform(0, j), y0 + rng.uniform(0, j)),
                 (x1 - rng.uniform(0, j), y1 - rng.uniform(0, j)), (x0 + rng.uniform(0, j), y1 - rng.uniform(0, j))]
            r = min(rh, w) * 0.42
            # rounded quad via quadratic corners
            def mid(a, b, t): return (a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t)
            d = ""
            for i in range(4):
                a_, b_, c_ = p[i - 1], p[i], p[(i + 1) % 4]
                la = ((b_[0] - a_[0]) ** 2 + (b_[1] - a_[1]) ** 2) ** 0.5
                lc = ((c_[0] - b_[0]) ** 2 + (c_[1] - b_[1]) ** 2) ** 0.5
                s0 = mid(b_, a_, min(0.5, r / max(la, 0.01)))
                s1 = mid(b_, c_, min(0.5, r / max(lc, 0.01)))
                d += ("M" if i == 0 else "L") + f"{s0[0]:.2f} {s0[1]:.2f}Q{b_[0]:.2f} {b_[1]:.2f} {s1[0]:.2f} {s1[1]:.2f}"
            d += "Z"
            c = rng.choice(stones)
            s += f'<path d="{d}" fill="{c}" stroke="{LINE}" stroke-opacity="0.28" stroke-width="{0.45 + row * 0.03:.2f}"/>'
            s += (f'<path d="{d}" fill="#5a3d26" fill-opacity="0.16" transform="translate(0 {rh * 0.22:.2f})"'
                  f' clip-path="none"/>') if False else ""
            s += (f'<ellipse cx="{x0 + (x1 - x0) * 0.42:.2f}" cy="{y0 + (y1 - y0) * 0.32:.2f}" rx="{(x1 - x0) * 0.3:.2f}"'
                  f' ry="{(y1 - y0) * 0.16:.2f}" fill="#fff6e2" fill-opacity="0.28"/>')
            s += (f'<path d="M{p[3][0] + r * 0.6:.2f} {p[3][1] - 0.3:.2f}L{p[2][0] - r * 0.6:.2f} {p[2][1] - 0.3:.2f}"'
                  f' stroke="#5a3d26" stroke-opacity="0.25" stroke-width="{rh * 0.12:.2f}" stroke-linecap="round"/>')
            x += w
        y += rh
        row += 1
    # worn tracks: two soft darker bands where carts roll
    for ty in (78, 132):
        s += f'<rect x="0" y="{ty}" width="{W}" height="14" fill="#5a3d26" fill-opacity="0.07"/>'
    # a drain grate, front middle-left
    gx, gy = 404, 120
    s += f'<rect x="{gx}" y="{gy}" width="54" height="22" rx="4" fill="#5d564d" stroke="{INK}" stroke-width="1.6"/>'
    for i in range(6):
        s += f'<rect x="{gx + 5 + i * 8}" y="{gy + 4}" width="4" height="14" rx="1.5" fill="#2e2a25"/>'
    # a few loose bits: a dropped bread crumb, bottle cap, sand drift
    s += f'<ellipse cx="300" cy="40" rx="34" ry="5" fill="#e6cfa4" fill-opacity="0.55"/>'
    # curb at the back, against the shops
    s += f'<rect x="0" y="0" width="{W}" height="12" fill="url(#topshade)"/>'
    # shadow pool under the cart (wheels touch y ~ 152 of this strip)
    s += f'<ellipse cx="236" cy="154" rx="230" ry="18" fill="url(#shadow)"/>'
    s += f'<rect x="0" y="0" width="{W}" height="{H}" fill="url(#vig)"/>'
    render("Backgrounds/map_ground", W, H, s, defs)


def board():
    w, h = 372, 316
    pad = 8
    defs = """
<linearGradient id="wood" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#9a5a2c"/><stop offset="1" stop-color="#6a3a1a"/>
</linearGradient>
<linearGradient id="felt" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#2f7a4b"/><stop offset="1" stop-color="#1c5634"/>
</linearGradient>
<linearGradient id="brass" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#ffe08a"/><stop offset="1" stop-color="#c58a1c"/>
</linearGradient>
<linearGradient id="gloss" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#fff" stop-opacity="0.35"/><stop offset="1" stop-color="#fff" stop-opacity="0"/>
</linearGradient>
"""
    s = f'<rect x="3" y="7" width="{w - 2}" height="{h - 2}" rx="20" fill="{INK}" fill-opacity="0.3"/>'      # drop shadow
    s += f'<rect x="0" y="0" width="{w}" height="{h}" rx="20" fill="url(#wood)" stroke="{INK}" stroke-width="3.2"/>'
    # wood grain on the frame
    for i in range(14):
        yy = 6 + i * 22 + rng.uniform(-4, 4)
        s += (f'<path d="M6 {yy:.1f} q {w / 4:.1f} {rng.uniform(-5, 5):.1f} {w / 2:.1f} 0 t {w / 2 - 12:.1f} 0" fill="none"'
              f' stroke="#4a2810" stroke-opacity="0.35" stroke-width="1.1"/>')
    s += f'<rect x="4" y="4" width="{w - 8}" height="40" rx="16" fill="url(#gloss)"/>'
    # inset felt with a dark bevel on top-left and light on bottom-right
    fx, fy, fw, fh = 16, 30, w - 32, h - 46
    s += f'<rect x="{fx}" y="{fy}" width="{fw}" height="{fh}" rx="12" fill="url(#felt)" stroke="{INK}" stroke-width="2.4"/>'
    s += f'<path d="M{fx + 3} {fy + fh - 10} V{fy + 12} q0 -9 9 -9 H{fx + fw - 10}" fill="none" stroke="#0d2e1b" stroke-opacity="0.6" stroke-width="3"/>'
    s += f'<path d="M{fx + 12} {fy + fh - 3} H{fx + fw - 12} q9 0 9 -9 V{fy + 12}" fill="none" stroke="#7fc79a" stroke-opacity="0.35" stroke-width="2"/>'
    # felt texture specks
    for _ in range(220):
        x = rng.uniform(fx + 6, fx + fw - 6)
        y = rng.uniform(fy + 6, fy + fh - 6)
        s += f'<circle cx="{x:.1f}" cy="{y:.1f}" r="0.6" fill="#ffffff" fill-opacity="0.07"/>'
    # brass studs at the corners and mid-sides
    for x, y in ((9, 9), (w - 9, 9), (9, h - 9), (w - 9, h - 9), (w / 2, h - 7)):
        s += f'<circle cx="{x}" cy="{y}" r="4.6" fill="url(#brass)" stroke="{INK}" stroke-width="1.4"/>'
        s += f'<circle cx="{x - 1.3}" cy="{y - 1.5}" r="1.4" fill="#fff" fill-opacity="0.8"/>'
    render("UI/level_board", w, h, s, defs, pad=pad)


if __name__ == "__main__":
    ground()
    board()
