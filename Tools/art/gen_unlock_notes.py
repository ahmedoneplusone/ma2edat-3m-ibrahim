"""Notes on closed market cards, naming the level in words: «بيفتح بعد المرحله التالته».
Text/unlock_after_<n> for every level an upgrade opens at. Usage: python3 gen_unlock_notes.py <Resources/Art dir>"""
import sys
import gen_text as T
from gen_level_titles import ORD

T.OUT = sys.argv[1]
for n in (3, 5, 12):
    T.save(f"unlock_after_{n}", T.text_img("بيفتح بعد المرحله " + ORD[n - 1], T.BODY, 12, T.GREY_INK))
