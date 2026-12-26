"""Arregla cuadros malos de las hojas de uniforme NEGRO recortando la hoja ORIGINAL del dueño (Art/Characters/Friends) a la cuadrícula del juego (4x16, 128 px).
Solo cambia los cuadros de la tabla. No toca Assets: deja candidatas en uniformes_negros."""
import numpy as np
from PIL import Image

def manchas(a):
    """componentes conexas (8 vecinos)"""
    l=np.zeros(a.shape,int); n=0; H,W=a.shape
    for y0,x0 in zip(*np.nonzero(a)):
        if l[y0,x0]: continue
        n+=1; l[y0,x0]=n; pila=[(y0,x0)]
        while pila:
            y,x=pila.pop()
            for yy in range(max(0,y-1),min(H,y+2)):
                for xx in range(max(0,x-1),min(W,x+2)):
                    if a[yy,xx] and not l[yy,xx]: l[yy,xx]=n; pila.append((yy,xx))
    return l,n
def engorda(a):
    b=a.copy(); b[1:]|=a[:-1]; b[:-1]|=a[1:]; b[:,1:]|=a[:,:-1]; b[:,:-1]|=a[:,1:]; return b
F='Assets/_Projet/Art/Characters/Friends'; G='Assets/_Projet/Generated/CharacterSprites'; S='Reports/Dispatch/arte/uniformes_negros'
def cortes(p, n, menor=.62, mayor=1.4):
    """n-1 cortes en los valles de la proyección, cerca de donde tocaría"""
    largo=len(p); y0=np.nonzero(p)[0][0]; y1=np.nonzero(p)[0][-1]+1; paso=(y1-y0)/n; r=[y0]
    # programación dinámica: valles más vacíos con separación razonable
    INF=1e18; pos=np.arange(y0,y1+1); costo=np.append(p,0)[pos].astype(float)
    mejor=np.full((n+1,len(pos)),INF); de=np.zeros((n+1,len(pos)),int); mejor[0][0]=0
    a,b=int(paso*menor),int(paso*mayor)
    for k in range(1,n+1):
        for j in range(len(pos)):
            lo,hi=max(0,j-b),j-a
            if hi<lo: continue
            i=lo+int(np.argmin(mejor[k-1][lo:hi+1])); v=mejor[k-1][i]
            if v<INF: mejor[k][j]=v+costo[j]+0.002*abs((j-i)-paso)**1.5; de[k][j]=i
    j=len(pos)-1; out=[j]
    for k in range(n,0,-1): j=de[k][j]; out.append(j)
    return [int(pos[j]) for j in out[::-1]]
def figura(c):
    """se queda con la figura grande y lo que está pegado a ella; bota restos de la fila vecina"""
    a=np.array(c)[...,3]>40; l,n=manchas(a)
    if n==0: return None
    t=np.bincount(l.ravel())[1:]; g=1+int(np.argmax(t)); ok=np.zeros_like(a); H=a.shape[0]
    for i in range(1,n+1):
        ys=np.nonzero(l==i)[0]; borde=ys.max()<H*.10 or ys.min()>H*.94
        if i==g or (t[i-1]>12 and not borde): ok|=l==i
    x=np.array(c); x[...,3]=np.where(engorda(ok)&(x[...,3]>0),x[...,3],0); im=Image.fromarray(x); return im.crop(im.getbbox())
def alto(s,r,c): 
    b=s.crop((c*128,r*128,c*128+128,r*128+128)).getbbox(); return b[3]-b[1] if b else 0

