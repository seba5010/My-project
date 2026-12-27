# Hostal Cielo Raso, segundo piso: pasillo con puertas cerradas; el living y cada pieza son mapas aparte.
from cielo_raso import *
def cuarto(id_,nom,W,H,sem,YM=136,paso=11):
    random.seed(sem); S=Salon(id_,nom,W,H); f=Fa(W,H,sem); vetas(f,8,YM,W-9,H-15,LAM,paso,.14,1,.36,92)
    tablas(f,8,W-9,18,YM-10); [f.px(x,y,ramp(VIS,.10+.06*(y-8)+(.35 if y==17 else 0))) for x in range(8,W-8) for y in range(8,18)]; oscuro(f,8,W-9,18,8,.72)
    [f.px(x,YM-10+j,ramp(MIO,.10+.08*j+(.25 if j==2 else 0))) for x in range(8,W-8) for j in range(10)]; oscuro(f,8,W-9,YM,9,.55); [f.mul(8+j,y,.74+.04*j) for y in range(YM,H-15) for j in range(7)]
    f.R(0,0,W-1,7,MIO[2]); f.R(0,0,W-1,1,MIO[0]); return S,f,YM
def luz(f,cx,w,YM,W):
    for y in range(YM+8,YM+110):
        for x in range(cx-w-10,cx+w+60): u=x-(y-YM)*.40-cx; abs(u)<w and abs(u)%(w/2)>1 and (y-YM-8)%30>1 and 8<x<W-8 and f.mul(x,y,(1.22,1.15,1.04))
