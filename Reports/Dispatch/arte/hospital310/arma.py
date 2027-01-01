# Arma el hospital nuevo con las dos vistas dibujadas: acorta los pabellones de atras, une las mitades,
# escribe los letreros y genera las variantes horarias. No toca el arte anterior.
import sys, os
import numpy as np
from PIL import Image, ImageFilter
def dil(m): return np.array(Image.fromarray((m*255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)))>0
H='Reports/Dispatch/hospital310/'; SAL=sys.argv[1] if len(sys.argv)>1 else 'Reports/Dispatch/arte/hospital310/'
K=150; ESC=.35; PIE=738
def carga(n):
    a=np.array(Image.open(H+n).convert('RGB')).astype(int)
    m=(np.minimum(a[...,0],a[...,2])-a[...,1])
    mag=m>150
    for _ in range(6): mag=dil(mag)&(m>45)
    mag=dil(mag)
    return np.dstack([a,np.where(mag,0,255)]).astype(np.uint8)
E=carga('hospital_este_final_1798809555205.jpg'); W=carga('hospital_oeste_1798809653798.jpg')
E=E[:PIE]; W=W[:PIE]
def quita(col,a,b):                                   # borra filas a..b y baja lo de arriba
    o=col.copy(); o[:b]=0; o[b-a:b]=col[:a]; return o
def baja(col,k,tope):                                 # baja lo de atras; queda tapado por el techo delantero
    o=col.copy(); o[:tope]=0; o[k:tope]=col[:tope-k]; return o
def limpia(im,a,b,c):                                  # quita las bancas del paso: van aparte, sobre la explanada
    im[692:726,a:b]=im[692:726,c:c+b-a]
limpia(E,98,178,520); limpia(E,282,362,600); limpia(W,212,294,560); limpia(W,1158,1242,1060)
tanque=W[128:262,774:876].copy()
W[:300,602:880]=E[:300,602:880]
w=W.copy(); e=E.copy()
for a,b in((172,458),(600,884)): e[:,a:b]=quita(E[:,a:b],80,80+K); w[:,a:b]=quita(W[:,a:b],80,80+K)
w[:,1026:1304]=quita(W[:,1026:1304],80,80+K)
w[:238,:172]=0
for im,src,t in((e,E,337),(w,W,301)):
    im[:,458:600]=baja(src[:,458:600],K,t); im[:,884:1026]=baja(src[:,884:1026],K,t)
