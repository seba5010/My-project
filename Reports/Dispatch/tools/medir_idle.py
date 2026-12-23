"""Mide cuánto 'se mueve' cada clip Idle_* (4 frames) de cada personaje y atuendo.
Resuelve los sprites del .anim vía el .meta de la hoja, y calcula: desplazamiento máx del centroide (px),
variación de bbox (px) y % de píxeles que cambian entre frames. Salida CSV + ranking."""
import re, sys, csv
from pathlib import Path
from PIL import Image
import numpy as np
ROOT = Path(__file__).resolve().parents[3]
A = ROOT / "Assets/_Projet/Art/Animations/Characters"
guid_path = {}
def path_of(guid):
    if not guid_path:
        for m in (ROOT / "Assets/_Projet").rglob("*.png.meta"):
            g = re.search(r"^guid: (\w+)", m.read_text(errors="ignore"), re.M)
            if g: guid_path[g.group(1)] = m
    return guid_path.get(guid)
meta_cache = {}
def rects(meta):
    if meta in meta_cache: return meta_cache[meta]
    t = meta.read_text(errors="ignore"); d = {}
    ids = dict(re.findall(r"- first:\s*\n\s*213: (-?\d+)\s*\n\s*second: (\S+)", t))
    for blk in re.split(r"\n    - serializedVersion: 2\n", t):
        n = re.search(r"name: (\S+)", blk); r = re.search(r"rect:\s*\n\s*serializedVersion: 2\s*\n\s*x: ([\d.]+)\s*\n\s*y: ([\d.]+)\s*\n\s*width: ([\d.]+)\s*\n\s*height: ([\d.]+)", blk)
        i = re.search(r"internalID: (-?\d+)", blk)
        pv = re.search(r"pivot: \{x: ([\d.]+), y: ([\d.]+)\}", blk)
        if n and r and i: d[i.group(1)] = tuple(int(float(v)) for v in r.groups()) + ((float(pv.group(1)), float(pv.group(2))) if pv else (0.5, 0.0),)
    for k, v in ids.items():
        pass
    meta_cache[meta] = d; return d
out = []
for anim in sorted(A.glob("*/*/Idle_*.anim")):
    t = anim.read_text(errors="ignore")
    refs = re.findall(r"value: \{fileID: (-?\d+), guid: (\w+), type: 3\}", t)
    frames = []
    for fid, g in refs:
        m = path_of(g)
        if not m: continue
        r = rects(m).get(fid)
        if not r: continue
        img = Image.open(str(m)[:-5]).convert("RGBA"); H = img.height
        x, y, w, h, (px, py) = r
        a = np.array(img.crop((x, H - y - h, x + w, H - y)))[:, :, 3] > 100
        can = np.zeros((260, 260), bool)  # lienzo anclado al pivote (pivote en (130, 200))
        ox = 130 - int(round(px * w)); oy = 200 - h + int(round(py * h))
        can[oy:oy + h, ox:ox + w] = a
        frames.append(can)
    if len(frames) < 2: continue
    cs, bb = [], []
    for f in frames:
        ys, xs = np.nonzero(f)
        cs.append((xs.mean(), ys.mean())); bb.append((xs.min(), ys.min(), xs.max(), ys.max()))
    cs = np.array(cs); bb = np.array(bb)
    cen = float(np.hypot(*(cs.max(0) - cs.min(0))))
    box = int((bb.max(0) - bb.min(0)).max())
    chg = max(float((frames[0] ^ f).sum()) / max(frames[0].sum(), 1) * 100 for f in frames[1:])
    out.append((anim.parts[-3], anim.parts[-2], anim.stem, len(frames), round(cen, 2), box, round(chg, 1)))
w = csv.writer(open(sys.argv[1], "w", newline="", encoding="utf-8"))
w.writerow(["personaje", "atuendo", "clip", "frames", "centroide_px", "bbox_px", "cambio_pct"]); w.writerows(out)
for o in sorted(out, key=lambda o: -o[6])[:25]: print(o)
print("seba:", [o for o in out if o[0] == "seba" and o[1] == "Normal"])
print("belial:", [o for o in out if o[0] == "belial" and o[1] == "Normal"])
