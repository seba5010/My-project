"""Escribe el encargo de un lote de cuadros de pelea para Antigravity. Uso: lote_pelea.py NUMERO id_traje [id_traje ...]"""
import sys, os, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
n, *quienes = sys.argv[1:]
R = r'D:\escritorio\juego creado\My project\Reports\Dispatch\pelea_arte'
quienes, pasos = [q for q in quienes if not q.endswith('_paso')], [q[:-5] for q in quienes if q.endswith('_paso')]
GUIA3 = next(iter(glob.glob('Reports/Dispatch/pelea_arte/guia/poses_3.*')), '')
from fichas_pelea import F
hay = lambda q, k: next((os.path.abspath(f'Reports/Dispatch/pelea_arte/hojas/{q}_{k}{e}') for e in ('.jpg', '.png') if os.path.exists(f'Reports/Dispatch/pelea_arte/hojas/{q}_{k}{e}')), '')
rasgo = lambda i: '; '.join(f'{k}: {F[i][c]}' for k, c in (('HAIR', 'pelo'), ('FACE', 'cara'), ('ACCESSORIES', 'acc'), ('SHOES', 'zapatos'), ('NEVER', 'nunca')))
POSES = {1: """Row 1: (1) fighting guard, knees bent, both fists up. (2) low crouching guard, very low. (3) punch wind-up, rear fist pulled back. (4) straight punch, arm fully extended to the right.
Row 2: (5) kick wind-up, front knee raised. (6) high kick, leg stretched to the right, only one foot on the floor. (7) jump with both knees tucked. (8) flying kick going down to the right.
Row 3: (9) block, both forearms crossed in front of the face. (10) getting hit, head and torso thrown back, eyes shut, visible grimace of pain. (11) lying on the back on the floor, eyes closed, pained expression. (12) victory, one fist high, happy open smile.""",
2: """Row 1: (1) step in guard, fists up, front leg lifting. (2) step in guard, fists up, legs crossing while walking. (3) sweep wind-up, crouching. (4) sweep kick, crouching, one leg stretched along the floor to the right.
Row 2: (5) uppercut wind-up, crouching, fist low. (6) uppercut rising. (7) uppercut finish, fist high above the head, body stretched, leaving the floor. (8) falling down after the uppercut.
Row 3: (9) spinning kick start, torso twisted. (10) BACK VIEW in the middle of the spin, we see the back of the head and the apron knot, no face. (11) spinning kick, leg stretched very high to the right. (12) flying backwards through the air after a strong hit, eyes squeezed shut and mouth grimacing in pain, never smiling."""}
def ropa(i, traje):
    d = F[i]; r = d['ribete']
    if traje == 'blanco': return 'WHITE chef uniform copied exactly from the uniform reference: white double-breasted jacket, the apron in the same colour and length as the reference (or no apron if it has none), and the same piping, buttons, trousers and shoes that the uniform reference shows'
    boton = 'glossy round RED buttons' if r == 'red' else 'round BLACK buttons'
    delantal = '' if 'NO apron' in d['ropa'] else ', long plain black waist apron tied with a knot at the hip (present in ALL 12 figures), black baggy trousers'
    return f"pure BLACK double-breasted chef jacket with stand-up collar, short or rolled sleeves, {r} piping on the collar, the front edge and the cuffs, two rows of {boton}{delantal}" + (f". Special: {d['ropa']}" if d['ropa'] else '')
