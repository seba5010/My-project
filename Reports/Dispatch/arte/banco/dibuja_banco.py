# Fachada propia del Banco Patito, 96x80 a 16 px por casilla. Luz desde arriba a la izquierda.
import random,math
from PIL import Image
random.seed(5010); W,H=96,80
im=Image.new('RGBA',(W,H),(0,0,0,0)); P=im.load(); VID=set()
def c(h,a=255): return tuple(int(h[i:i+2],16) for i in (0,2,4))+(a,)
def px(x,y,k):
    if 0<=x<W and 0<=y<H: P[x,y]=k if isinstance(k,tuple) else c(k)
def R(x0,y0,x1,y1,k):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): px(x,y,k)
def mul(x,y,f):
    if 0<=x<W and 0<=y<H and P[x,y][3]: r,g,b,a=P[x,y]; P[x,y]=tuple(max(0,min(255,round(v*m))) for v,m in zip((r,g,b),f if isinstance(f,tuple) else (f,)*3))+(a,)
def mix(a,b,t): return tuple(round(i+(j-i)*t) for i,j in zip(c(a)[:3],c(b)[:3]))+(255,)
def ramp(ks,t):
    t=max(0,min(.9999,t))*(len(ks)-1); i=int(t); return mix(ks[i],ks[i+1],t-i)
# sombra en el suelo
for x in range(3,94):
    for y in range(75,80):
        d=((x-48.5)/47)**2+((y-75)/5)**2
        if d<1: px(x,y,(24,22,30,int(150*(1-d)**.6)))
# muro encalado con textura
MU=['fffaf0','fbf3e4','f3e8d5','e6d8c3','d3c3ae']
for y in range(20,75):
    for x in range(6,90):
        px(x,y,ramp(MU,.08+.62*(x-6)/84+.10*(y-20)/55+random.uniform(-.055,.055)))
for _ in range(16): # manchas suaves de cal
    a,b=random.randint(8,86),random.randint(30,60)
    for x in range(a,a+random.randint(2,5)): mul(x,b,.965)
# pilares de esquina con sillares azul banco
AZ=['3f6aa8','2f5590','244577','1a345d','122544']
for x0 in (5,83):
    for y in range(24,75):
        for x in range(x0,x0+8):
            px(x,y,ramp(AZ,(x-x0)/7*.75+.05+random.uniform(-.04,.04)))
    for k,y in enumerate(range(24,75,6)):
        for x in range(x0,x0+8): mul(x,y,1.28); mul(x,y+5,.68)
        s=x0+(3 if k%2 else 5)
        for q in range(1,5): mul(s,y+q,.8)
# zocalo de piedra azul
for y in range(66,75):
    for x in range(13,83): px(x,y,ramp(AZ,.18+.5*(x-13)/70+.16*(y-66)/8+random.uniform(-.05,.05)))
for x in range(13,83): px(x,65,'f4cf6a' if x<50 else 'd9a63c'); mul(x,66,.72)
for x in list(range(20,83,9)):
    for y in range(67,75): mul(x,y,.78); mul(x+1,y,1.13)
for x in range(13,83): mul(x,70,.8); mul(x,71,1.1)
# techo de tejas: cuatro hileras completas de tejas curvas
TE=['ffb487','f0844f','d9603a','b9432b','8c2d22','5f1d1b']
for r in range(4):
    y0=2+r*5; ins=max(0,5-r*2); off=(r%2)*3
    for y in range(y0,y0+5):
        for x in range(1+ins,95-ins):
            u=(x+off)%6; v=y-y0
            t={0:.95,1:.34,2:.06,3:.26,4:.5,5:.74}[u]+v*.045+r*.02+(x/95)*.10
            px(x,y,ramp(TE,t+random.uniform(-.05,.05)))
    for x in range(1+ins,95-ins):
        u=(x+off)%6
        if u in(1,2,3): mul(x,y0,1.14)
        if u!=0: mul(x,y0+4,.70)
        if u in(0,): px(x,y0+4,'3e1315')
    random.seed(77+r)
    for _ in range(4): # tejas tostadas distintas
        a=random.randrange(1+ins,90-ins); a-=(a+off)%6
        for x in range(a+1,a+6):
            for y in range(y0,y0+4): 
                if 1+ins<=x<95-ins: mul(x,y,(.86,.9,.97))
