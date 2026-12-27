# Hoja de contactos: hoja.py GRABACION T0 T1 PASO SALIDA
import sys; sys.path.insert(0,'../tiktok_peleas')
from motor import *
g,a,b,p,s=sys.argv[1],*map(float,sys.argv[2:5]),sys.argv[5]
ts=np.arange(a,b,p); c=6; o=Image.new('RGB',(320*c,180*((len(ts)+c-1)//c)))
for n,t in enumerate(ts):
    i=cuadro(g,t).resize((320,180)); ImageDraw.Draw(i).text((4,150),f'{t:.1f}',font=fuente(24),fill=(255,255,0),stroke_width=3,stroke_fill=(0,0,0)); o.paste(i,(320*(n%c),180*(n//c)))
o.save(s,quality=85)
