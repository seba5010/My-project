from PIL import Image,ImageDraw,ImageFilter
import numpy as np
from pathlib import Path
import math
out=Path(__file__).resolve().parent
src=out/'fuentes'
src.mkdir(exist_ok=True)
def save(im,p):
 with p.open('xb') as f:im.save(f,'PNG')
def new(w,h):return Image.new('RGBA',(w,h))
def scale(im,w,h):return im.resize((w,h),0)
def grad(t,c):
 cs=np.array([list(bytes.fromhex(s)) for s in c.split()])
 return Image.fromarray(np.stack([np.interp(t,np.linspace(0,1,len(cs)),v) for v in cs.T],-1).astype('uint8')).convert('RGBA')
def mask(im):return Image.new('L',im.size)
def shine(im,x,y,r):
 d=ImageDraw.Draw(im)
 for i in range(-r,r+1):
  a=abs(i)
  b=int((r-a)**3/r**2)
  d.line((x-b,y+i,x+b,y+i),'#fffce3' if a<r*.65 else '#ffe695')
def duck(back=False):
 im=new(48,44)
 d=ImageDraw.Draw(im)
 def e(box,c):d.ellipse(box,'#'+c)
 def p(points,c):d.polygon(points,'#'+c)
 for b,c in [((10,1,36,28),'49210c'),((11,2,35,27),'ce6206'),((11,2,34,25),'ffa509'),((12,3,33,22),'ffda17'),((14,3,31,17),'fff351')]:e(b,c)
 e((18,4,24,5),'ffffda');e((16,6,18,7),'ffffce')
 for k,c in enumerate(['49210c','cb5d08','f48b00','ffb407','ffdd17']):
  i=k
  e((3+i//2,19+i,42-i,42-i*2),c)
  p([(28,27),(40,24+i),(46-i,19+i*2),(45-i,30),(39-i,36-i),(27,35-i)],c)
 e((9,23,32,34),'ffe522')
 if back:
  e((12,20,34,30),'ffce0c');e((15,21,31,26),'ffdf18')
  p([(12,31),(23,36),(34,31),(25,39),(20,39)],'ea8502')
  p([(14,31),(23,25),(32,31),(24,36),(21,36)],'fff14c')
  d.arc((8,6,38,17),0,180,'#151324',3)
 else:
  p([(18,27),(27,26),(38,24),(36,31),(30,36),(22,36),(18,33)],'e37a04')
  p([(18,28),(25,25),(31,26),(37,24),(34,30),(29,34),(22,34),(18,32)],'ffbb05')
  e((18,25,31,32),'ffdd18');e((20,26,27,27),'fff989')
  p([(11,16),(17,17),(21,20),(18,24),(11,25),(2,22),(1,19),(8,19)],'672009')
  p([(11,17),(17,18),(19,20),(13,22),(4,21),(3,20),(9,20)],'ff7313')
  d.line((9,20,13,18),'#ffcf4b');d.line((11,23,16,23),'#f64d0a')
  d.line((9,10,35,11),'#171321',3)
  for x,w in [(9,8),(19,11)]:
   d.rounded_rectangle((x,10,x+w,17),3,'#0b0a18')
   d.rounded_rectangle((x+1,11,x+w-1,15),2,'#293250')
   d.line((x+2,14,x+5,11),'#82b3d6',2)
   d.point((x+4,11),'white')
   d.line((x+6,14,x+8,12),'#526480')
 return im
font=dict(B='1e11111e11111e',A='0e11111f111111',N='11191915131311',C='0f10101010100f',O='0e11111111110e',P='1e11111e101010',T='1f040404040404',I='1f04040404041f',M='111b1515111111')
font.update(dict(zip('501* ',['1f10101e01011e','0e11111111110e','040c040404040e','0004150e150400','00'*7])))
def label(s,k=1,g=1):
 a=Image.new('L',((5+g)*len(s)-g,7))
 for i,ch in enumerate(s):
  for y,v in enumerate(bytes.fromhex(font[ch])):
   for x in range(5):
    if v&(16>>x):a.putpixel(((5+g)*i+x,y),255)
 return scale(a,a.width*k,7*k)
gold='773711 d88624 ffc74c fffbb3 ffc24a a64f14 ffdb6c fff9bb'
def base():
 im=new(320,200);y,x=np.indices((200,320))
 for i,c in enumerate(['583219',None,'855020','14233d']):
  m=mask(im);ImageDraw.Draw(m).rounded_rectangle((i,i,319-i,199-i),15-i,255)
  im.paste(grad(((x+y*.7)%157)/157,gold) if c==None else '#'+c,(0,0,320,200),m)
 m=mask(im);d=ImageDraw.Draw(m)
 for j in range(9):
  for i in range(12):
   u=i*32+(j%2)*16-16;v=j*24-14
   for r in range(5,22,4):d.arc((u-r,v-r,u+r,v+r),218,322,95)
 for i in range(21):
  d.line([(a,int(103+27*math.sin(a/52+i*.067)+i*3)) for a in range(320)],140)
 for i in range(6):
  u=220+i*27;v=48-i*6
  for j in range(17):
   t=j*2;w=int(8*math.sin(j*.18))
   d.line((u+t-w,v-t-w,u+t,v-t+4,u+t+w,v-t+w),155)
  d.line((u-4,v+8,u+33,v-31),190)
 t=.12+.55*np.exp(-((x-46)/108)**2-((y-21)/86)**2)+.37*np.exp(-((x-305)/86)**2-((y-140)/60)**2)+.10*np.cos((x+y*.65)/29)+np.array(m)/1480
 clip=mask(im);ImageDraw.Draw(clip).rounded_rectangle((3,3,316,196),12,255)
 im.paste(grad(t,'030715 09132b 112544 193958 305475'),(0,0),clip)
 return im
def title(im):
 m=mask(im);d=ImageDraw.Draw(m)
 d.polygon([(142,63),(107,63),(97,73),(97,112),(107,122),(142,122),(142,106),(115,106),(113,104),(113,81),(115,79),(142,79)],255)
 d.polygon([(150,63),(199,63),(199,78),(183,78),(183,122),(166,122),(166,78),(150,78)],255)
 d.polygon([(207,122),(207,63),(224,63),(238,87),(252,63),(269,63),(269,122),(253,122),(253,90),(241,111),(235,111),(223,90),(223,122)],255)
 y,x=np.indices((200,320))
 for i,c in [(6,'#020615'),(4,'#703210'),(2,'#b0651a'),(0,'#fff4a3')]:im.paste(c,(0,i,320,i+200),m.filter(ImageFilter.MaxFilter(3)))
 inner=m.filter(ImageFilter.MinFilter(7))
 a=np.array(m).astype(int)
 b=np.roll(a,(3,3),(0,1))-np.roll(a,(-3,-3),(0,1))
 im.paste(grad(.46-b/600,'fffddb ffd45b c27013 85410c'),(0,0),m)
 t=(y-63)/59+.035*np.sin(x/25)
 im.paste(grad(t,'fffaca ffd55b ffea8a fffdd7 fdd154 b96613 ef9b1b ffd94f fff9ad'),(0,0),inner)
 for x,y,r in [(110,64,7),(184,79,4),(252,65,6),(135,108,4),(265,121,5)]:shine(im,x,y,r)
def front():
 im=base()
 im.alpha_composite(duck(),(16,8))
 y,x=np.indices((200,320))
 m=label('BANCO PATITO',2,2)
 im.paste('#010615',(69,26,69+m.width,40),m)
 im.paste(grad((y[:14,:m.width])/13,'fffef3 fff2bd f1bb56'),(69,25),m)
 title(im)
 d=ImageDraw.Draw(im)
 m=mask(im);ImageDraw.Draw(m).rounded_rectangle((21,77,59,106),5,255)
 d.rounded_rectangle((20,76,60,108),6,'#030618')
 im.paste(grad(((x+y*.74)%51)/51,gold),(0,0),m)
 for a in [[(21,86),(32,86),(36,81),(36,77)],[(21,97),(32,97),(36,102),(36,106)],[(59,86),(48,86),(44,81),(44,77)],[(59,97),(48,97),(44,102),(44,106)],[(32,86),(32,97)],[(48,86),(48,97)],[(36,81),(44,81)],[(36,102),(44,102)]]:
  d.line([(u+1,v+1) for u,v in a],'#fff3a4');d.line(a,'#623c15')
 for r in (5,10,15,20):d.arc((64-r,91-r,64+r,91+r),-38,38,'#ffdf81',2)
 m=Image.new('L',(214,14))
 for i,s in enumerate(['5010','****','****','0000']):m.paste(label(s,2),(i*56,0))
 for v,c in [(148,'#010211'),(147,'#f7f6df')]:im.paste(c,(21,v,21+m.width,v+14),m)
 d.rectangle((20,168,185,185),'#09152c')
 pts=[(247,155),(258,157),(259,143),(271,151),(279,136),(287,151),(299,143),(300,157),(311,155),(302,168),(286,176),(283,183),(275,183),(272,176),(256,168)]
 pts=[(a-3,b) for a,b in pts]
 m=mask(im);ImageDraw.Draw(m).polygon(pts,255)
 im.paste('#050924',(0,2,320,202),m.filter(ImageFilter.MaxFilter(3)))
 im.paste(grad(((x*2+y)%43)/43,'fff6ae 69ffff ffffff f89aff'),(0,0),m)
 im.paste(grad(((x*2+y+2*np.sin(y)+3*(x%3))%49)/49,'477dd1 84ffff fffdab f095ef 9076fd 477dd1'),(0,0),m.filter(ImageFilter.MinFilter(5)))
 for a,b in [(261,151),(276,142),(291,151)]:d.line((276,174,a,b),'#ffffff')
 shine(im,284,153,4)
 return scale(im,640,400)
def reverse():
 im=base();d=ImageDraw.Draw(im)
 for i in range(44):
  k=int(8+15*math.exp(-((i-8)/7)**2)+i%2*3)
  d.line((3,24+i,316,24+i),(k,k+1,k+5))
 d.rectangle((21,86,230,116),'#fff4db')
 d.rounded_rectangle((236,86,298,116),3,'#c9d6e0','#ffdc76')
 im.paste('#12192e',(250,94,284,108),label('000',2))
 im.alpha_composite(scale(duck(True),36,33),(254,144))
 return scale(im,640,400)
def icon():
 im=new(96,64);d=ImageDraw.Draw(im)
 d.rounded_rectangle((0,0,95,63),6,'#dfab52')
 m=mask(im);ImageDraw.Draw(m).rounded_rectangle((1,1,94,62),5,255)
 im.paste(scale(base().crop((8,8,312,192)),96,64),(0,0),m)
 im.alpha_composite(scale(duck(),34,31),(3,16))
 m=label('CTM',3)
 im.paste('#8a400a',(40,23,91,44),m)
 y,x=np.indices((21,51))
 im.paste(grad(y/20,'fff8c2 ffc146 fff9af e88c19 ffe679'),(40,21),m)
 return im
def logo():
 im=new(64,64);y,x=np.indices((64,64))
 for i,c in [(0,'#482310'),(1,'#ac5308'),(3,None),(6,'#854009'),(7,'#fff2a1'),(8,None)]:
  m=mask(im);ImageDraw.Draw(m).ellipse((i,i,63-i,63-i),255)
  im.paste(c or grad((x+y)/127,gold) if i<8 else grad(y/64,'080917 184061 09152a'),(0,0,64,64),m)
 im.alpha_composite(duck(),(8,10))
 shine(im,12,12,5);shine(im,53,49,3)
 return scale(im,128,128)
def sheet(items):
 y,x=np.indices((860,1280));rng=np.random.default_rng(32)
 v=y%172
 w=y+3*np.sin(x/103+y/31)+1.3*np.sin(x/33+y/14)
 t=.45+.09*np.sin(w*.42)+.042*np.cos(w*1.3)+.03*np.sin(w*3)+rng.normal(0,.032,x.shape)+.13*np.cos(x/420)-.24*(y/860)
 t[v<4]=0;t[v==5]+=.26
 im=grad(t,'130d12 28171a 43272a 69412f 885636')
 for a,u,b,ang in zip(items,[63,596,164,374],[80,415,624,588],[7,-4,0,0]):
  p=a.rotate(ang,Image.Resampling.BICUBIC,expand=True)
  s=mask(im);s.paste(p.getchannel('A'),(u+7,b+16))
  im.paste('#0e070c',(0,0,1280,860),s.filter(ImageFilter.GaussianBlur(13)))
  im.alpha_composite(p,(u,b))
 return im
items=[front(),reverse(),icon(),logo()]
items.append(sheet(items))
names=['tarjeta_ctm','tarjeta_ctm_reverso','tarjeta_ctm_icono','logo_banco_patito','lamina_tarjeta']
for im,name in zip([duck(),duck(True),base()],['patito','espaldas','relieve']):save(im,src/(name+'.png'))
for im,name,size in zip(items,names,[(640,400),(640,400),(96,64),(128,128),(1280,860)]):
 path=out/(name+'.png')
 save(im,path)
 with Image.open(path) as a:
  assert a.mode=='RGBA' and a.size==size and a.tobytes()==im.tobytes()
  alpha=np.array(a)[:,:,3]
  assert np.all(alpha[[0,-1],:][:,[0,-1]]==(255 if name==names[-1] else 0))
  print(name,a.size,np.unique(alpha))
assert len(items[0].crop((40,336,370,372)).getcolors())==1
