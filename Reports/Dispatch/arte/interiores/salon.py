# Piezas comunes de los interiores: 32 px por casilla. Cada local arma su plano aqui y sale el dibujo y el .json del juego.
import sys, math, json, random, os; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from piezas import *
D='Reports/Dispatch/arte/interiores/'
NEG=['5a616c','3a404a','262b33','181b21','0e1014']; ROJ=['ff8a78','e8413c','c22430','8e1624','5c0e1a']; MET=['f4f7f9','cfd8de','a3b0b9','75838d','4b5761','2e373f']
ORO=['fff2b0','ffd75a','f0ae2a','b8741a','7a4710']; VER=['b8e07a','7fbf4a','4c9438','2c6a30','184526']; CRE=['fffaf0','f7efdf','ebe0ca','d9cbb1','bfae92']
PINO=['ffd79a','f2b56a','d9924a','b36f32','86501f','5a3413']; NOG=['c08a5a','98623a','744626','55311a','3a2010','26140a']; BLA=['ffffff','eef2f4','d5dde2','b2bdc5','8b98a2','66727c']
COB=['ffd0a0','e89a5a','b8683a','7e4224','4a2414']; AZU=['8fd0ee','55aede','2f86bf','206496','164868','0f3350']
def mez(a,b,t): return tuple(round(x*(1-t)+y*t) for x,y in zip(a[:3],b[:3]))+(255,)
def pega(f,im,x,y):
    q=im.load()
    for j in range(im.height):
        for i in range(im.width):
            if q[i,j][3]>127: f.px(x+i,y+j,q[i,j][:3]+(255,))
def caja(f,x0,y0,x1,y1,ks,a=.2,h=.25,v=.3,n=.02):
    f.G(x0,y0,x1,y1,ks,a,h,v,n)
    for x in range(x0,x1+1): f.px(x,y0,ramp(ks,.02)); f.px(x,y1,ramp(ks,.92))
    for y in range(y0+1,y1): f.px(x0,y,ramp(ks,.10)); f.px(x1,y,ramp(ks,.80))
def suelo(f,x0,x1,y,h,al=95):
    m=(x0+x1)/2; w=(x1-x0)/2+3
    for x in range(int(x0-4),int(x1+5)):
        for j in range(-h,h+1):
            d=((x-m)/w)**2+(j/h)**2
            if d<1 and 0<=x<f.W and 0<=y+j<f.H and f.P[x,y+j][3]==0: f.P[x,y+j]=(30,26,34,int(al*(1-d)**.7))
def oscuro(f,x0,x1,y,n,f0=.6):                                  # sombra que cae sobre el fondo ya pintado
    for j in range(n):
        for x in range(x0,x1+1): f.mul(x,y+j,f0+(1-f0)*j/n)
def charco(f,x0,x1,y0,y1,k=.8):                                 # mancha de sombra o de luz sobre el piso
    mx,my,a,b=(x0+x1)/2,(y0+y1)/2,(x1-x0)/2,(y1-y0)/2
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            d=((x-mx)/a)**2+((y-my)/b)**2
            if d<1: f.mul(x,y,1+(k-1)*(1-d)**.6)
def disco(f,cx,cy,rx,ry,fn):
    for y in range(int(cy-ry)-1,int(cy+ry)+2):
        for x in range(int(cx-rx)-1,int(cx+rx)+2):
            d=((x-cx)/rx)**2+((y-cy)/ry)**2
            if d<=1:
                k=fn(x,y,d)
                if k: f.px(x,y,k)
def linea(f,x0,y0,x1,y1,k,g=1):
    n=max(abs(x1-x0),abs(y1-y0),1)
    for i in range(n+1):
        x,y=round(x0+(x1-x0)*i/n),round(y0+(y1-y0)*i/n)
        for q in range(g): f.px(x+q,y,k)
def grande(f,t,x,y,ks,som,F=L5,e=2):                            # letra al doble con volumen
    w=f.ancho(t,F); g=Fa(w+2,12,1); g.txt(t,0,4,ks,None,F); 
    for s in (1,0):
        for j in range(12):
            for i in range(w+1):
                if g.P[i,j][3]:
                    for q in range(e*e):
                        X,Y=x+i*e+q%e,y+(j-4)*e+q//e
                        if s: f.mul(X+2,Y+3,.78)
                        else: f.px(X,Y,g.P[i,j])
                    if not s and (j==11 or not g.P[i,j+1][3]):
                        for q in range(e): f.px(x+i*e+q,y+(j-4)*e+e,som)
    return w*e
