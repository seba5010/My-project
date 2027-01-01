import sys,glob,uuid,re,os,numpy as np
from PIL import Image,ImageFilter
sys.path.insert(0,'Reports/Dispatch/arte'); import _nd as nd; import empaqueta_pelea as ep
H='Reports/Dispatch/hospital310/'; D='Assets/_Projet/Art/Environment/Decorations/'
A=ep.quitar_fondo(Image.open(H+'calles_1_1798810181096.jpg')); C=ep.quitar_fondo(Image.open(H+'calles_2_1798810233615.jpg'))
def celda(a,f,c,F,n): h,w=a.shape[:2]; return a[h*f//F:h*(f+1)//F,w*c//n:w*(c+1)//n]
def saca(a,x0,y0,x1,y1,alto=None,ancho=None,nom=''):
    z=a[y0:y1,x0:x1].copy(); et,n=nd.label(z[...,3]>0,np.ones((3,3))); tam=np.bincount(et.ravel(),minlength=n+1); tam[0]=0; z[~np.isin(et,np.where(tam>tam.max()*.05)[0])]=0; i=Image.fromarray(z); i=i.crop(i.getchannel('A').getbbox()); k=alto/i.height if alto else ancho/i.width
    f=np.array(i).astype(float); al=f[...,3:]/255; f[...,:3]*=al; s=(max(1,round(i.width*k)),max(1,round(i.height*k)))
    ch=[np.array(Image.fromarray(f[...,j].astype('float32')).resize(s,Image.LANCZOS)) for j in range(4)]
    rgb=np.dstack([c/np.maximum(ch[3]/255,.03) for c in ch[:3]]).clip(0,255).astype('uint8'); rgb=np.array(Image.fromarray(rgb).filter(ImageFilter.UnsharpMask(1,60,2)))
    o=Image.fromarray(np.dstack([rgb,np.where(ch[3]>120,255,0)]).astype('uint8')); p=D+nom+'.png'; o.save(p)
    if not os.path.exists(p+'.meta'): open(p+'.meta','w',encoding='utf-8',newline='\n').write(re.sub(r'guid: \w+','guid: '+uuid.uuid4().hex,ep.META,count=1))
    return nom,o
W=1024; out=[]
def fc(a,f,c,**k): out.append(saca(a,W*c//4,[0,470,820][f],W*(c+1)//4,[470,820,1024][f],**k))
fc(A,0,0,alto=98,nom='calle_arbol_1'); fc(A,0,1,alto=90,nom='calle_arbol_2'); fc(A,0,2,alto=76,nom='calle_arbol_3'); fc(A,0,3,alto=112,nom='calle_poste_luz')
fc(A,1,0,alto=19,nom='calle_grifo'); fc(A,1,1,alto=26,nom='calle_buzon'); fc(A,1,3,ancho=17,nom='calle_tapa')
for c in range(4): out.append(saca(C,W*c//4,740,W*(c+1)//4,1024,ancho=(58,66,64,48)[c],nom=f'calle_auto_lado_{c+1}'))
v=Image.new('RGBA',(760,150),(130,133,138,255)); x=6
for n,o in out: v.alpha_composite(o,(x,145-o.height)); x+=o.width+8; print(n,o.size)
v.resize((1520*1,300),0).save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/ca.png')
