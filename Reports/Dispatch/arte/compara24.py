"""Pone la cara original junto a la pose 1 y las 24 poses. Uso: compara24.py nico"""
import sys
from PIL import Image
n=sys.argv[1]; R='Reports/Dispatch/pelea_arte/'; V=Image.open(R+f'armadas/{n}_negro_vista.png').convert('RGB')
c=Image.open(R+f'ref_limpia/{n}_negro_cara.png').convert('RGBA'); c.thumbnail((600,600))
o=Image.new('RGB',(V.width+610,1280),(60,64,84)); o.paste(c,(0,0),c); o.paste(V.crop((40,20,250,230)).resize((600,600),0),(0,640)); o.paste(V,(610,0)); o.save(R+'piel/comparado.png')
V.save(f'Reports/QA_Capturas/personajes_24/{n}_24_poses.png')
