# Fondo de la sala del pool, version 2: muro trabajado, piso de tabla gastada, alfombras bajo las mesas y rincones con vida.
from motor import *
W,H,YM=608,512,124; MESAS=[(108,316),(332,316),(108,466),(332,466)]
TABLA=['e0b48c','bc8a62','966648','744c36','543528','3a241e','24161a']; ESTU=['fff2d8','f2dcb4','e0c090','c8a272','a88258','80603e','5a4230']; NOCHE=['a8c0e0','6484b8','3c5a94','28407a','1c2e60','122048','0a1230']; VINO=['ffb0a0','e06a60','b03c48','862436','601628','3e0c1c','220610']
def tablas(L,y0,y1,x0,x1,pal,ancho=15,t=.44,luz=None):             # tabla por tabla: tono propio, veta, nudos, canto gastado y clavos
    g=L.g; X,Y=L.X,L.Y; f=0; y=y0
    while y<y1:
        x=x0-g.integers(0,90)
        while x<x1:
            la=int(g.integers(78,150)); a,b=max(x,x0),min(x+la,x1); c0,c1=y,min(y+ancho,y1)
            if b-a>1:
                w,h=b-a,c1-c0; ve=veta(w,h,g,0,1.0); yy,xx=np.mgrid[0:h,0:w]; T=t+g.uniform(-.085,.085)+.115*ve+.02*ruido(w,h,30,8,g)
                if g.random()<.42:                                 # nudo
                    nx,ny=g.uniform(8,max(9,w-8)),g.uniform(4,ancho-4); d=np.hypot((xx-nx)/2.0,(yy-ny)); T+=.26*np.exp(-(d/1.7)**2)+.08*np.sin(d*2.6)*np.exp(-d/4)
                ond=np.abs(ruido(w,1,14,1,g))[0]; T[0,:]-=.075; T[-1,:]+=.26+.10*ond; T[-2,:]+=.06*(ond>.35)  # canto gastado, disparejo
                if a==x: T[:,0]+=.24; 
                if w>2 and a==x: T[:,1]-=.05
                col=paleta(pal,np.round((T+g.uniform(-.014,.014,T.shape))*34)/34); L.C[c0:c1,a:b]=col; L.A[c0:c1,a:b]=255
                for cx in(a+4,b-5):
                    if x0+3<cx<x1-3 and w>14:
                        for cy in(c0+4,c0+ancho-5):
                            if cy<c1-1: L.px(cx,cy,pal[6]); L.px(cx+1,cy+1,pal[2])
            x+=la
        y+=ancho; f+=1
