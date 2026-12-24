"""Iconos provisorios de Construir, Inventario, Almacen y Banco: marco de los iconos actuales + sprites que ya existen."""
from PIL import Image
import uuid,re,os
P='Assets/_Projet/'; O=P+'Resources/UI/Phone/icon_app_'
base=Image.open(O+'settings.png').convert('RGBA')
plate=base.copy(); px=plate.load(); src=base.load()
# el interior se rellena con el crema del propio marco (zona sin dibujo)
from collections import Counter
light=[c for c in (src[x,y] for x in range(20,76) for y in range(13,20)) if min(c[:3])>190]
cream=Counter(light).most_common(1)[0][0]
for y in range(13,81):
    for x in range(13,83): px[x,y]=tuple(max(0,v-(y-13)//12) for v in cream[:3])+(255,)
def fit(im,w,h):
    im=im.crop(im.getbbox()); k=min(w/im.width,h/im.height); return im.resize((max(1,round(im.width*k)),max(1,round(im.height*k))),Image.LANCZOS if k<1 else Image.NEAREST)
def put(c,im,cx,cy): c.alpha_composite(im,(int(cx-im.width/2),int(cy-im.height/2)))
def g(p): return Image.open(P+p).convert('RGBA')
def make(n,items):
    c=plate.copy()
    for im,cx,cy in items: put(c,im,cx,cy)
    c.save(O+n+'.png')
make('build',[(fit(g('Art/Furniture/Chairs/chair_wood.png'),30,46),27,46),(fit(g('Art/Furniture/Tables/table_wood.png'),44,44),59,52)])
make('inventory',[(fit(g('Art/Furniture/Kitchen/Lote04/shelf_pantry_wood_front.png'),62,62),48,47)])
make('storage',[(fit(g('Resources/Furniture/Unidos/kitchen_worktop/kitchen_worktop_solo.png'),62,62),48,47)])
b=g('Resources/UI/Receipts/boleta_digital.png'); coin=b.crop((26,25,58,57))
import math
q=coin.load()
for y in range(32):
    for x in range(32):
        if math.hypot(x-15.5,y-15.5)>14.6: q[x,y]=(0,0,0,0)
make('bank',[(coin.resize((62,62),Image.NEAREST),48,47)])
meta=open(O+'staff.png.meta',encoding='utf-8').read()
targets=[O+n+'.png' for n in('build','inventory','storage','bank')]+[P+'Resources/UI/Receipts/'+n+'.png' for n in('boleta_manual','boleta_digital')]
for f in targets:
    if not os.path.exists(f+'.meta'): open(f+'.meta','w',encoding='utf-8',newline='\n').write(re.sub(r'(?m)^guid: \w+','guid: '+uuid.uuid4().hex,meta))
s=Image.new('RGBA',(5*200,200),(250,246,240,255))
for i,n in enumerate(('build','inventory','storage','bank','shop')): im=Image.open(O+n+'.png').convert('RGBA').resize((192,192),0); s.alpha_composite(im,(i*200,4))
s.save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/ic2.png')
