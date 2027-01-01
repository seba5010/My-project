# Municipalidad: el patio de los arcos (pabellon blanco de dos pisos con franjas rojas, arqueria, busto, araucarias y baldosa roja, negra y crema). Dibujado desde cero mirando las fotos.
from barrio import *
from formas import *
CAL=['fffdf6','f6efe2','e6dac6','ccbca2','a2907a','6e6050']; TER=['e08a72','c05a48','9c3a32','782624','541818','360e10']; FIE=['6a707a','3e434c','262a32','15181e','0a0c10']
VDR=['a8c4d0','6a8a9a','3e5a6a','243a48','142430']; BRO=['e0c088','a88450','7a5a30','543a1e','34220f','1e1208']; OCR=['f8dc9a','e2b45c','bc8a3a','8c6226','5e3f16']
PIN2=['8cc08a','5a9660','3a7048','265236','163624','0c2016']
def den(X,Y,x0,x1,y0,y1,m=0):                                  # vano con arco de medio punto
    cx=(x0+x1)/2; R0=(x1-x0)/2; yc=y0+R0; return x0-m<=X<=x1+m and Y<=y1 and (Y>=yc or math.hypot(X-cx,Y-yc)<=R0+m)
def vano(f,x0,x1,y0,y1,dentro):
    for Y in range(y0-9,y1+1):
        for X in range(x0-9,x1+10):
            if den(X,Y,x0,x1,y0,y1): dentro(X,Y)
            elif den(X,Y,x0,x1,y0,y1,7):                       # moldura terracota con dovelas
                a=math.degrees(math.atan2(Y-(y0+(x1-x0)/2),X-(x0+x1)/2)); y_=Y>=y0+(x1-x0)/2; j=(Y%15==0) if y_ else (round(a)%18==0); lado=(X<x0+4)
                f.px(X,Y,ramp(TER,.16+(.0 if lado else .16)+(.34 if j else 0)+(-.12 if not den(X,Y,x0,x1,y0,y1,5.6) and X<(x0+x1)/2 else 0)+r(.03)))
    for Y in range(y0,y1+1):                                    # sombra del espesor del muro
        for X in range(x0,x1+1):
            if den(X,Y,x0,x1,y0,y1) and (not den(X-6,Y-7,x0,x1,y0,y1) ): f.mul(X,Y,.62)
def reja(f,x0,x1,y0,y1,paso=9):                                # fierro forjado con volutas
    for X in range(x0,x1+1):
        if (X-x0)%paso==paso//2:
            for Y in range(y0,y1+1):
                if den(X,Y,x0,x1,y0,y1): f.px(X,Y,FIE[1]); f.px(X+1,Y,FIE[3])
    for q in (y1-8,y1-44,y1-48): [f.px(X,q+j,FIE[1+j]) for X in range(x0,x1+1) for j in (0,1) if den(X,q,x0,x1,y0,y1)]
    for i,cx in enumerate(range(x0+paso,x1-4,paso*2)):
        for a in range(0,540,9): t=math.radians(a); R0=1+a/540*6; X,Y=round(cx+R0*math.cos(t)),round(y1-26+R0*math.sin(t)); f.px(X,Y,FIE[1] if a%2 else FIE[2])
