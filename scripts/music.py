"""Render a 16-bar instrumental in D Hijaz with a maqsum rhythm. Requires numpy and ffmpeg."""
import numpy as np, subprocess
rate=44100
step=6300
rng=np.random.default_rng(3)
song=np.zeros(16*16*step)
def add(pos,signal):
    start=int(pos*step)
    idx=np.arange(len(signal))+start
    song[idx%len(song)]+=signal
def pluck(pos,n,volume=1):
    t=np.arange(rate)/rate
    f=146.8324*2**(n/12)
    wave=t*2*np.pi*f
    sig=0
    for k in range(1,10):
        sig+=np.sin(k*wave*(1+.00014*k)+.22*np.exp(-90*t))*np.exp(-t*(5+2*k))*np.sin(.9*k)/k
    sig*=np.minimum(1,t*750)
    add(pos,volume*sig)
def drum(pos,kind,v):
    t=np.arange(rate//3)/rate
    hiss=rng.normal(size=len(t))
    if kind=='d':
        y=np.sin(t*610+6*(1-np.exp(-120*t)))*np.exp(-14*t)+hiss*.16*np.exp(-100*t)
    elif kind=='k':
        y=(.32*np.sin(2800*t)+.16*np.sin(4410*t)+.42*hiss)*np.exp(-42*t)
    else:
        y=np.diff(hiss,prepend=0)*.19*np.exp(-60*t)
    add(pos,v*y*np.minimum(1,t*2000))
mel=[
{0:12,3:16,4:17,6:19,8:17,10:16,11:13,12:12},
{0:7,2:8,4:7,7:12,10:13,12:12},
{0:17,2:19,3:20,5:19,6:17,8:16,10:13,12:16,14:17},
{0:16,3:13,4:12,8:7,11:13,12:12},
{0:19,3:19,4:20,6:19,8:17,11:16,12:17,14:19},
{0:20,2:22,4:24,7:22,8:20,10:19,12:17},
{0:16,2:17,4:19,6:17,8:16,11:13,12:12,14:13},
{0:16,3:13,4:12,10:7,12:8,14:7}]
for bar in range(16):
    o=bar*16
    for j,v in enumerate('d.k...k.d...k...'):
        if v!='.':drum(o+j,v,.69)
        elif j%2==1:drum(o+j+.06,'s',.5)
    if bar%4==3:drum(o+15,'k',.33)
    bass=[0,0,5,0,0,5,1,0][bar%8]-12
    for j in [0,6,8,12]:
        pluck(o+j,bass if j!=6 else bass+7,.67)
    for j,n in mel[bar%8].items():
        pluck(o+j,n,.55)
        pluck(o+j+.045,n+.065,.3)
        if bar>=8:pluck(o+j+.1,n-12,.31)
    if bar%2:pluck(o+14,24,.23)
song=song+.13*np.roll(song,3*step)+.075*np.roll(song,5*step)
samples=(np.tanh(song*.73)*30000).astype('<i2')
subprocess.run(['ffmpeg','-v','error','-y','-f','s16le','-ar',str(rate),'-ac','1','-i','-','-b:a','128k','public/audio/cairo.m4a'],input=samples.tobytes(),check=True)
