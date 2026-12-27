# Cancha techada del Liceo El Despertar, fiel a la foto del dueño: techo de zinc con vigas verdes, pilares turquesa con cruces,
# muro lila con podio y bongos, pabellon rosado de dos pisos detras, tablero gris, mural de colores y cerros. El patio de talleres es otro mapa.
import re
import liceo2
from liceo2 import *
TUR=['c8fff0','7cd8cc','46a8a4','2c7c80','1a5258','0c3036']; VIG=['c8f8c8','84d494','54ac6c','34804e','1e5636','0e3420']; ZIN=['fbfaf4','cfcabc','a8a294','847e72','625c52','443f38']; ROSP=['fff4ee','fbe2da','eec6c0','d4a29e','a87876','704c4e']; LILA=['ecdcec','cdb2d0','ab8cb2','886a92','644a6e','422e4a']; CRUZ=['ecdcd4','c4aaa2','987c76','6a5450']; TERC=['ffd0a0','f0a068','cc7444','98502c','5e2e18']
def follaje(f,cx,cy,rx,ry,ks,n,lim=9999):
    for q in range(n):
        a,b=random.uniform(0,2*math.pi),random.random()**.6; x,y=cx+rx*b*math.cos(a),cy+ry*b*math.sin(a)
        if y<lim: hoja(f,x,y,random.uniform(-2.7,-.4),random.uniform(8,13),2.7,ks[max(0,min(2,round(1+(y-cy)/ry*1.1+(x-cx)/rx*.5+random.uniform(-.5,.5)))):],0,2)
