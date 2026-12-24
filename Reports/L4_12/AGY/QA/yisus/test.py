from PIL import Image,ImageDraw
from pathlib import Path
import numpy as np
q=Path(__file__).parent
root=Path('Assets/_Projet')
g=root/'Generated/CharacterSprites'
s=Path('_Drop_Archive/personajes nuevos/yisus')
src=Image.open(s/'generado/yisus_rnormal.png').convert('RGBA')
out=root/'Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/yisus'
from collections import Counter
for f in out.glob('*.png'):
 b=Image.open(f);print(f.name,b.mode,b.size,b.getbbox() if b.width==1024 else Counter(b.crop((x,y,x+128,y+128)).getbbox()[3] for y in range(0,2048,128) for x in range(0,512,128)))
a=Image.new('RGB',(768,768))
for j,t in enumerate(['rnormal','rnchef','rbchef','extended']):
 b=Image.open(q/f'pares_{t}.png');a.paste(b.crop((0,0,768,384)).resize((384,192)),(0,j*192));a.paste(b.crop((0,384,768,768)).resize((384,192)),(384,j*192))
a.save(q/'b.png')
