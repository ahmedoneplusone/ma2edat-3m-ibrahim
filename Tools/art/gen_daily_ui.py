"""Daily reward and daily challenges: titles, buttons and the challenge lines (all text pre-rendered, like the rest).
Usage: python3 gen_daily_ui.py <Resources/Art dir>"""
import sys
art = sys.argv[1]
sys.argv[:] = [sys.argv[0], art]
import gen_ui as u
import gen_text as T
T.OUT = art

# titles on the green panel header
for name, txt in (("title_daily", "هدية النهارده"), ("title_tasks", "مهام النهارده")):
    size = 38
    tw, th = size * len(txt) * 0.55 + 20, size * 1.5
    u.render("Text/" + name, tw, th, u.label(tw / 2, th * 0.7, txt, size, "#ffd866", sw=size * 0.14), pad=4)

# buttons
u.button("btn_take", "خد هديتك", w=170, colour="green")
u.button("btn_tasks", "مهام النهارده", w=150, h=46, colour="yellow", size=21)
s, d, bh = u.raised(64, 30, 14, "green", depth=3.5, outline=2.2)
s += u.label(32, bh / 2 + 7.5, "خد", 20)
u.render("Text/btn_claim", 64, 30, s, d)
s, d, bh = u.raised(64, 30, 14, "grey", depth=3.5, outline=2.2)
s += u.label(32, bh / 2 + 7.5, "خد", 20)
u.render("Text/btn_claim_off", 64, 30, s, d)

# little labels
T.save("daily_note", T.text_img("ارجع كل يوم، والهدية بتكبر", T.BODY, 13, T.GREY_INK))
T.save("tasks_note", T.text_img("مهام جديدة كل يوم", T.BODY, 12, T.GREY_INK))
T.save("done_stamp", T.text_img("خلصت", T.BODY, 14, (0x2E, 0x9E, 0x5B, 255)))

# the challenges: one picture per wording (the number in the text is part of the picture)
TASKS = {
    "serve_15": "أكّل ١٥ زبون",
    "serve_25": "أكّل ٢٥ زبون",
    "combo_3": "اعمل كومبو ٣ ورا بعض",
    "combo_4": "اعمل كومبو ٤ ورا بعض",
    "stars3_1": "خلّص مرحلة بـ٣ نجوم",
    "stars3_2": "خلّص مرحلتين بـ٣ نجوم",
    "taameya_8": "اعمل ٨ سندوتشات طعمية",
    "eggs_10": "اعمل ١٠ سندوتشات بيض",
    "noangry_1": "خلّص مرحلة من غير ما حد يزعل",
    "coins_60": "اكسب ٦٠ جنيه",
    "coins_120": "اكسب ١٢٠ جنيه",
}
for k, txt in TASKS.items():
    T.save("task_" + k, T.text_img(txt, T.BODY, 14, T.INK))
print("daily ui written")
