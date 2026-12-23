from pathlib import Path
from PIL import Image,ImageDraw
import numpy as np,pickle,collections,shutil
o=Path('Reports/L4_12/FRAMES')
t=o/'tiras'
data=pickle.load(open(o/'datos.bin','rb'))
names=sorted(set(n for n,k in data))
import csv,base64
issues={}
fix={}
def add(n,k,ids,msg,level='Alta',flip=False):
 for key in k.split():
  for i in ids:
   issues[n,key,i]=(msg,level)
   if flip:fix.setdefault((n,key),{})[i]=(-1,i)
R='rnormal'
C='rnormal rbchef rnchef'
E='extended'
def giro(n,k,ids,msg='Perfil derecho en secuencia izquierda'):
 add(n,k,ids,msg,flip=True)
for n in ['elena','marina','sofia']:
 add(n,R,range(20,32),'Corte horizontal de pelo, gorro o corona en el perfil. Muy visible al avanzar a la derecha')
add('sofia',R,[16],'Fragmento de otra cabeza debajo de los zapatos')
add('sofia',R,[17,18],'Cambio vertical de 11 px en reposo junto al recorte de la corona','Media')
add('bruno',R,[29,30,31],'Cambio de escala al caminar. La coronilla sube 11 y 3 px y baja 10 px')
add('amelia',R,[27],'Botas suspendidas y sombrero 7 px más arriba','Media')
add('amelia',R,range(28,32),'Sombrero cortado en horizontal','Media')
add('marina',R,[11,13,51,52,54,55],'Suelas o base de la caja por encima del piso. Restos tenues debajo','Media')
add('lucas',R,[36,38,39],'Apoyo sólido 6 px por encima del piso','Media')
add('lucas',R,range(60,64),'Pelo cortado en la celebración')
add('elena',R,range(60,64),'Recorte superior del cabello y manos en la celebración')
add('mauricio',R,[28,29,30,31,36,37,38,39],'Coronilla recortada y plana')
add('mauricio',R,[13],'Suela suspendida y pelo recortado','Media')
add('mauricio',R,[57,59],'Apoyo elevado al servir','Media')
add('mauricio','rbchef',[56],'Plato a la altura del cuello y cuerpo superpuesto')
add('tomas',R,[59],'Suelas suspendidas al servir','Media')
add('diego_serena',R,[53],'Trazo horizontal separado sobre la cabeza','Baja')
add('tori',C,[24,26,27],'Restos finos sobre la gorra','Baja')
add('tori',C,[9,10,11],'La cabeza oscila 5 px durante el paso de espalda','Media')
add('nico',C,[9],'Coronilla sólida sube 3 px y la suela queda 2 px sobre la guía. Misma identidad y dirección','Baja')
add('nico',C,[22,23],'Cambio de altura al caminar de perfil. Revisar escala de la zancada','Media')
add('mario',C,[14],'Apoyo sólido a Y=120. Diferencia de 1 px con el apoyo vecino, sin corte visible','Observación')
add('lucas',R,[20,21,22,23,28,29,30,31],'Marchas izquierda y derecha intercambiadas')
fix['lucas',R]={i:(1,i+8 if i<24 else i-8) for i in [20,21,22,23,28,29,30,31]}
giro('tomas',R,range(28,32),'Camina a la izquierda en la marcha derecha')
giro('sebas',C,[44,46],'Cocina a la izquierda entre poses derechas')
for n in ['alex','duvan']:
 giro(n,'rbchef',range(20,24))
 giro(n,'rbchef',range(24,28),'Mira a la izquierda en reposo derecho')
giro('duvan','rnchef',range(24,28),'Mira a la izquierda en reposo derecho')
giro('mauricio','rnchef',[17,19,21,23])
giro('mauricio','rnchef',[25,27,29,31],'Perfil izquierdo intercalado en secuencia derecha')
giro('seba','rbchef rnchef',[19,23])
for n,ids in [('alex',[25,26]),('andres_arica',[26]),('conny',[26]),('diego_serena',[26,27,59]),('seba',[11,57,59]),('sebas',[57,59]),('jorge',[25,26]),('zack',[24,25,26,27]),('sebas',[24,26,27])]:
 giro(n,E,ids)
giro('amaro',E,[13],'Giro a la izquierda al sentarse hacia la derecha')
giro('jorge',E,[29,30],'Giro a la izquierda en salto derecho')
for n in ['camilo','rafa','erin']:
 giro(n,E,[24,25,27,28,29,31],'Sentidos de salto lateral invertidos')
