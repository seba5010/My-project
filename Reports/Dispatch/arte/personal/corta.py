"""Corta la lámina de Codex (5 personas x 4 gestos, fondo magenta) en tiras 512x128. Uso: corta.py banqueros|atencion|comedor [--instala]"""
import sys,os,shutil,re,uuid
from PIL import Image
import numpy as np
from collections import deque
D='Reports/Dispatch/arte/personal/'; P='Assets/_Projet/Resources/Interiores/Personal/'
IDS=dict(banqueros=['banquera_nelda','banquero_ivan','banquero_osvaldo','banquera_ruth','guardia_banco'],atencion=['barman','garzona','acomodador','guia_museo','recepcionista'],comedor=['garzon_joven','garzona_trenza','mesero_barba','optica_ximena','artesana'])
ALTO=118
def limpia(im):
    a=np.array(im.convert('RGBA')).astype(int); r,g,b=a[...,0],a[...,1],a[...,2]; m=(r-g>70)&(b-g>70)&(abs(r-b)<90); a[m]=0   # magenta y sus bordes
    return a.astype('uint8')
def grupos(v,minimo):                                            # tramos ocupados
    L=[];i=0
    while i<len(v):
        if v[i]:
            j=i
            while j<len(v) and v[j]: j+=1
            L.append([i,j]); i=j
        else: i+=1
    return [t for t in L if t[1]-t[0]>=minimo]
def principal(c):                                                # deja la figura grande y sus piezas cercanas, quita migas
    s=c[...,3]>60; h,w=s.shape; et=np.zeros((h,w),int); n=0; T=[0]
    for y,x in zip(*np.nonzero(s)):
        if et[y,x]: continue
        n+=1; q=deque([(y,x)]); et[y,x]=n; k=0
        while q:
            a,b=q.popleft(); k+=1
            for dy in(-1,0,1):
                for dx in(-1,0,1):
                    Y,X=a+dy,b+dx
                    if 0<=Y<h and 0<=X<w and s[Y,X] and not et[Y,X]: et[Y,X]=n; q.append((Y,X))
        T.append(k)
    if n: c[np.isin(et,[i for i in range(1,n+1) if T[i]<max(T)*.012])|~s]=0
    return c
def main(h,instala):
    a=limpia(Image.open(f'{D}codex/{h}.png')); H,W=a.shape[:2]; os.makedirs(D+'listo',exist_ok=True)
    F=[[None]*4 for _ in range(5)]
    for i in range(5):
        for j in range(4):
            c=principal(a[H*j//4:H*(j+1)//4,W*i//5:W*(i+1)//5].copy()); ys,xs=np.nonzero(c[...,3])
            if len(ys)<200: print('CELDA VACIA',IDS[h][i],j); continue
            toca=[n for n,v in (('izq',xs.min()==0),('der',xs.max()==c.shape[1]-1),('arriba',ys.min()==0),('abajo',ys.max()==c.shape[0]-1)) if v]
            if toca: print('OJO toca el borde',IDS[h][i],j,toca)
            F[i][j]=Image.fromarray(c[ys.min():ys.max()+1,xs.min():xs.max()+1])
    muestra=Image.new('RGBA',(512,128*5),(90,110,130,255))
    for i,n in enumerate(IDS[h]):
        L=[f for f in F[i] if f]; e=ALTO/L[0].height; tira=Image.new('RGBA',(512,128),(0,0,0,0))
        for j in range(4):
            f=F[i][j] or L[0]; k=min(e if h!='comedor' else min(e,ALTO*1.01/f.height),124/f.height,124/f.width); f=f.resize((max(1,round(f.width*k)),max(1,round(f.height*k))),Image.LANCZOS); q=np.array(f); q[...,3]=np.where(q[...,3]>110,255,0); f=Image.fromarray(q)
            m=np.nonzero(q[int(f.height*.85):,:,3].any(0))[0]; pie=(m.min()+m.max())/2 if len(m) else f.width/2      # centrado por los pies
            x=max(0,min(128-f.width,round(64-pie))); tira.paste(f,(j*128+x,127-f.height),f)
        tira.save(f'{D}listo/{n}.png'); muestra.paste(tira,(0,i*128),tira)
        if instala:
            os.makedirs(P,exist_ok=True); shutil.copy(f'{D}listo/{n}.png',P+n+'.png')
            if not os.path.exists(P+n+'.png.meta'):
                t=open('Assets/_Projet/Resources/Interiores/banco_patito_meson.png.meta',encoding='utf-8').read(); t=re.sub(r'guid: [0-9a-f]{32}','guid: '+uuid.uuid4().hex,t,1); t=re.sub(r'spriteID: \w+','spriteID: '+uuid.uuid4().hex,t); open(P+n+'.png.meta','w',encoding='utf-8',newline='\n').write(t)
    muestra.resize((1024,1280),0).convert('RGB').save(f'Reports/QA_Capturas/personal_{h}.png'); print('listo',h)
main(sys.argv[1],'--instala' in sys.argv)
