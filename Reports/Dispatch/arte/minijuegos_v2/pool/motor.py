# Motor de relieve para pixel art: cada pieza tiene altura y se ilumina desde arriba a la izquierda. No escribe archivos.
import sys,math,random; sys.path[:0]=['Reports/Dispatch/arte/interiores','Reports/Dispatch/arte/fachadas']
import numpy as np
from PIL import Image
from piezas import Fa,L3,L5
LUZ=np.array([-.45,-.62,.64]); LUZ=LUZ/np.linalg.norm(LUZ); MED=LUZ+np.array([0,0,1]); MED=MED/np.linalg.norm(MED)
hx=lambda h:np.array([int(h[i:i+2],16) for i in(0,2,4)],float)
CAO=['f0b888','cf8450','a85c34','824022','5e2a16','3e180d','220b06']; NOGA=['d8a878','a87448','845230','633a20','472614','2e170c','190c06']; ROB=['f4cf9c','d8a468','b67e46','93602f','6e4422','4a2c16','2c180c']
CUER=['ffb0a0','f05a50','cc2c38','a01a2c','741022','4a0a18','28040c']; PETR=['a4e8dc','56b8ae','2f8f88','1f6e6a','155250','0c3839','062224']; LATO=['fffbe0','ffe698','eebc48','c08a28','8a5a18','5a360e','301a06']
PAN=['8ff0c0','4cc490','2a9a6c','1b7a54','125c40','0b422e','062a1e']; CROM=['ffffff','e8f0f4','bccad2','8a9ca8','5e707c','3a4852','1e282e']; NEGR=['8a94a0','5a6470','3c444e','282e36','1a1e24','101216','06070a']
MARF=['ffffff','faf4e4','e8dcc4','ccbc9c','a89878','7c6e54','50462f']; VERD=['d8ffc0','90e070','4cb048','2c8038','1a5c2c','0e3e20','062414']; AZUL=['c0ecff','6ac0f4','2c88d0','1c62a4','124478','0a2c52','051a32']
class Li:
    def __init__(s,W,H,seed=1):
        s.W,s.H=W,H; s.C=np.zeros((H,W,3)); s.A=np.zeros((H,W)); s.Y,s.X=np.mgrid[0:H,0:W].astype(float); s.g=np.random.default_rng(seed)
    def luz(s,m,nx,ny,nz,pal,t=.42,k=.75,esp=0,pot=24,extra=0,ruido=.018,cesp='fffbea',niv=30):
        n=np.sqrt(nx*nx+ny*ny+nz*nz)+1e-9; nx,ny,nz=nx/n,ny/n,nz/n; lam=nx*LUZ[0]+ny*LUZ[1]+nz*LUZ[2]
        T=t+k*(LUZ[2]-lam)+extra+s.g.uniform(-ruido,ruido,(s.H,s.W)); col=paleta(pal,np.round(T*niv)/niv)
        if esp: e=np.clip(nx*MED[0]+ny*MED[1]+nz*MED[2],0,1)**pot*esp; e=np.round(e*8)/8; col=col*(1-e[...,None])+hx(cesp)*e[...,None]
        s.C[m]=col[m]; s.A[m]=255
    def vol(s,m,h,pal,**kw): gy,gx=np.gradient(h); s.luz(m,-gx,-gy,np.ones_like(h),pal,**kw)
    def plano(s,m,pal,t=.4,extra=0,ruido=.02): o=np.zeros((s.H,s.W)); s.luz(m,o,o,o+1,pal,t=t,extra=extra,ruido=ruido)
    def torno(s,cx,perf,pal,suave=1,estrias=0,m2=None,**kw):       # pieza torneada: perf=[(y,radio)...]
        ys=np.arange(s.H).astype(float); w=np.interp(ys,[p[0] for p in perf],[p[1] for p in perf]); 
        dw=np.gradient(w); w=w[:,None]; dw=dw[:,None]; u=(s.X-cx)/np.maximum(w,.01); m=(np.abs(u)<=1)&(s.Y>=perf[0][0])&(s.Y<=perf[-1][0]); u=np.clip(u,-1,1)
        if m2 is not None: m&=m2
        ex=kw.pop('extra',0)
        if estrias: ex=ex+.13*np.cos(np.arcsin(u)*estrias)
        s.luz(m,u,-dw*suave*np.ones_like(u),np.sqrt(1-u*u)+.08,pal,extra=ex,**kw); return m
    def bola(s,cx,cy,R,pal,ry=None,esp=.9,**kw):
        ry=ry or R; u,v=(s.X-cx)/R,(s.Y-cy)/ry; d=u*u+v*v; m=d<=1; s.luz(m,u,v,np.sqrt(np.clip(1-d,0,1))+.05,pal,esp=esp,**kw); return m
    def mul(s,m,f): f=np.asarray(f,float); f=f[...,None] if f.ndim==2 else f; q=s.C*f; s.C[m]=np.clip(q,0,255)[m]
    def suma(s,m,col,a): a=np.asarray(a,float)*np.ones((s.H,s.W)); q=s.C+(hx(col)-s.C*.35)*a[...,None]; s.C[m]=np.clip(q,0,255)[m]
    def tinta(s,m,col): s.C[m]=hx(col) if isinstance(col,str) else col; s.A[m]=255
    def px(s,x,y,col): 
        if 0<=x<s.W and 0<=y<s.H: s.C[int(y),int(x)]=hx(col); s.A[int(y),int(x)]=255
    def contorno(s,a=.55,b=.80):                                  # filo oscuro abajo y a la derecha, suave arriba
        o=s.A>200; q=np.pad(o,1); ab=~q[2:,1:-1]; de=~q[1:-1,2:]; ar=~q[:-2,1:-1]; iz=~q[1:-1,:-2]; s.mul(o&(ab|de),np.full((s.H,s.W),a)); s.mul(o&(ar|iz)&~(ab|de),np.full((s.H,s.W),b))
    def sombra(s,cx,cy,rx,ry,al=140,p=.7):
        d=((s.X-cx)/rx)**2+((s.Y-cy)/ry)**2; m=(d<1)&(s.A<250); a=al*np.clip(1-d,0,1)**p; q=m&(a>s.A); s.C[q]=(24,18,30); s.A[q]=a[q]
    def txt(s,t,x,y,k,som=None,F=L5):
        f=Fa(s.W,s.H); f.txt(t,x,y,k,som,F); q=np.array(f.im); m=q[...,3]>0; s.C[m]=q[...,:3][m]; s.A[m]=255
    def pega(s,o,x,y):
        x,y=int(x),int(y); a0,b0=max(0,x),max(0,y); a1,b1=min(s.W,x+o.W),min(s.H,y+o.H); O=(slice(b0-y,b1-y),slice(a0-x,a1-x)); D=(slice(b0,b1),slice(a0,a1))
        a=o.A[O][...,None]/255; q=s.A[D][...,None]/255; z=a+q*(1-a); s.C[D]=np.where(z>0,(o.C[O]*a+s.C[D]*q*(1-a))/np.maximum(z,1e-6),0); s.A[D]=z[...,0]*255
    def im(s): return Image.fromarray(np.dstack([np.clip(s.C,0,255),np.clip(s.A,0,255)]).round().astype('uint8'))