def cierre(S,f,W,H,YM,paso_,n,dest='hostal_cieloraso_p2'):
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W//2-28,H); S.muro(W//2+28,H-18,W,H); S.ent=(W//2,H-46); S.sal=(0,0,0,0)
    S.escalera(W//2,H-24,dest,'Salir al pasillo',(W//2,H-52),26,'puerta',paso_); S.guarda(Q+f'31_hostal_cieloraso_{n}.png')
def abst(f):
    return lambda x,y: f.px(x,y,ramp((['f8e0e8','e898b0','b8507c'],['f0f4e8','c8d8a8','88a868'],['f4ecd8','e0c890','b89048'])[int((math.sin(x*.12+y*.05)+math.sin(y*.17-x*.03)+2)*.74)],.3+.2*math.sin(x*.4+y*.3)+r(.06)))
def cerros(f,y0):
    return lambda x,y: f.px(x,y,ramp(['9ad8f4','fce8c0','e8a060'],(y-y0)/24) if y<y0+20+4*math.sin(x*.2) else ramp(['b08a60','7a5a48','4a3a44'],.2+.02*(y-y0-14)+.2*math.sin(x*.5)+r(.05)))
def fin_fondo(f,S,W): bordes(f,MIO,0,16,MI[1]); portal(f,W//2,MI); S.fondo(f)
MACE=['f8f8f4','dcdcd4','b0b0a8','7c7c74']
def living():
    W,H=512,424; S,f,YM=cuarto('hostal_cieloraso_living','Hostal Cielo Raso: el living',W,H,31)
    ventanal(f,52,138,38,116); ventanal(f,224,264,36,128,1); ventanal(f,366,452,38,116); cortinas(f,52,138,YM-3); cortinas(f,366,452,YM-3)
    luz(f,95,40,YM,W); luz(f,244,19,YM,W); luz(f,409,40,YM,W); lampara(f,310,20); cuadro(f,166,50,206,86,abst(f),MIO)
    alfombra_tri(f,150,222,362,330); fin_fondo(f,S,W)
    for n,t in (('sofa',sillon3()),('puf',puf()),('mesa',mesa_vidrio()),('butaca',butaca()),('monstera',monstera(8,.8,HOJA,MACE)),('cinta',cinta(9,GRE)),('gomero',gomero(5,96)),('baul',baul())): S.pieza(n,t)
    S.pon('sofa',174,240); S.pon('mesa',218,296); S.pon('puf',164,308); S.pon('puf',298,310); S.pon('butaca',40,276); S.pon('butaca',392,276); S.pon('cinta',12,192); S.pon('gomero',428,206) if 0 else S.pon('monstera',418,384); S.pon('baul',30,376); S.pon('cinta',446,196)
    S.punto('living',256,316,'El living de los pufs. El que se sienta acá pierde la noción del tiempo.','Mirar',40); S.punto('balcon',244,YM+22,'Desde el balcón se ve la araucaria y se huele el cloro de la piscina.','Mirar'); S.punto('baul',62,384,'Un baúl de viaje lleno de guías, mapas y calcetines perdidos.','Mirar',34)
    cierre(S,f,W,H,YM,'living','living')
def pieza2():
    W,H=448,392; S,f,YM=cuarto('hostal_cieloraso_pieza2','Hostal Cielo Raso: pieza 2',W,H,32)
    ventanal(f,46,124,40,112); cortinas(f,46,124,YM-3); luz(f,85,37,YM,W); hs_puerta(f,376,414)
    cuadro(f,212,38,262,80,abst(f),MIO); f.R(296,104,352,107,MI[0]); f.R(296,108,352,108,MIO[4]); [f.G(300+q*6,94-q%3*2,304+q*6,103,(ROJ,AZU,ORO,VER)[q%4],.1,.4,.2) for q in range(5)]; [hoja(f,342,102,math.radians(-150+q*24),10,1.8,HOJA) for q in range(6)]
    HP.bajada(f,108,290,['f4e4c8','d8a878','a86a44','6c3c22'],1.1); fin_fondo(f,S,W)
    A,by,q=cama2(116,130,BLA,None,2,MI,CRE,8); manta_andina(A,8,124,by-54,by-24); S.pieza('cama',(A,by,q))
    for n,t in (('velador',velador(MIO)),('cinta',cinta(9,GRE)),('maleta',hs.maleta()),('pantuflas',hs.pantuflas()),('butaca',butaca()),('monstera',monstera(8,.8,HOJA,MACE))): S.pieza(n,t)
    S.pon('cama',178,YM+130); S.pon('velador',146,YM+40); S.pon('velador',300,YM+40); S.pon('pantuflas',150,YM+122); S.pon('maleta',22,YM+110); S.pon('butaca',350,YM+146); S.pon('monstera',12,YM+230); S.pon('cinta',388,YM+226)
    S.punto('aguayo',160,YM+92,'Una manta tejida a telar. Abriga más que un abrazo de abuela.','Mirar'); S.punto('ventana',85,YM+18,'Se ve el patio entero, con el gato tomando sol donde no debe.','Mirar'); cierre(S,f,W,H,YM,'pieza2','pieza2')
def pieza3():
    W,H=448,392; S,f,YM=cuarto('hostal_cieloraso_pieza3','Hostal Cielo Raso: pieza 3',W,H,33)
    ventanal(f,300,378,40,112); cortinas(f,300,378,YM-3); luz(f,339,37,YM,W); hs_puerta(f,30,68); cuadro(f,170,40,222,82,cerros(f,40),MIO)
    HP.bajada(f,330,296,['e4f0f0','a8c8cc','6c98a0','3c6470'],1.05); fin_fondo(f,S,W)
    A,by,q=cama2(76,120,['cfe0e0','9cb8bc','6c8c94','44626c'],None,1,MI,BLA,5); manta_andina(A,8,84,by-48,by-22); S.pieza('cama',(A,by,q))
    for n,t in (('velador',velador(MIO)),('cinta',cinta(9,GRE)),('maleta',hs.maleta()),('pantuflas',hs.pantuflas()),('banquillo',hs.banquillo()),('puf',puf()),('gomero',gomero(5,96))): S.pieza(n,t)
    S.pon('cama',80,YM+122); S.pon('velador',164,YM+42); S.pon('cama',200,YM+122); S.pon('pantuflas',296,YM+118); S.pon('banquillo',208,YM+178); S.pon('maleta',22,YM+184); S.pon('puf',366,YM+214); S.pon('cinta',388,YM+70); S.pon('gomero',6,YM+238) if 0 else S.pon('cinta',16,YM+236)
    S.punto('camas',180,YM+140,'Dos camas para dos amigos. Una ya la ganó el que llegó primero.','Mirar'); S.punto('ventana',339,YM+18,'Los cerros, los techos y un volantín enredado en el cable.','Mirar'); cierre(S,f,W,H,YM,'pieza3','pieza3')
import hotel_piezas as HP
def hs_puerta(f,x0,x1): HP.puerta_bano(f,x0,x1,38,135,[MI[1],MI[2],MI[3],MI[4],MIO[4]])
def pasillo():
    W,H=832,448; S,f,YM=cuarto('hostal_cieloraso_p2','Hostal Cielo Raso: segundo piso',W,H,23,150,12)
    PU=((276,'living',''),(474,'pieza2','2'),(672,'pieza3','3'))
    for cx,_,t in PU:
        puerta_arco(f,cx-26,cx+26,46,YM-1); [f.mul(x,YM+j,.62+.05*j) for x in range(cx-30,cx+31) for j in range(6)]; farol_arte(f,cx+48,66)
        if t: mancha(f,cx-46,96,9,8,lambda q:.96,ENC,a=.04,k=.2); f.txt(t,cx-46-f.ancho(t,L3)//2,94,MIO[4],None,L3)
        else: vetas(f,cx-76,88,cx-36,103,MIO[1:],20,.2); f.txt('LIVING',cx-56-f.ancho('LIVING',L3)//2,93,'fff0c8',None,L3)
    ventanal(f,58,142,42,122); cortinas(f,58,142,YM-3); luz(f,100,38,YM,W); cuadro(f,354,60,404,104,abst(f),MIO); cuadro(f,554,60,604,104,cerros(f,60),MIO); f.R(746,112,808,115,MI[0]); f.R(746,116,808,116,MIO[4]); [f.G(750+q*6,102-q%3*2,754+q*6,111,(ROJ,AZU,ORO,VER)[q%4],.1,.4,.2) for q in range(6)]; [hoja(f,798,110,math.radians(-150+q*24),11,1.8,HOJA) for q in range(6)]
    alfombra(f,240,232,800,284,['8ab0c8','4c7ca0','2c5478','183450'],['f4e0b4','cca468','8a6434'])
    ex0,ex1,ey0,ey1=40,176,276,392
    for y in range(ey0,ey1+1):
        for x in range(ex0,ex1+1): n,u=(x-ex0)//17,(x-ex0)%17; f.px(x,y,ramp(MIO,min(.98,.06+.095*(7-n)+(.30 if u==0 else -.05 if u<4 else 0)+.05*math.sin(y*.25+n)+(.18 if y<ey0+16 else 0)+r(.03))))
    [f.mul(x,y,.55+.05*(y-ey0)) for x in range(ex0,ex1+1) for y in range(ey0,ey0+9)]; [f.G(*q,MI,.1,.3,.2) for q in ((ex0-4,ey0-4,ex1+4,ey0-1),(ex0-4,ey0,ex0-1,ey1+4))]
    bordes(f,MIO,0,16,MI[1]); S.fondo(f)
    g=Fa(154,40,3); balaustre(g,0,153,36,32,MI); [(g.G(x,2,x+7,38,MI,.08,.5,.1),mancha(g,x+4,3,5,4,lambda a:1,MI)) for x in (0,146)]; S.pieza('baranda',(g,38,(0,153,6)))
    for n,t in (('butaca',butaca()),('mesita',mesa_vidrio()),('monstera',monstera(8,.8,HOJA,MACE)),('cinta',cinta(9,GRE)),('gomero',gomero(5,96)),('banquillo',hs.banquillo()),('baul',baul())): S.pieza(n,t)
    S.pon('baranda',32,404); S.pon('butaca',330,398); S.pon('mesita',416,402); S.pon('butaca',500,398); S.pon('baul',612,408); S.pon('gomero',716,416); S.pon('cinta',14,212); S.pon('cinta',748,212); S.pon('monstera',196,424) if 0 else None; S.pon('banquillo',236,410)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,W,H); S.muro(36,266,180,280); S.muro(34,266,42,404)
    S.ent=(210,336); S.sal=(0,0,0,0); S.punto('ventana',100,YM+20,'Desde acá se escucha el maullido del gato y el chapuzón de alguien.','Mirar')
    S.escalera(170,334,'hostal_cieloraso_patio','Bajar al patio',(210,336),30,'escala','escala')
    for cx,p,t in PU: S.escalera(cx,YM+12,f'hostal_cieloraso_{p}','Entrar al living' if not t else f'Entrar a la pieza {t}',(cx,YM+36),24,p,'puerta')
    S.guarda(Q+'31_hostal_cieloraso_p2.png')
if __name__=='__main__': pasillo(); living(); pieza2(); pieza3()
