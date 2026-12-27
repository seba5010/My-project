# Piezas comunes de las fachadas de Vicuna: 16 px por casilla, luz de arriba a la izquierda, 6 variantes de hora.
import random, numpy as np
from PIL import Image
def c(h,a=255): return tuple(int(h[i:i+2],16) for i in (0,2,4))+(a,)
def ramp(ks,t):
    t=max(0,min(.9999,t))*(len(ks)-1); i=int(t); t-=i
    return tuple(round(a+(b-a)*t) for a,b in zip(c(ks[i])[:3],c(ks[i+1])[:3]))+(255,)
r=lambda v=.05: random.uniform(-v,v)
VI=['bfe4f5','7fb4d6','4a7ea8','2c557c','1a3654','10233a']; FI=['7b8796','59636f','3f4854','2a313b','1b2028']
MAD=['c98a4e','a66a35','824e26','5f371b','412513']; TEJA=['f0a070','d97b4c','bd5b36','984428','6f2f1e','4a1f17']
ZINC=['fbfaf3','e6e3d8','c9c5b8','a7a296','827d73','5f5b54']; PIE=['efe2cf','d3c0a8','b39c84','8f7a66','6b5a4c','4a3e36']
L5=dict(zip('ABCDEFGHIJLMNOPQRSTUVXYZÑ&-.',['01110 11011 11011 11111 11011 11011 11011','11110 11011 11110 11011 11011 11011 11110','01111 11011 11000 11000 11000 11011 01110','11110 11011 11011 11011 11011 11011 11110','11111 11000 11110 11000 11000 11000 11111','11111 11000 11110 11000 11000 11000 11000','01111 11000 11000 11011 11011 11011 01111','11011 11011 11011 11111 11011 11011 11011','11 11 11 11 11 11 11','00011 00011 00011 00011 11011 11011 01110','11000 11000 11000 11000 11000 11000 11111','1100011 1110111 1111111 1101011 1100011 1100011 1100011','110011 111011 111111 110111 110011 110011 110011','01110 11011 11011 11011 11011 11011 01110','11110 11011 11011 11110 11000 11000 11000','01110 11011 11011 11011 11011 11101 01111','11110 11011 11011 11110 11110 11011 11011','01111 11000 11100 01110 00111 00011 11110','111111 001100 001100 001100 001100 001100 001100','11011 11011 11011 11011 11011 11011 01110','11011 11011 11011 11011 11011 01110 00100','11011 11011 01110 00100 01110 11011 11011','110011 110011 011110 001100 001100 001100 001100','11111 00011 00110 01100 11000 11000 11111','011110 110011 111011 111111 110111 110011 110011','01100 11010 01100 11011 11010 11010 01101','000 000 000 111 000 000 000','0 0 0 0 0 0 1']))
L3=dict(zip('ABCDEFGHIJLMNOPQRSTUVXYZ0123456789Ñ',['010 101 111 101 101','110 101 110 101 110','011 100 100 100 011','110 101 101 101 110','111 100 110 100 111','111 100 110 100 100','011 100 101 101 011','101 101 111 101 101','1 1 1 1 1','001 001 001 101 010','100 100 100 100 111','10001 11011 10101 10001 10001','1001 1101 1011 1001 1001','111 101 101 101 111','110 101 110 100 100','111 101 101 111 001','110 101 110 101 101','111 100 111 001 111','111 010 010 010 010','101 101 101 101 111','101 101 101 101 010','101 101 010 101 101','101 101 010 010 010','111 001 010 100 111','111 101 101 101 111','010 110 010 010 111','111 001 111 100 111','111 001 111 001 111','101 101 111 001 001','111 100 111 001 111','111 100 111 101 111','111 001 010 010 010','111 101 111 101 111','111 101 111 001 111','1111 1001 1101 1011 1001']))
TIL=str.maketrans('ÑÁÉÍÓÚ','NAEIOU')
class Fa:
    def __init__(s,W,H,seed=7):
        random.seed(seed); s.W,s.H=W,H; s.im=Image.new('RGBA',(W,H),(0,0,0,0)); s.P=s.im.load(); s.VID=set(); s.LUZ=set()
    def px(s,x,y,k):
        if 0<=x<s.W and 0<=y<s.H: s.P[x,y]=k if isinstance(k,tuple) else c(k); s.VID.discard((x,y)); s.LUZ.discard((x,y))
    def R(s,x0,y0,x1,y1,k):
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): s.px(x,y,k)
    def G(s,x0,y0,x1,y1,ks,a=.1,h=.35,v=.25,n=.03):   # relleno con degradado y grano
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): s.px(x,y,ramp(ks,a+h*(x-x0)/max(1,x1-x0)+v*(y-y0)/max(1,y1-y0)+r(n)))
    def mul(s,x,y,f):
        if 0<=x<s.W and 0<=y<s.H and s.P[x,y][3]:
            q=s.P[x,y]; f=f if isinstance(f,tuple) else (f,)*3; s.P[x,y]=tuple(max(0,min(255,round(v*m))) for v,m in zip(q,f))+(q[3],)
    def sombra(s,x0,x1,y,n=7,f0=.55):                # sombra que bota un alero
        for j in range(n):
            f=f0+(1-f0)*j/n
            for x in range(x0,x1+1): s.mul(x,y+j,(f*.97,f*.97,min(1,f*1.06)))
    def piso(s,x0,x1,y0,al=150):
        m=(x0+x1)/2; w=(x1-x0)/2+2; h=s.H-y0
        for x in range(s.W):
            for y in range(y0,s.H):
                d=((x-m)/w)**2+((y-y0)/h)**2
                if d<1 and s.P[x,y][3]==0: s.P[x,y]=(22,22,32,int(al*(1-d)**.6))
    colonial=False                                    # True solo si las fotos de hoy muestran faroles de fierro
    def muro(s,x0,y0,x1,y1,ks,manchas=0):
        manchas=0                                     # pintura de hoy, limpia (pedido del dueño 2026-12-26)
        s.G(x0,y0,x1,y1,ks,.10,.32,.12,.035)
        for _ in range(manchas):                      # estuco parchado y chorreado, muy suave
            a,b=random.randint(x0,x1),random.randint(y0,y1); w,h=random.randint(3,9),random.randint(2,6); f=random.choice((.94,.96,1.03,1.045))
            for y in range(b,min(y1,b+h)+1):
                for x in range(a,min(x1,a+w)+1):
                    if ((x-a-w/2)/(w/2+.3))**2+((y-b-h/2)/(h/2+.3))**2<1: s.mul(x,y,f)
    def zocalo(s,x0,y0,x1,y1,ks=PIE):                 # piedra irregular
        s.R(x0,y0,x1,y1,ks[4]); y=y0+1
        while y<=y1:
            h=min(random.choice((3,4,5)),y1-y+1); x=x0-random.randint(0,3)
            while x<=x1:
                w=random.randint(5,10); t=random.uniform(.12,.48)
                for j in range(h-1 if h>1 else 1):
                    for i in range(w-1):
                        if x0<=x+i<=x1 and not((i in(0,w-2)) and j in(0,h-2) and random.random()<.6):
                            s.px(x+i,y+j,ramp(ks,t+(-.13 if j==0 or i==0 else 0)+(.14 if j==h-2 or i==w-2 else 0)+.12*(x+i-x0)/(x1-x0)+r(.05)))
                x+=w
            y+=h
        for x in range(x0,x1+1): s.px(x,y0,ramp(ks,.02+.2*(x-x0)/(x1-x0))); s.mul(x,y1,.72)
    def tejas(s,x0,y0,x1,y1,incl=0):                  # tejas coloniales; incl = cuanto se abre abajo
        n=y1-y0
        for y in range(y0,y1+1):
            t=(y-y0)/max(1,n); d=round(incl*(1-t))
            for x in range(x0+d,x1+1-d):
                u=(x-x0)%5; fila=(y-y0)//4; j=(y-y0)%4; random.seed((x//5)*131+fila*977+x0*7); tono=random.uniform(-.09,.13)
                random.seed(x*9176+y*31337); s.px(x,y,ramp(TEJA,(.12,.05,.30,.52,.86)[u]+tono+(.0,-.05,.05,.30)[j]*(1 if u<4 else .3)+.10*t+r(.03)))
            for x in(x0+d,x1-d): s.mul(x,y,.7)
        for x in range(x0+incl,x1+1-incl): s.px(x,y0,ramp(TEJA,.02+.12*((x-x0)%7==0)+.15*(x-x0)/(x1-x0))); s.mul(x,y0+1,.82)
        for x in range(x0,x1+1):                      # borde: la boca redonda de cada teja
            u=(x-x0)%5; s.px(x,y1+1,ramp(TEJA,(.35,.3,.45,.62,.98)[u])); 
            if u in(1,2): s.px(x,y1+1,'4a1f17')
    def zinc(s,x0,y0,x1,y1,oxido=0,incl=0,ks=('f4f7f9','d3dbe0','aeb9c0','8a969f','69757e','4b555d')):   # techo metalico nuevo, de panel emballetado
        ks=list(ks)
        for y in range(y0,y1+1):
            t=(y-y0)/max(1,y1-y0); d=round(incl*(1-t))
            for x in range(x0+d,x1+1-d):
                u=(x-x0)%9; s.px(x,y,ramp(ks,(.0 if u==0 else .62 if u==8 else .20+.02*u)+.26*t+.10*(x-x0)/(x1-x0)+r(.012)))
        for x in range(x0+incl,x1+1-incl): s.px(x,y0,'ffffff'); s.px(x,y0+1,ramp(ks,.12+.1*(x-x0)/(x1-x0)))
        for x in range(x0,x1+1): s.px(x,y1+1,ramp(ks,.05+.3*(x-x0)/(x1-x0))); s.px(x,y1+2,ks[4])      # canaleta
    def viga(s,x0,y0,x1,y1,ks=MAD):                   # cornisa o alero
        n=y1-y0
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): s.px(x,y,ramp(ks,(.02 if y==y0 else .22+.55*(y-y0)/max(1,n))+.15*(x-x0)/(x1-x0)+r(.03)))
        for x in range(x0,x1+1): s.mul(x,y1,.7)
    def vidrio(s,x0,y0,x1,y1,a=.30,brillo=1):
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): s.px(x,y,ramp(VI,a+.32*(x-x0)/max(1,x1-x0)+.25*(y-y0)/max(1,y1-y0)+r(.03))); s.VID.add((x,y))
        if brillo:
            m=min(x1-x0,y1-y0)
            for k in range(m):
                for q in(0,1):
                    x,y=x1-k-q-(x1-x0)//4,y0+k
                    if x0<=x<=x1 and y<=y1: s.P[x,y]=c('dff3fc') if q==0 else c('9ccbe4')
    def ventana(s,x0,y0,x1,y1,marco=MAD,reja=1,hojas=2,alfe='efe2cf'):
        s.R(x0-3,y0-3,x1+3,y1+3,marco[2])
        for x in range(x0-3,x1+4): s.px(x,y0-3,marco[0]); s.px(x,y1+3,marco[4])
        for y in range(y0-3,y1+4): s.px(x0-3,y,marco[1]); s.px(x1+3,y,marco[4])
        s.R(x0-1,y0-1,x1+1,y1+1,'201914'); s.vidrio(x0,y0,x1,y1,.30,0 if reja else 1)
        for h in range(1,hojas):
            x=x0+round((x1-x0+1)*h/hojas)
            for y in range(y0,y1+1): s.px(x,y,marco[1]); s.px(x-1,y,marco[3])
        for x in range(x0,x1+1): s.px(x,y0+(y1-y0)//3,marco[2])
        if reja:
            for x in range(x0,x1+1,2):
                for y in range(y0-1,y1+2): s.px(x,y,ramp(FI,.15+.4*(y-y0)/(y1-y0)))
            for y in(y0+2,(y0+y1)//2+1,y1-2):
                for x in range(x0-1,x1+2): s.px(x,y,ramp(FI,.05+.4*(x-x0)/(x1-x0))); 
            for x in range(x0+1,x1,4): s.px(x,(y0+y1)//2-1,FI[0]); s.px(x+1,(y0+y1)//2-2,FI[1])
        for x in range(x0-4,x1+5): s.px(x,y1+4,alfe); s.px(x,y1+5,'7d6d5c'); s.mul(x,y1+6,.78); s.mul(x,y1+7,.9)
    def fronton(s,x0,x1,y,alto,ks):                   # moldura en punta sobre la ventana
        m=(x0+x1)/2
        for x in range(x0,x1+1):
            yy=y-round(alto*(1-abs(x-m)/((x1-x0)/2)))
            s.px(x,yy,ks[0] if x<m else ks[1]); s.px(x,yy+1,ks[2]); s.px(x,yy+2,ks[3]); s.mul(x,yy+3,.75)
    def puerta(s,x0,y0,x1,y1,ks=MAD,hojas=2,marco=None,abierta=0):
        m=marco or ks; s.R(x0-3,y0-3,x1+3,y1,m[2])
        for x in range(x0-3,x1+4): s.px(x,y0-3,m[0])
        for y in range(y0-3,y1+1): s.px(x0-3,y,m[1]); s.px(x1+3,y,m[4])
        s.R(x0-1,y0-1,x1+1,y1,'1b1410'); w=(x1-x0+1)//hojas
        for h in range(hojas):
            a=x0+h*w; b=a+w-2 if h<hojas-1 else x1
            if abierta==h+1:
                for y in range(y0,y1+1):
                    for x in range(a,b+1): s.px(x,y,ramp(['6b4a2f','3a281b','1b1410'],.15+.75*(y1-y)/(y1-y0)+r(.05))); s.VID.add((x,y))
                continue
            s.G(a,y0,b,y1,ks,.18,.25,.2,.05)
            for x in range(a,b+1,3):
                for y in range(y0,y1+1): s.mul(x,y,.86)
            H3=(y1-y0-2)//3
            for q in range(3):                        # tableros
                p=y0+2+q*H3; z=p+H3-3
                for x in range(a+1,b): s.px(x,p,ks[4]); s.px(x,z,ks[0])
                for y in range(p,z+1): s.px(a+1,y,ks[4]); s.px(b-1,y,ks[1])
        s.px(x0+w-3 if hojas>1 else x1-1,(y0+y1)//2+1,'ffd76a'); s.px(x0+w-3 if hojas>1 else x1-1,(y0+y1)//2+2,'a9761f')
        for x in range(x0-3,x1+4): s.px(x,y1,'cdbfa9'); 
    def farol(s,x,y):                                 # farol de muro
        if not s.colonial: return s.aplique(x,y)
        s.R(x+1,y,x+3,y,'1b2028'); s.R(x,y+1,x+4,y+1,'2a313b'); s.px(x+2,y-1,'59636f')
        for j in range(2,6):
            s.px(x if j<4 else x+1,y+j,'1b2028'); s.px(x+4 if j<4 else x+3,y+j,'1b2028')
            for i in range(1,4):
                if j<4 or i==2: s.px(x+i,y+j,ramp(['fff9dc','ffe08c','e9a53a'],(i+j-3)/5)); s.LUZ.add((x+i,y+j))
        s.R(x+1,y+6,x+3,y+6,'1b2028'); s.px(x+2,y+7,'3f4854'); s.px(x+2,y+8,'1b2028')
        for j in range(2,8): s.mul(x+5,y+j,.8)
    def aplique(s,x,y):                               # aplique LED actual: luz hacia arriba y hacia abajo
        s.R(x+1,y+1,x+3,y+5,'2a313b'); s.R(x+1,y+1,x+1,y+5,'59636f'); s.R(x+4,y+2,x+4,y+5,'1b2028')
        for yy in(y,y+6): s.R(x+1,yy,x+3,yy,'fff3c0'); s.LUZ|={(x+1,yy),(x+2,yy),(x+3,yy)}
        for j in(1,2,3):
            for i in range(1-j//2,4+j//2): s.mul(x+i,y-j,1.05+.03*(3-j)); s.mul(x+i,y+6+j,1.05+.03*(3-j))
    def aire(s,x,y):                                  # equipo exterior de aire acondicionado
        s.R(x,y,x+12,y+8,'dfe5e9'); s.R(x,y,x+12,y,'ffffff'); s.R(x,y+8,x+12,y+8,'8f9aa3'); s.R(x+12,y,x+12,y+8,'a9b4bb'); cx,cy=x+4,y+4
        for j in range(-3,4):
            for i in range(-3,4):
                d=(i*i+j*j)**.5
                if d<3.6: s.px(cx+i,cy+j,'3f4854' if d>2.7 else ('8f9aa3' if (i+j)%2 else '6b7680'))
        s.px(cx,cy,'dfe5e9'); s.R(x+9,y+2,x+10,y+2,'8f9aa3'); s.R(x+9,y+4,x+10,y+4,'8f9aa3'); s.R(x+2,y+9,x+2,y+10,'59636f'); s.R(x+10,y+9,x+10,y+10,'59636f'); s.mul(x+13,y+4,.8)
    def camara(s,x,y): s.R(x,y,x+3,y+1,'f4f7f9'); s.px(x+4,y+1,'2a313b'); s.px(x,y+2,'8f9aa3'); s.px(x+3,y,'ff5a4a')
    def abierto(s,x,y,t='ABIERTO'):                   # letrerito LED
        w=s.ancho(t,L3); s.R(x,y,x+w+3,y+8,'121318'); s.R(x,y,x+w+3,y,'3f4854'); s.txt(t,x+2,y+2,'ff5a4a',None,L3)
        for yy in range(y,y+9):
            for xx in range(x,x+w+4): s.LUZ.add((xx,yy))
    def tarjetas(s,x,y):                              # se aceptan tarjetas
        s.R(x,y,x+6,y+4,'ffffff'); s.R(x+1,y+1,x+2,y+3,'2364b0'); s.R(x+4,y+1,x+5,y+3,'e8792f'); s.px(x+3,y+2,'9aa5ae')
    def ancho(s,t,f=L5):
        t=t.translate(TIL); return sum((3 if ch==' ' else len(f[ch].split()[0])+1) for ch in t)-1
    def txt(s,t,x,y,ks,som=None,f=L5):
        for pas in(1,0):
            X=x
            for ch in t:
                if ch==' ': X+=3; continue
                g=f[ch.translate(TIL)].split(); k0=ks[0] if isinstance(ks,list) else ks; w=len(g[0])
                if ch in 'ÑÁÉÍÓÚ' and not pas:
                    m=X+w//2; Q=[(m-1,y-2),(m,y-3),(m+1,y-2),(m+2,y-3)] if ch=='Ñ' and f is L5 else [(m-1,y-2),(m,y-2)] if ch=='Ñ' else [(m,y-2),(m+1,y-3)]
                    for a,b in Q: s.px(a,b,k0)
                for j,l in enumerate(g):
                    for i,b in enumerate(l):
                        if b=='1':
                            if pas and som: s.px(X+i+1,y+j+1,som)
                            if not pas: s.px(X+i,y+j,ramp(ks,j/(len(g)-1)) if isinstance(ks,list) else ks)
                X+=len(g[0])+1
    def dib(s,t,x,y,K):
        for j,l in enumerate(t.strip('\n').split('\n')):
            for i,ch in enumerate(l):
                if ch in K: s.px(x+i,y+j,K[ch])
    def variantes(s,ruta,letreros=()):
        F='Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_blanca'; W,H,P=s.W,s.H,s.P
        s.im.save(ruta+'.png'); A=np.array(Image.open(F+'.png').convert('RGBA')).astype(float); base=np.array(s.im).astype(float); fin=[s.im]
        for v in('_dawn','_sunset','_night','_night_lit','_night_unlit'):
            B=np.array(Image.open(F+v+'.png').convert('RGBA')).astype(float)
            m=(A[...,3]==255)&(B[...,3]==255)&~(A[...,2]>A[...,0]+15); X=np.c_[A[m][:,:3],np.ones(m.sum())]; Y=B[m][:,:3]
            for _ in range(4):
                M=np.linalg.lstsq(X,Y,rcond=None)[0]; e=np.abs(X@M-Y).max(1); k=e<=max(8,np.percentile(e,85)); X,Y=X[k],Y[k]
            o=base.copy(); o[...,:3]=np.clip(np.c_[base[...,:3].reshape(-1,3),np.ones(W*H)]@M,0,255).reshape(H,W,3)
            q=Image.fromarray(o.round().astype('uint8')).copy(); Q=q.load()
            if v in('_night','_night_lit'):
                for x,y in s.VID:
                    l=(P[x,y][0]*.3+P[x,y][1]*.5+P[x,y][2]*.2)/255; Q[x,y]=ramp(['a5571b','dc8630','fdba5a','ffe3a0'],l*.95+.03)
                for x0,y0,x1,y1 in letreros:
                    for y in range(y0,y1+1):
                        for x in range(x0,x1+1):
                            t=.7 if P[x,y][0]+P[x,y][1]>330 else .38; Q[x,y]=tuple(round(a+(b-a)*t) for a,b in zip(Q[x,y][:3],P[x,y][:3]))+(P[x,y][3],)
            if v!='_night_unlit':
                for x,y in s.LUZ: Q[x,y]=P[x,y]
            q.save(ruta+v+'.png'); fin.append(q)
        print(ruta.split('/')[-1],W,H,len(set(s.im.get_flattened_data())),'colores'); return fin

_BUS={}
def busto(f,id,cx,yb,alto=24,x0=None,x1=None,y0=None):              # persona de verdad (NPC nuevo) asomada: se dibuja de la cabeza hacia abajo y se corta en yb
    if id not in _BUS:
        q=Image.open(f'Reports/Dispatch/arte/personal/listo/{id}.png').convert('RGBA').crop((0,0,128,128)); _BUS[id]=q.crop(q.getbbox())
    q=_BUS[id]; k=alto/q.height; q=q.convert('RGBa').resize((round(q.width*k),round(alto)),Image.LANCZOS).convert('RGBA'); Q=q.load()
    return q,Q
def asoma(f,id,cx,ytop,yb,alto=24,x0=-99,x1=999):
    q,Q=busto(f,id,cx,yb,alto)
    for y in range(q.height):
        for x in range(q.width):
            X,Y=cx-q.width//2+x,ytop+y
            if Y<=yb and x0<=X<=x1 and Q[x,y][3]>120: f.px(X,Y,Q[x,y][:3]+(255,)); f.VID.discard((X,Y))
