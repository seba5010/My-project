from fbase import *
import uuid
out=u.parent/'KitchenMotion'
qa=a/'Documentation/PlanLanzamiento/Arte/Candidatos/AnimCoccion'
for folder in [out,qa]:
 folder.mkdir(exist_ok=True)
 m=folder.with_suffix('.meta')
 if not m.exists():m.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n')
def write(p,i,multi=False):
 i.save(p)
 m=Path(str(p)+'.meta')
 if m.exists():return
 t=Path(str(path(ids[0],'solo'))+'.meta').read_text()
 t=t.replace(t.splitlines()[1],'guid: '+uuid.uuid4().hex)
 if multi:
  sprites=[];table=[]
  for j in range(8):
   name='activo_'+str(j).zfill(2)
   num=21300000+j*2
   table.append(f'      {name}: {num}')
   sprites.append(f"""    - serializedVersion: 2
      name: {name}
      rect:
        serializedVersion: 2
        x: {w*j}
        y: 0
        width: {w}
        height: {h}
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
def animate(base,k,f):
 i=base.copy()
 d=ImageDraw.Draw(i)
 def bubble(x,y,t,water=False):
  c=('#43859e','#79d8dd','#eaffed') if water else ('#bc5525','#ffb635','#fff8ac')
  if t<2:d.point((x,y),c[t+1])
  elif t<5:
   d.line((x,y,x+1,y),c[1]);d.point((x,y-1),c[2]);d.point((x,y+1),c[0])
  elif t==5:d.point([(x-1,y-1),(x+1,y-2)],c[2])
 if k==0:
  for j,x in enumerate([3,19]):
   z=(f+4*j)%8
   dy=-1 if z in (2,4) else 0
   if dy:i.paste(base.crop((x,11,x+10,27)),(x,10))
   for b in range(9):
    bubble(x+1+b*3%8,13+b*5%7+dy,(z+b*3)%8)
 elif k==1:
  for x in (17,39):
   for y in range(10,20):
    d.line((x,y,x+1,y),'#47a7bd')
    d.point((x,y),['#c5fff4','#8ae4ea','#69ccde','#eaffff'][(y-f)%4])
   d.line((x-4,20,x+4,20),'#519bb0')
   d.line((x-2-f%2,19,x+2,19),'#a5ece8')
   for b in range(7):bubble(x-5+b*3%11,19+b%3,(f+3*b)%8,True)
 elif k==2:
  for y in range(28,38):
   for x in range(7,45):
    r,g,b,alpha=i.getpixel((x,y))
    if r>g and r>90:
     v=[0,13,32,49,57,45,24,8][f]
     d.point((x,y),(min(255,r+v),g+v//2,b+v//6,alpha))
 elif k==3:
  for y in range(15,27):
   for x in range(4,60):
    r,g,b,_=base.getpixel((x,y))
    if r>g+28 and r>110:
     v=(f*3+x//4+y//3)%8
     d.point((x,y),(min(255,r+v*8),min(238,g+v*8),b+v*2))
  # Corte dorado con marcas de hierro y gotas de grasa
  d.polygon([(15,21),(18,18),(25,18),(29,20),(27,24),(18,25),(15,24)],'#542832')
  d.polygon([(15,21),(18,18),(25,18),(28,20),(26,23),(18,24)],'#b54b2c')
  d.line([(16,21),(19,18),(24,18),(27,20)],'#ffb459')
  for x in (18,21,24):
   d.line((x,19,x+2,22),'#73332a');d.point((x+1,19),'#e57c39')
  for j,x in enumerate((16,25,42,51)):
   t=(f+3*j)%8
   if t<5:d.point((x+t//3,17-t*2),['#ff982b','#fff69b','#ffd553','#ff8937','#dc5833'][t])
   d.point((18+(t*3+j)%9,20+j%3),'#ffdc81' if t<3 else '#d97238')
  smoke=Image.new('RGBA',i.size)
  for j,x in enumerate((20,26,46)):
   for y in range(9):
    xx=x+[0,1,1,1,0,-1,-1,0][(y+f+j)%8]
    ImageDraw.Draw(smoke).line((xx,15-y,xx+1,15-y),(224,216,207,85-y*9))
  i.alpha_composite(smoke)
 else:
  dx=[0,1,0,-1,0,1,0,-1][f]
  i.paste(base.crop((1,0,63,36 if k==4 else 37)),(1+dx,0))
  for j in range(8):
   t=(f+j*3)%8
   x,y=(23+j*3,8-t) if k==4 else (22+j*3%21,33-t)
   d.point((x+dx,y),['#fff6dd','#ffcb72','#cd7633','#fff2bd'][j%4])
   if t<3:d.point((x+dx+1,y+1),'#f09a44')
 return i
plate=Image.new('RGBA',(9*68,6*70),'#453842')
for k,n in enumerate(ids[1:5]+['station_molino','station_procesador']):
 for p in sorted((u/n).glob(n+'_*.png')) if k<4 else [s/(n+'.png')]:
  base=get(p);w,h=base.size
  frames=[animate(base,k,f) for f in range(8)]
  assert len({i.tobytes() for i in frames})==8,p
  sheet=Image.new('RGBA',(w*8,h))
  for j,i in enumerate(frames):sheet.paste(i,(j*w,0))
  write(out/p.name,sheet,True)
  if k>=4 or p.stem.endswith('_solo'):
   for j,i in enumerate([base]+frames):plate.alpha_composite(i,(j*68+(68-w)//2,k*70+66-h))
plate.resize((1836,1260),0).save(qa/'lamina.png')
plate.resize((1224,840),0).save('Temp/ac.png')

