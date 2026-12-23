from pathlib import Path
from PIL import Image,ImageDraw,ImageOps
import re,collections,numpy as np,csv,sys
R=Path('Reports/L4_12/FRAMES')
A=Path('Assets/_Projet')
D=A/'Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix'
F=collections.defaultdict(list)
for n,k,i in re.findall(r'\| \[(\w+)\].*? \| (\w+) \| (\d+) .*?\| (?:Alta|Media) \|',(R/'AUDITORIA_FRAMES.md').read_text(encoding='utf8')): F[n,k].append(int(i))
def src(n,k):
 return next((A/'Generated/CharacterSprites'/n).rglob(f'movimientos_{k}_reconstructed.png'))
def box(i):
 x=i%4*128;y=i//4*128
 return x,y,x+128,y+128
def cells(p):
 im=Image.open(p).convert('RGBA')
 assert im.size==(512,2048)
 return [im.crop(box(i)) for i in range(64)]
def grid(rows,path,w):
 out=Image.new('RGB',(105+w*max(len(l) for n,l in rows),w*len(rows)),'#bdcbd3')
 for y,(n,l) in enumerate(rows):
  ImageDraw.Draw(out).text((0,y*w),n,fill='black')
  for j,f in enumerate(l):
   f=f.resize((w,w));out.paste(f,(105+w*j,y*w),f)
 out.save(path)
if len(sys.argv)>1:
 rows=[]
 for (n,k),ids in F.items():
  a=cells(src(n,k))
  ix=([0,8,16,17,18,19,20,21,24,28,29,30,36,56,60,61] if k!='extended' else [8,13,20,21,22,23,*range(24,32),58,62])
  rows.append((n+' '+k,[a[i] for i in ix]))
 grid(rows,R/'vista17.png',57)
 quit()
