# Fondo del ring en el polideportivo real: galpón de paneles blancos, pilares y vigas azules, campanas de luz, tablero, aro y graderías de madera.
# El ring y el público son del dibujo de Codex; el lugar se dibuja acá mirando las fotos (sin calcar nada).
import math, numpy as np
from PIL import Image, ImageDraw, ImageFilter
B='Reports/Dispatch/arte/'; AN,AL,K=534,254,6; rng=np.random.default_rng(5)
O=np.array(Image.open(B+'pedidos_302/fondo_ring.png').convert('RGB'))[::3,::3].astype(float)
im=Image.new('RGB',(AN*K,160*K),(150,164,180)); d=ImageDraw.Draw(im)
def pol(p,c): d.polygon([(x*K,y*K) for x,y in p],fill=c)
def rec(x0,y0,x1,y1,c): d.rectangle([x0*K,y0*K,x1*K-1,y1*K-1],fill=c)
def lin(x0,y0,x1,y1,c,g=1): d.line([(x0*K,y0*K),(x1*K,y1*K)],fill=c,width=max(1,round(g*K)))
mz=lambda a,b,t: tuple(round(x+(y-x)*t) for x,y in zip(a,b))
AZ=[(120,190,240),(58,138,214),(34,104,184),(20,72,140),(12,46,98)]; VX,VY=267,112; T=36   # punto de fuga y alto del alero
ray=lambda x,y: VX+(x-VX)*(VY-y)/(VY-T)
# --- cielo del galpón: planchas claras, costaneras y planchas traslúcidas
for i in range(T*K):
    t=i/(T*K); d.line([(0,i),(AN*K,i)],fill=mz((122,138,160),(186,200,214),t**.8))
COL=[-76,22,120,218,316,414,512,610]
for a,b in zip(COL,COL[1:]):
    for q in (.2,.4,.6,.8): x=a+(b-a)*q; lin(x,T,ray(x,0),0,(150,166,184),.5)
    for q0,q1 in ((.42,.58),):                                   # traslúcida: deja pasar el azul de la tarde
        u,v=a+(b-a)*q0,a+(b-a)*q1; pol([(u,T),(v,T),(ray(v,0),0),(ray(u,0),0)],(142,178,214))
for y,g in ((33,.6),(28,.8),(21.5,1.1),(13,1.5),(3,2.1)):
    rec(0,y,AN,y+g*.55,(236,242,246)); rec(0,y+g*.55,AN,y+g*1.5,(110,124,146))
# --- muro: panel acanalado blanco
for x in range(0,AN*2):
    X=x/2; s=X%6; base=(214,222,228) if s<3.2 else ((196,206,215) if s<5 else (160,172,186)); rec(X,T,X+.5,94,base)
for y in (52,70): rec(0,y,AN,y+1.1,(236,241,245)); rec(0,y+1.1,AN,y+2,(134,148,166))
rec(0,T,AN,T+1.4,(94,110,134))
rec(0,90,AN,92,(240,243,245)); rec(0,92,AN,160,(142,146,152))      # zócalo de hormigón
for x in range(0,AN,49): lin(x,93,x,160,(112,116,124),.6)
for _ in range(150):
    x,y=rng.uniform(0,AN),rng.uniform(94,150); w=rng.uniform(2,11); pol([(x,y),(x+w*.6,y-rng.uniform(.4,1.4)),(x+w,y+.3),(x+w*.5,y+rng.uniform(.5,1.6))],mz((142,146,152),(122,126,134) if rng.random()<.6 else (158,162,167),.6))
# ventanas altas del costado derecho e izquierdo, con la tarde afuera
for x0,x1 in ((424,503),):
    rec(x0,39,x1,50,(226,232,236))
    n=4
    for i in range(n):
        a=x0+1.2+i*(x1-x0-1)/n; b=a+(x1-x0-1)/n-1.6
        for j in range(20): rec(a,40+j*.46,b,40+(j+1)*.46,mz((52,58,120),(236,140,104),(j/19)**1.5))
        pol([(a,49.2),(a,46.4-i*.3),(a+(b-a)*.3,45-(i%2)),(a+(b-a)*.62,47),(b,45.6+(i%3)*.5),(b,49.2)],(44,38,74)); lin(a+2,48.4,a+8,40.4,(150,150,196),.5)
