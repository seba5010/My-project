# Casino El Peso Perdido por dentro: salon alfombrado, maquinas con luces, mesa grande de Junta y Gana, caja y barra.
from formas import *
from plantas import gomero,monstera,palmera
Q='Reports/QA_Capturas/interiores/'
CIR=['b070c8','7e3c98','56246e','3a164e','260c36','14051c']; TER=['ff9a9a','ee3a50','c41c3a','90102a','5a0a1e','34050f']; CEL=['d8ffff','7af0ff','20b4e0','1470a8','0a3c68']; MAG=['ffe0f4','ff8ad0','e83aa0','a01c74','5c0e48']; LIM=['e8ffc0','9aff8a','38c458','1c8038','0c4420']; NAJ=['fff0b0','ffc060','f08a24','b85010','6a2a08']; VIO=['f0dcff','c090ff','8a4ae0','5626a0','2e1060']
def brillo(f,cx,cy,rx,ry,k,a):                                   # luz de color sobre lo ya pintado
    for y in range(int(cy-ry),int(cy+ry)+1):
        for x in range(int(cx-rx),int(cx+rx)+1):
            d=((x-cx)/rx)**2+((y-cy)/ry)**2
            if d<1 and 0<=x<f.W and 0<=y<f.H and f.P[x,y][3]==255: f.P[x,y]=mez(f.P[x,y],c(k),a*(1-d)**1.3)
def neon(f,fn,a,b,k,k2,n=60):
    pts=[]
    for i in range(n+1):
        x,y=fn(a+(b-a)*i/n); q=(round(x),round(y)); 
        if not pts or q!=pts[-1]: pts.append(q)
    L=[]
    for (x0,y0),(x1,y1) in zip(pts,pts[1:]): m=max(abs(x1-x0),abs(y1-y0)); L+=[(round(x0+(x1-x0)*i/m),round(y0+(y1-y0)*i/m)) for i in range(m)]
    for x,y in L[::3]: brillo(f,x,y,6,6,k2,.16)
    for x,y in L: f.px(x,y,k); f.px(x+1,y,k2)
def foco(f,x,y,k): brillo(f,x,y,5,5,k,.5); [f.px(x+a,y+b,q) for a,b,q in ((0,0,'ffffff'),(1,0,k),(0,1,k),(1,1,k),(-1,0,k),(0,-1,k))]
def simbolo(f,x,y,n):                                            # comidas chicas de los rodillos, 9x9
    D=[('....ggg..\n...gg....\n.rrr.rrr.\nrRrrrRrrr\nrrrrrrrrr\nrrrr.rrrr\n.rr...rr.',{'g':'4cae4a','r':'d8243a','R':'ffc0b8'}),('..ooooo..\n.oOOOOoo.\n.wwgwwgw.\n.rrrrrrr.\nooooooooo\n.ooooooo.',{'o':'d88a38','O':'ffd090','w':'fff8e0','g':'5fb548','r':'c8302a'}),('...yy....\n..yyyy...\n.yYyYyy..\n.yyYyyyg.\n.gyyYygg.\n.ggyygg..\n..gggg...',{'y':'ffd040','Y':'fff4a8','g':'4c9438'}),('...eee...\n..ewwwe..\n.ewwyywe.\n.ewyyywe.\n.ewwywwe.\n..eeeee..',{'e':'d8dfe6','w':'ffffff','y':'ffb020'}),('....y....\n...yyy...\nyyyyYyyyy\n.yyYYyyy.\n..yyyyy..\n..yy.yy..\n.yy...yy.',{'y':'ffb828','Y':'fff4b0'}),('.b.....b.\n.bbbbbbb.\n.bvvvvvb.\nbbvVvvvbb\n.bvvvvvb.\n..bbbbb..',{'b':'a8562c','v':'e8803a','V':'ffd090'})]
    m,k=D[n%6]; f.dib(m,x,y,{a:c(b) for a,b in k.items()})
