# Club Social Los Compadres: patio con piso amarillo y negro en diagonal, quitasoles blancos y barra. 20 x 12 casillas.
from salon import *
S=Salon('club_compadres','Club Social Los Compadres'); W,H=S.W,S.H
AMA=['ffe07a','f7c53c','e8ab22','c98a18','97640f']; PIZ=['6a7078','4a5058','363b43','272b32','191c21']; CAO=['b86a44','94492c','70321e','4f2114','33140c','200c07']; MOS=['f6cf6a','e2ad3a','c98f24','a87217','7c5210']
MUR=['fdf3dc','f3e3c0','e6d1a6','d2b988','b09566']; ZN=['dfe6ea','bcc7ce','98a5ae','76848e','586670','3d4952']
YM=96                                                           # donde termina el muro del fondo
def fondo():
    f=Fa(W,H,31)
    # piso de baldosa: rombos amarillos de 4 palmetas y huinchas negras
    tono={}; P=46; HU=11
    for y in range(YM,372):
        for x in range(8,632):
            u,v=(x-320)+(y-200)*1.35,(x-320)-(y-200)*1.35; a,b=u%P,v%P; i,j=int(u//P),int(v//P)
            if a<HU or b<HU:
                q=(int(u//HU)*7+int(v//HU)*13)%97; t=.30+(q%9-4)*.018+r(.03); t+=.22 if (a<1.3 or b<1.3 or abs(a-HU)<.9 or abs(b-HU)<.9) else 0
                if (a<HU and b%11<1.1) or (b<HU and a%11<1.1): t+=.18
                k=ramp(PIZ,t)
            else:
                m=(P-HU)/2; c2=(int((a-HU)//m),int((b-HU)//m)); z=tono.setdefault((i,j,c2),random.uniform(-.09,.09)); t=.26+z+.10*(y-YM)/280+r(.03)
                e,g=(a-HU)%m,(b-HU)%m
                if e<1.2 or g<1.2: t+=.26
                elif e<2.6 or g<2.6: t-=.10
                k=ramp(AMA,t)
            f.px(x,y,k)
    for _ in range(1500): x,y=random.randint(9,630),random.randint(YM,370); f.mul(x,y,random.choice((.86,.92,1.06)))
    # corredores techados a los lados: baldosa mas fresca y en sombra
    for a,b in ((8,71),(568,631)):
        for y in range(YM,372):
            for x in range(a,b+1):
                u,v=(x-a)%16,(y-YM)%16; z=tono.setdefault((x//16,y//16,a),random.uniform(-.07,.07)); f.px(x,y,ramp(['d8a07a','bd7f58','a0643f','7e4a2c','5a321c'],.24+z+.2*(y-YM)/280+(.28 if u==0 or v==0 else -.07 if u==1 or v==1 else 0)+r(.03)))
        for y in range(YM,372): 
            for q in range(3): f.px((b if a<99 else a-0)+(q-1 if a<99 else q-1),y,ramp(PIZ,.2+.25*q))
    # el sol cae en diagonal: sombra del techo de la derecha
    for y in range(YM,372):
        for x in range(72,568):
            if x>470-(y-YM)*.25: f.mul(x,y,(.70,.71,.80))
            elif x>467-(y-YM)*.25: f.mul(x,y,.85)
    for a,b in ((8,72),(568,632)):
        for y in range(YM,372):
            for x in range(a,b): f.mul(x,y,(.86,.86,.92))
    # muro crema con zocalo mostaza
    f.G(8,30,631,68,MUR,.12,.22,.18,.014); f.G(8,69,631,YM-4,MOS,.16,.22,.22,.02)
    for x in range(8,632):
        f.px(x,68,MOS[4]); f.px(x,69,MOS[0]); 
        for j,k in enumerate((.3,.6,.9)): f.px(x,YM-3+j,ramp(PIZ,k))
    oscuro(f,8,631,30,14,.55); oscuro(f,8,631,YM,9,.55)
    # techo de zinc con cumbrera, alero de madera y canes
    for y in range(0,20):
        for x in range(W):
            u=(x-320)*(1+(19-y)*.006); q=(u%7)/7; f.px(x,y,ramp(ZN,.20+.42*abs(q-.35)*1.4+.016*y+.05*math.sin(x/47)+r(.02)))
    for x in range(0,W,58): 
        for y in range(20): f.mul(x+(y//6),y,.84)
    for x in range(W): f.px(x,9,ZN[4]); f.px(x,10,ZN[0]); f.px(x,0,ZN[0]); f.px(x,1,ZN[4])
    vetas(f,0,20,W-1,27,CAO,8,.18,largo=120)
    for x in range(W): f.px(x,20,CAO[0]); f.px(x,28,CAO[5]); f.px(x,29,CAO[4])
    for x in range(12,632,24):
        for y in range(28,35):
            for i in range(5): f.px(x+i,y,ramp(CAO,(.1,.3,.45,.6,.9)[i]+.03*(y-28)))
        f.R(x,35,x+4,35,CAO[5])
    # puertas del fondo: arco central al zaguan y dos puertas de dos hojas
    def puerta(x0,x1,y0,abierta=0):
        m=(x0+x1)/2; w=(x1-x0)/2
        for y in range(y0,YM):
            for x in range(x0-4,x1+5):
                d=abs(x-m)/(w+4); top=y0+7*d*d
                if y>=top:
                    e=min(x-(x0-4),x1+4-x); 
                    if e<4 or y<top+4: f.px(x,y,ramp(CAO,.12+.16*e+.1*(x>m)+r(.03)))
                    elif abierta:
                        f.px(x,y,ramp(['3a3f4c','262a34','171a21'],.2+.5*(y-y0)/50) if y<78 else ramp(['b98a62','8a6242','5e402a'],(y-78)/22+r(.05)))
                    else:
                        u=(x-x0)%((x1-x0)//2+1); b=(y-y0-4)%19; h=(x1-x0)//2+1; t=.34+r(.03)
                        if u in (0,h-1): t=.95
                        elif 3<u<h-4 and 3<b<17: t=.42 if (3<u<6 or b<6) else .22
                        f.px(x,y,ramp(CAO,t))
        if abierta:
            for y in range(56,82):                               # la calle al fondo
                for x in range(int(m)-9,int(m)+10): f.px(x,y,ramp(['cfeafc','e9dfc8','bfae92'],(y-56)/26))
            f.R(int(m)-7,72,int(m)+7,77,'c9d2d9'); f.R(int(m)-4,69,int(m)+4,72,'5f7384'); f.R(int(m)-6,77,int(m)-4,79,NEG[3]); f.R(int(m)+4,77,int(m)+6,79,NEG[3]); f.R(int(m)-7,74,int(m)+7,74,'8b98a2')
            for x in range(x0,x1+1): f.mul(x,YM-1,.8)
        else: f.R(int(m)+3,72,int(m)+4,75,ORO[1]); f.px(int(m)+3,72,ORO[0])
        for y in range(y0+8,YM): f.mul(x1+5,y,.72); f.mul(x1+6,y,.86)
    puerta(188,236,42,1); puerta(92,122,46); puerta(302,332,46)
    # rotulo de fierro sobre el muro
    grande(f,'LOS COMPADRES',246,37,['5a616c','3a404a','262b33'],NEG[4],L5,1); 
    # rueda de carreta con flores
    cx,cy=153,72
    for y in range(cy-24,cy+24):
        for x in range(cx-24,cx+24):
            d=((x-cx)**2+(y-cy)**2)**.5; a=math.atan2(y-cy,x-cx); s2=(a/(math.pi/6))%1; on=18<d<23.5 or d<5 or (d<19 and min(s2,1-s2)*d*(math.pi/6)<1.5)
            if on and y<YM-1: f.px(x,y,ramp(CAO,.30+.018*(x-cx+y-cy)+(.35 if d>22 or 18<d<19 else 0)+r(.05))); 
            elif d<24 and f.P[x,y][3] and d>16.5: f.mul(x,y,.86)
    disco(f,cx,cy,2.6,2.6,lambda x,y,d: MET[1] if x+y<cx+cy else MET[4])
    for n in range(34):
        a=math.radians(random.uniform(-150,-30)); q=random.uniform(17,25); x,y=round(cx+q*math.cos(a)),round(cy+q*math.sin(a)); k=random.choice((VER[1],VER[2],VER[3],AMA[0],AMA[1],'ff9a3c')); f.R(x,y,x+1,y+1,k); f.mul(x+1,y+2,.8)
    # faroles, cuadros, extintor, pizarra del menu
    for x in (80,284): f.farol(x,44)
    def cuadro(x,y,w,h,pint): 
        f.R(x,y,x+w,y+h,CAO[4]); f.R(x,y,x+w,y,CAO[0]); f.R(x+2,y+2,x+w-2,y+h-2,'f2e6c8'); pint(x+3,y+3,w-6,h-6); [f.mul(i,y+h+1,.75) for i in range(x+1,x+w+2)]; [f.mul(x+w+1,j,.8) for j in range(y+1,y+h+2)]
    def cerro(x,y,w,h):
        for j in range(h+1):
            for i in range(w+1): f.px(x+i,y+j,ramp(['8fd0ee','cfeaf7'],j/h) if j<h*.35+4*abs(math.sin(i/4.2)) else ramp(['b98a5e','8a5f3c','4c7a34'],(j-h*.3)/(h*.7)))
    def foto(x,y,w,h):
        f.G(x,y,x+w,y+h,['d9c6a0','a88e66','6e5636'],.1,.2,.4)
        for q in range(3): f.R(x+2+q*5,y+h-6,x+5+q*5,y+h,'3b2c1c'); f.R(x+3+q*5,y+h-9,x+4+q*5,y+h-7,'c9a178')
    cuadro(20,46,28,19,cerro); cuadro(244,46,28,19,cerro)
    f.R(338,56,342,70,'c22430'); f.R(338,56,338,70,'ff8a78'); f.R(339,53,341,55,NEG[2]); f.px(343,56,NEG[2]); f.R(338,61,342,63,'fffaf0')
    # barra a la derecha: muro negro con repisas de botellas, visera de liston y celosia
    f.G(352,30,560,78,NEG,.30,.2,.2,.02)
    for y0 in (46,61):
        for x in range(360,488):
            for j,k in enumerate((.05,.35,.6)): f.px(x,y0+13+j-1,ramp(PINO,k))
            f.mul(x,y0+15,.6)
        x=362
        while x<484:
            w=random.choice((4,4,5)); h=random.randint(7,11); ks=random.choice((['b8e07a','4c9438','184526'],['ffd79a','c87a2a','6a3a10'],['ff8a78','b01e2a','5c0e1a'],['eef8fc','a8cfe0','5f8aa2'],['fff2b0','e0a82a','7a4710'],['c9a0f0','6b3fa0','3a1e60'])); b=y0+11
            for y in range(b-h,b+1):
                for i in range(w):
                    if y<b-h+3 and i not in (w//2-1,w//2): continue
                    f.px(x+i,y,ramp(ks,.12+.7*i/w+.1*(y-b+h)/h))
            f.R(x+w//2-1,b-h-1,x+w//2,b-h-1,'2a313b'); f.R(x,b-4,x+w-1,b-2,'fffaf0'); f.px(x+1,b-3,ks[1]); x+=w+random.choice((1,2,2,3))
    # refrigerador de bebidas sin marca
    caja(f,496,44,534,94,NEG,.18,.3,.3); f.R(499,46,531,53,'c22430'); f.txt('HELADAS',501,47,'ffffff',None,L3); f.R(499,54,531,90,'cdeefc')
    for q in range(3):
        for x in range(500,530,5): 
            k=random.choice(('c22430','f0ae2a','4c9438','2f86bf','e86a2a')); f.R(x,57+q*12,x+3,63+q*12,k); f.R(x+1,55+q*12,x+2,57+q*12,k); f.px(x,58+q*12,'ffffff')
        f.R(499,64+q*12,531,64+q*12,'8fb8c8')
    for k in range(18): f.px(504+k,88-k*1,'f4fcff'); f.px(505+k,88-k,'e4f6fd')
    f.R(529,66,530,78,MET[1])
    # celosia de listones sobre la barra
    for y in range(24,43):
        x0=346-(42-y)//2; x1=566+(42-y)//2
        for x in range(x0,x1+1):
            u=(x-456)*(1-(y-24)*.004); q=u%7; f.px(x,y,ramp(PINO,.10+.13*q+.012*(y-24)) if q<4.2 else ramp(NEG,.55+.1*q/7))
    for x in range(336,576): 
        for y,k in ((23,1),(24,0),(33,2),(42,1),(43,3),(44,4)):
            if 346-(42-min(y,42))//2<=x<=566+(42-min(y,42))//2: f.px(x,y,NEG[k])
    oscuro(f,352,560,45,6,.55)
    # puerta y cuadro del corredor derecho
    puerta(584,612,46); 
    # muros laterales y de entrada
    for y in range(H):
        for i in range(8): f.px(i,y,ramp(MOS,.35+.05*i+r(.012))); f.px(W-8+i,y,ramp(MOS,.80-.05*i+r(.012)))
        f.px(7,y,PIZ[3]); f.px(W-8,y,PIZ[3])
    for y in range(YM,370):
        for j in range(8): f.mul(8+j,y,.74+.03*j)
    for x in range(W):
        for y in range(368,384): f.px(x,y,ramp(MOS,.22+.03*(y-368)+r(.012)))
        f.px(x,368,'ffeeb8'); f.px(x,369,PIZ[2]); f.px(x,370,PIZ[3])
    # porton de entrada abierto, con el pasillo de ladrillo
    f.R(278,364,362,383,CAO[3]); 
    for y in range(366,384):
        for x in range(284,357):
            b=(y-366)//5; u=(x+(b%2)*6)%12; f.px(x,y,ramp(['d97b5c','b85a40','8f3f2c','62281c'],.28+r(.07)+(.4 if u==0 or (y-366)%5==0 else 0)))
    for x0 in (278,357):
        for y in range(362,384):
            for i in range(6): f.px(x0+i,y,ramp(CAO,(.05,.25,.4,.5,.65,.9)[i]))
    # felpudo
    for y in range(338,361):
        for x in range(272,369):
            b=min(x-272,368-x,y-338,360-y); f.px(x,y,ramp(['7a2430','5f1822','430f17'],.3+r(.1)+.2*((x+y)%2)) if b>2 else c(ORO[2] if b==1 else '2c0a10'))
    f.txt('LOS COMPADRES',320-f.ancho('LOS COMPADRES')//2,346,ORO[:3],'2c0a10')
    for x in range(272,369): f.mul(x,361,.7)
    # macetones pegados al corredor
    return f
def barra():                                                    # meson de la barra: frente blanco granulado y cubierta negra
    f=Fa(212,62,8); by=57; suelo(f,2,208,by,4,125)
    for y in range(22,by+1):
        for x in range(2,209): f.px(x,y,ramp(BLA,.10+.12*(x-2)/206+.20*(y-22)/36+r(.06)))
    for x in range(2,209):
        for j,k in enumerate((.02,.10,.16,.20,.26,.30,.60,.75,.9)): f.px(x,13+j,ramp(NEG,k+.08*(x-2)/206+r(.015)))
        f.mul(x,22,.62); f.mul(x,23,.8); f.mul(x,24,.9)
        for j in range(4): f.px(x,by-3+j,ramp(PIZ,.3+.16*j))
    for x in range(6,206,17): f.R(x,14,x+6,14,'8b98a2')
    # emblema propio: dos copas
    for q in (-1,1):
        cx=105+q*9
        for j in range(8): 
            w=5-j*.55; [f.px(x,31+j,ramp(ORO,.15+.07*(x-cx+5)+.05*j)) for x in range(round(cx-w),round(cx+w)+1)]
        f.R(cx,39,cx,45,ORO[2]); f.R(cx-3,46,cx+3,46,ORO[3])
    f.R(103,28,107,28,ORO[1]); f.R(105,26,105,30,ORO[1])
    # cosas sobre la cubierta: vasos boca abajo, servilletero, caja, naranjas
    f.R(14,8,40,16,'e8b81a'); f.R(14,8,40,8,'ffe07a'); [f.R(16+i*4,11,17+i*4,14,'97640f') for i in range(6)]
    for i in range(6): f.R(15+i*4,2,17+i*4,8,'dff3fc'); f.px(15+i*4,3,'ffffff'); f.px(17+i*4,6,'8fb8c8')
    f.R(58,8,66,16,MET[2]); f.R(59,9,65,13,'ffffff'); f.R(58,8,66,8,MET[0])
    f.R(150,3,172,15,NEG[2]); f.R(152,4,170,12,'5bb6e0'); f.R(153,5,162,6,'ffffff'); f.R(153,8,167,8,'d8f0fc'); f.R(150,3,172,3,NEG[0])
    disco(f,190,13,9,3.4,lambda x,y,d: ramp(COB,.3+.4*d)); [disco(f,x,y,3.2,3.2,lambda X,Y,d:ramp(['ffd08a','ff9a2e','d86a12'],.15+.6*d)) for x,y in ((186,10),(193,10),(190,7))]
    return f,by,(2,209,26)
def lampara():                                                  # globo de bronce calado, chico para no tapar a quien atiende
    f=Fa(24,40,5); cx=12
    f.R(cx,0,cx,22,NEG[2]); f.R(cx-2,20,cx+2,23,ORO[3])
    disco(f,cx,30,7,7,lambda x,y,d: 'fff2b0' if (x*2+y*3)%5==0 and d<.8 else ramp(COB,.12+.03*(x-cx+y-20)+.25*d)); f.R(cx-4,26,cx-3,27,'ffe8c8')
    return f,38,None
def poste():
    f=Fa(18,120,5); pie=115; suelo(f,4,13,pie,4,120)
    for y in range(4,pie):
        for i in range(8): f.px(5+i,y,ramp(CAO,(.05,.2,.32,.4,.5,.62,.8,.95)[i]+r(.025)))
    for y0,y1,e in ((2,9,2),(pie-9,pie,2)):
        for y in range(y0,y1+1):
            for x in range(5-e,13+e): f.px(x,y,ramp(CAO if y0<9 else PIZ,.1+.06*(x-3)+.03*(y-y0)))
        f.R(5-e,y0,12+e,y0,CAO[0] if y0<9 else PIZ[0])
    return f,pie,(4,14,8)
def comida(n):
    def g(f,x0,y0,x1,y1):
        m=(x0+x1)//2; y=(y0+y1)//2
        f.R(m-2,y-6,m+2,y-1,'fffaf0'); f.R(m-2,y-6,m+2,y-6,'ffffff'); f.R(m-3,y-1,m+3,y,'b2bdc5')
        if n: plato(f,x0+14,y+4,*(('e8413c','7fbf4a'),('b8741a','fff2b0'))[n-1]); plato(f,x1-14,y-3,'c9743a','7fbf4a'); vaso(f,x0+25,y-3,'f0ae2a'); vaso(f,x1-28,y+9,'c22430')
    return g
S.fondo(fondo()); S.pieza('barra',barra()); S.pieza('lampara',lampara()); S.pieza('poste',poste())
for n in (0,1,2): S.pieza(f'mesa{n}',mesa(62,28,PINO,None,comida(n),40+n))
for k in ('sur','norte','este','oeste'): S.pieza('silla_'+k,silla(PINO,k,['f0a050','d9803a','b8622a','8e481c'],5))
S.pieza('quitasol',quitasol(BLA)); S.pieza('maceta',maceta(['d98a5c','bd6a40','984e2c','70361c','4c2210'],None,1.0,9)); S.pieza('maceta_flor',maceta(['d98a5c','bd6a40','984e2c','70361c','4c2210'],['ffb0d8','ec4a9a','a8206a'],1.05,14))
S.pon('barra',350,140)
for x in (372,424,476,545): S.pon('lampara',x-12,84)
for x in (63,559): S.pon('poste',x,150); S.pon('poste',x,366)
def grupo(x,y,n,sil='no',q=0):                                 # x izquierda de la mesa, y de los pies
    S.pon(f'mesa{n}',x,y)
    if 'n' in sil: S.pon('silla_sur',x+7,y-31); S.pon('silla_sur',x+36,y-31)
    if 's' in sil: S.pon('silla_norte',x+7,y+16); S.pon('silla_norte',x+36,y+16)
    if 'l' in sil: S.pon('silla_este',x-22,y-4)
    if 'r' in sil: S.pon('silla_oeste',x+65,y-4)
grupo(112,196,1,'nslr'); grupo(112,304,0,'nslr'); grupo(218,196,0,'nslr')
grupo(396,232,2,'nslr'); grupo(396,322,0,'nslr')
S.pon('quitasol',88,150+100); S.pon('quitasol',196,250)
S.pon('maceta_flor',14,130); S.pon('maceta',14,356); S.pon('maceta',588,356); S.pon('maceta_flor',588,130); S.pon('maceta',250,122)
S.gente('barman',450,108); S.gente('conny',320,280,3,'arriba',1)
S.muro(0,0,640,108); S.muro(0,0,8,384); S.muro(632,0,640,384); S.muro(0,366,278,384); S.muro(362,366,640,384)
S.ent=(320,346); S.sal=(284,368,356,384)
S.punto('barra',450,152,'¡Buenas, compadre! Hoy hay jugo natural y mote con huesillos.','Hablar'); S.punto('rueda',153,112,'Rueda de una carreta antigua del pueblo.','Mirar')
S.guarda('Reports/QA_Capturas/interiores/13_club_compadres.png')