for x in range(6,90): # cumbrera
    u=x%7; px(x,1,ramp(TE,.1+.09*u)); px(x,2,ramp(TE,.42+.09*u))
    if u==0: px(x,1,'5f1d1b'); px(x,2,'3e1315')
# alero de madera con puntas de vigas
for x in range(3,93): px(x,22,'9a6236' if x<60 else '835029'); px(x,23,'6d3f22'); px(x,24,'3c2014')
for x in range(6,91,7): R(x,23,x+2,25,'7a4727'); px(x,23,'c08850'); px(x+1,23,'a56e3d'); px(x+2,24,'4a2817'); R(x,25,x+2,25,'2b150e')
for x in range(5,91):
    for y,f in ((25,.62),(26,.74),(27,.88)):
        if (x-6)%7>2 or y>25: mul(x,y,(f,f*.98,f*1.04))
# letrero de madera azul con marco dorado
R(13,28,82,40,'5a3412'); 
for x in range(13,83):
    px(x,28,ramp(['ffe9a0','f7cc58','d79a2e'],(x-13)/69)); px(x,40,'8a5718'); 
for y in range(28,41): px(13,y,'ffdf86'); px(82,y,'9c651f')
for x,y in ((13,28),(82,28),(13,40),(82,40)): px(x,y,'fff6cf')
for y in range(29,40):
    for x in range(14,82): px(x,y,ramp(['2d4f86','21406f','183158','102341'],.1+.5*(y-29)/10+.2*(x-14)/68+random.uniform(-.03,.03)))
for x in range(14,82): mul(x,29,.68); 
for y in(33,37):
    for x in range(14,82):
        if (x*7+y)%11>2: mul(x,y,.93)
G={'B':'110 101 110 101 110','A':'010 101 111 101 101','N':'1001 1101 1011 1001 1001','C':'011 100 100 100 011','O':'010 101 101 101 010','P':'110 101 110 100 100','T':'111 010 010 010 010','I':'1 1 1 1 1'}
G={'B':['1110','1001','1110','1001','1001','1110'],'A':['0110','1001','1001','1111','1001','1001'],'N':['1001','1101','1101','1011','1011','1001'],
'C':['0111','1000','1000','1000','1000','0111'],'O':['0110','1001','1001','1001','1001','0110'],'P':['1110','1001','1001','1110','1000','1000'],'T':['111','010','010','010','010','010'],'I':['1','1','1','1','1','1']}
def txt(s,x,y):
    for ch in s:
        if ch==' ': x+=2; continue
        g=G[ch]
        for j,l in enumerate(g):
            for i,b in enumerate(l):
                if b=='1': px(x+i+1,y+j+1,'0a1730')
        for j,l in enumerate(g):
            for i,b in enumerate(l):
                if b=='1': px(x+i,y+j,['fffbe0','ffefb0','ffe48c','ffd667','f8c448','e9ad33'][j])
        x+=len(g[0])+1
    return x
fin=txt('BANCO PATITO',29,31)
# pato con lentes junto al nombre
D='''
....KKKK.....
...KYLLYK....
..KYLLYYYK...
..KNNNNNYK...
.OONWNNWNK...
OOOONNKNYK..K
.KOOYYYYK..KK
...KYYYYKKKYK
..KYLYYYYYYYK
..KYLYYGGYYGK
..KYYYYYGGYK.
...KGYYYYGK..
....KKKKKK...'''.split('\n')[1:]
KD={'K':'5b3208','Y':'ffd21f','L':'fff07a','G':'e79a12','N':'12182b','W':'9fd0ff','O':'ff8a1e'}
for j,l in enumerate(D):
    for i,ch in enumerate(l):
        if ch!='.': px(14+i,27+j,KD[ch])
