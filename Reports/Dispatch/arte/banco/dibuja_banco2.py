# Banco Patito segun las fotos del edificio real: dos pisos, balcon, columnas, cajero 24 horas y rejas. 128x96.
import random
import numpy as np
from PIL import Image
random.seed(5010); W,H=128,96
im=Image.new('RGBA',(W,H),(0,0,0,0)); P=im.load(); VID=set(); LUZ=set()
def c(h,a=255): return tuple(int(h[i:i+2],16) for i in (0,2,4))+(a,)
def px(x,y,k):
    if 0<=x<W and 0<=y<H: P[x,y]=k if isinstance(k,tuple) else c(k)
def R(x0,y0,x1,y1,k):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): px(x,y,k)
def mul(x,y,f):
    if 0<=x<W and 0<=y<H and P[x,y][3]:
        r,g,b,a=P[x,y]; f=f if isinstance(f,tuple) else (f,)*3; P[x,y]=tuple(max(0,min(255,round(v*m))) for v,m in zip((r,g,b),f))+(a,)
def ramp(ks,t):
    t=max(0,min(.9999,t))*(len(ks)-1); i=int(t); t-=i; return tuple(round(a+(b-a)*t) for a,b in zip(c(ks[i])[:3],c(ks[i+1])[:3]))+(255,)
r=lambda v=.05: random.uniform(-v,v)
MU=['fffdf6','fbf6ea','f1e9da','e2d7c5','cdbfab','b3a591']; FI=['5a6472','444c59','323843','23272f','171a20']
CO=['c4d0d8','93a3af','6f7f8c','53616d','3c4751']; VI=['bfe4f5','7fb4d6','4a7ea8','2c557c','1a3654','10233a']
AZ=['3a6ab0','28518f','1b3b6e','122a52','0c1d3b']; OR=['fff3b8','ffdc62','f6bf34','d8951f','a26612']
# sombra en el suelo
for x in range(0,128):
    for y in range(90,96):
        d=((x-63.5)/66)**2+((y-90)/6)**2
        if d<1: px(x,y,(22,22,32,int(160*(1-d)**.6)))
# muro principal y torre de la escala
for y in range(12,90):
    for x in range(2,108): px(x,y,ramp(MU,.06+.34*(x-2)/106+.06*(y-12)/78+r(.035)))
for y in range(3,90):
    for x in range(107,126): px(x,y,ramp(MU,.24+.38*(x-107)/19+r(.03)))
for y in(30,46,60): # juntas de los paneles de la torre
    for x in range(107,126): mul(x,y,.80); mul(x,y+1,1.05)
for y in range(3,90): mul(107,y,.62); mul(108,y,1.06)
R(105,1,127,2,'fffef9'); 
for x in range(105,128): px(x,3,'cbbfae'); mul(x,4,.80); mul(x,5,.90); px(x,1,ramp(MU,.3*(x-105)/22))
for x in range(127,128): px(x,3,'8f8474')
# losa del techo, saliente y volada
for x in range(0,109):
    px(x,7,ramp(['fffffb','f6f0e2'],x/108)); px(x,8,ramp(['fffdf4','efe6d4'],x/108+r())); px(x,9,ramp(['f7f0e1','e4d9c5'],x/108+r())); px(x,10,ramp(['e6dcc9','cfc2ac'],x/108)); px(x,11,'8d8171')
    if x%23==11: mul(x,8,.86); mul(x,9,.86); mul(x,10,.86)
for y in range(7,12): px(0,y,'fffffb' if y<10 else 'd9cebb'); px(108,y,'9c8f7c')
for y,f in zip(range(12,20),(.55,.60,.66,.73,.80,.86,.92,.96)): # sombra bajo el alero
    for x in range(2,107): mul(x,y,(f*.98,f*.98,min(1,f*1.05)))
