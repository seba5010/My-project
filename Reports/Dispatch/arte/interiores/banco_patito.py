# Interior del Banco Patito: 16 x 12 casillas a 32 px. Referencia: foto del dueño (interior con cajas 1-2-3), dibujado desde cero.
import sys, random; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from piezas import *
D='Reports/Dispatch/arte/interiores/'; W,H=512,384
AZ=['3f78c8','2558a4','173f80','0f2c5e','0a1c3e']; ORO=['fff2b0','ffd75a','f0ae2a','b8741a','7a4710']
CRE=['fffaf0','f7efdf','ebe0ca','d9cbb1','bfae92']; TRA=['f6e8cf','e8d3b0','d6bb92','bd9d74','96795a','6e5640']
PISO=['f8f4ea','efe9db','e4dccb','d6ccb8','c2b69f']; NEG=['5a616c','3a404a','262b33','181b21','0e1014']; ROJ=['ff7a6a','e8413c','c22430','8e1624','5c0e1a']
MET=['f4f7f9','cfd8de','a3b0b9','75838d','4b5761','2e373f']; VER=['b8e07a','7fbf4a','4c9438','2c6a30','184526']
logo=Image.open('Assets/_Projet/Resources/UI/Phone/logo_banco_patito.png').convert('RGBA').resize((64,64),0)
def pega(f,im,x,y):
    q=im.load()
    for j in range(im.height):
        for i in range(im.width):
            p=q[i,j]
            if p[3]>127: f.px(x+i,y+j,p[:3]+(255,))
def caja(f,x0,y0,x1,y1,ks,a=.2,h=.25,v=.3,n=.02,bi=1):      # bloque biselado con contorno
    f.G(x0,y0,x1,y1,ks,a,h,v,n)
    if bi:
        for x in range(x0,x1+1): f.px(x,y0,ramp(ks,.02)); f.px(x,y1,ramp(ks,.92))
        for y in range(y0+1,y1): f.px(x0,y,ramp(ks,.10)); f.px(x1,y,ramp(ks,.80))
def suelo(f,x0,x1,y,h,al=95):                                # sombra de contacto suave
    m=(x0+x1)/2; w=(x1-x0)/2+3
    for x in range(int(x0-4),int(x1+5)):
        for j in range(-h,h+1):
            d=((x-m)/w)**2+(j/h)**2
            if d<1 and 0<=x<f.W and 0<=y+j<f.H and f.P[x,y+j][3]==0: f.P[x,y+j]=(30,26,34,int(al*(1-d)**.7))
