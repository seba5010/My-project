# Marcos y paneles de las ventanas, para estirar en 9 partes. 1 pixel = 3 unidades de pantalla (PPU 33.333, filtro Point).
from muebles import *
FEL=['6cc890','2e9060','156a44','0c4c32','07341f','031a10']; BRO=['fff4cc','f0d08c','c89a48','8e6424','563a12','2a1a08']
def recta(i,b):                                                  # deja los lados y el centro iguales a lo largo: se estiran sin que se note
    a=np.array(i); L_,B,R_,T=b; h,w=a.shape[:2]; mx,my=w//2,h//2; a[:,L_:w-R_]=a[:,mx:mx+1]; g=a[T:h-B].copy(); a[T:h-B,:]=a[my:my+1,:]; return Image.fromarray(a,'RGBA')
def marco9(l,W,H,g,fuera,laca,ks,cor,centro,tinta=None,hojas=1):  # moldura exterior + laca + filete + esquina tallada
    X,Y=l.X,l.Y; dx=np.minimum(X,W-X); dy=np.minimum(Y,H-Y); cz=cor
    d=caja(X,Y,.4,.4,W-.4,H-.4,3.0); m=d<0; l.pinta(m,centro if isinstance(centro,np.ndarray) else ramp(centro,.12+.22*Y/H))
    v=np.where(dx<dy,X,Y); an=m&(d>-g); l.relieve(an,laca,1.2*np.sqrt(np.clip(1-((d+g*.55)/3)**2,0,1)),.50,.22,esp=.12)
    a1,a2=fuera*.5+.1,g-1.5; h=filete(d,-a1,fuera*.5)+filete(d,-a2,1.4); l.relieve(an&((np.abs(d+a1)<fuera*.5)|(np.abs(d+a2)<1.4)),ks,h,.36,.32); l.pinta(m&(d<=-g)&(d>-g-1.6),'9a6a34',.62); l.pinta(m&(d<=-g-1.6)&(d>-g-3.4),'c89a58',.36); l.pinta(m&(d<=-g-3.4)&(d>-g-5.4),'e0bc80',.20)
    if tinta:                                                    # filete interior doble y filigrana suave en el papel
        c0=g+4.6; q=caja(X,Y,c0,c0,W-c0,H-c0,0); esq=(dx<cz-3)&(dy<cz-3); co=np.hypot(cz-6-dx,cz-6-dy)*0
        l.pinta(m&(np.abs(q)<.5)&~((dx<cz-14)&(dy<cz-14)),tinta[2]); l.pinta(m&(np.abs(q+2.2)<.42)&~((dx<cz-11)&(dy<cz-11)),tinta[1])
        F=np.zeros(l.A.shape)
        for sx,cx in((1,0),(-1,W)):
            for sy,cy in((1,0),(-1,H)):
                P=lambda a,b:(cx+sx*a,cy+sy*b); s=sx*sy
                for t in(0,1):
                    q_=lambda a,b:P(a,b) if t==0 else P(b,a); tr=lambda pts:[q_(*p) for p in pts]
                    trazo(l,F,tr(curva([(cz-14,c0),(cz-19,c0+.4),(cz-22,c0+3.4),(cz-20.4,c0+6),(cz-18.2,c0+4.8)])),.75,.5); trazo(l,F,tr(curva([(c0+1,c0+1),(c0+5,c0+4),(cz-23,c0+2.6)])),.9,.5)
                trazo(l,F,curva([P(c0-.6,c0-.6),P(c0+5,c0+5),P(c0+10,c0+8.6)]),1.0,.5); trazo(l,F,curva([P(c0+5,c0+5),P(c0+8.6,c0+10)]),.8,.5); acanto(l,F,*P(c0+1.4,c0+1.4),math.atan2(sy,sx),8.6,3.8,4)
        l.relieve(m&(F>.2),tinta,F,.42,.24,esp=.1)
    if hojas:
        H_=np.zeros(l.A.shape)
        for sx,cx in((1,0),(-1,W)):
            for sy,cy in((1,0),(-1,H)):
                e=g*.52; p,q=cx+sx*e,cy+sy*e; r=g*.62; trazo(l,H_,espiral(p+sx*r*.55,q+sy*r*.55,r,math.atan2(-sy,-sx),1.3,sx*sy,60),r*.30,r*.18,1.1)
                acanto(l,H_,p+sx*r*1.1,q,0 if sx>0 else math.pi,cz-e-r*1.1-4,g*.50,6,1.1); acanto(l,H_,p,q+sy*r*1.1,sy*math.pi/2,cz-e-r*1.1-4,g*.50,6,1.1); trazo(l,H_,[(p,q)],r*.42)
        l.som(m&(np.roll(H_,(6,4),(0,1))>.3),.62); l.relieve(m&(H_>.25),ks,H_,.32,.31)
