# Restaurante El Reloj Atrasado: patio de muros rojos, palmera, malla de sombra y sillas menta. 20 x 12 casillas.
from salon import *
S=Salon('reloj_atrasado','Restaurante El Reloj Atrasado',640,384); W,H=S.W,S.H; YM=112
FRA=['f07a78','d64a52','b83044','8e1f34','641426','420c1a']; GRI=['cfc6bc','b0a69c','90877f','70685f','504942','37312c']; MEN=['d8f4e4','a4dcc0','6cbc98','44947a','2c6a58','184438']; VET=['7a6a4c','5c4e36','423724','2c2416','1c160e','100c08']
def fondo():
    f=Fa(W,H,91)
    # piso de piedra laja en tonos grises
    random.seed(4); C=[(gx*27+(13 if gy%2 else 0)+random.uniform(-8,8),YM-8+gy*20+random.uniform(-6,6),random.uniform(-.12,.12)) for gy in range(16) for gx in range(25)]; import numpy as np
    A=np.array([(a,b*1.35) for a,b,_ in C]); ys,xs=np.mgrid[YM:H-14,8:W-8]; D=((xs[...,None]-A[:,0])**2+(ys[...,None]*1.35-A[:,1])**2); o=np.argsort(D,axis=2)[...,:2]; d1=np.take_along_axis(D,o[...,:1],2)[...,0]**.5; d2=np.take_along_axis(D,o[...,1:2],2)[...,0]**.5
    random.seed(9)
    for j in range(D.shape[0]):
        for i in range(D.shape[1]):
            e=d2[j,i]-d1[j,i]; n=o[j,i,0]; t=.28+C[n][2]+.12*j/D.shape[0]+r(.04)+(.42 if e<1.6 else .12 if e<3 else -.07 if e<4.4 else 0); f.px(8+i,YM+j,ramp(GRI if C[n][2]<.07 else ['d8b8a0','b8927a','946c58','6c4a3c','4a3028','30201a'],t))
    # muros rojos con textura de estuco; a la izquierda, repisas de colores con maceteros
    f.G(8,14,631,YM-7,FRA,.16,.26,.24,.05)
    for _ in range(700): x,y=random.randint(9,630),random.randint(16,YM-9); [f.mul(x+q,y,random.choice((.92,1.06))) for q in range(random.randint(1,4))]
    for x in range(8,632):
        for j in range(7): f.px(x,YM-7+j,ramp(FRA,.62+.05*j))
        f.px(x,YM-8,FRA[0])
        for j,k in enumerate((.05,.2,.35,.55,.8)): f.px(x,9+j,ramp(CRE,k))
    oscuro(f,8,631,14,8,.7); oscuro(f,8,631,YM,9,.55)
    # luz de sol en diagonal sobre el muro
    for y in range(14,YM-7):
        for x in range(8,632):
            u=x+(y*1.4); 
            if 330<u<455: f.mul(x,y,(1.16,1.12,1.08))
    # ventanas con postigos y puerta de madera oscura
    def hueco(x0,x1,y0,y1,puerta=0):
        caja(f,x0-6,y0-6,x1+6,y1+(0 if puerta else 5),VET,.18,.3,.3); 
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): f.px(x,y,ramp(['4a6a78','2a4454','162834','0c1820'],.15+.5*(y-y0)/(y1-y0)+(-.2 if (x+y)%31<6 else 0)))
        m=(x0+x1)//2
        for y in range(y0,y1+1): f.R(m-1,y,m+1,y,VET[1]); f.px(m+1,y,VET[3])
        for y in range(y0+(14 if puerta else 12),y1,14 if puerta else 12): f.R(x0,y,x1,y+1,VET[1]); f.R(x0,y+1,x1,y+1,VET[3])
        if puerta:
            for a,b in ((x0,m-2),(m+2,x1)): caja(f,a,y1-26,b,y1,VET,.25,.3,.3); caja(f,a+3,y1-22,b-3,y1-5,VET,.4,.2,.2)
            f.R(m-4,y1-34,m-3,y1-30,ORO[1]); f.R(m+3,y1-34,m+4,y1-30,ORO[2])
        [f.mul(x1+7,y,.7) for y in range(y0,y1)]
        if not puerta: f.R(x0-8,y1+3,x1+8,y1+6,VET[0]); f.R(x0-8,y1+7,x1+8,y1+7,VET[4])
    hueco(374,410,34,82); hueco(560,606,36,YM-1,1); hueco(432,466,34,82)
    # repisas de colores a la izquierda
    for n,y0 in enumerate((44,66,88)):
        ks=(['ffe07a','e8a820','a06a10','5a3a08'],['b8e07a','6cab3c','3a6c20','1e4010'],['ffb87a','e8762a','a04814','5a2408'])[n]
        for x in range(20,150): [f.px(x,y0+j,ramp(ks,k)) for j,k in enumerate((.02,.25,.4,.8))]; f.mul(x,y0+4,.65); f.mul(x,y0+5,.8)
        for i,x in enumerate(range(26,140,20)):
            f.G(x,y0-9,x+10,y0-1,(['d98a5c','bd6a40','8a4224','5a2814'],['8fd0ee','3a90c4','1e5a86','0f3350'],['fffaf0','e6dac4','b8a282','7a684c'])[(i+n)%3],.1,.4,.3); f.R(x-1,y0-10,x+11,y0-9,'4a3020' if (i+n)%3 else 'f0b088')
            for q in range(26): a=random.uniform(-math.pi,0); L=random.uniform(2,8); f.R(round(x+5+L*math.cos(a)),round(y0-10+L*math.sin(a)),round(x+6+L*math.cos(a)),round(y0-10+L*math.sin(a)),ramp(VER,.15+random.random()*.6))
            if (i*3+n)%2: [f.R(x+random.randint(-1,9),y0-10-random.randint(2,7),x+random.randint(-1,9)+1,y0-10-random.randint(2,7)+1,random.choice(('ff6a9a','ffd75a','ffffff','ff8a4a'))) for _ in range(5)]
    # reloj grande atrasado: emblema del local
    cx,cy=230,58
    disco(f,cx,cy,31,31,lambda x,y,d: ramp(VET,.25+.4*((x-cx+y-cy)+44)/88) if d>.80 else ramp(ORO,.1+.012*(x-cx+31)) if d>.74 else ramp(CRE,.02+.22*d+.004*(x-cx)))
    [f.mul(cx+q,cy+32+j,.8+.06*j) for q in range(-20,26) for j in range(3)]
    for h in range(12):
        a=math.radians(h*30); linea(f,round(cx+19*math.sin(a)),round(cy-19*math.cos(a)),round(cx+22*math.sin(a)),round(cy-22*math.cos(a)),NEG[3],2 if h%3==0 else 1)
    linea(f,cx,cy,cx-9,cy-9,NEG[3],2); linea(f,cx,cy,cx+4,cy-17,NEG[3],2); disco(f,cx+.5,cy,2.4,2.4,lambda x,y,d:'c22430'); [f.px(cx-7+q,cy+11,'8a7458') for q in range(0)]; f.txt('TARDE',cx-f.ancho('TARDE',L3)//2,cy+9,'8a7458',None,L3)
    grande(f,'EL RELOJ',270,38,ORO[:3],'5a2a08'); grande(f,'ATRASADO',270,58,['fffaf0','f7efdf','ebe0ca'],'5a1420') if 0 else None
    # pizarritas colgantes con el menu
    f.R(488,30,489,92,'c8a070'); f.R(530,30,531,92,'c8a070')
    for i,t in enumerate(('CABRITO','LEGUMBRES','PESCADO','PARRILLA')): y=32+i*16; caja(f,482,y,537,y+11,NEG,.25,.3,.3); f.txt(t,510-f.ancho(t,L3)//2,y+3,('fffaf0','ffe07a','a4dcc0','ffb8a0')[i],None,L3); f.mul(500,y+12,.7)
    # bloque rojo con jardinera (como el de la foto)
    # malla de sombra negra arriba, recogida en ondas
    for x in range(W):
        cae=13+7*abs(math.sin(x/61))+(2 if x%2 else 0)
        for y in range(0,int(cae)): f.px(x,y,ramp(['4a4640','322e2a','1e1b18'],.2+.6*y/cae+(.18 if (x+y)%3==0 else 0)))
        f.mul(x,int(cae),.7)
    for x in range(8,W-8,26):                                    # luces de guirnalda
        y=round(17+6*abs(math.sin(x/61))+3*math.sin(x/9)); f.px(x,y-2,NEG[3]); f.R(x-1,y-1,x+1,y+1,'ffe9a0'); f.px(x,y,'ffffff'); [f.mul(x+i,y+j,1.16) for i in range(-5,6) for j in range(-5,6) if 3<i*i+j*j<28]
    # manchas de sombra de la malla en el piso y rayos de sol
    for y in range(YM,H-14):
        for x in range(8,W-8):
            u=(x+y*.8)/70; q=.90+.12*(math.sin(u)>.25); f.mul(x,y,(q,q*.99,q*.97 if q>1 else q*1.03))
    for y in range(H):
        for i in range(8): f.px(i,y,ramp(FRA,.42+.05*i+r(.02))); f.px(W-8+i,y,ramp(FRA,.90-.05*i+r(.02)))
        f.px(7,y,FRA[4]); f.px(W-8,y,FRA[5])
    for y in range(YM,H-16): 
        for j in range(8): f.mul(8+j,y,.72+.03*j)
    for x in range(W):
        for y in range(H-16,H): f.px(x,y,ramp(FRA,.24+.035*(y-H+16)+r(.02)))
        f.px(x,H-16,'ffc0b8'); f.px(x,H-15,FRA[3]); f.px(x,H-14,FRA[4])
    # portada tallada de la entrada
    f.R(272,H-22,368,H-1,VET[3])
    for x0 in (272,354):
        for y in range(H-24,H):
            for i in range(15): f.px(x0+i,y,ramp(PINO,.18+.05*i+(.25 if i%4==3 else 0)))
        f.R(x0-1,H-25,x0+15,H-23,PINO[0]); f.R(x0-1,H-22,x0+15,H-22,PINO[4])
    for y in range(H-18,H):
        for x in range(288,353): f.px(x,y,ramp(['fff2d0','e8d0a0','c8a878'],.1+.04*(y-H+18))) if 296<x<344 else f.px(x,y,ramp(FRA,.3+.05*(x%8)))
    for y in range(H-46,H-24):
        for x in range(258,383):
            b=min(x-258,382-x,y-H+46,H-25-y); f.px(x,y,ramp(['4a3020','342014','20120a'],.3+r(.1)+.2*((x+y)%2)) if b>2 else c(ORO[2] if b==1 else '180c06'))
    f.txt('EL RELOJ ATRASADO',320-f.ancho('EL RELOJ ATRASADO')//2,H-39,ORO[:3],'180c06'); [f.mul(x,H-24,.7) for x in range(258,383)]
    return f
def palmera():
    f=Fa(150,190,12); cx=74; pie=184; suelo(f,44,104,pie-3,7,120)
    disco(f,cx,pie-6,28,8,lambda x,y,d: ramp(['e8e0d4','c8beb0','9c9284','6c6458'],.15+.3*d+.012*(x-46)) if d>.62 else ramp(['8a6040','5e3e28','3c2618'],.3+r(.2)))
    for y in range(58,pie-6):                                    # tronco con cicatrices de hojas
        w=8+2.2*((y-58)/120)**2+ (1.6 if (y//7)%2 else 0)
        for x in range(round(cx-w),round(cx+w)+1): e=(x-cx+w)/(2*w); f.px(x,y,ramp(['b8905c','94703f','6c4e2a','48321a','2c1d0e'],.12+.62*e+(.25 if (y+abs(x-cx)//2)%7==0 else -.08 if (y+abs(x-cx)//2)%7==1 else 0)+r(.05)))
    hojas=[(a,random.uniform(56,70)) for a in range(-200,21,18)]
    for n,(a,L) in enumerate(sorted(hojas,key=lambda q:-abs(q[0]+90))):
        ra=math.radians(a); k0=random.uniform(-.06,.1)
        for q in range(int(L)*2):
            u=q/(L*2); x=cx+math.cos(ra)*L*u; y=56+math.sin(ra)*L*.80*u+34*u*u*(.4+.6*abs(math.cos(ra)))
            f.R(round(x),round(y),round(x),round(y)+1,ramp(VER,.18+k0))
            if u>.12:                                            # foliolos
                l=15*math.sin(math.pi*min(1,u*.9+.08))
                for sg in (-1,1):
                    b=ra+sg*(1.05-.3*u); 
                    for z in range(int(l)): X=x+math.cos(b)*z; Y=y+math.sin(b)*z*.8+z*z*.035; f.px(round(X),round(Y),ramp(VER,.30+k0+(.16 if sg*math.cos(ra)>0 else 0)+.25*z/l+(.12 if q%4>1 else 0)))
    for _ in range(26): x,y=cx+random.randint(-9,9),60+random.randint(0,12); disco(f,x,y,2.2,2.2,lambda X,Y,d: ramp(['ffc86a','e08a2a','9a4c12'],.1+.7*d))
    return f,pie,(cx-24,cx+24,14)
def bloque():                                                   # mueble rojo con jardinera encima
    f=Fa(84,96,5); by=91; suelo(f,3,80,by,4,125); f.G(4,36,79,by,FRA,.10,.30,.30,.04); f.R(4,36,79,36,FRA[0]); f.R(76,36,79,by,FRA[3]); f.R(4,by-4,79,by,FRA[4]); f.G(2,30,81,37,VET,.1,.3,.3); f.R(2,30,81,30,VET[0])
    for n in range(26):
        x=8+n*2.7; a=random.uniform(-2.4,-.7); L=random.uniform(9,24); k=random.uniform(-.1,.15)
        for q in range(int(L*2)): u=q/(L*2); X=x+math.cos(a)*L*u; Y=30+math.sin(a)*L*u+8*u*u; w=2*math.sin(math.pi*min(1,u+.06)); [f.px(round(X+e),round(Y),ramp(VER,.3+k+.1*e)) for e in range(-1,2) if abs(e)<=w]
        if n%3==0: [f.px(round(X)+i,round(Y)+j,'ff8ab0' if i+j<1 else 'c83a70') for i,j in ((0,0),(1,0),(0,1),(1,1),(-1,0))]
    for n,x in enumerate((8,62)):                                # maceteros colgando
        for q in range(14): f.px(x+random.randint(0,12),38+random.randint(0,12),ramp(VER,random.random()*.8))
    cx,cy=41,62; disco(f,cx,cy,15,15,lambda x,y,d:'fffaf0' if d>.72 else None); disco(f,cx,cy,1.6,1.6,lambda x,y,d:'fffaf0'); linea(f,cx,cy,cx-5,cy-4,'fffaf0',2); linea(f,cx,cy,cx+2,cy-9,'fffaf0',2); [f.px(cx+round(10*math.sin(math.radians(a))),cy-round(10*math.cos(math.radians(a))),'fffaf0') for a in range(0,360,30)]
    return f,by,(4,79,22)
def redonda(n):                                                 # mesa redonda de fierro negro
    f=Fa(58,52,n+3); cx=29; pie=47; suelo(f,14,44,pie-1,4,120); f.R(cx-2,24,cx+2,pie-3,NEG[2]); f.R(cx-2,24,cx-2,pie-3,NEG[0]); [f.R(cx+q,pie-3,cx+q+4,pie-1,NEG[2]) for q in (-14,-2,10)]; f.R(cx-12,pie-4,cx+12,pie-3,NEG[1])
    disco(f,cx,20,26,13,lambda x,y,d: NEG[4]); disco(f,cx,17,26,13,lambda x,y,d: NEG[0] if d>.90 else ramp(NEG,.28+.010*(x-3)+.012*(y-4)+(.22 if (x%4==0 and y%3==0) else 0))); disco(f,cx,17,26,13,lambda x,y,d: '8b98a2' if d>.93 and x+y*2<cx+30 else None)
    f.R(cx-3,8,cx+2,17,'c22430'); f.R(cx-3,8,cx-3,17,'ff8a78'); f.R(cx-2,5,cx+1,8,'c22430'); f.R(cx-3,12,cx+2,13,'8e1624')
    if n: plato(f,cx-15,19,'a8562a','e8d08a'); plato(f,cx+15,16,'e8413c','7fbf4a'); vaso(f,cx-7,26,'8a1424'); vaso(f,cx+6,26,'f0ae2a')
    return f,pie,(6,52,18)
def larga():
    def g(f,x0,y0,x1,y1):
        for i,x in enumerate(range(x0+16,x1-8,30)): plato(f,x,y0+8,('b8743a','e8413c','d9b85a','6c9a3a')[i%4],'7fbf4a'); vaso(f,x+9,y0+18,('8a1424','f0ae2a')[i%2])
        m=(x0+x1)//2; f.R(m-8,y0+1,m+8,y0+7,'c9743a'); f.R(m-8,y0+1,m+8,y0+1,'ffd79a'); [disco(f,m-5+q*5,y0+1,3,2.4,lambda x,y,d: ramp(['ffdc9a','d9924a','8a5020'],.1+.6*d)) for q in range(3)]
    return mesa(140,30,PINO,None,g,17)
S.fondo(fondo()); S.pieza('palmera',palmera()); S.pieza('bloque',bloque()); S.pieza('redonda0',redonda(0)); S.pieza('redonda1',redonda(1)); S.pieza('larga',larga())
for k in ('sur','norte','este','oeste'): S.pieza('silla_'+k,silla(MEN,k,None,5)); S.pieza('negra_'+k,silla(['7a848e','4a525c','30363e','20252b','14171c','0a0c0f'],k,['c8a070','a07a4a','785630','543a1e'],6))
S.pieza('maceta',maceta(['d98a5c','bd6a40','984e2c','70361c','4c2210'],['ffb0d8','ec4a9a','a8206a'],1.05,14)); S.pieza('palma',maceta(CRE,None,1.25,19))
def redondas(x,y,n):
    S.pon(f'redonda{n}',x,y); S.pon('silla_este',x-26,y-6); S.pon('silla_oeste',x+54,y-6); S.pon('silla_sur',x+14,y-27); S.pon('silla_norte',x+14,y+18)
redondas(94,214,1); redondas(94,316,0); redondas(470,316,1); redondas(236,250,0)
S.pon('larga',390,206)
for q in range(4): S.pon('negra_sur',400+q*33,206-33); S.pon('negra_norte',400+q*33,206+16)
S.pon('bloque',498,146) if 0 else None
S.pon('palmera',-24+16,190+0) if 0 else S.pon('palmera',530,384-22)
S.pon('bloque',14,150); S.pon('maceta',378,136); S.pon('maceta',508,136); S.pon('palma',14,362); S.pon('maceta',384,364)
S.gente('garzon_joven',318,170); S.gente('conny',320,300,3,'arriba',1)
S.muro(0,0,640,120); S.muro(0,0,8,384); S.muro(632,0,640,384); S.muro(0,366,288,384); S.muro(352,366,640,384)
S.ent=(320,340); S.sal=(296,368,344,384)
S.punto('garzon',318,182,'¡Llegó justo! Acá el reloj siempre va atrasado, así que nadie llega tarde.','Hablar'); S.punto('reloj',230,122,'Marca las once y doce desde que abrió el restaurante.','Mirar')
S.guarda('Reports/QA_Capturas/interiores/36_reloj_atrasado.png')
