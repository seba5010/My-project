from PIL import Image,ImageDraw
from pathlib import Path
import numpy as np
q=Path(__file__).parent
root=Path('Assets/_Projet')
g=root/'Generated/CharacterSprites'
s=Path('_Drop_Archive/personajes nuevos/yisus')
src=Image.open(s/'generado/yisus_rnormal.png').convert('RGBA')
out=root/'Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/yisus'
out.mkdir(parents=True,exist_ok=True)
def portrait(t):
 b=src.copy()
 if t!='rnormal':
  white=t=='rbchef'
  p=['#14121d','#686374','#9995a5','#bab6c6','#dedce5','#f3f2f6','#fffefa'] if white else ['#0b0912','#12111a','#1b1a24','#262633','#343541','#464655','#626170']
  a=np.array(b);r,gc,bl=a[:,:,:3].astype(float).transpose(2,0,1);y,x=np.indices(r.shape);x-=250
  m=(y>=325)&(y<790)&((bl>r+5)|(bl>gc+12))&(x>65)
  from PIL import ImageFilter
  edge=np.asarray(b.getchannel('A').filter(ImageFilter.MinFilter(9)))<160
  a[m&edge,:3]=[18,16,26]
  m=m&~edge
  v=np.where(bl>r+40,bl*.71,bl*2+50)
  for j,c in enumerate([70,95,125,155,184,220]):
   a[m&(v>=c),:3]=tuple(bytes.fromhex(p[j+1][1:]))
  b=Image.fromarray(a)
  d=ImageDraw.Draw(b)
  def line(points,k,w=5):
   d.line([(x+250,y) for x,y in points],p[k] if isinstance(k,int) else k,w,joint='curve')
  def poly(points,k,edge=None):
   d.polygon([(x+250,y) for x,y in points],p[k])
   if edge!=None:line(points+[points[0]],edge)
  poly([(188,365),(210,349),(220,373),(272,371),(311,329),(339,356),(287,422),(160,440)],3,0)
  poly([(120,460),(187,370),(237,397),(324,351),(347,487),(315,643),(328,676),(345,727),(306,750),(192,780),(105,762),(133,647)],4)
  poly([(122,478),(152,558),(148,628),(189,631),(311,561),(184,654),(130,644)],3)
  poly([(301,383),(249,414),(253,583),(269,479),(322,424)],5)
  poly([(133,651),(177,670),(304,616),(185,682),(137,674)],2)
  poly([(140,693),(208,706),(325,651),(269,700),(179,728)],3)
  poly([(189,359),(208,349),(211,374),(244,384),(231,413),(195,393)],4,0)
  poly([(235,385),(302,348),(309,325),(325,341),(317,378),(252,411),(244,610),(251,641),(240,746),(156,762),(153,442)],4,1)
  poly([(157,446),(234,404),(166,484),(159,583)],5)
  poly([(158,584),(241,516),(160,608)],3)
  poly([(155,644),(244,611),(185,655)],2)
  poly([(157,674),(246,639),(171,689)],3)
  gold='#d6a668'
  line([(320,348),(308,373),(244,406),(237,599),(244,640),(234,738)],gold,4)
  line([(195,366),(201,386),(228,397)],gold,4)
  for xx,yy in [(176,458),(218,436),(174,519),(218,497),(174,580),(218,558),(174,637),(218,620),(174,709),(218,692)]:
   for dx,dy,rad,c in [(0,3,11,p[2]),(0,0,10,p[0]),(0,0,7,gold),(-2,-3,3,'#fff3ce')]:
    X=250+xx+dx;Y=yy+dy;d.ellipse((X-rad,Y-rad,X+rad,Y+rad),c)
  for x1,y1,x2,y2 in [(77,535,133,546),(359,540,466,510)]:
   poly([(x1,y1),(x2,y2),(x2,y2+31),(x1,y1+31)],3,0)
   line([(x1+4,y1+9),(x2-4,y2+9)],gold,4)
  line([(121,487),(129,530),(136,577),(135,637)],0,6)
  line([(107,759),(157,771),(219,768),(319,735)],0,7)
 b=b.crop(b.getbbox());b=b.resize((round(b.width*1416/b.height),1416),Image.Resampling.LANCZOS)
 z=Image.new('RGBA',src.size);z.paste(b,((1024-b.width)//2,60));z.save(out/f'yisus_{t}.png')
 return z
types=['rnormal','rnchef','rbchef']
preview=Image.new('RGB',(900,540),'#888888')
for j,t in enumerate(types):
 b=portrait(t).crop((262,0,762,900)).resize((300,540));preview.paste(b,(300*j,0),b)
preview.save(q/'retratos.png')
from PIL import ImageFilter
hair=src.crop((310,0,670,220))
mask=Image.new('L',hair.size)
ImageDraw.Draw(mask).polygon([(0,0),(360,0),(360,220),(252,220),(247,150),(217,145),(197,153),(191,144),(211,128),(184,122),(174,134),(175,155),(191,155),(181,168),(152,158),(149,146),(145,167),(152,179),(130,180),(104,151),(102,138),(94,143),(82,179),(80,220),(0,220)],255)
hair.putalpha(Image.fromarray(np.minimum(np.asarray(mask),np.asarray(hair.getchannel('A')))))
Y,X=np.indices((128,128))
def paint(b,i,t,ext):
 row=i//4
 direction=row%4 if ext else [0,0,1,1,2,2,3,3,0,1,2,3,0,0,0,0][row]
 if not ext and i in (53,54):direction=3
 a=np.array(b);R,G,B,A=a.astype(float).transpose(2,0,1)
 l,top,r,bot=b.getbbox()
 start=top+int((bot-top)*.38)
 cloth=(R-G>8)&(B>=G-10)&(R<151)&(R>33)&(Y>=start)&(Y<bot-18)&(A>100)
 def colors(m,values):
  a[m,:3]=np.stack([np.broadcast_to(z,R.shape) for z in values],2)[m].clip(0,255)
 colors((Y>=bot-(20 if not ext and row in (1,3,5,7) else 10))&(R>B+9)&(R>65),[R*.24,G*.29,B*.4])
 colors((Y<start)&(R<90)&(A>100),[R*1.12,G*1.11,B*1.16])
 w=np.sum(cloth,axis=1)
 cy=int(np.argmax(np.convolve(w,np.ones(11),'same')))
 cx=int(np.median(X[cloth&(abs(Y-cy)<7)])) if w.sum() else 64
 v=(R+G)*.5
 if t=='rnormal':
  colors(cloth,[v*.5,v*.54,v*.64])
  sleeve=(abs(X-cx)>np.maximum(10,6+(Y-cy+9)*.52)) if direction<2 else (abs(X-cx-(3 if direction==2 else -3))<7)
  colors(cloth&sleeve&(Y<cy+9),[v*.24,(v-26)*3.45,(v-19)*4.5])
 else:
  light=t=='rbchef'
  f=np.interp(v,[22,34,47,64,88,120],[39,130,192,226,244,254] if light else [12,21,29,43,62,84])
  colors(cloth,[f,f,f+7])
  if direction!=1:
   offset=0 if direction==0 else (-7 if direction==2 else 7)
   for dx in ([-5,5] if direction==0 else [offset]):
    colors(cloth&(X==cx+dx+1),[64,54,55] if light else [110,89,69])
    for dy in [-5,2,9,16]:
     m=cloth&((X-cx-dx)**2+(Y-cy-dy)**2<=2)
     colors(m,[49,33,24]);colors(m&(X==cx+dx),[244,194,111])
 z=Image.fromarray(a)
 if direction==0:
  skin=(R>178)&(R-B>65)&(Y<cy-7)&(abs(X-64)<14)
  if skin.any():
   fy=Y[skin].min()
   fx=int(np.median(X[skin&(Y<fy+12)]))
   if fy-top>=13:
    h=hair.resize((47,int(fy-top)+10),Image.Resampling.LANCZOS)
    z.alpha_composite(h,(fx-24,top))
    if not ext and row in (0,1,8,14,15):
     yy=int(Y[skin].max())-5
     if yy>fy+12:
      d=ImageDraw.Draw(z)
      d.line([(fx-4,yy),(fx-2,yy+2),(fx+2,yy+2),(fx+4,yy-1)],'#481f19',2)
      d.line((fx-2,yy,fx+2,yy),'#fff6e7',2)
 return z
def cell(b,i):
 x=i%4*128;y=i//4*128
 return b.crop((x,y,x+128,y+128))
summary=Image.new('RGB',(1024,512),'#94909a')
for j,t in enumerate(types+['extended']):
 ext=j==3
 base=g/'mario'
 path=base/'Extended/movimientos_extended_reconstructed.png' if ext else base/'movimientos_rnormal_reconstructed.png'
 b=Image.open(path).convert('RGBA');assert b.size==(512,2048)
 z=Image.new('RGBA',b.size)
 for i in range(64):
  old=cell(b,i);new=paint(old,i,'rnormal' if ext else t,ext)
  assert old.getbbox()[3]==new.getbbox()[3]
  z.paste(new,(i%4*128,i//4*128))
 z.save(out/('movimientos_'+t+('_reconstructed' if ext else '')+'.png'))
 strip=Image.new('RGB',(1024,256),'#aaa6ae')
 for k in range(8):
  for n,img in enumerate([b,z]):
   c=cell(img,4*k);strip.paste(c,(k*128,n*128),c)
  summary.paste(c,(k*128,j*128),c)
 for y in [122,250]:ImageDraw.Draw(strip).line((0,y,1023,y),'red')
 strip=strip.resize((3072,768),0);strip.save(q/f'comparacion_{t}.png');strip.crop((0,384,3072,768)).save(q/f'qa_strip_{t}.png')
 pairs=Image.new('RGB',(3072,1536))
 for k in range(8):
  for n in range(2):
   pairs.paste(strip.crop((384*k,384*n,384*k+384,384*n+384)),((2*(k%4)+n)*384,k//4*384))
 pairs.crop((0,0,3072,768)).save(q/f'pares_{t}.png')
 summary.paste(strip.crop((0,384,3072,768)).resize((1024,128),0),(0,j*128))
summary.save(q/'a.png')