def panel(laca,ks,tinta,papel):
    W=H=136; l=L(W,H); marco9(l,W,H,9,3.4,laca,ks,54,papel,tinta); return recta(l.reduce(0,55),(54,)*4)
def marco_tablero():                                             # marco grueso para el tablero de Junta y Gana (24 px de borde)
    W=H=136; l=L(W,H); X,Y=l.X,l.Y; g=23; d=caja(X,Y,.4,.4,W-.4,H-.4,4); m=d<0; dm=np.minimum(np.minimum(X,W-X),np.minimum(Y,H-Y)); l.pinta(m,ramp(['5e2c1a','3c180e','200a06'],.35))
    an=m&(d>-g); lin=.5*np.sin(dm*1.9)+.35*np.sin(dm*4.3+1); l.relieve(an,CAO,lin+2.6*np.sqrt(np.clip(1-((d+11)/9)**2,0,1)),.44,.30)
    for c0,gg in((-1.9,1.9),(-5.0,.7),(-17.2,.8),(-20.6,2.0)): l.relieve(an&(np.abs(d-c0)<gg),ORO,filete(d,c0,gg),.36,.32)
    l.som(m&(d<=-g)&(d>-g-3),.5)
    H_=np.zeros(l.A.shape)
    for sx,cx in((1,0),(-1,W)):
        for sy,cy in((1,0),(-1,H)):
            p,q=cx+sx*11,cy+sy*11; trazo(l,H_,espiral(p+sx*1.5,q+sy*1.5,8.6,math.atan2(-sy,-sx),1.6,sx*sy,80),2.4,1.2,1.05); acanto(l,H_,p+sx*8,q-sy*1,0 if sx>0 else math.pi,33,8.4,7,1.05,sx*sy*.12); acanto(l,H_,p-sx*1,q+sy*8,sy*math.pi/2,33,8.4,7,1.05,-sx*sy*.12); trazo(l,H_,espiral(cx+sx*47,cy+sy*13.4,3.6,0 if sx>0 else math.pi,1.2,-sx*sy,40),1.2,.6); trazo(l,H_,espiral(cx+sx*13.4,cy+sy*47,3.6,sy*math.pi/2,1.2,sx*sy,40),1.2,.6)
    l.som(m&(np.roll(H_,(7,5),(0,1))>.3),.5); l.relieve(m&(H_>.25),ORO,H_,.33,.31)
    for sx,cx in((1,0),(-1,W)):
        for sy,cy in((1,0),(-1,H)): bolita(l,cx+sx*12.4,cy+sy*12.4,3.6,ROJ)
    return recta(l.reduce(0,55),(54,)*4)
