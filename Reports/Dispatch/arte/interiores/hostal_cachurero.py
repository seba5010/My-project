# Hostal El Cachurero: puertas de todos los colores, quitasoles verdes, mosaico y plantas. 20 x 13 casillas.
from salon import *
S=Salon('hostal_cachurero','Hostal El Cachurero',640,416); W,H=S.W,S.H; YM=128
AM=['fff0a8','f8d458','e4b430','b8881c','80580e']; CEL=['a8e0ff','58b8f0','2c90d4','1a68a4','0e4470']; VD=['a0f090','48c850','28a03a','187828','0c4c18']; RS=['ffc0d0','f088a0','d06078','a03e56','6c2438']; MOR=['d8b8f8','a878e0','8050c0','5a3494','38205e']; TIE=['c8704c','a85234','863c24','602818']; GR=['e8f0f4','a8bcc8','7a92a2','546c7c']
def fondo():
    f=Fa(W,H,141)
    for y in range(YM,H-14):                                     # tierra de color de fondo
        for x in range(8,W-8): f.px(x,y,ramp(TIE,.3+.08*math.sin(x/23+y/17)+r(.10)))
    def baldosas(x0,x1,y0,y1):                                   # pastelones con rombos amarillos, verdes y celestes
        for y in range(y0,y1):
            for x in range(x0,x1):
                u,v=(x-x0)//24,(y-y0)//24; a,b=(x-x0)%24,(y-y0)%24; random.seed(u*53+v*97+5); ks=random.choice((GR,GR,AM,VD,CEL,GR)); i2=random.choice((AM,VD,GR,CEL)); random.seed(x*7919+y*104729)
                m=max(abs(a-11.5),abs(b-11.5)); f.px(x,y,ramp(PIED,.45+r(.14)) if m>10.4 else ramp(i2 if m<5 else ks,(.42 if m<5 else .30)+(-.12 if m>9 and (a<4 or b<4) else .14 if m>9 else 0)+r(.05)))
        for x in range(x0,x1): f.px(x,y0-1,PIED[3]); f.px(x,y1,PIED[4])
    baldosas(8,W-8,YM,YM+48); baldosas(248,392,YM+48,H-14); baldosas(392,W-8,232,328)
    Q=((8,108,CEL,'1',NOG),(108,208,VD,'2',['ffb060','e8802c','b85c18','7c3a0c','4a2006']),(208,308,AM,'3',CEL),(308,408,RS,'4',VD),(408,508,MOR,'5',AM),(508,W-8,['ffc890','f89a48','d87424','a04e12','6a3008'],'6',MOR))
    muro_patio(f,AM,NOG,YM)
    for x0,x1,ks,t,p in Q:
        f.G(x0,16,x1-1,YM-7,ks,.22,.20,.24,.03); f.R(x0,16,x0,YM-7,ks[4]); f.R(x0+1,16,x0+1,YM-7,ks[0])
        for x in range(x0,x1): [f.px(x,YM-6+j,ramp(BLA,.3+.1*j)) for j in range(6)]
        puerta_pieza(f,x0+12,p,t,62,YM,32,BLA,False); ventana_pieza(f,x0+62,BLA,62,26,30,('ff5a7a','ffffff','ffd75a'))
    oscuro(f,8,W-9,16,12,.62); oscuro(f,8,W-9,YM,9,.55)
    for x in range(8,W-8,58):                                    # macetas colgantes con cadena
        x+=52
        if x>W-30: break
        f.R(x,16,x,30,NEG[1]); [f.R(x-9+q*3,31-random.randint(0,6),x-8+q*3,32+(random.randint(0,14) if q in(0,1,5,6) else 0),ramp(VER,random.random()*.7)) for q in range(7)]; f.G(x-7,33,x+7,41,TIE,.1,.5,.3); f.R(x-8,32,x+8,33,TIE[0]); [f.R(x-7+q*5,27+q%2*3,x-6+q*5,28+q%2*3,('ff5a7a','ffd75a','ffffff')[q%3]) for q in range(4)]
    for x in range(10,W-10):                                     # banderines
        y=20+round(5*math.sin((x%106)/106*math.pi)); f.px(x,y,NEG[1])
        if x%14<9: k=(x//14)%5; [f.px(x,y+j,ramp((CEL,AM,RS,VD,MOR)[k],.2+.05*j)) for j in range(1,10-abs(x%14-4)*2)]
    bordes(f,AM,0,16,CEL[2]); portal(f,320,CEL); felpudo(f,320,'EL CACHURERO',['4a9a3a','2c7424','184a14'],344)
    for _ in range(150): i=random.randint(0,7); y=random.randint(YM,H-20); f.R(i,y,i+2,y+2,random.choice((CEL,VD,RS,AM,MOR))[1]); f.R(W-1-i-1,y,W-1-i,y+2,random.choice((CEL,VD,RS,AM,MOR))[1]) 
    return f
def parrilla():                                                 # quincho de ladrillo con chimenea
    f=Fa(76,132,5); by=127; LAD=['e09a70','c06a44','984a2c','6c301a','40180a']; suelo(f,6,70,by-1,5,130)
    for y in range(2,44): [f.px(32+i,y,ramp(NEG,.05+.07*i)) for i in range(11)]
    f.R(29,2,45,5,NEG[1]); [f.R(37-j,44+j//1,38+j,44+j,ramp(NEG,.2+.01*j)) for j in range(24)]
    for y in range(68,by):
        for x in range(8,68): v=(y-68)//6; a=(x+v%2*6)%12; f.px(x,y,ramp(PIED,.35) if a==0 or (y-68)%6==0 else ramp(LAD,.25+.12*(x-8)/60+r(.10)))
    f.R(5,66,70,70,PIED[1]); f.R(5,71,70,72,PIED[4]); f.R(16,76,59,98,NEG[4]); 
    for x in range(18,58): h=random.randint(3,10); [f.px(x,97-j,ramp(['fff0a0','ffb030','f05818','901808'],j/h)) for j in range(h)]
    [f.R(17,82+0,58,82,ZN2[1])]; [f.R(x,83,x,84,ZN2[2]) for x in range(18,58,4)]; [f.G(x,78,x+9,82,['d8743c','9a4218','5a2208'],.2,.4,.4) for x in (22,36,48)]
    f.R(16,104,59,122,LAD[4]); [f.G(20+q*10,112-q%2*5,28+q*10,121,NOG,.2,.4,.4) for q in range(4)]; return f,by,(6,70,22)
def cachureos():                                                # repisa con cachivaches
    f=Fa(92,82,5); by=78; suelo(f,4,88,by-1,4,120); caja(f,4,14,87,by-2,NOG,.2,.2,.3)
    for j in range(3): y=34+j*20; f.R(8,y-17,83,y,NOG[4]); f.R(6,y,85,y+2,PINO[1]); f.R(6,y+3,85,y+3,NOG[4])
    f.G(12,22,26,33,NEG,.1,.4,.3); disco(f,19,28,4,4,lambda x,y,d: ORO[1] if d>.5 else NEG[3]); f.R(24,12,24,22,ZN2[1]); f.G(34,20,38,33,VD,.1,.5,.2); f.G(42,24,50,33,CEL,.1,.5,.2); disco(f,62,26,7,7,lambda x,y,d: ramp(BLA,.1+.2*d) if d<.75 else ORO[2]); f.R(62,21,62,26,NEG[2]); f.R(62,26,66,26,NEG[2]); f.G(74,18,81,33,RS,.1,.5,.2)
    disco(f,20,47,8,6,lambda x,y,d: ramp(COB,.1+.05*(x-12))); f.R(28,44,32,46,COB[2]); f.G(38,42,56,53,AM,.1,.4,.3); disco(f,43,47,3,3,lambda x,y,d: NEG[2]); disco(f,51,47,3,3,lambda x,y,d: NEG[2]); [f.R(62+q*4,40+q%3*3,64+q*4,53,(CEL,RS,VD,AM,MOR)[q%5][1]) for q in range(5)]
    f.G(12,60,34,73,TIE,.2,.4,.3); f.G(40,64,60,73,['c8b890','8a7448','4e3e20'],.1,.5,.3); disco(f,73,65,8,8,lambda x,y,d: ramp(NEG,.2) if d>.7 else ZN2[1] if (x-73)*(y-65)==0 else None)
    disco(f,60,9,7,5,lambda x,y,d: ramp(NOG,.2+.05*(x-53))); f.R(20,6,30,13,AZU[1]); f.R(22,4,28,6,AZU[0]); return f,by,(4,88,14)
K=lambda ks:[*ks,ks[-1]]
S.fondo(fondo()); S.pieza('quitasol',sombrilla(['8af0c0','30c890','18a070','0c7048'],['b0f8d8','50dca8','28b482','12805a'])); S.pieza("mesa",mesa(56,30,K(CEL),None,servida(0),3)); S.pieza('silla_a',silla(K(AM),"este")); S.pieza('silla_b',silla(K(RS),"oeste")); S.pieza('parrilla',parrilla()); S.pieza('cachureos',cachureos()); S.pieza('recepcion',recepcion(CEL,PINO,AM,130)); S.pieza('jade',maceta(TIE+['3a1408'],None,1.3,3)); S.pieza('flor',maceta(CEL,['ff9ab8','f04a7a','a8204c'],1.2,6)); S.pieza('flor2',maceta(AM,['ffd0ff','d86af0','8828a8'],1.2,8)); S.pieza('arbol',arbol(VER,None,51,.9)); S.pieza('cactus',cactus(VER,8,3,44))
S.pon('recepcion',30,214); S.pon('parrilla',150,300)
for x,y in ((412,300),(530,300)):
    S.pon('quitasol',x-20,y-16); S.pon('mesa',x,y); S.pon('silla_a',x-26,y); S.pon('silla_b',x+62,y)
S.pon('mesa',46,384); S.pon('silla_a',20,384); S.pon('silla_b',108,384); S.pon('cachureos',12,308); S.pon('arbol',180,388); S.pon('jade',356,196); S.pon('flor',250,196); S.pon('flor2',392,394); S.pon('jade',590,394); S.pon('cactus',480,398); S.pon('flor',590,190); S.pon('flor',540,396); S.pon('flor2',208,190)
S.gente('recepcionista',100,186)
S.muro(0,0,640,134); S.muro(0,0,8,416); S.muro(632,0,640,416); S.muro(0,398,292,416); S.muro(348,398,640,416)
S.ent=(320,386); S.sal=(296,402,344,416)
S.punto('recepcion',100,228,'Aquí nada combina con nada, y por eso todo combina. ¿Qué color de puerta le gusta?','Hablar'); S.punto('cachureos',58,320,'Una radio, un reloj parado y tres teteras. Nada se bota.','Mirar')
S.escalera(36,YM+12,'hostal_cachurero_pieza','Entrar a la pieza',(36,YM+34),20,'pieza','puerta'); S.punto('pieza4',336,YM+14,'Adentro alguien afina una guitarra. Lleva así desde el martes.','Tocar la puerta',20)
S.guarda('Reports/QA_Capturas/interiores/27_hostal_cachurero.png')
