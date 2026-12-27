# Piezas con silueta organica: nada de cajas ni circulos sueltos (pedido del dueño 2026-12-27)
from tienda import *
def mancha(f,cx,cy,rx,ry,borde,ks,luz=(-.5,-.6),a=.32,k=.42,filo=.9):  # volumen con contorno irregular: borde(angulo)->radio relativo
    for Y in range(int(cy-ry*1.5),int(cy+ry*1.5)+1):
        for X in range(int(cx-rx*1.5),int(cx+rx*1.5)+1):
            u,v=(X-cx)/rx,(Y-cy)/ry; d=math.hypot(u,v); R0=borde(math.atan2(v,u))
            if d<=R0:
                e=d/R0; t=a+k*(-(u*luz[0]+v*luz[1]))+(.30 if e>filo and u*luz[0]+v*luz[1]<0.1 else 0)-(.16 if e>filo and u*luz[0]+v*luz[1]>.25 else 0); f.px(X,Y,ramp(P(ks),max(0,min(.99,t+r(.04)))))
def cojin(f,cx,cy,w,h,ks,pat=0):                                  # cojin con puntas y pliegues
    ks=P(ks)
    for Y in range(cy-h,cy+h+1):
        for X in range(cx-w,cx+w+1):
            u,v=(X-cx)/w,(Y-cy)/h; lim=.80+.20*abs(v)**2.4; lim2=.76+.24*abs(u)**2.4
            if abs(u)<=lim and abs(v)<=lim2:
                pl=.12*math.sin(math.atan2(v,u)*8)*(math.hypot(u,v)>.55); t=.26+.20*u+.24*v+pl+(.22 if abs(u)>lim-.12 or abs(v)>lim2-.14 else 0)-(.18 if u<-.5 and v<-.4 else 0)+(.22 if pat and (X+Y)%5==0 else 0); f.px(X,Y,ramp(ks,max(0,min(.99,t+r(.04)))))
    f.px(cx,cy,ks[-1]); f.px(cx-1,cy,ks[1])
def bola(f,cx,cy,R0,ks,n=0,rx=1.0):                                # bola de helado: rugosa, con falda que cae y vetas de la cuchara
    fa=n*1.7; mancha(f,cx,cy+R0*.55,R0*1.12*rx,R0*.42,lambda a:.92+.13*math.sin(a*7+fa)+.05*math.sin(a*11),ks,a=.50,k=.30)
    mancha(f,cx,cy,R0*rx,R0*.92,lambda a:.95+.05*math.sin(a*5+fa)+.03*math.sin(a*9),ks,a=.26,k=.42)
    q=P(ks)
    for j in (-.45,-.05,.32):
        for X in range(int(cx-R0*.75),int(cx+R0*.75)):
            u=(X-cx)/R0; y=round(cy+R0*(j+.22*u*u+.05*math.sin(X+fa)))
            if u*u+((y-cy)/R0)**2<.72 and (X+n)%4: f.px(X,y,q[1] if u<0 else q[3])
    f.R(cx-int(R0*.45),cy-int(R0*.62),cx-int(R0*.2),cy-int(R0*.62),'ffffff'); f.px(cx-int(R0*.55),cy-int(R0*.5),'ffffff')
def barquillo(f,cx,y0,h,w=5):
    for j in range(h):
        e0=max(0,w*(1-j/h))
        for e in range(-int(e0),int(e0)+1): f.px(cx+e,y0+j,ramp(PINO,.18+.05*(e+w)+(.32 if (e+j)%4==0 or (e-j)%4==0 else 0)))
