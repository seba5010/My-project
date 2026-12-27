"""Encarga a Codex los NPC que atienden los locales (nunca los personajes del dueño). Uso: personal.py [banqueros atencion ...]
Cada lámina: 5 personas (columnas) x 4 poses (filas). Deja todo en arte/personal/codex."""
import os, re, subprocess, sys, time
R='Reports/Dispatch/arte/personal'; S=R+'/codex'
C='C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs'
G={'banqueros':'''Staff of a small modern Chilean town bank called BANCO PATITO. Bank uniform: deep navy blue tailored suit or blazer with thin gold trim, crisp white shirt, gold accents, small round gold lapel pin, small white name badge WITHOUT readable text.
COLUMN 1 = older woman teller, about 58, short curly silver-grey hair, round thin glasses with a fine gold chain, light warm skin, navy blazer, small yellow silk scarf at the neck, navy skirt, black low shoes, kind smile.
COLUMN 2 = young man teller, about 25, neat side-parted light brown hair, clean shaven, tan skin, white shirt with sleeves rolled to the elbow, navy waistcoat, gold tie, navy trousers, brown shoes.
COLUMN 3 = senior man teller, about 63, bald on top with short white hair at the sides, thick white moustache, medium brown skin, navy three piece suit, gold bow tie, black shoes, dignified face.
COLUMN 4 = woman customer service executive, about 36, black hair in a tidy high bun, small gold earrings, light brown skin, navy blazer over white blouse, slim black headset with microphone, navy trousers, black shoes.
COLUMN 5 = bank security guard, man about 45, short black hair under a navy peaked cap with gold band, trimmed black beard, dark tan skin, sky blue short sleeve shirt with navy tie, black utility belt with radio and flashlight (NO weapons), navy trousers, black boots.''',
'atencion':'''Staff of different local businesses of the same Chilean town, each one with their own trade clothes, no brands and no readable text.
COLUMN 1 = barman of a traditional social club, man about 50, slicked back dark hair with grey temples, big friendly moustache, white shirt, black waistcoat, black bow tie, long dark green apron, white cloth over the shoulder, black shoes.
COLUMN 2 = waitress of an old style soda fountain, woman about 40, curly dark red hair tied with a white headband, freckles, mustard yellow short sleeve dress with white collar, white apron, small notepad in the apron pocket, white sneakers.
COLUMN 3 = theater usher, young man about 22, short curly black hair, dark brown skin, burgundy short jacket with gold buttons and gold piping, black trousers, white gloves, black shoes.
COLUMN 4 = museum guide, woman about 60, long straight white hair in a low braid, dark tan skin, round red glasses, olive green long cardigan, cream blouse, long brown skirt, brown boots.
COLUMN 5 = hotel receptionist, man about 30, short black hair with a clean fade, light tan skin, teal blazer with small gold crossed keys pin, white shirt, dark grey trousers, brown shoes.''',
'comedor':'''Staff of different local businesses of the same Chilean town, each one with their own trade clothes, no brands and no readable text.
COLUMN 1 = young waiter, man about 24, shoulder length wavy black hair tied back in a small ponytail, light brown skin, white shirt, short black waist apron, red neckerchief, black trousers, black shoes.
COLUMN 2 = waitress of a country restaurant, woman about 33, long brown braid over one shoulder, tan skin, small red flower in the hair, white embroidered peasant blouse, dark red long skirt, cream apron, brown shoes.
COLUMN 3 = head waiter, man about 55, short grey hair, neat short grey beard, dark tan skin, black waistcoat, white shirt, long burgundy tie, long white waist apron, black shoes.
COLUMN 4 = optician, woman about 45, short straight blonde bob hair, big turquoise framed glasses, fair skin, white lab coat over a coral blouse, small eyeglasses case in the coat pocket, beige trousers, white shoes.
COLUMN 5 = craftswoman potter, woman about 50, thick black hair with grey streaks under an orange headscarf, dark brown skin, wooden bead necklace, turquoise knitted shawl over a rust colored dress, clay stained beige apron, leather sandals.''',
'publicos':'''Staff of the public services of the same Chilean town, each one with their own work clothes, no brands, no coats of arms and no readable text.
COLUMN 1 = school teacher, woman about 38, wavy dark brown hair at shoulder length with a yellow hair clip, light brown skin, sky blue open lab coat (Chilean teacher apron) over a white blouse, colored pencils in the chest pocket, grey trousers, comfortable white shoes.
COLUMN 2 = school inspector, man about 52, short wavy salt and pepper hair, square glasses, clean shaven, tan skin, dark green knitted vest over a pale yellow shirt, a silver whistle hanging from the neck, brown trousers, brown shoes.
COLUMN 3 = firefighter, woman about 29, black hair in a short ponytail, dark tan skin, dark navy firefighter jacket and trousers with yellow and silver reflective stripes, red suspenders visible, black boots, red helmet held under one arm.
COLUMN 4 = veteran firefighter, man about 48, shaved head, thick black moustache, medium brown skin, red polo shirt, navy firefighter trousers with yellow reflective stripes, black boots.
COLUMN 5 = public office clerk, man about 34, short curly brown hair, thin moustache and goatee, light tan skin, light grey shirt, wine colored knitted cardigan, plain lanyard with blank card, black trousers, black shoes.''',
'barrio':'''Staff of different small businesses of the same Chilean town, each one with their own trade clothes, no brands and no readable text.
COLUMN 1 = hostel owner, sweet grandmother about 72, white hair in a round bun, rosy light brown skin, lilac knitted cardigan, flowered apron over a grey dress, soft slippers.
COLUMN 2 = butcher, big strong man about 44, short black hair under a white butcher cap, thick eyebrows, short stubble, tan skin, white shirt with rolled sleeves, dark red and white vertical striped apron, white rubber boots.
COLUMN 3 = collectibles and games shop owner, man about 27, messy medium length dark hair with one teal lock, round glasses, light skin, open purple plaid shirt over a black t-shirt with a small yellow star, blue jeans, colorful sneakers.
COLUMN 4 = hotel receptionist, woman about 31, long straight dark brown hair in a low side ponytail, brown skin, small pearl earrings, emerald green blazer with a small gold pin, white blouse, black skirt, black shoes.
COLUMN 5 = pharmacist, man about 57, grey hair combed back, short grey beard, brown skin, half moon glasses, white coat over a light blue shirt with a dark tie, grey trousers, black shoes.''',
'pueblo':'''People who work in different places of the same Chilean town, each one with their own work clothes, no brands and no readable text.
COLUMN 1 = village priest, man about 66, thin white hair, bushy white eyebrows, light brown skin, long plain black cassock with a white collar, small wooden cross on a cord, black shoes, kind tired smile.
COLUMN 2 = town hall receptionist, woman about 42, short curly black hair, brown skin, thin golden glasses, wine red blazer over a cream blouse, blank white badge, grey skirt, black low shoes.
COLUMN 3 = owner of a cosy cafe, elegant woman about 62, wavy silver hair held with a mustard yellow scarf, light tan skin, long blue linen apron over a white blouse, dark green trousers, brown clogs.
COLUMN 4 = ice cream seller, young man about 21, short bleached blond curly hair, tan skin, white paper garrison cap, pink and white vertical striped short sleeve shirt, white apron, light blue jeans, white sneakers.
COLUMN 5 = baker, woman about 36, dark brown hair completely covered by a white cap, round cheeks, medium brown skin, flour dusted white short sleeve chef jacket, long beige apron, grey checkered trousers, black clogs.''',
'artesanos':'''Craftspeople who sell their own work in the craft village of the same Chilean town, each one with their own work clothes, no brands and no readable text.
COLUMN 1 = weaver, woman about 64, two long grey braids, brown skin, dark felt hat, magenta and purple woven shawl with small zigzag pattern over a white blouse, dark blue long skirt, leather sandals.
COLUMN 2 = glass blower, man about 39, thick curly red brown beard, short hair, tan skin, round work goggles pushed up on the forehead, dark teal shirt with rolled sleeves, thick brown leather apron, black trousers, work boots.
COLUMN 3 = jeweler of stones, woman about 28, very short black pixie hair, dark skin, large turquoise stone earrings and necklace, loose violet tunic, light grey trousers, silver rings, brown sandals.
COLUMN 4 = leather craftsman, man about 58, wide brimmed brown leather hat, long grey moustache, weathered brown skin, checked beige and brown shirt, tan leather apron with small tools in the pockets, jeans, cowboy boots.
COLUMN 5 = wood carver, man about 45, shaved head with a green bandana, short black goatee, very dark skin, mustard henley shirt, sawdust stained olive overalls, brown boots.''',
'feria':'''People of the craft village and the schools of the same Chilean town, each one with their own work clothes, no brands and no readable text.
COLUMN 1 = dried fruit seller, plump cheerful woman about 55, dark hair in a low bun under a straw hat, tan skin, red gingham blouse, long white apron with big pockets, denim skirt, brown shoes.
COLUMN 2 = macrame artist, young man about 26, long light brown hair in a half bun, light skin, thin beard, cream crochet vest over a coral t-shirt, wide green trousers, knotted bracelets, sandals.
COLUMN 3 = language school teacher, young woman about 27, light brown wavy hair with two small buns, freckles, light tan skin, purple polka dot lab coat with a big yellow button, white t-shirt, jeans, colorful sneakers.
COLUMN 4 = technical high school workshop teacher, man about 50, short black hair with white sideburns, brown skin, dark blue mechanic overalls with grey reflective band, red rag hanging from the pocket, safety boots.
COLUMN 5 = primary school head teacher, woman about 60, short wavy dyed copper hair, fair skin, tortoiseshell glasses on a cord, dark green dress with a knitted beige cardigan, low brown shoes.'''}
def pedido(n): return f'''AUTORIZADO generar imagenes con tu herramienta imagegen y usar Python con Pillow; no preguntes ni esperes confirmacion. Prohibido git, instalar programas, borrar archivos, abrir Unity, tocar la carpeta Assets y modificar archivos que ya existan. Escribe SOLO dentro de {S} (ruta relativa al proyecto D:/escritorio/juego creado/My project). Responde en espanol simple.

TAREA: dibujar UNA lamina con 5 personajes secundarios NUEVOS del juego Villa del Chef: {n}. Son gente que atiende locales. Tienen que verse del MISMO estilo que los personajes del juego, pero ser personas distintas: el dueno pidio expresamente NO usar a sus personajes, asi que ninguna cara, peinado o ropa puede parecerse a los de la referencia. Se dibujan DESDE CERO con imagegen, nunca armados por codigo.

1. Abre y mira {R}/ref_estilo.png. Sirve SOLO para copiar la forma de dibujar: chibi de pixel art, cabeza grande, cuerpo corto y macizo, contorno oscuro, ojos expresivos, sombreado, tamano de pixel y proporciones.
2. Usa este pedido completo, palabra por palabra, en imagegen:
Detailed pixel art chibi game characters sheet, same drawing style, proportions, outline and pixel size as the reference image, but completely NEW people. Exactly 20 full body figures in a perfectly regular grid of 5 columns and 4 rows, all the same scale, feet on the same line in each row, wide empty space between figures, nothing cropped, flat plain magenta background #FF00FF, no floor shadow, no text, no labels, no grid lines. Each COLUMN is always the same person with identical face, hair, clothes and colors in its 4 rows. All figures face the viewer, standing.
{G[n]}
ROW 1 = standing relaxed, calm friendly face, eyes open, hands together in front of the waist. ROW 2 = exactly the same pose as row 1 but eyes gently closed (blink). ROW 3 = greeting, one hand raised at shoulder height, open smile. ROW 4 = working, looking down a little, both hands in front at waist height holding a small sheet of paper or a tool of the trade.
3. Imagen cuadrada lo mas grande posible (minimo 1024x1024).
4. Revisa con SI o NO: a) 20 figuras completas, 5 columnas por 4 filas, separadas; b) cada columna es la misma persona en las 4 filas; c) mismo estilo y proporcion que la referencia; d) nadie se parece a un personaje de la referencia; e) ropa segun el pedido; f) fila 2 igual a la fila 1 con ojos cerrados; g) manos correctas, sin brazos de mas; h) sin texto ni marcas; i) fondo magenta liso.
5. Si algo sale NO, repite la lamina entera diciendo que fallo, hasta 3 veces. Quedate con la mejor.
6. Entrega {S}/{n}.png (tal como salio, en PNG). Guarda los descartados como {n}_intento1.png, etc.
7. Termina con la lista de la a) a la i) con SI o NO sincero.'''
for n in sys.argv[1:] or list(G):
    log=f'Reports/L1_04/codex_personal_{n}.out'; t=''
    for i in range(48):
        if os.path.exists(f'{S}/{n}.png'): break
        subprocess.run(['node',C,'task','--write','--effort','medium',pedido(n)],stdout=open(log,'w',encoding='utf-8'),stderr=subprocess.STDOUT)
        t=open(log,encoding='utf-8',errors='replace').read()
        if 'usage limit' not in t.lower(): break
        print(time.strftime('%H:%M'),n,'limite de uso, espero 10 min',flush=True); time.sleep(600)
    print(time.strftime('%H:%M'),n,os.path.exists(f'{S}/{n}.png'),flush=True); print(re.sub(r'[\w.+-]+@[\w.-]+','<correo>',t)[-1200:],flush=True)
