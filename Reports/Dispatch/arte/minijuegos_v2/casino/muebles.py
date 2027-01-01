# Muebles nuevos de la sala del casino. Mismo lienzo, mismos pies y mismo choque que las piezas de hoy.
from motor import *
def pata_garra(l,x0,y0,x1,y1,ks=ORO,g=1.7):                      # pata curva que termina en garra
    H=np.zeros(l.A.shape); s=1 if x1>x0 else -1; trazo(l,H,curva([(x0,y0),(x0+(x1-x0)*.45,y0+(y1-y0)*.12),(x0+(x1-x0)*.8,y0+(y1-y0)*.62),(x1,y1)]),g,g*.72,1); trazo(l,H,espiral(x1-s*.4,y1-.2,1.5,math.pi/2,.7,-s,20),1.0,.7,1.1); l.relieve(H>.15,ks,H,.40,.26)
def cuero_capitone(l,sx,vy,p=8.,q=9.,alto=2.0):                   # acolchado en rombos con hundidos
    a=np.sin(math.pi*(sx/p+vy/q)); b=np.sin(math.pi*(sx/p-vy/q)); return alto*np.abs(a*b)**.42
def botones(l,sx,vy,m,p=8.,q=9.,ks=ORO,g=.95):
    i=np.round(sx/p+vy/q); j=np.round(sx/p-vy/q); cx=(i+j)*p/2; cy=(i-j)*q/2; d=np.hypot(sx-cx,vy-cy); l.pinta(m&(d<g+.5),'2a0610'); l.pinta(m&(d<g),ramp(ks,.12+.35*(sx-cx+vy-cy+g)/g))
def taburete(ks,acento):                                         # piso giratorio de cuero con respaldo bajo, aro y base torneada
    l=L(30,40); X,Y=l.X,l.Y; cx=15
    torno(l,cx,[(29.8,1.5),(30.6,3.2),(31.2,6.4),(31.9,8.8),(32.7,9.2)],CRO,.32)
    torno(l,cx,[(17,2.6),(18.5,1.5),(21,1.35),(22,2.2),(23,2.4),(24,1.3),(29,1.4),(30.5,2.3),(31.4,1.6)],CRO,.34)
    H=np.zeros(l.A.shape); trazo(l,H,[(cx+7.2*math.cos(t*.05),26.6+2.5*math.sin(t*.05)) for t in range(127)],.95); l.relieve(H>.2,ORO,H,.38,.3)     # aro para los pies
    for s in(-1,1): H=np.zeros(l.A.shape); trazo(l,H,[(cx+s*t*.5,24.4+t*.24) for t in range(15)],.7); l.relieve(H>.2,CRO,H,.4,.3)
    torno(l,cx,[(15.5,8.6),(17.5,8.2),(18.6,6.0)],ORO,.36)
    # asiento a la vista y respaldo bajo que lo abraza, con brazos que suben a los lados
    u=(X-cx)/9.6; v=(Y-8.6)/4.4; m=u*u+v*v<1; h=1.8*np.sqrt(np.clip(1-u*u-v*v,0,1))+.6*np.abs(np.sin(np.arctan2(v,u)*4))*np.clip(np.hypot(u,v)-.2,0,1); l.relieve(m,ks,h*1.25,.30+.10*(u+v),.30)
    u=(X-cx)/12.0; fr=np.sqrt(np.clip(1-u*u,0,1)); top=6.2+6.0*fr-3.2*np.clip(np.abs(u)-.72,0,1)*3; bot=9.4+8.2*fr**.8; m=(np.abs(u)<1)&(Y>top)&(Y<bot); d=np.maximum(top-Y,Y-bot); d=np.maximum(d,(np.abs(u)-1)*12); th=np.arcsin(np.clip(u,-1,1))
    h=domo(d,1.9)+.85*np.abs(np.cos(th*5))**.5; l.relieve(m,ks,h,.60+.17*np.sin(th),.25); r1=m&(Y<top+1.25); l.pinta(r1,ramp(ORO,.20+.36*(u+1)/2)); l.pinta(m&(Y>bot-1.0),ramp(ORO,.42+.3*(u+1)/2))
    for s in(-1,1): bolita(l,cx+s*11.1,7.0,1.7,ORO)
    return con_suelo(l.reduce(.38),5,24,34,4,140)