def pedido(q, k):
    """El texto exacto, en inglés, que se le pasa a generate_image, y sus referencias en orden."""
    i, traje = q.rsplit('_', 1); d = F[i]; L = f'{R}\\ref_limpia\\{i}_{traje}'; negra = hay(i + '_negro', k)
    if traje == 'blanco' and negra:
        refs = [negra, L + '_cuerpo.png']
        guia = 'IMAGE 1 is the approved sheet of this same character in the black uniform: copy it EXACTLY (same 12 poses, positions, scale, face, hair, accessories) and change ONLY the uniform: jacket, apron, trousers and shoes become those of IMAGE 2 (trousers white or black exactly as IMAGE 2 shows). IMAGE 2 shows the white uniform to copy; ignore its pose, phone and backpack. White cloth needs visible soft grey-blue shading and dark outline so it never looks flat.'
    elif k == 1:
        refs = [L + '_cuerpo.png', L + '_cara.png', f'{R}\\guia\\maniqui_1.png']
        guia = 'IMAGE 1 is the official full-body design of the character. IMAGE 2 is a close-up of the same face and hair. These two are the ONLY source for identity: hair, face, skin, accessories, uniform and shoes. IMAGE 3 is a grey faceless mannequin: use it ONLY for the 12 body poses, the grid, the size and the head-to-body proportion; never copy its blank grey head, its grey colour, its necklace, bracelets, buttons or shoes.'
    else:
        refs = [hay(q, 1) or 'la imagen 1 de este personaje que acabas de hacer y revisar', L + '_cara.png', f'{R}\\guia\\maniqui_2.png']
        guia = 'IMAGE 1 is the approved first sheet of this same character: copy EXACTLY its face, hair, accessories, uniform, shoes, colours, scale and drawing style. IMAGE 2 is a close-up of the original face and hair. IMAGE 3 is a grey faceless mannequin: use it ONLY for the 12 new body poses and the grid; never copy its blank grey head, its grey colour, its buttons or shoes. The hair must have EXACTLY the length and outline of IMAGE 1 also behind the head and at the nape: never add a ponytail, a tail or loose locks hanging on the back that IMAGE 1 does not have.'
    espalda = f"\n- BACK OF THE HEAD (figure 10): {d['espalda']}." if k == 2 else ''
    t = f"""MOST IMPORTANT RULE: this must be the SAME PERSON as in the reference, recognisable at a glance. Do not redesign, simplify or beautify. If a pose and the likeness conflict, keep the likeness.
{guia}

CHARACTER IDENTITY, identical in all 12 figures:
- HAIR: {d['pelo']}. Draw it with the same outline, parting, length, volume and individual strands as the reference, not as a smooth round mass.{espalda}
- FACE: {d['cara']}. Same eye shape and eyebrow shape as the reference; keep also the face shape (width, cheeks, jaw and chin) and the calm natural expression of the reference in every figure except (10), (11) and (12) when they ask for another one: no angry V-shaped eyebrows, no big round cartoon eyes, no generic chibi face.
- ACCESSORIES: {d['acc']}.
- UNIFORM: {ropa(i, traje)}.
- SHOES: {d['zapatos'] if traje != 'blanco' else 'exactly the shoes of the white uniform reference, same model and colours'}.
- NEVER DRAW: {d['nunca']}. Also never draw the phone, the backpack or the hand gesture seen in the reference: both hands are bare fists.

SHEET: one square 1:1 image, exactly 4 columns x 3 rows = 12 full-body figures of this one character, evenly spaced, wide empty gaps, nothing touching, nothing cropped, same scale everywhere. All figures face RIGHT in profile or three-quarter view (except the back view if listed).
{POSES[k]}

STYLE: hand-made pixel art, crisp square pixels, chibi proportion (head about 42% of the height), dark thin outline, light from the upper left, 5 to 8 tones per material, clear hair strands. One face, two arms, two legs, five-finger fists, no gloves.
BACKGROUND: perfectly flat solid magenta #FF00FF. No grid lines, no text, no numbers, no floor, no shadows, no glow, no magenta light on the character. Family-friendly cartoon fight: no blood, no wounds, no weapons."""
    return t, refs
PELEA = ''
if quienes:
    os.makedirs('Reports/Dispatch/pelea_arte/pedidos', exist_ok=True); encargos = []
    for q in quienes:
        for k in (1, 2):
            if hay(q, k): continue
            if k == 2 and not hay(q, 1): continue  # la 2 se copia de la 1: se pide cuando la 1 ya fue revisada
            t, refs = pedido(q, k); open(f'Reports/Dispatch/pelea_arte/pedidos/{q}_{k}.txt', 'w', encoding='utf-8').write(t + '\n')
            encargos.append(f'- ImageName {q}_{k} | texto: {R}\\pedidos\\{q}_{k}.txt | referencias en este orden: ' + ' ; '.join(f'{n}) {r}' for n, r in enumerate(refs, 1)))
    lista = '\n'.join(encargos)
    PELEA = f'''Eres el dibujante de pixel art del juego Villa del Chef. El dueño exige que cada personaje sea SUPER FIEL a su ilustración original: ya rechazó tres láminas porque el pelo y la cara no eran los del personaje. Todo se dibuja DESDE CERO con generate_image; nada de recortes, pedazos ni código.

ENCARGOS, uno por uno y en este orden, nunca en paralelo:
{lista}

COMO HACER CADA UNO:
1. Abre con tu visión las imágenes de referencia de ese encargo y mira el pelo, los ojos, las cejas y los accesorios.
2. Lee el archivo de texto y pásalo a generate_image COMPLETO Y PALABRA POR PALABRA, en inglés, sin resumir, sin traducir, sin quitar ni agregar rasgos. Ese texto ya fue escrito mirando la ilustración.
3. Pasa EXACTAMENTE las referencias indicadas, en ese orden (son el máximo que acepta). No agregues otras: ni láminas de otros personajes ni las hojas de movimiento del juego.
4. Revisa el resultado al lado de la ilustración original y contesta SI o NO a cada punto: a) misma forma, largo y color de pelo; b) misma forma de cara y mentón, mismos ojos, cejas y expresión (si la ilustración está tranquila, no puede salir enojado); c) barba o su ausencia; d) lentes, gorro y joyas completos y en su lugar en las 12 figuras; e) uniforme y ribetes del color correcto, con delantal si corresponde; f) zapatos del color correcto; g) 12 figuras completas, sin cortes, sin partes de más, fondo limpio.
5. Si a, b, c, d, e o f es NO, repite esa imagen UNA sola vez con las mismas referencias, poniendo al principio del texto una frase en inglés que diga exactamente qué salió mal y cómo es en la ilustración. No repitas por detalles de pose.
6. La imagen 2 de un personaje se pide solo cuando su imagen 1 pasó la revisión. Si la imagen 1 sigue fallando después de repetir, anótala con su defecto y sigue con el próximo personaje: no gastes cuota en la 2.
'''

