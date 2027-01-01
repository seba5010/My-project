# Copia el arte de Yisus al proyecto (no pisa lo que ya exista). Uso: instala.py [--prueba]
import os,sys,shutil
from PIL import Image,ImageDraw
P='Assets/_Projet'; C=f'{P}/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/yisus'
f=Image.open(f'{C}/yisus_rnormal.png').convert('RGBA'); f=f.crop(f.getchannel('A').point(lambda v:255*(v>40)).getbbox())
b=f.crop((0,0,f.width,int(f.height*.36))); b=b.crop(b.getbbox()); k=238/b.height; b=b.resize((round(b.width*k/2),119),Image.LANCZOS); b=b.resize((b.width*2,238),0)
v8=Image.new('RGBA',(256,256),(0,0,0,0)); v8.alpha_composite(b,(max(0,(256-b.width)//2),18))
av=Image.new('RGBA',(256,256),(245,236,222,255)); av.alpha_composite(v8); c=Image.new('L',(1024,1024),0); ImageDraw.Draw(c).ellipse((0,0,1023,1023),fill=255); av.putalpha(c.resize((256,256),Image.LANCZOS))
if '--prueba' in sys.argv:
    t=Image.new('RGB',(810,260),(90,120,90)); t.paste(av,(0,0),av); t.paste(v8,(270,0),v8); q=Image.open(f'{P}/Resources/UI/Phone/Avatars/conny.png').convert('RGBA'); t.paste(q,(540,0),q); t.save(sys.argv[2]); sys.exit()
def pon(o,d):
    os.makedirs(os.path.dirname(d),exist_ok=True)
    if os.path.exists(d): return print('ya estaba',d)
    o.save(d) if isinstance(o,Image.Image) else shutil.copyfile(o,d); print('puesto',d)
F=f'{P}/Art/Characters/Friends/yisus'; G=f'{P}/Generated/CharacterSprites/yisus'
for r in('rnormal','rnchef','rbchef'):
    pon(f'{C}/yisus_{r}.png',f'{F}/yisus_{r}.png'); pon(f'{C}/movimientos_{r}.png',f'{G}/movimientos_{r}_reconstructed.png')
pon(f'{C}/movimientos_extended_reconstructed.png',f'{G}/Extended/movimientos_extended_reconstructed.png')
pon(av,f'{P}/Resources/UI/Phone/Avatars/yisus.png'); pon(v8,f'{P}/Resources/NarrativeV8/Portraits/yisus.png')
