from fbase import *
import uuid,shutil
r=Path(__file__).parent/'fuentes_fusion'
def src(p):
 q=r/p.name
 if not q.exists():r.mkdir(exist_ok=True);shutil.copyfile(p,q)
 return get(q)
def write(p,i,multi=False):
 i.save(p)
 m=Path(str(p)+'.meta')
 if m.exists():return
 t=Path(str(path(ids[0],'solo'))+'.meta').read_text()
 t=t.replace(t.splitlines()[1],'guid: '+uuid.uuid4().hex)
 if multi:
  sprites=[];table=[]
  for j in range(17):
   name='olla_'+str(j).zfill(2)
   num=21300000+j*2
   table.append(f'      {name}: {num}')
   sprites.append(f"""    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {32*j}
        y: 0
        width: 32
        height: 32
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: {uuid.uuid4().hex}
      internalID: {num}
      vertices: []
      indices:
      edges: []
      weights: []""")
  t=t.replace('spriteMode: 1','spriteMode: 2').replace('sprites: []','sprites:\n'+'\n'.join(sprites)).replace('nameFileIdTable: {}','nameFileIdTable:\n'+'\n'.join(table))
 m.write_text(t)
def strip(i,x,x2,y,end,col,w=1):
 i.paste(i.crop((col,y,col+w,end)).resize((x2-x,end-y),0),(x,y))
def bare(i):
 i.paste((0,0,0,0),(0,0,64,12))
 strip(i,4,34,12,14,38)
 burner=i.crop((33,14,46,27))
 strip(i,3,61,14,27,2)
 for x in (12,39):i.paste(burner,(x,14))
 return i
st=src(path(ids[0],'solo'))
for t in ['solo','izq','der','med']:write(path(ids[0],t),bare(src(path(ids[0],t))))
p=s/'station_stove_pro.png'
i=src(p);i.paste(bare(st.copy()),(0,4));write(p,i)
p=s/'station_freezer.png'
i=src(p)
for y in range(18,54):
 for x in range(10,46):
  c=i.getpixel((x,y))[0]
  if c in (255,207):
   v=x+y//5
   i.putpixel((x,y),[(120,141,160),(163,184,196),(207,223,225),(83,100,122)][(2 if 19<=v<=21 or v==25 else 1 if v<38 else 0) if c==255 else (1 if v<38 else 3)]+(255,))
write(p,i)
sheet=Image.new('RGBA',(32*17,32))
for j in range(17):
 f=Image.new('RGBA',(32,32))
 k=(j-1)%8
 f.paste(st.crop((4,10,35,12)),(0,21))
 f.paste(st.crop((9,10,30,19)),(5,21))
 d=ImageDraw.Draw(f)
 d.line((6,21,24,21),'#374252')
 if j:
  for z in range(3):
   h=(k+z*3)%8
   x=9+z*6+[0,1,1,0,-1,-1,0,0][h]
   y=12-h
   color=(53,49,58) if j>8 else (219,239,238)
   d.line([(x,y),(x+1,y-2),(x,y-4)],color+(165-h*18,),2 if j>8 else 1)
   d.rectangle((x,20-h%3,x+1,21-h%3),'#8CD1C2')
   d.point((x,20-h%3),'#FFF6DD')
 lift=[0,1,3,1,0,2,1,0][k] if j else 0
 f.alpha_composite(st.crop((7,2,32,10)),(3,13-lift))
 sheet.paste(f,(32*j,0))
write(u/ids[0]/'olla.png',sheet,True)
def join(i,j,l,r):
 w,h=i.size
 for right in [False,True]:
  if not (r if right else l):continue
  def edge(n,y,b,x,q=1):strip(i,w-n if right else 0,w if right else n,y,b,x,q)
  if j==5:
   edge(10,19,44,12)
   edge(3,1,18,5)
  elif j==6:
   edge(8,19,40,25)
   edge(11,40,44,23)
  elif j==7:
   edge(9,3,8,30)
   edge(8,10,21,23)
   edge(9,27,48,31)
   edge(10,48,52,24)
  elif j==4:
   edge(15,31,56,16)
   edge(4,13,28,10)
   edge(10,4,12,20);edge(10,1,4,20)
   if right:i.paste((0,0,0,0),(55,0,64,4))
  elif j==3:
   edge(4,19,44,48)
   edge(3,40,44,25)
  elif j==2:
   edge(5,28,53,28)
   if right:i.paste(i.crop((26,13,47,25)).resize((38,12),0),(26,13))
  elif j==1:
   edge(2,0,9,12)
   edge(2,28,52,15)
  elif j==0:
   edge(6,37,56,30);edge(6,39,51,9)
   edge(2,31,37,31)
 if j in (6,7):
  original=get(path(ids[j],"solo"))
  x1,x2,y1,y2=(9,59,19,31) if j==6 else (7,56,10,21)
  start,end=(0 if l else x1),(64 if r else x2)
  i.paste(original.crop((x1,y1,x2,y2)).resize((end-start,y2-y1),0),(start,y1))
 if l and j==5:
  for x in range(63 if not r else 64):strip(i,x,x+1,1,16,4+(x%5))
  strip(i,10,54,23,36,12)
  d=ImageDraw.Draw(i)
  for x,y,l in [(5,3,9),(24,6,18),(39,2,8),(11,11,13),(42,14,12),(30,12,5)]:
   d.line((x,y,x+l,y),'#CC8146')
   d.line((x+2,y+1,x+l-2,y+1),'#FFE09A')
 if l and j==7:
  strip(i,9,55,31,44,31)
  strip(i,46,56,3,8,29)

 return i
for j,n in enumerate(ids):
 for t in ['izq','med','der']:
  for side in (['izq','der','med'] if j>=5 else ['izq','der']):
   if t!='med' and side!=t:continue
   write(path(n,'par_'+side+('_ext' if t=='med' and side!='med' else '')),join(get(path(n,t)),j,side!='izq',side!='der'))
b=Image.new('RGBA',(300,56*5+3*4*55+105),'#92817c')
for j,n in enumerate(ids):
 for count in range(1,5 if j>=5 else 3):
  for k in range(count):
   t='solo' if count==1 else 'par_'+('izq' if k==0 else 'der' if k==count-1 else 'med')
   i=get(path(n,t))
   x=(15 if count==1 else 110) if j<5 else 12
   x+=k*i.width
   y=(56*j if j<5 else 280+((j-5)*4+count-1)*55)+55-i.height
   b.alpha_composite(i,(x,y))
   if j==0:b.alpha_composite(sheet.crop((0,0,32,32)),(x+3,y-7))
b.alpha_composite(get(p),(200,54))
for j in range(17):b.alpha_composite(sheet.crop((32*j,0,32*j+32,32)),(4+j%9*32,950+j//9*40))
out=a/'Documentation/PlanLanzamiento/Arte/Candidatos/MueblesFusion'
out.mkdir(exist_ok=True)
b.save(out/'lamina_fusion.png')
for j in range(4):b.crop((0,280*j,300,280*j+280)).resize((1200,1120),0).save(str(r.parent/f'qa_fus{j}.png'))


