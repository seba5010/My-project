"""Papel de la boleta a mano (efectivo) y de la boleta digital (tarjeta). Los datos los escribe el juego encima."""
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
import random, math, os
random.seed(5010)
W,H,S=210,264,4            # tamaño final y supersampling
OUT='Assets/_Projet/Resources/UI/Receipts/'; os.makedirs(OUT,exist_ok=True)
F='Assets/_Projet/Resources/Fonts/'
def font(n,s): return ImageFont.truetype(F+n,int(s*S))
def sc(*a): return [v*S for v in a]
def layer(): return Image.new('RGBA',(W*S,H*S),(0,0,0,0))
def shadow(mask,off,blur,a):
    sh=layer(); sh.paste((40,22,10,a),(off[0]*S,off[1]*S),mask); return sh.filter(ImageFilter.GaussianBlur(blur*S))
def grad(c1,c2,mask):
    g=Image.new('L',(64,64)); g.putdata([min(255,int((x+y)*255/126)) for y in range(64) for x in range(64)])
    g=g.resize((W*S,H*S)); im=Image.composite(Image.new('RGBA',(W*S,H*S),c2),Image.new('RGBA',(W*S,H*S),c1),g); im.putalpha(mask); return im
def fibers(im,mask,n,cols,a):
    f=layer(); d=ImageDraw.Draw(f)
    for _ in range(n):
        x,y=random.random()*W*S,random.random()*H*S; t=random.random()*6.28; l=random.uniform(1,4)*S
        d.line([x,y,x+math.cos(t)*l,y+math.sin(t)*l],fill=random.choice(cols)+(a,),width=S//2)
    f.putalpha(ImageChops.multiply(f.getchannel('A'),mask)); im.alpha_composite(f)
def poly(pts):
    m=Image.new('L',(W*S,H*S),0); ImageDraw.Draw(m).polygon([(x*S,y*S) for x,y in pts],fill=255); return m
def final(im,name):
    im=im.resize((W,H),Image.LANCZOS)
    a=im.getchannel('A').point(lambda v:0 if v<10 else v); im.putalpha(a); im.save(OUT+name); print(name,im.size,len(set(im.getdata())))

# ---------------------------------------------------------------- boleta a mano
im=layer()
def talon(x0,y0,x1,y1,curl):
    top=[]; x=x0
    while x<x1: top+=[(x,y0+random.uniform(0,1.6)),(min(x+2,x1),y0+random.uniform(0,1.6))]; x+=3
    return top+[(x1,y1-curl),(x1-curl,y1),(x0,y1)]
copy=poly([(p[0],p[1]) for p in talon(17,17,203,257,0)])         # copia rosada detrás
im.alpha_composite(shadow(copy,(1,2),2.2,120)); im.alpha_composite(grad((246,196,190,255),(219,150,146,255),copy))
paper=poly(talon(8,8,196,250,17))
im.alpha_composite(shadow(paper,(2,2),1.6,110)); im.alpha_composite(grad((255,251,234,255),(238,222,186,255),paper))
fibers(im,paper,900,[(196,170,120),(255,255,250),(170,150,110)],60)
d=ImageDraw.Draw(im)
green=(44,104,76,255); gl=(96,150,118,255); red=(190,44,38,255)
hd=Image.new('RGBA',im.size,(0,0,0,0)); q=ImageDraw.Draw(hd)              # talón engomado
q.rectangle(sc(8,8,196,24),fill=(150,40,34,255)); q.rectangle(sc(8,8,196,11),fill=(198,72,58,255)); q.rectangle(sc(8,21,196,24),fill=(104,24,22,255))
hd.putalpha(ImageChops.multiply(hd.getchannel('A'),paper)); im.alpha_composite(hd)
for x in (34,102,170):                                                    # corchetes
    d.rounded_rectangle(sc(x-9,14,x+9,17.6),S,fill=(78,82,90,255)); d.line(sc(x-8,14.7,x+8,14.7),fill=(226,232,238,255),width=S)
for x in range(12,196,5): d.ellipse(sc(x,27,x+1.8,28.8),fill=(196,176,136,255))   # troquel
d.rounded_rectangle(sc(14,34,190,240),3*S,outline=green,width=int(1.5*S)); d.rounded_rectangle(sc(17,37,187,237),2*S,outline=gl,width=S//2+1)
d.rounded_rectangle(sc(124,42,182,66),2*S,outline=red,width=int(1.2*S))   # recuadro del número
for y in (92,110,127,144,161): d.line(sc(24,y,180,y),fill=gl,width=S)       # cliente, 3 platos y propina
d.rounded_rectangle(sc(74,176,182,204),2*S,fill=(228,238,214,255),outline=green,width=int(1.4*S)); d.line(sc(76,178,180,178),fill=(250,255,240,255),width=S)
ring=layer(); r=ImageDraw.Draw(ring)                                      # aro de café
for k in range(5): r.arc(sc(150+k*.4,206+k*.3,186-k*.4,242-k*.3),20+k*40,300+k*22,fill=(128,78,34,70),width=S)
ring=ring.filter(ImageFilter.GaussianBlur(S*.5)); ring.putalpha(ImageChops.multiply(ring.getchannel('A'),paper)); im.alpha_composite(ring)
st=Image.new('RGBA',(84*S,30*S),(0,0,0,0)); t=ImageDraw.Draw(st)          # timbre
t.rounded_rectangle(sc(2,2,82,28),4*S,outline=(196,40,44,215),width=2*S); t.rounded_rectangle(sc(5,5,79,25),3*S,outline=(196,40,44,180),width=S//2+1)
t.text((42*S,15*S),'PAGADO',font=font('Fredoka-Bold.ttf',16),fill=(196,40,44,225),anchor='mm')
for _ in range(500): x,y=random.random()*84*S,random.random()*30*S; t.ellipse([x,y,x+S*.8,y+S*.8],fill=(0,0,0,0))
st=st.rotate(9,expand=True,resample=Image.BICUBIC); im.alpha_composite(st,(22*S,203*S))
fold=poly([(196,233),(179,250),(182,236)]); im.alpha_composite(shadow(fold,(-1,-1),1.4,110))   # esquina doblada
im.alpha_composite(grad((255,250,236,255),(206,184,140,255),fold))
final(im,'boleta_manual.png')

# ---------------------------------------------------------------- boleta digital
im=layer()
def zig(y,up):
    p=[]; x=12
    while x<198: p+=[(x,y),(x+3.1,y+(-3.4 if up else 3.4))]; x+=6.2
    return p+[(198,y)]
paper=poly(zig(12,True)+zig(249,False)[::-1])
im.alpha_composite(shadow(paper,(2,3),2.2,130)); im.alpha_composite(grad((255,255,255,255),(218,226,236,255),paper))
fibers(im,paper,350,[(190,200,214),(255,255,255)],60)
curl=layer(); c=ImageDraw.Draw(curl)                                      # curvatura del rollo
for i in range(16): c.line(sc(12+i*.8,8,12+i*.8,253),fill=(90,110,136,int(44*(1-i/16)))); c.line(sc(198-i*.8,8,198-i*.8,253),fill=(70,90,120,int(64*(1-i/16))))
curl=curl.filter(ImageFilter.GaussianBlur(S*.8)); curl.putalpha(ImageChops.multiply(curl.getchannel('A'),paper)); im.alpha_composite(curl)
d=ImageDraw.Draw(im); navy=(28,58,92,255)
hm=Image.new('L',im.size,0); ImageDraw.Draw(hm).rounded_rectangle(sc(20,20,190,62),5*S,fill=255)
im.alpha_composite(shadow(hm,(0,1),1,110)); im.alpha_composite(grad((48,96,146,255),(18,40,68,255),hm))
d.rounded_rectangle(sc(20,20,190,62),5*S,outline=(12,30,52,255),width=S); d.line(sc(25,22,185,22),fill=(132,180,222,255),width=S)
cx,cy=42,41                                                               # moneda con el edificio del banco
for rr,col in ((15,(122,78,16,255)),(14,(214,156,44,255)),(12.4,(250,212,104,255)),(11.2,(226,170,58,255))): d.ellipse(sc(cx-rr,cy-rr,cx+rr,cy+rr),fill=col)
d.arc(sc(cx-13,cy-13,cx+13,cy+13),190,275,fill=(255,246,196,255),width=int(1.4*S))
b=(94,56,12,255); d.polygon([(cx*S,(cy-8)*S),((cx-8)*S,(cy-3)*S),((cx+8)*S,(cy-3)*S)],fill=b)
for x in (-6,-2,2,6): d.rectangle(sc(cx+x-1,cy-2,cx+x+1,cy+4),fill=b)
d.rectangle(sc(cx-8,cy+5,cx+8,cy+7),fill=b)
def dash(y):
    for x in range(22,188,6): d.line(sc(x,y,x+3.4,y),fill=(150,164,182,255),width=S)
for y in (88,176,212): dash(y)
d.rounded_rectangle(sc(20,181,190,207),4*S,fill=(226,240,228,255),outline=(66,140,92,255),width=S); d.line(sc(24,183,186,183),fill=(250,255,250,255),width=S)
x=30
while x<180:
    w=random.choice([1,1,1.6,2.4]); d.rectangle(sc(x,218,min(x+w,180),238),fill=(34,42,54,255)); x+=w+random.choice([1,1.4,2])
final(im,'boleta_digital.png')
