from tienda import *
from tiendas_a import sacos,Q
def cruz(f,x,y,ks,e=1): ks=P(ks); f.R(x-4*e,y-11*e,x+4*e,y+11*e,ks[2]); f.R(x-11*e,y-4*e,x+11*e,y+4*e,ks[2]); f.R(x-3*e,y-10*e,x+3*e,y+10*e,ks[1]); f.R(x-10*e,y-3*e,x+10*e,y+3*e,ks[1]); f.R(x-3*e,y-10*e,x-2*e,y+10*e,ks[0])
def balanza():
    f=Fa(44,84,5); by=79; suelo(f,6,38,by-1,4,120); f.G(8,66,35,by,MET,.1,.3,.4); f.R(10,68,33,72,NEG[1]); f.G(18,24,25,66,BLA,.1,.4,.2); disco(f,22,16,14,14,lambda x,y,d: ramp(MET,.2+.3*d) if d>.72 else 'ffffff'); [f.px(round(22+9*math.cos(a/6*3.14)),round(16-9*math.sin(a/6*3.14)),NEG[2]) for a in range(7)]; linea(f,22,16,28,9,'c22430'); return f,by,(6,38,14)
def farmacia(id,nombre,tit,a,b,num,mat,dice):
    def deco(f,W,YM): letrero(f,tit,256,14,a,BLA); cruz(f,40,40,b,1); cruz(f,472,40,b,1); f.R(196,48,316,72,NEG[2]); f.txt('NÚMERO',206,56,'ffd75a'); grande(f,num,274,54,['ff8a6a','ff4a3a','c82a20'],NEG[4],L3,3)
    S=tablero(id,nombre,'blanco',a,('damero','blanco',b,24) if num!='27' else ('liso','menta',None,26),512,384,104,a,mat,a,1,deco)
    def cosas_(f): frasco(f,14,20,1); frasco(f,24,20,2); f.R(40,10,60,20,BLA[1]); cruz(f,50,15,b,.4) if 0 else f.R(49,11,51,19,P(b)[2]) or f.R(45,14,55,16,P(b)[2])
    pr=lambda *A,**k: cajita(*A,cs=('azul','rojo','menta','lila','oro'),**k)
    S.pieza('meson',vitrina(270,a,'blanco',cajita,frasco,True,4,cosas_)); S.pon('meson',122,212)
    S.pieza('estante_a',estante(98,4,'blanco',[frasco,pr,frasco,cajita],19,None,'REMEDIOS',a,3)); S.pieza('estante_b',estante(98,4,'blanco',[cajita,frasco,botella,pr],19,None,'BELLEZA',b,6)); S.pon('estante_a',14,176); S.pon('estante_b',398,176)
    S.pieza('gondola_a',gondola(104,a,frasco,cajita,3,None)); S.pieza('gondola_b',gondola(104,a,cajita,botella,8,None)); S.pieza('balanza',balanza()); S.pieza('verde',maceta(P('blanco'),None,1.1,8)); S.pieza('banca',sofa(K(b),70))
    S.pon('gondola_a',62,286); S.pon('gondola_b',196,286); S.pon('gondola_a',330,286); S.pon('gondola_b',62,352) if num!='27' else S.pon('banca',40,356); S.pon('balanza',452,250); S.pon('banca',368,356) if num!='27' else S.pon('gondola_b',342,352); S.pon('verde',14,214); S.pon('verde',462,366)
    S.gente('farmaceutica' if 0 else 'optica_ximena' if num=='27' else 'recepcionista',330,178); S.punto('caja',374,226,dice,'Hablar'); S.guarda(Q+{'27':'18_farmacia_alivio','81':'19_farmacia_cataplasma'}[num]+'.png')
