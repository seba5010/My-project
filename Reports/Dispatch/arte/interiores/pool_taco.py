# Pool El Taco Chueco por dentro (segun el dueño: 4 mesas y una tele chica colgada en el muro). Galpon techado, muro de adobe pintado, luces bajas sobre cada mesa.
import sys; sys.path[:0]=['Reports/Dispatch/arte/casino2']
from plantas import *
from casino_salon import *
from casino_salon import brillo
Q='Reports/QA_Capturas/interiores/'
PET=['7fc8c0','3f9690','246e6c','17504f','0e3737','082323']; PAN=['7fe0b0','37a878','1f7d58','145a42','0c3c2e']; ROJO=['ff9a8a','e04438','b42a2c','7c1822','480c16']; ADO=['f0d8b0','dcb888','c09a68','9a7448','6e5030']
KB=['f8c820','2458d0','e02c30','7a34b4','f47c20','149458','9a2030','26262e']
def bolita(f,x,y,n,g=2.6):
    k=c(KB[(n-1)%8]); ks=['ffffff','%02x%02x%02x'%k[:3],'%02x%02x%02x'%tuple(round(v*.45) for v in k[:3])]
    mancha(f,x,y,g,g,lambda a:1,ks,a=.42,k=.5); n>8 and (f.R(round(x-1),round(y-g),round(x+1),round(y-g),'fbf6e6'),f.R(round(x-1),round(y+g),round(x+1),round(y+g),'d8d0bc')); f.px(round(x-1),round(y-1),'ffffff')
def mesa_pool(seed,juego):                                       # mesa vista en 3/4: marco de caoba, pano, troneras, patas torneadas
    W,H=168,132; f=Fa(W,H,seed); x0,x1,y0,y1=6,161,8,88; by=124; suelo(f,x0+6,x1-6,by-6,9,150)
    for X in(x0+13,x1-14,x0+62,x1-63):                           # patas torneadas
        atras=X in(x0+62,x1-63); 
        for y in range(y1+10,by-(5 if atras else 0)):
            t=(y-y1-10)/(by-y1-10); w=(6.4 if not atras else 5)*(1-.42*math.sin(min(1,t*1.15)*math.pi)**2+.12*math.sin(t*21))
            for e in range(-round(w),round(w)+1): f.px(X+e,y,ramp(NOG,max(0,min(.99,.24+.34*(e+w)/(2*w+.1)+.14*t+r(.03)))))
        mancha(f,X,by-(7 if atras else 2),7,2.6,lambda a:1,ORO)
    for y in range(y0,y1+17):                                    # marco con esquinas redondas y faldon curvo
        for x in range(x0,x1+1):
            u=max(x0+13-x,x-x1+13,0); v=max(y0+11-y,0) if y<50 else max(y-y1+11,0); fr=y>y1 and u<=13
            if math.hypot(u,v*1.1)<=13 or (fr and y<=y1+16-round(3.4*abs(math.sin((x-x0)*math.pi/52)))-(u*u*.03)):
                ve=.05*math.sin(x/11+2*math.sin(y/3.2))+.03*math.sin(x/3.1+y); t=.24+ve+.14*(x-x0)/155
                if y>y1-1: t+=.20+.016*(y-y1)
                f.px(x,y,ramp(NOG,max(0,min(.99,t+r(.02)))))
        for x in(x0,): pass
    for x in range(x0+9,x1-8): f.px(x,y0,NOG[0]); f.px(x,y1,ramp(ORO,.1+.5*(x-x0)/155)); f.mul(x,y1+1,.7)
    px0,px1,py0,py1=x0+15,x1-15,y0+12,y1-11
    for y in range(py0-4,py1+5):
        for x in range(px0-5,px1+6):
            d=min(x-px0,px1-x,(y-py0)*1.2,(py1-y)*1.2); f.px(x,y,ramp(PAN,max(0,min(.99,(.06 if y<py0+2 else .16) if d<0 else .28+.55*math.hypot((x-83)/78,(y-46)/40)**1.8+r(.03)))))
    for x in range(px0,px1+1): [f.mul(x,py0+j,.62+.10*j) for j in range(4)]
    for tx in(px0-2,83,px1+2):
        for ty in(py0-2,py1+2): mancha(f,tx,ty,6.6,5.4,lambda a:1,ORO,a=.36); mancha(f,tx,ty+.6,4.8,3.9,lambda a:1,['2a2024','120c10','050306'],a=.4)
    for q in(1,2,3): [f.dib('.w.\nwww\n.w.',x-1,y-1,{'w':c('f4f0ff')}) for x in(round(px0+(83-px0)*q/4),round(83+(px1-83)*q/4)) for y in(y0+5,y1-5)]
    random.seed(seed*7)
    if juego==0:                                                 # triangulo armado
        n=0
        for q in range(5):
            for j in range(q+1): n+=1; mancha(f,110+q*5+1,46+(j-q/2)*5.4+2,2.8,1.8,lambda a:1,['0c3c2e','08281f']); bolita(f,110+q*5,46+(j-q/2)*5.4,[1,9,2,10,8,3,11,4,12,5,13,6,14,7,15][n-1])
        mancha(f,50,48,2.8,1.8,lambda a:1,['0c3c2e','08281f']); mancha(f,49,46,2.7,2.7,lambda a:1,['ffffff','f4eee0','b0a690'],a=.3)
    else:
        for n in random.sample(range(1,16),7)+[0]: x,y=random.randint(px0+8,px1-8),random.randint(py0+8,py1-6); mancha(f,x+1,y+2,2.8,1.8,lambda a:1,['0c3c2e','08281f']); bolita(f,x,y,n) if n else mancha(f,x,y,2.7,2.7,lambda a:1,['ffffff','f4eee0','b0a690'],a=.3)
        a,b=(34,70),(108,58) if juego==1 else (96,24); 
        for q in range(3): linea(f,a[0],a[1]+q-1,b[0],b[1]+q-1,(PINO[0],PINO[2],PINO[4])[q])
        linea(f,a[0],a[1],round(a[0]+(b[0]-a[0])*.3),round(a[1]+(b[1]-a[1])*.3),TER[4],2); f.px(b[0],b[1],'4a90cc')
    f.R(70,y0+2,74,y0+5,'2c80c8'); f.R(70,y0+2,74,y0+2,'8ae0ff')
    return f,by,(x0+2,x1-2,84)
