# Pide a Codex las hojas de Valentin, una ropa por encargo (4 bloques de 16 cuadros). Uso: pide.py normal negro blanco extra
import subprocess,sys,os,time,re
O='Reports/Dispatch/arte/valentin'; S='Reports/Dispatch/pelea_arte/codex/valentin'; C='C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs'
ROPA={'normal':'STREET CLOTHES exactly as IMAGE 1: plain black short-sleeve t-shirt, dark blue denim bib apron with brown leather straps, brass rings, light stitching, two front pockets and the small cream sun-and-lettering logo in the middle of the chest (IMAGE 3; at this tiny size draw it as a small cream sun arc with a short line of lettering and a thin underline, NEVER a shield, badge, letter V or heart), black baggy trousers, cream/off-white chunky sneakers. On his back: the brown straps cross and the apron is tied with a denim bow.',
'negro':'BLACK CHEF UNIFORM exactly as IMAGE 4: black double-breasted chef jacket with short rolled sleeves, thin RED piping on collar, front edge and cuffs, black buttons, black waist apron tied in front, black trousers, black shoes. No logo.',
'blanco':'WHITE CHEF UNIFORM exactly as IMAGE 4: white double-breasted chef jacket with short rolled sleeves, black buttons, black waist apron tied in front, black trousers, black shoes. No logo.'}
MOV=['Row 1: standing still facing the viewer, 4 frames of gentle breathing. Row 2: walking toward the viewer, 4 frame cycle (left leg forward, passing, RIGHT leg forward, passing; arms swing opposite to the legs). Row 3: standing still seen from BEHIND (only hair and back, no face), 4 breathing frames. Row 4: walking away seen from BEHIND, 4 frame cycle with legs really alternating.',
'Row 1: standing still in profile facing LEFT, 4 breathing frames. Row 2: walking in profile to the LEFT, 4 frame cycle with a clear stride (contact, passing, opposite contact, passing). Row 3: standing still in profile facing RIGHT, 4 breathing frames. Row 4: walking in profile to the RIGHT, 4 frame cycle with a clear stride. Rows 1-2 look at the LEFT edge of the image, rows 3-4 look at the RIGHT edge.',
'Row 1: cooking facing the viewer, holding a steel bowl with one hand and stirring with a spoon, 4 frames of the stirring motion. Row 2: cooking seen from BEHIND, elbows moving, no face. Row 3: cooking in profile facing LEFT with bowl and spoon. Row 4: cooking in profile facing RIGHT with bowl and spoon.',
'Row 1: thinking, facing the viewer: hand on chin, arms crossed, scratching his head, arms crossed looking up. Row 2: picking up a cardboard box, in this order: standing looking down, bending down grabbing the box on the floor, crouched lifting the box, standing holding the box with both hands. Row 3: serving, facing the viewer, carrying a white plate of food with both hands while walking, 4 frames. Row 4: celebrating: both fists up, both fists up with closed happy eyes, jumping on one leg with one fist up, one fist at chest height smiling.']
EXT=['SITTING on an INVISIBLE chair (never draw the chair). Row 1: facing the viewer: standing, starting to sit, seated, seated breathing. Row 2: the same seen from BEHIND. Row 3: the same in profile facing LEFT. Row 4: the same in profile facing RIGHT.',
'JUMPING. In every row: frame 1 crouched ready to jump, frame 2 rising with arms up, frame 3 highest point with legs tucked (drawn higher inside its cell), frame 4 landing crouched. Row 1 facing the viewer. Row 2 from BEHIND. Row 3 profile facing LEFT. Row 4 profile facing RIGHT.',
'EATING while seated on an INVISIBLE chair (never draw chair or table) with a small fork: bringing food to the mouth, chewing, chewing smiling, lowering the fork. Row 1 facing the viewer. Row 2 from BEHIND. Row 3 profile facing LEFT. Row 4 profile facing RIGHT.',
'TALKING standing up with hand gestures: one open hand, both hands open, hand near the head, one finger up. Row 1 facing the viewer. Row 2 from BEHIND. Row 3 profile facing LEFT. Row 4 profile facing RIGHT.']
def encargo(r):
    b=EXT if r=='extra' else MOV; g='ext' if r=='extra' else 'mov'; ropa=ROPA['normal' if r=='extra' else r]
    im4='' if r in('normal','extra') else f'\n- IMAGE 4: {O}/retrato_{r}.png (his chef uniform; SILVER chain as in IMAGE 1)'
    ya=next((q for q in('negro','blanco','normal') if q!=r and os.path.exists(f'{S}/{q}_1.png')),None)
    if not ya: prev=''
    else: prev=f'\n- IMAGE 5: {S}/{ya}_1.png (sheet already drawn of this same character: copy head, hair, face, skin, proportions, line and size from it so all sheets look like the same person)'
    pasos='\n'.join(f'   BLOQUE {i+1} -> {S}/{r}_{i+1}.png , guia de poses {O}/guia_{g}_{i+1}.png : {t}' for i,t in enumerate(b))
    return f'''AUTORIZADO generar imagenes con tu herramienta imagegen y usar Python con Pillow; no preguntes ni esperes confirmacion. Prohibido git, instalar programas, borrar archivos, abrir Unity, tocar la carpeta Assets y modificar archivos que ya existan. Escribe SOLO dentro de {S} (relativo al proyecto D:/escritorio/juego creado/My project). Responde en espanol simple.

TAREA: hojas de movimiento de VALENTIN para el juego Villa del Chef, ropa: {r}. Son 4 imagenes cuadradas aparte (4 bloques), cada una con 16 figuras completas en 4 columnas x 4 filas, fondo magenta liso #FF00FF, sin lineas, sin numeros, sin sombras en el piso. Los cuadros se dibujan DESDE CERO: nada de recortar, pegar, deformar o armar piezas por codigo. El dueno ya rechazo hojas con la cabeza desfasada del cuerpo, con cuerpo de otro personaje, con proporciones de persona real o con dos frentes en vez de espalda.

1. Abre y mira, y usa como referencias al generar:
- IMAGE 1: {O}/original.png (Valentin: identidad exacta. Manda en todo)
- IMAGE 2: {O}/cara.png (acercamiento de su cara, pelo, cadena)
- IMAGE 3: {O}/logo.png (logo del delantal){im4}{prev}
- La guia de poses de cada bloque: es OTRO personaje; sirve SOLO para copiar proporcion chibi (cabeza grande, cerca de 40% de la altura), tamano de la figura dentro de su celda, orden de las poses y hacia donde mira. No copies su cara, pelo, piel ni ropa.
2. Identidad que debe verse en las 16 figuras de cada bloque: Valentin, young man; medium-length dark chocolate BROWN hair, wavy, swept to the side with a wavy fringe falling over the forehead, longer at the nape; thick dark eyebrows; dark green-grey eyes; calm half smile; clean shaven; small mole on his cheek; light warm peach skin (lit about RGB 250,178,132, shaded about 214,128,84); athletic arms; thin SILVER chain with a silver ring pendant; silver watch on his LEFT wrist (on the viewer right when he faces us, on the opposite side from behind). {ropa} No hat, no glasses, no beard, no gold jewellery.
3. Estilo: detailed cozy 2D pixel art, dark outline, light from upper left, 4 to 6 shades per material, CHIBI proportions exactly like the pose guide. The head sits naturally on the neck in all directions. Same size in the 16 figures, feet on the same line within each row, generous empty magenta between figures, nothing touching the borders or its neighbours.
4. Genera los bloques en este orden, uno por imagen, lo mas grande posible (minimo 1024x1024):
{pasos}
5. Revisa cada bloque mirando la imagen: 16 figuras completas, 4x4, la fila de espalda es espalda de verdad, izquierda y derecha correctas, piernas alternadas al caminar, sin manos ni piernas de mas, pelo, cara, cadena plateada, reloj y ropa iguales en todas, chibi. Si algo falla repite ese bloque (hasta 3 veces) y guarda el mejor. Guarda cada bloque apenas quede bien, por si se corta la sesion; si el archivo de un bloque ya existe, saltalo y sigue con el que falta.
6. Termina con una linea por bloque: que quedo bien y que quedo dudoso, con sinceridad.'''
for r in sys.argv[1:]:
    log=f'Reports/L1_04/codex_valentin_{r}.out'; falta=lambda: [i for i in(1,2,3,4) if not os.path.exists(f'{S}/{r}_{i}.png')]
    for v in range(40):
        if not falta(): break
        subprocess.run(['node',C,'task','--write','--effort','medium',encargo(r)],stdout=open(log,'w',encoding='utf-8'),stderr=subprocess.STDOUT); t=open(log,encoding='utf-8',errors='replace').read()
        if re.search('usage limit',t,re.I): m=re.search(r'again at ([^.\n]{3,24})',t); print(time.strftime('%H:%M'),r,'limite de uso, vuelve a las',m and m[1],flush=True); time.sleep(600)
        elif falta(): print(time.strftime('%H:%M'),r,'faltan',falta(),flush=True); v>5 and sys.exit()
    print(time.strftime('%H:%M'),r,'LISTO' if not falta() else 'INCOMPLETO',flush=True)
