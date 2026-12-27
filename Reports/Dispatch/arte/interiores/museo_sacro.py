# Museo de Arte Sacro: vitrinas burdeo con vestiduras bordadas y piezas de plata. 16 x 12 casillas.
from salon import *
S=Salon('museo_sacro','Museo de Arte Sacro',512,384); W,H=S.W,S.H; YM=100
BUR=['c8587e','a03458','7c2142','561430','360b1e']; PAR=['e8b478','c98c50','a86c38','7e4c24','583216','361e0e']; CAL=['fffaf0','f4ecdc','e6dac4','d0c0a4','ae9c80']
SED=['fff4c8','f2dc8c','d8b450','a88230','6e5218']; MAR=['fffaf0','f0e6d0','dccab0','b8a282','8a7458']; RO=['e8604a','b82c2a','84181e','560c14','2e060a']
def vestidura(f,cx,y0,ks,h=44,cruz=1,corta=0):                  # casulla o dalmatica bordada
    for y in range(y0,y0+h):
        u=(y-y0)/h
        w=(7+30*min(1,u/.10)*.5) if u<.10 else 17+5*u
        if corta and .08<u<.34: w=27-6*(u-.08)
        for x in range(int(cx-w),int(cx+w)+1):
            e=abs(x-cx)/w; cu=((x-cx)/5)**2+((y-y0)/6)**2
            if cu<1: continue
            t=.26+.14*(x-cx+w)/(2*w)+.09*math.sin((x-cx)*.62+u*4)+.12*u+r(.03); k=ramp(ks,t)
            if e>.88 or y>y0+h-4: k=ramp(ORO,.3+.3*((x+y)%2))
            elif cruz and (abs(x-cx)<3 or (abs(y-y0-h*.32)<2.6 and abs(x-cx)<11)): k=ramp(ORO,.12+.12*abs(x-cx)+(.2 if (x+y)%3==0 else 0))
            elif (x*3+y*5)%17<2 and 4<abs(x-cx): k=ramp(ORO,.35)          # flores bordadas
            elif (x*3+y*5)%17==3: k=c('5c8a4a')
            f.px(x,y,k)
    f.R(cx-9,y0-2,cx+9,y0-1,NOG[3]); f.R(cx-1,y0-6,cx,y0-2,NOG[2])
