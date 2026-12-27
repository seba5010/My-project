# Casino El Peso Perdido: edificio de hoy, revestimiento plisado, marquesina curva con luces LED y moneda con alas.
import sys; sys.path[:0]=['Reports/Dispatch/arte/fachadas','Reports/Dispatch/arte/interiores']
from colegios import *
from salon import grande,mez
CIR=['8a4a9a','6a2f80','4e1f66','38144c','260c36','17061f']; OR=['fff6c0','ffdf70','f2b235','c47c1c','85480f','4d2608']; TER=['ff8a94','ee3a50','c41c3a','90102a','5a0a1e','34050f']
NE=lambda f,x,y,k: (f.px(x,y,k),f.LUZ.add((x,y)))
def halo(f,x,y,k,R=4,a=.34):
    for j in range(-R,R+1):
        for i in range(-R,R+1):
            d=math.hypot(i,j)
            if 0<d<=R and 0<=x+i<f.W and 0<=y+j<f.H and f.P[x+i,y+j][3]==255 and (x+i,y+j) not in f.LUZ: f.P[x+i,y+j]=mez(f.P[x+i,y+j],c(k),a*(1-d/(R+1)))
def neon(f,pts,k,k2):                                             # tubo de neon: nucleo claro y resplandor
    Q=[]
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]):
        n=max(abs(x1-x0),abs(y1-y0),1); Q+=[(round(x0+(x1-x0)*i/n),round(y0+(y1-y0)*i/n)) for i in range(n+1)]
    for x,y in Q: halo(f,x,y,k2,3,.20)
    for x,y in Q: NE(f,x,y,k)