def paleta(pal,t):
    P=np.array([hx(q) for q in pal]); T=np.clip(t,0,.9999)*(len(P)-1); i=T.astype(int); f=(T-i)[...,None]; return P[i]*(1-f)+P[i+1]*f
def ruido(W,H,cx,cy,g):                                            # ruido suave entre -1 y 1
    a=g.uniform(-1,1,(int(H/cy)+4,int(W/cx)+4)).astype('float32'); im=Image.fromarray(a).resize((int(a.shape[1]*cx),int(a.shape[0]*cy)),Image.BICUBIC); return np.array(im)[int(cy):int(cy)+H,int(cx):int(cx)+W]*1.3
def veta(W,H,g,vert=0,e=1.0):                                      # veta de madera: anillos torcidos y fibra larga
    if vert: return veta(H,W,g,0,e).T
    Y,X=np.mgrid[0:H,0:W]; w=ruido(W,H,60*e,9*e,g)*5*e+ruido(W,H,24*e,5*e,g)*1.6*e; a=np.sin((Y+w)*2*math.pi/(7.5*e)); return .5*a*np.abs(a)+.42*ruido(W,H,17*e,1.6,g)+.22*ruido(W,H,6,1.1,g)
def caja(X,Y,cx,cy,hw,hh,r):                                       # distancia a rectangulo de esquina redonda (negativa adentro)
    a,b=np.abs(X-cx)-hw+r,np.abs(Y-cy)-hh+r; return np.hypot(np.maximum(a,0),np.maximum(b,0))+np.minimum(np.maximum(a,b),0)-r
