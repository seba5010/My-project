"""Escribe el encargo de un lote de cuadros de pelea para Antigravity. Uso: lote_pelea.py NUMERO id_traje [id_traje ...]"""
import sys, os, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rasgos_pelea import RASGOS
n, *quienes = sys.argv[1:]
R = r'D:\escritorio\juego creado\My project\Reports\Dispatch\pelea_arte'
quienes, pasos = [q for q in quienes if not q.endswith('_paso')], [q[:-5] for q in quienes if q.endswith('_paso')]
GUIA3 = next(iter(glob.glob('Reports/Dispatch/pelea_arte/guia/poses_3.*')), '')
orig = lambda q: next((f'{R}\\ref\\{n}.png' for n in (q.replace('_negro', '_original_negro').replace('_blanco', '_original_blanco'), q) if os.path.exists(f'Reports/Dispatch/pelea_arte/ref/{n}.png')))
rasgo = lambda i: RASGOS.get(i, '')
lista = '\n'.join(f'- {q}: ilustración original {orig(q)} , uniforme {"BLANCO (chaqueta y delantal blancos, botones y ribetes como en la ilustración)" if q.endswith("blanco") else "NEGRO"}. RASGOS OBLIGATORIOS: {rasgo(q.rsplit("_", 1)[0])}.' for q in quienes)
PELEA = '' if not quienes else (f'''Eres el dibujante de pixel art del juego Villa del Chef. El dueño pide cuadros de pelea DIBUJADOS DESDE CERO con tu herramienta generate_image; nunca recortados, armados con pedazos ni hechos con código. La prueba con Camilo quedó muy bien: ahora repite el mismo resultado con estos personajes, en este orden:
{lista}

Para CADA personaje generas 2 imágenes, una después de la otra (nunca en paralelo), pasando siempre a generate_image estas imágenes de referencia:
 a) la ilustración original del personaje: una sola lámina con su cuerpo entero, su cara de cerca, y su cabeza en el juego de frente y de perfil. MANDA sobre todo lo demás: el dueño rechazó una lámina porque el pelo no era el del personaje. De ahí sale TODO su aspecto: pelo, cara, piel, lentes o barba si tiene, gorro, tatuajes, joyas, uniforme de chef, delantal, pantalón y zapatos;
 b) la guía de poses y estilo: para la imagen 1, {R}\\guia\\poses_1.jpg ; para la imagen 2, {R}\\guia\\poses_2b.jpg . De ahí salen SOLO las poses, la proporción chibi, el tamaño, la cuadrícula y el estilo de dibujo. En la guía 1 aparece Camilo (lentes, collar, pulseras) y en la guía 2 aparece Conny (pelo largo rojo y negro, aros): NO copies nada de la cara, el pelo, la ropa ni los accesorios de ellos.
c) para la imagen 2, pasa además la imagen 1 de ese mismo personaje que acabas de hacer (si no la hiciste en esta sesión está en {R}\\hojas), para que cara, pelo y ropa queden idénticos.
generate_image acepta como MÁXIMO 3 imágenes de referencia: para la imagen 1 pasa (ilustración original, guía) y para la imagen 2 pasa (ilustración original, guía, imagen 1). La ilustración original va siempre primera.
El pelo tiene que tener la MISMA partidura, largo, flequillo y volumen de la ilustración original, en las 12 figuras. La forma de los ojos y las cejas también se copia de ahí: en guardia puede fruncir el ceño, pero sigue siendo la misma persona. Copia los RASGOS OBLIGATORIOS completos dentro del pedido a generate_image, en inglés y al principio, antes de hablar de poses. El teléfono o la mano levantada de la ilustración NO se dibujan.
MEDIDA DE FIDELIDAD (palabra del dueño): Conny, Camilo y Seba quedaron fieles a su diseño, con pequeñas diferencias que se aceptan. Antes de dibujar mira con tu visión estos pares para entender cuánto parecido se pide: {R}\\ref\\conny_original_negro.png con {R}\\hojas\\conny_negro_1.jpg , y {R}\\ref\\seba_original_negro.png con {R}\\hojas\\seba_negro_1.jpg . Son solo para comparar: no los pases a generate_image.
Mira primero cada referencia con tu visión y describe en el pedido los rasgos de ese personaje con detalle.

Cada imagen: cuadrada (1:1), 4 columnas x 3 filas = 12 figuras de cuerpo completo muy separadas, sin tocarse ni cortarse, sin líneas de cuadrícula, sin texto, sin números, sin sombras en el piso, fondo magenta liso #FF00FF. Pixel art chibi (cabeza cerca del 45 % del alto), contorno oscuro, luz desde arriba a la izquierda. Misma escala en las 12 figuras. TODAS miran a la DERECHA, de perfil o tres cuartos. Una sola cara, dos brazos, dos piernas, puños cerrados sin guantes. Pelea de caricatura para todo público: sin sangre, sin heridas nuevas y sin armas. No agregues luz de borde ni resplandor magenta sobre el personaje.

IMAGEN 1 (ImageName: PERSONAJE_1, por ejemplo {quienes[0]}_1):
1 guardia: rodillas flexionadas y puños arriba. 2 agachado en guardia, bien abajo. 3 puñetazo, preparación. 4 puñetazo con el brazo totalmente estirado a la derecha.
5 patada, preparación con la rodilla arriba. 6 patada alta con la pierna estirada a la derecha, un solo pie en el suelo. 7 salto con las rodillas recogidas. 8 patada en el aire hacia abajo a la derecha.
9 defensa: antebrazos cruzados delante de la cara. 10 recibe un golpe: cabeza y torso hacia atrás. 11 acostado de espaldas en el suelo, ojos cerrados. 12 victoria: puño en alto y sonrisa.

IMAGEN 2 (ImageName: PERSONAJE_2):
1 paso en guardia: puños arriba y la pierna de adelante levantándose. 2 paso en guardia: puños arriba y las piernas cruzándose al caminar. 3 barrida, preparación agachado. 4 barrida: agachado, pierna estirada a ras del suelo a la derecha.
5 gancho, preparación: agachado y con el puño abajo. 6 gancho subiendo. 7 gancho final: puño en alto, cuerpo estirado, despegando. 8 cayendo del gancho.
9 patada giratoria, inicio con el torso torcido. 10 de espaldas a mitad del giro. 11 patada giratoria: pierna estirada muy alta a la derecha. 12 sale volando hacia atrás en el aire por un golpe fuerte.
''')

