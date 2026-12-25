from PIL import Image,ImageFilter
import numpy as np
from collections import deque
def cut(n):
    im=Image.open(n).convert('RGB');a=np.asarray(im).astype(int);r,g,b=a[...,0],a[...,1],a[...,2]
    m=np.minimum(r,b)-g                       # cuánto magenta tiene
    al=np.clip((150-m)/90,0,1)
    o=a.astype(float);sp=np.maximum(0,m-12)*(m>40)   # quitar tinte del borde
    e=np.asarray(Image.fromarray(((al<.98)*255).astype('uint8')).filter(ImageFilter.MaxFilter(7)))>0
    k=np.where(e,np.maximum(0,m),0);o[...,0]-=k*.9;o[...,2]-=k*.9
    out=np.dstack([np.clip(o,0,255),al*255]).astype('uint8');I=Image.fromarray(out,'RGBA');return I.crop(Image.fromarray(((al>.5)*255).astype('uint8')).getbbox())
def esc(I,w,h):
    a=np.asarray(I).astype(float);a[...,:3]*=a[...,3:]/255;J=[Image.fromarray(a[...,i].astype('float32')).resize((w,h),Image.LANCZOS) for i in range(4)]
    b=np.dstack([np.asarray(j) for j in J]);al=np.clip(b[...,3:],0,255);b=np.dstack([np.where(al>0,b[...,:3]*255/np.maximum(al,1),0),al]);b[...,3]=np.where(b[...,3]<40,0,b[...,3]);return Image.fromarray(np.clip(b,0,255).astype('uint8'),'RGBA')
if __name__=='__main__':
    p=cut('panel_c_1798213059470.jpg');p.save('listo/_panel.png');t=cut('tel_a_v2_1798213031107.jpg');t.save('listo/_tel.png');print(p.size,t.size)
