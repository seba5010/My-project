# Zapateria El Callo, fiel a las dos fotos del interior: muro gris, collage deportivo, pared de zapatillas en repisas transparentes, botas y carteras en muebles blancos,
# pisos rojos de base metalica, rieles con focos y ceramica gris oscura. Marcas y letreros inventados. Arriba (dos pisos por fuera): bodega de cajas y taller de compostura, inventado.
from liceo2 import *
from piezas_fotos import tablones,ROBL
GRU=['c4c2bc','acaaa4','94928c','78766f','5c5a54','403e3a']; LAC=['ffffff','f4f1ea','e2ddd2','c6bfb2','9c9486','6e675b']; CER=['7c7e82','65676c','515358','3e4045','2c2e32','1c1d20']
MAR=['c08a5a','96643a','6e4424','4a2c16','2e1a0c']; NGR=['6a6660','464340','2e2c2a','1a1918','0c0b0b']; GAM=['e0b888','c0905c','96683c','6a4626','442a14']; COLZ=(ROJ,AZU,VER,NAR,'lila','rosa',BLA,NGR,ORO,'turq')
def zapatilla(f,x,y,n,m=1):                                    # zapatilla de lado: suela gruesa, capellada, franja, cordones y talon
    k=P(COLZ[(n*7+3)%10]); k2=P(COLZ[(n*3+1)%10]); s=BLA if n%4!=2 else k2; H=(6,7,7,6,6,6,7,8,8,7,6,5,5,4,4,3,2)
    if n%5==4: H=tuple(h+(3 if i<8 else 1 if i<10 else 0) for i,h in enumerate(H))              # caña alta
    for i in range(17):
        X=x+(i if m>0 else 16-i)
        for j in range(H[i]):
            t=.18+.045*(H[i]-j)*-1+.30+.02*i*(-1 if m>0 else 1)*.5; q=k
            if 5<=i<=9 and (i-j)%4==0 and n%3!=1 or n%3==1 and 4<=i<=11 and j==2: q=k2; t=.15
            if i<2: q=k2
            if i>13: t-=.08
            f.px(X,y-2-j,ramp(q,min(.95,max(.02,t+.05*j*-1+.12)) if j<H[i]-1 else .05))
        if 8<=i<=12 and i%2==0: f.px(X,y-1-H[i],BLA[0])
        f.px(X,y-1,ramp(s,.05+.02*i)); f.px(X,y,ramp(s,.55+.02*i) if i not in(0,16) else s[2])
    f.px(x+(4 if m>0 else 12),y-H[4]-1,k[3] if len(k)>3 else k[-1]); return 20
def bota(f,x,y,n,alto=0):                                      # bota de cuero: caña, doblez, hebilla, taco y punta redonda
    ks=(MAR,NGR,GAM,NGR,MAR)[n%5]; h=alto or (13,16,11,20,15)[n%5]
    for j in range(h):
        w=7.4-(.6 if j<3 else 0)+(.7*math.sin(j/h*3)); [f.px(x+i,y-3-j,ramp(ks,.10+.075*i+(.14 if j in(2,h-4) else 0)+(-.10 if i==1 else 0)+r(.05))) for i in range(round(w))]
    for i in range(14):
        e=5-(max(0,i-9)**2)*.22-(1 if i>6 else 0); [f.px(x+i,y-2-j,ramp(ks,.16+.03*i+.05*(4-j)*(1 if i>7 else .4)+(-.16 if j>=round(e)-1 and 7<i<12 else 0)+r(.04))) for j in range(max(1,round(e)))]
        f.px(x+i,y-1,ks[-1]) if not 5<=i<=6 else None; (i<5 or i>8) and f.px(x+i,y,ks[-1])
    if n%2==0: f.R(x,y-6,x+7,y-5,ks[-2]); f.R(x+3,y-7,x+5,y-5,ORO[1]); f.px(x+4,y-6,ks[-1])
    else: [f.px(x+7+(j%2),y-5-j,BLA[2]) for j in range(0,h-4,2)]
    if n%5 in(0,4): [f.px(x+i,y-2-h+(i%2),CRE[1]) for i in range(-0,8)]; [f.px(x+i,y-1-h,CRE[2]) for i in range(8)]
    return 17
