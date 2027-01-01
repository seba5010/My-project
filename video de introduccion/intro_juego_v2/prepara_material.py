# Junta el material de la intro v2 sin tocar Assets: hojas de personajes, atlas de la ciudad en 4 horas,
# cerros, plaza de noche, logo recortado, cuadros de la pelea grabada, cocina y sonidos.
import os, json, glob, re, subprocess
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.abspath(AQUI + '/../..')
os.chdir(RAIZ)
R, A, OUT = 'Assets/_Projet/Resources/', 'Assets/_Projet/Art/', AQUI + '/assets/img/'
FF = 'D:/herramientas/pylibs/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
ab = lambda p: Image.open(p).convert('RGBA')

# ---------- luz de cada hora: madrugada, día, atardecer, noche (multiplica y suma) ----------
LUZ = [((1.0, .93, .95), (10, 2, 8)), ((1, 1, 1), (0, 0, 0)), ((1.03, .86, .74), (12, 2, 0)), ((.62, .68, .98), (4, 6, 20))]
def luz(im, h, f=1.0):
    a = np.array(im).astype(float); m, s = LUZ[h]
    for c in range(3): a[..., c] = a[..., c] * (1 + (m[c] - 1) * f) + s[c] * f * (a[..., 3] > 0)
    return Image.fromarray(a.clip(0, 255).round().astype('uint8'))

# ---------- personajes ----------
idx = json.load(open(R + 'Characters/character_index.json', encoding='utf8'))['characters']
IDS = [c['id'] for c in idx if c['selectableAsPlayer'] and c['id'] not in ('luis', 'nikol', 'yisus')]
def nombre(i):
    t = open(R + f'Characters/{i}.asset', encoding='utf8').read()
    n = re.search(r'displayName: (.+)', t)[1].strip().strip('"')
    n = re.sub(r'\\x([0-9A-F]{2})', lambda m: chr(int(m[1], 16)), n)
    return {'Andres Arica': 'Andrés Arica', 'Bastian': 'Bastián', 'Duvan': 'Duván'}.get(n, n)
G = 'Assets/_Projet/Generated/CharacterSprites/'
hoja = Image.new('RGBA', (128 * 12, 128 * len(IDS)))
for k, i in enumerate(IDS):
    s = ab(G + i + '/movimientos_rnormal_reconstructed.png')
    for f in range(4):
        for col, fila in ((0, 7), (4, 15), (8, 0)):          # camina a la derecha, celebra, quieto de frente
            hoja.paste(s.crop((f * 128, fila * 128, f * 128 + 128, fila * 128 + 128)), ((col + f) * 128, k * 128))
for h in range(4): luz(hoja, h, .5 if h == 3 else .9).save(OUT + f'gente_{h}.png')
# para el final de noche: la misma hoja con la luz de los faroles en el contorno
a = np.array(luz(hoja, 3, .25)); al = a[..., 3] > 127; borde = np.zeros_like(al)
for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): borde |= np.roll(al, (dy, dx), (0, 1))
borde &= ~al; a[borde] = (255, 206, 124, 255); Image.fromarray(a).save(OUT + 'gente_4.png')
# hojas completas de los que cocinan y atienden, y de los clientes sentados
for i in ('seba', 'millaray', 'camilo', 'zack', 'valentin'): ab(G + i + '/movimientos_rnchef_reconstructed.png').save(OUT + f'chef_{i}.png')
for i in ('conny', 'mario', 'dafne', 'rafa'): ab(G + i + '/Extended/movimientos_extended_reconstructed.png').save(OUT + f'mesa_{i}.png')

# ---------- atlas de la ciudad ----------
E, D, P, S1, V = R + 'Exterior/facade_', R + 'Decorations/', A + 'Environment/PlazaNueva/plaza_', R + 'Decorations/SectoresV1/', R + 'Vehiculos/'
PIEZAS = {}
for n in ('banco_patito bar_guatero bodega bomberos cafe cafeteria_tacita carniceria_huachalomo casa_cultura casino_peso club_social '
          'colegio_aplicados colegio_recreo correo escuela_trabalenguas farmacia_alivio farmacia fuente_soda heladeria hostal_cachurero hostal_cieloraso '
          'hostal_nana hostal_sabana hotel_damasco hotel_siesta hotel_viento iglesia liceo museo_entomologico optica panaderia pool_taco '
          'pueblo_artesanos registro_civil restaurante_chancha restaurante_esquina restaurante_reloj restoran_cuchara supermercado teatro_municipal tienda_cachivache zapateria').split():
    q = [f[:-4] for f in glob.glob(E + n + '_vicuna*.png') if not re.search(r'_(dawn|sunset|night|lit|unlit)\.png$', f)]
    if not q: raise SystemExit('falta fachada ' + n)
    PIEZAS[n] = sorted(q)[-1]                                   # la versión más nueva (_v2) si existe
