# Cafes y heladerias nuevas (65, 68 y 70). Dibujados desde cero mirando las fotos. Los nombres esperan el visto bueno del dueño.
from barrio import *
from tiendas_a import barril
from formas import *
NOM=dict(isolda='DOÑA ISOLDA',aroma='EL AROMA COPUCHENTO',fruta='LA FRUTA LOCA')
MIEL=['fff0b8','f6d47c','e6b450','c48c30','8e601c','5a3a10']; AZM=['8a9cd0','56689e','36467c','222e58','141c3a','0a0f22']; ROB=['d8a468','b07a42','85552a','5c3718','3a200c','221206']
VINO=['e08478','c04e4c','9c3438','74222a','4c141c','2c0a10']; CANA=['fbe8b4','e2c27c','bc9450','8e6a34','5e4420','382810']; RFR=['ffb0a4','f0504a','d02430','9c1424','660c18','380610']
def bombillas(f,x,y,s=1):                                       # lampara de fierro dorado con brazos y ampolletas
    f.R(x,0,x,y,ORO[3]); disco(f,x,2,4,2,lambda X,Y,d:ORO[2])
    for i,(a,b) in enumerate(((-24,-5),(22,-3),(-14,9),(18,10),(3,16))):
        a*=s; linea(f,x,y,x+a,y+b,ORO[1 if i%2 else 2],1); X,Y=x+a,y+b
        for yy in range(Y-9,Y+10):
            for xx in range(X-9,X+10):
                d=math.hypot(xx-X,yy-Y)/9
                if d<1 and 0<=xx<f.W and 0<=yy<f.H: f.px(xx,yy,mez(f.P[xx,yy],(255,238,170),.42*(1-d)))
        disco(f,X,Y,2.6,2.6,lambda q,w,d: ramp(['ffffff','fff2b8','ffc850'],.1+.8*d))