def poste():                                                     # poste torneado con cordon de terciopelo recogido
    l=L(18,42); cx=9
    torno(l,cx,[(31.6,1.7),(32.6,3.2),(33.4,3.0),(34.2,5.6),(35.2,6.9),(36.6,7.3)],ORO,.38)
    torno(l,cx,[(9.6,2.4),(10.6,2.8),(11.4,1.4),(12.6,1.3),(13.6,1.9),(14.4,1.3),(20,1.45),(27,1.55),(28.4,1.2),(29.4,2.2),(30.4,2.4),(31.6,1.5)],ORO,.34)
    # cordon de terciopelo suelto: cae desde el anillo y termina en su gancho
    P=curva([(cx+1.4,13.0),(cx+4.6,13.2),(cx+6.4,17.0),(cx+6.6,22.6),(cx+5.6,27.6),(cx+6.6,30.4)],26); H=np.zeros(l.A.shape); trazo(l,H,P,1.35); l.relieve(H>.25,ROJ,H,.42,.28,extra=.10*np.sin((l.X*.8+l.Y)*3.0)); H=np.zeros(l.A.shape); trazo(l,H,P[:9],1.6,1.3); trazo(l,H,P[-22:],1.7,1.3); trazo(l,H,espiral(cx+6.4,32.6,1.7,-math.pi/2,.7,1,20),.7,.6); l.relieve(H>.25,ORO,H,.32,.3)
    H=np.zeros(l.A.shape); trazo(l,H,curva([(cx-1,13.4),(cx-3.6,14.4),(cx-4.2,17.2),(cx-2.8,18.2)]),.75,.6); l.relieve(H>.2,ORO,H,.32,.3)
    torno(l,cx,[(4.6,.8),(5.4,1.4),(6.2,1.2)],ORO,.3); bolita(l,cx,6.6,3.5,ORO); torno(l,cx,[(9.4,1.6),(10.0,3.0),(10.7,3.1)],ORO,.34); bolita(l,cx,2.9,1.35,ORO)
    return con_suelo(l.reduce(.38),3,14,37,3,140)
def vasito(l,x,y,k,h=7.,R=2.0,sorb=1):                             # vaso con jugo, hielo y bombilla
    if sorb: H=np.zeros(l.A.shape); trazo(l,H,[(x+.2+t*.10,y-2-t*.5) for t in range(int(h*2)+2)],.5); l.pinta(H>.2,ramp(['ffffff','ff7a9a'],(np.sin(l.Y*3)>0)*.9))
    torno(l,x,[(y-h,R),(y-h*.2,R*.80),(y,R*.86)],k,.34,met=1); u=(l.X-x)/R; v=(l.Y-y+h)/(R*.34); m=u*u+v*v<1; l.pinta(m,ramp(k,.10+.2*u)); l.pinta(m&(u*u+v*v>.62),'f4fcff'); l.luz((np.abs(l.X-x+R*.45)<.35)&(l.Y>y-h+1)&(l.Y<y-1),'ffffff',.8)
def mesita():
    l=L(52,46); X,Y=l.X,l.Y; cx=26
    for x1,y1 in((13.5,38.6),(38.5,38.6)): pata_garra(l,cx,31,x1,y1)
    torno(l,cx,[(20,3),(23,2),(26,3.4),(28,4.6),(30,4.2),(31.4,2.4),(33,3.2),(34.4,3.4),(36,2.2),(37,1.2)],ORO,.34); pata_garra(l,cx,32.5,cx+1.2,40.2,ORO,1.9)
    # mantel: cae en pliegues de verdad y termina en puntas con fleco
    v0=np.clip((Y-13)/12,0,1.4); u=(X-cx)/(21.0*(1+.05*v0)); th=np.arccos(np.clip(u,-1,1)); ye=13+8.2*np.sqrt(np.clip(1-u*u,0,1)); caida=6.6+3.0*np.cos(th*8)+.8*np.cos(th*3+1); d=(Y-ye)/caida; m=(np.abs(u)<1)&(d>-.35)&(d<1); pl=np.cos(th*8)*np.clip(d+.25,0,1); h=2.3*pl; l.relieve(m,TER,h,.50+.14*u+.10*d,.24)
    l.pinta(m&(d>.76),ramp(ORO,.22+.35*(u+1)/2+.22*(np.sin(th*8)>.2))); l.pinta(m&(d>.70)&(d<=.76),'5a0c1c'); fl=(np.abs(u)<1)&(d>=1)&(d<1.22)&(np.sin(th*46)>-.1); l.pinta(fl,ramp(ORO,.3+.4*(u+1)/2))
    u=(X-cx)/21.4; v=(Y-12.8)/8.3; r2=np.hypot(u,v); a=np.arctan2(v,u); m=r2<1; h=.8*np.sqrt(np.clip(1-r2**6,0,1))*2+.35*np.cos(a*16)*(r2>.80); l.relieve(m,TER,h,.40+.12*(u+v)-.05*fbm(X/3,Y/1.6,4),.26)
    est=.60+.05*np.abs(np.cos(a*4)); l.pinta(m&(r2<est+.05)&(r2>est),ramp(ORO,.30+.16*(u+v))); an=(r2>.86)&(r2<.94); l.pinta(m&an,ramp(ORO,.18+.32*(np.sin(a*30)>0)+.16*(u+v)))
    torno(l,26.5,[(13.0,4.2),(14.4,3.8),(15.4,2.4)],CRO,.42); pega(l,comida('44_frenchfries'),21.6,4.8,9.6,10.4)
    vasito(l,14.5,14.6,['fff0c8','ffb040','f07818','a84408'],8.2,2.3); vasito(l,38,13.4,['e8ffd8','a4e868','58b038','2c6c1c'],8.2,2.3)
    return con_suelo(l.reduce(.38),9,42,40,5,140)
