"""The ful and falafel sandwich, which took the place of ful and fries (Ahmed, 26 Dec 2026): Sandwich/plate_mix* and
ticket_mix*, all sixteen dressings. Put together from pictures the game already had: the open loaf, the ful, tomato and
lettuce of the old sandwich, and the falafel. The code key stays "mix", so saved progress carries over.
The old pictures are read from git (commit 7a60f8f), so this can run again. Usage: python3 Tools/art/gen_foul_falafel.py"""
import io, math, os, subprocess
import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..")); A = "Assets/_Game/Resources/Art/Sandwich/"
old = lambda n: Image.open(io.BytesIO(subprocess.run(["git", "-C", ROOT, "show", "7a60f8f:" + A + n + ".png"], capture_output=True, check=True).stdout)).convert("RGBA")
S = (1260, 660); big = lambda im: im.resize(S, Image.LANCZOS)
POCKET = [(212, 512), (214, 440), (250, 372), (310, 312), (400, 246), (500, 192), (600, 152), (700, 120), (800, 106), (900, 100), (965, 128),
          (1015, 162), (1055, 196), (1050, 250), (1008, 318), (955, 378), (890, 422), (800, 458), (700, 496), (600, 524), (500, 530), (400, 518), (300, 514)]
def curve(points, blur=1.5):
    n, out = len(points), []
    for i in range(n):
        a, b, c, d = (np.array(points[(i + k) % n], float) for k in (-1, 0, 1, 2))
        for t in np.linspace(0, 1, 12, endpoint=False): out.append(tuple(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    m = Image.new("L", S, 0); ImageDraw.Draw(m).polygon(out, fill=255); return m.filter(ImageFilter.GaussianBlur(blur))
def clip(im, m): im = im.copy(); im.putalpha(ImageChops.multiply(im.getchannel("A"), m)); return im
def shadowed(l, dx, dy, blur, k):
    s = Image.new("RGBA", S, (50, 20, 6, 0)); s.putalpha(ImageChops.offset(l.getchannel("A"), dx, dy).filter(ImageFilter.GaussianBlur(blur)).point(lambda v: int(v * k))); s.alpha_composite(l); return s
def at(im, x, y, size=None, turn=0):
    if size: im = im.resize((size, round(size * im.height / im.width)), Image.LANCZOS)
    if turn: im = im.rotate(turn, Image.BICUBIC, expand=True)
    l = Image.new("RGBA", S); l.alpha_composite(im, (round(x - im.width / 2), round(y - im.height / 2))); return l
pocket = curve(POCKET); loaf = big(old("plate_loaf")); mix = big(old("ticket_mix"))
# the ful of the old sandwich, its left half
FUL = [(165, 400), (225, 250), (330, 205), (450, 175), (555, 170), (612, 260), (622, 330), (640, 420), (648, 520), (540, 522), (400, 488), (260, 468)]
ful = clip(mix, curve(FUL, 3)); ful = ful.crop(ful.getbbox())
f = big(old("ticket_falafel")); ball = Image.new("L", S, 0); ImageDraw.Draw(ball).ellipse((472, 178, 808, 484), fill=255); ball = clip(f, ball.filter(ImageFilter.GaussianBlur(1.5))); ball = ball.crop(ball.getbbox())
def topping(with_it, without):
    n, w = big(old(with_it)), big(old(without)); d = np.abs(np.array(n).astype(int) - np.array(w).astype(int))[..., :3].max(2)
    m = Image.fromarray((d > 22).astype("uint8") * 255).filter(ImageFilter.MaxFilter(15)).filter(ImageFilter.MinFilter(15))      # closed, so no edge is eaten
    out = m.copy(); ImageDraw.floodfill(out, (0, 0), 128); m = out.point(lambda v: 0 if v == 128 else 255)
    m = m.filter(ImageFilter.MinFilter(5)).filter(ImageFilter.GaussianBlur(1.4)); l = clip(n, m); return l.crop(l.getbbox())
leaf, tomato = topping("ticket_mixL", "ticket_mix"), topping("plate_foulT", "plate_foul")
# one whole slice out of the pair, with a clean round skin of its own, so the two can lie apart
def slice_of(t, cx=149, cy=150, rx=131, ry=141, turn=-28, k=3):
    m = Image.new("L", (rx * 2 * k + 60, ry * 2 * k + 60), 0); ImageDraw.Draw(m).ellipse((30, 30, 30 + 2 * rx * k, 30 + 2 * ry * k), fill=255)
    m = m.rotate(turn, Image.BICUBIC, expand=True); m = m.resize((round(m.width / k), round(m.height / k)), Image.LANCZOS)
    full = Image.new("RGBA", t.size, (226, 44, 22, 255)); full.alpha_composite(t); out = Image.new("RGBA", m.size, (214, 30, 16, 255)); out.paste(full, (round(m.width / 2 - cx), round(m.height / 2 - cy)))
    rim = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(13))).filter(ImageFilter.GaussianBlur(1)); red = Image.new("RGBA", m.size, (206, 26, 14, 255)); out = Image.composite(red, out, rim); out.putalpha(m); return out.crop(out.getbbox())
