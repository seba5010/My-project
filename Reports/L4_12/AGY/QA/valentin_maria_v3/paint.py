from PIL import Image,ImageDraw,ImageOps
from pathlib import Path
q=Path(__file__).parent
a=Path('Assets/_Projet')
p=a/'Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos'
ts=['rnormal','rnchef','rbchef']
def sheet(n,t):return Image.open(a/f'Generated/CharacterSprites/{n}/movimientos_{t}_reconstructed.png').convert('RGBA')
def cell(im,i):
 x=i%4*128;y=i//4*128
 return im.crop((x,y,x+128,y+128))
import numpy as np,math,csv
from PIL import ImageFilter
def cut(im,points):
 m=Image.new('L',im.size);ImageDraw.Draw(m).polygon(points,255)
 return Image.composite(im,Image.new('RGBA',im.size),m)
def parts(j,k,d):
 im=Image.open(q/('chef.png' if k else 'atlas.png')).convert('RGBA')
 x=[310,768,1220][d];y=[39,526][j]
 h=[443,471][j]
 im=im.crop((x-150,y,x+150,y+h))
 b=np.array(im);r,g,bl=b[:,:,:3].astype(int).transpose(2,0,1)
 b[g>r+20,3]=0;b[:,:,1]=np.minimum(g,r+4)
 if k==1:
  mask=(r>90)&(r-bl<50)&(np.arange(h)[:,None]<[255,271][j])
  b[mask,:3]=np.stack([r[mask]*.19,g[mask]*.19,bl[mask]*.21],1)
 im=Image.fromarray(b)
 # arm silhouettes in source coordinates
 if d==0:
  pts=([(242,226),(265,235),(273,275),(256,319),(252,361),(215,360),(217,310)] if not j else [(238,714),(257,733),(262,771),(244,822),(239,869),(199,869),(199,765)])
  pts=[(u-x+150,v-y) for u,v in pts]
 elif d==1:
  pts=[(52,230),(82,249),(100,259),(90,315),(51,320)] if not j else [(56,183),(92,201),(105,243),(85,343),(39,344),(45,233)]
 else:
  pts=[(130,191),(153,179),(171,187),(178,225),(166,275),(164,314),(137,320),(121,304),(132,235)] if not j else [(144,191),(175,192),(199,225),(192,268),(174,307),(175,342),(139,348),(123,333),(133,290),(140,253)]
 arm=cut(im,pts);ar=arm.crop(arm.getbbox())
 if k==1:
  dr=ImageDraw.Draw(ar);yy=int(ar.height*.39);dr.line((4,yy,ar.width-5,yy+7),'#c52d39',7)
  if d==0:
   dr=ImageDraw.Draw(im);yy=[184,179][j];dr.line([(166,yy-8),(120,yy+6),(120,yy+68)],'#bd2639',5)
 if d<2:
  other=[(300-u,v) for u,v in pts]
  ar2=cut(im,other);ar2=ar2.crop(ar2.getbbox())
  if k==1:ImageDraw.Draw(ar2).line((4,int(ar2.height*.39)+7,ar2.width-5,int(ar2.height*.39)),'#c52d39',7)
 else:ar2=ar
 hip=([322,342][bool(k)] if not j else 371)
 if d==2:hip+=4
 legs=[]
 for l in range(2):
  leg=im.crop((0 if d==2 or l==0 else 150,hip,300 if d==2 or l else 150,h))
  legs.append(leg.crop(leg.getbbox()))
 body=im.crop((0,0,300,hip+3))
 dr=ImageDraw.Draw(body)
 for pp in ([pts,other] if d<2 else [pts]):
  dr.polygon(pp,(0,0,0,0))
 if d==2:
  dr.polygon(pts,'#282429' if k or j else '#514445')
  if k==2:dr.polygon(pts[:3]+[(191 if j else 172,250),(135,250)],'#dfd5cc')
  if not k and not j:dr.rectangle((134,201,164,237),'#e7d9d0');dr.rectangle((135,238,165,259),'#efac7d')
 if d<2:
  for sign in [-1,1]:
   u=150+sign*(58 if j else 47)
   dr.line((u,hip-68,u+sign*10,hip),'#201b21' if k else ('#182435' if j else '#453a3b'),10)
 return body,legs,[ar,ar2],hip,h
