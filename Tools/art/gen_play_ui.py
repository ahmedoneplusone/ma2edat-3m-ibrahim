"""What the play screen reads at a glance: the order tickets, the one bar at the top, the round cook timers, the tick on
a served item and the badges for a day's rule. Ink outline, fat highlights and gold edges, like the rest of the kit.
Drawn at 4 px per design unit.   Usage: python3 Tools/art/gen_play_ui.py"""
import os
from playwright.sync_api import sync_playwright
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art", "Kit"))
INK = "#5a2a10"
DEFS = '''<defs>
<linearGradient id="paper" x2="0" y2="1"><stop offset="0" stop-color="#ffffff"/><stop offset=".72" stop-color="#fffaf0"/><stop offset="1" stop-color="#ffe9bf"/></linearGradient>
<linearGradient id="wood" x2="0" y2="1"><stop offset="0" stop-color="#4b241a"/><stop offset="1" stop-color="#833c14"/></linearGradient>
<linearGradient id="gold" x2="0" y2="1"><stop offset="0" stop-color="#ffe992"/><stop offset=".5" stop-color="#ffc42e"/><stop offset="1" stop-color="#e58a14"/></linearGradient>
<linearGradient id="green" x2="0" y2="1"><stop offset="0" stop-color="#c6ff63"/><stop offset=".48" stop-color="#76dd18"/><stop offset=".52" stop-color="#55c306"/><stop offset="1" stop-color="#3fa504"/></linearGradient>
<linearGradient id="cream" x2="0" y2="1"><stop offset="0" stop-color="#fffdf0"/><stop offset="1" stop-color="#ffe3a1"/></linearGradient>
<linearGradient id="red" x2="0" y2="1"><stop offset="0" stop-color="#ff7a5c"/><stop offset="1" stop-color="#dc241d"/></linearGradient>
<linearGradient id="slot" x2="0" y2="1"><stop offset="0" stop-color="#2a120a"/><stop offset="1" stop-color="#4a2213"/></linearGradient>
<filter id="soft" x="-20%" y="-20%" width="140%" height="150%"><feGaussianBlur stdDeviation="1.3"/></filter></defs>'''
art = {}

# order tickets: a white card, its tail pointing right at the customer's mouth, 31 units above the foot of the card
def ticket(w, h):
    y, r = h - 31, 11
    d = f"M{r} 0H{w-r}a{r} {r} 0 0 1 {r} {r}V{y-7}L{w+10} {y+1}L{w} {y+8}V{h-r}a{r} {r} 0 0 1-{r} {r}H{r}a{r} {r} 0 0 1-{r}-{r}V{r}a{r} {r} 0 0 1 {r}-{r}Z"
    return f'<path d="{d}" fill="#4a1d0a" opacity=".45" transform="translate(0 3.4)" filter="url(#soft)"/><path d="{d}" fill="url(#paper)" stroke="{INK}" stroke-width="2.3" stroke-linejoin="round"/><path d="M{r+1} 3.300H{w-r-1}" stroke="#fff" stroke-width="2" stroke-linecap="round"/><path d="M{r} {h-3.4}H{w-r}" stroke="#f0c983" stroke-width="2.4" stroke-linecap="round" opacity=".7"/>'
for n, w in (("s", 74), ("w", 88)):
    for k, h in ((1, 74), (2, 112)): art[f"ticket_{n}{k}"] = (w + 18, h + 14, 4, 4, ticket(w, h))

art["check"] = (32, 32, 16, 16, f'<circle r="13.5" cy="1.400" fill="{INK}"/><circle r="13" fill="url(#green)" stroke="{INK}" stroke-width="2.2"/><path d="M-9-6.500Q-5-10.500 1-10.500" fill="none" stroke="#fff" stroke-width="2.4" stroke-linecap="round" opacity=".75"/><path d="M-6.500 .5L-1.800 5.500 7-4.800" fill="none" stroke="{INK}" stroke-width="7.600" stroke-linecap="round" stroke-linejoin="round" opacity=".55"/><path d="M-6.500 0L-1.800 5 7-5.300" fill="none" stroke="#fff" stroke-width="4.800" stroke-linecap="round" stroke-linejoin="round"/>')

