import subprocess, numpy as np, glob, os
SR = 44100
U = '/mnt/user-data/uploads/'
def load(f):
    raw = subprocess.run(['ffmpeg','-loglevel','error','-i',f,'-af','highpass=f=70','-f','s16le','-ac','1','-ar',str(SR),'-'],capture_output=True).stdout
    return np.frombuffer(raw,'<i2').astype(float)/32768
def quiet_point(x, t, span=0.18):
    """the quietest 20 ms window within +-span of t"""
    w = int(0.02*SR); best=None
    for c in range(int((t-span)*SR), int((t+span)*SR), int(0.005*SR)):
        if c < 0 or c+w > len(x): continue
        e = np.mean(x[c:c+w]**2)
        if best is None or e < best[0]: best=(e, c+w//2)
    return best[1]/SR
def trim(x, thr_db=-38):
    w = int(0.01*SR)
    env = np.array([np.sqrt(np.mean(x[i:i+w]**2)) for i in range(0, len(x)-w, w)])
    db = 20*np.log10(env+1e-9)
    on = np.where(db > thr_db)[0]
    a = max(0, on[0]*w - int(0.03*SR)); b = min(len(x), (on[-1]+1)*w + int(0.08*SR))
    return x[a:b]
def save(name, x):
    x = trim(x)
    f = int(0.012*SR); x = x.copy(); x[:f] *= np.linspace(0,1,f)
    f = int(0.06*SR); x[-f:] *= np.linspace(1,0,f)
    pcm = (np.clip(x,-1,1)*32767).astype('<i2').tobytes()
    tmp = f'/tmp/uncle/{name}.wav'
    subprocess.run(['ffmpeg','-y','-loglevel','error','-f','s16le','-ar',str(SR),'-ac','1','-i','-', tmp], input=pcm, check=True)
    # loudness to -16 LUFS (two-pass loudnorm is overkill for 2-8 s clips; one pass with a true-peak ceiling)
    subprocess.run(['ffmpeg','-y','-loglevel','error','-i',tmp,'-af','loudnorm=I=-16:TP=-1.5:LRA=11','-ar',str(SR),'-c:a','libvorbis','-q:a','6', f'/tmp/uncle/out/{name}.ogg'], check=True)
    print(name, f"{len(x)/SR:.2f}s")
os.makedirs('/tmp/uncle/out', exist_ok=True)
short = load(glob.glob(U+'f0d57f1a*')[0])
med = load(glob.glob(U+'4ab4858f*')[0])
lng = load(glob.glob(U+'58425e43*')[0])
save('ya_waly', short)
c1 = quiet_point(med, 1.70); save('ya_waly_1', med[:int(c1*SR)])
c2 = quiet_point(lng, 1.68); save('ya_waly_2', lng[:int(c2*SR)])
c3 = quiet_point(med, 3.14); save('kol_elneam', med[:int(c3*SR)])
c4 = quiet_point(lng, 2.86); save('kol_elneam_1', lng[:int(c4*SR)])
save('madad', med)
save('madad_long', lng)
print('cuts', c1, c2, c3, c4)
