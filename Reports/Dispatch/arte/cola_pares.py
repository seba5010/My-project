"""Pide a Codex láminas de pelea, de a una. Uso: cola_frames.py mario_negro_2 alex_negro_1 ...
Deja todo en pelea_arte/codex; pasa a pelea_arte/hojas solo después de compararlo con el original."""
import os, re, subprocess, sys, time
R = 'Reports/Dispatch/pelea_arte'; S = R + '/codex'
C = 'C:/Users/seba5/.claude/plugins/cache/openai-codex/codex/1.0.6/scripts/codex-companion.mjs'
sys.path.insert(0, 'Reports/Dispatch/arte'); args = sys.argv[1:]
sys.argv = ['lote_pelea.py', 'C0']; import lote_pelea as L
rel = lambda p: os.path.relpath(p, os.getcwd()).replace('\\', '/') if os.path.isabs(p) else p
import importlib, fichas_pelea, piel_pelea as T
def piel(q):
    a = T.abre(f'{R}/ref_limpia/{q}_cara.png'); l, s = T.tonos(a, T.mascara(a)); return tuple(int(x) for x in l), tuple(int(x) for x in s)
def encargo(n):
    L.F = importlib.reload(fichas_pelea).F            # las fichas se pueden corregir con la fila andando
    q, k = n.rsplit('_', 1); k = int(k); t, refs = L.pedido(q, k); refs = [rel(r) for r in refs]
    if q.endswith('_blanco') and not all(os.path.isfile(r) for r in refs): return None
    if k == 2 and not q.endswith('_blanco') and not os.path.exists(refs[0]):          # sin aprobar todavía: sigue con la que acaba de dibujar, así salen las 24 poses juntas
        refs[0] = f'{S}/{q}_1.png'
        if not os.path.exists(refs[0]): return None
    open(f'{R}/pedidos/{n}.txt', 'w', encoding='utf-8').write(t + '\n')
    estilo = f'{R}/hojas/camilo_negro_{k}.jpg'; lista = '\n'.join(f'- IMAGE {i}: {r}' for i, r in enumerate(refs, 1))
    return f'''AUTORIZADO generar imagenes con tu herramienta imagegen y usar Python con Pillow; no preguntes ni esperes confirmacion. Prohibido git, instalar programas, borrar archivos, abrir Unity, tocar la carpeta Assets y modificar archivos que ya existan. Escribe SOLO dentro de {S} (ruta relativa al proyecto D:/escritorio/juego creado/My project). Responde en espanol simple.

TAREA: dibujar UNA lamina de 12 cuadros de pelea del juego Villa del Chef: {n}. El dueno exige que el personaje sea SUPER FIEL a su ilustracion original y que combine con las laminas que ya aprobo. Ya rechazo laminas porque el pelo o la cara no eran los del personaje. Los cuadros se dibujan DESDE CERO: nada de recortar, pegar, deformar ni armar piezas de otras imagenes por codigo.

1. Abre y mira con atencion estas imagenes, en este orden, y usalas como referencias al generar:
{lista}
- IMAGE 4: {estilo} . Es una lamina YA APROBADA de OTRO personaje. Sirve SOLO para copiar la forma de dibujar: tamano de pixel, contorno, sombreado, proporcion de cabeza y cuerpo, tamano y separacion de las figuras. No copies de ella cara, pelo, barba, accesorios ni piel.
2. Lee completo {R}/pedidos/{n}.txt : es la descripcion exacta (identidad, uniforme, zapatos, lo que nunca se dibuja y las 12 poses). Usala entera y palabra por palabra en el pedido a imagegen, agregando la aclaracion de IMAGE 4 y esta linea sobre la piel: SKIN TONE must match IMAGE 1 exactly, lit skin RGB {piel(q)[0]}, shaded skin RGB {piel(q)[1]}, not paler and not pinker. No agregues ni quites rasgos.
3. Genera la lamina completa en una sola imagen cuadrada, lo mas grande posible (minimo 1024x1024), fondo magenta liso #FF00FF.
4. Pon el resultado al lado de la ilustracion original y contesta SI o NO: a) pelo: misma forma, largo, peinado y color en las 12; b) misma forma de cara, menton, ojos, cejas y expresion tranquila; c) barba o su ausencia y mismo tono de piel; d) lentes, gorro, joyas y tatuajes completos y en su lugar en las 12; e) uniforme, ribetes, botones y delantal correctos en las 12; f) zapatos; g) 12 figuras completas y separadas, 4 columnas x 3 filas, sin cortes, sin manos ni piernas de mas; h) poses correctas, mirando a la DERECHA; i) mismo estilo que IMAGE 4.
5. Si algo sale NO, repite la lamina entera diciendo exactamente que fallo y como es en el original, hasta 3 veces. Quedate con la mejor.
6. Entrega: {S}/{n}.png (la imagen elegida tal como salio, solo pasada a PNG) y {S}/{n}_revision.png (a la izquierda la ilustracion original, a la derecha acercamientos x3 de las cabezas de las figuras 1, 4 y 12). Guarda tambien los intentos descartados como {n}_intento1.png, etc.
7. Termina con la lista de la a) a la i) con SI o NO sincero y que quedo dudoso.'''
FILA = 'Reports/Dispatch/arte/fila_pares.txt'      # sin argumentos: toma siempre la primera línea que falte por dibujar; se puede editar en marcha
def pareja(n):
    # las dos laminas del personaje en un solo encargo: lee las referencias una vez y la segunda sale igual a la primera
    p = encargo(n); q, k = n.rsplit('_', 1); m = f'{q}_2'
    if not p or k != '1' or os.path.exists(f'{S}/{m}.png'): return p
    t, refs = L.pedido(q, 2); open(f'{R}/pedidos/{m}.txt', 'w', encoding='utf-8').write(t + '\n')
    if q.endswith('_blanco'):
        return p + f'''

SEGUNDA PARTE, en esta misma sesion y sin preguntar: cuando {S}/{n}.png ya este entregada y revisada, dibuja la lamina 2 del MISMO personaje: {m}, otra imagen aparte con 12 cuadros (nunca las 24 poses en una sola imagen). Repite los pasos 2 a 7 con {R}/pedidos/{m}.txt y estas referencias: IMAGE 1 = {rel(refs[0])} (lamina negra aprobada, manda en las 12 poses, la cara y el pelo), IMAGE 2 = {rel(refs[1])} (el uniforme blanco), IMAGE 3 = {S}/{n}.png recien entregada (el uniforme blanco ya dibujado debe quedar identico). Entrega {S}/{m}.png y {S}/{m}_revision.png, con las mismas exigencias y hasta 3 intentos. Guarda cada lamina apenas la apruebes, por si se corta la sesion.'''
    return p + f'''

SEGUNDA PARTE, en esta misma sesion y sin preguntar: cuando {S}/{n}.png ya este entregada y revisada, dibuja la lamina 2 del MISMO personaje: {m}, otra imagen aparte con 12 cuadros mas (nunca las 24 poses en una sola imagen). Repite los pasos 2 a 7 con {R}/pedidos/{m}.txt, usando como IMAGE 1 la lamina {S}/{n}.png recien entregada para que cara, pelo, piel, uniforme, tamano y estilo sean identicos, mas la ilustracion original, y como ejemplo de estilo {R}/hojas/camilo_negro_2.jpg . Entrega {S}/{m}.png y {S}/{m}_revision.png, con las mismas exigencias y hasta 3 intentos. Guarda cada lamina apenas la apruebes, por si se corta la sesion.'''
def turnos():
    yield from args
    vistos = set()
    while not args:
        cola = [x.strip() for x in open(FILA, encoding='utf-8') if x.strip() and not x.startswith('#')]
        n = next((x for x in cola if x not in vistos and not os.path.exists(f'{S}/{x}.png')), None)
        if not n: return
        vistos.add(n); yield n
for n in turnos():
    log = f'Reports/L1_04/codex_frames_{n}.out'; t = ''; n0 = n
    for i in range(48):
        if os.path.exists(f'{S}/{n}.png'):          # se corto despues de la primera: sigue solo con la que falta
            m = n[:-1] + '2'
            if n.endswith('_2') or os.path.exists(f'{S}/{m}.png'): break
            n = m
        p = pareja(n)
        if not p: print(n, 'falta la lamina 1, la salto', flush=True); break
        subprocess.run(['node', C, 'task', '--write', '--effort', 'medium', p], stdout=open(log, 'w', encoding='utf-8'), stderr=subprocess.STDOUT)
        t = open(log, encoding='utf-8', errors='replace').read()
        if 'usage limit' not in t.lower(): break
        print(time.strftime('%H:%M'), n, 'limite de uso, espero 30 min', flush=True); time.sleep(1800)
    q = n0.rsplit('_', 1)[0]
    print(time.strftime('%H:%M'), q, [os.path.exists(f'{S}/{q}_{k}.png') for k in (1, 2)], flush=True)
    print(re.sub(r'[\w.+-]+@[\w.-]+', '<correo>', t)[-1500:], flush=True)
