"""The market's five steps: what the next one gives, in words (Kit/w_st_up_<food>_<step>), the five stars that count them
(Kit/steps_<0..5>), and the line of a card whose food has not arrived (Kit/w_st_from_day).

The numbers are read out of Upgrades.cs, so the words can't promise something the kitchen doesn't do: change the tables
there, then run this. Same size and colour as gen_kit.py's "tl" lines: 13 design units of Baloo Bhaijaan 2 ExtraBold at 4 px.
Usage: python3 Tools/art/gen_upgrade_steps.py <baloo-bhaijaan-2 extra bold ttf>   (sh Tools/art/get_fonts.sh fetches it)
"""
import os, re, sys
from collections import deque
import numpy as np
from PIL import Image, ImageDraw, ImageFont

REPO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
ART = os.path.join(REPO, "Assets", "_Game", "Resources", "Art")
CODE = open(os.path.join(REPO, "Assets", "_Game", "Scripts", "Game", "Upgrades.cs"), encoding="utf-8").read()
FONT = ImageFont.truetype(sys.argv[1], 52, layout_engine=ImageFont.Layout.RAQM)
INK, PAD = (0xA4, 0x69, 0x3C, 255), 20


def table(name):
    row = re.search(r"\b%s = \{([^}]*)\}" % name, CODE).group(1)
    return [float(v.strip().rstrip("f")) for v in row.split(",")]


def num(v):
    return f"{v:g}"


def line(name, text, ink=INK):
    box = FONT.getbbox(text, direction="rtl", language="ar")
    im = Image.new("RGBA", (box[2] - box[0] + 2 * PAD, 104), ink[:3] + (0,))
    ImageDraw.Draw(im).text((PAD - box[0], 10), text, font=FONT, fill=ink, direction="rtl", language="ar")
    im.save(os.path.join(ART, "Kit", f"w_st_{name}.png"))


def ladder(food, stock, time, few, verb):
    """Every step changes the amount or the time, never both; the last line says what the finished kitchen has."""
    for s in range(5):
        more, faster = stock[s + 1] > stock[s], time[s + 1] < time[s]
        assert more != faster, (food, s)
        line(f"up_{food}_{s}", f"من {num(stock[s])} لـ {num(stock[s + 1])} {few}" if more else f"{verb} من {num(time[s])} لـ {num(time[s + 1])} ث")
    line(f"up_{food}_5", f"{num(stock[5])} {few}، بتاخد {num(time[5])} ث")


ladder("fries", table("Batch"), table("FriesPan"), "حصص", "القلي")
ladder("egg", table("Batch"), table("PanTime"), "بيضات", "السلق")
ladder("falafel", table("Batch"), table("PanTime"), "حصص", "القلي")
ladder("foul", table("FoulPot"), table("FoulFill"), "حصص", "الملء")
ladder("greens", table("Trays"), table("TrayFill"), "حصص", "الملء")
cups, boil = table("TeaCups"), table("TeaBoil")
for s in range(5):
    line(f"up_tea_{s}", "برّاد أكبر يصبّ كوبايتين" if cups[s + 1] > cups[s] else f"الغلي من {num(boil[s])} لـ {num(boil[s + 1])} ث")
line("up_tea_5", f"كوبايتين، بتاخد {num(boil[5])} ث")
line("from_day", "من يوم", (255, 255, 255, 255))


def star(path):
    """One star out of the old row of three, its faint card behind it taken away from the corners inwards."""
    im = Image.open(os.path.join(ART, "Web", path)).convert("RGBA").crop((0, 0, 82, 83))
    a = np.asarray(im).astype(int).copy(); h, w = a.shape[:2]
    seen = np.zeros((h, w), bool); todo = deque([(0, 0), (0, w - 1), (h - 1, 0), (h - 1, w - 1)])
    while todo:
        y, x = todo.popleft()
        if not (0 <= y < h and 0 <= x < w) or seen[y, x]: continue
        r, g, b, al = a[y, x]
        if al > 200 and r + g + b < 640: continue       # the star's own outline
        seen[y, x] = True; todo.extend([(y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)])
    a[seen, 3] = 0
    return Image.fromarray(a.astype(np.uint8), "RGBA")


gold, grey = star("store-stars-3.png"), star("store-stars-0.png")
W, STEP = 66, 70
for n in range(6):
    row = Image.new("RGBA", (STEP * 5 + 8, 76))
    for i in range(5):
        one = (gold if i < n else grey).resize((W, round(W * 83 / 82)), Image.LANCZOS)
        row.alpha_composite(one, (4 + i * STEP, 4))
    row.save(os.path.join(ART, "Kit", f"steps_{n}.png"))
print("36 lines, 6 rows of stars")
