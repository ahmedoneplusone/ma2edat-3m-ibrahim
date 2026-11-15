"""Level titles in words for the level-start panel: Text/level_title_1..24 («المرحله الاولي» ...).
Rendered with the UI kit's label (cream Lalezar, dark outline, soft shadow), then cropped to the ink.
Usage: python3 gen_level_titles.py <Resources/Art dir>"""
import os, sys
from PIL import Image


ORD = ["الاولي", "التانيه", "التالته", "الرابعه", "الخامسه", "السادسه", "السابعه", "التامنه", "التاسعه", "العاشره",
       "الحداشر", "الاتناشر", "التلتاشر", "الاربعتاشر", "الخمستاشر", "الستاشر", "السبعتاشر", "التمنتاشر", "التسعتاشر",
       "العشرين", "الواحد وعشرين", "الاتنين وعشرين", "التلاته وعشرين", "الاربعه وعشرين"]

def main():
  sys.argv[:] = [sys.argv[0], sys.argv[1]]
  import gen_ui as u
  for n, o in enumerate(ORD, 1):
      txt = "المرحله " + o
      size = 34
      tw, th = size * len(txt) * 0.6 + 40, size * 1.6
      u.render(f"Text/level_title_{n}", tw, th, u.label(tw / 2, th * 0.68, txt, size, "#fff6e0", sw=size * 0.14), pad=4)
      p = os.path.join(u.ART, f"Text/level_title_{n}.png")
      im = Image.open(p)
      l, t, r, b = im.getbbox()
      m = 12
      im.crop((max(0, l - m), max(0, t - m), min(im.width, r + m), min(im.height, b + m))).save(p)


if __name__ == "__main__":
    main()
