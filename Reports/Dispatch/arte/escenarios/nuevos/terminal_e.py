import sys; sys.path.insert(0,'Reports/Dispatch/arte/escenarios/nuevos'); sys.path.insert(0,'Reports/Dispatch/arte/vehiculos'); from base import *; import autos
f=Fa(AN,AL,55); rng=random.Random(8); NOC=['0b1230','16204c','2a3270','4a4a90','7a5c9c','b07a98']
for y in range(PI):
    for x in range(AN): f.px(x,y,ramp(NOC,max(0,min(.98,(y/150)**1.2*.95+.012*((x+y)%2)))))
for _ in range(150): x,y=rng.randint(0,AN-1),rng.randint(20,96); f.px(x,y,rng.choice(('ffffff','c8d8ff','ffe8c0','8898d0')))
LX,LY=392,52; luz(f,LX,LY,46,40,(190,205,255),.42); mancha(f,LX,LY,10,10,lambda a:1,['ffffff','f4f2e0','d8d4c8'],a=.1); [mancha(f,LX+a,LY+b,r0,r0*.8,lambda a:1,['dcd8d0','c8c4c0']) for a,b,r0 in((-3,-2,2.4),(3,3,1.8),(2,-4,1.2))]
R_=[[rng.random() for _ in range(300)] for _ in range(4)]
def h(x,k,fr): i=int(x*fr); t=x*fr-i; return R_[k][i]+(R_[k][i+1]-R_[k][i])*t*t*(3-2*t)
for k,(b,am,fr,ks) in enumerate(((112,44,.013,['5a5a9a','3e4480','2a3068','1c2250']),(128,30,.022,['3c4478','2a3060','1c224a','121738']))):
    for x in range(AN):
        top=b-am*h(x+40,k,fr)-7*h(x,2,fr*5); 
        for y in range(round(top),PI): f.px(x,y,ramp(ks,max(0,min(.98,.30+.5*math.sin(x*.08+(y-top)*.10+3*h(x,3,.05))*.4+.004*(y-top)-(.2 if y-top<1.5 else 0)+rng.uniform(-.03,.03)))))
for _ in range(70): x=rng.uniform(0,AN); y=rng.uniform(122,146); q=rng.choice((('ffe08a','ffb040'),('fff4d0','ffd070'),('ffa870','d86a3a'))); f.px(round(x),round(y),q[0]); f.px(round(x)+1,round(y),q[1])
# --- edificio de boleterias al centro: arco suave, vidrio curvo iluminado
AZ=['f4fbff','c0dcec','7fb0cc','4a7ea0','2c5474','1a344e']; CR=['fff6e4','f0dcbc','d4b48c','a8845e','74583e','4a382a']
for x in range(168,367):
    u=(x-267)/99; top=70+13*abs(u)**2.4
    for y in range(round(top),PI):
        d=y-top; f.px(x,y,ramp(ROJ,max(0,min(.98,.16+.09*d+.2*(u+1)/2))) if d<5 else ramp(CR,max(0,min(.98,.30+.30*(y-75)/80+.10*(u+1)/2+(.10 if d<9 else 0)+rng.uniform(-.03,.03)))))
def ventanal(x0,x1,y0,y1,rad=5):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            a=max(0,x0+rad-x,x-x1+rad); b=max(0,y0+rad-y); 
            if a and b and math.hypot(a,b)>rad: continue
            borde=min(x-x0,x1-x,y-y0,y1-y)<2 or (a and b and math.hypot(a,b)>rad-2); f.px(x,y,ramp(AZ,.42+.3*(x-x0)/(x1-x0)) if borde else ramp(['fff8d0','ffe49a','f8c468','d8924a'],max(0,min(.98,.10+.55*(y-y0)/(y1-y0)+.08*math.sin(x*.5+y*.4)))))
for x0 in(178,214): ventanal(x0,x0+32,100,136)
for x0 in(288,324): ventanal(x0,x0+32,100,136)
ventanal(250,284,96,PI-1,9); f.R(266,100,267,PI-1,AZ[3])
G_=['recepcionista','banquera_nelda','garzon_joven','optica_ximena']
for q,x0 in zip(G_,(178,214,288,324)):
    try: autos.asoma(f,q,x0+16,104,134,34,x0+3,x0+29)
    except Exception as e: print('sin',q,e)
    f.R(x0+3,133,x0+29,134,'fff0c8'); f.R(x0-1,137,x0+33,139,CR[1]); f.R(x0-1,140,x0+33,140,CR[4])
