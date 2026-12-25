"""A boiled egg on a prep plate (Food/plate_egg): two halves lying on the metal, not a flat picture on top of it.
Each half has the thickness of its white, a soft shadow and a faint reflection on the plate, and there is parsley and
a pinch of cumin. Drawn over Web/plate as it stands in the kitchen: 5 px to a design unit, 96 x 47 units.
Usage: python3 Tools/art/gen_egg_plate.py"""
import math, os, random
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
A = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art"))
load = lambda p: Image.open(os.path.join(A, p + ".png")).convert("RGBA")
K = 3; S = (480 * K, 235 * K)
pair = load("Food/half_egg").resize((362 * 4, 362 * 4), Image.LANCZOS)

def mask(points, size, blur=2):
    n, out = len(points), []
    for i in range(n):
        a, b, c, d = (np.array(points[(i + k) % n], float) for k in (-1, 0, 1, 2))
        for t in np.linspace(0, 1, 14, endpoint=False):
            out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    m = Image.new("L", size, 0); ImageDraw.Draw(m).polygon(out, fill=255); return m.filter(ImageFilter.GaussianBlur(blur))

# the yolk of the front egg, taken out of the picture the game already has
YOLK = [(282, 640), (330, 598), (420, 584), (520, 606), (606, 662), (676, 748), (742, 850), (762, 930), (736, 990), (660, 1012), (560, 1006), (460, 968), (372, 900), (308, 806), (278, 712)]
px = np.array(pair).astype(int); warm = Image.fromarray(((px[..., 0] - px[..., 2] > 105) * 255).astype("uint8")).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(13)).filter(ImageFilter.GaussianBlur(2))
ym = ImageChops.multiply(mask(YOLK, pair.size, 2), warm); yolk = pair.copy(); yolk.putalpha(ym); yolk = yolk.crop(ym.getbbox())

def egg_shape(cx, cy, a, b, tilt, grow=0, n=96):
    """An egg lying down, thick end first, seen from above and in front."""
    out = []
    for i in range(n):
        t = i / n * 2 * math.pi; x = math.cos(t); y = math.sin(t) * (1 - .17 * x)
        x, y = x * (a + grow), y * (b + grow); c, s = math.cos(tilt), math.sin(tilt)
        out.append((cx + x * c - y * s, cy + x * s + y * c))
    return out
def poly(points, blur=1.2):
    m = Image.new("L", S, 0); ImageDraw.Draw(m).polygon(points, fill=255); return m.filter(ImageFilter.GaussianBlur(blur))
def paint(color, m, k=1.0):
    im = Image.new("RGBA", S, color + (0,)); im.putalpha(m.point(lambda v: int(v * k)) if k != 1 else m); return im
def ramp(top, bottom, y0, y1):
    t = np.clip((np.arange(S[1]) - y0) / (y1 - y0), 0, 1)[:, None]; row = np.array(top) * (1 - t) + np.array(bottom) * t
    return Image.fromarray(np.repeat(row[:, None, :], S[0], 1).astype("uint8"), "RGB")

