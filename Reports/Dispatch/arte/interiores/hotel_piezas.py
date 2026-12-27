# Hotel La Siesta Larga: el segundo piso es solo la galeria con las puertas cerradas; cada pieza es su propio mapa.
from hotel_siesta import *
from vista import vista
MA=['e8b078','c88a54','a0683a','784a28','502e18','341c0e']; CU=['7a5440','543628','38221a','24140f','170c08']; GRM=['c4c6d0','9498a6','6a6e7e','484c5c']; ROS=['f8dce0','e4b4be','c48a98','946070']; MAR=['7a94cc','3e5ca4','243e7c','162a58','0e1a3a']
def ventana(f,cx,ks,YM=128,y0=30,y1=110,mh=24):                 # ventana de arco con baranda de fierro y cortinas recogidas
    x0,x1=cx-mh,cx+mh
    def vid(X,Y):
        v=(Y-y0)/(y1-y0); f.px(X,Y,ramp(['9ad4f4','d4eefa','fdf4e0'],v*1.7) if v<.42 else ramp(['b08ab0','8a6a92','6a5478'],.3+.5*math.sin(X*.13+cx)**2) if v<.52+.05*math.sin(X*.16+cx) else ramp(HOJA,.35+.12*math.sin(X*.7+Y)+r(.12)))
    for Y in range(y0-8,y1+1):
        for X in range(x0-8,x1+9):
            if den(X,Y,x0,x1,y0,y1): vid(X,Y); (abs(X-cx)<1.5 or abs(Y-54)<1.2 or (Y>54 and (Y-54)%19==0)) and f.px(X,Y,RJ[2] if X<=cx else RJ[3])
            elif den(X,Y,x0,x1,y0,y1,6): f.px(X,Y,ramp(RJ,.10+(.24 if X>cx else 0)+r(.03)))
    [(f.px(X,Y,mez(f.P[X,Y],(255,255,255),.28))) for X in range(x0+1,x1) for Y in range(y0+6,y1-22) if den(X,Y,x0,x1,y0,y1) and (X+Y)%31<5]
    for X in range(x0,x1+1): f.R(X,y1-20,X,y1-19,FIE[1]); f.R(X,y1-2,X,y1-1,FIE[2]); X%6==1 and f.R(X,y1-20,X,y1,FIE[2])
    for q in range(3): X=x0+9+q*15; [f.px(round(X+(1+a/90)*math.cos(math.radians(a))),round(y1-10+(1+a/90)*math.sin(math.radians(a))),FIE[1]) for a in range(0,450,10)]
    f.R(x0-32,24,x1+32,26,ORO[3]); f.R(x0-32,24,x1+32,24,ORO[1]); [mancha(f,x,25,3.4,3.4,lambda a:1,ORO) for x in (x0-33,x1+33)]
    for s in (-1,1):
        for Y in range(27,YM-4):
            t=(Y-27)/(YM-31); w=22-13*math.sin(min(1,t/.62)*math.pi/2)**2 if t<.62 else 9+9*((t-.62)/.38)**.7; bx=x0-28 if s<0 else x1+28
            for i in range(int(w)): X=bx+i if s<0 else bx-i; f.px(X,Y,ramp(ks,.10+.42*abs(math.sin(i*(.75+.3*math.sin(t*3))+t*1.2))+.10*t+(.10 if s>0 else 0)+r(.03)))
        X=(x0-24 if s<0 else x1+24); Y=27+round((YM-31)*.62); mancha(f,X,Y,6,3,lambda a:1,ORO,a=.2)
def sol(f,cx,YM=128):
    for y in range(YM+8,YM+110):
        for x in range(cx-40,cx+80): u=x-(y-YM)*.42-cx; abs(u)<22 and abs(u)>1 and (y-YM-8)%30>1 and f.mul(x,y,(1.16,1.12,1.02))
def bajada(f,cx,cy,ks,a=1.0):                                   # bajada de cama tejida, ovalada
    for y in range(int(cy-27*a),int(cy+28*a)):
        for x in range(int(cx-58*a),int(cx+59*a)):
            d=math.hypot((x-cx)/(54*a),(y-cy)/(24*a))+.012*math.sin(math.atan2(y-cy,x-cx)*40); d<1 and f.px(x,y,ramp(ks,(.12,.55,.28,.8,.2,.62)[int(d*6)%6]+.10*math.sin(x*1.6+y)+r(.06))); 1<=d<1.05 and f.mul(x,y,.7)
