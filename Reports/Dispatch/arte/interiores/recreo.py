# Colegio El Recreo (patio de juegos bajo el fronton naranjo, orquesta) y Escuela de Lenguaje El Trabalenguas (sala de parvulos). Dibujados desde cero mirando las fotos.
from liceo_base import *
NJ=['f8b088','e07a48','c05428','943a18','682610','421608']; OCA=['fff0a8','f6d060','dca832','b07e1e','7c5614','50360c']; CAU=['e8a088','c8745c','a45442','7c3a30','5a2822']
MIEL=['ffe0a0','eeb45c','cc8a38','98601e','66400f','402608']; PAS=dict(rosa=['fff0f6','ffc8dc','f498ba','c86a90','8a4060'],menta=['f0fff8','bcf0dc','84d4b8','4ca088','2c6858'],cielo=['f2fbff','c4e8fc','8cc8ee','5698c8','2f6494'],sol=['fffbe0','ffe898','f8cc58','cc9a2c','8a641a'],lila=['f8f0ff','dcc8f8','b496e4','8262b8','543c80'])
def linea2(f,x0,y0,x1,y1,ks,g=3):                              # cano redondo con luz arriba a la izquierda
    n=max(abs(x1-x0),abs(y1-y0),1)
    for i in range(n+1):
        x,y=x0+(x1-x0)*i/n,y0+(y1-y0)*i/n
        for e in range(g):
            if abs(x1-x0)>abs(y1-y0): f.px(round(x),round(y)+e,ramp(ks,.08+.7*e/g+r(.03)))
            else: f.px(round(x)+e,round(y),ramp(ks,.08+.7*e/g+r(.03)))
