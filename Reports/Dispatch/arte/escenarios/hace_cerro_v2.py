# Suma la Torre Bauer (dibujo original, solo leido) al pueblo del fondo del cerro. No toca fondo_cerro.png.
from pathlib import Path
from PIL import Image
A=Path(__file__).resolve().parent; V=A/'cerro_v2'; V.mkdir(exist_ok=True)
RAIZ=A.parents[3]
s=(A/'arma_cerro.py').read_text(encoding='utf-8')
s=s.replace("D=Path(__file__).resolve().parent","D=Path(r'%s')"%V).replace("D.parents[3]/'Assets","Path(r'%s')/'Assets"%RAIZ)
s=s.replace("with path.open('xb') as f:img.save(f,'PNG')","img.save(path,'PNG')").replace("raise FileExistsError(path)","pass")
def torre(im,glow,dot):
    t=Image.open(RAIZ/'Assets/_Projet/Art/Environment/Decorations/decor_torre_bauer.png').convert('RGBA').crop((7,1,56,127))
    ALTO=54; W=round(49*ALTO/126)
    t=t.resize((W,ALTO),Image.Resampling.BOX)
    x0,y0=334-W//2,135-ALTO
    glow(334,y0+22,26,34,'ffb070',.30)
    luces=[]
    for y in range(ALTO):
        for x in range(W):
            r,g,b,a=t.getpixel((x,y))
            if a<128: continue
            claro=min(r,g,b)>135
            if claro and y>14: r,g,b=255,214,120; luces.append((x0+x,y0+y))   # ventanas y cornisas con luz tibia
            elif claro: r,g,b=255,240,200
            else:
                k=.80+.20*(1-x/W)                                               # sol a la izquierda
                r,g,b=int(r*k*1.0),int(g*k*.82+14),int(b*k*.85+26)
            im.putpixel((x0+x,y0+y),(min(255,r),min(255,g),min(255,b)))
    for x in range(W):                                                          # almenas: se pierden al achicar
        y=next((j for j in range(ALTO) if t.getpixel((x,j))[3]>=128),None)
        if y is not None and y<6 and x%2==0:
            c=im.getpixel((x0+x,y0+y))
            for k in (1,): im.putpixel((x0+x,y0+y-k),c)
    for x,y in [(334,y0+17)]: glow(x,y,8,7,'ffd890',.35)
s=s.replace("save(im,F/'01_valle.png')","torre(im,glow,dot)\nsave(im,F/'01_valle.png')")
exec(compile(s,'arma_cerro_v2','exec'),{'__name__':'x','__file__':str(A/'arma_cerro.py'),'torre':torre})
