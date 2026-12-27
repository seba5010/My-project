# Fachadas 31, 32, 33, 37, 38 y 39 segun las fotos de hoy (referencia para mirar; dibujo propio, sin marcas).
import sys,math; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from casas import *
from hoteles import *
CEL2=['e6eef6','cdd9e6','aebfd2','8ea2ba','6b7f98']; PIZ=['a9b9cc','8598b0','667b96','4d607a','37475d']; MIEL=['f2bc78','dc9a52','bd7a36','925a24','633b16']
FLO=['ff9ad0','f0529f','c92a7c','8f1a58']
def copa(f,cx,cy,rx,ry,n=500,ks=('c4e276','86b84a','4f8a38','2c602c','1a4222'),flor=None,seed=3,d0=.9):   # follaje denso, luz de arriba a la izquierda
    random.seed(seed); M=[(cx,cy,rx*.72,ry*.8)]+[(cx+rx*.55*math.cos(a),cy+ry*.5*math.sin(a),rx*random.uniform(.36,.5),ry*random.uniform(.4,.55)) for a in [i*6.283/9+random.uniform(-.2,.2) for i in range(9)]]
    for y in range(int(cy-ry-2),int(cy+ry+3)):
        for x in range(int(cx-rx-2),int(cx+rx+3)):
            v=[((x-a)/p)**2+((y-b)/q)**2 for a,b,p,q in M]; m=min(v)
            if m<1+random.uniform(-.28,.10):
                a,b,p,q=M[v.index(m)]; t=.42+.20*(x-a)/p+.26*(y-b)/q+.12*(y-cy)/ry+.11*(((x*3+y*5)%4)==0)+r(.10)
                f.px(x,y,ramp(ks,t))
                if flor and random.random()<d0: f.px(x,y,ramp(flor,.1+.75*t+r(.12)))
