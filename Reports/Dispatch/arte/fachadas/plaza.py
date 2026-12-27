import sys,glob; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from piezas import *
D='Reports/Dispatch/arte/fachadas/'; T={}
BLA=['fffef9','f7f2e6','e6decf','cbbfae','a69a8a','7d7264']; BUR=['c9606a','a83a44','8a2832','6b1c26','4a121a']; COR=['ee7a6a','d95648','bf3f38','9c2e2c','741f22']
AMA=['ffe680','f7cd45','e0a92a','b8821c','8a5d14']; OCR=['ffe6ae','f3cd84','deb062','bf8e45','956a32']; NEG=['5a5f68','3b3f47','2a2d34','1c1e24','121318']; CAF=['a9805a','866042','694731','4e3323','352117']; VRD=['8fa06a','6d7f4c','536338','3c4a29','28331c']
GRI=['e6ebee','c4d0d8','93a3af','6f7f8c','53616d']
def arco(f,x0,x1,y,ks,grosor=3,dentro=None):          # arco de medio punto; y = arranque
    cx=(x0+x1)/2; R0=(x1-x0)/2
    for yy in range(int(y-R0-grosor-1),y+1):
        for x in range(x0-grosor,x1+grosor+1):
            d=((x-cx)**2+(yy-y)**2)**.5
            if d<=R0+.4 and dentro: dentro(x,yy)
            elif R0+.4<d<=R0+grosor+.3: f.px(x,yy,ramp(ks,.05+.55*((x-cx)/R0+1)/2+.25*((d-R0)/grosor)))
def pilastra(f,x0,x1,y0,y1,ks=BLA):
    f.G(x0,y0,x1,y1,ks,.02,.40,.10,.025)
    for y in range(y0,y1+1): f.px(x0,y,ks[0]); f.mul(x1+1,y,.72); f.px(x1,y,ks[3])
    f.R(x0-1,y0,x1+1,y0+1,ks[0]); f.R(x0-1,y0+2,x1+1,y0+2,ks[3]); f.R(x0-1,y1-3,x1+1,y1,ks[2]); f.R(x0-1,y1-3,x1+1,y1-3,ks[0])
def maceta(f,x0,y,w=9,flor=('ff6f9f','d23a72')):
    f.G(x0,y,x0+w,y+5,MAD,.1,.4,.3); f.R(x0-1,y-1,x0+w+1,y-1,MAD[0])
    for x in range(x0,x0+w,2): f.mul(x,y+2,.8); f.mul(x,y+3,.8)
    for _ in range(w*9):
        a,b=int(random.gauss(x0+w/2,w*.3)),int(random.gauss(y-4,2.2))
        if b<y and x0-2<=a<=x0+w+2: f.px(a,b,random.choice(['2f6b34','3f8a3f','5aa84c','24532b','7cc25e']))
    for _ in range(w):
        a,b=int(random.gauss(x0+w/2,w*.3)),int(random.gauss(y-5,2)); 
        if b<y-1: f.px(a,b,flor[0]); f.px(a+1,b,flor[1])