for n in ('casa_hoy_balcon', 'casa_hoy_blanca', 'casa_hoy_celeste', 'casa_hoy_ocre', 'casa_hoy_porton', 'casa_hoy_terracota', 'casa_hoy_verde', 'edificio_hoy_locales'): PIEZAS[n] = S1 + n
PIEZAS['restaurante'] = D + 'restaurant_facade_stage3'; PIEZAS['torre'] = D + 'decor_torre_bauer'
for n in ('jacaranda_a', 'jacaranda_b', 'pimiento_a', 'pimiento_b', 'palmera_a', 'palmera_b', 'frondoso_a', 'frondoso_b', 'florido', 'banca_sur', 'farol_alto',
          'cantero_gazanias', 'cantero_margaritas', 'cantero_rosas', 'cantero_violetas', 'basurero', 'globos', 'mote', 'palomas', 'bandera', 'jardinera_rosa', 'jardinera_amarilla'): PIEZAS[n] = P + n
for n in ('taxi', 'colectivo', 'auto_rojo', 'auto_blanco', 'auto_gris', 'camioneta_azul', 'micro', 'bus_norte'):
    for k in range(4): PIEZAS[f'{n}_{k}'] = f'{V}{n}_lado_{k}'; PIEZAS[f'{n}_i{k}'] = f'{V}{n}_lado_izq_{k}'
PIEZAS['letrero_taxis'] = V + 'letrero_taxis'; PIEZAS['letrero_colectivos'] = V + 'letrero_colectivos'
SUF = [('_dawn',), ('',), ('_sunset',), ('_night_lit', '_night')]
im4, faltan = {}, []
for n, b in PIEZAS.items():
    base = ab(b + '.png'); q = []
    for h, su in enumerate(SUF):
        f = next((b + s + '.png' for s in su if os.path.exists(b + s + '.png')), None)
        if f is None: faltan.append((n, h))
        x = ab(f) if f else luz(base, h)
        if x.size != base.size: raise SystemExit(f'{n} cambia de tamaño en la hora {h}')
        q.append(x)
    im4[n] = q
orden = sorted(im4, key=lambda n: -im4[n][0].height); W = 2048; x = y = alto = 0; caja = {}
for n in orden:
    w, h = im4[n][0].size
    if x + w + 2 > W: x, y, alto = 0, y + alto + 2, 0
    caja[n] = [x, y, w, h]; x += w + 2; alto = max(alto, h)
for h in range(4):
    a = Image.new('RGBA', (W, y + alto))
    for n in orden: a.paste(im4[n][h], caja[n][:2])
    a.save(OUT + f'ciudad_{h}.png')
# hasta dónde llega el dibujo de verdad (sin la sombra), para apoyarlo en la vereda
pie = {}
for n in orden:
    al = np.array(im4[n][1])[..., 3]; fil = np.where((al == 255).sum(1) > 0)[0]; pie[n] = int(im4[n][1].height - 1 - fil[-1])
print('atlas', W, y + alto, 'piezas', len(orden), 'sin hora propia', sorted({n for n, _ in faltan if not n.startswith(('taxi', 'colec', 'auto', 'cam', 'mic', 'bus', 'letr'))}))