def frutilla(f,cx,cy,R0,seed=0):
    ks=['ff9a8a','f2403c','c41c2c','8a1022','500814']
    for Y in range(-R0,int(R0*1.25)+1):
        t=(Y+R0)/(R0*2.3); w=R0*(.80+.9*t if t<.24 else 1.02*max(0,1-((t-.24)/.80)**1.7))
        for X in range(-int(w),int(w)+1): s=(X*2+Y*3+seed)%9==0 and abs(X)<w-1; f.px(cx+X,cy+Y,'ffe9a8' if s else ramp(ks,.16+.30*(X+w)/(2*w+.1)+.28*t+r(.04)))
    f.R(cx-R0//2,cy-R0//3,cx-R0//2+1,cy-R0//3+1,'ffd8d0')
    for a in range(-3,4): linea(f,cx,cy-R0-1,cx+a*R0//4,cy-R0+3-abs(a)//2,VER[1+abs(a)%3])
    linea(f,cx,cy-R0,cx+1,cy-R0-4,VER[3])
def silla_tapiz(ks,cara,met=NEG,seed=8):                           # silla acolchada de respaldo curvo y patas finas de fierro
    ks=P(ks); f=Fa(40,64,seed); by=58; suelo(f,7,32,by-1,4,110); lat=cara in('este','oeste'); m=1 if cara=='este' else -1; X=lambda x: x if m==1 else 39-x
    if lat:
        for a,b in ((9,7),(29,32),(13,14),(26,27)): linea(f,X(a),38,X(b),by-(0 if a in(9,29) else 5),met[2 if a in(9,29) else 3],2 if a in(9,29) else 1)
        linea(f,X(12),by-10,X(28),by-10,met[3])
        for y in range(5,37):                                      # respaldo visto de costado, con comba
            c=8+2.4*math.sin((y-5)/31*math.pi)-(y-5)*-.03; g=2+2.2*math.sin(min(1,(y-4)/14)*math.pi/2)
            for q in range(round(c-g),round(c+g)+1): f.px(X(q),y,ramp(ks,.12+.55*((q-c+g)/(2*g))+(.12 if y%5==0 else 0)+(.2 if y>32 else 0)+r(.03)))
        for x in range(8,32):                                      # asiento mullido
            t=(x-8)/23; alto=3.6*math.sin(min(1,.18+t*.9)*math.pi)**.5; [f.px(X(x),y,ramp(ks,.10+.62*(y-(33-alto))/(6+alto)+(.10 if (x+y)%6==0 else 0)+r(.03))) for y in range(round(33-alto),40)]
        [f.px(X(x),39,met[2]) for x in range(9,31)]; return f,by,(7,32,14)
    dor=cara=='norte'                                              # norte: se ve la espalda del respaldo
    for a,b in ((9,7),(30,32)): linea(f,a,36,b,by,met[2],2)
    for a,b in ((13,12),(26,27)): linea(f,a,38,b,by-6,met[3])
    def respaldo(y0,y1):
        for y in range(y0,y1):
            t=(y-y0)/(y1-y0); w=13.2*(1-(1-min(1,t*2.1))**2.3)**.5-1.6*max(0,t-.6)
            for e in range(-round(w),round(w)+1):
                u=e/(w+.1); f.px(20+e,y,ramp(ks,.20+.22*u+.18*t+(.24 if abs(u)>.88 else 0)-(.14 if u<-.3 and t<.4 else 0)+((.12 if abs(e)%7==3 else 0) if not dor else (.10 if (e*2+y)%6==0 else 0))+r(.03)))
        for q in ((-6,.45),(0,.40),(6,.45)): 
            if not dor: y=round(y0+(y1-y0)*q[1]); f.px(20+q[0],y,ks[-1]); f.px(19+q[0],y-1,ks[0])
    def asiento():
        for y in range(31,41):
            t=(y-31)/9; w=11+2.6*math.sin(min(1,t*1.4)*math.pi/2)-(2 if y==40 else 0); [f.px(20+e,y,ramp(ks,.08+.50*t+.16*e/w+r(.03))) for e in range(-round(w),round(w)+1)]
    if dor: asiento(); respaldo(14,42)
    else: respaldo(4,33); asiento()
    return f,by,(7,32,14)
def sofa_atras(f,x0,x1,y0,ks):                                     # sofa pequeño al fondo, con brazos curvos y botones
    ks=P(ks); w=x1-x0
    for x in range(x0,x1+1):
        u=(x-x0)/w; top=y0+round(3*math.cos((u-.5)*math.pi*4)*.5+1)
        for y in range(top,y0+14): f.px(x,y,ramp(ks,.12+.035*(y-y0)+.10*abs(math.sin(u*math.pi*3))+(.3 if abs(u*3%1)<.03 else 0)+r(.03)))
    for x in range(x0+3,x1-2): [f.px(x,y,ramp(ks,.05+.09*(y-y0-13)+(.35 if x==(x0+x1)//2 else 0)+r(.03))) for y in range(y0+13,y0+20)]
    for c in (x0+1,x1-1): mancha(f,c,y0+13,6,8,lambda a:.95+.05*math.cos(a*2),ks,a=.30)
    [f.R(x,y0+21,x+2,y0+24,NOG[3]) for x in (x0+2,x1-4)]; [f.px(x0+round(w*q),y0+7,ks[-1]) for q in (.17,.5,.83)]
def guirnalda(f,x0,x1,y,caida=9,paso=17,cs=('ffd75a','ff9ac8','8ff0e0')): # ampolletas en cable
    for x in range(x0,x1): f.px(x,y+round(caida*math.sin((x-x0)/(x1-x0)*math.pi)),NEG[2])
    for i,x in enumerate(range(x0+8,x1-4,paso)):
        Y=y+round(caida*math.sin((x-x0)/(x1-x0)*math.pi)); f.R(x,Y+1,x+1,Y+2,NEG[1]); mancha(f,x,Y+6,2.6,3.6,lambda a:1-.18*(math.sin(a)<-.5),['ffffff','fff2b8',cs[i%len(cs)],'c88020'],a=.10,k=.4)
        [f.px(X,q,mez(f.P[X,q],(255,236,170),.30*(1-math.hypot(X-x,q-Y-6)/11))) for X in range(max(0,x-11),min(f.W,x+12)) for q in range(Y-4,Y+18) if 3.4<math.hypot(X-x,q-Y-6)<11]
def cafetal(f,x,y,n,ks='verde'):                                   # rama con hojas y granos, adorno pintado
    for q in range(n): X=x+q*7; Y=y+round(3*math.sin(q)); linea(f,X,Y,X+7,y+round(3*math.sin(q+1)),VER[3]); s=-1 if q%2 else 1; [linea(f,X+j,Y,X+j+3,Y+s*(6-j),VER[1+j%3]) for j in range(4)]; f.px(X+5,Y-s*2,'e8413c'); f.px(X+6,Y-s*2,'c22430')
