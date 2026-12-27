"""Iguala la piel de una lámina de Codex y arma la comparación con el original. Uso: revisa_frames.py id_traje_N"""
import sys, os; sys.path.insert(0, 'Reports/Dispatch/arte')
import piel_pelea as T, empaqueta_pelea as E
from PIL import Image
n = sys.argv[1]; q = n.rsplit('_', 1)[0]; R = 'Reports/Dispatch/pelea_arte/'
T.main(f'{R}codex/{n}.png', f'{R}piel/{n}.png', f'{R}ref_limpia/{q}_cara.png')
fs = E.figuras(f'{R}piel/{n}.png'); print('figuras', len(fs), [f.size for f in fs])
o = Image.open(f'{R}ref_limpia/{q}_cuerpo.png').convert('RGB'); o = o.resize((round(o.width * 1254 / o.height), 1254))
W = Image.new('RGB', (o.width + 1254, 1254)); W.paste(o, (0, 0)); W.paste(Image.open(f'{R}piel/{n}.png').convert('RGB').resize((1254, 1254)), (o.width, 0)); W.save(f'{R}piel/{n}_compara.png')
