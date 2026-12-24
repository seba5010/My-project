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
import shutil
o=Image.new('RGB',(768,768),'#84949c')
for j,n in enumerate(['maria','valentin']):
 for k,t in enumerate(ts):
  src=q/f'{n}_{t}.png'
  dst=p/n/f'movimientos_{t}.png'
  assert dst.read_bytes()==(p/n/f'movimientos_{t}_chibi_v2.png').read_bytes()
  shutil.copyfile(src,dst)
  assert src.read_bytes()==dst.read_bytes()
  im=Image.open(dst);assert im.mode=='RGBA'
  for l,i in enumerate([0,8,16,24,40,53]):
   z=cell(im,i);o.paste(z,(l*128,(j*3+k)*128),z)
o.save(q/'final.png')
