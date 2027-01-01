# Hostal La Nana: se entra por el jardin (porton verde, enredadera, piscina), de ahi a la casa con la cocina roja y a la pieza. Dibujado desde cero mirando las fotos.
from hotel_piezas import *
import plantas
EST=['fff0d4','f0d8b0','dcbc8c','b8925f','8c6a40','5e4426']; OLI=['d2d08c','a8a860','82843e','5c6028','3c4018','242a0e']; CR=['fff6e2','f6e6c4','e6cea0','c4a474','98784c']; BU=['f0788a','c43450','96183a','660c26','3a0614']; TJ=['f8d0a4','e8b080','cc8c5c','a4663c','744224']
GRT=['b4b8c0','8c919c','686d79','474b57','2b2e38']; RC=['ff9a86','f0483c','d02430','a01426','640a1a']; LAV=['f4f8ff','cfdcff','a4b8f4','7088d0','4c5ca0']; DUR=['fff0d8','ffd0a0','f8a468','d87840','a04c20']; TUR=['a8f0dc','4cc8a8','249078','12604e']; GCAS=['f4f2ec','dcd8ce','c0bab0','98928a','6c6862']
ROSA=['fde4e8','ecbcc6','d494a4','ac6a7e','7a4456']; GRIS=['b2b6c2','8a8f9e','666b7b','4a4e5e','303340']; ROB=['ffd48c','eaac58','cc8636','a06222','6e4014','44260a']
def piedra(f,x0,x1,y0,y1,ks=EST,a=21,b=15):                     # muro de estuco con piedras abultadas
    c={}
    for i in range(-1,(x1-x0)//a+3):
        for j in range(-1,(y1-y0)//b+3): random.seed(i*733+j*71+5); c[i,j]=(x0+(i+.5*(j%2)+random.uniform(.12,.88))*a,y0+(j+random.uniform(.15,.85))*b,random.uniform(-.06,.08))
    for y in range(y0,y1):
        for x in range(x0,x1):
            i,j=(x-x0)//a,(y-y0)//b; q=sorted((math.hypot((x-c[k][0])*.8,(y-c[k][1])*1.15),k) for k in ((i+u,j+v) for u in (-1,0,1) for v in (-1,0,1)) if k in c); d=q[1][0]-q[0][0]; X,Y,z=c[q[0][1]]
            f.px(x,y,ramp(ks,.26+z-.012*((X-x)+(Y-y))*1.0+(.34 if d<1.5 else .12 if d<3 else 0)+.03*math.sin(x*.5+y*.7)+r(.035)))
def arcopta(f,cx,YM,ks,w=25,h=98,num=''):                       # puerta de tablas en arco con marco grueso de estuco
    y0=YM-h
    def D_(x,y,m): e=(x-cx)/(w+m); return abs(e)<=1 and y>=y0-m+(w+m)*.92*(1-math.sqrt(1-e*e))
    for y in range(y0-12,YM):
        for x in range(cx-w-11,cx+w+12):
            if D_(x,y,0):
                e=x-cx+w; n=e//7; t=.22+.07*math.sin(n*2.7)+.05*math.sin(y*.23+n*5+math.sin(y*.07+n))+(.34 if e%7==0 else -.08 if e%7==1 else 0)+r(.04)
                yy=y-y0; z=[24<yy<33,53<yy<62,yy>h-12]; dg=(abs((yy-33)-(e)*20/(2*w))<4 and 33<=yy<=53) or (abs((yy-62)-(2*w-e)*24/(2*w))<4 and 62<=yy<=h-12)
                if any(z): t=.08+.03*((yy)%9)+.04*math.sin(x*.3+yy)+r(.03)
                elif dg: t=.12+.05*math.sin(x*.4)+r(.03)
                f.px(x,y,ramp(ks,t)); (not D_(x,y-4,0) or not D_(x-3,y,0)) and f.mul(x,y,.62)
                if yy in(33,62) or yy==h-13: f.mul(x,y,.7)
            elif D_(x,y,9): f.px(x,y,ramp(CR,.10+.22*(x-cx+w+9)/(2*w+18)+(.26 if D_(x,y,1) else 0)+(.10 if not D_(x,y,8) else 0)+r(.05)))
            elif D_(x-2,y-3,9): f.mul(x,y,.72)
    f.G(cx+w-12,y0+50,cx+w-3,y0+56,ORO,.3,.3,.2); mancha(f,cx+w-8,y0+60,2.4,3,lambda a:1,ORO,a=.4); [f.G(cx-w,y0+q,cx-w+11,y0+q+2,NEG,.2,.4,.2) for q in (28,57)]
    if num: mancha(f,cx+w+20,y0+34,9,8,lambda a:1+.05*math.cos(4*a),CR,a=.08); f.txt(num,cx+w+20-f.ancho(num,L3)//2,y0+31,'6e4014',None,L3)
def fronda(f,x0,x1,y0,lim,n,ks,fl,cada=11):                     # enredadera que cuelga: hojas y racimos de flores
    C=sorted(((random.uniform(x0,x1),random.random()) for _ in range(n)),key=lambda q:q[1])
    for i,(x,v) in enumerate(C):
        L=lim(x); y=y0+(L-y0)*v**.8; k=max(0,min(2,round(1.0+1.3*v-.6+math.sin(x*.05)*.5))); s=ks[k:]
        for q in range(4): hoja(f,x+random.gauss(0,5),y+random.gauss(0,4),random.uniform(.3,2.8),random.uniform(6,9),random.uniform(2,2.9),s if len(s)>3 else ks[2:],0,1)
        if i%cada==0:
            z=fl[int((x/70+math.sin(y*.1))%len(fl))]
            for q in range(13): X,Y=x+random.gauss(0,7),y+2+random.gauss(0,4.4); mancha(f,X,Y,2.7,2.4,lambda a,s=q:.75+.35*abs(math.sin(a*1.5+s)),z,a=.16,k=.42)
    for x in range(int(x0),int(x1)): L=int(lim(x)); [f.mul(x,L+q+5,.70+.03*q) for q in range(9)]
def tierra(f,den_):
    for (x,y) in den_: f.px(x,y,ramp(TIE,.34+.08*math.sin(x*.13+y*.21)+.05*math.sin(x*.4-y*.3)+r(.13)))
    L=list(den_); 
    for x,y in random.sample(L,len(L)//60):
        if math.sin(x*.045+1.3)*math.sin(y*.052)+.4*math.sin(x*.11-y*.09)>.35: hoja(f,x,y,random.uniform(0,6.28),random.uniform(3,5),1.4,random.choice((DUR[2:],ORO[2:],NAJ[2:])),0,0)
    for x,y in random.sample(L,len(L)//140): mancha(f,x,y,random.uniform(1.2,2.4),random.uniform(1,1.8),lambda a:1,TIE[:4],a=.12)
def mata(f,cx,cy,R0,ks,fl=None,n=70):                           # arbusto redondo de hoja menuda
    [f.mul(x,y,.7) for x in range(int(cx-R0),int(cx+R0*1.2)) for y in range(int(cy),int(cy+R0*.7)) if ((x-cx)/R0)**2+((y-cy-R0*.2)/(R0*.45))**2<1]
    for q in range(n):
        v=q/n; a=random.uniform(0,6.28); d=R0*math.sqrt(random.random())*(1-.35*v); x,y=cx+math.cos(a)*d,cy+math.sin(a)*d*.72-R0*.35*v; k=max(0,min(2,round(1.6-1.5*v+(x-cx)/R0*.6+(y-cy)/R0*.6))); hoja(f,x,y,-1.57+math.cos(a)*1.0+random.uniform(-.4,.4),random.uniform(6,9),1.9,ks[k:],0,0)
    if fl:
        for q in range(6): a=q*2.4; mancha(f,cx+math.cos(a)*R0*.55,cy-R0*.2+math.sin(a)*R0*.4,3.4,3,lambda b:.85+.2*math.sin(b*5),fl,a=.14)
def gnomo(ks_g,ks_c,seed=3,lado=1):                             # gnomo de jardin de yeso pintado
    f=Fa(34,50,seed); by=45; X=lambda e:17+lado*e; suelo(f,7,27,by-1,4,125)
    mancha(f,X(-4),by-4,5.5,3.6,lambda a:1,NEG,a=.2); mancha(f,X(5),by-3,6,3.6,lambda a:1,NEG,a=.16); mancha(f,X(-3),by-10,5.4,6,lambda a:1,RC,a=.2); mancha(f,X(4),by-9,5.4,5.6,lambda a:1,RC,a=.14)
    mancha(f,17,by-19,9.4,9.6,lambda a:1+.03*math.cos(3*a),ks_c,a=.18,k=.44); f.R(9,by-15,25,by-14,NOG[4]); f.R(15,by-16,19,by-13,ORO[1])
    mancha(f,X(1),by-28,6.2,5.6,lambda a:1,['ffe0c4','f4bc94','d8906a','a86244'],a=.12)
    for y in range(by-28,by-15): w=6.4*math.sin(min(1,(by-15-y)/11)*1.57)**.6; [f.px(round(X(1)+e),y,ramp(BLA,.05+.16*(e+w)/(2*w+.1)+.12*abs(math.sin(e*1.1+y*.4)))) for e in range(-7,8) if abs(e)<=w]
    for y in range(by-44,by-29): t=(y-by+44)/15; w=.8+7.6*t**.85; [f.px(round(X(1)+lado*-3.4*(1-t)**1.5+e),y,ramp(ks_g,.10+.34*(e+w)/(2*w)+.10*math.sin(y*.7+e*.2)+r(.03))) for e in range(-9,10) if abs(e)<=w]
    [f.px(x,by-29,ks_g[3]) for x in range(9,26)]; mancha(f,X(3.4),by-27,2.2,1.9,lambda a:1,['ffc8a4','e88a68','b85c40'],a=.1); [f.px(round(X(q)),by-30+2,NEG[4]) for q in (0,6)]
    mancha(f,X(-9),by-20,3.4,5.4,lambda a:1,ks_c,a=.1); mancha(f,X(-9),by-14,2.6,2.4,lambda a:1,['ffe0c4','f4bc94','d8906a','a86244'],a=.1); tallo(f,X(-10),by-30,X(-10),by-2,NOG[1:],0,2); mancha(f,X(-9.5),by-31,3.4,2.6,lambda a:1+.1*math.sin(a*4),MET,a=.2)
    return f,by,(9,25,8)
def banca_color(seed=4):                                        # banca de listones, cada uno de un color
    f=Fa(116,52,seed); by=46; suelo(f,7,108,by-1,5,125); C=[['8cd0ff','3c94e0','1c64b0','0e3c74'],['ffc0b4','e08474','b05448','74302a'],['e8a878','b06a40','804424','502610'],['8ad098','3c8c54','1e6038','0e3c22'],['fff0a0','f0cc3c','c89a18','886408']]
    for x in (12,96): f.G(x,24,x+7,by-1,['e8dcc8','c8b898','a08c6c','70604a'],.15,.4,.2)
    f.G(10,26,105,31,['e8dcc8','c8b898','a08c6c','70604a'],.2,.15,.4)
    for q,ks in enumerate(C):
        for j in range(6):
            y=4+q*5+j; dx=round((4-q)*1.6)
            for x in range(7+dx,102+dx): j<6 and f.px(x,y,ramp(ks,(.04,.10,.16,.22,.60,.86)[j]+.06*math.sin(x*.21+q*3+math.sin(x*.05))+(.18 if (x*7+q*31)%43<2 and j<4 else 0)+r(.04)))
    return f,by,(8,107,14)
def lengua(seed=5,n=13,W=78):                                   # lengua de suegra: hojas de punta con borde amarillo
    f=Fa(W,76,seed); by=70; suelo(f,12,W-13,by-1,5,120); V=[(random.uniform(16,W-17),random.uniform(-9,2),random.uniform(30,56)) for _ in range(n)]
    for x,dy,h in sorted(V,key=lambda q:q[1]):
        inc=random.uniform(-.14,.14)+(x-W/2)*.006
        for q in range(int(h)): t=q/h; w=3.6*(1-t**2.4)*(.72+.28*math.sin(t*3)); cx=x+inc*q+1.6*math.sin(t*4+x); [f.px(round(cx+e),round(by-3+dy-q),'f4e08c' if abs(e)>w-1 else ramp(HOJA,.40+.10*e/4+.20*(math.sin(q*.9+e*.5)>.35)+r(.06))) for e in range(-4,5) if abs(e)<=w]
    return f,by,(14,W-15,12)
def rosal(ks,seed=6):
    f=Fa(54,64,seed); by=58; suelo(f,14,40,by-1,4,120)
    for q in range(5): a=math.radians(-150+q*30); tallo(f,27,by-1,27+math.cos(a)*18,by-8+math.sin(a)*32,OLI[2:],3)
    for q in range(74): v=q/74; a=random.uniform(math.pi,2*math.pi); d=random.uniform(6,26); x,y=27+math.cos(a)*d*.8,by-12+math.sin(a)*d*1.25; hoja(f,x,y,random.uniform(-2.8,-.3),random.uniform(6,9),2.6,HOJA[1+(x>30):],0,1)
    for dx,dy in ((-13,-30),(4,-42),(15,-26),(-2,-22)):
        mancha(f,27+dx,by+dy,5.4,4.8,lambda a:.9+.12*math.sin(a*5),ks,a=.14); mancha(f,27+dx,by+dy-1,2.6,2.2,lambda a:.9+.15*math.sin(a*3),ks[1:],a=.4,k=.5)
    return f,by,(18,36,8)
def plumbago(w=112,h=92,seed=7):                                # seto alto de flor celeste
    f=Fa(w,h,seed); by=h-6; suelo(f,8,w-9,by-1,7,130)
    for q in range(230):
        v=q/230; x=random.uniform(10,w-10); top=12+7*math.sin(x*.08+seed)+4*math.sin(x*.21); y=by-5-(by-5-top)*v+random.gauss(0,3); y=max(top,y); k=max(0,min(2,round(1.9-1.5*v+(x-w/2)/w*1.3))); [hoja(f,x+random.gauss(0,4),y+random.gauss(0,3),random.uniform(0,6.28),random.uniform(6,9),2.4,HOJA[k:],0,1) for _ in range(3)]
        if q%7==3:
            for z in range(9): mancha(f,x+random.gauss(0,5),y+random.gauss(0,3.6),2.2,2,lambda a:.8+.3*abs(math.sin(a*2.5)),LAV,a=.08,k=.4)
    return f,by,(10,w-11,30)
def arco_bienv(seed=3):                                         # arco de fierro verde con las letras blancas
    f=Fa(150,120,seed); by=114; cx=75
    for a in range(1800,3601,5): t=math.radians(a/10); [f.px(round(cx+(R_)*math.cos(t)),round(52+R_*.62*math.sin(t)),TUR[k]) for R_,k in ((66,0),(65,1),(64,2),(48,1),(47,2))]
    for s in (-1,1):
        for q in (66,48): f.G(cx+s*q-1,52,cx+s*q+1,by-1,TUR,.1,.6,.2)
        [tallo(f,cx+s*48,y,cx+s*66,y-9 if q%2 else y+9,TUR[1:],0) for q,y in enumerate(range(62,by-8,11))]; suelo(f,cx+s*57-12,cx+s*57+12,by-1,3,120)
        for y in range(34,by-4,3): hoja(f,cx+s*(57+9*math.sin(y*.3)),y,random.uniform(0,6.28),random.uniform(6,9),2.5,HOJA[y//3%3:],0,1); y%4==0 and mancha(f,cx+s*(57+8*math.cos(y*.3)),y,2.8,2.5,lambda a:.8+.3*abs(math.sin(a*2)),DUR,a=.1)
    T='BIENVENIDOS'
    for i,c in enumerate(T):                                    # letras blancas grandes, de pie, siguiendo el arco
        a=math.radians(180+8+i*164/(len(T)-1)); x,y=cx+66*math.cos(a),50+66*.62*math.sin(a)+(4 if i in(0,10) else 0); w=f.ancho(c); g=Fa(w+4,18,1); g.txt(c,1,4,['ffffff','ffffff'],None); M=[(k,j) for j in range(18) for k in range(w+4) if g.P[k,j][3]>90]; y0=min(j for _,j in M); x0=min(k for k,_ in M); ww=max(k for k,_ in M)-x0+1; hh=max(j for _,j in M)-y0+1
        Z={(round(x-ww*.8+(k-x0)*1.6+q),round(y-hh*.8+(j-y0)*1.6+z)) for k,j in M for q in (0,1) for z in (0,1)}
        for X,Y in Z: [f.px(X+q,Y+z,'20463e') for q in (-1,0,1,2) for z in (-1,0,1,2)]
        for X,Y in Z: f.px(X,Y,'ffffff' if (X,Y+1) in Z else 'c8d8e0')
    return f,by,None
def tinaja(f,cx,cy,ks,flor=1):
    pass
def pileta(f,B):                                                # piscina de rinon con borde celeste
    def g(x,y): return sum(a*a/((x-u)**2+((y-v)*1.18)**2+1) for u,v,a in B)
    X0,X1,Y0,Y1=min(u-a*1.5 for u,v,a in B),max(u+a*1.5 for u,v,a in B),min(v-a*1.4 for u,v,a in B),max(v+a*1.4 for u,v,a in B); P_=[]
    for y in range(int(Y0),int(Y1)):
        for x in range(int(X0),int(X1)):
            z=g(x,y)
            if z>1.32:
                P_.append((x,y)); p=g(x,y-10)>1.32; w=math.sin(x/9+2*math.sin(y/11))+math.sin(y/5+x/17+1.5*math.sin(x/23)); s=math.sin(x/31-y/19+1.4*math.sin(y/27))
                f.px(x,y,ramp(AG,.42+.16*(y-Y0)/(Y1-Y0)+(.12 if s>.45 else 0)+(-.30 if w>1.5 else -.12 if w>1.1 else .05 if w<-1.3 else 0)+r(.02)) if p else ramp(['d4f6ff','8cd0ec','58a8d4'],.25+.35*((x//8+y//5)%2)+r(.05)))
                if p and g(x,y-13)<=1.32: f.px(x,y,AG[0] if (x//3)%3 else AG[1])
            elif z>1.02: f.px(x,y,ramp(['d8f0ff','a4d4f4','74b0e0','4c86b8'],.10+.35*(1.32-z)/.30*.8+(.30 if z>1.28 else -.08 if z>1.24 else 0)+.0016*(x-X0)+r(.03)))
            elif g(x-3,y-5)>1.02: f.mul(x,y,.70)
    f.G(int(B[0][0]+14),int(B[0][1]-B[0][2]*.98),int(B[0][0]+30),int(B[0][1]-B[0][2]*.98)+8,MET,.2,.3,.3); return g
def toldo(f,x0,x1,y0,YB):                                       # pergola de lona crema con cortinas y mesa al fondo
    m=(x0+x1)//2; h=(x1-x0)//2
    for y in range(y0+30,YB): [f.px(x,y,ramp(CR,.34+.20*abs(math.sin(x*.21+.6*math.sin(y*.05)))+.22*(y-y0-30)/(YB-y0)+r(.03))) for x in range(x0+6,x1-5)]
    oscuro(f,x0+6,x1-6,y0+40,22,.6)
    for x in range(x0-4,x1+5):                                  # techo de cuatro aguas con sobretecho
        u=(x-m)/(h+4); yt=y0+14+22*abs(u)**1.15+0*u
        for y in range(round(yt),y0+42): f.px(x,y,ramp(['fffdf4','f2ead4','ddd0b0','b8a680','8c7a58'],.12+.20*(u+1)/2+.10*(y-yt)/28+(.12 if abs(abs(u)-.52-(y-y0-20)*.006)<.02 else 0)+.03*math.sin(x*.4+y*.2)+r(.03)))
        [f.px(x,y0+42+j,ramp(CR,.12+.10*j+.10*(u+1)+(.3 if j==0 else 0))) for j in range(round(6+2.4*abs(math.sin((x-x0)*.18))))]
    for x in range(m-22,m+23):
        u=(x-m)/22; yt=y0+4+9*abs(u)**1.3; [f.px(x,y,ramp(['fffdf4','f2ead4','ddd0b0','b8a680','8c7a58'],.06+.22*(u+1)/2+.05*(y-yt)+(.3 if y>y0+18 else 0))) for y in range(round(yt),y0+21)]
    mancha(f,m,y0+4,3,3,lambda a:1,CR,a=.1)
    for x,s in ((x0,1),(x1-3,-1)):
        f.G(x,y0+44,x+3,YB+14,NEG,.1,.5,.2)
        for y in range(y0+48,YB+6):                             # cortina recogida
            t=(y-y0-48)/(YB-y0-42); w=17-9*math.sin(min(1,t/.6)*1.57)**2 if t<.6 else 8+7*((t-.6)/.4)**.7; [f.px(x+s*(4+i)+(0 if s>0 else 0),y,ramp(['fffdf4','f2ead4','ddd0b0','b8a680','8c7a58'],.08+.44*abs(math.sin(i*.8+t*1.5))+(.08 if s<0 else 0)+r(.03))) for i in range(int(w))]
        [f.mul(x+q,YB+14,.6) for q in range(-2,7)]
def jardin():
    W,H,YM=832,592,150; random.seed(39); S=Salon('hostal_nana','Hostal La Ñaña',W,H); f=Fa(W,H,39); CX=300
    # --- suelo: baldosa de greda en el camino, tierra en los jardines y cemento junto a la piscina
    izq=lambda y:CX-30+10*math.sin((y-150)*.016)+0; der=lambda y:CX+30+10*math.sin((y-150)*.016)
    def camino(x,y): return izq(y)<=x<=der(y) or (YM<=y<=YM+52+4*math.sin(x*.05) and 200<x<560) or (250<=y-10*math.sin(x*.03)<=300 and CX<x<560)
    cem=lambda x,y: x>=540+12*math.sin(y*.03)
    tie=set(); W0=[]
    for y in range(YM,H):
        for x in range(8,W-8):
            if cem(x,y): f.px(x,y,ramp(['f2e6d2','ddcbb0','c2ab8c','9c8466','725c44'],.24+.05*math.sin(x*.03+y*.05)+.06*math.sin(x*.11-y*.07)+r(.09)+(.22 if (x*13+y*29)%197<2 else 0)))
            elif camino(x,y): u,v=(x)//22,(y)//18; a,b=x%22,y%18; h_=(u*73+v*151+u*v*17)%23/23; f.px(x,y,ramp(TJ,.16+.16*h_+.05*math.sin(x*.08+y*.1)+(.34 if a==0 or b==0 else -.08 if a==1 or b==1 else 0)+r(.035)))
            else: tie.add((x,y))
    tierra(f,tie)
    B=[]                                                        # tejuelas grises de canto que bordean el camino
    for y in range(YM+4,H-14,2):
        for x in range(10,W-10):
            if (x,y) in tie and any((x+a,y+b) not in tie and 9<x+a<W-9 and YM<=y+b<H for a,b in ((1,0),(-1,0),(0,2),(0,-2))): B.append((x,y))
    us=[]
    for x,y in B:
        if all(abs(x-a)+abs(y-b)*1.1>9 for a,b in us[-60:]): us.append((x,y))
    for x,y in sorted(us,key=lambda q:q[1]): mancha(f,x,y-2,4.6,6,lambda a:1-.10*(math.sin(a)>.4),GRT,a=.18,k=.42); f.mul(x,y+5,.6)
    # --- muro de estuco, puertas y enredadera
    piedra(f,8,540,0,YM); f.R(538,8,543,YM,EST[4])
    for y in range(0,YM): [f.px(x,y,ramp(['cfe0c8','a4bca0','7e9a7e','587458','385038'],.30+.05*math.sin(y*.2+x*.05)+(.26 if (x-544)%46<3 else 0)+(.22 if y%31<2 else 0)+.10*math.sin((x-544)%46*.14)*math.sin(y%31*.2)+r(.05))) for x in range(544,W-8)]
    arcopta(f,CX,YM,OLI,26,100); arcopta(f,452,YM,ROB,23,94,'1')
    for y in range(YM-78,YM-34):                                # ventanita en arco con reja
        for x in range(362,391):
            e=(x-376.5)/14.5; ok=y>=YM-78+13*(1-math.sqrt(max(0,1-e*e))); ok and f.px(x,y,ramp(['ffe8a8','f0c060','a87030','5c3a1c'],.2+.4*(y-YM+78)/44+.15*math.sin(x*.4)) if abs(e)<.86 and y<YM-37 and y>YM-74+11*(1-math.sqrt(max(0,1-(e/.86)**2 if abs(e)<.86 else 0))) else CR[1+(e>0)])
    [f.R(x,YM-74,x,YM-38,NEG[1]) for x in (368,374,380,386)]; f.R(365,YM-58,388,YM-57,NEG[1]); [f.px(round(376+q*6+(2+a/120)*math.cos(math.radians(a))),round(YM-49+(2+a/120)*math.sin(math.radians(a))),NEG[0]) for q in (-1,1) for a in range(0,420,12)]; f.G(359,YM-36,394,YM-32,CR,.1,.2,.4)
    for x0_ in (60,150,238,520): tallo(f,x0_,YM-1,x0_+random.uniform(-16,16),40,NOG[1:],8,3); tallo(f,x0_+3,YM-1,x0_+random.uniform(-30,30),50,NOG,-7,2)
    lim=lambda x:46+15*math.sin(x*.021+.6)+7*math.sin(x*.07)+(38*max(0,1-abs(x-110)/95))+(30*max(0,1-abs(x-212)/34))+(34*max(0,1-abs(x-522)/36))-(16*max(0,1-abs(x-CX)/46))-(12*max(0,1-abs(x-452)/40))
    fronda(f,10,545,2,lim,620,HOJA,[ENC,DUR,BUG,ENC,DUR],7)
    # --- piscina, alfombra y toldos
    for q,(a,b) in enumerate(((556,686),(692,822))):
        toldo(f,a,b,18,YM); m=(a+b)//2; f.G(m-34,YM-34,m+34,YM-29,CR,.05,.2,.2); [f.R(m+s,YM-29,m+s+1,YM-6,NEG[1]) for s in (-32,31)]; [(mancha(f,m+s,YM-32,9,11,lambda a:1,['ffffff','dfe6ea','a8b4bc'],a=.1) if 0 else [f.px(round(m+s+9*math.cos(math.radians(a_))),round(YM-20+13*math.sin(math.radians(a_))),BLA[0]) for a_ in range(0,360,7)],[linea(f,m+s-8+z*4,YM-26,m+s-6+z*3,YM-10,BLA[1]) for z in range(5)]) for s in (-18,18)]; mancha(f,m-6,YM-37,6,3.4,lambda a:1,NAJ,a=.1); f.G(m+8,YM-44,m+12,YM-35,AZU,.1,.4,.2)
    for y in range(YM,YM+30): [f.px(x,y,ramp(['f4f0e8','dcd6ca','beb6a8','968e80'],.22+(.30 if y>YM+25 else 0)+(.22 if x%52==0 else 0)+.05*math.sin(x*.06+y*.2)+r(.05))) for x in range(545,W-8)]
    [f.mul(x,YM+30+j,.6+.07*j) for x in range(545,W-8) for j in range(6)]
    for y in range(YM+52,YM+128):                               # alfombra naranja con flores blancas
        for x in range(584,812):
            if min(x-584,811-x,y-YM-52,YM+127-y)+1.4*math.sin(x*.4+y*.3)<0: continue
            t=.18+r(.06); k=ramp(DUR[1:],t+.18*((x+y)%4==0))
            for u,v,R_ in ((612,224,17),(664,252,19),(716,222,18),(770,250,19),(640,284,12),(742,286,12),(800,214,12),(690,206,10)):
                d=math.hypot(x-u,(y-v)*1.25); a=math.atan2((y-v)*1.25,x-u); 
                if d<R_*(.70+.30*abs(math.cos(a*2.5))): k=ramp(['ffffff','fff0dc','f4d8b4'],.1+.5*d/R_+r(.08)) if d>R_*.28 else ramp(ORO,.35+r(.1))
            f.px(x,y,k)
    pileta(f,((712,432,62),(652,496,46),(764,470,30)))
    for a in range(0,1500,3): t=math.radians(a); R_=13+a/190; X,Y=round(572+R_*math.cos(t)),round(540+R_*.55*math.sin(t)); f.px(X,Y,(TUR[0] if a<700 else BLA[0])); f.px(X,Y+1,TUR[2] if a<700 else BLA[3])
    for q in ((40,214,17,HOJA,None),(96,250,16,CLAR,RC),(166,232,15,HOJA,BUG),(34,344,19,CLAR,None),(120,372,17,HOJA,ORO),(214,330,16,CLAR,None),(208,430,18,HOJA,LAV),(28,440,15,CLAR,BUG),(388,226,14,CLAR,None),(500,226,14,HOJA,RC),(360,350,16,HOJA,None),(372,470,18,CLAR,ORO),(360,556,15,HOJA,BUG),(24,556,16,HOJA,None),(150,262,19,CLAR,DUR),(224,262,15,HOJA,None),(76,300,16,CLAR,LAV),(180,392,17,CLAR,BUG),(74,410,18,HOJA,RC),(140,446,19,CLAR,None),(232,496,17,HOJA,ORO),(338,392,13,CLAR,RC),(388,430,14,HOJA,None),(398,520,18,HOJA,None),(230,560,17,CLAR,RC),(330,506,13,CLAR,LAV)): mata(f,*q)
    for y in range(H-104,H-18):                                 # descanso de baldosa bajo la banca de colores
        for x in range(56,200):
            if min(x-56,199-x,y-H+104)+1.6*math.sin(x*.3+y*.2)>0: a,b=x%22,y%18; f.px(x,y,ramp(TJ,.20+.16*((x//22*73+y//18*151)%23/23)+(.34 if a==0 or b==0 else 0)+r(.035)))
    oscuro(f,8,543,YM,10,.55); bordes(f,CR,0,16,OLI[2]); portal(f,CX,ROB); S.fondo(f)
    P={'arbolito':arbol_fino(4,CLAR,118,DUR,120),'arbolito2':arbol_fino(8,HOJA,110,BUG,120),'arco':arco_bienv(),'banca':banca_color(),'gnomo1':gnomo(['ffa8dc','f048a8','c02080','801054'],['fff0a0','f8cc30','cc9414','885c0c']),'gnomo2':gnomo(['8cd0ff','3c94e0','1c64b0','0e3c74'],['b8f0a0','5cb848','348428','1c5418'],6,-1),'lengua':lengua(),'lengua2':lengua(9,9,60),'rosal':rosal(['fff0e4','ffd0b8','f0a088','c8705c']),'rosal2':rosal(['ffc0dc','f070a8','c83878','841c4c'],11),'seto':plumbago(),'seto2':plumbago(96,86,12),'palma':palmera(9,150,190),'reposera':reposera2(),'cactus_verde':agave(VER,5,18,24),'maceton':monstera(8,.8,HOJA,['f0a888','cc7050','a04c34','6c2c1c'])}
    for k,t in P.items(): S.pieza(k,t)
    for q in (('lengua',34,YM+66),('lengua2',112,YM+58),('lengua2',182,YM+52),('gnomo1',226,408),('rosal',150,322),('rosal2',52,322),('arbolito',60,470),('arbolito2',-14,300),('rosal',416,400),('gnomo2',398,470) if 0 else ('gnomo2',340,436),('rosal2',428,564),('banca',70,H-46),('maceton',12,H-66),('seto',446,370),('seto2',452,446),('seto',440,524),('reposera',602,YM+122),('reposera',678,YM+122),('reposera',754,YM+122),('palma',-40,H-150) if 0 else ('palma',664,H-22),('cactus_verde',556,336),('arco',CX-75,H-70)): S.pon(*q)
    S.muro(0,0,W,YM+4); S.muro(544,0,W,YM+30); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,CX-28,H); S.muro(CX+28,H-18,W,H); S.muro(646,368,786,506); S.muro(596,452,700,552); S.ent=(CX,H-40); S.sal=(CX-26,H-14,CX+26,H)
    S.punto('piscina',610,400,'El agua está tibia. Un cartel dice: solo pasajeros, y sin bombitas.','Mirar',34); S.punto('gnomo',243,428,'El gnomo te mira fijo. Dicen que de noche riega las plantas.','Mirar',26); S.punto('banca',128,H-34,'La banca de colores. Cada liston lo pintó un nieto distinto.'.replace('liston','listón'),'Mirar',30)
    S.escalera(CX,YM+12,'hostal_nana_casa','Entrar a la casa',(CX,YM+36),24,'casa','puerta'); S.escalera(452,YM+12,'hostal_nana_pieza','Entrar a la pieza',(452,YM+36),24,'pieza','puerta'); S.guarda(Q+'39_hostal_nana.png')
def ventana_nana(f,x0,x1,y0,y1,YM,ks=BU):                       # ventana blanca con visillo encandilado y cortinas rectas de barra negra
    f.G(x0-5,y0-5,x1+5,y1+5,BLA,.06,.14,.22)
    for y in range(y0,y1+1): [f.px(x,y,ramp(['ffffff','f8fcff','e4eef4','c4d4de'],.04+.34*abs(math.sin(x*.30+.5*math.sin(y*.06)))*(.4+.6*(y-y0)/(y1-y0))+.16*(y-y0)/(y1-y0)+r(.02))) for x in range(x0,x1+1)]
    f.R((x0+x1)//2,y0,(x0+x1)//2+1,y1,'dfe8ee'); f.R(x0,y0+(y1-y0)//2,x1,y0+(y1-y0)//2,'e8f0f4'); f.G(x0-9,y1+6,x1+9,y1+10,BLA,.05,.2,.4); oscuro(f,x0-7,x1+7,y1+11,4,.75)
    for s_ in (-1,1):
        bx=x0-14 if s_<0 else x1+14
        for y in range(y0-10,y1+16):
            t=(y-y0+10)/(y1-y0+26); w=21+3*math.sin(t*2.2)+2.5*t
            for i in range(int(w)): x=bx+(i if s_<0 else -i); f.px(x,y,ramp(ks,.12+.46*abs(math.sin(i*.56+.35*math.sin(t*4)))**1.2+.10*t+(.08 if s_>0 else 0)+(.25 if y>y1+13 else 0)+r(.03)))
            f.mul(bx+(int(w) if s_<0 else -int(w)),y,.80)
        for q in range(4): X=bx+(3+q*5)*(1 if s_<0 else -1); [f.px(round(X+2.4*math.cos(math.radians(a))),round(y0-12+2.4*math.sin(math.radians(a))),MET[1]) for a in range(0,360,30)]
    f.R(x0-20,y0-13,x1+20,y0-12,NEG[2]); f.R(x0-20,y0-13,x1+20,y0-13,NEG[0]); [mancha(f,x,y0-13,3.4,3.4,lambda a:1+.2*math.cos(4*a),NEG,a=.1) for x in (x0-22,x1+22)]
def muro_blanco(f,W,YM,x0=8,x1=None,ks=CR):
    x1=x1 or W-9
    for y in range(8,YM): [f.px(x,y,ramp(['fffefa','f8f4ea','ece4d4','d4c8b4','b0a28c'],.08+.18*(y-8)/(YM-8)+.08*(x-x0)/(x1-x0)+.03*math.sin(x*.2+y*.17)*math.sin(x*.07-y*.12)+r(.025))) for x in range(x0,x1+1)]
    for x in range(x0,x1+1): [f.px(x,8+j,ramp(CR,.02+.10*j+(.25 if j==5 else 0))) for j in range(6)]; [f.px(x,YM-10+j,ramp(ROB,.08+.07*j+(.25 if j==2 else 0)+.05*math.sin(x*.21)+r(.03))) for j in range(10)]
    [f.px(x,y,ramp(CR,.62-.05*y+r(.02))) for x in range(0,W) for y in range(8)]; oscuro(f,x0,x1,14,9,.80); oscuro(f,x0,x1,YM,9,.58)
def palmeta(f,x0,x1,y0,y1,ks,t=26,j=.40):                       # ceramica jaspeada
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            u,v=(x-x0)//t,(y-y0)//t; a,b=(x-x0)%t,(y-y0)%t; h=(u*73+v*151+u*v*17)%23/23; f.px(x,y,ramp(ks,.22+.20*(h-.5)+.09*math.sin(x*.10+h*9+1.6*math.sin(y*.07+h*5))+.05*math.sin(y*.23-x*.13)+(j if a==0 or b==0 else -.10 if a==1 or b==1 else 0)+r(.04)))
def orquidea(f,x0,y0,w=24,h=40):                                # lamina botanica con marco oscuro
    cuadro(f,x0,y0,x0+w,y0+h,lambda x,y:f.px(x,y,ramp(['fff6d8','f4e2b0','dcc080'],.12+.3*(y-y0)/h+r(.04))),NOG); tallo(f,x0+w//2,y0+h-3,x0+w//2+3,y0+8,OLI[2:],5)
    [hoja(f,x0+w//2-1,y0+h-5,math.radians(q),13,2.2,OLI[1:]) for q in (-150,-115,-60,-30)]; [mancha(f,x0+w//2+a,y0+b,3,2.6,lambda q:.8+.3*abs(math.sin(q*2.5)),k,a=.1) for a,b,k in ((3,8,ROSA),(-3,13,ROSA),(6,16,LAV),(-1,20,ROSA))]
def quilt(w,h,alm,seed):                                        # cama rosada acolchada con piecera gris en franjas
    v=plantas.BLA; plantas.BLA=ROSA
    try: t=cama2(w,h,ROSA,None,alm,ROB,GRIS,seed)
    finally: plantas.BLA=v
    f,by,c=t; x0,x1=8,w+8
    for y in range(60,by-6):                                    # acolchado en rombos chicos
        for x in range(x0,x1+1):
            if f.P[x,y][3]>200: (x+y)%9==0 and f.mul(x,y,.90); (x-y)%9==0 and f.mul(x,y,.90)
    a0,a1=84,by-20
    for y in range(a0,a1):
        for x in range(x0-3,x1+4):
            d=max(0,abs(x-(x0+x1)/2)-(w/2-7)); yy=y+d*.35
            if yy<a1-1 and yy>=a0: q=(yy-a0)%7; f.px(x,y,ramp(GRIS,.14+.16*(x-x0)/w+(.05,.0,.04,.10,.18,.30,.46)[int(q)]+.04*math.sin(x*.3+int((yy-a0)//7)*2)+.035*d+r(.03)))
    [f.mul(x,a1+j,.72+.09*j) for x in range(x0,x1+1) for j in range(3)]
    for x in range(x0,x1+1,2): f.px(x,by-4,ROSA[1]); f.px(x+(x//2%2),by-3,ROSA[2])   # flecos
    return f,by,c
def mesa_vidrio(seed=4):                                        # mesita redonda de vidrio ahumado, patas negras con dorado y lampara
    f=Fa(56,82,seed); by=76; suelo(f,12,44,by-1,5,120)
    for x,y in ((14,by-6),(41,by-6),(20,by-1),(35,by-1)): f.G(x,y-24,x+3,y,NEG,.1,.5,.2); f.R(x,y-17,x+3,y-15,ORO[2]); f.R(x,y-5,x+3,y-3,ORO[2])
    mancha(f,28,50,24,10,lambda a:1,['a8c0c4','6c8488','40565c','26383e','141f24'],a=.24); [f.px(round(28+23.5*math.cos(math.radians(a))),round(50+9.6*math.sin(math.radians(a))),'d4e8ec' if a<200 else '8ca4a8') for a in range(0,360,2)]
    mancha(f,28,48,14,6,lambda a:.92+.10*abs(math.sin(a*6)),['ffffff','f4f0e8','dcd4c8','b4a898'],a=.05,k=.2)
    for y in range(26,48): w=1.6+3.4*(max(0,(y-40)/8))**1.5+(1.6 if y in(27,33) else 0); [f.px(round(28+e),y,ramp(MET,.10+.5*(e+w)/(2*w))) for e in range(-7,8) if abs(e)<=w]
    for y in range(4,27): w=8+(y-4)*.36; [f.px(round(28+e),y,ramp(['fffef4','fff4d0','fce0a0','e4b868'],.06+.36*(e+w)/(2*w)+(.25 if y>24 else 0)+r(.03))) for e in range(-18,19) if abs(e)<=w]
    return f,by,(12,44,14)
def pieza_nana():
    W,H,YM=512,400,132; random.seed(393); S=Salon('hostal_nana_pieza','Hostal La Ñaña: pieza 1',W,H); f=Fa(W,H,393)
    palmeta(f,8,W-9,YM,H-15,['f0e4d0','dccab0','c0a888','9c8264','6c5840'],30,.42); muro_blanco(f,W,YM); ventana_nana(f,70,128,34,98,YM)
    orquidea(f,166,42); f.G(170,94,186,103,LAV,.1,.2,.2); f.R(173,97,183,97,'c04a78'); f.R(173,100,180,100,'c04a78'); linea(f,170,94,178,88,NEG[2]); linea(f,186,94,178,88,NEG[2]); f.R(224,16,226,30,NOG[2]); f.R(219,20,231,22,NOG[2]); f.R(224,16,224,30,NOG[0])
    # puerta del bano abierta, con luz verdosa y ducha de vidrio
    f.G(200,36,250,YM-1,CR,.10,.18,.14)
    for y in range(41,YM):
        for x in range(205,246): f.px(x,y,ramp(['fbfff0','e4f4d0','bcdcac','8cb488'],.06+.26*(x-205)/40+.10*(y-41)/90+(.18 if (x-205)%10==0 or (y-41)%10==0 else 0)+r(.02)))
    for y in range(52,YM-10): [f.px(x,y,mez(f.P[x,y],(150,214,196,255),.42)) for x in range(222,243)]
    f.R(221,50,222,YM-10,MET[1]); f.R(221,50,244,51,MET[1]); f.R(243,50,244,YM-10,MET[3]); [linea(f,226+q*7,70,232+q*7,58,'ffffff') for q in (0,1)]; f.R(212,60,213,72,MET[1]); mancha(f,212,58,4,2.4,lambda a:1,MET); f.G(206,YM-8,240,YM-1,RC,.3,.2,.3); [f.px(x,YM-1,RC[0]) for x in range(206,240,2)]
    [f.mul(200+q,y,.7+.06*q) for y in range(41,YM) for q in range(5,9)]
    # closet de madera miel bajo la escalera
    for y in range(18,YM):
        for x in range(262,W-9):
            lim=YM-6-(x-286)*.60 if x>286 else YM
            if y<lim: n=(x-262)//46; e=(x-262)%46; f.px(x,y,ramp(ROB,.20+.05*math.sin(n*2.1)+.06*math.sin(x*.5+2.2*math.sin(y*.035+n))+.03*math.sin(x*1.3+y*.05)+(.52 if e==0 else -.10 if e==1 else 0)+r(.03)))
            elif y<lim+7: f.px(x,y,ramp(BLA,.03+.07*(y-lim)+r(.02)))
            elif y<lim+10: f.mul(x,y,.80)
    f.R(262,16,W-9,18,ROB[4]); f.R(260,18,262,YM-1,ROB[4])
    for x,y in ((303,84),(349,62),(357,62),(403,40)): f.G(x,y,x+3,y+12,ROB,.55,.3,.2); f.R(x,y,x,y+12,ROB[0])
    f.G(270,54,278,62,TUR,.1,.4,.2)
    bajada(f,214,YM+186,['f6d8dc','d8909c','a04a60','68283a'],1.05); bordes(f,CR,0,16,ROB[2]); portal(f,W//2,ROB); S.fondo(f)
    P={'cama':quilt(124,136,2,5),'cama_chica':quilt(86,128,1,8),'velador':velador(ROB,4),'mesa':mesa_vidrio(),'maleta':maleta(),'pantuflas':pantuflas(),'cinta':cinta(9,['f0a888','cc7050','a04c34','6c2c1c','3c140c']),'monstera':monstera(8,.8,HOJA,['f8f8f4','dcdcd4','b0b0a8','7c7c74']),'silla':silla_tapiz(ROSA,'oeste',ROB[2:])}
    for k,t in P.items(): S.pieza(k,t)
    for q in (('cama',32,YM+130),('velador',178,YM+40),('mesa',284,YM+58),('cama_chica',352,YM+140),('maleta',454,YM+58) if 0 else ('maleta',24,YM+196),('pantuflas',182,YM+126),('monstera',404,YM+240),('cinta',14,YM+244),('silla',446,YM+196)): S.pon(*q)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-46); S.sal=(0,0,0,0)
    S.punto('closet',330,YM+18,'El clóset aprovecha el hueco de la escalera. Adentro huele a naftalina y a verano.','Mirar',26); S.punto('bano',225,YM+18,'El baño, con la ducha recién secada. Se nota que aquí mandan.','Mirar',24); S.punto('cama',238,YM+104,'La colcha la tejió la dueña. Pesa como tres frazadas.','Mirar',34)
    S.escalera(W//2,H-24,'hostal_nana','Salir al jardín',(W//2,H-52),26,'puerta','pieza'); S.guarda(Q+'39_hostal_nana_pieza.png')
def piso_bar(seed=4,lado=1):                                    # piso alto de tubo blanco con asiento rojo
    f=Fa(40,66,seed); by=60; suelo(f,8,32,by-1,4,115)
    for a,b in ((12,8),(28,32),(16,15),(24,25)): tallo(f,a,32,b,by-1,[BLA[0] if a<20 else BLA[2],BLA[3]],0,2)
    linea(f,11,46,29,46,BLA[2],1); mancha(f,20,29,12,5,lambda a:1,RC,a=.14)
    for a in range(180,361,3): t=math.radians(a); [f.px(round(20+lado*2+(11+q*.7)*math.cos(t)),round(16+(9+q*.7)*math.sin(t)),BLA[(0,1,3)[q]]) for q in range(3)]
    for x in (-11,11): [f.R(round(20+lado*2+x),16,round(21+lado*2+x),28,BLA[1 if x<0 else 3])]
    return f,by,(10,30,8)
def cubierta(w,h,seed=5):                                       # barra de la cocina: cubierta roja de canto redondo sobre mueble blanco
    f=Fa(w+8,h+44,seed); by=h+38; suelo(f,4,w+3,by-1,5,115)
    for y in range(h,by): [f.px(x,y,ramp(GCAS,.10+.18*(x-6)/w+.10*(y-h)/38+(.40 if (x-6)%(w//2)==0 else 0)+(.35 if y>by-6 else 0)+r(.02))) for x in range(6,w+2)]
    for y in range(2,h+4):
        for x in range(4,w+4):
            e=min(x-4,w+3-x,y-2); 
            if e<2 and min(x-4,w+3-x)+(y-2)<3: continue
            f.px(x,y,ramp(RC,.24+.05*math.sin(x*.05+y*.11)+(-.18 if e==1 else 0)+.14*(x-4)/w+(.34 if y>h else 0)+(.10 if y>h+2 else 0)+r(.03)))
    [f.mul(x,h+4+j,.62+.09*j) for x in range(6,w+2) for j in range(4)]
    return f,by,(4,w+3,h-6)
def cocina_roja(f,x0,x1,YM):                                    # cocina de muebles blancos, cubierta roja y azulejo con guarda de frutas
    def tirador(x,y,h=13): f.G(x,y,x+3,y+h,RC,.16,.3,.2); f.R(x+1,y+3,x+4,y+h-3,RC[4]); f.G(x-1,y,x+2,y+h,RC,.10,.4,.2) if 0 else None
    for y in range(52,YM-36):                                   # azulejos jaspeados
        for x in range(x0+44,x1+1): a,b=(x-x0)%24,(y-52)%20; f.px(x,y,ramp(['ffffff','eef4f8','d8e2ea','b4c2ce'],.12+.08*math.sin(x*.12+y*.2+(x-x0)//24)+(.42 if a==0 or b==0 else 0)+r(.03)))
    for x in range(x0+44,x1+1):
        for j in range(11): f.px(x,68+j,ramp(['fff8ea','f0e4cc','c8b898'],.10+(.6 if j in(0,10) else 0)+r(.05)))
    for q,x in enumerate(range(x0+52,x1-4,13)): mancha(f,x,73,3.6,3,lambda a:1,(CU,HOJA[1:],BU,ORO,HOJA[2:])[q%5],a=.16); mancha(f,x+4,75,2.2,2,lambda a:1,(BU,TJ,OLI,NAJ,CU)[q%5],a=.2); hoja(f,x-1,71,-1.0,4,1.4,HOJA[1:],0,0)
    # muebles altos con etiquetas
    n=0
    for x in range(x0+96,x1-20,50):
        xb=min(x+49,x1); f.G(x,12,xb,50,GCAS,.08,.14,.18); f.R(x,12,x,50,GCAS[0]); f.R(xb,12,xb,50,GCAS[3]); f.R(x,50,xb,50,GCAS[4]); t=('TAZAS','PLATOS','VASOS','MAS')[n%4]; a=f.ancho(t,L3); f.R(x+25-a//2-3,22,x+25+a//2+3,32,'fffef8'); f.txt(t,x+25-a//2,25,'2e7a50',None,L3); tirador(x+(6 if n%2 else 41),30,15); n+=1
    oscuro(f,x0+96,x1,51,7,.62)
    # campana, colgadores y especiero
    f.G(x0+44,24,x0+94,30,GCAS,.05,.2,.2); [f.R(x0+44-q//3,30+q,x0+94+0*q,30+q,ramp(GCAS,.10+.05*q)) for q in range(9)]; f.R(x0+41,39,x0+94,40,GCAS[4]); [f.px(x0+q,35,'5a8cc8' if q<56 else 'e86a5a') for q in (50,54,58)]
    [f.px(x,y,(1,1,1)) if 0 else f.mul(x,y,(1.06,1.03,.90)) for x in range(x0+46,x0+92) for y in range(41,58)]
    # cubierta y muebles bajos
    y1=YM-36
    for x in range(x0+44,x1+1): [f.px(x,y1+j,ramp(RC,(.10,.04,.16,.22,.26,.30,.52,.80)[j]+.05*math.sin(x*.07)+r(.03))) for j in range(8)]
    for q,x in enumerate(range(x0+98,x1-10,43)): xb=min(x+42,x1); f.G(x,y1+8,xb,YM+1,GCAS,.12,.16,.20); f.R(xb,y1+8,xb,YM+1,GCAS[4]); f.R(x,y1+8,x,YM+1,GCAS[0]); tirador(x+(5 if q%2 else 35),y1+13,14)
    oscuro(f,x0+98,x1,y1+8,5,.62); f.R(x0+98,YM-2,x1,YM+2,GRT[3])
    # cocina a gas blanca con pano azul
    f.G(x0+46,y1+2,x0+94,YM+2,GCAS,.05,.14,.22); f.G(x0+46,y1,x0+94,y1+3,NEG,.2,.2,.2)
    for q in (0,1): f.R(x0+50+q*22,y1-3,x0+67+q*22,y1-2,NEG[2]); [f.R(x0+51+q*22+z*5,y1-3,x0+51+q*22+z*5,y1,NEG[1]) for z in range(4)]
    [mancha(f,x0+52+q*9,y1+7,2.4,2.2,lambda a:1,GCAS,a=.1) or f.px(x0+52+q*9,y1+6,NEG[2]) for q in range(5)]; f.R(x0+51,y1+12,x0+89,YM-9,GCAS[3]); f.G(x0+53,y1+14,x0+87,YM-11,['8a6a58','5c4234','33241e','1c1412'],.3,.2,.3); f.G(x0+50,y1+11,x0+90,y1+12,MET,.1,.2,.3)
    for y in range(y1+11,y1+27): [f.px(x,y,ramp(['7c7cc8','4c4c98','303068','1c1c44'],.14+.34*abs(math.sin(x*.7+y*.05))+r(.04))) for x in range(x0+56,x0+72)]
    mancha(f,x0+82,y1-10,8,7.6,lambda a:1+.03*math.cos(4*a),MET,a=.14,k=.44); f.R(x0+79,y1-20,x0+85,y1-18,NEG[2]); [f.px(round(x0+82+8*math.cos(math.radians(a))),round(y1-17+6*math.sin(math.radians(a))),NEG[1]) for a in range(180,361,8)]; tallo(f,x0+89,y1-10,x0+94,y1-15,MET[1:],0,2)
    # lavaplatos, escurridor rojo, cartel y hervidor
    X=x0+110; f.G(X,y1+1,X+62,y1+4,MET,.1,.2,.3); f.R(X+4,y1+2,X+24,y1+4,MET[4]); f.G(X+12,y1-16,X+14,y1,MET,.05,.6,.1); f.R(X+4,y1-16,X+14,y1-15,MET[0]); f.R(X+4,y1-15,X+5,y1-11,MET[2]); mancha(f,X+16,y1-6,2.4,2,lambda a:1,RC,a=.1)
    for q in range(4): mancha(f,X+36+q*7,y1-9,3.2,8,lambda a:1,['ffffff','eef2f6','c4d0da','94a2b0'],a=.05)
    mancha(f,X+31,y1-8,4,5,lambda a:1,OLI[0:1]+HOJA[:4],a=.1); [(f.R(x,y1-14,x+3,y1-5,'dff3fc'),f.px(x,y1-13,'ffffff'),f.R(x+3,y1-14,x+3,y1-5,'98b8c8')) for x in (X+62,X+67)]; f.G(X+26,y1-7,X+72,y1,RC,.10,.2,.4); [f.R(x,y1-5,x+1,y1-2,RC[4]) for x in range(X+30,X+70,6)]
    f.R(X+84,56,X+122,66,'fffef8') if 0 else None
    cx=X+100; f.G(cx-29,81,cx+29,90,['ffffff','fbfaf2','e4e0d0'],.05,.1,.2) if 0 else None
    H_=X+92; mancha(f,H_,y1-9,7.4,10,lambda a:1+.05*math.cos(4*a),BLA,a=.08); f.R(H_-5,y1-1,H_+5,y1,NEG[2]); [f.px(round(H_+9+4*math.cos(math.radians(a))),round(y1-10+7*math.sin(math.radians(a))),BLA[2]) for a in range(-90,91,8)]; f.R(H_-3,y1-20,H_+3,y1-18,BLA[3])
    x=H_+22; f.G(x,y1-9,x+16,y1,RC,.12,.3,.3); tallo(f,x+4,y1-9,x+1,y1-24,BLA,0,2); mancha(f,x+1,y1-26,3,4,lambda a:.9+.2*math.sin(a*7),BLA,a=.1); mancha(f,x+11,y1-15,3.4,7,lambda a:1,['fffaf0','f0e4c0','c8b48c'],a=.05); f.R(x+9,y1-24,x+13,y1-21,NAJ[1])
def casa():
    W,H,YM=640,416,132; XC=352; random.seed(391); S=Salon('hostal_nana_casa','Hostal La Ñaña: la casa',W,H); f=Fa(W,H,391)
    palmeta(f,8,XC-1,YM,H-15,['f0e4d0','dccab0','c0a888','9c8264','6c5840'],30,.42); palmeta(f,XC,W-9,YM,H-15,['9ca0a8','7c808a','5e626c','43464f','2a2c34'],30,.34); f.G(XC-3,YM,XC+2,H-16,ROB,.2,.3,.1)
    muro_blanco(f,W,YM); ventana_nana(f,118,176,36,96,YM)
    llavero(f,24,58,5,2,ROB[2:]); f.G(20,28,92,46,ROB,.10,.3,.3); f.txt('LA ÑAÑA',56-f.ancho('LA ÑAÑA')//2,33,['6e4014','44260a'],None); f.R(20,28,92,28,ROB[0])
    orquidea(f,216,40,22,36)
    for q,(x,y,w,h) in enumerate(((250,34,26,20),(282,30,20,26),(252,62,20,24),(280,64,26,20))):   # fotos familiares: cerros, casa, gato y flores
        def P_(X,Y,x=x,y=y,w=w,h=h,q=q):
            u,v=(X-x)/w,(Y-y)/h
            if q==0: k=ramp(['a8dcf4','e4f4fa'],v*1.4) if v<.45+.16*math.sin(u*6) else ramp(['d0a078','a87858','785040'],.2+u*.5+r(.08)) if v<.78 else ramp(HOJA,.35+r(.15))
            elif q==1: k=ramp(['f4d8a8','dcb078'],v) if not(.25<u<.75 and v>.4) else (ramp(CR,.2+u*.4) if v>.55 else ramp(TJ,.5+r(.1)))
            elif q==2: k='3a3038' if ((u-.5)/.26)**2+((v-.68)/.3)**2<1 or ((u-.5)/.2)**2+((v-.36)/.16)**2<1 or (abs(abs(u-.5)-.14)<.05 and .16<v<.3) else ramp(ROSA,.1+.5*v+r(.05)); 
            else: k=ramp(HOJA,.2+.5*v+r(.12)) if (math.sin(X*1.1)*math.sin(Y*1.2)<.3) else ramp(BUG,.2+r(.2))
            f.px(X,Y,k)
        cuadro(f,x,y,x+w,y+h,P_,(NOG,ROB[2:],CU[1:],NOG)[q])
    f.R(226,18,228,32,NOG[2]) if 0 else None
    # rincon del refrigerador: panos de cocina colgados
    f.G(XC-8,8,XC-1,YM-1,CR,.12,.3,.1)
    for q,(x,ks) in enumerate(((XC+52,[ 'fff4ec','e8c8b8','c89888','946858']),(XC+66,['ffd0a0','f08a48','c85a24','7c3414']))):
        for y in range(56,98+q*8):
            w=11+1.6*math.sin(y*.12+q); [f.px(round(x-w/2+i+1.4*math.sin(y*.09)),y,ramp(ks,.12+.30*abs(math.sin(i*.6+q))+(.34 if (y-56)%9<2 else 0)+(.30 if i%5==2 and q else 0)+r(.03))) for i in range(int(w))]
        mancha(f,x,55,2,2,lambda a:1,MET,a=.1)
    f.G(XC+44,40,XC+74,47,BLA,.05,.1,.3) ; [f.R(x,38,x+1,49,MET[2]) for x in (XC+43,XC+75)]
    cocina_roja(f,XC+38,W-9,YM)
    f.R(XC+148,52,XC+186,52,GCAS[4]) if 0 else None
    alfombra(f,176,250,316,330,['f4d8dc','dca4b0','b86c80'],['b02a40','7c1628','500c18'],1); oscuro(f,8,W-9,YM,10,.62); bordes(f,CR,0,16,ROB[2]); portal(f,W//2-80,ROB); felpudo(f,W//2-80,'PASE NOMÁS',[*BU[1:],BU[-1]],H-44); S.fondo(f)
    def nevera():                                               # refrigerador gris con bandeja de flores y microondas arriba
        g=Fa(64,122,4); by=116; suelo(g,5,57,by-1,5,120); g.G(6,28,57,by,GCAS,.22,.18,.22); g.R(6,66,57,67,GCAS[4]); g.R(6,28,57,28,GCAS[0]); g.G(9,by-5,54,by,GRT,.5,.2,.2)
        for y0,h_ in ((38,20),(76,26)): g.G(49,y0,52,y0+h_,RC,.12,.4,.2); g.R(53,y0+2,53,y0+h_+1,GCAS[4])
        g.G(10,6,53,28,BLA,.08,.2,.25); g.G(13,9,40,25,NEG,.35,.2,.3); [g.R(15,12+q*4,38,12+q*4,NEG[1]) for q in range(3)]; g.R(43,10,50,24,BLA[2]); [g.px(45+q%2*3,13+q//2*3,NEG[2]) for q in range(6)]; g.R(10,6,53,6,BLA[0])
        for y in range(70,112):                                 # bandeja estampada
            for x in range(12,44):
                e=min(x-12,43-x,y-70,111-y)
                if e<1 and min(x-12,43-x)+min(y-70,111-y)<3: continue
                g.px(x,y,BLA[0] if e<4 else ramp(BU,.35+.35*((x//4)%2)))
        for x,y,ks in ((21,79,BUG),(34,81,AZU),(27,91,TUR),(20,101,HOJA),(35,100,BUG)): mancha(g,x,y,5,5,lambda a:.80+.2*abs(math.cos(a*3)),ks,a=.12); mancha(g,x,y,1.8,1.8,lambda a:1,BLA,a=.1)
        return g,by,(5,57,22)
    P={'recepcion':recepcion(ROB,PINO,ORO,120,9),'sofa':sofa([*ROSA[1:],'4c2434'],88,5),'nevera':nevera(),'barra':cubierta(118,30),'piso_a':piso_bar(4,1),'piso_b':piso_bar(8,-1),'mesita':mesa_vidrio(),'monstera':monstera(8,.8,HOJA,['f8f8f4','dcdcd4','b0b0a8','7c7c74']),'cinta':cinta(9,['f0a888','cc7050','a04c34','6c2c1c','3c140c']),'mesa':mesa(78,34,ROB,None,servida(0),23),'silla_este':silla(ROB,'este',ROSA,8),'silla_oeste':silla(ROB,'oeste',ROSA,8),'silla_sur':silla(ROB,'sur',ROSA,8),'silla_norte':silla(ROB,'norte',ROSA,8)}
    f2=P['barra'][0]; mancha(f2,30,15,14,6.4,lambda a:1,['fff8dc','f4e4a8','d8c070','a08840'],a=.1); mancha(f2,30,14,9,3.8,lambda a:1,['f8ecb8','e4d088','c0a45c'],a=.3); [mancha(f2,25+q*5,12-(q%2)*2,3.6,3.4,lambda a:1,k,a=.12) for q,k in enumerate((RC,NAJ,HOJA))]; taza(f2,76,17,0); taza(f2,96,19,2)
    for k,t in P.items(): S.pieza(k,t)
    for q in (('recepcion',22,210),('sofa',196,268),('nevera',XC+2,YM+34),('barra',XC+30,264),('piso_a',XC+46,306),('piso_b',XC+98,306),('mesita',294,232) if 0 else ('mesita',132,268),('monstera',300,YM+36) if 0 else ('monstera',252,YM+44),('cinta',14,H-24),('mesa',476,356),('silla_este',450,354),('silla_oeste',558,354),('silla_sur',502,324),('silla_norte',502,378)): S.pon(*q)
    PX=W//2-80
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,PX-28,H); S.muro(PX+28,H-18,W,H); S.ent=(PX,H-46); S.sal=(0,0,0,0)
    S.gente('recepcionista',66,176); S.punto('recepcion',84,222,'Pase, mijito. La cocina es de todos, pero la loza no se lava sola.','Hablar',40); S.punto('cocina',520,YM+18,'MANTENER LA COCINA LIMPIA. Si rompes algo, avisa.','Mirar',36); S.punto('nevera',XC+34,YM+46,'Hay un queso de cabra con un papelito que dice: es mío.','Mirar',24); S.punto('fotos',276,YM+50,'Fotos de treinta años de pasajeros. Todos salen comiendo.','Mirar',26)
    S.escalera(PX,H-24,'hostal_nana','Salir al jardín',(PX,H-54),26,'puerta','casa'); S.guarda(Q+'39_hostal_nana_casa.png')
if __name__=='__main__':
    import sys; [globals()[k]() for k in (sys.argv[1:] or ['jardin','casa','pieza_nana'])]
