"""Level titles in words for the level-start panel: Text/level_title_1..24 («المرحلة الأولى» ...).
Rendered with the UI kit's label (cream Lalezar, dark outline, soft shadow), then cropped to the ink.
Usage: python3 gen_level_titles.py <Resources/Art dir>"""
import os, sys
from PIL import Image
sys.argv = [sys.argv[0], sys.argv[1]]
import gen_ui as u

ORD = ["الأولى", "الثانية", "الثالثة", "الرابعة", "الخامسة", "السادسة", "السابعة", "الثامنة", "التاسعة", "العاشرة",
       "الحادية عشرة", "الثانية عشرة", "الثالثة عشرة", "الرابعة عشرة", "الخامسة عشرة", "السادسة عشرة", "السابعة عشرة",
       "الثامنة عشرة", "التاسعة عشرة", "العشرون", "الحادية والعشرون", "الثانية والعشرون", "الثالثة والعشرون", "الرابعة والعشرون"]

for n, o in enumerate(ORD, 1):
    txt = "المرحلة " + o
    size = 34
    tw, th = size * len(txt) * 0.6 + 40, size * 1.6
    u.render(f"Text/level_title_{n}", tw, th, u.label(tw / 2, th * 0.68, txt, size, "#fff6e0", sw=size * 0.14), pad=4)
    p = os.path.join(u.ART, f"Text/level_title_{n}.png")
    im = Image.open(p)
    l, t, r, b = im.getbbox()
    m = 12
    im.crop((max(0, l - m), max(0, t - m), min(im.width, r + m), min(im.height, b + m))).save(p)
