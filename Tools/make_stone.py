# Natural stone wall, made with maths. Repeats without a seam.
import os
import numpy as np
from PIL import Image
N=1024; rng=np.random.default_rng(7); OUT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/Assets/Art/'
def noise(cell,seed):
    g=np.random.default_rng(seed).random((N//cell,N//cell)).astype(np.float32); g=np.pad(g,3,mode='wrap'); im=Image.fromarray(g).resize((g.shape[1]*cell,)*2,Image.BICUBIC); return np.asarray(im)[3*cell:3*cell+N,3*cell:3*cell+N]
fine=noise(4,1)*.4+noise(8,2)*.3+noise(32,3)*.3; yy,xx=np.mgrid[0:N,0:N].astype(np.float32); X=(xx+(noise(64,4)-.5)*22+(noise(16,5)-.5)*7)%N; Y=(yy+(noise(64,6)-.5)*22+(noise(16,7)-.5)*7)%N
rows=[0]
while rows[-1]<N-46: rows.append(rows[-1]+int(rng.integers(34,84)))
rows[-1]=N; col=np.zeros((N,N,3),np.float32); H=np.zeros((N,N),np.float32)
tones=np.array([[118,106,92],[140,126,106],[96,92,88],[128,120,112],[152,132,102],[106,98,90],[84,82,82]],np.float32)
for a,b in zip(rows,rows[1:]):
    band=(Y>=a)&(Y<b); c=[int(rng.integers(0,60))]
    while c[-1]<c[0]+N-60: c.append(c[-1]+int(rng.integers(46,170)))
    c[-1]=c[0]+N; Xs=(X-c[0])%N+c[0]
    for l,r in zip(c,c[1:]):
        m=band&(Xs>=l)&(Xs<r); e=np.minimum(np.minimum(Xs[m]-l,r-Xs[m]),np.minimum(Y[m]-a,b-Y[m])); h=np.clip((e-2.5)/9,0,1); h=h*h*(3-2*h); H[m]=h*(.7+.3*rng.random())+fine[m]*.22*h
        t=tones[rng.integers(len(tones))]*(.86+.28*rng.random()); col[m]=(t*(.70+.6*fine[m][:,None]))*h[:,None]+np.array([92,88,82])*(.8+.4*fine[m][:,None])*(1-h[:,None])
Image.fromarray(col.clip(0,255).astype(np.uint8)).save(OUT+'stone.png')
gx=(np.roll(H,-1,1)-np.roll(H,1,1))*3.2; gy=(np.roll(H,-1,0)-np.roll(H,1,0))*3.2; n=np.stack([-gx,gy,np.ones_like(H)],-1); n/=np.linalg.norm(n,axis=-1,keepdims=True); Image.fromarray(((n*.5+.5)*255).astype(np.uint8)).save(OUT+'stone_nor.png')