# ---------- suelo ----------
F = R + 'Floor/'
cem, asf, sol = ab(F + 'floor_cement_vicuna.png'), ab(F + 'road_asphalt_vicuna.png'), ab(F + 'floor_solera_vicuna.png')
asf = asf.rotate(90); liso = asf.copy(); d = np.array(asf)
ama = (d[..., 0].astype(int) - d[..., 2]) > 60
print('raya amarilla filas', np.where(ama.any(1))[0], 'cols', np.where(ama.any(0))[0])
for yy, xx in zip(*np.where(ama)): d[yy, xx] = d[(yy + 11) % 32, xx]
liso = Image.fromarray(d)
suelo = Image.new('RGBA', (32, 32 * 3 + 8)); suelo.paste(cem, (0, 0)); suelo.paste(asf, (0, 32)); suelo.paste(liso, (0, 64)); suelo.paste(sol, (0, 96))
for h in range(4): luz(suelo, h).save(OUT + f'suelo_{h}.png')

# ---------- cerros (la vista aprobada del cerro de la Virgen, sin mirador) ----------
C = 'Reports/Dispatch/arte/escenarios/cerro_v3/'
def valle(f):
    a = np.array(Image.open(f).convert('RGB')).astype(int)[70:142, :534]; mag = (a[..., 0] > a[..., 1] * 3 + 60) & (a[..., 2] > a[..., 1] * 3 + 60)
    b = np.dstack([a, np.where(mag, 0, 255)]).astype('uint8'); b = np.concatenate([b, b[:, ::-1]], 1)     # espejo para que siga sin corte
    return Image.fromarray(b)
dia, tar = valle(C + 'dia/fuentes_cerro/01_valle.png'), valle(C + 'fuentes_cerro/01_valle.png')
def noche(im):
    a = np.array(im).astype(float); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    luces = (r > 215) & (g > 120) & (b < 130)                                           # ventanas encendidas del pueblo
    o = np.dstack([r * .30 + 6, g * .34 + 10, b * .52 + 26]); o[luces] = a[..., :3][luces]
    a[..., :3] = o; return Image.fromarray(a.clip(0, 255).astype('uint8'))
for h, q in enumerate((luz(dia, 0), dia, tar, noche(tar))): q.save(OUT + f'cerros_{h}.png')

# ---------- plaza de noche ----------
VS = R + 'UI/VS/'
pz = Image.open(VS + 'fondo_plaza.png').convert('RGB').resize((400, 190), 0); a = np.array(pz).astype(float); H, Wd = a.shape[:2]
r, g, b = a[..., 0], a[..., 1], a[..., 2]
cielo = (b > g + 8) & (b > r + 28) & (b > 185)
# el cielo es lo celeste conectado con el borde de arriba (la pileta no entra)
m = np.zeros((H, Wd), bool); pila = [(0, x) for x in range(Wd) if cielo[0, x]]
while pila:
    y0, x0 = pila.pop()
    if m[y0, x0]: continue
    m[y0, x0] = True
    for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
        yy, xx = y0 + dy, x0 + dx
        if 0 <= yy < H and 0 <= xx < Wd and cielo[yy, xx] and not m[yy, xx]: pila.append((yy, xx))
m |= cielo & (np.arange(H)[:, None] < 78)
o = np.dstack([r * .40 + 6, g * .44 + 10, b * .66 + 26])
far = [(55, 66), (139, 66), (259, 66), (359, 66)]                                       # faroles: x, y en cuadros de 4 px
yy, xx = np.mgrid[0:H, 0:Wd]
for fx, fy in far:
    d1 = np.exp(-(((xx - fx) / 34.) ** 2 + ((yy - fy) / 30.) ** 2)); d2 = np.exp(-(((xx - fx) / 40.) ** 2 + ((yy - 116) / 11.) ** 2)) * (yy > 100)
    k = np.round(np.clip(d1 * .75 + d2 * .6, 0, 1) * 6) / 6.                              # luz en escalones, no degradado liso
    for c, z in enumerate((1.0, .80, .46)): o[..., c] = o[..., c] + (a[..., c] * z + 14 * z - o[..., c]) * k * .85
vid = (r > 195) & (g > 180) & (b > 120) & (yy > 60) & (yy < 72)
for fx, fy in far: q = vid & (abs(xx - fx) < 7); o[q] = (255, 226, 140)
for (x0, y0, x1, y1) in ((110, 62, 118, 73), (108, 80, 122, 88)):                         # ventanas de la iglesia
    z = np.zeros((H, Wd), bool); z[y0:y1, x0:x1] = True; q = z & (r < 150) & (r > g + 20); o[q] = (246, 170, 74)
al = np.where(m, 0, 255); Image.fromarray(np.dstack([o.clip(0, 255), al]).astype('uint8')).save(OUT + 'plaza_noche.png')

