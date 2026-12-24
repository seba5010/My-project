from PIL import Image,ImageDraw,ImageOps
from pathlib import Path
q=Path(__file__).parent
a=Path('Assets/_Projet')
p=a/'Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos'
ts=['rnormal','rnchef','rbchef']
def sheet(n,t):return Image.open(a/f'Generated/CharacterSprites/{n}/movimientos_{t}_reconstructed.png').convert('RGBA')
def cell(im,i):
 x=i%4*128;y=i//4*128
 return im.crop((x,y,x+128,y+128))
o=Image.new('RGB',(768,384),'#84949c')
for j,n in enumerate(['dana','belial']):
 for k,t in enumerate(ts[1:]):
  for l,i in enumerate([*range(40,48),*range(52,56)]):
   z=cell(sheet(n,t),i).crop((32,20,96,116));o.paste(z,(64*l,(j*2+k)*96),z)
o.save(q/'directions.png')
