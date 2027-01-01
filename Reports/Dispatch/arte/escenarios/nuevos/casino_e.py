import sys; sys.path.insert(0,'Reports/Dispatch/arte/escenarios/nuevos'); from base import *
VIN=['b8324a','8e1f3a','6a142e','480c24','2c0818','18050f']; NEO=[(255,90,170),(90,220,255),(255,210,80),(150,255,140)]
f=Fa(AN,AL,31)
# --- muro: cortinaje con pliegues que caen en onda
for y in range(PI):
    for x in range(AN):
        o=math.sin(x*.21+1.3*math.sin(x*.037)+.012*y*math.sin(x*.05)); t=.50-.30*o+.18*(y/PI)+.10*math.sin(x*.42+1); f.px(x,y,ramp(VIN,max(0,min(.97,t+r(.03)))))
for k in range(9):                                               # guirnaldas de la cenefa con borla dorada
    x0=-8+k*62; 
    for x in range(x0,x0+62):
        u=(x-x0)/62; h=16+13*math.sin(u*math.pi)
        for y in range(0,round(h)): f.px(x,y,ramp(VIN[0:5],.08+.5*(y/h)+.16*math.sin(y*.75-6*abs(u-.5))+.12*u+r(.03)))
        for j in range(3): f.px(x,round(h)+j,ramp(ORO,.1+.25*j+r(.06)))
        if x%3==0: tallo(f,x,round(h)+3,x,round(h)+6,ORO[1:],0)
    mancha(f,x0,17,4.5,4.5,lambda a:1+.1*math.sin(a*6),ORO); tallo(f,x0,21,x0,36,ORO,0,2); mancha(f,x0,35,3,4,lambda a:1,ORO); [tallo(f,x0,38,x0+q,45,ORO[1:],q*.3) for q in(-3,-1,1,3)]
# --- zocalo de madera con curvas
for y in range(118,PI):
    for x in range(AN):
        v=math.sin(x*.118); borde=118+2.6*abs(v)
        if y>borde: f.px(x,y,ramp(['a8683c','7e4628','5c2e1c','3c1c14','24100e'],max(0,min(.98,.22+.42*(y-118)/36+.10*math.sin(x*.33+2*math.sin(y*.2))-(.22 if y-borde<2 else 0)+(.20 if 0<abs(((x+13)%27)-13)<1.2 else 0)+r(.04)))))
# --- columnas doradas torneadas
def columna(x):
    for y in range(20,PI):
        t=(y-20)/(PI-20); w=6.2+1.5*math.sin(t*math.pi)+(5*(1-abs(y-23)/5) if abs(y-23)<5 else 0)+(5*(1-abs(y-150)/6) if y>144 else 0)
        for e in range(-round(w),round(w)+1): f.px(x+e,y,ramp(ORO,max(0,min(.98,.10+.62*(e+w)/(2*w)+.17*math.sin(e*.9+y*.33)+r(.03)))))
    for s in(-1,1): [f.px(round(x+s*(6+5*math.sin(a))),round(27-5*math.cos(a)),ORO[1]) for a in [q*.3 for q in range(12)]]
for x in(118,416): columna(x)
# --- gran letrero de neon al centro
cx=267
for y in range(14,86):
    for x in range(140,395):
        u=(x-cx)/122; top=50-34*math.sqrt(max(0,1-u*u))-3*abs(math.cos(u*7)); bot=67+13*math.cos(u*2.2)+2*math.cos(u*9)
        if abs(u)<=1 and top<=y<=bot:
            b=min(y-top,bot-y,(1-abs(u))*122); f.px(x,y,ramp(ORO,.18+.4*(u+1)/2+r(.05)) if b<3 else ramp(['5a2a86','3a1a64','241044','160a2c'],.15+.5*(y-top)/(bot-top)+.12*math.sin(x*.06)+r(.03)))
n=0
for q in range(210):                                             # ampolletas alrededor
    a=q/210*2*math.pi; u=math.cos(a); x=cx+u*117
    y=(50-31*math.sqrt(max(0,1-u*u))) if math.sin(a)<0 else 63+13*math.cos(u*2.2)
    if q%5==0: n+=1; mancha(f,x,y,1.8,1.8,lambda a:1,['ffffff','fff0a0','ffc040'] if n%2 else ['ffe0f0','ff80b0','d83070']); 
LET='EL PESO PERDIDO'
def neon(t,x,y,col,g=2,curva=0):                                 # letras de tubo con brillo
    W=f.ancho(t,L5); T=Fa(W+4,12,1); T.txt(t,2,2,'ffffff',None,L5); x0=int(x-W*g/2)
    pts=[(x0+i*g+a,y+j*g+b-curva*(1-((i-W/2)/(W/2))**2)) for i in range(T.W) for j in range(T.H) if T.P[i,j][3] for a in range(g) for b in range(g)]
    for X,Y in pts: 
        for dx,dy in((-1,0),(1,0),(0,-1),(0,1),(1,1),(-1,-1)): p,q=round(X+dx),round(Y+dy); f.P[p,q]=tuple(round(a*.45+b*.55) for a,b in zip(f.P[p,q][:3],col))+(255,)
    for X,Y in pts: f.px(round(X),round(Y),tuple(min(255,round(c0*.35+255*.65)) for c0 in col)+(255,))