fila=lambda r,m=False: [(r,c,m) for c in range(4)]
toma=lambda r,cs,m=False: [(r,c,m) for c in cs]
# fila del juego -> 4 cuadros (fila original, columna, espejo). 10 = cocinar mirando a la izquierda, 11 = a la derecha
T={
 'andres_arica':('andres_arica',13,{8:fila(6),9:fila(7),10:fila(8),11:fila(8,True),12:fila(9),13:fila(10)}),
 'bastian':('bastian',13,{8:fila(6),9:fila(7),10:fila(8),11:fila(8,True)}),
 'mauricio':('mauricio',16,{8:fila(8),9:fila(9),10:toma(10,(0,2,0,2)),11:fila(11),12:fila(12),13:fila(13),14:fila(14)}),
 'mario':('mario',16,{r:fila(r) for r in range(16)}),
 'maty_hermano':('maty hermano',16,{r:fila(r) for r in range(16)}),
 'duvan':('duvan',16,{10:toma(11,(1,2,1,2)),11:fila(10),12:fila(12),13:fila(13),14:toma(14,(0,1,1,3))}),
 'dana':('dana',12,{10:toma(7,(0,1,2,1)),11:toma(7,(0,1,2,1),True),12:fila(8)}),
 'andrea':('andrea',16,{12:fila(12)}),
 'diego_vallenar':('diego_vallenar',16,{12:fila(12)}),
 'juan':('juan',16,{15:fila(15)}),
}
REPOSO={8:0,9:2,10:4,11:6,14:0}
def hace(car):
    carpeta,filas,tabla=T[car]
    o=Image.open(f'{F}/{carpeta}/movimientos_rnchef.png').convert('RGBA'); n=Image.open(f'{G}/{car}/movimientos_rnchef_reconstructed.png').convert('RGBA')
    A=np.array(o)[...,3]>40; X=cortes(A.sum(0),4); figs={}; out=n.copy()
    # Mati: las filas se tocan, así que los cortes están puestos a mano, justo bajo los zapatos
    juntas=[0,112,225,341,445,554,669,780,890,1006,1112,1221,1332,1446,1548,1661,1774] if car=='maty_hermano' else None
    usadas={(ro,co) for cs in tabla.values() for ro,co,_ in cs}|{(0,c) for c in range(4)}
    for c in range(4):
        Y=juntas or cortes(A[:,X[c]:X[c+1]].sum(1),filas)
        for r in range(filas):
            if (r,c) in usadas: figs[r,c]=figura(o.crop((X[c],Y[r],X[c+1],Y[r+1])))
    k=float(np.median([alto(n,0,c)/figs[0,c].height for c in range(4)])); piso=n.crop((0,0,128,128)).getbbox()[3]; pie=alto(n,0,0)
    for r,cs in sorted(tabla.items()):
        for c,(ro,co,m) in enumerate(cs):
            f=figs[ro,co]; f=f.resize((max(1,round(f.width*k)),max(1,round(f.height*k))),Image.LANCZOS)
            if m: f=f.transpose(Image.FLIP_LEFT_RIGHT)
            celda=Image.new('RGBA',(128,128)); x=round((128-f.width)/2); sube=0
            if r in REPOSO and f.height<pie-9:      # dibujada sin piernas: se completa con las suyas de reposo
                f=f.crop((0,0,f.width,f.height-2)); sube=pie-f.height; q=out.crop((0,REPOSO[r]*128,128,REPOSO[r]*128+128)); z=q.crop((0,piso-5,128,piso)).getbbox(); w=f.crop((0,f.height-6,f.width,f.height)).getbbox(); dx=x+(w[0]+w[2])//2-(z[0]+z[2])//2; celda.paste(q.crop((z[0]-1,piso-12,z[2]+1,piso)),(z[0]-1+dx,piso-12)); celda.paste(q.crop((z[0]+6,piso-sube-6,z[2]-6,piso-12)),(z[0]+6+dx,piso-sube-6))
            f=f.crop((max(0,-x),max(0,f.height-piso),max(0,-x)+min(128,f.width),f.height)); celda.alpha_composite(f,(max(0,x),max(0,piso-f.height-sube))); out.paste(celda,(c*128,r*128))
    out.save(f'{S}/{car}_negro.png'); return f'{car} escala {k:.3f} pie {piso} cortes {juntas or ""}'
if __name__=='__main__':
    from multiprocessing import Pool
    import sys
    with Pool(4) as pool:
        for l in pool.imap(hace,sys.argv[1:] or list(T)): print(l)
    a=Image.open(f'{G}/amaro/movimientos_rnchef_reconstructed.png').convert('RGBA'); b=a.copy()
    b.paste(a.crop((0,11*128,512,12*128)),(0,10*128)); b.paste(a.crop((0,10*128,512,11*128)),(0,11*128)); b.save(f'{S}/amaro_negro.png')
