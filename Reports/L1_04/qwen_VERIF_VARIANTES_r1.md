Entendido. Voy a proporcionar un script Python que cumple con los requisitos especificados para verificar las variantes horarias de imágenes PNG en una carpeta. El script se encargará de validar que todas las imágenes de un mismo grupo tengan las mismas dimensiones y siluetas, y reportará cualquier discrepancia encontrada.

```python
import os
import sys
from PIL import Image

def verificar_variantes(carpeta):
    if not os.path.isdir(carpeta):
        print("Error: La ruta proporcionada no es una carpeta existente.")
        sys.exit(1)

    variantes = {
        "_dawn": "_dawn",
        "_sunset": "_sunset",
        "_night_lit": "_night_lit",
        "_night_unlit": "_night_unlit",
        "_night": "_night",
        "_closed": "_closed",
        "_closed_lit": "_closed_lit"
    }

    grupos = {}
    for archivo in os.listdir(carpeta):
        if archivo.lower().endswith(".png"):
            nombre, ext = os.path.splitext(archivo)
            base, _, variante = nombre.rpartition('_')
            if variante in variantes:
                if base not in grupos:
                    grupos[base] = {'base': None, 'variantes': {}}
                grupos[base]['variantes'][variante] = os.path.join(carpeta, archivo)
            else:
                if base not in grupos:
                    grupos[base] = {'base': None, 'variantes': {}}
                grupos[base]['base'] = os.path.join(carpeta, archivo)

    fallas = []
    ignorados = 0
    total_variantes = 0

    for base, datos in grupos.items():
        if datos['base'] is None:
            fallas.append(f"Falta la base para el grupo: {base}")
            ignorados += 1
            continue

        base_img = None
        try:
            base_img = Image.open(datos['base']).convert("RGBA")
        except Exception as e:
            fallas.append(f"Error al abrir la base {base}: {e}")
            continue

        base_width, base_height = base_img.size

        for variante, archivo in datos['variantes'].items():
            variante_img = None
            try:
                variante_img = Image.open(archivo).convert("RGBA")
            except Exception as e:
                fallas.append(f"Error al abrir la variante {variante} de {base}: {e}")
                continue

            variante_width, variante_height = variante_img.size

            total_variantes += 1

            if base_width != variante_width or base_height != variante_height:
                fallas.append(f"Tamaño distinto para {base} {variante}: {base_width}x{base_height} vs {variante_width}x{variante_height}")
                continue

            base_silueta = base_img.split()[3]
            variante_silueta = variante_img.split()[3]

            if base_silueta.size != variante_silueta.size:
                fallas.append(f"Tamaño de silueta distinto para {base} {variante}: {base_silueta.size} vs {variante_silueta.size}")
                continue

            diff = 0
            for px1, px2 in zip(base_silueta.getdata(), variante_silueta.getdata()):
                if px1 != px2:
                    diff += 1

            if diff > 0:
                fallas.append(f"Silueta distinta para {base} {variante}: {diff} píxeles distintos")

    print("BASE                               VARIANTE       TAM BASE  TAM VAR   RESULTADO")
    for falla in fallas:
        print(falla)

    print(f"Total de variantes verificadas: {total_variantes}")
    print(f"Total de fallas: {len(fallas)}")
    print(f"Grupos ignorados: {ignorados}")
    if len(fallas) > 0:
        print("RESULTADO: FALLA")
        sys.exit(1)
    else:
        print("RESULTADO: OK")
        sys.exit(0)

if __name__ == "__main__":
    if len(sys.argv) != 2:
        print("Uso: python verificar_variantes.py <carpeta>")
        sys.exit(1)
    verificar_variantes(sys.argv[1])
```

Este script cumple con los requisitos especificados, validando las dimensiones y siluetas de las imágenes PNG en una carpeta, y reportando cualquier discrepancia encontrada.

---
qwen2.5-coder:14b · 421 s · prompt 2267 tokens · salida 990 tokens