# cadenas/soportes del letrero
for x in(24,72): px(x,26,'2b2b33'); px(x,27,'6a6a76')
# puerta de banco: arco de piedra, hojas de vidrio y madera
cx=47.5
PI=['fff3d6','ecd9b4','cfb68c','a98e68','7d6648']
for y in range(43,75):
    for x in range(34,62):
        dx=x-cx; 
        if y<50: ok=(dx/14)**2+((50-y)/7.5)**2<=1; inn=(dx/11)**2+((50-y)/5)**2<=1
        else: ok=abs(dx)<=13.6; inn=abs(dx)<=10.8
        if ok and not inn: px(x,y,ramp(PI,.12+.5*(x-34)/27+random.uniform(-.06,.06)))
        elif inn: px(x,y,'2a160e')
for y in(54,60,66,72):
    for x in(34,35,36,59,60,61): mul(x,y,.68); mul(x,y+1,1.08)
for x in(39,44,51,56):
    for y in range(43,48):
        if P[x,y][:3]!=(42,22,14) : mul(x,y,.78)
R(46,42,49,45,'f0dcb4'); px(46,42,'fff6df'); R(49,43,49,45,'a98e68'); R(47,43,48,44,'f3bf3f'); px(47,43,'ffe58c')
VI=['cdeeff','8fc6ea','5b95c8','376a9f','244a78']
for y in range(46,50): # abanico de vidrio
    for x in range(38,58):
        if ((x-cx)/9.6)**2+((50-y)/4.2)**2<=1: px(x,y,ramp(VI,(x-38)/22+(y-46)*.12))
for y in range(46,50): px(47,y,'7a4526'); px(48,y,'4b2815')
for a,b in((43,48),(42,47),(52,48),(53,47)): px(a,b,'5e341c')
MA=['c98a4e','a9683a','8a4f2b','693820','482414']
for x0 in(37,48):
    for y in range(50,74):
        for x in range(x0,x0+11): px(x,y,ramp(MA,(x-x0)/11*.55+.12+random.uniform(-.05,.05)))
    for y in range(52,65):
        for x in range(x0+2,x0+9): px(x,y,ramp(VI,(x-x0-2)/9*.5+(y-52)/13*.5))
    for k in range(9):
        for q in(0,1):
            x=x0+8-k+q+0; y=53+k
            if x0+2<=x<=x0+8 and y<65: px(x,y,'eefaff' if q==0 else 'b5dff5')
    for x in range(x0+1,x0+10): px(x,51,'3a1c10'); px(x,65,'d59a5c')
    for y in range(52,65): px(x0+1,y,'3a1c10'); px(x0+9,y,'c98a4e')
    R(x0+2,67,x0+8,71,'74411f'); 
    for x in range(x0+2,x0+9): px(x,67,'3f2012'); px(x,71,'b9793f')
    for y in range(67,72): px(x0+2,y,'3f2012')
    for x in range(x0,x0+11): px(x,73,'e8bb52' if x<x0+6 else 'b98427')
for y in range(50,74): px(47,y,'6e3c20'); px(48,y,'2a140c')
R(45,59,46,64,'f4c74b'); R(45,59,45,62,'ffeea6'); R(49,59,50,64,'d9a035'); px(49,59,'ffe38a')
# gradas
for x in range(33,63): px(x,74,ramp(['f1e6d2','cbbba2','9d8d78'],(x-33)/29)); 
for x in range(31,65): px(x,75,ramp(['e2d5bf','b9a98f','8a7b67'],(x-31)/33)); px(x,76,'5e5348')
# ventana con reja de fierro y flores (izquierda)
R(15,44,30,63,'d8b789'); 
for x in range(15,31): px(x,44,'fff1d0'); px(x,63,'8f6f4a'); mul(x,43,.9)
for y in range(44,64): px(15,y,'f7e2b8'); px(30,y,'a58258')
R(17,46,28,61,'4b2815')
for y in range(47,61):
    for x in range(18,28): px(x,y,ramp(VI,.2+(x-18)/10*.35+(y-47)/14*.45))
