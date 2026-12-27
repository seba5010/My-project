from pathlib import Path
from PIL import Image,ImageDraw
from math import *
import random as r
D=Path(__file__).resolve().parent
F=D/'fuentes_plaza'
F.mkdir(exist_ok=True)
A=D.parents[3]/'Assets/_Projet/Resources'
N=Image.Resampling.NEAREST
def save(im,p):
    if p.exists() and Image.open(p).tobytes()==im.tobytes():return
    with p.open('xb') as f: im.save(f,'PNG')
def pal(s):return ['#'+v for v in s.split()]
def layer():
    global im,d
    im=Image.new('RGBA',(534,154))
    d=ImageDraw.Draw(im)
def box(x,y,X,Y,c):d.rectangle((int(x),int(y),int(X),int(Y)),c)
def line(c,*pt,w=1):d.line(pt,c,w)
def poly(c,*pt):d.polygon(pt,c)
def oval(x,y,a,b,c):d.ellipse((int(x-a),int(y-b),int(x+a),int(y+b)),c)
def pix(x,y,c):d.point((int(x),int(y)),c)
def full():return im.resize((1602,462),N).crop((1,2,1601,462))
def original(name):
    a=Image.open(A/('Decorations/decor_'+name+'.png')).convert('RGBA')
    return a.resize((a.width*2,a.height*2),N)
R=r.randint
r.seed(36)
layer()
for y in range(154):
    t=min(1,y/90)
    line((int(59+128*t),int(150+75*t),int(215+28*t)),0,y,534,y)
for j,p in enumerate([pal('948d93 b39f92 cbb5a2 e1c7ab'),pal('847f89 a29084 b8a08b d5b898')]):
    h=[int(80+13*j+6*sin(x*.048+j)+4*sin(x*.11)+2*sin(x*.27)+r.random()*1.5) for x in range(535)]
    for x,y in enumerate(h):line(p[1],x,y,x,150)
    for x in range(0,534,3):
        y=h[x]
        poly(p[0 if h[x+1]>y else 2],x,y,x+R(-7,3),y+R(5,13),x-11,y+17)
        line(p[3],x,y,x-3,y+3)
# Iglesia
red,dark,cream,white,slate,glass=pal('ad5443 773c39 dfcdb5 fff3d6 54617a 38394b')
x=154
box(127,99,181,133,red)
box(146,78,162,102,red)
for u in (147,160,128,134,143,148,160,165,174,179):
    y=79 if u in (147,160) else 101
    box(u,y,u+1,97 if y==79 else 130,white)
    box(u-1,y,u+2,y+1,cream)
for u,y in ((154,86),(138,113),(154,113),(170,113)):
    for a,c in [(5,cream),(4,glass),(3,dark)]:
        oval(u,y,a,a,c)
        box(u-a,y,u+a,y+12,c)
    line(cream,u-3,y,u+3,y)
    line(cream,u,y-4,u,y+11)
for y,a in [(99,28),(79,10),(72,8),(66,5)]:
    box(x-a,y,x+a,y+2,dark)
    box(x-a,y-1,x+a,y,cream)
    line(white,x-a,y-1,x+a,y-1)
poly(white,142,99,154,93,166,99)
poly(dark,146,98,154,95,162,98)
box(147,68,161,77,red)
for u in range(148,162,4):
    box(u,68,u+1,77,white)
    line(glass,u+2,70,u+2,75)
poly(slate,147,67,154,54,161,67)
poly(cream,148,66,154,54,153,66)
line(dark,154,51,154,55)
line(dark,152,52,156,52)
sky=full()
tower=original('torre_bauer')
sky.alpha_composite(tower,(1066,151))
layer()
green=pal('203f43 28564a 39704b 578844 81a844 abc84f d6de69')
sage=pal('23454a 315f52 44805b 609853 86b354 b1ca68 dbe57c')
purple=pal('343650 514578 68529b 8665ba a27bd4 c49aea e3bdff')
wood=pal('302e38 483838 60443a 845939 a57546 cd995c')
gold=pal('405232 627431 95a438 c7b331 e7bf28 ffd940 fff39b')
def bunch(x,y,a,b,p,k,hang=0):
    # grupos de hojas escalonados
    for i in range(15):
        u=R(-a,a)
        v=R(-b,b)
        if u*u/a**2+v*v/b**2>1.25:continue
        X,Y=x+u,y+v
        s=R(2,5)
        q=max(0,min(4,k-int((u/a+v/b)*1.45)+R(-1,0)))
        poly(p[q],X-s,Y,X-s+1,Y-2,X,Y-3,X+s,Y-1,X+s-1,Y+2,X-1,Y+3)
        if hang:
            for n in range(2):
                z=X+R(-3,3)
                for l in range(R(3,hang)):
                    if R(0,7):pix(z+int(sin(l*.4)),Y+l,p[q+R(0,1)])
        for n in range(5):
            z,t=X+R(-s,1),Y+R(-4,0)
            line(p[q+R(1,2)],z,t,z+R(0,2),t-R(0,1))
