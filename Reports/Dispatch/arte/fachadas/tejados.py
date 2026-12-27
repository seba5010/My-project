# Techos de hoy vistos desde arriba para el interior de las manzanas: 96x48, se repiten sin costura.
import sys; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from piezas import *
D='Reports/Dispatch/arte/fachadas/'
def panel(ks,seed,paso=8):
    f=Fa(96,48,seed)
    for y in range(48):
        for x in range(96):
            u=x%paso; t=(.05 if u==0 else .30 if u==1 else .72 if u==paso-1 else .36+.012*u)+.06*((y%24)/24)+r(.015)
            if y%24==23: t+=.22
            if y%24==0: t-=.10
            f.px(x,y,ramp(ks,t))
            if y%24==4 and u==paso-1: f.px(x,y,ks[0])                 # tornillo
    return f
def tragaluz(f,x,y):                                    # claraboya de policarbonato
    f.R(x,y,x+13,y+15,'6b7680'); f.G(x+1,y+1,x+12,y+14,['f2fbff','cfeaf5','a4d0e4','7fb4d0'],.05,.4,.35,.02); f.R(x+7,y+1,x+7,y+14,'dfe6ea'); [f.mul(a,y+16,.8) for a in range(x,x+15)]; f.R(x,y,x+13,y,'ffffff')
def estanque(f,x,y):                                    # estanque de agua negro
    for j in range(-6,7):
        for i in range(-6,7):
            d=(i*i+j*j)**.5
            if d<6.4: f.px(x+i,y+j,ramp(['6b7079','454a54','2a2e36','15171c'],.35+(i+j)/18+(.3 if d>5.4 else 0)+r(.02)))
    f.R(x-1,y-1,x+1,y+1,'59606b'); [f.mul(x+i,y+7,.75) for i in range(-4,7)]
def solares(f,x,y):                                     # paneles solares
    for q in range(3):
        a=x+q*11; f.R(a,y,a+9,y+15,'dfe6ea'); f.G(a+1,y+1,a+8,y+14,['5a86c8','2f559a','1d3a72','122650'],.1,.5,.3,.02)
        for k in(4,8,12): f.R(a+1,y+k,a+8,y+k,'7fa4d8')
        f.R(a+4,y+1,a+4,y+14,'7fa4d8')
    [f.mul(a,y+16,.78) for a in range(x,x+33)]
def zincg(): f=panel(('f4f7f9','d9e0e5','bcc6cd','9aa6af','7b8791','5f6a74'),701); tragaluz(f,58,28); return f
def zincr(): f=panel(('f0b0a0','d98a76','c26e5a','a65646','874236','66302a'),702); estanque(f,24,34); return f
def losa():
    f=Fa(96,48,703); f.G(0,0,95,47,['eceef0','dcdfe2','c9cdd2','b4b9bf'],.35,0,0,.035)
    for y in range(0,48,24): f.R(0,y,95,y,'b4b9bf'); f.R(0,y+1,95,y+1,'f2f4f6')
    for x in range(0,96,32): f.R(x,0,x,47,'b4b9bf'); f.R(x+1,0,x+1,47,'f2f4f6')
    solares(f,36,5); f.aire(8,30); return f
C={'tejado_manzana_zinc':zincg,'tejado_manzana_rojo_claro':zincr,'tejado_manzana_losa':losa}
if __name__=='__main__':
    h=Image.new('RGB',(3*392,392),(60,60,60)); i=0
    for n,g in C.items():
        f=g(); f.variantes(D+n)
        for a in range(2):
            for b in range(2): h.paste(f.im.convert('RGB').resize((192,96),0),(i*392+a*192,b*96))
        h.paste(f.im.convert('RGB').resize((384,192),0),(i*392,196)); i+=1
    h.save('Reports/QA_Capturas/tejados_hoy.png')