guia = f"la guía aprobada {os.path.abspath(GUIA3)}, de donde salen SOLO las poses de las piernas, la cuadrícula y el estilo (no copies la cara ni la ropa de ese personaje)" if GUIA3 else f"la guía de estilo {R}\\guia\\poses_1.jpg (de ahí sale solo el estilo de dibujo, la proporción y el tamaño)"
PASO = '' if not pasos else (f"""
HOJA DE CAMINAR. Eres el dibujante de pixel art del juego Villa del Chef. El dueño pide que los chefs caminen de verdad durante la pelea. Todo se dibuja DESDE CERO con generate_image; nunca recortes, pedazos ni código. Haz UNA imagen por cada uno de estos personajes: {', '.join(pasos)}.
RASGOS OBLIGATORIOS (cópialos en el pedido): {' | '.join(i + ': ' + rasgo(i) for i in pasos)}.
Pasa como referencias a generate_image: tres imágenes exactas (es el máximo que acepta), en este orden: la ilustración original {R}\\ref\\PERSONAJE_original_blanco.png, que manda en cara y pelo y muestra su uniforme BLANCO; el NEGRO sale de la imagen 1; la imagen 1 de pelea de ese personaje, {R}\\hojas\\PERSONAJE_negro_1.jpg (así quedan iguales la cara, el pelo y el porte); y {guia}. Mira también con tu visión {R}\\guia\\paso_piernas.png: así se mueven las piernas al caminar en el juego.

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
FIN = f'''Revisa cada resultado con tu visión poniéndolo al lado de la ilustración original y compara UNO POR UNO los rasgos obligatorios (partidura y largo del pelo, ojos, cejas, lentes, barba, gorro, joyas): 12 figuras, poses correctas, sin brazos ni piernas de más, sin dobles caras, sin cortes, fondo limpio, y que se reconozca a ESE personaje y su uniforme. La cuota de imágenes es muy corta: repite una imagen UNA sola vez y SOLO si no se reconoce al personaje, cambió el pelo o la ropa, o hay partes de más; no repitas por detalles de pose. Si aparece falta de cuota (429) detente ahí mismo y anota cuándo se restablece.

Después de terminar cada personaje actualiza {R}\\INDICE_{n}.md con una línea por imagen en este formato exacto, solo de la imagen elegida:
PERSONAJE_1 | ruta absoluta del archivo | OK o el defecto que tenga
(con PERSONAJE_paso para las hojas de caminar)
Al final agrega el mensaje de cuota si lo hubo.

PROHIBIDO: usar git, borrar archivos, instalar paquetes, abrir Unity, ejecutar comandos de consola, tocar la carpeta Assets o cualquier archivo que no sea ese índice y tu entrada de la bitácora.
'''
open(f'Reports/Dispatch/agy/PELEA_{n}.txt', 'w', encoding='utf-8').write('\n'.join(t.strip() for t in (PASO, PELEA, FIN) if t.strip()) + '\n')
