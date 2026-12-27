"""Oscurece SOLO el pelo de una lámina de pelea ya aprobada, sin redibujar nada.
Uso: oscurece_pelo.py ENTRADA SALIDA_PNG [FACTOR]. El pelo es lo café oscuro pegado a la cabeza; la piel, los ribetes y la ropa no se tocan."""
import sys, os
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _nd as nd
a = np.array(Image.open(sys.argv[1]).convert('RGB')).astype(float); k = float(sys.argv[3]) if len(sys.argv) > 3 else .62
r, g, b = a[..., 0], a[..., 1], a[..., 2]; l = a @ [.299, .587, .114]
fondo = (r > 150) & (b > 150) & (g < 110)
cafe = ~fondo & (l < 125) & (r - b > 4) & (r - b < 52) & (r - g < 38) & (g - b > -6)
et, n = nd.label(cafe, np.ones((3, 3))); tam = nd.sum(cafe, et, range(1, n + 1))
pelo = np.isin(et, [i + 1 for i in range(n) if tam[i] > a.shape[0] * a.shape[1] * .0009])
gris = l[..., None] * k; nuevo = gris * .72 + a * k * .28            # menos café, casi negro como la ilustración
s = a.copy(); s[pelo] = nuevo[pelo]
Image.fromarray(s.clip(0, 255).astype('uint8')).save(sys.argv[2])
Image.fromarray((pelo * 255).astype('uint8')).save(sys.argv[2][:-4] + '_mascara.png')
print('manchas de pelo', sum(t > a.shape[0] * a.shape[1] * .0009 for t in tam), 'parte', round(pelo.mean(), 4))