def palma(f,x,y,y1):                                              # palmera
    for q in range(y,y1+1):
        for i in range(4): f.px(x+i-1,q,ramp(CAF,.10+.22*i+(.22 if q%3==0 else 0)+r(.05)))
    random.seed(x)
    for a in(-178,-20,-158,-2,-135,-45,-112,-68,-90,-165,-14,-146,-34):
        n=23+(a%3); ca,sa=math.cos(math.radians(a)),math.sin(math.radians(a))
        for k in range(n):
            u=x+1+ca*k*.95; v=y+sa*k*.85+.034*k*k
            for j in range(0,1+min(5,k//3,(n-k)//2)):
                if (k+j)%2==0 or j<1: f.px(round(u),round(v)+j,ramp(['c8ea82','8cc658','4f9a40','2c6a32','17401f'],.05+.13*j+.22*(ca>0)+.012*k+r(.07)))
def tronco(f,x,y0,y1,w=3):
    for y in range(y0,y1+1):
        for i in range(w): f.px(x+i,y,ramp(CAF,.15+.7*i/w+r(.08)))
def frente2(f,x0,xm,x1,y0,y1,ks,vuelo=3):                       # tijeral hacia la calle: linea del alero
    for x in range(x0-vuelo,x1+vuelo+1):
        yy=y0+round((y1-y0)*abs(x-xm)/((x1-x0)/2+vuelo))
        for q in range(4): f.px(x,yy+q,ramp(ks,(.02,.25,.5,.9)[q]+.12*(x-x0)/(x1-x0)))
        if x0<=x<=x1: 
            for q in range(4,8): f.mul(x,yy+q,.62+.08*(q-4))
def brillo(f,x,y,n):
    for k in range(n):
        for q in(0,1): f.P[x-k-q,y+k]=c('eaf8ff') if q==0 else c('b4d8ea')
def sombralet(f,x0,x1,y):
    for x in range(x0+1,x1+2): f.mul(x,y,.76); f.mul(x,y+1,.9)
# 31 ---------------------------------------------------------------
def bomberos():
    W,H=160,128; f=Fa(W,H,631); B=119
    palma(f,139,17,50)
    # portal chico con tejas
    f.muro(2,66,27,B,CRM); f.tejas(1,56,28,64,3); puertaarco(f,9,20,88,B,['e0a468','bd7f45','96602f','6d421e','472a12'],0); f.sombra(2,27,66,4,.7); f.aplique(12,72)
    # torre de la sirena
    for y in range(18,B+1):
        t=(y-18)/(B-18); a=round(33-5*t); b=round(45+5*t)
        for x in range(a,b+1): f.px(x,y,ramp(P0,.04+.45*(x-a)/(b-a)+.15*t+r(.02)))
        f.mul(b,y,.82); f.mul(b+1,y,.8)
    f.R(31,15,47,17,'ffffff'); f.R(31,17,47,17,P0[3])
    for y in(28,40,52): f.R(36,y,42,y+6,'2c3e52'); f.R(36,y,42,y,'14202e'); f.R(37,y+1,38,y+5,'6f9dbd'); f.R(35,y+7,43,y+7,'ffffff')
    for x0,x1 in((33,36),(45,42)):                                 # estructura roja y sirena
        for y in range(0,15): f.px(round(x0+(x1-x0)*(14-y)/14),y,ROJ[1] if x0<40 else ROJ[3])
    for y in(2,6,10,14): f.R(35,y,43,y,ROJ[2])
    f.R(37,3,41,5,'ffd95a'); f.R(37,3,41,3,'fff3c0'); f.LUZ|={(x,y) for x in range(37,42) for y in(3,4,5)}
    # galpon de los carros
    f.muro(52,44,115,B,CRM)
    for y in range(22,52):                                         # corta el muro en punta
        for x in range(50,118):
            yy=30+round(17*abs(x-84)/35)
            if y<yy: 
                if x>49 and not(x<=50 and y>17): f.P[x,y]=(0,0,0,0) if x>51 or y<18 else f.P[x,y]
            elif 52<=x<=115 and f.P[x,y][3]==0: f.px(x,y,ramp(['4fb7a8','2f8f86','1f6a66','154b4a'],.2+.5*(x-52)/64+r(.03)))
    frente2(f,52,84,115,27,45,ROJ,4)
    f.R(58,48,110,B,ROJ[4]); f.R(58,48,110,48,ROJ[0])
    f.G(60,50,108,82,['ffe9b0','e8b45e','a06a36','4a3022'],.1,.2,.7,.02)
    for x0 in(62,86):                                              # carros adentro
        f.R(x0,60,x0+20,82,ROJ[3]); f.G(x0+1,61,x0+19,81,ROJ,.2,.3,.2); f.R(x0+1,60,x0+19,60,ROJ[0]); f.vidrio(x0+3,63,x0+17,70,.15,1); f.R(x0+1,73,x0+19,75,'fff6df'); f.R(x0+2,77,x0+4,79,'fff3b0'); f.R(x0+16,77,x0+18,79,'fff3b0'); f.R(x0+7,77,x0+13,79,'9aa5ae'); f.R(x0+4,57,x0+8,59,'3a86d8'); f.R(x0+12,57,x0+16,59,'ff5a4a'); f.R(x0+4,57,x0+8,57,'b0d8ff'); f.R(x0+12,57,x0+16,57,'ffc0b0')
    for y in range(50,83):
        for x in range(60,109): f.VID.add((x,y))
    for i in range(5): x=59+i*12; f.R(x,49,x+2,B,ROJ[2]); f.R(x,49,x,B,ROJ[0]); f.R(x+2,49,x+2,B,ROJ[4])
    for y in(49,60,71,82): f.R(59,y,109,y+1,ROJ[2]); f.R(59,y,109,y,ROJ[1])
    for i in range(4):
        x=62+i*12; f.G(x,85,x+8,B-2,ROJ,.32,.25,.2,.02); f.R(x,85,x+8,85,ROJ[4]); f.R(x,B-3,x+8,B-3,ROJ[1]); f.R(x,85,x,B-3,ROJ[4]); f.R(x+8,85,x+8,B-3,ROJ[1])
        for y in range(90,B-4,5): f.R(x+1,y,x+7,y,ROJ[3])
    f.R(82,96,83,101,'f4f7f9'); f.R(86,96,87,101,'f4f7f9')
    # ala derecha: letrero, escudo y mural
    f.muro(118,56,W-3,B,P0); f.zinc(115,44,W-1,51,0,3); f.R(115,53,W-1,54,ROJ[2]); f.sombra(118,W-3,55,5,.66)
    for y in range(58,82):                                         # escudo propio: casco, hachas y cinta
        for x in range(127,151):
            d=math.hypot(x-138.5,y-69.5)
            if d<11.5: f.px(x,y,ROJ[2] if d>9.6 else ('ffd95a' if d>8.6 else 'fffdf4'))
    f.dib('....yyy....\n...rrrrr...\n..rrrrrrr..\n.rrrywyrrr.\n.rrrywyrrr.\nRRRRRRRRRRR\n..g.....g..\n.g..ooo..g.\n...oyyyo...\n....oyo....',133,64,{'y':c('ffd95a'),'r':c('e8402f'),'w':c('ffffff'),'R':c('8f1a18'),'g':c('6f7f8c'),'o':c('ff8a30')})
    f.R(120,83,156,91,AZU[4]); f.G(120,83,156,90,AZU,.25,.3,.3,.01); f.txt('BOMBEROS',138-f.ancho('BOMBEROS',L3)//2,85,'ffffff',None,L3); sombralet(f,122,155,91)
    f.R(120,94,156,B-3,'3a2a20')                                   # mural de fuego
    for y in range(95,B-3):
        for x in range(121,156):
            u=(x-121)/34; h=.55+.25*math.sin(x*.55)+.15*math.sin(x*1.3+1); v=(y-95)/21
            f.px(x,y,ramp(['fff2a0','ffc23a','f27a20','c23418','5a1d1a','2c2436'],min(.99,max(0,1.05-(v+.05)/h*.75))+r(.04)) if u>.38 else ramp(['8fd0e8','5a9cc8','37689a','27466e'],.1+.6*v+r(.04)))
    for x0,x1,y0,y1,k in((122,133,104,111,ROJ),(134,138,101,111,ROJ)): f.G(x0,y0,x1,y1,k,.1,.35,.2); f.R(x0,y0,x1,y0,ROJ[0])
    f.R(135,102,137,105,'bfe4f5'); f.R(122,107,138,107,'fffdf4'); f.R(123,102,133,102,'dfe6ea'); [f.px(x,103,'8f9aa3') for x in range(123,134,2)]; f.R(135,99,136,100,'5aa0f0'); f.R(121,112,139,112,NEG[3])
    for x in(125,135): f.R(x-2,111,x+2,114,NEG[3]); f.R(x-1,110,x+1,115,NEG[3]); f.R(x-1,112,x+1,113,'dfe6ea')
    f.R(129,99,133,101,'8f9aa3'); f.R(132,99,134,100,'dfe6ea')
    for i in range(16): f.px(135+i,100-round(5*math.sin(i/15*2.2))+i//4,'d8f2ff'); f.px(135+i,101-round(5*math.sin(i/15*2.2))+i//4,'8fc8e8')
    f.camara(150,57); f.aplique(54,58); f.aplique(111,58)
    f.G(116,56,117,B,P0,.7,.1,.2)
    fin(f,W,56,B); f.G(56,B+1,112,B+2,GRC,.1,.3,.3); return f,[(122,83,155,91)]
# 32 ---------------------------------------------------------------
def bus(f,x,y,ks,ks2):                                             # bus interurbano propio
    f.R(x,y,x+61,y+25,ks[4]); f.G(x+1,y+1,x+60,y+24,ks,.08,.2,.45,.01); f.R(x+2,y,x+59,y,'ffffff')
    for q in range(14):
        a=x+20+q*2; f.R(a,y+15-q//3,min(x+60,a+9),y+24,ks2[1+(q%3==0)])
    f.G(x+3,y+4,x+48,y+12,VI,.35,.3,.3); [f.R(a,y+4,a,y+12,'10233a') for a in range(x+11,x+48,8)]
    for k in range(8): f.px(x+20-k,y+4+k,'bfe4f5'); f.px(x+36-k,y+4+k,'bfe4f5')
    f.vidrio(x+51,y+4,x+60,y+15,.2,1); f.R(x+58,y+18,x+60,y+20,'fff3b0'); f.R(x+1,y+18,x+2,y+20,'ff5a4a'); f.R(x+20,y+1,x+40,y+2,ks2[2])
    f.R(x,y+24,x+61,y+25,'2a2d34')
    for a in(x+12,x+47):
        for j in range(-5,6):
            for i in range(-5,6):
                d=math.hypot(i,j)
                if d<5.4: f.px(a+i,y+25+j,'15171c' if d>3 else ('c4d0d8' if d>1.2 else '53616d'))
def taxi(f,x,y):
    f.dib('.......yyyyyyyy.........\n.....yYvvvvYvvvY........\n....yYvvvvvYvvvvY.......\n.yyyyyyyyyyyyyyyyyyyyyy.\nyyyyyyyyyyyyyyyyyyyyyyyL\nRyyyyyyyyyyyyyyyyyyyyyyO\nOOOOOOOOOOOOOOOOOOOOOOOO\n.OOkkkkOOOOOOOOOOkkkkOO.\n...kwwk..........kwwk...\n....kk............kk....',x,y,{'y':c('ffd23a'),'Y':c('e0a312'),'O':c('c98a10'),'v':c('4a7ea8'),'L':c('fff6c8'),'R':c('ff5a4a'),'k':c('15171c'),'w':c('b4c0c8')})
    f.R(x+10,y-2,x+15,y-1,'2a2d34'); f.R(x+10,y-2,x+15,y-2,'fff3c0')
def terminal():
    W,H=192,104; f=Fa(W,H,632); B=95
    copa(f,20,20,15,14,seed=8); tronco(f,19,30,50,3); copa(f,176,24,13,14,seed=9); tronco(f,175,36,50,3)
    # anden techado
    f.G(4,42,122,B,['fffaf0','efe6d2','d6c8ac','b3a283'],.05,.25,.25,.02); f.G(4,78,122,B,['6fc0c8','3f95a4','2a6f80','1c4d5c'],.15,.3,.3,.02); f.R(4,77,122,77,'ffffff')
    f.vidrio(12,50,34,66,.25,1); f.R(11,49,35,49,'ffffff'); f.R(23,50,23,66,'dfe6ea'); f.R(11,67,35,67,'dfe6ea')
    f.R(84,50,118,71,'174a88'); f.G(85,51,117,70,AZU,.45,.2,.2,.01); f.txt('SALIDAS',101-f.ancho('SALIDAS',L3)//2,53,'ffd95a',None,L3)
    for i in range(3): f.R(87,60+i*4,97,61+i*4,'ffffff'); f.R(100,60+i*4,106,61+i*4,'9ee0c0'); f.R(109,60+i*4,114,61+i*4,'ffb070')
    for y in range(51,71):
        for x in range(85,118): f.LUZ.add((x,y))
    f.zinc(0,29,126,38,0,3,('e8edf0','b9c4cc','8b98a3','66737f','47535e','2f3943')); f.R(0,41,126,42,'2f3943'); f.sombra(4,122,43,7,.55)
    for x in(5,63,119): f.R(x,42,x+2,B,GRF[2]); f.R(x,42,x,B,GRF[0]); f.R(x+2,42,x+2,B,GRF[4])
    for x in(30,92): f.R(x-6,42,x+6,43,'fff9dc'); f.LUZ|={(a,b) for a in range(x-6,x+7) for b in(42,43)}
    for i,x in enumerate((36,72,108)): pass
    bus(f,8,63,P0,['ffc27a','f08a34','d0641c','a04a14','6d300c'])
    f.R(74,84,116,86,MAD[1]); f.R(74,84,116,84,MAD[0]); f.R(74,89,116,90,MAD[2]); [f.R(x,86,x+1,B,GRF[2]) for x in(77,95,113)]
    for y in range(76,84): f.mul(84,y,1)
    f.dib('.rrr.\nr...r\nrrrrr\nrRrRr\nrrrrr\nrrrrr',78,78,{'r':c('c92a20'),'R':c('ff8a7a')}); f.dib('..bb..\n.b..b.\nbbbbbb\nbBBBBb\nbbbbbb',102,79,{'b':c('174a88'),'B':c('7fb8f0')})
    # casa de ladrillo con el arco
    f.G(126,46,W-3,B,LADR,.18,.35,.15,.04)
    for y in range(46,B+1):
        for x in range(126,W-2):
            if (y-46)%4==3: f.mul(x,y,(1.13,1.16,1.2))
            elif (x+((y-46)//4%2)*4)%8==0: f.mul(x,y,(1.1,1.13,1.17))
    f.G(126,44,W-3,51,P0,.0,.35,.3,.01); f.G(126,89,W-3,B,P0,.1,.35,.4,.02); f.zinc(123,30,W-1,39,0,3); f.R(123,42,W-1,43,P0[1]); f.sombra(126,W-3,44,5,.66)
    f.G(137,52,163,B,P0,.02,.35,.2,.01)
    def den(x,y): f.px(x,y,ramp(['ffe9b0','d8a35a','7a4a28'],.2+.5*(y-60)/30+r(.03))); f.VID.add((x,y))
    arco(f,142,158,68,P0,3,den); f.G(142,69,158,B,['ffe9b0','d8a35a','8a5a33','4a3022'],.2,.15,.55,.03)
    for y in range(69,B+1):
        for x in range(142,159): f.VID.add((x,y))
    f.R(144,76,156,86,'8a5a33'); f.R(144,76,156,76,'f0c088'); asoma(f,'guia_museo',150,64,75,24)
    f.R(136,52,164,52,'ffffff'); f.R(164,53,164,B,P0[3]); f.R(168,60,184,74,GRI[4]); f.vidrio(170,62,182,72,.25,1); f.R(176,62,176,72,'dfe6ea'); f.R(167,75,185,76,'ffffff')
    # portico con el letrero
    f.R(128,18,130,B,GRF[2]); f.R(128,18,128,B,GRF[0]); f.R(130,18,130,B,GRF[4])
    f.R(96,3,186,23,'0b1c36'); f.G(97,4,185,22,['4a86c8','2364a8','174a88','0f3060'],.25,.3,.35,.01); f.R(96,3,186,3,'9cc8f0')
    f.R(98,5,112,21,'0f3060'); f.dib('.wwwwwwwww.\nwbbbwbbbbbw\nwbbbwbbbbbw\nwwwwwwwwwww\nwwwwwwwwwyw\n.kk.....kk.',100,10,{'w':c('ffffff'),'b':c('4a7ea8'),'y':c('ffd95a'),'k':c('121318')})
    f.txt('TERMINAL',115,6,'ffffff','0b1c36',L5) if f.ancho('TERMINAL')<70 else print('term',f.ancho('TERMINAL')); f.txt('DE BUSES',115,15,'ffe08c',None,L3); f.R(150,17,182,18,'ff9f3a')
    f.R(181,24,183,45,GRF[3]); f.camara(168,53); f.aplique(133,60)
    taxi(f,60,84+2)
    fin(f,W,46,B,(139,161)); return f,[(96,3,186,23)]
# 33 ---------------------------------------------------------------
def registro():
    W=144; f=Fa(W,84,633); B=75
    f.muro(2,6,W-3,40,CEL2); f.G(2,36,W-3,B,PIZ,.22,.3,.15,.02)
    f.R(0,2,W-1,5,CEL2[0]); f.R(0,2,W-1,2,'ffffff'); f.R(0,5,W-1,5,CEL2[3]); f.sombra(2,W-3,6,4,.76); f.R(2,33,W-3,35,PIZ[3]); f.R(2,33,W-3,33,PIZ[1])
    for y in(42,49,56,63,70): f.R(2,y,W-3,y,PIZ[3]); f.R(2,y+1,W-3,y+1,PIZ[1])
    def ven(a,b):                                                 # ventanal con antepecho blanco y celosia
        f.R(a-4,40,b+4,66,'ffffff'); f.G(a-4,41,b+4,66,P0,.0,.25,.3,.01); f.R(b+4,40,b+4,66,P0[3]); f.R(a-1,43,b+1,61,PIZ[4])
        for y in range(44,61):
            for x in range(a,b+1): f.px(x,y,ramp(['ffffff','e8eef2','c4d0d8','8fa0ae'],(.0,.25,.75)[(y-44)%3]+.12*(x-a)/(b-a))); f.VID.add((x,y))
        f.R((a+b)//2,44,(a+b)//2,60,'8fa0ae'); f.R(a-4,66,b+4,66,P0[4]); [f.mul(x,67,.8) for x in range(a-3,b+6)]
    ven(10,40); ven(100,132)
    # portal con pilastras redondas
    f.G(48,26,78,B,PIZ,.45,.3,.15,.02); f.R(48,26,78,26,PIZ[0]); f.R(48,27,78,27,PIZ[1])
    for x in(50,71):
        for i in range(6):
            for y in range(34,B+1): f.px(x+i,y,ramp(CEL2,(.35,.05,.0,.25,.55,.9)[i]+r(.02)))
        f.R(x-1,31,x+6,33,CEL2[1]); f.R(x-1,31,x+6,31,'ffffff'); f.R(x-1,B-3,x+6,B,CEL2[2])
    f.R(57,35,69,B,'1d232b'); f.vidrio(58,36,68,B-1,.2,1); f.R(60,47,66,52,'ffffff'); f.R(61,48,65,48,'3a5a78'); f.R(61,50,64,50,'8f9aa3')
    for y in range(38,B,5): f.R(58,y,63,y,GRC[2]); f.px(63,y,GRC[4])
    f.R(58,36,58,B-1,GRC[1]); f.R(63,36,63,B-1,GRC[3])
    f.R(56,B,70,B,'cfd4d8')
    t='REGISTRO CIVIL'; w=f.ancho(t); print('reg',w); f.R(22,10,122,23,PIZ[4]); f.G(23,11,121,22,PIZ,.62,.2,.2,.01); f.R(22,10,122,10,CEL2[0]); f.txt(t,72-w//2,13,'ffffff','24303f'); sombralet(f,22,122,23)
    f.R(82,43,95,56,'8f9aa3'); f.G(82,43,94,55,GRC,.05,.3,.3,.01); f.R(84,45,88,49,'2364b0'); f.R(86,46,86,48,'ffffff'); f.R(90,46,93,46,'59636f'); f.R(90,48,92,48,'59636f'); f.R(84,51,92,51,'59636f'); f.R(84,53,90,53,'8f9aa3')
    f.R(83,60,93,72,'fffdf4'); f.R(83,60,93,61,'e8402f'); f.R(85,64,91,64,'59636f'); f.R(85,66,90,66,'59636f'); f.R(85,68,91,68,'59636f'); f.R(85,70,88,70,'59636f')
    f.aire(8,16-2) if False else None; f.camara(128,10); f.aplique(80,27); f.aplique(42,27); macetero(f,17,B-5,'ffd95a',16); macetero(f,108,B-5,'e8402f',16)
    fin(f,W,6,B,(48,78)); return f,[(22,10,122,23)]
# 37 ---------------------------------------------------------------
def cieloraso():
    W,H=144,120; f=Fa(W,H,637); B=111
    copa(f,124,60,22,24,ks=('d8ec86','98c654','5a9a40','336e32','1d4a26'),seed=12); 
    f.muro(2,66,83,B,CRE); f.G(2,100,83,B,BEI,.3,.3,.2,.02); f.R(2,99,83,99,'ffffff')
    for y in range(6,66):                                          # segundo piso de madera, con tijeral
        lim=5+round(16*abs(x_)/1) if False else 0
        for x in range(2,84):
            if y>=8+round(17*abs(x-42)/41): f.px(x,y,ramp(MIEL,(.12,.22,.30,.62)[(y)%4]+.22*(x-2)/82+r(.05)))
    frente2(f,2,42,83,3,20,MIEL,3); f.G(0,64,86,68,MIEL,.4,.3,.35,.03); f.R(0,64,86,64,MIEL[0]); f.sombra(2,83,69,5,.6)
    for a in(12,54):                                              # ventanas de cuarterones
        f.R(a-3,37,a+20,59,MIEL[4]); f.R(a-2,38,a+19,58,MIEL[1]); f.R(a-2,38,a+19,38,MIEL[0]); f.vidrio(a,40,a+17,56,.25,0)
        for x in(a+5,a+6,a+11,a+12): f.R(x,40,x,56,MIEL[1 if x%2==a%2 else 3])
        for y in(45,51): f.R(a,y,a+17,y,MIEL[2])
        f.R(a-5,34,a+22,36,TERR[1]); f.R(a-5,34,a+22,34,TERR[0]); macetero(f,a,58,'ff6f9f',18)
    for y in range(24,33):                                        # luna del cielo raso, redonda
        for x in range(37,48):
            if math.hypot(x-42,y-28)<4.8 and math.hypot(x-44.6,y-26.8)>3.6: f.px(x,y,'fff3b0'); f.LUZ.add((x,y))
    for a in(10,):
        f.ventana(a,76,a+17,91,MIEL,1,2,'fffaf0')
    f.puerta(41,78,54,B,MIEL,1,MIEL); f.vidrio(44,81,51,90,.2,1); dintel(f,36,59,69,MIEL)
    f.R(60,74,81,89,'0f3060'); f.G(61,75,80,88,['4a86c8','2364a8','174a88','0f3060'],.4,.3,.3,.01); f.txt('CIELO',71-f.ancho('CIELO',L3)//2,76,'ffffff',None,L3); f.txt('RASO',71-f.ancho('RASO',L3)//2,83,'ffe08c',None,L3); f.R(60,74,81,74,'9cc8f0'); sombralet(f,60,81,89)
    # porton naranjo entre pilares de ladrillo claro
    for x in(84,132):
        f.G(x,66,x+9,B,['fff2d6','ead4aa','cbb083','a08657'],.08,.5,.15,.02)
        for y in range(69,B,4): f.R(x,y,x+9,y,'cbb083'); [f.mul(q,y+1,1.05) for q in range(x,x+10)]
        f.R(x-1,63,x+10,65,'fffaf0'); f.R(x-1,65,x+10,65,'cbb083')
    f.R(94,72,131,B,MIEL[4]); 
    for x in range(95,131):
        for y in range(74,B): f.px(x,y,ramp(['ffc27a','f09a44','d57a24','a85914','6d380c'],(.1,.25,.4,.85)[(x-95)%4]+.12*(y-74)/40+r(.03)))
    for y in(74,92,B-2): f.R(95,y,130,y+1,'d57a24'); f.R(95,y,130,y,'ffc27a')
    f.R(112,72,113,B,MIEL[4]); f.R(109,88,110,94,'2a2d34')
    f.farol(86,72); f.farol(134,72); f.camara(76,70); f.aplique(33,78)
    fin(f,W,70,B,(38,57)); f.G(94,B+1,131,B+2,GRC,.1,.3,.3); return f,[(60,74,81,89)]
# 38 ---------------------------------------------------------------
def guatero():
    W=160; f=Fa(W,92,638); B=83; RO=['f6e2d6','e6c8b8','ceaa98','aa8474','7d5d50']
    f.muro(2,16,W-3,B,RO); f.G(2,76,W-3,B,RO,.5,.3,.2,.02); f.zinc(0,2,W-1,8,0,3); f.viga(0,11,W-1,16,AMA); f.sombra(2,W-3,17,6,.62)
    for i,(x,y,h) in enumerate(((6,24,15),(31,44,10),(150,22,14),(148,44,16))): # postigos sueltos de adorno
        f.R(x,y,x+7,y+h,CAF[4]); f.G(x+1,y+1,x+6,y+h-1,CAF,.2,.3,.25,.04); [f.R(x+2,q,x+5,q,CAF[3]) for q in range(y+3,y+h-1,3)]; [f.mul(x+8,q,.8) for q in range(y+1,y+h+1)]
    t='BAR'; f.txt('BAR EL GUATERO',84-f.ancho('BAR EL GUATERO')//2,24,'2a1c18','fff0e4')
    print('gua',f.ancho('BAR EL GUATERO'))
    f.R(52,18,54,20,'0000'+'00') if False else None
    # guatero rojo con tapa, de emblema
    f.R(17,22,29,38,CAF[4]) if False else None
    f.dib('....kkk....\n....krk....\n.....r.....\n..rrrrrrr..\n.rRRrrrrrd.\n.rRrwrwrrd.\n.rRrwrwrrd.\n.rrrwrwrrd.\n.rrrwrwrrd.\n.rrrwrwrrd.\n.rrrrrrrdd.\n..rrrrrdd..\n...ddddd...',16,22,{'k':c('2a2d34'),'r':c('d93a30'),'R':c('ff8a7a'),'w':c('ffc8b8'),'d':c('8f1a18')})
    f.puerta(12,46,25,B,MAD,2,MAD); dintel(f,7,30,38,MAD)
    # toldo gris y terraza
    for a in(62,92): f.R(a-3,45,a+17,B,CAF[3]); f.R(a-3,45,a+17,45,CAF[1]); f.G(a,48,a+14,B-1,['ffd98a','c98a3e','6a4020','2c1a12'],.15,.2,.55,.03); [f.R(q,48,q,B-1,CAF[3]) for q in(a+4,a+10)]; f.R(a,60,a+14,60,CAF[3]); [f.VID.add((x,y)) for y in range(48,B) for x in range(a,a+15)]
    for y in range(36,45):
        for x in range(50-(y-36)//2,119+(y-36)//2): f.px(x,y,ramp(['d8dee2','a3aeb6','707c86','4a545e'],(.15 if (x//6)%2 else .55)+.04*(y-36)+r(.03)))
    for x in range(46,123): f.px(x,45,'e6ebee' if (x//3)%2 else '707c86')
    f.sombra(46,122,46,5,.6); f.R(47,46,48,B,NEG[2]); f.R(120,46,121,B,NEG[2])
    for x in(66,96):                                              # ampolletas colgando
        for i in range(-14,18,5): f.R(x+i,46,x+i,47,'fff3b0'); f.LUZ|={(x+i,46),(x+i,47)}
    for x0 in(56,88):                                              # mesas
        f.R(x0+6,69,x0+19,70,MAD[0]); f.R(x0+6,70,x0+19,71,MAD[3]); f.R(x0+12,71,x0+13,B,NEG[2]); f.R(x0,64,x0+1,B,NEG[3]); f.R(x0,74,x0+6,75,NEG[1]); f.R(x0+6,75,x0+6,B,NEG[3]); f.R(x0+24,64,x0+25,B,NEG[3]); f.R(x0+19,74,x0+25,75,NEG[1]); f.R(x0+19,75,x0+19,B,NEG[3])
        f.R(x0+9,65,x0+10,68,'ffe08c'); f.R(x0+9,65,x0+10,65,'ffffff'); f.R(x0+15,66,x0+16,68,'e8402f')
    f.R(47,72,49,72,NEG[1]); 
    for x in range(48,122,4):
        if not 80<=x<=88: f.R(x,72,x,B,NEG[2])
    for a,b in((48,80),(88,121)): f.R(a,72,b,72,NEG[0]); f.R(a,B-2,b,B-2,NEG[2])
    # puerta del bar abierta, atril y parra
    f.puerta(128,46,143,B,CAF,2,CAF,2); dintel(f,123,148,38,CAF); f.R(136,54,143,62,'ffdf9a'); aviso(f,113,64,('ffd95a','fff3cd','9ee0c0','ff9f8a')) if False else None
    macetero(f,30,78,'ff9fc0',12); macetero(f,147,78,'ffd95a',9); f.aplique(33,30); f.aplique(124,48) if False else None; f.camara(141,18); f.tarjetas(146,64)
    fin(f,W,17,B,(125,147)); return f,[(40,22,128,32)]
# 39 ---------------------------------------------------------------
def nana():
    W=144; f=Fa(W,100,639); B=91
    f.muro(2,34,W-3,B,CRE); f.G(2,82,W-3,B,TER,.25,.35,.2,.02); f.R(2,81,W-3,81,'ffffff'); f.viga(0,31,W-1,34,TERR); f.sombra(2,W-3,35,5,.7)
    for a in(12,112): f.ventana(a,56,a+15,73,TUR,0,2,'fffaf0'); macetero(f,a,76,'ffd95a',16)
    puertaarco(f,64,79,64,B,['e0a468','bd7f45','96602f','6d421e','472a12'],0); f.R(68,70,75,77,'2c1a12'); f.R(69,71,74,76,'ffdf9a'); [f.VID.add((x,y)) for x in range(69,75) for y in range(71,77)]; f.R(71,71,72,76,'6d421e')
    # azulejo del letrero
    f.R(35,54,57,76,'174a88'); f.G(36,55,56,75,P0,.0,.2,.2,.01); [f.R(x,55,x,75,'e5dfd2') for x in(42,49)]; [f.R(36,y,56,y,'e5dfd2') for y in(62,69)]
    f.txt('LA',46-f.ancho('LA',L3)//2,57,'2364b0',None,L3); f.txt('ÑAÑA',47-f.ancho('ÑAÑA',L3)//2,67,'c92a7c',None,L3)
    for x,y in((37,56),(54,56),(37,73),(54,73)): f.R(x,y,x+1,y+1,'3a86d8')
    sombralet(f,35,57,76)
    f.R(88,58,103,73,MAD[3]); f.G(89,59,102,72,NEG,.3,.2,.2); f.R(91,61,100,61,'ffd95a'); f.R(91,64,98,64,'fff3cd'); f.R(91,67,99,67,'9ee0c0'); f.R(91,70,96,70,'ff9f8a')
    # buganvilia que cubre todo el muro
    for cx,cy,rx,ry,s in((22,28,24,18,21),(52,20,26,18,22),(88,22,28,19,23),(122,30,22,18,24)): copa(f,cx,cy,rx,ry,flor=FLO,seed=s,d0=.62)
    random.seed(77)
    for _ in range(26):                                           # guias que cuelgan
        x=random.randint(4,138); n=random.randint(4,13); y=40
        if 62<x<82: n=min(n,8)
        for j in range(n): f.px(x+round(math.sin(j*.7)),y+j,ramp(FLO,random.uniform(.05,.7)) if random.random()<.6 else ramp(HO,random.uniform(.2,.7)))
    for _ in range(40): x=random.randint(4,138); f.px(x,B-random.randint(0,1),ramp(FLO,random.uniform(0,.5)))
    tronco(f,4,44,B,3); f.aplique(83,60); f.aplique(58,58) if False else None
    fin(f,W,60,B,(60,83)); return f,[(35,54,57,76)]
N3={'facade_bomberos_vicuna':bomberos,'facade_terminal_vicuna':terminal,'facade_registro_civil_vicuna':registro,'facade_hostal_cieloraso_vicuna':cieloraso,'facade_bar_guatero_vicuna':guatero,'facade_hostal_nana_vicuna':nana}
NOM3=['31 CUERPO DE BOMBEROS','32 TERMINAL DE BUSES','33 REGISTRO CIVIL','37 HOSTAL CIELO RASO','38 BAR EL GUATERO','39 HOSTAL LA ÑAÑA']
def lamina(N,nom,filas,sal,ancho):
    from PIL import ImageDraw,ImageFont
    V=[]; 
    for n,g in N.items(): fa,l=g(); V.append(fa.variantes(D+n,l))
    Z=4; F=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',24); h=Image.new('RGB',(ancho,1900),(131,133,138)); d=ImageDraw.Draw(h); y=10
    for fila in filas:
        alto=max(V[i][0].height for i in fila)*Z; x=16
        for i in fila: g=V[i][0].resize((V[i][0].width*Z,V[i][0].height*Z),0); h.paste(g,(x,y+alto-g.height),g); d.text((x+4,y+alto+2),nom[i],font=F,fill='white'); x+=g.width+36
        y+=alto+46
    h=h.crop((0,0,ancho,y+6)); h.save(sal); print(h.size)
if __name__=='__main__': lamina(N3,NOM3,((0,1),(2,3),(4,5)),'Reports/QA_Capturas/18_fachadas_barrio_a.png',1500)
