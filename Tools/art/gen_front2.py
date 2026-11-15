"""Front layer of the play screen, second version: the cart's canopy, its painted rail and a brushed stainless
worktop with light on it. No station shadows are baked in any more (each station sprite carries its own), so a
station that is not unlocked yet leaves a clean worktop.
Usage: python3 gen_front2.py <out png> [scale=4]
"""
import os
import random
import subprocess
import sys

OUT = sys.argv[1]
SCALE = float(sys.argv[2]) if len(sys.argv) > 2 else 4
sys.argv = [sys.argv[0], "/tmp/gw-scratch"]
os.makedirs("/tmp/gw-scratch", exist_ok=True)
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gen_wide as gw  # noqa: E402

W = 844
rng = random.Random(5)
TOP = gw.RAIL_Y + gw.RAIL_H     # 236
BOT = 383

DEFS = """
<linearGradient id="steel" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#c3ccd1"/><stop offset="0.35" stop-color="#d9e0e3"/><stop offset="1" stop-color="#aeb9bf"/>
</linearGradient>
<linearGradient id="railshadow" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#1e2a30" stop-opacity="0.38"/><stop offset="1" stop-color="#1e2a30" stop-opacity="0"/>
</linearGradient>
<linearGradient id="streak" x1="0" y1="0" x2="1" y2="0">
  <stop offset="0" stop-color="#ffffff" stop-opacity="0"/><stop offset="0.5" stop-color="#ffffff" stop-opacity="0.32"/>
  <stop offset="1" stop-color="#ffffff" stop-opacity="0"/>
</linearGradient>
<linearGradient id="plank" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#8a5634"/><stop offset="1" stop-color="#6c4026"/>
</linearGradient>
<linearGradient id="lip" x1="0" y1="0" x2="0" y2="1">
  <stop offset="0" stop-color="#eef2f3"/><stop offset="0.5" stop-color="#b9c4ca"/><stop offset="1" stop-color="#8c999f"/>
</linearGradient>
"""


def worktop():
    s = f'<rect x="0" y="{TOP}" width="{W}" height="{BOT - TOP}" fill="url(#steel)"/>'
    # brushed grain: faint horizontal hairlines
    grain = ""
    for _ in range(260):
        y = rng.uniform(TOP + 2, BOT - 6)
        x = rng.uniform(-40, W)
        ln = rng.uniform(40, 220)
        grain += f'<path d="M{x:.1f} {y:.1f}h{ln:.1f}" stroke="{"#ffffff" if rng.random() < 0.5 else "#7f8c92"}" stroke-opacity="{rng.uniform(0.05, 0.12):.2f}" stroke-width="0.6"/>'
    s += grain
    # soft light streaks across the sheet
    for x0, wdt in ((60, 70), (300, 40), (520, 90), (760, 50)):
        s += f'<path d="M{x0} {TOP}h{wdt}l-60 {BOT - TOP}h-{wdt}z" fill="url(#streak)"/>'
    # seams between the sheets, pressed in: dark line with a light edge, and rivets with a highlight
    for x in (211, 422, 633):
        s += f'<path d="M{x} {TOP}V{BOT}" stroke="#7f8c92" stroke-width="1.6"/><path d="M{x + 1.6} {TOP}V{BOT}" stroke="#eef3f5" stroke-width="1"/>'
        for y in (252, 288, 324, 360):
            s += f'<circle cx="{x - 5}" cy="{y}" r="2" fill="#8d9aa0" stroke="#5f6b70" stroke-width="0.8"/><circle cx="{x - 5.6}" cy="{y - 0.7}" r="0.7" fill="#ffffff"/>'
    # a long wooden board along the front, where the plates are made up: it lets the steel plates stand out
    s += f'<rect x="-4" y="314" width="{W + 8}" height="{BOT - 7 - 314 - 2}" rx="5" fill="url(#plank)" stroke="#3b2414" stroke-width="2"/>'
    for y in (330, 346, 361):
        s += f'<path d="M0 {y}H{W}" stroke="#4a2a16" stroke-opacity="0.45" stroke-width="1"/>'
    knots = "".join(f'<ellipse cx="{x}" cy="{y}" rx="5" ry="2" fill="none" stroke="#4a2a16" stroke-opacity="0.5" stroke-width="1"/>'
                    for x, y in ((130, 338), (300, 354), (470, 326), (610, 357), (780, 334)))
    s += knots
    s += f'<path d="M0 316H{W}" stroke="#c08454" stroke-opacity="0.8" stroke-width="1.4"/>'
    s += f'<rect x="-4" y="{BOT - 9}" width="{W + 8}" height="4" fill="#3b2414" fill-opacity="0.25"/>'
    # the rail's shadow on the back of the worktop
    s += f'<rect x="0" y="{TOP}" width="{W}" height="16" fill="url(#railshadow)"/>'
    # rounded front lip, then the painted green board
    s += f'<rect x="0" y="{BOT - 7}" width="{W}" height="7" fill="url(#lip)"/>'
    s += f'<path d="M0 {BOT - 7}H{W}" stroke="#5f6b70" stroke-width="1"/>'
    s += gw.R(0, BOT, W, 7, gw.CART_G) + gw.P(f"M0 {BOT + 3.6}H{W}", "none", gw.YEL, 1.4) + gw.P(f"M0 {BOT}H{W}", "none", gw.INK, 2.5)
    return s


def front():
    """Canopy and worktop: in front of everything, the cook included (his legs are behind the worktop)."""
    return gw.cart_canopy(W) + worktop()


def rail():
    """The cart's painted back board: in front of the customers (it hides their legs) but behind the cook,
    who stands inside the cart."""
    return gw.cart_rail(W)


def write(out, body):
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{int(W * SCALE)}" height="{int(390 * SCALE)}" viewBox="0 0 {W} 390"'
           f' font-family="Baloo Bhaijaan 2"><defs>{DEFS}</defs>{body}</svg>')
    open("/tmp/front2.svg", "w").write(svg)
    subprocess.run(["rsvg-convert", "/tmp/front2.svg", "-o", out], check=True)


if __name__ == "__main__":
    write(OUT, front())
    write(os.path.join(os.path.dirname(OUT), "play_rail.png"), rail())
