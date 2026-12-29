import numpy as np, random, math, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))+'/'; W,H=1536,988; S=2; w,h=W*S,H*S
rng=np.random.default_rng(4); random.seed(4)
def fbm(w,h,cell,oct=6,ridge=False):
    out=np.zeros((h,w),np.float32); a=1
    for o in range(oct):
        n=max(2,int(w/cell)+3); m=max(2,int(h/cell)+3); g=rng.random((m,n)).astype(np.float32)
        im=np.asarray(Image.fromarray(g).resize((int(n*cell),int(m*cell)),Image.BICUBIC))[:h,:w]
        im=1-np.abs(im*2-1) if ridge else im; out+=im*a; a*=.5; cell=max(2,cell/2)
    return out/out.max()
yy,xx=np.mgrid[0:h,0:w].astype(np.float32); sky=np.stack([90+100*yy/h*1.6,150+75*yy/h*1.6,215+30*yy/h*1.6],-1).clip(0,250)
img=sky
def range_(img,base,amp,cell,light,haze,seedshift):
    prof=fbm(w,8,cell,6,True)[0]; top=(base-amp*prof)*h; n=fbm(w,h,170,7,True)*1.0; gx=np.gradient(n,axis=1)*70; gy=np.gradient(n,axis=0)*40
    sh=np.clip(.62+gx*1.5-gy*.6,0,1)[...,None]; snow=np.array([150,176,214])*(1-sh)+np.array([250,251,254])*sh
    rock=(np.clip((np.abs(gx)*2.2+n*.35-.62)*6,0,1)*np.clip(1.4-(yy-top[None])/(h*.22),0,1))[...,None]; c=snow*(1-rock)+np.array([96,102,116])*rock*(.6+.6*sh)+0*rock
    c=c*(1-haze)+np.array([175,203,232])*haze; m=(np.clip((yy-top[None])/2,0,1))[...,None]; return img*(1-m)+c*m, top
img,_=range_(img,.40,.26,420,1,.45,0)
# the big mountain in the middle
prof=fbm(w,8,520,7,True)[0]; X=(np.arange(w)/w-.5)*2; top=(.50-np.maximum(np.maximum(.30*np.exp(-((X+.62)/.30)**2),.40*np.exp(-((X+.08)/.34)**2)),.34*np.exp(-((X-.58)/.30)**2))-.09*prof)*h; n=fbm(w,h,230,8,True); gx=np.gradient(n,axis=1)*90; gy=np.gradient(n,axis=0)*50
sh=np.clip(.70+gx*1.0-gy*.4,0,1)[...,None]; c=np.array([158,184,222])*(1-sh)+np.array([252,253,255])*sh; rock=(np.clip((np.abs(gx)*2+n*.4-.60)*6,0,1)*np.clip(1.25-(yy-top[None])/(h*.13),0,1))[...,None]; c=c*(1-rock)+np.array([92,98,112])*rock*(.6+.6*sh); m=np.clip((yy-top[None])/2,0,1)[...,None]; img=img*(1-m)+c*m
im=Image.fromarray(img.clip(0,255).astype(np.uint8)); d=ImageDraw.Draw(im)
names=["Sunny Meadow","Snow Garden","Little Hopper","Pine Walk","Easy Breeze","Soft Cloud","Blue Lagoon","Rail Yard","Sky Dancer","Fir Forest","Long Glide","Powder Bowl","Red Fox","Iron Park","Rocket","Timber Line","Fire Ridge","White Rush","Black Bear","Night Rail","Free Fall","Dark Woods","The Wall","Wild Snow"]
cols=[(20,150,62),(24,92,215),(214,34,34),(22,22,26)]
def X_(l):
    c,i=l//6,l%6; return [118+12*i,106-12*i,-46-12*i,-118-12*i][c]
bot=.735*h; runs=[]
for l in range(24):
    x0=w*(.5-(X_(l)+0)/178*.44 if True else 0); c,i=l//6,l%6
    xt=w*(.5+[-.31,-.10,.03,.29][c]+[-.018,.014,.016,.018][c]*(i-2.5)); k=int(np.clip(xt,0,w-1)); yt=top[k]+h*(.045+.05*((i*2)%5)/4+(.05 if c==0 else 0)); pts=[]; ph=random.random()*6; amp=[34,26,18,10][c]*S*.6
    for j in range(61):
        f=j/60; pts.append((xt+(x0-xt)*f**1.15+amp*math.sin(f*(9 if c else 7)+ph)*math.sin(f*math.pi),yt+(bot-yt)*f))
    runs.append((l,pts,x0,xt,yt))
