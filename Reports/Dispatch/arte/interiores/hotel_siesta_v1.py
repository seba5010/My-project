# Hotel La Siesta Larga: patio de luz con escalera roja, corredor blanco y jardin al centro. 20 x 13 casillas.
from salon import *
S=Salon('hotel_siesta','Hotel La Siesta Larga',640,416); W,H=S.W,S.H; YM=128
CAL=['fffcf4','f4ecdc','e4d8c2','c8b89c','9c8a70']; RJM=['e08a5a','b85a34','943c22','6c2816','46180c','2a0e06']; CER=['e8c0a8','cc967c','aa7058','82503e','5a3428']
def fondo():
    f=Fa(W,H,121)
    for y in range(YM,H-14):                                     # palmetas de ceramica rosada
        for x in range(8,W-8):
            u,v=(x-8)//20,(y-YM)//20; a,b=(x-8)%20,(y-YM)%20; random.seed(u*37+v*91); k=random.uniform(-.09,.09); random.seed(x*7919+y*104729)
            f.px(x,y,ramp(CER,.24+k+.12*(y-YM)/280+r(.03)+(.30 if a==0 or b==0 else -.09 if a==1 or b==1 else 0)))
    for y in range(232,372):                                     # jardin central con sendero de losas
        for x in range(196,532):
            e=min(x-196,531-x,y-232,371-y)
            if e<6: f.px(x,y,ramp(PIED,.15+.08*e+(.3 if (x if e==min(y-232,371-y) else y)%13==0 else 0)+r(.03)))
            else: f.px(x,y,ramp(['7a5638','5a3c24','3c2614'],.35+r(.2)))
    cesped(f,204,296,240,364); cesped(f,344,524,240,364)
    for y in range(240,364):
        for x in range(296,344): a,b=(x-296)%24,(y-240)%18; f.px(x,y,ramp(BLA,.25+r(.04)+.1*(y-240)/124) if a not in(0,23) and b not in (0,17) else ramp(VER,.5+r(.1)))
    for _ in range(90): x,y=random.choice((random.randint(206,292),random.randint(348,520))),random.randint(244,360); k=random.choice(('ff8ab0','ffd75a','ffffff','ff7a5a','c890f0')); [f.px(x+i,y+j,k) for i,j in ((0,0),(1,0),(0,1),(-1,0),(0,-1))]; f.px(x,y,'fff2a0'); f.px(x,y+2,VER[3])
    f.G(8,16,631,YM-6,CAL,.10,.22,.20,.02)
    for x in range(8,632):
        [f.px(x,YM-6+j,ramp(RJM,.3+.1*j)) for j in range(6)]; [f.px(x,96+j,ramp(CAL,.55+.1*j)) for j in range(2)]
    oscuro(f,8,631,16,12,.62); oscuro(f,8,631,YM,9,.55)
    for x in range(W):                                           # alero blanco con encaje
        for y in range(0,12): f.px(x,y,ramp(ZN2,.2+.4*abs(((x)%9)/9-.4)+.02*y))
        [f.px(x,12+j,ramp(RJM,.1+.2*j)) for j in range(4)]; u=x%12; [f.px(x,16+j,CAL[1 if j<3 else 2]) for j in range(3+round(3*math.sin(u/12*math.pi)))]
        if u==6: f.px(x,18,CAL[4])
    def puerta(x0,y0=52,t=''):
        x1=x0+34; caja(f,x0-5,y0-5,x1+5,YM-1,RJM,.16,.3,.3)
        for y in range(y0,YM):
            for x in range(x0,x1+1): u=(x-x0)%18; b=(y-y0)%24; f.px(x,y,ramp(RJM,.34+r(.03)+(.4 if u in(0,17) else .20 if 3<u<15 and 3<b<21 and (u in(4,14) or b in(4,20)) else 0)))
        for y in range(y0+4,y0+22): [f.px(x,y,ramp(['fff0c0','f8c870','b8803a'],.2+.02*(y-y0)+(.4 if (x-x0)%9==0 else 0))) for x in (*range(x0+4,x0+15),*range(x0+21,x0+32))]
        f.R(x0+15,90,x0+16,94,ORO[1]); f.R(x0+11,y0-18,x0+23,y0-9,RJM[3]); f.txt(t,x0+17-f.ancho(t,L3)//2,y0-16,'fff2d0',None,L3); [f.mul(x1+6,y,.75) for y in range(y0,YM)]
    puerta(300,64,'1'); puerta(420,64,'2'); puerta(560,64,'3')
    def ventana(x0): 
        caja(f,x0-4,54,x0+38,98,RJM,.18,.3,.3)
        for y in range(58,95): [f.px(x,y,ramp(['fffaf0','f0e4d0','c8b498'],.1+.25*abs(math.sin((x-x0)/3.2))+(.3 if y>90 else 0)) if x-x0<10 or x-x0>24 else ramp(['ffe8b0','f0b860','a8742c'],.1+.01*(y-58)*2)) for x in range(x0,x0+35)]
        f.R(x0+17,58,x0+18,94,RJM[2]); f.R(x0,76,x0+34,77,RJM[2]); f.R(x0-6,97,x0+40,101,RJM[0]); f.R(x0-6,101,x0+40,101,RJM[4]); [f.R(x0-2+q*5,92-random.randint(0,5),x0+q*5,97,ramp(VER,random.random()*.7)) for q in range(8)]; [f.R(x0+q*7,90,x0+1+q*7,91,'ff6a9a') for q in range(6)]
    ventana(362); ventana(484)
    # escalera roja que sube al segundo piso
    for n in range(15):
        x=60+n*10; y=YM+22-n*9; 
        for yy in range(y,YM+28): [f.px(x+i,yy,ramp(RJM,.62+.02*i+(.1 if (yy-y)%9<1 else 0)+r(.03))) for i in range(10)] if yy<y+12 else None
        f.R(x-1,y-2,x+11,y,RJM[0]); f.R(x-1,y+1,x+11,y+2,RJM[2]); f.R(x-1,y+3,x+11,y+3,RJM[5])
        for yy in range(y-24,y-2): f.px(x+4,yy,RJM[1]); f.px(x+5,yy,RJM[3])
    linea(f,60,YM-4,206,YM-4-131,RJM[0],3); linea(f,61,YM-2,207,YM-2-131,RJM[2],3); linea(f,62,YM,208,YM-131,RJM[4],2); linea(f,60,YM+24,206,YM+24-131,RJM[4],4)
    for y in range(YM-14,YM+26): [f.px(56+i,y,ramp(RJM,(.05,.2,.35,.5,.75,.95)[i])) for i in range(6)]
    f.R(54,YM-18,63,YM-14,RJM[0]); [f.mul(x,YM+28+j,.65+.1*j) for x in range(54,76) for j in range(3)]
    for y in range(20,40): [f.px(x,y,ramp(RJM,.3+.02*(y-20)+r(.03))) for x in range(196,226)]
    f.R(196,18,226,20,RJM[0]); 
    # rotulo y llavero
    f.R(230,24,296,46,RJM[4]) if 0 else None
    grande(f,'LA SIESTA LARGA',236,26,ORO[:3],RJM[4]); llavero(f,236,62,3,2,RJM[1:]+['1a0804'])
    bordes(f,CAL,0,16,RJM[2]); portal(f,320,RJM); felpudo(f,320,'LA SIESTA LARGA',['b8402a','8a2818','5a140c'])
    for y in range(YM,H-16): [f.mul(8+j,y,.74+.03*j) for j in range(8)]
    return f
ZN2=['f4f7f9','d3dbe0','aeb9c0','8a969f','69757e']
def pilar():
    f=Fa(20,150,5); pie=145; suelo(f,5,15,pie,4,120)
    for y in range(0,pie): [f.px(5+i,y,ramp(RJM,(.05,.14,.24,.32,.38,.46,.56,.70,.85,.95)[i]+r(.025))) for i in range(10)]
    f.R(3,pie-10,17,pie,PIED[2]); f.R(3,pie-10,17,pie-10,PIED[0]); f.R(3,pie,17,pie,PIED[5]); f.R(4,8,16,10,RJM[0]); f.R(4,11,16,11,RJM[4]); return f,pie,(4,16,9)
def hamaca():                                                   # hamaca con almohada: aqui se duerme la siesta
    f=Fa(112,60,5); by=55; ks=['fff6d8','f0b858','d8602c','a03018','5e180c']; suelo(f,14,98,by-1,5,115)
    for x0 in (4,103): f.R(x0,8,x0+4,by-1,NOG[2]); f.R(x0,8,x0,by-1,NOG[0]); f.R(x0+4,8,x0+4,by-1,NOG[4]); f.R(x0-2,by-3,x0+6,by-1,NOG[3])
    for x in range(9,103):
        u=(x-9)/94; y0=12+26*math.sin(u*math.pi)**.8; h=2+12*math.sin(u*math.pi)
        if u<.12 or u>.88: f.px(x,round(y0+h/2),NOG[1]); f.px(x,round(y0),NOG[1]); continue
        for y in range(round(y0-3),round(y0+h)): f.px(x,y,ramp(ks,(.05 if (x//5)%4==0 else .3 if (x//5)%4==1 else .52 if (x//5)%4==2 else .38)+.02*(y-y0)+r(.03)))
        f.px(x,round(y0+h),ks[4]); 
        if x%3==0: [f.px(x,round(y0+h)+j,ks[1]) for j in range(1,5)]
    f.G(22,17,42,27,BLA,.05,.3,.3); f.R(22,17,42,17,"ffffff"); return f,by,(6,106,12)
S.fondo(fondo()); S.pieza('pilar',pilar()); S.pieza('hamaca',hamaca()); S.pieza('recepcion',recepcion(RJM,PINO)); S.pieza('arbol',arbol(VER,['ffe08a','ff9a2a','c85a10'],21)); S.pieza('buganvilia',arbol(VER,['ff9ad8','e83aa0','9a1a6a'],33,.9)); S.pieza('sofa',sofa(NOG,62)); S.pieza('maceta',maceta(BLA,['ffb0d8','ec4a9a','a8206a'],1.1,14)); S.pieza('helecho',maceta(['d98a5c','bd6a40','984e2c','70361c','4c2210'],None,1.2,9))
S.pon('recepcion',470,196); S.pon('hamaca',370,330); S.pon('arbol',190,336); S.pon('buganvilia',440,300); S.pon('sofa',20,250); S.pon('sofa',20,330); S.pon('maceta',12,392); S.pon('maceta',590,392); S.pon('helecho',592,290); S.pon('helecho',250,156); S.pon('maceta',382,156)
for x in (160,540): S.pon('pilar',x,H-22); S.pon('pilar',x,230) if x<300 else None
S.gente('recepcionista',545,166)
S.muro(0,0,640,136); S.muro(54,0,212,156); S.muro(0,0,8,416); S.muro(632,0,640,416); S.muro(0,398,292,416); S.muro(348,398,640,416)
S.ent=(320,388); S.sal=(296,402,344,416)
S.punto('recepcion',545,208,'Shhh... los huéspedes duermen la siesta. ¿Le muestro una pieza?','Hablar'); S.punto('hamaca',426,342,'La hamaca más disputada del hotel.','Mirar')
S.guarda('Reports/QA_Capturas/interiores/25_hotel_siesta.png')
