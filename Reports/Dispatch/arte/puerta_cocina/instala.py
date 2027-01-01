"""Puerta de vaivén de la cocina (28-12): corta la lámina de Codex, limpia el magenta y hace mañana, tarde y noche con los mismos tonos de la puerta anterior."""
import os,shutil,sys
import numpy as np
from PIL import Image
D='Assets/_Projet/Art/Construction/Doors/'; R='Assets/_Projet/Resources/Construction/'; V='Reports/Dispatch/arte/puerta_cocina/'
a=np.array(Image.open('Reports/Dispatch/arte/pedidos_302/puerta_cocina.png').convert('RGBA')).astype(float)
def limpia(c):
    r,g,b=c[...,0],c[...,1],c[...,2]; mag=(r>150)&(b>150)&(g<90); c=c.copy(); c[mag]=0
    borde=(c[...,3]>0)&(b>g+18)&(r>g)&(np.minimum(r,b)>20)          # morado pegado al borde: vuelve a madera oscura
    v=c[...,:3].max(-1); 
    for i,k in enumerate((1.0,.55,.33)): c[...,i]=np.where(borde,v*k,c[...,i])
    c[c[...,3]>0,3]=255; return c
def fondo(c):          # al abrirse se ve el piso claro del otro lado, como en la puerta anterior
    o=c.copy()
    dentro=np.zeros(c.shape[:2],bool); dentro[12:62,6:26]=True
    for y,x in zip(*np.where((c[...,3]==0)&dentro)):
        k=np.array((232,220,194) if (x//3+y//3)%2 else (203,186,152),float)*(.62 if y<17 else .8 if y<20 else 1); o[y,x,:3]=k; o[y,x,3]=255
    return o
cuadros=[limpia(a[:,i*32:(i+1)*32]) for i in range(4)]; n={'closed':cuadros[0],'open':fondo(cuadros[2]),'half':fondo(cuadros[1])}
sal=sys.argv[1] if len(sys.argv)>1 else V
def guarda(c,nombre):
    im=Image.fromarray(np.clip(c,0,255).round().astype('uint8'),'RGBA')
    if sal=='instalar':
        for d in (D,R):
            p=d+nombre+'.png'
            if os.path.exists(p):
                q=V+'anterior/'+('art_' if d==D else 'res_')+nombre+'.png'
                if not os.path.exists(q): shutil.copy2(p,q)
                im.save(p)
    else: im.save(V+nombre+'.png')
for e in('closed','open'):
    guarda(n[e],f'door_kitchen_{e}'); b=np.array(Image.open((V+'anterior/art_' if os.path.exists(V+f'anterior/art_door_kitchen_{e}.png') else D)+f'door_kitchen_{e}.png').convert('RGBA')).astype(float)
    for h in('dawn','sunset','night'):
        p=V+f'anterior/art_door_kitchen_{e}_{h}.png'; p=p if os.path.exists(p) else D+f'door_kitchen_{e}_{h}.png'
        w=np.array(Image.open(p).convert('RGBA')).astype(float); m=(b[...,3]>0)&(w[...,3]>0); X=np.c_[b[m][:,:3],np.ones(m.sum())]
        k=np.linalg.lstsq(X,w[m][:,:3],rcond=None)[0]; c=n[e].copy(); z=c[...,3]>0; c[z,:3]=np.c_[c[z][:,:3],np.ones(z.sum())]@k; c[z,:3]=c[z][:,:3]*(.55 if h=='sunset' else 1)+n[e][z][:,:3]*(.45 if h=='sunset' else 0); guarda(c,f'door_kitchen_{e}_{h}')
