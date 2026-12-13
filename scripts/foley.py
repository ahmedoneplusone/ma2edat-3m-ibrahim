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
render('brush',.24,[(0,.24,610,2300,.068,.45),(.034,.16,3000,6000,.037,.12)],-31)
render('softbite',.27,[knock(.01,390,.48),(.016,.13,500,1300,.006,.28),knock(.05,770,.14),(.065,.17,700,4100,.012,.25)],-26)
render('sip',.365,[(0,.32,1300,3300,.075,.23),(.02,.28,350,900,.08,.45)]+[knock(.042+i*.019,565+i*40,rng.uniform(.18,.45)) for i in range(10)],-26)
render('swallow',.22,[knock(.016,369,.53),knock(.036,237,.93),knock(.073,173,.51),(.047,.158,540,1700,.018,.24)],-29)
