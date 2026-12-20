"""Create the Arabic recipe-book labels using the same shaping and cart-sign style as gen_text."""
import os
import sys
from pathlib import Path
import uuid
import gen_text as t

t.OUT = sys.argv[1]
t.button('btn_book', 'وصفات', w=98, fill=t.TEAL, size=18)
t.button('btn_book_prev', 'السابق', w=90, h=32, fill=t.TEAL, size=15)
t.button('btn_book_next', 'التالي', w=90, h=32, fill=t.GREEN, size=15)
t.button('btn_book_close', 'رجوع', w=90, h=32, fill=t.RED, size=15)
t.save('title_book', t.text_img('دفتر الوصفات', t.DISPLAY, 25, t.CREAM))
names = {'foul':'ساندوتش فول', 'fries':'ساندوتش بطاطس', 'tea':'كوباية شاي', 'foulT':'فول بالطماطم', 'egg':'بيضة مسلوقة', 'mix':'فول وبطاطس', 'foulEgg':'فول بالبيض', 'bowl':'طبق فول', 'falafel':'ساندوتش طعمية', 'foulA':'فول بالطحينة', 'friesH':'بطاطس بالشطة', 'falafelAH':'طعمية بالطحينة والشطة', 'foulL':'فول بالخس', 'falafelAL':'طعمية بالطحينة والخس', 'foulLT':'فول بالخس والطماطم', 'aubergine':'باذنجان مقلي', 'cheese':'جبنة قديمة', 'pickles':'مخلّل', 'mint':'شاي بالنعناع', 'oilbeans':'فول بالزيت الحار', 'shakshuka':'شكشوكة', 'stuffed':'طعمية محشية', 'moussaka':'مسقعة', 'alex':'فول إسكندراني', 'sahlab':'سحلب'}
for key, name in names.items(): t.save('book_' + key, t.text_img(name, t.BODY, 14, t.INK))
for rank, label in enumerate(['بتتعلّم', 'صنايعي', 'أسطى', 'معلّم']): t.save('mastery_' + str(rank), t.text_img(label, t.BODY, 12, t.INK))
# Existing Unity import settings match the other text sprites; only each asset GUID is unique.
folder = Path(t.OUT) / 'Text'
template = (folder / 'btn_coach.png.meta').read_text()
for name in ['btn_book','btn_book_prev','btn_book_next','btn_book_close','title_book'] + ['book_' + k for k in names] + ['mastery_' + str(i) for i in range(4)]:
    meta = folder / (name + '.png.meta')
    if not meta.exists(): meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6', uuid.uuid4().hex))
