"""Arabic labels for independent effects, voices and street ambience controls."""
import sys,uuid
from pathlib import Path
import gen_text as t

t.OUT=sys.argv[1]
for key,on,off in [('tog_sound','المؤثرات شغالة','المؤثرات مقفولة'),('tog_voice','الكلام شغال','الكلام مقفول'),('tog_street','صوت الشارع شغال','صوت الشارع مقفول')]:
 t.button(key+'_on',on,w=210,fill=t.GREEN,size=19)
 t.button(key+'_off',off,w=210,fill=t.GREY,ink=t.INK,frame=t.CREAM,size=19)
t.button('btn_more_audio','تفاصيل',w=70,h=30,fill=t.TEAL,size=14)
t.save('title_audio',t.text_img('الأصوات والبطارية',t.DISPLAY,25,t.CREAM))
folder=Path(t.OUT)/'Text'; template=(folder/'btn_coach.png.meta').read_text()
for name in ('tog_voice_on','tog_voice_off','tog_street_on','tog_street_off','btn_more_audio','title_audio'):
 meta=folder/(name+'.png.meta')
 if not meta.exists():meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
