"""Una hoja por personaje con sus 24 cuadros de pelea numerados. Uso: hoja_cuadros.py id [id...]"""
import sys, os
from PIL import Image, ImageDraw, ImageFont
f=lambda n:ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',n)
T=['Guardia','Agachado','Puño 1','Puño 2','Patada 1','Patada 2','Salto','Patada aérea','Defensa','Recibe golpe','Caído','Victoria','Paso 1','Paso 2','Barrida 1','Barrida 2','Gancho 1','Gancho 2','Gancho 3','Gancho 4','Remate, final','Remate 1','Remate 2','Sale volando']
C=480; R=540; TR=os.environ.get("TRAJE","negro")
for n in sys.argv[1:]:
    h=Image.open(f'Assets/_Projet/Resources/Characters/Pelea/{n}_{TR}.png').convert('RGBA'); o=Image.new('RGB',(C*6,120+R*4),(38,42,58)); d=ImageDraw.Draw(o); t=n.replace('_',' ').upper(); d.text(((C*6-d.textlength(t,f(80)))/2,14),t,font=f(80),fill=(255,220,120))
    for k in range(24):
        x,y=k%6*C,120+k//6*R; d.rounded_rectangle((x+8,y+6,x+C-8,y+R-6),18,fill=(58,64,84)); im=h.crop((k%4*320,k//4*320,k%4*320+320,k//4*320+320)).resize((460,460),Image.LANCZOS); o.paste(im,(x+10,y+12),im)
        t=f'{k+1}. {T[k]}'; d.text((x+(C-d.textlength(t,f(34)))/2,y+R-58),t,font=f(34),fill=(232,234,242))
    s=os.path.abspath(f'Reports/QA_Capturas/personajes_24/{n}{"" if TR=="negro" else "_"+TR}_cuadro_por_cuadro.png'); o.save(s); (lambda *_: None)(s); print(o.size)