def mostrador(l,x0,x1,yt0,yt1,yb,fondo,comba):                    # frente curvo: devuelve coordenadas de la cara (sx a lo ancho real, d 0..1) y su mascara
    cx=(x0+x1)/2; w=(x1-x0)/2; u=(l.X-cx)/w; e=comba*(1-np.sqrt(np.clip(1-np.abs(u)**2.2*.97,0,1))); y1=yt1-e; y2=yb-e; d=(l.Y-y1)/(y2-y1); th=np.arcsin(np.clip(u,-.999,.999)*.93); m=(np.abs(u)<1)&(d>=0)&(d<=1); return u,th*w*.86,d,(y2-y1),y1,m
def tapa(l,x0,x1,yb0,y1,vuelo,ks,s=3):                            # cubierta de piedra pulida con vetas y canto
    cx=(x0+x1)/2; w=(x1-x0)/2+vuelo; u=(l.X-cx)/w; m=(np.abs(u)<1)&(l.Y>=yb0+2.0*np.abs(u)**6)&(l.Y<=y1+1.6); X,Y=l.X,l.Y
    n=fbm(X/13+Y/9,Y/5,s,4); vt=np.abs(n-.5); t=.60-.16*(Y-yb0)/12+.10*u-.36*np.clip(1-vt*22,0,1)-.30*np.clip(np.sin((X*.8-Y*2.2)/19),0,1)**6; l.pinta(m,ramp(ks,t)); l.som(m&(Y<yb0+1.2+2.0*np.abs(u)**6),1.0); l.pinta(m&(Y<yb0+.8+2.0*np.abs(u)**6),ramp(ks,.10))
    c=(np.abs(u)<1)&(Y>y1+.2)&(Y<=y1+3.4); h=3.2*np.sqrt(np.clip(1-((Y-y1-1.8)/1.7)**2,0,1)); l.relieve(c,ORO,h,.36+.10*u,.26,extra=.08*np.sin(X*1.6))
def ficha(l,x,y,k,n,R=3.3):                                       # pila de fichas
    torno(l,x,[(y-n*1.35,R),(y,R)],k,.40,lambda a,yy:.30*((yy/1.35)%1<.28)-.34*(np.abs(np.sin(a*4))>.86),0); u=(l.X-x)/R; v=(l.Y-y+n*1.35)/(R*.40); r2=u*u+v*v; a=np.arctan2(v,u); m=r2<1; l.pinta(m,ramp(k,.22+.15*(u+v))); l.pinta(m&(r2>.55)&(np.abs(np.sin(a*4))>.80),'ffffff'); l.pinta(m&(r2<.40)&(r2>.24),'fff4d0')
def medallon(l,cx,cy,R,ks=ROJ):                                   # ficha grande de casino con signo peso, en relieve
    X,Y=l.X-cx,l.Y-cy; d=np.hypot(X,Y); a=np.arctan2(Y,X); l.som(np.hypot(X-.9,Y-1.4)<R+.9,.45); m=d<R+1.1; h=filete(d,R+.1,1.2)+filete(d,R*.60,.7)+1.0*(d<R*.86)*np.cos(np.clip(d/R,0,1)*1.3); l.relieve(m,ORO,h,.36,.3)
    seg=(d<R-.7)&(d>R*.66); l.relieve(seg,ks,h,.44,.3); l.pinta(seg&(np.abs(np.sin(a*3+.52))>.86),ramp(['ffffff','f4e4d8','c8a8a0'],.3+.04*(X+Y))); c=d<R*.55; l.relieve(c,ks,h,.52,.3)
