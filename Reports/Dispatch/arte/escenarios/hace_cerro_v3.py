# Capas del cerro para animarlo: frente con cielo transparente (noche y dia), cielos, luna por ronda, sol, nubes, estrellas y condor.
# Parte del mismo dibujo del cerro v2. No modifica los archivos anteriores.
from pathlib import Path
from PIL import Image,ImageDraw
import random,math,colorsys
A=Path(__file__).resolve().parent; V=A/'cerro_v3'; RAIZ=A.parents[3]
N=Image.Resampling.NEAREST
s=(A/'arma_cerro.py').read_text(encoding='utf-8')
s=s.replace("D=Path(__file__).resolve().parent","D=Path(r'%s')"%V).replace("D.parents[3]/'Assets","Path(r'%s')/'Assets"%RAIZ)
s=s.replace("with path.open('xb') as f:img.save(f,'PNG')","img.save(path,'PNG')").replace("raise FileExistsError(path)","pass")
v2=(A/'hace_cerro_v2.py').read_text(encoding='utf-8')
fn=v2[v2.index('def torre('):v2.index("s=s.replace(\"save(im,F/'01_valle.png')\"")]
esp={'Image':Image,'RAIZ':RAIZ}; exec(fn,esp)
s=s.replace("save(im,F/'01_valle.png')","torre(im,glow,dot)\nsave(im,F/'01_valle.png')")
# La camara de la pelea tapa lo alto del dibujo: los cerros bajan y el cielo queda libre bajo las barras de vida.
import re
BAJA=8                                             # todo el cuadro baja 8 al final
def y2(v): return round(int(v)*.72+35)
i=s.index("ridge([(0,64)"); j=s.index("# parcelas y cauce seco"); cerros=s[i:j]
cerros=re.sub(r"\((\d+),(\d+)\)",lambda m:"(%s,%d)"%(m[1],y2(m[2])),cerros)
for v_ in ('95','96','99'): cerros=cerros.replace("],%s,'"%v_,"],%d,'"%(y2(v_)+2))
s=s[:i]+"b('ff00ff',0,0,533,253)\n"+cerros+s[j:]
def cambia(viejo,nv):
    global s
    assert viejo in s,viejo; s=s.replace(viejo,nv)
cambia("im.paste(im.crop((0,52,534,100)).resize((534,40),Image.Resampling.NEAREST),(0,52))","pass")
cambia("b('46465b',0,92,533,153)","b('46465b',0,104,533,153)")
cambia("for y in (91,95,99,103):","for y in (103,107,111,115):")
cambia("y=98+round(2*m.sin","y=110+round(2*m.sin")
cambia("for row in range(9):","for row in range(3,9):")
cambia("R(0,533),R(106,128)\n    glow","R(0,533),R(119,131)\n    glow")
cambia("glow(314,70,120,23,'ffb77d',.14)","pass")
cambia("glow(x,y,5,5,'ff4341',.7)","pass")
cambia("glow(214,104,24,29,'ffd17c',.38)","glow(214,112,24,20,'ffd17c',.38)")
s=s.replace("torre(im,glow,dot)","torre(im,lambda *q:None,dot)")
g={'__name__':'x','__file__':str(A/'arma_cerro.py'),'torre':esp['torre'],'ALT':[999]*534}
exec(compile(s,'cerro_v3','exec'),g)
im=g['im'].convert('RGB'); ALT=g['ALT']; mix=g['mix']
W,H=534,254
# --- mascara de cielo: sobre los cordones, menos la virgen y las antenas
im0=im
def mascara(i_): return Image.frombytes('L',i_.size,bytes(0 if (q[0]>q[1]*3+60 and q[2]>q[1]*3+60 and abs(q[0]-q[2])<40) else 255 for q in i_.getdata()))
def frente(img,orig):
    o=img.convert('RGBA'); o.putalpha(mascara(orig)); f_=Image.new('RGBA',(W,H),(0,0,0,0)); f_.paste(o,(0,BAJA)); return f_
def grande(o): return o.resize((W*3,H*3),N).crop((1,2,1601,762))
def hexa(h): return tuple(int(h[i:i+2],16) for i in (0,2,4))
def degr(stops,n):
    out=[]
    for (a,p),(z,q) in zip(stops,stops[1:]):
        for j in range(a,z): out.append(hexa(mix(p,q,(j-a)/(z-a))))
    return out[:n]
