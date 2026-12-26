"""The third big dish: 1 to 8 boiled eggs, one picture per count (Kit/heap_egg_<n>, 520 x 340, the dish's middle at 260, 183,
as the heaps of fries and falafel). The egg is the game's own raw egg (Web/rawEgg) with its brown taken out.
Usage: python3 Tools/art/gen_egg_heaps.py"""
import os
import numpy as np
from PIL import Image, ImageFilter
A = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "_Game", "Resources", "Art"))
r = Image.open(os.path.join(A, "Web/rawEgg.png")).convert("RGBA"); a = np.array(r).astype(float)
l = a[..., :3].mean(2) / 255; t = np.clip((l - .28) / (.72 - .28), 0, 1)[..., None]
lo, mid, hi = np.array([150, 112, 84.]), np.array([240, 220, 190.]), np.array([255, 252, 240.])
c = np.where(t < .5, lo + (mid - lo) * t * 2, mid + (hi - mid) * (t * 2 - 1))
a[..., :3] = np.where((l < .3)[..., None], a[..., :3] * .8, c); i = Image.fromarray(a.clip(0, 255).astype("uint8"), "RGBA")
i = i.crop(i.getchannel("A").point(lambda v: 255 * (v > 90)).getbbox())
egg = Image.new("RGBA", (i.width + 16, i.height + 16)); m = Image.new("L", egg.size); m.paste(i.getchannel("A"), (8, 8))
egg.paste((96, 58, 34, 255), (0, 0), m.filter(ImageFilter.MaxFilter(11))); egg.alpha_composite(i, (8, 8))
shade = Image.open(os.path.join(A, "Kit/shade.png")).convert("RGBA")
P = 520 / 112      # picture pixels in one design unit of the dish
# where the middle of each egg lies in the picture, and how it is turned: three in front, two behind, one more at each side, one on top
SPOTS = [(148, 193, -74), (262, 207, -97), (374, 196, 70), (203, 158, -52), (325, 161, 49), (112, 148, -80), (408, 146, 66), (268, 117, -84)]
BACK = [6, 5, 3, 4, 0, 2, 1, 7]      # drawn from the back to the front, the one on top last
for n in range(1, 9):
    o = Image.new("RGBA", (520, 340)); spots = {0: (258, 190, -80)} if n == 1 else {k: SPOTS[k] for k in range(n)}
    if n == 2: spots = {0: (206, 184, -70), 1: (314, 197, -99)}
    for k in BACK:
        if k not in spots: continue
        x, y, turn = spots[k]
        s = shade.resize((round(31 * P), round(15 * P)), Image.LANCZOS); s.putalpha(s.getchannel("A").point(lambda v: int(v * .5))); o.alpha_composite(s, (round(x - s.width / 2), round(y + 33 - s.height / 2)))
        w = 19 * P; e = egg.resize((round(w), round(w * egg.height / egg.width)), Image.LANCZOS).rotate(turn, Image.BICUBIC, expand=True)
        o.alpha_composite(e, (max(0, round(x - e.width / 2)), max(0, round(y - e.height / 2))))
    o.save(os.path.join(A, f"Kit/heap_egg_{n}.png"))
print("egg", egg.size)