# ---------- logo recortado de la portada ----------
lg = Image.open(A + 'UI/MainMenu/villa_del_chef_main_menu_background.png').convert('RGB').crop((575, 0, 1065, 340))
pol = [(200,62),(196,46),(197,28),(204,19),(214,14),(230,17),(238,9),(254,5),(272,8),(281,17),(296,15),(308,24),(313,38),(309,50),(318,44),(323,33),(333,32),(341,38),(342,33),(350,31),(352,22),(362,21),(374,30),(375,40),(368,47),
       (377,46),(389,42),(404,43),(403,52),(410,52),(418,46),(433,46),(446,56),(444,68),(438,73),(446,77),(448,87),(460,84),(477,81),(480,92),(475,104),(488,110),(489,152),(481,160),(484,166),(478,177),(468,180),(472,189),(486,190),(489,200),
       (484,213),(476,214),(480,226),(474,239),(464,240),(465,252),(460,264),(448,273),(442,272),(439,282),(428,297),(414,293),(409,286),(406,300),(400,311),(397,300),(392,322),(386,328),(360,325),(300,321),(250,319),(200,321),(150,326),
       (122,330),(112,322),(109,308),(103,300),(103,287),(96,284),(88,290),(78,284),(66,280),(55,285),(44,279),(44,268),(49,258),(41,252),(37,246),(26,251),(17,240),(23,232),(19,226),(27,217),(15,206),(15,196),(20,188),(31,188),
       (33,181),(39,172),(34,169),(28,172),(11,158),(13,148),(23,146),(17,138),(19,132),(32,132),(27,122),(29,115),(36,112),(28,105),(24,92),(33,88),(45,92),(58,98),(72,97),(80,95),(81,85),(92,80),(104,76),(98,70),(92,62),(96,54),(106,54),(110,60),(117,58),(114,48),(120,42),(129,43),
       (127,33),(136,23),(150,24),(156,33),(152,42),(157,48),(164,44),(161,38),(174,29),(189,33),(196,42)]
z = 4; mk = Image.new('L', (490 * z, 340 * z), 0); ImageDraw.Draw(mk).polygon([(int(x * z), int(y * z)) for x, y in pol], fill=255)
mk = np.array(mk.resize((490, 340), 1).filter(ImageFilter.GaussianBlur(.6))).astype(float)
a = np.array(lg).astype(float); az = np.clip((a[..., 2] - np.maximum(a[..., 0], a[..., 1]) - 22) / 40., 0, 1)       # cielo celeste entre las hojas
Y, X = np.mgrid[0:340, 0:490]; az[(X > 30) & (X < 80) & (Y > 172) & (Y < 230)] = 0                                    # las uvas no son cielo
mk *= 1 - az; a[..., 2] = np.minimum(a[..., 2], np.where(az > 0, np.maximum(a[..., 0], a[..., 1]) + 5, 255))
logo = Image.fromarray(np.dstack([a, mk]).astype('uint8')); logo.save(OUT + 'logo.png')

# ---------- pantallas ----------
Image.open('Reports/QA_Capturas/intro_cocina_4k.png').convert('RGB').crop((60, 1170, 1900, 1900)).save(OUT + 'cocina.png')
copias = {'muro': A + 'Construction/wall_wood_rustic.png', 'ventana': R + 'Exterior/window_wood_curtains.png', 'piso_comedor': R + 'Floor/floor_restaurant_wood.png', 'mesa': A + 'Furniture/Tables/table_wood.png',
          'silla': A + 'Furniture/Chairs/chair_wood_side.png', 'cazuela': A + 'Food/InUse/PreparedDishes/rec_cazuela.png', 'pastel': A + 'Food/InUse/PreparedDishes/rec_pastel_choclo.png',
          'buganvilia': D + 'decor_planter_bougainvillea.png', 'boleta': R + 'UI/Receipts/boleta_manual.png', 'pagado': R + 'UI/Receipts/sello_pagado.png',
          'fondo_cocina': VS + 'fondo_cocina.png', 'marco_madera': R + 'UI/Panels/ui_wood_panel_9slice.png', 'pergamino': R + 'UI/Panels/ui_parchment_9slice.png', 'casilla': R + 'UI/Casino/casilla_junta.png',
          'marco_tablero': R + 'UI/Casino/marco_tablero_9slice.png', 'placa': R + 'UI/HUD/ui_badge_pill_wood.png', 'cinta': R + 'UI/HUD/hud_objetivo_cinta_9slice.png', 'anuncio': VS + 'cartel_anuncio.png', 'combo': VS + 'cartel_combo.png',
          'pool_mesa': R + 'UI/Pool/pool_mesa.png', 'pool_fondo': R + 'UI/Pool/pool_fondo.png', 'pool_bolas': R + 'UI/Pool/pool_bolas.png', 'pool_taco': R + 'UI/Pool/pool_taco_maestro.png', 'pool_sombra': R + 'UI/Pool/pool_sombra.png',
          'casino_fondo': R + 'UI/Casino/fondo_casino.png', 'maquina': R + 'UI/Casino/maquina_frente.png', 'palanca_1': R + 'UI/Casino/palanca_arriba.png', 'palanca_0': R + 'UI/Casino/palanca_abajo.png',
          'telefono': R + 'UI/Phone/phone_chassis_frame.png', 'halo': R + 'Decorations/light_halo_warm.png'}   # se entibia más abajo