for k in range(8):
    for q in(0,1):
        if 18<=26-k+q<=27: px(26-k+q,48+k,'dff4ff')
for y in range(47,61): px(22,y,'8a5230'); px(23,y,'5b3018')
for x in range(18,28): px(x,53,'8a5230')
for x in(16,19,21,24,26,29):
    for y in range(45,62): px(x,y,'23252e'); 
    px(x,45,'8d93a3'); px(x,46,'5b6070')
for y in(49,57):
    for x in range(16,30): px(x,y,'30333f')
    for x in(17,20,25,28): px(x,y,'777d8d')
R(14,60,31,63,'9a4a2a'); 
for x in range(14,32): px(x,60,'d07b4b' if x<24 else 'b25f38'); px(x,63,'5c2716'); mul(x,64,.72)
FL=['ff5fa8','e02a7c','ffa6cf','b5165c']
random.seed(3)
for x in range(14,32):
    for y in(57,58,59):
        if random.random()<(.95 if y>57 else .5): px(x,y,random.choice(['2f7a35','4ba046','1f5a2a','79c25a']))
for _ in range(24): px(random.randint(14,31),random.choice([56,57,58,59,59]),random.choice(FL))
# cajero automatico (derecha)
R(65,43,80,65,'16294b')
for y in range(43,66): px(65,y,'4d79b5'); px(66,y,'2f5590'); px(80,y,'0c1830')
R(64,41,81,43,'f3bd3a'); 
for x in range(64,82): px(x,41,'ffe79a' if x<74 else 'f8cc58'); px(x,43,'a36d18'); mul(x,44,.7)
for i,x in enumerate((67,)): # rotulo 24H
    for j,l in enumerate(['11.1.1','.1.1.1','11.111','1....1','11...1'][:0]): pass
for x in range(68,79,2): px(x,42,'7a4d0e')
R(68,46,77,53,'0a1226')
for y in range(47,53):
    for x in range(69,77): px(x,y,ramp(['b9fbff','62dcf0','2a9fd0','1a6aa8'],(x-69)/9*.5+(y-47)/6*.5))
R(70,48,74,48,'f4ffff'); R(70,50,72,50,'e8fbff'); px(75,51,'ffd21f'); px(74,51,'ffd21f'); px(75,50,'ffd21f')
R(68,54,77,54,'5d7fae')
for y in(56,58,60):
    for x in(67,70,73)[:3]: px(x,y,'f4f7fc'); px(x+1,y,'c3cede'); px(x,y+1,'2a3d63'); px(x+1,y+1,'1f3052')
R(76,56,79,56,'0a0f1c'); R(76,57,79,57,'8fa3c2'); px(79,55,'5dff8c')
R(76,59,79,60,'0a0f1c'); R(76,61,79,61,'c9d4e6'); R(77,60,78,60,'63b76c')
R(66,63,79,63,'2f5590'); 
for x in range(64,82): px(x,65,'f4cf6a' if x<74 else 'd9a63c')
# faroles a los lados de la puerta
LUZ=set()
for x0 in(31,62):
    R(x0,46,x0+2,53,'1c1c24'); px(x0,46,P[x0,45]); px(x0+2,46,P[x0+2,45]); px(x0,53,P[x0,55]); px(x0+2,53,P[x0+2,55])
    px(x0,47,'4a4b58'); px(x0,48,'5a5b6a')
    for y,k in zip(range(48,52),('fffbd8','ffee9c','ffd257','f0a530')): px(x0+1,y,k); LUZ.add((x0+1,y))
