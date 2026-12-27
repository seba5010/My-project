# Teatro Municipal: escenario con telon rojo, focos en puente de fierro, piano y platea. 20 x 13 casillas.
from salon import *
S=Salon('teatro_municipal','Teatro Municipal',640,416); W,H=S.W,S.H
TEL=['ff6a5a','dc2f36','ad1826','7c0f1e','4e0816','2c040c']; MAR=['a8483a','84302a','631f20','451418','2a0a10']; TAB=['d99a5e','b8743f','93572c','6e3e1e','4a2812']; ALF=['c03040','98202e','701420','4a0c16','2e060e']
CRM=['f3e6c8','ded0ae','c2b28c','9f8e6a','78694c']; TER=['b87a5a','96583e','743e2c','53291e','361812']; NOC=['2c3350','1d2238','131728','0b0e1a','06070e']
YS=150                                                          # borde del escenario
def fondo():
    f=Fa(W,H,51)
    # platea: ceramica oscura con alfombra roja al medio
    for y in range(YS,H-14):
        for x in range(8,W-8):
            u,v=(x-8)%24,(y-YS)%24; random.seed((x-8)//24*77+(y-YS)//24*13); k=random.uniform(-.06,.06); random.seed(x*7919+y*104729)
            f.px(x,y,ramp(TER,.30+k+.14*(y-YS)/250+(.30 if u==0 or v==0 else -.07 if u==1 or v==1 else 0)+r(.03)))
    for y in range(YS+22,H-14):
        for x in range(284,357):
            b=min(x-284,356-x); f.px(x,y,ramp(ALF,.30+r(.06)+.10*((x+y)%2)+.12*(y-YS)/250) if b>4 else c(ORO[2] if b==3 else ORO[3] if b==2 else ALF[3]))
    # muros laterales del salon: crema con friso, zocalo burdeo
    f.G(8,16,631,104,CRM,.22,.22,.22,.014); f.G(8,105,631,YS-1,MAR,.20,.25,.25,.02)
    for x in range(8,632):
        for j,k in enumerate((.02,.3,.6)): f.px(x,103+j,ramp(ORO,k))
        for j in range(5): f.px(x,YS-5+j,ramp(MAR,.5+.1*j))
        for j in range(8): f.px(x,8+j,ramp(CRM,.05+.11*j))
        for j in range(8): f.mul(x,YS+j,.6+.05*j)
    for x in range(8,632,12):                                    # molduras del zocalo
        for y in range(112,143): f.mul(x,y,.78); f.mul(x+1,y,1.12)
    oscuro(f,8,631,16,10,.6)
    def paisaje(x0,x1):                                          # lienzo pintado con el valle, sin escudos ni marcas
        f.R(x0,30,x1,98,ORO[3]); f.R(x0,30,x1,30,ORO[1]); f.R(x0+2,32,x1-2,96,'2a1c14')
        for y in range(33,96):
            for x in range(x0+3,x1-2):
                a=52+7*math.sin(x/7)+4*math.sin(x/3.1+1); b=68+5*math.sin(x/9+2)
                k=ramp(['f7b86a','f6d9a0','cfe2e6'],(y-33)/30) if y<a else ramp(['b07a8a','7c5670','573a56'],(y-a)/22+r(.05)) if y<b else ramp(['a8c05a','6c9440','3c6a30','244a26'],(y-b)/28+.2*((x+y//3)%6<2)+r(.05)); f.px(x,y,k)
        disco(f,(x0+x1)//2+6,44,5,5,lambda x,y,d:'fff2c0'); [f.mul(x1+1,y,.7) for y in range(32,99)]; [f.mul(x,99,.7) for x in range(x0+2,x1+2)]
    paisaje(30,74); paisaje(566,610)
    # caja del escenario: fondo negro azulado con degradado de luz
    X0,X1=118,522
    for y in range(22,112):
        for x in range(X0,X1):
            t=.50+r(.02)
            for lx,kk in ((210,.30),(320,.42),(430,.30)):
                d=((x-lx)/80)**2+((y-104)/66)**2
                if d<1: t-=kk*(1-d)
            f.px(x,y,ramp(NOC,t))
    for x in range(X0,X1):                                       # pliegues del telon de fondo
        for y in range(22,108): f.mul(x,y,1+.10*math.sin(x/4.1)+.05*math.sin(x/1.9+y/40))
    # tablas del escenario
    vetas(f,X0-10,104,X1+9,138,TAB,7,.20,1,.30,96)
    for lx in (210,320,430):
        for y in range(104,139):
            for x in range(lx-62,lx+63):
                d=((x-lx)/62)**2+((y-122)/15)**2
                if d<1: f.mul(x,y,(1+.42*(1-d),1+.38*(1-d),1+.22*(1-d)))
    oscuro(f,X0-10,X1+9,104,8,.45)
    # frente del escenario: friso tallado y muro blanco
    for x in range(X0-26,X1+27):
        for j,k in enumerate((.02,.10,.5)): f.px(x,139+j,ramp(TAB,k))
        for y in range(142,155):
            q=.34+.10*(y-142)/12+r(.02); s2=(x%12,(y-142)); q+=.28*(1 if (abs(s2[0]-6)+abs(s2[1]-6))in(4,5) else 0)-.18*(1 if abs(s2[0]-6)+abs(s2[1]-6)==3 else 0); f.px(x,y,ramp(TAB,q))
        f.px(x,155,TAB[4]); f.px(x,156,ORO[2]); f.px(x,157,ORO[4])
        for y in range(158,170): f.px(x,y,ramp(BLA,.22+.03*(y-158)+.1*(x-X0)/400+r(.015)))
        for j in range(3): f.px(x,170+j,ramp(MAR,.4+.2*j))
        for j in range(9): f.mul(x,173+j,.55+.05*j)
    grande(f,'TEATRO MUNICIPAL',320-f.ancho('TEATRO MUNICIPAL')//2,145,ORO[:3],'3a2010',L5,1)
    # embocadura: pilares y dintel rojo oscuro con filete dorado
    for x0,x1 in ((X0-26,X0-1),(X1,X1+25)):
        for y in range(16,139):
            for x in range(x0,x1+1):
                q=(x-x0)/25; f.px(x,y,ramp(MAR,.14+.5*q+.06*math.sin(q*18)+r(.02)))
            for q in (3,22): f.px(x0+q,y,ORO[2]); f.px(x0+q+1,y,ORO[4])
        f.G(x0-2,130,x1+2,138,MAR,.1,.4,.4); f.R(x0-2,130,x1+2,130,ORO[1]); f.R(x0-2,16,x1+2,22,MAR[1]); f.R(x0-2,22,x1+2,22,ORO[2])
    for x in range(X0-28,X1+28):
        for y in range(8,24): f.px(x,y,ramp(MAR,.12+.045*(y-8)+r(.02)))
        f.px(x,8,ORO[0]); f.px(x,9,ORO[3]); f.px(x,22,ORO[1]); f.px(x,23,ORO[4])
    # telon: festones arriba y cortinas recogidas a los lados
    def tela(x,y,plg,t0=.30): f.px(x,y,ramp(TEL,t0+.20*math.sin(plg)+.10*math.sin(plg*2.3+1)+r(.015)))
    for n in range(3):
        a=X0+n*(X1-X0)/3; b=a+(X1-X0)/3
        for x in range(int(a),int(b)+1):
            u=(x-a)/(b-a); cae=24+30*max(0,math.sin(math.pi*u))**.8*(1.0 if n!=1 else 1.12)
            for y in range(24,int(cae)+1):
                w=(y-24)/max(1,cae-24); tela(x,y,(w*3.4+.4)*3.1+abs(u-.5)*3.6,.26+.16*w)
            f.px(x,int(cae),ORO[1]); f.px(x,int(cae)+1,ORO[2]); f.px(x,int(cae)+2,ORO[3] if x%2 else ORO[1]); 
            if x%2: f.px(x,int(cae)+3,ORO[3])
            for j in range(4,9): f.mul(x,int(cae)+j,.62+.07*(j-4))
        for q in ((a,b) if n==2 else (a,)):
            q=int(q); [f.px(x,y,ramp(ORO,.1+.2*(x-q+2)+.03*(y-24))) for y in range(24,30) for x in range(q-2,q+3)]
    for lado in (0,1):
        for y in range(30,132):
            w=54-30*abs(math.sin(math.pi*min(1,max(0,(y-30)/72))*.5))**1.2 if y<96 else 25+7*((y-96)/36)**.7
            for i in range(int(w)+1):
                x=X0+i if not lado else X1-1-i; plg=i/w*13+(.3 if lado else 0)+y/60; tela(x,y,plg,.34+.16*(i/w)*(1 if not lado else -.2)+(.10 if lado else 0))
            e=X0+int(w) if not lado else X1-1-int(w); f.px(e,y,TEL[5]); f.mul(e+(1 if not lado else -1),y,.7); f.mul(e+(2 if not lado else -2),y,.82)
        for i in range(-1,29):                                   # amarra dorada y flecos
            x=X0+i if not lado else X1-1-i; y=94+int(3*math.sin(i/9)); f.px(x,y,ORO[0]); f.px(x,y+1,ORO[2]); f.px(x,y+2,ORO[4])
        for i in range(33):
            x=X0+i if not lado else X1-1-i; [f.px(x,132+j,ramp(ORO,.1+.18*j+(.3 if i%2 else 0))) for j in range(5)]
        x=X0+27 if not lado else X1-28; f.R(x-1,97,x+1,99,ORO[1]); [f.R(x-1+q,100,x-1+q,107,ORO[1+q]) for q in range(3)]
    # puente de focos: reticulado metalico
    for x in range(X0-44,X1+44):
        for y,k in ((2,1),(3,3),(11,2),(12,4)): f.px(x,y,MET[k])
        q=(x-74)%16; yy=4+(q if q<8 else 15-q); f.px(x,yy,MET[1]); f.px(x,yy+1,MET[4])
    for x0 in (X0-44,X1+30):
        for y in range(2,YS+16):
            for i,k in ((0,0),(1,3),(12,2),(13,4)): f.px(x0+i,y,MET[k])
            q=(y-2)%22; xx=x0+2+(q if q<11 else 21-q); f.px(min(xx,x0+11),y,MET[1]); f.px(min(xx+1,x0+11),y,MET[4])
        for y in range(2,YS+16,22): f.R(x0,y,x0+13,y,MET[1]); f.R(x0,y+1,x0+13,y+1,MET[4])
        for y in range(YS+8,YS+19):                              # base con huincha de seguridad
            for x in range(x0-3,x0+17): f.px(x,y,ramp(ORO,.25+.02*(y-YS)) if ((x+y)//4)%2 else c(NEG[3]))
        for x in range(x0-3,x0+17): f.mul(x,YS+19,.6); f.mul(x,YS+20,.75)
    for lx in (178,236,320,404,462):
        f.R(lx-1,12,lx+1,17,NEG[1]); caja(f,lx-6,16,lx+6,28,NEG,.16,.3,.3); f.R(lx-7,16,lx-7,26,NEG[1]); f.R(lx+7,16,lx+7,26,NEG[3]); f.R(lx-5,26,lx+5,28,'fff2b0'); f.R(lx-3,26,lx+3,27,'ffffff')
    for lx,a in ((320,0),(210,-.16),(430,.16)):                  # haces de luz
        for y in range(29,122):
            h=5+(y-29)*.30; m=lx+(a*0)
            for x in range(int(m-h),int(m+h)+1):
                if X0<x<X1: q=1+.13*(1-abs(x-m)/h)*(1-(y-29)/150); f.mul(x,y,(q,q,q*.98))
    # escaleras para subir
    for x0 in (74,532):
        for n in range(4):
            y=146+n*8; f.R(x0,y,x0+33,y+3,TAB[1]); f.R(x0,y,x0+33,y,TAB[0]); f.R(x0,y+4,x0+33,y+7,TAB[3]); f.R(x0,y+7,x0+33,y+7,TAB[4]); f.R(x0+8,y,x0+25,y+3,ALF[1]); f.R(x0+8,y+4,x0+25,y+7,ALF[2]); f.R(x0+8,y,x0+8,y+7,ORO[2]); f.R(x0+25,y,x0+25,y+7,ORO[2])
        for y in range(146,178): f.mul(x0-1,y,.6); f.mul(x0+34,y,.6)
        [f.mul(x,178+j,.6+.1*j) for x in range(x0,x0+34) for j in range(4)]
    # parlantes sobre la pared y letreros de salida
    for x in (84,540):
        caja(f,x,62,x+16,92,NEG,.2,.3,.3); disco(f,x+8,82,6,6,lambda X,Y,d: ramp(NEG,.75-.5*d)); disco(f,x+8,69,3,3,lambda X,Y,d: ramp(NEG,.8-.4*d)); f.R(x,62,x+16,62,NEG[0])
    for x in (12,604):
        f.R(x,112,x+24,122,'1f8a4c'); f.R(x,112,x+24,112,'6fe0a0'); f.txt('SALIDA',x+2,115,'ffffff',None,L3)
    # bordes
    for y in range(H):
        for i in range(8): f.px(i,y,ramp(MAR,.45+.05*i)); f.px(W-8+i,y,ramp(MAR,.95-.05*i))
        f.px(7,y,ORO[3]); f.px(W-8,y,ORO[3])
    for x in range(W):
        for y in range(H-16,H): f.px(x,y,ramp(MAR,.25+.035*(y-H+16)+r(.012)))
        f.px(x,H-16,ORO[1]); f.px(x,H-15,ORO[4])
        for y in range(3): 
            if f.P[x,y][3]==0 or x<60 or x>580: f.px(x,y,ramp(MAR,.3+.2*y))
    for y in range(H):                                           # lo que quede sin pintar arriba
        for x in range(W):
            if f.P[x,y][3]==0: f.px(x,y,ramp(MAR,.55+r(.02)))
    # luz de sala tenue, mas clara al centro
    for y in range(174,H-16):
        for x in range(8,W-8):
            q=1-.16*min(1,(abs(x-320)/320)**2+.4*((y-174)/226)); f.mul(x,y,(q,q*.98,q))
    # puertas batientes de salida
    f.R(280,H-20,360,H-1,MAR[3])
    for x0 in (286,322):
        for y in range(H-18,H):
            for x in range(x0,x0+33): f.px(x,y,ramp(TAB,.22+.015*(x-x0)+.01*(y-H+18)+r(.02)) if 2<x-x0<30 else c(TAB[4]))
        f.R(x0+8,H-14,x0+24,H-5,'2a3140'); f.R(x0+9,H-13,x0+23,H-6,'8fb6cc'); [f.px(x0+12+k,H-7-k,'e8f6fd') for k in range(6)]
    f.R(318,H-12,319,H-4,ORO[1]); f.R(321,H-12,322,H-4,ORO[1]); f.R(280,H-20,360,H-20,ORO[0]); f.R(280,H-19,360,H-19,ORO[3])
    return f
def butacas(n=5):                                               # fila de butacas vistas por detras
    w=26; f=Fa(n*w+10,46,7); by=42; suelo(f,3,n*w+6,by-1,4,120)
    for i in range(n):
        x=5+i*w
        for y in range(3,31):
            for j in range(23):
                e=min(j,22-j); 
                if y<7 and e<7-y: continue
                t=.24+.018*j+.010*(y-3)+r(.02); t+=.25 if e==0 else -.12 if y in(3,4) else 0
                if (j-11)%6==0 and 9<y<27: t+=.14
                f.px(x+j,y,ramp(ALF,t))
        for j in range(4,19): f.px(x+j,8,ALF[3])
        f.R(x+3,31,x+19,33,NOG[3]); f.R(x+3,31,x+19,31,NOG[1])
        for q in (x+1,x+20): f.R(q,30,q+1,by-1,NEG[1]); f.px(q,30,NEG[0])
        disco(f,x+11,13,3.2,2.6,lambda X,Y,d: 'ffe9a8' if d<.75 else ORO[3]); 
        f.txt(str(i+1),x+10,11,'5c0e1a',None,L3) if 0 else f.R(x+10,12,x+12,13,ALF[3])
    for i in range(n+1):
        x=3+i*w; f.G(x,16,x+3,22,NOG,.1,.4,.3); f.R(x,16,x+3,16,NOG[0]); f.R(x+1,23,x+2,by-1,NEG[2])
    return f,by,(3,n*w+6,14)
def piano():
    f=Fa(76,60,4); pie=55; suelo(f,3,72,pie-1,4,120)
    caja(f,4,8,60,50,PINO,.22,.22,.3); f.G(2,5,62,10,PINO,.05,.2,.2); f.R(2,5,62,5,PINO[0]); f.R(2,11,62,11,PINO[5])
    for x0 in (9,27,45):
        f.R(x0,16,x0+11,45,PINO[4]); f.R(x0+1,17,x0+10,44,'5a3413'); [f.R(x0+1,17+q*4,x0+10,18+q*4,PINO[2]) for q in range(7)]
        f.R(x0,16,x0+11,16,PINO[5]); f.R(x0+11,16,x0+11,45,PINO[1])
    for x0 in (4,56): f.R(x0,50,x0+4,pie-1,PINO[4]); f.R(x0,50,x0,pie-1,PINO[2])
    f.R(18,0,40,5,'fffaf0'); f.R(29,0,29,5,'b2bdc5'); [f.R(20,1+q*2,27,1+q*2,'8b98a2') for q in range(2)]; [f.R(31,1+q*2,38,1+q*2,'8b98a2') for q in range(2)]
    f.G(61,24,73,29,NEG,.1,.3,.3); f.R(61,24,73,24,NEG[0]); f.R(62,30,63,pie-1,NEG[2]); f.R(71,30,72,pie-1,NEG[2])
    return f,pie,(4,60,14)
def micro():
    f=Fa(18,58,3); suelo(f,3,14,54,3,120); f.R(8,10,9,53,NEG[1]); f.R(8,10,8,53,MET[2]); disco(f,9,54,7,2.6,lambda x,y,d: ramp(NEG,.2+.4*d)); f.R(6,3,11,10,MET[2]); f.R(6,3,7,8,MET[0]); f.R(6,9,11,11,NEG[2]); f.px(8,5,MET[4]); f.px(10,6,MET[4]); f.px(9,8,MET[4]); return f,54,(4,14,5)
def reja():                                                     # baranda de arcos de fierro del coro
    f=Fa(170,34,3)
    f.R(1,4,168,5,NEG[2]); f.R(1,4,168,4,MET[2]); f.R(1,30,168,31,NEG[2])
    for x in range(1,169,12):
        f.R(x,4,x+1,32,NEG[2]); f.px(x,4,MET[1])
        for a in range(0,181,6): 
            q=math.radians(a); f.px(round(x+6.5+5.5*math.cos(q)),round(16-9*math.sin(q)),NEG[1]); f.px(round(x+6.5+5.5*math.cos(q)),round(17-9*math.sin(q)),NEG[3])
    return f,32,(1,168,6)
def boleteria():
    f=Fa(66,66,6); by=61; suelo(f,3,62,by,4,120); f.G(4,26,61,by,MAR,.16,.3,.35); 
    for x in (8,26,44): f.R(x,34,x+13,55,MAR[3]); f.R(x+1,35,x+13,55,MAR[1]); f.R(x+13,35,x+13,55,MAR[0]); f.R(x,34,x+13,34,MAR[4])
    for x in range(2,64):
        for j,k in enumerate((.02,.12,.2,.35,.8)): f.px(x,21+j,ramp(PINO,k))
    f.R(4,58,61,by,NEG[3]); f.txt('ENTRADAS',33-f.ancho('ENTRADAS',L3)//2,28,ORO[1],None,L3); f.R(10,17,22,21,'fff2b0'); f.R(10,17,22,17,'ffffff'); f.R(13,19,19,19,'c22430'); f.R(26,18,34,21,'cfe2e6'); f.R(28,19,32,19,'2f86bf'); caja(f,42,10,57,21,NEG,.15,.3,.3); f.R(44,12,55,18,'7fd0f0'); f.R(45,13,50,13,'ffffff'); return f,by,(4,61,24)
S.fondo(fondo()); S.pieza('butacas',butacas()); S.pieza('piano',piano()); S.pieza('micro',micro()); S.pieza('reja',reja()); S.pieza('boleteria',boleteria()); S.pieza('maceta',maceta(ORO,None,1.1,5))
S.pon('piano',158,132); S.pon('micro',311,136); S.pon('reja',262,114)
for y in (222,262,302,342):
    S.pon('butacas',132,y); S.pon('butacas',368,y)
S.pon('boleteria',560,376); S.pon('maceta',12,392); S.pon('maceta',232,392); S.pon('maceta',368,392); S.pon('maceta',12,206); S.pon('maceta',588,206)
S.gente('acomodador',592,346); S.gente('conny',320,300,3,'arriba',1)
S.muro(0,0,640,174); S.muro(0,0,8,416); S.muro(632,0,640,416); S.muro(0,398,280,416); S.muro(360,398,640,416)
S.ent=(320,378); S.sal=(286,400,354,416)
S.punto('boleteria',592,388,'La función empieza al anochecer. ¡Llegue temprano!','Hablar'); S.punto('escenario',320,186,'El escenario está listo para la próxima función.','Mirar',40)
S.guarda('Reports/QA_Capturas/interiores/07_teatro_municipal.png')
