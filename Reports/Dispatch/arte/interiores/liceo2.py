# Liceo El Despertar, el resto del edificio: corredor del segundo piso, sala de clases y la cancha interna con el patio de los talleres.
# La cancha va encerrada entre dos pabellones largos de techo de zinc, como en la vista aerea; los talleres son las especialidades reales del liceo.
from liceo import *
from plantas import *
from vista import vista
PIZ=['ffffff','f4f8fa','dfe7ec','b8c4cc','8492a0']; LIM=['e8ff9a','c0e858','94bc34','668a1e','3e5a10']; PUP=['ffe8b8','ecc284','cc9854','a0703a','6e4824','40280f']; FV=['a8d8c0','6cb098','428070','28584e','143630']; CEL2=['d8f0fc','a0d0ec','5ea4cc','3a78a0','204c6c']
def puerta_sala(f,x0,YB,w=42,h=88,t='',n=0):                     # puerta verde doble con mampara y numero de sala
    y0=YB-h; f.G(x0-5,y0-22,x0+w+5,YB-1,VPU,.55,.12,.25); f.R(x0-5,y0-22,x0+w+5,y0-22,VPU[1]); f.G(x0,y0-18,x0+w,y0-4,NOC,.10,.3,.4); f.R(x0+w//2,y0-18,x0+w//2,y0-4,VPU[3]); [f.px(x0+4+q,y0-7-q,'a8bcc8') for q in range(9)]; [f.px(x0+w//2+5+q,y0-7-q,'8ca2b0') for q in range(9)]
    for y in range(y0,YB):
        for x in range(x0,x0+w+1):
            u=(x-x0)%(w//2+1); v=(y-y0)%(h//2); e=min(u,w//2-u,v,h//2-1-v); f.px(x,y,ramp(VPU,.24+.10*(x-x0)/w+.12*(y-y0)/h+(.40 if u==0 else .18 if e==4 else -.12 if e==5 else .05 if e>5 else 0)+.03*math.sin(y*.4+x*.2)+r(.03)))
    mancha(f,x0+w//2+5,y0+h//2+3,2,2.4,lambda a:1,ACE,a=.1); f.R(x0+w//2+4,y0+h//2+7,x0+w//2+5,y0+h//2+12,ACE[2]); f.G(x0+2,YB-10,x0+w-2,YB-3,ACE,.2,.3,.2)
    if t: a=f.ancho(t,L3)//2; X=x0+w//2; f.R(X-a-5,y0-36,X+a+5,y0-25,NOG[4]); vetas(f,X-a-4,y0-35,X+a+4,y0-26,MAD,20,.2); f.txt(t,X-a,y0-33,'4a240a',None,L3)
    [f.mul(x0+w+6+j,y,.70+.1*j) for y in range(y0-20,YB) for j in range(3)]
# ================================================================== CORREDOR DEL SEGUNDO PISO
def corredor():
    W,H=1088,432; S=Salon('liceo_p2','Liceo El Despertar: segundo piso',W,H); f=Fa(W,H,21); YM=150; YB=262         # YB = borde del corredor (baranda)
    for y in range(22,YM):
        for x in range(W): f.px(x,y,ramp(CRE2,.10+.12*(y-22)/128+.03*math.sin(x*.03+y*.06)+.02*math.sin(x*.11)+r(.03)))
    [f.mul(random.randint(0,W-1),random.randint(24,YM-2),random.choice((.93,1.05))) for _ in range(6000)]
    mural_olas(f,8,W-9,84,YM,2.1)
    P_=[(70+i*166,f'SALA {i+1}') for i in range(6)]
    for i,(x,t) in enumerate(P_):
        puerta_sala(f,x,YM,42,86,t,i)
        if i<5:
            ventana_abat(f,x+62,48,78,42,i%2,i*3+1); f.G(x+50,96,x+57,108,ROJ,.2,.3,.3) if i%2 else None
            if i%2: f.R(x+52,93,x+55,95,NEG[2]); f.R(x+51,100,x+56,102,'ffffff')                                     # extintor
    ex=964                                                      # recinto oscuro de la escala, con ventana y peldanos que bajan
    for y in range(36,YM):
        for x in range(ex,W-14): f.px(x,y,ramp(['8a6a58','5e4438','3c2a24','241814'],.12+.45*(y-36)/114+.16*abs((x-ex)/110-.5)+r(.04)))
    f.R(ex+34,50,ex+76,88,NOC[2]); f.G(ex+37,53,ex+73,85,['bfe0f0','8ab0c4','5a7686'],.1,.3,.4); f.R(ex+55,53,ex+55,85,NOC[2]); [f.mul(x,y,1.25) for x in range(ex+18,ex+94) for y in range(90,YM) if abs(x-ex-55)<12+(y-90)*.5]
    for q in range(6): y=YM-7-q*9; a=ex+8+q*5; f.G(a,y,W-22-q*5,y+3,CRE2,.05+.11*q,.1,.2); f.G(a,y+4,W-22-q*5,y+7,CRE2,.50+.07*q,.1,.1)
    for s_,x0 in ((1,ex+6),(-1,W-20)):
        linea(f,x0,YM-34,x0+s_*30,YM-84,BLN[0],2); [linea(f,x0+s_*q*6,YM-32-q*10,x0+s_*q*6,YM-4-q*9,BLN[2]) for q in range(6)]
    [f.R(x0,34,x0+7,YM-1,SAL[2]) for x0 in (ex-6,W-16)]; f.R(ex-6,30,W-9,37,SAL[1]); f.R(ex-6,37,W-9,37,SAL[4]); [f.R(x0,34,x0,YM-1,SAL[0]) for x0 in (ex-6,W-16)]; f.R(ex+30,24,ex+80,35,NOG[4]); f.R(ex+31,25,ex+79,34,NOG[2]); f.txt('BAJADA',ex+55-f.ancho('BAJADA',L3)//2,27,'fff2d0',None,L3)
    ventana_abat(f,14,48,36,42,1,7)
    for x in range(W):                                          # cielo del corredor: tablas blancas y alero salmon
        for y in range(0,12): f.px(x,y,ramp(SAL,.06+.05*y+r(.03)))
        for y in range(12,22): f.px(x,y,ramp(BLN,.30+.05*(y-12)+(.2 if x%22==0 else 0)+r(.02)))
    oscuro(f,0,W-1,22,20,.50)
    for x in (330,662,994): f.G(x-30,16,x+30,19,['ffffff','f4fbff','cfe0ea'],.05,.1,.3); [f.mul(X,Y,(1+.10*(1-math.hypot(X-x,(Y-24)*1.2)/70),)*3) for X in range(x-60,x+61) for Y in range(22,76) if math.hypot(X-x,(Y-24)*1.2)<70]
    for y in range(YM,YB):                                      # baldosa verde agua y crema del corredor
        for x in range(W):
            u,v=x//26,(y-YM)//20; a,b=x%26,(y-YM)%20; ks=(['f8f0dc','e8dcc0','d0c09c','a8966e'],['d8ecdc','b8d8c4','94baa4','688c78'])[(u+v)%2]; f.px(x,y,ramp(ks,.18+.06*math.sin(x*.05+y*.1)+(.34 if a==0 or b==0 else -.10 if a==1 or b==1 else 0)+(-.10 if (x+y*2)%113<7 else 0)+r(.03)))
    oscuro(f,0,W-1,YM,12,.50); 
    for x0 in range(20,W,124):                                  # luz que entra entre pilares
        for y in range(YM+34,YB):
            for x in range(x0,x0+100): X=x+(y-YM)//2; 0<=X<W and f.mul(X,y,(1.09,1.07,1.01))
    # borde de losa y, abajo, el patio visto desde arriba
    for x in range(W):
        for y in range(YB,YB+22): f.px(x,y,ramp(BLN,.04+.024*(y-YB)+(.12 if x%124==4 else 0)+r(.02)))
        for y in range(YB+22,YB+32): f.px(x,y,ramp(SAL,.12+.07*(y-YB-22)+r(.03)))
        f.px(x,YB,'ffffff')
        for y in range(YB+32,H): u,v=x%118,(y-YB)%74; f.px(x,y,ramp(HOR,.34+.03*math.sin(x*.02+y*.05)+(.26 if u==0 or v==0 else 0)-.10*(y-YB-32)/138+r(.04)))
    oscuro(f,0,W-1,YB+32,34,.42)
    for _ in range(18): x=random.randint(4,W-4); [f.mul(x,YB+2+j,.93) for j in range(random.randint(5,18))]
    def copa(cx,cy,R0,ks,n,fina=0):                             # copa de arbol vista desde arriba, con su sombra
        [f.mul(X,Y,.70) for X in range(int(cx-R0),int(cx+R0*1.5)) for Y in range(int(cy-R0*.6),int(cy+R0*1.1)) if YB+32<Y<H and 0<=X<W and math.hypot(X-cx-R0*.24,(Y-cy-R0*.24)*1.15)<R0*(.92+.1*math.sin(X*.4+Y*.3))]
        L=[]
        for q in range(n): a=random.uniform(0,6.28); d=R0*random.random()**.6; L.append((d,a))
        for d,a in sorted(L,reverse=True):
            x,y=cx+math.cos(a)*d,cy+math.sin(a)*d*.86; k=max(0,min(2,round(1+(math.cos(a)*.5+math.sin(a))*d/R0*1.1))); y-10>YB+30 and hoja(f,x,y,a,random.uniform(9,14)*(1 if not fina else .8),2.6 if not fina else 1.7,ks[k:] if len(ks)-k>2 else ks[2:],0,0)
    copa(150,392,52,CIP,620,1); copa(470,398,40,CLAR,430); copa(640,404,36,HOJA,360); copa(930,390,46,HOJA,470)
    for x0,y0 in ((262,372),(760,380)):                         # jardineras abajo
        f.G(x0,y0,x0+96,y0+24,SAL,.3,.2,.2,.05); f.G(x0+4,y0+3,x0+92,y0+20,TIE,.3,.1,.2,.1); [hoja(f,x0+8+random.random()*80,y0+7+random.random()*12,random.uniform(0,6.28),8,2.2,HOJA[q%3:],0) for q in range(90)]; [mancha(f,x0+10+q*13,y0+8+q%3*4,3,3,lambda a:.9+.15*math.sin(a*4),['ffffff','f0f0e4','c8ccb8'],a=.1) for q in range(7)]
    for y in range(0,H): [f.px(i,y,ramp(CRE2,.30+.06*i+r(.02))) for i in range(8)] if y<YB+32 else None; [f.px(W-1-i,y,ramp(CRE2,.55-.04*i+r(.02))) for i in range(8)] if y<YB+32 else None
    S.fondo(f)
    def baranda_b(w):                                           # baranda blanca de barrotes finos con pasamanos
        g=Fa(w,58,3); by=54
        for x in range(w):
            [g.px(x,6+j,ramp(BLN,.02+.16*j+r(.02))) for j in range(4)]; [g.px(x,30+j,BLN[1+j]) for j in (0,1)]; g.px(x,by-3,BLN[1]); g.px(x,by-2,BLN[3])
            if x%8==4: [(g.px(x,y,BLN[0]),g.px(x+1,y,BLN[3])) for y in range(10,by-3)]
        for x in range(0,w,62): g.G(x,2,x+4,by,BLN,.02,.5,.1)
        return g,by,(0,w-1,8)
    def pilar_b():
        g=Fa(20,250,3); by=246; [g.px(4+i,y,ramp(BLN,(.02,.04,.08,.12,.18,.26,.36,.48,.62,.78)[i]+(.10 if y<30 else 0)+r(.02))) for y in range(0,by) for i in range(10)]
        for y in range(by-18,by): [g.px(3+i,y,ramp(SAL,.10+.06*i+r(.03))) for i in range(12)]
        [g.px(2+i,12+j,ramp(SAL,.1+.06*i)) for i in range(14) for j in range(5)]; return g,by,(4,13,8)
    def banco_c():                                              # banca larga de madera del corredor
        g=Fa(92,34,3); by=30; suelo(g,6,84,by-1,4,115); [g.px(x,6+q*5+j,ramp(PUP,.10+.12*j+.08*math.sin(x*.13+q*2)+r(.03))) for q in range(3) for x in range(4,88) for j in range(4)]; g.R(4,21,87,23,PUP[4]); [g.R(x,24,x+3,by-1,ACE[3]) for x in (9,79)]; return g,by,(4,87,12)
    def mochila(ks):
        g=Fa(26,30,3); by=26; suelo(g,4,20,by-1,3,100); mancha(g,12,16,8.5,10,lambda a:.95+.05*math.cos(a*4),ks,a=.2); mancha(g,12,21,6,4.6,lambda a:.96+.04*math.cos(a*4),ks,a=.1); g.R(7,18,17,18,ks[-1]); g.R(11,3,13,6,ks[-1]); return g,by,None
    for n,t in (('baranda',baranda_b(W-16)),('pilar',pilar_b()),('banca',banco_c()),('basureros',basurero3())): S.pieza(n,t)
    S.pon('baranda',8,YB+2); [S.pon('pilar',x,YB+4) for x in (40,206,372,538,704,870)]; S.pon('banca',124,YM+22); S.pon('banca',456,YM+22); S.pon('basureros',806,YM+26)
    S.muro(0,0,W,YM+6); S.muro(0,YB-6,W,H); S.muro(0,0,8,H); S.muro(W-8,0,W,H)
    S.ent=(ex+55,YM+44); S.sal=(0,0,0,0)
    for i,(x,t) in enumerate(P_): S.escalera(x+21,YM+14,'liceo_sala','Entrar a la '+t.replace('SALA','sala'),(x+21,YM+36),26,f'sala{i+1}','puerta')
    S.escalera(ex+55,YM+14,'liceo_despertar','Bajar al patio',(ex+55,YM+40),30,'escala','escala')
    S.punto('mural',206,YM+40,'La ola la pintó el tercero medio. El sol, el cuarto. La mancha, nadie sabe.','Mirar'); S.punto('baranda',470,YB-14,'Desde aquí se ve todo el patio. También quién llega tarde.','Mirar'); S.guarda(Q+'40_liceo_p2.png')
def basurero3():
    g=Fa(60,48,3); by=42; suelo(g,4,54,by-1,3,115)
    for i,k in enumerate((VER,AZU,ORO)):
        x=5+i*18
        for y in range(10,by): w=7.4-(y-10)*.05; [g.px(round(x+7+e),y,ramp(k,.14+.045*(e+w)+(.12 if y%9==0 else 0)+r(.03))) for e in range(-8,9) if abs(e)<=w]
        mancha(g,x+7,10,8.4,4.6,lambda a:1-.3*(math.sin(a)>.2),k,a=.16); g.R(x+3,14,x+11,16,NEG[3]); g.R(x+4,22,x+10,28,'ffffff'); g.px(x+7,25,k[3])
    return g,by,(5,56,8)
# ================================================================== SALA DE CLASES (la misma detras de cada puerta)
def sala():
    W,H,YM=704,512,140; S=Salon('liceo_sala','Liceo El Despertar: sala de clases',W,H); f=Fa(W,H,31)
    for y in range(12,YM):
        for x in range(8,W-8): f.px(x,y,ramp(CRE2,(.08 if y<92 else .30)+.10*(x-8)/W+.05*(y-12)/128+.025*math.sin(x*.05+y*.04)+r(.028)))
    for x in range(8,W-8): f.R(x,91,x,92,SAL[2]); f.px(x,93,SAL[4]); [f.px(x,YM-9+j,ramp(SAL,.30+.06*j)) for j in range(9)]
    f.R(0,0,W-1,11,CRE2[1]); f.R(0,10,W-1,11,CRE2[4]); oscuro(f,8,W-9,12,12,.70)
    for y in range(YM,H-14):                                    # piso vinilico gris verdoso en damero suave
        for x in range(8,W-8): u,v=(x-8)//28,(y-YM)//28; a,b=(x-8)%28,(y-YM)%28; ks=['eef0e8','d4d8cc','b4baac','8a9284']; f.px(x,y,ramp(ks,.20+.13*((u+v)%2)+.04*math.sin(x*.04-y*.06)+(.26 if a==0 or b==0 else 0)+(-.09 if (x*2+y)%131<8 else 0)+r(.035)))
    for _ in range(30): x,y=random.randint(20,W-60),random.randint(YM+30,H-40); L=random.randint(5,16); [f.mul(x+q,y+round(q*.3),.90) for q in range(L)]
    # pizarra blanca con la clase del dia, proyector y reloj
    x0,x1=214,470; f.R(x0-5,31,x1+5,107,ACE[4]); f.G(x0-4,32,x1+4,106,ACE,.1,.3,.3); f.G(x0,36,x1,101,PIZ,.02,.14,.16,.01)
    [f.px(x,y,mez(f.P[x,y],(255,255,255),.6)) for x in range(x0,x1) for y in range(36,101) if (x+y*2)%170<14]
    T=lambda t,x,y,k: f.txt(t,x,y,k); T('HOY',x0+10,43,AZU[3]); T('LA RECETA',x0+34,43,ROJ[2])
    f.txt('1 PAPA  2 ZAPALLO  3 CHOCLO',x0+10,58,GRI_[4],None,L3); f.txt('4 PORCIONES X 25 MESAS',x0+10,68,GRI_[4],None,L3); f.txt('TAREA: PROBAR LA CAZUELA'.replace(':',''),x0+10,82,VER[3],None,L3); f.R(x0+10,89,x0+104,89,VER[3])
    for q in range(5): a,b=x0+160+q*17,96-(q*9+8)%34; f.G(a,b,a+10,96,(ROJ,ORO,VER,AZU,LIM)[q],.2,.3,.2)
    f.R(x0+154,54,x0+154,97,GRI_[4]); f.R(x0+154,97,x1-8,97,GRI_[4]); f.R(x0,104,x1,107,ACE[2]); [f.R(x0+20+q*14,102,x0+28+q*14,104,('c22430','2f86bf','2c6a30','262b33')[q]) for q in range(4)]; [f.mul(x,108+j,.7+.1*j) for x in range(x0-2,x1+8) for j in range(3)]
    mancha(f,342,21,8.5,8.5,lambda a:1,BLA,a=.05); [f.px(round(342+7*math.cos(a*math.pi/6)),round(21+7*math.sin(a*math.pi/6)),NEG[2]) for a in range(12)]; linea(f,342,21,342,16,NEG[2]); linea(f,342,21,346,23,NEG[2])
    # mapa de Chile largo, bandera, abecedario de afiches y biblioteca de curso
    f.R(168,24,198,26,NOG[2]); f.G(170,27,196,110,['bfe4f4','8cc8e4','5ea4cc'],.1,.3,.3); [f.px(round(182+3.5*math.sin(y*.09)+e+(2 if y>90 else 0)),y,ramp(['ffd890','e8a850','8cc060','4c9438','cfe8f0'],(y-32)/75)) for y in range(32,106) for e in range(-3-(y%7==0),3+(y%5==0))]; f.R(168,110,198,112,NOG[2])
    for i,(x,ks) in enumerate(((22,CEL2),(56,LIM),(90,ORO),(124,ROSA_))):
        f.G(x,38,x+27,76,ks,.06,.2,.2); f.R(x+3,42,x+24,43,ks[-1]); [f.R(x+3,64+k*4,x+20-k*4,64+k*4,ks[-1]) for k in range(3)]; mancha(f,x+14,54,7,6,lambda a,s=i:.85+.2*math.sin(a*(3+s)),(ROJ,VER,NAR,AZU)[i],a=.2); f.px(x+13,37,ROJ[1]); [f.mul(x+q,77,.75) for q in range(2,29)]
    for x in (500,560,620):                                     # lockers y estante
        ventana_abat(f,x,30,46,48,x!=560,x//60+1)
    for q in range(5): X=20+q*31; f.G(X,98,X+29,YM-1,CEL2 if q%2 else VPU,.18,.25,.3); f.R(X,98,X,YM-1,NOC[2]); [f.R(X+7,103+k*3,X+21,103+k*3,NOC[2]) for k in range(3)]; f.R(X+24,118,X+25,122,ACE[0])
    [f.mul(x,YM+j,.62+.05*j) for x in range(8,W-8) for j in range(8)]
    for cx in (523,583,643):                                    # luz de las ventanas
        for y in range(YM+8,YM+150):
            for x in range(cx-120,cx+30): u=x+(y-YM)*.55-cx; abs(u)<22 and abs(u)>1.2 and f.mul(x,y,(1.11,1.09,1.0))
    bordes(f,CRE2,0,16,SAL[2]); portal(f,96,VPU,28); S.fondo(f)
    def pupitre(n):                                             # mesa y silla de tubo, con cuaderno
        g=Fa(56,72,n+3); by=66; suelo(g,8,46,by-1,4,115)
        for x in (10,42): tallo(g,x,22,x,48,FV,0,2)
        for y in range(6,24): [g.px(x,y,ramp(PUP,.08+.12*(x-5)/44+.05*math.sin(x*.18+y*.9+n)+(.10 if y<8 else 0)+(.34 if y>20 else 0)+r(.03))) for x in range(5,50)]
        g.R(5,6,49,6,PUP[0]); g.R(5,24,49,25,FV[3])
        k=n%4
        if k==0: g.G(13,9,27,18,BLA,.03,.2,.2); g.R(20,9,20,18,GRI_[3]); [g.R(14,11+q*2,18,11+q*2,AZU[2]) for q in range(3)]; tallo(g,32,10,38,16,ORO,0,2)
        elif k==1: g.G(12,9,24,19,(ROJ,AZU,VER)[n%3],.2,.3,.3); g.R(14,11,22,12,'ffffff'); mancha(g,37,13,4,3.4,lambda a:.95+.06*math.sin(a*2),ROJ,a=.2); g.px(37,9,NOG[3])
        elif k==2: g.G(28,8,42,18,NEG,.2,.3,.3); g.G(30,10,40,15,['a0ecd0','5cc8a4'],.2,.3,.3); g.G(11,10,21,17,BLA,.03,.2,.2)
        for y in range(34,52): u=(y-34)/18; [g.px(x,y,ramp(FV,.12+.20*(x-15)/24+(.30 if y in(34,50,51) or x in(15,39) else 0)+.06*math.sin(y*.6)+r(.03))) for x in range(15,40)] if y<46 or y>47 else None      # respaldo de la silla, de espaldas
        [g.R(22+q*4,38,23+q*4,42,FV[4]) for q in range(3)]; [tallo(g,x,50,x+d,by-1,ACE[1:],0,2) for x,d in ((16,-2),(37,2))]; return g,by,(6,48,34)
    def mesa_profe():
        g=Fa(140,74,5); by=68; suelo(g,8,130,by-1,5,120); vetas(g,4,20,134,32,PUP,7,.12); g.R(4,20,134,20,PUP[0]); g.R(4,33,134,34,PUP[4])
        for y in range(35,by): [g.px(x,y,ramp(PUP,.34+.14*(x-8)/122+.10*(y-35)/33+(.30 if (x-8)%41==0 or y in(35,by-1) else 0)+.04*math.sin(y*.5+x*.05)+r(.03))) for x in range(8,131)]
        g.G(54,4,88,24,NEG,.2,.3,.3); g.G(56,6,86,21,CEL2,.1,.3,.3); g.R(48,25,94,28,NEG[1]); [g.G(12+q*2,16-q*4,32+q,19-q*4,(ROJ,AZU,LIM)[q],.2,.2,.3) for q in range(3)]; mancha(g,112,14,7,7,lambda a:.96+.05*math.sin(a*2),ROJ,a=.18); hoja(g,112,8,-.7,8,2.2,HOJA[1:]); return g,by,(8,130,28)
    def globo_t():
        g=Fa(40,58,3); by=53; suelo(g,8,32,by-1,4,110); mancha(g,20,by-4,11,3.6,lambda a:1,NOG); tallo(g,19,38,19,by-6,NOG,0,3)
        for y in range(4,36):
            for x in range(4,37):
                d=math.hypot(x-20,y-20)/15.5
                if d<1: tierra=math.sin(x*.42+1.2*math.sin(y*.3))+math.sin(y*.5+x*.13)>.75; g.px(x,y,ramp(VER if tierra else AZU,.05+.35*d*(1+.8*((x-20)+(y-20))/22)+r(.04)))
        [g.px(round(20+17.5*math.cos(math.radians(a))),round(20+17.5*math.sin(math.radians(a))),ORO[2]) for a in range(-110,75,2)]; return g,by,(9,31,8)
    for n in range(8): S.pieza(f'pupitre{n}',pupitre(n))
    for n,t in (('mesa_profe',mesa_profe()),('globo',globo_t()),('basureros',basurero3()),('planta',monstera(8,.8,HOJA,['e8a070','cc7848','a4562e','78381a','4c200c']))): S.pieza(n,t)
    S.pon('mesa_profe',274,YM+80); S.pon('globo',430,YM+60); S.pon('planta',610,YM+52); S.pon('basureros',14,YM+44)
    q=0
    for fila in range(3):
        for col in range(6):
            if fila==2 and col==0: continue
            S.pon(f'pupitre{(q*3+fila)%8}',150+col*88+(0 if col<3 else 14),YM+160+fila*82); q+=1
    S.gente('profesora',340,YM+30)
    S.muro(0,0,W,YM+6); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,72,H); S.muro(120,H-18,W,H); S.ent=(96,H-40); S.sal=(0,0,0,0)
    S.escalera(96,H-16,'@volver','Salir de la sala',(96,H-40),24,'puerta'); S.punto('profesora',340,YM+92,'Tome asiento. Hoy sumamos porciones, y mañana nos las comemos.','Hablar',36); S.punto('globo',450,YM+72,'Lo giras, lo paras con el dedo... y siempre cae en el mar.','Mirar'); S.punto('mapa',184,YM+18,'Chile en el muro: hay que mirarlo por partes.','Mirar'); S.guarda(Q+'40_liceo_sala.png')
# ================================================================== CANCHA INTERNA Y PATIO DE TALLERES
def cancha():
    W,H=864,968; S=Salon('liceo_cancha','Liceo El Despertar: cancha y talleres',W,H); f=Fa(W,H,41); YM=250; RX=132      # RX = ancho de los pabellones laterales
    vista(f,84,330)
    for q in range(520): x=random.uniform(-4,W+4); y=random.gauss(94,6)+3*math.sin(x*.05); hoja(f,x,y,random.uniform(-2.6,-.5),random.uniform(9,14),2.8,HOJA[random.randint(0,2):],0,2)
    f.R(0,92,W-1,YM,HOJA[4]); [hoja(f,random.uniform(-4,W+4),random.uniform(94,101),random.uniform(-2.4,-.7),10,2.6,HOJA[random.randint(1,3):],0,2) for _ in range(260)]
    # hormigon del suelo
    for y in range(YM,H):
        for x in range(W): u,v=(x+20)%96,(y-YM)%88; h=(((x+20)//96)*13+((y-YM)//88)*7)%9*.013; f.px(x,y,ramp(HOR,.05+h+.04*math.sin(x*.02-y*.016)+(.34 if u==0 or v==0 else -.05 if u==1 or v==1 else 0)+r(.045)))
    # pabellon del fondo: cuatro talleres con porton abierto
    ZG=['f4f2ea','dcd8cc','bcb6a8','948c7e','686258','443e38']
    for y in range(98,146):
        for x in range(W): u=x%10; f.px(x,y,ramp(ZG,.12+.34*abs(u/10-.4)+.22*(y-98)/48+(.22 if (y-98)%24==23 else 0)+(.07 if (x//10*7+y//24*3)%5==0 else 0)+r(.03)))
    f.R(0,96,W-1,98,ZG[0]); [f.px(x,146+j,ramp(SAL,.08+.08*j+r(.03))) for x in range(W) for j in range(8)]; f.R(0,154,W-1,154,SAL[5])
    for y in range(155,YM):
        for x in range(W): f.px(x,y,ramp(CRE2,(.12 if y<222 else .42)+.08*(y-155)/95+.03*math.sin(x*.05+y*.07)+r(.03)) if y<222 else ramp(SAL,.30+.10*(y-222)/28+r(.035)))
    oscuro(f,0,W-1,155,14,.52)
    TA=((150,'MECANICA AUTOMOTRIZ'),(292,'MECANICA INDUSTRIAL'),(434,'AGROPECUARIA'),(576,'TURISMO')); PW=118
    for i,(x0,t) in enumerate(TA):
        x1=x0+PW; y0=184; f.R(x0-5,y0-5,x1+5,YM-1,NOC[2]); f.R(x0-5,y0-5,x1+5,y0-4,NOC[0])
        for y in range(y0,YM):                                  # interior del taller en penumbra calida
            for x in range(x0,x1+1): f.px(x,y,ramp(['f0d8a0','c0a070','7a6650','463c36','262224'],.16+.42*abs((x-x0)/PW-.5)*2+.20*(1-(y-y0)/66)+r(.03)) if y<YM-16 else ramp(HOR,.38+.02*(YM-y)+r(.05)))
        f.G(x0+PW//2-24,y0+3,x0+PW//2+24,y0+5,['ffffff','f0fbff'],.1,.1,.1); [f.mul(x,y,(1.18,1.16,1.10)) for x in range(x0,x1+1) for y in range(y0+6,YM-16) if abs(x-x0-PW/2)<26+(y-y0)*.4]
        for j in range(9): [f.px(x,y0+j,ramp(ACE,.22+.10*(j%3)+r(.03))) for x in range(x0,x1+1)]                            # cortina metalica enrollada
        f.R(x0,y0+9,x1,y0+10,NOC[3])
        if i==0:                                                # auto en el elevador y tablero de herramientas
            f.G(x0+5,y0+16,x0+36,y0+40,ROJ,.45,.2,.2); [f.R(x0+8+q*6,y0+19+(q%2)*2,x0+9+q*6,y0+30-(q%3)*3,ACE[1]) for q in range(5)]; [f.R(x0+8+q*7,y0+34,x0+12+q*7,y0+37,ACE[2]) for q in range(4)]
            for X in (x0+46,x0+106): f.G(X,y0+14,X+4,YM-14,ORO,.25,.4,.2)
            auto_frente(f,x0+78,YM-26,24,AZU); f.R(x0+48,YM-26,x0+108,YM-24,ORO[3])
        elif i==1:                                              # torno y taladro de banco
            f.G(x0+8,y0+36,x0+62,y0+48,FV,.2,.3,.3); f.G(x0+8,y0+24,x0+24,y0+36,FV,.1,.3,.3); mancha(f,x0+28,y0+32,5,5,lambda a:1,ACE); f.R(x0+30,y0+31,x0+50,y0+33,ACE[1]); f.G(x0+50,y0+27,x0+60,y0+36,FV,.2,.3,.3); [f.G(X,y0+48,X+8,YM-14,FV,.4,.2,.2) for X in (x0+10,x0+50)]
            f.G(x0+80,y0+18,x0+98,y0+32,FV,.1,.3,.3); f.R(x0+88,y0+32,x0+90,y0+42,ACE[1]); f.G(x0+76,y0+44,x0+102,y0+47,ACE,.2,.3,.2); f.G(x0+94,y0+18,x0+98,YM-14,ACE,.3,.3,.2); [f.px(x0+88+random.randint(-9,9),y0+42+random.randint(-7,3),random.choice(('fff8c0','ffd040','ff9030'))) for _ in range(26)]
        elif i==2:                                              # almacigos, sacos y herramientas de campo
            for k in range(3): f.G(x0+6,y0+20+k*12,x0+54,y0+23+k*12,NOG,.3,.2,.2); [(f.G(x0+8+q*9,y0+16+k*12,x0+14+q*9,y0+19+k*12,GRE_,.2,.3,.3),[hoja(f,x0+11+q*9,y0+16+k*12,math.radians(-150+z*40),6,1.4,HOJA[z%2:]) for z in range(4)]) for q in range(5)]
            for q,(d) in enumerate((66,74,82)): f.R(x0+d,y0+14,x0+d+1,y0+48,PINO[2]); f.G(x0+d-3,y0+46,x0+d+4,y0+52,ACE,.2,.4,.3)
            [mancha(f,x0+94+q%2*10,YM-20-q//2*11,10,8,lambda a:.95+.05*math.cos(a*4),['f0dcb0','d0b080','a08050','6a5030'],a=.2) for q in range(4)]
        else:                                                   # sala montada para atender turistas: mapa, mesa puesta
            f.G(x0+8,y0+14,x0+56,y0+44,CEL2,.1,.2,.2); [f.px(x0+10+q,y0+36-round(9*abs(math.sin(q*.17))+4*math.sin(q*.05)),('8a5a3a','6a4430')[q%2]) for q in range(45)]; [f.px(x0+10+q,y,ramp(['b08060','805438'],.4+r(.3))) for q in range(45) for y in range(y0+37-round(9*abs(math.sin(q*.17))+4*math.sin(q*.05)),y0+43)]; mancha(f,x0+46,y0+20,3,3,lambda a:1,ORO)
            f.G(x0+66,y0+38,x0+110,y0+44,BLA,.02,.2,.3); [f.px(x,y,ramp(BLA,.10+.3*abs(math.sin(x*.5))+r(.03))) for x in range(x0+66,x0+111) for y in range(y0+44,y0+54)]; [mancha(f,x0+74+q*13,y0+37,4,2,lambda a:1,BLA,a=.05) for q in range(3)]; f.G(x0+87,y0+26,x0+90,y0+36,VER,.2,.3,.3); mancha(f,x0+88,y0+24,5,4,lambda a:.8+.2*math.sin(a*5),ROJ)
        [f.mul(x,YM+j,.60+.045*j) for x in range(x0-3,x1+4) for j in range(9)]
        a=f.ancho(t,L3)//2; X=(x0+x1)//2; f.R(X-a-7,160,X+a+7,175,NOG[5]); vetas(f,X-a-6,161,X+a+6,174,MAD,30,.16); f.txt(t,X-a,165,'3e1e08',None,L3); [f.mul(x,176+j,.7+.1*j) for x in range(X-a-5,X+a+9) for j in range(2)]
    # pabellones largos de los lados, techo de zinc con cumbrera; el de la derecha bota sombra
    def lado(x0,x1,ks,izq):
        yb=830; cum=(x0+x1)//2
        for y in range(150,yb):
            for x in range(x0,x1+1): u=(y-150)%9; t=(.10 if x<cum else .36)+.30*abs(u/9-.4)+(.20 if (x-x0)%44==43 else 0)+(.06 if ((y-150)//9*7+(x-x0)//44*3)%5==0 else 0); f.px(x,y,ramp(ks,t+r(.03)))
        for y in range(150,yb): [f.px(cum-2+q,y,ramp(ks,(.0,.02,.12,.5,.7)[q])) for q in range(5)]; e=x1 if izq else x0; [f.px(e+(-q if izq else q),y,ramp(SAL,.10+.12*q)) for q in range(5)]
        for k in range(4): Y=230+k*130; [f.px(x,y,ramp(['d8f4ff','a8d4e8','78a8c4'],.2+.5*(y-Y)/34+(-.2 if (x+y)%19<4 else 0)+r(.03))) for x in range(cum+14,min(x1-8,cum+46)) for y in range(Y,Y+34)]          # planchas traslucidas
        for x in range(x0,x1+1): [f.px(x,yb+j,ramp(SAL,.08+.10*j+r(.03))) for j in range(7)]
        for y in range(yb+7,yb+84):
            for x in range(x0,x1+1): f.px(x,y,ramp(CRE2,.16+.10*(y-yb)/84+.03*math.sin(x*.06+y*.08)+r(.03)) if y<yb+66 else ramp(SAL,.32+r(.04)))
        oscuro(f,x0,x1,yb+7,12,.52); ventana_abat(f,x0+18,yb+22,38,32,1,izq); ventana_abat(f,x0+76,yb+22,38,32,0,izq+1); [f.mul(x,yb+84+j,.6+.06*j) for x in range(x0,x1+1) for j in range(7)]
    lado(0,RX,ZG,1); lado(W-1-RX,W-1,ZG,0)
    for y in range(YM+8,920):                                   # sombras proyectadas al suelo por los pabellones
        for q in range(46): X=RX+1+q; y<914 and f.mul(X,y,.68 if q<43 else .84)
        for q in range(12): f.mul(W-2-RX-q,y,.72+.02*q)
    # manchas de aceite, demarcacion de estacionamiento del patio de talleres
    for _ in range(16): x,y,R0=random.randint(170,480),random.randint(YM+34,YM+118),random.uniform(5,16); [f.mul(X,Y,.80) for X in range(int(x-R0),int(x+R0)+1) for Y in range(int(y-R0*.5),int(y+R0*.5)+1) if ((X-x)/R0)**2+((Y-y)/(R0*.5))**2<.75+.25*math.sin(X*.6+Y)]
    for x in range(150,714): [f.px(x,YM+150+j,ramp(ORO,.3+r(.2))) for j in (0,1,2) if random.random()>.12]
    # multicancha pintada: franja verde y centro terracota gastados
    cx0,cx1,cy0,cy1=212,652,YM+200,YM+630; mx,my=(cx0+cx1)//2,(cy0+cy1)//2
    G1=['a8d4b0','74ae84','4c8862','346448']; G2=['e8b094','cc8468','a86048','7c4232']
    for y in range(cy0-18,cy1+19):
        for x in range(cx0-18,cx1+19):
            dent=cx0<=x<=cx1 and cy0<=y<=cy1; k=ramp(G1 if dent else G2,.20+.06*math.sin(x*.03+y*.02)+.04*math.sin(x*.11-y*.07)+r(.05)); gast=math.sin(x*.047+2*math.sin(y*.031))+math.sin(y*.061+2*math.sin(x*.027))+.5*math.sin(x*.23+3*math.sin(y*.19))+random.uniform(-.55,.55); f.px(x,y,mez(k,f.P[x,y],.0 if gast<1.55 else .42))
            if (x+20)%96==0 or (y-YM)%88==0: f.mul(x,y,.84)
    def L_(fn,k,g=2,p=.07): [f.px(X+a,Y+b,k) for X,Y in fn for a in range(g) for b in range(g) if random.random()>p]
    rect=lambda a,b,c_,d:[(x,y) for x in range(a,c_+1) for y in (b,d)]+[(x,y) for y in range(b,d+1) for x in (a,c_)]
    circ=lambda x,y,R0,a0=0,a1=360:[(round(x+R0*math.cos(math.radians(a/3))),round(y+R0*math.sin(math.radians(a/3)))) for a in range(a0*3,a1*3)]
    L_(rect(cx0+6,cy0+6,cx1-6,cy1-6),'f8f8f0',3); L_([(x,my) for x in range(cx0+6,cx1-5)],'f8f8f0',3); L_(circ(mx,my,46),'f8f8f0',3)
    for s,yy in ((1,cy0+6),(-1,cy1-6)): L_(circ(mx,yy,112,0 if s>0 else 180,180 if s>0 else 360),'f8f8f0',2); L_(rect(mx-44,min(yy,yy+s*92),mx+44,max(yy,yy+s*92)),'ffd040',2); L_(circ(mx,yy+s*92,30,0 if s>0 else 180,180 if s>0 else 360),'ffd040',2); L_(circ(mx,yy,150,12 if s>0 else 192,168 if s>0 else 348),'ffd040',2)
    L_(rect(cx0+70,cy0+60,cx1-70,cy1-60),'e85040',2,.12)
    # franja de arboles y entrada, abajo
    for bx,R0 in ((70,120),(W-70,120)): 0
    for x0,x1 in ((8,366),(498,W-9)):
        for y in range(924,H-14):
            for x in range(x0,x1): f.px(x,y,ramp(TIE,.30+.08*math.sin(x*.15+y*.2)+r(.10)))
        for x in range(x0,x1): [f.px(x,918+j,ramp(PIED,.08+.12*j+(.3 if x%16==0 else 0)+r(.05))) for j in range(6)]
        for _ in range((x1-x0)): hoja(f,random.randint(x0+3,x1-4),random.randint(930,H-20),random.uniform(-2.6,-.5),random.uniform(5,9),1.6,HOJA[random.randint(0,3):],0,2)
    for y in range(300,H-14): [f.mul(x,y,1) for x in ()]
    bordes(f,CRE2,914,16,SAL[2]); portal(f,W//2,VPU,34); S.fondo(f)
    # ---------------- piezas
    def arco_(frente_):                                         # arco de baby futbol con red y, arriba, el tablero de basquetbol
        g=Fa(132,150,3); by=144; suelo(g,8,124,by-1,5,110)
        tallo(g,66,20,66,by-(40 if frente_ else 4),ACE,0,4); g.G(38,4,94,40,ACE,.02,.15,.15); [g.px(x,y,ROJ[2]) for x in range(38,95) for y in (4,5,39,40)]; [g.px(x,y,ROJ[2]) for y in range(4,41) for x in (38,39,93,94)]; [g.px(x,y,ROJ[2]) for x in range(55,78) for y in (18,33)]; [g.px(x,y,ROJ[2]) for y in range(18,34) for x in (55,77)]
        if frente_:
            [g.px(x,38+j,NAR[1+j]) for x in range(55,78) for j in (0,1,2)]; [g.px(55+q+(j//3 if q<11 else -(j//3)),41+j,'f8f8f8') for q in range(0,23,3) for j in range(14)]; [g.px(x,y,'e0e4e8') for y in (45,50) for x in range(57,76)]
        for x in range(12,121):
            for y in range(84,by-2):
                if (x+y)%7==0 or (x-y)%7==0: g.px(x,y,'f4f6f8' if (x+y)%2 else 'c4ccd4')
        for y in range(80,by): [g.px(x+e,y,ramp(BLN if (y//11)%2 else ROJ,.05+.2*e)) for x in (9,120) for e in range(4)]
        for x in range(9,124): [g.px(x,80+e,ramp(BLN if (x//11)%2 else ROJ,.05+.2*e)) for e in range(4)]
        return g,by,(9,123,8)
    def gradas():                                               # graderia de cemento pintada, tres peldanos
        g=Fa(60,300,3); by=294
        for k,(ks,xa) in enumerate(((CEL2,38),(ORO,20),(ROJ,2))):
            for y in range(4+k*0,by): [g.px(x,y,ramp(ks,.12+.02*(x-xa)+.05*math.sin(y*.07+k)+(.25 if (y-4)%72==0 else 0)+r(.05))) for x in range(xa,xa+13)]; [g.px(x,y,ramp(HOR,.45+.08*(x-xa-13)+r(.04))) for x in range(xa+13,xa+18)]
        [g.px(x,by-4+j,HOR[3+j%2]) for x in range(2,56) for j in range(4)]; return g,by,(2,55,288)
    def auto():
        g=Fa(116,92,3); by=86; suelo(g,10,106,by-2,7,130); auto_frente(g,58,by-2,46,ROJ,1); return g,by,(12,104,26)
    def motor():                                                # motor en soporte con ruedas, para practicar
        g=Fa(70,66,4); by=60; suelo(g,8,60,by-1,4,115); [tallo(g,x,34,x+d,by-4,ROJ,0,3) for x,d in ((16,-4),(50,4))]; g.R(10,by-7,60,by-5,ROJ[3]); [mancha(g,x,by-3,3,3,lambda a:1,NEG) for x in (11,59)]
        mancha(g,34,26,20,15,lambda a:.92+.06*math.sin(a*6),ACE,a=.24); [g.G(18+q*8,8,23+q*8,18,ACE,.1,.4,.3) for q in range(4)]; [g.R(18+q*8,11,23+q*8,11,ACE[4]) for q in range(4)]; mancha(g,53,28,8,8,lambda a:1,NEG,a=.2); mancha(g,53,28,4,4,lambda a:1,ACE); [tallo(g,20+q*8,8,30+q*5,2,ROJ,3) for q in range(3)]; g.G(24,30,42,34,NAR,.3,.2,.2); return g,by,(12,58,12)
    def neumaticos():
        g=Fa(48,58,3); by=52; suelo(g,6,42,by-1,4,115)
        for k in range(4):
            y=42-k*10; mancha(g,24,y+4,17,8,lambda a:1,NEG,a=.35,k=.3); mancha(g,24,y,17,7.4,lambda a:1,NEG,a=.12,k=.3); [g.px(round(24+15*math.cos(math.radians(a))),round(y+6+6*math.sin(math.radians(a))),NEG[4]) for a in range(10,171,9)]
        mancha(g,24,12,8,3.4,lambda a:1,['0e1014','181b21','262b33'],a=.1); return g,by,(8,41,12)
    def banco_t():                                              # meson de trabajo con tornillo y caja de herramientas
        g=Fa(120,72,3); by=66; suelo(g,8,112,by-1,5,120); vetas(g,4,28,115,38,NOG,6,.2); g.R(4,28,115,28,NOG[0]); g.R(4,39,115,40,NOG[5]); [g.G(x,41,x+6,by-1,FV,.3,.3,.2) for x in (8,105)]; g.G(14,52,105,55,FV,.3,.2,.3)
        g.G(76,14,108,28,ROJ,.2,.3,.3); g.R(84,10,100,11,NEG[2]); [g.R(x,11,x,14,NEG[2]) for x in (84,100)]; g.R(76,20,108,20,ROJ[4]); g.G(12,18,34,24,AZU,.2,.3,.3); g.G(18,24,28,29,AZU,.4,.3,.3); g.R(8,20,12,21,ACE[1]); [tallo(g,42+q*9,24,48+q*9,30,ACE,0,2) for q in range(3)]; mancha(g,30,58-9,8,4,lambda a:1,NEG); return g,by,(6,113,18)
    def huerto_():                                              # cajon de cultivo con lechugas y tomates
        g=Fa(110,70,5); by=64; suelo(g,6,104,by-1,5,120)
        for y in range(34,by): [g.px(x,y,ramp(PINO,.24+.10*(x-4)/102+(.30 if (y-34)%10==9 else 0)+.05*math.sin(x*.14+(y//10)*2)+r(.04))) for x in range(4,106)]
        g.G(7,24,102,34,TIE,.3,.1,.2,.1)
        for q in range(5): X=15+q*20; [hoja(g,X,30,math.radians(-180+z*20+random.uniform(-6,6)),random.uniform(8,13),3.6,CLAR if q%2 else HOJA,0,1) for z in range(10)]
        for X in (26,66): tallo(g,X,30,X,4,PINO,0,1); [hoja(g,X,8+z*3,math.radians(random.uniform(-200,20)),9,2.2,HOJA[z%2:]) for z in range(8)]; [mancha(g,X+a,b,3,3,lambda q:1,ROJ,a=.2) for a,b in ((-5,14),(5,18),(-3,23))]
        g.R(4,33,105,34,PINO[0]); return g,by,(4,105,22)
    def carretilla():
        g=Fa(78,46,3); by=40; suelo(g,10,66,by-1,4,115); mancha(g,60,32,8,8,lambda a:1,NEG,a=.2); mancha(g,60,32,3,3,lambda a:1,ACE); tallo(g,56,30,6,16,NAR,0,3); tallo(g,24,24,20,by-1,ACE,0,3)
        for y in range(10,28): t=(y-10)/18; [g.px(x,y,ramp(VPU,.20+.3*(x-24)/40+.2*t+r(.04))) for x in range(round(22+t*10),round(68-t*12))]
        mancha(g,45,10,21,6,lambda a:.92+.08*math.sin(a*5),TIE,a=.2); [hoja(g,38+q*5,8,math.radians(-140+q*22),9,2,HOJA[q%2:]) for q in range(4)]; return g,by,(18,66,12)
    def bicis():                                                # bicicletero con tres bicicletas
        g=Fa(104,58,3); by=52; suelo(g,8,96,by-1,4,105)
        for q,ks in enumerate((ROJ,AZU,LIM)):
            X=14+q*28
            for cx in (X,X+26): [g.px(round(cx+10*math.cos(math.radians(a))),round(by-12+11*math.sin(math.radians(a))),NEG[1 if a%2 else 2]) for a in range(0,360,3)]; [tallo(g,cx,by-12,cx+8*math.cos(a),by-12+9*math.sin(a),ACE[1:]) for a in (.4,1.5,2.6,3.7,4.8,5.9)]
            for a in ((X,by-12,X+9,by-27),(X+9,by-27,X+22,by-27),(X+9,by-27,X+13,by-12),(X+13,by-12,X+22,by-27),(X,by-12,X+13,by-12),(X+26,by-12,X+21,by-33)): tallo(g,*a,ks,0,2)
            g.R(X+5,by-31,X+13,by-30,NEG[2]); tallo(g,X+17,by-35,X+24,by-33,NEG,0,2)
        return g,by,(4,98,10)
    def pelota():
        g=Fa(18,18,3); suelo(g,4,12,13,3,110); mancha(g,8,8,6,6,lambda a:1,BLA,a=.05,k=.35); [g.px(8+a,8+b,NEG[2]) for a,b in ((0,0),(1,0),(0,1),(-4,-1),(-4,0),(4,-2),(4,-1),(-1,4),(0,4),(0,-4),(1,-4))]; return g,14,None
    for n,t in (('arco_norte',arco_(1)),('arco_sur',arco_(0)),('gradas',gradas()),('auto',auto()),('motor',motor()),('neumaticos',neumaticos()),('banco',banco_t()),('huerto',huerto_()),('carretilla',carretilla()),('bicis',bicis()),('pelota',pelota()),('arbol',arbol_fino(4,HOJA,170,None,170)),('arbol2',arbol_fino(11,CLAR,156,None,160)),('basureros',basurero3()),('escano',banca_plaza())): S.pieza(n,t)
    S.pon('arco_norte',mx-66,cy0+10); S.pon('arco_sur',mx-66,cy1+12); S.pon('gradas',W-RX-62,cy0+370); S.pon('auto',150,YM+112); S.pon('neumaticos',270,YM+54); S.pon('motor',322,YM+112); S.pon('banco',400,YM+122) if 0 else S.pon('banco',506,YM+136)
    S.pon('huerto',600,YM+66); S.pon('huerto',530,YM+124) if 0 else None; S.pon('carretilla',646,YM+136); S.pon('bicis',150,cy1-20) if 0 else None; S.pon('pelota',mx+40,my+30)
    S.pon('arbol',60,952); S.pon('arbol2',176,922) if 0 else S.pon('arbol2',190,954); S.pon('arbol',W-230,952); S.pon('arbol2',W-350,914) if 0 else None; S.pon('bicis',W-330,H-34+0) if 0 else None; S.pon('basureros',268,910); S.pon('escano',552,912)
    S.gente('profesor_taller',300,YM+72)
    S.muro(0,0,W,YM+6); S.muro(0,0,RX+2,916); S.muro(W-2-RX,0,W,916); S.muro(0,920,366,H); S.muro(498,920,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H)
    S.ent=(W//2,H-40); S.sal=(0,0,0,0); S.escalera(W//2,H-16,'liceo_despertar','Volver al patio',(W//2,H-44),26,'cancha','cancha')
    S.punto('profesor',300,YM+92,'Primero se escucha el motor. Después se le echa la culpa a la batería.','Hablar',36); S.punto('auto',208,YM+126,'El auto del director. Entró por un ruidito en marzo.','Mirar'); S.punto('huerto',655,YM+80,'Los de Agropecuaria cosechan las lechugas. A veces alguien las cosecha antes.','Mirar'); S.punto('cancha',mx,my-20,'La cancha interna: baby fútbol, básquetbol y todas las discusiones del recreo.','Mirar',34); S.guarda(Q+'40_liceo_cancha.png')
GRE_=['e8a070','cc7848','a4562e','78381a','4c200c']
def auto_frente(f,cx,by,w,ks,capo=0):                            # auto visto de frente; w = medio ancho; capo levantado muestra el motor
    e=w/46
    for s in (-1,1): mancha(f,cx+s*w*.76,by-9*e,10*e,10*e,lambda a:1-.05*math.cos(a*4),NEG,a=.25)
    for y in range(round(by-66*e),round(by-34*e)):               # cabina
        t=(y-by+66*e)/(32*e); q=w*(.60+.24*t**.8); 
        for x in range(round(cx-q),round(cx+q)+1): u=abs(x-cx)/q; f.px(x,y,ramp(ks,.10+.25*(x-cx+q)/(2*q)+r(.03)) if u>.88 or t<.14 else ramp(['d0ecf8','7ea4b8','3e5a6c','223440'],.20+.55*t+(-.22 if (x-cx+(y-by))%(round(30*e)+1)<5*e else 0)+r(.03)))
    for y in range(round(by-36*e),round(by-6*e)):                # cuerpo
        t=(y-by+36*e)/(30*e); q=w*(1-.10*(1-t)**2-.05*t**3); [f.px(x,y,ramp(ks,.14+.24*(x-cx+q)/(2*q)+.26*t+.05*math.sin((x-cx)*.12/e)+(-.10 if t<.12 else 0)+r(.03))) for x in range(round(cx-q),round(cx+q)+1)]
    for s in (-1,1): mancha(f,cx+s*w*.68,by-24*e,9*e,6*e,lambda a:1,['ffffff','fff4c0','e8d080','a89048'],a=.08); mancha(f,cx+s*w*.86,by-24*e,3*e,4*e,lambda a:1,NAR)
    f.G(round(cx-w*.40),round(by-28*e),round(cx+w*.40),round(by-19*e),NEG,.35,.2,.3); [f.R(round(cx-w*.40),round(by-28*e+q*3*e),round(cx+w*.40),round(by-28*e+q*3*e),ACE[2]) for q in range(4)]
    f.G(round(cx-w*.94),round(by-15*e),round(cx+w*.94),round(by-8*e),ACE,.3,.3,.4); f.G(round(cx-12*e),round(by-15*e),round(cx+12*e),round(by-9*e),BLA,.05,.2,.2)
    if capo:                                                     # capo abierto, apoyado en su varilla
        for y in range(round(by-86*e),round(by-44*e)): t=(y-by+86*e)/(42*e); q=w*(.70+.20*t); [f.px(x,y,ramp(ks,.42+.20*(x-cx+q)/(2*q)-.10*t+(.25 if abs(x-cx)>q-2 or y<by-84*e else 0)+(.12 if abs(abs(x-cx)-q*.5)<1.5 else 0)+r(.03))) for x in range(round(cx-q),round(cx+q)+1)]
        f.G(round(cx-w*.84),round(by-46*e),round(cx+w*.84),round(by-34*e),NEG,.45,.2,.2); mancha(f,cx-8,by-42*e,15,6,lambda a:.95+.06*math.sin(a*5),ACE,a=.3); f.G(round(cx+14),round(by-46*e),round(cx+30),round(by-37*e),NEG,.2,.2,.3); f.R(round(cx+16),round(by-48*e),round(cx+18),round(by-47*e),ROJ[1]); f.R(round(cx+25),round(by-48*e),round(cx+27),round(by-47*e),ACE[0]); [tallo(f,cx-22+q*8,by-44*e,cx+6+q*4,by-47*e,(ROJ,AZU,ORO)[q],4) for q in range(3)]; linea(f,round(cx+w*.7),round(by-74*e),round(cx+w*.74),round(by-40*e),ACE[1],2)
if __name__=='__main__':
    import sys; [globals()[n]() for n in (sys.argv[1:] or ('corredor','sala','cancha'))]
