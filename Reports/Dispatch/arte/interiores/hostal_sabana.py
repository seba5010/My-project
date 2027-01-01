# Hostal Sabana Corta: patio con pasto, arbol grande, agaves y sabanas al sol. 20 x 13 casillas.
from salon import *
S=Salon('hostal_sabana','Hostal Sábana Corta',640,416); W,H=S.W,S.H; YM=128
CAL=['fffef8','f2eee0','dcd6c4','b8b09c','8c8470']; OSC=['a06848','7c4a30','5a321e','3c2012','22100a']; TEJ=['f0b898','d89470','b87450','8a5238']
def fondo():
    f=Fa(W,H,161)
    for y in range(YM,H-14):                                     # corredor de pastelones de cemento
        for x in range(8,W-8): u,v=(x-8)//26,(y-YM)//26; a,b=(x-8)%26,(y-YM)%26; k=((u*7+v*13)%5-2)*.035; f.px(x,y,ramp(['eee6d8','d4cab8','b4a994','8c826e'],.24+k+r(.05)+(.32 if a==0 or b==0 else -.10 if a==1 or b==1 else 0)))
    cesped(f,150,W-8,190,360)
    for _ in range(26):                                          # manchas de sol y sombra del arbol
        x,y=random.gauss(330,60),random.gauss(300,24); disco(f,x,y,random.uniform(8,18),random.uniform(4,8),lambda X,Y,d: f.mul(X,Y,.86) if 152<X<W-10 and 192<Y<358 else None)
    for x in range(144,W-8): [f.px(x,y+q,ramp(PIED,.1+.12*q+(.3 if (x//1)%17==0 else 0)+r(.05))) for y in (185,360) for q in range(5)]
    for y in range(185,365): [f.px(144+q,y,ramp(PIED,.1+.12*q+(.3 if y%17==0 else 0)+r(.05))) for q in range(6)]
    for q in range(9): disco(f,176+q*26,346-q*17+6*math.sin(q),13,7,lambda x,y,d: ramp(PIED,.2+.5*d*(1 if y>346-q*17 else .2)+r(.05)))
    for _ in range(70): x,y=random.randint(156,W-16),random.randint(196,354); k=random.choice(('ffffff','ffe87a','ffd0e4')); [f.px(x+i,y+j,k) for i,j in ((0,0),(1,0),(0,1),(-1,0),(0,-1))]; f.px(x,y,'f0b020')
    muro_patio(f,CAL,CAL[1:]+['5c5444'],YM,TEJ,False,['f4c4b0','e0a48c','c0826a','946048'])
    for x,t in ((196,'1'),(346,'COCINA'),(496,'2')): puerta_pieza(f,x,OSC,t,60,YM,34,BLA)
    for x in (270,420,576): ventana_pieza(f,x,OSC,58,30,34,('ff5a7a','ffffff'))
    vetas(f,18,38,166,72,OSC[1:],13,.1); f.R(18,38,166,38,OSC[0]); [f.mul(x,73+j,.6+.15*j) for x in range(20,169) for j in range(3)]; f.txt('HOSTAL',92-f.ancho('HOSTAL')//2,44,'fff2d0',NEG[4]); f.txt('SÁBANA CORTA',92-f.ancho('SÁBANA CORTA')//2,57,ORO[:3],NEG[4])
    llavero(f,66,78,3,1,OSC)
    bordes(f,CAL,0,16,OSC[1]); portal(f,320,OSC); felpudo(f,320,'SÁBANA CORTA',['5a7ab0','3c5a8c','223a60'])
    for y in range(YM,H-16): [f.mul(8+j,y,.74+.03*j) for j in range(8)]
    return f
def cordel():                                                   # colgador con sabanas cortas al viento
    f=Fa(170,88,6); by=83
    for x in (6,160): suelo(f,x-3,x+7,by-1,3,110); [f.px(x+i,y,ramp(PINO,.1+.22*i)) for y in range(8,by) for i in range(4)]; f.R(x-6,12,x+9,14,PINO[2])
    L=lambda x: 14+7*math.sin((x-8)/152*math.pi)
    for x in range(8,160): f.px(x,round(L(x)),NEG[1])
    for x0,x1,h,ks in ((14,56,44,BLA),(62,84,20,['d0e8ff','90c0f0','5c90d0','345c94']),(90,136,38,['fff0f4','ffc8d8','f098b0','b86480']),(140,156,18,BLA)):
        for x in range(x0,x1+1):
            y0=round(L(x)); hh=h+2.5*math.sin(x/5.); 
            for y in range(y0,round(y0+hh)): f.px(x,y,ramp(ks,.12+.20*(1+math.sin(x/4.2+y/26))/2+.004*(y-y0)+(.3 if y>y0+hh-3 else 0)+r(.015)))
        [f.R(x,round(L(x))-2,x+1,round(L(x))+3,PINO[2]) for x in (x0+2,x1-3)]
    for x in range(16,150): [f.px(x,by-3+q,(0,0,0,45)) for q in range(3)]
    return f,by,(6,164,6)
def banca():                                                    # muro bajo de piedra con cojines
    f=Fa(120,46,5); by=41; suelo(f,5,115,by-1,4,120)
    for y in range(12,by):
        for x in range(4,116): v=(y-12)//8; a=(x+v%2*9)%18; f.px(x,y,ramp(PIED,.14+r(.05)+.02*abs(9-a)) if y<20 else ramp(PIED,.78) if a<1 or (y-12)%8==0 else ramp(['d8b890','bc9468','987048','6c4c30'],.3+((x+v%2*9)//18*7+v*3)%5*.06+r(.07)))
    f.R(4,20,115,21,PIED[5]); f.G(16,4,34,18,AZU,.1,.3,.3); f.G(84,4,102,18,ROJ,.1,.3,.3); disco(f,60,13,8,3.6,lambda x,y,d: ramp(NOG,.2+.5*d)); return f,by,(4,116,22)
def hojas():                                                    # planta de hojas grandes
    f=Fa(72,76,9); by=70; suelo(f,16,56,by-1,5,120); f.G(24,50,48,by-1,['d98a5c','bd6a40','984e2c','70361c','4c2210'],.1,.5,.2); f.R(22,48,50,52,'e09a6a')
    for a,L in ((-150,28),(-30,28),(-125,34),(-58,34),(-92,40),(-170,20),(-10,20)):
        an=math.radians(a); cx,cy=36+math.cos(an)*L*.7,48+math.sin(an)*L*.85; linea(f,36,50,round(cx),round(cy),VER[3],2)
        for y in range(76):
            for x in range(72):
                dx,dy=x-cx,y-cy; u=dx*math.cos(an)+dy*math.sin(an); v=-dx*math.sin(an)+dy*math.cos(an); w=9*(1-(u/15)**2)**.5*(1-.35*u/15) if abs(u)<15 else 0
                if abs(v)<w: f.px(x,y,ramp(VER,.38+.14*v/9+(-.24 if abs(v)<.7 else .14 if abs((u+abs(v)*1.2)%5)<1 else 0)+(.25 if w-abs(v)<1 else 0)+r(.03)))
    return f,by,(22,50,14)
S.fondo(fondo()); S.pieza('arbol',arbol(VER,None,61,1.15,128)); S.pieza('arbolito',arbol(VER,['ffffff','ffd8e8','f0a0c0'],67,.75,112)); S.pieza('cordel',cordel()); S.pieza('banca',banca()); S.pieza('agave',agave(['c8ec9c','8cc868','5a9c46','346c30','1a4020'],5,11,28)); S.pieza('agave2',agave(['d8f0c8','a4cca0','749c78','4a7054','2c4834'],9,9,24)); S.pieza('hojas',hojas()); S.pieza('recepcion',recepcion(OSC,PINO,ORO,118)); S.pieza('sofa',sofa(['8fb8e0','6a94c4','4a70a0','30507c','1c3454'],62)); S.pieza('maceta',maceta(['d98a5c','bd6a40','984e2c','70361c','4c2210'],['ff9ab8','f04a7a','a8204c'],1.1,6))
S.pon('recepcion',18,216); S.pon('arbol',300,320); S.pon('arbolito',178,286); S.pon('cordel',444,286); S.pon('banca',22,300); S.pon('agave',560,352); S.pon('agave2',500,356); S.pon('hojas',446,358); S.pon('hojas',154,392); S.pon('sofa',20,388); S.pon('maceta',242,158); S.pon('maceta',392,158); S.pon('maceta',540,158); S.pon('agave2',574,228); S.pon('maceta',592,396); S.pon('hojas',400,394)
S.gente('recepcionista',76,186)
S.muro(0,0,640,134); S.muro(0,0,8,416); S.muro(632,0,640,416); S.muro(0,398,292,416); S.muro(348,398,640,416)
S.ent=(320,386); S.sal=(296,402,344,416)
S.punto('recepcion',76,228,'Las sábanas son cortas, pero el desayuno es largo.','Hablar'); S.punto('cordel',530,298,'Una sábana que no alcanza a tapar los pies.','Mirar')
S.escalera(213,YM+12,'hostal_sabana_pieza','Entrar a la pieza',(213,YM+34),22,'pieza','puerta'); S.escalera(363,YM+12,'hostal_sabana_cocina','Entrar a la cocina',(363,YM+34),22,'cocina','puerta'); S.punto('pieza2',513,YM+14,'Ocupada. Se asoman dos pies por debajo de la sábana.','Tocar la puerta',22)
S.guarda('Reports/QA_Capturas/interiores/29_hostal_sabana.png')