def alivio(): farmacia('farmacia_alivio','Farmacia Don Alivio','DON ALIVIO','azul','rojo','27','QUE SE MEJORE','¿Le duele la guata? Primero agüita de menta, después vemos.')
def cataplasma(): farmacia('farmacia_cataplasma','Farmacia La Cataplasma','LA CATAPLASMA','verde','menta','81','SALUD Y FUERZA','Saque número y tome asiento. Aquí se atiende con calma.')
def supermercado():
    def deco(f,W,YM):
        letrero(f,'EL CARRITO COJO',352,12,'rojo')
        for x0,t,k in ((40,'FRUTAS','verde'),(150,'PANADERÍA','oro'),(490,'LÁCTEOS','azul'),(600,'BEBIDAS','rojo')): letrero(f,t,x0+30,22,k,BLA,0); f.R(x0+10,8,x0+10,22,NEG[1]); f.R(x0+50,8,x0+50,22,NEG[1])
    S=tablero('supermercado_cojo','Supermercado El Carrito Cojo','blanco','rojo',('liso','blanco',None,32),704,448,104,'rojo','OFERTAS TODO EL DÍA','rojo',1,deco)
    def refri(prods,rot,k,s):                                    # refrigerador de puertas de vidrio
        f=Fa(128,122,s); by=117; suelo(f,4,124,by-1,5,125); caja(f,3,8,124,by,MET,.12,.25,.3); f.G(4,9,123,24,P(k),.2,.2,.3); f.txt(rot,64-f.ancho(rot)//2,13,'ffffff',P(k)[-1])
        for q in range(3):
            a=7+q*39; f.R(a,28,a+36,by-10,'e8f6fc'); [ (poblar(f,a+2,a+35,46+i*20,prods[(i+q)%len(prods)],i*3+q*5+s),f.R(a,47+i*20,a+36,48+i*20,MET[2])) for i in range(4)]
            for z in range(40):
                for w in (0,1,2): 
                    if a+z//2+4+w<a+36: X,Y=a+z//2+4+w,96-z*1; f.px(X,Y,mez(f.P[X,Y],(255,255,255),.35))
            f.R(a,28,a,by-10,MET[3]); f.R(a+36,28,a+36,by-10,MET[3]); f.R(a+32,60,a+33,80,NEG[1])
        f.R(4,by-8,123,by-3,NEG[2]); [f.R(x,by-6,x+4,by-5,NEG[0]) for x in range(10,118,8)]; return f,by,(3,125,16)
    def caja_():                                                 # caja con cinta
        f=Fa(120,76,5); by=71; suelo(f,3,117,by-1,5,125); f.G(3,36,116,by,P('rojo'),.2,.2,.35); f.R(3,by-3,116,by,NEG[2]); f.R(1,30,118,35,MET[1]); f.R(1,30,118,30,'ffffff'); f.R(6,31,70,34,NEG[1]); [f.R(x,31,x,34,NEG[2]) for x in range(8,70,4)]; [lata(f,12,30,0),bolsa(f,26,30,2),botella(f,42,30,1),pan(f,52,30,0)]
        caja(f,78,10,104,30,NEG,.15,.3,.3); f.R(81,13,101,24,'7ad0f0'); f.R(83,15,95,16,'ffffff'); f.R(108,2,110,30,MET[2]); disco(f,109,5,6,6,lambda x,y,d: ramp(P('oro'),.1+.4*d)); f.txt('1',108,3,'8e1624',None,L3); return f,by,(3,117,26)
    def carrito():
        f=Fa(60,60,5); by=55; suelo(f,8,50,by-1,4,115)
        for y in range(14,38):
            for x in range(6+(y-14)//4,48): f.px(x,y,MET[1] if (x%5==0 or y%5==0) else (0,0,0,40))
        f.R(4,12,50,14,'c22430'); linea(f,48,14,56,6,MET[2],2); f.R(52,4,58,6,'c22430'); linea(f,14,38,16,46,MET[3],2); f.R(12,46,50,47,MET[2]); [disco(f,x,51,3.4,3.4,lambda X,Y,d: NEG[1] if d>.3 else MET[1]) for x in (16,)]; disco(f,46,53,2.6,2.6,lambda X,Y,d: NEG[1] if d>.3 else MET[1]); bol(f,20,22,5,5,'rojo'); bolsa(f,28,30,1); pan(f,12,34,0); return f,by,(8,50,14)
    S.pieza('refri_a',refri([botella,cajita,queso],'LÁCTEOS','azul',3)); S.pieza('refri_b',refri([lata,botella],'BEBIDAS','rojo',5)); S.pon('refri_a',424,176); S.pon('refri_b',562,176)
    S.pieza('pan',estante(120,4,'pino',[pan,queque,pan,torta],20,None,None,None,2)); S.pon('pan',150,172)
    S.pieza('fruta',gondola(116,'pino',fruta,fruta,1)); S.pieza('fruta2',gondola(116,'pino',fruta,fruta,3)); S.pon('fruta',16,176); S.pon('fruta2',16,248)
    for i,(p,q) in enumerate(((lata,bolsa),(cajita,frasco),(bolsa,tarro),(botella,lata))): S.pieza(f'gondola{i}',gondola(120,'rojo',p,q,i+2))
    for i,(x,y) in enumerate(((170,256),(302,256),(434,256),(170,328),(302,328),(434,328))): S.pon(f'gondola{i%4}',x,y)
    S.pieza('caja',caja_()); S.pieza('carrito',carrito()); S.pon('caja',40,376); S.pon('caja',564,376); S.pon('caja',564,296); S.pon('carrito',160,404); S.pon('carrito',208,408); S.pon('carrito',440,406)
    S.gente('garzona_trenza',118,336); S.gente('garzon_joven',640,336); S.punto('caja',100,392,'¿Junta puntos? Yo tampoco. Pase nomás.','Hablar'); S.punto('carrito',220,420,'La rueda de atrás no gira. Nunca ha girado.','Mirar'); S.guarda(Q+'20_supermercado_cojo.png')
def zapateria():
    def deco(f,W,YM):
        letrero(f,'EL CALLO',256,14,'nogal')
        for x0 in (24,356):
            for j in range(2): y=52+j*24; f.R(x0,y,x0+132,y+2,PINO[1]); f.R(x0,y+3,x0+132,y+3,NOG[5]); poblar(f,x0+6,x0+130,y-1,zapato,j*3+x0)
        cx,cy=256,66; disco(f,cx,cy,34,22,lambda x,y,d: ramp(ORO,.3+.2*d) if d>.82 else ramp(['dff0f8','b0ccd8','8aaaba'],.1+.012*(x-cx+34)+(.0 if (x-y)%23>5 else -.12)))
    S=tablero('zapateria_callo','Zapatería El Callo','crema','rojo',('tabla',PINO),512,384,104,'rojo','PASO FIRME','rojo',1,deco)
    def probador():
        f=Fa(70,42,5); by=37; suelo(f,4,66,by-1,4,120); f.G(4,10,65,26,P('rojo'),.1,.25,.4); [f.R(x,10,x,25,P('rojo')[3]) for x in (24,45)]; [disco(f,x,17,1.2,1.2,lambda X,Y,d:P('rojo')[4]) for x in (14,34,55)]; f.R(4,10,65,11,P('rojo')[0]); [f.R(x,27,x+2,by-1,ORO[2]) for x in (7,60)]; return f,by,(4,66,14)
    def cajas(f,x,y,n): ks=P(('naranja','azul','blanco')[n%3]); f.G(x,y-9,x+18,y,ks,.12,.3,.3); f.R(x,y-9,x+18,y-7,ks[0]); f.R(x+5,y-5,x+13,y-2,'ffffff'); return 20
    S.pieza('meson',vitrina(230,'nogal','pino',zapato,zapato,True,4,lambda f:zapato(f,20,20,2))); S.pon('meson',142,206)
    S.pieza('muro_a',estante(98,4,'pino',[zapato,cajas,zapato,cajas],20,None,'DAMAS','rosa',3)); S.pieza('muro_b',estante(98,4,'pino',[cajas,zapato,cajas,zapato],20,None,'VARONES','azul',5)); S.pon('muro_a',14,206); S.pon('muro_b',398,206)
    S.pieza('isla_a',gondola(104,'pino',zapato,cajas,2)); S.pieza('isla_b',gondola(104,'pino',zapato,zapato,4)); S.pieza('banqueta',probador()); S.pieza('verde',maceta(P('nogal'),None,1.1,8))
    for i,(x,y) in enumerate(((54,290),(202,284),(350,290))): S.pon(('isla_a','isla_b')[i%2],x,y)
    S.pon('banqueta',74,346); S.pon('banqueta',368,346); S.pon('verde',14,366); S.pon('verde',462,366)
    S.gente('garzon_joven',314,172); S.punto('caja',352,220,'Si le aprieta, es porque es de los buenos.','Hablar'); S.guarda(Q+'22_zapateria_callo.png')
def bodega():
    def deco(f,W,YM): letrero(f,'BODEGA LA YAPA',288,14,'verde'); [lampara(f,x,8,'negro',12) for x in (80,180,396,496)]; pizarra(f,30,42,100,36,'HOY LA YAPA',['UN POCO MÁS']); pizarra(f,446,42,100,36,'POR MAYOR',['PASE A VER'])
    S=tablero('bodega_yapa','Bodega La Yapa','crema','verde',('liso','blanco',None,32),576,416,104,'verde','LLEVE Y LE DOY MÁS','verde',1,deco)
    def alto(ps,s):                                              # rack industrial con cajas arriba
        f=Fa(130,126,s); by=121; suelo(f,4,126,by-1,5,125); [f.R(9,12,120,by-6,NEG[3])]
        for i in range(4): y=34+i*27; poblar(f,12,120,y-1,ps[i%len(ps)],i*5+s,1); f.R(4,y,125,y+3,P('naranja')[1]); f.R(4,y+4,125,y+4,P('naranja')[3])
        for x in (3,122): [f.px(x+i,y,ramp(AZU,.2+.2*i) if y%8 else NEG[3]) for y in range(6,by) for i in range(5)]
        return f,by,(3,127,16)
    def bulto(f,x,y,n): paquete(f,x,y-(0),n); w=(12,9,16)[n%3]; paquete(f,x+1,y-(9,13,7)[n%3]-1,n+1) if n%2 else None; return max(w,(12,9,16)[(n+1)%3] if n%2 else 0)+3
    S.pieza('rack_a',alto([paquete,lata,bulto,bolsa],3)); S.pieza('rack_b',alto([bulto,botella,paquete,tarro],6)); S.pon('rack_a',14,190); S.pon('rack_b',432,190)
    S.pieza('meson',vitrina(236,'verde','pino',queso,lata,True,4,lambda f:[tarro(f,14+q*14,20,q) for q in range(4)])); S.pon('meson',166,202)
    for i,(p,q) in enumerate(((bolsa,lata),(paquete,botella),(lata,bolsa))): S.pieza(f'isla{i}',gondola(112,'verde',p,q,i+2)); S.pon(f'isla{i}',(48,226,406)[i],284); S.pon(f'isla{i}',(406,48,226)[i],352) if i<2 else None
    S.pieza('sacos',sacos()); S.pon('sacos',128,398); S.pon('sacos',462,398); S.pon('sacos',14,398)
    S.gente('mesero_barba',340,168); S.punto('caja',386,216,'Le pongo un pan más por si acaso. Esa es la yapa.','Hablar'); S.guarda(Q+'23_bodega_yapa.png')
def correo():
    def deco(f,W,YM):
        letrero(f,'CORREO DEL PUEBLO',256,12,'rojo',BLA)
        for y in range(44,YM-2):                                 # casilleros de bronce
            for x in range(20,150): a,b=(x-20)%13,(y-44)%14; f.px(x,y,ramp(ORO,.35+.05*a*.5+(.4 if a==0 or b==0 else -.2 if a==1 or b==1 else 0)+r(.03)) if not(5<=a<=7 and b in(6,7)) else c(NEG[3]))
        cuadro(f,372,46,486,96,lambda x,y: f.px(x,y,ramp(['c8ecf8','9ccce4'],.4+r(.1)) if (math.sin((x-372)/9)+math.sin((y-46)/7+x/23))<.5 else ramp(P('verde'),.25+r(.15)))); [disco(f,x,y,1.8,1.8,lambda X,Y,d:'e8413c') for x,y in ((392,60),(420,78),(452,58),(470,84))]; linea(f,392,60,420,78,'c22430'); linea(f,420,78,452,58,'c22430')
        disco(f,256,64,17,17,lambda x,y,d: ramp(NOG,.2) if d>.8 else 'fffaf0'); f.R(256,53,256,64,NEG[3]); linea(f,256,64,264,68,NEG[3])
    S=tablero('correo_pueblo','Correo del Pueblo','crema','azul',('damero','blanco','azul',24),512,384,104,'azul','CARTAS CON CARIÑO','azul',1,deco)
    def carta(f,x,y,n): k=('ffffff','fff2d0','e4f0ff')[n%3]; f.R(x,y-8,x+12,y,k); linea(f,x,y-8,x+6,y-3,BLA[3]); linea(f,x+12,y-8,x+6,y-3,BLA[3]); f.R(x+9,y-7,x+11,y-5,'c22430'); f.R(x,y,x+12,y,BLA[3]); return 15
    def pesa(f): f.G(18,14,44,22,MET,.1,.4,.3); f.R(14,10,48,13,MET[0]); f.R(24,16,36,19,NEG[3]); f.R(26,17,30,18,'7fe0a0'); paquete(f,24,10,0)
    S.pieza('meson',vitrina(280,'azul','pino',carta,paquete,True,4,pesa)); S.pon('meson',116,206)
    def buzon():
        f=Fa(44,84,5); by=79; suelo(f,7,37,by-1,4,125); bol(f,22,18,14,12,'rojo',.05,.5); f.G(8,18,35,by-4,P('rojo'),.12,.45,.2); f.R(6,by-8,37,by,P('rojo')[3]); f.R(6,28,37,31,P('rojo')[0]); f.R(12,34,31,38,NEG[4]); f.R(12,33,31,33,ORO[1]); f.R(13,44,30,58,'fff6e0'); f.txt('CARTAS',22-f.ancho('CARTAS',L3)//2,48,'8e1624',None,L3); return f,by,(7,37,16)
    S.pieza('buzon',buzon()); S.pieza('estante',estante(90,4,'nogal',[paquete,carta,paquete],20,None,'ENCARGOS','azul',3)); S.pieza('escritorio',mesa(70,28,K('nogal'),None,lambda f,x0,y0,x1,y1:(carta(f,x0+8,y0+16,0),carta(f,x0+26,y0+20,1),f.R(x1-20,y0+6,x1-12,y0+14,NEG[2]),linea(f,x1-16,y0+6,x1-10,y0-6,'ffffff',2)),5)); S.pieza('silla',silla(K('nogal'),'norte',K('rojo'),5)); S.pieza('banca',sofa(K('azul'),74)); S.pieza('verde',maceta(P('azul'),None,1.1,8))
    def pila():
        f=Fa(80,70,5); by=65; suelo(f,5,75,by-1,5,125); ks=['f0c890','d8a462','b07c3e','7c5224','503210']
        for x,y,w,h in ((6,by,34,26),(41,by,32,20),(16,by-27,38,18),(46,by-21,22,15)): caja(f,x,y-h,x+w,y,ks,.15,.3,.35); f.R(x+w//2-2,y-h,x+w//2+2,y,'fff0c8'); f.R(x+3,y-8,x+11,y-3,'ffffff')
        return f,by,(5,75,18)
    S.pieza('pila',pila()); S.pon('buzon',14,196); S.pon('estante',404,216); S.pon('escritorio',70,284); S.pon('silla',92,304); S.pon('escritorio',350,284); S.pon('silla',372,304); S.pon('pila',14,364); S.pon('banca',206,278); S.pon('pila',412,364); S.pon('verde',340,366)
    S.gente('banquero_ivan' if 0 else 'guia_museo',326,172); S.punto('caja',366,220,'¿Carta de amor o encomienda? Las de amor van primero.','Hablar'); S.punto('buzon',36,212,'Un buzón rojo, recién pintado.','Mirar'); S.guarda(Q+'30_correo_pueblo.png')
def biblioteca():
    def deco(f,W,YM):
        letrero(f,'CASA DE LA CULTURA',288,12,'nogal')
        for x0 in (26,114,376,464):
            caja(f,x0,40,x0+86,YM+2,NOG,.2,.2,.3); [ (f.R(x0+4,43+i*21,x0+82,60+i*21,NOG[5]),poblar(f,x0+6,x0+81,60+i*21,libro,i*11+x0),f.R(x0+3,61+i*21,x0+83,62+i*21,NOG[0])) for i in range(3)]
        for y in range(46,YM-6): [f.px(x,y,ramp(['cfeaff','98cdee','dcecc8'],(y-46)/50) if y<84+3*math.sin(x/6) else ramp(VER,.4+r(.2))) for x in range(226,350)]
        for x in (222,287,350): caja(f,x,42,x+4,YM-4,BLA)
        caja(f,222,42,354,46,BLA); caja(f,216,YM-8,360,YM-3,BLA)
    S=tablero('casa_cultura','Casa de la Cultura y Biblioteca','crema','nogal',('tabla',PINO),576,416,104,'nogal','LEER ES GRATIS','verde',1,deco)
    S.pieza('meson',recepcion(NOG,PINO,ORO,150)); S.pon('meson',216,206); f3=lambda s: estante(118,2,'nogal',[libro],22,None,('CUENTOS','POESÍA','HISTORIA')[s],('rojo','lila','verde')[s],s*7+2)
    for s in range(3): S.pieza(f'libros{s}',f3(s))
    S.pon('libros0',22,218); S.pon('libros1',430,218); S.pon('libros2',22,300); S.pon('libros0',430,300)
    ab=lambda f,x0,y0,x1,y1:[(f.R(x,y0+8,x+16,y0+17,'fffaf0'),f.R(x+8,y0+8,x+8,y0+17,BLA[3]),[f.R(x+2,y0+10+q*2,x+6,y0+10+q*2,BLA[3]) or f.R(x+10,y0+10+q*2,x+14,y0+10+q*2,BLA[3]) for q in range(3)]) for x in (x0+8,x1-26)]+[f.G((x0+x1)//2-3,y0-6,(x0+x1)//2+3,y0+8,P('verde'),.1,.5,.2)]
    S.pieza('mesa',mesa(84,32,K('pino'),None,ab,5)); [S.pieza('silla_'+k,silla(K('nogal'),k,K('verde'),6)) for k in ('sur','norte')]; S.pieza('sofa',sofa(K('verde'),66)); S.pieza('verde',maceta(P('greda'),None,1.2,8))
    def globo():
        f=Fa(46,66,5); by=61; suelo(f,8,38,by-1,4,120); linea(f,23,46,12,by-2,NOG[2],2); linea(f,23,46,34,by-2,NOG[2],2); f.R(22,44,24,by-3,NOG[1]); disco(f,23,25,20,20,lambda x,y,d: (ramp(P('verde'),.2+.5*d*(1 if x+y>48 else .2)) if math.sin(x/5+y/9)+math.sin(y/4-x/11)>.35 else ramp(AZU,.1+.6*d*(1 if x+y>48 else .2))) if d<.86 else ramp(ORO,.3)); return f,by,(8,38,14)
    S.pieza('globo',globo())
    for x,y in ((170,286),(300,286)): S.pon('silla_sur',x+8,y-30); S.pon('silla_sur',x+46,y-30); S.pon('mesa',x,y); S.pon('silla_norte',x+8,y+18); S.pon('silla_norte',x+46,y+18)
    S.pon('sofa',30,384); S.pon('sofa',470,384); S.pon('globo',118,388); S.pon('verde',390,398); S.pon('verde',180,398)
    S.gente('guia_museo',300,176); S.punto('meson',290,220,'Shhh... Puede leer lo que quiera, pero sin migas.','Hablar'); S.punto('globo',140,402,'Un globo del mundo. Alguien marcó el pueblo con lápiz.','Mirar'); S.guarda(Q+'06_casa_cultura.png')
def insectos():
    def bicho(f,cx,cy,t,ks,e=1.):                                # 0 mariposa 1 escarabajo 2 libelula
        ks=P(ks)
        if t==0:
            for s in (-1,1): disco(f,cx+s*5*e,cy-3*e,5*e,4.4*e,lambda x,y,d: ks[3] if d>.7 else ramp(ks,.1+.5*d) if (x+y)%5 else 'fff6d0'); disco(f,cx+s*4*e,cy+4*e,3.6*e,3.6*e,lambda x,y,d: ks[4] if d>.7 else ramp(ks,.3+.4*d))
            f.R(round(cx),round(cy-6*e),round(cx),round(cy+6*e),NEG[3]); [f.px(round(cx+s*2),round(cy-7*e),NEG[3]) for s in (-1,1)]
        elif t==1:
            for s in (-1,1): [linea(f,round(cx),round(cy+q*3*e),round(cx+s*8*e),round(cy+q*3*e+2*q),NEG[3]) for q in (-1,0,1)]
            bol(f,cx,cy+e,5*e,6.5*e,ks,.0,.7); bol(f,cx,cy-6*e,3.4*e,2.6*e,ks,.3,.5); f.R(round(cx),round(cy-4*e),round(cx),round(cy+7*e),ks[4])
        else:
            for s in (-1,1): [disco(f,cx+s*7*e,cy+q*3*e-2,7*e,1.6*e,lambda x,y,d:'d0f0f8' if d<.7 else ks[1]) for q in (-1,1)]
            [f.R(round(cx),round(cy-6*e)+j,round(cx)+1,round(cy-6*e)+j,ks[1+j%3]) for j in range(round(17*e))]; bol(f,cx+.5,cy-7*e,2.4*e,2*e,ks)
    def deco(f,W,YM):
        letrero(f,'MUSEO DE INSECTOS',256,12,'verde')
        for i,x0 in enumerate((20,104,322,406)):
            caja(f,x0,44,x0+76,96,NOG,.2,.2,.3); f.G(x0+4,48,x0+72,92,CRE,.1,.2,.2)
            for q in range(6): bicho(f,x0+16+q%3*22,58+q//3*22,(i+q//3)%3,('azul','naranja','verde','rojo','lila','turq')[(q+i*2)%6],.9)
            [f.px(x0+6+k,90-k,'ffffff') for k in range(40)]; [f.mul(x,97+j,.7) for x in range(x0+2,x0+79) for j in range(2)]
        caja(f,194,44,312,96,ORO,.3,.2,.3); f.G(197,47,309,93,P('verde'),.55,.2,.2); bicho(f,253,71,0,'naranja',3.0)
    S=tablero('museo_insectos','Museo Entomológico','crema','verde',('damero','crema','verde',26),512,384,104,'nogal','NO SE ASUSTE','verde',1,deco)
    def urna(t,k,s):
        f=Fa(76,80,s); by=75; suelo(f,5,71,by-1,5,125); f.G(6,46,69,by,NOG,.2,.25,.3); f.R(6,by-3,69,by,NOG[5]); f.R(3,42,72,46,NOG[0]); f.R(3,47,72,47,NOG[4]); f.R(22,54,53,64,ORO[1]); [f.R(26,57+q*3,49,57+q*3,NOG[4]) for q in range(2)]
        for y in range(8,42): [f.px(x,y,ramp(['f4fcff','dceef4','c0dae4'],.1+.02*(y-8))) for x in range(7,69)]
        for y in range(34,42): [f.px(x,y,ramp(['d8b080','a87c4c','785430'],.2+r(.2))) for x in range(8,68)]
        bicho(f,38,25,t,k,1.7); [f.px(12+z+w,40-z,'ffffff') for z in range(30) for w in (0,1)]; f.R(6,7,69,8,ORO[1]); [f.R(x,8,x,42,ORO[2]) for x in (6,69)]; return f,by,(5,71,20)
    for i,(t,k) in enumerate(((1,'turq'),(0,'lila'),(2,'rojo'),(1,'oro'))): S.pieza(f'urna{i}',urna(t,k,i+3))
    S.pieza('meson',recepcion(NOG,PINO,ORO,134)); S.pon('meson',186,190); [S.pon(f'urna{i%4}',x,y) for i,(x,y) in enumerate(((44,206),(394,206),(44,300),(394,300),(152,290),(286,290)))]
    S.pieza('verde',maceta(P('verde'),None,1.3,8)); S.pieza('banca',sofa(K('nogal'),66)); S.pon('verde',14,366); S.pon('verde',460,366); S.pon('banca',90,362); S.pon('banca',344,362)
    S.gente('guia_museo',262,160); S.punto('meson',252,204,'Tranquilo, están todos dormidos. Bueno, casi todos.','Hablar'); S.punto('urna',82,220,'Un escarabajo que brilla como moneda nueva.','Mirar'); S.guarda(Q+'09_museo_insectos.png')
if __name__=='__main__':
    for n in sys.argv[1:]: globals()[n]()
