# Pool El Taco Chueco, calle Yungay: porton blanco de fierro entre muros de adobe pintado y el galpon asomado atras (como el lugar que mostro el dueño), arreglado y con letrero LED.
import sys; sys.path[:0]=['Reports/Dispatch/arte/fachadas','Reports/Dispatch/arte/interiores']
from casino import *
BLN=['ffffff','eef3f6','d3dde3','aebbc4','84929d','5a6772']; ADO=['f6dcb0','e6c08a','cfa06a','ac7c4c','7e5834']; VRD=['8fd8c8','3f9f94','24706c','164c4c','0c3032']; NOG2=['c08a5a','98623a','744626','55311a','3a2010']; KB=['f8c820','2458d0','e02c30','7a34b4','f47c20','149458']
def bolon(f,cx,cy,R0,k,num=None):
    kk=c(k)[:3]; ks=['ffffff',k,'%02x%02x%02x'%tuple(int(v*.72) for v in kk),'%02x%02x%02x'%tuple(int(v*.38) for v in kk)]
    for y in range(int(cy-R0),int(cy+R0)+2):
        for x in range(int(cx-R0),int(cx+R0)+2):
            u,v=(x-cx)/R0,(y-cy)/R0; d=math.hypot(u,v)
            if d<=1.03: f.px(x,y,ramp(ks,max(0,min(.99,.36+.42*(u*.5+v*.75)+(.18 if d>.86 and u+v>0 else 0)-(.30 if math.hypot(u+.4,v+.45)<.26 else 0)+r(.03)))))
    if num:
        for y in range(-3,4):
            for x in range(-3,4):
                if math.hypot(x,y)<3.5: f.px(round(cx+x),round(cy+y),'fbf6ea')
        f.txt(num,round(cx)-1,round(cy)-2,'14121a',None,L3)