def recreo():
    W,H,YM=768,528,200; S,f=base('colegio_recreo','Colegio El Recreo',W,H,YM,('liso',HOR,None,48)); CX=W//2
    # caucho blando de la zona de juegos con caminos ondulados y pasto sintetico
    for y in range(YM,H-14):
        for x in range(8,W-8):
            b1=YM+92+16*math.sin(x*.016+.6)+5*math.sin(x*.05); b2=H-92+13*math.sin(x*.018+2.2); g=r(.05)
            if y<b1-3: k=ramp(HOR,.16+.10*(y-YM)/90+.04*math.sin(x*.03+y*.05)+g+(.34 if (x-8)%72==0 or (y-YM)%46==0 else 0))
            elif y<b1+3: k=ramp(OCA,.20+.10*(y-b1+3)+g)
            elif y<b2-3:
                d=math.hypot((x-W*.27)/150,(y-(YM+180))/72)+.05*math.sin(math.atan2(y-YM-180,x-W*.27)*5); d2=math.hypot((x-W*.76)/120,(y-(YM+190))/64)+.06*math.sin(math.atan2(y-YM-190,x-W*.76)*4)
                ks=CELE if d<1 else OCA if d<1.07 else VDE if d2<1 else OCA if d2<1.08 else CAU; k=ramp(ks,.30+.05*math.sin(x*.04+y*.03)+g+(.10 if random.random()<.12 else -.10 if random.random()<.10 else 0))
            elif y<b2+3: k=ramp(OCA,.20+.10*(y-b2+3)+g)
            else: k=ramp(VER,.30+.16*(((x*7+y*13)%9)/9)+.10*math.sin(x*.05+y*.09)+r(.12))
            f.px(x,y,k)
    # pabellon: fronton triangular naranjo con ventanal oscuro, alas ocre de dos pisos
    f.G(8,16,W-9,YM-1,OCA,.14,.10,.22,.05); [f.mul(random.randint(9,W-10),random.randint(18,YM-2),random.choice((.92,1.05))) for _ in range(9000)]
    for y in range(18):
        for x in range(W): f.px(x,y,ramp(NJ,.20+.42*abs((x%9)/9-.4)+.02*y) if y<12 else ramp(NOG,.2+.1*(y-12)))
    oscuro(f,8,W-9,18,12,.6)
    for i,x0 in enumerate((26,118,W-196,W-104)):               # ventanas de sala con dibujos pegados
        x1=x0+76
        for y0,h in ((36,38),(108,46)):
            f.R(x0-4,y0-4,x1+4,y0+h+3,NOG[4]); f.R(x0-3,y0-3,x1+3,y0-3,NOG[1])
            for y in range(y0,y0+h):
                for x in range(x0,x1+1): f.px(x,y,ramp(VDR,.16+.6*(y-y0)/h+(-.22 if (x-y+x0)%47<7 else 0)+r(.02)))
            for q in range(4):
                X=x0+4+q*19; k=list(PAS.values())[(q+i*2+y0)%5]; h2=9+(q*5+i)%5
                if y0>90: f.R(X+1,y0+12+q%2*7,X+13,y0+13+h2+q%2*7,NOG[4]); f.R(X,y0+11+q%2*7,X+12,y0+12+h2+q%2*7,BLA[0]); mancha(f,X+6,y0+17+q%2*7,3.6,3.2,lambda a,s=q:.8+.25*math.sin(a*(3+s%3)),k[1:]+[k[4]],a=.3)
                elif (q+i)%2: cortina(f,X-2,y0,y0+20,k,17)
            for X in (x0+25,x0+51): f.R(X,y0,X+1,y0+h,NOG[2])
            f.R(x0,y0+h//2-3,x1,y0+h//2-2,NOG[2]) if y0<90 else None; f.R(x0-6,y0+h+4,x1+6,y0+h+6,OCA[0]); f.R(x0-6,y0+h+7,x1+6,y0+h+7,OCA[4]); [f.mul(x,y0+h+8+j,.74+.09*j) for x in range(x0-5,x1+7) for j in range(3)]
    f.G(8,YM-22,W-9,YM-1,NJ,.24,.14,.28,.04); f.R(8,YM-23,W-9,YM-23,NJ[0]); f.R(8,90,W-9,93,NJ[2]); f.R(8,89,W-9,89,NJ[0]); f.R(8,94,W-9,94,OCA[4])
    fx0,fx1=CX-168,CX+168                                       # fronton
    for y in range(18,YM):
        for x in range(fx0-12,fx1+13):
            u=abs(x-CX); top=20+u*.40
            if y<top: continue
            if y<top+9: f.px(x,y,ramp(NOG,.10+.09*(y-top)+(.10 if (x//6)%2 else 0)+r(.04))) if u<=180 else None
            elif u<=168: f.px(x,y,ramp(NJ,.20+.10*(x-fx0)/336+.14*(y-20)/(YM-20)+(.16 if y-top<14 else 0)+(.10 if (y%12)==0 else 0)+r(.05)))
    t='COLEGIO EL RECREO'; grande(f,t,CX-f.ancho(t),66,['fff8dc','ffe0a0','f0b04c'],NOG[5])
    gx0,gx1,gy0=CX-112,CX+112,96; f.R(gx0-5,gy0-5,gx1+5,YM-1,NOG[4]); f.R(gx0-5,gy0-5,gx1+5,gy0-5,NOG[1])        # gran ventanal: se ve la sala de musica
    for y in range(gy0,YM):
        for x in range(gx0,gx1+1): v=(y-gy0)/(YM-gy0); f.px(x,y,ramp(['ffeec0','f4cf88','cc9a58','7a5430'],.12+.5*v+.00002*(x-CX)**2+r(.03)) if v<.72 else ramp(MIEL,.35+.25*((x//13)%2)+.4*(v-.72)))
    for q,(x,k) in enumerate(((gx0+22,0),(gx0+58,1),(CX+42,0),(CX+82,2))):  # atriles, violines, contrabajo y piano de cola
        linea(f,x,170,x,196,NEG[1],1); [linea(f,x,195,x+s*7,199,NEG[2]) for s in (-1,1)]; [f.px(x+a,160+b+round(a*.2),BLA[0] if (b%3) else GRI_[3]) for a in range(-8,9) for b in range(10)]
    def cuerda(x,y,e): mancha(f,x,y,6*e,9*e,lambda a:.78+.24*math.cos(a*2+math.pi)-.10*(abs(math.cos(a))>.92),['f0a868','c8703a','94481e','5e2a10','38180a'],a=.28,k=.45); linea(f,round(x),round(y-8*e),round(x),round(y-21*e),NOG[4],2); mancha(f,x,y-22*e,2.4,2.4,lambda a:.8+.2*math.sin(a*3),NOG); [f.px(round(x)+s*round(2*e),round(y+1),NEG[2]) for s in (-1,1)]; f.R(round(x)-1,round(y-15*e),round(x)-1,round(y+4*e),'f0e0c0')
    cuerda(gx0+40,176,1.0); cuerda(gx0+76,176,1.0); cuerda(CX+64,168,1.9)
    for y in range(138,176):                                    # piano de cola con tapa abierta
        for x in range(CX-38,CX+18):
            u=(x-CX+38)/56; tapa=138+20*u**1.7
            if tapa<y<158: f.px(x,y,ramp(NEG,.12+.7*(y-tapa)/20+(-.10 if (x+y)%17<4 else 0)))
            elif 158<=y<172-7*max(0,u-.55): f.px(x,y,ramp(NEG,.45+.04*(y-158)+r(.03)))
    f.R(CX-38,162,CX-12,166,'fffef6'); [f.px(CX-37+q*2,162+j,NEG[3]) for q in range(13) if q%7 not in(2,6) for j in range(3)]; [linea(f,CX+a,172,CX+a,198,NEG[2],2) for a in (-34,8)]
    for x in range(gx0,gx1+1,45): f.R(x-1,gy0,x+1,YM-1,NOG[2]); f.R(x-1,gy0,x-1,YM-1,NOG[0])
    f.R(gx0,gy0+22,gx1,gy0+24,NOG[2]); [f.px(x,y,mez(f.P[x,y],(255,255,255),.22)) for x in range(gx0,gx1) for y in range(gy0,YM) if (x+y)%74<9]; f.R(CX-24,gy0+5,CX+24,gy0+16,TER[3]); f.txt('MUSICA',CX-f.ancho('MUSICA',L3)//2,gy0+8,'fff2d0',None,L3)
    banderas=[]
    for x in range(20,W-20):                                    # guirnalda de banderines
        if fx0-10<x<fx1+10: continue
        y=27+round(5*math.sin((x%185)/185*math.pi)); f.px(x,y,BLA[1])
        if x%15==0: k=list(PAS.values())[x//15%5]; [f.px(x+a,y+b,k[2 if a<0 else 3]) for b in range(9) for a in range(-(5-b*5//8),6-b*5//8)]
    # rayuela en espiral de caracol
    sx,sy=CX-6,YM+48
    for a in range(0,360*2+120,2):
        t=math.radians(a); R0=5+a/840*36
        for e in (0,1): f.px(round(sx+(R0+e)*1.5*math.cos(t)),round(sy+(R0+e)*.74*math.sin(t)),'fffbe8')
    for q in range(12): t=math.radians(200+q*52); R0=5+(200+q*52)/840*36+4.5; mancha(f,sx+R0*1.5*math.cos(t),sy+R0*.74*math.sin(t),4.4,3,lambda a:.9+.1*math.sin(a*4),list(PAS.values())[q%5],a=.35)
    for x0,y0,x1,y1 in ((40,YM+120,300,YM+220),(470,YM+130,720,YM+230)): charco(f,x0,x1,y0,y1,.93)
    cierra(f,YM,OCA,'A JUGAR','naranja',NJ[1],NJ); S.fondo(f)
    def resbalin():                                             # torre con techo, escalera y tobogan en curva
        g=Fa(178,168,5); by=160; suelo(g,8,166,by-3,8,125)
        for x in (18,66): linea2(g,x,46,x,by-1,ROJ,5)
        for y in range(6,46):                                   # techo de lona a dos aguas, combado
            w=(y-5)*.92+2*math.sin(y*.4); [g.px(round(44+e),y,ramp(AZU,.16+.34*(e+w)/(2*w+.1)+(.22 if abs(e)>w-2 else 0)+.06*math.sin(e*.5)+r(.03))) for e in range(-round(w),round(w)+1)]
        for e in range(-37,39): g.px(44+e,46+round(2.4*math.sin(e*.45)),AZU[4]); g.px(44+e,45+round(2.4*math.sin(e*.45)),'ffffff') if e%2 else None
        mancha(g,44,5,4,4,lambda a:1,OCA)
        for y in range(96,106): [g.px(x,y,ramp(OCA,.10+.08*(y-96)+r(.03))) for x in range(16,72)]
        for y in range(72,96,1): [g.px(x,y,ramp(VDE,.25+.014*(y-72)+r(.02))) for x in range(24,50) if (x-24)%9<5]; linea2(g,22,69,50,69,VDE,4)
        for q in range(5): linea2(g,20+0,112+q*10,68,112+q*10,OCA,4)      # peldanos
        for s in range(0,97):                                   # tobogan que dobla y cae
            t=s/96; x=70+t*92; y=94+58*(t**1.35)-9*math.sin(t*math.pi*2)*.6; h=13-2*t
            for e in range(-2,round(h)+1): g.px(round(x),round(y+e),ramp(P('rosa')[:1]+P('rosa')[1:],.05) if e<0 else ramp(['ffb060','f07a28','c4541a','883412'],.10+.5*e/h+(-.12 if 2<e<5 else 0)+r(.03)) if e<h-2 else 'ffd8a8')
        linea2(g,150,136,150,by-2,ROJ,4); return g,by,(14,164,20)
    def columpio():
        g=Fa(150,120,6); by=112; suelo(g,8,142,by-2,7,115)
        for a,b in ((14,6),(22,34),(136,144),(128,116)): linea2(g,a,12,b,by-1,VDE,4)
        linea2(g,12,9,138,9,OCA,5)
        for x,o in ((46,0),(100,-9)):
            for s in (0,20): 
                for j in range(66): g.px(round(x+s+o*(j/66)**1.2),14+j,(ACE[1] if j%3 else ACE[3]))
            Y=80-abs(o)//3; [g.px(round(x+o+q),Y+j+round(2.4*math.sin(q/20*math.pi)),ramp(ROJ if o==0 else AZU,.15+.16*j+.01*q)) for q in range(-2,23) for j in range(5)]; charco(g,x+o-4,x+o+24,by-10,by-2,.8)
        return g,by,(6,144,10)
    def balancin():
        g=Fa(120,56,7); by=50; suelo(g,20,102,by-2,5,115); mancha(g,60,by-8,12,10,lambda a:1-.22*(math.sin(a)<-.3)*abs(math.cos(a)),ROJ,a=.3)
        for s in range(0,101): x=10+s; y=16+s*.19+1.5*math.sin(s/100*math.pi); [g.px(x,round(y+e),ramp(MIEL,.12+.16*e+.1*math.sin(s*.4)+r(.03))) for e in range(5)]
        for x,y,k in ((14,12,AZU),(98,28,VDE)): mancha(g,x+4,y+2,8,3.4,lambda a:1,k,a=.2); linea2(g,x+(14 if x<50 else -8),y-9,x+(14 if x<50 else -8),y+4,ACE,3); linea2(g,x+(10 if x<50 else -12),y-10,x+(20 if x<50 else -2),y-10,k,3)
        return g,by,(22,98,10)
    def caballito(ks,cr,n):                                     # balancin de resorte con forma de caballito
        g=Fa(62,72,n); by=66; suelo(g,14,46,by-2,4,115); mancha(g,30,by-3,14,4,lambda a:1,NEG,a=.3)
        for a in range(0,360*4,5): t=math.radians(a); g.px(round(30+7*math.cos(t)),round(by-6-a/1440*15+2.4*math.sin(t)),ACE[1 if math.cos(t)<.2 else 3])
        mancha(g,28,36,16,9,lambda a:.94+.08*math.cos(a*2)+.03*math.sin(a*3),ks,a=.28)
        for s in range(16): x,y=40+s*.42,33-s*1.2; [g.px(round(x+e),round(y),ramp(ks,.22+.06*(e+6)+r(.03))) for e in range(-6,6)]
        mancha(g,50,16,9,6.4,lambda a:1-.18*(math.cos(a)>.3)*abs(math.sin(a)),ks,a=.28); mancha(g,43,10,2.6,4,lambda a:1,ks,a=.2); g.R(49,13,50,14,NEG[3]); g.px(49,13,'ffffff'); g.px(57,18,NEG[2])
        for s in range(9): mancha(g,42-s*.7,12+s*2.6,3.6,2.8,lambda a:.85+.2*math.sin(a*4+s),cr,a=.3); mancha(g,11-s*.5,33+s*1.5,3.4-s*.15,2.4,lambda a:.9,cr,a=.3) if s<7 else None
        mancha(g,26,29,9,4.6,lambda a:.95,ROJ,a=.25); linea2(g,40,24,46,27,OCA,3); [linea2(g,x,43,x-2+q*3,52,ks,4) for q,x in enumerate((20,34))]; return g,by,(14,46,10)
    def arenero():
        g=Fa(132,74,8); by=66; suelo(g,8,122,by-2,6,115); mancha(g,65,40,58,25,lambda a:.98+.03*math.sin(a*9),MIEL,a=.24,k=.25); mancha(g,65,37,51,20,lambda a:.98+.03*math.sin(a*9),['fff0c0','f4d890','deb868','b88e44'],a=.22,k=.22)
        [g.px(x,y,'c89e54') for x,y in ((random.randint(24,106),random.randint(24,50)) for _ in range(150))]
        for q,(x,h) in enumerate(((60,16),(76,22),(90,14))):    # castillo de arena
            for y in range(h): w=6+y*.12; [g.px(round(x+e),44-h+y,ramp(['ffeeb4','ecca7a','c89a4c','946c2c'],.10+.05*(e+w)+r(.06))) for e in range(-round(w),round(w)+1) if y>2 or (e+20)%4<2]
            g.R(x-1,40,x+1,44,'7a5420')
        linea(g,76,14,76,22,NOG[2]); [g.px(77+a,14+b,ROJ[1]) for b in range(5) for a in range(7-abs(b-2)*2)]
        mancha(g,34,40,7,7,lambda a:1-.1*(math.sin(a)<-.5),ROJ,a=.25); g.R(28,33,40,34,ROJ[0]); [g.px(round(34+7*math.cos(math.radians(a))),round(33-6*math.sin(math.radians(a))),BLA[1]) for a in range(0,180,6)]; linea2(g,46,46,56,51,AZU,3); mancha(g,44,45,4,3,lambda a:.9,AZU,a=.2); return g,by,(12,118,34)
    for n,t in (('resbalin',resbalin()),('columpio',columpio()),('balancin',balancin()),('caballo_azul',caballito(CELE,OCA,3)),('caballo_rosa',caballito(PAS['rosa'],PAS['lila'],4)),('arenero',arenero()),('arbol',arbol(VER,('ffc04a','f08a1a'),5,1.1,126)),('banca',banca_plaza()),('mastil_chile',mastil(1)),('flores',rosal(PAS['lila'],3))): S.pieza(n,t)
    S.pon('mastil_chile',CX+90,YM+58); S.pon('banca',30,YM+54); S.pon('banca',W-116,YM+54); S.pon('resbalin',118,YM+234); S.pon('columpio',500,YM+206); S.pon('caballo_azul',50,YM+176); S.pon('caballo_rosa',52,YM+240); S.pon('balancin',590,YM+262); S.pon('arenero',330,YM+176)
    S.pon('arbol',W-126,YM+190); S.pon('flores',150,YM+46); S.pon('flores',W-206,YM+46); S.pon('flores',40,H-26); S.pon('flores',W-120,H-26)
    S.gente('profesora_basica',CX+20,YM+136-20); S.punto('profesora',CX+20,YM+116,'En este colegio la materia más difícil es volver del recreo.','Hablar'); S.punto('musica',CX,YM+12,'La orquesta ensaya «Los pollitos dicen» en versión sinfónica.','Mirar'); S.punto('arenero',396,YM+186,'Alguien enterró una colación aquí. Hay mapa, pero está en clave.','Mirar',40)
    S.guarda(Q+'42_recreo.png')
if __name__=='__main__': recreo()