# cruz de San Andrés blanca
for x0,x1 in ((318,412),):
    for p in ((x0,41,x1,89),(x1,41,x0,89)): lin(*p,(120,134,152),2.0); lin(p[0],p[1]-.4,p[2],p[3]-.4,(240,244,247),1.1)
# --- vigas y pilares de acero azul
def viga(x):
    a,b=x-3.4,x+3.4; s=1 if x<VX else -1
    pol([(a,T),(b,T),(ray(b,0),0),(ray(a,0),0)],AZ[2])
    w=2.6*s; pol([((b if s>0 else a),T),((b if s>0 else a)+w,T-.8),(ray((b if s>0 else a)+w*1.6,0),0),(ray((b if s>0 else a),0),0)],AZ[3])
    lin((a if s>0 else b),T,ray((a if s>0 else b),0),0,AZ[0],.9)
    for q in (30,22,12): 
        X=ray(x,q); d.ellipse([(X-2.2)*K,(q-.6)*K,(X-1)*K,(q+.6)*K],fill=AZ[4]); d.ellipse([(X+1)*K,(q-.6)*K,(X+2.2)*K,(q+.6)*K],fill=AZ[4])
def pilar(x):
    rec(x-5,T,x-4,160,(118,132,150)); rec(x-4,T,x-2.4,160,AZ[1]); rec(x-2.4,T,x+2.2,160,AZ[2]); rec(x-1.1,T,x-.3,160,AZ[1]); rec(x+2.2,T,x+4,160,AZ[3]); rec(x-4,T,x-3.5,160,AZ[0])
    pol([(x-4,T),(x-9,T),(x-4,T+9)],AZ[2]); pol([(x+4,T),(x+9,T),(x+4,T+9)],AZ[3])          # cartelas
    for y in (39,43,88): 
        for u in (-1.9,1.6): d.ellipse([(x+u-.6)*K,(y-.6)*K,(x+u+.6)*K,(y+.6)*K],fill=AZ[4])
