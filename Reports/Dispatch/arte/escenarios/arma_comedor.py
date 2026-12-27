from pathlib import Path
from PIL import Image,ImageDraw
from math import *
import numpy as np
import random
D=Path(__file__).resolve().parent
F=D/'fuentes_comedor'
F.mkdir(exist_ok=True)
N=Image.Resampling.NEAREST
r=random.Random(478)
ri=r.randint
def save(a,p):
    if p.exists():
        with Image.open(p) as old:
            if old.mode==a.mode and old.size==a.size and old.tobytes()==a.tobytes():return
        raise FileExistsError(p)
    with p.open('xb') as f:a.save(f,'PNG')
def layer(w=534,h=154):
    global im,d
    im=Image.new('RGBA',(w,h))
    d=ImageDraw.Draw(im)
def pal(s):return ['#'+x for x in s.split()]
ink,deep,dark,wood,mid,oak,honey,gold,ivory=pal('1c1319 321e20 512b23 75402a 975633 bd7840 e7a553 ffd37a fff2bc')
def b(x,y,u,v,c):d.rectangle((x,y,u,v),c)
def l(c,*p,w=1):d.line(p,c,w)
def p(c,*a):d.polygon(a,c)
def o(x,y,u,v,c):d.ellipse((x-u,y-v,x+u,y+v),c)
def dot(x,y,c):d.point((x,y),c)
def frame(x,y,X,Y,colors):
    for i,c in enumerate(colors):d.rectangle((x+i,y+i,X-i,Y-i),outline=c)