def ventanilla(f,x0,x1,y0,y1,t,ks,seed):                       # oficina iluminada con meson de atencion
    def d(X,Y):
        v=(Y-y0)/(y1-y0); f.px(X,Y,ramp(['fff4cc','fbe2a4','e6bc70','b88444'],.10+.55*v+.0008*(X-(x0+x1)/2)**2*.5+r(.02)))
    vano(f,x0,x1,y0,y1,d); m=y1-34; cx=(x0+x1)//2
    for q in range(3):                                         # archivadores del fondo
        X=x0+6+q*27; f.G(X,m-30,X+22,m-1,['c4ccd4','98a4b0','6c7a88','485462'],.15,.3,.3); [(f.R(X+2,m-27+k*9,X+20,m-20+k*9,['b4bec8','8a96a4'][k%2]),f.R(X+9,m-24+k*9,X+13,m-24+k*9,FIE[1])) for k in range(3)]
        for k in range(4): h=5+(k*7+q*3+seed)%5; f.R(X+2+k*5,m-31-h,X+5+k*5,m-31,P(('rojo','azul','oro','verde','lila')[(k+q+seed)%5])[1+k%2])
    for X in (cx-1,): f.R(X,y0+2,X+1,m,CAL[2])
    [f.px(X,Y,mez(f.P[X,Y],(255,255,255),.30)) for X in range(x0+2,x1-1) for Y in range(y0+8,m) if den(X,Y,x0,x1,y0,y1) and (X+Y)%46<7]   # brillo del vidrio
    vetas(f,x0-3,m,x1+3,m+6,PINO,8,.12); [f.px(X,m,PINO[0]) for X in range(x0-3,x1+4)]; f.G(x0,m+7,x1,y1,ks,.12,.25,.4); [f.R(X,m+10,X+1,y1-3,ks[-1]) for X in range(x0+11,x1-4,14)]; [f.mul(X,m+7+j,.62+.13*j) for X in range(x0,x1+1) for j in range(3)]
    f.R(cx-14,m-5,cx-3,m-1,BLA[1]); f.R(cx-12,m-4,cx-6,m-4,AZU[2]); f.G(cx+8,m-14,cx+22,m-4,NEG,.2,.3,.3); f.R(cx+10,m-12,cx+20,m-6,'7ad0f0'); f.R(cx+13,m-4,cx+17,m-1,NEG[2])
    a=f.ancho(t,L3)//2; f.R(cx-a-5,y0-22,cx+a+5,y0-11,NOG[4]); f.R(cx-a-4,y0-21,cx+a+4,y0-12,NOG[2]); f.R(cx-a-4,y0-21,cx+a+4,y0-21,NOG[0]); f.txt(t,cx-a,y0-19,'fff2d0',NOG[4],L3)
