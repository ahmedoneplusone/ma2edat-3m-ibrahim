#!/usr/bin/env python3
"""Generate the جنيه coin faces.

Obverse: Ahmed's painted pharaoh in the gold disc, untouched, with the silver
ring redrawn to carry جمهورية مصر العربية around the top arc and the year below.
Reverse: gold disc with a large ١ and جنيه واحد under it, silver ring with
ONE POUND.

Run from the repo root:  python3 scripts/coinart.py [--review DIR]
"""
import argparse
import glob
import math
import os

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

REF = "/downloads/image-797be3ea.png"
S = 1254
CX = CY = 627.0
R_GOLD = 418.0       # gold disc edge, kept from the source
R_IN = R_GOLD + 6.0
R_OUT = 572.0        # outer edge of the silver band we redraw

SILVER = np.array([228.0, 231.0, 241.0], np.float32)


def font_path(pattern):
    hits = glob.glob(f"/usr/share/fonts/**/{pattern}.ttf", recursive=True)
    if not hits:
        raise SystemExit(f"font not found: {pattern}")
    return sorted(hits)[0]


KUFI = font_path("NotoKufiArabic-Black")
NASKH = font_path("NotoNaskhArabic-Bold")
LATIN = font_path("DejaVuSans-Bold")


def render_strip(text, target_h, font=KUFI, rtl=True):
    """Render text, crop to ink, scale so the ink height is target_h px."""
    f = ImageFont.truetype(font, 300)
    big = Image.new("L", (4600, 1000), 0)
    d = ImageDraw.Draw(big)
    kw = dict(font=f, fill=255)
    if rtl:
        kw.update(direction="rtl", language="ar")
    d.text((80, 340), text, **kw)
    box = big.getbbox()
    if box is None:
        raise SystemExit(f"empty render: {text!r}")
    strip = big.crop(box)
    w = max(1, round(strip.width * target_h / strip.height))
    strip = strip.resize((w, target_h), Image.LANCZOS)
    return np.asarray(strip, np.float32) / 255.0


def warp(strip, th0, th1, r_in, r_out, flip_v):
    """Map a flat strip onto an annular sector.

    flip_v=True puts the strip's top at the outer radius (letters upright on a
    top arc); False puts it at the inner radius (letters upright on a bottom arc).
    """
    H, W = strip.shape
    ys, xs = np.mgrid[0:S, 0:S].astype(np.float32)
    dx = xs - CX
    dy = ys - CY
    r = np.sqrt(dx * dx + dy * dy)
    th = np.degrees(np.arctan2(dy, dx))
    m = (r >= r_in) & (r <= r_out) & (th >= min(th0, th1)) & (th <= max(th0, th1))
    u = np.clip((th - th0) / (th1 - th0), 0, 1)
    v = np.clip((r - r_in) / (r_out - r_in), 0, 1)
    if flip_v:
        v = 1.0 - v
    su = u * (W - 1)
    sv = v * (H - 1)
    x0 = np.floor(su).astype(np.int32)
    y0 = np.floor(sv).astype(np.int32)
    x1 = np.clip(x0 + 1, 0, W - 1)
    y1 = np.clip(y0 + 1, 0, H - 1)
    fx = su - x0
    fy = sv - y0
    out = (strip[y0, x0] * (1 - fx) * (1 - fy) + strip[y0, x1] * fx * (1 - fy)
           + strip[y1, x0] * (1 - fx) * fy + strip[y1, x1] * fx * fy)
    return out * m


def arc_chars(text, span_deg, centre_deg, r_in, r_out, ink_h, font=LATIN,
              space_deg=6.0, flip_v=None, stretch=1.0):
    """Letterspaced arc for Latin coin lettering."""
    vis = [(i, ch) for i, ch in enumerate(text) if ch != " "]
    strips = [render_strip(ch, ink_h, font=font, rtl=False) for _, ch in vis]
    gaps = [space_deg if b[0] - a[0] > 1 else 4.0 for a, b in zip(vis, vis[1:])]
    return place_arc(strips, gaps, span_deg, centre_deg, r_in, r_out, flip_v, stretch)


