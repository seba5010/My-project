# Estantes, vitrinas y productos para las tiendas y cafes.
from salon import *
PAL=dict(rojo=ROJ,verde=VER,azul=AZU,oro=ORO,blanco=BLA,negro=NEG,cobre=COB,pino=PINO,nogal=NOG,crema=CRE,
 rosa=['ffe0ec','ffb0cc','f07aa4','c04a78','7a284a'],menta=['d8fff0','a0ecd0','5cc8a4','2e9474','165844'],lila=['ece0ff','c8a8f0','9a70d0','6a44a0','3e2466'],cafe=['d8a878','a87044','7a4826','502c14','2e1608'],greda=['e8a070','cc7848','a4562e','78381a','4c200c'],turq=['b8f4f0','58d4d8','28a8b4','147884','0a4c58'],naranja=['ffd090','ffa040','e87818','b05010','6a2c08'])
def P(k): return PAL[k] if isinstance(k,str) else k
def K(ks): ks=P(ks); return [*ks,*[ks[-1]]*(6-len(ks))]
# --- productos: f, x izquierda, y de la base, numero -> dibujan y devuelven el ancho
def bol(f,x,cy,rx,ry,ks,a=.1,k=.6): disco(f,x,cy,rx,ry,lambda X,Y,d: ramp(P(ks),a+k*d*(.6+.4*((X-x)/rx+(Y-cy)/ry)/1.4) if (X-x)+(Y-cy)>0 else a+.12*d))
def frasco(f,x,y,n,cs=('blanco','naranja','verde','azul'),h=11):
    ks=P(cs[n%len(cs)]); h+=n%3; f.G(x,y-h+3,x+7,y,ks,.1,.5,.25); f.R(x+1,y-h,x+6,y-h+2,('ffffff','c22430','206496')[n%3]); f.R(x+1,y-6,x+6,y-3,'ffffff'); f.R(x+2,y-5,x+4,y-5,('c22430','2c6a30','206496')[n%3]); return 9
def cajita(f,x,y,n,cs=('azul','rojo','menta','oro','lila','blanco'),w=10,h=10):
    ks=P(cs[n*7%len(cs)]); h+=(n*5)%4; w+=(n*3)%4; f.G(x,y-h,x+w,y,ks,.12,.3,.25); f.R(x,y-h,x+w,y-h,ks[0]); f.R(x+2,y-h+3,x+w-2,y-h+5,'ffffff'); f.R(x+2,y-2,x+w-4,y-2,ks[-1]); return w+2
def botella(f,x,y,n,cs=('verde','oro','rojo','turq','cafe'),h=17):
    ks=P(cs[n%len(cs)]); f.G(x,y-h+6,x+6,y,ks,.05,.6,.25); f.G(x+2,y-h,x+4,y-h+6,ks,.1,.6,.2); f.R(x+2,y-h-1,x+4,y-h,('ffffff','c22430')[n%2]); f.R(x+1,y-7,x+5,y-3,'fff6e0'); f.R(x+1,y-h+7,x+1,y-8,'ffffff'); return 8
def lata(f,x,y,n,cs=('rojo','verde','oro','azul')):
    ks=P(cs[n%len(cs)]); f.G(x,y-9,x+7,y,ks,.08,.6,.15); f.R(x,y-10,x+7,y-9,MET[1]); f.R(x,y,x+7,y,MET[3]); f.R(x+1,y-6,x+6,y-4,'fff6e0'); return 9
def bolsa(f,x,y,n,cs=('oro','rojo','verde','azul','crema','lila')):
    ks=P(cs[n*3%len(cs)]); f.G(x,y-13,x+10,y,ks,.1,.4,.3); [f.px(x+i,y-13,ks[-1]) for i in range(0,11,2)]; bol(f,x+5,y-6,3,3,'crema'); return 12
