from PIL import Image,ImageDraw
from pathlib import Path
import random as r, math as m
D=Path(__file__).resolve().parent
F=D/'fuentes_cerro'
F.mkdir(exist_ok=True)
def save(img,path):
    if path.exists():
        with Image.open(path) as old:
            if old.mode==img.mode and old.size==img.size and old.tobytes()==img.tobytes():return
        raise FileExistsError(path)
    with path.open('xb') as f:img.save(f,'PNG')
r.seed(472)
R=r.randint
C=r.choice
im=Image.new('RGB',(534,254))
d=ImageDraw.Draw(im)
def b(c,*p):d.rectangle(p,'#'+c)
def l(c,*p):d.line(p,'#'+c)
def t(c,*p):d.polygon(p,'#'+c)
def dot(c,x,y):d.point((x,y),'#'+c)
def mix(a,z,k):
    return ''.join('%02x'%round(int(a[i:i+2],16)*(1-k)+int(z[i:i+2],16)*k) for i in (0,2,4))
def glow(x,y,w,h,col,power):
    for j in range(max(0,y-h),min(254,y+h+1)):
        for i in range(max(0,x-w),min(534,x+w+1)):
            f=max(0,1-((i-x)/w)**2-((j-y)/h)**2)
            if f:dot(mix('%02x%02x%02x'%im.getpixel((i,j)),col,power*f**3),i,j)
stops=[(0,'172245'),(22,'334779'),(42,'8379aa'),(57,'e88ba0'),(70,'ffbe86'),(86,'ffe097')]
for (a,c),(z,e) in zip(stops,stops[1:]):
    for j in range(a,z):l(mix(c,e,(j-a)/(z-a)),0,j,533,j)
glow(314,69,180,53,'ffd88c',.55)
for i in range(100):
    x,y=R(0,533),R(0,51)
    dot(mix('fff8d9','817caa',R(1,9)/10),x,y)
for x,y in [(127,23),(277,41),(399,15),(474,35),(70,42)]:
    l('b6aada',x-1,y,x+1,y);l('b6aada',x,y-1,x,y+1);dot('fffacb',x,y)
for x in range(342,358):
    for y in range(50,65):
        if (x-349)**2+(y-57)**2<=43 and (x-351)**2+(y-55)**2>44:dot('fff4c9',x,y)
for x,y in [(12,55),(91,62),(171,54),(257,61),(302,66),(399,53),(490,58)]:
    for i in range(14):
        X=x+R(-33,26);Y=y+R(-2,2)
        l(C(['ffa985','ffbf93','ee9393']),X,Y,X+R(3,23),Y)
