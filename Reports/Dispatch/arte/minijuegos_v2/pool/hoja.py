# Hoja de entrega: antes a la izquierda, despues a la derecha.
import os; from motor import *; from arma import arma; import ventana as V
from PIL import ImageDraw,ImageFont
from arma import SAL as SI; SAL=V.SAL; AS='Assets/_Projet/Resources/Interiores/'; fo=lambda n:ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',n)
B=[]; e2=lambda i,k:i.resize((i.width*k,i.height*k),0)
B.append(('SALA DEL POOL COMPLETA',e2(arma('nada/'),2),e2(arma(SI),2))); B.append(('VENTANA DE JUEGO: MESA, MARCO, PISO, TACO Y TIZA',e2(V.armada(0),2),e2(V.armada(1),2)))
def fila(car,N,k,W=1280):
    o=[Image.open(car+n+'.png').convert('RGBA') for n in N]; o=[e2(i,k) for i in o]; h=max(i.height for i in o)+12; f=Image.new('RGBA',(W,h),(122,98,84,255)); g=(W-sum(i.width for i in o))//(len(o)+1); x=g
    for i in o: f.alpha_composite(i,(x,h-6-i.height)); x+=i.width+g
    return f
P=lambda *n:['pool_taco_'+q for q in n]
for t,N,k in(('MESAS (x3)',P('mesa1','mesa2'),3),('SOFA, TABURETES Y PLANTA (x4)',P('banca','taburete1','taburete2','mata'),4),('MESON Y REFRIGERADOR (x4)',P('meson','nevera'),4)): B.append((t,fila(AS,N,k),fila(SI,N,k)))
def tac(d):
    f=Image.new('RGBA',(1280,300),(110,70,50,255))
    for i,n in enumerate(('taco','taco_pino','taco_lenga','taco_maestro')): f.alpha_composite(e2(Image.open(d+f'pool_{n}.png').convert('RGBA'),5),(20,14+i*70))
    f.alpha_composite(e2(Image.open(d+'pool_tiza.png').convert('RGBA'),7),(1160,90)); return f
B.append(('TACOS (x5) Y TIZA (x7)',tac(V.U),tac(SAL))); W=1280*2+90; H=120+sum(max(a.height,b.height)+86 for _,a,b in B); o=Image.new('RGBA',(W,H),(26,20,18,255)); d=ImageDraw.Draw(o); d.text((30,20),'POOL EL TACO CHUECO',font=fo(48),fill='#ffd75a'); d.text((900,34),'ANTES a la izquierda, DESPUES a la derecha',font=fo(30),fill='#ffffff'); y=100
for t,a,b in B:
    d.text((30,y+6),t+' - ANTES',font=fo(30),fill='#ffd75a'); d.text((1340,y+6),'DESPUES',font=fo(30),fill='#8ff0c0'); o.paste(a.convert('RGB'),(30+(1280-a.width)//2,y+50)); o.paste(b.convert('RGB'),(1340+(1280-b.width)//2,y+50)); y+=max(a.height,b.height)+86
q='Reports/QA_Capturas/minijuegos_v2/ANTES_Y_DESPUES_POOL.png'; o.convert('RGB').save(q,optimize=True); print(q,o.size)
