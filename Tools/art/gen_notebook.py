"""Bake the words on the web's notebook sheet (main.ts:373), one per line of it.

Digits are Latin: Ahmed's rule for every player-facing string, so the web's
Arabic-Indic counts here become 3, 2, 30.
"""
import sys
import uuid
from pathlib import Path
import gen_text as t

t.OUT = sys.argv[1]
t.save('note_customers', t.text_img('زباينك', t.DISPLAY, 17, t.INK))
t.save('note_challenges', t.text_img('التحديات', t.DISPLAY, 17, t.INK))
t.save('note_modes', t.text_img('ورديات زيادة', t.DISPLAY, 17, t.INK))
t.save('note_hint_friends', t.text_img('3 زيارات = زبون دايم: بيستنى أطول وبيزيدك 2 جنيه على كل طلب.', t.BODY, 9, t.GREY_INK))
t.save('note_hint_modes', t.text_img('من هنا في أي وقت، من غير ما تكمّل أيام.', t.BODY, 9, t.GREY_INK))
t.save('note_empty', t.text_img('لسه محدش زارك. ابدأ وردية والزباين هتيجي.', t.BODY, 10, t.GREY_INK))
t.save('note_weekly_label', t.text_img('تحدّي الأسبوع', t.BODY, 11, t.INK))
t.save('note_daily_label', t.text_img('تحدّي النهارده', t.BODY, 11, t.INK))
for n in range(2, 6):
    t.save('note_daily_goal_%d' % n, t.text_img('%d طلبات سريعة في وردية واحدة' % n, t.BODY, 9, t.GREY_INK))
t.save('note_reward_weekly', t.text_img('المكافأة: زينة', t.BODY, 9, t.GREY_INK))
t.save('note_reward_daily', t.text_img('المكافأة', t.BODY, 9, t.GREY_INK))
t.save('note_see', t.text_img('شوفها', t.BODY, 9, t.TEAL))
t.save('note_best', t.text_img('أفضل رقم', t.BODY, 8, t.GREY_INK))
t.save('note_mode_endless_sub', t.text_img('لحد ما 3 زباين يمشوا', t.BODY, 8, t.GREY_INK))
t.save('note_mode_rush_sub', t.text_img('3 جولات في دقيقة', t.BODY, 8, t.GREY_INK))
t.save('note_mode_endless', t.text_img('وردية مفتوحة', t.BODY, 11, t.INK))
t.save('note_mode_rush', t.text_img('دقيقة زحمة', t.BODY, 11, t.INK))
t.save('note_gift_day', t.text_img('هدية النهارده', t.BODY, 9, t.GREY_INK))
folder = Path(t.OUT) / 'Text'
template = (folder / 'btn_coach.png.meta').read_text()
for image in folder.glob('note_*.png'):
    meta = Path(str(image) + '.meta')
    if not meta.exists():
        meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6', uuid.uuid4().hex))
print('notebook words baked')
