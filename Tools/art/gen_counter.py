"""The cart's table (Kit/counter: 1164 x 212 design units from y 178, 160 units spare on each side for wide phones), the
stool the ful pot stands on, the big enamel dish, the red count badge and the soft shadow under everything on the table.
The table is one level top seen from a little above: all its lines run away to one point, (VX, VY).
Drawn in the game's own cartoon style: ink outline, fat highlights, saturated colours.
Usage: python3 Tools/art/gen_counter.py"""
import math, os, random
from playwright.sync_api import sync_playwright
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art", "Kit"))
B=160; W=844+2*B; TOP=178; H=212
INK='#3a1a0c'; VX,VY=422,-330
F=361      # the table's front edge; every width below is measured there
DEFS="""<linearGradient id="teal" x2="0" y2="1"><stop offset="0" stop-color="#178794"/><stop offset="1" stop-color="#2fbdbd"/></linearGradient>
<linearGradient id="gold" x2="0" y2="1"><stop offset="0" stop-color="#ffe58a"/><stop offset=".45" stop-color="#ffc02e"/><stop offset="1" stop-color="#e07c12"/></linearGradient>
<linearGradient id="wood" x2="0" y2="1"><stop offset="0" stop-color="#e2a154"/><stop offset="1" stop-color="#f6bf74"/></linearGradient>
<linearGradient id="dwood" x2="0" y2="1"><stop offset="0" stop-color="#a65a24"/><stop offset="1" stop-color="#c97632"/></linearGradient>
<linearGradient id="hob" x2="0" y2="1"><stop offset="0" stop-color="#2d3044"/><stop offset="1" stop-color="#4a4f69"/></linearGradient>
<linearGradient id="well" x2="0" y2="1"><stop offset="0" stop-color="#5f7185"/><stop offset=".25" stop-color="#93a5b8"/><stop offset="1" stop-color="#b9c8d6"/></linearGradient>"""
def X(xf,y): return VX+(xf-VX)*(y-VY)/(F-VY)
def quad(xl,xr,y0,y1,r=7):
    """A rounded piece of the table between two lines that run away from the player."""
    P=[(X(xl,y0),y0),(X(xr,y0),y0),(X(xr,y1),y1),(X(xl,y1),y1)]; o=''
    for i in range(4):
        p,q,n=P[i-1],P[i],P[(i+1)%4]; u=lambda m,t:(m[0]+(t[0]-m[0])*r/max(1e-6,math.dist(m,t)),m[1]+(t[1]-m[1])*r/max(1e-6,math.dist(m,t)))
        s1,s2=u(q,p),u(q,n); o+=f'{"L" if i else "M"}{s1[0]:.1f} {s1[1]:.1f}Q{q[0]:.1f} {q[1]:.1f} {s2[0]:.1f} {s2[1]:.1f}'
    return o+'Z'
def panel(xl,xr,y0,y1,fill,kind,r,sw,thick=0):
    d=quad(xl,xr,y0,y1,r); o=''
    if thick: o+=f'<path d="{d}" transform="translate(0 {thick+4})" fill="#04283a" opacity=".3"/><path d="{d}" transform="translate(0 {thick})" fill="#8a4818" stroke="{INK}" stroke-width="{sw}"/>'
    o+=f'<path d="{d}" fill="{fill}" stroke="{INK}" stroke-width="{sw}"/><clipPath id="c{kind}"><path d="{d}"/></clipPath><g clip-path="url(#c{kind})">'
    if kind=='tile':
        for k in range(-40,60):
            x=VX+k*30; o+=f'<path d="M{X(x,y0):.1f} {y0}L{X(x,y1):.1f} {y1}" stroke="#fff" stroke-width="1.1" opacity=".16"/>'
        y=y0; h=11
        while y<y1: o+=f'<path d="M-200 {y:.1f}H1100" stroke="#fff" stroke-width="1.1" opacity=".16"/>'; y+=h; h*=1.17
    if kind=='wood':
        q=random.Random(int(xl)); n=max(2,round((xr-xl)/26))
        for k in range(1,n):
            x=xl+(xr-xl)*k/n; o+=f'<path d="M{X(x,y0):.1f} {y0}L{X(x,y1):.1f} {y1}" stroke="#8a4818" stroke-width="1.5" opacity=".5"/>'
        for k in range(n*3):
            x=q.uniform(xl,xr); a=q.uniform(y0,y1-20); b=a+q.uniform(12,34); o+=f'<path d="M{X(x,a):.1f} {a:.1f}Q{X(x+3,(a+b)/2):.1f} {(a+b)/2:.1f} {X(x,b):.1f} {b:.1f}" stroke="#8a4818" stroke-width="1.1" fill="none" opacity=".35" stroke-linecap="round"/>'
    if kind=='well': o+=f'<path d="{d}" transform="translate(0 9)" fill="#fff" opacity=".28"/><path d="{d}" fill="none" stroke="#26384a" stroke-width="13" opacity=".28"/>'
    if kind=='hob': o+=f'<path d="{d}" fill="none" stroke="#8d94b3" stroke-width="7" opacity=".55"/>'
    return o+f'<path d="{d}" transform="translate(0 2.400)" fill="none" stroke="#fff" stroke-width="2" opacity=".4"/></g><path d="{d}" fill="none" stroke="{INK}" stroke-width="{sw}"/>'
