# Iglesia del pueblo por dentro: cielo rosado pintado, columnas de madera barnizada, bancas y altar. Dibujada desde cero mirando las fotos.
from barrio import *
from formas import *
RS=['fff0f2','f8ccd4','e8a0b0','c87488','94506a','5a2c44']; BAR=['ffd0a0','e08a4c','b8582a','8a3818','5e200e','341008']; YES=['ffffff','f6f0e6','e4d8c8','c6b6a2','9c8a76','6a5a4a']
ESP=['e0a068','c07c48','9c5c30','7a4220','542a12','341808']; AZN=['a8d0f8','5c94dc','3464b0','1e4080','102450','081430']; BAN=['b07848','844e2a','5e3218','41200e','281206','160802']
def arco(x,cx,w,yt,k=1.0):                                       # alto del arco de medio punto en x
    u=(x-cx)/w; return yt+w*k*(1-math.sqrt(max(0,1-u*u)))
def rosca(f,cx,cy,R0,k,s=1,n=2.2):                               # voluta de yeso
    for q in range(int(R0*22)): t=q/(R0*22); a=t*n*2*math.pi; d=R0*(1-t); f.px(round(cx+s*d*math.cos(a)),round(cy+d*.7*math.sin(a)),k)
def llama(f,x,y,g=1): 
    for yy in range(y-13,y+9):
        for xx in range(x-11,x+12):
            d=math.hypot(xx-x,yy-y)/11
            if d<1 and 0<=xx<f.W and 0<=yy<f.H and f.P[xx,yy][3]: f.px(xx,yy,mez(f.P[xx,yy],(255,220,130),.40*(1-d)**1.5))
    f.px(x,y-3,'fff6c0'); f.R(x-(g>1),y-2,x+(g>1),y,'ffd45a'); f.px(x,y,'ff9a30')
def lampara_brazos(f,cx,y):                                      # lampara de velas de bronce
    linea(f,cx,0,cx,y,ORO[4]); mancha(f,cx,y+2,3,6,lambda a:.9+.1*math.cos(a*3),ORO,a=.15,k=.5)
    for i in range(-3,4):
        X=cx+i*8; Y=y+4-abs(i)*2; [f.px(round(cx+i*8*t/10),round(y+4+5*math.sin(t/10*math.pi)-abs(i)*2*t/10),ORO[2+(t>6)]) for t in range(11)]; f.R(X-2,Y-1,X+2,Y,ORO[1]); f.R(X-1,Y-6,X+1,Y-2,'fffaf0'); llama(f,X,Y-7)
def vitral(f,cx,y0,w,h,n):                                       # ventana de arco con vidrios de colores
    for x in range(cx-w-3,cx+w+4):
        for y in range(round(arco(x,cx,w+3.01,y0-3)),y0+h+4): f.px(x,y,ramp(BAR,.20+.5*(x-cx+w)/(2*w)+(.25 if y>y0+h else 0)))
    C=('azul','rojo','oro','verde','lila','turq')
    for x in range(cx-w,cx+w+1):
        for y in range(round(arco(x,cx,w+.01,y0)),y0+h+1):
            u,v=x-cx,y-y0; d=math.hypot(u,v-w*1.1); g=int((math.atan2(v-w*1.1,u)+3.2)*2.1); 
            if d<w*.42: k=P('oro')[1 if d<w*.22 else 0]; pl=abs(d-w*.42)<1
            elif d<w*.95: k=P(C[(g+n)%6])[1]; pl=abs((math.atan2(v-w*1.1,u)+3.2)*2.1%1)<.13 or d>w*.88
            else: a,b=(u+v)//9,(u-v)//9; k=P(C[(a*2+b*3+n)%6])[1 if (a+b)%2 else 0]; pl=(u+v)%9==0 or (u-v)%9==0
            f.px(x,y,'2a2430' if pl else mez(c(k),(255,255,255),.12+.22*(1-v/h)+r(.05)))
    f.R(cx-w-6,y0+h+4,cx+w+6,y0+h+6,YES[1]); f.R(cx-w-6,y0+h+7,cx+w+6,y0+h+7,YES[4])