for x in range(168,367): f.mul(x,PI-1,.7)
def cartelon(x0,y0,w,h0,k):                                      # tablero de cantos redondos
    for y in range(h0):
        for x in range(w):
            a=max(0,4-x,x-w+5); b=max(0,4-y,y-h0+5)
            if math.hypot(a,b)<=4.4: e=math.hypot(a,b)>2.9 or x in(0,1,w-1,w-2) or y in(0,1,h0-1,h0-2); f.px(x0+x,y0+y,ramp(MET,.2+.5*x/w) if e else ramp(k,.2+.5*y/h0+r(.03)))
cartelon(196,76,142,17,['2a4a78','1c3560','122548']); t='TERMINAL DE BUSES'; f.txt(t,267-f.ancho(t,L5)//2,81,'ffffff',None,L5)
# --- anden: techo verde ondulado con curva y pilares
VE=['c8f4c0','7cc88a','45996a','2a6e52','1a4a3e','10302c']
for x in range(AN):
    u=(x-267)/267; bajo=33-9*(1-u*u)
    for y in range(0,round(bajo)+7):
        o=math.sin(x*.62); f.px(x,y,ramp(VE,max(0,min(.98,.44-.24*o+.010*(bajo-y)+.10*(u+1)/2+rng.uniform(-.03,.03)))) if y<bajo else ramp(MET,.10+.12*(y-bajo)+.12*(x%26<2)))
for x in(52,160,374,482):
    for y in range(28,PI+6):
        w=3.2+(3.4*(1-(y-28)/22) if y<50 else 0)+(2.4 if y>PI-3 else 0); [f.px(round(x+e),y,ramp(VE if y<136 or (y//5)%2 else ['fff0a0','ffd040','c88a18'],max(0,min(.98,.08+.66*(e+w)/(2*w))))) for e in range(-round(w),round(w)+1)]
    for s in(-1,1): tallo(f,x,54,x+s*24,30,VE[2:],s*4,2)
for x in range(26,AN,60):                                        # tubos de luz bajo el techo
    y=round(33-9*(1-((x-267)/267)**2))+9; tallo(f,x-9,y-3,x-9,y,MET); tallo(f,x+9,y-3,x+9,y,MET); f.R(x-12,y,x+12,y+1,'ffffff'); f.R(x-12,y+2,x+12,y+2,'fff0b0'); luz(f,x,y+8,34,30,(255,236,180),.30)
# reloj colgante
tallo(f,267,30,267,42,MET,0,2); mancha(f,267,53,12,12,lambda a:1,MET,a=.3); mancha(f,267,53,9.6,9.6,lambda a:1,['ffffff','fdf6e2','e8dcc0'],a=.1); [f.px(round(267+8*math.cos(q*math.pi/6)),round(53+8*math.sin(q*math.pi/6)),'404858') for q in range(12)]; tallo(f,267,53,267,47,NEG,0); tallo(f,267,53,271,55,NEG,0); f.px(267,53,'e03030')
# --- buses estacionados, de noche con sus luces
def bus(k1,k2,nombre,izq,x,esc,L=176):
    b=autos.bus_lado(k1,k2,20,1,nombre,L,9,izq); q=np.array(b.im).astype(float); V=b.im.load(); vi,lu=set(b.VID),set(b.LUZ); q[...,:3]*=np.array([.80,.80,.98]); i=Image.fromarray(np.clip(q,0,255).astype('uint8')).copy(); p=i.load()
    for X,Y in vi: a=V[X,Y]; l=(a[0]*.3+a[1]*.5+a[2]*.2)/255; p[X,Y]=ramp(['c87830','f0a848','ffd880','fff4c8'],l*.9+.08)
    for X,Y in lu: p[X,Y]=V[X,Y]
    for e in range(-round(L*esc/2),round(L*esc/2)):
        for j in range(9): (j/9+abs(e/(L*esc/2))**6<1) and f.mul(round(x+e),PI+1+j,.40+.06*j)
    pega(f,i,x,PI+9,esc); w=L*esc/2-4; s=-1 if izq else 1; luz(f,x+s*w,PI-4,58,26,(255,240,190),.75,1.3)
bus('lila','azul','ÚLTIMO ASIENTO',0,66,1.42,160); bus('verde','blanco','LA SERENA',1,472,1.42,160)
# --- piso de losa mojada con reflejos y lineas en perspectiva
PS=['c8d0e0','98a2ba','6c7694','4a5272','323852','20243a']; copia=f.im.copy().load()
for y in range(PI,AL):
    z=(y-PI+7)/100
    for x in range(AN):
        X=(x-267)/z; Z=60/z; t=.52+.05*math.sin(X*.11+Z*.13)+.05*math.sin(x*.05-y*.09)-.0010*(y-PI); j=abs(((X+400)%200)-0)<2.2/max(.3,z) or abs((Z%22))<.9/max(.35,z)**1.2
        ch=math.sin(x*.026+1.4*math.sin(y*.06))+math.sin(x*.011-y*.07+2); k=ramp(PS,max(0,min(.98,t+(.14 if j else 0)+rng.uniform(-.035,.035))))
        yr=round(PI-(y-PI)*1.25-2+1.5*math.sin(y*.9)); ref=copia[x,yr] if yr>4 else (30,36,64,255); a=(.42 if ch>.55 else .16)*(1-.35*(y-PI)/100); q=f.P[x,y]; 
        if y<PI+10 and q[3] and (q[0]+q[1]+q[2])<9999 and (abs(x-66)<122 or abs(x-472)<122): a0=1
        f.P[x,y]=tuple(round(m*(1-a)+n*a*1.05) if 1 else 0 for m,n in zip(k[:3],ref[:3]))+(255,); f.P[x,y]=tuple(min(255,v) for v in f.P[x,y])
def franja(X0,X1,ks):                                           # linea pintada gastada
    for y in range(PI+6,AL):
        z=(y-PI+7)/100
        for x in range(max(0,int(267+X0*z)),min(AN,int(267+X1*z)+1)):
            if rng.random()>.10+.10*math.sin(x*.4+y*.7): q=f.P[x,y]; n=ramp(ks,.35+rng.uniform(-.15,.15)); f.P[x,y]=tuple(round(a*.30+b*.70) for a,b in zip(q[:3],n))+(255,)
AMR=['ffe88a','f0b830','b07c18']
for X in(-330,-170,150,310): franja(X,X+16,AMR)
for y0,y1 in((168,171),):
    for y in range(y0,y1):
        for x in range(AN): rng.random()>.16 and f.P.__setitem__((x,y),tuple(round(a*.35+b*.65) for a,b in zip(f.P[x,y][:3],ramp(AMR,.4+rng.uniform(-.15,.15))))+(255,))
def pega_bus_abajo():                                            # ruedas y sombra vuelven a quedar sobre la losa
    for y in range(PI,PI+10):
        for x in range(AN):
            if abs(x-66)<116 or abs(x-472)<116: f.P[x,y]=copia[x,y] if copia[x,y][3] and (copia[x,y][0]+copia[x,y][1]+copia[x,y][2]>0) else f.P[x,y]
pega_bus_abajo()
# --- bancas, maletas, basurero, planta
B=banca('sur')[0].im; pega(f,B,206,PI+7,.78,(.86,.84,.95)); pega(f,B,328,PI+7,.78,(.86,.84,.95)); pega(f,basurero()[0].im,176,PI+7,.72,(.86,.86,.98))
for x,k,w,hh in((236,ROJ,8,13),(247,AZU,7,10),(296,AMA,8,12)):
    for y in range(hh): [f.px(round(x+e),PI+5-y,ramp(k,max(0,min(.98,.14+.5*(e+w)/(2*w)+(.18 if e in(-3,3) else 0)+rng.uniform(-.03,.03))))) for e in range(-w,w+1) if (abs(e)/w)**5+(abs(y-hh/2)/(hh/2+.6))**5<1]
    tallo(f,x-3,PI+6-hh,x-3,PI+1-hh,MET); tallo(f,x+3,PI+6-hh,x+3,PI+1-hh,MET); f.R(x-3,PI-hh,x+3,PI-hh,'d0d8e0'); f.px(x-5,PI+6,'101018'); f.px(x+5,PI+6,'101018')
for x,c0 in((120,(255,226,170)),(267,(255,232,180)),(414,(255,226,170))): luz(f,x,196,110,46,c0,.20)
tinte(f,lambda x,y:(lambda v:(v,v,v*1.04))(1.04-.34*(abs(x-267)/267)**3-.12*max(0,(y-214)/40)))
guarda(f,'terminal')
