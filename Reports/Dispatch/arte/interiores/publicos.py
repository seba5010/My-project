# Museo de Insectos (fiel a las fotos de sus vitrinas), Casa de la Cultura, Correo, Farmacia Don Alivio y Panaderia La Marraqueta Porfiada
# (de estos cuatro no hay foto interior: siguen los colores y materiales de sus fachadas). Marcas y letreros inventados.
from almacenes import *
from piezas_fotos import tablones
OCR_=['fce4a0','f4c868','e4a83c','c08424','86581a','4c300e']; ZOC=['9a8478','74605a','544440','3c302e','28201e','161010']; CREM=['fdf6e4','f6ebcf','e9d9b2','d2bd90','a88f62','74603e']; RZO=['c85a4a','a83c30','842820','621a16','42100e','260808']
PIN2=['ecc890','d0a060','aa783c','805626','583a18','36220e']; PIE=['e4dcc8','c4b8a0','a09480','7a7060','545048','343230']
def vigas(f,W,ks,h=16):                                          # cielo de tablas con vigas a la vista
    for y in range(h):
        for x in range(W): f.px(x,y,ramp(ks,.34+.03*y+.06*math.sin(x*.21+y)+(.18 if x%19==0 else 0)+r(.04)))
    for x in range(26,W,78): f.G(x,0,x+11,h+4,ks,.12,.3,.3); f.R(x,h+5,x+11,h+5,ks[-1])
    [f.px(x,h+j,mez(f.P[x,h+j],(40,26,18,255),.42-.05*j)) for x in range(8,W-8) for j in range(8) if not any(a<=x<=a+11 for a in range(26,W,78))]
def zocalo(f,W,YM,ks,h=26):
    for x in range(8,W-8): [f.px(x,YM-h+j,ramp(ks,.22+.014*j+.05*math.sin(x*.11+j*.4)+r(.05))) for j in range(h)]; f.px(x,YM-h-1,ks[0]); f.px(x,YM-h,ks[1])
def foco(f,x,y,YM,an=34):                                        # foco de riel que alumbra la vitrina
    f.G(x-3,y,x+3,y+5,NGR,.2,.3,.3); f.R(x-2,y+6,x+2,y+6,'fff6c8')
    for Y in range(y+7,YM): 
        for X in range(x-an,x+an+1): d=abs(X-x)/(6+(Y-y)*.42); d<1 and 8<X<f.im.size[0]-8 and f.mul(X,Y,1+.13*(1-d*d)*(1-(Y-y)/(YM-y)*.7))
# --- bichos
MORFO=['c8f4ff','58b8f4','1c70d0','103c84','081c44']; PARDA=['f4d8a0','c8924c','8c5626','54300f','2a1608']; NEGRA=['8c8074','4c423c','2a2320','15110f','080606']; DOR=['ffe88a','f0b430','a8701c','54360c','241604']; LIMO=['fffbe8','f0ecc8','c8c494','84805c','3c3a28']
def mariposa(f,cx,cy,R,ks,n=0):
    for s in (-1,1):
        for Y in range(int(-R*1.1),int(R*1.25)+1):
            for X in range(0,int(R*1.5)+1):
                a=math.atan2(Y,X+.01); d=math.hypot(X,Y)/R; al=1.38*max(0,math.cos((a+.62)*1.55))**.55 if a<.18 else 0; ab=1.12*max(0,math.cos((a-.92)*1.5))**.5*(1+.08*math.sin(a*14)) if a>-.1 else 0; m=max(al,ab)
                if d<=m and m>0:
                    e=d/m; t=.12+.40*e+(.42 if e>.84 else 0)+(.22 if abs(math.sin(a*6))<.10 and e>.2 else 0)+r(.03); k=ramp(ks,min(.98,t)); 
                    if abs(d-.72)<.10 and abs(a-.75)<.17: k=(255,240,190,255)
                    if e>.88 and math.sin(a*22)>.75: k=(255,250,235,255)
                    f.px(cx+s*X,cy+Y,k)
    f.R(cx,cy-round(R*.35),cx,cy+round(R*.55),'1a120c'); f.px(cx-1,cy,'3a2a1c'); R>5 and (linea(f,cx,cy-round(R*.35),cx-round(R*.3),cy-round(R*.9),'2a1e14'),linea(f,cx,cy-round(R*.35),cx+round(R*.3),cy-round(R*.9),'2a1e14'))
def escarabajo(f,cx,cy,s,ks=NEGRA,cuerno=0):
    for q in (-1,1):
        for a,b,c in ((-.5,-1.3,-1.5),(.1,-1.5,.1),(.7,-1.35,1.6)): linea(f,cx+q*round(s*.5),cy+round(s*a),cx+q*round(-s*b*.8),cy+round(s*(a+c)/2),ks[3]); linea(f,cx+q*round(-s*b*.8),cy+round(s*(a+c)/2),cx+q*round(-s*b),cy+round(s*c),ks[3])
    mancha(f,cx,cy+round(s*.3),s*.82,s*1.05,lambda a:1,ks,a=.18,k=.5); f.R(cx,cy-round(s*.3),cx,cy+round(s*1.2),ks[4]); mancha(f,cx,cy-round(s*.75),s*.66,s*.42,lambda a:1,ks,a=.15); mancha(f,cx,cy-round(s*1.2),s*.36,s*.30,lambda a:1,ks,a=.2)
    if cuerno: linea(f,cx,cy-round(s*1.3),cx,cy-round(s*2),ks[2],2 if s>5 else 1); linea(f,cx,cy-round(s*2),cx+round(s*.4),cy-round(s*2.3),ks[2])
def arana(f,cx,cy,s,ks=('b08058','74482c','4c2c1a','2e180e','180a06')):
    for q in (-1,1):
        for k,(a,b) in enumerate(((-1.0,-1.6),(-.45,-.75),(.25,.55),(.8,1.5))): x1,y1=cx+q*round(s*1.05),cy+round(s*a*.9)-1; linea(f,cx+q*2,cy+round((k-1.5)*s*.18),x1,y1,ks[2],2 if s>7 else 1); linea(f,x1,y1,cx+q*round(s*1.55),cy+round(s*b),ks[3],2 if s>9 else 1); s>7 and f.px(x1,y1-1,ks[0])
    mancha(f,cx,cy+round(s*.5),s*.44,s*.56,lambda a:1+.05*math.sin(a*11),ks,a=.2); mancha(f,cx,cy-round(s*.12),s*.34,s*.34,lambda a:1,ks,a=.1); [f.px(cx+a,cy-round(s*.35),'f4e8d0') for a in (-1,1)]
def libelula(f,cx,cy,s,k='38a0b0'):
    for q in (-1,1):
        for dy,l in ((-2,1.0),(2,.9)): [f.px(cx+q*(1+i),cy+dy+round(math.sin(i/(s*l)*3.1)*-1)+j,mez(f.P[cx+q*(1+i),cy+dy+j],(150,205,215,255) if (i+j)%4 else (70,110,120,255),.75)) for i in range(int(s*l)) for j in range(3)]
    f.R(cx,cy-4,cx+1,cy+round(s*.9),k); f.R(cx-1,cy-6,cx+2,cy-4,'1c5c6c'); [f.px(cx+1,cy+i,'145060') for i in range(0,round(s*.9),3)]
