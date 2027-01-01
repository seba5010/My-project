# Muebles de la sala del pool, version 2. Mismo lienzo y mismo punto de apoyo que las piezas instaladas.
from motor import *
def mesa(seed,juego):                                              # 168x132, pie en 124
    W,H,by=168,132,124; L=Li(W,H,seed); X,Y,g=L.X,L.Y,L.g; cx=83.5
    # patas traseras, despues faldon, despues patas delanteras
    for x in(60,107): L.torno(x,[(100,5),(104,5),(106,3.2),(108,4.6),(110,3.4),(114,2.6),(116,3.6),(117,3.2)],NOGA,t=.62,k=.5)
    ve=veta(W,H,g); vv=veta(W,H,g,1)
    u=(X-cx)/78; per=(1-np.abs(np.cos((X-cx)*math.pi/46)))        # faldon tallado: tres arcos y broche al medio
    fondo=100.5-4.0*np.abs(np.cos((X-cx)*math.pi/47))**1.6+6.5*np.exp(-((X-cx)/9)**2)+8*np.exp(-((np.abs(X-cx)-65)/11)**4)-26*np.clip(np.abs(u)-.93,0,1)
    m=(Y>=84)&(Y<=fondo)&(np.abs(X-cx)<=77.6-.25*np.maximum(0,Y-96)); e=fondo-Y
    h=perfil(e,(0,0),(1.5,1.6),(3,1.9),(4.2,1.0),(6,1.0),(40,1.0))+1.0*np.sin(np.clip((Y-88)/4,0,1)*math.pi)
    h=h+.8*np.exp(-((e-7.5)/1.4)**2)*np.cos((X-cx)*.62); L.vol(m,h,NOGA,t=.40,k=.8,extra=.10*ve+.006*(Y-88),esp=.35,pot=30)
    for s in(-1,1):                                                # volutas talladas a cada lado del broche
        for q in range(60): a=q/60*7.2; rr=5.4*(1-q/72); x=cx+s*(22+rr*math.cos(a)); y=95.2+rr*.62*math.sin(a); L.px(round(x),round(y),'d8a878' if math.sin(a)<0 else '2e170c')
    d=caja(X,Y,cx,97,8.5,5.6,5); L.vol(d<=0,perfil(-d,(0,0),(1.6,1.8),(2.6,.8),(9,1.0)),LATO,t=.36,k=.8,esp=.5); L.txt('8',cx-1.5,94,'301a06',None,L3)
    for x in(19,148):                                              # patas torneadas con bulbo gajeado y pie de bronce
        L.torno(x,[(99,7),(103,7.2),(104,5.0),(105.5,6.4),(107,4.4),(110,7.2),(113,7.4),(116,4.6),(117.5,3.4),(118.5,5.0),(119.5,4.6)],CAO,t=.44,k=.72,esp=.5,pot=26,suave=.7,estrias=0)
        L.torno(x,[(108,5.4),(110.5,7.4),(113,7.4),(115,5.4)],CAO,t=.44,k=.7,esp=.4,estrias=13,suave=.6)
        L.torno(x,[(119,4.6),(120,5.6),(122,6.2),(124,5.2)],LATO,t=.40,k=.8,esp=.7)
        q=caja(X,Y,x,98.5,7.4,4.4,1.6); L.vol(q<=0,perfil(-q,(0,0),(1.4,1.4),(2.4,.7),(9,.9)),CAO,t=.36,k=.8,extra=.08*vv); [L.px(x+a,98+b,k) for a,b,k in((0,-1,'ffe698'),(-1,0,'eebc48'),(1,0,'8a5a18'),(0,1,'8a5a18'),(0,0,'fffbe0'))]
    # tablero: marco de moldura redonda, inglete en las esquinas
    d=caja(X,Y,cx,47.8,78,40.2,13); e=-d; m=e>=0; dx,dy=np.minimum(X-5,162-X),np.minimum(Y-8,88-Y); hor=dy<dx; v=np.where(hor,ve,vv)
    h=perfil(e,(0,0),(1.5,2.6),(3.4,3.8),(5,4.2),(8,4.2),(10,3.6),(12,2.0),(13,1.6),(60,1.6)); L.vol(m,h,CAO,t=.40,k=.62,extra=.11*v+.05*(X/W),esp=.45,pot=34)
    q=m&(np.abs(e-4.6)<.55); L.mul(q,np.full((H,W),.70)); q=m&(np.abs(e-5.6)<.5)&((X+Y)%2<1.5); L.plano(q,LATO,t=.30,extra=.25*(X/W))
    # banda de goma y pano
    x0,x1,y0,y1=20,147,19,77; dx,dy=np.minimum(X-x0,x1-X),np.minimum(Y-y0,y1-Y); den=np.minimum(dx,dy); b=(den<0)&(np.minimum(dx,dy*1.0)>=-5.2)&(dx>=-5.4)&(dy>=-4.6)
    lado=dx<dy; arr=np.where(lado,X<cx,Y<48); L.plano(b,PAN,t=.0,extra=np.where(arr,.42+.045*den,.20-.035*den)*1.0+.05*np.where(lado,X>cx,0))
    q=b&(den>=-1.2); L.mul(q,np.where(arr,.70,1.18)[...,None]*np.ones(3)); q=b&(den<-3.6); L.mul(q,np.where(arr,1.12,.80))
    pa=den>=0; lz=np.exp(-(((X-58)/36)**2+((Y-42)/24)**2))+np.exp(-(((X-109)/36)**2+((Y-42)/24)**2)); L.plano(pa,PAN,t=.60,extra=-.34*lz+.035*ruido(W,H,3,3,g)+.03*((X+Y)%3==0)+.10*np.hypot((X-cx)/70,(Y-48)/32)**3,ruido=.012)
    for j,k in enumerate((.60,.74,.88)): L.mul(pa&(Y==y0+j),np.full((H,W),k)); L.mul(pa&(X==x0+j),np.full((H,W),k+.06))
    L.mul(pa&(X==52),np.full((H,W),1.13)); 
    for tx in(18.5,83.5,148.5):                                    # troneras: cantonera de bronce, aro de cuero, hueco con red
        for ty,s in((17.6,-1),(78.6,1)):
            u,v=X-tx,(Y-ty)*1.18; R=np.hypot(u,v); an=np.arctan2(v,u); esq=tx!=83.5; sx=-1 if tx<83 else 1
            fu=(u*sx+v*s>-1.5) if esq else (v*s>1.0)
            q=(R<=7.8)&fu; L.vol(q,perfil(R,(4.8,.2),(5.8,1.8),(6.8,1.9),(7.8,.2)),LATO,t=.38,k=.8,esp=.6)
            q=R<=5.6; L.luz(q,-u/6,-v/6,np.ones_like(u),NEGR,t=.30,k=.5,extra=.12*(np.sin(an*9)>.2)); q=R<=4.4; L.plano(q,NEGR,t=.93,extra=-.22*((u-v).astype(int)%3==0)*(v>0)-.05*(v>1))
            L.px(round(tx+(sx*5 if esq else -6)),round(ty+s*5-(0 if esq else s*2)),'fffbe0')
    for q in(1,2,3):                                               # rombos de nacar con filo
        for x in(round(18.5+65*q/4),round(83.5+65*q/4)):
            for y in(12,83): [L.px(x+a,y+b,k) for a,b,k in((0,-1,'ffffff'),(-1,0,'eaf4ff'),(0,0,'ffffff'),(1,0,'b0a4cc'),(0,1,'a898c4'),(1,1,'3e180d'))]
        y=round(18+60*q/4); [L.px(x+a,y+b,k) for x in(10,157) for a,b,k in((0,-1,'ffffff'),(-1,0,'eaf4ff'),(0,0,'ffffff'),(1,0,'b0a4cc'),(0,1,'a898c4'))]
    def pon(x,y,n,gi=0): q=((X-x-1.6)/3.4)**2+((Y-y-2.2)/2.0)**2; L.mul(q<1,np.full((H,W),.58)); return x,y,n,gi
    if juego==0:
        o=[1,9,2,10,8,3,11,4,12,5,13,6,14,7,15]; B=[]; n=0
        for q in range(5):
            for j in range(q+1): B.append((108+q*5.1,47+(j-q/2)*5.9,o[n],n)); n+=1
        B.append((52,47,0,0))
    else:
        B={1:[(38,34,3,0),(66,62,10,1),(92,33,5,2),(104,37,2,0),(123,30,0,0),(112,52,1,0),(60,44,12,.6)],2:[(48,52,0,0),(72,38,12,.4),(110,32,6,0),(96,60,14,.8),(125,63,3,0),(42,30,9,.2),(118,46,1,0)],3:[(40,44,11,.5),(62,30,3,0),(88,46,4,0),(112,52,12,1),(130,62,2,0),(127,34,0,0),(74,58,5,0)]}[juego]
    for b_ in sorted([pon(*b_) for b_ in B],key=lambda q:q[1]): bolita(L,b_[0],b_[1],b_[2],2.8,b_[3],0)
    if juego==1: taco(L,30,75,104,60,pal_de('7a2034'))
    if juego==2: taco(L,34,92,82,46,pal_de('1c5a8c'))
    if juego==3: taco(L,140,80,84,64,pal_de('2c6a30'))
    for a,bb,k in((0,0,'8ae0ff'),(1,0,'5ab4ec'),(2,0,'5ab4ec'),(0,1,'2c80c8'),(1,1,'2468a8'),(2,1,'184a7c'),(0,2,'e8b030'),(1,2,'c08a28'),(2,2,'8a5a18')): L.px(68+a,83+bb-1,k)
    # lampara de dos pantallas de vidrio, colgada sobre la mesa
    f0=L.A.copy()
    for x in(58,109):
        for y in range(0,3): L.px(x,y,'c08a28' if y%2 else 'ffe698')
    q=(np.abs(Y-3)<=1)&(np.abs(X-cx)<=36); L.luz(q,X*0,(Y-3)*.9,X*0+.6,LATO,t=.38,k=.7,esp=.5)
    for x in(46.5,120.5): L.bola(x,3,1.9,LATO)
    for x in(58,109):
        L.torno(x,[(2,2),(4,2.4),(5,2.0),(6,4.5),(8,8.2),(11,11.4),(13,13.0),(14,13.6)],VERD if x<80 else VERD,t=.36,k=.62,esp=.8,pot=18,estrias=11,suave=.8,extra=-.012*(Y-4))
        q=(np.abs(Y-14.6)<=.7)&(np.abs(X-x)<=13.6); L.plano(q,LATO,t=.18,extra=.3*(X-x+13)/27); d=((X-x)/12.4)**2+((Y-15)/2.6)**2; q=(d<=1)&(Y>=15.5); L.tinta(q,'fff8d0'); L.tinta(q&(np.abs(X-x)>9),'ffdc80')
    L.bola(cx,4,3.4,NEGR,esp=1,t=.5); L.px(cx-.5,4,'ffffff'); L.px(cx-.5,3,'ffffff')
    L.contorno(.62,.86); L.sombra(83.5,113,80,15,175,.55); L.sombra(83.5,120,84,9,120); return L