neon('CASINO',cx,21,NEO[0],3,2); neon(LET,cx,47,NEO[2],2,-3)
# --- tragamonedas redondeadas
def maquina(x,by,col,k,s=1.0):
    ks={'r':['ffb0a8','ea4a4a','b01f32','6e1024','3c0818'],'a':['b0e8ff','3aa0e0','1c62b0','123a74','0a1e44'],'v':['d0f8b0','58c060','24884a','125a38','0a3222'],'m':['ecc8ff','a862e0','6e30b0','421a78','240c48']}[k]
    for y in range(by-86,by):
        t=(y-by+86)/86; w=(19*math.sqrt(max(0,1-((1-t*5)**2))) if t<.2 else 19+1.8*math.sin((t-.2)*7) if t<.62 else 21.5+2.0*math.sin((t-.62)*8))*s
        for e in range(-round(w),round(w)+1): f.px(round(x+e),y,ramp(ks,max(0,min(.98,.10+.52*(e+w)/(2*w)+.16*t+(-.18 if abs(e+w*.72)<1.2 else 0)+r(.03)))) if abs(e)<w-1.6 else ramp(ORO,.15+.5*(e>0)+r(.06)))
    mancha(f,x,by-76,12,6.5,lambda a:1+.08*math.cos(a*6),['fffbe0','ffe070','f0a020','a85c10'],a=.12); f.txt('7-7' if 0 else 'PESO',x-f.ancho('PESO',L3)//2,by-78,'8a2040',None,L3)
    for y in range(by-66,by-42):                                  # ventana
        for e in range(-15,16):
            if (abs(e)/15.4)**6+(abs(y-by+54)/12)**6<=1: b=(abs(e)/15.4)**6+(abs(y-by+54)/12)**6>.62; f.px(x+e,y,ORO[1] if b else ramp(['fffdf4','f4ead4','c8b494'],.1+.7*abs(y-by+54)/12) if abs((e+15)%10)>0 else '8a6a4a')
    FR=[('d82038','ff8090'),('f0b020','fff0a0'),('40a050','a0f0a0'),('8040c0','e0b0ff')]
    for q in(-1,0,1): z=FR[(x//40+q)%4]; mancha(f,x+q*10,by-54,3.6,4,lambda a:1-.12*math.cos(a*3+q),[z[1],z[0],z[0]],a=.1); tallo(f,x+q*10,by-58,x+q*10+2,by-61,VER,1)
    for q in range(5): mancha(f,x-12+q*6,by-35,2,1.6,lambda a:1,['ffffff',*[('ff6080','a01838'),('60d0ff','1860a0'),('ffe060','a06810')][q%3]])
    for y in range(by-30,by-26): [f.px(x+e,y,ramp(MET,.1+.6*(y-by+30)/4)) for e in range(-17,18)]
    mancha(f,x,by-13,12.5,7.5,lambda a:1,['2a1418','180a10','0c0508'],a=.3); [mancha(f,x+random.uniform(-9,9),by-9+random.uniform(-2,2),2,1.3,lambda a:1,ORO) for _ in range(9)]
    tallo(f,x+round(22*s),by-40,x+round(25*s),by-62,MET,2,2); mancha(f,x+round(25*s),by-64,3.2,3.2,lambda a:1,ROJ)
    luz(f,x,by-54,26,22,(255,220,150),.16)
for i,(x,k) in enumerate(((22,'r'),(68,'m'),(164,'a'),(370,'v'),(466,'r'),(512,'a'))): maquina(x,PI-2,None,k)
# --- barra curva al centro con botellas y espejo
for y in range(88,128):
    for x in range(200,335):
        u=(x-cx)/66; b=88+5*abs(u)**3
        if y>b: f.px(x,y,ramp(['5a4a7a','3a3058','241e3c','161226'],.2+.5*(y-88)/40+r(.03)) if min(y-b,66-abs(x-cx))>2 else ramp(ORO,.3+r(.08)))
for j,y in enumerate((104,121)):
    for x in range(206,329): f.px(x,y+1,MAD[1]); f.px(x,y+2,MAD[3])
    for q in range(15):
        x=210+q*8+(j*3); k=[['c8f0c0','48a060','1c5a38'],['ffd8a0','d07820','7a3a10'],['ffb0b8','c02848','681024'],['c0e8ff','4090d0','1c4a88'],['f0e8ff','a080e0','503090']][(q*3+j)%5]; h=random.randint(9,12)
        for y2 in range(y-h,y+1): w=.6 if y2<y-h+4 else 2.1; [f.px(round(x+e),y2,ramp(k,.1+.7*(e+w)/(2*w+.01))) for e in range(-round(w),round(w)+1)]
        f.px(x,y-h-1,ORO[1]); f.R(x-1,y-4,x+1,y-3,'f8f0d8')
for y in range(126,PI+2):                                        # meson
    for x in range(186,349):
        u=(x-cx)/81; top=128-3*(1-u*u); bot=150+4*(1-u*u)
        if top<=y<=bot: q=(y-top); f.px(x,y,ramp(['fff0d0','e8c890','b08050'],.1+.2*q+.2*(u+1)/2) if q<3 else ramp(MAD,max(0,min(.98,.10+.55*(q/24)+.16*math.sin(x*.3+1.5*math.sin(y*.2))*.6+(.25 if abs(math.sin(x*.0785))<.10 else 0)+r(.04)))))
for q in range(6): x=202+q*26; mancha(f,x,139,7,6,lambda a:1+.10*math.cos(a*4),ORO,a=.35); mancha(f,x,139,4.6,3.8,lambda a:1+.1*math.cos(a*4),VIN[1:4],a=.3)
for x,k in((214,ROJ),(238,AMA),(302,AZU),(322,NRJ)):            # copas
    for y in range(118,123): w=(123-y)*.7; [f.px(round(x+e),y,ramp(k,.1+.12*(y-118))) for e in range(-round(w),round(w)+1)]
    f.R(x,123,x,126,'e8f0ff'); f.R(x-2,127,x+2,127,'e8f0ff'); f.px(x+2,117,'ff5050')
# --- palmeras y ruleta
P1=palmera(9,96,120)[0].im; pega(f,P1,116,PI+3,.62,(.9,.85,.95)); pega(f,P1.transpose(0),418,PI+3,.62,(.9,.85,.95))
def lampara(x,y,g=1.0):
    tallo(f,x,0,x,y-10,ORO,0,2)
    for q in range(7):
        a=(q-3)/3; X=x+a*24*g; Y=y+5*(1-a*a)*g; tallo(f,x,y-8,round(X),round(Y),ORO,-4 if a<0 else 4,2); mancha(f,X,Y-4,2.4,4,lambda a:1-.2*math.sin(a),['ffffff','fff2b0','ffc850'],a=.1); 
        for j in range(4): mancha(f,X,Y+4+j*3,1.3,1.4,lambda a:1,['ffffff','c0e8ff','80a8e0'],a=.1)
    luz(f,x,y,58*g,38*g,(255,214,130),.34)
lampara(118,40,.9); lampara(416,40,.9)
# --- alfombra en perspectiva con rosetones y volutas
CA=['ff9a5a','d8543c','a02a44','6a1840','3e1036','200a22']
for y in range(PI,AL):
    z=1/(y-PI+34)*64; 
    for x in range(AN):
        X=(x-cx)*z/30; Z=z*4.6; a,b=X-round(X),Z-round(Z); d=math.hypot(a,b); an=math.atan2(b,a); par=(round(X)+round(Z))%2
        t=.62+.06*math.sin(X*6)*math.sin(Z*6); 
        if d<.40+.045*math.cos(an*8): t=.44 if par else .50
        if abs(d-(.40+.045*math.cos(an*8)))<.030: t=.06
        if d<.24+.05*math.cos(an*(6 if par else 5)): t=.22 if par else .30
        if d<.09: t=.02
        if d>.46 and abs(math.sin(X*math.pi*2)*math.sin(Z*math.pi*2)-.0)<.10: t=.30
        dk=.55*max(0,1-(y-PI)/26)+.0; f.px(x,y,ramp(CA,max(0,min(.99,t+.20*dk+r(.035)))))
for x in range(AN):                                              # moldura del encuentro muro y piso
    for j in range(4): f.px(x,PI-3+j,ramp(ORO,.18+.2*j+.1*math.sin(x*.3)+r(.05)))
for x,g in((22,1),(68,1),(164,1),(370,1),(466,1),(512,1)): [f.mul(x+e,PI+1+j,.55+.05*j) for e in range(-22,23) for j in range(6) if (e/23)**2+(j/7)**2<1]
[f.mul(x,PI+1+j,.6+.05*j) for x in range(190,345) for j in range(6)]
for x,c0 in((90,(255,120,190)),(267,(255,214,120)),(444,(120,210,255))): luz(f,x,206,96,40,c0,.26)
luz(f,cx,46,150,60,(255,130,190),.12)
tinte(f,lambda x,y:(lambda v:(v,v*.97,min(1.05,v*1.05)))(1.04-.40*(abs(x-cx)/cx)**2.6-.10*max(0,(y-210)/44)))
for _ in range(60):                                              # brillos sueltos en el aire
    x,y=random.randint(4,529),random.randint(20,150); q=f.P[x,y]; f.P[x,y]=tuple(min(255,v+90) for v in q[:3])+(255,)
guarda(f,'casino')
