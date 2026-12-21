"""Arabic labels for the web game's end-of-shift receipt."""
import sys,uuid
from pathlib import Path
from PIL import Image
import gen_text as t

t.OUT=sys.argv[1]
t.button('btn_receipt','الحساب',w=70,h=30,fill=t.TEAL,size=14)
t.save('title_receipt',t.text_img('حساب الوردية',t.DISPLAY,25,t.CREAM))
t.save('receipt_top',t.text_img('الأكثر مبيعًا',t.BODY,12,t.INK))
t.save('receipt_empty',t.text_img('مفيش مبيعات المرة دي',t.BODY,13,t.INK))
t.save('receipt_none',t.text_img('—',t.BODY,13,t.INK))
t.save('receipt_seconds',t.text_img('ث',t.BODY,13,t.INK))
for i,label in enumerate(('طلبات كاملة','متوسط وقت التقديم','حصص اتحرقت أو اترمت','البقشيش','طلبات سريعة','إجمالي العملات')):
 t.save(f'receipt_row_{i}',t.text_img(label,t.BODY,11,t.INK))
folder=Path(t.OUT)/'Text'
# The lower dot of the existing HUD colon has exactly the same font, shadow and canvas alignment.
colon=Image.open(sys.argv[2]).convert('RGBA')
colon.paste((0,0,0,0),(0,0,colon.width,colon.height * 57 // 100))
colon.save(folder/'latin_dot.png')
template=(folder/'btn_coach.png.meta').read_text()
names=['btn_receipt','title_receipt','receipt_top','receipt_empty','receipt_none','receipt_seconds','latin_dot']+[f'receipt_row_{i}' for i in range(6)]
for name in names:
 meta=folder/(name+'.png.meta')
 if not meta.exists():meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