def cielo(f,h,ks,mold):                                          # cielo de tablas claras con moldura
    for y in range(h):
        for x in range(f.W): f.px(x,y,ramp(ks,.10+.030*y*.9+(.30 if (x+(x-f.W//2)*y//60)%13==0 else -.05 if (x+(x-f.W//2)*y//60)%13==1 else 0)+r(.03)))
    for j,k in enumerate((.05,.12,.40,.18,.55,.75)): [f.px(x,h+j,ramp(mold,k+r(.02))) for x in range(f.W)]
def ficha(w,h,fn,n,by,cj): f=Fa(w,h,n); fn(f); return f,by,cj
def mesa_redonda(ks,pata=NEG,cosas=None,seed=3,w=50):            # mesa redonda de vidrio con patas de fierro
    f=Fa(w+10,60,seed); by=54; cx=(w+10)//2; suelo(f,8,w+2,by-1,6,120)
    for a in (-14,14,-6,6): linea(f,cx+a//3,26,cx+a,by-(0 if abs(a)>8 else 4),pata[1],2)
    disco(f,cx,24,w/2,13,lambda X,Y,d: NEG[2]); disco(f,cx,21,w/2,13,lambda X,Y,d: pata[1] if d>.90 else ramp(ks,.12+.28*((X-cx)/w+(Y-21)/26+.6)+(.16 if (X*3+Y*5)%7==0 else 0)+r(.05)))
    for k in range(9): [f.px(cx-12+k+q,27-k,mez(f.P[cx-12+k+q,27-k],(255,255,255),.45)) for q in (0,1,4)]
    if cosas: cosas(f,cx,21)
    return f,by,(9,w+1,20)
def silla_fierro(ks,cara,seed=5):                                # silla de fierro o plegable, con respaldo de barras
    f=Fa(34,56,seed); by=50; suelo(f,6,27,by-1,3,110)
    for x,y in ((7,by),(25,by),(10,by-6),(22,by-6)): linea(f,x,32,x+(-1 if x<16 else 1),y,ks[3],2)
    f.G(6,26,27,33,ks,.12,.35,.35); f.R(6,26,27,26,ks[0]); f.R(6,34,27,34,ks[4])
    if cara in ('este','oeste'):
        x=6 if cara=='este' else 24; f.G(x,6,x+3,30,ks,.1,.3,.3); f.R(x,5,x+3,6,ks[0]); f.R(x+(3 if cara=='este' else 0),12,x+(3 if cara=='este' else 0),24,ks[4])
    else:
        y=6 if cara=='sur' else 16
        for x in range(6,28): t=abs(x-16.5)/11; f.R(x,y+round(4*t*t),x,y+3+round(4*t*t),ks[1 if x<16 else 2])
        [f.R(x,y+3,x+2,27,ks[1+(x>14)]) for x in (6,12,19,25)]
    return f,by,(6,27,12)
def flores(f,cx,cy):
    f.G(cx-3,cy-9,cx+3,cy,BLA,.05,.5,.3); [disco(f,cx+a,cy-11+b,2.2,2,lambda X,Y,d,k=k:ramp(P(k),.05+.5*d)) for a,b,k in ((-4,0,'rosa'),(3,-1,'blanco'),(0,-4,'oro'),(5,-4,'rosa'),(-2,3,'verde'))]
def servicio(f,cx,cy): taza(f,cx-14,cy+4,0); f.R(cx+3,cy+1,cx+13,cy+3,'ffffff'); queque(f,cx+3,cy+1,1)
def jarron(seed=9):                                              # jarron de greda con ramo grande
    f=Fa(52,74,seed); by=68; suelo(f,12,40,by-1,4,115)
    for y in range(36,by): w=6+10*math.sin((y-36)/(by-36)*2.7); [f.px(round(26+e),y,ramp(P('greda'),.12+.5*(e+w)/(2*w)+(.22 if (y*2+round(e))%9<2 and 44<y<60 else 0)+r(.03))) for e in range(-17,18) if abs(e)<=w]
    for q in range(26):
        a=random.random()*6.28; d=random.random()**.6; x,y=26+18*d*math.cos(a),24+15*d*math.sin(a); k=('verde','naranja','crema','rosa','oro')[q%5]; linea(f,26,38,round(x),round(y),VER[3]); disco(f,x,y,4.6,3.8,lambda X,Y,dd,k=k:ramp(P(k),.05+.55*dd+(.15 if X>x else 0)))
    return f,by,(12,40,12)
def isolda():
    W,H,YM=640,416,132; S,f=base('cafe_isolda','Café Doña Isolda',W,H,YM,('tabla',ROB))
    f.G(8,38,W-9,YM-8,MIEL,.10,.16,.22,.02); cielo(f,32,['fffdf2','f4ecd2','ddd0ac','b4a47c'],['fffef6','efe4c4','c4b48c','8a7a54'])
    [f.px(x,YM-10+j,ramp(NEG,.15+.08*j)) for x in range(8,W-8) for j in range(12)]
    for y in range(38,YM-10):                                    # muro izquierdo con recortes de diario
        for x in range(8,92):
            u,v=(x-8)//14,(y-38+((x-8)//14)*5)//17; i,j=(x-8)%14,(y-38+((x-8)//14)*5)%17; t=(.55 if i==0 or j==0 else .10+.05*((u*7+v*3)%6)+(.30 if j>8 and j%2 and 2<i<12 else 0)+(.42 if 2<j<8 and 2<i<12 and (u+v)%2 and (i*j)%5<2 else 0)); f.px(x,y,ramp(['f6ecd4','dccdaa','b29e78','7a6848','483a26'],t+r(.04)))
    f.R(92,38,93,YM-10,MIEL[4])
    atard=lambda x,y: f.px(x,y,ramp(['ffd890','f8a050','e06038','a83428'],(y-52)/34))
    cuadro(f,120,50,150,88,atard,VINO); [f.R(134-q,58+q*7,136+q,88,'3a1418') for q in range(5)]; f.R(135,52,135,60,'3a1418'); [f.R(x,80-x%5,x+3,88,'5a1c1c') for x in range(120,148,4)]
    for x0 in (196,214,232): caja(f,x0-2,46,x0+12,104,NEG,.3,.2,.2); [f.px(x,y,ramp(['fff6d0','ecd894','c8a860','a08040'],.15+.5*(y-48)/54+(.2 if (x-x0+y//3)%9<2 else 0))) for y in range(48,103) for x in range(x0,x0+11)]
    cuadro(f,276,52,300,84,lambda x,y: f.px(x,y,ramp(['b0dce8','6098b4','285070','102840'],.2+.5*(y-52)/32+.3*(abs((x-288)*2)<(y-52)*.7))),NEG)
    f.G(326,60,404,82,NEG,.35,.15,.2); caja(f,322,56,408,86,ORO,.4,.3,.3); f.G(326,60,404,82,NEG,.45,.1,.2,.05); f.txt(NOM['isolda'],365-f.ancho(NOM['isolda'])//2,64,'ffe9a8','2a1a08'); f.txt('CAFÉ',365-f.ancho('CAFÉ',L3)//2,74,'ff9a8a',None,L3)
    x0,x1=430,574                                                # vano ancho de marco azul hacia la segunda sala
    f.G(x0,52,x1,YM-1,MIEL,.22,.2,.2,.02); [f.px(x,y,ramp(ROB,.30+.10*((x+y)//9%2)+r(.05))) for y in range(YM-22,YM+2) for x in range(x0,x1+1)]; [f.px(x,YM-23,NEG[2]) for x in range(x0,x1+1)]
    caja(f,512,62,556,YM-14,AZM,.25,.25,.3); f.G(518,68,550,YM-15,['5a6a90','2c3858','141c34','080c1a'],.2,.3,.3); [libro(f,520+q*5,90,q) for q in range(6)]; [libro(f,520+q*5,110,q+3) for q in range(6)]; f.R(518,91,550,92,ROB[3]); f.R(518,111,550,112,ROB[3])
    cuadro(f,450,64,480,82,lambda x,y: f.px(x,y,ramp(BLA,.1+.6*((x*y)%7<2)))); sofa_atras(f,444,500,92,['c89a8a','a06a60','744440','4c2828','2c1414']); cojin(f,456,101,6,5,'oro'); cojin(f,488,101,6,5,'turq',1)
    oscuro(f,x0,x1,52,10,.62); 
    for a,b in ((x0-8,x0),(x1,x1+8)): f.G(a,44,b,YM+2,AZM,.12,.5,.2); f.R(a,44,a,YM+2,AZM[0]); f.R(b,44,b,YM+2,AZM[4])
    f.G(x0-10,42,x1+10,52,AZM,.10,.1,.5); f.R(x0-10,42,x1+10,42,AZM[0]); f.R(x0-10,53,x1+10,53,AZM[4])
    cuadro(f,598,58,620,84,lambda x,y: f.px(x,y,ramp(['f4d8a0','c88c50','7c4420'],.2+.3*math.sin(x/3)*math.cos(y/4)+.3)),NOG)
    cafetal(f,196,41,8); cafetal(f,262,41,6); [bombillas(f,x,40) for x in (170,356)]; caja(f,96,44,108,56,NEG,.3,.3,.3)
    for cx,cy in ((170,250),(356,240),(520,220)):                # charcos de luz calida
        for y in range(cy-60,cy+70):
            for x in range(cx-110,cx+111):
                d=math.hypot((x-cx)/110,(y-cy)/65)
                if d<1 and 8<x<W-9 and YM+2<y<H-16: f.mul(x,y,(1+.20*(1-d),1+.15*(1-d),1+.04*(1-d)))
    for x in range(W-9):                                          # luz azul que sale del vano
        for y in range(YM+2,YM+46):
            if x0<x+(y-YM)*.3<x1: f.mul(x,y,1.09)
    cierra(f,YM,MIEL,'PASE NOMÁS','oro',NEG[1],ROB)
    vetas(f,8,196,196,344,PINO,14,.12,1,.36,120)                  # tarima de tabla clara
    for y in range(345,357): [f.px(x,y,ramp(ROB,.30+.05*(y-345)+(.3 if x%30==0 else 0)+r(.03))) for x in range(8,197)]
    [f.R(8,q,196,q,k) for q,k in ((195,PINO[0]),(196,PINO[1]),(344,PINO[0]))]; f.R(197,196,199,356,ROB[4]); [f.mul(x,357+j,.6+.1*j) for x in range(8,204) for j in range(4)]; [f.mul(200+j,y,.66+.09*j) for y in range(200,358) for j in range(4)]
    S.fondo(f); S.pieza('barril',barril()); S.pieza('jarron',jarron())
    def parlante():
        g=Fa(76,62,5); by=57; suelo(g,4,70,by-1,4,120); caja(g,4,20,71,by,NEG,.25,.25,.3); g.R(4,20,71,21,NEG[0]); [g.px(x,y,CANA[1 if (x+y)%2 else 3]) for x in range(8,26) for y in range(27,by-4)]; g.R(30,32,66,33,NEG[3]); g.R(30,42,66,43,NEG[3]); [disco(g,x,37,1.6,1.6,lambda X,Y,d:ORO[1]) for x in (48,)]; caja(g,14,2,62,19,NEG,.45,.2,.2); g.R(16,4,60,16,'1c2c44'); linea(g,20,14,30,6,'6a88b0'); return g,by,(4,71,18)
    def micro():
        g=Fa(34,76,6); by=70; suelo(g,6,28,by-1,4,115); disco(g,17,by-3,10,4,lambda X,Y,d:NEG[1 if d<.6 else 2]); g.R(16,14,18,by-4,MET[2]); g.R(16,14,16,by-4,MET[0]); linea(g,17,16,25,9,MET[1],2); disco(g,27,7,4.5,4.5,lambda X,Y,d: MET[1] if (X+Y)%2 else MET[3]); return g,by,(9,25,8)
    S.pieza('equipo',parlante()); S.pieza('microfono',micro()); S.pieza('palma',maceta(P('greda'),None,1.35,11)); S.pieza('verde',maceta(BLA,None,1.1,8))
    S.pieza('mesa_v0',mesa_redonda(['f4f0d0','c8c89c','94986c','5c6244'],NEG,flores,3)); S.pieza('mesa_v1',mesa_redonda(['f4f0d0','c8c89c','94986c','5c6244'],NEG,servicio,4))
    S.pieza('mesa_p0',mesa(60,30,PINO,None,servida(0),31)); S.pieza('mesa_p1',mesa(60,30,PINO,None,servida(1),32))
    [S.pieza('plegable_'+k,silla_tapiz(['8a8492','5c5664','3c3844','26232c','141218'],k)) for k in ('este','oeste','sur','norte')]; [S.pieza('roja_'+k,silla_fierro(RFR,k)) for k in ('este','oeste','sur','norte')]
    S.pieza('barra',vitrina(166,'nogal','pino',torta,queque,True,4,lambda g:[taza(g,16+q*13,20,q) for q in range(4)])); S.pon('barra',428,196)
    S.pon('equipo',12,196); S.pon('barril',98,186); S.pon('verde',101,146); S.pon('jarron',14,336); S.pon('microfono',112,280); S.pon('palma',250,158); S.pon('palma',592,150)
    for m,x,y in (('mesa_v0',250,262),('mesa_v1',340,206)): S.pon('plegable_este',x-22,y-3); S.pon('plegable_oeste',x+48,y-3); S.pon('plegable_sur',x+13,y-24); S.pon(m,x,y)
    for n,(x,y) in enumerate(((430,272),(530,312),(400,356))): S.pon('roja_sur',x+4,y-20); S.pon('roja_sur',x+34,y-20); S.pon(f'mesa_p{n%2}',x,y); S.pon('roja_norte',x+4,y+18); S.pon('roja_norte',x+34,y+18)
    S.pon('mesa_p0',224,344); S.pon('plegable_este',202,341); S.pon('plegable_oeste',286,341)
    S.gente('garzona',500,162); S.punto('caja',560,212,'Aquí el café es lento y el pelambre es rápido. ¿Qué le sirvo?','Hablar'); S.punto('tarima',120,300,'Los viernes hay canto en la tarima. Si desafina, le dan queque igual.','Mirar',40); S.guarda(Q+'68_cafe_isolda.png')
def cana(f,x0,x1,y0,y1):                                         # muro de cañas
    for x in range(x0,x1+1):
        h=(x*37%11)/11; 
        for y in range(y0+int(h*5),y1+1): f.px(x,y,ramp(CANA,.10+.30*(x%3==0)+.20*h+(.35 if (y+x*13)%29==0 else 0)+.12*(y-y0)/(y1-y0)+r(.05)))
    for y in (y0+18,(y0+y1)//2+8): f.R(x0,y,x1,y+1,CANA[4]); f.R(x0,y-1,x1,y-1,CANA[0])
def aroma():
    W,H,YM=576,400,136; S,f=base('cafeteria_aroma','Cafetería El Aroma Copuchento',W,H,YM,('tabla',['e09a7c','b8684c','944a34','6c3020','461c12','2a0e08']))
    f.G(8,30,W-9,YM-6,VINO,.24,.16,.24,.02); [f.px(x,YM-6+j,ramp(VINO,.5+.08*j)) for x in range(8,W-8) for j in range(6)]
    for y in range(0,62):                                        # toldo de genero cafe que cuelga del techo
        for x in range(W):
            u=(x%144)/144; b=26+13*math.sin(u*math.pi)
            if y<b: f.px(x,y,ramp(['d8bc98','ac8c68','7c6044','503a28','30200f'],.22+.35*abs(u-.5)+.22*math.sin((x+y*2.2)/7)*.5+.4*(y/b)**5+r(.03)))
            elif y<b+7: f.mul(x,y,.66+.05*(y-b))
    f.R(0,2,W-1,3,'d8703c'); f.R(0,4,W-1,4,'7c3010')
    cana(f,W-150,W-9,40,YM-4); [f.mul(W-151-j,y,.75+.08*j) for y in range(48,YM-2) for j in range(3)]
    # puerta con lucarna y sala oscura detras
    x0,x1=34,126; caja(f,x0-9,30,x1+9,YM+2,ROB,.10,.35,.2); [f.px(x,y,ramp(ROB,.18+.10*math.sin(y/7+x*2)+r(.05))) for y in range(30,YM+2) for x in (*range(x0-8,x0),*range(x1+1,x1+9))]
    for q in range(3): a=x0+q*31; f.G(a,38,a+28,54,['f0fbff','bcdce8','88b0c0'],.1,.3,.3); f.R(a+29,36,a+30,56,ROB[2])
    f.R(x0,55,x1,59,ROB[1]); f.R(x0,60,x1,60,ROB[4])
    for y in range(61,YM+2):
        for x in range(x0,x1+1): f.px(x,y,ramp(['d8dcd8','a0a8a8','686f74','3a4046'],.35+.4*(y-61)/75+r(.03)) if y<110 else ramp(['8aa090','4c5a58','28302f','121617'],.35+.3*((x+y//3)%13==0)+.25*((y-110)%9==0)+r(.04)))
    caja(f,44,66,58,78,NEG,.3,.2,.2); taza(f,47,75,1); caja(f,62,72,76,84,NEG,.3,.2,.2); f.txt('CAFÉ',64,76,'ffd75a',None,L3)
    f.G(66,98,122,120,ROB,.4,.2,.3); f.R(64,95,124,98,PINO[1]); disco(f,84,109,8,7,lambda x,y,d:'fff6e0' if d>.6 else '3a1c0c'); f.txt('TORTAS',97,103,'fff0c8',None,L3); f.txt('JUGOS',97,111,'fff0c8',None,L3); bol(f,108,88,8,6,'pino',.1,.5); f.R(115,84,119,90,PINO[2]); f.R(104,85,112,91,'ffffff')
    f.G(100,61,126,YM+1,ROB,.12,.35,.2); [caja(f,104,a,122,b,ROB,.30,.2,.3) for a,b in ((66,84),(89,106),(111,130))]; disco(f,103,99,2,2,lambda x,y,d:ORO[1])
    # biombo de tablas con ramas secas
    for q in range(34): x=150+q; linea(f,x,YM,x+((q*7)%9-4),46+(q*13)%16,CANA[1+q%3])
    for x in (146,156,166,176,184): f.G(x,76,x+4,YM+4,VINO,.05+.04*(x%3),.4,.3)
    f.R(146,74,188,78,VINO[0]); f.R(146,104,188,108,VINO[1]); f.R(146,109,188,109,VINO[4])
    caja(f,206,54,334,108,ROB,.12,.3,.3); [f.px(x,y,ramp(['a8b8b4','74888a','50646a','34444c'],.28+.10*math.sin(x/9+y/5)+r(.06))) for y in range(59,104) for x in range(211,330)]; 
    f.txt('COPUCHA DEL DÍA',270-f.ancho('COPUCHA DEL DÍA')//2,63,'ffffff'); [f.txt(t,218,76+i*9,k,None,L3) for i,(t,k) in enumerate((('CAFÉ CORTADO','ffe9a8'),('TÉ DE HIERBAS','c8f0d0'),('TORTA DE NUEZ','ffd0dc')))]; bol(f,308,90,9,6,'blanco',.05,.5); f.R(316,87,319,92,'d5dde2'); [f.px(305+q*3+round(math.sin(j/2)),82-j,'d8e4e4') for q in range(3) for j in range(7)]
    letrero(f,NOM['aroma'],372,64,'nogal',ORO,0) if 0 else None
    caja(f,342,60,420,96,NOG,.3,.3,.3); [f.txt(t,381-f.ancho(t)//2,65+i*10,ORO[:3],'2a1206') for i,t in enumerate(('EL AROMA','COPU','CHENTO'))]
    for x,y,w,h,ks,t in ((444,56,30,38,['a8d8e8','6cb0c8','3c7c98','1c4c64'],'CAFÉ'),(498,64,30,36,['fffaf0','ece0cc','c8b898','94805c'],'TAZA')):
        caja(f,x,y,x+w,y+h,ks,.1,.2,.25); f.txt(t,x+w//2-f.ancho(t,L3)//2+1,y+5,'5a1c2c',None,L3); bol(f,x+w//2,y+h-13,8,6,('lila','cafe')[x>480],.1,.6); f.R(x+w//2-7,y+h-18,x+w//2+7,y+h-17,'3a1c0c')
    guirnalda(f,136,424,44,8,19)
    for y in range(YM+6,H-60):                                    # sol que entra en diagonal
        for x in range(8,W-9):
            u=(x+(y-YM)*.9)%210
            if 40<u<92 and u%26>2: f.mul(x,y,(1.17,1.12,1.02))
    for y in range(60,YM-4): [f.mul(x,y,(1.22,1.16,1.0)) for x in range(W-150,W-9) if 0<x-(W-150)-(YM-4-y)*1.3<42]
    cierra(f,YM,VINO,'CUENTE CUENTE','rojo',ROB[1],ROB); S.fondo(f)
    S.pieza('vitrina',vitrina(150,'nogal','pino',torta,queque,True,6,lambda g:[jarrito(g,14+q*16,20,q) for q in range(3)])); S.pieza('banca',banca()); S.pieza('palma',maceta(P('greda'),None,1.3,12)); S.pieza('ramas',ramas())
    GR=['b0a4b4','7e7284','584e60','3a3242','241e2a','14101a']; [S.pieza('silla_'+k,silla_tapiz(GR[:5],k)) for k in ('este','oeste','sur','norte')]
    S.pieza('mesa_v0',mesa_redonda(['d8ecf0','90b4c0','58808e','30505c'],NEG,flores,5)); S.pieza('mesa_v1',mesa_redonda(['d8ecf0','90b4c0','58808e','30505c'],NEG,servicio,6)); S.pieza('mesa_t',mesa(58,30,PINO,None,servida(0),31))
    S.pon('vitrina',196,204); S.pon('banca',430,176); S.pon('palma',356,170); S.pon('ramas',10,372); S.pon('palma',528,384); S.pon('ramas',152,160) if 0 else None
    for m,x,y in (('mesa_v0',438,238),('mesa_v1',60,232),('mesa_v1',400,330),('mesa_v0',196,300)): S.pon('silla_este',x-24,y-3); S.pon('silla_oeste',x+54,y-3); S.pon(m,x,y); S.pon('silla_norte',x+16,y+18)
    S.pon('mesa_t',66,332); S.pon('silla_este',40,329); S.pon('silla_oeste',130,329)
    S.gente('garzona',250,170); S.punto('caja',318,218,'Siéntese, que le tengo una copucha fresquita. ¿Con torta?','Hablar'); S.punto('pizarra',270,150,'COPUCHA DEL DÍA: dicen que el alcalde pide la torta sin azúcar y después repite.','Mirar',26); S.guarda(Q+'65_cafeteria_aroma.png')
def jarrito(f,x,y,n): ks=P(('greda','turq','oro')[n%3]); bol(f,x+5,y-5,5,5,ks,.08,.6); f.R(x+2,y-11,x+8,y-8,ks[1]); return 14
def banca():
    f=Fa(126,44,4); by=39; suelo(f,4,120,by-1,4,115); vetas(f,4,6,121,16,PINO,5,.15); vetas(f,4,18,121,26,PINO,4,.08); f.R(4,27,121,28,PINO[4]); [f.G(x,28,x+5,by,PINO,.3,.3,.3) for x in (8,58,112)]
    [cojin(f,x,16,11,9,k,q) for x,k,q in ((22,'rojo',0),(48,'oro',1),(78,'turq',0),(103,'crema',1))]; return f,by,(4,121,14)
def ramas():
    f=Fa(44,92,7); by=86; suelo(f,8,36,by-1,4,115); [linea(f,22+q%7-3,60,22+(q*11)%40-20,4+(q*17)%22,CANA[1+q%3]) for q in range(30)]
    for y in range(52,by): w=9+4*math.sin((y-52)/34*3); [f.px(round(22+e),y,ramp(P('greda'),.1+.5*(e+w)/(2*w)+(.25 if y%8==0 else 0)+r(.03))) for e in range(-14,15) if abs(e)<=w]
    return f,by,(9,35,12)
def fruta():
    W,H,YM=512,384,120; S,f=base('heladeria_fruta','Heladería La Fruta Loca',W,H,YM,('bald',['c4ccd4','98a2ac','76808a','565e68','3a4048'],['b4bcc6','8a949e','68727c','4a525c','30363e'],26))
    RS=P('rosa'); f.G(8,14,W-9,YM-6,['fffefa','f8f2ea','e6dccf','c8baa8'],.08,.16,.22,.015); cielo(f,9,['ffffff','f4f0ea','dcd4c8','b0a698'],['fffefa','efe8dc','c8bca8','948870'])
    for x in range(W-110,W-8): [f.px(x,y,ramp(PINO,.18+(.35 if x%9==0 else 0)+r(.05))) for y in range(YM-34,YM-4)]; f.R(x,YM-36,x,YM-34,PINO[1])
    [f.px(x,YM-5+j,ramp(NOG,.4+.1*j)) for x in range(8,W-8) for j in range(5)]
    def carta(x0,t,L,dib):
        caja(f,x0,20,x0+92,82,PINO,.25,.3,.3); f.G(x0+3,23,x0+89,79,['4a3e44','30282e','1e181c','120e11'],.3,.2,.2,.05); f.txt(t,x0+46-f.ancho(t)//2,28,'ffffff'); [f.R(x0+8,38,x0+84,38,'ff9ac8')]; [f.txt(q,x0+8,43+i*8,('ffe9a8','ffd0dc','c8f0ff','d8ffd0')[i%4],None,L3) for i,q in enumerate(L)]; dib(x0+76,72)
    def cono(x,y): barquillo(f,x,y-9,14,5); bola(f,x,y-13,5,RS,1); bola(f,x,y-20,4,'crema',2)
    carta(24,'HELADOS',('YOGURT CON FRUTA','DOBLE','TRIPLE','LITRO'),cono); carta(286,'CAFÉ Y TORTA',('CORTADO','CAPUCHINO','TÉ','TORTA'),lambda x,y:(bol(f,x,y-4,8,6,'blanco',.05,.5),f.R(x-6,y-8,x+6,y-7,'5a2e14')))
    x0,x1=156,226; f.G(x0-9,34,x1+9,YM+1,['ffc8bc','f49a90','d87468','a84c44'],.12,.35,.2); f.R(x0-9,34,x1+9,34,'ffe4dc'); f.G(x0,43,x1,56,['c8dce4','90a8b4','5c7480'],.2,.3,.2); f.R(x0,57,x1,59,'d87468'); f.G(x0,60,x1,YM,['fff0f4','f0c8d4','c898a8','886070'],.2,.3,.3)
    f.G(190,60,226,YM,NEG,.2,.2,.2); [frutilla(f,198+(q%2)*17,72+q*8,5,q) for q in range(6)]
    caja(f,394,30,484,66,RS,.12,.3,.3); [f.txt(t,439-f.ancho(t)//2,y,'ffffff',RS[4]) for t,y in (('LA FRUTA',36),('LOCA',49))]; frutilla(f,474,54,7); frutilla(f,404,54,7,3)
    for x in (140,256): f.R(x-1,42,x+1,54,BLA[2]); f.G(x-5,54,x+5,66,['ffffff','fff6d0','ffd880'],.05,.3,.6); [f.px(X,Y,mez(f.P[X,Y],(255,244,190),.5*(1-math.hypot((X-x)/22,(Y-62)/24)))) for X in range(x-21,x+22) for Y in range(40,86) if math.hypot((X-x)/22,(Y-62)/24)<1]
    f.R(396,82,484,84,NEG[1]); [tarro(f,400+q*13,81,q) for q in range(6)]
    guirnalda(f,20,150,YM-32,8,16,('ff9ac8','ffd75a','8ff0e0'))
    for y in range(YM+10,YM+140): [f.mul(x,y,1.07) for x in range(150+(y-YM)//3,360+(y-YM)//3)]
    cierra(f,YM,['fffefa','f8f2ea','e6dccf','c8baa8','a08c78'],'RICO Y FRESCO','rosa',RS[1],NOG); S.fondo(f)
    def cub(g,x,y,n): ks=P(('rosa','cafe','menta','oro','lila','crema','rojo')[n%7]); g.R(x,y-9,x+20,y,MET[3]); [g.px(X,Y,ramp(ks,.08+.35*abs(math.sin((X-x)/3+(Y-y)/2))+r(.05))) for X in range(x+1,x+20) for Y in range(y-9-round(3*math.sin((X-x)/20*3.1)),y-1)]; g.R(x,y-1,x+20,y,MET[0]); return 23
    def congelador():                                            # vitrina curva con bolas de helado pintadas al frente
        w=208; g=Fa(w+8,92,7); by=86; suelo(g,3,w+4,by,4,125); g.G(3,48,w+4,by,BLA,.05,.18,.3); g.R(3,by-4,w+4,by,NEG[1])
        for q in range(30): x=13+(q%15)*13+(q//15)*6; y=(58,70)[q//15]+(q*5)%4; k=('rosa','cafe','crema','lila','oro','rojo','menta')[q%7]; bola(g,x,y,8,k,q) if q%6 else frutilla(g,x,y-1,6,q)
        g.R(3,48,w+4,50,MET[1]); g.R(3,79,w+4,81,BLA[1]); [g.px(x,y,'8b98a2') for x in range(16,60,3) for y in range(76,81,2)]
        for y in range(18,48): [g.px(x,y,ramp(['f8feff','dceef4','b4d0dc'],.1+.02*(y-18))) for x in range(5,w+3)]
        poblar(g,9,w-2,33,cub,2); poblar(g,9,w-2,46,cub,5)
        for k in range(28): [g.px(a+k+q,46-k,mez(g.P[a+k+q,46-k],(255,255,255),.42)) for a in (14,86,150) for q in (0,1,2,7)]
        g.R(3,16,w+4,18,MET[0]); g.R(3,19,w+4,19,MET[2]); g.R(3,16,5,50,MET[1]); g.R(w+2,16,w+4,50,MET[3]); [g.R(20+q*11,2,24+q*11,15,PINO[1+q%2]) for q in range(7)]; return g,by,(3,w+4,28)
    S.pieza('congelador',congelador()); S.pon('congelador',40,200)
    S.pieza('meson',vitrina(150,'nogal','pino',queque,torta,True,9,lambda g:(caja(g,14,0,50,20,MET,.1,.3,.3),g.R(18,4,46,6,RS[2]),g.R(24,13,40,15,NEG[2])))); S.pon('meson',258,200)
    def torre():
        g=Fa(44,100,5); by=94; suelo(g,4,40,by-1,4,120); caja(g,4,6,39,by,BLA,.05,.25,.3); g.G(8,16,35,80,['f8feff','d0e8f0','9cbccc'],.1,.3,.3); [ (g.R(8,y,35,y+1,MET[2]),torta(g,11,y-1,n)) for n,y in enumerate((34,50,66,80))]; [g.px(12+k,60-k,'ffffff') for k in range(20)]; g.txt('FRÍO',22-g.ancho('FRÍO',L3)//2,9,'2f86bf',None,L3); return g,by,(4,39,20)
    S.pieza('torre',torre()); S.pon('torre',424,176)
    S.pieza('mesa_v',mesa_redonda(['eef8fc','b8d0dc','84a4b4','507080'],NEG,flores,8)); [S.pieza('silla_'+k,silla_tapiz(RS,k,MET)) for k in ('este','oeste','norte')]; S.pieza('verde',maceta(RS,['ffffff','ffd0e4','f07aa4'],1.2,9))
    for x,y in ((44,272),(160,300),(400,268),(50,348),(388,344)): S.pon('silla_este',x-22,y-3); S.pon('silla_oeste',x+48,y-3); S.pon('mesa_v',x,y); S.pon('silla_norte',x+13,y+16) if y<330 else None
    S.pon('verde',10,160); S.pon('verde',462,176) if 0 else S.pon('verde',468,360)
    S.gente('garzona',200,166); S.punto('helados',146,214,'Yogurt helado con la fruta que quiera. La de hoy es papaya.','Mirar',40); S.punto('caja',372,214,'¿Doble o triple? El triple se cae, pero vale la pena.','Hablar'); S.guarda(Q+'70_heladeria_fruta.png')
if __name__=='__main__':
    for n in (sys.argv[1:] or ['isolda','aroma','fruta']): globals()[n]()
