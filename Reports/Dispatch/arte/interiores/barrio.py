# Interiores del barrio: Bar El Guatero, Carniceria El Huachalomo, Hostal Cielo Raso y Hostal La Nana. Dibujados desde cero mirando las fotos.
from tienda import *
Q='Reports/QA_Capturas/interiores/'; ZIN=['f2f6f8','c8d2d8','98a6ae','6c7a84','4a5660','2e3840']; PIZ=['8a8f98','6a6f7a','50545f','3c4049','2a2d35','1c1e24']
MOS=['f0c878','d8a850','b88636','8c6224','624218','402a0e']; NAR=['ffb878','e88c48','c46a2c','964a1c','682f10','421c08']; CARNE=['ffc0b4','f08078','cc4a48','982a30','64161e']; GRASA=['fffaf4','fbe6dc','eec4b8']
def techo(f,ks=PINO,vig=NAR,h=26,paso=72,ancho=9):              # planchas de madera con vigas
    for y in range(h):
        for x in range(f.W): f.px(x,y,ramp(ks,.22+.26*abs((x%11)/11-.4)+.016*y+(.18 if x%11==0 else 0)+r(.03)))
    for x0 in range(18,f.W,paso):
        for y in range(h): [f.px(x0+i,y,ramp(vig,.05+.9*i/ancho+r(.03))) for i in range(ancho)]
        f.R(x0-2,h-6,x0+ancho+1,h-1,vig[2]); f.R(x0-2,h-6,x0+ancho+1,h-6,vig[0])
    vetas(f,0,h-1,f.W-1,h+8,vig,10,.22,largo=140); f.R(0,h-1,f.W-1,h-1,vig[0]); f.R(0,h+9,f.W-1,h+9,vig[5]); oscuro(f,0,f.W-1,h+10,5,.58)
