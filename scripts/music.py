"""Original unaccompanied call-and-response. Render from project root with
numpy, scipy, praat-parselmouth and ffmpeg. Vocal sources are Piper ar_JO
Kareem medium singing syllables (la na li dum ha ma ya lu tak bum)."""
import numpy as np, parselmouth as pm, subprocess
from pathlib import Path
from scipy import signal
from parselmouth.praat import call
R=22050
rng=np.random.default_rng(180)
bank=[]
for f in sorted(Path('scripts/vocal').glob('*.wav')):
    s=pm.Sound(str(f))
    p=s.to_pitch(); t=p.xs()[p.selected_array['frequency']>0]
    bank.append(s.values[0,int((t[0]-.042)*R):int((t[-1]-.014)*R)])
def norm(x):
    return x/(np.mean(x*x)**.5+1e-7)
def taper(x,a=.008,b=.045):
    n,m=int(a*R),min(len(x)//2,int(b*R))
    x=x.copy()
    x[:n]*=np.linspace(0,1,n)**1.4
    x[-m:]*=np.linspace(1,0,m)**1.4
    return x
def sing(idx,midi,dur,formant=1.):
    raw=bank[idx]
    s=pm.Sound(signal.resample(raw,int(len(raw)/formant)),R)
    m=call(s,'To Manipulation',.005,65,420)
    pitch=call(m,'Extract pitch tier')
    call(pitch,'Remove points between',0,s.duration)
    for t in np.linspace(0,1,26):
        glide=-.68*np.exp(-t*20)-.24*t**6+.11*np.sin(32*dur*t)*t
        call(pitch,'Add point',t*s.duration,440*2**((midi+glide-69)/12))
    call([pitch,m],'Replace pitch tier')
    d=call(m,'Extract duration tier')
    call(d,'Add point',s.duration/2,dur/s.duration)
    call([d,m],'Replace duration tier')
    return norm(taper(call(m,'Get resynthesis (overlap-add)').values[0]))
def save(name,x,loud=-19):
    subprocess.run(['ffmpeg','-loglevel','error','-y','-f','f32le','-ar',str(R),'-ac',str(1 if x.ndim==1 else 2),'-i','-','-af',f'highpass=f=65,lowpass=f=9500,loudnorm=I={loud}:TP=-2:LRA=6','-ar','44100','-b:a','144k','public/audio/'+name+'.m4a'],input=(x*.06).astype('float32').tobytes(),check=True)
step=6125
song=np.zeros((32*8*step,2))
def add(at,x,gain,pan=0):
    ix=(round(at*step)+np.arange(len(x)))%len(song)
    song[ix]+=gain*x[:,None]*np.sqrt([1-pan,1+pan])
# Bayati-style second degree, short answers and a contrasting upper phrase
phrases=[
[0,1.5,3,5,3,1.5,0,None],[3,5,7,None,5,3,1.5,None],
[0,None,5,3,1.5,None,0,None],[3,1.5,0,None,None,None,None,None],
[7,7,8,7,5,None,3,5],[7,None,5,3,5,None,3,None],
[5,3,1.5,0,-2,None,1.5,None],[0,None,None,None,None,None,None,None],
[5,None,7,8,10,8,7,None],[5,7,5,None,3,1.5,3,None],
[3,None,5,3,1.5,0,-2,None],[0,None,None,None,3,5,7,None]]
for bar,j in enumerate([0,1,2,3,0,1,6,7,4,5,2,3,4,5,6,7,8,9,10,11,8,9,6,7,0,1,4,5,0,2,6,7]):
    a=bar*8
    for i,n in enumerate(phrases[j]):
        if n is None: continue
        held=i<7 and phrases[j][i+1] is None
        idx=([6,0,2,0,1,0,7,0] if bar%2==0 else [5,2,0,1,7,0,1,0])[i]
        add(a+i+.045*(i%2),sing(idx,51+n+rng.normal(0,.04),.45 if held else .225,1.09),.86 if i%2==0 else .7,-.14)
    if j in [3,7,11]:
        for i,n in enumerate([3,1.5,0]):
            add(a+4+i,sing([1,0,7][i],51+n,.39 if i==2 else .23,.97),.69,.48)
    root=[0,-2,0,0,5,3,-2,0,5,3,-2,0][j]
    for i in ([0,3,4.5,6] if bar%4!=3 else [0,4]):
        add(a+i,sing(3 if i==0 else 9,39+root+(7 if i==6 else 0),.32 if i==0 else .205,.94),.54,.04)
    if bar%8 not in [0,7]:
        for i in [1,3.5,5,7]:
            add(a+i,taper(bank[8][:2200],.001,.035)*22,.3,.31)
    if bar>=4 and bar%4!=3:
        for i in [0,4]:
            add(a+i+.03,sing(7,51+root,.76,1.02),.235,.47)
for delay,g in [(.049,.08),(.081,.055),(.27,.065),(.55,.034)]:
    song+=np.roll(song[:,::-1],int(delay*R),axis=0)*g
save('cairo',song,-18)
# Short vocal rewards, recorded syllables only
for name,notes in [('win',[51,54,56,58,63]),('lose',[54,52.5,51]),('combo_3',[54,58]),('unlock',[51,56,58])]:
    save(name,np.concatenate([sing(0 if i else 6,n,.15 if i<len(notes)-1 else .32,1.12) for i,n in enumerate(notes)]),-22)
