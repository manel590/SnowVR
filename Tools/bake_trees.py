"""Turns the real Poly Haven fir trees (1-2 million triangles each) into light snowy trees for the headset:
photos of 8 slices around the trunk and 7 branch layers from above, plus the measurements to put them back together."""
import json,os,sys,urllib.request
import numpy as np
from PIL import Image
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__))); SRC=R+r'\Tools\source\fir'; OUT=R+r'\Assets\ThirdParty\PolyHaven\Trees'
os.makedirs(OUT,exist_ok=True)
ap=SRC+r'\textures\alpha.png'
if not os.path.exists(ap):
    q=lambda u: urllib.request.urlopen(urllib.request.Request(u,headers={'User-Agent':'GameAssetFetcher/1.0'}),timeout=300).read()
    u=json.loads(q('https://api.polyhaven.com/files/fir_sapling_medium'))['twigs_alpha']['2k']['png']['url']; assert u.startswith('https://dl.polyhaven.org/'); open(ap,'wb').write(q(u))
g=json.load(open(SRC+r'\fir.gltf')); buf=np.memmap(SRC+r'\fir_sapling_medium.bin',np.uint8,'r')
def acc(i):
    a=g['accessors'][i]; v=g['bufferViews'][a['bufferView']]; n={'VEC3':3,'VEC2':2,'SCALAR':1}[a['type']]; t={5126:np.float32,5123:np.uint16,5125:np.uint32}[a['componentType']]
    x=np.frombuffer(buf[v.get('byteOffset',0)+a.get('byteOffset',0):][:a['count']*n*np.dtype(t).itemsize].tobytes(),t); return x.reshape(-1,n) if n>1 else x
twig=np.asarray(Image.open(SRC+r'\textures\fir_sapling_medium_twigs_diff_2k.jpg').convert('RGB'),np.float32)/255
al=Image.open(ap); al=np.asarray(al.convert('L') if al.mode!='I;16' else al.point(lambda x:x/256).convert('L'),np.float32)/255
bark=np.asarray(Image.open(SRC+r'\textures\fir_sapling_medium_branches_diff_2k.jpg').convert('RGB'),np.float32)/255
print('alpha',al.shape,al.mean())
rng=np.random.default_rng(5)
def noise3(p,s,seed):
    q=np.floor(p/s).astype(np.int64); f=p/s-q; f=f*f*(3-2*f); out=0
    for dx in (0,1):
        for dy in (0,1):
            for dz in (0,1):
                h=(q[:,0]+dx)*73856093^(q[:,1]+dy)*19349663^(q[:,2]+dz)*83492791^seed*2654435761
                h=((h^(h>>13))*1274126177)&0x7fffffff
                out=out+(h%10007/10007.)*np.abs(1-dx-f[:,0])*np.abs(1-dy-f[:,1])*np.abs(1-dz-f[:,2])
    return out.astype(np.float32)
def shoot(w,h,px,py,dep,col):
    ok=(px>=0)&(px<w)&(py>=0)&(py<h); px,py,dep,col=px[ok].astype(np.int64),py[ok].astype(np.int64),dep[ok],col[ok]
    o=np.argsort(dep,kind='stable'); im=np.zeros((h,w,4),np.float32); k=py[o]*w+px[o]; f=im.reshape(-1,4); f[k,:3]=col[o]; f[k,3]=1
    return im
