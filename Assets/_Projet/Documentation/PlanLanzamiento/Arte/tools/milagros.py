from PIL import Image, ImageDraw, ImageFilter, ImageChops, ImageEnhance, ImageFont
from math import sin,pi
from pathlib import Path
import tiendas as t
from tiendas import rail,bead,oval,line,poly,k,gold,steel,wood
out=Path(__file__).resolve().parents[1]/'Candidatos/Milagros'
out.mkdir(exist_ok=True)
def small():
    n=t.im.width//4
    return t.im.resize((n,n),Image.Resampling.LANCZOS)
def star(x,y,r):
    for c,a in [('d98328',r),('fff58d',r*.83),('ffffff',r*.54)]:
        b=a*.26
        poly(c,x-a,y,x-b,y-b,x,y-a*1.25,x+b,y-b,x+a,y,x+b,y+b,x,y+a*1.25,x-b,y+b)
def hands():
    for y,x in [(8,3),(12,1),(16,5),(21,1),(25,4)]:
        poly('e15429',x,y,19,y-2,18,y+1)
        line('ffe85b',x+1,y,18,y-1,w=.8)
    for x,y in [(8,8),(13,18)]:
        for i,(dx,dy) in enumerate([(9,-4),(12,-3),(13,-1),(11,1)]):
            for c,w in [(k,3.2),('db7044',2.3),('ffcd84',1.5)]:
                line(c,x+4,y+i*1.25-1,x+dx,y+dy,w=w)
                oval(c,x+dx,y+dy,w/2,w/2)
        poly('f3985f',x,y,x+6,y-2,x+9,y+2,x+5,y+6,x,y+6)
        line('943b32',x+1,y+6,x+5,y+6,x+10,y+2,w=1.4)
        for c,w in [(k,3.6),('ffac69',2.5),('ffe2a0',1)]:
            line(c,x+1,y+1,x+4,y-4,x+6,y-5,w=w)
        poly(k,x-3,y,x+1,y-2,x+5,y+6,x,y+8)
        poly('9abfd5',x-2,y,x+1,y-1,x+4,y+5,x,y+7)
        line('ffffff',x-1,y,x+1,y+5,w=1.6)
        bead(x+2,y+5,.8,.8)
    star(26,6,3)
def focus():
    poly(k,2,15,7,10,11,8,15,2,17,7,23,9,30,15,22,21,12,22)
    poly('e54a22',4,15,10,10,15,4,16,9,22,10,28,15,20,20,12,20)
    poly('ffbf39',5,15,12,11,15,7,17,11,22,12,27,15,17,20,12,19)
    poly('fffde0',5,15,12,12,20,12,27,15,20,18,12,18)
    bead(16,15,4.9,5,'a1ffef 35d7c2 147a95 16365b 152138')
    oval('21152a',16,15,2.5,3.6)
    oval('ffffff',14.6,13,1.2,1.2)
    poly(k,2,30,10,24,11,22,30,17,27,23,14,28,12,26,4,31)
    poly('7dadc4',12,23,29,18,25,23,15,27)
    poly('ffffff',13,23,29,18,22,22,14,25)
    line('f4ffff',15,27,25,23,29,18,w=.7)
    line('bf6031',4,29,11,24,w=2)
    line('ffc045',11,22,14,27,w=1.5)
    star(26,7,3)
def time():
    bead(16,16,13,13,'534680 413976 2b285a 181c42 101632')
    for x in (8,24):
        rail(x-1,5,x+1,27,gold)
    for s in (-1,1):
        def shape(c,a,h):
            poly(c,16-a,16+s*h,16+a,16+s*h,16+a-1,16+s*5,17,16+s,15,16+s,17-a,16+s*5)
        shape(k,6.8,10)
        shape('4096bb',6,9)
        shape('a6edf6',5,8)
        line('ffffff',12,16+8*s,13,16+5*s,15,16+3*s,w=1)
    poly('e87b23',12,10,20,10,16,16)
    line('fff8ab',12,10,20,10,w=1.3)
    line('ffaf27',16,15,16,22,w=1)
    poly('e67822',10,25,16,20,22,25)
    line('ffe655',11,24,16,20,21,24,w=1.2)
    for y in (3,25):
        rail(6,y,26,y+4,gold)
        bead(16,y+2,1.8,1.5,steel)
    for x,y,r in [(4,11,3),(27,19,3.5),(4,23,1.4),(28,7,1.6)]:star(x,y,r)