def quitasol(f,x,y,ks=('ff7a6b','e23a30','b3241f','7f1618')):   # con mesa y sillas
    for j in range(8):
        w=2+j*2 if j<7 else 15
        for i in range(-w,w+1):
            g=abs(i+w)//max(1,(2*w+1)//5); f.px(x+i,y+j,ks[(0,1,1,2,2,3)[min(5,g)]])
    for i in range(-15,16):
        if (i//3)%2: f.px(x+i,y+8,ks[2])
    f.R(x,y-2,x,y-1,'e6ebee'); f.R(x,y+9,x,y+24,'c4d0d8'); f.R(x+1,y+9,x+1,y+24,'6f7f8c')
    f.R(x-6,y+18,x+7,y+18,'fffef9'); f.R(x-6,y+19,x+7,y+19,'b9c3ca'); f.R(x-5,y+20,x-5,y+26,'93a3af'); f.R(x+6,y+20,x+6,y+26,'93a3af')
    for s,x1 in((1,x-13),(-1,x+14)):
        f.R(x1,y+14,x1,y+27,ks[1]); f.R(min(x1,x1+5*s),y+21,max(x1,x1+5*s),y+22,ks[1]); f.R(x1+5*s,y+23,x1+5*s,y+27,ks[2]); f.R(min(x1,x1+2*s),y+14,max(x1,x1+2*s),y+18,ks[0])
def iglesia():
    f=Fa(128,192,1909); cx=63
    # aguja y campanario de madera, blanco sobre ladrillo
    for y in range(8,44):
        w=(y-8)*.24
        for x in range(round(cx-w),round(cx+w)+1): f.px(x,y,ramp(['f3f6fa','cfd8e2','9aa9ba','6b7a8c'],.1+.8*(x-cx+w)/max(1,2*w)+(.12 if (y//3)%2 else 0)+r(.03)))
    f.R(cx,1,cx,8,'4a4f58'); f.R(cx-2,3,cx+2,3,'4a4f58'); f.px(cx,1,'ffe08c')
    f.viga(cx-12,43,cx+12,46,BLA)
    f.muro(cx-9,47,cx+9,66,COR,3)
    for x0 in(cx-9,cx-2,cx+5): pass
    for x0,x1 in((cx-10,cx-8),(cx+8,cx+10)): pilastra(f,x0,x1,47,66)
    def oscuro(x,y): f.px(x,y,ramp(['4a5a72','2a3548','151b28'],(y-50)/16+r(.05))); f.VID.add((x,y))
    arco(f,cx-4,cx+4,56,BLA,2,oscuro)
    for y in range(57,66):
        for x in range(cx-4,cx+5): oscuro(x,y)
        f.px(cx-5,y,BLA[0]); f.px(cx-6,y,BLA[1]); f.px(cx+5,y,BLA[2]); f.px(cx+6,y,BLA[3])
    for y in range(58,66,2): f.R(cx-4,y,cx+4,y,'c9b48a')            # celosia
    f.R(cx-1,54,cx+1,56,'e0a92a'); f.R(cx-2,57,cx+2,57,'a9761f')     # campana
    f.viga(cx-16,67,cx+16,70,BLA); f.muro(cx-13,71,cx+13,88,COR,3); f.sombra(cx-13,cx+13,71,4,.6)
    for x0 in(cx-14,cx+11): pilastra(f,x0,x0+3,71,88)
    for a in(cx-8,cx+2):
        f.R(a-1,75,a+7,87,BLA[1]); f.vidrio(a,76,a+6,86,.35,0)
        for y in range(76,87,2): f.R(a,y,a+6,y,'e6decf')
    f.viga(cx-19,89,cx+19,92,BLA)
    # techo lateral y fronton
    f.zinc(4,98,123,108,8,10)
    for y in range(92,112):
        w=(y-91)*2.25
        for x in range(round(cx-w),round(cx+w)+1):
            b=x<cx-w+4 or x>cx+w-4; f.px(x,y,ramp(BLA,.02+.4*(x-cx+w)/(2*w)) if b or y>=109 else ramp(COR,.18+.35*(x-cx+w)/(2*w)+r(.03)))
        f.mul(round(cx-w)+4,y,.75); f.mul(round(cx+w)-4,y,.8)
    arco(f,cx-3,cx+3,104,BLA,1,lambda x,y:(f.px(x,y,'4a7ea8'),f.VID.add((x,y))))
    f.viga(1,112,126,117,BLA); f.R(1,117,126,117,BUR[3])
    # cuerpo
    f.muro(4,118,123,180,COR,14); f.sombra(4,123,118,7,.55); f.G(4,168,123,180,BUR,.2,.3,.25,.04); f.R(4,167,123,167,BLA[1]); f.R(4,168,123,168,BUR[4])
    for x0 in(6,15,42,50,73,81,109,118): pilastra(f,x0,x0+4,118,180)
    for a,b,h in((24,37,134),(56,70,130),(88,103,134)):
        def fan(x,y,a=a,b=b,h=h): f.px(x,y,ramp(VI,.25+.4*(x-a)/(b-a)+r(.04))); f.VID.add((x,y))
        arco(f,a,b,h+7,BLA,3,fan); m=(a+b)//2
        for y in range(h+7,181):
            f.px(a-3,y,BLA[0]); f.px(a-2,y,BLA[1]); f.px(a-1,y,BLA[3]); f.px(b+1,y,BLA[2]); f.px(b+2,y,BLA[3]); f.px(b+3,y,BLA[4])
        for k in(-4,0,4): 
            for j in range(7): f.px(round(m+k*(1+j/7*.5)),h+6-j,'5f371b')
        f.R(a,h+7,b,h+8,MAD[4])
        f.puerta(a+1,h+10,b-1,180,MAD,2,MAD) if False else None
        f.G(a,h+9,b,180,MAD,.2,.3,.2,.05); f.R(m,h+9,m+1,180,MAD[4])
        for x1,x2 in((a+1,m-1),(m+2,b-1)):
            for q in range(3):
                p=h+11+q*((172-h)//3); z=p+(172-h)//3-4
                f.R(x1,p,x2,p,MAD[4]); f.R(x1,z,x2,z,MAD[0]); f.R(x1,p,x1,z,MAD[4]); f.R(x2,p,x2,z,MAD[1])
        f.px(m-1,162,'ffd76a'); f.px(m+2,162,'ffd76a')
    f.farol(cx-20,140); f.farol(cx+16,140)
    for i in range(4): f.G(14-i*3,181+i,113+i*3,181+i,BLA,.05+.17*i,.3,0)
    f.piso(1,126,184)
    for y in range(118,181): f.mul(123,y,.72); f.mul(122,y,.86)
    return f,[]
def arte_sacro():
    f=Fa(128,76,350); f.colonial=True
    f.muro(2,18,125,69,['fdfbf4','f0ebdf','ded6c6','c4baa8','a29786'],8)
    for y in range(24,56,5):                                       # bloque estucado
        for x in range(2,126): f.mul(x,y,.955)
        for x in range(2+(y//5%2)*5,126,10):
            for j in range(1,5): f.mul(x,y+j,.955)
    f.G(2,55,125,69,BUR,.12,.3,.25,.04); f.R(2,54,125,54,BUR[0]); f.R(2,55,125,55,BUR[3])
    f.zinc(0,2,127,12,14,3); f.viga(0,14,127,17,BUR); f.sombra(2,125,18,7,.56)
    f.puerta(12,31,31,69,MAD,2,MAD); f.R(9,25,34,27,MAD[2]); f.R(9,25,34,25,MAD[0]); f.vidrio(12,31,31,35,.3,0); f.R(21,31,22,35,MAD[3]); f.R(12,36,31,37,MAD[4])
    f.R(14,20,29,24,'5f371b'); f.R(15,21,28,23,'efe6d5'); f.R(16,22,27,22,'8c7358')
    f.R(41,26,59,36,'4e3323'); f.G(42,27,58,35,['f7ead4','e4d3b4','c9b48a'],.1,.4,.3); f.txt('MUSEO',44,29,'6b1c26',None,L3) if False else None
    f.R(49,28,51,34,'a9761f'); f.R(46,30,54,31,'a9761f'); f.R(49,28,49,34,'ffd76a'); f.R(46,30,54,30,'ffd76a')
    for x0 in(68,102): f.ventana(x0,31,x0+9,50,BUR,1,2,'fdfbf4')
    f.farol(38,28); f.farol(88,30)
    for x0 in(80,): pass
    # arbolito de la vereda
    for x,y in((92,68),(92,64),(91,60),(92,56),(93,52)): f.R(x,y-4,x+1,y,'6b5138'); f.px(x,y-2,'9a7a58')
    for _ in range(420):
        a,b=random.gauss(92,6.2),random.gauss(45,4.4)
        if ((a-92)/13)**2+((b-45)/9)**2<1: f.px(int(a),int(b),random.choice(['9fcf5a','7fb648','5f9a3a','437a30','c6e07a'][(0 if b<43 else 1):]))
    f.R(2,70,125,70,'8b8070'); f.G(9,70,34,71,BLA,.15,.3,.3); f.piso(1,126,71)
    for y in range(18,70): f.mul(125,y,.72); f.mul(124,y,.86)
    return f,[]
def artesanos():
    f=Fa(96,96,352); f.colonial=True
    f.muro(2,14,93,89,BLA,10); f.zinc(0,2,95,8,5,3); f.viga(0,10,95,13,BUR); f.sombra(2,93,14,7,.6)
    f.zocalo(2,72,93,89,['f7e7c8','e6c994','cfa868','a9854c','7f6238','574226'])
    # pasaje con arco, fondo iluminado
    def pas(x,y):
        t=(y-36)/53; f.px(x,y,ramp(['f6d79a','e8b06a','b87a48','74492f','3b2419'],.10+.9*abs(x-47)/18*(1-.35*t)+r(.05))); f.VID.add((x,y))
    arco(f,31,63,50,BLA,3,pas)
    for y in range(51,90):
        for x in range(31,64): pas(x,y)
        for i in(1,2,3): f.px(31-i,y,BLA[3-i]); f.px(63+i,y,BLA[1+i])
    for y in range(68,90):                                         # suelo del pasaje en perspectiva
        w=4+(y-68)*.62
        for x in range(round(47-w),round(47+w)+1): f.px(x,y,ramp(['f2ddc0','d3b594','a98a6c'],(y-68)/24+.15*((x+y//3)%4==0)+r(.04)))
    for x,k in((36,'e2583e'),(41,'2f8a3c'),(54,'2a62b0'),(58,'f6bf34')): # artesanias colgadas y macetas
        f.R(x,58,x+2,64,k); f.R(x,58,x+2,58,'fff3cd'); f.px(x+1,56,'4e3323')
    for x in(34,58): f.R(x,74,x+3,77,'b5633a'); f.R(x-1,69,x+4,73,'3f8a3f'); f.px(x+1,69,'7cc25e'); f.px(x+3,71,'24532b')
    f.R(46,64,48,70,'2a2d34'); f.R(46,62,48,64,'e0a27a'); f.R(46,66,48,68,'d8372f')          # visitante al fondo
    for x in range(31,64,3):                                       # reja del arco
        for y in range(33,51):
            if ((x-47)**2+(y-50)**2)**.5<16.3: f.px(x,y,'2a2d34')
    f.R(31,50,63,50,'1c1e24')
    for x0,s in((29,1),(62,-1)):                                    # hojas negras abiertas
        f.R(x0,51,x0+3,88,'1c1e24')
        for y in range(53,87,3): f.px(x0+1,y,'5a5f68'); f.px(x0+2,y+1,'3b3f47')
    for i,x in enumerate(range(33,62,4)):                           # banderines
        y=53+round(2.5*(1-((x-47)/14)**2)); k=['ffd21f','35b86c','e23a86','2a9fd0','ff8a1e'][i%5]; f.R(x,y,x+2,y,k); f.R(x,y+1,x+1,y+1,k); f.px(x+1,y+2,k)
    # letrero negro
    f.R(6,20,89,30,'121318'); f.G(7,21,88,29,NEG,.35,.2,.3,.03); f.R(6,20,89,20,'6b7079')
    for x0 in(7,86): 
        for i in range(3):
            for j in range(7): f.px(x0+i,22+j,'fffef9' if (i+j)%2 else 'c8352a')
    w=f.ancho('PUEBLO DE ARTESANOS',L3); print('artesanos letrero',w); f.txt('PUEBLO DE ARTESANOS',48-w//2,23,'fffef9',None,L3)
    # tableros con la lista de oficios
    for x0 in(6,72):
        f.R(x0,40,x0+17,74,'121318'); f.R(x0+3,37,x0+14,40,'121318'); f.R(x0+3,74,x0+14,77,'121318'); f.G(x0+2,41,x0+15,73,['fffbe9','f3e8c9','dccba0'],.05,.3,.3); f.R(x0+4,39,x0+13,41,'f3e8c9'); f.R(x0+5,73,x0+12,75,'dccba0')
        f.R(x0+5,42,x0+12,43,'a83a44'); f.R(x0+6,45,x0+11,45,'a83a44')
        for k in range(8): f.R(x0+4,48+k*3,x0+4+random.randint(6,9),48+k*3,'3b3f47')
    f.farol(25,33); f.farol(66,33)
    f.R(20,70,29,86,MAD[3]); f.G(21,71,28,84,NEG,.3,.2,.2); f.R(22,73,27,73,'fff3cd'); f.R(22,76,26,76,'ffb070'); f.R(22,79,27,79,'c9f5d8'); f.R(20,70,29,70,MAD[0])
    f.R(2,90,93,90,'8b8070'); f.piso(1,94,91)
    for y in range(14,90): f.mul(93,y,.72); f.mul(92,y,.86)
    return f,[(6,20,89,30)]
def cafe():
    f=Fa(128,88,381)
    f.muro(2,20,125,79,OCR,10); f.G(2,66,125,79,VRD,.15,.3,.25,.04); f.R(2,65,125,65,'c9d49a'); f.R(2,66,125,66,VRD[3])
    f.zinc(0,2,127,14,22,3); f.viga(0,16,127,19,MAD); f.sombra(2,125,20,8,.56)
    # vitrinas de madera
    for a,b in((10,40),(84,117)):
        f.ventana(a,36,b,60,MAD,0,3,'efe2cf')
        for y in range(50,61):
            for x in range(a,b+1):
                if f.P[x,y][:3] not in(c(MAD[1])[:3],c(MAD[3])[:3]) and y in(53,54,55,59,60): f.px(x,y,random.choice(['f0dc8a','c98a4e','e2583e','fff3cd','8a5a34','f4b942'])); f.VID.add((x,y))
            if y in(56,): f.R(a,y,b,y,'fff3cd')
    f.puerta(52,38,71,79,MAD,2,MAD); f.vidrio(54,41,59,62,.35); f.vidrio(64,41,69,62,.35)
    # letrero
    CART=1
    # terraza: pergola con cana, baranda y mesas
    for x0 in(4,44,80,122): f.R(x0,20,x0+1,84,'2a2d34'); f.px(x0,30,'6b7079'); f.R(x0-1,83,x0+2,84,'1c1e24')
    for x in range(2,126):
        for y in range(17,21): f.px(x,y,ramp(['e6c994','c9a05e','9a7340','6b4c28'],.12+.35*((x*3+y)%5)/5+(y-17)*.14+r(.05)))
    for x in range(8,122,9): f.px(x,21,'2a2d34'); f.px(x,22,'fff3c0'); f.px(x,23,'ffd76a'); f.LUZ|={(x,22),(x,23)}
    f.R(27,24,101,35,MAD[4]); f.G(28,25,100,34,['7a4a2a','5f371b','412513'],.1,.4,.3,.05); f.R(27,24,101,24,MAD[0])
    f.dib('.k.k..\n..k.k.\nWWWWW.\nWWWWWW\nWWWWWW\nWWWWW.\n.WWW..',31,26,{'k':c('d8c4a0'),'W':c('fffef9')})
    f.txt('CAFÉ',40,28,'ffd9a0',None,L3); f.txt('LA ONCE',58,27,['fffbe0','ffe9a0','f7c951'],'26150a'); print('once',f.ancho('LA ONCE'))
    for x0 in(14,34,88,108):
        f.R(x0-5,71,x0+5,71,'fffef9'); f.R(x0-5,72,x0+5,72,'a9b7c1'); f.R(x0,73,x0,82,'3b3f47')
        for q,s in((x0-9,1),(x0+9,-1)): f.R(q,66,q,82,'c8352a'); f.R(min(q,q+4*s),74,max(q,q+4*s),75,'e2483a'); f.R(q+4*s,76,q+4*s,82,'8a2020'); f.R(min(q,q+s),66,max(q,q+s),70,'ff7a6b')
        f.R(x0-2,69,x0-1,70,'c98a4e'); f.px(x0+2,70,'fff3cd')
    f.abierto(12,38); f.camara(119,26); f.tarjetas(62,63)
    for a,b in((2,48),(76,125)):
        f.R(a,76,b,76,'5a5f68'); f.R(a,84,b,84,'2a2d34')
        for x in range(a,b+1,4): f.R(x,77,x,84,'2a2d34')
    f.R(2,85,125,85,'8b8070'); f.G(48,80,76,84,BLA,.2,.3,.3); f.piso(1,126,86)
    for y in range(20,80): f.mul(125,y,.75)
    return f,[(27,24,101,35)]
def heladeria():
    f=Fa(96,92,383)
    f.muro(2,20,93,83,AMA[:1]+['fbe08a','edc566','cf9f45','a37a32'],10); f.G(2,64,93,83,BUR,.12,.3,.25,.04); f.R(2,63,93,63,BUR[0]); f.R(2,64,93,64,BUR[3])
    f.zinc(0,2,95,13,12,3); f.viga(0,15,95,19,MAD); f.sombra(2,93,20,7,.56)
    # letrero de tablas con la muñeca heladera
    f.R(6,21,89,41,'8a2832')
    for y in range(22,41):
        for x in range(7,89): f.px(x,y,ramp(['8b8078','6b625c','4f4843','35302d'],.15+.3*(x-7)/82+(.35 if (y-22)%5==4 else 0)+.12*((x*7+y//5*13)%17==0)+r(.05)))
    f.R(6,21,89,21,'d9707a')
    f.dib('''
...PPPP...
..PkkkkP..
.PkSSSSkP.
.PkKSSKkP.
..kSSSSk..
...SRRS...
..RRWWRR..
.RRWRRWRR.
.SRRWWRRS.
..RRRRRR..
.RWRWRWRR.
.RRRRRRRR.
..WWWWWW..
...k..k...''',9,24,{'P':c('ff6f9f'),'k':c('3a2414'),'S':c('ffd9b0'),'K':c('121318'),'R':c('e23a30'),'W':c('fffef9')})
    f.txt('HELADERÍA DOÑA',22,25,'ffd9e4',None,L3); print('helad',f.ancho('HELADERIA DOÑA',L3),f.ancho('ESCARCHA')); f.txt('ESCARCHA',26,31,['ffffff','eaf6ff','b9e0f5'],'1b1410')
    # puerta oscura abierta con mostrador de helados
    f.R(29,45,66,83,MAD[3]); f.R(29,45,66,45,MAD[0]); f.G(31,47,64,83,['7a4a34','4a2a20','24140f'],.2,.3,.4,.05)
    for y in range(47,83):
        for x in range(31,65): f.VID.add((x,y))
    f.R(33,62,62,82,'e6ebee'); f.G(33,68,62,82,GRI,.05,.35,.3); f.R(33,62,62,62,'ffffff')
    for i,k in enumerate(('ff9fc0','fff3cd','8a5a34','9ee0c0','ffd95a','c9a0e0','e2583e')): f.R(35+i*4,64,37+i*4,66,k); f.px(35+i*4,64,'ffffff')
    f.R(38,51,57,57,'e23a30'); f.R(39,52,56,56,'fff3cd'); f.R(41,54,54,54,'a83a44')
    # afiches
    f.R(71,45,88,62,'f7ead4'); f.R(71,45,88,45,'e23a30'); f.R(74,48,85,49,'e23a30'); f.R(73,52,86,52,'8f9aa3'); f.R(73,55,84,55,'8f9aa3'); f.R(76,57,79,60,'ff9fc0'); f.R(81,57,83,60,'c98a4e')
    f.R(9,45,22,60,'2a2d34'); f.G(10,46,21,59,NEG,.25,.2,.2); f.R(12,48,19,48,'ffd95a'); f.R(12,51,18,51,'fff3cd'); f.R(12,54,19,54,'9ee0c0'); f.R(12,57,17,57,'ff9fc0')
    f.abierto(33,54) if False else None; f.camara(89,46); f.tarjetas(34,76)
    quitasol(f,16,59); quitasol(f,79,59)
    f.R(2,84,93,84,'8b8070'); f.piso(1,94,86)
    for y in range(20,84): f.mul(93,y,.75)
    return f,[(6,21,89,41)]
def teatro():
    f=Fa(144,136,275)
    P0=['fffefb','f6f3ea','e5dfd2','cac2b3','a59c8d']
    f.muro(4,26,139,127,P0,8)
    # coronacion escalonada
    f.muro(28,6,115,26,P0,3)
    for a,b,y in((26,117,4),(2,30,22),(113,141,22)): f.viga(a,y,b,y+3,BUR)
    for x0,x1,y0,y1 in((26,29,4,25),(114,117,4,25),(2,6,22,127),(137,141,22,127)): f.G(x0,y0,x1,y1,BUR,.05,.6,.05); [f.mul(x1+1,y,.8) for y in range(y0,y1+1)]
    # cornisa ondulada
    for x in range(16,128):
        u=abs(x-71.5); y=36-round(10*(max(0,1-(u/26)**2))**.5) if u<26 else 36
        if u>=52: y=36
        for i in range(5): f.px(x,y+i,BUR[i if i<5 else 4]); 
        for i in range(4): f.mul(x,y+5+i,.70+.07*i)
    for x0 in(16,40,101,125): 
        f.G(x0,41,x0+3,88,BUR,.05,.6,.05); [f.mul(x0+4,y,.82) for y in range(41,89)]
    for y in range(46,88,9):                                      # planchas del muro
        for x in range(8,136):
            if f.P[x,y][0]>200: f.mul(x,y,.93)
    for y0 in(49,72):
        for x0 in(55,67,79):
            f.R(x0-1,y0-1,x0+9,y0+5,BUR[3]); f.R(x0-1,y0-1,x0+9,y0-1,BUR[1]); f.vidrio(x0,y0,x0+8,y0+4,.5,0); f.R(x0+4,y0,x0+4,y0+4,BUR[2]); [f.VID.discard((x0+4,y)) for y in range(y0,y0+5)]
    # marquesina
    f.viga(0,88,143,90,BUR); f.G(2,91,141,102,P0,.05,.3,.25,.02); f.viga(0,103,143,105,BUR); f.sombra(4,139,106,8,.52)
    w=f.ancho('TEATRO MUNICIPAL'); f.txt('TEATRO MUNICIPAL',72-w//2,93,['a83a44','8a2832','6b1c26'],'d8cdbc'); print('teatro',w)
    for x in range(8,138,10): f.px(x,106,'fff3c0'); f.px(x+1,106,'ffd76a'); f.LUZ|={(x,106),(x+1,106)}
    # planta baja: reja burdeos y afiches
    f.R(44,109,99,127,BUR[4]); f.G(45,110,98,127,['7a3a30','4a1f1c','24100f'],.1,.3,.4,.05)
    for y in range(110,128):
        for x in range(45,99): f.VID.add((x,y))
    for x in range(46,99,4):
        for y in range(110,128): [f.px(a,y,k) for a,k in((x+(1 if (y//3)%2 else 0),BUR[1]),(x+2-(1 if (y//3)%2 else 0),BUR[2])) if a<99]
    f.R(70,109,73,127,BUR[1]); f.R(73,109,73,127,BUR[3])
    f.R(10,110,33,126,'d8d0c0'); f.R(110,110,133,126,'d8d0c0')
    for x0,k,k2 in((13,'e2583e','ffd95a'),(23,'2a62b0','9ee0c0'),(113,'6a3a8a','ffb070'),(124,'2f8a3c','fff3cd')):
        f.R(x0-1,111,x0+8,125,'3b3f47'); f.G(x0,112,x0+7,124,['ffffff',k,'2a2d34'],.35,.2,.2); f.R(x0+2,115,x0+5,119,k2); f.R(x0+1,121,x0+6,121,'fffef9')
    f.farol(36,108); f.farol(103,108); f.camara(130,30)
    f.R(4,128,139,128,'8b8070'); f.G(40,128,103,129,BLA,.1,.3,.3); f.G(36,130,107,130,BLA,.35,.3,.3); f.piso(2,141,130)
    return f,[(2,91,141,102)]
def municipalidad():
    f=Fa(160,104,276); P0=['fffefb','f6f3ea','e5dfd2','cac2b3','a59c8d']
    # segundo cuerpo al fondo
    f.muro(48,10,132,46,P0,5); f.viga(42,5,138,9,BUR); f.sombra(48,132,10,6,.6); f.R(42,4,138,4,'e6decf')
    f.R(58,20,122,32,'53616d')
    for a in range(60,120,16): f.vidrio(a,21,a+13,31,.35,1); f.R(a+7,21,a+7,31,'93a3af')
    # cuerpo de arcos
    f.muro(2,46,157,96,P0,10); f.viga(0,42,159,46,BUR); f.sombra(2,157,47,6,.62)
    f.G(2,84,157,96,BUR,.12,.3,.25,.04); f.R(2,83,157,83,BUR[0]); f.R(2,84,157,84,BUR[3])
    for n,a in enumerate((14,44,74,104)):
        b=a+22
        def pas(x,y,a=a,b=b,n=n): f.px(x,y,ramp(['e8d2a8','b88a5a','74492f','33201a'],.15+.5*(y-58)/38+.25*(x-a)/(b-a)+r(.05))); f.VID.add((x,y))
        arco(f,a,b,70,BLA,2,pas)
        for y in range(71,97):
            for x in range(a,b+1): pas(x,y)
        for x in range(a+1,b,3):                                   # reja
            for y in range(60,97):
                if y>70 or ((x-(a+b)/2)**2+(y-70)**2)**.5<11: f.px(x,y,'1c1e24')
        for y in(70,80,96): f.R(a,y,b,y,'2a2d34')
        for x in range(a+2,b-1,6): f.px(x+1,75,'5a5f68'); f.px(x,76,'5a5f68'); f.px(x+2,76,'5a5f68')
    for y in range(71,97):                                         # el acceso, abierto
        for x in range(76,95):
            w=2.5+(y-80)*.42                                       # patio al fondo con jardin y camino
            if y>=80 and abs(x-85)<=w: k=ramp(['f2ddc0','d3b594','a98a6c'],(y-80)/18+.2*((x+y//2)%4==0)+r(.04))
            elif y>=78: k=c(random.choice(['3f8a3f','2f6b34','5aa84c','24532b'] if random.random()<.9 else ['ff6f9f','fff3cd']))
            elif 81<=x<=89: k=c('6b3f24') if x in(81,89) or y<73 else c('3b2419')
            else: k=ramp(['fff3d6','ecd8ae','cdb083'],(y-71)/8+r(.05))
            f.px(x,y,k); f.VID.add((x,y))
    f.R(74,71,75,96,'1c1e24'); f.R(95,71,96,96,'1c1e24')
    # escudo y letrero
    f.R(30,49,129,57,MAD[4]); f.G(31,50,128,56,MAD,.25,.3,.2,.05); f.R(30,49,129,49,MAD[0]); w=f.ancho('MUNICIPALIDAD DE VICUÑA',L3); print('muni',w); f.txt('MUNICIPALIDAD DE VICUÑA',80-w//2,52,'ffe9b0','2a170c',L3)
    # ventana y puerta del costado
    f.ventana(134,62,147,77,BLA,1,2,'fffef9')
    # palmera/araucaria detras no: bandera y jardin
    f.R(153,8,154,96,'93a3af'); f.R(153,8,153,96,'e6ebee'); f.R(140,10,152,13,'fffef9'); f.R(140,14,152,18,'d8372f'); f.R(148,10,152,13,'2a4f8c'); f.px(150,11,'ffffff'); f.px(150,12,'ffffff')
    for x0 in(4,38,100,126): maceta(f,x0,91,8 if x0<100 else 9)
    f.farol(39,60); f.farol(99,60); f.aire(62,34); f.aire(108,34); f.camara(146,49)
    f.R(2,97,157,97,'8b8070'); f.G(70,97,101,98,BLA,.1,.3,.3); f.piso(1,158,98)
    for y in range(46,97): f.mul(157,y,.75)
    return f,[(30,49,129,57)]
def halley():
    f=Fa(128,92,404); f.colonial=True
    f.muro(2,22,125,83,COR,14); f.G(2,70,125,83,AMA,.12,.35,.25,.03); f.R(2,69,125,69,'fff0a8'); f.R(2,70,125,70,AMA[3])
    f.zinc(0,2,127,11,14,3); f.viga(0,13,127,16,MAD); f.viga(1,17,126,21,MAD); f.sombra(2,125,22,7,.56)
    for x in range(3,126,5): f.R(x,18,x+2,20,MAD[0]); f.px(x+2,20,MAD[4])       # denticulos
    ST=['d9c09a','b89a70','94774f','6e5637','4a3924']
    for a,b in((9,28),(99,118)):                                                # ventanas de piedra con arco
        def g(x,y,a=a,b=b): f.px(x,y,ramp(VI,.3+.35*(x-a)/(b-a)+r(.04))); f.VID.add((x,y))
        arco(f,a,b,44,ST,4,g); 
        for y in range(45,66):
            for x in range(a,b+1): g(x,y)
            for i in range(1,5): f.px(a-i,y,ST[max(0,3-i)]); f.px(b+i,y,ST[min(4,i)])
        f.R((a+b)//2-1,30,(a+b)//2+2,35,ST[0]); f.R(a-5,66,b+5,67,ST[1]); f.R(a-5,68,b+5,68,ST[4])
        for x in range(a,b+1,3):
            for y in range(37,66):
                if y>44 or ((x-(a+b)/2)**2+(y-44)**2)**.5<9.6: f.px(x,y,'2a2d34')
        for y in(46,55,64): f.R(a,y,b,y,'2a2d34')
    # puerta de arco
    def g2(x,y): f.px(x,y,ramp(['f6d79a','c98a4e','6b3f24'],.1+.5*(y-40)/43+.3*abs(x-63)/12+r(.05))); f.VID.add((x,y))
    arco(f,51,75,52,ST,4,g2)
    for y in range(53,84):
        for x in range(51,76): g2(x,y)
        for i in range(1,5): f.px(51-i,y,ST[max(0,3-i)]); f.px(75+i,y,ST[min(4,i)])
    for x in list(range(51,58,2))+list(range(69,76,2)):
        for y in range(53,84): f.px(x,y,'2a2d34')
    f.R(51,52,75,52,'2a2d34'); f.R(56,70,70,71,'fffef9'); f.R(57,72,69,80,'d8372f'); f.R(60,66,61,69,'9ed06a'); f.R(65,67,67,69,'fff3cd')
    # letrero colgado
    f.R(34,24,93,34,'2a170c'); f.G(35,25,92,33,['3b2a20','2a1c16','17100c'],.1,.4,.3,.04); f.R(34,24,93,24,MAD[0])
    w=f.ancho('LA OLLA PELÁ'); print('olla',w); f.txt('RESTAURANTE',36,26,'ffd9a0',None,L3) if False else None
    f.txt('LA OLLA PELÁ',64-f.ancho('LA OLLA PELÁ',L3)//2,28,'ffe9a0',None,L3)
    for x in(34,93): f.px(x,23,'93a3af')
    f.farol(40,40); f.farol(84,40)
    f.R(30,72,41,83,MAD[3]) if False else None
    f.R(78,68,89,86,MAD[3]); f.R(78,68,89,68,MAD[0]); f.G(79,69,88,84,NEG,.3,.2,.2); f.R(81,71,86,71,'ffd95a'); f.R(81,74,87,74,'fff3cd'); f.R(81,77,85,77,'9ee0c0'); f.R(81,80,86,80,'ffb070')
    f.R(34,74,37,84,'f7cd45'); f.R(33,76,38,77,'e0a92a'); f.R(34,72,37,73,'ffe680'); f.R(37,74,37,84,'b8821c')      # grifo amarillo de la esquina
    f.R(2,84,125,84,'8b8070'); f.G(48,84,78,85,BLA,.1,.3,.3); f.piso(1,126,86)
    for y in range(22,84): f.mul(125,y,.72); f.mul(124,y,.86)
    return f,[(34,24,93,34)]
N={'facade_iglesia_vicuna_v2':iglesia,'facade_museo_arte_sacro_vicuna_v2':arte_sacro,'facade_pueblo_artesanos_vicuna_v2':artesanos,'facade_cafe_vicuna':cafe,'facade_heladeria_vicuna':heladeria,'facade_teatro_municipal_vicuna_v2':teatro,'facade_municipalidad_vicuna_v2':municipalidad,'facade_restaurante_esquina_vicuna':halley}
if __name__=='__main__':
    for n,g in N.items(): fa,l=g(); T[n]=fa.variantes(D+n,l)
    Z=4; h=Image.new('RGB',(1980,1330),(131,133,138))
    V=list(T.values())
    for i,(x,y) in zip(V,((8,8),(530,8),(1060,8),(1460,8),(530,340),(930,330),(8,800),(660,900))):
        g=i[0].resize((i[0].width*Z,i[0].height*Z),0); h.paste(g,(x,y),g)
    h.save('Reports/QA_Capturas/fachadas_plaza_cerca.png')
    def fila(ids,v,alto):
        W=sum(V[i][0].width+8 for i in ids)+24; o=Image.new('RGBA',(W,alto+62)); P=o.load(); nt=(.42,.46,.72) if v else (1,1,1); random.seed(4)
        for y in range(alto+62):
            for x in range(W):
                if y<alto-8: k=(178+random.randint(-6,6),146+random.randint(-6,6),104)
                elif y<alto+26:
                    t=((x//8)+(y//8))%4; k=[(196,92,84),(222,205,176),(70,72,78),(222,205,176)][t]; q=.86 if x%8==0 or y%8==0 else 1; k=tuple(int(a*q)+random.randint(-4,4) for a in k)
                elif y<alto+30: k=(168,170,174) if y<alto+28 else (104,106,112)
                else: k=(66+random.randint(-4,4),)*2+(72,)
                P[x,y]=tuple(max(0,min(255,int(a*m))) for a,m in zip(k,nt))+(255,)
        x=16
        for i in ids: o.alpha_composite(V[i][v],(x,alto-V[i][v].height)); x+=V[i][v].width+8
        return o
    A=[fila((0,1,2,3,4,7),v,200) for v in(0,4)]+[fila((5,6),v,144) for v in(0,4)]
    o=Image.new('RGB',(A[0].width*2,(262*2+206+12)*2)); o.paste(A[0].resize((A[0].width*2,A[0].height*2),0).convert('RGB'),(0,0)); o.paste(A[1].resize((A[1].width*2,A[1].height*2),0).convert('RGB'),(0,532))
    for q in(0,1): b=A[2+q]; o.paste(b.resize((b.width*2,b.height*2),0).convert('RGB'),(q*(b.width*2+12),1064))
    o.save('Reports/QA_Capturas/cuadras_plaza.png')
