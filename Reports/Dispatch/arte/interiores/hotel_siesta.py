# Hotel La Siesta Larga (2 pisos). Primer piso: patio de la escala roja, corredores con encaje blanco, pabellon de dos pisos con arcos y jardin con piscina.
# Segundo piso: pasillo con tres piezas. Dibujado desde cero mirando las fotos del patio, la piscina y el frente.
from plantas import *
from vista import vista
MUR=['fffbea','f8efd6','ecdcb8','d2bc92','a48c66','6c583e']; RJ=['f8a878','d8703e','b04a26','843018','5a1e10','340f08']; TIE=['a07a58','7a5638','583a24','3a2416','24160e']; CERA=['f2d8c6','dcb6a0','c09480','967062','6a4c44']; ZV=['c8d4c4','9cb09c','748a78','506458','34443c']; ENC=['ffffff','f4f4ee','dcdcd2','b0b2aa','7c807a']; AZF=['8ab0e0','4a74b4','2c4e88','1c3460','10203c']; NAJ=['ffc890','f09048','cc662a','964418','5e280e']; ZOP=['c8a888','987458','6c4e3a','483226','2e1e18']; AG=['e8ffff','8cf0f4','3cd0e4','18a4cc','0f78a8','0c5480']
Q='Reports/QA_Capturas/interiores/'
def balaustre(f,x0,x1,y,h=28,ks=RJ,paso=9):                     # baranda de tablas caladas, como la escala del patio
    for x in range(x0,x1+1):
        u=(x-x0)%paso
        for j in range(4,h-3):
            t=(j-4)/(h-7); hueco=1.0+1.7*abs(math.sin(t*math.pi*2)); 
            if abs(u-paso/2)>hueco*.75: f.px(x,y-h+j,ramp(ks,.18+.05*u+.12*t+r(.04)))
        for j in range(4): f.px(x,y-h+j,ramp(ks,.02+.15*j+r(.02))); j<3 and f.px(x,y-3+j,ramp(ks,.2+.18*j+r(.02)))
def encaje(f,x0,x1,y):                                          # cenefa blanca calada del corredor
    for x in range(x0,x1+1):
        for j in range(7): f.px(x,y+j,ramp(ENC,.05+.09*j+r(.02)))
        u=(x-x0)%14; a=(u-7)/7; h=round(7+6*math.sqrt(max(0,1-a*a)))
        for j in range(h):
            aro=math.hypot(u-7,(j-5)*1.15); lat=math.hypot(min(u,14-u),j-3)
            if not(aro<3.4 and aro>1.3) and not lat<1.7: f.px(x,y+7+j,ramp(ENC,.10+.05*j+(.3 if aro<4.4 and j>5 else 0)))
def arcop(f,x0,x1,y0,y1,t='',cort=1,ks=RJ,luz=0,lado=1):                # puerta-ventana de dos hojas con abanico de vidrio, como las del frente
    cx=(x0+x1)/2; R0=(x1-x0)/2; yc=y0+R0; D_=lambda X,Y,m=0:den(X,Y,x0,x1,y0,y1,m)
    for Y in range(y0-8,y1+1):
        for X in range(x0-8,x1+9):
            if D_(X,Y):
                d=math.hypot(X-cx,Y-yc); a=math.degrees(math.atan2(yc-Y,X-cx)); v=(Y-y0)/(y1-y0)
                if Y<yc-1:                                      # abanico
                    k=ramp(ks,.35+r(.04)) if d>R0-3 or (a%22.5<4.5 or a%22.5>19) and d>6 or d<6 or abs(d-R0*.55)<1 else ramp(['fff2c0','f6c870','a87038'] if luz else VDR,.15+.5*v+(-.2 if (X+Y)%23<4 else 0)+r(.03))
                elif Y<yc+3: k=ramp(ks,.12+.12*(Y-yc+1))
                else:
                    u=(X-x0)%(R0+.5); m=R0; vidr=6<u<m-6 and yc+8<Y<y1-26
                    if vidr: k=ramp(['ffffff','eef0f2','d2d8e0','a4b0bc'],.12+.35*abs(math.sin((X-x0)*.9))+.15*v+r(.03)) if cort else ramp(VDR,.4+r(.05)); k=ramp(FIE,.3) if (round(u)%5==1) else k
                    else: e=min(u,m-u); pan=y1-22<Y<y1-5 and 5<u<m-5; k=ramp(ks,.26+.16*(X-x0)/(x1-x0)+(.32 if e<1 else 0)+(.20 if (5<u<7 or yc+6<Y<=yc+8 or Y==y1-26) else 0)+(-.10+.3*((Y-y1+22)/17) if pan else 0)+r(.04))
                f.px(X,Y,k)
            elif D_(X,Y,7): f.px(X,Y,ramp(ks,.10+(.22 if X>cx else 0)+(.30 if not D_(X,Y,6) else 0)+(-.06 if D_(X,Y,3) else 0)+r(.03)))
    for Y in range(y0,y1+1):
        for X in range(x0,x1+1): D_(X,Y) and not D_(X-3,Y-4) and f.mul(X,Y,.70)
    f.G(round(cx)-3,y0-13,round(cx)+3,y0-3,ks,.1,.3,.4); mancha(f,cx+R0*.16,y1-34,1.6,1.8,lambda a:1,ORO)
    if t: a=f.ancho(t,L3)//2; px_=x1+15 if lado>0 else x0-15; mancha(f,px_,yc+8,8,7,lambda q:.95,ENC,a=.05,k=.2); f.txt(t,px_-a,yc+6,ROJ[3],None,L3)