def maquina(ks,seed,tit):                                        # tragamonedas de mueble curvo con corona, rodillos y botonera
    f=Fa(62,104,seed); by=98; ks=K(ks); suelo(f,5,56,by-1,6,150); cx=30
    for y in range(30,by):                                       # mueble: cintura angosta, base ancha
        t=(y-30)/(by-30); w=21-2.6*math.sin(max(0,(t-.45)/.55)*math.pi)+(2.4 if t>.92 else 0)
        for e in range(-round(w),round(w)+1):
            u=e/w; f.px(cx+e,y,ramp(ks,max(0,min(.99,.26+.26*u+.20*t+(.26 if u>.90 else 0)-(.20 if -.94<u<-.80 else 0)+r(.02)))))
    for y in range(4,34):                                        # corona luminosa
        v=(y-34)/30; w=23*(1-abs(v)**2.8)**.5 if v>-1 else 0
        for e in range(-round(w),round(w)+1):
            u=e/(w+.1); q=abs(u)>.86 or y<7; f.px(cx+e,y,ramp(ORO,.10+.35*(u+1)/2+.2*(y-4)/30) if q else ramp(['ffffff',ks[0],ks[1],ks[2]],.10+.75*math.hypot(u*.8,(y-20)/20)+r(.02)))
    simbolo(f,cx-4,9,seed); f.txt(tit,cx-f.ancho(tit,L3)//2,21,ks[4],None,L3); f.R(cx-18,28,cx+18,28,'ffffff')
    for i in range(9): a=math.pi*(1+i/8); foco(f,round(cx+20.5*math.cos(a)),round(29+22.5*math.sin(a)),('ffe27a','ff9ad8')[i%2])
    f.R(cx-19,33,cx+19,57,ORO[3]); f.R(cx-19,33,cx+19,33,ORO[0]); f.R(cx-19,33,cx-19,57,ORO[1]); f.R(cx-17,35,cx+17,55,'160a20')
    for i in range(3):                                           # rodillos abombados
        x=cx-16+i*11
        for y in range(36,55): z=abs(y-45)/9.5; f.R(x,y,x+9,y,ramp(['fffdf4','f0e6d4','b8a890','6a5a60'],z**2.2*.95))
        for q in (-1,0,1): simbolo(f,x+1,42+q*9,seed+i*2+q+1) if q==0 else None
        [f.mul(X,Y,.9) for X in(x,x+9) for Y in range(36,55)]
    f.R(cx-17,45,cx-17,46,'ff3a4a'); f.R(cx+17,45,cx+17,46,'ff3a4a'); [f.P.__setitem__((cx-14+q,37+q),mez(f.P[cx-14+q,37+q],c('ffffff'),.6)) for q in range(12)]
    f.R(cx-17,59,cx+17,63,'120a1a'); f.txt(('777','250','999')[seed%3],cx-5,59,'ff5a4a',None,L3)
    for y in range(65,73): [f.px(cx+e,y,ramp(MET,.12+.09*(y-65)+.2*(e+20)/40)) for e in range(-20-(y-65)//4,21+(y-65)//4)]    # botonera inclinada
    for i,k in enumerate(('ff5a5a','ffc23a','5ae070','5ac8ff')): f.R(cx-16+i*7,67,cx-12+i*7,69,k); f.R(cx-16+i*7,67,cx-13+i*7,67,'ffffff'); f.R(cx-16+i*7,70,cx-12+i*7,70,'2a2030')
    mancha(f,cx+15,68,4,3.4,lambda a:1,['ffffff','ff8a8a','e8203a','8a0c20'])
    for y in range(76,90): [f.px(cx+e,y,ramp(ks,.62+.2*abs(e)/14)) for e in range(-13,14) if (abs(e)/14)**3+(abs(y-83)/8)**3<1]
    f.dib('...o...\n..ooo..\n.oo.oo.\n..oo...\n...oo..\n.oo.oo.\n..ooo..\n...o...',cx-3,79,{'o':c('ffd75a')})
    f.R(cx-14,91,cx+14,95,'1a0e22'); f.R(cx-15,96,cx+15,96,ORO[1]); [mancha(f,x,94,2.6,1.6,lambda a:1,ORO) for x in(cx-9,cx-4,cx+3,cx+8)]
    linea(f,cx+22,40,cx+25,62,MET[2],2); linea(f,cx+25,40,cx+27,62,MET[4]); mancha(f,cx+24,37,4.4,4.4,lambda a:1,['ffffff','ff7a7a','e0203a','900c20','4a0612']); f.R(cx+20,60,cx+27,65,MET[3]); f.R(cx+20,60,cx+27,60,MET[0])
    return f,by,(8,52,16)
def gran_mesa():                                                 # gabinete ancho de Junta y Gana
    f=Fa(152,136,31); by=129; cx=76; suelo(f,8,143,by-1,8,150); random.seed(9)
    for y in range(26,by):
        t=(y-26)/(by-26); w=62-5*math.sin(max(0,(t-.60)/.40)*math.pi)+(3 if t>.95 else 0)
        for e in range(-round(w),round(w)+1): u=e/w; f.px(cx+e,y,ramp(VIO,max(0,min(.99,.40+.20*u+.24*t+(.2 if u>.95 else 0)-(.24 if -.975<u<-.92 else 0)+r(.02)))))
    for x in range(cx-66,cx+67):                                 # copete ondulado
        u=(x-cx)/66; y0=round(7+7*abs(u)**2.2+2.4*math.cos(u*13)); 
        for y in range(y0,31): f.px(x,y,ramp(ORO,.05+.5*(u+1)/2) if y<y0+2 or y>28 or abs(u)>.965 else ramp(['8a2a9a','5c1470','34083f'],.05+.6*(y-y0)/22+r(.02)))
    t='JUNTA Y GANA'; grande(f,t,cx-f.ancho(t),13,['ffffff','fff0a0','ffc23a'],'240630') if f.ancho(t)*2<120 else f.txt(t,cx-f.ancho(t)//2,17,['ffffff','fff0a0','ffc23a'],'240630'); print('jg',f.ancho(t))
    for i in range(16): u=-1+2*i/15; foco(f,round(cx+62*u),round(8+7*abs(u)**2.2+2.4*math.cos(u*13*62/66)),('fff2a0','7af0ff','ff9ad8')[i%3])
    f.R(cx-52,34,cx+52,97,ORO[3]); f.R(cx-52,34,cx+52,35,ORO[0]); f.R(cx-52,34,cx-51,97,ORO[1]); f.R(cx-49,37,cx+49,94,'1a0a2a')
    for j in range(5):                                           # tablero de comidas
        for i in range(8):
            x,y=cx-48+i*12,38+j*11; k=[('fff4d8','ecd2a4'),('f8dcae','d8b078')][(i+j)%2]; f.G(x,y,x+10,y+9,k,.1,.4,.4,.01); f.R(x,y,x+10,y,'fffdf0'); simbolo(f,x+1,y+1,random.randint(0,5))
    for i in(2,3,4): x,y=cx-48+i*12,38+2*11; brillo(f,x+5,y+5,9,8,'ffff80',.55); simbolo(f,x+1,y+1,4)
    [f.P.__setitem__((cx+20+q-w_,38+q),mez(f.P[cx+20+q-w_,38+q],c('ffffff'),.22)) for q in range(54) for w_ in(0,1,2,10)]
    for y in range(99,110): [f.px(cx+e,y,ramp(MET,.10+.07*(y-99)+.25*(e+60)/120)) for e in range(-58-(y-99)//3,59+(y-99)//3)]
    for s in(-1,1): X=cx+s*38; f.R(X-1,96,X,103,MET[4]); mancha(f,X,95,5,5,lambda a:1,['ffffff','ff9a9a','e8203a','900c20']); [mancha(f,X-s*(12+q*8),104,3,2.3,lambda a:1,[ 'ffffff',k,k,'402040']) for q,k in enumerate(('5ae070','5ac8ff'))]
    f.R(cx-9,101,cx+9,107,'120a1a'); f.txt('20',cx-3,102,'ffd040',None,L3)
    for y in range(112,126): [f.px(cx+e,y,ramp(VIO,.72+.2*abs(e)/50)) for e in range(-48,49) if (abs(e)/49)**6+(abs(y-119)/7.5)**4<1]
    for i in range(7): simbolo(f,cx-45+i*14,115,i)
    neon(f,lambda t:(cx-59,38+t),0,84,'d8ffff','30c8ff',20); neon(f,lambda t:(cx+58,38+t),0,84,'d8ffff','30c8ff',20); return f,by,(14,138,22)
def pichanga():                                                  # maquina Super Pichanga: tablero de luces arriba y mesa de vidrio inclinada adelante
    f=Fa(84,150,41); by=143; cx=42; suelo(f,6,78,by-2,7,150); S2='Reports/Dispatch/arte/casino2/salida/'
    T=Image.open(S2+'pinball_tablero.png').convert('RGB').resize((58,58),Image.LANCZOS); T=T.load(); m=Image.open(S2+'pinball_mesa.png').convert('RGBA'); fo=Image.new('RGBA',m.size,(30,90,46,255)); fo.alpha_composite(m); Mp=fo.convert('RGB').resize((60,44),Image.LANCZOS).load()
    for y in range(14,96):                                       # mueble de atras
        t=(y-14)/82; w=33-3.0*math.sin(max(0,(t-.72)/.28)*math.pi)
        for e in range(-round(w),round(w)+1): u=e/w; f.px(cx+e,y,ramp(CEL,max(0,min(.99,.42+.20*u+.16*t+(.24 if u>.94 else 0)-(.26 if -.97<u<-.88 else 0)+r(.02)))))
    for x in range(cx-36,cx+37):                                 # copete con forma de arco y pelotas
        u=(x-cx)/36; y0=round(3+9*abs(u)**2.4)
        for y in range(y0,20): f.px(x,y,ramp(ORO,.05+.5*(u+1)/2) if y<y0+2 or y>17 else ramp(['2c78e0','1a3c98','0c1a52'],.05+.6*(y-y0)/15+r(.02)))
    t='PICHANGA'; f.txt(t,cx-f.ancho(t,L3)//2,9,'fff2a8','0a1440',L3)
    for i in range(11): u=-1+2*i/10; foco(f,round(cx+33*u),round(5+9*abs(u)**2.4),('fff2a0','ff9ad8','7af0ff')[i%3])
    f.R(cx-31,20,cx+30,81,ORO[3]); f.R(cx-31,20,cx+30,20,ORO[0]); f.R(cx-31,20,cx-31,81,ORO[1]); [f.px(cx-29+i,22+j,'%02x%02x%02x'%T[i,j]) for i in range(58) for j in range(58)]
    [f.P.__setitem__((cx-8+q,24+q),mez(f.P[cx-8+q,24+q],c('ffffff'),.28)) for q in range(34)]
    for y in range(84,122):                                      # mesa inclinada: mas ancha al frente
        t=(y-84)/37; w=29+9*t
        for e in range(-round(w),round(w)+1):
            a=abs(e)/w
            if a>.90: f.px(cx+e,y,ramp(ORO,.08+.3*(e>0)+.3*(a-.9)*10*(e>0)))
            else: k=Mp[min(59,int((e/w/.90+1)/2*60)),min(43,int(t*43))]; f.px(cx+e,y,'%02x%02x%02x'%k)
    [f.P.__setitem__((cx-20+q//2,87+q),mez(f.P[cx-20+q//2,87+q],c('ffffff'),.4)) for q in range(30)]; [f.P.__setitem__((cx-18+q//2,87+q),mez(f.P[cx-18+q//2,87+q],c('ffffff'),.25)) for q in range(30)]
    for y in range(122,131): [f.px(cx+e,y,ramp(CEL if y>123 else ORO,max(0,min(.99,.10+.07*(y-122)+.2*(e+38)/76)))) for e in range(-39+(y-122)//4,40-(y-122)//4)]
    for i,k in enumerate(('d83a44','e88a2c','2c8a4c','8a4cb8','3c4c5c','2c78c8','e05a9a','6a4a32')): f.R(cx-34+i*6,125,cx-31+i*6,127,k); f.R(cx-34+i*6,125,cx-32+i*6,125,'ffffff')
    for i,k in enumerate(('ff4a4a','4aa8ff','ff4a4a')): mancha(f,cx+19+i*6,126,2.6,2.2,lambda a:1,['ffffff',k,'40101a'])
    for s in(-1,1):                                              # patas cromadas
        for y in range(131,by): [f.px(round(cx+s*(33+(y-131)*.18)+e),y,ramp(MET,.12+.25*(e+1))) for e in(-1,0,1,2)]
        mancha(f,cx+s*35,by-1,4,2,lambda a:1,NEG)
    for y in range(131,137): [f.mul(cx+e,y,.7) for e in range(-30,31)]
    f.R(cx+34,112,cx+37,121,MET[2]); mancha(f,cx+38,118,3,3,lambda a:1,['ffffff','ff8a8a','e8203a','8a0c20']); return f,by,(5,79,46)
def piso_taburete(ks,seed=3):                                    # taburete giratorio acolchado
    f=Fa(30,40,seed); by=35; suelo(f,5,24,by-1,4,130); mancha(f,15,by-3,9,3.6,lambda a:1,MET); f.R(13,14,16,by-4,MET[2]); f.R(13,14,13,by-4,MET[0]); f.R(16,14,16,by-4,MET[4]); mancha(f,15,by-10,6.4,2,lambda a:1,MET)
    mancha(f,15,13,11.4,5.4,lambda a:1+.02*math.sin(a*8),K(ks)[1:],a=.40); mancha(f,15,9.5,11.2,5.2,lambda a:1+.02*math.sin(a*8),ks,a=.28); f.px(15,9,K(ks)[4]); [f.px(15+q,8+abs(q)//3,K(ks)[3]) for q in(-6,-3,3,6)]; return f,by,(8,21,7)
def caja_casino():                                               # caja: meson curvo con vidrio y barrotes dorados
    f=Fa(132,112,12); by=106; suelo(f,4,127,by-1,6,130)
    for y in range(8,66):                                        # arco del cubiculo
        for x in range(4,128):
            u=(x-66)/62; a=8+13*abs(u)**2.4
            if y>=a:
                m=y<a+6 or abs(u)>.90
                if m: f.px(x,y,ramp(ORO,.06+.45*(u+1)/2+(.22 if y>=a+4 and abs(u)<.90 or .90<abs(u)<.92 else 0)+r(.02)))
                elif y<a+20: f.px(x,y,ramp(TER,.35+.25*abs(math.sin(x*.42))+.02*(y-a)+r(.02)))
                elif y-a-20<5+3*math.sin(x*.42): f.px(x,y,ramp(TER,.62+.2*math.sin(x*.42)))
    t='CAJA'; f.R(46,11,86,25,ORO[4]); f.G(47,12,85,24,['5a1a70','2e0a40'],.1,.4,.4); f.R(46,11,86,11,ORO[0]); f.txt(t,66-f.ancho(t)//2,15,['fff6c0','ffc23a'])
    for x in list(range(16,48,8))+list(range(86,118,8)): f.R(x,44,x,72,ORO[0]); f.R(x+1,44,x+1,72,ORO[3])
    f.R(16,52,42,53,ORO[1]); f.R(86,52,112,53,ORO[1])
    for y in range(70,by):                                       # meson
        t=(y-70)/(by-70)
        for x in range(4,128):
            u=(x-66)/62; e=abs(u)**5*4
            if y<=by-1-e: f.px(x,y,ramp(ORO,.08+.09*(y-70)+.2*(u+1)/2) if y<75 else ramp(NOG,.30+.22*(u+1)/2+.22*t+(.22 if (x-4)%31 in(0,30) else -.10 if (x-4)%31==1 else 0)+r(.03)))
    for q in range(4): mancha(f,20+q*31,90,10,9,lambda a:1+.07*math.cos(a*8),ORO,a=.34); mancha(f,20+q*31,90,7.4,6.6,lambda a:1,TER,a=.34,k=.3); f.dib('...o...\n..ooo..\n.oo....\n..ooo..\n....oo.\n..ooo..\n...o...',17+q*31,87,{'o':c('ffe27a')})
    for i in range(6): [mancha(f,28+(i%3)*8,69-j*2-(i%2),3.8,1.8,lambda a:1,[('ff7a7a','e8203a','8a0c20'),('8ae0ff','2090d8','0c4a80'),('b0ffa0','38b050','105028')][i%3]) for j in range(3+i%3)]
    f.G(92,60,110,70,NEG,.2,.3,.4); f.G(94,57,108,63,['8fe6f2','44c0dc','12648e'],.1,.4,.4); mancha(f,60,67,5,3,lambda a:1,ORO); f.R(58,68,62,69,ORO[3]); return f,by,(6,125,34)
def repisa():                                                    # repisa iluminada de la barra
    f=Fa(150,80,13); by=76
    for y in range(6,72):
        for x in range(6,145):
            u=(x-75)/69; a=6+10*abs(u)**3
            if y>=a: b=y<a+4 or abs(u)>.94; f.px(x,y,ramp(ORO,.08+.5*(u+1)/2) if b else ramp(['6ae8ff','2a8ad0','3a2a90','1e0a40'],.10+.7*math.hypot(u*.7,(y-34)/44)+r(.02)))
    t='BARRA'; f.R(50,8,100,22,ORO[4]); f.G(51,9,99,21,['5a1a70','2e0a40'],.1,.4,.4); f.R(50,8,100,8,ORO[0]); f.txt(t,75-f.ancho(t)//2,12,['d8ffff','30c8ff'])
    for q,y in enumerate((42,64)):
        x=14; n=q
        while x<132: x+=(botella(f,x,y,n) if n%4 else frasco(f,x,y,n)) or 8; x+=1; n+=1
        f.R(11,y+1,138,y+2,'ffffff'); f.R(11,y+3,138,y+3,'5a90c0')
    return f,by,None
def barra():                                                     # meson de jugos y picoteo
    f=Fa(150,116,14); by=110; suelo(f,4,145,by-1,6,130)
    for y in range(74,by):
        t=(y-74)/(by-74)
        for x in range(3,147):
            u=(x-75)/72; e=abs(u)**6*5
            if y<=by-1-e: f.px(x,y,ramp(['fff8ff','d8c8e8','8a70a8'],.10+.12*(y-74)+.3*(u+1)/2) if y<79 else ramp(TER,.22+.30*abs(math.sin(x*math.pi/18))+.20*t+.10*u+r(.02)))
    f.R(6,by-7,143,by-6,ORO[1]); f.R(6,by-5,143,by-5,ORO[3]); [f.R(x,82,x,by-9,ORO[1]) for x in range(12,144,18)]
    vaso(f,40,75,'ff6a4a'); vaso(f,48,76,'ffd040'); vaso(f,118,75,'7ae070'); mancha(f,100,73,11,3.6,lambda a:1,BLA); [mancha(f,93+i*5,71-(i%2)*2,3.4,2.6,lambda a:1+.1*math.sin(a*3),PINO) for i in range(4)]; return f,by,(5,144,34)
def mesita(seed=4):                                              # mesa redonda con mantel y vaso
    f=Fa(52,46,seed); by=41; suelo(f,8,43,by-1,5,130); mancha(f,26,by-3,10,3,lambda a:1,ORO); f.R(24,18,28,by-4,ORO[2]); f.R(24,18,24,by-4,ORO[0]); f.R(28,18,28,by-4,ORO[4])
    for y in range(12,28):
        for x in range(4,49): u=(x-26)/21.5; b=20+5.5*math.sqrt(max(0,1-u*u))+1.6*math.sin(x*.9); (f.px(x,y,ramp(TER,.30+.28*abs(math.sin(x*.45))+.16*u+r(.02))) if abs(u)<=1 and y<=b else None)
    mancha(f,26,13,22,8.5,lambda a:1,TER,a=.18,k=.18,filo=.93); vaso(f,18,14,'ff9a3a'); vaso(f,32,12,'7ae0ff'); [mancha(f,25+i*3,17-(i%2),3.4,1.6,lambda a:1,ORO) for i in range(3)]; return f,by,(12,40,10)
def poste():
    f=Fa(18,42,5); by=38; suelo(f,3,14,by-1,3,120); mancha(f,9,by-3,7,2.8,lambda a:1,ORO); f.R(8,9,10,by-4,ORO[1]); f.R(10,9,10,by-4,ORO[3]); mancha(f,9,7,4.2,4.2,lambda a:1,ORO); return f,by,(5,13,5)
def arana(f,cx,y,g=1.0):                                         # lampara de lagrimas de cristal
    f.R(cx,0,cx,y,ORO[2]); mancha(f,cx,y,4,3,lambda a:1,ORO)
    for n,(rr,dy) in enumerate(((26,8),(18,17),(10,25))):
        rr=round(rr*g); mancha(f,cx,y+dy,rr,3.2,lambda a:1,ORO)
        for i in range(-rr+2,rr-1,4): h=5+round(4*math.cos(i/rr*1.4)); [f.px(cx+i,y+dy+3+q,ramp(['ffffff','d8f4ff','a0c8f0','ffe8b0'],q/h)) for q in range(h)]; f.px(cx+i+1,y+dy+4,'ffffff')
        if n<2: [ (f.R(cx+i,y+dy-6,cx+i+1,y+dy-3,'fff8e0'),foco(f,cx+i,y+dy-8,'ffdf80')) for i in range(-rr+3,rr-1,9)]
    brillo(f,cx,y+16,48,34,'ffe8a0',.22)
def casino():
    W,H,YM=704,560,132; S=Salon('casino_peso_perdido','Casino El Peso Perdido',W,H); f=Fa(W,H,77); S.YM=YM
    # muro: terciopelo plisado, friso dorado y zocalo de madera
    for x in range(W):
        p=(x%22)/22
        for y in range(YM):
            f.px(x,y,ramp(CIR,.34+.26*abs(math.sin(p*math.pi*1.0)-.2)+.12*(1-y/YM)*0+.14*(y/YM)+r(.015)))
        for y in range(YM-26,YM): f.px(x,y,ramp(NOG,.36+.012*(y-YM+26)+(.24 if x%44==0 else -.10 if x%44==1 else 0)+r(.03)))
        f.px(x,YM-27,ORO[0]); f.px(x,YM-26,ORO[1]); f.px(x,YM-25,ORO[3]); f.px(x,YM-3,ORO[2]); f.px(x,YM-2,ORO[3]); f.px(x,YM-1,ORO[4])
        d=20+round(9*abs(math.sin(x*math.pi/64)))                # guardamalleta con flecos
        for y in range(8,d): f.px(x,y,ramp(TER,.24+.22*abs(math.sin(x*math.pi/64*4))+.02*(y-8)+r(.02)))
        f.px(x,d,ORO[0]); f.px(x,d+1,ORO[2]); [f.px(x,d+2+q,ORO[1 if x%2 else 3]) for q in range(3)]; [f.mul(x,d+5+q,.62+.07*q) for q in range(5)]
        for y in range(8): f.px(x,y,ramp(ORO,.75-.07*y))
    for x0 in(0,168,506,W-30):                                   # columnas con estria y capitel de hojas
        for y in range(8,YM):
            for i in range(30):
                u=(i-14.5)/15; w=1 if y<26 or y>YM-12 else .80
                if abs(u)<=w: f.px(x0+i,y,ramp(ORO,.10+.6*(u+1)/2+.03*((y*2+i)%7==0)) if y<26 or y>YM-12 else ramp(['fff8f0','ecd8e8','c0a0c8','86648e'],.12+.55*(u/w+1)/2+(.18 if i%5==0 else 0)+r(.02)))
        for q in range(5): mancha(f,x0+3+q*6,21,3.6,6,lambda a:1-.2*(math.sin(a)>.5),ORO,a=.30)
    # letrero central con neon y premio mayor
    cx=W//2
    for y in range(30,100):
        for x in range(cx-128,cx+129):
            u=(x-cx)/128; v=(y-65)/35; d=(abs(u)**4+abs(v)**3)**(1/3.4)/(1-.03*math.cos(u*14))
            if d<1: f.px(x,y,ramp(ORO,.05+.5*(u+v+2)/4) if d>.955 else ORO[4] if d>.94 else ramp(['4a1c70','2c0c4a','160428'],.05+.6*math.hypot(u,v)+r(.02)))
    t='EL PESO PERDIDO'; grande(f,t,cx-f.ancho(t),40,['ffffff','ffe0f4','ff7ac8'],'3a0a40'); brillo(f,cx,48,100,18,'ff60c0',.14)
    f.R(cx-78,64,cx+78,88,'0c0614'); f.R(cx-78,64,cx+78,64,ORO[1]); f.R(cx-78,88,cx+78,88,ORO[3]); t='PREMIO MAYOR'; f.txt(t,cx-f.ancho(t,L3)//2,67,'ffd75a',None,L3); g=Fa(80,8,1); g.txt('500000',0,0,'ff5a4a',None,L3)
    w=g.ancho('500000',L3); [f.R(cx-w+i*2,75+j*2,cx-w+i*2+1,75+j*2+1,'ff6a50' if j<3 else 'ff3a3a') for i in range(w) for j in range(5) if g.P[i,j][3]]; brillo(f,cx,80,60,12,'ff4030',.16)
    for i in range(40): a=2*math.pi*i/40; u,v=math.cos(a),math.sin(a); e=(abs(u)**4+abs(v)**3)**(-1/3.4)*.975*(1-.03*math.cos(u*14)); foco(f,round(cx+128*u*e),round(65+35*v*e),('fff2a0','ff9ad8','7af0ff')[i%3])
    for s in(-1,1):                                              # guindas y trebol de neon
        X=cx+s*152; [neon(f,lambda t,a=a:(X+a+6*math.cos(t),76+6*math.sin(t)),0,2*math.pi,'ffe0e4','ff3058') for a in(-8,8)]; neon(f,lambda t:(X-8+10*t,70-22*t+4*t*t),0,1,'e0ffd8','40e070',20); neon(f,lambda t:(X+8-6*t,70-20*t),0,1,'e0ffd8','40e070',20)
    arana(f,106,20,.8); arana(f,W-106,20,.8)
    # alfombra de espirales
    for y in range(YM,H-14):
        for x in range(8,W-8):
            u=(x-8)//88; v=(y-YM)//76; X=(x-8)%88-44; Y=(y-YM)%76-38; s=1 if (u+v)%2 else -1; d=math.hypot(X,Y*1.1); a=math.atan2(Y,X)
            k=ramp(CIR,.52+.06*math.sin(x/9)*math.sin(y/7)+r(.03)); z=math.sin(3*a*s+5.2*math.log(d+4))
            if 7<d<37: 
                if z>.80: k=mez(ramp(ORO,.45+.010*d+r(.05)),k,.42)
                elif z>.62: k=ramp(CIR,.80)
                elif z<-.90 and d<30: k=mez(ramp(MAG,.60+r(.05)),k,.45)
            elif d<=7: k=ramp(ORO if d>4.6 else MAG,.30+.05*d+r(.05))
            D2=math.hypot(abs(X)-44,abs(Y)-38)
            if D2<11: q=D2/(7.4+2.6*math.cos(5*math.atan2(abs(Y)-38,abs(X)-44))); k=mez(ramp(CEL,.5+.35*q+r(.04)),k,.4) if q<1 else k
            f.px(x,y,k)
    for y in range(YM+60,H-14):                                  # camino rojo al centro, de borde ondulado
        e=46+2*math.sin(y/7)
        for x in range(round(cx-e),round(cx+e)+1):
            d=e-abs(x-cx); q=abs(((x-cx)+(y%28)-14)%28-14)+abs(y%28-14)
            f.px(x,y,ramp(ORO,.25+.15*(x>cx)+r(.05)) if 2<d<5 else TER[5] if d<=2 else ramp(TER,.44+(.16 if abs(q-14)<1.5 else 0)+(-.14 if q<3 else 0)+r(.03)))
    oscuro(f,8,W-9,YM,12,.5); [f.mul(8+j,y,.7+.03*j) for y in range(YM,H-16) for j in range(10)]
    # luces de color en el piso, delante de cada maquina
    LA=[(44,CEL),(110,NAJ),(176,MAG)]; LB=[(W-44-62,LIM),(W-110-62,VIO),(W-176-62,TER)]
    for x,k in LA+LB: brillo(f,x+30,300,44,30,K(k)[1],.34)
    brillo(f,cx,250,110,46,'ffc8ff',.24); brillo(f,95,190,80,30,'ffe0a0',.22); brillo(f,W-95,190,86,30,'80e8ff',.22)
    bordes(f,NOG,0,16,ORO[1]); portal(f,cx,NOG); felpudo(f,cx,'SUERTE',TER[2:]+[TER[-1]],H-46); S.fondo(f)
    S.muro(0,0,W,YM+2); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,cx-28,H); S.muro(cx+28,H-18,W,H); S.ent=(cx,H-34); S.sal=(cx-26,H-14,cx+26,H)
    # muebles
    for i,((x,k),t) in enumerate(zip(LA+LB,('COMPLETO','CHOCLO','HUEVO','ESTRELLA','OLLA','GUINDA'))): S.pieza(f'maquina{i+1}',maquina(k,i+1,t)); S.pon(f'maquina{i+1}',x,286)
    for q,k in enumerate((TER,VIO)): S.pieza(f'taburete{q+1}',piso_taburete(k,q+3))
    for i,(x,_) in enumerate(LA+LB): S.pon(f'taburete{i%2+1}',x+15,313)
    S.pieza('gran',gran_mesa()); S.pon('gran',cx-76,214)
    S.pieza('caja',caja_casino()); S.pon('caja',30,172); S.pieza('repisa',repisa()); S.pon('repisa',W-182,137); S.pieza('barra',barra()); S.pon('barra',W-182,172)
    S.pieza('mesita',mesita()); S.pon('mesita',W-202,440); S.pieza('pichanga',pichanga()); S.pon('pichanga',104,474); S.pon('pichanga',196,474)
    for n,cara in(('este','este'),('oeste','oeste')): S.pieza('silla_'+n,silla_tapiz(VIO,cara,ORO))
    for x,y in((W-202,440),): S.pon('silla_este',x-34,y+2); S.pon('silla_oeste',x+46,y+2)
    S.pieza('palma',palmera(9,118,156)); S.pon('palma',-56,530); S.pon('palma',W-100,530)
    S.pieza('mata',monstera(5,.72,mac=ORO)); S.pon('mata',cx-132,214); S.pon('mata',cx+50,214)
    S.pieza('poste',poste()); [S.pon('poste',cx+s*62-9,y) for s in(-1,1) for y in(330,390,450)]
    S.gente('garzona_trenza',96,146,0); S.gente('mesero_barba',W-106,148,0); S.gente('guardia_banco',cx+62,H-34,0)
    S.muro(30,136,162,168); S.muro(W-182,136,W-32,168)
    # que se puede hacer
    for i,(x,_) in enumerate(LA+LB): S.punto(f'maquina{i+1}',x+30,322,'@tragamonedas','Jugar tragamonedas',26)
    for i,x in enumerate((146,238)): S.punto(f'pichanga{i+1}',x,488,'@pichanga','Jugar Súper Pichanga',30)
    S.punto('junta',cx,234,'@junta_gana','Jugar Junta y Gana',46)
    S.punto('caja',96,190,'Bienvenido al Peso Perdido. Aquí se juega por gusto: fija cuánto vas a gastar antes de empezar y, si se acaba, a otra cosa. La casa gana casi siempre, por eso tiene alfombra.','Hablar en la caja',34)
    S.punto('barra',W-106,190,'Aquí no se vende alcohol a los que juegan. Tengo jugo natural, bebida y papas fritas. Y un consejo gratis: el que persigue lo que perdió, pierde dos veces.','Hablar en la barra',34)
    S.punto('guardia',cx+62,H-30,'Solo mayores de edad. Si vienes a pasar un rato, adelante; si vienes a pagar deudas, mejor sigue de largo.','Hablar con el guardia',26)
    S.guarda(Q+'casino_peso_perdido.png')
if __name__=='__main__': casino()