def place_arc(strips, gaps, span_deg, centre_deg, r_in, r_out, flip_v, stretch=1.0):
    if flip_v is None:
        flip_v = math.sin(math.radians(centre_deg)) < 0
    r_mid = (r_in + r_out) / 2.0
    deg_per_px = 360.0 / (2 * math.pi * r_mid)
    widths = [s.shape[1] * stretch for s in strips]
    total = sum(w * deg_per_px for w in widths) + sum(gaps)
    if total > span_deg:                      # squeeze the spacing to fit
        over = total - span_deg
        if gaps and sum(gaps) > over:
            k = (sum(gaps) - over) / sum(gaps)
            gaps = [g * k for g in gaps]
        else:
            k = (span_deg - sum(gaps)) / (total - sum(gaps))
            widths = [w * k for w in widths]
        total = sum(w * deg_per_px for w in widths) + sum(gaps)
    out = np.zeros((S, S), np.float32)
    a = centre_deg - total / 2.0 if flip_v else centre_deg + total / 2.0
    step = 1.0 if flip_v else -1.0
    for i, (s, w) in enumerate(zip(strips, widths)):
        d = w * deg_per_px
        out = np.maximum(out, warp(s, a, a + step * d, r_in, r_out, flip_v))
        a = a + step * d + (step * gaps[i] if i < len(gaps) else 0.0)
    return out, total


def arc_words(words, span_deg, centre_deg, r_in, r_out, ink_h, font=KUFI, rtl=True,
              gap_deg=7.0, flip_v=None, stretch=1.0):
    """Lay several words around an arc, each one warped on its own.

    Upright letters on a top arc (centre -90) need flip_v True; bottom arcs
    (centre +90) need False. Defaults follow the centre.
    """
    if flip_v is None:
        flip_v = math.sin(math.radians(centre_deg)) < 0
    strips = [render_strip(w, ink_h, font=font, rtl=rtl) for w in words]
    gaps = [gap_deg] * (len(strips) - 1)
    return place_arc(strips, gaps, span_deg, centre_deg, r_in, r_out, flip_v, stretch)


def shift_blur(mask, dx, dy, sigma):
    im = Image.fromarray((np.clip(mask, 0, 1) * 255).astype(np.uint8))
    im = im.transform(im.size, Image.AFFINE, (1, 0, -dx, 0, 1, -dy), resample=Image.BICUBIC)
    return np.asarray(im.filter(ImageFilter.GaussianBlur(sigma)), np.float32) / 255.0


def radial():
    ys, xs = np.mgrid[0:S, 0:S].astype(np.float32)
    dx = xs - CX
    dy = ys - CY
    r = np.sqrt(dx * dx + dy * dy)
    th = np.arctan2(dy, dx)
    return r, th


def band(r, th, groove=0.30):
    """Silver ring: bevel profile plus a light from the upper left."""
    t = np.clip((r - R_IN) / (R_OUT - R_IN), 0, 1)

    tone = np.full_like(t, 0.90)
    tone += 0.28 * np.exp(-((t - 0.045) / 0.05) ** 2)      # inner bevel light
    tone -= groove * np.exp(-((t - 0.015) / 0.022) ** 2)   # dark groove at the gold
    tone -= 0.10 * np.exp(-((t - 0.17) / 0.10) ** 2)       # inner shadow trough
    tone += 0.18 * np.exp(-((t - 0.94) / 0.055) ** 2)      # outer bevel light
    tone -= 0.07 * np.exp(-((t - 0.78) / 0.11) ** 2)       # outer trough
    tone -= 0.13 * np.exp(-((t - 0.105) / 0.016) ** 2)     # inner hairline
    tone -= 0.13 * np.exp(-((t - 0.885) / 0.016) ** 2)     # outer hairline

    light = 0.5 + 0.5 * np.cos(th + math.radians(135))     # bright to upper left
    tone *= 0.80 + 0.34 * light

    img = SILVER[None, None, :] * tone[..., None]
    warm = np.clip(0.5 - 0.5 * np.cos(th - math.radians(45)), 0, 1)
    img += (warm * 10.0)[..., None] * np.array([1.0, 0.35, -0.2], np.float32)
    rng = np.random.default_rng(7)
    img += rng.normal(0, 2.6, (S, S, 1)).astype(np.float32)
    return np.clip(img, 0, 255)


def ink(img, mask, fill, ow=5, col=(124, 129, 146), shadow=0.17, hi=0.18):
    """Painted lettering: dark outline hugging the shape, soft drop shadow, lit fill."""
    m_img = Image.fromarray((np.clip(mask, 0, 1) * 255).astype(np.uint8))
    dil = np.asarray(m_img.filter(ImageFilter.MaxFilter(2 * ow + 1)), np.float32) / 255.0
    line = np.clip(dil - mask, 0, 1)
    line = np.asarray(Image.fromarray((line * 255).astype(np.uint8)).filter(
        ImageFilter.GaussianBlur(1.8)), np.float32) / 255.0
    sh = shift_blur(mask, 5, 6, 6.0) * (1 - dil)
    out = img - 255.0 * shadow * sh[..., None]
    out = out * (1 - line[..., None]) + np.array(col, np.float32) * line[..., None]
    out = out * (1 - mask[..., None]) + fill * mask[..., None]
    hi_m = shift_blur(mask, -3, -4, 3.0) * mask
    out = out + 255.0 * hi * hi_m[..., None]
    return np.clip(out, 0, 255)