def pool():
    W,H=152,120; f=Fa(W,H,48); B=110; cx=76
    # galpon de atras: techo de zinc a dos aguas y fronton de tabla pintada
    for y in range(18,60):
        for x in range(18,135):
            u=abs(x-cx)/58; top=20+round(20*u); 
            if top<=y<top+5: f.px(x,y,ramp(['f4f7f9','d3dbe0','aeb9c0','8a969f','69757e'],max(0,min(.99,.10+.16*(y-top)+.20*(x>cx)+(.2 if x%6==0 else 0)+r(.02)))))
            elif y>=top+5 and u<.97: f.px(x,y,ramp(VRD,max(0,min(.99,.36+.10*(x-18)/117+(.24 if x%7==0 else -.10 if x%7==1 else 0)+(.22 if y<top+9 else 0)+r(.03)))))
    for s in(-1,1):                                               # arbol que asoma detras
        for q in range(26):
            a=random.uniform(0,6.28); d=random.uniform(0,1)**.6; X,Y=cx+s*62+math.cos(a)*13*d,40+math.sin(a)*12*d; g=random.uniform(3,5)
            for j in range(-5,6):
                for i in range(-5,6):
                    if math.hypot(i,j)<g*(.8+.2*math.sin(math.atan2(j,i)*5+q)): f.px(round(X+i),round(Y+j),ramp(['c2f08a','7cc84e','459640','25683a','123c2a'],max(0,min(.99,.40+.026*(X+i-cx-s*62)+.03*(Y+j-40)+(.16 if (i*3+j*5)%7==0 else 0)+r(.08)))))
    # muro de adobe estucado y pintado, tope redondeado con teja
    for x in range(4,W-4):
        on=round(1.2*math.sin(x/13)+.7*math.sin(x/5.1))*0
        for y in range(56+on,B+1): f.px(x,y,ramp(ADO,max(0,min(.99,.12+.10*(x/W)+.20*(y-56)/50+.03*math.sin(x/9+2*math.sin(y/7))+r(.03)))) if y<B-13 else ramp(VRD,max(0,min(.99,.24+.03*(y-B+13)+.10*x/W+r(.03)))))
        f.px(x,B-14,'fff0d0'); u=(x-4)%6
        for j in range(5): f.px(x,53+j,ramp(['f0a070','d97b4c','bd5b36','984428','6f2f1e'],max(0,min(.99,(.10,.05,.25,.45,.70,.9)[u]+.06*j+r(.04)))))
        f.px(x,58,'5a2818'); [f.mul(x,59+j,.70+.07*j) for j in range(4)]
    # pilares del porton
    x0,x1=34,117
    for X in(x0-10,x1+1):
        for y in range(47,B+1):
            for i in range(10): f.px(X+i,y,ramp(ADO,max(0,min(.99,.02+.065*i+.12*(y-47)/60+r(.03)))) if y<B-13 else ramp(VRD,.12+.07*i+r(.02)))
        f.R(X-2,44,X+11,47,'fff0d0'); f.R(X-2,48,X+11,48,'a87848'); f.px(X-2,44,'ffffff'); [f.mul(X+10,y,.72) for y in range(49,B+1)]
    # porton blanco de fierro: dos hojas, puerta chica abierta a la izquierda del medio
    for y in range(52,B-1):
        for x in range(x0,x1+1):
            hoja=0 if x<cx else 1; a=x0 if hoja==0 else cx; b=cx-1 if hoja==0 else x1; e=min(x-a,b-x,y-52,B-2-y); p=(x-a)%7
            t=.12+.10*(x-x0)/83+.12*(y-52)/53+(.20 if p==0 else -.08 if p==1 else 0)+r(.015)
            if e<2: t=.04 if (x-a<2 or y-52<2) else .50
            elif e==2: t=.62
            if y in(78,79): t=.05 if y==78 else .55
            f.px(x,y,ramp(BLN,max(0,min(.99,t))))
    f.R(cx-1,52,cx,B-2,BLN[4])
    for y in(60,72,92,101): f.R(x0,y,x0+2,y+2,BLN[5]); f.R(x1-2,y,x1,y+2,BLN[5])
    for x in range(x0+2,x1-1,5): f.R(x,48,x,51,BLN[2]); f.px(x,47,BLN[0]); f.px(x+1,49,BLN[4])
    f.R(x0,50,x1,50,BLN[1])
    # puerta de paso, abierta: se ve la luz y una mesa
    a,b=cx+3,cx+24
    for y in range(62,B-1):
        for x in range(a,b+1):
            d=math.hypot((x-(a+b)/2)/13,(y-84)/28); f.px(x,y,ramp(['fff0b8','f8bc60','b06a34','4a2a24'],max(0,min(.99,.06+.62*d+r(.03))))); f.VID.add((x,y))
    f.R(a-1,61,b+1,61,BLN[5]); f.R(a-1,61,a-1,B-2,BLN[5]); f.R(b+1,61,b+1,B-2,BLN[1])
    for y in range(86,92): [f.px(x,y,ramp(['7fe0b0','37a878','1f7d58'],.2+.12*(y-86))) for x in range(a+3,b-1)]
    f.R(a+2,92,b-1,94,NOG2[2]); f.R(a+2,92,b-1,92,NOG2[0]); f.R(a+4,95,a+5,B-4,NOG2[3]); f.R(b-4,95,b-3,B-4,NOG2[3]); [f.px(a+6+q*3,87+(q%2)*2,k) for q,k in enumerate(('ffffff','f8c820','e02c30','2458d0'))]
    f.R(a+5,64,b-4,66,'2c3a3a'); f.R(a+6,67,b-5,67,'fff8d0'); f.LUZ|={(x,67) for x in range(a+6,b-4)}
    f.R(cx-9,80,cx-3,83,BLN[5]); f.R(cx-9,80,cx-3,80,BLN[1])
    # letrero LED sobre el galpon, con dos tacos cruzados y bolas
    for s in(-1,1):
        for q in range(161):
            t=q/160; X=cx-s*64+s*128*t; Y=47-43*t; g=1.9-1.0*t
            for e in(-1,0,1): 
                if abs(e)<=g: f.px(round(X),round(Y+e),ramp((['fff0c8','f0cc88','c08a48'] if .42<t<.93 else ['ffffff','c8e4ff','4a90cc'] if t>=.93 else ['e8584a','a02028','5c0e18']),.15+.32*(e+1)))
    for y in range(6,41):
        for x in range(31,122):
            u,v=(x-cx)/43,(y-23)/16.5; d=(abs(u)**3+abs(v)**2.6)**(1/2.8)/(1-.03*math.cos(u*11))
            if d<=1: f.px(x,y,ramp(OR,.10+.38*(u+v+2)/2) if d>.93 else OR[5] if d>.885 else ramp(['1f8f6c','136048','0a3c30','062620'],max(0,min(.99,.10+.62*math.hypot(u*.8,v)+r(.03)))))
    t='POOL'; grande(f,t,cx-f.ancho(t)-1,10,['ffffff','fff2a8','ffd040','f09a20'],'04140f')
    f.LUZ|={(x,y) for x in range(cx-f.ancho(t)-1,cx+f.ancho(t)+1) for y in range(10,26) if f.P[x,y][0]>200 and f.P[x,y][1]>140}
    t='EL TACO CHUECO'; f.txt(t,cx-f.ancho(t,L3)//2,29,'d8fff0','04140f',L3); f.LUZ|={(x,y) for x in range(cx-36,cx+37) for y in range(29,34) if f.P[x,y][:3]==(216,255,240)}
    for q in range(28):
        t=2*math.pi*q/28; u,v=math.cos(t),math.sin(t); e=(abs(u)**3+abs(v)**2.6)**(-1/2.8)*.905*(1-.03*math.cos(u*11)); x,y=round(cx+43*u*e),round(23+16.5*v*e); k=('fff6c0','8affd8')[q%2]; NE(f,x,y,k); halo(f,x,y,k,2,.35)
    bolon(f,43,21,5.2,'e02c30'); bolon(f,109,21,5.2,'2458d0')
    for X in(x0-10,x1+1): bolon(f,X+4.5,38,6,('f8c820','26262e')[X>cx],'18'[X>cx])
    # muros laterales: afiches y planta
    for X,k,n,t in((9,['ffb0a0','e04438','8a1c22'],'f8c820','BOLA'),(131,['c8b0ff','7a4ac0','3c1c74'],'149458','OCHO')):
        f.R(X-1,64,X+13,86,NOG2[4]); f.R(X-1,64,X+13,64,NOG2[0]); f.G(X,65,X+12,85,k,.05,.4,.4); bolon(f,X+6,77,4.6,n); f.txt(t,X+6-f.ancho(t,L3)//2,67,'ffffff',None,L3) if f.ancho(t,L3)<14 else None; [f.mul(x,87,.72) for x in range(X,X+15)]
    f.abierto(x1-31,54) if 0 else None; f.farol(x0-7,60); f.farol(x1+4,60); f.tarjetas(x0-8,82)
    for X in(12,W-13):                                            # maceteros con suculentas
        for q in range(15):
            a=-math.pi*(q+.5)/15; L=9+2*math.sin(q*2.3)
            for j in range(int(L*2)): t=j/(L*2); x,y=X+math.cos(a)*L*t*.8,B-6+math.sin(a)*L*t; w=1.5*(1-t); [f.px(round(x+e*abs(math.sin(a))),round(y+e*abs(math.cos(a))),ramp(['d0f49a','7cc84e','459640','1e5a34'],max(0,min(.99,.25+.35*(q%2)+.2*e-.15*t+r(.05))))) for e in(-1,0,1) if abs(e)<=w]
        for j in range(8): w=6-j//3; [f.px(X+i,B-5+j,ramp(['f0a070','c8683c','8a4024','5a2414'],max(0,min(.99,.10+.5*(i+w)/(2*w)+(.25 if j==0 else 0)+r(.03))))) for i in range(-w,w+1)]
    f.R(x0-1,B-1,x1+1,B,'c8c4bc'); f.R(x0-1,B,x1+1,B,'8a8680')
    f.piso(6,W-7,B+1,120); return f,[(31,6,121,40)]
if __name__=='__main__':
    f,l=pool(); V=f.variantes('Reports/Dispatch/arte/fachadas/facade_pool_taco_vicuna',l)
    S=Image.new('RGBA',(f.W*3+40,f.H*2+30),(120,124,130,255)); [S.alpha_composite(v,(10+(i%3)*(f.W+10),10+(i//3)*(f.H+10))) for i,v in enumerate(V)]
    S.resize((S.width*3,S.height*3),0).save('Reports/QA_Capturas/fachada_pool.png')
