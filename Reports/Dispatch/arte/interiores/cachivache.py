# Tienda El Cachivache: bicicletas para arrendar, recuerdos y pizarra de paseos. Dibujada desde cero (muro rojo como la casa de hoy).
from barrio import *
def casco(f,x,y,n):
    k=P(('rojo','azul','oro','verde','lila','blanco')[n%6]); disco(f,x+7,y-3,7.5,8,lambda X,Y,d: ramp(k,.05+.6*d+.02*(X-x)) if Y<=y-2 else None); [f.R(x+3+q*4,y-9+abs(q-1),x+4+q*4,y-5,k[-1]) for q in range(3)]; f.R(x,y-1,x+15,y,k[-1]); f.R(x,y-1,x+15,y-1,k[0]); return 18
def llama(f,x,y,n):                                             # llamita de lana
    k=[BLA,CRE,P('cafe'),PINO][n%4]; f.G(x+2,y-8,x+12,y-3,k,.05,.3,.3); f.G(x+10,y-15,x+13,y-7,k,.05,.3,.3); f.R(x+13,y-14,x+15,y-12,k[2]); f.px(x+13,y-14,NEG[4]); f.R(x+10,y-17,x+10,y-16,k[1]); f.R(x+12,y-17,x+12,y-16,k[1]); [f.R(q,y-3,q+1,y,k[3]) for q in (x+3,x+6,x+9,x+11)]; f.R(x+4,y-9,x+9,y-6,P(('rojo','turq','oro','rosa')[n%4])[1]); f.R(x+4,y-7,x+9,y-7,'fff2d0'); return 19
def jarro(f,x,y,n):
    k=[COB,P('cafe'),['f0b080','c87848','985030','683018']][n%3]; disco(f,x+5,y-5,5.5,5.5,lambda X,Y,d: ramp(k,.1+.6*d)); f.R(x+3,y-13,x+7,y-9,k[1]); f.R(x+2,y-14,x+8,y-13,k[0]); [f.px(x+1+q,y-5+(q%2),('fff2d0','8ff0e0')[n%2]) for q in range(9)]; return 13
