# Muestra animada: terminal con medidas reales (28x21 casillas), buses que salen a la calle y trafico.
import sys; sys.path[:0]=['Reports/Dispatch/arte/fachadas','Reports/Dispatch/arte/vehiculos']
import terminal as T, autos as A, math, random
from piezas import *
import numpy as np

W,H=656,560; X0,Y0=32,80; YB=Y0+336                                   # YB = linea de fachada. Todo se arma a 4 px por pixel de piso; autos y edificios van a 3 (0,75) para calzar con la gente
Z=4; K=3
def var(f): return f.variantes('D:/tmp_render_vdc/v_tmp')
VAR={}
HORAS=['dia','manana','tarde','noche','noche_luz','noche_oscura']
def pieza(n,f,g=None):
    v=var(f)
    if g: w=var(g); v=v[:3]+w[3:]
    VAR[n]=v
_ala=T.ala_prat(); LT=((18,_ala.dy+1,122,_ala.dy+22),)
VAR['ala']=_ala.variantes('D:/tmp_render_vdc/v_tmp',LT)[:3]+T.ala_prat(1).variantes('D:/tmp_render_vdc/v_tmp',LT)[3:]
pieza('casa1',T.casas_terminal()[0],T.casas_terminal(1)[0])
pieza('porton',T.tramo_reja(76,52,1),T.tramo_reja(76,52,1,1)); pieza('reja_o',T.tramo_reja(274)); pieza('reja_e',T.tramo_reja(250)); pieza('piso',T.piso_patio()); pieza('ofi',T.oficinas()); pieza('techo',T.techo_anden(196,60,(4,66,127,188))); pieza('galpon',T.galpon()); pieza('palma',T.palmera()); pieza('aviso',T.aviso_puente()); pieza('lado',T.reja_lado(110)); pieza('lado2',T.reja_lado(8))
CEM=Image.open('Assets/_Projet/Art/Construction/Floor/floor_cement_vicuna.png').convert('RGBA') if __import__('os').path.exists('Assets/_Projet/Art/Construction/Floor/floor_cement_vicuna.png') else None
if CEM is None:
    import glob; q=glob.glob('Assets/_Projet/**/floor_cement_vicuna.png',recursive=True); CEM=Image.open(q[0]).convert('RGBA')
RX0,RX1=X0+448+32,X0+448+112; RY0,RY1=YB+32,YB+112
def suelo():
    f=Fa(W,H,3)
    for y in range(H):
        for x in range(W): f.px(x,y,CEM.getpixel((x%CEM.width,y%CEM.height)))
    def asf(x,y): f.px(x,y,ramp(['5a5d64','494c53','3a3d44','2e3137'],.35+.12*math.sin(x*.05)*math.sin(y*.05)+r(.07)))
    en=lambda x,y:RX0<=x<=RX1 or RY0<=y<=RY1
    for y in range(H):
        for x in range(W):
            if en(x,y): asf(x,y)
            elif any(en(x+a,y+b) for a,b in((3,0),(-3,0),(0,3),(0,-3))): f.px(x,y,'c9b98f' if not any(en(x+a,y+b) for a,b in((1,0),(-1,0),(0,1),(0,-1))) else '7d7462')
    mx,my=(RX0+RX1)//2,(RY0+RY1)//2
    for x in range(0,W,26):
        if x+14<RX0-22 or x>RX1+18: f.R(x,my-1,x+14,my+1,'f2c230')
    for y in range(0,H,26):
        if y+14<RY0-22 or y>RY1+18: f.R(mx-1,y,mx+1,y+14,'f2c230')
    for q in range(6,74,12):                                       # pasos de cebra en la esquina
        f.R(RX0-20,RY0+q,RX0-6,RY0+q+5,'f4f1e6'); f.R(RX0+q,RY0-20,RX0+q+5,RY0-6,'f4f1e6')
    f.R(RX0-26,my+4,RX0-24,RY1-4,'f4f1e6'); f.R(RX0+4,RY0-26,mx-4,RY0-24,'f4f1e6')
    for x in range(X0+204,X0+262):
        for y in range(YB,RY0): f.px(x,y,ramp(['858b93','6e747d'],.3+r(.1)))
    for y in range(Y0+164,Y0+218):
        for x in range(X0+448,RX0): f.px(x,y,ramp(['858b93','6e747d'],.3+r(.1)))
    return f
pieza('suelo',suelo())
print('piezas listas')
AUTO={}
def spr(n,mk,giros):
    AUTO[n]=[var(mk(g)) for g in giros]
GL4=(0,18,36,54)
def todo(n,mod,col,let=None,ej=None,**kw):
    spr(n,lambda g:A.lado(mod,col,g,let),GL4); spr(n+'_i',lambda g:A.lado(mod,col,g,let,izq=1),GL4); spr(n+'_f',lambda g:A.eje(col,letrero=ej,giro=g,**kw),(0,1)); spr(n+'_a',lambda g:A.eje(col,letrero=ej,frente=0,giro=g,**kw),(0,1))
