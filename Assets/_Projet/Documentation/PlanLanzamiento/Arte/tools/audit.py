"""Python 3.10+, Pillow y numpy. Ejecutar con python -B audit.py."""
import csv
import re
from collections import defaultdict, Counter
from pathlib import Path
from PIL import Image, ImageDraw, ImageOps
import numpy as np

OUT = Path(__file__).resolve().parents[1]
ROOT = OUT.parents[2]
QA = OUT / 'qa_strips'
refs = set()
for folder in ('Characters', 'CharacterExtendedAnimations'):
    for asset in (ROOT/'Resources'/folder).glob('*.asset'):
        refs.update(re.findall(r'(?m)^\s*- \{fileID: (-?\d+), guid: (\w+)', asset.read_text('utf8')))

def field(s, key):
    return re.search(r'(?m)^ *'+key+r': *(.*)$', s)[1].strip()

def cells(meta, w, h):
    single = field(meta,'spriteMode') == '1'
    blocks = [meta] if single else re.split(r'(?m)^ +- serializedVersion: \d+\n +name:',meta.split('    sprites:')[1])[1:]
    assert blocks and (single or len(blocks)==meta.count('rect:'))
    for b in blocks:
        raw = field(b,'spritePivot' if single else 'pivot')
        xy = tuple(map(float,re.findall(r'[xy]: ([^,}]+)',raw)))
        align = int(field(b,'alignment'))
        pivot = [(.5,.5),(0,1),(.5,1),(1,1),(0,.5),(1,.5),(0,0),(.5,0),(1,0),xy][align]
        if single:
            yield 'single','21300000',(0,0,w,h),align,xy,pivot
        else:
            rect = tuple(float(field(b,k)) for k in ('x','y','width','height'))
            yield b.splitlines()[0].strip(),field(b,'internalID'),rect,align,xy,pivot

def measure(im):
    a = np.asarray(im)
    alpha = a[:,:,3]
    mask = alpha>0
    core = alpha>=128
    padded = np.pad(mask,1)
    interior = np.logical_and.reduce([padded[y:y+im.height,x:x+im.width] for y in range(3) for x in range(3)])
    semi = 100*np.count_nonzero(interior & (alpha<255))/max(1,interior.sum())
    weak = round(100*np.count_nonzero(interior & (alpha<230))/max(1,interior.sum()),3)
    halo = np.count_nonzero(mask & ~interior & ~core & (a[:,:,:3].min(2)>=230))
    edges = [alpha[0],alpha[-1],alpha[:,0],alpha[:,-1]]
    touch = ''.join(k for k,v in zip('TBLR',edges) if v.any())
    solid = max(np.count_nonzero(v>=128) for v in edges)
    rows = np.flatnonzero(core.any(1))
    return im.getchannel('A').getbbox(),touch,solid,round(semi,3),weak,halo,int(rows[-1]) if rows.size else None

data = []
for base in ('Generated/CharacterSprites','Art/Characters'):
    for path in sorted((ROOT/base).rglob('*.png')):
        parts = path.relative_to(ROOT/base).parts
        gen = base.startswith('G')
        kind = 'G' if gen else parts[0]
        who = parts[0] if gen else parts[1] if kind=='Friends' else path.stem.removeprefix('npc_').removeprefix('portrait_')
        who = who.lower().replace(' ','_')
        meta = Path(str(path)+'.meta').read_text('utf8')
        guid = field(meta,'guid')
        ppu = float(field(meta,'spritePixelsToUnits'))
        im = Image.open(path).convert('RGBA')
        if field(meta,'spriteMode')=='2' and 'rect:' not in meta:
            print('Sin rects',path)
            continue
        prev = None
        for i,(name,fid,rect,align,raw,pivot) in enumerate(cells(meta,*im.size)):
            x,y,w,h = map(round,rect)
            box = x,im.height-y-h,x+w,im.height-y
            bad = x<0 or y<0 or x+w>im.width or y+h>im.height
            crop = im.crop(box)
            bb,touch,solid,semi,weak,halo,last = measure(crop)
            foot = lambda row: round(h-1-row-h*pivot[1],3) if row is not None else None
            gap = foot(bb[3]-1 if bb else None)
            support = foot(last)
            delta = round(support-prev,3) if support is not None and prev is not None else None
            prev = support
            linked = (fid,guid) in refs
            group = 'R' if linked else 'G' if gen else 'F' if kind=='Friends' and name!='single' else 'S' if kind!='Plantilla' else 'T'
            flags = {}
            if group not in ('T','S'):
                if bad or not bb or touch:
                    flags['019'] = 0 if linked and (bad or not bb) else 1 if linked and solid>=3 else 2
                if weak>=10:
                    flags['024'] = 1 if linked and weak>=20 else 2
                if halo>=3:
                    flags['025'] = 1 if linked and halo>=12 else 2
                if group!='S' and support is not None and (abs(support)>2 or abs(delta or 0)>2):
                    flags['027'] = 1 if linked and 'Extended' not in parts and abs(support-6)>2 and i<32 else 2
            data.append(dict(personaje=who,grupo=group,hoja=path.relative_to(ROOT).as_posix(),frame=i,nombre=name,
                id=fid,ppu=ppu,rect=rect,alignment=align,pivot_meta=raw,pivot=pivot,box_png=box,fuera=bad,bbox=bb,
                borde=touch,max_borde_solido=solid,semi_pct=semi,debil_pct=weak,halo_px=halo,ultima_y=bb[3]-1 if bb else None,
                distancia=gap,apoyo=support,delta=delta,alertas=flags))
print(len(data),Counter(r['grupo'] for r in data))
for g in 'RGFST':
    rows=[r for r in data if r['grupo']==g]
    print(g,Counter(k for r in rows for k in r['alertas']),Counter(r['apoyo'] for r in rows).most_common(6))

with (OUT/'frames.csv').open('w',encoding='utf8',newline='') as f:
    writer = csv.DictWriter(f,fieldnames=data[0])
    writer.writeheader()
    writer.writerows(data)