def imagen(f,cx,by,h,manto,tun,aura=True):                       # imagen de bulto con manto, brazos juntos y corona
    if aura:
        for a in range(0,360,12): L=h*.20+(2 if a%24 else 5); linea(f,round(cx+h*.13*math.cos(math.radians(a))),round(by-h*.84+h*.13*math.sin(math.radians(a))),round(cx+L*math.cos(math.radians(a))),round(by-h*.84+L*math.sin(math.radians(a))),ORO[1])
    for y in range(by-round(h*.92),by+1):
        t=(y-by+h*.92)/(h*.92); w=h*(.075+.02*math.sin(t*3) if t<.18 else .10+.16*((t-.18)/.82)**.75)
        for x in range(round(cx-w),round(cx+w)+1):
            u=(x-cx)/w; pl=.10*math.sin(u*9+t*4); dentro=abs(u)<.42-.10*t and t>.20
            f.px(x,y,ramp(tun if dentro else manto,.22+.28*u+.10*t+pl*(1.2 if dentro else 1)+(.25 if abs(abs(u)-(.42-.10*t))<.07 and t>.2 else 0)+r(.03)))
        if t>.2: [f.px(round(cx+s*w),y,ORO[1]) for s in (-1,1)]
    R0=h*.075; mancha(f,cx,by-h*.80,R0,R0*1.25,lambda a:1,['ffe8d0','f0c8a0','cc9870','96684a'],a=.2,k=.4); 
    mancha(f,cx,by-h*.55,h*.05,h*.07,lambda a:1-.25*abs(math.sin(a)),['ffe8d0','f0c8a0','cc9870'],a=.2,k=.4)
    for q in (-2,0,2): f.R(cx+q,by-round(h*.97),cx+q,by-round(h*.92),ORO[0 if q else 1])
