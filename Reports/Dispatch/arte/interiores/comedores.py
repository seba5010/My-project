# La Chancha Dorada y Tacita de Greda, fieles a las fotos del interior. Textos, letreros y chancha inventados.
#  Chancha: muro blanco y rincon rojo, pizarras con marco de troncos, televisor, espejo largo, tejido andino corrido, mesas de rodaja de tronco, sillas de palo oscuro, ceramica blanca de junta negra.
#  Tacita: muros blancos con zocalo rojo, paneles de palet con tazas colgadas, letrero redondo, pizarras con frases, puerta alta a la calle, fotos chicas de marco rojo, ceramica de greda.
from dulces import *
NGM=['a87848','7a4e2c','54331c','382010','221208','140a04']; TRO=['f0c48c','d49a5c','b0743a','865024','5c3416','3a1f0c']; BL=['ffffff','f7f6f2','eae8e2','d6d3cc','b4b0a8','8a867e']; RJM=['e86a5c','cc3c34','a82824','80191a','5a1012','38080a']; PZ=['4c5654','343e3c','242c2c','161c1c']
PAL_=['b07a4c','8a5830','6a3e1e','4c2a12','341a0a','200e04']; GRD=['d8806a','b85a44','98412e','742c1e','521c12','34100a']
def jarrito(f,x,y,n): ks=P(('greda','turq','oro')[n%3]); bol(f,x+5,y-5,5,5,ks,.08,.6); f.R(x+2,y-11,x+8,y-8,ks[1]); return 14
def muro_cal(f,W,YM,x0=8,x1=None,ks=BL):
    for y in range(8,YM):
        for x in range(x0,(x1 or W-8)): f.px(x,y,ramp(ks,.13+.12*(x-8)/W+.11*(y-8)/YM+.035*math.sin(x*.037+y*.031)+.018*math.sin(x*.6+2.4*math.sin(y*.22))+r(.022)))
def cornisa(f,W,ks):
    for x in range(W): [f.px(x,y,ramp(ks,.50+.04*y+r(.03))) for y in range(8)]; [f.px(x,8+j,ramp(ks,.12+.13*j)) for j in range(5)]
    [f.px(x,13+j,mez(f.P[x,13+j],(60,50,46,255),.32-.045*j)) for x in range(8,W-8) for j in range(7)]
def tiza(f,x0,y0,x1,y1): [f.px(x,y,ramp(PZ,.26+.10*math.sin(x*.07+y*.09)+.07*math.sin(x*.45+y*.21)+.16*(y-y0)/(y1-y0)+r(.05))) for x in range(x0,x1+1) for y in range(y0,y1+1)]
def tronquitos(f,x0,y0,x1,y1,ks=NGM):                            # marco de ramas que se cruzan en las esquinas
    f.R(x0,y0+3,x1+5,y1+5,BL[4])
    for yy in (y0-3,y1+3): [f.px(x,yy+j+round(.8*math.sin(x*.23+yy)),ramp(ks,.08+.15*j+.10*math.sin(x*.5+j)+r(.05))) for x in range(x0-9,x1+10) for j in range(-2,4)]
    for xx in (x0-3,x1+3): [f.px(xx+i+round(.8*math.sin(y*.21+xx)),y,ramp(ks,.08+.15*(i+2)+.10*math.sin(y*.5+i)+r(.05))) for y in range(y0-9,y1+10) for i in range(-2,4)]
    for xx in (x0-3,x1+3):
        for yy in (y0-3,y1+3): linea(f,xx-3,yy-3,xx+3,yy+3,'d8b888'); linea(f,xx+3,yy-3,xx-3,yy+3,'a88458')
