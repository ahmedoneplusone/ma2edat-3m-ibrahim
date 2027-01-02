"""The sauce squeezed over a sandwich: a cream line for tahini, a red one for shatta, each in a lane of its own, so what is
already on a sandwich shows before it is served (Ahmed, 2 Jan 2027: the change was not clear at all). Until then tahini was a
thin layer at the bread's lower edge, in the bread's own colour.
Also the yellow light around the bottle that was tapped (Kit/bottle_glow) and the ring its place on the table keeps until it is
back (Kit/bottle_place), in the yellow that the chosen plate has.
Writes every Sandwich/plate_* that has a sauce (A tahini, H shatta) and the bare lines, plate_line*, that the game draws while
the bottle moves over the sandwich (GameSauce.cs): same canvas, so they fall on the same spot. The sandwiches themselves are
read from git (commit 8407ef0), so this can run again. Usage: python3 Tools/art/gen_sauces.py"""
import io, math, os, subprocess, sys
from multiprocessing import Pool
import numpy as np
from PIL import Image, ImageChops, ImageFilter
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); ART = "Assets/_Game/Resources/Art/"; A = ART + "Sandwich/"
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, ART)
S = (768, 402); K = 2                                       # drawn at twice the size; the game takes them in at 512

def old(name):
    raw = subprocess.run(["git", "-C", ROOT, "show", "8407ef0:" + A + name + ".png"], capture_output=True, check=True).stdout
    if raw[:7] == b"version": raw = subprocess.run(["git", "-C", ROOT, "lfs", "smudge"], input=raw, capture_output=True, check=True).stdout
    return Image.open(io.BytesIO(raw)).convert("RGBA").resize(S, Image.LANCZOS)

# where the line runs, in parts of the picture: its middle, its length and slope, the swing of the zigzag, half its thickness
# and how far the two lanes lie from the middle. The ful and egg sandwich is drawn smaller in its picture.
LINES = {"": dict(x=.520, y=.480, length=.575, slope=-21, swing=.040, half=.0165, lane=.058, waves=4.5),
         "Egg": dict(x=.505, y=.560, length=.325, slope=-22, swing=.029, half=.0125, lane=.041, waves=3.5)}
# body, shaded edge, outline, shine
COLOURS = {"A": ((253, 236, 197), (224, 184, 118), (92, 52, 16), (255, 255, 255)),
           "H": ((240, 32, 16), (176, 12, 6), (74, 6, 2), (255, 176, 150))}

def line(sauce, shape):
    p = LINES[shape]; w, h = S[0] * K, S[1] * K; a = math.radians(p["slope"]); along = np.array([math.cos(a), math.sin(a)]); across = np.array([-math.sin(a), math.cos(a)])
    mid = np.array([p["x"] * w, p["y"] * h]); t = np.linspace(0, 1, 420); bow = np.sin(t * math.pi)      # the bread opens like an eye: narrow at both ends
    lane = (-1 if sauce == "A" else 1) * p["lane"] * w * (.58 + .42 * bow)
    swing = np.sin(t * math.pi * 2 * p["waves"] + (0 if sauce == "A" else math.pi)) * p["swing"] * w * (.5 + .5 * bow)
    pts = mid + np.outer((t - .5) * p["length"] * w, along) + np.outer(lane + swing, across)
    r = p["half"] * w * (1 + .10 * np.sin(t * 37)); r[:14] *= np.linspace(1.35, 1, 14); r[-22:] *= np.linspace(1, .55, 22)      # a blob where it starts, thin where it stops
    yy, xx = np.mgrid[0:h, 0:w]; near = np.full((h, w), 1e9); nx = np.zeros((h, w)); ny = np.zeros((h, w))
    for (x, y), q in zip(pts, r):
        m = int(q * 2.4) + 2; x0, x1, y0, y1 = max(0, int(x) - m), min(w, int(x) + m), max(0, int(y) - m), min(h, int(y) + m)
        dx, dy = (xx[y0:y1, x0:x1] - x) / q, (yy[y0:y1, x0:x1] - y) / q; d = np.hypot(dx, dy); s = near[y0:y1, x0:x1]; take = d < s
        s[take] = d[take]; nx[y0:y1, x0:x1][take] = dx[take]; ny[y0:y1, x0:x1][take] = dy[take]
    body, edge, rim, shine = (np.array(c, float) for c in COLOURS[sauce]); rgb = np.zeros((h, w, 3)); q = np.clip(near, 0, 1)[..., None]
    rgb[:] = body; rgb += (edge - body) * np.clip((q - .45) / .55, 0, 1) ** 1.5 * np.clip(.35 + ny[..., None], 0, 1)
    gloss = np.clip(1 - np.hypot((nx + .18) / .5, (ny + .42) / .22), 0, 1)[..., None]; rgb += (shine - rgb) * np.clip(gloss * 1.9, 0, 1) * .85
    px = p["half"] * w; outline = .34                       # of the line's half thickness
    rgb = np.where(near[..., None] > 1, rim, rgb); alpha = np.clip((1 + outline - near) * px / 1.5, 0, 1)
    soft = np.clip((1 - near) * px / 1.5 + .5, 0, 1)[..., None]; inner = rgb.copy(); rgb = rim * (1 - soft) + np.where(near[..., None] > 1, rim, inner) * soft
    im = Image.fromarray(np.dstack([np.clip(rgb, 0, 255), alpha * 255]).astype("uint8"), "RGBA")
    # a soft shadow on the filling lifts the line off it
    sh = Image.new("RGBA", im.size, (40, 14, 4, 0)); sh.putalpha(ImageChops.offset(im.getchannel("A"), 0, int(px * .55)).filter(ImageFilter.GaussianBlur(px * .35)).point(lambda v: int(v * .5))); sh.alpha_composite(im)
    return sh.resize(S, Image.LANCZOS)