def iglesia():
    W,H,YM=832,960,216; S=Salon('iglesia','Iglesia del Pueblo',W,H); f=Fa(W,H,77); cx=W//2
    # piso de espiga barnizado
    for y in range(YM,H):
        for x in range(W):
            b=(x-cx)//22; i=(x-cx)%22; s=1 if b%2 else -1; q=y+(i if s>0 else 22-i); n=q//7; e=q%7; random.seed(n*131+b*977); k=random.uniform(-.09,.10); random.seed(x*131+y*7919)
            brillo=-.20*math.exp(-((x-cx)/60)**2)*(1-(y-YM)/(H-YM)*.6); f.px(x,y,ramp(ESP,.36+k+brillo+.04*math.sin(q/2.+i*.6)+(.26 if e==6 else -.06 if e==0 else 0)+(.20 if i==0 else 0)+r(.03)))
    # muros de yeso
    f.G(0,76,W-1,YM-1,YES,.12,.10,.20,.02); [f.mul(random.randint(0,W-1),random.randint(80,YM-1),random.choice((.95,1.03))) for _ in range(3000)]
    # cielo en boveda con pintura
    for y in range(78):
        for x in range(W):
            v=y/77; u=(x-cx)/(1+.35*(1-v)); g=u/104; p=abs(g-round(g)); cl=1-abs(v-.45)*1.1
            t=.12+.40*(1-cl)+(.36 if p<.018 else .16 if p<.034 else 0)+r(.025); f.px(x,y,ramp(RS,t))
    for n in range(-4,5):
        X=round(cx+(n+.0)*0+((n+.5)*104)*(1+.35*.55)); 
        if not -30<X<W+30: continue
        fino=['fff2dc','f0c890','c08a70','7a4a58'] if n%2 else ['d8ecff','90b8e0','5a78b0','3a4470']
        mancha(f,X,35,37,21,lambda a:1,ORO,a=.30,k=.3); mancha(f,X,35,33,18,lambda a:1,fino,a=.25,k=.5)
        for q in range(5): mancha(f,X-20+q*10,40+4*math.sin(q*1.7+n),7,4.6,lambda a:.85+.15*math.sin(a*5),['ffffff','f0e0e8','d0b0c4'],a=.1,k=.5)    # nubes pintadas
        for s in (-1,1): mancha(f,X+s*8,30,2.6,3.4,lambda a:1,['ffe4c8','e8b088'],a=.2); mancha(f,X+s*9,37,2.4,4,lambda a:.9+.1*math.cos(a*3),['ffc0cc','d87890'],a=.2); [linea(f,X+s*10,34+j,X+s*(18-j),27+j*3,('ffffff','f4dce4','e8c8d4')[j],1) for j in range(3)]
        for s in (-1,1): rosca(f,X+s*45,18,8,RS[4],s); rosca(f,X+s*45,17,8,YES[0],s); rosca(f,X+s*45,54,8,RS[4],-s); rosca(f,X+s*45,53,8,YES[0],-s)
    # cornisa tallada
    for x in range(W):
        for j,k in enumerate((.02,.20,.05,.34,.48,.70)): f.px(x,76+j,ramp(YES,k))
        for j in range(7): f.px(x,82+j,ramp(BAR,.25+.07*j+(.22 if (x//5)%2 and j in(2,3,4) else 0)+r(.03)))
        [f.px(x,89+j,YES[1+j]) for j in range(3)]; [f.mul(x,92+j,.72+.04*j) for j in range(7)]
    # zocalo de madera
    for y in range(YM-32,YM):
        for x in range(W): u=x%26; b=y-YM+32; f.px(x,y,ramp(BAR,.42+r(.04)+.04*math.sin(y/2+x//26)+(.32 if u==0 else .22 if u in(5,21) and 5<b<26 or b in(5,26) and 5<u<21 else 0)))
    for x in range(W): f.px(x,YM-33,BAR[0]); f.px(x,YM-32,BAR[4]); f.px(x,YM-1,BAR[5])
    for n,X in enumerate((60,156,676,772)): vitral(f,X,112,23,52,n)
    for X in (108,724):                                         # estaciones con marco tallado
        mancha(f,X,142,13,18,lambda a:.93+.09*math.cos(a*8),BAR,a=.35,k=.4); mancha(f,X,142,9,13,lambda a:1,['f8e0b0','c89860','7a4a38','3a2028'],a=.3,k=.6); linea(f,X,134,X,151,BAR[4]); linea(f,X-4,139,X+4,139,BAR[4])
    # abside azul con estrellas
    A=158; yt=88
    for x in range(cx-A-9,cx+A+10):
        for y in range(round(arco(x,cx,A+9.01,yt-0,.62)),YM): t=abs(x-cx)/(A+9); f.px(x,y,ramp(YES,.10+.3*(x-cx+A)/(2*A)+(.25 if (y+x//3)%12==0 else 0)+r(.02)))
    for x in range(cx-A,cx+A+1):
        for y in range(round(arco(x,cx,A+.01,yt+8,.62)),YM):
            u=(x-cx)/A; f.px(x,y,ramp(AZN,.30+.34*abs(u)**1.6-.12*(y-yt)/100+r(.03)))
            if (x*7+y*13)%97==0 and y<YM-30: f.px(x,y,'ffe9a0'); f.px(x+1,y,ORO[2])
    for x in range(cx-A,cx+A+1): y=round(arco(x,cx,A+.01,yt+8,.62)); [f.mul(x,y+j,.6+.06*j) for j in range(7)]; f.px(x,y,ORO[1]); f.px(x,y+1,ORO[3])
    # retablo blanco y dorado con tres nichos
    TUR=['f4fffc','cdeae4','9cc8c0','6a9a94','44706c','2a4a48']
    def cuerpo(X,w,y0):
        for x in range(X-w,X+w+1):
            for y in range(round(arco(x,X,w+.01,y0,.8)),YM-4): u=(x-X)/w; f.px(x,y,ramp(TUR,.14+.30*(u+1)/2+(.18 if abs(u)>.86 else 0)+r(.02)))
            y=round(arco(x,X,w+.01,y0,.8)); [f.px(x,y+j,ORO[j]) for j in range(4)]
        for x in range(X-round(w*.62),X+round(w*.62)+1):
            for y in range(round(arco(x,X,w*.62+.01,y0+w*.5)),YM-20): f.px(x,y,ramp(AZN,.45+.35*abs((x-X)/w)+.2*(YM-y)/90+r(.03)))
            f.px(x,round(arco(x,X,w*.62+.01,y0+w*.5)),ORO[1])
        for s in (-1,1):                                         # columnitas salomonicas
            for y in range(y0+round(w*.9),YM-14): e=1.2*math.sin(y/2.4); [f.px(round(X+s*w*.8+q+e),y,ramp(ORO,.1+.2*(q+2)+(.1 if y%5==0 else 0))) for q in range(-2,3)]
            rosca(f,X+s*round(w*.8),y0+round(w*.75),5,ORO[1],s)
        f.R(X-w-2,YM-20,X+w+2,YM-18,ORO[1]); f.R(X-w-2,YM-17,X+w+2,YM-17,ORO[4])
    cuerpo(cx-88,33,128); cuerpo(cx+88,33,128); cuerpo(cx,50,104)
    imagen(f,cx,YM-22,78,AZU,BLA); imagen(f,cx-88,YM-22,50,NOG,CRE,False); imagen(f,cx+88,YM-22,50,P('lila'),P('rosa'),False)
    rosca(f,cx-12,107,9,ORO[1],-1); rosca(f,cx+12,107,9,ORO[1],1); linea(f,cx,98,cx,108,ORO[0],2); linea(f,cx-4,101,cx+5,101,ORO[0],2)
    for X in (cx-146,cx-138,cx-130,cx+130,cx+138,cx+146,cx-46,cx+46): f.R(X-1,YM-32,X+1,YM-20,'fffaf0'); f.R(X-2,YM-20,X+2,YM-18,ORO[2]); llama(f,X,YM-33)
    # presbiterio: gradas curvas de madera
    for n,(rx,ry) in enumerate(((308,104),(290,92),(272,80))):
        for x in range(cx-rx,cx+rx+1):
            yb=YM+round(ry*math.sqrt(max(0,1-((x-cx)/rx)**2)))
            for y in range(YM,yb): 
                if n==2 or y>yb-13: q=(x+(y//9%2)*20)%40; f.px(x,y,ramp(BAR,.22+.05*n+.10*(y-YM)/ry+(.22 if q==0 or y%9==0 else 0)+r(.03)) if n<2 else ramp(['f0c090','d89a60','b87840','8c5428','5c3214'],.18+.14*(y-YM)/ry+(.24 if q==0 or y%9==0 else 0)+r(.03)))
            for j in range(5): f.px(x,yb+j,ramp(BAR,.55+.09*j))
            f.px(x,yb,BAR[0]); [f.mul(x,yb+5+j,.70+.07*j) for j in range(4)]
    # alfombra roja del altar
    for y in range(YM+2,YM+84):
        w=54+(y-YM)*.10; [f.px(x,y,ramp(ROJ[1:],.20+.2*abs(x-cx)/w+(.0 if w-abs(x-cx)>5 else -.0)+(.10 if (x+y)%4==0 else 0)+r(.05)) if w-abs(x-cx)>4 or w-abs(x-cx)<2 else ORO[1]) for x in range(round(cx-w),round(cx+w)+1)]
    oscuro(f,0,W-1,YM,9,.6)
    # luz de vitrales sobre el piso
    for n,X in enumerate((60,156,676,772)):
        C=((120,170,255),(255,120,110),(255,214,110),(130,220,140)); s=1 if X<cx else -1
        for y in range(YM+40,YM+240):
            for x in range(-24,25):
                d=(y-YM-40)/200; px=X+x+round(s*(y-YM-40)*.42); 
                if 9<px<W-9 and abs(x)<20 and f.P[px,y][3]: f.px(px,y,mez(f.P[px,y],C[(x//10+int(d*6)+n)%4],.20*math.sin(d*math.pi)*(1-abs(x)/20)**.4))
    for X in (212,620): lampara_brazos(f,X,112)
    for y in range(YM+110,H-16):                                 # la luz de la puerta entra por el pasillo
        for x in range(cx-90,cx+91):
            d=1-abs(x-cx)/(34+(H-y)*.10); d>0 and f.mul(x,y,(1+.20*d*(y-YM)/(H-YM),1+.16*d*(y-YM)/(H-YM),1+.05*d))
    bordes(f,YES,0,16,BAR[3]); portal(f,cx,BAR); felpudo(f,cx,'PASE EN PAZ',ROJ,H-46)
    for y in range(92): [f.px(i,y,f.P[8+i,y][:3]+(255,)) for i in range(8)]; [f.px(W-8+i,y,f.P[W-16+i,y][:3]+(255,)) for i in range(8)]
    S.fondo(f)
    def columna():                                               # columna de madera barnizada con capitel de yeso
        g=Fa(44,196,5); by=190; x0=22; suelo(g,8,36,by-1,6,140)
        for y in range(28,by-14):
            w=9.2-.6*(1-(y-28)/150)
            for q in range(-10,11):
                if abs(q)<=w: u=q/w; t=.34+.34*u-.30*math.exp(-((u+.45)/.16)**2)+.22*(u>.8)+.06*math.sin(y/7+q*.9+2*math.sin(y/23))+r(.03); g.px(x0+q,y,ramp(BAR,t))
        for y in range(by-14,by): w=(12,12,10.5,10,10.4,11,13,13.5,14,14,14,14,14,14)[y-by+14]; [g.px(x0+q,y,ramp(NOG,.35+.4*q/w+(.2 if y in(by-12,by-8) else 0)+r(.03))) for q in range(-14,15) if abs(q)<=w]
        for y in range(4,30):                                    # capitel de hojas
            t=(y-4)/26; w=16-7.5*t**.7 if y>8 else 17; [g.px(x0+q,y,ramp(YES,.12+.30*q/w+.18*t+(.30 if abs(math.sin(q*.75+(y//9)*1.6))<.22 and y>9 else 0)+(.25 if y in(8,18,27) else 0)+r(.03))) for q in range(-18,19) if abs(q)<=w]
        for s in (-1,1): mancha(g,x0+s*13,12,4,4,lambda a:1,YES,a=.2,k=.4); rosca(g,x0+s*13,12,3.6,YES[4],s,1.5)
        for a,b in ((-6,23),(0,24),(6,23),(-3,15),(4,15)): mancha(g,x0+a,b,2.6,3.8,lambda q:.9+.12*math.cos(q*3),YES,a=.2,k=.5)
        return g,by,(9,35,14)
    def banca(n):                                                # banca vista por atras: respaldo con costados curvos y tablas a la vista
        w=204; g=Fa(w+12,56,20+n); by=50; suelo(g,5,w+6,by-1,4,130)
        for y in range(18,25): [g.px(x,y,ramp(BAN,.10+.06*(y-18)+.05*math.sin(x/6+n)+r(.03))) for x in range(9,w+3)]
        for y in range(9,17): [g.px(x,y,ramp(BAN,.04+.05*(y-9)+.05*math.sin(x/9+y+n)+(.2 if y==16 else 0)+r(.03))) for x in range(7,w+5)]
        for y in range(27,42): [g.px(x,y,ramp(BAN,.34+.03*(y-27)+.06*math.sin(x/7+y*.8+n)+(.26 if y in(27,34,41) else 0)+r(.04))) for x in range(9,w+3)]
        for x in range(10,w+2,4): g.px(x,10,BAN[0])
        for X,s in ((6,1),(w+5,-1),((w+12)//2,1)):               # costados torneados
            for y in range(5,by):
                t=(y-5)/(by-5); k=X+s*round(2.4*math.sin(t*5.2)); an=3+round(1.6*math.sin(t*3.1+.4)); [g.px(k+q,y,ramp(BAN,.14+.10*(q+an)+.10*t+r(.03))) for q in range(-an,an+1)]
            mancha(g,X,7,5,5,lambda a:1,BAN,a=.12,k=.5)
        for q in range(3):                                       # misal o cojin olvidado
            if (n+q)%3==0: x=26+q*66; g.R(x,15,x+9,19,('8e1624','164868','2c6a30')[q]); g.R(x,15,x+9,15,ORO[1]); g.R(x+4,16,x+4,18,ORO[1])
        return g,by,(6,w+5,20)
    def altar():
        g=Fa(118,62,9); by=56; suelo(g,6,110,by-1,5,120)
        for y in range(16,by):
            for x in range(8,110): pl=.13*math.sin(x/3.4+.6*math.sin(y/9)); e=by-y; lim=by-2-round(2.2*abs(math.sin(x/5.2))); 
            for x in range(8,110):
                if y<=by-2-round(2.2*abs(math.sin(x/5.2))): g.px(x,y,ramp(YES,.12+.13*math.sin(x/3.4+.6*math.sin(y/9))+.14*(y-16)/40+.08*(x-8)/100+r(.02)))
        for x in range(5,113): [g.px(x,12+j,ramp(YES,.02+.06*j)) for j in range(5)]; g.px(x,17,YES[4]); y=by-9-round(1.5*math.sin(x/4)); g.px(x if 8<=x<110 else 50,y,ORO[1]); g.px(x if 8<=x<110 else 50,y+1,ORO[3])
        for s in (-1,1): rosca(g,59+s*30,32,8,ORO[2],s)
        mancha(g,59,33,8,9,lambda a:1-.12*abs(math.sin(a*4)),ORO,a=.15,k=.45); linea(g,59,28,59,38,'fffaf0',2); linea(g,56,32,63,32,'fffaf0',2)
        for x in (16,24,95,103): g.R(x-1,3,x+1,12,'fffaf0'); g.R(x-2,12,x+2,13,ORO[2]); llama(g,x,3)
        for a,b,k in ((36,10,'rosa'),(41,7,'blanco'),(46,10,'rojo'),(38,6,'oro'),(44,5,'rosa')): mancha(g,a,b,3.2,2.8,lambda q:.85+.18*math.sin(q*5),P(k),a=.1,k=.5)
        for x in range(64,82): [g.px(x,y,ramp(CRE,.05+.5*abs((x-73)/9)*(1 if y<11 else 1.4))) for y in range(7+abs(x-73)//5,12)]
        g.R(73,7,73,11,CRE[4]); return g,by,(8,110,22)
    def pila():                                                  # pila bautismal de marmol
        g=Fa(48,58,6); by=52; suelo(g,10,38,by-1,4,120)
        for y in range(20,by): t=(y-20)/(by-20); w=(17*(1-t*2.6)+4 if t<.32 else 5+.8*math.sin(t*14) if t<.82 else 5+(t-.82)*44); [g.px(24+q,y,ramp(YES,.20+.36*q/w+.10*math.sin(q*.9+y/5)*(t<.32)+(.2 if t>.8 and y%4==0 else 0)+r(.03))) for q in range(-18,19) if abs(q)<=w]
        disco(g,24,19,19,7,lambda X,Y,d: ramp(YES,.08+.3*(X-5)/38)); disco(g,24,19,15,4.6,lambda X,Y,d: ramp(['e4fbff','9adcec','5aaecc','2f7ea6'],.25+.35*d+.2*math.sin(X/2.4+Y)))
        return g,by,(12,36,12)
    def velas():                                                 # mesa de velas encendidas
        g=Fa(66,50,7); by=44; suelo(g,6,58,by-1,4,110); [linea(g,a,22,b,by-1,NEG[1],2) for a,b in ((9,7),(55,57))]; linea(g,8,34,57,34,NEG[2])
        for y in range(15,24): [g.px(x,y,ramp(NEG,.10+.07*(y-15)+r(.05))) for x in range(5,61)]
        for j in range(2):
            for i in range(8): X=10+i*6+j*3; y=15+j*5; h=(6,3,5,7,4,6,2,5)[(i+j*3)%8]; g.R(X-1,y-h,X,y,P(('rojo','blanco','oro','azul')[(i*3+j)%4])[0 if i%2 else 1]); llama(g,X,y-h-1) if (i+j)%4 else None
        return g,by,(6,59,10)
    def cordon():                                                # cordon rojo entre postes dorados
        g=Fa(84,44,8); by=39
        for X in (6,76): suelo(g,X-4,X+5,by-1,3,110); mancha(g,X+.5,by-3,6,3,lambda a:1,ORO,a=.3,k=.5); [g.px(X+q,y,ramp(ORO,.05+.24*q)) for y in range(10,by-4) for q in range(3)]; mancha(g,X+1,7,3.4,3.4,lambda a:1,ORO,a=.1,k=.5)
        for x in range(8,77): y=13+round(11*math.sin((x-8)/68*math.pi)); [g.px(x,y+j,ramp(ROJ,.15+.2*j+(.25 if (x+j)%4==0 else 0))) for j in range(4)]
        return g,by,(4,80,6)
    def atril():
        g=Fa(40,66,9); by=60; suelo(g,8,30,by-1,4,110)
        for y in range(24,by-3): w=3.4+1.3*math.sin(y/4.); [g.px(round(19+q),y,ramp(BAR,.35+.12*q+r(.03))) for q in range(-5,6) if abs(q)<=w]
        mancha(g,19,by-4,12,4,lambda a:1,BAR,a=.35,k=.4)
        for y in range(8,25): [g.px(x,y,ramp(BAR,.12+.03*(y-8)+.05*math.sin(x/3)+r(.03))) for x in range(5+(25-y)//6,35-(25-y)//6)]
        for x in range(9,31): [g.px(x,y,ramp(CRE,.05+.4*(abs(x-19.5)<1.5)+(.4 if y%3==0 and x%9 not in(0,1) and y>12 else 0))) for y in range(10,21)]
        return g,by,(9,30,10)
    S.pieza('columna',columna()); [S.pieza(f'banca{n}',banca(n)) for n in range(3)]; S.pieza('altar',altar()); S.pieza('pila',pila()); S.pieza('velas',velas()); S.pieza('cordon',cordon()); S.pieza('atril',atril()); S.pieza('flor',maceta(BLA,P('rosa'),1.0,4,ORO[1]))
    def confesionario():                                         # confesionario de madera con techo curvo y cortinas moradas
        g=Fa(104,122,11); by=116; suelo(g,6,97,by-1,6,135)
        for x in range(6,98):
            top=16-round(9*math.sin((x-6)/91*math.pi)**.7)
            for y in range(top,by): g.px(x,y,ramp(BAR,.30+.25*(x-6)/92+.05*math.sin(y/3+x//8*2)+(.18 if x%8==0 else 0)+r(.03)))
            [g.px(x,top+j,ramp(BAR,.02+.12*j)) for j in range(5)]; [g.px(x,26+j,ramp(BAR,(.05,.15,.5,.75)[j])) for j in range(4)]; [g.px(x,by-7+j,ramp(BAN,.2+.1*j)) for j in range(7)]
        for X,w in ((22,11),(52,14),(82,11)):
            for x in range(X-w,X+w+1):
                y0=round(arco(x,X,w+.01,36))
                for y in range(y0-3,by-8): g.px(x,y,BAN[4] if y<y0+3 else ramp(P('lila'),.42+.30*math.sin((x-X)*1.05+.5*math.sin(y/11))+.10*(y-36)/70+r(.03)) if y>y0+9 or X!=52 else BAN[5])
                g.px(x,y0-3,BAR[0])
            linea(g,X-w-1,44,X-w-1,by-8,BAR[0]); linea(g,X+w+1,44,X+w+1,by-8,BAR[4])
        linea(g,52,8,52,20,ORO[0],2); linea(g,49,12,55,12,ORO[0],2); [rosca(g,52+q*24,20,5,BAR[0],q or 1) for q in (-1,1)]
        return g,by,(6,97,26)
    S.pieza('confesionario',confesionario())
    S.pon('altar',cx-59,YM+54); S.pon('atril',cx+104,YM+62)
    for X in (cx-222,cx+182): S.pon('flor',X,YM+36)
    for X in (cx-214,cx+130): S.pon('cordon',X,YM+116)
    S.pon('pila',W-84,YM+96); S.pon('velas',22,YM+70); S.pon('velas',22,YM+110)
    for y in (380,530,680,830): [S.pon('columna',X-22,y) for X in (134,W-134)]
    S.pon('confesionario',12,620); S.pon('confesionario',W-116,620)
    for y in (470,780): S.pon('flor',20,y); S.pon('flor',W-60,y)
    n=0
    for k in range(8):
        for X in (cx-252,cx+36): S.pon(f'banca{n%3}',X,400+k*58); n+=1
    S.gente('parroco',cx+84,YM+76); S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,cx-28,H); S.muro(cx+28,H-18,W,H); S.ent=(cx,H-34); S.sal=(cx-26,H-14,cx+26,H)
    S.punto('altar',cx+84,YM+92,'Buenos días, hijo. Acá se viene a pedir, a dar gracias y a capear el calor.','Hablar',40); S.punto('velas',54,YM+122,'Cada vela es un favor pedido. Hay varias que dicen: que llueva.','Mirar',34); S.punto('confesionario',64,640,'Hay fila para confesarse, pero nadie quiere pasar primero.','Mirar',34); S.punto('cielo',cx,430,'El cielo está pintado entero a mano. Cuesta no quedarse mirando.','Mirar',30)
    S.guarda(Q+'03_iglesia.png')
if __name__=='__main__': iglesia()