def crown(x,y,a,b,p,hang=0):
    for j in range(65):
        t=r.random()*tau
        m=sqrt(r.random())
        u,v=int(a*m*cos(t)),int(b*m*sin(t))
        bunch(x+u,y+v,max(4,a//4),max(4,b//4),p,2-round(u/a+v/b),hang)
def branch(x,y,X,Y,w):
    for i,c in enumerate(wood[:5]):
        a=w-2*i
        if a<=0:break
        line(c,x-i,y,X-i,Y,w=a)
    for _ in range(w*2):
        t=r.random()
        u=x+(X-x)*t+R(-w//3,w//3)
        v=y+(Y-y)*t
        line(r.choice(wood[1:5]),u,v,u+(X-x)*.08,v+(Y-y)*.08)
def tree(x,y,a,b,p,hang=0):
    branch(x,140,x-4,y+27,12)
    for i in range(8):
        u=x+R(-a,a)
        branch(x-3,y+R(26,47),u,y+R(-6,17),R(3,6))
    for i in range(5):
        line(wood[i],x-5,130,x+R(-14,14),141,w=2)
    crown(x,y,a,b,p,hang)
box(0,120,534,153,'#839d49')
for y,c in enumerate(pal('506947 8eac52 b3c45e ebd3ac bfa48d a69a90 cbc1aa d9ccb1 d2c6b1 bbb3a1 a69f92 948e87 c9bca6 d6cbb5 d8ceba b3a593')):
    line(c,0,138+y,534,138+y)
for x in range(0,535,16):
    bunch(x,127 if 135<x<175 else 117,16,11,sage,2)
    bunch(x,126,12,7,green,2)
    line('#647444',x,137,x+R(9,26),137,w=2)
for x,y,a,b in [(110,104,21,20),(190,95,19,20),(263,103,32,20),(366,107,32,16),(421,90,20,25),(522,86,39,30)]:
    tree(x,y,a,b,sage)
# escenario con velas tensadas
base=im.copy()
layer()
for u,v,w in [(410,87,12),(474,86,12),(442,69,14)]:
    for i in [-1,1]:
        line(cream,u+i*w,v,442-i*9,127)
        line(slate,u+i*w,v,442+i*18,131)
    for i in range(-w,w+1):
        Y=v+int(3*(1-(i/w)**2))
        line(pal('235548 36735a 438960 59a461 78b96a')[0 if abs(i)==w else 1+(i%5!=0)+(i<0)+(i%6==1)],u+i,Y,u+(442-u)*.32+i*.62,116)
        pix(u+i,Y,'#c9df97')
    for e in (-1,1):
        line('#294e4a',u+e*w,v,u+(442-u)*.32+e*w*.62,114)
        line(cream,u+e*w+e,v,u+(442-u)*.32+e*w*.62+e,114)
    for i in [-8,0,8]:
        line('#2d684c',u+i,v+3,u+(442-u)*.32+i*.62,114)
for u in range(398,493):
    t=abs(u-445)/47
    y=109+int(5*t*t)+(5 if t>.65 else 0)
    box(u,y,u,137,cream if t>.65 else ['#93a2ae','#a0afb9','#aebcc5','#c1c8cb','#ced1cd'][int((u-398)/20)])
    line(white,u,y,u,y+1)
    if u%8==0 and t<.65:box(u,118,u+1,119,slate)
    y=136-int(5*t*t)
    box(u,y,u,y+5,'#b2a799')
    line(white,u,y,u,y+1)
    pix(u,y+5,slate)
tree(45,52,62,48,green,20)
tree(220,54,46,31,purple)
base.alpha_composite(im,(-19,0))
im=base
d=ImageDraw.Draw(im)
tree(513,51,37,41,sage,18)
tree(351,110,25,11,green,9)
tree(119,112,11,10,green,11)
# palmera canaria
x,y=307,76
branch(x,141,x,y,13)
for i in range(80):
    u,v=x+R(-5,4),R(y,136)
    line(r.choice(wood[1:]),u,v,u+2,v+1)
for j in range(62):
    a=(-1)**j*R(19,50)
    h=R(6,36)
    if j<10:a*=.4;h=4
    if j>=48:a*=.48;h=R(26,35)
    for i in range(31):
        t=i/30
        u,v=x+a*t,y-h*4*t*(1-t)+t*(24 if j<10 else (-5 if j>=48 else 9))
        p=wood if j<10 else green
        q=R(1,3)
        line(p[q],u,v,u+a*.09,v+R(3,10)*(1.4-t))
        line(p[q+2],u,v,u+a*.11,v-3+7*t)
        pix(u,v,p[5])
r.seed(80)
for i in range(13):
    a=(i-6)*6
    for n in range(23):
        t=n/22
        u,v=307+a*t,75-(27-abs(a)*.27)*sin(t*2.45)-t*6
        line(green[R(1,3)],u,v,u+a*.07,v+R(3,7))
        line(green[R(4,5)],u,v,u+a*.085,v-2+t*4)
        pix(u,v,green[3])
r.seed(80)
crown(182,122,14,7,gold)
for u in (8,80,200,282,391,486,526):
    bunch(u,133,13,6,green,2)
state=r.getstate()
bunch(102,65,9,5,green,13)
bunch(401,112,8,5,sage,8)
r.setstate(state)
iron=pal('25303a 394350 56616a 848e90 b8baae')
stone=pal('4a4850 65616a 827c79 a59d91 c2bcad ded7c5 f7eed7')
def shadow(x,y,w):oval(x+3,y,w,2,'#686264')
for x in [73,186,345,479]:
    shadow(x,148,9)
    box(x-1,92,x+1,148,iron[0])
    line(iron[3],x-1,93,x-1,146)
    for i in range(4):
        box(x-3+i,147-i*3,x+3-i,148-i*3,iron[1])
    poly(iron[0],x-5,87,x+5,87,x+2,95,x-2,95)
    poly('#efd9a1',x-3,88,x+3,88,x+1,93,x-1,93)
    line(iron[1],x,88,x,94)
    oval(x,86,6,2,iron[0])
    line(iron[3],x-4,85,x,85)
    line(iron[0],x,82,x,85)
for x in [38,148,373,503]:
    shadow(x,150,23)
    for u in [x-15,x+15]:
        line(iron[0],u,127,u,148,w=2)
        line(iron[0],u,141,u+3,149,w=2)
        line(iron[3],u,141,u+2,147)
    for y in [128,133,140]:
        for i,c in enumerate(pal('ffbd60 e58a39 b75728 6c3828')):
            line(c,x-19,y+i,x+19,y+i)
        for u in [x-15,x+15]:pix(u,y+1,iron[1])
    for u in [x-18,x+18]:
        line(iron[0],u-2,140,u-2,137,u,136,u+2,137,u+2,140)
# pedestal y busto
x=108
shadow(x,150,15)
for y,a,h in [(144,12,5),(140,9,4),(116,6,24),(113,8,4),(110,5,3)]:
    for i in range(-a,a+1):
        q=1 if i==a else 2 if i>a*.45 else 5 if i==-a else 4
        line(stone[q],x+i,y,x+i,y+h)
    line(stone[6],x-a,y,x+a,y)
    line(stone[1],x-a,y+h,x+a,y+h)
bronze=pal('443433 674534 956043 bd8451 e6b676')
poly(bronze[0],100,109,101,104,105,102,105,95,110,94,112,98,111,102,115,104,116,109)
poly(bronze[2],101,108,102,104,106,102,109,109)
poly(bronze[1],109,108,111,103,114,104,115,108)
oval(108,98,3,4,bronze[1])
line(bronze[3],105,97,106,95,109,95)
line(bronze[4],106,98,105,100,107,100)
line(bronze[3],101,105,105,103,107,106)
# muro y medallon
box(430,126,484,148,stone[1])
for j in range(5):
    for i in range(431,480,9):
        u,v=i+R(0,1),127+j*4
        box(u,v,u+7,v+3,r.choice(stone[2:4]))
        line(stone[4],u,v+1,u+2,v,u+6,v)
        line(stone[1],u+4,v+3,u+7,v+2)
line(stone[5],430,126,484,126)
for i,c in enumerate([bronze[0],bronze[4],bronze[2],'#498172']):
    oval(456,137,10-i,10-i,c)
for i in range(8):
    t=i*pi/4
    line(bronze[3],456,137,456+7*cos(t),137+7*sin(t),w=2)
oval(456,137,4,4,bronze[1])
oval(455,136,3,3,bronze[4])
# pileta
x=267
shadow(x,151,62)
for i,c in enumerate(stone[1:5]):
    oval(x,140-i,79,13,c)
oval(x,136,79,13,stone[6])
oval(x,136,70,10,stone[2])
oval(x,137,69,9,'#367e92')
oval(x,138,68,8,'#62bbcc')
for _ in range(125):
    u,v=R(-63,63),R(-6,6)
    if (u/64)**2+(v/7)**2<1:
        line(r.choice(pal('478fa7 9de1dd d6f6ea 4caabe')),x+u,138+v,x+u+R(1,5),138+v)
for u in [222,310]:
    oval(u,140,13,2,'#376f80')
    box(u-10,134,u+10,139,stone[2])
    line(stone[4],u-10,137,u+6,137)
    for _ in range(90):
        a,b=R(-10,10),R(-3,2)
        oval(u+a,132+b,1,1,r.choice(green[1:5] if b>0 else gold[2:]))
back=full()
layer()
for i in range(-79,80):
    f=sqrt(1-(i/79)**2)
    y=136+round(13*f)
    z=136+round(10*sqrt(max(0,1-(i/70)**2)))
    for j in range(5):
        pix(x+i,y+j,stone[[5,3,3,2,1][j]-(abs(i)>68)])
    line(stone[6 if i%23 else 5],x+i,z,x+i,y)
    if R(0,3)==1:pix(x+i,y+2,stone[4])
for i in range(17):
    t=i*pi/16
    line(stone[3],x+70*cos(t),136+10*sin(t),x+79*cos(t),136+13*sin(t))
front=full()
scene=Image.alpha_composite(sky,back)
scene.alpha_composite(original('monumento_mistral'),(704,313))
scene.alpha_composite(front)
# pavimento
r.seed(72)
floor=Image.new('RGB',(800,150))
d=ImageDraw.Draw(floor)
def hash2(i,j):return (i*17713+j*7349+i*j*307)%971/971
def color(c,k):return tuple(max(0,min(255,int(v+k))) for v in c)
for y in range(150):
    scale=1+y/61
    depth=15*(1-1/scale)
    j=int(depth)
    for x in range(800):
        u=(x-400)/(32*scale)
        i=int(u//1)
        a,b=(u%1)*32*scale,(depth%1)*4*scale**2
        c=(196,191,180)
        k=hash2(i,j)*13-6
        if 5.57<abs(u)%12<6.43 or j in (4,9):
            c=(176,111,88)
            a=(u*5%1)*6.4*scale
            if j==9:b=(depth*3%1)*4*scale**2/3
            k=hash2(int(u*5//1),j)*14
        elif 2.1<abs(u)%6<3.8:
            U,V=u*2,depth*1.4
            ds=sorted(((U-m-hash2(m,n))**2+(V-n-hash2(n,m+12))**2,m,n) for m in range(int(U//1)-1,int(U//1)+2) for n in range(int(V)-1,int(V)+2))
            dist,m,n=ds[0]
            k=hash2(m,n)*31-32
            if ds[1][0]-dist<.09/scale:k=12
            a=b=5
        k+=-39 if a<.8 or b<.75 else 17 if a<1.6 or b<1.5 else 0
        if R(0,19)==0:k+=R(-10,10)
        pix(x,y,color(c,k-y*.16))
mask=Image.new('L',floor.size)
d=ImageDraw.Draw(mask)
for side in [0,800]:
    for i in range(110):
        x=side+R(-195,195)
        y=R(0,160)
        for j in range(23):
            oval(x+R(-30,30),y+R(-9,9),R(3,14),R(1,4),R(135,240))
floor=Image.composite(floor.convert('RGB').point(lambda v:int(v*.58)),floor,mask).resize((1600,300),N)
final=Image.new('RGB',(1600,760))
final.paste(scene)
final.paste(floor,(0,460))
for name,a in [('cerros_torre',sky),('plaza',back),('borde',front),('piso',floor)]:
    save(a,F/(name+'.png'))
save(final,D/'fondo_plaza.png')
comp=Image.new('RGB',(1600,1520))
comp.paste(final)
comp.paste(Image.open(A/'UI/VS/fondo_cocina.png'),(0,760))
save(comp,D/'comparacion_plaza.png')