def sofa(ks=CUER):                                                 # 104x54, pie en 49: capitone, brazos enrollados, cojines hundidos
    W,H,by=104,54,49; L=Li(W,H,23); X,Y,g=L.X,L.Y,L.g; cx=51.5; ar=.05*ruido(W,H,7,4,g)+.03*ruido(W,H,2.4,2,g)
    for x in(12,51.5,91): L.torno(x,[(39,3.6),(41,3.8),(42,2.4),(43,3.2),(45,2.6),(47,1.7),(48,2.2),(49,2.0)],NOGA,t=.42,k=.7,esp=.4)
    for x in(12,51.5,91): L.torno(x,[(47,1.9),(48,2.6),(49,2.2)],LATO,t=.38,esp=.7)
    top=5+4.2*np.abs((X-cx)/42)**2.6-1.9*np.cos((X-cx)/42*math.pi*1.0)**2*(np.abs(X-cx)<42)+0.6   # respaldo curvo
    m=(Y>=top)&(Y<30)&(np.abs(X-cx)<=44); e=Y-top; h=perfil(e,(0,0),(1,1.7),(2.6,2.9),(4.4,2.7),(5.6,1.7),(40,1.7))
    BO=[(cx+i*10.4+(5.2 if j else 0),12.4+j*6.2-1.4*math.cos((i*10.4)/42*math.pi)) for j in(0,1) for i in range(-3,4) if abs(cx-51.5+i*10.4+(5.2 if j else 0))<36]
    D=np.min([np.hypot(X-a,(Y-b)*1.25) for a,b in BO],axis=0); h=h+np.where(e>4.6,2.6*(1-np.exp(-(D/3.6)**2)),0)
    for a,b in BO:                                                 # pliegues en rombo entre boton y boton
        for s_ in(-1,1): t,d,_=seg(X,Y,a,b,a+s_*5.2,b+6.2); h=h-1.0*np.exp(-(d/.8)**2)*((t>0)&(t<1)); t,d,_=seg(X,Y,a,b,a+s_*5.2,b-6.2); h=h-1.0*np.exp(-(d/.8)**2)*((t>0)&(t<1))*(e>4.6)
    L.vol(m,h,ks,t=.40,k=.62,extra=ar+.006*(Y-8),esp=.6,pot=14,cesp='ffd8d0')
    for a,b in BO: L.px(round(a),round(b),'ffe0b0'); L.px(round(a),round(b)+1,'4a0a18')
    L.mul((Y>=23)&(Y<=26)&(np.abs(X-cx)<40),.55+.12*(26-Y))
    for i in range(3):                                             # tres cojines gordos, hundidos al medio, con vivo cosido
        c0=cx+(i-1)*26.2; hw=12.9; u=(X-c0)/hw; tp=25.6+1.5*(1-np.abs(u)**2.2)*(.9 if i!=1 else 1.25); ba=36.6+.9*(1-np.abs(u)**3); m=(np.abs(u)<=1-.10*np.clip(np.abs(Y-31)/6,0,1)**6)&(Y>=tp)&(Y<=ba)
        v=(Y-tp)/(ba-tp); h=3.4*np.clip(1-np.abs(u)**5,0,1)*np.sin(np.clip(v,0,1)*math.pi)**.45-1.3*np.exp(-(u/.5)**2-((v-.22)/.2)**2); q=np.abs(np.sin(u*9+i+v*2))*np.clip(np.abs(u)-.55,0,1)*1.4
        L.vol(m,h+q,ks,t=.30,k=.62,extra=ar+.16*np.clip(v-.45,0,1),esp=.55,pot=14,cesp='ffd8d0'); L.mul(m&(np.abs(u)>.90),np.full((H,W),.62)); L.plano(m&(np.abs(Y-32)<.5),ks,t=.16,extra=.18*(X%2)); L.mul(m&(np.abs(Y-33)<.5),np.full((H,W),.66))
    m=(Y>=37)&(Y<=41.4+1.0*np.cos((X-cx)*math.pi/19.75))&(np.abs(X-cx)<=42); L.vol(m,perfil(Y,(37,0),(38.4,1.4),(40,1.5),(42.5,0)),ks,t=.52,k=.6,extra=ar)
    [ (L.px(x,39,'ffe698'),L.px(x,40,'8a5a18')) for x in range(20,85,4)]
    for s in(-1,1):                                                # brazo enrollado: frente en voluta y largo del brazo
        c0=cx+s*41; m=(np.abs(X-c0)<=7.6-.9*np.sin(np.clip((Y-24)/17,0,1)*math.pi))&(Y>=20)&(Y<=42.4); L.vol(m,perfil(np.abs(X-c0),(0,2.6),(4,2.4),(7,.6),(8,0)),ks,t=.42,k=.7,extra=ar+.008*(Y-22),esp=.3,pot=14)
        R=np.hypot(X-c0,(Y-21)*1.12); m=R<=8.4; L.vol(m,perfil(R,(0,2.4),(2,2.2),(3,1.1),(4.6,2.4),(6.4,2.6),(8.6,0)),ks,t=.38,k=.78,extra=ar,esp=.6,pot=16,cesp='ffd8d0')
        for q in range(16): a=q/16*6.283; L.px(round(c0+6.4*math.cos(a)),round(21+5.6*math.sin(a)),'ffe698' if math.sin(a+.7)<.2 else '8a5a18')
        for q in range(22): a=-1.2+q/22*8.6; rr=4.4*(1-q/27); L.px(round(c0+s*rr*math.cos(a)),round(21+rr*.9*math.sin(a)),'5a0c1c')
        for y in range(29,41,3): L.px(round(c0-6.6+.9*math.sin((y-24)/17*math.pi)),y,'ffe698'); L.px(round(c0+6.4-.9*math.sin((y-24)/17*math.pi)),y,'c08a28')
    L.contorno(.58,.88); L.sombra(cx,47.5,50,6,165); return L