def plank(x,y,X,Y,lit=0):
    a=[ink,deep,dark,wood,mid,oak,honey,gold]
    b(x,y,X,Y,ink)
    b(x+1,y+1,X-1,Y-1,a[3+lit])
    l(a[5+lit],x+1,Y-1,x+1,y+1,X-1,y+1)
    l(a[2+lit],X-1,y+2,X-1,Y-1,x+2,Y-1)
    for i in range((X-x)*(Y-y)//32):
        u=ri(x+2,X-2);v=ri(y+2,Y-2)
        l(a[ri(2,4)+lit],u,v,min(X-2,u+ri(1,6)) if X-x>Y-y else u,min(Y-2,v+ri(1,7)) if X-x<=Y-y else v)
def glow(a,spots):
    y,x=np.indices((a.height,a.width))
    m=np.array(a,dtype=float)
    for u,v,s,t,k in spots:
        m[:,:,:3]+=np.exp(-((x-u)/s)**2-((y-v)/t)**2)[:,:,None]*np.array(k)
    return Image.fromarray(m.clip(0,255).astype('uint8'))
layer()
b(0,0,533,153,'#d2aa81')
for i in range(600):
    x,y=ri(0,533),ri(50,111)
    l(r.choice(pal('dfbb95 c99d73 d4ae80')),x,y,x+ri(0,3),y)
for x in range(-3,533,9):
    plank(x,102,x+9,153,ri(-1,0))
plank(-3,99,537,104)
plank(-3,146,537,153,-1)
for x in range(-6,534,16):plank(x,-8,x+16,48,-1)
for y in (6,37):
    plank(-5,y,540,y+10,-1)
    l(wood,0,y+8,533,y+8)
    b(0,y+11,533,y+12,ink)
for x in (0,58,222,304,468,526):
    plank(x,-4,x+8,153,-1)
    plank(x-2,45,x+10,51)
    plank(x-1,140,x+9,153)
def sky(x,y,w,h):
    for i in range(h):
        t=i/h
        l((int(19+63*t*t),int(27+52*t),int(63+68*t)),x,y+i,x+w,y+i)
    for i in range(w//4):dot(x+ri(1,w-1),y+ri(0,h//2),'#b3bece')
    for j,c in enumerate(pal('34385c 21233e 141a2c')):
        for i in range(w+1):
            u=x+i
            v=int(y+h*.65+j*4+3*sin(u*.18+j*8)+1.2*cos(u*.39)+ri(0,1))
            l(c,u,min(v,y+h),u,y+h)
    for i in range(w//3):
        u=x+ri(0,w)
        dot(u,y+h-ri(1,4),r.choice([oak,gold,mid]))
    for u in range(x+5,x+w-8,17):
        l('#455589',u,y+12,u+7,y+5)
        l('#35487a',u,y+15,u+3,y+12)
def window(x,X):
    b(x-1,61,X+2,103,dark)
    frame(x,59,X,101,[ink,oak,wood,deep])
    sky(x+4,63,X-x-8,34)
    for i in range(x+(X-x)//2-1,x+(X-x)//2+1):
        b(i,62,i+1,98,deep)
    l(wood,x+3,74,X-3,74)
    b(x+3,75,X-3,76,deep)
    plank(x-2,97,X+2,102)
    for s,u in [(1,x+3),(-1,X-3)]:
        for i,c in enumerate(pal('361f2b 792f30 a14436 692630 d26847')):
            a=u+s*i
            p(c,a,62,u+s*(13-i*2),62,a+s,80,a,95,a-s*2,95)
        l(gold,u-s,81,u+s*5,81)
        l(oak,u-s,82,u+s*5,82)
for x,X in [(13,52),(73,142),(391,460),(481,520)]:window(x,X)
# Puerta de dos hojas, cristales y tiradores de latón
plank(234,54,299,153)
plank(232,53,301,59,1)
for x in (239,267):
    plank(x,60,x+27,151,1)
    frame(x+3,64,x+24,105,[honey,dark,ink])
    sky(x+6,67,15,35)
    for u in (x+13,):
        b(u,66,u+1,102,wood)
        l(oak,u,67,u,101)
    b(x+5,82,x+22,83,wood)
    for u in (x+3,x+15):
        frame(u,114,u+9,146,[oak,dark,wood,mid])
        l(oak,u+3,144,u+3,117,u+6,117)
        l(dark,u+6,125,u+6,142)
    u=x+(23 if x==239 else 4)
    b(u-1,106,u+1,112,deep)
    o(u,108,2,2,dark);o(u,108,1,1,honey);dot(u,107,ivory)
l(ink,237,152,296,152,w=2)
def picture(x,y):
    frame(x,y,x+30,y+22,[deep,oak,gold,wood,ivory])
    b(x+5,y+5,x+25,y+17,'#ea9960')
    o(x+18,y+9,3,3,ivory)
    p('#814653',x+5,y+14,x+12,y+7,x+21,y+14,x+25,y+11,x+25,y+17,x+5,y+17)
    p('#344441',x+5,y+11,x+13,y+15,x+24,y+9,x+25,y+17,x+5,y+17)
    l('#a5ad72',x+9,y+17,x+14,y+15,x+18,y+16)
picture(316,69)
def bottle(x,y,h):
    base,lit=r.choice([('#264339','#608653'),('#61312b','#ae5540'),('#283848','#607481')])
    b(x-2,y-h+4,x+2,y,ink);b(x-1,y-h,x+1,y-3,ink)
    b(x-1,y-h+5,x+1,y-1,base);l(lit,x-1,y-h+5,x-1,y-2)
    b(x,y-h,x,y-h+5,base);b(x-1,y-h,x+1,y-h+1,oak)
    b(x-1,y-5,x+1,y-3,'#d7c191');dot(x,y-4,wood)
for x,y in [(188,85),(352,81),(352,100)]:
    for i in (x+4,x+24):b(i,y+4,i+2,y+7,dark)
    plank(x,y,x+31,y+4)
    for i in range(x+4,x+30,6):bottle(i,y-1,ri(11,14))
l(deep,151,69,165,60,179,69)
b(148,68,183,99,'#223033')
frame(148,68,183,99,[ink,honey,wood,deep])
for y in range(74,96,5):
    o(155,y,1,1,'#dad1ae')
    for x in range(159,ri(168,175)):
        dot(x,y+ri(-1,0),'#beb9a0')
    l('#d4bc9f',175,y,177,y)
for u,v in [(6,62),(62,226),(226,308),(308,472),(472,530)]:
    for x in range(u,v):
        y=int(51+7*sin(pi*(x-u)/(v-u)))
        dot(x,y,deep)
        if (x-u)%13==7:
            p(deep,x-4,y,x+4,y,x,y+7)
            p(r.choice(pal('ce5543 e4af4e 478383 7e944a f5d7a0')),x-3,y,x+3,y,x,y+5)
lamps=[33,108,202,331,425,500]
for x in lamps:
    b(x-1,4,x,55,ink)
    b(x-3,51,x+2,54,deep)
    o(x,61,5,3,gold);o(x,61,3,2,'#fffada')
    p(ink,x-11,60,x-4,52,x+4,52,x+11,60)
    p(wood,x-9,59,x-3,53,x+3,53,x+9,59)
    p(oak,x-8,59,x-3,53,x,53,x-3,59)
    l(honey,x-10,60,x+10,60)
    l(gold,x-8,61,x+8,61)
wall=glow(im,[(x,62,23,20,(70,43,21)) for x in lamps]+[(x,61,7,6,(64,53,30)) for x in lamps])
def chair(x,y):
    for u in (x,x+17):
        b(u,y+1,u+3,y+40,ink)
        b(u+1,y+2,u+2,y+38,wood)
        l(oak,u+1,y+2,u+1,y+34)
        b(u,y+1,u+3,y+2,oak);l(honey,u,y+1,u+2,y+1)
        b(u,y+17,u+3,y+18,dark)
    for u in (x+5,x+9,x+13):
        b(u,y+5,u+2,y+17,deep)
        l(mid,u,y+5,u,y+17)
    plank(x-1,y+1,x+21,y+6,1)
    l(honey,x+3,y,x+17,y)
    plank(x,y+16,x+20,y+20)
    b(x+3,y+30,x+17,y+31,dark)
    l(oak,x+3,y+30,x+17,y+30)
    plank(x-1,y+22,x+21,y+27,1)
def glass(x,y):
    b(x-2,y-7,x+2,y,'#78504a')
    b(x-2,y-4,x+2,y-1,'#953644')
    l('#a8b7ba',x-2,y-1,x-3,y-8,x+3,y-8,x+2,y-1)
    l('#d7dadd',x-2,y,x+2,y);l(ivory,x-2,y-7,x-2,y-5)
    dot(x+1,y-3,'#e07d63')
def plate(x,y):
    for j,c in [(2,dark),(1,'#839398'),(0,'#e8dac0')]:o(x,y+j,11,3,c)
    o(x,y,9,2,'#b8b3a4');l(ivory,x-6,y+2,x+5,y+2)
def pastry(x,y):
    for u,v in [(x-4,y-2),(x+3,y-1)]:
        p(dark,u-6,v,u-4,v-4,u,v-6,u+5,v-3,u+6,v,u+4,v+2,u-5,v+2)
        p(oak,u-5,v,u-4,v-3,u,v-5,u+4,v-3,u+5,v,u+3,v+1,u-4,v+1)
        p(honey,u-4,v-2,u-1,v-5,u+3,v-3,u+4,v-1,u-3,v)
        l(gold,u-4,v-2,u-1,v-4,u+2,v-3)
        dot(u,v-2,mid);dot(u+3,v,wood)
def soup(x,y):
    for i,c in enumerate([deep,wood,'#a94725','#ce6130']):
        o(x,y-2-i,9,3,c)
    b(x-11,y-6,x+11,y-5,wood)
    o(x,y-6,9,3,'#ee8a44');o(x,y-6,8,2,'#843522')
    for u,v,c in [(-4,-7,gold),(0,-6,oak),(3,-8,honey),(5,-6,'#62813a'),(-2,-6,'#648337')]:
        o(x+u,y+v,2,1,c);dot(x+u-1,y+v-1,ivory)
    l(honey,x-6,y-3,x-2,y-3)
    for u in (-3,2):l('#e9c99b',x+u,y-11,x+u-1,y-13,x+u+1,y-16)
def bread(x,y):
    o(x,y-2,8,4,dark);o(x,y-3,8,3,oak)
    for u in (-5,-2,3):
        o(x+u,y-6,3,2,honey);l(gold,x+u-2,y-6,x+u,y-8)
    for u in range(-5,6,3):l(wood,x+u,y-3,x+u+1,y)
    l(honey,x-7,y-4,x+6,y-4)
def candle(x,y):
    o(x,y,4,1,deep);l(honey,x-2,y-1,x+2,y-1)
    b(x-1,y-9,x+1,y-2,'#dfb36b');l(ivory,x-1,y-9,x-1,y-3)
    o(x,y-12,1,2,honey);l('#ffffde',x,y-13,x,y-11)
def cloth(x,y,X,Y):
    b(x,y,X,Y,'#c5b498')
    b(x,y,X,y+8,'#f3e4c6')
    for u in (x+1,X-2):b(u,y,u+1,Y,'#ac4941')
    for u in range(x+4,X-3,5):
        l('#ae9c8a',u,y+10,u,Y-3)
        l('#d9ccb0',u+1,y+10,u+1,Y-3)
    l('#934237',x,Y-2,X,Y-2)
    for u in range(x+1,X,2):dot(u,Y+1,ivory)
def table(x,i):
    for u in (x-31,x+24):
        plank(u,126,u+7,152)
        b(u,143,u+7,144,dark);l(oak,u,145,u+7,145);l(mid,u+2,135,u+2,142)
    plank(x-33,126,x+33,134)
    p(ink,x-36,123,x-32,114,x+32,114,x+36,123)
    p(oak,x-35,123,x-31,115,x+31,115,x+35,123)
    for u in range(-24,30,12):l(mid,x+u,115,x+int(u*1.12),123)
    plank(x-36,123,x+36,128,1)
    for u in (x-31,x+31):dot(u,125,gold)
    z=x+(-4 if i%2 else 4)
    cloth(z-12,115,z+12,139)
    plate(z,121)
    (soup if i in (1,3) else pastry)(z,120)
    s=1 if i%2 else -1
    bread(x+s*22,121);glass(x-s*23,120)
    candle(x+s*13,116)
    glass(x-s*15,118)
    return x+s*13
layer(24,42);chair(1,0);seat=im
layer()
for x in (75,179,354,458):
    for u in (x-34,x+34):
        if u not in (109,145,388,424):chair(u-10,110)
for i in range(3):chair(113+i*4,111-i*7)
im.alpha_composite(seat.transpose(Image.Transpose.ROTATE_90),(385,130))
candles=[table(x,i) for i,x in enumerate((75,179,354,458))]
def plant(x):
    for i in range(10):
        u=x+ri(-16,16);v=ri(91,121)
        l('#453526',x,134,u,v,w=2)
        for j in range(12):
            a=u+ri(-6,6);h=v+ri(-6,10)
            o(a,h,ri(1,3),2,r.choice(pal('213227 394d26 52622e 74843b')))
            l('#94a757',a-1,h-1,a,h-2)
    for i in range(24):
        a=x+ri(-17,17);h=ri(95,120)+abs(a-x)//3
        for j in range(6):
            u=a+ri(-3,3);v=h+ri(-2,3)
            o(u,v,2,2,'#762047')
            o(u,v-1,1,1,r.choice(pal('c32666 de397b a4245b')))
            dot(u-1,v-2,'#ff81a2')
        dot(a,h,ivory)
    for j,c in enumerate(pal('392027 753324 a3492d cd683b f4995e')):
        p(c,x-13+j,131,x+13-j*4,131,x+9-j*3,152-j,x-9+j,152-j)
    plank(x-14,129,x+14,135,1)
    l(gold,x-9,140,x+7,140)
    l(wood,x-9,142,x+8,142)
plant(23);plant(510)
props=im
a=Image.alpha_composite(wall,props)
a=glow(a,[(x,104,7,9,(72,48,19)) for x in candles])
y,x=np.indices((154,534))
light=.86-.23*(abs(x-267)/267)**3-.34*np.exp(-y/25)-.35*np.exp(-((y-153)/6)**2)
light-=.17*((y>=50)&(y<100))
for u in lamps:light+=.38*np.exp(-((x-u)/17)**2-((y-62)/16)**2)
for u in candles:light+=.21*np.exp(-((x-u)/20)**2-((y-110)/13)**2)
rgb=np.asarray(a)[:,:,:3]*light[:,:,None]+[2,4,9]
scene=Image.fromarray(rgb.clip(0,255).astype('uint8'))
# Piso proyectado desde el centro
y,x=np.indices((100,534))
depth=1+y/42
u=(x-267)/depth+267
v=176*y/(42+y)
j=np.floor((u-3)/22).astype(int)
dx=(u-3)%22
dy=(v+(j*47)%97)%97
rng=np.random.default_rng(845)
tone=rng.uniform(-10,10,(40,5))[j+5,((v+(j*47)%97)//97).astype(int)]
wave=dx+.37*np.sin(v*.16+j*8)+.21*np.sin(v*.4+u)
grain=np.sin(wave*2+j*11+np.sin(v/14))+.6*np.sin(wave*4)
tone+=np.round(grain*2)*2
tone+=np.where((grain>1)&(np.sin(v*.46+u)>.28),7,0)
seams=Image.new('L',(534,100),0)
pen=ImageDraw.Draw(seams)
for k in range(25):
    a=3+22*k
    z=round(267+(a-267)*(1+99/42))
    pen.line((a+1,0,z+1,99),13)
    pen.line((a,0,z,99),42)
tone+=np.where(np.asarray(seams)==42,-42.0,np.asarray(seams).astype(float))
tone+=np.where(dy<2.2/depth**2,-34,np.where(dy<4/depth**2,12,0))
reflex=sum(np.exp(-((x-q)/25)**2) for q in lamps)
tone+=reflex*(15+5*np.cos(y*2.6))*np.exp(-y/76)
shade=(1-.36*(abs(x-267)/267)**2)*(.99-.25*(y/100)**2-.57*np.exp(-y/6))
for q in [23,75,126,179,354,408,458,510]:
    shade-=.16*np.exp(-((x-q)/28)**2-(y/3)**2)
floor=Image.fromarray((((np.array([142,96,66])+tone[:,:,None]*[1,.83,.56])*shade[:,:,None])+[3,6,12]).clip(0,255).astype('uint8'))
bg=Image.new('RGB',(1600,760))
bg.paste(scene.resize((1602,462),N).crop((1,2,1601,462)))
bg.paste(floor.resize((1602,300),N).crop((1,0,1601,300)),(0,460))
# Mesas cercanas, por delante de la zona jugable
layer(267,31)
for x in (0,190):
    plank(x,8,x+76,34,1)
    b(x+2,10,x+74,25,oak)
    for u in range(3,74,8):l(mid,x+u,10,x+u-1,25)
    plank(x,24,x+76,30,1)
    cloth(x+24,10,x+50,33)
    plate(x+37,17)
    glass(x+20,12)
    glass(x+59,8)
    glass(x+66,13)
for x,y in [(0,2),(81,0),(163,2),(244,1)]:chair(x,y)
im=im.resize((534,62),N)
d=ImageDraw.Draw(im)
for x in (0,380):
    for u,v in ((40,24),(118,16),(132,26)):
        l('#fff4c6',x+u-4,v-13,x+u-4,v-9)
        l('#d4c6a8',x+u-3,v,x+u+3,v)
        l('#e79676',x+u-3,v-8,x+u+1,v-8)
    l('#faf2dc',x+65,38,x+82,38)
    for i in range(40):
        u=ri(5,142);v=ri(52,55)
        l(r.choice([honey,mid]),x+u,v,x+u+ri(1,6),v)
front0=im
arr=np.array(im)
arr[:,:,:3]=arr[:,:,:3]*[.42,.41,.46]+[5,6,13]
arr[arr[:,:,3]==0]=0
front=Image.new('RGBA',bg.size)
front.paste(Image.fromarray(arr).resize((1602,186),N).crop((1,0,1601,185)),(0,575))
assert front.getchannel('A').getbbox()[1]>=575 and not front.crop((700,0,900,760)).getbbox()
preview=Image.alpha_composite(bg.convert('RGBA'),front).crop((320,90,1280,630))
ref=Image.open(D.parents[3]/'Assets/_Projet/Resources/UI/VS/fondo_cocina.png')
comp=Image.new('RGB',(1600,1520))
comp.paste(bg);comp.paste(ref,(0,760))
for name,img in [('salon',wall),('muebles',props),('piso',floor),('primer_plano',front0),('grilla',scene),('camara',preview)]:
    save(img,F/(name+'.png'))
for name,img in [('fondo_comedor',bg),('frente_comedor',front),('comparacion_comedor',comp)]:
    save(img,D/(name+'.png'))
