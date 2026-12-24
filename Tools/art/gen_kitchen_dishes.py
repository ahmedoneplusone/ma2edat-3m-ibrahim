"""Art for the layout with the two big dishes: the egg sandwiches and the heaps of fries and falafel, one picture per
portion, all put together from pictures the game already had. Usage: python3 Tools/art/gen_kitchen_dishes.py"""
import math, os, random
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
A = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art"))
load = lambda p: Image.open(os.path.join(A, p + ".png")).convert("RGBA")
def save(im, p): im.save(os.path.join(A, p + ".png")); print(p, im.size)

def curve(points, size, blur=1.2):
    """A closed Catmull-Rom curve, filled, as a soft mask."""
    n, out = len(points), []
    for i in range(n):
        a, b, c, d = (np.array(points[(i + k) % n], float) for k in (-1, 0, 1, 2))
        for t in np.linspace(0, 1, 12, endpoint=False):
            out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    m = Image.new("L", size, 0); ImageDraw.Draw(m).polygon(out, fill=255)
    return m.filter(ImageFilter.GaussianBlur(blur))

def shadowed(layer, dx, dy, blur, strength):
    a = ImageChops.offset(layer.getchannel("A"), dx, dy).filter(ImageFilter.GaussianBlur(blur)).point(lambda v: int(v * strength))
    s = Image.new("RGBA", layer.size, (58, 26, 8, 0)); s.putalpha(a); s.alpha_composite(layer); return s

# ---------------------------------------------------------------- the egg sandwiches
S = (1260, 660)
loaf = load("Sandwich/plate_loaf").resize(S, Image.LANCZOS)
POCKET = [(212, 512), (214, 440), (250, 372), (310, 312), (400, 246), (500, 192), (600, 152), (700, 120), (800, 106), (900, 100), (965, 128),
          (1015, 162), (1055, 196), (1050, 250), (1008, 318), (955, 378), (890, 422), (800, 458), (700, 496), (600, 524), (500, 530), (400, 518), (300, 514)]
pocket = curve(POCKET, S, 1.5)
pair = load("Food/half_egg").resize((724, 724), Image.LANCZOS)
EGG = [(210, 221), (300, 246), (368, 306), (414, 385), (434, 452), (428, 512), (400, 566), (350, 604), (288, 618), (216, 600), (150, 550), (102, 462), (80, 380), (86, 300), (112, 254), (160, 228)]
m = ImageChops.multiply(curve(EGG, pair.size, 1), pair.getchannel("A")); egg = pair.copy(); egg.putalpha(m); egg = egg.crop((74, 215, 440, 624))

