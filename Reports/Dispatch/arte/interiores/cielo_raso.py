# Hostal Cielo Raso: patio de la piscina (araucaria, cactus en maceteros, ventanales de arco) y segundo piso de madera con el living de los pufs.
# Dibujado desde cero mirando las tres fotos del lugar. De las piezas no hay foto: siguen la misma madera del living.
import hotel_siesta as hs
from hotel_siesta import *
from barrio import baul,taca,GRE
MI=['ffd488','f6b04e','dc8a2c','b0641a','7c4210','4a2408']; MIO=['f0a050','cc7830','a4561c','7a3c10','502408','2c1204']; hs.RJ=MI; hs.balaustre.__defaults__=(28,MI,9)
HOR=['dcd8e0','bcb8c6','9c98aa','7e7a90','5e5a70','3e3a4e']; PIN3=['c8e87a','88bc48','4c9038','2a6a34','184a2c','0c2e20']; OSC=['5a7a6a','345448','20383a','142628','0a1618']; CAC=['d8f09a','98cc5c','5ca044','347a38','1e5230','123420']
LAM=['a87858','8a5a40','6e4430','523022','361e14']; GRI=['a8a0a8','847c86','645c68','48424e','302c36']; VIS=['ffffff','f6f6fc','e2e4f0','bcc0d4']; CAF=['c09480','98695a','785044','583a32','3a2420']; CRM=['fffaea','f4e8cc','dccaa4','b8a27c','8a7654']
Q='Reports/QA_Capturas/interiores/'
sq=lambda n:(lambda a:(abs(math.cos(a))**n+abs(math.sin(a))**n)**(-1/n))        # cojin mullido: ni circulo ni rectangulo
def tablas(f,x0,x1,y0,y1,ks=MI,paso=13,a=.16):                  # forro de tabla machihembrada de pie, con nudos y brillo de barniz
    for x in range(x0,x1+1):
        n,e=(x-x0)//paso,(x-x0)%paso; random.seed(n*77+x0); k=random.uniform(-.06,.08); ph=random.uniform(0,40)
        for y in range(y0,y1+1): f.px(x,y,ramp(ks,a+k+.05*math.sin((y+ph)/11+e*.5)+.03*math.sin(y/3.7+e*1.9+n)+(.34 if e==paso-1 else -.10 if e==0 else 0)+.10*(y-y0)/(y1-y0+1)+r(.03)))
    random.seed(x0*3+y0)
    for _ in range((x1-x0)*(y1-y0)//1500): x,y=random.randint(x0+3,x1-3),random.randint(y0+4,y1-4); mancha(f,x,y,1.8,2.6,lambda q:1,ks[2:],a=.3)
def arcon(f,x0,x1,y0,y1,ks=MI,noche=.0):                         # ventanal de arco: cuadricula de madera, reflejo del arbol y cortina blanca adentro
    cx=(x0+x1)/2; rx=(x1-x0)/2; ry=rx*.72; yc=y0+ry
    D_=lambda X,Y,m=0: x0-m<=X<=x1+m and Y<=y1+m*.6 and (Y>=yc or ((X-cx)/(rx+m))**2+((Y-yc)/(ry+m))**2<=1)
    for Y in range(y0-11,y1+9):
        for X in range(x0-11,x1+12):
            if D_(X,Y):
                v=(Y-y0)/(y1-y0); s=min(X-x0,x1-X); w=math.sin(X*.11+Y*.05)+math.sin(X*.05-Y*.13+2)
                k=ramp(VIS,.10+.45*abs(math.sin(s*.75))+.2*v+r(.03)) if s<13+2.5*math.sin(Y*.06) else ramp(['8ab0b0','4c6c60','6a4a24','3c2612','1e1410'],.30+.30*v+.16*w+(.0 if Y<yc else .08)+r(.05))
                gx=abs((X-cx+9.5)%19-9.5)<1.1; gy=abs((Y-y1)%21)<2
                if gx or gy: k=ramp(ks,.10+(.16 if (gx and (X-cx+9.5)%19>9.5) or (gy and (Y-y1)%21==1) else 0)+r(.03))
                elif (X+Y)%57<7 and s>13: k=mez(k,(255,240,210),.28)
                f.px(X,Y,k)
            elif D_(X,Y,10): f.px(X,Y,ramp(ks,.08+(.30 if not D_(X,Y,8) else 0)+(.20 if X>cx else 0)+(-.06 if D_(X,Y,3) else .05)+.04*math.sin(math.atan2(Y-yc,X-cx)*22)+r(.03)))
    for Y in range(y0,y1+1):
        for X in range(x0,x1+1): D_(X,Y) and not D_(X-3,Y-4) and f.mul(X,Y,.68)
    [f.px(X,y1+5+j,ramp(ks,.02+.16*j+r(.02))) for X in range(x0-13,x1+14) for j in range(5)]; [f.mul(X,y1+10+j,.66+.1*j) for X in range(x0-12,x1+16) for j in range(3)]
def puerta_arco(f,x0,x1,y0,y1,ks=ORO,marco=MIO):               # puerta de tablones amarillos con bisagras de fierro
    cx=(x0+x1)/2; rx=(x1-x0)/2; ry=rx*.8; yc=y0+ry; D_=lambda X,Y,m=0: x0-m<=X<=x1+m and Y<=y1 and (Y>=yc or ((X-cx)/(rx+m))**2+((Y-yc)/(ry+m))**2<=1)
    PA=['ffdf98','eeb858','cc8c34','98601e','603810']
    for Y in range(y0-7,y1+1):
        for X in range(x0-7,x1+8):
            if D_(X,Y): u=(X-x0)%8; f.px(X,Y,ramp(PA,.14+.16*(X-x0)/(x1-x0)+(.45 if u==7 else -.08 if u==0 else 0)+.05*math.sin(Y*.16+(X-x0)//8*2)+(.3 if not D_(X-2,Y-3) else 0)+r(.04)))
            elif D_(X,Y,6): f.px(X,Y,ramp(marco,.10+(.25 if X>cx else 0)+(.25 if not D_(X,Y,5) else 0)+r(.03)))
    for Y in (round(yc)+6,y1-18):
        for X in range(x0+1,x0+round((x1-x0)*.72)): h=2.4*(1-(X-x0)/(x1-x0)); [f.px(X,round(Y+e),FIE[1 if e<0 else 2]) for e in range(-3,4) if abs(e)<=h]
        [f.px(x0+3+q*7,Y,FIE[0]) for q in range(3)]
    mancha(f,x1-5,(yc+y1)/2+4,2,2.4,lambda a:1,FIE)
def ventanuco(f,x0,x1,y0,y1,ks=MI):                             # ventana de cuadros del segundo piso con dintel ondulado y visillos
    for Y in range(y0-6,y1+6):
        for X in range(x0-6,x1+7):
            u=(X-x0)/(x1-x0); top=y0+3.5*abs(math.sin(u*math.pi*2)); den_=x0<=X<=x1 and top<=Y<=y1
            if den_:
                s=min(X-x0,x1-X); v=(Y-y0)/(y1-y0); k=ramp(VIS,.10+.4*abs(math.sin(s*.8))+r(.03)) if s<(x1-x0)*.22 else ramp(['cfe6ee','7c9ca4','4a6468','2a3c42'],.25+.5*v+.14*math.sin(X*.2+Y*.1)+r(.04))
                if abs(X-(x0+x1)/2)<1.6 or abs((X-x0)%((x1-x0)//4))<1 or abs((Y-y1)%13)<1: k=ramp(ks,.22+r(.04))
                f.px(X,Y,k); (X-x0<2 or Y-top<3) and f.mul(X,Y,.7)
            else: f.px(X,Y,ramp(ks,.05+(.22 if X>x1 or Y>y1 else 0)+(.22 if X in(x0-6,x1+6) or Y==y0-6 else 0)+r(.03)))
    [f.mul(X,y1+6+j,.7+.1*j) for X in range(x0-4,x1+9) for j in range(3)]
def farol_arte(f,x,y):                                          # farol de fierro con cuatro vidrios
    [f.px(x+q,y-8-round(3*math.sin(q/11*math.pi)),FIE[1]) for q in range(12)]; f.R(x,y-12,x+1,y+4,FIE[2]); f.R(x+11,y-8,x+11,y-4,FIE[1])
    for j in range(5): f.R(x+11-j-1,y-4+j,x+11+j+1,y-4+j,FIE[1 if j<2 else 2])
    for Y in range(y+1,y+14): w=5.4-(Y-y)*.16; [f.px(round(x+11+e),Y,FIE[2] if abs(e)>w-1 or abs(e)<.6 else ramp(['fff8d8','ffd880','e89a3a'],.1+.1*abs(e)+.03*(Y-y))) for e in range(-6,7) if abs(e)<=w]
    f.R(x+8,y+14,x+14,y+15,FIE[2]); f.px(x+11,y+16,FIE[1]); f.px(x+11,y+17,FIE[1])
def araucaria(alto=300,W=236,seed=5):                           # pino de pisos: ramas que caen y suben en la punta, con agujas
    f=Fa(W,alto+14,seed); cx,by=W//2,alto+6; suelo(f,cx-34,cx+34,by-1,8,130)
    for y in range(16,by): w=1.4+4.6*(y-16)/(by-16); [f.px(round(cx+e+2*math.sin(y/60)),y,ramp(['d8b48c','a88460','7c5c40','54402e','342a20'],.18+.34*(e+w)/w*.7+(.22 if y%9==0 else 0)+r(.07))) for e in range(-8,9) if abs(e)<=w]
    B=[]
    for n in range(9):
        y0=24+n*(alto-110)/8; L=16+n*11.2
        for q in range(11): a=math.radians(q*360/11+n*17); B.append((y0+math.sin(a)*L*.20,y0,a,L*random.uniform(.88,1.06),n))
    for _,y0,a,L,n in sorted(B,key=lambda b:(b[4]*-1,math.sin(b[2]))):
        ca,sa=math.cos(a),math.sin(a); z=max(0,min(2,round(1-ca*.7-sa*.5)))
        for q in range(int(L*1.5)):
            t=q/(L*1.5); x=cx+ca*L*t; y=y0+sa*L*.22*t+L*.52*t*(1-.55*t)+4; f.px(round(x),round(y),PIN3[3]); 
            if q%2==0:
                for s in (-1,1):
                    l=(9.5*math.sin(math.pi*min(1,t*.80+.16))+2.5)*(1 if n>1 else .7); b=(-math.pi/2 if s<0 else math.pi/2)+(.55 if ca>0 else -.55)*(-s if s<0 else -1)*1.0+random.uniform(-.25,.25)
                    [f.px(round(x+math.cos(b)*j),round(y+math.sin(b)*j*.72+.02*j*j),ramp(PIN3[z:],.20+(.24 if s>0 else 0)-.035*j+r(.10))) for j in range(1,int(l))]
    for q in range(9): x=cx+random.uniform(-3,3); hoja(f,x,18+q,math.radians(-90+random.uniform(-70,70)),9,1.4,PIN3)
    return f,by,(cx-12,cx+12,10)
def maceton(seed=4,planta=1,ks=GRE):                            # macetero grande de greda con mata oscura
    f=Fa(70,86,seed); cx,by=35,79; suelo(f,14,58,by-1,6,130)
    if planta:
        for q in range(300):
            a=random.uniform(0,6.28); d=random.uniform(0,1)**.6; x,y=cx+math.cos(a)*24*d,34+math.sin(a)*22*d; k=max(0,min(1,round(.5+(x-cx)/40+(y-34)/30))); hoja(f,x,y,random.uniform(-2.8,-.3),random.uniform(6,9),1.9,(CAC if planta==2 else OSC)[k:],0,2)
        if planta==2: [mancha(f,cx+random.gauss(0,11),32+random.gauss(0,9),2.6,2.4,lambda a:.85+.2*math.sin(a*5),random.choice((BUG,ROJ,ORO)),a=.2) for _ in range(15)]
    for y in range(by-30,by):
        t=(y-by+30)/30; q=21*(math.cos((t-.18)*1.15))**.8 if t>.18 else 23; [f.px(round(cx+e),y,ramp(ks,.10+.36*(e+q)/(2*q)+.10*t+(.32 if .16<t<.22 else -.05 if t<.05 else 0)+(.12 if .5<t<.55 else 0)+.03*math.sin(e*.5+y)+r(.035))) for e in range(-25,26) if abs(e)<=q]
    return f,by,(16,54,16)
def cactus_alto(seed=3,n=2,alto=120):                           # cactus columnar con costillas y espinas, en macetero de piedra
    f=Fa(66,alto+42,seed); cx,by=33,alto+34; suelo(f,12,54,by-1,6,130)
    for q in range(n):
        x0=cx+(q-(n-1)/2)*15; h=alto*(1-.30*q)
        for j in range(int(h)):
            t=j/h; w=5.6*min(1,((h-j)/7)**.5)*(.86+.14*math.sin(t*9+q)); x=x0+(5+q*3)*math.sin(t*2.1+q*1.6)*(1 if q%2==0 else -1)*t
            for e in range(-7,8):
                if abs(e)<=w: f.px(round(x+e),by-24-j,ramp(CAC,.14+.42*(e+w)/(2*w)+(.24 if (e+20)%4==0 else 0)+r(.03)) if (j*5+e*3)%23 else 'fff6d0')
    for y in range(by-28,by):
        q=19-(y-by+28)*.20
        for e in range(-20,21): abs(e)<=q and f.px(cx+e,y,ramp(PIED,.16+.30*(e+q)/(2*q)+(.32 if (y-by+28)%9==8 or (e+((y-by+28)//9)*5)%12==0 else 0)+.10*math.sin(e*.6+y*.9)+r(.05)))
    f.R(cx-20,by-30,cx+20,by-28,PIED[0]); f.R(cx-20,by-27,cx+20,by-27,PIED[4]); return f,by,(14,52,14)
def nopal(seed=6):
    f=Fa(70,88,seed); cx,by=35,81; suelo(f,14,56,by-1,6,130); P_=[(cx,46,11,15,0),(cx-14,30,9,12,-.5),(cx+13,26,9,13,.45),(cx+2,17,8,11,.1),(cx-22,44,7,9,-.9),(cx+23,42,7,9,.9)]
    for x,y,a,b,g in P_:
        for Y in range(int(y-b)-3,int(y+b)+4):
            for X in range(int(x-b)-4,int(x+b)+5):
                u=(X-x)*math.cos(g)+(Y-y)*math.sin(g); v=-(X-x)*math.sin(g)+(Y-y)*math.cos(g); d=(u/(a*(1-.12*v/b)))**2+(v/b)**2
                if d<=1: f.px(X,Y,'fff6d0' if round(u)%5==0 and round(v)%5==0 else ramp(CAC,.20+.16*(u/a)+.16*(v/b)+(.28 if d>.84 else 0)+r(.03)))
        [f.R(round(x+math.sin(g)*b)+q*4-3,round(y-math.cos(g)*b)-2,round(x+math.sin(g)*b)+q*4-2,round(y-math.cos(g)*b),ROJ[q%2+0]) for q in range(2)]
    g=maceton(3,0)[0]
    for Y in range(by-32,by):
        for X in range(70):
            if g.P[X,Y-by+79][3]>200: f.P[X,Y]=g.P[X,Y-by+79]
    return f,by,(16,54,16)
def jardinera(w=74,seed=5):                                     # jardinera de laja con flores rojas
    f=Fa(w+8,52,seed); by=46; suelo(f,5,w+2,by-1,5,120)
    for q in range(w*3): x,y=random.uniform(6,w+2),random.gauss(20,5); hoja(f,x,y,random.uniform(-2.7,-.4),random.uniform(6,10),1.8,HOJA[random.randint(1,2):],0,2)
    [mancha(f,random.uniform(8,w),random.gauss(16,4),2.6,2.3,lambda a:.85+.2*math.sin(a*5),(ROJ,ROJ,ORO)[q%3],a=.2) for q in range(w//4)]
    for y in range(25,by):
        for x in range(4,w+4): m=((x+(y-25)//7*9)%17); f.px(x,y,ramp(PIED,.18+.16*(x-4)/w+.012*(y-25)+(.36 if m==0 or (y-25)%7==6 else 0)+.12*math.sin(((x+(y-25)//7*9)//17)*3.3+(y-25)//7)+r(.05)))
    f.R(3,24,w+4,25,PIED[0]); return f,by,(4,w+3,14)
def gato(seed=2):                                               # el gato blanco con manchas del patio
    f=Fa(34,32,seed); by=27; suelo(f,6,28,by-1,3,110); G=['ffffff','f4eee8','d8ccc4','a89a94']; N=['f0b070','d08040','a05c28']
    for t in range(40): u=t/39; mancha(f,25+4*math.sin(u*2.6),24-8*u*math.sin(u*1.5)-u*3,2,2,lambda a:1,N,a=.2)
    mancha(f,17,20,8.5,7.6,lambda a:.95+.05*math.cos(a*2),G,a=.22,k=.4); mancha(f,20,16,4,3,lambda a:.9+.15*math.sin(a*3),N,a=.3,filo=2); mancha(f,12,11,6,5.4,lambda a:.97+.04*math.cos(a*3),G,a=.18,k=.4)
    for x,s in ((8,-1),(16,1)): [f.px(round(x+s*(j*.3)+e),7-j,N[1] if s>0 else G[1]) for j in range(5) for e in range(-2,3) if abs(e)<=2-j*.5]
    [f.px(x,11,'2a2a30') for x in (10,14)]; [f.px(x,10,'3a6a4a') for x in (10,14)]; f.px(12,13,'e87a8a'); [f.R(x,by-3,x+3,by-1,G[0]) for x in (11,17)]; return f,by,(8,26,6)
def bici(seed=3):                                               # bicicleta apoyada
    f=Fa(84,58,seed); by=52; suelo(f,8,76,by-1,3,110); RO=['ff9a70','d8502c','982a18']
    for cx in (20,62):
        for a in range(0,360,2): t=math.radians(a); [f.px(round(cx+q*math.cos(t)),round(37+q*math.sin(t)),NEG[1+(q<14)]) for q in (14,14.8)]
        for a in range(0,360,30): t=math.radians(a); linea(f,cx,37,round(cx+13*math.cos(t)),round(37+13*math.sin(t)),'b8c0c8',1)
        mancha(f,cx,37,2,2,lambda a:1,MET)
    for a,b,c_,d in ((20,37,32,18),(32,18,40,37),(40,37,20,37),(32,18,56,16),(40,37,56,16),(56,16,62,37)): tallo(f,a,b,c_,d,RO,0,3)
    tallo(f,32,18,30,11,MET,0,2); mancha(f,29,10,6,2.4,lambda a:1-.2*math.cos(a),NOG); tallo(f,56,16,55,8,MET,0,2); tallo(f,50,6,60,9,NEG,0,2); mancha(f,40,37,3,3,lambda a:1,MET); return f,by,(8,74,6)
def patio():
    W,H=832,672; S=Salon('hostal_cieloraso_patio','Hostal Cielo Raso: la piscina',W,H); f=Fa(W,H,31); YM=300
    vista(f,46,250); [hoja(f,random.uniform(0,W),random.gauss(66,5),random.uniform(-2.6,-.5),12,3,HOJA[random.randint(1,2):],0,2) for _ in range(520)]
    for y in range(66,200):                                     # cerco vivo tupido detras de la casa
        for x in (*range(8,100),*range(W-9,W)): f.px(x,y,HOJA[4])
    for q in range(900): x,y=random.uniform(4,100),random.uniform(70,204); hoja(f,x,y,random.uniform(-2.6,-.5),random.uniform(9,14),3,HOJA[max(0,min(2,round((y-70)/70+random.uniform(-.4,.8)))):],0,3)
    for q in range(46): x,y=random.gauss(50,22),random.uniform(96,190); mancha(f,x,y,2.6,2.3,lambda a:.8+.3*abs(math.sin(a*2)),BUG,a=.2)
    # casa de madera de dos pisos
    zinc(f,96,W-9,58,84,MIO); f.R(92,82,W-9,88,MI[1]); f.R(92,82,W-9,82,MI[0]); f.R(92,89,W-9,90,MIO[4]); tablas(f,100,W-9,91,178); oscuro(f,100,W-9,91,13,.55)
    for x in (100,268,436,604,772): f.G(x,91,x+8,178,MI,.05,.5,.05); f.R(x+8,91,x+8,178,MIO[3])
    for a,b in ((126,176),(196,246),(296,346),(464,514),(534,584),(716,762)): ventanuco(f,a,b,108,156)
    puerta_arco(f,376,408,104,176,MI); puerta_arco(f,646,680,104,176,MI)
    vetas(f,92,176,W-9,196,MIO,7,.16,1,.3,72); f.R(92,176,W-9,176,MI[0]); [f.px(x,197+j,ramp(MIO,.5+.2*j)) for x in range(92,W-8) for j in range(3)]     # piso de la galeria, visto por debajo
    tablas(f,8,W-9,200,YM-13,MI,15,.12); oscuro(f,8,W-9,200,18,.50)
    for x in range(8,W-8): [f.px(x,YM-13+j,ramp(PIED,.16+.035*j+(.3 if (x+(j//7)*9)%19==0 or j==6 else 0)+r(.05))) for j in range(13)]; f.px(x,YM-13,PIED[0])
    puerta_arco(f,52,90,222,YM); arcon(f,140,244,214,280); arcon(f,304,408,214,280); arcon(f,468,572,214,280); arcon(f,632,724,214,280)
    for x in (112,270,434,598,752): f.G(x,200,x+9,YM-13,MI,.02,.5,.08); f.R(x+9,200,x+9,YM-13,MIO[3])
    for x in (104,600): farol_arte(f,x+2,232)
    for cx in (438,):                                           # placa ovalada pintada a mano
        cy=252; [f.px(X,Y,(ORO[2] if d>.84 else ramp(['fff6c8','f8dc80','e0b048'],.3*d+r(.05)))) for X in range(cx-14,cx+15) for Y in range(cy-20,cy+21) for d in [((X-cx)/13)**2+((Y-cy)/19)**2] if d<=1]
        for a in range(0,360,45): t=math.radians(a); hoja(f,cx+3*math.cos(t),cy+5*math.sin(t),t,8,1.8,HOJA[1:]); mancha(f,cx+6*math.cos(t),cy+10*math.sin(t),2.6,2.6,lambda q:.8+.25*math.sin(q*5),ROJ if a%90 else ORO,a=.2)
        mancha(f,cx,cy,4,4,lambda q:.85+.2*math.sin(q*6),ROJ)
    f.G(778,222,802,250,VIS,.05,.2,.2); [f.R(781,226+q*4,781+(18 if q%3 else 12),226+q*4,'5a6a8a') for q in range(6)]
    # suelo de hormigon afinado, con manchas de agua y juntas gastadas
    for y in range(YM,H-14):
        for x in range(8,W-8): f.px(x,y,ramp(HOR,.12+.06*math.sin(x*.021+y*.017)+.05*math.sin(x*.063-y*.04+1.5)+.04*math.sin(x*.17+y*.23)+(.20 if (x+round(2*math.sin(y*.09)))%206==0 or (y-YM+round(2*math.sin(x*.05)))%118==117 else 0)+(.18 if (x*7919+y*104729)%977==0 else 0)+r(.05)))
    oscuro(f,8,W-9,YM,16,.50)
    # piscina de contorno libre
    PX=lambda a:1+.13*math.sin(a*2+.7)+.09*math.sin(a*3+2.2)+.05*math.cos(a*5)
    cx,cy,rx,ry=424,476,186,92; den_=lambda X,Y,m=0:math.hypot((X-cx)/(rx+m),(Y-cy)/(ry+m))<=PX(math.atan2((Y-cy)/ry,(X-cx)/rx))
    for Y in range(cy-ry-46,cy+ry+48):
        for X in range(cx-rx-60,cx+rx+66):
            if not(8<=X<W-8 and YM<Y<H-14): continue
            if den_(X,Y):
                p=den_(X,Y-11); w=math.sin(X/8+2*math.sin(Y/9))+math.sin(Y/4+X/15+1.5*math.sin(X/21)); hond=min(1,((X-cx+rx)/(2*rx)))
                if p: 
                    t=.18+.34*hond+(-.24 if w>1.45 else -.10 if w>1.05 else .05 if w<-1.3 else 0); k=ramp(AG,t+r(.02))
                    if Y<cy+10 and 340<X<560: k=mez(k,(246,170,80),.22*max(0,math.sin(X*.16+3*math.sin(Y*.35)))*(1-(Y-cy+ry)/(ry+10)))        # reflejo de la casa de madera
                    f.px(X,Y,k); (not den_(X,Y-14)) and f.px(X,Y,AG[0] if (X//3)%3 else AG[1])
                else: f.px(X,Y,ramp(['c8f4f8','6ac8dc','3090b0'],.15+.4*((X//11+Y//6)%2)*.5+r(.05)))
            elif den_(X,Y,15): e=not den_(X,Y,13); f.px(X,Y,ramp(HOR,.0+(.34 if e else 0)+.09*math.sin(math.atan2(Y-cy,X-cx)*40)+.05*math.sin(X*.4+Y*.3)+r(.04)))
            elif den_(X-3,Y-5,15): f.mul(X,Y,.70)
    for q in range(26): x,y=random.randint(250,650),random.randint(385,600); mancha(f,x,y,random.uniform(3,8),random.uniform(1.4,3),lambda a:.8+.25*math.sin(a*3+x),HOR[2:],a=.1) if not den_(x,y,24) else None
    for q in range(420):                                         # sombra moteada de la araucaria
        x,y=random.gauss(124,58),random.gauss(560,26); a=random.uniform(4,10); [f.mul(X,Y,.90) for X in range(int(x-a),int(x+a)) for Y in range(int(y-a*.35),int(y+a*.35)+1) if 8<X<W-9 and YM<Y<H-15 and not den_(X,Y,14)]
    for y in range(H-14,H): [f.px(x,y,ramp(MIO,.08+.05*(y-H+14)+r(.03))) for x in range(W)]
    bordes(f,MIO,196,14,MI[1]); S.fondo(f)
    # baranda de fierro de la galeria, sobre la fachada
    for x in range(100,W-9): [f.px(x,146+j,FIE[1+j]) for j in range(2)]; f.px(x,174,FIE[2]); (x%9==4) and (f.R(x,148,x,175,FIE[1]),f.px(x+1,158,FIE[1]),f.px(x-1,158,FIE[1]),f.px(x,162,FIE[0]))
    BLN=['ffffff','eef0f4','cfd4dc','9aa2ae','6c7480']
    for n,t in (('araucaria',araucaria()),('maceton',maceton()),('maceton_flor',maceton(7,2)),('cactus_alto',cactus_alto()),('cactus_alto2',cactus_alto(8,1,96)),('nopal',nopal()),('jardinera',jardinera()),('gato',gato()),('bici',bici()),('reposera',reposera2()),('mesita',hs.mesita()),('monstera_blanca',monstera(8,.8,HOJA,BLN)),('cinta_maceta',cinta(9,1.0 and GRE))): S.pieza(n,t)
    g,by,q=hs.escala(); S.pieza('escala',(g,by,q)); S.pon('escala',508,484)
    S.pon('araucaria',8,574); S.pon('bici',160,326); S.pon('cactus_alto',246,346); S.pon('nopal',398,344); S.pon('jardinera',306,334); S.pon('cactus_alto2',560,346); S.pon('maceton_flor',98,340); S.pon('jardinera',476,336)
    S.pon('maceton',214,634); S.pon('maceton',634,628); S.pon('monstera_blanca',10,430); S.pon('reposera',690,602); S.pon('reposera',736,606); S.pon('mesita',772,630); S.pon('gato',368,356) if 0 else S.pon('gato',462,364); S.pon('cinta_maceta',300,640); S.pon('cinta_maceta',540,642)
    S.muro(0,0,W,YM+6); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-16,W,H)
    for y in range(cy-ry-30,cy+ry+34,8):                        # contorno caminable de la piscina, por franjas
        xs=[X for X in range(cx-rx-60,cx+rx+66) if den_(X,y,10)]; xs and S.muro(min(xs),y,max(xs),y+8)
    S.ent=(71,YM+30); S.sal=(0,0,0,0)
    S.punto('gato',480,372,'Miau. (Traducción: esta es mi piscina, tú solo la limpias.)','Mirar',26); S.punto('piscina',250,470,'La piscina del patio. El agua viene de la cordillera: refresca hasta las ideas.','Mirar',40); S.punto('araucaria',126,590,'Una araucaria inmensa. Dicen que creció más rápido que las deudas del dueño.','Mirar',34); S.punto('placa',438,350-8,'«Bienvenidos», pintado a mano con flores.','Mirar') if 0 else None
    S.escalera(71,YM+16,'hostal_cieloraso','Entrar al living',(71,YM+34),26,'living','patio'); ex=508+(q[0]+q[1])//2
    S.escalera(ex,494,'hostal_cieloraso_p2','Subir a las piezas',(ex,512),30,'escala'); S.guarda(Q+'31_hostal_cieloraso_patio.png')
# ================================================================== SEGUNDO PISO
def sillon3(ks=CAF,w=150,seed=5):                               # sofa de tres cuerpos con cojines gordos
    f=Fa(w+12,72,seed); by=66; suelo(f,8,w+4,by-1,6,130); x0,x1=6,w+5; n=3; q=(w-26)/n
    for i in range(n): mancha(f,x0+13+q*(i+.5),22,q*.54,17,sq(4),ks,a=.20,k=.30); [f.mul(round(x0+13+q*(i+.5)+a*1.0),round(14+abs(a)*.5+b),.90) for a in range(-12,13) for b in (0,)]
    for i in range(n): mancha(f,x0+13+q*(i+.5),42,q*.53,10,sq(5),ks,a=.10,k=.30)
    for y in range(48,by-4): [f.px(x,y,ramp(ks,.50+.12*(x-x0)/w+.02*(y-48)+.05*math.sin(x*.12)+r(.03))) for x in range(x0+6,x1-5)]
    for cx in (x0+8,x1-8): mancha(f,cx,38,9.5,22,sq(4.5),ks,a=.16,k=.32)
    cojin(f,x0+27,34,9,8,ks[1:]); cojin(f,x1-27,34,9,8,ks[:4]); [f.R(x,by-4,x+4,by-1,NOG[5]) for x in (x0+8,x1-13)]; return f,by,(x0,x1,22)
def puf(seed=3):                                                # puf redondo con dibujo de laberinto en blanco y negro
    f=Fa(50,46,seed); cx,by=25,40; suelo(f,8,42,by-1,5,120); [f.R(x,by-7,x+3,by-1,NOG[5]) for x in (11,35)]
    for Y in range(3,37):
        for X in range(4,47):
            u,v=(X-cx)/20,(Y-19)/15.5; d=abs(u)**2.4+abs(v)**2.6
            if d<=1:
                a,b=round(X+(u**3)*-4),round(Y+(v**3)*-3); m=((a+b)//4)%2 if ((a-b)//11)%2 else ((a-b)//4)%2; k=ramp(['ffffff','f0eae0','c8beb2'] if m else ['4a4248','2a2428','141014'],.10+.45*max(0,u*.5+v*.6)+.22*(d>.8)+r(.04)); f.px(X,Y,k)
    return f,by,(9,41,16)
def mesa_vidrio(seed=4):                                        # mesa ratona de vidrio con patas de madera
    f=Fa(76,54,seed); cx,by=38,48; suelo(f,18,58,by-1,5,100)
    for a,b in ((18,-4),(56,4),(38,0)): tallo(f,cx+(a-38)*.5,20,a+b*.5,by-1,PINO,0,4)
    for Y in range(6,34):
        for X in range(2,75):
            d=((X-cx)/34)**2+((Y-19)/12)**2; e=((X-cx)/34)**2+((Y-22)/12)**2
            if d<=1:
                p=f.P[X,Y]; k=(200,226,232) if (X+Y*2)%37<8 else (150,186,196); f.P[X,Y]=mez(p,k,.42)[:3]+(255,) if p[3]>200 else k+(150,); d>.88 and f.px(X,Y,ramp(['ffffff','cfeaf0','8ab4c0'],.2+.5*(X-4)/68))
            elif e<=1: f.px(X,Y,'5a8c98')
    mancha(f,30,17,5,4,lambda a:1,BLA,a=.1); mancha(f,30,15,3.4,1.8,lambda a:1,['8a5a34','6a4020'],a=.1); f.G(42,15,56,20,CELS,.1,.3,.2); f.R(42,15,56,15,'ffffff'); return f,by,(20,56,12)
def butaca(seed=5):                                             # butaca crema con brazos curvos de madera
    f=Fa(76,74,seed); by=68; suelo(f,10,66,by-1,6,125)
    mancha(f,38,22,24,19,sq(3.6),CRM,a=.16,k=.30); [f.mul(38+a,18+b*8+round(a*a*.006),.88) for a in range(-20,21) for b in (0,1)]; mancha(f,38,45,24,10,sq(4),CRM,a=.08,k=.32); [f.mul(x,55,.75) for x in range(18,59)]
    for y in range(54,60): [f.px(x,y,ramp(MIO,.20+.1*(y-54)+r(.03))) for x in range(14,63)]
    for s,x in ((-1,12),(1,64)):
        tallo(f,x-1,34,x-2+s,by-1,MIO,0,4)
        for t in range(32): u=t/31; X=x-3+s*2*math.sin(u*3); Y=28+7*math.sin(u*2.2)+u*4; mancha(f,X+2,Y+u*6,4,2.6,lambda a:1,MIO,a=.2)
    cojin(f,50,30,9,8,NAJ); return f,by,(12,64,18)
def ventanal(f,x0,x1,y0,y1,puerta=0,cort=(1,1)):               # ventana alta de cuadros con visillo y cortina gris; o puerta al balcon
    w=x1-x0; cx=(x0+x1)//2
    for Y in range(y0-7,y1+7):
        for X in range(x0-7,x1+8):
            u=(X-x0)/w*2%1; top=y0+4*abs(math.sin(u*math.pi)) if not puerta else y0
            if x0<=X<=x1 and top<=Y<=y1:
                v=(Y-y0)/(y1-y0); lej=math.sin(X*.13)+math.sin(X*.31+1); 
                k=ramp(['d4ecfc','f6fbff'],v*3) if v<.20+.03*lej else ramp(PIN3,.22+.22*math.sin(X*.21+Y*.4)*math.sin(X*.07+Y*.11)+r(.16)) if v<.50+.04*lej else ramp(MI,.2+.12*((X//7)%2)+r(.05)) if v<.72 else ramp(HOR,.12+r(.05))
                if .72<v and 0: pass
                if v>.60 and not puerta or v>.52 and puerta: 
                    if (X-x0)%6==2 or Y==round(y0+(y1-y0)*(.52 if puerta else .60))+1: k=c(FIE[2])                     # baranda del balcon por fuera
                b=(abs(X-cx)<2.2 or abs((X-x0)%(w//4))<1 and not puerta or abs((Y-y1)%21)<1.2 and not puerta or (Y-top)<2)
                if b: k=ramp(MI,.20+(.22 if X>cx else 0)+r(.04)) if not puerta else k
                elif (X+Y)%41<6: k=mez(k,(255,255,255),.30)
                f.px(X,Y,k)
            else: f.px(X,Y,ramp(MI,.02+(.26 if X>x1 else 0)+(.20 if Y>y1 else 0)+(.24 if X in(x0-7,x1+7) or Y==y0-7 else 0)+r(.03)))
    if puerta:                                                  # hoja abierta de canto con manilla
        for Y in range(y0,y1+7): [f.px(x1-9+i,Y,ramp(MI,.10+.07*i+(.3 if (Y-y0)%30==0 else 0)+r(.03))) for i in range(10)]
        mancha(f,x1-7,(y0+y1)//2+10,2.4,2.4,lambda a:1,ORO)
    [f.mul(X,y1+7+j,.7+.1*j) for X in range(x0-6,x1+10) for j in range(3)]
def cortinas(f,x0,x1,yb,lados=(1,1)):                           # cortina gris de lino con visillo blanco, colgando de una barra cafe
    f.R(x0-26,24,x1+26,27,MIO[3]); f.R(x0-26,24,x1+26,24,MIO[1])
    for s in (-1,1):
        if not lados[0 if s<0 else 1]: continue
        for Y in range(28,yb+1):
            t=(Y-28)/(yb-28); v=11+3*math.sin(t*2.5); g=17+2*math.sin(t*3+s)
            for i in range(int(g+v)):
                X=x0-22+i if s<0 else x1+22-i
                if i<g: f.px(X,Y,ramp(GRI,.12+.52*abs(math.sin(i*.62+.3*math.sin(t*4)))+.12*t+r(.03)))
                else: k=ramp(VIS,.05+.5*abs(math.sin(i*.9+t))+r(.03)); f.P[X,Y]=mez(f.P[X,Y],k,.80)
def lampara(f,cx,y0):                                           # pantalla de lino con pajaritos en la rama
    f.R(cx,8,cx+1,y0,FIE[2])
    for Y in range(y0,y0+36):
        for X in range(cx-28,cx+30): 
            u=(X-cx-.5)/28; dy=4*math.sqrt(max(0,1-u*u)); 
            if abs(u)<=1 and y0+4-dy<=Y<=y0+30+dy: f.px(X,Y,ramp(['fff4c8','fcdc94','eab868','b8823c'],.10+.55*abs(u)**2+.10*(Y-y0)/36+(.35 if Y<y0+5-dy or Y>y0+29+dy else 0)+r(.03)))
    [f.px(X,y0+22+round(1.4*math.sin(X*.3)),'2a2024') for X in range(cx-25,cx+27)]
    for q,x in enumerate((-19,-10,-1,9,18)): X=cx+x; Y=y0+17+(q%2); mancha(f,X,Y,3.2,2.6,lambda a:1,['4a4048','2a2024','181014'],a=.2); f.R(X+2,Y-3,X+4,Y-1,'2a2024'); f.px(X+5,Y-2,'2a2024'); linea(f,X-3,Y+1,X-6,Y+4,'2a2024',1)
    for Y in range(y0-6,y0+90):
        for X in range(cx-70,cx+72): d=math.hypot((X-cx)/70,(Y-y0-22)/62); 0<X<f.W and d<1 and f.P[X,Y][3] and f.mul(X,Y,(1+.13*(1-d),1+.09*(1-d),1))
def alfombra_tri(f,x0,y0,x1,y1):                                # alfombra gris con triangulos gastados
    AL=['e8e0dc','c8c0c0','a8a0a4','807880','585058']
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            u,v=(x-x0)%44,(y-y0)%30; tri=v>4 and v<24 and abs(u-22)<(v-4)*.72; gast=math.sin(x*.19+y*.11)+math.sin(x*.07-y*.23); f.px(x,y,ramp(AL,.16+(.55 if tri and gast<1.1 else 0)+.06*gast+(.12 if (x+y)%2 else 0)*.6+(.25 if min(y-y0,y1-y) in(3,4) else 0)+r(.05)))
        [f.px(x0-1-q,y,AL[1]) or f.px(x1+1+q,y,AL[2]) for q in range(3) if y%2]
    [f.mul(x,y1+1+j,.72+.1*j) for x in range(x0,x1+3) for j in range(2)]
def manta_andina(f,x0,x1,y0,y1):                                # aguayo a rayas sobre los pies de la cama
    FR=['c02a5c','f0509a','2f5fc0','ffd75a','28a8b4','7a2a8c','e8413c','ffffff']
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            n=(y-y0)//3; k=FR[(n*5)%8]; e=(x//2+(n%2))%4==0 and n%3==1; q=c(FR[(n*5+3)%8] if e else k); f.P[x,y][3]>200 and f.px(x,y,mez(q,(20,10,30),.10+.16*(x-x0)/(x1-x0)+.10*abs(math.sin(x*.3))))
def segundo():
    W,H=832,592; S=Salon('hostal_cieloraso_p2','Hostal Cielo Raso: las piezas',W,H); f=Fa(W,H,23); YM=136; YF=330; X_=[(8,372),(384,596),(608,823)]
    vetas(f,8,YM,372,YF,LAM,10,.16,1,.36,88); vetas(f,384,YM,596,YF,LAM,10,.10,1,.36,70); vetas(f,608,YM,823,YF,LAM,10,.10,1,.36,76); vetas(f,8,YF+30,823,H-15,LAM,12,.14,1,.34,104)
    for x0,x1 in X_:
        tablas(f,x0,x1,18,YM-10); [f.px(x,y,ramp(VIS,.10+.06*(y-8)+(.35 if y==17 else 0))) for x in range(x0,x1+1) for y in range(8,18)]; oscuro(f,x0,x1,18,8,.72)
        [f.px(x,YM-10+j,ramp(MIO,.10+.08*j+(.25 if j==2 else 0))) for x in range(x0,x1+1) for j in range(10)]; oscuro(f,x0,x1,YM,9,.55); [f.mul(x0+j,y,.74+.04*j) for y in range(YM,YF) for j in range(7)]
    f.R(0,0,W-1,7,MIO[2]); f.R(0,0,W-1,1,MIO[0])
    ventanal(f,44,122,38,116); ventanal(f,170,206,36,128,1); ventanal(f,262,340,38,116); cortinas(f,44,122,YM-3); cortinas(f,262,340,YM-3)
    ventanal(f,412,470,42,108); cortinas(f,412,470,YM-3); ventanal(f,730,788,42,108); cortinas(f,730,788,YM-3)
    lampara(f,233,20)
    for cx,w in ((83,36),(188,17),(301,36),(441,27),(759,27)):   # luz de la ventana en el piso
        for y in range(YM+8,YM+100):
            for x in range(cx-w-10,cx+w+60): u=x-(y-YM)*.40-cx; abs(u)<w and abs(u)%(w/2)>1 and (y-YM-8)%30>1 and 8<x<824 and f.mul(x,y,(1.22,1.15,1.04))
    for x0 in (372,596):
        for y in range(8,YF+30): [f.px(x0+i,y,ramp(MI,(.6,.05,.0,.02,.05,.07,.10,.12,.16,.22,.45,.75,.9)[i]+(.10 if y%46==0 else 0)+r(.02))) for i in range(13)]
    PU=((286,330,'1'),(400,444,'2'),(764,808,'3'))
    for x in range(W):
        if any(a<=x<=b for a,b,_ in PU): continue
        for y in range(YF,YF+9): f.px(x,y,ramp(MI,.02+.012*(y-YF)+r(.02)))
        e=x%14; [f.px(x,y,ramp(MI,.24+.012*(y-YF)+(.34 if e==13 else -.08 if e==0 else 0)+r(.03)) if y<YF+23 else ramp(MIO,.12+.06*(y-YF-23)+(.25 if y==YF+25 else 0))) for y in range(YF+9,YF+32)]; f.px(x,YF,MIO[3]); f.px(x,YF+9,MIO[3])
    oscuro(f,8,823,YF+32,9,.6)
    for a,b,t in PU:
        for y in range(YF-3,YF+34): [f.px(x,y,ramp(LAM,.16+.01*(y-YF)+(.3 if (y-YF)%12==0 else 0)+r(.04))) for x in range(a,b+1)]
        for x0 in (a-6,b):
            for y in range(YF-10,YF+33): [f.px(x0+i,y,ramp(MI,.02+.12*i+r(.03))) for i in range(7)]
            f.R(x0-1,YF-13,x0+7,YF-10,MI[0])
        for y in range(YF-66,YF-3): [f.px(b-5+i,y+i//2,ramp(MI,.08+.10*i+(.3 if (y-YF)%21==0 else 0)+r(.03))) for i in range(7)]
        mancha(f,b-5,YF-32,1.8,1.8,lambda q:1,ORO); x=b+22 if b<790 else a-22; mancha(f,x,YF+16,9,7,lambda q:.96,ENC,a=.04,k=.2); f.txt(t if t!='1' else 'L',x-f.ancho('8',L3)//2,YF+14,MIO[4],None,L3)
    alfombra_tri(f,150,218,322,300); alfombra(f,250,410,800,456,['8ab0c8','4c7ca0','2c5478','183450'],['f4e0b4','cca468','8a6434'])
    ex0,ex1,ey0,ey1=40,176,426,536                              # hueco de la escala que baja al patio
    for y in range(ey0,ey1+1):
        for x in range(ex0,ex1+1): n,u=(x-ex0)//17,(x-ex0)%17; f.px(x,y,ramp(MIO,min(.98,.06+.095*(7-n)+(.30 if u==0 else -.05 if u<4 else 0)+.05*math.sin(y*.25+n)+(.18 if y<ey0+16 else 0)+r(.03))))
    [f.mul(x,y,.55+.05*(y-ey0)) for x in range(ex0,ex1+1) for y in range(ey0,ey0+9)]; [f.G(*q,MI,.1,.3,.2) for q in ((ex0-4,ey0-4,ex1+4,ey0-1),(ex0-4,ey0,ex0-1,ey1+4))]
    def abst(x,y): f.px(x,y,ramp((['f8e0e8','e898b0','b8507c'],['f0f4e8','c8d8a8','88a868'],['f4ecd8','e0c890','b89048'])[int((math.sin(x*.12+y*.05)+math.sin(y*.17-x*.03)+2)*.74)],.3+.2*math.sin(x*.4+y*.3)+r(.06)))
    cuadro(f,522,46,566,84,abst,MIO); cuadro(f,636,46,680,84,lambda x,y:f.px(x,y,ramp(['9ad8f4','fce8c0','e8a060'],(y-46)/24) if y<66+4*math.sin(x*.2) else ramp(['b08a60','7a5a48','4a3a44'],.2+.02*(y-60)+.2*math.sin(x*.5)+r(.05))),MIO)
    for x,y in ((512,60),(692,60)): 0
    f.R(540,112,592,115,MI[0]); f.R(540,116,592,116,MIO[4]); [f.G(544+q*6,102-q%3*2,548+q*6,111,(ROJ,AZU,ORO,VER)[q%4],.1,.4,.2) for q in range(5)]; [hoja(f,582,110,math.radians(-150+q*24),10,1.8,HOJA) for q in range(6)]    # repisa con libros
    bordes(f,MIO,0,16,MI[1]); S.fondo(f)
    g=Fa(154,40,3); balaustre(g,0,153,36,32,MI); [(g.G(x,2,x+7,38,MI,.08,.5,.1),mancha(g,x+4,3,5,4,lambda a:1,MI)) for x in (0,146)]; S.pieza('baranda',(g,38,(0,153,6)))
    A,by,q=cama2(104,122,BLA,None,2,MI,CRE,8); manta_andina(A,8,112,by-50,by-22); S.pieza('cama_grande',(A,by,q)); A,by,q=cama2(68,112,['cfe0e0','9cb8bc','6c8c94','44626c'],None,1,MI,BLA,5); manta_andina(A,8,76,by-44,by-20); S.pieza('cama_simple',(A,by,q))
    for n,t in (('sofa',sillon3()),('puf',puf()),('mesa',mesa_vidrio()),('butaca',butaca()),('velador',velador(MIO)),('monstera',monstera(8,.8,HOJA,['f8f8f4','dcdcd4','b0b0a8','7c7c74'])),('cinta',cinta(9,GRE)),('gomero',gomero(5,96)),('maleta',hs.maleta()),('pantuflas',hs.pantuflas()),('baul',baul()),('banquillo',hs.banquillo())): S.pieza(n,t)
    S.pon('sofa',156,232); S.pon('mesa',198,284); S.pon('puf',156,292); S.pon('puf',262,312) if 0 else S.pon('puf',270,290); S.pon('butaca',34,268); S.pon('gomero',-14,206) if 0 else S.pon('cinta',10,190); S.pon('gomero',314,206) if 0 else S.pon('monstera',18,322) if 0 else None
    S.pon('cama_simple',480,YM+114) if 0 else S.pon('cama_grande',478,YM+122); S.pon('velador',440,YM+40); S.pon('pantuflas',450,YM+112); S.pon('maleta',470,YM+178); S.pon('cinta',388,YM+60)
    S.pon('cama_simple',612,YM+114); S.pon('cama_simple',692,YM+114); S.pon('velador',780,YM+44) if 0 else None; S.pon('banquillo',640,YM+166); S.pon('cinta',756,YM+60); S.pon('pantuflas',770,YM+116)
    S.pon('baranda',32,548); S.pon('baul',330,556); S.pon('butaca',236,562); S.pon('butaca',412,562) if 0 else None; S.pon('monstera',470,572); S.pon('gomero',716,572); S.pon('banquillo',590,560); S.pon('cinta',400,572) if 0 else None
    for x0 in (0,372,596,824): S.muro(x0,0,x0+(12 if x0 in(372,596) else 8),YF+30)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W,H); S.muro(36,416,180,430); S.muro(34,416,42,548)
    b=[0]+[v for a_,b_,_ in PU for v in (a_-6,b_+7)]+[W]; [S.muro(b[i],YF-4,b[i+1],YF+30) for i in range(0,len(b),2)]
    S.ent=(206,484); S.sal=(0,0,0,0)
    S.punto('living',236,300,'El living de los pufs. El que se sienta acá pierde la noción del tiempo.','Mirar',40); S.punto('balcon',188,YM+22,'Desde el balcón se ve la araucaria y se huele el cloro de la piscina.','Mirar'); S.punto('aguayo',530,YM+140,'Una manta tejida a telar. Abriga más que un abrazo de abuela.','Mirar'); S.punto('baul',362,530+34,'Un baúl de viaje lleno de guías, mapas y calcetines perdidos.','Mirar',34)
    S.escalera(170,484,'hostal_cieloraso_patio','Bajar al patio',(206,484),30,'escala','escala'); S.guarda(Q+'31_hostal_cieloraso_p2.png')
if __name__=='__main__':
    import sys; a=sys.argv[1:] or ['patio','segundo']; [globals()[n]() for n in a]
