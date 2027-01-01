# Arma las hojas del juego (512x2048, 4x16 celdas de 128) con los bloques de Codex. Uso: arma.py negro [blanco normal extra]
import sys,os,numpy as np
from PIL import Image
SUAVE=1 if os.environ.get("SUAVE","0")=="1" else 0
sys.path.insert(0,'Reports/Dispatch/arte'); import _nd as nd
def dil(m,n=1):
    for _ in range(n): p=np.pad(m,1); m=p[1:-1,1:-1]|p[:-2,1:-1]|p[2:,1:-1]|p[1:-1,:-2]|p[1:-1,2:]
    return m
def centro(L,i,m): ys,xs=np.where(L==i); return ys.mean(),xs.mean()
S=os.environ.get('BLOQUES','Reports/Dispatch/pelea_arte/codex/valentin/'); O='Reports/Dispatch/arte/valentin/hojas/'; import os; os.makedirs(O,exist_ok=True)
PIE,ALTO=122,104                                                   # misma linea de piso y altura que el resto del elenco
def figuras(p):
    a=np.array(Image.open(p).convert('RGB')).astype(int); H,W,_=a.shape; r,g,b=a[...,0],a[...,1],a[...,2]
    mag=np.minimum(r,b)-g; fondo=(mag>90)&(abs(r-b)<90); m=~fondo; m=dil(~dil(~m))&m
    L,n=nd.label(dil(m,2)); L=L*m; ar=np.bincount(L.ravel(),minlength=n+1)[1:]
    gran=[i for i in range(n) if ar[i]>W*H/16*.03]; cel={}
    for i in gran: cy,cx=centro(L,i+1,m); cel.setdefault((min(3,int(cy/H*4)),min(3,int(cx/W*4))),[]).append(i+1)
    for i in range(n):                                             # detalles sueltos (cuchara, plato) van con la figura mas cercana
        if i not in gran and ar[i]>12: cy,cx=centro(L,i+1,m); q=(min(3,int(cy/H*4)),min(3,int(cx/W*4))); q in cel and cel[q].append(i+1)
    # quita el borde rosado
    A=np.dstack([a,np.where(m,255,0)]).astype(np.uint8); borde=m&dil(~m,2)&(mag>18); A[borde,0]=np.minimum(A[borde,0],a[borde,1]+18); A[borde,2]=np.minimum(A[borde,2],a[borde,1]+18)
    return A,L,cel
def arma(r):
    hoja=Image.new('RGBA',(512,2048),(0,0,0,0)); avisos=[]
    K=None
    for b in range(4):
        A,L,cel=figuras(f'{S}{r}_{b+1}.png'); H,W=L.shape
        if len(cel)!=16: avisos.append(f'bloque {b+1}: {len(cel)} figuras')
        caja={}
        for q,ids in cel.items(): ys,xs=np.where(np.isin(L,ids)); caja[q]=(xs.min(),ys.min(),xs.max()+1,ys.max()+1,ids)
        if r!='extra': ref=[caja[q][3]-caja[q][1] for q in caja if q[0]==0]       # la fila 1 siempre esta de pie
        else: ref=[caja[(f,0)][3]-caja[(f,0)][1] for f in range(4) if (f,0) in caja] if b in(0,3) else None
        k=ALTO/np.median(ref) if ref else K; K=K or k
        if b==0: K=k
        for (f,col),(x0,y0,x1,y1,ids) in caja.items():
            pie=max(caja[(f,c)][3] for c in range(4) if (f,c) in caja and c!=2) if r=='extra' and b==1 else (max(caja[(f,c)][3] for c in range(4) if (f,c) in caja) if b==3 and f==3 and r!='extra' and col==2 else y1)
            z=A[y0:y1,x0:x1].copy(); z[~np.isin(L[y0:y1,x0:x1],ids),3]=0; i=Image.fromarray(z).convert('RGBa'); w,h=max(1,round((x1-x0)*k)),max(1,round((y1-y0)*k)); i=i.resize((w,h),Image.LANCZOS).convert('RGBA')
            q=np.array(i); q[...,3]=np.where(q[...,3]>118,255,0) if not SUAVE else np.where(q[...,3]<14,0,q[...,3]); i=Image.fromarray(q)
            m=q[...,3]>0; cab=m[:max(1,int(min(h,ALTO)*.38))]; xs=np.where(cab)[1]; cx=int(round((xs.min()+xs.max())/2)) if len(xs) else w//2      # centra por la cabeza
            X=max(1,min(127-w,64-cx)) if w<126 else 0; Y=PIE-round((pie-y1)*k)-h; Y=max(0,Y)
            hoja.alpha_composite(i,(col*128+max(0,X),(b*4+f)*128+Y))
    n={'negro':'movimientos_rnchef','blanco':'movimientos_rbchef','normal':'movimientos_rnormal','extra':'movimientos_extended_reconstructed'}[r]; hoja.save(f'{O}{n}.png'); print(r,'ok',*avisos)
    v=Image.new('RGBA',(8*200+20,8*200+20),(178,196,198,255))         # vista a 1,5x: 8 filas por lado
    for f in range(16):
        for c in range(4): v.alpha_composite(hoja.crop((c*128,f*128,c*128+128,f*128+128)).resize((192,192),Image.NEAREST if 0 else Image.LANCZOS),(10+(c+(4 if f>7 else 0))*200,10+(f%8)*200))
    v.convert('RGB').save(f'Reports/QA_Capturas/valentin_hoja_{r}.png')
for r in sys.argv[1:]: arma(r)
