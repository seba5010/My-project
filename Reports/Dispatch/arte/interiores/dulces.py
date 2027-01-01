# Heladeria Doña Escarcha y Cafe La Once, fieles a las fotos del interior. Marcas, letreros y mascota inventados.
#  Heladeria: muro crema, lienzo rosado de sabores, tableros de precios, meson azul con cajones blancos, vitrinas curvas de borde coral, arco al fondo, ceramica blanca.
#  Cafe: muros blancos con fotos, patentes y cuadro grande de cafe, piso rojo encerado, mesas redondas de vidrio con sillas de mimbre, equipo de musica y refrigerador rojo.
from liceo2 import *
from zapateria import GRU,LAC,CER,TER_,NGR
CAO=['c8825c','a05a3c','78402a','54291a','34180e']; CRM=['fbf3df','f3e6c8','e6d3ac','cfb688','a88c5e','7a6240']; COR=['ff9c9c','ee5c66','d23c4c','a42638','701624','420a14']; RSP=['f8b8bc','ea949c','d8747e','b85460','863644','5c2230']; AZN=['6a86c8','3c58a0','26407e','182a5a','0e1a3c','080f24']
PLT=['f6f8fa','d8dde2','b4bcc4','8c959e','636c76','40474f']; MIM=['fbeecb','ecd6a2','d4b678','b08e50','80622e','4c3816']; RJP=['a84a40','8a332c','702522','561a1a','3c1012','240808']
def fruta_(f,cx,cy,n):                                          # fotos de sabores, en chico
    m=lambda dx,dy,a,b,k,bo=lambda t:1,al=.18: mancha(f,cx+dx,cy+dy,a,b,bo,k,a=al)
    hoja_=lambda dx,dy: (f.R(cx+dx,cy+dy,cx+dx+2,cy+dy,VER[1]),f.R(cx+dx+1,cy+dy+1,cx+dx+3,cy+dy+1,VER[3]))
    if n==0: m(-3,1,5,5,ORO); m(4,2,4.6,4.6,['ffd88a','f4a83c','c87820']); m(4,2,1.8,1.8,['8a5030','4a2412']); hoja_(-3,-6)              # lucuma
    elif n==1: [frutilla(f,cx+a,cy+b,4,a) for a,b in ((-4,1),(4,0),(0,3))]
    elif n==2:
        for q in range(3): [f.px(round(cx-7+t),round(cy-3+q*3+4*math.sin(t/14*3.1)),ramp(ORO,.05+.18*q+.02*t)) or f.px(round(cx-7+t),round(cy-2+q*3+4*math.sin(t/14*3.1)),ramp(ORO,.3+.15*q)) for t in range(15)]; f.R(cx-8,cy-4,cx-7,cy-2,NOG[3])
    elif n==3: m(-3,0,5,5,VER,lambda t:1+.10*math.sin(t*9)); m(4,2,4.6,4.4,['ffffff','f4f0dc','d0c8a0']); [f.px(cx+4+a,cy+2+b,NEG[2]) for a,b in ((-2,0),(1,-1),(1,2))]    # chirimoya
    elif n==4: [m(a,b,4.4,3.4,['ffc060','f08a28','b85a14']) for a,b in ((-4,2),(4,2),(0,-2))]
    elif n==5: m(-3,0,5.4,5.2,['a87850','704828','402410'],lambda t:1+.05*math.sin(t*17)); m(4,2,4.8,4,['8a5a38','5a3420']); m(4,2,3.4,2.6,['ffffff','eef0ea','ccd0c8'])
    elif n==6 or n==11: k=(['ff9ab0','e03c64','8a1838'],['8a78b8','4a3478','20143c'])[n==11]; [m(a,b,2,2,k,al=.1) for a in range(-5,6,3) for b in range(-2,5,3)]; hoja_(-1,-6)
    elif n==7: m(-2,1,5.4,5,['ffd0a0','f89868','d05c50']); f.R(cx-2,cy-3,cx-2,cy+4,'c8504c'); m(5,3,3.4,3,['ffd890','f0a040']); m(5,3,1.4,1.4,['8a4a30','5a2818']); hoja_(-1,-6)
    elif n==8: [(f.G(cx-7+q*5,cy-3+q%2*3,cx-3+q*5,cy+3+q%2*3,['8a5438','5a3018','34180a'],.1,.3,.4)) for q in range(3)]
    elif n==9: [hoja(f,cx+a,cy+b,g,8,2.6,VER) for a,b,g in ((-5,4,-1.0),(0,5,-1.6),(4,4,-2.2))]
    elif n==10: f.G(cx-4,cy-3,cx+4,cy+5,['d8905c','a05c2c','6a3614'],.1,.5,.3); f.R(cx-5,cy-5,cx+5,cy-3,'fff4d8'); f.R(cx-2,cy,cx+2,cy+2,'fff4d8')
    elif n==12: m(0,2,4,5,['ffd860','e0a028','96601a'],lambda t:1+.05*math.sin(t*14)); [f.px(cx+a,cy+b,'8a5a18') for a in range(-3,4,2) for b in range(-1,6,2)]; [linea(f,cx,cy-3,cx+a,cy-7+abs(a)//2,VER[1+abs(a)%3]) for a in (-4,-2,0,2,4)]
    elif n==13: m(-3,0,5,4.2,['fff4a0','f4d83c','b89a1c']); m(4,3,4,3.6,['fffce0','f8e86c','c8b030']); [f.px(cx+4+a,cy+3+b,'fffef0') for a,b in ((0,-2),(0,2),(-2,0),(2,0),(0,0))]
    elif n==14: disco(f,cx,cy+1,6,4,lambda X,Y,d: 'ffffff' if d>.6 else ramp(['8a5a38','4a2a14'],d)); f.R(cx+6,cy,cx+8,cy+1,'ffffff'); f.px(cx-1,cy-6,GRU[1]); f.px(cx+1,cy-7,GRU[1])
    elif n==15: m(-2,0,6,4.4,['ffd070','f48a3c','c84a3c']); m(5,3,3.6,2.6,['ffe48a','f8b83c']); hoja_(-3,-6)
    elif n==16: [m(a,b,2,2,['c8a0e0','7a4aa0','40205c'],al=.08) for a,b in ((-3,-2),(0,-2),(3,-2),(-1,1),(2,1),(0,4))]; hoja_(0,-6)
    elif n==17: [m(a,b,2.6,1.9,['e8d8b0','b89a68','7a6040']) or f.R(cx+a-1,cy+b,cx+a+1,cy+b,VER[1]) for a,b in ((-4,0),(1,-2),(5,1),(0,3),(-4,4))]
    elif n==18: m(0,0,6.4,5,['d8f0a0','88bc58','447a34']); m(3,3,4.4,3,['ffe0a8','f8b068','d88038'])
    else: [m(a,b,2.4,2.4,['7a94d8','40549c','1c2858'],al=.1) for a,b in ((-4,1),(0,-2),(4,1),(0,3),(-3,4),(3,4))]
SAB=('LUCUMA','FRUTILL','BANANA','CHIRIMO','PAPAYA','COCO','GUINDA','DURAZNO','CACAO','MENTA','MANJAR','MORA','ANANA','LIMON','CAFE','MANGO','UVA','PISTACH','MELON','MAQUI')
SAB=('LUCUMA','FRESA','BANANA','CHIRIM.','PAPAYA','COCO','GUINDA','DAMASCO','CACAO','MENTA','MANJAR','MORA','ANANA','LIMON','CAFE','MANGO','UVA','NUEZ','MELON','MAQUI')
def pinguino(f,cx,by,g=1.0):                                    # mascota: pingüina con gorro coral y barquillo
    q=lambda v: round(v*g)
    mancha(f,cx,by-q(15),13*g,16*g,lambda a:1+.05*math.sin(a),NGR_,a=.2); mancha(f,cx,by-q(12),9*g,12.4*g,lambda a:1,['ffffff','f4f4f6','d4d8e0','aab0bc'],a=.05); mancha(f,cx,by-q(33),11*g,10*g,lambda a:1,NGR_,a=.18)
    for s in (-1,1): mancha(f,cx+s*q(4),by-q(31),4.4*g,5*g,lambda a:1,['ffffff','f0f2f6','ccd2dc'],a=.05); mancha(f,cx+s*q(4),by-q(33),1.6*g,2.2*g,lambda a:1,['3a3040','100a14'],a=.3); f.px(cx+s*q(4),by-q(34),'ffffff'); mancha(f,cx+s*q(8),by-q(28),1.8*g,1.2*g,lambda a:1,RSP,a=.05); mancha(f,cx+s*q(6),by,5*g,2.4*g,lambda a:1,NAR,a=.15)
    mancha(f,cx,by-q(29),2.8*g,1.8*g,lambda a:1,NAR,a=.1); mancha(f,cx,by-q(41),11*g,5.6*g,lambda a:1 if math.sin(a)<.2 else .45,COR,a=.12); f.R(cx-q(11),by-q(39),cx+q(11),by-q(37),'ffffff'); mancha(f,cx,by-q(48),2.8*g,2.6*g,lambda a:1,BLA,a=.05)
    [f.px(cx-q(11)+i,by-q(24)+j+(i//5)%2*0,COR[1 if (i//3)%2 else 0] if j<3 else COR[3]) for i in range(q(22)+1) for j in range(4)]; f.G(cx+q(5),by-q(22),cx+q(8),by-q(13),COR,.2,.3,.3)
    linea(f,cx-q(12),by-q(18),cx-q(17),by-q(24),NGR_[1],3); barquillo(f,cx-q(18),by-q(27),q(9),max(3,q(3.4))); bola(f,cx-q(18),by-q(30),max(3,q(4)),RSP,1); mancha(f,cx+q(13),by-q(15),3*g,8*g,lambda a:1,NGR_,a=.2)
NGR_=['7a84a0','48506c','2c324a','1a1e30','0c0e1a']
def heladeria():
    random.seed(10); W,H,YM=608,448,176; S=Salon('heladeria_escarcha','Heladería Doña Escarcha',W,H); f=Fa(W,H,10)
    for y in range(8,YM):
        for x in range(8,W-8): f.px(x,y,ramp(CRM,.13+.08*(x-8)/W+.13*(y-8)/YM+.03*math.sin(x*.045+y*.03)+.012*math.sin(x*.7+y*.5)+r(.02)))
    for x in range(W): [f.px(x,y,ramp(CRM,.55+.035*y+r(.02))) for y in range(8)]; [f.px(x,8+j,ramp(LAC,.12+.12*j)) for j in range(5)]
    for x in range(8,W-8): [f.px(x,13+j,mez(f.P[x,13+j],(96,70,40,255),.30-.05*j)) for j in range(6)]; [f.px(x,YM-7+j,ramp(CRM,.55+.05*j)) for j in range(7)]
    # refrigerador de bebidas con cabezal coral
    a,b=16,72; f.R(a-2,34,b+2,YM+4,NEG[3]); f.G(a-1,35,b+1,YM+3,NEG,.35,.2,.2); f.G(a,36,b,56,COR,.18,.2,.35); f.txt('FRIO',44-f.ancho('FRIO',L5)//2,40,'ffffff',COR[4],L5); f.txt('RICO',44-f.ancho('RICO',L3)//2,49,'ffe6a0',None,L3)
    f.G(a+2,60,b-2,YM-6,['f4fcff','dcecf4','b4ccd8','7c98a8'],.05,.10,.35)
    for fi,yy in enumerate((82,104,126,148,168)):
        x=a+5; q=0
        while x<b-9: x+=(botella if fi<3 else lata)(f,x,yy,fi*3+q//2,('verde','naranja','rojo','turq','oro'))+1; q+=1
        f.R(a+2,yy+1,b-2,yy+3,'e8c040' if fi%2 else 'd4483c'); [f.R(a+6+q*11,yy+1,a+12+q*11,yy+2,'ffffff') for q in range(4)]
    for x in (a+3,b-4): f.R(x,60,x+1,YM-6,'ffffff')
    [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.26)) for x in range(a+3,b-2) for y in range(60,YM-6) if 0<(x+y*.5)%46<5]; f.G(b-1,90,b+1,130,MET,.1,.4,.4)
    # lienzo rosado de sabores con ondas y ojetillos
    x0,y0,x1,y1=88,18,392,122
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): f.px(x,y+round(.9*math.sin(x*.035)),ramp(RSP,.24+.07*math.sin(x*.05+y*.02)+.05*math.sin(x*.21+y*.13)*math.sin(y*.05)+.10*(y-y0)/104+r(.018)))
    for x in range(x0,x1+1): [f.px(x,y1+1+j+round(.9*math.sin(x*.035)),mez(f.P[x,min(YM-1,y1+1+j)],(110,70,50,255),.34-.08*j)) for j in range(4)]
    pinguino(f,110,72,.72); f.txt('DOÑA',126,28,'fff0d0',RSP[5],L5); f.txt('ESCARCHA',126,38,'fff0d0',RSP[5],L5); f.R(126,49,176,50,CRM[1])
    f.R(97,78,176,87,CRM[2]); [f.R(97-i,78+i,97,87-i,CRM[3]) for i in range(5)]; [f.R(176,78+i,176+i,87-i,CRM[3]) for i in range(5)]; f.txt('HECHO EN CASA',137-f.ancho('HECHO EN CASA',L3)//2,80,RSP[5],None,L3)
    f.txt('SABORES',137-f.ancho('SABORES',L5)//2,94,'ffffff',RSP[4],L5)
    [ (barquillo(f,x,113,10,4),bola(f,x,110,5,k,i)) for i,(x,k) in enumerate(((104,'menta'),(120,'crema'),(136,'cafe'),(152,'lila'),(168,'rosa'))) ]
    for q in range(20):
        c,fi=q%4,q//4; X=184+c*52; Y=22+fi*20; f.R(X-1,Y-1,X+21,Y+17,RSP[3]); f.G(X,Y,X+20,Y+16,['ffffff','fbfaf6','eeeae0'],.05,.2,.3); fruta_(f,X+10,Y+8,q); f.txt(SAB[q].replace('.',''),X+23,Y+6,'fff4e4',None,L3)
    # tableros de precios color hueso
    for i,(x,w,L) in enumerate(((92,56,('UN SABOR','1000')),(154,60,('DOS SABORES','1800')),(220,54,('PRECIOS',)),(280,60,('TRES SABORES','2500')),(346,46,('VASO O','BARQUILLO')))):
        f.R(x-1,125,x+w+1,145,CRM[4]); f.G(x,126,x+w,144,['fffdf6','f8f2e2','e8dcc0'],.08,.2,.3)
        for j,t in enumerate(L): F=L5 if len(L)==1 else L3; f.txt(t,x+w//2-f.ancho(t,F)//2,(131 if len(L)==1 else 128+j*8),CRM[5] if j==0 or i==4 else 'b83a48',None,F)
    # meson azul contra el muro, con cajones blancos
    a,b=80,398; f.G(a,156,b,163,AZN,.18,.10,.5); [f.px(random.randint(a,b),random.randint(156,161),AZN[0]) for _ in range(190)]; f.R(a,156,b,156,AZN[0]); f.R(a,164,b,165,AZN[5])
    f.G(a+2,166,b-2,YM+6,LAC,.12,.1,.35)
    for q in range(6): x=a+4+q*53; f.R(x,167,x+49,YM+3,LAC[3]); f.G(x+1,168,x+48,YM+2,LAC,.05,.12,.25); f.R(x+17,172,x+31,173,MET[2]); f.R(x+17,172,x+31,172,MET[0])
    f.R(a+2,YM+4,b-2,YM+7,GRU[4])
    def cubeta(x,y,w,k): f.G(x,y-9,x+w,y,PLT,.2,.25,.4); f.R(x-1,y-10,x+w+1,y-9,PLT[0]); [mancha(f,x+3+q*5,y-10-(q%2),3.4,2.2,lambda a:1,k,a=.08) for q in range((w-2)//5)]
    def conera(x,y): f.G(x,y-8,x+34,y,['d8b888','b8925c','8a6636'],.2,.2,.3); [barquillo(f,x+3+q*5,y-17+(q*5)%4,9,3) for q in range(7)]; f.R(x,y-8,x+34,y-7,'e8cc9c')
    for x,k in ((118,'crema'),(144,'rosa')): cubeta(x,161,22,k)
    conera(84,161); cubeta(268,161,24,'oro'); conera(300,161); [f.G(x,149-j,x+7,161,LAC,.05,.4,.2) or [f.R(x-0,152+i*3-j,x+7,152+i*3-j,LAC[3]) for i in range(3)] for x,j in ((180,2),(190,5),(200,1))]
    f.G(214,150,226,161,['d8f4e8','8ccfb4','4c947c'],.1,.4,.3); [linea(f,216+q*2,150,213+q*3,142+q%3,('ff8ab0','ffd75a','6ac8f0','a0e080','f07070')[q%5]) for q in range(6)]; f.G(234,148,256,161,NEG,.3,.3,.3); f.R(237,150,253,155,'8ff0c0'); f.txt('1800',238,150,'14401c',None,L3)
    cubeta(342,161,22,'menta'); f.G(372,148,380,161,LAC,.02,.3,.2); f.R(374,145,378,148,COR[1]); f.G(384,149,392,161,['ffb8b8','e05c60','a03040'],.1,.4,.3)
    # arco al pasillo del fondo
    ax0,ax1,ay=414,512,62; cx=(ax0+ax1)//2
    den_=lambda X,Y,m=0: ax0-m<=X<=ax1+m and (Y>=ay+34 or ((X-cx)/((ax1-ax0)/2+m))**2+((Y-ay-34)/(34+m))**2<=1)
    for Y in range(ay-6,YM+2):
        for X in range(ax0-7,ax1+8):
            if den_(X,Y):
                v=(Y-ay)/(YM-ay)
                if Y>YM-26: k=ramp(LAC,.30+(.34 if (Y-YM)%7==0 or round((X-cx)/(1+(Y-YM+26)*.03))%15==0 else 0)-.10*(Y-YM+26)/26+r(.02))
                elif Y<ay+16: k=ramp(LAC,.35+.2*v+r(.02))
                else: k=ramp(CRM,.42+.18*v+.16*(abs(X-cx)/50)**2+r(.02))
                f.px(X,Y,k)
            elif den_(X,Y,5): f.px(X,Y,ramp(CRM,.02+.10*((X-cx)/50+1)+.2*(1 if not den_(X,Y,3) else 0)*.4+r(.02)))
    f.G(cx-14,86,cx+14,YM-26,PINO,.35,.2,.3); f.G(cx-10,91,cx+10,YM-28,NEG,.55,.2,.3); f.R(cx-10,104,cx+10,105,PINO[3]); f.R(cx+6,122,cx+8,124,ORO[1])                       # puerta al fondo
    [f.px(X,Y,ramp(PINO,.35+(.22 if (X-ax1)%8==0 else 0)+.2*(Y-86)/70+r(.04))) for X in range(ax1-28,ax1+1) for Y in range(86,YM-26) if den_(X,Y)]
    f.G(ax1-23,95,ax1-9,118,ORO,.3,.3,.3); f.G(ax1-21,97,ax1-11,116,['f0fafc','bcd8e0','7ca0ac'],.1,.3,.3)
    f.G(ax0+8,84,ax0+30,91,LAC,.05,.2,.4); f.R(ax0+10,89,ax0+28,89,GRU[3]); f.G(ax0+5,98,ax0+28,114,RSP,.2,.2,.3); pinguino(f,ax0+16,113,.28); f.G(ax0,132,ax0+26,YM-14,NOG,.3,.3,.3); f.R(ax0,130,ax0+28,132,PINO[0]); [taza(f,ax0+3+q*11,130,q) for q in range(2)]
    for X in (cx-24,cx+22): mancha(f,X,ay+10+0,3.4,1.4,lambda a:1,['ffffff','fff6c8'],a=.02)
    [f.mul(X,Y,.70+.045*(Y-ay)) for X in range(ax0,ax1+1) for Y in range(ay,ay+7) if den_(X,Y)]
    for q,t in enumerate(('UNO','DOS','TRES','POTE')):           # tarjetas rosadas sobre el arco
        x=402+q*32; f.R(x-1,29,x+27,51,PINO[2]); f.G(x,30,x+26,50,RSP,.12,.2,.35); f.txt(t,x+13-f.ancho(t,L3)//2,32,'ffffff',RSP[5],L3); barquillo(f,x+13,44,6,3); [bola(f,x+13+round((j-(q%3)/2)*5),42,3,('rosa','menta','crema')[j],j) for j in range(q%3+1)]
    # tabique vidriado de madera al costado derecho
    a,b=526,W-10; f.G(a,28,b,YM+2,NEG,.55,.1,.1); f.G(a+4,32,b-2,104,['dff0f2','b8d4d8','88a8ac','5c7c80'],.12,.3,.4); [f.R(x,32,x+2,104,NEG[2]) for x in (a+36,)]; f.R(a,64,b,66,NEG[2]); [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.24)) for x in range(a+4,b-2) for y in range(33,104) if (x+y)%44<7]
    f.G(a-4,104,b,112,PINO,.10,.1,.4); f.R(a-4,113,b,113,NOG[4]); vetas(f,a,114,b,YM+1,PINO,14,.30,0); [frasco(f,a+4+q*10,103,q,('rosa','menta','oro','crema')) for q in range(3)]; g=cinta(5,LAC)[0].im; pega(f,g,b-46,104-g.size[1]+8)
    letrero(f,'PASAS SIN APURO',a+38,40,'nogal') if 0 else None
    for x in (150,300,470): mancha(f,x,10,9,2.4,lambda a:1,['ffffff','fffbe0','ffe8a0'],a=.02)                  # focos embutidos
    for cx_ in (150,300,470): [f.mul(x,y,1+.10*(1-abs(x-cx_)/(14+(y-12)*.5))) for y in range(14,YM) for x in range(cx_-70,cx_+71) if abs(x-cx_)<14+(y-12)*.5 and 8<x<W-8]
    f.R(76,60,86,76,'ffffff') if 0 else None
    for y in range(YM+(0),H-15):                                 # ceramica blanca con junta gris
        for x in range(8,W-8):
            if 80<=x<=398 and y<=YM+7 or 14<=x<=74 and y<=YM+4 or 526<=x and y<=YM+2: continue
            u,v=(x-8)//30,(y-YM)//24; i,j=(x-8)%30,(y-YM)%24; f.px(x,y,ramp(LAC,.20+.045*math.sin(u*3.1+v*5.7)+.03*math.sin(x*.04+y*.09)+.025*math.sin((x+y)*.35)*math.sin(y*.16)+(.36 if i==0 or j==0 else -.09 if i==1 or j==1 else 0)+r(.02)))
    for x in range(8,W-8): [f.mul(x,(YM+8 if 80<=x<=398 else YM+3)+j,.66+.05*j) for j in range(7)]
    for cx_ in (150,300,470):                                    # reflejo de los focos en la ceramica
        [f.px(X,Y,mez(f.P[X,Y],(255,255,250,255),.38*(1-((X-cx_)/26)**2-((Y-YM-60)/9)**2))) for X in range(cx_-26,cx_+27) for Y in range(YM+51,YM+70) if ((X-cx_)/26)**2+((Y-YM-60)/9)**2<1]
    for y in range(H-104,H-15): [f.mul(x,y,1+.13*(y-H+104)/90) for x in range(8,W-8) if 210<x+(H-y)*.35<420 and int(x+(H-y)*.35)%52>3]
    bordes(f,CRM[1:],0,16,LAC[1]); CX=W//2
    f.R(8,H-22,CX-26,H-16,COR[4]) if 0 else None
    portal(f,CX,NEG); felpudo(f,CX,'PASE FRIO',COR); S.fondo(f)
    def vitrina_(s,sab):                                          # vitrina curva de helados: borde coral, vidrio combado y cuerpo plateado
        w=156; g=Fa(w+16,104,s); by=97; xl,xr=8,w+7; suelo(g,xl,xr,by-1,6,130)
        com=lambda y: round(5*math.sin(max(0,min(1,(y-14)/(by-14)))*math.pi)**.7)   # comba del costado
        for y in range(20,by+1):
            for x in range(xl+3,xr-2):
                if y<58:                                          # vidrio: adentro, cubetas en dos corridas
                    v=(y-20)/38; k=ramp(['e8f4f8','c8dce4','9cb8c4'],.1+.5*v)
                elif y<63: k=ramp(NEG,.35+.08*(y-58)+r(.03))
                else: v=(y-63)/(by-63); k=ramp(PLT,.16+.50*abs(v-.28)+.04*math.sin(x*.05)+r(.02))
                g.px(x,y,k)
        for fi,(yy,h_) in enumerate(((38,10),(56,14))):
            n=8 if fi==0 else 7; an=(w-22)/n
            for q in range(n):
                X=round(xl+11+q*an); k=sab[(q+fi*3)%len(sab)]; g.R(X,yy-h_+3,round(X+an-2),yy,PLT[3]); g.R(X,yy-h_+3,round(X+an-2),yy-h_+3,PLT[0])
                [mancha(g,X+an*c_,yy-h_*.45+d,an*.27,h_*.30,lambda a,q=q:1+.09*math.sin(a*5+q),k,a=.10) for c_,d in ((.26,-1),(.66,-2),(.46,1.4))]
                g.R(round(X+an/2)-3,yy-1,round(X+an/2)+3,yy+1,'ffffff'); g.R(round(X+an/2)-2,yy,round(X+an/2)+1,yy,COR[2]); fi==0 and linea(g,round(X+an*.7),yy-7,round(X+an*.86),yy-14,PLT[1])
        g.R(xl+6,18,xr-6,20,NEG[2]); g.R(xl+6,21,xr-6,21,'fffbe0'); g.G(xl+4,12,xr-4,18,NEG,.15,.2,.5); g.R(xl+8,12,xr-8,12,NEG[0])
        for y in range(22,58):                                    # brillo del vidrio
            for x in range(xl+8,xr-7):
                e=(x+y*.8)%74
                if e<9: g.px(x,y,mez(g.P[x,y],(255,255,255,255),.42-.03*e))
                elif 13<e<16: g.px(x,y,mez(g.P[x,y],(255,255,255,255),.28))
        g.R(xl+6,57,xr-6,57,'f4fbfd')
        for X in (xl+34,):                                   # sello redondo con copa
            mancha(g,X,79,13,12.4,lambda a:1,NEG,a=.35); mancha(g,X,79,11,10.4,lambda a:1,['d8f0f4','9ccad4','5c96a4'],a=.10); [f_ for f_ in ()]; bola(g,X-3,75,4,'cafe',1); bola(g,X+3,75,4,RSP,2); g.G(X-6,78,X+6,86,ORO,.12,.3,.3); [g.px(X+i,79+j,PINO[3]) for i in range(-6,7) for j in range(7) if (i+j)%4==0]; mancha(g,X,71,1.8,1.8,lambda a:1,COR,a=.1)
        t='DOÑA ESCARCHA'; g.txt(t,xl+60,76,NEG[2],None,L3); g.R(xl+60,84,xl+110,84,COR[2]); [g.R(xr-34,72+q*4,xr-16,73+q*4,PLT[4]) for q in range(4)]
        for lado in (-1,1):                                       # borde coral curvo en cada punta
            for y in range(9,by+1):
                c=com(y); an=9+(2 if 30<y<80 else 0)-(max(0,16-y)); base_=xl-c if lado<0 else xr+c
                for i in range(max(0,an)): g.px(base_+i if lado<0 else base_-i,y,ramp(COR,.10+.05*i+.30*(y/by)**2+(.22 if i==0 and lado>0 else 0)+(-.10 if i in(2,3) else 0)+r(.02)))
        [g.px(x,by-1,NEG[2]) for x in range(xl+4,xr-3)]; return g,by,(4,w+12,30)
    def pendon():                                                 # pendon rosado con la pinguina
        g=Fa(64,132,4); by=126; suelo(g,8,56,by-1,4,120); g.G(8,by-6,55,by,PLT,.2,.3,.4); g.R(10,8,54,10,PLT[1])
        for y in range(11,by-6):
            for x in range(11,54): g.px(x,y,ramp(RSP,.10+.10*math.sin(x*.12+1)+.18*(y/by)+r(.02)) if y>28 else (CRM[0] if ((x-11)//6)%2 else COR[2]))
        [mancha(g,14+q*6,28,3,3,lambda a:1 if math.sin(a)>-.1 else .5,[CRM[0],CRM[1]] if (q%2) else COR[1:3],a=.2) for q in range(7)]
        g.txt('DOÑA',32-g.ancho('DOÑA',L5)//2,37,'ffffff',RSP[5],L5); g.txt('ESCARCHA',32-g.ancho('ESCARCHA',L3)//2,47,'ffffff',RSP[5],L3); pinguino(g,34,by-20,1.05); g.R(13,by-16,51,by-9,CRM[1]); g.txt('QUE RICO',32-g.ancho('QUE RICO',L3)//2,by-15,COR[3],None,L3); return g,by,(8,56,12)
    def congeladora():                                            # congeladora blanca de tapas de vidrio
        g=Fa(104,74,6); by=68; suelo(g,7,98,by-1,5,125); g.G(6,28,98,by-3,LAC,.10,.15,.30); g.R(6,by-3,98,by,GRU[4]); g.G(4,10,100,28,LAC,.03,.2,.3); g.G(9,13,95,25,['d8ecf4','98bccc','5c8494','34545f'],.15,.3,.3)
        [mancha(g,14+q*7,18+(q*5)%6,3.4,2.6,lambda a:1+.1*math.sin(a*3),('rosa','menta','oro','lila','naranja')[q%5],a=.10) for q in range(12)]; [g.px(x,y,mez(g.P[x,y],(255,255,255,255),.35)) for x in range(9,96) for y in range(13,26) if (x+y*2)%40<8]; g.R(51,11,53,27,PLT[1]); g.R(5,29,99,30,GRU[2])
        g.G(14,38,62,56,COR,.2,.2,.3); g.txt('PALETAS',38-g.ancho('PALETAS',L5)//2,43,'ffffff',COR[4],L5); [g.R(74,42+q*4,90,43+q*4,GRU[2]) for q in range(5)]; return g,by,(5,99,26)
    def mesita(): return mesa_redonda_(PLT,LAC,lambda g,cx,cy:(copa_(g,cx-9,cy+3,0),copa_(g,cx+10,cy+1,2),g.R(cx-1,cy-4,cx+4,cy+4,'ffffff')),5,46)
    for n,t in (('vit_a',vitrina_(3,('crema','rosa','menta','oro','cafe'))),('vit_b',vitrina_(8,('lila','naranja','crema','rojo','menta','cafe'))),('pendon',pendon()),('congeladora',congeladora()),('mesa',mesita()),('silla_o',silla_alambre('oeste')),('silla_e',silla_alambre('este')),('gomero',gomero(6,100))): S.pieza(n,t)
    S.pon('vit_a',14,YM+96); S.pon('vit_b',226,YM+96); S.pon('pendon',402,YM+36); S.pon('congeladora',494,YM+62); S.pon('gomero',4,H-24)
    for x,y in ((116,H-86),(178,H-38),(402,H-86),(500,H-38)): S.pon('mesa',x,y); S.pon('silla_e',x-24,y+1); S.pon('silla_o',x+44,y+1)
    S.gente('garzona',206,YM+84); S.muro(0,0,W,YM+8); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,CX-22,H); S.muro(CX+22,H-18,W,H); S.ent=(CX,H-44); S.sal=(CX-22,H-14,CX+22,H)
    S.punto('caja',206,YM+114,'¿Un helado de lúcuma? Dos sabores por el precio de tres.','Hablar',40); S.punto('helados',316,YM+116,'Lúcuma, chirimoya, papaya y uno celeste que nadie ha sabido explicar.','Mirar',36); S.punto('pendon',434,YM+48,'La pingüina no se llama Escarcha. Escarcha es la dueña.','Mirar',26); S.punto('paletas',546,YM+78,'Paletas de agua. Una quedó pegada desde el verano pasado.','Mirar',30)
    S.guarda(Q+'10_heladeria_escarcha.png')
def copa_(g,x,y,n): g.R(x-1,y-3,x+1,y,'c8e4f0'); g.R(x-3,y,x+3,y,'c8e4f0'); [g.R(x-4+j//2,y-9+j,x+4-j//2,y-9+j,'e4f6fc') for j in range(6)]; bola(g,x-1,y-11,3,('rosa','menta','cafe')[n%3],n); bola(g,x+2,y-12,3,'crema',n)
def mesa_redonda_(ks,pata,cosas=None,seed=3,w=52,vidrio=0):
    g=Fa(w+10,64,seed); by=58; cx=(w+10)//2; suelo(g,8,w+2,by-1,6,125)
    if vidrio: [linea(g,cx+a//2,26,cx+a,by-(0 if abs(a)>8 else 6),pata[1 if a<0 else 2],2) for a in (-15,15,-7,7)]
    else: g.G(cx-2,24,cx+2,by-3,pata,.2,.4,.2); mancha(g,cx,by-2,13,3.4,lambda a:1,pata,a=.3)
    disco(g,cx,24,w/2,13.4,lambda X,Y,d: pata[3]); disco(g,cx,21,w/2,13.4,lambda X,Y,d: pata[0] if d>.94 and Y<22 else pata[2] if d>.88 else ramp(ks,.18+.30*((X-cx)/w+(Y-21)/27+.5)+(.13*math.sin(X*1.1+2*math.sin(Y*.7))*math.sin(Y*1.3+X*.2) if vidrio else 0)+r(.03)))
    [g.px(cx-w//4+k+q,28-k,mez(g.P[cx-w//4+k+q,28-k],(255,255,255,255),.45)) for k in range(12) for q in (0,1,2,5)]
    if cosas: cosas(g,cx,21)
    return g,by,(9,w+1,20)
def silla_alambre(cara,ks=LAC,as_=COR,seed=5):                   # silla de fierro blanco con corazon en el respaldo y cojin coral
    g=Fa(34,58,seed); by=52; suelo(g,6,27,by-1,3,110); m=1 if cara=='este' else -1; X=lambda x: x if m==1 else 33-x
    for a,b,d in ((8,6,0),(25,27,0),(11,11,6),(22,23,6)): linea(g,X(a),34,X(b),by-d,ks[2 if d==0 else 4],2 if d==0 else 1)
    for y in range(6,34): q=6+round(2.2*math.sin((y-6)/28*3.1)); g.px(X(q),y,ks[0]); g.px(X(q+1),y,ks[3]); y%6==0 and g.R(min(X(q),X(q+4)),y,max(X(q),X(q+4)),y,ks[2])
    linea(g,X(11),10,X(11),32,ks[3]); mancha(g,X(17),33,10.5,4,lambda a:1,as_,a=.12); [g.px(X(x),37,ks[2]) for x in range(8,27)]; return g,by,(6,27,12)
def silla_mimbre(cara,seed=5):                                   # silla apilable: tubo negro y tejido de mimbre claro, con brazos
    g=Fa(44,66,seed); by=60; suelo(g,8,36,by-1,4,115); tr=lambda x,y,t: ramp(MIM,t+(.20 if (x%4==0) ^ (y%4==0) else -.05 if x%2 and y%2 else .05)+r(.03))
    if cara in('este','oeste'):
        m=1 if cara=='este' else -1; X=lambda x: x if m==1 else 43-x
        for a,b,d in ((14,11,7),(29,31,7)): linea(g,X(a),40,X(b),by-d,NEG[3],1)
        for y in range(7,40): 
            c=9+3.5*(y-7)/33-1.6*math.sin((y-7)/33*3.1); [g.px(X(round(c+i)),y,tr(i,y,.12+.09*i)) for i in range(4)]; g.px(X(round(c-1)),y,NEG[1]); g.px(X(round(c+4)),y,NEG[2])
        [g.px(X(10+i),6,MIM[1]) for i in range(4)]
        for x in range(11,36): t=(x-11)/24; [g.px(X(x),y,tr(x,y,.08+.05*(y-35)+.1*t)) for y in range(35-(1 if .2<t<.8 else 0),41)]; g.px(X(x),41,NEG[2]); g.px(X(x),42,NEG[1])
        for a,b in ((11,8),(33,35)): linea(g,X(a),42,X(b),by,NEG[1],2); 
        for x in range(12,33): y=round(25-2.4*math.sin((x-12)/20*3.1)); g.px(X(x),y,MIM[1]); g.px(X(x),y+1,MIM[2]); g.px(X(x),y+2,NEG[2])
        linea(g,X(33),26,X(32),40,NEG[1],2); return g,by,(8,36,14)
    dor=cara=='norte'
    for a,b in ((12,10),(31,33)): linea(g,a,40,b,by-(0 if not dor else 6),NEG[1 if not dor else 3],2)
    for a,b in ((10,8),(33,35)): linea(g,a,42,b,by-(6 if not dor else 0),NEG[3 if not dor else 1],2 if dor else 1)
    def resp(y0,y1):
        for y in range(y0,y1):
            t=(y-y0)/(y1-y0); w=13-2.6*t if t>.25 else 3+10*(1-(1-t/.25)**2.4)**.5*.97; [g.px(22+e,y,tr(e,y,.10+.13*(e/w+1)*.6+.14*t+(.12 if dor else 0))) for e in range(-round(w),round(w)+1)]; g.px(22-round(w)-1,y,NEG[1]); g.px(22+round(w)+1,y,NEG[2])
    def asi():
        for y in range(34,43): w=12+1.6*math.sin((y-34)/8*1.6); [g.px(22+e,y,tr(e,y,.06+.04*(y-34)+.006*e)) for e in range(-round(w),round(w)+1)]
        g.R(9,43,35,43,NEG[2])
    def brazos(): 
        for s in (-1,1): 
            for q in range(9): g.R(22+s*(13+min(3,q//2))-(0 if s>0 else 1),24+q,22+s*(13+min(3,q//2))+(1 if s>0 else 0),25+q,MIM[1 if q<7 else 3])
            linea(g,22+s*16,33,22+s*13,43,NEG[1],2)
    if dor: asi(); brazos(); resp(16,46)
    else: resp(6,36); asi(); brazos()
    return g,by,(8,36,14)
def cafe():
    random.seed(12); W,H,YM=608,416,168; S=Salon('cafe_once','Café La Once',W,H); f=Fa(W,H,12); BCO=['fbfcfa','eef0ee','dee2e2','c8ced0','a2aab0','78828a']
    for y in range(8,YM):
        for x in range(8,W-8): f.px(x,y,ramp(BCO,.14+.12*(x-8)/W+.10*(y-8)/YM+.03*math.sin(x*.04+y*.03)+.015*math.sin(x*.8+3*math.sin(y*.3))+r(.02)))
    for x in range(W): [f.px(x,y,ramp(BCO,.55+.035*y+r(.02))) for y in range(8)]; [f.px(x,8+j,ramp(LAC,.10+.11*j)) for j in range(6)]
    for x in range(8,W-8): [f.px(x,14+j,mez(f.P[x,14+j],(70,80,96,255),.30-.045*j)) for j in range(7)]; [f.px(x,YM-9+j,ramp(LAC,.10+.09*j)) for j in range(8)]; f.px(x,YM-10,BCO[4]); f.px(x,YM-1,RJP[4])
    def foto_(x0,y0,w,h,n,marco=None,sep=1):                     # fotos pegadas o enmarcadas: viajes y pueblo antiguo, sin gente de cerca
        g=3 if marco else 0
        if marco: f.R(x0-g+1,y0-g+2,x0+w+g+2,y0+h+g+2,BCO[4]); f.G(x0-g,y0-g,x0+w+g,y0+h+g,marco,.15,.3,.3); f.R(x0-1,y0-1,x0+w+1,y0+h+1,marco[-1])
        else: f.R(x0+1,y0+1,x0+w+2,y0+h+2,BCO[4])
        for y in range(y0,y0+h+1):
            for x in range(x0,x0+w+1):
                u,v=(x-x0)/w,(y-y0)/h
                if n==0: c=.42+.16*math.sin(u*6+.5)+.05*math.sin(u*19); k=ramp(['3a78c0','8cc0e8','e0f0f8'],v/c) if v<c else ramp(['f0a878','c0623c','8a3a24','4c2018'],.1+(v-c)*1.1+.22*math.sin(x*.9+2*math.sin(y*.5))+r(.08))
                elif n==1: k=ramp(['5a8cd0','b4d4f0'],v*1.4) if v<.7 else ramp(['4c7c3c','2a4c24'],(v-.7)*3+r(.2)); q=int(v*8); e=abs(u-.5)
                elif n==2: k=ramp(['3c62a8','90b4e0'],v*1.5) if v<.62 else ramp(['6a9c4c','35602c','1c3818'],(v-.62)*2+r(.22))
                elif n==3: k=ramp(['f0ece2','c4bdb0','8a8378','4c4740'],.15+.35*v+.16*math.sin(x*.5)*math.sin(y*.4)+r(.06))
                f.px(x,y,k)
        if n==1:                                                  # castillo de techos en punta
            cx=x0+w//2
            for q in range(4): yy=y0+h-8-q*6; an=round((w*.36)*(1-q*.2)); f.R(cx-an+3,yy-3,cx+an-3,yy+2,'f4f4ee'); [f.R(cx-an-1+j,yy-4-j,cx+an+1-j,yy-4-j,('2c3444','465268','5c6a84')[j]) for j in range(3)]; [f.R(cx-an+5+i*5,yy-1,cx-an+6+i*5,yy+1,'50586c') for i in range(max(1,(an*2-8)//5))]
        if n==2:                                                  # iglesia de dos torres de piedra
            cx=x0+w//2; yb=y0+round(h*.74); f.G(cx-9,yb-10,cx+9,yb,['e0b890','b08058','7a5438'],.15,.3,.3)
            for s_ in (-1,1): f.G(cx+s_*9-3,yb-19,cx+s_*9+3,yb,['e8c49c','b88860','805a3c'],.1,.4,.2); f.R(cx+s_*9-1,yb-16,cx+s_*9+1,yb-12,'4c3424'); [f.R(cx+s_*9-3+j,yb-20-j,cx+s_*9+3-j,yb-20-j,'9a4c34') for j in range(4)]
            mancha(f,cx,yb-1,2.6,5,lambda a:1,['4c3424','2c1c14'],a=.2)
        if n==3:                                                  # casa y carreta en sepia
            yb=y0+h-4; f.R(x0+3,yb-9,x0+w//2+2,yb,'d8d0c0'); [f.R(x0+2+j,yb-10-j,x0+w//2+3-j,yb-10-j,'5c564c') for j in range(4)]; f.R(x0+7,yb-5,x0+9,yb,'4c463e'); a=x0+round(w*.76); [f.px(round(a+4*math.cos(math.radians(t))),round(yb-3+4*math.sin(math.radians(t))),'2c2822') for t in range(0,360,12)]; f.R(a-8,yb-6,a+3,yb-4,'443e36')
    for q in range(3): foto_(22,24+q*42,30,36,q)                 # columna de fotos de viaje
    # extintor con su letrero
    f.R(75,84,87,97,ROJ[3]); f.G(76,85,86,96,['ff7a70','e0342c','b01c1c'],.2,.2,.3); f.txt('SOS',81-f.ancho('SOS',L3)//2,88,'ffffff',None,L3); f.R(79,102,83,105,NEG[2]); f.G(77,106,85,130,ROJ,.08,.5,.25); f.R(77,115,85,120,'f6f2e4'); linea(f,84,103,90,112,NEG[1],1); f.px(80,107,'ffffff'); f.R(76,131,86,131,BCO[4])
    # vano blanco hacia la bodega con sillas apiladas
    a,b=108,164; f.R(a-12,38,b+12,YM,BCO[4]); f.G(a-11,39,b+11,YM-1,LAC,.03,.25,.2); f.R(a-14,34,b+14,39,LAC[1]); f.R(a-14,40,b+14,40,BCO[4]); f.R(a-6,45,a-5,YM-1,BCO[3]); f.R(b+5,45,b+6,YM-1,BCO[4])
    for y in range(48,YM):
        for x in range(a,b+1): f.px(x,y,ramp(['8a9cae','5c6c80','3a4658','242c3a'],.12+.4*(y-48)/120+.5*((x-a)/56)*.6+r(.02)) if y<146 else ramp(RJP,.45+.3*(x-a)/56+r(.04)))
    f.G(a,48,a+15,YM-1,['f4f6f6','dce2e6','b0bac4','8894a0'],.05,.45,.15); [f.px(a+16,y,'2c3444') for y in range(48,YM)]; foto_(a+22,64,12,18,0); foto_(a+2,70,10,14,3)
    for q in range(5): y=132-q*6; f.R(a+27,y,b-6,y+3,NEG[2]); f.R(a+27,y,b-6,y,NEG[0]); linea(f,b-8,y,b-4,y-14,NEG[1],2)
    for x in (a+28,a+42): linea(f,x,136,x-1,152,NEG[3],2)
    # cuadro grande del cafe
    x0,y0,w,h=196,24,68,60; f.R(x0-5,y0-3,x0+w+8,y0+h+8,BCO[4]); f.G(x0-7,y0-6,x0+w+6,y0+h+5,NGR_,.62,.2,.2); f.R(x0-7,y0-6,x0+w+6,y0-6,NGR_[1])
    for y in range(y0,y0+h):
        for x in range(x0,x0+w): u,v=(x-x0)/w,(y-y0)/h; f.px(x,y,ramp(['f4e2bc','e0bc88','b88452','7c4c2c'],.10+.55*abs(u-.6)*1.1+.35*abs(v-.45)+.05*math.sin(x*.3+y*.2)+r(.04)))
    f.txt('AROMA',x0+40-f.ancho('AROMA',L5)//2,y0+5,NOG[4],None,L5)
    for q in range(54): X,Y=x0+2+random.random()**1.6*26,y0+18+random.random()*38; mancha(f,X,Y,2.6,1.9,lambda a:1,['7a4a30','4a2818','28120a'],a=.15); f.px(round(X),round(Y),'1c0c06')
    mancha(f,x0+44,y0+45,19,6,lambda a:1,['fffaf0','ecdcc0','c0a07c'],a=.12); 
    for j in range(20): an=13-(j/20)**2.2*7; [f.px(round(x0+44+e),y0+24+j,ramp(['fffdf6','f4e6cc','d0b088','94704c'],.10+.32*(e+an)/an+.01*j)) for e in range(-round(an),round(an)+1)]
    [linea(f,x0+57+(0 if t<2 else 0),y0+28,x0+61,y0+31,'d0b088',2) for t in (0,)]; linea(f,x0+61,y0+31,x0+55,y0+38,'c0a07c',2); mancha(f,x0+44,y0+24,13,3.6,lambda a:1,['fffdf6','f0dcb8'],a=.1); mancha(f,x0+44,y0+24,11,2.7,lambda a:1,['a86a3c','6c3c1e','42200e'],a=.15); [f.px(round(x0+44+3*math.sin(t*.9)+t*.8-4),y0+24+(t%3)-1,'f4dcb0') for t in range(10)]
    for s_ in (0,1): [f.px(round(x0+39+s_*9+2.4*math.sin(t*.5+s_)),y0+20-t,mez(f.P[round(x0+39+s_*9+2.4*math.sin(t*.5+s_)),y0+20-t],(255,255,255,255),.55-.05*t)) for t in range(9)]
    # patentes y lata de coleccion, chuecas
    def chapa(x,y,t,ks,k,giro,F=L5):
        w_=f.ancho(t,F)+8; p=Fa(w_,14,3); p.G(0,0,w_-1,13,ks,.10,.2,.3); p.R(0,0,w_-1,0,ks[0]); p.R(1,12,w_-2,12,ks[-1]); p.txt(t,4,4,k,None,F); [p.px(q,2,ks[-1]) for q in (3,w_-4)]
        for X in range(w_):
            for Y in range(14): f.px(x+X,y+Y+round(X*giro)+1,BCO[4])
        for X in range(w_): [f.px(x+X,y+Y+round(X*giro),p.P[X,Y][:3]) for Y in range(14)]
    chapa(286,22,'CAFE',NGR,'d8dce0',.16); chapa(288,54,'TE 1735',['ffffff','f0f2f0','c8ccc8','8c9490'],'1c2430',-.22,L3); foto_(352,24,28,24,3,CAO); foto_(188,104,16,20,3,CAO); foto_(222,102,34,24,3,CAO); foto_(284,96,22,16,3,CAO)
    f.R(348,66,376,94,NGR[3]); f.G(350,68,374,92,['ffffff','f4f4f0','d8d8d0'],.05,.2,.2); [f.R(353,73+q*3,353+(18,14,17,9,16)[q],73+q*3,'8c94a0') for q in range(5)]; mancha(f,368,88,2.4,2.4,lambda a:1,ROJ,a=.2)
    # equipo de musica sobre repisa negra
    f.R(206,150,318,152,NGR[1]); f.R(206,153,318,155,NGR[4]); [f.px(x,150,NGR[0]) for x in range(206,319)]
    for x in (212,310): linea(f,x,155,x+(4 if x<250 else -4),YM-2,NGR[3],2)
    for x in (210,292): f.G(x,130,x+18,149,['e8c89c','c09864','8c683c'],.15,.25,.3); f.G(x+2,132,x+16,147,NGR,.35,.2,.2); mancha(f,x+9,142,4.4,4.4,lambda a:1,NGR,a=.1); mancha(f,x+9,142,1.6,1.6,lambda a:1,PLT,a=.1); mancha(f,x+9,135,2,2,lambda a:1,NGR,a=.05)
    f.G(232,139,258,149,CAO,.2,.25,.3); f.G(234,141,256,146,NGR,.4,.1,.2); mancha(f,240,144,2,2,lambda a:1,ORO,a=.1); f.R(246,142,254,143,'ffcf6a'); f.G(262,122,288,149,PLT,.10,.25,.3); f.R(265,125,285,130,'2c4c70'); f.txt('88',267,126,'8fd8ff',None,L3); [f.R(265+q*5,133,268+q*5,135,PLT[3]) for q in range(4)]; f.R(265,139,285,143,PLT[4]); f.R(265,139,285,139,NEG[2]); [f.px(266+q*3,146,PLT[4]) for q in range(6)]
    f.G(266,114,282,121,LAC,.1,.2,.4); f.R(268,116,274,118,GRU[2]); linea(f,276,114,280,104,GRU[2],1)
    # refrigerador rojo de puerta de vidrio
    a,b=388,444; f.R(a-2,66,b+3,YM+4,RJP[5]); f.G(a-1,60,b+1,YM+3,ROJ,.20,.2,.25); [f.R(a+1+j//2,59-j,b-1-j//2,59-j,ROJ[1 if j<3 else 2]) for j in range(5)]; f.G(a+5,68,b-5,YM-8,['ffffff','eef6fa','c8dce6','90a8b4'],.03,.10,.32); f.txt('BIEN',416-f.ancho('BIEN',L5)//2,72,ROJ[2],None,L5); f.txt('HELADO',416-f.ancho('HELADO',L3)//2,80,NEG[1],None,L3)
    for fi,yy in enumerate((104,125,146,158)):
        x=a+8; q=0
        while x<b-12: x+=(botella if fi<3 else lata)(f,x,yy,q//2+fi*2,(('negro','cafe'),('naranja','oro'),('verde','turq'),('rojo','oro'))[fi][:2])+0; q+=1
        f.R(a+5,yy+1,b-5,yy+2,'ffffff'); f.R(a+5,yy+3,b-5,yy+3,'a8b8c4')
    [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.30)) for x in range(a+5,b-4) for y in range(68,YM-8) if 0<(x+y*.6)%52<5]; f.G(a+1,104,a+4,132,MET,.1,.4,.3)
    # ventilador negro de muro
    mancha(f,458,40,14,15,lambda a:1,NGR,a=.35); [linea(f,458,40,round(458+12*math.cos(q*.42)),round(40+13*math.sin(q*.42)),GRU[3+q%2]) for q in range(15)]; mancha(f,458,40,3.4,3.4,lambda a:1,PLT,a=.2); linea(f,470,44,484,50,NGR[2],3)
    # pizarra de la once con marco de madera, detras del meson
    x0,y0,x1,y1=494,26,590,104; f.R(x0-2,y0,x1+4,y1+4,BCO[4]); f.G(x0-4,y0-4,x1+4,y1+4,ROBLE_,.15,.25,.3); [f.px(x,y,ramp(['4a5450','333c3a','222a2a'],.30+.10*math.sin(x*.07+y*.09)+.06*math.sin(x*.5+y*.2)+r(.05))) for x in range(x0,x1+1) for y in range(y0,y1+1)]
    f.txt('LA ONCE',542-f.ancho('LA ONCE',L5)//2,32,'ffe9a8',None,L5); f.R(512,42,572,42,'e8e4d8')
    for q,(t,k) in enumerate((('TE CON LECHE','900'),('PAN CON PALTA','1800'),('TORTA','1500'),('CAFE','1200'),('SOPAIPILLA','500'))): f.txt(t,499,49+q*9,'f4f0e4',None,L3); f.txt(k,588-f.ancho(k,L3),49+q*9,'ffb0a0',None,L3)
    mancha(f,520,100,4,3,lambda a:1,['ffffff','e0dccc'],a=.1); f.R(500,100,512,103,'e8e4d8')
    f.R(484,126,598,128,ROBLE_[1]); f.R(484,129,598,130,ROBLE_[4]); x=488; q=0
    while x<588: x+=(tarro if q%3 else taza)(f,x,125,q)+2; q+=1
    # piso rojo de cemento encerado, gastado
    for y in range(YM,H-15):
        for x in range(8,W-8): f.px(x,y,ramp(RJP,.34+.09*math.sin(x*.021+1.7*math.sin(y*.027))+.06*math.sin(y*.05+x*.013+2)+.035*math.sin(x*.19+2*math.sin(y*.23))+.10*(y-YM)/220+(-.10 if random.random()<.012 else 0)+r(.035)))
    for cx,cy,rx,ry in ((136,YM+34,30,20),(300,YM+62,90,26),(470,YM+150,70,24),(120,YM+176,80,20)): [f.px(x,y,mez(f.P[x,y],(236,170,150,255),.20*(1-((x-cx)/rx)**2-((y-cy)/ry)**2))) for x in range(cx-rx,cx+rx+1) for y in range(cy-ry,cy+ry+1) if 8<=x<W-8 and YM<=y<H-15 and ((x-cx)/rx)**2+((y-cy)/ry)**2<1]
    for q in range(16):                                          # grietas finas del cemento viejo
        x,y=random.randint(20,W-20),random.randint(YM+20,H-30)
        for t in range(random.randint(12,34)): x+=random.choice((0,1,1)); y+=random.choice((-1,0,0,1)); 8<x<W-8 and YM<y<H-15 and f.px(x,y,ramp(RJP,.72))
    for x in range(8,W-8): [f.mul(x,YM+(4 if 386<x<448 else 0)+j,.62+.05*j) for j in range(8)]
    for y in range(H-96,H-15): [f.mul(x,y,(1+.42*(y-H+96)/90,1+.34*(y-H+96)/90,1+.26*(y-H+96)/90)) for x in range(8,W-8) if (60<x+(H-y)*.3<230 or 400<x+(H-y)*.3<570) and int(x+(H-y)*.3)%56>3]
    # bajada tejida gris, blanca y roja junto a la puerta de adentro
    for y in range(YM+14,YM+44):
        for x in range(94,180): v=(y-YM-14)//3; f.px(x,y,ramp((['f4f0ea','d8d2c8'],['6c6c74','4c4c54'],['c8544c','943430'],['2c2c32','1c1c22'])[(0,1,0,2,1,3,0,1,2,1)[v%10]],.3+(.3 if (x+y)%3==0 else 0)+r(.12)))
    [f.R(92-(y%2),y,93,y,'e8e2d6') or f.R(180,y,181+(y%2),y,'e8e2d6') for y in range(YM+15,YM+44,2)]; [f.mul(x,YM+44+j,.72+.1*j) for x in range(94,182) for j in range(3)]
    bordes(f,BCO[1:],0,16,LAC[1]); CX=W//2
    for a,b in ((36,236),(372,572)):                             # vitrinas de madera a la calle
        f.R(a,H-15,b,H-1,ROBLE_[4]); f.G(a+2,H-13,b-2,H-8,['f4fbfd','d0e8f0','a4ccd8'],.1,.2,.3); [f.R(x,H-15,x+2,H-6,ROBLE_[2]) for x in range(a,b,66)]; f.R(a,H-6,b,H-1,ROBLE_[2])
    portal(f,CX,ROBLE_); felpudo(f,CX,'LA ONCE',ROJ); S.fondo(f)
    def servido(n):
        def g_(g,cx,cy):
            taza(g,cx-15,cy+5,n); taza(g,cx+6,cy+1,n+1)
            if n%2: disco(g,cx-1,cy-4,6,3,lambda X,Y,d:'ffffff'); queque(g,cx-6,cy-4,n)
            else: g.G(cx-3,cy-8,cx+2,cy-1,['e8f8ff','b0d4e0','7ca4b4'],.1,.4,.3); g.R(cx-2,cy-10,cx+1,cy-8,MET[1])
        return mesa_redonda_(['8aa0a0','5a7072','3a4c50','243236','141e22'],NGR,g_,5+n,66,1)
    def meson_():                                                 # meson de madera con vitrina de kuchenes y maquina de cafe
        g=Fa(146,96,7); by=90; suelo(g,7,138,by-1,5,130); vetas(g,5,46,140,by,ROBLE_,16,.32,0); g.R(5,by-4,140,by,ROBLE_[5]); g.G(3,40,142,47,ROBLE_,.05,.1,.5); g.R(3,48,142,49,ROBLE_[5])
        mancha(g,34,68,15,14,lambda a:1,ROBLE_,a=.62); mancha(g,34,68,13,12,lambda a:1,CRE,a=.1); g.G(27,64,39,74,NOG,.3,.3,.3); g.R(40,66,42,71,NOG[3]); [g.px(30+q*3+(t%2),62-t,NOG[3]) for q in range(3) for t in range(5)]
        g.R(66,17,120,40,ROBLE_[4]); g.G(68,19,118,39,['fffbe8','f8ecc8','d8c498'],.05,.15,.3); g.R(68,29,118,30,PLT[1]); x=70; q=0
        while x<106: x+=torta(g,x,28,q)+2; q+=1
        x=70
        while x<108: x+=queque(g,x,39,q)+3; q+=1
        [g.px(x,y,mez(g.P[x,y],(255,255,255,255),.32)) for x in range(68,119) for y in range(19,40) if (x+y)%30<5]; g.R(65,15,121,17,ROBLE_[1])
        g.G(8,14,52,39,PLT,.10,.25,.35); g.G(8,8,52,15,COR,.2,.3,.3); g.R(8,16,52,17,PLT[5]); [ (g.R(x,24,x+8,26,PLT[4]),linea(g,x+4,26,x+4,29,PLT[5]),taza(g,x-1,37,n)) for n,x in enumerate((14,34)) ]; g.R(10,37,50,39,PLT[5]); [taza(g,12+q*12,8,q) for q in range(3)]; mancha(g,48,20,2,2,lambda a:1,ROJ,a=.1)
        g.G(124,24,138,39,NGR,.3,.3,.3); g.R(126,27,136,31,'8fe0b0'); return g,by,(5,141,30)
    def collage():                                                # marco de pino con seis fotos, apoyado en el suelo
        g=Fa(52,62,3); by=56; suelo(g,6,46,by-1,4,110); g.G(5,6,46,by,PINO,.12,.25,.3); g.G(10,11,41,by-5,LAC,.05,.2,.2)
        for q in range(6): x,y=12+q%2*15,14+q//2*12; g.R(x,y,x+12,y+9,'4c4840'); [g.px(X,Y,ramp(['e8e2d4','b4ada0','6c665c'],.2+.35*(Y-y)/9+.2*math.sin(X+q)+r(.1))) for X in range(x+1,x+12) for Y in range(y+1,y+9)]
        return g,by,(6,46,10)
    for n,t in (('m0',servido(0)),('m1',servido(1)),('meson',meson_()),('collage',collage()),('este',silla_mimbre('este')),('oeste',silla_mimbre('oeste')),('sur',silla_mimbre('sur')),('norte',silla_mimbre('norte')),('verde',monstera(4,.8))): S.pieza(n,t)
    S.pon('collage',34,YM+20); S.pon('meson',456,YM+78); S.pon('verde',8,H-20)
    for i,(x,y) in enumerate(((88,YM+112),(262,YM+96),(112,YM+206),(436,YM+190))): S.pon('m%d'%(i%2),x,y); S.pon('este',x-32,y+2); S.pon('oeste',x+64,y+2); S.pon('sur',x+16,y-34)
    S.gente('garzona',446,YM+72); S.muro(0,0,W,YM+5); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,CX-22,H); S.muro(CX+22,H-18,W,H); S.ent=(CX,H-44); S.sal=(CX-22,H-14,CX+22,H)
    S.punto('caja',452,YM+98,'La once es sagrada, joven. ¿Le sirvo un tecito?','Hablar',40); S.punto('radio',262,YM+14,'Suena un bolero. El parlante izquierdo se la sabe mejor que el derecho.','Mirar',34); S.punto('patentes',330,YM+14,'Té 1735. Dicen que era la patente de un camión que repartía leche.','Mirar',26); S.punto('fotos',56,YM+34,'Viajes de clientes. Ninguno pagó la foto con café, pero la dejaron.','Mirar',30)
    S.guarda(Q+'12_cafe_once.png')
ROBLE_=['e8bc84','c8945c','a06e3c','785028','54361a','36220e']
if __name__=='__main__':
    w=sys.argv[1:] or ['heladeria']
    for n in w: globals()[n]()