def seg(X,Y,x0,y0,x1,y1): dx,dy=x1-x0,y1-y0; L=math.hypot(dx,dy); t=((X-x0)*dx+(Y-y0)*dy)/L; return t/L,((X-x0)*-dy+(Y-y0)*dx)/L,L
def perfil(e,*p): return np.interp(e,[q[0] for q in p],[q[1] for q in p])
KB=['f8c820','2458d0','e02c30','7a34b4','f47c20','149458','9a2030','26262e']
def pal_de(h): k=hx(h); f=lambda v:'%02x%02x%02x'%tuple(int(np.clip(q,0,255)) for q in v); return [f(k+(255-k)*.72),f(k+(255-k)*.32),f(k),f(k*.80),f(k*.58),f(k*.38),f(k*.22)]
def bolita(L,cx,cy,n,R=2.75,giro=0,num=1):                         # bola con volumen, franja y brillo, promediada desde 8x
    e=8; r=int(R+2); g=2*r+1; x0,y0=int(round(cx))-r,int(round(cy))-r; q=(np.arange(g*e)+.5)/e; U,V=np.meshgrid((q+x0-.5-cx)/R,(q+y0-.5-cy)/R); d=U*U+V*V; m=d<=1; z=np.sqrt(np.clip(1-d,0,1))
    lam=np.clip(U*LUZ[0]+V*LUZ[1]+z*LUZ[2],0,1); P=paleta(pal_de(KB[(n-1)%8]) if n else MARF,.78-.72*lam); a=U*math.cos(giro)+V*math.sin(giro); b=-U*math.sin(giro)+V*math.cos(giro)
    if n>8: q=np.abs(b)>.50; P[q]=paleta(MARF,.72-.68*lam)[q]
    if n and num: q=((a-.12)**2+(b-.05)**2<.13); P[q]=paleta(MARF,.6-.6*lam)[q]
    reb=np.clip((V*.7+U*.4)-.45,0,1)*(1-z); P+=reb[...,None]*np.array([50,130,90.]); sp=np.clip(U*MED[0]+V*MED[1]+z*MED[2],0,1)**46; P=P*(1-sp[...,None])+255*sp[...,None]
    A=m.reshape(g,e,g,e).mean((1,3)); S=(P*m[...,None]).reshape(g,e,g,e,3).mean((1,3))/np.maximum(A,.01)[...,None]
    for j in range(g):
        for i in range(g):
            X,Y=x0+i,y0+j
            if A[j,i]>.45 and 0<=X<L.W and 0<=Y<L.H: L.C[Y,X]=S[j,i]; L.A[Y,X]=255
def taco(L,x0,y0,x1,y1,cul,g0=1.9,g1=.9,som=2.5):                   # taco: de la culata a la punta
    if som: t,d,_=seg(L.X,L.Y,x0+1,y0+som,x1+1,y1+som); L.mul((t>0)&(t<1)&(np.abs(d)<1.6)&(L.A>200),np.full((L.H,L.W),.62))
    t,d,N=seg(L.X,L.Y,x0,y0,x1,y1); w=g0+(g1-g0)*t; m=(t>=0)&(t<=1)&(np.abs(d)<=w); lad=d/w*(1 if x1>=x0 else -1); e=.40+.34*lad
    if x1==x0: e=.40-.34*d/w
    for a,b,p in((0,.03,NEGR),(.03,.30,cul),(.30,.325,LATO),(.325,.965,ROB),(.965,.985,MARF),(.985,1.01,AZUL)): L.plano(m&(t>=a)&(t<b),p,t=0,extra=e+(.10*np.sin(t*60) if p is cul else 0)-(.12 if p is ROB else 0))
    q=m&(t>.12)&(t<.27)&(np.abs(((t-.12)*20)%1-.5)<.16); L.plano(q,MARF,t=0,extra=e)