def half(im):
    a=im.reshape(im.shape[0]//2,2,im.shape[1]//2,2,4); al=a[...,3:].sum((1,3)); c=(a[...,:3]*a[...,3:]).sum((1,3))/np.maximum(al,1e-6); return np.concatenate([c,al/4],-1)
meta=[]; RAW=[]
for ti,m in enumerate(g['meshes']):
    P,C=[],[]
    for pi,pr in enumerate(m['primitives'][:2]):
        v,n,uv,ix=acc(pr['attributes']['POSITION']),acc(pr['attributes']['NORMAL']),acc(pr['attributes']['TEXCOORD_0']),acc(pr['indices']).reshape(-1,3).astype(np.int64)
        N=5 if pi else 300
        for _ in range(N):
            r=np.sqrt(rng.random(len(ix),np.float32)); s=rng.random(len(ix),np.float32); w=np.stack([1-r,r*(1-s),r*s],1)
            p=(v[ix]*w[...,None]).sum(1); t=(uv[ix]*w[...,None]).sum(1)
            if pi==0: t=t*np.array([1.2,.1])+np.array([0,.9])
            tex=twig if pi else bark; y=(np.mod(t[:,1],1)*tex.shape[0]).astype(int)%tex.shape[0]; x=(np.mod(t[:,0],1)*tex.shape[1]).astype(int)%tex.shape[1]
            c=tex[y,x]
            if pi: k=al[y*al.shape[0]//tex.shape[0],x*al.shape[1]//tex.shape[1]]>.45; p,c=p[k],c[k]
            P.append(p.astype(np.float32)); C.append(c.astype(np.float32))
    RAW.append((np.concatenate(P),np.concatenate(C)))
def grow(ti):
    """A thick forest fir: all three real trees grown together, branches pulled down by snow, wide below and pointed on top."""
    H=[9.0,8.2,7.0][ti]; P,C=[],[]
    for j in range(3):
        for c in range(2):
            p,col=RAW[(ti+j)%3]; keep=rng.random(len(p))<.75; p,col=p[keep],col[keep]; a=1.1*j+2.7*c+ti
            y=p[:,1]/p[:,1].max(); y=np.clip(y*(1-.07*c-.03*j)-.05*c,0,None); r=np.hypot(p[:,0],p[:,2]); th=np.arctan2(p[:,2],p[:,0])+a
            env=(.10+1.02*(1-y)**.85); r2=r*np.clip(env*1.05,.12,1.0)*H/8.5
            tr=r<.09; r2=np.where(tr,r*1.6*(1.05-y),r2); yy=y*H-np.where(tr,0,.16*r2**1.6)
            P.append(np.stack([r2*np.cos(th),yy,r2*np.sin(th)],1).astype(np.float32)); C.append(col*np.array([.62,.74,.72],np.float32))
    P,C=np.concatenate(P),np.concatenate(C); k=P[:,1]>0; return P[k],C[k]
for ti in range(3):
    P,C=grow(ti); H=P[:,1].max(); rad=np.hypot(P[:,0],P[:,2])
    # darker near the trunk, where light does not reach
    hb=np.clip((P[:,1]/H*40).astype(int),0,39); rm=np.array([np.quantile(rad[hb==b],.97) if (hb==b).any() else .1 for b in range(40)])
    ao=np.clip(.35+.75*rad/np.maximum(rm[hb],.15),.35,1.05); C*=ao[:,None]
    # snow lies on whatever has nothing right above it
    vs=.07; q=np.floor((P-P.min(0))/vs).astype(int)+1; dim=q.max(0)+6; occ=np.zeros(dim,bool); occ[q[:,0],q[:,1],q[:,2]]=True
    free=~(occ[q[:,0],q[:,1]+1,q[:,2]]|occ[q[:,0],q[:,1]+2,q[:,2]])
    nz=noise3(P,.32,ti+1)*.65+noise3(P,.1,ti+9)*.35
    sn=free&(nz>.30)
    S=P[sn]; k=[]
    for _ in range(3): k.append(S+rng.normal(0,1,S.shape).astype(np.float32)*np.array([.036,.020,.036],np.float32)+np.array([0,.040,0],np.float32))
    S=np.concatenate(k); sh=.80+.2*noise3(S,.12,3)-.10*rng.random(len(S)); SC=np.stack([sh*.95,sh*.975,sh],1).astype(np.float32)
    P=np.concatenate([P,S]); C=np.concatenate([C,SC]); rad=np.hypot(P[:,0],P[:,2])
    H=P[:,1].max(); Rm=np.quantile(rad,.9995); atlas=np.zeros((2048,2048,4),np.float32)
    ang=np.arctan2(P[:,2],P[:,0])
    for k in range(8):
        a=k*np.pi/4; d=np.angle(np.exp(1j*(ang-a))); s=(np.abs(d)<np.pi/8*1.25)|(rad<.12)
        r=P[s,0]*np.cos(a)+P[s,2]*np.sin(a); dp=-P[s,0]*np.sin(a)+P[s,2]*np.cos(a)
        im=half(shoot(512,2048,(r+.1)/(Rm+.1)*512,(1-P[s,1]/H)*2048,dp+rng.normal(0,.02,len(dp)),C[s])); atlas[:1024,k*256:k*256+256]=im
    tiers=[]
    ys=np.linspace(.10,.97,8)*H
    for k in range(7):
        s=(P[:,1]>=ys[k]-.12)&(P[:,1]<ys[k+1]+.12)&(rad>.02); p=P[s]; rr=rad[s]; tr=float(np.quantile(rr,.995))
        A=np.stack([np.ones(len(rr)),rr],1); co=np.linalg.lstsq(A,p[:,1],rcond=None)[0]
        im=half(shoot(1024,1024,(p[:,0]/tr*.5+.5)*1024,(1-(p[:,2]/tr*.5+.5))*1024,p[:,1],C[s])); y0,x0=1024+512*(k//4),512*(k%4); atlas[y0:y0+512,x0:x0+512]=im
        tiers.append(dict(r=tr,y0=float(co[0]),slope=float(co[1])))
    a=atlas[...,3:]; a2=np.clip(a*1.5,0,1); col=atlas[...,:3]*a; wt=a.copy(); fill=col.copy(); 
    small=[(col,wt)]
    while small[-1][0].shape[0]>16:
        c,w=small[-1]; h=c.shape[0]//2; small.append((c.reshape(h,2,h,2,3).mean((1,3)),w.reshape(h,2,h,2,1).mean((1,3))))
    c,w=small[-1]; base=c/np.maximum(w,1e-5)
    for c,w in small[::-1][1:]:
        base=base.repeat(2,0).repeat(2,1); k=np.clip(w*4,0,1); base=np.where(w>1e-4,c/np.maximum(w,1e-5),0)*k+base*(1-k)
    im=np.concatenate([np.clip(base,0,1),a2],-1); Image.fromarray((im*255).astype(np.uint8)).save(f'{OUT}/fir_{ti}.png',compress_level=1)
    meta.append(dict(height=float(H),radius=float(Rm),tiers=tiers)); print(ti,meta[-1],flush=True)
json.dump(dict(trees=meta),open(OUT+'/trees.json','w'),indent=1)
bg=Image.new('RGB',(3*700,700),(110,140,180))
for i in range(3): im=Image.open(f'{OUT}/fir_{i}.png').resize((700,700)); bg.paste(im,(i*700,0),im)
bg.save(R+r'\Tools\source\fir_check.png')
