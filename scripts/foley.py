"""Procedural cart foley. All sources are noise or brief physical impacts."""
import numpy as np, subprocess
from scipy.signal import butter,sosfilt
r=44100
rng=np.random.default_rng(711)
def render(name,duration,events,level=-23):
    mix=np.zeros(int(duration*r))
    for at,length,lo,hi,attack,gain in events:
        x=mix[int(at*r):int((at+length)*r)]
        t=np.arange(len(x))/r
        y=sosfilt(butter(2,[lo,hi],fs=r,btype='band',output='sos'),rng.normal(size=len(x)))
        x+=gain*y/y.std()*np.minimum(1,t/attack)*np.exp(-5*t/length)*np.minimum(1,(length-t)*500)
    subprocess.run(['ffmpeg','-loglevel','error','-y','-f','f32le','-ar',str(r),'-ac','1','-i','-','-af',f'loudnorm=I={level}:TP=-3:LRA=5','-ar',str(r),'-b:a','96k','public/audio/'+name+'.m4a'],input=(mix*.07).astype('float32').tobytes(),check=True)
def knock(at,hz,gain=1):
    return (at,.09,hz*.88,hz*1.13,.001,gain)
render('button',.13,[knock(0,580),knock(.026,940,.35)])
render('place',.25,[knock(.04,183),knock(.05,810,.32),(.0,.19,700,2600,.032,.28)])
render('serve',.36,[(0,.3,400,2500,.078,.5),knock(.156,340),knock(.17,1520,.25)])
render('cut',.32,[(.001,.17,900,7500,.013,.58),(.09,.19,1400,6400,.02,.5),knock(.135,300)])
render('coin',.32,[knock(0,2320),knock(.046,3370,.8),knock(.067,1410,.5)],-28)
render('tick',.14,[knock(.008,1120),knock(.022,485,.45)],-27)
render('ready',.39,[knock(0,1040),knock(.117,1590),(.12,.24,1980,2040,.004,.25)],-25)
render('wrong',.25,[knock(.006,235),knock(.104,178)],-23)
render('trash',.33,[(0,.27,290,3300,.036,.5),knock(.13,244),knock(.195,180,.54)])
render('burnt',.56,[(0,.52,270,4800,.052,.95),knock(.025,120),(.17,.32,3200,7300,.019,.55)])
render('bite',.38,[(0,.28,530,7200,.016,.4)]+[(.015+i*.009,.031,740,8500,.001,rng.uniform(.15,.95)) for i in range(17)],-28)
for name,d in [('pour',.45),('scoop',.26),('boil',.76)]:
    render(name,d,[(0,d,300,3400,.055,.24)]+[knock(i*.014,rng.uniform(360,1450),rng.uniform(.2,.6)) for i in range(int((d-.09)/.014))],-25)