def voluta_par(l,H,cx,cy,g=1.,R=3.2,lado=1):                     # dos rizos enfrentados
    for s in(-1,1): trazo(l,H,[(cx+s*(1.0*g),cy+lado*4*g),*espiral(cx+s*R*1.15*g,cy,R*g,math.pi/2 if lado>0 else -math.pi/2,1.35,-s*lado,46)],1.05*g,.7*g)
def pantalla(l,x,y,w,h,ks):                                       # pantalla moderna inclinada de la caja
    X,Y=l.X-x,l.Y-y; k=X+Y*.16; d=caja(k,Y,0,0,w,h,1.6); l.som(caja(k-1.2,Y-1.2,0,0,w,h,1.6)<0,.5); l.relieve(d<0,NEG,domo(d,1.1),.45,.3); s=caja(k,Y,1.3,1.3,w-1.3,h-1.6,.7)<0; l.pinta(s,ramp(ks,.12+.7*Y/h)); [l.pinta(s&(np.abs(Y-3-q*2.1)<.45)&(k>2.6)&(k<w*(.75-.14*q)),'e8fcff',.85) for q in range(3)]; l.luz(s&(np.abs(k-w*.72+Y*.7)<1.1),'ffffff',.45)
MED=[]
def caja_casino():
    MED.clear()
    l=L(132,112); X,Y=l.X,l.Y; cx=66; u=(X-cx)/60
    # columnas torneadas que sostienen el copete
    for s in(-1,1):
        torno(l,cx+s*54,[(29,4.6),(32,4.4),(34,3.0),(36,3.8),(37.5,2.6),(48,3.3),(60,3.0),(62.5,2.4),(64,4.2),(66,4.6),(70,4.8)],ORO,.34,lambda a,y:(.20*np.sin(a*3+y*.9) if 38<y<62 else 0))
        H=np.zeros(l.A.shape)                                    # rejilla de rizos de bronce
        for q in range(4): x=cx+s*(48-q*6.4); trazo(l,H,[(x,70-t*.5) for t in range(28+(3-q)*0)],.75); trazo(l,H,espiral(x-s*2.1,55.6,2.1,0 if s>0 else math.pi,1.1,-s,34),.72,.5); 
        trazo(l,H,curva([(cx+s*51,62.5),(cx+s*42,63.8),(cx+s*28,62.2)]),.8); trazo(l,H,curva([(cx+s*51,51),(cx+s*40,50.4),(cx+s*30,53.4),(cx+s*26.5,58),(cx+s*28,62)]),1.0); l.relieve(H>.2,ORO,H,.34,.3)
    # cortina recogida
    p=np.sin(u*30); yb=40.5+4.4*np.abs(np.sin(u*math.pi*2.5))+5.0*np.clip(np.abs(u)-.66,0,1)*3; m=(np.abs(u)<.90)&(Y>28)&(Y<yb); l.relieve(m,ROJ,1.1*p+0*Y,.50+.012*(Y-34)+.05*u,.20); l.pinta(m&(Y>yb-1.5),ramp(ORO,.25+.3*(np.sin(X*3)>0))); f=(np.abs(u)<.90)&(Y>=yb)&(Y<yb+1.9)&(np.sin(X*4.2)>-.2); l.pinta(f,ramp(ORO,.45)); l.som(m&(Y<33),.62)
    # copete tallado: cuello de cisne con montón de monedas al centro
    au=np.abs(u); yt=15.5-9.0*np.exp(-(au*2.6)**2)+7.5*suave(.25,.80,au)-3.6*suave(.84,1.0,au); yb=33.0-2.2*np.cos(u*math.pi*1.0); m=(au<1)&(Y>yt)&(Y<yb); d=np.maximum(np.maximum(yt-Y,Y-yb),(au-1)*60)
    l.relieve(m,VIO,.7*fbm(X/3,Y/3,2),.60+.10*u+.012*(Y-20),.2); h=filete(d,-1.5,1.6)+filete(d,-3.6,.6); l.relieve(m&(d>-4.2),ORO,h,.36+.08*u,.30)
    H=np.zeros(l.A.shape)
    for s in(-1,1): trazo(l,H,espiral(cx+s*54,18.6,5.0,-math.pi/2,1.5,-s,60),1.5,.8,1.1); acanto(l,H,cx+s*31,25.2,math.pi if s<0 else 0,18,4.6,5,1.,-s*.5)
    l.relieve(H>.25,ORO,H,.34,.30)
    for x,y in((58,9.6),(66,10.4),(74,9.6),(61.5,6.4),(70,6.2),(66,3.4)): torno(l,x,[(y-.9,4.0),(y+.9,4.1)],ORO,.46,lambda a,yy:.18*(np.sin(a*16)>.3)); v=np.hypot((X-x)/4,(Y-y+.9)/1.84); l.pinta((v<.74)&(v>.58),ramp(ORO,.52))
    d=cartela(X,Y,39,11.5,93,30.5); l.som(cartela(X-1,Y-1.4,39,11.5,93,30.5)<0,.5); l.relieve(d<0,ORO,filete(d,-1.2,1.3),.36,.3); l.pinta(d<-2.3,ramp(['5a1a78','34104e','180628'],.15+.7*(Y-12)/18)); 
    # meson curvo: capitone entre pilastras de nogal, cubierta de onix y luz bajo el canto
    U,sx,dd,hh,y1,m=mostrador(l,5,127,66,75.5,105.2,0,7); vy=dd*hh
    l.relieve(m,NOG,.35*veta(X,Y,3,0),.52+.16*U,.3)
    pan=np.zeros(l.A.shape,bool)
    for q in range(3):
        c0=(q-1)*33.4; z=ola(sx,vy,c0-13.2,4.6,c0+13.2,24.4,.03,2,4.0); mm=m&(z<0); pan|=mm; l.relieve(m&(z<1.9)&(z>-.3),ORO,filete(z,.8,1.2),.36+.10*U,.3); s1=sx-c0; h=cuero_capitone(l,s1,vy-14.5,7.6,8.6,1.9)+domo(z,2.4); l.relieve(mm,ROJ,h,.50+.12*U,.26); botones(l,s1,vy-14.5,mm&(z<-1.8),7.6,8.6)
    for q in range(4):                                           # pilastras con ficha
        c0=(q-1.5)*32.4; x=cx+61*math.sin(c0/(61*.86))/.95; a=math.cos(c0/52); yy=float(75.5-7*(1-math.sqrt(max(0,1-abs((x-cx)/61)**2.2*.97)))); 
        MED.append((x,yy+14)); medallon(l,x,yy+14.0,7.6); H=np.zeros(l.A.shape); acanto(l,H,x,yy+27,-math.pi/2,6.6,3.6,3); l.relieve(H>.2,ORO,H,.36,.3)
    zc=m&(vy>hh-3.6); l.relieve(zc,ONX,filete(vy,hh-2,2.),.55+.1*U,.3); l.pinta(m&(vy>hh-4.3)&(vy<=hh-3.5),ramp(ORO,.3+.3*(U+1)/2))
    tapa(l,5,127,66,y1,1.8,ONX); l.som(m&(vy>3.2)&(vy<6),.55); l.luz(m&(vy>3.2)&(vy<6),'ffb040',.28)
    for i,(x,y,k,n) in enumerate(((18,70,CEL,3),(25,71.4,ROJ,6),(32.4,72,ESM,4),(28.6,75.4,NAJ,2),(39,74.6,VIO,3))): ficha(l,x,y,k,n,3.2)
    pantalla(l,96,56,20,13,['b0f8ff','38c0e8','0c5488']); torno(l,108,[(69,1.6),(70,3.6),(71.4,4.6)],NEG,.34)
    torno(l,54,[(74.2,4.8),(75.4,5.0)],NEG,.36); torno(l,54,[(68.6,.9),(69.6,1.1),(70.2,2.4),(72,4.0),(73.8,4.5)],ORO,.34)
    i=l.reduce(.35); pixel(i,'CAJA',66,17,['ffffff','ffe890','ffb428'],'1c0428'); [dibu(i,PESO,round(x)-3,round(y)-4,{'o':'ffe48a'}) for x,y in MED]; return con_suelo(i,6,125,104,5,140)
