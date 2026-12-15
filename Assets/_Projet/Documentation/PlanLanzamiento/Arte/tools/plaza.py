"""VDC-L6-02. Ejecutar con python -B tools/plaza.py."""
from pathlib import Path
from math import sin,cos,pi
from random import Random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
import tiendas as t

out=Path(__file__).resolve().parents[1]/'Candidatos/Plaza'
out.mkdir(exist_ok=True)
assets={}
def add(key,img,use):
    assets[key]=(img,use)

def reduce4(im):
    return im.resize((im.width//4,im.height//4),Image.Resampling.LANCZOS)

def horizontal(im):
    padded=np.pad(np.asarray(im),((0,0),(16,16),(0,0)),mode='wrap')
    return reduce4(Image.fromarray(padded)).crop((4,0,36,32))

def tile(im):
    return reduce4(Image.fromarray(np.pad(np.asarray(im),((16,16),(16,16),(0,0)),mode='wrap'))).crop((4,4,36,36))

Y,X=(np.indices((128,128))+.5)/4
def rgb(a):
    return Image.fromarray(np.clip(a,0,255).astype('uint8')).convert('RGBA')

def meadow(seed):
    rnd=np.random.default_rng(seed)
    r=Random(seed)
    z=sum(np.sin((a*X+b*Y)*pi/16+r.random()*6)*v for a,b,v in [(1,1,7),(2,-1,6),(3,2,4),(5,-3,3),(7,4,2)])
    dry=np.maximum(0,z-8)
    im=rgb(np.stack([106+z*1.4+dry*2,145+z,61+z*.56],2)+rnd.normal(0,8,(128,128,3)))
    d=ImageDraw.Draw(im)
    for _ in range(150):
        x,y=r.randrange(128),r.randrange(128)
        pale=r.random()<.14
        for j in range(r.randint(3,8)):
            u,v=x+r.randint(-8,8),y+r.randint(-5,5)
            h=r.randint(3,10)
            for a in (u-128,u,u+128):
                for b in (v-128,v,v+128):
                    if -10<a<139 and -4<b<140:
                        dx=(u-x)//2-1
                        d.polygon([(a-2,b),(a+3,b+1),(a+dx,b-h)],'#435f33')
                        d.line((a-1,b-2,a+dx,b-h-1),'#e6c66c' if pale else ['#b3cd5a','#8cba47','#d2dc78'][j%3],2)
    return np.asarray(im).astype(float)

base=meadow(81)
blend=np.clip((np.minimum.reduce([X,Y,32-X,32-Y])-4)/6,0,1)[:,:,None]
for i in range(4):
    grass=Image.fromarray(np.rint(base*(1-blend)+meadow(i)*blend).astype('uint8'))
    add('cesped_'+str(i+1),tile(grass),'Interior intercambiable, orden -4')
    if i==0:
        lawn=grass
for im,_ in assets.values():
    a=np.array(im)
    ref=np.array(assets['cesped_1'][0])
    assert np.array_equal(a[[0,-1]],ref[[0,-1]]) and np.array_equal(a[:,[0,-1]],ref[:,[0,-1]])

# Distancia positiva hacia el jardin. Las curvas enlazan en la cota 7.
for n,d,s in [
    ('recto',Y-7,X),
    ('exterior',17-np.hypot(np.minimum(X-24,0),np.minimum(Y-24,0)),17*np.arctan2(24-Y,24-X)),
    ('interior',np.hypot(X,Y)-7,7*np.arctan2(Y,X)),
    ('diagonal',(Y-X+7)/2**.5, (X+Y)/2**.5),
    ('remate',9-np.hypot(np.minimum(X-14,0),Y-16),9*np.arctan2(Y-16,14-X))]:
    if n=='exterior':
        s=np.where(X>=24, -X+24,np.where(Y>=24,27+Y-24,17*np.arctan2(24-X,24-Y)))
    if n=='remate':
        s=np.where(X>=14,np.sign(Y-16)*(14.14+X-14),s)
    rng=np.random.default_rng(80)
    wave=.32*np.sin(s*2*pi/8)+.21*np.sin(s*pi)+.18*np.sin(s*13*pi/8)
    edge=d+wave+rng.normal(0,.43,d.shape)
    patch=np.array(lawn)
    patch[:,:,3]=np.where(edge>0,255,0)
    patch[:,:,:3]=(patch[:,:,:3]*np.clip(.72+edge[:,:,None]*.07,.57,1)).astype('uint8')
    add('cesped_'+n,(horizontal if n=='recto' else reduce4)(Image.fromarray(patch)),'Perfil '+n+', orden -4')
    u=(s+.24*d+.23*np.sin(s*1.57))%8
    v=d+wave*.46
    dy,dx=np.gradient(d)
    light=(dx+dy)*4
    bevel=np.minimum.reduce([u,8-u,2.45-abs(v)])
    z=142+np.sin(np.floor(s/8)*4)*10+rng.normal(0,14,d.shape)+6*np.sin(s*3+v*4)
    z+=np.where(bevel<.32,-73,np.where(bevel<.92,np.where(abs(v)>1.45,-np.sign(v)*light*9,np.where(u<4,40,-42)),0))
    z-=np.where(v>1.35,27,0)
    stone=np.array(rgb(np.stack([z-5,z,z+6],2)))
    stone[:,:,3]=np.clip((3.55-abs(v-.28))*110,0,255)
    stone[abs(v)<2.42,3]=255
    add('borde_andesita_'+n,(horizontal if n=='recto' else reduce4)(Image.fromarray(stone)),'Junta sobre perfil '+n+', orden -3')

for canopy in [True,False]:
    w,h=(80,40) if canopy else (48,16)
    mask=Image.new('L',(4*w,4*h))
    draw=ImageDraw.Draw(mask)
    r=Random(24)
    if canopy:
        for _ in range(65):
            a=r.random()*2*pi
            f=r.random()**.55
            x,y=160+116*f*cos(a),80+51*f*sin(a)
            for j in range(25):
                u,v=x+r.uniform(-21,21),y+r.uniform(-12,12)
                draw.ellipse((u-9,v-4,u+9,v+4),r.randint(45,123))
    else:
        for i in range(24):
            draw.ellipse((10+i*2,11+i*.7,182-i*2,53-i*.7),12+i*6)
    shadow=Image.new('RGBA',mask.size,(31,34,50))
    shadow.putalpha(mask.filter(ImageFilter.GaussianBlur(3)))
    add('sombra_copa' if canopy else 'contacto',reduce4(shadow),'Orden -2, desplazar al SE' if canopy else 'Orden -2, solo apoyos sin sombra propia')

from tiendas import rail,bead,oval,line,poly,post,wood,gold,clay,blue,bread,k
letters=dict(zip('ABCDEFGHILMNORSTU',['25755','65656','34443','65556','74647','74644','34553','55755','72227','44447','57755','57775','25552','65655','34216','72222','55557']))
def sign(label,y,x=24):
    left=x-len(label)*2
    for j,ch in enumerate(label):
        if ch==' ':
            continue
        for v,row in enumerate(letters[ch]):
            for u in range(3):
                if int(row)&(4>>u):
                    a,b=left+j*4+u,y+v
                    t.d.rectangle((4*a,4*b,4*a+3,4*b+3),'#fff5bc')

def shade(p):
    poly(k,1,10,7,1,41,1,47,10,46,13,2,13)
    for j in range(9):
        colors=(p if j%2==0 else bread).split()
        x=1.5+j*5
        u=7.5+j*3.65
        poly(colors[1],u,1.6,u+3.65,1.6,x+5,10,x,10)
        line(colors[0],u+.45,2,x+.6,9,w=.7)
        line(colors[-2],u+3.5,2,x+4.8,9,w=.55)
        for v in (4,7):
            a=u+(x-u)*(v-2)/8
            line(colors[0],a,v,a+3.5,v,w=.25)
        bead(x+2.5,11,2.35,2.35,' '.join(colors[1:]))
        line(colors[0],x,10,x+4.7,10,w=.8)

def cloth(l,r,y,b):
    for j in range((r-l)*4):
        x=l+j/4
        f=(x-l)/(r-l)
        z=sin(f*10*pi)*12+sin(f*20*pi+.5)*7+sin(f*pi)*18+(j%3)*4
        col=''.join('%02x'%int(i+z) for i in (157,110,62))
        line(col,x,y+sin(f*pi),x,b-1+sin(f*pi*5),w=.25)
    for v in range(y+2,b-1):
        line('ba8751' if v%2 else 'd2a468',l,v,r,v,w=.25)
    for x in (l+2,r-2):
        line('633620',x,y,x,b,w=1.5)
        line('ffdb94',x-.4,y,x-.4,b,w=.65)
    line('633220',l,y+2,24,b-3,r,y+2,w=1.4)
    line('ffdd99',l,y+1.5,24,b-3.5,r,y+1.5,w=.6)
    bead(24,b-3,1.3,1,wood)
    line('ffe0a2',22,b,24,b-3,26,b,w=.7)

def finish(name,use):
    t.save(name)
    add(name,t.items['shop_'+name+'.png'],use)

for weaving in (True,False):
    for shut in (False,True):
        t.start(48,48)
        t.shadow(48,48)
        rail(5,9,43,43,t.dark,True)
        for x in (3,40):
            post(x,8,45)
        for x in range(7,40,5):
            rail(x,33,x+5,43,wood,True)
        rail(5,41,43,44,t.dark,True)
        rail(3,30,45,34,wood,True)
        shade(blue if weaving else t.red)
        if shut:
            cloth(7,40,13,31)
        elif weaving:
            for x,p in [(8,t.red),(19,blue),(30,gold)]:
                rail(x,13,x+10,29,p)
                for u in range(x+1,x+10,2):
                    line('ffde99',u,28,u,30)
                for y in (16,25):
                    line('ffe8ad',x+1,y,x+9,y,w=.8)
                poly(k,x+1,21,x+5,17,x+9,21,x+5,25)
                poly('ffe798',x+2,21,x+5,18,x+8,21,x+5,24)
                poly(p.split()[2],x+3.5,21,x+5,19,x+6.5,21,x+5,23)
            t.shop=5
            t.goods(13,28,5)
            for j,p in enumerate([blue,t.red,bread]):
                rail(27+j,30-j*2,40,33-j*2,p)
        else:
            t.shop=5
            t.goods(13,26,1)
            t.goods(35,26,3)
            bead(24,24,5.4,7,clay)
            rail(21,14,27,21,clay)
            bead(24,15,4,1.5,clay)
            oval(k,24,15,3,.65)
            line('ffdc93',19,24,21,26,24,23,27,26,29,24,w=1)
        rail(10,33,38,42,t.dark)
        t.d.rectangle(t.xy(12,34,36,40),'#391d21')
        sign('TELAR' if weaving else 'GREDA',35)
        for x in (7,40):
            bead(x,37,1,1)
        finish('feria_'+('telar' if weaving else 'greda')+('_closed' if shut else ''),'Feria oeste, '+('cierre con arpillera' if shut else 'venta hacia el sur'))

def cart(state):
    t.start(48,48)
    if state!='cubierta':
        t.shadow(48,48)
        for x in (9,39):
            line(k,x,8,x,29,w=2.5)
            line('f4c36b',x-.5,9,x-.5,29,w=.8)
        for x in (10,38):
            for a in range(12):
                line('512623',x,40,x+6*cos(a*pi/6),40+6*sin(a*pi/6),w=1)
            for radius,color in [(6,k),(5,'#f0b456')]:
                t.d.ellipse(t.xy(x-radius,40-radius,x+radius,40+radius),outline=t.c(color) if color==k else color,width=5)
            bead(x,40,1.5,1.5)
        rail(3,23,45,34,wood,True)
        shade('fff49a ffad26 e86318 a52f15 60211d')
    if state=='open':
        for x in (17,30):
            rail(x-5,14,x+5,26,t.steel)
            rail(x-4,16,x+4,23,gold)
            for u,v in [(-1,19),(2,18),(1,21)]:
                bead(x+u,v,1.7,1.8,clay)
            for j in range(9):
                oval('ffeaa4',x+t.r.uniform(-3,3),t.r.uniform(21,22),.5,.4)
            line('ffffff',x-3,16,x-3,23,w=.9)
            bead(x,15,5.4,1.4)
            bead(x,13,1,1)
            line(k,x+3,20,x+5,20,x+5,22,w=1.5)
            line('ffe377',x+3,19.5,x+5,19.5,x+5,21.5)
    else:
        cloth(11,37,12,23)
    if state!='cubierta':
        rail(4,22,44,36,gold)
        t.d.rectangle(t.xy(6,23,42,35),'#542021')
        sign('MOTE CON',24)
        sign('HUESILLO',30)
    if state!='open':
        # Lona verde petr?leo, costuras dobles, cord?n de c??amo y lazo central.
        cloth(6,42,22,35)
        for j in range(145):
            x=6+j/4
            f=j/144
            z=sin(f*pi*13)*15+cos(f*pi*24)*7+sin(f*pi)*15+(j%4)*3
            y=34+sin(f*pi*5)+sin(f*pi)
            col=''.join('%02x'%int(i+z) for i in (35,105,99))
            line(col,x,22,x,y,w=.25)
            line('123538',x,y,x,y+.65,w=.25)
            line('efbf77',x,y-1,x,y-.4,w=.25)
        rail(5,21,43,24,'fcda97 c79152 975130 522723')
        for x in (8,40):
            for delta,color,w in [(0,k,2.4),(-.3,'da9147',1.6),(-.8,'fff2b2',.6)]:
                line(color,x,13+delta,24,28+delta,x,35+delta,w=w)
            bead(x,23,1.1,1.1)
        for side in (-1,1):
            for color,w in [(k,2.2),('ffcf77',1.2)]:
                line(color,24,28,24+side*5,26,24+side*4,29,24,28,24+side*2,33,w=w)
        bead(24,28,1.8,1.7)
    finish('carro_mote'+dict(open='',closed='_closed',cubierta='_cubierta')[state],'Sector este, '+dict(open='venta',closed='cerrado',cubierta='cubierta independiente a igual pivote')[state])
for state in ('open','closed','cubierta'):
    cart(state)
def grade(im,phase):
    if not phase:
        return im
    a=np.asarray(im)
    c=a[:,:,:3].astype(float)
    f=c.mean(2)[:,:,None]/255
    if phase=='_dawn':
        g=c*[.95,.91,.98]+[16,12,26]+f*[12,9,-28]
    elif phase=='_sunset':
        g=c*[1.04,.84,.67]+[19,6,12]
    else:
        g=c*[.51,.59,.79]+[8,12,29]
        if phase=='_night_lit':
            g+=f**1.7*[135,64,4]
    result=rgb(g)
    result.putalpha(im.getchannel('A'))
    assert np.array_equal(np.asarray(result)[:,:,3],a[:,:,3])
    return result

phases=['_dawn','','_sunset','_night']
rows=[]
counts={}
renders={}
for key,(img,use) in assets.items():
    extra=['_night_lit','_night_unlit'] if key.startswith(('feria','carro')) and not key.endswith('cubierta') else []
    counts[key]=[]
    for phase in phases+extra:
        pic=grade(img,phase)
        renders[key,phase]=pic
        target=out/('plaza_'+key+phase+'.png')
        if not target.exists() or Image.open(target).convert('RGBA').tobytes()!=pic.tobytes():
            pic.save(target)
        counts[key].append(str(len(set(pic.get_flattened_data()))))
    rows.append(f"| plaza_{key} | {img.width}×{img.height} | {' / '.join(counts[key])} | {use} |")

cement=Image.open(out.parents[4]/'Art/Environment/Tiles/floor_cement_vicuna.png').convert('RGBA')
def board(w,h):
    im=Image.new('RGBA',(w,h))
    for x in range(0,w,32):
        for y in range(0,h,32):
            im.paste(cement,(x,y))
    return im
def group(keys,phase):
    im=board(32*len(keys),32)
    for i,key in enumerate(keys):
        im.alpha_composite(renders[key,phase],(32*i,0))
    return im

groups=[('Pradera  01 - 04',['cesped_'+str(i) for i in range(1,5)]),
        ('Cortes organicos',[k for k in assets if k.startswith('cesped_') and not k[-1].isdigit()]),
        ('Andesita',[k for k in assets if k.startswith('borde')])]
for key in list(assets)[14:]:
    groups.append((key.replace('_',' ').title(),[key]))
sheet=Image.new('RGB',(1550,90+len(groups)*114),'#213639')
draw=ImageDraw.Draw(sheet)
font=ImageFont.load_default(16)
draw.text((20,16),'VICUÑA   /   PLAZA GABRIELA MISTRAL                                       VDC-L6-02    +    16 PPU',font=ImageFont.load_default(24),fill='#ffd593')
for j,title in enumerate(['05:00   Amanecer','13:00   Día','19:00   Tarde','20:30 / 02:00   Noche']):
    draw.text((205+j*337,58),title,font=font)
for i,(title,keys) in enumerate(groups):
    y=87+i*114
    draw.text((10,y+44),title,font=ImageFont.load_default(14),fill='#fff0ce')
    for j,phase in enumerate(phases):
        cell=board(168,55)
        pic=group(keys,phase) if len(keys)>1 else renders[keys[0],phase]
        if (keys[0],'_night_lit') in renders and j==3:
            cell.alpha_composite(renders[keys[0],'_night_lit'],(27,3))
            cell.alpha_composite(pic,(93,3))
        else:
            cell.alpha_composite(pic,((168-pic.width)//2,(55-pic.height)//2))
        sheet.paste(cell.resize((336,110),Image.Resampling.NEAREST),(201+337*j,y))
sheet.save(out/'plaza_contact_sheet.png')
total=[]
for p in phases:
    colors=set().union(*(set(renders['cesped_'+str(i),p].get_flattened_data()) for i in range(1,5)))
    total.append(len(colors))
print(len(renders),total)
(out/'README.md').write_text("""# VDC-L6-02 · Plaza Gabriela Mistral

Candidatos P0 y P1 sin integrar. Desde Arte ejecutar `python -B tools/plaza.py` con Python 3.10+, Pillow 12.3 y NumPy. Usa las primitivas de tiendas.py y lee el cemento original de Vicuña para la lámina. RGBA a 4× y reducción Lanczos. Importación prevista Single, 16 PPU, Point, sin compresión. Pivote central en suelo y sombras, centro inferior en feria y carro.

## Montaje

Sobre cemento neutro a −5 alternar los cuatro interiores de 2 × 2 unidades. En la lámina, los perfiles siguen el orden recto, exterior, interior, diagonal y remate. Emparejar césped y piedra del mismo nombre y giro. Recto con jardín al sur, exterior al sureste, interior rodeando un entrante noroeste, diagonal hacia el sureste y remate hacia el oeste. La línea de junta queda a 7 px del lado de referencia. Evitar duplicar el contacto de feria y carro.

Telar en (30.5, 22), greda en (33.7, 22) y carro en (50, 15), órdenes 5–7. Para cerrar usar la pieza completa `_closed`. La cubierta suelta es una alternativa para composición, no superponerla al cierre completo.

## Color y lectura

Orden de los recuentos RGBA por archivo, incluido el fondo transparente cuando existe, de izquierda a derecha en la lámina. Amanecer `_dawn` desde 05:00, base desde 08:30, tarde `_sunset` desde 18:00 y noche `_night` desde 20:30. En feria y carro se añaden dos recuentos, `_night_lit` y `_night_unlit` (igual a `_night`). La última columna presenta ambas opciones juntas, encendida a la izquierda hasta las 23:30 y apagada a la derecha. Usar la fila cerrada durante la noche. Cada estado conserva su alfa y geometría. Evitar aplicar doble tinte.

Colores únicos en el conjunto de cuatro teselas por fase — """+' / '.join(map(str,total))+"""

| Prefijo | px | Colores por fase | Uso |
|---|---:|---|---|
"""+"\n".join(rows)+"\n",encoding='utf8')
