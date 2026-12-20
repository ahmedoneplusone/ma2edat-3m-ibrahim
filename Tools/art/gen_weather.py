"""Rasterize the weather shapes in the web game's src/weather.ts for Unity animation."""
import sys,uuid
from pathlib import Path
import cairosvg

out=Path(sys.argv[1])/'Web';out.mkdir(parents=True,exist_ok=True)
template=(Path(sys.argv[1])/'Text'/'btn_coach.png.meta').read_text()
def svg(name,body,width,height,view):
 data=f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{view}">{body}</svg>'
 cairosvg.svg2png(bytestring=data.encode(),write_to=str(out/(name+'.png')),output_width=width,output_height=height)
 meta=out/(name+'.png.meta')
 if not meta.exists():meta.write_text(template.replace('f3c2d4c2773c4981bd6ca7e1d75940c6',uuid.uuid4().hex))
for z in range(3):
 lines=''.join('M%d %dl-6 %d'%((i*137+z*193)%1570,(i*89+z*79)%450,14+z*6) for i in range(70))
 svg('weather-rain-'+str(z),f'<path d="{lines}" opacity="{.3+z*.11}" stroke="#eefaff" stroke-linecap="round" stroke-width="{2+z*.6}" fill="none"/>',1500,450,'0 0 1500 450')
for name,color in [('mist','#f8f5ea'),('summer','#ffcf64')]:
 svg('weather-haze-'+name,f'<defs><radialGradient id="h"><stop stop-color="{color}" stop-opacity=".65"/><stop offset="1" stop-color="#fff4dc" stop-opacity="0"/></radialGradient></defs><ellipse cx="0" cy="0" rx="640" ry="250" fill="url(#h)"/>',768,300,'-640 -250 1280 500')
for name,color in [('spring','#ffadd1'),('gold','#ffc149'),('green','#94ae45')]:
 svg('weather-leaf-'+name,f'<path d="M-12 0Q0 -14 12 0Q0 9 -12 0" fill="{color}" stroke="#946333" stroke-width="1"/>',112,108,'-14 -16 28 27')
svg('weather-ripple','<ellipse cx="16" cy="3" rx="15" ry="2" fill="none" stroke="#fff8dd" stroke-width="2"/>',128,32,'0 -1 32 8')