def pan(f,x,y,n):
    ks=['ffe0a0','f0b868','cc8438','94541c','5a300c']
    if n%4==0: bol(f,x+7,y-3,7,4,ks,.08,.7); f.R(x+3,y-4,x+11,y-4,ks[3]); f.R(x+7,y-6,x+7,y-1,ks[3]); return 16      # marraqueta
    if n%4==1: bol(f,x+6,y-3,6,4.5,ks,.05,.8); [f.px(x+3+q*3,y-4+q%2,ks[4]) for q in range(3)]; return 14                 # amasado
    if n%4==2: [f.px(x+i,y-1-round(5*math.sin(i/14*math.pi))+j,ramp(ks,.1+.15*j+(.3 if i%4==0 else 0))) for i in range(15) for j in range(4)]; return 17   # medialuna
    f.G(x,y-7,x+12,y,ks,.1,.3,.5); f.R(x,y-7,x+12,y-6,ks[0]); [f.R(x+2+q*4,y-7,x+2+q*4,y-4,ks[3]) for q in range(3)]; return 15       # hallulla
def torta(f,x,y,n):
    a,b=(('fff6e8','rosa'),('8a5230','cafe'),('ffe07a','oro'),('d8f0c0','verde'))[n%4]; f.R(x,y-1,x+20,y,MET[1]); f.G(x+2,y-11,x+18,y-2,P(b),.15,.4,.3); f.R(x+2,y-12,x+18,y-9,a); [f.R(x+2+q*4,y-9,x+3+q*4,y-7+q%2,a) for q in range(4)]; f.R(x+2,y-6,x+18,y-6,a); [bol(f,x+4+q*4,y-13,1.7,1.7,'rojo') for q in range(4)]; return 23
def queque(f,x,y,n):
    ks=P(('rosa','cafe','oro','menta','lila')[n%5]); f.G(x+1,y-5,x+8,y,P('cafe'),.2,.4,.4); [f.R(x+1+q*2,y-5,x+1+q*2,y,P('cafe')[3]) for q in range(4)]; bol(f,x+5,y-7,5,3.6,ks,.05,.6); f.R(x+4,y-12,x+5,y-10,'e8413c'); return 12
def zapato(f,x,y,n):
    ks=P(('nogal','negro','rojo','azul','blanco','rosa')[n%6]); t=n%3
    for i in range(16):
        h=(9 if i<5 else 9-(i-5)*.8 if t!=1 else (13 if i<7 else 5)) if i<15 else 2
        for j in range(max(2,round(h))): f.px(x+i,y-2-j,ramp(ks,.15+.02*i+.04*(h-j)+(.35 if t==0 and 5<i<11 and (i+j)%3==0 else 0)))
    f.R(x,y-1,x+15,y,'ffffff' if t==0 else NEG[3]); f.R(x+1,y-1-round(9 if t!=1 else 13),x+4,y-round(9 if t!=1 else 13),ks[0]); 
    if t==2: f.R(x,y-3,x+3,y,NEG[2])
    return 19