def curva(fn,a,b,n=40): return [tuple(round(v) for v in fn(a+(b-a)*i/n)) for i in range(n+1)]
def moneda(f,cx,cy,R):
    for s in(-1,1):                                               # alas de plumas
        for q,(L,an) in enumerate(((19,-.62),(18,-.36),(15,-.10),(11,.16))):
            for i in range(L*2):
                t=i/(L*2); x=cx+s*(R-3+L*t*math.cos(an)); y=cy+2+L*t*math.sin(an)-5*math.sin(t*2.2)*(.7-q*.1); w=2.7*math.sin(min(1,.25+t*.95)*math.pi)**.6
                for e in range(-round(w),round(w)+1): f.px(round(x),round(y+e),ramp(['ffffff','f4ecff','cdbfe6','9080b4'],max(0,min(.99,.22+.16*e+.10*q+.25*(s>0)*t+r(.03)))))
    for j in range(-R,R+1):
        for i in range(-R,R+1):
            d=math.hypot(i,j)/R
            if d<=1.02:
                k=.30+.30*(i*.6+j*.8)/R
                if d>.90: k=.10 if i+j<0 else .72
                elif d>.80: k=.62 if i+j<0 else .12
                elif int(math.degrees(math.atan2(j,i))//12)%2 and d>.70: k+=.10
                f.px(cx+i,cy+j,ramp(OR,max(0,min(.99,k+r(.03)))))
    f.dib('.....o.....\n...ooooo...\n..oo.o.oo..\n..oo.o.....\n...oooo....\n....oooo...\n.....o.oo..\n..oo.o.oo..\n...ooooo...\n.....o.....',cx-5,cy-5,{'o':c('7a3d0c')}); f.dib('.....o.....\n...ooooo...\n..oo.o.oo..\n..oo.o.....\n...oooo....\n....oooo...\n.....o.oo..\n..oo.o.oo..\n...ooooo...\n.....o.....',cx-6,cy-6,{'o':c('fff8d0')})
    for x,y in((cx-R//2-1,cy-R//2-1),(cx-R//2,cy-R//2-2)): f.px(x,y,'ffffff')
def casino():
    W,H=144,132; f=Fa(W,H,790); B=122; cx=72; YS=29
    # cuerpo plisado: paneles de aluminio color ciruela con canto redondeado arriba
    for x in range(4,W-4):
        e=min(x-4,W-5-x); top=44+(round(9-math.sqrt(max(0,81-(9-e)**2))) if e<9 else 0)
        for y in range(top,B+1):
            u=(x-4)%8; k=(.02,.14,.24,.32,.40,.50,.62,.76)[u]; f.px(x,y,ramp(CIR,k*.86+.10*(x/W)+.10*(y-44)/78+r(.02)))
        f.px(x,top,OR[1] if x<W*.6 else OR[2]); f.px(x,top+1,OR[3])
    # zocalo de piedra oscura pulida
    f.G(4,B-9,W-5,B,['8a7fa0','5a4f70','3a3050','221a34'],.12,.3,.35,.05); f.R(4,B-10,W-5,B-10,OR[2])
    for x in range(9,W-6,17): f.mul(x,B-5,.7); [f.mul(x,y,.72) for y in range(B-9,B+1)]
    # vitrinales laterales en arco con las maquinas encendidas adentro
    for lado,x0 in((0,13),(1,97)):
        x1=x0+33; m=(x0+x1)/2; rr=(x1-x0)/2
        for y in range(62,B-13):
            for x in range(x0-3,x1+4):
                d=math.hypot(x-m,(y-76)*1.25) if y<76 else abs(x-m)
                if d<=rr+3:
                    if d>rr+.4: f.px(x,y,ramp(OR,(.05 if x<m else .52)+.15*(y-60)/50))
                    elif d>rr-.7: f.px(x,y,'1a0a20')
                    else: f.px(x,y,ramp(['ffb0d8','c84a9a','6a2070','2c0f44'],.14+.72*math.hypot((x-m)/rr,(y-92)/34)*.8+r(.03))); f.LUZ.add((x,y))
        f.R(x0-4,B-13,x1+4,B-12,OR[1]); f.R(x0-4,B-11,x1+4,B-11,OR[4])
        for q in range(2):                                        # dos tragamonedas
            a=x0+4+q*14; k=(['7af0ff','20b4e0','1470a8','0a3c68'],['ffd070','f08a24','b85010','6a2a08'],['9affa0','38c458','1c8038','0c4420'],['ff9ac0','f0407a','b01c50','660c30'])[lado*2+q]
            for y in range(77,B-13):
                w=5 if y>84 else 5-max(0,(80-y)//2)
                for x in range(a+5-w,a+6+w): f.px(x,y,ramp(k,.10+.55*(x-a)/11+(.2 if y>97 else 0)+r(.03))); f.LUZ.add((x,y))
            f.R(a+1,86,a+9,92,'1a1020'); 
            for i,kk in enumerate(('ff4a4a','ffe060','ffffff')): f.R(a+2+i*3,87,a+3+i*3,91,'fffaf0'); f.px(a+2+i*3,89,kk if i<2 else '40c060'); f.px(a+3+i*3,89,('e03030','f0b020','40c060')[i])
            f.R(a+2,79,a+8,83,OR[0]); f.R(a+3,81,a+7,81,('e0305a','2060c0')[q]); f.R(a+1,95,a+9,96,'ffffff'); f.px(a+2,95,'ff5050'); f.px(a+5,95,'ffd040'); f.px(a+8,95,'50e070'); f.px(a+12,85,'ff5a5a'); f.R(a+12,86,a+12,93,'d8dfe6'); f.R(a+2,102,a+8,104,'221530'); f.px(a+4,104,OR[1]); f.px(a+6,104,OR[0])
        f.LUZ|={(x,y) for x in range(x0+3,x1-2) for y in range(77,B-13)}
        for t in range(20): x=round(m-9+t*.8); y=67+t; f.P[x+3,y]=mez(f.P[x+3,y],c('ffffff'),.26)
        neon(f,curva(lambda t:(m+(rr+6)*math.cos(t),75+(rr+1)*.86*math.sin(t)),math.pi,2*math.pi),'ffd8f4','ff4ac0')
        for xx in(round(m-rr-6),round(m+rr+6)): neon(f,[(xx,76),(xx,104)],'ffd8f4','ff4ac0')
    # entrada: vidrio curvo, cortina de terciopelo y alfombra
    f.R(53,70,91,B,OR[4]); f.R(54,70,90,B,OR[2]); f.R(54,70,54,B,OR[0]); f.R(56,70,88,B,'1a0a20')
    for y in range(71,B+1):
        for x in range(57,88): f.px(x,y,ramp(['fff2c0','ffc25a','c8643a','5e1f3a'],.05+.62*math.hypot((x-cx)/18,(y-94)/40)+r(.03))); f.VID.add((x,y))
    for y in range(71,B-4):                                       # cortinas recogidas
        a=round(3+10*max(0,1-abs(y-71)/22)**1.3) if y<96 else round(3+3*(y-96)/22)
        for s in(0,1):
            for i in range(a+1): x=57+i if s==0 else 87-i; f.px(x,y,ramp(TER,.18+.42*abs(math.sin(i*1.15+y*.05))+.10*s+r(.03)))
    f.R(57,95,60,96,OR[1]); f.R(84,95,87,96,OR[1])
    for xx in(66,78): [f.P.__setitem__((xx,y),mez(f.P[xx,y],c('ffffff'),.45)) for y in range(74,B)]
    f.R(72,71,72,B,OR[3]); f.R(70,94,70,104,OR[0]); f.R(74,94,74,104,OR[0]); f.px(70,105,OR[4]); f.px(74,105,OR[4])
    for k in range(13): f.P[64+k//2,78+k]=mez(f.P[64+k//2,78+k],c('ffffff'),.4)
    # marquesina curva que sale sobre la puerta
    for x in range(40,105):
        u=(x-cx)/32; y0=58+round(3*u*u); g=9-round(2*u*u)
        for y in range(y0,y0+g+1): f.px(x,y,ramp(TER,.06+.55*(y-y0)/g+.12*(u+1)/2+r(.02)))
        f.px(x,y0,OR[0] if u<.3 else OR[1]); f.px(x,y0+1,OR[2]); f.px(x,y0+g,OR[2]); f.px(x,y0+g+1,OR[4])
        for j in range(2,9): f.mul(x,y0+g+j,.56+.05*j)
    for i in range(11):
        x=43+i*6-(1 if i>5 else 0); u=(x-cx)/32; y=62+round(3*u*u); halo(f,x,y,'fff0a0',3,.4)
        for a,b,k in((0,0,'ffffff'),(1,0,'fff2a0'),(0,1,'ffe070'),(1,1,'ffc040')): NE(f,x+a,y+b,k)
    # letrero principal sobre el techo, de contorno ondulado
    for y in range(12,50):
        for x in range(12,133):
            u=(x-cx)/60; v=(y-31)/19; b=1-.05*math.cos(u*9)-.04*math.cos(u*17); d=(abs(u)**3.2+abs(v)**(3.2 if v>0 else 2.4))**(1/3.0)/b
            if d<=1:
                k=OR[1] if d>.93 and (u+v)<0 else OR[4] if d>.93 else OR[3] if d>.885 else None
                f.px(x,y,k if k else ramp(['5a2a86','43186c','2e0d50','1d0636'],.10+.35*(u+1)/2+.40*(v+1)/2+r(.02)))
    f.sombra(16,128,50,5,.62)
    for i in range(34):                                           # ampolletas LED del borde
        t=2*math.pi*i/34; u,v=math.cos(t),math.sin(t); e=(abs(u)**3.2+abs(v)**(3.2 if v>0 else 2.4))**(-1/3.0)*.915*(1-.05*math.cos(u*9)-.04*math.cos(u*17)); x,y=round(cx+60*u*e),round(31+19*v*e); k=('fffbe0','ff9ad8')[i%2]; NE(f,x,y,k); halo(f,x,y,k,2,.35)
    t='CASINO'; w=f.ancho(t)*2; grande(f,t,cx-f.ancho(t)-1,18,['fffbe0','ffe27a','f8b030','d07a18'],'16042a')
    t='EL PESO PERDIDO'; print('ancho',f.ancho(t)); f.txt(t,cx-f.ancho(t)//2,37,['ffffff','ffe0f4','ff8ad0'],'16042a')
    for X in(23,121):                                             # guindas de neon
        for a in(-4,3): neon(f,curva(lambda t:(X+a+2.6*math.cos(t),YS+4+2.6*math.sin(t)),0,2*math.pi,16),'ffd0d8','ff3058')
        neon(f,[(X-3,YS+1),(X+1,YS-5),(X+3,YS+1)],'d8ffd0','40e070'); neon(f,[(X+1,YS-5),(X+5,YS-6)],'d8ffd0','40e070')
    # alfombra, cordones y arbolitos recortados
    for y in range(B-1,H-3):
        w=16+(y-B)//2
        for x in range(cx-w,cx+w+1): f.px(x,y,OR[1] if abs(x-cx) in(w-1,w-2) else ramp(TER,.20+.30*(x-cx+w)/(2*w)+(.10 if (x+y*2)%5==0 else 0)+r(.03)))
    for s in(-1,1):
        X=cx+s*21
        for y in range(B-13,B+3): f.px(X,y,OR[0]); f.px(X+1,y,OR[3])
        f.R(X-1,B-15,X+2,B-13,OR[1]); f.px(X-1,B-15,'ffffff'); f.R(X-2,B+3,X+3,B+4,OR[2]); f.R(X-2,B+4,X+3,B+4,OR[4])
        for i in range(0,15): x=X+s*i; y=round(B-11+5*math.sin(i/14*math.pi)); f.px(x,y,TER[1]); f.px(x,y+1,TER[3])
        X2=X+s*15; f.R(min(X2,X2+1),B-13,max(X2,X2+1),B+2,OR[2]); f.R(X2-1,B-15,X2+2,B-13,OR[1]); f.R(X2-2,B+3,X2+3,B+4,OR[3])
    for X in(8,W-9):
        for n,(yy,q) in enumerate(((B-26,5),(B-17,6.6),(B-7,8))):
            for j in range(-8,9):
                for i in range(-8,9):
                    a=math.atan2(j,i); d=math.hypot(i,j*1.12)/(q*(.90+.13*math.sin(a*6+n+X)))
                    if d<1: f.px(round(X+i),yy+j,ramp(['c2f08a','7cc84e','459640','25683a','123c2a'],max(0,min(.99,.36+.30*(i*.6+j*.8)/q+(.18 if (i*3+j*5)%7==0 else 0)-(.14 if (i*5+j*2)%9==0 else 0)+r(.07)))))
        for j in range(8):
            w=6-j//3
            for i in range(-w,w+1): f.px(X+i,B-1+j,ramp(OR,.12+.55*(i+w)/(2*w)+(.25 if j>5 else 0)-(.1 if j==1 else 0)))
    f.camara(94,52); f.tarjetas(94,B-17)
    f.piso(6,W-7,B+1,120)
    g=Fa(W,H+8,791); g.im.paste(f.im,(0,8)); g.VID={(x,y+8) for x,y in f.VID}; g.LUZ={(x,y+8) for x,y in f.LUZ}; moneda(g,cx,11,10)
    return g,[(12,2,132,58)]
if __name__=='__main__':
    f,l=casino(); V=f.variantes('Reports/Dispatch/arte/fachadas/facade_casino_peso_vicuna',l)
    S=Image.new('RGBA',(f.W*3+40,f.H*2+30),(120,124,130,255)); [S.alpha_composite(v,(10+(i%3)*(f.W+10),10+(i//3)*(f.H+10))) for i,v in enumerate(V)]
    S.resize((S.width*3,S.height*3),0).save('Reports/QA_Capturas/fachada_casino.png')
