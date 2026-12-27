import sys; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from piezas import *
D='Reports/Dispatch/arte/fachadas/'; T={}
CRE=['fff3cd','fbe3a6','f0cf86','dcb469','bd9350','96713c']; OCR=['ffd9a0','f6bf7c','e6a55f','cc8848','a86a36','7f4d28']
GRI=['8d929a','6b7079','50555e','3b3f47','2a2d34']; ROJ=['f0808a','d64a58','b23040','8a2030','5f1522']; BLA=['fffdf6','f3ede0','ded5c4','c0b4a1','9a8d7b']; CAF=['a9805a','866042','694731','4e3323','352117']
VER=['4fd07f','1fa257','0f8546','0a6636','064625']
def farmacia():
    f=Fa(128,80,302); f.colonial=True
    f.muro(2,8,125,72,CRE,16)
    f.viga(0,3,127,7,ROJ); f.R(0,2,127,2,'ffb3b3'); f.sombra(2,125,8,4,.7)       # filo rojo del techo
    f.viga(0,17,127,23,GRI); f.sombra(2,125,24,8,.56)                              # banda gris
    f.zocalo(2,58,125,72)
    # letrero verde
    f.G(12,17,105,35,VER,.22,.35,.25,.03); f.R(12,17,105,17,'8ff0b2'); f.R(12,35,105,35,'043019')
    for y in range(18,35):
        a=80+(y-18)//3
        for i in range(5): f.px(a+i,y,ramp(['fff2a8','f6cf45','d39a1c'],i/4))
        for x in range(a+5,105): f.px(x,y,ramp(['e9f7ee','bcd9c8','86b59a'],(x-86)/19+(y-18)/30))
    for x0,y0,x1,y1 in((91,24,101,28),(94,21,98,31)): f.R(x0,y0,x1,y1,'0f8546')
    for x in range(91,102): f.px(x,24,'35b86c')
    for y in range(21,32): f.px(94,y,'35b86c')
    f.R(94,24,98,28,'0f8546')
    f.txt('CATAPLASMA',16,26,['ffffff','fffbe0','ffe9a0'],'043019'); f.txt('FARMACIA LA',16,20,'c9f5d8',None,L3)
    for x in range(12,106): f.mul(x,36,.6); f.mul(x,37,.78)
    # entrada de vidrio con marco rojo
    f.R(41,36,76,73,ROJ[2]); f.R(41,36,76,36,ROJ[0]); f.R(41,36,41,73,ROJ[1]); f.R(76,36,76,73,ROJ[4]); f.R(44,39,73,73,'1b2028')
    for a,b in((45,51),(53,58),(60,65),(67,72)): f.vidrio(a,41,b,71,.34)
    f.R(44,40,73,40,'c4d0d8')
    for x in(52,59,66): f.R(x,41,x,72,'93a3af')
    for x,y,k in((46,46,'ff9b3d'),(46,55,'62c98a'),(68,46,'ffd95a'),(68,55,'ff7a86')):
        f.R(x,y,x+3,y+6,'fffdf2'); f.R(x+1,y+1,x+2,y+3,k); f.R(x,y+5,x+2,y+5,'9aa5ae')
    f.R(54,52,56,54,'0f8546'); f.px(55,52,'ffffff'); f.R(54,53,56,53,'ffffff'); f.px(55,54,'ffffff')
    for y in range(56,63): f.px(58,y,'ffffff'); f.px(60,y,'b3bfca')
    for i,(a,b) in enumerate(((42,75),(40,77),(38,79))):                           # gradas claras
        f.G(a,73+i,b,73+i,BLA,.05+.2*i,.3,0); 
    # vanos con cortina metalica y afiches
    for x0 in(88,109):
        f.R(x0-2,39,x0+13,57,ROJ[2]); f.R(x0-2,39,x0+13,39,ROJ[0]); f.R(x0-2,39,x0-2,57,ROJ[1])
        for y in range(41,57):
            for x in range(x0,x0+12): f.px(x,y,ramp(['fdfdfb','e4e6e6','bfc4c8','949ba2'],.12+.3*(x-x0)/12+(.0,.12,.42)[(y-41)%3]+r(.03)))
        f.R(x0-2,57,x0+13,57,ROJ[4])
    f.R(103,42,106,50,'d23a45'); f.R(103,42,106,42,'ff8d8d'); f.R(104,44,105,45,'ffe9a0'); f.R(104,47,105,47,'ffffff'); f.R(104,49,105,49,'ffffff')
    f.R(30,43,36,52,'fffdf2'); f.R(30,43,36,43,'a78bd0'); f.R(31,45,35,45,'8f9aa3'); f.R(31,47,34,47,'8f9aa3'); f.R(31,49,35,49,'8f9aa3'); f.R(30,53,36,53,'a99c88')
    f.farol(6,38); f.farol(80,38); f.farol(121,38)
    # bicicletero
    for x in range(8,30): f.px(x,64,'8d99a6'); f.px(x,74,'2a313b')
    for x in range(8,31,4): f.R(x,64,x,74,'59636f'); f.px(x,64,'c4d0d8')
    f.camara(108,27); f.tarjetas(63,62); f.abierto(46,62) if False else None
    f.R(2,73,37,73,'8b8070'); f.R(80,73,125,73,'8b8070'); f.piso(1,126,74)
    for y in range(24,73): f.mul(2,y,1.06); f.mul(125,y,.72); f.mul(124,y,.85)
    return f,[(12,17,105,35)]
