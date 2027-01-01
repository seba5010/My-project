# Hotel Viento Tibio: terraza del techo con pasto sintetico, dos tinas calientes y vista a los cerros. 20 x 13 casillas.
from salon import *
from vista import *
S=Salon('hotel_viento','Hotel Viento Tibio',640,416); W,H=S.W,S.H; YM=132
CR=['fff0d4','f0d8b0','dcbc8c','b8946a','886848']; TUR=['b8f4f0','58d4d8','28a8b4','147884','0a4c58']; CED=['e8a870','c87c44','a45c2c','78401c','4c260e']
def fondo():
    f=Fa(W,H,151)
    vista(f,96)
    f.G(0,98,W-1,YM-1,CR,.15,.35,.25,.03); f.R(0,96,W-1,101,CR[0]); f.R(0,102,W-1,102,CR[4])   # antepecho de piedra
    PD=['f4dcb4','dcbc90','bf9a6c','98744c','6e5034']
    for y in range(103,YM):
        for x in range(8,W-8):
            n=(y-103)//10; u=(x+n*17)%34; v=(y-103)%10; z=((x+n*17)//34*7+n*5)%6; f.px(x,y,ramp(PD,.22+.05*z+.012*v+r(.05)+(.42 if u==0 or v==0 else -.16 if u==1 or v==1 else .14 if u==33 or v==9 else 0)))
    baranda(f,198,W,97)
    cesped(f,8,W-8,YM,H-14,['a4e07c','66bc50','3f963c','286c30','184824'],.40); oscuro(f,8,W-9,YM,10,.5)
    for k,(a,b,w_,h_) in enumerate(((224,372,52,20),(230,346,44,20),(222,318,54,22),(228,292,46,20),(224,264,52,22),(230,238,46,20),(224,210,52,22),(176,206,40,20),(130,200,38,20),(84,150,46,24),(88,178,40,20))):   # sendero de lajas
        for y in range(b,b+h_):
            for x in range(a,a+w_):
                e=min(x-a+2*math.sin(y*.7+k),a+w_-x+2*math.sin(y*.5+k*2),(y-b)*1.4+1.5*math.sin(x*.3+k),(b+h_-y)*1.4+1.5*math.sin(x*.25+k))
                if e>2: f.px(x,y,ramp(PIED,.24+.02*(k%4)+.10*(y-b)/h_+r(.05)+(-.18 if e<4 and (x-a<w_/2) else .22 if e<4 else 0)+(.12 if (x*7+y*3)%23==0 else 0)))
                elif e>0: f.mul(x,y,.62)
    vetas(f,356,164,624,330,CED,14,.16)                          # deck de madera para las tinas
    [f.R(x,331,x,335,CED[4]) for x in range(356,625)]; [f.R(356,y,356,335,CED[0]) for y in (164,)]
    # tinas calientes
    for x0,x1,y0,y1 in ((378,468,198,276),(514,604,198,276)):
        for y in range(y0-12,y1+22):
            for x in range(x0-14,x1+15): f.px(x,y,ramp(CED,.55+(.25 if x%9==0 else 0)+.1*(y-y1)/20+r(.04)) if y>y1+10 else ramp(BLA,.05+.12*(y-y0+12)/(y1-y0)+(.10 if x>x1+8 else 0)))
        [f.mul(x,y1+22+j,.6+.12*j) for x in range(x0-14,x1+15) for j in range(3)]; agua(f,x0,x1,y0,y1,BLA)
        for q in range(46): a,b=random.uniform(x0+10,x1-10),random.uniform(y0+16,y1-6); disco(f,a,b,2.4,1.8,lambda x,y,d: 'ffffff' if d<.5 else 'd8f8ff')
        f.R(x0+6,y0+3,x0+14,y0+6,NEG[1]); [f.px(x0+8+q*3,y0+4,('ff6a5a','7aff8a')[q%2]) for q in range(2)]
    # caseta con la puerta del ascensor y letrero
    f.G(20,36,196,YM-1,CR,.10,.24,.22,.02); f.R(16,30,200,37,CR[0]); f.R(16,38,200,39,CR[4]); f.G(60,62,112,YM-1,CED,.2,.3,.3); [f.G(a,68,b,YM-1,MET,.1,.35,.25) for a,b in ((65,85),(87,107))]; f.R(86,68,86,YM-1,NEG[3]); f.R(76,50,96,58,NEG[3]); f.txt('3',84,52,'ff8a5a',None,L3); f.R(116,92,120,100,NEG[2]); f.px(118,94,'7aff8a'); f.px(118,97,'ff6a5a')
    f.R(126,58,192,94,TUR[4]); f.G(128,60,190,92,TUR,.4,.2,.2); f.txt('VIENTO',159-f.ancho('VIENTO')//2,66,'ffffff',TUR[4]); f.txt('TIBIO',159-f.ancho('TIBIO')//2,79,'ffffff',TUR[4]); farol_muro(f,30,56); [f.mul(x,YM+j,.62+.05*j) for x in range(20,202) for j in range(8)]
    f.R(20,120,59,YM-1,CR[3]); f.R(113,120,196,YM-1,CR[3])
    bordes(f,CR,96,16,TUR[2]); portal(f,250,CED); felpudo(f,250,'VIENTO TIBIO',['28a8b4','147884','0a4c58'])
    return f
def pergola():
    f=Fa(170,120,5); by=115
    for x in (8,154): suelo(f,x-4,x+10,by-1,3,110); [f.px(x+i,y,ramp(CR,.05+.1*i)) for y in range(10,by) for i in range(8)]
    for y in range(4,50):
        for x in range(2,168):
            if (y-4)%9<4: f.px(x,y,ramp(CR,.12+.12*((y-4)%9)+.1*x/168+r(.02)))
            elif (y-4)%9==4: f.px(x,y,CR[4])
    f.R(2,50,167,56,CR[1]); f.R(2,50,167,50,CR[0]); f.R(2,57,167,57,CR[4])
    for x in range(6,164): 
        y=60+round(4*math.sin((x%32)/32*math.pi)); f.px(x,y,NEG[2]); 
        if x%8==0: disco(f,x,y+3,2,2.4,lambda X,Y,d:'fff4b0' if d<.6 else 'ffc850')
    return f,by,(8,16,8)
K=lambda ks:[*ks,ks[-1]]
S.fondo(fondo()); S.pieza('pergola',pergola()); S.pieza('mesa',mesa(56,30,K(CED),None,servida(1),3)); [S.pieza('silla_'+k,silla(K(TUR),k,None,6)) for k in ('este','oeste')]; S.pieza('reposera',reposera(TUR)); S.pieza('maceta',maceta(BLA,None,1.25,4)); S.pieza('flor',maceta(CR,['ff9ab8','f04a7a','a8204c'],1.2,6)); S.pieza('recepcion',recepcion(CED,PINO,TUR,130)); S.pieza('agave',agave(['c8ec9c','8cc868','5a9c46','346c30','1a4020'],5,9,24)); S.pieza('sofa',sofa(K(TUR),70)); S.pieza('mesita',mesa(44,16,K(CED),None,None,5))
S.pon('recepcion',206,196)
for y in (276,376): S.pon('mesa',60,y); S.pon('silla_este',34,y); S.pon('silla_oeste',122,y)
S.pon('pergola',14,296); S.pon('sofa',282,284); S.pon('mesita',294,322)
for x in (350,398,560): S.pon('reposera',x,398)
S.pon('maceta',16,176); S.pon('maceta',150,176); S.pon('flor',352,158); S.pon('flor',592,158); S.pon('flor',468,158); S.pon('agave',450,392); S.pon('maceta',596,396)
S.gente('recepcionista',268,166)
S.muro(0,0,640,138); S.muro(0,0,8,416); S.muro(632,0,640,416); S.muro(0,398,222,416); S.muro(278,398,640,416); S.muro(364,190,484,300); S.muro(500,190,620,300)
S.ent=(250,386); S.sal=(226,402,274,416)
S.punto('recepcion',280,210,'Desde aquí arriba se ve todo el pueblo. Las tinas están calentitas.','Hablar'); S.punto('vista',470,150,'Los cerros se ponen rosados al atardecer.','Mirar')
S.escalera(86,YM+14,'hotel_viento_p2','Bajar a las piezas',(86,YM+38),24,'ascensor','ascensor')
S.guarda('Reports/QA_Capturas/interiores/24_hotel_viento.png')
