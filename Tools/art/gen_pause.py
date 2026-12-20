"""Shaped Arabic labels for the web game's leave/retry confirmation."""
import sys,uuid
from pathlib import Path
import gen_text as t

t.OUT=sys.argv[1]
t.save('title_leave_retry',t.text_img('تعيد اليوم؟',t.DISPLAY,26,t.CREAM))
t.save('title_leave_map',t.text_img('ترجع للرئيسية؟',t.DISPLAY,26,t.CREAM))
t.save('leave_note_retry',t.text_img('لو بدأت من جديد، هتخسر طلبات وفلوس اليوم ده.',t.BODY,14,t.INK))
t.save('leave_note_map',t.text_img('لو خرجت، هتخسر طلبات وفلوس اليوم ده.',t.BODY,14,t.INK))
t.button('btn_leave_retry','ابدأ من جديد',w=140,fill=t.RED,size=18)
t.button('btn_leave_map','اخرج',w=140,fill=t.RED,size=19)
t.button('btn_leave_continue','كمّل اللعب',w=140,fill=t.GREEN,size=19)
folder=Path(t.OUT)/'Text';template=(folder/'btn_coach.png.meta').read_text()
for name in ('title_leave_retry','title_leave_map','leave_note_retry','leave_note_map','btn_leave_retry','btn_leave_map','btn_leave_continue'):
 meta=folder/(name+'.png.meta')
 if not meta.exists():meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
