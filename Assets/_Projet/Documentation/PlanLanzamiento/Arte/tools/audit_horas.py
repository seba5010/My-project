from pathlib import Path
import re
from collections import defaultdict,Counter
out=Path(__file__).resolve().parents[1]
root=out.parents[2]
scene=set(re.findall(r'guid: (\w{32})',(root/'Scenes/02_Restaurant.unity').read_text(encoding='utf8')))
groups=defaultdict(list)
for tree in ['Art','Resources']:
 for p in (root/tree).rglob('*.png'):
    if "_Unused_Library" in p.parts: continue
    n=p.stem
    if not n.startswith(('cand_','decor_','facade_','sign_','shop_market_stall','street_','city_','window_','arch_','border_restaurant_wall','wall_','door_','stall_','store_','fence_','delivery_truck','deco_wall_lantern','professional_kitchen_room_door')) or n.startswith(('wall_rack','wall_shelf')):continue
    b=re.sub('_(night_lit|night_unlit|night|dawn|sunset)$','',n)
    if not b.startswith('door_'): b=re.sub('_(closed_lit|closed|lit)$','',b)
    meta=Path(str(p)+'.meta')
    guid=re.search('guid: (\\w+)',meta.read_text() if meta.exists() else '')
    groups[b].append((p.parent.relative_to(root).as_posix(),n[len(b):] or 'base',bool(guid and guid[1] in scene)))
