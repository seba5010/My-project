from PIL import Image,ImageDraw,ImageFilter
import numpy as np
from pathlib import Path
import math
out=Path(__file__).resolve().parent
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
 return Image.open(out.parent/'tarjeta'/'fuentes'/('espaldas.png' if back else 'patito.png')).convert('RGBA')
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
 t=.34+.47*x/319-.24*(y/199)**2+.28*np.exp(-((x-46)/95)**2-((y-14)/68)**2)+.19*np.exp(-((x+y*.68-174)/30)**2)+.07*np.cos((x+y*.65)/36)-np.array(m)/1300
 clip=mask(im);ImageDraw.Draw(clip).rounded_rectangle((3,3,316,196),12,255)
 im.paste(grad(t,'72aecb a9d8ee d0ecf7 eef7f4 fff4d9'),(0,0),clip)
 return im
def title(im):
 m=mask(im);d=ImageDraw.Draw(m)
 def block(l,t,r,b):d.rectangle((l,t,r,b),255)
 def bowl(l,t,r,b,k=5,fill=255):
  d.polygon([(l+k,t),(r-k,t),(r,t+k),(r,b-k),(r-k,b),(l+k,b),(l,b-k),(l,t+k)],fill)
 bowl(97,63,123,122,6);block(97,63,109,122)
 bowl(105,72,115,113,2,0)
 block(130,63,137,122)
 for y in (63,88,114):block(137,y,152 if y!=88 else 150,y+8)
 d.polygon([(136,53),(143,44),(153,44),(143,53)],255)
 bowl(159,63,183,93);bowl(159,90,184,122)
 block(159,63,168,122)
 bowl(167,71,175,87,2,0);bowl(167,96,176,114,2,0)
 block(191,63,207,70);block(191,115,207,122);block(195,70,203,115)
 block(214,63,237,71);block(222,71,229,122)
 bowl(243,63,269,122,6);bowl(251,72,261,113,2,0)
 y,x=np.indices((200,320))
 edge=m.filter(ImageFilter.MaxFilter(5))
 for i,c in [(5,'#7495a3'),(4,'#613513'),(2,'#bb7221')]:im.paste(c,(0,i,320,i+200),edge)
 im.paste(grad((y-60)/65,'ad6218 fff7b6 eca537 fff5a5 e3982b 9f4c0b ffc550'),(0,0),edge)
 im.paste('#ffed99',(0,0,320,200),m.filter(ImageFilter.MaxFilter(3)))
 a=np.array(m).astype(int)
 b=np.roll(a,(2,2),(0,1))-np.roll(a,(-2,-2),(0,1))
 im.paste(grad(.5-b/510,'47789c 10294b 040d22'),(0,0),m)
 im.paste(grad((y-63)/59+.035*np.sin(x/25),'102241 214971 0b2041 173e66 07142e'),(0,0),m.filter(ImageFilter.MinFilter(5)))
 for u,v,r in [(102,61,4),(183,66,3),(259,61,4),(215,72,3)]:shine(im,u,v,r)
def front():
 im=base()
 im.alpha_composite(duck(),(16,8))
 y,x=np.indices((200,320))
 m=label('BANCO PATITO',2,2)
 im.paste('#fffefa',(69,26,69+m.width,40),m)
 im.paste(grad((y[:14,:m.width])/13,'193f62 0b2141 061430'),(69,25),m)
 title(im)
 d=ImageDraw.Draw(im)
 m=mask(im);ImageDraw.Draw(m).rounded_rectangle((21,77,59,106),5,255)
 d.rounded_rectangle((20,76,60,108),6,'#030618')
 im.paste(grad(((x+y*.74)%51)/51,gold),(0,0),m)
 for a in [[(21,86),(32,86),(36,81),(36,77)],[(21,97),(32,97),(36,102),(36,106)],[(59,86),(48,86),(44,81),(44,77)],[(59,97),(48,97),(44,102),(44,106)],[(32,86),(32,97)],[(48,86),(48,97)],[(36,81),(44,81)],[(36,102),(44,102)]]:
  d.line([(u+1,v+1) for u,v in a],'#fff3a4');d.line(a,'#623c15')
 for r in (5,10,15,20):
  d.arc((64-r,91-r,64+r,91+r),-38,38,'#193956',2)
 m=Image.new('L',(214,14))
 for i,s in enumerate(['5010','****','****','1111']):m.paste(label(s,2),(i*56,0))
 for v,c in [(148,'#fffef5'),(147,'#0b2141')]:im.paste(c,(21,v,21+m.width,v+14),m)
 d.rectangle((20,168,186,186),'#eff8fa')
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
 m=Image.new('L',(53,18))
 for i,rows in enumerate(['7c66636363667c','7f60607c60607f','7e63637e63637e','7e18181818187e','7f1c1c1c1c1c1c','3e63636363633e']):
  for j,row in enumerate(bytes.fromhex(rows)):
   for k in range(7):
    if row&(64>>k):m.putpixel((i*9+k,4+j*2),255);m.putpixel((i*9+k,5+j*2),255)
 ImageDraw.Draw(m).polygon([(11,2),(13,0),(16,0),(13,2)],255)
 im.paste('#ce912e',(39,24,92,42),m)
 im.paste('#0b2446',(39,23,92,41),m)
 return im
def sheet(items):
 y,x=np.indices((860,1280));rng=np.random.default_rng(32)
 v=y%172
 w=y+3*np.sin(x/103+y/31)+1.3*np.sin(x/33+y/14)
 t=.45+.09*np.sin(w*.42)+.042*np.cos(w*1.3)+.03*np.sin(w*3)+rng.normal(0,.032,x.shape)+.13*np.cos(x/420)-.24*(y/860)
 t[v<4]=0;t[v==5]+=.26
 im=grad(t,'130d12 28171a 43272a 69412f 885636')
 for a,u,b,ang in zip(items,[28,590],[10,378],[9,6]):
  p=a.rotate(ang,Image.Resampling.BICUBIC,expand=True)
  s=mask(im);s.paste(p.getchannel('A'),(u+7,b+16))
  im.paste('#0e070c',(0,0,1280,860),s.filter(ImageFilter.GaussianBlur(13)))
  assert u+p.width<=1280 and b+p.height<=860
  if u==28:first=mask(im);first.paste(p.getchannel('A'),(u,b))
  else:assert not np.any(np.asarray(first.crop((u,b,u+p.width,b+p.height))) & np.asarray(p.getchannel('A')))
  im.alpha_composite(p,(u,b))
 return im
credit=Image.open(out.parent/'tarjeta'/'tarjeta_ctm.png').convert('RGBA')
items=[front(),reverse(),icon()]
items.append(sheet([credit,items[0]]))
names=['tarjeta_debito','tarjeta_debito_reverso','tarjeta_debito_icono','lamina_dos_tarjetas']
for im,name,size in zip(items,names,[(640,400),(640,400),(96,64),(1280,860)]):
 path=out/(name+'.png')
 save(im,path)
 with Image.open(path) as a:
  assert a.mode=='RGBA' and a.size==size and a.tobytes()==im.tobytes()
  alpha=np.array(a)[:,:,3]
  assert np.all(alpha[[0,-1],:][:,[0,-1]]==(255 if name==names[-1] else 0))
  print(name,a.size,np.unique(alpha))
assert len(items[0].crop((40,336,373,373)).getcolors())==1

