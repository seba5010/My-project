# Plantas de verdad (hoja por hoja) y camas mullidas para patios, hoteles y hostales.
from municipio import *
TIE=['a07a58','7a5638','583a24','3a2416','24160e']; GOMA=['7ab09a','3f7a68','245a50','153f3c','0b2629']; HOJA=['d6f08a','9ccc52','5fa03a','36742e','1e4e26','123218']; CLAR=['f2ffb8','c8ec72','94c848','64983a','3e6c2c','24441a']; BUG=['ffd0ff','f884e8','d848c0','a0288e','641560']
def hoja(f,x,y,a,L,W,ks,cortes=0,cae=0.):                       # una hoja: punta, nervio claro, mitad en sombra; cortes = hoja rasgada
    ca,sa=math.cos(a),math.sin(a)
    for s2 in range(int(L*2)+1):
        t=s2/(L*2); s=t*L; cx,cy=x+ca*s,y+sa*s+cae*t*t; w=W*math.sin(math.pi*min(1,t**.75))**.8
        for e2 in range(-int(w*2)-1,int(w*2)+2):
            e=e2/2
            if abs(e)>w: continue
            if cortes and abs(e)>w*.32 and ((s-abs(e)*.7)/L*cortes)%1<.34: continue
            f.px(round(cx-sa*e),round(cy+ca*e),ramp(ks,.30+(.20 if e*(1 if ca>0 else -1)>0 else 0)+.12*t-(.24 if abs(e)<.6 else 0)+(.16 if abs(e)>w-1 else 0)+r(.04)))
def tallo(f,x0,y0,x1,y1,k,comba=0,g=1):
    n=max(abs(x1-x0),abs(y1-y0),1)
    for i in range(int(n)+1): t=i/n; X,Y=x0+(x1-x0)*t,y0+(y1-y0)*t-comba*math.sin(t*math.pi); [f.px(round(X)+q,round(Y),ramp(k,.25+.3*q/g+r(.08))) for q in range(g)]
def monstera(seed=3,g=1.0,ks=HOJA,mac=None):                    # filodendro de hoja rasgada
    W=int(116*g); H=int(104*g)+(18 if mac else 0); f=Fa(W,H,seed); cx,by=W//2,H-8; suelo(f,cx-24*g,cx+24*g,by-1,6,120); y0=by-(20 if mac else 2)
    L=[]
    for i in range(13): a=math.radians(-176+i*172/12+random.uniform(-7,7)); L.append((a,random.uniform(26,46)*g*(1 if i%2 else .72)))
    for a,l in sorted(L,key=lambda q:math.sin(q[0])): x,y=cx+math.cos(a)*l,y0-10*g+math.sin(a)*l*.95; tallo(f,cx,y0,x,y,ks[1:],6*g); hoja(f,x-math.cos(a)*5*g,y-math.sin(a)*4,a+random.uniform(-.25,.25),random.uniform(20,27)*g,random.uniform(8.5,11)*g,ks,5,9*g)
    if mac: tiesto(f,cx,by,13*g,mac)
    return f,by,(int(cx-14*g),int(cx+14*g),10)
def tiesto(f,cx,by,w,ks,h=22):
    for y in range(by-h,by):
        t=(y-by+h)/h; q=w*(1-.30*t*t)+(1.6 if t<.2 else 0); [f.px(round(cx+e),y,ramp(ks,.14+.30*(e+q)/(2*q)+.16*t+(.2 if .18<t<.24 else 0)+(.10 if .5<t<.56 else 0)+r(.035))) for e in range(-int(q)-1,int(q)+2) if abs(e)<=q]
def gomero(seed=5,alto=118):                                    # gomero alto de hoja oscura y brillante
    f=Fa(104,alto+18,seed); cx,by=52,alto+10; suelo(f,30,74,by-1,6,120); P_=[]
    for k,(dx,h) in enumerate(((-16,.86),(3,1.0),(20,.74))):
        x1,y1=cx+dx,by-h*(alto-22); tallo(f,cx+dx*.15,by-1,x1,y1,NOG,0,2)
        for q in range(9): t=.30+.70*q/8; P_.append((cx+dx*(.15+.85*t),by-1+(y1-by+1)*t,q,k))
    for x,y,q,k in sorted(P_,key=lambda z:-z[2]):
        for s in (-1,1): a=math.radians(-90+s*random.uniform(28,78)+(0 if q<8 else -s*30)); hoja(f,x,y,a,random.uniform(19,27),random.uniform(4.8,6.4),GOMA,0,4)
    return f,by,(cx-12,cx+12,10)