mask=Image.new('L',(w,h)); md=ImageDraw.Draw(mask)
for l,p,*_ in runs: md.line(p,fill=255,width=20*S,joint='curve')
soft=mask.filter(ImageFilter.GaussianBlur(3*S)); im=Image.composite(Image.new('RGB',(w,h),(250,252,255)),im,soft.point(lambda v:int(v*.75))); d=ImageDraw.Draw(im); mk=np.asarray(mask)
trees=[]; dens=fbm(w,h,120,4)
for _ in range(16000):
    x,y=random.random()*w,(.745-.42*random.random()**1.35)*h
    if y<top[int(x)]+h*.13 or mk[int(y),int(x)] or dens[int(y),int(x)]<.62-.24*(y/h-.32)/.42: continue
    trees.append((y,x))
for y,x in sorted(trees):
    s=S*(4.5+8*(y/h)); g=random.randint(-10,10); d.ellipse((x-s*.2,y-s*.12,x+s*1.3,y+s*.22),fill=(196,212,236))
    for q in range(3): yy0=y-s*.55*q; ww=s*(.62-.15*q); d.polygon([(x-ww,yy0),(x+ww,yy0),(x,yy0-s*.95)],fill=(28+g,74+g,58+g)); d.polygon([(x-ww*.55,yy0-s*.42),(x+ww*.1,yy0-s*.35),(x,yy0-s*.95)],fill=(232,240,250))
F=lambda z: ImageFont.truetype(R+'Assets/Art/Lato-Regular.ttf',z*S)
for l,p,x0,xt,yt in runs: d.line([(x0+7*S,bot),(xt+7*S,yt)],fill=(70,78,92),width=S)
for l,p,x0,xt,yt in runs: d.line(p,fill=cols[l//6],width=int(4.5*S),joint='curve')
gx0,gx1=w*.965,w*.90; d.line([(gx0,bot),(gx1,h*.36)],fill=(150,20,24),width=2*S)
for f in np.linspace(.06,.94,12): x=gx0+(gx1-gx0)*f; y=bot+(h*.36-bot)*f; d.rounded_rectangle((x-3*S,y,x+3*S,y+6*S),S,fill=(190,20,26))
def house(x,y,s,church=False):
    d.rectangle((x-s,y-s*.9,x+s,y),fill=(150,136,118)); d.polygon([(x-s*1.25,y-s*.85),(x+s*1.25,y-s*.85),(x,y-s*2.2)],fill=(52,58,70)); d.polygon([(x-s*.9,y-s*1.25),(x+s*.2,y-s*1.95),(x,y-s*2.2)],fill=(240,245,252)); d.rectangle((x-s*.25,y-s*.6,x+s*.25,y-s*.15),fill=(255,205,120))
    if church: d.rectangle((x+s,y-s*2.6,x+s*1.8,y),fill=(160,146,128)); d.polygon([(x+s*.85,y-s*2.6),(x+s*1.95,y-s*2.6),(x+s*1.4,y-s*4.6)],fill=(46,52,64))
for q in range(4): c=q; fx=[.225,.44,.66,.80][q]; house(w*fx,h*[.50,.56,.52,.60][q],6*S)
d.rectangle((0,.772*h,w,h),fill=(17,27,44))
im2=np.asarray(im).copy(); a=int(.735*h); b=int(.772*h); im2[a:b]=(im2[a:b]*.25+np.array([240,245,252])*.75).astype(np.uint8); im=Image.fromarray(im2); d=ImageDraw.Draw(im)
def dot(x,y,r,l,f): c=cols[l//6]; d.ellipse((x-r,y-r,x+r,y+r),fill=c,outline=(255,255,255),width=2*S); d.text((x,y),str(l+1),font=F(f),fill=(255,255,255),anchor='mm')
for q in range(46): house(w*(.02+.96*q/45)+random.uniform(-6,6)*S,h*(.738+.0*q),random.uniform(5,7.5)*S,q==23)
for l,p,x0,xt,yt in runs: dot(x0,.757*h,12*S,l,15)
for c in range(4):
    for i in range(6):
        l=c*6+i; x=(.045+.245*c)*w; y=(.803+.0335*i)*h; dot(x,y,12*S,l,14); d.text((x+22*S,y),names[l],font=F(22),fill=(236,242,250),anchor='lm')
im.resize((W,H),Image.LANCZOS).save(R+'Assets/Art/map.png')
