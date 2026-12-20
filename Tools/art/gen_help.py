"""Bake the six how-to-play tips from the web game with the shared Arabic UI font."""
import sys
import uuid
from pathlib import Path
import gen_text as t

t.OUT=sys.argv[1]
t.button('btn_help', 'طريقة اللعب', w=130, h=30, fill=t.TEAL, size=15)
t.button('btn_pause_book', 'دفتر الوصفات', w=130, h=30, fill=t.GREEN, size=15)
t.save('title_help',t.text_img('طريقة اللعب',t.DISPLAY,25,t.CREAM))
tips=[
 'دوس على العيش عشان تفتح رغيف في طبقين فاضيين.',
 'اقلي البطاطس أو الطعمية، ودوس تاني لما تستوي.',
 'اختار الطبق وحط الحشو. الفول لوحده ينفع لطلب طبق فول.',
 'كل علامة شاي بكوباية. دوس على القدرة أو الصينية الفاضية عشان تملاها.',
 'الخس والطماطم والصوصات بعد الحشو، بأي ترتيب.',
 'دوس على الطلب عشان تشوف مكوناته أو تقدّمه لو جاهز.',
]
for i,text in enumerate(tips): t.save(f'help_{i}',t.text_img(text,t.BODY,10,t.INK))
folder=Path(t.OUT)/'Text'
template=(folder/'btn_coach.png.meta').read_text()
for name in ['btn_help','btn_pause_book','title_help']+[f'help_{i}' for i in range(6)]:
 meta=folder/(name+'.png.meta')
 if not meta.exists(): meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
