"""Pelo ciruela (Millaray): baja el morado al tono de la ilustración original. Uso: pelo_ciruela.py ENTRADA SALIDA REF_CARA"""
import sys; sys.path.insert(0,'Reports/Dispatch/arte')
import numpy as np, _nd as nd
from PIL import Image
ent,sal,ref=sys.argv[1:4]; ab=lambda p: np.array(Image.open(p).convert('RGB')).astype(float); lum=lambda a:a@[.299,.587,.114]
def cand(a,lo): r,g,b=a[...,0],a[...,1],a[...,2]; l=lum(a); return (l>lo)&(l<165)&(r-g>7)&(r-b<62)&(r-g<62)&(b-g>-26)
def perfil(q):
    l=lum(q); return np.array([np.median(q[(l>=np.percentile(l,x))&(l<=np.percentile(l,x+15))],0) for x in range(0,90,15)])
o=ab(ref); mo=cand(o,40); mo[int(o.shape[0]*.8):]=False; e,k=nd.label(mo,np.ones((3,3))); mo=e==np.argmax(np.bincount(e.ravel())[1:])+1
a=ab(ent); r,g,b=a[...,0],a[...,1],a[...,2]; fondo=(r>150)&(b>150)&(g<110)
sat=r-g; k9=np.ones((9,9)); den=sum(np.roll(np.roll(~fondo,i,0),j,1).astype(float) for i in range(-3,4) for j in range(-3,4)); med=sum(np.roll(np.roll(sat*~fondo,i,0),j,1) for i in range(-3,4) for j in range(-3,4))/np.maximum(den,1)
m=cand(a,28)&(b-g>2)&~fondo&(med>13.5); ropa=cand(a,16)&~fondo&(med<=13.5)&(lum(a)<100); n=nd.label(~fondo,np.ones((3,3))); et,k=n; M=np.zeros(m.shape,bool)
for i in range(1,k+1):
    z=m&(et==i)
    if (et==i).sum()<4000: continue
    e,q=nd.label(z,np.ones((3,3)))
    c=np.bincount(e.ravel()); c[0]=0; M|=np.isin(e,np.where(c>60)[0])            # mechones, no pixeles sueltos de la ropa
borde=(np.roll(fondo,1,0)|np.roll(fondo,-1,0)|np.roll(fondo,1,1)|np.roll(fondo,-1,1)); M&=~borde
pa,po=perfil(a[M]),perfil(o[mo]); la,l=lum(pa),lum(a); s=a.copy()
for k in range(3): s[...,k]=np.where(M,a[...,k]+np.interp(l,la,po[:,k]-pa[:,k]),a[...,k])
for k in range(3): s[...,k]=np.where(ropa&~M,lum(a)*.96+(2.,0.,0.)[k],s[...,k])          # uniforme negro neutro, sin tinte morado
Image.fromarray(s.clip(0,255).astype('uint8')).save(sal); Image.fromarray((M*255).astype('uint8')).save(sal[:-4]+'_mascara_pelo.png'); print(pa.round().tolist()); print(po.round().tolist())