# Cordones sucesivos y quebradas de roca
def ridge(points,base,pal):
    pal=pal.split()
    heights=[]
    for (x,y),(u,v) in zip(points,points[1:]):
        heights.extend(round(y+(v-y)*i/(u-x)+.6*m.sin((x+i)*.74)+r.uniform(-.55,.55)) for i in range(u-x))
    for x,h in enumerate(heights):l(pal[1],x,h,x,base)
    x=0
    while x<534:
        y=heights[x];w=R(5,16);dx=R(-24,14)
        u=min(533,x+w);h=heights[u];j=R(3,7)
        k=(x+u)//2
        a=k+dx//2+R(-4,3);z=(base+y)//2
        c=R(3,4) if h<y else R(1,3)
        t(pal[c],x,y+1,k,heights[k]+1,a,z,k+dx,base,x+dx-6,base,a-w,z+3)
        t(pal[0],k,heights[k]+2,u,h+1,a+R(2,7),z,k+dx+5,base,a,z)
        l(pal[min(5,c+1)],x,y,k,heights[k],(k+a)//2,(heights[k]+z)//2)
        for i in range(7):
            X=R(x,u);Y=heights[X]+R(1,j)
            l(pal[C([c,c,2,4])],X,Y,X+dx//5,Y+R(1,4))
        x=u
        if x==533:break
    for x,h in enumerate(heights):
        for j in range(h,base+1):
            f=(j-h)/max(1,base-h)
            if f>.28:
                dot(mix('%02x%02x%02x'%im.getpixel((x,j)),pal[1],min(.93,(f-.28)*1.25)),x,j)
        if x<530 and heights[x+3]<h:dot(pal[5],x,h)
ridge([(0,64),(94,75),(140,57),(195,74),(253,64),(279,71),(327,73),(385,58),(449,73),(534,63)],95,'ac6583 b56d89 c57a89 d98489 ec9289 fbb08a')
ridge([(0,72),(44,58),(61,61),(83,69),(101,67),(134,76),(172,69),(203,78),(229,73),(272,84),(292,79),(307,81),(371,66),(393,69),(424,56),(442,59),(466,68),(489,64),(534,71)],96,'694973 80527b 945778 b6657c d77c81 f79d85')
ridge([(0,63),(30,71),(65,83),(92,81),(145,92),(182,89),(213,94),(277,95),(330,92),(379,86),(430,82),(469,71),(500,74),(534,61)],99,'493d63 58466d 684d72 805475 9b5b76 b66b78')
# parcelas y cauce seco
im.paste(im.crop((0,52,534,100)).resize((534,40),Image.Resampling.NEAREST),(0,52))
b('46465b',0,92,533,153)
for y in (91,95,99,103):
    for x in range(-30,534,25):
        X=x+R(0,7);a=R(16,29)
        t(C(['576053','65704e','797954','515655','686453']),X,y,X+a,y,X+a-9,y+3,X-9,y+3)
        for i in range(0,a,5):l('505745',X+i,y,X+i-4,y+2)
for x in range(534):
    y=98+round(2*m.sin(x*.022)+1.6*m.sin(x*.051))
    l('b88e87',x,y,x,y+3);l('dbad91',x,y+1,x,y+2)
    dot(C(['967785','f2c498']),x,y+R(0,3))
    l('393f4e',x,y+4,x,y+R(4,6))
def tree(x,y,s):
    for j in range(s+1):
        X=x+R(-s,s);Y=y-R(0,s)
        b('303347',X-1,Y,X+1,Y+2);l('454a48',X-1,Y,X,Y-1);dot('62634c',X,Y-1)
for row in range(9):
    y=106+row*4
    x=-5
    while x<534:
        w=R(3,5)+row//2;X=x+w;Y=y+R(-2,2)
        b('443749',x,Y,X,Y+4);b(C(['795866','95675f','664d59']),x,Y,X-2,Y+2)
        t(C(['d09576','b38275','d4a180','af7162','c79481']),x-1,Y,x+1,Y-1-row//4,X-1,Y-1-row//4,X+1,Y)
        l('ecc092',x+1,Y-1-row//4,X-2,Y-1-row//4)
        if R(0,2):dot(C(['ffb452','ffe595','ff914a']),x+1,Y+1)
        if R(0,1)==0:tree(X,Y+2,R(1,2)+row//4)
        x+=w+R(1,5)
for i in range(180):
    x,y=R(0,533),R(106,128)
    glow(x,y,4,3,'ff8626',.54);dot('ffdb77',x,y)
# campanario
x=301
b('5d4055',297,110,305,127);b('e7af82',298,109,302,125)
t('3b3551',296,110,299,105,301,92,303,105,306,110)
l('ab685d',297,109,300,104,301,98);l('594056',300,94,302,94)
l('ffd29a',297,110,304,110);b('663e49',299,112,301,115);l('ffca60',300,112,300,114)
l('ffdf98',297,116,305,116);t('8f5050',305,120,314,117,320,121,305,121)
for i in range(160):tree(R(0,534),R(128,138),R(1,4))
for x,y in [(376,74),(390,82)]:
    l('463b54',x,y,x-2,119);l('463b54',x,y,x+2,119)
    for j in range(y+7,117,4):
        a=(j-y)//14
        l('735061',x-a,j,x+a,j+3);l('554055',x-a,j,x+a,j)
    b('443851',x-1,y+5,x+1,y+8)
    glow(x,y,5,5,'ff4341',.7);dot('ff242c',x,y);dot('ffb489',x,y-1)
glow(314,70,120,23,'ffb77d',.14)
save(im,F/'01_valle.png')
# Hierro con reflejos del poniente y pirca
for y in (122,129):
    b('282437',0,y,533,y+2);l('a36858',0,y,533,y)
for x in range(5,534,22):
    b('262331',x,121,x+2,139);l('785057',x,122,x,138);l('b07b65',x,121,x+2,121)
    b('302538',x-1,134,x+3,137)
def stone(x,y,w,h,q):
    p=['443346','614652','805958','a87360','cf926e','edb084']
    t(p[q],x,y+1,x+2,y,x+w-1,y,x+w,y+h-2,x+w-2,y+h,x+1,y+h)
    l(p[q+1],x+1,y+h-2,x,y+1,x+2,y,x+w-2,y)
    l(p[q+2],x+2,y,x+w//2,y)
    l(p[q-1],x+2,y+h,x+w-2,y+h,x+w,y+h-2)
    for i in range(w//4):dot(p[q+C([-1,1])],x+R(2,w-2),y+R(1,h-1))
b('342637',0,136,533,153)
for y,h in [(136,4),(141,6),(148,5)]:
    x=-R(1,15)
    while x<534:
        w=R(9,19);stone(x,y,w,h,3 if y==136 else R(1,2));x+=w+1
def cactus(x,y,h):
    for a,z in [(-8,10),(8,14)]:
        Y=y-h//2+R(-1,3)
        l('252535',x,Y,x+a,Y-3,x+a,Y-z)
        for j in range(1,5):l(['','303b3e','545640','747246','373e39'][j],x,Y-j,x+a+1,Y-3-j,x+a+1,Y-z)
        l('34362f',x,Y,x+a,Y-3,x+a,Y-z)
        l('788046',x,Y-2,x+a,Y-5)
        b('323939',x+a-2,Y-z,x+a+2,Y-3);l('9b8450',x+a-1,Y-z,x+a-1,Y-5);l('58603e',x+a+1,Y-z-1,x+a+1,Y-5)
    for i,c in enumerate('252433 736e42 9c854d 46533c 66673d 323d39 474a37 282733'.split()):
        Y=y-h+int((i-3.5)**2/4)
        l(c,x+i-3,Y,x+i-3,y)
        for j in range(Y+2,y,4):dot(C(['424434','908050']),x+i-3,j)
    for i in (-1,1,3):dot('d47b54',x+i-1,y-h-1)
def bush(x,y,s,flowers):
    for i in range(s*3):
        a=R(-s,s);u=x+a;v=y-R(2,s)+abs(a)//3
        l(C(['493339','433136','725040','9e6b49']),x,y,u,v,u+R(-2,2),v-2)
        l(C(['60543a','a97745','826439','bd8950']),u,v,u+2,v-2)
        if flowers and R(0,2)==0:
            b('ae2053',u-1,v-2,u+1,v);l('ff3e86',u-1,v-2,u+1,v-1);dot('ff9d97',u,v-2)
for x,h in [(19,49),(37,35),(115,54),(417,51),(484,32),(503,56)]:cactus(x,151,h)
for x in [0,9,23,39,52,69,97,108,121,133,176,186,238,248,335,357,409,420,432,463,488,508,525,533]:
    bush(x,153,R(7,15),R(0,2))
# pedestal estucado
def trim(y,w,h):
    b('373245',214-w,y,214+w,y+h);b('415279',215-w,y,213+w,y+h-1)
    l('77add0',215-w,y,213+w,y);l('5983b0',215-w,y+1,209+w,y+1)
b('46394e',196,109,232,151);b('b8a4a4',197,110,231,148);b('e5d1b7',199,110,226,148)
b('fff0cf',200,111,201,146);b('937f8c',229,110,231,145)
b('948092',197,112,231,115);b('c9afa9',198,116,226,117)
trim(108,21,5);trim(104,16,3);trim(142,20,4);trim(147,25,6)
b('916553',204,121,223,134);b('d19b62',204,120,223,132);b('64434a',205,121,222,131)
b('805750',206,122,221,130)
for x in (206,221):
    for y in (122,130):dot('ffd185',x,y)
# Inmaculada, manto, túnica y manos
ink='433654';blue='4481ae';sky='83cbed';ice='c6eced';cream='fff4d8';shade='c4bcd0'
t(ink,210,57,213,56,216,56,219,58,221,67,225,70,229,79,224,84,222,83,225,99,221,103,206,103,201,99,205,82,202,84,198,79,203,69,207,67)
t(blue,211,57,216,56,219,61,220,68,224,71,228,79,224,82,220,78,224,99,217,102,203,99,207,76,202,82,199,79,204,70,209,67)
t(sky,209,64,211,57,215,56,218,59,220,70,224,72,227,78,224,80,219,74,222,95,213,80,205,98,208,73,201,80,200,78,205,69)
t(ice,210,60,213,56,216,57,211,61,209,70,202,76,205,70,208,69)
t('75505a',210,62,213,58,216,59,218,63,216,70,210,69)
t('d69473',211,62,214,60,216,62,216,66,214,69,211,66)
b('ffe0b4',211,62,215,65);b('f5bd94',212,66,214,67)
l('774957',211,64,212,64);l('774957',214,64,215,64);dot('a46160',213,66)
t(shade,210,68,214,70,217,68,218,76,222,100,218,102,205,101,210,79)
t(cream,210,69,214,71,217,69,216,76,218,99,215,101,213,83,211,100,206,100,211,78)
t('e2d9d4',212,79,207,99,209,91);l('eee3d1',217,82,220,99)
l('b1793b',210,77,217,77,216,87);l('ffcd56',210,76,217,76,215,85)
for a in [-1,1]:
    def arm(c,*p):t(c,*[214+a*v if i%2==0 else v for i,v in enumerate(p)])
    arm('507da8',4,68,10,76,8,80,5,75)
    arm(cream,5,70,11,77,10,79,5,74)
    arm('ce8d71',11,77,15,81,14,83,10,79)
    l('ffe1b3',214+a*11,78,214+a*14,81)
    l(ice,214+a*6,79,214+a*9,97)
l('315886',205,84,202,98,205,100)
l('315886',223,84,225,98,222,100)
l('86c8e9',206,83,203,98,205,99)
l('86c8e9',222,83,224,98,222,99)
l('c89054',210,78,217,78)
l('fff3ac',211,77,216,77)
l('f8d393',208,102,218,102)
glow(214,104,24,29,'ffd17c',.38)
for x in [186,225]:
    for y in [145,150]:stone(x,y,16,4,2)
    b('533843',x+2,139,x+8,144);b('ab6950',x+3,140,x+6,143)
    bush(x+5,140,8,True)
    for i in range(14):dot(C([cream,'ffbc4a','ff4679']),x+R(0,10),R(132,137))
for x in [180,196,201,208,215,220,237,244]:
    y=R(147,153)
    b('7e383b',x-1,y-4,x+1,y);b('e26538',x-1,y-4,x,y-1)
    glow(x,y-5,9,10,'ffab37',.84);l('fffaa4',x,y-6,x,y-4)
save(im,F/'02_mirador.png')
# Lajas irregulares en hileras proyectadas
b('997355',0,154,533,253)
def proj(x,y):return round(267+(x-267)*(y-104)/50)
for y,Y in zip([154,159,166,175,187,203,225],[159,166,175,187,203,225,255]):
    x=-25
    while x<534:
        w=R(16,36);a=proj(x,y);u=proj(x+w,y);v=proj(x+w,Y);z=proj(x,Y)
        x+=w
        if v<-10 or z>544 or R(0,19)==0:continue
        k=R(1,min(5,(Y-y)//2))
        pts=[a+k,y,u-k,y,proj(x+w,y+k)-1,y+k,proj(x+w,Y-2)-k,Y-2,proj(x,Y-2)+k,Y-2,proj(x,y+k),y+k]
        t('684d49',*[p+(i%2) for i,p in enumerate(pts)])
        t(C(['b68b69','c29770','bb906c','a87e63','cb9f75','b18667']),*pts)
        l('d9ac7a',a+k,y,u-k-R(1,8),y)
        l('8f6856',pts[8],Y-2,pts[6],Y-2)
        if R(0,2)==0:l('a77c5c',a+k+3,y,a+k+8,y+2,a+k+13,y+2)
for i in range(1500):
    x=R(0,533);y=R(154,253)
    l(C(['946b55','d4a579','ac8261','bc9067']),x,y,x+R(0,3),y)
for i in range(95):
    x=C([R(0,43),R(490,533)]);y=R(161,253)
    l('714c46',x,y,x+3,y);l('e7b57c',x,y-1,x+1,y-1)
    if R(0,7)==0:
        for j in range(7):l(C(['82563c','b47b43','eaba68']),x,y,x+R(-6,6),y-R(2,6))
for y in range(254):
    for x in range(534):
        k=.32*(abs(x-267)/267)**3+.25*max(0,(y-170)/84)+(.30*max(0,1-(y-154)/10) if y>=154 else 0)
        if k>.01:dot(mix('%02x%02x%02x'%im.getpixel((x,y)),'19172c',k),x,y)
save(im,F/'03_grilla.png')
out=im.resize((1602,762),Image.Resampling.NEAREST).crop((1,2,1601,762))
save(out,D/'fondo_cerro.png')
save(out.crop((320,90,1280,630)),F/'camara_inicial.png')
k=Image.open(D.parents[3]/'Assets/_Projet/Resources/UI/VS/fondo_cocina.png').convert('RGB')
assert k.size==out.size==(1600,760)
pair=Image.new('RGB',(1600,1520))
pair.paste(out);pair.paste(k,(0,760))
save(pair,D/'comparacion_cerro.png')
