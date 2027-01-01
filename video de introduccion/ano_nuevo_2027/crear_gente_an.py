# Prepara los 42 chibis y 34 humanizados para Año Nuevo 2027 SIN gorros navideños ni margen superior extra.
# Solo lee de Assets/_Projet/, video de introduccion/intro_personajes/ y video de introduccion/navidad/fuentes/.
# No modifica ningún archivo original. No incluye a yisus (BLOQUEADO.txt).
import json
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.abspath(__file__))
VIDEO_DIR = os.path.dirname(ROOT)
NAV = os.path.join(VIDEO_DIR, "navidad")
CAST = os.path.join(VIDEO_DIR, "intro_personajes", "assets", "cast")
CHEER = os.path.join(VIDEO_DIR, "intro_personajes", "assets", "chibi")
GEN = os.path.join(VIDEO_DIR, "..", "Assets", "_Projet", "Generated", "CharacterSprites")
MANOS = os.path.join(NAV, "fuentes", "manos")
COMERCIANTES = os.path.join(NAV, "fuentes", "comerciantes")

HUM = (
    "alex amaro andrea andres_arica bastian belial benja_bacaba camilo carlos conny dafne dana "
    "diego_serena diego_vallenar duvan erin jorge juan mario maty_hermano mauricio millaray nico "
    "rafa seba sebas tori zack"
).split()
NUEVOS = "gabriel jerry luis_oscar reinaldo luis nikol".split()
SOLO_CHIBI = (
    "amelia bruno elena gabriel jerry lucas luis luis_oscar marina nikol reinaldo sofia tomas valentin"
).split()

# Cabeza (no usada para gorro, solo referencia de recorte consistente para NUEVOS si hiciera falta)
CABEZA_N = {
    "gabriel": (384, 32, 142),
    "jerry": (384, 26, 118),
    "luis_oscar": (364, 24, 104),
    "reinaldo": (306, 106, 128),
    "luis": (384, 24, 130),
    "nikol": (306, 24, 150),
}

MARGEN_H = 0
MARGEN_C = 0


def sin_puntos_blancos(im):
    """Quita los puntitos claros que quedaron en el contorno de Seba (solo en la copia)."""
    a = np.array(im)
    al = Image.fromarray(np.where(a[..., 3] > 128, 255, 0).astype(np.uint8))
    dentro = np.array(al.filter(ImageFilter.MinFilter(13))) > 0
    claro = (a[..., :3].min(-1) > 150) & (a[..., 3] > 0) & ~dentro
    claro[800:] = False
    claro[80:340, 165:385] = False
    a[claro, :3] = (24, 18, 22)
    a[(a[..., 3] <= 128)] = 0
    m = Image.new("L", (im.width + 2, im.height + 2), 0)
    m.paste(Image.fromarray(a[..., 3]).point(lambda v: 255 if v > 128 else 0), (1, 1))
    ImageDraw.floodfill(m, (0, 0), 128)
    hueco = np.array(m)[1:-1, 1:-1] == 0
    hueco[340:] = False
    a[hueco] = (244, 244, 250, 255)
    return Image.fromarray(a)


def cabeza_cx(im, alto_cabeza=110):
    """Centro horizontal de la cabeza según la silueta para posicionar al personaje."""
    al = np.array(im.getchannel("A")) > 128
    filas = np.nonzero(al.sum(1) > 3)[0]
    y0 = filas[0]
    fila = al[y0 + int(alto_cabeza * 0.5)]
    tr, ini = [], None
    for i, v in enumerate(list(fila) + [False]):
        if v and ini is None:
            ini = i
        if not v and ini is not None:
            tr.append((ini, i))
            ini = None
    top = al[y0 + int(alto_cabeza * 0.12)]
    ct = np.nonzero(top)[0].mean() if top.any() else im.width / 2
    if not tr:
        return ct
    a, b = min(tr, key=lambda q: 0 if q[0] <= ct <= q[1] else min(abs(q[0] - ct), abs(q[1] - ct)))
    return (a + b) / 2