def sandwich(tahini):
    fill = Image.new("RGBA", S)
    for x, y, h, r in ((925, 238, 285, -38), (735, 268, 305, -30), (535, 338, 305, -36), (345, 420, 260, -28)):
        e = egg.resize((round(egg.width * h / egg.height), h), Image.LANCZOS).rotate(r, Image.BICUBIC, expand=True)
        one = Image.new("RGBA", S); one.alpha_composite(e, (x - e.width // 2, y - e.height // 2)); fill.alpha_composite(shadowed(one, 8, 10, 9, .55))
    if tahini:
        # a ribbon across the eggs in the same cream as the tahini of the other sandwiches
        k, n = 2, 420; r = Image.new("L", (S[0] * k, S[1] * k), 0); d = ImageDraw.Draw(r); top = Image.new("L", r.size, 0); g = ImageDraw.Draw(top)
        for i in range(n):
            t = i / (n - 1); x = 262 + 735 * t; y = 455 - 205 * t - 22 * math.sin(t * math.pi) + 44 * math.sin(t * math.pi * 7.5); w = 17 + 3 * math.sin(i / 9)
            d.ellipse([(x - w) * k, (y - w) * k, (x + w) * k, (y + w) * k], fill=255); g.ellipse([(x - w * .5) * k, (y - w * .72) * k, (x + w * .5) * k, (y - w * .08) * k], fill=255)
        r, top = r.resize(S, Image.LANCZOS), top.resize(S, Image.LANCZOS).filter(ImageFilter.GaussianBlur(3))
        rib = Image.new("RGBA", S, (222, 178, 112, 255)); lit = Image.new("RGBA", S, (250, 226, 178, 255)); rib = Image.composite(lit, rib, top); rib.putalpha(r)
        fill.alpha_composite(shadowed(rib, 2, 7, 5, .6))
    out = loaf.copy(); fill.putalpha(ImageChops.multiply(fill.getchannel("A"), pocket)); out.alpha_composite(fill)
    # the pocket is darker under its upper lip, over whatever lies in it
    lip = ImageChops.subtract(pocket, ImageChops.offset(pocket, 10, 26)).filter(ImageFilter.GaussianBlur(11)); lip = ImageChops.multiply(lip, pocket).point(lambda v: int(v * .5))
    dark = Image.new("RGBA", S, (70, 30, 5, 0)); dark.putalpha(lip); out.alpha_composite(dark)
    return out.resize((630, 330), Image.LANCZOS)
plain, sauce = sandwich(False), sandwich(True)
save(plain, "Sandwich/plate_eggs"); save(plain, "Sandwich/ticket_eggs"); save(sauce, "Sandwich/plate_eggsA")
bottle = load("Sandwich/ticket_foulEggA").crop((0, 0, 60, 165)).resize((120, 330), Image.LANCZOS)
t = Image.new("RGBA", (630, 330)); t.alpha_composite(bottle, (0, 0)); s = plain.resize((500, 262), Image.LANCZOS); t.alpha_composite(s, (124, 38)); save(t, "Sandwich/ticket_eggsA")

# ---------------------------------------------------------------- heaps for the big dishes (over Web/plate, 520 wide)
def pieces(im, least=120):
    a = np.array(im)[..., 3] > 90; seen = np.zeros(a.shape, bool); out = []
    for y, x in np.argwhere(a):
        if seen[y, x]: continue
        st, pts = [(y, x)], []; seen[y, x] = True
        while st:
            cy, cx = st.pop(); pts.append((cy, cx))
            for ny, nx in ((cy + 1, cx), (cy - 1, cx), (cy, cx + 1), (cy, cx - 1)):
                if 0 <= ny < a.shape[0] and 0 <= nx < a.shape[1] and a[ny, nx] and not seen[ny, nx]: seen[ny, nx] = True; st.append((ny, nx))
        if len(pts) >= least: out.append(np.array(pts))
    return out
fr = load("Web/batch_friesr3"); sticks = []
for pts in pieces(fr):
    (y0, x0), (y1, x1) = pts.min(0), pts.max(0); c = fr.crop((x0 - 2, y0 - 2, x1 + 3, y1 + 3)); sticks.append(c)
print(len(sticks), "sticks", [s.size for s in sticks])
one = load("Web/batch_falafelr1"); px = np.array(one).astype(int); warm = (px[..., 0] > 130) & (px[..., 3] > 200); ys, xs = np.where(warm)
cx, cy, rad = (xs.min() + xs.max()) / 2, (ys.min() + ys.max()) / 2, (xs.max() - xs.min()) / 2; print("ball", cx, cy, rad)
cx, cy, rad = cx + 1, cy - 2, rad - 4
k = 4; bm = Image.new("L", (one.width * k, one.height * k), 0); ImageDraw.Draw(bm).ellipse([(cx - rad) * k, (cy - rad) * k, (cx + rad) * k, (cy + rad) * k], fill=255)
ball = one.copy(); ball.putalpha(bm.resize(one.size, Image.LANCZOS)); ball = ball.crop([round(v) for v in (cx - rad - 1, cy - rad - 1, cx + rad + 2, cy + rad + 2)]).resize((112, 112), Image.LANCZOS)
H = (520, 340)          # the plate's middle is at 260, 183 here; the mound may rise above its rim
def stamp(o, im, x, y, dark=.6):
    l = Image.new("RGBA", H); l.alpha_composite(im, (round(x - im.width / 2), round(y - im.height / 2))); o.alpha_composite(shadowed(l, 2, 6, 4, dark))
# golden: the pan's fries are lit for black oil and go brown on a white dish
px = np.array(sticks[0]).astype(float); v = px[..., :3].mean(2, keepdims=True) / 255; golden = np.clip(px[..., :3] * [1.12, 1.2, 1.05] + [14, 22, 12], 0, 255)
px[..., :3] = np.where(v < .28, px[..., :3], golden); bunch = Image.fromarray(px.astype("uint8"))
for n in range(1, 9):
    # a bunch is four fries; the mound grows from the plate's middle, never over its front rim or out of the picture
    rnd, o = random.Random(11), Image.new("RGBA", H); spots = []
    for i in range(3 + n * 2):
        t = i / 18; wide, up = 146 - 92 * t, 104 * t; a = i * 2.4; q = .35 + .65 * rnd.random()
        spots.append((260 + math.cos(a) * q * wide, 190 - up + math.sin(a) * q * (30 - 16 * t), rnd.choice((0, 180)) + rnd.uniform(-22, 22), rnd.uniform(1.25, 1.4)))
    for x, y, r, z in spots: stamp(o, bunch.resize((round(bunch.width * z), round(bunch.height * z)), Image.LANCZOS).rotate(r, Image.BICUBIC, expand=True), x, y, .42)
    save(o, f"Kit/heap_fries_{n}")
SPOT = [(205, 196), (318, 198), (120, 178), (398, 178), (262, 170), (190, 128), (330, 128), (262, 92)]
for n in range(1, 9):
    o = Image.new("RGBA", H); use = [(260, 184)] if n == 1 else SPOT[:n]
    for i, (x, y) in sorted(enumerate(use), key=lambda v: (v[0] >= 5, v[1][1])): stamp(o, ball.rotate((i * 47) % 50 - 25, Image.BICUBIC), x, y)
    save(o, f"Kit/heap_falafel_{n}")