def botellon(l,x,y,k,t,h):                                       # botellas de siluetas distintas
    P=[[(0,.9),(.05,1.0),(.30,.95),(.42,2.7),(.98,2.8),(1,2.4)],[(0,1.2),(.08,1.2),(.12,.9),(.36,1.1),(.55,2.4),(.80,2.9),(.97,2.6),(1,2.0)],[(0,1.5),(.10,1.6),(.14,1.1),(.26,1.2),(.34,3.0),(.95,3.0),(1,2.7)],[(0,.8),(.22,.8),(.46,2.0),(.62,1.6),(.80,2.5),(1,2.3)]][t%4]
    torno(l,x,[(y-h+a*h,r_) for a,r_ in P],k,.26,None,1); w=P[-2][1]*.92; m=(np.abs(l.X-x)<w)&(l.Y>y-h*.42)&(l.Y<y-h*.16); l.pinta(m,ramp(['fffaf0','f4e4c4','c8a878'],.1+.5*(l.X-x+w)/(2*w))); l.pinta(m&(np.abs(l.Y-y+h*.29)<.6)&(np.abs(l.X-x)<w*.55),k[3]); l.pinta((np.abs(l.X-x)<P[0][1]+.2)&(l.Y>y-h-.3)&(l.Y<y-h+1.4),ramp(ORO,.3))