def escribe(f,cx,y,L,paso=9):
    for q,(t,k) in enumerate(L): f.txt(t,cx-f.ancho(t,L3)//2,y+q*paso,k,None,L3)
def andino(f,x0,x1,y0,y1):                                      # tejido andino: franjas, rombos y escalerado
    FR=((0,1,NGR),(1,3,NAR),(3,4,NGR),(4,13,RJM),(13,14,NGR),(14,16,VER),(16,17,NGR)); h=y1-y0+1
    for x in range(x0,x1+1):
        for j in range(h):
            v=j*17/h; k=[c for a,b,c in FR if a<=v<b]; c=k[0] if k else NGR; t=.25; o=0
            if 4<=v<13:
                a=abs((x%26)-13); b=abs(v-8.5); d=a*.62+b
                c=RJM if d>5.4 else ORO if d>4.3 else NGR if d>2.8 else NAR if d>1.4 else BLA
                if a>9 and b<2.2: c=TUR_ if b<1 else NGR
            f.px(x,y0+j+o,ramp(c,t+(.10 if x%2 else 0)+(.12 if j%2 else 0)+r(.05)))
    [f.px(x,y1+1+j,mez(f.P[x,y1+1+j],(40,30,30,255),.32-.09*j)) for x in range(x0,x1+1) for j in range(3)]
TUR_=['8ce0dc','38a8b0','1c7080']
def losa(f,W,H,YM,ks,tx=30,ty=24,jun=.6,seed=1,dent=0,var=.045):
    for y in range(YM,H-15):
        for x in range(8,W-8):
            u,v=(x-8)//tx,(y-YM)//ty; i,j=(x-8)%tx,(y-YM)%ty; f.px(x,y,ramp(ks,.20+var*math.sin(u*3.1+v*5.7+seed)+.03*math.sin(x*.04+y*.09)+dent*math.sin(x*.33+2*math.sin(y*.19+u))+.02*math.sin((x+y)*.35)*math.sin(y*.16)+(jun if i==0 or j==0 else -.09 if i==1 or j==1 else .08 if i==tx-1 or j==ty-1 else 0)+r(.025)))
    for x in range(8,W-8): [f.mul(x,YM+j,.60+.055*j) for j in range(8)]
def silla_palo(cara,ks,asi,bolita=0,seed=5):                     # silla de palo: patas gruesas, respaldo de tablas verticales (o travesaños con bolita)
    g=Fa(42,72,seed); by=66; suelo(g,7,35,by-1,4,120)
    pal=lambda x0,x1,y0,y1,t=0: [g.px(x,y,ramp(ks,.12+t+.42*(x-x0)/max(1,x1-x0)+.09*math.sin(y*.42+x)+(.30 if min(y-y0,y1-y)<2 else 0)+r(.04))) for x in range(x0,x1+1) for y in range(y0,y1+1)]
    ASI=lambda x0,x1,y0,y1: ([g.px(x,y,ramp(asi,.08+.45*(y-y0)/(y1-y0)+.10*abs((x-x0)/(x1-x0)-.4)+r(.03))) for x in range(x0,x1+1) for y in range(y0,y1+1) if not(y in(y0,) and x in(x0,x1))],g.R(x0,y1+1,x1,y1+4,ks[2]),g.R(x0,y1+4,x1,y1+4,ks[4]))
    if cara in('este','oeste'):
        m=cara=='este'; X=lambda x: x if m else 41-x; P2=lambda a,b,y0,y1,t=0: pal(min(X(a),X(b)),max(X(a),X(b)),y0,y1,t)
        P2(12,14,44,by-7,.25); P2(27,29,44,by-7,.25); P2(8,11,6,by); ASI(min(X(9),X(33)),max(X(9),X(33)),37,41); P2(30,33,45,by); P2(12,29,by-10,by-9,.2)
        if bolita: mancha(g,X(9),5,3,3,lambda a:1,ks,a=.08)
        else: g.R(min(X(7),X(12)),6,max(X(7),X(12)),9,ks[1])
        return g,by,(7,35,14)
    dor=cara=='norte'
    def resp(y0,y1):
        pal(7,10,y0,y1+ (0 if not dor else 0)); pal(31,34,y0,y1,.12)
        if bolita: [mancha(g,x,y0-1,3.2,3.2,lambda a:1,ks,a=.08) for x in (9,33)]; [pal(11,30,y,y+4,.04) for y in (y0+4,y0+12,y0+20)]; [g.px(x,y0+3+round(1.4*math.cos((x-20.5)/10*1.5)*-1)+1,ks[0]) for x in range(11,31)]
        else: pal(7,34,y0+1,y0+6,-.02); [pal(x,x+4,y0+7,y1-(4 if not dor else 6),.05*q) for q,x in enumerate((13,19,25))]; pal(9,32,y1-5,y1-2,.08)
    if dor: [pal(x,x+2,50,by-8,.25) for x in (10,29)]; ASI(8,33,38,44); resp(14,by)
    else: resp(4,40); [pal(x,x+2,48,by-8,.25) for x in (10,29)]; ASI(7,34,38,45); [pal(x,x+3,50,by) for x in (7,31)]; pal(11,30,by-9,by-8,.2)
    return g,by,(7,35,14)
def mesa_tronco(seed,cosas=None,w=104):                          # rodaja de tronco de dos lobulos, barnizada, sobre pie de tronco
    rn=random.Random(seed); g=Fa(w+12,82,seed); by=76; c=((w*.33,26,w*.30,17),(w*.70,24,w*.31,18)); f1,f2=rn.random()*6,rn.random()*6; suelo(g,12,w,by-1,7,130)
    def dn(X,Y):
        e=9
        for q,(cx,cy,rx,ry) in enumerate(c): u,v=(X-6-cx)/rx,(Y-cy)/ry; a=math.atan2(v,u); e=min(e,math.hypot(u,v)/(1+.05*math.sin(a*3+f1+q)+.035*math.sin(a*7+f2)))
        return e
    for X in range(w//2-15,w//2+27):                             # pie
        for Y in range(38,by): 
            a=(X-w//2-6)/21; an=1-.22*math.sin((Y-38)/38*3.1); 
            if abs(a)<an: g.px(X,Y,ramp(NGM,.22+.30*(a+1)/2+.16*math.sin(X*.9+1.5*math.sin(Y*.18))+.20*(Y<50)+r(.05)))
    for Y in range(2,60):
        for X in range(2,w+10):
            if dn(X,Y)<=1: continue
            for d in range(1,10):
                if dn(X,Y-d)<=1: g.px(X,Y,ramp(NGM,.10+.055*d+.18*math.sin(X*.8+1.3*math.sin(Y*.5))+.15*(X/w)+r(.06))); break
    for Y in range(2,52):
        for X in range(2,w+10):
            e=dn(X,Y)
            if e<=1:
                q=min(range(2),key=lambda i:math.hypot((X-6-c[i][0])/c[i][2],(Y-c[i][1])/c[i][3])); cx,cy,rx,ry=c[q]; d=math.hypot((X-6-cx)/rx,(Y-cy)/ry); a=math.atan2(Y-cy,X-6-cx)
                t=.20+.12*math.sin(d*26+1.4*math.sin(a*3+q)+.8*math.sin(a*5))+.16*(1-d)+.12*((X-6)/w)+(.30 if d<.06 else 0)+(.22 if abs(math.sin(a*1.5+q+seed))<.03 and d>.25 else 0)+(-.16 if e>.94 and Y<cy else .16 if e>.93 else 0)+r(.03); g.px(X,Y,ramp(TRO,max(0,min(.97,t))))
    for X in range(6,w+4):
        for Y in range(4,46):
            if dn(X,Y)<.88 and (X+Y*1.6)%64<9: g.px(X,Y,mez(g.P[X,Y],(255,250,235,255),.26))
    if cosas: cosas(g,w//2+6,24)
    return g,by,(10,w+2,26)
def alcuza(g,x,y): g.G(x,y-13,x+4,y,['5a7a4a','34502c','1c3018'],.1,.5,.2); g.R(x+1,y-16,x+3,y-13,NEG[1]); g.G(x+6,y-9,x+9,y,['ffffff','e4ecf0','b8c4cc'],.1,.4,.2); g.R(x+6,y-11,x+9,y-9,MET[2])
def servill(g,x,y): g.G(x,y-8,x+9,y,BL,.05,.3,.3); [g.px(x+1+q,y-9-(q%3),'ffffff') for q in range(8)]; g.R(x,y-3,x+9,y,TRO[2])
def farolito(f,x,y0,y1):                                        # farol colgante de papel rojo y tablillas, encendido
    f.R(x,y0,x,y1,NEG[2]); f.G(x-9,y1,x+9,y1+3,NGM,.1,.3,.3); f.G(x-7,y1+4,x+7,y1+22,['fff0a8','ffb84c','e86a34','a83020'],.05,.35,.25); [f.R(x+a,y1+4,x+a,y1+22,NGM[2]) for a in (-7,-2,3,7)]; f.R(x-9,y1+23,x+9,y1+24,NGM[2]); f.R(x-7,y1+13,x+7,y1+13,NGM[3])
    for Y in range(y1-22,y1+50):
        for X in range(x-44,x+45):
            d=math.hypot((X-x)/44,(Y-y1-13)/34)
            if .24<d<1 and 8<=X<f.im.size[0]-8 and Y>13: f.mul(X,Y,(1+.20*(1-d),1+.10*(1-d),1-.02*(1-d)))
def chancha_(g,cx,by,s=1.0):                                    # la chancha dorada, con su trapecio de mantel
    q=lambda v: round(v*s)
    for a in (-13,-6,7,14): g.G(cx+q(a)-2,by-q(9),cx+q(a)+2,by,ORO,.35,.3,.3)
    mancha(g,cx,by-q(17),20*s,12.5*s,lambda a:1+.03*math.sin(a*2),ORO,a=.24,k=.5); mancha(g,cx+q(18),by-q(21),10*s,9.4*s,lambda a:1,ORO,a=.18,k=.5); mancha(g,cx+q(26),by-q(19),4.6*s,4.4*s,lambda a:1,['ffe08a','f0b83c','b87c1c'],a=.1); [g.px(cx+q(26)+a,by-q(19),'6a4410') for a in (-1,2)]
    for a in (13,20): [g.R(cx+q(a)-3+j//2,by-q(28)-j,cx+q(a)+3-j//2,by-q(28)-j,ORO[1+(a>15)]) for j in range(q(6))]
    g.R(cx+q(20),by-q(24),cx+q(21),by-q(23),'2a1a08'); g.px(cx+q(20),by-q(24),'ffffff'); [g.px(round(cx+q(19)+i),by-q(14)+(1 if 1<i<5 else 0),'8a5a14') for i in range(7)]
    [g.px(round(cx-q(21)-3+3*math.cos(t*.7)),round(by-q(20)+3*math.sin(t*.7)),ORO[2]) for t in range(12)]; [g.px(cx+q(a),by-q(26)+b,'fffbe0') for a,b in ((-8,0),(-7,0),(-6,0),(-9,1))]; mancha(g,cx+q(12),by-q(12),4,3,lambda a:1,RJM,a=.1)
def chancha():
    random.seed(16); W,H,YM=640,432,172; S=Salon('chancha_dorada','La Chancha Dorada',W,H); f=Fa(W,H,16); XR=176
    muro_cal(f,W,YM)
    for y in range(8,YM): [f.px(x,y,ramp(RJM,.24+.10*x/XR+.12*y/YM+.05*math.sin(x*.05+y*.04)+.03*math.sin(x*.6+2*math.sin(y*.3))+r(.03))) for x in range(8,XR)]
    for y in range(8,YM): f.px(XR,y,RJM[0]); f.px(XR+1,y,RJM[4]); f.px(XR+2,y,BL[4])
    cornisa(f,W,BL); [f.px(x,YM-8+j,ramp(NGM,.30+.07*j+r(.05))) for x in range(8,W-8) for j in range(8)]; [f.px(x,YM-9,BL[4]) for x in range(XR+3,W-8)]
    # ventana con el mural del patio detras
    x0,y0,x1,y1=22,40,74,134; f.G(x0-5,y0-5,x1+5,y1+5,NGM,.15,.3,.3)
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): u,v=(x-x0)/52,(y-y0)/94; a=math.sin(x*.16+2.2*math.sin(y*.07))+math.cos(y*.13+1.5*math.sin(x*.11)); f.px(x,y,ramp((['a8ecf0','48b8d0','20749c'],['c8f0a0','60b060','287048'],['ffd8a0','f08a50','b04a3c'],['e0b0f0','9060c0','4c3080'])[int((a+2)*1.0)%4],.25+.25*math.sin(a*6)+.2*v+r(.05)))
    mancha(f,48,72,11,14,lambda a:1+.05*math.sin(a*5),['fff0a8','f8c850','d08a28'],a=.1); [f.R(x,y0,x+1,y1,NGM[3]) for x in (39,57)]; [f.R(x0,y,x1,y+1,NGM[3]) for y in (70,102)]; f.G(x0-8,y1+5,x1+8,y1+9,NGM,.05,.2,.4)
    [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.25)) for x in range(x0,x1+1) for y in range(y0,y1+1) if (x+y)%60<7]
    # puerta doble de madera vidriada con tragaluz
    a,b=90,164; f.R(a-7,26,b+7,YM,RJM[4]); f.G(a-6,27,b+6,YM-1,TRO,.35,.25,.3); f.G(a,33,b,48,['fffdf0','f8f0cc','e0cc98'],.05,.2,.2); [f.R(x,33,x+1,48,TRO[4]) for x in (a+24,a+49)]; f.R(a,49,b,51,TRO[1])
    for q in (0,1):
        xa=a+q*38; f.G(xa,52,xa+36,YM-1,TRO,.22,.25,.25); f.R(xa,52,xa,YM-1,TRO[0]); f.R(xa+36,52,xa+36,YM-1,TRO[4])
        for y in range(58,128):
            for x in range(xa+6,xa+31): t=(x-xa-6)/24*2-1; (y>=58+6*t*t) and f.px(x,y,ramp(['ffffff','fff8e0','f0e4c0','d4c090'],.08+.3*(y-58)/70+.06*math.sin(x*.4+y*.2)+r(.03)))
        [f.R(xa+6+i*8,60,xa+7+i*8,127,TRO[2]) for i in (1,2)]; [f.R(xa+6,y,xa+30,y+1,TRO[2]) for y in (76,94,111)]; f.R(xa+5,134,xa+31,YM-8,TRO[4]); f.G(xa+7,136,xa+30,YM-9,TRO,.15,.3,.3)
    f.G(a+33,112,a+35,120,ORO,.1,.4,.4); f.G(a+40,112,a+42,120,ORO,.1,.4,.4)
    for cx,cy in ((156,92),(165,80),(168,97),(158,106)): linea(f,cx,cy+8,164,140,'e8d8d0'); mancha(f,cx,cy,6.4,7.4,lambda a:1,['ff9a90','e0302c','a01818','640c10'],a=.12); f.R(cx-3,cy-4,cx-2,cy-2,'ffffff')
    # pizarras de troncos
    tronquitos(f,204,30,264,108); tiza(f,204,30,264,108)
    escribe(f,234,35,(('SI TRAE','f4f0e4'),('HAMBRE','ffd75a'),('PASE','f4f0e4'),('SI TRAE','f4f0e4'),('PENA','8fd8e8'),('TAMBIEN','f4f0e4')),10); f.txt('LA CASA',234-f.ancho('LA CASA',L3)//2,98,'ff9a8a',None,L3)
    tronquitos(f,430,26,506,112); tiza(f,430,26,506,112); f.txt('HOY HAY',468-f.ancho('HOY HAY',L5)//2,31,'ffd75a',None,L5); f.R(446,41,490,41,'f4f0e4')
    for q,(t,k) in enumerate((('CHULETA','4500'),('LOMO','5200'),('PERNIL','5800'),('PAPAS','1500'),('PEBRE','GRATIS'))): f.txt(t,434,47+q*10,'f4f0e4',None,L3); f.txt(k,504-f.ancho(k,L3),47+q*10,('ff9a8a','8fe0b0')[q%2],None,L3)
    f.txt('Y MAÑANA IGUAL',468-f.ancho('Y MAÑANA IGUAL',L3)//2,101,'8fd8e8',None,L3)
    # televisor
    x0,y0,x1,y1=290,20,404,80; f.R(x0+3,y0+4,x1+4,y1+4,BL[4]); f.G(x0,y0,x1,y1,NGR,.55,.15,.2); f.R(x0,y0,x1,y0,NGR[0])
    for y in range(y0+3,y1-3):
        for x in range(x0+3,x1-2):
            u,v=(x-x0)/114,(y-y0)/60; f.px(x,y,ramp(['4c7cd0','2c50a0','1a3270','101e48'],.15+.5*v+.10*math.sin(u*5)))
    for q in range(8): X=304+q*13; h_=8+int(9*abs(math.sin(q*1.9))); f.R(X,64-h_,X+8,64,'16264e')
    [f.R(306+q*13,60-(q*3)%7,307+q*13,61-(q*3)%7,'ffd75a') for q in range(7)]; mancha(f,372,36,6,6,lambda a:1,['fffbe0','f0e4b0'],a=.1); f.R(x0+3,68,x1-3,74,'c03028'); f.txt('LA HORA DEL ASADO',347-f.ancho('LA HORA DEL ASADO',L3)//2,69,'ffffff',None,L3); [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.12)) for x in range(x0+3,x1-2) for y in range(y0+3,y1-3) if (x+y)%70<14]
    f.R(344,y1+1,350,y1+3,NEG[2]); f.G(330,14,350,18,NEG,.3,.3,.3)
    # espejo largo: refleja la sala, las pizarras y el farol
    x0,y0,x1,y1=286,88,412,122; f.R(x0-1,y0-1,x1+2,y1+2,BL[5])
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): v=(y-y0)/34; f.px(x,y,ramp(['eef4f4','d2dede','a8baba'],.15+.3*v+.08*math.sin(x*.05)+r(.03)) if v<.72 else ramp(['b8bcb8','8c908c','5c5e5c'],.2+(v-.72)+r(.05)))
    f.R(292,92,310,112,RJM[2]); f.G(294,94,306,112,['a8e0e8','4c98b0','2c5c74'],.2,.3,.3); f.R(322,92,338,110,NGM[2]); tiza(f,324,94,336,108); [f.R(326,96+q*3,333-(q%2)*2,96+q*3,'d8d8d0') for q in range(4)]
    f.G(350,94,358,102,['fff0a8','ffb84c','e86a34'],.1,.3,.3); [ (f.G(x,112,x+16,115,TRO,.3,.2,.3),f.R(x+6,116,x+9,121,NGM[3]),f.R(x-4,106,x-2,120,NGM[2]),f.R(x+18,106,x+20,120,NGM[2])) for x in (316,372) ]; f.R(386,92,406,106,NGM[2]); f.G(388,94,404,104,['c8a070','8a5c34'],.2,.3,.3)
    [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.38)) for x in range(x0,x1+1) for y in range(y0,y1+1) if (x+y*1.2)%58<8]; f.R(x0,y0,x1,y0,'ffffff')
    andino(f,XR+4,W-9,130,147)
    # pasaplatos hacia la cocina con repisa de botellas
    a,b=536,618; f.G(a-6,30,b+6,124,NGM,.15,.25,.3); [f.px(x,y,ramp(['fff0c0','f0c880','b88848','6c4824'],.10+.5*(y-36)/82+.25*abs(x-577)/41+r(.03))) for x in range(a,b+1) for y in range(36,119)]
    for q in range(5): x=a+8+q*15; f.R(x,36,x,44+q%2*3,MET[4]); mancha(f,x,52+q%2*3,5.4,5.4,lambda a:1,(COB if q%2 else MET),a=.15)
    f.R(a,72,b,74,NGM[1]); x=a+3; q=0
    while x<b-8: x+=botella(f,x,71,q*3+1)+3; q+=1
    f.G(a+6,92,a+40,118,MET,.25,.3,.35); [f.px(a+8+i,91-(i%5)//3,'ff9a3c') for i in range(30)]; f.G(a+12,82,a+32,91,COB,.15,.4,.3); f.R(a+10,81,a+34,82,COB[0]); [f.px(round(a+18+s_*6+1.8*math.sin(t*.6+s_)),79-t,mez(f.P[round(a+18+s_*6+1.8*math.sin(t*.6+s_)),79-t],(255,255,255,255),.6-.04*t)) for s_ in (0,1) for t in range(12)]
    f.G(a+50,100,a+78,118,BL,.2,.2,.3); [plato(f,a+56+i*8,98-i%2*2) for i in range(3)]; f.G(a-10,119,b+10,126,NGM,.02,.15,.5); f.txt('COCINA',577-f.ancho('COCINA',L3)//2,31,'ffd75a',None,L3) if 0 else None
    losa(f,W,H,YM,BL,32,26,.66,2)
    for y in range(YM,H-15):                                     # luz de la puerta y de los faroles en el piso
        for x in range(8,W-8):
            if 60<x-(y-YM)*.35<190 and (y-YM)<120 and int(x-(y-YM)*.35)%36>3: f.mul(x,y,1+.12*(1-(y-YM)/120))
    farolito(f,214,8,8) if 0 else None; [farolito(f,x,13,20) for x in (186,277,418)]
    bordes(f,BL[1:],0,16,BL[1]); CX=W//2
    for a,b in ((36,250),(390,604)): f.R(a,H-15,b,H-1,NGM[4]); f.G(a+2,H-13,b-2,H-8,['f4fbfd','d0e8f0','a4ccd8'],.1,.2,.3); [f.R(x,H-15,x+2,H-6,NGM[2]) for x in range(a,b,71)]; f.R(a,H-6,b,H-1,ORO[2])
    portal(f,CX,NGM); felpudo(f,CX,'BUEN DIENTE',ROJ); S.fondo(f)
    def meson_():
        g=Fa(170,104,7); by=98; suelo(g,7,162,by-1,6,130)
        for x in range(6,164):                                    # frente de troncos parados
            u=(x-6)%14; [g.px(x,y,ramp(NGM,.10+.052*u+.12*math.sin(y*.14+(x-6)//14*2)+.08*math.sin(x*1.3+y*.5)*.5+(.35 if u in(0,13) else 0)+r(.05))) for y in range(56,by+1)]
        for x in range(3,167): e=round(1.6*math.sin(x*.09)+.8*math.sin(x*.27)); [g.px(x,46+j+(e if j>5 else 0),ramp(TRO,.10+.05*j+.12*math.sin(x*.11+j*1.3)+(.4 if j>8 else 0)+r(.03))) for j in range(12)]
        chancha_(g,54,48,.98); g.G(24,47,86,51,NGM,.2,.2,.3); g.txt('AQUI MANDA',55-g.ancho('AQUI MANDA',L3)//2,47,'ffd75a',None,L3)
        g.G(108,26,136,47,NEG,.2,.3,.3); g.G(110,28,134,40,['d8f4ff','6ab4e0','2a6aa0'],.1,.4,.4); [g.px(111+q%7*3,42+q//7*2,GRI_[1]) for q in range(14)]; servill(g,142,50); alcuza(g,152,50) ; g.R(94,40,104,48,BL[1]); [g.R(94,40+q*2,104,40+q*2,BL[3]) for q in range(4)]; return g,by,(5,164,34)
    def caballete():
        g=Fa(56,80,4); by=74; suelo(g,7,48,by-1,4,120); [linea(g,a,10,b,by,TRO[2],3) for a,b in ((14,7),(41,48))]; g.G(9,8,46,60,TRO,.15,.3,.3); tiza(g,13,12,42,56); mancha(g,28,28,9,6,lambda a:1,ORO,a=.2); mancha(g,37,27,4,4,lambda a:1,ORO,a=.15); g.txt('MENU',28-g.ancho('MENU',L5)//2,40,'ffd75a',None,L5); g.R(18,50,37,50,'f4f0e4'); return g,by,(8,47,12)
    def puesta(n): return lambda g,cx,cy: (alcuza(g,cx-4,cy+2),servill(g,cx+10,cy+4),plato(g,cx-24,cy+6,'c87840'),plato(g,cx+30,cy+9,'b85a30','8ac05c')) if n else (servill(g,cx+4,cy+3),alcuza(g,cx-10,cy+2))
    for n,t in (('t0',mesa_tronco(3,puesta(0))),('t1',mesa_tronco(8,puesta(1))),('meson',meson_()),('caballete',caballete()),*((c,silla_palo(c,NGM,CRE)) for c in ('este','oeste','sur','norte')),('gomero',gomero(5,104))): S.pieza(n,t)
    S.pon('meson',452,YM+98); S.pon('caballete',188,YM+36); S.pon('gomero',4,H-22)
    for i,(x,y) in enumerate(((58,YM+112),(256,YM+104),(120,YM+218),(420,YM+216))): S.pon('t%d'%(i%2),x,y); S.pon('este',x-30,y+1); S.pon('oeste',x+106,y+1); S.pon('sur',x+20,y-46); S.pon('sur',x+58,y-48)
    S.gente('mesero_barba',434,YM+88); S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,CX-22,H); S.muro(CX+22,H-18,W,H); S.ent=(CX,H-44); S.sal=(CX-22,H-14,CX+22,H)
    S.punto('barra',440,YM+112,'La chancha es de adorno. Las chuletas, no.','Hablar',38); S.punto('espejo',350,YM+14,'Desde aquí se ve toda la sala. Usted salió despeinado.','Mirar',34); S.punto('tejido',240,YM+14,'Lo tejió una caserita en telar. Tardó un invierno.','Mirar',26); S.punto('dorada',508,YM+114,'Dicen que si le soba el hocico, le rinde la plata.','Mirar',30)
    S.guarda(Q+'16_chancha_dorada.png')
def tacita():
    random.seed(17); W,H,YM=640,416,168; S=Salon('tacita_greda','Tacita de Greda',W,H); f=Fa(W,H,17)
    muro_cal(f,W,YM); cornisa(f,W,PAL_)
    for x in range(8,W-8): [f.px(x,YM-11+j,ramp(GRD,.22+.055*j+.05*math.sin(x*.3+j)+r(.04))) for j in range(11)]; f.px(x,YM-12,GRD[0])
    TZ=('rojo','azul','oro','turq','blanco','naranja','verde','lila','rosa','menta','greda')
    def taza_c(x,y,n):                                            # taza colgada de su gancho, con dibujo
        k=P(TZ[(n*5+2)%11]); f.R(x+4,y-3,x+4,y-1,MET[1]); g=1 if n%2 else -1
        for j in range(9): an=4-(j>7)-(j>8); [f.px(x+4+e+g*(j//3-1),y+1+j,ramp(k,.10+.075*(e+an)+(.3 if j==8 else 0)+r(.03))) for e in range(-an,an+1)]
        [f.px(x+4+a,y+b,k[2]) for a,b in ((-2,-1),(-1,-2),(0,-2),(1,-2),(2,-1),(2,0),(-2,0))]; k2=P(TZ[(n*3+5)%11]); (n%3==0) and [f.px(x+1+q*2+g*0,y+5+q%2,k2[1]) for q in range(4)]; (n%3==1) and f.R(x+2,y+5,x+6,y+5,k2[1])
    def palet(x0,x1,y0,y1,tipo,seed):
        rn=random.Random(seed); f.R(x0+2,y0+3,x1+4,y1+4,BL[4])
        n=(y1-y0)//11
        for q in range(n+1):
            yy=y0+q*11; o=rn.random()*.28; [f.px(x,y,ramp(PAL_,.10+o+.10*math.sin(x*.10+q*3+1.5*math.sin((y+q)*.6))+(.42 if y==min(y1,yy+10) else -.05 if y==yy else 0)+r(.05))) for x in range(x0,x1+1) for y in range(yy,min(y1,yy+10)+1)]; [f.px(x,yy+3+rn.randint(0,4),NEG[2]) for x in (x0+3,x1-3)]
        if tipo:                                                  # huecos oscuros con tazas
            for q in range(3):
                yy=y0+9+q*((y1-y0-8)//3); f.R(x0+6,yy,x1-6,yy+24,'17110e'); [f.px(x,y,ramp(['4a4440','2e2826','1a1614'],.2+.4*(y-yy)/24+r(.06))) for x in range(x0+7,x1-6) for y in range(yy+1,yy+24)]
                if tipo==1 or q: [taza_c(x0+9+k*12,yy+6+(k%2),seed+q*4+k) for k in range((x1-x0-14)//12)]
                else: mancha(f,x0+18,yy+16,6,6,lambda a:1,LAC,a=.08); f.R(x0+15,yy+8,x0+21,yy+10,LAC[1]); linea(f,x0+24,yy+15,x0+28,yy+10,LAC[2],2); [linea(f,x0+12,yy+13,x0+10,yy+17,LAC[3]) for _ in (0,)]; mancha(f,x0+42,yy+17,5,5,lambda a:1,COR,a=.1); [linea(f,x0+42,yy+13,x0+42+a,yy+5+abs(a)//2,VER[1+abs(a)%3]) for a in (-5,-3,0,3,5)]
                f.G(x0+3,yy+24,x1-3,yy+27,PAL_,.05,.2,.5)
        else:
            for q in range(11): a=-1.57+(q-5)*.27; hoja(f,(x0+x1)//2,y0+48,a,30-abs(q-5)*1.5,3.4,VER,0,.5)
            f.G((x0+x1)//2-13,y0+46,(x0+x1)//2+13,y0+60,PAL_,.05,.3,.3); f.R((x0+x1)//2-13,y0+46,(x0+x1)//2+13,y0+47,PAL_[0]); [f.px((x0+x1)//2-9+q*3,y0+45,NOG[4]) for q in range(7)]
    palet(20,72,62,150,1,3); palet(76,126,60,148,0,5); palet(130,182,62,150,2,9)
    # autito de madera, foto chica y letrero redondo
    f.G(36,51,58,58,PAL_,.05,.3,.3); f.G(41,46,52,51,PAL_,.1,.3,.3); [mancha(f,x,59,2.4,2.4,lambda a:1,NGR,a=.2) for x in (41,53)]
    def cuadrito(x,y,n,w=14,h=17):
        f.R(x+1,y+2,x+w+2,y+h+2,BL[4]); f.G(x,y,x+w,y+h,['e07850','c0502c','94361a','6a2410'],.12,.25,.3); f.R(x+3,y+3,x+w-3,y+h-3,'ffffff')
        for Y in range(y+4,y+h-4):
            for X in range(x+4,x+w-3): v=(Y-y-4)/(h-9); c=.45+.2*math.sin(X*.7+n); f.px(X,Y,ramp((['58a0e0','b0d8f0'],['ffb060','ffe0a0'],['6090d0','d8e8f4'])[n%3],v/c*.9) if v<c else ramp((['b87850','6c4028'],['5c9048','2c5428'],['e8c088','a0683c'],['c84c3c','6c2420'])[n%4],.2+(v-c)+r(.15)))
    [cuadrito(x,42,n) for n,x in enumerate((136,160))]
    mancha(f,103,36,25,22,lambda a:1,['b4a89c','8c8278'],a=.4,k=.1) if 0 else None
    for Y in range(12,62):
        for X in range(76,130):
            d=math.hypot((X-103)/24.5,(Y-36)/21.5)
            if d<=1: f.px(X,Y,ramp(PAL_,(.02 if d>.92 and X+Y<139 else .55 if d>.92 else .22)+.10*math.sin(Y*.5+1.2*math.sin(X*.09))+.10*d+r(.04)))
    f.txt('TACITA',103-f.ancho('TACITA',L5)//2,24,'ffe9b8','24120a',L5); f.txt('DE GREDA',103-f.ancho('DE GREDA',L3)//2,34,'ffe9b8','24120a',L3); mancha(f,102,47,6,4.4,lambda a:1,'greda',a=.08); f.R(96,43,108,44,GRD[0]); linea(f,108,45,110,48,GRD[1])
    # pizarras con frases
    FR=((196,18,56,34,('GUATA LLENA','CORAZON','CONTENTO')),(258,16,54,32,('PIDA EL','CORTADO','ES LARGO')),(192,58,50,36,('NO HAY','SEÑAL','HAY CONVERSA')),(248,54,62,42,('LA CONFIANZA','EMPIEZA','CON UN PAN','AMASADO')),(198,100,54,36,('SI LLUEVE','SOPAIPILLAS')),(258,102,52,36,('UNA TACITA','Y SE LE','PASA')))
    for n,(x,y,w,h,L) in enumerate(FR):
        f.R(x+2,y+2,x+w+2,y+h+2,BL[4]); tiza(f,x,y,x+w,y+h); f.R(x,y,x+w,y,PZ[0]); py=(h-4)//len(L)
        for q,t in enumerate(L): f.txt(t,x+w//2+1-f.ancho(t,L3)//2,y+4+q*py,('f8f4ea','f8f4ea','ffd75a','f8f4ea')[(q+n)%4] if q!=1 else ('ff9a8a','8fe0e8','ffd75a','a8e8a0','ff9ac0')[n%5],None,L3)
    # puerta alta a la calle: marco cafe ancho, hoja roja con vidrios, luz de mediodia
    a,b=334,400; f.R(a-10,20,b+12,YM,BL[4]); f.G(a-11,18,b+11,YM-1,PAL_,.12,.35,.25); f.R(a-13,14,b+13,20,PAL_[1]); f.R(a-13,21,b+13,21,PAL_[5]); [f.px(x,y,PAL_[3]) for x in range(a-10,b+11) for y in range(22,YM) if (x+3*math.sin(y*.05))%7<1 and not a<=x<=b]
    for y in range(26,YM):
        for x in range(a,b+1):
            v=(y-26)/(YM-26); k=ramp(['ffffff','f4f8fa','e0ecf0'],.1+.3*v+r(.02))
            if y<48: k=ramp(['fffef4','f4ecd0'],.2+.3*(y-26)/22)
            elif 96<y<132: k=ramp(['f8e0b0','e8b878','c88c50'],.2+.10*math.sin(x*.3)+r(.05)) if x>a+26 else k
            elif y>=140: k=ramp(['e8e4dc','c8c2b8','a8a094'],.2+.4*(y-140)/28+(.2 if (x+y)%17==0 else 0)+r(.04))
            f.px(x,y,k)
    f.R(a,47,b,49,PAL_[2]); f.G(a+36,102,a+50,132,TUR_,.15,.3,.3); f.G(a+54,100,a+62,112,['fff8e0','d8c8a0'],.2,.3,.3); [f.R(x,26,x+1,47,PAL_[2]) for x in (a+22,a+44)]
    f.G(a,50,a+21,YM-1,GRD,.14,.35,.25); f.G(a+4,56,a+17,112,['fffdf4','f0f4f4','ccd8dc'],.05,.2,.3); [f.R(a+4+q*4,56,a+4+q*4,112,NEG[2]) for q in range(4)]; [f.R(a+4,y,a+17,y,GRD[3]) for y in (74,93)]; f.G(a+4,120,a+17,YM-9,GRD,.05,.3,.4); f.G(b-5,50,b,YM-1,['7c8c94','566068','343c44'],.2,.3,.2); f.R(a+18,116,a+20,120,ORO[1])
    # fotos chicas de marco rojo, en cuadricula
    for q in range(14): c,fi=q%5,q//5; cuadrito(422+c*19+(4 if fi==2 else 0),22+fi*23+(c%2),q)
    f.G(410,92,418,110,LAC,.05,.25,.3); f.R(412,106,416,108,GRU[4]); f.G(424,96,512,98,PAL_,.05,.1,.4) if 0 else None
    # repisa de loza detras de la caja
    a,b=526,628; f.txt('CAFE EN GREDA',577-f.ancho('CAFE EN GREDA',L3)//2,20,GRD[3],None,L3)
    tiza(f,a+2,28,b-4,72); f.R(a,26,b-2,28,PAL_[1]); f.R(a,72,b-2,74,PAL_[3]); f.R(a,26,a+2,74,PAL_[1]); f.R(b-4,26,b-2,74,PAL_[3])
    for q,(t,k) in enumerate((('CORTADO','1400'),('TE DE HOJA','900'),('PAN AMASADO','700'),('TORTA MIL HOJAS','2200'))): f.txt(t,a+6,33+q*9,'f8f4ea',None,L3); f.txt(k,b-7-f.ancho(k,L3),33+q*9,'ffd75a',None,L3)
    for yy in (98,122): f.G(a-2,yy,b,yy+3,PAL_,.04,.1,.5); f.R(a-2,yy+4,b,yy+4,BL[4])
    x=a; q=0
    while x<b-10: x+=jarrito(f,x,97,q)+1; q+=1
    x=a; q=0
    while x<b-9: x+=(taza if q%3 else tarro)(f,x,121,q)+2; q+=1
    losa(f,W,H,YM,GRD,34,28,.42,4,.03,.10)
    for y in range(YM,H-15):                                     # sol que entra por la puerta
        for x in range(8,W-8): u=x-(y-YM)*.55; e=max(0,min(1,(37+10*(y-YM)/232-abs(u-367))/(4+14*(y-YM)/232)))*(1-(y-YM)/250); e>0 and f.mul(x,y,(1+.34*e,1+.46*e,1+.40*e))
    bordes(f,BL[1:],0,16,BL[1]); CX=W//2
    for a,b in ((40,240),(400,600)): f.R(a,H-15,b,H-1,PAL_[4]); f.G(a+2,H-13,b-2,H-8,['f4fbfd','d0e8f0','a4ccd8'],.1,.2,.3); [f.R(x,H-15,x+2,H-6,PAL_[2]) for x in range(a,b,66)]; f.R(a,H-6,b,H-1,PAL_[2])
    portal(f,CX,PAL_); felpudo(f,CX,'CON CARIÑO',ROJ); S.fondo(f)
    def mesa_t(n,w=84):                                           # cubierta de tablas de colores gastados y patas negras
        g=Fa(w+12,74,n+3); by=68; suelo(g,9,w+3,by-1,6,125); [g.G(x,40,x+3,y,NGR,.2,.4,.2) for x,y in ((10,by-10),(w-2,by-10),(7,by),(w+1,by))]
        T=(PAL_,['c8a070','a07848','7a5430','54361c'],PAL_,['b87858','8c5038','683424','48200f'],['a89070','7c6448','5a4630','3c2c1c'])
        for q in range(5): [g.px(x,11+q*6+j,ramp(T[(q+n)%5],.14+.08*math.sin(x*.09+q*2+1.2*math.sin(j*.9+q))+.12*x/w+(.42 if j==5 else 0)+r(.05))) for x in range(5,w+7) for j in range(6)]
        g.G(5,41,w+6,46,PAL_,.32,.1,.4); g.R(5,11,w+6,11,PAL_[0]); [g.px(x,y,mez(g.P[x,y],(255,244,224,255),.20)) for x in range(6,w+6) for y in range(12,41) if (x+y)%58<8]
        cx=w//2+6
        if n%2==0: alcuza(g,cx-2,28); servill(g,cx+12,30); taza(g,cx-28,24,3); taza(g,cx+26,38,4); plato(g,cx-14,36,'e8c070','c88a40')
        else: g.G(cx-1,10,cx+4,26,['a0e0a0','3c9c50','1c5c30'],.1,.5,.2); g.R(cx,5,cx+3,10,VER[2]); plato(g,cx-20,28,'f0c860','e8a040'); jarrito(g,cx+14,30,0); taza(g,cx-10,38,1); taza(g,cx+26,37,5)
        return g,by,(7,w+4,30)
    def meson_():
        g=Fa(118,92,7); by=86; suelo(g,7,110,by-1,5,130)
        for q in range(4): [g.px(x,44+q*11+j,ramp(PAL_,.12+.07*(q*7%4)+.10*math.sin(x*.1+q*3+1.3*math.sin(j*.6))+(.4 if j==10 else 0)+r(.05))) for x in range(5,113) for j in range(11) if 44+q*11+j<=by]
        [g.px(x,y,NEG[1]) for x in (8,58,109) for y in range(48,by,11)]; g.G(3,37,114,44,TRO,.10,.12,.5); g.R(3,45,114,46,PAL_[5])
        g.G(9,12,49,36,PLT,.10,.25,.35); g.G(9,7,49,13,GRD,.1,.3,.3); g.R(9,14,49,15,PLT[5]); [(g.R(x,21,x+8,23,PLT[4]),linea(g,x+4,23,x+4,26,PLT[5]),jarrito(g,x-1,34,0)) for x in (14,33)]; g.R(11,34,47,36,PLT[5]); [taza(g,12+q*12,7,q+1) for q in range(3)]
        g.R(58,24,62,36,PLT[2]); disco(g,74,34,17,4,lambda X,Y,d:PLT[1] if d>.8 else PLT[0]); torta(g,63,33,1); [g.px(74+round(17*math.cos(math.radians(t))),33+round(17*math.sin(math.radians(t))),'dceef4') for t in range(180,361,4)]
        g.G(96,20,111,36,NGR,.3,.3,.3); g.R(98,23,109,27,'8fe0b0'); return g,by,(5,113,28)
    for n,t in (('t0',mesa_t(0)),('t1',mesa_t(1)),('meson',meson_()),*((c,silla_palo(c,TRO[1:],NGR,1)) for c in ('este','oeste')),*((c+'f',silla_palo(c,PAL_,['e8d8a8','c0a870','8c7848','5c4c2c'],1)) for c in ('sur','norte')),('potus',cinta(6,GRD))): S.pieza(n,t)
    S.pon('meson',506,YM+84); S.pon('potus',12,YM+34)
    for i,(x,y) in enumerate(((62,YM+104),(232,YM+122),(62,YM+214),(432,YM+214))): S.pon('t%d'%(i%2),x,y); S.pon('este',x-28,y+1); S.pon('oeste',x+82,y+1); S.pon('surf',x+26,y-42)
    S.gente('garzona',490,YM+76); S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,CX-22,H); S.muro(CX+22,H-18,W,H); S.ent=(CX,H-44); S.sal=(CX-22,H-14,CX+22,H)
    S.punto('caja',494,YM+100,'El café en taza de greda guarda el calor. Cuidado con la lengua.','Hablar',38); S.punto('tazas',100,YM+12,'Cada cliente fiel tiene su taza colgada. La suya todavía no.','Mirar',34); S.punto('frases',250,YM+12,'Las frases las escriben los clientes. La ortografía la corrige la dueña.','Mirar',34); S.punto('fotos',462,YM+14,'El pueblo en catorce fotos. En once sale el mismo perro.','Mirar',28)
    S.guarda(Q+'17_tacita_greda.png')
if __name__=='__main__': [globals()[n]() for n in (sys.argv[1:] or ['chancha','tacita'])]