guia = f"la guía aprobada {os.path.abspath(GUIA3)}, de donde salen SOLO las poses de las piernas, la cuadrícula y el estilo (no copies la cara ni la ropa de ese personaje)" if GUIA3 else f"la guía de estilo {R}\\guia\\poses_1.jpg (de ahí sale solo el estilo de dibujo, la proporción y el tamaño)"
PASO = '' if not pasos else (f"""
HOJA DE CAMINAR. Eres el dibujante de pixel art del juego Villa del Chef. El dueño pide que los chefs caminen de verdad durante la pelea. Todo se dibuja DESDE CERO con generate_image; nunca recortes, pedazos ni código. Haz UNA imagen por cada uno de estos personajes: {', '.join(pasos)}.
RASGOS OBLIGATORIOS (cópialos en el pedido): {' | '.join(i + ': ' + rasgo(i) for i in pasos)}.
Pasa como referencias a generate_image: tres imágenes exactas (es el máximo que acepta), en este orden: la ilustración original {R}\\ref_limpia\\PERSONAJE_blanco_cuerpo.png, que manda en cara y pelo y muestra su uniforme BLANCO; el NEGRO sale de la imagen 1; la imagen 1 de pelea de ese personaje, {R}\\hojas\\PERSONAJE_negro_1.jpg (así quedan iguales la cara, el pelo y el porte); y {guia}. Mira también con tu visión {R}\\guia\\paso_piernas.png: así se mueven las piernas al caminar en el juego.

IMAGEN (ImageName: PERSONAJE_paso, por ejemplo {pasos[0]}_paso): cuadrada (1:1), 4 columnas x 3 filas = 12 figuras de cuerpo completo muy separadas, sin tocarse ni cortarse, sin líneas de cuadrícula, sin texto, sin números, sin sombras en el piso, fondo magenta liso #FF00FF. Pixel art chibi (cabeza cerca del 45 % del alto), contorno oscuro, luz desde arriba a la izquierda, misma escala en las 12 figuras, TODAS mirando y avanzando a la DERECHA, de perfil o tres cuartos, con los dos puños arriba en guardia de pelea.
Son los 6 momentos de un paso completo, primero con el uniforme NEGRO (figuras 1 a 6) y después los MISMOS 6 momentos con el uniforme BLANCO (figuras 7 a 12):
1 y 7: contacto: pierna DERECHA estirada adelante apoyando el talón, pierna izquierda estirada atrás apoyada en la punta; piernas bien abiertas en tijera.
2 y 8: apoyo: el pie derecho plano adelante con la rodilla doblada, el pie izquierdo despegando atrás; el cuerpo un poco más abajo.
3 y 9: paso: el pie derecho derecho bajo el cuerpo y la rodilla IZQUIERDA pasando por delante, levantada y doblada; el cuerpo un poco más arriba.
4 y 10: contacto contrario: pierna IZQUIERDA estirada adelante apoyando el talón, pierna derecha estirada atrás en la punta; piernas bien abiertas en tijera.
5 y 11: apoyo contrario: el pie izquierdo plano adelante con la rodilla doblada, el derecho despegando atrás.
6 y 12: paso contrario: el pie izquierdo bajo el cuerpo y la rodilla DERECHA pasando por delante, levantada y doblada.
Las piernas tienen que verse claramente distintas en cada momento; la cabeza y el torso casi no cambian de lugar. Son pasos de caminar, no patadas ni saltos.
""")
FIN = f'''La cuota de imágenes es muy corta. Si el servidor responde 503 (sin capacidad) espera 60 segundos y vuelve a intentar, hasta 12 veces. Si aparece falta de cuota (429) detente ahí mismo y anota cuándo se restablece.

Después de terminar cada personaje actualiza {R}\\INDICE_{n}.md con una línea por imagen en este formato exacto, solo de la imagen elegida:
PERSONAJE_1 | ruta absoluta del archivo | OK o el defecto que tenga, con las letras que salieron NO
(con PERSONAJE_paso para las hojas de caminar)
Al final agrega el mensaje de cuota si lo hubo.

PROHIBIDO: usar git, borrar archivos, instalar paquetes, abrir Unity, ejecutar comandos de consola, tocar la carpeta Assets o cualquier archivo que no sea ese índice y tu entrada de la bitácora.
'''
open(f'Reports/Dispatch/agy/PELEA_{n}.txt', 'w', encoding='utf-8').write('\n'.join(t.strip() for t in (PASO, PELEA, FIN) if t.strip()) + '\n')