def service():
    bead(16,9,2.5,2.3)
    oval(k,16,21,12,11)
    for i,c in enumerate(['354058','577894','93b8cb','c7e8ee','ffffff']):
        oval(c,15-i*.8,20-i,10.5-i*1.7,9-i*1.6)
    poly('94bbce',4,20,28,20,28,27,4,27)
    t.d.rectangle(t.xy(1,24,31,32),(0,0,0,0))
    rail(4,19,28,22,gold)
    bead(16,23,14.5,2.8,steel)
    line('ffffff',3,22,28,22,w=1.1)
    for x,y,r in [(25,9,4),(6,7,2.3),(10,16,2),(22,27,1.8)]:star(x,y,r)
def badge(locked):
    t.start(32,32)
    if locked:
        for c,w in [(k,4),('f5b74b',2.5),('fff5ad',.9)]:
            t.d.arc(t.xy(20,15,28,26),180,360,'#'+c,round(w*4))
        rail(18,20,30,30,gold)
        oval(k,24,24,1.5,1.5)
        line(k,24,24,24,28,w=1.6)
    else:
        for c,x,y,r in [(k,25,25,5),('1975b5',25,25,4),('57ddff',24.5,24,3),('ffffff',23,24,1)]:
            poly(c,x-r,y,x+.6,y-2*r,x+r,y)
            oval(c,x,y,r,r)
def frame():
    t.start(48,48)
    for i in range(4):
        rail(3,1,45,7,wood,True)
        line('ffda82',7,6,40,6,w=.65)
        for x in (13,34):
            line('692827',x-3,4,x,3,x+3,4,w=.8)
        bead(24,4,2.5,2)
        t.im=t.im.transpose(Image.Transpose.ROTATE_90)
        t.d=ImageDraw.Draw(t.im)
    for x in (4,43):
        for y in (4,43):
            bead(x,y,3.4,3.4)
            bead(x,y,1.5,1.5,steel)
            line(k,x-1,y+1,x+1,y-1,w=.6)
    return small()
sheet=Image.new('RGBA',(740,745),'#182036')
d=ImageDraw.Draw(sheet)
def put(pic,x,y,z):
    sheet.alpha_composite(pic.resize((pic.width*z,pic.height*z),Image.Resampling.NEAREST),(x,y))
for i,label in enumerate(['BASE','ACTIVO','FATIGA','BLOQUEADO']):
    d.text((153+i*150,14),label,'#ffd88a',font_size=16)
for j,(name,fn) in enumerate(zip(['manos_rapidas','enfoque_total','tiempo_lento','servicio_impecable'],[hands,focus,time,service])):
    t.start(32,32)
    fn()
    base=t.im.copy()
    a=base.getchannel('A')
    d.multiline_text((10,82+136*j),name.replace('_','\n').upper().replace('RAPIDAS','RÁPIDAS'),'#ffe4ad',**({'font':ImageFont.truetype('arial.ttf',15)} if j==0 else {'font_size':15}))
    for i,suffix in enumerate(['','_active','_fatigue','_locked']):
        t.im=base.copy()
        if i==1:
            edge=ImageChops.subtract(a,a.filter(ImageFilter.MinFilter(11)))
            t.im.paste('#ffd343',(0,0,128,128),edge)
            t.im.putalpha(a)
        if i>=2:
            bg=ImageEnhance.Color(base).enhance(.14)
            if i==3:
                bg=Image.new('RGBA',base.size,'#494462')
                bg.putalpha(a)
            badge(i==3)
            t.im=Image.alpha_composite(bg,t.im)
        pic=small()
        put(pic,133+i*150,42+j*136,4)
        pic.save(out/('miracle_'+name+suffix+'.png'))
f=frame()
f.save(out/'miracle_button_frame.png')
put(f,10,590,3)
strip=Image.new('RGBA',(192,32))
for i in range(6):
    t.start(32,32)
    for j in range(14):
        u=(i/6+j*.377)%1
        x=16+(-1)**j*(10+sin(6*pi*u+j)*2.4)
        y=28-u*24
        r=sin(pi*u)*(1.2+j%3*.5)
        if r>.15:star(x,y,r)
    glow=t.im.filter(ImageFilter.GaussianBlur(5))
    t.im=Image.alpha_composite(glow,t.im)
    strip.paste(small(),(32*i,0))
strip.save(out/'miracle_aura_sheet.png')
put(strip,160,612,3)
sheet.save(out/'miracle_contact_sheet.png')
