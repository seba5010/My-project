# Deja quietas las animaciones Idle_* que dan pasos: usa el cuadro parado y conserva los parpadeos.
import re,os,glob,sys,json,shutil,numpy as np
from PIL import Image,ImageDraw
R='Assets/_Projet/'; BK='D:/tmp_render_vdc/anim_antes310/'; APLICA='--aplica' in sys.argv
FIJO=json.load(open('Reports/Dispatch/arte/quieto310.json')) if os.path.exists('Reports/Dispatch/arte/quieto310.json') else {}
metas={}
for m in glob.glob(R+'Generated/CharacterSprites/**/*.png.meta',recursive=True)+glob.glob(R+'Art/Characters/**/*.png.meta',recursive=True):
    t=open(m,encoding='utf-8').read(); g=re.search(r'guid: (\w+)',t).group(1)
    s={}
    for b in re.split(r'\n    - serializedVersion: 2\n',t)[1:]:
        k=re.search(r'internalID: (-?\d+)',b); q=re.search(r'rect:\s*\n\s*serializedVersion: 2\s*\n\s*x: (\S+)\s*\n\s*y: (\S+)\s*\n\s*width: (\S+)\s*\n\s*height: (\S+)',b)
        if k and q: s[k.group(1)]=tuple(round(float(x)) for x in q.groups())
    for a,b in re.findall(r'213: (-?\d+)\s*\n\s*second: (\S+)',t): pass
    metas[g]=(m[:-5],s)
im={}
def cuadro(f,g):
    p,s=metas[g]
    if p not in im: im[p]=np.array(Image.open(p).convert('RGBA'))
    a=im[p]; x,y,w,h=s[f]; H=a.shape[0]; return a[H-y-h:H-y,x:x+w]
def dif(a,b,y0,y1):
    a=a[y0:y1].astype(int); b=b[y0:y1].astype(int); m=(a[...,3]>40)|(b[...,3]>40); return (np.abs(a-b).max(2)>40)[m].mean() if m.any() else 0
P=re.compile(r'\{fileID: (-?\d+), guid: (\w+), type: 3\}')
malos=[]
for f in sorted(glob.glob(R+'Art/Animations/Characters/**/Idle_*.anim',recursive=True)):
    f=f.replace('\\','/'); t=open(f,encoding='utf-8',newline='').read(); refs=P.findall(t)
    if not refs or any(g not in metas or i not in metas[g][1] for i,g in refs): 
        if refs: print('sin hoja',f)
        continue
    u=list(dict.fromkeys(refs)); q=[cuadro(*r) for r in u]; h=q[0].shape[0]; L=int(h*.72)
    if all(dif(q[0],x,L,h)<=.05 for x in q[1:]): continue
    def nota(x): # pies juntos y a la misma altura
        z=x[L:,:,3]>90; c=np.where(z.any(0))[0]; filas=np.where(z.any(1))[0]
        if not len(c): return 999
        cen=(c[0]+c[-1])/2; iz=np.where(z[:,c[0]:int(cen)].any(1))[0]; de=np.where(z[:,int(cen)+1:c[-1]+1].any(1))[0]
        return (c[-1]-c[0])+2*abs((iz[-1] if len(iz) else 0)-(de[-1] if len(de) else 0))
    k='/'.join(f.split('/')[-3:])[:-5]; n=[nota(x) for x in q]; s=FIJO.get(k,int(np.argmin(n)))
    malos.append((k,f,t,u,q,s))
    if APLICA:
        b=BK+k+'.anim'
        if not os.path.exists(b): os.makedirs(os.path.dirname(b),exist_ok=True); shutil.copy2(f,b)
        ok={r:(r if i==s or (dif(q[i],q[s],L,h)<.05 and dif(q[i],q[s],0,L)<.15) else u[s]) for i,r in enumerate(u)}
        open(f,'w',encoding='utf-8',newline='').write(P.sub(lambda m:'{fileID: %s, guid: %s, type: 3}'%ok[m.groups()],t))
print(len(malos),'clips con pasos','APLICADOS' if APLICA else '')
C=6; W=300; V=Image.new('RGB',(C*W,(len(malos)+C-1)//C*84),(70,80,90)); d=ImageDraw.Draw(V)
for i,(k,f,t,u,q,s) in enumerate(malos):
    x=i%C*W; y=i//C*84; d.text((x+2,y),k,fill='white')
    for j,z in enumerate(q[:4]):
        I=Image.fromarray(z); I=I.resize((I.width*72//I.height,72),0).crop((8,0,64,72)); V.paste(I,(x+4+j*60,y+12),I)
        if j==s: d.rectangle((x+4+j*60,y+12,x+60+j*60,y+82),outline=(255,220,0))
V.save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/quieto.png'); print(V.size)