def fit(im,w,h):return im.resize((round(w),round(h)),Image.Resampling.LANCZOS)
def render(i,src):
 row=i//4;c=i%4
 d=[0,0,1,1,2,2,3,3,0,1,2,3,0,0,0,0][row]
 if row in (10,11) and k and not j:d=3 if (row==10)^(c==3) else 2
 if j and k==1 and row in (10,11):d=3 if row==10 else 2
 if row==13 and ((not j and k and c<2) or (j and k and c in (1,2))):d=3
 body,legs,arms,hip,h=rig[min(d,2)]
 out=Image.new('RGBA',(128,128))
 def put(z,x,y):out.alpha_composite(z,(round(x-z.width/2),round(y)))
 walk=row in (1,3,5,7)
 phase=[1,0,-1,0][c] if walk else 0
 top=18+abs(phase)*2 if walk else 18-(c in (1,2))
 if row==13:top=[22,34,28,18][c]
 if row==15:top=[17,18,20,17][c]
 x=64+(phase if d<2 else (4 if row in (10,11) else 0))
 bh=round(hip/h*104)
 base=top+bh
 if row==13:base=min(base,106)
 scale=[.241,.222][j]
 # measure sole endpoints on mold
 alpha=np.array(src)[:,:,3]>110
 if d==3:alpha=alpha[:,::-1]
 for l in range(2):
  lift=0;dx=0
  if walk:
   ys,xs=np.where(alpha[99:,32+32*l:64+32*l])
   if len(ys):
    lift=min(12,127-6-(99+max(ys))) if d<2 else 0
    dx=round(np.median(xs[ys>=max(ys)-5])+32*l-32)
  if walk and d<2 and phase:lift=8 if l==(0 if phase>0 else 1) else 0
  if row==15 and c==2 and l==0:lift=9
  if d<2:
   lx=x+(2*l-1)*(8 if j else 6)
   if walk:lx+=round((64+dx-lx)*.45)
   z=fit(legs[l],(18 if j else 15),max(10,122-base+3-max(0,lift)))
  else:
   stride=(min(14,max(5,abs(dx))) if walk and phase else 2)
   lx=x-2+stride*(2*l-1)
   z=fit(legs[l],(21 if j else 19),max(12,122-base+3))
   if walk and phase:z=z.rotate((2*l-1)*22,expand=True,resample=2);z=z.crop(z.getbbox())
  put(z,lx,122-max(0,lift)-z.height)
 put(fit(body,300*scale,base-top),x,top)
 sy=top+43
 if row==13:sy-=max(0,top-23)//2
 def limb(l,tx,ty,sx=None):
  if sx is None:sx=x+((2*l-1)*(15 if j else 13) if d<2 else 3)
  a=arms[l];w=13 if j else 10
  length=math.hypot(tx-sx,ty-sy)
  z=fit(a,w,length+8)
  z=z.rotate(math.degrees(math.atan2(tx-sx,ty-sy)),expand=True,resample=2)
  put(z,(sx+tx)/2,(ty+sy-z.height)/2)
  if row>=8 and row!=13:
   hand=rig[0][2][l]
   hand=hand.crop((0,int(hand.height*.74),hand.width,hand.height))
   put(fit(hand,10 if j else 8,9),round(tx),round(ty)-4)
 for l in range(2 if d<2 else 1):
  s=2*l-1
  tx=x+s*(20 if j else 17);ty=sy+27
  if d>=2:tx=x+1+phase*13+(2 if c in (1,2) else 0);ty-=abs(phase)*4
  elif walk:tx+=phase*3;ty+=s*phase*4
  elif c in (1,2):tx+=s
  if row==15:
   tx=x+s*[37,32,25,34][c];ty=sy-[21,26,12,17][c]
  if row==9:tx=x+s*(20+c%2);ty=sy+17+c
  if row==8:tx=x+s*12;ty=sy+18-(l==0)*(6+c*2)
  if row in (10,11):tx=x-30+c*2;ty=sy+4
  if row==12:tx=x-s*3;ty=sy+[4,16,12,6][c]+l*6
  if row==13:tx=x+s*15 if d<2 else x-17;ty=sy+[26,22,12,18][c]
  if row==14:tx=x+s*19;ty=sy+16
  limb(l,tx,ty)
 def prop(idx,poly,px,py,ww=None):
  z=cut(cell(normal,idx).crop((16,26,112,122)),poly)
  z=z.crop(z.getbbox())
  if ww:z=fit(z,ww,z.height*ww/z.width)
  put(z,px,py)
 if row==8:
  prop(32+c,[(40,46),(45,44),(56,44),(62,46),(62,51),(64,54),(63,57),(56,59),(49,58),(43,55)],x,sy+13,29)
  ImageDraw.Draw(out).line((x-12,sy+11-c*2,x-4+c*2,sy+18),'#885231',2)
 if row in (10,11):
  limb(1,x-19,sy+22,x-7)
  prop(40,[(22,41),(26,39),(37,39),(41,41),(38,46),(38,53),(32,54),(25,51)],x-26,sy+10,24)
  ImageDraw.Draw(out).line((x-30+c*2,sy+1,x-26,sy+14),'#8e572a',2)
 if row==13 and (c or not j):
  prop(55,[(34,38),(61,38),(61,46),(66,49),(65,54),(61,55),(61,61),(34,61),(34,55),(34 if d>=2 else 29,53),(34 if d>=2 else 30,47),(34,46)],x if d<2 else x-19,sy+[21,17,6,11][c],37)
 if row==14:
  prop(56,[(26,44),(32,39),(45,35),(55,35),(65,39),(69,42),(68,47),(63,49),(54,51),(40,51),(30,48)],x,sy+10-c%2,49)
 if d==3:out=ImageOps.mirror(out)
 b=np.array(out);b[:,:,3]=np.where(b[:,:,3]>105,255,0)
 b[b[:,:,3]==0]=0
 out=Image.fromarray(b)
 connected=out.getchannel('A')
 ImageDraw.floodfill(connected,(64,top+25),128)
 loose=np.array(connected)==255
 if loose.sum()>12:print(n,t,i,loose.sum())
 if loose.sum()<12:b[loose]=0
 out=Image.fromarray(b)
 z=out.crop(out.getbbox())
 if row!=13 and z.height not in range(102,106):z=fit(z,z.width,104)
 final=Image.new('RGBA',(128,128));final.paste(z,(64-z.width//2,122-z.height))
 return final
normal=sheet('dana',ts[0])
for j,(n,m) in enumerate([('maria','dana'),('valentin','belial')]):
 for k,t in enumerate(ts):
  mold=sheet(m,t);rig=[parts(j,k,d) for d in range(3)]
  result=Image.new('RGBA',mold.size)
  for i in range(64):
   z=render(i,cell(mold,i))
   result.paste(z,(128*(i%4),128*(i//4)))
  result.save(q/f'{n}_{t}.png')
import hashlib
rows=[]
for n,m in [('maria','dana'),('valentin','belial')]:
 for t in ts:
  im=Image.open(q/f'{n}_{t}.png');assert im.size==(512,2048)
  strip=Image.new('RGB',(768,2048),'#84949c')
  review=Image.new('RGB',(8*88,8*112),'#84949c')
  for i in range(64):
   z=cell(im,i);x,y,u,v=z.getbbox()
   assert v==122 and (102<=v-y<=105 or i//4==13)
   rows.append([n,t,i,v-y,128-v])
   z=z.crop((20,14,108,126));review.paste(z,(88*(i%8),112*(i//8)),z)
   if i%4==0 and i<32:
    for idx,obj in enumerate([im,sheet(m,t),sheet('conny',t)]):
     z=cell(obj,i).resize((256,256),0)
     strip.paste(z,(idx*256,i*64),z)
    dr=ImageDraw.Draw(strip);dr.line((0,i*64+244,767,i*64+244),'#ff2929',2)
    for idx,name in enumerate([n,m,'conny']):dr.text((idx*256+5,i*64+4),f'{i:02}  {name}',fill='white')
  review.save(q/f'review_{n}_{t}.png')
  strip.save(q/f'qa_{n}_{t}.png')
  print(n,t,[r[3] for r in rows[-12:-8]],len(set(cell(im,i).tobytes() for i in range(64))))
with open(q/'medidas.csv','w',newline='') as f:
 w=csv.writer(f);w.writerow(['nombre','traje','celda','alto','margen']);w.writerows(rows)