round_slice = slice_of(tomato)
# a fresher, greener falafel, so it stands out from the brown ful
q = np.array(ball).astype(float); fried = q[..., :3] * 1.10 + 4; light = q[..., :3].mean(2, keepdims=True); q[..., :3] = np.clip((q[..., :3] * .72 + light * np.array([.86, 1.02, .42]) * .28) * np.array([.98, 1.13, .80]) * 1.10 + 4, 0, 255); q[..., :3] = np.clip((fried * .22 + q[..., :3] * .78) * np.array([.89, 1.0, .90]), 0, 255)      # clearly greener (Ahmed asked twice), still fried and not raw
ball = Image.fromarray(q.astype("uint8"), "RGBA")
def ribbon(dy, colour, light):
    k = 2; r = Image.new("L", (S[0] * k, S[1] * k), 0); d = ImageDraw.Draw(r); hi = Image.new("L", r.size, 0); g = ImageDraw.Draw(hi)
    for i in range(500):
        t = i / 499; x = 330 + 610 * t; y = 430 - 180 * t + dy + 34 * math.sin(t * math.pi * 7.5); w = 17
        d.ellipse([(x - w) * k, (y - w) * k, (x + w) * k, (y + w) * k], fill=255); g.ellipse([(x - 8) * k, (y - 12) * k, (x + 8) * k, (y - 1) * k], fill=255)
    rim = r.resize(S, Image.LANCZOS).filter(ImageFilter.MaxFilter(7)); edge = Image.new("RGBA", S, (96, 18, 6, 255)); edge.putalpha(rim)
    base = Image.composite(Image.new("RGBA", S, light), Image.new("RGBA", S, colour), hi.resize(S, Image.LANCZOS).filter(ImageFilter.GaussianBlur(3))); base.putalpha(r.resize(S, Image.LANCZOS)); edge.alpha_composite(base); return shadowed(edge, 2, 7, 5, .55)
def sandwich(dress):
    fill = Image.new("RGBA", S); fill.alpha_composite(at(ful, 455, 372, 520, 9))
    for x, y, w, r in ((925, 236, 280, 25), (715, 312, 318, -8)): fill.alpha_composite(shadowed(at(ball, x, y, w, r), -3, 12, 10, .6))
    if "L" in dress: fill.alpha_composite(shadowed(at(leaf, 620, 350 if "T" not in dress else 322, 540, 12), 2, 9, 7, .55))
    if "T" in dress:      # two slices together on the line between the ful and the falafel, a little to the falafel's side
        for x, y, w, turn in ((704, 338, 172, -40), (612, 366, 186, 12)): fill.alpha_composite(shadowed(at(round_slice, x, y, w, turn), 2, 9, 7, .55))
    if "H" in dress: fill.alpha_composite(ribbon(24 if "A" in dress else 0, (238, 30, 16, 255), (255, 122, 92, 255)))
    if "A" in dress: fill.alpha_composite(ribbon(-14 if "H" in dress else 0, (240, 214, 160, 255), (255, 242, 206, 255)))
    out = loaf.copy(); out.alpha_composite(clip(fill, pocket))
    lip = ImageChops.subtract(pocket, ImageChops.offset(pocket, 10, 26)).filter(ImageFilter.GaussianBlur(11)); lip = ImageChops.multiply(lip, pocket).point(lambda v: int(v * .5))
    dark = Image.new("RGBA", S, (70, 30, 5, 0)); dark.putalpha(lip); out.alpha_composite(dark); return out
if __name__ == "__main__":
    out = lambda im, n: im.save(os.path.join(ROOT, A, n + ".png"))
    for d in ("", "A", "H", "AH", "L", "T", "LT", "AL", "AT", "HL", "HT", "AHL", "AHT", "ALT", "HLT", "AHLT"):
        s = sandwich(d).resize((630, 330), Image.LANCZOS); out(s, "plate_mix" + d)
        if "A" in d or "H" in d:
            t = Image.new("RGBA", (630, 330)); o = old("ticket_mix" + d); t.alpha_composite(o.crop((0, 0, 60, 165)).resize((120, 330), Image.LANCZOS), (0, 0)); t.alpha_composite(s.resize((512, 268), Image.LANCZOS), (118, 34)); s = t
        out(s, "ticket_mix" + d)