def bb(f):return f.getchannel('A').point(lambda v:255*(v>100)).getbbox()
def fit(f,top,bottom=122):
 x,y,r,b=bb(f);s=(bottom-top)/(b-y)
 w=round(128*s)
 g=Image.new('RGBA',(128,128))
 g.paste(f.crop((0,y,128,b)).resize((w,bottom-top),Image.Resampling.LANCZOS),((128-w)//2,top))
 return g
def ground(f):return fit(f,122-bb(f)[3]+bb(f)[1])
def measure(paths):
 tool=Path('Reports/Dispatch/tools/medir_idle.py').resolve()
 code=tool.read_text(encoding='utf8').replace('Image.open(str(m)[:-5])','Image.open(paths.get(Path(str(m)[:-5]),str(m)[:-5]))').replace('frames.append(can)','frames.append(can); index[anim.parts[-3],anim.parts[-2],anim.stem].append((Path(str(m)[:-5]), (H-y-h)//128*4+x//128))')
 code=code.replace('ROOT / "Assets/_Projet"','ROOT / "Assets/_Projet/Generated/CharacterSprites"').replace('guid_path = {}','guid_path = {}').replace('return guid_path.get(guid)', 'return guid_path.get(guid) or rawmeta.get(guid)')
 rawmeta={re.search(r'^guid: (\w+)',p.read_text(),re.M)[1]:p for p in (A.resolve()/'Art/Characters').rglob('movimientos*.png.meta')}
 index=collections.defaultdict(list)
 env=dict(__file__=str(tool),paths=paths,index=index,rawmeta=rawmeta)
 exec(code.split('w = csv.writer')[0],env)
 return index,env['out']
sus=[tuple(l.split()[:3]) for l in (R/'idle/sospechosos.txt').read_text().splitlines() if l.strip()]
def cap(f,donor,depth,target,side=False):
 # Recuperar el borde superior desde otra pose, ajustado al ancho del corte
 y=bb(f)[1];t=bb(donor)[1]
 def span(g,j):
  a=np.where(np.array(g)[j:j+3,:,3].max(0)>100)[0]
  if side:a=a[(a>37)&(a<91)]
  return int(a.min()),int(a.max()+1)
 l,r=span(f,y+1);u,v=span(donor,t+depth)
 patch=donor.crop((u-3,t-1,v+3,t+depth+2)).resize((r-l+6,depth+3),Image.Resampling.LANCZOS)
 g=Image.new('RGBA',(128,160));g.paste(f,(0,32))
 g.paste(patch,(l-3,32+y-depth))
 return fit(g,target)
def breath(f):
 # Elevar un píxel el torso sin desplazar las piernas
 g=f.copy();j=int(f.height*.62)
 g.paste(f.crop((0,1,f.width,j+1)),(0,0))
 return g
def fix(n,k,i,a):
 f=a[i];mirror=ImageOps.mirror
 if k=='extended':
  if n=='diego_serena' and i==29:return a[25],'salto derecho 25'
  if n=='sebas' and i==29:return fit(a[26],bb(a[26])[1]+12,112),'perfil 26 en ascenso'
  if n=='sebas' and i in [20,22,23]:
   return fit(a[21],122-[0,10,22,0][i%4]-(bb(a[21])[3]-bb(a[21])[1]),122-[0,10,22,0][i%4]),'espalda 21, vuelo ajustado'
  if n in ('zack','sebas') and 28<=i<=31:
   return a[i-4],'perfil de salto original'
  if n=='seba':
   if i==11:return a[8],'perfil izquierdo 8'
   g=mirror(f)
   g.paste(a[56].crop((0,0,128,44)),(0,0))
   return g,'gesto reflejado con gorra original 56'
  if n=='sebas' and i in (57,59):return a[58],'gesto 58'
  if i^4 in F[n,k] and n not in ('zack','sebas'):return a[i^4],'intercambio de fases'
  return mirror(a[i^4] if n in ('alex','andres_arica','conny','amaro') else f),'reflejo de perfil'
 if n=='duvan' and i>=24:
  g=mirror(ground(a[16]))
  return (breath(g) if i in (25,26) else g),'perfil y respiraci?n 1 px'
 if n=='alex' and i>=24:return mirror(f),'reflejo sin insignia visible'
 if n in ('alex','duvan','tomas') and i<32:
  return mirror(a[i^8]),'reflejo de la misma acción'
 if n=='seba':return a[i-1],'perfil anterior sin invertir gorra'
 if n=='sebas':return a[i+1],'cocina derecha contigua'
 if n=='mauricio':
  if k=='rnchef':return a[i^8],'intercambio de fases'
  if k=='rbchef':return a[58],'plato 58'
  if i==13:return cap(f,a[8].crop((0,19,128,128)),7,17),'pelo y apoyo'
  if 36<=i<=39:f=f.crop((0,0,128,116))
  if i<40:return cap(f,a[24] if i<32 else a[8].crop((0,19,128,128)),8,15 if i<32 else 16),'coronilla y escala'
 if n=='lucas' and i<32:return a[i^8],'intercambio de marchas'
 if n in ('lucas','elena') and i>=60:return cap(f,a[0],9,4,True),'coronilla frontal'
 if n in ('elena','marina','sofia') and 20<=i<32:
  return cap(f,a[40 if i<24 else 44],10 if i<24 else 15,16),'coronilla de perfil y escala'
 if n=='sofia':return cap(a[18 if i!=17 else 19],a[40],6,19),'corona y perfil limpio'
 if n=='amelia' and i>=28:return cap(f,a[24],4,17),'copa del sombrero'
 if n in ('bruno','nico','tori'):
  return fit(f,dict(bruno=24,nico=17,tori=19)[n]),'escala y apoyo'
 return ground(f),'apoyo'
def save(n,k,p,rects,updates,methods,idle=False):
 folder=(D/'idle' if idle else D)/n;folder.mkdir(parents=True,exist_ok=True)
 dest=folder/p.name
 orig=Image.open(p).convert('RGBA');g=orig.copy()
 changes=[]
 for i,f in sorted(updates.items()):
  if orig.crop(rects[i]).tobytes()!=f.tobytes():
   changes.append(i);g.paste(f,rects[i])
 assert changes,(n,k)
 g.save(dest)
 check=Image.open(dest).convert('RGBA')
 assert check.size==orig.size
 for i in changes:
  assert check.crop(rects[i]).tobytes()==updates[i].tobytes()
  check.paste(orig.crop(rects[i]),rects[i])
 assert check.tobytes()==orig.tobytes()
 cols=4;w=128;h=max(128,max(b-y for x,y,r,b in rects.values()))
 ids=sorted(set(i//4*4+j for i in changes for j in range(4)))
 qa=Image.new('RGB',(w*4,(h+17)*len(ids)//2),'#c3cfd7')
 for j,i in enumerate(ids):
  for t,img in enumerate([orig,g]):
   f=img.crop(rects[i]);x=j%4*w;y=(j//4*2+t)*(h+17)
   d=ImageDraw.Draw(qa);d.text((x+4,y),('Antes ' if not t else 'Después ')+str(i)+(' *' if i in changes else ''),'#242530')
   y+=16;floor=y+(121 if h==128 else h-1)
   d.line((x,floor,x+127,floor),'red')
   qa.paste(f,(x+(128-f.width)//2,y+h-f.height),f)
 qa.save(folder/('qa_'+k+'.png'))
 preview.append((n+' '+k,[g.crop(rects[i]) for i in changes]))
 status='REQUIERE_DECISION' if (n,k) in [('sebas','extended'),('zack','extended'),('elena','rnormal'),('seba','extended')] else 'LISTO'
 report.append(f"| {n} | [{p.name}]({dest.relative_to(D).as_posix()}) | {', '.join(map(str,changes))} | {', '.join(sorted(set(methods)))} | {status} |")
 paths[p.resolve()]=dest
 return dest
paths={};report=[];preview=[]
rect={i:box(i) for i in range(64)}
for (n,k),ids in F.items():
 p=src(n,k);a=cells(p)
 pairs={i:fix(n,k,i,a) for i in ids}
 save(n,k,p,rect,{i:f for i,(f,m) in pairs.items()},[m for f,m in pairs.values()])
grid(preview,R/'resultado17.png',63)
print(len(F),sum(map(len,F.values())))

base_count=len(report)
preview=[]
jobs=collections.defaultdict(list)
for n,outfit,clip in sus:
 jobs[n,dict(Normal='rnormal',ChefWhite='rbchef',ChefBlack='rnchef')[outfit]].append(clip)
for (n,k),clips in jobs.items():
 raw=n=='amaro'
 p=A/'Art/Characters/Friends/amaro/movimientos_rnormal.png' if raw else src(n,k)
 a=Image.open(paths.get(p.resolve(),p)).convert('RGBA')
 boxes=rect
 if raw:
  tool=Path('Reports/Dispatch/tools/medir_idle.py').resolve()
  env=dict(__file__=str(tool));exec(tool.read_text(encoding='utf8').split('out = []')[0],env)
  boxes={i:(x,2048-y-h,x+w,2048-y) for i,(x,y,w,h,pv) in enumerate(env['rects'](Path(str(p)+'.meta')).values())}
 updates={i:a.crop(boxes[i]) for i in F.get((n,k),[])}
 for clip in clips:
  j=dict(Idle_Left=16,Idle_Right=24,Idle_Up=8,Idle_Down=0)[clip]
  ref=j
  if raw:ref=2 if j else 0
  if n=='erin':ref=10
  if n=='mauricio' and k=='rnormal' and j==16:ref=17
  if n=='marina':ref=9
  if n=='belial':ref=25
  if n=='duvan':ref=16
  f=a.crop(boxes[ref])
  if n=='mauricio' and k=='rnormal' and j==24:
   g=Image.new('RGBA',f.size);g.paste(f.crop((0,0,128,118)));f=g
  if raw:
   w=min(boxes[i][2]-boxes[i][0] for i in range(j,j+4))
   h=boxes[j][3]-boxes[j][1]
   f=f.resize((w,h),Image.Resampling.LANCZOS)
  else:f=ground(f)
  for i in range(j,j+4):
   g=breath(f) if i%4 in (1,2) else f
   if raw:
    out=Image.new('RGBA',a.crop(boxes[i]).size);out.paste(g);g=out
   updates[i]=g
 save(n,k,p,boxes,updates,clips+['respiración 1 px']+(['incluye base'] if (n,k) in F else []),True)
grid(preview,R/'reposos17.png',53)
idx,out=measure(paths)
with (R/'idle/idle_despues.csv').open('w',newline='',encoding='utf8') as fp:
 w=csv.writer(fp);w.writerow('personaje atuendo clip frames centroide_px bbox_px cambio_pct'.split());w.writerows(out)
print(len(out),len(jobs),[o for o in out if o[:3] in sus and (o[4]>=2 or o[6]>=10)])
(R/'tablas17.txt').write_text('\n'.join(report),encoding='utf8')
before,after=[{tuple(row[:3]):row[4:] for row in list(csv.reader(open(R/'idle'/f)))[1:]} for f in ['idle_movimiento.csv','idle_despues.csv']]
assert before.keys()==after.keys() and len(after)==376
assert all(float(after[t][0])<2 and float(after[t][2])<10 for t in sus)
mx=[max(float(after[t][i]) for t in sus) for i in range(3)]
extra=sum(float(v[0])>=2 or float(v[2])>=10 for v in after.values())
prefix='../../../'+D.as_posix()+'/'
header='| Personaje | Hoja | Celdas cambiadas | Método | Estado |\n|---|---|---|---|---|'
lines=(R/'tablas17.txt').read_text(encoding='utf8').splitlines()
assert len(lines)==65
links=[]
for j,line in enumerate(lines):
 dest=re.search(r'\]\(([^)]+)\)',line)[1]
 n=Path(dest).parent.name;k=Path(dest).stem.split('_')[1]
 qa=Path(dest).with_name('qa_'+k+'.png')
 assert (D/qa).is_file()
 if j<37:assert list(map(int,line.split('|')[3].split(',')))==F[n,k]
 links.append(line.replace(']('+dest+')',']('+prefix+dest+') · [QA]('+prefix+qa.as_posix()+')').replace('| bruno |','| bruno |').replace('LISTO','REQUIERE_DECISION' if n=='bruno' else 'LISTO'))
md=f"""# FRAMES_FIX · 17 de diciembre de 2026

37 hojas cubren las 202 celdas de gravedad alta o media. Otras 28 hojas contienen los 35 reposos solicitados. **Si una hoja aparece en ambas tablas, usar la versión de idle**. Incluye los cambios de la primera tabla. Todos los índices empiezan en cero. El asterisco en la tira indica diferencia frente al original.

Pillow verificó los 65 PNG tras guardarlos. Se comprobó el tamaño y se restituyeron en memoria únicamente los rectángulos declarados para comparar todos los bytes RGBA contra el original, incluida la transparencia. No se integraron cambios ni se ejecutó Unity. LISTO indica candidato para revisión visual.

## Decisiones pendientes

- Bruno conserva el 28 intacto por quedar fuera del listado. Su coronilla está en Y=31 y la mediana de la fila en Y=23,5. Los tres pasos corregidos usan Y=24. Queda un salto de 7 px al entrar o salir del 28. Decidir si se autoriza incluirlo.
- Elena recupera pelo de otras poses. Revisar las manos de celebración, cuyos extremos faltan en la fuente. No se dibujaron dedos nuevos.
- Seba conserva la gorra de 56 sobre los gestos de conversación. Revisar la unión y el emblema.
- Sebas reutiliza la espalda de 21 en tres alturas y el perfil de 26 para el ascenso. El 25 frontal queda intacto por estar fuera de la lista. Revisar la repetición del gesto 58.
- Zack reutiliza el salto de perfil para sustituir el frontal. Revisar la perspectiva de tres cuartos de las fases en vuelo.

## Alta y media

{header}
"""+'\n'.join(links[:37])+f"""

## Reposos acumulados

{header}
"""+'\n'.join(links[37:])+f"""

## Medición anclada al pivote

Los 35 cumplen ambos objetivos. Máximos de {mx[0]} px de centroide, {int(mx[1])} px de caja y {mx[2]} % de cambio. Se mantiene una pose con una elevación de un píxel en el torso durante los dos cuadros intermedios. Esto reduce la variedad de gestos y parpadeos. Amaro usa la hoja original de 1365 × 2048, índices según el orden de los rectángulos del metadato, con 0 de frente y 2 de espalda como fuentes. Las demás hojas miden 512 × 2048.

[Antes](idle/idle_movimiento.csv) · [Después](idle/idle_despues.csv) · [Generador y comprobación](fix17.py). Se ejecutó el cálculo de [medir_idle.py](../../Dispatch/tools/medir_idle.py) en memoria con lectura de PNG redirigida a candidatos y búsqueda acotada de metadatos. Se cotejaron los mismos 376 clips. El porcentaje mide la diferencia máxima de silueta respecto del primer cuadro con alfa superior a 100. Otros {extra} clips fuera de la selección siguen fuera del objetivo estricto. Duván también recibió respiración en los dos perfiles derechos de chef corregidos por dirección.

| Personaje | Atuendo | Clip | Centroide px | Caja px | Cambio % |
|---|---|---|---|---|---|
"""
for t in sus:
 md+='| '+' | '.join([*t,*[x+' → '+y for x,y in zip(before[t],after[t])]])+' |\n'
(R/'FRAMES_FIX.md').write_text(md,encoding='utf8')
print(mx,extra,after['belial','ChefWhite','Idle_Right'],after['seba','Normal','Idle_Left'])