intro="""# VDC-L6-06-ART · Variantes horarias

Plan §9.6 y R33 fijan amanecer 05:00–08:30, día 08:30–18:00, tarde 18:00–20:30 y noche 20:30–05:00. En comercio se divide la noche a las 23:30. Prevalecen las 18:00 sobre las 17:00 de R21.

## Lectura de los cinco controladores

Valores predeterminados en C#, sujetos a referencias serializadas. Horas locales del juego.

- **Environment/DayNightVisualController** usa las cuatro fases del plan y subdivide la noche a las 23:00. Activa luz decorativa 20:30–08:30 y configura velas 19:30–06:30. Enlaza puestos, tiendas y carrito de feria con los sufijos de comercio, fachadas, Torre Bauer y ventanas con los dobles nocturnos, muros y puertas con NightVariant. También reconoce nombres de objetos. Encontrar un PNG en Art no garantiza que Resources.Load lo vea.
- **Environment/NightVariantController** carga `_dawn`, `_sunset`, `_night` en Construction, Decorations o Exterior. Primero evalúa midnightSprite opcional 23:00–05:00 sin sufijo automático, luego noche 20:30–06:30, tarde 18:00–20:30 y amanecer 05:00–08:30. Con noche asignada el amanecer efectivo empieza a las 06:30.
- **Urban/StallVisualStateController** abre 06:00–20:30. Usa `_dawn` desde la apertura hasta 08:30, base hasta 17:00 y `_sunset` hasta 20:30. El tramo de cierre intermedio dura cero minutos. De 20:30 a 23:30 prioriza `_night`, luego `_closed_lit`, `_closed` y base. De 23:30 a 06:00 usa `_closed` o base. Busca en Exterior/Storefronts, Exterior y Decorations, pero solo en Exterior/Storefronts para `_closed_lit`. Separar apertura comercial de amanecer visual a las 05:00.
- **Urban/WindowLightController** prioriza `_dawn` 05:00–08:30, base hasta 18:00, `_sunset` hasta 19:30 y ventana nocturna hasta 06:30, desplazada por amanecer cuando existe. Alterna `_night_lit` y `_night_unlit`. Apagado variable por posición entre 22:30 y 02:00, fijo a las 23:30 sin variación o encendido forzado. Busca en Exterior/Facades, Exterior, Construction/Windows, Construction y Decorations. Para `_night_unlit` omite Decorations y vuelve a la fachada diurna.
- **Urban/StreetLampController** usa lampOff y lampLit con recurso fijo `Decorations/street_lamp_vicuna_lit`. Enciende 20:30–08:30 según IsDecorativeLightActive. No solicita fases cromáticas.

## Orden de revisi?n

1. Revisar el carro de feria activo y las fachadas candidatas del Teatro y Museo. Verificar tambi?n el enlace por nombre, ya que `cand_facade_` no coincide con el prefijo autom?tico `facade_`.
2. Verificar puertas dobles y el arco del restaurante. Separar la ausencia de una copia diurna en Resources de la falta efectiva de una fase. En las siete tiendas `store_*` el conjunto con `_night` ya cubre R21.
3. Tratar faroles y decoraci?n por separado. El encendido de Vicu?a ya tiene recurso propio. Evitar duplicar el tinte del entorno. Mantener fuera de producci?n las versiones hist?ricas y los dos originales blindados.

## Criterios

P0 indica GUID de alguna copia o fase en Scenes/02_Restaurant.unity. P1 indica ausencia de referencia directa, compatible con carga dinámica. La columna Escena identifica las coincidencias por carpeta. Cada ruta es relativa a Assets/_Projet. Concatenar nombre, sufijo y .png. Base carece de sufijo. Las puertas abiertas y cerradas son bases independientes. Cada árbol se evalúa por separado para comprobar la duplicación R33. Una carpeta ausente se indica con ∅. Se agrupan homónimos dentro de un árbol y se detallan las copias abajo.

M = muro, puerta o arquitectura simple. F = fachada o ventana con dos noches. C = comercio, donde basta una alternativa iluminada. L = farol con encendido, se indica además la gradación propuesta. E = extensión sugerida a decoración, señalética y utilería exterior por coherencia visual, sin obligación de carga automática en R33. Se excluyen suelos, cultivos, efectos, interiores móviles y láminas QA. Los candidatos históricos se inventarían para revisión, sin proponer su integración. **Blindado** impide intervenir el original o su meta.

"""
rows=[]
copies=[]
for b,files in groups.items():
 typ='C' if b.startswith(('stall_','store_','decor_carrito','shop_market')) else 'F' if b.startswith(('cand_facade_','facade_','window_','decor_torre','cand_torre')) else 'L' if 'lamp' in b or 'lantern' in b else 'M' if b.startswith(('wall_','door_','border_','arch_','professional_')) else 'E'
 priority='P0' if any(h for d,s,h in files) else 'P1'
 protected=b.endswith(('mistral_v5','bauer_almenada_v4')) or b in ['decor_monumento_mistral','decor_torre_bauer']
 for tree in ['Art','Resources']:
    paths=sorted({d for d,s,h in files if d.startswith(tree+'/')})
    have={s for d,s,h in files if d in paths}
    need=['base','_dawn','_sunset']+dict(F=['_night_lit','_night_unlit'],C=['_closed'],L=['_night','_lit']).get(typ,['_night'])
    missing=[x for x in need if x not in have]
    if typ=='C' and not have.intersection({'_night','_closed_lit'}):missing.append('_night o _closed_lit')
    for d in paths:
        states=[s for folder,s,h in files if folder==d]
        hits=[s for folder,s,h in files if folder==d and h]
        copies.append((priority,b,d,', '.join(sorted(states)),', '.join(sorted(hits)) or '—'))
    rows.append((priority,b,typ+(' **Blindado**' if protected else ''),tree if paths else tree+' ∅',', '.join(missing) or 'Completo'))
def table(head,data):
 return '| '+' | '.join(head)+' |\n|'+'---|'*len(head)+'\n'+''.join('| '+' | '.join(r)+' |\n' for r in sorted(data))
counts=Counter(r[0] for r in rows[::2])
summary=f"{len(groups)} familias, {counts['P0']} P0 y {counts['P1']} P1. Con faltantes en al menos un árbol según el perfil asignado, {len({r[1] for r in rows if r[-1]!='Completo'})} familias.\n\n"
(out/'VARIANTES_HORARIAS_AUDIT.md').write_text(intro+summary+table(['Prioridad','Sprite','Perfil','Árbol','Faltan'],rows)+'\n## Copias y GUID encontrados en escena\n\n'+table(['Prioridad','Sprite','Carpeta','Existen','Escena'],copies),encoding='utf8')
print(summary)
