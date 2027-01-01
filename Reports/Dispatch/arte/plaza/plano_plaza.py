# Plano dibujado de la plaza: suelo actual + piezas nuevas en su lugar. Saca la vista y plaza_piezas.json para el juego.
import json,math,random,os; from PIL import Image,ImageDraw,ImageFilter; import numpy as np
A='Assets/_Projet/Art/Environment/PlazaV2/'; D='Assets/_Projet/Resources/Decorations/'; O='Reports/Dispatch/arte/plaza/'; X0,Y0,X1,Y1=26,2,86,52; U=16; W,H=60*U,50*U; C=(56,27)
def ab(p): return Image.open(p).convert('RGBA')
def px(x,y): return (x-X0)*U,(Y1-y)*U
V=Image.new('RGBA',(W,H+96),(128,132,138,255)); OY=96
def centro(i,x,y,s=(1,1),rot=0):
    w,h=max(1,round(i.width*s[0])),max(1,round(i.height*s[1])); i=i.resize((w,h),0) if s!=(1,1) else i; i=i.rotate(rot,Image.BICUBIC,expand=True) if rot else i; a,b=px(x,y); V.alpha_composite(i,(max(0,round(a-i.width/2)),max(0,round(b-i.height/2)+OY)))
centro(ab(A+'vereda_grande.png'),*C,(60/46,50/38)); c=ab(A+'cesped_centro.png'); G=Image.new('RGBA',(58*U,48*U)); [G.paste(c,(x,y)) for x in range(0,58*U,32) for y in range(0,48*U,32)]; centro(G,*C); centro(ab(A+'diagonales_grande.png'),*C,(60/46,50/38)); centro(ab(A+'explanada_grande.png'),56,5.5)
ad=ab(A+'adoquin.png')
for rx,ry,n,t in((15,12,60,1.95),(24.5,18.5,96,2.15)):
    for i in range(n): a=i/n*2*math.pi; centro(ad,56+math.cos(a)*rx,27+math.sin(a)*ry,(t/2,t/2),math.degrees(math.atan2(math.cos(a)*ry,-math.sin(a)*rx)))