todo('taxi',A.SED,'amarillo','TAXI','TAXI'); todo('coli',A.SED,'amarillo','COLECTIVO','COL'); todo('col',A.SED,'negro','COLECTIVO','L1'); todo('sed',A.SED,'blanco'); todo('gris',A.SED,'gris'); todo('hat',A.HAT,'rojo',W=34); todo('cam',A.CAM,'azul')
def bus(n,a,b,dos,nom,let,L=136):
    spr(n,lambda g:A.bus_lado(a,b,g,dos,nom,L),GL4); spr(n+'_i',lambda g:A.bus_lado(a,b,g,dos,nom,L,izq=1),GL4); spr(n+'_f',lambda g:A.bus_eje(a,b,1,dos,let,giro=g),(0,1)); spr(n+'_a',lambda g:A.bus_eje(a,b,0,dos,'',giro=g),(0,1))
bus('micro','rojo','blanco',0,'MICRO CENTRO','CENTRO'); bus('bus','lila','azul',1,'ULTIMO ASIENTO','LA SERENA',156); bus('bus2','verde','blanco',1,'EL NORTE','EL NORTE',156)
print('autos listos')
def esc(g,k): return g.resize((g.width*k,g.height*k),0)
GR={}
def G(d,n,i,h):                                                      # sprite ya ampliado (se guarda)
    q=(n,i,h)
    if q not in GR: 
        g=esc((VAR[n] if d else AUTO[n][i])[h],K); GR[q]=(g,g.getbbox()[3])
    return GR[q]
def sombra(im,cx,by,w,h=7,al=95):
    from PIL import ImageDraw
    a,b=int(cx-w/2-2),int(by-h-2); s=Image.new('RGBA',(int(w)+5,2*h+5),(0,0,0,0)); ImageDraw.Draw(s).ellipse([2,4,w+2,2*h],fill=(14,14,24,al)); pega(im,s,a,b)
def pega(im,g,x,y):
    x,y=round(x),round(y); a,b=max(0,-x),max(0,-y); c_,d=min(g.width,im.width-x),min(g.height,im.height-y)
    if c_>a and d>b: im.alpha_composite(g,(x+a,y+b),(a,b,c_,d))
FONDO={}
def cuadro(h,autos):                                                 # h=hora ; autos=[(nombre,giro,cx,base,flip)] en pixeles de piso
    if h not in FONDO: 
        q=VAR['suelo'][h].copy(); q.alpha_composite(VAR['piso'][h],(X0,Y0)); FONDO[h]=esc(q,Z)
    im=FONDO[h].copy(); L=[]
    def Q(n,x,base,off=0,hh=None): g=G(1,n,0,h if hh is None else hh)[0]; L.append(((Y0+base)*Z,g,(X0+x)*Z,(Y0+base)*Z-g.height+off*K,0,0))
    N=5 if h==4 else h
    Q('ofi',206,56,4,N); Q('techo',204,102,6); Q('galpon',20,240,6); Q('ala',346,150,10); Q('casa1',388,298,10)
    Q('reja_o',-1,336,8); Q('porton',204,335,8); Q('reja_e',261,336,8)
    Q('lado2',442,166,0); Q('lado',442,322,0)
    Q('aviso',204,300,4) if h!=4 else None
    Q('palma',300,316,8); Q('palma',150,322,8); Q('palma',-4,322,8)
    for n,g,cx,base,fl in autos:
        i=g%len(AUTO[n]); s,bb=G(0,n,i,5 if h==4 and fl!=2 else h); L.append((base*Z,s,cx*Z-s.width/2,base*Z-bb,s.width*.92,1))
    for base,g,x,y,w,c_ in sorted(L,key=lambda t:t[0]):
        if c_: sombra(im,x+g.width/2,base-4,w,14)
        pega(im,g,x,y)
    return im