def etiqueta(f,x,y,w=10): f.R(x,y,x+w,y+3,'fffef4'); f.R(x,y+4,x+w,y+4,'c8c0ac'); f.R(x+1,y+1,x+w-2,y+1,'6c6458')
def vitrinam(f,x0,y0,x1,y1,tipo,ks=PIN2,seed=0,sombra=1):          # caja entomologica: madera, fondo blanco, alfileres, etiquetas y vidrio
    rn=random.Random(seed)
    if sombra: [f.px(x,y,mez(f.P[x,y],(40,28,20,255),.35)) for x in range(x0,x1+5) for y in range(y0+3,y1+5) if x>x1 or y>y1]
    f.G(x0,y0,x1,y1,ks,.12,.25,.3); [f.px(x,y,ks[3]) for x in range(x0,x1+1) for y in (y0+1,y1-1) if (x*7+y)%11<4]; f.R(x0+4,y0+4,x1-4,y1-4,ks[4]); f.G(x0+5,y0+5,x1-5,y1-5,['fffef8','f8f5ea','e6e0ce'],.05,.15,.25)
    w,h=x1-x0-12,y1-y0-12; X=lambda u: x0+6+round(w*u); Y=lambda v: y0+6+round(h*v)
    if tipo=='pardas':
        for i in range(3):
            for j in range(4): mariposa(f,X(.13+j*.25),Y(.16+i*.33),(8,7,6)[i] if w>70 else 5,(PARDA,NEGRA,DOR,LIMO)[(i*3+j)%4],i); etiqueta(f,X(.13+j*.25)-5,Y(.16+i*.33)+9,9) if w>70 and i<2 else None
    elif tipo=='azules':
        for i in range(2):
            for j in range(4): mariposa(f,X(.13+j*.25),Y(.24+i*.48),7,(MORFO,['e8f4ff','a0c8f0','5888c0','2c4c80','14243c'],MORFO,LIMO)[(i+j)%4],i); etiqueta(f,X(.13+j*.25)-5,Y(.24+i*.48)+10,9)
    elif tipo=='morfos': 
        for v,k in ((.27,MORFO),(.74,DOR)): mariposa(f,X(.5),Y(v),round(min(w*.34,h*.205)),k); etiqueta(f,X(.5)-9,Y(v)+round(h*.20),18)
    elif tipo=='escarabajos':
        for i in range(3):
            for j in range(5): escarabajo(f,X(.10+j*.2),Y(.20+i*.31),(5,4,3)[i],(NEGRA,['b0f0a0','38a048','186830','0a3c1c','041c0c'],NEGRA,['f0c8a0','a05c2c','64341a','381a0c','1a0a04'],MORFO)[(i*2+j)%5],cuerno=i==0)
    elif tipo=='aranas':
        for u,v,s in ((.14,.24,8),(.42,.22,9),(.14,.76,8),(.42,.74,9),(.68,.28,6),(.89,.22,6),(.70,.76,5),(.90,.72,6)): arana(f,X(u),Y(v),s if w>84 else s-2)
        etiqueta(f,X(.80)-8,Y(.47),16)
    elif tipo=='libelulas':
        for i in range(2):
            for j in range(4): libelula(f,X(.13+j*.25),Y(.24+i*.48),9,('38a0b0','c8503c','6a8c30','4c60b8')[(i*2+j)%4]); etiqueta(f,X(.13+j*.25)-4,Y(.24+i*.48)+11,8)
    elif tipo=='fosiles':
        for u,v in ((.24,.32),(.72,.68)):
            mancha(f,X(u),Y(v),w*.22,h*.24,lambda a:1+.06*math.sin(a*5)+.04*math.sin(a*9),PIE,a=.2); cx,cy=X(u),Y(v); [f.px(round(cx-w*.15+t*w*.30),round(cy+q*h*.10*math.sin(min(1,t*1.12)*3.1)),PIE[5]) for t in [i/40 for i in range(41)] for q in (-1,1)]; [linea(f,round(cx-w*.12+i*w*.035),cy-round(h*.07*math.sin((i+1)/8*3.1)),round(cx-w*.13+i*w*.035),cy+round(h*.07*math.sin((i+1)/8*3.1)),PIE[4]) for i in range(1,7)]; linea(f,round(cx+w*.14),cy,round(cx+w*.19),cy-4,PIE[5]); linea(f,round(cx+w*.14),cy,round(cx+w*.19),cy+4,PIE[5]); f.R(round(cx-w*.11),cy-1,round(cx-w*.11)+1,cy,PIE[5])
        cx,cy=X(.72),Y(.26); mancha(f,cx,cy,9,8,lambda a:1,PIE,a=.25); [f.px(round(cx+t*.30*math.cos(t*.45)),round(cy+t*.27*math.sin(t*.45)),PIE[5]) for t in range(28)]; cx,cy=X(.24),Y(.78); mancha(f,cx,cy,8,6,lambda a:1+.1*math.sin(a*4),PIE,a=.3); [linea(f,cx,cy+3,cx+a,cy-4,PIE[5]) for a in (-4,-2,0,2,4)]
    [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.34)) for x in range(x0+5,x1-4) for y in range(y0+5,y1-4) if 0<=(x-x0+(y-y0)*.8)%(w+26)<5]