def emboss(img, mask, fill, hi=0.34, lo=0.40, sigma_hi=5.0, sigma_lo=6.0, d=5):
    hi_m = shift_blur(mask, -d, -d, sigma_hi) * (1 - mask)
    lo_m = shift_blur(mask, d + 1, d + 1, sigma_lo) * (1 - mask)
    out = img * (1 - mask[..., None]) + fill * mask[..., None]
    out = out + hi * 255.0 * hi_m[..., None]
    out = out - lo * 255.0 * lo_m[..., None]
    return out


def letter_fill(r):
    """Silver letters, lit like the ring: lighter at the outer edge."""
    t = np.clip((r - R_IN) / (R_OUT - R_IN), 0, 1)
    top = np.array([255.0, 255.0, 255.0], np.float32)
    bot = np.array([238.0, 242.0, 250.0], np.float32)
    g = np.clip((t - 0.2) / 0.7, 0, 1)[..., None]
    return np.broadcast_to(top * (1 - g) + bot * g, (S, S, 3))


def gold_disc(r, th, radius=R_GOLD):
    t = np.clip(r / radius, 0, 1)
    stops = [(0.00, (253, 228, 74)), (0.35, (253, 206, 20)), (0.70, (252, 187, 6)),
             (0.86, (247, 160, 3)), (0.925, (255, 240, 140)), (0.965, (252, 196, 30)),
             (1.00, (176, 104, 12))]
    img = np.zeros((S, S, 3), np.float32)
    for (t0, c0), (t1, c1) in zip(stops, stops[1:]):
        w = np.clip((t - t0) / (t1 - t0), 0, 1)[..., None]
        seg = (1 - w) * np.array(c0, np.float32) + w * np.array(c1, np.float32)
        img = np.where((t >= t0)[..., None] & (t <= t1)[..., None], seg, img)
    light = 0.5 + 0.5 * np.cos(th + math.radians(135))
    img *= (0.90 + 0.20 * light)[..., None]
    return np.clip(img, 0, 255)


def rim(r, th):
    """Outer rim: bright bevel, then the dark brown edge, alpha comes from the source."""
    t = np.clip((r - R_OUT) / 46.0, 0, 1)
    light = 0.5 + 0.5 * np.cos(th + math.radians(135))
    silver = np.array([206.0, 211.0, 226.0], np.float32) * (0.86 + 0.28 * light)[..., None]
    brown = np.array([62.0, 34.0, 26.0], np.float32) * (0.72 + 0.40 * light)[..., None]
    w = np.clip((t - 0.10) / 0.16, 0, 1)[..., None]
    return silver * (1 - w) + brown * w