def iman(f,x,y,n): k=P(('turq','oro','rosa','verde','naranja','azul')[n%6]); f.G(x,y-10,x+9,y-1,k,.05,.4,.3); disco(f,x+4.5,y-6,2.4,2.4,lambda X,Y,d:'fffbe0'); f.R(x+2,y-3,x+7,y-3,k[-1]); return 12
def bici(k,seed=3,w=96):
    g=Fa(w+4,66,seed); by=60; suelo(g,6,w-4,by-1,4,120); a,b=(20,by-17),(w-20,by-17)
    def rueda(cx,cy):
        disco(g,cx,cy,17,17,lambda X,Y,d: NEG[3] if d>.88 else NEG[1] if d>.80 else GRI[0] if d>.70 else None)
        for q in range(0,360,30): t=math.radians(q); linea(g,cx,cy,round(cx+13*math.cos(t)),round(cy+13*math.sin(t)),GRI[1],1)
        disco(g,cx,cy,2.6,2.6,lambda X,Y,d: GRI[3])
    rueda(*a); rueda(*b); m=(w//2-2,by-16); s=(w//2-12,by-40); h=(w-30,by-41); K=P(k)
    for p,q in ((a,m),(a,s),(m,h),(s,h),(m,s)): linea(g,p[0],p[1]+1,q[0],q[1]+1,K[-1],3); linea(g,*p,*q,K[1],2); linea(g,p[0],p[1]-1,q[0],q[1]-1,K[0],1)
    linea(g,h[0]-1,h[1]-6,b[0],b[1],K[1],3); linea(g,h[0]-1,h[1]-7,h[0]+9,h[1]-11,NEG[1],3); g.R(h[0]+7,h[1]-14,h[0]+14,h[1]-10,NEG[2]); linea(g,s[0],s[1],s[0]-2,s[1]-7,GRI[2],2); g.R(s[0]-10,s[1]-11,s[0]+6,s[1]-8,NEG[1]); g.R(s[0]-10,s[1]-11,s[0]+6,s[1]-11,NEG[0])
    disco(g,m[0],m[1],5,5,lambda X,Y,d: GRI[1] if .5<d else GRI[3]); linea(g,*m,m[0]+6,m[1]+8,NEG[2],2); g.R(m[0]+3,m[1]+8,m[0]+11,m[1]+9,NEG[3]); return g,by,(6,w-4,12)
GRI=['e2e6ea','c0c7ce','9aa3ac','76808a','545d67','383f48']
def mural(f,W,YM):
    x0,y0,x1,y1=150,34,362,YM-24; NO=['2a3a78','4a4a9a','8a5aa8','e88a6a','ffc070']
    def fondo(x,y): return ramp(NO,(y-y0)/(y1-y0)*1.05+r(.02))
    caja(f,x0-4,y0-4,x1+4,y1+4,NOG,.2,.3,.3)
    for y in range(y0,y1+1):
        for x in range(x0,x1+1): f.px(x,y,fondo(x,y))
    for _ in range(46): x,y=random.randint(x0+2,x1-2),random.randint(y0+1,y0+26); f.px(x,y,'fffbe0')
    disco(f,(x0+x1)/2,y1-20,24,22,lambda X,Y,d: ramp(['fff6c0','ffd45a','f09a30'],.05+.9*d) if Y<y1-6 else None)
    for q in range(16): t=math.pi+q*math.pi/15; cx,cy=(x0+x1)/2,y1-20; linea(f,round(cx+28*math.cos(t)),round(cy+26*math.sin(t)),round(cx+(38 if q%2 else 33)*math.cos(t)),round(cy+(35 if q%2 else 31)*math.sin(t)),'ffe08a',2)
    for ks,b,a,p,s in ((['b06a8a','8a4a78','5c2f5c'],y1-20,13,.045,0),(['e0804a','b85838','843424','561e1a'],y1-10,10,.062,2),(['8ab04a','5a8438','34582a'],y1-3,4,.09,1)):
        for x in range(x0,x1+1):
            t=round(b-a*abs(math.sin(x*p+s))-a*.5*abs(math.sin(x*p*2.3+s)))
            for y in range(max(y0,t),y1+1): f.px(x,y,ramp(ks,.05+.6*(y-t)/(y1-t+6)+(.18 if (x+y*2)%13<3 else 0)+r(.03)))
    for cx in (x0+20,x1-22):
        for j in range(30): [f.px(cx+i,y1-j,ramp(VER,.15+.09*(i+4)+(.15 if i%3==0 else 0))) for i in range(-4,5) if j<27 or abs(i)<30-j]
        disco(f,cx,y1-33,5,4,lambda X,Y,d: ['ffffff','ffd0e4','ff8ab8'][min(2,int(d*3))]); f.px(cx,y1-33,'ffd040')
def exhibidor():                                                 # exhibidor de pie con los tacos de pool en venta
    from pool_taco import bolita
    f=Fa(66,112,71); by=106; suelo(f,6,59,by-1,5,125)
    for y in range(12,by-6):
        for x in range(6,60):
            u=(x-33)/27; top=12+round(9*u*u) if y<22 else 0
            if y>=top: f.px(x,y,ramp(NOG,max(0,min(.99,.26+.05*math.sin(y/9+3*math.sin(x/4.))+.18*(x-6)/54+(-.2 if y==top or x==6 else .3 if x==59 else 0)+r(.03)))))
    f.G(10,28,55,90,['3a6e6a','245250','12302f'],.2,.3,.4); [f.mul(x,28+j,.6+.12*j) for x in range(10,56) for j in range(3)]
    f.txt('TACOS',33-f.ancho('TACOS')//2,18,['fffbe0','ffd75a'],'2a1408')
    for q,(cu,hi) in enumerate(((['ffd79a','d9924a','8a4a20'],'2c9a68'),(['f0906a','b8482c','5c180c'],'3458c0'),(['6a5a9a','30205a','120a28'],'e8ecf4'),(['ffd79a','d9924a','8a4a20'],'2c9a68'),(['6a5a9a','30205a','120a28'],'e8ecf4'))):
        x=14+q*9
        for y in range(31,88): t=(y-31)/57; ks=['ffffff','e0d8c8','b0a898'] if t<.04 else ['fff0c8','f0cc88','a87838'] if t<.55 else [hi,hi,'20282e'] if t<.68 else cu; [f.px(x+e,y,ramp(ks,.1+.4*e)) for e in range(2 if t<.45 else 3)]; f.mul(x+3,y,.7)
        t<.9 and None
    for y in(38,80): f.G(9,y,56,y+3,NOG,.05,.3,.5); f.R(9,y,56,y,NOG[0])
    f.G(4,by-14,61,by-4,NOG,.15,.3,.5); f.R(4,by-14,61,by-14,NOG[0]); f.R(4,by-4,61,by-3,NOG[5]); [bolita(f,14+q*9,by-17,(1,2,3,8,6)[q],3) for q in range(5)]; return f,by,(5,60,16)
def cachivache():
    def deco(f,W,YM):
        f.G(8,10,W-9,YM-28,['f07060','cc3a36','a42428','74141e'],.18,.14,.22,.025); mural(f,W,YM); letrero(f,'EL CACHIVACHE',256,10,'nogal',ORO,0)
        pizarra(f,390,34,96,58,'PASEOS',['AL CERRO','A LAS ESTRELLAS','A CABALLO'])
        caja(f,24,38,122,44,NOG,.2,.3,.3); [ (f.R(x+6,44,x+7,48,GRI[3]),casco(f,x,60,i+1)) for i,x in enumerate((28,52,76,100))]; [f.mul(x,45+j,.75) for x in range(26,122) for j in range(2)]
        f.txt('CASCOS',73-f.ancho('CASCOS',L3)//2,30,'fff2d0',P('rojo')[-1],L3)
        for i in range(5): X=30+i*19; f.G(X,66,X+13,76,P(('oro','turq','rosa','verde','naranja')[i]),.0,.3,.3); f.R(X+2,71,X+11,74,P('nogal')[3]); disco(f,X+7,69,1.8,1.8,lambda a,b,d:'fffbe0')    # postales
    S=tablero('tienda_cachivache','Tienda El Cachivache','rojo','nogal',('damero',COB,['f0c090','d09860','a87040','7c4c28'],28),512,384,108,'nogal','PURAS COSAS','turq',1,deco)
    S.pieza('meson',vitrina(168,'nogal','pino',jarro,iman,1,5)); S.pieza('estante',estante(92,3,'pino',(llama,jarro,llama),22,'crema','RECUERDOS','rojo',4)); S.pieza('gondola',gondola(92,'pino',jarro,llama,6)); S.pieza('postal',gondola(70,'azul',iman,paquete,3))
    for i,k in enumerate(('azul','oro','verde','rosa')): S.pieza(f'bici{i}',bici(k,i+2))
    S.pieza('verde',maceta(COB,['ffffff','ffd0e4','ff8ab8'],1.15,6)); S.pieza('cactus',cactus(VER,3,3,52))
    S.pon('meson',176,204); S.pon('estante',14,232); S.pon('verde',12,142); S.pon('cactus',452,146)
    for i,(x,y) in enumerate(((392,196),(392,246),(392,296),(392,346))): S.pon(f'bici{i}',x,y)
    S.pon('gondola',30,316); S.pon('postal',224,292); S.pon('verde',336,364) if 0 else None
    S.pieza('exhibidor',exhibidor()); S.pon('exhibidor',96,168); S.punto('tacos',129,182,'@tienda_tacos','Ver los tacos de pool',28)
    S.gente('dependiente',240,164); S.punto('meson',250,216,'Arriendo bicis, vendo llamitas y regalo consejos: suba el cerro antes del almuerzo, no después.','Hablar'); S.punto('bicis',384,266,'La azul frena. Las otras... tienen personalidad.','Mirar'); S.punto('recuerdos',62,246,'Llamitas de lana. Una lo mira feo.','Mirar'); S.guarda(Q+'38_cachivache.png')
if __name__=='__main__': cachivache()
