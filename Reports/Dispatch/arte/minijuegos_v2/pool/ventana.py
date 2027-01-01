# Ventana de juego del pool, version 2: mesa, marco de arriba, piso, tacos y tiza. Mismas medidas que pool_mesa.json (solo se lee).
from motor import *
from sala_fondo import tablas,alfombra,TABLA,NOCHE,VINO
import json
U='Assets/_Projet/Resources/UI/Pool/'; SAL='Reports/Dispatch/arte/minijuegos_v2/pool/salida/UI_Pool/'; POOL=json.load(open(U+'pool_mesa.json',encoding='utf-8')); TR=POOL['troneras']; RT=POOL['radioTronera']; X0,Y0,X1,Y1=(POOL[k] for k in('x0','y0','x1','y1'))
def mesa():
    W,H=POOL['ancho'],POOL['alto']; L=Li(W,H,5); X,Y,g=L.X,L.Y,L.g; ax,ay,bx,by=X0-40,Y0-40,X1+40,Y1+40; cx,cy=(ax+bx)/2,(ay+by)/2
    ve=veta(W,H,g,0,1.5); vv=veta(W,H,g,1,1.5); nud=ruido(W,H,16,12,g); raiz=np.sin(nud*7+ruido(W,H,7,6,g)*3.4)                    # raiz de nogal para la franja del medio
    sd=caja(X,Y,cx,cy,(bx-ax)/2,(by-ay)/2,26); e=-sd; m=sd<=0; s2=caja(X-5,Y-9,cx,cy,(bx-ax)/2,(by-ay)/2,28); q=(~m)&(s2<4); L.C[q]=(8,6,10); L.A[q]=(150*np.minimum(1,(4-s2)/9))[q]
    dx,dy=np.minimum(X-X0,X1-X),np.minimum(Y-Y0,Y1-Y); den=np.minimum(dx,dy); lado=dx<dy; v=np.where(lado,vv,ve); ing=np.abs(dx-dy)<1.0
    h=perfil(e,(0,0),(2,3.4),(5,5.6),(7,6.0),(8.6,4.6),(10,4.4),(12,6.0),(14,6.4),(23,6.4),(26,5.6),(28,4.2),(29,3)); L.vol(m,h,CAO,t=.40,k=.66,extra=.10*v,esp=.55,pot=30)
    fr=m&(e>=13)&(e<=24.5); L.vol(fr,h,['f8c890','da8e50','b2602e','8a4020','642812','40180a','220b06'],t=.36,k=.5,extra=.10*raiz+.05*v+.05*(X/W)+.04*(Y/H),esp=.25,pot=30)
    for a,w in((12.4,.55),(25.2,.55)): L.plano(m&(np.abs(e-a)<=w),NOGA,t=.80)
    L.plano(m&(np.abs(e-9.3)<=1.0),LATO,t=.26,extra=.26*(X/W)+.10*(e-9.3)+.10*np.sin((X+Y)/21)); L.mul(m&(np.abs(e-10.9)<=.6),np.full((H,W),.62)); L.mul(m&ing&(den<-12),np.full((H,W),.66))
    # banda de goma: lomo redondo, costura del pano y filo
    b=(den<0)&(den>-12); u=-den; nx=np.where(lado,np.where(X<cx,-1,1),0); ny=np.where(lado,0,np.where(Y<cy,-1,1)); pen=perfil(u,(0,-1.5),(2.5,-.7),(5,0),(9,.15),(12,.6)); L.luz(b,nx*pen,ny*pen,X*0+.9,PAN,t=.34,k=.44,extra=.028*ruido(W,H,2,2,g)+.02*((X+Y)%3==0),ruido=.012)
    L.mul(b&(u>10.6),np.full((H,W),.62)); L.mul(b&(u<1.2),np.where((nx+ny)<0,.66,1.16)); L.mul(b&(np.abs(u-8.5)<.5)&((X+Y)%4<2),np.full((H,W),.88))
    # pano peinado, mas claro bajo la lampara
    pa=den>=0; t=.27+.44*np.hypot((X-320)/335,(Y-150)/168)**1.8; L.plano(pa,PAN,t=0,extra=t+.020*ruido(W,H,30,2.2,g)+.018*ruido(W,H,2,1.5,g)+.022*ruido(W,H,60,40,g)+.012*(((X+2*Y)%5)==0),ruido=.010)
    f=np.minimum(1,.62+.38*np.minimum((X-X0)/10,(Y-Y0)/12)); L.mul(pa,f); L.mul(pa,np.minimum(1.0,1.10-.10*np.minimum(np.minimum(X1-X,Y1-Y)/5,1)*1.0)+.06*(np.minimum(X1-X,Y1-Y)<2))
    for x,y,r_ in((250,98,7),(402,212,9),(150,226,6),(505,96,6)): L.suma(pa&(((X-x)/r_)**2+((Y-y)/(r_*.45))**2<1+.5*ruido(W,H,4,3,g))&(ruido(W,H,2.4,1.6,g)>.15),'a8d8f0',.045)   # polvo de tiza
    L.mul(pa&(X==POOL['cabeceraX']),np.broadcast_to((1.36+.10*(Y%3==0))[...,None],(H,W,3)).max(2)); 
    for x in(POOL['cabeceraX'],POOL['pieX']): L.bola(x,160,2.5,MARF,t=.2,k=.4,esp=.2); L.mul((np.abs(np.hypot(X-x,Y-160)-3.2)<.5),np.full((H,W),.72))
    # rombos de nacar engastados en bronce
    NAC=['ffffff','f4faff','d8ecf8','ccc0e4','9c8cb8','645880']
    def rombo(x,y):
        d=np.abs(X-x)/3.6+np.abs(Y-y)/4.6; L.mul(np.abs(X-x-1)/5+np.abs(Y-y-1.4)/6<=1,np.full((H,W),.60)); L.vol(d<=1.38,-d*2,LATO,t=.40,k=.8,esp=.4); L.plano(d<=.98,NAC,t=.24,extra=.06*((X-x)+(Y-y))+.12*np.sin(X*1.3-Y*.9)); L.px(x-1,y-1,'ffffff'); L.px(x,y-2,'ffffff')
    for s in(1,2,3):
        for a,b_ in((TR[0][0],TR[1][0]),(TR[1][0],TR[2][0])): x=round(a+(b_-a)*s/4); rombo(x,ay+18); rombo(x,by-18)
        y=round(TR[0][1]+(TR[3][1]-TR[0][1])*s/4); rombo(ax+18,y); rombo(bx-18,y)
    # troneras: boca en la banda, cantonera de bronce labrada, aro de cuero cosido y red en el fondo
    for n,(tx,ty) in enumerate(TR):
        esq=n in(0,2,3,5); sx=(1 if tx<320 else -1) if esq else 0; sy=1 if ty<160 else -1; dx,dy=X-tx,Y-ty; d=np.hypot(dx,dy); an=np.arctan2(dy,dx); cerca=d<40
        if esq: u=(dx*sx+dy*sy)/2**.5; w=np.abs(-dx*sy+dy*sx)/2**.5; bo=(u>0)&(u<24)&(w<RT*.86+u*.30); bd=np.abs(w-(RT*.86+u*.30))
        else: u=dy*sy; w=np.abs(dx); bo=(u>0)&(u<13)&(w<RT*.92+u*.42); bd=np.abs(w-(RT*.92+u*.42))
        q=bo&(den<0)&cerca; L.plano(q,PAN,t=.70,extra=-.010*u+.02*ruido(W,H,2,2,g)); L.mul(q&(bd<1.3),np.full((H,W),.72))
        fu=(dx*sx+dy*sy)<(4 if esq else 1); eje=math.atan2(-sy,-sx) if esq else math.atan2(-sy,0); da=np.abs((an-eje+math.pi)%(2*math.pi)-math.pi)
        R=RT+9.2+1.5*np.cos(da*8)+2.6*np.exp(-(da/.20)**2); q=(d>RT+2.6)&(d<=R)&fu&cerca; L.mul((np.hypot(dx-1.6,dy-2.4)<=R)&(d>R)&(np.hypot(dx,dy)>RT)&((dx*sx+dy*sy)<3)&cerca&m,np.full((H,W),.58))
        h=perfil(d,(RT+2.6,0),(RT+3.8,1.8),(RT+4.8,1.7),(RT+5.6,.8),(RT+8.6,.9),(RT+12,1.4))+1.5*np.exp(-((R-d-1)/1.1)**2)+.8*np.abs(np.cos(da*8))*np.exp(-((d-RT-7.2)/1.5)**2); L.vol(q,h,LATO,t=.40,k=.80,esp=.75,pot=22)
        q=(d>RT-.2)&(d<=RT+2.9)&cerca; pr=(d-RT-1.3)/1.7; L.luz(q,dx/(d+.1)*pr,dy/(d+.1)*pr,X*0+.7,NOGA,t=.60,k=.7,extra=.13*(np.sin(an*30)>.55),esp=.3,pot=18)
        q=d<=RT; z=np.clip(d/RT,0,1); L.luz(q,-dx/RT*1.2,-dy/RT*1.2,X*0+1,NOGA,t=.93,k=.18,extra=-.16*z**3); red=((np.abs(((dx+dy)/4.4)%1-.5)<.17)|(np.abs(((dx-dy)/4.4)%1-.5)<.17)); L.plano(q&red&(dy>-RT*.15)&(z>.34),NOGA,t=.72,extra=-.30*np.clip((z-.34)/.66,0,1)*np.clip(dy/RT+.35,0,1)); L.mul(q&(dy<-RT*.42),np.full((H,W),.55))
        if esq: T=[(tx-sx*18*k1,ty-sy*18*k2) for k1,k2 in((1.18,.12),(.12,1.18))]
        else: T=[(tx+s*20.6,ty-sy*6) for s in(-1,1)]
        for x,y in T: L.bola(x,y,2.1,LATO,t=.36,esp=.9); L.px(round(x),round(y),'5a360e')
    # placa de bronce con volutas
    d=caja(X,Y,320,by-18.5,24-1.5*np.cos((Y-by+18.5)/2.6),6.4+.9*np.cos((X-320)/24*math.pi),4); L.mul(caja(X-1,Y-2,320,by-18.5,24,6.6,4)<=0,np.full((H,W),.6)); L.vol(d<=0,perfil(-d,(0,0),(1.3,1.8),(2.4,.7),(60,.8)),LATO,t=.34,k=.8,extra=.03*np.sin(X/5+Y),esp=.6); L.txt('CHUECO',320-Fa(4,4).ancho('CHUECO')//2,by-22,'42190c','ffe698')
    for x in(293,347): L.bola(x,by-18.5,2.4,LATO,esp=.9)
    a0=L.A>=250; q=np.pad(a0,1); L.mul(a0&~(q[2:,1:-1]&q[1:-1,2:]),np.full((H,W),.55)); return L
def marco():
    W,H=640,34; L=Li(W,H,8); X,Y,g=L.X,L.Y,L.g; r_=np.abs(X-319.5)>58; b=np.where(r_,32.4-3.0*(1-np.abs(np.cos(X*math.pi/64))),32.6); m=Y<=b; e=b-Y; ve=veta(W,H,g,0,1.3)
    h=perfil(e,(0,0),(1.2,1.8),(2.4,2.0),(3.4,.8),(5,.8),(6.4,2.6),(60,2.6))+perfil(Y,(0,-1.6),(2.2,.4),(3,0),(40,0)); L.vol(m,h,CAO,t=.44,k=.66,extra=.12*ve,esp=.45,pot=26); L.plano(m&(e<2.2),LATO,t=.62,extra=-.18*e+.08*np.sin(X/7)); L.mul(m&(np.abs(e-3)<.6),np.full((H,W),.6)); L.plano(m&(Y<1),LATO,t=.42)
    for i in range(0,11):                                          # broche en cada punta de la onda
        x=i*64+32
        if abs(x-320)>70: L.bola(x,b[0,min(639,x)]-1.6,2.0,LATO,esp=.9)
    for x0,x1 in((8,236),(404,632)):                               # pizarras de nombre con marco moldurado y esquinas en concha
        c0=(x0+x1)/2; d=caja(X,Y,c0,16,(x1-x0)/2+.4,13.6,8); esc=np.minimum.reduce([np.hypot(X-a,Y-bb) for a in(x0+1,x1-1) for bb in(3,29)]); L.mul(caja(X-1,Y-2,c0,16,(x1-x0)/2+.4,13.4,8)<=0,np.full((H,W),.62)*1.0)
        L.vol(d<=0,perfil(-d,(0,0),(1.2,1.9),(2.4,1.7),(3.2,.3),(60,.3)),LATO,t=.40,k=.8,esp=.7,pot=22,extra=.05*np.sin(X/9)); q=d<=-3.0; L.plano(q,['54686a','36474a','263336','1a2427','10181a'],t=.40,extra=.010*(Y-6)+.05*ruido(W,H,30,8,g)+.02*ruido(W,H,3,2,g)); L.mul(q&(d>-4.4),np.full((H,W),.62)); L.suma(q&(np.abs(X-x0-70+(Y-5)*.9)<9),'cfe8ec',.05); L.suma(q&(np.abs(X-x0-88+(Y-5)*.9)<2),'cfe8ec',.05)
        for x,s in((x0+4,1),(x1-4,-1)):                            # roseta al medio de cada costado
            L.bola(x-s*2.4,16,3.0,LATO,ry=4.2,esp=.7); L.px(round(x-s*2.4),16,'cc2c38'); L.px(round(x-s*2.4),15,'ff9a8a')
    from salon import grande
    f=Fa(W,H,8); [f.px(x,y,(1,2,3,255)) for x in range(230,410) for y in range(H)]; grande(f,'POOL',320-f.ancho('POOL'),5,['fffbe0','ffe27a','f0a830','b86a14'],'2a0c04'); f.txt('EL TACO CHUECO',320-f.ancho('EL TACO CHUECO',L3)//2,24,'ffe9b8','2a0c04',L3); q=np.array(f.im).astype(int); s_=q[...,3]>0; let=s_&(q[...,:3].sum(2)>8); L.mul(s_&~let&(q[...,:3].sum(2)<5),np.full((H,W),.62)); L.C[let]=q[...,:3][let]
    for s in(-1,1):
        x=320+s*68; R=np.hypot(X-x,Y-15); L.mul(np.hypot(X-x-1,Y-17)<9.8,np.full((H,W),.62)); L.vol(R<=9.9,perfil(R,(7.6,.2),(8.8,1.6),(9.9,0)),LATO,t=.42,k=.8,esp=.6); L.bola(x,15,8,pal_de('f8c820' if s<0 else '26262e'),t=.40,esp=.0); L.plano(np.hypot(X-x,Y-15)<=3.8,MARF,t=.08,extra=.03*(Y-12)); L.txt('18'[s>0],x-(0 if s<0 else 1),13,'14121a',None,L3); L.suma(((X-x+3.6)/2.6)**2+((Y-10)/1.5)**2<1,'ffffff',.85); L.suma((R>6.2)&(R<7.4)&(Y>17)&(X>x),'ffe0b0',.22)
    return L
def fondo():
    W,H=640,360; L=Li(W,H,12); X,Y,g=L.X,L.Y,L.g; tablas(L,0,H,0,W,TABLA,20,.50); A=alfombra(634,322,3); L.mul(caja(X,Y,322,198,319,162,6)<0,np.full((H,W),.6)); L.pega(A,3,34)
    d=((X-320)/420)**2+((Y-190)/262)**2; L.mul(X>=0,np.dstack([np.maximum(.24,1.12-.62*d),np.maximum(.22,1.02-.62*d),np.maximum(.30,.98-.52*d)])); return L
def cue(cul,inc,hil,fle,anillo=LATO,dibujo=0):                       # 220x9: culata con puntas incrustadas, hilo, flecha, casquillo y suela
    L=Li(220,9,4); X,Y,g=L.X,L.Y,L.g; w=4.2-2.7*(X/219)**.9; v=(Y-4)/(w+.01); m=np.abs(Y-4)<=w; ve=veta(220,9,g,0,.8)
    def tr(a,b,p,ex=0,**k): L.luz(m&(X>=a)&(X<b),X*0,v*.95,np.sqrt(np.clip(1-v*v*.8,0,1))+.2,p,t=.40,k=.62,extra=ex,esp=k.pop('esp',.55),pot=16,**k)
    tr(0,5,NEGR); tr(5,70,cul,.12*ve); tr(70,104,hil,.13*(((X+Y)%3)==0)-.07*(((X-Y)%5)==0),esp=.1); tr(104,208,fle,.10*ve+.05*np.sin(X/9)); tr(208,216,MARF,.02*(X-208)); tr(216,220,AZUL,.1)
    for a in(5,14,17,62,66,69,104,107): tr(a,a+1.5,anillo)
    for x0,l,g_ in((19,24,3.0),(43,18,2.2)):                        # rombos largos incrustados, con filo de otro color
        k=np.abs(Y-4)/(w*g_/3.0)+np.abs(X-x0-l/2)/(l/2); q=m&(k<=1.22); L.luz(q,X*0,v*.95,X*0+.7,hil,t=.50,k=.6); q=m&(k<=.92); L.luz(q,X*0,v*.95,X*0+.7,inc,t=.34,k=.6,esp=.5,pot=16)
    for x in(31,52) if dibujo else(): L.plano(m&(np.abs(X-x)/2.2+np.abs(Y-4)/1.8<=1),['ffffff','e0f0ff','b8c8e8','8a90c0'],t=.2,extra=.1*(X-x+Y-4))
    L.mul(m&(np.abs(X-10)<2.6)&(np.abs(Y-3.4)<.8),np.full((9,220),1.35)); return L
def tiza():
    L=Li(14,14,6); X,Y,g=L.X,L.Y,L.g; o=np.clip(X-8,0,9)*.95                      # cubo de tiza: frente con etiqueta, costado en sombra y hueco gastado arriba
    fr=(X>=1)&(X<=8)&(Y>=5)&(Y<=12)&~((X==1)&(Y==12)); la=(X>8)&(X<=12)&(Y>=5-o+.4)&(Y<=12-o+.4); ar=(Y>=1)&(Y<5)&(X>=1+(5-Y)*1.0)&(X<=8+(5-Y)*1.0)&~((X==12)&(Y==1))
    L.plano(fr,AZUL,t=.34,extra=.035*(Y-5)+.012*(X-1)); L.plano(la,AZUL,t=.62,extra=.03*(X-8)+.02*(Y-5)); L.plano(ar,AZUL,t=.10,extra=.03*(X-4)); d=((X-6.6)/3.0)**2+((Y-2.9)/1.25)**2; L.plano(ar&(d<=1),AZUL,t=.46,extra=-.10*(Y-2.9)); L.plano(ar&(d<=1.9)&(d>1)&(Y>3),AZUL,t=.02)
    L.plano(fr&(Y>=8)&(Y<=9),MARF,t=.12,extra=.12*(Y-8)+.02*X); L.plano(la&(Y>=8-o+.4)&(Y<=9-o+.9),MARF,t=.46); [L.px(x,8,'c08a28') for x in(3,5,6)]; [L.px(x,9,'8a5a18') for x in(3,6)]; [L.px(1,y,'8ad8ff') for y in(5,6,7,10)]; L.px(2,5,'c0ecff'); L.px(4,5,'c0ecff')
    L.contorno(.62,1); L.sombra(7,12.4,6.6,1.6,110); L.px(12,12,'8ad0f4'); return L
PZ={'pool_mesa':mesa,'pool_marco':marco,'pool_fondo':fondo,'pool_tiza':tiza,
 'pool_taco':lambda:cue(['d8d4c8','a8a49c','7c7870','5e5a52','46423c','2c2a26'],MARF,['c0c8cc','8a989e','5e6c74','404c54','2a343a'],ROB),
 'pool_taco_pino':lambda:cue(['ffe4b0','f2b870','d08a44','a05c28','6e3c18','42220c'],['fff6e0','ffe0a0','2c9a68','145a3c','08301f'],['a8f0c8','4cc490','1f8a5c','145a3c','08301f'],['fff4d8','f8dca8','dcb070','b08446','7a5628']),
 'pool_taco_lenga':lambda:cue(['ffb494','e07850','b8482c','8a2e1c','5c1a10','360c08'],['fff8e8','f4dcb0','d0a468','94642e','5a3816'],['b8ccff','6488e0','3458c0','20388c','101c54'],['ffecd8','f4c49c','d49468','a86844','704028']),
 'pool_taco_maestro':lambda:cue(['a898e0','6a58a8','40307a','281c54','160e34','0a0618'],['fffbe0','ffe07a','f0b030','a86a14','5c3808'],['ffffff','e8ecf4','b8c0d4','8088a4','4c526c'],['ffffff','fcf4e0','e8d4ac','bc9c6c','806440'],dibujo=1)}
def armada(nueva=1):                                               # la ventana tal como la muestra el juego: solo se leen las bolas instaladas
    A=lambda n:Image.open((SAL if nueva and n not in('bolas','sombra') else U)+f'pool_{n}.png').convert('RGBA'); f=A('fondo'); f.alpha_composite(A('mesa'),(0,30)); B=A('bolas'); so=A('sombra'); rn=random.Random(3); k=[1,9,2,10,8,3,11,4,12,5,13,6,14,7,15]; P=[(188,160,0,0)]; i=0
    for q in range(5):
        for j in range(q+1): P.append((452+q*14.4,160+(j-q/2)*16.6,k[i],0)); i+=1
    P=[p if p[2] not in(3,11,12,6) else (rn.randint(90,400),rn.randint(80,240),p[2],rn.randint(0,15)) for p in P]
    for x,y,b,_ in P: f.alpha_composite(so,(round(x)-7,round(y)+28))
    for x,y,b,fi in P: f.alpha_composite(B.crop((b*18,fi*18,b*18+18,fi*18+18)),(round(x)-9,round(y)+21))
    z=Image.new('RGBA',(460,460)); z.alpha_composite(A('taco_maestro'),(-4+0 if 0 else 0,226)); z=z.rotate(-9,Image.NEAREST,center=(230,230)); f.alpha_composite(z,(0,0),(230-188+4,230-190)); f.alpha_composite(A('tiza'),(20,324)); f.alpha_composite(A('marco'),(0,0)); return f
if __name__=='__main__':
    for k in(sys.argv[1:] or PZ): i=PZ[k]().im(); v=Image.open(U+k+'.png'); assert i.size==v.size,(k,i.size,v.size); i.save(SAL+k+'.png'); print(k,i.size)
