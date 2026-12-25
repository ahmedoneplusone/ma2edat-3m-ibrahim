"""The worktop of the new kitchen (Kit/counter: 1164 x 210 design units at 3 px, 160 units spare on each side for wide
phones), the big enamel dish, the red count badge and the soft shadow under everything that stands on the worktop.
Drawn in the game's own cartoon style: ink outline, fat highlights, saturated colours.
Usage: python3 Tools/art/gen_counter.py"""
import os, random
from playwright.sync_api import sync_playwright
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art", "Kit"))
B=160; W=844+2*B; H=210
INK='#3a1a0c'
o=[]
a=o.append
a(f'''<defs>
<linearGradient id="top" x2="0" y2="1"><stop offset="0" stop-color="#1b8f9b"/><stop offset=".5" stop-color="#23a9b0"/><stop offset="1" stop-color="#2fc0bf"/></linearGradient>
<linearGradient id="gold" x2="0" y2="1"><stop offset="0" stop-color="#ffe58a"/><stop offset=".45" stop-color="#ffc02e"/><stop offset="1" stop-color="#e07c12"/></linearGradient>
<linearGradient id="wood" x2="0" y2="1"><stop offset="0" stop-color="#f3b566"/><stop offset="1" stop-color="#d98a3a"/></linearGradient>
<linearGradient id="stove" x2="0" y2="1"><stop offset="0" stop-color="#ffb25a"/><stop offset=".16" stop-color="#f07a2a"/><stop offset="1" stop-color="#cf4a1c"/></linearGradient>
<linearGradient id="lip" x2="0" y2="1"><stop offset="0" stop-color="#ffd36b"/><stop offset="1" stop-color="#e2932a"/></linearGradient>
<radialGradient id="vig" cx=".5" cy=".4" r=".75"><stop offset=".55" stop-color="#04383f" stop-opacity="0"/><stop offset="1" stop-color="#04383f" stop-opacity=".42"/></radialGradient>
<pattern id="tile" width="44" height="44" patternUnits="userSpaceOnUse" patternTransform="translate(22 6)">
<path d="M22 3 26.5 17.5 41 22 26.5 26.5 22 41 17.5 26.5 3 22 17.5 17.5Z" fill="#fff" opacity=".085"/><circle cx="0" cy="0" r="3.4" fill="#fff" opacity=".1"/><circle cx="44" cy="0" r="3.4" fill="#fff" opacity=".1"/><circle cx="0" cy="44" r="3.4" fill="#fff" opacity=".1"/><circle cx="44" cy="44" r="3.4" fill="#fff" opacity=".1"/></pattern></defs>''')
a(f'<rect width="{W}" height="{H}" fill="url(#top)"/><rect width="{W}" height="{H}" fill="url(#tile)"/><rect width="{W}" height="{H}" fill="url(#vig)"/>')
# back rail
a(f'<rect x="-9" y="-1.5" width="{W+18}" height="9.5" fill="url(#gold)" stroke="{INK}" stroke-width="2.2"/><rect y="1" width="{W}" height="2" fill="#fff" opacity=".55"/><rect y="9" width="{W}" height="5" fill="#04383f" opacity=".28"/>')
def rr(x,y,w,h,r,fill,sw=2.4,extra=''): a(f'<rect x="{x+B}" y="{y}" width="{w}" height="{h}" rx="{r}" fill="{fill}" stroke="{INK}" stroke-width="{sw}" {extra}/>')
# the wooden board the plates stand on, slightly wonky as a hand-cut board would be
def board(x,y,w,h):
    x+=B
    a(f'<path d="M{x+10} {y+5}h{w-18}q12 0 13 11l3 {h-18}q0 12-12 12H{x+6}q-12 0-11-12l3-{h-19}q1-10 12-10Z" fill="#04383f" opacity=".32" transform="translate(0 5)"/>')
    p=f'M{x+10} {y+2}q{w/2-10} -5 {w-20} 0q10 0 11 10l3 {h-20}q0 11-11 11q-{w/2-8} 4-{w-16} 0q-11 0-10-11l3-{h-20}q1-10 11-10Z'
    a(f'<path d="{p}" fill="#a85a20" stroke="{INK}" stroke-width="2.6" transform="translate(0 4)"/><path d="{p}" fill="url(#wood)" stroke="{INK}" stroke-width="2.6"/>')
    rnd=random.Random(3)
    for i in range(5):
        yy=y+13+i*(h-20)/4.6
        a(f'<path d="M{x+16+rnd.random()*30} {yy}q{w*.25} {rnd.uniform(-5,5)} {w*.45} 0t{w*.3} 1" fill="none" stroke="#a85a20" stroke-width="1.7" stroke-linecap="round" opacity=".5"/>')
    a(f'<path d="M{x+16} {y+6.5}q{w/2-16} -4.5 {w-34} 0" fill="none" stroke="#fff" stroke-width="2.6" stroke-linecap="round" opacity=".5"/>')
board(361,7,264,98)
# the stove shelf along the front
a(f'<rect x="-9" y="109" width="{W+18}" height="6" fill="#04383f" opacity=".25"/>')
S0=112
a(f'<rect x="-9" y="{S0}" width="{W+18}" height="110" fill="url(#stove)" stroke="{INK}" stroke-width="2.6"/><rect y="{S0+2.5}" width="{W}" height="3" fill="#fff" opacity=".5"/>')
for i in range(-1,30):
    a(f'<path d="M{i*44+6} {S0+15}l13 0 -13 26 -13 0Z" fill="#fff" opacity=".0"/>')
