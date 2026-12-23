from fbase import *
import re
files=list(u.glob('*/*_par_*.png'))+[u/'stove_01/olla.png']
guids=set()
for f in files:
 t=Path(str(f)+'.meta').read_text()
 assert 'spritePixelsToUnits: 32' in t and 'filterMode: 0' in t and 'textureType: 8' in t
 assert set(re.findall('textureCompression: (.*)',t))=={'0'}
 guids.add(t.splitlines()[1])
 if f.name=='olla.png':
  assert 'spriteMode: 2' in t and t.count('name: olla_')==17
  assert get(f).size==(544,32)
 else:
  assert 'spriteMode: 1' in t and get(f).size==get(path(f.parent.name,'solo')).size
assert len(guids)==36
for p in (u/'stove_01').glob('stove_01*.png'):
 assert not get(p).crop((0,0,64,12)).getbbox(),p
print('36 GUID, 35 singles, 17 frames, stove checks OK')
