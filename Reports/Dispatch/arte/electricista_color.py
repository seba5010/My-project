# El overol azul con bigote se parecia a un personaje con derechos: pasa el azul a gris carbon con franja reflectante. Uso: electricista_color.py entrada salida
import sys,numpy as np
from PIL import Image
a=np.array(Image.open(sys.argv[1]).convert('RGBA')).astype(float); r,g,b=a[...,0],a[...,1],a[...,2]
m=(b>r+12)&(b>=g-4)&(r<135)&~((np.minimum(r,b)-g>50))
l=.3*r+.55*g+.15*b; l=np.clip((l-20)*.92+14,0,255)
for i,k in enumerate((1.0,.99,1.03)): a[...,i]=np.where(m,np.clip(l*k,0,255),a[...,i])
Image.fromarray(a.astype('uint8')).save(sys.argv[2])
