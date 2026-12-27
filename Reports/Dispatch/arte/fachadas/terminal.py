# 32 Terminal de buses, rehecho mirando las fotos: casa con reja azul, entrada de vehiculos y casa de ladrillo con arco blanco y portico de fierro.
import sys; sys.path[:0]=['Reports/Dispatch/arte/fachadas','Reports/Dispatch/arte/vehiculos']
from barrio import *
import autos as A
FIB=('fffaf0','ece3d0','cfc3ab','aa9c84','85785f','62573f')         # techo de plancha clara de las fotos
def pegar(f,g,x,y,vent=1):
    for j in range(g.H):
        for i in range(g.W):
            if g.P[i,j][3]: f.px(x+i,y+j,g.P[i,j])
    if vent: f.VID|={(x+i,y+j) for i,j in g.VID}; f.LUZ|={(x+i,y+j) for i,j in g.LUZ}
def ladrillo(f,x0,y0,x1,y1):
    f.G(x0,y0,x1,y1,LADR,.16,.30,.14,.04)
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            if (y-y0)%4==3: f.mul(x,y,(1.13,1.16,1.2))
            elif (x+((y-y0)//4%2)*4)%8==0: f.mul(x,y,(1.1,1.13,1.17))
def plancha(f,x0,y0,x1,y1,incl=3):                                  # zinc ondulado claro
    for y in range(y0,y1+1):
        t=(y-y0)/(y1-y0); d=round(incl*(1-t))
        for x in range(x0+d,x1+1-d): f.px(x,y,ramp(FIB,(.05,.18,.40)[x%3]+.22*t+(.12 if y==y0+(y1-y0)//2 else 0)+.1*(x-x0)/(x1-x0)+r(.02)))
    f.R(x0+incl,y0,x1-incl,y0,'ffffff'); f.R(x0,y1+1,x1,y1+1,CAF[2]); f.R(x0,y1+2,x1,y1+2,CAF[4])
def ventanuco(f,x,y,w=15):                                          # ventana alta y angosta
    f.R(x-1,y-1,x+w,y+6,'2a1c16'); f.vidrio(x,y,x+w-1,y+5,.35,0); [f.R(q,y,q,y+5,NEG[2]) for q in range(x+2,x+w-1,3)]; f.R(x-1,y+7,x+w,y+7,'e8936a')
def corte(f,x0,x1,y0=0):                                            # saca un pedazo conservando luces y vidrios
    g=Fa(x1-x0+1,f.H-y0,1); g.im.paste(f.im.crop((x0,y0,x1+1,f.H)),(0,0)); g.VID={(x-x0,y-y0) for x,y in f.VID if x0<=x<=x1 and y>=y0}; g.LUZ={(x-x0,y-y0) for x,y in f.LUZ if x0<=x<=x1 and y>=y0}; return g
CEZ=['c8dcf6','86aee4','5a86c8','3a62a0','243f70']
def casas_terminal(cerrado=0):
    W,H=272,128; f=Fa(W,H,732); B=118
    # ---- casa izquierda con la reja azul
    f.muro(2,56,69,B,P0); ladrillo(f,2,72,69,B); plancha(f,0,34,72,51); f.sombra(2,69,54,6,.62)
    for a in(8,42):                                                  # ventanas en arco rebajado con reja blanca
        f.R(a-2,64,a+21,85,CAF[3]); f.R(a,62,a+19,63,CAF[3]); f.vidrio(a,66,a+19,83,.25,0); f.R(a+2,64,a+17,65,VI[2]); [f.R(q,64,q,84,'f4f7f9') for q in range(a+1,a+20,3)]; f.R(a,74,a+19,74,'f4f7f9'); f.R(a-3,86,a+22,87,'e8936a')
    f.R(66,54,69,B,LADR[1]); 
    for x in range(1,70,5): f.G(x,86,x+1,B,CEZ,.1,.5,.3); f.R(x,86,x,B,CEZ[0]); [f.mul(x+2,y,.8) for y in range(90,B)]
    for y in(88,B-7): f.R(0,y,72,y+2,CEZ[1]); f.R(0,y,72,y,CEZ[0]); f.R(0,y+2,72,y+2,CEZ[3])
    for x in(0,36,70): f.R(x,83,x+2,B,CEZ[2]); f.R(x,83,x,B,CEZ[0]); f.R(x+2,83,x+2,B,CEZ[4])
    # ---- casa de ladrillo a la derecha
    ladrillo(f,147,64,W-3,B); f.R(147,64,150,B,'f2ece0'); f.R(150,64,150,B,'cbbfae'); f.R(147,B-5,W-3,B,'f6f1e6'); f.R(147,B-5,W-3,B-5,'ffffff'); f.R(147,B,W-3,B,'cbbfae')
    plancha(f,144,42,W-1,59); f.sombra(147,W-3,62,8,.55)
    for a in(156,176,232,250): ventanuco(f,a,69)
    f.R(158,82,186,100,GRI[3]) if False else None
    # sombra diagonal del letrero en el ladrillo
    for y in range(82,B-6):
        for x in range(158,194):
            if (x+y)%26 in range(0,7): f.mul(x,y,.78)
    # arco blanco de entrada
    f.G(200,50,226,B,P0,.0,.3,.2,.01); f.R(200,50,226,50,'ffffff'); f.R(226,51,226,B,P0[4]); f.R(200,50,200,B,'ffffff')
    def den(x,y): f.px(x,y,ramp(['fff0c8','e6c088','a87a4c'],.1+.5*(y-72)/20+.3*(x-205)/16+r(.02))); f.VID.add((x,y))
    arco(f,205,221,84,P0,2,den); f.G(205,85,221,B,['fff0c8','e6c088','a87a4c','6a4a30'],.15,.2,.5,.02); [f.VID.add((x,y)) for x in range(205,222) for y in range(85,B+1)]
    f.R(207,98,212,B,'c8c0b2') if False else None
    if cerrado:
        for q in range(205,222,3): f.R(q,78 if 208<q<219 else 82,q,B,NEG[2])
        for q in(94,108): f.R(205,q,221,q,NEG[1])
        f.R(208,97,218,104,'fffdf4'); f.R(210,99,216,99,'c92a20'); f.R(210,101,215,101,'59636f')
    else:
        for i in range(4): f.R(214+i*2,79+i//2+(i>2),214+i*2,B,NEG[2])
        f.R(214,96,221,96,NEG[1]); f.R(214,108,221,108,NEG[1])
    f.farol(211,60) if False else None; f.R(211,63,215,66,'fff3c0'); f.R(211,62,215,62,NEG[1]); f.LUZ|={(x,y) for x in range(211,216) for y in range(63,67)}
    # portico negro con el letrero de foto
    for x in(196,227): f.R(x,20,x+3,B,NEG[2]); f.R(x,20,x,B,NEG[0]); f.R(x+3,20,x+3,B,NEG[4])
    f.R(180,24,250,33,NEG[4]); f.G(181,25,249,32,NEG,.35,.25,.3,.01); t='CERRADO  ABRE 06' if cerrado else 'BIENVENIDOS'; f.txt(t,216-f.ancho(t,L3)//2,26,'ffb03a',None,L3); f.LUZ|={(x,y) for x in range(182,249) for y in range(26,31)}
    f.R(162,1,266,22,'14182a')
    for y in range(2,22):                                            # cerros de noche con estrellas y luces del pueblo
        for x in range(163,266):
            s=14+3*math.sin((x-163)*.07)+1.5*math.sin((x-163)*.21); f.px(x,y,ramp(['1c2452','3a3f8a','8a5aa8','e08a6a'],(y-2)/14+r(.02)) if y<s else ramp(['5a3a5a','3a2440','2a1a30'],(y-s)/8+r(.03)))
    random.seed(5); [f.px(random.randint(164,264),random.randint(2,9),'ffffff') for _ in range(22)]; [f.px(random.randint(164,264),random.randint(18,21),'ffd95a') for _ in range(26)]
    f.R(162,1,266,1,'8f9ad0'); f.txt('TERMINAL DE BUSES',214-f.ancho('TERMINAL DE BUSES')//2,8,'ffffff','14182a'); print('term',f.ancho('TERMINAL DE BUSES'))
    izq=corte(f,0,73); der=corte(f,144,271)
    for g,w in((izq,70),(der,124)): g.R(2,B+1,w,B+1,'8b8070'); g.piso(1,w,B+3)
    der.G(58,B+1,80,B+2,BLA,.1,.3,.3); return izq,der
def tramo_reja(W=80,H=52,puerta=0,cerrado=0):                      # reja azul de fierro sobre muro bajo
    f=Fa(W,H,740); B=H-8
    if puerta:
        if not cerrado:                                            # corrida hacia un costado
            f.R(0,6,2,B,CEZ[2]); f.R(0,6,0,B,CEZ[0]); f.R(W-3,6,W-1,B,CEZ[2]); f.R(W-3,6,W-3,B,CEZ[0]); 
            for x in range(3,14,2): f.G(x,8,x,B-1,CEZ,.1,.5,.3)
            f.R(3,8,14,9,CEZ[1]); f.R(3,B-4,14,B-3,CEZ[1]); return f
        for x in range(2,W-2,5): f.G(x,8,x+1,B,CEZ,.1,.5,.3); f.R(x,8,x,B,CEZ[0])
        for y in(9,B-5): f.R(0,y,W-1,y+2,CEZ[1]); f.R(0,y,W-1,y,CEZ[0]); f.R(0,y+2,W-1,y+2,CEZ[3])
        for x in(0,W//2-1,W-3): f.R(x,6,x+2,B,CEZ[2]); f.R(x,6,x,B,CEZ[0]); f.R(x+2,6,x+2,B,CEZ[4])
        t='CERRADO'; w=f.ancho(t)+8; a=W//2-w//2; f.R(a,18,a+w,34,NEG[4]); f.G(a+1,19,a+w-1,33,ROJ,.3,.3,.3,.01); f.R(a,18,a+w,18,ROJ[0]); f.txt(t,a+4,21,'ffffff',None); f.R(a+8,30,a+w-8,30,'ffd95a'); return f
    ladrillo(f,0,26,W-1,B); f.R(0,24,W-1,25,'f6f1e6'); f.R(0,B-2,W-1,B,'cbbfae')
    for x in range(1,W,5): f.G(x,4,x+1,24,CEZ,.1,.5,.3); f.R(x,4,x,24,CEZ[0])
    for y in(6,20): f.R(0,y,W-1,y+1,CEZ[1]); f.R(0,y,W-1,y,CEZ[0])
    for x in(0,W//2): f.R(x,1,x+2,B,CEZ[2]); f.R(x,1,x,B,CEZ[0]); f.R(x+2,1,x+2,B,CEZ[4])
    for x in range(W): f.px(x,B+1,'8b8070'); [f.px(x,B+2+j,(22,22,32,110-18*j)) for j in range(5)]
    return f
def piso_patio(W=448,H=336):                                       # losa segun el plano: entrada por Prat (este), salida por O'Higgins (sur)
    f=Fa(W,H,741)
    for y in range(H):
        for x in range(W):
            n=math.sin(x*.031+2)*math.sin(y*.043)+.6*math.sin(x*.011+y*.017); t=.42+.07*n+r(.05)
            if x%56==0 or y%48==0: t+=.20
            elif x%56==1 or y%48==1: t-=.10
            f.px(x,y,ramp(['b9bdc2','9da2a9','858b93','6e747d'],t))
    random.seed(8)
    for _ in range(46):
        a,b,q=random.randint(0,W),random.randint(0,H),random.uniform(1,5)
        for y in range(int(b-q),int(b+q)+1):
            for x in range(int(a-q*1.4),int(a+q*1.4)+1):
                if ((x-a)/(q*1.4))**2+((y-b)/q)**2<1: f.mul(x,y,.93)
    am='f2c230'
    f.G(204,52,352,84,['fbf6ea','e6dfd0','c8bfae'],.1,.3,.4,.03); f.R(204,83,352,84,am); f.R(204,85,352,85,'5b616a')      # anden de la L
    for x in range(204,352,12): f.R(x,52,x,82,'b9b0a0')
    for y in(62,72): f.R(204,y,352,y,'b9b0a0')
    for i in range(4): x=208+i*46; f.R(x,86,x+1,196,am)
    for i in range(3): x=224+i*46; f.R(x,200,x+14,214,am); f.R(x+2,202,x+12,212,'5d636c'); f.txt(str(i+1),x+6,204,'ffffff',None,L3)
    for i in range(6): f.R(20+i*35,196,20+i*35,276,'f4f1e6')        # estacionamiento de taxis y colectivos, bajo y frente al galpon
    def fl(x,y,dx,dy):
        for k in range(18):
            for q in(-1,0,1): f.px(x+dx*k+q*abs(dy),y+dy*k+q*abs(dx),'f4f1e6')
        for k in range(8):
            for q in range(-k,k+1): f.px(x+dx*(25-k)+q*abs(dy),y+dy*(25-k)+q*abs(dx),'f4f1e6')
    fl(424,190,-1,0); fl(232,284,0,1); fl(330,250,-1,0)
    for x in range(206,260,10): f.R(x,322,x+5,335,'f4f1e6')
    for y in range(166,214,10): f.R(434,y,447,y+5,'f4f1e6')
    return f
def ala_prat(cerrado=0,largo=96):                                  # brazo este de la L: techo largo visto de arriba y la casa de ladrillo con el arco adelante
    g=casas_terminal(cerrado)[1]; W=g.W; H=g.H+largo-30; f=Fa(W,H,751); dy=H-g.H; y0,y1=2,dy+46
    for y in range(y0,y1):                                          # dos aguas, cumbrera de norte a sur
        for x in range(0,W):
            u=x/(W-1); t=.10+.24*abs(u-.5)*2+(.20 if u>.5 else 0)+(.0,.08,.20)[y%3]+(.12 if (y-y0)%34==33 else 0)+r(.02); f.px(x,y,ramp(FIB,t))
    f.R(0,y0,W-1,y0,'ffffff'); f.R(0,y0,0,y1,CAF[4]); f.R(W-1,y0,W-1,y1,CAF[4]); f.R(W//2-1,y0,W//2,y1,'ffffff'); f.R(W//2+1,y0,W//2+1,y1,FIB[3])
    for x in(24,96): f.R(x,y0+16,x+14,y0+28,GRI[4]); f.G(x+1,y0+17,x+13,y0+27,VI,.0,.4,.3)
    f.R(20,y0+46,30,y0+52,GRI[3]); f.R(20,y0+46,30,y0+47,GRI[0])
    P=g.P
    for x in range(W):
        for y in range(g.H):
            k=P[x,y]
            if k[3]==255: f.px(x,y+dy,k)
            elif k[3] and y+dy>=y1: f.P[x,y+dy]=k
    f.VID|={(x,y+dy) for x,y in g.VID}; f.LUZ|={(x,y+dy) for x,y in g.LUZ}
    for y in range(y1,H-9): 
        if f.P[W-4,y][3]==255: f.mul(W-4,y,.8)
    f.dy=dy; return f
def oficinas(W=236,H=84):                                          # brazo norte de la L: boleterias, informacion, cafe y banos en modulos
    f=Fa(W,H,742); B=H-4; f.muro(2,20,W-3,B,P0); f.G(2,B-14,W-3,B,VRJ,.2,.3,.3,.02); f.R(2,B-15,W-3,B-15,'ffffff'); plancha(f,0,4,W-1,16); f.sombra(2,W-3,19,6,.66)
    for t,ks,x,w in(('BUSES $3.500',ROJ,7,60),('CAFÉ',MAD,118,40)):
        f.R(x,25,x+w,34,ks[4]); f.G(x+1,26,x+w-1,33,ks,.35,.25,.3,.01); f.R(x,25,x+w,25,ks[0]); f.txt(t,x+w//2-f.ancho(t,L3)//2+1,28,'ffffff',None,L3); f.LUZ|={(a,b) for a in range(x,x+w+1) for b in range(25,35)}
    for i in range(2):
        x=12+i*29; f.R(x-1,38,x+22,59,GRF[3]); f.G(x+1,40,x+20,57,['fff0c0','e0b878','8a6238'],.1,.3,.5); f.R(x+1,53,x+20,57,CAF[1]); f.R(x+1,53,x+20,53,CAF[0]); asoma(f,('banquera_nelda','recepcionista')[i],x+10,41,52,24,x+1,x+20); f.R(x-2,60,x+23,61,GRC[1]); [f.VID.add((a,b)) for a in range(x+1,x+21) for b in range(40,58)]
    f.puerta(76,42,88,B,MAD,1,P0); f.R(95,28,113,46,NEG[4]); [f.R(97,31+j*4,97+(12,14,10,13)[j],32+j*4,('ffb03a','9ee0c0','ffb03a','ff9f8a')[j]) for j in range(4)]; f.LUZ|={(a,b) for a in range(96,113) for b in range(29,46)}
    f.R(116,38,160,60,GRF[3]); f.G(118,40,158,58,['fff0c0','e0b878','7a5230'],.1,.2,.6); f.R(118,52,158,58,MAD[2]); f.R(118,52,158,52,MAD[0]); [f.VID.add((a,b)) for a in range(118,159) for b in range(40,59)]
    for i,x in enumerate(range(121,157,7)): f.R(x,48,x+3,51,('c92a20','fffdf4','f0b93c','8a5a33','3f9a4a','c92a7c')[i]); f.R(x,48,x+3,48,'ffffff')
    for x in(18,120): f.R(x,B-8,x+30,B-6,MAD[1]); f.R(x,B-8,x+30,B-8,MAD[0]); f.R(x+2,B-5,x+3,B,NEG[2]); f.R(x+27,B-5,x+28,B,NEG[2]); f.R(x,B-14,x+30,B-12,MAD[2]); f.R(x,B-14,x+30,B-14,MAD[0])
    f.R(2,B+1,W-3,B+1,'8b8070'); return f
L3.update({'$':'01111 10100 01110 00101 11110','.':'0 0 0 0 1'}); L5.update({'$':'00100 01111 11000 01110 00011 11110 00100','0':'01110 11011 11011 11011 11011 11011 01110','3':'11110 00011 00011 01110 00011 00011 11110','5':'11111 11000 11110 00011 00011 11011 01110'})
VRJ=['7fb08c','4a8060','2f5f46','1f4433','132c22']
VT=['a9c4b2','6f8f7c','4d6d5a','34503f','203428']
def techo_anden(W=344,H=60,pil=(6,86,168,250,332),rh=22):         # cobertizo verde: techo arriba y pilares
    f=Fa(W,H,743)
    for x in pil: f.G(x,rh+2,x+3,H-6,VT,.1,.6,.2); f.R(x,rh+2,x,H-6,VT[0]); f.R(x-2,H-7,x+5,H-4,GRC[2]); f.R(x-2,H-7,x+5,H-7,'ffffff')
    for y in range(2,rh+2):
        for x in range(W): f.px(x,y,ramp(VT,.10+.026*(y-2)+(.0 if x%8 else .16)+(-.05 if x%8==1 else 0)+.12*x/W+r(.02)))
    f.R(0,2,W-1,2,'d8ece0'); f.R(0,3,W-1,3,VT[0]); f.G(0,rh-2,W-1,rh+3,VT,.5,.2,.4,.01); f.R(0,rh-2,W-1,rh-2,VT[0]); f.R(0,rh+4,W-1,rh+4,'14221a')
    for x in range(26,W-20,54): f.R(x,rh+4,x+14,rh+5,'fff9dc'); f.LUZ|={(a,b) for a in range(x,x+15) for b in(rh+4,rh+5)}
    return f
def galpon(W=236,H=264):                                           # galpon grande del oeste (25 x 33 m): tres naves de techo verde visto de arriba, abierto al sur
    f=Fa(W,H,746); B=H-6; yt=H-62; pil=(4,46,92,139,186,W-8)
    for y in range(yt,yt+30):                                       # sombra del interior
        for x in range(4,W-4): f.P[x,y]=(18,24,24,int(150*(1-(y-yt)/30)))
    for x in pil: f.G(x,yt,x+3,B,VT,.1,.6,.2); f.R(x,yt,x,B,VT[0]); f.R(x-2,B-2,x+5,B+1,GRC[2]); f.R(x-2,B-2,x+5,B-2,'ffffff')
    n=3; hn=(yt-2)/n
    for y in range(2,yt):
        i=int((y-2)/hn); u=((y-2)-i*hn)/hn
        for x in range(W):
            t=(.08+.22*u*2 if u<.5 else .42+.30*(u-.5)*2)+(.0 if x%9 else .14)+(-.05 if x%9==1 else 0)+.10*x/W+r(.02); f.px(x,y,ramp(VT,t))
    for i in range(n):
        y=2+round(i*hn); m=y+round(hn/2); f.R(0,y,W-1,y,'d8ece0'); f.R(0,m-1,W-1,m,'d8ece0'); f.R(0,m+1,W-1,m+1,VT[3])
        if i: f.R(0,y-3,W-1,y-1,GRI[3]); f.R(0,y-3,W-1,y-3,GRI[1])
        for x in range(26+(i%2)*22,W-30,62): f.R(x,m-22,x+18,m-8,VT[4]); f.G(x+1,m-21,x+17,m-9,['e8f4f8','b8d0d8','88a4b0'],.1,.4,.3)
        for x in range(60-(i%2)*20,W-20,88): f.R(x,m+8,x+7,m+14,GRI[3]); f.G(x+1,m+8,x+6,m+12,GRI,.0,.4,.3)
    f.G(0,yt-6,W-1,yt,VT,.5,.2,.4,.01); f.R(0,yt-6,W-1,yt-6,VT[0]); f.R(0,yt+1,W-1,yt+1,'14221a'); f.R(0,2,0,yt,VT[0]); f.R(W-1,2,W-1,yt,VT[4])
    t='COLECTIVOS  $5.000'; w=f.ancho(t)+12; a=W//2-w//2; f.R(a,yt-19,a+w,yt-1,NEG[4]); f.G(a+1,yt-18,a+w-1,yt-2,AMA,.1,.3,.3,.01); f.txt(t,a+7,yt-14,'2a2d34',None)
    for x in(20,64,110,156,204): f.R(x,yt+1,x+14,yt+2,'fff9dc'); f.LUZ|={(p,q) for p in range(x,x+15) for q in(yt+1,yt+2)}
    return f
def reja_lado(L=96):                                               # reja azul vista de canto (corre de norte a sur)
    f=Fa(8,L+30,747); 
    for y in range(0,L): f.px(2,y+8,LADR[2]); f.px(3,y+8,'f6f1e6'); f.px(4,y+8,'cbbfae'); f.px(5,y+8,LADR[3])
    for y in range(0,L+1,8):
        f.R(3,y,4,y+16,CEZ[2]); f.R(3,y,3,y+16,CEZ[0]); f.px(4,y+16,CEZ[4])
    f.R(2,2,2,L+8,CEZ[1]); f.R(5,2,5,L+8,CEZ[3]); f.R(2,L+8,5,L+24,LADR[2]); f.R(2,L+8,5,L+9,'f6f1e6'); return f
def palmera(H=112):
    f=Fa(76,H,744); palma(f,36,26,H-8); f.piso(26,50,H-6,120)
    for y in range(H-13,H-6):
        for x in range(28,47): 
            if ((x-37)/10)**2+((y-H+10)/4.2)**2<1: f.px(x,y,ramp(HO,.2+.03*(x-28)+r(.12)))
    return f
def aviso_puente():                                                # caballete de aviso en la salida: puente cortado
    f=Fa(76,50,748); B=44
    for x in(8,64): f.R(x,8,x+2,B,NEG[2]); f.R(x,8,x,B,NEG[0]); f.R(x-3,B-1,x+5,B,NEG[3])
    for y0 in(27,):
        for y in range(y0,y0+7):
            for x in range(4,72): f.px(x,y,ramp(ROJ if (x+y)%14<7 else BLA,.2+.08*(y-y0)))
        f.R(4,y0,71,y0,'ffffff'); f.R(4,y0+7,71,y0+7,NEG[4])
    f.R(2,2,73,24,NEG[4]); f.G(3,3,72,23,AMA,.1,.3,.3,.01); f.R(3,3,72,3,'fff6c0')
    f.txt('PUENTE',38-f.ancho('PUENTE')//2,5,'2a2d34',None); f.txt('CORTADO',38-f.ancho('CORTADO')//2,14,'a01c1c',None); f.piso(4,72,B+3); return f
def crea():
    out={}
    def var(n,f,g=None,L=(),Lg=()):
        v=f.variantes(D+n,L)
        if g: 
            w=g.variantes(D+n+'_cerrado',Lg or L); v=v[:3]+w[3:]
            for q,im in zip(('_night','_night_lit','_night_unlit'),w[3:]): im.save(D+n+q+'.png')
        out[n]=v
    a,b=casas_terminal(); a2,b2=casas_terminal(1)
    var('terminal_casa_reja',a,a2); var('terminal_casa_ladrillo',b,b2,((18,1,122,22),)); var('terminal_porton',tramo_reja(76,52,1),tramo_reja(76,52,1,1)); var('terminal_reja',tramo_reja()); var('terminal_reja_oeste',tramo_reja(274)); var('terminal_reja_este',tramo_reja(250))
    var('terminal_piso',piso_patio()); var('terminal_oficinas',oficinas()); var('terminal_ala_prat',ala_prat(),ala_prat(1),((18,ala_prat().dy+1,122,ala_prat().dy+22),)); var('terminal_techo_anden',techo_anden(196,60,(4,66,127,188))); var('terminal_galpon_colectivos',galpon()); var('terminal_palmera',palmera()); var('terminal_reja_lado',reja_lado()); var('terminal_aviso_puente',aviso_puente()); return out
if __name__=='__main__':
    import pickle; o=crea(); pickle.dump({k:[(i.size,i.tobytes()) for i in v] for k,v in o.items()},open('D:/tmp_render_vdc/terminal.pkl','wb'))