def vetas(f,x0,y0,x1,y1,ks,paso=12,a=.2,horiz=1,junta=.34,largo=70):  # tablas de madera
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            p,q=(y-y0,x-x0) if horiz else (x-x0,y-y0); n=p//paso; e=p%paso; ph=(n*37)%largo; m=(q+ph)//largo
            random.seed(n*911+m*77+x0); k=random.uniform(-.07,.09); random.seed(x*131+y*7919)
            g=.045*math.sin((q+ph)/9+n*2.3+e*.9)+.03*math.sin(q/3.1+e*2.1+n)
            t=a+k+g+r(.02)+(-.09 if e==0 else junta if e==paso-1 else 0)+(.28 if (q+ph)%largo==0 else 0); f.px(x,y,ramp(ks,t))
# ------------------------------------------------------------------ muebles (devuelven (dibujo, fila de los pies, colision))
def mesa(w=58,h=30,ks=PINO,mantel=None,cosas=None,seed=3):      # mesa rectangular vista en 3/4
    f=Fa(w+10,h+26,seed); x0,x1=5,w+4; y0,y1=6,6+h; pie=y1+15; suelo(f,x0,x1,pie-1,5,115)
    for x in (x0+2,x1-6):
        for y in range(y1,pie): 
            for i in range(5): f.px(x+i,y,ramp(ks,(.35,.45,.55,.68,.9)[i]+.12*(y-y1)/14))
        f.R(x,pie-1,x+4,pie-1,ks[5])
    if mantel: 
        for y in range(y0,y1+8):
            for x in range(x0,x1+1):
                e=y-y1; q=.12+.12*(x-x0)/w+.10*(y-y0)/h+r(.012); 
                if e>0: q+=.22+.10*math.sin(x/2.6)+.03*e
                f.px(x,y,ramp(mantel,q))
        for x in range(x0,x1+1): f.px(x,y1+7,mantel[3]); f.px(x,y0,mantel[0])
    else:
        vetas(f,x0,y0,x1,y1,ks,8,.16)
        for x in range(x0,x1+1): 
            f.px(x,y0,ks[0]); f.px(x,y1,ramp(ks,.15))
            for j in range(1,6): f.px(x,y1+j,ramp(ks,.42+.09*j+.08*(x-x0)/w+r(.02)))
            f.px(x,y1+6,ks[5])
        for y in range(y0,y1+1): f.px(x0,y,ramp(ks,.08)); f.px(x1,y,ramp(ks,.5))
    if cosas: cosas(f,x0,y0,x1,y1)
    return f,pie,(x0,x1,h//2+10)
def silla(ks=PINO,cara='sur',tapiz=None,seed=4):                # cara: hacia donde mira quien se sienta
    f=Fa(30,46,seed); pie=42; suelo(f,5,24,pie-1,4,110); ta=tapiz or ks
    pat=lambda xs,a,b:[f.px(x+i,y,ramp(ks,(.3,.45,.62,.85)[i])) for x in xs for y in range(a,b) for i in range(4)]
    if cara=='sur':                                             # respaldo atras, asiento adelante
        pat((5,21),27,pie); caja(f,5,3,24,22,ks,.14,.2,.3); f.R(12,8,17,16,ks[5]); f.R(13,9,17,16,ks[4]); f.R(12,8,17,8,ks[5])
        f.G(4,22,25,29,ta,.10,.2,.2); f.R(4,22,25,22,ta[0]); f.R(4,30,25,32,ramp(ks,.7)); f.R(4,33,25,33,ks[5])
    elif cara=='norte':                                         # se ve el respaldo por detras
        pat((5,21),30,pie); f.G(5,9,24,14,ta,.08,.2,.2); caja(f,4,12,25,33,ks,.24,.2,.35); f.R(12,17,17,25,ks[5]); f.R(13,18,17,25,ta[2]); f.R(4,12,25,12,ks[0])
    else:                                                       # de perfil
        pat((5,20),27,pie); f.G(4,21,25,29,ta,.12,.2,.25); f.R(4,21,25,21,ta[0]); f.R(4,30,25,32,ramp(ks,.7)); f.R(4,33,25,33,ks[5])
        for y in range(4,30):
            for i in range(5): f.px(4+i,y,ramp(ks,(.05,.3,.42,.55,.85)[i]+.1*(y-4)/26))
        f.R(4,3,8,3,ks[0])
        if cara=='oeste': f.im=f.im.transpose(Image.FLIP_LEFT_RIGHT); f.P=f.im.load()
    return f,pie,(4,25,14)
def quitasol(ks=BLA,ri='c22430',seed=6):
    f=Fa(116,112,seed); cx=58; pie=106; suelo(f,40,76,pie-2,5,120)
    f.R(cx-1,60,cx+1,pie-3,NOG[2]); f.R(cx-1,60,cx-1,pie-3,NOG[0]); disco(f,cx,pie-4,11,4,lambda x,y,d: ramp(NEG,.15+.5*(x-cx+11)/22+.1*(y-pie+4))); f.R(cx-1,pie-10,cx+1,pie-5,NOG[1])
    for y in range(6,62):                                       # lona de 8 gajos
        for x in range(2,114):
            dx,dy=(x-cx)/55,(y-36)/27; a=math.atan2(dy,dx); lim=.90+.10*abs(math.cos(a*4)); d=(dx*dx+dy*dy)**.5
            if d<lim:
                g=(a+math.pi)/(math.pi/4); q=g%1; t=.10+.16*(dx+1)/2+.26*max(0,dy)+.16*(int(g)%2)+.10*d; 
                if q<.05 or q>.95: t+=.24
                elif q<.12: t-=.08
                k=ramp(ks,t+r(.01)); 
                if d>lim-.10: k=mez(k,c(ri),.85)
                f.px(x,y,k)
    disco(f,cx,33,4,3,lambda x,y,d: ramp(ks,.05+.5*d)); f.R(cx-1,27,cx,31,ORO[2])
    return f,pie,(49,67,10)
def maceta(ks=BLA,flor=None,alto=1.0,seed=21,franja=None):
    f=Fa(40,64,seed); suelo(f,9,31,59,4,120)
    for n in range(19):
        a=math.radians(-170+n*160/18+random.uniform(-6,6)); L=random.uniform(17,26)*(1 if n%2 else .8)*alto; k=random.uniform(-.1,.12)+(.25 if n%3==0 else 0)
        for q in range(int(L*2)):
            u=q/(L*2); x=20+math.cos(a)*L*u*.86; y=41+math.sin(a)*L*u*1.2+9*u*u*abs(math.cos(a)); w=2.4*math.sin(math.pi*min(1,u*.93+.07))
            for e in range(-3,4):
                if abs(e)<=w: f.px(round(x+e*abs(math.sin(a))),round(y+e*abs(math.cos(a))),ramp(VER,.30+k+.10*e-.2*u+(.0 if e else -.18)))
        if flor and n%2: 
            for i,j in ((0,0),(1,0),(0,1),(-1,0),(0,-1),(1,1)): f.px(round(x)+i,round(y)+j,ramp(flor,.1+.2*(i+j+1)))
    for y in range(40,60):
        w=12-(y-40)*.24
        for x in range(7,34):
            if abs(x-20)<=w: f.px(x,y,ramp(ks,.12+.026*(x-20+w)+.012*(y-40)+r(.012)))
    f.R(7,39,33,41,ks[1]); f.R(7,39,33,39,ks[0]); f.R(9,40,31,40,'4a3524')
    if franja: f.R(10,48,30,50,franja)
    return f,60,(8,32,12)
def plato(f,x,y,k='e8413c',v='f0ae2a'): disco(f,x,y,6,3.4,lambda X,Y,d: 'b2bdc5' if d>.8 else 'ffffff'); disco(f,x,y-1,3.2,1.7,lambda X,Y,d: k if X<x else v)
def vaso(f,x,y,k='f0ae2a'): f.R(x,y-6,x+3,y,'dff3fc'); f.R(x,y-4,x+3,y,k); f.px(x,y-3,'ffffff'); f.R(x,y,x+3,y,'8b98a2')
# ------------------------------------------------------------------ salon
class Salon:
    def __init__(s,id,nombre,W=640,H=384): s.id,s.nombre,s.W,s.H=id,nombre,W,H; s.S={}; s.M=[]; s.G=[]; s.muros=[]; s.puntos=[]; s.pasos=[]; s.ent=None; s.sal=None
    def fondo(s,f): s.S['fondo']=(f,0,None)
    def pieza(s,k,t): s.S[k]=t
    def pon(s,k,x,y): s.M.append((k,x,y))                      # x izquierda, y de los pies (desde arriba)
    def gente(s,n,x,y,fila=0,mira='abajo',solo=0): s.G.append((n,x,y,fila,mira,solo))
    def muro(s,x0,y0,x1,y1): s.muros.append((x0,y0,x1,y1))
    def punto(s,i,x,y,t,a,ra=30): s.puntos.append((i,x,y,t,a,ra))
    def escalera(s,x,y,destino,texto,llegada,ra=30,id_=None,destino_punto=None): s.pasos.append((id_ or f'paso{len(s.pasos)+1}',x,y,destino,texto,llegada,ra,destino_punto))  # escala o puerta que lleva a otro piso o sala; llegada = donde aparece quien viene de alla
    def guarda(s,muestra):
        for k,(f,p,q) in s.S.items(): f.im.save(f'{D}{s.id}_{k}.png')
        e=s.S['fondo'][0].im.copy(); L=[(y,s.S[k][0].im,x,y-s.S[k][1]) for k,x,y in s.M]
        for n,x,y,fi,_,_ in s.G:
            q=f'Reports/Dispatch/arte/personal/listo/{n}.png'; q2=f'Assets/_Projet/Generated/CharacterSprites/{n}/movimientos_rnormal_reconstructed.png'
            if os.path.exists(q): h=Image.open(q).convert('RGBA').crop((0,0,128,128)).resize((40,40),Image.LANCZOS)   # NPC propio del local
            elif os.path.exists(q2): h=Image.open(q2).convert('RGBA').crop((0,fi*128,128,fi*128+128)).resize((40,40),Image.LANCZOS)
            else: continue
            L.append((y,h,x-20,y-39))
        for y,i,x,t in sorted(L,key=lambda q:q[0]): z=Image.new('RGBA',e.size,(0,0,0,0)); z.paste(i,(x,t)); e=Image.alpha_composite(e,z)
        e.convert('RGB').resize((s.W*2,s.H*2),0).save(muestra)
        R=lambda a:{'x':a[0],'y':s.H-a[3],'ancho':a[2]-a[0],'alto':a[3]-a[1]}; J={'id':s.id,'nombre':s.nombre,'anchoPx':s.W,'altoPx':s.H,'fondo':f'Interiores/{s.id}_fondo','entradaX':s.ent[0],'entradaY':s.H-s.ent[1],'salida':R(s.sal),'muros':[R(m) for m in s.muros],'muebles':[],'personas':[],'puntos':[]}
        for k,x,y in s.M:
            f,p,q=s.S[k]; m={'sprite':f'Interiores/{s.id}_{k}','x':x,'pieY':s.H-y,'desdePieSprite':f.H-p}
            m['colisionador']={'x':q[0],'y':0,'ancho':q[1]-q[0]+1,'alto':q[2]} if q else {'x':0,'y':0,'ancho':0,'alto':0}; J['muebles'].append(m)
        for n,x,y,_,mi,solo in s.G:
            if not solo: J['personas'].append({'personaje':n,'x':x,'pieY':s.H-y,'mirada':mi})
        for i,x,y,t,a,ra in s.puntos: J['puntos'].append({'id':i,'x':x,'y':s.H-y,'radio':ra,'texto':a,**({'accion':t[1:]} if t[:1]=='@' else {'accion':'decir','dice':t})})   # '@algo' = accion del juego
        if s.pasos: J['pasos']=[{'id':i,'x':x,'y':s.H-y,'radio':ra,'destino':d,'destinoPaso':dp or '','texto':t,'llegadaX':l[0],'llegadaY':s.H-l[1]} for i,x,y,d,t,l,ra,dp in s.pasos]
        json.dump(J,open(f'{D}{s.id}.json','w',encoding='utf-8'),ensure_ascii=False,indent=1); print(s.id,len(s.M),'muebles',muestra)
# ------------------------------------------------------------------ piezas de hoteles y patios
PIED=['f6ecdc','e2d2ba','c8b496','a49074','7c6a54','54463a']
def arbol(ks=VER,flor=None,seed=13,ancho=1.0,pie=122):
    f=Fa(120,pie+8,seed); cx=60; suelo(f,28,92,pie-3,8,125)
    for a in range(0,360,20): x=cx+27*math.cos(math.radians(a)); y=pie-6+7*math.sin(math.radians(a)); disco(f,x,y,5.4,4,lambda X,Y,d: ramp(PIED,.1+.7*d+r(.04)))
    disco(f,cx,pie-7,22,5,lambda x,y,d: ramp(['7a5236','54361f','362012'],.3+r(.25)))
    for q in range(-1,2):
        for j in range(pie-56): w=(5.4 if q==0 else 2.8)-j*.05; x=cx+q*max(0,(j-16)*.55)+1.5*math.sin(j/9); [f.px(round(x+e),pie-8-j,ramp(NOG,.35+.10*(e+w)+(.2 if (j+e)%6==0 else 0)+r(.05))) for e in range(-6,7) if abs(e)<=w and (q==0 or j>16)]
    M=[(random.gauss(0,20*ancho),random.gauss(-4,12)) for _ in range(60)]
    for (a,b) in sorted(M,key=lambda q:q[1]):
        R0=random.uniform(8,13); a=max(-44,min(44,a)); b=max(-26,b); kk=.32+.006*(a+b*1.2)+random.uniform(-.08,.08); X0,Y0=cx+a,42+b
        disco(f,X0,Y0,R0,R0*.78,lambda x,y,d: ramp(ks,kk+.22*((x-X0)+(y-Y0)*1.3)/R0+(.16 if (x*5+y*3)%7<2 else -.10 if (x*3+y*7)%11==0 else 0)+r(.05)) if d<.7 or (x*7+y*13)%5<3 else None)
        if flor and random.random()<.6: 
            for _ in range(5): X,Y=round(X0+random.uniform(-R0,R0)*.7),round(Y0+random.uniform(-R0,R0)*.5); [f.px(X+i,Y+j,ramp(flor,.1+.3*(i+j))) for i,j in ((0,0),(1,0),(0,1),(1,1))]
    return f,pie,(cx-24,cx+24,14)
def recepcion(ks=NOG,tapa=PINO,ac=ORO,w=150,seed=8):            # meson con campanilla, libro, computador y flores
    f=Fa(w+4,74,seed); by=69; suelo(f,2,w,by,4,125)
    for y in range(32,by+1):
        for x in range(3,w): u=(x-3)%((w-3)//4); e=min(u,(w-3)//4-1-u,y-32,by-y); f.px(x,y,ramp(ks,.24+.12*(x-3)/w+.2*(y-32)/38+(.30 if e==4 else -.10 if e==5 else .12 if e>5 else 0)+r(.025)))
    f.R(3,by-3,w-1,by,ks[-1]); [f.px(x,by-4,ramp(ac,.3)) for x in range(3,w)]
    vetas(f,1,22,w+2,30,tapa,9,.12); [f.px(x,22,tapa[0]) for x in range(1,w+3)]; [f.px(x,31,tapa[-1]) for x in range(1,w+3)]; [f.mul(x,32+j,.6+.15*j) for x in range(3,w) for j in range(3)]
    disco(f,18,24,5,4,lambda x,y,d: ramp(ORO,.05+.09*(x-13)) if y<25 else None); f.R(12,25,24,26,NOG[4]); f.R(18,18,18,20,ORO[2])
    f.R(32,18,52,27,'fffaf0'); f.R(42,18,42,27,'b8a282'); [f.R(34,20+q*2,40,20+q*2,'8a9aa8') for q in range(3)]; f.R(48,14,49,23,'2f86bf')
    caja(f,w-56,6,w-28,22,NEG,.15,.3,.3); f.R(w-54,8,w-30,19,'5bb6e0'); f.R(w-52,10,w-40,10,'ffffff'); f.R(w-52,12,w-34,12,'d8f0fc'); f.R(w-44,22,w-38,25,NEG[2])
    for q in range(20): a=random.uniform(-2.6,-.5); L=random.uniform(4,14); x,y=w-12+math.cos(a)*L,16+math.sin(a)*L; linea(f,w-12,17,round(x),round(y),ramp(VER,random.random()*.7)); f.R(round(x),round(y),round(x)+1,round(y)+1,random.choice(('ff8ab0','ffd75a','ffffff','ff9a5a'))) if q%2 else None
    f.G(w-16,15,w-8,26,AZU,.15,.4,.3); return f,by,(3,w,26)
def llavero(f,x0,y0,n=6,m=2,ks=NOG):                            # tablero con llaves colgando
    x1,y1=x0+n*13+4,y0+m*15+6; caja(f,x0,y0,x1,y1,ks,.2,.3,.3); [f.mul(x,y1+1+j,.75+.1*j) for x in range(x0+1,x1+2) for j in range(2)]
    for j in range(m):
        for i in range(n):
            x,y=x0+5+i*13,y0+5+j*15; f.R(x,y,x+9,y+12,ks[-1]); f.R(x,y,x+9,y,ks[-2] if len(ks)>5 else ks[-1])
            if (i*3+j*5)%4: f.R(x+4,y+2,x+5,y+7,ORO[1]); f.R(x+3,y+2,x+6,y+3,ORO[2]); f.R(x+3,y+8,x+7,y+11,('c22430','2f86bf','2c6a30')[(i+j)%3])
def sofa(ks,w=62,seed=5):
    f=Fa(w+8,46,seed); by=41; suelo(f,4,w+3,by-1,4,120)
    for y in range(6,24): [f.px(x,y,ramp(ks,.14+.12*(x-6)/w+.02*(y-6)+(.22 if (x-6)%(w//2)==0 else 0)+r(.02))) for x in range(6,w+2) if not (y<8 and (x<8 or x>w-1))]
    for y in range(22,34): [f.px(x,y,ramp(ks,.06+.12*(x-6)/w+.025*(y-22)+(.24 if (x-6)%(w//2)==0 else 0)+r(.02))) for x in range(6,w+2)]
    for x0 in (3,w-3): f.G(x0,17,x0+7,36,ks,.12,.3,.3); f.R(x0,17,x0+7,17,ks[0])
    f.R(6,34,w+1,36,ramp(ks,.8)); [f.R(x,37,x+2,by-1,NOG[4]) for x in (6,w-2)]
    f.G(14,13,26,24,ORO,.1,.3,.3); f.G(w-20,13,w-8,24,BLA,.1,.3,.3); return f,by,(4,w+3,18)
def reposera(ks=BLA,seed=4):                                    # silla de playa vista en 3/4
    f=Fa(40,66,seed); by=61; suelo(f,6,34,by-1,4,115)
    for y in range(6,56):
        for x in range(8,33): t=.10+.14*(x-8)/25+(.08*math.sin((y-6)/2.) if (y%6) else .3)+(.12 if y>24 else 0)+r(.015); f.px(x,y,ramp(ks,t))
        f.px(7,y,PINO[1]); f.px(6,y,PINO[3]); f.px(33,y,PINO[2]); f.px(34,y,PINO[4])
    f.G(11,8,30,15,['8fd0ee','55aede','2f86bf','206496'],.1,.3,.3); f.R(8,24,32,25,ramp(ks,.8)); f.R(6,56,34,58,PINO[3]); [f.R(x,58,x+2,by-1,PINO[4]) for x in (7,31)]
    return f,by,(6,34,40)
def cesped(f,x0,x1,y0,y1,ks=VER,t0=.38):
    for y in range(y0,y1):
        for x in range(x0,x1): f.px(x,y,ramp(ks,t0+.07*math.sin(x/19+y/13)+.05*math.sin(x/7-y/9)+r(.10)))
    for _ in range((x1-x0)*(y1-y0)//40): x,y=random.randint(x0+1,x1-2),random.randint(y0+3,y1-1); [f.px(x+q//2,y-q,ramp(ks,.10+.10*q)) for q in range(3)]
def agua(f,x0,x1,y0,y1,borde=PIED):                             # piscina o tina con escalon, borde y reflejos
    for y in range(y0-6,y1+7):
        for x in range(x0-6,x1+7):
            e=min(x-x0,x1-x,y-y0,y1-y)
            if e<0: f.px(x,y,ramp(borde,.12+.05*-e+.1*(y-y0)/(y1-y0)+(.30 if (x+y*0)%14==0 or (y%14==0 and (x<x0 or x>x1)) else 0)+r(.03)))
            else:
                t=.30+.22*(y-y0)/(y1-y0)+(-.16 if y-y0>9 else .22)*(1 if y-y0<=9 else .3); w=math.sin(x/7+2*math.sin(y/9))+math.sin(y/4.2+x/17); t-=.22 if w>1.55 else 0; f.px(x,y,ramp(['d8fbff','8fe6f2','44c0dc','2090ba','12648e'],t+r(.015)))
    for x in range(x0-6,x1+7): f.px(x,y0-6,borde[0]); f.mul(x,y1+7,.7); f.mul(x,y1+8,.84)
    for x in range(x0,x1+1): f.px(x,y0,'0f4a68'); f.px(x,y0+9,ramp(['8fe6f2','44c0dc'],.5))
def bordes(f,ks,y0=0,alto=16,filo=None):                        # muros laterales y delantero vistos desde arriba
    W,H=f.W,f.H
    for y in range(y0,H):
        for i in range(8): f.px(i,y,ramp(ks,.40+.05*i+r(.02))); f.px(W-8+i,y,ramp(ks,.90-.05*i+r(.02)))
        f.px(7,y,ks[-1]); f.px(W-8,y,ks[-1])
    for x in range(W):
        for y in range(H-alto,H): f.px(x,y,ramp(ks,.18+.035*(y-H+alto)+r(.02)))
        f.px(x,H-alto,ks[0]); f.px(x,H-alto+1,filo or ks[-2])
def portal(f,cx,ks=NOG,w=36,piso=('fff6d8','ecd8a8','ccae7c')):  # vano de entrada abajo, abierto
    H=f.H; f.R(cx-w-4,H-24,cx+w+4,H-1,ks[-1])
    for x0 in (cx-w-4,cx+w-7):
        for y in range(H-26,H): [f.px(x0+i,y,ramp(ks,.06+.07*i+r(.03))) for i in range(12)]
        f.R(x0-1,H-27,x0+12,H-25,ks[0])
    for y in range(H-18,H): [f.px(x,y,ramp(list(piso),.1+.04*(y-H+18))) for x in range(cx-w+8,cx+w-7)]
def felpudo(f,cx,t,ks,y=None):
    y=y or f.H-48; w=f.ancho(t)//2+20
    for j in range(y,y+22):
        for x in range(cx-w,cx+w+1):
            b=min(x-cx+w,cx+w-x,j-y,y+21-j); f.px(x,j,ramp(ks,.3+r(.1)+.2*((x+j)%2)) if b>2 else c(ORO[1] if b==1 else ks[-1]))
    f.txt(t,cx-f.ancho(t)//2,y+7,ORO[:3],ks[-1]); [f.mul(x,y+22,.7) for x in range(cx-w,cx+w+1)]
ZN2=['f4f7f9','d3dbe0','aeb9c0','8a969f','69757e']
def muro_patio(f,cal,tr,YM=128,techo=ZN2,encaje=False,zoc=None):  # fachada interior con alero de zinc
    W=f.W; f.G(8,12,W-9,YM-6,cal,.10,.22,.20,.02)
    for x in range(8,W-8):
        [f.px(x,YM-6+j,ramp(zoc or tr,.3+.1*j)) for j in range(6)]
        if zoc: [f.px(x,YM-24+j,ramp(zoc,.18+.015*j+r(.03))) for j in range(18)]; f.px(x,YM-25,zoc[0])
    oscuro(f,8,W-9,14,12,.62); oscuro(f,8,W-9,YM,9,.55)
    for x in range(W):
        for y in range(12): f.px(x,y,ramp(techo,.2+.4*abs((x%9)/9-.4)+.02*y))
        [f.px(x,12+j,ramp(tr,.1+.2*j)) for j in range(4)]
        if encaje: [f.px(x,16+j,cal[1 if j<3 else 2]) for j in range(3+round(3*math.sin(x%12/12*math.pi)))]
def puerta_pieza(f,x0,ks,t='',y0=64,YM=128,w=34,marco=None,vidrio=True):
    m=marco or ks; x1=x0+w; caja(f,x0-5,y0-5,x1+5,YM-1,m,.16,.3,.3); h=w//2+1
    for y in range(y0,YM):
        for x in range(x0,x1+1): u=(x-x0)%h; b=(y-y0)%24; f.px(x,y,ramp(ks,.34+r(.03)+(.4 if u in(0,h-1) else .20 if 3<u<h-3 and 3<b<21 and (u in(4,h-4) or b in(4,20)) else 0)))
    if vidrio:
        for y in range(y0+4,y0+22): [f.px(x,y,ramp(['fff0c0','f8c870','b8803a'],.2+.02*(y-y0)+(.4 if (x-x0)%9==0 else 0))) for x in (*range(x0+4,x0+h-3),*range(x0+h+3,x1-2))]
    f.R(x0+h-3,y0+36,x0+h-2,y0+40,ORO[1])
    if t: a=f.ancho(t,L3)//2; f.R(x0+w//2-a-3,y0-18,x0+w//2+a+2,y0-9,NOG[4]); f.txt(t,x0+w//2-a,y0-16,'fff2d0',None,L3)
    [f.mul(x1+6,y,.75) for y in range(y0,YM)]
def ventana_pieza(f,x0,ks,y0=58,w=34,h=36,flores=('ff6a9a','ffd75a'),cort=('fffaf0','f0e4d0','c8b498')):
    x1=x0+w; y1=y0+h; caja(f,x0-4,y0-4,x1+4,y1+3,ks,.18,.3,.3)
    for y in range(y0,y1+1): [f.px(x,y,ramp(list(cort),.1+.25*abs(math.sin((x-x0)/3.2))+(.3 if y>y1-5 else 0)) if x-x0<w*.3 or x-x0>w*.7 else ramp(['ffe8b0','f0b860','a8742c'],.1+.02*(y-y0))) for x in range(x0,x1+1)]
    f.R(x0+w//2,y0,x0+w//2+1,y1,ks[2]); f.R(x0,y0+h//2,x1,y0+h//2+1,ks[2]); f.R(x0-6,y1+3,x1+6,y1+6,ks[0]); f.R(x0-6,y1+7,x1+6,y1+7,ks[4])
    if flores: [f.R(x0-2+q*5,y1-2-random.randint(0,5),x0+q*5,y1+3,ramp(VER,random.random()*.7)) for q in range(w//5+1)]; [f.R(x0+q*7,y1-4-q%3,x0+1+q*7,y1-3-q%3,flores[q%len(flores)]) for q in range(w//7+1)]
def farol_muro(f,x,y):
    f.R(x-1,y,x+1,y+5,NEG[2]); linea(f,x,y,x+7,y-4,NEG[1],2); linea(f,x+7,y-4,x+10,y,NEG[1],2); [f.R(x+10-j,y+1+j,x+10+j,y+1+j,NEG[1 if j<3 else 2]) for j in range(6)]; f.R(x+8,y+7,x+12,y+9,'fff2b0')
    for yy in range(y+8,y+44):
        for xx in range(x-10,x+31): d=abs(xx-x-10)/(4+(yy-y-8)*.45); 0<=xx<f.W and d<1 and f.mul(xx,yy,1+.30*(1-d)*(1-(yy-y-8)/36))
def cactus(ks=VER,seed=3,n=3,alto=52):
    f=Fa(44,alto+34,seed); by=alto+28; suelo(f,10,34,by-1,4,120)
    for y in range(by-20,by): w=12-(y-by+20)*.18; [f.px(round(22+e),y,ramp(['d98a5c','bd6a40','984e2c','70361c','4c2210'],.4+.4*e/w+r(.03))) for e in range(-12,13) if abs(e)<=w]
    f.R(9,by-22,35,by-19,'e09a6a'); f.R(9,by-18,35,by-18,'70361c')
    for q in range(n):
        x0=22+(q-(n-1)/2)*10; h=alto*(1-.22*abs(q-(n-1)/2)-.1*random.random())
        for j in range(int(h)):
            w=4.4 if j<h-4 else max(1,(h-j)); [f.px(round(x0+e),by-22-j,ramp(ks,.42+.09*e+(.22 if e%3==0 else 0)+r(.03)) if (j*3+e)%8 else 'f4f0c8') for e in range(-4,5) if abs(e)<=w]
        if q%2==0: [f.R(round(x0)-1+a,by-23-int(h)+b,round(x0)+a,by-23-int(h)+b,'ff7ab0') for a,b in ((0,0),(1,-1),(-1,-1))]
    return f,by,(10,34,10)
def agave(ks=VER,seed=5,n=18,R0=26):
    f=Fa(R0*2+12,R0+26,seed); cx,by=R0+6,R0+20; suelo(f,cx-R0+4,cx+R0-4,by-1,5,120)
    for q in sorted(range(n),key=lambda q:abs(q-(n-1)/2),reverse=True):
        a=-math.pi*(.03+.94*q/(n-1)); L=R0*random.uniform(.85,1.05); 
        for s in range(int(L*1.6)):
            t=s/(L*1.6); x=cx+math.cos(a)*L*t; y=by-6+math.sin(a)*L*.95*t+6*t*t*abs(math.cos(a)); w=R0*.21*(1-t)**.75*(1 if t>.2 else .55+2*t)
            nx,ny=-math.sin(a),math.cos(a); [f.px(round(x+nx*e/2),round(y+ny*e/2),ramp(ks,.34+.30*e/(w*2+.1)*(1 if a>-1.57 else -1)+(.42 if abs(e)>w*2-1.3 else -.10 if abs(e)<1 else 0)-.10*t+(q%2)*.08)) for e in range(-round(w*2),round(w*2)+1)]
        f.px(round(x),round(y),'f8e8a0')
    return f,by,(cx-14,cx+14,10)
def sombrilla(k1,k2,R0=46,alto=84,seed=6):                      # quitasol cuadrado con poste al centro
    f=Fa(R0*2+8,alto+40,seed); cx,by=R0+4,alto+30; suelo(f,cx-R0+8,cx+R0-8,by,8,85)
    for y in range(18,by): [f.px(cx-1+i,y,ramp(PINO,.1+.25*i)) for i in range(4)]
    disco(f,cx,by-2,9,4,lambda x,y,d: ramp(NEG,.2+.4*d+r(.05)))
    for y in range(4,40):
        w=R0*min(1,(y-2)/28)
        for x in range(cx-round(w),cx+round(w)+1):
            u=(x-cx)/max(1,w); g=int((u+1)*2.999); ks=k1 if g%2==0 else k2; f.px(x,y,ramp(ks,.10+.10*(u+1)+.008*(y-4)+(.24 if abs((u+1)*3-round((u+1)*3))<.03 else 0)+r(.02)))
        if y>32: [f.px(x,y,ramp(k1 if ((x-cx+R0)//8)%2 else k2,.45+.03*(y-32))) for x in range(cx-R0,cx+R0+1) if y<37+3*math.sin((x-cx+R0)%8/8*math.pi)]
    f.R(cx-1,1,cx+2,5,PINO[1]); return f,by,(cx-6,cx+6,7)
def sillon_mimbre(ks=PINO,coj=BLA,w=34,seed=7):
    f=Fa(w+8,44,seed); by=40; suelo(f,5,w+3,by-1,4,110)
    for y in range(6,32):
        for x in range(4,w+5):
            if y<10 and (x<4+(10-y)*1.5 or x>w+4-(10-y)*1.5): continue
            f.px(x,y,ramp(ks,.18+.16*(x-4)/w+(.26 if (x+y//2*2)%4==0 else 0)+(.18 if y%4==0 else 0)+r(.03)))
    f.G(9,8,w-1,21,coj,.05,.3,.3); f.G(8,22,w,28,coj,.0,.3,.2); f.R(8,29,w,29,ramp(coj,.8)); f.R(9,8,w-1,8,'ffffff')
    [f.R(x,32,x+1,by-1,NEG[2]) for x in (6,w+1)]; [linea(f,x,32,x+8*s,by-3,NEG[1],1) for x,s in ((7,1),(w+1,-1))]; return f,by,(4,w+5,14)
def servida(n=0):
    def g(f,x0,y0,x1,y1):
        y=(y0+y1)//2; plato(f,x0+12,y+3,('e8413c','d99a4a')[n%2],('f0ae2a','7fbf4a')[n%2]); vaso(f,x0+21,y-3,'f0902a'); plato(f,x1-12,y+3,('c88a40','e8413c')[n%2],'7fbf4a'); vaso(f,x1-26,y+6,'e8506a'); m=(x0+x1)//2; f.G(m-3,y-9,m+3,y-2,BLA,.1,.5,.2); [f.R(m-3+q*3,y-13+q%2*2,m-2+q*3,y-11+q%2*2,('ff7ab0','ffd75a','ff7a5a')[q]) for q in range(3)]
    return g
