# Cambia el piso pintado dentro de la puerta abierta por el damero real de la cocina, calzado con la escena.
import numpy as np, os, shutil
from PIL import Image
A='Assets/_Projet/Art/Construction/Doors/'; R='Assets/_Projet/Resources/Construction/'; B='D:/tmp_render_vdc/puerta_antes312/'
os.makedirs(B,exist_ok=True); S=['','_dawn','_sunset','_night']
def lee(s):
    if not os.path.exists(B+f'door_kitchen_open{s}.png'): shutil.copy(A+f'door_kitchen_open{s}.png',B)
    return np.array(Image.open(B+f'door_kitchen_open{s}.png').convert('RGBA'))
base=lee('').astype(float); r,g,b=base[...,0],base[...,1],base[...,2]
m=(base[...,3]>200)&(r-b<62)&(r>95)&(abs(r-g)<30); z=np.zeros_like(m); z[11:62,7:26]=1; m&=z
ys,xs=np.where(m); print('vano',xs.min(),xs.max(),ys.min(),ys.max(),m.sum()); m[ys.min():ys.max()+1,xs.min():xs.max()+1]=True
p=np.array(Image.open('Assets/_Projet/Art/Environment/Tiles/floor_kitchen_checker.png').convert('RGB').resize((64,64),0)).astype(float)
Y,X=np.mgrid[:64,:32]; piso=p[Y%64,(X-2)%64]
lum=base[...,:3].mean(2); fila=np.array([lum[y][m[y]].mean() if m[y].any() else 0 for y in range(64)]); som=np.clip(fila/np.median(fila[fila>0]),0,1)
L=[]
for s in S:
    v=lee(s).copy(); t=v[m][:,:3].mean(0)/base[m][:,:3].mean(0)
    n=np.clip(piso*som[:,None,None]*t,0,255); v[m,:3]=n[m].round(); v[m,3]=255
    i=Image.fromarray(v); i.save(A+f'door_kitchen_open{s}.png'); i.save(R+f'door_kitchen_open{s}.png'); L.append(i)
c=Image.new('RGBA',(220,90),(90,60,40,255)); f=Image.fromarray(p.astype('uint8')).convert('RGBA')
for k,i in enumerate(L):
    for dx in (0,): c.paste(f.crop((0,0,44,26)),(k*54+2+2-0,64)); 
    c.alpha_composite(i,(k*54+2,0))
c.resize((880,360),0).save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/puertas2.png')