def base(id,nombre,W,H,YM,piso_):
    S=Salon(id,nombre,W,H); f=Fa(W,H,sum(map(ord,id))); piso(f,YM,*piso_); S.YM=YM
    S.muro(0,0,W,YM+2); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-34); S.sal=(W//2-26,H-14,W//2+26,H); return S,f
def cierra(f,YM,ks,mat,matk,filo=None,madera=NOG):
    oscuro(f,8,f.W-9,YM,10,.55); [f.mul(8+j,y,.76+.03*j) for y in range(YM,f.H-16) for j in range(8)]; bordes(f,ks,0,16,filo); portal(f,f.W//2,madera); felpudo(f,f.W//2,mat,P(matk)[2:]+[P(matk)[-1]],f.H-46)
def tele(f,x,y,w=44,h=26,s=0):
    f.R(x+w//2-2,y-7,x+w//2+1,y,NEG[1]); caja(f,x,y,x+w,y+h,NEG,.35,.3,.3); g=[['0a3a5a','1a78a8','58c0e0'],['2a1a4a','8a3a8a','f0a060']][s]
    [f.px(X,Y,ramp(g[::-1],.2+.5*(Y-y)/h+.2*math.sin(X/5)+r(.05))) for Y in range(y+2,y+h-2) for X in range(x+2,x+w-1)]; [linea(f,x+5+q,y+h-4,x+13+q,y+3,'ffffff') for q in (0,)]; [f.mul(X,y+h+1+j,.7+.1*j) for X in range(x+2,x+w+3) for j in range(3)]
def papel(f,x0,x1,y):                                          # papel picado de colores
    n=(x1-x0)//15
    for x in range(x0,x1): u=((x-x0)%60)/60; f.px(x,y+round(6*math.sin(u*math.pi)),'fff2d0')
    for i in range(n):
        X=x0+i*15+2; Y=y+1+round(6*math.sin(((X+5-x0)%60)/60*math.pi)); k=P(('rojo','turq','oro','rosa','verde','naranja')[i%6]); [f.px(X+a,Y+b,k[1 if (a+b)%3 else 2]) for b in range(11) for a in range(12) if not (b in(4,5) and a in(2,3,8,9)) and not (b in (3,4,5,6) and a in(5,6)) and not (b>9 and a%3==1)]
# ================================================================== BAR EL GUATERO
def bar():
    W,H,YM=608,400,132; S,f=base('bar_guatero','Bar El Guatero',W,H,YM,('bald',PIZ,['7c8088','5e636d','464a54','343740','24262d','18191f'],30))
    for _ in range(900): x,y=random.randint(9,W-10),random.randint(YM,H-18); [f.mul(x+q,y,random.choice((.9,1.1))) for q in range(random.randint(2,7))]
    f.G(8,30,W-9,YM-6,MOS,.20,.18,.20,.035); vetas(f,8,YM-24,W-9,YM-6,NAR,19,.32); f.R(8,YM-25,W-9,YM-25,NAR[0]); [f.px(x,YM-6+j,ramp(NAR,.6+.08*j)) for x in range(8,W-8) for j in range(6)]
    # detras de la barra: zinc acanalado, ventanas altas, repisas de botellas
    x0,x1=318,W-9
    for y in range(48,YM):
        for x in range(x0,x1+1): f.px(x,y,ramp(ZIN,.22+.34*(.5+.5*math.sin(x*1.05))+.004*(y-48)+r(.02)))
    for y in range(36,48):
        for x in range(x0,x1+1): f.px(x,y,ramp(['fffdf0','dff0f8','a8d0e4'],.1+.05*(y-36)) if x%17>1 and y not in(36,47) else NAR[3])
    for x in (x0-7,): 
        for y in range(34,YM): [f.px(x+i,y,ramp(NAR,.1+.11*i+r(.03))) for i in range(8)]
    for i,y in enumerate((76,98)):
        f.R(372,y,x1-6,y+2,NAR[0]); f.R(372,y+3,x1-6,y+3,NAR[4]); poblar(f,376,x1-8,y-1,botella,i*3+2,0,h=15); [f.mul(x,y+4+j,.7+.1*j) for x in range(372,x1-5) for j in range(3)]
    for y in range(68,YM): 
        for x in range(372,x1-5): f.mul(x,y,(1.05,1.03,.90))
    pizarra(f,402,50,86,14,'',[]) if 0 else None
    caja(f,392,40,474,58,NAR,.3,.3,.3); f.G(394,42,472,56,NEG,.45,.1,.2,.05); f.txt('PISCOLA Y MAS',396+37-f.ancho('PISCOLA Y MAS',L3)//2,44,'fff2d0',None,L3); f.txt('HAPPY HOUR',396+37-f.ancho('HAPPY HOUR',L3)//2,50,'8ff0c0',None,L3)
    # refrigerador de bebidas con luz verde agua
    caja(f,328,58,364,YM+2,NEG,.2,.3,.3); [f.px(x,y,ramp(['e8fff8','8af0dc','3cc0b0'],.1+.3*(y-62)/60)) for y in range(62,YM-4) for x in range(332,361)]
    for y in (80,98,116): poblar(f,333,361,y,lata if y==98 else botella,y); f.R(332,y+1,360,y+2,ZIN[1])
    f.R(346,62,346,YM-5,NEG[2]); [f.mul(x,y,(1.0,1.12,1.10)) for y in range(60,YM+30) for x in range(318,374)]
    # muro de letras de fierro, papel picado, banca
    grande(f,'EL GUATERO',34,64,NEG[:3],'0a0c10'); [f.px(x,y,NEG[0]) for x in range(34,34+f.ancho('EL GUATERO')*2,2) for y in (58,)] if 0 else None
    papel(f,14,172,42); papel(f,186,308,42)
    for x in (172,):
        for y in range(34,YM): [f.px(x+i,y,ramp(NAR,.1+.11*i+r(.03))) for i in range(9)]
    tele(f,254,60,50,30,0); pizarra(f,184,58,60,46,'HOY',['EMPANADA','CHORRILLANA','PAILA'],'ffd75a')
    f.G(20,96,160,108,['6a5038','4e3a28','36281a'],.2,.3,.3); [f.R(x,97,x,108,'2a1c10') for x in range(20,161,28)]; f.R(18,109,162,114,NOG[1]); f.R(18,109,162,109,NOG[0]); f.R(18,115,162,YM+3,NOG[4]); [f.mul(x,YM+4+j,.6+.1*j) for x in range(18,163) for j in range(4)]
    for i,x in enumerate((36,66,96,126)): f.G(x,99,x+14,110,P(('rojo','turq','oro','verde')[i]),.1,.3,.3)
    techo(f,PINO,NAR)
    # lampara grande de lagrimas
    cx=236; f.R(cx,0,cx+1,14,NEG[1])
    for a in (-1,1):
        for q in (10,18,26): linea(f,cx,16,cx+a*q,12+q//4,ORO[3],2); f.R(cx+a*q-1,6+q//4,cx+a*q+1,12+q//4,'fff6d0'); disco(f,cx+a*q,5+q//4,2,3,lambda x,y,d:'ffe080'); [f.px(cx+a*q,14+q//4+j,'e8f8ff') for j in (0,2,4)]
    disco(f,cx+.5,20,9,6,lambda x,y,d: ramp(['fffdf0','ffe9a0','f0b840'],.05+.8*d)); [f.px(cx-8+q*2,27+(q%3),'e8f8ff') for q in range(9)]
    for x in (430,480,530): lampara(f,x,58,'negro',2) if 0 else (f.R(x,58,x,68,NEG[2]),disco(f,x,72,3,4,lambda X,Y,d:ramp(['fffdf0','ffd75a','e89020'],.1+.7*d)))
    charco(f,120,360,150,300,1.16); charco(f,330,600,150,240,1.14); cierra(f,YM,MOS,'EL GUATERO','rojo',NAR[2],NAR); S.fondo(f)
    # barra de zinc con cubierta de madera
    def barra(w=216):
        g=Fa(w+6,76,9); by=71; suelo(g,2,w+3,by,5,125)
        for y in range(28,by+1): [g.px(x,y,ramp(ZIN,.24+.34*(.5+.5*math.sin(x*1.05))+.007*(y-28)+r(.02))) for x in range(3,w+3)]
        for y in range(28,44): [g.mul(x,y,(1.0+.012*(y-28)*0+.10,1.16,.86)) for x in range(3,w+3)]
        g.R(3,by-4,w+2,by,NAR[4]); vetas(g,1,18,w+4,27,NAR,10,.14); g.R(1,18,w+4,18,NAR[0]); g.R(1,28,w+4,28,NAR[5]); [g.mul(x,29+j,.62+.12*j) for x in range(3,w+3) for j in range(3)]
        for x in (14,24): g.R(x,2,x+3,17,ORO[2]); g.R(x,2,x,17,ORO[0]); g.R(x-3,4,x+1,6,NEG[1]); g.R(x,1,x+3,2,'c22430')
        poblar(g,44,86,20,botella,4,2); [vaso(g,x,23,k) for x,k in ((100,'f0ae2a'),(110,'e8506a'),(118,'7fbf4a'))]
        caja(g,w-52,4,w-28,20,NEG,.2,.3,.3); g.R(w-50,6,w-30,16,'5bb6e0'); g.R(w-50,6,w-38,7,'d8f0fc')
        for q in range(5): disco(g,w-14+q%3*3,14-q*2,3,2.6,lambda X,Y,d: ramp(P(('rosa','oro','rojo')[q%3]),.1+.6*d))
        g.G(w-16,14,w-6,24,AZU,.15,.4,.3); return g,by,(3,w+2,26)
    def piso_alto():
        g=Fa(26,44,6); by=40; suelo(g,5,20,by-1,4,110); [g.R(x,18,x+1,by-1,NOG[3]) for x in (5,19)]; [g.R(x,18,x+1,by-3,NOG[2]) for x in (9,15)]; g.R(5,30,20,31,NOG[1]); g.G(3,10,22,17,['fff08a','f0c838','c89018','8a5e0c'],.1,.3,.3); g.R(3,10,22,10,'fff8c0'); g.R(3,18,22,18,NOG[5]); return g,by,(5,20,10)
    def puesta(n):
        def g(f,x0,y0,x1,y1):
            for x in range(x0+7,x1-16,30):
                f.G(x,y0+5,x+20,y1-5,AZU if (x//30+n)%2 else ['a8e8d8','5cc8b0','2e9480','165844'],.35,.2,.2); plato(f,x+10,(y0+y1)//2+1,('d99a4a','e8413c')[n%2],'7fbf4a'); vaso(f,x+16,y0+9,('8a1424','f0ae2a')[n%2])
        return g
    S.pieza('barra',barra()); S.pieza('piso',piso_alto()); S.pieza('larga',mesa(104,34,NAR,None,puesta(0),41)); S.pieza('mesa',mesa(60,32,NAR,None,puesta(1),42)); S.pieza('verde',maceta(BLA,['ffe07a','f0a020','a86010'],1.0,12))
    for k in ('sur','norte','este','oeste'): S.pieza('silla_'+k,silla(NAR,k,None,7))
    S.pon('barra',368,196)
    for x in (384,424,464,504): S.pon('piso',x,226)
    def largo(x,y):
        S.pon('larga',x,y); [(S.pon('silla_sur',x+q,y-34),S.pon('silla_norte',x+q,y+16)) for q in (8,42,76)]
    def chica(x,y): S.pon('mesa',x,y); S.pon('silla_este',x-22,y-4); S.pon('silla_oeste',x+63,y-4)
    largo(50,238); largo(400,338); chica(212,232); chica(60,340); S.pon('verde',560,166) if 0 else S.pon('verde',12,176); S.pon('verde',560,384) if 0 else None
    S.gente('barman',500,157); S.punto('barman',500,206,'¡Sírvase no más! Acá el que pide agua, le traemos la cuenta altiro.','Hablar'); S.punto('letrero',96,146,'EL GUATERO: letras de fierro y papel picado de la última fonda.','Mirar'); S.guarda(Q+'29_bar_guatero.png')
# ================================================================== CARNICERIA EL HUACHALOMO
def corte(f,x,y,n):                                            # cortes de carne en bandeja
    f.G(x,y-3,x+22,y,ZIN,.05,.4,.3); t=n%4
    if t==0:
        for q in range(4): disco(f,x+4+q*5,y-6,3.6,3.4,lambda X,Y,d: ramp(CARNE,.1+.5*d+(-.1 if (X*3+Y*5)%7<2 else 0))); [f.px(x+1+q*5,y-7+j,GRASA[0]) for q in range(4) for j in range(3)]
    elif t==1:
        for q in range(5): f.G(x+1+q*4,y-11,x+3+q*4,y-4,CARNE,.2,.3,.3); f.R(x+1+q*4,y-12,x+2+q*4,y-11,GRASA[0])
    elif t==2: [disco(f,x+4+q%4*5,y-5-q//4*4,3,2.4,lambda X,Y,d: ramp(['fff0dc','f8d4b0','e0a878','b87c50'],.1+.6*d)) for q in range(7)]
    else: [f.px(x+1+q,y-6+round(2*math.sin(q/2.))+j,ramp(['e88a6a','c04a34','8a2418'],.1+.25*j)) for q in range(21) for j in range(4) if q%7]
    return 25
def carniceria():
    def arriba(f,W,YM):
        # laminas: vaca con los cortes, cuadros, cuchillos, ganchos, tele
        caja(f,312,34,408,86,PINO,.25,.3,.3); f.G(315,37,405,83,['f0d8a0','d8b878','b89050'],.15,.2,.2,.03); C=[ROJ,ORO,VER,AZU,P('lila'),P('naranja'),P('rosa')]
        E=lambda x,y,cx,cy,a,b:((x-cx)/a)**2+((y-cy)/b)**2<1
        def vaca(x,y):                                          # silueta de vacuno mirando a la derecha
            cuerpo=E(x,y,352,60,25,10.5) or E(x,y,336,59,10,10) or E(x,y,372,59,11,11.5) or (334<x<372 and 50<=y<=68); cuello=(372<x<390 and 49+abs(x-381)*.10<y<62-(x-372)*.25)
            if E(x,y,391,53,7.5,5.2) or E(x,y,397,55.5,4,3.4): return 5
            if cuello: return 6
            if cuerpo: return (0 if x<336 else 1 if x<350 and y<58 else 2 if x<350 else 4 if y>62 else 3 if x<364 else 5 if x<370 else 6)
            for x0,k in ((330,0),(341,2),(366,4),(376,6)):
                w=3.2 if y<71 else 2.2
                if abs(x-x0-(y-68)*.05)<w and 66<y<80: return k
            return None
        for y in range(40,83):
            for x in range(318,404):
                k=vaca(x,y)
                if k is not None: f.px(x,y,ramp(C[k],.12+.018*(y-46)+.002*(x-330)+r(.05)))
                if k is not None and any(vaca(x+a,y+b)!=k for a,b in ((-1,0),(0,-1),(1,0),(0,1)) if vaca(x+a,y+b) is None or (a,b) in ((-1,0),(0,-1))): f.px(x,y,'4a2814')
        [f.R(x0-2,79,x0+2,81,NEG[3]) for x0 in (331,342,367,377)]; f.px(393,52,'1a1008'); f.px(394,52,'1a1008'); linea(f,386,48,383,44,'fff2d0',2); linea(f,392,47,396,43,'fff2d0',2); linea(f,383,51,379,53,'4a2814',2); linea(f,326,54,322,62,'4a2814',2); linea(f,322,62,323,72,'4a2814'); f.R(321,72,324,76,'4a2814')
        f.txt('HUACHALOMO',361-f.ancho('HUACHALOMO',L3)//2,39,'5a2010',None,L3)
        for x,k in ((262,'cafe'),(288,'greda')): cuadro(f,x,40,x+16,60,lambda X,Y:f.px(X,Y,ramp(P(k),.1+.03*(Y-40)+.2*math.sin(X/3)+r(.1))),NEG)
        tele(f,98,46,54,32,1); f.R(170,48,240,51,NEG[1]); f.R(170,48,240,48,NEG[0])
        for i,x in enumerate(range(176,238,11)): f.R(x,46,x+3,56,NEG[3]); [f.px(x+q,57+j,MET[0 if q==0 else 2]) for j in range(8+i%3*4) for q in range(4 if i%2 else 3)]
        f.R(424,38,496,40,MET[2]); f.R(424,38,496,38,MET[0])
        for i,x in enumerate(range(430,496,13)):
            f.R(x,41,x,46,MET[3])
            if i%2: [f.px(x+round(3*math.sin(j/3.))+q,47+j,ramp(['e88a6a','c04a34','8a2418'],.1+.25*q+(.4 if j%9==0 else 0))) for j in range(34) for q in range(4)]
            else: disco(f,x+1,60,6,13,lambda X,Y,d: ramp(CARNE,.12+.6*d+(-.25 if (X+Y*2)%9==0 else 0)))
        caja(f,178,74,238,90,ROJ,.4,.2,.3) if 0 else None
        for y in (0,): techo(f,BLA,NAR,20,96,8)
    S=tablero('carniceria_huachalomo','Carnicería El Huachalomo',['ffffff','f4f6f6','e4e8ea','c8ced2','a4adb3'],BLA,('bald',['f0f2f2','d8dcde','bcc3c7','98a1a7','747e85'],['e4e7e8','ccd1d4','b0b8bd','8c959c','69737a'],26),544,384,108,NAR,'EL HUACHALOMO','rojo',1,arriba); f=S.S['fondo'][0]
    for x in range(96,428): [f.px(x,232+q,ramp(ROJ,.35+.05*q+r(.06))) for q in range(9)]                     # cinta de espera pegada en el piso
    [f.txt('ESPERE SU TURNO',x,234,'ffffff',None,L3) for x in (112,234,356)]
    def refri(w,seed):
        g,by,cj=vitrina(w,['fdfdfd','dfe5e8','b8c2c8','8c989f','616d75'],MET,corte,corte,False,seed)
        for y in range(28,61):
            for x in range(4,w+2): g.mul(x,y,(1.0,.93,.93))
        g.R(4,27,w+1,28,'ffd0d8'); return g,by,cj
    def pesa(g0): pass
    S.pieza('refri_a',refri(168,3)); S.pieza('refri_b',refri(168,6))
    g=S.S['refri_b'][0]; caja(g,20,4,52,20,ROJ,.2,.3,.3); g.R(24,8,40,13,'0e1014'); g.txt('88',26,8,'8ff0a0',None,L3); g.R(18,1,54,4,MET[0]); g.R(18,4,54,4,MET[3]); botella(g,66,20,0,h=15); botella(g,76,20,1,h=15); g.R(96,6,108,20,'ffffff'); g.R(96,6,97,20,'d5dde2'); g.R(100,4,104,6,'d5dde2')
    g=S.S['refri_a'][0]; caja(g,110,6,146,20,NEG,.2,.3,.3); g.R(114,2,138,8,'7fe0a0'); [g.R(114+i*5,11+j*4,116+i*5,12+j*4,'ffffff') for i in range(5) for j in range(2)]
    def bidones():
        g=Fa(62,56,4); by=51; suelo(g,4,58,by-1,5,120)
        for x,ks,y in ((22,['a8f0c0','4cc878','1e8a48','0e5a2c'],-6),(40,['b8d8ff','5a90e0','2a5cb0','143a78'],-4),(4,['b8d8ff','5a90e0','2a5cb0','143a78'],0)):
            b=by+y; g.G(x,b-26,x+16,b,ks,.1,.5,.2); [g.R(x,b-20+q*7,x+16,b-20+q*7,ks[2]) for q in range(3)]; g.R(x+2,b-24,x+3,b-2,'ffffff'); g.G(x+4,b-34,x+12,b-26,ks,.1,.5,.2); g.R(x+5,b-37,x+11,b-34,'ffffff')
        return g,by,(4,57,14)
    def carbon():
        g=Fa(66,54,5); by=49; suelo(g,4,60,by-1,5,120)
        for x,y in ((32,-10),(4,0),(33,0)):
            b=by+y; [g.px(X,Y,ramp(['f0dcb0','d0b078','a08048','6c5228'],.15+.02*(X-x)+.01*(Y-b+28)+.05*math.sin(Y/3+X)+r(.04))) for X in range(x,x+27) for Y in range(b-28,b+1)]; g.R(x,b-28,x+26,b-26,'8a6838'); g.G(x,b-20,x+26,b-8,NEG,.3,.2,.2); g.txt('CARBON',x+13-g.ancho('CARBON',L3)//2,b-16,'ffd75a',None,L3)
        return g,by,(4,60,16)
    S.pieza('bidones',bidones()); S.pieza('carbon',carbon()); S.pieza('huevos',gondola(84,BLA,fruta,frasco,8,None)); S.pieza('estante',estante(74,3,NAR,[frasco,botella,bolsa],20,None,'ALIÑOS','rojo',5)); S.pieza('congelador',vitrina(110,AZU,BLA,corte,cajita,False,9))
    def banca():
        g=Fa(116,40,5); by=35; suelo(g,5,110,by-1,4,115); vetas(g,3,12,112,20,NAR,5,.12); g.R(3,21,112,23,NAR[4]); [g.R(x,24,x+4,by-1,NEG[2]) for x in (10,56,102)]; [g.G(20+q*30,8,38+q*30,14,ROJ,.1,.3,.3) for q in range(3)]; return g,by,(3,112,12)
    def turnos():
        g=Fa(30,70,5); by=65; suelo(g,6,24,by-1,4,115); g.R(13,30,16,by-3,MET[2]); g.R(13,30,13,by-3,MET[0]); disco(g,15,by-3,9,3,lambda x,y,d:ramp(NEG,.2+.5*d)); disco(g,15,18,11,13,lambda x,y,d:ramp(ROJ,.12+.6*d)); g.R(9,12,21,20,'ffffff'); g.txt('27',11,14,'c22430',None,L3); g.R(13,29,17,36,'ffffff'); return g,by,(8,22,8)
    S.pieza('banca',banca()); S.pieza('turnos',turnos()); S.pieza('verde',maceta(BLA,None,1.2,19)); S.pon('banca',150,300); S.pon('turnos',300,300); S.pon('verde',492,216) if 0 else S.pon('verde',12,216)
    S.pon('refri_a',90,206); S.pon('refri_b',259,206); S.pon('estante',12,134); S.pon('bidones',440,212); S.pon('carbon',20,330); S.pon('congelador',414,322); S.pon('huevos',430,140) if 0 else None
    S.muro(90,110,434,130); S.gente('mesero_barba',259,158); S.punto('carnicero',259,220,'¿Lomo, posta o huachalomo? Le saco la grasita y no se la cobro.','Hablar',44); S.punto('vaca',360,124,'La vaca con todos sus cortes, para no pedir cualquier cosa.','Mirar') if 0 else None; S.guarda(Q+'30_carniceria.png')
# ================================================================== HOSTAL CIELO RASO (living con ventanales al patio)
def arco(f,x0,x1,y0,y1,ks,patio=1):                            # ventanal con arco que da al patio
    cx=(x0+x1)/2; R0=(x1-x0)/2+1
    den=lambda X,Y,m=0: x0-m<=X<=x1+m and Y<=y1 and (Y>=y0+16 or ((X-cx)/(R0+m))**2+((Y-y0-16)/(16+m))**2<1)
    for Y in range(y0-5,y1+4):
        for X in range(x0-5,x1+6):
            if den(X,Y):
                t=(Y-y0)/(y1-y0); f.px(X,Y,ramp(['d8f2ff','f4fbff'],t*2) if t<.35 else ramp(['f0b070','c87c3c','965426'],.2+.3*((X//9)%2)+r(.05)) if t<.62 else ramp(VER,.3+.4*(t-.6)+r(.15)) if t<.8 else ramp(PIED,.2+r(.05)))
            elif den(X,Y,5) or (y1<Y<=y1+3 and x0-5<=X<=x1+5): f.px(X,Y,ramp(ks,.18+.3*((X-x0+5)/(x1-x0+10))+r(.03)))
    n=max(2,(x1-x0)//16)
    for q in range(1,n): X=round(x0+(x1-x0)*q/n); [f.px(X,Y,ks[2]) for Y in range(y0,y1+1) if den(X,Y)]
    for Y in range(y0+16,y1,15): [f.px(X,Y,ks[1]) for X in range(x0,x1+1)]
    f.R(x0-8,y1+3,x1+8,y1+6,ks[0]); f.R(x0-8,y1+7,x1+8,y1+7,ks[4]); [f.mul(X,y1+8+j,.7+.1*j) for X in range(x0-7,x1+9) for j in range(3)]
def cortina(f,x,y0,y1,ks,w=12):
    for Y in range(y0,y1+1): [f.px(x+i,Y,ramp(ks,.15+.35*(.5+.5*math.sin(i*1.5))+.1*(Y-y0)/(y1-y0)+r(.02))) for i in range(w)]
def alfombra(f,x0,y0,x1,y1,ks,b,pat=0):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            e=min(x-x0,x1-x,y-y0,y1-y); k=ks if e>5 else b; t=.25+r(.08)+(.3 if e in(2,5) else 0)
            if e>5: u,v=(x-x0)%26-13,(y-y0)%22-11; t+=(.35 if abs(abs(u)+abs(v)-9)<1.6 else -.12 if abs(u)+abs(v)<4 else 0) if not pat else (.35 if (x//7+y//7)%2 else 0)+(.2 if (x+y)%14<2 else 0)
            f.px(x,y,ramp(k,t))
    for y in range(y0,y1+1,2): f.px(x0-1,y,b[0]); f.px(x0-2,y,b[1]); f.px(x1+1,y,b[0]); f.px(x1+2,y,b[1])
    [f.mul(x,y1+1+j,.75+.1*j) for x in range(x0,x1+3) for j in range(2)]
def baul():
    f=Fa(66,50,5); by=45; suelo(f,3,62,by-1,5,120); ks=['e8b878','c08a48','946226','663f14','402508']; f.G(4,20,61,by,ks,.2,.3,.3,.04); f.G(4,8,61,20,ks,.05,.2,.2,.04); f.R(4,20,61,21,ks[4]); [(f.R(x,8,x+4,by,ks[3]),f.R(x,8,x,by,ks[1])) for x in (12,49)]; f.R(30,18,36,26,ORO[2]); f.R(32,21,34,24,NEG[2]); [f.R(x,y,x+3,y+3,ORO[1]) for x in (4,58) for y in (8,by-3)]
    f.G(22,8,44,24,ROJ,.2,.2,.3); [f.R(22,8+q*4,44,9+q*4,('58d4d8','ffd75a','2a1c10','ffffff')[q]) for q in range(4)]; f.G(28,2,36,9,GRE,.1,.4,.3); [linea(f,32,3,32+q,-0+abs(q)//2,ramp(VER,.3+r(.3))) for q in (-7,-3,3,7)]; return f,by,(4,61,24)
GRE=['e8a070','cc7848','a4562e','78381a','4c200c']
def tronco():                                                  # rama seca con pelotas de luz de colores
    f=Fa(70,120,6); by=114; suelo(f,14,46,by-1,5,120); disco(f,28,by-4,14,5,lambda x,y,d: ramp(PIED,.1+.7*d+r(.05)))
    P_=[(28,by-5),(27,84),(24,62),(27,40),(34,24),(46,14),(60,10)]
    for (a,b),(c_,d) in zip(P_,P_[1:]):
        n=max(abs(a-c_),abs(b-d))
        for i in range(n): x,y=a+(c_-a)*i/n,b+(d-b)*i/n; [f.px(round(x+e),round(y),ramp(NOG,.35+.1*e+(.2 if (round(y)+e)%6==0 else 0)+r(.05))) for e in range(-3,4)]; [f.px(round(x),round(y+e),ramp(NOG,.35+.1*e)) for e in range(-2,3)]
    L=[(60,12),(56,22),(47,17),(40,28),(35,25),(30,44),(22,52),(29,60),(21,70),(28,78),(23,90),(31,98)]
    for q,(x,y) in enumerate(L): k=P(('rojo','naranja','crema','turq')[q%4]); disco(f,x,y,4.6,4.6,lambda X,Y,d: ramp(k,.02+.55*d+(.16 if (X*3+Y*2)%5==0 else 0)))
    return f,by,(18,38,10)
def taca():                                                    # taca-taca
    f=Fa(84,64,7); by=59; suelo(f,5,78,by-1,5,120); [f.R(x,40,x+4,by-1,NAR[4]) for x in (8,72)]; caja(f,4,18,79,42,NAR,.25,.2,.4); f.G(9,14,74,34,['8fdc7a','4cae4a','2c7a34'],.2,.2,.2); f.R(41,14,42,34,'ffffff'); f.R(4,12,79,14,NAR[0])
    for i,x in enumerate(range(15,74,9)): f.R(x,9,x,40,MET[1]); f.R(x-1,41 if i%2 else 6,x+1,45 if i%2 else 10,NEG[2]); [f.R(x-1,y,x+1,y+4,('e8413c','2f86bf')[i%2]) for y in (17,24,30)]
    return f,by,(5,78,26)
def cieloraso():
    W,H,YM=640,416,136; S,f=base('hostal_cieloraso','Hostal Cielo Raso',W,H,YM,('bald',['f6ecdc','e8dac2','d0be9e','b09c7a','8c7858'],['eee2ce','dccbb0','c2ae8c','a08c6a','7c6a4c'],28))
    for v in range(4,H//28):
        for u in range(1,W//28):
            if (u+v)%2: x,y=8+u*28,YM+(v-4)*28; [f.px(x+a,y+b,ramp(['7a90a0','50687a','384c5c'],.3+r(.1))) for a in range(-4,5) for b in range(-4,5) if abs(a)+abs(b)<5 and YM<y+b<H-16 and 8<x+a<W-9]
    vetas(f,8,30,W-9,YM-6,NAR,9,.12,0); f.R(8,YM-6,W-9,YM-1,NAR[3]); f.R(8,YM-6,W-9,YM-6,NAR[0])
    f.G(24,44,196,YM-7,['a8ecdc','72ceba','48a894','2e7c6c'],.15,.2,.2,.02); f.R(22,42,198,44,NAR[1]); f.R(22,42,22,YM-7,NAR[1]); f.R(198,42,198,YM-7,NAR[3])
    tele(f,98,52,82,42,0); caja(f,98,100,180,126,NAR,.3,.3,.3); f.G(100,102,178,124,NEG,.45,.1,.2,.05); f.txt('DESAYUNO 8 A 10',139-f.ancho('DESAYUNO 8 A 10',L3)//2,106,'ffd75a',None,L3); f.txt('PISCINA ABIERTA',139-f.ancho('PISCINA ABIERTA',L3)//2,115,'8ff0e0',None,L3); llavero(f,32,56,4,3,NAR)
    for x0,x1 in ((268,336),(368,466),(498,566)): arco(f,x0,x1,46,112,NAR); cortina(f,x0-19,46,122,['ffffff','f4ece0','dccfba','b8a88e']); cortina(f,x1+8,46,122,['ffffff','f4ece0','dccfba','b8a88e'])
    from cielo_raso import puerta_arco; puerta_arco(f,205,239,60,YM); f.R(244,42,592,44,NEG[1]); techo(f,PINO,NAR)
    for x in (230,): f.R(x,0,x,18,NEG[1]); [linea(f,x,20,x+a,15,ORO[3],2) for a in (-18,18,-9,9)]; [disco(f,x+a,13,3,3.6,lambda X,Y,d:ramp(['fffdf0','ffe080','f0b040'],.1+.6*d)) for a in (-18,-9,9,18)]
    for c0 in (302,417,532):
        for y in range(YM+6,YM+120):
            for x in range(c0-60,c0+70):
                u=x+(y-YM)*.4-c0
                if abs(u)<34 and abs(u)%17>1: f.mul(x,y,(1.13,1.10,1.01))
    alfombra(f,196,226,404,330,['e8b8a0','c07a64','94504a','643440'],['f0dcb8','c8a070','8a6040']); cierra(f,YM,NAR,'CIELO RASO','turq',NAR[2],NAR); S.fondo(f)
    BEI=['f0e2cc','d8c4a4','b8a07c','8e785a','665440']; CU=['e09868','b86a3c','8a4822','5c2c12','381808']; RO=['ff8a80','e03a48','b01c34','7a1026','4a0818']
    S.pieza('sofa',sofa(BEI,96,5)); g,by,cj=sofa(RO,96,6); [g.R(6+q*4,9,9+q*4,33,('2f5fc0','ffd75a','ffffff','c04a9a','28a8b4','e8413c')[q%6]) for q in range(12)]; [g.mul(x,y,.82) for x in range(6,54) for y in range(22,34)]; S.pieza('sofa_rojo',(g,by,cj)); S.pieza('sillon',sofa(CU,40,7)); S.pieza('baul',baul()); S.pieza('tronco',tronco()); S.pieza('taca',taca()); S.pieza('recepcion',recepcion(NAR,PINO,ORO,150,8))
    S.pieza('mesa',mesa(62,32,NAR,['ff9ac8','f0509a','c02a74','841a50'],servida(0),21)); [S.pieza('silla_'+k,silla(NAR,k,None,8)) for k in ('este','oeste')]; S.pieza('planta',maceta(GRE,None,1.3,17)); S.pieza('cactus',cactus(n=3)); S.pieza('agave',agave())
    S.pon('recepcion',24,212); S.pon('sofa',250,234); S.pon('baul',268,284); S.pon('sofa_rojo',250,334) if 0 else S.pon('sofa_rojo',150,338) if 0 else None; S.pon('sillon',200,290); S.pon('sofa_rojo',352,302) if 0 else S.pon('sillon',354,290); S.pon('tronco',418,300); S.pon('taca',500,214)
    for x,y in ((484,296),(484,372)): S.pon('mesa',x,y); S.pon('silla_este',x-24,y-3); S.pon('silla_oeste',x+66,y-3)
    S.pon('sofa_rojo',66,346); S.pon('planta',590,170); S.pon('cactus',12,300); S.pon('agave',12,394); S.pon('planta',592,398)
    S.gente('artesana',104,176); S.punto('recepcion',104,222,'Bienvenido al Cielo Raso. Hay piscina, taca-taca y desayuno hasta las diez.','Hablar',40); S.punto('taca',542,226,'Taca-taca. El que pierde lava la loza.','Mirar'); S.escalera(222,YM+16,'hostal_cieloraso_patio','Salir a la piscina',(222,YM+32),26,'patio','living'); S.guarda(Q+'31_hostal_cieloraso.png')
# ================================================================== HOSTAL LA NANA (pieza, cocina roja y escalera)
def cama(w=66,ks=None,h=74,alm=2):                             # cama vista desde los pies
    f=Fa(w+10,h+34,8); by=h+28; suelo(f,5,w+4,by-1,5,125); ks=ks or ['f4ccd4','dca4b2','b87a8c','8a5466']; GR=['a8aab4','7e818e','5a5d6a','3e404b']
    caja(f,4,4,w+5,30,NAR,.2,.3,.3); [f.px(x,y,ramp(BLA,.05+.10*(y-24)/10+r(.02))) for x in range(6,w+4) for y in range(24,36)]
    q=(w-6)//alm
    for i in range(alm): x=8+i*q; f.G(x,20,x+q-5,33,GR,.05,.3,.3); f.G(x+2,17,x+q-7,28,ks,.0,.3,.2)
    for y in range(34,by-4):
        for x in range(4,w+6): e=min(x-4,w+5-x); g=GR if 48<y<by-20 else ks; f.px(x,y,ramp(g,.10+.12*(x-4)/w+(.26 if (y%6==0) else 0)+(.14 if x%8==0 else 0)+(.28 if e<4 else 0)+(.25 if y>by-14 else 0)+r(.02)))
    f.R(4,by-4,w+5,by-3,ks[3]); [f.R(x,by-2,x+3,by-1,NAR[4]) for x in (6,w)]; return f,by,(4,w+5,h-14)
def nana():
    W,H,YM=576,400,128; S,f=base('hostal_nana','Hostal La Ñaña',W,H,YM,('bald',['e8e0d4','d0c6b8','b0a698','8c8276','685f54'],['dcd2c4','c2b6a6','a09484','7c7264','5a5146'],28)); BL=['fffefa','f6f0e6','e4dccc','c8beac','a49a88']
    f.G(8,8,W-9,YM-6,BL,.08,.14,.2,.015); [f.px(x,YM-6+j,ramp(NAR,.4+.1*j)) for x in range(8,W-8) for j in range(6)]; [f.px(x,y,ramp(BL,.4+.06*y)) for x in range(W) for y in range(8)]; oscuro(f,8,W-9,8,8,.75)
    # ventana con cortina burdeo
    caja(f,112,28,168,90,BLA,.15,.3,.3); [f.px(x,y,ramp(['e8f8ff','bfe4f8','fffef4'],(y-32)/56+r(.02))) for y in range(32,87) for x in range(116,165)]; f.R(140,32,141,87,'ffffff'); f.R(116,58,164,59,'ffffff'); f.R(98,22,182,24,NEG[1]); BU=['e05a6a','b02a40','7c1628','500c18']; cortina(f,102,24,100,BU,14); cortina(f,166,24,100,BU,14)
    cuadro(f,206,44,220,74,lambda x,y:f.px(x,y,'fbf6e8'),NAR); linea(f,213,56,212,71,VER[2]); linea(f,212,66,208,61,VER[1],2); linea(f,213,64,217,60,VER[1],2); [disco(f,213+a,54+b,2.4,2.2,lambda X,Y,d:ramp(ROJ,.1+.5*d)) for a,b in ((-3,0),(3,0),(0,-3),(0,3))]; disco(f,213,54,1.5,1.5,lambda X,Y,d:ORO[1]); f.R(192,30,193,38,NOG[2]); f.R(190,33,195,34,NOG[2])
    # escalera blanca con closet de madera debajo
    for y in range(14,YM-6):
        for x in range(240,372):
            s=(x-240)//11; ye=22+s*8
            if y>=ye+8: f.px(x,y,ramp(PINO,.16+.05*((x//22)%2)+.05*math.sin(y/6+x//22)+r(.03)+(.4 if x%22==0 else 0)))
            elif y>=ye: f.px(x,y,ramp(BL,.05+.05*(y-ye)))
        
    for s in range(12): x,y=240+s*11,22+s*8; f.R(x,y,x+10,y+1,NAR[1]); f.R(x+10,y,x+10,y+8,'c8beac'); f.R(x+5,y-20,x+6,y,NEG[1])
    for s in range(131): f.R(240+s,1+round(s*8/11)+2,240+s,4+round(s*8/11)+2,NAR[1]) if s*8/11<100 else None
    for x in (262,284,306): f.R(x-4,96,x-3,102,ORO[1])
    # cocina: muebles blancos, cubierta roja, azulejo con guarda de flores
    x0,x1=384,W-9
    for y in range(56,96):
        for x in range(x0,x1+1): f.px(x,y,ramp(BLA,.12+r(.02)+(.3 if x%14==0 or y%14==0 else 0)))
    for x in range(x0,x1+1): [f.px(x,74+j,('b2bdc5' if j in(0,6) else ('e8413c' if (x+j)%8==2 else '5a78b0' if (x+j)%8==5 else 'f6f0e6'))) for j in range(7)]
    for i,x in enumerate(range(x0+44,x1-20,33)): caja(f,x,14,x+31,52,BLA,.10,.2,.25); f.R(x+(3 if i%2 else 26),30,x+(5 if i%2 else 28),44,'e8413c'); f.txt(('TAZAS','PLATOS','VASOS','MAS')[i],x+16-f.ancho(('TAZAS','PLATOS','VASOS','MAS')[i],L3)//2,20,'2e9474',None,L3)
    f.G(x0+2,24,x0+40,38,ZIN,.1,.2,.4); f.R(x0+2,38,x0+40,40,NEG[2])
    f.R(x0,92,x1,99,'e8413c'); f.R(x0,92,x1,92,'ff9a8a'); f.R(x0,100,x1,101,'6c0e1a')
    for i,x in enumerate(range(x0+40,x1-20,33)): caja(f,x,102,x+31,YM+2,BLA,.12,.25,.25); f.R(x+(26 if i%2 else 3),108,x+(28 if i%2 else 5),120,'e8413c')
    caja(f,x0,90,x0+38,YM+3,ZIN,.05,.3,.3); f.R(x0+4,104,x0+34,120,NEG[2]); f.R(x0+6,106,x0+32,112,'5a3a20'); [f.R(x0+4+q*7,98,x0+7+q*7,100,NEG[2]) for q in range(5)]; [disco(f,x0+10+q*18,91,7,2.4,lambda X,Y,d:NEG[2] if d>.4 else NEG[0]) for q in (0,1)]; disco(f,x0+28,84,8,7,lambda X,Y,d: ramp(MET,.05+.6*d)); f.R(x0+20,75,x0+36,77,NEG[2])
    f.R(452,86,484,93,'c22430'); [f.R(454+q*6,78,456+q*6,92,'ffffff') for q in range(5)]; f.G(500,78,512,92,BLA,.1,.4,.2); f.R(512,80,514,88,'d5dde2'); f.G(528,72,542,92,ROJ,.1,.4,.2); [linea(f,535,74,532+q*2,64-q%2*3,PINO[2]) for q in range(4)]
    [f.mul(x,YM+4+j,.6+.1*j) for x in range(x0,x1+1) for j in range(4)]
    llavero(f,24,44,5,2,NAR); caja(f,20,22,88,38,NAR,.25,.3,.3); f.txt('LA ÑAÑA',54-f.ancho('LA ÑAÑA')//2,26,ORO[:3],'421c08')
    alfombra(f,196,232,320,300,['f4ece0','d8c8b0','b09a7c','7c684c'],['b02a40','7c1628','500c18'],1); charco(f,60,260,140,260,1.07); cierra(f,YM,BL,'LA ÑAÑA','rojo','b02a40',NAR); S.fondo(f)
    S.pieza('recepcion',recepcion(NAR,PINO,ORO,120,9)); S.pieza('cama',cama()); S.pieza('cama1',cama(44,None,74,1)); S.pieza('mesa',mesa(74,32,['ff9a8a','e8413c','c22430','8e1624','5c0e1a','3a0810'],None,servida(0),23)); [S.pieza('silla_'+k,silla(BLA,k,ROJ,8)) for k in ('este','oeste','sur','norte')]
    def velador():
        g=Fa(34,52,4); by=47; suelo(g,5,28,by-1,4,115); caja(g,5,24,28,by,NAR,.2,.3,.3); g.R(3,22,30,24,NAR[0]); g.R(14,32,19,33,ORO[1]); g.R(15,12,17,22,ORO[2]); [g.px(17+e-1,2+j,ramp(['fffdf0','ffe9a8','f0c060'],.1+.05*(e+6))) for j in range(11) for e in range(-3-j//2,4+j//2)]; return g,by,(5,28,14)
    def refrigerador():
        g=Fa(48,96,4); by=91; suelo(g,4,43,by-1,5,120); caja(g,4,8,43,by,BLA,.10,.25,.3); g.R(4,38,43,39,'8b98a2'); g.R(38,16,40,32,'e8413c'); g.R(38,46,40,70,'e8413c'); [disco(g,x,y,3,3,lambda X,Y,d:k) for x,y,k in ((12,18,'ff7ab0'),(20,26,'58d4d8'),(14,52,'ffd75a'),(24,60,'7fbf4a'))]; return g,by,(4,43,22)
    S.pieza('velador',velador()); S.pieza('refri',refrigerador()); S.pieza('planta',maceta(BLA,None,1.2,19)); S.pieza('sofa',sofa(['e8b0bc','c87a8c','9c5266','6c3244'],74,5))
    S.pon('recepcion',22,204); S.pon('cama',30,356); S.pon('velador',112,310); S.pon('cama1',152,356) if 0 else None; S.pon('sofa',216,240) ; S.pon('refri',336,166); S.pon('mesa',436,250); S.pon('silla_este',412,247); S.pon('silla_oeste',516,247); S.pon('silla_sur',462,216); S.pon('silla_norte',462,268)
    S.pon('cama1',400,370); S.pon('velador',462,322); S.pon('cama1',500,370); S.pon('planta',176,160); S.pon('planta',12,396) if 0 else None
    S.gente('recepcionista',66,170); S.punto('recepcion',84,214,'Pase, mijito. La cocina es de todos, pero la loza se lava sola nunca.','Hablar',40); S.punto('cocina',470,146,'MANTENER LA COCINA LIMPIA. Si rompes algo, avisa.','Mirar',34); S.guarda(Q+'32_hostal_nana.png')
if __name__=='__main__':
    for n in (sys.argv[1:] or ['bar','carniceria','cieloraso','nana']): globals()[n]()