CICLO=16
def flujo(t):                                                        # cada auto es una lista de tramos: (t0,t1,x0,y0,x1,y1,sprite,suavizado)
    gi=int(t*12)%4; au=[]
    e1,e2=RY0+36,RY1-7; v1,v2=RX0+20,RX1-20                          # pistas: hacia el oeste, hacia el este, hacia el sur, hacia el norte
    LX=RX0-28; LY=RY0-28; F=W+130; ex=X0+233; ey=Y0+196
    def va(*T):
        for t0,t1,x0,y0,x1,y1,n,e in T:
            if t0<=t<t1:
                k=(t-t0)/(t1-t0); mov=(x0,y0)!=(x1,y1); k={0:k,1:k*k*(3-2*k),2:k*k,3:1-(1-k)**2}[e]
                au.append((n,(gi if not n.endswith(('_f','_a')) else int(t*10)%2) if mov else 0,x0+(x1-x0)*k,y0+(y1-y0)*k,2)); return
    # fase A (0-8): se mueve O'Higgins. fase B (8-16): se mueve Prat.
    va((0,1,LX-28,e2,LX-28,e2,'hat',0),(1,3.4,LX-28,e2,F,e2,'hat',2),(9.4,12.4,-60,e2,LX-28,e2,'hat',3),(12.4,16,LX-28,e2,LX-28,e2,'hat',0))
    va((0,5,W+90,e1,-90,e1,'micro_i',0)); va((1.9,5.9,W+60,e1,-60,e1,'col_i',0)); va((4.6,8.4,W+60,e1,-60,e1,'cam_i',0)); va((12.6,16,RX0-60,e1,-60,e1,'taxi_i',2)) if 0 else None
    va((9.2,13.2,W+60,e1,-60,e1,'taxi_i',0)) if 0 else None
    au+=[('bus_f',0,X0+231,Y0+194,0),('bus2_f',0,X0+277,Y0+194,0),('bus_f',0,X0+323,Y0+194,0)]             # parados: el rio rompio el puente
    # Prat: espera en la esquina y cruza cuando le toca
    va((1,3.6,v1,-30,v1,LY,'gris_f',3),(3.6,8.2,v1,LY,v1,LY,'gris_f',0),(8.2,10.2,v1,LY,v1,H+70,'gris_f',2))
    va((3.4,6,v1,-30,v1,LY-52,'col_f',3),(6,8.8,v1,LY-52,v1,LY-52,'col_f',0),(8.8,11.2,v1,LY-52,v1,H+70,'col_f',2))
    va((8.6,12.6,v2,H+70,v2,-20,'sed_a',0)); va((10.2,14.2,v2,H+70,v2,-20,'taxi_a',0))
    for i,n in enumerate(('coli_f','coli_f',None,'coli_f','coli_f')): 
        if n: au.append((n,0,X0+37.5+i*35,Y0+236,0))
    au.append(('coli_f',0,X0+107.5,Y0+262,0)); return au
if __name__=='__main__':
    modo=sys.argv[1]
    import glob
    PS={i:Image.open(f'Reports/Dispatch/arte/personal/listo/{i}.png').convert('RGBA') for i in('artesana','garzon_joven','banquera_nelda','guardia_banco','mesero_barba','recepcionista')}
    def gente(im,Z,h,t=0):                                         # personas al tamano que tienen en el juego (1,2 casillas)
        q=[('banquera_nelda',X0+226,Y0+66),('garzon_joven',X0+262,Y0+67),('recepcionista',X0+318,Y0+66),('artesana',X0+392,Y0+162),('mesero_barba',X0+412,Y0+164),('guardia_banco',X0+192,YB+14)]
        for i,(n,x,y) in enumerate(q):
            if h==4 and n!='guardia_banco': continue
            s=PS[n].crop((0,0,128,128)) if int(t*2+i)%7 else PS[n].crop((128,0,256,128)); s=s.crop(s.getbbox()); k=19.2*Z/s.height; s=s.resize((round(s.width*k),round(s.height*k)),Image.LANCZOS)
            if h==4: a_=np.array(s).astype(float); a_[...,:3]*=(.36,.46,.78); s=Image.fromarray(a_.astype('uint8'))
            sombra(im,x*Z,y*Z,s.width*.8,5); im.alpha_composite(s,(round(x*Z-s.width/2),round(y*Z-s.height)))
        return im
    vis=lambda h,t:[a for a in flujo(t if h!=4 else 0) if a[0]!='nada' and (h!=4 or a[3]<YB and a[4]!=2)]
    if modo=='foto':
        S=Image.new('RGB',(W*4+20,H*4+20),(20,20,26))
        for i,h in enumerate((1,0,2,4)): 
            g=gente(cuadro(h,vis(h,3.6)),Z,h).convert('RGB').resize((W*2,H*2),Image.LANCZOS); S.paste(g,((i%2)*(W*2+20),(i//2)*(H*2+20)))
        S.save('Reports/QA_Capturas/21_terminal_horas.png')
    else:
        import subprocess; FF='D:/escritorio/juego creado/My project/video de introduccion/motor_video/.venv/Lib/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe'
        p=subprocess.Popen([FF,'-y','-v','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W*2}x{H*2}','-r','24','-i','-','-c:v','libx264','-crf','15','-pix_fmt','yuv420p','-movflags','+faststart','Reports/QA_Capturas/Terminal y autos en movimiento.mp4'],stdin=subprocess.PIPE)
        N=24*CICLO
        for h,n in((0,N),(2,N//2),(4,72)):
            for i in range(n): p.stdin.write(gente(cuadro(h,vis(h,i/24)),Z,h,i/24).convert('RGB').resize((W*2,H*2),Image.BOX).tobytes())
        p.stdin.close(); print(p.wait())