def alfombra(aw,ah,seed,pal=NOCHE):                                # alfombra tejida: guarda dorada, hojas y volutas, flecos
    L=Li(aw,ah,seed); X,Y=L.X,L.Y; cx,cy=(aw-1)/2,(ah-1)/2; fl=5
    bor=.9*np.sin(Y/9)+.6*np.sin(Y/3.7+seed); d=np.maximum(np.abs(X-cx)-(cx-fl)-bor*.5,np.abs(Y-cy)-(cy-1)-.6*np.sin(X/13)); e=-d; m=(e>=0)&(caja(X,Y,cx,cy,cx-fl+1,cy-.5,5)<=0)
    te=.05*((X.astype(int)+Y.astype(int))%2)+.05*(Y.astype(int)%3==0)+.03*ruido(aw,ah,5,3,L.g); L.plano(m,pal,t=.52,extra=te)
    q=m&(e>=2)&(e<11); L.plano(q,VINO,t=.50,extra=te); 
    for a in(2,11): L.plano(m&(e>=a)&(e<a+1.3),LATO,t=.40,extra=te)
    s=np.where(np.abs(X-cx)-(cx-fl)>np.abs(Y-cy)-(cy-1),Y,X); o=np.sin(s*2*math.pi/17)*2.4; q=m&(np.abs(e-7-o)<.75); L.plano(q,LATO,t=.42,extra=te); q=m&(np.hypot(((s+4.25)%8.5)-4.25,(e-7+np.sin(np.round(s/8.5)*math.pi)*1.6))<1.4); L.plano(q,MARF,t=.35,extra=te)
    zi=m&(e>=13)                                                  # campo: volutas que se abren, hojitas y bolas de pool tejidas
    for sx in(-1,1):
        for sy in(-1,1):
            for r0,px_,py_,n,gi in((15,cx+sx*(cx-31),cy+sy*(cy-27),1.35,0),(10,cx+sx*(cx-60),cy+sy*(cy-22),1.2,2.2),(9,cx+sx*(cx-24),cy+sy*(cy-46),1.1,4)):
                N=int(r0*9)
                for q in range(N):
                    a=q/N*n*2*math.pi+gi; rr=r0*(1-.80*q/N); x,y=px_+sx*rr*math.cos(a),py_+sy*rr*math.sin(a)*.86
                    for i,j in((0,0),(1,0),(0,1)):
                        X0,Y0=int(round(x))+i,int(round(y))+j
                        if 0<=X0<aw and 0<=Y0<ah and zi[Y0,X0]: L.C[Y0,X0]=paleta(LATO,np.array(.44+.05*((X0+Y0)%2)+.1*(i+j)))
                    if q%11==5 and q<N*.8:
                        b=a+sx*0+1.0; t,dd,_=seg(X,Y,x,y,x+sx*5.5*math.cos(b-.6),y+sy*5.5*math.sin(b-.6)); L.plano(zi&(t>0)&(t<1)&(np.abs(dd)<1.5*np.sin(np.clip(t,0,1)*math.pi)),VINO if (q//11)%2 else PETR,t=.34,extra=te)
    L.mul(m&(e<1.2),np.full((ah,aw),.7))
    for y in range(3,ah-3):                                        # flecos a los costados
        for s_,x in((-1,fl-1),(1,aw-fl)):
            for q in range(3+(y*7%3)): 
                if y%2==0: 
                    X0=x+s_*q+(1 if s_>0 else 0); 
                    if 0<=X0<aw and L.A[y,X0]==0: L.px(X0,y+(q>2),('f2e0b8','d8c090','b09468','8a7048','8a7048')[q])
    return L
def taquera():                                                     # taquera de muro con copete tallado
    L=Li(98,98,31); X,Y,g=L.X,L.Y,L.g; cx=48.5; u=(X-cx)/44; top=8.5-7*np.exp(-(u/.34)**2)+3.2*np.abs(u)**4; ba=88+2.2*np.cos(u*math.pi*2.5); m=(np.abs(X-cx)<=44-1.2*np.sin(Y/88*math.pi)**2)&(Y>=top)&(Y<=ba); e=np.minimum(np.minimum(Y-top,ba-Y),44-np.abs(X-cx))
    L.vol(m,perfil(e,(0,0),(1.4,2),(3,2.6),(4.4,1.4),(5.6,.4),(80,.4)),NOGA,t=.44,k=.75,extra=.12*veta(98,98,g,1),esp=.4,pot=24)
    q=m&(e>5.6); L.plano(q,PETR,t=.52,extra=.02*ruido(98,98,3,3,g)+.05*((X+Y)%4==0)-.12*np.exp(-((X-cx)/26)**2-((Y-40)/30)**2)); L.mul(q&(e<7.4),np.full((98,98),.62))
    for s in(-1,1):
        for q in range(46): a=q/46*8; rr=6.2*(1-q/56); L.px(round(cx+s*(24+rr*math.cos(a))),round(10.5+rr*.6*math.sin(a)),'d8a878' if math.sin(a)<.1 else '2e170c')
    C=['8c2436','1c5a8c','2c6a30','c0802a','5a3490','2a2a34','b84a20']
    for i in range(7):
        x=14.5+i*11.5; h=(0,1.5,0,2,0,1,.5)[i]
        for y in range(16,84): L.mul((Y==y)&(np.abs(X-x-2.4)<=1.2)&m,np.full((98,98),.70))
        taco(L,x,83-h,x,15-h,pal_de(C[i]),1.9,.95,0)
    for y,al in((27,3.2),(74,4.4)):                                # dos repisas de apoyo con muescas
        o=y+al/2; q=(np.abs(X-cx)<=41)&(np.abs(Y-o)<=al-.7*np.cos((X-14.5)*2*math.pi/11.5)*(Y>o)); L.luz(q,X*0,(Y-o)*.5,X*0+.8,CAO,t=.40,k=.8,extra=.12*veta(98,98,g),esp=.5); L.mul((np.abs(X-cx)<=41)&(Y>=round(o+al)+1)&(Y<=round(o+al)+2)&q==0,np.ones((98,98)))
        for i in range(7): x=14.5+i*11.5; L.vol(((X-x)/3.0)**2+((Y-o)/2.4)**2<1,-(((X-x)/3)**2+((Y-o)/2.4)**2),NEGR,t=.42,k=.6,esp=.5); L.plano((np.abs(X-x)<=1.4)&(np.abs(Y-o)<=1),pal_de(C[i]) if y>50 else ROB,t=.35,extra=.2*(X-x))
    for i,n in enumerate((1,2,3,5,6)): bolita(L,cx-14+i*7,8.6-1.9*math.cos((i-2)*.6),n,2.9)
    L.contorno(.6,.95); return L
def tele():                                                        # tele plana en su brazo: pelota camino al arco, sin personas
    L=Li(66,66,32); X,Y,g=L.X,L.Y,L.g; cx=31.5
    L.torno(cx,[(0,9),(2,9),(3,4),(5,2.6),(16,2.6)],CROM,t=.44,k=.8,esp=.6); L.bola(cx,8,3.2,CROM)
    d=caja(X,Y,cx,34,31,20,3.4); L.vol(d<=0,perfil(-d,(0,0),(1.3,1.4),(2.6,1.0),(3.4,.2),(60,.2)),NEGR,t=.36,k=.8,esp=.8)
    V=caja(X,Y,cx,33.4,28,16.6,1.4)<=0; pa=(np.floor((X-cx)/(3.4+.20*(Y-17))+40)%2); L.plano(V,['b8f080','6cc850','3c9c40','226c34'],t=.30,extra=.15*pa+.006*(Y-30)+.04*ruido(66,66,2,2,g)); L.plano(V&(Y<25),['7a6ab0','4a3c80','2c2256','181236'],t=.3,extra=.20*(ruido(66,66,1.6,1.4,g)>.15)+.02*(Y-17)); L.plano(V&(np.abs(Y-25)<=.8),['fff0a0','e8a030','a05a20'],t=.2,extra=.5*(X.astype(int)%9<4))
    q=V&(X>39)&(X<57)&(Y>20)&(Y<36); L.suma(q&(((X+Y).astype(int)%3==0)|((X-Y).astype(int)%3==0)),'e8f4ff',.42); q=V&(((np.abs(X-39)<.7)&(Y>=20)&(Y<=37))|((np.abs(Y-20)<.7)&(X>=39))|((np.abs(X-57)<.7)&(Y>=20)&(Y<=34))); L.plano(q,MARF,t=.08)
    for q in range(20): t=q/19; x,y=9+20*t,44-9*math.sin(t*1.9)-3*t; (L.suma((X==round(x))&(Y==round(y)),'ffffff',.25+.3*t))
    L.mul(((X-30)/4.6)**2+((Y-45)/1.2)**2<1,np.full((66,66),.55)); L.bola(30,34.5,4.0,MARF,t=.34,esp=.9); [L.px(30+a,34+b,'20202c') for a,b in((0,0),(1,0),(0,1),(1,1),(-3,1),(3,-1),(-1,-3),(2,3))]
    L.tinta((X>=5)&(X<=24)&(Y>=18)&(Y<=24),'101820'); L.txt('2',7,19,'ffffff',None,L3); L.txt('1',19,19,'ffffff',None,L3); L.plano((X>=12)&(X<=16)&(Y>=19)&(Y<=23),CUER,t=.35,extra=.05*(Y-19)); L.suma(V&(np.abs(X-46+(Y-17)*.7)<3),'ffffff',.14); L.suma(V&(np.abs(X-52+(Y-17)*.7)<1),'ffffff',.16)
    L.px(cx,52,'ff5050'); L.contorno(.7,1); return L
def pizarra():                                                     # pizarra de precios con copete y tiza de verdad
    P=Li(106,74,33); X,Y,g=P.X,P.Y,P.g; cx=52.5; u=(X-cx)/51; top=5.5-4.5*np.exp(-(u/.30)**2)+2.6*np.abs(u)**5; ba=70+1.6*np.cos(u*math.pi*3); m=(np.abs(u)<=1)&(Y>=top)&(Y<=ba); e=np.minimum(np.minimum(Y-top,ba-Y),51-np.abs(X-cx))
    P.vol(m,perfil(e,(0,0),(1.2,1.9),(2.8,2.4),(4,1.2),(5,.2),(80,.2)),CAO,t=.42,k=.78,extra=.11*veta(106,74,g),esp=.5); V=(np.abs(X-cx)<=46)&(Y>=8)&(Y<=65); P.plano(V,['6a7a78','44524f','2c3836','1c2625','121a1a'],t=.56,extra=-.10*np.clip(ruido(106,74,26,9,g),-.4,1)-.03*ruido(106,74,3,2,g)); P.mul(V&((Y<=9)|(X<=7)),np.full((74,106),.6))
    f=Fa(4,4); an=f.ancho; P.txt('PRECIOS',52-an('PRECIOS')//2,12,'ffe27a')
    for q in range(66): x=20+q; P.suma((X==x)&(Y==round(21.4+.9*math.sin(q/7))),'ffe27a',.55 if (q*7)%5 else .15)
    for q,(a,b) in enumerate((('ENTRADA','1500'),('EQUIPO','5000'),('TACO PROPIO','0'))):
        y=26+q*10; P.txt(a,11,y,'f4f4ea',None,L3); P.txt(b,95-an(b,L3),y,'9affb0',None,L3); [P.px(x,y+4,'7a8a86') for x in range(13+an(a,L3),92-an(b,L3),3)]
    P.txt('SIN PELEAS',33,56,'ff9a9a',None,L3)
    q=(np.abs(Y-67)<=1.5)&(np.abs(X-cx)<34); P.vol(q,-np.abs(Y-66.4),ROB,t=.3,k=.6); [(P.px(x,65,k),P.px(x,64,k)) for x,k in((40,'ffffff'),(41,'ffffff'),(42,'d8d8d0'),(47,'ffe27a'),(48,'e0c050'),(62,'ff9a9a'),(63,'e07070'))]
    P.contorno(.62,.95); return P
def afiche(t1,t2,pal,n,seed):                                      # lamina con marco torneado y dibujo de verdad
    P=Li(44,58,seed); X,Y,g=P.X,P.Y,P.g; cx=21.5; u=(X-cx)/20; top=3.4-2.6*np.cos(np.clip(u,-1,1)*math.pi/2)**2; m=(np.abs(u)<=1)&(Y>=top)&(Y<=55); e=np.minimum(np.minimum(Y-top,55-Y),20-np.abs(X-cx)); P.vol(m,perfil(e,(0,0),(1,1.6),(2,1.9),(3,.4),(60,.4)),LATO,t=.44,k=.8,esp=.5)
    V=(np.abs(X-cx)<=16.6)&(Y>=5)&(Y<=51.6); a=np.arctan2(Y-27,X-cx); d=np.hypot(X-cx,Y-27); P.plano(V,pal,t=.18,extra=.020*d+.13*(np.sin(a*9+d*.10)>0)+.02*ruido(44,58,2,2,g))
    taco(P,8,41,36,14,pal_de('2a2a34'),1.6,.8,2); taco(P,35,41,7,14,pal_de('c0802a'),1.6,.8,2); bolita(P,cx,27.5,n,9.2,0,0); q=((X-cx)/4.1)**2+((Y-27)/4.1)**2<1; P.plano(q,MARF,t=.06,extra=.03*(Y-24)); P.txt(str(n),21,25,'14141a',None,L3); P.suma(((X-16.6)/2.2)**2+((Y-22.4)/1.4)**2<1,'ffffff',.7)
    f=Fa(4,4); P.txt(t1,round(cx-f.ancho(t1,L3)/2+.5),8,'ffffff',pal[-1],L3); P.txt(t2,round(cx-f.ancho(t2,L3)/2+.5),44,'fff0a0',pal[-1],L3); P.suma(V&(np.abs(X-30+(Y-5)*.55)<2.4),'ffffff',.13); P.contorno(.62,.95); return P
def neon(L,pts,k,halo,rad=7,a=.20):                                # tubo de neon con su resplandor en el muro
    X,Y=L.X,L.Y; D=np.full((L.H,L.W),99.)
    for p,q in zip(pts,pts[1:]): t,d,N=seg(X,Y,*p,*q); t=np.clip(t,0,1); D=np.minimum(D,np.hypot(X-p[0]-t*(q[0]-p[0]),Y-p[1]-t*(q[1]-p[1])))
    m=D<rad; L.suma(m,halo,a*np.clip(1-D/rad,0,1)); L.mul((D>.9)&(D<2.0),np.full((L.H,L.W),.8)); L.tinta(D<.95,halo); L.tinta(D<.5,k)
def mueble():                                                      # mueble bajo con triangulos, bandejas de bolas y parlante
    P=Li(92,44,41); X,Y,g=P.X,P.Y,P.g; cx=45.5; u=(X-cx)/42
    m=(np.abs(u)<=1-.03*np.sin((Y-16)/26*math.pi))&(Y>=16)&(Y<=39+1.6*np.cos(u*math.pi*3)); P.plano(m,CAO,t=.50,extra=.11*veta(92,44,g,1)+.08*u)
    for i in range(3):
        c0=cx+(i-1)*27; e=np.minimum(12-np.abs(X-c0)-.8*np.cos((Y-27)/8),np.minimum(Y-19.5,36.5-Y)); q=e>=0; P.vol(q,perfil(e,(0,0),(1.2,1.6),(2.2,.3),(3.6,.3),(5.4,1.5),(40,1.5)),CAO,t=.42,k=.8,extra=.11*veta(92,44,g),esp=.4)
        for q in range(9): a=q/8*math.pi; P.px(round(c0+3.6*math.cos(a)),round(27.4+2.0*math.sin(a)),'ffe698' if q<5 else 'c08a28')
        P.px(round(c0-3.6),27,'8a5a18'); P.px(round(c0+3.6),27,'8a5a18')
    for x in(7,84): P.torno(x,[(38,3),(39.5,3.2),(41,1.8),(43,2.4)],NOGA,t=.42,esp=.4)
    q=(Y>=12)&(Y<=17)&(np.abs(X-cx)<=44-.5*np.abs(Y-15)); P.luz(q,.1*u,(Y-15)*.4,X*0+.8,NOGA,t=.38,k=.8,extra=.12*veta(92,44,g),esp=.5); P.mul((Y==18)&(np.abs(u)<=.98),np.full((44,92),.6))
    for a0,b0,k in((10,13,NOGA),(16,12.4,NEGR)):                    # triangulos de madera
        for p,q in(((a0,b0),(a0+14,b0)),((a0+14,b0),(a0+7,b0-10.5)),((a0+7,b0-10.5),(a0,b0))): t,d,_=seg(X,Y,*p,*q); P.plano((t>=-.05)&(t<=1.05)&(np.abs(d)<1.25),k,t=.38,extra=-.16*d)
    for i,n in enumerate((4,12,7,1)): bolita(P,38+i*5.4,10.2,n,2.9)
    q=(Y>=11.4)&(Y<=13.6)&(np.abs(X-46)<=12.6-.3*np.abs(Y-12)); P.luz(q,X*0,(Y-12)*.6,X*0+.7,ROB,t=.4,esp=.4)
    d=caja(X,Y,75,7,8.6,6.6,3); P.vol(d<=0,perfil(-d,(0,0),(1.6,1.8),(9,2)),NEGR,t=.40,k=.8,esp=.5); [P.vol(np.hypot(X-x,Y-7.4)<3.1,-np.abs(np.hypot(X-x,Y-7.4)-1.6),CROM,t=.55,k=.6) for x in(71.4,78.6)]; P.px(75,3,'6ac0f4')
    P.contorno(.6,.92); return P
def basurero():                                                    # basurero de pedal con papeles
    P=Li(24,34,42); P.torno(11.5,[(8,8.4),(9.4,9.2),(11,8.6),(20,8.0),(29,7.2),(31,7.6),(32,7)],PETR,t=.44,k=.75,esp=.6,estrias=0); P.torno(11.5,[(9,9.3),(11,9.0)],CROM,t=.36,esp=.7); P.torno(11.5,[(27,7.8),(28,7.8)],CROM,t=.42,esp=.6); d=((P.X-11.5)/7.8)**2+((P.Y-8.6)/2.4)**2; P.plano(d<1,NEGR,t=.80)
    [P.vol(((P.X-x)/3.4)**2+((P.Y-y)/2.8)**2<1+.2*np.sin(P.X*2+P.Y*3),ruido(24,34,2,2,P.g)*1.3-np.hypot(P.X-x,P.Y-y)*.4,k,t=.35,k=.6) for x,y,k in((8,6.5,MARF),(14.6,6,CUER),(11.4,4.4,MARF))]; q=(np.abs(P.X-11.5)<=3)&(np.abs(P.Y-19)<=3); [P.px(11+a,18+b,'d8fff0') for a,b in((0,-2),(1,-2),(-2,1),(-1,2),(2,2),(3,1),(-1,0),(2,-0),(0,2))]; P.contorno(.6,.9); return P
def fondo():
    L=Li(W,H,91); X,Y,g=L.X,L.Y,L.g; cx=W//2
    # --- piso
    tablas(L,YM,H-14,8,W-8,TABLA,15,.37)
    des=np.exp(-((X-cx)/30)**2)*np.clip((Y-150)/60,0,1)+.8*np.exp(-((Y-262)/16)**2)*0+.7*np.exp(-((Y-186)/14)**2)*(X<400); L.mul(Y>=YM,1+.11*des*(1+.5*ruido(W,H,9,4,g)))        # pasillo gastado por las pisadas
    for x,y,rx in((70,342,9),(224,170,8),(384,206,7),(318,356,6),(560,420,8)): L.suma((((X-x)/rx)**2+((Y-y)/(rx*.5))**2<1+.5*ruido(W,H,3,2,g))&(ruido(W,H,2,1.4,g)>.1),'9ccce8',.13)   # polvo de tiza
    for n,(mx,by) in enumerate(MESAS):
        A=alfombra(196,112,n+3,NOCHE if n in(0,3) else PETR[0:7]); x0,y0=mx+84-98,by-96
        L.mul((caja(X,Y,mx+84,by-39,96,57,6)<0)&(Y>=YM),np.full((H,W),.72)); L.pega(A,x0,y0)
    for a,b in MESAS:                                               # cables de las lamparas, que se pierden hacia el techo
        for x0 in(58,109):
            for j in range(18):
                y=b-125-j; q=(Y==y)&(X==a+x0); L.mul((Y==y)&(X==a+x0+1),np.full((H,W),.80+.2*j/18)); L.C[q]=L.C[q]*(j/18)+hx('eebc48' if j%3 else '8a5a18')*(1-j/18)
    # luz calida bajo cada lampara y reflejo suave de la madera encerada
    luz=sum(np.exp(-1.35*(((X-a-84)/118)**2+((Y-b+30)/80)**2)) for a,b in MESAS); luz=np.minimum(1.25,luz); F=np.dstack([.80+.46*luz,.77+.40*luz,.82+.22*luz]); L.mul(Y>=YM,F)
    for a,b in MESAS:
        for s in(-1,1): d=((X-(a+84+s*112)-5*np.sin(Y/5))/8)**2+((Y-b+26)/42)**2; L.suma((d<1)&(ruido(W,H,14,1.3,g)>-.1),'ffe2a8',.13*np.clip(1-d,0,1))
    for j in range(16): L.mul((Y==YM+j),np.full((H,W),.48+.52*j/16))
    for j in range(12): L.mul((X==8+j)&(Y>=YM),np.full((H,W),.66+.028*j)); L.mul((X==W-9-j)&(Y>=YM),np.full((H,W),.78+.018*j))
    # --- muro: estuco a llana arriba, tablero moldurado abajo, guardasillas de bronce
    es=.55*ruido(W,YM,34,11,g)+.35*ruido(W,YM,9,4,g)+.2*ruido(W,YM,3,2,g); ES=Li(W,YM,5); ES.vol(ES.Y<76,es*1.1,ESTU,t=.26,k=.62,extra=.0022*ES.Y+.05*ruido(W,YM,80,30,g)); 
    ES.plano(ES.Y>=74,PETR,t=.52,extra=.09*veta(W,YM,g,1)+.0016*(ES.Y-74)); X2,Y2=ES.X,ES.Y
    for a,b in((8,150),(150,cx),(cx,W-150),(W-150,W-8)):            # tableros con arco rebajado, tres por pano
        n=3; w=(b-a-16)/n
        for i in range(n):
            c0=a+8+w*(i+.5); hw=w/2-3; arc=84+3.4*np.clip(np.abs((X2-c0)/hw),0,1)**2; e=np.minimum(np.minimum(hw-np.abs(X2-c0),Y2-arc),112-Y2); ES.vol(e>=0,perfil(e,(0,0),(1.3,1.7),(2.4,.2),(4.4,.2),(6.4,1.6),(60,1.6)),PETR,t=.42,k=.80,extra=.09*veta(W,YM,g,1)*0+.02*ruido(W,YM,2,9,g),esp=.25,pot=20)
    q=(Y2>=73)&(Y2<=79); ES.luz(q,X2*0,np.interp(Y2,[73,75,76,79],[-.9,.1,-.7,1.0]),X2*0+.7,CAO,t=.42,k=.7,extra=.10*veta(W,YM,g),esp=.4); ES.plano(np.abs(Y2-76)<.5,LATO,t=.24); [ES.mul(Y2==80+j,np.full((YM,W),.62+.12*j)) for j in range(3)]
    q=Y2>=114; ES.luz(q,X2*0,np.interp(Y2,[114,116,118,124],[-1,.2,-.4,.5]),X2*0+.7,NOGA,t=.46,k=.7,extra=.11*veta(W,YM,g),esp=.3)
    L.C[:YM]=ES.C; L.A[:YM]=255
    # --- vigas: madera con veta, menzulas curvas y herrajes
    q=Y<13+.5*np.sin(X/23); L.luz(q,X*0,np.interp(Y,[0,3,9,13],[-.3,0,.2,1.1]),X*0+.8,NOGA,t=.46,k=.7,extra=.13*veta(W,H,g),esp=.2); [L.mul((Y==13+j),np.full((H,W),.52+.06*j)) for j in range(8)]
    vv=veta(W,H,g,1)
    for x0 in(150,cx,W-150):
        for s in(-1,1):                                            # menzula en curva con filete
            R=np.hypot(X-(x0+s*36),(Y-42)*1.0); ang=(X-(x0+s*36))*s<=2; q=(np.abs(R-30.5)<=3.2)&ang&(Y>12)&(Y<44); L.mul((np.abs(R-29)<=4.4)&ang&(Y>14)&(Y<47)&(~q),np.full((H,W),.74)); L.luz(q,(X-(x0+s*36))/30*np.sign(R-30.5)*np.abs(R-30.5)/3,(Y-42)/30*np.sign(R-30.5)*np.abs(R-30.5)/3,X*0+.6,NOGA,t=.44,k=.7,extra=.08*vv,esp=.3)
        L.mul((X>=x0+6)&(X<x0+11)&(Y>13)&(Y<YM),np.clip(.58+.085*(X-x0-6),0,1)); e=6.5-np.abs(X-x0+.5)-.35*np.sin(Y/13+x0); q=(e>=0)&(Y<YM); L.luz(q,(X-x0)/6.5*.8,X*0,X*0+.8,NOGA,t=.42,k=.62,extra=.13*vv+.10*(np.abs(X-x0+1)<.6),esp=.2)
        for y0,y1 in((20,26),(112,121)): q=(np.abs(X-x0+.5)<=7.4)&(Y>=y0)&(Y<=y1); L.luz(q,(X-x0)/8,np.interp(Y,[y0,y0+1.5,y1-1.5,y1],[-1,0,0,1]),X*0+.7,NEGR,t=.44,k=.8,esp=.6); [L.px(x0-1+a,(y0+y1)//2,k) for a,k in((-4,'bccad2'),(4,'8a9ca8'))]
    # --- lo que cuelga: con su sombra en el muro
    def cuelga(P,x,y):
        a=np.zeros((H,W),bool); a[max(0,y+3):y+3+P.H,x+3:x+3+P.W]=P.A[max(0,-y-3):]>0; L.mul(a&(Y<YM),np.full((H,W),.66)); L.pega(P,x,y)
    cuelga(taquera(),22,20); cuelga(tele(),208,20); cuelga(pizarra(),336,14); cuelga(afiche('TORNEO','SABADO',['e0b8ff','a070e0','7040b8','4c2690','30165e','1c0c3c'],8,34),466,26); cuelga(afiche('BOLA','OCHO',VINO[1:],1,35),510,26)
    L.suma((((X-240)/54)**2+((Y-58)/34)**2<1)&(Y<YM)&~((X>208)&(X<272)&(Y>33)&(Y<75)),'b0ffc8',.13*np.clip(1-((X-240)/54)**2-((Y-58)/34)**2,0,1))
    a=np.arctan2(Y-46,(X-181)*1.25); R=np.hypot((X-181)*1.25,Y-46); B=25.5+2.0*np.cos(a*4)-1.0*np.cos(a*8); L.mul((np.hypot((X-184)*1.25,Y-49)<B)&(Y>13),np.full((H,W),.66)); q=R<B; L.vol(q,perfil(B-R,(0,0),(1.6,1.8),(3,1.9),(4.4,.6),(60,.6)),NOGA,t=.42,k=.8,extra=.10*vv,esp=.4); L.plano(q&(B-R>4.4),NOCHE,t=.84,extra=-.03*ruido(W,H,3,3,g)+.02*((X+Y)%3==0))   # placa oscura de borde ondulado
    neon(L,[(164,62),(177,49),(182,51),(199,33)],'fff4d0','ffa030',8,.26); an=[(181+8.4*math.cos(q/14*6.2832),40+8.4*math.sin(q/14*6.2832)) for q in range(15)]; neon(L,an,'ffe0f4','ff4a90',9,.24); f=[(181+2.4*math.sin(q/16*6.2832*1),40+4.2*math.sin(q/16*6.2832*2)*0-4.2*math.cos(q/16*6.2832)) for q in range(17)]
    L.txt('8',180,38,'d8ffff',None,L3)                              # taco chueco y bola ocho de neon
    # diana en su gabinete
    q=caja(X,Y,287,52,12.6,14.6,4); L.mul(caja(X,Y,290,55,12.6,14.6,4)<0,np.full((H,W),.7)); L.vol(q<=0,perfil(-q,(0,0),(1.3,1.8),(2.6,.5),(40,.5)),NOGA,t=.42,k=.8,extra=.10*vv,esp=.4); R=np.hypot(X-286.5,Y-51.5); an=np.floor((np.arctan2(Y-51.5,X-286.5)/(2*math.pi)+.525)*20)%2; L.plano(R<9.6,NEGR,t=.66); q=R<8.4; L.plano(q,MARF,t=.24,extra=.03*(R/8)); L.plano(q&(an>0),NEGR,t=.58); q=((R>7.2)&(R<8.4))|((R>4.2)&(R<5.2)); L.plano(q,CUER,t=.38); L.plano(q&(an>0),VERD,t=.40); L.plano(R<1.7,VERD,t=.36); L.plano(R<.9,CUER,t=.3); [L.px(x,y,k) for x,y,k in((289,49,'ffffff'),(290,48,'6ac0f4'),(291,47,'2c88d0'),(283,54,'ffffff'),(282,55,'ffe698'))]
    # muebles apoyados al muro
    def pie(P,x,y,rx): L.mul((((X-x-P.W/2)/rx)**2+((Y-y)/5)**2<1)&(Y>=YM-3),np.full((H,W),.66)); L.pega(P,x,y-P.H+3)
    pie(mueble(),342,127,46); pie(basurero(),268,126,12)
    # tacos de arriendo parados en su tarro
    P=Li(26,60,44); [taco(P,a,56,b,h,pal_de(k),1.8,.9,0) for a,b,h,k in((10,6,4,'8c2436'),(13,14,1,'2c6a30'),(16,21,5,'1c5a8c'))]; P.torno(13,[(38,7.4),(39.6,8.2),(41,7.4),(50,6.4),(56,7.0),(58,6.8)],CAO,t=.42,k=.75,esp=.5,estrias=11); P.torno(13,[(44,7.5),(45.4,7.4)],LATO,t=.35,esp=.7); P.torno(13,[(53,7.0),(54,7.2)],LATO,t=.4,esp=.7); P.contorno(.6,.92); pie(P,316,126,11)
    # --- muros laterales y delantero, entrada y felpudo
    for x0,s in((0,1),(W-8,-1)): u=(X-x0) if s>0 else (W-1-X); q=(u<8)&(Y>=0); L.luz(q&(Y>=12),np.interp(u,[0,2,5,7],[-.5,0,.2,.9])*s,X*0,X*0+.8,NOGA,t=.52,k=.6,extra=.11*vv)
    q=Y>=H-17; L.luz(q,X*0,np.interp(Y,[H-17,H-15,H-13,H-9,H-1],[-1.0,-.1,.8,0,.3]),X*0+.7,NOGA,t=.46,k=.7,extra=.13*veta(W,H,g),esp=.3); L.plano(np.abs(Y-(H-13))<.5,LATO,t=.36,extra=.1*np.sin(X/9))
    viejo=np.array(Image.open('Assets/_Projet/Resources/Interiores/pool_taco_fondo.png').convert('RGB')).astype(float)
    a,b=cx-29,cx+29; L.C[H-18:,a:b]=viejo[H-18:,a:b]                # vano de entrada: mismo hueco de siempre
    for s in(-1,1):                                                # jambas torneadas
        x=cx+s*34-.5; L.torno(x,[(H-28,2),(H-26,5),(H-24,6.4),(H-22,5.4),(H-20,6.2),(H-6,6.0),(H-4,7),(H-1,7)],CAO,t=.42,k=.72,extra=.08*vv,esp=.5); L.bola(x,H-29,3.0,LATO)
    F=Li(72,26,51); d=caja(F.X,F.Y,35.5,12.5,34,11.4,5)+.5*np.sin(F.X*1.1)*0; m=d<=0; te=.07*((F.X.astype(int)+F.Y.astype(int))%2); F.plano(m,PETR,t=.56,extra=te+.03*ruido(72,26,3,2,F.g)); F.plano(m&(d>-1.6),LATO,t=.40,extra=te); F.plano(m&(d>-5)&(d<-3.6),LATO,t=.45,extra=te+.2*((F.X+F.Y)%6<2)); F.txt('TACO',36-Fa(4,4).ancho('TACO')//2,9,'ffe27a','0a2a2c')
    for s in(-1,1): bolita(F,35.5+s*23,12.5,8 if s>0 else 1,2.8)
    F.contorno(.66,1); L.mul((np.abs(X-cx-1)<36)&(np.abs(Y-(H-30))<13),np.full((H,W),.74)); L.pega(F,cx-36,H-44)
    return L
if __name__=='__main__':
    i=fondo().im(); assert i.size==(W,H); a=np.array(i)[...,3]; print('opaco',a.min()); i.save('Reports/Dispatch/arte/minijuegos_v2/pool/salida/Interiores/pool_taco_fondo.png')
