# Motor de relieve para las piezas nuevas de los minijuegos: se dibuja en medidas del juego (1 = 1 pixel) pero a 4x,
# con alturas talladas, luz de arriba a la izquierda y materiales; al final se reduce con borde nitido.
import sys, os, math
for _p in ('Reports/Dispatch/arte/fachadas','Reports/Dispatch/arte/interiores','Reports/Dispatch/arte/minijuegos_v2/casino'):
    if _p not in sys.path: sys.path.insert(0,_p)
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
AQUI='Reports/Dispatch/arte/minijuegos_v2/casino/'; SAL=AQUI+'salida/'; INT='Assets/_Projet/Resources/Interiores/'; RES='Assets/_Projet/Resources/'
SS=4
# paletas de claro a oscuro
ORO=['fffce0','ffe88c','f6c044','cc8a22','8c5212','4c280a','241004']; NOG=['d8a070','b06c3c','854a26','5e3018','3e1c0e','240e08','120604']; CAO=['e08a5c','b4502c','862f1a','5e1c12','3c100c','220806']
ROJ=['ffb4a8','f0484c','cc1f34','98122a','640a20','360514','1a020a']; CRO=['ffffff','e8f0f6','b4c4d0','74889a','3e4c5c','1c2430','0c1018']; ONX=['c8a8e0','6a4a8c','3a2458','221238','140822','080310']
MAR=['ffffff','f6eef0','dcd0da','b0a2b4','7c6e86','4c4258']; VIO=['f0d8ff','c08cf4','8a4cd8','5c28a4','38146c','1c0838']; CEL=['e0ffff','7ae8fa','28b0e0','1470ac','0c4270','061f3c']; NAJ=['fff0c0','ffc060','f48a24','bc5410','74300a','3a1604']
MAG=['ffe4f4','ff90d0','ec3ea0','a81c74','660e4a','330626']; LIM=['eaffc8','a0f880','3ccc58','1c8a3c','0c5024','052a12']; TER=['ffc0b8','f8586c','dc2440','a0142e','600a20','300410']; ESM=['b8ffd0','4cd894','1c9c68','0e6a4a','084230','04241a']
CREMA=['fffdf4','fdf4dc','f4e4be','e0c894','bc9c64','866a3e']; PAPEL=['fffef8','fdf6e4','f6ebd0','ead8b4','d0b888']; NEG=['8a90a0','4c5262','2c303e','1a1c28','0e0f18','050508']; GOM=['6c7280','3c404c','22252e','121318']
def rgb(h): return np.array([int(h[i:i+2],16) for i in(0,2,4)],float)/255
def ramp(ks,t):
    K=np.stack([rgb(k) if isinstance(k,str) else np.asarray(k,float) for k in ks]); t=np.clip(np.asarray(t,float),0,.99999)*(len(K)-1); i=t.astype(int); q=(t-i)[...,None]; return K[i]*(1-q)+K[i+1]*q