def museo():
    random.seed(9); W,H,YM=656,432,176; S=Salon('museo_insectos','Museo de Insectos',W,H); f=Fa(W,H,9)
    muro_cal(f,W,YM,ks=CREM); vigas(f,W,NOG+[NOG[-1]]); zocalo(f,W,YM,ZOC,28)
    f.R(8,24,W-9,25,NGR[1]); [foco(f,x,26,YM) for x in (62,166,328,492,596)]
    vitrinam(f,18,42,112,96,'pardas',seed=1); vitrinam(f,18,102,112,146,'azules',seed=2); vitrinam(f,120,42,214,96,'escarabajos',seed=3); vitrinam(f,120,102,214,146,'libelulas',seed=4)
    vitrinam(f,440,42,534,96,'aranas',seed=5); vitrinam(f,440,102,534,146,'fosiles',seed=6); vitrinam(f,542,42,638,96,'escarabajos',seed=8); vitrinam(f,542,102,638,146,'pardas',seed=9)
    vitrinam(f,226,36,298,146,'morfos',seed=10); vitrinam(f,358,36,430,146,'morfos',seed=11)
    # al medio, letrero y ventana enrejada como la de la fachada
    f.R(304,34,352,62,NEG[3]); f.G(303,33,351,60,LAC,.05,.2,.3); f.txt('MUSEO',327-f.ancho('MUSEO',L5)//2,37,AZN[2],None,L5); f.txt('DE BICHOS',327-f.ancho('DE BICHOS',L3)//2,48,NEG[2],None,L3); f.R(308,56,346,57,ROJ[2])
    f.G(303,68,351,138,ZOC,.2,.3,.3); f.G(307,72,347,134,['fffef0','fbf0c8','e8d090'],.05,.2,.3); [f.R(x,72,x+1,134,NEG[2]) for x in range(312,346,7)]; [f.R(307,y,347,y+1,NEG[2]) for y in (84,122)]; [f.px(x+3+round(2*math.sin(t*.8)),88+t,NEG[2]) for x in range(312,340,7) for t in range(8)]; f.G(300,138,354,143,ZOC,.05,.2,.4)
    tablones(f,8,W-9,YM,H-16,NOG[1:]+[NOG[-1],NOG[-1]] if len(NOG)<6 else NOG,19,4)
    [f.mul(x,YM+j,.55+.055*j) for x in range(8,W-8) for j in range(8)]
    for y in range(YM,H-15):                                     # sol por la ventana enrejada
        for x in range(8,W-8): u=x-(y-YM)*.4; 300<u<352 and (u-300)%8>1.5 and y<YM+140 and f.mul(x,y,(1+.30*(1-(y-YM)/140),1+.25*(1-(y-YM)/140),1+.12*(1-(y-YM)/140)))
    for cx,cy in ((150,YM+130),(506,YM+130),(328,YM+190)): [f.mul(x,y,1+.22*(1-math.hypot((x-cx)/120,(y-cy)/60))) for x in range(max(9,cx-120),min(W-9,cx+121)) for y in range(max(YM,cy-60),min(H-16,cy+61)) if math.hypot((x-cx)/120,(y-cy)/60)<1]
    CX=cierre(S,f,W,H,YM,CREM,ZOC,'NO SE ASUSTE',((36,270),(386,620)),NEG)
    def mesav(tipo,s,rot):                                        # mesa vitrina inclinada
        g=Fa(118,96,s); by=90; suelo(g,8,110,by-1,6,130); [g.G(x,52,x+5,by,PIN2,.3,.3,.2) for x in (12,100)]; g.R(18,by-14,99,by-12,PIN2[3]); vitrinam(g,6,8,111,58,tipo,PIN2,s,0); g.G(6,58,111,68,PIN2,.25,.12,.4); g.R(6,69,111,69,PIN2[5]); a=g.ancho(rot,L3)//2+4; g.G(58-a,59,58+a,67,ORO,.1,.2,.3); g.txt(rot,59-g.ancho(rot,L3)//2,61,'3a2404',None,L3); return g,by,(7,111,30)
    def pedestal():                                               # amonite gigante sobre pedestal
        g=Fa(76,112,3); by=106; suelo(g,9,67,by-1,6,130); g.G(16,60,60,by,LAC,.15,.2,.35); g.G(12,54,64,60,LAC,.05,.15,.4); g.R(12,61,64,61,GRU[3]); g.G(24,72,52,84,ORO,.1,.2,.3); g.txt('80000000',39-g.ancho('80000000',L3)//2,74,'3a2404',None,L3) if 0 else g.txt('ABUELO',39-g.ancho('ABUELO',L3)//2,76,'3a2404',None,L3)
        cx,cy=38,30
        for Y in range(2,56):
            for X in range(8,70):
                d=math.hypot((X-cx)/29,(Y-cy)/26); a=math.atan2(Y-cy,X-cx)
                if d<=1+.02*math.sin(a*30): v=(math.log(max(.04,d))*2.1-a/(2*math.pi))%1; g.px(X,Y,ramp(PIE,min(.97,.16+.55*abs(v-.35)*1.3+.12*(math.sin(a*34)>.35)*(d>.2)+(.34 if v<.07 else 0)+.12*(X-cx)/30+.1*(Y-cy)/26+r(.03))))
        return g,by,(12,64,22)
    def recep():
        g=Fa(158,92,7); by=86; suelo(g,7,150,by-1,6,130); g.G(6,42,152,by,NOG,.25,.15,.3); [ (g.G(11+q*47,49,53+q*47,by-7,NOG,.38,.2,.2),g.R(11+q*47,49,53+q*47,49,NOG[-1])) for q in range(3)]; g.G(3,34,155,42,PIN2,.06,.1,.45); g.R(3,43,155,44,NOG[-1]); g.R(6,by-4,152,by,NOG[-1])
        g.G(14,12,50,33,LAC,.05,.2,.3); g.txt('ENTRADA',32-g.ancho('ENTRADA',L3)//2,15,NEG[2],None,L3); g.txt('600',32-g.ancho('600',L3)//2,24,'c22430',None,L3); mancha(g,70,27,8,6.5,lambda a:1,['d8f8d0','9cd890','60a058'],a=.05); escarabajo(g,70,27,3,NEGRA); g.R(61,32,79,34,NOG[2])
        g.G(98,30,116,34,NGR,.2,.3,.3); linea(g,102,30,104,14,NGR[1],3); linea(g,104,14,112,20,PLT[2],3); g.R(100,24,112,26,PLT[1]); mancha(g,113,11,3,3,lambda a:1,PLT,a=.1); [libro(g,124+q*5,33,q+2) for q in range(4)]; return g,by,(5,153,28)
    def banca_m():
        g=Fa(104,44,2); by=38; suelo(g,7,97,by-1,5,120); [g.G(x,22,x+5,by,NOG,.4,.3,.2) for x in (14,84)]; [g.G(6,12+q*4,98,15+q*4,PIN2,.12+.08*q,.1,.4) for q in range(3)]; return g,by,(7,97,14)
    for n,t in (('aranas',mesav('aranas',21,'TARANTULAS')),('escar',mesav('escarabajos',22,'ESCARABAJOS')),('morfo',mesav('azules',23,'MARIPOSAS')),('fosil',mesav('fosiles',24,'FOSILES')),('amonite',pedestal()),('recep',recep()),('banca',banca_m()),('verde',gomero(7,92))): S.pieza(n,t)
    S.pon('recep',250,YM+82); S.pon('escar',26,YM+92); S.pon('morfo',136,YM+92); S.pon('fosil',428,YM+92) ; S.pon('aranas',528,YM+92); S.pon('amonite',290,YM+188); S.pon('morfo',70,YM+198); S.pon('aranas',470,YM+198); S.pon('banca',160,H-30); S.pon('verde',6,H-22); S.pon('verde',560,H-22)
    S.gente('guia_museo',420,YM+78); S.punto('meson',420,YM+104,'Tranquilo, están todos dormidos. Bueno, casi todos.','Hablar',34); S.punto('urna',85,YM+106,'Un escarabajo que brilla como moneda nueva.','Mirar',34); S.punto('aranas',594,YM+106,'Ocho tarántulas. La etiqueta dice nueve.','Mirar',34); S.punto('amonite',328,YM+204,'Un caracol de cuando aquí había mar. Pesa más que la entrada.','Mirar',34); S.punto('morfos',262,YM+14,'Ese azul no es pintura: es pura luz en el ala.','Mirar',22)
    S.guarda(Q+'09_museo_insectos.png')
def estante_libros(f,x0,x1,y0,y1,n,seed,ks=NOG,rot=None):          # librero empotrado, con libros parados, tumbados y adornos
    rn=random.Random(seed); f.R(x0+2,y0+2,x1+3,y1,mez((255,255,255),(60,40,30),.6)[:3]); f.G(x0,y0,x1,y1,ks,.22,.2,.2); f.G(x0-3,y0-5,x1+3,y0,ks,.05,.1,.4); h=(y1-y0-4)//n
    for q in range(n):
        yb=y0+3+(q+1)*h-3; f.R(x0+4,yb-h+4,x1-4,yb,'1c100a'); [f.px(x,y,ramp([ks[2],ks[3],'1c100a'],.55+.4*(yb-y)/h+r(.03))) for x in range(x0+4,x1-3) for y in range(yb-h+4,yb+1)]; x=x0+5
        while x<x1-8:
            t=rn.random()
            if t<.07 and x+13<x1-5: [f.G(x,yb-2-j*3,x+11,yb-j*3,P(rn.choice(('rojo','verde','azul','crema','cafe'))),.2,.2,.3) for j in range(rn.randint(2,4))]; x+=13
            elif t<.11 and x+10<x1-5: mancha(f,x+4,yb-4,4,4.4,lambda a:1,rn.choice((GRD,TUR_,ORO)),a=.12); x+=10
            else:
                k=P(rn.choice(('rojo','verde','azul','crema','cafe','oro','lila','greda','turq','naranja'))); w=rn.choice((2,3,3,4)); hh=rn.randint(h-9,h-5); f.G(x,yb-hh,x+w-1,yb,k,.18,.35,.2); f.px(x+w//2,yb-hh+3,ORO[0]); f.px(x+w//2,yb-3,ORO[1]); x+=w
        f.G(x0+2,yb+1,x1-2,yb+3,ks,.05,.1,.5)
    if rot: a=f.ancho(rot,L3)//2+4; m=(x0+x1)//2; f.G(m-a,y0-9,m+a,y0,ORO,.12,.2,.35); f.txt(rot,m-f.ancho(rot,L3)//2,y0-7,'3a2404',None,L3)
def ventana_patio(f,x0,y0,x1,y1,ks=PIN2):                         # ventana de madera hacia el patio con lucecitas y arbol
    f.G(x0-6,y0-6,x1+6,y1+6,ks,.12,.3,.3)
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): u,v=(x-x0)/(x1-x0),(y-y0)/(y1-y0); f.px(x,y,ramp(['bfe4fa','e8f6fc'],v*1.6) if v<.55 else ramp(['fffdf4','ece4d4'],(v-.55)*2) if v<.78 else ramp(RZO,.3) if v<.84 else ramp(GAL,.3+.2*((x//5+y//4)%2)+r(.04)))
    for q in range(9): hx=x0+(x1-x0)*(.12+.10*q); mancha(f,min(x1-5,max(x0+5,round(hx))),y0+6+(q*7)%11,6,5,lambda a:1+.12*math.sin(a*5),VER,a=.15)
    f.R(x0+round((x1-x0)*.5),y0+12,x0+round((x1-x0)*.5)+2,y1-12,NOG[2]); [f.R(x0+(x1-x0)*q//3,y0,x0+(x1-x0)*q//3+1,y1,ks[2]) for q in (1,2)]; [f.R(x0,y0+(y1-y0)*q//4,x1,y0+(y1-y0)*q//4+1,ks[2]) for q in (1,2,3)]
    [f.px(x0+2+q*5,y0+3+round(3*math.sin(q/((x1-x0)/5)*3.1)),'ffe88a') for q in range((x1-x0)//5)]; f.G(x0-9,y1+6,x1+9,y1+10,ks,.05,.2,.4); [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.28)) for x in range(x0,x1+1) for y in range(y0,y1+1) if (x+y)%48<5]
def cultura():
    random.seed(6); W,H,YM=672,448,184; S=Salon('casa_cultura','Casa de la Cultura y Biblioteca',W,H); f=Fa(W,H,6)
    muro_cal(f,W,YM); vigas(f,W,NOG+[NOG[-1]]); zocalo(f,W,YM,RZO,22)
    estante_libros(f,18,112,46,YM-2,6,1,rot='CUENTOS'); estante_libros(f,120,214,46,YM-2,6,2,rot='POESIA'); estante_libros(f,456,550,46,YM-2,6,3,rot='HISTORIA'); estante_libros(f,558,652,46,YM-2,6,4,rot='EL PUEBLO')
    [ventana_patio(f,a,44,b,136) for a,b in ((234,282),(390,438))]
    # afiches y cuadros al centro
    f.R(300,34,374,56,NOG[4]); f.G(298,32,372,54,NOG,.15,.2,.35); f.txt('CASA DE LA',335-f.ancho('CASA DE LA',L3)//2,35,ORO[0],None,L3); f.txt('CULTURA',335-f.ancho('CULTURA',L5)//2,43,ORO[0],NOG[-1],L5)
    x0,y0,x1,y1=300,64,334,146; f.R(x0+1,y0+2,x1+2,y1+2,BL[4]); f.G(x0,y0,x1,y1,['c87850','9c4c30','6c2c1c','401410'],.2,.2,.4); f.txt('CUENTOS',317-f.ancho('CUENTOS',L3)//2,69,'fff0d0',None,L3); f.txt('A MANO',317-f.ancho('A MANO',L3)//2,77,'ffd75a',None,L3)
    for q in range(5): linea(f,308+q*4,128,310+q*3,104+abs(q-2)*3,['e8b088','c88860','9c6040'][q%3],3)
    mancha(f,317,130,10,8,lambda a:1,['f0bc94','c88860','8c5438'],a=.2); [f.px(306+q,96+round(3*math.sin(q*.7)),'fff0d0') for q in range(24)]; f.txt('SABADO',317-f.ancho('SABADO',L3)//2,138,'fff0d0',None,L3)
    cuadro(f,344,68,368,92,lambda x,y: f.px(x,y,ramp(['f8c070','e07848','8a3c5c'],(y-68)/18) if y<82+3*math.sin(x*.5) else ramp(['7c5c88','443058'],(y-80)/12)),NOG); cuadro(f,344,106,368,138,lambda x,y: f.px(x,y,ramp(CREM,.2+.1*math.sin(x+y))),NOG); [hoja(f,356,136,-1.57+a,24,5,VER) for a in (-.5,0,.5)]; mancha(f,356,114,5,5,lambda a:1+.2*math.sin(a*6),ROJ,a=.1)
    tablones(f,8,W-9,YM,H-16,PIN2,20,6); [f.mul(x,YM+j,.58+.05*j) for x in range(8,W-8) for j in range(8)]
    for y in range(YM,YM+150):                                   # dos soles de las ventanas del patio
        for x in range(8,W-8):
            for a in (230,386): u=x-(y-YM)*.32; a<u<a+56 and (u-a)%19>2 and (y-YM)%38>2 and f.mul(x,y,(1+.24*(1-(y-YM)/150),1+.20*(1-(y-YM)/150),1+.08*(1-(y-YM)/150)))
    # alfombra redonda del rincon de cuentos
    cx,cy=126,H-86
    for y in range(cy-46,cy+47):
        for x in range(cx-96,cx+97):
            d=math.hypot((x-cx)/96,(y-cy)/46)
            if d<1 and 8<x<W-8 and y<H-16: q=int(d*7); f.px(x,y,ramp((ROJ,ORO,AZU,BLA,VER,NAR,LAC)[q],.30+(.14 if (x+y)%3==0 else 0)+.12*d+r(.05)))
    CX=cierre(S,f,W,H,YM,BL,PIN2,'LEER ES GRATIS',((36,276),(396,636)),NEG)
    def mesal(s):                                                 # mesa de lectura con lamparas verdes y libros abiertos
        g=Fa(142,84,s); by=78; suelo(g,8,134,by-1,6,130); [g.G(x,42,x+5,y,NOG,.3,.3,.2) for x,y in ((14,by-8),(122,by-8),(9,by),(127,by))]; [g.px(x,18+j,ramp(NOG,.10+.05*math.sin(x*.08+j*.5)+.008*j+r(.03))) for x in range(6,136) for j in range(24)]; g.G(6,42,136,47,NOG,.3,.1,.4); g.R(6,18,136,18,NOG[0])
        for x in (36,104): g.R(x-4,30,x+4,32,ORO[2]); g.R(x,16,x+1,30,ORO[1]); g.G(x-12,7,x+13,15,['a8f0b8','3ca060','1c6438','0c3c20'],.1,.3,.4); g.R(x-10,16,x+11,16,'fff8c0'); [g.px(X,Y,mez(g.P[X,Y],(255,240,170,255),.35*(1-math.hypot((X-x)/22,(Y-30)/9)))) for X in range(x-22,x+23) for Y in range(21,40) if math.hypot((X-x)/22,(Y-30)/9)<1 and g.P[X,Y][3]>200]
        for x in (58,78): g.G(x,24,x+8,33,['ffffff','f4ecd8','d0c4a8'],.05,.2,.2); g.G(x+9,24,x+17,33,['ffffff','f4ecd8','d0c4a8'],.15,.2,.2); [g.R(x+1,26+q*2,x+7,26+q*2,'a89c84') for q in range(4)]; [g.R(x+10,26+q*2,x+16,26+q*2,'a89c84') for q in range(4)]; g.R(x,34,x+17,34,(ROJ if s%2 else AZU)[2])
        [g.G(12+0,34-q*3,28,36-q*3,P(('rojo','verde','azul')[q]),.2,.2,.3) for q in range(3)]; return g,by,(8,134,28)
    def piano():                                                  # piano vertical con partitura
        g=Fa(112,104,4); by=98; suelo(g,8,104,by-1,6,130); g.G(8,18,104,62,NOG,.32,.2,.2); g.G(5,12,107,19,NOG,.10,.1,.4); g.G(14,24,98,50,NOG,.45,.2,.2); g.G(40,26,72,48,['fffdf4','f0e8d4','d4c8a8'],.05,.2,.3); [g.R(43,30+q*4,69,30+q*4,'8c8068') for q in range(4)]; [g.R(46+q*6,29+(q*5)%9,47+q*6,31+(q*5)%9,'2a241c') for q in range(4)]
        g.G(5,62,107,72,NOG,.2,.15,.4); g.R(12,60,100,66,'fffef8'); [g.R(12+q*4,60,12+q*4,66,'b8b0a0') for q in range(22)]; [g.R(14+q*4,60,16+q*4,63,'181410') for q in range(21) if q%7 not in(2,6)]; g.G(8,72,104,by,NOG,.42,.2,.2); [g.G(x,72,x+5,by,NOG,.2,.3,.2) for x in (8,98)]; [mancha(g,50+q*8,by-4,3,1.6,lambda a:1,ORO,a=.1) for q in range(2)]; jarrito(g,20,12,0); g.R(84,2,90,12,BLA[1]); linea(g,87,2,87,-0,'3a2a1a'); return g,by,(7,105,24)
    def recep():
        g=Fa(166,96,7); by=90; suelo(g,7,158,by-1,6,130); g.G(6,42,160,by,NOG,.2,.15,.3); [(g.G(11+q*50,49,56+q*50,by-7,NOG,.34,.2,.2),g.R(11+q*50,49,56+q*50,49,NOG[-1])) for q in range(3)]; g.G(3,34,163,42,PIN2,.05,.1,.45); g.R(3,43,163,44,NOG[-1]); g.R(6,by-4,160,by,NOG[-1])
        g.G(58,10,94,30,NEG,.2,.25,.3); g.G(60,12,92,26,['d8f4ff','6ab4e0','2a6aa0'],.1,.4,.4); g.R(74,31,79,34,NEG[2]); [g.G(16,31-q*4,38,34-q*4,P(('rojo','crema','verde','azul')[q]),.2,.2,.3) for q in range(4)]; g.G(104,20,128,34,PIN2,.15,.2,.3); [g.R(106+q*7,22,111+q*7,32,CREM[1]) for q in range(3)]; mancha(g,146,30,7,4.6,lambda a:1 if math.sin(a)<.3 else .7,ORO,a=.1); g.R(140,33,152,34,NOG[2]); g.R(146,23,146,25,ORO[1]); return g,by,(5,161,28)
    def globo_():
        g=Fa(56,82,2); by=76; suelo(g,10,46,by-1,4,120); [linea(g,28,50,28+a,by,NOG[2],3) for a in (-14,0,14)]; linea(g,8,30,12,46,ORO[2],2); linea(g,12,46,40,48,ORO[2],2)
        mancha(g,28,28,20,20,lambda a:1,['a8e4f8','4ca8dc','2474b0','14487c'],a=.12); [mancha(g,x,y,a,b,lambda t:1+.2*math.sin(t*3+x),['d8e89c','90b858','587c34'],a=.15) for x,y,a,b in ((20,20,7,6),(24,36,5,8),(38,24,6,8),(36,40,4,3))]; return g,by,(10,46,12)
    def cojines(k,s): 
        g=Fa(44,34,s); by=28; suelo(g,6,38,by-1,4,110); mancha(g,22,18,16,10,lambda a:1+.04*math.sin(a*4),k,a=.15); [g.px(22+a,14+abs(a)//4,k[3]) for a in range(-6,7)]; return g,by,(7,37,10)
    def fichero():                                                # fichero de cajones
        g=Fa(60,86,5); by=80; suelo(g,7,53,by-1,5,125); g.G(6,14,54,by,PIN2,.2,.2,.3); g.G(4,10,56,15,PIN2,.05,.1,.4)
        for i in range(5):
            for j in range(3): x,y=9+j*15,18+i*12; g.G(x,y,x+13,y+10,PIN2,.12,.2,.35); g.R(x+4,y+3,x+9,y+5,'fffef4'); g.R(x+5,y+7,x+8,y+7,ORO[1])
        maceta_=cinta(3,GRD)[0].im; return g,by,(6,54,16)
    for n,t in (('mesa_a',mesal(1)),('mesa_b',mesal(2)),('piano',piano()),('recep',recep()),('globo',globo_()),('fichero',fichero()),('coj_a',cojines(ROJ+[ROJ[-1]],1)),('coj_b',cojines(['a8d8ff','4c98dc','2464a4','143c6c'],2)),('coj_c',cojines(ORO,3)),*((c,silla_palo(c,NOG+[NOG[-1]],RZO)) for c in ('sur','norte')),('verde',gomero(8,100)),('potus',cinta(9,GRD))): S.pieza(n,t)
    S.pon('recep',252,YM+92); S.pon('fichero',196,YM+36) if 0 else S.pon('fichero',20,YM+74); S.pon('piano',538,YM+98); S.pon('globo',470,YM+70)
    for x,y,m in ((264,YM+184,'mesa_a'),(470,YM+206,'mesa_b')): S.pon('sur',x+22,y-46); S.pon('sur',x+76,y-46); S.pon(m,x,y); S.pon('norte',x+22,y+30); S.pon('norte',x+76,y+30)
    S.pon('coj_a',54,H-98); S.pon('coj_b',104,H-112); S.pon('coj_c',156,H-96); S.pon('coj_b',62,H-52); S.pon('coj_a',146,H-50); S.pon('verde',574,H-18); S.pon('potus',424,H-26)
    S.gente('guia_museo',434,YM+88); S.punto('meson',434,YM+114,'Shhh... Puede leer lo que quiera, pero sin migas.','Hablar',34); S.punto('globo',498,YM+86,'Un globo del mundo. Alguien marcó el pueblo con lápiz.','Mirar',26); S.punto('piano',594,YM+114,'Le falta una tecla. Igual suena bonito.','Mirar',34); S.punto('cuentos',126,H-78,'Rincón de los cuentos. Hoy toca el del zorro que aprendió a cocinar.','Mirar',40)
    S.guarda(Q+'06_casa_cultura.png')
def correo():
    random.seed(30); W,H,YM=640,416,172; S=Salon('correo_pueblo','Correo del Pueblo',W,H); f=Fa(W,H,30)
    muro_cal(f,W,YM); cornisa(f,W,RZO); zocalo(f,W,YM,RZO,24); 
    for y0 in (30,): [f.px(x,y0+j,ramp(ROJ,.2+.12*j)) for x in range(8,W-8) for j in range(3)]
    # casillas postales de bronce con numero y cerradura
    a,b=18,176; f.R(a+2,42,b+4,YM-26,BL[5]); f.G(a,40,b,YM-28,NOG,.25,.2,.3)
    for i in range(7):
        for j in range(9):
            x,y=a+5+j*17,45+i*14; f.G(x,y,x+15,y+12,ORO,.22+.06*((i*5+j*3)%4)*.5,.25,.35); f.R(x,y,x+15,y,ORO[0]); f.R(x+3,y+2,x+12,y+6,ORO[4]); (i*7+j*4)%5 and f.R(x+4,y+3,x+10+(j%2),y+5,('ffffff','f0e4c8','dce8f4')[(i+j)%3]); f.R(x+7,y+9,x+8,y+10,ORO[4])
    f.G(56,32,138,40,ORO,.1,.2,.3); f.txt('CASILLAS',97-f.ancho('CASILLAS',L3)//2,34,'3a2404',None,L3)
    # letrero, reloj y estampillas gigantes
    f.R(214,38,404,60,RZO[5]); f.G(212,36,402,58,ROJ,.18,.12,.35); f.txt('CORREO DEL PUEBLO',320-f.ancho('CORREO DEL PUEBLO')//2,43,'ffffff',ROJ[4]); f.R(222,41,238,53,'ffffff'); linea(f,222,41,230,48,ROJ[2]); linea(f,238,41,230,48,ROJ[2])
    def estampilla(x,y,w,h,n):
        [f.R(x+i,y-1,x+i+1,y+h+1,'ffffff') for i in range(0,w,4)]; [f.R(x-1,y+i,x+w+1,y+i+1,'ffffff') for i in range(0,h,4)]; f.R(x,y,x+w,y+h,'fffef8')
        for Y in range(y+3,y+h-2):
            for X in range(x+3,x+w-2): u,v=(X-x-3)/(w-6),(Y-y-3)/(h-6); f.px(X,Y,ramp((['fce0a0','f0a060','c85c50'],['b0e0f4','6cb0dc','3c70a8'],['f8d0e0','d080b0','7c4488'],['d8f0b0','88c070','3c8050'])[n],v*.9+.05*math.sin(X*.3)) if v<.62+.10*math.sin(u*7+n) else ramp((['8c4c5c','4c2438'],['c89c60','805830'],['3c5c94','1c2c54'],['5c8c48','284c24'])[n],(v-.5)*1.2+r(.06)))
        m=x+w//2
        if n==0: mancha(f,m,y+h//2-4,5,5,lambda a:1,ORO,a=.02)
        elif n==1: f.G(m-4,y+9,m+4,y+h-8,RZO,.2,.3,.2); [f.R(m-5+j,y+8-j,m+5-j,y+8-j,RZO[1]) for j in range(5)]; f.R(m-1,y+12,m+1,y+14,'fffbe0')
        elif n==2: mariposa(f,m,y+h//2,9,MORFO)
        else: mancha(f,m-2,y+h//2+2,8,5,lambda a:1,NAR,a=.15); mancha(f,m+6,y+h//2-3,3.6,3.4,lambda a:1,NAR,a=.1); f.px(m+7,y+h//2-4,'1a1208'); f.R(m+10,y+h//2-3,m+11,y+h//2-3,ORO[2])
        f.txt(str((50,100,200,500)[n]),x+w-4-f.ancho(str((50,100,200,500)[n]),L3),y+h-9,'ffffff',NEG[2],L3)
    [estampilla(212+q*36,68,28,38,n) for q,n in enumerate((0,2))]; [estampilla(338+q*36,68,28,38,n) for q,n in enumerate((3,1))]; mancha(f,307,86,20,20,lambda a:1,NOG,a=.2); mancha(f,307,86,16.4,16.4,lambda a:1,['ffffff','fbf6e8','e4dcc4'],a=.05); [f.px(round(307+13*math.cos(q*.5236)),round(86+13*math.sin(q*.5236)),NEG[2]) for q in range(12)]; linea(f,307,86,307,76,NEG[2],2); linea(f,307,86,315,90,NEG[2],2); mancha(f,307,86,1.6,1.6,lambda a:1,ROJ,a=.1)
    # ventanillas con vidrio y reja de bronce
    a,b=212,404; f.G(a-4,112,b+4,YM,NOG,.2,.15,.3)
    for q,t in enumerate(('CARTAS','GIROS','BULTOS')):
        x=a+q*65; f.G(x,116,x+61,125,ORO,.1,.15,.35); f.txt(t,x+31-f.ancho(t,L3)//2,118,'3a2404',None,L3); f.R(x,126,x+61,YM-14,'3c2a20'); [f.px(X,Y,ramp(['fff0c4','e8c88c','a07c4c','5c4028'],.15+.5*(Y-126)/32+.02*math.sin(X)+r(.03))) for X in range(x+1,x+61) for Y in range(127,YM-14)]
        poblar(f,x+4,x+58,146,(libro,paquete,paquete)[q],q*3); f.R(x+1,147,x+60,148,NOG[1]); [f.R(X,126,X,140,ORO[2]) for X in range(x+6,x+60,8)]; f.R(x,140,x+61,141,ORO[1]); [f.px(X,Y,mez(f.P[X,Y],(255,255,255,255),.26)) for X in range(x+1,x+61) for Y in range(127,YM-14) if (X+Y)%40<5]; f.G(x-2,YM-14,x+63,YM-9,PIN2,.05,.1,.45); f.R(x+20,YM-13,x+40,YM-11,ORO[3])
    # mapa del pueblo y repisa de encomiendas
    a,b=432,540; f.G(a-4,38,b+4,112,NOG,.15,.25,.3)
    for y in range(42,109):
        for x in range(a,b+1): c=math.sin(x*.05+y*.03)+math.sin(y*.09-x*.02); f.px(x,y,ramp(['f4ecc8','dccf98','b8a870'],.25+.2*c*.5+r(.03)) if y>62+8*math.sin(x*.06) else ramp(['c8b088','a08058','785c3c'],.3+.3*math.sin(x*.2+y*.3)*.5+r(.05)))
    for x in range(a,b+1): y=round(94+5*math.sin(x*.07)); f.R(x,y,x,y+2,'5ca8d0')
    [f.R(a+18,70+q*8,b-14,71+q*8,'ffffff') for q in range(3)]; [f.R(a+24+q*17,66,a+25+q*17,90,'ffffff') for q in range(5)]; f.R(a+46,76,a+56,84,'78b060'); L=((444,54),(470,72),(498,60),(522,82),(490,100)); [linea(f,*L[q],*L[q+1],'c22430') for q in range(4)]; [mancha(f,x,y,2.6,2.6,lambda a:1,ROJ,a=.05) for x,y in L]
    a,b=556,628; f.G(a,34,b,YM-1,GAL,.4,.15,.25); f.R(a+4,38,b-4,YM-5,'2c3036')
    for q in range(5): y1=62+q*25; [f.px(x,y,ramp(GAL,.5+.35*(y1-y)/22)) for x in range(a+4,b-3) for y in range(y1-22,min(YM-5,y1+1))]; y1<YM-4 and (poblar(f,a+6,b-6,y1,paquete,q*4,1),f.G(a+2,y1+1,b-2,y1+3,GAL,.1,.1,.4))
    losa(f,W,H,YM,BEI,34,28,.40,7,0,.05); brillo(f,W,H,YM,(120,310,500),.32,8,52)
    f.R(196,YM+66,420,YM+68,ORO[1]); [f.px(x,YM+69,ORO[3]) for x in range(196,421)]; f.txt('ESPERE AQUI SU TURNO',308-f.ancho('ESPERE AQUI SU TURNO',L3)//2,YM+73,RZO[2],None,L3)
    CX=cierre(S,f,W,H,YM,BL,ROJ,'CARTAS CON CARIÑO',((36,250),(390,604)),['7ad0a0','2c8c5c','1c6440','0e3c24','06200f'])
    def buzon():
        g=Fa(44,92,2); by=86; suelo(g,8,37,by-1,4,125); g.G(12,by-8,32,by,ROJ,.45,.3,.2)
        for y in range(8,by-7): w=14 if y>20 else round(14*(1-((20-y)/13)**2)**.5) if y>7 else 0; [g.px(22+e,y,ramp(ROJ,.14+.020*(e+14)+(-.08 if e in(-8,-7) else 0)+(.25 if y in(22,by-12) else 0)+r(.02))) for e in range(-w,w+1)]
        g.G(12,28,32,33,NEG,.5,.1,.3); g.R(12,34,32,34,ROJ[0]); g.G(13,42,31,56,LAC,.05,.2,.2); g.R(14,43,30,55,'ffffff'); linea(g,14,43,22,50,ROJ[2]); linea(g,30,43,22,50,ROJ[2]); g.txt('CARTA',22-g.ancho('CARTA',L3)//2,62,'ffffff',ROJ[4],L3); return g,by,(8,36,12)
    def escrit(s):                                                # escritorio alto para escribir cartas, con lampara y tinta
        g=Fa(96,84,s); by=78; suelo(g,8,88,by-1,5,130); [g.G(x,38,x+4,by,NOG,.3,.3,.2) for x in (12,80)]; g.G(8,38,88,50,NOG,.25,.15,.35); g.R(40,43,56,44,ORO[1]); [g.px(x,20+j,ramp(NOG,.10+.05*math.sin(x*.09+j*.6)+.01*j+r(.03))) for x in range(6,91) for j in range(18)]; g.R(6,20,90,20,NOG[0]); g.R(6,38,90,38,NOG[-1])
        for x,y in ((22,24),(44,27)): g.G(x,y,x+15,y+9,['ffffff','fbf4e0','dccfae'],.05,.2,.2); [g.R(x+2,y+2+q*2,x+12-q*2,y+2+q*2,'8c84a0') for q in range(3)]; g.R(x+11,y+1,x+13,y+3,ROJ[1])
        g.G(66,24,72,31,NGR,.2,.4,.3); linea(g,70,24,77,10,'ffffff',2); linea(g,71,22,78,9,GRU[2]); g.G(78,26,86,33,['ffb0a0','c84030','7c1c14'],.1,.3,.3); return g,by,(9,88,22)
    def sacas():                                                  # sacas de correo de lona
        g=Fa(88,70,3); by=64; suelo(g,8,80,by-1,5,125)
        for x,h,w in ((24,34,17),(62,30,16),(44,24,17)): 
            yb=by if x==44 else by-8; mancha(g,x,yb-h//2,w,h*.62,lambda a:1+.05*math.sin(a*5+x),['f4e8c8','d4c094','a89060','74603c'],a=.15); g.R(x-6,yb-round(h*1.08),x+6,yb-round(h*1.0),['8c5c30'][0]); [linea(g,x+a//2,yb-round(h*1.05),x+a,yb-round(h*1.32),['e4d4a8'][0],3) for a in (-7,0,7)]; g.R(x-9,yb-h//2-2,x+9,yb-h//2+6,ROJ[2]); g.txt('CP',x-g.ancho('CP',L3)//2,yb-h//2,'ffffff',None,L3)
        return g,by,(8,80,18)
    def romana_():                                                # balanza de encomiendas con caja encima
        g=Fa(64,98,2); by=92; suelo(g,8,56,by-1,5,125); g.G(10,by-14,54,by,GAL,.2,.2,.3); g.G(8,by-18,56,by-13,GAL,.05,.1,.4); g.G(28,20,34,by-18,GAL,.2,.4,.1); mancha(g,31,18,14,13,lambda a:1,RZO,a=.1); mancha(g,31,18,11,10,lambda a:1,LAC,a=.03); [g.px(round(31+8.6*math.cos(q*.45)),round(18+8*math.sin(q*.45)),NEG[2]) for q in range(14)]; linea(g,31,18,37,13,'c22430'); g.G(14,by-44,50,by-18,['e8c494','c49460','8e6238','5c3a1e'],.18,.2,.3); g.R(30,by-44,34,by-18,'f0d8a8'); g.R(17,by-30,26,by-24,'ffffff'); return g,by,(8,56,16)
    def bici_():                                                  # bicicleta del cartero con canasto
        g=Fa(108,76,4); by=70; suelo(g,8,100,by-1,4,115)
        for cx in (24,84):
            for t in range(0,360,3): a=math.radians(t); [g.px(round(cx+q*math.cos(a)),round(by-17+q*math.sin(a)),k) for q,k in ((17,NEG[2]),(16,NEG[1]),(14.6,GAL[2]))]
            [linea(g,cx,by-17,round(cx+14*math.cos(q*.7)),round(by-17+14*math.sin(q*.7)),GAL[2]) for q in range(9)]; mancha(g,cx,by-17,2,2,lambda a:1,GAL,a=.1)
        for p in ((24,by-17,40,by-42),(40,by-42,74,by-42),(40,by-42,50,by-17),(50,by-17,76,by-40),(24,by-17,50,by-17),(84,by-17,74,by-48)): linea(g,*p,ROJ[2],3); linea(g,p[0],p[1]-1,p[2],p[3]-1,ROJ[0])
        g.G(32,by-50,48,by-45,NOG,.2,.3,.3); g.R(40,by-46,41,by-40,GAL[2]); linea(g,74,by-48,70,by-58,GAL[1],2); linea(g,70,by-58,80,by-60,NEG[1],3); mancha(g,50,by-17,4,4,lambda a:1,GAL,a=.2); g.G(80,by-58,102,by-42,PIN2,.2,.2,.3); [g.R(82+q*4,by-57,83+q*4,by-43,PIN2[3]) for q in range(5)]; [g.R(82+q*5,by-64+q%2*2,86+q*5,by-58,('ffffff','f8f0d8')[q%2]) for q in range(4)]; g.G(8,by-42,28,by-26,NOG,.3,.2,.3); g.R(8,by-36,28,by-36,NOG[1]); return g,by,(10,98,14)
    for n,t in (('buzon',buzon()),('escr_a',escrit(2)),('escr_b',escrit(5)),('sacas',sacas()),('romana',romana_()),('bici',bici_()),('norte',silla_palo('norte',NOG+[NOG[-1]],RZO)),('verde',gomero(6,96)),('potus',cinta(8,GRD))): S.pieza(n,t)
    S.pon('buzon',20,YM+46); S.pon('escr_a',60,YM+144); S.pon('norte',86,YM+176); S.pon('escr_b',178,YM+176); S.pon('norte',204,YM+208); S.pon('sacas',536,YM+70); S.pon('romana',462,YM+62); S.pon('bici',474,YM+190); S.pon('verde',10,H-22); S.pon('potus',584,H-26)
    S.gente('guia_museo',434,YM+56); S.punto('caja',420,YM+82,'¿Carta de amor o encomienda? Las de amor van primero.','Hablar',36); S.punto('buzon',42,YM+62,'Un buzón rojo, recién pintado.','Mirar',28); S.punto('casillas',130,YM+14,'La casilla 27 está llena. Nadie sabe de quién es.','Mirar',34); S.punto('mapa',486,YM+76 if 0 else YM+14,'La ruta del cartero. Hay un perro marcado en cada esquina.','Mirar',28)
    S.guarda(Q+'30_correo_pueblo.png')
CEL=['e4f4ff','a8d4f4','5ca4e0','2c74bc','184c8c','0c2c58']
def tableta(f,cx,by,g=1.0):                                      # mascota: capsula con bigote y sombrero
    q=lambda v: round(v*g); mancha(f,cx,by-q(16),11*g,16*g,lambda a:1+.04*abs(math.cos(a)),LAC,a=.06); [f.px(X,Y,ramp(CEL,.45+.02*(X-cx+q(11))/g)) for X in range(cx-q(12),cx+q(12)+1) for Y in range(by-q(14),by+1) if ((X-cx)/(11*g))**2+((Y-by+q(16))/(16*g))**2<=1]
    [f.R(cx+s*q(4)-(1 if g>1 else 0),by-q(21),cx+s*q(4),by-q(19),'2a2420') for s in (-1,1)]; [mancha(f,cx+s*q(4),by-q(14),4.6*g,2*g,lambda a:1,GRU,a=.05) for s in (-1,1)]; f.G(cx-q(8),by-q(38),cx+q(8),by-q(30),NOG,.2,.3,.3); f.R(cx-q(13),by-q(30),cx+q(13),by-q(28),NOG[1]); f.R(cx-q(8),by-q(32),cx+q(8),by-q(31),ROJ[1])
def alivio():
    random.seed(18); W,H,YM=560,400,164; S=Salon('farmacia_alivio','Farmacia Don Alivio',W,H); f=Fa(W,H,18)
    muro_cal(f,W,YM); cornisa(f,W,CEL); zocalo(f,W,YM,CEL[1:]+[CEL[-1]],20)
    f.R(150,24,414,48,CEL[5]); f.G(148,22,412,46,LAC,.04,.15,.3); f.R(148,22,412,23,CEL[3]); f.R(148,45,412,46,CEL[3]); f.txt('FARMACIA DON ALIVIO',290-f.ancho('FARMACIA DON ALIVIO')//2,26,CEL[4]); f.txt('CASI LO MISMO PERO CON CARIÑO',290-f.ancho('CASI LO MISMO PERO CON CARIÑO',L3)//2,38,ROJ[2],None,L3); tableta(f,164,47,.62)
    # estanteria corrida de remedios detras del meson
    for p in range(5):
        a=18+p*106; b=a+100; f.R(a+2,56,b+3,YM-1,BL[4]); f.G(a,54,b,YM-1,LAC,.16,.12,.25); f.G(a,54,b,63,CEL,.45,.15,.35); t=('DOLOR','TOS','GUATA','PIEL','PENAS')[p]; f.txt(t,a+50-f.ancho(t,L5)//2,55,'ffffff',CEL[5],L5)
        for q in range(5):
            y1=80+q*18; [f.px(x,y,ramp(GAL,.10+.38*(y1-y)/15+r(.02))) for x in range(a+3,b-2) for y in range(y1-15,min(YM-1,y1+1))]
            if y1<YM: poblar(f,a+5,b-4,y1,(cajita,pote,frasco,cajita,blister)[(q+p)%5],p*13+q*5+1,0,**({'h':8} if (q+p)%5 in(0,3) else {})); f.R(a+1,y1+1,b-1,y1+2,CEL[1]); [f.R(a+6+i*19,y1+1,a+14+i*19,y1+2,'ffffff') for i in range(5)]
    losa(f,W,H,YM,['f6fbff','e6f0f8','cadcea','a4bcd0','7890a8'],30,26,.34,8,0,.05); [f.px(random.randint(9,W-10),random.randint(YM+8,H-17),CEL[2]) for _ in range(900)]; brillo(f,W,H,YM,(110,280,450),.45,8,96)
    CX=cierre(S,f,W,H,YM,BL,CEL,'QUE SE MEJORE',((30,214),(346,530)),GAL[2:]+NEG)
    def meson_():                                                 # meson azul corrido con la mascota pintada
        g=Fa(330,94,7); by=88; suelo(g,7,322,by-1,6,130); g.G(6,42,324,by,CEL,.62,.08,.3); g.G(3,34,327,42,LAC,.03,.05,.5); g.R(3,43,327,44,CEL[5]); g.R(6,by-5,324,by,GAL[5]); [(mancha(g,x,67,17,17,lambda a:1,LAC,a=.05),mancha(g,x,67,15,15,lambda a:1,CEL,a=.12),tableta(g,x,82,.72)) for x in (52,276)]
        g.txt('REMEDIOS BUENOS',165-g.ancho('REMEDIOS BUENOS')//2,56,'ffffff',CEL[5]); g.txt('CONSEJOS MEJORES',165-g.ancho('CONSEJOS MEJORES',L3)//2,70,ORO[0],None,L3)
        g.G(118,10,148,32,NEG,.2,.25,.3); g.G(120,12,146,27,['d8f4ff','6ab4e0','2a6aa0'],.1,.4,.4); g.R(130,32,136,35,NEG[2]); g.G(156,26,170,36,NEG,.25,.3,.3); g.R(158,28,168,30,'8ce0a8')
        x=14
        for q in range(7): x+=(cajita(g,x,34,q,h=8) if q%2 else pote(g,x,34,q))+2
        g.G(186,12,240,34,LAC,.05,.15,.3); g.R(186,12,240,17,ROJ[1]); g.txt('OFERTA',213-g.ancho('OFERTA',L3)//2,12,'ffffff',None,L3); [blister(g,190+q*10,33,q+3,13) for q in range(5)]; [frasco(g,250+q*11,34,q) for q in range(3)]; mancha(g,300,28,7,7,lambda a:1,['ffffff','e8f4f8','bcd4dc'],a=.05); [mancha(g,297+q*3,30-q%2*4,1.8,1.8,lambda a:1,(ROJ,ORO,VER)[q%3],a=.1) for q in range(4)]; g.R(295,20,305,22,CEL[3]); return g,by,(5,325,30)
    def pesa():                                                   # balanza de persona con espejo
        g=Fa(50,112,2); by=106; suelo(g,8,42,by-1,5,125); g.G(9,by-9,41,by,NEG,.3,.2,.3); g.G(12,by-12,38,by-8,GAL,.1,.2,.4); g.G(20,30,30,by-12,LAC,.15,.4,.1); mancha(g,25,20,16,16,lambda a:1,CEL,a=.3); mancha(g,25,20,13,13,lambda a:1,LAC,a=.03); [g.px(round(25+10.6*math.cos(q*.42)),round(20+10.6*math.sin(q*.42)),NEG[2]) for q in range(15)]; linea(g,25,20,32,13,'c22430',2); g.txt('100',25-g.ancho('100',L3)//2,24,NEG[2],None,L3); g.R(17,44,33,54,ORO[1]); g.txt('SUBA',25-g.ancho('SUBA',L3)//2,47,'3a2404',None,L3); return g,by,(8,42,16)
    def banca_():
        g=Fa(110,56,2); by=50; suelo(g,8,102,by-1,4,120); [g.G(x,34,x+2,by,GAL,.3,.3,.2) for x in (16,92)]; [(g.G(9+q*32,8,37+q*32,24,CEL,.35,.2,.3),g.G(8+q*32,26,38+q*32,34,CEL,.22,.15,.45)) for q in range(3)]; g.R(9,35,101,36,GAL[4]); return g,by,(8,102,16)
    for n,t in (('meson',meson_()),('pesa',pesa()),('banca',banca_()),('gond_a',gond(118,4,pote,blister,CEL[1:]+[CEL[-1]],LAC,'BEBES',ROJ,panal)),('gond_b',gond(118,7,frasco,cajita,CEL[1:]+[CEL[-1]],LAC,'',ROJ)),('verde',cinta(6,LAC)),('gomero',gomero(5,90))): S.pieza(n,t)
    S.pon('meson',110,YM+80); S.pon('pesa',492,YM+70); S.pon('gond_a',30,YM+176); S.pon('gond_b',372,YM+162); S.pon('banca',180,YM+150) if 0 else S.pon('banca',76,H-30); S.pon('verde',40,YM+38); S.pon('gomero',462,H-16)
    S.gente('optica_ximena',460,YM+76); S.punto('caja',444,YM+102,'Tómese una cada ocho horas y no me lea el papelito, que se asusta.','Hablar',38); S.punto('pesa',517,YM+86,'La pesa cobra cien pesos y siempre dice de más.','Mirar',28); S.punto('penas',500,YM+12 if 0 else YM+14,'Estante de las penas: agüita de melisa y un pañuelo.','Mirar',24)
    S.guarda(Q+'18_farmacia_alivio.png')
def panaderia():
    random.seed(14); W,H,YM=640,424,176; S=Salon('panaderia_porfiada','Panadería La Marraqueta Porfiada',W,H); f=Fa(W,H,14); LAD=['d89070','b8684a','94482e','682c1a','42180c']; VBO=['8cc898','3c7c50','1f5434','123a22','0a2414','04120a']
    muro_cal(f,W,YM,ks=OCR_); vigas(f,W,NOG+[NOG[-1]]); zocalo(f,W,YM,LAD+[LAD[-1]],22)
    # horno de barro y ladrillo empotrado
    a,b=16,176; cx=(a+b)//2
    for y in range(30,YM):
        for x in range(a,b+1): v=(y-30)//7; q=(x+v%2*8)%16; f.px(x,y,ramp(PIE,.30+r(.06)) if q==0 or (y-30)%7==0 else ramp(LAD,.18+((x+v%2*8)//16*7+v*5)%6*.07+.0012*(y-30)+r(.05)))
    f.G(a-3,26,b+3,32,NOG,.1,.15,.4); f.R(a-3,33,b+3,33,NOG[-1])
    for y in range(56,142):
        for x in range(cx-58,cx+59):
            e=(x-cx)/50; yy=58+46*(1-math.sqrt(max(0,1-e*e))) if abs(e)<=1 else 999; e2=(x-cx)/58; y2=50+50*(1-math.sqrt(max(0,1-e2*e2))) if abs(e2)<=1 else 999
            if y>=yy and y<138: v=(y-58)/80; d=math.hypot(e*.9,(y-130)/60); f.px(x,y,ramp(['fff4b0','ffc040','f07020','a02c10','4c1408','1c0804'],min(.98,.05+d*.92+.10*math.sin(x*.3+3*math.sin(y*.2))+r(.04))))
            elif y>=y2 and y<142: t=math.atan2(y-104,x-cx); f.px(x,y,ramp(PIE,.2+.28*((int((t+3.2)*9))%2)*.6+(.5 if (t+3.2)*9%1<.10 else 0)+r(.05)))
    f.G(cx-60,138,cx+60,145,PIE,.12,.1,.5); [pan(f,cx-40+q*18,136,(0,1,0,3,0)[q]) for q in range(5)]; [f.px(cx-36+q,130-abs((q%8)-4),'ffe070') for q in range(72)]; f.G(cx-24,149,cx+24,YM-3,NEG,.4,.2,.3); f.R(cx-14,158,cx+14,159,ORO[2]); linea(f,b-4,YM-2,b+8,60,PIN2[1],3); f.G(b,40,b+16,62,PIN2,.12,.2,.3)
    # letrero verde de la casa
    f.R(202,28,446,54,VBO[5]); f.G(200,26,444,52,VBO,.36,.10,.3); f.R(200,26,444,26,VBO[0]); f.txt('LA MARRAQUETA PORFIADA',322-f.ancho('LA MARRAQUETA PORFIADA')//2,32,'fff4d0',VBO[5]); f.txt('PAN PORFIADO DESDE LAS CUATRO',322-f.ancho('PAN PORFIADO DESDE LAS CUATRO',L3)//2,44,ORO[1],None,L3)
    # paneras de mimbre en la pared, con cartelito
    for q,(t,p) in enumerate((('MARRAQUETA',0),('HALLULLA',1),('DOBLADITA',2),('INTEGRAL',3))):
        for fi in range(2):
            x,y=204+q*61,88+fi*46; f.R(x+2,y+2,x+58,y+20,mez(OCR_ and (200,150,60),(60,40,20),.4)[:3]) if 0 else None
            for j in range(4): [ (pan(f,x+4+i*11+j%2*4,y-2-j*4,p+(4*0)) ) for i in range(4 if j%2==0 else 3)] if j<3 else None
            [f.px(x+i,y-3+j,ramp(MIM,.18+.10*((i//3+j//2)%2)+.03*j+.12*abs(i-28)/28+r(.04))) for i in range(57) for j in range(17) if i>=j//4 and i<57-j//4]; f.R(x-1,y-4,x+57,y-3,MIM[0]); f.R(x-1,y-2,x+57,y-2,MIM[4]); [f.px(x+i,y+14+j,mez(f.P[x+i,y+14+j],(60,30,10,255),.4-.12*j)) for i in range(2,58) for j in range(3)]
            if fi==0: f.R(x+4,y+2,x+52,y+10,'fffbe8'); f.txt(t,x+28-f.ancho(t,L3)//2,y+4,NOG[3],None,L3)
            else: f.R(x+14,y+2,x+42,y+10,ROJ[2]); k=str((1890,1990,2290,2490)[q]); f.txt(k,x+28-f.ancho(k,L3)//2,y+4,'ffffff',None,L3)
    # pizarra de dulces y repisa de tortas
    a,b=470,628; f.G(a-3,28,b+1,70,NOG,.15,.25,.3); tiza(f,a,31,b-2,67)
    for q,(t,k) in enumerate((('EMPOLVADO','600'),('BERLIN','800'),('CALZON ROTO','500'),('CHILENITO','700'))): f.txt(t,a+4,35+q*8,'f8f4ea',None,L3); f.txt(k,b-6-f.ancho(k,L3),35+q*8,'ffd75a',None,L3)
    f.R(a-2,78,b+2,YM-1,OCR_[4]); f.G(a-3,76,b+1,YM-2,NOG,.22,.15,.25)
    for q in range(3): y1=102+q*24; f.R(a,y1-21,b-2,y1,'2a180c'); [f.px(x,y,ramp(['f8dca8','c89858','7c4c24'],.12+.5*(y1-y)/21+r(.03))) for x in range(a,b-1) for y in range(y1-21,y1+1)]; poblar(f,a+3,b-5,y1,(torta,queque,torta)[q],q*2+1,2); f.G(a-2,y1+1,b,y1+3,NOG,.05,.1,.5)
    losa(f,W,H,YM,BEI,30,26,.5,3,.02,.08)
    for y in range(YM,H-15):
        for x in range(8,W-8): u,v=(x-8)//30,(y-YM)//26; (u+v)%2 and f.mul(x,y,(.93,.74,.58))
    for y in range(YM,YM+120):                                   # resplandor del horno
        for x in range(8,300): d=math.hypot((x-96)/150,(y-YM)/110); d<1 and f.mul(x,y,(1+.34*(1-d),1+.10*(1-d),1-.10*(1-d)))
    CX=cierre(S,f,W,H,YM,OCR_,NOG+[NOG[-1]],'PAN CALIENTE',((36,250),(390,604)),PIN2)
    def meson_():                                                 # vitrina de dulces con cubierta de madera
        g=Fa(250,96,7); by=90; suelo(g,7,242,by-1,6,130); g.G(6,34,244,by,PIN2,.25,.12,.3); g.R(12,40,176,74,'3a2414'); [g.px(x,y,ramp(['fff0c8','e8c890','a87c48'],.05+.4*(y-40)/34+r(.02))) for x in range(12,177) for y in range(40,75)]; poblar(g,15,172,56,queque,2,2); g.R(12,57,176,58,PLT[1]); poblar(g,15,172,73,pan,1,3); [g.px(x,y,mez(g.P[x,y],(255,255,255,255),.32)) for x in range(12,177) for y in range(40,75) if (x+y)%62<7]; g.R(11,39,177,39,PLT[0])
        g.G(3,26,247,34,PIN2,.04,.05,.5); g.R(3,35,247,36,PIN2[5]); g.G(184,44,238,80,VBO,.35,.2,.3); g.txt('PAN',211-g.ancho('PAN',L5)//2,50,'fff4d0',VBO[5],L5); g.txt('AMIGO',211-g.ancho('AMIGO',L5)//2,62,ORO[0],VBO[5],L5); g.R(6,by-4,244,by,PIN2[5])
        g.G(196,4,226,26,NEG,.25,.2,.3); g.G(198,6,224,16,['d8f8d8','70c890','2c7c50'],.1,.3,.3); [g.R(199+q%5*5,18+q//5*3,202+q%5*5,19+q//5*3,GRU[1]) for q in range(10)]; mancha(g,40,20,20,6,lambda a:1,MIM,a=.2); [pan(g,24+q*12,18,q%2) for q in range(3)]; [g.G(80+q*9,10+q%2*2,86+q*9,26,['f4e4c0','d8b880','a88048'],.1,.3,.3) for q in range(5)]; [linea(g,83+q*9,12,82+q*9+(q%3-1)*3,2,PIN2[1],2) for q in range(5)]; return g,by,(5,245,30)
    def sacos():
        g=Fa(104,78,3); by=72; suelo(g,8,96,by-1,6,130)
        for x,yb,w in ((28,by-10,20),(76,by-10,20),(52,by,22)):
            mancha(g,x,yb-19,w,20,lambda a:1+.045*math.sin(a*6+x),['fbf2da','e4d2a8','bca074','86704a'],a=.12); g.R(x-12,yb-38,x+12,yb-35,'d8c090'); [linea(g,x+a//2,yb-37,x+a,yb-43,'e8d8b0',3) for a in (-10,-3,4,11)]; g.txt('HARINA',x-g.ancho('HARINA',L3)//2,yb-22,LAD[2],None,L3); [linea(g,x,yb-6,x+a,yb-14,ORO[2]) for a in (-4,0,4)]
        [g.px(random.randint(10,96),by-random.randint(-1,3),'ffffff') for _ in range(40)]; return g,by,(8,96,20)
    def amasadero():                                              # meson enharinado con masa, uslero y panes crudos
        g=Fa(150,80,5); by=74; suelo(g,8,142,by-1,6,130); [g.G(x,42,x+6,by,PIN2,.35,.3,.2) for x in (12,132)]; g.R(18,by-14,131,by-12,PIN2[3]); [g.px(x,16+j,ramp(PIN2,.10+.06*math.sin(x*.07+j*.5)+.008*j+r(.03))) for x in range(5,146) for j in range(26)]; g.G(5,42,145,48,PIN2,.28,.08,.45)
        [g.px(x,y,mez(g.P[x,y],(255,255,255,255),.75*random.random())) for x in range(20,126) for y in range(18,41) if math.hypot((x-72)/54,(y-29)/11)<1]; mancha(g,46,25,14,9,lambda a:1+.05*math.sin(a*3),['fffaf0','f4e4c4','d4bc90'],a=.1); [mancha(g,80+q%3*13,24+q//3*9,5.4,3.6,lambda a:1,['fffaf0','f4e4c4','d4bc90'],a=.1) or linea(g,80+q%3*13,22+q//3*9,80+q%3*13,26+q//3*9,'d4bc90') for q in range(6)]; linea(g,20,38,60,34,PIN2[1],4); linea(g,14,39,20,38,PIN2[3],2); linea(g,60,34,66,33,PIN2[3],2); g.G(124,20,138,36,LAC,.1,.2,.3); mancha(g,131,20,7,2.6,lambda a:1,['ffffff','f4f0e4'],a=.05); return g,by,(8,142,26)
    def carro_b():                                                # carro de bandejas del panadero
        g=Fa(72,116,4); by=110; suelo(g,8,64,by-1,5,125); [g.G(x,8,x+3,by-5,PLT,.2,.4,.2) for x in (8,61)]; g.R(8,8,64,10,PLT[1])
        for q in range(5): y=28+q*18; g.R(12,y-14,60,y,'30241c') if 0 else None; [pan(g,13+i*12,y,(q+i)%4) for i in range(4)]; g.R(9,y+1,63,y+3,PLT[2]); g.R(9,y+1,63,y+1,PLT[0])
        [mancha(g,x,by-3,3,3,lambda a:1,NGR,a=.2) for x in (12,60)]; return g,by,(8,64,14)
    for n,t in (('meson',meson_()),('sacos',sacos()),('amasa',amasadero()),('carro',carro_b()),('verde',gomero(5,94)),('potus',cinta(4,GRD)),('sur',silla_palo('sur',NOG+[NOG[-1]],CRE)),('este',silla_palo('este',NOG+[NOG[-1]],CRE)),('oeste',silla_palo('oeste',NOG+[NOG[-1]],CRE)),('mesa',mesa_redonda_(PIN2,NGR,lambda g,cx,cy:(mancha(g,cx-6,cy+2,11,5,lambda a:1,MIM,a=.2),pan(g,cx-14,cy+1,0),pan(g,cx-5,cy+2,1),g.R(cx+12,cy-3,cx+17,cy+3,'ffffff'),g.R(cx+13,cy-3,cx+16,cy-2,'6c3c1c')),5,56))): S.pieza(n,t)
    S.pon('meson',256,YM+88); S.pon('amasa',22,YM+90); S.pon('sacos',16,YM+172); S.pon('carro',536,YM+72); S.pon('carro',578,YM+88) if 0 else None
    for x,y in ((398,YM+168),(536,YM+212),(166,YM+212)): S.pon('mesa',x,y); S.pon('este',x-28,y+2); S.pon('oeste',x+54,y+2)
    S.pon('potus',26,H-24); S.pon('verde',566,H-22) if 0 else None
    S.gente('garzon_joven',210,YM+84); S.punto('caja',222,YM+110,'La marraqueta no se corta, se parte con la mano.','Hablar',38); S.punto('horno',196,YM+16,'El horno no se apaga desde las cuatro de la mañana.','Mirar',30); S.punto('carro',574,YM+86,'Bandeja recién salida. Quema, pero nadie espera.','Mirar',30)
    S.guarda(Q+'14_panaderia_porfiada.png')
if __name__=='__main__': [globals()[n]() for n in (sys.argv[1:] or ['museo','cultura','correo','alivio','panaderia'])]