# the bar: a slot for the goal, a place for the customers left or the clock, and the combo with its five lamps
BW, BH = 392, 36
def slot(x, w, h): return f'<rect x="{x}" y="{BH/2-h/2}" width="{w}" height="{h}" rx="{h/2}" fill="url(#slot)" stroke="#2a120a" stroke-width="1.6"/><path d="M{x+h/2} {BH/2+h/2-1.2}h{w-h}" stroke="#a5602c" stroke-width="1.3" stroke-linecap="round" opacity=".8"/>'
bar = f'<rect y="3.500" width="{BW}" height="{BH}" rx="{BH/2}" fill="#3a1508" opacity=".6" filter="url(#soft)"/><rect width="{BW}" height="{BH}" rx="{BH/2}" fill="url(#wood)" stroke="{INK}" stroke-width="5.4"/><rect width="{BW}" height="{BH}" rx="{BH/2}" fill="none" stroke="url(#gold)" stroke-width="2.6"/><path d="M{BH/2} 4.200H{BW-BH/2}" stroke="#fff" stroke-width="1.7" stroke-linecap="round" opacity=".28"/>'
bar += slot(38, 142, 21)
for x in (192, 276): bar += f'<path d="M{x} 8V{BH-8}" stroke="#2a120a" stroke-width="2" stroke-linecap="round" opacity=".55"/><path d="M{x+1.6} 8V{BH-8}" stroke="#c98341" stroke-width="1.1" stroke-linecap="round" opacity=".55"/>'
for i in range(5): bar += f'<circle cx="{317+i*15.5}" cy="{BH/2}" r="5.600" fill="url(#slot)" stroke="#2a120a" stroke-width="1.5"/>'
art["hud_bar"] = (BW + 12, BH + 14, 6, 5, bar)
art["hud_pip"] = (18, 18, 9, 9, f'<circle r="6.300" fill="url(#gold)" stroke="{INK}" stroke-width="1.5"/><path d="M-3.300-2.200Q-1.800-4.200 .8-4.100" fill="none" stroke="#fff" stroke-width="1.7" stroke-linecap="round"/>')
art["hud_fill"] = (34, 21, 0, 0, f'<rect x="1.500" y="1.500" width="31" height="18" rx="9" fill="url(#green)"/><rect x="8" y="3.600" width="18" height="3" rx="1.500" fill="#fff" opacity=".6"/>')
art["hud_coins"] = (94, 42, 6, 5, f'<rect y="2.600" width="82" height="28" rx="14" fill="#3a1508" opacity=".6" filter="url(#soft)"/><rect width="82" height="28" rx="14" fill="url(#wood)" stroke="{INK}" stroke-width="4.600"/><rect width="82" height="28" rx="14" fill="none" stroke="url(#gold)" stroke-width="2.200"/><path d="M14 3.600H68" stroke="#fff" stroke-width="1.500" stroke-linecap="round" opacity=".28"/>')

# somebody still to come: a head and shoulders
art["hud_guest"] = (34, 34, 17, 17, f'<path d="M-13 13.500Q-12 3.500 0 3.500T13 13.500Q13 15-0 15T-13 13.500Z" fill="#19a5b4" stroke="{INK}" stroke-width="2.300" stroke-linejoin="round"/><circle cy="-4" r="9" fill="#f0a465" stroke="{INK}" stroke-width="2.300"/><path d="M-9.300-4.500Q-9.500-14.500 0-14.500T9.300-4.500Q4-8.500 0-8.500T-9.300-4.500Z" fill="#4a2413" stroke="{INK}" stroke-width="1.800" stroke-linejoin="round"/><circle cx="-3.200" cy="-3.500" r="1.400" fill="{INK}"/><circle cx="3.200" cy="-3.500" r="1.400" fill="{INK}"/><path d="M-3.600 .2Q0 3.600 3.600 .2" fill="none" stroke="{INK}" stroke-width="1.700" stroke-linecap="round"/>')