def arbol_fino(seed=4,ks=CLAR,alto=150,flor=None,W=130):         # arbolito de varios troncos finos y hoja menuda
    f=Fa(W,alto+16,seed); cx,by=W//2,alto+8; suelo(f,cx-26,cx+26,by-1,6,115); C=[]
    for dx,lx in ((-22,-5),(4,1),(24,6)):
        x1,y1=cx+dx,by-alto*.60; tallo(f,cx+lx,by-1,x1,y1,NOG,-3,3)
        for q in range(7): a=math.radians(-90+random.uniform(-80,80)); l=random.uniform(14,38); X,Y=x1+math.cos(a)*l,y1+math.sin(a)*l*.9-6; tallo(f,x1,y1+8,X,Y,NOG,3); C.append((X,Y))
    for X,Y in sorted(C,key=lambda q:-q[1]):
        for q in range(34):
            a=random.uniform(0,6.28); d=random.uniform(0,17)**1.0; x,y=X+math.cos(a)*d*1.15,Y+math.sin(a)*d*.8; luz=(x-cx)/90+(y-Y)/50; z=ks[max(0,min(1,round(1+luz*1.6))):]; hoja(f,x,y,random.uniform(-.6,3.7),random.uniform(6,9),random.uniform(1.7,2.5),z if len(z)>3 else ks[2:],0,2)
        if flor:
            for q in range(5): x,y=X+random.uniform(-14,14),Y+random.uniform(-9,10); mancha(f,x,y,2.6,2.4,lambda a:.9+.15*math.sin(a*5),flor,a=.2)
    return f,by,(cx-9,cx+9,8)
def buganvilia(seed=6,W=150,H=130):                             # mata trepadora: follaje y racimos fucsia que caen
    f=Fa(W,H,seed); by=H-7; cx=W//2; suelo(f,cx-40,cx+40,by-1,7,125); [tallo(f,cx+q*7,by-1,cx+q*22,H*.45,NOG,-3,3) for q in (-1,0,1)]
    C=[(cx+random.gauss(0,W*.21),H*.40+random.gauss(0,H*.17)) for _ in range(46)]
    for X,Y in sorted(C,key=lambda q:q[1]):
        X=max(18,min(W-18,X)); Y=max(16,min(H-34,Y))
        for q in range(15): x,y=X+random.gauss(0,8),Y+random.gauss(0,6); k=max(0,min(2,round(.8+(x-cx)/W*2+(y-Y)/16))); hoja(f,x,y,random.uniform(0,6.28),random.uniform(5,8),2.3,HOJA[k:],0,1)
        if random.random()<.62:
            for q in range(17): x,y=X+random.gauss(0,8),Y+3+random.gauss(0,5); mancha(f,x,y,2.7,2.3,lambda a,s=q:.75+.35*abs(math.sin(a*1.5+s)),BUG,a=.22,k=.5); q%3 or f.px(round(x),round(y),'fff6d0')
    return f,by,(cx-24,cx+24,12)
def cinta(seed=7,mac=None,g=1.0):                               # planta de cintas
    f=Fa(64,60,seed); cx,by=32,54; suelo(f,20,44,by-1,4,115); y0=by-(18 if mac else 2)
    for i in range(30):
        a=math.radians(-172+i*164/29+random.uniform(-5,5)); L=random.uniform(17,29)*g
        for q in range(int(L*2)): t=q/(L*2); x,y=cx+math.cos(a)*L*t,y0+math.sin(a)*L*t*1.1+15*t*t; [f.px(round(x)+e,round(y),(HOJA[2+(i%2)],'eef6c4',HOJA[1+(i%3)])[e+1]) for e in ((-1,0,1) if t<.7 else (0,))]
    if mac: tiesto(f,cx,by,10,mac,18)
    return f,by,(22,42,8)