R(1,12,1,89,'8b8070')
# ventanas del segundo piso con cortinas
def cortinas(x0,y0,x1,y1):
    R(x0-1,y0-1,x1+1,y1+1,'2a2521'); 
    for x in range(x0-1,x1+2): px(x,y0-2,'d8cdba'); 
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            u=(x-x0)%3; px(x,y,ramp(['f4f7fa','cfdbe6','9db2c6','6d86a0'],.12+.24*u+.35*(y1-y<6)+.3*(y-y0<2)+r())); VID.add((x,y))
    m=(x0+x1)//2
    for y in range(y0,y1+1): px(m,y,'2a2521'); px(m+1,y,'4a4038'); VID.discard((m,y)); VID.discard((m+1,y))
    for y in range(y0,y1+1):
        for q in(1,2):
            for s in(m-q,m+1+q): px(s,y,ramp(VI,.35+.5*(y-y0)/(y1-y0)+r()))
    for x in range(x0,x1+1): px(x,y0+4,'2a2521'); VID.discard((x,y0+4))
for a in(10,29,49,63,86): cortinas(a,20,a+10,43)
# lamparas del alero
for x in(23,62,97): R(x,12,x+3,12,'23272f'); px(x+1,13,'fff3c0'); px(x+2,13,'ffdf8a'); LUZ|={(x+1,13),(x+2,13)}
# baranda metalica del balcon
R(2,32,106,44,'1b1e25')
for x in range(2,107):
    px(x,32,ramp(['9aa5b3','6a7482'],(x-2)/105)); px(x,33,'2b303a')
    for y in(35,38,41): px(x,y,ramp(FI,.02+.45*(x-2)/105)); px(x,y+1,ramp(FI,.35+.35*(x-2)/105))
    for y in(34,37,40,43): px(x,y,ramp(['4b4640','35312e','2a2829'],(x-2)/105+r()))
    px(x,44,'14161b')
for x in(2,23,44,60,76,91,106): R(x,32,x,44,'14161b'); R(x+1 if x<106 else x-1,33,x+1 if x<106 else x-1,43,'6a7482')
VID={(x,y) for x,y in VID if y<32}
# losa del balcon
for x in range(0,108): px(x,45,ramp(['fffef8','efe6d5'],x/107)); px(x,46,ramp(['ece2d0','cdbfa9'],x/107)); px(x,47,'6f6558')
# columnas: van desde el suelo hasta el alero, por detras del letrero
for x0 in(3,45,76,103):
    for y in range(12,90):
        for i,k in enumerate((0,1,3)): px(x0+i,y,ramp(CO,k/4+.02+r(.03)))
        if y<16: 
            for i in range(3): mul(x0+i,y,.62+.09*(y-12))
        if y>47: mul(x0+3,y,.84)
    R(x0-1,11,x0+3,11,'5b6772')
    [VID.discard((x,y)) for x in range(x0-1,x0+4) for y in range(12,90)]; R(x0-1,87,x0+3,89,'53616d'); R(x0-1,87,x0+3,87,'93a3af')
# letrero largo azul con franja dorada
for y in range(48,61):
    for x in range(1,108): px(x,y,ramp(AZ,.42+.42*(y-48)/12+r(.025)-.34*max(0,1-abs((x-88)+(y-54)*2.2)/13)-.16*max(0,1-abs((x-101)+(y-54)*2.2)/6)))
for x in range(1,108): px(x,48,'4d7fc4' if x<60 else '3a68a8'); px(x,59,ramp(['ffe680','f6bf34','d8951f'],x/107)); px(x,60,ramp(['f6bf34','c98a1c','96601a'],x/107)); mul(x,61,.60); mul(x,62,.74); mul(x,63,.88)
R(1,48,1,60,'7fb0ec'); R(107,48,107,60,'0a1730')
G={'B':['11110','11011','11110','11011','11011','11011','11110'],'A':['01110','11011','11011','11111','11011','11011','11011'],'N':['11001','11101','11111','11111','11011','11001','11001'],
'C':['01111','11011','11000','11000','11000','11011','01110'],'O':['01110','11011','11011','11011','11011','11011','01110'],'P':['11110','11011','11011','11110','11000','11000','11000'],'T':['111111','111111','001100','001100','001100','001100','001100'],'I':['11']*7}
def txt(s,x,y):
    for ch in s:
        if ch==' ': x+=3; continue
        g=G[ch]
        for j,l in enumerate(g):
            for i,b in enumerate(l):
                if b=='1': px(x+i+1,y+j+1,'081329')
        for j,l in enumerate(g):
            for i,b in enumerate(l):
                if b=='1': px(x+i,y+j,['ffffff','fffdf2','fff8dc','fff0bd','ffe79a','ffdb74','f7c951'][j])
        x+=len(g[0])+1
    return x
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
for y in range(48,59): # placa dorada del pato
    for x in range(2,18): px(x,y,ramp(['2f62ad','1c437f','102b58'],(x-2+y-48)/27))