add('diego_serena',E,[28,29],'Salto derecho empieza de perfil izquierdo y pasa a frontal')
add('sebas',E,[20,22,23],'Alterna perfil y espalda durante el salto hacia arriba')
add('sebas',E,[28,29,30,31],'Salto frontal en la fila derecha')
add('zack',E,[28,29,30,31],'Salto frontal en la fila derecha')
add('seba',E,[58],'Gesto hacia la derecha en conversación izquierda','Media')
for n in ['diego_vallenar']:
 giro(n,E,[24,27])
 giro(n,E,[28,31],'Perfil izquierdo en salto derecho')
base=Path('Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/FramesFix')
for (n,k),mapping in fix.items():
 p=next(Path('Assets/_Projet/Generated/CharacterSprites',n).rglob('movimientos_'+k+'_reconstructed.png'))
 dest=base/n
 dest.mkdir(parents=True,exist_ok=True)
 rows=sorted(set(i//4 for i in mapping))
 source='<defs><image id="hoja" width="512" height="2048" href="data:image/png;base64,'+base64.b64encode(p.read_bytes()).decode()+'"/></defs>'
 for comp in [False,True]:
  w,h=(1024,len(rows)*156) if comp else (512,2048)
  svg=f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">'+source
  if comp:svg+='<rect width="100%" height="100%" fill="#c2ced5"/>'
  for j,row in enumerate(rows if comp else range(16)):
   for after in ([0,1] if comp else [1]):
    x=512*after if comp else 0;y=j*156+24 if comp else j*128
    if comp:
     label=('Después' if after else 'Antes')+f' · {n} · {k} · {row*4}–{row*4+3}'
     svg+=f'<text x="{x+10}" y="{y-6}" font-family="sans-serif" font-size="15">{label}</text><path d="M{x} {y+121}h512" stroke="red"/>'
    for c in range(4):
     i=row*4+c
     sign,src=mapping.get(i,(1,i)) if after else (1,i)
     tr='translate(128 0) scale(-1 1)' if sign<0 else ''
     svg+=f'<svg x="{x+128*c}" y="{y}" width="128" height="128" overflow="hidden"><g transform="{tr}"><use href="#hoja" x="{-128*(src%4)}" y="{-128*(src//4)}"/></g></svg>'
  (dest/(k+('_comparativa' if comp else '_candidato')+'.svg')).write_text(svg+'</svg>',encoding='utf8')
md=['# Auditoría de fotogramas · 17 de diciembre de 2026','',
'**Entregada para revisión.** 36 personajes, 123 hojas y 7.872 celdas. Revisar primero los perfiles invertidos de Lucas, Tomás y Sebas, la ropa de chef de Mauricio y los cortes de Elena, Marina y Sofía.','',
'## Alcance y lectura','',
'Se cotejaron las 64 referencias normales por personaje con GUID e identificadores de CharacterSO. Se incluyeron las dos variantes de chef y Extended de 29 personajes. Los clips .anim referencian 35 hojas normales y las 87 adicionales. Se excluyeron las versiones normalized y siete duplicados con nombre propio sin vínculo normal. Cada .meta reconstruido confirmó de forma independiente 4 × 16 celdas de 128 × 128. Índices desde cero, de izquierda a derecha y de arriba abajo.','',
'La línea roja de 1 px está detrás del personaje en Y=121. Marco rojo indica defecto visual, ámbar indica señal por revisar. La revisión visual combinó mosaicos reducidos con ampliaciones selectivas. Falta la aprobación humana de las tiras. Sin prueba en Unity.','',
'No hubo celdas vacías, casi vacías (menos del 25 % de la mediana de su hoja) ni píxeles en el borde físico. Sí hay recortes ya incorporados al dibujo. Con alfa positivo, 7.640 bases llegan a Y=121 y 232 corresponden al vuelo de Extended en Y=111 o 99. La transparencia residual puede ocultar pies flotantes. No confirmé sustituciones de personaje ni cambios bruscos de ropa dentro de una misma acción. El muestreo no descarta defectos finos.','',
'**Nico 9 y Mario 14.** En las tres hojas de pie, Nico pasa de Y=20 a 17 en la coronilla sólida y Mario de 20 a 21. Con alfa positivo sus coronillas permanecen en 16 y 20 respectivamente. Mario 14 no supera el umbral de 2 px. Ambos conservan la espalda y el vestuario. En Extended están sentándose de perfil y el descenso es coherente con la acción.','',
'## Evidencia por personaje','',
'| Personaje | Hojas | Celdas en rojo | Candidatos y comparativas |','|---|---|---:|---|']
table=['## Hallazgos visuales','','| Personaje | Hoja | Fotograma (fila, columna) | Defecto | Gravedad |','|---|---|---|---|---|']
with open(o/'mediciones.csv','w',encoding='utf-8-sig',newline='') as file:
 writer=csv.writer(file)
 writer.writerow('personaje hoja fotograma fila columna cima_alfa100 variacion_y base_alfa100 area_alfa100 pixeles_separados diferencia_torso diferencia_cabeza cima_alfa0 base_alfa0 alertas'.split())
 total=0
 for n in names:
  a=Image.open(t/f'qa_strip_{n}.png')
  dr=ImageDraw.Draw(a)
  keys=[k for nn,k in data if nn==n]
  count=0
  for h,k in enumerate(keys):
   fs=data[n,k]
   for i,(top,foot,stray,area,col,head,box) in enumerate(fs):
    row,c=divmod(i,4)
    prev=fs[i-1] if c else fs[i]
    dy=top-prev[0]
    dc=round(np.abs(col-prev[4]).mean(),1)
    dh=round(np.abs(head-prev[5]).mean(),1)
    flags=[]
    if abs(dy)>2:flags.append('altura')
    if foot<119:flags.append('apoyo')
    if stray:flags.append('isla')
    if dc>45:flags.append('color')
    if dh>30:flags.append('identidad o giro')
    if k==E and 16<=i<32:flags=[v for v in flags if v not in ('altura','apoyo','color')]+['salto']
    writer.writerow([n,k,i,row,c,top,dy,foot,area,stray,dc,dh,box[1],box[3]-1,','.join(flags)])
    x=h*512+c*128;y=row*146
    red=False
    if (n,k,i) in issues:
     msg,level=issues[n,k,i]
     red=level!='Observación'
     count+=red
     table.append(f'| [{n}]({n}.png) | {k} | {i} ({row}, {c}) | {msg} | {level} |')
    if red or (n,k,i) in issues or (flags and flags!=['salto']):
     dr.rectangle((x,y,x+127,y+145),outline='#d00021' if red else '#ae6a00',width=3 if red else 1)
  a.save(o/(n+'.png'),compress_level=1)
  total+=count
  links=' · '.join(f'[{k}](../../../{base.as_posix()}/{n}/{k}_comparativa.svg)' for k in keys if (n,k) in fix)
  md.append(f'| [{n}]({n}.png) | [ {len(keys)} ](tiras/qa_strip_{n}.png) | {count} | {links or "—"} |')
md+=['',f'**{total} celdas en rojo** contando cada uniforme por separado. Los candidatos son composiciones SVG autónomas con el PNG original incrustado, para abrir en navegador. Cada comparativa tiene al lado su archivo _candidato.svg de 512 × 2048 transparente. Lucas intercambia las filas de marcha. Los demás aplican reflejo horizontal solo a perfiles concretos. Revisar accesorios asimétricos antes de aceptar. No se reconstruyeron partes ausentes ni se sustituyeron gestos frontales ambiguos.','',
'## Criterios automáticos','',
'[Mediciones de las 7.872 celdas](mediciones.csv). Se midió la silueta con alfa positivo y con alfa mayor que 100. La variación vertical compara fotogramas consecutivos dentro de cada fila de cuatro. Una subida tiene signo negativo. Se señalan diferencias superiores a 2 px y bases sólidas por encima de Y=119. Se conserva el dato de salto aunque se excluya del marcado de altura. Sentarse, levantar cajas, alzar brazos y los sombreros pueden cambiar el extremo superior sin fallo anatómico.','',
'Las islas se buscan por conectividad en una máscara reducida a 32 × 32 y se cuentan píxeles con alfa mayor que 40. Incluyen destellos intencionales. Se compararon medias RGB del torso central (diferencia mayor de 45), miniaturas de cabeza (más de 30) y perfiles enfrentados con y sin reflexión. Brazos y platos alteran el color medido. Estas señales orientan la inspección y no prueban identidad. El rojo prevalece sobre el ámbar. Alta indica corte o dirección incompatible, media indica discontinuidad visible y baja indica detalle menor.','']+table
(o/'AUDITORIA_FRAMES.md').write_text('\n'.join(md)+'\n',encoding='utf8')
print(total,len(fix),len(set(n for n,k in fix)),len(table)-4)

