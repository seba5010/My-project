import sys; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from plaza import *
TUR=['8ff0e0','4fd0c0','2fae9f','1f8478','145a52']; NAR=['ffd9a0','fbb566','ef9440','cf7426','9a5318','6b3910']; LAD=['d99a72','b9704a','98553a','75402c','512b1e']; AZU=['7fb8f0','3a86d8','2364b0','174a88','0f3060']; ROJ=['ff8a7a','e8402f','c92a20','9d1a18','6d0f10']
P0=['fffefb','f6f3ea','e5dfd2','cac2b3','a59c8d']
def base(W,H,seed,ks,y0,y1,zoc=None,zy=None,zn=1,oxido=12,techo=12):
    f=Fa(W,H,seed); f.muro(2,y0,W-3,y1,ks,W//10)
    if zoc: f.G(2,zy,W-3,y1,zoc,.12,.3,.25,.04); f.R(2,zy-1,W-3,zy-1,zoc[0]); f.R(2,zy,W-3,zy,zoc[3])
    if zn: f.zinc(0,2,W-1,techo,oxido,3)
    return f
def fin(f,W,y0,y1,escalon=None):
    f.R(2,y1+1,W-3,y1+1,'8b8070')
    if escalon: f.G(escalon[0],y1+1,escalon[1],y1+2,BLA,.1,.3,.3)
    f.piso(1,W-2,y1+3)
    for y in range(y0,y1+1): f.mul(W-3,y,.72); f.mul(W-4,y,.86)
def pan(f,x,y): f.R(x,y,x+3,y+1,'e0a050'); f.R(x,y,x+3,y,'f6cf8a'); f.px(x+1,y+1,'9a5f28'); f.px(x+3,y+1,'9a5f28')
def club():
    f=base(128,88,445,['fff2b8','f7dc8a','e6c165','c49a45','966f2f'],20,79,BUR,66)
    f.viga(0,14,127,19,CAF); f.sombra(2,125,20,8,.55)
    for a,b in((10,34),(93,117)):                                # ventanas altas con arco rebajado y balaustre
        f.R(a-3,32,b+3,65,CAF[2]); f.R(a-1,29,b+1,31,CAF[2]); f.R(a-3,32,a-3,65,CAF[0]); f.R(a-1,29,b+1,29,CAF[0]); f.R(b+3,32,b+3,65,CAF[4])
        f.vidrio(a,33,b,51,.3); m=(a+b)//2; f.R(m,33,m+1,65,CAF[3]); f.R(a,39,b,39,CAF[2])
        f.R(a+1,40,m-2,50,'fff3e0'); f.R(m+3,40,b-1,50,'f0e0c4')
        for x in range(a+1,b,3): 
            for y in range(40,51): f.mul(x,y,.86)
        for y in range(40,51):
            for x in range(a,b+1): f.VID.add((x,y)) if f.P[x,y][0]>200 else None
        f.R(a,52,b,64,'2a1c14'); f.R(a,52,b,52,CAF[0])
        for x in range(a,b+1,3): f.R(x,54,x,63,CAF[1]); f.px(x+1,58,CAF[0]); f.px(x,58,CAF[0]); f.px(x+1,61,CAF[2])
    f.R(50,31,77,79,CAF[2]); f.R(53,28,74,30,CAF[2]); f.R(53,28,74,28,CAF[0]); f.R(50,31,50,79,CAF[0]); f.R(77,31,77,79,CAF[4]); f.vidrio(53,33,74,39,.3,0); f.R(63,33,64,39,CAF[3])
    f.puerta(54,43,73,79,CAF,2,CAF)
    f.R(35,20,92,27,CAF[4]) if False else None
    f.R(30,20,97,28,'121318'); f.G(31,21,96,27,NEG,.45,.25,.2,.02); f.R(30,20,97,20,'6b7079'); w=f.ancho('LOS COMPADRES',L3); f.txt('LOS COMPADRES',64-w//2,22,'fff3d0','4a3a20',L3); f.aire(110,20) if False else None; f.camara(118,24); f.tarjetas(80,60)
    f.farol(41,36); f.farol(82,36); f.R(80,50,86,58,'fffdf2'); f.R(80,50,86,51,'8a2832'); f.R(81,53,85,53,'8f9aa3'); f.R(81,55,84,55,'8f9aa3')
    fin(f,128,20,79,(48,79)); return f,[(30,20,97,28)]
def panaderia():
    f=base(112,92,451,OCR,24,83,CAF,70,1,16,10); f.viga(0,12,111,15,MAD); f.muro(2,16,109,24,OCR,3); f.sombra(2,109,16,5,.7)
    f.R(9,17,102,34,'0a3a24'); f.G(10,18,101,33,['3f9a68','1f7348','125436','0b3b26'],.15,.35,.25,.03); f.R(9,17,102,17,'8fd0a8')
    f.txt('PANADERÍA LA MARRAQUETA',56-f.ancho('PANADERÍA LA MARRAQUETA',L3)//2,20,'d9f5e0',None,L3) if f.ancho('PANADERÍA LA MARRAQUETA',L3)<=90 else print('largo',f.ancho('PANADERÍA LA MARRAQUETA',L3))
    w=f.ancho('PORFIADA'); f.txt('PORFIADA',56-w//2,26,['fff6d0','ffe08c','f0b93c'],'06261a')
    for x in(14,90): pan(f,x,28); pan(f,x+3,30); pan(f,x+1,26)
    f.R(6,38,48,45,'f0d59a') if False else None
    for a,b in((10,47),(62,99)):                                   # dos vanos con vitrina de pan
        f.R(a-3,40,b+3,83,'3f4854'); f.R(a-3,40,b+3,40,'8d99a6'); f.R(a-3,40,a-3,83,'59636f'); f.R(b+3,40,b+3,83,'1b2028')
        f.G(a,43,b,83,['ffffff','eef2f0','cfd8d6','9aa8aa'],.03,.25,.5,.015); f.R(a,43,b,43,'fff6c8'); f.R(a,44,b,44,'ffffff')
        for y in range(46,84,6):
            for x in range(a,b+1): f.mul(x,y,.94)
        for y in range(43,84):
            for x in range(a,b+1): f.VID.add((x,y))
        for y in(50,57,64):
            f.R(a+1,y,b-1,y,'8d99a6'); f.R(a+1,y+1,b-1,y+1,'c4d0d8')
            for x in range(a+2,b-3,5): pan(f,x+(y%2),y-2)
    f.R(20,66,49,82,'e6ebee') if False else None
    f.R(10,69,47,83,'cfd8de'); f.G(10,70,47,83,GRI,.05,.4,.35); f.vidrio(12,71,45,77,.15,1); f.R(10,69,47,69,'ffffff')
    for x in range(13,43,5): pan(f,x,75)
    f.G(64,72,97,83,['3f9a68','1f7348','125436','0b3b26'],.1,.4,.3,.02); f.R(64,71,97,71,'ffffff'); f.R(64,72,97,72,'c4d0d8'); f.R(88,65,94,70,'2a313b'); f.R(89,66,93,68,'7fd0ff'); f.tarjetas(66,75); f.camara(100,37)
    f.R(50,56,59,72,MAD[3]); f.G(51,57,58,71,NEG,.3,.2,.2); f.R(52,59,57,59,'ffd95a'); f.R(52,62,56,62,'fff3cd'); f.R(52,65,57,65,'fff3cd'); f.R(52,68,55,68,'ffb070')
    f.farol(52,40); f.farol(104,42)
    fin(f,112,16,83,(8,49)); return f,[(9,17,102,34)]
def soda():
    f=Fa(112,84,507); f.muro(2,6,109,75,TUR,8); f.viga(0,2,111,6,['e6fff9','a8efe4','6fd0c2','3f9a8e']); f.sombra(2,109,7,4,.72)
    f.G(2,68,109,75,TUR,.55,.25,.2,.03); f.R(2,67,109,67,TUR[0])
    f.R(16,8,95,26,AZU[4]); f.G(17,9,94,25,AZU,.35,.3,.25,.03); f.R(16,8,95,8,AZU[0]); w=f.ancho('FUENTE DE SODA',L3); f.txt('FUENTE DE SODA',56-w//2,11,'d9ecff',None,L3); w=f.ancho('CHUCHOCA'); f.txt('CHUCHOCA',56-w//2,17,['ffffff','fff6c0','ffdc62'],'081c3a')
    for x0 in(19,85): f.dib('.YYY.\nYOYOY\nYYOYY\nYOYOY\nYYOYY\n.GYG.\nGG.GG',x0,13,{'Y':c('ffdc62'),'O':c('e79a12'),'G':c('5aa84c')})
    for a,b in((5,26),(85,106)):                                   # rejas plegables
        f.R(a-1,31,b+1,75,'2a2d34'); f.G(a,32,b,75,['4a7ea8','2c557c','1a3654'],.1,.4,.3,.05)
        for y in range(32,76):
            for x in range(a,b+1): f.VID.add((x,y))
        for y in range(32,76):
            for x in range(a,b+1):
                if (x+y)%7==0 or (x-y)%7==0: f.px(x,y,'8d99a6' if y%2 else '59636f')
        f.R((a+b)//2,32,(a+b)//2,75,'3f4854')
    f.R(31,31,80,75,'c4d0d8'); f.G(32,32,79,75,['fff3d6','f0c98a','a8683a','5a3420'],.05,.2,.5,.05)
    for y in range(32,76):
        for x in range(32,80): f.VID.add((x,y))
    f.R(34,34,77,44,'c92a20'); f.R(34,34,77,34,'ff8a7a'); w=f.ancho('COMPLETOS',L3); f.txt('COMPLETOS',56-w//2,37,'fff6d0','6d0f10',L3)
    for x in range(35,77,7): f.R(x,47,x+3,51,['e2583e','ffd95a','62c98a','fff3cd','c98a4e','9ee0f0'][(x//7)%6]); f.px(x,47,'ffffff'); f.R(x-1,52,x+4,52,'5f371b')
    f.R(32,63,79,75,'f4f7fa'); f.G(32,65,79,75,ROJ,.2,.3,.3,.03); f.R(32,63,79,63,'ffffff'); f.R(32,64,79,64,'b9c3ca')
    for x in(35,72): f.R(x,59,x+1,62,'e23a30'); f.R(x+3,59,x+4,62,'ffd21f'); f.px(x,58,'ffffff'); f.px(x+3,58,'ffffff')
    for x in(38,50,62,74): f.R(x-2,69,x+2,70,'fffef9'); f.R(x,71,x,75,'93a3af'); f.R(x-2,70,x+2,70,'b9c3ca')
    for x0,k in((28,'fffdf2'),(82,'fff3cd')): f.R(x0,36,x0+2,42,k); f.R(x0,45,x0+2,49,'ff8a7a')
    f.camara(100,10); f.tarjetas(29,53) if False else None
    fin(f,112,7,75,(30,81)); return f,[(16,8,95,26),(34,34,77,44)]
def chancha():
    f=base(128,84,541,P0,18,75,None,None,1,14,11); f.viga(0,13,127,18,['ffcf8a','e6a55f','c98438','96602a']); f.sombra(2,125,19,7,.6)
    f.zocalo(2,62,125,75)
    f.R(28,20,99,35,'e6dccb') if False else None
    f.dib('''
...o..oo.....
..OOOOOOOo...
.OOPPPPPPOo.o
OOPPPPPPPPOo.
OKPPPPPPPPPO.
nnPPPPPPPPPO.
nnOPPPPPPPOO.
.OOOOOOOOOO..
..OO....OO...
..DD....DD...''',22,21,{'O':c('e0a92a'),'P':c('ffd95a'),'o':c('b8821c'),'K':c('2a170c'),'n':c('ffb070'),'D':c('7a4a1c')})
    f.txt('LA CHANCHA',39,20,'8a5d14',None,L3); f.txt('DORADA',39,27,['f0b93c','d8951f','a26612'],'e0d6c4'); print('dorada',39+f.ancho('DORADA'))
    f.txt('COMIDA CASERA',76,28,'6b5a4c',None,L3) if False else None
    f.puerta(10,37,27,75,MAD,2,MAD)
    for a in(12,20): f.vidrio(a,41,a+4,60,.3,0); f.R(a,47,a+4,47,MAD[2]); f.R(a,54,a+4,54,MAD[2])
    f.ventana(40,40,65,58,CAF,0,2,'d3c0a8')
    f.R(42,50,63,58,'fff3e0') if False else None
    f.puerta(76,37,87,75,MAD,1,MAD); f.vidrio(78,41,85,58,.3,0); f.R(78,49,85,49,MAD[2])
    f.ventana(98,40,117,58,CAF,0,2,'d3c0a8')
    for a,b in((40,65),(98,117)):
        for x in range(a,b+1):
            for y in range(41,46):
                if f.P[x,y][2]>f.P[x,y][0]: f.px(x,y,'d8372f' if (x//3)%2 else 'fff3cd'); f.VID.add((x,y))
    f.farol(32,37); f.farol(91,37); f.abierto(84,22); f.tarjetas(12,63)
    f.R(66,62,73,78,MAD[2]); f.G(67,63,72,75,NEG,.3,.2,.2); f.R(68,65,71,65,'ffd95a'); f.R(68,68,71,68,'fff3cd'); f.R(68,71,70,71,'ff8a7a')
    f.dib('..T......TT.\n.TT.....TTTt\nTTTTTTTTTKTn\ntTTTTTTTTTTT\n.TtTTTTTtt..\n.T.T..T.T...\n.t.t..t.t...',44,69,{'T':c('d8a868'),'t':c('a87a42'),'K':c('2a170c'),'n':c('2a170c')})   # el perro de la foto
    fin(f,128,19,75,(8,30)); return f,[(20,19,86,35)]
def tacita():
    f=base(96,84,547,P0,18,75,NEG,64,1,10,10); f.viga(0,12,95,17,['fffef9','efe6d5','d3c5ae','a59680']); f.sombra(2,93,18,6,.62); f.G(2,18,6,75,BUR,.1,.4,.2); f.mul(7,40,.9); f.colonial=True
    for a,b in((14,30),(66,82)):
        f.viga(a-6,30,b+6,34,MAD); f.viga(a-4,35,b+4,36,MAD); f.puerta(a,41,b,75,MAD,2,MAD); m=(a+b)//2
        for q in(a+1,m+2): f.vidrio(q,44,q+5,58,.3,0); f.R(q,50,q+5,50,MAD[2]); f.R(q+2,44,q+2,58,MAD[2])
    f.R(38,37,58,59,'2a170c'); f.G(39,38,57,58,NEG,.25,.2,.2); w=f.ancho('MENU',L3); f.txt('MENÚ',48-w//2,41,'ffe9a0',None,L3)
    for i,y in enumerate((48,51,54)): f.R(41,y,41+(12,9,13)[i],y,('fff3cd','c9f5d8','ffc9b0')[i])
    f.R(36,19,38,19,'3b3f47') if False else None
    # letrero actual: placa oscura con letras claras
    f.R(20,19,77,28,'1c1e24'); f.G(21,20,76,27,NEG,.4,.25,.2,.02); f.R(20,19,77,19,'d98a5a'); f.txt('TACITA DE GREDA',49-f.ancho('TACITA DE GREDA',L3)//2,21,'ffd9b8','0a0b0e',L3); f.camara(80,24)
    # letrero colgante con taza
    f.R(86,30,95,30,'2a2d34'); f.R(87,31,87,32,'2a2d34'); f.R(94,31,94,32,'2a2d34'); f.R(85,33,95,45,'1c1e24'); f.dib('.o.o.\n..o..\nTTTTT.\nTTTTTT\nTTTTT.\n.TTT..\nTTTTTT',88,35,{'o':c('d8c4a0'),'T':c('d98a5a')})
    f.farol(8,38); f.farol(59,38) if False else None
    f.farol(32,37); f.farol(60,37)
    f.R(34,60,45,79,MAD[1]); f.G(35,61,44,76,NEG,.3,.2,.2); f.R(37,63,42,63,'ffb070'); f.R(37,66,43,66,'fff3cd'); f.R(37,69,41,69,'fff3cd'); f.R(37,72,42,72,'9ee0c0'); f.R(35,77,36,80,MAD[3]); f.R(43,77,44,80,MAD[3])
    fin(f,96,18,75,(11,33)); return f,[(20,19,77,28)]
def alivio():
    f=base(112,84,514,P0,18,75,AZU,64,1,20,11); f.viga(0,13,111,17,['fffef9','efe6d5','d3c5ae','a59680']); f.sombra(2,109,18,6,.62)
    f.R(8,19,103,36,'7a8794'); f.G(9,20,102,35,['ffffff','f4f7fa','dbe3ea'],.05,.4,.3,.02); w=f.ancho('FARMACIA',L3)
    f.txt('FARMACIA',16,22,'174a88',None,L3); f.txt('DON ALIVIO',16,28,['3a86d8','2364b0','174a88'],'cfd9e4'); print('alivio',16+f.ancho('DON ALIVIO'))
    asoma(f,'mesero_barba',93,22,34,24)  # don Alivio, inventado
    for y in range(38,46):                                        # toldo azul
        for x in range(6-(y-38)//3,107+(y-38)//3):
            f.px(x,y,ramp(AZU,(.05 if (x//6)%2 else .30)+.05*(y-38)+r(.03)))
    for x in range(4,109): 
        if (x//4)%2: f.px(x,46,AZU[2]); f.px(x,47,AZU[3]) 
    f.sombra(4,107,48,5,.6)
    f.R(18,48,93,75,'3b3f47'); f.G(19,49,92,75,['f7fbff','cfe0ee','7f9bb5','3f566e'],.05,.2,.5,.04)
    for y in range(49,76):
        for x in range(19,93): f.VID.add((x,y))
    for y in(53,58):
        f.R(34,y+3,77,y+3,'93a3af')
        for x in range(35,76,4): k=['e2583e','2f8a3c','2a62b0','ffd95a','ff9fc0','ffffff'][(x*7//4+y)%6]; f.R(x,y,x+2,y+2,k); f.px(x,y,'ffffff')
    f.R(32,64,79,75,AZU[2]); f.G(32,66,79,75,AZU,.4,.25,.25,.03); f.R(32,64,79,64,'ffffff'); f.R(32,65,79,65,'b9c3ca'); f.R(52,68,59,73,'fffef9'); f.R(55,69,56,72,'d8372f'); f.R(54,70,57,71,'d8372f')
    for a in(19,82):                                              # rejas blancas plegadas
        for y in range(49,76):
            for x in range(a,a+11):
                if (x+y)%6==0 or (x-y)%6==0 or x in(a,a+10): f.px(x,y,'fffef9' if (x+y)%2 else 'cfd8e0')
    f.R(3,50,15,62,'c92a20'); f.R(3,50,15,50,'ff8a7a'); f.txt('2X1',4,54,'fff6d0',None,L3); f.R(97,50,106,62,'2364b0'); f.R(97,50,106,50,'7fb8f0'); f.R(101,53,102,59,'ffffff'); f.R(99,55,104,56,'ffffff')
    fin(f,112,18,75,(17,94)); return f,[(8,19,103,36)]
def zapateria():
    f=Fa(144,120,22); f.muro(2,12,141,60,['ffd9b0','f7b880','e59a5c','c07a42','8f562c'],10); f.G(2,60,141,111,NAR,.12,.35,.12,.03)
    for a,b,y in((0,47,10),(48,95,5),(96,143,10)): f.viga(a,y,b,y+4,NAR); f.sombra(max(2,a),min(141,b),y+5,4,.7)
    f.muro(50,10,93,14,['ffd9b0','f7b880','e59a5c','c07a42'],1)
    for x in(4,49,92,137): f.G(x,12,x+2,111,NAR,.02,.5,.1,.02); [f.mul(x+3,y,.8) for y in range(14,112)]
    for a in(12,30,102,120): f.R(a-2,24,a+13,44,'8f562c'); f.vidrio(a-1,25,a+12,43,.35); f.R(a+5,25,a+6,43,'c4d0d8'); f.R(a-3,45,a+14,45,'ffe9c8'); f.R(a-3,46,a+14,46,'8f562c')
    f.R(60,18,83,38,'8f562c'); f.vidrio(62,20,81,36,.35); f.R(71,20,72,36,'c4d0d8')
    for x0 in(16,124): f.R(x0,38,x0+9,45,'e6ebee'); f.R(x0,38,x0+9,38,'ffffff'); f.R(x0+1,40,x0+5,40,'9aa5ae'); f.R(x0+1,42,x0+5,42,'9aa5ae'); f.R(x0+7,41,x0+8,43,'5b6772'); f.R(x0,46,x0+9,46,'6f7f8c')
    f.R(2,59,141,59,'ffe9c8'); f.R(2,60,141,60,'9a5318')
    f.R(24,48,119,58,ROJ[4]); f.G(25,49,118,57,ROJ,.25,.35,.25,.03); f.R(24,48,119,48,ROJ[0]); w=f.ancho('ZAPATERÍA EL CALLO'); print('zap',w); f.txt('ZAPATERÍA EL CALLO',72-w//2,51,['ffffff','fff6e0','ffe0b8'],'5a0c0c') if w<92 else (f.txt('ZAPATERÍA',29,52,'ffe0d0',None,L3),f.txt('EL CALLO',69,50,['ffffff','fff6e0','ffe0b8'],'5a0c0c'))
    def zapato(x,y,k,k2): f.dib('.KK...\n.KKK..\n.KKKKk\nkkkkkk',x,y,{'K':c(k),'k':c(k2)})
    for a,b in((9,44),(100,135)):
        f.R(a-2,66,b+2,104,'5a3a1c'); f.vidrio(a,68,b,102,.12); f.R(a-2,66,b+2,66,'ffe9c8')
        for y in(76,86,96):
            f.R(a+1,y+4,b-1,y+4,'dbe3e9'); 
            for n,x in enumerate(range(a+2,b-5,8)): zapato(x,y,*[('8a2832','4a121a'),('3b3f47','121318'),('c98a4e','6b4226'),('2364b0','0f3060'),('ff9fc0','a83a64')][(n+y//10)%5])
        f.R(a-2,103,b+2,104,'c4d0d8')
    f.R(52,64,91,111,'5a3a1c'); f.R(52,64,91,64,'ffe9c8'); f.G(54,66,89,73,['ffffff','e4e6e6','bfc4c8','949ba2'],.05,.3,.5)
    for a,b in((54,70),(73,89)): f.vidrio(a,75,b,110,.3); f.R(b-1 if a<60 else a,88,b if a<60 else a+1,95,'e6ebee')
    f.R(58,78,66,88,'fffdf2'); f.R(59,80,65,82,'d8372f'); f.R(59,85,63,85,'8f9aa3'); f.R(77,78,85,88,'ffd95a'); f.R(78,80,84,82,'8a2832'); f.R(78,85,82,85,'9a5318')
    f.farol(47,66); f.farol(93,66); f.camara(118,62); f.tarjetas(60,97); f.abierto(76,97) if False else None
    f.R(2,112,141,112,'8b8070'); f.G(50,112,93,113,BLA,.1,.3,.3); f.piso(1,142,114)
    for y in range(12,112): f.mul(141,y,.72)
    return f,[(24,48,119,58)]
def bodega():
    f=Fa(176,96,23)
    for y in range(12,88):                                        # tablas horizontales
        for x in range(2,174):
            j=(y-12)%5; t=int((x+((y-12)//5)*37)/29); random.seed(t*91+(y-12)//5*7); q=random.uniform(-.1,.12); random.seed(x*31+y*977); f.px(x,y,ramp(LAD,.22+q+.22*(x-2)/172+(.32 if j==4 else -.08 if j==0 else 0)+r(.03)))
            if (x+((y-12)//5)*37)%29==0: f.mul(x,y,.78)
    f.viga(0,8,175,12,['e6ebee','b9c3ca','8d99a6','5b6772']); f.sombra(2,173,13,5,.62)
    f.viga(58,0,118,6,['e6ebee','b9c3ca','8d99a6','5b6772'])
    for x in(60,88,115): f.R(x,7,x+1,30,'93a3af')
    f.G(60,7,116,30,['bfe4f5','7fb4d6','4a7ea8','2c557c'],.1,.3,.35,.03)
    for y in range(7,31):
        for x in range(60,117): f.VID.add((x,y))
    for x in range(60,118,14): f.R(x,7,x,87,'8d99a6'); f.R(x+1,7,x+1,87,'5b6772')
    f.R(60,30,117,33,'5b6772'); f.R(60,30,117,30,'dbe3e9')
    # letrero rojo
    f.R(6,20,56,42,ROJ[4]); f.G(7,21,55,41,ROJ,.12,.4,.35,.03); f.R(6,20,56,20,ROJ[0]); f.txt('BODEGA',10,23,'ffe0b8',None,L3); f.txt('LA YAPA',10,31,['ffffff','fff6e0','ffe0a0'],'5a0c0c'); print('yapa',10+f.ancho('LA YAPA'))
    # entrada
    for a,b in((62,73),(76,87),(90,101),(104,115)): f.vidrio(a,34,b,86,.35)
    f.R(60,50,117,51,'dbe3e9')
    for x in(88,89): f.R(x,34,x,86,'c4d0d8')
    for x,k in((63,'e8402f'),(105,'6a3a8a')): f.R(x,54,x+9,66,k); f.R(x+1,56,x+8,58,'ffe48a'); f.R(x+1,61,x+6,61,'ffffff'); f.R(x+1,63,x+7,63,'ffffff')
    # afiches grandes
    f.R(124,22,166,46,'4a2a78'); f.G(125,23,165,45,['8a5ac8','6a3aa0','4a2478'],.1,.4,.4,.03); f.R(124,22,166,22,'c0a0f0'); f.txt('MÁS POR',130,27,'ffe48a',None,L3); f.txt('MENOS',130,35,['ffffff','fff6c0','ffdc62'],'2a1048')
    for x0,k in((14,'f6bf34'),(32,'d8372f'),(134,'2f8a3c'),(150,'e2583e')): f.R(x0,52,x0+10,67,'fffef9'); f.R(x0+1,53,x0+9,57,k); f.R(x0+2,60,x0+8,60,'8f9aa3'); f.R(x0+2,63,x0+6,63,'8f9aa3')
    f.zocalo(2,80,59,87,['e6ebee','c4c8cc','a0a5aa','7c8288','5b6066','3f4348']); f.zocalo(118,80,173,87,['e6ebee','c4c8cc','a0a5aa','7c8288','5b6066','3f4348'])
    for k in range(4):                                            # carros
        x=124+k*7; f.R(x,74,x+9,74,'e8edf2'); f.R(x+1,79,x+8,79,'93a3af'); f.R(x-2,72,x-1,73,'e8402f'); [f.R(x+i,75,x+i,78,'b9c3ca') for i in range(1,9,2)]; f.R(x+2,80,x+2,84,'59636f'); f.R(x+2,84,x+8,84,'7b8796'); f.px(x+3,86,'1b2028'); f.px(x+8,86,'1b2028')
    for x0,ks in((8,('ffe48a','f0b93c')),(22,('b9e08a','5fa03c')),(36,('ffc09a','e2703a'))): # sacos
        f.G(x0,74,x0+10,87,['f3e3c0','d9c294','b0945f'],.1,.4,.3); f.R(x0+1,72,x0+9,74,ks[1]); f.R(x0+2,71,x0+7,72,ks[0]); f.R(x0,75,x0+10,75,'8a7040')
    f.farol(56,46) if False else None
    f.R(2,88,173,88,'8b8070'); f.G(60,88,117,89,BLA,.1,.3,.3); f.piso(1,174,90)
    for y in range(12,88): f.mul(173,y,.72); f.mul(172,y,.86)
    return f,[(6,20,56,42),(124,22,166,46)]
N={'facade_club_social_vicuna':club,'facade_panaderia_vicuna':panaderia,'facade_fuente_soda_vicuna':soda,'facade_restaurante_chancha_vicuna':chancha,'facade_cafeteria_tacita_vicuna':tacita,'facade_farmacia_alivio_vicuna':alivio,'facade_zapateria_vicuna':zapateria,'facade_bodega_vicuna':bodega}
if __name__=='__main__':
    T={}
    for n,g in N.items(): fa,l=g(); T[n]=fa.variantes(D+n,l)
    V=list(T.values()); Z=4; h=Image.new('RGB',(1990,1230),(131,133,138))
    for i,(x,y) in zip(V,((8,8),(530,8),(990,8),(1450,8),(8,400),(410,400),(870,400),(1280,770))):
        g=i[0].resize((i[0].width*Z,i[0].height*Z),0); h.paste(g,(x,y),g)
    for q,(i,x) in enumerate(((0,8),(2,530))): g=V[i][4].resize((V[i][4].width*Z,V[i][4].height*Z),0); h.paste(g,(x,880),g)
    h.save('Reports/QA_Capturas/fachadas_mistral_cerca.png')