for j,l in enumerate(D):
    for i,ch in enumerate(l):
        if ch!='.': px(3+i,46+j,KD[ch])
print('texto termina en',txt('BANCO PATITO',21,50))
# --- primer piso ---
# numero 384 y placa
NU={'3':'111 001 011 001 111','8':'111 101 111 101 111','4':'101 101 111 001 001','2':'111 001 111 100 111','H':'101 101 111 101 101','O':'111 101 101 101 111','R':'110 101 110 101 101','A':'010 101 111 101 101','S':'111 100 111 001 111'}
def mini(s,x,y,k,som=None):
    for ch in s:
        if ch==' ': x+=2; continue
        for j,l in enumerate(NU[ch].split()):
            for i,b in enumerate(l):
                if b=='1':
                    if som: px(x+i+1,y+j+1,som)
        for j,l in enumerate(NU[ch].split()):
            for i,b in enumerate(l):
                if b=='1': px(x+i,y+j,k)
        x+=4
# cajero 24 horas: letrero amarillo y sala de vidrio
R(9,72,31,88,'20242c')
for y in range(73,88):
    for x in range(10,31): px(x,y,ramp(VI,.42+.25*(x-10)/20+.2*(y-73)/15+r(.03))); VID.add((x,y))
R(20,73,21,87,'2c323c'); 
for y in range(73,88): px(20,y,'59636f'); VID.discard((20,y)); VID.discard((21,y))
for k in range(8):
    for x0 in(18,29):
        for q in(0,1):
            x=x0-k-q; y=74+k
            if (10<=x<=19 or 22<=x<=30): px(x,y,'d5eefa' if q==0 else '8cc0dd')
R(23,75,29,87,'1b3b6e'); R(23,75,29,75,'f6bf34'); R(23,76,23,87,'3a6ab0'); R(24,77,28,80,'0a1226') # maquina
for y in(77,78,79,80):
    for x in range(24,29): px(x,y,ramp(['c8fdff','62dcf0','2a9fd0','1a6aa8'],(x-24)/7+(y-77)/7)); LUZ.add((x,y)); VID.discard((x,y))
px(25,78,'f4ffff'); px(26,78,'f4ffff'); px(28,80,'ffd21f'); LUZ|={(23+i,75) for i in range(7)}
for x in(24,26): 
    for y in(82,84): px(x,y,'f4f7fc'); px(x+1,y,'9fb0c8')
px(28,82,'5dff8c'); R(27,86,29,86,'63b76c'); 
for y in range(75,88):
    for x in range(23,30): VID.discard((x,y))
R(18,79,19,83,'d5dde4'); px(18,79,'ffffff')
for y in range(79,84):
    for x in(18,19): VID.discard((x,y))
R(7,62,42,70,'8a5312')
for y in range(63,70):
    for x in range(8,42): px(x,y,ramp(OR,.14+.42*(y-63)/6+.16*(x-8)/33+r(.03)))
for x in range(7,43): px(x,62,'fff6cc' if x<30 else 'ffe48a'); px(x,70,'7a470f'); mul(x,71,.66)
R(7,62,7,70,'ffe48a'); R(42,62,42,70,'8a5312'); mini('24 HORAS',9,64,'16294b')
for y in range(72,88): px(31,y,ramp(MU,.16+r(.03))); px(30,y,'20242c'); VID.discard((31,y)); VID.discard((30,y))
mini('384',33,74,'4b4f58')
R(33,81,40,85,'d9e2ea'); R(33,81,40,81,'ffffff'); R(35,83,38,83,'2c557c'); R(33,85,40,85,'8b97a3') # aviso con horario
# puerta principal: vidrio de cuatro paños con marco oscuro
R(49,63,74,88,'1d2028'); R(49,63,74,63,'4d5563')
for x0,x1,y0,y1 in((50,54,69,87),(56,60,69,87),(62,66,69,87),(68,73,69,87),(50,60,64,67),(62,73,64,67)):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): px(x,y,ramp(VI,.30+.35*(x-48)/26+.28*(y-63)/25+r(.03))); VID.add((x,y))
for k in range(11):
    for x0 in(59,71):
        for q in(0,1):
            x=x0-k-q; y=70+k
            if (x,y) in VID: px(x,y,'e2f5fd' if q==0 else '9accE6'.lower())