YELLOW, DARK = (255, 219, 0), (90, 52, 0)

def glow():
    """The bottle's own outline, both bottles being the same shape, grown into a yellow band and a soft light. At 6 pixels a design
    unit for a bottle picture 78 units tall, with 14 units of room on every side."""
    u = 6; b = Image.open(os.path.join(ROOT, ART, "Web/tahini_art.png")).convert("RGBA").getchannel("A").resize((39 * u, 78 * u), Image.LANCZOS)
    a = Image.new("L", ((39 + 28) * u, (78 + 28) * u)); a.paste(b.point(lambda v: 255 if v > 90 else 0), (14 * u, 14 * u))
    band = a.filter(ImageFilter.GaussianBlur(1.9 * u)).point(lambda v: min(255, max(0, (v - 26) * 14))); rim = a.filter(ImageFilter.GaussianBlur(2.5 * u)).point(lambda v: min(255, max(0, (v - 22) * 14)))
    halo = a.filter(ImageFilter.MaxFilter(6 * u + 1)).filter(ImageFilter.GaussianBlur(3.4 * u)).point(lambda v: int(v * .85))
    out = Image.new("RGBA", a.size, (255, 236, 120, 0)); out.putalpha(halo)
    for m, c in ((rim, DARK), (band, YELLOW)): l = Image.new("RGBA", a.size, c + (0,)); l.putalpha(m); out.alpha_composite(l)
    return out

def place():
    """A ring on the table, 34 by 15 units, with its light: at 8 pixels a unit, 8 units of room around it."""
    u = 8; w, h = (34 + 16) * u, (15 + 16) * u; yy, xx = np.mgrid[0:h, 0:w]; x, y = (xx - w / 2 + .5) / u, (yy - h / 2 + .5) / u
    def inside(rx, ry, soft=.16):      # 1 inside the ellipse, 0 outside, by its distance in units
        d = np.hypot(x / rx, y / ry); g = np.hypot(x / rx ** 2, y / ry ** 2) / np.maximum(d, 1e-6); return np.clip(.5 - (d - 1) / np.maximum(g, 1e-6) / soft, 0, 1)
    d = np.hypot(x / 16, y / 6.6); far = (d - 1) / np.maximum(np.hypot(x / 16 ** 2, y / 6.6 ** 2) / np.maximum(d, 1e-6), 1e-6); light = np.exp(-(far / 3.1) ** 2) * .8
    dark = inside(17.9, 8.4) - inside(13.9, 4.9); band = inside(17.0, 7.5) - inside(14.8, 5.7)
    rgb = np.empty((h, w, 3)); rgb[:] = (255, 236, 120); al = light[..., None]
    for m, c in ((dark, DARK), (band, YELLOW)): m = np.clip(m, 0, 1)[..., None]; na = m + al * (1 - m); rgb = np.where(na > 0, (np.array(c) * m + rgb * al * (1 - m)) / np.maximum(na, 1e-6), rgb); al = na
    return Image.fromarray(np.dstack([rgb, al * 255]).astype("uint8"), "RGBA")

def dressed(job):
    food, sauce, veg, lines = job
    # mix and eggs had a zigzag of their own: they start again from the sandwich without it
    im = old(f"plate_{food}{'' if food in ('mix', 'eggs') else sauce}{veg}")
    for s in sauce: im.alpha_composite(lines[s, "Egg" if food == "foulEgg" else ""])
    im.save(os.path.join(OUT, "Sandwich", f"plate_{food}{sauce}{veg}.png"), optimize=True)

if __name__ == "__main__":
    for d in ("Sandwich", "Kit"): os.makedirs(os.path.join(OUT, d), exist_ok=True)
    glow().save(os.path.join(OUT, "Kit", "bottle_glow.png"), optimize=True); place().save(os.path.join(OUT, "Kit", "bottle_place.png"), optimize=True)
    lines = {(s, k): line(s, k) for s in "AH" for k in LINES}
    for (s, k), im in lines.items(): im.save(os.path.join(OUT, "Sandwich", f"plate_line{s}{k}.png"), optimize=True)
    jobs = [(food, sauce, veg, lines) for food in ("foul", "fries", "falafel", "mix", "foulEgg", "eggs") for sauce in ("A", "H", "AH")
            if not (food == "eggs" and "H" in sauce)        # an egg sandwich comes plain or with tahini
            for veg in (("",) if "gg" in food else ("", "L", "T", "LT"))]
    with Pool() as pool: pool.map(dressed, jobs)
