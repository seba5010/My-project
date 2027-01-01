# Municipalidad, segundo piso (el pabellon blanco de dos pisos del fondo del patio): salon del concejo y oficina de la alcaldia, en mapas separados.
# No hay fotos por dentro: se arma con los colores de afuera (cal, terracota, madera, fierro negro) y la vista real a la plaza.
from liceo2 import *
from municipio import CAL,TER,FIE,BRO,OCR,mastil,vano,den
from piezas_fotos import tablones
from vista import vista
CUR=['c07a5c','9a4a36','7a3426','5c241a','3e1610','260c08']; VEL=['5c8a66','3a6a48','285036','1a3a26','102818','08180e']
def muro(f,W,YM,seed=0):                                       # cal arriba, friso de madera con tableros y cornisa terracota
    for y in range(8,YM):
        for x in range(8,W-8):
            if y<88: f.px(x,y,ramp(CAL,.08+.10*(x-8)/W+.12*(y-8)/80+.03*math.sin(x*.05+y*.04+seed)+r(.024)))
            else:
                u=(x-8)%64; v=y-94; e=min(u-5,58-u,v,41-v); f.px(x,y,ramp(NOG,.26+.11*math.sin(y*.4+1.7*math.sin(x*.045+y*.03))*.5+.12*(x-8)/W+(.32 if u in(0,63) else 0)+(-.18 if e==0 and (u<32 or v<20) else .26 if e==0 else -.05 if e>4 else 0)+r(.03)))
    for x in range(8,W-8):
        [f.px(x,84+j,ramp(TER,(.02,.25,.5,.8)[j]+r(.02))) for j in range(4)]; [f.px(x,YM-8+j,ramp(NOG,.42+.07*j)) for j in range(8)]
        for j in range(9): f.px(x,8+j,ramp(CAL,.02+.09*j) if j<6 else ramp(TER,.1+.22*(j-6)))
        if (x-8)%14<8: [f.px(x,17+j,ramp(CAL,.16+.10*j+(.2 if (x-8)%14==7 else 0))) for j in range(4)]                # dentellones de la cornisa
    for x in range(W): [f.px(x,y,ramp(TER,.30+.07*y+r(.02))) for y in range(8)]
    oscuro(f,8,W-9,21,11,.72); [f.mul(x,88+j,.70+.07*j) for x in range(8,W-8) for j in range(4)]
