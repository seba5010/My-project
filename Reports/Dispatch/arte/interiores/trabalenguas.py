# Escuela de Lenguaje El Trabalenguas: una sala alegre con los colores reales del cierre (rojo anaranjado y tablas color miel). No hay fotos del interior: el resto es inventado.
from piezas_fotos import *
TERR=['ffb48c','f0703c','cc4a20','943010','5a1a08','340e04']; PAST={'rosa':['ffe0ec','ffacc8','ec7ca4','b04c78','742c4c'],'cel':['dcf4ff','a0d8f8','5cacdc','347cac','1c4c74'],'men':['dcffec','9ce8c4','58bc90','308864','185840'],'ama':['fffad0','ffe678','f0bc34','b88414','785408'],'lil':['f0e4ff','cca8f4','9c74d0','6c489c','402864']}; PK=list(PAST.values())
def escuela():
    W,H,YM=672,448,150; random.seed(44); S=Salon('escuela_trabalenguas','Escuela de Lenguaje El Trabalenguas',W,H); f=Fa(W,H,44)
    tablones(f,8,W-9,YM,H-15,ROBL,16,44)
    for y in range(8,YM):
        for x in range(8,W-8): f.px(x,y,ramp(['fffdf2','fbf2dc','eeddb8','d0b88c','a48a60'],.10+.20*y/YM+.06*x/W+.03*math.sin(x*.2+y*.15)*math.sin(x*.06)+r(.03)))
    for y in range(YM-44,YM):                                   # zocalo de tablitas miel con franja rojo anaranjada
        for x in range(8,W-8): n=(x-8)//9; e=(x-8)%9; f.px(x,y,ramp(ROB,.18+.10*math.sin(n*2.1)+.05*math.sin(y*.2+n*3)+(.36 if e==0 else -.08 if e==1 else 0)+r(.03)) if y<YM-14 else ramp(TERR,.18+.02*(y-YM+14)+(.3 if y==YM-1 else 0)+r(.03)))
    [f.px(x,YM-50+j,ramp(TERR,.06+.10*j+r(.03))) for x in range(8,W-8) for j in range(7)]; [f.px(x,y,ramp(TERR,.20+.05*y+r(.02))) for x in range(W) for y in range(8)]; [f.mul(x,YM-43+j,.66+.09*j) for x in range(8,W-8) for j in range(4)]; oscuro(f,8,W-9,8,12,.70)
    for x in range(12,W-12):                                    # banderines
        y=16+round(7*math.sin((x%162)/162*math.pi)); f.px(x,y,'fff6dc')
        if x%14==0: k=PK[x//14%5]; [f.px(x+a,y+1+b,k[1 if a<0 else 2]) for b in range(9) for a in range(-(5-b*5//8),6-b*5//8)]
    # espejo grande para practicar los sonidos
    f.G(20,38,92,102,ROB,.10,.2,.2)
    for y in range(43,98):
        for x in range(25,88): f.px(x,y,ramp(['fbffff','dcecf2','b4ccd8','88a4b4'],.10+.34*(y-43)/55+(-.12 if (x+y)%46<7 else 0)+r(.02)))
    for q,(t,k) in enumerate((('A',1),('O',0),('RR',2))): mancha(f,37+q*19,56,7.5,7,lambda a:1,['ffe4cc','f8bc94','d89068','a06040'],a=.1); mancha(f,37+q*19,60,(3.6,2.2,4.6)[q],(3.4,3.0,1.6)[q],lambda a:1,['c83848','8c1c2c','540c18'],a=.3); [f.px(37+q*19+e,54,NEG[3]) for e in (-3,3)]; f.txt(t,37+q*19-f.ancho(t,L3)//2,69,'5a1a08',None,L3)
    # abecedario en un gusano que recorre el muro
    L='ABCDEFGHIJLMNOPQRSTUVXYZ'; P0=None
    for q,ch in enumerate(L):
        x=118+q*18.6; y=44+7*math.sin(q*.72); mancha(f,x,y,9.6,9,lambda a:1+.03*math.cos(6*a),PK[q%5],a=.20,k=.38); f.txt(ch,round(x)-f.ancho(ch)//2,round(y)-5,['3a2418','3a2418'],None); [f.px(round(x)+e,round(y)+9+j,NOG[3]) for e in (-3,3) for j in range(3)]
    x=118+len(L)*18.6+2; y=44+7*math.sin(len(L)*.72); mancha(f,x,y-2,12,11.5,lambda a:1,PAST['men'],a=.14); [mancha(f,x+e,y-5,2.8,3.2,lambda a:1,BLA,a=.02) or f.R(round(x+e),round(y-5),round(x+e)+1,round(y-4),NEG[3]) for e in (-4,4)]; [f.px(round(x+5*math.cos(math.radians(a))),round(y+4*math.sin(math.radians(a))),'8c1c2c') for a in range(20,161,8)]; [tallo(f,x+e,y-12,x+e*2,y-19,NOG[2:],0) or mancha(f,x+e*2,y-20,2.2,2.2,lambda a:1,PAST['rosa'],a=.2) for e in (-4,4)]
    # pizarra verde con el trabalenguas
    f.G(196,62,420,106-4,ROB,.08,.2,.2); [f.px(x,y,ramp(['4c9478','2c6c54','184a38'],.22+.18*math.sin(x*.03+y*.06)+(-.10 if math.sin(x*.21-y*.1)>.93 else 0)+r(.04))) for x in range(201,416) for y in range(66,98)]
    for q,t in enumerate(('TRES TRISTES TIGRES','TRAGABAN TRIGO')): f.txt(t,308-f.ancho(t)//2,70+q*14,['fffef0','f4f0d0'] if q==0 else ORO[:2],None)
    f.R(205,99,410,100,ROB[4]); [f.R(214+q*13,97,221+q*13,98,k[1]) for q,k in enumerate(PK)]; f.G(388,95,402,99,TERR,.2,.2,.3)
    # percheros con mochilitas
    f.G(440,64,560,70,ROB,.06,.2,.3)
    for q in range(6):
        x=452+q*19; k=PK[q%5]; f.R(x-1,70,x,75,MET[2]); mancha(f,x,86,7.4,9,lambda a:1-.05*math.cos(4*a),k,a=.18,k=.4); mancha(f,x,90,4.8,4.4,lambda a:1,k[1:],a=.2); [f.px(round(x+4*math.cos(math.radians(a))),round(76+4*math.sin(math.radians(a))),k[3]) for a in range(180,361,12)]
    # ventana con cerros
    f.G(584,60,656,104,TERR,.10,.2,.2); [f.px(x,y,ramp(['a4dcf8','e4f6fc'],(y-64)/26) if y<84+5*math.sin(x*.09)+2*math.sin(x*.23) else ramp(['d8a880','b07c58','7c5438'],.2+.3*math.sin(x*.11+1)**2+r(.06)) if y<94 else ramp(HOJA,.3+r(.18))) for x in range(588,653) for y in range(64,101)]; f.R(619,64,621,100,TERR[0]); f.R(588,82,652,83,TERR[1])
    # alfombra redonda de silabas
    CX,CY=214,318; SY=['MA','PA','LA','SA','TA','RA','NA','CA']
    for y in range(CY-62,CY+63):
        for x in range(CX-104,CX+105):
            u,v=(x-CX)/100,(y-CY)/58; d=math.hypot(u,v)+.008*math.sin(math.atan2(v,u)*44)
            if d>1: 1<d<1.05 and f.mul(x,y,.72); continue
            a=(math.degrees(math.atan2(v,u))+22.5)%360; k=PK[int(a//45)%5] if int(a//45)<7 else TERR
            z=.24+.10*math.sin(x*1.5+y*.9)+r(.05); f.px(x,y,ramp(['fff8e8','f0dcb8','d0b484'],z) if d>.92 or .36<d<.40 or min(a%45,45-a%45)<1.1/max(.2,d) else ramp(k,z) if d>.38 else ramp(PAST['ama'],z))
    for q,t in enumerate(SY): a=math.radians(q*45); x,y=CX+68*math.cos(a),CY+39*math.sin(a); f.txt(t,round(x)-f.ancho(t)//2,round(y)-5,['4a2414','4a2414'],None)
    [f.px(round(CX+e),round(CY+j),NEG[3]) for e in (-11,-10,10,11) for j in (-6,-5,-4)]; [f.px(round(CX+15*math.cos(math.radians(a))),round(CY+1+9*math.sin(math.radians(a))+z),'8c1c2c') for a in range(15,166,3) for z in (0,1)]
    oscuro(f,8,W-9,YM,10,.60); bordes(f,ROB[:5],0,16,TERR[2]); portal(f,W//2,TERR); felpudo(f,W//2,'HABLA NOMÁS',[TERR[1],TERR[2],TERR[3],TERR[4]],H-46); S.fondo(f)
    def redonda(ks,n):                                          # mesa redonda baja de ninos con laminas y crayones
        g=Fa(92,62,n); by=56; suelo(g,14,78,by-1,6,120); [tallo(g,x,34,x+d,by-1,MET[1:],0,3) for x,d in ((22,-4),(68,4),(45,0))]; mancha(g,46,27,42,19,lambda a:1,[ks[3]],a=0) if 0 else None
        for y in range(8,50):
            for x in range(3,90): d=((x-46)/42)**2+((y-26)/17.5)**2; e=((x-46)/42)**2+((y-30)/17.5)**2; (d<=1 and (g.px(x,y,ramp(ks,.16+.10*(x-4)/84+.03*math.sin(x*.2+y*.6)+(-.12 if d>.93 and y<26 else .24 if d>.93 else 0)+r(.03))) or 1)) or (e<=1 and g.px(x,y,ramp(ks,.86)))
        for q,(x,y) in enumerate(((22,18),(52,15),(38,28),(64,28))): g.R(x,y,x+13,y+8,'fffef6'); g.R(x,y+9,x+13,y+9,ks[3]); mancha(g,x+6,y+4,3,2.4,lambda a:.8+.3*abs(math.sin(a*(1+q))),PK[(q+n)%5],a=.2)
        g.G(44,8,51,16,PAST['cel'],.1,.4,.2); [linea(g,45+q*2,8,44+q*2+q//2,2,k) for q,k in enumerate(('e8413c','f0ae2a','4c9438'))]; [linea(g,30+q*9,38,35+q*9,40,PK[q%5][2],2) for q in range(4)]; return g,by,(8,84,24)
    def sillita(ks,cara,n=3):
        g=Fa(30,40,n); by=35; suelo(g,6,24,by-1,3,110); [tallo(g,x,22,x+d,by-1,MET[1:],0,2) for x,d in ((8,-1),(21,1))]
        if cara=='norte': mancha(g,15,22,9.5,4,lambda a:1,ks,a=.2); mancha(g,15,14,9,8.5,lambda a:1-.06*math.cos(4*a),ks,a=.26); mancha(g,15,13,3.4,1.6,lambda a:1,ks[3:],a=.4)
        else: mancha(g,15,10,9,8.5,lambda a:1-.06*math.cos(4*a),ks,a=.14); mancha(g,15,9,3.4,1.6,lambda a:1,ks[3:],a=.4); mancha(g,15,22,9.5,4.6,lambda a:1,ks,a=.10)
        return g,by,(6,24,8)
    def teatrillo():                                            # teatro de titeres
        g=Fa(106,132,5); by=125; suelo(g,8,98,by-1,6,125); g.G(8,70,97,by-1,TERR,.20,.16,.2); [mancha(g,24+q*19,98,6.5,6.5,lambda a:.72+.32*abs(math.cos(a*2.5)),PAST['ama'],a=.14) for q in range(4)]; g.R(4,68,101,73,ROB[1]); g.R(4,73,101,74,ROB[4]); g.R(4,68,101,68,ROB[0])
        for x0 in (8,90): g.G(x0,18,x0+7,68,ROB,.14,.3,.2)
        [g.px(x,y,ramp(['4c3c7c','2c2054','180f34'],.2+.5*(y-26)/42+r(.05))) for x in range(16,90) for y in range(26,68)]; [g.px(x,y,'fff2b0') for x,y in ((40,36),(58,32),(70,42),(50,44))]
        for s in (-1,1):
            for y in range(24,68): t=(y-24)/44; w=24-13*math.sin(min(1,t/.7)*1.57)**2+5*max(0,t-.7); [g.px((16+i) if s<0 else (89-i),y,ramp(BU,.14+.44*abs(math.sin(i*.55+t))+r(.03))) for i in range(int(w))]
        for x in range(4,102): yt=8+6*abs(math.sin((x-4)/98*math.pi*4)); [g.px(x,y,ramp(BU if (x-4)//12%2 else PAST['ama'],.12+.03*(y-8)+r(.03))) for y in range(8,round(yt)+16)]
        g.G(2,4,103,9,ROB,.05,.2,.3); 
        for x,k,o in ((42,PAST['ama'],1),(64,PAST['cel'],0)): mancha(g,x,56,6.6,6.4,lambda a:1,k,a=.14); mancha(g,x,67,6,4,lambda a:1,(TERR,PAST['lil'])[1-o],a=.2); [g.px(x+e,55,NEG[3]) for e in (-2,2)]; g.R(x-1,59,x+1,59,'8c1c2c'); [mancha(g,x+e,50,2.4,3,lambda a:1,k,a=.2) for e in (-5,5)]; o and [g.R(x+e,51,x+e,53,'8a4a10') for e in (-1,1)]
        return g,by,(8,97,14)
    def juguetero():                                            # repisa baja con cajones de colores, pelotas, tambor y osito
        g=Fa(150,92,6); by=86; suelo(g,6,143,by-1,5,120); g.G(6,30,143,by-1,ROB,.12,.14,.16); [g.R(6,y,143,y+2,ROB[0]) for y in (30,56)]; [g.R(6,y+3,143,y+3,ROB[4]) for y in (30,56)]
        for q in range(10):
            x=11+(q%5)*27; y=36 if q<5 else 62; k=PK[(q*2+q//5)%5]; g.R(x-1,y-2,x+23,y+19,ROB[5]); g.G(x,y+2,x+22,y+18,k,.16,.2,.24); g.R(x+7,y+6,x+15,y+9,k[4]); g.R(x+7,y+10,x+15,y+10,k[0]); [mancha(g,x+4+z*7,y+1,3.4,3,lambda a:1,PK[(q+z+1)%5],a=.16) for z in range(3)]
        mancha(g,28,17,10,9.6,lambda a:1,NOG,a=.12); [mancha(g,28+e,8,3.8,3.6,lambda a:1,NOG,a=.1) for e in (-7,7)]; mancha(g,28,20,4.6,3.4,lambda a:1,ROB,a=.1); g.R(27,18,29,19,NEG[3]); [g.px(28+e,14,NEG[3]) for e in (-4,4)]
        for y in range(12,30): [g.px(x,y,ramp(TERR,.10+.6*(x-62)/28+(.3 if (x+y)%9==0 or (x-y)%9==0 else 0)+r(.03))) for x in range(62,91)]
        mancha(g,76,12,14.5,4.6,lambda a:1,CR,a=.08); linea(g,70,4,86,11,ROB[1],2); mancha(g,69,3,2.4,2.4,lambda a:1,PAST['rosa'],a=.1); mancha(g,120,18,12,11.6,lambda a:1,PAST['cel'],a=.14); [g.px(round(120+12*math.cos(math.radians(a))*.5),round(18+11.4*math.sin(math.radians(a))),'ffffff') for a in range(0,360,4)]; [g.px(x,18+round(2*math.sin((x-120)*.2)),'ffe678') for x in range(109,132)]
        return g,by,(6,143,16)
    def bloques():
        g=Fa(66,48,7); by=42; suelo(g,6,60,by-1,4,115)
        for x,y,t,k in ((8,24,'R',PAST['rosa']),(28,24,'E',PAST['cel']),(46,26,'L',PAST['ama']),(18,6,'A',PAST['men'])): g.G(x,y,x+16,y+17,k,.12,.2,.25); g.R(x,y,x+16,y,k[0]); g.R(x,y+17,x+16,y+17,k[4]); g.R(x+16,y,x+16,y+17,k[3]); g.txt(t,x+8-g.ancho(t)//2,y+3,['4a2414','4a2414'],None)
        return g,by,(8,62,12)
    P={'mesa_a':redonda(PAST['ama'],3),'mesa_b':redonda(PAST['men'],4),'teatrillo':teatrillo(),'juguetero':juguetero(),'bloques':bloques(),'monstera':monstera(8,.8,HOJA,['f0a888','cc7050','a04c34','6c2c1c']),'cinta':cinta(9,PAST['cel'])}
    for q,k in enumerate(('rosa','cel','lil','men')): P['silla_'+k]=sillita(PAST[k],'sur',q+3); P['atras_'+k]=sillita(PAST[k],'norte',q+3)
    for k,t in P.items(): S.pieza(k,t)
    for q in (('juguetero',18,YM+38),('teatrillo',554,YM+62),('mesa_a',388,YM+118),('silla_rosa',392,YM+84),('silla_cel',446,YM+84),('atras_lil',398,YM+148),('atras_men',440,YM+148),('mesa_b',500,YM+214),('silla_lil',504,YM+180),('silla_men',558,YM+180),('atras_rosa',510,YM+246),('atras_cel',552,YM+246),('bloques',256,YM+76),('monstera',8,H-24),('cinta',604,H-26)): S.pon(*q)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-34); S.sal=(W//2-26,H-14,W//2+26,H)
    S.gente('profesora_basica',340,YM+48); S.punto('profesora',340,YM+66,'A ver, todos juntos: erre con erre, guitarra. El que se enreda, se ríe primero.','Hablar',34); S.punto('pizarra',214,YM+18,'TRES TRISTES TIGRES TRAGABAN TRIGO. Al tercer intento ya no era trigo.','Mirar',28); S.punto('teatro',606,YM+80,'El león y el ratón ensayan. Ninguno se sabe el texto.','Mirar',30); S.punto('alfombra',214,YM+176,'Hay que saltar a la sílaba correcta. MA... PA... ¡PAPA!','Mirar',34)
    S.guarda(Q+'44_escuela_trabalenguas.png')
if __name__=='__main__': escuela()