def sheen(img, r):
    """The L2 specular streak, upper left, on the gold only."""
    h, w = img.shape[:2]
    m = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(m)
    d.ellipse([-120, -70, 200, 320], fill=80)
    m = m.filter(ImageFilter.GaussianBlur(52))
    a = (np.asarray(m, np.float32) / 255.0)[..., None] * 0.42
    a = a * np.clip((R_GOLD - 20 - r) / 60.0, 0, 1)[..., None]
    return np.clip(img + a * (255 - img), 0, 255)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--review", default="/downloads")
    ap.add_argument("--out", default="/tmp/cart/public/art")
    args = ap.parse_args()

    src = Image.open(REF).convert("RGBA")
    alpha = src.split()[3]
    src_rgb = np.asarray(src.convert("RGB"), np.float32)
    r, th = radial()

    a_band = (((r >= R_IN) & (r <= R_OUT))
              * np.clip(np.minimum(r - R_IN, R_OUT - r) / 3.0, 0, 1))
    a_gold = (r < R_GOLD).astype(np.float32) * np.clip((R_GOLD - r) / 3.0, 0, 1)
    keep = (r > R_OUT).astype(np.float32)

    # ---- obverse -----------------------------------------------------------
    phrase, span = arc_words(["جمهورية", "مصر", "العربية"], 116.0, -90.0,
                             R_IN + 40, R_OUT - 34, 78, gap_deg=10.0, stretch=1.15)
    year, yspan = arc_words(["٢٠٢٦"], 60.0, 90.0, R_IN + 44, R_OUT - 38, 72)

    base = band(r, th)
    fill = letter_fill(r)
    base = ink(base, phrase, fill, ow=5)
    base = ink(base, year, fill, ow=4)

    out = src_rgb * (1 - a_band[..., None]) + base * a_band[..., None]
    out = out * (1 - keep[..., None]) + rim(r, th) * keep[..., None]
    front = sheen(out, r)

    # ---- reverse -----------------------------------------------------------
    disc = gold_disc(r, th)
    one = render_strip("١", 300, font=KUFI, rtl=False)
    one = np.asarray(Image.fromarray((one * 255).astype(np.uint8)).resize(
        (int(one.shape[1] * 1.75), one.shape[0]), Image.LANCZOS), np.float32) / 255.0
    words = render_strip("جنيه واحد", 112)
    m_one = np.zeros((S, S), np.float32)
    H, W = one.shape
    m_one[int(CY - 175 - H / 2):int(CY - 175 - H / 2) + H, int(CX - W / 2):int(CX - W / 2) + W] = one
    m_words = np.zeros((S, S), np.float32)
    H, W = words.shape
    m_words[int(CY + 120 - H / 2):int(CY + 120 - H / 2) + H, int(CX - W / 2):int(CX - W / 2) + W] = words
    year3 = render_strip("٢٠٢٦", 62)
    m_year3 = np.zeros((S, S), np.float32)
    H, W = year3.shape
    m_year3[int(CY + 252 - H / 2):int(CY + 252 - H / 2) + H, int(CX - W / 2):int(CX - W / 2) + W] = year3

    field = (r < R_GOLD - 26).astype(np.float32) * np.clip((R_GOLD - 26 - r) / 4.0, 0, 1)
    gold_fill = np.clip(disc * 0.55 + 0.45 * np.array([255.0, 246.0, 198.0], np.float32), 0, 255)
    disc = ink(disc, m_one * field, gold_fill, ow=9, col=(128, 66, 6), shadow=0.30, hi=0.26)
    disc = ink(disc, m_words * field, gold_fill, ow=5, col=(128, 66, 6), shadow=0.24, hi=0.22)
    disc = ink(disc, m_year3 * field, gold_fill, ow=4, col=(128, 66, 6), shadow=0.20, hi=0.20)

    # The real pound carries the Arabic legend on the top arc and the Latin
    # name along the bottom, so the reverse ring mirrors the obverse.
    phrase2, _ = arc_words(["جمهورية", "مصر", "العربية"], 116.0, -90.0,
                           R_IN + 40, R_OUT - 34, 78, gap_deg=10.0, stretch=1.15)
    latin, lspan = arc_chars("ONE POUND", 104.0, 90.0, R_IN + 44, R_OUT - 38, 64)

    base2 = band(r, th, groove=0.18)
    base2 = ink(base2, phrase2, fill, ow=5)
    base2 = ink(base2, latin, fill, ow=4)

    out2 = np.zeros((S, S, 3), np.float32)
    out2 = out2 * (1 - a_band[..., None]) + base2 * a_band[..., None]
    out2 = out2 * (1 - a_gold[..., None]) + disc * a_gold[..., None]
    out2 = out2 * (1 - keep[..., None]) + rim(r, th) * keep[..., None]
    back = sheen(out2, r)

    os.makedirs(args.out, exist_ok=True)
    os.makedirs(args.review, exist_ok=True)
    faces = []
    for arr, name in ((front, "coin.webp"), (back, "coin_back.webp")):
        im = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8)).convert("RGBA")
        im.putalpha(alpha)
        im = im.resize((384, 384), Image.LANCZOS)
        im.save(os.path.join(args.out, name), "WEBP", quality=93, method=6)
        im.save(os.path.join(args.review, f"coinart_{name.replace('.webp', '')}.png"))
        faces.append(im)

    sizes = [24, 32, 48, 96]
    pad = 20
    cell = sum(sizes) + pad * (len(sizes) + 1)
    sheet = Image.new("RGBA", (cell, pad + 2 * (160 + pad)), (238, 232, 218, 255))
    for row, face in enumerate(faces):
        x = pad
        for s in sizes:
            small = face.resize((s, s), Image.LANCZOS)
            y = pad + row * (160 + pad) + (160 - s) // 2
            sheet.alpha_composite(small, (x, y))
            x += s + pad
    sheet.convert("RGB").save(os.path.join(args.review, "coin_ladder_v2.png"))

    print("phrase span", round(span, 1), "year span", round(yspan, 1), "latin span", round(lspan, 1))


if __name__ == "__main__":
    main()