out = Image.new("RGBA", S)
def half(cx, cy, a, b, tilt, flip):
    global out
    cx, cy, a, b = cx * K, cy * K, a * K, b * K; deep = 21 * K
    face = egg_shape(cx, cy, a, b, tilt); base = egg_shape(cx, cy + deep, a * .8, b * .84, tilt)
    # the body: the hull between the cut face and what it lies on
    body = Image.new("L", S, 0); d = ImageDraw.Draw(body)
    for i in range(24):
        t = i / 23; k = 1 - .2 * t ** 2.2; d.polygon(egg_shape(cx, cy + deep * t, a * k, b * (1 - .16 * t ** 2.2), tilt), fill=255)
    body = body.filter(ImageFilter.GaussianBlur(1.4)); edge = body.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(1))
    # shadow on the metal and, under it, the egg's own reflection
    sh = poly(egg_shape(cx + 5 * K, cy + deep + 7 * K, a * .98, b * .72, tilt), 8 * K); out.alpha_composite(paint((22, 20, 40), sh, .62))
    tight = poly(egg_shape(cx, cy + deep + 3 * K, a * .84, b * .82, tilt), 2.2 * K); out.alpha_composite(paint((18, 14, 32), tight, .6))
    mir = poly(egg_shape(cx, cy + deep + 15 * K, a * .6, b * .42, tilt), 4 * K); out.alpha_composite(paint((255, 246, 224), mir, .3))
    out.alpha_composite(paint((92, 62, 40), edge, .95))
    side = ramp((250, 246, 236), (176, 160, 146), cy, cy + deep + b).convert("RGBA"); side.putalpha(body); out.alpha_composite(side)
    rim = ImageChops.subtract(body, ImageChops.offset(body, 0, -5 * K)).filter(ImageFilter.GaussianBlur(2 * K)); out.alpha_composite(paint((196, 214, 236), ImageChops.multiply(rim, body), .55))
    # the cut face: white, a little warm near the yolk, a bright lip along its far edge
    fm = poly(face); f = ramp((255, 255, 253), (238, 234, 226), cy - b, cy + b).convert("RGBA"); f.putalpha(fm); out.alpha_composite(f)
    lip = ImageChops.subtract(fm, ImageChops.offset(fm, 0, 3 * K)); out.alpha_composite(paint((255, 255, 255), lip.filter(ImageFilter.GaussianBlur(1.5)), .95))
    low = ImageChops.subtract(fm, ImageChops.offset(fm, 0, -3 * K)); out.alpha_composite(paint((198, 184, 172), low.filter(ImageFilter.GaussianBlur(2.2)), .75))
    # the yolk, nearer the thick end, sunk a hair into the white
    sx = 1 if not flip else -1; yx, yy = cx + math.cos(tilt) * a * .06, cy + math.sin(tilt) * a * .06; yw, yh = a * 1.24, b * 1.3
    # its crumb, drawn larger than the yolk and cut to a round one
    y = yolk.transpose(Image.FLIP_LEFT_RIGHT) if flip else yolk
    y = y.rotate(34 * sx, Image.BICUBIC, expand=True); y = y.crop(y.getchannel("A").getbbox()).resize((round(yw * 1.5), round(yh * 1.5)), Image.LANCZOS).rotate(-math.degrees(tilt), Image.BICUBIC, expand=True)
    layer = Image.new("RGBA", S); layer.alpha_composite(y, (round(yx - y.width / 2), round(yy - y.height / 2)))
    layer.putalpha(ImageChops.multiply(layer.getchannel("A"), poly(egg_shape(yx, yy, yw / 2, yh / 2, tilt), 2))); a_ = layer.getchannel("A")
    out.alpha_composite(paint((214, 150, 60), a_.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(2.5)), .5)); out.alpha_composite(layer)
    dome = ImageChops.subtract(a_, ImageChops.offset(a_, 5 * K, 5 * K)).filter(ImageFilter.GaussianBlur(3 * K)); out.alpha_composite(paint((255, 250, 190), ImageChops.multiply(dome, a_), .8))
    foot = ImageChops.subtract(a_, ImageChops.offset(a_, -5 * K, -5 * K)).filter(ImageFilter.GaussianBlur(3 * K)); out.alpha_composite(paint((190, 88, 8), ImageChops.multiply(foot, a_), .6))
    # a shine on the wet white
    g = poly(egg_shape(cx - a * .55 * (1 if not flip else -1), cy - b * .52, a * .17, b * .1, tilt - .5 * sx), 2.4); out.alpha_composite(paint((255, 255, 255), g, .95))
    return fm

taam = load("Food/dish_taameya").resize((484 * 3, 305 * 3), Image.LANCZOS)
def leaf(box, x, y, w, turn):
    """A parsley leaf cut out of the falafel sandwich's picture by its green."""
    global out
    c = taam.crop(box); p = np.array(c).astype(int); green = (p[..., 1] > p[..., 0] + 14) & (p[..., 1] > p[..., 2] + 14) | (p[..., :3].sum(2) < 200) & (p[..., 1] >= p[..., 0])
    m = Image.fromarray((green * 255).astype("uint8")).filter(ImageFilter.MedianFilter(5))
    seed = Image.new("L", m.size); q = np.array(m) > 0; lab = np.zeros(q.shape, bool); st = [(q.shape[0] // 2, q.shape[1] // 2)]
    while st:
        i, j = st.pop()
        if 0 <= i < q.shape[0] and 0 <= j < q.shape[1] and q[i, j] and not lab[i, j]: lab[i, j] = True; st += [(i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)]
    c.putalpha(Image.fromarray((lab * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(1.2)))
    c = c.crop(c.getchannel("A").getbbox()); h = round(c.height * w * K / c.width); c = c.resize((w * K, h), Image.LANCZOS).rotate(turn, Image.BICUBIC, expand=True)
    one = Image.new("RGBA", S); one.alpha_composite(c, (round(x * K - c.width / 2), round(y * K - c.height / 2)))
    out.alpha_composite(paint((18, 14, 32), ImageChops.offset(one.getchannel("A"), 2 * K, 4 * K).filter(ImageFilter.GaussianBlur(2.5 * K)), .55)); out.alpha_composite(one)
L1, L2 = (505, 325, 655, 475), (250, 640, 400, 800)
leaf(L2, 268, 76, 54, -70); leaf(L1, 232, 70, 66, 8)
half(151, 110, 90, 55, math.radians(-8), False); half(331, 112, 90, 55, math.radians(180 + 8), True)
leaf(L2, 242, 168, 44, 24)
# cumin over the eggs and a little on the plate
rnd = random.Random(4); dust = Image.new("RGBA", S); d = ImageDraw.Draw(dust)
for cx, cy in ((151, 108), (331, 110)):
    for i in range(34):
        x, y = cx + rnd.gauss(0, 21), cy + rnd.gauss(0, 10); r = rnd.uniform(.8, 1.7); d.ellipse([(x - r) * K, (y - r * .75) * K, (x + r) * K, (y + r * .75) * K], fill=rnd.choice([(150, 84, 26, 210), (120, 62, 16, 210), (178, 92, 34, 200)]))
out.alpha_composite(dust.filter(ImageFilter.GaussianBlur(.8)))
out = out.resize((480, 235), Image.LANCZOS); out.save(os.path.join(A, "Food/plate_egg.png")); print("Food/plate_egg", out.getchannel("A").getbbox())