def suave(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
_T=np.random.RandomState(11).rand(256,256)
def ruido(x,y,s=0):                                              # ruido suave por tabla
    i,j=np.floor(x).astype(int),np.floor(y).astype(int); u,v=x-i,y-j; u=u*u*(3-2*u); v=v*v*(3-2*v); i=i+s*37; j=j+s*91; h=lambda a,b:_T[b&255,a&255]
    return (h(i,j)*(1-u)+h(i+1,j)*u)*(1-v)+(h(i,j+1)*(1-u)+h(i+1,j+1)*u)*v
def fbm(x,y,s=0,n=3): return sum(ruido(x*2**k,y*2**k,s+k)*.5**k for k in range(n))/sum(.5**k for k in range(n))
def veta(x,y,s=0,horiz=1):                                       # madera: vetas largas con nudos
    if not horiz: x,y=y,x
    d=6*fbm(x/42,y/9,s,3)+y/3.4; return .5+.5*np.sin(d*2.4+3*fbm(x/60,y/14,s+5)) *(.5+.5*ruido(x/16,y/1.1,s+9))
class L:
    def __init__(s,W,H,ss=SS):
        s.W,s.H,s.ss=W,H,ss; s.C=np.zeros((H*ss,W*ss,3)); s.A=np.zeros((H*ss,W*ss)); s.X,s.Y=np.meshgrid((np.arange(W*ss)+.5)/ss,(np.arange(H*ss)+.5)/ss)
    def pinta(s,m,k,a=1.):                                       # m = zona (bool o 0..1), k = color hex, matriz de color
        k=rgb(k) if isinstance(k,str) else k; a=np.asarray(m,float)*a; q=a[...,None]; s.C[...]=s.C*(1-q)+k*q; s.A[...]=np.maximum(s.A,np.where(a>.5,1.,s.A))
    def som(s,m,f): s.C[...]=s.C*(1-(np.asarray(m,float)*(1-f))[...,None])
    def luz(s,m,k,a): q=(np.asarray(m,float)*a*(s.A>0))[...,None]; s.C[...]=1-(1-s.C)*(1-rgb(k)*q)
    def vent(s,cx,cy,rx,ry):                                     # ventana chica del lienzo: pinta en el mismo dibujo, pero rapido
        q=s.ss; a,b=max(0,int((cx-rx-1)*q)),max(0,int((cx+rx+1)*q)+1); c0,d0=max(0,int((cy-ry-1)*q)),max(0,int((cy+ry+1)*q)+1); v=object.__new__(L); v.ss=q; v.W,v.H=s.W,s.H; S=np.s_[c0:d0,a:b]; v.C,v.A,v.X,v.Y=s.C[S],s.A[S],s.X[S],s.Y[S]; return v
    def brillo(s,cx,cy,rx,ry,k,a): v=s.vent(cx,cy,rx,ry); d=((v.X-cx)/rx)**2+((v.Y-cy)/ry)**2; v.luz(np.clip(1-d,0,1)**1.6,k,a)
    def grad(s,h): gy,gx=np.gradient(h); return gx*s.ss,gy*s.ss
    def relieve(s,m,ks,h,base=.42,fza=.30,lx=.55,ly=.80,esp=.35,extra=0.):   # h = altura en pixeles
        yy,xx=np.where(m) if m.size>2e5 else ((),())
        if m.size>2e5:
            if not len(yy): return
            S=np.s_[max(0,yy.min()-2):yy.max()+3,max(0,xx.min()-2):xx.max()+3]; c1=lambda z:z[S] if isinstance(z,np.ndarray) and z.shape==s.A.shape else z
            if s.A[S].size<s.A.size*.9: v=object.__new__(L); v.ss=s.ss; v.W,v.H=s.W,s.H; v.C,v.A,v.X,v.Y=s.C[S],s.A[S],s.X[S],s.Y[S]; return v.relieve(m[S],ks,c1(h),c1(base),fza,lx,ly,esp,c1(extra))
        gx,gy=s.grad(h); d=(gx*lx+gy*ly); n=1/np.sqrt(1+gx*gx+gy*gy); e=np.clip(d*n*1.15,0,1)**7
        t=base-fza*1.5*d*n+.10*(1-n)+extra; k=ramp(ks,t); k=k*(1-(e*esp)[...,None])+(e*esp)[...,None]; s.pinta(m,k)
    def reduce(s,cont=.0,nit=70):
        q=s.ss; w,h=s.W,s.H; a=s.A.reshape(h,q,w,q).mean((1,3)); cc=(s.C*s.A[...,None]).reshape(h,q,w,q,3).mean((1,3))/np.maximum(a,1e-6)[...,None]
        i=Image.fromarray((np.clip(cc,0,1)*255).round().astype('uint8')); 
        if nit:                                                  # realce suave; se rellena afuera con el color vecino para que no salga halo
            z=np.array(i).astype(float); on=a>=.5; zz=z.copy(); 
            for _ in range(2):
                p=np.pad(zz,((1,1),(1,1),(0,0)),'edge'); o=np.pad(on.astype(float),1); num=sum(p[1+dy:h+1+dy,1+dx:w+1+dx]*o[1+dy:h+1+dy,1+dx:w+1+dx,None] for dx in(-1,0,1) for dy in(-1,0,1)); den=sum(o[1+dy:h+1+dy,1+dx:w+1+dx] for dx in(-1,0,1) for dy in(-1,0,1)); nu=(~on)&(den>0); zz[nu]=(num/np.maximum(den,1)[...,None])[nu]; on=on|nu
            i=Image.fromarray(np.clip(zz,0,255).astype('uint8')).filter(ImageFilter.UnsharpMask(1.0,nit,0))
        z=np.array(i).astype(float); on=a>=.5
        if cont:                                                 # canto oscuro del propio color, abajo y a la derecha
            p=np.pad(on,1); bd=on&~(p[2:,1:-1]&p[1:-1,2:]); z[bd]*=1-cont; bl=on&~bd&~(p[:-2,1:-1]&p[1:-1,:-2]); z[bl]=z[bl]*.8+51*.8
        out=np.zeros((h,w,4),'uint8'); out[...,:3]=np.where(on[...,None],np.clip(z,0,255),0); out[...,3]=on*255; return Image.fromarray(out,'RGBA').copy()
# ---- formas: distancias con signo (negativo adentro)
def caja(X,Y,x0,y0,x1,y1,rr=0): qx=np.abs(X-(x0+x1)/2)-(x1-x0)/2+rr; qy=np.abs(Y-(y0+y1)/2)-(y1-y0)/2+rr; return np.hypot(np.maximum(qx,0),np.maximum(qy,0))+np.minimum(np.maximum(qx,qy),0)-rr
def elip(X,Y,cx,cy,rx,ry): k=np.hypot((X-cx)/rx,(Y-cy)/ry); return (k-1)*min(rx,ry)
def ola(X,Y,x0,y0,x1,y1,am,n=2,p=2.6):                            # cartela: lados curvos y puntas suaves, nunca rectangulo
    cx,cy,a,b=(x0+x1)/2,(y0+y1)/2,(x1-x0)/2,(y1-y0)/2; u,v=(X-cx)/a,(Y-cy)/b; k=(np.abs(u)**p*1.+np.abs(v)**p)**(1/p); return (k-1+am*np.cos(np.arctan2(v,u)*2*n))*min(a,b)
def domo(d,g):                                                   # moldura redonda de ancho g a partir del borde (d<0 adentro)
    q=np.clip(-d/g,0,1); return g*np.sqrt(np.clip(1-(1-q)**2,0,1))
def filete(d,c,g,alto=None): q=np.clip(1-(np.abs(d-c)/g)**2,0,1); return (alto or g)*np.sqrt(q)
def curva(P,n=40):                                               # curva suave por puntos (Catmull)
    P=[P[0],*P,P[-1]]; o=[]
    for i in range(1,len(P)-2):
        for k in range(n):
            t=k/n; o.append([.5*(2*P[i][j]+(P[i+1][j]-P[i-1][j])*t+(2*P[i-1][j]-5*P[i][j]+4*P[i+1][j]-P[i+2][j])*t*t+(3*P[i][j]-P[i-1][j]-3*P[i+1][j]+P[i+2][j])*t**3) for j in(0,1)])
    o.append(list(P[-1])); return o
def espiral(cx,cy,R0,a0,vueltas,s=1,n=70,fin=.12): return [(cx+R0*(1-(1-fin)*i/n)*math.cos(a0+s*vueltas*2*math.pi*i/n),cy+R0*(1-(1-fin)*i/n)*math.sin(a0+s*vueltas*2*math.pi*i/n)) for i in range(n+1)]
def trazo(l,H,pts,g0,g1=None,alto=1.0,lomo=0):                    # agrega a H un trazo redondo que se afina; lomo = bombeo al medio
    g1=g0 if g1 is None else g1; n=len(pts)
    for i,(x,y) in enumerate(pts):
        t=i/max(1,n-1); g=g0+(g1-g0)*t+lomo*math.sin(math.pi*t); g=max(.35,g); a,b=max(0,int((x-g-.5)*l.ss)),int((x+g+1.5)*l.ss); c0,d0=max(0,int((y-g-.5)*l.ss)),int((y+g+1.5)*l.ss)
        if b<=0 or d0<=0: continue
        S=np.s_[c0:d0,a:b]; q=1-((l.X[S]-x)**2+(l.Y[S]-y)**2)/(g*g); H[S]=np.maximum(H[S],alto*g*np.sqrt(np.clip(q,0,1)))
    return H
def acanto(l,H,x,y,a,L,W,n=5,alto=1.0,rizo=0.):                    # hoja de acanto tallada: nervio y lobulos; rizo la enrosca
    N=[]; th=a; px,py=x,y; m=24
    for i in range(m+1): N.append((px,py,th)); px+=math.cos(th)*L/m; py+=math.sin(th)*L/m; th+=rizo/m*(1+i/m)
    for q in range(n):
        t=.10+.74*q/(n-1); xx,yy,t2=N[int(t*m)]; w=W*math.sin(math.pi*min(1,.22+t*.72))
        for s in(-1,1): e=t2+s*(1.05-.45*t); p=curva([(xx,yy),(xx+math.cos(e)*w*.6,yy+math.sin(e)*w*.6),(xx+math.cos(e-s*.7)*w*1.05,yy+math.sin(e-s*.7)*w*1.05)],7); trazo(l,H,p,W*.24,W*.12,alto)
    trazo(l,H,[(a_,b_) for a_,b_,_ in N],W*.22,W*.08,alto*1.45); return H
# ---- torneado: solido de revolucion visto un poco desde arriba
def torno(l,cx,perfil,ks,inc=.34,fn=None,met=1,tope=None,luzx=-.62,gajos=0,fza=1.):  # perfil = [(y,radio)...] de arriba a abajo; fn(ang,y)->suma al tono
    Yp=[p[0] for p in perfil]; Rp=[p[1] for p in perfil]; ys=np.arange(Yp[0],Yp[-1]+1e-6,1/l.ss)[::-1]
    for y in ys:
        R=float(np.interp(y,Yp,Rp)); dr=(float(np.interp(min(Yp[-1],y+.35),Yp,Rp))-float(np.interp(max(Yp[0],y-.35),Yp,Rp)))/.7
        a,b=max(0,int((cx-R-1)*l.ss)),int((cx+R+1)*l.ss)+1; c0,d0=max(0,int((y-R*inc-1)*l.ss)),int((y+R*inc+1)*l.ss)+1
        if R<=0.2 or b<=0: continue
        S=np.s_[c0:d0,a:b]; u=(l.X[S]-cx)/R; v=(l.Y[S]-y)/(R*inc); d=u*u+v*v; m=d<=1
        if gajos: an=np.arctan2(v,u); m=d<=(1-.07*(1-np.abs(np.cos(an*gajos))))**2
        up=dr/math.hypot(1,dr); lat=1/math.hypot(1,dr); nx=np.clip(u,-1,1)*lat; nz=np.sqrt(np.clip(1-u*u,0,1))*lat
        lum=nx*luzx+nz*.52+up*.62
        t=.60-.50*lum*fza
        if met: t=t+.17*np.sin(np.arccos(np.clip(u,-1,1))*3.1+.5)*lat-.42*np.clip(nx*-.78+nz*.40+up*.45,0,1)**10
        if gajos: t=t+.16*(1-np.abs(np.cos(np.arctan2(v,u)*gajos)))
        if fn is not None: t=t+fn(np.arctan2(np.abs(v),u),y)
        k=ramp(ks,t); C,A=l.C[S],l.A[S]; C[m]=k[m]; A[m]=1
    if 0:                                                     # cara de arriba
        y,R=Yp[0],Rp[0]; u=(l.X-cx)/R; v=(l.Y-y)/(R*inc); m=u*u+v*v<=1; l.pinta(m,tope(u,v))
def bolita(l,cx,cy,R,ks,a=.20,esp=.8):
    l=l.vent(cx,cy,R,R); u=(l.X-cx)/R; v=(l.Y-cy)/R; d=u*u+v*v; m=d<=1; n=np.sqrt(np.clip(1-d,0,1)); lu=-.52*u-.62*v+.58*n; t=.62-.52*lu+a*0; k=ramp(ks,t+.10*(d>.86)*(u+v<0)*-1); e=(np.clip(lu,0,1)**14*esp)[...,None]; l.pinta(m,k*(1-e)+e)
def foquito(l,cx,cy,k,R=1.25):
    l.brillo(cx,cy,R*3.6,R*3.6,k,.55); l=l.vent(cx,cy,R+1,R+1); d=np.hypot(l.X-cx,l.Y-cy); l.pinta(d<R+.45,'3a1c08'); l.pinta(d<R,k); l.pinta(np.hypot(l.X-cx+.35,l.Y-cy+.35)<R*.55,'ffffff')
def pega(l,im,x,y,w,h,a=1.,ang=0):                                # pega un dibujo reducido (en medidas del juego)
    im=im.convert('RGBa'); q=l.ss; j=im.resize((max(1,round(w*q)),max(1,round(h*q))),Image.LANCZOS)
    if ang: j=j.rotate(ang,Image.BICUBIC,expand=True)
    z=np.array(j).astype(float)/255; X0,Y0=round(x*q),round(y*q); H_,W_=z.shape[:2]; a0,b0=max(0,X0),max(0,Y0); a1,b1=min(l.C.shape[1],X0+W_),min(l.C.shape[0],Y0+H_)
    if a1<=a0 or b1<=b0: return
    z=z[b0-Y0:b1-Y0,a0-X0:a1-X0]; al=z[...,3:]*a; C=l.C[b0:b1,a0:a1]; C[...]=C*(1-al)+z[...,:3]*a; A=l.A[b0:b1,a0:a1]; A[...]=np.maximum(A,(al[...,0]>.5))
_ic={}
def comida(n):                                                   # los dibujos del juego, solo de lectura, recortados
    if n not in _ic:
        import glob
        g=[p for d in('Resources','Art') for p in glob.glob(f'Assets/_Projet/{d}/**/{n}.png',recursive=True)]; i=Image.open(g[0]).convert('RGBA'); _ic[n]=i.crop(i.getchannel('A').point(lambda v:255*(v>40)).getbbox())
    return _ic[n]
def letra(l,t,cx,cy,alto,ks,som='1c0820',gr=1,ancho=None,fuente='C:/Windows/Fonts/ariblk.ttf',esp=0):
    q=l.ss; F=ImageFont.truetype(fuente,int(alto*q*1.36)); b=F.getbbox(t); w,h=b[2]-b[0],b[3]-b[1]; p=6*q; m=Image.new('L',(w+2*p,h+2*p),0); ImageDraw.Draw(m).text((p-b[0],p-b[1]),t,font=F,fill=255)
    if ancho: m=m.resize((round(ancho*q)+2*p,h+2*p),Image.LANCZOS)
    z=np.zeros(l.A.shape); X0,Y0=round(cx*q-m.width/2),round(cy*q-m.height/2); a=np.array(m)/255.; a0,b0=max(0,X0),max(0,Y0); a1,b1=min(z.shape[1],X0+m.width),min(z.shape[0],Y0+m.height); z[b0:b1,a0:a1]=a[b0-Y0:b1-Y0,a0-X0:a1-X0]
    if gr:
        g=int(gr*q); B=np.array(Image.fromarray((z*255).astype('uint8')).filter(ImageFilter.MaxFilter(2*g+1)))/255.; B2=np.roll(B,(int(.8*q),int(.5*q)),(0,1)); l.pinta(np.maximum(B,B2)>.5,som)
    t_=np.clip((l.Y-(cy-alto/2))/alto,0,1); l.pinta(z>.45,ramp(ks,t_)); return z>.45
def pixel(im,t,cx,y,ks,som=None,g=1,F='L5'):                      # letra de pixeles del proyecto, sobre la imagen ya reducida
    import piezas; f=piezas.Fa(400,20,1); FF=getattr(piezas,F); w=f.ancho(t,FF); f.txt(t,2,4,ks,som,FF); b=f.im.getbbox(); i=f.im.crop(b); i=i.resize((i.width*g,i.height*g),0); im.alpha_composite(i,(round(cx-i.width/2),y)); return i.width
def con_suelo(im,x0,x1,y,h=6,al=130):                            # sombra de contacto, igual a la de las piezas de hoy
    W,H=im.size; s=Image.new('RGBA',im.size,(0,0,0,0)); p=s.load(); m=(x0+x1)/2; w=(x1-x0)/2+3
    for x in range(W):
        for j in range(-h,h+1):
            d=((x-m)/w)**2+(j/h)**2
            if d<1 and 0<=y+j<H: p[x,y+j]=(18,10,26,int(al*(1-d)**.7))
    s.alpha_composite(im); return s
def cartela(X,Y,x0,y0,x1,y1,am=.16):                              # placa de cantos ondulados y orejas
    cx,cy,a,b=(x0+x1)/2,(y0+y1)/2,(x1-x0)/2,(y1-y0)/2; u=np.clip((X-cx)/a,-1.4,1.4); v=np.clip((Y-cy)/b,-1.4,1.4)
    return np.maximum(np.abs(Y-cy)-b*(1-am+am*np.cos(u*math.pi*2)),np.abs(X-cx)-a*(1-.055+.055*np.cos(v*math.pi*2.)-.09*np.abs(v)**5))
PESO='...o...\n..ooo..\n.oo.oo.\n..oo...\n...oo..\n.oo.oo.\n..ooo..\n...o...'
def dibu(im,m,x,y,k):                                            # dibujo de pixeles sobre la imagen reducida
    p=im.load(); [p.__setitem__((x+i,y+j),tuple(int(v*255) for v in rgb(k[ch]))+(255,)) for j,f in enumerate(m.split('\n')) for i,ch in enumerate(f) if ch in k]; return im