def cartera(f,x,y,n):
    ks=(NGR,MAR,GAM,TER_)[n%4]; w,h=(20,18,22,17)[n%4],(12,14,11,13)[n%4]
    for j in range(h):
        a=round(1.6*math.sin((h-j)/h*2.2)); [f.px(x+i,y-j,ramp(ks,.14+.35*i/w+(.16 if j==h-4 else 0)+(-.12 if j>h-4 else 0)+(.18 if i in(a,w-1-a) else 0)+r(.05))) for i in range(a,w-a)]
    for t in range(0,181,7): q=math.radians(t); f.px(round(x+w/2+(w*.28)*math.cos(q)),round(y-h-6*math.sin(q)),ks[2]); f.px(round(x+w/2+(w*.28)*math.cos(q)),round(y-h+1-6*math.sin(q)),ks[0])
    f.R(x+w//2-1,y-h+3,x+w//2+1,y-h+5,ORO[1]); n%3==0 and f.R(x+w-5,y-h+2,x+w-3,y-h+6,'ffffff'); return w+5
TER_=['e08a72','c05a48','9c3a32','782624','541818']
def cajaz(f,x,y,n,w=18):                                       # caja de zapatos con tapa y etiqueta
    ks=P(('naranja',ROJ,BLA,AZU,'crema',NGR,VER)[n%7]); f.G(x,y-9,x+w-1,y,ks,.22,.25,.25); f.R(x-1,y-10,x+w,y-7,ks[1]); f.R(x-1,y-10,x+w,y-10,ks[0]); f.R(x-1,y-6,x+w,y-6,ks[-2]); f.R(x+3,y-5,x+9,y-1,'ffffff'); f.R(x+4,y-4,x+8,y-4,NEG[1]); f.R(x+4,y-2,x+6,y-2,NEG[1]); return w+1
def foto(f,x0,y0,x1,y1,n):                                     # fotos del collage: paisajes y calzado, sin gente
    w,h=x1-x0,y1-y0
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            u,v=(x-x0)/w,(y-y0)/h
            if n==0: k=ramp(['ffe0a0','f8a850','c85a38'],v/.55) if v<.55+.04*math.sin(u*9) else ramp(['6a4a3a','4a3028','2a1a18'],.2+(v-.55)+.3*math.sin(x*.6+y)*.4+r(.1))                         # otono
            elif n==1: c1=.45+.14*math.sin(u*5+1)+.05*math.sin(u*17); k=ramp(['4a90d0','94c8ec','dceef4'],v/c1) if v<c1 else ramp(['c8906a','94583e','5a3428'],(v-c1)*1.6+.2*math.sin(x*.5+y*.4)+r(.08))  # cerros
            elif n==2: k=ramp(['8ccaf0','d8f0f8'],v*2) if v<.42 else ramp(['5ac0d8','2a86b0','1a5a88'],(v-.42)*1.7+.25*math.sin(y*1.7+3*math.sin(x*.15))**2+r(.04))                                    # mar
            elif n==3: c1=abs(u-.5)<.05+.42*max(0,v-.4); k=ramp(['7ab8e0','c4e0ec'],v*2.4) if v<.4 else (ORO[1] if abs(u-.5)<.012+.03*(v-.4) and int(v*13)%2 else ramp(CER,.3+r(.05))) if c1 else ramp(['b08a5a','7a5a36','4c3820'],.2+v*.5+r(.12))   # camino
            elif n==4: k=ramp(['9cc86a','5c9040','34602c','1c3c1e'],.35+.35*math.sin(x*.4+2*math.sin(y*.3))+r(.12)) if v<.6 else ramp(['c8a070','946a42','5c3e26'],.2+v*.4+r(.10))                             # sendero
            else: k=ramp(['3c4c74','6a5a80','e08a6a','ffd08a'],v*1.4) if v<.68 else ramp(['2a2c40','181a2a'],v-.5+r(.1))                                                                                 # atardecer
            f.px(x,y,k)
    if n in(4,0): zapatilla(f,x0+w//2-8,y1-4,n+5)
    if n==5:
        for a in range(0,360,3): q=math.radians(a); [f.px(round(x0+w*c0+w*.15*math.cos(q)),round(y0+h*.70+w*.15*math.sin(q)),NEG[2]) for c0 in (.3,.7) if y0<round(y0+h*.70+w*.15*math.sin(q))<y1]
        [linea(f,round(x0+w*a),round(y0+h*b),round(x0+w*c_),round(y0+h*d),NEG[2]) for a,b,c_,d in ((.3,.7,.42,.42),(.42,.42,.62,.42),(.62,.42,.7,.7),(.42,.42,.5,.7),(.5,.7,.62,.42),(.38,.36,.46,.36),(.6,.36,.66,.34),(.3,.7,.5,.7))]
def riel(f,x0,x1,y,paso,YM):                                   # riel de focos blancos y sus conos de luz
    f.R(x0,y,x1,y+2,LAC[1]); f.R(x0,y+3,x1,y+3,GRU[4])
    for x in range(x0+paso//2,x1,paso):
        for Y in range(y+14,YM):
            for X in range(x-46,x+47):
                d=abs(X-x-(Y-y)*.05)/(9+(Y-y)*.34)
                if d<1 and 8<X<f.im.size[0]-8: f.mul(X,Y,1+.17*(1-d*d)*(1-(Y-y)/(YM-y)*.6))
    for x in range(x0+paso//2,x1,paso): f.R(x-1,y+3,x+1,y+5,GRU[3]); mancha(f,x,y+10,5.4,4.8,lambda a:1+.06*math.sin(a),LAC,a=.08); mancha(f,x+1,y+13,3.6,2.2,lambda a:1,['ffffff','fff2b0','ffcf5a'],a=.05)
def ceramica(f,W,H,YM,ks=CER):
    for y in range(YM,H-15):
        for x in range(8,W-8):
            u,v=(x-8)//36,(y-YM)//28; a,b=(x-8)%36,(y-YM)%28; f.px(x,y,ramp(ks,.30+.05*math.sin(u*3.7+v*5.1)+.05*math.sin(x*.05+y*.11)+.04*math.sin((x+y)*.31)*math.sin(y*.13)+(.34 if a==0 or b==0 else -.12 if a==1 or b==1 else 0)+r(.035)))
    [f.mul(x,YM+j,.55+.055*j) for x in range(8,W-8) for j in range(8)]
def subida(f,ex,ez,YM,t,sube=1):
    f.R(ex-5,40,ez+5,YM-1,GRU[4]); f.G(ex-4,41,ez+4,YM-1,LAC,.14,.3,.3)
    for y in range(46,YM):
        for x in range(ex,ez+1): f.px(x,y,ramp(['8a8680','64615c','46443f','2e2c29'],.10+.55*((y-46)/(YM-46) if not sube else 1-(y-46)/(YM-46))+r(.04)))
    n=9
    for q in range(n):
        y=YM-6-q*9; a=ex+2+q*2; f.G(a,y-4,ez-2-q*2,y-1,PINO,.02+.05*q,.1,.2); f.R(a,y-1,ez-2-q*2,y-1,NOG[3]); f.G(a,y,ez-2-q*2,y+4,LAC,.30+.05*q,.1,.1)
    for s_,x0 in ((1,ex+1),(-1,ez-1)): linea(f,x0,YM-36,x0+s_*20,YM-104,MET[0],2); [linea(f,x0+s_*q*3,YM-34-q*11,x0+s_*q*3,YM-6-q*9,MET[3]) for q in range(7)]
    m=(ex+ez)//2; a=f.ancho(t,L3)//2; f.R(m-a-6,26,m+a+6,38,ROJ[4]); f.G(m-a-5,27,m+a+5,37,ROJ,.30,.2,.3); f.txt(t,m-a,30,'ffffff',None,L3)
def tienda_():
    random.seed(22); W,H,YM=672,448,176; S=Salon('zapateria_callo','Zapatería El Callo',W,H); f=Fa(W,H,22)
    for y in range(8,YM):
        for x in range(8,W-8): f.px(x,y,ramp(GRU,.16+.10*(x-8)/W+.14*(y-8)/YM+.03*math.sin(x*.04+y*.03)+r(.022)))
    for x in range(W): [f.px(x,y,ramp(GRU,.55+.03*y+r(.02))) for y in range(8)]; [f.px(x,8+j,ramp(LAC,.25+.14*j)) for j in range(4)]
    for x in range(8,W-8): [f.px(x,YM-7+j,ramp(CER,.25+.07*j+r(.02))) for j in range(7)]; f.px(x,YM-8,GRU[1])
    subida(f,24,92,YM,'TALLER')
    # collage deportivo
    x0,x1=122,470; T=[(0,0,46,24,0),(46,0,96,24,1),(96,0,158,38,5),(158,0,190,24,4),(190,0,226,50,2),(226,0,268,28,1),(268,0,306,24,3),(306,0,348,50,0),(0,24,30,50,2),(30,24,96,50,3),(96,38,126,50,4),(126,38,158,50,2),(158,24,190,50,0),(226,28,268,50,2),(268,24,306,50,5)]
    f.R(x0-2,24,x1+2,78,GRU[5]); [foto(f,x0+a,26+b,x0+c_-1,26+d-1,n) for a,b,c_,d,n in T]; [f.mul(x,79+j,.72+.09*j) for x in range(x0,x1+3) for j in range(3)]
    # pared de zapatillas: cuatro paneles con cabecera blanca
    M=('TROTE','CUMBRE','RAYO','CHUNCHO')
    for p in range(4):
        a=x0+p*88; f.R(a,84,a+84,YM-8,CER[2]); [f.px(x,y,ramp(CER,.28+.12*(y-84)/84+(.2 if (y-84)%6==0 else 0)+r(.02))) for x in range(a+2,a+83) for y in range(95,YM-8)]
        f.G(a,84,a+84,94,LAC,.05,.15,.25); f.txt(M[p],a+42-f.ancho(M[p],L3)//2,87,('c22430','1f5fa8','d8801a','2c7a3a')[p],None,L3); f.R(a,84,a+1,YM-8,MET[1]); f.R(a+83,84,a+84,YM-8,MET[4])
        for fi in range(5):
            y=108+fi*14; [zapatilla(f,a+4+q*20,y,p*13+fi*5+q*3+fi*q) for q in range(4)]; f.R(a+2,y+1,a+82,y+1,'d8e8f0'); [f.px(x,y+2,mez(f.P[x,y+2],(20,20,24,255),.45)) for x in range(a+2,a+83)]
            if (fi+p)%3==0: q=(fi*3+p)%4; f.R(a+6+q*20,y+1,a+16+q*20,y+4,ROJ[1]); f.R(a+8+q*20,y+2,a+14+q*20,y+2,'ffffff')
    # muro de carteras y botas
    a,b=486,656; f.G(a,84,b,YM-8,LAC,.12,.2,.2)
    for y0,y1 in ((88,112),(116,138),(142,165)): f.R(a+4,y0,b-4,y1,GRU[4]); [f.px(x,y,ramp(GRU,.40+.4*(y-y0)/24+.1*(x-a)/170+r(.02))) for x in range(a+4,b-3) for y in range(y0,y1+1)]; [f.mul(x,y0+j,.6+.08*j) for x in range(a+4,b-3) for j in range(5)]; f.R(a+2,y1+1,b-2,y1+2,LAC[0]); f.R(a+2,y1+3,b-2,y1+3,LAC[4])
    x=a+9
    for q in range(6): x+=bota(f,x,112,q,18-(q%3)*3) if q%2 else cartera(f,x,112,q)+3
    x=a+8
    for q in range(9): x+=bota(f,x,138,q+1,(13,15,11)[q%3])+1
    x=a+8
    for q in range(9): x+=bota(f,x,165,q*2+1,(15,12,14)[q%3])+1
    X=(a+b)//2; f.R(X-26,24,X+26,78,LAC[3]); f.R(X-25,25,X+25,77,LAC[0]); foto(f,X-22,28,X+22,66,1); bota(f,X-7,65,0,24); f.txt('PASO FIRME',X-f.ancho('PASO FIRME',L3)//2,69,'c22430',None,L3)
    f.R(104,60,114,132,ROJ[4]); f.G(103,58,113,130,ROJ,.2,.3,.3); [f.txt(ch,108-f.ancho(ch,L3)//2,64+i*8,'ffffff',None,L3) for i,ch in enumerate('OFERTA')]
    riel(f,110,W-14,13,58,YM); oscuro(f,8,W-9,12,6,.75)
    ceramica(f,W,H,YM)
    for x in range(120,W-20,58): [f.px(X_,Y,mez(f.P[X_,Y],(255,240,210,255),.16*(1-((X_-x)/22)**2-((Y-YM-34)/11)**2))) for X_ in range(x-22,x+23) for Y in range(YM+23,YM+46) if ((X_-x)/22)**2+((Y-YM-34)/11)**2<1 and 8<X_<W-8]
    for y in range(H-120,H-15):                                 # sol que entra por las vitrinas
        for x in range(8,W-8): (40<x+(H-y)*.3<220 or 440<x+(H-y)*.3<640) and int(x+(H-y)*.3)%60>3 and f.mul(x,y,1+.22*(y-H+120)/105)
    bordes(f,GRU[1:],0,16,LAC[1])
    CX=W//2
    for a,b in ((40,250),(422,632)):                           # vitrinas a la calle vistas desde arriba, con zapatos
        f.R(a,H-15,b,H-1,NEG[2]); f.G(a+2,H-13,b-2,H-8,['f4fbfd','d0e8f0','a4ccd8'],.1,.2,.3); [f.R(x,H-15,x+1,H-6,NEG[1]) for x in range(a,b,42)]; f.R(a,H-6,b,H-1,ROJ[2])
    portal(f,CX,ROJ); felpudo(f,CX,'PASE NOMAS',ROJ); S.fondo(f)
    def isla(w,s,cart=None):                                    # mueble blanco lacado con dos repisas de botas y zapatillas encima
        g=Fa(w+14,92,s); by=86; suelo(g,8,w+8,by-1,5,125); g.G(6,28,w+7,by,LAC,.16,.22,.22); g.R(4,24,w+9,30,LAC[0]); g.R(4,31,w+9,31,LAC[3]); g.R(4,32,w+9,32,LAC[4]); [g.px(x,26,'ffffff') for x in range(6,w+8)]
        for y0,y1 in ((36,56),(60,80)): g.R(14,y0,w-1,y1,CER[4]); [g.px(x,y,ramp(CER,.45+.35*(y1-y)/20+r(.03))) for x in range(14,w) for y in range(y0,y1+1)]; g.R(12,y1+1,w+1,y1+2,LAC[0]); g.R(12,y1+3,w+1,y1+3,LAC[4])
        for y1,o in ((56,s),(80,s+3)):
            x=17; q=0
            while x+14<w: x+=bota(g,x,y1,q+o,(14,12,16)[(q+o)%3])+(2 if q%2 else 5); q+=1
        x=10; q=0
        while x+17<w+4: 
            if cart and abs(x+8-w//2)<26: x+=6; continue
            zapatilla(g,x,24,q*3+s); x+=23; q+=1
        g.R(8,34,9,by-3,GRU[2]); g.R(w+3,34,w+4,by-3,GRU[2]); g.R(6,by-3,w+7,by,GRU[3])
        if cart: X=w//2+6; g.R(X-19,2,X+19,23,ROJ[4]); g.G(X-18,3,X+18,22,ROJ,.2,.25,.3); g.txt(cart,X-g.ancho(cart,L3)//2,6,'ffffff',None,L3); g.txt('9990',X-g.ancho('9990',L3)//2,14,'ffe27a',None,L3)
        return g,by,(6,w+8,26)
    def piso_rojo():                                            # banqueta roja acolchada con base metalica cuadrada
        g=Fa(62,46,5); by=40; suelo(g,8,54,by-1,4,125)
        for x in (9,49): g.G(x,22,x+4,by,MET,.2,.4,.3)
        g.R(9,by-3,53,by-1,MET[2]); g.R(9,by-3,53,by-3,MET[0]); g.R(14,24,48,25,MET[4])
        for y in range(6,22): a=2 if y in(6,21) else 1 if y in(7,20) else 0; [g.px(x,y,ramp(ROJ,(.10+.012*(y-6)+.003*(x-7) if y<17 else .55+.04*(y-17))+.05*math.sin(x*.25+y*.5)+r(.03))) for x in range(6+a,57-a)]
        [linea(g,31,11,31+a,11+b,ROJ[3]) for a,b in ((-9,-2),(8,3),(-6,4),(10,-3))]; mancha(g,31,11,2,1.6,lambda a:1,ROJ[2:],a=.2); g.R(8,17,54,17,ROJ[3]); return g,by,(7,55,16)
    def caja_():                                                # meson de caja blanco con franja roja y bolsas
        g=Fa(150,84,7); by=78; suelo(g,7,142,by-1,5,125); g.G(5,34,144,by,LAC,.14,.2,.3); g.R(3,30,146,37,LAC[0]); g.R(3,38,146,38,LAC[4]); g.G(6,50,143,62,ROJ,.2,.25,.3); g.txt('EL CALLO',74-g.ancho('EL CALLO',L5)//2,53,'ffffff',ROJ[4],L5); g.R(5,by-4,144,by,CER[3])
        g.G(92,12,120,29,NEG,.2,.3,.3); g.G(94,14,118,26,['d8f4ff','6ab4e0','2a6aa0'],.1,.4,.4); g.R(103,30,109,33,NEG[2]); g.G(124,24,138,33,NEG,.25,.3,.3); g.R(126,26,136,28,'8ce0a8'); [g.px(127+q%4*3,30+q//4*2,GRI_[1]) for q in range(8)]
        for q,k in enumerate((ROJ,BLA)): x=12+q*20; g.G(x,14+q*2,x+16,32,k,.2,.3,.3); [g.px(x+4+j,12+q*2-(1 if 0<j<8 else 0),k[3]) for j in range(9)]; g.txt('C',x+7,20+q*2,'ffffff' if q==0 else 'c22430',None,L3)
        zapatilla(g,58,31,6); return g,by,(5,145,30)
    def espejo():
        g=Fa(46,96,4); by=90; suelo(g,8,38,by-1,4,120); [linea(g,x,60,x+(-4 if x<23 else 4),by-1,MET[2],2) for x in (12,34)]; mancha(g,23,40,16,36,lambda a:1-.03*math.cos(a*4),MET,a=.15)
        [g.px(x,y,ramp(['f4fcff','cde4ee','98bccc'],.12+.012*(x-9)+.006*(y-10)+(-.14 if (x+y)%31<6 else 0))) for x in range(9,38) for y in range(6,75) if ((x-23)/13.4)**2+((y-40)/33)**2<1]; return g,by,(9,37,12)
    for n,t in (('isla_a',isla(112,3,'ESTE PAR')),('isla_b',isla(112,6)),('isla_c',isla(112,10,'EL OTRO')),('piso',piso_rojo()),('caja',caja_()),('espejo',espejo()),('verde',cinta(5,LAC)),('gomero',gomero(4,106))): S.pieza(n,t)
    S.pon('isla_a',44,YM+110); S.pon('isla_b',188,YM+110); S.pon('caja',486,YM+92); S.pon('isla_c',44,YM+212); S.pon('isla_b',188,YM+212); S.pon('piso',356,YM+92); S.pon('piso',416,YM+176); S.pon('piso',356,YM+176); S.pon('espejo',420,YM+46); S.pon('gomero',568,H-36); S.pon('verde',8,H-24)
    S.gente('garzon_joven',560,YM+52); S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,CX-22,H); S.muro(CX+22,H-18,W,H); S.ent=(CX,H-44); S.sal=(CX-22,H-14,CX+22,H)
    S.escalera(58,YM+12,'zapateria_callo_p2','Subir al taller',(58,YM+40),28,'escala','escala')
    S.punto('caja',560,YM+110,'Si le aprieta, es porque es de los buenos. Con el tiempo cede... el pie.','Hablar',40); S.punto('zapatillas',296,YM+14,'Cuatro paredes de zapatillas y ninguna de su número.','Mirar',40); S.punto('espejo',442,YM+62,'De la rodilla para abajo se ve estupendo.','Mirar',28); S.punto('oferta',106,YM+126,'Este par: 9.990. El otro se vende aparte.','Mirar',36)
    S.guarda(Q+'22_zapateria_callo.png')
def taller():
    random.seed(23); W,H,YM=576,416,152; S=Salon('zapateria_callo_p2','Zapatería El Callo: bodega y taller',W,H); f=Fa(W,H,23); DUR=['f8d8c0','f0bc9c','dc9c7a','b87858','8c543c','5c3424']
    for y in range(8,YM):                                       # muro durazno como el segundo piso por fuera, con zocalo mostaza
        for x in range(8,W-8): f.px(x,y,ramp(DUR,.12+.10*(x-8)/W+.12*(y-8)/YM+.04*math.sin(x*.05+y*.04)+.02*math.sin(x*.9+2*math.sin(y*.7))+r(.03)) if y<112 else ramp(ORO,.36+.14*(y-112)/40+.03*math.sin(x*.4+y*.2)+r(.035)))
    for x in range(8,W-8): [f.px(x,109+j,ramp(LAC,.1+.25*j)) for j in range(3)]; [f.px(x,YM-7+j,ramp(NOG,.4+.07*j)) for j in range(7)]; [f.px(x,8+j,ramp(NOG,.3+.07*j)) for j in range(6)]
    for x in range(W): [f.px(x,y,ramp(ORO,.55+.05*y+r(.03))) for y in range(8)]
    oscuro(f,8,W-9,14,9,.74); subida(f,24,88,YM,'TIENDA',0)
    for x0 in (112,232):                                         # ventana apaisada de vidrio oscuro
        f.R(x0-3,30,x0+99,72,NEG[2]); f.R(x0-3,30,x0+99,30,NEG[0])
        for y in range(33,70):
            for x in range(x0,x0+97): v=(y-33)/37; c1=.5+.10*math.sin(x*.05+x0)+.03*math.sin(x*.2); f.px(x,y,ramp(['74b4dc','b4dcf0','e4f4f8'],v/c1) if v<c1 else ramp(['d8a07c','a06a4c','6c4230'],.2+(v-c1)*1.3+.12*math.sin(x*.4+y*.3)+r(.05)))
        [f.R(x0+q*32,33,x0+q*32+1,70,NEG[1]) for q in range(4)]; [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.18)) for x in range(x0,x0+97) for y in range(33,70) if (x+y)%50<6]; f.R(x0-6,73,x0+102,75,LAC[0]); f.R(x0-6,76,x0+102,76,DUR[5])
    # tablero de herramientas y hormas colgadas
    x0,x1=352,470; f.R(x0-3,26,x1+3,102,NOG[4]); [f.px(x,y,ramp(PINO,.28+.06*math.sin(y*.5+1.5*math.sin(x*.06))+(.3 if (x-x0)%9==4 and (y-28)%9==4 else 0)+r(.03))) for x in range(x0,x1+1) for y in range(29,100)]
    for q in range(4): x=x0+10+q*13; f.R(x,36,x+2,54,NOG[1 if q%2 else 0]); f.R(x,36,x,54,NOG[0]); (f.G(x-3,54,x+5,60,ACE,.2,.4,.3) if q<2 else [f.px(x+1,54+j,ACE[1]) for j in range(11)])
    for s_ in (-1,1): linea(f,x0+70,36,x0+70+s_*5,50,ACE[1],2); mancha(f,x0+70+s_*7,54,4,4,lambda a:1,ROJ,a=.2); mancha(f,x0+70+s_*7,54,1.8,1.8,lambda a:1,PINO,a=.2)
    for q in range(3): x=x0+88+q*10; mancha(f,x,42,4,4,lambda a:1,(ROJ,NGR,ORO)[q],a=.15); f.R(x-3,40,x+3,44,(ROJ,NGR,ORO)[q][2]); f.R(x-4,38,x+4,38,PINO[1]); f.R(x-4,46,x+4,46,PINO[1])
    for q in range(6):                                          # hormas de madera
        x=x0+6+q*19; f.R(x+5,66,x+6,70,NEG[1])
        for i in range(16): e=(7,8,9,9,9,8,7,6,6,5,5,5,4,4,3,2)[i]; [f.px(x+i,86-j,ramp(ROBL if q%2 else PINO,.10+.04*i*.6+.07*(9-j)*.5+(.2 if j==0 else 0)+r(.03))) for j in range(e)]
        f.R(x,72,x+5,78,(ROBL if q%2 else PINO)[1]); f.txt(str(36+q),x+4,91,NOG[4],None,L3)
    for q,(k,l) in enumerate(((MAR,54),(NGR,44),(ROJ,60),(GAM,48))):                                            # cueros colgados
        x=488+q*19; f.R(x+3,24,x+12,27,MET[2])
        for y in range(27,27+l):
            t=(y-27)/l; a=1.6*math.sin(t*9+q); w=14+1.5*math.sin(t*6+q*2)-(4*max(0,t-.8)*5*.6); [f.px(round(x+a+i),y,ramp(k,.16+.03*i+.14*math.sin(i*.8+t*3)+r(.04))) for i in range(round(w))]
    f.R(484,24,W-14,25,MET[1])
    tablones(f,8,W-8,YM,H-15,['c09468','a67a50','8a603c','6c482c','4c301c','321e10'],18,5); [f.mul(x,YM+j,.55+.055*j) for x in range(8,W-8) for j in range(8)]
    for x0 in (112,232):
        for y in range(YM+6,YM+120):
            for x in range(8,W-8): u=x-(y-YM)*.4-x0; 0<u<97 and u%32>2 and f.mul(x,y,(1.17,1.13,1.03))
    for _ in range(80): x,y=round(random.gauss(400,46)),round(random.gauss(YM+112,14)); k=random.choice((MAR,NGR,ROJ,GAM)); 8<x<W-20 and YM+60<y<H-20 and (linea(f,x,y,x+random.randint(-3,4),y+random.randint(0,2),k[1]))    # recortes de cuero
    bordes(f,ORO[2:]+['3a2208'],0,16,LAC[1])
    S.fondo(f)
    def rack(s):                                                # estante metalico repleto de cajas de zapatos
        g=Fa(130,138,s); by=132; suelo(g,5,124,by-1,5,125); g.R(8,14,121,by-6,NEG[3])
        for q in range(4):
            y=38+q*29
            for z in range(2):
                x=10+random.randint(0,4)
                while x<104:
                    if random.random()<.10: x+=19; continue
                    cajaz(g,x,y-1-z*10,random.randint(0,30)); x+=19+random.randint(0,1)
            g.R(4,y,125,y+3,MET[0]); g.R(4,y+3,125,y+4,MET[4])
        for x in (3,122): [g.px(x+i,y,ramp(MET,.15+.2*i) if y%9 else NEG[3]) for y in range(6,by) for i in range(5)]
        cajaz(g,20,13,s); cajaz(g,40,13,s+2); cajaz(g,30,3+0,s+4) if 0 else None; return g,by,(3,127,18)
    def banco():                                                # banco del maestro: morsa con zapato, maquina de coser, tarros y clavos
        g=Fa(188,104,9); by=98; suelo(g,8,180,by-1,6,125); [g.G(x,52,x+8,by,NOG,.2,.3,.3) for x in (8,170)]; g.R(16,82,170,86,NOG[2]); g.R(16,87,170,87,NOG[4]); vetas(g,3,42,184,54,NOG,8,.1); g.R(3,42,184,42,NOG[0]); g.R(3,55,184,58,NOG[3]); g.R(3,58,184,58,NOG[5])
        for q in range(7): cajaz(g,20+q*20,81,q*3+1,17)
        g.G(18,30,58,41,NGR,.15,.3,.4); g.G(46,16,58,31,NGR,.1,.3,.3); g.G(20,14,56,21,NGR,.05,.3,.3); g.R(24,21,27,36,ACE[1]); g.R(25,36,25,40,ACE[0]); g.R(24,16,50,17,ORO[1]); mancha(g,61,24,6,6,lambda a:1,NGR,a=.1); [g.px(round(61+4*math.cos(a)),round(24+4*math.sin(a)),ACE[1]) for a in [i*.3 for i in range(21)]]; mancha(g,52,11,3,3,lambda a:1,ROJ,a=.1); g.R(20,41,44,43,MAR[1])
        g.G(84,38,104,43,ACE,.3,.3,.3); g.R(92,24,96,38,ACE[2]); [g.px(86+i,23-j,ramp(MAR,.1+.03*i+.05*(8-j)+r(.03))) for i in range(24) for j in range((8,9,10,10,9,8,7,7,6,6,5,5,5,4,4,4,3,3,3,2,2,2,1,1)[i])]; g.R(86,24,109,25,NGR[2]); g.R(86,26,91,30,NGR[3])             # zapato en la horma de fierro
        for q,k in enumerate((ROJ,NGR,ORO)): x=122+q*13; g.G(x,31,x+9,41,k,.2,.4,.3); g.R(x-1,29,x+10,31,ACE[1]); g.R(x+2,35,x+7,37,'ffffff')
        linea(g,164,41,172,22,NOG[1],3); g.G(166,16,180,23,ACE,.15,.4,.3); [g.px(random.randint(112,120),random.randint(44,50),ACE[0]) for _ in range(14)]; g.R(66,45,80,51,GAM[1]); g.R(66,45,80,45,GAM[0]); return g,by,(5,183,30)
    def piso_m():
        g=Fa(38,46,2); by=40; suelo(g,6,32,by-1,4,120); [linea(g,x,16,x+d,by-1,NOG[2],3) for x,d in ((11,-3),(25,3))]; g.R(10,28,27,29,NOG[1]); mancha(g,18.5,13,14,6,lambda a:1,MAR,a=.12); mancha(g,18.5,11,12,4.4,lambda a:1,MAR,a=.05); return g,by,(6,31,10)
    def gigante():                                              # el zapato gigante de madera del letrero antiguo: boca, lengua, cordones, puntera y taco
        g=Fa(156,110,31); by=102; suelo(g,8,146,by-2,7,130); N=132
        def alto(u):
            if u<.34: return 62+5*math.cos(u/.34*math.pi)-3*math.sin(u/.34*math.pi)
            if u<.70: t=(u-.34)/.36; t=t*t*(3-2*t); return 57-26*t
            t=(u-.70)/.30; return 31*max(0,1-t**2.6)**.5+1.5*math.sin(t*math.pi)
        for i in range(N):
            u=i/(N-1); h=alto(u); x=10+i-round(2.5*math.sin(min(1,u*6)*math.pi)*0)
            for j in range(round(h)):
                fj=j/max(h,1); sx=max(0,(3-i)*.5) if j<h*.8 else 0
                if i<3 and (j<4-i or j>h-3+i): continue
                pun=u>.76-.05*math.sin(fj*3); tal=u<.17+.05*math.sin(fj*4)
                lz=.30-.22*math.sin(min(1,fj*1.15)*math.pi*.62)+.30*(1-fj)**2+.16*u*(1-fj)+.05*math.sin(j*.45+2*math.sin(i*.06))+r(.03)
                g.px(x,by-13-j,ramp(MAR if not(pun or tal) else ['a8744a','7e4f2c','5a361c','3c2211','241307'],lz))
            for q,(cu,k) in enumerate(((.17+.05*math.sin(0),0),(.76,0))): pass
        for fj in range(0,100):                                 # pespuntes de talon y puntera
            q=fj/100
            for u0,sg in ((.17,1),(.76,-1)):
                u=u0+.05*math.sin(q*(4 if sg>0 else 3))*sg; x=10+round(u*(N-1)); y=by-13-round(alto(u)*q); fj%6<4 and g.px(x+2*sg*-1,y,CRE[1]); g.px(x,y,MAR[4])
        for a in range(0,360,2):                                # boca del zapato
            for z in range(12): t=math.radians(a); X,Y=10+24+z/12*21*math.cos(t),by-76+3+z/12*5*math.sin(t); g.px(round(X),round(Y),ramp(['4a2e1a','2c190c','160b05'],.2+z*.05) if z<10 else MAR[0])
        for i in range(26): [g.px(10+38+i,by-79+round(i*.62)+j,ramp(MAR,.12+.05*j+r(.04))) for j in range(5)]                          # lengua
        for q in range(5):                                      # cordones cruzados con ojetillos
            x=60+q*7; y=by-70+q*5; linea(g,x-7,y+7,x+5,y+1,CRE[0],2); linea(g,x-5,y+1,x+3,y+7,CRE[2],2); mancha(g,x-7,y+8,2,2,lambda a:1,ORO,a=.1); mancha(g,x+6,y+4,2,2,lambda a:1,ORO,a=.1)
        for s_ in (-1,1): [g.px(round(66+s_*(8+6*math.cos(a))),round(by-74+4*math.sin(a)*1.1-2),CRE[0 if s_<0 else 1]) for a in [i*.15 for i in range(42)]]
        for i in range(N+3):                                    # suela con vira y taco
            u=i/(N+2); arr=round(4*max(0,(u-.82)/.18)**2); [g.px(9+i,by-12+j-arr,ramp(CRE if j<2 else NGR,.3+.10*j+r(.04))) for j in range(6)]; i%4<2 and g.px(9+i,by-11-arr,NOG[3])
            if u<.27: [g.px(9+i,by-6+j,ramp(NGR,.25+.08*j+(.25 if j%3==2 else 0))) for j in range(7)]
            elif u>.45: [g.px(9+i,by-6+j-arr,ramp(NGR,.45+.1*j)) for j in range(3 if u<.95 else 1)]
        t='EL CALLO'; g.txt(t,72-g.ancho(t,L5)//2,by-37,'ffd75a',NOG[5],L5); return g,by,(10,140,26)
    def torre_cajas(s,n=5):
        g=Fa(34,20+n*11,s); by=14+n*11; suelo(g,4,28,by-1,4,120); [cajaz(g,6+(q*5+s)%4-1,by-q*11,q*3+s,20) for q in range(n)]; return g,by,(5,27,12)
    for n,t in (('rack_a',rack(3)),('rack_b',rack(8)),('banco',banco()),('banquillo',piso_m()),('gigante',gigante()),('torre_a',torre_cajas(2,5)),('torre_b',torre_cajas(5,3)),('cinta',cinta(4,LAC))): S.pieza(n,t)
    S.pon('banco',326,YM+92); S.pon('banquillo',394,YM+124); S.pon('rack_a',14,H-88); S.pon('rack_b',152,H-88); S.pon('gigante',392,H-34); S.pon('torre_a',528,YM+70); S.pon('torre_b',290,H-90); S.pon('torre_b',290,YM+44); S.pon('cinta',116,YM+34)
    S.gente('maestro_zapatero',420,YM+52); S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W,H); S.ent=(56,YM+40); S.sal=(0,0,0,0)
    S.escalera(56,YM+12,'zapateria_callo','Bajar a la tienda',(56,YM+38),28,'escala','escala')
    S.punto('maestro',372,YM+118,'Media suela, tapilla y un consejo: no baile cumbia con zapato nuevo.','Hablar',40); S.punto('gigante',470,H-24,'El zapato del primer letrero. Talla 412. Nunca ha vuelto nadie a buscar el otro.','Mirar',44); S.punto('cajas',146,H-74,'Todas las tallas menos la que piden.','Mirar',44); S.punto('hormas',300,YM+20,'Desde aquí arriba se ve toda la esquina.','Mirar',30)
    S.guarda(Q+'22_zapateria_callo_p2.png')
if __name__=='__main__':
    import sys; [globals()[k]() for k in (sys.argv[1:] or ['tienda_','taller'])]
