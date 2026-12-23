from PIL import Image, ImageDraw, ImageFont, ImageColor
from pathlib import Path
import math, random
out=Path(__file__).resolve().parent
L=Image.Resampling.LANCZOS
S=8
def rgb(c):return ImageColor.getrgb('#'+c) if isinstance(c,str) else c
def tone(c,k):return tuple(max(0,min(255,int(v*k))) for v in rgb(c))
def mix(c,b,f):return tuple(round(x+(y-x)*f) for x,y in zip(rgb(c),rgb(b)))
def pts(p):return [round(v*S) for v in p]
def poly(c,*p):d.polygon(pts(p),rgb(c))
def box(c,*p):d.rectangle(pts(p),rgb(c))
def line(c,w,*p):d.line(pts(p),rgb(c),round(w*S),joint='curve')
def dot(c,x,y,r,h=None):
    if h is None:h=r
    d.ellipse(pts((x-r,y-h,x+r,y+h)),rgb(c))
def grad(a,b,x,y,X,Y):
    for j in range(int(Y-y)):
        box(mix(a,b,j/(Y-y)),x,y+j,X,y+j+1)
def bead(c,x,y,r):
    dot(ink,x,y,r+0.6)
    for i in range(6):dot(tone(c,.54+i*.14),x-i*r*.062,y-i*r*.075,r*(1-i*.135))
    dot('fff6bb',x-r*.34,y-r*.39,r*.17)
def bush(x,y,r,c,fruit=False):
    for j in range(13):
        a=j*2.4
        X=x+math.cos(a)*r*.78;Y=y+math.sin(a)*r*.62
        dot(ink,X,Y,r*.48)
    for j in range(92):
        a=R.random()*6.28;t=R.random()**.5
        u=t*math.cos(a);v=t*math.sin(a)
        X=x+r*u;Y=y+r*.86*v
        k=.86-.27*(u+v)+R.uniform(-.19,.19)
        dot(tone(c,k),X,Y,r*.23,r*.19)
        line(tone(c,k*1.25),.85,X-1,Y,X,Y-1)
    if fruit:
        for u,v in [(-.6,-.3),(.2,-.48),(.53,.25),(-.24,.38)]:bead('ff5831',x+r*u,y+r*v,r*.21)
def roof(x,y,w,h):
    poly(ink,x+8,y-2,x+w-8,y-2,x+w+3,y+h+3,x-3,y+h+3)
    for j in range(4):
        t=j*h/4;off=8-2.5*j
        for i in range(int((w-16)/5)+1):
            X=x+off+i*(w-16)/int((w-16)/5)
            z=(X-x-w/2)/(w-2*off)*5
            c=tone(tile,R.uniform(.84,1.14))
            for u,k in enumerate([.47,1.28,1.08,.89,.68]):
                line(tone(c,k),1.3,X+u-2,y+t,X+u-2+z,y+t+h/4)
            dot(tone(c,.57),X+z,y+t+h/4,2.5,1)
            line(tone(c,1.4),.7,X-1,y+t,X+1,y+t)
    line(ink,1.7,x+5,y,x+w-5,y)
    line(tone(tile,1.33),1,x+6,y-1,x+w-6,y-1)
def house(x,y,w,h,wall):
    dot('433042',x+w/2,y+1,w*.63,5)
    b=y-h
    box(ink,x-1,b,x+w+1,y)
    grad(tone(wall,.62),wall,x,b,x+w,y)
    box(tone(wall,.59),x+w-5,b,x+w,y)
    for i in range(3):box(tone(tile,.54+.18*i),x,y-5+i,x+w,y-4+i)
    for i in range(28):
        X=R.randrange(x,x+w-2);Y=R.randrange(b,y)
        line(tone(wall,.74),.7,X,Y,X+2,Y)
    for u in [.19,.5,.81]:
        X=x+w*u;door=u==.5;Y=y-1 if door else y-10
        box(ink,X-6,b+6,X+6,Y)
        grad('995135' if door else 'fff8a1','572638' if door else 'ff9629',X-4,b+8,X+4,Y-1)
        line(ink,1,X,b+7,X,Y)
        if door:bead('ffbe48',X+2,y-9,1)
        else:
            line(ink,1,X-5,b+13,X+5,b+13)
            line('fff0ae',1,X-7,Y,X+7,Y)
    roof(x,b-17,w,17)
