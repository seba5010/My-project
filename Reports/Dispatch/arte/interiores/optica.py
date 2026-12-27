# Óptica Ojo al Charqui: tableros con lentes, espejo, vitrinas de vidrio iluminadas. 14 x 11 casillas.
from salon import *
S=Salon('optica_charqui','Óptica Ojo al Charqui',448,352); W,H=S.W,S.H; YM=96
TUR=['b8f0e8','6fd4c8','35aca4','1f7f7c','125456']; PIS=['f4f0e8','e6dfd2','d6ccba','bfb29c','9c8e78']; LE=['1b2028','8a4a26','c22430','2f86bf','c88a2a','6b3fa0','2c6a30','e86a9a']
def lente(f,x,y,k,cris='cfeefc'):
    f.R(x,y,x+3,y+2,k); f.R(x+6,y,x+9,y+2,k); f.R(x+1,y+1,x+2,y+1,cris); f.R(x+7,y+1,x+8,y+1,cris); f.R(x+4,y,x+5,y,k)
def fondo():
    f=Fa(W,H,71)
    for y in range(YM,H-14):
        for x in range(8,W-8):
            u,v=(x-8)//24,(y-YM)//24; a,b=(x-8)%24,(y-YM)%24; random.seed(u*37+v*91); k=random.uniform(-.06,.06); random.seed(x*7919+y*104729)
            t=.20+k+.12*(y-YM)/240+r(.02)+(.30 if a==0 or b==0 else -.08 if a==1 or b==1 else 0)
            for lx,ly in ((110,235),(224,235),(338,235),(224,300)):
                d=((x-lx)/46)**2+((y-ly)/16)**2
                if d<1: t-=.2*(1-d)
            f.px(x,y,ramp(PIS,t))
    f.G(8,8,439,YM-6,BLA,.06,.18,.18,.010)
    for x in range(8,440):
        for j,k in enumerate((0,.05,.35,.7)): f.px(x,6+j,ramp(BLA,k))
        for j in range(4): f.px(x,76+j,ramp(TUR,.3+.2*j))
        for j in range(5): f.px(x,YM-5+j,ramp(TUR,.45+.12*j))
    oscuro(f,8,439,10,9,.80); oscuro(f,8,439,YM,8,.62)
    # rotulo de letras corporeas
    grande(f,'OJO AL CHARQUI',224-f.ancho('OJO AL CHARQUI'),11,TUR[1:4],TUR[4]); 
    for cx in (64,384):                                          # ojo con lentes, emblema propio
        disco(f,cx,19,11,7,lambda x,y,d: TUR[3] if d>.76 else 'ffffff'); disco(f,cx,19,4.4,4.8,lambda x,y,d: ramp(TUR,.3+.5*d)); disco(f,cx,19,2,2.2,lambda x,y,d:NEG[3]); f.px(cx-1,17,'ffffff'); [f.R(cx-9+q*6,8+abs(q-1),cx-8+q*6,10+abs(q-1),TUR[3]) for q in range(4)]
    # tableros con lentes, espejos con marco de madera y afiche
    def tablero(x0,x1,y0,y1):
        caja(f,x0,y0,x1,y1,PINO,.18,.3,.3); f.G(x0+3,y0+3,x1-3,y1-3,CRE,.05,.15,.2); f.R(x0+3,y0+3,x1-3,y0+3,CRE[4]); 
        for y in range(y0+6,y1-6,7):
            for x in range(x0+6,x1-12,14): lente(f,x,y,random.choice(LE),random.choice(('cfeefc','cfeefc','4a5058','a06a3a'))); [f.mul(x+q,y+3,.8) for q in range(10)]
        for x in range(x0+1,x1+2): f.mul(x,y1+1,.76); f.mul(x,y1+2,.88)
    tablero(28,104,31,73); tablero(152,242,31,73); tablero(344,420,31,73)
    for x0,x1 in ((112,144),(306,336)):
        caja(f,x0,31,x1,72,NOG,.18,.3,.3)
        for y in range(34,70):
            for x in range(x0+3,x1-2): f.px(x,y,ramp(['f4fbff','cfe6f0','a4c8d8','86aec2'],.1+.5*(y-34)/36+(-.25 if (x+y)%26<5 else 0)+(-.15 if (x+y)%26==8 else 0)))
        [f.mul(x,73,.76) for x in range(x0+1,x1+2)]
    f.R(252,31,298,72,TUR[3]); f.R(253,32,297,71,'fffaf0')       # cartel de letras para medir la vista
    for t,y,F,e in (('E',34,L5,2),('F P',51,L5,1),('T O Z',60,L3,1),('L P E D',66,L3,1)):
        w=f.ancho(t,F)*e
        if e==2: grande(f,t,275-w//2,y,[NEG[2]]*3,NEG[4],F,2)
        else: f.txt(t,275-w//2,y,NEG[2],None,F)
    # focos de riel
    f.R(20,28,428,29,MET[3]) if 0 else None
    # vitrina alta con luz roja (como la de la foto) y mueble de atras con cajas
    caja(f,16,44,52-0,YM+4,NOG,.2,.3,.3) if 0 else None
    for x0,x1 in ((60,392),):
        caja(f,x0,82,x1,YM+3,BLA,.12,.25,.3); f.R(x0,82,x1,83,'ffffff')
        for x in range(x0+8,x1-8,40): f.R(x+36,86,x+36,YM+1,BLA[4]); f.R(x+16,90,x+22,91,MET[3])
        for x in range(x0+6,x1-14,18):
            t=random.randint(0,3)
            if t==0: ks=random.choice(('2f86bf','c22430','35aca4','f0ae2a')); f.R(x,75,x+11,82,ks); f.R(x,75,x+11,75,'ffffff'); f.R(x+2,78,x+9,80,'fffaf0')
            elif t==1: f.R(x+2,72,x+7,82,'cfeefc'); f.R(x+2,70,x+7,72,'2f86bf'); f.R(x+3,75,x+6,79,'ffffff'); f.px(x+2,74,'ffffff')
            elif t==2: disco(f,x+6,75,4.5,5,lambda X,Y,d: ramp(['e8c8a8','c89a78','8a6248'],.1+.6*d)); lente(f,x+1,73,random.choice(LE),'4a5058'); f.R(x+4,79,x+8,82,'c89a78')
            else: f.R(x,79,x+12,82,'1b2028'); f.R(x+1,78,x+11,79,'8a4a26'); f.R(x,82,x+12,82,'0e1014')
    [f.mul(x,YM+4+j,.62+.1*j) for x in range(60,395) for j in range(3)]
    # bordes, ventanal de entrada
    for y in range(H):
        for i in range(8): f.px(i,y,ramp(TUR,.45+.05*i)); f.px(W-8+i,y,ramp(TUR,.95-.05*i))
        f.px(7,y,'ffffff'); f.px(W-8,y,TUR[4])
    for y in range(YM,H-16):
        for j in range(7): f.mul(8+j,y,.80+.028*j)
    for x in range(W):
        for y in range(0,6): f.px(x,y,ramp(TUR,.55+.07*y))
        for y in range(H-16,H): f.px(x,y,ramp(TUR,.35+.035*(y-H+16)+r(.01)))
        f.px(x,H-16,'ffffff'); f.px(x,H-15,TUR[3])
    for a,b in ((22,176),(272,426)):
        f.R(a,H-18,b,H-1,MET[4]); f.R(a,H-18,b,H-18,MET[0]); f.vidrio(a+2,H-15,b-2,H-3,.12,0)
        for x in range(a+2,b,38): f.R(x,H-17,x+1,H-1,MET[2]); [f.px(x+12+k,H-4-k,'e8f6fd') for k in range(9)]
    f.R(182,H-20,266,H-1,MET[3]); f.R(182,H-20,266,H-20,MET[0]); 
    for y in range(H-17,H):
        for x in range(187,262): f.px(x,y,ramp(['eaf6fb','c4e2ee','9cc6da'],.15+.03*(y-H+18)))
    f.R(223,H-18,225,H-1,MET[2]); f.R(219,H-13,220,H-4,NEG[2]); f.R(228,H-13,229,H-4,NEG[2]); [f.px(196+k,H-3-k,'ffffff') for k in range(11)]; [f.px(238+k,H-3-k,'ffffff') for k in range(11)]
    for y in range(H-42,H-21):
        for x in range(158,291):
            b=min(x-158,290-x,y-H+42,H-22-y); f.px(x,y,ramp(TUR[2:],.3+r(.1)+.2*((x+y)%2)) if b>2 else c('ffffff' if b==1 else TUR[4]))
    f.txt('OJO AL CHARQUI',224-f.ancho('OJO AL CHARQUI')//2,H-36,['ffffff','e6f8f4','b8f0e8'],'0a3236'); [f.mul(x,H-21,.7) for x in range(158,291)]
    return f
def vitrina():                                                  # dos vitrinas con luz por dentro
    f=Fa(248,72,8); by=67; suelo(f,2,244,by,4,125)
    for n,(a,b) in enumerate(((2,122),(124,244))):
        caja(f,a,14,b,by,NOG,.18,.25,.35)
        for y in range(17,54):
            for x in range(a+3,b-2):
                if y<27: k=ramp(['ffffff','e4f4fa','c4e0ec'],.1+.05*(y-17)+.2*(x-a)/120)
                else: k=ramp(['fff6e0','f0dcb8','c8a878'],.05+.25*((y-27)%14)/14+.1*(y-27)/27)
                f.px(x,y,k)
        for y0 in (39,52): f.R(a+3,y0,b-3,y0+1,MET[1]); f.R(a+3,y0+2 if y0<50 else y0+1,b-3,y0+2 if y0<50 else y0+1,MET[3])
        f.R(a+3,27,b-3,27,MET[2]); f.R(a+3,28,b-3,28,'ffffff')
        for y0 in (34,47):
            for x in range(a+8,b-14,15):
                if (x//15+y0)%4==0: f.R(x,y0,x+10,y0+4,random.choice(('c22430','2f86bf','35aca4','1b2028'))); f.R(x,y0,x+10,y0,'ffffff'); f.R(x,y0+2,x+10,y0+2,'0e1014')
                else: lente(f,x,y0+1,random.choice(LE)); f.R(x+1,y0+4,x+8,y0+4,'a89060')
        for k in range(24):
            for q in (0,1,2,9): f.px(a+26+k+q,51-k,mez(f.P[a+26+k+q,51-k],(255,255,255),.45)); f.px(a+76+k+q,51-k,mez(f.P[a+76+k+q,51-k],(255,255,255),.30))
        f.R(a+8,58,b-8,59,NOG[4]); f.R(a+8,60,b-8,60,NOG[1]); f.R(a,by-3,b,by,NOG[5])
    # encima: exhibidor giratorio, espejo de mesa, pantalla y caja de panos
    f.R(24,2,25,22,MET[2]); [lente(f,20-1,4+q*5,LE[q]) for q in range(4)]; f.R(18,22,31,24,NEG[2])
    disco(f,64,10,8,9,lambda x,y,d: NOG[2] if d>.74 else ramp(['f4fbff','cfe6f0','a4c8d8'],.2+.4*d-(.2 if (x+y)%9<2 else 0))); f.R(62,19,66,23,NOG[3]); f.R(58,23,70,24,NOG[2])
    caja(f,150,4,178,20,NEG,.15,.3,.3); f.R(152,6,176,17,'5bb6e0'); f.R(154,8,166,8,'ffffff'); f.R(154,10,172,10,'d8f0fc'); f.R(154,12,170,12,'d8f0fc'); f.R(161,20,167,22,NEG[2]); f.R(156,22,172,24,NEG[1])
    f.R(204,17,222,24,'35aca4'); f.R(204,17,222,17,'b8f0e8'); f.R(208,14,218,17,'ffffff')
    return f,by,(2,244,26)
def torre():                                                    # vitrina alta giratoria iluminada
    f=Fa(46,96,4); by=91; suelo(f,4,41,by,4,120); caja(f,3,6,42,by,NOG,.18,.3,.3); f.R(3,3,42,8,NOG[2]); f.R(3,3,42,3,NOG[0])
    for y in range(12,78):
        for x in range(6,40): f.px(x,y,ramp(['ffd8d0','f0988c','b04a48'],.08+.4*((y-12)%16)/16+.15*(x-6)/34))
    for q in range(4):
        y=27+q*16; f.R(6,y,39,y+1,MET[1]); f.R(6,y+2,39,y+2,MET[3]); [lente(f,x,y-5,LE[(q*2+i)%8]) for i,x in enumerate((9,25))]
    for k in range(30):
        for q in (0,1,7): f.px(9+k+q if 9+k+q<40 else 39,74-k,mez(f.P[min(39,9+k+q),74-k],(255,255,255),.4))
    f.R(3,80,42,81,NOG[4]); return f,by,(3,42,14)
def probador():                                                 # sillon con equipo para examinar la vista
    f=Fa(64,74,4); by=69; suelo(f,6,56,by-1,5,120)
    f.R(26,56,31,by-3,MET[2]); f.R(26,56,26,by-3,MET[0]); disco(f,29,by-3,13,3.4,lambda x,y,d: ramp(MET,.15+.03*(x-16)))
    caja(f,14,14,42,44,TUR,.2,.3,.3); f.G(20,6,36,16,TUR,.12,.3,.3); f.R(20,6,36,6,TUR[0]); f.G(11,42,45,54,TUR,.16,.25,.3); f.R(11,42,45,42,TUR[0]); f.R(11,55,45,56,NEG[2])
    f.R(8,34,12,44,NEG[1]); f.R(44,34,48,44,NEG[2]); f.R(56,8,58,by-3,MET[2]); f.R(56,8,56,by-3,MET[0]); f.R(36,20,58,22,MET[2]); f.R(36,20,58,20,MET[0]); disco(f,57,by-3,6,2.4,lambda x,y,d:NEG[1])
    f.G(24,17,42,27,NEG,.15,.3,.3); f.R(24,17,42,17,NEG[0]); disco(f,29,22,3.2,3.4,lambda x,y,d:'9fe0f4' if d<.6 else MET[1]); disco(f,38,22,3.2,3.4,lambda x,y,d:'9fe0f4' if d<.6 else MET[1]); return f,by,(11,58,14)
S.fondo(fondo()); S.pieza('vitrina',vitrina()); S.pieza('torre',torre()); S.pieza('probador',probador()); S.pieza('maceta',maceta(BLA,None,1.05,8,TUR[2]))
for k in ('sur','este'): S.pieza('silla_'+k,silla(TUR+['0a3236'],k,BLA,5))
S.pon('vitrina',100,166); S.pon('torre',14,150); S.pon('torre',388,150); S.pon('probador',344,250)
for x in (30,64,98): S.pon('silla_sur',x,230)
S.pon('maceta',12,328); S.pon('maceta',396,328)
S.gente('optica_ximena',250,122); S.gente('conny',224,262,3,'arriba',1)
S.muro(0,0,448,104); S.muro(0,0,8,352); S.muro(440,0,448,352); S.muro(0,334,182,352); S.muro(266,334,448,352)
S.ent=(224,312); S.sal=(187,336,261,352)
S.punto('meson',250,182,'Pase a probarse los que quiera. ¡Ojo al charqui con la vista!','Hablar'); S.punto('probador',372,262,'La letra de arriba es una E. ¿La ves?','Mirar')
S.guarda('Reports/QA_Capturas/interiores/35_optica_charqui.png')