# burners under the pans
for cx in (247,589,772):
    X=cx+B
    a(f'<ellipse cx="{X}" cy="180" rx="44" ry="11" fill="{INK}" opacity=".35"/><ellipse cx="{X}" cy="177" rx="42" ry="10" fill="#4a3a3c" stroke="{INK}" stroke-width="2.4"/><ellipse cx="{X}" cy="175.6" rx="35" ry="7" fill="#2a2023"/><path d="M{X-37} 174q4-5 14-7" fill="none" stroke="#fff" stroke-width="2" stroke-linecap="round" opacity=".5"/>')
svg=f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="0 0 {W} {H}">'+''.join(o)+'</svg>'
I='#2a1420'
DISH=f'''<svg xmlns="http://www.w3.org/2000/svg" width="520" height="262" viewBox="0 0 520 262"><defs>
<linearGradient id="b" x2="0" y2="1"><stop offset="0" stop-color="#ffffff"/><stop offset=".55" stop-color="#e3eefb"/><stop offset="1" stop-color="#a9bfe0"/></linearGradient>
<linearGradient id="r" x2="0" y2="1"><stop offset="0" stop-color="#5cb4ff"/><stop offset=".5" stop-color="#1f74ea"/><stop offset="1" stop-color="#1450b8"/></linearGradient>
<radialGradient id="w" cx=".5" cy=".62" r=".62"><stop offset="0" stop-color="#fffdf6"/><stop offset=".7" stop-color="#f1eee6"/><stop offset="1" stop-color="#c9cfdd"/></radialGradient></defs>
<path d="M168 214h184q8 30-14 36q-78 12-156 0q-22-6-14-36Z" fill="#1f5fc8" stroke="{I}" stroke-width="8" stroke-linejoin="round"/>
<path d="M18 104Q60 226 184 234q76 6 152 0Q460 226 502 104Z" fill="url(#b)" stroke="{I}" stroke-width="9" stroke-linejoin="round"/>
<g fill="#2f7fee"><path d="M96 190l15-17 17 21-13 15ZM200 214l17-17 17 17-17 15ZM286 214l17-17 17 17-17 15ZM392 194l17-21 15 17-19 19Z"/></g><g fill="#f0483a"><circle cx="164" cy="212" r="8"/><circle cx="260" cy="221" r="8"/><circle cx="356" cy="212" r="8"/></g>
<ellipse cx="260" cy="96" rx="253" ry="89" fill="url(#r)" stroke="{I}" stroke-width="9"/><ellipse cx="260" cy="97" rx="222" ry="68" fill="url(#w)" stroke="#123f96" stroke-width="5"/>
<path d="M34 78Q70 26 196 16" fill="none" stroke="#fff" stroke-width="10" stroke-linecap="round" opacity=".85"/><circle cx="226" cy="15.500" r="5" fill="#fff" opacity=".85"/><path d="M78 118q30 28 96 38" fill="none" stroke="#fff" stroke-width="8" stroke-linecap="round" opacity=".9"/></svg>'''

# a tea towel thrown over the edge at the right, a little crooked; the dish of the day takes its place
X=60; o=[]; a=o.append
a(f'<g transform="translate(0 -118) rotate(-3 {X} 160)"><path d="M{X-41} 131q38-7 80 1q5 30 1 62h-80q-5-32-1-63Z" fill="{INK}" opacity=".3" transform="translate(0 4)"/><clipPath id="tw"><path d="M{X-41} 131q38-7 80 1q5 30 1 62h-80q-5-32-1-63Z"/></clipPath><path d="M{X-41} 131q38-7 80 1q5 30 1 62h-80q-5-32-1-63Z" fill="#fff6e0"/><g clip-path="url(#tw)">'+''.join(f'<rect x="{X-44+i*18}" y="120" width="9" height="80" fill="#e8402f" opacity=".72"/>' for i in range(6))+''.join(f'<rect x="{X-50}" y="{126+i*18}" width="100" height="9" fill="#e8402f" opacity=".5"/>' for i in range(5))+f'</g><path d="M{X-41} 131q38-7 80 1q5 30 1 62h-80q-5-32-1-63Z" fill="none" stroke="{INK}" stroke-width="2.6"/></g>')
TOWEL='<svg xmlns="http://www.w3.org/2000/svg" width="120" height="76" viewBox="0 0 120 76">'+''.join(o)+'</svg>'
BADGE='<svg xmlns="http://www.w3.org/2000/svg" width="112" height="116" viewBox="0 0 28 29"><circle cx="14" cy="15" r="13" fill="#3a1a0c"/><circle cx="14" cy="13.4" r="11.6" fill="#fff"/><circle cx="14" cy="13.4" r="9.7" fill="#f0402f"/><path d="M7.500 10Q10 5.500 15 5.400" fill="none" stroke="#fff" stroke-width="1.8" stroke-linecap="round" opacity=".7"/></svg>'
SHADE='<svg xmlns="http://www.w3.org/2000/svg" width="240" height="96" viewBox="0 0 120 48"><defs><radialGradient id="s"><stop offset=".35" stop-color="#0b1c26" stop-opacity=".62"/><stop offset="1" stop-color="#0b1c26" stop-opacity="0"/></radialGradient></defs><ellipse cx="60" cy="24" rx="60" ry="24" fill="url(#s)"/></svg>'
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
    for name, art, w, h, k in (("counter", svg, W, H, 3), ("big_dish", DISH, 520, 262, 1), ("badge", BADGE, 112, 116, 1), ("towel", TOWEL, 120, 76, 4), ("shade", SHADE, 240, 96, 1)):
        g = b.new_page(viewport={"width": w, "height": h}, device_scale_factor=k)
        g.set_content(f'<body style="margin:0;background:transparent">{art}'); g.screenshot(path=os.path.join(OUT, name + ".png"), omit_background=True); g.close()
    b.close()
print("counter, dish, badge, shade")