def elip(x,y,rx,ry): u,v=(x-56)/rx,(y-27)/ry; f=math.hypot(u,v); g=math.hypot(u/rx,v/ry); return abs(f-1)*f/max(1e-6,g) if f>.05 else 9
def seg(x,y,a,b): dx,dy=b[0]-a[0],b[1]-a[1]; t=max(0,min(1,((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy))); return math.hypot(x-a[0]-t*dx,y-a[1]-t*dy)
CEN=8.7                                                          # radio x de la pileta nueva
def libre(x,y,m=.3):                                              # True = pasto, fuera de senderos
    if math.hypot((x-56)/CEN,(y-27)/7.6)<1+m/8: return False
    if elip(x,y,15,12)<1+m or elip(x,y,24.5,18.5)<1.1+m: return False
    if seg(x,y,(27,3),(85,51))<1.25+m or seg(x,y,(27,51),(85,3))<1.25+m: return False
    if 51-m<=x<=61+m and 2<=y<=8.5+m: return False
    return 27.3<x<84.7 and 3.2<y<50.6
P=[]                                                             # pieza,x,y,colisionador(w,h)
SOL={'cantero':(6.4,1.6),'lavanda':(5.4,1.8),'pimiento':(1.6,.8),'jacaranda':(1.1,.6),'florido':(.8,.5),'frondoso':(1.0,.6),'palmera':(1.2,.7),'jardinera':(3.6,1.0),'busto':(2.8,.9),'banca':(3.7,.8),'farol':(.5,.4),'basurero':(1.1,.5),'mote':(5.9,1.1),'globos':(1.2,.4),'bandera':(1.0,.5)}
faltas=[]
VIS={'pimiento':(6.6,3.2),'jacaranda':(7,3),'frondoso':(5.2,2.6),'palmera':(5,2.4),'florido':(5.4,2),'mote':(6.6,2)}   # espacio de copa para no amontonar
def cabe(n,x,y):
    w,h=next((v for k,v in SOL.items() if n.startswith(k)),(0,0))
    if not all(libre(x+dx,y+dy,.12) for dx in(-w/2,0,w/2) for dy in(0,h)): return None
    vw,vh=next((v for k,v in VIS.items() if n.startswith(k)),(w+.3,h+.3))
    for m,a,b,cw,ch in P:
        mw,mh=next((v for k,v in VIS.items() if m.startswith(k)),(cw+.3,ch+.3))
        arbol=n.split('_')[0] in VIS and m.split('_')[0] in VIS
        if abs(a-x)<((vw+mw)/2*(.86 if arbol else 0) or (w+cw)/2+.35) and abs(b-y)<((vh+mh)/2 if arbol else max(h,ch)+.35): return None
        tapa=(n if y<b else m); d=abs(b-y)                                    # una copa por delante no debe tapar un mueble
        if not arbol and tapa.split('_')[0] in('pimiento','jacaranda','frondoso','palmera') and abs(a-x)<2.2 and d<5.5: return None
    return w,h
def busca(n,x,y,espejo=None):
    for r in [q*.4 for q in range(12)]:
        for t in range(max(1,int(r*10))):
            a=t/max(1,int(r*10))*2*math.pi; X,Y_=round(x+math.cos(a)*r,1),round(y+math.sin(a)*r,1); c=cabe(n,X,Y_)
            if c and (not espejo or (X<55 and cabe(espejo,round(112-X,1),Y_))): return X,Y_,c
    faltas.append((n,x,y))
def pon(n,x,y):
    q=busca(n,x,y); q and P.append((n,q[0],q[1],*q[2]))
def par(n,dx,y,m=None):
    m=m or n; q=busca(n,56-dx,y,m)
    if q: X,Y_,c=q; P.append((n,X,Y_,*c)); P.append((m,round(112-X,1),Y_,*next((v for k,v in SOL.items() if m.startswith(k)),(0,0))))
# arboles
par('pimiento_a',20.2,28.6,'pimiento_b'); par('jacaranda_a',19.4,20.2,'jacaranda_b'); par('palmera_a',11.4,30.6,'palmera_b'); par('palmera_b',11.2,22.4,'palmera_a')
par('jacaranda_b',9.0,47.4,'jacaranda_a'); par('pimiento_b',26.9,37.4,'pimiento_a'); par('frondoso_a',26.9,24.6,'frondoso_b'); par('florido',26.6,14.4); par('frondoso_b',17.6,48.6,'frondoso_a'); par('florido',13.4,40.6); par('florido',13.0,13.2)
# muebles
pon('busto',56,41.4); par('bandera',5.6,49.2); pon('mote',33.4,11.6); pon('globos',78.6,11.4)
par('jardinera_amarilla',3.4,35.0,'jardinera_naranja'); par('jardinera_rosa',3.6,17.6,'jardinera_amarilla'); par('jardinera_naranja',17.4,24.4,'jardinera_rosa'); par('jardinera_rosa',22.0,41.4)
for dx,y,c in((3.0,48.2,'sur'),(5.0,41.2,'sur'),(5.4,12.4,'norte'),(16.8,34.4,'sur'),(16.8,18.6,'norte'),(8.6,35.6,'sur'),(8.4,17.6,'norte'),(27.0,30.4,'sur'),(26.6,19.6,'norte'),(13.0,8.0,'sur')): par('banca_'+c,dx,y)
for dx,y in((8.2,41.4),(8.6,12.0),(27.8,33.4),(18.8,26.0),(12.4,20.0)): par('basurero',dx,y)
for dx,y in((13.2,46.8),(27.8,41.0),(27.8,26.0),(27.8,12.0),(9.8,12.4),(10.6,41.8),(17.0,27.6),(9.6,34.4),(7.6,9.4)): par('farol_alto',dx,y)
# --- macizos de flores en los claros que quedan
for a,b,dx,y in(('cantero_rosas','cantero_rosas',8.6,9.6),('cantero_gazanias','cantero_gazanias',22.6,45.6),('cantero_margaritas','cantero_margaritas',15.0,44.0),('lavanda','lavanda',22.0,12.4),('cantero_violetas','cantero_violetas',12.0,26.0),('cantero_rosas','cantero_rosas',19.6,31.6),('cantero_margaritas','cantero_gazanias',17.4,8.6),('lavanda','lavanda',27.0,22.2),('cantero_violetas','cantero_violetas',6.4,45.0),('cantero_gazanias','cantero_margaritas',19.6,17.2)): par(a,dx,y,b)
pon('cantero_margaritas',56,37.2); pon('cantero_rosas',56,45.2); pon('cantero_gazanias',56,10.4); pon('cantero_violetas',56,16.0)
random.seed(5)
for _ in range(700):                                             # pastos sueltos
    x,y=round(random.uniform(28,84),1),round(random.uniform(3.5,50),1)
    if libre(x,y,.7) and all(math.hypot((x-q)/1.25,y-b)>2.1 for n,q,b,w,h in P): P.append((random.choice(('pasto_a','pasto_a','pasto_b')),x,y,0,0))
for x,y in((44.6,15.0),(66.2,39.2),(52.8,9.6)): P.append(('palomas',x,y,0,0))
# --- vista
im={n:ab(O+n+'.png') for n in {p[0] for p in P}|{'pileta'}}; centro(im['pileta'],56,27)
def pie(i,x,y): a,b=px(x,y); V.alpha_composite(i,(max(0,min(W-i.width,round(a-i.width/2))),max(0,round(b-i.height)+OY)))
PIE={}                                                           # px vacios bajo la base de cada pieza
for n,i in im.items(): PIE[n]=i.height-i.getbbox()[3]
L=[(y,lambda i=im[n],x=x,y=y:pie(i,x,y-6/16)) for n,x,y,w,h in P]
esc=ab(__import__('glob').glob('Assets/_Projet/**/*escenario_plaza_mistral.png',recursive=True)[0]); mem=ab(D+'decor_monumento_mistral.png')
L+=[(6,lambda:pie(esc,56,6)),(25.8,lambda:pie(mem,56,25.8))]
for n,x in(('plaza_feria_telar',35),('plaza_feria_greda',39.2),('feria_papaya',43.4),('feria_pisco',47.6),('feria_dulces',64.4),('plaza_feria_telar',68.6),('feria_cobre',72.8),('plaza_feria_greda',77)):
    p=next((q+n+'.png' for q in(A,'Assets/_Projet/Resources/Decorations/PlazaV2/') if os.path.exists(q+n+'.png')),None); p and L.append((3.6,lambda i=ab(p),x=x:pie(i,x,3.6)))
for y,f in sorted(L,key=lambda q:-q[0]): f()
V.convert('RGB').save('Reports/QA_Capturas/plaza_plano.png'); V.crop((0,200,W,620)).resize((W*2,840),0).convert('RGB').save('Reports/QA_Capturas/plaza_plano_cerca.png')
P=[(n,x,y,0,0) if n[:4] in('cant','lava') else (n,x,y,w,h) for n,x,y,w,h in P]
json.dump({'pileta':{'x':56,'y':27},'piezas':[dict(pieza=n,x=x,y=y,ancho=w,fondo=h) for n,x,y,w,h in P]},open(O+'plaza_piezas.json','w'),indent=0)
from collections import Counter; print(len(P),Counter(p[0].split('_')[0] for p in P)); print('sin lugar',faltas)
