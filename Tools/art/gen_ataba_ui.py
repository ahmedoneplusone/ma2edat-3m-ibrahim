"""العتبة and زيت حار texts: map title, hints for the first زيت حار and cheese levels, the unlock line.
Usage: python3 gen_ataba_ui.py <Resources/Art dir>"""
import sys
art = sys.argv[1]
sys.argv[:] = [sys.argv[0], art]
import gen_ui as u
import gen_text as T
T.OUT = art
size = 30
tw, th = size * 6 * 0.55 + 30, size * 1.5
u.render("Text/map_note_ataba", tw, th, u.label(tw / 2, th * 0.7, "العتبة", size, "#ffd866", sw=size * 0.14), pad=4)
T.save("hint_29", T.text_img("زيت حار: اعمل طبق فول\nوبعدين دوس على إزازة الزيت الحار", T.BODY, 15, T.INK))
T.save("hint_49", T.text_img("فيه زباين عايزين جبنة بالطماطم\nدوس على طبق الجبنة يروح لأول واحد مستني", T.BODY, 15, T.INK))
T.save("hood_unlocked_ataba", T.text_img("حي جديد اتفتح: العتبة", T.DISPLAY, 18, (0x1F, 0x6B, 0x3A, 255)))
print("ataba ui written")