def cristalp(f,x0,x1,y0,y1,ks=RJ):                              # ventana alta del corredor con postigo y alfeizar
    caja(f,x0-5,y0-5,x1+5,y1+4,ks,.14,.3,.3); [f.px(X,Y,ramp(['5a7684','36505e','203642','12222c'],.10+.5*(Y-y0)/(y1-y0)+(-.25 if (X-x0+(Y-y0)*.7)%26<6 else 0)+r(.03))) for X in range(x0,x1+1) for Y in range(y0,y1+1)]
    [f.px(X,Y,ramp(ENC,.12+.4*abs(math.sin(X*.8))+(.2 if Y>y1-6 else 0))) for X in range(x0,x1+1) for Y in range(y0,y1+1) if abs(X-(x0+x1)/2)>(x1-x0)*.24+3*math.sin((Y-y0)/(y1-y0)*3)]; f.R((x0+x1)//2,y0,(x0+x1)//2+1,y1,ks[2]); f.R(x0,y0+12,x1,y0+13,ks[2]); f.R(x0-8,y1+4,x1+8,y1+6,ks[0]); f.R(x0-8,y1+7,x1+8,y1+7,ks[4]); [f.mul(x,y1+8+j,.7+.1*j) for x in range(x0-7,x1+10) for j in range(3)]
def faroliz(f,x,y):                                             # farolito de fierro con volutas
    for a in range(0,400,8): t=math.radians(a); q=2+a/400*7; f.px(round(x+q*math.cos(t)),round(y+q*math.sin(t)),FIE[1+(a//8)%2])
    linea(f,x,y-9,x+13,y-9,FIE[1],1); f.R(x+13,y-9,x+13,y-4,FIE[2]); [f.R(x+13-j,y-4+j,x+13+j,y-4+j,FIE[2]) for j in range(4)]
    for Y in range(y,y+10): w=4-(Y-y)*.18; [f.px(round(x+13+e),Y,FIE[2] if abs(e)>w-1 else ramp(['fffbe0','ffe08a','f0a83a'],.1+.12*abs(e)+.05*(Y-y))) for e in range(-4,5) if abs(e)<=w]
    for Y in range(y,y+48):
        for X in range(x-14,x+41): d=math.hypot(X-x-13,(Y-y-6)*.8)/30; 0<=X<f.W and d<1 and f.P[X,Y][3] and f.mul(X,Y,(1+.20*(1-d),1+.15*(1-d),1+.04*(1-d)))
def estuco(f,x0,x1,y0,y1,zoc=20):                               # muro crema con textura, zocalo de piedra oscura
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): f.px(x,y,ramp(MUR,.10+.10*(x-x0)/(x1-x0)+.10*(y-y0)/(y1-y0)+.025*math.sin(x*.21+y*.13)+.02*math.sin(x*.07-y*.3)+r(.03)))
    if zoc: 
        y=y1-zoc
        for x in range(x0,x1+1): f.px(x,y-1,MUR[0]); f.px(x,y,ZOP[4])
        q=x0-9
        while q<x1:
            for m in (0,1):
                w=random.randint(14,24); t=random.uniform(.15,.5); [f.px(X,Y,ramp(ZOP,t+(.4 if X==q+w-1 or Y==y+(m+1)*zoc//2 else -.12 if Y==y+m*zoc//2+1 else 0)+.08*math.sin(X*.5+Y*.8)+r(.05))) for X in range(max(x0,q+m*7),min(x1+1,q+w+m*7)) for Y in range(y+1+m*zoc//2,y+1+(m+1)*zoc//2)]
            q+=14
def zinc(f,x0,x1,y0,y1,ks=ZV):
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): u=(x-x0)%8; f.px(x,y,ramp(ks,.20+.42*abs(u/8-.4)+.14*(y-y0)/(y1-y0)+(.26 if (y-y0)%26==25 else 0)+(.10 if (x//8*7+y//26*3)%5==0 else 0)+r(.03)))
def ceram(f,x0,x1,y0,y1,t=22,ox=0,oy=0):                        # palmeta de ceramica rosada, con brillo y junta clara
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            u,v=(x-ox)//t,(y-oy)//t; a,b=(x-ox)%t,(y-oy)%t; h=(u*73+v*151+u*v*17)%23/23; f.px(x,y,ramp(CERA,.20+.14*(h-.5)+.05*math.sin(x*.05+y*.08)+(.36 if a==0 or b==0 else -.12 if a==1 or b==1 else .07 if a==t-1 or b==t-1 else 0)+(-.06 if (a+b)%t<3 and h>.6 else 0)+r(.03)))
def pilar(alto):
    f=Fa(26,alto+10,5); by=alto+4; suelo(f,4,21,by-1,5,120)
    for y in range(0,by-12): [f.px(6+i,y,ramp(RJ,(.02,.10,.18,.26,.30,.34,.38,.46,.58,.72,.84,.95)[i]+.05*math.sin(y*.07+i*.5)+(.12 if (y*3+i*11)%41==0 else 0)+r(.03))) for i in range(12)]
    for y,w in ((0,3),(1,3),(2,2),(by-20,1),(by-15,2),(by-14,2)): f.R(6-w,y,17+w,y,RJ[1 if y<3 else 2]); f.R(6-w,y+1,17+w,y+1,RJ[4])
    for y in range(by-13,by): [f.px(x,y,ramp(PIED,.10+.45*(x-3)/20+.02*(y-by+13)+r(.06))) for x in range(3,23)]
    f.R(3,by-13,22,by-13,PIED[0]); return f,by,(4,21,8)
def escala():                                                   # la escala roja: tramo que sube al fondo, descanso y tramo que vuelve hacia la galeria
    f=Fa(330,330,4); by=322; X0,X1=226,312; n=12; dy=12; yt=by-4-n*dy          # yt = borde del descanso
    suelo(f,X0,X1,by-2,6,120)
    for x in (X0+3,X1-7):                                       # postes del descanso
        for y in range(yt,by-78): [f.px(x+i,y,ramp(RJ,.35+.12*i+r(.03))) for i in range(5)]
    for y in range(yt-26,yt+1): [f.px(x,y,ramp(RJ,.10+.10*(x-X0)/86+(.32 if (y-yt)%7==0 else 0)+.04*math.sin(x*.2+y)+r(.03))) for x in range(X0,X1+1)]
    # tramo alto: del descanso a la galeria, hacia arriba a la izquierda, con su cara de abajo
    a0,b0=X0+4,yt-8; a1,b1=74,yt-8-98; m=(b1-b0)/(a1-a0)
    for x in range(a1,a0+1):
        y=b0+m*(x-a0); [f.px(x,round(y)+j,ramp(RJ,.30+.018*j+(.30 if j in(0,15) else 0)+.03*math.sin(x*.16)+r(.03))) for j in range(16)]; [f.px(x,round(y)+16+j,ramp(RJ,.74+.02*j+(.1 if x%14==0 else 0)+r(.03))) for j in range(10)]
    for q in range(n+1): x=a0-round(q*(a0-a1)/n); y=round(b0+m*(x-a0)); f.R(x-12,y-2,x+1,y,RJ[0]); f.R(x-12,y+1,x+1,y+1,RJ[4])
    for x in range(a1,a0+1):                                    # baranda calada del tramo alto
        y=round(b0+m*(x-a0)); u=(a0-x)%9
        for j in range(4,27):
            if abs(u-4.5)>(1+1.7*abs(math.sin(j/27*math.pi*2)))*.75: f.px(x,y-j,ramp(RJ,.20+.05*u+r(.04)))
        for j in range(5): f.px(x,y-31+j,ramp(RJ,.02+.13*j)); 
    balaustre(f,X0,X1,yt-25,30)                                 # baranda del fondo del descanso
    for q in range(n):                                          # peldanos: huella clara con desgaste, contrahuella en sombra
        y=yt+q*dy
        for x in range(X0+4,X1-3):
            for j in range(dy): k=(.04+.03*j if j<7 else .62+.05*(j-7)); f.px(x,y+j,ramp(RJ,k+.12*(x-X0)/86-(.06 if j<7 and abs(x-(X0+X1)/2)<20 else 0)+.04*math.sin(x*.19+q*2)+(.10 if j==6 else 0)+r(.035)))
            f.px(x,y+6,RJ[0] if x%17 else RJ[1])
    for lado,x in ((0,X0-3),(1,X1-3)):                          # zancas con balaustres calados y pasamanos
        for y in range(yt-2,by-3):
            for i in range(6): f.px(x+i,y,ramp(RJ,.12+.14*i+(.0 if lado else .1)+r(.03)))
        for q in range(n*2+1):
            y=yt+q*6; h=27
            for j in range(4,h): w=2.0-1.1*abs(math.sin(j/h*math.pi*2)); [f.px(round(x+2.5+e),y-j,ramp(RJ,.20+.18*(e+2)+r(.03))) for e in (-2,-1,0,1,2) if abs(e)<=w] if q%2==0 else None
        for y in range(yt-30,by-30): [f.px(x-1+i,y,ramp(RJ,(.0,.02,.10,.22,.38,.55,.72,.9)[i]+r(.02))) for i in range(8)]
        for y in range(by-40,by): [f.px(x-2+i,y,ramp(RJ,(.02,.08,.16,.26,.36,.48,.60,.75,.86,.96)[i]+r(.02))) for i in range(10)]
        mancha(f,x+2.5,by-44,5.5,5.5,lambda a:1,RJ,a=.18)
    return f,by,(X0-4,X1+4,100)
def banca_fierro(seed=5):                                       # banca de fierro azul con asiento de tablas naranjas
    f=Fa(86,62,seed); by=56; suelo(f,8,76,by-1,4,115)
    for x in (9,74): tallo(f,x,8,x,by,AZF,0,3); mancha(f,x+1,7,3,3,lambda a:1,AZF)
    for x in range(9,77): u=(x-9)/67; y=6-round(4*math.sin(u*math.pi)); f.R(x,y,x,y+2,AZF[1]); f.px(x,y+3,AZF[3]); f.R(x,28,x,29,AZF[2])
    for cx in (26,43,60):
        for a in range(0,360,7): t=math.radians(a); X,Y=cx+6.5*math.cos(t)*abs(math.cos(t*2))**.5,17+7*math.sin(t)*abs(math.cos(t*2))**.5; f.px(round(X),round(Y),AZF[1]); f.px(round(X)+1,round(Y),AZF[3])
        [f.R(cx+s*9,6,cx+s*9,28,AZF[2]) for s in (-1,1)]; mancha(f,cx,17,2,2,lambda a:1,AZF)
    for q in range(3): [f.px(x,30+q*4+j,ramp(NAJ,.06+.16*j+.08*math.sin(x*.12+q*2)+.06*math.sin(x*.5+q)+r(.03))) for x in range(6,80) for j in range(4)]
    f.R(6,42,79,44,NAJ[3]); [tallo(f,x,44,x+d,by,AZF,0,3) for x,d in ((10,-2),(72,3))]; tallo(f,12,50,72,50,AZF); return f,by,(6,79,14)
def poltrona(seed=6):                                           # poltrona con funda de tapiz floreado
    f=Fa(58,60,seed); by=55; suelo(f,8,50,by-1,5,120); ks=['f4ecdc','ddd0ba','bcae98','8e826e','60564a']
    def flo(x0,x1,y0,y1): 
        for x in range(x0,x1):
            for y in range(y0,y1):
                if f.P[x,y][3]==255 and ((x*3+y*5)%17<2 or (x*5-y*3)%19<2): f.px(x,y,('a8704e','7a8468','8c5a6c')[(x//6+y//5)%3])
    mancha(f,29,20,19,19,lambda a:.94+.05*math.cos(a*4),ks,a=.20); [mancha(f,x,34,8.5,13,lambda a:.95+.04*math.cos(a*3),ks,a=.22) for x in (12,46)]; mancha(f,29,34,15,9,lambda a:.95+.05*math.cos(a*4),ks,a=.08,k=.25)
    for y in range(38,by): [f.px(x,y,ramp(ks,.30+.24*abs(math.sin(x*.5))+.012*(y-38)+.1*(x-8)/42+r(.03))) for x in range(8,51)]
    flo(6,54,2,by); [f.px(x,38,ks[3]) for x in range(16,43)]; cojin(f,29,24,9,8,NAJ); return f,by,(8,50,16)
def reposera2(seed=4):                                          # reposera blanca de tablillas junto a la piscina
    f=Fa(38,58,seed); by=52; suelo(f,5,32,by-1,4,110)
    for y in range(4,by-3):
        t=(y-4)/(by-7); w=12.5+(1.5*math.sin(t*math.pi)); z=y<22
        for e in range(-15,16):
            if abs(e)<=w and (y%5 or abs(e)>w-2.5): f.px(round(19+e),y,ramp(ENC,.03+.12*(e+w)/(2*w)+(.05 if z else .16)+(.2 if y in(22,23) else 0)+(.12 if y%5==4 else 0)+r(.02)))
    [f.R(x,by-4,x+2,by,ENC[3]) for x in (7,29)]; return f,by,(6,32,26)
def cerco(w,seed=3):                                            # cierre de fierro negro de la piscina
    f=Fa(w,44,seed); by=40
    for x in range(w):
        for j in (0,1): f.px(x,8+j,FIE[1+j]); f.px(x,by-6+j,FIE[1+j])
        if x%8==3: f.R(x,8,x,by-5,FIE[1]); f.R(x+1,8,x+1,by-5,FIE[3])
    for x in range(1,w-3,56): f.R(x,4,x+2,by,FIE[2]); f.R(x,4,x,by,FIE[0]); mancha(f,x+1,4,2.4,2.4,lambda a:1,FIE)
    return f,by,(0,w-1,4)
def globo():
    f=Fa(24,88,2); by=84; suelo(f,8,16,by-1,3,110); f.R(11,14,12,by-1,FIE[1]); f.R(13,14,13,by-1,FIE[3]); mancha(f,12,9,7,7,lambda a:1,['ffffff','fff8e0','f4e4b4','c8b888'],a=.06,k=.35); f.R(9,by-3,15,by-1,FIE[2]); return f,by,(9,15,5)
def piscina(f,x0,x1,y0,y1):                                     # piscina de lado curvo, borde claro y chorros
    cy=(y0+y1)/2; 
    def dn(X,Y,m=0): return Y>=y0-m and Y<=y1+m and X<=x1+m-(Y-y0)*.0 and (X>=x0+36 or ((X-x0-36)/(36+m))**2+((Y-cy)/((y1-y0)/2+m))**2<=1)
    for Y in range(y0-16,y1+17):
        for X in range(x0-16,x1+17):
            if dn(X,Y):
                p=dn(X,Y-9); w=math.sin(X/8+2*math.sin(Y/9))+math.sin(Y/4+X/15+1.5*math.sin(X/21)); t=.36+.24*(Y-y0)/(y1-y0)+(-.26 if w>1.45 else -.10 if w>1.05 else .05 if w<-1.3 else 0); f.px(X,Y,ramp(AG,t+r(.02)) if p else ramp(['bff4f8','62c4d8','2f8cae'],.2+.5*((X//9+Y//5)%2)*.4+r(.05)))
                if p and not dn(X,Y-13): f.px(X,Y,AG[0] if (X//3)%3 else AG[1])
            elif dn(X,Y,13): f.px(X,Y,ramp(PIED,.05+.16*((X//17+Y//11)%2)*.4+(.28 if X%17==0 or Y%11==0 else 0)+(.3 if not dn(X,Y,12) else 0)+r(.04)))
            elif dn(X-2,Y-3,13): f.mul(X,Y,.72)
    for cx,yy in ((x0+60,y0+16),(x0+112,y0+13)):                 # chorritos de agua
        for q in range(46): X,Y=cx+random.gauss(0,7),yy+random.gauss(0,3.5); f.px(round(X),round(Y),random.choice(('ffffff','ffffff',AG[0],AG[1])))
        for a in range(0,180,6): t=math.radians(a); f.px(round(cx-8+9*math.cos(t)),round(yy-9*math.sin(t)),'ffffff')
    for x in (x1-34,x1-22): [f.R(x,y0-12+abs(q)*0,x+1,y0+20,MET[0 if q else 2]) for q in (0,)]; f.R(x,y0-12,x+1,y0+20,MET[1]); f.R(x+1,y0-12,x+1,y0+20,MET[3])
    [f.R(x1-34,y0+q,x1-21,y0+q+1,MET[2]) for q in (4,11,18)]
def bodegon(f,x0,y0,x1,y1):                                     # cuadro de tomates, cebollin y pina del corredor
    cuadro(f,x0,y0,x1,y1,lambda x,y:f.px(x,y,ramp(['fff0a0','f0c040','c08020','6a5020'],.15+.6*(y-y0)/(y1-y0)+.1*math.sin(x*.3)+r(.05))),NOG)
    cx=(x0+x1)//2; [hoja(f,cx-6+q*3,y1-10,math.radians(-120+q*18),24,2.6,HOJA[q%2:]) for q in range(5)]
    for X,Y,R0 in ((cx-15,y1-12,9),(cx+3,y1-9,8),(cx+20,y1-13,10)): mancha(f,X,Y,R0,R0*.86,lambda a:.95+.07*math.sin(a*5),ROJ,a=.22); hoja(f,X,Y-R0*.7,-.4,6,1.6,HOJA[1:]); hoja(f,X,Y-R0*.7,3.4,6,1.6,HOJA[1:])
    [f.px(x,y,f.P[x,y]) for x in (x0,) for y in (y0,)]
def primer_piso():
    W,H=832,704; S=Salon('hotel_siesta','Hotel La Siesta Larga',W,H); f=Fa(W,H,11); YM=430
    vista(f,96,180)
    f.R(0,100,W-1,YM,HOJA[4])
    for q in range(900):                                        # cerco verde del fondo, hoja por hoja
        x=random.uniform(-4,W+4); y=random.gauss(110,8)+4*math.sin(x*.06); k=max(0,min(2,round(1.1+(y-112)/9+random.uniform(-.5,.5)))); hoja(f,x,y,random.uniform(-2.6,-.5),random.uniform(9,15),random.uniform(2.6,3.8),(HOJA if (x//90)%2 else PIN2[:5])[k:] if k<2 else HOJA[2:],0,3)
    for y in range(118,YM):                                     # pasto del jardin
        for x in range(320,W-8): f.px(x,y,ramp(HOJA,.24+.06*math.sin(x/23+y/17)+.05*math.sin(x/8-y/11)+(.22 if y<128 else 0)+r(.09)))
    for _ in range(2600): x,y=random.randint(322,W-10),random.randint(126,YM-1); k=random.random(); [f.px(x+q//2,y-q,ramp(HOJA,.12+.14*q)) for q in range(3)]
    for _ in range(170): x,y=random.randint(324,W-10),random.randint(130,300); f.px(x,y,random.choice(('ffffff','ffe070','ffb0d0'))); f.px(x+1,y,'f8e8c0')
    piscina(f,452,742,158,236)
    for bx,by,R0 in ((392,196,40),(790,176,40),(370,300,60)): [f.mul(x,y,.80) for x in range(int(bx-R0),int(bx+R0)) for y in range(int(by-R0*.3),int(by+R0*.3)) if ((x-bx)/R0)**2+((y-by)/(R0*.3))**2<.75+.25*math.sin(x*.4+y*.5) and x>330]
    # pabellon derecho, de un piso
    zinc(f,500,W-9,262,316); f.R(498,258,W-9,262,ZV[1]); f.R(498,263,W-9,263,ZV[4]); [f.px(498+q,y,ZV[1+q]) for y in range(262,317) for q in range(3)]
    f.R(498,317,W-9,320,ENC[1]); f.R(498,321,W-9,321,ENC[3]); estuco(f,502,W-9,322,YM); 
    # pabellon izquierdo, de dos pisos
    zinc(f,8,338,120,146); f.R(8,116,342,120,ZV[1]); f.R(8,121,342,121,ZV[4]); f.R(8,146,344,151,ENC[1]); f.R(8,152,344,152,ENC[3]); estuco(f,8,334,153,296,0); estuco(f,8,334,330,YM)
    for x in (10,120,226,326): f.G(x,153,x+7,292,RJ,.10,.5,.05); f.R(x-2,153,x+9,156,RJ[1])
    f.R(8,157,334,160,RJ[2]); f.R(8,157,334,157,RJ[0]); oscuro(f,8,334,153,14,.62)
    arcop(f,44,86,188,288,'4',lado=1); arcop(f,150,192,188,288,'5',lado=-1); arcop(f,256,298,188,288,'6',lado=-1)
    for x in (128,232): faroliz(f,x+4 if x<200 else x+2,214) if 0 else None
    faroliz(f,100,176) if 0 else None
    vetas(f,8,288,338,326,['f0c08c','cc8c54','a4643a','7a4426','4e2814'],8,.16,1,.3,64); oscuro(f,8,338,288,8,.6)     # tablas de la galeria
    # primer piso, corredores
    cristalp(f,96,124,362,398); arcop(f,28,64,352,YM,'1',ks=RJ); bodegon(f,150,366,206,404); arcop(f,284,318,352,YM,'2',ks=RJ,lado=-1)
    arcop(f,524,560,346,YM,'3',ks=RJ); cristalp(f,592,620,356,396); cristalp(f,786,812,356,396)
    llavero(f,664,352,6,2,RJ[1:]); f.G(652,392,756,408,RJ,.3,.2,.3); f.txt('RECEPCION',704-f.ancho('RECEPCION')//2,397,ORO[:3],RJ[5])
    faroliz(f,638,360); faroliz(f,240,362)
    for x0,x1,y in ((8,338,331),(498,W-9,322)): oscuro(f,x0,x1,y,16,.55); encaje(f,x0,x1,y)
    # suelo del patio
    ceram(f,8,W-9,YM+1,H-15,22,8,YM+1); ceram(f,392,446,322,YM+1,18,392,322); [f.px(x,y,ramp(PIED,.2+r(.05)+(.3 if y%11==0 else 0))) for x in (*range(386,392),*range(447,453)) for y in range(322,YM+1)]
    for x in range(8,W-8):                                      # sombra de los corredores, con borde irregular
        b=478 if x<338 or x>498 else 0
        for y in range(YM+1,b+round(4*math.sin(x*.4)+3*math.sin(x*.13))): f.mul(x,y,.70 if y<YM+9 else .84)
    # eras de tierra con borde de piedra y sendero central
    def era(x0,x1,y0,y1,sem):
        random.seed(sem)
        for y in range(y0,y1+1):
            for x in range(x0,x1+1):
                e=min(x-x0,x1-x,y-y0,y1-y); f.px(x,y,ramp(PIED,.12+.10*e+(.35 if (x if y-y0==e or y1-y==e else y)%15==0 else 0)+(.25 if e==4 else 0)+r(.05)) if e<5 else ramp(TIE,.34+.09*math.sin(x*.2+y*.13)+(-.2 if e>5 and y-y0>8 and (x*7+y*13)%37==0 else 0)+(.25 if y-y0<9 else 0)+r(.10)))
        for _ in range((x1-x0)*(y1-y0)//60): x,y=random.randint(x0+7,x1-8),random.randint(y0+9,y1-7); k=random.random(); f.px(x,y,random.choice(('c8a060','8a9a3a','b06a30','6a8a38'))); f.px(x+1,y,'4a3018')
        for _ in range((x1-x0)//5): x,y=random.randint(x0+9,x1-9),random.randint(y0+12,y1-6); [hoja(f,x,y,math.radians(-150+q*30),random.uniform(6,10),1.7,HOJA[q%2:],0,3) for q in range(5)]
    era(338,398,500,640,3); era(456,606,500,640,4); 
    for x0,x1,y in ((338,398,640),(456,606,640)): [f.mul(x,y+1+j,.72+.09*j) for x in range(x0,x1+4) for j in range(3)]
    f.R(414,560,440,561,CERA[4]); f.R(414,586,440,587,CERA[4]); [f.R(x,560,x+1,587,CERA[4]) for x in (414,439)]; [f.R(x,572,x+4,574,NEG[2]) for x in (418,432)]   # tapa de la camara
    for _ in range(26): x,y=random.randint(330,620),random.randint(490,672); mancha(f,x,y,2,1.4,lambda a:.8+.3*math.sin(a*2),random.choice((BUG,BUG,CLAR)),a=.3)
    for bx,by,R0 in ((560,650,54),(372,650,40),(270,600,60)): [f.mul(x,y,.90) for x in range(int(bx-R0*1.3),int(bx+R0*1.3)) for y in range(int(by-R0*.4),int(by+R0*.4)) if ((x-bx)/R0)**2+((y-by)/(R0*.33))**2<.7+.35*math.sin(x*.33+y*.41) and 8<x<W-9]
    alfombra(f,86,596,196,664,['e8a878','c0603c','8e3a26','5e2016'],['f4e0b4','cca468','8a6434']); 
    bordes(f,MUR,104,16,RJ[2]); portal(f,W//2,RJ); felpudo(f,W//2,'LA SIESTA LARGA',['b8402a','8a2818','5a140c'],H-42); S.fondo(f)
    f=S.S['fondo'][0]
    # piezas
    g=Fa(334,40,3); balaustre(g,0,333,34,30); g.R(0,35,333,37,RJ[1]); g.R(0,38,333,39,RJ[4]); [(g.G(x,2,x+6,38,RJ,.08,.5,.1),mancha(g,x+3,2,4,3,lambda a:1,RJ)) for x in (0,108,214,326)]; 
    for x in range(74,140): [g.px(x,y,(0,0,0,0)) for y in range(0,35)]                              # paso de la escala a la galeria
    f2=g; [f.px(6+x,292+y,g.P[x,y]) for x in range(334) for y in range(40) if g.P[x,y][3]]
    for n,t in (('pilar_alto',pilar(138)),('pilar',pilar(148)),('escala',escala()),('banca_fierro',banca_fierro()),('poltrona',poltrona()),('reposera',reposera2()),('cerco',cerco(318)),('globo',globo()),('palmera',palmera()),('palmera_chica',palmera(4,108,170)),('monstera',monstera(3,1.0)),('monstera_maceta',monstera(8,.8,HOJA,['8a9098','5e656e','3e444c','262a30'])),('gomero',gomero()),('arbol_fino',arbol_fino()),('buganvilia',buganvilia()),('cinta',cinta(7)),('cinta_maceta',cinta(9,['e8a070','cc7848','a4562e','78381a','4c200c'])),('ficus',arbol_fino(12,HOJA,96,None,96)),('recepcion',recepcion(RJ,PINO,ORO,150,8)),('hamaca',hamaca()),('mesita',mesita())): S.pieza(n,t)
    for x in (16,124,320): S.pon('pilar',x-6,478)
    for x in (500,640,800): S.pon('pilar',x-6,478)
    S.pon('escala',-12+8,612)
    S.pon('cerco',446,268); S.pon('reposera',760,246); S.pon('reposera',726,268) if 0 else None; S.pon('reposera',400,238); S.pon('palmera',690,166); S.pon('palmera_chica',318,232); S.pon('globo',770,262)
    S.pon('buganvilia',344,338); S.pon('monstera',318,560); S.pon('monstera',312,634); S.pon('cinta',342,592); S.pon('gomero',470,566); S.pon('arbol_fino',500,622); S.pon('cinta',455,634); S.pon('cinta',548,636); S.pon('monstera',540,560)
    S.pon('recepcion',628,520); S.pon('poltrona',636,632); S.pon('banca_fierro',716,634); S.pon('ficus',748,560) if 0 else S.pon('monstera_maceta',742,694); S.pon('cinta_maceta',566,476); S.pon('ficus',532,478) if 0 else None
    S.pon('banca_fierro',14,474); S.pon('monstera_maceta',196,474) if 0 else S.pon('cinta_maceta',206,476); S.pon('poltrona',24,632); S.pon('mesita',116,646); S.pon('poltrona',196-30,694) if 0 else None; S.pon('monstera_maceta',2,694); S.pon('cinta_maceta',250,690); S.pon('hamaca',452,690) if 0 else None
    S.gente('recepcionista',704,474)
    S.muro(0,0,338,436); S.muro(498,0,W,436); S.muro(338,0,498,330); S.muro(338,330,390,436); S.muro(450,330,498,436); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H)
    S.muro(338,506,398,640); S.muro(456,506,606,640)
    S.ent=(W//2,H-34); S.sal=(W//2-26,H-14,W//2+26,H)
    S.punto('recepcion',704,532,'Shhh... los huéspedes duermen la siesta. Las piezas están arriba, por la escala roja.','Hablar',36); S.punto('piscina',420,346,'La piscina entre las palmeras. Prohibido despertar a los que flotan.','Mirar',34); S.punto('cuadro',178,446,'Tomates, cebollín y una siesta pendiente.','Mirar')
    S.escalera(264,626,'hotel_siesta_p2','Subir a las piezas',(270,650),30,'escala','escala'); S.guarda(Q+'25_hotel_siesta.png')
def mesita(seed=3):                                             # mesita redonda con te y flores
    f=Fa(54,56,seed); by=50; suelo(f,14,40,by-1,4,115); tallo(f,26,24,26,by-3,RJ,0,4); [tallo(f,27,by-10,27+d,by-1,RJ,0,2) for d in (-11,11)]
    for y in range(8,31): 
        for x in range(3,52): d=((x-27)/23)**2+((y-19)/9.5)**2; e=((x-27)/23)**2+((y-22)/9.5)**2; (d<=1 and f.px(x,y,ramp(RJ,.06+.18*(x-4)/46+.05*math.sin(x*.3+y*1.7)+(.2 if d>.86 else 0)+r(.03)))) or (d>1 and e<=1 and f.px(x,y,RJ[4]))
    mancha(f,16,19,5.5,4.6,lambda a:1,BLA,a=.1); f.R(21,17,23,18,BLA[2]); mancha(f,38,20,4,2.4,lambda a:1,BLA,a=.1); f.R(36,19,39,19,'a8602a'); [hoja(f,28,15,math.radians(-150+q*30),10,1.8,HOJA[q%2:]) for q in range(5)]; [mancha(f,28+a,7+b,2.6,2.4,lambda q:.9+.2*math.sin(q*5),BUG,a=.2) for a,b in ((-6,1),(0,-2),(6,2))]; mancha(f,28,16,3.6,4,lambda a:1,AZU,a=.2); return f,by,(12,42,10)
def hamaca():
    f=Fa(10,10,1); return f,8,None
# ================================================================== SEGUNDO PISO: LAS PIEZAS
def segundo_piso():
    W,H=832,576; S=Salon('hotel_siesta_p2','Hotel La Siesta Larga: las piezas',W,H); f=Fa(W,H,17); YM=128; YF=318
    MA=['e8b078','c88a54','a0683a','784a28','502e18','341c0e']; X_=[(8,272),(284,548),(560,823)]
    vetas(f,8,YM,272,YF,['c88a60','a4643e','80482a','5e311c','3e1e10'],9,.22,1,.32,58)                # pieza 4: parquet oscuro
    for y in range(YM,YF+1):                                    # pieza 5: ceramica clara
        for x in range(284,549): a,b=(x-284)%30,(y-YM)%26; h=((x-284)//30*7+(y-YM)//26*11)%9/9; f.px(x,y,ramp(['f8f0e2','e8dac4','d2c0a4','a8947a'],.16+.14*h+(.42 if a==0 or b==0 else 0)+.05*math.sin(x*.09+y*.15)+r(.03)))
    vetas(f,560,YM,823,YF,['ffe0a0','f0bc6c','d49848','a87030','744a1c'],13,.18,1,.36,84)              # pieza 6: tabla de pino con nudos
    for _ in range(34): x,y=random.randint(566,816),random.randint(YM+6,YF-6); mancha(f,x,y,2.4,1.5,lambda a:1,['c88a40','94602a','5e3a18'],a=.4)
    vetas(f,8,YF+30,823,H-15,MA,12,.20,1,.34,96)                # pasillo
    for x0,x1 in X_:
        estuco(f,x0,x1,18,YM,0)
        for x in range(x0,x1+1): [f.px(x,y,ramp(ENC,.04+.055*(y-8)+(.3 if y in(13,17) else 0))) for y in range(8,19)]; [f.px(x,YM-12+j,ramp(RJ,.10+.07*j+(.25 if j==3 else 0))) for j in range(12)]
        oscuro(f,x0,x1,19,10,.72); oscuro(f,x0,x1,YM,9,.55); [f.mul(x0+j,y,.74+.04*j) for y in range(YM,YF) for j in range(7)]
    f.R(0,0,W-1,7,RJ[3]); f.R(0,0,W-1,1,RJ[1])
    for cx,ks,luz in ((86,['f4f8fa','ccd6de','a0aebc','74849a','4e5c70'],0),(360,['f0708a','c02c50','901838','5c0c22','3c0816'],0),(700,['fff4d8','f0d49c','cca464','94703a','5e4420'],0)):      # ventanas de arco con baranda de fierro y cortinas
        x0,x1,y0,y1=cx-24,cx+24,30,110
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
        for s in (-1,1):                                        # cortina recogida con lazo
            for Y in range(27,YM-4):
                t=(Y-27)/(YM-31); w=22-13*math.sin(min(1,t/.62)*math.pi/2)**2 if t<.62 else 9+9*((t-.62)/.38)**.7; bx=x0-28 if s<0 else x1+28
                for i in range(int(w)): X=bx+i if s<0 else bx-i; f.px(X,Y,ramp(ks,.10+.42*abs(math.sin(i*(.75+.3*math.sin(t*3))+t*1.2))+.10*t+(.10 if s>0 else 0)+r(.03)))
            X=(x0-24 if s<0 else x1+24); Y=27+round((YM-31)*.62); mancha(f,X,Y,6,3,lambda a:1,ORO,a=.2)
        for y in range(YM+8,YM+96):                             # luz de la ventana en el piso
            for x in range(cx-40,cx+70): u=x-(y-YM)*.42-cx; abs(u)<22 and abs(u)>1 and (y-YM-8)%30>1 and f.mul(x,y,(1.16,1.12,1.02))
    # muros entre piezas y muro del pasillo, cortado bajo
    for x0 in (272,548):
        for y in range(8,YF+30): [f.px(x0+i,y,ramp(MUR,(.55,.05,.0,.02,.04,.05,.07,.08,.10,.14,.3,.62,.8)[i]+r(.02))) for i in range(13)]
    PU=((196,240,'4'),(300,344,'5'),(748,792,'6'))
    for x in range(0,W):
        if any(a<=x<=b for a,b,_ in PU): continue
        for y in range(YF,YF+9): f.px(x,y,ramp(MUR,.02+.012*(y-YF)+r(.02)))
        for y in range(YF+9,YF+32): f.px(x,y,ramp(MUR,.22+.012*(y-YF)+r(.03)) if y<YF+23 else ramp(RJ,.12+.06*(y-YF-23)+(.25 if y==YF+25 else 0)))
        f.px(x,YF,MUR[3]); f.px(x,YF+9,MUR[3])
    oscuro(f,8,823,YF+32,9,.6)
    for a,b,t in PU:                                            # vanos con jambas y la hoja abierta hacia adentro
        for y in range(YF-3,YF+34): [f.px(x,y,ramp(MA,.2+.01*(y-YF)+(.3 if (y-YF)%12==0 else 0)+r(.04))) for x in range(a,b+1)]
        for x0 in (a-6,b): 
            for y in range(YF-10,YF+33): [f.px(x0+i,y,ramp(RJ,.06+.12*i+r(.03))) for i in range(7)]
            f.R(x0-1,YF-13,x0+7,YF-10,RJ[0])
        for y in range(YF-66,YF-3): [f.px(b-5+i,y+i//2,ramp(RJ,.14+.10*i+(.3 if (y-YF)%21==0 else 0)+r(.03))) for i in range(7)]     # hoja abierta, de canto
        mancha(f,b-5,YF-32,1.8,1.8,lambda q:1,ORO); x=b+22; mancha(f,x,YF+16,9,7,lambda q:.96,ENC,a=.04,k=.2); f.txt(t,x-f.ancho(t,L3)//2,YF+14,ROJ[3],None,L3)
    # pasillo: alfombra larga, escala que baja y cuadros
    alfombra(f,250,396,800,452,['d88a78','a83c34','7a2222','4c1014'],['f4e0b4','cca468','8a6434'])
    ex0,ex1,ey0,ey1=40,176,410,520                              # hueco de la escala roja que baja
    for y in range(ey0,ey1+1):
        for x in range(ex0,ex1+1):
            n=(x-ex0)//17; u=(x-ex0)%17; f.px(x,y,ramp(RJ,min(.98,.06+.095*(7-n)+(.30 if u==0 else -.05 if u<4 else 0)+.05*math.sin(y*.25+n)+(.18 if y<ey0+16 else 0)+r(.03))))
    [f.mul(x,y,.55+.05*(y-ey0)) for x in range(ex0,ex1+1) for y in range(ey0,ey0+9)]; caja_=[(ex0-4,ey0-4,ex1+4,ey0-1),(ex0-4,ey0,ex0-1,ey1+4)]; [f.G(*q,RJ,.1,.3,.2) for q in caja_]
    for _ in range(5): pass
    cuadro(f,146,44,190,82,lambda x,y:f.px(x,y,ramp(['ffe0a0','f0a060','b06080','4a3a6a'],.1+.8*(y-44)/38+r(.03))),NOG); [f.px(x,82-j,ramp(['7a5a8a','4a3a5a','2e2440'],.3+r(.1))) for x in range(146,191) for j in range(int(9+6*math.sin(x*.16)+3*math.sin(x*.4)))]; mancha(f,178,54,4,4,lambda a:1,ORO,a=.02)
    cuadro(f,440,48,484,80,lambda x,y:f.px(x,y,ramp(['fff8e8','f0e0c4','d0b890'],.1+.5*(y-48)/32+r(.03))),PINO); [hoja(f,462,78,math.radians(-150+q*24),20,2.6,HOJA[q%2:]) for q in range(6)]; [mancha(f,462+a,58+b,3,2.8,lambda q:.9+.2*math.sin(q*5),BUG,a=.2) for a,b in ((-9,4),(0,-3),(9,3))]
    for x in (512,): f.G(500,28,543,YM-1,['f8c880','dc9a50','b87434','845020','56320f'],.14,.25,.2); [f.R(x,28,x,YM-1,'6a4018') for x in (500,514,528,543)]; [mancha(f,x,80,1.6,2,lambda a:1,ORO) for x in (511,525)]; f.R(498,25,545,28,'f8c880')       # closet
    tele(f,598,40,46,28,0); [f.px(620+q,70,NEG[2]) for q in range(3)]
    for k in range(8): x=762+(k%4)*12; f.G(x,56+(k//4)*0,x+8,64,ENC,.1,.3,.3) if k<4 else None
    f.R(758,66,812,69,NOG[1]); f.R(758,70,812,70,NOG[4]); [hoja(f,766,56,math.radians(-140+q*25),9,1.6,HOJA) for q in range(5)]
    for x,y in ((30,58),(142,96)): 0
    for cx,cy,ks in ((92,268,['f0dcc0','c89870','985e3c','5e3420']),(360,266,['e8f0f8','a8bcd4','6c88ac','3c5478']),(744,262,['fff0c8','f0b860','c87c34','7c4418'])):     # bajadas de cama tejidas, ovaladas
        for y in range(cy-26,cy+27):
            for x in range(cx-56,cx+57):
                d=math.hypot((x-cx)/54,(y-cy)/24)+.012*math.sin(math.atan2(y-cy,x-cx)*40); d<1 and f.px(x,y,ramp(ks,(.12,.55,.28,.8,.2,.62)[int(d*6)%6]+.10*math.sin(x*1.6+y)+r(.06))); 1<=d<1.05 and f.mul(x,y,.7)
    bordes(f,MUR,0,16,RJ[2]); S.fondo(f)
    g=Fa(154,40,3); balaustre(g,0,153,36,32); [(g.G(x,2,x+7,38,RJ,.08,.5,.1),mancha(g,x+4,3,5,4,lambda a:1,RJ)) for x in (0,146)]; S.pieza('baranda',(g,38,(0,153,6)))
    CU=['7a5440','543628','38221a','24140f','170c08']; GRM=['c4c6d0','9498a6','6a6e7e','484c5c']; ROS=['f8dce0','e4b4be','c48a98','946070']; MAR=['7a94cc','3e5ca4','243e7c','162a58','0e1a3a']
    for n,t in (('cama_grande',cama2(104,122,BLA,None,2,CU,CRE,8)),('cama_rosa',cama2(70,112,ROS,GRM,1,MA,GRM,5)),('cama_dormilon',cama2(70,112,ROS,GRM,1,MA,GRM,9,1)),('cama_azul',cama2(96,118,MAR,None,2,NAJ,BLA,6,0,0)),('velador',velador(CU)),('velador_claro',velador(NAJ,5)),('monstera_maceta',monstera(8,.8,HOJA,['f8f8f4','dcdcd4','b0b0a8','7c7c74'])),('cinta_maceta',cinta(9,['e8a070','cc7848','a4562e','78381a','4c200c'])),('poltrona',poltrona()),('mesita',mesita()),('banquillo',banquillo()),('ventilador',ventilador()),('maleta',maleta()),('pantuflas',pantuflas()),('carrito',carrito())): S.pieza(n,t)
    S.pon('cama_grande',136,YM+118); S.pon('velador',108,YM+36); S.pon('velador',236,YM+36) if 0 else None; S.pon('maleta',20,YM+92); S.pon('monstera_maceta',2,YM+178); S.pon('pantuflas',108,YM+110)
    S.pon('cama_dormilon',388,YM+112); S.pon('cama_rosa',470,YM+112) if 0 else S.pon('cama_rosa',462,YM+112); S.pon('velador_claro',290,YM+40) if 0 else None; S.pon('cinta_maceta',282,YM+56) if 0 else None; S.pon('banquillo',470,YM+168); S.pon('pantuflas',372,YM+118)
    S.pon('cama_azul',572,YM+118); S.pon('velador_claro',676,YM+36); S.pon('ventilador',774,YM+66); S.pon('banquillo',588,YM+172); S.pon('maleta',716,YM+120)
    S.pon('baranda',32,532); S.pon('poltrona',232,566) if 0 else S.pon('poltrona',316,548); S.pon('mesita',378,552); S.pon('poltrona',436,548); S.pon('monstera_maceta',736,556); S.pon('cinta_maceta',540,556); S.pon('carrito',610,500); S.pon('monstera_maceta',196,556); S.pon('monstera_maceta',204,400) if 0 else None
    for x0 in (0,272,548,824): S.muro(x0,0,x0+(12 if x0 in(272,548) else 8),YF+30)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W,H); S.muro(36,400,180,416); S.muro(34,400,42,532)
    b=[0]+[v for a_,b_,_ in PU for v in (a_-6,b_+7)]+[W]; [S.muro(b[i],YF-4,b[i+1],YF+30) for i in range(0,len(b),2)]
    S.ent=(206,470); S.sal=(0,0,0,0)
    S.punto('dormilon',430,YM+128,'Zzz... Zzz... Lleva durmiendo desde el almuerzo de ayer.','Mirar'); S.punto('cama_grande',190,YM+136,'Sábanas recién planchadas. Dan ganas de quedarse.','Mirar'); S.punto('ventana',700,YM+22,'Desde aquí se ven los cerros y las palmeras de la piscina.','Mirar')
    S.escalera(170,470,'hotel_siesta','Bajar al patio',(206,470)); S.guarda(Q+'25_hotel_siesta_p2.png')
def banquillo(seed=3):
    f=Fa(66,36,seed); by=31; suelo(f,6,58,by-1,4,110)
    for q in range(4): [f.px(x,6+q*4+j,ramp(NAJ,.06+.18*j+.08*math.sin(x*.14+q*2)+r(.03))) for x in range(4,62) for j in range(3)]
    f.R(4,22,61,23,NAJ[3]); [tallo(f,x,23,x+d,by-1,NAJ,0,4) for x,d in ((8,-2),(54,2))]; return f,by,(4,61,12)
def ventilador(seed=3):                                         # ventilador de pie verde agua
    f=Fa(44,74,seed); by=68; suelo(f,10,34,by-1,4,115); VA=['e8ffe8','b0f0b4','70cc80','3e9454','22603a']; mancha(f,22,by-4,13,4.6,lambda a:1,VA,a=.2); tallo(f,21,34,21,by-6,ENC,0,3)
    for Y in range(2,40):
        for X in range(2,43):
            d=math.hypot(X-22,Y-20); a=math.atan2(Y-20,X-22)
            if d<18: k=None; t=(a*3/(2*math.pi)+d*.03)%1; k=ramp(VA,.15+.5*t) if t<.62 and d<15 else None; k and f.px(X,Y,k); (abs(d-17)<.8 or abs(d-10)<.5 or (a*16/math.pi)%1<.16) and f.px(X,Y,ENC[1 if X<22 else 2])
    mancha(f,22,20,4,4,lambda a:1,VA,a=.1); return f,by,(12,32,8)
def maleta(seed=5):                                             # maleta de cuero con correas
    f=Fa(54,46,seed); by=41; suelo(f,4,48,by-1,4,120); ks=['e0a868','b87a40','8c5428','5e3416','3a1e0c']
    for y in range(12,by): [f.px(x,y,ramp(ks,.16+.18*(x-4)/44+.24*(y-12)/28+.04*math.sin(x*.6+y*.4)+(.3 if y in(24,) else 0)+r(.03))) for x in range(4,49) if not((x in(4,48)) and y in(12,by-1))]
    [f.G(x,12,x+4,by-1,ks,.6,.2,.2) for x in (12,36)]; [f.R(x,25,x+4,28,ORO[1]) for x in (12,36)]; [f.px(x,y,NEG[2]) for x,y in [(20,11),(20,10),(20,9),(21,8),*[(q,7) for q in range(22,31)],(31,8),(32,9),(32,10),(32,11)]]; [f.px(x+a,33+b,k) for x,k in ((22,'e8413c'),(28,'55aede')) for a in range(5) for b in range(4)]; return f,by,(4,48,12)
def carrito(seed=4):                                            # carro de ropa blanca del hotel
    f=Fa(78,72,seed); by=66; suelo(f,8,70,by-1,5,120)
    for x in (8,66): tallo(f,x,14,x,by-5,MET,0,3)
    for y in (22,44): [f.px(x,y+j,ramp(MET,.10+.14*j+.1*(x-8)/60)) for x in range(8,69) for j in range(4)]
    for q in range(3): [f.px(x,y,ramp((ENC,CELS,ENC)[q],.06+.10*((y-6)%5)+.12*(x-12)/16*0+.05*math.sin(x*.4)+r(.02))) for x in range(12+q*18,28+q*18) for y in range(6+q%2*3,22)]
    for q in range(2): [f.px(x,y,ramp((ROSA_,ENC)[q],.06+.10*((y-28)%6)+.05*math.sin(x*.4)+r(.02))) for x in range(13+q*28,37+q*28) for y in range(30,44)]
    [f.px(x,y,ramp(AZF,.12+.25*abs(math.sin(x*.35))+.012*(y-48)+r(.03))) for x in range(9,68) for y in range(48,by-4)]; [mancha(f,x,by-3,3.4,3.4,lambda a:1,FIE) for x in (13,64)]; tallo(f,66,14,74,8,MET,0,3); return f,by,(8,68,14)
CELS=['f4faff','cfe4f4','9cc0dc','6c94b4','466a88']; ROSA_=['fff0f4','f8ccd8','e09cb0','b06c84','784458']
def pantuflas(seed=2):
    f=Fa(26,18,seed); by=14; suelo(f,4,20,by-1,3,90); [(mancha(f,x,8,4,6,lambda a:1-.12*math.sin(a),AZU,a=.2),mancha(f,x,5,3,2.6,lambda a:1,ENC,a=.1)) for x in (7,17)]; return f,by,None
if __name__=='__main__': primer_piso()  # el segundo piso y las piezas estan en hotel_piezas.py
