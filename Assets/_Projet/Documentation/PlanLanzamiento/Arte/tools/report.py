"""Genera informe y muestras a partir de frames.csv. Conserva PNG previos."""
from ast import literal_eval
from pathlib import Path
from collections import defaultdict,Counter
import csv
from PIL import Image, ImageDraw

out=Path(__file__).resolve().parents[1]
qa=out/'qa_strips'
qa.mkdir(exist_ok=True)
with (out/'frames.csv').open(encoding='utf8') as f:
    rows=list(csv.DictReader(f))
cases=defaultdict(list)
samples=defaultdict(dict)
metrics={'019':'max_borde_solido','024':'debil_pct','025':'halo_px','027':'apoyo'}
def score(r,k):
    if k=='019' and not r['bbox']:
        return 99999
    return abs(float(r[metrics[k]])-(6 if k=='027' else 0))

for r in rows:
    p,g=r['personaje'],r['grupo']
    if g=='R' and 'Extended' not in r['hoja'] and r['frame']=='0':
        samples[p]['inicio']=r
    for k,v in literal_eval(r['alertas']).items():
        cases[p,g,r['hoja'],k,v].append(r)
        label=g+k
        if label not in samples[p] or score(r,k)>score(samples[p][label],k):
            samples[p][label]=r

def ranges(items):
    pairs=[]
    for item in items:
        i=int(item['frame'])
        if not pairs or pairs[-1][1]!=i-1:
            pairs.append([i,i])
        else:
            pairs[-1][1]=i
    return ', '.join(str(a) if a==b else f'{a}–{b}' for a,b in pairs)

lines=['''# VDC-L4-05 · Auditoría de frames · 15 diciembre 2026

## Lectura para la revisión

Se revisaron 503 PNG y sus importadores. Las alertas son indicios por rectángulo, no reproducciones de fallos en Unity. Una celda puede figurar en varias columnas. El grupo R tiene prioridad porque coincide por GUID y fileID con listas de Resources/Characters o Resources/CharacterExtendedAnimations. No se verificó qué ruta se ejecuta al aparecer.

|Grupo|Celdas|019 borde o vacío|024 cuerpo|025 halo|027 distancia o cambio|
|---|---:|---:|---:|---:|---:|''']
for g,title in [('R','R · referenciadas'),('G','G · otras generadas'),('F','F · Friends múltiples')]:
    subset=[r for r in rows if r['grupo']==g]
    lines.append('|'+title+'|'+str(len(subset))+'|'+'|'.join(str(sum(k in r['alertas'] for r in subset)) for k in metrics)+'|')
