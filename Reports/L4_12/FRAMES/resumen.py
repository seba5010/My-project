from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np,pickle,collections,shutil
o=Path('Reports/L4_12/FRAMES')
t=o/'tiras'
data=pickle.load(open(o/'datos.bin','rb'))
names=sorted(set(n for n,k in data))

for j,n in enumerate(names):
 p=t/f'qa_strip_{n}.png'
 dest=Path('Temp/QA_V2')/n
 dest.mkdir(exist_ok=True,parents=True)
 shutil.copy(p,dest)
 if j%9==0:z=Image.new('RGB',(1056,1200),'#c2ced5')
 a=Image.open(p)
 for h in range(a.width//128):
  for i in range(16):
   v=a.crop((h*128+14,i*146+16,h*128+114,i*146+144)).resize((22,25))
   z.paste(v,((j%3)*352+h*22,(j%9//3)*400+i*25))
 if j%9==8:z.save('Temp/QA_V2/'+str(j//9)+'.jpg',quality=95)
for l in [1,2,3]:print(collections.Counter(f[l] for fs in data.values() for f in fs).most_common(12))
for l in [4,5]:
 print(sorted([(round(np.abs(f[l]-fs[i-1][l]).mean()),n,k,i) for (n,k),fs in data.items() for i,f in enumerate(fs) if i%4],reverse=True)[:12])
print([(n,k,i,f[2]) for (n,k),fs in data.items() for i,f in enumerate(fs) if f[2]][:15])
print([(n,k,i,fs[i][:4],fs[i][-1]) for (n,k),fs in data.items() for i in ([9] if n=='nico' else [14] if n=='mario' else [])])
