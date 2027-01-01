# Hotel Viento Tibio: balcon del segundo piso con las puertas de las piezas; cada pieza es su propio mapa.
from hotel_piezas import *
BEI=['fff0d2','f2dab2','dfc092','bf9c6c','8e6e46']; MAD=['f0b078','cc7c44','a4562a','78381a','4e200e']; GRI=['f2f6fa','d2dae2','acb8c4','808e9c','586674']; CHO=['8a5a44','64392a','46241a','2e1610','1c0c08']; NAR=['ffd08a','ffa032','ec7a14','b85208','7c3204']; CRM=['fffcf4','f2eadc','ddd0bc','b8a68e','8a7862']
def vidrio(f,X,Y,x0,x1,y0,y1,s=0):                              # jardin visto por la ventana: arboles, muro de piedra y agaves
    v=(Y-y0)/(y1-y0); n=math.sin(X*.23+s)*math.sin(Y*.19+s*2)+.6*math.sin(X*.61-Y*.43+s)
    if v<.42: k=ramp(['eefcf0','bce8b0','74bc6a','3e8a44'],.25+.30*n+r(.10)) if n>-.35+v*.2 else ramp(['ffffff','dff2ff'],v+r(.05))
    elif v<.74: a,b=(X+int(Y//6%2)*4)%9,Y%6; k=ramp(PIED,.22+.10*math.sin(X//9*3+Y//6*5)+(.30 if a==0 or b==0 else 0)+r(.05)); n>.75 and (k:=ramp(HOJA,.3+r(.1)))
    else: k=ramp(HOJA,.18+.35*abs(math.sin(X*.5+Y*.35+s))+r(.08))
    f.px(X,Y,k)
def arcov(f,cx,mh,y0,y1,s=0,fuera=0):                           # ventana de madera miel en arco rebajado; fuera=1 se ve la cortina tras el vidrio
    def D_(X,Y,m=0): t=(X-cx)/(mh+m); return abs(t)<=1 and y0+13-13*math.sqrt(max(0,1-t*t))**1.2-m<=Y<=y1+m
    for Y in range(y0-8,y1+7):
        for X in range(cx-mh-6,cx+mh+7):
            if D_(X,Y):
                e=X-cx; u=abs(e)
                if u<2.5 or u>mh-4 or 14<Y-y0<19 or Y>y1-5: f.px(X,Y,ramp(MAD,.16+(.20 if e>0 else 0)+(.30 if u in(2,mh-4) or Y-y0 in(18,) or Y==y1-4 else 0)+r(.04)))
                elif fuera:
                    w=math.sin(((Y-y0)/(y1-y0))*3.0)*mh*.30; c0=u>mh*.34+w*.5
                    f.px(X,Y,ramp(GRI,.10+.45*abs(math.sin(X*.55+(Y-y0)*.05*(1 if e<0 else -1)))+.12*(Y-y0)/(y1-y0)) if c0 else ramp(['8ea4b4','5c7484','38505e','203440'],.15+.5*(Y-y0)/(y1-y0)+(-.22 if (X+Y)%27<5 else 0)+r(.03)))
                else: vidrio(f,X,Y,cx-mh,cx+mh,y0,y1,s); (X*1.0+Y)%37<4 and f.px(X,Y,mez(f.P[X,Y],(255,255,255),.30))
            elif D_(X,Y,5): f.px(X,Y,ramp(MAD,.04+(.22 if X>cx else 0)+(.32 if not D_(X,Y,4) else 0)+r(.03)))
    for Y in range(y0,y1+1):
        for X in range(cx-mh,cx+mh+1): D_(X,Y) and not D_(X-3,Y-4) and f.mul(X,Y,.70)
    f.R(cx-mh-9,y1+5,cx+mh+9,y1+8,BEI[0] if fuera else CRM[0]); f.R(cx-mh-9,y1+9,cx+mh+9,y1+9,BEI[3]); [f.mul(x,y1+10+j,.74+.08*j) for x in range(cx-mh-7,cx+mh+12) for j in range(3)]
def cortinas(f,cx,mh,YM):                                       # cortinas grises recogidas con amarra
    for s in (-1,1):
        for Y in range(20,YM-3):
            t=(Y-20)/(YM-23); w=30-17*math.sin(min(1,t/.64)*math.pi/2)**2 if t<.64 else 13+7*((t-.64)/.36)**.7
            for i in range(int(w)): X=cx+s*(mh+20-i); f.px(X,Y,ramp(GRI,.05+.46*abs(math.sin(i*(.62+.22*math.sin(t*3))+t*1.4))**1.3+.10*t+(.10 if s>0 else 0)+r(.025)))
            for q in range(3): X=cx+s*(mh+20-int(w))-(-s)*q*0; Y%1==0 and f.mul(X+(-s)*(q+1),Y,.80+.05*q)
        Y=20+round((YM-23)*.64); [f.px(cx+s*(mh+21-i),Y+j+round(i*.15),ramp(GRI,.02+.16*j)) for i in range(16) for j in range(-3,4)]
    f.R(cx-mh-26,17,cx+mh+26,19,NEG[2]); f.R(cx-mh-26,17,cx+mh+26,17,NEG[0])
def cono(f,x,y):                                                # lampara negra de muro que alumbra hacia arriba
    for Y in range(y-46,y+6):
        for X in range(x-30,x+31): d=math.hypot((X-x)/28,(Y-y+14)/32); d<1 and Y<y+4 and f.mul(X,Y,(1+.10*(1-d),1+.02*(1-d),1-.24*(1-d)**1.3))
    for j in range(17): w=5.4-j*.23; [f.px(round(x+e),y+j,ramp(NEG,.10+.55*(e+w)/(2*w)+r(.03))) for e in range(-6,7) if abs(e)<=w]
    mancha(f,x,y,5.4,1.8,lambda a:1,['ffffff','fff0c0','ffd880'],a=.1); mancha(f,x,y+20,3.6,3.6,lambda a:1,NEG,a=.2)
def listado(f,x0,x1,y0,y1):                                     # piso de listones finos de varios tonos
    T=[['dc9466','c07a4c'],['c0744a','a05c36'],['a46240','864a2c'],['d08a5c','b06c42'],['8e5236','70402a']]
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            n=(y-y0)//3; q=x+(n*53)%97; m=q//(34+(n*7)%23); h=(n*31+m*17+n*m*7)%5; f.px(x,y,ramp(T[h],.35+.12*math.sin(x*.11+n)+r(.10)+(.22 if (y-y0)%3==2 else 0)))
    for y in range(y0,y1+1): [f.mul(x,y,1.0+.07*math.sin(x*.012+y*.02)) for x in range(x0,x1+1)]
def blanco(f,W,YM,x0=8,x1=None):                                # muro blanco de la pieza con guardapolvo de madera
    x1=x1 or W-9
    for y in range(8,YM):
        for x in range(x0,x1+1): f.px(x,y,ramp(['ffffff','f4f4f6','e2e4ea','c8ccd6'],.08+.22*(y-8)/(YM-8)+.08*(x-x0)/(x1-x0)+.02*math.sin(x*.2+y*.17)+r(.025)))
    for x in range(x0,x1+1): [f.px(x,8+j,ramp(CRM,.02+.10*j+(.25 if j==5 else 0))) for j in range(6)]; [f.px(x,YM-9+j,ramp(MAD,.08+.08*j+(.25 if j==2 else 0)+r(.02))) for j in range(9)]
    [f.px(x,y,ramp(CRM,.62-.05*y+r(.02))) for x in range(0,W) for y in range(8)]
    oscuro(f,x0,x1,14,9,.78); oscuro(f,x0,x1,YM,9,.58)
def puerta_lisa(f,cx,YM,t='',h=92,ks=MAD,mw=21):                # puerta de madera lisa con marco, chapa de tarjeta y aviso
    y0=YM-h; f.G(cx-mw-6,y0-6,cx+mw+6,YM-1,ks,.04,.22,.12); f.R(cx-mw-1,y0-1,cx+mw+1,YM-1,ks[4])
    for y in range(y0,YM):
        for x in range(cx-mw,cx+mw+1): f.px(x,y,ramp(['b8764c','965834','744024','502814'],.22+.20*(x-cx+mw)/(2*mw)+.10*math.sin(y*.19+2.4*math.sin(x*.16))+.05*math.sin(y*.7+x*.3)+r(.03)))
    f.R(cx+mw-7,y0+44,cx+mw-3,y0+58,MET[1]); f.R(cx+mw-7,y0+44,cx+mw-7,y0+58,MET[0]); f.R(cx+mw-14,y0+52,cx+mw-5,y0+53,MET[0]); f.R(cx+mw-14,y0+54,cx+mw-5,y0+54,MET[3]); f.px(cx+mw-5,y0+47,'7aff8a')
    f.R(cx-7,y0+16,cx+6,y0+32,'fffdf4'); [f.R(cx-5,y0+19+q*3,cx+4-q%2*3,y0+19+q*3,'9aa0aa') for q in range(4)]; f.R(cx-7,y0+33,cx+6,y0+33,ks[4])
    if t: a=f.ancho(t,L3); x=cx+mw+13; f.G(x,y0+26,x+a+7,y0+38,NEG,.2,.2,.3); f.txt(t,x+4,y0+30,ORO[:2],None,L3)
def fierro(w,h=40,seed=3):                                      # baranda negra de barrotes finos
    g=Fa(w,h+6,seed)
    for x in range(w):
        for j,y in ((0,3),(1,4),(2,5),(0,h-3),(1,h-2)): g.px(x,y,ramp(NEG,.06+.24*j+.1*math.sin(x*.05)))
        if x%8 in(3,4): [g.px(x,y,NEG[0 if x%8==3 else 3]) for y in range(6,h-3)]
        if x%32 in(3,4): [g.px(x,y,NEG[1]) for y in range(6,h-3)]
    for q in range(16,w,32): [g.px(round(q+3.5+(2+a/100)*math.cos(math.radians(a))),round(h//2+1+(2+a/70)*math.sin(math.radians(a))),NEG[1]) for a in range(0,400,9)]
    for x in (0,w-5): g.G(x,0,x+4,h,NEG,.1,.5,.2); mancha(g,x+2,1,3,2,lambda a:1,NEG,a=.1)
    return g,h,(0,w-1,8)
def parche(w=64,seed=3):                                        # banqueta de cuero en parches sobre base oscura
    f=Fa(w+10,40,seed); by=35; suelo(f,5,w+4,by-1,4,120); C=[CHO,['c89068','a06a46','784a2c','50301a'],['a86a4c','7e4832','582e1e','381a10'],['e0b890','b88a62','8c6240','5e3e24']]
    for y in range(5,18):
        for x in range(5,w+5): a,b=(x-5)//9,(y-5)//7; f.px(x,y,ramp(C[(a*3+b*5+a*b)%4],.16+.12*((x-5)%9)/9+(.30 if (x-5)%9==0 or (y-5)%7==6 else 0)+r(.04)))
    for x in range(5,w+5): [f.px(x,18+j,ramp(CHO,.12+.10*j+r(.03))) for j in range(6)]; f.px(x,4,CHO[0])
    for x in (6,w-3): f.G(x,24,x+6,by-1,CHO,.15,.45,.2)
    return f,by,(5,w+4,12)
def silla_bar(seed=4,lado=1):                                   # piso alto naranja de carcasa curva y patas finas
    f=Fa(40,66,seed); by=60; suelo(f,8,32,by-1,4,115)
    for a,b,k in ((14,8,MET[2]),(26,33,MET[3]),(17,15,MET[1]),(23,26,MET[2])): tallo(f,a,30,b,by-1,[k,k],0,2)
    linea(f,12,46,29,46,MET[1],1); mancha(f,20,28,13,5.5,lambda a:1-.05*math.sin(a*2),NAR,a=.16)
    for y in range(6,28): w=10.5-abs(y-15)*.22; [f.px(round(20+lado*3+e),y,ramp(NAR,.10+.30*(e+w)/(2*w)+.014*(y-6)+(.30 if abs(e)>w-1.2 else 0)+(-.10 if -w*.6<e<-w*.2 else 0)+r(.03))) for e in range(-11,12) if abs(e)<=w]
    return f,by,(10,30,8)
def butaca(seed=5):                                             # butaca naranja baja
    f=Fa(66,64,seed); by=57; suelo(f,6,60,by-1,5,125)
    for x in (10,52): f.G(x,by-7,x+4,by-1,CHO,.2,.3,.3)
    mancha(f,33,24,25,19,lambda a:1-.07*math.cos(2*a)+.05*math.sin(a),NAR,a=.14,k=.45)
    for s in (-1,1): mancha(f,33+s*23,38,7.5,13,lambda a:1,NAR,a=.14 if s<0 else .26,k=.45)
    mancha(f,33,40,19,9,lambda a:1-.05*math.cos(4*a),NAR,a=.08,k=.36); f.G(14,46,52,by-7,NAR,.42,.2,.3); [f.mul(x,32,.72) for x in range(18,49)]; [mancha(f,33+q*10,20,1.4,1.4,lambda a:1,NAR[3:],a=.2) for q in (-1,0,1)]
    return f,by,(8,58,16)
def barra(w=108,seed=6):                                        # barra de desayuno de madera clara con pata maciza
    f=Fa(w+8,74,seed); by=68; suelo(f,4,w+3,by-1,5,105); PI=['ffd090','f0a65c','d07e38','a05822','6c3812']
    for y in range(26,by): [f.px(x,y,ramp(PI,.24+.02*(x-5)+.16*(y-26)/42+.05*math.sin(y*.3+x*.8)+r(.03))) for x in range(5,17)]
    for y in range(26,by): [f.px(x,y,ramp(PI,.40+.02*(x-w)+.16*(y-26)/42+.05*math.sin(y*.3+x*.8)+r(.03))) for x in range(w-3,w+3)]
    vetas(f,4,8,w+3,20,PI,14,.12,1,.05,200)
    for x in range(4,w+4): f.px(x,7,PI[0]); [f.px(x,21+j,ramp(PI,.35+.10*j+r(.02))) for j in range(6)]; f.mul(x,27,.6)
    disco(f,34,14,8,4,lambda X,Y,d:'ffffff' if d<.7 else 'cdd6de'); mancha(f,33,12,3.4,2.6,lambda a:1,NAJ,a=.1); mancha(f,38,13,2.6,2.2,lambda a:1,ROJ,a=.1); f.R(66,5,73,14,'ffffff'); f.R(66,5,67,14,'e2e8ee'); f.R(67,6,72,7,'6a3c20'); f.px(74,8,'d0d8e0'); f.px(75,10,'d0d8e0'); f.px(74,12,'d0d8e0'); f.R(84,2,88,14,'9adcf0'); f.R(85,0,87,1,'3a78a0')
    return f,by,(4,w+3,14)
def cocinilla(f,x0,YM):                                         # mueble de la cocinilla con repisa y frigobar, contra el muro
    f.G(x0,YM-100,x0+68,YM-1,MAD,.10,.24,.16); 
    for a,b in ((YM-94,YM-74),(YM-69,YM-50)):
        for y in range(a,b+1): [f.px(x,y,ramp(CHO,.25+.35*(b-y)/20+r(.04))) for x in range(x0+6,x0+63)]
        f.R(x0+5,b+1,x0+63,b+2,MAD[0]); [f.mul(x,a+j,.6+.1*j) for x in range(x0+6,x0+63) for j in range(4)]
    for q in range(5): f.G(x0+9+q*8,YM-84,x0+14+q*8,YM-75,(BLA,NAR,BLA,GRI,NAR)[q],.1,.3,.2)
    for q in range(4): f.px(x0+12+q*11,YM-62,'ffffff'); f.G(x0+9+q*11,YM-61,x0+14+q*11,YM-51,['f4fcff','c8e4f0','90b8c8'],.1,.5,.2)
    f.R(x0-5,YM-46,x0+73,YM-41,MAD[0]); f.R(x0-5,YM-42,x0+73,YM-40,MAD[3]); f.R(x0+14,YM-52,x0+24,YM-47,MET[1]); [f.px(x0+19,YM-53-j,MET[0]) for j in range(6)]; f.R(x0+19,YM-58,x0+24,YM-58,MET[0])
    f.G(x0+4,YM-36,x0+36,YM-3,NEG,.18,.3,.3); f.R(x0+4,YM-36,x0+36,YM-36,NEG[0]); f.R(x0+32,YM-32,x0+33,YM-18,MET[1]); f.R(x0+8,YM-32,x0+15,YM-30,MET[2]); f.px(x0+28,YM-32,'7aff8a')
    f.G(x0+41,YM-36,x0+64,YM-3,MAD,.22,.2,.2); f.R(x0+41,YM-36,x0+64,YM-36,MAD[4]); f.R(x0+44,YM-22,x0+45,YM-16,MET[1])
def ropero(f,x0,YM,w=56):                                       # closet de madera con paneles tejidos
    f.G(x0,YM-108,x0+w,YM-1,MAD,.08,.22,.14); m=x0+w//2
    for a,b in ((x0+4,m-2),(m+2,x0+w-4)):
        for y0,y1 in ((YM-103,YM-84),(YM-79,YM-44),(YM-39,YM-6)):
            f.R(a,y0,b,y1,MAD[4]); [f.px(x,y,ramp(['fce0a8','e4b878','c08e50','94683a'],.18+(.28 if (x//2+y//2)%2 else 0)+.18*(y-y0)/(y1-y0)+r(.05))) for x in range(a+1,b) for y in range(y0+1,y1)]
    f.R(m,YM-108,m,YM-1,MAD[4]); [mancha(f,m+s*3,YM-42,1.6,1.6,lambda a:1,MET,a=.1) for s in (-1,1)]; f.R(x0-2,YM-110,x0+w+2,YM-107,MAD[0])
def rejilla(f,x0,y0,w=38):
    f.G(x0,y0,x0+w,y0+13,MET,.1,.2,.2); [f.R(x0+2,y0+3+q*3,x0+w-2,y0+3+q*3,MET[4]) for q in range(3)]; f.mul(x0,y0+14,.8)
def cabecera(f,x0,x1,YM,lados=CHO,col=CRM,paneles=3,y0=70):     # respaldo tapizado contra el muro
    for y in range(y0,YM+14):
        for x in range(x0,x1+1):
            b=x<x0+22 or x>x1-22; u=((x-x0-22)/((x1-x0-44)/paneles))%1
            f.px(x,y,ramp(lados,.18+.20*(x-x0)/(x1-x0)+(.35 if x in(x0+21,x1-21) else 0)+r(.03)) if b and lados else ramp(col,.08+.30*abs(u-.45)**1.6+.16*(y-y0)/(YM-y0)+(.32 if u<.03 else 0)+r(.02)))
    f.R(x0,y0,x1,y0,CRM[0] if not lados else lados[0]); [f.mul(x1+1+j,y,.75+.08*j) for y in range(y0+2,YM) for j in range(3)]
def cama_suelta(w,h,seed,cab): return cama2(w,h,BLA,None,2,cab,BLA,seed)
def jarra(f,x,y): mancha(f,x,y,4,5,lambda a:1,['f4fcff','bfe0ee','7fb0c8'],a=.1)
def pieza_doble():
    W,H,YM=480,392,128; random.seed(201); S=Salon('hotel_viento_pieza201','Hotel Viento Tibio: pieza 201',W,H); f=Fa(W,H,201)
    listado(f,8,W-9,YM,H-15); blanco(f,W,YM); arcov(f,104,44,30,108,1); cortinas(f,104,44,YM); cabecera(f,196,372,YM); [cono(f,x,50) for x in (236,332)]; f.G(278,56,290,63,ORO,.15,.3,.2); f.R(281,58,283,61,ORO[3]); f.R(285,58,287,61,ORO[3])
    puerta_bano(f,408,448,34,YM-1,MAD); rejilla(f,166,20,30)
    for y in range(YM+8,YM+130):                               # sol de la ventana
        for x in range(8,240): u=x-(y-YM)*.40-104; abs(u)<38 and abs(u)>2 and (y-YM-8)%62>2 and f.mul(x,y,(1.20,1.15,1.02))
    for y in range(YM+138,YM+214):                              # alfombra gris tejida de borde suelto
        for x in range(150,420):
            b=min(x-150,419-x,(y-YM-138)*1.2,(YM+213-y)*1.2)+1.6*math.sin(x*.7+y*.5); b>0 and f.px(x,y,ramp(['eef0f2','cdd3da','a6afba','7a8592'],.18+(.26 if 9<b<13 else 0)+.12*math.sin((x+y)*.55)*math.sin((x-y)*.55)+r(.07)))
    bordes(f,CRM,0,16,MAD[2]); portal(f,W//2,MAD); S.fondo(f)
    for k,t in {'cama':cama_suelta(132,132,11,CRM),'velador':velador(CHO,4),'banqueta':parche(92,3),'monstera':monstera(8,.8,HOJA,['f8f8f4','dcdcd4','b0b0a8','7c7c74']),'butaca':butaca(),'mesita':mesita(),'maleta':maleta(),'pantuflas':pantuflas()}.items(): S.pieza(k,t)
    for q in (('cama',210,YM+126),('velador',178,YM+38),('velador',352,YM+38),('banqueta',236,YM+160),('pantuflas',186,YM+126),('monstera',12,YM+80),('butaca',28,YM+176),('mesita',30,YM+226),('maleta',402,YM+92)): S.pon(*q)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-46); S.sal=(0,0,0,0)
    S.punto('ventana',122,YM+20,'La ventana da al jardín. Se siente el viento tibio de la tarde.','Mirar'); S.punto('cama',196,YM+92,'La cama está estirada como sobre de carta. Da pena desarmarla.','Mirar'); S.punto('bano',428,YM+16,'El baño tiene toallas dobladas en forma de cisne.','Mirar')
    S.escalera(W//2,H-24,'hotel_viento_p2','Salir al balcón',(W//2,H-52),26,'puerta','pieza201'); S.guarda(Q+'24_hotel_viento_pieza201.png')
def suite():
    W,H,YM=672,392,128; random.seed(202); S=Salon('hotel_viento_pieza202','Hotel Viento Tibio: pieza 202',W,H); f=Fa(W,H,202); XT=344
    listado(f,8,W-9,YM,H-15); blanco(f,W,YM)
    cocinilla(f,136,YM); puerta_lisa(f,64,YM,'',96); rejilla(f,222,26,44); [mancha(f,x,24,4,3,lambda a:1,['ffffff','fff4c8','e0c878'],a=.1) for x in (96,150,300)]
    for x in (238,276): linea(f,x,14,x,44,NEG[2]); f.G(x-3,44,x+3,56,MET,.1,.5,.2); mancha(f,x,57,3,2,lambda a:1,['ffffff','fff0b0'],a=.1); [f.mul(X,Y,(1,1-.05*z,1-.26*z)) for X in range(x-24,x+25) for Y in range(56,112) for z in [max(0,1-math.hypot((X-x)/22,(Y-62)/46))]]
    f.G(266,74,276,81,ORO,.2,.3,.2); f.G(300,70,312,90,NEG,.1,.3,.3); f.R(302,72,310,79,'9adcf0')
    ropero(f,372,YM,60); cabecera(f,444,W-14,YM,None,['b07858','905a3e','70402a','4e2818'],4,76); [cono(f,x,44) for x in (478,556,634)]; f.G(528,60,540,67,ORO,.15,.3,.2)
    # tabique que separa el estar del dormitorio
    for y in range(YM-8,YM+92):
        for x in range(XT-9,XT+10): f.px(x,y,ramp(['ffffff','f0f0f4','d8dce4','b4bac6'],.10+.40*(x-XT+9)/18+(.25 if y>YM+66 else 0)+r(.03)))
    for x in range(XT-9,XT+10): [f.px(x,YM+92+j,ramp(MAD,.10+.10*j)) for j in range(7)]; f.px(x,YM+68,'c4cad4')
    [f.mul(XT+10+j,y,.62+.045*j) for y in range(YM,YM+99) for j in range(8)]; [f.mul(x,YM+99+j,.6+.08*j) for x in range(XT-9,XT+12) for j in range(5)]
    for y in range(YM+110,YM+206):                              # alfombra del estar
        for x in range(40,250):
            d=math.hypot((x-145)/(102+2*math.sin(y*.9)),(y-YM-158)/(46+1.2*math.sin(x*.8))); d<1 and f.px(x,y,ramp(['fff0d8','f0cfa0','d09a60','9c6636'],(.14,.40,.20,.62,.16,.44)[int(d*6)%6]+.10*math.sin(x*1.4+y*.9)+r(.06)))
    bordes(f,CRM,0,16,MAD[2]); portal(f,200,MAD); S.fondo(f)
    for k,t in {'cama':cama_suelta(92,122,5,['b07858','905a3e','70402a','4e2818','30160c']),'cama_b':cama_suelta(92,122,14,['b07858','905a3e','70402a','4e2818','30160c']),'banqueta':parche(66,4),'banqueta_b':parche(66,8),'barra':barra(),'piso_a':silla_bar(4,1),'piso_b':silla_bar(7,-1),'butaca':butaca(),'velador':velador(CHO,6),'cinta':cinta(9,['f4f4f0','d4d4cc','a8a8a0','74746c','4c4c46'])}.items(): S.pieza(k,t)
    for q in (('cama',440,YM+122),('cama_b',554,YM+122),('banqueta',452,YM+156),('banqueta_b',566,YM+156),('barra',220,YM+98),('piso_a',236,YM+128),('piso_b',282,YM+128),('butaca',70,YM+186),('cinta',14,YM+70),('cinta',616,YM+232),('butaca',360,YM+206)): S.pon(*q)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,172,H); S.muro(228,H-18,W,H); S.muro(XT-10,YM,XT+10,YM+98); S.ent=(200,H-46); S.sal=(0,0,0,0)
    S.punto('frigobar',156,YM+18,'El frigobar. Una agüita cuesta lo mismo que un almuerzo.','Mirar'); S.punto('ropero',402,YM+18,'Batas blancas, colgadores que no se pueden robar y una frazada extra.','Mirar'); S.punto('cama',500,YM+176,'Dos camas para una sola persona. Difícil decisión.','Mirar',34)
    S.escalera(200,H-24,'hotel_viento_p2','Salir al balcón',(200,H-52),26,'puerta','pieza202'); S.guarda(Q+'24_hotel_viento_pieza202.png')
def balcon():                                                   # balcon corrido del segundo piso sobre el jardin
    W,H=832,512; YM,YB=170,330; random.seed(24); S=Salon('hotel_viento_p2','Hotel Viento Tibio: segundo piso',W,H); f=Fa(W,H,24)
    for y in range(YB,H):
        for x in range(W): f.px(x,y,ramp(['b4e47c','7cc454','4c9c40','2e7434','1a5028'],.30+.09*math.sin(x/23+y/15)+.05*math.sin(x/8-y/11)+(.07 if (x//30+y//22)%2 else 0)+r(.10)))
    for x in range(W):                                          # sendero de baldosas pegado al edificio y faroles bajos blancos
        for y in range(YB+30,YB+66):
            b=min(y-YB-30,YB+65-y)+1.6*math.sin(x*.21)+math.sin(x*.53); b>0 and f.px(x,y,ramp(BEI,.20+.10*((x+(y-YB)//18*17)//34%3)/3+(.32 if (x+(y-YB-30)//18*17)%34==0 or (y-YB-30)%18==0 else 0)+(.25 if b<2 else 0)+r(.05)))
    for x in range(52,W,104):
        y=YB+80; [f.mul(X,Y,(1+.34*(1-d),1+.28*(1-d),1+.10*(1-d))) for X in range(max(0,x-40),min(W,x+41)) for Y in range(y-30,y+26) for d in [math.hypot((X-x)/40,(Y-y+4)/26)] if d<1]
        f.G(x-3,y-18,x+3,y,BLA,.02,.4,.2); f.R(x-3,y-16,x+3,y-13,'fff6b0'); mancha(f,x,y-19,4.4,2.4,lambda a:1,BLA,a=.05); [f.mul(X,y+1,.6) for X in range(x-4,x+7)]
    def mata(cx,cy,R0,ks,flor=None):                            # copa de arbol vista desde arriba, hecha de racimos de hojas
        [f.mul(x,y,.66) for x in range(int(cx-R0),int(cx+R0*1.3)) for y in range(int(cy-R0*.4),int(cy+R0*1.05)) if 0<=x<W and YB<=y<H and ((x-cx-9)/R0)**2+((y-cy-12)/(R0*.8))**2<.85+.2*math.sin(x*.4+y*.3)]
        n=int(R0*4.6)
        for q in range(n):
            z=q/n; a=q*2.399; d=R0*(1-z)**.55*.95; x=cx+math.cos(a)*d; y=cy+math.sin(a)*d*.78-9*z; l=.62-.44*z+.16*math.cos(a-.9)
            for v in range(3):
                b=a+v*2.1+z*3; u=4.6-1.2*z
                for i in range(-5,6):
                    for j in range(-5,6):
                        p=i*math.cos(b)+j*math.sin(b); s=-i*math.sin(b)+j*math.cos(b); X,Y=round(x+math.cos(b)*3+i),round(y+math.sin(b)*2.4+j)
                        if (p/u)**2+(s/(u*.52))**2<1 and YB<=Y<H and 0<=X<W: f.px(X,Y,ramp(ks,l+(.16 if s>0 else -.05)+(.16 if abs(s)<.5 else 0)+r(.05)))
            if flor and q%9==0: [f.px(X,Y,flor[(X+Y)%2]) for X in range(round(x)-1,round(x)+2) for Y in range(round(y)-1,round(y)+2) if YB<=Y<H and 0<=X<W and abs(X-x)+abs(Y-y)<2]
    for q in ((150,H-34,46,HOJA,None),(330,H-26,38,CLAR,None),(520,H-36,50,HOJA,('ff9ad0','d8488c')),(716,H-30,44,CLAR,None),(12,H-46,36,CLAR,('ffe070','e8a020'))): mata(*q)
    [f.mul(x,y,(.88,.90,.97)) for y in range(YB,H) for x in range(W)]; [f.mul(x,YB+j,.42+.034*j) for x in range(W) for j in range(17)]
    ceram_=['f6ecdc','dccdb4','bca88a','8e7a5e']                # piso de gres claro
    for y in range(YM,YB):
        for x in range(8,W-8):
            u,v=(x-8)//32,(y-YM)//24; a,b=(x-8)%32,(y-YM)%24; h=(u*73+v*151+u*v*17)%23/23; f.px(x,y,ramp(ceram_,.22+.14*(h-.5)+.05*math.sin(x*.06+y*.09)+(.34 if a==0 or b==0 else -.10 if a==1 or b==1 else 0)+r(.03)))
    for y in range(0,YM):                                       # muro de estuco color arena y cielo del corredor
        for x in range(8,W-8): f.px(x,y,ramp(BEI,.10+.10*x/W+.16*y/YM+.03*math.sin(x*.23+y*.11)*math.sin(x*.05-y*.21)+r(.045)) if y>26 else ramp(['fffdf6','f0eadc','dcd2be','b8aa90'],.05+.018*y+r(.02)))
    f.R(8,26,W-9,28,BEI[0]); f.R(8,29,W-9,29,BEI[4]); oscuro(f,8,W-9,30,18,.62); [f.px(x,YM-14+j,ramp(['fff8e8','f0e2c8','d4c09c'],.05+.05*j+(.3 if j==0 else 0))) for x in range(8,W-8) for j in range(14)]; oscuro(f,8,W-9,YM,10,.58)
    for x in range(90,W,164): mancha(f,x,14,6,3.4,lambda a:1,['ffffff','fff6d0','e8cc84'],a=.05)
    # ascensor
    f.G(38,56,108,YM-1,MET,.10,.25,.25); f.R(43,62,103,YM-1,MET[5])
    for a,b in ((45,72),(74,101)): [f.px(x,y,ramp(MET,.10+.26*(x-a)/(b-a)+.10*abs(math.sin((x+y)*.05))+(.10 if (x-a)%3==0 else 0)+r(.02))) for x in range(a,b+1) for y in range(64,YM)]
    f.R(58,44,88,54,NEG[3]); f.txt('2',71,47,'ff8a5a',None,L3); f.G(116,104,124,122,MET,.1,.3,.3); f.px(120,109,'7aff8a'); f.px(120,115,'ffd75a')
    PU=((276,'201'),(476,'202'),(690,'203'))
    for cx,t in PU: puerta_lisa(f,cx,YM,t,98)
    for q,cx in enumerate((192,386,590,790)): arcov(f,cx if cx<760 else 774,30 if cx<760 else 26,58,136,q,1)
    for x in (236,440,650,748): cono(f,x-2,84) if x<700 else None
    bordes(f,BEI,0,1,BEI[3]); [f.px(x,YB-6+j,ramp(BEI,.02+.10*j+(.3 if j==9 else 0)+r(.02))) for x in range(W) for j in range(10)]; S.fondo(f)
    S.pieza('baranda',fierro(208)); [S.pieza(k,t) for k,t in {'cinta':cinta(9,['f4f4f0','d4d4cc','a8a8a0','74746c','4c4c46']),'monstera':monstera(8,.8,HOJA,['f8f8f4','dcdcd4','b0b0a8','7c7c74']),'butaca':butaca(),'mesita':mesita(),'carrito':carrito(),'maleta':maleta()}.items()]
    for q in range(4): S.pon('baranda',q*208,YB)
    S.pon('monstera',126,YM+42); S.pon('butaca',340,YB-14); S.pon('mesita',402,YB-12); S.pon('butaca',462,YB-14); S.pon('carrito',716,YM+62); S.pon('maleta',306,YM+34); S.pon('cinta',14,YB-14); S.pon('cinta',762,YB-14)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,YB-10,W,H); S.ent=(73,YM+40); S.sal=(0,0,0,0)
    S.punto('jardin',600,YB-26,'Abajo está el jardín, con sus farolitos blancos. De noche parece pista de aterrizaje.','Mirar',34); S.punto('pieza203',690,YM+12,'No molestar. Y se escucha un ronquido con eco.','Tocar la puerta',24); S.punto('maleta',334,YM+50,'Una maleta sin dueño. Mejor no preguntar.','Mirar',26)
    S.escalera(73,YM+12,'hotel_viento','Subir a la terraza',(73,YM+36),24,'ascensor','ascensor')
    for cx,t in PU[:2]: S.escalera(cx,YM+12,f'hotel_viento_pieza{t}',f'Entrar a la pieza {t}',(cx,YM+34),22,f'pieza{t}','puerta')
    S.guarda(Q+'24_hotel_viento_p2.png')
if __name__=='__main__':
    import sys; q=sys.argv[1:] or ['balcon','doble','suite']; [dict(balcon=balcon,doble=pieza_doble,suite=suite)[k]() for k in q]
