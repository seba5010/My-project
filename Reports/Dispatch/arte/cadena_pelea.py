"""Pide a Antigravity los cuadros de pelea que faltan, de a cinco, y junta lo entregado en pelea_arte/hojas.
No mete nada al juego: eso se hace después de mirarlos, con empaqueta_pelea.py."""
import os, re, glob, shutil, subprocess, sys, time
D = 'Reports/Dispatch/pelea_arte/'; H = D + 'hojas/'; PY = sys.executable
negros = 'diego_serena sebas camilo mario conny seba andrea reinaldo jerry juan luis_oscar gabriel millaray alex amaro andres_arica bastian belial benja_bacaba carlos dafne dana diego_vallenar duvan erin jorge maty_hermano mauricio nico rafa tori zack'.split()
TODOS = [i + '_negro' for i in negros] + [i + '_blanco' for i in negros]
existe = lambda n: any(os.path.exists(f'{H}{n}{e}') for e in ('.jpg', '.png'))
hay = lambda q, k: any(os.path.exists(f'{H}{q}_{k}{e}') for e in ('.jpg', '.png'))
def juntar():
    n = 0
    for f in glob.glob(D + 'INDICE_L*.md'):
        for l in open(f, encoding='utf-8', errors='replace'):
            m = re.match(r'\W*(\w+_(?:negro|blanco))_([12])\W*\|\W*([A-Za-z]:[^|`]+?\.(?:jpg|png|jpeg))', l.strip())
            if m and not hay(m[1], m[2]) and os.path.exists(m[3]): shutil.copy(m[3], f'{H}{m[1]}_{m[2]}{os.path.splitext(m[3])[1]}'); n += 1
    return n
def juntar_pasos():
    n = 0
    for f in glob.glob(D + 'INDICE_L*.md'):
        for l in open(f, encoding='utf-8', errors='replace'):
            m = re.match(r'\W*(\w+_paso)\W*\|\W*([A-Za-z]:[^|`]+?\.(?:jpg|png|jpeg))', l.strip())
            if m and not existe(m[1]) and os.path.exists(m[2]): shutil.copy(m[2], H + m[1] + os.path.splitext(m[2])[1]); n += 1
    return n
def di(*a): print(time.strftime('%H:%M'), *a, flush=True)
def espera(n):
    """Minutos hasta que vuelva la cuota, según lo que anotó el dibujante."""
    t = ''.join(open(f, encoding='utf-8', errors='replace').read() for f in (f'{D}INDICE_{n}.md', f'D:/tmp_render_vdc/agy_{n}.out') if os.path.exists(f))
    m = re.findall(r'(\d+)h\s?(\d+)m', t); return min(int(m[-1][0]) * 60 + int(m[-1][1]) + 4, 330) if m else 45
juntar(); juntar_pasos(); vacias = 0
if len(sys.argv) > 2: di('espero', sys.argv[2], 'min'); time.sleep(int(sys.argv[2]) * 60)
for v in range(int(sys.argv[1]), 80):
    faltan = [q for q in TODOS if not (hay(q, 1) and hay(q, 2))]
    # La hoja de caminar se pide cuando el chef ya tiene su imagen 1. Hasta aprobar la guía 3, solo la de Camilo.
    pasos = [i + '_paso' for i in negros if hay(i + '_negro', 1) and not existe(i + '_paso')]
    if not glob.glob(D + 'guia/poses_3.*'): pasos = [p for p in pasos if p == 'camilo_paso']
    if not faltan and not pasos: di('COMPLETO'); break
    # Pedidos por el dueño, en este orden: van antes que el resto.
    pri = [q for q in ('diego_serena_negro', 'sebas_negro', 'mario_negro', 'belial_negro') if q in faltan]
    # Orden del dueño (2026-12-25): primero todos con el uniforme negro, después caminar y al final el blanco.
    oscuros = [q for q in faltan if q.endswith('_negro')]
    lote = pri or oscuros[:5] or pasos[:5] or faltan[:5]; n = f'L{v}'; di(n, *lote)
    subprocess.run([PY, 'Reports/Dispatch/arte/lote_pelea.py', n, *lote], check=True)
    medias = [f'De {q} genera SOLO la imagen {1 if hay(q, 2) else 2}; la otra ya está aprobada en pelea_arte/hojas: pásala como referencia para que cara, pelo y ropa queden iguales.' for q in lote if q in TODOS and hay(q, 1) != hay(q, 2)]
    if medias: open(f'Reports/Dispatch/agy/PELEA_{n}.txt', 'a', encoding='utf-8').write('\n'.join(medias) + '\n')
    subprocess.run(['powershell', '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', 'Reports/Dispatch/agy/run.ps1', '-name', 'PELEA_' + n], stdout=open(f'D:/tmp_render_vdc/agy_{n}.out', 'w'), stderr=subprocess.STDOUT)
    k = juntar() + juntar_pasos(); di(n, 'juntadas', k); vacias = 0 if k else vacias + 1
    if vacias >= 14: di('SIN AVANCE'); break
    if len(sys.argv) > 3 and v + 1 >= int(sys.argv[1]) + int(sys.argv[3]): di('fin del turno, faltan', espera(n), 'min de cuota'); break
    if any(q in TODOS and not (hay(q, 1) and hay(q, 2)) for q in lote): m = espera(n); di('falta cuota, espero', m, 'min'); time.sleep(m * 60)
