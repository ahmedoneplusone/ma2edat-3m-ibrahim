"""Render original voice auditions outside the app. Never ship a key or an unreviewed take."""
import base64,json,os,sys,urllib.request,subprocess
from pathlib import Path

# Atlas order. Two greetings, one reaction after eating, one on leaving hungry.
roles = [
 ("Puck","teenage boy","صباح العسل","عامل إيه يا عم إبراهيم؟","عاش يا كبير","طب أنا ماشي"),
 ("Zephyr","young woman","صباح الورد","إزيك يا معلم؟","تسلم إيدك","اتأخرت عليا"),
 ("Achird","jovial man","منوّر يا عم إبراهيم","إيه الحلاوة دي؟","يا سلام","يا عم بقى"),
 ("Gacrux","older woman","صباح الخير يا ابني","إزيك يا غالي؟","تعيش يا ابني","كده يا ابني؟"),
 ("Zubenelgenubi","teenage boy","إيه الأخبار؟","صباح الفل يا ريس","مية مية","هتأخر كده"),
 ("Leda","teenage girl","صباح الجمال","لو سمحت يا عمو","تحفة","يا خسارة"),
 ("Orus","middle aged man","صباحك زي الفل","إزيك يا باشا؟","تسلم يا ريس","طوّلت أوي"),
 ("Sulafat","adult woman","صباح الفل","إزيك يا عم إبراهيم؟","الله ينور","كل ده؟"),
 ("Fenrir","young boy","صباحو يا معلم","حبيبي يا عم إبراهيم","جامد أوي","فين طلبي؟"),
 ("Algenib","elderly man","سلام عليكم","ربنا يقوّيك","الله يكرمك","معلش بقى"),
 ("Aoede","warm adult woman","صباح الهنا","منوّر الحتة","يسلموا","أنا مستعجلة"),
 ("Sadachbia","construction worker, male","صباح النشاط","جعان يا معلم","الله عليك","الوردية بدأت"),
 ("Charon","hurried male driver","بسرعة يا ريّس، ورايا مشوار",None,"تمام كده","العربية مستنية"),
 ("Rasalgethi","soft spoken older man","لقمة لله","حاجة لله يا ابني","ربنا يبارك لك",None),
]
def lines():
 for face,(voice,role,*words) in enumerate(roles):
  for i,(moment,line) in enumerate(zip(['order','order','happy','angry'],words)):
   if line:yield f'v{face}_{moment}_{i}',voice,role,moment,line

def generate(voice,role,moment,line):
 style=f'Native Cairene Egyptian colloquial Arabic. {role} at a breakfast cart. Short, brisk delivery, under 1.6 seconds, conversational, close mic, no music. '+dict(order='Big smile, excited to see a friend, buoyant pitch and quick rhythm.',happy='Comic burst of surprise after a delicious bite, laugh in your voice!',angry='Playful mock outrage with a wink. No sadness or shouting.')[moment]
 payload=dict(model='gemini-3.8-flash-tts',input=[dict(type='user_input',content=[dict(type='text',text=line,annotations=[dict(type='speech_metadata',style=style)])])],response_format=dict(type='audio'),generation_config=dict(speech_config=[dict(voice=voice)]))
 req=urllib.request.Request('https://generativelanguage.googleapis.com/v1beta/interactions',data=json.dumps(payload).encode(),headers={'Content-Type':'application/json','x-goog-api-key':os.environ['GEMINI_API_KEY']})
 with urllib.request.urlopen(req,timeout=90) as r: result=json.load(r)
 return base64.b64decode(next(c['data'] for s in result['steps'] if s['type']=='model_output' for c in s['content'] if c['type']=='audio'))

if __name__=='__main__':
 for name,voice,role,moment,line in lines():
  if len(sys.argv)==1: print(name,voice,line); continue
  if name not in sys.argv[1:]:continue
  out=Path('output/auditions')/(name+'.m4a')
  out.parent.mkdir(parents=True,exist_ok=True)
  if out.exists():continue
  subprocess.run(['ffmpeg','-v','error','-i','pipe:0','-af','highpass=f=85,loudnorm=I=-17:TP=-2:LRA=6','-ar','32000','-ac','1','-b:a','96k',str(out)],input=generate(voice,role,moment,line),check=True)
