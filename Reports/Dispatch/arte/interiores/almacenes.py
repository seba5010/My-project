# Farmacia La Cataplasma, Supermercado El Carrito Cojo y Bodega La Yapa, fieles a las fotos del interior. Marcas, precios y avisos inventados.
from comedores import *
ROBL=ROBLE_; Q='Reports/QA_Capturas/interiores/'
VF=['7ad8a8','2eaa78','12845a','0a6242','06422c','032618']; FUC=['ffb8dc','f06cb0','d03c8c','982464','601440','380a24']; GAL=['f0f2f4','d4d8dc','aeb4ba','848c94','5c646c','3c4248']; HOR=['c8c4ba','a8a49a','8a867e','6c6862','4e4b46','34322f']; ANR=['ffb070','f58432','e0621a','b0460e','742c08','401804']
BEI=['fbf5e8','f0e6d2','e2d4b8','cbb998','a48f70','78664c']
def pila(g,x,y,w,k,n,h=14):                                      # cajon negro calado repleto de fruta
    cx=x+w/2; rn=random.Random(n*7+x)
    D=dict(tomate=(ROJ,3.6,3.3),palta=(['8a9c58','4c6230','2c3c1e','141e0e'],3.6,4.2),naranja=(NAR,3.8,3.6),limon=(['fff88a','f4dc3c','c8a41c'],3.6,3),manzana=(['c8f08a','84c040','4a8024'],3.7,3.5),cebolla=(['e0a0c8','a04c84','6a2858'],3.6,3.4),papa=(['e8c898','c09860','8c6838'],4.2,3.2),lechuga=(['c8f090','74bc48','3c7c2c','1e4c1c'],6,4.4))
    if k=='platano':
        for q in range(int(w//7)):
            X=x+4+q*7+rn.randint(-1,1); Y=y-h-4-rn.randint(0,3)
            for d in range(4): [g.px(round(X+d*2+4*math.sin(t/9*1.6)),round(Y+t),ramp(ORO,.04+.12*d+.02*t)) or g.px(round(X+d*2+1+4*math.sin(t/9*1.6)),round(Y+t),ramp(ORO,.12+.14*d+.02*t)) for t in range(11)]
            g.R(X+1,Y-2,X+5,Y,['8a6a2c'][0])
    elif k=='pina':
        for q in range(int(w//11)):
            X=x+6+q*11; Y=y-h-3; mancha(g,X,Y,5,7,lambda a:1+.05*math.sin(a*12),['ffd870','d89828','8c5818'],a=.15); [g.px(X+a,Y+b,'7a4c14') for a in range(-4,5,3) for b in range(-5,6,3)]; [linea(g,X,Y-6,X+a,Y-13+abs(a)//2,VER[1+abs(a)%3]) for a in (-5,-3,0,3,5)]
    else:
        ks,rx,ry=D[k]
        for fi in range(3):
            q=0; X=x+3+fi*2
            while X<x+w-2-fi*2: mancha(g,X,y-h+3-fi*3.1+rn.random(),rx,ry,(lambda a:1+.12*math.sin(a*6)) if k=='lechuga' else (lambda a:1),ks,a=.12+.05*rn.random()); X+=rx*1.75; q+=1
    g.R(x,y-h+4,x+w,y,NEG[3]); g.R(x-1,y-h+3,x+w+1,y-h+5,NEG[1]); g.R(x-1,y-h+3,x+w+1,y-h+3,NEG[0])
    for X in range(x+2,x+w-1): [g.px(X,Y,NEG[2] if (X+Y)%4<2 and Y<y-1 else NEG[1] if (X-x)%11==0 else NEG[4]) for Y in range(y-h+7,y)]
def precio(g,x,y,t,ks=ROJ,k='ffffff',w=0):
    w=w or g.ancho(t,L3)+5; g.R(x,y,x+w,y+9,ks[4]); g.G(x,y,x+w-1,y+8,ks,.2,.2,.3); g.txt(t,x+(w-g.ancho(t,L3))//2,y+2,k,None,L3); return w
def blister(f,x,y,n,h=11):                                       # producto colgado: carton, burbuja y precio
    k=P(('menta','azul','rosa','lila','naranja','turq','verde','rojo')[(n*5+n//7)%8]); f.R(x,y-h,x+6,y,'ffffff'); f.R(x,y-h,x+6,y-h+3,k[1]); f.G(x+1,y-h+4,x+5,y-2,k,.10,.3,.4); f.px(x+2,y-h+5,'ffffff'); f.px(x+3,y-h-1,MET[2]); f.R(x,y,x+6,y,GAL[2]); return 8
def pote(f,x,y,n):
    k=P(('blanco','rosa','turq','lila','oro','menta')[(n*7)%6]); h=8+(n*5)%6; f.G(x,y-h,x+6,y,k,.1,.4,.2); f.R(x+1,y-h-2,x+5,y-h,P(('rojo','azul','verde','oro')[n%4])[2]); f.R(x+1,y-h+3,x+5,y-3,'ffffff'); f.R(x+2,y-h+4,x+4,y-h+4,k[-1]); return 8
def panal(f,x,y,n):                                              # paquete de papel o pañales
    k=P(('azul','lila','turq','rosa','menta')[(n*3)%5]); f.G(x,y-10,x+15,y,k,.08,.3,.35); f.R(x+3,y-8,x+12,y-4,'ffffff'); f.R(x+4,y-6,x+9,y-6,k[2]); f.px(x+1,y-9,'ffffff'); f.R(x+1,y-2,x+14,y-1,k[0]); return 17
def tubos(f,W,y,xs,l=70): [ (f.R(x,y,x+l,y+2,'ffffff'),f.R(x-1,y+3,x+l+1,y+3,GAL[3])) for x in xs]
def cartel_techo(f,x,y0,y,t,ks,w=0,F=L5,sub=None):
    w=w or f.ancho(t,F)+14; f.R(x+6,y0,x+6,y,NEG[2]); f.R(x+w-7,y0,x+w-7,y,NEG[2]); h=13 if not sub else 21; f.R(x+1,y+1,x+w+1,y+h+1,NEG[4]); f.G(x,y,x+w,y+h,ks,.18,.15,.35); f.R(x,y,x+w,y,ks[0]); f.txt(t,x+w//2-f.ancho(t,F)//2,y+4,'ffffff',ks[4],F); sub and f.txt(sub,x+w//2-f.ancho(sub,L3)//2,y+14,'ffe27a',None,L3)
def gond(w,seed,A,B,ks,tapa,rot='',kr=ROJ,cosa=None,alto=88):    # gondola con cubierta, tres bandejas llenas y rieles de precio
    g=Fa(w+12,alto+(26 if rot else 6),seed); by=alto+(20 if rot else 0); o=by-alto; suelo(g,6,w+6,by-1,6,130)
    g.G(5,o+14,w+6,by,ks,.35,.12,.2); g.G(3,o+4,w+8,o+14,tapa,.06,.12,.45); [g.px(x,o+4+j,ramp(tapa,.16+.10*math.sin(x*.12+j*1.5)+.04*j+r(.04))) for x in range(3,w+9) for j in range(8)]; g.R(3,o+4,w+8,o+4,tapa[0]); g.R(3,o+13,w+8,o+14,tapa[4])
    poblar(g,7,w+3,o+9,cosa or A,seed,1)
    for q in range(3):
        y1=o+34+q*18; g.R(8,y1-17,w+3,y1,'101216'); [g.px(x,y,ramp(ks,.55+.3*(y1-y)/17+r(.03))) for x in range(8,w+4) for y in range(y1-17,y1+1)]; poblar(g,9,w+1,y1,(A,B)[(q+seed)%2],seed*3+q*5,0); [g.px(x,y1-17+j,mez(g.P[x,y1-17+j],(0,0,0,255),.45-.1*j)) for x in range(8,w+4) for j in range(4)]
        g.R(6,y1+1,w+5,y1+3,BL[1]); [(g.R(10+i*17,y1+1,18+i*17,y1+3,('ffd84a','ffffff',kr[1])[(i+q)%3]),g.R(12+i*17,y1+2,15+i*17,y1+2,NEG[2])) for i in range((w-10)//17)]
    g.R(5,by-6,w+6,by,ks[-1]); [g.R(x,by-4,x+5,by-3,ks[-2]) for x in range(10,w,10)]
    if rot: g.R(w//2-20,8,w//2-20,o+5,MET[2]); g.R(w//2+30,8,w//2+30,o+5,MET[2]); a=g.ancho(rot,L5)//2+7; g.R(w//2+5-a,3,w//2+7+a,18,kr[4]); g.G(w//2+5-a,2,w//2+5+a,16,kr,.2,.2,.3); g.txt(rot,w//2+5-g.ancho(rot,L5)//2,6,'ffffff',kr[4],L5)
    return g,by,(5,w+6,28)
def carro(seed=5,lleno=1):                                       # carro de alambre con manilla roja, uno con la rueda chueca
    f=Fa(64,66,seed); by=60; suelo(f,9,54,by-1,4,115)
    if lleno: [ (bolsa(f,x,34,n+seed)) for n,x in enumerate((14,26,38)) ]; pan(f,18,30,0); botella(f,44,34,seed)
    for y in range(20,42):
        a=8+(y-20)//4; b=53-(y-20)//9
        for x in range(a,b): (x%4==0 or y%4==0) and f.px(x,y,MET[1] if x%4==0 and y%4==0 else MET[2]); 
        f.px(a,y,MET[4]); f.px(b,y,MET[4])
    f.R(6,18,55,20,MET[0]); f.R(6,21,55,21,MET[4]); linea(f,54,20,59,10,MET[2],2); f.R(55,8,62,10,'e0302c'); f.R(55,10,62,10,'8a1418'); linea(f,14,42,18,52,MET[3],2); linea(f,48,42,50,50,MET[3],2); f.R(12,52,54,53,MET[2]); f.R(12,54,54,54,MET[4])
    for x,y in ((16,57),(48,58)): mancha(f,x,y,3.4,3.4,lambda a:1,NGR,a=.2); f.px(x,y,MET[0])
    return f,by,(9,54,16)
def caja_reg(n,ks,luz='verde',w=112):                            # caja: cinta, pantalla, tarjetas y numero
    f=Fa(w+12,96,n); by=90; suelo(f,6,w+6,by-1,6,130); f.G(5,50,w+6,by,GAL,.12,.15,.3); f.G(5,58,w+6,70,ks,.2,.2,.3); f.R(5,by-4,w+6,by,GAL[5]); f.G(3,42,w+8,50,GAL,.02,.12,.4); f.R(3,51,w+8,51,GAL[5]); f.R(8,43,66,49,NEG[2]); [f.R(x,43,x,49,NEG[3]) for x in range(11,66,5)]
    x=11
    for q,fn in enumerate((lata,botella,cajita,pan)): x+=fn(f,x,46,n+q)+3
    f.G(74,22,100,42,NEG,.3,.2,.3); f.G(76,24,98,37,['d8f8ff','6ac0e0','24688c'],.1,.3,.3); f.R(79,27,92,27,'ffffff'); f.R(79,30,88,30,'ffffff'); f.G(66,36,73,43,NEG,.3,.3,.2); f.R(67,37,72,39,'8fe0b0'); f.R(106,8,108,42,MET[2]); mancha(f,107,9,8,8,lambda a:1,VER if luz=='verde' else ROJ,a=.12); f.txt(str(n),107-f.ancho(str(n),L3)//2,7,'ffffff',None,L3); f.txt('PASE' if luz=='verde' else 'CERRADO',w//2+6-f.ancho('PASE' if luz=='verde' else 'CERRADO',L3)//2,62,'ffffff',None,L3)
    return f,by,(5,w+6,32)
def cierre(S,f,W,H,YM,km,kp,mat,vit=((36,250),),kv=NEG):
    bordes(f,km[1:],0,16,km[1]); CX=W//2
    for a,b in vit: f.R(a,H-15,b,H-1,kv[2]); f.G(a+2,H-13,b-2,H-8,['f4fbfd','d0e8f0','a4ccd8'],.1,.2,.3); [f.R(x,H-15,x+2,H-6,kv[1]) for x in range(a,b,72)]; f.R(a,H-6,b,H-1,kp[2])
    portal(f,CX,kp); felpudo(f,CX,mat,kp); S.fondo(f); S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,CX-22,H); S.muro(CX+22,H-18,W,H); S.ent=(CX,H-44); S.sal=(CX-22,H-14,CX+22,H); return CX
def brillo(f,W,H,YM,xs,a=.30,ry=11,dy=52):                       # reflejo de las luces en el piso encerado
    for cx in xs:
        for k in range(3):
            cy=YM+dy+k*88
            [f.px(x,y,mez(f.P[x,y],(255,255,255,255),a*(1-((x-cx)/34)**2-((y-cy)/ry)**2))) for x in range(cx-34,cx+35) for y in range(cy-ry,cy+ry+1) if 8<x<W-9 and YM<y<H-16 and ((x-cx)/34)**2+((y-cy)/ry)**2<1]
def mortero(f,cx,by,g=1.0,ks=BLA):                               # emblema: mortero con hoja
    q=lambda v: round(v*g); mancha(f,cx,by-q(7),9*g,7*g,lambda a:1 if math.sin(a)>-.25 else .72,ks,a=.1); f.R(cx-q(10),by-q(10),cx+q(10),by-q(8),ks[0]); f.R(cx-q(5),by-q(1),cx+q(5),by,ks[1]); linea(f,cx+q(2),by-q(10),cx+q(9),by-q(19),ks[1],max(2,q(3))); hoja(f,cx-q(3),by-q(10),-2.1,10*g,3.4*g,VER)
def farmacia():
    random.seed(19); W,H,YM=640,416,164; S=Salon('farmacia_cataplasma','Farmacia La Cataplasma',W,H); f=Fa(W,H,19)
    muro_cal(f,W,YM,ks=BL); [f.px(x,y,ramp(BL,.45+.05*y+r(.02))) for x in range(W) for y in range(8)]
    for y in range(8,58):                                        # cielo raso con cenefa curva y focos
        for x in range(8,W-8): c=34+9*math.sin(x*.016+.6)+(8 if x>400 else 0)*math.sin((x-400)/240*3.1); y<c and f.px(x,y,ramp(BL,.10+.30*(y/c)**3+.03*math.sin(x*.05)+r(.02))); c<=y<c+4 and f.px(x,y,ramp(GAL,.35+.12*(y-c))); c+4<=y<c+12 and f.mul(x,y,.80+.022*(y-c-4))
    for q,(x,y) in enumerate(((60,18),(130,24),(210,16),(290,22),(380,18),(460,24),(540,18),(600,26),(170,34),(330,32))): mancha(f,x,y,6,2.4,lambda a:1,['ffffff','fffce8','e8dcb0'],a=.02); [f.px(X,Y,mez(f.P[X,Y],(255,255,235,255),.4*(1-math.hypot((X-x)/14,(Y-y)/7)))) for X in range(x-14,x+15) for Y in range(max(8,y-7),y+8) if math.hypot((X-x)/14,(Y-y)/7)<1]
    # letrero de la casa y turno
    f.R(23,52,163,73,VF[5]); f.G(22,50,161,71,VF,.22,.12,.35); [f.R(128-i,51+i,136-i,51+i,ORO[1]) for i in range(20)]; mortero(f,147,69,.85); f.txt('LA CATAPLASMA',28,58,'ffffff',VF[4],L5)
    f.G(170,54,206,72,NEG,.3,.2,.3); f.txt('TURNO',188-f.ancho('TURNO',L3)//2,56,GAL[1],None,L3); f.txt('20',188-f.ancho('20',L3)//2,64,'ff4a3c',None,L3)
    # botica: cajones y repisas detras del meson
    f.R(18,78,210,YM-1,VF[4]); f.G(19,79,209,YM-2,LAC,.12,.1,.3)
    for q in range(4):
        y1=97+q*19; f.R(22,y1-15,206,y1,'dfe6e6'); [f.px(x,y,ramp(GAL,.12+.35*(y1-y)/15+r(.02))) for x in range(22,207) for y in range(y1-15,y1+1)]; poblar(f,24,204,y1,(cajita,pote,cajita,frasco)[q],q*7+1,0,**({'h':8} if q in(0,2) else {})); f.R(20,y1+1,208,y1+2,VF[1]); [f.R(26+i*22,y1+1,34+i*22,y1+2,'ffffff') for i in range(8)]
    # pared central de productos colgados con cabeceras verdes
    for p,(t,k) in enumerate((('PRIMEROS AUXILIOS',VF),('HIGIENE',VF),('VITAMINAS',VF))):
        a=222+p*96; f.R(a-1,62,a+93,YM-1,GAL[4]); f.G(a,76,a+92,YM-2,GAL,.42,.12,.2)
        for x in range(a,a+93): c=round(3*math.sin((x-a)/92*3.14)); f.R(x,64-c,x,76,k[1]); f.px(x,63-c,k[0]); f.px(x,76,k[4]); f.px(x,75,k[3])
        F=L3 if len(t)>10 else L5; f.txt(t,a+46-f.ancho(t,F)//2,66,'ffffff',k[4],F)
        for q in range(5):
            y1=92+q*16; x=a+3; n=p*17+q*11
            while x<a+86: x+=(blister(f,x,y1,n,11) if (q+p)%3!=1 else pote(f,x,y1,n) if q%2 else blister(f,x,y1,n+5,12)); n+=1
            f.R(a+1,y1+1,a+91,y1+3,'ffffff'); [f.R(a+4+i*13,y1+1,a+11+i*13,y1+3,('ffe04a','ffffff',VF[0])[(i+q)%3]) for i in range(7)]; f.R(a+1,y1+4,a+91,y1+4,GAL[4])
    # rincon de cremas: panel de hojas iluminado
    a,b=516,628; f.R(a-1,60,b+1,YM-1,GAL[4]); f.G(a,61,b,YM-2,LAC,.1,.1,.2)
    for y in range(64,92):
        for x in range(a+3,b-2): f.px(x,y,ramp(['fff4f8','fbd8e8','eeb0cc','d888b0'],.15+.35*(x-a)/112+.10*math.sin(x*.07+y*.12)+r(.02)))
    [hoja(f,x,y,g,24,5,(CLAR if n%2 else VER)) for n,(x,y,g) in enumerate(((524,90,-.9),(534,92,-1.5),(616,90,-2.2),(606,92,-1.7),(596,92,-2.6)))]; mancha(f,612,72,5,5,lambda a:1+.2*math.sin(a*5),['ffffff','fbe8f0','f0b8d0'],a=.05); mancha(f,612,72,1.6,1.6,lambda a:1,ORO,a=.1); f.txt('PIEL SUAVE',566-f.ancho('PIEL SUAVE',L5)//2,74,FUC[3],None,L5)
    for q in range(4): y1=109+q*16; [f.px(x,y,ramp(LAC,.3+.3*(y1-y)/14+r(.02))) for x in range(a+3,b-2) for y in range(y1-14,y1+1)]; poblar(f,a+5,b-5,y1,(pote,cajita,pote,frasco)[q],q*5+2,1,**({'h':7} if q==1 else {})); f.R(a+1,y1+1,b-1,y1+2,FUC[1]); f.R(a+1,y1+3,b-1,y1+3,GAL[3])
    # ceramica blanca brillante, grande
    losa(f,W,H,YM,BEI[:1]+BL,44,36,.38,3,0,.02)
    brillo(f,W,H,YM,(120,250,400,540),.55,8,46)
    CX=cierre(S,f,W,H,YM,BL,VF,'SANA SANA',((36,250),(390,604)),GAL[2:]+NEG)
    def meson_():
        g=Fa(196,96,7); by=90; suelo(g,7,188,by-1,6,130); g.G(6,44,190,by,VF,.16,.15,.35); g.G(3,36,193,44,LAC,.02,.1,.5); g.R(3,45,193,46,VF[5]); g.R(6,by-5,190,by,GAL[5])
        [g.R(14+i-j,52+i,20+i-j,52+i,ORO[1]) for i in range(32) for j in (0,)] if 0 else None; mortero(g,40,80,1.45); g.txt('LA CATAPLASMA',64,58,'ffffff',VF[4],L5); g.R(64,68,140,69,ORO[1]); g.txt('REMEDIOS Y CONVERSA',64,74,VF[0],None,L3)
        g.G(120,12,148,34,NEG,.2,.25,.3); g.G(122,14,146,29,['d8f4ff','6ab4e0','2a6aa0'],.1,.4,.4); g.R(126,18,140,18,'ffffff'); g.R(126,21,136,21,'ffffff'); g.R(132,34,137,37,NEG[2]); g.G(154,28,168,38,NEG,.25,.3,.3); g.R(156,30,166,32,'8ce0a8')
        x=12
        for q in range(5): x+=(cajita(g,x,36,q,h=8) if q%2 else pote(g,x,36,q))+3
        g.G(82,20,112,36,LAC,.05,.2,.3); g.R(84,22,110,25,FUC[1]); [pote(g,84+q*9,35,q+2) for q in range(3)]; mancha(g,180,30,6,7,lambda a:1,['ffffff','e8f4f8','bcd4dc'],a=.05); [mancha(g,178+q*3,31-q%2*3,1.8,1.8,lambda a:1,(ROJ,ORO,VER)[q%3],a=.1) for q in range(3)]; g.R(176,22,184,24,VF[1]); return g,by,(5,191,32)
    def torre_papel():                                            # estante de alambre blanco con papel y pañales
        g=Fa(80,116,3); by=110; suelo(g,8,72,by-1,5,125); g.R(8,14,10,by,GAL[1]); g.R(69,14,71,by,GAL[2]); mancha(g,39,14,22,11,lambda a:1,AZU,a=.1); g.R(10,14,69,26,AZU[1]); g.txt('SUAVE',40-g.ancho('SUAVE',L5)//2,7,'ffffff',AZU[4],L5); g.txt('2X1',40-g.ancho('2X1',L3)//2,17,'ffe04a',None,L3)
        for q in range(5):
            y1=40+q*17; g.R(10,y1-13,69,y1,GAL[3]); [g.px(x,y,ramp(GAL,.35+.3*(y1-y)/13)) for x in range(10,70) for y in range(y1-13,y1+1)]; [panal(g,12+i*19,y1,i+q*2+(1 if q%2 else 0)) for i in range(3)]; [g.px(x,y1-6,GAL[0]) for x in range(10,70)]; g.R(8,y1+1,71,y1+3,'ffffff'); [g.R(14+i*19,y1+1,22+i*19,y1+3,'ffe04a') for i in range(3)]
        g.R(8,by-3,71,by,GAL[2]); return g,by,(7,72,20)
    def torre_rosa():                                             # exhibidor fucsia de cremas
        g=Fa(72,112,4); by=106; suelo(g,7,65,by-1,5,125); mancha(g,36,16,27,13,lambda a:1,FUC,a=.1); g.R(9,16,63,by,FUC[2]); g.G(10,16,62,by-1,FUC,.12,.2,.25); g.txt('CREMAS',36-g.ancho('CREMAS',L5)//2,10,'ffffff',FUC[4],L5)
        for q in range(4):
            y1=42+q*18; g.R(14,y1-16,58,y1,'f8eef4'); [g.px(x,y,ramp(['fff8fc','f0dce8','d4b4c8'],.1+.5*(y1-y)/16)) for x in range(14,59) for y in range(y1-16,y1+1)]; [ (blister(g,16+i*9,y1,i+q*3,13) if q%2 else pote(g,16+i*9,y1,i*2+q)) for i in range(5)]; g.R(12,y1+1,60,y1+3,FUC[0]); [g.R(17+i*14,y1+1,24+i*14,y1+3,'ffffff') for i in range(3)]
        return g,by,(8,64,18)
    def basurero_():
        g=Fa(36,60,2); by=54; suelo(g,7,29,by-1,4,120); [g.px(18+e,y,ramp(GAL,.22+.030*(e+10)+(.12 if y>by-4 else 0)+r(.02))) for y in range(18,by+1) for e in range(-10+(y-18)//18,11-(y-18)//18)]
        [g.px(18+e,y,ramp(NGR,.1+.2*abs(math.sin(e*.8))+.05*(y-14))) for y in range(14,23) for e in range(-11,12) if y<20+2*math.sin(e*1.3)]; mancha(g,18,14,11,4,lambda a:1,NGR,a=.05); mancha(g,18,14,7.5,2.4,lambda a:1,['1a1a1a','060606'],a=.3); return g,by,(8,28,12)
    def canastos():
        g=Fa(46,54,2); by=48; suelo(g,7,39,by-1,4,120)
        for q in range(5): y=by-q*6; g.G(7+q%2,y-9,38+q%2,y,VF,.2,.3,.4); g.R(6+q%2,y-10,39+q%2,y-8,VF[0 if q==4 else 1]); [g.R(11+i*5+q%2,y-6,12+i*5+q%2,y-2,VF[4]) for i in range(6)]
        g.R(9,by-34,37,by-33,NEG[1]); g.R(9,by-38,10,by-33,NEG[1]); g.R(36,by-38,37,by-33,NEG[1]); return g,by,(7,39,14)
    def banca_():
        g=Fa(110,56,2); by=50; suelo(g,8,102,by-1,4,120); [g.G(x,34,x+2,by,GAL,.3,.3,.2) for x in (16,92)]; [ (g.G(9+q*32,8,37+q*32,24,VF,.15,.2,.3),g.G(8+q*32,26,38+q*32,34,VF,.05,.15,.45)) for q in range(3)]; g.R(9,35,101,36,GAL[4]); return g,by,(8,102,16)
    for n,t in (('meson',meson_()),('papel',torre_papel()),('rosa',torre_rosa()),('basurero',basurero_()),('canastos',canastos()),('banca',banca_()),('gond_a',gond(132,3,pote,blister,GAL,LAC,'BEBES',VF,panal)),('gond_b',gond(132,6,frasco,pote,GAL,LAC,'JARABES',VF)),('gomero',cinta(4,LAC))): S.pieza(n,t)
    S.pon('meson',14,YM+88); S.pon('papel',228,YM+76); S.pon('basurero',314,YM+60); S.pon('rosa',540,YM+76); S.pon('canastos',262,YM+118); S.pon('gond_a',382,YM+92) ; S.pon('gond_b',382,YM+190); S.pon('banca',30,H-70); S.pon('gomero',150,H-66); S.pon('rosa',556,H-40) if 0 else None
    S.gente('recepcionista',220,YM+100); S.punto('caja',222,YM+122,'Tome número. No hay nadie más, pero tome número.','Hablar',38); S.punto('auxilios',268,YM+12,'Parches, gasa y una crema que lo cura todo, según la crema.','Mirar',22); S.punto('cremas',576,YM+92,'Muestra gratis. El frasco dice: no comer.','Mirar',30)
    S.guarda(Q+'19_farmacia_cataplasma.png')
def cercha(f,x0,x1,y0,y1,ks,paso=34):                            # viga reticulada
    f.G(x0,y0,x1,y0+2,ks,.1,.05,.3); f.G(x0,y1,x1,y1+2,ks,.1,.05,.3); f.R(x0,y1+3,x1,y1+3,ks[4])
    x=x0; q=0
    while x+paso/2<=x1: linea(f,x,y0+2,x+paso//2,y1,ks[1],2); x+paso<=x1 and linea(f,x+paso//2,y1,x+paso,y0+2,ks[2],2); x+=paso; q+=1
def supermercado():
    random.seed(20); W,H,YM=800,544,190; S=Salon('supermercado_cojo','Supermercado El Carrito Cojo',W,H); f=Fa(W,H,20)
    for y in range(0,92):                                        # cubierta metalica acanalada, con claraboyas
        for x in range(W): u=(x-W/2)/(1+.004*y)+W/2; f.px(x,y,ramp(['e8e4d8','cfcabc','a8a294','7c766a'],.16+.22*(1-y/92)+(.16 if int(u)%9<2 else 0)+(.10 if y%23<2 else 0)+r(.02)))
    for a in (70,250,430,610):
        for y in range(10,48): [f.px(x,y,ramp(['ffffff','eef8ff','cfe6f4'],.1+.4*(y-10)/38+(.25 if (x-a+y//3)%22<2 else 0))) for x in range(a+y//4,a+112-y//4)]
    for y0,y1 in ((18,36),(48,70)): cercha(f,0,W-1,y0,y1,LAC,44)
    for q,y in enumerate((42,76)): tubos(f,W,y,range(30+q*50,W-90,118),72)
    for y in range(92,114): [f.px(x,y,ramp(['6c727a','484e56','32373e','20242a'],.28+.10*(y-92)/22+.05*math.sin(x*.03)+r(.02))) for x in range(8,W-8)]
    f.R(8,91,W-9,91,GAL[1]); f.R(8,114,W-9,115,ROJ[2])
    for y in range(116,YM): [f.px(x,y,ramp(BEI,.18+.14*(y-116)/74+.03*math.sin(x*.04)+r(.02))) for x in range(8,W-8)]
    for t,x,k in (('VERDURAS',28,VER),('PANADERIA',206,ORO),('LACTEOS',414,AZU),('BEBIDAS',636,ROJ)): f.txt(t,x+4,100,'ffffff','14181c',L5); mancha(f,x-6,103,5,5,lambda a:1,k,a=.1)
    # verduras: muro de cajones inclinados con espejo
    a,b=16,190; f.R(a,118,b,YM-1,NEG[3]); [f.px(x,y,ramp(['e4f0ec','b8ccc6','7c948e'],.15+.5*(y-120)/18+(.2 if (x+y)%36<5 else 0))) for x in range(a+3,b-2) for y in range(120,138)]
    for fi,ks_ in enumerate((('lechuga','tomate','palta','limon','cebolla'),('platano','manzana','naranja','papa','tomate'))):
        for q,k in enumerate(ks_): pila(f,a+4+q*34,164+fi*26-(2 if fi else 0),31,k,q+fi*5,14); precio(f,a+11+q*34,164+fi*26-(9 if fi else 7),str((990,1490,3990,1290,890,1190,1590,1390,790,1690)[q+fi*5]),ROJ if (q+fi)%3 else ORO,'ffffff' if (q+fi)%3 else '3a2404')
    # panaderia: horno a la vista y canastos
    a,b=200,392; f.G(a,118,b,YM-1,ROBL,.14,.15,.3); [f.px(x,y,NOG[3]) for x in range(a,b+1) for y in (136,154,172) ]
    f.G(a+6,122,a+52,160,PLT,.2,.25,.3); f.G(a+10,128,a+48,150,['ffd890','f08a30','7c2c10','2c0e08'],.10,.2,.6); [pan(f,a+12+q*12,146,0) for q in range(3)]; f.R(a+10,137,a+48,137,PLT[4]); f.R(a+12,154,a+46,155,PLT[4]); f.R(a+10,123,a+30,125,'5ce08a')
    for q in range(3): y1=138+q*18; f.R(a+58,y1-15,b-6,y1,'3a2414'); [f.px(x,y,ramp(['f8dca8','d0a060','8c5c2c'],.10+.5*(y1-y)/15+r(.03))) for x in range(a+58,b-5) for y in range(y1-15,y1+1)]; poblar(f,a+60,b-8,y1,(pan,queque,torta)[q],q*3); f.G(a+56,y1+1,b-4,y1+3,ROBL,.05,.1,.4)
    # vitrinas frias de lacteos y bebidas
    def frio(a,b,prods,s,k):
        f.R(a,118,b,YM+4,NEG[3]); f.G(a+1,119,b-1,126,k,.2,.15,.35)
        n=(b-a)//46; w=(b-a-4)//n
        for q in range(n):
            xa=a+3+q*w; f.G(xa,128,xa+w-3,YM-2,['fbfeff','e4f2f8','b8d0dc'],.05,.1,.3)
            for i in range(3): poblar(f,xa+2,xa+w-6,147+i*18,prods[(i+q)%len(prods)],i*3+q*7+s); f.R(xa,148+i*18,xa+w-3,149+i*18,PLT[2]); [f.R(xa+3+j*10,148+i*18,xa+8+j*10,149+i*18,'ffe04a' if j%2 else ROJ[1]) for j in range((w-6)//10)]
            [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.34)) for x in range(xa,xa+w-2) for y in range(128,YM-1) if 0<(x-xa+(y-128)*.6)%64<6]; f.R(xa+w-3,128,xa+w-2,YM-2,NEG[1]); f.G(xa+w-7,146,xa+w-5,164,PLT,.1,.4,.3)
        f.R(a,YM-1,b,YM+4,NEG[2]); [f.R(x,YM+1,x+4,YM+2,NEG[0]) for x in range(a+6,b-6,8)]
    frio(404,594,(queso,cajita,frasco),3,AZU); frio(604,786,(botella,lata,botella),5,ROJ)
    losa(f,W,H,YM,BEI,40,32,.16,5,0,.03); brillo(f,W,H,YM,(90,220,350,480,610,720),.42,9,40)
    CX=cierre(S,f,W,H,YM,BEI,ROJ,'PASE CASERO',((36,330),(470,764)),NEG)
    def rampa(ks_,s):                                            # isla de fruta de dos alturas con cajones negros
        g=Fa(132,98,s); by=92; suelo(g,7,124,by-1,6,130); g.G(6,40,125,by,GAL,.45,.12,.25); 
        for q,k in enumerate(ks_[:3]): pila(g,9+q*38,44,35,k,q+s,15); precio(g,18+q*38,37,str((1290,990,2490,1590)[(q+s)%4]))
        for q,k in enumerate(ks_[3:]): pila(g,8+q*39,74,36,k,q+s+4,16); precio(g,18+q*39,67,str((890,1390,1990,690)[(q+s)%4]),ORO,'3a2404')
        g.R(5,76,126,79,ROBL[1]); g.R(5,80,126,80,ROBL[4]); g.R(6,by-4,125,by,NEG[3]); return g,by,(6,125,34)
    def arco_seg():                                              # paletas de seguridad de la entrada
        g=Fa(26,82,2); by=76; suelo(g,5,21,by-1,4,120); g.G(9,8,17,by-4,GAL,.15,.5,.1); g.G(11,12,15,58,['fbfeff','dce8ee','a8bcc8'],.1,.4,.2); g.R(5,by-5,21,by,GAL[3]); g.R(5,by-5,21,by-5,GAL[0]); g.R(11,10,15,11,'58e08a'); return g,by,(6,20,10)
    def aviso():                                                 # torre de carton con oferta
        g=Fa(52,96,2); by=90; suelo(g,7,45,by-1,4,120); g.G(7,14,44,by,TUR_,.12,.2,.35); mancha(g,26,18,18,13,lambda a:1+.08*math.sin(a*8),['ffffff','eaf8f8','b8dcdc'],a=.05); g.txt('LAVA',26-g.ancho('LAVA',L5)//2,11,ROJ[2],None,L5); g.txt('99 VECES',26-g.ancho('99 VECES',L3)//2,20,AZN[2],None,L3); [mancha(g,x,y,q,q,lambda a:1,['ffffff','d8f4f4','8cccd0'],a=.05) for x,y,q in ((14,40,3),(36,46,4),(18,54,2),(33,34,2))]; [botella(g,11+q*8,84,q,('turq','azul')) for q in range(4)]; g.R(9,85,42,86,TUR_[2]); g.txt('990',26-g.ancho('990',L3)//2,60,'ffe04a',None,L3); return g,by,(7,45,12)
    T=ROBL; X=('fruta','fruta2')
    for n,t in (('fruta',rampa(('pina','platano','naranja','manzana','tomate','palta'),1)),('g0',gond(150,2,lata,bolsa,NGR,T,'PROMO',ROJ)),('g1',gond(150,5,cajita,frasco,NGR,T,'OFERTA',ROJ)),('g2',gond(150,8,tarro,bolsa,NGR,T,'',ROJ)),('g3',gond(150,11,botella,lata,NGR,T,'',ROJ)),('caja1',caja_reg(1,ROJ)),('caja2',caja_reg(2,ROJ,'rojo')),('caja3',caja_reg(3,ROJ)),('carro',carro(5,1)),('carro0',carro(8,0)),('arco',arco_seg()),('aviso',aviso())): S.pieza(n,t)
    S.pon('fruta',16,YM+96); S.pon('g0',190,YM+100); S.pon('g1',384,YM+100); S.pon('g3',578,YM+100); S.pon('g2',190,YM+194); S.pon('g0',384,YM+194); S.pon('g1',578,YM+194); S.pon('aviso',740,YM+60)
    S.pon('caja1',20,YM+226); S.pon('caja2',20,YM+314) ; S.pon('caja3',150,YM+288) if 0 else None; S.pon('caja3',560,YM+300); S.pon('carro',500,YM+288); S.pon('carro0',700,YM+300); S.pon('carro0',728,YM+316); S.pon('arco',322,H-30); S.pon('arco',454,H-30); S.pon('aviso',266,H-34)
    S.gente('garzona_trenza',152,YM+222); S.gente('garzon_joven',546,YM+318); S.punto('caja',154,YM+246,'¿Junta puntos? Yo tampoco. Pase nomás.','Hablar',38); S.punto('carrito',474,YM+296,'La rueda de atrás no gira. Nunca ha girado.','Mirar',32); S.punto('pan',300,YM+12,'Sale pan caliente cada media hora. Hace dos horas.','Mirar',34); S.punto('cerrada',148,YM+320,'Caja 2: cerrada desde la inauguración.','Mirar',28)
    S.guarda(Q+'20_supermercado_cojo.png')
def bodega():
    random.seed(23); W,H,YM=736,512,188; S=Salon('bodega_yapa','Bodega La Yapa',W,H); f=Fa(W,H,23); MOR=['8a7cb8','5a4c88','3a2f62','261e44','161028','0a0616']
    for y in range(0,84):                                        # cielo de galpon con cerchas y campanas de luz
        for x in range(W): f.px(x,y,ramp(['b8bcbc','949a9a','6e7474','4c5252','343838'],.62-.46*y/84+(.12 if int((x-W/2)/(1+.006*y))%14<2 else 0)+(.10 if y%21<2 else 0)+r(.02)))
    for y0,y1 in ((10,28),(40,60)): cercha(f,0,W-1,y0,y1,GAL,40)
    for q,x in enumerate(range(60,W-30,102)): f.R(x,28,x,42,NEG[2]); [f.R(x-3-j,42+j,x+3+j,42+j,GAL[1 if j<3 else 3]) for j in range(8)]; mancha(f,x,51,9,2.6,lambda a:1,['ffffff','fffbe0'],a=.02); [f.px(X,Y,mez(f.P[X,Y],(255,252,230,255),.30*(1-math.hypot((X-x)/28,(Y-52)/18)))) for X in range(x-28,x+29) for Y in range(40,71) if 0<=X<W and math.hypot((X-x)/28,(Y-52)/18)<1]
    # muro naranja con franja morada
    for y in range(84,YM): [f.px(x,y,ramp(ANR,.22+.10*(y-84)/104+.04*math.sin(x*.03+y*.02)+r(.02))) for x in range(8,W-8)]
    for y in range(108,122): [f.px(x,y,ramp(MOR,.30+.12*(y-108)/14+r(.02))) for x in range(8,W-8)]
    f.R(8,83,W-9,84,GAL[4]); f.txt('PANADERIA',30,92,'ffffff',ANR[4],L5); f.txt('LA YAPA',W//2-34,92,'ffffff',ANR[4],L5) if 0 else None; f.txt('ABARROTES',560,92,'ffffff',ANR[4],L5); f.txt('AQUI LOS PRECIOS BAJAN Y LA YAPA SUBE',34,113,'ffffff',None,L3); f.txt('LLEVE TRES Y LE DAMOS UNO QUE NO PIDIO',520,113,'ffffff',None,L3) if 0 else None
    # letrero rojo de la casa
    a,b=290,446; f.R(a+3,80,b+3,118,ANR[5]); f.G(a,76,b,114,ROJ,.20,.12,.35); f.R(a,76,b,76,ROJ[0]); f.txt('BODEGA',368-f.ancho('BODEGA',L3)//2,80,'ffe04a',None,L3); grande(f,'LA YAPA',368-f.ancho('LA YAPA',L5),89,['ffffff','ffffff','f4e4e0'],ROJ[4]) ; [f.px(x,109-round(3*math.sin((x-a-20)/116*3.14)),'ffffff') or f.px(x,110-round(3*math.sin((x-a-20)/116*3.14)),'ffffff') for x in range(a+20,b-20)]
    # guirnaldas tricolores
    for x0,x1,y,c in ((0,250,34,16),(240,500,30,20),(490,735,34,16)):
        for x in range(x0,x1): yy=round(y+c*math.sin((x-x0)/(x1-x0)*3.14159)); f.px(x,yy,'f4f0e4'); 
        for q in range((x1-x0)//15):
            x=x0+4+q*15; yy=round(y+c*math.sin((x+5-x0)/(x1-x0)*3.14159)); f.R(x,yy,x+4,yy+4,'1f4fa0'); f.R(x+5,yy,x+11,yy+4,'ffffff'); f.R(x,yy+5,x+11,yy+9,'d8302c'); f.px(x+2,yy+2,'ffffff'); f.R(x+11,yy+1,x+11,yy+9,'9c1c1c')
    # estanterias altas de carga con cajas
    def rack(a,b,s):
        rn=random.Random(s)
        for x in (a,(a+b)//2,b): f.R(x,122,x+3,YM+2,AZU[2]); f.R(x,122,x,YM+2,AZU[0]); [f.px(x+1,y,AZU[4]) for y in range(124,YM,4)]
        for q in range(3):
            y1=142+q*21; [f.px(x,y,ramp(['7a4a2a','4c2c18','2a160c'],.4+.3*(y1-y)/18+r(.05))) for x in range(a+4,b) for y in range(y1-17,y1+1) if not (a+b)//2<=x<=(a+b)//2+3]
            x=a+5
            while x<b-11:
                w=rn.choice((13,16,20)); 
                if x+w>b: break
                if not (x<(a+b)//2+4 and x+w>(a+b)//2-1): h=rn.randint(11,16); k=rn.choice((['e0b888','bc8c58','8a5e34','5a3a1c'],['e0b888','bc8c58','8a5e34','5a3a1c'],BLA,ROJ,VER,AZU,ORO)); f.G(x,y1-h,x+w-2,y1,k,.18,.25,.3); f.R(x+w//2-2,y1-h,x+w//2,y1,k[1]); f.R(x+2,y1-6,x+6,y1-3,'ffffff')
                x+=w
            f.G(a-1,y1+1,b+4,y1+4,NAR,.10,.1,.4)
    rack(18,276,3); rack(462,714,8)
    a,b=290,448; f.G(a,124,b,YM-1,GAL,.35,.1,.25)                # al medio: abarrotes por bulto
    for q in range(3): y1=142+q*20; f.R(a+3,y1-15,b-3,y1,'20262c'); [f.px(x,y,ramp(GAL,.5+.35*(y1-y)/15)) for x in range(a+3,b-2) for y in range(y1-15,y1+1)]; poblar(f,a+5,b-5,y1,(bolsa,lata,bolsa)[q],q*5+2); f.R(a+1,y1+1,b-1,y1+4,'ffe04a'); [f.txt(str((990,1290,790,1590,690)[(i+q)%5]),a+6+i*31,y1+0,'b01c1c',None,L3) if 0 else f.R(a+6+i*24,y1+1,a+17+i*24,y1+4,ROJ[1]) for i in range(6)]
    # radier gris oscuro pulido con cortes
    for y in range(YM,H-15):
        for x in range(8,W-8): f.px(x,y,ramp(HOR,.38+.07*math.sin(x*.017+1.6*math.sin(y*.021))+.05*math.sin(y*.045+x*.011)+.03*math.sin(x*.21+2*math.sin(y*.17))+(.22 if (x-8)%180==0 or (y-YM)%112==111 else 0)+(-.06 if random.random()<.02 else 0)+r(.03)))
    for x in range(8,W-8): [f.mul(x,YM+j,.60+.055*j) for j in range(8)]
    brillo(f,W,H,YM,range(60,W-30,102),.26,9,44)
    for x0 in (250,480): [f.px(x,y,ramp(ORO,.2+r(.12))) for y in range(YM+14,H-30) for x in range(x0,x0+4) if random.random()>.10]
    CX=cierre(S,f,W,H,YM,ANR,ROJ,'PASE NOMAS',((36,300),(436,700)),NEG)
    def feria(ks_,s,P_):                                          # torre de cajones negros en tres alturas con precios colgando
        w=len(ks_[0])*38+8; g=Fa(w+14,156,s); by=150; suelo(g,7,w+7,by-1,7,135); g.R(8,10,10,by-10,NEG[2]); g.R(w+3,10,w+5,by-10,NEG[2]); g.G(6,8,w+7,12,NEG,.2,.1,.4)
        g.G(6,60,w+7,by,GAL,.62,.12,.2)
        for q in range(len(ks_[0])): x=14+q*38; g.R(x+6,12,x+6,15,GAL[1]); g.R(x+18,12,x+18,15,GAL[1]); g.R(x+1,16,x+27,36,ROJ[4]); g.G(x,15,x+25,34,ROJ if q%2 else ORO,.2,.2,.3); t=str(P_[q%len(P_)]); g.txt(t,x+13-g.ancho(t,L3)//2,19,'ffffff' if q%2 else '3a2404',None,L3); u='LLEVE'; g.txt(u,x+13-g.ancho(u,L3)//2,27,'ffe04a' if q%2 else 'b01c1c',None,L3)
        for fi,L in enumerate(ks_):
            y=76+fi*32; [pila(g,9+q*38+(fi%2),y+(6 if fi==2 else 0),35,k,q*3+fi+s,17) for q,k in enumerate(L)]
        g.R(6,by-5,w+7,by,NEG[3]); return g,by,(6,w+8,44)
    def tarima(s,k,t):                                            # pallet cargado y envuelto
        g=Fa(104,98,s); by=92; suelo(g,7,97,by-1,6,130); [g.G(8,by-8+q*4,95,by-7+q*4+1,ROBL,.2,.1,.3) for q in range(3)]; [g.G(x,by-7,x+9,by,ROBL,.35,.2,.3) for x in (8,46,86)]
        for fi in range(4):
            for q in range(4): x=10+q*21+(fi%2)*0; y=by-9-fi*17; g.G(x,y-16,x+19,y,k,.18+.04*((q+fi)%3),.2,.3); g.R(x,y-16,x+19,y-16,k[0]); g.R(x+4,y-12,x+15,y-6,'ffffff'); g.R(x+5,y-10,x+13,y-10,k[-1]); g.R(x+5,y-8,x+10,y-8,ROJ[1])
        [g.px(x,y,mez(g.P[x,y],(255,255,255,255),.22)) for x in range(10,94) for y in range(16,by-9) if (x*1.0+y*.6)%27<4 and g.P[x,y][3]>200]; a=g.ancho(t,L5)//2+7; g.R(51-a,5,53+a,22,ROJ[4]); g.G(50-a,4,52+a,20,ORO,.12,.15,.35); g.txt(t,52-g.ancho(t,L5)//2,9,'b01c1c',None,L5); return g,by,(7,97,28)
    def romana():                                                 # pesa colgante sobre meson de caja
        g=Fa(132,110,7); by=104; suelo(g,7,124,by-1,6,130); g.G(6,58,126,by,ANR,.18,.15,.3); g.G(3,50,129,58,GAL,.04,.12,.45); g.R(3,59,129,60,ANR[5]); g.R(6,by-4,126,by,NEG[3]); g.G(18,68,100,84,ROJ,.2,.15,.3); g.txt('LA YAPA VA',59-g.ancho('LA YAPA VA',L5)//2,73,'ffffff',ROJ[4],L5)
        g.G(76,28,104,50,NEG,.25,.2,.3); g.G(78,30,102,44,['d8f8ff','6ac0e0','24688c'],.1,.3,.3); g.R(82,34,96,34,'ffffff'); g.R(112,10,114,50,MET[2]); mancha(g,113,11,9,9,lambda a:1,ROJ,a=.12); g.txt('1',112,9,'ffffff',None,L3)
        mancha(g,40,26,12,12,lambda a:1,PLT,a=.1); mancha(g,40,26,9,9,lambda a:1,['ffffff','f4f4ee','d8d8d0'],a=.05); [g.px(round(40+7*math.cos(q*.52)),round(26+7*math.sin(q*.52)),NEG[1]) for q in range(12)]; linea(g,40,26,44,21,'d0201c'); [linea(g,40+s_*8,36,40+s_*15,44,MET[2]) for s_ in (-1,1)]; mancha(g,40,46,18,4.4,lambda a:1,PLT,a=.2); [mancha(g,32+q*6,42-(q%2),3.6,3.2,lambda a:1,NAR,a=.1) for q in range(4)]; bolsa(g,12,50,3); return g,by,(5,127,34)
    for n,t in (('feria_a',feria((('pina','naranja','tomate','palta','lechuga'),('platano','platano','manzana','cebolla','limon'),('platano','platano','papa','tomate','naranja')),1,(1990,1290,1490,3490,990))),('t_a',tarima(3,['e8c494','c49460','8e6238','5c3a1e'],'ACEITE')),('t_b',tarima(6,AZU,'ARROZ')),('t_c',tarima(9,ROJ,'FIDEOS')),('caja',romana()),('carro',carro(4,1)),('carro0',carro(9,0))): S.pieza(n,t)
    S.pon('feria_a',20,YM+166); S.pon('t_a',268,YM+88); S.pon('t_b',378,YM+88); S.pon('caja',540,YM+100); S.pon('t_c',610,YM+226); S.pon('t_a',500,YM+226); S.pon('carro',262,YM+206); S.pon('carro0',40,H-44); S.pon('carro0',74,H-32); S.pon('carro',176,H-40)
    S.gente('mesero_barba',520,YM+94); S.punto('caja',518,YM+118,'Le pongo un pan más por si acaso. Esa es la yapa.','Hablar',38); S.punto('fruta',126,YM+182,'Los plátanos vienen de lejos. Las paltas, del patio de la vecina.','Mirar',44); S.punto('pallet',372,YM+104,'Cuarenta kilos de arroz. Con la yapa, cuarenta y uno.','Mirar',40)
    S.guarda(Q+'23_bodega_yapa.png')
if __name__=='__main__': [globals()[n]() for n in (sys.argv[1:] or ['farmacia','supermercado','bodega'])]