def barra():                                                     # barra superior: 28 px de alto, no se estira a lo alto
    W,H=136,28; l=L(W,H); X,Y=l.X,l.Y; dx=np.minimum(X,W-X); hh=13.6-2.2*np.exp(-((dx-24)/7)**2)-3.0*suave(9,0,dx); d=np.maximum(np.abs(Y-14)-hh,2.0+1.8*np.cos((Y-14)/14*math.pi)-dx); m=d<0
    l.relieve(m,CAO,.16*np.sin(Y*1.7+.6*np.sin(Y*.7))+domo(d,6)*.8,.60,.28); 
    for c0,g in((-1.7,1.7),(-4.6,.6)): l.relieve(m&(np.abs(d-c0)<g),ORO,filete(d,c0,g),.36,.32)
    F=np.zeros(l.A.shape)
    for s,cx in((1,0),(-1,W)): trazo(l,F,espiral(cx+s*11,14,5.4,math.pi/2,1.5,s,60),1.6,.8); acanto(l,F,cx+s*15.5,14,0 if s>0 else math.pi,24,6.0,6); trazo(l,F,[(cx+s*11,14)],1.7)
    l.som(m&(np.roll(F,(6,4),(0,1))>.3),.55); l.relieve(m&(F>.25),ORO,F,.33,.31); i=l.reduce(0,55); return recta(i,(46,14,46,13))
def caja_madera():
    W=H=64; l=L(W,H); X,Y=l.X,l.Y; d=caja(X,Y,.3,.3,W-.3,H-.3,4.5); m=d<0; l.relieve(m,NOG,domo(d,3.4)+.13*np.sin(Y*1.5+1.1*np.sin(Y*.45)),.66,.3); l.relieve(m&(np.abs(d+1.2)<1.1),ORO,filete(d,-1.2,1.1),.38,.32); l.som(m&(d<-2.4)&(d>-3.6),.6)
    l.relieve(m&(np.abs(d+7.2)<.55),ORO,filete(d,-7.2,.55),.52,.25); F=np.zeros(l.A.shape)
    for sx,cx in((1,0),(-1,W)):
        for sy,cy in((1,0),(-1,H)): acanto(l,F,cx+sx*4.6,cy+sy*4.6,0 if sx>0 else math.pi,13,3.6,4,1.); acanto(l,F,cx+sx*4.6,cy+sy*4.6,sy*math.pi/2,13,3.6,4,1.); trazo(l,F,[(cx+sx*5,cy+sy*5)],2.0)
    l.som(m&(np.roll(F,(5,3),(0,1))>.3),.55); l.relieve(m&(F>.25),ORO,F,.34,.3); return recta(l.reduce(0,55),(22,)*4)
def caja_papel():                                                # recuadro hundido claro para listas y apuestas
    W=H=48; l=L(W,H); X,Y=l.X,l.Y; d=caja(X,Y,.3,.3,W-.3,H-.3,4); m=d<0; l.pinta(m,'ecdcb4'); l.relieve(m&(d>-2.6),BRO,filete(d,-1.2,1.3),.42,.32); l.som(m&(d<-2.6)&(d>-4.6)&((Y<8)|(X<8)),.82); q=caja(X,Y,5.5,5.5,W-5.5,H-5.5,0)
    for sx,cx in((1,0),(-1,W)):
        for sy,cy in((1,0),(-1,H)): v=np.hypot(X-cx-sx*5.5,Y-cy-sy*5.5); l.pinta(m&(np.abs(v-4)<.5)&(d<-3),'c8a468')
    l.pinta(m&(np.abs(q)<.45)&~((np.minimum(X,W-X)<9.5)&(np.minimum(Y,H-Y)<9.5)),'c8a468'); return recta(l.reduce(0,40),(14,)*4)
def surco():                                                     # canal hundido: barra de metas y placa del estado
    W,H=48,14; l=L(W,H); X,Y=l.X,l.Y; d=caja(X,Y,.3,.3,W-.3,H-.3,6.4); m=d<0; l.relieve(m,ORO,filete(d,-1.3,1.4),.38,.32); c=d<-2.5; l.pinta(c,ramp(['140806','2c1610','4a281a'],(Y-3)/9)); l.som(c&(Y<4.6),.5); return recta(l.reduce(0,50),(14,6,14,6))
