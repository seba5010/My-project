# Vereda de cemento (misma pieza de 4 baldosas grises biseladas, con la junta suave) y paso de cebra ancho. Los originales quedan en arte/calles_viejas.
import random,math,uuid,re,shutil,os
from PIL import Image
T='Assets/_Projet/Art/Environment/Tiles/'; R='Assets/_Projet/Resources/Floor/'
def vereda():
    random.seed(7); im=Image.new('RGBA',(32,32)); p=im.load(); tono=[0,-4,-3,3]
    for q in range(4):
        X,Y=q%2*16,q//2*16
        for y in range(16):
            for x in range(16):
                v=141+tono[q]+2.2*math.sin(x*.7+q*2+y*.35)+random.uniform(-3.2,3.2)
                if x==15 or y==15: v=112+random.uniform(-4,4)          # junta
                elif x==0 or y==0: v+=11                              # canto con luz
                elif x==14 or y==14: v-=11                            # canto en sombra
                if (x,y) in((0,0),(14,14),(0,14),(14,0)): v-=9        # esquinas gastadas
                p[X+x,Y+y]=(round(v-3),round(v),round(v+5),255)
    for x,y,d in ((5,6,-7),(22,4,-7),(27,10,7),(9,24,-7),(24,26,-7),(4,20,10),(20,21,8),(12,9,8)): a=p[x,y]; p[x,y]=tuple(c+d for c in a[:3])+(255,)
    return im
def cebra():                                                    # 5 casillas de calle por 2 de fondo; barras gastadas, el asfalto se ve por debajo
    random.seed(3); im=Image.new('RGBA',(80,32),(0,0,0,0)); p=im.load()
    for b in range(5):
        x0=4+b*16
        for x in range(x0,x0+9):
            for y in range(1,31):
                borde=x in(x0,x0+8) or y in(1,30); n=math.sin(x*1.3+b*2)*math.sin(y*.55+b)+random.uniform(-.5,.5)
                huella=abs(y-10)<3 or abs(y-22)<3                    # huellas de rueda
                if (borde and random.random()<.09) or n>(1.12 if huella else 1.34): continue
                v=232+random.uniform(-7,7)-(20 if huella else 0)-(16 if x==x0+8 or y==30 else 0); p[x,y]=(round(v),round(v),round(v-4),round(235 if not borde else 200))
    return im
if __name__=='__main__':
    v=vereda(); [v.save(d+'floor_cement_vicuna.png') for d in (T,R)]; z=cebra()
    for d in (T,R):
        z.save(d+'road_crosswalk_ancho_vicuna.png'); m=d+'road_crosswalk_ancho_vicuna.png.meta'
        if not os.path.exists(m):
            t=open(d+'road_crosswalk_vicuna.png.meta',encoding='utf-8').read(); t=re.sub(r'guid: [0-9a-f]{32}','guid: '+uuid.uuid4().hex,t,1); t=re.sub(r'spriteID: \w+','spriteID: '+uuid.uuid4().hex,t); open(m,'w',encoding='utf-8',newline='\n').write(t)
    a=v.convert('RGB').resize((1,1),Image.BOX).getpixel((0,0)); print('promedio',a)
    M=Image.new('RGB',(320,192)); [M.paste(v.convert('RGB'),(x,y)) for x in range(0,320,32) for y in range(0,192,32)]; asf=Image.new('RGB',(320,80),(50,50,53)); M.paste(asf,(0,56)); c=z.rotate(90,expand=True); M.paste(c,(140,56),c); M.resize((1280,768),0).save('Reports/QA_Capturas/vereda_y_cebra.png')
