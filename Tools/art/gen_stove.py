"""The gas stove of the cart: one burner for every pan, pot and kettle, its flames, and the pipe that feeds them all.
The burner is seen a little from above, as the pans are, so the fire goes round a pan: the far flames are drawn behind
it (stove_back_*), the near ones before it (stove_front_*), six frames each. Pictures: 100 x 72, the burner in the middle.
Usage: python3 Tools/art/gen_stove.py"""
import math, os, random
from playwright.sync_api import sync_playwright
INK='#2a1420'; Q=.56; Z=.83; pi=math.pi
defs=[]; seen=set()
def lg(id,stops,x1=0,y1=0,x2=1,y2=0,user=None):
    if id not in seen:
        seen.add(id); u=f'gradientUnits="userSpaceOnUse" x1="{user[0]}" y1="{user[1]}" x2="{user[2]}" y2="{user[3]}"' if user else f'x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}"'
        defs.append(f'<linearGradient id="{id}" {u}>'+''.join(f'<stop offset="{o}" stop-color="{c}"/>' for o,c in stops)+'</linearGradient>')
    return f'url(#{id})'
def rg(id,stops,cx=.4,cy=.3,r=.8):
    if id not in seen: seen.add(id); defs.append(f'<radialGradient id="{id}" cx="{cx}" cy="{cy}" r="{r}">'+''.join(f'<stop offset="{o}" stop-color="{c}"/>' for o,c in stops)+'</radialGradient>')
    return f'url(#{id})'
def E(cx,cy,rx,ry,fill,st=0,x=''): return f'<ellipse cx="{cx:.2f}" cy="{cy:.2f}" rx="{rx:.2f}" ry="{ry:.2f}" fill="{fill}"'+(f' stroke="{INK}" stroke-width="{st}"' if st else '')+f' {x}/>'
def P(d,fill='none',st=1.5,c=INK,x=''): return f'<path d="{d}" fill="{fill}" stroke="{c}" stroke-width="{st}" stroke-linecap="round" stroke-linejoin="round" {x}/>'
def ring(r,z,fill,st=0,x='',k=Q): return E(0,-z*Z,r,r*k,fill,st,x)
def body(prof,fill,st=2.6):
    """A turned shape as the sum of its rings: one ink outline round all of them, one shading across."""
    pts=[]
    for (r0,z0),(r1,z1) in zip(prof,prof[1:]):
        n=max(2,int(abs(z1-z0)*3+abs(r1-r0)*2)); pts+=[(r0+(r1-r0)*i/n,z0+(z1-z0)*i/n) for i in range(n)]
    pts.append(prof[-1]); return ''.join(ring(r,z,INK,0,f'stroke="{INK}" stroke-width="{st}"') for r,z in pts)+''.join(ring(r,z,fill) for r,z in pts)
def smooth(p,n=8):
    o=[]
    for i in range(len(p)-1):
        a,b,c,d=p[max(i-1,0)],p[i],p[i+1],p[min(i+2,len(p)-1)]
        for k in range(n):
            t=k/n; o.append(tuple(.5*(2*b[j]+(c[j]-a[j])*t+(2*a[j]-5*b[j]+4*c[j]-d[j])*t*t+(3*b[j]-a[j]-3*c[j]+d[j])*t**3) for j in(0,1)))
    return o+[p[-1]]
def arc(r,z,a0,a1,w,c,op=1,k=Q):
    p=[(r*math.cos(math.radians(a0+(a1-a0)*i/24)),-z*Z+r*k*math.sin(math.radians(a0+(a1-a0)*i/24))) for i in range(25)]
    return P('M'+'L'.join(f'{x:.2f} {y:.2f}' for x,y in p),'none',w,c,f'opacity="{op}"')
