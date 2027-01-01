# Colegio Los Aplicados: el patio de recreo (dos pisos amarillos, pilares grises, corredor techado). Dibujado desde cero mirando las fotos.
from barrio import *
AMA=['ffe98a','f8d050','e6b434','c4902a','94681e','644414']; GRI=['e2e6ea','c0c7ce','9aa3ac','76808a','545d67','383f48']; CEM=['cfcac4','b9b3ac','a29b94','8a837c','6e6861','544e48']
BUR=['c0606a','94323e','701e2c','50121e','340a12']; LAD=['c88a68','a86a4a','8a5038','6a3a28','4c281c']; NARA=['f8a860','e07a34','b85a22','884018','5c2a10']
CEL=['d8f2ff','9cd0ee','6aa8d0','487ea8','2e5a80']; VID=['8aa8b4','5a7480','38505c','24363f','16232a']
def ventanal(f,x0,y0,w,h,s=0):                                  # ventana de sala: marco blanco, hojas abiertas celestes
    x1,y1=x0+w,y0+h; f.R(x0-1,y0-1,x1+1,y1+1,GRI[4]); m=y0+h*5//11
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): f.px(x,y,ramp(VID,.18+.5*(y-y0)/h+(-.18 if (x+y+s*7)%31<5 else 0)+r(.02)))
    for q in range(6): x=x0+4+(q*13+s*5)%(w-8); k=P(('rojo','verde','oro','azul','rosa')[(q+s)%5]); f.R(x,y1-4-q%3*2,x+4,y1-1,k[2])   # cosas en la repisa de la sala
    for q in (0,1):
        a=x0+3+q*(w//2); b=a+w//2-6
        for y in range(m+1,m+9): [f.px(x,y,ramp(CEL,.15+.07*(y-m)+(-.12 if (x-y)%14<3 else 0))) for x in range(a,b+1)]
        f.R(a,m+9,b,m+9,BLA[0]); f.R(a,m+1,a,m+9,BLA[1]); f.R(b,m+1,b,m+9,BLA[2]); [f.mul(x,m+10+j,.7+.1*j) for x in range(a,b+1) for j in range(3)]
    for x in (x0,x0+w//2,x1): f.R(x,y0,x,y1,BLA[1])
    for y in (y0,m,y1): f.R(x0,y,x1,y,BLA[1])
    f.R(x0-2,y1+1,x1+2,y1+2,BLA[2]); f.R(x0-2,y1+3,x1+2,y1+3,AMA[4]); [f.mul(x,y0+j,.6+.13*j) for x in range(x0,x1+1) for j in range(3)]
def pilar(f,x,y0,y1,w=10):
    for y in range(y0,y1): [f.px(x+i,y,ramp(GRI,.10+.75*(i/w)**1.2+(.08 if y%46==0 else 0)+r(.02))) for i in range(w)]
    [f.mul(x+w+j,y,.72+.07*j) for y in range(y0,y1) for j in range(4)]
def colegio():
    W,H,YM=672,448,172; S,f=base('colegio_aplicados','Colegio Los Aplicados',W,H,YM,('liso',CEM,None,40)); CX=170          # CX: borde del corredor techado
    # piso del patio: losas grandes de cemento con junta, manchas y grietas
    for y in range(YM,H-14):
        for x in range(8,W-8):
            u,v=(x-CX)%112,(y-YM)%92; t=.26+.10*(y-YM)/(H-YM)+.05*math.sin(x*.031+y*.017)+r(.035); f.px(x,y,ramp(CEM,t+(.42 if u==0 or v==0 else -.08 if u==1 or v==1 else 0)))
    for _ in range(26):
        x,y,R0=random.randint(CX+20,W-40),random.randint(YM+20,H-40),random.randint(6,18); [f.mul(x+a,y+b,.96) for a in range(-R0,R0) for b in range(-R0//2,R0//2) if (a/R0)**2+(b/(R0/2))**2<1]
    # corredor: baldosa roja, borde amarillo
    for y in range(YM,H-14):
        for x in range(8,CX-6): i,j=(x-8)%16,(y-YM)%16; f.px(x,y,ramp(LAD,.24+.12*(y-YM)/(H-YM)+r(.03)+(.30 if i==0 or j==0 else -.10 if i==1 or j==1 else .06 if ((x-8)//16+(y-YM)//16)%2 else 0)))
        [f.px(CX-6+i,y,ramp(AMA,.05+.10*i+r(.03))) for i in range(7)]; f.px(CX+1,y,CEM[5]); f.mul(CX+2,y,.72); f.mul(CX+3,y,.85)
    # muro del fondo: dos pisos amarillos
    f.G(8,14,W-9,YM-1,AMA,.16,.10,.14,.035); [f.mul(random.randint(9,W-10),random.randint(15,YM-2),random.choice((.93,1.05))) for _ in range(5200)]
    for x in range(8,W-8): [f.px(x,YM-8+j,ramp(AMA,.50+.05*j+r(.03))) for j in range(8)]; f.px(x,YM-9,AMA[0]); f.px(x,96,AMA[0]); f.px(x,97,AMA[3])
    V=[CX+8+i*98 for i in range(5)]
    for i,x in enumerate(V): ventanal(f,x+12,40,80,38,i)
    for i,x in enumerate(V[1:4]): ventanal(f,x+12,104,80,36,i+6)
    ex,ez=V[0]+12,V[0]+90                                       # escala al segundo piso: hueco con peldanos que suben
    for y in range(102,YM):
        for x in range(ex,ez+1): f.px(x,y,ramp(['8a7462','5e4c40','3a2e28','201917'],.70-.5*(y-102)/70+.18*abs((x-ex)/(ez-ex)-.5)+r(.04)))
    f.R(ex-3,99,ez+3,101,GRI[1]); f.R(ex-3,99,ex-1,YM-1,GRI[2]); f.R(ez+1,99,ez+3,YM-1,GRI[4])
    for q in range(8): y=YM-7-q*8; a=ex+3+q*3; b=ez-3-q*3; f.G(a,y,b,y+2,CEM,.02+.09*q,.1,.2); f.R(a,y,b,y,ORO[2]); f.G(a,y+3,b,y+6,CEM,.45+.06*q,.1,.1)
    for s_,x0 in ((1,ex+2),(-1,ez-2)): linea(f,x0,YM-30,x0+s_*22,YM-66,GRI[0],2); [linea(f,x0+s_*q*5,YM-28-q*8,x0+s_*q*5,YM-3-q*8,GRI[2]) for q in range(5)]
    f.R(ex+17,86,ez-17,97,BUR[4]); f.G(ex+18,87,ez-18,96,BUR,.2,.2,.3); f.txt('SUBIDA',(ex+ez)//2-f.ancho('SUBIDA',L3)//2,89,'fff2d0',None,L3)
    # puerta de sala abierta al final
    x=V[4]+30; f.R(x-4,100,x+42,YM-1,GRI[4]); f.G(x,104,x+38,YM-1,['5a4a38','3c3024','241c14'],.1,.3,.5); f.G(x+4,116,x+34,136,['3a7a5a','24583e','143826'],.1,.3,.3); f.txt('2+2',x+12,120,'f4fff4',None,L3) if '+' in L3 else f.txt('HOLA',x+19-f.ancho('HOLA',L3)//2,122,'f4fff4',None,L3)
    for q in range(3): f.R(x+3+q*12,150,x+12+q*12,152,PINO[1]); f.R(x+4+q*12,153,x+5+q*12,162,GRI[3]); f.R(x+10+q*12,153,x+11+q*12,162,GRI[4])
    f.R(x+3,90,x+35,98,NOG[4]); f.txt('SALA 1',x+19-f.ancho('SALA 1',L3)//2,92,'fff2d0',None,L3)
    for x in V: pilar(f,x-4,14,YM)
    # techo: canal de zinc
    for y in range(14):
        for x in range(W): f.px(x,y,ramp(ZN2,.2+.4*abs((x%9)/9-.4)+.03*y) if y<9 else ramp(GRI,.2+.16*(y-9)))
    oscuro(f,8,W-9,14,12,.62); oscuro(f,CX+4,W-9,YM,8,.62)
    # corredor: muro naranja con diario mural y baranda del segundo piso arriba
    f.G(8,84,CX-6,YM-1,NARA,.22,.12,.22,.03); f.G(8,YM-14,CX-6,YM-1,BUR,.2,.2,.3); f.R(8,YM-15,CX-6,YM-15,NARA[0]); f.G(8,14,CX-6,62,['4a5058','30353c','1c2026'],.2,.2,.3)
    for q in range(3): f.R(20+q*48,20,50+q*48,62,GRI[4]); f.G(22+q*48,22,48+q*48,62,VID,.25,.2,.3); f.R(35+q*48,22,35+q*48,62,GRI[3])
    for y in (34,46,58): f.R(8,y,CX-6,y+1,GRI[1]); f.R(8,y+2,CX-6,y+2,GRI[4])
    for x in range(12,CX-6,14): f.R(x,34,x+1,66,GRI[2])
    for y in range(64,84): [f.px(x,y,ramp(AMA,.10+.03*(y-64)+r(.03))) for x in range(8,CX-5)]
    f.R(8,64,CX-6,64,AMA[0]); f.R(8,83,CX-6,83,AMA[5]); oscuro(f,8,CX-6,84,14,.5)
    caja(f,22,100,102,146,PINO,.2,.3,.3); f.G(25,103,99,143,['e8c890','cca468','a88048'],.1,.2,.2,.05); f.txt('DIARIO MURAL',62-f.ancho('DIARIO MURAL',L3)//2,105,'8e1624',None,L3)
    for i,(a,b,w,h) in enumerate(((28,113,15,12),(46,112,12,14),(61,114,18,11),(82,112,14,13),(28,128,12,12),(43,129,17,11),(63,128,13,12),(79,128,17,12))):
        k=P(('blanco','rosa','oro','turq','verde','blanco','naranja','lila')[i]); f.R(a+1,b+1,a+w+1,b+h+1,'7a5430'); f.R(a,b,a+w,b+h,k[0]); [f.R(a+2,b+q,a+w-3-q%2*2,b+q,k[2]) for q in range(3,h-1,3)]; f.px(a+w//2,b,'e8413c')
    f.R(118,104,150,YM-1,GRI[4]); f.G(121,107,147,YM-1,['3a8a9a','246a7a','164a58'],.15,.3,.3); f.R(124,111,144,128,GRI[1]); f.G(125,112,143,127,CEL,.1,.4,.4); f.R(142,138,144,142,ORO[1]); f.R(114,92,154,100,NOG[4]); f.txt('DIRECCION',134-f.ancho('DIRECCION',L3)//2,94,'fff2d0',None,L3)
    # campana, foco, bandera
    cx=V[1]+1; f.R(cx,98,cx+8,99,NEG[1]); disco(f,cx+7,104,4,4,lambda X,Y,d: ramp(ORO,.1+.7*d)); f.R(cx+3,107,cx+11,108,ORO[2]); f.px(cx+7,109,NEG[1])
    disco(f,V[3]+1,92,5,3,lambda X,Y,d: ramp(BLA,.1+.8*d))
    # cancha pintada y luche
    def raya(x0,y0,x1,y1,k): [f.px(x,y,mez(f.P[x,y],c(k),.62+r(.18))) for x in range(x0,x1+1) for y in range(y0,y1+1) if 8<x<W-8 and random.random()>.07]
    A,B=(CX+150,YM+40),(W-20,H-30); [raya(*q,'fff6d8') for q in ((A[0],A[1],B[0],A[1]+2),(A[0],B[1]-2,B[0],B[1]),(A[0],A[1],A[0]+2,B[1]),(B[0]-2,A[1],B[0],B[1]))]
    mx,my=B[0]-62,(A[1]+B[1])//2; raya(mx,my-34,mx+2,my+34,'ffd040'); raya(mx,my-34,B[0]-3,my-32,'ffd040'); raya(mx,my+32,B[0]-3,my+34,'ffd040')
    for a in range(0,3600): t=math.radians(a/10); [f.px(X,Y,mez(f.P[X,Y],c('ffd040'),.6)) for e in (24,25) for X,Y in ((round(mx+e*math.cos(t)),round(my+e*.9*math.sin(t))),) if X<=mx and a%2==0]
    lx,ly=CX+34,YM+58; C=['e8506a','f0ae2a','4aa8d8','6abf5a','b070d0','f0803a','40b8a8','e8506a']                       # luche
    for i,(a,b) in enumerate(((1,6),(1,5),(0,4),(2,4),(1,3),(0,2),(2,2),(1,1))):
        X,Y=lx+a*22-(0 if a==1 else 0),ly+b*22; raya(X,Y,X+20,Y+20,C[i]); [f.px(X+q,Y+w,mez(f.P[X+q,Y+w],c('ffffff'),.8)) for q in range(21) for w in (0,20)]; [f.px(X+w,Y+q,mez(f.P[X+w,Y+q],c('ffffff'),.8)) for q in range(21) for w in (0,20)]; f.txt(str(i+1),X+9,Y+8,'ffffff',None,L3)
    raya(lx+18,ly,lx+46,ly+20,'fff2b0'); f.txt('CIELO',lx+32-f.ancho('CIELO',L3)//2,ly+8,'8e1624',None,L3)
    charco(f,CX+60,W-40,YM+20,H-60,1.07); cierra(f,YM,AMA,'BIENVENIDOS','azul',AMA[2],GRI)
    for y in range(YM+4,H-14): [f.mul(x,y,.84) for x in range(8,CX-6)]                                                        # sombra del corredor techado
    S.fondo(f)
    def columna():
        g=Fa(26,100,3); by=95; suelo(g,5,20,by-1,5,130); pilar(g,6,0,by,13); g.R(4,by-6,20,by,GRI[3]); g.R(4,by-6,20,by-6,GRI[0]); g.G(6,0,18,14,AMA,.3,.3,.3); g.R(6,15,18,15,AMA[5]); return g,by,(5,20,9)
    def banca():
        g=Fa(70,34,4); by=30; suelo(g,3,66,by-1,4,115); [g.R(x,16,x+5,by-1,GRI[3]) for x in (8,56)]
        for q,y in enumerate((4,8,14,18)): g.R(3,y,66,y+2,P(('azul','oro')[q%2])[1]); g.R(3,y,66,y,P(('azul','oro')[q%2])[0]); g.R(3,y+3,66,y+3,NEG[2])
        g.G(12,3,25,17,ROJ,.2,.3,.3); g.R(15,8,22,14,ROJ[3]); g.R(16,1,21,2,ROJ[3]); g.G(44,5,56,17,P('turq'),.2,.3,.3); g.R(47,10,53,14,P('turq')[-1]); return g,by,(3,66,12)
    def aro():                                                  # aro de basquetbol de lado, mira a la izquierda
        g=Fa(70,150,5); by=144; suelo(g,40,62,by-2,6,130); g.G(38,by-10,64,by,GRI,.3,.3,.3); g.R(38,by-10,64,by-10,GRI[0]); [g.px(50+i,y,ramp(AZU,.1+.13*i)) for y in range(30,by-10) for i in range(6)]
        for i in range(24): [g.px(50-i,34-i//6+j,ramp(AZU,.2+.2*j)) for j in range(4)]
        for y in range(4,46): [g.px(24+i,y+i//2,ramp(BLA,.08+.10*i)) for i in range(5)]; 
        for y in range(16,34): g.px(25,y,ROJ[1])
        for i in range(20): g.px(4+i,38,NARA[1]); g.px(4+i,39,NARA[2])
        [g.px(4+i+(j//4 if i<10 else -j//4),40+j,BLA[1]) for j in range(14) for i in range(0,20) if (i+j)%5==0 or (i-j)%5==0]; return g,by,(40,63,12)
    def pelota():
        g=Fa(18,18,6); suelo(g,4,13,15,2,120); disco(g,8.5,8.5,6.4,6.4,lambda X,Y,d: '5c2a10' if X in(8,) or Y==8 or abs((X-8.5)**2+(Y-8.5)**2-0)<0 else ramp(NARA,.05+.35*d+.03*(X+Y-14))); return g,15,None
    def kiosco():
        g=Fa(110,116,8); by=110; suelo(g,4,105,by-1,6,130); g.G(6,52,103,by,AZU,.2,.25,.3); [g.R(x,54,x,by-2,AZU[4]) for x in range(6,104,14)]; g.G(8,26,101,58,['fff0c0','f8d890','d8a860'],.1,.2,.4)
        for i,y in enumerate((40,)): g.R(10,y,99,y+2,PINO[2]); poblar(g,12,98,y-1,bolsa,i,1)
        poblar(g,14,52,56,frasco,3); poblar(g,58,96,56,fruta,1); g.G(2,57,107,64,PINO,.1,.3,.3); g.R(2,57,107,57,PINO[0]); g.R(2,65,107,65,PINO[5])
        for x in range(0,110): 
            k=ROJ if (x//11)%2 else BLA; [g.px(x,10+j,ramp(k,.12+.035*j)) for j in range(16)]; [g.px(x,26+j,k[2]) for j in range(4 if x%11 in(0,10) else 6)]; g.px(x,9,k[0])
        [g.mul(x,33+j,.65+.08*j) for x in range(8,102) for j in range(4)]; g.R(26,0,84,9,NOG[3]); g.R(26,0,84,0,NOG[0]); g.txt('QUIOSCO',55-g.ancho('QUIOSCO',L3)//2,2,'fff2d0',None,L3); g.txt('COLACIONES',55-g.ancho('COLACIONES',L3)//2,80,'fff2d0',None,L3); return g,by,(6,103,30)
    def basurero(k):
        g=Fa(22,34,2); by=30; suelo(g,3,18,by-1,3,120); g.G(4,8,17,by,P(k),.2,.4,.3); g.R(3,6,18,8,P(k)[0]); g.R(7,10,14,12,P(k)[-1]); return g,by,(3,18,8)
    def asta():
        g=Fa(60,170,7); by=164; suelo(g,18,40,by-2,5,130); g.G(20,by-10,38,by,CEM,.1,.4,.4); [g.px(28+i,y,ramp(BLA,.1+.3*i)) for y in range(6,by-10) for i in range(3)]; disco(g,29.5,5,2.4,2.4,lambda X,Y,d: ORO[1])
        for x in range(31,59):
            o=round(1.6*math.sin(x/5)); [g.px(x,10+y+o,ramp((AZU if x<41 and y<11 else BLA) if y<11 else ROJ,.30+.18*math.sin(x/5+1)+.01*y)) for y in range(22)]
        [g.px(35+a,14+b,'ffffff') for a,b in ((1,0),(0,1),(1,1),(2,1),(0,2),(1,2),(2,2),(-1,1),(3,1),(0,3),(2,3))]; return g,by,(19,39,10)
    S.pieza('columna',columna()); S.pieza('banca',banca()); S.pieza('aro',aro()); S.pieza('pelota',pelota()); S.pieza('kiosco',kiosco()); S.pieza('papel',basurero('azul')); S.pieza('resto',basurero('verde')); S.pieza('asta',asta()); S.pieza('arbol',arbol(VER,('ffd75a','f0a020'),4,1.0,112)); S.pieza('flor',maceta(AMA,['ff9ac0','e0508a','9a2a5a'],1.0,12))
    for y in (290,412): S.pon('columna',CX-17,y)
    S.pon('kiosco',18,276); S.pon('banca',20,392); S.pon('papel',94,390); S.pon('resto',118,390)
    S.pon('banca',CX+116,YM+30); S.pon('banca',CX+200,YM+30); S.pon('arbol',CX+280,YM+38); S.pon('aro',W-78,342); S.pon('pelota',mx-60,my+30); S.pon('asta',CX+78,YM+36); S.pon('flor',V[4]+2,YM+14); S.pon('flor',W-36,YM+14)
    S.escalera((ex+ez)//2,YM+12,'aplicados_p2','Subir al segundo piso',((ex+ez)//2,YM+36),30,'escala','escala'); S.escalera(V[4]+49,YM+12,'aplicados_sala','Entrar a la sala 1',(V[4]+49,YM+38),26,'sala1','puerta')
    S.gente('profesora',446,262); S.punto('profe',446,262,'¡Recreo! Diez minutos para jugar al luche y ninguno para correr en el corredor.','Hablar'); S.gente('inspector',128,250); S.punto('inspector',128,250,'Toco el pito y se acabó el recreo. Bueno... un ratito más y lo toco.','Hablar')
    S.punto('kiosco',64,290,'Kiosco cerrado: la tía fue a buscar sopaipillas.','Mirar'); S.punto('mural',62,186,'Diario mural: CAMPEONATO DE LUCHE. Van ganando las de tercero.','Mirar'); S.guarda(Q+'33_colegio_aplicados.png')
# ================================================================== CUERPO DE BOMBEROS: sala de maquinas
RB=['ff9a80','ea4634','c62a26','96181e','640e18','3a080e']; HOR=['d8d6d2','bab7b2','9c9893','807c78','625f5c','484644']; LIMA=['f4ffa0','d8f048','a8c02a','748818','48560e']
def bomberos():
    W,H,YM=640,432,140; S,f=base('bomberos','Cuerpo de Bomberos',W,H,YM,('liso',HOR,None,48))
    # piso de sala de maquinas: hormigon pulido con pista amarilla y reflejo rojo
    for y in range(YM,H-14):
        for x in range(8,W-8): f.px(x,y,ramp(HOR,.20+.14*(y-YM)/(H-YM)+.05*math.sin(x*.02+y*.045)+r(.03)+(.3 if (x-8)%104==0 or (y-YM)%104==0 else 0)))
    for x0 in (196,404):
        for y in range(YM+6,H-20):
            for i in range(7): f.px(x0+i,y,ramp(['fff0a0','ffd040','e0a018'],.2+.09*i+r(.05)) if ((y+i)//13)%2 else NEG[3])
            for i in range(7): f.px(x0+190+i,y,ramp(['fff0a0','ffd040','e0a018'],.2+.09*i+r(.05)) if ((y+i)//13)%2 else NEG[3])
    # muro blanco con zocalo rojo y cerchas verdes
    f.G(8,20,W-9,YM-1,['fffdf6','f4eee2','e2d8c6','c8bca6'],.10,.16,.22,.02); f.G(8,YM-26,W-9,YM-1,RB,.22,.16,.30,.025); f.R(8,YM-27,W-9,YM-27,RB[0]); f.R(8,YM-28,W-9,YM-28,'c8bca6')
    TV=['8ab8a8','5a8c7c','3a6a5c','244a40','142e28']
    for y in range(24):
        for x in range(W): f.px(x,y,ramp(TV,.25+.3*abs((x%13)/13-.4)+.012*y+r(.02)))
    f.R(0,24,W-1,28,RB[2]); f.R(0,24,W-1,24,RB[0]); f.R(0,28,W-1,28,RB[4]); oscuro(f,8,W-9,29,11,.6)
    for x in range(40,W,112): f.R(x-26,8,x+26,11,'fffdf0'); f.R(x-28,7,x+28,7,NEG[1]); [f.mul(X,30+j,(1.10,1.09,1.02)) for X in range(max(9,x-24),min(W-9,x+24)) for j in range(16)]; charco(f,x-50,x+50,YM+10,YM+70,1.06)
    # percheros con trajes y cascos
    def traje(x,y,k,n):
        f.R(x+9,y-15,x+10,y-11,GRI[1]); disco(f,x+9.5,y-9,8.5,5.5,lambda X,Y,d: ramp(k,.05+.6*d+.02*(X-x)) if Y<=y-6 else None); f.R(x,y-6,x+19,y-5,k[3]); f.R(x+7,y-13,x+12,y-8,ORO[1]); f.R(x+7,y-13,x+12,y-13,ORO[0])
        J=['5a6078','3c4258','282c40','181a2a']; f.G(x+1,y,x+18,y+32,J,.2,.35,.35); f.R(x-2,y+3,x+1,y+25,J[1]); f.R(x+18,y+3,x+21,y+25,J[3])
        for q in (12,24): f.R(x-2,y+q,x+21,y+q+3,LIMA[1]); f.R(x-2,y+q+1,x+21,y+q+2,BLA[1])
        f.R(x+9,y,x+10,y+32,J[3]); f.G(x+2,y+34,x+8,y+42,NEG,.2,.3,.3); f.G(x+11,y+34,x+17,y+42,NEG,.2,.3,.3); f.R(x+2,y+40,x+8,y+40,ORO[2]); f.R(x+11,y+40,x+17,y+40,ORO[2])
    def percha(x0,n,ks):
        w=n*30+6; f.R(x0,50,x0+w,54,NOG[1]); f.R(x0,50,x0+w,50,NOG[0]); f.R(x0,55,x0+w,55,NOG[4]); [f.mul(x,56+j,.75+.06*j) for x in range(x0,x0+w) for j in range(4)]
        for i in range(n): traje(x0+8+i*30,72,ks[i%len(ks)],i); [f.mul(x0+8+i*30+q,115+j,.6+.1*j) for q in range(20) for j in range(3)]
    percha(20,5,[ROJ,ROJ,BLA]); percha(430,6,[ROJ,BLA,ROJ])
    # escudo propio (llama y hachas) y sirena
    cx=302; disco(f,cx,74,34,31,lambda X,Y,d: ramp(RB,.12+.5*d) if d>.80 else ORO[1] if d>.72 else ramp(['fffdf6','efe6d4','d8cab0'],.1+.8*d))
    for a in (-1,1): linea(f,cx-a*18,58,cx+a*16,92,NOG[1],3); disco(f,cx-a*17,59,6,5,lambda X,Y,d: ramp(GRI,.1+.6*d)); 
    disco(f,cx,78,10,13,lambda X,Y,d: ramp(['ffe070','ff9a2a','e8442c'],.05+.95*d)); disco(f,cx-1,66,5,9,lambda X,Y,d:'ff9a2a'); disco(f,cx,82,5,7,lambda X,Y,d:'fff2a0')
    t='CUERPO DE BOMBEROS'; w=f.ancho(t)//2; f.G(cx-w-8,104,cx+w+7,113+4,AZU,.35,.2,.3); f.R(cx-w-8,104,cx+w+7,104,AZU[0]); f.txt(t,cx-w,107,'ffffff',AZU[5])
    # tubo de bajada con hoyo en el cielo
    x=392; disco(f,x+3,20,17,8,lambda X,Y,d:'0c1412' if d<.8 else ORO[2]); 
    for y in range(20,YM+4): [f.px(x+i,y,ramp(ORO,.02+.14*i)) for i in range(6)]
    disco(f,x+2.5,YM+5,16,6,lambda X,Y,d: ramp(NEG,.1+.6*d))
    charco(f,210,390,YM+30,H-60,1.05); cierra(f,YM,['fffdf6','f0e8da','dccfba','bfb098','94866e','685c4a'],'SIEMPRE LISTOS','rojo',RB[2],RB); S.fondo(f)
    # carro bomba de frente
    def carro(n,num):
        g=Fa(156,176,n); by=168; suelo(g,6,149,by-2,9,150); Rr=lambda x0,y0,x1,y1,a=.2,h=.3,v=.25: g.G(x0,y0,x1,y1,RB,a,h,v,.012)
        for x in (12,122): g.G(x,by-22,x+21,by,NEG,.4,.3,.3); g.R(x+3,by-19,x+18,by-19,NEG[0])                                                     # ruedas
        g.G(14,8,141,34,GRI,.15,.3,.3); [g.R(x,10,x+1,33,GRI[3]) for x in range(20,140,12)]; g.R(14,8,141,8,GRI[0])                             # techo con escalera
        for y in (12,24): g.R(18,y,138,y+2,BLA[0]); g.R(18,y+3,138,y+3,GRI[4])
        for x in range(24,138,11): g.R(x,12,x+2,26,BLA[1])
        Rr(8,30,147,by-18); g.R(8,30,147,31,RB[0]); g.R(8,30,9,by-18,RB[0]); g.R(145,32,147,by-18,RB[4])
        # balizas
        for x,k in ((16,AZU),(112,AZU)): g.G(x,20,x+27,29,k,.05,.4,.3); g.R(x+3,22,x+10,23,'ffffff'); g.R(x,30,x+27,30,NEG[2])
        g.G(48,22,107,31,BLA,.1,.2,.3); g.txt(num,78-g.ancho(num,L3)//2,24,RB[2],None,L3)
        # parabrisas con reflejo y asientos
        for y in range(42,86):
            for x in range(16,140): d=(x*1.0+y*1.6)%58; g.px(x,y,ramp(['9cc8dc','4e7e98','2a4c62','162c3c'],.35+.5*(y-42)/44+(-.28 if d<11 else -.14 if d<15 else 0)+r(.01)))
        for x in (36,92): disco(g,x+10,86,13,13,lambda X,Y,d: ramp(NEG,.3+.4*d) if Y<86 else None)
        g.R(76,42,79,86,RB[3]); [g.R(16,y,139,y+1,k) for y,k in ((41,NEG[1]),(86,NEG[1]))]; g.R(14,41,15,87,NEG[1]); g.R(140,41,141,87,NEG[1]); linea(g,30,85,62,74,NEG[3],2); linea(g,94,85,126,74,NEG[3],2)
        for a,x in ((0,0),(1,148)): g.G(x,46,x+7,68,NEG,.1,.3,.3); g.R(x+1,48,x+5,65,'8ab4c8')                                                # espejos
        # franja reflectante, parrilla, focos, parachoques
        for y in range(92,104): [g.px(x,y,LIMA[1] if ((x+(y-92) if x<78 else x-(y-92))//9)%2 else RB[1]) for x in range(10,146)]
        g.R(10,91,145,91,'fffdf0'); g.R(10,104,145,104,RB[4]); g.G(46,108,109,130,NEG,.35,.2,.2); [g.R(48,y,107,y+1,GRI[1]) for y in range(110,130,4)]; g.R(45,107,110,107,GRI[0]); g.R(45,131,110,131,GRI[3])
        disco(g,78,119,8,8,lambda X,Y,d: ramp(ORO,.1+.7*d)); disco(g,78,120,4,5,lambda X,Y,d: ramp(RB,.2+.3*d))
        for x in (14,114): g.G(x,109,x+27,128,GRI,.05,.3,.3); [disco(g,x+7+q*13,118,5.6,7,lambda X,Y,d: ramp(['fffff4','fff2b8','e8c878','a89058'],.05+.9*d)) for q in (0,1)]
        g.G(4,134,151,152,BLA,.08,.25,.35); g.R(4,134,151,134,'ffffff'); g.R(4,152,151,152,GRI[4])
        for x in list(range(8,40))+list(range(116,148)): [g.px(x,y,RB[2]) for y in range(138,149) if ((x+y)//7)%2]
        g.R(56,138,100,148,'f8f4e4'); g.txt('BOMBA',78-g.ancho('BOMBA',L3)//2,141,NEG[3],None,L3); g.G(66,152,90,158,NEG,.3,.3,.3); [g.mul(x,y,.55) for x in range(34,122) for y in range(159,by-3)]; g.G(34,153,121,by-5,['2a2c30','16181c','0c0d10'],.2,.2,.6)
        return g,by,(6,149,46)
    def manguera():
        g=Fa(52,46,4); suelo(g,5,46,40,5,120)
        for q in range(5): disco(g,26,38-q*5,21,6.5,lambda X,Y,d: ramp(['fff2c8','ecc880','c89850','8a6430'],.15+.5*d+(.2 if (X*3)%9<2 else 0)) if d>.10 or q<4 else NEG[3])
        disco(g,26,18,8,2.6,lambda X,Y,d: NEG[3]); g.G(38,30,50,36,ORO,.05,.4,.3); g.R(48,28,51,38,ORO[2]); return g,40,(5,46,12)
    def estante():
        g=Fa(76,86,5); by=80; suelo(g,3,72,by-1,5,125); caja(g,4,4,71,by,RB,.3,.3,.3); g.R(8,8,67,by-6,'1c2028')
        for i,y in enumerate((30,53,74)): 
            g.R(7,y,68,y+2,GRI[1]); g.R(7,y+3,68,y+3,GRI[4])
            for q in range(4 if i<2 else 3):
                x=10+q*(15 if i<2 else 20)
                if i==0: disco(g,x+6,y-6,7,6,lambda X,Y,d: ramp((ROJ,BLA)[q%2],.05+.6*d) if Y<y-2 else None); g.R(x-2,y-2,x+14,y-1,(ROJ,BLA)[q%2][3]); g.R(x+4,y-11,x+8,y-6,ORO[1])
                elif i==1: g.G(x+1,y-17,x+10,y-1,ORO,.05,.4,.3); g.R(x+3,y-20,x+8,y-17,GRI[1]); g.R(x+1,y-11,x+10,y-9,NEG[2])
                else: g.G(x,y-13,x+15,y-1,P(('verde','azul','rojo')[q]),.2,.3,.3); g.R(x+4,y-15,x+11,y-13,NEG[1])
        return g,by,(4,71,16)
    def extintor():
        g=Fa(22,40,3); by=36; suelo(g,4,18,by-1,3,120); g.G(6,12,16,by,RB,.05,.5,.2); g.R(7,14,8,by-3,RB[0]); g.R(8,7,14,11,NEG[1]); g.R(5,5,17,7,NEG[2]); linea(g,16,9,19,24,NEG[3],2); g.R(8,20,14,27,'fffdf0'); return g,by,(5,17,8)
    def mesita():
        def c0(f,a,b,c1,d): vaso(f,a+12,b+12,'7a4a28'); vaso(f,c1-14,b+14,'7a4a28'); f.G(a+24,b+6,a+44,b+16,BLA,.1,.3,.3); [f.R(a+26,b+8+q*3,a+40,b+8+q*3,GRI[3]) for q in range(3)]; plato(f,c1-26,b+10,'d99a4a','f0c878')
        return mesa(76,32,PINO,None,c0,5)
    S.pieza('carro1',carro(1,'B1')); S.pieza('carro2',carro(2,'B2')); S.pieza('manguera',manguera()); S.pieza('estante',estante()); S.pieza('extintor',extintor()); S.pieza('mesa',mesita()); [S.pieza('silla_'+k,silla(RB,k,None,3)) for k in ('sur','norte')]; S.pieza('planta',maceta(RB,None,1.0,5))
    S.pon('carro1',221,330); S.pon('carro2',429,330); S.pon('estante',14,YM+64); S.pon('manguera',98,YM+36); S.pon('manguera',142,YM+36); S.pon('mesa',60,322); [(S.pon('silla_sur',70+q,288),S.pon('silla_norte',70+q,338)) for q in (0,34)]; S.pon('extintor',W-34,YM+24); S.pon('extintor',W-34,H-30); S.pon('planta',14,H-26)
    S.gente('bombera',172,250); S.punto('bombera',172,250,'Acá nadie cobra un peso: somos todos voluntarios. Eso sí, las empanadas no se rechazan.','Hablar'); S.gente('bombero',120,262) if 0 else S.gente('bombero',404,378); S.punto('bombero',404,378,'¿Olor a quemado? Ah, es su almuerzo. Falsa alarma, cabros.','Hablar')
    S.punto('carro',299,344,'La B-1 brilla más que olla de abuela. No se toca la sirena, por favor.','Mirar'); S.punto('tubo',395,152,'Prohibido bajar por el tubo después de almorzar.','Mirar'); S.guarda(Q+'34_bomberos.png')
# ================================================================== REGISTRO CIVIL
PZ=['c4d2e0','94a8bc','6c8298','4c6076','344456','222e3c']; CLA=['fbfdff','eaf0f5','d4dde6','b4c0cc','8c9aa8','64707e']
def registro():
    W,H,YM=560,400,130; S,f=base('registro_civil','Registro Civil',W,H,YM,('bald',['f4f2ee','e2dfd8','ccc8c0','b0aca4','8c8880','6c6860'],['e6e9ec','d2d7dc','babfc6','9ca2aa','7a8088','5c626a'],32))
    f.G(8,16,W-9,YM-1,CLA,.12,.14,.18,.02)
    for y in (22,24,26,88,90): pass
    for y0,y1 in ((16,24),(84,YM-1)):
        f.G(8,y0,W-9,y1,PZ,.30,.12,.22,.02)
    for y in (99,114): f.R(8,y,W-9,y,PZ[4]); f.R(8,y+1,W-9,y+1,PZ[0])
    f.R(8,83,W-9,83,'ffffff'); f.R(8,YM-3,W-9,YM-1,PZ[4])
    for x in range(W):
        for y in range(12): f.px(x,y,ramp(CLA,.12+.02*y+(.35 if x%56==0 or y==11 else 0)))
    for x in range(28,W-40,112): f.R(x,3,x+48,8,'fffff6'); f.R(x-1,2,x+49,2,GRI[2]); charco(f,x-6,x+54,YM+6,YM+70,1.06)
    f.R(0,12,W-1,15,PZ[3]); oscuro(f,8,W-9,16,10,.62)
    # letrero con franja azul y roja, sin escudos reales
    t='REGISTRO CIVIL'; w=f.ancho(t)//2; cx=300; f.G(cx-w-32,30,cx+w+12,50,['ffffff','eef2f4','ccd4da'],.05,.2,.3); f.R(cx-w-32,50,cx+w+12,50,GRI[4]); f.R(cx-w-28,33,cx-w-18,47,AZU[3]); f.R(cx-w-17,33,cx-w-7,47,ROJ[2]); f.txt(t,cx-w,37,AZU[4],None)
    # pantalla de turnos
    caja(f,cx-44,56,cx+44,80,NEG,.35,.3,.3); f.G(cx-41,59,cx+41,77,['3a1418','240c10','140608'],.2,.3,.3); f.txt('TURNO',cx-34,65,'ff9a8a',None,L3); grande(f,'B0',cx+4,61,['ffd0a0','ff6a4a','d8302a'],'4a0c10') if 0 else f.txt('B 037',cx+6,65,'ffd040',None,L3); f.txt('MODULO 2',cx-16,71,'8ff0a0',None,L3)
    # ventanas con persiana americana
    for x0 in (22,470):
        caja(f,x0-4,32,x0+68,80,PZ,.2,.3,.3); [f.px(x,y,ramp(['fffdf0','e8f4fa','a8cce0','6a98b4'],.05+.18*((y-36)%6)+(.1 if (x-x0)%34==0 else 0))) for y in range(36,77) for x in range(x0,x0+65)]; f.R(x0-6,81,x0+70,83,CLA[2]); charco(f,x0-4,x0+80,YM+20,YM+90,1.05)
    # telon blanco para la foto del carnet
    x0=392; f.R(x0-2,34,x0+56,37,GRI[3]); f.G(x0,38,x0+54,YM+12,['ffffff','f4f6f8','dfe4ea','c4ccd4'],.02,.18,.30,.012); [f.px(x0+q,y,GRI[1]) for y in range(38,YM+13) for q in (0,54)]; f.R(x0,YM+12,x0+54,YM+12,GRI[2]); f.txt('FOTO',x0+27-f.ancho('FOTO',L3)//2,27,'8e1624',None,L3)
    for q,h in enumerate(range(52,124,12)): f.R(x0+48,h,x0+53,h,NEG[2]); 
    # afiches
    def afiche(x,y,a,b,k,L):
        f.R(x+1,y+1,x+a+1,y+b+1,PZ[4]); f.G(x,y,x+a,y+b,P(k),.0,.2,.25); f.R(x+3,y+3,x+a-3,y+10,'ffffff'); f.txt(L[0],x+a//2-f.ancho(L[0],L3)//2,y+4,P(k)[-1],None,L3)
        for i,t in enumerate(L[1:]): f.txt(t,x+a//2-f.ancho(t,L3)//2,y+14+i*8,'ffffff',None,L3)
    afiche(108,34,44,44,'azul',['CARNET','SONRIA','PERO','POCO']); afiche(162,34,44,44,'rojo',['BODAS','TRAIGA','ANILLOS','Y AMOR'])
    cierra(f,YM,PZ,'PASE NOMAS','azul',AZU[1],PZ); S.fondo(f)
    def modulo(w=232):                                         # meson con dos modulos de atencion y separador de vidrio
        g=Fa(w+6,84,9); by=79; suelo(g,2,w+3,by,5,125); g.G(3,38,w+2,by,PZ,.22,.12,.30,.02); g.R(3,by-4,w+2,by,PZ[5]); [g.R(x,40,x,by-5,PZ[4]) for x in range(3+w//4,w,w//4)]; [g.R(x+1,40,x+1,by-5,PZ[0]) for x in range(3+w//4,w,w//4)]
        g.G(1,26,w+4,36,CLA,.02,.12,.30); g.R(1,26,w+4,26,'ffffff'); g.R(1,37,w+4,38,PZ[5]); [g.mul(x,39+j,.66+.11*j) for x in range(3,w+3) for j in range(3)]
        for i in (0,1):
            o=i*(w//2); g.R(o+14,14,o+40,16,NEG[2]) if 0 else None
            caja(g,o+66,8,o+94,24,NEG,.2,.3,.3); g.R(o+68,10,o+92,21,'2f86bf'); g.R(o+68,10,o+92,11,'8fd0ee'); [g.R(o+71,14+q*3,o+88-q*4,14+q*3,'d8f0fc') for q in range(2)]; g.R(o+78,24,o+83,28,NEG[1]); g.R(o+72,28,o+90,29,NEG[1])
            g.G(o+18,28,o+34,33,BLA,.0,.3,.3); [g.R(o+20,29+q*2,o+31,29+q*2,GRI[3]) for q in range(2)]; g.R(o+42,24,o+46,30,ROJ[2]); g.R(o+43,18,o+43,24,AZU[1]); g.R(o+45,17,o+45,24,NEG[1]); g.G(o+52,27,o+60,31,NEG,.1,.4,.4); g.R(o+54,24,o+58,27,PINO[2])
            m=o+3+w//4; g.G(m-16,48,m+16,62,AZU,.35,.2,.3); g.R(m-16,48,m+16,48,AZU[0]); t='MODULO '+str(i+1); g.txt(t,m-g.ancho(t,L3)//2,53,'ffffff',None,L3)
        for y in range(2,27): [g.px(w//2+q,y,ramp(['eafaff','bfe4f0','8ab8c8'],.2+.3*q)) for q in range(3)]
        return g,by,(3,w+2,26)
    def butacas(n=4):
        g=Fa(n*24+8,40,3); by=35; suelo(g,3,n*24+4,by-1,4,115); g.R(4,24,n*24+3,26,GRI[3]); [g.R(x,26,x+2,by-1,GRI[4]) for x in (10,n*24-6)]
        for i in range(n):
            x=5+i*24; g.G(x,3,x+20,17,AZU,.18,.35,.35); g.R(x+1,3,x+19,3,AZU[0]); g.G(x-1,18,x+21,25,AZU,.05,.3,.45); g.R(x-1,18,x+21,18,AZU[0]); g.R(x-1,26,x+21,26,AZU[5]); [g.px(x+6+q*3,8,AZU[4]) for q in range(4)]
        return g,by,(4,n*24+3,12)
    def turnero():
        g=Fa(30,62,4); by=57; suelo(g,5,24,by-1,4,120); g.G(8,24,21,by,GRI,.1,.4,.3); g.G(4,4,25,26,ROJ,.1,.35,.35); g.R(4,4,25,4,ROJ[0]); g.R(8,8,21,15,'1c2028'); g.txt('412',15-g.ancho('412',L3)//2,10,'ffd040',None,L3); g.R(9,19,20,20,NEG[4]); g.G(11,20,18,30,BLA,.0,.2,.4); [g.R(12,23+q*2,16,23+q*2,GRI[3]) for q in range(3)]; return g,by,(6,23,10)
    def camara():
        g=Fa(34,70,6); by=64
        suelo(g,6,28,by-2,4,120); linea(g,17,28,7,by-2,NEG[2],2); linea(g,17,28,27,by-2,NEG[2],2); linea(g,17,28,17,by,NEG[1],2); g.G(6,10,28,27,NEG,.2,.35,.35); g.R(6,10,28,10,NEG[0]); g.G(11,5,22,10,NEG,.2,.3,.3); disco(g,17,18.5,6,6,lambda X,Y,d: GRI[2] if d>.75 else ramp(['8fd0ee','2f86bf','12263a'],.1+1.1*d)); g.px(15,16,'ffffff'); g.R(24,12,26,13,'e8413c'); return g,by,(8,26,8)
    def banquito():
        g=Fa(26,26,2); suelo(g,4,20,21,3,110); [g.R(x,12,x+1,21,GRI[3]) for x in (6,12,18)]; disco(g,12.5,9,9.5,5,lambda X,Y,d: ramp(NEG,.05+.6*d)); return g,22,(5,20,7)
    def archivo():
        g=Fa(44,78,8); by=73; suelo(g,3,40,by-1,4,120); caja(g,4,6,39,by,GRI,.22,.35,.3)
        for i in range(4): y=10+i*15; g.R(7,y,36,y+12,GRI[4]); g.G(8,y,36,y+11,GRI,.12,.35,.25); g.R(17,y+2,27,y+5,'ffffff'); g.R(18,y+3,18+(i*5+4)%8,y+3,GRI[4]); g.R(18,y+8,26,y+9,GRI[4])
        g.G(8,0,24,6,P('crema'),.1,.3,.4); g.G(10,-0,30,2,P('azul'),.2,.3,.3); return g,by,(4,39,14)
    S.pieza('modulo',modulo()); S.pieza('butacas',butacas()); S.pieza('turnero',turnero()); S.pieza('camara',camara()); S.pieza('banquito',banquito()); S.pieza('archivo',archivo()); S.pieza('planta',maceta(BLA,None,1.15,4)); S.pieza('monstera',maceta(PZ,None,1.0,17))
    S.pon('modulo',134,206); S.pon('archivo',12,YM+18); S.pon('archivo',52,YM+18); S.pon('banquito',406,YM+30); S.pon('camara',402,YM+98); S.pon('turnero',332,366)
    for x,y in ((64,276),(64,326),(382,290),(382,340)): S.pon('butacas',x,y)
    S.pon('planta',W-56,YM+20); S.pon('planta',12,H-26); S.pon('monstera',W-58,H-26)
    S.gente('funcionario',192,164); S.punto('modulo1',192,216,'Número B 037... ¿No tiene número? Entonces espere sentado, igual que todos.','Hablar'); S.punto('modulo2',308,216,'Cartel: VUELVO ALTIRO. Ya tiene telarañas.','Mirar')
    S.punto('turnero',347,372,'Le tocó el B 412. Van en el B 037.','Mirar'); S.punto('foto',419,176,'Telón de la foto: nadie en la historia ha salido bien aquí.','Mirar'); S.guarda(Q+'37_registro_civil.png')
if __name__=='__main__':
    for n in (sys.argv[1:] or ['colegio','bomberos','registro']): globals()[n]()
