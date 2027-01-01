# Colegio Los Aplicados, segundo piso y sala. Corredor abierto mirado de la foto del patio: estuco amarillo, pilares grises, ventanas de aluminio con hojas proyectantes,
# baranda gris con malla, techo de plancha oscura y campana de bronce. No hay fotos de las salas por dentro: esa parte es inventada con los colores del uniforme.
from liceo2 import *
from escuelas import AMA,GRI,CEM,BUR,LAD,NARA,CEL,VID
from piezas_fotos import tablones
TEJ=['7a8490','566070','3c4452','282e3a','181c26']; TERR=['ffb48c','f0703c','cc4a20','943010','5a1a08','340e04']; NOCHE=['3c4c8c','283468','1a2248','10142c']
def estuco(f,x0,x1,y0,y1,t0=.16):                               # estuco rugoso: granos con luz arriba y sombra abajo
    for y in range(y0,y1):
        for x in range(x0,x1): f.px(x,y,ramp(AMA,t0+.10*(y-y0)/(y1-y0)+.03*math.sin(x*.045+y*.03)+.025*math.sin(x*.9+2*math.sin(y*.7))+r(.035)))
    for _ in range((x1-x0)*(y1-y0)//26): x,y=random.randint(x0,x1-3),random.randint(y0,y1-3); f.mul(x,y,1.07); f.mul(x+1,y+1,.91); random.random()<.4 and f.mul(x+2,y+1,.93)
def aluminio(f,x0,y0,w,h,s=0,plantas=1):                        # ventana de la foto: dos cuerpos de aluminio, tres filas, la del medio abierta
    x1,y1=x0+w,y0+h; f.R(x0-3,y0-3,x1+3,y1+3,GRI[3]); f.R(x0-3,y0-3,x1+3,y0-3,GRI[1]); f.R(x0-3,y1+3,x1+3,y1+3,GRI[5]); a,b=y0+round(h*.30),y0+round(h*.60)
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): f.px(x,y,ramp(VID,.20+.45*(y-y0)/h+(-.17 if (x+y*1.2+s*17)%47<7 else -.08 if (x+y*1.2+s*17)%47<10 else 0)+r(.025)))
    for q in range(3): X=x0+8+q*(w-16)//2+s%3*3; [f.px(X+e,y,ramp(ORO,.35+r(.2))) for e in range(-7,8) for y in range(y0+5,y0+7) if x0<X+e<x1]     # tubos de luz al fondo de la sala
    if plantas:
        for q in range(4):
            X=x0+9+q*(w-18)//3+random.randint(-3,3); f.G(X-3,y1-6,X+3,y1-1,(TERR,BLA,AZU)[(q+s)%3],.2,.4,.3)
            [hoja(f,X,y1-6,math.radians(-90+e*26+random.uniform(-8,8)),random.uniform(7,11),2.4,HOJA[1+(q+e)%2:],0) for e in range(-3,4)]
    for q in (0,1):
        c0=x0+2+q*(w//2); c1=c0+w//2-4
        for y in range(a+1,b+3):
            t=(y-a)/(b+2-a); e=round(2*t)
            for x in range(c0-e,c1+e+1): f.px(x,y,ramp(CEL,.06+.40*t+(-.12 if (x-y+s*5)%29<6 else 0)+r(.02)))
        f.R(c0-2,b+3,c1+2,b+4,GRI[0]); f.R(c0-2,b+5,c1+2,b+5,GRI[4]); [f.mul(x,b+6+j,.60+.12*j) for x in range(c0,c1+2) for j in range(3)]; linea(f,c0,a,c0-2,b+4,GRI[1]); linea(f,c1,a,c1+2,b+4,GRI[2])
    for x in (x0,x0+w//2,x1): f.R(x-1,y0,x,y1,GRI[0]); f.R(x+1,y0,x+1,y1,GRI[3])
    for y in (y0,a,y1): f.R(x0,y,x1,y,GRI[0]); f.R(x0,y+1,x1,y+1,GRI[3])
    f.R(x0-5,y1+4,x1+5,y1+6,GRI[1]); f.R(x0-5,y1+4,x1+5,y1+4,GRI[0]); [f.mul(x,y1+7+j,.70+.1*j) for x in range(x0-4,x1+6) for j in range(3)]
def cilindro(f,x,y0,y1,w=14):
    for y in range(y0,y1):
        for i in range(w): u=(i+.5)/w; f.px(x+i,y,ramp(GRI,.08+.62*abs(u-.30)**1.25*1.7+(.06 if (y-y0)%58==0 else 0)+r(.022)))
    [f.mul(x+w+j,y,.70+.06*j) for y in range(y0,y1) for j in range(5)]
def puerta_sala2(f,x0,YB,w,h,t,n):                              # puerta anaranjada de tablero con mirilla de vidrio y numero
    y0=YB-h; f.R(x0-6,y0-6,x0+w+6,YB-1,GRI[2]); f.R(x0-6,y0-6,x0+w+6,y0-6,GRI[0]); f.R(x0+w+5,y0-5,x0+w+6,YB-1,GRI[4]); f.R(x0-1,y0-1,x0+w+1,YB-1,TERR[5])
    for y in range(y0,YB):
        for x in range(x0,x0+w+1): u=min(x-x0,x0+w-x); v=min((y-y0)%(h//2),h//2-1-(y-y0)%(h//2)); e=min(u,v); f.px(x,y,ramp(TERR,.20+.12*(x-x0)/w+.12*(y-y0)/h+(.26 if u==0 else .16 if e==5 else -.12 if e==6 else 0)+.035*math.sin(y*.5+2*math.sin(x*.4+n))+r(.03)))
    f.R(x0+9,y0+10,x0+w-9,y0+34,GRI[1]); f.G(x0+11,y0+12,x0+w-11,y0+32,VID,.1,.4,.4); [f.px(x,y,CEL[1]) for x in range(x0+12,x0+w-11) for y in range(y0+13,y0+32) if (x+y)%17<3]
    mancha(f,x0+w-6,y0+h//2+4,2.6,3,lambda a:1,ACE,a=.1); f.R(x0+w-9,y0+h//2+7,x0+w-5,y0+h//2+8,ACE[2]); f.G(x0+2,YB-10,x0+w-2,YB-3,ACE,.2,.3,.2)
    a=f.ancho(t,L3)//2; X=x0+w//2; f.R(X-a-6,y0-21,X+a+6,y0-9,BUR[4]); f.G(X-a-5,y0-20,X+a+5,y0-10,BUR,.25,.2,.3); f.txt(t,X-a,y0-18,'fff2d0',None,L3)
    k=(ROJ,ORO,VER,AZU,LIM)[n%5]; mancha(f,X,y0+h*.70,8,7,lambda a,s=n:.82+.2*abs(math.sin(a*(1.5+s%3*.5)+1)),k,a=.16); mancha(f,X,y0+h*.70,3,2.6,lambda a:1,ORO if n%5!=1 else BLA,a=.1)     # adorno de cartulina
def corredor2():
    random.seed(41); W,H=1024,432; S=Salon('aplicados_p2','Colegio Los Aplicados: segundo piso',W,H); f=Fa(W,H,41); YM,YB=150,262
    estuco(f,0,W,28,YM,.14)
    for x in range(W): f.px(x,42,AMA[0]); f.px(x,43,AMA[3]); [f.px(x,YM-10+j,ramp(GRI,.22+.05*j+r(.03))) for j in range(10)]; f.px(x,YM-11,GRI[0])
    B=[14+i*166 for i in range(6)]
    for i,x in enumerate(B[:5]): puerta_sala2(f,x+24,YM,38,86,f'SALA {i+2}',i); aluminio(f,x+(94 if i==2 else 82),58,50 if i==2 else 62,54,i*2+1)
    ex=B[5]+18                                                  # escala: hueco oscuro con peldanos que bajan
    for y in range(44,YM):
        for x in range(ex,W-14): f.px(x,y,ramp(['7a6a62','544640','362c28','201917'],.15+.45*(y-44)/106+.16*abs((x-ex)/146-.5)+r(.04)))
    aluminio(f,ex+44,54,58,26,3,0); [f.mul(x,y,1.22) for x in range(ex+14,ex+132) for y in range(88,YM) if abs(x-ex-73)<16+(y-88)*.6]
    for q in range(6): y=YM-7-q*9; a=ex+12+q*6; f.G(a,y,W-26-q*6,y+3,CEM,.02+.11*q,.1,.2); f.R(a,y+1,W-26-q*6,y+1,ORO[2]); f.G(a,y+4,W-26-q*6,y+7,CEM,.50+.07*q,.1,.1)
    for s_,x0 in ((1,ex+8),(-1,W-22)): linea(f,x0,YM-34,x0+s_*38,YM-84,GRI[0],2); [linea(f,x0+s_*q*7,YM-32-q*10,x0+s_*q*7,YM-4-q*9,GRI[2]) for q in range(6)]
    f.R(ex-4,40,W-10,45,GRI[2]); f.R(ex-4,40,W-10,40,GRI[0])
    def letrero(): f.R(ex+44,28,ex+102,40,BUR[4]); f.G(ex+45,29,ex+101,39,BUR,.25,.2,.3); f.txt('BAJADA',ex+73-f.ancho('BAJADA',L3)//2,31,'fff2d0',None,L3)
    for x in B: cilindro(f,x-8,28,YM)
    cilindro(f,W-22,28,YM)
    # campana de bronce, parlantes y letreros de evacuacion, como en la foto
    x=B[2]+73; f.R(x-1,56,x+8,57,NEG[1]); mancha(f,x+7,66,6,7,lambda a:1+(.25 if .4<a<2.7 else 0)*abs(math.cos(a)),COB,a=.16); f.R(x+1,72,x+13,73,COB[1]); f.R(x+6,74,x+7,76,NEG[2]); linea(f,x+7,76,x+9,88,'f4e8d0')
    for i in (1,4): x=B[i]+67; f.G(x,50,x+11,59,NEG,.25,.3,.3); f.px(x+3,54,GRI[2]); f.px(x+7,54,GRI[2]); [f.px(q,51+round(1.5*math.sin(q*.09)),NEG[2]) for q in range(x+12,x+92)]
    for i,k in ((0,VER),(3,ROJ)): x=B[i]+68; f.R(x-1,61,x+10,74,GRI[4]); f.R(x,62,x+9,73,k[1]); f.R(x+3,64,x+6,68,'ffffff'); f.R(x+2,70,x+7,71,'ffffff')
    # techo de plancha oscura con vigas grises
    for x in range(W):
        for y in range(28): f.px(x,y,ramp(TEJ,.22+.34*(.5+.5*math.sin(x*.9))+.016*y+r(.03)) if y<24 else ramp(GRI,.12+.14*(y-24)+r(.02)))
    for x in [b-4 for b in B]+[W-20]: [f.px(x+e,y,ramp(GRI,.16+.10*e+r(.02))) for e in range(6) for y in range(24)]; [f.mul(x+6+j,y,.7+.08*j) for j in range(3) for y in range(24)]
    oscuro(f,0,W-1,28,22,.50); letrero()
    # piso de baldosa rojiza gastada
    for y in range(YM,YB):
        for x in range(W):
            u,v=x//22,(y-YM)//18; a,b=x%22,(y-YM)%18; f.px(x,y,ramp(LAD,.12+.05*math.sin(u*5.1+v*3.7)+.07*((u+v)%2)+.05*math.sin(x*.03+y*.05)+(.30 if a==0 or b==0 else -.09 if a==1 or b==1 else 0)+r(.035)))
    oscuro(f,0,W-1,YM,12,.50)
    for x0 in range(24,W,166):                                  # sol entre postes
        for y in range(YM+30,YB):
            for x in range(x0,x0+150): X=x+(y-YM)//2; 0<=X<W and f.mul(X,y,(1.14,1.11,1.02))
    # canto amarillo de la losa y patio de abajo
    for x in range(W):
        f.px(x,YB,AMA[0]); [f.px(x,y,ramp(AMA,.10+.018*(y-YB)+.03*math.sin(x*.9+2*math.sin(y*.7))+r(.05))) for y in range(YB+1,YB+26)]; [f.px(x,YB+26+j,AMA[4+(j>1)]) for j in range(4)]
        for y in range(YB+30,H): u,v=(x-30)%190,(y-YB)%96; f.px(x,y,ramp(CEM,.24+.04*math.sin(x*.018+y*.05)+.03*math.sin(x*.07-y*.09)+(.36 if u==0 or v==0 else -.06 if u==1 or v==1 else 0)+r(.05)))
    for _ in range(26): x=random.randint(4,W-4); [f.mul(x,YB+2+j,.94) for j in range(random.randint(5,22))]
    for y in range(YB+30,H):                                    # sombra del edificio en diagonal
        for x in range(W): y<YB+66+10*math.sin(x*.004)+x*.02 and f.mul(x,y,.74)
    def raya(x,y,k,a=.62): YB+30<y<H and 0<=x<W and random.random()>.10 and f.px(x,y,mez(f.P[x,y],c(k),a+r(.18)))
    for x in range(250,776): [raya(x,322+j,'fff6d8') for j in (0,1,2)]
    for y in range(322,H): [raya(x+j,y,'fff6d8') for x in (250,512,774) for j in (0,1,2)]
    for a in range(1800): t=math.radians(a/5); [raya(round(513+(58+e)*math.cos(t)),round(400+(34+e*.6)*math.sin(t)),'ffd040',.7) for e in (0,1,2)]
    lx=112; C=['e8506a','f0ae2a','4aa8d8','6abf5a','b070d0','f0803a','40b8a8','e8506a']                                                         # luche visto desde arriba
    for i,(a,b) in enumerate(((0,1),(1,1),(2,0),(2,2),(3,1),(4,0),(4,2),(5,1))):
        X,Y=lx-60+a*24,340+b*22
        for p in range(23):
            for q in range(21): raya(X+p,Y+q,'ffffff' if p in(0,22) or q in(0,20) else C[i],.8 if p in(0,22) or q in(0,20) else .5)
        f.txt(str(i+1),X+10,Y+8,'ffffff',None,L3)
    def copa(cx,cy,R0,ks,n):
        [f.mul(X,Y,.68) for X in range(int(cx-R0),int(cx+R0*1.6)) for Y in range(int(cy-R0*.6),int(cy+R0*1.1)) if YB+32<Y<H and 0<=X<W and math.hypot(X-cx-R0*.28,(Y-cy-R0*.24)*1.15)<R0*(.92+.1*math.sin(X*.4+Y*.3))]
        for d,a in sorted(((R0*random.random()**.6,random.uniform(0,6.28)) for _ in range(n)),reverse=True):
            x,y=cx+math.cos(a)*d,cy+math.sin(a)*d*.86; k=max(0,min(2,round(1+(math.cos(a)*.5+math.sin(a))*d/R0*1.1))); y-10>YB+30 and hoja(f,x,y,a,random.uniform(9,14),2.6,ks[k:] if len(ks)-k>2 else ks[2:],0,0)
    copa(858,396,50,HOJA,640); copa(972,404,38,CLAR,420)
    for q,(x,y) in enumerate(((300,350),(690,372),(560,352))):    # pelotas olvidadas
        [f.mul(x+a+3,y+b+4,.7) for a in range(-6,7) for b in range(-4,5) if a*a/36+b*b/16<1]; mancha(f,x,y,5.5,5.5,lambda a:1,(NAR,BLA,ROJ)[q],a=.14); linea(f,x-5,y,x+5,y,NEG[2]) if q==0 else None
    S.fondo(f)
    def baranda_g(w):                                           # pasamanos doble de tubo gris y malla
        g=Fa(w,64,3); by=60
        for x in range(w):
            [g.px(x,6+j,ramp(GRI,.02+.17*j+r(.02))) for j in range(4)]; [g.px(x,17+j,ramp(GRI,.15+.25*j)) for j in range(3)]; [g.px(x,by-5+j,ramp(GRI,.20+.25*j)) for j in range(3)]
            for y in range(21,by-5): (x+y)%6==0 and g.px(x,y,GRI[2]); (x-y)%6==0 and g.px(x,y,GRI[3])
        for x in range(0,w-3,62): [g.px(x+i,y,ramp(GRI,.10+.16*i+r(.02))) for i in range(5) for y in range(3,by)]; g.R(x-1,by-2,x+5,by,GRI[3])
        return g,by,(0,w-1,8)
    def poste():
        g=Fa(16,250,3); by=246; [g.px(4+i,y,ramp(GRI,(.06,.10,.18,.30,.46,.62,.76)[i]+r(.02))) for y in range(by) for i in range(7)]; g.G(1,by-5,14,by,GRI,.3,.3,.3); g.R(1,by-5,14,by-5,GRI[0]); [g.px(q,by-3,NEG[1]) for q in (2,13)]; return g,by,(4,11,8)
    def mochilas():                                             # perchero bajo con mochilas y polerones burdeos
        g=Fa(104,44,5); by=40; suelo(g,6,96,by-1,4,115); vetas(g,4,22,98,27,PUP,7,.12); g.R(4,22,98,22,PUP[0]); g.R(4,28,98,28,PUP[4]); [tallo(g,x,28,x+d,by-1,GRI[1:],0,3) for x,d in ((10,-1),(51,0),(92,1))]
        for q,k in enumerate((ROJ,AZU,VER,ORO)): x=17+q*22; mancha(g,x,13,8.6,10,lambda a:.96+.05*math.cos(a*4),k,a=.16); mancha(g,x,18,6,4.6,lambda a:.97,k[1:],a=.12); g.R(x-4,14,x+4,14,k[-1]); [g.px(round(x+3.4*math.cos(math.radians(a))),round(4+3*math.sin(math.radians(a))),k[-1]) for a in range(180,361,15)]
        [g.px(x,y,ramp(BUR,.12+.02*(y-20)+.10*math.sin(x*.6+y*.1)+r(.04))) for x in range(80,96) for y in range(20,34-(x%5==0)*2)]; return g,by,(4,98,14)
    for n,t in (('baranda',baranda_g(W-16)),('poste',poste()),('mochilas',mochilas()),('basureros',basurero3()),('planta',monstera(5,.8,HOJA,AMA))): S.pieza(n,t)
    S.pon('baranda',8,YB+2); [S.pon('poste',x,YB+4) for x in [b-8 for b in B]+[W-24]]; S.pon('mochilas',B[0]+66,YM+20); S.pon('mochilas',B[2]+66,YM+20); S.pon('basureros',B[4]+84,YM+24); S.pon('planta',B[3]+84,YM+22)
    S.muro(0,0,W,YM+6); S.muro(0,YB-6,W,H); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.ent=(ex+73,YM+44); S.sal=(0,0,0,0)
    for i,x in enumerate(B[:5]): S.escalera(x+43,YM+14,'aplicados_sala',f'Entrar a la sala {i+2}',(x+43,YM+36),26,f'sala{i+2}','puerta')
    S.escalera(ex+73,YM+14,'colegio_aplicados','Bajar al patio',(ex+73,YM+40),30,'escala','escala')
    S.punto('campana',B[2]+79,YM+16,'La campana de bronce. El que la toca antes de hora barre la sala una semana.','Mirar',22); S.punto('baranda',512,YB-14,'Abajo se armó la pichanga. Desde acá todos son entrenadores.','Mirar'); S.guarda(Q+'41_aplicados_p2.png')
def sala2():
    random.seed(410); W,H,YM=672,496,150; S=Salon('aplicados_sala','Colegio Los Aplicados: sala de clases',W,H); f=Fa(W,H,42)
    for y in range(10,YM):
        for x in range(8,W-8): f.px(x,y,ramp(CRE2,.08+.10*(x-8)/W+.06*(y-10)/140+.025*math.sin(x*.05+y*.04)+r(.028)) if y<98 else ramp(BUR,.20+.10*(x-8)/W+.05*math.sin(y*.3+x*.02)+(.0 if y>101 else -.2)+r(.03)))
    f.R(0,0,W-1,9,AMA[1]); f.R(0,8,W-1,9,AMA[4]); [f.px(x,YM-8+j,ramp(NOG,.22+.07*j)) for x in range(8,W-8) for j in range(8)]; oscuro(f,8,W-9,10,12,.70)
    tablones(f,8,W-9,YM,H-15,PUP,18,42)
    for x0 in (26,560): aluminio(f,x0,30,86,60,x0//50)
    # mural del cielo: planetas pintados por el curso
    x0,x1,y0,y1=142,300,24,92; f.G(x0-4,y0-4,x1+4,y1+4,PINO,.10,.2,.2)
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): n=math.sin(x*.05+y*.08)+.6*math.sin(x*.11-y*.05); f.px(x,y,mez(c(ramp(NOCHE,.45-.16*n+r(.04)))if isinstance(ramp(NOCHE,.1),str) else ramp(NOCHE,.45-.16*n+r(.04)),(124,92,180,255),max(0,min(.55,(n-.55)*.6))))
    [f.px(random.randint(x0+2,x1-2),random.randint(y0+2,y1-2),random.choice(('ffffff','ffe9a0','bcd8ff'))) for _ in range(110)]
    mancha(f,x0+2,58,20,24,lambda a:1+.05*math.sin(a*14),['fff6b0','ffd040','f49a20','c85c10'],a=.16)
    f.R(x0-4,y0,x0-1,y1,PINO[1]); f.R(x0-5,y0-4,x0-5,y1+4,PINO[3]); [f.px(x,y,ramp(CRE2,.10+r(.03))) for x in range(x0-24,x0-5) for y in range(y0,y1+1)]
    for q,(x,y,R0,ks) in enumerate(((176,48,4,LAD),(192,66,6,ORO),(212,42,6.5,AZU),(230,68,5,ROJ),(254,50,12,['ffe0b8','e8b078','c07c48','8a5028']),(284,70,7,['fff0c0','e8cc84','b8944c','7c6028']))):
        mancha(f,x,y,R0,R0,lambda a:1,ks,a=.12); q==4 and [f.px(x+e,y+j,mez(f.P[x+e,y+j],c('b06030'),.45)) for j in (-5,-1,0,4) for e in range(-9,10)]
        if q==2: [f.px(x+e,y+j,VER[1]) for e,j in ((-3,-2),(-2,-2),(-2,-1),(1,1),(2,1),(2,2),(1,2),(-1,3))]
        if q==5: [f.px(round(x+12*math.cos(math.radians(a))),round(y+3.4*math.sin(math.radians(a))-.22*12*math.cos(math.radians(a))),'f4dca0') for a in range(-10,370,4) if not 200<a<340]
    # pizarra verde
    x0,x1=322,536; f.G(x0-5,22,x1+5,98,PINO,.12,.2,.25); [f.px(x,y,ramp(['4c9478','2c6c54','184a38'],.22+.18*math.sin(x*.03+y*.06)+(-.10 if math.sin(x*.21-y*.1)>.93 else 0)+r(.04))) for x in range(x0,x1+1) for y in range(27,92)]
    f.txt('EL SISTEMA SOLAR',x0+10,33,['fffef0','f4f0d0']); f.txt('8 PLANETAS Y UN COMETA',x0+10,49,'fff2b0',None,L3); f.txt('TAREA MIRAR EL CIELO',x0+10,60,'bfe8ff',None,L3); f.txt('Y CONTAR ESTRELLAS',x0+10,69,'bfe8ff',None,L3)
    for q in range(3): [f.px(round(x1-46+(11+q*9)*math.cos(math.radians(a))),round(64+(7+q*6)*math.sin(math.radians(a))),'cfe8dc') for a in range(0,360,5) if 27<64+(7+q*6)*math.sin(math.radians(a))<91]
    mancha(f,x1-46,64,5,5,lambda a:1+.1*math.sin(a*8),ORO,a=.1); [mancha(f,x1-46+a,64+b,2.6,2.6,lambda t:1,k,a=.2) for a,b,k in ((11,2,AZU),(-15,8,ROJ),(20,-13,VER))]
    f.R(x0,92,x1,95,PINO[4]); [f.R(x0+14+q*13,90,x0+21+q*13,91,k) for q,k in enumerate(('ffffff','ffe678','ffacc8','a0d8f8'))]; f.G(x1-34,88,x1-18,92,NEG,.2,.3,.3)
    mancha(f,548,40,8,8,lambda a:1,BLA,a=.05); linea(f,548,40,548,35,NEG[2]); linea(f,548,40,552,42,NEG[2])
    # repisa baja con libros y frascos bajo los ventanales
    for x0,x1 in ((14,132),(552,658)):
        f.G(x0,104,x1,YM-1,PUP,.22,.2,.2); f.R(x0,104,x1,105,PUP[0])
        for q in range(2):
            y=110+q*18; f.R(x0+4,y,x1-4,y+14,PUP[5]); x=x0+6
            while x<x1-10:
                w=random.randint(3,6); h=random.randint(9,13); k=random.choice((ROJ,ORO,VER,AZU,BUR,NAR,BLA)); f.G(x,y+14-h,x+w-1,y+14,k,.2,.4,.2); f.R(x+1,y+16-h,x+w-2,y+16-h,k[0]); x+=w+(random.random()<.12)*7
    [f.mul(x,YM+j,.60+.05*j) for x in range(8,W-8) for j in range(8)]
    for cx in (70,604):
        for y in range(YM+8,YM+150):
            for x in range(8,W-8): u=x-(y-YM)*.40-cx if cx<300 else x+(y-YM)*.40-cx; abs(u)<38 and abs(u)>1.4 and f.mul(x,y,(1.13,1.10,1.0))
    bordes(f,AMA,0,16,AMA[4]); portal(f,96,GRI,28); S.fondo(f)
    def doble(n):                                               # mesa para dos con cuadernos y dos sillas burdeos de espaldas
        g=Fa(112,78,n+7); by=72; suelo(g,8,102,by-1,4,115)
        for x in (12,52,94): tallo(g,x,24,x,52,GRI[1:],0,2)
        for y in range(6,26): [g.px(x,y,ramp(PUP,.08+.12*(x-5)/100+.05*math.sin(x*.18+y*.9+n)+(.10 if y<8 else 0)+(.32 if y>22 else 0)+r(.03))) for x in range(5,106)]
        g.R(5,6,105,6,PUP[0]); g.R(5,26,105,27,GRI[3])
        for m in (0,1):
            X=12+m*48; k=(n+m*2)%4
            if k==0: g.G(X,9,X+22,20,BLA,.03,.2,.2); g.R(X+11,9,X+11,20,GRI[3]); [g.R(X+2,11+q*2,X+8,11+q*2,AZU[2]) for q in range(4)]; tallo(g,X+27,11,X+34,18,ORO,0,2)
            elif k==1: g.G(X+4,9,X+18,20,(ROJ,AZU,VER)[n%3],.2,.3,.3); g.R(X+6,11,X+16,12,'ffffff'); mancha(g,X+30,14,4.2,3.6,lambda a:.95+.06*math.sin(a*2),ROJ,a=.2); g.px(X+30,10,NOG[3])
            elif k==2: g.G(X+2,10,X+26,20,NOCHE,.2,.3,.3); [mancha(g,X+7+q*7,15,2.4,2.4,lambda a:1,(ORO,AZU,ROJ)[q],a=.1) for q in range(3)]
            else: g.G(X+4,11,X+30,17,(AZU,NAR)[n%2],.2,.4,.3); g.R(X+5,13,X+29,13,BLA[1]); [linea(g,X+8+q*6,10,X+10+q*6,7,(ROJ,VER,ORO)[q][1]) for q in range(3)]
            for y in range(36,58): e=round(1.6*((y-36)/22-.5)**2*4); [g.px(x,y,ramp(BUR,.10+.20*(x-X-2)/30+(.28 if y in(36,56,57) or x in(X+2+e,X+31-e) else 0)+.05*math.sin(y*.6)+r(.03))) for x in range(X+2+e,X+32-e)]
            g.R(X+12,40,X+21,43,BUR[4]); [tallo(g,X+q,57,X+q+d,by-1,GRI[1:],0,2) for q,d in ((5,-2),(28,2))]
        return g,by,(6,104,38)
    def movil():                                                # planetario de carton en su mesa: brazo giratorio con planetas
        g=Fa(92,96,4); by=90; suelo(g,14,80,by-1,5,120); mancha(g,46,62,34,11,lambda a:1,PUP,a=.12); [g.px(x,y,ramp(PUP,.62+r(.05))) for x in range(12,81) for y in range(63,79) if ((x-46)/34)**2+((y-67)/11)**2<1 and ((x-46)/34)**2+((y-62)/11)**2>=1]; g.G(42,76,50,by-1,GRI,.2,.3,.3); mancha(g,46,by-3,16,4,lambda a:1,GRI,a=.2)
        tallo(g,46,58,46,30,ORO,0,3); mancha(g,46,28,10,10,lambda a:1+.05*math.sin(a*12),['fff6b0','ffd040','f49a20','c85c10'],a=.12)
        for a,L_,R0,k in ((200,24,5,AZU),(330,26,6,ROJ),(150,38,6.5,['ffe0b8','e8b078','c07c48','8a5028']),(20,37,5,VER),(265,20,3.4,LAD)): x,y=46+L_*math.cos(math.radians(a)),36+L_*.40*math.sin(math.radians(a)); linea(g,46,40,round(x),round(y)+3,ORO[3]); mancha(g,x,y-3,R0,R0,lambda t:1,k,a=.12)
        return g,by,(28,64,12)
    def escritorio():
        g=Fa(140,74,5); by=68; suelo(g,8,130,by-1,5,120); vetas(g,4,20,134,32,NOG,7,.12); g.R(4,20,134,20,NOG[0]); g.R(4,33,134,34,NOG[4])
        for y in range(35,by): [g.px(x,y,ramp(NOG,.26+.14*(x-8)/122+.10*(y-35)/33+(.28 if (x-8)%41==0 or y in(35,by-1) else 0)+.05*math.sin(y*.5+x*.05)+r(.03))) for x in range(8,131)]
        [mancha(g,28+q*41,46,2.4,1.8,lambda a:1,ORO,a=.1) for q in range(3)]; g.G(52,4,86,24,NEG,.2,.3,.3); g.G(54,6,84,21,CEL2,.1,.3,.3); g.R(46,25,92,28,NEG[1]); [g.G(12+q*2,16-q*4,32+q,19-q*4,(BUR,AZU,ORO)[q],.2,.2,.3) for q in range(3)]; mancha(g,112,17,8,5,lambda a:1,BLA,a=.05); g.R(119,14,122,19,BLA[2]); g.R(106,14,118,15,NOG[3]); return g,by,(8,130,28)
    for n in range(6): S.pieza(f'mesa{n}',doble(n))
    for n,t in (('planetario',movil()),('escritorio',escritorio()),('basureros',basurero3()),('planta',gomero(9,100))): S.pieza(n,t)
    S.pon('escritorio',356,YM+82); S.pon('planetario',206,YM+88); S.pon('planta',566,YM+60); S.pon('basureros',14,YM+48); q=0
    for fila in range(3):
        for col in range(4):
            if fila==2 and col==0: continue
            S.pon(f'mesa{(q*5+fila)%6}',44+col*150,YM+164+fila*82); q+=1
    S.gente('profesora_basica',426,YM+32); S.muro(0,0,W,YM+6); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,72,H); S.muro(120,H-18,W,H); S.ent=(96,H-40); S.sal=(0,0,0,0)
    S.escalera(96,H-16,'@volver','Salir de la sala',(96,H-40),24,'puerta'); S.punto('profe',426,YM+94,'Ocho planetas, y ustedes todavía no encuentran el lápiz.','Hablar',36); S.punto('planetario',252,YM+100,'El sol es una pelota de plumavit. Marte lo pintaron con salsa de tomate.','Mirar'); S.punto('mural',222,YM+16,'El mural del curso: hay un planeta de más. Nadie confiesa.','Mirar'); S.guarda(Q+'41_aplicados_sala.png')
if __name__=='__main__':
    import sys; [globals()[n]() for n in (sys.argv[1:] or ('corredor2','sala2'))]
