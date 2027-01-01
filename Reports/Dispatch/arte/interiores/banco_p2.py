# Banco Patito, segundo piso: los ejecutivos. Afuera se ve de dos pisos, con ventanales de cortina clara y baranda de listones; por dentro no hay fotos de arriba:
# se arma con los mismos colores de la sala de cajas (azul, oro, crema y travertino).
from liceo2 import *
from piezas_fotos import tablones
AZB=['8ab4e8','3f78c8','2558a4','173f80','0f2c5e','0a1c3e']; TRAV=['f6e8cf','e8d3b0','d6bb92','bd9d74','96795a','6e5640']; ALF=['8ea4c4','6c84aa','526a90','3e5476','2c3e5a','1e2c42']; CUE=['6a94d0','3a66ac','26498a','183264','0e2042','081430']
LG=Image.open('Assets/_Projet/Resources/UI/Phone/logo_banco_patito.png').convert('RGBA')
def p2():
    random.seed(21); W,H,YM=704,448,140; S=Salon('banco_patito_p2','Banco Patito: segundo piso',W,H); f=Fa(W,H,21)
    # alfombra azul grisacea de pelo corto con pintas de oro y guarda
    for y in range(YM,H-15):
        for x in range(8,W-8):
            t=.34+.06*math.sin(x*.018+y*.03)+.05*math.sin(x*1.7+y*.6)*math.sin(y*1.9)+r(.05); u,v=(x-8)%44,(y-YM+(22 if ((x-8)//44)%2 else 0))%44; d=abs(u-22)+abs(v-22)
            e=min(x-8,W-9-x,y-YM,H-16-y); f.px(x,y,ramp(ORO,.45+r(.12)) if d<3 or 10<=e<12 else ramp(ALF,t+(.16 if d in(6,7) else 0)+(.22 if e<10 else 0)))
    # muro: crema arriba, friso de nogal con tableros, cornisa y filete dorado
    for y in range(8,YM):
        for x in range(8,W-8):
            if y<84: f.px(x,y,ramp(CRE,.10+.12*(x-8)/W+.10*(y-8)/76+.025*math.sin(x*.05+y*.04)+r(.022)))
            else:
                u=(x-8)%58; v=y-90; e=min(u-4,53-u,v,39-v); f.px(x,y,ramp(NOG,.30+.12*math.sin(y*.42+1.6*math.sin(x*.05+y*.03))*.5+.10*(x-8)/W+(.30 if u in(0,57) else 0)+(-.18 if e==0 and (u<30 or v<20) else .26 if e==0 else -.06 if e>4 else 0)+r(.03)))
    for x in range(8,W-8): [f.px(x,80+j,ramp(ORO,(.05,.3,.55,.8)[j])) for j in range(4)]; [f.px(x,YM-8+j,ramp(NOG,.45+.06*j)) for j in range(8)]; [f.px(x,8+j,ramp(CRE,.02+.13*j)) for j in range(6)]; f.px(x,14,ORO[2])
    [f.px(x,y,ramp(AZB,.35+.06*y+r(.02))) for x in range(W) for y in range(8)]; oscuro(f,8,W-9,15,10,.74); [f.mul(x,84+j,.70+.07*j) for x in range(8,W-8) for j in range(4)]
    # escala que baja a las cajas
    ex,ez=24,92; f.R(ex-6,34,ez+6,YM-1,ORO[3]); f.G(ex-5,35,ez+5,YM-1,TRAV,.10,.3,.3)
    for y in range(40,YM):
        for x in range(ex,ez+1): f.px(x,y,ramp(['7a6e66','4c443e','302a28','1a1716'],.15+.42*(y-40)/100+.18*abs((x-ex)/(ez-ex)-.5)+r(.04)))
    for q in range(7): y=YM-7-q*9; a=ex+3+q*3; f.G(a,y,ez-3-q*3,y+3,TRAV,.02+.09*q,.1,.2); f.R(a,y+2,ez-3-q*3,y+2,ORO[2]); f.G(a,y+4,ez-3-q*3,y+7,TRAV,.45+.06*q,.1,.1)
    for s_,x0 in ((1,ex+1),(-1,ez-1)): linea(f,x0,YM-34,x0+s_*21,YM-86,ORO[1],2); [linea(f,x0+s_*q*4,YM-32-q*9,x0+s_*q*4,YM-3-q*9,NEG[1]) for q in range(6)]
    f.R(ex+6,22,ez-6,34,AZB[5]); f.G(ex+7,23,ez-7,33,AZB,.35,.2,.3); f.txt('CAJAS',(ex+ez)//2-f.ancho('CAJAS',L3)//2,26,'ffd75a',None,L3)
    # retrato del fundador en marco dorado con luz de galeria
    cx=352; f.G(cx-34,20,cx+34,78,ORO,.10,.35,.35); [f.px(x,y,ramp(ORO,.55+.35*math.sin(x*.9)*math.sin(y*.9))) for x in range(cx-32,cx+33) for y in range(22,77) if min(x-cx+32,cx+32-x,y-22,76-y)<4]
    for y in range(26,73):
        for x in range(cx-28,cx+29): d=math.hypot((x-cx)/30,(y-48)/26); f.px(x,y,ramp(['5a3a2a','3c2418','24140c','140a06'],.10+.6*d+r(.05)))
    im=LG.resize((40,40),Image.LANCZOS).load()
    for j in range(40):
        for i in range(40): p=im[i,j]; math.hypot(i-19.5,j-19.5)<15.4 and p[3]>127 and f.px(cx-20+i,28+j,mez(p[:3]+(255,),(120,80,40,255),.12))
    f.G(cx-28,79,cx+28,89,ORO,.10,.2,.3); f.R(cx-28,89,cx+28,89,ORO[4]); f.txt('EL FUNDADOR',cx-f.ancho('EL FUNDADOR',L3)//2,82,'3a1a06',None,L3); f.R(cx-14,16,cx+14,18,ORO[2]); [f.mul(x,y,1.10) for x in range(cx-30,cx+31) for y in range(19,60) if abs(x-cx)<10+(y-19)*.7]
    # ventanales con visillo claro
    for x0 in (128,214,436,612):
        w=60; f.R(x0-4,24,x0+w+4,92,NEG[2]); f.R(x0-4,24,x0+w+4,24,NEG[0])
        for y in range(27,90):
            for x in range(x0-1,x0+w+2): f.px(x,y,ramp(['8ccaf0','c4e6f8','e8f4f4'],(y-27)/40) if y<66+5*math.sin(x*.07)+2*math.sin(x*.21) else ramp(['d8a880','b07c58','7c5438'],.2+.3*math.sin(x*.11+1)**2+r(.06)) if y<78 else ramp(HOJA,.35+r(.2)))
        f.R(x0+w//2-1,26,x0+w//2,91,NEG[2]); f.R(x0-1,52,x0+w+1,53,NEG[2])
        for s in (0,1):                                         # visillo: tela translucida en pliegues
            for x in range(17): X=x0-2+x if s==0 else x0+w+2-x; [f.px(X,y,mez(f.P[X,y],ramp(['ffffff','f0ece0','ccc4b2'],.15+.45*abs(math.sin(x*.62+y*.012))+r(.03)),.80)) for y in range(27,92-(x%5==0))]
        f.R(x0-10,20,x0+w+10,22,ORO[2]); f.R(x0-10,20,x0+w+10,20,ORO[0]); [mancha(f,x,21,3,3,lambda a:1,ORO,a=.1) for x in (x0-11,x0+w+11)]; f.R(x0-6,92,x0+w+6,95,TRAV[1]); f.R(x0-6,96,x0+w+6,96,TRAV[4])
    # tablero de metas: barras que suben
    x0,x1=520,596; f.R(x0-3,24,x1+3,76,ORO[3]); f.G(x0,27,x1,73,AZB,.42,.25,.25); f.txt('SU META',(x0+x1)//2-f.ancho('SU META',L3)//2,30,'ffd75a',None,L3)
    for q in range(6): h=6+q*5; X=x0+8+q*10; f.G(X,70-h,X+7,70,ORO if q==5 else BLA,.10,.3,.3)
    linea(f,x0+9,58,x0+62,38,VER[0]); linea(f,x0+62,38,x0+56,38,VER[0]); linea(f,x0+62,38,x0+61,44,VER[0]); f.R(x0+4,71,x1-4,71,BLA[2])
    for cx in (158,244,466,642):
        for y in range(YM+10,YM+130):
            for x in range(8,W-8): u=x+(y-YM)*.42-cx; abs(u)<25 and abs(u)>1.4 and f.mul(x,y,(1.13,1.11,1.03))
    [f.mul(x,YM+j,.58+.05*j) for x in range(8,W-8) for j in range(8)]
    # alfombra redonda con el escudo
    CX,CY=352,300
    for y in range(CY-48,CY+49):
        for x in range(CX-84,CX+85):
            d=math.hypot((x-CX)/80,(y-CY)/45); 1<d<1.05 and f.mul(x,y,.7)
            if d<=1: f.px(x,y,ramp(ORO,.40+r(.12)) if d>.95 or .80<d<.84 else ramp(AZB,(.62 if d>.84 else .48)+.10*math.sin(x*1.5+y*.8)+r(.05)))
    im=LG.resize((96,56),Image.LANCZOS).load(); [f.px(CX-48+i,CY-28+j,mez(im[i,j][:3]+(255,),f.P[CX-48+i,CY-28+j],.20)) for i in range(96) for j in range(56) if im[i,j][3]>127 and math.hypot((i-47.5)/48,(j-27.5)/28)<.97]
    bordes(f,AZB[1:],0,16,ORO[2])
    for a,b in ((40,212),(268,436),(492,664)):                  # ventanal del balcon visto desde arriba, con la baranda de listones afuera
        f.R(a,H-15,b,H-1,NEG[2]); f.G(a+2,H-13,b-2,H-7,['eaf6fb','c4e2ee','9cc6da'],.1,.2,.3); [f.R(x,H-15,x+1,H-6,NEG[1]) for x in range(a,b,34)]; [f.R(a+2,H-5+q*2,b-2,H-5+q*2,NEG[0]) for q in range(2)]
    S.fondo(f)
    def escritorio(n):                                          # escritorio de ejecutivo: nogal, cubierta de cuero, computador y placa
        g=Fa(136,92,n+3); by=86; suelo(g,8,126,by-1,6,125)
        mancha(g,67,20,17,19,lambda a:1-.05*math.cos(4*a),CUE,a=.16); mancha(g,67,18,11,12,lambda a:1-.05*math.cos(4*a),CUE[1:],a=.10); [g.px(67+a,18+b,CUE[4]) for a,b in ((-5,-4),(5,-4),(0,1),(-5,6),(5,6))]
        vetas(g,3,36,131,50,NOG,8,.10); g.R(3,36,131,36,NOG[0]); g.R(3,51,131,53,NOG[4]); g.R(3,51,131,51,ORO[2]); g.G(30,38,104,48,VER[2:]+['102818'],.4,.2,.3); g.R(30,38,104,38,ORO[2])
        for y in range(54,by):
            for x in range(8,127): u=(x-8)%40; v=y-54; e=min(u-3,36-u,v-3,by-57-v); g.px(x,y,ramp(NOG,.28+.13*(x-8)/118+.10*v/32+.05*math.sin(y*.5+x*.04)+(-.14 if e==0 and v<12 else .24 if e==0 else 0)+(.3 if u==0 else 0)+r(.03)))
        [mancha(g,28+q*40,70,3,2.2,lambda a:1,ORO,a=.1) for q in range(3)]
        if n==0: g.G(78,16,108,38,NEG,.2,.3,.3); g.G(80,18,106,35,AZB,.1,.4,.4); g.R(89,39,97,42,NEG[2]); [g.R(83,21+q*3,90+q*4,21+q*3,'cfe8ff') for q in range(4)]
        elif n==1: g.G(24,18,54,40,NEG,.2,.3,.3); g.G(26,20,52,37,AZB,.1,.4,.4); g.R(35,41,43,44,NEG[2]); [g.G(29+q*6,34-q*4,32+q*6,36,ORO,.1,.3,.3) for q in range(4)]
        else: tallo(g,100,38,100,20,ORO,0,3); mancha(g,100,17,13,7,lambda a:1+(.15 if math.sin(a)>.4 else 0),VER[1:],a=.12); mancha(g,100,39,8,3,lambda a:1,ORO,a=.2); g.G(30,30,56,42,NEG,.2,.4,.3); g.R(32,32,54,38,AZB[1])
        x=(20,84,62)[n]; g.G(x,41,x+20,47,BLA,.03,.2,.2); [g.R(x+2,42+q*2,x+14-q*3,42+q*2,GRI_[3]) for q in range(3)]; linea(g,x+17,46,x+23,40,AZB[3]); x=(56,100,20)[n]; g.G(x,42,x+22,48,ORO,.1,.3,.3); g.R(x+4,45,x+18,45,NOG[4]); return g,by,(8,126,30)
    def biombo():                                               # panel de vidrio esmerilado entre escritorios
        g=Fa(18,96,4); by=90; suelo(g,3,14,by-1,3,110)
        for y in range(4,by): [g.px(5+i,y,ramp(['f4fbff','cfe4ee','a0c0d0','7898ac'],.14+.10*i+(.12 if y>44 else 0)+(-.14 if (y+i*3)%29<5 else 0)+r(.03))) for i in range(7)]
        g.R(4,2,12,4,MET[1]); g.R(4,by-6,12,by,MET[3]); g.R(4,2,4,by,MET[2]); g.R(12,2,12,by,MET[4]); g.R(5,42,11,46,AZB[2]); g.R(5,47,11,47,ORO[1]); return g,by,(4,13,40)
    def ovalada():                                              # mesa de reuniones con carpetas y jarra
        g=Fa(150,86,5); by=78; suelo(g,24,126,by-3,7,125); [mancha(g,x,66,8,12,lambda a:1-.05*math.cos(4*a),NOG[1:],a=.3) for x in (48,102)]
        for y in range(8,62):
            for x in range(3,148):
                d=((x-75)/71)**2+((y-32)/21)**2; e=((x-75)/71)**2+((y-39)/21)**2
                if d<=1: g.px(x,y,ramp(NOG,.10+.14*(x-4)/142+.08*math.sin(y*.8+1.4*math.sin(x*.05))+(-.10 if d>.95 and y<32 else .22 if d>.95 else 0)+(-.12 if (x+y*2)%97<9 else 0)+r(.03)))
                elif e<=1: g.px(x,y,ramp(NOG,.72+.15*(x-4)/142+r(.03)))
        for q,(x,y) in enumerate(((26,24),(58,16),(92,16),(108,34),(66,40),(30,38))): g.G(x,y,x+15,y+9,(BLA,AZB,BLA,ORO,BLA,AZB)[q],.08,.2,.2); g.R(x+3,y+3,x+11,y+3,GRI_[2] if q%2==0 else ORO[1]); g.R(x+3,y+5,x+9,y+5,GRI_[2] if q%2==0 else ORO[1])
        for y in range(20,38): w=4-abs(y-32)*.06; [g.px(round(84+e),y,ramp(['f4fcff','c4e6f4','84bcd8'],.2+.09*(e+w)+(.2 if y>27 else 0))) for e in range(-5,6) if abs(e)<=w]
        [g.px(round(89+3*math.cos(math.radians(a))),round(28+4*math.sin(math.radians(a))),'a8d4e8') for a in range(-80,81,14)]; [vaso(g,x,y,'c4e6f4') for x,y in ((74,36),(98,31))]; return g,by,(22,128,26)
    def estatua():                                              # el pato de oro en su pedestal de travertino
        g=Fa(60,104,6); by=98; suelo(g,8,52,by-1,6,130)
        for y in range(56,by): a=0 if 62<y<by-7 else 4; [g.px(x,y,ramp(TRAV,.12+.38*(x-14)/32+.05*math.sin(y*.5+math.sin(x*.4)*2)+(.25 if y in(62,by-7) else 0)+r(.03))) for x in range(14-a,47+a)]
        g.G(19,72,41,84,ORO,.15,.3,.3); g.R(22,76,38,76,NOG[4]); g.R(22,79,34,79,NOG[4])
        mancha(g,31,44,19,12,lambda a:1+.10*math.cos(a+2.6)+.05*math.sin(3*a),ORO,a=.16); mancha(g,47,34,6,5,lambda a:.8+.35*abs(math.cos(a-.6)),ORO,a=.3); mancha(g,22,24,11,10.5,lambda a:1,ORO,a=.12); mancha(g,9,28,7,3.4,lambda a:1+.12*math.cos(a),NAR,a=.12); mancha(g,34,43,10,6.4,lambda a:1+.16*math.sin(a*2),ORO[1:],a=.3)
        g.R(12,19,30,20,NEG[3]); g.G(13,19,19,24,NEG,.4,.3,.3); g.G(22,19,29,24,NEG,.4,.3,.3); [g.px(x,20,'9fc4e8') for x in (14,15,23,24)]; [g.px(x,y,'ffffff') for x,y in ((27,15),(28,16),(24,36),(25,36),(40,39))]; return g,by,(10,50,18)
    def dispensador():
        g=Fa(34,78,3); by=72; suelo(g,5,28,by-1,4,115); g.G(7,30,27,by,BLA,.08,.3,.4)
        for y in range(4,30): w=9.5 if 8<y<26 else 5+(4 if y>=26 else 0)*0+(y-4)*.9 if y<=8 else 7; [g.px(round(17+e),y,ramp(['e8faff','a4dcf4','5cb0dc','307cac'],.12+.045*(e+w)+(.14 if y%7==0 else 0)+r(.03))) for e in range(-10,11) if abs(e)<=w]
        g.R(11,38,23,48,NEG[2]); g.R(13,40,15,43,AZU[1]); g.R(19,40,21,43,ROJ[1]); g.R(11,49,23,50,MET[3]); return g,by,(6,28,10)
    def estante():                                              # mueble bajo de carpetas con trofeo
        g=Fa(118,70,7); by=64; suelo(g,6,110,by-1,4,120); g.G(5,22,111,by,NOG,.22,.2,.25); vetas(g,3,18,113,22,NOG,6,.05); g.R(3,23,113,23,ORO[3])
        for c0 in (9,61):
            g.R(c0,27,c0+46,57,NOG[5]); x=c0+2
            while x<c0+42: w=random.choice((4,5,6)); k=random.choice((AZB,ORO,BLA,ROJ,AZB)); h=random.randint(20,27); g.G(x,57-h,x+w-1,57,k,.2,.4,.2); g.R(x+1,60-h,x+w-2,62-h,'ffffff'); x+=w+(random.random()<.1)*4
        mancha(g,30,8,6,6,lambda a:1,ORO,a=.1); g.R(29,13,31,16,ORO[2]); g.R(25,16,35,18,NOG[3]); g.G(80,8,98,18,BLA,.1,.3,.3); g.G(82,10,96,16,CEL2,.2,.3,.3); return g,by,(5,111,18)
    for n in range(3): S.pieza(f'escritorio{n}',escritorio(n))
    for n,t in (('visita',silla_tapiz(CUE,'norte',ACE)),('visita_sur',silla_tapiz(CUE,'sur',ACE)),('biombo',biombo()),('mesa',ovalada()),('estatua',estatua()),('agua',dispensador()),('estante',estante()),('sofa',sofa(CUE,84)),('monstera',monstera(4,.9,HOJA,AZB[1:])),('gomero',gomero(6,104)),('cinta',cinta(5,BLA))): S.pieza(n,t)
    for q in range(3): x=126+q*160; S.pon(f'escritorio{q}',x-10,YM+88); S.pon('visita',x+4,YM+124); S.pon('visita',x+66,YM+124)
    S.pon('biombo',262,YM+86); S.pon('biombo',422,YM+86)
    S.pon('estante',578,YM+14); S.pon('mesa',500,H-64); [S.pon('visita_sur',x,H-122) for x in (520,556,592)]; [S.pon('visita',x,H-28) for x in (520,556,592)]
    S.pon('estatua',322,H-26); S.pon('agua',108,YM+14); S.pon('sofa',112,H-100); S.pon('monstera',10,H-96); S.pon('gomero',592,YM+100); S.pon('cinta',14,H-24); S.pon('cinta',446,H-24)
    S.gente('ejecutiva_plazos',183,YM+44); S.gente('ejecutivo_prestamos',343,YM+44); S.gente('gerente_banco',503,YM+44)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W,H); S.ent=(58,YM+40); S.sal=(0,0,0,0)
    S.escalera(58,YM+12,'banco_patito','Bajar a las cajas',(58,YM+38),28,'escala','escala')
    S.punto('plazos',198,YM+126,'@abrir_ejecutivos','Hablar de ahorro a plazo',34); S.punto('prestamos',358,YM+126,'@abrir_ejecutivos','Hablar de un préstamo',34); S.punto('gerente',518,YM+126,'Reviso su caso personalmente. Está en el cerro de papeles, abajito.','Hablar',34)
    S.punto('estatua',352,H-60,'El pato fundador, en oro. Bueno... pintado de oro.','Mirar'); S.punto('retrato',430,YM+18,'El fundador empezó con una moneda y un par de lentes de sol.','Mirar',24); S.guarda(Q+'21_banco_patito_p2.png')
if __name__=='__main__': p2()