def cancha_techada():
    W,H,YM,EV=1024,768,318,118; random.seed(77); S=Salon('liceo_cancha','Liceo El Despertar: la cancha techada',W,H); f=Fa(W,H,77); vista(f,250,330)
    CX=[404,556,708,860,1008]; AN=16
    # arboles y reja del fondo
    for cx,cy,rx,ry,ks in ((470,226,60,30,HOJA),(590,236,46,20,CLAR),(690,222,66,34,CLAR),(800,234,52,22,HOJA),(910,214,72,40,CLAR),(990,232,50,26,HOJA)): follaje(f,cx,cy,rx,ry,ks,round(rx*ry*.16),252)
    for y in range(206,254):
        for x in range(396,W):
            if (x+y)%8==0 or (x-y)%8==0: f.px(x,y,mez(f.P[x,y],(214,232,226),.62))
    f.R(396,204,W-1,205,VIG[1]); [f.G(x,200,x+3,254,VIG,.2,.3,.2) for x in range(440,W,76)]
    # sauce de la izquierda
    follaje(f,20,196,58,64,['f0f0a0','ccd468','98a840','647a2c','384a1a'],420)
    for y in range(236,YM):                                     # muro crema amarillo al costado
        for x in range(0,60): f.px(x,y,ramp(['fffbd8','f4eeb0','dcd284','b0a45c','7c7240'],.14+.30*(y-236)/82+.06*math.sin(x*.2+y*.1)+r(.04)))
    f.R(0,234,60,235,'fffbd8'); follaje(f,16,240,40,26,['f0f0a0','ccd468','98a840','647a2c','384a1a'],120)
    # pabellon rosado de dos pisos con hastial y galeria abierta
    x0,x1,pk,ey=44,338,196,170
    for x in range(x0-8,x1+9):
        top=round(128+(abs(x-pk)/((x1-x0)/2))*(ey-128))
        for y in range(top,YM): (x0<=x<=x1) and f.px(x,y,ramp(ROSP,.10+.16*(x-x0)/(x1-x0)+.05*math.sin(x*.05+y*.04)+(.10 if y>228 else 0)+r(.025)))
        [f.px(x,top-3+j,ramp(['fffaf4','f0dcd2','c89c94','8a605c'],.1+.22*j)) for j in range(4)]; [x0<=x<=x1 and f.mul(x,top+1+j,.80+.05*j) for j in range(4)]
    f.R(x0,224,x1,227,ROSP[0]); f.R(x0,228,x1,229,ROSP[4])
    def galeria(gx0,gx1,gy0,gy1):                               # pasillo abierto en fuga: cielo raso, puertas y baranda
        for y in range(gy0,gy1+1):
            for x in range(gx0,gx1+1):
                t=(x-gx0)/(gx1-gx0); c0=gy0+7+(1-t)*0+t*9; b0=gy1-4-t*8
                f.px(x,y,ramp(['c8b8b0','8e7e7c','5e5254','3a3236'],.2+.5*t+r(.03)) if y<c0 else ramp(['b0a69c','7c746e','4c4644'],.2+.5*t+r(.04)) if y>b0 else ramp(['fbf0c0','e0cc84','ac9654','6e5e36'],.10+.55*t+r(.03)))
        for q in range(4):
            a=gx0+6+q*14-q*q; w=8-q; t=(a-gx0)/(gx1-gx0); y0=round(gy0+12+t*9); [f.px(x,y,ramp(['a8c4c8','4c6a74','20343c'],.2+.6*(y-y0)/(gy1-6-t*8-y0)+r(.05))) for x in range(a,a+w) for y in range(y0,round(gy1-6-t*8))]
        f.R(gx0-2,gy0-2,gx1+2,gy0-1,ROSP[0]); [f.mul(x,gy0+j,.6+.08*j) for x in range(gx0,gx1+1) for j in range(5)]; f.R(gx0-2,gy1+1,gx1+2,gy1+2,ROSP[4])
    galeria(64,126,176,214); [f.R(x,199,x+1,214,BLN[1]) for x in range(66,126,7)]; f.R(64,197,126,199,BLN[0]); f.R(64,200,126,200,BLN[4])
    galeria(64,126,244,YM-2); f.G(92,244,97,YM-1,ROSP,.1,.4,.1)
    [f.px(x,y,ROSP[4]) for x in range(206,214) for y in range(190,196)]
    for x in range(x1+1,404):                                   # ala baja de la derecha con alero
        y0=round(206+(x-x1)*.22); [f.px(x,y,ramp(ROSP,.02+.3*(y-y0)/14+r(.03))) for y in range(y0,y0+12)]; [f.px(x,y,ramp(ROSP,.30+.10*math.sin(x*.1)+(.25 if y<y0+17 else 0)+r(.03))) for y in range(y0+12,YM)]
    [f.R(x,226,x+1,YM,ROSP[0]) for x in (352,376,398)]
    # tablero gris de basquetbol, detras del muro
    tallo(f,262,206,262,258,ACE,0,4); f.G(228,172,298,214,['dcdcd8','b4b6b4','8c9090','626868'],.12,.3,.25); [f.px(x,y,'52585a') for x in range(228,299) for y in (172,214)]; [f.px(x,y,'52585a') for y in range(172,215) for x in (228,298)]
    [f.R(a,b,c_,d,'2c3032') for a,b,c_,d in ((250,190,276,191),(250,207,276,208),(250,190,251,208),(275,190,276,208))]; [f.px(x,212+j,NAR[1+j]) for x in range(252,275) for j in (0,1,2)]; [f.px(253+q+j//4*(1 if q<11 else -1),215+j,'f0f0ec') for q in range(0,22,3) for j in range(12)]
    # muro lila del escenario, con el tramo salmon del borde
    for y in range(254,YM):
        for x in range(138,404): f.px(x,y,ramp(SAL if x<172 else LILA,.16+.24*(y-254)/64+.05*math.sin(x*.045+y*.05)+.03*math.sin(x*.21)+r(.03)))
    f.R(136,251,403,253,LILA[0]); f.R(136,254,403,255,LILA[4]); f.R(171,254,172,YM-1,LILA[4]); [f.mul(x,YM-6+j,.94-.04*j) for x in range(138,404) for j in range(6)]
    for y in range(238,YM):                                     # porton de malla celeste a la izquierda del muro
        for x in range(4,60): ((x+y)%7==0 or (x-y)%7==0) and f.px(x,y,mez(f.P[x,y],(170,226,222),.7))
    [f.G(x,234,x+3,YM-1,TUR,.2,.3,.2) for x in (2,30,58)]; f.R(2,234,61,236,TUR[1]); f.R(2,YM-5,61,YM-3,TUR[2])
    # pendon azul del liceo
    f.R(352,256,394,257,NEG[2]); [f.px(x,y,ramp(['4a6cc0','28469c','182e70','0e1c48'],.18+.25*(y-258)/54+.12*math.sin(x*.35)+r(.03))) for x in range(354,393) for y in range(258,313)]; mancha(f,373,292,13,12,lambda a:.80+.20*abs(math.sin(a*6)),['fff8c0','ffd84a','f0a020','b86c10'],a=.1); mancha(f,373,292,4,6,lambda a:.9+.1*math.sin(a*3),['20346c','14224c','0a1430']); [tallo(f,373,289,373+d,282,['20346c','14224c'],0,2) for d in (-7,7)]; f.txt('LICEO',373-f.ancho('LICEO',L3)//2,263,'ffffff',None,L3); f.R(354,274,392,274,'ffd84a')
    # mural de colores
    MU=250
    for y in range(MU,YM):
        for x in range(CX[0],W):
            v=(y-MU)/(YM-MU); o=math.sin(x*.045+2.2*math.sin(y*.05))+math.sin(x*.11-y*.09); f.px(x,y,ramp(['9adcf0','4ca8dc','2c74c0','284c98','20306c'],.18+.42*v+.13*o+r(.035)))
    def flor(cx,cy,R0,ks,n=7): [mancha(f,cx+R0*.62*math.cos(q/n*2*math.pi+.3),cy+R0*.62*math.sin(q/n*2*math.pi+.3),R0*.46,R0*.40,lambda a:.92+.08*math.sin(a*3),ks,a=.2) for q in range(n)]; mancha(f,cx,cy,R0*.34,R0*.34,lambda a:1,ORO,a=.2)
    for x in range(CX[0],W):                                    # cerros y ola pintados
        a=296-9*math.sin(x*.028)-5*math.sin(x*.071); [f.px(x,y,ramp(['f8b060','e07838','a84828','6c2c24'],.15+.5*(y-a)/(YM-a)+.14*math.sin(x*.2+y*.3)+r(.05))) for y in range(round(a),YM)]
        b=304-5*math.sin(x*.05+2); [f.px(x,y,ramp(['b8ec80','6cc054','388a44','1e5434'],.2+.5*(y-b)/(YM-b)+r(.06))) for y in range(round(b),YM)]
    flor(446,282,17,['ff9ad0','e8489c','a82870','641444']); flor(520,292,14,['ffe08a','f8b030','d07818','8a4a10']); flor(618,290,15,['ff9a8a','f04838','b82420','6c1014']); flor(806,290,15,['d8a8ff','a060e0','6c38a8','3e1c6c'])
    mancha(f,588,266,12,11,lambda a:.82+.18*abs(math.sin(a*5)),['fff8c0','ffd040','f09020','b05c10'],a=.08)
    for q,(cx,cy) in enumerate(((482,270),(780,264),(900,264))): [mancha(f,cx+s*6,cy,7,4.6,lambda a:.88+.12*math.cos(a*2),(['ffffff','d8f4ff','9accec'],['ffd8a0','f8a040','c06818'],['ffffff','ffe0f0','f0a0c8'])[q],a=.15) for s in (-1,1)]; tallo(f,cx,cy-4,cx,cy+5,NOG,0,2)     # mariposas
    def cara_m(cx,cy,rx,ry,ks,pelo):                            # rostro pintado: pelo, cara, ojo grande, nariz y boca
        mancha(f,cx+4,cy+2,rx*1.28,ry*1.16,lambda a:.92+.10*math.sin(a*4+1),pelo,a=.25); mancha(f,cx,cy+3,rx,ry,lambda a:.96-.08*math.sin(a),ks,a=.18,k=.36)
        for s in (-1,1): X=cx+s*rx*.40; mancha(f,X,cy-1,rx*.24,ry*.13,lambda a:.86+.14*math.cos(a*2),['ffffff','f0f4f4','c8d0d4'],a=.05); mancha(f,X,cy-1,rx*.10,ry*.12,lambda a:1,['6a3a1c','3a1c0c','180a04'],a=.2); f.px(round(X)-1,round(cy)-2,'ffffff'); [f.px(round(X+q),round(cy-ry*.22-2*math.cos(q/(rx*.24)*1.3)),pelo[-1]) for q in range(-round(rx*.28),round(rx*.28)+1)]
        [f.px(round(cx+q*.25),round(cy+q),ks[-2]) for q in range(0,round(ry*.32))]; mancha(f,cx,cy+ry*.58,rx*.28,ry*.10,lambda a:.9+.1*math.cos(a*2),['ff9a8a','d84a44','98262a'],a=.15)
    flor(900,294,13,['b8f0ff','50c0e8','2478b0','143c64']); cara_m(954,286,25,27,TERC,['6a3418','40200e','241006']); cara_m(752,291,17,19,['ffe0c0','f0b488','c8805c','8a5038'],['4a4a58','2a2a36','14141c']); cara_m(672,291,17,19,['d8946a','b06c44','80482c','4e2a1a'],['5a3018','381c0c','1c0c04'])
    f.R(CX[0],MU-3,W-1,MU-1,HOR[0]); f.R(CX[0],MU,W-1,MU+1,HOR[4]); [f.mul(x,YM-5+j,.94-.04*j) for x in range(CX[0],W) for j in range(5)]
    # suelo de hormigon a la sombra del techo
    for y in range(YM,H):
        for x in range(W): u,v=(x+20)%96,(y-YM)%88; h=(((x+20)//96)*13+((y-YM)//88)*7)%9*.013; f.px(x,y,ramp(HOR,.12+h+.04*math.sin(x*.02-y*.016)+(.30 if u==0 or v==0 else -.05 if u==1 or v==1 else 0)+r(.045)))
    cx0,cx1,cy0,cy1=432,972,YM+92,H-74; mx,my=(cx0+cx1)//2,(cy0+cy1)//2
    G1=['a8d4b0','74ae84','4c8862','346448']; G2=['e8b094','cc8468','a86048','7c4232']
    for y in range(cy0-14,cy1+15):
        for x in range(cx0-14,cx1+15):
            dent=cx0<=x<=cx1 and cy0<=y<=cy1; k=ramp(G1 if dent else G2,.20+.06*math.sin(x*.03+y*.02)+.04*math.sin(x*.11-y*.07)+r(.05)); g_=math.sin(x*.047+2*math.sin(y*.031))+math.sin(y*.061+2*math.sin(x*.027))+.5*math.sin(x*.23+3*math.sin(y*.19))+random.uniform(-.55,.55); f.px(x,y,mez(k,f.P[x,y],.0 if g_<1.55 else .42)); ((x+20)%96==0 or (y-YM)%88==0) and f.mul(x,y,.84)
    def L_(fn,k,g=2,p=.07): [f.px(X+a,Y+b,k) for X,Y in fn for a in range(g) for b in range(g) if random.random()>p]
    rect=lambda a,b,c_,d:[(x,y) for x in range(a,c_+1) for y in (b,d)]+[(x,y) for y in range(b,d+1) for x in (a,c_)]
    circ=lambda x,y,R0,a0=0,a1=360:[(round(x+R0*math.cos(math.radians(a/3))),round(y+R0*math.sin(math.radians(a/3)))) for a in range(a0*3,a1*3)]
    L_(rect(cx0+6,cy0+6,cx1-6,cy1-6),'f8f8f0',3); L_([(mx,y) for y in range(cy0+6,cy1-5)],'f8f8f0',3); L_(circ(mx,my,40),'f8f8f0',3)
    for s,xx in ((1,cx0+6),(-1,cx1-6)):
        rg=(-90,90) if s>0 else (90,270); L_(circ(xx,my,86,*rg),'f8f8f0',2); L_(rect(min(xx,xx+s*84),my-38,max(xx,xx+s*84),my+38),'ffd040',2); L_(circ(xx+s*84,my,26,*rg),'ffd040',2); L_(circ(xx,my,122,rg[0]+4,rg[1]-4),'ffd040',2)
    # luz: sombra general del techo, con el sol que entra entre los pilares y las cruces
    for y in range(YM,H):
        for x in range(W):
            d=y-YM; k=.80
            if d<132:
                X=x-d*.55; v=d/132
                for i in range(4):
                    a,b=CX[i]+AN,CX[i+1]
                    if a<X<b and x>404+d*.4: g=b-a; q=(X-a)/g; k=1.10 if abs(q-v)>.028 and abs(q-1+v)>.028 else .86
            elif (x-y*.55)%152<5 or (x-y*.55+60)%152<3: k=.90
            f.mul(x,y,k if k<1 else (1.13,1.09,.99))
    # techo: planchas de zinc vistas por debajo, vigas verdes en abanico y costaneras
    for y in range(EV+1):
        t=(EV-y)/EV; s=1+.62*t; 
        for x in range(W):
            u=512+(x-512)/s; q=u%11; f.px(x,y,ramp(ZIN,(.02 if q<2.6 else .30+.030*(q-2.6)+(.14 if q>9.6 else 0))+.20*(1-t)+.05*math.sin(u*.03+t*4)+(.05 if int(u//11)%5==0 else 0)+r(.03)))
    for z,g in ((.0,5),(.20,3),(.46,4),(.78,5)):
        Y=round(EV-z*EV); [f.px(x,Y+j,ramp(VIG,.12+.6*j/g+(.12 if x%97<3 else 0)+r(.04))) for x in range(W) for j in range(g)]; [f.mul(x,Y+g+j,.62+.14*j) for x in range(W) for j in range(3) if Y+g+j<EV]
    for cx in [100,252]+[q+AN//2 for q in CX]:                  # vigas maestras: perfil I con brillo, sombra y oxido
        for y in range(EV+1):
            t=(EV-y)/EV; s=1+.62*t; X=512+(cx-512)*s; w=7*s
            for e in range(-round(w),round(w)+1): u=(e+w)/(2*w); f.px(round(X+e),y,'a8683c' if random.random()<.012 else ramp(VIG,(.04 if u<.12 else .30 if u<.24 else .16+.12*u if u<.76 else .62 if u<.88 else .42)+r(.03)))
            [f.mul(round(X+w+1+j),y,.66+.10*j) for j in range(3)]
    # viga del alero
    for y in range(EV,EV+15): [f.px(x,y,ramp(VIG,(.05,.12,.42,.20,.18,.20,.22,.24,.26,.30,.55,.34,.14,.40,.70)[y-EV]+(.05 if (x//152)%2 else 0)+r(.025)) if random.random()>.004 else 'a8683c') for x in range(W)]
    [f.mul(x,EV+15+j,.70+.07*j) for x in range(W) for j in range(4)]
    # cruces y pilares
    for i in range(4):
        a,b=CX[i]+AN,CX[i+1]
        for (xa,ya,xb,yb) in ((a,EV+22,b,246),(b,EV+22,a,246)):
            for q in range(0,(b-a)*2+1): t=q/((b-a)*2); X,Y=xa+(xb-xa)*t,ya+(yb-ya)*t; [f.px(round(X),round(Y)+j,CRUZ[(0,1,1,2,3)[j]]) for j in range(5)]
    for x in CX:
        for y in range(EV+13,YM+3):
            for e in range(AN): f.px(x+e,y,ramp(TUR,(.05,.10,.30,.52,.20,.16,.16,.18,.20,.22,.24,.50,.34,.40,.62,.80)[e]+.10*(y-EV)/200+r(.025)) if random.random()>.003 else 'a86a44')
        for q in range(22): w=round(20*(1-q/22)**1.5); [f.px(X,EV+14+q,ramp(TUR,.26+.3*(X-x+w)/(AN+2*w)+r(.03))) for X in list(range(x-w,x))+list(range(x+AN,x+AN+w)) if 0<=X<W]
        f.G(x-5,YM-3,x+AN+4,YM+3,TUR,.3,.2,.3); [f.px(x+q,YM-1,ACE[0]) for q in (-3,AN+2)]; [f.mul(X,YM+4+j,.6+.1*j) for X in range(x-4,x+AN+7) for j in range(4)]; [f.px(x+6+q,268+q%2,BLN[0]) for q in range(4)]
    f.G(CX[0]-22,196,CX[0]-5,226,NEG,.2,.3,.3); [f.px(X,Y,NEG[1]) for X in range(CX[0]-20,CX[0]-6) for Y in range(199,224) if (X+Y)%3==0]; f.R(CX[0]-5,208,CX[0]-1,211,ACE[2])     # parlante
    # borde de adelante: canaleta y pie de los pilares cortados
    for y in range(H-52,H-46): [f.px(x,y,ramp(ACE,.35+(.4 if x%6<2 else 0)+.06*(y-H+52))) for x in range(8,W-8)]
    for x in [92,244]+CX[:4]:
        if abs(x+8-W//2)<60 or abs(x+8-900)<60: continue
        for y in range(H-66,H-16): [f.px(x+e,y,ramp(TUR,(.05,.10,.30,.52,.20,.16,.16,.18,.20,.22,.24,.50,.34,.40,.62,.80)[e]+r(.025)) if y>H-60 else ramp(TUR,.04+.05*(y-H+66)+(.5 if 4<=e<=11 and y in(H-64,H-63) else 0))) for e in range(AN)]
    bordes(f,CRE2,YM+4,16,TUR[2]); portal(f,W//2,TUR,34); portal(f,900,TUR,34); tallado(f,816,H-44,['TALLERES'],60) if 0 else None; S.fondo(f)
    # ---------------- piezas
    def silla_l(blanca=0,seed=3):                               # silla escolar de respaldo de terciado y fierro burdeo, vista de atras
        g=Fa(36,50,seed); by=45; suelo(g,6,30,by-1,3,105); ks=BLN if blanca else ['ffd89a','eeb468','cc8c42','946028','5a3614']; FB=['9a5a5a','5e2a30','3a161c','200a0e'] if not blanca else ACE
        [tallo(g,a,20,b,by-1,FB,0,3) for a,b in ((9,6),(27,30))]; [tallo(g,a,28,b,by-5,FB[1:],0,2) for a,b in ((12,12),(24,24))]; g.G(7,26,29,30,ks,.45,.2,.2)
        for y in range(4,22):
            for x in range(3,34):
                u,v=abs(x-18)/15,abs(y-13)/9
                if u**5+v**5<=1: g.px(x,y,ramp(ks,.14+.16*(x-3)/30+.12*(y-4)/18+.06*math.sin(y*1.1+math.sin(x*.3)*1.4)+(.35 if u**5+v**5>.72 and (x>18 or y>14) else 0)+r(.03)))
        [g.px(round(18+8*math.cos(math.radians(a))),round(21+8*math.sin(math.radians(a))),FB[1]) for a in range(180,361,4)]; [g.px(round(18+8*math.cos(math.radians(a))),round(22+8*math.sin(math.radians(a))),FB[2]) for a in range(180,361,4)]; [g.R(x,21,x+1,27,FB[1]) for x in (10,25)]
        return g,by,(6,30,8)
    def podio():
        g=Fa(60,72,4); by=66; suelo(g,8,54,by-1,5,120); ks=['f0b070','c88440','9a5a28','683818','3a1c0a']
        for y in range(18,by): t=(y-18)/48; [g.px(x,y,ramp(ks,.18+.20*(x-10)/40+.08*math.sin(y*.5+math.sin(x*.2)*2)+(.3 if x in (11,49) or y in (24,60) else 0)+r(.03))) for x in range(10,51)]
        for y in range(8,19): w=22+(y-8)*.3; [g.px(x,y,ramp(ks,.04+.03*(y-8)+.10*(x-8)/44+r(.02))) for x in range(round(30-w),round(30+w)+1)]
        g.R(8,19,52,20,ks[4]); g.G(18,9,40,15,BLA,.05,.1,.1); [g.R(20,y,37,y,'8a94a0') for y in (11,13)]; tallo(g,46,14,38,2,NEG,2,2); mancha(g,37,2,3,2.4,lambda a:1,NEG); mancha(g,30,42,9,9,lambda a:.84+.16*abs(math.sin(a*5)),ORO,a=.2); return g,by,(10,50,14)
    def bongos():                                               # dos tumbas de madera sobre su soporte
        g=Fa(62,58,5); by=52
        for cx in (17,44):
            suelo(g,cx-11,cx+11,by-1,4,115)
            for y in range(12,by): t=(y-12)/(by-12); w=11+3.4*math.sin(t*math.pi*.9)-3*t; [g.px(round(cx+e),y,ramp(['ffe0a0','e8b060','c08438','845420','4a2c0e'],.12+.30*(e+w)/(2*w)+(.18 if round(e)%5==0 else 0)+(.4 if y in(24,25,40,41) else 0)+r(.03))) for e in range(-round(w),round(w)+1)]
            mancha(g,cx,12,11.5,4.6,lambda a:1,['fffdf0','f4ead0','d8c8a0'],a=.08,k=.2); [g.px(round(cx+12*math.cos(math.radians(a))),round(13+5*math.sin(math.radians(a))),ACE[1 if a<90 else 3]) for a in range(0,181,4)]; [g.R(cx+d,15,cx+d,22,ACE[1]) for d in (-9,-3,4,9)]
        return g,by,(6,55,10)
    def bandera():                                              # bandera en su asta, con flecos
        g=Fa(58,124,6); by=118; suelo(g,8,30,by-1,3,115); mancha(g,18,by-3,11,4,lambda a:1,NOG,a=.2); tallo(g,18,8,18,by-5,['f0d8a0','c8a060','8a6430'],0,3); mancha(g,18,6,3,4,lambda a:.9+.1*math.sin(a*4),ORO,a=.1)
        for y in range(12,74):
            w=30-7*math.sin((y-12)/62*math.pi)+3*math.sin(y*.21)
            for e in range(int(w)):
                p=.16+.30*abs(math.sin(e*.34+y*.03)); j=y-12+e*.10; k=(['5a88e0','2c58b8','18387c'] if e<15 else ['ffffff','eceef0','b8c0c8']) if j<30 else ['ff8078','dc2c30','981820']; g.px(20+e,y,ramp(k,p+.15*(y-12)/62+r(.03)))
        [g.px(27+a,26+b,'ffffff') for a,b in ((0,-4),(0,-3),(-1,-2),(0,-2),(1,-2),*[(q,-1) for q in range(-4,5)],*[(q,0) for q in range(-3,4)],(-2,1),(-1,1),(0,1),(1,1),(2,1),(-2,2),(2,2),(-3,3),(3,3))]; return g,by,(10,26,8)
    def aro(m):                                                 # arco de baby futbol y tablero de basquetbol, vistos de costado
        g=Fa(96,176,3); by=168; X=(lambda x:x) if m>0 else (lambda x:95-x); gx=34; D=86; HH=52
        suelo(g,min(X(10),X(gx)),max(X(10),X(gx)),by-2,4,90); suelo(g,min(X(6),X(16)),max(X(6),X(16)),by-D//2,4,110)
        for j in range(0,D):                                    # red
            for h in range(0,HH): x=gx-22+12*h/HH; y=by-D+j-h; ((j+h)%7==0 or (j-h)%7==0) and g.px(X(round(x)),round(y),'eef2f4' if (j+h)%2 else 'c0c8d0')
        for h in range(0,HH,1):
            w=22-12*h/HH; [g.px(X(round(gx-w*q/8)),by-h,'dfe4e8') for q in range(9) if (h+q*3)%7==0]
        for y in range(by-D-HH,by-HH): [g.px(X(gx+e),y,ramp(BLN if (y//11)%2 else ROJ,.05+.2*e)) for e in range(4)]
        for yb in (by-D,by): [g.px(X(gx+e),y,ramp(BLN if (y//11)%2 else ROJ,.05+.2*e)) for y in range(yb-HH,yb) for e in range(4)]
        my_=by-D//2; tallo(g,X(12),my_-120,X(12),my_,ACE,0,5); tallo(g,X(12),my_-112,X(50),my_-104,ACE,0,3); tallo(g,X(12),my_-92,X(48),my_-100,ACE,0,2)
        for y in range(-22,23): [g.px(X(50+e),my_-108+y+round(e*.0),ramp(['f8f8f4','d0d2d0','9a9e9e','686e6e'],.1+.18*e+(.4 if abs(y)>20 else 0))) for e in range(5)]
        [g.px(X(56+q),my_-94+j,NAR[1+j]) for q in range(18) for j in (0,1,2)]; [g.px(X(57+q+(j//4)*(1 if q<9 else -1)),my_-91+j,'f8f8f8') for q in range(0,17,3) for j in range(13)]
        return g,by,(min(X(8),X(gx+3)),max(X(8),X(gx+3)),D)
    def fierros():                                              # maquina azul de ejercicios junto al mural
        g=Fa(92,108,4); by=100; suelo(g,8,84,by-1,5,110); Z=['a8d0ff','4c84ec','2450c0','142e80','0a1848']
        [tallo(g,x,10,x,by-1,Z,0,4) for x in (10,46,80)]; [tallo(g,a,b,c_,d,Z,0,4) for a,b,c_,d in ((10,10,80,10),(10,44,46,44),(46,30,80,30))]; [tallo(g,46,y,80,y,Z,0,2) for y in (46,60,74)]; tallo(g,10,62,28,62,Z,0,3); mancha(g,28,72,15,5,lambda a:.92+.08*math.cos(a*2),NEG,a=.2); tallo(g,28,76,28,by-2,Z,0,4); [tallo(g,x,10,x-6,24,Z,0,2) for x in (24,36)]; [mancha(g,x,by-2,5,2.4,lambda a:1,NEG) for x in (11,47,81)]; return g,by,(8,84,14)
    for n,t in (('silla',silla_l()),('silla_blanca',silla_l(1)),('podio',podio()),('bongos',bongos()),('bandera',bandera()),('aro_izq',aro(1)),('aro_der',aro(-1)),('fierros',fierros()),('escano',banca_plaza()),('basureros',basurero3())): S.pieza(n,t)
    pel=Fa(18,18,3); suelo(pel,4,12,13,3,110); mancha(pel,8,8,6,6,lambda a:1,['ffc890','f08838','b85418','6c2c0c'],a=.12,k=.4); [pel.px(8,y,'3a1808') for y in range(3,14)]; [pel.px(x,8,'3a1808') for x in range(3,14)]; [pel.px(8+s*(5-round(abs(y-8)**1.4*.4)),y,'3a1808') for y in range(4,13) for s in (-1,1)]; S.pieza('pelota',(pel,14,None))
    S.pon('podio',300,YM+34); S.pon('bongos',164,YM+26); S.pon('bandera',66,YM+30)
    for fi in range(4):
        for co in range(6):
            if (fi,co) in ((2,1),(3,4)): continue
            S.pon('silla_blanca' if (fi,co) in ((1,4),(3,1)) else 'silla',34+co*56+(6 if fi%2 else 0)+((fi*7+co*5)%5-2),YM+142+fi*62)
    S.pon('aro_izq',cx0-34,my+50); S.pon('aro_der',cx1-60,my+50); S.pon('pelota',mx+34,my+28); S.pon('fierros',774,YM+34); S.pon('escano',560,YM+34); S.pon('basureros',922,YM+32) if 0 else None
    S.gente('inspector',330,YM+8); S.gente('profesora',118,YM+58)
    S.muro(0,0,W,YM+6); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,872,H); S.muro(928,H-18,W,H); [S.muro(x-2,H-70,x+AN+2,H) for x in [92,244]+CX[:4] if not(abs(x+8-W//2)<60 or abs(x+8-900)<60)]
    S.ent=(W//2,H-40); S.sal=(0,0,0,0); S.escalera(W//2,H-16,'liceo_despertar','Volver al patio',(W//2,H-44),26,'cancha','cancha'); S.escalera(900,H-16,'liceo_talleres','Ir a los talleres',(900,H-44),26,'patio2','cancha')
    S.punto('inspector',330,YM+48,'Probando, probando... ¿Se escucha atrás? Los de atrás dicen que no, así que se escucha.','Hablar',34); S.punto('mural',860,YM+22,'El mural lo pintaron entre todos los cursos. Cada flor tiene un autor secreto.','Mirar',34); S.punto('bongos',196,YM+40,'Los tambores del acto. El que los toca sin permiso termina tocándolos en el acto.','Mirar'); S.punto('cancha',mx,my-10,'La cancha techada: baby fútbol, básquetbol, actos y todas las discusiones del recreo.','Mirar',34)
    S.guarda(Q+'40_liceo_cancha.png')
# ---- patio de talleres: el mismo dibujo de antes, sin la cancha descubierta
src=open(__file__.replace('liceo_cancha.py','liceo2.py'),encoding='utf-8').read(); a=src.index('def cancha():'); b=src.index("GRE_=["); T=src[a:b]
T=T.replace('def cancha():','def talleres():').replace("W,H=864,968; S=Salon('liceo_cancha','Liceo El Despertar: cancha y talleres'","W,H=864,640; S=Salon('liceo_talleres','Liceo El Despertar: patio de talleres'")
i=T.index('    # multicancha pintada'); j=T.index('    # franja de arboles y entrada'); T=T[:i]+T[j:]
for x,y in (('yb=830','yb=502'),('for k in range(4): Y=230+k*130','for k in range(2): Y=230+k*130'),('range(YM+8,920)','range(YM+8,592)'),('y<914 and','y<586 and'),('range(924,H-14)','range(596,H-14)'),('f.px(x,918+j','f.px(x,590+j'),('random.randint(930,H-20)','random.randint(602,H-20)'),('bordes(f,CRE2,914','bordes(f,CRE2,586'),("S.pon('arco_norte',mx-66,cy0+10); S.pon('arco_sur',mx-66,cy1+12); S.pon('gradas',W-RX-62,cy0+370); ",''),("S.pon('pelota',mx+40,my+30)","S.pon('neumaticos',420,YM+226); S.pon('bicis',596,YM+276)"),("S.pon('bicis',150,cy1-20) if 0 else None;",''),("S.pon('arbol',60,952)","S.pon('arbol',60,624)"),("S.pon('arbol2',190,954)","S.pon('arbol2',190,626)"),("S.pon('arbol',W-230,952)","S.pon('arbol',W-230,624)"),("S.pon('basureros',268,910)","S.pon('basureros',190,YM+214)"),("S.pon('escano',552,912)","S.pon('escano',280,YM+232)"),('S.muro(0,0,RX+2,916); S.muro(W-2-RX,0,W,916); S.muro(0,920,366,H); S.muro(498,920,W,H)','S.muro(0,0,RX+2,588); S.muro(W-2-RX,0,W,588); S.muro(0,592,366,H); S.muro(498,592,W,H)'),("S.escalera(W//2,H-16,'liceo_despertar','Volver al patio',(W//2,H-44),26,'cancha','cancha')","S.escalera(W//2,H-16,'liceo_cancha','Volver a la cancha',(W//2,H-44),26,'cancha','patio2')"),("S.guarda(Q+'40_liceo_cancha.png')","S.guarda(Q+'40_liceo_talleres.png')")):
    assert x in T,x; T=T.replace(x,y)
T=re.sub(r"S\.punto\('cancha',mx.*?,34\); ",'',T); exec(T)
if __name__=='__main__':
    import sys; [globals()[n]() for n in (sys.argv[1:] or ('cancha_techada','talleres'))]
