# Tapa los pixeles sueltos transparentes que quedaron dentro de los troncos de los arboles de la plaza (y de sus variantes de hora).
import glob
from PIL import Image
n=0
for f in sorted(glob.glob('Assets/_Projet/Art/Environment/PlazaNueva/plaza_*.png')+glob.glob('Assets/_Projet/Resources/**/plaza_*.png',recursive=True)):
    if not any(k in f for k in('pimiento','jacaranda','frondoso','florido','palmera')): continue
    im=Image.open(f).convert('RGBA'); p=im.load(); W,H=im.size; T=0
    base=Image.open(f.split('_night')[0].split('_dawn')[0].split('_sunset')[0].replace('.png','')+'.png').convert('RGBA').load()
    for _ in range(3):
        L=[]
        for y in range(1,H-1):
            for x in range(1,W-1):
                if p[x,y][3]>=200: continue
                v=[(x-1,y),(x+1,y),(x,y-1),(x,y+1)]; o=[q for q in v if p[q][3]>=250]
                caf=[q for q in o if base[q][3]>=250 and base[q][0]>base[q][1]+6 and base[q][1]>base[q][2] and base[q][0]<215]
                if len(o)>=3 and len(caf)>=3: L.append((x,y,tuple(round(sum(p[q][i] for q in caf)/len(caf)) for i in range(3))+(255,)))
        for x,y,c in L: p[x,y]=c
        T+=len(L)
    if T: im.save(f); n+=1; print(f.split('/')[-1],T,end=' | ')
print('\narreglados',n)
