"""Corta las láminas de monedas y billetes y las deja como sprites del juego (con su .meta). No redibuja nada.
Uso: empaqueta_dinero.py LAMINA_MONEDAS|- LAMINA_BILLETES|- SALIDA"""
import sys, os, re, uuid
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
import _nd as nd
from empaqueta_pelea import quitar_fondo
MON = [('moneda_10', 76), ('moneda_100', 88), ('moneda_500', 96), ('monedas_pila', 128), ('monedas_punado', 128), ('monedas_bolsa', 128)]
BIL = [('billete_1000', 160), ('billete_5000', 160), ('billete_10000', 160), ('billete_20000', 160), ('billetes_fajo', 160), ('billetes_abanico', 160)]
META = open('Assets/_Projet/Resources/UI/Icons/ui_icon_coin_3d.png.meta', encoding='utf-8').read()

def cortar(ruta, piezas, salida):
    a = quitar_fondo(Image.open(ruta)); h, w = a.shape[:2]
    for i, (nombre, lado) in enumerate(piezas):
        f, c = divmod(i, 2); r = a[f * h // 3:(f + 1) * h // 3, c * w // 2:(c + 1) * w // 2].copy()
        et, n = nd.label(r[..., 3] > 0, np.ones((3, 3))); tam = nd.sum(r[..., 3] > 0, et, range(1, n + 1))
        r[~np.isin(et, [k + 1 for k in range(n) if tam[k] > max(tam) * .02])] = 0
        im = Image.fromarray(r); caja = im.getbbox(); borde = caja[0] < 2 or caja[1] < 2 or caja[2] > w // 2 - 2 or caja[3] > h // 3 - 2
        im = im.crop(caja); k = lado / max(im.size); tam2 = (round(im.width * k), round(im.height * k))
        p = np.array(im).astype(float); al = p[..., 3:] / 255; p[..., :3] *= al                       # achica sin ensuciar el borde
        p = np.dstack([np.array(Image.fromarray(p[..., q].astype('float32')).resize(tam2, 4)) for q in range(4)])
        q = p[..., 3:] / 255; p[..., :3] = np.where(q > 0, p[..., :3] / np.maximum(q, 1e-3), 0); p[..., 3] = np.where(p[..., 3] > 127, 255, 0)
        s = np.pad(p[..., 3] > 0, 1); orilla = s[1:-1, 1:-1] & ~(s[:-2, 1:-1] & s[2:, 1:-1] & s[1:-1, :-2] & s[1:-1, 2:])
        p[orilla, :3] = p[orilla, :3].mean(axis=1, keepdims=True) * .30 + np.array([44, 26, 18]) * .70     # contorno parejo, sin restos del fondo
        ruta2 = f'{salida}/{nombre}.png'; Image.fromarray(p.clip(0, 255).astype('uint8')).save(ruta2)
        if not os.path.exists(ruta2 + '.meta'):
            m = re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, META, count=1); m = re.sub(r'spriteID: \w+', 'spriteID: ' + uuid.uuid4().hex, m)
            open(ruta2 + '.meta', 'w', encoding='utf-8', newline='\n').write(m)
        print(nombre, tam2, 'TOCA EL BORDE DE SU CELDA' if borde else 'ok')

if __name__ == '__main__':
    os.makedirs(sys.argv[3], exist_ok=True)
    for ruta, piezas in ((sys.argv[1], MON), (sys.argv[2], BIL)):
        if ruta != '-': cortar(ruta, piezas, sys.argv[3])