# ---------------------------------------------------------------- fondo
def fondo():
    f=Fa(W,H,11)
    # piso de porcelanato claro, veteado, con la luz de los tubos LED reflejada
    luces=[(110,215),(256,215),(402,215),(110,310),(256,310),(402,310)]
    tono={}
    for y in range(76,372):
        for x in range(8,504):
            bx,by=(x-8)//32,(y-84)//32; k=tono.setdefault((bx,by),random.uniform(-.06,.06)); u,v=(x-8)%32,(y-84)%32
            t=.24+k+.10*(y-76)/296+r(.018)
            for lx,ly in luces:
                d=((x-lx)/46)**2+((y-ly)/17)**2
                if d<1: t-=.24*(1-d)
            if (u+v*2+bx*13+by*7)%53==0: t+=.05
            if u==0 or v==0: t+=.30
            elif u==1 or v==1: t-=.07
            elif u==31 or v==31: t+=.06
            f.px(x,y,ramp(PISO,t))
    for _ in range(900):                                     # grano mineral
        x,y=random.randint(9,502),random.randint(78,370); f.mul(x,y,random.choice((.93,.95,1.03)))
    for y in range(76,150):                                  # detras del meson hay menos luz
        for x in range(8,504): f.mul(x,y,.90)
    # muro del fondo
    f.G(8,10,503,75,CRE,.10,.22,.22,.012)
    for x in range(8,504):
        for j,k in enumerate((.0,.05,.35,.7,.95)): f.px(x,5+j,ramp(CRE,k))          # cornisa
        for j in range(5): f.mul(x,10+j,.86+.028*j)
        for j,k in enumerate((.15,.35,.62)): f.px(x,73+j,ramp(['b9bfc6','8f98a2','5d6670'],k))  # guardapolvo
        for j in range(6): f.mul(x,76+j,.62+.06*j)
    for x in range(8,504):                                   # franja institucional
        for y in (62,63): f.px(x,y,AZ[2] if y==62 else AZ[3])
        f.px(x,64,ORO[2])
    for x in (118,232): 
        for y in range(10,73): f.mul(x,y,.90); f.mul(x+1,y,1.04)
    # oficina detras de las cajas: el muro baja mas, con boveda, archivadores y casilleros
    f.G(232,65,503,94,CRE,.34,.18,.18,.012)
    for x in range(232,504):
        for j,k in enumerate((.15,.35,.62)): f.px(x,94+j,ramp(['b9bfc6','8f98a2','5d6670'],k))
        for j in range(5): f.mul(x,97+j,.70+.05*j)
    import math
    cx,cy=482,90
    for y in range(70,111):
        for x in range(462,503):
            d=((x-cx)**2+(y-cy)**2)**.5
            if d<19: f.px(x,y,ramp(MET,.18+.018*(x-cx+y-cy)+(.35 if 14.5<d<16 else 0)+(.3 if d>17.6 else 0)+r(.02)))
            if 9<d<10.4: f.px(x,y,ramp(MET,.75))
    for a in range(0,360,45):
        for q in range(3,9): f.px(cx+round(q*math.cos(math.radians(a))),cy+round(q*math.sin(math.radians(a))),MET[0 if a<180 else 2])
        f.px(cx+round(12.5*math.cos(math.radians(a+22))),cy+round(12.5*math.sin(math.radians(a+22))),MET[4])
    for y in range(-2,3):
        for x in range(-2,3):
            if x*x+y*y<6: f.px(cx+x,cy+y,ORO[1 if x+y<0 else 3])
    for x in (234,332,424):                                    # archivadores con carpetas encima
        caja(f,x,74,x+17,98,MET,.14,.2,.25)
        for y in (77,84,91):
            f.R(x+2,y,x+15,y,MET[4]); f.R(x+6,y+3,x+10,y+3,MET[0]); f.R(x+6,y+4,x+10,y+4,NEG[2])
        for q,k in enumerate(('2364b0','ffd75a','c22430','f7efdf')): f.R(x+2+q*3,69,x+4+q*3,73,k); f.R(x+2+q*3,69,x+2+q*3,73,'ffffff')
    # rotulo dorado con volumen sobre las cajas y reloj
    pega(f,logo.resize((28,28),Image.LANCZOS),246,12); g=Fa(90,9); g.txt('BANCO PATITO',0,1,[ORO[0],ORO[1],ORO[2],ORO[3]]); 
    for som in (1,0):
        for y in range(9):
            for x in range(90):
                if g.P[x,y][3]:
                    for q in range(4):
                        X,Y=282+x*2+q%2,17+y*2+q//2
                        if som: f.mul(X+2,Y+3,.80); f.mul(X+1,Y+2,.80)
                        else: f.px(X,Y,g.P[x,y]); 
                    if not som and (y==8 or not g.P[x,y+1][3]): f.px(282+x*2,19+y*2,ORO[4]); f.px(283+x*2,19+y*2,ORO[4])
    for y in range(15,40):
        for x in range(462,487):
            d=((x-474)**2+(y-27)**2)**.5
            if d<11.5: f.px(x,y,NEG[1] if d>9.6 else ramp(CRE,.03+d*.03))
    for a in range(0,360,30): f.px(474+round(8*math.sin(math.radians(a))),27-round(8*math.cos(math.radians(a))),AZ[1])
    for q in range(7): f.px(474,27-q,NEG[3])
    for q in range(5): f.px(474+q,27+q//2,NEG[3])
    f.px(474,27,ROJ[1])
    # muro izquierdo del fondo: televisor, camara y aire acondicionado
    f.R(11,18,63,48,NEG[4]); f.R(12,19,62,46,NEG[3])
    f.G(14,21,60,44,AZ,.30,.3,.25,.02); pega(f,logo.resize((18,18),Image.LANCZOS),15,24)
    f.txt('AHORRO',35,26,'ffffff',None,L3); f.txt('AL DIA',35,34,'ffd75a',None,L3)
    for x in range(11,64): f.px(x,18,NEG[0]); f.mul(x,49,.75); f.mul(x,50,.86)
    f.px(60,47,'5dff8a')
    # escala al segundo piso, donde atienden los ejecutivos
    f.R(66,24,104,79,ORO[3]); f.R(66,24,104,24,ORO[1]); f.G(67,25,103,79,TRA,.10,.3,.3)
    for y in range(29,80):
        for x in range(70,101): f.px(x,y,ramp(['8a7e74','544a44','342c2a','1c1817'],.62-.45*(y-29)/51+.20*abs((x-70)/30-.5)+r(.03)))
    for q in range(6): y=74-q*7; a=71+q*2; f.G(a,y,171-a,y+2,TRA,.02+.11*q,.1,.2); f.R(a,y+2,171-a,y+2,ORO[2]); f.G(a,y+3,171-a,y+5,TRA,.45+.07*q,.1,.1)
    for q in range(34): X=71+q//3; f.px(X,64-q,ORO[1]); f.px(X,65-q,ORO[3]); f.px(171-X,64-q,ORO[1]); f.px(171-X,65-q,ORO[3]); q%8==0 and [f.px(X_,66-q+j,NEG[1]) for X_ in (X,171-X) for j in range(9)]
    f.R(64,11,106,22,AZ[4]); f.G(65,12,105,21,AZ,.25,.2,.3); f.txt('EJECUTIVOS',85-f.ancho('EJECUTIVOS',L3)//2,14,'ffd75a',None,L3)
    caja(f,122,14,158,27,['ffffff','eef2f4','d5dde2','b2bdc5','8b98a2'],.1,.2,.3)
    for y in (22,24): 
        for x in range(125,156): f.px(x,y,'8b98a2')
    f.px(153,17,'5dff8a'); [f.mul(x,28,.8) for x in range(123,159)]
    f.camara(10,9)
    # muros laterales y de entrada vistos desde arriba
    for y in range(0,H):
        for x in list(range(0,8))+list(range(504,512)):
            e=x if x<8 else x-504; f.px(x,y,ramp(AZ,.62+.05*e if x<8 else .97-.05*e))
        f.px(7,y,ORO[2] if y>4 else ORO[1]); f.px(504,y,ORO[3])
    for y in range(76,372):
        for j in range(7): f.mul(8+j,y,.80+.028*j)
    for x in range(0,W):
        for y in range(0,5): f.px(x,y,ramp(AZ,.55+.09*y))
    for x in range(8,504):
        for y in range(368,384): f.px(x,y,ramp(AZ,.35+.035*(y-368)+r(.01)))
        f.px(x,368,ORO[1]); f.px(x,369,ORO[3])
    # mampara de entrada: vidrio templado y puertas automaticas
    for a,b in ((24,216),(296,488)):
        f.R(a,366,b,383,MET[4]); f.R(a,366,b,366,MET[0]); f.vidrio(a+2,369,b-2,381,.12,0)
        for x in range(a+2,b,38):
            f.R(x,367,x+1,383,MET[2]); 
            for k in range(9): f.px(x+12+k,380-k,'e8f6fd'); f.px(x+13+k,380-k,'b8dff0')
        f.R(a+2,374,b-2,374,ORO[1])
    f.R(218,364,294,383,MET[3]); f.R(218,364,294,364,MET[0]); f.R(220,366,292,383,'d8eef8')
    for y in range(366,384):
        for x in range(220,293): f.px(x,y,ramp(['eaf6fb','c4e2ee','9cc6da'],.15+.03*(y-366)+.004*(x-220)))
    f.R(220,366,233,383,'8fc0da'); f.R(279,366,292,383,'8fc0da'); f.R(233,366,234,383,MET[1]); f.R(278,366,279,383,MET[1]); f.R(246,366,266,367,NEG[2]); f.px(256,366,'5dff8a')
    for x in range(222,232): f.px(x,381-(x-222),'e8f6fd'); f.px(x+58,381-(x-222),'e8f6fd')
    # alfombra azul con el pato
    for y in range(330,364):
        for x in range(208,305):
            b=min(x-208,304-x,y-330,363-y); k=ramp(AZ,.45+r(.06)+.12*((x+y)%2)) if b>3 else (c(ORO[2]) if b==2 else c(AZ[3] if b else AZ[4]))
            f.px(x,y,k)
    f.txt('BANCO PATITO',256-f.ancho('BANCO PATITO')//2,343,ORO[:3],AZ[4])
    for x in range(209,305): f.mul(x,364,.8)
    # sello del pato incrustado en el piso del pasillo
    for j in range(64):
        for i in range(64):
            p=logo.getpixel((i,j))
            if p[3]>127:
                q=f.P[224+i,238+j]; f.P[224+i,238+j]=tuple(round(a*.62+b*.38) for a,b in zip(p[:3],q[:3]))+(255,)
    for (x0,x1) in ((60,212),(300,452)):                      # huincha del piso para la fila
        pass
    for x in range(250,494,4): f.R(x,172,x+1,172,ORO[2]); f.R(x,173,x+1,173,ORO[3])
    for n,x in enumerate((285,366,446)):
        for y in range(156,171):                              # disco del piso: espere aqui
            for i in range(-10,11):
                d=(i/10.5)**2+((y-163)/7.4)**2
                if d<1: q=f.P[x+i,y]; k=c(ORO[2] if d>.74 else AZ[1 if y<163 else 2]); f.P[x+i,y]=tuple(round(a*.12+b*.88) for a,b in zip(q[:3],k[:3]))+(255,)
        t='123'[n]; f.txt(t,x-1,161,'ffffff',None,L3)
    return f
# ---------------------------------------------------------------- meson con cajas (base en y=151; sprite 400 x 122)
def meson():
    f=Fa(400,124,5); by=119
    suelo(f,2,398,by,4,120)
    def frente(a,b,y0):
        f.R(a,y0,b,by,TRA[4])
        # cubierta
        for x in range(a,b+1):
            for j,k in enumerate((.0,.08,.16,.24,.55)): f.px(x,y0+j,ramp(['fffdf6','f3e6cd','dcc7a2','b99b72'],k+.15*(x-a)/(b-a)+r(.02)))
            f.px(x,y0+5,TRA[5]); 
        n=0
        for x0 in range(a,b,27):                              # placas de marmol travertino
            x1=min(b,x0+26); k=random.uniform(-.05,.07)
            for y in range(y0+6,by-3):
                for x in range(x0,x1+1):
                    t=.16+k+.22*(y-y0-6)/20+.10*(x-a)/(b-a)+r(.035); 
                    if (y*3+x//5+n*7)%11==0: t+=.12
                    if x==x0: t-=.12
                    if x==x1: t+=.30
                    f.px(x,y,ramp(TRA,t))
            for _ in range(3):
                x,y=random.randint(x0+2,max(x0+3,x1-8)),random.randint(y0+8,by-6)
                for i in range(random.randint(3,7)): f.mul(min(x1,x+i),y+i//4,.86)
            n+=1
        for x in range(a,b+1):
            f.mul(x,y0+6,.72); f.mul(x,y0+7,.86)
            for j in range(3): f.px(x,by-2+j,ramp(['8a3f34','6b2c28','4a1d1e'],j/2-.0001))      # guardapolvo rojizo
    # atencion a clientes, sin vidrio
    frente(0,121,92)
    # modulo de cajas
    for x in range(122,400):                                  # vidrio
        for y in range(38,92): f.P[x,y]=(196,226,238,46)
    frente(122,399,90)
    for a in (122,214,306,396):                               # pilares de aluminio
        for y in range(36,90):
            for i,k in enumerate((.02,.3,.62,.85)): f.px(a+i,y,ramp(MET,k))
    for a in (126,218,310):                                   # brillo del vidrio, ventanilla y bandeja
        b=a+87 if a<310 else a+85
        for k in range(26):
            for q in (0,1,2,7): 
                x,y=a+22+k+q,86-k
                if x<b: f.P[x,y]=(255,255,255,120 if q<3 else 80)
        for x in range(a,b+1): f.px(x,37,MET[4]); f.P[x,38]=(120,150,165,120)
        m=(a+b)//2
        for y in range(80,90):
            for x in range(m-9,m+10): f.P[x,y]=(0,0,0,0)
        for x in range(m-10,m+11): f.px(x,79,MET[1])
        for y in range(79,90): f.px(m-10,y,MET[1]); f.px(m+10,y,MET[3])
        f.R(m-7,91,m+7,93,MET[3]); f.R(m-6,91,m+6,91,MET[1]); f.R(m-5,92,m+5,92,NEG[2])                 # bandeja del dinero
        for i,(dx,dy) in enumerate([(0,0),(1,1),(-1,1),(0,2),(2,0),(-2,0),(2,2),(-2,2)]): f.px(m+dx,64+dy,MET[3])   # interlocutor
        f.R(b-20,84,b-10,89,NEG[2]); f.R(b-19,85,b-11,88,'8fe0ff'); f.R(b-19,85,b-15,85,'ffffff'); f.R(b-16,90,b-14,90,NEG[1])   # pantalla
        f.R(a+6,86,a+14,89,'ffffff'); f.R(a+6,89,a+14,89,'b2bdc5'); f.R(a+7,87,a+12,87,'8b98a2'); f.px(a+15,85,AZ[1]); f.px(a+15,86,AZ[1]); f.px(a+15,87,AZ[2])
    # franja numerada
    f.R(120,12,399,36,NEG[4])
    for n,a in enumerate((121,213,305)):
        b=a+91 if n<2 else 398
        for y in range(13,36):
            for x in range(a,b):
                d=x-a-(52-(y-13)*1.1); k=ramp(ORO,.18+.02*(y-13)+.001*(x-a)) if d<0 else (c(ORO[0]) if d<2 else ramp(AZ,.18+.022*(y-13)+.002*(x-a)))
                f.px(x,y,k)
        for x in range(a,b): f.px(x,13,ramp(['fff9dc','ffe9a0'],.5) if x<a+52 else c(AZ[0])); f.px(x,35,ORO[4] if x<a+30 else AZ[4])
        for y in range(13,36): f.px(b,y,NEG[4])
        ox,oy=a+18,24
        for y in range(oy-9,oy+10):
            for x in range(ox-9,ox+10):
                d=((x-ox)**2+(y-oy)**2)**.5
                if d<9.3: f.px(x,y,'ffffff' if d<8 else AZ[3])
        g=[['..XX..','.XXX..','XXXX..','..XX..','..XX..','..XX..','..XX..','XXXXXX'],['.XXXX.','XX..XX','....XX','...XX.','..XX..','.XX...','XX....','XXXXXX'],['.XXXX.','XX..XX','....XX','..XXX.','....XX','....XX','XX..XX','.XXXX.']][n]
        for j,l in enumerate(g):
            for i,ch in enumerate(l):
                if ch=='X': f.px(ox-3+i,oy-4+j,AZ[3])
        t='CAJA'; f.txt(t,a+60,21,['ffffff','dfeaff','b4cdf5'],AZ[4])
    # letrero y pantalla de turnos colgando
    f.R(8,2,9,16,MET[4]); f.R(104,2,105,16,MET[4]); caja(f,2,16,112,37,NEG,.2,.2,.3); f.R(3,35,111,36,ORO[2])
    for t,y in (('SERVICIO AL',19),('CLIENTE',27)): f.txt(t,57-f.ancho(t,L5)//2,y,['ffffff','e6ecf2'],NEG[4])
    # escritorios de atencion: computador, folletos, alcohol gel
    f.R(20,80,38,92,NEG[2]); f.R(21,81,37,90,AZ[1]); f.R(21,81,30,82,'8fc0ff'); f.R(27,93,31,94,NEG[1]); f.R(22,84,34,84,'dfeaff'); f.R(22,86,31,86,'dfeaff')
    f.R(46,88,58,93,'ffffff'); f.R(47,89,56,89,'8b98a2'); f.R(47,91,54,91,'8b98a2')
    for i,k in enumerate(('ffd75a','2558a4','e8413c')): f.R(74+i*7,83,79+i*7,93,k); f.R(74+i*7,83,79+i*7,83,'ffffff'); f.R(75+i*7,86,78+i*7,86,'ffffff')
    f.R(73,91,95,94,(196,226,238,255)); f.R(73,94,95,94,MET[3])
    f.R(104,84,109,93,'dff3fc'); f.R(104,88,109,93,'9ccbe4'); f.R(105,82,108,83,AZ[1]); f.R(103,81,106,81,AZ[1])
    return f
# ---------------------------------------------------------------- muebles sueltos
def sillas():                                                 # banca de 3, vista desde atras (la gente mira a las cajas)
    f=Fa(80,34,3); suelo(f,5,75,30,3,110)
    for x in (12,66): 
        f.R(x,20,x+2,30,NEG[1]); f.R(x,20,x,30,NEG[0]); f.R(x-3,30,x+5,31,NEG[2]); f.R(x-3,30,x+5,30,NEG[0])
    f.R(4,21,75,22,NEG[2]); f.R(4,21,75,21,MET[3])
    for a in (3,28,53):
        for y in range(3,9):                                  # asiento rojo que asoma arriba
            for x in range(a+1,a+22): f.px(x,y,ramp(ROJ,.15+.05*(y-3)+.012*(x-a)+r(.02)))
        f.R(a+2,2,a+20,2,ROJ[0]); f.R(a,5,a,12,NEG[2]); f.R(a+22,5,a+22,12,NEG[3])
        for y in range(8,24):
            for x in range(a,a+23):
                if (y in(8,23)) and x in(a,a+22): continue
                f.px(x,y,ramp(NEG,.16+.026*(y-8)+.010*(x-a)+r(.02)))
        f.R(a+1,8,a+21,8,'8b93a0'); f.R(a+1,9,a+21,9,NEG[0]); f.R(a+1,23,a+21,23,NEG[4])
        f.R(a+4,12,a+18,12,NEG[3]); f.R(a+4,19,a+18,19,NEG[3]); f.R(a+4,13,a+18,13,NEG[0])
        for q in (3,19): f.px(a+q,16,MET[2])
    return f
def cajero():
    f=Fa(40,64,9); suelo(f,3,37,59,4,120)
    caja(f,3,6,36,59,AZ,.22,.35,.30); f.R(3,3,36,14,ORO[2]); f.G(4,4,35,13,ORO,.12,.2,.3,.02); f.R(3,3,36,3,ORO[0]); f.R(3,14,36,14,ORO[4])
    t='CAJERO'; f.txt(t,20-f.ancho(t,L3)//2,6,AZ[4],None,L3)
    f.R(6,17,33,34,NEG[3]); f.R(8,19,24,31,'0f2c5e'); f.G(8,19,24,31,['7fe3ff','3aa7dc','1c66a8'],.05,.3,.5,.02); pega(f,logo.resize((11,11),Image.LANCZOS),11,20); 
    for x in range(9,19): f.px(x+3,29-(x-9)//1 if x<14 else 24,'dff8ff') if x<13 else None
    f.R(27,19,31,22,NEG[1]); f.R(28,20,30,20,'5dff8a'); f.R(27,25,31,31,NEG[1])
    for y in (26,28,30): 
        for x in (27,29,31): f.px(x,y,MET[1])
    f.R(6,36,33,42,MET[3]); f.G(7,36,32,41,MET,.1,.3,.35,.02); f.R(12,38,26,39,NEG[4]); f.R(14,39,24,40,'8fd08a'); f.R(14,39,24,39,'d6f2c8')
    f.R(6,44,33,56,AZ[3]); f.G(7,45,32,55,AZ,.35,.25,.3,.02); f.txt('24H',20-f.ancho('24H',L5) //2 if False else 15,48,'ffd75a',None,L3)
    f.R(5,57,34,59,NEG[3])
    return f
def pendon():
    f=Fa(34,70,4); suelo(f,3,31,65,3,110)
    caja(f,4,3,29,63,AZ,.15,.25,.55)
    for y in range(4,63):
        for x in range(5,29):
            if x-5+ (y-4)*.0 <24 and y>38+ (x-5)*.35: f.px(x,y,ramp(ORO,.15+.012*(y-38)+.01*(x-5)))
    for x in range(5,29): f.px(x,38+round((x-5)*.35),'fff9dc')
    pega(f,logo.resize((22,22),Image.LANCZOS),6,14)
    f.txt('JUNTA',17-f.ancho('JUNTA',L3)//2,6,'ffffff',None,L3)
    for t,y in (('TU',50),('PLATA',56)): f.txt(t,17-f.ancho(t,L3)//2,y,AZ[4],None,L3)
    f.R(3,63,30,65,MET[3]); f.R(3,63,30,63,MET[0]); f.R(2,66,8,66,MET[4]); f.R(25,66,31,66,MET[4]); f.R(3,2,30,2,MET[1])
    return f
def planta():
    f=Fa(38,58,21); suelo(f,8,30,53,4,120)
    import math
    for n in range(17):                                       # hojas largas arqueadas, de atras hacia adelante
        a=math.radians(-168+n*156/16+random.uniform(-6,6)); L=random.uniform(17,25)*(1 if n%2 else .82); k=random.uniform(-.1,.12)+(.28 if n%3==0 else 0)
        for q in range(int(L*2)):
            u=q/(L*2); x=19+math.cos(a)*L*u*.86; y=36+math.sin(a)*L*u*1.15+9*u*u*abs(math.cos(a)); w=2.3*math.sin(math.pi*min(1,u*.93+.07))
            for e in range(-3,4):
                if abs(e)<=w: f.px(round(x+e*abs(math.sin(a))),round(y+e*abs(math.cos(a))),ramp(VER,.30+k+.10*e-.2*u+(.0 if e else -.18)))
    for y in range(35,54):
        w=11-(y-35)*.22
        for x in range(8,31):
            if abs(x-19)<=w: f.px(x,y,ramp(['ffffff','e8edf0','c4cdd4','95a1ab','66727c'],.12+.032*(x-19+w)+.012*(y-35)+r(.01)))
    f.R(7,34,31,36,'dfe5e9'); f.R(7,34,31,34,'ffffff'); f.R(9,35,29,35,'4a3524'); f.R(10,44,28,45,AZ[2]); f.R(10,46,28,46,ORO[2])
    return f
def poste():                                                   # poste separafilas con cinta
    f=Fa(94,30,2); 
    for x in (6,87):
        suelo(f,x-5,x+5,26,2,110); f.R(x-1,5,x+1,25,ORO[2]); f.R(x-1,5,x-1,25,ORO[0]); f.R(x+1,5,x+1,25,ORO[4]); f.R(x-4,25,x+4,26,ORO[3]); f.R(x-4,25,x+4,25,ORO[1]); f.R(x-2,3,x+2,5,ORO[1]); f.R(x-1,2,x+1,2,ORO[0])
    for x in range(8,86):
        y=8+round(5*(1-((x-46.5)/39)**2)); f.px(x,y,AZ[0]); f.px(x,y+1,AZ[1]); f.px(x,y+2,AZ[3])
    return f
P={'banco_patito_fondo':fondo,'banco_patito_meson':meson,'banco_patito_sillas':sillas,'banco_patito_cajero':cajero,'banco_patito_pendon':pendon,'banco_patito_planta':planta,'banco_patito_separafila':poste}
S={n:g().im for n,g in P.items()}
for n,i in S.items(): i.save(D+n+'.png')
# (sprite, x izquierda, y de los pies)
M=[('banco_patito_meson',104,151),('banco_patito_cajero',14,132),('banco_patito_pendon',440,328),('banco_patito_planta',470,360),('banco_patito_planta',12,360)]
for y in (212,256,300):
    M+=[('banco_patito_sillas',24,y),('banco_patito_sillas',122,y),('banco_patito_sillas',306,y),('banco_patito_sillas',402,y)]
M=[m for m in M if m!=('banco_patito_sillas',402,300)]
PIE={'banco_patito_meson':120,'banco_patito_cajero':60,'banco_patito_pendon':66,'banco_patito_planta':54,'banco_patito_sillas':31,'banco_patito_separafila':26}
# gente del juego: personaje, columna, fila de la hoja, centro x, pies y
G=[('banquera_nelda',274,128),('banquero_ivan',366,128),('banquero_osvaldo',452,128),('banquera_ruth',140,128),('guardia_banco',214,254)]
def muestra(ruta):
    e=S['banco_patito_fondo'].copy(); L=[]
    for n,x,y in M: L.append((y,S[n],x,y-PIE[n]))
    for n,x,y in G:
        h=Image.open(f'Reports/Dispatch/arte/personal/listo/{n}.png').convert('RGBA').crop((0,0,128,128))
        h=h.resize((40,40),Image.LANCZOS); L.append((y,h,x-20,y-39))
    for y,i,x,t in sorted(L,key=lambda q:q[0]): 
        z=Image.new('RGBA',e.size,(0,0,0,0)); z.paste(i,(x,t)); e=Image.alpha_composite(e,z)
    e=e.convert('RGB').resize((W*3,H*3),0); e.save(ruta)
muestra('Reports/QA_Capturas/16_banco_patito_interior.png')
print({n:i.size for n,i in S.items()})
