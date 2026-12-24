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
o=Image.new('RGB',(768,768))
for j,n in enumerate(['maria','valentin']):
 for k,t in enumerate(ts):
  z=Image.open(q/f'qa_{n}_{t}.png').resize((192,512))
  o.paste(z.crop((0,0,192,256)),(0,0)) if False else None
  for r in range(8):o.paste(z.crop((0,r*64,192,r*64+64)),(j*384+r%2*192,k*256+r//2*64))
o.save(q/'comparativa.png')
