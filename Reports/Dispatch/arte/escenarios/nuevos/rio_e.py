import sys; sys.path.insert(0,'Reports/Dispatch/arte/escenarios/nuevos'); from base import *
f=Fa(AN,AL,77); CIE=['3a2a6a','6a3a86','b04c86','ec6e6a','ff9e5a','ffcf78','fff0b4']
rng=random.Random(4)
def ruido(n,s):                                                  # ruido suave en 1D
    R=random.Random(s); v=[R.random() for _ in range(n+3)]
    return lambda x:(lambda i,t:(v[i]+(v[i+1]-v[i])*(t*t*(3-2*t))))(int(x)%n,x-int(x))
def cadena(s,oct_): 
    F=[(ruido(400,s+k),fr,am) for k,(fr,am) in enumerate(oct_)]; return lambda x:sum(am*(g(x*fr)-.5) for g,fr,am in F)
SX,SY=356,72                                                    # sol
for y in range(130):
    for x in range(AN): t=(y/118)**1.05; f.px(x,y,ramp(CIE,max(0,min(.99,t+.02*((x+y)%2)-.02))))
[f.P.__setitem__((x,y),tuple(min(255,round(a+(b-a*.35)*max(0,1-math.hypot((x-SX)/155,(y-SY)/95))**1.5*.55+rng.uniform(-3,3))) for a,b in zip(f.P[x,y][:3],(255,236,170)))+(255,)) for y in range(125) for x in range(AN)]
mancha(f,SX,SY,15,15,lambda a:1,['ffffff','fffbe0','fff0a8'],a=.05,k=.4)
# nubes largas con vientre encendido
for q in range(15):
    cx,cy,L=rng.uniform(0,AN),rng.uniform(10,74),rng.uniform(34,86); 
    for k in range(int(L*1.1)):
        u=rng.uniform(-1,1); x=cx+u*L; y=cy+rng.gauss(0,1.7)-3.4*(1-u*u)*rng.random(); w=rng.uniform(2,7)*(1-abs(u)*.75)
        for e in range(-round(w),round(w)+1):
            for j in range(2): X,Y=round(x+e),round(y+j); (0<=X<AN and 0<=Y<110) and f.px(X,Y,ramp(['fff2c0','ffc07a','f08a70','b85a88','7a4088'],max(0,min(.98,.42-.10*(y-cy)+.0025*abs(X-SX)-.12+rng.uniform(-.07,.07)))))
# cerros por capas con quebradas y filos de luz
def cerro(base,seed,amp,ks,fr,det,lz):
    h=cadena(seed,[(fr,amp),(fr*2.7,amp*.40),(fr*7,amp*.13),(fr*19,amp*.045)]); q=cadena(seed+50,[(.055,1.0),(.14,.6),(.35,.35)])
    for x in range(AN):
        top=base-h(x)-amp*.2; pend=h(x+2)-h(x-2)
        for y in range(max(0,round(top)),PI+2):
            d=y-top; cort=q(x+d*.55*(1 if q(x*.3)>0 else -1)+y*.10); s=.46+.05*pend*(1 if x<SX else -1)+.42*cort*min(1,d/12)+.0035*d-(.20*lz if d<2 else 0)+rng.uniform(-.035,.035)*det; f.px(x,y,ramp(ks,max(0,min(.99,s))))
cerro(96,11,58,['e8a0a0','c87a96','9a5a8c','74467e','5a386e'],.010,1,1.1)
cerro(112,23,48,['e09468','b8644e','86423f','5e2e3a','3e2032'],.014,1,1.2)
cerro(124,37,27,['c08850','8e5a3a','643a2e','422628','2a1a20'],.021,1,1.0)
# franja de vinas y alamos en la otra orilla
for x in range(0,AN):
    t=126+2*math.sin(x*.03)
    for y in range(round(t),PI): f.px(x,y,ramp(['b8b04a','7e8a34','4c6430','2e4428','1c2c20'],max(0,min(.98,.30+.02*(y-t)+.22*math.sin(x*.55+(y-t)*.9)+.10*math.sin((y-t)*1.6)+rng.uniform(-.06,.06)))))
for k in range(62):
    x=rng.uniform(0,AN); h=rng.uniform(15,34); y0=129+rng.uniform(0,5)
    if 214<x<300: h*=.6
    for _ in range(int(h*9)): u=rng.random(); w=(1.2+3.4*math.sin(math.pi*min(1,u*.9+.08))); e=rng.uniform(-w,w); f.px(round(x+e),round(y0-u*h),ramp(['ffe27a','d8ae40','92842e','4e5e2a','2a3a22'],max(0,min(.98,.42+.10*e*(-1 if x>SX else -1)*-.6+.20*(1-u)+rng.uniform(-.14,.14)))))
# rio: agua que baja con reflejo del sol
for y in range(136,PI+9):
    d=(y-136)/22
    for x in range(AN):
        w=math.sin(x*(.10-.05*d)+y*1.7)+math.sin(x*.043-y*.9+2); t=.42+.16*d-.0016*max(0,120-abs(x-SX))*1.0+(-.26 if w>1.25 else .05 if w<-.9 else 0); f.px(x,y,ramp(['fff0c0','ffc48a','e88a86','a45c8c','5e4080','35306a'],max(0,min(.98,t+rng.uniform(-.02,.02)))))