def tacos(f,x0,y0,n=7):                                          # taquera de muro
    w=n*11+12; 
    for y in range(y0,y0+84):
        for x in range(x0,x0+w):
            u=abs((x-x0-w/2)/(w/2)); 
            if y-y0<9 and u>1-(y-y0)/30-.0 and False: continue
            t=y0+round(5*math.cos((x-x0)/w*2*math.pi)+4) if y<y0+12 else y0
            if y>=t: f.px(x,y,ramp(NOG,max(0,min(.99,.34+.05*math.sin(y/9+3*math.sin(x/4.))+.2*(x-x0)/w+(-.22 if y==t or x==x0 else .3 if x==x0+w-1 or y==y0+83 else 0)+r(.03)))))
    for q in range(n):
        x=x0+10+q*11; 
        for y in range(y0+15,y0+78): t=(y-y0-15)/63; g=1 if t<.45 else 2; ks=['ffffff','d8d0c0'] if t<.04 else PINO if t<.62 else (TER,AZU,VER,ORO,VIO,NEG,CEL)[q%7]; [f.px(x+e,y,ramp(ks,.18+.28*(e+1))) for e in range(0,g+1)]; f.mul(x+g+1,y,.7)
    for y in(y0+24,y0+70): f.G(x0+3,y,x0+w-4,y+4,NOG,.05,.3,.5); f.R(x0+3,y,x0+w-4,y,NOG[0]); [f.R(x0+9+q*11,y,x0+12+q*11,y+2,NOG[5]) for q in range(n)]
    for q in range(5): bolita(f,x0+w//2-16+q*8,y0+5+abs(q-2),(1,2,3,5,6)[q],2.8)
    [f.mul(x,y0+84+j,.70+.09*j) for x in range(x0+2,x0+w+3) for j in range(3)]
def tele(f,x,y):                                                 # tele chica en su brazo, con el partido
    f.G(x+20,y-14,x+25,y,MET,.3,.3,.4); f.G(x+14,y-17,x+31,y-13,MET,.2,.3,.4)
    for j in range(38):
        for i in range(56):
            u=max(3-i,i-52,0); v=max(3-j,j-34,0)
            if math.hypot(u,v)<=3.3: f.px(x-5+i,y+j,ramp(NEG,.12+.4*(i+j)/92))
    for j in range(3,32):
        for i in range(3,53):
            k=ramp(['8ce070','4cae48','2c7c34'],.2+.18*((i//6)%2)+.3*j/32) if j>9 else ramp(['5a4a8a','30285c'],r(.4)+.5)
            f.px(x-5+i,y+j,k); 
    [f.px(x-5+i,y+20+round(0),'d8ffd0') for i in range(3,53) if False]; f.R(x+20,y+10,x+20,y+31,'c8f0c0'); [f.px(round(x+20+7*math.cos(a/8)),round(y+21+5*math.sin(a/8)),'c8f0c0') for a in range(51)]
    for i,(a,b) in enumerate(((4,16),(12,25),(26,14),(33,24),(38,18),(9,20))): k=('e02c30','f4f4ff')[i%2]; f.R(x+a,y+b,x+a+1,y+b+2,k); f.px(x+a,y+b-1,'d89a6a'); f.R(x+a,y+b+3,x+a+1,y+b+3,'202028')
    f.px(x+24,y+19,'ffffff'); f.R(x,y+4,x+17,y+8,'101820'); f.txt('2',x+2,y+4,'ffffff',None,L3); f.txt('1',x+12,y+4,'ffffff',None,L3); f.R(x+7,y+5,x+9,y+7,'e02c30')
    [f.P.__setitem__((x+30+q,y+4+q),mez(f.P[x+30+q,y+4+q],c('ffffff'),.35)) for q in range(16)]; f.px(x+22,y+35,'ff4040'); brillo(f,x+22,y+30,62,46,'b0ffc8',.20)
def lampara(f,cx,y):                                             # lampara larga de tres campanas
    f.R(cx-44,0,cx-44,y-6,NEG[1]); f.R(cx+44,0,cx+44,y-6,NEG[1]); f.G(cx-52,y-7,cx+52,y-4,ORO,.05,.5,.4)
def meson():                                                     # donde se paga la entrada y se arrienda el equipo
    f=Fa(150,94,21); by=88; suelo(f,4,146,by-1,6,130)
    for y in range(38,by):
        for x in range(4,147):
            u=(x-75)/71.5; e=abs(u)**6*5
            if y<=by-1-e: 
                p=(x-4)%29; t=(y-38)/50; f.px(x,y,ramp(PET,max(0,min(.99,.22+.18*(u+1)/2+.22*t+(.30 if p in(0,28) else -.12 if p==1 else .10 if 5<p<24 and 48<y<80 else 0)+(.16 if (y in(48,80) and 5<=p<=24) else 0)+r(.03)))))
    vetas(f,1,28,149,37,PINO,10,.12); [f.px(x,28,PINO[0]) for x in range(1,150)]; [f.px(x,38,PINO[5]) for x in range(1,150)]; [f.mul(x,39+j,.6+.12*j) for x in range(4,147) for j in range(3)]
    [bolita(f,18+q*29,64,(1,3,8,2,6)[q],6) for q in range(5)]
    f.G(100,8,130,26,NEG,.12,.3,.4); f.G(103,11,127,17,LIM,.2,.3,.3); f.txt('1500',107,12,'0c2412',None,L3); [f.R(103+q*5,20,106+q*5,21,'c8ccd4') for q in range(5)]; f.R(97,26,133,29,NEG[3])
    for q in range(4): x=14+q*7; [f.px(x+e,y,ramp(['8ad0ff','2c80c8','144a84'],.1+.2*(e+2)+.02*(y-20))) for e in range(0,6) for y in range(21,28)]; f.R(x,21,x+5,22,'b8ecff')
    vaso(f,60,27,'ffb040'); vaso(f,68,28,'ff6a4a'); mancha(f,84,25,6,3.4,lambda a:1,TER); [mancha(f,80+q*4,22-(q%2),2.4,2,lambda a:1,PINO) for q in range(3)]
    return f,by,(4,146,30)
def nevera():                                                    # vitrina de bebidas
    f=Fa(50,108,22); by=102; suelo(f,5,44,by-1,5,130)
    for y in range(4,by):
        for x in range(5,45):
            u=max(9-x,x-40,0); v=max(9-y,0)
            if math.hypot(u,v)<=5: f.px(x,y,ramp(ROJO,.2+.35*(x-5)/40+.16*(y/by)+r(.02)))
    f.txt('BEBIDAS',25-f.ancho('BEBIDAS',L3)//2,9,'ffffff',ROJO[4],L3); f.G(9,18,41,90,['e8fbff','a8e0f0','5aa4bc'],.1,.3,.4)
    for j in range(4):
        for q in range(5): x=11+q*6; y=33+j*18; k=(ROJO,ORO,VER,VIO,NAJ)[(q+j)%5]; [f.px(x+e,y-h,ramp(k,.15+.22*e)) for e in range(4) for h in range(8)]; f.R(x+1,y-11,x+2,y-8,k[2]); f.px(x+1,y-12,'ffffff')
        f.R(9,34+j*18,41,35+j*18,'ffffff')
    [f.P.__setitem__((14+q//3,20+q),mez(f.P[14+q//3,20+q],c('ffffff'),.5)) for q in range(60)]; f.R(42,48,43,66,MET[1]); [f.R(11,by-9+q*3,39,by-9+q*3,ROJO[4]) for q in range(2)]
    return f,by,(5,45,14)
def banca(ks=TER,w=96):                                          # banca tapizada para mirar las partidas
    f=Fa(w+8,54,23); by=49; suelo(f,5,w+3,by-1,5,125)
    for y in range(6,28):
        for x in range(5,w+4):
            u=(x-5)%24; b=6+round(2.4*abs(math.cos((x-5)*math.pi/24)))
            if y>=b: f.px(x,y,ramp(ks,max(0,min(.99,.20+.018*(y-6)+.10*(x-5)/w+(.26 if u in(0,23) else .12*abs(u-12)/12)+r(.03)))))
    [mancha(f,17+q*24,17,1.7,1.7,lambda a:1,ORO) for q in range((w-6)//24)]
    for y in range(26,38): [f.px(x,y,ramp(ks,.06+.05*(y-26)+.10*(x-5)/w+(.22 if (x-5)%24==0 else 0)+r(.02))) for x in range(4,w+5)]
    f.G(5,38,w+3,40,NOG,.2,.3,.3); [f.R(x,41,x+3,by-1,NOG[3]) or f.R(x,41,x,by-1,NOG[1]) for x in(8,w//2+2,w-4)]; return f,by,(5,w+3,18)
def afiche(f,x,y,w,h,t1,t2,ks,n):
    caja(f,x-2,y-2,x+w+2,y+h+2,NOG,.2,.3,.3)
    for j in range(h+1): [f.px(x+i,y+j,ramp(ks,.1+.7*math.hypot((i-w/2)/w,(j-h*.45)/h)+(.10 if int(math.degrees(math.atan2(j-h*.45,i-w/2))//15)%2 else 0)+r(.02))) for i in range(w+1)]
    bolita(f,x+w//2,y+round(h*.48),n,8); f.txt(t1,x+w//2-f.ancho(t1,L3)//2,y+4,'ffffff',ks[-1],L3); f.txt(t2,x+w//2-f.ancho(t2,L3)//2,y+h-8,'fff0a0',ks[-1],L3); [f.mul(X,y+h+3,.72) for X in range(x-1,x+w+4)]
def pool():
    W,H,YM=608,512,124; S=Salon('pool_taco','Pool El Taco Chueco',W,H); S.YM=YM; f=Fa(W,H,91); cx=W//2
    for x in range(W):                                           # muro de adobe estucado, bicolor, con cerchas de madera
        for y in range(YM):
            on=.025*math.sin(x/17+2*math.sin(y/11))+.02*math.sin(x/5.3+y/7); f.px(x,y,ramp(ADO,.10+on+.10*y/YM+r(.02)) if y<72 else ramp(PET,.18+on+.006*(y-72)+r(.02)))
        [f.px(x,72+j,ramp(ORO,.1+.3*j)) for j in range(3)]; [f.px(x,YM-8+j,ramp(NOG,.2+.08*j+r(.02))) for j in range(8)]
        for y in range(12): f.px(x,y,ramp(NOG,.42+.05*math.sin(x/19+y)+.025*y+r(.03)))
        [f.mul(x,12+j,.60+.06*j) for j in range(7)]
    for X in(150,cx,W-150):                                      # pies derechos y diagonales de la cercha
        for y in range(10,YM): [f.px(X-6+i,y,ramp(NOG,.16+.055*i+.05*math.sin(y/6+i)+r(.03))) for i in range(12)]
        [f.mul(X+6+j,y,.72+.07*j) for y in range(14,YM) for j in range(4)]
        for s in(-1,1): [f.px(X+s*(6+q)+0,38-q+e,ramp(NOG,.2+.10*e)) for q in range(26) for e in range(6)]
    tacos(f,26,28); afiche(f,W-134,32,34,48,'TORNEO','SABADO',P('morado') if 0 else VIO,8); afiche(f,W-88,32,34,48,'BOLA','OCHO',TER,1); tele(f,214,44)
    for x0 in(338,):                                             # pizarra de precios
        caja(f,x0,28,x0+100,96,NOG,.2,.3,.3); f.G(x0+4,32,x0+96,92,['3c4c4a','26302f','161d1d'],.2,.3,.4); f.txt('PRECIOS',x0+50-f.ancho('PRECIOS')//2,36,'ffe27a')
        for q,(a,b) in enumerate((('ENTRADA','1500'),('EQUIPO','5000'),('TACO PROPIO','0'))): f.txt(a,x0+9,50+q*12,'ffffff',None,L3); f.txt(b,x0+91-f.ancho(b,L3),50+q*12,'9affb0',None,L3); [f.px(x,54+q*12,'6a7a78') for x in range(x0+11+f.ancho(a,L3),x0+88-f.ancho(b,L3),3)]
        f.txt('SIN PELEAS',x0+50-f.ancho('SIN PELEAS',L3)//2,85,'ff9a9a',None,L3)
    # piso de cemento pulido, con brillo y juntas suaves
    for y in range(YM,H-14):
        for x in range(8,W-8):
            n=math.sin(x/31+1.7*math.sin(y/23))+.6*math.sin(x/11-y/17)+.4*math.sin(y/7+x/41); j=(x-8)%75==0 or (y-YM)%75==0; f.px(x,y,ramp(['c8b8a8','a08e80','7a6a62','584c4a','3a3234'],max(0,min(.99,.42+.055*n+(.16 if j else 0)+r(.025)))))
    oscuro(f,8,W-9,YM,12,.5); [f.mul(8+j,y,.7+.03*j) for y in range(YM,H-16) for j in range(10)]
    M=[(108,316),(332,316),(108,466),(332,466)]; 
    for y in range(YM,H-14):                                     # penumbra suave y charco de luz calida bajo cada lampara
        for x in range(8,W-8):
            l=sum(math.exp(-1.5*(((x-a-84)/112)**2+((y-b+34)/74)**2)) for a,b in M); l=min(1.25,l); f.mul(x,y,(.74+.44*l,.72+.37*l,.76+.22*l))
    # letrero de neon
    t='EL TACO CHUECO'
    bordes(f,NOG,0,16,ORO[1]); portal(f,cx,NOG); felpudo(f,cx,'TACO',PET[1:]+[PET[-1]],H-42); S.fondo(f)
    S.muro(0,0,W,YM+2); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,cx-28,H); S.muro(cx+28,H-18,W,H); S.ent=(cx,H-32); S.sal=(cx-26,H-14,cx+26,H)
    for n,(x,y) in enumerate(M): S.pieza(f'mesa{n+1}',mesa_pool(n+3,(0,1,2,1)[n])); S.pon(f'mesa{n+1}',x,y)
    S.pieza('meson',meson()); S.pon('meson',400,186); S.pieza('nevera',nevera()); S.pon('nevera',550,158)
    S.pieza('banca',banca()); S.pon('banca',30,166); S.pon('banca',150,166)
    for n,k in enumerate((TER,PET)): S.pieza(f'taburete{n+1}',piso_taburete(k,n+3))
    for n,(x,y) in enumerate(((64,250),(64,300),(64,410),(520,262),(520,410),(520,456))): S.pon(f'taburete{n%2+1}',x,y)
    S.pieza('mata',monstera(6,.62,mac=['e0a070','b8683a','7e4224'])); S.pon('mata',8,232); S.pon('mata',536,350)
    S.gente('barman',462,138,0)
    for n,(x,y) in enumerate(M): S.punto(f'mesa{n+1}',x+84,y+8,'@pool','Jugar pool',44)
    S.punto('meson',470,204,'La entrada son mil quinientos y el equipo cinco mil. Si traes tu propio taco, el arriendo no se cobra. En El Cachivache, acá a la vuelta por San Martín, los venden.','Hablar en el mesón',38)
    S.punto('tele',236,150,'Dan el partido de siempre: los dos equipos juegan mal, pero acá todos opinan como si fueran el técnico.','Mirar la tele',26)
    S.punto('tacos',70,176,'Los tacos del local. Hay uno derecho, pero siempre llega alguien antes que tú.','Mirar los tacos',24)
    S.guarda(Q+'48_pool_taco.png')
if __name__=='__main__': pool()
