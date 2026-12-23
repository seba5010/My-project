import re,pathlib as p
from PIL import Image
s=p.Path('Assets/_Projet/Scenes/02_Restaurant.unity').read_text()
d={k:v for k,v in re.findall(r'^--- !u!\d+ &(\d+)\n(.*?)(?=^--- |\Z)',s,re.M|re.S)}
for k,v in d.items():
 if v.startswith('GameObject:') and re.search('m_Name: .*?(Molino de Grano|Microondas Gourmet|Cocina a Gas|SpiceShelf_Low|Mesa de Amasado|Mesa de Preparacion|Prop_CookingPot|Fregadero Doble)',v):
  print(re.search('m_Name: (.*)',v)[1])
  for c in re.findall('component: .fileID: (\d+)',v):
   print(*re.findall('  (?:m_LocalScale|m_Sprite|furnitureData|m_Father|m_Enabled|m_LocalPosition): (.*)',d[c]))
