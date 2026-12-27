# Liceo El Despertar, fiel a la foto: hall de baldosa brillante con letreros de madera tallada y, detras, el patio con dos pabellones que se juntan en esquina
# (alero salmon, muro crema, puertas verdes, mural de olas, baranda blanca, ventanas abatibles). Dibujado desde cero mirando las fotos.
from liceo_base import *
SAL=['fff0e2','fcd0b0','f0a884','d8805e','ac5a40','74382a']; CRE2=['fff8dc','fbe6b4','f0cf8c','d8ae66','aa8046','6e5030']; VPU=['c8ffd8','74e4a0','40c47c','2a9a5e','1c6c42','0f4028']; BLN=['ffffff','f4f6f4','dce4e2','b8c4c4','8a9898','5c6868']
OLA=['f0fcff','a8dcf8','5cb0ea','2f82cc','1f5a9a','143c6c']; TIL_=['fffdf6','f6eedc','e6d8bc','ccb890','a48e68']; CIP=['8aa878','5c8054','3c6040','28462e','182e1e','0c1a12']; NOC=['5a6470','3a434e','262d37','171c24','0c1016']
def ventana_abat(g,x0,y0,w,h,abre=1,s=0):                       # marco negro, hojas de arriba que se abren hacia afuera
    g.R(x0-2,y0-2,x0+w+2,y0+h+2,NOC[3]); g.R(x0-2,y0-2,x0+w+2,y0-2,NOC[1])
    for y in range(y0,y0+h+1):
        for x in range(x0,x0+w+1): g.px(x,y,ramp(['94a8b0','5e727c','3a4a54','222e36'],.22+.55*(y-y0)/h+(-.20 if (x*1.0+y*1.3+s*9)%37<6 else 0)+r(.03)))
    m=y0+int(h*.46); n=max(2,round(w/16))
    if s%3==1: [g.px(x,y,ramp(['e8ff9a','c0e858','94bc34','668a1e'],.2+.3*(.5+.5*math.sin(x*1.4))+r(.03))) for x in range(x0+1,x0+w//3) for y in range(m+2,y0+h)]
    if abre:                                                    # hoja levantada: se ve mas ancha abajo y con luz
        for y in range(y0+1,m+4):
            t=(y-y0)/(m+3-y0); e=round(3*t)
            for x in range(x0-e,x0+w+e+1): g.px(x,y,ramp(['d8e4e8','a4b4bc','74868f','4c5c66'],.14+.42*t+(-.16 if (x-y)%23<4 else 0)+r(.03)))
        for q in range(n+1): linea(g,x0+round(w*q/n),y0,x0-3+round((w+6)*q/n),m+3,NOC[2],1)
        g.R(x0-3,m+3,x0+w+3,m+4,NOC[2]); [g.mul(x,m+5+j,.60+.13*j) for x in range(x0-1,x0+w+2) for j in range(3)]
    for q in range(n+1): X=x0+round(w*q/n); g.R(X,m+5,X,y0+h,NOC[2])
    g.R(x0,y0+h,x0+w,y0+h,NOC[2]); g.R(x0-4,y0+h+3,x0+w+4,y0+h+4,CRE2[0]); g.R(x0-4,y0+h+5,x0+w+4,y0+h+5,CRE2[4])
def puerta_verde(g,x0,y0,w,h,n=0):                             # puerta doble verde con mampara oscura arriba
    g.R(x0-2,y0-14,x0+w+2,y0+h,VPU[4]); g.G(x0,y0-12,x0+w,y0-3,NOC,.15,.3,.4); g.R(x0+w//2,y0-12,x0+w//2,y0-3,NOC[1]); [g.px(x0+3+q,y0-5-q,'9fb0ba') for q in range(6)]
    for y in range(y0,y0+h+1):
        for x in range(x0,x0+w+1):
            u=(x-x0)%(w//2+1); v=(y-y0)%(h//2+1); e=min(u,w//2-u,v,h//2-v); g.px(x,y,ramp(VPU,.24+.10*(x-x0)/w+.12*(y-y0)/h+(.36 if u==0 else .16 if e==3 else -.12 if e==4 else 0)+r(.035)))
    g.R(x0+w//2+3,y0+h//2,x0+w//2+4,y0+h//2+5,GRI_[1]); g.px(x0+w//2-3,y0+h//2+2,GRI_[2]); [g.px(x0+5+((a*7+n*3)%(w-9)),y0+6+(a*5)%(h-12),VPU[3]) for a in range(7)]
def mural_olas(g,x0,x1,y0,y1,fa):                              # mural del corredor: ola azul, sol y tierra, borde rojo ondulado y zocalo blanco
    for x in range(x0,x1+1):
        a=y0+9+6*math.sin(x*.085+fa)+2.4*math.sin(x*.21+fa); b=a+8+2*math.sin(x*.12+fa*2); d=y0+(y1-y0)*.62+3*math.sin(x*.07+fa+2); e=y1-9+3.6*math.sin(x*.16+fa)
        for y in range(y0,y1+1):
            if y<a: continue
            if y<b: k=ramp(OLA,.06+.62*(y-a)/(b-a)+(.0 if (x+y)%9 else -.2)+r(.03))
            elif y<d: k=ramp(['fff6b8','ffe070','fcc23e','e89a24'],.14+.6*(y-b)/(d-b+1)+.08*math.sin(x*.3)+r(.04))
            elif y<e: k=ramp(['ffc890','fa9a50','e8743a','c4502a'],.12+.6*(y-d)/(e-d+1)+r(.04))
            elif y<e+2: k=ramp(['e8604a','b83a30'],.3+r(.1))
            else: k=ramp(BLN,.12+.03*(y-e)+r(.02))
            g.px(x,y,k)
        if (x+round(fa*10))%26<2: [g.px(x+q,round(a)-1-abs(q-3)//2,'ffffff') for q in range(7)]                             # espuma
    for q in range((x1-x0)//22):                               # remolinos y sol pintados
        cx=x0+11+q*22; cy=y0+(y1-y0)*.50+3*math.sin(q*2+fa)
        for t in range(0,430,14): a=math.radians(t); R0=1+t/430*4.4; X,Y=round(cx+R0*math.cos(a)),round(cy+R0*.9*math.sin(a)); x0<=X<=x1 and g.px(X,Y,('ffffff','5cb0ea','e8743a')[q%3])
def pasadizo(g,x0,y0,w,h):                                     # tunel bajo el pabellon: al fondo se ve la luz de la cancha
    for y in range(y0,y0+h):
        for x in range(x0,x0+w+1):
            u=(x-x0)/w; v=(y-y0)/h; m=.24*(1-max(0,(v-.62))*1.6)
            if v>.62+.0 and v>.62+(abs(u-.5)-.26)*1.5: g.px(x,y,ramp(TIL_,.30+.8*(1-v)+(.3 if (x-x0)%9==0 or (y-y0)%7==0 else 0)*.6+r(.05)))
            elif .24<u<.76 and v>.16: q=(v-.16)/.46; g.px(x,y,ramp(['bfe6fa','e8f6fc'],q*2) if q<.4 else ramp(HOJA_,.3+r(.25)) if q<.62 else ramp(HOR,.02+r(.05)) if q<.86 else ramp(['ffffff','f0c040'],r(.5)+.3))
            else: g.px(x,y,ramp(['c8a878','8a6a4c','54402f','2c2119'],.12+1.5*min(u,1-u)+.30*(v<.16)+r(.03)))
    [g.R(x0-4+q*(w+4),y0-4,x0+q*(w+4),y0+h,SAL[2]) for q in (0,1)]; g.R(x0-4,y0-6,x0+w+4,y0-1,SAL[1]); g.R(x0-4,y0-1,x0+w+4,y0-1,SAL[4])
    g.R(x0+2,y0-20,x0+w-2,y0-9,NOG[4]); g.R(x0+3,y0-19,x0+w-3,y0-10,NOG[2]); g.txt('CANCHA',x0+w//2-g.ancho('CANCHA',L3)//2,y0-17,'fff2d0',None,L3)
HOJA_=['d6f08a','9ccc52','5fa03a','36742e','1e4e26']
def frente(L,seed,esquina,paso=-1,fin=0):                                    # pabellon desplegado de largo L: 0..20 alero, corredor alto, losa blanca, primer piso (alto 214)
    g=Fa(L,250,seed); PIL=62
    for y in range(18,214): 
        for x in range(L): g.px(x,y,ramp(CRE2,(.16 if y<104 else .24)+.10*((y-18)%96)/96+.03*math.sin(x*.05+y*.07)+r(.035)+(.05 if y%13==0 else 0)))
    [g.mul(random.randint(0,L-1),random.randint(20,212),random.choice((.92,1.05))) for _ in range(L*9)]
    n=L//PIL
    for i in range(n+1):                                       # segundo piso: se alternan puerta verde, mural y ventanal
        a=i*PIL+7; t=(i+seed)%3
        mural_olas(g,a-7,min(L-1,a+PIL-8),54,99,seed+i*1.1)
        if t==0: puerta_verde(g,a+12,44,28,54,i); g.R(a+44,48,a+52,54,BLA[1]); g.R(a+45,50,a+51,50,GRI_[3])
        elif t==1: ventana_abat(g,a+2,32,46,36,1,i)
        else: ventana_abat(g,a+4,32,42,22,0,i+1)
    oscuro(g,0,L-1,20,16,.52)
    for i in range(n+1):                                       # primer piso
        a=i*PIL+7; t=(i+seed+1)%4
        if t==0 and a+44<L-fin: puerta_verde(g,a+12,150,28,63,i+5); f_=('SALA '+str(i%6+1)); g.R(a+14,130,a+38,136,NOG[3]) ; g.txt(f_,a+26-g.ancho(f_,L3)//2,131,'fff2d0',None,L3)
        elif t==2: g.G(a-7,170,a+PIL-9,213,OLA,.40,.10,.3,.04); mural_olas(g,a-7,a+PIL-8,158,213,seed*2+i); ventana_abat(g,a+2,138,46,30,i%2,i+2)
        else: ventana_abat(g,a+2,138,46,38,(i+1)%2,i)
    for x in range(L): [g.px(x,204+j,ramp(SAL,.30+.05*j+r(.04))) for j in range(10)] if g.im.getpixel((x,208))[1]<215 or 1 else None
    for i in range(n+1):
        a=i*PIL+7
        if (i+seed+1)%4==0 and a+44<L-fin: puerta_verde(g,a+12,150,28,63,i+5)
    if paso>=0: pasadizo(g,paso*PIL+10,150,44,64)
    oscuro(g,0,L-1,126,20,.46)
    for x in range(L):                                         # losa: parapeto blanco, viga salmon
        for y in range(99,119): g.px(x,y,ramp(BLN,.04+.020*(y-99)+(.10 if x%62==4 else 0)+r(.022)))
        for y in range(119,127): g.px(x,y,ramp(SAL,.14+.07*(y-119)+r(.03)))
        g.px(x,99,'ffffff'); g.px(x,127,SAL[5])
    for _ in range(L//9): x=random.randint(2,L-3); [g.mul(x,101+j,.93) for j in range(random.randint(4,15))]                  # chorreo de lluvia
    for x in range(0,L):                                       # baranda blanca de barrotes finos
        for y in (80,81): g.px(x,y,BLN[0 if y==80 else 3])
        g.px(x,82,'5a5248') if x%2 else None
        if x%5==2: [g.px(x,y,BLN[1 if y%7 else 2]) for y in range(82,99)]; [g.mul(x+1,y,.80) for y in range(83,99) if x+1<L]
        g.px(x,90,BLN[2])
    for i in range(n+2):                                       # pilares blancos y bajadas de agua
        x=i*PIL
        for y in range(18,99): [g.px(x+e,y,ramp(BLN,.02+.17*e+(.12 if y<30 else 0)+r(.02))) for e in range(5) if x+e<L]; [g.mul(x+5+e,y,.72+.09*e) for e in range(3) if x+5+e<L]
        for y in range(127,238): [g.px(x-1+e,y,ramp(SAL if y<134 or y>229 else CRE2,.04+.11*e+r(.025))) for e in range(8) if 0<=x-1+e<L]; [g.mul(x+7+e,y,.66+.08*e) for e in range(4) if x+7+e<L]
        if i%2 and x+16<L: [g.px(x+15-j+e,19+j,BLN[1 if e<2 else 3]) for j in range(12) for e in range(3)]; [g.px(x+4+e,y,BLN[1 if e==0 else 3]) for y in range(31,99) for e in range(2)]
    for x in range(L):                                         # alero salmon de dos molduras con canaleta
        for y in range(0,21): g.px(x,y,GRI_[2] if y==0 else GRI_[4] if y==1 else ramp(SAL,.06+.045*(y-2)+r(.03)) if y<10 else ramp(SAL,.03) if y==10 else ramp(SAL,.34+.06*(y-11)+r(.03)))
        if x%41==0: [g.px(x,y,SAL[3]) for y in range(3,10)]
    for x in range(L):                                         # vereda del corredor, baldosa verde agua gastada
        for y in range(214,240): 
            if g.im.getpixel((x,y))[3]==0: i,j=x%19,(y-214)%13; g.px(x,y,ramp(['e6dcc6','ccbfa4','a89a80','7c705a'],.16+.012*(y-214)+(.34 if i==0 or j==0 else 0)+r(.05)))
        [g.mul(x,214+j,.52+.06*j) for j in range(8)]; g.px(x,240,'f8f0de'); g.px(x,241,'e0d4bc'); [g.px(x,242+j,ramp(HOR,.45+.12*j)) for j in range(4)]
    return g
def liceo():
    W,H=848,704; OY=46; EX=560; YM=OY+214; dy=lambda x: 0 if x<EX else round((x-EX)*.50)
    S=Salon('liceo_despertar','Liceo El Despertar',W,H); f=Fa(W,H,11); S.YM=YM
    # patio de hormigon claro con pastelones, grietas, parches y hojas
    for y in range(OY+200,H):
        for x in range(8,W-8):
            u,v=(x-8)%84,(y-YM)%70; g=(((x-8)//84)*13+((y-YM)//70)*7)%9*.014; t=.05+g+.12*(y-YM)/(H-YM)+.035*math.sin(x*.021-y*.017)+r(.045); f.px(x,y,ramp(HOR,t+(.40 if u==0 or v==0 else -.05 if u==1 or v==1 else 0)))
    for _ in range(26):                                        # grietas que se ramifican
        x,y,a=random.randint(20,W-20),random.randint(YM+40,H-150),random.uniform(0,6.28)
        for s in range(random.randint(14,46)): a+=random.uniform(-.5,.5); x+=math.cos(a); y+=math.sin(a)*.6; 8<x<W-9 and YM+30<y<H-120 and f.mul(round(x),round(y),.74)
    for _ in range(14): x,y,R0=random.randint(40,W-60),random.randint(YM+50,H-150),random.uniform(9,24); [f.mul(X,Y,.95) for X in range(int(x-R0),int(x+R0)) for Y in range(int(y-R0*.5),int(y+R0*.5)) if ((X-x)/R0)**2+((Y-y)/(R0*.5))**2<.8+.2*math.sin(X*.5+Y)]
    # techo de zinc con paneles solares, y los dos pabellones que se juntan en la esquina
    for x in range(W):
        for y in range(OY+dy(x)+2): f.px(x,y,ramp(ZN2,.20+.42*abs(((x+(y//1)*(0 if x<EX else 1))%12)/12-.4)+.004*y+r(.02)))
    for y in range(OY+4): [f.px(EX+e+round((OY-y)*.55),y,ZN2[3 if e else 1]) for e in range(3)]
    def panel(x0,y0,w,h,sk):
        for y in range(h):
            for x in range(w):
                X,Y=x0+x,y0+y+round(x*sk); b=x in(0,w-1) or y in(0,h-1); f.px(X,Y,ZN2[0] if b else ramp(['7ab0e8','3a68b0','22407e','14264e'],.25+.4*y/h+(-.28 if (x-y*2)%41<6 else 0)+(.16 if x%9==0 or y%8==0 else 0)+r(.02)))
        [f.mul(x0+x,y0+h+round(x*sk)+j,.62+.15*j) for x in range(2,w) for j in range(2)]
    for i in range(7): panel(54+i*66,8,58,27,0)
    for i in range(3): panel(650+i*64,14+i*32,54,25,.5)
    A=frente(EX,3,0,6,62); B=frente(W-EX,5,1); pa,pb=A.im.load(),B.im.load()
    for x in range(W):
        q,xx=(pa,x) if x<EX else (pb,x-EX)
        for y in range(250):
            k=q[xx,y]
            if k[3]: Y=OY+y+dy(x); 0<=Y<H and f.px(x,Y,k if x<EX else tuple(round(z*(.965 if y>20 else 1)) for z in k[:3])+(255,))
    # caja de escala en la esquina, oscura, con peldanos y pilar ancho
    for (y0,y1) in ((OY+24,OY+96),(OY+130,OY+212)):
        for y in range(y0,y1+1): [f.px(x,y,ramp(['8a6a58','5e4438','3c2a24','241814'],.15+.5*(y-y0)/(y1-y0)+.2*(x-EX+66)/60+r(.04))) for x in range(EX-60,EX-4)]
    for q in range(9): x=EX-56+q*5; y=OY+204-q*8; f.R(x,y,EX-8,y+2,CRE2[1]); f.R(x,y+3,EX-8,y+7,CRE2[3+(q%2)]); f.R(x+1,y-15,x+1,y,BLN[2])
    linea(f,EX-56,OY+188,EX-14,OY+121,BLN[0],2)
    for q in range(12): x=EX-58+q*5; f.R(x,OY+82,x,OY+98,BLN[1])
    f.R(EX-60,OY+80,EX-4,OY+81,BLN[0]); f.R(EX-46,OY+38,EX-24,OY+60,NOC[2]); f.G(EX-44,OY+40,EX-26,OY+58,['94a8b0','4a5a66'],.2,.3,.5)
    for y in range(OY+20,YM+24): [f.px(EX-5+e,y,ramp(CRE2 if OY+99>y or y>OY+127 else BLN,.02+.055*e+r(.02))) for e in range(12)]; [f.mul(EX+7+e,y,.7+.08*e) for e in range(3)]
    # hojas secas al pie de los arboles y sombra de copa
    for bx,by,R0 in ((130,YM+128,84),(700,YM+262,60),(470,YM+150,40)):
        for _ in range(60): a,b=random.gauss(bx,R0*.6),random.gauss(by,R0*.24); q=random.uniform(5,13); [f.mul(X,Y,.92) for X in range(int(a-q),int(a+q)) for Y in range(int(b-q*.6),int(b+q*.6)) if ((X-a)/q)**2+((Y-b)/(q*.6))**2<.8+.2*math.sin(X) and YM+30+dy(X)<Y<H-140 and 8<X<W-8]
        for _ in range(90): a,b=round(random.gauss(bx,R0*.7)),round(random.gauss(by,R0*.26)); (YM+34+dy(a)<b<H-150 and 9<a<W-9) and (f.px(a,b,random.choice(('b8864a','8a5a2a','d0a45c','7c8a3a'))),f.px(a+1,b,'6a4420'))
    # hall: baldosa beige brillante con reflejos
    HY=H-148
    for y in range(HY,H-14):
        for x in range(8,W-8):
            u,v=(x-8)%38,(y-HY)%30; t=.20+.10*(((x-8)//38+(y-HY)//30)%2)*.6+.05*math.sin(x*.02+y*.05)+r(.025)
            luz=max(0,1-abs((x-W/2)/250))*max(0,1-(y-HY)/120); f.px(x,y,ramp(TIL_,max(0,t-.22*luz+(.36 if u==0 or v==0 else -.10 if u==1 or v==1 else 0)+(-.10 if (x+y*2)%97<9 else 0))))
    for x in range(8,W-8): [f.px(x,HY-5+j,ramp(TIL_,.10+.13*j)) for j in range(5)]; f.mul(x,HY-6,.8)
    [f.mul(x,y,.90) for x in range(8,W-8) for y in range(HY,H-14) if x<206 or x>W-207]
    for x in range(8,14): [f.mul(x,y,.8) for y in range(YM+30,H-16)]
    bordes(f,CRE2,OY,16,SAL[2]); portal(f,W//2,NOG); felpudo(f,W//2,'BIENVENIDOS',P('verde')[2:]+[P('verde')[-1]],H-42); S.fondo(f)
    S.muro(0,0,EX,YM+8); [S.muro(EX+i*24,0,EX+i*24+24,YM+8+dy(EX+i*24+12)) for i in range(12)]; S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-34); S.sal=(W//2-26,H-14,W//2+26,H)
    def murete(izq):                                           # muro del hall con letrero tallado; su canto da al patio
        w=198; g=Fa(w+2,176,4+izq); by=170
        for y in range(4,by+1):
            for x in range(w+1): z=y>96; g.px(x,y,ramp(CRE2,(.30 if z else .12)+.10*(x/w if izq else 1-x/w)+.02*math.sin(x*.1+y*.06)+r(.028)))
        [g.mul(random.randint(0,w),random.randint(6,by-2),random.choice((.93,1.05))) for _ in range(1500)]
        g.R(0,0,w,3,'ffffff'); g.R(0,4,w,5,CRE2[2]); g.R(0,95,w,96,CRE2[3]); [g.px(x,by-11+j,ramp(TIL_,.06+.04*j+(.3 if x%20==0 or j==0 else 0)+r(.03))) for x in range(w+1) for j in range(12)]
        for y in range(4,by+1): [g.px((w-e) if izq else e,y,ramp(BLN,.04+.05*e+r(.02))) for e in range(15)]; g.px((w-15) if izq else 15,y,CRE2[3])
        def letras(x0,y0,ts,ww):                               # tabla de madera clara con letras en relieve
            h=12+len(ts)*15; g.R(x0-4,y0-4,x0+ww+4,y0+h+4,MAD[3]); vetas(g,x0-3,y0-3,x0+ww+3,y0+h+3,MAD,70,.24); vetas(g,x0,y0,x0+ww,y0+h,['fbe2b4','eccb90','d4a866','b08044','845a2a','5a3a18'],60,.12)
            [g.px(x,y,MAD[4]) for x in range(x0,x0+ww+1) for y in (y0,)]; [g.px(x0,y,MAD[4]) for y in range(y0,y0+h+1)]
            for i,t in enumerate(ts):
                a=g.ancho(t)//2; cx=x0+ww//2; g.txt(t,cx-a+1,y0+9+i*15,'fff8e4',None); g.txt(t,cx-a,y0+8+i*15,'6e3a12','3e1e08')
            [g.mul(x,y0+h+5+j,.68+.1*j) for x in range(x0-2,x0+ww+6) for j in range(3)]
        if izq:
            letras(56,26,('SUBDIRECCION','INSPECTORIA'),104)
            g.R(10,34,42,84,MAD[3]); g.R(12,36,40,82,CELE[0]); [mancha(g,26+a,58+b,6,5,lambda q,s=a:.8+.25*math.sin(q*4+s),VPU,a=.3) for a,b in ((-6,6),(5,3),(0,14))]; mancha(g,33,45,4,4,lambda q:1,ORO); [g.px(x,y,mez(g.P[x,y],(255,255,255),.35)) for x in range(12,40) for y in range(36,82) if (x+y)%29<4]
            g.G(166,64,181,84,VPU,.35,.2,.3); [g.R(169+q,72-abs(q-4)//1 if q>3 else 73,170+q,75+abs(q-4) if q>3 else 75,'ffffff') for q in range(9)]                                            # flecha de evacuacion
        else:
            letras(22,14,('DIRECCION','UNIDAD TECNICA','PEDAGOGICA','SECRETARIA'),124)
            g.R(160,20,192,88,MAD[4]); g.R(161,21,191,87,ROJ[3]); g.R(164,24,188,84,BLA[0])
            for q in range(6): X,Y=166+(q%2)*11,27+(q//2)*19; g.G(X,Y,X+9,Y+13,OLA,.25,.2,.2); mancha(g,X+5,Y+6,2.4,2.6,lambda a:1,['f8d0a8','d89a70','a86a48'],a=.2); mancha(g,X+5,Y+12,4,3,lambda a:1-.5*(math.sin(a)>.4),(ROJ,VPU,BLA)[q%3],a=.3); g.R(X+1,Y+15,X+7,Y+15,GRI_[3])
        return g,by,(0,w,16)
    def ciprés():                                              # conifera grande y vieja del patio: tronco pelado y ramas caidas
        g=Fa(210,300,8); by=290; cx=92; suelo(g,48,140,by-3,10,125)
        for a in range(0,360,12): x=cx+38*math.cos(math.radians(a)); y=by-7+11*math.sin(math.radians(a)); mancha(g,x,y,6,4.8,lambda q,s=a:.9+.12*math.sin(q*3+s),PIED,a=.3)
        disco(g,cx,by-8,33,8,lambda x,y,d: ramp(['8a6242','5e3e26','3a2616'],.25+r(.3)))
        tr=['b8a08c','8e7462','6a5244','4a382e','2e221c','1a1210']
        for y in range(8,by-4):
            w=2+(y/by)**.8*10+(4*((y-by+26)/26)**2 if y>by-26 else 0); c0=cx+3.4*math.sin(y/47)
            for e in range(-20,21):
                if abs(e)<=w+.8*math.sin(y*.3+e): g.px(round(c0+e),y,ramp(tr,.18+.26*(e+w)/(w+.1)+(.22 if math.sin(e*1.9+math.sin(y*.11)*2)>.55 else 0)+(.12 if (y*3+e*5)%17<2 else 0)+r(.06)))
        for _ in range(5): y=random.randint(150,240); mancha(g,cx+random.randint(-5,4),y,3.4,4.4,lambda a:.9+.1*math.sin(a*3),tr,a=.6,k=-.2)
        R_=[]
        for k in range(17):
            y0=14+k*11.5; s=1 if k%2 else -1; L=26+k*4.6+random.uniform(-9,10)-(max(0,k-12)*6); R_.append((y0,s,L)); R_.append((y0+5,-s,L*random.uniform(.55,.9)))
        for y0,s,L in sorted(R_):
            c0=cx+3.4*math.sin(y0/47); ph=random.uniform(0,6)
            for q in range(int(L)+1):
                t=q/L; x=c0+s*q; y=y0-5*math.sin(t*2.2)+17*t*t; g.px(round(x),round(y),tr[3]); g.px(round(x),round(y)+1,tr[4])
                if q>4:                                        # ramillas colgantes con aguja
                    n=round((5+9*math.sin(min(1,t*1.15)*math.pi)**.7)*(.75+.35*math.sin(q*.9+ph)))
                    for j in range(-3,n):
                        for e in (0,1):
                            if (q*3+j*5+e)%7!=0: g.px(round(x+e+s*j*.28+.8*math.sin(j*.7+q)),round(y+j),ramp(CIP,.20+.045*j+.10*(s<0)*-1+.12*(x>cx)+(.20 if (q+j)%4==0 else -.12 if (q*2+j)%9==0 else 0)+r(.07)))
        return g,by,(cx-34,cx+34,20)
    def arbolito(n,claro):                                     # arbol joven de hoja fina verde limon, con tutor
        g=Fa(118,150,n); by=142; cx=58; ks=['f0ffb0','c4ec6a','90c844','60983a','3e6c2c','26461c'] if claro else VER; suelo(g,34,84,by-3,6,115); mancha(g,cx,by-5,24,7,lambda a:.94+.05*math.sin(a*7),['a88460','7a5a3c','54391f','33200f'],a=.35,k=.2)
        linea(g,cx+7,58,cx+7,by-5,PINO[2],2); [g.px(cx+a,92+b,CRE_[3]) for a in range(0,9) for b in (0,1)]
        for y in range(48,by-4): c0=cx+2.4*math.sin(y/19); w=1.6+(y-48)/90*2; [g.px(round(c0+e),y,ramp(NOG,.2+.16*(e+w)+r(.06))) for e in range(-4,5) if abs(e)<=w]
        G_=[]
        for i in range(15):
            a=math.radians(-172+i*164/14+random.uniform(-6,6)); L=random.uniform(28,46); y0=70-random.uniform(0,22)
            for q in range(int(L)): t=q/L; x,y=cx+math.cos(a)*q,y0+math.sin(a)*q*.92+6*t*t; g.px(round(x),round(y),NOG[2]); (q>L*.25 and q%4==0) and G_.append((x,y,a,t))
        for x,y,a,t in sorted(G_,key=lambda z:z[1]):           # hojas pinadas: raquis con foliolos a ambos lados
            for lado in (-1,1):
                aa=a+lado*random.uniform(.5,1.0); LL=random.uniform(9,15)
                for q in range(int(LL)):
                    X,Y=x+math.cos(aa)*q,y+math.sin(aa)*q*.8+.05*q*q
                    for w in (-2,-1,0,1,2):
                        if abs(w)<=2.4*math.sin(math.pi*min(1,q/LL*.85+.15)) and (q%3 or w==0): g.px(round(X-math.sin(aa)*w),round(Y+math.cos(aa)*w),ramp(ks,.14+.010*(X-cx+40)*.5+.004*(Y-20)+(.22 if w==0 else 0)+(-.10 if lado<0 else .08)+r(.09)))
        return g,by,(cx-18,cx+18,12)
    def jardinera():                                           # jardinera de ladrillo pintado con arbustos y calas
        g=Fa(132,70,5); by=62; suelo(g,5,126,by-1,5,120)
        for i in range(17): x=12+i*6.6; mancha(g,x,30+4*math.sin(i*1.7),10,10,lambda a,s=i:.84+.16*math.sin(a*7+s)+.06*math.sin(a*13),VER if i%3 else ['e8f49a','b4d054','7ea032','546e20','34460f'],a=.30)
        for i in range(8): x=16+i*14; linea(g,x,32,x+2,20,VER[2]); mancha(g,x+2,17,3.4,4.6,lambda a:1-.35*(math.sin(a)>.5),['ffffff','f4f4ec','d4d8c8','a0a890'],a=.15); g.px(x+2,17,ORO[1]); g.px(x+2,18,ORO[2])
        for y in range(38,by):
            for x in range(4,128): q=(y-38)//6; u=(x+(q%2)*8)%16; g.px(x,y,ramp(SAL,.30+.10*((x+(q%2)*8)//16*7%5)/5+.10*(x-4)/124+(.34 if u==0 or (y-38)%6==5 else 0)+r(.04)))
        g.R(2,36,129,38,BLN[0]); g.R(2,39,129,39,BLN[3]); return g,by,(4,127,16)
    def escano():                                              # banca de madera barnizada del hall
        g=Fa(86,50,6); by=45; suelo(g,6,80,by-1,4,120); ba=['f0a070','c06a40','944424','662a14','401808','280e04']
        for x in (8,72): vetas(g,x,20,x+6,by-1,ba,20,.3,0) if 0 else g.G(x,18,x+6,by-1,ba,.25,.3,.3); g.px(x,18,ba[0])
        for y0,h in ((4,5),(12,5),(25,6)):
            for y in range(h): [g.px(x,y0+y+round(.8*math.sin(x/84*math.pi)),ramp(ba,.12+.11*y+.09*math.sin(x*.17+y0)+.05*math.sin(x*.5)+r(.04))) for x in range(5,82)]
            [g.px(x,y0+1,'ffe0c0') for x in range(12,30)]
        g.R(8,34,78,37,ba[3]); return g,by,(6,79,12)
    def basureros():
        g=Fa(60,48,3); by=42; suelo(g,4,54,by-1,3,115)
        for i,k in enumerate((VER,AZU,ORO)):
            x=5+i*18
            for y in range(10,by): w=7.4-(y-10)*.05; [g.px(round(x+7+e),y,ramp(k,.14+.045*(e+w)+(.12 if y%9==0 else 0)+r(.03))) for e in range(-8,9) if abs(e)<=w]
            mancha(g,x+7,10,8.4,4.6,lambda a:1-.3*(math.sin(a)>.2),k,a=.16); g.R(x+3,14,x+11,16,NEG[3]); g.R(x+4,22,x+10,28,'ffffff'); g.px(x+7,25,k[3])
        return g,by,(5,56,8)
    for n,t in (('muro_hall_izq',murete(1)),('muro_hall_der',murete(0)),('cipres',ciprés()),('arbol_claro',arbolito(4,1)),('arbol_joven',arbolito(9,0)),('jardinera',jardinera()),('escano',escano()),('banca',banca_plaza()),('basureros',basureros()),('mastil_chile',mastil(1))): S.pieza(n,t)
    S.pon('cipres',38,YM+134); S.pon('arbol_claro',408,YM+156); S.pon('arbol_claro',636,YM+272); S.pon('arbol_joven',216,YM+146); S.pon('jardinera',196,YM+62); S.pon('jardinera',410,YM+62); S.pon('mastil_chile',318,YM+128); S.pon('banca',196,YM+232); S.pon('banca',528,YM+236)
    S.pon('muro_hall_izq',8,HY+8); S.pon('muro_hall_der',W-208,HY+8); S.pon('escano',W-104,HY+52); S.pon('escano',22,HY+52); S.pon('basureros',118,HY+44)
    S.gente('profesora',360,YM+210); S.punto('profesora',360,YM+210,'Aquí se estudia, se conversa y se despierta. En ese orden... casi siempre.','Hablar'); S.gente('profesor_taller',596,HY+70); S.punto('profesor',596,HY+70,'¿Viene a la inspectoría? Entonces algo hizo.','Hablar')
    S.punto('inspectoria',116,HY+20,'SUBDIRECCIÓN · INSPECTORÍA. La puerta más temida del liceo.','Mirar'); S.punto('direccion',W-118,HY+20,'DIRECCIÓN · UNIDAD TÉCNICA PEDAGÓGICA · SECRETARÍA','Mirar'); S.punto('mural',250,YM+40,'El mural de las olas lo pintaron los propios estudiantes.','Mirar',40); S.punto('paneles',480,YM+40,'En el techo hay paneles solares: aquí hasta la luz se estudia.','Mirar')
    S.escalera(EX-32,YM+20,'liceo_p2','Subir al segundo piso',(EX-32,YM+40),30,'escala'); S.escalera(404,YM+18,'liceo_cancha','Ir a la cancha',(404,YM+40),26,'cancha')
    for i,(x,y) in enumerate(((33,YM+18),(281,YM+18),(717,YM+dy(717)+20))): S.escalera(x,y,'liceo_sala','Entrar a la sala',(x,y+20),24,f'sala{i+1}','puerta')
    S.guarda(Q+'40_liceo.png')
if __name__=='__main__': liceo()
