import torch,numpy as np,subprocess,sys,time,soundfile as sf
from demucs.pretrained import get_model
from demucs.apply import apply_model
torch.set_num_threads(2)
bag=get_model('htdemucs_ft'); src=bag.sources; print(src,len(bag.models),bag.weights,flush=True)
pick={}
for i,s in enumerate(src):
    for m,w in zip(bag.models,bag.weights):
        if w[i]==1.: pick[s]=m
for t in map(int,sys.argv[1:]):
    r=subprocess.run(['ffmpeg','-v','quiet','-i',f'in/take{t}.mp3','-f','f32le','-ac','2','-ar','44100','-'],capture_output=True).stdout
    x=torch.from_numpy(np.frombuffer(r,np.float32).reshape(-1,2).T.copy()); ref=x.mean(0); mu,sd=ref.mean(),ref.std()
    y=((x-mu)/sd)[None]; t0=time.time()
    for s in ('drums','bass'):
        with torch.no_grad(): o=apply_model(pick[s],y,shifts=1,split=True,overlap=.25,device='cpu')[0]
        a=(o[src.index(s)]*sd).numpy().T   # no mu: it belongs to the mix
        sf.write(f'out/take{t}_{s}.wav',a,44100,subtype='FLOAT'); print(t,s,round(time.time()-t0),flush=True)
