"""Arabic labels for the web game's weekly challenges and existing cart finishes."""
import sys,uuid
from pathlib import Path
import gen_text as t

t.OUT=sys.argv[1]
t.button('btn_weekly','تحدّي الأسبوع',w=140,h=30,fill=t.TEAL,size=15)
t.button('btn_finish_preview','زينة العربية',w=140,h=38,fill=t.GREEN,size=17)
t.button('btn_finish_apply','اختيار',w=120,h=34,fill=t.GREEN,size=16)
t.save('title_weekly',t.text_img('تحدّي الأسبوع',t.DISPLAY,25,t.CREAM))
t.save('weekly_prize_earned',t.text_img('كسبت زينة التحدّي!',t.BODY,12,t.INK))
t.save('finish_selected',t.text_img('الزينة المختارة ✓',t.BODY,13,t.INK))
t.save('finish_locked_prize',t.text_img('جايزة تحدّي الأسبوع',t.BODY,13,t.INK))
for stars in (6,18,40): t.save(f'finish_need_{stars}',t.text_img(f'تفتح عند {stars} نجمة',t.BODY,13,t.INK))
challenges=[('فطار الحارة · زبون','النيل'),('إيدك سريعة · طلب سريع','الورد'),('وردية مظبوطة · يوم من غير حرق','الفيروز'),('نجم الأسبوع · نجوم','الشمس')]
for i,(name,prize) in enumerate(challenges):
 t.save(f'weekly_name_{i}',t.text_img(name,t.BODY,14,t.INK))
 t.save(f'weekly_reward_{i}',t.text_img('الجايزة: زينة '+prize,t.BODY,13,t.INK))
for i,name in enumerate(('الأصلي','بحري','الجنينة','ليالي','دهبي','النيل','الورد','الفيروز','الشمس')):
 t.save(f'finish_name_{i}',t.text_img(name,t.DISPLAY,24,t.CREAM))
folder=Path(t.OUT)/'Text'; template=(folder/'btn_coach.png.meta').read_text()
names=['btn_weekly','btn_finish_preview','btn_finish_apply','title_weekly','weekly_prize_earned','finish_selected','finish_locked_prize']+[f'finish_need_{i}' for i in (6,18,40)]+[f'weekly_name_{i}' for i in range(4)]+[f'weekly_reward_{i}' for i in range(4)]+[f'finish_name_{i}' for i in range(9)]
for name in names:
 meta=folder/(name+'.png.meta')
 if not meta.exists(): meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