def palmera(seed=9,alto=150,W=190):                             # palmera de copa ancha con frondas plumosas
    f=Fa(W,alto+20,seed); cx,by=W//2,alto+12; suelo(f,cx-26,cx+26,by-1,6,125); yc=64
    for y in range(yc,by):
        w=5.5+4*((y-yc)/(by-yc))**3+(1.2 if (y//5)%2 else 0); [f.px(round(cx+e+3*math.sin(y/50)),y,ramp(['c8a478','9c7850','74563a','503a28','33251a'],.16+.32*(e+w)/w*.7+(.24 if y%5==0 else 0)+(.12 if (y+e*2)%7==0 else 0)+r(.06))) for e in range(-12,13) if abs(e)<=w]
    F=[]
    for i in range(24): F.append((math.radians(-205+i*230/23+random.uniform(-5,5)),random.uniform(62,86)*(1 if i%2 else .78),i))
    for a,L,i in sorted(F,key=lambda q:-abs(math.cos(q[0]))*0+random.random()):
        seco=i in(0,23); ks=['f0c070','c89040','946428','5e3e1a','3c2812'] if seco else HOJA[(0 if math.cos(a)<0 else 1):]
        for q in range(int(L)):
            t=q/L; x,y=cx+math.cos(a)*L*t,yc+math.sin(a)*L*.66*t+44*t*t*abs(math.cos(a))+10*t*t; an=math.atan2(math.sin(a)*.66+1.1*t*abs(math.cos(a)),math.cos(a)); f.px(round(x),round(y),ks[0]); f.px(round(x),round(y)+1,ks[2])
            if q%2==0 and t>.10:
                for s in (-1,1):
                    l=(13*math.sin(math.pi*min(1,t*.86+.12))+2); b=an+s*(1.0-.35*t); [f.px(round(x+math.cos(b)*j),round(y+math.sin(b)*j+.045*j*j),ramp(ks,.22+(.16 if s*math.cos(a)>0 else 0)+.03*j+r(.06))) for j in range(1,int(l))]
    for q in range(7): mancha(f,cx+random.uniform(-9,9),yc+8+random.uniform(-3,6),4,4.6,lambda a:1,['ffd88a','e89a3a','b86a20','74400f'],a=.25)
    return f,by,(cx-10,cx+10,10)
# ------------------------------------------------------------------ camas
def cama2(w=84,h=112,col=BLA,manta=None,alm=2,cab=None,fun=None,seed=8,bulto=0,lunar=0,velador=0):   # cama mullida: cabecera, almohadas gordas, sabana doblada, colcha con caida y pliegues
    cab=cab or NOG; fun=fun or BLA; f=Fa(w+18,h+16,seed); x0,x1=8,w+8; by=h+10; suelo(f,x0,x1,by-1,7,135); cx=(x0+x1)/2
    for x in range(x0-3,x1+4):                                 # cabecera curva tapizada
        u=(x-cx)/(w/2+3); top=9-6*math.cos(u*math.pi/2)**.8
        for y in range(round(top),40): b=y<top+3 or abs(u)>.955; f.px(x,y,ramp(cab,(.05+.2*(u+1)/2 if b else .28+.14*u+.10*math.sin((u+1)*math.pi*4)**2+.006*(y-top)+(.25 if abs(math.sin((u+1)*math.pi*2))<.10 else 0))+r(.03)))
        f.mul(x,round(top)+3,.75)
    for q in range(3): [f.px(round(cx+(q-1)*w*.27)+a,17+b,cab[-1] if (a,b)!=(0,0) else cab[0]) for a in (0,1) for b in (0,1)]
    for y in range(26,by-3):                                    # colchon y colcha
        c0=3.2*math.sin(max(0,(y-52))/9.)*(y>50)
        for x in range(x0-1,x1+2):
            u=(x-cx)/(w/2); lad=min(x-x0+1,x1+1-x); ks=col; t=.10+.14*(u+1)/2
            if y<52: ks=BLA; t+=.06+.05*math.sin(x*.4+y*.2)
            elif y<60: ks=BLA; t+=.02+.5*abs(y-55.5)/9
            else:
                arr=.07*math.sin(x*.11+y*.05+seed)+.05*math.sin(x*.05-y*.16)+.04*math.sin((x+y)*.23+seed*2); t+=.06+arr+(.18 if y in(60,61) else 0)
                if manta and y>by-46: ks=manta; t+=.05+(.10 if (y//3)%2 else 0)*.7+(.3 if by-47<y<by-43 else 0)
                if lunar and (x//1*7+(y//9)*31)%1==0 and ((x-x0+(y//9%2)*6)%12-5)**2+(y%9-4)**2<5: ks=lunar
            if lad<7 and y>=56: t+=.18+.04*(7-lad)+.10*math.sin(y*.5)*(lad<5)       # cae por los lados con ondas
            if y>by-16: t+=.16+.012*(y-by+16)+.12*math.sin(x*.42+seed)              # y por los pies
            lim=by-4+round(1.4*math.sin(x*.42+seed)); 
            if y<=lim and not (y>by-10 and lad<(y-by+10)*.5): f.px(x,y,ramp(ks,t+r(.03)))
    if bulto:                                                   # alguien duerme tapado hasta arriba: se levanta la frazada
        for y in range(44,by-22):
            for x in range(x0+6,x1-5):
                d=min(((x-cx-3)/(w*.30))**2+((y-(by-54))/26)**2,((x-cx+4)/(w*.21))**2+((y-(by-80))/14)**2); 
                if d<1: u=(x-cx)/(w*.3); z=1.07-.06*d-.26*max(0,u+.25)-.20*max(0,(y-by+50)/26)-(.16 if d>.86 and (u>0 or y>by-50) else 0); (f.px(x,y,ramp(manta or col,.22+.05*math.sin(y*.5+x*.2))) if y<61 else None); f.mul(x,y,z)
    if 0:
        mancha(f,cx+2,by-58,w*.27,26,lambda a:.95+.06*math.sin(a*3),manta or col,a=.20,k=.30,filo=.95); mancha(f,cx-3,by-78,w*.18,11,lambda a:.95+.06*math.sin(a*4),manta or col,a=.14,k=.30,filo=.95)
    q=w/alm
    for i in range(alm):
        X=round(x0+q*(i+.5))
        for ww,hh,Y0,ks in ((q*.45,11,37,BLA),(q*.33,8,43,fun)):   # almohadas gordas de punta redondeada
            for y in range(round(Y0-hh),round(Y0+hh)+1):
                for x in range(round(X-ww),round(X+ww)+1):
                    u,v=(x-X)/ww,(y-Y0)/hh; d=abs(u)**3.4+abs(v)**2.6
                    if d<=1: f.px(x,y,ramp(ks,.05+.12*u*(u>0)+.30*max(0,v)**1.6+.34*max(0,d-.72)+.07*math.sin(u*9+v*3)*(d>.4)*abs(u)+r(.025)))
                    elif d<1.25 and v>0: f.mul(x,y,.84)
    [f.R(x,by-3,x+4,by-1,NOG[4]) for x in (x0+2,x1-6)]; return f,by,(x0,x1,h-22)
def velador(ks=NOG,seed=4,lamp=1):                              # mesita de noche con lampara
    f=Fa(40,62,seed); by=56; suelo(f,6,33,by-1,4,120)
    for y in range(32,by-3): [f.px(x,y,ramp(ks,.22+.22*(x-6)/27+.2*(y-32)/22+(.30 if y in(43,33) else 0)+r(.035))) for x in range(6,34)]
    for x in range(4,36): c0=round(1.5*((x-20)/16)**2); [f.px(x,28+j-0+c0*0,ramp(ks,.04+.10*j+r(.03))) for j in range(4)]
    [f.R(x,by-3,x+2,by-1,ks[-1]) for x in (7,31)]; [mancha(f,20,Y,2,1.6,lambda a:1,ORO) for Y in (39,48)]
    if lamp:
        for y in range(16,28): w=1.4+2.8*math.sin((y-16)/12*math.pi)**2+(2 if y>25 else 0); [f.px(round(16+e),y,ramp(ORO,.2+.12*(e+w))) for e in range(-6,7) if abs(e)<=w]
        for y in range(3,17): w=5+(y-3)*.42; [f.px(round(16+e),y,ramp(['fffdf0','fff0c0','f8d488','dca850'],.10+.34*(e+w)/(2*w)+(.3 if y>14 else 0)+r(.03))) for e in range(-12,13) if abs(e)<=w]
    f.R(26,25,32,28,'c04a48'); f.R(26,24,32,24,'fff4e0'); return f,by,(5,35,12)