def fondo():
    f=Fa(W,H,81)
    vetas(f,8,YM,W-9,H-14,PAR,11,.24,1,.30,88)                  # parquet encerado
    for lx,ly in ((130,240),(256,240),(382,240),(130,330),(382,330)):
        for y in range(ly-20,ly+21):
            for x in range(lx-56,lx+57):
                d=((x-lx)/56)**2+((y-ly)/20)**2
                if d<1 and YM<y<H-14: f.mul(x,y,(1+.28*(1-d),1+.25*(1-d),1+.16*(1-d)))
    f.G(8,8,503,YM-8,CAL,.12,.20,.20,.012)
    for x in range(8,504):
        for j,k in enumerate((0,.05,.35,.7)): f.px(x,6+j,ramp(CAL,k))
        for j in range(8): f.px(x,YM-8+j,ramp(NOG,.12+.1*j))
    oscuro(f,8,503,10,9,.75); oscuro(f,8,503,YM,9,.55)
    # gran vitrina de muro con tres piezas
    def vitrina(x0,x1,y0,y1):
        caja(f,x0,y0,x1,y1,NOG,.14,.25,.35)
        for y in range(y0+7,y1-5):
            for x in range(x0+5,x1-4):
                t=.42+.16*(y-y0)/60+r(.02)
                for lx in range(x0+24,x1,44):
                    d=((x-lx)/30)**2+((y-y0-8)/46)**2
                    if d<1: t-=.36*(1-d)
                f.px(x,y,ramp(BUR,t))
        for lx in range(x0+24,x1-8,44): f.R(lx-3,y0+6,lx+3,y0+8,NEG[2]); f.R(lx-2,y0+8,lx+2,y0+8,'fff2b0')
        for x in range(x0,x1+1): 
            f.px(x,y0,NOG[0]); [f.mul(x+1,y1+1+j,.7+.1*j) for j in range(3)]
    vitrina(22,170,14,86); vitrina(178,334,14,86)
    vestidura(f,56,30,SED); vestidura(f,98,30,MAR,44,1,1); vestidura(f,140,30,['a8d0a0','5c9a68','2f6c48','1c4a34','0e2c20'])
    vestidura(f,212,30,RO)
    for y in range(28,80):                                       # estandarte redondo bordado y estolas
        for x in range(238,275):
            e=min(x-238,274-x,y-28,79-y)
            if y>70 and abs(x-256)<(y-70)*1.9: continue
            d=((x-256)**2+(y-50)**2)**.5; k=ramp(RO,.30+r(.04)) if e>2 else ramp(ORO,.2+.3*((x+y)%2))
            if e>2 and (10<d<12.4 or d<3 or (d<10 and (abs(x-256)<1.2 or abs(y-50)<1.2))): k=ramp(ORO,.15+.03*d)
            elif e>2 and 13.5<d<16 and int(math.degrees(math.atan2(y-50,x-256))//30)%2: k=ramp(ORO,.35)
            f.px(x,y,k)
    for cx,ks in ((292,SED),(316,['6a5a8a','483a68','2e2448','1c1630','0e0a1a'])):
        for y in range(28,80):
            for sx in (-1,1):
                m=cx+sx*(3+min(4,(y-28)*.5)); w=2 if y<66 else 2+(y-66)*.16
                if y<31: m=cx+sx*2; w=3
                for x in range(round(m-w),round(m+w)+1): f.px(x,y,ramp(ks,.2+.12*(x-m+w)+r(.03)) if y<78 else ramp(ORO,.3+.3*(x%2)))
                if 70<y<76 and abs(y-73)<1: [f.px(round(m)+q,y,ORO[1]) for q in (-1,0,1)]
                if 70<y<77: f.px(round(m),y,ORO[1])
    for a,b in ((22,170),(178,334)):                             # reflejos del vidrio
        for q0 in range(a+26,b-34,54):
            for k in range(46):
                for q in (0,1,2,3,10): x,y=q0+k//2+q,76-k; f.px(x,y,mez(f.P[x,y],(255,255,255),.20))
        for x in range((a+b)//2,(a+b)//2+2): [f.px(x,y,NOG[1 if x%2 else 3]) for y in range(20,82)]
    # rotulo, cuadros antiguos y ventana de vitral
    f.R(344,14,434,34,NOG[3]); f.R(344,14,434,14,NOG[0]); f.R(346,16,432,32,'2e1a10'); f.txt('ARTE SACRO',389-f.ancho('ARTE SACRO')//2,20,ORO[:3],'120804')
    def marco(x,y,w,h):
        caja(f,x,y,x+w,y+h,ORO,.25,.3,.3); f.R(x+3,y+3,x+w-3,y+h-3,'2a1a14'); [f.mul(i,y+h+1+j,.75+.1*j) for i in range(x+1,x+w+2) for j in range(2)]
    marco(344,42,40,44)
    for y in range(46,83):                                       # paisaje con capilla
        for x in range(348,381): f.px(x,y,ramp(['e8c890','c89a68','8a9a80'],(y-46)/20) if y<60+3*math.sin(x/5) else ramp(['8a7a4a','5e5a34','34381f'],(y-60)/23+r(.06)))
    f.R(359,60,369,72,'f0e2c4'); f.R(369,62,371,72,'b8a27e'); [f.R(359+q,59-q,369-q,59-q,'8a3a24') for q in range(5)]; f.R(364,49,364,54,'5a3a20'); f.R(362,51,366,51,'5a3a20'); f.R(362,66,366,72,'4a2a18')
    marco(392,42,42,44)
    for y in range(46,83):                                       # naturaleza con velas y libro
        for x in range(396,431): f.px(x,y,ramp(['5a3a28','3a2418','1e120c'],.1+.02*(y-46)+.01*abs(x-413)) if y<74 else ramp(['8a5a34','5a3820'],(y-74)/9))
    for x in (403,423): f.R(x,58,x+3,73,'f4e8c8'); f.R(x+3,58,x+3,73,'c8b48c'); f.R(x,54,x+2,57,'ffd75a'); f.px(x+1,53,'fff6d0'); f.R(x-2,74,x+5,75,ORO[2]); [f.mul(x+1+i,55+j,1.25) for i in range(-5,6) for j in range(-5,6) if i*i+j*j<26]
    f.R(408,70,421,75,'f2e6cc'); f.R(414,69,415,75,'a08a66'); f.R(408,76,421,76,'7c2142')
    for y in range(14,88):                                       # vitral de colores
        for x in range(446,494):
            d=abs(x-470); top=14+(d/24)**2*18
            if y<top: continue
            b=min(24-d,y-top,87-y); 
            if b<3: k=ramp(NOG,.2+.2*b)
            elif d<1 or (y-30)%14==0 or (d in(12,)): k=c('2a2420')
            else: random.seed(int((x-446)//12)*31+int((y-30)//14)*7); k=ramp(random.choice((['fff2a0','f0b030','b87010'],['a8e0f8','3a96d0','1a5688'],['ffb0a0','d83a3a','8a1620'],['c8f0a0','4aa04a','1e5e2a'],['e0c0f8','8a50c0','4a2478'])),.12+.35*((x+y)%14)/14)
            f.px(x,y,k)
    [f.mul(x,88+j,.7+.1*j) for x in range(446,494) for j in range(2)]
    for y in range(YM+8,YM+72):                                  # luz de colores del vitral en el piso
        for x in range(410,496):
            u=x+(y-YM)*.55-452; 
            if 0<u<44 and int(u)%12>1: random.seed(int(u//12)*31+int((y-YM)//15)*7); q=random.choice(((1.18,1.12,.86),(.90,1.06,1.20),(1.22,.90,.88),(.94,1.18,.92),(1.08,.92,1.20))); f.mul(x,y,q)
    # alfombra larga
    for y in range(196,H-24):
        for x in range(214,299):
            b=min(x-214,298-x,y-196,H-25-y); k=ramp(BUR,.42+r(.05)+.10*((x+y)%2)) if b>7 else ramp(ORO,.35+.2*((x+y)%2)) if b in (2,6) else ramp(BUR,.62)
            if b>10 and (abs((x-256))+abs((y-196)%28-14)) in (8,9): k=ramp(ORO,.4)
            if b>10 and (abs((x-256))+abs((y-196)%28-14))<3: k=ramp(ORO,.25)
            f.px(x,y,k)
        f.mul(299,y,.78); f.mul(300,y,.88)
    for x in range(214,299,2): f.px(x,195,'f2dc8c'); f.px(x,H-24,'f2dc8c')
    for y in range(H):
        for i in range(8): f.px(i,y,ramp(CAL,.30+.06*i)); f.px(W-8+i,y,ramp(CAL,.78-.05*i))
        f.px(7,y,NOG[3]); f.px(W-8,y,NOG[3])
    for y in range(YM,H-16):
        for j in range(8): f.mul(8+j,y,.74+.03*j)
    for x in range(W):
        for y in range(6): f.px(x,y,ramp(NOG,.3+.1*y))
        for y in range(H-16,H): f.px(x,y,ramp(CAL,.28+.035*(y-H+16)+r(.012)))
        f.px(x,H-16,'ffffff'); f.px(x,H-15,NOG[2]); f.px(x,H-14,NOG[4])
    f.R(208,H-20,304,H-1,NOG[4])                                 # porton de madera de dos hojas, abierto
    for y in range(H-17,H):
        for x in range(232,281): f.px(x,y,ramp(['fff2d0','e8d0a0','c8a878'],.1+.04*(y-H+17)))
    for x0 in (212,281):
        for y in range(H-18,H):
            for x in range(x0,x0+20): f.px(x,y,ramp(NOG,.20+.02*(x-x0)+r(.03)) if (x-x0) not in (0,19) and (y-H+18)%9 else c(NOG[4]))
        f.R(x0+(16 if x0<240 else 2),H-10,x0+(17 if x0<240 else 3),H-8,ORO[1])
    f.R(208,H-20,304,H-20,NOG[0])
    return f
def vitrina_mesa(sel):
    f=Fa(100,54,5+sel); by=49; suelo(f,3,96,by-1,4,120)
    for x in (5,90): f.R(x,28,x+4,by-1,NOG[3]); f.R(x,28,x,by-1,NOG[1])
    caja(f,2,24,97,36,NOG,.18,.3,.3); f.R(6,30,93,30,NOG[4])
    for y in range(4,24):
        for x in range(4,96): f.px(x,y,ramp(BUR,.38+.2*(y-4)/20+.1*(x-4)/92+r(.03)))
    if sel==0:                                                   # caliz, libro y medallas
        disco(f,20,9,5,4,lambda x,y,d: ramp(ORO,.05+.09*(x-15))); f.R(19,12,21,16,ORO[2]); disco(f,20,18,5,2,lambda x,y,d: ramp(ORO,.1+.09*(x-15)))
        f.R(38,8,61,19,'8a5a34'); f.R(39,7,49,17,'fffaf0'); f.R(51,7,60,17,'f0e6d0'); [f.R(41,9+q*2,47,9+q*2,'a89878') for q in range(4)]; [f.R(53,9+q*2,58,9+q*2,'a89878') for q in range(4)]; f.R(50,7,50,18,'6a4424'); f.R(41,9,42,11,'c22430')
        [disco(f,74+q*9,10+4*(q%2),3,3,lambda x,y,d: ramp(MET,.1+.5*d)) for q in range(2)]; [f.R(73+q*9,4,75+q*9,6,'c22430') for q in range(2)]
    else:                                                        # candelabro, campanilla y rosario
        for q in (-6,0,6): f.R(20+q-1,6+abs(q)//3,20+q,12,'f4e8c8'); f.px(20+q-1,5+abs(q)//3,'ffd75a')
        f.R(13,12,27,13,MET[1]); f.R(19,13,21,18,MET[2]); disco(f,20,19,6,2,lambda x,y,d: ramp(MET,.1+.07*(x-14)))
        for y in range(8,19): [f.px(x,y,ramp(ORO,.1+.07*(x-42))) for x in range(48-(y-6)//2,50+(y-6)//2)]
        f.R(48,4,49,8,NOG[1])
        for a in range(0,360,18): f.R(76+round(11*math.cos(math.radians(a))),11+round(5*math.sin(math.radians(a))),77+round(11*math.cos(math.radians(a))),12+round(5*math.sin(math.radians(a))),'4a2a18'); 
        f.R(76,16,77,22,ORO[1]); f.R(74,18,79,18,ORO[1])
    f.R(2,2,97,3,NOG[1]); f.R(2,2,97,2,NOG[0]); f.R(2,23,97,23,NOG[0]); f.R(2,2,3,24,NOG[1]); f.R(96,2,97,24,NOG[3])
    for k in range(18):
        for q in (0,1,2,8,40,41): f.px(22+k+q,21-k,mez(f.P[22+k+q,21-k],(255,255,255),.38))
    return f,by,(2,97,24)
def escultura():                                                # figura de greda policromada en pedestal
    f=Fa(40,92,4); by=87; suelo(f,5,34,by-1,4,120); caja(f,6,56,33,by,CAL,.16,.3,.35); f.R(4,53,35,57,CAL[1]); f.R(4,53,35,53,'ffffff'); f.R(12,68,27,76,ORO[2]); f.R(12,68,27,68,ORO[0]); f.R(14,71,25,71,ORO[4]); f.R(14,73,23,73,ORO[4])
    for y in range(20,53):                                       # manto azul con borde dorado
        w=5+(y-20)*.27; 
        for x in range(round(20-w),round(20+w)+1):
            e=abs(x-20)/w; f.px(x,y,ramp(AZU,.22+.04*(x-20+w)+.08*math.sin(x*.9)) if e>.36 else ramp(MAR,.12+.05*abs(x-20)+.006*(y-20)))
            if .30<e<.42: f.px(x,y,ORO[2])
    disco(f,20,14,6,7,lambda x,y,d: ramp(AZU,.2+.05*(x-14))); disco(f,20,15,3.6,4.4,lambda x,y,d: ramp(['f8d8b8','dcae88','a87858'],.1+.5*d)); f.px(18,15,'3a241a'); f.px(22,15,'3a241a'); f.R(19,18,21,18,'b05a4a')
    [f.px(20+round(10*math.cos(math.radians(a))),12+round(10*math.sin(math.radians(a))),ORO[1 if a%30 else 0]) for a in range(180,361,10)]; f.R(17,30,23,33,'f0c8a4'); f.R(20,27,20,30,'f0c8a4')
    return f,by,(5,34,14)
def cordon():
    f=Fa(76,36,3); by=32; 
    for x in (6,68): suelo(f,x-3,x+3,by-1,2,120); f.R(x-1,7,x+1,by-1,ORO[2]); f.R(x-1,7,x-1,by-1,ORO[0]); f.R(x+1,7,x+1,by-1,ORO[3]); disco(f,x,5,3,3,lambda X,Y,d: ORO[0] if d<.3 else ORO[2]); disco(f,x,by-1,5,2,lambda X,Y,d: ramp(ORO,.2+.08*(X-x+5)))
    for x in range(8,67): 
        y=10+round(9*math.sin((x-7)/60*math.pi)); [f.px(x,y+q,ramp(BUR,(.1,.4,.7)[q]+(.15 if (x+q)%4==0 else 0))) for q in range(3)]
    return f,by,(4,70,6)
def meson():
    f=Fa(92,58,6); by=53; suelo(f,3,88,by,4,125); f.G(4,20,87,by,NOG,.20,.3,.35)
    for x in (9,36,63): caja(f,x,28,x+20,47,NOG,.32,.2,.25)
    for x in range(1,91): [f.px(x,15+j,ramp(PAR,k)) for j,k in enumerate((.02,.12,.2,.3,.8))]
    f.R(10,9,26,15,'fffaf0'); f.R(18,8,18,15,'b8a282'); f.R(12,11,16,11,'8a7458'); f.R(20,11,24,11,'8a7458'); f.R(34,6,38,15,'7c2142'); f.R(39,7,42,15,'2f6c48'); f.R(43,5,47,15,'a88230'); f.R(48,8,51,15,'2f86bf'); f.R(66,3,67,14,ORO[2]); f.R(60,1,74,6,'2f6c48'); f.R(60,1,74,1,'7fc090'); f.R(61,6,73,7,'fff2b0'); f.R(63,14,71,15,ORO[3]); return f,by,(4,87,20)
S.fondo(fondo()); S.pieza('mesa_plata',vitrina_mesa(0)); S.pieza('mesa_reliquias',vitrina_mesa(1)); S.pieza('escultura',escultura()); S.pieza('cordon',cordon()); S.pieza('meson',meson()); S.pieza('banca',mesa(70,12,NOG,None,None,9)); S.pieza('maceta',maceta(ORO,None,1.05,15))
for x in (58,134,226): S.pon('cordon',x-32+0,128)
S.pon('escultura',302,182); S.pon('mesa_plata',60,212); S.pon('mesa_reliquias',60,290); S.pon('mesa_plata',342,226); S.pon('mesa_reliquias',342,296); S.pon('meson',402,352); S.pon('banca',30,344)
S.pon('maceta',462,142); S.pon('maceta',162,362)
S.gente('guia_museo',448,322); S.gente('conny',256,300,3,'arriba',1)
S.muro(0,0,512,108); S.muro(0,0,8,384); S.muro(504,0,512,384); S.muro(0,366,212,384); S.muro(300,366,512,384)
S.ent=(256,346); S.sal=(232,368,280,384)
S.punto('guia',448,366,'Bienvenido. Aquí cuidamos bordados y platería de hace más de cien años.','Hablar'); S.punto('vestiduras',256,150,'Vestiduras bordadas a mano con hilo dorado.','Mirar',36); S.punto('escultura',322,192,'Figura de greda policromada hecha por artesanos del pueblo.','Mirar',26)
S.guarda('Reports/QA_Capturas/interiores/04_museo_sacro.png')