def repisa():                                                    # barra iluminada de tres arcos
    l=L(150,80); X,Y=l.X,l.Y; cx=75; au=np.abs(X-cx)
    # cuerpo de nogal con copete ondulado
    yt=16.5-11*np.exp(-(au/30.)**2.6)+4.0*suave(34,64,au)-2.8*suave(62,69,au); m=(au<69)&(Y>yt)&(Y<76); d=np.maximum(np.maximum(yt-Y,au-69),Y-76); l.relieve(m,NOG,.35*veta(X,Y,8,0)+domo(d,2.0),.50+.10*(X-cx)/69,.3); l.relieve(m&(d>-2.4)&(Y<40),ORO,filete(d,-1.2,1.3),.36,.3)
    for c0,w,y0 in((-44.5,19,23.5),(0,23,19.5),(44.5,19,23.5)):
        x=X-cx-c0; arc=np.where(Y<y0+w*.55,np.hypot(x,(Y-y0-w*.55)*1.75)-w,np.abs(x)-w); z=np.maximum(arc,Y-71.5); l.relieve(m&(z<1.7),ORO,filete(z,.7,1.1),.36,.3); g=m&(z<0)
        t=.06+.60*np.hypot(x/w*.75,(Y-44)/34); l.pinta(g,ramp(['c8fbff','58d8f4','2c84d0','43389c','241050'],t)); l.som(g&(z>-1.7),.55); [l.luz(g&(np.abs(x-Y*.55+30+q*15)<(1.8,.7,1.1)[q]),'ffffff',.22) for q in range(3)]
    for c0 in(-65.8,-24.2,24.2,65.8):                            # pilastras torneadas
        if abs(c0)<60: torno(l,cx+c0,[(36,2.9),(38,2.6),(40,1.7),(52,2.1),(66,1.9),(68,2.7),(72,3.1)],ORO,.30,lambda a,y:(.18*np.sin(a*2+y) if 41<y<66 else 0))
        H=np.zeros(l.A.shape); acanto(l,H,cx+c0,37 if abs(c0)<60 else 34,-math.pi/2,9,3.4,4); l.relieve(H>.2,ORO,H,.36,.3)
    import random; R=random.Random(6); cols=[ESM,NAJ,ROJ,CEL,MAG,LIM,VIO,CRO]
    for y,h in((47.6,15.5),(69.4,18)):
        for c0,w in((-44.5,18),(0,22),(44.5,18)):
            x=cx+c0-w+3.2; i=0
            while x<cx+c0+w-2: H_=h*(.78+.22*R.random())*(.86 if abs(c0)>9 and y<50 and abs(x-cx-c0)>13 else 1); botellon(l,x,y,cols[(R.randint(0,7))],R.randint(0,3),H_); x+=5.9+.7*R.random(); i+=1
            g=(np.abs(X-cx-c0)<w)&(Y>y)&(Y<y+2.6); l.pinta(g,ramp(['ffffff','bff4ff','58b8e0','1c5490'],(Y-y)/2.6)); l.brillo(cx+c0,y+4,w,5,'80f0ff',.30)
    d=cartela(X,Y,45,1.5,105,21.5); l.som(cartela(X-1,Y-1.6,45,1.5,105,21.5)<0,.45); l.relieve(d<0,ORO,filete(d,-1.3,1.4),.36,.3); l.pinta(d<-2.5,ramp(['4a1c78','240c44','0e0420'],.1+.8*(Y-3)/17)); l.brillo(75,11.6,27,8,'40d8ff',.34)
    H=np.zeros(l.A.shape); [acanto(l,H,cx+s*30,10.8,0 if s>0 else math.pi,19,4.6,5,1.,s*.45) for s in(-1,1)]; l.relieve(H>.25,ORO,H,.34,.3)
    i=l.reduce(.3); pixel(i,'BARRA',75,8,['ffffff','b8f8ff','40d0f8'],'0a1c40'); return i
