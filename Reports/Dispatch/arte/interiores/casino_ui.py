# Dibujos de pantalla del casino: maquina de frente, palanca, ollas del bono y fondo. Van en Resources/UI/Casino.
from plantas import *
from casino_salon import *
O='Reports/Dispatch/arte/interiores/ui_casino/'; os.makedirs(O,exist_ok=True)
def fruta(f,x,y,n,g=1.0):                                        # frutas y comidas con volumen, unos 18 px
    if n==0:                                                     # guindas
        for a,b in((-5,3),(5,5)): mancha(f,x+a*g,y+b*g,5.4*g,5.2*g,lambda q:1-.10*max(0,math.cos(q+math.pi/2))**6,['ffc0c0','f0304a','c01030','7a0820','400410'],a=.30,k=.44); f.px(round(x+a*g-2),round(y+b*g-2),'ffffff')
        tallo(f,round(x-5*g),round(y-1),round(x+3*g),round(y-10*g),VER[1:],2); tallo(f,round(x+5*g),round(y+1),round(x+3*g),round(y-10*g),VER[1:],-1); hoja(f,x+3*g,y-10*g,.2,9*g,3.4*g,HOJA)
    elif n==1:                                                   # palta partida
        fn=lambda q:1-.16*max(0,math.sin(-q))+.10*max(0,math.sin(q)); mancha(f,x,y,8.6*g,10.4*g,fn,['6a9a4a','3e6c2c','244a1e','122a12'],a=.4); mancha(f,x-.6,y,7*g,8.8*g,fn,['ffffd0','e6f08a','b4d050','84a83a'],a=.22); mancha(f,x-.4,y+3*g,3.6*g,3.8*g,lambda q:1,['f0b880','b06a34','74401c','3c1e0c'],a=.30)
    elif n==2:                                                   # choclo
        for s in(-1,1): hoja(f,x+s*2,y+10*g,-math.pi/2+s*.55,17*g,5*g,HOJA)
        for yy in range(int(-11*g),int(9*g)):
            w=6*g*(1-abs((yy+1)/(11.5*g))**2.6)**.5 if abs((yy+1)/(11.5*g))<1 else 0
            for e in range(-round(w),round(w)+1): f.px(round(x+e),round(y+yy),ramp(['fffbd0','ffe04a','f0b020','a86810'],max(0,min(.99,.22+.34*(e+w)/(2*w+.1)+(.34 if yy%3==0 or (e+(yy//3)%2)%3==0 else 0)-(.18 if e<-1 and yy%3==1 else 0)))))
        for s in(-1,1): hoja(f,x+s*5*g,y+11*g,-math.pi/2+s*.25,13*g,4*g,HOJA)
    elif n==3:                                                   # aji
        for q in range(26): u=q/25; mancha(f,x-7*g+15*g*u,y-5*g+13*g*u-7*g*math.sin(u*math.pi)*.5,max(1.2,4.6*g*(1-u)**.6),max(1.1,4.4*g*(1-u)**.6),lambda a:1,['ff9a80','f03a28','b81820','6c0a16'],a=.36,k=.4)
        mancha(f,x-7*g,y-7*g,4*g,2.6*g,lambda a:1+.2*math.sin(a*5),VER); tallo(f,round(x-7*g),round(y-8*g),round(x-10*g),round(y-13*g),VER[1:],0,2); [f.px(round(x-7*g+k),round(y-7*g+k),'ffe0d8') for k in range(3,6)]
    elif n==4: frutilla(f,round(x),round(y),round(8*g))
    else:                                                        # huevo frito
        mancha(f,x,y,10*g,8.6*g,lambda a:1+.10*math.sin(a*3+1)+.07*math.sin(a*5),['ffffff','f6f2ea','d8cfc4','a89a90'],a=.12,k=.3); mancha(f,x-.6,y-.6,4.4*g,4*g,lambda a:1,['fff6b0','ffc62a','f09018','a85a08'],a=.26); f.px(round(x-2),round(y-2),'ffffff')
def voluta(f,cx,cy,R0,s,ks=ORO,v=1.35,g=3.4):                     # rizo tallado en espiral
    n=int(R0*22)
    for i in range(n):
        q=i/n; a=q*v*2*math.pi; rr=R0*(1-q*.86); x=cx+s*rr*math.cos(a); y=cy+rr*math.sin(a); w=g*(1-q*.6)
        for j in range(-int(w),int(w)+1):
            for e in range(-int(w),int(w)+1):
                if e*e+j*j<=w*w: d=(e*.6+j*.8)/w; f.px(round(x+e),round(y+j),ramp(ks,max(0,min(.99,.36+.38*d+r(.02)))))
def monedita(f,x,y,g=1.0):
    mancha(f,x,y+1.6,6*g,3*g,lambda a:1,[ORO[3],ORO[4],'4a2a08'],a=.3); mancha(f,x,y,6*g,3.2*g,lambda a:1,ORO,a=.16,k=.3); mancha(f,x,y,3.8*g,1.9*g,lambda a:1,[ORO[2],ORO[1],ORO[3]],a=.3); f.px(round(x-3*g),round(y-1),'ffffff')
def frente():                                                    # 340x290, en pantalla 1020x870 (x3); el hueco de los rodillos no cambia
    W,H=340,290; f=Fa(W,H,50); cx=170
    def hw(y):
        if y<40: return 126*max(0,1-((40-y)/31)**2.3)**.62 if y>9 else 0
        if y<70: return 126+13*math.sin((y-40)/30*math.pi/2)
        if y<196: return 139-3*math.sin((y-70)/126*math.pi)
        if y<258: return 139+7*math.sin((y-196)/62*math.pi/2)**2
        return 146+7*math.sin((y-258)/14*math.pi) if y<272 else 146-10*((y-272)/14)**2
    # voluta de hombros y pies, detras del cuerpo
    for s in(-1,1): voluta(f,cx+s*132,42,17,s); voluta(f,cx+s*148,262,15,s)
    for y in range(9,285):
        w=hw(y)
        for x in range(round(cx-w),round(cx+w)+1):
            u=(x-cx)/max(1,w); e=min(w-abs(x-cx),y-9 if y<14 else 99,284-y)
            if e<1.5: k=ramp(ORO,.90)
            elif e<9: k=ramp(ORO,max(0,.10+.30*(u+1)/2+.10*(y/H)+.30*abs((e-1.5)/7.5-.45)+(.22 if (x*(abs(u)<.7)+y*(abs(u)>=.7))%9==0 else 0)+r(.02)))
            elif e<11: k=ramp(TER,.92)
            else:                                                # damasco: flor de cuatro petalos repetida
                X=(x-cx+300)%22-11; Y=(y+(11 if ((x-cx+300)//22)%2 else 0))%26-13; a=math.atan2(Y,X); d=math.hypot(X,Y*.86); pet=d<7.4*abs(math.cos(2*a))**.5+1.4
                k=ramp(TER,max(0,.30+.24*(u+1)/2+.20*(y/H)-(.12 if pet else 0)+(.10 if pet and d<2.4 else 0)+r(.015)))
            f.px(x,y,k)
    # corona: abanico de rayos, comidas y la moneda con alas
    for y in range(13,40):
        w=hw(y)-11
        for x in range(round(cx-w),round(cx+w)+1):
            a=math.atan2(44-y,x-cx); q=int(math.degrees(a)//9)%2; f.px(x,y,ramp(['a040c0','6a1f90','3c0c5c'] if q else ['7a2aa0','4a1070','280644'],.10+.6*abs(x-cx)/w+r(.02)))
    for i in range(27): a=math.pi*(1+i/26); w=112; foco(f,round(cx+w*math.cos(a)*1.02),round(40+25*math.sin(a)),('fff2a0','ff9ad8','7af0ff')[i%3])
    for s in(-1,1):
        for k,(dx,dy,n) in enumerate(((44,24,(3,2)[s>0]),(68,27,(1,5)[s>0]),(91,31,(0,4)[s>0]))): [hoja(f,cx+s*dx,dy+2,b,14,4.4,HOJA) for b in(-.5,-2.6,.4,2.8)]; fruta(f,cx+s*dx,dy,n,.92-.06*k)
    # alas y moneda grande al centro
    for s in(-1,1):
        for q,(L,an) in enumerate(((34,-.50),(33,-.28),(29,-.06),(22,.16))): hoja(f,cx+s*11,20+q*2,an if s>0 else math.pi-an,L,4.6,['ffffff','f6f0ff','d8cdec','a898c8','7868a0','584880'])
    mancha(f,cx,20,18.5,18.5,lambda a:1+.018*math.cos(a*28),ORO+['4a2808'],a=.30,k=.34); mancha(f,cx,20,14.6,14.6,lambda a:1,[ORO[3],ORO[2],ORO[1],ORO[0]],a=.45,k=.34); mancha(f,cx,20,13.2,13.2,lambda a:1,ORO,a=.30,k=.30)
    g=Fa(12,14,1); D='.....oo.....\n...oooooo...\n..oooooooo..\n..oo.oo.....\n..oo.oo.....\n..ooooooo...\n...ooooooo..\n.....oo.oo..\n.....oo.oo..\n..oooooooo..\n...oooooo...\n.....oo.....'; f.dib(D,cx-5,15,{'o':c('6a3408')}); f.dib(D,cx-6,14,{'o':c('fff6c8')}); [f.px(cx-9+q,9-q//2,'ffffff') for q in range(5)]
    # placa del titulo: cinta con puntas
    for x in range(cx-122,cx+123):
        u=(x-cx)/122; o=round(2.2*math.cos(u*4.2)); h=9 if abs(u)<.90 else 7
        for y in range(43-h+o,43+h+o+1):
            v=(y-43-o)/h; corte=abs(u)>.93 and abs(v)<(abs(u)-.93)/.07*.9
            if not corte: f.px(x,y,ramp(ORO,.1+.4*(u+1)/2) if abs(v)>.80 or (abs(u)>.965) else ramp(['64208c','340c54','1a0528'],.06+.55*abs(u)+.16*(v+1)/2+r(.02)))
    # marco de los rodillos: cordon trenzado y esquinas de hoja
    for y in range(52,213):
        for x in range(72,269):
            X=max(0,abs(x-cx)-(98-13)); Y=max(0,abs(y-132)-(80-13)); d=13-math.hypot(X,Y); e=min(98-abs(x-cx),80-abs(y-132)); d=min(d,e+0) if X and Y else e
            if d>=0:
                if d<6: k=ramp(ORO,max(0,.42+.40*math.sin((x+y*(1 if (x-cx)*(y-132)<0 else -1))*.75)*.6+.16*abs(d-3)/3+r(.02)))
                elif d<8: k=c(ORO[4])
                else: k=ramp(['3a1a4a','1c0a28','0e0416'],.2+.5*(d<14)+r(.03))
                f.px(x,y,k)
    for sx in(-1,1):
        for sy in(-1,1): X,Y=cx+sx*94,132+sy*76; [hoja(f,X,Y,math.atan2(-sy*a,-sx*b)+math.pi*0,15,4.2,ORO+['4a2808']) for a,b in((.2,1),(1,.2))]; mancha(f,X,Y,5.4,5.4,lambda a:1+.12*math.cos(a*6),ORO,a=.24); mancha(f,X,Y,2.6,2.6,lambda a:1,['ffffff','ff8ad0','c0206a','600830'],a=.3)
    # enredadera con comidas a cada lado
    for s in(-1,1):
        X0=cx+s*117
        for y in range(70,208):
            v=(y-139)/70; w=10.6*max(0,1-abs(v)**5)**.5*(1+.10*math.sin(y/6.5)); [f.px(round(X0+e),y,ramp(ORO,.18+.35*(e+w)/(2*w+.1)) if abs(e)>w-1.6 else ramp(['8a2aa0','4c1270','24063c'],.10+.60*math.hypot(e/14,v)+r(.02))) for e in range(-round(w),round(w)+1)]
        pt=lambda q:(X0+4.5*math.sin(q*9),200-q*122)
        for i in range(140): x,y=pt(i/140); f.px(round(x),round(y),VER[2]); f.px(round(x)+1,round(y),VER[4])
        for i in range(13): x,y=pt((i+.5)/13); m=1 if i%2 else -1; hoja(f,x,y,-math.pi/2+m*1.05,10.5,3.6,HOJA,0,2)
        for i,n in enumerate((4,1,2,0) if s<0 else (5,3,0,2)): x,y=pt((i+.55)/4); fruta(f,X0+1.5*math.sin(i*2),y,n,.84)
        for i in range(9): y=78+i*15; foco(f,round(X0+s*0+(8.6 if i%2 else -8.6)),y,('ff9ad8','fff2a0')[i%2])
    # visor de mensajes y botonera: placa festoneada
    for y in range(213,264):
        for x in range(cx-134,cx+135):
            u=(x-cx)/134; v=(y-238)/25; b=1+.022*math.cos(u*22); d=(abs(u)**7+abs(v)**4.5)/b**5
            if d<1:
                if d>.66: k=ramp(ORO,.12+.30*(v+1)/2+.2*(u+1)/2+(.24 if d<.72 else 0))
                elif y<224: k=ramp(['200c30','0c0414'],.4+r(.06)); 
                else: k=ramp(['56287c','341254','1c0830'],max(0,.10+.36*(v+1)+.14*abs(u)-(.10 if abs(((x-cx)+(y%16))%16-8)<1 else 0)+r(.02)))
                f.px(x,y,k)
    for i in range(33): x=cx-108+i*216//32; y=225+round(1.2*math.sin(i)); f.px(x,y,ORO[0] if i%2 else ORO[2]); f.px(x+1,y,ORO[3])
    # bandeja con monedas que se rebalsan
    for y in range(264,283):
        w=72*max(0,1-((y-264)/20)**3)**.5; [f.px(round(cx+e),y,ramp(ORO,.30+.3*(e+w)/(2*w)+.02*(y-264)) if abs(e)>w-3 or y>278 else ramp(['2a1038','0e0416'],.3+.04*(y-264)+r(.04))) for e in range(-round(w),round(w)+1)]
    random.seed(12); L=[(cx+random.gauss(0,27),269+random.uniform(0,9)) for _ in range(54)]
    for x,y in sorted(L,key=lambda q:q[1]): monedita(f,max(cx-60,min(cx+60,x)),y-6*max(0,1-abs(x-cx)/40),.86)
    for x,y in((cx-84,281),(cx-74,284),(cx+80,283),(cx+92,280)): monedita(f,x,y,.9)
    for x,y in((cx-20,262),(cx+14,260),(cx+33,266),(cx+12,8),(cx-14,14)): [f.px(x+a,y+b,'ffffff' if a==b==0 else 'fff0a0') for a,b in((0,0),(1,0),(-1,0),(0,1),(0,-1),(2,0),(-2,0),(0,2),(0,-2))]
    f.im.save(O+'maquina_frente.png')
def palanca(abajo):                                              # 32x73, en pantalla 96x220
    f=Fa(32,73,51+abajo); 
    for y in range(34,62): [f.px(16+e,y,ramp(MET,.14+.55*(e+9)/18+(.15 if y>58 else 0)+r(.02))) for e in range(-9,10) if (abs(e)/9.5)**4+(abs(y-48)/14)**6<1]
    [hoja(f,8,48,math.pi+b,11,3.6,ORO+['4a2808']) for b in(-.7,0,.7)]; mancha(f,16,48,12.4,14.6,lambda a:1+.05*math.cos(a*10),ORO+['4a2808'],a=.30)
    f.R(7,47,25,48,ORO[1]); f.R(7,49,25,49,ORO[3]); f.R(14,38,18,58,NEG[3]); y0,y1=(48,12) if not abajo else (48,60)
    for y in range(min(y0,y1),max(y0,y1)+1): [f.px(14+i,y,ramp(MET,(.02,.12,.35,.60,.85)[i])) for i in range(5)]
    by=11 if not abajo else 62; mancha(f,16,by,9.6,9.6,lambda a:1,['ffd0c8','ff5a5a','e01c38','980c24','4e0614'],a=.30,k=.44); [f.px(x,y,'ffffff') for x,y in((11,by-5),(12,by-6),(11,by-4),(13,by-6),(12,by-5))]; f.im.save(O+('palanca_abajo' if abajo else 'palanca_arriba')+'.png')
GR=['ffd0a0','e8905a','c0622e','8a3c1a','56200c','341006']
def olla(abierta):                                               # 52x52, en pantalla 155x155
    f=Fa(52,52,60+abierta); suelo(f,8,43,47,4,150)
    for s in(-1,1): mancha(f,26+s*19,28,5.4,4.6,lambda a:1,GR,a=.34); mancha(f,26+s*19.6,28,2.4,2,lambda a:1,[GR[4],GR[5]])
    mancha(f,26,32,19.5,15,lambda a:1-.05*max(0,math.sin(a))**3,GR,a=.34,k=.44)
    for x in range(8,45): u=(x-26)/18.6; y=round(30+4.5*math.sqrt(max(0,1-u*u))); f.px(x,y,ramp(['fff0d0','e8c890','a07040'],.2+.5*(u+1)/2)); f.px(x,y+1,ramp(GR,.8)); (f.px(x,y+3,ramp(['fff0d0','c89060'],.3)) if x%4<2 else None)
    [f.px(13+q,26+q//2,'ffe8d0') for q in(0,1)]
    if abierta:
        mancha(f,26,19,16.5,5,lambda a:1,GR,a=.22,k=.3); mancha(f,26,19.6,13.6,3.6,lambda a:1,['fff6b0','ffd040','e89018','a05408'],a=.3)
        for q in range(9): mancha(f,16+q*2.5,18-(q%3)*2,3,1.8,lambda a:1,ORO,a=.2)
        for i,(x,h) in enumerate(((17,11),(26,15),(35,11))): [f.px(round(x+2*math.sin(j/2.2+i)),13-j,ramp(['fffbe0','ffe27a','ffb030'],j/h)) for j in range(h) if j%5]
        for x,y in((9,9),(43,8),(39,16),(12,17)): [f.px(x+a,y+b,'fffbe0') for a,b in((0,0),(1,0),(-1,0),(0,1),(0,-1))]
    else:
        for y in range(8,21): 
            w=17.4*(1-((20-y)/13.5)**2.2)**.5; [f.px(round(26+e),y,ramp(GR,max(0,min(.99,.24+.26*e/w+.03*(y-8)+(.24 if e/w>.86 else 0)-(.14 if e/w<-.3 and y<14 else 0)+r(.03))))) for e in range(-int(w),int(w)+1)]
        [f.px(x,21,ramp(GR,.85)) for x in range(9,44)]; mancha(f,26,7,4.4,3.4,lambda a:1,GR,a=.22); f.px(24,5,'fff0e0')
    f.im.save(O+('olla_abierta' if abierta else 'olla_tapada')+'.png')
def fondo():                                                     # 480x270, en pantalla completa: salon en penumbra
    W,H=480,270; f=Fa(W,H,70)
    for y in range(H):
        for x in range(W):
            p=abs(math.sin(x*math.pi/20+.5*math.sin(y/60))); v=math.hypot((x-240)/250,(y-120)/170); f.px(x,y,ramp(CIR,max(0,min(.99,.30+.24*p+.50*v+r(.015)))))
    for x in range(W):                                           # guardamalleta y piso
        d=26+round(12*abs(math.sin(x*math.pi/80)))
        for y in range(d): f.px(x,y,ramp(TER,.34+.24*abs(math.sin(x*math.pi/16))+.012*y+r(.02)))
        f.px(x,d,ORO[1]); f.px(x,d+1,ORO[3]); [f.px(x,d+2+q,ORO[2 if x%2 else 4]) for q in range(4)]; [f.mul(x,d+6+q,.6+.05*q) for q in range(8)]
        for y in range(226,H): f.px(x,y,ramp(NOG,.42+.010*(y-226)+(.26 if (y-226)%11==0 else 0)+(.18 if (x+((y-226)//11)*37)%88==0 else 0)+r(.03)))
        f.px(x,224,ORO[2]); f.px(x,225,ORO[4])
    for y in range(226,H):                                       # alfombra con espirales en perspectiva
        e=(y-222)/48
        for x in range(W):
            Z=30/(e+.42); X=(x-240)*Z/28; Y=Z*4.2; u=(X+400)%26-13; v=(Y+400)%22-11; d=math.hypot(u,v*1.15); q=math.sin(3*math.atan2(v,u)+4.6*math.log(d+3)); f.px(x,y,ramp(TER,.62+r(.03)) if not(3<d<11 and q>.55) else mez(ramp(ORO,.5),ramp(TER,.6),.35)) if y>227 else None
    for s in(0,1):                                               # columnas con capitel de hojas y basa torneada
        X0=23 if s==0 else W-23
        for y in range(34,214): w=13.6+1.4*math.sin((y-34)/180*math.pi); [f.px(round(X0+q),y,ramp(['fff4ff','cdb0dc','8a70a0','4c3a5e'],max(0,min(.99,.18+.58*(q+w)/(2*w)+(.20 if (q+20)%5==0 else 0)+r(.02))))) for q in range(-round(w),round(w)+1)]
        for y0,rx,ry in((216,17,4.5),(222,20,5),(36,16,4)): mancha(f,X0,y0,rx,ry,lambda a:1,ORO,a=.3)
        for fila,(yy,L) in enumerate(((36,19),(38,15))): [hoja(f,X0+q*4,yy,-math.pi/2+q*.24,L,4.2,ORO+['4a2808']) for q in range(-3,4)]
        for m in(-1,1): voluta(f,X0+m*14,20,7,m,g=2.2)
    for pl,px_,py_ in((monstera(5,.8,mac=ORO),104,248),(monstera(8,.8,mac=ORO),W-104-92,248)):
        z=Image.new('RGBA',(W,H)); z.paste(pl[0].im,(px_,py_-pl[1])); f.im=Image.alpha_composite(f.im,z); f.P=f.im.load()
    for x,k,n in((52,CEL,1),(W-52-62,MAG,3)): 
        m=maquina(k,n,('COMPLETO','','HUEVO')[n-1])[0]; z=Image.new('RGBA',(W,H)); z.paste(m.im,(x,142)); f.im=Image.alpha_composite(f.im,z); f.P=f.im.load()
    random.seed(8)
    for _ in range(46): x,y=random.randint(0,W),random.randint(40,225); R0=random.randint(5,15); k=random.choice(('ffd070','ff80d0','80e0ff','c090ff')); a=random.uniform(.10,.26); brillo(f,x,y,R0,R0,k,a)
    for x in(120,360): arana(f,x,30,1.1)
    for y in range(H):                                           # penumbra para que lo de adelante resalte
        for x in range(W): v=math.hypot((x-240)/300,(y-135)/200); f.mul(x,y,.62-.22*min(1,v))
    f.im.convert('RGB').save(O+'fondo_casino.png')
if __name__=='__main__':
    frente(); palanca(0); palanca(1); olla(0); olla(1); fondo()
    A=Image.open(O+'fondo_casino.png').convert('RGBA').resize((1920,1080),0)
    def P2(n,cx_,cy_,w,h): i=Image.open(O+n+'.png').convert('RGBA').resize((w,h),0); A.alpha_composite(i,(int(cx_-w/2),int(cy_-h/2)))
    P2('maquina_frente',930,558,1020,870); P2('palanca_arriba',1395,493,96,219); P2('palanca_abajo',1560,493,96,219); P2('olla_tapada',150,900,156,156); P2('olla_abierta',150,740,156,156)
    A.convert('RGB').resize((1440,810)).save('Reports/QA_Capturas/interiores/casino_pantalla_arte.png')
