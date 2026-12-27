# Piezas nuevas de la plaza segun las fotos: arboles viejos, jacarandas, palmeras, pileta de piedra, jardineras, bancas, busto, carritos.
import sys; sys.path[:0]=['Reports/Dispatch/arte/fachadas','Reports/Dispatch/arte/interiores']
from plantas import *
O='Reports/Dispatch/arte/plaza/'
COR=['c8a888','9a7658','6e4e3a','4a3228','2e1f1a','1a1210']; PIM=['d4e68a','a4c65a','74a040','4c7a34','2f5a2e','1c3e26','122a1e']; JAC=['f0dcff','c8a0f4','9c6ce0','7446b8','4e2c88','301a5a']
AMA=['fff6a0','ffd83a','f0a81c','b86c10','6e3c0a']; NRJ=['ffd8a0','ffa050','f07028','b84818','6c2610']; GRA=['e8e4dc','c8c2b8','a49e96','7e7874','5a5654','3c3a3c']; VRO=['ffe0ec','ff9ac0','f0508c','b82460','6c1038']
def troncon(f,P,seed=0,ks=COR):                                   # tronco viejo: tramos con nudos, estrias que giran y luz a la izquierda
    for (x0,y0,w0),(x1,y1,w1) in zip(P,P[1:]):
        n=int(max(abs(x1-x0),abs(y1-y0),1)*1.4)
        for i in range(n+1):
            t=i/n; x=x0+(x1-x0)*t; y=y0+(y1-y0)*t; w=w0+(w1-w0)*t; w*=1+.10*math.sin(y*.42+seed)+.06*math.sin(y*.17+seed*2)
            for e in range(-round(w),round(w)+1):
                u=e/max(1,w); est=math.sin(e*1.25+3.2*math.sin(y*.11+seed)+y*.05); f.px(round(x+e),round(y),ramp(ks,max(0,min(.99,.30+.34*u+.16*(est>.45)-.13*(est<-.62)+r(.05)))))