STAND=9
def g(x,y,s,k=1): return f'<g transform="translate({x} {y}) scale({k})">{s}</g>'
def up(s,z=STAND): return f'<g transform="translate(0 {-z*Z:.2f})">{s}</g>'
def metal(id,w,a='#6d6a76',b='#fdfdff',c='#bdbbc8',d='#8d8a98',e='#e9e8f0',f='#5e5b68'): return lg(id,[(0,a),(.2,b),(.42,c),(.66,d),(.84,e),(1,f)],user=(-w,0,w,0))
BR=lambda: lg('brass',[(0,'#ffeaa0'),(.45,'#f4b533'),(1,'#a8620f')],0,0,0,1)
R=40
def burner():
    o=E(0,3,R+4,(R+4)*Q,INK,0,'opacity=".22"')
    for s in(-1,1): o+=f'<rect x="{s*(R+2)-4:.1f}" y="-5.2" width="8" height="9" rx="2" fill="{BR()}" stroke="{INK}" stroke-width="1.4"/>'
    o+=ring(R,0,'#5b6079',2)+ring(R,1.6,lg('tr',[(0,'#4c5169'),(.25,'#a7aec6'),(.55,'#6c728c'),(1,'#3b3f55')]),1.4)+ring(R-5,1.2,'#25222f')+arc(R-2.4,1.6,185,250,1.3,'#fff',.6)
    o+=ring(23,1.6,BR(),1.3)+ring(23,4.4,'#e9a52e',1.2)
    for i in range(1,12): a=pi*i/12; o+=E(22.6*math.cos(a),-2.6+22.6*Q*math.sin(a),.8,1.1,INK)
    return o+ring(20,6.2,'#4b4a5e',1.3)+ring(13,6.6,'#6b6a82')
def grate(front):
    """The iron ring a pan stands on. The near half is drawn after the far flames."""
    c='#4a4d63'; o=''
    for a in ((35,90,145) if front else (215,270,325)):
        q=math.radians(a); x,y=math.cos(q),math.sin(q)*Q; p=f'M{(R-3)*x:.1f} {(R-3)*y:.1f}L{(R-5)*x:.1f} {(R-5)*y-STAND*Z:.1f}L{19*x:.1f} {19*y-STAND*Z:.1f}'
        o+=P(p,'none',5)+P(p,'none',2.5,c)+P(f'M{(R-6)*x:.1f} {(R-6)*y-STAND*Z-.7:.1f}L{22*x:.1f} {22*y-STAND*Z-.7:.1f}','none',.8,'#aab0c8')
    return o
def flames(front,fr,seed):
    rnd=random.Random(seed); n=24; it=[]
    for i in range(n):
        a=2*pi*(i+.5)/n; p,q=rnd.random()*6.28,rnd.random()*6.28; f=fr/6*2*pi
        if (math.sin(a)>0)!=front: continue
        br=31 if front else 28; bx,by=br*math.cos(a),-2.4+br*Q*math.sin(a); h=(15 if i%2 else 19)*(1 if front else 1.25)+1.8*math.sin(f+p); out=(5 if front else 9)+1.2*math.sin(f+q)
        tx,ty=bx+out*math.cos(a)+math.sin(f+q),by+out*Q*math.sin(a)*(1.15 if front else 1)-h*.72; w=3.6
        def drop(w,k,dy):
            ex,ey=bx+(tx-bx)*k,by+dy+(ty-by)*k; mx,my=bx+(ex-bx)*.4+math.cos(a)*2.2,by+dy+(ey-by-dy)*.45
            return f'M{bx-w:.1f} {by+dy:.1f}Q{mx-w*1.25:.1f} {my:.1f} {ex:.1f} {ey:.1f}Q{mx+w*1.25:.1f} {my:.1f} {bx+w:.1f} {by+dy:.1f}Q{bx:.1f} {by+dy+w*.7:.1f} {bx-w:.1f} {by+dy:.1f}Z'
        hot=i%3==0; col=lg('fh',[(0,'#ffb52e'),(.3,'#ff8f2e'),(.48,'#43b8ff'),(1,'#1a62ea')],0,0,0,1) if hot else lg('fc',[(0,'#8fe6ff'),(.5,'#349fff'),(1,'#1854de')],0,0,0,1)
        it.append((by,P(drop(w,1,0),col,1,'#0d3aa6')+P(drop(w*.5,.55,-.3),'#eafcff',0)))
    return ''.join(s for _,s in sorted(it))
