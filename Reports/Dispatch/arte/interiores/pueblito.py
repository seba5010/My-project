# Pueblito de los Artesanos: patio techado con parras, puestos de madera, lamparas de calabaza y piso de colores. 22 x 13 casillas.
from salon import *
S=Salon('pueblito_artesanos','Pueblito de los Artesanos',704,416); W,H=S.W,S.H; YM=128
CAL=['fffaf0','f0e6d4','dccdb4','b8a688','8e7c60']; GRE=['e8a070','cc7848','a4562e','78381a','4c200c']; TIN=['c86a5a','6a9a7a','e0b050','5a8ab8','b07a9a']
LAN=(['ff8a7a','e0403a','a01c20'],['ffd870','f0a820','b87010'],['8ad8d0','2aa098','106860'],['d8a0f0','9850c0','5a2880'],['a8e080','58a838','2c6818'])
def fondo():
    f=Fa(W,H,171)
    for y in range(YM,H-14):                                     # piedra huevillo
        for x in range(8,W-8): u,v=x//10,y//8; a,b=(x+v%2*5)%10-4.5,y%8-3.5; d=math.hypot(a/5,b/4); k=((((x+v%2*5)//10)*37+v*71)%9-4)*.03; f.px(x,y,ramp(['e4dccc','c4b8a4','9c907c','6c6254','463e34'],.30+k+.34*d*d+(-.10 if a+b<-3 else 0)+r(.05)))
    for y in range(176,H-14):                                    # camino de baldosas tenidas
        for x in range(8,W-8):
            if not (300<=x<404 or 216<=y<268): continue
            u,v=x//26,(y-8)//26; a,b=x%26,(y-8)%26; h=(u*u*7+v*13+u*v*3)%5; c0=TIN[h]; f.px(x,y,ramp(PIED,.6+r(.08)) if a<2 or b<2 else mez(c(c0),c('ffffff' if a<4 or b<4 else '3a2a20'),(.30 if a<4 or b<4 else .10+.10*(a+b)/52)+r(.05)))
    f.G(8,0,W-9,YM-6,CAL,.14,.22,.20,.03)
    for x in range(8,W-8):                                       # zocalo de piedra
        for y in range(YM-30,YM):
            v=(y-YM+30)//10; a=(x+v*11)%22; k=((x+v*11)//22*7+v*5)%6*.06; f.px(x,y,ramp(PIED,.75) if a<1 or (y-YM+30)%10==0 else ramp(['ecd0a0','d0ac78','ac8450','7c5a34'],.2+k+r(.07)))
    oscuro(f,8,W-9,0,30,.5); oscuro(f,8,W-9,YM,9,.55)
    for x in range(8,W-8,58): f.G(x,0,x+7,YM-31,NOG,.1,.4,.2)
    [f.G(8,y,W-9,y+5,NOG,.2,.3,.3) for y in (14,)]
    n=f.ancho('PUEBLITO DE LOS ARTESANOS')
    caja(f,352-n//2-16,24,352+n//2+16,44,NEG,.3,.2,.2); f.txt('PUEBLITO DE LOS ARTESANOS',352-n//2,31,'ffffff',NEG[4])
    for s in (-1,1): disco(f,352+s*(n//2+8),34,5,5,lambda x,y,d:'e8413c' if d<.4 else 'ffffff')
    bordes(f,CAL,0,16,NEG[2]); 
    for y in range(YM,H-16): [f.mul(8+j,y,.74+.03*j) for j in range(8)]
    portal(f,352,NEG,42); felpudo(f,352,'HECHO A MANO',['a83a2a','7c2418','4c120c'])
    return f
def tela(f,x0,y0,x1,y1,k,s=0):                                  # telar con franjas y rombos
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): b=(y-y0+s)%22; ks=LAN[(k+(0 if b<8 else 1 if b<14 else 2))%5]; z=abs((x-x0)%10-5)+abs(b%8-4); f.px(x,y,ramp(BLA if (b<8 and z<3) else ks,.25+.2*(x-x0)/(x1-x0+1)+(.12 if (x+y)%2 else 0)+r(.03)))
    [f.R(x,y1+1,x,y1+4,LAN[k%5][1]) for x in range(x0,x1+1,2)]; f.R(x0-2,y0-2,x1+2,y0-1,PINO[2])
def puesto(tipo,rot,ks,seed):                                   # 104 de ancho: meson de madera, fondo y toldo
    f=Fa(112,116,seed); by=111; suelo(f,6,106,by-1,5,125)
    vetas(f,8,26,103,76,NOG[1:],12,.12); [f.mul(x,y,.60+.008*(y-26)) for x in range(8,104) for y in range(26,60)]
    for x in (6,100): [f.px(x+i,y,ramp(PINO,.1+.2*i)) for y in range(12,by) for i in range(5)]
    def cosa(x,y,n):
        if tipo=='telar': f.G(x,y-9,x+15,y,LAN[n%5],.0,.5,.4); f.R(x,y-5,x+15,y-4,LAN[(n+2)%5][0])
        if tipo=='vidrio': k=(CEL2,VER,ROJ,ORO,AZU)[n%5]; f.G(x+3,y-13,x+9,y,k,.0,.5,.3); f.R(x+5,y-17,x+7,y-13,k[1]); f.R(x+4,y-11,x+4,y-4,'ffffff'); disco(f,x+13,y-3,3,3.4,lambda X,Y,d: ramp(k,.1+.6*d))
        if tipo=='greda': disco(f,x+8,y-6,7,6.5,lambda X,Y,d: ramp(GRE,.10+.05*(X-x)+.2*d)); f.R(x+5,y-14,x+11,y-11,GRE[1]); f.R(x+4,y-15,x+12,y-14,GRE[0]); f.R(x+2,y-7,x+14,y-6,BLA[0] if n%2 else NEG[2])
        if tipo=='joyas': f.G(x,y-6,x+15,y,NEG,.2,.4,.3); [disco(f,x+3+q*5,y-4,1.8,1.8,lambda X,Y,d: (('9affff','2a90c8'),('ffb0d0','c83a78'),('fff0a0','d89a20'))[(q+n)%3][d>.4]) for q in range(3)]; f.R(x,y-7,x+15,y-7,ZN2[0])
        if tipo=='frutos': f.G(x,y-7,x+16,y,PINO,.1,.5,.4); [disco(f,x+3+q%4*3.6,y-8-q//4*2.4,2.2,1.9,lambda X,Y,d: ramp((['ffc080','e8802a','a04c10'],['c07850','80402a','401a10'],['e8d08a','b8923a','705018'])[n%3],.1+.6*d)) for q in range(7)]
        if tipo=='cuero': f.G(x+1,y-11,x+14,y,(NOG,GRE,PINO)[n%3],.1,.5,.4); f.R(x+1,y-6,x+14,y-5,(NOG,GRE,PINO)[n%3][-1]); f.R(x+7,y-7,x+8,y-4,ORO[1]); [f.px(x+4+q,y-12-round(2*math.sin(q/7*math.pi)),NOG[3]) for q in range(8)]
    CEL2=['d0f8ff','70d8f0','2898c0','145a7c']
    if tipo=='telar': tela(f,14,38,40,70,0); tela(f,46,38,68,66,2,6); tela(f,74,38,96,70,4,3)
    elif tipo=='cuero': 
        for q in range(4): x=14+q*22; f.R(x+7,36,x+8,42,NOG[1]); [f.px(X,42+j,ramp((GRE,NOG,PINO)[q%3],.2+.03*j+.03*(X-x))) for j in range(18) for X in range(x+round(2*math.sin(j/5)),x+15-round(2*math.sin(j/5)))]; f.R(x+6,50,x+9,52,ORO[1])
    else:
        f.R(12,54,99,56,PINO[1]); f.R(12,57,99,57,NOG[4]); [cosa(14+q*17,53,q+1) for q in range(5)]
    vetas(f,3,74,108,84,PINO,6,.1); f.R(3,74,108,74,PINO[0]); f.R(3,85,108,85,NOG[4])
    for y in range(86,by): [f.px(x,y,ramp(NOG,.28+(.3 if (x-6)%14==0 else 0)+.1*(y-86)/25+r(.03))) for x in range(6,106)]
    [f.mul(x,86+j,.6+.13*j) for x in range(6,106) for j in range(3)]; [cosa(8+q*20,80,q*2+seed) for q in range(5)]
    for x in range(0,112):                                       # toldo a franjas con caida ondulada
        k2=ks if (x//14)%2==0 else BLA
        for y in range(6,32+round(3*math.sin(x%14/14*math.pi))): f.px(x,y,ramp(k2,.08+.013*(y-6)+(.22 if y>27 else 0)+(.12 if x%14==0 else 0)+r(.02)))
    f.R(0,5,111,6,ramp(ks,.05)); n=f.ancho(rot)//2+4; caja(f,56-n,92,56+n,105,PINO,.2,.2,.3); f.txt(rot,56-n+4,95,NOG[4],None); [f.mul(x,36+j,.7+.08*j) for x in range(8,104) for j in range(4)]
    return f,by,(4,108,34)
def movil(seed):                                                # calabaza con piezas de greda colgando
    f=Fa(52,124,seed); x=26; f.R(x,0,x,14,NOG[3]); disco(f,x,20,6,7,lambda X,Y,d: ramp(PINO,.05+.03*(X-20)))
    for y in range(26,46): w=6+(y-26)*.62; [f.px(round(x+e),y,ramp(PINO,.12+.35*(e+w)/(2*w)+(.3 if y>42 else 0)+(.25 if y in (32,37) and round(e)%4==0 else 0)+r(.03))) for e in range(-19,20) if abs(e)<=w]
    [disco(f,x,45,16,2.6,lambda X,Y,d:'ffe49a' if d<.8 else NOG[3])]
    for q in range(5):
        X0=x-14+q*7; L=random.randint(36,62); [f.px(X0,y,NOG[3]) for y in range(46,46+L)]
        for y in range(52,46+L,9): k=random.choice((GRE,GRE,TUR2,PINO)); disco(f,X0,y,2.8,3.3,lambda X,Y,d: ramp(k,.1+.6*d))
        disco(f,X0,46+L,3.6,4.6,lambda X,Y,d: ramp(GRE,.1+.6*d))
    return f,122,None
TUR2=['b8f4f0','58d4d8','28a8b4','147884','0a4c58']
def parra(seed,w=150):                                          # parron con uvas que cuelga desde arriba
    f=Fa(w,64,seed); [f.R(0,y,w-1,y+3,NOG[2]) for y in (4,20)]; [f.R(0,y,w-1,y,NOG[0]) for y in (4,20)]
    for _ in range(w):
        x,y=random.randint(4,w-5),max(3,min(42,random.gauss(18,11))); k=random.uniform(.15,.75); R0=random.uniform(4,6.5); disco(f,x,y,R0,R0*.8,lambda X,Y,d: ramp(VER,k+.15*d+(-.2 if abs((X-x)-(Y-y))<1 else 0)+r(.04)) if d<.75 or (X+Y)%3 else None)
    for _ in range(w//22):
        x,y=random.randint(12,w-13),random.randint(24,40)
        for j in range(6): [disco(f,x+(i-(5-j)/2)*4,y+j*3.3,2.3,2.3,lambda X,Y,d: ramp(['e8a8e8','9848a8','5c2070','301040'],.05+.75*d)) for i in range(6-j)]
    return f,62,None
S.fondo(fondo())
for i,(t,rt,ks,x,y) in enumerate((('telar','TELAR',ROJ,14,206),('greda','GREDA',GRE,132,206),('vidrio','VIDRIO',AZU,462,206),('joyas','PIEDRAS',VER,580,206),('cuero','CUERO',PINO,18,372),('frutos','FRUTOS SECOS',ORO,574,372))): S.pieza(t,puesto(t,rt,ks,3+i)); S.pon(t,x,y)
K=lambda ks:[*ks,ks[-1]]
S.pieza('mesa',mesa(56,30,K(GRE),None,servida(1),3)); [S.pieza('silla_'+k,silla(K(PINO),k,LAN[2]+LAN[2][-1:]*3,6)) for k in ('este','oeste')]; S.pieza('maceta',maceta(GRE,['ff9ab8','f04a7a','a8204c'],1.1,6)); S.pieza('verde',maceta(ROJ,None,1.25,9)); S.pieza('arbol',arbol(VER,['ffb0a0','e8504a','a02020'],71,.9)); S.pieza('movil',movil(4)); S.pieza('parra',parra(5))
S.pon('mesa',190,370); S.pon('silla_este',164,370); S.pon('silla_oeste',252,370); S.pon('arbol',452,380); S.pon('verde',262,186); S.pon('maceta',408,186); S.pon('verde',414,396); S.pon('maceta',128,398)
S.pon('movil',212,124); S.pon('movil',440,124); S.pon('parra',14,66); S.pon('parra',100,70); S.pon('parra',456,70); S.pon('parra',540,66)
S.gente('artesana',300,180)
S.muro(0,0,704,134); S.muro(0,0,8,416); S.muro(696,0,704,416); S.muro(0,398,320,416); S.muro(384,398,704,416)
S.ent=(352,384); S.sal=(326,402,378,416)
S.punto('telar',66,220,'Cada manta me toma tres semanas. Toque la lana, es de verdad.','Hablar'); S.punto('greda',186,220,'Ollas de greda para el pastel de choclo.','Mirar'); S.punto('joyas',634,220,'Piedras azules sacadas del cerro.','Mirar')
S.guarda('Reports/QA_Capturas/interiores/05_pueblito_artesanos.png')