def parquet(f,W,H,YM):                                         # parquet en espina de pescado, encerado
    for y in range(YM,H-15):
        for x in range(8,W-8):
            a=(x+y)//2; b=(x-y)//2; m=((a//6)-(b//6))%4 if 0 else (a//7+b//28)%2; u=(a if m else b)%7; v=(b if m else a)
            t=.27+.07*math.sin((a//7)*2.3+(b//7)*1.7)+.07*math.sin(v*.6+u)+.05*(1 if m else 0); f.px(x,y,ramp(PINO,t+(.17 if u==0 else 0)+.06*(y-YM)/(H-YM)+r(.035)))
    [f.mul(x,YM+j,.56+.055*j) for x in range(8,W-8) for j in range(8)]
def escala_baja(f,ex,ez,YM,t):
    f.R(ex-6,36,ez+6,YM-1,TER[3]); f.G(ex-5,37,ez+5,YM-1,TER,.08,.3,.3)
    for y in range(42,YM):
        for x in range(ex,ez+1): f.px(x,y,ramp(['7a6e66','4c443e','302a28','1a1716'],.15+.42*(y-42)/104+.18*abs((x-ex)/(ez-ex)-.5)+r(.04)))
    for q in range(7): y=YM-7-q*9; a=ex+3+q*3; f.G(a,y,ez-3-q*3,y+3,PINO,.04+.09*q,.1,.2); f.R(a,y+2,ez-3-q*3,y+2,NOG[2]); f.G(a,y+4,ez-3-q*3,y+7,CAL,.45+.06*q,.1,.1)
    for s_,x0 in ((1,ex+1),(-1,ez-1)): linea(f,x0,YM-34,x0+s_*21,YM-86,PINO[1],2); [linea(f,x0+s_*q*4,YM-32-q*9,x0+s_*q*4,YM-3-q*9,FIE[2]) for q in range(6)]
    m=(ex+ez)//2; a=f.ancho(t,L3)//2; f.R(m-a-6,22,m+a+6,34,NOG[4]); f.G(m-a-5,23,m+a+5,33,NOG,.35,.2,.3); f.txt(t,m-a,26,'fff2d0',None,L3)
def ventanal(f,x0,w,y0,y1,s,cort=CUR):                         # ventanal de fierro negro hacia la plaza: cerro, copas y Torre Bauer si cabe
    f.R(x0-5,y0-5,x0+w+5,y1+5,CAL[4]); f.R(x0-4,y0-4,x0+w+4,y1+4,FIE[2]); f.R(x0-4,y0-4,x0+w+4,y0-4,FIE[0])
    for y in range(y0,y1+1):
        for x in range(x0,x0+w+1):
            v=(y-y0)/(y1-y0); c1=.44+.07*math.sin(x*.045+s)+.035*math.sin(x*.13+s*2); c2=.60+.045*math.sin(x*.08+s*3)
            if v<c1: k=ramp(['6ab0e4','9cd0f0','d4ecf4'],v/c1+r(.02))
            elif v<c2: k=ramp(['e0b48c','bc845c','8c5a40'],.15+.5*(v-c1)/.2+.18*math.sin(x*.35+y*.3)+r(.05))
            else: q=math.sin(x*.42+s)*math.sin(y*.5+x*.11); k=ramp(HOJA,.35-.28*q+.35*(v-c2)+r(.10))
            f.px(x,y,k)
def marcos(f,x0,w,y0,y1,n):
    for q in range(n+1): X=x0+q*w//n; f.R(X-1,y0,X+1,y1,FIE[2]); f.R(X-1,y0,X-1,y1,FIE[0])
    m=y0+(y1-y0)*2//5; f.R(x0,m,x0+w,m+2,FIE[2]); f.R(x0,m,x0+w,m,FIE[0])
    [f.px(x,y,mez(f.P[x,y],(255,255,255,255),.16)) for y in range(y0,y1+1) for x in range(x0,x0+w+1) if (x+y)%64<7 or (x+y)%64 in(10,11)]
    f.R(x0-9,y1+5,x0+w+9,y1+8,CAL[0]); f.R(x0-9,y1+9,x0+w+9,y1+9,CAL[4]); [f.mul(x,y1+10+j,.7+.1*j) for x in range(x0-8,x0+w+10) for j in range(3)]
def cortinaje(f,x0,w,y0,y1,ks,an=20):                          # cortinas pesadas con cenefa ondulada y amarra
    for s in (0,1):
        for y in range(y0-8,y1+14):
            t=(y-y0+8)/(y1-y0+22); a=an*(1-.42*math.exp(-((t-.68)/.13)**2)); 
            for i in range(round(a)): X=x0-8+i if s==0 else x0+w+8-i; f.px(X,y,ramp(ks,.30+.30*math.sin(i/a*13+.5)*(.6+.4*t)+.10*t+r(.03)))
        X=x0-8 if s==0 else x0+w+8-round(an*.60); yy=y0-8+round((y1-y0+22)*.68); f.R(X,yy-2,X+round(an*.60),yy+1,ORO[2]); f.R(X,yy-2,X+round(an*.60),yy-2,ORO[0])
    for x in range(x0-10,x0+w+11):
        u=(x-x0+10)%26/26; h=9+round(5*math.sin(u*math.pi)); [f.px(x,y0-10+j,ramp(ks,.18+.35*abs(u-.4)+.02*j+r(.03))) for j in range(h)]; f.px(x,y0-10+h,ORO[1+(x%2)]); f.px(x,y0-9+h,ORO[3])
    f.R(x0-14,y0-13,x0+w+14,y0-10,NOG[1]); f.R(x0-14,y0-13,x0+w+14,y0-13,NOG[0]); f.R(x0-14,y0-10,x0+w+14,y0-10,NOG[4]); [mancha(f,x,y0-12,3,3,lambda a:1,ORO,a=.1) for x in (x0-15,x0+w+15)]
def retrato(f,cx,y0,n):                                        # alcaldes antiguos, inventados
    ks=(['f0c8a0','d8a078','a87048'],['e0b088','c08860','8c5c3c'],['f4d4b4','dcac88','b07c5c'],['d8a880','b07c58','7c5438'])[n]; pe=(['d8d8d8','a8a8a8','707070'],['5a3a22','3c2414','20120a'],['3a3034','221a1e','100c0e'],['f0f0ea','c8c8c0','909088'])[n]
    f.R(cx-19,y0-3,cx+19,y0+45,ORO[4]); f.G(cx-18,y0-2,cx+18,y0+44,ORO,.12,.35,.35); [f.px(x,y,ramp(ORO,.5+.35*math.sin(x*1.1)*math.sin(y*1.1))) for x in range(cx-17,cx+18) for y in range(y0-1,y0+44) if min(x-cx+17,cx+17-x,y-y0+1,y0+43-y)<3]
    [f.px(x,y,ramp((['7a6a4a','54482f','342c1c'],['4a5a6a','303e4c','1c2630'],['6a4a3a','4a3026','2c1c16'],['4a6050','304436','1c2a20'])[n],.1+.65*math.hypot((x-cx+3)/16,(y-y0-16)/24)+r(.05))) for x in range(cx-14,cx+15) for y in range(y0+2,y0+41)]
    for y in range(y0+27,y0+41): w=min(13.4,4+(y-y0-27)*2.4); [f.px(round(cx+e),y,ramp(NEG if n!=2 else TER,.30+.03*e+r(.05))) for e in range(-14,15) if abs(e)<=w and abs(e)<15]
    [f.px(cx+e,y0+28+j,BLA[0]) for j in range(6) for e in range(-3+j//2,4-j//2)]; [f.px(cx,y0+30+j,(ROJ,AZU,ORO,VER)[n][1]) for j in range(8)]; f.px(cx-1,y0+30,(ROJ,AZU,ORO,VER)[n][2]); f.px(cx+1,y0+30,(ROJ,AZU,ORO,VER)[n][2])
    f.R(cx-2,y0+24,cx+2,y0+28,ks[2]); mancha(f,cx,y0+17,7,9,lambda a:1-.05*math.cos(a*2),ks,a=.2)
    for x in range(-8,9):
        h=(6 if n!=2 else 8)-abs(x)*.30; [f.px(cx+x,round(y0+13-h+j-abs(x)*-.35),pe[1 if (x+j)%3 else 0]) for j in range(round(h*.75))]
    if n==2: [f.px(cx+s*(7+j%2),y0+11+j,pe[1+j%2]) for s in (-1,1) for j in range(13)]                                   # alcaldesa de melena
    for s in (-1,1): f.px(cx+s*3,y0+16,NEG[3]); f.px(cx+s*3,y0+14,pe[2])
    f.px(cx+1,y0+18,ks[2]); f.px(cx+1,y0+19,ks[2]); f.R(cx-2,y0+22,cx+2,y0+22,'8a3a2a')
    if n in (0,1): [f.px(cx+x,y0+21-(abs(x)<2)+(abs(x)>3),pe[1]) for x in range(-5,6)]
    if n==3: [f.px(cx+x,y0+22+j,pe[(x+j)%2]) for j in range(6) for x in range(-5+j//2,6-j//2) if not(j<2 and abs(x)<3)]
    f.R(cx-9,y0+47,cx+9,y0+51,ORO[1]); f.R(cx-6,y0+49,cx+6,y0+49,NOG[4])
def escudo(f,cx,cy,g=1.0):                                     # escudo inventado: cerro, sol, rio y racimo
    def dn(X,Y,m=0): u=(X-cx)/(26*g+m); v=(Y-cy)/(32*g+m); return abs(u)<=1 and -1<=v and (v<.1 or abs(u)<=math.sqrt(max(0,1-((v-.1)/.9)**2)))
    for Y in range(round(cy-38*g),round(cy+38*g)):
        for X in range(round(cx-32*g),round(cx+33*g)):
            if dn(X,Y):
                u=(X-cx)/(26*g); v=(Y-cy)/(32*g); ce=-.18+.24*abs(u+.15)-.10*math.sin(u*6)
                if math.hypot((X-cx-8*g),(Y-cy+19*g))<6.5*g: k=ramp(ORO,.05+.05*math.hypot(X-cx-6*g,Y-cy+21*g))
                elif v<ce: k=ramp(['3a78c0','74b0e4','c8e4f4'],(v+1)/(ce+1.001)+r(.02))
                elif v<.22+.05*math.sin(u*7): k=ramp(['e0906a','b05a3c','7a3426'],.15+.45*(u+1)/2+.2*math.sin(X*.5+Y*.35)+r(.05))
                elif v<.42+.05*math.sin(u*7+1): k=ramp(['c8f0ff','6ab8e4','2a78b8'],.35+.3*math.sin(X*.5+Y)+r(.05))
                else: k=ramp(['a8cc5a','6a9c34','3c6c24'],.25+.35*((X+Y)//4%2)+r(.06))
                f.px(X,Y,k)
            elif dn(X,Y,4): f.px(X,Y,ramp(ORO,.18+.5*((X-cx+30*g)/(60*g))+(.25 if Y>cy+10 else 0)+r(.03)))
    [mancha(f,cx+a*g,cy+b*g,2.7*g,2.7*g,lambda z:1,'lila',a=.2,k=.5) for a,b in ((-5,14),(0,14),(5,14),(-2.5,18.5),(2.5,18.5),(0,23))]; mancha(f,cx+6*g,cy+9*g,4*g,2.6*g,lambda z:.85+.2*math.sin(z*5),VER)
    for y in range(-1,8): [f.px(round(cx+x),round(cy+36*g+y+4*math.cos(x/11)),ramp(CAL if 0<=y<7 else TER,.1+.05*y+(.35 if abs(x)>24*g else 0))) for x in range(round(-34*g),round(35*g))]
def bandera_pie(k,seed=3):                                     # bandera recogida en su asta, con base de bronce
    g=Fa(48,128,seed); by=122; suelo(g,8,38,by-2,5,130); mancha(g,23,by-4,14,5.4,lambda a:1,BRO,a=.15); mancha(g,23,by-9,8,4,lambda a:1,BRO,a=.12)
    [g.px(22+i,y,ramp(NOG,.1+.3*i)) for y in range(10,by-9) for i in range(3)]; mancha(g,23,7,3.4,5,lambda a:1+.15*math.cos(a*2+math.pi),ORO,a=.1)
    for y in range(14,96):
        t=(y-14)/82; w=5+13*t**.7; 
        for e in range(-1,20):
            if e<=w:
                p=math.sin(e*.95+t*2.2); u=e/(w+.01)
                ks=((AZU if t<.36 and u<.55 else BLA) if u+.25*t<.62 else ROJ) if k else (TER if u<.34 or u>.70 else CAL)
                g.px(24+e-round(3*t),y+round(1.5*math.sin(e*.5)),ramp(ks,.30+.26*p+.06*t+r(.03)))
    if k: [g.px(28+a,26+b,'ffffff') for a,b in ((0,-2),(0,-1),(-2,0),(-1,0),(0,0),(1,0),(2,0),(-1,1),(1,1))]
    return g,by,(10,36,12)
def puerta_noble(f,x0,x1,y0,YM,t,ks=NOG):
    f.R(x0-9,y0-8,x1+9,YM-1,TER[4]); f.G(x0-8,y0-7,x1+8,YM-1,TER,.10,.3,.35); f.R(x0-1,y0-1,x1+1,YM-1,NOG[5]); m=(x0+x1)//2
    for s in (0,1):
        a=x0 if s==0 else m+1; b=m if s==0 else x1
        for Y in range(y0,YM):
            for X in range(a,b+1): u,v=X-a,(Y-y0)%30; e=min(u-3,b-a-3-u,v-3,26-v); f.px(X,Y,ramp(ks,.16+.10*s+(.36 if u==0 or e==0 else -.12 if e==1 else .12 if e==4 else 0)+.09*math.sin(Y*.35+1.5*math.sin(X*.4))+r(.03)))
        mancha(f,m-4 if s==0 else m+5,y0+52,2.6,3,lambda q:1,ORO,a=.1)
    a=f.ancho(t,L3)//2; f.R(m-a-7,y0-23,m+a+7,y0-10,ORO[3]); f.G(m-a-6,y0-22,m+a+6,y0-11,TER,.45,.2,.3); f.txt(t,m-a,y0-19,'fff2d0',None,L3)
def lampara_a(f,cx,y0,g=1):                                    # lampara de fierro forjado con seis luces
    linea(f,cx,0,cx,y0,FIE[1],2)
    for s in range(-3,4):
        if s==0: continue
        x=cx+s*13*g; linea(f,cx,y0+4,round(x),y0+8+abs(s)*-1,FIE[1],2); f.G(round(x)-2,y0,round(x)+2,y0+7,CAL,.05,.2,.3); mancha(f,x,y0-3,2.6,4,lambda a:1+.2*math.cos(a+math.pi/2),['ffffff','fff0a8','ffc040'],a=.05)
        [f.px(X,Y,mez(f.P[X,Y],(255,232,160,255),.24*(1-math.hypot(X-x,Y-y0)/22))) for X in range(round(x)-22,round(x)+23) for Y in range(max(0,y0-22),y0+23) if 6<math.hypot(X-x,Y-y0)<22 and 0<=X<f.im.size[0]]
    mancha(f,cx,y0+5,5,5,lambda a:1,FIE,a=.1)
def media_luna(w=372,parte=0):                                 # mesa del concejo en media luna: arco del fondo (0) y sus dos brazos (1 izq, 2 der)
    RX,RY,rx,ry=w/2-4,84,w/2-50,48; cx=w//2; cy=92; L=46; Hf=27; g=Fa(w,cy+L+Hf+14,8)
    def T(x,y): 
        u=x-cx
        if y>cy: return rx<=abs(u)<=RX and y<=cy+L
        return (u/RX)**2+((y-cy)/RY)**2<=1 and (u/rx)**2+((y-cy)/ry)**2>=1
    corte=cy+8
    def va(x,y): return True
    M=[[T(x,y) for x in range(w)] for y in range(cy+L+Hf+4)]
    by=cy+L+Hf if parte else cy-ry+Hf+30
    for x in range(w):
        for y in range(6,cy+L+Hf+3):
            u=x-cx; arco=abs(u)<rx-6
            if (parte==0)!=arco: continue
            if parte==1 and u>0 or parte==2 and u<0: continue
            if M[y][x]:
                d=(u/RX)**2+((y-cy)/RY)**2 if y<=cy else (abs(u)/RX)**2; bo=not M[y-1][x] or (x>0 and not M[y][x-1]) or (x<w-1 and not M[y][x+1])
                a=math.atan2((y-cy)/RY,u/RX) if y<=cy else 0; g.px(x,y,ramp(NOG,.12+.12*(x/w)+.10*math.sin(a*60+d*9)*.6+.06*math.sin(d*40)+(-.14 if bo and y<=cy else 0)+(-.10 if (x+y*2)%150<10 else 0)+r(.03)))
                if .80<d<.83 or (y>cy and .885<abs(u)/RX<.90): g.px(x,y,ORO[2])
            else:
                k=next((j for j in range(1,Hf+1) if y-j>=0 and M[y-j][x]),0)
                if k: q=(x-cx)%31; e=min(q-3,27-q,k-6,Hf-3-k); g.px(x,y,ORO[2] if k==2 else ramp(NOG,.40+.30*k/Hf+(.10 if u>0 else 0)+(.25 if q==0 or k==1 else -.14 if e==0 and q<16 else .16 if e==0 else 0)+r(.03)))
    return g,by,cx,cy
def cosas_mesa(g,L):                                           # placas, microfonos, carpetas y vasos sobre la mesa
    for i,(x,y) in enumerate(L):
        g.G(x-11,y+2,x+11,y+9,ORO,.08,.3,.3); g.R(x-7,y+5,x+7,y+5,NOG[4]); g.R(x-9,y-6,x+3,y,BLA[0]); g.R(x-7,y-4,x+1,y-4,GRI_[3]); g.R(x-7,y-2,x-1,y-2,GRI_[3])
        g.G(x+7,y-3,x+11,y-1,NEG,.2,.3,.3); [g.px(x+9+round(j*j*.03),y-3-j,FIE[1]) for j in range(9)]; mancha(g,x+12,y-13,2,2.6,lambda a:1,NEG,a=.1); g.px(x+11,y-14,GRI_[0])
def atril():
    g=Fa(54,82,4); by=76; suelo(g,8,46,by-1,5,125)
    for y in range(26,by): a=round(3*math.sin((y-26)/50*math.pi)); [g.px(x,y,ramp(NOG,.18+.30*(x-13)/28+.05*math.sin(y*.5+x*.2)+(.28 if y in(27,by-7) else 0)+r(.03))) for x in range(13+a//2,42-a//2)]
    for y in range(14,26): [g.px(x,y,ramp(NOG,.06+.03*(y-14)+(.3 if y==25 else 0)+r(.03))) for x in range(8+(25-y)//3,47-(25-y)//3)]
    g.G(17,15,37,23,BLA,.05,.2,.2); [g.R(20,17+j*2,33-j*2,17+j*2,GRI_[3]) for j in range(3)]; [g.px(29+round(j*j*.05),14-j,FIE[1]) for j in range(9)]; mancha(g,33,4,2.6,3,lambda a:1,NEG,a=.1); g.px(32,3,GRI_[0]); escudo(g,27,48,.36); return g,by,(12,42,14)
def urna():                                                    # urna de votaciones transparente
    g=Fa(50,74,6); by=68; suelo(g,8,42,by-1,4,120); [linea(g,x,42,x+(-2 if x<25 else 2),by-1,NOG[1],3) for x in (11,37)]; vetas(g,6,38,44,43,PINO,6,.1); g.R(6,43,44,43,PINO[4])
    for y in range(12,38): [g.px(x,y,ramp(['f0faff','c4e4f0','90bcd0'],.15+.35*(x-10)/30+(-.12 if (x+y)%23<4 else 0)+r(.02))) for x in range(10,41)]
    for q in range(8): x,y=12+(q*7)%22,34-(q//3)*4; g.R(x,y-3,x+6,y,BLA[0]); g.R(x+1,y-1,x+5,y-1,BLA[3])
    g.R(9,10,41,13,TER[2]); g.R(9,10,41,10,TER[0]); g.R(20,11,31,11,NEG[3]); g.G(23,4,29,11,BLA,.05,.3,.3); g.R(9,12,9,38,GRI_[1]); g.R(41,12,41,38,GRI_[3]); return g,by,(7,43,12)
def concejo():
    random.seed(202); W,H,YM=736,480,146; S=Salon('municipalidad_p2','Municipalidad: salón del concejo',W,H); f=Fa(W,H,202); muro(f,W,YM); parquet(f,W,H,YM); CX=W//2
    escala_baja(f,26,94,YM,'BAJADA')
    for x0 in (118,542): ventanal(f,x0,76,38,96,x0*.01); marcos(f,x0,76,38,96,3); cortinaje(f,x0,76,38,104,CUR,18)
    for i,cx in enumerate((228,270,466,508)): retrato(f,cx,32,i)
    for x in range(CX-46,CX+47): [f.px(x,y,ramp(CUR,.28+.24*math.sin((x-CX)*.42)+.10*(y-28)/110+r(.03))) for y in range(28,YM-6)]      # pano de fondo del escudo
    f.R(CX-50,25,CX+50,28,ORO[1]); f.R(CX-50,28,CX+50,28,ORO[3]); escudo(f,CX,66,.95); f.txt('CONCEJO',CX-f.ancho('CONCEJO',L3)//2,112,'ffd75a',CUR[4],L3)
    puerta_noble(f,650,694,54,YM,'ALCALDIA')
    for x0 in (118,542):                                       # luz de los ventanales sobre el parquet
        for y in range(YM+8,YM+150):
            for x in range(8,W-8): u=x-(y-YM)*.45-x0; 0<u<76 and u%25>2 and f.mul(x,y,(1.16,1.12,1.02))
    for y in range(YM+120,H-15):                               # pasillo de alfombra terracota
        for x in range(CX-34,CX+35): d=min(x-CX+34,CX+34-x); f.px(x,y,ramp(ORO,.45+r(.1)) if d in(3,4) else ramp(TER,.42+.06*math.sin(y*1.7+x*.4)+.05*math.sin(x*1.9)+(.2 if d==0 else 0)+(-.20 if abs((x-CX)%17-8)+abs((y%22)-11)<3 else 0)+r(.05)))
        f.mul(CX+35,y,.7); f.mul(CX+36,y,.85)
    bordes(f,TER[1:],0,16,CAL[1]); S.fondo(f)
    S.pieza('silla',silla_tapiz(CUR,'sur',NOG)); S.pieza('publico',silla_tapiz(CUR,'norte',NOG)); S.pieza('sillon',sillon_alto())
    w=372; X0=CX-w//2; arc,by,cx,cy=media_luna(w,0); P0=[(cx+round(140*math.cos(a)),cy+round(64*math.sin(a))) for a in [math.radians(q) for q in (-142,-117,-90,-63,-38)]]; cosas_mesa(arc,P0)
    izq,by1,_,_=media_luna(w,1); der,_,_,_=media_luna(w,2); cosas_mesa(izq,[(27,cy+6)]); cosas_mesa(der,[(w-28,cy+6)])
    Y0=YM+34; S.pieza('mesa',(arc,by,(46,w-46,46))); S.pieza('mesa_i',(izq,by1,(4,52,110))); S.pieza('mesa_d',(der,by1,(w-52,w-4,110)))
    S.pon('mesa',X0,Y0+by); S.pon('mesa_i',X0,Y0+by1); S.pon('mesa_d',X0,Y0+by1)
    for i,(x,y) in enumerate(P0): S.pon('sillon' if i==2 else 'silla',X0+x-(24 if i==2 else 18),Y0+y-4+(-2 if i==2 else 0))
    S.pieza('chile',bandera_pie(1,3)); S.pieza('comuna',bandera_pie(0,4)); S.pon('chile',286,YM+16); S.pon('comuna',402,YM+16)
    S.pieza('atril',atril()); S.pon('atril',CX-27,YM+200); S.pieza('urna',urna()); S.pon('urna',620,YM+92)
    for fila in range(2): [S.pon('publico',x,H-74+fila*48) for x in (118,164,210,256,438,484,530,576)]
    S.pieza('gomero',gomero(5,112)); S.pieza('monstera',monstera(3,1.0,HOJA,TER)); S.pon('gomero',10,H-120); S.pon('monstera',W-118,H-34); S.pieza('cinta',cinta(5,CAL)); S.pon('cinta',W-60,H-150); S.pon('cinta',14,H-26)
    S.gente('funcionaria',X0+P0[2][0],Y0+P0[2][1]+2); S.gente('funcionario',150,YM+66)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W,H); S.ent=(60,YM+40); S.sal=(0,0,0,0)
    S.escalera(60,YM+12,'municipalidad','Bajar al patio',(60,YM+38),28,'escala','escala'); S.escalera(672,YM+12,'municipalidad_alcaldia','Entrar a la alcaldía',(672,YM+38),24,'puerta','salida')
    S.punto('atril',CX,YM+222,'El micrófono está prendido. Usted dirá... o mejor no.','Mirar'); S.punto('urna',645,YM+110,'La urna de la última votación: ganó el sí a la feria, y empatado el sí al asado.','Mirar',34); S.punto('retratos',250,YM+18,'Alcaldes de antes. Todos con cara de llevar tres horas de reunión.','Mirar',26); S.punto('concejo',CX,H-64,'SESIÓN ABIERTA. Traiga paciencia y un sándwich.','Mirar',30)
    S.guarda(Q+'02_municipalidad_p2.png')
def sillon_alto():                                             # sillon de respaldo alto tallado, de quien preside
    g=Fa(50,92,5); by=84; suelo(g,8,42,by-1,5,120)
    for y in range(6,60):
        w=17-(3*math.cos((y-6)/9*math.pi/2) if y<15 else 0); [g.px(25+e,y,ramp(NOG,.20+.012*(e+17)+(.24 if abs(e)>w-1.4 else 0)+r(.04)) if abs(e)>w-4 or y<12 else ramp(CUR,.22+.016*(e+13)+.10*math.sin(y*.5)*math.sin(e*.5)+r(.03))) for e in range(-18,19) if abs(e)<=w]
    mancha(g,25,6,7,5,lambda a:1+.12*math.cos(a*5),ORO,a=.12); [g.px(25+a,24+b*10,ORO[1]) for a in (-7,0,7) for b in range(3)]
    for s in (-1,1): g.G(25+s*19-2,40,25+s*19+2,66,NOG,.2,.3,.3); mancha(g,25+s*19,40,4,3.4,lambda a:1,NOG,a=.1); g.R(25+s*15-1,66,25+s*15+2,by-1,NOG[3])
    g.G(9,54,41,68,CUR,.14,.2,.4); g.R(9,68,41,70,NOG[3]); return g,by,(9,41,14)
def alcaldia():
    random.seed(203); W,H,YM=616,416,146; S=Salon('municipalidad_alcaldia','Municipalidad: oficina de la alcaldía',W,H); f=Fa(W,H,203); muro(f,W,YM,2); parquet(f,W,H,YM); CX=W//2
    x0,w,y0,y1=CX-86,172,34,104; ventanal(f,x0,w,y0,y1,1.4)
    t=Image.open('Assets/_Projet/Resources/Decorations/decor_torre_bauer.png').convert('RGBA'); t=t.crop(t.getbbox()); h=66; t=t.resize((round(t.width*h/t.height),h),Image.LANCZOS).load() if 0 else t.resize((round(t.width*h/t.height),h),Image.LANCZOS)
    for j in range(t.height):                                  # la torre real del juego, a lo lejos
        for i in range(t.width):
            p=t.getpixel((i,j)); X,Y=x0+114+i,y1-h-1+j
            if p[3]>127 and y0<=Y<=y1 and X<=x0+w: f.px(X,Y,mez(p[:3]+(255,),(200,220,236,255),.10))
    for q in range(26):                                        # copas de la plaza por delante
        x=x0+6+q*7.2; y=y1-3+3*math.sin(q*1.9); mancha(f,min(x,x0+w-5),y-2,8,6,lambda a,s=q:.86+.16*math.sin(a*5+s),HOJA,a=.18+.05*(q%3)) if y1-y<9 else None
    marcos(f,x0,w,y0,y1,5); cortinaje(f,x0,w,y0,YM-22,VEL,26)
    puerta_noble(f,28,70,54,YM,'CONCEJO')
    a,b=96,158; f.R(a-1,29,b+1,81,ORO[4]); f.G(a,30,b,80,ORO,.10,.35,.35)                                               # llave de la ciudad enmarcada
    [f.px(x,y,ramp(VEL,.30+.3*math.hypot((x-127)/30,(y-55)/24)+r(.04))) for x in range(a+4,b-3) for y in range(34,77)]
    for z in range(0,360,4): q=math.radians(z); [f.px(round(108+(6+e)*math.cos(q)),round(55+(6+e)*math.sin(q)),ORO[(1,0,2)[e]]) for e in (0,1,2)]
    f.R(116,54,146,56,ORO[1]); f.R(116,54,146,54,ORO[0]); f.R(136,57,138,62,ORO[2]); f.R(142,57,144,64,ORO[2]); f.txt('GRACIAS',127-f.ancho('GRACIAS',L3)//2,66,'ffd75a',None,L3)
    mx0,mx1=444,518; f.R(mx0-3,28,mx1+3,80,NOG[4]); f.G(mx0-2,29,mx1+2,79,NOG,.2,.3,.3)                                    # plano del centro
    for y in range(32,77):
        for x in range(mx0+1,mx1): f.px(x,y,ramp(['f4ead0','e0d0aa','c4b088'],.2+.2*((x-mx0)/74)+r(.05)))
    [f.R(mx0+2,y,mx1-2,y+1,BLA[0]) for y in (42,55,68)]; [f.R(x,33,x+1,76,BLA[0]) for x in (456,472,494,508)]; f.G(475,45,492,53,VER,.2,.3,.3); mancha(f,483,49,3,2.4,lambda q:1,CAL,a=.2); mancha(f,472,44,2.6,2.6,lambda q:1,ROJ,a=.1); [f.R(x+48,y,x+53,y+4,TER[(x+y)%3]) for x,y in ((410,45),(415,58),(449,45),(429,58),(437,59),(450,59),(398,46),(463,70),(410,35),(429,35),(450,34))]
    for y in range(YM+8,YM+150):
        for x in range(8,W-8): u=x-(y-YM)*.4-x0; 0<u<w and u%38>2 and f.mul(x,y,(1.15,1.11,1.02))
    ay0,ay1,ax0,ax1=YM+68,H-44,CX-140,CX+140
    for y in range(ay0-3,ay1+4):                               # alfombra grande de lana con grecas
        for x in range(ax0-6,ax1+7):
            e=min(x-ax0,ax1-x,y-ay0,ay1-y)
            if e<0: (x<ax0 or x>ax1) and ay0<=y<=ay1 and (y%3==0) and f.px(x,y,CAL[2]); y>ay1 and f.mul(x,y,.7); continue
            z=(x+y)%16; q=abs((x-ax0)%28-14)+abs((y-ay0)%28-14)
            k=ramp(ORO,.4+r(.12)) if e in(4,5,20,21) else ramp(CAL,.25+r(.08)) if 6<=e<20 and abs(z-8)<3 else ramp(TER,.40+r(.06)) if e<20 else ramp(ORO,.42+r(.1)) if q<3 else ramp(CUR,.42-.10*(q in(8,9))+.05*math.sin(x*1.9+y*.7)+r(.05)); f.px(x,y,k)
    bordes(f,TER[1:],0,16,CAL[1]); S.fondo(f)
    def escritorio():
        g=Fa(204,96,11); by=90; suelo(g,8,196,by-1,6,125); vetas(g,3,36,200,52,NOG,8,.08); g.R(3,36,200,36,NOG[0]); g.R(3,53,200,55,NOG[4]); g.R(3,53,200,53,ORO[2]); g.G(62,38,142,50,CUR,.35,.2,.3); g.R(62,38,142,38,ORO[2])
        for y in range(56,by):
            for x in range(8,196): u=(x-8)%47; v=y-56; e=min(u-4,42-u,v-3,by-59-v); g.px(x,y,ramp(NOG,.26+.13*(x-8)/188+.10*v/34+.05*math.sin(y*.5+x*.04)+(-.14 if e==0 and v<14 else .24 if e==0 else 0)+(.3 if u==0 else 0)+r(.03)))
        escudo(g,102,69,.32); g.G(150,14,184,37,NEG,.2,.3,.3); g.G(152,16,182,34,['cfeeff','6ab4e0','2a6aa0'],.1,.4,.4); g.R(163,38,171,42,NEG[2]); [g.R(156,20+q*4,174-q*5,20+q*4,'ffffff') for q in range(3)]
        for q in range(9): g.G(14+(q%2)*2,42-q*3,40+(q%3),44-q*3,BLA if q%3 else CAL,.08,.2,.3)                             # cerro de papeles
        g.G(76,40,96,48,BLA,.05,.2,.2); [g.R(79,42+j*2,92-j*3,42+j*2,GRI_[3]) for j in range(3)]; linea(g,98,48,108,40,ORO[1],2); mancha(g,124,43,6,3,lambda a:1,NOG,a=.1); f_=[(120,30),(124,26),(128,31)]; [linea(g,124,42,a_,b_,VER[3]) for a_,b_ in f_]; [mancha(g,a_,b_,4,3.6,lambda a:.85+.18*math.sin(a*5),ROJ,a=.16) for a_,b_ in f_]
        g.G(48,42,60,48,NEG,.2,.3,.3); mancha(g,54,40,8,3,lambda a:1,NEG,a=.1); return g,by,(8,196,34)
    def maqueta():                                              # maqueta de la plaza nueva sobre mesa de madera
        g=Fa(124,82,13); by=76; suelo(g,10,114,by-1,5,120); [g.G(x,46,x+5,by,PINO,.2,.3,.3) for x in (12,106)]; vetas(g,5,40,118,47,PINO,7,.1); g.R(5,47,118,47,PINO[4])
        for y in range(14,41):
            for x in range(9+(40-y)//3,115-(40-y)//3): d=math.hypot((x-62)/42,(y-27)/11.5); g.px(x,y,ramp(CAL,.25+r(.06)) if .86<d<1.0 or d<.26 or abs(abs((x-62)/3.4)-abs(y-27))<1.2 else ramp(VER,.28+.10*math.sin(x*.7+y)+r(.08)))
        for q in range(13): a=q/13*6.28; x,y=62+35*math.cos(a),25+8.6*math.sin(a); mancha(g,x,y-3,4.4,4.6,lambda z,s=q:.88+.14*math.sin(z*5+s),HOJA,a=.16); g.R(round(x),round(y+1),round(x),round(y+3),NOG[2])
        g.G(58,17,66,27,CAL,.05,.3,.4); g.R(9,41,115,41,'ffffff'); [g.px(x,y,mez(g.P[x,y],(255,255,255,255),.20)) for x in range(22,104) for y in range(14,40) if (x+y)%43<6 and g.im.getpixel((x,y))[3]]; g.G(50,49,74,55,ORO,.1,.3,.3); g.R(54,52,70,52,NOG[4]); return g,by,(8,116,22)
    def librero():
        g=Fa(100,130,17); by=122; suelo(g,6,92,by-1,4,120); g.G(5,10,93,by,NOG,.24,.2,.25); g.R(3,7,95,12,NOG[1]); g.R(3,7,95,7,NOG[0]); g.R(3,12,95,12,NOG[4])
        for q in range(4):
            y=17+q*25; g.R(9,y,89,y+21,NOG[5]); x=10
            while x<82:
                if random.random()<.16: mancha(g,x+5,y+15,4.5,5.5,lambda a:1,(ORO,TER,VER)[q%3],a=.12); x+=12; continue
                w=random.choice((4,5,6)); k=random.choice((CUR,VEL,ORO,CAL,AZU,TER)); h=random.randint(14,19); g.G(x,y+21-h,x+w-1,y+21,k,.2,.4,.2); g.R(x+1,y+24-h,x+w-2,y+24-h,ORO[0]); x+=w
            g.R(7,y+22,91,y+24,NOG[1]); g.R(7,y+24,91,y+24,NOG[4])
        return g,by,(5,93,16)
    S.pieza('escritorio',escritorio()); S.pieza('sillon',sillon_alto()); S.pieza('visita',silla_tapiz(VEL,'norte',NOG)); S.pieza('maqueta',maqueta()); S.pieza('librero',librero()); S.pieza('chile',bandera_pie(1,3)); S.pieza('comuna',bandera_pie(0,4)); S.pieza('sofa',sofa(VEL,92)); S.pieza('gomero',gomero(6,112)); S.pieza('monstera',monstera(4,.95,HOJA,TER)); S.pieza('cinta',cinta(5,CAL))
    S.pon('sillon',CX-25,YM+52); S.pon('escritorio',CX-102,YM+106); S.pon('visita',CX-62,YM+146); S.pon('visita',CX+26,YM+146); S.pon('chile',CX-140,YM+18); S.pon('comuna',CX+92,YM+18); S.pon('librero',W-100,YM+16); S.pon('maqueta',W-142,H-96); S.pon('sofa',20,H-112); S.pon('gomero',6,H-176); S.pon('monstera',W-120,H-22); S.pon('cinta',14,H-24); S.pon('cinta',W-60,H-176)
    S.gente('funcionaria',CX,YM+50)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W,H); S.ent=(52,YM+40); S.sal=(0,0,0,0)
    S.escalera(52,YM+12,'municipalidad_p2','Volver al salón',(52,YM+38),26,'salida','puerta')
    S.punto('alcaldesa',CX,YM+156,'Alcaldesa: cuénteme rapidito, que en cinco minutos me toca otra reunión sobre las reuniones.','Hablar',40); S.punto('maqueta',W-80,H-74,'La maqueta de la plaza. El gato de la oficina ya se sentó encima dos veces.','Mirar',36); S.punto('llave',128,YM+18,'La llave de la ciudad. No abre ninguna puerta, ya probaron.','Mirar',26); S.punto('plano',481,YM+18,'El plano del centro. Un alfiler rojo marca el mejor pan amasado.','Mirar',24)
    S.guarda(Q+'02_municipalidad_alcaldia.png')
if __name__=='__main__':
    import sys; W_=sys.argv[1:] or ['concejo','alcaldia']; [globals()[k]() for k in W_]
