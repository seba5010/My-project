"""Plano documental VDC-L6-01. Python 3.10+ y Pillow. Solo escribe el PNG vecino."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import random

out = Path(__file__).resolve().parent.parent
art = out.parents[2] / "Art/Environment"
decor = art / "Decorations"
stage = art / "VicunaGeo2026/Candidatos/cand_decor_escenario_plaza_mistral.png"
ink, cream, coral = "#123d40", "#faf7ed", "#ac452c"
im = Image.new("RGB", (1680, 1290), cream)
d = ImageDraw.Draw(im, "RGBA")
def label(x,y,msg,size=21,color=ink,bold=False,anchor="lm"):
    for name in (("arialbd.ttf","DejaVuSans-Bold.ttf") if bold else ("arial.ttf","DejaVuSans.ttf")):
        try:
            font = ImageFont.truetype(name,size)
            break
        except OSError:
            font = ImageFont.load_default()
    d.text((x,y),msg,font=font,anchor=anchor,fill=color)

def pt(x,y):
    return round(80+40*(x-26)), round(164+40*(28-y))

def box(x,y,w,h):
    return (*pt(x-w/2,y+h/2), *pt(x+w/2,y-h/2))

d.rectangle((0,0,1680,115),ink)
label(65,55,"Plaza Gabriela Mistral",48,cream,True)
label(660,59,"VICUÑA    /    VALLE DEL ELQUI",22,"#b9d9bb",True)
label(1608,59,"VDC–L6–01     /     V.1",22,cream,True,"rm")
# La máscara representa suelo y huellas de diseño, no texturas de producción.
mask = Image.new("L",im.size)
m = ImageDraw.Draw(mask)
m.rectangle(box(40,15,24,22),255)
for x,y,w,h in [(40,12,28,3),(37,15,3,26),(42,15,8,19),(47,16,2.5,18),
                (42,24,12,2),(32,22,7,4),(32,16,6,2),(50,16,4,5),(42,5,10,5)]:
    m.rectangle(box(x,y,w,h),0)
for a,b in [((27,3),(37,12)),((53,3),(47,12)),((27,27),(37,25)),((53,27),(47,20))]:
    m.line([pt(*a),pt(*b)],0,84)
d.rectangle(box(40,15,28,26),"#c5c9ca")
for i in range(3,28):
    d.line([pt(26,i),pt(54,i)],(65,80,88,40))
for i in range(27,54):
    d.line([pt(i,2),pt(i,28)],(65,80,88,40))
for r,c in [(1,"#586e61"),(7,"#ede9d9"),(15,"#71944e"),(23,"#9dbb69")]:
    im.paste(c,(0,0,*im.size),mask.filter(ImageFilter.BoxBlur(r//2)).point(lambda v: 255 if v==255 else 0))
rng = random.Random(41)
for _ in range(10000):
    x,y = rng.randrange(80,1200),rng.randrange(164,1204)
    if mask.getpixel((x,y)):
        d.line((x,y,x+2,y-2),rng.choice([(44,86,44,50),(252,245,154,90)]),2)
for x in range(26,55,2):
    label(pt(x,28)[0],142,str(x),17,ink,True,"mm")
for y in range(2,29,2):
    label(48,pt(26,y)[1],str(y),17,ink,True,"mm")
d.rectangle(box(40,15,28,26),outline=ink,width=3)
# Recorridos indicativos
def trail(nodes):
    for a,b in zip(nodes,nodes[1:]):
        n = max(1,round(2.3*((a[0]-b[0])**2+(a[1]-b[1])**2)**.5))
        for i in range(n):
            x,y = pt(*(u+(v-u)*i/n for u,v in zip(a,b)))
            d.ellipse((x-4,y-4,x+4,y+4),"#287477")
trail([(27,2),(27,12),(53,12),(53,3),(47,12),(47,24),(37,24),(37,3),(27,3)])
trail([(27,3),(37,12)])
trail([(37,24),(37,28)])
trees = [(29.3,7.4),(34.6,14),(29.4,14),(50,18.6),(51.5,8.6),(44.5,21.9)]
palms = [(28.2,20),(51.8,20),(34.7,4.3),(49,4)]
benches = [(32,15.5),(31.7,9.8),(49.7,10),(50,18),(33,24.4)]
lamps = [(28,10),(35,10),(38.7,9.8),(45.3,9.8),(52.5,10),(35.4,17.5),(48.5,23)]
for x,y in trees+palms:
    d.ellipse(box(x+.6,y-.3,4.4,1.7),(31,64,55,64))
def sprite(name,x,y):
    p = stage if name=="stage" else decor/(name+".png")
    obj = Image.open(p).convert("RGBA")
    obj = obj.resize(tuple(round(v*2.5) for v in obj.size),Image.Resampling.NEAREST)
    u,v = pt(x,y)
    im.paste(obj,(u-obj.width//2,v-obj.height),obj)

objects = [("decor_monumento_mistral",42,14),("decor_pileta_mistral",42,18),("stage",42,6),
           ("decor_carrito_feria_elqui",50,15)]
for key,coords in [("decor_arbol_pimiento",trees),("decor_palmera_patrimonial_vicuna",palms),
                   ("decor_banca_vicuna",benches),("street_lamp_vicuna",lamps),
                   ("decor_planter_bougainvillea",[(38.9,17.5),(45.2,17.5),(38,6),(46,6)])]:
    objects.extend((key,x,y) for x,y in coords)
for name,x,y in sorted(objects,key=lambda a:-a[2]):
    sprite(name,x,y)
for x,txt in [(30.5,"TELAR"),(33.7,"GREDA")]:
    d.rounded_rectangle(box(x,22,3,2.6),8,"#ffe3bd",coral,4)
    label(*pt(x,22.3),txt,17,coral,True,"mm")
    label(*pt(x,21.6),"NUEVO",14,coral,True,"mm")
for i,(x,y) in enumerate([(39.4,20),(38.7,15),(42,4.5),(29,20.5),(51.8,15),(29,8.5)],1):
    d.ellipse(box(x,y,.95,.95),coral if i in (4,5) else ink,cream,2)
    label(*pt(x,y),str(i),21,cream,True,"mm")
d.rectangle((1235,164,1636,1204),ink)
label(1266,208,"N  ↑     /     PLANO PEATONAL",20,"#c9dfac",True)
for i,(title,sub) in enumerate([
    ("Pileta central","Agua y descanso al norte"),
    ("Memorial v5","Ancla protegida  (42, 14)"),
    ("Escenario cultural","Posición R24  (42, 6)"),
    ("Feria artesanal","Dos módulos nuevos"),
    ("Mote con huesillo","Nuevo · carro de referencia"),
    ("Paseo de sombra","Bancas junto a los jardines")],1):
    y = 209+i*105
    label(1266,y,f"0{i}   {title}",23,cream,True)
    label(1266,y+34,sub,20,"#c8dad5")
d.line((1266,910,1605,910),"#71918a")
for i,(c,t) in enumerate([("#a0bf68","Césped y borde nuevos"),("#c5c9ca","Cemento peatonal"),("#ffe3bd","Actividad comercial nueva")]):
    y = 952+i*51
    d.rectangle((1266,y-10,1286,y+10),c)
    label(1302,y,t,19,cream)
label(1266,1115,"• • •   Recorrido sugerido",20,"#b2e4de",True)
label(1266,1163,"Acceso SO desde San Martín",19,cream)
label(80,1249,"↑  Restaurante vía cruce (24, 1)     /     Sur · Chacabuco",20,ink,True)
label(805,1249,"4 unidades",19)
d.rectangle((925,1243,1085,1255),ink)
d.rectangle((1005,1243,1085,1255),cream,ink,2)
label(1235,1249,"Maqueta de composición · 40 px/u",20,ink,True)
im.save(out/"maqueta_plaza_v1.png")

