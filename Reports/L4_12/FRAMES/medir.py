from pathlib import Path
from PIL import Image,ImageDraw,ImageFilter
import numpy as np,re,pickle,collections,shutil
r=Path('Assets/_Projet')
o=Path('Reports/L4_12/FRAMES')
t=o/'tiras'
t.mkdir(exist_ok=True)
data={}
for d in sorted((r/'Generated/CharacterSprites').iterdir()):
 if not d.is_dir():continue
 n=d.name
 a=(r/'Resources/Characters'/(n+'.asset')).read_text()
 ps=sorted(d.rglob('movimientos_*_reconstructed.png'),key=lambda p:('rnormal' not in p.name,str(p)))
 ps=[p for p in ps if 'rnormal' not in p.name or a.count(Path(str(p)+'.meta').read_text().split('guid: ')[1][:32])]
 strip=Image.new('RGB',(512*len(ps),146*16),'#c2ced5')
 dr=ImageDraw.Draw(strip)
 for h,p in enumerate(ps):
  k=p.stem.split('_')[-2]
  m=Path(str(p)+'.meta').read_text()
  rects=re.findall(r'rect:\s+serializedVersion: 2\s+x: (\d+)\s+y: (\d+)\s+width: (\d+)\s+height: (\d+)',m)
  assert len(rects)==64 and all(tuple(map(int,q))==(i%4*128,1920-i//4*128,128,128) for i,q in enumerate(rects)),p
  if k=='rnormal':assert re.findall(r'internalID: (-?\d+)',m)[:64]==re.findall(r'fileID: (-?\d+), guid: '+m.split('guid: ')[1][:32],a),(n,m[:100])
  im=Image.open(p).convert('RGBA')
  rec=data[n,k]=[]
  for i in range(64):
   x=i%4*128;y=i//4*128
   f=im.crop((x,y,x+128,y+128))
   x+=h*512;y=i//4*146
   dr.text((x+4,y),k+' '+str(i),fill='#183248')
   y+=16
   dr.line((x,y+121,x+127,y+121),'red')
   strip.paste(f,(x,y),f)
   ar=np.array(f);alpha=ar[:,:,3];mask=alpha>100
   ys,xs=mask.nonzero()
   box=f.getbbox()
   assert box and min(box[:2])>0 and max(box[2:])<128
   b=f.getchannel('A').resize((32,32),Image.Resampling.BOX).point(lambda a:255 if a>2 else 0)
   yy,xx=np.where(np.array(b)>0)
   j=np.argmin((xx-16)**2+(yy-16)**2)
   ImageDraw.floodfill(b,(int(xx[j]),int(yy[j])),0)
   stray=int(((np.array(b.resize((128,128),0))>0)&(alpha>40)).sum())
   top=int(ys.min());foot=int(ys.max())
   col=ar[75:95,49:79,:3][mask[75:95,49:79]].mean(0)
   head=np.array(f.crop((29,top,99,top+52)).resize((14,10))).astype(float)
   head=head[:,:,:3]*head[:,:,3:]/255
   rec.append((top,foot,stray,len(ys),col,head,box))
 strip.save(t/f'qa_strip_{n}.png',compress_level=1)
pickle.dump(data,open(o/'datos.bin','wb'))

