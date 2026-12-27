# Restorán Cuchara de Palo: terraza con techo de coirón, velas de sombra en triángulos, mesas altas y barra. 20 x 13 casillas.
from salon import *
from vista import *
S=Salon('cuchara_palo','Restorán Cuchara de Palo',640,416); W,H=S.W,S.H; YM=120
ADO=['f8dcb4','e8c090','cfa070','ac7c50','805636','543620']; PIE2=['f6ecdc','e2d2ba','c8b496','a49074','7c6a54','54463a']; FE=['6a727a','464e56','2c3238','1c2126','101317','08090b']; COI=['ffe2a0','e8bc6c','c49448','94692c','5e401a']; MAN=['fff6e0','ffdca0','f4a838','d47c18','9a5210']
def fondo():
    f=Fa(W,H,111)
    # piso: adoquin de ladrillo claro y tarima de ceramica en triangulos blancos y negros
    for y in range(YM,H-14):
        for x in range(8,W-8):
            b=(y-YM)//9; u=(x+(b%2)*11)%22; random.seed(b*131+(x+(b%2)*11)//22*17); k=random.uniform(-.12,.12); random.seed(x*7919+y*104729)
            f.px(x,y,ramp(['f0d0b0','d8ac88','b88664','90624a','684432'],.22+k+.12*(y-YM)/280+r(.04)+(.34 if u==0 or (y-YM)%9==0 else -.07 if u==1 or (y-YM)%9==1 else 0)))
    X0,X1,Y0,Y1=196,444,204,388
    for y in range(Y0,Y1):
        for x in range(X0,X1):
            a,b=(x-X0)%24,(y-Y0)%24; bl=((x-X0)//24+(y-Y0)//24)%2; tri=(a>b) if bl else (a+b<24); t=.12+.12*(y-Y0)/184+r(.02)+(.25 if a==0 or b==0 else 0); f.px(x,y,ramp(BLA if tri else FE,t+(0 if tri else .15)))
    for x in range(X0-3,X1+3): [f.px(x,y,PIE2[2+(y in(Y0-1,Y1+2))]) for y in (*range(Y0-3,Y0),*range(Y1,Y1+3))]
    for y in range(Y0-3,Y1+3): [f.px(x,y,PIE2[2+(x in(X0-1,X1+2))]) for x in (*range(X0-3,X0),*range(X1,X1+3))]
    # cielo de la tarde sobre el cerco, cerros y arboles
    vista(f,66,60)
    for _ in range(46):
        x,y=random.randint(0,W),random.randint(60,70); R0=random.randint(6,11); k=random.uniform(-.1,.12); disco(f,x,y,R0,R0*.8,lambda X,Y,d: ramp(VER,.30+k+.35*d*(1 if X>x else .4)+(.18 if (X*3+Y*5)%7==0 else 0)+r(.08)))
    # cerco de cana / muro de adobe bajo
    f.G(8,62,631,YM-6,ADO,.14,.22,.24,.04)
    for _ in range(500): x,y=random.randint(9,630),random.randint(64,YM-8); [f.mul(x+q,y,random.choice((.91,1.06))) for q in range(random.randint(2,6))]
    for x in range(8,632):
        t=x%13; [f.px(x,58+j,ramp(TEJA,.12+.045*t+.10*j+(.3 if t==12 else 0))) for j in range(6)]; f.mul(x,64,.62); f.mul(x,65,.8)
        [f.px(x,YM-6+j,ramp(PIE2,.4+.09*j+(.2 if x%19==0 else 0))) for j in range(6)]
    oscuro(f,8,631,YM,9,.55)
    # ingreso a la casona: puerta tallada con pizarras
    caja(f,40,70-4,96,YM-1,PINO,.30,.3,.3); f.R(34,60,102,67,PINO[2]); f.R(34,60,102,60,PINO[0]); f.R(34,67,102,67,PINO[4]); f.R(46,72,90,YM-1,'1c1410')
    for y in range(74,YM): [f.px(x,y,ramp(['f0c078','a86a34','4a2a14','1c1008'],.25+abs(x-68)/40+(y-74)/90)) for x in range(48,89)]
    f.R(56,86,80,92,NOG[1]); [disco(f,58+q*5,83,1.8,3,lambda x,y,d: random.choice(('c22430','4c9438','f0ae2a'))) for q in range(5)]
    for x0 in (106,):
        for i,t in enumerate(('CORDERO','PASTEL','QUINOA')): y=70+i*15; caja(f,x0,y,x0+44,y+12,NEG,.3,.3,.3); f.R(x0,y,x0+44,y,PINO[1]); f.txt(t,x0+23-f.ancho(t,L3)//2,y+4,('fffaf0','ffe07a','b8e07a')[i],None,L3)
    # letrero: cuchara de palo gigante
    caja(f,176,72,420,106,NOG,.18,.3,.3); vetas(f,179,75,417,103,NOG,9,.30)
    grande(f,'CUCHARA DE PALO',226,82,ORO[:3],'2a1408')
    disco(f,197,89,13,9,lambda x,y,d: ramp(PINO,.10+.35*d) if d>.55 else ramp(PINO,.55-.25*d)); [f.px(x,y,ramp(PINO,.12+.2*(y-87))) for x in range(208,224) for y in range(87,91)]
    # parrilla techada a la derecha
    f.R(470,68,612,YM-1,'2a2018'); 
    for y in range(70,YM):
        for x in range(472,611): b=(y-70)//7; u=(x+(b%2)*8)%16; f.px(x,y,ramp(['c87a58','a05a3e','78402a','502818'],.3+r(.08)+(.45 if u==0 or (y-70)%7==0 else 0)))
    f.R(500,84,582,112,NEG[4]); [f.px(x,y,ramp(['ffe07a','ff8a2a','d83a10','3a100a'],.15+.6*(112-y)/22+r(.2))) for x in range(502,581) for y in range(96,112)]
    for x in range(500,583,5): f.R(x,93,x+1,95,MET[2])
    f.R(500,95,582,96,MET[3]); [disco(f,x,91,6.4,3.2,lambda X,Y,d: ramp(['c87a4a','8a4422','4a200e'],.1+.6*d+(.25 if (X+Y)%4==0 else 0))) for x in (512,532,553,571)]; f.R(494,112,588,117,PIE2[1]); f.R(494,117,588,119,PIE2[4])
    for x,k in ((524,3),(556,5)): [f.px(x+round(2*math.sin(j/2.4+k))+e,86-j,mez(f.P[x,86-j],(255,255,255),.42-.03*j)) for j in range(13) for e in (0,1)]
    # vigas de fierro con techo de coiron arriba y lamparas
    for y in range(0,20):
        for x in range(440,W): f.px(x,y,ramp(COI,.16+.35*abs(((x+y*2)%9)/9-.4)+.02*y+r(.09)))
    for x in range(440,W):
        [f.px(x,20+j,ramp(FE,.1+.2*j)) for j in range(4)]
        if (x*7)%5<3: f.px(x,24,COI[3]); f.px(x,25,COI[4] if x%3 else COI[2])
    for x in (440,528,626): f.R(x,0,x+5,67,FE[1]); f.R(x,0,x,67,FE[0]); f.R(x+5,0,x+5,67,FE[3])
    # velas de sombra: triangulos crema y mostaza tensados
    pts=[(0,6),(74,26),(150,8),(226,28),(302,8),(378,27),(440,6)]
    for i in range(len(pts)-1):
        (xa,ya),(xb,yb)=pts[i],pts[i+1]; ks=MAN if i%2 else ['fffdf4','f6ead0','dcc8a0','b8a078','8c7650']
        for x in range(xa,xb+1):
            u=(x-xa)/(xb-xa); y1=ya+(yb-ya)*u+5*math.sin(math.pi*u); y0=0
            for y in range(0,int(y1)): f.px(x,y,ramp(ks,.10+.5*u*(1 if i%2 else .6)+.012*y+.06*math.sin((x+y*2)/9)))
            f.px(x,int(y1),ks[3]); f.px(x,int(y1)+1,ks[4])
    for y in range(YM,H-14):                                     # sombras triangulares en el suelo
        for x in range(8,W-8):
            u=((x-y*.5)%152)/152; v=((y-YM)%130)/130
            if abs(u-.5)*2<1-v: f.mul(x,y,(.84,.84,.92))
    for y in range(H):
        for i in range(8): f.px(i,y,ramp(ADO,.40+.05*i+r(.02)) if y>58 else f.P[i,y]); f.px(W-8+i,y,ramp(ADO,.85-.05*i+r(.02)) if y>58 else f.P[W-8+i,y])
        if y>58: f.px(7,y,ADO[4]); f.px(W-8,y,ADO[5])
    for y in range(YM,H-16):
        for j in range(8): f.mul(8+j,y,.74+.03*j)
    for x in range(W):
        for y in range(H-16,H): f.px(x,y,ramp(ADO,.18+.035*(y-H+16)+r(.03)))
        f.px(x,H-16,'fff0d8'); f.px(x,H-15,ADO[3]); f.px(x,H-14,ADO[4])
    f.R(280,H-24,360,H-1,NOG[4])
    for x0 in (280,349):
        for y in range(H-26,H): [f.px(x0+i,y,ramp(NOG,.06+.07*i+r(.03))) for i in range(12)]
        f.R(x0-1,H-27,x0+12,H-25,NOG[0])
    for y in range(H-18,H): [f.px(x,y,ramp(['fff6d8','ecd8a8','ccae7c'],.1+.04*(y-H+18))) for x in range(292,349)]
    return f
def arbol():                                                    # arce anaranjado del patio con piedras al pie
    f=Fa(112,128,13); cx=56; pie=122; suelo(f,26,86,pie-3,8,125)
    for a in range(0,360,20): x=cx+27*math.cos(math.radians(a)); y=pie-6+7*math.sin(math.radians(a)); disco(f,x,y,5.4,4,lambda X,Y,d: ramp(PIE2,.1+.7*d+r(.04)))
    disco(f,cx,pie-7,22,5,lambda x,y,d: ramp(['7a5236','54361f','362012'],.3+r(.25)))
    for q in range(-1,2):
        for j in range(62): w=(5.4 if q==0 else 2.8)-j*.05; x=cx+q*(j*.42 if j>18 else 0)+1.5*math.sin(j/9); [f.px(round(x+e),pie-8-j,ramp(NOG,.35+.10*(e+w)+(.2 if (j+e)%6==0 else 0)+r(.05))) for e in range(-6,7) if abs(e)<=w and (q==0 or j>16)]
    AR=['ffe08a','ffb03a','ec7a20','bc4a14','7c2a0e']; M=[(random.gauss(0,20),random.gauss(-4,13)) for _ in range(54)]
    for (a,b) in sorted(M,key=lambda q:q[1]):
        R0=random.uniform(8,13); kk=.30+.007*(a+b*1.2)+random.uniform(-.08,.08); X0,Y0=cx+a*.95,42+b
        disco(f,X0,Y0,R0,R0*.78,lambda x,y,d: ramp(AR,kk+.22*((x-X0)+(y-Y0)*1.3)/R0+(.16 if (x*5+y*3)%7<2 else -.10 if (x*3+y*7)%11==0 else 0)+r(.05)) if d<.7 or (x*7+y*13)%5<3 else None)
    return f,pie,(cx-24,cx+24,14)
def alta(n):                                                    # mesa alta de fierro y madera con pisos
    f=Fa(76,64,n+5); pie=59; suelo(f,6,70,pie-1,5,125)
    for x in (12,60): f.R(x,20,x+3,pie-1,FE[2]); f.R(x,20,x,pie-1,FE[0])
    f.R(12,44,63,46,FE[2]); f.R(12,44,63,44,FE[1]); vetas(f,6,8,69,21,PINO,7,.16)
    for x in range(6,70): f.px(x,8,PINO[0]); [f.px(x,22+j,ramp(PINO,.5+.12*j)) for j in range(4)]; f.px(x,26,PINO[5])
    if n: plato(f,20,15,'a8562a','7fbf4a'); vaso(f,32,14,'8a1424'); plato(f,56,13,'f0c878','e8413c'); vaso(f,41,19,'f0ae2a')
    else: f.R(35,6,40,15,'fffaf0'); f.R(35,6,40,6,'ffffff'); f.R(36,2,39,6,'7fbf4a'); f.px(37,1,'ff6a9a'); f.px(39,3,'ff6a9a')
    return f,pie,(6,69,20)
def piso_a():
    f=Fa(24,40,3); pie=35; suelo(f,4,19,pie,4,115)
    for x in (5,16): f.R(x,12,x+2,pie-1,FE[2]); f.R(x,12,x,pie-1,FE[0])
    f.R(5,26,18,27,FE[1]); f.R(3,6,20,11,NOG[1]); f.R(3,6,20,6,NOG[0]); f.R(3,11,20,12,NOG[4]); [f.px(x,8+(x%3),NOG[2]) for x in range(4,20)]; return f,pie,(4,19,7)
def barra():
    f=Fa(150,66,8); by=61; suelo(f,2,147,by,4,125)
    for x in range(3,147): [f.px(x,y,ramp(FE,.30+.12*(x-3)/144+.2*(y-24)/38+(.30 if (x-3)%12==0 else -.10 if (x-3)%12==1 else 0)+r(.03))) for y in range(24,by+1)]
    vetas(f,1,14,148,22,PINO,9,.14); [f.px(x,14,PINO[0]) for x in range(1,149)]; [f.px(x,23,PINO[5]) for x in range(1,149)]; [f.mul(x,24+j,.6+.15*j) for x in range(3,147) for j in range(3)]
    for i,x in enumerate(range(8,60,10)): ks=(['b8e07a','4c9438','184526'],['ffb060','e8701a','7a3408'],['ff8a78','b01e2a','5c0e1a'],['f4fcff','b8dcea','6a98ae'],['fff2b0','e0a82a','7a4710'])[i%5]; [f.px(x+q,y,ramp(ks,.1+.16*q)) for q in range(5) for y in range(4,15)]; f.R(x+1,0,x+3,4,ks[1]); f.R(x,8,x+4,11,'fffaf0')
    f.R(76,6,98,14,'8a5a34'); [disco(f,79+q*6,6,3.4,3,lambda X,Y,d: ramp((['ffe07a','f0b01a','a06a0a'],['ffb060','f07a1a','9a4408'],['d0f080','7ab83a','3a6a18'])[q%3],.1+.6*d)) for q in range(4)]; f.R(76,10,98,14,NOG[2]); f.R(76,10,98,10,NOG[0])
    caja(f,112,2,138,16,NEG,.15,.3,.3); f.R(114,4,136,13,'5bb6e0'); f.R(116,6,128,6,'ffffff'); f.R(116,8,133,8,'d8f0fc'); return f,by,(3,146,24)
def cosas(n):
    def g(f,x0,y0,x1,y1):
        m=(x0+x1)//2; y=(y0+y1)//2; f.R(m-2,y-8,m+3,y-1,'cfe6f0'); f.R(m-2,y-8,m-2,y-1,'ffffff'); [f.px(m+q,y-9-abs(q)%3,VER[1]) for q in range(-3,5)]; f.px(m,y-12,'ff9a3a'); f.px(m+2,y-11,'ff9a3a')
        if n: plato(f,x0+12,y+4,'c9743a','7fbf4a'); plato(f,x1-12,y-3,'fff2c8','e8413c'); vaso(f,x0+21,y-4,'8a1424'); vaso(f,x1-24,y+8,'f0ae2a')
    return g
S.fondo(fondo()); S.pieza('arbol',arbol()); S.pieza('alta0',alta(0)); S.pieza('alta1',alta(1)); S.pieza('piso',piso_a()); S.pieza('barra',barra())
S.pieza('agave',maceta(PIE2[:5],None,1.3,31)); S.pieza('maceta',maceta(['7a8288','545c62','383e44','24292e','14171a'],['ffd0e0','e86a9a','9a2a5a'],1.1,14))
for n in (0,1): S.pieza(f'mesa{n}',mesa(60,28,PIE2,None,cosas(n),60+n))
for k in ('sur','norte','este','oeste'): S.pieza('silla_'+k,silla(FE,k,['ffe6b8','f0b858','c4842c','8a5616'],7))
def grupo(x,y,n):
    S.pon(f'mesa{n}',x,y)
    for q in (5,33): S.pon('silla_sur',x+q,y-30); S.pon('silla_norte',x+q,y+16)
    S.pon('silla_este',x-22,y-4); S.pon('silla_oeste',x+63,y-4)
grupo(226,270,1); grupo(346,270,0); grupo(226,362,0); grupo(346,362,1)
for x,y,n in ((482,224,1),(482,322,0)):
    S.pon(f'alta{n}',x,y)
    for q in (6,44): S.pon('piso',x+q,y-20); S.pon('piso',x+q,y+16)
S.pon('barra',470,162); S.pon('arbol',50,276); S.pon('agave',14,154); S.pon('maceta',154,150); S.pon('maceta',426,150); S.pon('agave',14,398); S.pon('maceta',590,398); S.pon('agave',150,398) if 0 else None
S.pon('alta1',44,362); S.pon('piso',50,378); S.pon('piso',88,378); S.pon('piso',50,342); S.pon('piso',88,342)
S.gente('mesero_barba',545,132)
S.muro(0,0,640,128); S.muro(0,0,8,416); S.muro(632,0,640,416); S.muro(0,398,292,416); S.muro(348,398,640,416)
S.ent=(320,392); S.sal=(296,402,344,416)
S.punto('barra',545,174,'Todo se sirve con cuchara de palo, hasta el postre.','Hablar'); S.punto('letrero',298,132,'La cuchara más grande del pueblo, tallada en una sola pieza.','Mirar')
S.guarda('Reports/QA_Capturas/interiores/28_cuchara_palo.png')