for y in range(75,82): 
    for x,k in((60,'e8edf2'),(62,'b3bfca')): px(x,y,k); VID.discard((x,y))
for x in list(range(50,55))+list(range(56,61))+list(range(62,67))+list(range(68,74)): # franja de seguridad con patitos
    if (x,83) in VID: px(x,83,'ffd95a' if x%2 else 'f6bf34'); VID.discard((x,83))
R(51,77,53,79,'fff6cc'); R(51,79,53,79,'f6bf34'); R(70,77,72,79,'fff6cc'); R(70,79,72,79,'f6bf34')
for y in(77,78,79):
    for x in(51,52,53,70,71,72): VID.discard((x,y))
for x in range(46,77): mul(x,62,.9)
# ventanas con reja y aire acondicionado
for x0 in(81,93):
    R(x0-1,63,x0+9,82,'2a2521'); 
    for y in range(64,82):
        for x in range(x0,x0+9): px(x,y,ramp(VI,.36+.3*(x-x0)/9+.25*(y-64)/18+r(.03))); VID.add((x,y))
    for k in range(7):
        x,y=x0+7-k,72+k; px(x,y,'bfe4f5')
    for x in range(x0,x0+9,2):
        for y in range(64,82): px(x,y,ramp(FI,.15+.3*(y-64)/18)); VID.discard((x,y))
    for y in(71,77):
        for x in range(x0-1,x0+10): px(x,y,'5a6472'); VID.discard((x,y))
    for x in range(x0-2,x0+11): px(x,83,'fffaf0'); px(x,84,'a99c88')
    R(x0,64,x0+7,69,'e8ecef') # aire
    for x in range(x0,x0+8): px(x,64,'ffffff'); px(x,69,'7c8790'); px(x,70,'2a2521')
    for y in(66,68):
        for x in range(x0+1,x0+5): px(x,y,'9aa5ae')
    px(x0+6,66,'5b6772'); px(x0+6,67,'c4d0d8'); px(x0+7,65,'b9c3ca'); px(x0+7,68,'8f9aa3')
    for y in range(64,71):
        for x in range(x0,x0+8): VID.discard((x,y))
# vereda en altura, gradas y rampa con pasamanos
for x in range(1,107): px(x,88,ramp(['f3ecdf','d5c9b6'],x/106)); px(x,89,ramp(['c2b6a3','a3967f'],x/106)); 
for x in range(5,107): px(x,90,ramp(['a99d8b','7f7464'],x/106)); 
for x in range(9,107,13): mul(x,88,.84); mul(x,89,.84)
for x in range(46,77): px(x,90,ramp(['ece3d2','cfc3af'],(x-46)/30)); px(x,91,ramp(['b5a994','8c806c'],(x-46)/30))
for x in range(1,107): px(x,92 if 46<=x<77 else 91,'4a423c')
for x in range(79,103): px(x,79,'dbe3e9' if x<92 else 'b4c0c9'); px(x,80,'5b6772'); px(x,84,'93a3af')
for x in(79,87,95,102):
    for y in range(80,89): px(x,y,'a9b7c1'); px(x+1,y,'53616d')
for y in range(79,89):
    for x in range(79,104): VID.discard((x,y))
# torre: ventana alta y porton metalico
R(111,10,122,26,'2a2521'); R(110,9,123,9,'fffdf6'); R(110,27,123,27,'8f8474'); R(111,28,123,28,'b3a591')
for y in range(11,26):
    for x in range(112,122): px(x,y,ramp(VI,.12+.35*(x-112)/9+.35*(y-11)/15+r(.03))); VID.add((x,y))
