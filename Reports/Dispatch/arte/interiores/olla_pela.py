# Restaurante La Olla Pelá: galpon campestre de vigas a la vista, muros rojos y zocalo amarillo, fogon y mesas de madera. 20 x 13 casillas.
from salon import *
S=Salon('olla_pela','Restaurante La Olla Pelá',640,416); W,H=S.W,S.H; YM=124
RJ=['ff9468','ee5a34','cc3a20','9c2614','6a160c','440c06']; AM=['ffe890','f8c83a','dc9c1c','a87012','6e460a']; VIG=['c88c58','a06840','78492a','55321b','361e10','20110a']; BAL=['e8b490','d0906a','b06c4a','864c32','5c3020','3c1e12']; NEGR=['5a5450','3a3532','262220','181514','0c0a0a']
def fondo():
    f=Fa(W,H,101)
    for y in range(YM,H-14):                                     # baldosa de greda en espina
        for x in range(8,W-8):
            u,v=(x-8),(y-YM); bl=(u//32+v//32)%2; a,b=(u%32,v%32) if bl else (v%32,u%32); n=b//11; q=b%11; random.seed((u//32)*31+(v//32)*77+n*13); k=random.uniform(-.09,.09); random.seed(x*7919+y*104729)
            f.px(x,y,ramp(BAL,.24+k+.12*v/280+r(.03)+(.30 if q==10 or a==31 or (b//11)*11+10>31 and b==31 else -.08 if q==0 or a==0 else 0)))
    # muro rojo con zocalo amarillo
    f.G(8,24,631,88,RJ,.18,.24,.18,.03); f.G(8,89,631,YM-6,AM,.14,.24,.26,.03)
    for _ in range(420): x,y=random.randint(9,630),random.randint(26,YM-8); [f.mul(x+q,y,random.choice((.93,1.05))) for q in range(random.randint(1,4))]
    for x in range(8,632):
        f.px(x,88,RJ[4]); f.px(x,89,AM[0]); [f.px(x,YM-6+j,ramp(VIG,.35+.09*j)) for j in range(6)]
    oscuro(f,8,631,YM,9,.55)
    # techo: planchas claras con vigas y tijerales de madera
    for y in range(0,26):
        for x in range(W): q=(x%9)/9; f.px(x,y,ramp(['f8e6c0','d8bc8c','a8865a','705434'],.18+.38*abs(q-.4)+.018*y+r(.02)))
    for x0 in range(20,W,86):
        for y in range(0,26):
            for i in range(9): f.px(x0+i,y,ramp(VIG,(.05,.2,.3,.38,.45,.55,.65,.8,.95)[i]+r(.03)))
        f.R(x0-2,20,x0+10,25,VIG[2]); f.R(x0-2,20,x0+10,20,VIG[0])
    vetas(f,0,24,W-1,34,VIG,11,.22,largo=150)
    for x in range(W): f.px(x,24,VIG[0]); f.px(x,35,VIG[5]); f.mul(x,36,.55); f.mul(x,37,.68); f.mul(x,38,.8); f.mul(x,39,.9)
    # letrero pintado: olla de greda humeante y plato
    caja(f,214,42,426,82,VIG,.2,.3,.3); f.G(217,45,423,79,['3a5a3a','264028','162818'],.15,.3,.3,.03)
    grande(f,'LA OLLA PELA',292,50,ORO[:3],'4a2a08'); linea(f,292+f.ancho('LA OLLA PEL')*2+9,48,292+f.ancho('LA OLLA PEL')*2+12,45,ORO[0],2)
    f.txt('COCINA CON FUEGO',320-f.ancho('COCINA CON FUEGO',L3)//2+34,69,'fff2d0',None,L3)
    disco(f,250,66,20,11,lambda x,y,d: ramp(NEGR,.12+.02*(x-230)+.02*(y-55))); disco(f,250,58,20,5,lambda x,y,d: ramp(['e88a5a','b0522c','6a2a14'],.1+.5*d) if d<.75 else NEGR[0]); disco(f,250,57,14,2.6,lambda x,y,d: 'e8a83a' if (x+y)%4 else '7fbf4a'); f.R(227,62,231,65,NEGR[1]); f.R(269,62,273,65,NEGR[2])
    for q in (-8,1,9): [f.px(250+q+round(2*math.sin(j/2.2+q)),52-j,mez(f.P[250+q,52-j],(255,255,255),.55-.05*j)) for j in range(7)]
    # horno de barro y cocina a lena contra el muro izquierdo
    disco(f,66,94,42,42,lambda x,y,d: ramp(['f0c8a0','d8a078','b07850','7c5034','4e3020'],.14+.35*d+.006*(x-24)+r(.03)) if y<YM-4 else None); disco(f,66,104,17,17,lambda x,y,d: NEGR[3] if y<YM-4 and d>.8 else ramp(['ffe890','ff9a2a','d84a10','5a1a08'],.05+.8*d+r(.1)) if y<YM-4 else None)
    for y in range(YM-14,YM+4): 
        for x in range(20,113): f.px(x,y,ramp(['d0a890','a88068','7c5a48','503828'],.2+.3*((y-YM+14)//6%2)*.4+(.4 if (y-YM+14)%6==5 or (x+((y-YM+14)//6)*7)%14==0 else 0)+r(.05)))
    f.R(18,YM-16,115,YM-13,BAL[0]); f.R(18,YM-13,115,YM-13,BAL[3]); f.R(58,40,74,54,'b07850'); f.R(56,38,76,41,'d8a078'); [f.mul(x,YM+4+j,.6+.1*j) for x in range(18,116) for j in range(4)]
    [f.mul(x,y,(1+.20*(1-((x-66)/60)**2-((y-YM-8)/22)**2),1+.10*(1-((x-66)/60)**2-((y-YM-8)/22)**2),1)) for x in range(8,126) for y in range(YM+4,YM+30) if ((x-66)/60)**2+((y-YM-8)/22)**2<1]
    for i in range(5): disco(f,124+i*9,YM-2,4.4,4.4,lambda x,y,d: ramp(['e8c088','c08a50','6e4622'],.1+.8*d)); 
    for i in range(4): disco(f,128+i*9,YM-9,4.4,4.4,lambda x,y,d: ramp(['e8c088','c08a50','6e4622'],.15+.8*d))
    # utensilios, trenzas de ajo y ajies colgando
    f.R(120,46,200,48,VIG[1]); f.R(120,46,200,46,VIG[0]); f.R(120,49,200,49,VIG[4])
    for x,t in ((128,0),(144,1),(158,2),(174,0),(190,1)):
        if t==0: f.R(x,49,x+1,60,NEG[1]); disco(f,x+.5,66,7,6.4,lambda X,Y,d: ramp(COB,.08+.06*(X-x+7)+.2*d))
        elif t==1: [disco(f,x+(q%2)*4-2,54+q*4,3,2.8,lambda X,Y,d: ramp(['fffaf0','e8dcc4','b8a282'],.1+.6*d)) for q in range(6)]; f.R(x,49,x,53,'a89060')
        else: [linea(f,x+(q%3)*2-2,51+q*3,x+(q%3)*3-3,57+q*3,('e8413c','c22430','ff7a4a')[q%3],2) for q in range(7)]; f.R(x,49,x,52,'4c7a34')
    # ventanal al patio con parron, y puerta
    def ventanal(x0,x1):
        caja(f,x0-5,44,x1+5,104,VIG,.18,.3,.3)
        for y in range(49,100):
            for x in range(x0,x1+1): f.px(x,y,ramp(['bfe8fa','e6f6fc'],(y-49)/30) if y<72+4*math.sin(x/6.) else ramp(['a8cf5a','6c9a38','3a6424'],(y-70)/30+r(.08)))
        for q in range(260): x,y=random.randint(x0,x1),49+int(abs(random.gauss(0,8))); f.R(x,y,x+1,y+1,ramp(VER,random.random()*.8)) if y<72 else None
        for q in range(5): X=random.randint(x0+6,x1-6); [disco(f,X+(j%3)*2-2,60+j*1.6,1.8,1.8,lambda a,b,d: ramp(['b08ae0','6a3fa0','3a1e60'],.1+.7*d)) for j in range(7)]
        for x in (x0+(x1-x0)//3,x0+2*(x1-x0)//3): f.R(x,49,x+2,100,VIG[1]); f.R(x+2,49,x+2,100,VIG[4])
        f.R(x0,74,x1,75,VIG[1]); f.R(x0,76,x1,76,VIG[4]); f.R(x0-7,102,x1+7,106,VIG[0]); f.R(x0-7,107,x1+7,107,VIG[4])
    ventanal(450,528)
    caja(f,560,46,612,YM-1,VIG,.18,.3,.3)
    for y in range(51,YM):
        for x in range(565,608):
            u=(x-565)%11; f.px(x,y,ramp(VIG,.30+.03*u+.05*math.sin(y/5+x//11)+r(.03)+(.4 if u==10 else 0)))
    for y0 in (60,104): f.R(565,y0,607,y0+4,NEG[2]); [f.px(x,y0+2,MET[1]) for x in range(568,606,8)]
    disco(f,600,84,2.4,2.4,lambda x,y,d:ORO[1])
    # estanteria baja con platos y greda, pizarra
    for y0 in (96,):
        pass
    caja(f,214,90,426,YM+4,VIG,.20,.3,.3); f.R(212,88,428,92,VIG[0]); f.R(212,93,428,93,VIG[4]); 
    for i,x in enumerate(range(222,416,34)): f.R(x,98,x+28,YM-1,VIG[5]); [f.px(x+q,YM-1,VIG[1]) for q in range(29)]; [disco(f,x+7+q*7,112,4.6,7,lambda X,Y,d: ramp(BLA,.05+.4*d) if i%2 else ramp(BAL,.2+.5*d)) for q in range(3)]
    for i,x in enumerate(range(228,416,22)):
        t=i%4
        if t==0: disco(f,x+4,82,7,6,lambda X,Y,d: ramp(NEGR,.1+.05*(X-x+3)+.3*d)); f.R(x-3,77,x+11,78,NEGR[0])
        elif t==1: f.R(x,74,x+7,88,'b8d8e4'); f.R(x+1,78,x+6,87,('e8a83a','c22430','7fbf4a')[i%3]); f.R(x,73,x+7,75,PINO[1]); f.px(x+1,79,'ffffff')
        elif t==2: disco(f,x+4,84,8,4.6,lambda X,Y,d: ramp(BAL,.1+.6*d)); [disco(f,x+q,80,3,3,lambda X,Y,d: ramp(['ffb0a0','e8413c','8a1620'],.1+.7*d)) for q in (0,5,9)]
        else: f.R(x+2,70,x+6,88,('2c6a30','8a4a26')[i%2]); f.R(x+3,66,x+5,70,('2c6a30','8a4a26')[i%2]); f.R(x+2,78,x+6,83,'fffaf0'); f.R(x+2,70,x+2,88,'c8e8a8')
    [f.mul(x,YM+5+j,.6+.1*j) for x in range(214,428) for j in range(4)]
    # bordes
    for y in range(H):
        for i in range(8): f.px(i,y,ramp(RJ if y<H-60 else AM,.42+.05*i+r(.02))); f.px(W-8+i,y,ramp(RJ if y<H-60 else AM,.90-.05*i+r(.02)))
        f.px(7,y,VIG[3]); f.px(W-8,y,VIG[4])
    for y in range(YM,H-16):
        for j in range(8): f.mul(8+j,y,.72+.03*j)
    for x in range(W):
        for y in range(H-16,H): f.px(x,y,ramp(AM,.20+.035*(y-H+16)+r(.02)))
        f.px(x,H-16,'fff6c8'); f.px(x,H-15,RJ[2]); f.px(x,H-14,RJ[3])
    # luz que entra por el ventanal
    for y in range(YM+6,YM+110):
        for x in range(380,560):
            u=x+(y-YM)*.55-476
            if 0<u<78 and u%27>2: f.mul(x,y,(1.17,1.14,1.02))
    # entrada en arco de madera tallada
    f.R(276,H-24,364,H-1,VIG[4])
    for x0 in (276,351):
        for y in range(H-26,H): [f.px(x0+i,y,ramp(VIG,.08+.06*i+r(.03))) for i in range(14)]
        f.R(x0-1,H-27,x0+14,H-25,VIG[0])
    for y in range(H-18,H):
        for x in range(290,351): f.px(x,y,ramp(['fff6d8','ecd8a8','ccae7c'],.1+.04*(y-H+18)))
    for y in range(H-48,H-26):
        for x in range(262,379):
            b=min(x-262,378-x,y-H+48,H-27-y); f.px(x,y,ramp(['b8402a','8a2818','5a140c'],.3+r(.1)+.2*((x+y)%2)) if b>2 else c(AM[1] if b==1 else '300a06'))
    f.txt('LA OLLA PELA',320-f.ancho('LA OLLA PELA')//2,H-41,ORO[:3],'300a06'); [f.mul(x,H-26,.7) for x in range(262,379)]
    return f
def fogon():                                                    # olla negra grande sobre el fuego
    f=Fa(76,84,7); cx=38; by=78; suelo(f,6,70,by-2,6,125)
    for a in range(0,360,26): x=cx+27*math.cos(math.radians(a)); y=68+8*math.sin(math.radians(a)); disco(f,x,y,6.4,5,lambda X,Y,d: ramp(['d8d0c8','a89c92','746a62','443c38'],.15+.6*d+r(.04)))
    disco(f,cx,66,22,6,lambda x,y,d: ramp(['ffd75a','ff8a2a','c83a10','4a140a'],.1+.7*d+r(.15)))
    for q in range(-16,17,4): h=random.randint(8,17); [f.px(cx+q+round(1.6*math.sin(j/2.)+e),64-j,ramp(['fff6b0','ffc83a','ff7a1a','d83a10'],j/h+.2*abs(e))) for j in range(h) for e in (-1,0,1) if abs(e)<=1.6*(1-j/h)+.4]
    for a in (-22,22): linea(f,cx+a,74,cx+a//3,6,NEG[2],2)
    f.R(cx-9,5,cx+10,7,NEG[1]); f.R(cx,8,cx+1,24,NEG[1])
    disco(f,cx,44,20,16,lambda x,y,d: ramp(NEGR,.10+.018*(x-18)+.014*(y-28)+r(.02)) if y>34 else None); disco(f,cx,34,20,6,lambda x,y,d: NEGR[0] if d>.78 else ramp(['f0a050','c86a2a','7a3614'],.1+.5*d)); [disco(f,cx+q,34+q%3-1,2.4,1.6,lambda x,y,d:k) for q,k in ((-10,'ffd75a'),(-3,'7fbf4a'),(4,'e8413c'),(11,'fff2c8'))]
    [f.px(cx+round(20*math.cos(math.radians(a))),34-round(12*math.sin(math.radians(a))),NEG[0]) for a in range(0,181,3)]
    for q in (-9,0,9): [f.P.__setitem__((cx+q+round(2.4*math.sin(j/2.6+q)),26-j),(255,255,255,200)) for j in range(0,20) if j%7<6]
    return f,by,(10,66,18)
def cosas(n):
    def g(f,x0,y0,x1,y1):
        m=(x0+x1)//2; y=(y0+y1)//2; disco(f,m,y,8,4.4,lambda X,Y,d: ramp(BAL,.1+.6*d)); disco(f,m,y-1,5.4,2.6,lambda X,Y,d: 'e8a83a' if (X+Y)%3 else '7fbf4a')
        if n: plato(f,x0+12,y+4,'a8562a','f2dcae'); plato(f,x1-12,y-3,'e8413c','7fbf4a'); vaso(f,x0+22,y-4,'8a1424'); vaso(f,x1-25,y+8,'8a1424'); disco(f,x1-10,y+7,4,2.4,lambda X,Y,d: ramp(['ffdc9a','d9924a','8a5020'],.1+.6*d))
    return g
def pilar():
    f=Fa(22,150,5); pie=145; suelo(f,5,16,pie,4,120)
    for y in range(2,pie):
        for i in range(11): f.px(5+i,y,ramp(VIG,(.05,.12,.2,.28,.32,.38,.44,.52,.62,.75,.92)[i]+.05*math.sin(y/7+i)+r(.03)))
    f.R(3,pie-9,18,pie,BAL[2]); f.R(3,pie-9,18,pie-9,BAL[0]); f.R(3,pie,18,pie,BAL[5]); f.R(8,40,13,40,NEG[2]); f.R(9,41,12,52,'ffe9a0'); f.R(8,41,8,53,NEG[2]); f.R(13,41,13,53,NEG[2]); f.R(8,53,13,54,NEG[1]); f.R(10,43,11,49,'ffffff')
    return f,pie,(4,17,9)
S.fondo(fondo()); S.pieza('fogon',fogon()); S.pieza('pilar',pilar()); S.pieza('maceta',maceta(BAL[:5],['ffe07a','f0a020','a86010'],1.1,14))
for n in (0,1,2): S.pieza(f'mesa{n}',mesa(66,30,['f0b888','cc8450','a45e32','78401e','502812','341808'],None,cosas(n%2),50+n))
for k in ('sur','norte','este','oeste'): S.pieza('silla_'+k,silla(['e0a070','b87444','8e5230','66371c','44220f','2a1408'],k,['f0d8a0','d8b46a','b08a40','7c5c24'],7))
def grupo(x,y,n):
    S.pon(f'mesa{n}',x,y)
    for q in (8,40): S.pon('silla_sur',x+q,y-32); S.pon('silla_norte',x+q,y+16)
    S.pon('silla_este',x-22,y-4); S.pon('silla_oeste',x+69,y-4)
grupo(52,254,1); grupo(52,356,0); grupo(196,254,0); grupo(420,246,1); grupo(530,346,0) if 0 else grupo(516,352,1); grupo(400,352,0)
S.pon('fogon',284,232); S.pon('pilar',176,300) if 0 else None
S.pon('pilar',160,296); S.pon('pilar',372,296); S.pon('maceta',590,150); S.pon('maceta',12,398); S.pon('maceta',592,398); S.pon('maceta',432,146)
S.gente('garzona_trenza',278,154); S.gente('conny',320,310,3,'arriba',1)
S.muro(0,0,640,132); S.muro(0,0,8,416); S.muro(632,0,640,416); S.muro(0,398,290,416); S.muro(350,398,640,416)
S.ent=(320,372); S.sal=(296,400,344,416)
S.punto('garzona',384,212,'¡Pase nomás! La olla está pelada de tanto servir cazuela.','Hablar'); S.punto('fogon',322,244,'Cazuela al fuego de leña. ¡Qué rico olor!','Mirar',38)
S.guarda('Reports/QA_Capturas/interiores/11_olla_pela.png')
