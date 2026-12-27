# Fachadas 24-30, 35 y 36: hoteles, hostales, restaurantes, correo y optica, segun las fotos de hoy. Nombres inventados.
import sys; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from mistral import *
BEI=['f6e6cb','e4cda8','cdb189','ab8d67','866b4c']; CRM=['fff8e2','f8eccb','ead9ae','cdb888','a18c60']; TERR=['c9694a','a84a30','873622','632518','43170f']
OLI=['d8c79c','bfaa7a','a18b5e','7d6a45','5a4b30']; CHO=['7a5a48','5a3f32','402b22','2b1c16','1b110d']; ROS=['ffdccb','f6c0aa','e7a28c','c57f6b','985c4c']; CAR=['f2808a','d94a58','bb2c3e','8f1c2d','62111f']; VDE=['8ff0b8','3fc07c','1f9a5c','147043','0b4a2c']
COB=('ffd9bd','e9b08c','cf8f6b','ae6f4f','8a5139','62382a')
def placa(f,x0,y0,x1,y1,ks,t,col,som=None,F=L3,dy=0,borde=None):
    f.R(x0,y0,x1,y1,borde or ks[-1]); f.G(x0+1,y0+1,x1-1,y1-1,ks,.1,.25,.3,.015); f.R(x0+1,y0,x1-1,y0,ks[0]); f.R(x0+1,y1+1,x1,y1+1,'4a4038') if False else None
    for x in range(x0+1,x1+2): f.mul(x,y1+1,.74); f.mul(x,y1+2,.88)
    w=f.ancho(t,F); h=7 if F is L5 else 5; 
    if w>x1-x0-2: print('LARGO',t,w,x1-x0-2)
    f.txt(t,(x0+x1+1)//2-w//2,y0+(y1-y0+1-h)//2+dy,col,som,F)
def aviso(f,x,y,lineas,marco=MAD):                             # pizarra de atril
    f.R(x,y,x+11,y+16,marco[1]); f.R(x,y,x+11,y,marco[0]); f.R(x+11,y,x+11,y+16,marco[3]); f.G(x+1,y+1,x+10,y+14,NEG,.3,.2,.2)
    for i,k in enumerate(lineas): f.R(x+2,y+3+i*3,x+2+(7,5,6,4)[i],y+3+i*3,k)
    f.R(x-1,y+15,x,y+20,marco[3]); f.R(x+11,y+15,x+12,y+20,marco[4])
def macetero(f,x,y,flor='e8402f',w=12):                         # jardinera rectangular actual
    for i in range(w+2):
        for j in range(6):
            if random.random()<.86-.07*j: f.px(x-1+i,y-1-j,ramp(['b8e07a','6fae45','3c8034','1f5426'],.15+.13*(5-j)+r(.15)))
    for _ in range(w//2): a,b=random.randint(x,x+w-1),y-random.randint(2,6); f.px(a,b,flor); f.px(a+1,b,flor)
    f.G(x,y,x+w-1,y+5,GRI,.05,.35,.4); f.R(x,y,x+w-1,y,'ffffff'); f.R(x,y+5,x+w-1,y+5,GRI[4])
def reja(f,x0,y0,x1,y1,k=FI):                                    # reja forjada liviana
    for x in range(x0,x1+1,3):
        for y in range(y0,y1+1): f.px(x,y,ramp(k,.35+.3*(y-y0)/(y1-y0)))
    for y in (y0,y1,(y0+y1)//2): f.R(x0,y,x1,y,k[2])
def balcon(f,x0,x1,y,h=9):
    f.R(x0-1,y+h,x1+1,y+h+1,TERR[2]); f.R(x0-1,y+h,x1+1,y+h,TERR[0]); reja(f,x0,y,x1,y+h-1); f.R(x0-1,y,x1+1,y,FI[1])
    for x in range(x0+1,x1,3): f.px(x+1,y+3,FI[1]); f.px(x+1,y+6,FI[2])
    for x in range(x0,x1+1): f.mul(x,y+h+2,.75); f.mul(x,y+h+3,.88)
def puertaarco(f,x0,x1,y0,y1,ks=TERR,luz=1):                     # puerta de medio punto con abanico; y0=arranque
    cx=(x0+x1)/2; R0=(x1-x0)/2
    def dentro(x,yy): f.px(x,yy,ramp(VI,.35+.3*(x-x0)/(x1-x0)+r(.03))); f.VID.add((x,yy))
    arco(f,x0,x1,y0,ks,3,dentro)
    import math
    for a in range(30,180,30):
        for q in range(2,int(R0)): f.px(round(cx+q*math.cos(math.radians(a))),round(y0-q*math.sin(math.radians(a))),ks[1])
    f.R(x0-3,y0+1,x1+3,y1,ks[2]); f.R(x0-3,y0+1,x0-3,y1,ks[0]); f.R(x1+3,y0+1,x1+3,y1,ks[4]); f.R(x0,y0,x1,y0+1,ks[1]); f.R(x0-1,y0+2,x1+1,y1,'1b1210')
    m=(x0+x1)//2
    for a,b in((x0,m-1),(m+1,x1)):
        f.G(a,y0+2,b,y1,ks,.22,.3,.25,.03); H2=(y1-y0)*55//100
        if luz:
            f.vidrio(a+1,y0+4,b-1,y0+H2,.2,0)
            for y in range(y0+4+4,y0+H2,5): f.R(a+1,y,b-1,y,ks[1])
        f.R(a+1,y0+H2+3,b-1,y0+H2+3,ks[4]); f.R(a+1,y1-3,b-1,y1-3,ks[0]); f.R(b-1,y0+H2+3,b-1,y1-3,ks[1]); f.R(a+1,y0+H2+3,a+1,y1-3,ks[4])
    f.px(m-2,y0+(y1-y0)*6//10,'ffd76a'); f.R(x0-3,y1,x1+3,y1,'cdbfa9')
def dintel(f,x0,x1,y,ks=CHO):                                    # dintel moldurado
    f.R(x0,y,x1,y,ks[0]); f.R(x0,y+1,x1,y+1,ks[1]); f.R(x0+1,y+2,x1-1,y+2,ks[2]); f.R(x0+2,y+3,x1-2,y+4,ks[2]); f.R(x0+2,y+4,x1-2,y+4,ks[3])
    for x in range(x0+2,x1-1): f.mul(x,y+5,.8)
def damero(f,x0,y0,x1,y1):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): f.px(x,y,'e6e1d6' if ((x-x0)//3+(y-y0)//2)%2 else '2a2d34'); f.VID.add((x,y))
# 24 ---------------------------------------------------------------
def viento():
    W=160; f=Fa(W,100,624)
    f.muro(2,36,157,91,BEI)
    for y in range(40,82,7):                                      # bloque a la vista, muy suave
        for x in range(2,158): f.mul(x,y,.955)
        for x in range(4+((y//7)%2)*7,157,14):
            for q in range(7): f.mul(x,y+q,.965)
    f.G(2,82,157,91,OLI,.15,.3,.25,.02); f.R(2,81,157,81,BEI[0]); f.R(2,82,157,82,OLI[3])
    f.zinc(0,20,60,31,0,3); f.zinc(99,20,159,31,0,3); 
    for a,b in((0,61),(98,159)): f.viga(a,32,b,37,['ffffff','f4efe4','ddd4c2','b5a992']); f.sombra(max(2,a),min(157,b),38,6,.62)
    f.muro(60,2,99,91,BLA); f.viga(57,0,102,4,['ffffff','f4efe4','ddd4c2','b5a992']); f.sombra(60,99,5,4,.7)
    for y in range(5,92): f.mul(99,y,.80); f.mul(98,y,.9); f.mul(100,y,.72) if y>37 else None; f.mul(101,y,.86) if y>37 else None
    f.ventana(71,9,88,23,TERR,0,2,'f7f2e6'); balcon(f,66,93,18,9)
    placa(f,62,34,97,51,BLA,'VIENTO TIBIO',['cf7426','9a5318'],None,L3,3,'b5a992') if f.ancho('VIENTO TIBIO',L3)<33 else None
    f.R(61,33,98,51,'b5a992'); f.G(62,34,97,50,BLA,.02,.15,.15,.01); f.R(61,33,98,33,'ffffff'); 
    for x in range(62,100): f.mul(x,52,.75); f.mul(x,53,.88)
    for t,y,k in(('VIENTO',35,TERR[1]),('TIBIO',43,TERR[1])): f.txt(t,80-f.ancho(t)//2,y,k,None,L5) if f.ancho(t)<36 else print('x',t,f.ancho(t))
    f.puerta(70,59,89,91,['e0a468','bd7f45','96602f','6d421e','472a12'],2,TERR); dintel(f,65,94,53,TERR)
    f.vidrio(73,62,76,74,.25,0); f.vidrio(83,62,86,74,.25,0)
    for a in(18,40,112,134):
        f.ventana(a,52,a+13,74,TERR,1,2,'d3c0a8'); dintel(f,a-5,a+18,44,TERR)
    placa(f,28,33,28+27,33+0,BLA,'',None) if False else None
    f.farol(60,56) if False else None
    f.farol(61,58); f.farol(94,58); f.camara(103,40); aviso(f,102,75,('ffd95a','fff3cd','9ee0c0','ff9f8a')); macetero(f,5,86,'ff9fc0',9); macetero(f,146,86,'ffd95a',9)
    for i in range(4): f.dib('.Y.\nYYY\nY.Y',68+i*6,28,{'Y':c('f0ae2a')}) if False else None
    fin(f,W,36,91,(66,93)); return f,[(61,33,98,51)]
# 25 ---------------------------------------------------------------
def siesta():
    W,H=176,132; f=Fa(W,H,625); f.muro(2,12,W-3,123,CRM); f.G(2,112,W-3,123,OLI,.10,.3,.3,.02); f.R(2,111,W-3,111,CRM[0]); f.R(2,112,W-3,112,OLI[3])
    f.zinc(0,0,W-1,6,0,2); f.viga(0,8,W-1,14,TERR); f.sombra(2,W-3,15,7,.58)
    f.viga(0,60,W-1,66,TERR); f.R(0,61,W-1,61,TERR[0]); f.sombra(2,W-3,67,6,.62)
    for i in range(6):                                             # pilastras
        x=2+i*33; f.G(x,15,x+5,123,TERR,.18,.45,.12,.02); f.R(x,15,x,123,TERR[0]); f.R(x+5,15,x+5,123,TERR[4]); f.R(x-1,56,x+6,59,TERR[1]); f.R(x-1,118,x+6,123,TERR[3]); f.R(x-1,118,x+6,118,TERR[0]); f.R(x-1,68,x+6,70,TERR[1])
        for y in range(67,118): f.mul(x+6,y,.84)
        for y in range(15,56): f.mul(x+6,y,.84)
    for i in range(5):
        x=14+i*33; puertaarco(f,x,x+13,31,55,TERR); balcon(f,x-5,x+18,44,10)
        if i==2:
            puertaarco(f,x,x+13,87,123,TERR,0); f.G(x,89,x+13,122,['7a5236','4a2f1e','2a1a12','1b1210'],.2,.3,.5); f.R(x+3,97,x+10,112,'ffdf9a'); f.R(x+3,105,x+10,112,'d8a35a'); f.R(x+6,97,x+7,112,'7a4a28')
            for y in range(89,123):
                for q in range(x,x+14): f.VID.add((q,y))
            f.R(x-1,122,x+14,123,'cdbfa9')
        else: puertaarco(f,x,x+13,87,123,TERR)
    f.R(36,69,137,79,CHO[4]); f.G(37,70,136,78,CHO,.35,.25,.25,.02); f.R(36,69,137,69,TERR[0]); t='HOTEL LA SIESTA LARGA'; w=f.ancho(t,L3); print('siesta',w); f.txt(t,87-w//2,72,'ffe9b8',CHO[4],L3)
    for x in range(37,139): f.mul(x,80,.8)
    for x in(36,102,135): f.farol(x-1,90)
    f.farol(69,90); f.camara(166,70); f.tarjetas(105,103)
    fin(f,W,15,123,(76,98)); return f,[(36,69,137,79)]
# 26 ---------------------------------------------------------------
def damasco():
    W=144; f=base(W,88,626,OLI,20,79,CHO,70,1,20,11); f.viga(0,13,W-1,19,CHO); f.sombra(2,W-3,20,8,.55)
    for x in(2,46,94,136): f.G(x,20,x+5,79,CHO,.15,.4,.12,.02); f.R(x,20,x,79,CHO[0]); f.R(x+5,20,x+5,79,CHO[4]); f.R(x-1,24,x+6,26,CHO[1]); [f.mul(x+6,y,.84) for y in range(27,80)]
    for a in(17,29+36+81-31,): pass
    for a in(18,112): f.ventana(a,41,a+15,62,CHO,1,2,'bfaa7a'); dintel(f,a-6,a+21,32,CHO)
    f.puerta(62,41,81,79,CHO,2,CHO,1); dintel(f,55,88,32,CHO); damero(f,62,72,70,78); f.R(64,50,68,60,'ffdf9a'); f.R(65,56,67,60,'c98a4e')
    for y in range(50,61):
        for x in range(64,69): f.VID.add((x,y))
    placa(f,54,21,90,30,CHO,'DEL DAMASCO',None) if False else None
    f.R(49,20,96,30,CHO[4]); f.G(50,21,95,29,['fff6df','f0deb8','d8bd8c'],.1,.3,.4,.015); f.R(49,20,96,20,'ffffff'); t='EL DAMASCO'; f.txt(t,73-f.ancho(t,L3)//2,23,CHO[3],None,L3)
    for x in(38,100): # focos negros de cuello
        f.R(x,34,x+1,35,NEG[1]); f.R(x+1,32,x+4,32,NEG[1]); f.R(x+5,33,x+5,34,NEG[1]); f.R(x+3,35,x+7,35,NEG[1]); f.R(x+2,36,x+8,36,NEG[3]); f.R(x+4,37,x+6,37,'fff3c0'); f.LUZ|={(x+4,37),(x+5,37),(x+6,37)}
        for j in range(8):
            for i in range(-2-j//2,3+j//2): f.mul(x+5+i,38+j,1.10-.012*j)
    # damasco en macetero
    for j in range(30,72): 
        if j>52: f.R(98,j,99,j,CAF[2]); f.px(99,j,CAF[4])
    import math
    for y in range(33,63):                                         # copa llena, de tres masas, con luz de arriba a la izquierda
        for x in range(84,113):
            for cx,cy,q in((92,51,7.5),(104,52,7.5),(98,43,9.5)):
                d=math.hypot(x-cx,(y-cy)*1.05)
                if d<q+random.uniform(-1.1,.5):
                    f.px(x,y,ramp(['e2f59a','a8d05a','6da63e','3f7a30','23502a'],.40+.034*(x-cx)+.045*(y-cy)+.10*((x*2+y)%3==0)+r(.09)))
    for x,y in((92,46),(97,42),(103,47),(95,53),(101,54),(106,51),(99,49)): f.R(x,y,x+1,y+1,'f5963c'); f.px(x,y,'ffd08a'); f.px(x+1,y+1,'c4641e')
    f.G(93,70,104,79,GRI,.05,.35,.4); f.R(93,70,104,70,'ffffff'); f.R(94,71,103,71,CAF[4]); f.camara(128,24); f.tarjetas(108,64)
    fin(f,W,20,79,(57,86)); return f,[(49,20,96,30)]
# 27 ---------------------------------------------------------------
def cachurero():
    W=144; f=Fa(W,88,627); PAN=['e8dcc6','cdbd9f','a99879','7d6e55','564b3a']; GUI=['f2eadb','cfc1ab','a8967e','7c6c59','4f4439']
    import math
    f.R(2,20,W-3,79,PAN[4])
    def guijarros(x0,y0,x1,y1,ks,g=0):                             # mosaico de piedrecillas
        f.R(x0,y0,x1,y1,'5a4e40')
        for y in range(y0,y1+1,3):
            for x in range(x0-(y//3)%2,x1+1,3+g):
                t=random.uniform(.05,.7); k=random.choice([ks]*7+[TERR,AMA,TUR]); 
                for j in range(2):
                    for i in range(2+g):
                        if x0<=x+i<=x1 and y+j<=y1: f.px(x+i,y+j,ramp(k,t+.16*(i+j)-.08))
    guijarros(2,32,90,79,PAN); guijarros(91,18,W-3,79,GUI,1)
    # alero ondulado con mosaico
    def borde(x): return 15+round(3*math.sin(x/15))
    for x in range(0,92):
        y0=borde(x)
        for y in range(y0,35):
            f.px(x,y,ramp(PAN,.10+.025*(y-y0)+.12*((x*3+y*5)%7==0)+r(.07)))
        f.px(x,y0,'fff8e6'); f.px(x,35,PAN[4])
        for q in range(5): f.mul(x,36+q,.6+.08*q)
    for x in range(6,60):                                          # culebras de colores
        for m,k,am,fa in((22,TERR,3,0),(25,AMA,3,.5),(28,TUR,3,1.0)):
            y=m+am*math.sin(x/8.5+fa); f.px(x,round(y),ramp(k,.2+.4*((x//2)%2))); f.px(x,round(y)+1,ramp(k,.6))
    cx,cy=77,25                                                    # girasol/espiral de mosaico
    for y in range(12,40):
        for x in range(62,93):
            d=math.hypot(x-cx,(y-cy)*1.05); a=math.atan2(y-cy,x-cx)
            if d<12: k=[NAR,TERR,TUR,AMA][int((a+3.1416)/6.2832*8+d/4)%4]; f.px(x,y,ramp(k,.15+.4*((x+y)%2)*.5+d*.03))
            if d<4: f.px(x,y,ramp(['fff2b0','f0ae2a','8a5a14'],d/4))
            if 11.2<d<12.3: f.px(x,y,'4a3a2c')
    # almacen con reja plegable
    f.R(7,42,51,79,NEG[3]); f.G(8,43,50,79,['fff6df','e8cf9f','a98a5e','5a452f'],.1,.25,.6,.05)
    for y in range(43,80):
        for x in range(8,51): f.VID.add((x,y))
    for y in(49,56,63):
        f.R(16,y+4,42,y+4,'7a5a3a')
        for x in range(17,41,4): k=['e2583e','2f8a3c','2a62b0','ffd95a','ff9fc0','ffffff','e8792f'][(x*5+y)%7]; f.R(x,y,x+2,y+3,k); f.px(x,y,'ffffff')
    f.G(20,68,42,79,GRI,.05,.4,.4); f.vidrio(22,70,40,76,.1,1); damero(f,8,77,19,79)
    for a in(8,43):
        for y in range(43,80):
            for x in range(a,a+8):
                if (x+y)%5==0 or (x-y)%5==0 or x in(a,a+7): f.px(x,y,NEG[0] if (x+y)%2 else NEG[2])
    f.R(4,63,13,80,'c9486a'); f.G(5,64,12,78,['ff9fc0','c94a8a','6a2a7a'],.1,.3,.5); f.R(6,66,11,67,'ffffff'); f.R(6,72,10,72,'ffd95a')
    # porton rojo
    f.R(57,42,82,79,ROJ[4]); f.G(58,43,81,79,['ffe0c0','b87a5a','5a3024'],.1,.2,.6,.03)
    for y in range(43,80):
        for x in range(58,82): f.VID.add((x,y))
    for x in range(58,82,3): f.R(x,43,x,79,ROJ[2]); f.px(x,43,ROJ[0])
    for y in(43,55,67): f.R(58,y,81,y,ROJ[1])
    f.G(58,68,81,79,ROJ,.2,.3,.3); f.R(58,68,81,68,ROJ[0]); f.R(69,43,70,79,ROJ[3])
    # muro de piedra y puerta
    for x,y in((95,74),(101,75),(108,74),(95,66),(133,74),(139,75),(126,75),(137,67)):   # bolones
        for j in range(-4,5):
            for i in range(-4,5):
                if i*i+j*j<14 and y+j<80 and x+i<W-2: f.px(x+i,y+j,ramp(GUI,.3+.06*(i+j)+r(.05)))
    for x in range(89,W): f.R(x,14,x,17,ramp(CAF,.2+.3*(x-89)/55)); f.px(x,14,CAF[0]); f.px(x,17,CAF[4])
    f.sombra(91,W-3,18,6,.6)
    f.puerta(110,42,123,79,CHO,1,CHO); f.vidrio(112,45,121,60,.2,1); f.R(112,52,121,52,CHO[1])
    f.R(96,24,140,37,CHO[4]); f.G(97,25,139,36,MAD,.25,.3,.3,.04); f.R(96,24,140,24,MAD[0])
    for x in range(97,142): f.mul(x,38,.75)
    for t,y in(('HOSTAL',26),('CACHURERO',32)): f.txt(t,118-f.ancho(t,L3)//2,y,'fff3d0',CHO[4],L3)
    f.farol(101,46); f.farol(129,46); f.R(97,56,104,61,'ffffff'); f.R(98,58,103,58,'8f9aa3')
    fin(f,W,18,79,(107,126)); return f,[(96,24,140,37)]
# 28 ---------------------------------------------------------------
def cuchara():
    W=128; O=['f6d9a4','e3b876','c8965a','a0733f','75522b']; f=base(W,88,628,O,22,79,CAF,72,1,20,11); f.viga(0,13,W-1,21,['b9724a','955434','723c25','4f2818','331910']); f.R(0,16,W-1,16,'c98560'); f.sombra(2,W-3,22,7,.58)
    f.viga(38,28,71,33,['c98560','a86544','824a30','5c3220']); f.R(41,34,68,34,'5c3220')
    f.puerta(46,39,63,79,['b9724a','955434','723c25','4f2818','331910'],1,['b9724a','955434','723c25','4f2818','331910'],1); f.G(46,39,63,79,['ffe3a8','c48a50','6a4228','2a1a12'],.25,.1,.55,.04)
    f.R(48,58,61,66,'6a3b22'); f.R(48,58,61,58,'c98560')            # barra con botellas
    for x,k in((49,'2f8a3c'),(52,'8a2832'),(55,'f0b93c'),(58,'5fa8c8'),(60,'ffffff')): f.R(x,51,x+1,57,k); f.px(x,50,'ffffff')
    damero(f,46,71,63,78)
    for y in range(39,80):
        for x in range(46,64): f.VID.add((x,y))
    f.R(50,30,59,32,'fff8e6'); f.txt('402',51,30,'5c3220',None,L3) if False else None
    f.ventana(92,42,115,60,['b9724a','955434','723c25','4f2818','331910'],0,2,'e3c89a'); f.R(93,52,99,59,'2f8a3c'); f.R(94,50,98,53,'8fd06a'); 
    for a,b in((74,31),(74,52)):                                   # pizarras con marco amarillo
        f.R(a,b,a+11,b+17,'b8821c'); f.R(a,b,a+11,b,'ffe680'); f.G(a+1,b+1,a+10,b+16,NEG,.35,.2,.2)
        for i,k in enumerate(('ffe680','ffffff','9ee0c0','ffffff','ffb0a0')): f.R(a+2,b+3+i*3,a+2+(6,7,5,6,4)[i],b+3+i*3,k)
    # letrero redondo con la cuchara de palo
    import math
    for y in range(26,54):
        for x in range(7,35):
            d=math.hypot(x-20.5,y-39.5)
            if d<13.4: f.px(x,y,ramp(MAD,.05+.02*(x-7)+.012*(y-26)) if d>11.4 else ramp(['3fa0b8','1f7088','134c60'],.15+.02*(x-9)+.02*(y-28)))
    for x in range(8,35): f.mul(x,54,.8)
    for q in range(20):                                            # mango y concavo de la cuchara
        x,y=19+q*.55,37+q*.62
        for e,k in((-1,'ffe3a8'),(0,'e0a860'),(1,'a9713a')): f.px(round(x+e),round(y),k) if math.hypot(x-20.5,y-39.5)<11 else None
    for y in range(28,41):
        for x in range(10,25):
            a=(x-16.8)*.80+(y-34)*.60; b=-(x-16.8)*.60+(y-34)*.80; d=(a/6.3)**2+(b/4.6)**2
            if d<1: f.px(x,y,ramp(['fff0c8','f3c884','d09a54','99632f'],.12+.045*(x-11)+.03*(y-29)+(.32 if d<.5 and a+b<1 else 0)))
    f.R(5,56,36,68,CAF[4]); f.G(6,57,35,67,CAF,.3,.25,.3,.02); f.R(5,56,36,56,CAF[0]); f.txt('CUCHARA',21-f.ancho('CUCHARA',L3)//2,57+0,'ffe9b8',None,L3); f.txt('DE PALO',21-f.ancho('DE PALO',L3)//2,63,'ffe9b8',None,L3)
    aviso(f,29,70-4,('ffd95a','fff3cd','9ee0c0','ff9f8a')) if False else None
    f.farol(40,40); f.farol(67,40) if False else None; f.farol(118,38); f.camara(100,24); f.abierto(92,66,'ABIERTO'); f.tarjetas(38,60)
    fin(f,W,22,79,(43,66)); return f,[(5,56,36,68)]
# 29 ---------------------------------------------------------------
def sabana():
    W=144; f=Fa(W,88,629); f.muro(2,22,W-3,79,ROS)
    for y in(34,46,58,68):
        for x in range(2,W-2): f.mul(x,y,.95); f.mul(x,y+1,1.02)
    f.G(2,72,W-3,79,ROS,.45,.3,.2,.02); f.R(2,71,W-3,71,'fffefb'); f.R(2,72,W-3,72,ROS[4])
    f.zinc(0,2,W-1,11,0,3,COB); f.viga(0,14,W-1,17,['ffffff','f6f3ea','e0d9cb','b9b0a0']); f.viga(1,18,W-2,21,['f6f3ea','e9e3d7','d2cabb','a59c8d']); f.sombra(2,W-3,22,6,.66)
    for x in(2,94,136): f.G(x,22,x+5,79,P0,.0,.45,.15,.01); f.R(x+5,22,x+5,79,P0[4]); [f.mul(x+6,y,.86) for y in range(26,80)]
    P2=['ffffff','f6f3ea','e5dfd2','c4bcac','958c7e']
    for a in(14,64): f.ventana(a,41,a+13,63,P2,1,2,'fffefb'); dintel(f,a-5,a+18,33,P2)
    f.puerta(39,43,52,79,['e0a468','bd7f45','96602f','6d421e','472a12'],2,P2); dintel(f,33,58,34,P2)
    dintel(f,100,135,32,P2); f.R(103,37,132,39,P2[1]); f.R(104,40,131,44,'402b22'); f.vidrio(106,41,129,43,.3,0); [f.R(x,41,x,43,'6d421e') for x in(111,117,123)]
    f.puerta(106,48,129,79,['e0a468','bd7f45','96602f','6d421e','472a12'],2,P2)
    f.R(20,23,78,33,'985c4c'); f.G(21,24,77,32,P0,.0,.2,.25,.01); f.R(20,23,78,23,'ffffff'); t='HOSTAL SÁBANA'; print('sab',f.ancho('HOSTAL SABANA CORTA',L3)); t='SÁBANA CORTA'; f.txt(t,49-f.ancho(t,L3)//2,27,'bf3f58',None,L3)
    for x in range(21,80): f.mul(x,34,.8)
    # cama con la sabana que no alcanza, colgada
    f.R(82,32,92,33,NEG[2]); f.R(83,34,83,35,NEG[2]); f.R(91,34,91,35,NEG[2]); f.R(81,36,93,47,'fffefb'); f.R(81,36,93,36,'ffffff'); f.R(81,47,93,47,P0[3]); f.dib('M.........\nMWW.......\nMWWSSSS...\nMSSSSSSpp.\nMMMMMMMMMM\nM........M',82,39,{'M':c('6d421e'),'W':c('b9d8f0'),'S':c('e8688a'),'p':c('f0c49a')})
    f.farol(29,44); f.farol(57,44); f.camara(124,24); macetero(f,64,74,'e8402f',14); macetero(f,14,74,'ffd95a',14)
    fin(f,W,22,79,(36,55)); f.G(103,80,132,81,BLA,.1,.3,.3); return f,[(20,23,78,32)]
# 30 ---------------------------------------------------------------
def correo():
    W=144; f=Fa(W,88,630); import math
    # arbol de fondo
    for _ in range(620):
        a=random.uniform(0,6.28); q=random.random()**.5; x,y=122+19*q*math.cos(a),15+13*q*math.sin(a); f.R(round(x),round(y),round(x)+1,round(y),ramp(['b8d86a','6fa03c','3f7030','1f4a24'],.42+.012*(x-122)+.022*(y-15)+r(.12)))
    f.muro(2,26,W-3,79,P0); f.G(2,68,W-3,79,COR,.25,.35,.25,.02); f.R(2,67,W-3,67,'ffffff'); f.R(2,68,W-3,68,COR[4])
    f.zinc(60,12,W-1,19,0,3); f.G(58,20,W-1,27,COR,.12,.35,.35,.02); f.R(58,20,W-1,20,COR[0]); f.R(58,27,W-1,27,COR[4]); f.sombra(62,W-3,28,6,.6)
    # marquesina blanca
    f.G(0,18,66,25,P0,.0,.3,.4,.01); f.R(0,18,66,18,'ffffff'); f.R(0,25,66,25,P0[4]); f.sombra(2,62,26,8,.52); f.R(62,20,66,25,COR[2])
    for x in(4,58): f.G(x,26,x+2,79,VDE,.2,.4,.1); 
    # letrero
    f.R(68,29,137,44,COR[4]); f.G(69,30,136,43,ROJ,.32,.25,.3,.015); f.R(68,29,137,29,ROJ[0])
    for x in range(69,139): f.mul(x,45,.78)
    f.dib('WWWWWWWWWW\nWrWWWWWWrW\nWWrWWWWrWW\nWWWrWWrWWW\nWWWWrrWWWW\nWWWWWWWWWW\nWWWWWWWWWW',71,33,{'W':c('ffffff'),'r':c('c92a20')}); f.txt('CORREO',86,31,'ffffff',ROJ[4],L3); f.txt('DEL PUEBLO',86,38,'ffe3b8',ROJ[4],L3)
    # mampara de vidrio con el meson
    f.R(9,34,53,79,GRI[3]); f.R(9,34,53,34,'ffffff'); f.G(11,36,51,78,['fffaf0','f2e2c2','cfae7c','8a6a48'],.05,.25,.55,.02)
    for y in range(36,79):
        for x in range(11,52): f.VID.add((x,y))
    for y in(41,48):                                               # casilleros
        for x in range(13,30,4): f.R(x,y,x+2,y+4,'c92a20' if (x+y)%3 else 'ffffff'); f.px(x+1,y+2,'ffd75a')
    f.R(13,60,30,70,'8a5a33'); f.R(13,60,30,60,'e0a468'); f.R(16,56,20,59,'c98a4e'); f.R(22,57,25,59,'d8b080'); f.R(16,57,20,57,'ffffff')
    f.R(31,34,32,79,GRI[1]); f.R(32,34,32,79,GRI[4]); f.R(47,56,48,63,GRI[4]); f.R(34,57,35,63,GRI[4]) if False else None
    for k in range(20): f.P[14+k,57-k]=c('ffffff') if k%7<4 else f.P[14+k,57-k]; f.P[36+k*2//3,64-k]=c('ffffff')
    # ventanas altas y afiche
    for a in(72,96): f.ventana(a,48,a+17,60,GRI,0,2,'ffffff')
    f.R(120,47,134,62,'174a88'); f.G(121,48,133,61,AZU,.1,.3,.3); f.R(123,50,131,50,'ffffff'); f.R(123,53,129,53,'ffd95a'); f.R(124,56,130,59,'f0c49a'); f.R(124,56,130,56,'fff3e0')
    # cerco verde de fierro en los costados
    for x0,x1 in((66,112),(128,141)):
        for x in range(x0,x1+1,3):
            for y in range(61,80): f.px(x,y,ramp(VDE,.15+.3*(y-61)/18)); f.mul(x+1,y,.84)
        for y in(63,76): f.R(x0,y,x1,y,VDE[1]); f.R(x0,y+1,x1,y+1,VDE[3])
        for x in(x0,x1): f.R(x,58,x+1,80,VDE[2]); f.px(x,58,VDE[0]); f.R(x+1,59,x+1,80,VDE[4])
    # buzon rojo
    f.R(115,58,124,80,ROJ[4]); f.G(116,57,123,79,ROJ,.15,.4,.15); f.R(116,55,123,57,ROJ[1]); f.R(117,54,122,54,ROJ[0]); f.R(117,61,122,62,'4a0f0a'); f.R(117,60,122,60,'ffffff'); f.R(118,66,121,68,'ffffff'); f.R(115,79,124,80,NEG[3])
    f.camara(60,30); f.farol(60,40) if False else None
    fin(f,W,28,79,(28,54)); return f,[(68,30,137,43)]
# 35 ---------------------------------------------------------------
def optica():
    W=128; f=base(W,92,635,CAF,16,83,None,None,0); import math
    f.G(2,16,W-3,83,['f0e6d8','d8c8b2','b8a48a','8f7a62'],.1,.3,.2,.02); f.zinc(0,2,W-1,10,0,3,('b98a70','96694f','774e3a','5a3828','40271c','2a1912')); f.viga(0,12,W-1,15,CHO); f.sombra(2,W-3,16,5,.6)
    # letrero panoramico: cerros al atardecer y los anteojos
    f.R(5,17,122,42,CAF[4])
    for y in range(18,42):
        for x in range(6,122):
            h1=27+3*math.sin(x/11)+2*math.sin(x/5+1); h2=33+2*math.sin(x/9+2)
            f.px(x,y,ramp(['ffe9c0','ffc49a','f0988a'],(y-18)/14+r(.03)) if y<h1 else (ramp(['c9708a','9a4a72','6f3460'],(y-h1)/9+r(.04)) if y<h2 else ramp(['8a9a4a','5f7a38','3c5a2c'],(y-h2)/8+.1*((x+y)%3==0)+r(.06))))
    f.R(5,17,122,17,'e8c8a0'); 
    for x in range(6,124): f.mul(x,43,.7); f.mul(x,44,.85)
    for cx in(17,31):                                              # anteojos con ojos
        for y in range(20,38):
            for x in range(cx-8,cx+9):
                d=math.hypot(x-cx,(y-29)*1.05)
                if d<7.4: f.px(x,y,NEG[3] if d>5.7 else 'ffffff')
                if d<3.4: f.px(x,y,TUR[2] if d>1.7 else NEG[4])
        f.px(cx-1,27,'ffffff'); f.R(cx-4,24,cx-3,24,'dff3fc')
    f.R(23,28,25,29,NEG[3]); f.R(7,27,9,28,NEG[3]); f.R(39,27,43,28,NEG[3])
    f.txt('ÓPTICA',47,24,'fff8e6',CHO[4],L5); f.txt('OJO AL CHARQUI',47,34,'fff2b0',CHO[4],L3); print('opt',47+f.ancho('ÓPTICA'),47+f.ancho('OJO AL CHARQUI',L3))
    for a,b in((9,56),(71,118)):
        f.R(a-2,45,b+2,83,NEG[3]); f.R(a-2,45,b+2,45,GRI[2]); f.G(a,47,b,76,['fffaf0','f4e6cf','cfb088','8a6a4a'],.05,.25,.45,.02)
        for y in range(47,77):
            for x in range(a,b+1): f.VID.add((x,y))
        for y in(52,58,64,70):                                     # repisas con anteojos
            f.R(a+1,y+3,b-1,y+3,'b8a48a'); f.R(a+1,y+4,b-1,y+4,'fffdf6')
            for x in range(a+3,b-7,9):
                k=(NEG[3],'8a2832','2364b0','6b4226','c94a8a')[(x+y)%5]; f.R(x,y,x+2,y+2,k); f.R(x+4,y,x+6,y+2,k); f.px(x+3,y,k); f.px(x+1,y+1,'cfeaf6'); f.px(x+5,y+1,'cfeaf6')
        for y in range(77,84):                                     # guarda en zigzag
            for x in range(a,b+1):
                z=(y-77+abs((x-a)%8-4))%6; f.px(x,y,('c92a20','c92a20','fff8ee','1c1e24','1c1e24','fff8ee')[z])
        for x0 in(a-2,b-3):                                        # columnas de fierro calado
            f.R(x0,46,x0+5,83,NEG[2]); f.R(x0,46,x0,83,NEG[0]); f.R(x0+1,47,x0+4,82,'8f7a62')
            for y in range(47,83): q=(y-47)%8; f.px(x0+1+(q if q<4 else 7-q),y,NEG[2]); f.px(x0+4-(q if q<4 else 7-q),y,NEG[1])
    f.R(24,47,40,83,GRI[3]); f.R(24,47,24,83,'ffffff'); f.vidrio(26,49,38,80,.15,1); f.R(36,63,36,70,'ffffff'); f.R(26,72,38,72,GRI[1])
    f.R(60,50,67,64,'ffffff'); f.R(60,50,67,51,'e8402f'); f.R(61,54,66,54,'8f9aa3'); f.R(61,57,65,57,'8f9aa3'); f.R(61,60,66,60,'8f9aa3'); f.camara(60,46); f.R(60,67,67,75,'c92a20'); f.R(60,67,67,67,'ff8a7a'); f.R(63,69,64,73,'ffffff'); f.R(62,70,65,72,'ffffff')
    fin(f,W,16,83,(22,42)); return f,[(5,17,122,42)]
# 36 ---------------------------------------------------------------
def reloj():
    W=112; f=Fa(W,92,636); import math; f.muro(2,14,W-3,83,CAR)
    for y in(30,42,54,66):
        for x in range(2,W-2): f.mul(x,y,.90); f.mul(x,y+1,1.07)
    f.G(2,74,W-3,83,CAR,.45,.35,.25,.03); f.R(2,73,W-3,73,CAR[0]); f.zinc(0,2,W-1,8,0,3); f.viga(0,10,W-1,14,TERR); f.sombra(2,W-3,15,6,.6)
    M2=['f0c080','cf9450','a86f36','7a4c22','4e2f14']
    f.viga(32,18,81,23,M2); f.viga(35,24,78,25,M2)                   # portal tallado
    for x in(35,69):
        f.G(x,26,x+9,83,M2,.12,.4,.15,.03); 
        for q in(2,4,6): f.R(x+q,33,x+q,78,M2[3]); f.R(x+q+1,33,x+q+1,78,M2[0]) if q<6 else None
        f.R(x-1,26,x+10,31,M2[1]); f.R(x-1,26,x+10,26,M2[0]); f.R(x-1,31,x+10,31,M2[3]); f.R(x+3,28,x+6,29,M2[3]); f.R(x-1,78,x+10,83,M2[2]); f.R(x-1,78,x+10,78,M2[0])
    f.R(46,26,67,43,'0a0b0e'); f.G(47,27,66,42,NEG,.45,.25,.2,.015); 
    for x,y in((47,27),(65,27),(47,41),(65,41)): f.R(x,y,x+1,y+1,'e8402f')
    # torre con el reloj parado
    f.R(49,33,53,41,'e8402f'); f.R(49,33,49,41,'ff8a7a'); f.R(48,31,54,32,'fff8ee'); f.dib('r.r.r\nrrrrr',49,29,{'r':c('e8402f')}); f.R(50,34,52,36,'ffffff'); f.px(51,35,NEG[3]); f.px(51,34,NEG[3]); f.R(48,41,54,41,'fff8ee'); f.R(50,38,52,38,'fff8ee')
    for y in range(28,41):                                         # reloj atrasado
        for x in range(54,67):
            d=math.hypot(x-60,y-34)
            if d<5.6: f.px(x,y,'e0a92a' if d>4.5 else 'fffdf2')
    for x,y in((60,34),(60,33),(60,32),(60,31),(59,35),(58,36)): f.px(x,y,NEG[3])
    f.px(60,34,'e8402f'); [f.px(x,y,'8a5d14') for x,y in((64,34),(60,38),(56,34),(60,30))]
    f.R(46,44,67,49,'fff8ee'); 
    for x in range(47,67,4): f.px(x,46,CHO[2]); f.px(x+1,45,CHO[2]); f.px(x+1,47,CHO[2]); f.px(x+2,46,CHO[2])
    f.R(46,50,67,83,ROJ[4]); f.G(46,51,51,83,CAR,.15,.3,.2); f.G(62,51,67,83,CAR,.3,.3,.2); f.vidrio(47,53,50,68,.2,0); f.vidrio(63,53,66,68,.2,0); f.G(52,51,61,83,['ffdf9a','c4803c','5a2f1c','2a1410'],.2,.1,.6,.04)
    for y in range(51,84):
        for x in range(52,62): f.VID.add((x,y))
    f.R(54,62,59,70,'8a2832'); f.R(54,62,59,62,'ff8a7a'); f.R(55,58,58,61,'f0c49a')
    # tablillas del menu colgando
    f.R(92,28,92,71,'c98a4e'); f.px(91,29,'c98a4e'); f.px(93,29,'c98a4e'); f.px(90,30,'c98a4e'); f.px(94,30,'c98a4e')
    for i,w in enumerate((7,5,7,8,6,8)): y=31+i*7; f.R(92-w,y,92+w,y+4,NEG[3]); f.R(92-w,y,92+w,y,NEG[0]); f.R(92-w+2,y+2,92+w-2-(i%2)*2,y+2,'fff3e0'); [f.mul(x,y+5,.8) for x in range(93-w,93+w)]
    # letrero grande arriba a la izquierda
    f.R(1,29,33,47,CHO[4]); f.G(2,30,32,46,CHO,.35,.25,.25,.02); f.R(1,29,33,29,M2[0])
    for t,y,k in(('EL RELOJ',32,'ffe9b8'),('ATRASADO',40,'ffffff')): f.txt(t,17-f.ancho(t,L3)//2,y,k,None,L3)
    for x in range(2,35): f.mul(x,48,.75)
    f.R(6,54,16,69,'fff8ee'); f.R(6,54,16,56,'ffd95a'); f.R(8,58,14,61,'d9772c'); f.R(8,63,14,66,'8fc04a'); f.R(19,54,29,69,'fff8ee'); f.R(19,54,29,56,'e8402f'); f.R(21,58,27,61,'c98a4e'); f.R(21,63,27,66,'f0b93c')
    f.farol(80,34); f.camara(100,18); f.R(33,24,34,27,'3f7030'); f.R(79,24,80,27,'3f7030'); f.px(33,28,'fff3c0'); f.px(80,28,'fff3c0')
    aviso(f,20,71-1,('ffd95a','fff3cd','9ee0c0','ff9f8a')) if False else None
    fin(f,W,15,83,(43,70)); return f,[(1,29,33,47)]
N2={'facade_hotel_viento_vicuna':viento,'facade_hotel_siesta_vicuna':siesta,'facade_hotel_damasco_vicuna':damasco,'facade_hostal_cachurero_vicuna':cachurero,'facade_restoran_cuchara_vicuna':cuchara,'facade_hostal_sabana_vicuna':sabana,'facade_correo_vicuna':correo,'facade_optica_vicuna':optica,'facade_restaurante_reloj_vicuna':reloj}
if __name__=='__main__':
    from PIL import ImageDraw,ImageFont
    T={}
    for n,g in N2.items(): fa,l=g(); T[n]=fa.variantes(D+n,l)
    Z=4; F=ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',24); nom=['24 HOTEL VIENTO TIBIO','25 HOTEL LA SIESTA LARGA','26 HOTEL CASONA DEL DAMASCO','27 HOSTAL EL CACHURERO','28 RESTORÁN CUCHARA DE PALO','29 HOSTAL SÁBANA CORTA','30 CORREO DEL PUEBLO','35 ÓPTICA OJO AL CHARQUI','36 RESTAURANTE EL RELOJ ATRASADO']
    h=Image.new('RGB',(2010,1780),(131,133,138)); d=ImageDraw.Draw(h); V=list(T.values()); y=10
    for fila in((0,1,2),(3,4,5),(6,7,8)):
        alto=max(V[i][0].height for i in fila)*Z; x=16
        for i in fila: g=V[i][0].resize((V[i][0].width*Z,V[i][0].height*Z),0); h.paste(g,(x,y+alto-g.height),g); d.text((x+4,y+alto+2),nom[i],font=F,fill='white'); x+=g.width+36
        y+=alto+46
    x=16
    h=h.crop((0,0,2010,y+6)); h.save('Reports/QA_Capturas/17_fachadas_hoteles.png'); print(h.size)
