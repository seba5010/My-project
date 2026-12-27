# Fachadas 40 a 45 segun las fotos de hoy (referencia para mirar; dibujo propio, sin marcas).
import sys; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from barrio import *
PRO=['fbe3e6','eec4cb','dba3ae','bb7f8d','8d5966']; MOS=['ffe9a4','f7ce66','e2b045','bf8c30','8f641d']; VRJ=['7fb08c','4a8060','2f5f46','1f4433','132c22']; NRJ=['ffb48a','f28150','db6030','b24720','7e2f14']
def malla(f,x0,y0,x1,y1,ks=VRJ,paso=16):                          # reja de malla con marco
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            if (x-x0)%3==0 or (y-y0)%4==0: f.px(x,y,ramp(ks,.35+.25*(y-y0)/(y1-y0)))
    for x in list(range(x0,x1,paso))+[x1]: f.R(x,y0-1,x+1,y1,ks[2]); f.R(x,y0-1,x,y1,ks[0]); f.R(x+1,y0,x+1,y1,ks[4])
    f.R(x0,y0,x1,y0,ks[0]); f.R(x0,y0+1,x1,y0+1,ks[3])
def barras(f,x0,y0,x1,y1,ks,paso=3):
    for x in range(x0,x1+1,paso):
        for y in range(y0,y1+1): f.px(x,y,ramp(ks,.12+.3*(y-y0)/(y1-y0))); f.mul(x+1,y,.78)
    for y in(y0,y1-2): f.R(x0,y,x1,y,ks[0]); f.R(x0,y+1,x1,y+1,ks[2]); f.R(x0,y+2,x1,y+2,ks[4])
