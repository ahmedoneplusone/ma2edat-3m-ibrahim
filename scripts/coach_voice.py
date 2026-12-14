"""Render optional Cairene guide clips. No credentials are copied to app assets."""
from pathlib import Path
from cast import generate
import os, subprocess, sys

lines = {
 'bread':'يلا يا بطل، افتح رغيف كده!',
 'foul':'خد كبشة فول يا معلم!',
 'fries':'يلا نقلي البطاطس!',
 'falafel':'نزّل الطعمية في الزيت!',
 'egg':'يلا نسلق البيض!',
 'tea':'حط البرّاد عالنار الأول يا معلم!',
 'wait':'استنى عليها شوية لحد ما تستوي.',
 'boil':'استنى الميّه تغلي.',
 'pour':'صبّ الشاي يا بطل!',
 'serve':'دوس عالصحّ الأخضر وقدّم الطلب!',
 'take':'دوس تاني، وانقلها للطبق!',
 'plate':'اختار الطبق المنوّر.',
 'tomato':'حطّ الطماطم جوّه الرغيف.',
 'lettuce':'زوّد حتّة خس كده!',
 'tahini':'رشّة طحينة يا فنّان!',
 'chili':'شوية شطّة بقى!',
 'refill':'فضيت! دوس عليها عشان نملّاها.',
 'feature':'دوس على أكلة النهارده!',
 'great':'الله ينوّر عليك يا فنّان!',
}
if __name__=='__main__':
 if not os.getenv('GEMINI_API_KEY'):sys.exit('GEMINI_API_KEY is required for recording')
 for cue,line in lines.items():
  path=Path('public/audio')/('coach_'+cue+'.m4a')
  if path.exists():continue
  raw=generate('Puck','Adult Egyptian male cook teaching a friend, warm and mischievous','order',line)
  out=path.with_suffix('.tmp.m4a')
  subprocess.run(['ffmpeg','-v','error','-y','-i','pipe:0','-af','highpass=f=85,loudnorm=I=-17:TP=-2:LRA=6','-ar','32000','-ac','1','-b:a','96k',str(out)],input=raw,check=True)
  out.replace(path)