def lantern(x,y):
    box(ink,x-2,y,x+2,y+36)
    line('b67741',1,x-1,y,x-1,y+34)
    poly(ink,x-9,y-12,x+9,y-12,x+6,y+4,x-6,y+4)
    grad('fffec6','ff9924',x-5,y-10,x+5,y+1)
    line('99512d',1,x,y-11,x,y+2)
    poly(ink,x-11,y-11,x,y-21,x+11,y-11)
    line('ffcc65',1,x-7,y-13,x,y-19,x+6,y-13)
    bead(gold,x,y-21,2)
def draw(n,small):
    global d,R,ink,tile,gold
    R=random.Random(24+n)
    im=Image.new('RGBA',(256*S,)*2)
    d=ImageDraw.Draw(im)
    ink='28182b'
    sky,haze,far,near,green,gold,band,tile=[
    ('219edf','fff6b6','8181ae','387777','74ad35','ffbe46','a02b27','dc572e'),
    ('131247','995faa','513976','233569','247575','ffba52','373384','ae4450'),
    ('4acaca','fff8cb','a89ca4','65945e','81b535','ffd373','086451','db5b32'),
    ('e94765','ffcb59','b44b65','692e56','789439','ffad44','792044','c4402a')][n]
    grad(sky,haze,0,0,256,109)
    box(near,0,109,256,256)
    X=[82,158,126,93][n]
    for i in range(38,0,-1):dot(mix('fffbc2',mix(sky,haze,.55),min(1,max(0,(i-21)/17))),X,60,i)
    if n==1:
        dot(mix(sky,haze,.48),X+10,51,21)
        for i in range(48):
            x=R.randrange(36,225);y=R.randrange(14,88)
            if (x-X)**2+(y-60)**2<760:continue
            line('fff5aa',1,x-1,y,x+1,y)
            if i%4==0:line('fff5aa',1,x,y-2,x,y+2)
    else:
        for x,y in [(48,64),(179,48),(154,74),(69,42)]:
            for j in range(6):dot('fff4d6',x+j*5,y,6,R.randint(2,6))
            line('ffcca0',2,x-6,y+3,x+30,y+3)
        if n==0:line(ink,1.4,156,40,160,42,164,39)
        for x,y in [] if n==0 else [(116,49),(129,44),(139,51)]:line(ink,1.4,x-4,y,x,y+2,x+4,y-1)
    for j,c in enumerate([far,near]):
        for x in range(-20,260,53):
            y=R.randint(60,86)+j*20
            poly(c,x-65,127,x,y,x+68,127)
            poly(tone(c,1.24),x-65,127,x,y,x-8,y+19,x-6,y+16,x-14,127)
            poly(tone(c,.83),x,y,x+68,127,x+38,127)
            if j==0:poly('fff2dd',x-15,y+(127-y)*.23,x,y,x+13,y+(127-y)*.2,x+4,y+5,x,y+10,x-3,y+6)
    grad(tone(green,1.35),tone(green,.44),0,119,256,245)
    for x in range(0,257,17):bush(x,R.randrange(103,120),14,green)
    cream='ffdc96' if n!=1 else 'c08aa1'
    if n==0:
        house(38,139,65,30,cream);house(151,139,65,30,cream)
        house(98,143,59,51,cream)
        roof(94,67,67,15)
        poly(ink,94,68,127,45,161,68)
        poly(tile,100,66,127,48,142,66)
        bead(gold,127,45,3)
        bead(gold,127,88,16);dot('fff4c2',127,88,13)
        for i in range(12):dot(ink,127+10*math.sin(i*.524),88+10*math.cos(i*.524),1)
        line(ink,2,127,80,127,88,134,91)
        poly('efbc72',119,142,137,142,166,182,81,182)
    elif n==1:
        house(22,133,67,32,cream);house(76,133,52,47,cream);house(166,133,63,29,cream)
        grad('457da1','202356',0,133,256,202)
        for i in range(90):
            x=R.randrange(256);y=R.randrange(134,184)
            line('ffc175' if abs(x-154)<12 else '70b1be',1,x,y,x+R.randrange(2,12),y)
        for i in range(5):
            d.arc(pts((37,123+i*3,219,218+i*3)),187,353,fill=tone('ce8050',1.3-i*.21),width=4*S)
        for off in [11,6]:
            line(ink,1.6,*[v for x in range(53,210) for v in (x,171-off-48*math.sqrt(1-((x-128)/91)**2))])
        for x in range(53,209,12):
            y=171-48*math.sqrt(1-((x-128)/91)**2)
            line(ink,3,x,y,x,y-11)
            dot(gold,x,y-11,1.5)
    elif n==2:
        house(29,133,62,36,cream);house(161,133,63,36,cream)
        for x in (85,171):box(ink,x-3,96,x+3,152)
        for i in range(9):
            x=65+i*14;c='ec4332' if i%2==0 else 'fff1bb'
            poly(ink,x,109,x+18-i*4,81,x+30-i*4,81,x+15,109)
            for j in range(7):
                t=j/7
                line(tone(c,1.12-.04*j),2.4,x+18-i*4+t*10,83,x+t*14,109)
            dot(tone(c,.82),x+7,109,7,8)
        grad('b86932','522331',77,138,179,159)
        for x,c in [(93,'95bb37'),(126,'e44324'),(159,'ffad24')]:
            for i in range(10):bead(c,x+R.randint(-12,12),R.randint(126,138),5)
        line(gold,3,76,141,180,141)
    else:
        house(26,146,69,38,cream);house(169,144,58,34,cream)
        poly(ink,95,151,110,83,152,83,167,151)
        for i in range(60):line(tone(cream,1.12-.55*(i/60)**2),1.5,112+i*.64,84,100+i,149)
        roof(106,69,50,19)
        for i in range(27):
            x=R.randint(109,149);y=R.randint(111,147)
            line('cb8557',.8,x,y,x+3,y)
        dot(ink,131,131,8)
        box(ink,123,131,139,150)
        for i in range(4):
            grad('b56535','612838',125+i*3,130,127+i*3,149)
        line('351f29',1.5,125,146,136,132)
        bead(gold,135,140,1.3)
        line('80332a',2,101,149,160,149)
        for i in range(4):
            a=i*1.570796+.65
            def blade(u,v):return (131+u*math.cos(a)-v*math.sin(a),91+u*math.sin(a)+v*math.cos(a))
            poly(ink,*blade(8,-2),*blade(56,-2),*blade(56,11),*blade(8,5))
            for t in range(12,55,6):poly('ffe09a',*blade(t,0),*blade(t+5,0),*blade(t+5,t*.13+2),*blade(t,t*.13+2))
            line('873432',2,*blade(0,0),*blade(56,0))
        bead(gold,131,91,7)
    for x in (48,208):
        lantern(x,125)
        for j in range(5):bush(x+R.randrange(-23,24),R.randrange(151,174),17,green,True)
    for x in range(24,239,21):bush(x,213,19,green,True)
    if small:
        im=im.crop(pts((42,13,214,185))).resize(im.size,L)
        d=ImageDraw.Draw(im)
    for i,k in enumerate([0,.56,1.14,1.36,1.05,.77,.53,.39,.74,1.19,.46,0]):
        r=127-i
        d.ellipse(pts((128-r,128-r,128+r,128+r)),outline=tone(gold,k) if k else rgb(ink),width=S+1)
    mask=Image.new('L',im.size)
    ImageDraw.Draw(mask).ellipse(pts((1,1,255,255)),255)
    im.putalpha(mask)
    if not small:
        for i in range(36):
            a=i*math.pi/18
            bead(gold,128+120*math.cos(a),128+120*math.sin(a),2 if i%3==0 else 1)
        for sign in (-1,1):
            def p(x,y):return 128+sign*x,y
            for j,c in enumerate([ink,gold,tone(band,.63)]):
                poly(c,*p(78,178+j*2),*p(127-j*2,174+j*2),*p(116-j*2,196),*p(125-j*2,218-j*2),*p(81,210-j*2))
            poly(ink,*p(110,197),*p(83,222),*p(83,193))
        for i in range(56):
            w=111 if 4<=i<=51 else 107+min(i,55-i)
            c={0:ink,1:ink,2:gold,3:'ffefa6',4:gold,7:gold,48:gold,51:gold,52:'ffd278',53:gold,54:ink,55:ink}.get(i,tone(band,1.32-.65*i/55))
            line(c,1.5,*[v for x in range(-w,w+1) for v in (128+x,151+i+14*(x/111)**2)])
        # Toque bordado sobre el borde inferior
        for j,c in [(2,ink),(0,'fff3ce')]:
            box(c,118-j,219,138+j,234+j)
            for x,y,r in [(121,220,7),(135,220,7),(128,216,8)]:dot(c,x,y,r+j)
        for x in (123,128,133):line('d69b77',1,x,224,x,229)
        line('c78251',1,118,231,138,231)
        for x in (103,153):bead(gold,x,226,3)
    im=im.resize((256,256),L).resize((512,512),Image.Resampling.NEAREST)
    if small:return im
    layer=Image.new('RGBA',(2048,2048))
    txt='Villa del Chef'
    font=ImageFont.truetype('C:/Windows/Fonts/BOOKOSB.TTF',240)
    font=font.font_variant(size=int(240*1600/font.getlength(txt)))
    x=(2048-font.getlength(txt))/2
    for ch in txt:
        w=font.getlength(ch);u=(x+w/2-1024)/8
        glyph=Image.new('RGBA',(420,420))
        g=ImageDraw.Draw(glyph)
        for dy,stroke,fill in [(14,14,'251326'),(0,13,ink),(0,0,'fff3bc')]:
            g.text((210,282+dy),ch,anchor='ms',font=font,fill=rgb(fill),stroke_width=stroke)
        glyph=glyph.rotate(-math.degrees(math.atan(28*u/111**2)),Image.Resampling.BICUBIC)
        layer.alpha_composite(glyph,(round(x+w/2)-210,round(8*(188+14*(u/111)**2))-282))
        x+=w
    return Image.alpha_composite(im,layer.resize(im.size,L))
sheet=Image.new('RGB',(1440,1440))
g=ImageDraw.Draw(sheet)
for n,title in enumerate(['La torre del reloj','Puente de luna','Feria de la plaza','Molino al atardecer']):
    logo=draw(n,False);icon=draw(n,True)
    logo.save(out/f'logo_{n+1}.png')
    for size,suffix in [(48,''),(192,'_192')]:
        icon.resize((size,size),L).save(out/f'icono_{n+1}{suffix}.png')
    x=n%2*720;y=n//2*720
    for j,bg in enumerate(['#fff2d8','#201c32']):
        a=x+360*j
        g.rectangle((a,y,a+359,y+719),bg)
        for pic,h in [(logo.resize((344,344),L),85),(icon.resize((192,192),L),444),(icon.resize((48,48),L),650)]:
            sheet.paste(pic,(a+180-pic.width//2,y+h),pic)
        g.text((a+180,y+47),f'0{n+1}  {title}',font=ImageFont.truetype('C:/Windows/Fonts/BOOKOSB.TTF',24),anchor='mm',fill='#392133' if not j else '#ffe5a6')
sheet.save(out/'logo_hoja.png')

