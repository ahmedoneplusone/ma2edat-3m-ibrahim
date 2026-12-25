import numpy as np,soundfile as sf,subprocess,re
from scipy.signal import resample_poly,stft
MU='/home/claude/ma2edat-3m-ibrahim/Assets/_Game/Resources/Audio/Music/'
def lufs(p,pre=''):
    e=subprocess.run(['ffmpeg','-hide_banner','-i',p,'-af',pre+'ebur128=peak=true','-f','null','-'],capture_output=True,text=True).stderr
    return float(re.findall(r'I:\s+(-?[\d.]+)',e)[-1]),float(re.findall(r'Peak:\s+(-?[\d.]+)',e)[-1])
PH='highpass=f=450:p=2,highpass=f=300:p=1,'
for n in('menu','day1','day2'): print('old',n,lufs(MU+n+'.ogg'),'phone',lufs(MU+n+'.ogg',PH)[0])
CUT={'menu':(3,12.89,80.97),'menu2':(2,1.65,83.45),'day1':(4,2.14,43.07),'day2':(1,3.62,124.13)}
for name,(t,a,b) in CUT.items():
    x,sr=sf.read(f'out/take{t}_clean.wav'); m=x.mean(1); A=int(a*sr); B=int(b*sr); W=int(1.2*sr); R=int(.12*sr)
    ref=m[max(0,A-W):A+W]; off=A-max(0,A-W)
    # slide the end so that its waveform lies on the start's
    seg=m[B-off-R:B-off-R+len(ref)+2*R]; seg=np.pad(seg,(0,max(0,len(ref)+2*R-len(seg))))
    c=np.correlate(seg,ref,'valid')
    e=np.sqrt(np.convolve(seg**2,np.ones(len(ref)),'valid')*(ref**2).sum()); q=c/e; s=int(np.argmax(q)); B2=B-R+s
    F=min(int(.9*sr),A); w=np.sin(np.linspace(0,np.pi/2,F))[:,None]; co=max(0,q[s])
    y=x[A:B2].copy(); g=1/np.sqrt(1+2*co*w*np.cos(np.linspace(0,np.pi/2,F))[:,None])   # keep the level through the join
    y[-F:]=(y[-F:]*np.cos(np.linspace(0,np.pi/2,F))[:,None]+x[A-F:A]*w)*g
    # gentle voice EQ in a circle, so that the join stays seamless
    n=len(y); f=np.fft.rfftfreq(n,1/sr); lf=np.log2(np.maximum(f,1)/1)
    db=-9.0/(1+(np.maximum(f,1)/300)**3)+7.5*np.exp(-.5*((lf-np.log2(950))/.85)**2)+4*np.exp(-.5*((lf-np.log2(2600))/.6)**2)-7/(1+(5200/np.maximum(f,1))**6)
    G=10**(db/20)/np.sqrt(1+(72/np.maximum(f,1))**8)
    y=np.fft.irfft(np.fft.rfft(y,axis=0)*G[:,None],n,axis=0)
    # soft squeeze on three turns of the loop, keep the middle one: the join is squeezed like everywhere else
    y*=10**((-17-20*np.log10(np.sqrt((y**2).mean())))/20)
    sf.write('/tmp/t.wav',np.concatenate([y,y,y]),sr,subtype='FLOAT')
    subprocess.run(['ffmpeg','-v','error','-y','-i','/tmp/t.wav','-af','acompressor=threshold=-20dB:ratio=2.2:attack=25:release=260:knee=6:makeup=1','-c:a','pcm_f32le','/tmp/t2.wav'],check=True)
    y=sf.read('/tmp/t2.wav')[0][n:2*n]; sf.write('/tmp/t.wav',y,sr,subtype='FLOAT')
    ph=lufs('/tmp/t.wav',PH)[0]; I=lufs('/tmp/t.wav')[0]; g=min(-21.5-ph,-15.0-I)
    lim=f'volume={g}dB,alimiter=limit=0.84:attack=4:release=80:level=false'
    sf.write('/tmp/t.wav',np.concatenate([y,y,y]),sr,subtype='FLOAT')
    subprocess.run(['ffmpeg','-v','error','-y','-i','/tmp/t.wav','-af',lim,'-c:a','pcm_f32le','/tmp/t2.wav'],check=True)
    y=sf.read('/tmp/t2.wav')[0][n:2*n]
    sf.write(f'final/{name}.wav',y,sr,subtype='PCM_24')
    # the join: compare its jump with ordinary moments
    z=np.concatenate([y[-3*sr:],y[:3*sr]]).mean(1); _,tt,Z=stft(z,sr,nperseg=2048,noverlap=1536); d=np.maximum(0,np.diff(np.log1p(300*abs(Z)),axis=1)).sum(0); mid=(tt[1:]>2.9)&(tt[1:]<3.1)
    r=lambda v:20*np.log10(np.sqrt((v**2).mean())+1e-9)
    print(f'{name} take{t} {n/sr:.1f}s match {co:.2f} shift {(B2-B)/sr*1000:.0f}ms gain {g:.1f}dB; join jump {d[mid].max():.0f} vs p95 {np.percentile(d[~mid],95):.0f} max {d[~mid].max():.0f}; level round the join {r(y[-sr*2:-sr]):.1f} {r(y[-sr:]):.1f} | {r(y[:sr]):.1f} {r(y[sr:2*sr]):.1f}; sample step {abs(y[0]-y[-1]).max():.4f}; loud {lufs(f"final/{name}.wav")} phone {lufs(f"final/{name}.wav",PH)[0]}')
