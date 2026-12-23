from PIL import Image,ImageDraw,ImageColor
import math,random
base=Image.open('Assets/_Projet/Art/Kitchen/BasicPack/waste_bin.png')
out=Image.new('RGBA',base.size)
ink='#181e2c'
steel=['#354058','#727f93','#d1e0e6','#ffffff','#c4d4dc','#8395ac','#61758b','#39495f','#788da2','#26364a']
def grad(x):
 t=min(.999,max(0,x))*(len(steel)-1)
 a=int(t)
 return tuple(round(l+(h-l)*(t-a)) for l,h in zip(ImageColor.getrgb(steel[a]),ImageColor.getrgb(steel[a+1])))
for k in range(4):
 im=Image.new('RGBA',(80,84));d=ImageDraw.Draw(im)
 e=d.ellipse;r=d.rectangle;l=d.line
 e((1,68,78,81),(18,20,34,65));e((9,68,70,79),(17,18,31,147))
 e((10,58,69,77),ink);r((10,55,69,69),ink)
 e((11,57,68,74),'#485364');e((12,58,67,72),'#111625')
 for x in range(11,69):
  u=(x-11)/57;h=int(8*math.sqrt(max(0,1-(2*u-1)**2)))
  c=grad(u);end=63+h
  l((x,18,x,end),c)
  for j,f in [(0,.48),(-1,.8),(-2,1.08),(-4,.9)]:
   d.point((x,end+j),tuple(min(255,int(v*f)) for v in c))
  l((x,19,x,23+h),tuple(int(v*.57) for v in c))
 l((10,18,10,65),ink);l((69,18,69,65),ink)
 for x,y in [(16,39),(29,47),(53,35),(30,59)]:
  l((x,y,x+3,y),(255,255,255,255) if x<30 else '#8493a5')
 # Bolsa doblada, con pliegues bajo el aro
 d.polygon([(7,13),(72,13),(71,27),(66,26),(63,34),(58,29),(51,31),(42,30),(31,33),(18,29),(14,31),(8,25)],ink)
 for x,y in [(10,23),(15,27),(23,26),(31,30),(40,28),(50,27),(61,29),(67,23)]:
  d.polygon([(x-2,18),(x+5,19),(x,y)],'#485268')
  l((x-2,20,x,y-2),'#737c89')
 # tapa abombada, aro cromado
 e((5,7,74,25),ink);r((5,11,74,17),ink)
 for x in range(7,73):
  u=(x-7)/65;h=int(8*math.sqrt(max(0,1-(2*u-1)**2)))
  l((x,12,x,15+h),grad(u))
 e((5,2,74,20),ink);e((7,3,72,18),'#edf6fa');e((9,4,71,17),'#8196aa')
 e((11,4,66,15),'#b7cbd4');e((14,4,56,12),'#e8f3f6')
 l((15,7,33,5),'white',2);l((12,14,23,16),'white')
 if k==1:
  r((33,21,46,69),ink);r((35,24,44,67),'#546379');r((36,25,38,67),'#a6b7c7')
  r((27,16,52,24),ink);r((29,17,50,20),'#9caec2')
  for x in [31,47]:e((x,18,x+2,20),'white')
 else:
  x=[40,40,65,14][k]
  r((x-7,62,x+7,71),ink)
  d.polygon([(x-8,67),(x+8,67),(x+13,74),(x+13,79),(x-13,79),(x-13,74)],ink)
  d.polygon([(x-7,68),(x+7,68),(x+11,74),(x-11,74)],'#d9e7eb')
  r((x-10,75,x+10,76),'#687e98')
  for t in range(-6,7,3):l((x+t,69,x+t,72),'#36475a')
  if k==0:
   r((29,0,50,4),ink);l((31,1,47,1),'#8991a2')
  else:
   a=6 if k==2 else 66
   r((a,7,a+7,19),ink);e((a+1,10,a+5,14),'#96aec3')
 x=k%2*627;y=k//2*627
 box=base.crop((x,y,x+627,y+627)).getbbox()
 a,b,c,h=box
 tile=im.crop(im.getbbox()).resize((c-a,h-b),0)
 out.paste(tile,(x+a,y+b))
 assert out.crop((x,y,x+627,y+627)).getbbox()==box
print(out.getbbox(),base.getbbox())
assert out.getbbox()==base.getbbox()
out.save('Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/CocinaV2/waste_bin.png')
out.resize((336,336),Image.Resampling.LANCZOS).save('Reports/L4_12/COCINA/papelera2.png')