e[:,:172]=baja(E[:,:172],K,337)
w[:,1304:]=baja(W[:,1304:],K,337)
e[:,1026:]=quita(E[:,1026:],180,180+K)
e[:337,1026:1034]=baja(E[:337,1026:1034],K,337)
# el techo bajo de la conexion sigue delante de los pabellones
w[301:337,884:1026]=W[301:337,884:1026]
h,q=tanque.shape[:2]; c=tanque[...,:3].astype(int); gr=((c[...,0]-c[...,2])<20)|(c.mean(-1)<95)
for _ in range(3): gr=dil(gr)
for _ in range(3): gr=~dil(~gr)
gr[:4]=gr[-8:]=False; gr[:,:3]=gr[:,-22:]=False; tanque[...,3]=np.where(gr,255,0)
r=np.array(Image.fromarray(tanque).resize((int(q*.8),int(h*.8)),Image.LANCZOS)); z=w[172:172+r.shape[0],640:640+r.shape[1]]; mk=r[...,3]>128; z[mk]=r[mk]; z[mk,3]=255
izq=w[:,18:]; der=e[:,62:]
base=np.hstack([izq,der]); base=base[22+K-12:]
ox=izq.shape[1]-62; oy=22+K-12
im=Image.fromarray(base)
# premultiplicar para que el borde no quede morado
f=np.array(im).astype(float); al=f[...,3:]/255; f[...,:3]*=al
tw,th=round(im.width*ESC),round(im.height*ESC)
ch=[np.array(Image.fromarray(f[...,i].astype(np.float32)).resize((tw,th),Image.LANCZOS)) for i in range(4)]
A=ch[3]; rgb=np.dstack([c/np.maximum(A/255,.02) for c in ch[:3]]).clip(0,255).astype(np.uint8)
im=Image.fromarray(rgb).filter(ImageFilter.UnsharpMask(1,70,2)).quantize(220,Image.MEDIANCUT,dither=0).convert('RGB')
im=np.dstack([np.array(im),np.where(A>128,255,0)]).astype(np.uint8)
def P(x,y,lado): return int(round((x-18 if lado=='w' else x+ox)*ESC)),int(round((y-oy)*ESC))
F={'A':'0110 1001 1111 1001 1001','C':'0111 1000 1000 1000 0111','E':'1111 1000 1110 1000 1111','G':'0111 1000 1011 1001 0111',
'H':'1001 1001 1111 1001 1001','I':'111 010 010 010 111','L':'1000 1000 1000 1000 1111','N':'1001 1101 1011 1001 1001','O':'0110 1001 1001 1001 0110',
'P':'1110 1001 1110 1000 1000','R':'1110 1001 1110 1010 1001','S':'0111 1000 0110 0001 1110','T':'111 010 010 010 010','U':'1001 1001 1001 1001 0110'}
def texto(im,t,cx,y,c,s=None):
    gl=[F[k].split() for k in t]; an=sum(len(g[0])+1 for g in gl)-1; x=cx-an//2
    for g in gl:
        for j,l in enumerate(g):
            for i,b in enumerate(l):
                if b=='1':
                    if s is not None: im[y+j+1,x+i]=(*s,255)
        for j,l in enumerate(g):
            for i,b in enumerate(l):
                if b=='1': im[y+j,x+i]=(*c,255)
        x+=len(g[0])+1