def libro(f,x,y,n):
    ks=P(('rojo','azul','verde','nogal','oro','lila','turq','negro')[(n*5+n//3)%8]); h=13+(n*7)%5; w=3+(n*3)%3; f.G(x,y-h,x+w,y,ks,.1,.5,.2); f.R(x,y-h+3,x+w,y-h+3,ORO[1]); f.R(x,y-3,x+w,y-3,ORO[2]); return w+1
def paquete(f,x,y,n):
    w,h=(12,9,16)[n%3],(9,13,7)[n%3]; ks=['f0c890','d8a462','b07c3e','7c5224']; f.G(x,y-h,x+w,y,ks,.1,.4,.4); f.R(x+w//2-1,y-h,x+w//2+1,y,'fff0c8'); f.R(x+1,y-4,x+4,y-2,'ffffff'); f.R(x,y-h,x+w,y-h,ks[0]); return w+2
def tarro(f,x,y,n):
    ks=P(('cafe','oro','rosa','verde','crema','greda')[n%6]); f.R(x,y-13,x+9,y,'d8f0f8'); [f.px(X,Y,ramp(ks,.2+r(.3))) for X in range(x+1,x+9) for Y in range(y-9,y)]; f.R(x,y-13,x,y,'ffffff'); f.R(x+1,y-16,x+8,y-13,PINO[2]); f.R(x+1,y-16,x+8,y-16,PINO[0]); return 12
def taza(f,x,y,n):
    ks=P(('blanco','rojo','turq','oro')[n%4]); f.G(x,y-6,x+7,y,ks,.1,.5,.2); f.R(x+8,y-5,x+9,y-2,ks[2]); f.R(x+1,y-6,x+6,y-6,'5a2e14'); return 12
def queso(f,x,y,n):
    bol(f,x+7,y-5,7,3,'oro',.05,.3); f.G(x,y-5,x+14,y,P('oro'),.2,.4,.3); return 17
def fruta(f,x,y,n):
    ks=P(('rojo','naranja','verde','oro','lila')[n%5]); f.G(x,y-5,x+18,y,PINO,.1,.4,.5); [bol(f,x+3+q%5*3.4,y-6-q//5*2.6,2.4,2.2,ks) for q in (*range(10),)]; f.R(x,y-4,x+18,y-4,PINO[0]); return 21
def poblar(f,x0,x1,y,fn,s=0,junto=0,**k):
    x=x0; n=s
    while True:
        T=Fa(40,40,n); w=fn(T,4,34,n,**k)
        if x+w>x1+3: return
        fn(f,x,y,n,**k); x+=w+junto; n+=1
# --- muebles
def estante(w,filas,ks,prods,alto=20,fondo=None,letrero=None,kl='rojo',seed=5):    # estante contra el muro
    ks=P(ks); h=filas*alto+16; f=Fa(w+8,h+24,seed); by=h+18; y0=by-h; suelo(f,4,w+3,by-1,4,125); caja(f,3,y0,w+4,by,ks,.15,.25,.3); f.R(7,y0+4,w,by-6,P(fondo)[3] if fondo else ks[-1])
    for i in range(filas):
        y=y0+4+(i+1)*alto-1; [f.mul(x,y-alto+1+j,.6+.12*j) for x in range(7,w+1) for j in range(3)]
        fn=prods[i%len(prods)]; poblar(f,9,w-2,y-2,fn,i*3+seed); f.R(5,y-1,w+2,y+1,ks[0]); f.R(5,y+2,w+2,y+2,ks[-1])
        if kl: [f.R(x,y,x+6,y+2,'fff6e0') for x in range(12,w-8,22)]
    if letrero: n=f.ancho(letrero)//2+5; c0=(w+8)//2; caja(f,c0-n,y0-14,c0+n,y0-1,P(kl),.2,.2,.3); f.txt(letrero,c0-n+5,y0-11,'ffffff',P(kl)[-1])
    return f,by,(4,w+3,14)
def gondola(w,ks,a,b,seed=6,letrero=None):                      # gondola baja, con productos arriba y al frente
    ks=P(ks); f=Fa(w+8,64,seed); by=59; suelo(f,4,w+3,by-1,5,125); f.G(3,20,w+4,by,ks,.2,.2,.3); f.R(3,by-3,w+4,by,ks[-1])
    f.R(3,16,w+4,22,ks[0]); f.R(3,23,w+4,23,ks[-1]); poblar(f,6,w,20,a,seed)
    f.R(6,26,w+1,by-5,ks[-1]); poblar(f,8,w-1,by-6,b,seed+4); f.R(5,by-5,w+2,by-4,ks[0]); [f.R(x,by-4,x+6,by-2,'fff6e0') for x in range(12,w-8,20)]; [f.mul(x,26+j,.7) for x in range(6,w+2) for j in range(2)]
    return f,by,(4,w+3,30)
def vitrina(w,ks,tapa,a,b,caja_reg=True,seed=7,extra=None):     # meson de vidrio con luz y caja registradora
    ks=P(ks); tapa=P(tapa); m=w-(58 if caja_reg else 0); f=Fa(w+6,86,seed); by=81; suelo(f,2,w+3,by,4,125)
    f.G(3,62,w+2,by,ks,.2,.2,.3); f.R(3,by-3,w+2,by,NEG[2]); [f.R(x,64,x,by-4,ks[-2]) for x in range(3,w+2,20)]; [f.R(x+1,64,x+1,by-4,ks[0]) for x in range(3,w+2,20)]
    for y in range(28,62):
        for x in range(3,m+3): f.px(x,y,ramp(['fffdf0','f4ecd4','dccfae'],.1+.02*(y-28)))
    f.R(3,44,m+2,45,MET[1]); f.R(3,46,m+2,46,MET[3]); poblar(f,8,m-3,43,a,seed); poblar(f,8,m-3,60,b,seed+2); f.R(3,61,m+2,62,MET[1])
    for k in range(30):
        for q0 in range(20,m-40,84):
            for q in (0,1,2,8): f.px(q0+k+q,59-k,mez(f.P[q0+k+q,59-k],(255,255,255),.40))
    f.R(3,26,4,62,MET[1]); f.R(m+1,26,m+2,62,MET[3]); 
    for x in range(1,w+5): [f.px(x,(20 if x<m+4 else 38)+j,ramp(tapa,(.02,.12,.18,.24,.30,.75)[j]+r(.02))) for j in range(6)]
    if caja_reg:
        f.G(m+3,44,w+2,62,ks,.2,.2,.3); [f.mul(x,44+j,.65+.15*j) for x in range(m+3,w+3) for j in range(3)]; x=w-34; caja(f,x,24,x+26,41,BLA,.15,.3,.3); f.R(x+3,18,x+21,26,NEG[3]); f.R(x+5,20,x+19,24,'7fe0a0'); [f.R(x+3+i*5,30+j*4,x+5+i*5,31+j*4,NEG[2]) for i in range(4) for j in range(2)]
    if extra: extra(f)
    return f,by,(3,w+2,28)
def lampara(f,x,y,ks,largo=14):
    ks=P(ks); f.R(x,y,x,y+largo,NEG[2]); [f.px(x+e,y+largo+j,ramp(ks,.2+.4*(e+3+j)/(6+2*j))) for j in range(9) for e in range(-3-j,4+j)]; f.R(x-10,y+largo+9,x+10,y+largo+10,'fff2b0')
    for yy in range(y+largo+11,min(f.H,y+largo+60)):
        for xx in range(x-30,x+31):
            d=abs(xx-x)/(10+(yy-y-largo-11)*.4)
            if 0<=xx<f.W and d<1: f.mul(xx,yy,1+.16*(1-d)*(1-(yy-y-largo-11)/49))
def cuadro(f,x0,y0,x1,y1,fn,ks=NOG): caja(f,x0-3,y0-3,x1+3,y1+3,ks,.2,.3,.3); [fn(x,y) for y in range(y0,y1+1) for x in range(x0,x1+1)]; [f.mul(x,y1+4+j,.72+.1*j) for x in range(x0-2,x1+5) for j in range(2)]
def pizarra(f,x0,y0,w,h,tit,L,k='ffd75a'):
    caja(f,x0,y0,x0+w,y0+h,PINO,.3,.3,.3); f.G(x0+3,y0+3,x0+w-3,y0+h-3,NEG,.45,.1,.2,.05); f.txt(tit,x0+w//2-f.ancho(tit)//2,y0+7,k)
    for i,t in enumerate(L): f.txt(t,x0+8,y0+20+i*10,('ffffff','ffd0dc','c8f0ff')[i%3],None,L3)
    [f.mul(x,y0+h+1+j,.72+.1*j) for x in range(x0+2,x0+w+2) for j in range(2)]
def letrero(f,t,cx,y,ks,kt=ORO,g=1):
    ks=P(ks); n=f.ancho(t)*(2 if g else 1)//2+10; h=24 if g else 14; caja(f,cx-n,y,cx+n,y+h,ks,.35,.2,.25); [f.mul(x,y+h+1+j,.68+.1*j) for x in range(cx-n+2,cx+n+3) for j in range(3)]
    if g: grande(f,t,cx-n+10,y+7,P(kt)[:3],ks[-1])
    else: f.txt(t,cx-n+10,y+4,P(kt)[:3],ks[-1])
def piso(f,YM,tipo,a,b=None,t=24):
    a=P(a); b=P(b) if b else a
    if tipo=='tabla': return vetas(f,8,YM,f.W-9,f.H-15,a,16,.22,1,.34,90)
    for y in range(YM,f.H-14):
        for x in range(8,f.W-8):
            u,v=(x-8)//t,(y-YM)//t; i,j=(x-8)%t,(y-YM)%t; ks=a if (u+v)%2==0 or tipo=='liso' else b; sh=.10*(y-YM)/(f.H-YM)
            if tipo=='hex': v=(y-YM)//(t*3//4); u=(x-8+v%2*t//2)//t; i=(x-8+v%2*t//2)%t; j=(y-YM)%(t*3//4); ks=(a,b,a)[(u+v*2)%3]
            f.px(x,y,ramp(ks,.20+sh+r(.03)+(.26 if i==0 or j==0 else -.12 if i==1 or j==1 else .04 if i==t-1 else 0)))
def tablero(id,nombre,muro,zoc,suelo_,W=512,H=384,YM=104,puerta=None,mat='GRACIAS',matk='rojo',tubos=1,arriba=None):   # fondo completo de tienda
    S=Salon(id,nombre,W,H); m,z=P(muro),P(zoc); f=Fa(W,H,sum(map(ord,id))); f.G(0,0,W-1,YM-1,m,.12,.14,.22,.015); piso(f,YM,*suelo_)
    for x in range(W):
        for y in range(YM-26,YM): u=x%32; f.px(x,y,ramp(z,.25+.012*(y-YM+26)+r(.02)+(.28 if u==0 else -.12 if u==1 else 0)))
        f.px(x,YM-27,z[0]); f.px(x,YM-26,z[-1]); [f.px(x,YM-4+j,ramp(z,.55+.12*j)) for j in range(4)]
        for y in range(7): f.px(x,y,ramp(m,.45+.05*y))
        f.px(x,7,m[-1])
    oscuro(f,0,W-1,8,9,.72); oscuro(f,8,W-9,YM,10,.55); [f.mul(8+j,y,.76+.03*j) for y in range(YM,H-16) for j in range(8)]
    if arriba: arriba(f,W,YM)
    if tubos:
        for x in range(W//4,W,W//2): charco(f,x-90,x+90,YM+40,H-40,1.07)
    bordes(f,m,0,16,z[1]); portal(f,W//2,P(puerta or zoc)); felpudo(f,W//2,mat,P(matk)[2:]+[P(matk)[-1]],H-46)
    S.fondo(f); S.YM=YM; S.muro(0,0,W,YM+2); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-34); S.sal=(W//2-26,H-14,W//2+26,H); return S
def juego(S,L,km,ks,tapiz=None,serv=servida):                    # mesas con sus dos sillas
    S.pieza('mesa0',mesa(52,28,K(km),None,serv(0),31)); S.pieza('mesa1',mesa(52,28,K(km),None,serv(1),32))
    for k in ('este','oeste'): S.pieza('silla_'+k,silla(K(ks),k,K(tapiz) if tapiz else None,6))
    for n,(x,y) in enumerate(L): S.pon(f'mesa{n%2}',x,y); S.pon('silla_este',x-26,y); S.pon('silla_oeste',x+58,y)