def supermercado():
    f=Fa(176,104,384); NE=['5a5f68','3b3f47','2a2d34','1c1e24','121318']; f.colonial=True
    # cuerpo lateral bajo y torreon de esquina
    f.muro(2,34,60,94,CRE,12); f.muro(116,34,173,94,CRE,12); f.muro(56,16,120,94,['fffbe6','fdf0c8','f1dda6','ddc283','bd9d60','967a48'],10)
    f.muro(2,26,55,36,CRE,4); f.muro(121,26,173,36,CRE,4)
    for a,b in((0,57),(119,175)): f.viga(a,25,b,29,ROJ); f.R(a,24,b,24,'ffb3b3'); f.sombra(max(2,a),min(173,b),30,5,.68)
    f.viga(50,14,126,17,ROJ); f.tejas(50,1,126,13,14); f.sombra(56,120,18,6,.6)
    for y in range(16,95): f.mul(56,y,1.05); f.mul(57,y,1.03); f.mul(119,y,.86); f.mul(120,y,.70); f.mul(55,y,.80); f.mul(121,y,.62); f.mul(122,y,.76); f.mul(123,y,.88)
    f.zocalo(2,79,173,94)
    for y in range(79,95): f.mul(56,y,1.08); f.mul(120,y,.75)
    # banda negra
    f.viga(0,47,175,55,NE); f.R(0,47,175,47,'8d929a'); f.sombra(2,173,56,7,.58)
    f.viga(54,45,122,57,NE); f.R(54,45,122,45,'a9aeb6'); f.sombra(56,120,58,5,.6)
    # cartel cuadrado redondeado: carrito cojo
    for y in range(20,44):
        for x in range(74,103):
            e=min(x-74,102-x)+min(y-20,43-y)
            if e>=3 or (e>=2 and min(x-74,102-x)>0 and min(y-20,43-y)>0): f.px(x,y,ramp(['ff7b6b','e8402f','c92a20','9d1a18'],.08+.4*(x-74)/28+.4*(y-20)/23+r(.03)))
    for x in range(77,100): f.px(x,20,'ffb3a5'); f.px(x,43,'6d0f10'); f.mul(x+1,44,.6)
    for y in range(23,41): f.px(74,y,'ff9a8b'); f.px(102,y,'7d1213'); f.mul(103,y+1,.7); f.mul(104,y+1,.85)
    CAR='''
WW..................
.WW.................
..W.................
..WWWWWWWWWWWWWWWWW.
...WyWyWyWyWyWyWyW..
...WyWyWyWyWyWyWyW..
...WWWWWWWWWWWWWW...
....WyWyWyWyWyWyW...
....WyWyWyWyWyWy....
....WWWWWWWWWWWW....
.....W..............
.....WWWWWWWWWWW....
....................
.....KK..........T..
....KGGK.......TTT..
....KGGK........KK..
.....KK........KGGK.
...............KGGK.
................KK..'''
    f.dib(CAR,78,22,{'W':c('ffffff'),'y':c('ffd95a'),'K':c('2a1416'),'G':c('d5dde4'),'T':c('ffe9a0')})
    w=f.ancho('EL CARRITO COJO'); 
    f.txt('EL CARRITO',57,48,['ffffff','f4f4f0','d5dad8'],'000000'); f.txt('SUPERMERCADO',2,49,'e9e4d2',None,L3); f.txt('COJO',57+f.ancho('EL CARRITO')+0,48,'ffffff') if False else None
    f.txt('COJO',130,48,['fff2a8','ffd95a','f0b32e'],'000000')
    # dos entradas de vidrio
    for x0,x1 in((62,84),(92,114)):
        f.R(x0-1,62,x1+1,94,'3b3f47'); f.G(x0,60,x1,65,['ffffff','e4e6e6','bfc4c8','949ba2'],.05,.3,.5); f.vidrio(x0,66,x1,93,.52); m=(x0+x1)//2
        for x in(m,x0+6,x1-6): f.R(x,66,x,93,'8d99a6' if x!=m else 'c4d0d8')
        for x in range(x0,x1+1): f.px(x,77,'dfe7ec'); f.px(x,78,'8f9aa3')
        for x in(x0+1,x1-5):
            f.R(x,68,x+4,74,'fffdf2'); f.R(x+1,69,x+3,71,'ff8d4a' if x==x0+1 else '62c98a'); f.R(x+1,73,x+3,73,'9aa5ae')
        for y in range(80,94):                                                    # frutas y cajas adentro
            for x in range(x0+1,x1):
                if y in(84,85,90,91) and x not in(m,x0+6,x1-6): f.px(x,y,random.choice(['f4b942','e2583e','7fbf5a','f0dc8a','c98a4e'])); f.LUZ.discard((x,y))
        f.R(x0-1,94,x1+1,94,'d9dde0')
    f.zocalo(86,79,90,94); 
    # ventanas de los costados con afiches rojos
    for x0 in(8,28,132,152):
        f.ventana(x0,63,x0+13,75,ROJ,0,2,'fff3cd'); f.R(x0+1,64,x0+5,74,'d8372f'); f.R(x0+1,64,x0+5,64,'ff8d7a'); f.R(x0+2,67,x0+4,69,'ffe48a'); f.R(x0+2,71,x0+4,71,'ffffff')
    for x in(3,49,125,168): f.farol(x,59)
    f.camara(118,60); f.camara(56,60); f.aire(8,36) if False else None
    # carritos estacionados
    for k in range(3):
        x=16+k*7
        f.R(x,84,x+9,84,'e8edf2'); f.R(x+1,89,x+8,89,'93a3af'); f.px(x-1,83,'d8372f'); f.px(x-2,82,'d8372f')
        for i in range(1,9,2): f.R(x+i,85,x+i,88,'b9c3ca')
        f.R(x+2,90,x+2,92,'59636f'); f.R(x+2,92,x+8,92,'7b8796'); f.px(x+3,94,'1b2028'); f.px(x+8,94,'1b2028'); f.px(x+2,94,'59636f')
    # cajones de fruta
    for x0,k in((130,['ff9b3d','f07a22','c75a12']),(142,['7fd06a','4fa844','2f7a30']),(154,['ff6a5a','d8372f','9d1a18'])):
        f.G(x0,86,x0+10,94,MAD,.15,.3,.3); f.R(x0,90,x0+10,90,MAD[4]); f.R(x0,86,x0+10,86,MAD[0])
        for i,yy in((2,81),(5,81),(0,83),(3,83),(6,83),(8,83)):
            f.R(x0+i,yy,x0+i+2,yy+2,k[1]); f.px(x0+i,yy,k[0]); f.px(x0+i+1,yy,k[0]); f.px(x0+i+2,yy+2,k[2]); f.px(x0+i+2,yy+1,k[2])
    f.R(2,95,173,95,'8b8070'); f.G(56,95,120,96,BLA,.1,.4,.3); f.piso(1,174,96)
    for y in range(36,95): f.mul(173,y,.72); f.mul(172,y,.86)
    return f,[(74,20,102,43),(0,47,175,55),(54,45,122,57)]
