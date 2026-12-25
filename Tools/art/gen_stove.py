"""The gas stove along the front of the cart: one burner for every pan, pot and kettle, its flames, and the pipe that
feeds them all. Same cartoon hand as gen_counter.py: ink outline, fat highlights.
Sizes are in design units at 4 px. The burner's picture is 88 x 32, its grate top (where a pan stands) 12 from the top
and the pipe's middle 24.4 from the top. The flames' pictures are 88 x 32 on the same box, a back half that goes behind the
pan and a front half that licks over its edge, six frames each.
Usage: python3 Tools/art/gen_stove.py"""
import math, os, random
from playwright.sync_api import sync_playwright
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art", "Kit"))
INK = "#2a1420"
W, H, CX, UP = 88, 32, 44, 8
RING_Y, RING_RX, RING_RY = 13, 24.5, 3.9      # where the gas comes out
DEFS = f'''<defs>
<linearGradient id="tray" x2="1" y2="0"><stop offset="0" stop-color="#3b4056"/><stop offset=".22" stop-color="#8d95ae"/><stop offset=".5" stop-color="#5a6179"/><stop offset=".8" stop-color="#444a60"/><stop offset="1" stop-color="#2c3044"/></linearGradient>
<linearGradient id="brass" x2="1" y2="0"><stop offset="0" stop-color="#a8641a"/><stop offset=".3" stop-color="#ffe08a"/><stop offset=".62" stop-color="#e8a52e"/><stop offset="1" stop-color="#93520f"/></linearGradient>
<linearGradient id="pipe" x2="0" y2="1"><stop offset="0" stop-color="#ffe27a"/><stop offset=".32" stop-color="#fff3b8"/><stop offset=".5" stop-color="#f7b52c"/><stop offset="1" stop-color="#a85d10"/></linearGradient>
<radialGradient id="knob" cx=".38" cy=".32" r=".8"><stop offset="0" stop-color="#ff9a86"/><stop offset=".45" stop-color="#ee3f2c"/><stop offset="1" stop-color="#a51a14"/></radialGradient>
<linearGradient id="fo" x2="0" y2="1"><stop offset="0" stop-color="#ffb02e"/><stop offset=".26" stop-color="#ff8a2a"/><stop offset=".42" stop-color="#38b2ff"/><stop offset="1" stop-color="#1763ee"/></linearGradient>
<linearGradient id="fb" x2="0" y2="1"><stop offset="0" stop-color="#7fe0ff"/><stop offset=".5" stop-color="#2f9dff"/><stop offset="1" stop-color="#1552dc"/></linearGradient>
<linearGradient id="fi" x2="0" y2="1"><stop offset="0" stop-color="#fff6c8"/><stop offset=".5" stop-color="#e6fbff"/><stop offset="1" stop-color="#9be6ff"/></linearGradient>
<radialGradient id="glow"><stop offset="0" stop-color="#6fd0ff" stop-opacity=".75"/><stop offset=".6" stop-color="#3a9bff" stop-opacity=".25"/><stop offset="1" stop-color="#3a9bff" stop-opacity="0"/></radialGradient></defs>'''

def boxed(body): return svg(f'<g transform="translate(0 {UP})">{body}</g>', W, H)
def svg(body, w=W, h=H): return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{DEFS}{body}</svg>'

PIPE_Y = 16.4            # the middle of the pipe on the burner's own picture
def burner():
    o = []; a = o.append
    # the drip tray sits in the pipe's own line: gas goes in at one side and on from the other
    a(f'<ellipse cx="{CX}" cy="17.600" rx="36" ry="5.600" fill="{INK}" opacity=".3"/>')
    a(f'<ellipse cx="{CX}" cy="15.800" rx="35" ry="6.200" fill="url(#tray)" stroke="{INK}" stroke-width="1.8"/><ellipse cx="{CX}" cy="14.900" rx="29.500" ry="4.100" fill="#23202f"/><path d="M{CX-31} 15.200q3-3.600 13-4.800" fill="none" stroke="#fff" stroke-width="1.400" stroke-linecap="round" opacity=".6"/>')
    # the burner's head: a brass crown with its holes under a dark cap
    a(f'<path d="M{CX-19} 11v3.700a19 3.900 0 0 0 38 0v-3.700z" fill="url(#brass)" stroke="{INK}" stroke-width="1.5"/>')
    for i in range(9):
        x = -16 + i * 4; y = 14.4 + 2.8 * math.sqrt(max(0, 1 - (x / 19) ** 2)) - 1.1
        a(f'<ellipse cx="{CX+x}" cy="{y:.2f}" rx=".85" ry="1" fill="{INK}"/>')
    a(f'<ellipse cx="{CX}" cy="10.800" rx="19" ry="3.600" fill="#3c3a4c" stroke="{INK}" stroke-width="1.5"/><ellipse cx="{CX}" cy="10.200" rx="13.500" ry="1.900" fill="#5b5a70" opacity=".8"/>')
    # the iron grate the pan stands on: an arm from each side
    for s in (-1, 1):
        p = f'M{CX+s*33.5} 16V8.400q0-2-2-2H{CX+s*15}'
        a(f'<path d="{p}" fill="none" stroke="{INK}" stroke-width="5" stroke-linecap="round" stroke-linejoin="round"/><path d="{p}" fill="none" stroke="#565a70" stroke-width="2.400" stroke-linecap="round" stroke-linejoin="round"/><path d="M{CX+s*31} 5.800H{CX+s*17}" stroke="#a9aec4" stroke-width=".9" stroke-linecap="round"/>')
    # brass nuts where the pipe meets the tray, and the red tap
    for s in (-1, 1):
        x = CX + s * 38.2
        a(f'<rect x="{x-3.6:.1f}" y="{PIPE_Y-4.7:.1f}" width="7.200" height="9.400" rx="1.800" fill="url(#brass)" stroke="{INK}" stroke-width="1.500"/><path d="M{x-1.6:.1f} {PIPE_Y-2:.1f}h3.200M{x-1.6:.1f} {PIPE_Y+1.8:.1f}h3.200" stroke="{INK}" stroke-width=".8" opacity=".5"/>')
    tx, ty = CX + 26, 18
    bumps = "".join(f'<circle cx="{tx + 2.7 * math.cos(k * 1.0472 + .5):.2f}" cy="{ty + 2.7 * math.sin(k * 1.0472 + .5):.2f}" r="@R"/>' for k in range(6))
    a(f'<g fill="{INK}">{bumps.replace("@R", "2.500")}<circle cx="{tx}" cy="{ty}" r="4"/></g><g fill="#ee3f2c">{bumps.replace("@R", "1.300")}<circle cx="{tx}" cy="{ty}" r="3"/></g>')
    a(f'<path d="M{tx-2.6} {ty-1.3}q.9-2 3-2.1" fill="none" stroke="#ffc2b4" stroke-width="1" stroke-linecap="round"/><circle cx="{tx}" cy="{ty}" r="1.500" fill="#ffd35a" stroke="{INK}" stroke-width=".8"/>')
    return boxed("".join(o))

