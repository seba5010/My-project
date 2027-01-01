# Piezas y cocina de los hostales Sabana Corta y El Cachurero, cada una en su mapa. Dibujadas desde cero mirando las fotos.
from nana import *
import plantas
NAV=['5a84d8','2c50a8','183478','0e2050','070f28']; AZC=['f8fcff','e4ecf6','c0d0e4','8ca4c4','5c7494']; PET=['5c6a86','323e58','1c2438','101522','080a12']; TOP=['e8dcc8','c8b8a0','a8967c','80705a','584c3c']; LIM=['f0ffb8','b8f060','78cc30','488c1c','28540f']; CAO=['c87850','984a2c','6c2e1a','44180e','260c06']; RJF=['f49090','d84850','b02c3c','781828','460c16']; ROBL=['ffe4b0','f4c47c','dca050','b87a34','845420','573410']
def tablones(f,x0,x1,y0,y1,ks,paso=17,seed=1):                  # piso de tablas largas de pino con nudos
    N=[]
    for v in range((y1-y0)//paso+1):
        random.seed(seed*97+v); N+= [(random.uniform(x0,x1),y0+v*paso+random.uniform(4,paso-4),random.uniform(1.0,1.7)) for _ in range(3)]
    vetas(f,x0,y0,x1,y1,ks,paso,.18,1,.40,150)
    for y in range(y0,y1+1): [f.mul(x,y,1+.05*math.sin((x+y//paso*61)*.021+.9*math.sin((y-y0)%paso*.5+x*.03))) for x in range(x0,x1+1)]
    for x,y,q in N: mancha(f,x,y,q*1.5,q,lambda a:1,ks[1:5],a=.42); [f.mul(round(x+q*2.6*math.cos(math.radians(a))),round(y+q*1.7*math.sin(math.radians(a))),.88) for a in range(0,360,14)]
def cama_madera(w,h,col,fun,cab,seed,estampa=None,acol=0,cosas=()):  # cama de armazon de madera a la vista
    v=plantas.BLA; plantas.BLA=fun
    try: f,by,c=cama2(w,h,col,None,2,cab,fun,seed)
    finally: plantas.BLA=v
    x0,x1=8,w+8
    if estampa:                                                 # flores azules en las almohadas
        for q in range(34):
            x,y=random.randint(x0+8,x1-8),random.randint(27,47)
            if f.P[x,y][3]>200: k=estampa[q%3]; [f.P[x+a,y+b][3]>200 and f.px(x+a,y+b,k) for a in (-1,0,1) for b in (-1,0,1) if abs(a)+abs(b)<2 or q%4==0]; f.px(x,y,'fff6d0' if q%3==0 else k)
    if acol:
        for y in range(62,by-6):
            for x in range(x0,x1+1): u,v=(x-x0-w/2)%acol,(y-62)%acol; e=min(u,acol-u,v,acol-v); f.P[x,y][3]>200 and f.mul(x,y,.80 if e<1 else .90 if e<2 else 1+.09*math.sin(u/acol*math.pi)*math.sin(v/acol*math.pi)-(.05 if v>acol*.6 else 0))
    for x in range(x0-3,x1+4):                                  # larguero de madera a los pies
        [f.px(x,by-8+j,ramp(cab,.10+.13*j+.05*math.sin(x*.2)+r(.03))) for j in range(6)]
    for x in (x0-3,x1-1): f.G(x,by-22,x+4,by,cab,.10,.4,.2); f.R(x,by-22,x+4,by-21,cab[0])
    for fn in cosas: fn(f,(x0+x1)//2,by)
    return f,by,c
def ropa(ks,dx,dy,rx,ry,lunar=None):                            # ropa tirada encima de la cama
    def fn(f,cx,by):
        X,Y=cx+dx,by+dy; [f.mul(x,y,.78) for x in range(int(X-rx-2),int(X+rx+5)) for y in range(int(Y),int(Y+ry+5)) if ((x-X-2)/(rx+2))**2+((y-Y-3)/ry)**2<1]
        mancha(f,X,Y,rx,ry,lambda a:.86+.10*math.sin(a*3+dx)+.07*math.sin(a*7),ks,a=.22,k=.34)
        for q in range(6): a=q*1.05+dx; tallo(f,X+math.cos(a)*rx*.2,Y+math.sin(a)*ry*.2,X+math.cos(a)*rx*.72,Y+math.sin(a)*ry*.7,ks[2:],2)
        mancha(f,X-rx*.35,Y-ry*.3,rx*.45,ry*.42,lambda a:.9+.12*math.sin(a*4),ks,a=.10,k=.4)
        if lunar: [f.px(x,y,lunar) for x in range(int(X-rx),int(X+rx)) for y in range(int(Y-ry),int(Y+ry)) if ((x-X)/rx)**2+((y-Y)/ry)**2<.7 and (x*5+y*3+x*y)%11==0]
    return fn
def mochila(seed=5,ks=PET,m=1):                                 # mochila de viaje negra, apoyada en el piso
    f=Fa(70,84,seed); by=77; suelo(f,10,60,by-1,6,130); X=lambda e:35+m*e
    mancha(f,X(2),by-32,20,30,lambda a:1-.05*math.cos(4*a)+.02*math.sin(a*7),ks,a=.26,k=.44); mancha(f,X(0),by-59,17,9.5,lambda a:1-.04*math.cos(2*a),ks,a=.10,k=.44); mancha(f,X(2),by-17,15,12,lambda a:1-.06*math.cos(4*a),ks,a=.14,k=.42); mancha(f,X(18),by-30,6,14,lambda a:1,ks,a=.3)
    for y in (by-50,by-32): [f.px(x,y+round(1.6*math.cos((x-35)*.1)),ks[0] if x%5 else ks[3]) for x in range(18,54)]; f.G(33,y-1,39,y+3,MET,.2,.3,.2)
    for s_,l in ((-1,26),(1,22)): tallo(f,X(s_*13),by-46,X(s_*24),by-12,ks[:3],-10,3); tallo(f,X(s_*20),by-14,X(s_*(l+4)),by-3,ks[1:],3,2)
    [f.px(round(X(-17)+4*math.cos(math.radians(a))),round(by-30+6*math.sin(math.radians(a))),LIM[1]) for a in range(0,360,12)]; tallo(f,X(-6),by-66,X(6),by-66,ks[:2],5,2); f.G(29,by-22,42,by-20,ks,.7,.1,.1); [f.px(x,by-22,MET[1]) for x in range(29,43,2)]
    return f,by,(14,56,18)
def ventil(seed=3):                                             # ventilador de pie verde lima
    f=Fa(52,98,seed); by=91; suelo(f,8,44,by-1,5,120); mancha(f,26,by-5,18,6,lambda a:1,LIM,a=.12); mancha(f,26,by-8,7,3,lambda a:1,LIM,a=.05)
    for y in range(42,by-7): [f.px(25+q,y,(LIM[1],LIM[2],LIM[3])[q] if y>62 else BLA[1+q]) for q in range(3)]
    mancha(f,26,24,21,21,lambda a:1,['ffffff','eef6ee','d4e4d4'],a=.1,k=.2)
    for q in range(3):
        a0=q*2.094+.4
        for y in range(4,45):
            for x in range(6,47): d=math.hypot(x-26,y-24); a=(math.atan2(y-24,x-26)-a0-d*.035)%6.283; 3<d<17.5 and a<1.45 and f.px(x,y,ramp(LIM,.14+.40*a/1.45+r(.03)))
    for a in range(0,360,10): t=math.radians(a); [f.px(round(26+d*math.cos(t+d*.012)),round(24+d*math.sin(t+d*.012)),BLA[2 if a%20 else 1]) for d in range(5,21,1) if a%20==0 or d>17]
    for a in range(0,360,3): t=math.radians(a); f.px(round(26+21*math.cos(t)),round(24+21*math.sin(t)),BLA[0 if 150<a<300 else 3]); f.px(round(26+20*math.cos(t)),round(24+20*math.sin(t)),BLA[1 if 150<a<300 else 4])
    mancha(f,26,24,4.6,4.6,lambda a:1,LIM,a=.06); return f,by,(9,43,12)
def banca_listones(w=86,ks=CAO,seed=4):                         # banca baja de madera con asiento de listones
    f=Fa(w+10,46,seed); by=40; suelo(f,6,w+4,by-1,4,115)
    for x in (12,w-8): f.G(x,17,x+5,by-3,ks,.24,.3,.2); f.G(x-5,by-5,x+10,by-1,ks,.12,.2,.4)
    for y in range(6,18):
        for x in range(5,w+5):
            m_=8<=y<=13; u=(x-9)%11; f.px(x,y,ramp(ks,.06+.03*(y-6)+.05*math.sin(x*.2+y)+(.30 if y>15 else 0)+r(.03)) if not m_ or u>4 or x<9 or x>w else ks[4])
    return f,by,(5,w+4,12)
def repisa(f,x0,x1,y,ks=ROBL):
    vetas(f,x0,y,x1,y+3,ks,4,.12); f.R(x0,y+4,x1,y+4,ks[4]); [(f.R(x,y+4,x+2,y+15,NEG[1]),linea(f,x+2,y+13,x+9,y+5,NEG[2],2)) for x in (x0+8,x1-12)]; [f.mul(x,y+5+j,.76+.07*j) for x in range(x0+2,x1+3) for j in range(3)]
def velita(f,x,y):                                              # lampara blanca de pantalla sobre la repisa
    f.G(x-4,y-13,x+4,y,CR,.10,.3,.3); [f.px(round(x+e),y-28+j,ramp(['fffef8','fff4dc','f0d8a8'],.05+.4*(e+5+j*.35)/(10+j*.7))) for j in range(15) for e in range(-12,13) if abs(e)<=5+j*.35]; [f.mul(X,Y,(1+.12*(1-d),1+.07*(1-d),1-.10*(1-d))) for X in range(x-30,x+31) for Y in range(y-46,y+4) for d in [math.hypot((X-x)/30,(Y-y+22)/25)] if d<1]
def pieza_sabana():
    W,H,YM=512,400,134; random.seed(291); S=Salon('hostal_sabana_pieza','Hostal Sábana Corta: pieza 1',W,H); f=Fa(W,H,291)
    tablones(f,8,W-9,YM,H-15,ROBL,18,29)
    for y in range(0,YM):                                       # muro crema y cielo inclinado de tablas pintadas
        for x in range(8,W-8): f.px(x,y,ramp(['fff8ea','f6ead4','e8d6b8','ceb692','a48c68'],.12+.20*(y-40)/(YM-40)+.10*x/W+.03*math.sin(x*.19+y*.13)*math.sin(x*.06)+r(.03)))
    cie=lambda x: 40-26*(x-8)/(W-16)*.0+12*math.sin((x-8)/(W-16)*math.pi*.5)
    for x in range(8,W-8):
        L=int(cie(x))
        for y in range(0,L): u=(y+ (x-8)*.05)%9; f.px(x,y,ramp(['fffaf0','f4ead8','e4d6be','c8b698','9c8a6e'],.10+.26*y/L+(.34 if u<1 else 0)+.04*math.sin(x*.05+y//9*2)+r(.03)))
        [f.px(x,L+j,ramp(CR,.04+.13*j)) for j in range(4)]; [f.mul(x,L+4+j,.72+.04*j) for j in range(7)]
    for x in range(56,236):                                     # franja de luz del tragaluz
        L=int(cie(x)); [f.px(x,L-5+j,ramp(['ffffff','f4fcff','d8f0fc'],.05+.08*j+r(.03))) for j in range(8) if 3<x-56+j and x+j<238]; [f.mul(x,y,(1+.07*(1-(y-L)/70),1+.07*(1-(y-L)/70),1+.09*(1-(y-L)/70))) for y in range(L+4,L+70)]
    for x in range(8,W-8): [f.px(x,YM-8+j,ramp(CAO,.08+.09*j+.05*math.sin(x*.2)+r(.03))) for j in range(8)]; f.px(x,YM-26,'fffdf6'); f.px(x,YM-25,'c8b89c')
    # mosaico verde agua con marco de madera
    f.G(118,62,228,94,CAO,.06,.14,.24); f.R(122,66,224,90,CAO[4])
    for y in range(67,90):
        for x in range(123,224):
            n=(x-123)//17; u=((x-123)%17-8)/8; v=(y-78)/11; d=abs(u)*.9+abs(v)*.5; z=abs(math.sin(d*7+n)); f.px(x,y,ramp(['f4fffa','c4ecdc','7cc4ac','3c8c78'],.10+.62*(z>.62)*(.5+.5*z)+.12*(v+1)/2+r(.05)) if (x-123)%17 else 'f8f4e8')
    for q in range(3):                                          # perchero verde de fierro
        for a in range(0,300,8): t=math.radians(a+110); f.px(round(78+q*9+4*math.cos(t)),round(70+q*2+9*math.sin(t)),LIM[2]); f.px(round(79+q*9+4*math.cos(t)),round(70+q*2+9*math.sin(t)),LIM[3])
    f.R(72,82,104,83,LIM[2]); [mancha(f,x,86,2,2,lambda a:1,LIM,a=.1) for x in (75,84,93,102)]
    # televisor en brazo negro
    f.G(24,58,29,82,NEG,.2,.3,.2); linea(f,29,68,40,64,NEG[1],3); linea(f,29,74,40,70,NEG[2],2); f.G(34,46,70,80,NEG,.55,.2,.2); [f.px(x,y,ramp(['4c5c78','28324a','141a2a'],.2+.5*(y-48)/30+(-.2 if (x+y)%34<5 else 0)+r(.03))) for x in range(36,69) for y in range(48,78)]; linea(f,30,84,38,92,NEG[2]); linea(f,38,92,34,YM-26,NEG[2])
    repisa(f,270,308,92); velita(f,288,91); repisa(f,452,498,92); [f.G(456+q*7,92-h,461+q*7,91,ks,.15,.3,.3) for q,(h,ks) in enumerate(((14,NAV),(17,RJF),(12,ORO),(15,TUR)))]; cuadro(f,344,58,420,82,lambda x,y:f.px(x,y,ramp(['b8e0f4','f8f0e0'],(y-58)/14) if y<68+4*math.sin(x*.12)+2*math.sin(x*.31) else ramp(['c89868','946844','5c402c'],.2+.03*(y-66)+.2*math.sin(x*.12+1)**2+r(.06)) if y<77 else ramp(HOJA,.3+r(.2))),CAO)
    bajada(f,168,YM+192,['f0f4fc','a8bcdc','5c7cb4','2c4478'],1.2); oscuro(f,8,W-9,YM,10,.60); bordes(f,CR,0,16,CAO[1]); portal(f,W//2,CAO); S.fondo(f)
    P={'cama':cama_madera(128,140,NAV,AZC,CAO,6,('2c50a8','5a84d8','183478')),'banca':banca_listones(),'ventil':ventil(),'maleta':maleta(),'pantuflas':pantuflas(),'cinta':cinta(9,['f8f8f4','dcdcd4','b0b0a8','7c7c74','54544c']),'velador':velador(CAO,4,1),'silla':silla_tapiz(NAV,'oeste',CAO)}
    for k,t in P.items(): S.pieza(k,t)
    for q in (('cama',312,YM+134),('banca',128,YM+40),('ventil',30,YM+76),('maleta',24,YM+214),('pantuflas',268,YM+116),('cinta',444,YM+242),('velador',268,YM+36),('silla',452,YM+190)): S.pon(*q)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-46); S.sal=(0,0,0,0)
    S.punto('cama',300,YM+96,'El plumón azul es enorme. La sábana, en cambio, llega hasta la rodilla.','Mirar',34); S.punto('techo',420,YM+154,'Cuidado con la cabeza: el techo baja por ese lado.','Mirar',28); S.punto('ventil',56,YM+92,'El ventilador verde. Tiene tres velocidades: poco, bastante y despeinado.','Mirar',28)
    S.escalera(W//2,H-24,'hostal_sabana','Salir al patio',(W//2,H-52),26,'puerta','pieza'); S.guarda(Q+'29_hostal_sabana_pieza.png')
def cocina_sabana():
    W,H,YM=576,416,134; random.seed(292); S=Salon('hostal_sabana_cocina','Hostal Sábana Corta: la cocina',W,H); f=Fa(W,H,292); XC=372
    for y in range(YM,H-15):                                    # piso de trencito blanco y negro
        for x in range(8,W-8):
            a,b=x,y-YM; u=(a+b)//5; v=(a-b)//5; q=(u+2*(v//2 if 0 else 0)); n=((a//10)+(b//5))%2; z=((a+ (b if (a//10)%2 else -b))//4)%2
            f.px(x,y,ramp(['cfcdc8','b4b2ae','92908e'],.18+.12*math.sin(x*.05+y*.07)+r(.06)) if z else ramp(['666a76','4a4e5a','343844'],.30+r(.08))); (a%10==0) and f.mul(x,y,.82)
    tablones(f,XC,W-9,YM,H-15,ROBL,18,31); f.G(XC-3,YM,XC+2,H-16,CAO,.2,.3,.1)
    muro_blanco(f,W,YM)
    for y in range(8,YM-10): [f.mul(x,y,(1.0,.955,.93)) for x in range(8,W-8)]
    # muebles altos claros sobre repisa de madera
    for q,x in enumerate(range(12,340,41)):
        f.G(x,10,x+39,56,['fffdf4','f4eee0','e0d6c2','baae96','8c8068'],.10,.12,.18); 
        for k in (0,1): f.R(x+3+k*18,14,x+17+k*18,14,'c8bca4'); f.R(x+3+k*18,14,x+3+k*18,52,'c8bca4'); f.R(x+3+k*18,52,x+17+k*18,52,'ffffff'); f.R(x+17+k*18,14,x+17+k*18,52,'ffffff')
        f.R(x+19,10,x+20,56,'a89c84'); f.R(x+15,40,x+16,50,MET[1]); f.R(x+23,40,x+24,50,MET[1]); f.R(x,56,x+39,56,'8c8068')
    vetas(f,10,57,342,61,ROB[1:],5,.2); oscuro(f,10,342,62,6,.66)
    for y in range(64,YM-38):                                   # ceramica blanca tipo metro
        for x in range(8,344): v=(y-64)//8; a=(x+v%2*11)%22; f.px(x,y,ramp(['ffffff','f4f4f2','dedcd8','b8b4ae'],.08+.06*math.sin((x+v%2*11)//22*3+v*2)+(.40 if a==0 or (y-64)%8==0 else 0)+(-.05 if (y-64)%8==1 else 0)+r(.02)))
    f.G(158,57,216,64,MET,.08,.2,.3); f.R(156,65,218,67,MET[4]); [f.mul(x,y,(1.05,1.02,.90)) for x in range(160,214) for y in range(68,90)]
    # cubierta de madera y muebles azul noche
    y1=YM-38; vetas(f,8,y1,344,y1+6,['d89468','b06a42','844a2a','5c301a','3a1c0e'],7,.14,1,.2,120); f.R(8,y1,344,y1,'f0b088'); f.R(8,y1+7,344,y1+7,'2a140a')
    for q,x in enumerate(range(10,330,46)):
        if 158<=x+20<=214: continue
        f.G(x,y1+8,x+44,YM+1,PET,.20,.18,.22); f.R(x+44,y1+8,x+44,YM+1,PET[4]); f.R(x,y1+8,x+43,y1+8,PET[0])
        if q%3==2: [(f.R(x+3,y1+9+k*10,x+41,y1+9+k*10,PET[4]),f.R(x+15,y1+13+k*10,x+29,y1+14+k*10,MET[1])) for k in range(3)]
        else: f.R(x+22,y1+9,x+22,YM,PET[4]); f.R(x+17,y1+14,x+18,y1+25,MET[1]); f.R(x+26,y1+14,x+27,y1+25,MET[1])
    oscuro(f,8,344,y1+8,5,.62); f.R(8,YM-3,344,YM+2,PET[4])
    f.G(160,y1+8,214,YM+1,MET,.12,.16,.2); f.R(160,y1-1,214,y1+1,NEG[2]); [f.R(164+q*24,y1-3,184+q*24,y1-2,NEG[1]) for q in (0,1)]; [mancha(f,167+q*10,y1+13,2.4,2.2,lambda a:1,NEG,a=.1) for q in range(5)]; f.G(165,y1+18,209,YM-6,['5c5048','342c28','1a1614','0a0808'],.3,.2,.3); f.R(164,y1+17,210,y1+17,MET[0])
    for x,ks in ((168,RJF),(186,PET),(98,OLI),(70,ROSA)): [f.px(x+i,y,ramp(ks,.10+.42*abs(math.sin(i*.7+x))+(.25 if (y-y1)%7==0 and ks is OLI else 0)+r(.04))) for y in range(y1+16,y1+34) for i in range(int(12+1.5*math.sin(y*.2)))]
    f.G(180,y1-7,204,y1-3,NEG,.2,.3,.3); linea(f,204,y1-6,216,y1-9,NEG[1],2); f.G(222,y1-22,234,y1-8,['f4fcff','c8e0ec','8cacbc'],.1,.4,.2); f.G(221,y1-8,235,y1,NEG,.2,.4,.2); f.R(223,y1-24,233,y1-23,NEG[1]); mancha(f,228,y1-14,4,4,lambda a:1,HOJA,a=.2)
    for q in range(7): botella(f,82+q*8,y1,q)
    [frasco(f,22+q*13,y1,q,h=12) for q in range(4)]; f.G(106,74,148,77,MET,.1,.2,.3); [f.G(108+q*7,66,112+q*7,73,(ORO,RJF,HOJA,NAJ,CAO,TUR)[q%6],.1,.4,.2) for q in range(6)]; [linea(f,120+q*8,78,120+q*8+(q-1),92,NEG[1],2) for q in range(4)]; [mancha(f,120+q*8+(q-1),93,2.6,3,lambda a:1,NEG if q%2 else MET,a=.1) for q in range(4)]
    f.G(252,y1-14,288,y1,HOJA,.2,.2,.3); [f.R(x,y1-11,x+2,y1-3,HOJA[4]) for x in range(255,286,6)]; [mancha(f,257+q*8,y1-15,4,3.4,lambda a:1,(RC,NAJ,ORO,HOJA)[q],a=.12) for q in range(4)]; f.G(296,y1-9,320,y1,NAJ,.12,.2,.3)
    # ventanal con cortina blanca y foto
    f.G(462,18,556,YM-12,BLA,.05,.1,.2)
    for y in range(24,YM-18): [f.px(x,y,ramp(['e8f8ff','fffef4','fff6dc'],.1+.7*(y-24)/96+r(.02)) if y<82+4*math.sin(x*.2) else ramp(HOJA,.18+.3*abs(math.sin(x*.4+y*.3))+r(.10))) for x in range(468,551)]
    f.R(508,24,510,YM-18,'ffffff'); f.R(468,62,551,63,'f0f4f6')
    for s_,bx in ((1,448),(-1,564)):
        for y in range(16,YM-3): t=(y-16)/118; w=26-10*math.sin(min(1,t/.6)*1.57)**2 if t<.6 else 16+8*((t-.6)/.4)**.7; [f.px(bx+s_*i,y,ramp(['ffffff','f6f4ee','e2dccf','c0b8a8'],.06+.52*abs(math.sin(i*.52+t*1.3))**1.3+r(.03))) for i in range(int(w)) if 8<bx+s_*i<W-9]
    f.R(440,14,W-10,15,NEG[2]); orquidea(f,392,40,28,40)
    for y in range(YM+6,YM+120):
        for x in range(XC,W-9): u=x-(y-YM)*-.30-470; abs(u)<34 and abs(u)>2 and f.mul(x,y,(1.13,1.10,1.02))
    oscuro(f,8,W-9,YM,10,.62); bordes(f,CR,0,16,CAO[1]); portal(f,W//2,CAO); S.fondo(f)
    def isla():                                                 # isla de cubierta de madera con frente rojo de roseta
        g=Fa(172,94,5); by=88; suelo(g,8,162,by-1,6,125)
        for y in range(44,by):
            for x in range(16,156):
                if x<44: g.px(x,y,ramp(CAO,.20+(.35 if (y-44)%5==0 else 0)+(.4 if x in(18,42) else 0)+r(.03)) if 18<=x<=42 and 50<y<by-6 else ramp(CAO,.12+r(.03)))
                else: u,v=((x-44)%14-7)/7,((y-44)%12-6)/6; d=math.hypot(u,v); z=math.cos(math.atan2(v,u)*6)*.12; g.px(x,y,ramp(RJF,.34+(-.26 if abs(d-.72+z)<.10 or d<.22 else 0)+.10*(x-44)/112+(.20 if y>by-6 else 0)+r(.04)))
        vetas(g,4,6,166,40,['e8a878','c07c50','965832','6c3a1e','462210'],9,.16,1,.22,96); [g.R(4,41+j,166,41+j,['965832','6c3a1e','462210','2a140a'][j]) for j in range(4)]; g.R(4,6,166,6,'ffd0a0'); [g.mul(x,45+j,.6+.09*j) for x in range(16,156) for j in range(4)]
        vetas(g,52,14,88,30,ROBL,6,.12); g.R(52,31,88,32,ROBL[4]); mancha(g,70,19,14,8,lambda a:1,TUR,a=.12); mancha(g,70,16,11,4,lambda a:1,TUR[1:],a=.3); 
        for a in range(0,360,4): t=math.radians(a); g.px(round(112+13*math.cos(t)),round(18+5*math.sin(t)),RC[1]); g.px(round(112+9*math.cos(t)),round(30+3*math.sin(t)),RC[2]); a%24==0 and linea(g,round(112+13*math.cos(t)),round(18+5*math.sin(t)),round(112+9*math.cos(t)),round(30+3*math.sin(t)),RC[2])
        [mancha(g,107+q*5,19-(q%2)*2,3.6,3.2,lambda a:1,(NAJ,HOJA,ORO)[q],a=.12) for q in range(3)]; return g,by,(8,162,38)
    def refri():
        g=Fa(58,124,4); by=118; suelo(g,5,52,by-1,5,120); g.G(6,10,51,by,MET,.24,.22,.16); g.R(6,10,51,10,MET[0]); g.R(6,46,51,48,NEG[1]); [g.px(x,y,ramp(MET,.12+r(.03))) for x in range(12,17) for y in range(12,by-4)]; g.G(44,22,47,42,MET,.02,.6,.1); g.G(44,54,47,86,MET,.02,.6,.1); g.R(9,by-4,48,by-1,NEG[2])
        g.G(16,16,28,34,RJF,.1,.3,.2); g.G(17,52,27,62,CR,.05,.2,.2); g.G(30,60,38,68,TUR,.1,.2,.2); mancha(g,32,24,3,3,lambda a:1,ORO,a=.1); return g,by,(6,51,20)
    def basurero():
        g=Fa(34,52,4); by=47; suelo(g,6,27,by-1,4,120); [g.px(x,y,ramp(MET,.10+.60*abs((x-5)/23-.30)+r(.02))) for y in range(12,by) for x in range(6,28)]; mancha(g,17,11,11.5,5,lambda a:1,NEG,a=.1); g.R(6,by-4,27,by-1,NEG[2]); mancha(g,17,14+9,1,1,lambda a:1,MET,a=0); return g,by,(6,27,12)
    def canasto():                                              # verdulero de alambre de tres pisos
        g=Fa(44,96,3); by=90; suelo(g,8,36,by-1,4,115)
        for x in (9,34): [g.px(x,y,NEG[1]) for y in range(14,by)]
        [g.px(round(21.5+12.5*math.cos(math.radians(a))),round(14+10*math.sin(math.radians(a))),NEG[1]) for a in range(180,361,5)]
        for k,y in enumerate((32,56,80)): [mancha(g,14+q*7,y-5,4.4,4,lambda a:1,((ORO,HOJA,NAJ),(CR,ROB,CR),(RC,BUG,HOJA))[k][q],a=.14) for q in range(3)]; [g.R(8,y-q*3,35,y-q*3,NEG[0 if q==0 else 1]) for q in (0,2)]; [g.R(x,y-6,x,y,NEG[1]) for x in range(8,36,5)]
        return g,by,(8,35,10)
    P={'isla':isla(),'refri':refri(),'basurero':basurero(),'canasto':canasto(),'mesa':mesa(86,38,ROB,None,servida(1),23),'silla_este':silla_tapiz(GCAS,'este',ROB[2:]),'silla_oeste':silla_tapiz(GCAS,'oeste',ROB[2:]),'silla_norte':silla_tapiz(GCAS,'norte',ROB[2:]),'monstera':monstera(8,.8,HOJA,['f0a888','cc7050','a04c34','6c2c1c'])}
    for k,t in P.items(): S.pieza(k,t)
    for q in (('isla',120,274),('refri',XC-24,YM+30),('basurero',296,276),('canasto',524,YM+36),('mesa',430,276),('silla_este',404,270),('silla_oeste',516,270),('silla_norte',454,304),('monstera',14,H-24),('monstera',488,H-26)): S.pon(*q)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-46); S.sal=(0,0,0,0)
    S.punto('cocina',190,YM+18,'Huele a sofrito. Alguien dejó la tetera puesta y se fue a conversar.','Mirar',34); S.punto('isla',206,H-122,'La isla de la cocina. Aquí se arregla el mundo en cada desayuno.','Mirar',36); S.punto('refri',XC+4,YM+44,'Cada estante tiene nombre. El de abajo dice: de nadie, sírvase.','Mirar',24)
    S.escalera(W//2,H-24,'hostal_sabana','Salir al patio',(W//2,H-52),26,'puerta','cocina'); S.guarda(Q+'29_hostal_sabana_cocina.png')
def pieza_cachurero():
    W,H,YM=512,400,134; random.seed(271); S=Salon('hostal_cachurero_pieza','Hostal El Cachurero: pieza 1',W,H); f=Fa(W,H,271); ZO=YM-46
    tablones(f,8,W-9,YM,H-15,ROBL,16,7); muro_blanco(f,W,YM); [f.px(x,30+j,('ffffff','d8d0c0','b8ae9c')[j]) for x in range(8,W-8) for j in range(3)]
    for y in range(ZO,YM):                                      # zocalo alto de tablas de madera
        for x in range(8,W-8): n=(x-8)//13; e=(x-8)%13; f.px(x,y,ramp(ROB[1:],.24+.10*math.sin(n*2.3)+.07*math.sin(y*.16+n*3+1.4*math.sin(x*.4))+(.36 if e==0 else -.12 if e==1 else 0)+(.22 if y>YM-7 else 0)+r(.03)))
    [f.px(x,ZO-4+j,ramp(ROB,.04+.12*j+r(.03))) for x in range(8,W-8) for j in range(5)]; [f.mul(x,ZO+1+j,.66+.09*j) for x in range(8,W-8) for j in range(4)]
    # ventana con cortinas azules y visillo; se ve el patio
    f.G(98,30,172,86,BLA,.06,.14,.22)
    for y in range(34,83): [f.px(x,y,ramp(['fffef0','f0f8e4','a8d080','5c9444'],.05+.9*(y-34)/49+.22*math.sin(x*.5+y*.35)*math.sin(x*.21)+r(.05)) if not(40<y<45) else ramp(ROB,.2+r(.05))) for x in range(102,169)]
    f.R(134,34,136,83,'ffffff')
    for y in range(32,96): [f.px(134+q,y,ramp(['ffffff','f8f0f0','e4d4d8','bca8b0'],.10+.44*abs(math.sin(q*.7+y*.04))+(.18 if (q*3+y*5)%23==0 else 0)+r(.03))) for q in range(-13,14)]
    for s_ in (-1,1):
        bx=90 if s_<0 else 180
        for y in range(26,102): w=33+2.5*math.sin(y*.05); [f.px(bx+(i if s_<0 else -i),y,ramp(NAV,.20+.46*abs(math.sin(i*.42+.4*math.sin(y*.05)))**1.2+(.22 if y>98 else 0)+r(.03))) for i in range(int(w))]
    f.R(80,24,190,25,MET[3]); f.R(80,24,190,24,MET[1]); [mancha(f,x,24,3,3,lambda a:1,MET,a=.1) for x in (79,191)]
    tele(f,24,36,46,30,1); mancha(f,256,12,13,4,lambda a:1,['ffffff','fff8e4','f0dcb0'],a=.05,k=.2); [f.px(x,16,'c8b080') for x in range(246,267)]
    # espejo ovalado de marco oscuro: refleja la cortina y un cuadro
    for y in range(38,102):
        for x in range(440,496):
            u,v=(x-468)/27,(y-70)/31; d=math.hypot(u,v); 
            if d<=1: f.px(x,y,ramp(['fdfbf4','eef0ec','d0d8d8','a8b4b8'],.12+.26*(v+1)/2+(-.12 if 6<(x-440)*.8+(y-38)*.5-26<13 else 0)+r(.02)) if d<.80 else ramp(['8a5a44','54301f','32190f','190b06'],.18+.40*(u+v+1.4)/2.8+(-.20 if .86<d<.90 else .25 if d>.96 else 0)+r(.03)))
            if d<.78 and u>.18: w=(u-.18)*27; f.px(x,y,ramp(NAV,.3+.45*abs(math.sin(w*.6))+r(.04)))
            if d<.78 and -.42<u<-.02 and -.36<v<-.08: f.px(x,y,ramp(['f0b8a0','8c6ca0','40406c'],(v+.36)/.28))
    [f.mul(x,y,.80) for y in range(44,108) for x in range(444,502) if 1<math.hypot((x-468)/27,(y-70)/31) and math.hypot((x-472)/27,(y-75)/31)<1]
    oscuro(f,8,W-9,YM,10,.60); bordes(f,CR,0,16,ROB[2]); portal(f,W//2,['8fd0ee','55aede','2f86bf','206496','164868','0f3350']); S.fondo(f)
    def ropero_():                                              # closet angosto con la puerta de celosia abierta
        g=Fa(92,140,4); by=134; suelo(g,6,84,by-1,5,125); g.G(6,6,50,by,ROB[1:],.26,.2,.12); g.R(10,12,46,by-6,CAO[4])
        for y in range(13,by-6): [g.px(x,y,ramp(CAO,.42+.22*(x-11)/35+(.2 if y<24 else 0)+r(.04))) for x in range(11,46)]
        g.R(11,24,45,25,MET[2]); [(linea(g,18+q*8,26,14+q*8,34,MET[1]),linea(g,18+q*8,26,23+q*8,34,MET[1])) for q in range(3)]; vetas(g,11,82,45,86,ROB,5,.1); [cojin(g,28,76-q*7,15,4,(['d8c0e8','9c78b8','6c4c8c','402c58'],AZC,RJF)[q]) for q in range(3)]
        for y in range(4,by-1):                                 # hoja abierta con rombos
            for x in range(50,86):
                t=(x-50)/36; yt=4+t*8; yb=by-1+t*4-4
                if not yt<=y<=yb: continue
                b=x<55 or x>80 or y<yt+6 or y>yb-6 or abs(y-(yt+yb)/2)<3
                if b: g.px(x,y,ramp(ROB,.14+.20*t+.05*math.sin(y*.2)+r(.04)))
                else: q,z=(x+y)%9,(x-y)%9; g.px(x,y,ramp(ROB,.10+(.22 if z>1 else 0)+.15*t+r(.04)) if q<3 or z<3 else ['3a1c0e','4c2814'][(x+y)%2])
        g.R(6,6,50,8,ROB[0]); return g,by,(6,84,14)
    def mesita_pino():
        g=Fa(82,62,4); by=56; suelo(g,7,74,by-1,4,115)
        for x in (10,68): g.G(x,24,x+5,by-1,PINO,.2,.35,.2); [g.R(x-1,y,x+6,y+1,PINO[1]) for y in (32,44)]
        g.G(12,24,71,33,PINO,.3,.15,.3); g.R(36,28,44,29,PINO[4]); g.R(14,46,70,48,PINO[3]); vetas(g,5,8,77,21,PINO,7,.10); g.R(5,22,77,24,PINO[4]); g.R(5,8,77,8,'fff0c8'); [g.px(x,y,ramp(NAV,.2+.4*(y-11)/8+.2*math.sin(x*.8))) for x in range(48,66) for y in range(11,18)]; g.R(52,13,60,13,'ffffff'); return g,by,(6,75,14)
    def velador_():
        g=Fa(46,70,4); by=64; suelo(g,6,40,by-1,4,115); [g.G(x,34,x+4,by-1,CAO,.3,.3,.2) for x in (7,35)]; g.G(8,34,38,43,CAO,.22,.2,.3); mancha(g,23,38,2,1.6,lambda a:1,ORO,a=.1); g.R(9,54,38,57,CAO[1]); g.R(9,57,38,57,CAO[4]); vetas(g,4,28,41,32,CAO,5,.08); g.R(4,33,41,33,CAO[4])
        mancha(g,32,28,6,2.6,lambda a:1,MET,a=.16); tallo(g,32,27,27,12,MET[1:],3,2); mancha(g,24,11,7.5,6,lambda a:1+.05*math.cos(2*a),MET,a=.12); mancha(g,21,14,4,3.4,lambda a:1,['ffffff','fff4c0','f0d070'],a=.05); g.G(7,24,18,28,BLA,.05,.1,.2); g.G(12,22,17,25,NEG,.2,.2,.2); return g,by,(6,40,12)
    def cojines(f,cx,by): cojin(f,cx-16,50,12,9,['e4eefc','a8c0e0','6c8cb8','3c587c'],1); cojin(f,cx+34,48,11,9,['e4eefc','a8c0e0','6c8cb8','3c587c'],1); [(f.R(cx-26,48+q*5,cx-7,48+q*5,'ffffff'),f.R(cx+25,46+q*5,cx+43,46+q*5,'ffffff')) for q in (0,1)]
    P={'cama':cama_madera(136,142,TOP,TOP,CAO,6,None,26,(cojines,ropa(['f0a088','cc6448','9c4030','68261c'],-18,-50,22,14),ropa(NAV,40,-64,20,11,'c8d8f4'))),'ropero':ropero_(),'mesita':mesita_pino(),'velador':velador_(),'mochila':mochila(),'mochila2':mochila(9,['7c8460','4c5438','30361f','1c2012','0c0e06'],-1),'botas':pantuflas() if 0 else botas()}
    for k,t in P.items(): S.pieza(k,t)
    for q in (('cama',186,YM+136),('velador',142,YM+38),('ropero',342,YM+12) if 0 else ('ropero',346,YM+16),('mesita',420,YM+74) if 0 else ('mesita',424,YM+66),('mochila',24,YM+124),('mochila2',408,YM+206),('botas',368,YM+226)): S.pon(*q)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-46); S.sal=(0,0,0,0)
    S.punto('espejo',462,YM+92,'El espejo ovalado. Te ves bien, pero un poco apretado.','Mirar',26); S.punto('mochila',60,YM+140,'Una mochila enorme. Parece que alguien se trajo la casa completa.','Mirar',26); S.punto('cama',168,YM+90,'La cama es grande y blanda. La ropa encima viene incluida.','Mirar',30)
    S.escalera(W//2,H-24,'hostal_cachurero','Salir al patio',(W//2,H-52),26,'puerta','pieza'); S.guarda(Q+'27_hostal_cachurero_pieza.png')
def botas(seed=3):
    f=Fa(46,38,seed); by=32; suelo(f,6,40,by-1,4,120)
    for x,m in ((6,0),(23,1)): mancha(f,x+9,by-5,9,5,lambda a:1-.05*math.cos(2*a),CAO,a=.16); mancha(f,x+6,by-13,5.6,9,lambda a:1-.05*math.cos(4*a),CAO,a=.2); mancha(f,x+6,by-20,5,2.4,lambda a:1,NEG,a=.4); f.R(x+1,by-2,x+17,by-1,NEG[2]); [linea(f,x+8,by-17+q*4,x+12,by-16+q*4,'f4e8d0') for q in range(3)]
    return f,by,(6,40,8)
if __name__=='__main__':
    import sys; [globals()[k]() for k in (sys.argv[1:] or ['pieza_sabana','cocina_sabana','pieza_cachurero'])]