for n in ('fx_golpe', 'fx_fuerte', 'fx_polvo', 'fx_estrella', 'fx_lunas', 'fx_nubes_dia', 'fx_nubes_noche', 'fx_sol', 'fx_fuego', 'fx_condor', 'fx_lineas', 'fx_fugaz'): copias[n] = VS + n + '.png'
for n in ('moneda_10', 'moneda_50', 'moneda_100', 'moneda_500', 'billete_1000', 'billete_5000', 'billete_10000', 'monedas_bolsa'): copias[n] = R + f'UI/Dinero/{n}.png'
for n in 'map taxi shop missions recipebook chat bank multiplayer album staff messages profile build inventory midia miracles'.split():
    copias['app_' + n] = R + ('UI/Phone/icon_taxi.png' if n == 'taxi' else f'UI/Phone/icon_app_{n}.png')
for k, n in enumerate(('rec_completo_italiano', 'rec_mote_huesillos', 'rec_te', 'rec_ensalada_chilena', 'rec_leche_asada', 'rec_humitas')): copias[f'ficha_{k}'] = A + f'Food/InUse/PreparedDishes/{n}.png'
copias['ficha_6'] = glob.glob(A + 'Food/**/44_frenchfries.png', recursive=True)[0]
tam = {}
for n, p in copias.items(): q = ab(p); q.save(OUT + n + '.png'); tam[n] = q.size
q = np.array(ab(OUT + 'halo.png')).astype(float); lz = q[..., 3] / q[..., 3].max(); lz = lz ** 1.4; print('halo', q[..., :3][q[..., 3] > 0].mean(0))
Image.fromarray(np.dstack([np.full_like(lz, 255), np.full_like(lz, 178), np.full_like(lz, 84), lz * 150]).astype('uint8')).save(OUT + 'halo.png')

# ---------- pelea grabada (Amaro contra Gabriel): presentación, un golpe y el nocaut ----------
V1 = 'Reports/QA_Capturas/Amaro vs Gabriel - Pura pelea.mp4'
for n, t, dur, corte in (('vs', .65, 1.2, '1744:981:46:0'), ('golpe', 12.20, .7, '1280:720:60:232'), ('ko', 55.05, .8, '1676:942:122:6')):
    for f in glob.glob(AQUI + f'/assets/pelea/{n}_*.jpg'): os.remove(f)
    subprocess.run([FF, '-v', 'error', '-y', '-ss', str(t), '-t', str(dur), '-i', V1, '-vf', f'crop={corte},scale=1280:720:flags=lanczos', '-q:v', '2', AQUI + f'/assets/pelea/{n}_%02d.jpg'], check=True)
print({n: len(glob.glob(AQUI + f'/assets/pelea/{n}_*.jpg')) for n in ('vs', 'golpe', 'ko')})

json.dump(dict(ids=IDS, nombres=[nombre(i) for i in IDS], caja=caja, pie=pie), open(AQUI + '/assets/datos.json', 'w', encoding='utf8'), ensure_ascii=False)
print(len(IDS), [nombre(i) for i in IDS])
