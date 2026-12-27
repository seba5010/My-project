from tienda import *
Q='Reports/QA_Capturas/interiores/'
def heladeria():
    def deco(f,W,YM):
        letrero(f,'DOÑA ESCARCHA',256,14,'rosa',BLA); [lampara(f,x,8,k,10) for x,k in ((60,'menta'),(452,'menta'))]
        pizarra(f,350,44,92,46,'SABORES',['LÚCUMA','CHIRIMOYA'])
        for q in range(5):                                       # conos gigantes pintados
            x=40+q*34; [f.px(x+e,58+j,ramp(PINO,.2+.05*(e+9)+(.3 if (e+j)%5==0 or (e-j)%5==0 else 0))) for j in range(18) for e in range(-9,10) if abs(e)<9-j/2]; bol(f,x,54,10,8,('rosa','cafe','menta','crema','lila')[q],.03,.6); bol(f,x,44,1.8,1.8,'rojo')
    S=tablero('heladeria_escarcha','Heladería Doña Escarcha','rosa','menta',('damero','blanco','rosa',22),deco and 512,384,104,'menta','QUÉ FRÍO MÁS RICO','menta',1,deco)
    def cubetas(f,x,y,n): ks=P(('rosa','cafe','menta','oro','lila','crema','rojo')[n%7]); f.R(x,y-10,x+22,y,MET[3]); f.R(x,y-10,x+22,y-10,MET[0]); [f.px(X,Y,ramp(ks,.1+.35*abs(math.sin((X-x)/3+(Y-y)/2))+r(.05))) for X in range(x+2,x+21) for Y in range(y-10-round(2*math.sin((X-x)/22*3.1)),y-1)]; return 25
    def copa(f,x,y,n): f.R(x+3,y-3,x+6,y,'c8e4f0'); [f.R(x+j//2,y-10+j,x+9-j//2,y-10+j,'dff4fc') for j in range(7)]; bol(f,x+5,y-12,4.6,3.6,('rosa','cafe','menta')[n%3]); f.px(x+5,y-16,'e8413c'); return 14
    def conos(f): [(f.R(20+q*8,6,24+q*8,18,PINO[2]),f.R(19+q*8,5,25+q*8,7,PINO[0])) for q in range(6)]
    S.pieza('vitrina',vitrina(300,'menta','blanco',cubetas,cubetas,True,3,conos)); S.pon('vitrina',106,206)
    S.pieza('barril',maceta(P('rosa'),['ffffff','ffd0e4','f07aa4'],1.1,5)); juego(S,((60,276),(60,344),(396,276),(396,344)),'blanco','rosa','menta'); S.pon('barril',14,190); S.pon('barril',458,190); S.pon('barril',346,366)
    S.gente('garzona',330,172); S.punto('caja',372,220,'¿Un helado de lúcuma? Dos sabores por el precio de tres.','Hablar'); S.punto('helados',200,220,'Lúcuma, chirimoya, manjar y papaya.','Mirar'); S.guarda(Q+'10_heladeria_escarcha.png')
def cafe():
    def deco(f,W,YM):
        for y in range(8,78):                                    # ladrillo a la vista
            for x in range(0,W): v=y//7; a=(x+v%2*8)%16; f.px(x,y,ramp(PIED,.42+r(.05)) if a==0 or y%7==0 else ramp(['d89070','b8684a','94482e','682c1a'],.28+((x+v%2*8)//16*7+v*5)%6*.05+r(.05)+.0018*y))
        oscuro(f,0,W-1,8,8,.6); letrero(f,'CAFÉ LA ONCE',256,14,'cafe'); [lampara(f,x,8,'negro',16) for x in (70,140,372,442)]
        pizarra(f,28,40,96,38,'LA ONCE',['PAN PALTA','TÉ CON LECHE']) ; f.R(170,56,342,58,PINO[1]); f.R(170,59,342,59,NOG[5]); poblar(f,174,340,55,tarro,1)
        cuadro(f,396,46,436,70,lambda x,y: f.px(x,y,ramp(['bfe4f8','8cc4e8'],(y-46)/14) if y<60+3*math.sin(x/6) else ramp(['d8a070','a06840'],(y-58)/12)))
    S=tablero('cafe_once','Café La Once','cafe','nogal',('tabla',NOG),512,384,104,'nogal','LA ONCE','rojo',1,deco)
    def cafetera(f): caja(f,14,2,62,22,MET,.12,.25,.3); f.R(16,0,60,3,'c22430'); f.R(20,14,28,16,NEG[2]); f.R(46,14,54,16,NEG[2]); taza(f,20,20,0); taza(f,46,20,0); bol(f,38,9,4,4,'blanco'); f.R(38,6,38,9,'c22430')
    S.pieza('vitrina',vitrina(290,'nogal','pino',torta,queque,True,4,cafetera)); S.pon('vitrina',112,206); juego(S,((54,284),(178,268),(300,284),(408,268),(60,358),(390,350)),'pino','nogal','rojo')
    S.pieza('verde',maceta(P('greda'),None,1.2,8)); S.pieza('estante',estante(70,3,'nogal',[tarro,taza,bolsa],20)); S.pon('estante',14,170); S.pon('estante',420,170); S.pon('verde',326,366)
    S.gente('garzona',330,172); S.punto('caja',374,220,'La once es sagrada, joven. ¿Le sirvo un tecito?','Hablar'); S.guarda(Q+'12_cafe_once.png')
def panaderia():
    def deco(f,W,YM):
        letrero(f,'LA MARRAQUETA PORFIADA',256,12,'rojo'); caja(f,18,42,120,YM+6,['e8c8a8','c89878','a07050','704830','402414'],.2,.2,.3)       # horno de barro
        for y in range(42,YM+4):
            for x in range(20,119): v=(y-42)//8; a=(x+v%2*8)%16; f.px(x,y,ramp(PIED,.5) if a==0 or (y-42)%8==0 else ramp(['e0a080','c07450','985030','6a3018'],.25+(x//16*7+v*3)%5*.06+r(.06)))
        disco(f,69,84,32,26,lambda x,y,d: (ramp(PIED,.3+r(.1)) if d>.78 else ramp(['fff0a0','ffb030','e85818','6a1808','1a0604'],1-(.1+.9*max(0,(y-62)/36))+r(.10))) if y<99 else None); f.R(34,99,104,103,PIED[1]); [pan(f,46+q*16,98,q%2) for q in range(3)]
        [f.mul(x,YM+7+j,.65+.1*j) for x in range(20,122) for j in range(3)]
        for j in range(2): y=62+j*20; f.R(150,y,480,y+2,PINO[1]); f.R(150,y+3,480,y+3,NOG[5]); poblar(f,156,478,y-1,pan,j*2+1)
    S=tablero('panaderia_porfiada','Panadería La Marraqueta Porfiada','crema','naranja',('damero','crema','greda',24),512,384,104,'nogal','PAN CALIENTE','rojo',1,deco)
    def cesto(f): [f.R(14+q*3,3,15+q*3,20,PINO[q%3+1]) for q in range(12)]; f.R(12,2,50,5,PINO[0]); [pan(f,14+q*12,3,q) for q in range(3)]
    S.pieza('vitrina',vitrina(286,'naranja','pino',pan,torta,True,2,cesto)); S.pon('vitrina',150,206)
    S.pieza('mesa_pan',gondola(96,'pino',pan,pan,3)); S.pieza('mesa_dulce',gondola(96,'pino',queque,torta,5)); S.pieza('sacos',sacos()); S.pieza('verde',maceta(P('rojo'),None,1.1,8))
    S.pon('mesa_pan',36,290); S.pon('mesa_dulce',160,290); S.pon('mesa_pan',284,290); S.pon('mesa_dulce',384,346); S.pon('sacos',18,196); S.pon('sacos',20,362); S.pon('verde',458,196); S.pon('verde',150,364)
    S.gente('garzon_joven',360,172); S.punto('caja',398,220,'La marraqueta no se corta, se parte con la mano.','Hablar'); S.punto('horno',70,214,'El horno no se apaga desde las cuatro de la mañana.','Mirar'); S.guarda(Q+'14_panaderia_porfiada.png')
def sacos():
    f=Fa(92,64,5); by=59; suelo(f,4,88,by-1,5,120)
    for x,y,k in ((24,by-6,0),(64,by-6,1),(44,by,2)):
        ks=['fff0d0','e4cca0','c0a070','8c6c40','5a4224']
        for j in range(40): w=16+2.5*math.sin(j/40*3.1)-(6*(1-j/6) if j<6 else 0); [f.px(round(x+e),y-40+j,ramp(ks,.14+.3*(e+w)/(2*w)+(.12 if (round(e)+j)%2 else 0)+r(.05))) for e in range(-19,20) if abs(e)<=w]
        f.txt(('HARINA','TRIGO','HARINA')[k],x-f.ancho(('HARINA','TRIGO','HARINA')[k],L3)//2,y-20,'8e1624',None,L3); bol(f,x,y-39,9,3,'crema' if k!=1 else 'oro')
    return f,by,(5,88,20)
def chancha():
    def deco(f,W,YM):
        letrero(f,'LA CHANCHA DORADA',288,14,'rojo'); [lampara(f,x,8,'oro',14) for x in (60,130,446,516)]
        ks=P('oro'); cx,cy=288,66                                 # chancha dorada en el muro
        bol(f,cx,cy,26,14,ks,.05,.6); bol(f,cx+26,cy-3,12,10,ks,.05,.6); bol(f,cx+37,cy-1,4,4,'rosa'); f.px(cx+36,cy-1,'7a284a'); f.px(cx+38,cy-1,'7a284a'); f.R(cx+28,cy-7,cx+29,cy-6,NEG[4]); [f.R(cx+20+q*9,cy-15,cx+24+q*9,cy-10,ks[2]) for q in (0,1)]; [f.R(x,cy+11,x+5,cy+18,ks[3]) for x in (cx-20,cx-10,cx+8,cx+17)]; [f.px(cx-27-q//2,cy-4+round(3*math.sin(q)),ks[2]) for q in range(9)]
        for x0 in (40,120,430,500): cuadro(f,x0,52,x0+34,74,lambda x,y: f.px(x,y,ramp(P(('verde','cafe','turq','greda')[(x0//40)%4]),.2+.02*(y-52)+.2*math.sin(x/5+y/7))))
        for y in range(38,YM+2): [f.px(x,y,ramp(NOG,.35+.05*((x-196)%8)+r(.03))) for x in (*range(196,204),*range(372,380))]
    S=tablero('chancha_dorada','Restaurante La Chancha Dorada','naranja','nogal',('liso','greda',None,26),576,416,104,'nogal','PROVECHO','rojo',1,deco)
    def tragos(f): [botella(f,14+q*11,20,q) for q in range(5)]
    S.pieza('barra',vitrina(260,'nogal','pino',botella,queso,True,3,tragos)); S.pon('barra',158,204)
    M=lambda n: servida(n); juego(S,((52,206),(464,206),(52,290),(188,290),(336,290),(464,290),(100,372),(420,372)),'nogal','pino','rojo',M)
    S.pieza('verde',maceta(P('greda'),['ff9a8a','e8413c','8e1624'],1.2,8)); S.pieza('barril',barril()); S.pon('verde',14,396); S.pon('verde',524,396); S.pon('barril',14,150); S.pon('barril',522,150); S.pon('barril',198,390)
    S.gente('mesero_barba',360,170); S.punto('barra',380,218,'La chancha es de adorno. Las chuletas, no.','Hablar'); S.guarda(Q+'16_chancha_dorada.png')
def barril():
    f=Fa(42,58,5); by=53; suelo(f,6,36,by-1,4,120)
    for y in range(8,by): w=14+3.5*math.sin((y-8)/45*math.pi); [f.px(round(21+e),y,ramp(MET if (y-8) in (6,7,20,21,36,37) else NOG,.12+.55*(e+w)/(2*w)+(.2 if round(e)%6==0 else 0)+r(.03))) for e in range(-18,19) if abs(e)<=w]
    disco(f,21,9,14,4.5,lambda x,y,d: ramp(NOG,.12+.4*(d>.8)+(.2 if x%6==0 else 0))); return f,by,(6,36,14)
def tacita():
    def deco(f,W,YM):
        letrero(f,'TACITA DE GREDA',256,14,'greda'); [lampara(f,x,8,'greda',12) for x in (66,446)]
        for j in range(2): y=58+j*22; f.R(150,y,362,y+2,PINO[1]); f.R(150,y+3,362,y+3,NOG[4]); poblar(f,156,360,y-1,jarro,j*2)
        pizarra(f,30,46,92,46,'HOY',['CAFÉ HELADO','TORTA'],'ffb070'); 
        for y in range(46,88): [f.px(x,y,ramp(['c8ecff','8cc8ec','e8f4e0'],(y-46)/40) if y<76+3*math.sin(x/5) else ramp(VER,.4+r(.2))) for x in range(392,482)]
        caja(f,388,42,392,90,PINO); caja(f,482,42,486,90,PINO); caja(f,388,42,486,46,PINO); caja(f,384,88,490,93,PINO); f.R(436,46,438,88,PINO[2])
    def jarro(f,x,y,n): ks=P('greda'); bol(f,x+6,y-5,6,5.5,ks,.08,.6); f.R(x+3,y-12,x+9,y-9,ks[1]); f.R(x+2,y-13,x+10,y-12,ks[0]); f.R(x+1,y-6,x+11,y-5,'fff0d0' if n%2 else NEG[2]); f.R(x+12,y-9,x+13,y-4,ks[2]); return 18
    S=tablero('tacita_greda','Cafetería Tacita de Greda','crema','greda',('hex','greda','crema',26),512,384,104,'greda','PASE Y SIÉNTESE','greda',1,deco)
    S.pieza('vitrina',vitrina(270,'greda','pino',queque,torta,True,5,lambda f:[jarro(f,14+q*20,20,q) for q in range(3)])); S.pon('vitrina',118,204); juego(S,((42,232),(420,232),(52,300),(176,284),(300,284),(410,300),(90,362),(372,362)),'pino','greda','crema')
    S.pieza('verde',maceta(P('greda'),['ffe8a0','ffc040','d88010'],1.2,8)); S.pon('verde',14,150); S.pon('verde',460,150); S.pon('verde',14,366); S.pon('verde',460,366)
    S.gente('garzona',330,170); S.punto('caja',368,218,'El café en taza de greda guarda el calor. Cuidado con la lengua.','Hablar'); S.guarda(Q+'17_tacita_greda.png')
if __name__=='__main__':
    for n in sys.argv[1:]: globals()[n]()