def museo():
    f=Fa(96,72,334)
    f.muro(2,20,93,66,OCR,14); f.G(2,53,93,66,CAF,.12,.3,.25,.04); f.R(2,52,93,52,'c99a6c'); f.R(2,53,93,53,CAF[3])
    f.zinc(0,2,95,14,8,2); f.viga(0,16,95,19,CAF); f.sombra(2,93,20,7,.55)
    f.R(8,23,41,33,'8b929a'); f.G(9,24,40,32,['ffffff','eef1f4','cfd6dc'],.05,.4,.3); f.txt('MUSEO',18,26,['3a6ab0','28518f','1b3b6e']) if False else f.txt('MUSEO',18,25,'2a4f8c',None,L3); f.R(17,31,38,31,'9aa5ae'); 
    f.dib('.KK..KK\nKYYKKYY\nKYOKKOY\n.KKBBK.\nKOYKKYO\n.KK..KK',10,25,{'K':c('3a2414'),'Y':c('ffc83a'),'O':c('ef7a1e'),'B':c('1b1410')})
    f.puerta(12,37,21,66,CAF,1,None,1)
    f.R(27,35,46,57,'7a6a2a'); f.G(28,36,45,56,['f6f08a','e6db55','c9ba3c'],.1,.35,.3); f.R(28,36,45,38,'7aa83a')
    BI=[('.K.\nRRR\nKRK\nR.R','R','c8352a'),('K.K\nGGG\nKGK\n.K.','G','2f8a3c'),('KK.\n.BB\nKBB\n.K.','B','2a62b0'),('O.O\nOKO\nOKO\n...','O','ef7a1e')]
    for n in range(12):
        t,k,h=BI[(n*5+n//4)%4]; f.dib(t,29+(n%4)*4,40+(n//4)*5,{'K':c('2a1c10'),k:c(h)})
    f.ventana(57,38,79,51,CAF); f.fronton(52,84,33,6,['c99a6c','a9805a','694731','4e3323'])
    f.aplique(85,34); f.camara(44,22); f.txt('334',4,28,'5a3a22',None,L3) if False else None
    f.R(2,67,93,67,'8b8070'); f.G(10,67,23,68,BLA,.15,.3,.3); f.piso(1,94,68)
    for x in(4,87): 
        for y in range(20,53): f.mul(x,y,.93)
    for y in range(20,67): f.mul(93,y,.72); f.mul(92,y,.86)
    return f,[(8,23,41,33)]
def cultura():
    f=Fa(112,72,335); f.colonial=True
    f.muro(2,20,109,66,OCR,16); f.G(2,53,109,66,CAF,.12,.3,.25,.04); f.R(2,52,109,52,'c99a6c'); f.R(2,53,109,53,CAF[3])
    f.zinc(0,2,111,14,10,2); f.viga(0,16,111,19,CAF); f.sombra(2,109,20,7,.55)
    f.R(18,22,91,32,CAF[4]); f.G(19,23,90,31,MAD,.2,.35,.25,.05); f.R(18,22,91,22,MAD[0]); f.txt('CASA DE LA CULTURA',21,25,'ffe9b0','2a170c',L3)
    f.ventana(9,39,31,51,CAF); f.fronton(4,36,35,5,['c99a6c','a9805a','694731','4e3323'])
    f.R(41,35,51,59,'5f371b'); f.G(42,36,50,58,['b98a5a','94643a','6e4526'],.1,.3,.4); f.R(42,38,50,39,'fff3cd'); f.R(43,41,49,41,'fff3cd'); f.R(42,44,48,45,'ffd95a'); f.R(44,48,49,54,'d8622c'); f.R(45,49,47,52,'ffb070'); f.R(42,56,50,56,'9ed06a'); f.R(41,35,51,35,'8d99a6')
    f.viga(54,33,71,35,CAF); f.R(56,36,69,53,MAD[3]); f.R(56,36,69,36,MAD[0]); f.G(58,38,67,51,['f7ead4','dcc7a8','b99f7f'],.15,.4,.2)
    f.dib('..KKKK..\n.KkkkkK.\nKkkLLLK.\nKkLLLLs.\nKkLKLKs.\nKkLLLLLs\nKkLLLLs.\nKKLLKKs.\n.KkLLL..\n..KLLs..\n.LLLLLs.\nLLLLLLLs',59,39,{'K':c('8c7358'),'k':c('b99f7f'),'L':c('fff6e4'),'s':c('a58b6c')})
    f.puerta(82,38,98,66,MAD,2,CAF,2); f.farol(75,36); f.R(86,34,94,36,'f7ead4') if False else None
    for x0 in(28,):
        f.G(x0,60,x0+10,66,['d98a5a','b5633a','84412a'],.1,.6,.2); f.R(x0-1,59,x0+11,59,'eaa06e'); f.R(x0-1,60,x0+11,60,'7a3a26')
        for _ in range(130):
            a=random.gauss(x0+5,3.6); b=random.gauss(54,3.2)
            if abs(a-x0-5)<9 and 46<b<60: f.px(int(a),int(b),random.choice(['2f6b34','3f8a3f','5aa84c','24532b','7cc25e']))
        for _ in range(12):
            a,b=int(random.gauss(x0+4,3.2)),int(random.gauss(53,2.6)); f.px(a,b,'ff6f9f'); f.px(a+1,b,'d23a72'); f.px(a,b-1,'ffb3cd')
    f.R(2,67,109,67,'8b8070'); f.G(79,67,101,68,BLA,.15,.3,.3); f.piso(1,110,68)
    for y in range(20,67): f.mul(109,y,.72); f.mul(108,y,.86)
    return f,[(18,22,91,32)]
N={'facade_farmacia_vicuna':farmacia,'facade_supermercado_vicuna':supermercado,'facade_museo_entomologico_vicuna':museo,'facade_casa_cultura_vicuna_v2':cultura}
for n,g in N.items(): f,l=g(); T[n]=f.variantes(D+n,l)
# la cuadra completa, en el orden aprobado del juego
E='Assets/_Projet/Resources/Exterior/'; import glob
def fila(v,suf):
    A=lambda n: Image.open((glob.glob(E+n+suf+'.png') or glob.glob('Assets/_Projet/**/'+n+suf+'.png',recursive=True) or glob.glob('Assets/_Projet/**/'+n+'.png',recursive=True))[0]).convert('RGBA')
    L=[(26,T['facade_supermercado_vicuna'][v]),(37,T['facade_farmacia_vicuna'][v]),(45,T['facade_casa_cultura_vicuna_v2'][v]),(53,A('facade_casona_colonial_vicuna')),(60,T['facade_museo_entomologico_vicuna'][v]),(66,A('store_verduleria_elena')),(71,A('facade_banco_patito_vicuna')),(80,A('store_pescaderia_lucas'))]
    W=62*16; o=Image.new('RGBA',(W,190),(0,0,0,255)); P=o.load(); nt=(.42,.46,.72) if v else (1,1,1); random.seed(4)
    for y in range(190):
        for x in range(W):
            if y<118: k=(150-(y//8)%2*4+random.randint(-4,4),)*3; k=(178+random.randint(-6,6),146+random.randint(-6,6),104)
            elif y<150:
                t=((x//8)+(y//8))%4; k=[(196,92,84),(222,205,176),(70,72,78),(222,205,176)][t]; g=.86 if x%8==0 or y%8==0 else 1; k=tuple(int(q*g)+random.randint(-4,4) for q in k)
            elif y<154: k=(168,170,174) if y<152 else (104,106,112)
            else: k=(66+random.randint(-4,4),)*2+(72,)
            P[x,y]=tuple(max(0,min(255,int(q*m))) for q,m in zip(k,nt))+(255,)
    for x0,i in L: o.alpha_composite(i,((x0-25)*16,124-i.height+(4 if i.height>70 else 0)))
    return o
a,b=fila(0,''),fila(4,'_night_lit'); o=Image.new('RGBA',(a.width,a.height*2+6)); o.paste(a,(0,0)); o.paste(b,(0,a.height+6))
o.resize((o.width*2,o.height*2),0).convert('RGB').save('Reports/QA_Capturas/cuadra_chacabuco.png')
Z=6; h=Image.new('RGB',(1800,1060),(131,133,138))
for i,(x,y) in zip(T.values(),((10,10),(735,10),(10,560),(700,600))): g=i[0].resize((i[0].width*Z,i[0].height*Z),0); h.paste(g,(x,y),g)
h.save('Reports/QA_Capturas/fachadas_chacabuco_cerca.png')
