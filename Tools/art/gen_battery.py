"""Arabic labels for the optional battery-saving setting."""
import sys,uuid
from pathlib import Path
import gen_text as t

t.OUT=sys.argv[1]
t.button('tog_battery_on','توفير البطارية شغال',w=210,fill=t.GREEN,size=18)
t.button('tog_battery_off','توفير البطارية مقفول',w=210,fill=t.GREY,ink=t.INK,frame=t.CREAM,size=18)
t.save('title_audio',t.text_img('الأصوات والبطارية',t.DISPLAY,25,t.CREAM))
folder=Path(t.OUT)/'Text';template=(folder/'btn_coach.png.meta').read_text()
for name in ('tog_battery_on','tog_battery_off'):
 meta=folder/(name+'.png.meta')
 if not meta.exists():meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
