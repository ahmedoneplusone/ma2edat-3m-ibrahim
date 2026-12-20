"""Small home-screen effects and day label matching the web CSS."""
import math,sys,uuid
from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter
import gen_text as t

out=Path(sys.argv[1]);t.OUT=str(out)
t.save('home_day',t.text_img('اليوم',t.BODY,12,t.CREAM,outline=(35,106,22,255),ow=.6,pad=.5))
# Same polygon as the source .spark CSS, drawn at high resolution.
im=Image.new('RGBA',(120,140),(0,0,0,0));d=ImageDraw.Draw(im)
d.polygon([(60,0),(74,50),(120,70),(77,85),(60,140),(46,87),(0,70),(43,50)],fill=(255,255,255,255))
im.save(out/'Web/home-spark.png')
# The web uses a translucent white, blurred, vertically fading steam streak.
w,h=64,256;mask=Image.new('L',(w,h),0);d=ImageDraw.Draw(mask)
for y in range(h):
 alpha=round(200*max(0,math.sin(math.pi*y/(h-1))))
 d.line((w//2,y,w//2,y),fill=alpha,width=max(1,round(w*.32*math.sqrt(max(0,1-((2*y/(h-1))-1)**2)))))
mask=mask.filter(ImageFilter.GaussianBlur(7))
steam=Image.new('RGBA',(w,h),(255,255,255,0));steam.putalpha(mask);steam.save(out/'Web/home-steam.png')
template=(out/'Text/btn_coach.png.meta').read_text()
for f in [out/'Text/home_day.png',out/'Web/home-spark.png',out/'Web/home-steam.png']:
 meta=Path(str(f)+'.meta')
 if not meta.exists():meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
# The map's back icon is the web game's white home SVG.
import cairosvg
svg='''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 64 64" fill="white" stroke-linejoin="round" stroke-linecap="round"><path d="M4 29L29 6Q32 3 35 6L60 29Q63 34 56 34H53V55Q53 59 49 59H39V40H25V59H15Q11 59 11 55V34H8Q1 34 4 29"/></svg>'''
f=out/'Web/home-icon.png';cairosvg.svg2png(bytestring=svg.encode(),write_to=str(f),output_width=256,output_height=256)
meta=Path(str(f)+'.meta')
if not meta.exists():meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