for k in range(8):
    for q in(0,1): px(120-k-q,12+k,'e8f7fe' if q==0 else 'a9d6ec')
for y in range(11,26): px(117,y,'3b342e'); VID.discard((117,y))
for x in range(112,122): px(x,19,'3b342e'); VID.discard((x,19))
R(110,63,123,89,'3c4751'); 
for y in range(64,89):
    for x in range(111,123): px(x,y,ramp(['a3b3be','7f909d','647482','4d5a66'],.12+.6*(x-111)/11+(.22 if (y-64)%4==3 else -.1 if (y-64)%4==0 else 0)+r(.03)))
R(116,64,117,88,'3c4751'); R(116,64,116,88,'8a9aa6'); R(118,75,118,78,'f6bf34'); R(110,62,123,62,'e2d7c5')
R(114,50,119,55,'1b3b6e'); R(114,50,119,50,'4d7fc4'); px(116,52,'ffd21f'); px(117,52,'ffd21f'); px(115,53,'ffd21f'); px(116,53,'ffd21f'); px(117,53,'e79a12'); px(115,52,'ff8a1e') # placa con patito
R(125,4,125,89,'8f8474'); R(107,90,125,90,'4a423c')

R(1,84,1,89,'8b8070')
print(len(set(im.get_flattened_data())),'colores')
S='Reports/Dispatch/arte/banco/facade_banco_patito_vicuna'; im.save(S+'.png')
# tonos de cada hora: los mismos que ya usa la casona blanca, sin mover un pixel
F='Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_blanca'
A=np.array(Image.open(F+'.png').convert('RGBA')).astype(float); base=np.array(im).astype(float); fin=[im]
for v in('_dawn','_sunset','_night','_night_lit','_night_unlit'):
    B=np.array(Image.open(F+v+'.png').convert('RGBA')).astype(float)
    m=(A[...,3]==255)&(B[...,3]==255)&~(A[...,2]>A[...,0]+15); X=np.c_[A[m][:,:3],np.ones(m.sum())]; Y=B[m][:,:3]
    for _ in range(4):
        M=np.linalg.lstsq(X,Y,rcond=None)[0]; e=np.abs(X@M-Y).max(1); k=e<=max(8,np.percentile(e,85)); X,Y=X[k],Y[k]
    o=base.copy(); o[...,:3]=np.clip(np.c_[base[...,:3].reshape(-1,3),np.ones(W*H)]@M,0,255).reshape(H,W,3)
    q=Image.fromarray(o.round().astype('uint8')).copy(); Q=q.load()
    if v in('_night','_night_lit'):
        for x,y in VID:
            l=(P[x,y][0]*.3+P[x,y][1]*.5+P[x,y][2]*.2)/255; Q[x,y]=ramp(['a5571b','dc8630','fdba5a','ffe3a0'],l*1.0+(.05 if y>60 else -.12))
        for y in range(46,71):
            for x in range(1,108):
                if y<=60 or (7<=x<=42 and y>=62):
                    t=.75 if P[x,y][0]>140 else .4; Q[x,y]=tuple(round(a+(b-a)*t) for a,b in zip(Q[x,y][:3],P[x,y][:3]))+(255,)
    if v!='_night_unlit':
        for x,y in LUZ: Q[x,y]=P[x,y]
    q.save(S+v+'.png'); fin.append(q)
Z=6; hoja=Image.new('RGB',(3*(W*Z+24)+24,2*(H*Z+24)+24),(96,99,106))
for n,i in enumerate(fin):
    g=i.resize((W*Z,H*Z),0); hoja.paste(g,(24+(n%3)*(W*Z+24),24+(n//3)*(H*Z+24)),g)
hoja.save('Reports/QA_Capturas/banco_patito_nuevo.png')
b=Image.new('RGBA',(W+8,H+8),(131,133,138,255)); b.alpha_composite(im,(4,4)); b.resize((b.width*13,b.height*13),0).convert('RGB').save('Reports/QA_Capturas/ig/banco.png')
