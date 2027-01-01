# Copia el arte de Valentin al proyecto (no pisa lo que ya exista). Uso: instala.py [--prueba]
import os,sys,shutil,importlib.util
import numpy as np
from PIL import Image,ImageDraw
D='Reports/Dispatch/arte/valentin'; P='Assets/_Projet'; prueba='--prueba' in sys.argv
sys.argv=['arma.py']; sp=importlib.util.spec_from_file_location('arma',f'{D}/arma.py'); ar=importlib.util.module_from_spec(sp); sp.loader.exec_module(ar)
A,L,cel=ar.figuras('Reports/Dispatch/pelea_arte/codex/valentin/normal_1.png'); m=np.isin(L,cel[(0,0)]); ys,xs=np.where(m); z=A[ys.min():ys.max()+1,xs.min():xs.max()+1].copy(); z[~m[ys.min():ys.max()+1,xs.min():xs.max()+1],3]=0
f=Image.fromarray(z); w,h=f.size; busto=f.crop((0,0,w,int(h*.56)))                                    # cabeza y pecho
k=238/busto.height; b=busto.convert('RGBa').resize((round(w*k/2),119),Image.LANCZOS).convert('RGBA'); b=b.resize((b.width*2,238),Image.NEAREST)   # pixel de 2 como el resto
v8=Image.new('RGBA',(256,256),(0,0,0,0)); v8.alpha_composite(b,((256-b.width)//2,18))
av=Image.new('RGBA',(256,256),(245,236,222,255)); av.alpha_composite(v8); c=Image.new('L',(1024,1024),0); ImageDraw.Draw(c).ellipse((0,0,1023,1023),fill=255); av.putalpha(c.resize((256,256),Image.LANCZOS))
if prueba:
    t=Image.new('RGB',(540,260),(90,120,90)); t.paste(av,(0,0),av); t.paste(v8,(270,0),v8); t.save('Reports/QA_Capturas/valentin_avatar.png'); sys.exit()
def pon(o,d):
    os.makedirs(os.path.dirname(d),exist_ok=True)
    if os.path.exists(d): return print('ya estaba',d)
    o.save(d) if isinstance(o,Image.Image) else shutil.copyfile(o,d); print('puesto',d)
F=f'{P}/Art/Characters/Friends/valentin'; G=f'{P}/Generated/CharacterSprites/valentin'
pon(f'{D}/original.png',f'{F}/valentin_rnormal.png'); pon(f'{D}/retrato_negro.png',f'{F}/valentin_rnchef.png'); pon(f'{D}/retrato_blanco.png',f'{F}/valentin_rbchef.png')
for r in('rnormal','rnchef','rbchef'): pon(f'{D}/hojas/movimientos_{r}.png',f'{G}/movimientos_{r}_reconstructed.png')
pon(f'{D}/hojas/movimientos_extended_reconstructed.png',f'{G}/Extended/movimientos_extended_reconstructed.png')
pon(av,f'{P}/Resources/UI/Phone/Avatars/valentin.png'); pon(v8,f'{P}/Resources/NarrativeV8/Portraits/valentin.png')