def puerta_bano(f,x0,x1,y0,y1,ks):                              # puerta del bano con vidrio esmerilado
    f.R(x0-5,y0-5,x1+5,y1,ks[1]); f.R(x0-5,y0-5,x1+5,y0-5,ks[0]); f.R(x1+3,y0-4,x1+5,y1,ks[3])
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): f.px(x,y,ramp(ks,.30+.12*(x-x0)/(x1-x0)+.06*math.sin(y*.24+math.sin(x*.3)*1.6)+r(.03)))
    for a,b in ((y0+6,y0+46),): [f.px(x,y,ramp(['f4fcff','d0e8f0','a4c8d4'],.2+.3*math.sin(x*.5+y*.21)*math.sin(y*.4)+r(.08))) for x in range(x0+7,x1-6) for y in range(a,b)]; f.R(x0+6,a-1,x1-6,a-1,ks[4]); f.R(x0+6,b,x1-6,b,ks[0])
    for a,b in ((y0+54,y1-8),): f.R(x0+7,a,x1-7,a,ks[4]); f.R(x0+7,a,x0+7,b,ks[4]); f.R(x0+7,b,x1-7,b,ks[0]); f.R(x1-7,a,x1-7,b,ks[0])
    mancha(f,x1-4,y0+52,2,2,lambda a:1,ORO); f.R(x0,y0,x0,y1,ks[4]); f.R(x1,y0,x1,y1,ks[4])
def molduras(f,W,YM):
    estuco(f,8,W-9,18,YM,0)
    for x in range(8,W-8): [f.px(x,y,ramp(ENC,.04+.055*(y-8)+(.3 if y in(13,17) else 0))) for y in range(8,19)]; [f.px(x,YM-12+j,ramp(RJ,.10+.07*j+(.25 if j==3 else 0))) for j in range(12)]
    oscuro(f,8,W-9,19,10,.72); oscuro(f,8,W-9,YM,9,.55); [f.mul(8+j,y,.74+.04*j) for y in range(YM,400) for j in range(7)]; f.R(0,0,W-1,7,RJ[3]); f.R(0,0,W-1,1,RJ[1])