def preparar_chibis():
    dst = os.path.join(ROOT, "assets", "chibi")
    os.makedirs(dst, exist_ok=True)
    lista = HUM + SOLO_CHIBI
    assert "yisus" not in lista
    assert len(set(lista)) == 42, f"Esperados 42 chibis, hay {len(set(lista))}"
    for c in lista:
        hoja_path = os.path.join(GEN, c, "movimientos_rnormal_reconstructed.png")
        hoja = Image.open(hoja_path).convert("RGBA")
        a = hoja.crop((0, 0, 128, 128)).resize((256, 256), Image.NEAREST)
        ext = os.path.join(GEN, c, "Extended", "movimientos_extended_reconstructed.png")
        che = os.path.join(CHEER, c + "_cheer.png")
        com = os.path.join(COMERCIANTES, c + "_b.png")
        if os.path.exists(com):
            b = Image.open(com).convert("RGBA").resize((256, 256), Image.NEAREST)
        elif os.path.exists(che):
            b = Image.open(che).convert("RGBA").resize((256, 256), Image.LANCZOS)
            if c == "seba":
                b = b.resize((128, 128), Image.LANCZOS)
                b.putalpha(b.getchannel("A").point(lambda v: 255 if v > 120 else 0))
                b = b.resize((256, 256), Image.NEAREST)
        elif os.path.exists(ext):
            b = Image.open(ext).convert("RGBA").crop((256, 512, 384, 640)).resize((256, 256), Image.NEAREST)
        else:
            b = a.copy()
        par = Image.new("RGBA", (512, 256), (0, 0, 0, 0))
        par.paste(a, (0, 0))
        par.paste(b, (256, 0))
        par.save(os.path.join(dst, f"{c}.png"))
    print(f"Chibis listos: {len(lista)} (512x256, sin gorro)")


def preparar_humanizados():
    dst = os.path.join(ROOT, "assets", "gente")
    os.makedirs(dst, exist_ok=True)
    medidas = {}
    lista = HUM + NUEVOS
    assert len(set(lista)) == 34, f"Esperados 34 humanizados, hay {len(set(lista))}"
    for c in lista:
        nuevo = c in NUEVOS
        carpeta = os.path.join(MANOS, c)
        cu = [Image.open(os.path.join(carpeta, f"s{i}.png")).convert("RGBA") for i in range(1, 6)]
        if nuevo:
            bb = [q.getbbox() for q in cu]
            ix = min(b[0] for b in bb) - 6
            mx = max(b[2] for b in bb) + 6
            alto = cu[0].height
            cu = [q.crop((ix, 0, mx, alto)) for q in cu]
            cx_ref = CABEZA_N[c][0] - ix
        else:
            cx_ref = cabeza_cx(cu[0], 110)

        cuadros = []
        orig_w = cu[0].width
        for im in cu:
            if c == "seba":
                im = sin_puntos_blancos(im)
            # Mantener el mismo desplazamiento horizontal (+40 en lienzo +160) para que la boca de Seba coincida exacto
            lienzo = Image.new("RGBA", (im.width + 160, im.height), (0, 0, 0, 0))
            lienzo.alpha_composite(im, (40, 0))
            if c != "seba":
                lienzo = lienzo.resize((int(lienzo.width * 0.50), int(lienzo.height * 0.50)), Image.LANCZOS)
            cuadros.append(lienzo)

        w0, h0 = cuadros[0].size
        tira = Image.new("RGBA", (w0 * 5, h0), (0, 0, 0, 0))
        for k, q in enumerate(cuadros):
            tira.paste(q, (k * w0, 0))
        tira.save(os.path.join(dst, f"{c}.png"))
        medidas[c] = [w0, h0, round((cx_ref + 40) * (w0 / (orig_w + 160)))]

    with open(os.path.join(ROOT, "medidas.json"), "w", encoding="utf-8") as f:
        json.dump(medidas, f, indent=2)
    print(f"Humanizados listos: {len(lista)} (sin gorro), Seba={medidas['seba']}")


if __name__ == "__main__":
    preparar_chibis()
    preparar_humanizados()
