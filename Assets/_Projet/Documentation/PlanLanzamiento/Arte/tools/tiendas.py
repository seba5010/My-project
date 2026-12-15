"""VDC-L4-06-ART. Python 3 + Pillow. Sin argumentos genera solo una vista en stdout."""
from PIL import Image, ImageDraw, ImageFilter
from pathlib import Path
from random import Random
from math import sin, cos, pi
import sys, io, base64

out = Path(__file__).resolve().parents[1]/'Candidatos'/'Tiendas'
items = {}
k='311a22'
gold='ffed9b fcb94e bd6429 753522'
wood='f7bc72 c17a42 96502e 663027 45202a'
dark='b4693f 874127 602923 391b20'
steel='f7ffff b7dce1 719aaa 395166 273043'
def start(w,h):
    global im,d,r
    r=Random(621+w+h)
    im=Image.new('RGBA',(4*w,4*h))
    d=ImageDraw.Draw(im)
def save(name):
    if name=='floor_tile_wood':
        tile=Image.new('RGBA',(384,384))
        for x in range(3):
            for y in range(3):
                tile.paste(im,(128*x,128*y))
        items['shop_'+name+'.png']=tile.resize((96,96),Image.Resampling.LANCZOS).crop((32,32,64,64))
        return
    small=im.resize((im.width//4,im.height//4),Image.Resampling.LANCZOS)
    rgb=small.convert('RGB').filter(ImageFilter.UnsharpMask(radius=1,percent=42,threshold=4))
    rgb.putalpha(small.getchannel('A').point(lambda a: 0 if a<5 else a))
    rgb.paste((0,0,0,0),mask=rgb.getchannel('A').point(lambda a: 0 if a else 255))
    items['shop_'+name+'.png']=rgb
def xy(*a):
    return tuple(round(i*4) for i in a)
def c(t):
    return '#'+t
def line(t,*a,w=.5):
    d.line(xy(*a),c(t),round(w*4))
def poly(t,*a):
    d.polygon(xy(*a),c(t))
def oval(t,x,y,a,b):
    d.ellipse(xy(x-a,y-b,x+a,y+b),c(t))
def bead(x,y,a,b,p=gold):
    colors=p.split()
    oval(k,x,y,a+.35,b+.35)
    for i,t in enumerate(reversed(colors)):
        f=i/len(colors)
        oval(t,x-a*f*.36,y-b*f*.48,a*(1-f*.76),b*(1-f*.76))
def rail(x,y,X,Y,p=wood,grain=False):
    colors=p.split()
    d.rounded_rectangle(xy(x,y,X,Y),3,c(colors[-1]),c(k),3)
    for i,t in enumerate(colors[:-1]):
        h=(Y-y-1.5)/(len(colors)-1)
        if h>0:
            line(t,x+.75,y+.75+i*h,X-.75,y+.75+i*h,w=max(.25,h))
    line(colors[0],x+.75,y+.75,X-1,y+.75)
    line(colors[1],x+.75,y+1,x+.75,Y-1)
    if grain:
        for _ in range(int((X-x)*(Y-y)/13)):
            u=r.uniform(x+1,X-3)
            v=r.uniform(y+1,Y-1)
            line(r.choice(colors[1:]),u,v,min(X-1,u+r.uniform(1,7)),v+r.choice([0,.25]),w=.25)
def post(x,y,Y):
    rail(x,y,x+4,Y,dark)
    line('e89955',x+1,y+1,x+1,Y-1,w=.75)
    line('71301e',x+2.75,y+1,x+2.75,Y-1,w=1)
    for v in [y+2,Y-2]:
        bead(x+2,v,.7,.7)
def shadow(w,h):
    for i in range(7):
        oval('27121b'+format(12+i*19,'02x'),w/2,h-3,w/2-1-i*.55,2.5-i*.27)
    im.paste(im.filter(ImageFilter.GaussianBlur(2)))
def panel(x,y,X,Y):
    rail(x,y,X,Y,dark,True)
    rail(x+2,y+2,X-2,Y-2,wood,True)
    line('ffbb63',x+1,Y-1,X-1,Y-1,X-1,y+1)
    line('74321f',x+3,Y-3,x+3,y+3,X-3,y+3,w=.75)

# Tablas periódicas con juntas alternadas
start(32,32)
for j in range(4):
    y=j*8
    off=[3,21,9,25][j]
    plank=Image.new('RGBA',(128,32))
    for u in range(128):
        for v in range(32):
            a=(u-off*4)%128
            t=2*pi*a/128
            grain=v+.85*sin(t+j)+.55*sin(2*t+v*.22)+1.4*sin(t*3)*sin(v*.19)
            z=8*sin(grain*.83)+5*sin(grain*1.9+j)+4*sin(grain*.32+t)+r.uniform(-7,7)+[0,10,-7,5][j]
            z+= -39 if v<3 else 21 if v<5 else -14 if v>28 else -34 if a<3 else 0
            plank.putpixel((u,v),tuple(round(n+z) for n in (167,103,62))+(255,))
    im.paste(plank,(0,y*4))
save('floor_tile_wood')

start(64,48)
shadow(64,48)
rail(4,14,60,44,dark)
for x in (6,23,40):
    panel(x,19,x+18,40)
    for sign in (-1,1):
        line('733420',x+9,33,x+9+sign*4,29,x+9,25,w=1)
    bead(x+9,29,1.4,1.8)
for x in (3,57):
    post(x,16,44)
rail(3,39,61,45,wood,True)
poly(k,1,13,6,3,58,3,63,13,63,17,1,17)
for i,t in enumerate(['e3a466','d89151','c67840']):
    y=4+i*3
    x=7-i*1.6
    poly(t,x,y,64-x,y,65.5-x,y+2.75,x-1.5,y+2.75)
    line('ffcf86',x,y,63-x,y)
    for _ in range(9):
        u=r.randint(8,48)
        line('af5b35',u,y+1.5,u+r.randint(2,8),y+1.5,w=.25)
rail(1,13,63,18,wood,True)
line('ffcd70',4,18,60,18)
save('counter_wood_front')

start(32,48)
shadow(32,48)
rail(3,3,29,45,dark)
for x in (2,26):
    post(x,4,45)
rail(1,2,31,7,wood,True)
rail(4,0,28,4,dark)
panel(6,29,26,44)
rail(6,7,26,28,steel)
poly('396075',7,8,25,8,25,26,7,26)
for x in (8,17):
    poly('88cccf',x,9,x+6,9,x+6,23,x,26)
    line('e1ffff',x,19,x+6,11,w=1.25)
    line('b2e4df',x,22,x+6,14)
rail(6,16,26,18,dark)
post(14,6,28)
rail(5,26,27,30,wood)
bead(24,30,1.6,2)
line(k,8,7,12,8,12,10,w=1)
bead(12,11,2,2.5)
bead(12,14,.65,.85)
rail(9,12,15,14,gold)
save('door_wood_front')

names='verduleria carniceria panaderia pescaderia especias bazar queseria'.split()
red='fff1ad ff7047 e22b29 8e1323 591625'
green='ecff87 a7da45 60a337 30602a 173b30'
bread='fff4bf ffcd75 dc8537 a74b20 6c2b1e'
clay='ffca8a e2854d b84b30 803025 482129'
blue='e4fffa 77dfd6 2796a1 1e586e 22283e'
def goods(x,y,i):
    if shop==0:
        if i==0:
            bead(x,y,3.5,3.4,red)
            poly('337127',x-3,y-3,x,y-2,x+2,y-3,x+.5,y-3,x,y-4)
        elif i==1:
            for u,v in [(-2,-1),(1,-2),(2,1),(-1,1),(0,0)]:
                bead(x+u,y+v,2.25,2.5,green)
        elif i==2:
            bead(x,y,2.4,4.6,gold)
            for u in [-1,0,1]:
                for v in range(-3,4):
                    oval('fff375',x+u,y+v,.32,.32)
            poly('649032',x-3,y-2,x+1,y+4,x-2,y+3)
        else:
            bead(x,y,3,4,'cbeb69 769532 355329 182e23')
            bead(x,y+1,1.55,1.8,dark)
    elif shop==1:
        bead(x,y,5,3.6,'fff6df ffcdad e79389 a84a46')
        bead(x+.4,y-.4,4.1,2.6,'ff9982 e64447 b42039 73182f')
        line('ffc2a6',x-3,y+1,x,y,x+.5,y-2)
        if i%2:
            bead(x+2,y,1,1,'ffffff fff4d4 e0ae99')
        else:
            line('ff9378',x,y,x+3,y+1)
    elif shop==2:
        if i==1:
            for u in [-2,2]:
                for v in [-1.6,1.6]:
                    bead(x+u,y+v,2.45,2,bread)
        else:
            bead(x,y,4.5,3.4,bread)
            for u in (-2,0,2):
                if i==0:
                    for v in [-1,1]:
                        oval('97431e',x+u,y+v,.45,.45)
                else:
                    line('99441e',x+u-1,y+1,x+u+1,y-2,w=.8)
                    line('ffeb9d',x+u,y+1,x+u+2,y-2)
    elif shop==3:
        if i==2:
            bead(x,y,3.6,3.2,clay)
            for u in range(-3,4,2):
                line('ffcf90',x,y+3,x+u,y-2)
        else:
            poly('142c49',x+2,y,x+6,y-4,x+5,y,x+6,y+4)
            bead(x-1,y,4.4,3.1,blue if i else steel)
            line('244f6a',x-5,y-1,x-2,y-2,x+2,y-2,w=1)
            line('fffadd',x-4,y+1.5,x+2,y+1.5,w=1)
            bead(x-4,y-.3,.8,.8,steel)
            oval(k,x-4,y,.72,.72)
    elif shop==4:
        p=[red,gold,green,clay][i]
        if row==2:
            bead(x,y,4.8,5,bread)
            bead(x,y-3,4.6,2.2,p)
            for _ in range(12):
                oval(r.choice(p.split()),x+r.uniform(-3,3),y-3+r.uniform(-1,1),.42,.42)
        else:
            rail(x-4,y-5,x+4,y+5,steel)
            rail(x-3,y-3,x+3,y+4,p)
            rail(x-3.5,y-7,x+3.5,y-4,wood)
            line('ffffff',x-2.75,y-3,x-2.75,y+1,w=.75)
            oval('fff2c0',x,y+1,1.25,1.1)
            line(k,x-1,y+1,x+1,y+1)
    elif shop==5:
        if i==0:
            rail(x-4,y-4,x+4,y+5,'ff9870 d74135 911835 520f2b')
            line('ffdbad',x-2.7,y-2,x-2.7,y+3,w=.7)
            rail(x-1.5,y,x+3,y+3,bread)
            poly('fff0cc',x-3,y-6,x+3,y-6,x+5,y-2,x-5,y-2)
            for u in range(-3,4,2):
                line('da4236',x+u,y-6,x+u*1.25,y-2,w=1)
            line('ac232c',x-4,y-4,x+4,y-4,w=1)
        elif i==1:
            for u in [-4,4]:
                bead(x+u,y,1.7,1,clay)
            bead(x,y+1,4.7,3.8,clay)
            bead(x,y-2,4.6,1.5,clay)
            bead(x,y-4,1.3,1,clay)
        elif i==2:
            bead(x,y+1,5.3,3.6,wood)
            for v in range(3):
                for u in range(-4+v%2,5,2):
                    line('ffd487',x+u-.6,y+v,x+u+.6,y+v+.5,w=.65)
            oval('ffce77',x,y-1,5.4,1.6)
            oval('69321f',x,y-1,4.6,1)
            d.arc(xy(x-4,y-6,x+4,y),180,360,c('edad59'),4)
        elif i==3:
            bead(x+3,y,2.5,2.7,blue)
            oval(k,x+3,y,1.4,1.5)
            rail(x-5,y-3,x+2,y+4,blue)
            oval('ffffda',x-1.5,y-3,3.7,1.4)
            oval('265463',x-1.5,y-3,3,.85)
        elif i==4:
            for u,h in [(-3,6),(0,4),(3,1)]:
                rail(x+u-1.6,y-h,x+u+1.6,y+5,bread)
                line('fff6c3',x+u-.7,y-h+.7,x+u-.7,y+3,w=.75)
                line('392224',x+u,y-h,x+u,y-h-1)
        else:
            for u,v,p in [(-2,-1,red),(2,1,blue)]:
                bead(x+u,y+v,3.5,3.5,p)
                for a in [-1,0,1]:
                    line(p.split()[0],x+u-2+a,y+v+2,x+u+1+a,y+v-2,w=.45)
            line('ffcf80',x+2,y,x+4,y-6,w=.7)
    else:
        if i%2:
            poly(k,x-6,y+4,x-6,y,x+2,y-5,x+5,y-3,x+5,y+4)
            poly('fff195',x-5,y,x+2,y-4,x+4,y-2)
            poly('ffbf42',x-5,y,x+4,y-2,x+4,y+3,x-5,y+3)
            for u,v in [(-3,1),(1,0),(3,2)]:
                oval('ba6424',x+u,y+v,.75,.7)
        else:
            bead(x,y,5.6,4,red if i==0 else gold)
            bead(x,y-2,5.5,2.6,'fff9bc ffe075 ffab2b c57219')
            oval('be5425',x,y-2,1.8,1)

def fascia(x,y,X,p):
    rail(x,y,X,y+4,p,True)
    if shop==2:
        for u in range(x+2,X-1,2):
            line('ffe195',u,y+1,u-1,y+2,u,y+3,w=.75)
    for u in (x+2,X-2):
        bead(u,y+2,.6,.6)
def ice(x,y,X):
    for _ in range((X-x)*2):
        u=r.uniform(x+1,X-1)
        v=r.uniform(y-3,y)
        poly(r.choice(steel.split()[:2]),u-1,v,u,v-2,u+1,v,u,v+1)
def glass(x,y,X):
    layer=Image.new('RGBA',im.size)
    g=ImageDraw.Draw(layer)
    g.rectangle(xy(x,y-10,X,y),'#77dcff15')
    for u in (x+2,X-11):
        for a in [0,2]:
            g.line(xy(u+a,y-1,u+a+7,y-10),'#e6ffff50',5 if not a else 2)
    im.alpha_composite(layer)
    line('caffff',x,y-10,X,y-10,w=.8)

for shop,name in enumerate(names):
    cold=shop in (1,3)
    mat=steel if cold else bread if shop==2 else wood
    start(48,64)
    shadow(48,64)
    rail(3,5,45,60,'72402e 482329 321b24 22151c' if not cold else '619599 355065 1b2a40')
    for x in range(8,44,6):
        line('253449' if cold else '3c1e1e',x,6,x,56)
    for x in (2,42):
        post(x,5,61)
    rail(1,3,47,8,mat,True)
    rail(4,1,44,5,mat)
    for row,y in enumerate([21,37,53]):
        if cold:
            line('b4ffff',6,y-12,42,y-12,w=1)
        if shop==3:
            ice(6,y,42)
            ice(6,y-4,42)
        count=4 if shop==0 or (shop==4 and row!=2) else 3
        for j in range(count):
            x=6+(j+.5)*36/count
            i=[[0,0,4],[1,3,1],[5,2,5]][row][j] if shop==5 else (j+row)%4
            if shop in (0,1,2):
                goods(x-1,y-8,i if shop!=2 else row)
            goods(x,y-(5 if shop in (3,4,5,6) else 3.5),row if shop==2 else i)
        if shop==3:
            ice(6,y+1,42)
        if cold or (shop==6 and row>0):
            glass(5,y,43)
        fascia(2,y,46,steel if shop==6 and row>0 else mat)
        if shop==0:
            for u in [6,15,24,33,42]:
                rail(u-1,y-3,u+1,y+4,wood)
    rail(5,57,43,60,dark)
    if cold:
        for x in range(8,32,2):
            line('8aaeb9',x,58,x,59)
        oval('85f578',38,58.5,.8,.8)
    save('shelf_wall_'+name)

    start(32,32)
    shadow(32,32)
    poly(k,1,7,31,7,29,29,3,29)
    rail(1,5,31,10,mat)
    rail(3,17,29,29,dark,True)
    for x in (1,29):
        line(mat.split()[1],x,7,x,19,w=1.5)
    for row in range(2):
        y=9+row*7
        if shop==3:
            ice(3,y+2,29)
        for j in range(3 if shop==0 else 2):
            goods(7+9*j if shop==0 else 10+j*12,y,[[4,0],[5,2]][row][j] if shop==5 else (row*2+j)%4)
    if cold:
        glass(3,20,29)
    fascia(2,19,30,mat)
    fascia(3,24,29,mat)
    for x in (2,27):
        rail(x,17,x+3,29,mat)
        bead(x+1.5,20,1,1)
    save('crate_display_'+name)

if __name__ == '__main__':
    sheet=Image.new('RGBA',(416,160))
    for y in range(0,160,32):
        for x in range(0,416,32):
            sheet.paste(items['shop_floor_tile_wood.png'],(x,y))
    for j,name in enumerate(names):
        for kind,x,y in [('shelf_wall',7,4),('crate_display',15,73)]:
            sheet.alpha_composite(items[f'shop_{kind}_{name}.png'],(x+59*j,y))
    sheet.alpha_composite(items['shop_counter_wood_front.png'],(176,108))
    sheet.alpha_composite(items['shop_door_wood_front.png'],(73,108))
    sheet=sheet.resize((1664,640),Image.Resampling.NEAREST)
    if '--write' not in sys.argv:
        buf=io.BytesIO()
        sheet.save(buf,'PNG')
        print(base64.b64encode(buf.getvalue()).decode())
        sys.exit()
    
    items['tiendas_contact_sheet.png']=sheet
    table='| PNG | Tamaño (px) | Colores RGBA |\n|---|---:|---:|\n'
    for file,img in items.items():
        table+=f'| `{file}` | {img.width} × {img.height} | {len(set(img.get_flattened_data()))} |\n'
    out.mkdir(parents=True,exist_ok=True)
    if '--correcciones' in sys.argv:
        items={f:items[f] for f in ('shop_shelf_wall_bazar.png','shop_crate_display_bazar.png','shop_floor_tile_wood.png','tiendas_contact_sheet.png')}
    elif any((out/f).exists() for f in [*items,'README.md']):
        sys.exit('Hay archivos existentes. Se cancela para preservarlos.')
    for file,img in items.items():
        with (out/file).open('wb') as stream:
            img.save(stream,'PNG')
    with (out/'README.md').open('w',encoding='utf8') as stream:
        stream.write("""# VDC-L4-06-ART · Tiendas de Vicuña

Bazar con conservas de tapa a cuadros, velas, greda, taza esmaltada, lana y mimbre. Piso de tablas con veta continua y juntas alternadas. Usar `--write --correcciones` para renovar solo estas tres piezas, la lámina y el inventario.

17 candidatos para revisión del propietario. La lámina QA muestra de izquierda a derecha verdulería, carnicería, panadería, pescadería, especias, bazar y quesería. Cada columna empareja la estantería con su exhibidor. El fondo repite la baldosa. Ampliación 4× con vecino más cercano.

## Distribución e importación

Colocar las estanterías contra los muros, los exhibidores en el pasillo dejando libre el acceso y el mostrador al fondo con el comerciante detrás. Usar la puerta en la entrada y repetir el piso cada 2 unidades en ambos ejes.

Para los 17 sprites usar Sprite (2D and UI), Single, PPU 16, Point, Compression None, Alpha Is Transparency y pivot BottomCenter (0.5, 0). Excluir la lámina de la integración.

## Inventario

Valores RGBA distintos por PNG, incluido el transparente cuando existe. Dibujo a 4× y reducción LANCZOS con alfa premultiplicado en Pillow. El generador `../../tools/tiendas.py` (Python 3 y Pillow 12.3) emite una vista previa en base64 por defecto. La opción `--write` exige destinos libres.

"""+table)