def sala(f,x0,y0,x1,y1,hojas,marco=GRF,cort=None):                # ventanal de sala de clases
    f.R(x0-2,y0-2,x1+2,y1+2,marco[2]); f.R(x0-2,y0-2,x1+2,y0-2,marco[0]); f.R(x0-2,y0-2,x0-2,y1+2,marco[1]); f.vidrio(x0,y0,x1,y1,.22,0)
    for h in range(hojas):
        a=x0+round((x1-x0+1)*h/hojas); b=x0+round((x1-x0+1)*(h+1)/hojas)-1
        if h: f.R(a-1,y0,a,y1,marco[1]); f.R(a,y0,a,y1,marco[3])
        for k in range(min(b-a-1,y1-y0-4)): f.P[b-1-k,y0+1+k]=c('c8e8f6') if k%6<4 else f.P[b-1-k,y0+1+k]
        if cort and h%2==0:
            for y in range(y0,y0+(y1-y0)*2//3):
                for x in range(a+(1 if h else 0),a+4): f.px(x,y,ramp(cort,.2+.3*(x%2)+.3*(y-y0)/(y1-y0))); f.VID.add((x,y))
    m=y0+(y1-y0)//3; f.R(x0,m,x1,m,marco[1]); f.R(x0,m+1,x1,m+1,marco[4]); f.R(x0-3,y1+3,x1+3,y1+3,'ffffff'); f.R(x0-3,y1+4,x1+3,y1+4,'8b8070'); [f.mul(x,y1+5,.8) for x in range(x0-2,x1+3)]
# 40 ---------------------------------------------------------------
def liceo():
    W,H=208,124; f=Fa(W,H,640); B=115
    f.muro(2,12,W-3,B,PRO); f.zinc(0,0,W-1,6,0,3); f.viga(0,9,W-1,13,['ffffff','fbf2f0','e6d3d2','c0a4a6']); f.sombra(2,W-3,14,6,.64)
    f.R(2,57,W-3,60,PRO[0]); f.R(2,57,W-3,57,'ffffff'); f.R(2,61,W-3,61,PRO[3])
    for x in(2,48,92,112,156,202): f.G(x,14,x+3,B,PRO,.0,.35,.1,.01); [f.mul(x+4,y,.86) for y in range(16,B)]
    for a in(11,57,121,165):
        for y in(26,69): sala(f,a,y,a+31,y+19,4,GRF,['d8f090','a8d050','78a834'] if y==26 else None)
    # cuerpo central: letrero, reloj despertador y entrada
    f.G(92,14,115,B,['fffdf8','f6ece6','ddcbc6','b79f9e'],.05,.35,.1,.01); f.R(92,14,92,B,'ffffff'); f.R(115,14,115,B,PRO[4])
    for y in range(17,43):
        for x in range(91,117):
            d=math.hypot(x-103.5,y-30.5)
            if d<8.6: f.px(x,y,'c92a20' if d>6.6 else ('ffffff' if d>5.6 else 'fffdf2'))
    for x0 in(95,107): f.R(x0+1,18,x0+4,18,'ffb48a'); f.R(x0,19,x0+5,21,'e8402f'); f.R(x0,21,x0+5,21,'8f1a18')
    f.R(103,17,104,20,'8f1a18'); f.R(102,16,105,16,'2a2d34'); f.R(98,38,99,41,'8f1a18'); f.R(108,38,109,41,'8f1a18'); f.R(103,26,104,31,'2a2d34'); f.R(104,31,107,31,'2a2d34'); [f.px(x,y,'8f9aa3') for x,y in((103,25),(98,30),(109,30),(103,36))]
    for x in(89,117): [f.px(x+(-j if x<100 else j),24+j*2,'ffd95a') for j in range(3)]
    t='LICEO EL DESPERTAR'; w=f.ancho(t); print('lic',w); f.R(103-w//2-6,46,105+w//2+5,58,CAR[4]); f.G(103-w//2-5,47,104+w//2+5,57,CAR,.45,.2,.2,.01); f.R(103-w//2-6,46,105+w//2+5,46,CAR[0]); f.txt(t,104-w//2,49,'ffffff',CAR[4]); sombralet(f,103-w//2-6,105+w//2+5,58)
    f.puerta(96,74,111,B,['e0a468','bd7f45','96602f','6d421e','472a12'],2,P0); f.vidrio(98,77,101,90,.2,0); f.vidrio(106,77,109,90,.2,0); f.R(92,68,115,70,'ffffff'); f.R(92,70,115,70,PRO[3]); f.sombra(93,114,71,3,.7)
    # cierre: zocalo y malla verde, con arboles nuevos
    for x0,x1 in((2,86),(121,W-3)):
        f.G(x0,105,x1,B,PRO,.3,.3,.35,.02); f.R(x0,104,x1,104,PRO[0]); malla(f,x0,90,x1-1,103)
    for x,s in((44,1),(150,2),(196,3)): tronco(f,x,84,B,2); copa(f,x,78,11,12,ks=('d8ee90','98c858','5c9c40','35702f','1d4a26'),seed=40+s)
    f.R(86,88,89,B,PRO[1]); f.R(86,88,86,B,PRO[0]); f.R(89,88,89,B,PRO[4]); f.R(118,88,121,B,PRO[1]); f.R(118,88,118,B,PRO[0]); f.R(121,88,121,B,PRO[4]); f.R(85,86,90,87,'ffffff'); f.R(117,86,122,87,'ffffff')
    f.camara(195,17); f.aplique(90-5,64) if False else None
    fin(f,W,14,B,(91,117)); return f,[(103-w//2-6,46,105+w//2+5,58)]
# 41 ---------------------------------------------------------------
def aplicados():
    W,H=192,120; f=Fa(W,H,641); B=111
    f.muro(28,14,128,B,MOS); f.viga(26,10,130,14,['ffffff','f6f3ea','ddd6c6','aea595']); f.sombra(28,128,15,5,.68)
    for x in(28,60,92,125): f.G(x,15,x+3,B,GRC,.05,.6,.1,.01); [f.mul(x+4,y,.86) for y in range(17,B)]
    for a in(37,69,101):
        sala(f,a,24,a+19,42,3,ALU); sala(f,a,60,a+19,77,3,ALU)
    f.R(28,51,128,53,MOS[0]); f.R(28,54,128,54,MOS[3])
    # muro de piedra laja con el nombre
    f.R(128,20,W-3,B,'6a5f52'); random.seed(9); y=21
    PL=['efe6d6','d2c5b0','b3a48d','8f806b','6a5d4c']
    while y<B:
        h=random.choice((4,5,6)); x=128-random.randint(0,4)
        while x<W-3:
            w=random.randint(6,13); t=random.uniform(.05,.6); ks=PL if random.random()<.7 else GRC
            for j in range(h-1):
                for i in range(w-1):
                    if 128<=x+i<=W-3 and y+j<=B and not(i in(0,w-2) and j in(0,h-2)): f.px(x+i,y+j,ramp(ks,t+(-.16 if j==0 else .14 if j==h-2 else 0)+.12*(x+i-128)/60+r(.05)))
            x+=w
        y+=h
    f.viga(126,16,W-1,20,['ffffff','f6f3ea','ddd6c6','aea595']); f.sombra(128,W-3,21,5,.66)
    f.R(134,26,184,45,NEG[4]); f.G(135,27,183,44,['3a5a8c','27416c','1a2e50','101d36'],.15,.3,.4,.01); f.R(134,26,184,26,'8fb0e0'); f.txt('COLEGIO',159-f.ancho('COLEGIO',L3)//2,29,'ffd95a',None,L3); f.txt('LOS APLICADOS',160-f.ancho('LOS APLICADOS',L3)//2,37,'ffffff',None,L3); print('apl',f.ancho('LOS APLICADOS',L3)); sombralet(f,134,184,45)
    # acceso bajo la marquesina terracota
    f.R(140,66,178,B,'2a2d34'); f.G(141,66,177,B,['ffe9b0','d8b070','8a6a48','4a3a2c'],.15,.2,.5,.02); [f.VID.add((x,y)) for x in range(141,178) for y in range(66,B+1)]
    f.R(146,74,158,84,'2f6f52'); f.R(146,74,158,74,'c98a4e'); f.R(148,77,155,77,'ffffff'); f.R(148,80,153,80,'ffffff'); f.R(163,76,172,B-6,'8a5a33'); f.R(163,76,172,76,'c98a4e')
    f.G(134,54,184,65,NRJ,.2,.35,.3,.02); f.R(134,54,184,54,NRJ[0]); f.R(134,65,184,65,NRJ[4]); f.sombra(140,178,66,6,.55)
    f.dib('.wwwwwwwww.\nwbbbbybbbbw\nwbbbyyybbbw\nwbyyyyyyybw\n.wbbyyybbw.\n.wbyybyybw.\n..wbbbbbw..\n...wwwww...',154,56,{'w':c('ffffff'),'b':c('27416c'),'y':c('ffd95a')})
    for x in(135,180): f.G(x,66,x+3,B,AMA,.1,.5,.2)
    barras(f,141,88,158,B,AMA); barras(f,161,88,177,B,AMA)
    # porton gris corredero y baranda
    f.R(2,64,66,B,GRF[3])
    for y in range(66,B+1):
        for x in range(3,66): f.px(x,y,ramp(['d8dee4','a9b4bf','7c8894','566270','39434f'],(.10,.25,.42,.80)[x%4]+.12*(y-66)/45+r(.02)))
    f.R(2,64,66,65,GRC[1]); f.R(2,64,66,64,'ffffff'); f.R(33,66,34,B,GRF[3]); f.R(30,84,31,91,'2a2d34'); f.R(10,72,22,82,'ffffff'); f.R(10,72,22,74,'c92a20'); f.dib('..k..\n.kwk.\nk...k\n.....',14,76,{'k':c('2a2d34'),'w':c('2a2d34')}) if False else None; f.R(12,77,20,77,'59636f'); f.R(12,79,18,79,'59636f')
    tronco(f,14,40,64,3); copa(f,15,38,14,18,ks=('b8dc78','6fa84a','3f7a38','245430','143822'),seed=41)
    f.R(84,82,85,B,GRC[3]); f.R(76,70,94,84,'ffd23a') if False else None
    for y in range(72,89):                                         # señal de escuela
        for x in range(74,91):
            d=abs(x-82)+abs(y-80)
            if d<8.6: f.px(x,y,'2a2d34' if d>6.6 else 'ffd23a')
    f.R(80,78,81,82,'2a2d34'); f.R(83,79,84,83,'2a2d34'); f.px(80,76,'2a2d34'); f.px(84,77,'2a2d34'); f.R(82,89,82,B,'8f9aa3'); f.R(81,89,81,B,'dfe6ea'); f.R(84,89,85,B,MOS[2]) if False else None
    for x0,x1 in((94,126),): barras(f,x0,98,x1,B,VDE,4)
    f.camara(122,18); f.aplique(130,68); f.aplique(185,68)
    fin(f,W,20,B,(139,179)); return f,[(134,26,184,45)]
# 42 ---------------------------------------------------------------
def recreo():
    W,H=192,112; f=Fa(W,H,642); B=103; ROX=['e88a72','c95a45','a8402f','812c20','571b14']
    copa(f,100,44,16,18,seed=42); 
    f.muro(2,30,92,B,MOS); f.zinc(0,16,96,25,0,3,('f0a088','cf6450','ad4636','8a3226','6a231a','4a1712')); f.viga(0,28,95,31,ROX); f.sombra(2,92,32,5,.62)
    for a in(10,38,66): sala(f,a,42,a+19,59,3,ALU,['fff3a0','f0c84a','c99a2a'])
    # pabellon de acceso con fronton
    f.muro(108,46,W-3,B,ROX)
    for y in range(14,52):
        for x in range(108,W-2):
            if y>=17+round(27*abs(x-148.5)/41): f.px(x,y,ramp(NRJ,.22+.25*(x-108)/82+(.12 if y%4==0 else 0)+r(.03)))
    frente2(f,108,148,W-3,11,42,ROX,3)
    f.R(120,34,178,49,ROX[4]); f.G(121,35,177,48,['fffaf0','f6ead0','e0cca4','b89f74'],.05,.25,.3,.01); f.R(120,34,178,34,'ffffff'); f.txt('COLEGIO',149-f.ancho('COLEGIO',L3)//2,36,'c92a20',None,L3); f.txt('EL RECREO',150-f.ancho('EL RECREO',L3)//2,43,'174a88',None,L3); sombralet(f,120,178,49)
    # campana del recreo
    f.R(147,20,150,20,'8a5d14'); f.dib('..yy..\n.yYYy.\n.yYyo.\n.yYyo.\nyYYyoo\n..kk..',146,21,{'y':c('f7cd45'),'Y':c('fff0a0'),'o':c('b8821c'),'k':c('4a3410')})
    sala(f,116,60,137,82,4,GRF); f.puerta(147,58,164,B,['ffb48a','f28150','db6030','b24720','7e2f14'],2,P0); f.vidrio(149,61,153,75,.2,0); f.vidrio(158,61,162,75,.2,0); f.R(171,60,186,82,MAD[3]); f.G(172,61,185,81,['3f9a68','1f7348','125436','0b3b26'],.25,.3,.3); f.R(174,64,182,64,'fff3cd'); f.R(174,68,180,68,'ffd95a'); f.R(174,72,183,72,'fff3cd'); f.R(174,76,179,76,'ff9f8a')
    # muro amarillo y reja naranja, abierto en la puerta
    for x0,x1 in((2,138),(172,W-3)):
        f.G(x0,90,x1,B,MOS,.25,.3,.3,.06); f.R(x0,89,x1,89,MOS[0]); barras(f,x0,76,x1,88,NRJ)
        for x in list(range(x0,x1-4,34))+[x1-4]: f.G(x,74,x+4,B,MOS,.05,.6,.15,.02); f.R(x-1 if x>2 else x,72,min(x+5,W-3),73,'ffffff')
    for i,k in enumerate(('e8402f','ffd95a','3a86d8','5fb548','f0529f','ff9440')): # huellas de manos y luche pintado
        x=14+i*20; f.dib('.k.k.\nkkkkk\n.kkk.\n.kkk.',x,94,{'k':c(k)})
    f.R(140,86,145,B,NRJ[2]) if False else None
    for x in(104,): tronco(f,x-4,62,75,3)
    f.dib('...www...\n..wbbww..\n.wbbwwrr.\n.wwwwrrw.\n.yywwwrw.\n..yywww..\n...www...',176,B-6,{'w':c('ffffff'),'b':c('3a86d8'),'r':c('e8402f'),'y':c('ffd95a')})
    f.camara(180,54); f.aplique(141,60); f.aplique(167,60)
    fin(f,W,46,B,(144,167)); return f,[(120,34,178,49)]
# 43 ---------------------------------------------------------------
def cachivache():
    W=128; f=Fa(W,88,643); B=79; RJ=['ff8a80','ee3f3a','d0242a','a3151e','720c14']
    f.muro(2,10,W-3,B,RJ); f.viga(0,5,W-1,10,['ff9a90','e0383a','b01a22','7a0e16']); f.sombra(2,W-3,11,6,.68); f.G(2,72,W-3,B,RJ,.55,.3,.2,.02); f.R(2,71,W-3,71,RJ[1])
    # letrero de madera con el nombre
    f.R(30,14,97,34,CAF[4]); f.G(31,15,96,33,['fffaf0','f6ead0','e4d0a8','c2a878'],.05,.25,.25,.015); f.R(30,14,97,14,'ffffff'); f.txt('TIENDA EL',64-f.ancho('TIENDA EL',L3)//2,17,'2364b0',None,L3); t='CACHIVACHE'; print('cach',f.ancho(t)); f.txt(t,64-f.ancho(t)//2,24,['ff7a4a','e8402f','b0201a'],None); sombralet(f,30,97,34)
    # vitrina llena de cachivaches
    f.R(10,38,53,71,GRF[4]); f.R(10,38,53,38,GRF[0]); f.G(12,40,51,69,['fff3cf','f0d49a','c9a060','8a6238'],.05,.25,.55,.02); [f.VID.add((x,y)) for x in range(12,52) for y in range(40,70)]
    for y in(49,59,69): f.R(12,y,51,y,CAF[2]); f.R(12,y+1,51,y+1,CAF[4]) if y<69 else None
    X=[('.r.\nrrr\nrrr','e8402f'),('kkkk\nkwwk\nkkkk','3a86d8'),('.y.\nyyy\n.y.\nyyy','f0b93c'),('g.g\nggg\n.g.\nggg','5fb548'),('pppp\np..p\npppp\n.pp.','c92a7c'),('.bb.\nbbbb\nbwwb\nbbbb','2fae9f')]
    random.seed(4)
    for y in(48,58,68):
        x=14
        while x<48: m,k=random.choice(X); n=len(m.split('\n')); f.dib(m,x,y-n+1+(0),{q:c(k) for q in 'rkygpb'}|{'w':c('ffffff')}); x+=6+random.randint(0,1)
    for q in(26,38): f.R(q,40,q,69,GRF[3])
    for k in range(9): f.px(24-k,41+k,'ffffff'); f.px(50-k,41+k,'ffffff')
    # puerta de reja abierta
    f.R(61,38,80,B,'1d0a0c'); f.G(63,40,78,B,['ffe3a0','d8963e','7a4020','2a1410'],.1,.2,.65,.03); [f.VID.add((x,y)) for x in range(63,79) for y in range(40,B+1)]
    f.R(66,50,75,51,CAF[1]); f.R(66,58,75,59,CAF[1]); f.R(67,46,69,49,'3a86d8'); f.R(72,47,74,49,'e8402f'); f.R(67,54,70,57,'5fb548'); f.R(73,55,74,57,'ffd95a')
    for x in(61,62,79,80): f.R(x,38,x,B,RJ[0 if x%2 else 3]) 
    f.R(61,38,80,39,'ffffff')
    for i in range(6): x=64+i*3; f.R(x,40,x,42+(i%2)*2,('ffd95a','3a86d8','5fb548')[i%3])      # cortina de cintas
    # mural propio: cerros, sol y cactus
    f.R(86,38,W-4,71,'5f1210')
    for y in range(39,71):
        for x in range(87,W-4):
            d=math.hypot(x-105,(y-52)); s1=60+4*math.sin((x-87)*.22); s2=64+3*math.sin((x-87)*.35+2)
            k=ramp(['2a1c4a','6a2a6a','c8485a','f59a4a'],(y-39)/24+r(.02))
            if d<8.5: k=ramp(['fff3b0','ffd04a','f08a2a'],d/9)
            elif d<13 and int(math.degrees(math.atan2(y-52,x-105))//22.5)%2==0: k=c('ffc24a')
            if y>s1: k=ramp(['d9774a','a84a34','74302c'],(y-s1)/9+r(.05))
            if y>s2: k=ramp(['5fa04a','356e38','1f4a2c'],(y-s2)/7+r(.08))
            f.px(x,y,k)
    f.dib('..g..\ng.g.g\ng.g.g\nggggg\n..g..\n..g..\n..g..',114,59,{'g':c('8fd070')}); [f.px(x,y,'ffffff') for x,y in((92,42),(118,41),(98,40),(121,47))]
    # bicicleta estacionada y atril
    def rueda(cx,cy):
        for j in range(-6,7):
            for i in range(-6,7):
                d=math.hypot(i,j)
                if 4.9<d<6.4: f.px(cx+i,cy+j,'15171c' if j>-3 else '3b3f47')
                elif d<.9: f.px(cx+i,cy+j,'dfe6ea')
                elif d<4.9 and (i==0 or j==0 or abs(i)==abs(j)): f.px(cx+i,cy+j,'b4c0c8')
    rueda(94,B-5); rueda(114,B-5)
    def lin(a,b,k):
        n=max(abs(b[0]-a[0]),abs(b[1]-a[1]))
        for i in range(n+1): x,y=round(a[0]+(b[0]-a[0])*i/n),round(a[1]+(b[1]-a[1])*i/n); f.px(x,y,k); f.px(x,y+1,'0f3060' if k=='3a86d8' else k)
    lin((94,B-5),(99,B-14),'3a86d8'); lin((99,B-14),(110,B-14),'3a86d8'); lin((99,B-14),(103,B-5),'3a86d8'); lin((103,B-5),(110,B-14),'3a86d8'); lin((94,B-5),(103,B-5),'3a86d8'); lin((110,B-17),(114,B-5),'dfe6ea'); f.R(96,B-17,101,B-16,'2a1c14'); f.R(108,B-18,113,B-18,'2a2d34')
    f.aplique(56,44); f.aplique(82,42); f.camara(118,13); f.tarjetas(82,58) if False else None
    fin(f,W,11,B,(60,81)); return f,[(30,14,97,34)]
# 44 ---------------------------------------------------------------
def trabalenguas():
    W,H=176,108; f=Fa(W,H,644); B=99
    copa(f,18,40,16,18,seed=44); copa(f,158,44,15,16,seed=45)
    # segundo piso crema al fondo
    f.muro(44,18,132,60,CRE); f.zinc(40,4,136,13,0,3); f.R(42,16,134,17,'ffffff'); f.sombra(44,132,18,5,.68)
    for a in(54,98): corredera(f,a,28,a+23,41,1)
    # frontis rojo con alero corrido
    f.muro(2,60,W-3,B,NRJ); f.zinc(0,46,W-1,55,0,3,('ff9a80','e2553a','c23c28','982a1c','74200f','521408')); f.sombra(2,W-3,58,7,.58)
    for x0,x1 in((8,64),(112,168)):                                # tablillas de madera miel
        f.R(x0-1,65,x1+1,85,NRJ[4])
        for x in range(x0,x1+1):
            for y in range(66,85): f.px(x,y,ramp(MIEL,(.08,.18,.26,.32,.80)[(x-x0)%5]+.18*(y-66)/18+r(.05)))
        f.R(x0-1,86,x1+1,86,NRJ[0])
    f.R(2,B-6,W-3,B,NRJ[3]); f.R(2,B-6,W-3,B-6,NRJ[1])
    # entrada en arco con reja abierta
    f.G(72,54,104,B,P0,.02,.35,.2,.01); f.R(72,54,104,54,'ffffff')
    def den(x,y): f.px(x,y,ramp(['fff0c0','e0b060','8a5a33'],.1+.5*(y-60)/30+r(.03))); f.VID.add((x,y))
    arco(f,78,98,72,ROJ,3,den); f.G(78,73,98,B,['fff0c0','e0b060','8a5a33','4a3022'],.15,.15,.6,.03); [f.VID.add((x,y)) for x in range(78,99) for y in range(73,B+1)]
    f.R(75,73,77,B,ROJ[2]); f.R(75,73,75,B,ROJ[0]); f.R(99,73,101,B,ROJ[4])
    for x in(79,82,85,91,94,97): f.R(x,70 if 82<x<94 else 74,x,B,ROJ[3]); 
    f.R(78,84,86,85,ROJ[1]); f.R(90,84,98,85,ROJ[1])
    # letrero grande sobre el alero, con la lengua enredada
    f.R(34,40,142,57,'3a1a5a'); f.G(35,41,141,56,['b98af0','8a55cc','6636a4','46227a'],.3,.3,.3,.01); f.R(34,40,142,40,'e0c8ff')
    t='TRABALENGUAS'; w=f.ancho(t); print('tra',w); f.txt(t,96-w//2,48,['ffffff','fff6c0','ffdc62'],'2a0f48'); f.txt('ESCUELA DE LENGUAJE',96-f.ancho('ESCUELA DE LENGUAJE',L3)//2,42,'ffd0ea',None,L3); sombralet(f,34,142,57)
    f.dib('.rrrrrrr.\nrrwwwwwrr\nrkkkkkkkr\nrkppppkkr\n.rpPPpkr.\n..pPPpr..\n..pppp...\n...ppp...\n....pp.pp\n.....ppp.',38,43,{'r':c('e8402f'),'w':c('ffffff'),'k':c('4a0f14'),'p':c('ff8ab0'),'P':c('ffc0d4')})
    # abecedario pintado y lienzo
    for i,(ch,k) in enumerate(zip('ABC',('e8402f','2364b0','3f9a4a'))): x=14+i*16; f.R(x,69,x+11,81,'fffdf4'); f.R(x,69,x+11,69,k); f.txt(ch,x+3,72,k); [f.mul(q,82,.75) for q in range(x+1,x+13)]
    f.R(117,69,163,82,AZU[4]); f.G(117,69,162,81,AZU,.3,.25,.3,.01); f.R(117,69,163,69,AZU[0]); f.txt('MATRÍCULA',140-f.ancho('MATRÍCULA',L3)//2,72,'ffffff',None,L3) ; f.R(124,79,156,79,'ffd95a')
    macetero(f,58,93,'ffd95a',12); macetero(f,107,93,'ff9fc0',12); f.aplique(67,60); f.aplique(106,60); f.camara(166,60)
    fin(f,W,60,B,(76,100)); return f,[(34,40,142,57)]
# 45 ---------------------------------------------------------------
def huachalomo():
    W=144; f=Fa(W,104,645); B=95; AZZ=('d8ecfa','8fbfe0','5a92c0','3a6e9c','28507a','1a3656')
    f.muro(2,40,W-3,B,P0); f.zinc(0,26,W-1,35,0,3,AZZ); f.viga(0,38,W-1,41,MAD); f.sombra(2,W-3,42,7,.6)
    f.G(2,86,W-3,B,ROJ,.4,.3,.2,.02); f.R(2,85,W-3,85,'ffffff')
    # letrero en cinta de madera
    f.R(24,3,119,20,MAD[4]); f.G(25,4,118,19,['f2c890','dca468','bd8044','95602e'],.1,.3,.35,.05)
    for y in(8,13,17): [f.mul(x,y,.9) for x in range(25,119)]
    f.R(24,3,119,3,'ffe6b8'); 
    for s,x in((1,18),(-1,125)): 
        for j in range(12): f.R(min(x,x+s*5),7+j,max(x,x+s*5),7+j,ramp(['dca468','95602e','6d421e'],j/12)) if abs(j-6)>0 else f.R(min(x+s*2,x+s*5),7+j,max(x+s*2,x+s*5),7+j,'95602e')
    f.txt('CARNICERÍA',72-f.ancho('CARNICERÍA',L3)//2,6,'8f1a18',None,L3); t='EL HUACHALOMO'; print('hua',f.ancho(t)); f.txt(t,72-f.ancho(t)//2,12,['7a2418','4a120c'],'ffe6b8'); [f.R(x,20,x+1,26,NEG[2]) for x in(36,106)]
    # vano con el meson refrigerado
    f.R(12,46,88,B,NEG[3]); f.G(14,48,86,B,['ffffff','f2f0ea','d8d2c4','a59c8a'],.05,.2,.5,.015); [f.VID.add((x,y)) for x in range(14,87) for y in range(48,B+1)]
    for y in range(52,72,5): [f.mul(x,y,.95) for x in range(14,87)]
    f.R(14,48,86,49,'b4c0c8')                                     # riel con ganchos
    def longa(x):
        for i in range(5): f.R(x,53+i*3,x+3,54+i*3,('d9553f','b83a2a')[i%2]); f.px(x,53+i*3,'ff9a80'); f.px(x+(i%2)*3,55+i*3,'8f2a1c')
        f.R(x+1,49,x+1,52,'59636f')
    def costillar(x):
        f.R(x+3,49,x+3,52,'59636f'); f.G(x,53,x+8,67,['f08a7a','c8483c','9a2a24','6d1a18'],.1,.5,.3,.05); [f.R(x+1,y,x+6,y,'ffe6d8') for y in(56,59,62,65)]; f.R(x,53,x,67,'fff0e4')
    longa(17); costillar(24); longa(37); costillar(44); f.dib('.rrr.\nrRRrr\nrRrrr\nrrrrr\n.rrr.\n..w..\n..w..',58,53,{'r':c('b8433a'),'R':c('f09080'),'w':c('fff6e6')}); f.R(60,49,60,52,'59636f'); longa(68); costillar(75)
    f.R(14,74,72,B,GRI[3]); f.G(15,75,71,85,VI,.05,.2,.25); f.R(14,74,72,74,'ffffff'); f.R(15,75,71,75,'fff9e0'); f.G(15,87,71,B,['ffffff','e6ebee','b4c0c8'],.1,.4,.4); f.R(14,86,72,86,'c92a20')
    for i in range(9): x=17+i*6; f.G(x,79,x+4,83,(['ff9a8a','d8483c','9a2420'],['ffc0b0','ee7a70','b8433a'],['ffe0a0','f0b060','b87830'])[i%3],.1,.4,.4,.05); f.px(x+1,79,'ffffff'); f.R(x+1,85,x+3,85,'fffdf4')
    asoma(f,'barman',63,62,73,24)
    [f.VID.add((x,y)) for x in range(15,72) for y in range(75,86)]
    f.R(12,46,13,B,AZU[2]); f.R(87,46,88,B,AZU[3]); f.R(12,46,88,47,AZU[1])
    # vaca de cortes pintada en el muro
    f.R(94,48,138,73,MAD[3]); f.G(95,49,137,72,['fff6dc','f0dcae','d8bc82'],.1,.3,.3,.02); f.R(94,48,138,48,MAD[0])
    f.dib('............................\n.kk.....................k...\n.kkk..................k.k...\nkkkkkkkkkkkkkkkkkkkkkkkkk...\nkekkrrrrwoooowbbbbwrrrkkkk..\nkkkkrrrrwoooowbbbbwrrrkk.k..\npkkkrrrrwoooowbbbbwrrrkk.k..\n..kkrrrrwwwwwwbbbbwrrrkk....\n...kyyyywggggwwwwwwrrrkk....\n...kyyyywggggwyyyywkkkkk....\n....kkkkkkkkkkkkkkkkkkk.....\n....kk.kk.......pp.kk.kk....\n....kk.kk..........kk.kk....\n....kk.kk..........kk.kk....',102,53,{'k':c('6d3a22'),'r':c('d8584a'),'o':c('e89a5a'),'b':c('b8433a'),'y':c('f0b860'),'g':c('c86a5a'),'w':c('fff6dc'),'e':c('ffffff'),'p':c('f0a0a0')})
    sombralet(f,94,138,73)
    aviso(f,95,77,('ffd95a','fff3cd','9ee0c0','ff9f8a')); f.R(112,83,136,B,MAD[4])  # cajon de verduras
    for i in range(4): f.G(113,88+i*2,135,88+i*2,MAD,.1,.4,.1)
    for i in range(11): x=113+i*2; f.R(x,84-(i%3),x+2,87,('5fb548','e8402f','f0b93c','8fd05a')[i%4]); f.px(x,84-(i%3),'ffffff' if i%3==0 else 'd8f0a0')
    f.abierto(98,40) if False else None; f.camara(130,42); f.aplique(89,48) if False else None
    fin(f,W,42,B,(74,88)); return f,[(24,3,119,20)]
N4={'facade_liceo_vicuna':liceo,'facade_colegio_aplicados_vicuna':aplicados,'facade_colegio_recreo_vicuna':recreo,'facade_tienda_cachivache_vicuna':cachivache,'facade_escuela_trabalenguas_vicuna':trabalenguas,'facade_carniceria_huachalomo_vicuna':huachalomo}
NOM4=['40 LICEO EL DESPERTAR','41 COLEGIO LOS APLICADOS','42 COLEGIO EL RECREO','43 TIENDA EL CACHIVACHE','44 ESCUELA DE LENGUAJE EL TRABALENGUAS','45 CARNICERÍA EL HUACHALOMO']
if __name__=='__main__': lamina(N4,NOM4,((0,1),(2,3),(4,5)),'Reports/QA_Capturas/19_fachadas_barrio_b.png',1700)
