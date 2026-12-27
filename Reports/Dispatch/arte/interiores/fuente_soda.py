# Fuente de Soda El Chuchoca: vitrinas, meson rojo, neveras, juegos de mesas. 16 x 12 casillas.
from salon import *
S=Salon('fuente_chuchoca','Fuente de Soda El Chuchoca',512,384); W,H=S.W,S.H; YM=92
CEL=['c8ecf8','93d0ea','5fb0d6','3a8ab4','246488']; BRE=['fbf6ea','efe6d2','ddd0b6','c2b294','a08f70']; FOR=['ff8a78','e23a38','b8222c','861520','560c16']; CHA=['f6e27a','e8c23a','c4962a','8e6a1e','5a4214']
def fondo():
    f=Fa(W,H,61)
    for y in range(YM,370):                                     # piso damero rojo y crema, encerado
        for x in range(8,W-8):
            u,v=(x-8)//16,(y-YM)//16; a,b=(x-8)%16,(y-YM)%16; random.seed(u*37+v*91); k=random.uniform(-.05,.05); random.seed(x*7919+y*104729)
            t=.24+k+.12*(y-YM)/280+r(.018)+(.22 if a==0 or b==0 else -.08 if a==1 or b==1 else 0)
            for lx,ly in ((120,230),(256,230),(392,230),(120,320),(256,320),(392,320)):
                d=((x-lx)/42)**2+((y-ly)/15)**2
                if d<1: t-=.20*(1-d)
            f.px(x,y,ramp(BRE if (u+v)%2 else FOR,t+(0 if (u+v)%2 else .16)))
    # muro: celeste arriba, azulejo blanco abajo, listel rojo
    f.G(8,8,503,56,CEL,.10,.20,.22,.012)
    for y in range(57,YM):
        for x in range(8,504):
            a,b=(x-8)%10,(y-57)%9; t=.10+.10*(x-8)/495+.1*(y-57)/35+r(.012)+(.40 if a==9 or b==8 else -.08 if a==0 or b==0 else 0); f.px(x,y,ramp(BLA,t))
    for x in range(8,504):
        for j,k in enumerate((.1,.35,.7)): f.px(x,55+j,ramp(FOR,k))
        for j in range(4): f.px(x,YM-4+j,ramp(FOR,.4+.15*j))
        for j,k in enumerate((0,.05,.35,.7)): f.px(x,6+j,ramp(BLA,k))
    oscuro(f,8,503,10,8,.72); oscuro(f,8,503,YM,8,.58)
    # tubos LED
    for x0 in (60,216,372): f.R(x0,3,x0+80,5,'ffffff'); f.R(x0,6,x0+80,6,'d8f0fc'); [f.mul(x,y,1+.10*(1-(y-8)/22)) for x in range(x0-6,x0+87) for y in range(9,30)]
    # repisas con tarros, bebidas y cajas de galletas (sin marcas)
    for y0 in (33,50):
        x=126
        while x<218:
            t=random.choice('tbcg'); b=y0
            if t=='t': w=7; ks=random.choice((['ff8a78','c22430','5c0e1a'],['ffe07a','e0a020','7a4a10'],['b8e07a','4c9438','184526'])); [f.px(x+i,y,ramp(ks,.1+.12*i)) for i in range(w) for y in range(b-9,b+1)]; f.R(x,b-9,x+w-1,b-9,MET[0]); f.R(x,b,x+w-1,b,MET[3]); f.R(x+1,b-6,x+w-2,b-3,'fffaf0'); f.R(x+2,b-5,x+4,b-4,ks[1])
            elif t=='b': w=5; ks=random.choice((['8a5a3a','4a2412','200c06'],['ffb060','e8701a','7a3408'],['a0e08a','3a9a4a','124a20'],['f4fcff','b8dcea','6a98ae'])); [f.px(x+i,y,ramp(ks,.1+.2*i)) for i in range(w) for y in range(b-9,b+1)]; f.R(x+1,b-13,x+3,b-10,ks[1]); f.R(x+1,b-14,x+3,b-14,'c22430'); f.R(x,b-6,x+w-1,b-4,'fffaf0')
            elif t=='c': w=12; ks=random.choice((['8fd0ee','2f86bf','0f3350'],['ffe07a','e8a01a','7a4a10'],['f0a0c8','c84888','6a1a48'])); [f.px(x+i,y,ramp(ks,.12+.05*i+.02*(y-b+7))) for i in range(w) for y in range(b-7,b+1)]; f.R(x,b-7,x+w-1,b-7,ks[0]); disco(f,x+6,b-3,3,2.4,lambda X,Y,d:'f2c27a' if (X+Y)%3 else '8a4a1a')
            else: w=8; [f.px(x+i,y,ramp(['f4fcff','cfe6f0','9cc0d0'],.1+.1*i)) for i in range(w) for y in range(b-10,b+1)]; [f.px(x+i,y,random.choice(('ff6a5a','ffd75a','7fbf4a','ff9ad0','8fd0ee'))) for i in range(1,w-1) for y in range(b-7,b)]; f.R(x,b-12,x+w-1,b-11,'c22430')
            x+=w+random.choice((1,2,2,3))
        for x in range(120,226):
            for j,k in enumerate((.02,.3,.7)): f.px(x,y0+1+j,ramp(PINO,k))
            f.mul(x,y0+4,.7); f.mul(x,y0+5,.86)
    # nevera roja grande y refrigerador blanco
    caja(f,16,18,62,YM+6,FOR,.22,.3,.35); f.R(18,20,60,30,'fff6d8'); f.R(18,20,60,20,'ffffff'); f.txt('HELADAS',39-f.ancho('HELADAS',L3)//2,23,'c22430',None,L3); f.R(19,33,59,88,NEG[3]); f.R(20,34,58,87,'bfe6f8')
    for q in range(4):
        for x in range(21,56,5):
            ks=random.choice((['8a5a3a','4a2412','200c06'],['ffb060','e8701a','7a3408'],['a0e08a','3a9a4a','124a20'],['f4fcff','8fd0ee','2f86bf'],['ff8a78','c22430','5c0e1a'])); y=36+q*13
            for yy in range(y+2,y+11): [f.px(x+i,yy,ramp(ks,.1+.25*i)) for i in range(4)]
            f.R(x+1,y,x+2,y+2,ks[1]); f.R(x,y+5,x+3,y+7,'fffaf0')
        f.R(20,47+q*13,58,47+q*13,MET[3]); f.R(20,48+q*13,58,48+q*13,'c22430')
    f.R(39,33,40,88,NEG[2]); f.R(36,56,37,68,MET[1]); f.R(42,56,43,68,MET[1])
    for k in range(20): f.px(24+k//2,84-k,'f4fcff'); f.px(46+k//2,84-k,'f4fcff')
    caja(f,68,26,102,YM+4,BLA,.10,.25,.3); f.R(69,52,101,53,BLA[4]); f.R(72,38,73,48,MET[3]); f.R(72,58,73,72,MET[3]); f.R(84,34,92,40,'ffe07a'); f.R(84,34,92,34,'fff6c0'); f.R(78,62,86,72,'fffaf0'); [f.R(79,64+q*2,85,64+q*2,'8b98a2') for q in range(3)]; disco(f,95,62,2.4,2.4,lambda x,y,d:'c22430'); [f.mul(x,YM+7+j,.62+.1*j) for x in range(14,105) for j in range(3)]
    # tablero de menu luminoso
    f.R(238,14,372,50,NEG[3]); f.G(240,16,370,48,['2f3a34','222b26','161d19'],.2,.3,.3,.03); f.R(238,14,372,14,MET[1]); 
    grande(f,'EL CHUCHOCA',305-f.ancho('EL CHUCHOCA')//2,18,ORO[:3],'5a3408',L5,1)
    for i,(t,p) in enumerate((('COMPLETO','1500'),('EMPANADA','1800'),('CHURRASCO','3500'))): y=28+i*7; f.txt(t,246,y,'fffaf0',None,L3); f.txt(p,290,y,'ffd75a',None,L3)
    for i,(t,p) in enumerate((('HELADO','900'),('MOTE','1200'),('JUGO','1000'))): y=28+i*7; f.txt(t,314,y,'fffaf0',None,L3); f.txt(p,346,y,'8fe0a0',None,L3)
    [f.mul(x,51+j,.75+.08*j) for x in range(240,375) for j in range(3)]
    # reloj, afiche de helados propio y ventana con cortina
    disco(f,398,30,13,13,lambda x,y,d:'c22430' if d>.72 else ramp(BLA,.05+.2*d)); [f.px(398+round(8*math.sin(math.radians(a))),30-round(8*math.cos(math.radians(a))),NEG[2]) for a in range(0,360,30)]; f.R(398,24,398,30,NEG[3]); f.R(398,30,403,30,NEG[3]); f.px(398,30,ROJ[1])
    f.R(422,14,494,72,PINO[4]); f.R(422,14,494,14,PINO[1]); f.R(424,16,492,70,'ffffff')
    for y in range(18,69):
        for x in range(426,491): f.px(x,y,ramp(['7fc4f0','bfe4f8','e4f4fb'],(y-18)/30) if y<48+4*math.sin(x/8) else ramp(['b98a5e','8a5f3c'],(y-46)/22))
    f.R(457,18,458,68,'ffffff'); f.R(459,18,459,68,BLA[3])
    for x in range(424,493):
        c2=27+3*abs(math.sin((x-424)/5.5)); 
        for y in range(16,int(c2)): f.px(x,y,ramp(FOR if (x-424)//6%2 else BLA,.2+.03*(y-16)))
        f.mul(x,int(c2),.7)
    f.R(420,70,496,73,PINO[1]); f.R(420,74,496,74,PINO[4])
    # plancha y freidora contra el muro
    for (a,b,t) in ((236,292,0),(298,340,1),(346,398,2)):
        caja(f,a,64,b,YM+4,MET,.16,.25,.35); f.R(a+1,65,b-1,67,MET[0]); f.R(a+4,82,b-4,82,MET[4]); [f.mul(x,YM+5+j,.62+.1*j) for x in range(a,b+2) for j in range(3)]
        for q in range(3): disco(f,a+9+q*9,76,2.2,2.2,lambda x,y,d:NEG[2]); f.px(a+9+q*9,75,'ffffff')
        if t==0:
            f.R(a+3,60,b-3,66,NEG[2]); f.R(a+3,60,b-3,60,NEG[0]); [disco(f,a+11+q*11,62,4,2,lambda x,y,d: ramp(['d8905a','8a4a26','4a2412'],.2+.6*d)) for q in range(4)]
        elif t==1:
            for q in (a+5,a+23): f.R(q,59,q+14,66,NEG[3]); f.R(q+1,61,q+13,65,'e8a83a'); [f.px(random.randint(q+1,q+13),random.randint(60,64),'ffe07a') for _ in range(16)]; f.R(q+6,54,q+7,60,NEG[1])
        else:
            f.R(a+5,48,b-5,65,MET[2]); f.R(a+5,48,b-5,48,MET[0]); f.R(a+5,65,b-5,65,MET[4]); f.R(a+9,52,a+23,60,NEG[3]); f.R(a+27,52,a+41,60,NEG[3]); f.R(a+11,60,a+13,63,'c9743a'); disco(f,a+34,62,3,2,lambda x,y,d:'ffffff'); f.px(b-8,50,'5dff8a')
    # bordes del local
    for y in range(H):
        for i in range(8): f.px(i,y,ramp(CEL,.45+.05*i)); f.px(W-8+i,y,ramp(CEL,.95-.05*i))
        f.px(7,y,FOR[2]); f.px(W-8,y,FOR[3])
    for y in range(YM,368): 
        for j in range(7): f.mul(8+j,y,.78+.03*j)
    for x in range(W):
        for y in range(368,384): f.px(x,y,ramp(CEL,.35+.035*(y-368)+r(.01)))
        f.px(x,368,'ffffff'); f.px(x,369,FOR[2]); f.px(x,370,FOR[3])
        for y in range(0,3): f.px(x,y,ramp(CEL,.6+.1*y))
        for y in range(3,6):
            if f.P[x,y][3]==0: f.px(x,y,ramp(BLA,.2+.1*(y-3)))
    f.R(212,364,300,383,MET[3]); f.R(212,364,300,364,MET[0]); 
    for y in range(367,384):
        for x in range(217,296): f.px(x,y,ramp(['eaf6fb','c4e2ee','9cc6da'],.15+.03*(y-366)+.004*(x-217)))
    f.R(255,366,257,383,MET[2]); f.R(251,370,252,380,NEG[2]); f.R(260,370,261,380,NEG[2]); [f.px(224+k,381-k,'ffffff') for k in range(11)]; [f.px(268+k,381-k,'ffffff') for k in range(11)]
    for y in range(340,362):
        for x in range(204,309):
            b=min(x-204,308-x,y-340,361-y); f.px(x,y,ramp(['3f8a5a','2c6a42','1a4428'],.3+r(.1)+.2*((x+y)%2)) if b>2 else c(ORO[2] if b==1 else '10301c'))
    f.txt('EL CHUCHOCA',256-f.ancho('EL CHUCHOCA')//2,347,ORO[:3],'10301c'); [f.mul(x,362,.7) for x in range(204,309)]
    return f
def meson():                                                    # vitrina refrigerada + meson con cubierta roja
    f=Fa(376,82,8); by=77; suelo(f,2,372,by,4,125)
    # tres vitrinas de helados, empanadas y dulces
    for n,(a,b) in enumerate(((2,88),(90,176),(178,250))):
        f.G(a,50,b,by,BLA,.12,.2,.3); f.R(a,by-4,b,by,NEG[2]); f.R(a,by-4,b,by-4,NEG[0]); f.R(a+4,58,b-4,68,BLA[1]); f.R(a+4,58,b-4,58,BLA[4])
        for x in range(a+4,b-3): f.px(x,63,FOR[1]); f.px(x,64,FOR[2])
        f.R(a,22,b,49,MET[3]); f.R(a+2,24,b-2,48,'dcecf2'); f.R(a+2,24,b-2,26,'ffffff')
        if n==0:
            SAB=('ffb0d0','8a5230','fff2c8','a8e0b0','ff8a78','ffd75a','c8a0e8','f7efdf')
            for q in range(8):
                x0=a+4+(q%4)*20; y0=28+(q//4)*10; f.R(x0,y0,x0+17,y0+8,MET[2]); f.R(x0,y0,x0+17,y0,MET[0]); k=SAB[q]
                for y in range(y0+1,y0+8):
                    for x in range(x0+1,x0+17): f.px(x,y,ramp([k,k,'8a5a5a' if q!=1 else '3a1c0e'],.1+.35*abs(math.sin((x-x0)/2.4+(y-y0)/2))))
        elif n==1:
            for y0 in (36,47):
                f.R(a+2,y0,b-2,y0+1,MET[2])
                for x in range(a+5,b-12,14):
                    if y0==36: disco(f,x+5,y0-3,6,3.4,lambda X,Y,d: ramp(['ffdc9a','e0a050','a0622a'],.1+.6*d) if Y<=y0-1 else None); [f.px(x+q*2,y0-1,'a0622a') for q in range(6)]
                    else: f.R(x,y0-4,x+10,y0-1,'d99a4a'); f.R(x,y0-5,x+10,y0-4,'f2c27a'); f.R(x+1,y0-6,x+9,y0-5,'c22430'); [f.px(x+1+q,y0-6-(q%2),'fff6c8') for q in range(9)]
        else:
            for y0 in (36,47):
                f.R(a+2,y0,b-2,y0+1,MET[2])
                for q,x in enumerate(range(a+5,b-10,13)):
                    if y0==36: ks=('fff6e8','f0a0c8','8a5230')[q%3]; f.R(x,y0-6,x+9,y0-1,ks); f.R(x,y0-3,x+9,y0-3,'c22430'); f.R(x,y0-7,x+9,y0-6,'ffffff'); disco(f,x+5,y0-8,1.4,1.4,lambda X,Y,d:'e8413c')
                    else: disco(f,x+5,y0-3,5,2.8,lambda X,Y,d: '5a2e14' if d>.25 else 'f2dcae')
        for k in range(20):                                      # brillo del vidrio
            for q in (0,1,2,8): f.px(a+18+k+q,47-k,mez(f.P[min(b,a+18+k+q),47-k],(255,255,255),.42))
        f.R(a,20,b,22,MET[1]); f.R(a,20,b,20,'ffffff'); f.R(a,49,b,50,MET[2]); f.R(a,20,a+1,50,MET[1]); f.R(b-1,20,b,50,MET[3])
        for x in range(a,b+1): 
            for j,k in enumerate((.05,.2,.35,.7)): f.px(x,16+j,ramp(FOR,k+.1*(x-a)/90))
    # caja con meson rojo a la derecha
    for y in range(44,by+1):
        for x in range(252,373): 
            u=(x-252)%20; f.px(x,y,ramp(CEL,.36+.12*(x-252)/120+.25*(y-44)/32+(.25 if u==0 else -.1 if u==1 else 0)+r(.015)) if y<by-4 else c(NEG[2]))
    for x in range(250,375):
        for j in range(8): f.px(x,33+j,ramp(FOR,(.06,.14,.18,.22,.26,.30,.34,.38)[j]+.1*(x-250)/124+r(.012)))
        for j,k in enumerate((.1,.4,.75)): f.px(x,41+j,ramp(MET,k))
        f.mul(x,44,.6); f.mul(x,45,.8)
    # caja registradora, servilletas, ketchup, mostaza, bombillas, conos
    caja(f,330,16,358,36,BLA,.15,.3,.3); f.R(333,10,352,18,NEG[3]); f.R(335,12,350,16,'7fe0a0'); [f.R(333+i*5,22+j*4,335+i*5,23+j*4,NEG[2]) for i in range(4) for j in range(3)]; f.R(330,34,358,36,MET[3]); f.R(352,22,356,30,'c22430')
    for x,k in ((262,'e8413c'),(269,'f0c01a'),(276,'f7efdf')): f.R(x,26,x+4,36,k); f.R(x+1,22,x+3,25,k); f.px(x+2,21,k); f.R(x,26,x,36,'ffffff'); f.mul(x+4,30,.7)
    f.R(286,26,300,36,MET[2]); f.R(288,28,298,34,'ffffff'); f.R(286,26,300,26,MET[0]); f.R(306,25,314,36,'cfe6f0'); [f.R(307+i*2,17,307+i*2,26,('ff6a5a','ffffff','2f86bf','ffd75a')[i]) for i in range(4)]
    for q in range(3): f.R(12+q*9,4,17+q*9,14,'e8b060'); f.R(11+q*9,3,18+q*9,5,'ffd79a'); f.px(13+q*9,8,'a86a2a'); f.px(15+q*9,11,'a86a2a')
    f.R(206,6,232,15,'fff6d8'); f.R(206,6,232,6,'ffffff'); f.txt('CAJA',219-f.ancho('CAJA',L3)//2,8,'c22430',None,L3)
    return f,by,(2,373,28)
def piso_alto():                                                # piso giratorio cromado
    f=Fa(24,34,3); suelo(f,5,18,29,4,120); f.R(11,12,12,28,MET[2]); f.R(11,12,11,28,MET[0]); disco(f,11.5,29,7,2.6,lambda x,y,d: ramp(MET,.1+.6*(x-4)/15)); disco(f,11.5,22,5,1.6,lambda x,y,d: MET[3] if d>.5 else None)
    for y in range(6,13): 
        for x in range(3,21): 
            if ((x-11.5)/9)**2+((y-min(y,9))/3.4)**2<1: f.px(x,y,ramp(FOR,.3+.03*(x-3)+.05*(y-6)) if y<11 else ramp(MET,.1+.04*(x-3)))
    disco(f,11.5,7,9,3.6,lambda x,y,d: ramp(FOR,.06+.25*d+.012*(x-3))); f.R(7,5,11,5,'ffc8b8'); return f,30,(5,18,7)
def cosas(n):
    def g(f,x0,y0,x1,y1):
        m=(x0+x1)//2; y=(y0+y1)//2; f.R(m-6,y-9,m-3,y-1,'e8413c'); f.R(m-6,y-9,m-6,y-1,'ff9a8a'); f.R(m-5,y-11,m-4,y-10,'e8413c'); f.R(m-1,y-9,m+2,y-1,'f0c01a'); f.R(m-1,y-9,m-1,y-1,'fff0a0'); f.R(m,y-11,m+1,y-10,'f0c01a'); f.R(m+5,y-5,m+10,y-1,'ffffff'); f.R(m+5,y-1,m+10,y,'b2bdc5')
        if n: plato(f,x0+11,y+4,'d99a4a','c22430'); vaso(f,x0+20,y-3,'8a3a12'); plato(f,x1-11,y+3,'e0a050','7fbf4a'); vaso(f,x1-24,y+7,'f0902a')
    return g
S.fondo(fondo()); S.pieza('meson',meson()); S.pieza('piso',piso_alto())
for n in (0,1): S.pieza(f'mesa{n}',mesa(50,26,['f4fbff','dcebf2','bcd2de','93aebd','64808f','3f5663'],None,cosas(n),70+n))
for k in ('sur','norte','este','oeste'): S.pieza('silla_'+k,silla(FOR+['3a0a0e'],k,BLA,6))
S.pieza('maceta',maceta(FOR,None,1.0,12,'fffaf0'))
S.pon('meson',118,162)
for x in (386,412,438,464): S.pon('piso',x-2,192)
def grupo(x,y,n):
    S.pon(f'mesa{n}',x,y)
    for q in (3,28): S.pon('silla_sur',x+q,y-29); S.pon('silla_norte',x+q,y+15)
grupo(46,238,1); grupo(152,238,0); grupo(304,256,1); grupo(410,298,0); grupo(46,322,0)
S.pon('maceta',10,362); S.pon('maceta',464,362); S.pon('maceta',12,140)
S.gente('garzona',420,120); S.gente('conny',262,300,3,'arriba',1);
S.muro(0,0,512,102); S.muro(0,0,8,384); S.muro(504,0,512,384); S.muro(0,366,212,384); S.muro(300,366,512,384)
S.ent=(256,344); S.sal=(217,368,296,384)
S.punto('caja',400,176,'¡Hola! ¿Un completo o un heladito?','Hablar'); S.punto('helados',164,176,'Helados de la casa: lúcuma, chirimoya y manjar.','Mirar')
S.guarda('Reports/QA_Capturas/interiores/15_fuente_chuchoca.png')
