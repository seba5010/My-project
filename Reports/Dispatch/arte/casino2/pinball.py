# Maquina SUPER PICHANGA (pinball chilena de bolita). Se dibuja en pixeles de 640x360 y el juego la muestra a x3.
import sys; sys.path[:0]=['Reports/Dispatch/arte/interiores','Reports/Dispatch/arte/casino2']
from plantas import *
from casino_salon import *
from casino_salon import brillo
import geometria as g; from geometria import PIN,S
from PIL import ImageDraw,ImageFont
OROS=['fffbd8','ffe27a','f2b636','bc7a1a','7c4710','3c2008']; PAN=['ffe6b0','f2bc6c','d48a3a','a05c20','63340e']; ACE=['ffffff','e6eef4','b4c2ce','72828f','38434e','151b22']; NOC=['3a4c9c','24327a','161f56','0c1238','060922']
FON=[('d83a44','8e1626'),('e88a2c','a04c10'),('2c8a4c','12502a'),('8a4cb8','4c2070'),('3c4c5c','1a242e'),('2c78c8','123c78'),('e05a9a','8c2458'),('3a2a22','1a100c')]
NOM=['LOS COMPLETOS','REAL EMPANADA','DEPORTIVO CHOCLO','UNION PALTA','SOPAIPILLA FC','CAZUELA UNITED','ATLETICO MOTE','MARRAQUETA CENTRAL']
def icono(f,t):                                                 # comida grande en lienzo de 96, se achica despues
    m=lambda x,y,a,b,fn,ks,l=.24,k=.42: mancha(f,x,y,a,b,fn,ks,a=l,k=k)
    if t==0:
        m(48,56,35,18,lambda a:1+.03*math.sin(a*4),PAN); m(48,44,38,10,lambda a:1,['ffb090','e85a3c','b02c1c','6c120c']); m(48,64,34,12,lambda a:1,PAN,.3)
        for i in range(120): x=14+i*.57; y=42+5*math.sin(i*.21); m(x,y,3.2,2.8,lambda a:1,['d8f08a','94c23c','5c8a1e'],.2) if i%2==0 else None
        for i in range(120): x=14+i*.57; y=50+4*math.sin(i*.26+1); m(x,y,2.4,2.2,lambda a:1,['ffffff','fff4d8','d8c8a0'],.1) if i%2==0 else None
    elif t==1:
        m(48,58,36,25,lambda a:1 if math.sin(a)<.12 else .62,PAN); 
        for i in range(13): a=math.pi*(1+i/12); m(48+36*math.cos(a),60+24*math.sin(a),6,5.4,lambda q:1,PAN,.14)
        m(48,64,35,8,lambda a:1,PAN,.36); [m(x,y,2,2,lambda a:1,['7a4010','4a2408'],.4) for x,y in((38,52),(48,46),(58,52))]
    elif t==2:
        for s in(-1,1): hoja(f,48+s*4,84,-math.pi/2+s*.62,58,17,HOJA)
        for y in range(10,80):
            w=17*max(0,1-abs((y-44)/36)**2.6)**.5
            for e in range(-round(w),round(w)+1): f.px(round(48+e),y,ramp(['fffbd0','ffe04a','f0b020','a86810'],max(0,min(.99,.14+.40*(e+w)/(2*w+.1)+(.34 if y%8<2 or (e+(y//8%2)*4)%8==0 else 0)))))
        for s in(-1,1): hoja(f,48+s*13,86,-math.pi/2+s*.22,44,13,HOJA)
    elif t==3:
        fn=lambda q:1-.18*max(0,math.sin(-q))+.08*max(0,math.sin(q)); m(48,48,31,38,fn,['6a9a4a','3e6c2c','244a1e','122a12'],.35); m(47,49,26,32,fn,['ffffd0','e6f08a','b4d050','7aa030'],.12); m(47,58,13,13,lambda a:1,['f0b070','b06a30','6c3a14','3c1c06'],.2)
    elif t==4:
        m(48,50,34,30,lambda a:1+.02*math.sin(a*9),['ffd070','f2a030','cc7418','8a460c'],.22); [m(x,y,3,2.6,lambda a:1,['9a5410','6a3408'],.4) for x,y in((36,40),(58,38),(48,52),(34,60),(62,60),(49,70))]
        for i in range(26): a=i*2.4; d=3.2*i**.5; m(48+d*math.cos(a)*1.3,48+d*math.sin(a),3,2.6,lambda q:1,(['ff9a80','d82c28','8c1010'],['c8f08a','5ca03a','2c6418'],['ffffff','f0f0e0','c0c0a8'])[i%3],.2)
    elif t==5:
        m(48,60,36,26,lambda a:1 if math.sin(a)>-.1 else .5,['e89a6a','b85a30','7c3418','451a0a'],.2); m(48,46,35,12,lambda a:1,['f0a070','a04c28','5c2410'],.2); m(48,45,30,9,lambda a:1,['ffd070','f0a030','c06c14'],.2)
        m(38,42,8,6,lambda a:1,['fff6c0','ffe04a','d89a1c'],.2); m(56,43,9,6,lambda a:1,['fff8dc','f0dc9c','c0a058'],.2); m(48,38,6,5,lambda a:1,['ffb070','e87820','a8480c'],.2); hoja(f,58,40,-.6,12,5,HOJA); [m(48+s*37,54,5,6,lambda a:1,['e89a6a','b85a30','7c3418'],.3) for s in(-1,1)]
    elif t==6:
        for y in range(14,84): w=22-(y-14)*.10; [f.px(round(48+e),y,ramp(['fff0c0','f8b84c','d8801c','8c4808'],max(0,min(.99,(.05 if y<24 else .22)+.40*(e+w)/(2*w)+(.2 if y>58 and (round(e)*3+y*5)%7<3 else 0))))) for e in range(-22,23) if abs(e)<=w]
        [m(48+(i%5-2)*8,74-(i//5)*6,4.4,3.4,lambda a:1,['fffbe8','f0dcae','b8965c'],.14) for i in range(15)]; m(44,42,12,10,lambda a:1+.05*math.sin(a*6),['ffb060','d06a1c','8c3c0c','4c1c04'],.2)
        [f.px(28+j//30,18+j,'ffffff') for j in range(56)]; [f.px(29+j//30,18+j,'ffffff') for j in range(56)]; m(48,14,22,4,lambda a:1,['ffffff','e0eef4','9cb4c0'],.1); tallo(f,58,10,50,70,['f0f4f8','a8b4be'],0,3)
    else:
        m(48,56,35,21,lambda a:1+.03*math.sin(a*2),PAN,.34); [m(48+a*16,48+b*12,17.5,13,lambda q:1,PAN,.18) for a,b in((-1,1),(1,1),(-1,-.2),(1,-.2))]; tallo(f,48,30,48,76,PAN[3:],0,2); tallo(f,18,52,78,52,PAN[3:],3,2)
def especial(f,t):
    m=lambda x,y,a,b,fn,ks,l=.24,k=.42: mancha(f,x,y,a,b,fn,ks,a=l,k=k)
    if t=='acum': [m(x,y,16,10,lambda a:1,OROS,.2) or m(x,y,10,6,lambda a:1,OROS[1:],.3) for x,y in((34,72),(62,72),(48,62),(36,54),(60,54),(48,44))]; m(48,30,20,20,lambda a:.62+.38*abs(math.cos(2.5*(a+math.pi/2)))**.7,['ffffff','fff0a0','ffc62a','d08410'],.1)
    if t=='copa':
        for s in(-1,1): [m(48+s*(24+9*math.sin(q/20*math.pi)),24+q*1.2,3,3,lambda a:1,OROS,.3) for q in range(21)]
        for y in range(14,54): w=24*max(0,1-((y-14)/42)**2.2)**.6+3; [f.px(round(48+e),y,ramp(OROS,max(0,min(.99,.06+.5*(e+w)/(2*w)+(.2 if y<17 else 0))))) for e in range(-28,29) if abs(e)<=w]
        [f.px(48+e,y,ramp(OROS,.2+.05*(e+5))) for y in range(52,68) for e in range(-4,5)]; m(48,72,20,6,lambda a:1,OROS); [f.px(48+e,y,ramp(['a86a3c','6a3a1c','3a1c0a'],.2+.02*(e+22))) for y in range(75,86) for e in range(-22,23)]; m(48,32,9,9,lambda a:.6+.4*abs(math.cos(2.5*(a+math.pi/2))),['ffffff','fff4b0','ffd040'],.1)
    if t=='tira':
        pelota(f,48,48,24)
        for s in(0,math.pi):
            for q in range(60): a=s+q/60*2.2; [f.px(round(48+(36+j)*math.cos(a)),round(48+(36+j)*math.sin(a)),ramp(['c8ffd0','4ce07a','18a048'],.2+.1*j)) for j in range(-3,4)]
            a=s+2.3; [f.px(round(48+(36+j)*math.cos(a+i*.03)),round(48+(36+j)*math.sin(a+i*.03)),'4ce07a') for i in range(9) for j in range(-9+i,10-i)]
    if t=='palo':
        for a,b,c0,d in((16,24,22,80),(74,24,80,80),(16,20,80,27)): [f.px(x,y,ramp(ACE,.05+.05*(x-a if c0-a<10 else y-b)*1.2)) for x in range(a,c0+1) for y in range(b,d+1)]
        for q in range(9): tallo(f,22+q*6,28,24+q*6,78,['c8d4de','90a0ae'],0,1); q<8 and tallo(f,23,32+q*6,74,32+q*6,['c8d4de','90a0ae'],0,1)
        pelota(f,66,30,13); [tallo(f,round(66+16*math.cos(a)),round(30+16*math.sin(a)),round(66+24*math.cos(a)),round(30+24*math.sin(a)),['fff0a0','ffc62a'],0,3) for a in(-1.9,-1.1,-.3)]
def pelota(f,cx,cy,R0,oro=0):                                    # pelota de futbol con gajos
    ks=OROS if oro else ['ffffff','f0f4f8','c4ced8','7c8a98']; P5=[(0,0)]+[(math.cos(a)*.86,math.sin(a)*.86) for a in [math.pi*2*i/5-math.pi/2 for i in range(5)]]
    for y in range(int(cy-R0),int(cy+R0)+1):
        for x in range(int(cx-R0),int(cx+R0)+1):
            u,v=(x-cx)/R0,(y-cy)/R0; d=math.hypot(u,v)
            if d<=1:
                q=min(math.hypot((u-a)*(1.0 if i==0 else 1.25),(v-b)*(1.0 if i==0 else 1.25)) for i,(a,b) in enumerate(P5)); t=.18-.32*(u*-.5+v*-.6)*-1*-1+.26*d**3; f.px(x,y,ramp(ks,max(0,min(.99,t-.0*q))) if q>.33 else ramp([OROS[3],OROS[4],OROS[5]] if oro else ['4a5662','222a34','0c1016'],max(0,min(.99,.25+.3*(u+v)))))
def chico(fn,n,fondo=None,apag=0):                              # reduce un dibujo de 96 a n pixeles, con borde nitido
    f=Fa(96,96,5)
    if fondo: mancha(f,48,48,47,47,lambda a:1,['fffdf0','f4e4b8','c89c50','7c5420'],a=.2); mancha(f,48,48,41,41,lambda a:1,list(fondo),a=.25,k=.5)
    if fondo:
        h=Fa(96,96,6); fn(h); q=h.im.resize((72,72),Image.LANCZOS); f.im.alpha_composite(q,(12,12))
    else: fn(f)
    i=f.im.convert('RGBa').resize((n,n),Image.LANCZOS).convert('RGBA'); p=i.load()
    for y in range(n):
        for x in range(n): a=p[x,y]; e=.42 if apag else 1; z=(a[0]+a[1]+a[2])/3; p[x,y]=tuple(int((v*(1-.45*apag)+z*.45*apag)*e) for v in a[:3])+(255 if a[3]>120 else 0,)
    return i
def pon(f,i,cx,cy): p=i.load(); [f.px(cx-i.width//2+x,cy-i.height//2+y,p[x,y][:3]+(255,)) for x in range(i.width) for y in range(i.height) if p[x,y][3]>0]
def tubo(f,pts,r0=4,ks=OROS):                                   # marco de tubo dorado
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        n=int(math.hypot(x1-x0,y1-y0)); nx,ny=-(y1-y0)/max(1,n),(x1-x0)/max(1,n)
        for i in range(n+1):
            for j2 in range(-r0*2,r0*2+1): j=j2/2; X,Y=round(x0+(x1-x0)*i/n+nx*j),round(y0+(y1-y0)*i/n+ny*j); l=(nx*-.5+ny*-.7)*(1 if j<0 else -1)*abs(j)/r0; 0<=X<f.W and 0<=Y<f.H and f.px(X,Y,ramp(ks,max(0,min(.99,.30-.34*l+.42*(abs(j)/r0)**3+.05*math.sin(i*.12)))))
def visor(f,x,y,w,h):
    f.G(x-3,y-3,x+w+2,y+h+2,OROS,.12,.35,.25); f.R(x-1,y-1,x+w,y+h,'2a0608')
    for Y in range(y,y+h): [f.px(X,Y,ramp(['3a0a10','22060a','120306'],.2+.5*(Y-y)/h+(.2 if Y%2 else 0))) for X in range(x,x+w)]
def fuente(f,t,cx,y,tam,ks,som='2a0a28',b=1):                    # letra gruesa con borde y degradado, dibujada a 4x
    F=ImageFont.truetype('C:/Windows/Fonts/ariblk.ttf',tam*4); L=F.getbbox(t); w,h=(L[2]-L[0])//4+8,(L[3]-L[1])//4+8; m=Image.new('L',(w*4,h*4),0); ImageDraw.Draw(m).text((16-L[0],16-L[1]),t,font=F,fill=255); m=m.resize((w,h),Image.LANCZOS).load(); on={(x,y0) for x in range(w) for y0 in range(h) if m[x,y0]>110}; X0=cx-w//2
    for x,y0 in on:
        for a in range(-b,b+1):
            for q in range(-b,b+2): (x+a,y0+q) not in on and f.px(X0+x+a,y+y0+q-4,som)
    for x,y0 in on: up=(x,y0-1) not in on; f.px(X0+x,y+y0-4,ks[0] if up else ramp(ks,.10+.85*(y0-4)/(h-8)))
    return w
def tablero():
    f=Fa(300,300,77); W=H=300
    for y in range(H):                                          # cielo del atardecer sobre el estadio
        for x in range(W):
            t=y/170; n=math.sin(x*.031+2*math.sin(y*.05))+.7*math.sin(x*.07-y*.11+1.3)+.4*math.sin(x*.15+y*.21); f.px(x,y,ramp(['1c3c9c','2c64c8','5a9ae0','a8c8ea','f0c8c0','f08a94','8c4a86'],min(.99,.04+t*.55)))
            if n>.72 and y<150: f.px(x,y,mez(f.P[x,y],c('ffffff'),min(.85,(n-.72)*.9)*(1-.3*(y%7<2))))
    for x in range(W):                                          # cerros y graderias con gente
        h=round(118+7*math.sin(x*.035)+5*math.sin(x*.083+1)+2*math.sin(x*.3)); [f.px(x,y,ramp(['a06aa0','744a84','4a2c5e'],.1+.02*(y-h)+(.18 if (x+y*2)%13<4 else 0)+r(.05))) for y in range(h,170)]
    for y in range(150,H):
        for x in range(W):
            b=150+14*((x-150)/150)**2
            if y>b: q=(y-b)/9; k=r(1); f.px(x,y,ramp(['f0d0b0','c8785c','8a3c5c','3c2450','1c1236'],max(0,min(.99,.30+.45*(y-b)/140+.16*math.sin((x+int(q)*3)*1.1)+.25*r(1)-(.25 if int(q)%5==0 and (y-b)%9<2 else 0)))))
    for s in(-1,1):                                             # torres de luz
        x=150+s*126; [tallo(f,x+a,70,x+a*2,160,['c8d0dc','5c6880'],0,1) for a in(-3,3)]; [tallo(f,x-4+(q%2)*8,74+q*9,x+4-(q%2)*8,83+q*9,['8c98ac','5c6880'],0,1) for q in range(9)]
        f.G(x-13,56,x+13,70,ACE[2:],.2,.3,.3); [foco(f,x-9+a*6,60+b*6,'fff4b8') for a in range(4) for b in range(2)]; brillo(f,x,63,44,40,'fff0c0',.40)
    fuente(f,'SUPER',88,14,19,['fff6b0','ffd23c','f0801c','c0201c'],'4a0618',2); fuente(f,'PICHANGA',197,14,19,['fff6b0','ffd23c','f0801c','c0201c'],'4a0618',2)
    for x,y,k in((26,28,8),(277,40,7)): pelota(f,x,y,k)
    visor(f,96,44,108,22); fuente(f,'ACUMULADO',150,71,10,['ffffff','ffd0e0','ff5a9a','d01c64'],'5a0830',1)
    for x,y,k in((30,120,14),(16,152,10),(34,250,13),(17,214,8),(270,132,12),(284,164,9),(268,246,15),(286,212,8)): brillo(f,x,y,k*1.8,k*1.8,'ffd860',.35); [f.mul(X,Y,.6) for X in range(x-k+3,min(300,x+k+4)) for Y in range(y-k+3,min(300,y+k+5)) if math.hypot(X-x-3,Y-y-4)<k]; pelota(f,x,y,k,1)
    cx,cy=150,182                                               # anillo
    for y in range(80,285):
        for x in range(46,255):
            d=math.hypot(x-cx,y-cy)
            if d>101: d<106 and f.mul(x,y,.62); continue
            an=(math.degrees(math.atan2(x-cx,cy-y))+9)%360; i=int(an//18); e=min(an%18,18-an%18)*math.pi/180*d
            if d>97: k=ramp(['c8f4ff','5cc0f0','1c78c0','0c3c78'],.15+.5*((x-cx)+(y-cy)+100)/300+.12*abs(d-99))
            elif d>67: 
                esp=i in(18,19,0,1); k=ramp(['fff0a8','f0c040','b87814'] if esp else (['ffffff','eef0f4','c8ced8'] if i%2 else ['4a505c','2a2e38','14161c']),max(0,min(.99,.12+.5*(d-67)/30*.6+.2*((x-cx)*.5+(y-cy)*.6)/100+r(.02))))
                if e<1.0: k=c(OROS[3])
                if d<68.5 or d>95.8: k=c(OROS[2])
            elif d>63: k=ramp(OROS,.2+.4*((x-cx)+(y-cy)+90)/180+.1*abs(d-65))
            else:                                               # cancha al centro
                fr=int((y-cy+70)//10)%2; k=ramp(['8ce070','4cae48','2c7c34','164c22'],.26+.12*fr+.22*d/63+r(.04))
                if abs(d-22)<.8 or abs(x-cx)<.8: k=mez(k,c('ffffff'),.45)
            f.px(x,y,k)
    for i in range(20):
        a=math.radians(18*i); X,Y=round(cx+82*math.sin(a)),round(cy-82*math.cos(a))
        fn={0:lambda h:especial(h,'acum'),1:lambda h:especial(h,'palo'),18:lambda h:especial(h,'tira'),19:lambda h:especial(h,'copa')}.get(i)
        pon(f,chico(fn,22) if fn else chico(lambda h,t=(i-2)%8:icono(h,t),21,FON[(i-2)%8]),X,Y)
    for t in range(8):                                          # luces de credito apagadas sobre su placa
        x0,y0=(97 if t<4 else 163),146+t%4*16; f.G(x0-9,y0-7,x0+47,y0+7,OROS[1:],.2,.3,.3); [f.px(x,y,ramp(NOC,.25+.4*(y-y0+6)/12)) for x in range(x0-8,x0+47) for y in range(y0-6,y0+7)]
        ch=chico(lambda h,t=t:icono(h,t),11,FON[t],1); [pon(f,ch,x0+q*13,y0) for q in range(4)]
    for t,x in(('APUESTA',90),('PREMIO',132),('CREDITO',174)): visor(f,x,211,36,12); f.txt(t,x+18-f.ancho(t,L3)//2,204,'ffffff','0c2812',L3)
    f.txt('EL AZAR ES PAREJO',150-f.ancho('EL AZAR ES PAREJO',L3)//2,132,'fff0a0','0c2812',L3)
    tubo(f,[(4,299),(4,4),(295,4),(295,299)],4); tubo(f,[(0,296),(299,296)],3); [f.mul(x,8+j,.6+.08*j) for x in range(9,291) for j in range(5)]
    f.im.save(S+'pinball_tablero.png'); return f
def mesa():
    W,H=270,300; f=Fa(W,H,88); C=lambda x,y: (y>=90 and 14<=x<=256) or ((x-135)/121)**2+((y-90)/76)**2<=1
    for y in range(H):
        for x in range(W):
            if not C(x,y) or y>286: f.px(x,y,ramp(['5a2c1c','3c1a10','240e08'],.2+.5*math.sin(y*.06+x*.012)**2+.12*math.sin(x*.7+3*math.sin(y*.05))+r(.05))); continue
            fr=int((y-14)//24)%2; d=math.hypot((x-124)/120,(y-150)/150); k=ramp(['7ad86c','3ea84c','23783a','124c2a','0a2e20'],.22+.10*fr+.34*d+.03*math.sin(x*.9+y*1.7)+r(.05)); f.px(x,y,k)
    L=lambda x,y,a=.62: 14<x<233 and f.P[x,y] and f.px(x,y,mez(f.P[x,y],c('ffffff'),a))
    for x in range(16,233): L(x,150); L(x,151,.3)               # lineas de la cancha
    for a in range(0,3600): t=math.radians(a/10); L(round(124+44*math.cos(t)),round(150+38*math.sin(t)))
    for x0,x1,y0,y1 in((74,174,30,72),(98,150,30,48)):
        for x in range(x0,x1+1): L(x,y1)
        for y in range(y0,y1+1): L(x0,y); L(x1,y)
    [L(round(124+22*math.cos(math.radians(a/4))),round(72+14*math.sin(math.radians(a/4)))) for a in range(0,720)]
    for x0,x1 in((74,174),): [L(x,226) for x in range(x0,x1+1)]; [[L(x,y) for y in range(226,262)] for x in(x0,x1)]
    # arco con malla arriba
    for x in range(98,151): [f.px(x,y,mez(f.P[x,y],c('ffffff'),.34 if (x+y)%5==0 or (x-y)%5==0 else .06)) for y in range(18,31)]
    # luces de color suaves que caen sobre la mesa
    for x,y,k,rr in((50,60,'ffe070',54),(196,60,'ff80c0',54),(124,126,'80f0ff',62),(50,200,'ff9a50',50),(200,200,'8090ff',50)): brillo(f,x,y,rr,rr,k,.20)
    # carril de salida, de madera
    for y in range(62,287):
        for x in range(236,256):
            if C(x,y): f.px(x,y,ramp(['f0c888','c89050','8c5826'],.2+.35*abs(x-245.5)/10+.08*math.sin(y*.2+x*.9)+r(.04)))
    for q in range(6): [f.px(245+s*j,100+q*28+j,'fff4c0') for j in range(5) for s in(-1,1)]; [f.px(245+s*j,101+q*28+j,'d87a1c') for j in range(5) for s in(-1,1)]
    # faldones con pelotas doradas
    for lado in(0,1):
        X=(lambda x:x) if not lado else (lambda x:248-x)
        for x in range(14,93):
            y0=226+(x-14)*42/78
            for y in range(round(y0),287): f.px(X(x),y,ramp(['4c8cf0','2454c0','122c7c','0a1848'],max(0,min(.99,.10+.62*(y-y0)/60+.10*math.sin((x+y)*.28)+r(.03))))); 
        for x,y,k in((27,262,11),(46,270,9),(62,276,6),(23,280,6)): pelota(f,X(x),y,k,1)
    # hoyos con aro de bronce y numero
    for h in PIN['hoyos']:
        x0,y0=h['x'],h['y']
        for y in range(y0-12,y0+13):
            for x in range(x0-12,x0+13):
                d=math.hypot(x-x0,y-y0); s=((x-x0)+(y-y0))/14
                if d<=7: f.px(x,y,ramp(['2a3a34','0c1412','020404'],max(0,min(.99,.55-.45*s+.1*d/7))))
                elif d<=9.6: f.px(x,y,ramp(OROS,max(0,min(.99,.34+.34*s+.16*abs(d-8.3)))))
                elif d<=11: f.mul(x,y,.72)
        t=str(h['n']); w=f.ancho(t,L3); mancha(f,x0,y0+15,w/2+3.4,4.6,lambda a:1,['ffffff','f4ecd4','c8b88c'],a=.1,k=.2); f.txt(t,x0-w//2,y0+13,'7a1020',None,L3)
    # clavos y rebotes
    for q in PIN['clavos']: x,y=round(q['x']),round(q['y']); [f.mul(x+a,y+b,.6) for a,b in((1,2),(2,2),(2,3),(3,3),(3,4))]; [f.px(x+a,y+b,k) for a,b,k in((0,0,'ffffff'),(-1,0,OROS[1]),(1,0,OROS[2]),(0,-1,OROS[0]),(0,1,OROS[3]),(-1,-1,OROS[1]),(1,1,OROS[4]),(1,-1,OROS[2]),(-1,1,OROS[3]))]
    for q,ks in zip(PIN['rebotes'],(ROJ,AZU,AZU)):
        x,y,k=q['x'],q['y'],q['r']; [f.mul(X,Y,.62) for X in range(x-k-2,x+k+9) for Y in range(y-k,y+k+10) if math.hypot(X-x-4,Y-y-5)<k+2]
        for Y in range(y-k-3,y+k+4):
            for X in range(x-k-3,x+k+4):
                d=math.hypot(X-x,Y-y); s=((X-x)+(Y-y))/(1.6*k)
                if d<=k+2: f.px(X,Y,ramp(ACE,max(0,min(.99,.30+.34*s))) if d>k-1 else ramp(ks,max(0,min(.99,.28+.34*s+(.0 if int((math.atan2(Y-y,X-x)+3.2)*8/6.4)%2 else .16)))))
        mancha(f,x,y,k*.5,k*.5,lambda a:.62+.38*abs(math.cos(2.5*(a+math.pi/2))),['ffffff','fff0a0','ffd040'],a=.1)
    # paredes: riel de acero con goma
    for i,m in enumerate(PIN['muros']):
        p=m['puntos']; tubo(f,p,3 if i else 4,ACE if i else OROS)
        if i>1: tubo(f,[(a+(1 if i==2 else -1)*0,b-3) for a,b in p],2,ROJ)
    for x0,y0,x1,y1 in((234,84,256,74),): tubo(f,[(x0,y0),(x1-2,y1)],1,ORO)
    f.R(94,288,154,299,'0a0606'); f.txt('PICHANGA',124-f.ancho('PICHANGA')//2,290,'ffd23c','5a1008')
    # el dibujo de abajo tapa el centro del desague con sombra
    [f.mul(x,y,.5+.02*(286-y)) for y in range(270,287) for x in range(94,155)]
    tubo(f,[(2,299),(2,2),(267,2),(267,299)],2); f.im.save(S+'pinball_mesa.png'); return f
def chicos():
    b=Fa(11,11,1); mancha(b,5,5,5.4,5.4,lambda a:1,ACE,a=.26,k=.5); b.px(3,3,'ffffff'); b.px(4,2,'ffffff'); b.px(3,2,'ffffff'); b.im.save(S+'pinball_bola.png')
    p=Fa(30,10,1); [p.px(x,y,ramp(ROJ if abs(y-4.5)>w-1.7 or x<1.6 or x>27.4 else ['ffffff','f4ecdc','d4c4a4','a08c68'],max(0,min(.99,.15+.5*(y-4.5+w)/(2*w))))) for x in range(29) for y in range(10) for w in [4.8-1.9*max(0,(x-4))/25] if abs(y-4.5)<=(w if 4<=x<=26 else math.sqrt(max(0,w*w-(4-x if x<4 else (x-26)*1.6)**2)))]; mancha(p,4,4.5,2,2,lambda a:1,ACE,a=.3); p.im.save(S+'pinball_paleta.png')
    s=Fa(12,40,1); mancha(s,6,3,5.6,3,lambda a:1,ACE,a=.2)
    for y in range(6,40): [s.px(x,y,ramp(ACE,max(0,min(.99,.12+.07*x+(.45 if (y*2+x)%8<3 else 0))))) for x in range(2,10)]
    s.im.save(S+'pinball_resorte.png')
    l=Image.new('RGBA',(34,34),(0,0,0,0)); p=l.load()
    for y in range(34):
        for x in range(34): d=math.hypot(x-16.5,y-16.5); a=230*max(0,1-abs(d-12)/3.4) if d>9 else 0; a=max(a,96*max(0,1-d/17)); p[x,y]=(255,int(236-2*d),int(130+4*max(0,12-d)),int(a))
    l.save(S+'pinball_luz.png')
    v=Image.new('RGBA',(270,300),(0,0,0,0)); p=v.load()
    for y in range(6,290):
        for x in range(6,264): q=x+y*.62; a=26 if 60<q<104 else 14 if 116<q<128 else 18 if 300<q<336 else 0; a and p.__setitem__((x,y),(235,246,255,a))
    v.save(S+'pinball_vidrio.png')
    for t in range(8):
        chico(lambda h,t=t:icono(h,t),11,FON[t]).save(S+f'pinball_ficha_{t}.png')
        for hun in(0,1):
            b=boton([FON[t][0]]*0+list(('fffdf0',FON[t][0],FON[t][0],FON[t][1],'0a0a10')),hun); pon(b,chico(lambda h,t=t:icono(h,t),21,FON[t]),20,12+2*hun); b.im.save(S+f'pinball_boton_{t}'+('_hundido' if hun else '')+'.png')
    for n,ks in(('rojo',ROJ),('azul',AZU)):
        for hun in(0,1): b=boton(ACE[:5],hun); mancha(b,20,12+2*hun,11.5,9.5,lambda a:1,ks,a=.24,k=.44); mancha(b,16,8+2*hun,3.4,1.8,lambda a:1,['ffffff',ks[0]],a=.2); b.im.save(S+f'pinball_{n}'+('_hundido' if hun else '')+'.png')
def boton(ks,hun):
    b=Fa(40,30,2); h=2 if hun else 0
    for y in range(4,29):
        for x in range(40):
            u,v=(x-19.5)/19.4,(y-17)/11.6; (abs(u)**4+abs(v)**3)<=1 and b.px(x,y,ramp(ks,.93))
    for y in range(h,26):
        for x in range(40):
            u,v=(x-19.5)/19.4,(y-h-11.6)/11.6; q=abs(u)**4+abs(v)**3
            if q<=1: b.px(x,y,ramp(ks,max(0,min(.99,(.10+.36*(v+1)/2+.12*(u+1)/2 if q<.70 else .02+.55*(v+1)/2)+.14*hun))))
    return b
def fondo():
    f=Fa(640,360,9)
    for y in range(360):                                        # sala oscura con alfombra de luces fuera de foco y mueble de la maquina
        for x in range(640): f.px(x,y,ramp(['4a2058','2c1240','180a2a','0a0416'],.25+.5*math.hypot((x-320)/360,(y-150)/230)+.05*math.sin(x*.05)*math.sin(y*.06)+r(.02)))
    random.seed(4)
    for _ in range(54): brillo(f,random.randint(0,639),random.randint(0,140),*[random.randint(6,20)]*2,random.choice(('ffd860','ff70b0','70d8ff','ff9a50','a080ff')),random.uniform(.12,.42))
    for x0,x1,y0,y1 in((4,324,0,309),(320,610,0,309)):          # mueble color vino con canto dorado
        for y in range(y0,y1): [f.px(x,y,ramp(['7a2c3c','541a28','34101a','1a060c'],.18+.4*(x-x0)/(x1-x0)+.10*math.sin(y*.09+2*math.sin(x*.02))+r(.03))) for x in range(x0,x1)]
        tubo(f,[(x0+3,y1),(x0+3,3),(x1-4,3),(x1-4,y1)],3)
    for y in range(306,360):                                    # botonera
        for x in range(640): f.px(x,y,ramp(['60c8ff','2c84e0','1a50a8','0e2c68'],.06+.66*(y-306)/54+.08*math.sin(x*.05+y*.12)+r(.02)) if y<350 else ramp(['b4f070','5cb43c','2c7424'],.1+.08*(y-350)))
    tubo(f,[(0,307),(639,307)],2); tubo(f,[(0,357),(639,357)],2)
    for x in range(8,632): 0<(x*7)%97<3 and f.px(x,310+(x*13)%36,'ffffff')
    f.im.save(S+'pinball_fondo.png')
def muestra():
    A=lambda n:Image.open(S+n+'.png').convert('RGBA'); T=A('pinball_fondo'); T.alpha_composite(A('pinball_tablero'),(14,6)); T.alpha_composite(A('pinball_mesa'),(330,6))
    for t in range(8): T.alpha_composite(A(f'pinball_boton_{t}'+('_hundido' if t==2 else '')),(14+44*t,312))
    for n,x in(('rojo',376),('azul',420),('rojo',464)): T.alpha_composite(A('pinball_'+n),(x,312))
    for t,q in((2,3),(5,2),(0,1)): [T.alpha_composite(A(f'pinball_ficha_{t}'),(14+(97 if t<4 else 163)+k*13-5,6+146+t%4*16-5)) for k in range(q)]
    a=math.radians(18*4); T.alpha_composite(A('pinball_luz'),(14+round(150+82*math.sin(a))-17,6+round(182-82*math.cos(a))-17)); T.alpha_composite(A('pinball_bola'),(330+110,6+80)); T.alpha_composite(A('pinball_resorte'),(330+239,6+248))
    p=A('pinball_paleta'); T.alpha_composite(p.rotate(-24,expand=True,resample=0),(330+88,6+262)); T.alpha_composite(p.transpose(0).rotate(24,expand=True,resample=0),(330+131,6+262)); T.alpha_composite(A('pinball_vidrio'),(330,6)); T.resize((1600,900),0).convert('RGB').save('Reports/QA_Capturas/casino_pichanga.png')
if __name__=='__main__':
    q=sys.argv[1:] or ['tablero','mesa','chicos','fondo','muestra']; [globals()[k]() for k in q]
