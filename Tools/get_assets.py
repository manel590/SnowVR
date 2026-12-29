import urllib.request,json,os,sys
R=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PH=R+r'\Assets\ThirdParty\PolyHaven'; SRC=R+r'\Tools\source'
def req(u): return urllib.request.urlopen(urllib.request.Request(u,headers={'User-Agent':'GameAssetFetcher/1.0'}),timeout=300).read()
files=lambda i: json.loads(req('https://api.polyhaven.com/files/'+i))
tot=0
def save(u,p):
    global tot
    assert u.startswith('https://dl.polyhaven.org/'),u
    os.makedirs(os.path.dirname(p),exist_ok=True)
    if not os.path.exists(p):
        b=req(u); open(p,'wb').write(b)
    tot+=os.path.getsize(p); print(os.path.basename(p),os.path.getsize(p)//1024,'KB',flush=True)
for t,res in {'snow_02':'2k','snow_field_aerial':'2k','snow_04':'1k','rock_face_03':'2k','weathered_planks':'1k','japanese_cedar_bark':'1k','denim_fabric':'1k','fabric_leather_01':'1k'}.items():
    f=files(t)
    for m,s in (('Diffuse','diff'),('nor_gl','nor'),('arm','arm')):
        if m in f: save(f[m][res]['jpg']['url'],f'{PH}/Textures/{t}/{t}_{s}.jpg')
for h in ('pizzo_pernice_puresky','kloofendal_overcast_puresky','belfast_sunset_puresky','qwantani_night_puresky'):
    f=files(h); save(f['hdri']['4k' if 'overcast' not in h else '2k']['hdr']['url'],f'{PH}/Sky/{h}.hdr')
g=files('fir_sapling_medium')['gltf']['2k']['gltf']
save(g['url'],SRC+'/fir/fir.gltf')
for k,v in g['include'].items():
    if 'arm' in k: continue
    assert '..' not in k
    save(v['url'],SRC+'/fir/'+k)
print('total MB',tot/1e6)
