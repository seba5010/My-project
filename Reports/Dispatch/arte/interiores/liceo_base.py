# Liceo El Despertar: patio con pabellones de dos pisos, pilares celestes, corredor alto y taller de mecanica bajo toldo. Dibujado desde cero mirando las fotos.
from municipio import *
CRE_=['fffbea','f6ecca','e6d4a2','c8b27a','9c8654','665634']; CELE=['d4f2ff','98d4f0','5ca8d4','3a7eae','245a80','143850']; VDE=['b8f0c8','6cc890','3e9a64','246c44','124628','08281a']
ROSA_=['f4dce8','dcb8cc','bc92aa','967084','6c4e60','44303e']; HOR=['dcd8d0','c2bcb2','a49e94','868076','686258','48443c']; ACE=['f4f7f9','ccd4da','98a4ae','68747e','404a54','20262c']
MAD=['f0c88c','cc9654','a06c34','744a20','4c2e12','2c1a08']
def tallado(f,cx,y,ts,w):                                       # letrero de madera tallada, como el de la entrada
    h=8+len(ts)*9; vetas(f,cx-w//2,y,cx+w//2,y+h,MAD,9,.16); [f.px(x,q,MAD[4]) for x in range(cx-w//2,cx+w//2+1) for q in (y,y+h)]; [f.px(q,j,MAD[4]) for j in range(y,y+h) for q in (cx-w//2,cx+w//2)]
    for i,t in enumerate(ts): a=f.ancho(t,L3)//2; f.txt(t,cx-a,y+5+i*9,MAD[5],None,L3)
    [f.mul(x,y+h+1+j,.68+.1*j) for x in range(cx-w//2+1,cx+w//2+2) for j in range(3)]
def puerta_vid(f,x0,YM,w=52,h=74):                              # doble de madera barnizada con cuadricula vidriada
    y0=YM-h; f.G(x0-5,y0-5,x0+w+5,YM-1,MAD,.45,.1,.2)
    for y in range(y0,YM):
        for x in range(x0,x0+w+1):
            u=(x-x0)%(w//2+1); v=y-y0; q=3<u<w//2-3
            if q and 4<v<44: g=(u-4)%7==6 or (v-5)%10==9; f.px(x,y,ramp(MAD,.25+r(.03)) if g else ramp(['fff2c4','e8d49a','a8a880','6a7a78'],.12+.8*(v-5)/40+(-.16 if (x+y)%23<4 else 0)+r(.03)))
            else: f.px(x,y,ramp(MAD,.22+.08*math.sin(y*.5+x*.13)+(.38 if u in(0,w//2) else .2 if q and v in(48,h-8) else 0)+r(.04)))
    [mancha(f,x0+w//2+s*4,y0+46,1.8,2.2,lambda a:1,ORO) for s in (-1,1)]; [f.mul(x0+w+6+j,y,.75+.1*j) for y in range(y0,YM) for j in range(2)]
def liceo():
    W,H,YM=800,544,220; S,f=base('liceo_despertar','Liceo El Despertar',W,H,YM,('liso',HOR,None,48)); CX=W//2
    # patio: pastelones de hormigon con juntas de pasto, hojas caidas
    for y in range(YM,H-14):
        for x in range(8,W-8):
            fila=(y-YM)//44; u,v=(x-8+(fila%2)*33)%66,(y-YM)%44; g=((x-8+(fila%2)*33)//66*13+fila*7)%9*.012
            t=.16+g+.10*(y-YM)/(H-YM)+.05*math.sin(x*.027-y*.03)+r(.045); f.px(x,y,ramp(HOR,t+(.44 if u==0 or v==0 else -.08 if u==1 or v==1 else 0)))
            if (u in(0,65) or v in(0,43)) and random.random()<.10: f.px(x,y,VER[random.randint(1,4)])
    for _ in range(170):
        x,y=random.randint(14,W-16),random.randint(YM+8,H-22); k=random.choice(('e8a03a','c8682a','a8b440','d8c04a')); f.px(x,y,k); f.px(x+1,y,k); f.px(x+random.choice((0,1)),y+1,'8a5a28')
    # corredor techado de baldosa verde agua delante del pabellon
    for y in range(YM,YM+34):
        for x in range(8,W-8): i,j=(x-8)%17,(y-YM)%17; f.px(x,y,ramp(['cfe6dc','a4c8ba','7aa494','567c6e'],.18+.012*(y-YM)+(.35 if i==0 or j==0 else .10 if ((x-8)//17+(y-YM)//17)%2 else 0)+r(.04)))
    for x in range(8,W-8): [f.px(x,YM+34+j,ramp(CRE_,.08+.16*j+r(.03))) for j in range(4)]; f.mul(x,YM+38,.62); f.mul(x,YM+39,.80)
    # muro crema, dos pisos
    f.G(8,22,W-9,YM-1,CRE_,.10,.10,.22,.03); [f.mul(random.randint(9,W-10),random.randint(24,YM-2),random.choice((.94,1.04))) for _ in range(5200)]
    for y in range(22):
        for x in range(W): f.px(x,y,ramp(ZN2,.18+.42*abs((x%11)/11-.4)+.02*y) if y<13 else ramp(ROSA_,.10+.08*(y-13)+r(.03)))
    # segundo piso: salas con cortina verde lima, corredor con baranda celeste
    for i,x0 in enumerate(range(39,W-60,94)):
        x1=x0+70; f.R(x0-3,33,x1+3,83,FIE[2])
        for y in range(36,81):
            for x in range(x0,x1+1): f.px(x,y,ramp(VDR,.14+.6*(y-36)/45+(-.22 if (x-y+x0)%61<9 else 0)+r(.02)))
        for q in range(3):
            X=x0+q*24; 
            if (q*2+i)%3!=2: cortina(f,X+2,36,60+(q*7+i*5)%15,['e8ff9a','c0e858','94bc34','668a1e','42600e'],20)
            f.R(X+22,36,X+23,80,FIE[1])
        f.R(x0,57,x1,58,FIE[1]); [linea(f,x0+4+q*24,59,x0+18+q*24,64,FIE[1]) for q in range(3)]
    for y in range(88,104): [f.px(x,y,ramp(HOR,.05+.045*(y-88)+r(.03))) for x in range(8,W-8)]     # losa del corredor alto
    f.R(8,88,W-9,88,'ffffff'); f.R(8,103,W-9,103,HOR[5]); oscuro(f,8,W-9,104,16,.50)
    for y in (66,76): f.R(8,y,W-9,y+1,CELE[1]); f.R(8,y+2,W-9,y+2,CELE[4])
    for x in range(12,W-10,8): f.R(x,68,x,87,CELE[2]); f.px(x,68,CELE[0])
    # primer piso: salas, direccion y zocalo de colores
    for x in range(8,W-8): k=(VDE,CELE,P('naranja'))[(x-8)//268%3]; [f.px(x,YM-26+j,ramp(k,.16+.018*j+r(.03))) for j in range(26)]; f.px(x,YM-27,k[0]); f.px(x,YM-28,CRE_[3])
    puerta_vid(f,235,YM); puerta_vid(f,519,YM); tallado(f,262,120,('DIRECCION',),66); tallado(f,546,120,('INSPECTORIA',),66)
    for i,x0 in enumerate((39,133,603,697)):                # ventanas de sala con gente trabajando
        x1=x0+74; f.R(x0-4,118,x1+4,184,MAD[3]); f.R(x0-4,118,x1+4,118,MAD[0])
        for y in range(122,181):
            for x in range(x0,x1+1): f.px(x,y,ramp(['fff4c8','f0dc9c','c0a468','806a40'],.14+.5*(y-122)/59+r(.02)))
        f.G(x0+10,128,x0+62,152,['3a7a5a','24583e','143826'],.1,.3,.3); f.R(x0+9,152,x0+63,153,MAD[1]); t=('MATEMATICA','HISTORIA','LENGUAJE','CIENCIAS')[i]; f.txt(t,x0+36-f.ancho(t,L3)//2,132,'f4fff4',None,L3); [f.R(x0+14,141+q*4,x0+50-(q*11+i*5)%19,141+q*4,'9cd0b0') for q in range(3)]
        for q in range(3):                                     # cabezas y hombros de estudiantes de espalda
            X=x0+14+q*23; k=(['4a3020','2c1a10','160c06'],['8a5a30','5e3a1c','38200e'],['2a2628','161416','080708'])[(q+i)%3]
            mancha(f,X,176,9,7,lambda a:1-.1*(math.sin(a)>.4),CELE[1:]+[CELE[5]],a=.4); mancha(f,X,166,5,6,lambda a,s=q:.92+.10*math.sin(a*5+s),k,a=.25)
        f.R(x0,150,x1,151,MAD[2]) if 0 else None; [f.R(X,122,X+1,180,MAD[2]) for X in (x0+24,x0+49)]; [f.px(X,Y,mez(f.P[X,Y],(255,255,255),.26)) for X in range(x0,x1) for Y in range(122,180) if (X+Y)%41<5]
        f.R(x0-6,185,x1+6,187,CRE_[0]); f.R(x0-6,188,x1+6,188,CRE_[4])
    tallado(f,357,132,('DESPERTAR','ES APRENDER'),74); f.G(357-34,176,357+34,YM-30,MAD,.4,.2,.2); caja(f,414,124,486,184,MAD,.2,.3,.3); f.G(417,127,483,181,['f0d8a4','d4b478','b08c50'],.1,.2,.2,.05); [(f.R(a+1,b+1,a+w+1,b+h+1,'8a6430'),f.R(a,b,a+w,b+h,k[0]),[f.R(a+2,b+q,a+w-2-q%4,b+q,k[2]) for q in range(3,h-1,3)]) for a,b,w,h,k in ((420,130,16,13,BLA),(440,129,12,17,VDE),(456,131,24,11,P('oro')),(421,148,14,18,P('rosa')),(439,150,20,12,BLA),(463,147,16,20,CELE),(424,170,22,8,P('naranja')),(450,166,10,12,BLA))]
    for q in range(4):                                          # copas en su repisa
        x=357-26+q*17; f.R(x-3,188,x+3,190,NOG[3]); f.R(x-1,184,x,187,ORO[2]); mancha(f,x-.5,180,4.2,4.6,lambda a:1-.55*(math.sin(a)<-.72),(ORO,GRI_,BRO,ORO)[q],a=.2,k=.5); [f.px(x-.5+s*5,179,ORO[2]) for s in (-1,1)] if 0 else [f.px(x+s*5,179,ORO[2]) for s in (-1,1)]
    # pilares celestes
    for x in range(22,W-14,94):
        for y in range(22,YM+30): [f.px(x+i,y,ramp(CELE,.06+.80*(i/8)**1.2+(.08 if y%52==0 else 0)+r(.025))) for i in range(9)]
        f.R(x-1,YM+26,x+9,YM+30,CELE[3]); [f.mul(x+9+j,y,.76+.06*j) for y in range(104,YM+30) for j in range(4)]; [f.mul(x-1+q,YM+31,.66) for q in range(12)]
    for x0,t,k in ((62,'ANIVERSARIO DEL LICEO',VDE),(598,'ALIANZA NARANJA',P('naranja'))):                      # lienzos amarrados a la baranda
        w=f.ancho(t)+18
        for x in range(x0,x0+w): o=round(1.5*math.sin((x-x0)/w*math.pi)+.6*math.sin(x/9)); [f.px(x,69+o+j,ramp(k,.12+.022*j+.10*math.sin(x/9)+r(.02))) for j in range(17)]
        f.txt(t,x0+9,75,'ffffff',k[-1]); [linea(f,x0+s,69,x0+s+(-3 if s==0 else 3),66,BLA[1]) for s in (0,w-1)]
    disco(f,CX+3,46,13,13,lambda X,Y,d: ramp(MAD,.2+.4*d) if d>.80 else 'fffdf4' if d<.8 else None); [linea(f,CX+3,46,CX+3+a,46+b,NEG[2],1) for a,b in ((0,-8),(5,3))]; [f.px(round(CX+3+8.6*math.cos(math.radians(q))),round(46+8.6*math.sin(math.radians(q))),NEG[2]) for q in range(0,360,30)]
    # escenario de sombra del toldo y huella de grasa del taller
    TX0,TX1,TY=W-316,W-34,H-206
    for _ in range(16): a,b,q=random.randint(TX0+30,TX1-30),random.randint(H-120,H-46),random.uniform(5,15); [f.mul(X,Y,.80) for X in range(int(a-q),int(a+q)) for Y in range(int(b-q*.5),int(b+q*.5)) if ((X-a)/q)**2+((Y-b)/(q*.5))**2<.75+.25*math.sin(X*.7+Y)]
    charco(f,TX0+10,TX1-10,H-142,H-40,.80)
    cierra(f,YM,ROSA_,'BIENVENIDOS','verde',ROSA_[1],ROSA_); S.fondo(f)
    def toldo():                                                # toldo azul de patas plegables, con caida en ondas
        w=TX1-TX0; g=Fa(w+8,176,4); by=170
        for x in (10,w-8): suelo(g,x-4,x+10,by-1,3,120); [g.px(x+i,y,ramp(ACE,.05+.22*i)) for y in range(36,by) for i in range(4)]; g.R(x-2,by-3,x+6,by-1,NEG[2])
        for x in range(2,w+6):
            u=(x-2)/(w+4); top=round(20-18*math.sin(u*math.pi)**.55); 
            for y in range(top,34): g.px(x,y,ramp(AZU,.10+.50*(y-top)/(34-top+1)+.18*abs(u-.5)+(.26 if abs(u-.5)<.004 or abs(abs(u-.5)-.27)<.004 else 0)+.05*math.sin(x*.3+y*.2)+r(.03)))
            o=round(4+3.4*math.sin(x/8.4)); [g.px(x,34+j,ramp(AZU,.34+.05*j+.16*math.sin(x/8.4+1)+r(.03))) for j in range(9+o)]; g.px(x,43+o,'ffffff'); g.px(x,34,AZU[4])
        t='TALLER DE MECANICA'; a=g.ancho(t)//2; g.txt(t,w//2-a+3,36,'ffffff',AZU[5]); return g,by,None
    def motor(n):                                               # motor abierto sobre meson, con piezas, llaves y trapo
        g=Fa(112,74,n); by=69; suelo(g,5,106,by-1,5,125)
        for x in (9,99): linea(g,x,38,x,by-1,ACE[3],4); linea(g,x+3,38,x+3,by-1,ACE[4],1)
        linea(g,12,by-14,100,by-14,ACE[3],2); vetas(g,3,33,108,40,MAD,9,.18); [g.px(x,33,MAD[0]) for x in range(3,109)]; g.R(3,41,108,42,MAD[4])
        for y in range(9,33):                                   # block con aletas
            for x in range(20,68): d=abs((x-44)/24)**3; 
            for x in range(20,68):
                if y>=9+abs(((x-20)%12)-6)*.35: g.px(x,y,ramp(ACE,.20+.30*(x-20)/48+.16*(y-9)/24+(.24 if (y-9)%5==4 else 0)+(.12 if (x-20)%12 in(0,11) else 0)+r(.05)))
        for q in range(4): cx=26+q*12; disco(g,cx,10,4.6,2.6,lambda X,Y,d: ramp(ACE,.05+.2*d) if d>.62 else NEG[3 if n%2 else 2])
        mancha(g,17,22,7,8,lambda a:.94+.06*math.cos(a*10),['ffb090','e0503a','a82a24','6a1616','3a0a0a'],a=.28); disco(g,17,22,3,3.4,lambda X,Y,d:ramp(ACE,.1+.6*d)); [linea(g,68,14+q*5,76,18+q*4,ACE[2+q%2],2) for q in range(3)]
        for a in range(0,360,40): t=math.radians(a); g.px(round(17+5*math.cos(t)),round(22+5.6*math.sin(t)),ACE[0])
        linea(g,82,30,98,25,ACE[1],2); mancha(g,99,24.6,3.2,2.8,lambda a:.7+.3*(abs(a)>.7),ACE,a=.2); mancha(g,86,20,5,5,lambda a:.80+.20*(math.cos(a*8)>0),ACE,a=.3); g.R(86,20,87,21,NEG[2]) # llave y engranaje
        for x in range(72,96): o=round(1.4*math.sin(x/3)); [g.px(x,33+j+o,ramp(['ffd0c0','e87a6a','b8463c','7c2420'],.2+.12*j+.2*math.sin(x/2.2)+r(.05))) for j in range(4+(x*7)%3)]
        return g,by,(6,106,16)
    def tarros():
        g=Fa(56,64,6); by=58; suelo(g,4,52,by-1,4,120); mancha(g,36,by-10,13,16,lambda a:.92+.05*math.sin(a*9),NEG,a=.34); disco(g,36,by-10,6,8,lambda X,Y,d:ramp(ACE,.1+.6*d) if d>.35 else NEG[3]); [linea(g,round(36+9*math.cos(a)),round(by-10+11*math.sin(a)),round(36+12*math.cos(a+.1)),round(by-10+15*math.sin(a+.1)),NEG[3],1) for a in [k*math.pi/9 for k in range(18)]]
        [g.px(x,y,ramp(ROJ,.10+.6*((x-6)/19)**1.2+(.30 if y in(by-24,by-12) else 0)+r(.03))) for y in range(by-34,by) for x in range(6,26)]; disco(g,15.5,by-34,10,3.4,lambda X,Y,d: ramp(ROJ,.05+.4*d) if d>.7 else '2a1a18'); g.R(9,by-22,21,by-15,'fff2d0'); g.txt('OIL',10,by-21,ROJ[3],None,L3) if 0 else g.R(11,by-19,19,by-18,ROJ[2]); return g,by,(6,48,12)
    def mesa_patio():                                           # mesa de cemento con ajedrez y pisos redondos
        g=Fa(88,58,3); by=52; suelo(g,10,78,by-2,6,120)
        for x in (12,76): mancha(g,x,by-8,9,5,lambda a:.96+.04*math.sin(a*4),HOR,a=.18); [g.px(x+e,by-6+j,ramp(HOR,.4+.05*e+.06*j+r(.04))) for e in range(-5,6) for j in range(7)]; mancha(g,x,by-9,9,4.4,lambda a:.97+.03*math.sin(a*4),HOR,a=.14)
        [g.px(44+e,24+j,ramp(HOR,.42+.035*e+.012*j+r(.04))) for j in range(26) for e in range(-8,9)]; mancha(g,44,20,31,13,lambda a:.98+.02*math.sin(a*7),HOR,a=.18,k=.25); [g.px(x,33+q,ramp(HOR,.62+.1*q)) for x in range(18,71) for q in range(2) if g.im.getpixel((x,32))[3]]
        for i in range(8):
            for j in range(4): X,Y=28+i*4+(3-j),13+j*4; g.R(X,Y,X+3,Y+3,('fff8e4','5a3a24')[(i+j)%2])
        for x,y,k in ((33,14,BLA),(41,19,BLA),(53,16,MAD),(48,23,MAD)): mancha(g,x,y-1,2,3,lambda a:1,k,a=.2)
        return g,by,(10,78,18)
    def bici():
        g=Fa(76,52,5); by=46; suelo(g,8,68,by-1,3,110)
        for cx in (17,57):
            for a in range(0,720,3): t=math.radians(a/2); g.px(round(cx+12*math.cos(t)),round(33+12*math.sin(t)),NEG[2]); g.px(round(cx+11*math.cos(t)),round(33+11*math.sin(t)),ACE[1])
            [linea(g,cx,33,round(cx+10*math.cos(k*math.pi/5)),round(33+10*math.sin(k*math.pi/5)),ACE[2]) for k in range(10)]; mancha(g,cx,33,2,2,lambda a:1,ACE)
        [linea(g,*q,VDE[2],2) for q in ((17,33,28,17),(28,17,50,16),(28,17,35,34),(35,34,51,17),(17,33,35,34))]; linea(g,50,10,57,33,ACE[2],2); linea(g,47,9,55,8,NEG[1],2); linea(g,28,17,26,12,ACE[2],2); mancha(g,25,11,6,2.4,lambda a:1-.2*(math.cos(a)>.7),NEG,a=.3); mancha(g,35,34,3.4,3.4,lambda a:.8+.2*(math.cos(a*8)>0),ACE); return g,by,(8,68,8)
    for n,t in (('toldo',toldo()),('motor1',motor(1)),('motor2',motor(2)),('tarros',tarros()),('mesa_ajedrez',mesa_patio()),('bici',bici()),('pimiento',arbol(VER,('ff9a8a','e8504a'),6,1.1,128)),('jacaranda',arbol(VER,('d8b8ff','9a70d8'),11,1.0,122)),('banca',banca_plaza()),('mastil_chile',mastil(1)),('flores',rosal(['fff2a8','ffd040','e8a020','a86a10'],4))): S.pieza(n,t)
    S.pon('pimiento',26,H-150); S.pon('jacaranda',250,H-74); S.pon('mastil_chile',CX-22,YM+96); S.pon('banca',150,YM+92); S.pon('mesa_ajedrez',150,H-62); S.pon('banca',28,H-44); S.pon('bici',W-172,YM+92)
    S.pon('bici',W-110,YM+98); S.pon('flores',CX+60,YM+66); S.pon('flores',CX-136,YM+66); S.pon('motor1',TX0+26,H-86); S.pon('motor2',TX0+154,H-62); S.pon('tarros',TX1-54,H-104); S.pon('toldo',TX0-4,H-34)
    S.gente('profesora',CX+34,YM+118); S.punto('profesora',CX+34,YM+118,'Aquí se estudia, se conversa y se despierta. En ese orden... casi siempre.','Hablar'); S.gente('profesor_taller',TX0+138,H-104); S.punto('taller',TX0+138,H-50,'Este motor no partía desde 1998. Hoy tampoco partió, pero quedó limpiecito.','Hablar',44)
    S.punto('ajedrez',194,H-50,'La partida lleva tres recreos. Van ganando las negras.','Mirar'); S.punto('copas',357,YM+16,'Copas del liceo: cueca, ajedrez y tallarinata solidaria.','Mirar'); S.punto('direccion',262,YM+16,'DIRECCIÓN. Golpee antes de entrar.','Mirar')
    S.guarda(Q+'40_liceo.png')
if __name__=='__main__': print('version vieja: usar liceo.py')