def pieza(n):
    W,H,YM=480,392,128; random.seed(40+n); S=Salon(f'hotel_siesta_pieza{n}',f'Hotel La Siesta Larga: pieza {n}',W,H); f=Fa(W,H,20+n)
    if n==4: vetas(f,8,YM,W-9,H-15,['c88a60','a4643e','80482a','5e311c','3e1e10'],11,.22,1,.32,70)
    elif n==5:
        for y in range(YM,H-15):
            for x in range(8,W-8): a,b=(x-8)%34,(y-YM)%28; h=((x-8)//34*7+(y-YM)//28*11)%9/9; f.px(x,y,ramp(['f8f0e2','e8dac4','d2c0a4','a8947a'],.16+.14*h+(.42 if a==0 or b==0 else 0)+(-.1 if a==1 or b==1 else 0)+.05*math.sin(x*.09+y*.15)+r(.03)))
    else:
        vetas(f,8,YM,W-9,H-15,['ffe0a0','f0bc6c','d49848','a87030','744a1c'],14,.18,1,.36,96)
        for _ in range(48): x,y=random.randint(14,W-16),random.randint(YM+6,H-22); mancha(f,x,y,2.4,1.5,lambda a:1,['c88a40','94602a','5e3a18'],a=.4)
    molduras(f,W,YM)
    C={4:['f4f8fa','ccd6de','a0aebc','74849a','4e5c70'],5:['f0708a','c02c50','901838','5c0c22','3c0816'],6:['fff4d8','f0d49c','cca464','94703a','5e4420']}[n]
    if n==4:
        ventana(f,96,C); sol(f,96); puerta_bano(f,408,448,34,YM-1,CU[0:1]+MA[1:]); bajada(f,112,288,['f0dcc0','c89870','985e3c','5e3420'],1.1)
        cuadro(f,178,44,226,84,lambda x,y:f.px(x,y,ramp(['ffe0a0','f0a060','b06080','4a3a6a'],.1+.8*(y-44)/40+r(.03))),NOG); [f.px(x,84-j,ramp(['7a5a8a','4a3a5a','2e2440'],.3+r(.1))) for x in range(178,227) for j in range(int(9+6*math.sin(x*.16)+3*math.sin(x*.4)))]; mancha(f,212,54,4,4,lambda a:1,ORO,a=.02)
        faroliz(f,384,56)
    if n==5:
        ventana(f,130,C); sol(f,130); puerta_bano(f,24,58,38,YM-1,MA); bajada(f,150,296,['e8f0f8','a8bcd4','6c88ac','3c5478'],1.2)
        cuadro(f,206,46,254,82,lambda x,y:f.px(x,y,ramp(['fff8e8','f0e0c4','d0b890'],.1+.5*(y-46)/36+r(.03))),PINO); [hoja(f,230,80,math.radians(-150+q*24),22,2.8,HOJA[q%2:]) for q in range(6)]; [mancha(f,230+a,58+b,3.4,3,lambda q:.9+.2*math.sin(q*5),BUG,a=.2) for a,b in ((-10,4),(0,-3),(10,3))]
        f.G(404,28,459,YM-1,['f8c880','dc9a50','b87434','845020','56320f'],.14,.25,.2); [f.R(x,28,x,YM-1,'6a4018') for x in (404,422,441,459)]; [mancha(f,x,82,1.6,2.2,lambda a:1,ORO) for x in (419,438)]; f.R(401,24,462,28,'f8c880'); f.R(401,28,462,28,'845020')
    if n==6:
        ventana(f,330,C); sol(f,330); puerta_bano(f,410,446,36,YM-1,NAJ[0:1]+NAJ); bajada(f,340,290,['fff0c8','f0b860','c87c34','7c4418'],1.1); tele(f,196,38,56,34,0); [f.px(223+q,74,NEG[2]) for q in range(3)]
        for k in range(4): x=30+k*13; f.G(x,56,x+9,66,ENC,.1,.3,.3)
        f.R(26,67,84,70,NOG[1]); f.R(26,71,84,71,NOG[4]); [hoja(f,34,56,math.radians(-140+q*25),10,1.7,HOJA) for q in range(5)]
    bordes(f,MUR,0,16,RJ[2]); portal(f,W//2,RJ); felpudo(f,W//2,f'PIEZA {n}',['b8402a','8a2818','5a140c'],H-42) if 0 else None; S.fondo(f)
    P={'cama_grande':lambda:cama2(116,130,BLA,None,2,CU,CRE,8),'cama_rosa':lambda:cama2(76,118,ROS,GRM,1,MA,GRM,5),'cama_dormilon':lambda:cama2(76,118,ROS,GRM,1,MA,GRM,9,1),'cama_azul':lambda:cama2(110,128,MAR,None,2,NAJ,BLA,6,0,0),'velador':lambda:velador(CU),'velador_claro':lambda:velador(NAJ,5),'velador_medio':lambda:velador(MA,6),'monstera_maceta':lambda:monstera(8,.8,HOJA,['f8f8f4','dcdcd4','b0b0a8','7c7c74']),'cinta_maceta':lambda:cinta(9,['e8a070','cc7848','a4562e','78381a','4c200c']),'poltrona':poltrona,'mesita':mesita,'banquillo':banquillo,'ventilador':ventilador,'maleta':maleta,'pantuflas':pantuflas}
    U={4:[('cama_grande',206,YM+126),('velador',176,YM+38),('velador',326,YM+38),('pantuflas',178,YM+120),('maleta',24,YM+110),('poltrona',372,YM+150),('mesita',392,YM+212),('monstera_maceta',14,YM+238)],
       5:[('cama_dormilon',200,YM+122),('velador_medio',282,YM+38),('cama_rosa',318,YM+122),('pantuflas',178,YM+124),('banquillo',326,YM+176),('monstera_maceta',392,YM+238),('cinta_maceta',14,YM+110),('maleta',20,YM+196)],
       6:[('cama_azul',94,YM+126),('velador_claro',60,YM+38),('velador_claro',208,YM+38),('ventilador',414,YM+78),('banquillo',112,YM+184),('maleta',270,YM+56),('monstera_maceta',14,YM+238),('poltrona',382,YM+190)]}[n]
    for k in dict.fromkeys(q[0] for q in U): S.pieza(k,P[k]())
    for q in U: S.pon(*q)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H)
    S.ent=(W//2,H-46); S.sal=(0,0,0,0)
    if n==4: S.punto('cama',190,YM+90,'Sábanas recién planchadas. Dan ganas de quedarse.','Mirar'); S.punto('bano',428,YM+16,'El baño. Está ocupado... por el gato del hotel.','Mirar')
    if n==5: S.punto('dormilon',184,YM+80,'Zzz... Zzz... Lleva durmiendo desde el almuerzo de ayer.','Mirar'); S.punto('closet',432,YM+16,'Un clóset lleno de colgadores que suenan solos.','Mirar')
    if n==6: S.punto('ventana',330,YM+18,'Desde aquí se ven los cerros y las palmeras de la piscina.','Mirar'); S.punto('tele',226,YM+58,'Dan la misma teleserie de siempre. Nadie la ve, pero nadie la apaga.','Mirar')
    S.escalera(W//2,H-24,'hotel_siesta_p2','Salir a la galería',(W//2,H-52),26,'puerta',f'pieza{n}'); S.guarda(Q+f'25_hotel_siesta_pieza{n}.png')
def galeria():                                                  # galeria del segundo piso, abierta al patio
    W,H=832,512; S=Salon('hotel_siesta_p2','Hotel La Siesta Larga: segundo piso',W,H); f=Fa(W,H,17); YM=166; YB=352
    # patio visto desde arriba
    for y in range(YB,H):
        for x in range(0,W): f.px(x,y,ramp(HOJA,.30+.08*math.sin(x/19+y/13)+.05*math.sin(x/7-y/9)+r(.10)))
    ceram(f,0,250,YB,H-1,24,10,YB); [f.px(x,y,ramp(PIED,.25+r(.08))) for y in range(YB,H) for x in range(250,257)]
    piscina(f,430,690,YB+42,H-34)
    for _ in range(140): x,y=random.randint(262,W-10),random.randint(YB+6,H-4); f.px(x,y,random.choice(('ffffff','ffe070','ffb0d0'))); f.px(x+1,y,'f8e8c0')
    def copa(cx,cy,R0,ks,n=15,gr=5.2):                          # palmera vista desde arriba
        [f.mul(x,y,.72) for x in range(int(cx-R0),int(cx+R0)) for y in range(int(cy-R0*.5),int(cy+R0*.8)) if 0<=x<W and YB<=y<H and ((x-cx-6)/R0)**2+((y-cy-10)/(R0*.6))**2<.7+.3*math.sin(x*.5+y*.3)]
        for v in range(2):
            for q in range(n):
                a=q/n*2*math.pi+v*.2; L=R0*(1-.28*v)*random.uniform(.9,1.05)
                for t in range(int(L)):
                    u=t/L; x=cx+math.cos(a)*t; y=cy+math.sin(a)*t*.72+10*u*u
                    for s in (-1,1):
                        l=gr*2.2*math.sin(math.pi*min(1,u*.9+.1)); aa=a+s*1.0
                        t%2==0 and [f.px(round(x+math.cos(aa)*j),round(y+math.sin(aa)*j*.8),ramp(ks,.22+.2*v*-1+.35*j/max(1,l)+(.14 if s>0 else 0)+r(.06))) for j in range(int(l)) if round(y+math.sin(aa)*j*.8)>=YB]
        mancha(f,cx,cy,4,3,lambda a:1,MIO if 'MIO' in globals() else NOG,a=.2)
    copa(342,YB+92,62,HOJA); copa(764,YB+88,70,PIN2[:5]); copa(120,YB+120,46,HOJA,13)
    [f.mul(x,y,(.86,.88,.96)) for y in range(YB,H) for x in range(W)]; [f.mul(x,YB+j,.45+.035*j) for x in range(W) for j in range(16)]
    # piso y muro de la galeria
    vetas(f,8,YM,W-9,YB-1,['f0c08c','cc8c54','a4643a','7a4426','4e2814'],13,.18,1,.32,104)
    estuco(f,8,W-9,24,YM,0); vetas(f,0,0,W-1,24,MA,8,.4,1,.3,90); [f.G(x,0,x+9,27,RJ,.12,.4,.1) for x in range(30,W-20,64)]; f.R(8,27,W-9,30,RJ[2]); f.R(8,27,W-9,27,RJ[0])
    for x in range(8,W-8): [f.px(x,YM-12+j,ramp(RJ,.10+.07*j+(.25 if j==3 else 0))) for j in range(12)]
    oscuro(f,8,W-9,31,16,.60); oscuro(f,8,W-9,YM,10,.55)
    PU=((292,'4'),(480,'5'),(668,'6'))
    for cx,t in PU: arcop(f,cx-26,cx+26,54,YM,t,lado=1); faroliz(f,cx+62,84)
    for cx,ks in ((214,ROJ),(400,AZU),(588,HOJA)):              # cuadros entre las puertas
        cuadro(f,cx-19,72,cx+19,112,lambda x,y:f.px(x,y,ramp(['fff8e8','f0e0c4','d0b890'],.1+.5*(y-72)/40+r(.03))),PINO)
        if cx==214: [f.px(x,111-j,ramp(['b08ab0','7a5a8a','4a3a5a'],.2+.02*j+r(.1))) for x in range(cx-18,cx+19) for j in range(int(13+6*math.sin(x*.14)+3*math.sin(x*.37)))]; mancha(f,cx+8,82,4,4,lambda a:1,ORO,a=.02)
        elif cx==400: [mancha(f,cx+a,96+b,6,5,lambda q:.95+.06*math.sin(q*5),k,a=.2) for a,b,k in ((-8,2,ROJ),(6,3,NAJ),(0,-5,CLAR))]
        else: [hoja(f,cx,110,math.radians(-155+q*22),24,2.8,HOJA[q%2:]) for q in range(7)]
    ventana(f,768,['f4f8fa','ccd6de','a0aebc','74849a','4e5c70'],YM,50,132,20) if 0 else None
    alfombra(f,236,250,792,300,['d88a78','a83c34','7a2222','4c1014'],['f4e0b4','cca468','8a6434'])
    ex0,ex1,ey0,ey1=36,166,214,322                              # hueco de la escala roja que baja al patio
    for y in range(ey0,ey1+1):
        for x in range(ex0,ex1+1):
            n=(x-ex0)//16; u=(x-ex0)%16; f.px(x,y,ramp(RJ,min(.98,.06+.095*(8-n)+(.30 if u==0 else -.05 if u<4 else 0)+.05*math.sin(y*.25+n)+(.18 if y<ey0+16 else 0)+r(.03))))
    [f.mul(x,y,.55+.05*(y-ey0)) for x in range(ex0,ex1+1) for y in range(ey0,ey0+9)]; [f.G(*q,RJ,.1,.3,.2) for q in ((ex0-4,ey0-4,ex1+4,ey0-1),(ex0-4,ey0,ex0-1,ey1+4))]
    bordes(f,MUR,0,1,RJ[2]); [f.px(x,y,f.P[x,YB+20]) for x in (0,) for y in (H-1,)]; f.G(0,YB-6,W-1,YB+3,RJ,.12,.1,.5); S.fondo(f)
    g=Fa(154,40,3); balaustre(g,0,153,36,32); [(g.G(x,2,x+7,38,RJ,.08,.5,.1),mancha(g,x+4,3,5,4,lambda a:1,RJ)) for x in (0,146)]; S.pieza('baranda',(g,38,(0,153,6)))
    g=Fa(208,46,4); balaustre(g,0,207,42,36); g.R(0,42,207,45,RJ[2]); [(g.G(x,2,x+8,45,RJ,.08,.5,.1),mancha(g,x+4,4,6,5,lambda a:1,RJ)) for x in (0,)]; S.pieza('baranda_patio',(g,42,(0,207,8)))
    for n,t in (('monstera_maceta',monstera(8,.8,HOJA,['f8f8f4','dcdcd4','b0b0a8','7c7c74'])),('cinta_maceta',cinta(9,['e8a070','cc7848','a4562e','78381a','4c200c'])),('poltrona',poltrona()),('mesita',mesita()),('carrito',carrito())): S.pieza(n,t)
    for q in range(4): S.pon('baranda_patio',q*208,YB)
    S.pon('baranda',28,334); S.pon('carrito',586,226); S.pon('monstera_maceta',726,226); S.pon('cinta_maceta',212,206) if 0 else S.pon('cinta_maceta',14,204); S.pon('poltrona',372,340); S.pon('mesita',438,342); S.pon('poltrona',498,340); S.pon('cinta_maceta',760,342)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,YB-10,W,H); S.muro(30,206,170,220); S.muro(28,206,38,334)
    S.ent=(206,268); S.sal=(0,0,0,0)
    S.punto('baranda',700,YB-26,'Desde la galería se ve todo el patio. Abajo alguien ronca en la reposera.','Mirar',34); S.punto('carrito',620,240,'Sábanas y toallas limpias, todavía tibias.','Mirar')
    S.escalera(160,266,'hotel_siesta','Bajar al patio',(206,268),30,'escala')
    for cx,t in PU: S.escalera(cx,YM+12,f'hotel_siesta_pieza{t}',f'Entrar a la pieza {t}',(cx,YM+34),24,f'pieza{t}','puerta')
    S.guarda(Q+'25_hotel_siesta_p2.png')
if __name__=='__main__': galeria(); [pieza(n) for n in (4,5,6)]
