"""Lámina con todos los locales: fachada y todos sus interiores, leídos de lo que está instalado en el juego. Uso (desde la raíz): hoja_locales.py"""
import json,re,glob
from PIL import Image,ImageDraw,ImageFont
R='Assets/_Projet/Resources/'; F=lambda s: ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',s)
def interior(i):
    d=json.load(open(f'{R}Interiores/{i}.json',encoding='utf-8')); im=Image.open(R+d['fondo']+'.png').convert('RGBA'); k=im.size[0]/d['anchoPx']; H=im.size[1]; c=[]
    for m in d['muebles']: s=Image.open(R+m['sprite']+'.png').convert('RGBA'); c.append((m['pieY'],s,round(m['x']*k),H-round((m['pieY']-m.get('desdePieSprite',0))*k)-s.size[1]))
    for p in d['personas']:
        try: s=Image.open(f"{R}Interiores/Personal/{p['personaje']}.png").convert('RGBA').crop((0,0,128,128)).resize((40,40),Image.LANCZOS)
        except FileNotFoundError: continue
        c.append((p['pieY'],s,round(p['x']*k)-20,H-round(p['pieY']*k)-39))
    for _,s,x,y in sorted(c,key=lambda t:-t[0]): im.alpha_composite(s,(max(0,x),max(0,y))) if x>=0 and y>=0 else im.paste(s,(x,y),s)
    return im.convert('RGB'),d
FA=dict(banco_patito='banco_patito',club_compadres='club_social',teatro_municipal='teatro_municipal_vicuna_v2',fuente_chuchoca='fuente_soda',museo_sacro='museo_arte_sacro_vicuna_v2',olla_pela='restaurante_esquina',optica_charqui='optica',reloj_atrasado='restaurante_reloj',cuchara_palo='restoran_cuchara',pueblito_artesanos='pueblito_artesanos',casa_cultura='casa_cultura_vicuna_v2',museo_insectos='museo_entomologico',heladeria_escarcha='heladeria',cafe_once='cafe',panaderia_porfiada='panaderia',chancha_dorada='restaurante_chancha',tacita_greda='cafeteria_tacita',farmacia_cataplasma='farmacia',supermercado_cojo='supermercado',zapateria_callo='zapateria',bodega_yapa='bodega',hotel_viento='hotel_viento',hotel_siesta='hotel_siesta',casona_damasco='hotel_damasco',correo_pueblo='correo',municipalidad='municipalidad_vicuna_v2',iglesia='iglesia_inmaculada',liceo_despertar='liceo',casino_peso_perdido='casino_peso',tienda_cachivache='tienda_cachivache')
src=open('Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs',encoding='utf-8').read()
L=re.findall(r'\{ "((?:VIC|EXT)-\w+)", \("(\w+)",\s*"([^"]+)"',src); L.sort(key=lambda t:(t[0][:3]!='VIC',t[0]))
def pasos(i):
    v=[i]
    for x in v:
        for p in json.load(open(f'{R}Interiores/{x}.json',encoding='utf-8')).get('pasos') or []:
            q=p['destino']
            if not q.startswith('@') and q not in v: v.append(q)
    return v
AH=300; filas=[]; faltan=[]; tot=0
for cod,i,n in L:
    f=FA.get(i,i); f=f if 'vicuna' in f else f+'_vicuna'; g=glob.glob(f'{R}Exterior/facade_{f}.png')
    if not g: faltan.append((i,f))
    ims=[Image.open(g[0]).convert('RGBA')] if g else []; bg=Image.new('RGBA',ims[0].size,(196,206,214)) if ims else None
    if ims: bg.alpha_composite(ims[0]); ims=[bg.convert('RGB')]
    for x in pasos(i): ims.append(interior(x)[0]); tot+=1
    filas.append((cod,n,[m.resize((max(1,round(m.size[0]*AH/m.size[1])),AH),Image.LANCZOS) for m in ims]))
print('locales',len(filas),'interiores',tot,'sin fachada',faltan)
W=2700; hojas=[]; y=0; cel=[]
for cod,n,ims in filas:
    x=0; lineas=[[]]
    for m in ims:
        if x+m.size[0]>W-40: lineas.append([]); x=0
        lineas[-1].append((x,m)); x+=m.size[0]+14
    cel.append((n,lineas,max(a+m.size[0] for l in lineas for a,m in l)))
# dos locales por fila cuando caben
rows=[]; 
for c in cel:
    if rows and len(c[1])==1 and all(len(q[1])==1 for q in rows[-1]) and sum(q[2]+50 for q in rows[-1])+c[2]<W-40: rows[-1].append(c)
    else: rows.append([c])
alto=[46+max(len(q[1]) for q in r)*(AH+14)+20 for r in rows]
part=[]; ac=[]; h=0
for r,a in zip(rows,alto):
    if h+a>4200: part.append(ac); ac=[]; h=0
    ac.append((r,a)); h+=a
part.append(ac)
for k,p in enumerate(part,1):
    o=Image.new('RGB',(W,sum(a for _,a in p)+30),(34,28,24)); d=ImageDraw.Draw(o); y=20
    for r,a in p:
        x0=20
        for n,lineas,w in r:
            d.text((x0,y),n,fill=(255,214,110),font=F(28))
            for j,l in enumerate(lineas): [o.paste(m,(x0+x,y+42+j*(AH+14))) for x,m in l]
            x0+=w+50
        y+=a
    o.save(f'Reports/QA_Capturas/interiores/TODOS_LOS_LOCALES_{k}.png'); print(k,o.size)
