"""Arabic labels for optional iCloud progress sync."""
import sys,uuid
from pathlib import Path
import gen_text as t

t.OUT=sys.argv[1]
t.button('btn_cloud_settings','السحابة',w=70,h=30,fill=t.TEAL,size=13)
t.button('tog_cloud_on','المزامنة شغالة',w=210,fill=t.GREEN,size=19)
t.button('tog_cloud_off','المزامنة مقفولة',w=210,fill=t.GREY,ink=t.INK,frame=t.CREAM,size=19)
t.save('title_cloud',t.text_img('حفظ التقدّم',t.DISPLAY,25,t.CREAM))
t.save('cloud_note',t.text_img('احفظ تقدّمك على iCloud لو حابب',t.BODY,13,t.INK))
folder=Path(t.OUT)/'Text';template=(folder/'btn_coach.png.meta').read_text()
for name in ('btn_cloud_settings','tog_cloud_on','tog_cloud_off','title_cloud','cloud_note'):
 meta=folder/(name+'.png.meta')
 if not meta.exists():meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
