"""Achievements: gold / grey medals, the title, and one line per achievement.
Usage: python3 gen_achievements_ui.py <Resources/Art dir>"""
import sys
art = sys.argv[1]
sys.argv[:] = [sys.argv[0], art]
import gen_ui as u
import gen_text as T
T.OUT = art
INK = u.INK

ACH = {
    "serve_50": "أكّل ٥٠ زبون", "serve_250": "أكّل ٢٥٠ زبون", "serve_1000": "أكّل ١٠٠٠ زبون",
    "combo_4": "كومبو ٤ ورا بعض", "combo_5": "كومبو ٥ ورا بعض",
    "stars_10": "١٠ مراحل بـ٣ نجوم", "stars_40": "٤٠ مرحلة بـ٣ نجوم",
    "hood_2": "افتح السيدة زينب", "hood_3": "افتح العتبة", "all_72": "خلّص الـ٧٢ مرحلة",
    "tea_50": "صبّ ٥٠ كوباية شاي", "cheese_30": "قدّم ٣٠ طبق جبنة",
    "outfit": "اشتري طقم لعم إبراهيم", "streak_7": "هدية ٧ أيام ورا بعض",
}
for k, v in ACH.items():
    T.save("ach_" + k, T.text_img(v, T.BODY, 14, T.INK))

def medal(name, top, bottom, ribbon1, ribbon2, star):
    g, gd = u.grad(top, bottom)
    s = (f'<path d="M10 0H18L22 18H14Z" fill="{ribbon1}" stroke="{INK}" stroke-width="1.6" stroke-linejoin="round"/>'
         f'<path d="M30 0H22L18 18H26Z" fill="{ribbon2}" stroke="{INK}" stroke-width="1.6" stroke-linejoin="round"/>'
         f'<circle cx="20" cy="30" r="13" fill="url(#{g})" stroke="{INK}" stroke-width="2.2"/>'
         f'<circle cx="20" cy="30" r="9" fill="none" stroke="{bottom}" stroke-width="1.4"/>'
         f'<path d="M20 23.5l1.9 4 4.3.5-3.2 2.9.9 4.3-3.9-2.2-3.9 2.2.9-4.3-3.2-2.9 4.3-.5z" fill="{star}" stroke="{INK}" stroke-width="0.9" stroke-linejoin="round"/>'
         f'<path d="M12 25q3-5 8-5.5" fill="none" stroke="#fff" stroke-opacity="0.6" stroke-width="1.6" stroke-linecap="round"/>')
    u.render("UI/" + name, 40, 44, s, gd, pad=3)

medal("medal_gold", "#ffe08a", "#c58a1c", "#d6332a", "#2f8a4c", "#fff6e0")
medal("medal_grey", "#e4e0da", "#a59c90", "#b9b2a8", "#9d968c", "#f3efe8")

size = 38
txt = "الإنجازات"
tw, th = size * len(txt) * 0.55 + 20, size * 1.5
u.render("Text/title_achievements", tw, th, u.label(tw / 2, th * 0.7, txt, size, "#ffd866", sw=size * 0.14), pad=4)
print("achievements ui written")
