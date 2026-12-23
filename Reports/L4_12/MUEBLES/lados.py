from pathlib import Path as P
from PIL import Image as I,ImageDraw as D,ImageOps
import re,sys,uuid,shutil
root=P('Assets/_Projet')
art=root/'Art/Furniture'
res=root/'Resources/Furniture'
ids='stove_01 station_freidora grill_01 station_horno_industrial station_horno station_fregadero station_procesador kitchen_waste_bin station_mesaamasado kitchen_worktop station_congelador station_refrigerador station_molino station_microondas kitchen_spice_shelf kitchen_dish_rack counter_delivery cart_service_wood'.split()
def path(i):
 if i in (7,15):return root/'Art/Kitchen/BasicPack'/('waste_bin.png' if i==7 else 'dish_rack.png')
 return next(art.rglob('station_stove_pro station_fryer_basket station_grill_iron station_oven_industrial station_oven_stone station_sink_double station_procesador x station_mesaamasado station_prep_table_steel station_freezer station_refrigerator_tall station_molino station_microwave shelf_kitchen_spices x counter_delivery cart_service_wood_front'.split()[i]+'.png'))
def back(i):
 p=path(i);return p.with_name(p.stem.removesuffix('_front')+'_back.png')
def pic(i,b=False):
 p=path(i)
 if i in (7,15):
  im=I.open(p)
  x,y,w,h=map(int,re.search('name: .*_'+('back' if b else 'front')+r'\s+rect:\s+serializedVersion: 2\s+x: (\d+)\s+y: (\d+)\s+width: (\d+)\s+height: (\d+)',P(str(p)+'.meta').read_text()).groups())
  im=im.crop((x,im.height-y-h,x+w,im.height-y))
 else:im=I.open(back(i) if b else p)
 im=im.convert('RGBA');im=im.crop(im.getbbox());im.thumbnail((64,64));return im