def taburete(ks,seed):                                             # 30x40, pie en 35: butaca de barra con respaldo bajo y patas abiertas
    W,H,by=30,40,35; L=Li(W,H,seed); X,Y,g=L.X,L.Y,L.g; cx=14.5
    def pata(x0,y0,x1,y1,p,t0): t,d,_=seg(X,Y,x0,y0,x1,y1); m=(t>=0)&(t<=1)&(np.abs(d)<=1.6-.3*t); L.plano(m,p,t=t0,extra=.26*(-d)/1.3); q=m&(t>.88); L.plano(q,LATO,t=.35,extra=-.2*d)
    for s in(-1,1): pata(cx+s*5,20,cx+s*6.2,30.5,NOGA,.66)
    a=((X-cx)/8.0)**2+((Y-27.5)/2.6)**2; b=((X-cx)/6.3)**2+((Y-27.5)/1.4)**2; L.plano((a<=1)&(b>1)&(Y<27.8),LATO,t=.55)
    for s in(-1,1): pata(cx+s*6.4,22,cx+s*10.4,35,NOGA,.34)
    L.plano((a<=1)&(b>1)&(Y>=27.8),LATO,t=.18,extra=.02*(X-6))
    for x in(cx-7.5,cx+7.5): L.torno(x,[(8,1.0),(17,1.0)],LATO,t=.40,k=.7)
    u=(X-cx)/10.8; top=2.2+3.4*np.abs(u)**2.6; ba=9.4+1.8*np.abs(u)**2; m=(np.abs(u)<=1)&(Y>=top)&(Y<=ba); v=(Y-top)/(ba-top); h=2.6*np.sin(np.clip(v,0,1)*math.pi)**.5*np.clip(1-np.abs(u)**6,0,1)-1.2*(np.exp(-((np.abs(u)-.36)/.10)**2)); L.vol(m,h,ks,t=.46,k=.66,extra=.10*np.abs(u)+.02*ruido(W,H,3,3,g),esp=.5,pot=16)
    # asiento: cara de arriba acolchada, canto gordo con vivo y aro de bronce
    yc=16.0; rx,ry=11.6,4.0; u=np.clip((X-cx)/rx,-1,1); fr=yc+ry*np.sqrt(1-u*u); m=(np.abs(X-cx)<=rx)&(Y>=yc)&(Y<=fr+4.6); v=np.clip((Y-fr)/4.6,0,1)
    L.luz(m,u*.9,(v-.35)*1.5,np.sqrt(1-u*u)+.35,ks,t=.60,k=.55,extra=.14*(np.abs(np.sin(np.arcsin(u)*4))<.16),esp=.2,pot=14)
    q=m&(Y>=fr+3.0); L.plano(q,LATO,t=.18,extra=.36*(u+1)/2); q=m&(Y>=fr+4.0); L.plano(q,LATO,t=.74)
    d=((X-cx)/rx)**2+((Y-yc)/ry)**2; m=d<=1; a=np.arctan2((Y-yc)/ry,(X-cx)/rx); h=2.2*np.clip(1-d,0,1)**.5-1.3*np.exp(-d/.08); L.vol(m,h,ks,t=.22,k=.5,extra=.02*ruido(W,H,3,2,g)+.13*np.exp(-((np.sin(a*3))/.20)**2)*(d<.66)*(d>.06),esp=.5,pot=14)
    q=(np.sqrt(d)>.86)&m; L.plano(q,ks,t=.10,extra=.38*(Y>yc+1)*0+.12*u); q=(np.sqrt(d)>.74)&(np.sqrt(d)<=.86); L.plano(q,ks,t=.42); L.px(14,16,LATO[1]); L.px(15,16,LATO[3])
    L.contorno(.55,.86); L.sombra(cx,33.5,13.5,4.6,160); return L
