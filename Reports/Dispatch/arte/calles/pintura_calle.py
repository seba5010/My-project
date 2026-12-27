# Linea blanca y flecha de un solo sentido, pintadas sobre el asfalto (32 px por casilla, luego se usan a escala 0.5)
import random
from PIL import Image,ImageDraw,ImageFilter
random.seed(7)
O='Reports/Dispatch/arte/calles/'
a=Image.open('Assets/_Projet/Art/Environment/Tiles/road_asphalt_vicuna.png').convert('RGBA'); n=0
p=a.load()
for y in range(a.height):
    for x in range(a.width):
        r,g,b,t=p[x,y]
        if r-b>40 and r>90:
            v=min(255,int(.45*r+.45*g+.1*255)+random.randint(-8,8)); p[x,y]=(v,v,max(0,v-6),t); n+=1
a.save(O+'road_asphalt_linea_blanca.png')
# flecha hacia arriba (norte), 32x96
S=4; W,H=32*S,96*S
m=Image.new('L',(W,H),0); d=ImageDraw.Draw(m)
d.rectangle([13*S,36*S,19*S-1,92*S],fill=255); d.polygon([(16*S,4*S),(26*S,40*S),(6*S,40*S)],fill=255)
m=m.resize((32,96),Image.LANCZOS)
f=Image.new('RGBA',(32,96),(0,0,0,0)); q=f.load(); k=m.load()
gast=Image.effect_noise((32,96),60).filter(ImageFilter.GaussianBlur(1.1)).load()
for y in range(96):
    for x in range(32):
        if k[x,y]>90:
            borde=k[min(31,x+1),y]<90 or k[x,min(95,y+1)]<90; luz=k[max(0,x-1),y]<90 or k[x,max(0,y-1)]<90
            v=226+random.randint(-9,7)+(12 if luz else 0)-(34 if borde else 0)
            al=235 if gast[x,y]<150 else (120 if gast[x,y]<164 else 0)
            q[x,y]=(min(255,v),min(255,v),min(255,v-7),al)
f.save(O+'road_flecha_norte.png')
b=Image.open(O+'road_asphalt_linea_blanca.png'); c=Image.new('RGBA',(32*5,32*6),(50,52,56,255))
for i in range(6): c.paste(b,(64,32*i))
for x in (24,104): c.alpha_composite(f,(x-8 if x<64 else x,48))
c.resize((800,960),Image.NEAREST).convert('RGB').save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/calle.png'); print(n,a.size)