L=-B-9; WW=W+18
o=f'<rect x="{L}" y="190" width="{WW}" height="200" fill="url(#teal)"/>'+panel(-400,1300,191,F,'url(#teal)','tile',0,0)
o+=f'<rect x="{L}" y="180" width="{WW}" height="10" fill="url(#gold)" stroke="{INK}" stroke-width="2.200"/><rect x="{L}" y="182.200" width="{WW}" height="1.900" fill="#fff" opacity=".55"/><rect x="{L}" y="191" width="{WW}" height="4" fill="#04283a" opacity=".3"/>'
o+=panel(352,648,196,282,'url(#wood)','wood',9,2.6,5)      # the board under the plates
o+=panel(306,652,297,352,'url(#well)','well',9,2.6)        # the steel tray: lettuce and tomatoes, falafel and fries
o+=panel(664,894,193,354,'url(#hob)','hob',10,2.8)         # the gas hob
o+=f'<rect x="{L}" y="{F}" width="{WW}" height="40" fill="#9f2418"/><rect x="{L}" y="{F}" width="{WW}" height="7" fill="url(#gold)" stroke="{INK}" stroke-width="2.200"/><rect x="{L}" y="{F+2}" width="{WW}" height="2" fill="#fff" opacity=".45"/>'
svg=f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" viewBox="{-B} {TOP} {W} {H}"><defs>{DEFS}</defs>{o}</svg>'
def stool(x=127,y=350,low=524):
    """A small backless wooden stool. Its legs go on down past the bottom of the picture, for tablets."""
    at=lambda a,b,yy: a+(b-a)*(yy-y-8)/(402-y-8)
    leg=lambda a,b,w,f: f'<path d="M{x+a-w} {y+8}L{x+a+w} {y+8}L{x+at(a,b,low):.1f} {low}h{-w*2:.1f}Z" fill="{f}" stroke="{INK}" stroke-width="2.200" stroke-linejoin="round"/>'.replace(f'L{x+at(a,b,low):.1f} ',f'L{x+at(a,b,low)+w:.1f} ')
    bar=lambda yy,h: (lambda e: f'<rect x="{x-e:.1f}" y="{yy}" width="{2*e:.1f}" height="{h}" rx="3" fill="#a85f28" stroke="{INK}" stroke-width="2"/><rect x="{x-e+5:.1f}" y="{yy+1.6}" width="{2*e-10:.1f}" height="1.500" fill="#ffd9a0" opacity=".55"/>')(at(45,52,yy)-1)
    s=leg(-26,-30,4.6,'#7d3f17')+leg(26,30,4.6,'#7d3f17')+bar(378,7)+bar(462,8)+leg(-45,-52,6,'url(#dwood)')+leg(45,52,6,'url(#dwood)')
    s+=f'<path d="M{x-48.5} 366L{x+at(-45,-52,low)-3.5:.1f} {low}M{x+42.5} 366L{x+at(45,52,low)-3.5:.1f} {low}" stroke="#ffd9a0" stroke-width="1.600" opacity=".55"/>'
    s+=f'<path d="M{x-60} {y}v9a60 13 0 0 0 120 0v-9z" fill="#a4591f" stroke="{INK}" stroke-width="2.400"/><path d="M{x-57} {y+6}a58 13 0 0 0 114 0" fill="none" stroke="#e9a85c" stroke-width="1.600" opacity=".7"/>'
    s+=f'<ellipse cx="{x}" cy="{y}" rx="60" ry="13" fill="url(#wood)" stroke="{INK}" stroke-width="2.400"/><path d="M{x-50} {y-3}q40-7 96-3M{x-54} {y+3}q50 6 106 1" fill="none" stroke="#a65a24" stroke-width="1.200" opacity=".6"/>'
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="160" height="188" viewBox="{x-80} 334 160 188"><defs>{DEFS}</defs>{s}</svg>'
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

BADGE='<svg xmlns="http://www.w3.org/2000/svg" width="112" height="116" viewBox="0 0 28 29"><circle cx="14" cy="15" r="13" fill="#3a1a0c"/><circle cx="14" cy="13.4" r="11.6" fill="#fff"/><circle cx="14" cy="13.4" r="9.7" fill="#f0402f"/><path d="M7.500 10Q10 5.500 15 5.400" fill="none" stroke="#fff" stroke-width="1.8" stroke-linecap="round" opacity=".7"/></svg>'
SHADE='<svg xmlns="http://www.w3.org/2000/svg" width="240" height="96" viewBox="0 0 120 48"><defs><radialGradient id="s"><stop offset=".35" stop-color="#0b1c26" stop-opacity=".62"/><stop offset="1" stop-color="#0b1c26" stop-opacity="0"/></radialGradient></defs><ellipse cx="60" cy="24" rx="60" ry="24" fill="url(#s)"/></svg>'
with sync_playwright() as p:
    b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
    for name, art, w, h, k in (("counter", svg, W, H, 3), ("stool", stool(), 160, 188, 4), ("big_dish", DISH, 520, 262, 1), ("badge", BADGE, 112, 116, 1), ("shade", SHADE, 240, 96, 1)):
        g = b.new_page(viewport={"width": w, "height": h}, device_scale_factor=k)
        g.set_content(f'<body style="margin:0;background:transparent">{art}'); g.screenshot(path=os.path.join(OUT, name + ".png"), omit_background=True); g.close()
    b.close()
print("counter, stool, dish, badge, shade")