for q in range(95):                                              # brillo del sol en el agua
    y=rng.randint(138,PI+2); x=SX+rng.gauss(0,16+(y-138)*1.2); L=rng.randint(3,12); [f.px(round(x+e),y,'fffbe0') for e in range(L)]
for q in range(26):                                              # espuma contra las piedras
    x,y=rng.uniform(0,AN),rng.uniform(141,PI+1); piedra(f,x,y,rng.uniform(3,7),rng.uniform(2,3.4),rng.random()<.4); [f.px(round(x+e),round(y+2+rng.randint(0,1)),'fff4e8') for e in range(-6,7) if rng.random()<.7]
# --- puente de arcos de piedra quebrado al medio
PZ=['f0c090','c08a66','8c5e50','5e3e42','3a2832','241a26']
def puente(x0,x1,roto):                                          # roto: lado donde termina quebrado
    Y=100
    for x in range(x0,x1+1):
        dq=(x1-x) if roto=='der' else (x-x0); borde=0
        q=8*abs(math.sin(x*.9))+5*abs(math.sin(x*.37)); 
        c0=((x-34)%84)-42; arco=119+ (0 if abs(c0)>33 else -0)
        for y in range(Y,152):
            if dq<[3,11,6,17,10,20,14,23,18,26][min(9,max(0,(y-Y)//6))]+1.5*math.sin(y*1.9): continue
            if abs(c0)<33 and y>Y+13+ (1-math.sqrt(1-(c0/33)**2))*32: 
                if y<Y+16+(1-math.sqrt(1-(c0/33)**2))*32 and abs(c0)<33: f.px(x,y,ramp(PZ,.72))
                continue
            fila=(y-Y)//6; j=(y-Y)%6==0 or (x+fila*7)%14==0
            t=.40+.12*((x*7+fila*13)%5)/5+.006*(y-Y)*1.2+(.22 if j else 0)+(-.18 if y<Y+2 else 0)+(.12 if c0>0 else 0)+rng.uniform(-.05,.05); f.px(x,y,ramp(PZ,max(0,min(.98,t))))
        for y in range(Y-3,Y+1): dq>2 and f.px(x,y,ramp(PZ,.08+.12*(y-Y+3)+rng.uniform(-.04,.04)))
        if dq>9:
            for y in range(Y-11,Y-8): f.px(x,y,ramp(PZ,.12+.16*(y-Y+11)+rng.uniform(-.04,.04)))
            if (x//4)%3==0: [f.px(x,y,ramp(PZ,.30+.14*(x%4)+rng.uniform(-.04,.04))) for y in range(Y-9,Y-2)]
    for k in range(6):                                           # fierros torcidos en el corte
        s=1 if roto=='der' else -1; X=(x1 if roto=='der' else x0); tallo(f,X-s*4,Y+3+k*2,X+s*(6+rng.randint(0,9)),Y+2+k*3+rng.randint(-4,7),['d08a5a','8a4a38','4a2a30'],rng.randint(-5,5))
puente(0,206,'der'); puente(322,533,'izq')
for x,y,rx,ry in((222,143,13,7),(243,148,9,5),(268,146,15,7),(292,149,8,5),(309,143,11,7),(256,139,6,4),(236,139,5,3)):   # trozos caidos
    mancha(f,x,y,rx,ry,lambda a:1+.16*math.sin(a*3+x)+.10*math.sin(a*5),PZ,a=.30,k=.40); [f.px(round(x+e),round(y+ry-1+rng.randint(0,1)),'fff0dc') for e in range(-round(rx)-2,round(rx)+3) if rng.random()<.8]
def barrera(x,y):                                                # valla de obra con luces
    for s in(-14,14): tallo(f,x+s,y,x+s-3,y-22,MET,0,2); tallo(f,x+s,y,x+s+3,y-22,MET,0,2)
    for X in range(x-19,x+20):
        for j in range(8): Y=y-20+j+round(.5*math.sin(X*.2)); k=['ff8a5a','e04a2c','9c2a1c'] if ((X+j)//6)%2 else ['fff8ea','ecd8c0','b89c84']; f.px(X,Y,ramp(k,.1+.09*j+.25*(X-x+19)/38+rng.uniform(-.04,.04)))
    for s in(-14,14): mancha(f,x+s,y-24,3,3,lambda a:1,['ffffe0','ffc040','e07010'],a=.1); luz(f,x+s,y-24,17,14,(255,190,90),.6)
# --- orilla: ripio y huellas en perspectiva
TI=['f8d49a','d8a470','ae7a54','80543f','573834','36252a']; n1=cadena(90,[(.03,1),(.09,.6),(.3,.3)])
for y in range(PI,AL):
    z=(y-PI)/100
    for x in range(AN):
        X=(x-267)/(.35+z*1.5); b=PI+4*math.sin(x*.045)+3*math.sin(x*.13+1)
        if y<b and y<PI+7: continue
        v=.36+.20*(n1(X*.8+y*2.2)+n1(y*3.1-X*.25+90))*.8+.0009*abs(x-SX); hu=min(abs(abs(X-6)-30),abs(abs(X+100)-30)); v+=.13 if hu<6.5+math.sin(y*.3) else 0; f.px(x,y,ramp(TI,max(0,min(.98,v+rng.uniform(-.045,.045)))))
for q in range(330):                                             # piedrecillas que crecen hacia adelante
    y=PI+9+(rng.random()**1.25)*88; g=.5+(y-PI)/44; x=rng.uniform(0,AN); 
    if g>1.0 and abs(x-267)<150 and rng.random()<.6: continue
    mancha(f,x,y,g*rng.uniform(1.2,2.4),g*rng.uniform(.8,1.4),lambda a:1+.12*math.sin(a*3+x),GRA[:5] if rng.random()<.5 else ['f8dcb0','c89c74','8a6450','573c3a'],a=.28); [f.mul(round(x+e),round(y+g*1.5),.70) for e in range(-round(g*1.7),round(g*1.9))]
for x,y,L in((26,178,24),(58,170,17),(500,176,24),(470,169,16),(8,212,34),(526,216,34),(92,166,12),(436,166,12)):         # cortaderas doradas
    for _ in range(int(L*2.6)): a=-math.pi/2+rng.uniform(-.8,.8); hoja(f,x+rng.uniform(-L/5,L/5),y,a,L*rng.uniform(.6,1.15),1.0,['fff0a8','e8bc5c','a8803a','5e4a2c'],0,L*.24*abs(math.cos(a)))
    for _ in range(int(L/5)): a=-math.pi/2+rng.uniform(-.42,.42); X,Y=x+math.cos(a)*L*1.35,y+math.sin(a)*L*1.35; tallo(f,x,y,X,Y,['e8c880','a88850','6a5038'],0); [mancha(f,X-math.cos(a)*q*2.2,Y-math.sin(a)*q*2.2,1.5+q*.25,2,lambda a:1,['fffbe8','f8dcb0','d0a078'],a=.2) for q in range(4)]
barrera(172,PI+11); barrera(364,PI+11)
def letrero(x,y,w,L):                                             # aviso de madera, cantos gastados
    h0=6+10*len(L)
    for s in(-w//2,w//2): tallo(f,x+s,y,x+s,y-h0-16,MAD,1,4)
    for j in range(h0):
        for e in range(-w,w+1):
            if abs(e)<w-.6+1.0*math.sin(j*1.4+(e>0)): f.px(x+e,y-h0-18+j+round(.8*math.sin(e*.08)),ramp(MAD,max(0,min(.98,.14+.22*(e+w)/(2*w)+.10*math.sin(j*1.1+.7*math.sin(e*.13))+(.24 if j in(0,h0-1) or j%9==8 else 0)+rng.uniform(-.05,.05)))))
    for k,t in enumerate(L): f.txt(t,x-f.ancho(t,L5)//2,y-h0-14+k*10,'fff0c8' if k<len(L)-1 else 'ffd060',None,L5)
letrero(88,PI+17,50,('PUENTE','PELICANA','CORTADO'))
xi=88-f.ancho('PELICANA',L5)//2+f.ancho('PEL',L5)+2; yi=PI+17-36-14+10; f.px(xi+1,yi-2,'fff0c8'); f.px(xi+2,yi-3,'fff0c8'); f.px(xi+2,yi-2,'fff0c8')
def vial(x,y):                                                   # letrero verde de camino con franja de cerrado
    VD=['7ad0a0','2e9a68','1c7450','12543c']
    for s in(-24,24): tallo(f,x+s,y,x+s,y-50,MET,0,2)
    for j in range(31):
        for e in range(-38,39):
            a=max(0,abs(e)-33); b=max(0,4-j,j-26)
            if math.hypot(a,b)<=5: f.px(x+e,y-60+j,ramp(['ffffff','e8f0ec'],.2) if math.hypot(a,b)>3.4 or abs(e)>=36 or j in(1,29) else ramp(VD,.22+.35*(e+38)/76+.15*j/31+rng.uniform(-.03,.03)))
    t='LA SERENA'; f.txt(t,x-f.ancho(t,L5)//2,y-54,'ffffff',None,L5)
    for e in range(-41,42):                                       # huincha roja cruzada
        for j in range(9): Y=y-44+j-round(e*.10); f.px(x+e,Y,ramp(['ff9a80','e03a2c','a02020'],.15+.09*j+rng.uniform(-.03,.03)))
    t='CERRADO'; w0=f.ancho(t,L5); T=Fa(w0+2,9,1); T.txt(t,1,1,'ffffff',None,L5)
    for a in range(T.W):
        for b in range(9):
            if T.P[a,b][3]: f.px(x-w0//2+a,y-44+b-round((a-w0/2)*.10),'fff8e8')
vial(448,PI+17)
tinte(f,lambda x,y:(lambda v:(v*1.02,v*.98,v*1.0))(1.02-.26*(abs(x-267)/267)**2.8-.10*max(0,(y-214)/40)))
guarda(f,'rio')