def botella(L,x,y,k,alto=13,r=2.4,et='fffaf0',tapa=LATO):         # botella torneada: cuerpo, hombro, cuello, etiqueta
    m=L.torno(x,[(y-alto,1.0),(y-alto*.62,1.05),(y-alto*.46,r),(y-1,r),(y,r-.5)],k,t=.42,k=.8,esp=.9,pot=20); L.torno(x,[(y-alto-1,1.2),(y-alto+.6,1.2)],tapa,t=.35)
    if et: q=m&(L.Y>=y-alto*.40)&(L.Y<=y-alto*.14); L.plano(q,[et,et,'c8bca4','8a7c68'],t=.1,extra=.09*(L.X-x+r))
def vasito(L,x,y,k,alto=8,r=2.6): m=L.torno(x,[(y-alto,r+.5),(y,r-.3)],['ffffff','e8f8ff','b8dcec','8ab4c8','5a8498'],t=.3,k=.6,esp=.9); q=m&(L.Y>y-alto*.72)&(L.Y<y); L.torno(x,[(y-alto*.72,r+.1),(y-1,r-.4)],pal_de(k),t=.36,k=.6,esp=.6); L.plano(m&(L.Y<=y-alto),['ffffff','d8f0fc'],t=.3)
def meson():                                                       # 150x94, pie en 88: barra abombada con puertas talladas, riel y cosas encima
    W,H,by=150,94,88; L=Li(W,H,21); X,Y,g=L.X,L.Y,L.g; cx=75; vv=veta(W,H,g,1); ve=veta(W,H,g)
    u=(X-cx)/71.5; ba=87.4-1.0*np.abs(u)**5; m=(np.abs(u)<=1)&(Y>=36)&(Y<=ba); L.vol(m,-1.2*np.abs(X-cx)/12+0*X,PETR,t=.50,k=.4,extra=.08*vv+.10*u+.0035*(Y-38))
    # zocalo y dos puertas a los lados, broche tallado al medio
    q=m&(Y>=80); L.vol(q,perfil(Y,(80,0),(81.5,1.4),(83,.5),(90,.5)),NOGA,t=.52,k=.7,extra=.10*ve+.08*u)
    for c0,hw in((24,15.5),(126,15.5),(75,27)):
        arc=43.5+(6.0 if hw<20 else 5.0)*np.clip(np.abs((X-c0)/hw),0,1)**2.2; e=np.minimum(np.minimum(hw-np.abs(X-c0),Y-arc),78-Y); q=e>=0; h=perfil(e,(0,0),(1.4,1.8),(2.4,.2),(4.2,.2),(6.4,1.9),(60,1.9)); L.vol(q,h,PETR,t=.42,k=.82,extra=.08*vv+.05*u,esp=.3,pot=20)
    for x in(45,105):                                              # columnitas torneadas
        L.torno(x,[(39,3.8),(41,3.8),(42,2.4),(44,3.0),(47,2.2),(58,2.9),(70,2.3),(73,3.0),(75,2.4),(77,3.8),(80,3.8)],LATO,t=.40,k=.72,esp=.7,estrias=8,suave=.8)
    for x in(6.6,143.4): L.torno(x,[(39,3.6),(41,3.6),(42,2.4),(46,3.0),(60,2.6),(74,3.0),(76,2.2),(78,3.6),(84,3.6)],CAO,t=.44,k=.7,esp=.5)
    for x in(35,115): L.bola(x,62,2.2,LATO); L.px(x,65,'0c3839'); L.px(x+1,65,'0c3839')
    for a,b in((57,93),(93,57)):                                   # broche: tacos cruzados y laurel, con la ocho
        taco(L,a,75,b,48,pal_de('7a2034'),1.5,.8,2)
    for s in(-1,1):
        for q in range(7):                                         # hojas de laurel de bronce
            an=2.2-q*.36; x,y=cx+s*(12.6*math.sin(an)),62+11.2*math.cos(an)*-1*-1; b=an+.9; t,d,_=seg(X,Y,x,y,x+s*5*math.sin(b),y+5*math.cos(b)); L.vol((t>0)&(t<1)&(np.abs(d)<1.5*np.sin(np.clip(t,0,1)*math.pi)**.7),1.2-np.abs(d),LATO,t=.38,k=.7)
    bolita(L,75,61.5,8,7.6,0,0); d=(X-75.5)**2+(Y-61)**2; L.tinta(d<=10.5,'fffaf0'); L.txt('8',74,59,'14141a',None,L3); L.px(70,56,'ffffff'); L.px(71,56,'ffffff'); L.px(70,57,'ffffff')
    q=(np.abs(Y-83.6)<=1.2)&(np.abs(X-cx)<=66); L.luz(q,X*0,(Y-83.6)*.9,X*0+.6,LATO,t=.36,k=.7,esp=.6); [L.torno(x,[(80,1.6),(82,2.4),(85,2.4),(86,1.6)],LATO,t=.4,esp=.6) for x in(18,56,94,132)]
    # cubierta de tabla gruesa con canto redondo
    q=(Y>=26.6+1.2*np.abs(u)**6)&(Y<=33.6)&(np.abs(X-cx)<=73.6); L.plano(q,ROB,t=.26,extra=.16*ve+.018*(Y-27)+.05*u); L.suma(q&(np.abs(X-30-(33-Y)*2.2)<5),'fff8e0',.22); L.suma(q&(np.abs(X-120-(33-Y)*2.2)<3),'fff8e0',.18)
    q=(Y>=33.5)&(Y<=39.4)&(np.abs(X-cx)<=74.4-.35*np.abs(Y-36)**1.5); L.luz(q,.25*u,(Y-35.6)*.42,X*0+.8,ROB,t=.40,k=.8,extra=.13*ve,esp=.5,pot=20)
    for j in range(4): L.mul((np.abs(X-cx)<=71)&(Y==40+j),np.full((H,W),.50+.13*j))
    for x in range(W):                                             # la barra se curva hacia el cliente
        d=round(4.4*abs((x-cx)/74)**2.2)
        if d: L.C[:H-d,x]=L.C[d:,x].copy(); L.A[:H-d,x]=L.A[d:,x].copy(); L.A[H-d:,x]=0
    def som(x,y,rx): L.mul(((X-x-1)/rx)**2+((Y-y)/1.8)**2<1,np.full((H,W),.66))
    som(17,31,12); q=caja(X,Y,17,27,11,4.4,1.6); L.vol(q<=0,perfil(-q,(0,0),(1.4,1.6),(9,1.6)),NOGA,t=.36,k=.8,extra=.1*ve)            # cajita de tizas abierta
    for i in range(4):
        x=8+i*5; [L.px(x+a,20+b,('b8f0ff','8ad8ff','5ab4ec','5ab4ec')[a] if b==0 else (('5ab4ec','2c88d0','2476b8','1c5a90')[a])) for a in range(4) for b in range(4) if not(b==0 and a==3)]
    L.txt('TIZA',10,25,'ffe698',None,L3)
    som(37,31,6); L.torno(37,[(18,3.8),(19,4.6),(28,4.6),(31,3.6)],['ffffff','e8f8ff','c0e4f0','94c0d4','64909c'],t=.32,k=.5,esp=.9)      # frasco con bolitas de dulce
    [L.bola(34.5+(i%3)*2.5+(i//3%2),29-(i//3)*2.3,1.5,pal_de(('f8c820','e02c30','149458','2458d0','f47c20')[i%5]),esp=.5) for i in range(9)]; L.torno(37,[(15.5,1),(16.5,2),(17,4.4),(18.6,4.4)],LATO,t=.36,esp=.6); q=np.abs(X-34.2)<.5; L.suma(q&(Y>19)&(Y<30),'ffffff',.7)
    for x,k in((86,'f08a24'),(92.5,'d83048')): som(x,31.5,4); vasito(L,x,31.5,k,9,2.7); L.px(x+1,21,'e8413c'); L.px(x+1,20,'ffffff'); L.px(x+2,19,'e8413c')
    som(115,32,18)                                                 # caja registradora actual: pantalla inclinada, teclado y cajon
    q=caja(X,Y,115,28,16,4.4,2.2); L.vol(q<=0,perfil(-q,(0,0),(1.6,1.6),(3,1.9),(20,1.9)),NEGR,t=.40,k=.8,esp=.3); L.plano((np.abs(Y-29.5)<.6)&(np.abs(X-115)<=12),NEGR,t=.95); L.bola(115,29.6,1.3,LATO)
    q=caja(X-(Y-13)*-.08,Y,115,14,14.6,9.4,2.6); L.vol(q<=0,perfil(-q,(0,0),(1.4,1.5),(2.2,1.5),(3,.8),(20,.8)),CROM,t=.44,k=.8,esp=.5); q=caja(X-(Y-13)*-.08,Y,115,13.4,12,6.9,1.2); L.plano(q<=0,['4a7a9a','22485e','122c3c','081820'],t=.2,extra=.03*(Y-7)); L.txt('1500',108,9,'9affb0',None,L3)
    [L.tinta((np.abs(X-(106+i*5))<=1.4)&(np.abs(Y-17.4)<=1),k) for i,k in enumerate(('58d078','f0b840','e85a50','6ac0f4','c090ff'))]; L.suma((q<=0)&(np.abs(X-119+(Y-7)*.8)<1.6),'d8f4ff',.35)
    som(137,31,8); L.torno(137,[(25,7.4),(26,7.6),(29,5.4),(31,3.4),(32,3.8)],CUER,t=.38,k=.75,esp=.7,estrias=9)                           # pocillo con papas
    [L.vol(((X-x)/3.2)**2+((Y-y)/2.0)**2<1,1.4-((X-x)/3)**2-((Y-y)/2)**2+.02*X,['fff2b0','ffd868','eeb038','bc7c20','7a4a10'],t=.34,k=.7) for x,y in((133,24),(140,24),(136.5,21.5),(131.5,22.6),(142,22.4),(137.5,24.8))]
    L.contorno(.55,.9); L.sombra(cx,86.5,74,6.6,165); return L
def nevera():                                                      # 50x108, pie en 102: visicooler de puerta de vidrio
    W,H,by=50,108,102; L=Li(W,H,22); X,Y,g=L.X,L.Y,L.g; cx=24.5
    for x in(10,39): L.torno(x,[(98,3),(100,3),(101,2.2),(102,2.6)],NEGR,t=.45)
    top=4+3.4*np.abs((X-cx)/20)**2.6; e=np.minimum(np.minimum(20.2-np.abs(X-cx),Y-top),99-Y); m=e>=0; L.vol(m,perfil(e,(0,0),(1,1.5),(2.6,2.4),(4,2.5),(60,2.5)),CUER,t=.42,k=.7,extra=.08*(X-cx)/20+.0012*Y,esp=.55,pot=22)
    # copete iluminado
    u=(X-cx)/16.6; q=(np.abs(u)<=1)&(Y>=8+1.6*np.abs(u)**2.4)&(Y<=18.2-1.2*np.abs(u)**4); L.vol(q,perfil(np.minimum(Y-7.4,18.6-Y),(0,0),(1.4,1),(9,1)),['ffffff','fff4d0','ffe090','f0b040','b87820'],t=.18,k=.5,extra=.10*np.hypot(u,(Y-13)/8)); L.txt('BEBIDAS',round(cx-13),11,'8e1624',None,L3)
    q=caja(X,Y,cx,55.5,17.2,34.8,3.6); L.vol(q<=0,perfil(-q,(0,0),(1.4,1.6),(2.4,.2),(60,.2)),CROM,t=.42,k=.9,esp=.6)
    v=caja(X,Y,cx,55.5,14.6,32.2,2.6); V=v<=0; L.plano(V,['f4fdff','bfe8f4','7cc0d8','3c84a4','1c5470'],t=.16,extra=.006*(Y-22)+.30*np.clip(np.abs(X-cx)/15,0,1)**4)
    y=22
    for j,(yb,al) in enumerate(((37,11),(53,12),(69,12),(85,12))):
        for i in range(5):
            x=cx-11.4+i*5.7; k=[pal_de(q) for q in('b81c28','2c8a3c','e8902a','4a2414','2c78c8','c8b020')][(i//2+j*2+(i==4)*3)%6]
            if (j*5+i)%7 in(2,5): L.torno(x,[(yb-8.4,1.9),(yb-7.6,2.5),(yb-1,2.5),(yb,2.0)],k,t=.40,k=.8,esp=.9); L.plano((np.abs(X-x)<=2)&(np.abs(Y-yb+4.4)<1.1),MARF,t=.15); L.plano((np.abs(X-x)<=1.8)&(Y==yb-8),CROM,t=.2)
            else: botella(L,x,yb,k,al-(i+j)%2,2.4,('fffaf0','ffe698','d8f0ff')[(i+j)%3],CROM if j%2 else LATO)
        q=V&(Y>=yb+.5)&(Y<=yb+2.4); L.plano(q,CROM,t=.12,extra=.22*(Y-yb-1)); q=V&(Y>yb+2.4)&(Y<=yb+4.6); L.suma(q,'e8ffff',.45*(1-(Y-yb-2.4)/2.4)); L.mul(V&(Y==yb+3)&(X%3==0),np.full((H,W),.9))
    for a0,w_,al in((9,3.4,.32),(17,1.2,.24)): L.suma(V&(np.abs(X-cx-a0+(Y-22)*.34)<w_),'ffffff',al)
    q=(np.abs(X-41.2)<=1.3)&(np.abs(Y-56)<=11); L.torno(40.6,[(45,1),(46,1.9),(66,1.9),(67,1)],CROM,t=.3,k=.8,esp=.9); L.mul((np.abs(X-37.8)<.6)&(np.abs(Y-57)<11),np.full((H,W),.7))
    for q in range(3): L.plano((np.abs(X-cx)<=13-q)&(Y==92+q*2),CUER,t=.92); L.plano((np.abs(X-cx)<=13-q)&(Y==93+q*2),CUER,t=.22)
    L.contorno(.55,.88); L.sombra(cx,100,24,5.6,165); return L
def mata():                                                        # misma planta de hoja rasgada, con macetero de ceramica trabajado
    import plantas; vie=plantas.tiesto; plantas.tiesto=lambda *a,**k:None; f,by,_=plantas.monstera(6,.62,mac=['e0a070','b8683a','7e4224']); plantas.tiesto=vie; q=np.array(f.im).astype(float); W,H=f.W,f.H; cx=W//2
    q[q[...,3]<250]=0; L=Li(W,H,6); L.C=q[...,:3]; L.A=q[...,3]; X,Y=L.X,L.Y; hoj=L.A>200
    T=Li(W,H,8); T.torno(cx,[(by-21,8.2),(by-20,9.6),(by-18.4,9.8),(by-17,8.4),(by-15,8.6),(by-10,10.4),(by-6,9.2),(by-3,6.2),(by-2,6.6),(by,6.2)],MARF,t=.36,k=.72,esp=.7,pot=20)
    u=np.arcsin(np.clip((X-cx)/10.6,-1,1)); b=np.abs(Y-(by-10.5))<=4.2; z=(Y-(by-10.5))/2.2; T.plano(b&(T.A>200)&(np.abs(z-1.15*np.sin(u*6))<.62),AZUL,t=.40,extra=.16*u); T.plano((T.A>200)&((Y==by-16)|(Y==by-5)),AZUL,t=.45,extra=.12*u); T.plano((T.A>200)&(Y==by-20),LATO,t=.22,extra=.2*u)
    T.contorno(.6,.9); L.pega(T,0,0); L.C[hoj&(Y<by-19)]=q[...,:3][hoj&(Y<by-19)]; L.sombra(cx,by-1.5,17,5,150); return L
PZ={'mesa1':lambda:mesa(3,0),'mesa2':lambda:mesa(4,1),'mesa3':lambda:mesa(5,2),'mesa4':lambda:mesa(6,3),'banca':sofa,'taburete1':lambda:taburete(CUER,3),'taburete2':lambda:taburete(PETR,4),'meson':meson,'nevera':nevera,'mata':mata}
SAL='Reports/Dispatch/arte/minijuegos_v2/pool/salida/Interiores/'
if __name__=='__main__':
    for k in(sys.argv[1:] or PZ): i=PZ[k]().im(); v=Image.open(f'Assets/_Projet/Resources/Interiores/pool_taco_{k}.png'); assert i.size==v.size,(k,i.size,v.size); i.save(SAL+f'pool_taco_{k}.png'); print(k,i.size)