FRAMES = 6
def tongue(x, y, w, h, lean, hot, k=1.0):
    """One flame: a fat drop with a pale heart. The hot ones have an orange tip."""
    l, r, t = x - w / 2, x + w / 2, y - h
    d = f'M{l:.2f} {y:.2f}C{l-.6:.2f} {y-h*.42:.2f} {x-w*.12+lean*.4:.2f} {y-h*.55:.2f} {x+lean:.2f} {t:.2f}C{x+w*.2+lean*.6:.2f} {y-h*.6:.2f} {r+.6:.2f} {y-h*.42:.2f} {r:.2f} {y:.2f}Q{x:.2f} {y+1.7:.2f} {l:.2f} {y:.2f}Z'
    w2, h2 = w * .46, h * .5; l2, r2 = x - w2 / 2, x + w2 / 2; y2 = y - .35
    e = f'M{l2:.2f} {y2:.2f}C{l2-.3:.2f} {y2-h2*.5:.2f} {x+lean*.2:.2f} {y2-h2*.6:.2f} {x+lean*.45:.2f} {y2-h2:.2f}C{x+w2*.3+lean*.2:.2f} {y2-h2*.55:.2f} {r2+.3:.2f} {y2-h2*.45:.2f} {r2:.2f} {y2:.2f}Z'
    return f'<path d="{d}" fill="url(#{"fo" if hot else "fb"})" stroke="#0d3aa6" stroke-width=".9" stroke-linejoin="round"/><path d="{e}" fill="url(#fi)" opacity=".95"/>'

def flames(frame, front):
    rnd = random.Random(5 if front else 9); n = 11 if front else 8; out = []
    if front: out.append(f'<ellipse cx="{CX}" cy="{RING_Y+1}" rx="34" ry="7" fill="url(#glow)"/>')
    order = []
    for i in range(n):
        # along the near or the far edge of the ring; the outer ones lean outwards, round the pan
        t = (i + .5) / n; ang = math.pi * (1 - t); x = CX + RING_RX * math.cos(ang) * 1.03; y = RING_Y + (1 if front else -1) * RING_RY * math.sin(ang)
        side = math.cos(ang); ph = rnd.random() * 6.283; ph2 = rnd.random() * 6.283; f = frame / FRAMES * 6.283
        h = (8.4 if front else 10) + 3.6 * abs(side) + 1.7 * math.sin(f + ph) + .9 * math.sin(2 * f + ph2)
        lean = 4.2 * side + 1.0 * math.sin(f + ph2); w = 6.4 + .5 * math.sin(f + ph)
        order.append((y, tongue(x, y, w, h, lean, i % 2 == (0 if front else 1))))
    out += [s for _, s in sorted(order, key=lambda v: v[0])]
    return boxed("".join(out))

def pipe():
    # one straight run; the ends go out of the picture on every phone. It is stretched sideways only.
    return svg(f'<rect x="-4" y="1.200" width="72" height="6.200" fill="url(#pipe)" stroke="{INK}" stroke-width="1.6"/><rect x="-4" y="2.700" width="72" height="1.100" fill="#fff" opacity=".7"/>', 64, 9)

def clamp():
    # the bracket that holds the pipe to the cart between two burners
    return svg(f'<rect x="1.500" y="1" width="7" height="10.500" rx="1.800" fill="#6b7190" stroke="{INK}" stroke-width="1.500"/><rect x="2.900" y="2.200" width="1.500" height="8" rx=".7" fill="#fff" opacity=".55"/><circle cx="6" cy="6.200" r="1" fill="{INK}"/>', 10, 12.5)

if __name__ == "__main__":
    art = {"stove_burner": (burner(), W, H), "stove_pipe": (pipe(), 64, 9), "stove_clamp": (clamp(), 10, 12.5)}
    for f in range(FRAMES):
        art[f"stove_back_{f}"] = (flames(f, False), W, H); art[f"stove_front_{f}"] = (flames(f, True), W, H)
    with sync_playwright() as p:
        b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
        for name, (s, w, h) in art.items():
            g = b.new_page(viewport={"width": math.ceil(w), "height": math.ceil(h)}, device_scale_factor=4)
            g.set_content(f'<body style="margin:0;background:transparent">{s}'); g.screenshot(path=os.path.join(OUT, name + ".png"), omit_background=True); g.close()
        b.close()
    print(len(art), "stove pictures")
