#!/usr/bin/env python3
"""The waiting falafel pan with two, three or four raw pieces in it, cut out of the game's own pictures.

falafelidle.png is drawn with five raw pieces, whatever the pan cooks, so a new player's batch of two looked like five.
This lets the pan's own oil flow in under the five, and sets its raw pieces back in where the cooking picture of the
same batch has them.

    python3 Tools/art/gen_idle_falafel.py
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage

WEB = os.path.join(os.path.dirname(__file__), "../../Assets/_Game/Resources/Art/Web/")
N = 362
idle = Image.open(WEB + "falafelidle.png").convert("RGBA")
K = N / 300.0
RAW = [(145, 128), (86, 162), (204, 160), (114, 214), (188, 214)]     # centres in a 300 unit box


def discs(points, rx, ry):
    m = Image.new("L", (N, N), 0)
    d = ImageDraw.Draw(m)
    for x, y in points:
        d.ellipse([(x - rx) * K, (y - ry) * K, (x + rx) * K, (y + ry) * K], fill=255)
    return np.asarray(m) > 0


def empty():
    """The pan with nothing but oil in it. The oil is dark and nearly flat, so its own edges flow in where the pieces sat."""
    out = np.asarray(idle).astype(float).copy()
    hole = discs(RAW, 43, 42)
    oil = discs([(145, 172)], 104, 76) & ~hole
    fill = out[..., :3]
    fill[hole] = np.median(fill[oil], axis=0)
    for _ in range(900):
        blur = (np.roll(fill, 1, 0) + np.roll(fill, -1, 0) + np.roll(fill, 1, 1) + np.roll(fill, -1, 1)) / 4
        fill[hole] = blur[hole]
    # the same fine grain as the painted oil around it
    grain = np.random.default_rng(3).normal(0, 2.2, (N, N, 1))
    fill[hole] += np.broadcast_to(grain, (N, N, 3))[hole]
    return Image.fromarray(out.clip(0, 255).astype("uint8"), "RGBA")


def piece(index):
    """One raw piece with its soft edge, cut out of the waiting pan."""
    x, y = RAW[index]
    box = [int((x - 40) * K), int((y - 40) * K), int((x + 40) * K), int((y + 40) * K)]
    cut = idle.crop(box)
    a = np.asarray(cut).astype(int)
    green = (a[..., 1] > a[..., 2] + 12) & (a[..., 1] >= a[..., 0] - 14) & (a[..., 1] > 52)
    m = Image.fromarray((green * 255).astype("uint8")).filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.MinFilter(7))
    disc = Image.new("L", cut.size, 0)
    ImageDraw.Draw(disc).ellipse([5.5 * K, 7 * K, 74.5 * K, 73 * K], fill=255)
    solid = np.minimum(np.asarray(m), np.asarray(disc)) > 0
    parts, count = ndimage.label(solid)                                     # the piece itself, not a neighbour's edge
    solid = ndimage.binary_fill_holes(parts == 1 + np.argmax(ndimage.sum(solid, parts, range(1, count + 1))))
    m = Image.fromarray((solid * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(.9))
    cut.putalpha(m)
    return cut


SETS = {                                                       # centre, size, which piece
    2: [(96, 168, 1.18, 0), (190, 186, 1.18, 0)],
    3: [(145, 134, 1.08, 0), (98, 192, 1.1, 0), (192, 192, 1.1, 0)],
    4: [(106, 140, 1.0, 0), (186, 140, 1.0, 0), (102, 204, 1.04, 0), (186, 206, 1.04, 0)],
}

if __name__ == "__main__":
    pan = empty()
    for count, places in SETS.items():
        out = pan.copy()
        for x, y, size, index in places:
            p = piece(index)
            p = p.resize((round(p.width * size), round(p.height * size)), Image.LANCZOS)
            at = (round(x * K - p.width / 2), round(y * K - p.height / 2))
            shade = Image.new("RGBA", out.size, (12, 9, 4, 0))
            s = Image.new("L", out.size, 0)
            s.paste(p.getchannel("A"), (at[0], at[1] + round(5 * K)))
            shade.putalpha(s.filter(ImageFilter.GaussianBlur(3)).point(lambda v: int(v * .8)))
            out = Image.alpha_composite(out, shade)
            layer = Image.new("RGBA", out.size, (0, 0, 0, 0))
            layer.paste(p, at)
            out = Image.alpha_composite(out, layer)
        out.putalpha(idle.getchannel("A"))
        out.save(WEB + "falafelidle%d.png" % count, optimize=True)
