import sys,uuid,re,os,glob,shutil,numpy as np
from PIL import Image,ImageFilter
sys.path.insert(0,'Reports/Dispatch/arte'); import _nd as nd; import empaqueta_pelea as ep
F='Reports/Dispatch/arte/calles/fuente/'; D=sys.argv[1]+'/'; os.makedirs(D,exist_ok=True)
A=ep.quitar_fondo(Image.open(F+'autos_frente_atras.png')); M=ep.quitar_fondo(Image.open(F+'mobiliario.png'))
def saca(a,f,c,ancho,nom):
    h,w=a.shape[:2]; z=a[h*f//2:h*(f+1)//2,w*c//4:w*(c+1)//4].copy()
    et,n=nd.label(z[...,3]>0,np.ones((3,3))); tam=np.bincount(et.ravel(),minlength=n+1); tam[0]=0; z[~np.isin(et,np.where(tam>tam.max()*.03)[0])]=0
    i=Image.fromarray(z); i=i.crop(i.getchannel('A').getbbox()); k=ancho/i.width
    f_=np.array(i).astype(float); al=f_[...,3:]/255; f_[...,:3]*=al; s=(ancho,max(1,round(i.height*k)))
    ch=[np.array(Image.fromarray(f_[...,j].astype('float32')).resize(s,Image.LANCZOS)) for j in range(4)]
    rgb=np.dstack([x/np.maximum(ch[3]/255,.03) for x in ch[:3]]).clip(0,255).astype('uint8'); rgb=np.array(Image.fromarray(rgb).filter(ImageFilter.UnsharpMask(1,60,2)))
    o=Image.fromarray(np.dstack([rgb,np.where(ch[3]>120,255,0)]).astype('uint8')); o.save(D+nom+'.png'); return nom,o
out=[]
for c,w in enumerate((34,36,35,31)): out.append(saca(A,0,c,w,f'calle_auto_frente_{c+1}')); out.append(saca(A,1,c,w,f'calle_auto_atras_{c+1}'))
for f,c,w,n in ((0,0,50,'quiosco'),(0,1,40,'banca_frente'),(0,2,38,'banca_espalda'),(0,3,42,'bicicletas'),(1,0,26,'rejilla'),(1,1,34,'macetero'),(1,2,26,'medidor'),(1,3,24,'reciclaje')): out.append(saca(M,f,c,w,'calle_'+n))
v=Image.new('RGBA',(760,80),(130,133,138,255)); x=6
for n,o in out: v.alpha_composite(o,(x,75-o.height)); x+=o.width+8; print(n,o.size)
v.resize((1520,160),0).save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/cb.png')
