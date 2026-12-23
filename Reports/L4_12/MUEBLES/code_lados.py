from pathlib import Path as P
import re,runpy
from PIL import Image as I
ctx=runpy.run_path(str(P(__file__).with_name('lados.py')))
res=ctx['res']
def guid(p):return re.search('guid: (.{32})',P(str(p)+'.meta').read_text())[1]
def patch(f,src):
 t=f.read_text()
 for k in ['spriteSideRight','spriteSideLeft']:
  v=src(k)
  t=re.sub('(?m)^  '+k+': .*','  '+k+': {fileID: 21300000, guid: '+v+', type: 3}',t)
 f.write_bytes(t.encode())
def repair():
 patch(res.parent/'Stations/station_mesapreparacion.asset',lambda k:guid(ctx['side'](9,k.endswith('Left'))))
 patch(res/'kitchen_worktop_compact.asset',lambda k:guid(ctx['variant']('kitchen_worktop_compact',('oeste_' if k.endswith('Left') else 'este_')+'solo')))
import sys
if '--repair' in sys.argv:repair()
seen=set()
for p,a in ctx['dest'].items():
 assert guid(p) not in seen
 seen.add(guid(p))
 assert I.open(p).convert('RGBA').tobytes()==a.tobytes()
 t=P(str(p)+'.meta').read_text()
 for k,v in [('spriteMode',1),('spritePixelsToUnits',32),('textureCompression',0),('filterMode',0)]:
  if k=='textureCompression':
   assert re.search('buildTarget: DefaultTexturePlatform.*?textureCompression: 0',t,re.S) and 'overridden: 1' not in t or set(re.findall(k+': (.+)',t))=={'0'},p
   continue
  if set(re.findall(k+': (.+)',t))!={str(v)}:print(p,k,re.findall(k+': (.+)',t))
for i,id in enumerate(ctx['ids']):
 t=(res/(id+'.asset')).read_text()
 assert guid(ctx['side'](i,False)) in t,id
 assert 'spriteFront: {fileID: 0}' not in t and 'spriteBack: {fileID: 0}' not in t,id
 if i in ctx['asym']:assert guid(ctx['side'](i,True)) in t
 if i not in (0,1,2,3,5):continue
 for west in (True,False):
  n=1 if i==1 else 2
  im=ctx['draw'](i,n*2,west)
  test=I.new('RGBA',im.size)
  for j,k in enumerate(['abajo','arriba']):
   a=I.open(ctx['variant'](id,('oeste_' if west else 'este_')+'par_'+k))
   test.alpha_composite(a,(0,im.height-32*n*j-a.height))
  assert test.tobytes()==im.tobytes(),id
print('OK',len(seen),'sprites y 10 parejas')