for x in COL: viga(x)
for x in COL[1:-1]: pilar(x)
# --- tablero marcador
def letras(t,x,y,c,e=1.0):
    F={'L':'100100100100111','O':'111101101101111','C':'111100100100111','A':'010101111101101','V':'101101101101010','I':'111010010010111','S':'111100111001111','T':'111010010010010','B':'110101110101110','X':'101101010101101','R':'110101110101101','U':'101101101101111','N':'101111111111101','D':'110101101101110','0':'111101101101111','1':'010110010010111','2':'111001111100111','3':'111001011001111','4':'101101111001001','7':'111001010010010','8':'111101111101111',':':'000010000010000','5':'111100111001111',' ':'0'*15,'Q':'111101101111001','E':'111100110100111','M':'101111111101101','P':'111101111100100','F':'111100110100100','9':'111101111001111'}
    for i,ch in enumerate(t):
        for j,b in enumerate(F[ch]):
            if b=='1': rec(x+(i*4+j%3)*e,y+(j//3)*e,x+(i*4+j%3+1)*e,y+(j//3+1)*e,c)
rec(135,41,205,71,(92,102,118)); rec(134,40,204,70,(26,30,38)); rec(135.4,41.4,202.6,68.6,(14,16,22)); rec(134,40,204,41,(120,130,146))
letras('LOCAL',138,43,(236,240,240),.95); letras('VISITA',177,43,(236,240,240),.95); letras('R2',165.6,43,(120,240,140),.95)
rec(139,50,156,65,(34,16,18)); rec(182,50,199,65,(34,16,18)); letras('18',142,52.4,(255,84,60),1.7); letras('15',185,52.4,(255,84,60),1.7); letras('2:47',160.4,54,(255,206,84),1.15)
for i in range(4): d.ellipse([(161+i*4.4)*K,63*K,(163+i*4.4)*K,65*K],fill=(255,120,60) if i<2 else (64,40,36))
# --- telas colgadas, con pliegues
def tela(x0,y0,w,h,fn,caida=1.6):
    n=int(w*3)
    for i in range(n):
        u=i/n; x=x0+u*w; on=math.sin(u*math.pi*4+.6); y1=y0+caida*math.sin(u*math.pi)+.4*on
        for j in range(int(h*3)):
            v=j/(h*3); c=fn(u,v); s=.90+.12*on+.05*(1-v); rec(x,y1+v*h,x+.4,y1+v*h+.4,tuple(min(255,round(q*s)) for q in c))
def bandera(u,v):
    if v<.5:
        if u<.34:
            a=math.atan2(v-.25,(u-.17)*1.5)+math.pi/2; R=math.hypot((u-.17)*1.5,v-.25); pt=.155*(.42+.58*abs(((a/(2*math.pi/5))%1)-.5)*2)
            return (244,246,248) if R<pt else (30,70,160)
        return (238,240,242)
    return (206,40,48)
def cerros(u,v):
    if (u-.5)**2*.55+(v-.30)**2<.018: return (255,214,92)
    m=.56-.16*math.sin(u*math.pi)-.05*math.sin(u*17)
    if v<m: return mz((60,150,214),(180,224,240),v*1.6)
    m2=.72+.05*math.sin(u*11+1)
    return (128,84,150) if v<m2 else ((74,152,96) if v<.88 else (238,240,236))
tela(236,41,62,28,bandera); tela(33,41,25,27,cerros); tela(64,41,44,24,lambda u,v:(242,196,60) if v<.12 or v>.88 else ((196,46,50) if abs(u-.5)>.40 else (240,241,238)))
letras('BOX',72.5,47.5,(34,58,128),2.6)
# --- aro de básquet recogido, en su estructura blanca
def fierro(x0,y0,x1,y1,g=1.0): lin(x0+.5,y0+.6,x1+.5,y1+.6,(96,110,130),g); lin(x0,y0,x1,y1,(244,247,249),g*.8)
for p in ((448,4,456,46),(486,4,478,46),(448,4,486,4),(450.5,17,483.5,17),(453,31,481,31),(448,4,483.5,17),(486,4,450.5,17),(450.5,17,481,31),(483.5,17,453,31),(453,31,478,44),(481,31,456,44),(467,0,467,4)): fierro(*p)
rec(446,43,489,69,(74,86,104)); rec(445,42,488,68,(236,241,245)); rec(446.6,43.6,486.4,66.4,(164,198,222)); pol([(452,66.4),(465,43.6),(473,43.6),(460,66.4)],(204,226,240))
for q in ((458,49,475,50.2),(458,49,459.2,61),(474,49,475.2,61),(458,60,475,61.2)): rec(*q,(214,60,52))
d.ellipse([457*K,63*K,476*K,68.5*K],outline=(240,104,40),width=round(1.5*K))
for i in range(8): x=458.4+i*2.3; lin(x,67.5,463+i*1.0,78,(246,248,250),.5); lin(x+2.3,67.5,462+i*1.0,78,(210,218,226),.5)
# --- graderías de madera
PI=[(246,206,146),(222,170,104),(190,134,76),(146,96,54),(94,60,38),(50,34,30)]
def tabla(y,h,c,x0=30,x1=504):
    rec(x0,y,x1,y+.9,PI[max(0,c-1)]); rec(x0,y+.9,x1,y+h-.8,PI[c]); rec(x0,y+h-.8,x1,y+h,PI[min(5,c+1)])
    for _ in range(int(h*22)):
        x=rng.uniform(x0,x1-16); q=rng.uniform(y+1,y+h-1); lin(x,q,x+rng.uniform(4,16),q+rng.uniform(-.3,.3),mz(PI[c],PI[min(5,c+1)],rng.uniform(.25,.7)),.35)
    for x in range(x0+31,x1,79): lin(x,y,x,y+h,PI[4],.6)
rec(30,84,504,153,PI[5])
for y,h,c in ((84,3.2,2),(89,3.2,2)): tabla(y,h,c)
tabla(97,5.4,1); 
for y,h,c in ((104,4,3),(110,4,3),(116,4,3)): tabla(y,h,c)
tabla(124,6,1)
for y in (132,138): tabla(y,4.4,3)
for x in range(44,504,46): rec(x,102.4,x+2.6,124,PI[4]); rec(x,102.4,x+.7,124,PI[2]); rec(x,130,x+2.6,147,PI[4])
# piso celeste brillante con sus líneas
for i in range(8*K): d.line([(0,145*K+i),(AN*K,145*K+i)],fill=mz((58,132,178),(104,182,220),i/(8*K)))
rec(0,149.2,AN,150.1,(240,196,72)); rec(0,146.6,AN,147.2,(214,76,70))
# --- a tamaño final
a=np.array(im.resize((AN,160),Image.BOX)).astype(float); Y,X=np.mgrid[0:160,0:AN]
a*=(1-.40*np.clip((Y-60)/90,0,1)[...,None]*1.0)                    # el muro se apaga hacia el público
a*=np.array([.90,.95,1.02]); mad=(Y>=84)&(Y<145)&(X>=30)&(X<504); a[mad]*=np.array([1.40,1.17,1.0]); a*=(1-.20*np.clip(np.abs(X-VX)/VX,0,1)**2)[...,None]
# campanas de luz industriales
LAMP=[(74,30,1.0),(173,29,1.0),(267,28,1.0),(340,28,1.0),(414,29,1.0),(505,30,1.0),(20,16,1.5),(214,13,1.5),(320,13,1.5),(524,14,1.5)]
for x,y,e in LAMP:
    R=np.hypot((X-x)/(34*e),(Y-y-6*e)/(26*e)); g=np.clip(1-R,0,1)**2; g=np.round(g*8+((X+Y)%2)*.35)/8; a+=g[...,None]*np.array([92,86,70])
    cono=np.clip(1-np.abs(X-x)/(8*e+np.clip(Y-y,0,200)*.42),0,1)*np.clip((Y-y-5*e)/6,0,1)*np.clip(1-(Y-y)/92,0,1); a+=(cono*20)[...,None]*np.array([1,.97,.86])
L=Image.new('RGBA',(AN*K,160*K)); dl=ImageDraw.Draw(L)
for x,y,e in LAMP:
    q=lambda p:[((x+u*e)*K,(y+v*e)*K) for u,v in p]
    dl.line([(x*K,(y-12*e)*K),(x*K,(y-5*e)*K)],fill=(70,82,102,255),width=round(.8*K)); dl.polygon(q([(-1.6,-5),(1.6,-5),(2,-1.6),(-2,-1.6)]),fill=(92,104,122,255)); dl.polygon(q([(-1.6,-5),(-.6,-5),(-.8,-1.6),(-2,-1.6)]),fill=(190,202,214,255))
    P=[(-2,-1.6),(-3.6,-.4),(-5.0,1.8),(-5.8,4.6),(5.8,4.6),(5.0,1.8),(3.6,-.4),(2,-1.6)]; dl.polygon(q(P),fill=(138,152,170,255)); dl.polygon(q([(-2,-1.6),(-3.6,-.4),(-5,1.8),(-5.8,4.6),(-3,4.6),(-2,1)]),fill=(214,224,232,255)); dl.polygon(q([(3.6,-.4),(5,1.8),(5.8,4.6),(3.4,4.6),(2.2,.6)]),fill=(92,106,126,255))
    dl.ellipse([(x-5.4*e)*K,(y+3.4*e)*K,(x+5.4*e)*K,(y+6.2*e)*K],fill=(255,250,224,255)); dl.ellipse([(x-3*e)*K,(y+4*e)*K,(x+3*e)*K,(y+5.6*e)*K],fill=(255,255,255,255))
l=np.array(L.resize((AN,160),Image.BOX)).astype(float); al=l[...,3:]/255; al=np.where(al>.45,1,0); rgb=l[...,:3]/np.maximum(l[...,3:]/255,.01)*1; a=a*(1-al)+np.array(L.resize((AN,160),Image.LANCZOS).convert('RGB')).astype(float)*al
a+=rng.normal(0,2.2,(160,AN,1))
F=np.zeros((AL,AN,3)); F[:160]=a
# --- público y ring del dibujo de Codex
exec(open(B+'escenarios/gimnasio/recorte.py',encoding='utf-8').read())
F=np.clip(F,0,255); q=6; F=np.clip(np.round((F+((X:=np.mgrid[0:AL,0:AN][1])%2*2-1)[...,None]*.8)/q)*q,0,255).astype('uint8')
i=Image.fromarray(F).resize((1602,762),0).crop((1,1,1601,761)); i.save(B+'escenarios/gimnasio/fondo_ring.png'); print(i.size,len(set(map(tuple,F.reshape(-1,3)))),'colores')