# the round timer: a cream face in a dark rim; the game fills it with a coloured slice
art["dial"] = (36, 37, 18, 18, f'<circle r="15" cy="1.600" fill="#2a120a" opacity=".75"/><circle r="14" fill="url(#cream)" stroke="{INK}" stroke-width="3.600"/><circle r="14" fill="none" stroke="url(#gold)" stroke-width="1.400"/>')
art["dial_top"] = (36, 37, 18, 18, f'<path d="M-9-5.500Q-6.500-10-1-10.400" fill="none" stroke="#fff" stroke-width="2.200" stroke-linecap="round" opacity=".8"/><circle r="1.700" fill="{INK}"/>')
# food that is ready and can burn: a little flame on a dark button, over the middle of the face
art["dial_fire"] = (36, 37, 18, 18, f'<circle r="6.900" fill="#5a1a0c"/><path d="M.6-6C1.400-3.600 4.700-2.300 4.500 1.200C4.300 4 2.200 5.500-.1 5.500C-2.700 5.500-4.500 3.800-4.500 1.300C-4.500-.5-3.500-1.500-2.900-2.900C-2.300-2.200-1.900-1.700-1.700-1C-.5-2.200.5-3.800.6-6Z" fill="#ff8a1c"/><path d="M.3-1C.9.300 2.500.900 2.400 2.600C2.300 4 1.300 4.700.1 4.700C-1.300 4.700-2.200 3.800-2.100 2.500C-2 1.400-.4.800.3-1Z" fill="#ffe46a"/>')

# a day's rule, as a road sign: what must not happen today
def sign(inner): return (44, 46, 22, 22, f'<circle r="19.500" cy="2" fill="#2a120a" opacity=".55"/><circle r="18" fill="url(#cream)" stroke="{INK}" stroke-width="5"/><g clip-path="circle(16px)">{inner}</g><circle r="17.200" fill="none" stroke="url(#red)" stroke-width="3.800"/><path d="M-12.200-12.200L12.200 12.200" stroke="{INK}" stroke-width="5.600" opacity=".55"/><path d="M-12.200-12.200L12.200 12.200" stroke="url(#red)" stroke-width="3.800"/>')
art["rule_burn"] = sign(f'<path d="M-2 3Q-9-1-5-7Q-4-3.500-2-4Q-3-10 3-13.500Q2.500-9 5.500-6.500T6 3Z" fill="#ff8a1e" stroke="{INK}" stroke-width="1.600" stroke-linejoin="round"/><path d="M0 3Q-3.500 0-.8-3.500 .4-1 1.600-4.500 5 0 2.500 3Z" fill="#ffe04a"/><path d="M-10.500 3H9Q8.500 10 3 10.300H-4.500Q-10 10-10.500 3Z" fill="#4a4148" stroke="{INK}" stroke-width="1.800" stroke-linejoin="round"/><path d="M8.500 4.800L15 2.800" stroke="{INK}" stroke-width="4" stroke-linecap="round"/><path d="M-7.500 5.600Q-7 7.800-4.800 8" fill="none" stroke="#fff" stroke-width="1.300" stroke-linecap="round" opacity=".6"/>')
art["rule_bin"] = sign(f'<path d="M-7.500-4.500H7.500L6 10.500Q5.800 11.800 4.500 11.800H-4.500Q-5.800 11.800-6 10.500Z" fill="#8fa3b8" stroke="{INK}" stroke-width="1.800" stroke-linejoin="round"/><path d="M-3-1.500L-2.300 8.500M3-1.500L2.300 8.500M0-1.500V8.500" stroke="{INK}" stroke-width="1.400" stroke-linecap="round" opacity=".7"/><rect x="-9.500" y="-8" width="19" height="4.200" rx="2" fill="#b7c6d6" stroke="{INK}" stroke-width="1.700"/><path d="M-3-8V-10.500H3V-8" fill="none" stroke="{INK}" stroke-width="1.800" stroke-linejoin="round"/>')
art["rule_loss"] = sign(f'<circle r="11" fill="#ff7a5a" stroke="{INK}" stroke-width="1.800"/><path d="M-7-5.500L-2-2.800M7-5.500L2-2.800" stroke="{INK}" stroke-width="2.200" stroke-linecap="round"/><circle cx="-3.800" cy="-.6" r="1.500" fill="{INK}"/><circle cx="3.800" cy="-.6" r="1.500" fill="{INK}"/><path d="M-4.500 6.200Q0 2 4.500 6.200" fill="none" stroke="{INK}" stroke-width="2.200" stroke-linecap="round"/>')

os.makedirs(OUT, exist_ok=True)
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
    g = b.new_page(viewport={"width": 460, "height": 200}, device_scale_factor=4)
    for name, (w, h, x, y, inner) in art.items():
        g.set_content(f'<body style="margin:0;background:transparent"><svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="{-x} {-y} {w} {h}">{DEFS}{inner}</svg>')
        g.screenshot(path=os.path.join(OUT, name + ".png"), omit_background=True, clip=dict(x=0, y=0, width=w, height=h))
    b.close()
print(len(art), "pieces")