BY=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]
def fondo(stops,paso=5):
    col=degr(stops,H); o=Image.new('RGB',(W,H)); p=o.load()
    for y in range(H):
        for x in range(W):
            k=min(H-1,max(0,(y//paso)*paso+(paso if (y%paso)/paso*16>BY[y%4][x%4] else 0)))
            p[x,y]=col[min(k,len(col)-1)]
    return o
NOCHE=[(0,'0d1533'),(40,'141f47'),(66,'2b3673'),(84,'5a4f92'),(98,'a56c9d'),(114,'ee9f8c'),(254,'f0a48c')]
DIA=[(0,'2f79c4'),(45,'3f8fd4'),(72,'72bceb'),(92,'b0def2'),(112,'eef3dc'),(254,'eef3dc')]
cn=fondo(NOCHE); cd=fondo(DIA)
# --- frente de dia: el mismo dibujo con colores de sol (mismas formas, misma semilla), sin luces de noche ni sombra en los bordes
sd=s
for viejo,nv in [("'ac6583 b56d89 c57a89 d98489 ec9289 fbb08a'","'8d93a3 9aa0aa aba9a6 bdb3a2 cfc1a4 e2d3b0'"),
                 ("'694973 80527b 945778 b6657c d77c81 f79d85'","'736a66 877a6e 9b8a74 b59f7e cdb58c e4cd9e'"),
                 ("'493d63 58466d 684d72 805475 9b5b76 b66b78'","'56564e 676553 7a735a 918463 aa986e c2ad7c'")]:
    assert viejo in sd; sd=sd.replace(viejo,nv)
for viejo,nv in [("glow(x,y,4,3,'ff8626',.54);dot('ffdb77',x,y)","dot('f3e3c4',x,y)"),
                
                 ("glow(x,y-5,9,10,'ffab37',.84)","glow(x,y-5,5,6,'ffd37a',.35)"),
                 ("k=.32*(abs(x-267)/267)**3+.25*max(0,(y-170)/84)+","k=.05*(abs(x-267)/267)**3+.05*max(0,(y-170)/84)+")]:
    assert viejo in sd,viejo; sd=sd.replace(viejo,nv)
sd=sd.replace("torre(im,glow,dot)","torre(im,lambda *q:None,dot)")
VD=V/'dia'; VD.mkdir(exist_ok=True); sd=sd.replace("D=Path(r'%s')"%V,"D=Path(r'%s')"%VD)
gd={'__name__':'x','__file__':str(A/'arma_cerro.py'),'torre':esp['torre'],'ALT':[999]*534}
exec(compile(sd,'cerro_dia','exec'),gd)
def dia(img):
    o=img.convert('RGB').copy(); p=o.load()
    for y in range(H):
        for x in range(W):
            r,gr,b=p[x,y]
            m=1.0 if y<103 else 1.14
            if y>=103 and b>gr and b>r*.8 and max(r,gr,b)<130: b=b*.82; gr=gr*1.10     # sombra violeta -> sombra neutra
            r2,g2,b2=r*m*.98,gr*m*1.05,b*m*1.02
            p[x,y]=tuple(max(0,min(255,round(v))) for v in (r2,g2,b2))
    return o
fd=dia(gd['im'])
grande(frente(im,im)).save(V/'cerro_noche_frente.png'); grande(frente(fd,gd['im'].convert('RGB'))).save(V/'cerro_dia_frente.png')
grande(cn.convert('RGBA')).convert('RGB').crop((0,0,1600,400)).save(V/'cerro_noche_cielo.png')
grande(cd.convert('RGBA')).convert('RGB').crop((0,0,1600,400)).save(V/'cerro_dia_cielo.png')
# --- lunas (4 cuadros): creciente media, llena, menguante media, roja del desempate
T=34; R0=14
lun=Image.new('RGBA',(T*4,T),(0,0,0,0))
crat=[(-5,-4,3.6),(4,-6,2.4),(5,3,4.0),(-4,6,2.6),(-9,2,1.8),(0,0,1.7),(1,10,2.0),(9,-2,1.6)]
for n in range(4):
    pal=['fffbe6','fdf0c4','ecd9a6','cdb88e','a9977e'] if n<3 else ['ffc39a','f28a62','d65a42','a93a34','74262d']
    for y in range(T):
        for x in range(T):
            u,v=x-T/2+.5,y-T/2+.5; d=math.hypot(u,v)
            if d>R0: continue
            t=0.9+d/R0*1.1+(u+v)/R0*.55
            for a,b_,q in crat:
                e=math.hypot(u-a,v-b_)
                if e<q: t+=1.25
                elif e<q+1 and u-a+v-b_>0: t-=.7
            luz=n in(1,3) or (u>=0 if n==0 else u<0)
            if n in(0,2):
                borde=abs(u)<1.2
                if luz and borde: t+=1.3
            k=max(0,min(4,int(t+(BY[y%4][x%4]-7.5)/18)))
            if luz: lun.putpixel((n*T+x,y),(*hexa(pal[k]),255))
            else: lun.putpixel((n*T+x,y),(*hexa('36407a' if d>R0-1.2 else '27326a'),255))
lun.resize((T*4*3,T*3),N).save(V/'fx_lunas.png')
# --- sol (2 cuadros de destello)
TS=46; sol=Image.new('RGBA',(TS*2,TS),(0,0,0,0))
for n in range(2):
    for y in range(TS):
        for x in range(TS):
            u,v=x-TS/2+.5,y-TS/2+.5; d=math.hypot(u,v); ang=math.atan2(v,u)
            if d<11:
                sol.putpixel((n*TS+x,y),(*hexa('fffdf0' if d<7 else 'fff3b8' if d<9.6 else 'ffdf7e'),255))
            else:
                rayo=math.cos(ang*8+(math.pi if n else 0)); lim=15+3.5*rayo
                if d<lim: sol.putpixel((n*TS+x,y),(*hexa('ffe9a0'),170 if d<13 else 105))
                elif d<22 and BY[y%4][x%4]<9*(1-(d-14)/8): sol.putpixel((n*TS+x,y),(*hexa('fff2c4'),60))
sol.resize((TS*2*3,TS*3),N).save(V/'fx_sol.png')
# --- nubes: 3 dibujos para el dia y 3 delgadas de noche
random.seed(21)
def nube(w,h,pal):
    o=Image.new('RGBA',(w,h),(0,0,0,0)); base=h-4; bolas=[]
    n=max(4,w//11)
    for i in range(n):
        f=(i+.5)/n; q=(math.sin(f*math.pi)**.7)*(h*.40)+random.uniform(-1.5,2)
        bolas.append((f*(w-16)+8,base-q*.75,max(4,q)))
    for y in range(h):
        for x in range(w):
            dentro=[(q-math.hypot(x-a,(y-b)*1.08),(x-a)/q,(y-b)/q) for a,b,q in bolas if math.hypot(x-a,(y-b)*1.08)<q]
            if y>base or (not dentro and not(base-3<=y<=base and 6+random.random()*2<x<w-6)): continue
            _,u,v=max(dentro) if dentro else (0,0,.8)
            t=1.5+(u*.55+v*1.5)+(y-(base-h*.45))/h*2.2+(BY[y%4][x%4]-7.5)/14
            o.putpixel((x,y),(*hexa(pal[max(0,min(4,int(t)))]),255))
    return o
def hoja(meds,pal,nom,alfa=1):
    AN=110; AL=40; h=Image.new('RGBA',(AN*3,AL),(0,0,0,0))
    for i,(w,a) in enumerate(meds):
        q=nube(w,a,pal)
        if alfa<1: q.putalpha(q.getchannel('A').point(lambda v:int(v*alfa)))
        h.alpha_composite(q,(i*AN+(AN-w)//2,AL-a))
    h.resize((AN*9,AL*3),N).save(V/nom); return h
nd=hoja([(100,36),(72,27),(52,18)],['ffffff','f7fbff','dfeef8','bcd6ea','9dbfdc'],'fx_nubes_dia.png')
nn=hoja([(104,15),(80,12),(58,10)],['c79ac0','a57fb4','8068a4','5f5690','4b4a80'],'fx_nubes_noche.png',.8)
# --- estrellas titilando (4 cuadros) y estrella fugaz (6 cuadros)
e=Image.new('RGBA',(9*4,9),(0,0,0,0))
for n,k in enumerate([1,2,3,2]):
    cx=n*9+4; e.putpixel((cx,4),(255,252,224,255))
    for q in range(1,k+1):
        a=[255,190,120][q-1]
        for dx,dy in((q,0),(-q,0),(0,q),(0,-q)): e.putpixel((cx+dx,4+dy),(222,216,255,a if k>1 else 90))
e.resize((36*3,27),N).save(V/'fx_estrella.png')
FW,FH=64,30; f=Image.new('RGBA',(FW*6,FH),(0,0,0,0))
for n in range(6):
    largo=[12,26,40,44,30,14][n]; cab=[14,26,40,52,58,61][n]; br=[.7,1,1,1,.7,.35][n]
    for i in range(largo):
        x=cab-i; y=round(x*.42)+1
        if x<0 or y>=FH: continue
        t=1-i/largo; col=(255,255,240) if i<4 else (200,224,255) if i<largo*.5 else (150,160,230)
        f.putpixel((n*FW+x,y),(*col,int(255*t*br)))
        if i<largo*.35 and y+1<FH: f.putpixel((n*FW+x,y+1),(*col,int(130*t*br)))
    if n<5:
        y=round(cab*.42)+1
        for dx,dy in((1,0),(0,-1),(0,1),(-1,-1)):
            if 0<=y+dy<FH and cab+dx<FW: f.putpixel((n*FW+cab+dx,y+dy),(255,250,214,int(200*br)))
f.resize((FW*18,FH*3),N).save(V/'fx_fugaz.png')
# --- condor planeando (4 cuadros)
CW,CH=36,16; k=Image.new('RGBA',(CW*4,CH),(0,0,0,0)); dk=ImageDraw.Draw(k)
for n,al in enumerate([-2,0,2,0]):
    o=n*CW
    for lado in(-1,1):
        for i in range(1,16):
            y=8-round(al*math.sin(i/15*math.pi/2)*1.6)-(1 if i>11 else 0); g_=4 if i<6 else 3 if i<12 else 2
            dk.line((o+18+lado*i,y,o+18+lado*i,y+g_-1),(33,32,46,255))
            if 3<i<11: dk.point((o+18+lado*i,y),(214,220,230,255))
        for j in range(3): dk.point((o+18+lado*(15+j%2),8-round(al*1.6)-2+j),(33,32,46,255))
    dk.rectangle((o+16,7,o+20,13),(28,27,40,255)); dk.line((o+17,6,o+19,6),(240,240,240,255)); dk.point((o+18,5),(196,110,100,255)); dk.line((o+15,14,o+21,14),(33,32,46,255))
k.resize((CW*12,CH*3),N).save(V/'fx_condor.png')
# --- muestra
def pega(b,hoja,i,an,x,y):
    q=Image.open(V/hoja).convert('RGBA'); q=q.crop((i*an,0,(i+1)*an,q.height)); b.alpha_composite(q,(int(x-an/2),int(y-q.height/2)))
cuad=[]
random.seed(5)
est=[(random.randint(10,1590),random.randint(6,235),random.choice([0,0,0,0,0,1,1,2])) for _ in range(110)]
LX=[830,980,1130,980]
for r_ in range(4):
    b=Image.new('RGBA',(1600,760)); b.paste(Image.open(V/'cerro_noche_cielo.png'),(0,0))
    for x,y,n in [q for q in est if math.hypot(q[0]-LX[r_],q[1]-212)>66]: pega(b,'fx_estrella.png',n,27,x,y)
    pega(b,'fx_nubes_noche.png',0,330,330,205); pega(b,'fx_nubes_noche.png',1,330,1390,175)
    pega(b,'fx_lunas.png',r_,102,LX[r_],212); pega(b,'fx_fugaz.png',2+r_%2,192,[430,560,1380,1330][r_],160)
    b.alpha_composite(Image.open(V/'cerro_noche_frente.png')); cuad.append(b)
for r_,(x,y) in enumerate([(300,215),(860,180),(1330,215)]):
    b=Image.new('RGBA',(1600,760)); b.paste(Image.open(V/'cerro_dia_cielo.png'),(0,0))
    pega(b,'fx_sol.png',0,138,x,y)
    pega(b,'fx_nubes_dia.png',0,330,(180+r_*420)%1600,190); pega(b,'fx_nubes_dia.png',1,330,(1150+r_*300)%1600,165); pega(b,'fx_nubes_dia.png',2,330,(760+r_*300)%1600,225)
    pega(b,'fx_condor.png',r_,108,1100-r_*250,185)
    b.alpha_composite(Image.open(V/'cerro_dia_frente.png')); cuad.append(b)
m=Image.new('RGB',(1600,760*4+0),(20,20,26))
for i,b in enumerate(cuad): m.paste(b.convert('RGB').resize((800,380),Image.Resampling.LANCZOS),((i%2)*800,(i//2)*380))
m.crop((0,0,1600,1520)).save(V/'muestra.png'); cuad[1].convert('RGB').save(V/'muestra_noche.png'); cuad[4].convert('RGB').save(V/'muestra_dia.png')

from PIL import ImageEnhance
def camara(b,z,fuera=0):                              # 1920x1080 de la interfaz -> pixeles del dibujo
    an,al=960/z,540/z; cx=800-fuera; arriba=(720-(540-230*(z-1))/z)/2
    return b.convert('RGB').crop((int(cx-an/2),int(arriba),int(cx+an/2),int(arriba+al))).resize((960,540),N)
h=Image.new('RGB',(1920,1080))
for i,(q,z,f_) in enumerate([(cuad[0],1.0,0),(cuad[1],1.1,-60),(cuad[2],1.05,-120),(cuad[4],1.0,0)]): h.paste(camara(q,z,f_),((i%2)*960,(i//2)*540))
h.save(V/'muestra_camara.png')