def araucaria(seed=3,alto=196):                                # araucaria: tronco recto y ramas en pisos que cuelgan
    f=Fa(150,alto+14,seed); cx,by=75,alto+4; suelo(f,38,112,by-3,9,130)
    for a in range(0,360,15): x=cx+34*math.cos(math.radians(a)); y=by-7+9*math.sin(math.radians(a)); mancha(f,x,y,6,4.6,lambda q,s=a: .92+.12*math.sin(q*3+s),PIED,a=.3)
    disco(f,cx,by-8,29,6.5,lambda x,y,d: ramp(['7a5236','54361f','362012'],.25+r(.3)))
    for y in range(18,by-6): w=1.5+(y-18)/alto*5.2; [f.px(round(cx+e+.8*math.sin(y/13)),y,ramp(NOG,.28+.09*(e+w)+(.24 if (y+abs(e))%7==0 else 0)+r(.06))) for e in range(-7,8) if abs(e)<=w]
    for k in range(9):
        y0=26+k*15.5; L=13+k*6.0-(max(0,k-6)**2)*2.2
        for q in range(-4,5):                                  # cada piso es un abanico de brazos
            if q==0 and k%2: continue
            u=q/4; ax=L*u; ca=5+abs(u)*(4+k*1.1); n=max(6,int(abs(ax))+8)
            for s in range(n+1):
                t=s/n; x=cx+ax*t; y=y0+ca*t*t+(1-abs(u))*7*t-3*t
                g=2.5+2.6*math.sin(math.pi*min(1,t*.9+.12))
                for e in range(-6,7):
                    if abs(e)<=g+.8*math.sin(s*1.9+q): f.px(round(x+(e%2)*.6),round(y+e),ramp(PIN2,.30+.052*e+.10*u+.012*k+(.22 if (s+e)%4==0 else -.10 if (s*2+e)%7==0 else 0)+r(.05)))
            x,y=cx+ax,y0+ca+(1-abs(u))*7-3
            for e in range(4): f.px(round(x+(1 if q>0 else -1)*e*.5),round(y+e),PIN2[1+e%2])
    for j in range(16): [f.px(cx+e,8+j,ramp(PIN2,.2+.15*abs(e)+r(.06))) for e in range(-1-j//4,2+j//4) if (e+j)%3 or abs(e)<2]
    return f,by,(cx-32,cx+32,16)
def rosal(ks,seed,w=66):                                        # jardinera de tablillas de madera con rosal
    f=Fa(w+10,60,seed); by=55; suelo(f,4,w+4,by-1,4,120); cx=(w+8)//2
    for i in range(int(w/7)):
        x=9+i*(w-8)/(w/7-1)+random.uniform(-2,2); y=24+random.uniform(-7,4); mancha(f,x,y,9,8.4,lambda a,s=i: .86+.14*math.sin(a*6+s)+.06*math.sin(a*11),VER,a=.32+.02*(i%3))
    for i in range(int(w*.9)):
        x,y=random.randint(6,w+2),random.randint(16,34); 
        if f.im.getpixel((x,y))[3]: f.px(x,y,VER[random.choice((0,1,3,4))])
    for i in range(int(w/7)):
        x=9+i*(w-10)/(w/7-1); y=19+(i*7)%14; mancha(f,x,y,3.7,3.4,lambda a: .88+.14*math.sin(a*5),ks,a=.24,k=.5); f.px(round(x),round(y),ks[3]); f.px(round(x)-1,round(y),ks[2]); f.px(round(x)+1,round(y)-1,ks[0])
    for x in range(4,w+5): u=(x-4)%8; [f.px(x,y,ramp(PINO,.18+.05*u+.010*(y-36)+(.40 if u==7 else 0)+(.10 if (x//8*5+y)%9==0 else 0)+r(.03))) for y in range(35,by)]
    f.R(3,34,w+5,36,PINO[0]); f.R(3,37,w+5,37,PINO[4]); f.R(4,by-1,w+4,by-1,NOG[4]); return f,by,(4,w+4,14)
def busto():                                                   # prohombre de bronce, inventado: bigote y levita
    f=Fa(76,150,9); by=143; cx=38; suelo(f,5,70,by-3,6,135)
    for q,(a,y0,y1,ks) in enumerate(((31,by-12,by,CAL),(25,by-22,by-13,OCR),(18,74,by-23,OCR),(22,67,73,CAL))):
        for y in range(y0,y1+1):
            for x in range(cx-a,cx+a+1): f.px(x,y,ramp(ks,.12+.42*((x-cx+a)/(2*a))**1.3+(.22 if y==y1 else -.12 if y==y0 else 0)+.004*(y-y0)+r(.035)))
        [f.mul(x,y1+1,.7) for x in range(cx-a,cx+a+1) if q!=0]
    f.G(cx-12,86,cx+12,104,BRO,.12,.3,.3); [f.R(cx-9,90+j*4,cx+9-(j*5)%7,90+j*4,BRO[4]) for j in range(4)]; f.px(cx-11,87,'fff2c0')
    for y in range(44,67):                                     # hombros y pecho de levita, con curva
        t=(y-44)/22; w=7+18*math.sin(min(1,t*1.25)*math.pi/2)-(3.4*max(0,t-.72)*4 if t>.72 else 0)
        for x in range(round(cx-w),round(cx+w)+1): u=(x-cx)/w; f.px(x,y,ramp(BRO,.30+.26*u+.10*t+(.20 if abs(u)>.9 and u>0 else 0)-(.14 if -.7<u<-.4 and t>.2 else 0)+r(.05)))
    for y in range(47,66): d=(y-47)*.42; [f.px(round(cx+s*(2.6+d*.55)),y,BRO[4 if s>0 else 3]) for s in (-1,1)]; f.px(round(cx-3.6-d*.55),y,BRO[0])
    f.R(cx-3,45,cx+3,49,BRO[1]); f.px(cx,50,BRO[4]); f.R(cx-4,49,cx-1,51,BRO[2]); f.R(cx+1,49,cx+4,51,BRO[3])
    f.G(cx-5,36,cx+5,46,BRO,.35,.3,.3)
    mancha(f,cx,27,11.4,14.5,lambda a: 1.0-.12*(math.sin(a)>.55)-.05*abs(math.cos(a*2)),BRO,a=.30,k=.40)
    for x in range(cx-11,cx+12):                               # pelo peinado hacia el lado
        u=(x-cx)/11; h=9.5*math.sqrt(max(0,1-u*u)); [f.px(x,y,ramp(BRO,.42+.16*u+(.20 if (x*2+y)%5==0 else 0))) for y in range(round(20-h),round(19-2.2*math.cos(u*2.4))+(4 if abs(u)>.82 else 0))]
    for s in (-1,1): f.R(cx+s*5-1,26,cx+s*5+1,26,BRO[4]); f.R(cx+s*5-2,23,cx+s*5+2,23,BRO[4]); f.px(cx+s*5,27,BRO[5]); mancha(f,cx+s*11.6,28,2.2,3.6,lambda a:1,BRO,a=.35)
    f.R(cx,26,cx+1,31,BRO[1]); f.R(cx+2,28,cx+2,32,BRO[4]); f.R(cx-2,32,cx+2,32,BRO[3])
    for x in range(-7,8): y=34+round(abs(x)*.22-(1.4 if abs(x)>5 else 0)); f.px(cx+x,y,BRO[4]); f.px(cx+x,y+1,BRO[3 if x%2 else 4]); f.px(cx+x,y-1,BRO[2]) if abs(x)<6 else None
    f.R(cx-3,38,cx+3,38,BRO[4]); return f,by,(7,69,20)
def banca_plaza():                                             # escano de fierro con tablillas curvas
    f=Fa(84,46,5); by=41; suelo(f,5,78,by-1,4,120)
    for x in (9,70):
        for a in range(0,200,6): t=math.radians(a); f.px(round(x+3+5*math.cos(t)),round(23-5*math.sin(t)),FIE[1])
        linea(f,x,24,x-1,by-1,FIE[1],3); linea(f,x+7,30,x+9,by-3,FIE[2],2)
    for q,(y,h) in enumerate(((6,3),(11,3),(16,3),(24,3),(28,4))):
        for x in range(4,80): d=round(1.2*math.sin((x-4)/76*math.pi)); [f.px(x,y+j-d if q<3 else y+j,ramp(PINO,.12+.14*j+.10*math.sin(x*.21+q*2)+(.3 if j==h-1 else 0)+r(.05))) for j in range(h)]
    [f.R(x,8,x+1,24,FIE[2]) for x in (12,71)]; return f,by,(5,78,12)
def mastil(k):                                                 # bandera que flamea
    f=Fa(66,196,7); by=189; suelo(f,12,34,by-2,5,130); mancha(f,22,by-5,13,6.4,lambda a:1-.05*math.sin(a*5),PIED,a=.3); [f.px(21+i,y,ramp(BLA,.08+.32*i)) for y in range(8,by-7) for i in range(3)]; mancha(f,22.5,6,3,3,lambda a:1,ORO)
    for x in range(24,62):
        u=(x-24)/38; o=2.6*math.sin(x/6.2)*u**.6; s=.18*math.sin(x/6.2+1.1)
        for y in range(24):
            if k: ks=(AZU if x<37 and y<12 else BLA) if y<12 else ROJ
            else: ks=TER if y<8 or y>15 else CAL
            f.px(x,round(12+y+o),ramp(ks,.28+s+.008*y+r(.02)))
    if k: [f.px(30+a,round(17+b+2.6*math.sin(30/6.2)*.3),'ffffff') for a,b in ((0,-2),(0,-1),(-2,0),(-1,0),(0,0),(1,0),(2,0),(-1,1),(1,1),(-1,2),(1,2))]
    else: [linea(f,42,round(24+1),42+round(5*math.cos(a)),25-round(4*abs(math.sin(a))),OCR[1]) for a in (.3,.9,1.57,2.2,2.8)]; mancha(f,42,26,4,2.6,lambda a:1,OCR)
    return f,by,(12,33,10)
def numerito():                                                # dispensador de numeros
    f=Fa(30,66,3); by=61; suelo(f,6,24,by-1,3,120); mancha(f,15,by-3,9,3.6,lambda a:1,NEG,a=.3); [f.px(14+i,y,ramp(GRI_,.1+.3*i)) for y in range(30,by-3) for i in range(3)]
    mancha(f,15,22,11,11,lambda a:.94+.06*math.cos(a*4),ROJ,a=.24,k=.4); f.R(10,18,20,21,BLA[0]); f.R(12,26,18,33,BLA[0]); f.R(14,28,16,28,ROJ[2]); f.R(12,33,18,33,BLA[3]); return f,by,(8,22,8)
GRI_=['e2e6ea','c0c7ce','9aa3ac','76808a','545d67','383f48']
def municipalidad():
    W,H,YM=736,528,214; S,f=base('municipalidad','Municipalidad',W,H,YM,('liso',CAL,None,40)); CX=W//2
    # baldosa roja, negra y crema de la explanada, gastada y con brillo de sol
    PIS=(['d08c78','bc6e5c','9e5648','7c4038'],['9a928a','7e7670','665f5a','4c4642'],['f0e4cc','e0d0b0','c8b490','a4906e']); Pt=[[0,2,1,2,0,1],[2,0,2,1,2,2],[1,2,0,2,0,2],[2,1,2,0,2,0],[0,2,0,2,1,2],[2,0,2,2,0,1]]
    for y in range(YM,H-14):
        for x in range(8,W-8):
            a,b=(x-8)//20,(y-YM)//20; i,j=(x-8)%20,(y-YM)%20; ks=PIS[Pt[b%6][a%6]]; g=((a*31+b*17)%11-5)*.012
            f.px(x,y,ramp(ks,.22+g+.10*(y-YM)/(H-YM)+.05*math.sin(x*.021+y*.034)+r(.05)+(.36 if i==0 or j==0 else -.12 if i==1 or j==1 else .10 if i==19 or j==19 else 0)))
    for _ in range(90): x,y=random.randint(12,W-14),random.randint(YM+8,H-24); [f.mul(x+q,y+round(2*math.sin(q/3)),.80) for q in range(random.randint(3,12))]
    # pabellon blanco: segundo piso con ventanal corrido, franjas terracota y alero
    f.G(8,20,W-9,YM-1,CAL,.08,.10,.22,.03); [f.mul(random.randint(9,W-10),random.randint(28,YM-2),random.choice((.94,1.04))) for _ in range(6000)]
    for y in range(20):
        for x in range(W): f.px(x,y,ramp(ZN2,.16+.40*abs((x%10)/10-.4)+.02*y) if y<11 else ramp(TER,.08+.09*(y-11)+r(.03)))
    oscuro(f,8,W-9,20,13,.58)
    for x0 in range(26,W-90,116):
        x1=x0+100; f.R(x0-3,33,x1+3,71,FIE[2])
        for y in range(36,69):
            for x in range(x0,x1+1): f.px(x,y,ramp(VDR,.12+.62*(y-36)/33+(-.22 if (x-y+x0)%53<8 else 0)+r(.02)))
        for q in range(5):                                     # cortinas y siluetas de oficina
            X=x0+q*20
            if (q+x0)%3!=1: cortina(f,X+2,36,50+(q*5+x0)%9,CAL,16)
            f.R(X+19,36,X+20,68,FIE[1])
        f.R(x0,52,x1,53,FIE[1]); f.R(x0-5,72,x1+5,74,CAL[0]); f.R(x0-5,75,x1+5,75,CAL[4]); [f.mul(x,76+j,.75+.08*j) for x in range(x0-4,x1+6) for j in range(3)]
        f.G(x0+76,57,x0+94,68,CAL,.2,.3,.3); [f.R(x0+78,59+j*3,x0+92,60+j*3,GRI_[3]) for j in range(3)]        # aire acondicionado
    for y0,h in ((82,7),(YM-12,12)):
        for x in range(8,W-8): [f.px(x,y0+j,ramp(TER,.10+.5*j/h+r(.035))) for j in range(h)]
        f.R(8,y0-1,W-9,y0-1,CAL[0])
    [f.mul(x,89+j,.74+.09*j) for x in range(8,W-8) for j in range(3)]
    # cinco arcos
    A=[(26+i*142,26+i*142+92) for i in range(5)]; y0=112
    ventanilla(f,*A[0],y0,YM-1,'PERMISOS',TER,1); ventanilla(f,*A[1],y0,YM-1,'TESORERIA',AZU,4); ventanilla(f,*A[3],y0,YM-1,'REGISTRO SOCIAL',VER,7)
    def zaguan(X,Y): v=(Y-y0)/(YM-y0); f.px(X,Y,ramp(['8a5a3a','64402a','42281a','28170f'],.25+.5*v+r(.03)))
    vano(f,*A[2],y0,YM-1,zaguan); x0,x1=A[2]; m=(x0+x1)//2
    for s in (0,1):                                            # portada de madera tallada, una hoja abierta
        a=x0+8 if s==0 else m+1; b=m if s==0 else x1-8
        for Y in range(y0+26,YM):
            for X in range(a,b+1): u,v=X-a,(Y-y0-26)%25; e=min(u,b-a-u,v,24-v); f.px(X,Y,ramp(NOG,.16+.10*s+(.40 if e in(0,5) else -.12 if e==4 else .14 if e>5 else 0)+.10*math.sin(Y*.35+X*.9)*.4+r(.03)))
        mancha(f,(b-4 if s==0 else a+4),YM-34,2.6,2.6,lambda q:1,ORO,a=.2)
    for a in range(0,181,20): t=math.radians(a); linea(f,m,y0+45,round(m+40*math.cos(t)),round(y0+45-40*math.sin(t)),NOG[1],1)
    [f.px(X,Y,mez(f.P[X,Y],(255,220,140),.55)) for X in range(x0+7,x1-6) for Y in range(y0+6,y0+25) if den(X,Y,x0+6,x1-6,y0+6,YM) and f.P[X,Y][:3]!=c(NOG[1])[:3]]
    f.R(m-31,y0-23,m+31,y0-11,ORO[3]); f.R(m-30,y0-22,m+30,y0-12,TER[3]); f.txt('SEGUNDO PISO',m-f.ancho('SEGUNDO PISO',L3)//2,y0-19,'fff2d0',TER[5],L3)
    # quinto arco: mural de ceramica con el valle, sol, parras y rio
    x0,x1=A[4]; ym=YM-14
    def mural(X,Y):
        u=(X-x0)/(x1-x0); v=(Y-y0)/(ym-y0); s1=.42+.10*math.sin(u*7+1)+.05*math.sin(u*17); s2=.60+.07*math.sin(u*9+3); rio=.5+.16*math.sin(v*9)
        if math.hypot(X-(x0+66),Y-(y0+28))<10: k=ramp(['fff2a8','ffc83a','f08a1a'],.05+.07*math.hypot(X-(x0+63),Y-(y0+25)))
        elif v<s1: k=ramp(['2a6ab0','4a96d0','8accec','f8dca0'],v/s1*.98+(.14 if abs(math.degrees(math.atan2(Y-y0-28,X-x0-66)))%30<9 and math.hypot(X-x0-66,Y-y0-28)<24 else 0))
        elif v<s2: k=ramp(['e8a070','c06a48','8a4258','5a3058'],(v-s1)/(s2-s1)*.7+.3*u)
        elif abs(u-rio)<.07+.05*(v-.6): k=ramp(['c8f4ff','6ac8e4','2a88b8'],.3+.5*math.sin(X*.5+Y*.4)**2)
        else: k=ramp(['c8e070','86b440','4c8030','2c5626'],.25+.35*(((X+Y)//6)%2)+.2*((Y//7)%2))
        if (X-x0)%13==0 or (Y-y0)%13==0: k=tuple(round(q*.70) for q in (c(k) if isinstance(k,str) else k)[:3])+(255,)
        f.px(X,Y,k)
    vano(f,x0,x1,y0,ym,mural)
    for q in range(5):                                         # racimos de uva en relieve
        gx,gy=x0+12+q*17,ym-17+(q%2)*4
        [mancha(f,gx+a,gy+b,2.4,2.4,lambda z:1,'lila',a=.25,k=.5) for a,b in ((-3,0),(1,0),(5,0),(-1,4),(3,4),(1,8))]; linea(f,gx+1,gy-6,gx+1,gy-2,NOG[2]); mancha(f,gx+5,gy-5,4,2.6,lambda z:.85+.2*math.sin(z*5),VER)
    f.R(x0-4,ym+1,x1+4,ym+3,TER[1]); f.txt('NUESTRO PUEBLO',(x0+x1)//2-f.ancho('NUESTRO PUEBLO',L3)//2,ym+5,'fff2d0',TER[5],L3)
    for i in range(4):                                         # farol de fierro en cada pilar
        X=(A[i][1]+A[i+1][0])//2; linea(f,X,118,X,127,FIE[1],2); [f.px(X+e,126-abs(e)//2,FIE[2]) for e in range(-6,8)]
        for y in range(127,142): w=5.4-(y-127)*.18; [f.px(X+e,y,FIE[2] if abs(e)>w-1.2 or y in(127,141) else ramp(['fffbe0','ffe08a','f0a83a'],.1+.10*abs(e)+.02*(y-127))) for e in range(-6,8) if abs(e-.5)<=w+.5]
        f.R(X-1,142,X+2,144,FIE[2]); [f.px(x,y,mez(f.P[x,y],(255,226,150),.20*(1-math.hypot(x-X,y-134)/26))) for x in range(X-24,X+25) for y in range(110,160) if 7<math.hypot(x-X,y-134)<26]
        f.G(X-13,152,X+13,186,PINO,.2,.3,.3) if i in (1,2) else None
        if i in (1,2): f.R(X-10,155,X+10,183,CAL[1]); [f.R(X-8,159+j*4,X+8-(j*7+i)%6,159+j*4,(TER[2] if j==0 else GRI_[3])) for j in range(6)]
    # sombra de los arboles sobre la baldosa
    for bx,by,R0 in ((96,YM+216,66),(W-80,YM+208,66)):
        for _ in range(46): a,b=random.gauss(bx,R0*.55),random.gauss(by,R0*.24); q=random.uniform(6,14); [f.mul(X,Y,.90) for X in range(int(a-q),int(a+q)) for Y in range(int(b-q*.6),int(b+q*.6)) if ((X-a)/q)**2+((Y-b)/(q*.6))**2<.8+.2*math.sin(X) and YM<Y<H-16 and 8<X<W-8]
    cierra(f,YM,CAL,'BIENVENIDOS','rojo',TER[2],TER); S.fondo(f)
    for n,t in (('araucaria1',araucaria(3)),('araucaria2',araucaria(8,184)),('rosas_blancas',rosal(['ffffff','fbeef0','e8ccd4','b892a0'],2)),('rosas_rojas',rosal(['ffb0b0','e8485a','b8243c','74102a'],6)),('rosas_celestes',rosal(['e8f4ff','a8d0f4','6a9cd8','3a64a4'],9)),('busto',busto()),('banca',banca_plaza()),('mastil_chile',mastil(1)),('mastil_comuna',mastil(0)),('numerito',numerito()),('meson',recepcion(NOG,PINO,ORO,150))): S.pieza(n,t)
    S.pon('araucaria1',10,YM+214); S.pon('araucaria2',W-160,YM+206); S.pon('busto',CX-38,YM+126); S.pon('mastil_chile',CX-88,YM+78); S.pon('mastil_comuna',CX+42,YM+78)
    S.pon('rosas_rojas',CX-122,YM+128); S.pon('rosas_blancas',CX+46,YM+128); S.pon('numerito',138,YM+34)
    S.pon('meson',160,H-82); S.pon('banca',W-254,H-108); S.pon('banca',W-254,H-46); S.pon('rosas_rojas',W-160,H-34); S.pon('rosas_blancas',W-82,H-34); S.pon('rosas_celestes',92,H-26); S.pon('rosas_celestes',14,H-26)
    S.gente('recepcionista_muni',228,H-114); S.punto('informaciones',228,H-74,'Buenos días. Para un trámite saque número; para dos, traiga almuerzo.','Hablar',40)
    S.punto('busto',CX,YM+138,'Al alcalde que mandó a hacer la torre del reloj. Desde entonces nadie llega tarde... bueno, casi nadie.','Mirar'); S.punto('mural',(A[4][0]+A[4][1])//2,YM+14,'Un mural de cerámica con el sol, los cerros y las parras.','Mirar'); S.punto('permisos',72,YM+14,'PERMISOS DE FERIA Y LOCALES. Atendemos por orden de llegada.','Mirar'); S.punto('tesoreria',214,YM+14,'TESORERÍA. Cerrado por colación.','Mirar'); S.escalera(CX,YM+12,'municipalidad_p2','Subir al salón del concejo',(CX,YM+44),30,'escala','escala')
    S.guarda(Q+'02_municipalidad.png')
if __name__=='__main__': municipalidad()
