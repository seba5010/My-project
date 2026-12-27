"""Láminas con cada local: su fachada y su interior."""
import re,os,glob,json
from PIL import Image,ImageDraw,ImageFont
Q='Reports/QA_Capturas/'; I=Q+'interiores/'
src=open('Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs',encoding='utf-8').read()
fac=dict(re.findall(r'\{ "(VIC-\d+)", "(Assets/[^"]+Facades/[^"]+)" \}',src))
puerta={a:(b,c) for a,b,c in re.findall(r'\{ "(VIC-\d+)",\s*\("(\w+)",\s*"([^"]+)"',src)}
ints={re.sub(r'^\d+_','',os.path.basename(f)[:-4]):f for f in glob.glob(I+'*.png')}
ints['banco_patito']=Q+'16_banco_patito_interior.png'
ints['carniceria_huachalomo']=ints.get('carniceria')
extra={'VIC-003':('iglesia','Iglesia del Pueblo'),'VIC-031':('bomberos','Cuerpo de Bomberos'),'VIC-033':('registro_civil','Registro Civil'),
 'VIC-041':('colegio_aplicados','Colegio Los Aplicados'),'VIC-043':('cachivache','Tienda El Cachivache')}
sin={'VIC-002':'Municipalidad','VIC-040':'Liceo El Despertar','VIC-042':'Colegio El Recreo','VIC-044':'Escuela de Lenguaje El Trabalenguas'}
nuevos=[('cafeteria_aroma','Cafetería El Aroma Copuchento'),('cafe_isolda','Café Doña Isolda'),('heladeria_fruta','Heladería La Fruta Loca')]
L=[]
for v in sorted(fac):
    if v in puerta: L.append((v[4:],puerta[v][1],fac[v],puerta[v][0],'Con su puerta puesta'))
    elif v in extra: L.append((v[4:],extra[v][1],fac[v],ints.get(extra[v][0]),'Adentro dibujado, falta su personal'))
    elif v in sin: L.append((v[4:],sin[v],fac[v],None,'Falta dibujar adentro'))
    else: print('??',v)
for n,(k,t) in zip(('65','68','70'),nuevos): L.append((n,t,None,ints[k],'Nuevo: falta la fachada'))
R='Assets/_Projet/Resources/'
def arma(id):
    """Arma el interior desde su plano, igual que el juego: fondo, muebles y personal por orden de pie."""
    d=json.load(open(R+f'Interiores/{id}.json',encoding='utf-8')); Z=3
    W,H=d['anchoPx'],d['altoPx']
    S=Image.open(R+d['fondo']+'.png').convert('RGBA').resize((W*Z,H*Z),Image.NEAREST)
    c=[(m['pieY'],0,m) for m in d['muebles']]+[(q['pieY'],1,q) for q in d['personas']]
    for _,t,m in sorted(c,key=lambda z:(-z[0],z[1])):
        if t==0:
            im=Image.open(R+m['sprite']+'.png').convert('RGBA'); im=im.resize((im.width*Z,im.height*Z),Image.NEAREST)
            S.alpha_composite(im,(round(m['x']*Z),round((H-m['pieY']+m['desdePieSprite'])*Z)-im.height))
        else:
            h=Image.open(R+f"Interiores/Personal/{m['personaje']}.png").convert('RGBA').crop((0,0,128,128)).resize((40*Z,40*Z),Image.LANCZOS)
            S.alpha_composite(h,(round((m['x']-20)*Z),round((H-m['pieY'])*Z)-h.height))
    o=Q+f'locales/adentro_{id}.png'; S.save(o); return o
F=lambda s:ImageFont.truetype('C:/Windows/Fonts/segoeuib.ttf',s)
CW,CH=1180,470; FW,IW,AH=460,680,380
def cabe(im,w,h):
    e=min(w/im.width,h/im.height)
    if e>=1: e=int(e); return im.resize((im.width*e,im.height*e),Image.NEAREST)
    return im.resize((int(im.width*e),int(im.height*e)),Image.LANCZOS)
P=8; pags=[L[i:i+P] for i in range(0,len(L),P)]
for n,pg in enumerate(pags,1):
    filas=(len(pg)+1)//2
    S=Image.new('RGB',(CW*2+60,filas*(CH+20)+90),(38,32,30)); d=ImageDraw.Draw(S)
    d.text((24,18),f'Locales de la ciudad, por fuera y por dentro ({n} de {len(pags)})',font=F(38),fill=(255,226,160))
    for i,(num,nom,f,a,est) in enumerate(pg):
        x=20+(i%2)*(CW+20); y=80+(i//2)*(CH+20)
        d.rounded_rectangle((x,y,x+CW,y+CH),14,fill=(62,53,48))
        d.text((x+16,y+10),f'{num}  {nom}',font=F(30),fill=(255,255,255))
        w=d.textlength(est,font=F(20)); col=(150,220,150) if est.startswith('Con') else (255,196,110)
        d.text((x+CW-16-w,y+20),est,font=F(20),fill=col)
        if a and not a.endswith('.png'): a=arma(a)
        for img,x0,ww in ((f,x+14,FW),(a,x+14+FW+12,IW)):
            y0=y+66; d.rectangle((x0,y0,x0+ww,y0+AH+6),fill=(150,190,205) if ww==FW and img else (30,26,24))
            if img and os.path.exists(img):
                im=cabe(Image.open(img).convert('RGBA'),ww-8,AH)
                S.paste(im,(x0+(ww-im.width)//2,y0+(AH+6-im.height if ww==FW else (AH+6-im.height)//2)),im)
            else:
                t='Pendiente'; d.text((x0+ww/2-d.textlength(t,font=F(26))/2,y0+AH/2-16),t,font=F(26),fill=(150,140,130))
                if img: print('NO EXISTE',nom,img)
    S.save(f'{Q}locales/locales_{n}.png')
print(len(L),'locales',len(pags),'laminas'); print([x[1] for x in L if not x[3]])