out=root/'Documentation/PlanLanzamiento/Arte/Candidatos/MueblesLados'
out.mkdir(exist_ok=True)
def pal(t):return ['#30252B']+['#'+x for x in t.split()]
S=pal('374252 53647A 788DA0 A3B8C4 CFDFE1 FFF6DD')
W=pal('523039 794334 A85B36 CC8146 E6AD67 FFE09A')
T=pal('163643 224450 28666C 459595 8CD1C2 DFF5DC')
F=pal('592637 853831 C25431 EA8036 FFB843 FFF093')
wide={0,2,3,4,5,8,9,11,16}
asym={0,1,2,3,4,5,6,8,9,11,12,13,14,16,17}
def draw(i,n,west=False,tools=True):
 b=32*n+43;y=32;z=b-27
 if i==11:y-=18;z-=18
 a=I.new('RGBA',(32,b+1));d=D.Draw(a)
 def r(x,t,X,B,c):d.rectangle((x,t,X,B),c)
 def l(x,t,X,B,c):d.line((x,t,X,B),c)
 def box(x,t,X,B,p=S,k=3):
  r(x,t,X,B,p[0]);r(x+1,t+1,X-1,B-1,p[k]);l(x+1,t+1,X-2,t+1,p[6]);l(x+1,t+2,x+1,B-2,p[5]);l(X-1,t+1,X-1,B-1,p[2]);l(x+1,B-1,X-2,B-1,p[1])
 def o(x,t,X,B,p=S,k=4):
  d.ellipse((x,t,X,B),p[1],p[0]);d.ellipse((x+1,t+1,X-1,B-2),p[k]);l(x+2,(t+B)//2,x+3,t+2,p[6])
 def vent(x,t,w,m):
  for j in range(m):r(x,t+j*3,x+w,t+j*3+1,S[1]);l(x+1,t+j*3+2,x+w,t+j*3+2,S[5])
 def riv(x,t):
  r(x,t,x+1,t+1,S[1]);d.point((x,t),S[6])
 def shine(t,u):
  for j in range(t,u):
   x=5+(u-j+(6 if west else 0))%13;l(x,j,x+2,j,S[5]);d.point((x+4,j),S[6])
 def plates(x,t):
  for j in range(3):o(x,t-3*j,x+12,t+5-3*j,S,6)
 d.ellipse((0,b-4,31,b),(38,24,37,99))
 p=W if i in (8,16,17,14,12,4) else S
 if i in (0,1,2,3,5,8,9,10,11,13,16,17):
  if p==W or i==2:
   for x in (2,24):
    box(x,z,x+5,b-2,p);riv(x+2,z+6);l(x+3,z+10,x+3,b-6,p[2])
    if i in (2,17):o(x-1,b-8,x+6,b-1,S,2);riv(x+2,b-5)
   box(1,b-11,30,b-7,p)
   if i==2:
    for x in (7,13,19):o(x,b-17,x+6,b-11,W);riv(x+2,b-15)
   elif i!=8:plates(9,b-16)
  else:
   box(2,z,29,b-2,S,4);box(3,b-7,28,b-2,S,2)
   box(25,z+1,30,b-5,S,3);riv(26,z+5)
   box(4,z+3,23,b-7,S,3);shine(z+5,b-10)
   for x in (5,21):riv(x,z+5)
   if i in (0,1,3,10,11,13):vent(7,b-16,12,2)
   if i in (3,11,13):r(26,z+9,29,z+15,T[1]);l(27,z+10,28,z+10,T[5])
   if i==11:box(27,z+19,31,z+33);r(7,z+18,15,z+24,S[6]);riv(9,z+19)
  box(0,y,31,z+3,p,4);l(2,z,29,z,p[6]);l(29,y+2,29,z-1,p[3])
  if p==W:
   for j in range(y+3,z,5):
    l(2,j,28,j,W[2]);l(3,j+1,27,j+1,W[5]);x=4+(j*7)%15;l(x,j-2,x+5,j-2,W[3]);d.point((x+2,j-1),W[1])
  else:shine(y+2,z-1)
  if i in (0,1,2,5):box(3,y+2,26,z-1,S,1)
  if i==0:
   for j in range(y+8,z-9,19):
    for x in (6,16):
     o(x,j,x+8,j+8,S,2);r(x+3,j+3,x+5,j+5,S[0]);l(x,j+4,x+2,j+4,S[4])
   for j in range(y+5,z-3,9):o(26,j,31,j+5,W)
  if i==1:
   for j in range(y+5,z-2,3):
    for x in range(6,24,3):r(x,j,x+1,j+1,F[4+(x+j)%3])
   for j in (y+5,z-4):l(19,j,30,j,S[6]);r(26,j,31,j+2,W[1])
   box(0,y-6,7,y+6);riv(3,y-3)
  if i==2:
   for j in range(y+5,z-2,4):l(5,j,24,j,F[3]);l(5,j+1,24,j+1,S[3])
   for j in (y+9,z-18):
    o(10,j,21,j+11,F,3)
    for k in (3,6,9):l(12,j+k,18,j+k-2,W[1])
   box(1,y-9,7,y+9,S,2);box(0,y-12,9,y-7,W)
  if i==5:
   for j in range(y+5,z-14,21):
    box(6,j,23,j+17,S,2);r(8,j+5,21,j+15,S[3]);riv(16,j+11)
    box(4,j-5,8,j+7);box(5,j-7,16,j-2);r(13,j-3,16,j,S[1])
  if i==3:
   for j in range(y+5,z-5,9):riv(27,j)
   box(2,y+3,6,z-3,S,2);box(27,z+5,31,z+17)
  if i==10:box(24,y+3,31,y+11);r(19,z+5,29,z+11,T[1]);l(21,z+7,26,z+7,T[5])
  if tools and i in (8,9):
   box(7,y+4,22,y+22,W,5)
   for j in (8,12,17):l(10,y+j,19,y+j,W[4])
   if i==8:l(4,y+13,26,y+13,W[1]);box(7,y+10,22,y+16,W,4);l(10,y+12,20,y+12,W[5])
   else:d.polygon([(10,y+8),(19,y+13),(17,y+16)],S[6],S[2]);l(18,y+15,23,y+19,W[1]);riv(20,y+16)
  if i==16 and tools:plates(6,y+13);o(15,y+20,27,y+29,W,5);riv(20,y+19)
  if i==17:o(4,y-10,25,y+10);box(12,y-13,17,y-9,W);box(22,y+3,29,z+10,W,6);l(23,z+6,28,z+6,F[3])
 elif i==4:
  box(2,z-8,29,b-2,S,2)
  for j in range(z,b-6,8):
   for x in range(3,24,9):box(x,j,x+8,j+7,S,3)
  o(0,20,30,z+3,F,3);d.arc((3,23,28,z-1),110,255,F[5],2)
  box(4,10,14,32,W);box(2,9,16,15,W,4)
  for j in range(18,32,5):l(5,j,13,j,W[1])
  box(23,z-24,31,z+2,F,2);r(27,z-19,30,z-3,F[0])
  for j in range(z-17,z-4,4):l(28,j,30,j+2,F[5])
 elif i==7:
  box(4,y+7,27,b-2);shine(y+12,b-6);box(2,y,29,y+12,S,1);box(5,y-3,26,y+6,S,2);riv(5,y+8);box(25,b-8,31,b-3,S,2)
 elif i==6:
  box(3,b-16,29,b-2,S,2);vent(7,b-12,10,2);o(23,b-13,30,b-6,F)
  box(5,y+3,26,b-15,S,4);box(8,y-8,19,y+5);o(11,y-5,16,y+1,F);box(21,y+7,31,y+19,T)
 elif i==12:
  for x in (3,22):box(x,y+8,x+6,b-2,W);riv(x+2,b-6)
  box(2,b-8,29,b-3,W);box(1,y+9,29,y+15,W)
  for j in range(4):box(2+j*2,y-9+j*5,26-j*2,y-4+j*5,W,4)
  for x in range(5,25,3):riv(x,y-8)
  o(5,y+8,29,b-6,S,1);o(8,y+11,26,b-9,W,2)
  for x in (9,17,25):l(x,y+14,34-x,b-12,W[5])
  o(14,y+19,20,y+25,W);box(23,y+12,31,y+16,W)
 elif i==14:
  box(2,y+3,29,b-2,W)
  for j in (y+3,y+21):
   box(3,j,28,j+15,W,1)
   for x,c in zip((5,12,19),(F,T,W)):
    box(x,j+4,x+7,j+14,c,4);r(x+1,j+2,x+5,j+4,W[2]);r(x+2,j+8,x+5,j+10,S[6])
  box(1,b-7,30,b-3,W)
 else:
  box(1,b-13,30,b-3,S,2)
  for x in (3,7,11):
   o(x,y+6,x+16,b-9,W,6);d.arc((x+3,y+10,x+13,b-13),260,445,W[5])
  for x in (2,24):box(x,b-23,x+4,b-6)
  box(1,b-18,30,b-14)
 if i==4:
  for j in range(31,74):
   for x in range(1,30):
    if a.getpixel((x,j))[:3]==(194,84,49):
     v=(x-10)**2/93+(j-37)**2/540+((j+x*7)%5)*.065
     d.point((x,j),F[5 if v<.4 else 4 if v<1 else 3 if v<2 else 2])
 if i==6:
  shine(y+6,y+22);box(11,y+12,20,y+18,T);riv(15,y+14)
 if i==13:
  vent(6,z+7,13,1);l(28,z+16,28,z+18,F[4])
 if i==17:
  d.arc((7,y-8,22,y+8),145,265,S[5],3);box(3,y+6,25,y+10)
 if i==8 and tools:
  o(9,y+26,21,y+34,W,6);l(10,y+29,19,y+29,W[5])
 if i==15:
  d.ellipse((14,y+10,24,b-13),W[5]);d.ellipse((16,y+11,23,b-15),S[6]);box(7,b-16,11,b-6)
 if i==12 and west:
  box(5,y+12,26,b-9,W);vent(9,y+17,13,3)
 if west:
  a=ImageOps.mirror(a);d=D.Draw(a)
  for j in range(a.height-3):
   bounds=a.crop((0,j,32,j+1)).getbbox()
   if bounds and bounds[2]-bounds[0]>8:
    x,_,X,_=bounds
    d.point((x+1,j),p[5]);d.point((X-2,j),p[2])
 return a.crop((0,a.getbbox()[1],32,a.height))
exec(P(__file__).with_name('tail_lados.py').read_text(encoding='utf-8-sig'))


backup=P('Reports/L4_12/MUEBLES/respaldo_lados_1218')
def keep(p):
 if p.exists():
  q=backup/p;q.parent.mkdir(parents=True,exist_ok=True)
  if not q.exists():shutil.copyfile(p,q)
def meta(p):return P(str(p)+'.meta')
def newmeta(p,template):
 if not meta(p).exists():
  meta(p).write_text(re.sub('(?m)^guid: .*','guid: '+uuid.uuid4().hex,meta(template).read_text()))
def guid(p):return re.search('guid: (.{32})',meta(p).read_text())[1]
for p,a in list(dest.items()):
 if '_par_arriba' in p.stem:dest[p.with_stem(p.stem+'_ext')]=a.crop((0,a.height-12-(32 if 'freidora' in p.name else 64),32,a.height))
 if '_par_abajo' in p.stem:
  dest[p.with_stem(p.stem+'_ext')]=ImageOps.expand(a.crop((0,0,32,a.height-12)),(0,0,0,12))
if '--integrar' in sys.argv:
 for p,a in dest.items():
  keep(p);p.parent.mkdir(exist_ok=True);a.save(p);newmeta(p,variant('kitchen_worktop','solo'))
  assert I.open(p).convert('RGBA').tobytes()==a.tobytes()
 newmeta(res/'Unidos/kitchen_worktop_compact',res/'Unidos/kitchen_worktop')
 newmeta(out,out.with_name('MueblesFusion'))
 newmeta(out/'lamina_lados.png',variant('kitchen_worktop','solo'))
 def link(p,t,k,f):
  value='{fileID: 21300000, guid: '+guid(f)+', type: 3}' if f else '{fileID: 0}'
  return re.sub('(?m)^  '+k+': .*','  '+k+': '+value,t)
 for i,id in enumerate(ids):
  fl=[res/(id+'.asset')]
  if i==9:fl.append(res/'kitchen_worktop_compact.asset')
  if i==4:fl.append(res/'station_horno_stone.asset')
  st=res.parent/'Stations'/({0:'station_cocina',2:'station_parrilla',9:'station_mesapreparacion'}.get(i,id)+'.asset')
  if st.exists():fl.append(st)
  for f in fl:
   keep(f)
   if i==17:
    model=res/'kitchen_waste_bin.asset';newmeta(f,model)
    t=model.read_text().replace('kitchen_waste_bin',id).replace('Basurero','Carrito de servicio').replace('waste','service_cart').replace("'V4. Apoyo de cocina: service_cart'","'Carrito de roble para vajilla y servicio.'")
    t=link(f,t,'shopIcon',path(i))
   else:t=f.read_text()
   for key,w in [('spriteSideRight',False),('spriteSideLeft',True)]:t=link(f,t,key,variant('kitchen_worktop_compact',('oeste_' if w else 'este_')+'solo') if f.stem=='kitchen_worktop_compact' else side(i,w) if not w or i in asym else None)
   if i not in (7,15) and (i==17 or 'spriteFront: {fileID: 0}' in t):
    t=link(f,link(f,t,'spriteFront',path(i)),'spriteBack',back(i))
   f.write_bytes(t.encode())
   if 'spriteSideRight: {fileID: 0}' in t:print('missing',f)
 print(len(dest),len(set(guid(p) for p in dest)))