def letrero(im):                                      # cartel de dos tablones, mas grande que el dibujado para que se lea
    x0,y1=P(684,668,'e'); y0=y1-31; w=51
    lawn=im[y1-1,x0+2].copy()
    for x in(x0+4,x0+w-7):
        for i,c in enumerate(((118,72,40),(92,54,30),(60,34,20))): im[y0-1:y1,x+i]=(*c,255)
    rng=np.random.RandomState(4)
    for a,b in((y0,y0+9),(y0+11,y0+25)):
        for y in range(a,b):
            t=(y-a)/(b-a-1)
            for x in range(x0,x0+w):
                v=np.array((126,76,42))*(1-.25*t)+np.array((8,5,3))*np.sin(x*.35+y*1.9)+rng.randint(-4,5)
                if y==a: v=np.array((170,112,66))
                if y==b-1 or x==x0+w-1: v=np.array((62,34,20))
                if x==x0: v=np.array((150,96,54))
                im[y,x]=(*v.clip(0,255).astype(int),255)
        for x in(x0+2,x0+w-4): im[a+(b-a)//2,x]=(214,196,160,255)
    cr=(250,236,196); so=(50,26,14)
    texto(im,'HOSPITAL',x0+w//2,y0+2,cr,so); texto(im,'SANTA',x0+w//2,y0+12,cr,so); texto(im,'PACIENCIA',x0+w//2,y0+19,cr,so)
letrero(im)
cx,cy=P(527,404,'w'); im[cy:cy+8,cx-24:cx+24,:3]=(240,238,232); im[cy+8,cx-24:cx+24,:3]=(176,170,164)
texto(im,'URGENCIA',cx,cy+2,(190,34,40))
foco=np.zeros(im.shape[:2],bool); foco[cy:cy+9,cx-24:cx+24]=True; lx,ly=P(684,668,'e'); foco[ly-31:ly-6,lx:lx+51]=True
# vidrios: solo dentro de las ventanas y puertas
V=[('e',x,473,x+72,488) for x in(85,169,253,337,692,776,860)]+[('e',948,473,1024,488)]+[('e',x,506,x+72,560) for x in(85,169,253,337,692,776)]+\
  [('e',860,505,934,525),('e',444,514,656,598),('e',976,520,1022,588),('e',1088,536,1160,590),('e',1172,536,1244,590)]+\
  [('w',x,473,x+72,488) for x in(915,999,1083,1167,1261)]+[('w',x,506,x+72,558) for x in(915,999,1083,1167,1261)]+\
  [('w',354,415,426,468),('w',638,415,710,434),('w',772,415,844,434),('w',464,432,592,513)]
g=np.zeros(im.shape[:2],bool)
for l,a,b,c,d in V:
    x0,y0=P(a,b,l); x1,y1=P(c,d,l); g[y0:y1+1,x0:x1+1]=True
c=im[...,:3].astype(int); g&=(c[...,2]-c[...,0]>4)|((c.max(-1)-c.min(-1)<45)&(c.mean(-1)>70)&(c.mean(-1)<225)&(c[...,2]>=c[...,0]-28))
g&=c.mean(-1)>52
brn=np.ones(g.shape); az=np.random.RandomState(9)
for l,a,b,c2,d in V:
    x0,y0=P(a,b,l); x1,y1=P(c2,d,l); brn[y0:y1+1,x0:x1+1]=az.choice([.5,.72,.86,.95]) if d-b<80 else .92
def luz(c,m,s=1.0): return (c*np.array(m)*s)
def var(t):
    c=im[...,:3].astype(float); y=np.linspace(0,1,c.shape[0])[:,None,None]; L=c.mean(-1,keepdims=True)
    if t=='_dawn': o=c*np.array((.93,.92,1.03))*.97+np.array((12,6,2))*(L/255)
    elif t=='_sunset': o=c*np.array((1.05,.95,.84))*.95+np.array((12,4,0))
    else:
        o=(c*.55+L*.45)*np.array((.38,.44,.62))+np.array((4,7,16))*(1-y*.5)
        if t!='_night_unlit':
            prom=np.array(Image.fromarray(L[...,0].astype(np.uint8)).filter(ImageFilter.BoxBlur(2))).astype(float)[...,None]
            cal=np.array((255,204,128))*brn[...,None]*(.92-(L-prom)*.012).clip(.45,1.06)
            o=np.where(g[...,None],cal,o)
            hal=(np.array(Image.fromarray((g*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5)))/255.)[...,None]
            o=np.where(g[...,None],o,o+np.array((62,40,12))*hal)
        else: o=np.where(g[...,None],o*.82+np.array((2,5,12)),o)
    if t in('_night','_night_lit'):                    # el foco del cartel y el letrero de urgencia quedan prendidos
        o[foco]=(c*np.array((.95,.84,.66)))[foco]
    return np.dstack([o.clip(0,255).astype(np.uint8),im[...,3]])
corte=int(round(izq.shape[1]*ESC))
res={}
for t in('','_dawn','_sunset','_night','_night_lit','_night_unlit'):
    a=im if t=='' else var(t); res[t]=a
    Image.fromarray(a[:,:corte]).save(SAL+'facade_hospital_paciencia_oeste%s.png'%t)
    Image.fromarray(a[:,corte:]).save(SAL+'facade_hospital_paciencia_este%s.png'%t)
fo=Image.new('RGBA',(im.shape[1],im.shape[0]*3+20),(120,124,130,255))
for i,t in enumerate(('','_sunset','_night_lit')):
    z=Image.fromarray(res[t]); fo.paste(z,(0,i*(im.shape[0]+10)),z)
fo.resize((fo.width*2,fo.height*2),0).save('Reports/Dispatch/arte/hospital310/_vista.png')
print(im.shape,corte,'tiles',im.shape[1]/16,im.shape[0]/16,'puerta este',P(550,600,'e'),'urg',P(528,513,'w'),'colores',len(np.unique(im.reshape(-1,4),axis=0)))