def barra():                                                     # meson de jugos: terciopelo acanalado, abanicos dorados y apoyapies
    l=L(150,116); X,Y=l.X,l.Y; cx=75
    U,sx,dd,hh,y1,m=mostrador(l,3,147,72,82,109.2,0,8); vy=dd*hh
    p=5.4; h=1.9*np.sqrt(np.abs(np.sin(math.pi*sx/p))); l.relieve(m,ESM,h,.52+.14*U+.10*dd,.25)
    for q in range(5):                                           # abanicos en relieve
        c0=(q-2)*27; x=sx-c0; y=vy-hh+5.6; rr=np.hypot(x,y); a=np.arctan2(-y,x); an=m&(y<0)&(rr<11.5+.8*np.abs(np.cos(a*8))); hh2=1.6*np.sqrt(np.abs(np.sin(a*8)))*(rr>3.4)+filete(rr,11.4,1.0)+1.6*(rr<3); l.som(m&(y<1)&(rr<13.2),.62); l.relieve(an,ORO,hh2,.40+.12*U,.28); l.relieve(an&(rr>4)&(rr<8.6)&(np.abs(np.sin(a*8))>.45),ROJ,hh2,.45+.1*U,.28)
    zc=m&(vy>hh-5.2); l.relieve(zc,NOG,filete(vy,hh-2.6,2.7)+.3*veta(X,Y,2),.50+.12*U,.3); l.pinta(m&(vy>hh-6)&(vy<=hh-5.1),ramp(ORO,.35+.2*U))
    tapa(l,3,147,72,y1,1.6,MAR,7); l.som(m&(vy>3.2)&(vy<6.6),.5); l.luz(m&(vy>3.2)&(vy<9.5),'70f0ff',.55)
    for q in(-60,-20,20,60): H=np.zeros(l.A.shape); xx=cx+q; e=8*(1-math.sqrt(1-abs(q/72)**2.2*.97)); trazo(l,H,curva([(xx,99-e),(xx+.4,104.4-e),(xx,106.4-e)]),1.2); l.relieve(H>.2,ORO,H,.4,.3)
    H=np.zeros(l.A.shape); trazo(l,H,[(3.5+t*.5,106.2-8*(1-math.sqrt(1-abs((3.5+t*.5-75)/72)**2.2*.97))) for t in range(287)],1.35); l.relieve(H>.25,ORO,H,.36,.32)
    # sobre la barra: jugo natural, vasos, papas fritas, limones y servilletas
    x=20; torno(l,x,[(73,3.4),(74,4.4),(76.5,4.8)],CRO,.34); torno(l,x,[(57,4.6),(60,5.2),(71,4.8),(73,3.6)],['fff4c0','ffc040','f58a18','b85008','6a2a04'],.30,lambda a,y:-.06*np.sin(y*1.7+a*3)); torno(l,x,[(53.6,1.0),(54.6,2.6),(56,4.4),(57.2,5.0)],CRO,.30); bolita(l,x,53.2,1.3,ORO); l.luz((np.abs(X-x+2.6)<.7)&(Y>60)&(Y<71),'ffffff',.8); torno(l,x+1.4,[(73.6,1.0),(75,1.2)],ORO,.3)
    for i,k in enumerate((['ffe0d8','ff7a5a','e03828','8c1410'],['fff4c8','ffcc48','f09418','a05408'],['ecffd0','b0e860','60b030','2c6818'])): vasito(l,33+i*6.4,79.4-(i%2)*2.2,k,8,2.2)
    torno(l,104,[(75,7.6),(77.4,7.0),(79.2,4.4),(80.2,4.6)],ROJ,.34,lambda a,y:.14*(np.sin(a*9)>.2)); pega(l,comida('44_frenchfries'),95.6,62.4,16.8,15.8)
    torno(l,124,[(75.4,5.6),(77.6,5.0),(79.4,3.2)],CRO,.36); [bolita(l,120.6+i%3*3.2,75-(i//3)*2.6+(i%2)*.7,2.2,LIM if i%2 else ['fffcc0','ffe040','e8a818','8c5c08']) for i in(0,1,2,3,4)]
    vasito(l,136,77.4,['f4ffff','a8ecff','50b8e0','1c5c8c'],8,2.2)
    return con_suelo(l.reduce(.35),5,144,108,5,140)
def silla(cara,ks=VIO):                                          # sillon bajo de salon: respaldo enrollado, brazo con voluta y patas de garra
    l=L(40,64); Y=l.Y; f=1 if cara=='este' else -1; X=l.X if f==1 else 40-l.X; xx=lambda x: x if f==1 else 40-x; Z=lambda:np.zeros(l.A.shape); P_=lambda pts:[(xx(a),b) for a,b in pts]
    for x0,x1,y1 in((13,11.5,52.6),(28.5,30.5,52.6)): pata_garra(l,xx(x0),43,xx(x1),y1,ORO,1.3)
    # respaldo: lomo curvo que se enrolla arriba
    esp=8.2-3.4*np.sin((Y-6)/34*math.pi*.9)+0*Y; dela=17.4-2.6*np.cos((Y-8)/30*math.pi)-.6; m=(Y>8.5)&(Y<44)&(X>esp)&(X<dela+2.0*suave(30,42,Y)); d=np.maximum(esp-X,X-dela-2.0*suave(30,42,Y)); l.relieve(m,ks,domo(d,4.2)+1.0*np.abs(np.sin((Y-9)/5.4*math.pi))**.45*(X>esp+3.2),.50,.27); l.pinta(m&(np.abs(d+2.6)<.55)&(X<(esp+dela)/2),ramp(ORO,.34))
    for q in range(5): bolita(l,xx(12.4+.6*q*.4),12.2+q*5.4+2.6,.95,ORO)
    H=Z(); trazo(l,H,[(xx(12.2),8.8)],4.9); l.relieve(H>.3,ks,H,.40,.24); H=Z(); trazo(l,H,espiral(xx(12.2),8.8,3.4,0,1.5,f,50),.8,.6); l.relieve(H>.2,ORO,H,.32,.3)
    # asiento mullido con vivo dorado y faldon
    m=caja(X,Y,9.4,36.5,33.4,46.8,3.6)<0; d=caja(X,Y,9.4,36.5,33.4,46.8,3.6); l.relieve(m,ks,domo(d,2.6)+.8*np.abs(np.sin((X-9)/5*math.pi))**.45*(Y>40),.60,.25); l.relieve(m&(np.abs(Y-46.0)<1.0),ORO,filete(Y,46,1.0)+.3*np.sin(l.X*2),.36,.3)
    d=ola(X,Y,10.5,31.0,33.6,40.4,.02,2,2.8); m=d<0; l.som(ola(X,Y-1.3,10.5,31.0,33.6,40.4,.02,2,2.8)<0,.55); l.relieve(m,ks,domo(d,3.4)*1.1+.35*np.sin(l.X*1.1+Y*.6),.34,.27); l.pinta(m&(np.abs(Y-37.4-.8*np.cos((X-22)/12*1.5))<.5),ramp(ks,.9))
    # brazo del lado que se ve
    H=Z(); trazo(l,H,P_(curva([(13.5,27.6),(19,26.2),(25,27.0),(29.4,28.4)],24)),2.5,2.6); trazo(l,H,P_(curva([(29.4,29),(29.8,34),(28.6,40)],16)),1.7,1.4); l.som(np.roll(H,(6,3),(0,1))>.3,.62); l.relieve(H>.3,ks,H,.42,.27); H=Z(); trazo(l,H,espiral(xx(29.4),28.4,2.5,0,1.4,f,40),.75,.5); trazo(l,H,P_(curva([(30.6,31.4),(31.0,35),(29.8,40)],16)),.6); l.relieve(H>.2,ORO,H,.32,.3)
    for x0,x1,y1 in((10,7.4,57.2),(31.6,33.6,57.2)): pata_garra(l,xx(x0),45.6,xx(x1),y1,ORO,1.8)
    return con_suelo(l.reduce(.38),7,33,57,4,130)
P=dict(silla_este=lambda:silla('este'),silla_oeste=lambda:silla('oeste'),taburete1=lambda:taburete(TER,ORO),taburete2=lambda:taburete(VIO,ORO),poste=poste,mesita=mesita,caja=caja_casino,repisa=repisa,barra=barra)
if __name__=='__main__':
    for n in sys.argv[1:] or P: P[n]().save(SAL+f'casino_peso_perdido_{n}.png'); print(n)
