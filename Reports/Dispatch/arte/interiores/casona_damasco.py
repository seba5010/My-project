# Hotel Casona del Damasco: muro de barro, piedra laja, mimbre, quitasoles de vela y piscina. 22 x 13 casillas.
from salon import *
S=Salon('casona_damasco','Hotel Casona del Damasco',704,416); W,H=S.W,S.H; YM=128
BAR=['dcae74','c8965a','b07e46','8c6032','64421e']; OSC=['8a6a4e','6a4c34','4e3622','342214','1e120a']; LAJ=['d8c4a4','bca484','98805f','74604a']
def fondo():
    f=Fa(W,H,131); P=[(random.uniform(8,W-8),random.uniform(YM,H)) for _ in range(330)]; C=[random.uniform(-.16,.2) for _ in P]
    G={}
    for n,(a,b) in enumerate(P): G.setdefault((int(a)//40,int(b)//40),[]).append(n)
    for y in range(YM,H-14):                                     # piedra laja irregular
        for x in range(8,W-8):
            L=sorted((math.hypot(x-P[n][0],(y-P[n][1])*1.15),n) for i in(-1,0,1) for j in(-1,0,1) for n in G.get((x//40+i,y//40+j),[]))[:2]
            if len(L)<2: continue
            e=L[1][0]-L[0][0]; f.px(x,y,ramp(PIED,.72+r(.08)) if e<2 else ramp(LAJ,.32+C[L[0][1]]+(-.14 if e<4 and y<P[L[0][1]][1] else .12 if e<4 else 0)+r(.06)))
    for y in range(YM,YM+34):                                    # vereda de cemento junto al muro
        for x in range(8,W-8): f.px(x,y,ramp(['ece0cc','d6c8b0','b8a88e'],.25+.01*(y-YM)+r(.05)+(.3 if x%64==0 else 0)))
    f.R(8,YM+34,W-9,YM+35,PIED[4])
    for y in range(204,H-14):                                    # terraza clara de la piscina
        for x in range(392,W-8): f.px(x,y,ramp(BLA,.16+r(.03)+(.18 if (x-392)%44==0 or (y-204)%30==0 else 0)+.1*(y-204)/200))
    f.R(390,204,391,H-15,PIED[3]); f.R(392,203,W-9,204,PIED[3])
    agua(f,436,560,236,368); agua(f,586,676,236,322)
    muro_patio(f,BAR,OSC,YM)
    for _ in range(260): x,y=random.randint(12,W-13),random.randint(20,YM-10); [f.mul(x+i,y,1.05 if _%2 else .94) for i in range(random.randint(2,9)) if x+i<W-9]
    for x in (8,150,300,450,600): f.G(x,16,x+9,YM-7,OSC,.2,.3,.2)
    for x,t in ((184,'1'),(334,'2'),(560,'3')): puerta_pieza(f,x,PINO,t,64,YM,34,OSC,False)
    ventana_pieza(f,246,OSC,60,34,34,None); ventana_pieza(f,398,OSC,60,34,34,None); ventana_pieza(f,640,OSC,60,34,34,None)
    for x in (166,312,462,614): farol_muro(f,x,44)
    grande(f,'CASONA DEL DAMASCO',20,30,ORO[:3],OSC[4]) if 0 else None
    vetas(f,18,40,140,78,OSC[1:4]+['1e120a'],13,.1); f.R(18,40,140,40,OSC[0]); [f.mul(x,79+j,.6+.15*j) for x in range(20,143) for j in range(3)]
    f.txt('HOTEL',79-f.ancho('HOTEL')//2,45,'fff2d0',NEG[4]); f.txt('CASONA DEL',79-f.ancho('CASONA DEL')//2,56,ORO[:3],NEG[4]); f.txt('DAMASCO',79-f.ancho('DAMASCO')//2,67,ORO[:3],NEG[4])
    bordes(f,BAR,0,16,OSC[2]); portal(f,250,OSC); felpudo(f,250,'BIENVENIDOS',['a07844','7c5a30','563c1c']); 
    for y in range(YM,H-16): [f.mul(8+j,y,.74+.03*j) for j in range(8)]
    return f
def vela():                                                     # quitasol de vela triangular en postes negros
    f=Fa(150,130,6); by=124; k1=['f8c070','e89a3c','c87420','965010']; k2=['fffaee','f0e4cc','d0c0a0','a09070']
    for x in (8,138): suelo(f,x-6,x+10,by-1,3,110); [f.px(x+i,y,ramp(NEG,.1+.2*i)) for y in range(14,by) for i in range(4)]
    for x in range(10,140):
        u=(x-10)/130; y0=16+10*math.sin(u*math.pi); y1=44-14*math.sin(u*math.pi)+4*math.cos(u*9)*0
        for y in range(round(y0),round(y1)+14):
            tri=abs(((u*6)%1)-.5)*2; ks=k2 if (y-y0)/(y1+14-y0)>tri else k1; f.px(x,y,ramp(ks,.12+.25*(y-y0)/(y1-y0+14)+.08*u+r(.02)))
        f.px(x,round(y0),'fff0c8'); f.px(x,round(y1)+14,k1[3])
    for x0,x1 in ((10,8),(139,140)): linea(f,x0,18,x1,14,NEG[0],1)
    return f,by,(4,12,8)
def mesita():
    f=Fa(48,34,8); suelo(f,6,42,30,4,110)
    disco(f,24,20,20,10,lambda x,y,d: ramp(PINO,.45+.012*(x-24)+(.26 if (x+y//2*2)%4==0 else 0)+(.15 if y%4==0 else 0)+r(.03))); disco(f,24,14,20,9,lambda x,y,d: ramp(PINO,.14+(.22 if (x+y)%5==0 else 0)+.12*d+r(.03)))
    disco(f,24,13,6,3,lambda x,y,d: ramp(['d98a5c','984e2c','4c2210'],.3+.4*d)); [f.R(22+q*2,4+abs(q-1)*3,23+q*2,12,VER[1+q%3]) for q in range(-1,4)]; return f,30,(4,44,18)
S.fondo(fondo()); S.pieza('vela',vela()); S.pieza('sillon',sillon_mimbre(PINO,BLA,34)); S.pieza('sofa',sillon_mimbre(PINO,BLA,70,9)); S.pieza('mesita',mesita()); S.pieza('cactus',cactus(VER,3)); S.pieza('cactus2',cactus(VER,14,2,40)); S.pieza('damasco',arbol(VER,['ffd07a','ff9a2a','d86a10'],41)); S.pieza('reposera',reposera(BLA)); S.pieza('recepcion',recepcion(OSC,PINO,ORO,150))
S.pon('sofa',46,196); S.pon('sillon',22,250); S.pon('sillon',132,250); S.pon('mesita',68,240); S.pon('cactus',10,174); S.pon('cactus2',128,172); S.pon('cactus',600,170); S.pon('damasco',30,370); S.pon('damasco',286,356); S.pon('recepcion',226,220); S.pon('vela',420,226); S.pon('reposera',396,320); S.pon('reposera',396,392); S.pon('reposera',592,394); S.pon('reposera',640,394); S.pon('cactus2',340,398)
S.gente('recepcionista',300,190)
S.muro(0,0,704,134); S.muro(0,0,8,416); S.muro(696,0,704,416); S.muro(0,398,222,416); S.muro(278,398,704,416); S.muro(430,230,566,376); S.muro(580,230,684,330)
S.ent=(250,386); S.sal=(226,402,274,416)
S.punto('recepcion',300,234,'Pase a la piscina, el agua está rica. Los damascos son gratis si caen solos.','Hablar'); S.punto('damasco',80,384,'Un damasco viejo y cargado de fruta.','Mirar')
S.guarda('Reports/QA_Capturas/interiores/26_casona_damasco.png')