# contorno oscuro de los pilares y base
for y in range(26,75): px(4,y,'3a3038') if P[4,y][3]==0 or y>25 else None; px(91,y,'2a2230')
for x in list(range(4,31))+list(range(65,92)): px(x,75,'2a2430')

import numpy as np
for y in range(H):
    for x in range(W):
        r,g,b,a=P[x,y]
        if a==255 and ((37<=x<=58 and 46<=y<=64) or (18<=x<=27 and 47<=y<=56)) and b>r+25 and b>95: VID.add((x,y))
        if (37<=x<=58 and 53<=y<=64 or 18<=x<=27 and 47<=y<=56) and r>210 and b>225: VID.add((x,y))
S='Reports/Dispatch/arte/banco/facade_banco_patito_vicuna'
im.save(S+'.png')
# el mismo tono de cada hora que ya usa la casona blanca, sin cambiar ni un pixel de forma
F='Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_blanca'
A=np.array(Image.open(F+'.png').convert('RGBA')).astype(float); base=np.array(im).astype(float); fin=[im]
for v in('_dawn','_sunset','_night','_night_lit','_night_unlit'):
    B=np.array(Image.open(F+v+'.png').convert('RGBA')).astype(float)
    m=(A[...,3]==255)&(B[...,3]==255); m&=~((A[...,2]>A[...,0]+15)); 
    X=np.c_[A[m][:,:3],np.ones(m.sum())]; Y=B[m][:,:3]
    for _ in range(4): # ajuste sin dejarse llevar por ventanas y faroles encendidos
        M=np.linalg.lstsq(X,Y,rcond=None)[0]; e=np.abs(X@M-Y).max(1); k=e<=max(8,np.percentile(e,85)); X,Y=X[k],Y[k]
    o=base.copy(); o[...,:3]=np.clip(np.c_[base[...,:3].reshape(-1,3),np.ones(W*H)]@M,0,255).reshape(H,W,3)
    q=Image.fromarray(o.round().astype('uint8')).copy(); Q=q.load()
    if v in('_night','_night_lit'):
        for x,y in VID: # luz calida adentro, conserva reflejos y sombras del vidrio
            l=(P[x,y][0]*.3+P[x,y][1]*.5+P[x,y][2]*.2)/255; Q[x,y]=ramp(['b8641f','e58f35','ffc062','ffe3a0'],l*1.05-.15)
        for y in range(47,53): 
            for x in range(69,77): Q[x,y]=P[x,y]
        Q[79,55]=P[79,55]
        for y in range(27,41): # el letrero de noche se ve iluminado por los faroles
            for x in range(13,83):
                if P[x,y][3]==255:
                    t=.72 if P[x,y][0]>140 else .4
                    Q[x,y]=tuple(round(a+(b-a)*t) for a,b in zip(Q[x,y][:3],P[x,y][:3]))+(255,)
    if v!='_night_unlit' :
        for x,y in LUZ: Q[x,y]=P[x,y]
    q.save(S+v+'.png'); fin.append(q)
hoja=Image.new('RGB',(3*(W*7+24)+24,2*(H*7+24)+24),(96,99,106))
for n,i in enumerate(fin):
    g=i.resize((W*7,H*7),0); hoja.paste(g,(24+(n%3)*(W*7+24),24+(n//3)*(H*7+24)),g)
hoja.save('Reports/QA_Capturas/banco_patito_nuevo.png')

print(len(set(im.get_flattened_data())),'colores')
b=Image.new('RGBA',(W+16,H+16),(131,133,138,255)); b.alpha_composite(im,(8,8)); b.resize((b.width*14,b.height*14),0).convert('RGB').save('Reports/QA_Capturas/ig/banco.png')