W, H = 844, 390
OUT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art", "Kit"))
DEFS = f'''<defs>
<linearGradient id="tray" x2="1" y2="0"><stop offset="0" stop-color="#3b4056"/><stop offset=".22" stop-color="#8d95ae"/><stop offset=".5" stop-color="#5a6179"/><stop offset=".8" stop-color="#444a60"/><stop offset="1" stop-color="#2c3044"/></linearGradient>
<linearGradient id="brass" x2="1" y2="0"><stop offset="0" stop-color="#a8641a"/><stop offset=".3" stop-color="#ffe08a"/><stop offset=".62" stop-color="#e8a52e"/><stop offset="1" stop-color="#93520f"/></linearGradient>
<linearGradient id="pipe" x2="0" y2="1"><stop offset="0" stop-color="#ffe27a"/><stop offset=".32" stop-color="#fff3b8"/><stop offset=".5" stop-color="#f7b52c"/><stop offset="1" stop-color="#a85d10"/></linearGradient>
<radialGradient id="knob" cx=".38" cy=".32" r=".8"><stop offset="0" stop-color="#ff9a86"/><stop offset=".45" stop-color="#ee3f2c"/><stop offset="1" stop-color="#a51a14"/></radialGradient>
<linearGradient id="fo" x2="0" y2="1"><stop offset="0" stop-color="#ffb02e"/><stop offset=".26" stop-color="#ff8a2a"/><stop offset=".42" stop-color="#38b2ff"/><stop offset="1" stop-color="#1763ee"/></linearGradient>
<linearGradient id="fb" x2="0" y2="1"><stop offset="0" stop-color="#7fe0ff"/><stop offset=".5" stop-color="#2f9dff"/><stop offset="1" stop-color="#1552dc"/></linearGradient>
<linearGradient id="fi" x2="0" y2="1"><stop offset="0" stop-color="#fff6c8"/><stop offset=".5" stop-color="#e6fbff"/><stop offset="1" stop-color="#9be6ff"/></linearGradient>
<radialGradient id="glow"><stop offset="0" stop-color="#6fd0ff" stop-opacity=".75"/><stop offset=".6" stop-color="#3a9bff" stop-opacity=".25"/><stop offset="1" stop-color="#3a9bff" stop-opacity="0"/></radialGradient></defs>'''

def svg(body, w=W, h=H): return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">{DEFS}{body}</svg>'
def pipe():
    # one straight run; the ends go out of the picture on every phone. It is stretched sideways only.
    return svg(f'<rect x="-4" y="1.200" width="72" height="6.200" fill="url(#pipe)" stroke="{INK}" stroke-width="1.6"/><rect x="-4" y="2.700" width="72" height="1.100" fill="#fff" opacity=".7"/>', 64, 9)

def clamp():
    # the bracket that holds the pipe to the cart between two burners
    return svg(f'<rect x="1.500" y="1" width="7" height="10.500" rx="1.800" fill="#6b7190" stroke="{INK}" stroke-width="1.500"/><rect x="2.900" y="2.200" width="1.500" height="8" rx=".7" fill="#fff" opacity=".55"/><circle cx="6" cy="6.200" r="1" fill="{INK}"/>', 10, 12.5)

def pic(body): return f'<svg xmlns="http://www.w3.org/2000/svg" width="100" height="72" viewBox="-50 -36 100 72"><defs>{"".join(defs)}</defs>{body}</svg>'
if __name__ == "__main__":
    raw = {"stove_burner": burner() + grate(False) + grate(True)}
    for f in range(6): raw[f"stove_back_{f}"] = flames(False, f, 5); raw[f"stove_front_{f}"] = flames(True, f, 5)
    art = {k: (pic(v), 100, 72) for k, v in raw.items()}; art["stove_pipe"] = (pipe(), 64, 9); art["stove_clamp"] = (clamp(), 10, 12.5)
    with sync_playwright() as p:
        b = p.chromium.launch(executable_path="/usr/bin/google-chrome", args=["--no-sandbox"])
        for name, (s, w, h) in art.items():
            g_ = b.new_page(viewport={"width": math.ceil(w), "height": math.ceil(h)}, device_scale_factor=4)
            g_.set_content(f'<body style="margin:0;background:transparent">{s}'); g_.screenshot(path=os.path.join(OUT, name + ".png"), omit_background=True); g_.close()
        b.close()
