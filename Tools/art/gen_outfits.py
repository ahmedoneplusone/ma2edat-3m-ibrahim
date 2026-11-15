"""Outfits for عم إبراهيم: recoloured versions of each pose. The apron (teal), the cap (pale blue) and the galabeya
(dark grey) are found by colour and repainted, keeping the drawing's own shading (value) and outlines.
Writes Characters/AmIbrahim/Outfits/<outfit>/am_ibrahim_<pose>.png.
Usage: python3 gen_outfits.py <Resources/Art dir> [preview.png]"""
import os, sys
import numpy as np
from PIL import Image

ART = sys.argv[1]
SRC = os.path.join(ART, "Characters/AmIbrahim")
POSES = ["point", "cheer", "stand"]

# outfit: apron (hue deg, sat, value gain), cap (hue, sat, gain) or None, galabeya (rgb light, rgb dark) or None
OUTFITS = {
    "red":   dict(apron=(356, 0.62, 1.05), cap=None, gal=None),
    "navy":  dict(apron=(222, 0.55, 0.82), cap=(0, 0.0, 1.12), gal=None),
    "green": dict(apron=(128, 0.55, 0.95), cap=(352, 0.55, 0.8), gal=None),
    "eid":   dict(apron=(42, 0.7, 1.3), cap=(0, 0.0, 1.15), gal=((250, 244, 228), (150, 134, 108))),
}


def rgb_to_hsv(a):
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(-1), a.min(-1)
    d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rr = m & (mx == r); gg = m & (mx == g) & ~rr; bb = m & ~rr & ~gg
    h[rr] = ((g - b)[rr] / d[rr]) % 6
    h[gg] = (b - r)[gg] / d[gg] + 2
    h[bb] = (r - g)[bb] / d[bb] + 4
    h = h * 60
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0)
    return h, s, mx


def hsv_to_rgb(h, s, v):
    h = (h % 360) / 60
    i = np.floor(h).astype(int) % 6
    f = h - np.floor(h)
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    out = np.zeros(h.shape + (3,))
    for k, (R, G, B) in enumerate(((v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q))):
        sel = i == k
        out[sel] = np.stack([R[sel], G[sel], B[sel]], -1)
    return out


def recolour(img, o):
    a = np.asarray(img.convert("RGBA")).astype(float) / 255
    rgb, al = a[..., :3], a[..., 3]
    h, s, v = rgb_to_hsv(rgb)
    solid = al > 0.05
    out = rgb.copy()
    apron = solid & (h >= 155) & (h <= 196) & (s > 0.18) & (v > 0.12)
    cap = solid & (h > 196) & (h <= 235) & (s > 0.06) & (v > 0.45)
    if o.get("apron"):
        H, S, G = o["apron"]
        out[apron] = hsv_to_rgb(np.full(apron.sum(), H), np.clip(s[apron] / max(s[apron].mean(), 1e-3) * S, 0, 1), np.clip(v[apron] * G, 0, 1))
    if o.get("cap"):
        H, S, G = o["cap"]
        out[cap] = hsv_to_rgb(np.full(cap.sum(), H), np.clip(s[cap] / max(s[cap].mean(), 1e-3) * S, 0, 1), np.clip(v[cap] * G, 0, 1))
    if o.get("gal"):
        light, dark = (np.array(c, float) / 255 for c in o["gal"])
        bluish = (h >= 190) & (h <= 250) & (s < 0.5) & (v < 0.52)       # the cool shadows in the folds
        gal = solid & ((s < 0.18) | bluish) & (v > 0.13) & (v < 0.66) & ~cap
        t = np.clip((v[gal] - 0.13) / (0.66 - 0.13), 0, 1)[:, None] ** 0.7
        out[gal] = dark * (1 - t) + light * t
    res = np.dstack([out, al])
    return Image.fromarray((np.clip(res, 0, 1) * 255).astype(np.uint8), "RGBA")


def main():
    previews = []
    for name, o in OUTFITS.items():
        d = os.path.join(SRC, "Outfits", name)
        os.makedirs(d, exist_ok=True)
        for pose in POSES:
            im = Image.open(os.path.join(SRC, f"am_ibrahim_{pose}.png"))
            r = recolour(im, o)
            r.save(os.path.join(d, f"am_ibrahim_{pose}.png"))
            if pose == "stand":
                previews.append(r)
    if len(sys.argv) > 2:
        base = Image.open(os.path.join(SRC, "am_ibrahim_stand.png")).convert("RGBA")
        ims = [base] + previews
        W = sum(i.width for i in ims); H = max(i.height for i in ims)
        c = Image.new("RGBA", (W, H), (210, 200, 185, 255)); x = 0
        for i in ims:
            c.alpha_composite(i, (x, H - i.height)); x += i.width
        c.resize((W // 3, H // 3)).save(sys.argv[2])


if __name__ == "__main__":
    main()