def remate(W,H,laca):                                            # copete que se pone encima del borde de arriba, sin estirar
    l=L(W,H); X,Y=l.X,l.Y; cx=W/2; F=np.zeros(l.A.shape); by=H-6
    for s in(-1,1): trazo(l,F,curva([(cx+s*4,by-H*.40),(cx+s*W*.16,by-H*.34),(cx+s*W*.29,by-2),(cx+s*W*.40,by+.5)]),2.2,1.2); trazo(l,F,espiral(cx+s*W*.415,by-2.6,4.4,math.pi/2,1.4,-s,56),1.5,.8); acanto(l,F,cx+s*9,by-1,0 if s>0 else math.pi,W*.27,H*.24,7,1.,-s*.15); acanto(l,F,cx+s*5,by-H*.30,-math.pi/2+s*.85,H*.42,H*.13,4,1.,s*.4)
    l.relieve(F>.25,ORO,F,.33,.31); es=lambda X,Y:np.maximum(np.maximum(by-H*.60-1.4*np.cos((X-cx)/12.5*math.pi*2)-Y,Y-(by+5.5-9*np.abs((X-cx)/12.5)**1.6)),np.abs(X-cx)-11.6-1.1*np.cos((Y-by+H*.3)/(H*.5)*math.pi*2)); d=es(X,Y); l.som((es(X-1,Y-1.4)<0)&(l.A>0),.55); l.relieve(d<0,ORO,filete(d,-1.5,1.6),.36,.32); l.relieve(d<-2.9,laca,domo(d+2.9,4),.40,.3); return l,cx,by-H*.29+1.4
def remates():
    l,x,y=remate(150,38,ROJ); estrella(l,x,y,8.4); l.reduce(.25,55).save(SAL+'remate_tablero.png'); l,x,y=remate(112,30,VIO); estrella(l,x,y,6.6); l.reduce(.25,55).save(SAL+'remate_panel_casino.png'); l,x,y=remate(112,30,FEL); bolita(l,x,y,6.8,['a0a8b8','3c404c','16181e','08090c']); l.vent(x,y,4,4).pinta(np.hypot(l.vent(x,y,4,4).X-x,l.vent(x,y,4,4).Y-y)<3.9,'fffdf4'); i=l.reduce(.25,55); pixel(i,'8',x,round(y)-3,'101014',None,1,'L3'); i.save(SAL+'remate_panel_pool.png')
def casilla():                                                   # casilla blanca para teñir: loza con canto y esquinas ochavadas curvas
    W=H=31; l=L(W,H); X,Y=l.X,l.Y; dx,dy=np.minimum(X,W-X),np.minimum(Y,H-Y); d=np.maximum(caja(X,Y,.2,.2,W-.2,H-.2,2),2.7-np.hypot(dx+.2,dy+.2)); G=['ffffff','fafafa','ececec','cfcfcf','a4a4a4','747474']; m=d<0; l.relieve(m,G,domo(d,2.6)*1.0,.30,.30,esp=.2); l.som(m&(np.abs(d+3.6)<.5),.86); l.pinta(m&(d<-4.1),ramp(['f4f4f4','ffffff','f2f2f2'],(X+Y)/62)); return l.reduce(0,30)
from maquinas import estrella
P=dict(panel_casino_9slice=lambda:panel(TER,ORO,CREMA[1:],['fffaec','fbf0d6']),panel_pool_9slice=lambda:panel(FEL,BRO,CREMA[1:],['fffaec','f8eed4']),marco_tablero_9slice=marco_tablero,barra_superior_9slice=barra,caja_madera_9slice=caja_madera,caja_papel_9slice=caja_papel,surco_9slice=surco,casilla_junta=casilla)
if __name__=='__main__':
    for n in sys.argv[1:] or P: P[n]().save(SAL+n+'.png'); print(n)
    if not sys.argv[1:]: remates()
    T=Image.new('RGBA',(1460,1330),(60,40,70,255)); x=y=10; hm=0
    for n in [*P,'remate_tablero','remate_panel_casino','remate_panel_pool']:
        i=Image.open(SAL+n+'.png'); i=i.resize((i.width*3,i.height*3),0)
        if x+i.width>1450: x=10; y+=hm+10; hm=0
        T.alpha_composite(i,(x,y)); x+=i.width+10; hm=max(hm,i.height)
    T.convert('RGB').save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/pan.png')