lines.append('''
- **019.** Ningún frame R vacío o en contacto. Revisar el primer sprite asignado, la máscara y el orden de render al aparecer. Mario tiene 16 celdas vacías en las dos hojas chef normalizadas G. Verificar si se usan antes de reasignarlas. En F el contacto puede deberse al ajuste de los rectángulos automáticos. Comparar cada límite con los valles de alfa por columna y conservar las piernas de reposo en acciones de torso.
- **024.** Alex y Nico concentran 108 de las 151 alertas R. Ninguna alcanza 20 % de interior con alfa inferior a 230. Comparar sobre fondos claro y oscuro con el color y material del renderer al aparecer. Si el cuerpo pierde opacidad en origen, restaurar solo el interior y preservar el suavizado exterior.
- **025.** Verificar los máximos sobre fondo oscuro y a escala nativa. Si se confirma una franja continua, descontaminar el RGB del margen con el color vecino interior y conservar el alfa. El blanco de la ropa también puede activar el detector.
- **027.** En R hay 3928 celdas con margen exacto de 6 px (0,375 unidades antes de escala) y 232 excepciones de Jump. El último alfa se mantiene estable fuera del salto. Hay 49 alertas P1 de apoyo sólido en índices 0–31. Verificar la suela contra el origen del objeto, sombras y compensación del transform. Si falta compensación, ajustar el desplazamiento visual común y revisar solo las poses desviadas. Respetar BottomCenter de Extended y la trayectoria de salto.

## Inspección visual de muestras

- [Diego Serena](qa_strips/diego_serena.png), G rbchef_reconstructed #50, P2. Corte horizontal entre chaqueta negra y blanca. Revisar procedencia del torso y recomponer con la misma variante antes de utilizarla. Es una discontinuidad interna que el contacto de borde no detecta.
- [Diego Vallenar](qa_strips/diego_vallenar.png), F rbchef #31, P2. El rectángulo mezcla piernas y cabeza de filas distintas. Separar por columna en el valle de alfa. La tira también muestra que algunos rectángulos de la fuente normal contienen columnas enteras. Ninguna de estas dos muestras pertenece a R.

## Alcance y criterios

[CSV completo](frames.csv) con índice desde 0 en orden del .meta, nombre, ID, PPU, rect Unity desde abajo, alineación, pivot crudo y efectivo, caja PNG y bbox local desde arriba con extremos finales exclusivos. Las coordenadas del rect se redondean al píxel. Ningún rect fuera de imagen. R usa 16 PPU. En F hay 297 rects a 28,736841 PPU en Alex rbchef/rnchef y Amaro rbchef. Revisar escala antes de reutilizar.

Se midieron aparte 109 Single (S, incluidos retratos y movimiento_rnormal de Belial) y 225 entradas de Plantilla (T), sin atribuirles defectos de animación. Sin sprites declarados en Friends/mario/movimientos_rnormal (2).png y Friends/zack/movimientos_rbchef.png y movimientos_rnchef.png. Validar segmentación individual antes de uso. No se inventaron celdas ni se reconstruyeron poses. Los índices F pueden representar fragmentos.

- 019 usa alfa positivo en T/B/L/R (arriba/abajo/izquierda/derecha) o bbox vacía. Evidencia en píxeles sólidos máximos de un lado.
- 024 mide el porcentaje con alfa 1–254 en interior (vecindad 3×3 sin ceros). Para evitar marcar alfa 252 como transparencia perceptible se alerta desde 10 % con alfa 1–229. Evidencia en porcentaje débil.
- 025 cuenta píxeles de borde con alfa 1–127 y cada canal RGB ≥230. Alerta desde 3. No exige continuidad.
- 027 mide distancia firmada en px desde pivot al borde inferior del último píxel visible, positiva hacia arriba. Apoyo repite con alfa ≥128. Delta compara apoyo con la celda anterior, incluso entre acciones. Se marca |apoyo| o |delta| >2. El margen común cuenta como comprobación P2. La evidencia indica el rango de apoyo. Sombras y accesorios pueden alterar esta aproximación.
- P0 para R vacío o fuera de hoja (ninguno). P1 para R con ≥3 píxeles sólidos en un lado, interior débil ≥20 %, halo ≥12 o apoyo a más de 2 px del margen 6 en locomoción normal 0–31. P2 para las demás comprobaciones. Las prioridades son de inspección.

## Evidencia por personaje

Cada enlace abre una muestra por grupo y defecto, con inicio normal y máximos. Rojo marca el pivot vertical efectivo y amarillo marca +6 px en R. Las celdas grandes se reducen proporcionalmente. La propuesta del apartado correspondiente al código se aplica a cada fila. Para reproducir en una copia limpia ejecutar con Python 3.10+, Pillow y NumPy primero tools/audit.py y luego tools/report.py.

|Personaje y QA|Grupo y hoja|UAT|Prioridad|Frames|Evidencia|
|---|---|---|---|---|---|''')
for (p,g,path,k,v),items in sorted(cases.items(),key=lambda x:(x[0][0],'RGF'.index(x[0][1]),x[0][2:])):
    values=[float(r[metrics[k]]) for r in items]
    evidence={'019':f'máx {max(values):g} px' if items[0]['bbox'] else 'vacío',
              '024':f'máx {max(values):g} %','025':f'máx {max(values):g} px',
              '027':f'{min(values):g} a {max(values):g} px'}[k]
    lines.append(f'|[{p}](qa_strips/{p}.png)|{g} {Path(path).stem}|{k}|P{v}|{ranges(items)}|{evidence}|')
(out/'FRAMES_AUDIT_L4_05.md').write_text('\n'.join(lines)+'\n',encoding='utf8')
for p,examples in samples.items():
    dest=qa/(p+'.png')
    if dest.exists():
        continue
    canvas=Image.new('RGB',(4*162,164*((len(examples)+3)//4)),'#202735')
    draw=ImageDraw.Draw(canvas)
    for j,(label,r) in enumerate(examples.items()):
        x,y=j%4*162,j//4*164
        with Image.open(out.parents[2]/r['hoja']) as src:
            cell=src.crop(literal_eval(r['box_png'])).convert('RGBA')
        cell.thumbnail((152,128),Image.Resampling.NEAREST)
        top=y+132-cell.height
        canvas.paste(cell,(x+(162-cell.width)//2,top),cell)
        floor=y+132-round(cell.height*literal_eval(r['pivot'])[1])
        draw.line((x+3,floor,x+158,floor),'#ff4040')
        if r['grupo']=='R':
            draw.line((x+3,floor-6,x+20,floor-6),'gold')
        short=Path(r['hoja']).stem.replace('movimientos_','').replace('_reconstructed','*')
        draw.text((x+4,y+135),label+' #'+r['frame']+' '+short,fill='white',font_size=10)
        draw.text((x+4,y+148),'gap '+r['distancia']+' solid '+r['apoyo']+' halo '+r['halo_px'],fill='lightgray',font_size=10)
    canvas.save(dest)
print(len(samples),len(cases))