def nudo(f,x,y,g,ks=COR): mancha(f,x,y,3.6*g,3*g,lambda a:1+.12*math.sin(a*3),ks,a=.36,k=.36); mancha(f,x+.4,y+.4,1.7*g,1.3*g,lambda a:1,[ks[4],ks[5]],a=.4)
def raices(f,cx,by,w,n=6,ks=COR):
    for i in range(n):
        s=-1 if i<n/2 else 1; L=w*(.9+.5*((i*7)%5)/5); a=(i%(n//2))/(n//2)
        for q in range(int(L)): t=q/L; g=max(.8,3.4*(1-t)); y=by-7+a*3+6.5*t**.7+1.2*math.sin(t*5+i); [f.px(round(cx+s*(w*.45+q)),round(y+e),ramp(ks,max(0,min(.99,.28+.16*e+.18*(s>0)+r(.05))))) for e in range(-round(g),round(g)+1)]
def follaje(f,B,ks,dens=1.0,flor=None,pf=0):                      # masa de hojitas: grupos con volumen propio, luz desde arriba a la izquierda
    for bx,by,rx,ry in sorted(B,key=lambda q:q[1]+q[3]*.3):
        for _ in range(int(rx*ry*1.5*dens)):
            a=random.uniform(0,2*math.pi); d=random.random()**.55*(1+.13*math.sin(a*5+bx)+.08*math.sin(a*9+by)); u,v=math.cos(a)*d,math.sin(a)*d; x,y=bx+u*rx,by+v*ry
            t=.40+.20*u+.34*v+random.uniform(-.11,.11); k=flor if flor and random.random()<pf*(1.15-max(0,v)) else ks; c0=ramp(k,max(0,min(.99,t))); s=random.choice((-1,1)); f.px(round(x),round(y),c0); f.px(round(x)+s,round(y),c0); f.px(round(x),round(y)+1,ramp(k,max(0,min(.99,t+.16)))); random.random()<.4 and f.px(round(x)-s,round(y)-1,ramp(k,max(0,t-.15)))
def pimiento(seed=1,W=176,H=190,ros=.10):                         # pimiento añoso: tronco lleno de nudos y ramas que caen como cortina
    f=Fa(W,H,seed); by=H-9; cx=W//2; suelo(f,cx-58,cx+60,by-1,9,120); raices(f,cx,by,17,8); s=1 if seed%2 else -1
    T=[(cx,by,17),(cx-2*s,by-14,14),(cx+4*s,by-34,12.5),(cx-3*s,by-54,11),(cx+5*s,by-76,9)]; cop=[]
    for i in range(34): a=math.pi*(1+(i+.5)/34); cop.append((cx+math.cos(a)*62+random.uniform(-6,6),62+math.sin(a)*38+random.uniform(-6,8)))
    follaje(f,[(cx+dx,56+dy,26,20) for dx,dy in((-34,6),(0,-6),(34,4),(-12,16),(16,18))],PIM[2:],.9)
    troncon(f,T,seed); [troncon(f,[(cx+5*s,by-74,7),(cx+dx*.5,by-96,5),(cx+dx,by-118,2.4)],seed+dx) for dx in(-44,-16,20,46)]
    for q,(dx,dy,g) in enumerate(((-6,18,1.5),(7,30,1.2),(-7,44,1.3),(3,60,1.0),(9,12,1.1))): nudo(f,cx+dx*s,by-dy,g)
    G=[]                                                          # guias colgantes, de atras hacia adelante
    for i in range(120): u=random.uniform(-1,1); z=random.random(); x=cx+u*74; y=54-30*math.sqrt(max(0,1-u*u))*z+20*(1-z)*abs(u)+14*(1-z); L=(38+46*abs(u)**.8)*random.uniform(.55,1.05)*(1 if abs(u)>.32 else .52); G.append((z,x,y,L,u))
    for z,x,y,L,u in sorted(G,key=lambda q:-q[0]):
        osc=.22*z+.12*u; vv=random.uniform(1.4,2.6); fa=random.random()*6
        for q in range(int(L)):
            t=q/L; X=x+2.6*math.sin(q*.09+fa)+u*7*t; Y=y+q; w=vv*(1-.55*t); tono=.24+osc+.20*t+random.uniform(-.09,.09)
            if q%2==0: f.px(round(X),round(Y),ramp(PIM,min(.99,tono+.16)))
            for sg in(-1,1):
                if (q+(sg>0))%2==0:
                    for e in range(1,round(w)+2): f.px(round(X+sg*e),round(Y+e*.7),ramp(PIM,max(0,min(.99,tono+.05*sg-.03*e))))
            if random.random()<ros*(.4+t): mancha(f,X+random.uniform(-2,2),Y,1.7,1.7,lambda a:1,['ffd0c8','f07a6a','c0403c','7a1e24'],a=.3)
    follaje(f,[(cx-30,34,28,15),(cx+4,27,32,15),(cx+36,36,26,14)],PIM,.62); return f,by,(cx-13,cx+13,12)
def jacaranda(seed=2,W=190,H=186):
    f=Fa(W,H,seed); by=H-10; cx=W//2; suelo(f,cx-62,cx+62,by-1,10,105); random.seed(seed)
    for _ in range(150): a=random.uniform(0,6.28); d=random.random()**.6; x,y=cx+math.cos(a)*d*66,by-1+math.sin(a)*d*8; f.px(round(x),round(y),ramp(JAC,random.uniform(.05,.55))); f.px(round(x)+1,round(y),ramp(JAC,random.uniform(.3,.7)))
    raices(f,cx,by,9,6); s=1 if seed%2 else -1; T=(cx+3*s,by-62)
    B=[(cx+dx,66+dy,rx,ry) for dx,dy,rx,ry in((-56,4,28,19),(-26,-24,32,22),(14,-34,33,21),(50,-12,30,22),(66,16,22,15),(-2,4,34,18),(-70,24,18,12))]
    follaje(f,[(x,y+7,a*.94,b) for x,y,a,b in B],JAC[2:],.8,PIM[3:],.25)
    troncon(f,[(cx-1,by,9),(cx-3*s,by-24,7.4),(cx+4*s,by-46,6.6),(*T,6)],seed)
    for x,y,a,b in B: mx,my=(T[0]+x)/2+random.uniform(-6,6),(T[1]+y)/2+6; troncon(f,[(*T,4.6),(mx,my,3.2),(x,y+6,1.5)],seed+x)
    for x,y,a,b in B: follaje(f,[(x+random.uniform(-a,a)*.62,y+random.uniform(-b,b)*.55,a*.40,b*.46) for _ in range(7)],JAC,.95,PIM,.10)
    return f,by,(cx-7,cx+7,9)
def florido(seed=3,W=136,H=92,ks=NRJ):                             # arbol bajo de copa abierta con flores naranjas (el de la foto, junto a las bancas)
    f=Fa(W,H,seed); by=H-7; cx=W//2; suelo(f,cx-44,cx+46,by-1,7,110); raices(f,cx,by,5,4)
    B=[(cx+dx,34+dy,rx,ry) for dx,dy,rx,ry in((-38,8,20,12),(-14,-6,24,14),(18,-8,25,14),(42,8,20,12),(2,8,26,11))]; troncon(f,[(cx-8,by,5),(cx-2,by-14,4.4),(cx+4,by-26,4)],seed)
    for x,y,a,b in B: troncon(f,[(cx+4,by-24,3),(x,y+4,1.3)],seed+x)
    for x,y,a,b in B: follaje(f,[(x+random.uniform(-a,a)*.6,y+random.uniform(-b,b)*.55,a*.46,b*.52) for _ in range(6)],PIM[:6],1.0,ks,.42)
    return f,by,(cx-5,cx+5,7)
def frondoso(seed=4,W=150,H=158,ks=HOJA,flor=None,pf=0):            # arbol redondo de hoja verde
    f=Fa(W,H,seed); by=H-9; cx=W//2; suelo(f,cx-50,cx+50,by-1,9,115); raices(f,cx,by,8,6); troncon(f,[(cx,by,8),(cx+3,by-24,6.5),(cx-2,by-50,6)],seed)
    B=[(cx+dx,62+dy,rx,ry) for dx,dy,rx,ry in((-40,12,24,20),(-22,-20,28,24),(16,-26,30,24),(42,4,25,22),(0,10,34,24),(24,24,24,15),(-20,28,24,14))]
    for x,y,a,b in B: troncon(f,[(cx-2,by-48,4),(x,y+6,1.5)],seed+x)
    for x,y,a,b in B: follaje(f,[(x,y+3,a*.9,b*.9)],ks[2:],.9); follaje(f,[(x+random.uniform(-a,a)*.6,y+random.uniform(-b,b)*.55-2,a*.42,b*.44) for _ in range(6)],ks,.95,flor,pf)
    return f,by,(cx-6,cx+6,9)
def piedra(f,x,y,rx,ry,k=0): mancha(f,x,y,rx,ry,lambda a:1+.10*math.sin(a*3+x)+.06*math.sin(a*5+y),GRA[0:5] if not k else ['dccab4','b8a088','8e7862','64523f'],a=.30,k=.34)
def jardinera(seed=5,ks=AMA,W=74,H=62):                            # jardinera de piedra con rejita y flores
    f=Fa(W,H,seed); by=H-6; cx=W//2; suelo(f,6,W-7,by-1,5,130)
    for y in range(by-24,by):
        t=(y-by+24)/24; w=29-1.6*t; [f.px(round(cx+e),y,ramp(GRA,.42+.22*e/w+.14*t+r(.05))) for e in range(-round(w),round(w)+1)]
    random.seed(seed); [piedra(f,cx+q*7.4+(3.6 if row%2 else 0)+random.uniform(-1,1),by-20+row*6.2,random.uniform(3,4.3),random.uniform(2.3,3.1)) for row in range(4) for q in range(-4,4) if abs(cx+q*7.4+(3.6 if row%2 else 0)-cx)<27]
    for x in range(cx-31,cx+32): u=(x-cx)/31; [f.px(x,by-29+j+round(.6*math.sin(x*.7)),ramp(GRA,.04+.10*j+.18*(u+1)/2+r(.04))) for j in range(6)]; f.mul(x,by-22,.72); f.mul(x,by-21,.85)
    follaje(f,[(cx+dx,by-35+dy,11,7) for dx,dy in((-18,0),(0,-3),(18,0))],HOJA[1:],1.1)
    for i in range(30): x,y=cx+random.uniform(-26,26),by-34+random.uniform(-9,6); mancha(f,x,y,2.8,2.5,lambda a:1-.22*max(0,math.cos(a*5)),ks,a=.22); f.px(round(x),round(y),NOG[2])
    for x in range(cx-28,cx+29,5): y0=by-50+round(1.4*math.cos(x)); linea(f,x,by-27,x,y0,NEG[1]); f.px(x,y0-1,NEG[0])
    for x in range(cx-28,cx+28): f.px(x,by-44,NEG[1]); f.px(x,by-31,NEG[2])
    return f,by,(8,W-9,16)
def cantero(ks,seed=6,W=104,H=40,alto=1.0,centro=None):            # macizo de flores de borde irregular, sin cajon
    f=Fa(W,H,seed); by=H-5; cx=W/2; random.seed(seed); suelo(f,8,W-9,by-1,5,100)
    for x in range(8,W-8):
        u=(x-cx)/(W/2-8); b=by-7*(1-math.sqrt(max(0,1-u*u))); [f.px(x,round(y),ramp(['8a6448','64422e','402a1e'],.3+.5*(y-by+8)/9+r(.1))) for y in range(round(b)-5,round(b)+1)]
    for x in range(8,W-8,6): u=(x+3-cx)/(W/2-8); piedra(f,x+3,by-7*(1-math.sqrt(max(0,1-u*u))),random.uniform(3,3.9),2.3)
    follaje(f,[(x,by-10+abs((x-cx)/cx)*-2,9,7) for x in range(14,W-12,10)],HOJA[1:],1.0); L=[]
    for _ in range(int(W*.55)): u=random.uniform(-1,1); L.append((cx+u*(W/2-12),by-6-random.uniform(2,17*alto)*(1-.35*u*u)))
    for x,y in sorted(L,key=lambda q:q[1]): linea(f,round(x),round(y)+2,round(x),round(y)+5,VER[2]); mancha(f,x,y,2.9,2.6,lambda a:1-.24*max(0,math.cos(a*5+x)),ks if random.random()<.82 or not centro else centro,a=.20); f.px(round(x),round(y),'fff0a0' if ks is not AMA else '8a4a10')
    return f,by,(10,W-11,8)
def lavanda(seed=7,W=92,H=44):
    f=Fa(W,H,seed); by=H-5; random.seed(seed); suelo(f,8,W-9,by-1,5,100); L=[(random.uniform(12,W-12),by-random.uniform(0,7)) for _ in range(64)]
    for x,y in sorted(L,key=lambda q:q[1]):
        d=(x-W/2)*.07+random.uniform(-2,2); h=random.uniform(18,28); tallo(f,x,y,x+d,y-h,['a8c090','78986a','4a6a4a','2c4632'],0); [ (f.px(round(x+d*(1-q/h))+e,round(y-h+q),ramp(JAC,.12+.07*q+.14*e+r(.08)))) for q in range(9) for e in(-1,0,1) if e==0 or q%2]
    return f,by,(12,W-13,8)
def mata_pasto(seed=8,W=40,H=30,ks=PIM):                           # cortadera / coiron
    f=Fa(W,H,seed); by=H-4; random.seed(seed); suelo(f,9,W-10,by-1,3,95)
    for _ in range(40): a=-math.pi/2+random.uniform(-.95,.95); hoja(f,W/2+random.uniform(-4,4),by-1,a,random.uniform(11,21),1.0,ks,0,5*abs(math.cos(a)))
    return f,by,(14,W-15,5)
def busto():                                                      # procer de bronce sobre pedestal de marmol
    f=Fa(64,128,9); by=121; cx=32; suelo(f,8,55,by-1,6,140); MAR=['fffdf6','ece6da','cfc6b8','a89e92','7a7068','544c48']; BRO=['d8c08a','a08450','6e5a38','4a4030','2e2c28','1a1c1c']
    for y0,y1,w in((by-10,by,23),(by-18,by-10,19),(by-62,by-18,13),(by-70,by-62,17)):
        for y in range(y0,y1): t=(y-y0)/(y1-y0); q=w-(1.6*math.sin(t*math.pi) if w==13 else 0); [f.px(round(cx+e),y,ramp(MAR,max(0,min(.99,.12+.30*(e+q)/(2*q)+.10*t+(.18 if e>q*.55 else 0)+.10*(math.sin(e*.5+y*.23+2*math.sin(y*.1))>.86)+r(.03))))) for e in range(-round(q),round(q)+1)]
        [f.px(x,y0,'ffffff') for x in range(cx-round(w),cx+round(w)+1)]; [f.mul(x,y1-1,.72) for x in range(cx-round(w),cx+round(w)+1)]
    mancha(f,cx,by-42,8.5,6.5,lambda a:1+.03*math.cos(a*4),ORO,a=.35); [f.R(cx-5,by-45+q*3,cx+5-(q%2)*3,by-45+q*3,ORO[4]) for q in range(3)]
    for y in range(by-88,by-69): t=(y-by+88)/19; w=7+9*t**.7; [f.px(round(cx+e),y,ramp(BRO,max(0,min(.99,.20+.42*(e+w)/(2*w)+(.18 if abs(e)<2 and t>.2 else 0)-(.12 if (e+y)%7==0 else 0)+r(.05))))) for e in range(-round(w),round(w)+1)]
    for s in(-1,1): mancha(f,cx+s*13,by-76,5,3,lambda a:1,ORO,a=.3); [f.px(cx+s*(10+q),by-73+(q%2),ORO[3]) for q in range(6)]
    mancha(f,cx,by-98,8.4,10.4,lambda a:1+.05*math.sin(a),BRO,a=.30,k=.40); mancha(f,cx,by-106,9.2,5.4,lambda a:1+.10*math.sin(a*5),BRO,a=.40,k=.4); [mancha(f,cx+s*7.6,by-97,2.6,6,lambda a:1+.1*math.sin(a*4),BRO,a=.46) for s in(-1,1)]
    for s in(-1,1): f.R(cx+s*3-1,by-100,cx+s*3+1,by-100,BRO[5]); f.px(cx+s*3,by-99,BRO[4])
    [f.px(cx,by-98+q,BRO[1 if q<3 else 4]) for q in range(5)]; f.R(cx-3,by-92,cx+3,by-92,BRO[5]); f.R(cx-2,by-93,cx+2,by-93,BRO[2]); return f,by,(9,54,16)
def banca(cara='sur'):                                             # banca de listones color miel y brazos de fierro
    f=Fa(76,50,10); by=44; suelo(f,6,69,by-1,5,130); NA=['ffcf8a','f0a052','cf7630','9c5220','6a3516']; sur=cara=='sur'
    def liston(x0,x1,y,g,q): 
        for x in range(x0,x1+1): c0=round(.8*math.sin((x-x0)/(x1-x0)*math.pi)); [f.px(x,y+j-c0,ramp(NA,max(0,min(.99,.10+.20*j+.20*(x-x0)/(x1-x0)+.09*(math.sin(x*.35+q*2+1.5*math.sin(x*.09))>.7)+r(.04))))) for j in range(g)]; f.px(x,y+g-c0,NA[4])
    if sur: [liston(8,67,8+q*6,4,q) for q in range(3)]; [liston(6,69,27+q*4,3,q+4) for q in range(3)]
    else: [liston(7,68,22+q*3,2,q+4) for q in range(2)]; [liston(8,67,9+q*6,4,q) for q in range(4)]
    for s in(0,1):
        X=10 if s==0 else 65; tallo(f,X,39 if sur else 32,X+(-3 if s==0 else 3),by-1,NEG,0,3); tallo(f,X,8,X,30,NEG,0,2)
        for q in range(26): a=q/25*math.pi; x=X+(1 if s else -1)*(1+3.4*math.sin(a)); y=24+q*.55; f.px(round(x),round(y),ramp(NEG,.2+.5*q/25)); f.px(round(x)+1,round(y),NEG[2])
        mancha(f,X,24,2.6,2.2,lambda a:1,MET,a=.3)
    return f,by,(8,67,14)
def farol_alto():                                                  # farol peatonal alto de la foto
    f=Fa(40,150,11); by=145; cx=20; suelo(f,11,28,by-1,3,130); ks=['aab4bc','78848e','545e68','383f48','22272e']
    for y in range(20,by): w=1.9+(1.6 if y>by-12 else 0)+.6*(y-20)/125; [f.px(round(cx+e),y,ramp(ks,.14+.62*(e+w)/(2*w))) for e in range(-round(w),round(w)+1)]
    mancha(f,cx,by-3,7,3,lambda a:1,ks,a=.35); mancha(f,cx,20,5,3.4,lambda a:1,ks); mancha(f,cx,13,8.5,6.4,lambda a:1 if math.sin(a)<.2 else .8,['ffffff','fff6d0','ffe08a','d89a3a'],a=.12,k=.36); mancha(f,cx,7,14,3.8,lambda a:1-.2*max(0,math.sin(a)),ks,a=.24); mancha(f,cx,3.4,3,2,lambda a:1,ks); return f,by,(16,24,5)
def basurero():
    f=Fa(34,48,12); by=43; suelo(f,6,27,by-1,4,130); ks=['8ed0a0','4ea46e','2c784c','1a5236','0f3424']
    for y in range(12,by): t=(y-12)/(by-12); w=10.4-1.5*t; [f.px(round(17+e),y,ramp(ks,max(0,min(.99,.16+.52*(e+w)/(2*w)+(.18 if (e+20)%4==0 else 0)+r(.03))))) for e in range(-round(w),round(w)+1)]
    mancha(f,17,12,12,4.4,lambda a:1,MET,a=.3); mancha(f,17,12,8.8,2.8,lambda a:1,NEG[2:],a=.4); mancha(f,17,27,4.6,4.6,lambda a:1,BLA,a=.2); [hoja(f,17,29,-math.pi/2+q,5,1.8,VER) for q in(-.7,.7)]; f.R(8,by-4,26,by-3,ks[3]); return f,by,(8,26,8)
def mote():                                                       # carrito de mote con huesillo
    f=Fa(120,118,13); by=111; suelo(f,12,107,by-1,7,140); NA=NRJ
    for x in(24,96): [f.R(x,34,x+2,78,PINO[1]),f.R(x+2,34,x+2,78,PINO[4])]
    for y in range(6,36):                                        # toldo ondulado a rayas
        for x in range(8,113):
            u=(x-60)/52; top=8+9*u*u; bot=29+2.6*abs(math.sin(x*math.pi/13))
            if top<=y<=bot: q=int((x-8)//13)%2; k=['fff8e8','f0dcc0','c8a880'] if q else ['ffb060','f08030','b85018']; f.px(x,y,ramp(k,max(0,min(.99,.08+.55*(y-top)/(bot-top)+.12*u+r(.03)))))
            elif bot<y<=bot+1: f.px(x,y,'7a3a14')
    for y in range(66,by-14):
        t=(y-66)/(by-80); 
        for x in range(14,106): u=(x-60)/46; e=abs(u)**7*4; (f.px(x,y,ramp(PINO,max(0,.16+.30*(u+1)/2+.24*t+(.22 if (y-66)%8==0 else 0)+.07*(math.sin(x*.21+y)>.8)+r(.04)))) if y<by-15-e and y>65+e*.4 else None)
    for x in range(10,111): u=(x-60)/50; [f.px(x,61+j,ramp(CRE,.06+.16*j+.2*(u+1)/2+r(.03))) for j in range(5)]; f.mul(x,67,.7)
    mancha(f,60,83,30,9.5,lambda a:1+.03*math.cos(a*10),CRE,a=.2); t='MOTE CON'; f.txt(t,60-f.ancho(t,L3)//2,77,'a04818',None,L3); t='HUESILLO'; f.txt(t,60-f.ancho(t,L3)//2,84,'a04818',None,L3)
    for x0 in(34,58): # tinajas
        for y in range(40,62): t=(y-40)/22; w=8.4*(1+.22*math.sin(t*math.pi)); [f.px(round(x0+e),y,ramp(['ffe0a0','f0a040','c06a1c','7c3c0e'],.12+.5*(e+w)/(2*w)+(.0 if t>.2 else .2)+r(.03))) for e in range(-round(w),round(w)+1)]
        mancha(f,x0,40,8.4,2.6,lambda a:1,BLA,a=.2); [mancha(f,x0+q*4,51+abs(q)*2,2.7,2.5,lambda a:1,['ffd890','e08a30','9a4c10']) for q in(-1,0,1)]
    for i in range(4): x=76+i*8; f.G(x,48,x+5,61,['fff8f0','ffd890','e89a40','b86a1c'],.05,.2,.6); f.R(x,48,x+5,49,'ffffff'); mancha(f,x+2.5,52,2,1.8,lambda a:1,NRJ)
    for x0 in(32,88): # ruedas de rayos
        cy=by-10
        for j in range(-11,12):
            for i in range(-11,12):
                d=math.hypot(i,j); a=math.atan2(j,i); (f.px(x0+i,cy+j,ramp(ROJ,.2+.4*(i+j+16)/32)) if 8<d<11 else f.px(x0+i,cy+j,ramp(PINO,.3+r(.1))) if d<8 and abs(math.sin(a*4))<1.1/max(1.1,d) else None)
        mancha(f,x0,cy,2.8,2.8,lambda a:1,ORO)
    tallo(f,106,72,118,64,PINO,0,2); return f,by,(12,107,18)
def globos():
    f=Fa(72,120,14); by=113; cx=36; suelo(f,24,48,by-1,4,130); L=[]
    for y in range(74,by-4): w=1.4; [f.px(round(cx+e),y,ramp(MET,.2+.4*(e+1))) for e in(-1,0,1)]
    mancha(f,cx,by-4,10,4,lambda a:1+.05*math.sin(a*6),ROJ,a=.3); CO=[ROJ,AZU,AMA,VER,JAC,VRO,NRJ]
    for i in range(15): a=i*2.4; d=math.sqrt(i/15)*24; L.append((cx+math.cos(a)*d,34+math.sin(a)*d*.95,i))
    for x,y,i in sorted(L,key=lambda q:-q[2]): tallo(f,round(x),round(y+9),cx,76,['c8c8d0','808890'],-3)
    for x,y,i in sorted(L,key=lambda q:-q[2]):
        k=CO[i%7]; mancha(f,x,y,8.2,9.6,lambda a:1-.10*max(0,math.sin(a))**3,k,a=.22,k=.40); hoja(f,x,y+9,math.pi/2,3,1.6,k[2:]); [f.px(round(x-3+q),round(y-5-q//2+q),'ffffff') for q in(0,1)]; f.px(round(x-4),round(y-3),'ffffff')
    return f,by,(26,46,6)
def bandera():                                                    # mastil con bandera chilena flameando
    f=Fa(88,190,15); by=184; cx=14; suelo(f,4,26,by-1,4,130); mancha(f,cx,by-3,11,4,lambda a:1,GRA,a=.3)
    for y in range(8,by-3): [f.px(cx+e,y,ramp(MET,.12+.3*(e+1))) for e in(-1,0,1)]
    mancha(f,cx,6,3,3,lambda a:1,ORO)
    for i in range(66):
        dy=4*math.sin(i*.16)*(i/66)**.6+i*.07; som=.5+.5*math.cos(i*.16)
        for j in range(44): k=['5a8ad8','2a58b0','163a80'] if j<22 and i<24 else ['ffffff','f0eef2','c0bccc'] if j<22 else ['ff7a78','d8262e','961420']; f.px(cx+2+i,round(12+j+dy),ramp(k,max(0,min(.99,.20+.50*(1-som)+r(.03)))))
    X,Y=cx+14,24; [f.px(X+i,Y+j,'ffffff') for i in range(-7,8) for j in range(-7,8) if math.hypot(i,j)<7*(.46+.54*max(0,math.cos(((math.degrees(math.atan2(j,i))+90+36)%72-36)*math.pi/72*1.25))**3)]
    return f,by,(8,20,6)
def palomas():
    f=Fa(64,30,16); PA=['f0f0f6','b8bcc8','848a9c','565c70','363a4a']
    for x,y,s,come in((12,20,1,0),(27,25,-1,1),(42,18,1,1),(54,25,-1,0)):
        suelo(f,x-5,x+5,y+3,2,110); mancha(f,x,y,5.2,3.2,lambda a:1,PA,a=.35); hoja(f,x-s*2,y-1,math.pi if s>0 else 0,8,2,PA[1:]); hy=y+1 if come else y-4; mancha(f,x+s*5,hy,2.3,2.2,lambda a:1,PA[2:],a=.2); f.px(x+s*8,hy+(1 if come else 0),'f0a040'); f.px(x+s*4,hy+2 if not come else hy-1,'58b088'); f.px(x+s*5,hy-1,'201820'); f.px(x-1,y+3,'e06a50'); f.px(x+2,y+3,'e06a50')
    return f,26,None
def pileta(W=272,H=232):                                          # fondo nuevo del memorial: borde de piedra ancho, canto rodado y espejo de agua
    f=Fa(W,H,17); cx,cy=W/2,H/2-3; random.seed(17); 
    for y in range(H):
        for x in range(W):
            u,v=(x-cx)/(W/2-3),(y-cy)/(H/2-9); d=math.hypot(u,v); a=math.atan2(v,u)
            if v>0 and d>1: # canto del borde que da al frente
                d2=math.hypot(u,(y-7-cy)/(H/2-9))
                if d2<=1: f.px(x,y,ramp(GRA,.62+.2*(u+1)/2+(.2 if abs(math.sin(a*14))<.05 else 0)+r(.05)))
            if d<=1:
                if d>.86: j=abs(math.sin(a*14))<.035; f.px(x,y,ramp(GRA,.10+.16*(u+v+1.4)/2.8+(.30 if j else 0)+(.14 if d>.985 else 0)-(.06 if .955<d<.975 else 0)+.05*(random.random()<.12)+r(.03)))
                elif d>.845: f.px(x,y,ramp(GRA,.80))
                elif d>.56: f.px(x,y,ramp(['8a7c6c','6a5e52','4a423c'],.4+r(.1)))
                else:
                    w=math.sin(x*.16+2.2*math.sin(y*.13))+math.sin(y*.30+x*.07); f.px(x,y,ramp(['dcfaff','94dcec','4cb0cc','2a86a8','1a6080'],max(0,.52+.16*v-.10*u-(.30 if w>1.55 else 0)+(.10 if d>.53 else 0)+r(.02))))
    L=[]                                                          # canto rodado
    for _ in range(1500): a=random.uniform(0,6.283); d=random.uniform(.585,.835); L.append((cx+math.cos(a)*d*(W/2-3),cy+math.sin(a)*d*(H/2-9),a,d))
    S_=[]
    for x,y,a,d in L:
        if all((x-p)**2+((y-q)*1.25)**2>34 for p,q in S_): S_.append((x,y)); piedra(f,x,y,random.uniform(3.3,4.4),random.uniform(2.6,3.4),random.random()<.35)
    for i in range(170): a=random.uniform(0,6.283); x,y=cx+math.cos(a)*(W/2-3)*.86,cy+math.sin(a)*(H/2-9)*.86; 0<math.sin(a) or [f.mul(round(x),round(y)+j,.72+.04*j) for j in range(7)]
    return f,H-6,None
Z={'pimiento_a':lambda:pimiento(1),'pimiento_b':lambda:pimiento(4,168,180,.16),'jacaranda_a':lambda:jacaranda(2),'jacaranda_b':lambda:jacaranda(5,176,172),'florido':florido,'frondoso_a':lambda:frondoso(4),'frondoso_b':lambda:frondoso(8,140,148,PIM[:6],VRO,.12),'palmera_a':lambda:palmera(9,176,200),'palmera_b':lambda:palmera(12,150,184),
'jardinera_amarilla':jardinera,'jardinera_naranja':lambda:jardinera(9,NRJ),'jardinera_rosa':lambda:jardinera(12,VRO),'cantero_rosas':lambda:cantero(ROJ,6,centro=VRO),'cantero_margaritas':lambda:cantero(BLA,7,96,38,centro=AMA),'cantero_gazanias':lambda:cantero(NRJ,8,centro=AMA),'cantero_violetas':lambda:cantero(JAC,9,88,36,.8,VRO),'lavanda':lavanda,'pasto_a':mata_pasto,'pasto_b':lambda:mata_pasto(3,46,34,CLAR),
'busto':busto,'banca_sur':banca,'banca_norte':lambda:banca('norte'),'farol_alto':farol_alto,'basurero':basurero,'mote':mote,'globos':globos,'bandera':bandera,'palomas':palomas,'pileta':pileta}
if __name__=='__main__':
    sel=sys.argv[1:] or list(Z); T=[]
    for n in sel: f,by,col=Z[n](); f.im.save(f'{O}{n}.png'); T.append((n,f.im)); print(n,f.W,f.H,by,col,flush=True)
    A=Image.new('RGBA',(1500,1300),(108,150,72,255)); x=y=8; h=0
    for n,i in sorted(T,key=lambda q:-q[1].height):
        if x+i.width>1490: x=8; y+=h+8; h=0
        if y+i.height>1290: break
        A.alpha_composite(i,(x,y)); x+=i.width+8; h=max(h,i.height)
    A.convert('RGB').save('Reports/QA_Capturas/plaza_piezas.png')
