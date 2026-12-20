"""Arabic labels for the web game's individual volume sliders."""
import sys,uuid
from pathlib import Path
import gen_text as t

t.OUT=sys.argv[1]
t.button('btn_volume','المستوى',w=70,h=30,fill=t.TEAL,size=13)
t.save('title_volume',t.text_img('مستويات الصوت',t.DISPLAY,25,t.CREAM))
for key,name in [('music','الموسيقى'),('voice','الكلام'),('effects','المؤثرات'),('street','الشارع')]:
 t.save('volume_'+key,t.text_img(name,t.BODY,13,t.INK))
folder=Path(t.OUT)/'Text';template=(folder/'btn_coach.png.meta').read_text()
for name in ('btn_volume','title_volume','volume_music','volume_voice','volume_effects','volume_street'):
 meta=folder/(name+'.png.meta')
 if not meta.exists():meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
