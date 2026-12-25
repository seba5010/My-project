from cortar import esc
from PIL import Image
import numpy as np
p=Image.open('listo/_panel.png');W,H=p.size;a=np.asarray(p).copy()
# marco limpio: mitad derecha y su espejo, sin cinta ni medallón
top=16;fr=a[top:]                       # el marco empieza en y=16; la cinta sobresale
R=fr[:,900:].copy();mid=fr[:,880:900].copy()
L=R[:,::-1]
lim=np.concatenate([L,np.tile(mid,(1,30,1)),R],1);F=Image.fromarray(lim,'RGBA')
k=440/1200;f=esc(F,round(F.width*k),round(F.height*k));f.save('listo/obj_panel_9slice.png')
m=p.crop((68,82,326,342));q=np.asarray(m).copy();yy,xx=np.mgrid[0:q.shape[0],0:q.shape[1]]
cy,cx=(210-82),(197.5-68);q[((xx-cx)**2+(yy-cy)**2)>121**2]=0
esc(Image.fromarray(q,'RGBA'),104,104).save('listo/obj_medallon.png')
c=a[0:56,322:878].copy()
from collections import deque
c=c[:54]
rr,gg,bb=[c[...,i].astype(int) for i in range(3)]
ok=((rr-gg>45)&(abs(gg-bb)<26)&(gg<95))|((rr>150)&(gg>110)&(np.arange(c.shape[1])[None]>38)&(np.arange(c.shape[1])[None]<c.shape[1]-38))
Hh,Ww=ok.shape;out=np.zeros_like(ok);dq=deque([(y,x) for y in range(Hh) for x in(0,Ww-1)]+[(y,x) for x in range(Ww) for y in(0,Hh-1)])
while dq:
    y,x=dq.popleft()
    if y<0 or x<0 or y>=Hh or x>=Ww or out[y,x] or ok[y,x]:continue
    out[y,x]=True;dq.extend(((y+1,x),(y-1,x),(y,x+1),(y,x-1)))
c[out]=0
# contorno oscuro parejo de 3 px
al=~out;e=al.copy()
for _ in range(3):e=e|np.roll(e,1,0)|np.roll(e,-1,0)|np.roll(e,1,1)|np.roll(e,-1,1)
c=np.pad(c,((4,4),(4,4),(0,0)));al=np.pad(al,4);e=al.copy()
for _ in range(3):e=e|np.roll(e,1,0)|np.roll(e,-1,0)|np.roll(e,1,1)|np.roll(e,-1,1)
c[e&~al]=(52,14,18,255)
Ci=Image.fromarray(c,'RGBA');Ci=Ci.crop(Ci.getbbox());s=32/Ci.height;esc(Ci,round(Ci.width*s),32).save('listo/obj_cinta_9slice.png')
t=Image.open('listo/_tel.png');h=132;esc(t,round(t.width*h/t.height),h).save('listo/boton_telefono.png')
B=Image.new('RGBA',(470,560),(60,120,80,255));y=5
for n in('obj_panel_9slice','obj_medallon','obj_cinta_9slice','boton_telefono'):
    i=Image.open(f'listo/{n}.png');print(n,i.size);B.alpha_composite(i,(5,y));y+=i.height+8
B.resize((940,1120),0).save('listo/_v.png')
