# Pueblito de los Artesanos, version grande (pedido del dueño 2026-12-27): 32 x 29 casillas, ocho puestos anchos y llenos de cosas.
from barrio import *
from formas import *
CAL=['fffaf0','f0e6d4','dccdb4','b8a688','8e7c60','5e503c']; GRE=['f0a878','d07c4a','a8562e','7c3a1c','4e200e','2c1008']; CANA=['f6e0a0','d8b868','b08e44','846628','584218','34260e']
COLS=[['ff9a8a','e4483c','ae2424','701418','40080c'],['ffe088','f2ae28','bc7a14','7c4c0c','482a06'],['8ee4dc','30aaa0','147068','0a4844','052a28'],['dcaaf4','9c58c4','622e88','3c185a','200a34'],['b4e48a','62ac40','34702a','1c481c','0e2a10'],['ffb0d0','e4608e','a83460','701c40','400c24']]
GLASS=(['ecffff','98ecf4','3cb4d4','1c749c','0e4664'],['f0ffe0','a8e878','4cac3c','246c28','103e18'],['ffe8f4','ff94b8','dc3c70','8c1c44','4c0c26'],['fffbe0','ffdc6c','eca020','a8640c','643804'],['e8ecff','94a8f8','4a5cd0','28348c','141a50'])
def vasija(f,cx,by,h,perfil,ks,banda=None,vidrio=0,rx=1.0):      # pieza torneada: perfil = [(alto 0..1 desde arriba, medio ancho)]
    ks=P(ks)
    for y in range(h+1):
        t=y/h
        for (a,wa),(b,wb) in zip(perfil,perfil[1:]):
            if a<=t<=b: q=(t-a)/(b-a+1e-6); q=q*q*(3-2*q); w=(wa+(wb-wa)*q)*rx; break
        for x in range(math.ceil(-w),math.floor(w)+1):
            u=x/(w+.3); k=.20+.34*u+.08*t-.26*math.exp(-((u+.45)/.2)**2)+(.18 if u>.82 else 0)+r(.03)
            if vidrio: k=.42-.30*abs(u)**2+(.42 if abs(u)>.80 else 0)-.38*math.exp(-((u+.5)/.13)**2)-.2*math.exp(-((u-.55)/.12)**2)+.10*t
            col=ramp(ks,k)
            if banda and banda[0]<=t<=banda[1]:
                m=(x+99)%8; d=abs(m-4)+abs((y-(banda[0]+banda[1])/2*h)); col=ramp(BLA,.08+.4*(u+1)/2) if d<3 or t<banda[0]+.05 or t>banda[1]-.05 else ramp(NEG,.2+.4*(u+1)/2)
            f.px(round(cx+x),by-h+y,col)
    w=perfil[0][1]*rx; [f.px(round(cx+x),by-h,ks[0]) for x in range(-round(w),round(w)+1)]; [f.px(round(cx+x),by-h+1,ks[-1]) for x in range(-round(w)+1,round(w))]
OLLA=[(0,5),(.12,4.4),(.5,9.4),(.8,8),(1,4.6)]; JARRO=[(0,3.4),(.25,2.6),(.62,7.6),(.85,6.4),(1,4)]; TINAJA=[(0,5.4),(.1,4.6),(.38,10.4),(.75,7.4),(1,4)]; FLORERO=[(0,4.6),(.12,2.4),(.40,2.2),(.72,6.6),(.92,5.6),(1,3.6)]; COPON=[(0,8.6),(.35,7.4),(.55,2),(.8,1.8),(.92,5),(1,5.4)]
# --- cosas: f, centro, base, numero
def ovillo(f,cx,by,n,R0=6): ks=COLS[n%6]; mancha(f,cx,by-R0+1,R0,R0*.9,lambda a:1,ks,a=.24,k=.40); [f.px(round(cx+R0*.8*math.cos(q/7+n)*math.cos(j)),round(by-R0+1+R0*.75*math.sin(q/7+n+j*.6)),ks[0 if j else 3]) for q in range(22) for j in (0,1)]; linea(f,cx+R0-1,by-1,cx+R0+4,by,ks[1])
def doblada(f,cx,by,n,w=15):                                     # manta doblada
    for q in range(3): 
        ks=COLS[(n+q*2)%6]; y=by-q*5
        for x in range(-w,w+1): e=round(1.4*abs(x/w)**5*2); [f.px(cx+x,y-4+j,ramp(ks,.12+.16*j+.12*x/w+(.28 if (x+n)%7==0 else 0)+r(.05))) for j in range(e//2,5-e//2)]
def gorro(f,cx,by,n): ks=COLS[n%6]; [f.px(cx+x,by-y,ramp(ks,.2+.3*x/8+.02*y+(.4 if y%5==2 and (x+y//5)%3 else 0)+(.2 if y<3 else 0)+r(.04))) for y in range(13) for x in range(-8,9) if abs(x)<=8*math.sqrt(max(0,1-(max(0,y-3)/10)**2))]; mancha(f,cx,by-14,3,2.8,lambda a:.85+.2*math.sin(a*6),COLS[(n+1)%6],a=.2)
def olla(f,cx,by,n): p,h=((OLLA,18),(JARRO,21),(TINAJA,20),(FLORERO,22))[n%4]; vasija(f,cx,by,h,p,GRE if n%5!=3 else ['8a7468','5e4a42','3c2e2a','241a18','120c0a'],(.36,.62) if n%2==0 else None); n%4==1 and [f.px(round(cx+7+3*math.sin(q/9*math.pi)),by-16+q,GRE[2]) for q in range(10)]
def cristal(f,cx,by,n): p,h=((FLORERO,24),(COPON,17),(OLLA,17),(JARRO,22))[n%4]; vasija(f,cx,by,h,p,GLASS[n%5],None,1)
def gema(f,cx,by,n):                                             # piedra partida con su interior de cristales
    ks=GLASS[(n*2)%5]; rr=7+n%3; mancha(f,cx,by-rr+2,rr,rr*.85,lambda a:.88+.12*math.sin(a*3+n)+.06*math.sin(a*7),['b8b0a8','8a827a','625a54','403a36'],a=.3,k=.4); mancha(f,cx+1,by-rr+2,rr*.72,rr*.60,lambda a:.88+.12*math.sin(a*3+n),ks,a=.35,k=.3)
    for q in range(9): a=q*.7; f.px(round(cx+1+rr*.45*math.cos(a)),round(by-rr+2+rr*.36*math.sin(a)),ks[q%2]); 
    f.px(cx-1,by-rr,'ffffff'); f.px(cx,by-rr-1,'ffffff')
def collar(f,cx,by,n):                                           # collar sobre cuello de terciopelo
    ks=GLASS[(n*3+1)%5]; vasija(f,cx,by,23,[(0,2.6),(.22,2.8),(.45,8.4),(1,9.6)],['7a5c88','4e3660','32203e','1c1024'])
    for q in range(15): a=q/14*math.pi; mancha(f,round(cx+6.4*math.cos(a)),round(by-14+8*math.sin(a)),1.5,1.5,lambda a:1,ks,a=.2,k=.5)
    mancha(f,cx,by-4,2.4,3,lambda a:1,GLASS[n%5],a=.15,k=.5)
def aros(f,cx,by,n): [f.px(cx+x,by-y,ramp(NEG,.15+.02*y+.1*x/8)) for x in range(-8,9) for y in range(0,16-abs(x)//4)]; [mancha(f,cx+a,by-b,1.6,2.2,lambda q:1,GLASS[(n+a+b)%5],a=.1,k=.5) for a in (-5,0,5) for b in (4,10)]; [f.px(cx+a,by-b-3,ORO[1]) for a in (-5,0,5) for b in (4,10)]
def cartera(f,cx,by,n):
    ks=(NOG,GRE,['f0c890','d0a060','a07438','704c20','462c10'],['9a5248','722e2a','4c1a1a','2c0c0e'])[n%4]; w=9+n%2
    for q in range(40): a=math.pi+q/39*math.pi; f.px(round(cx+(w-3)*math.cos(a)),round(by-13+9*math.sin(a)),ks[3])
    for y in range(15):
        ww=w-1.6*(1-y/14)**2-(1.6 if y>12 else 0)
        for x in range(-round(ww),round(ww)+1): tapa=y<8+2.4*math.cos(x/ww*1.5); f.px(cx+x,by-14+y,ramp(ks,.16+.24*x/w+.02*y+(.0 if tapa else .16)+(.34 if abs(y-8-2.4*math.cos(x/ww*1.5))<.7 else 0)+(.18 if abs(abs(x)-ww+2)<.6 and y%2 else 0)+r(.04)))
    f.R(cx-1,by-5,cx,by-3,ORO[1])
def sombrero(f,cx,by,n):
    ks=(CANA,NOG,['4a423c','342c28','221c1a','120e0c'])[n%3]; mancha(f,cx,by-3,14,4,lambda a:1+.05*math.sin(a*2),ks,a=.3,k=.3); [f.px(cx+x,by-4-y,ramp(ks,.18+.3*x/8+.02*(9-y)+(.12 if (x+y)%3==0 and n%3==0 else 0)+r(.03))) for y in range(10) for x in range(-8,9) if abs(x)<=7.6-(y>7)*1.5-.15*y and not(y>8 and abs(x)<3)]; f.R(cx-7,by-6,cx+7,by-5,ROJ[2] if n%2 else NEG[2])
def mate(f,cx,by,n): vasija(f,cx,by,16,[(0,4),(.15,3.4),(.6,7.4),(.9,6),(1,3)],(PINO,GRE,NOG)[n%3],(.42,.66) if n%3==0 else None); linea(f,cx+1,by-14,cx+6,by-23,MET[1]); f.px(cx+6,by-24,MET[0])
def cuenco(f,cx,by,n): vasija(f,cx,by,10,[(0,10),(.4,9),(.8,6),(1,4)],PINO if n%2 else NOG); [linea(f,cx-5+q*5,by-9,cx-8+q*7,by-20-q%2*3,(PINO,NOG)[q%2][1],2) for q in range(3)]; [mancha(f,cx-8+q*7,by-21-q%2*3,2.4,3.4,lambda a:1,(PINO,NOG)[q%2],a=.2,k=.4) for q in range(3)]
def tallado(f,cx,by,n):                                          # llamita de madera tallada
    ks=(PINO,NOG)[n%2]; mancha(f,cx,by-9,8,4.6,lambda a:.95+.08*math.sin(a*3),ks,a=.28,k=.4); [linea(f,cx+a,by-7,cx+a,by,ks[2+(a>0)],2) for a in (-6,-3,3,6)]
    [mancha(f,cx+7+q*.35,by-11-q,2.4,2,lambda a:1,ks,a=.25,k=.4) for q in range(10)]; mancha(f,cx+12,by-21,3.6,2.3,lambda a:1,ks,a=.2,k=.4); linea(f,cx+9,by-23,cx+9,by-26,ks[1]); linea(f,cx+11,by-23,cx+11,by-25,ks[2]); f.px(cx+12,by-22,NEG[3]); [f.px(cx-4+q,by-13+q%2,COLS[q%5][1]) for q in range(9)]
def saco(f,cx,by,n):                                             # saco arremangado lleno
    fr=(['ffcc88','ec9034','b45c14','74340a'],['c88058','8c4c30','5c2a1a','34140c'],['f0d898','c8a04c','90682c','5c3c14'],['e47070','ac3434','701c20','400c10'],['a87898','6c4060','44243c','241020'])[n%5]
    vasija(f,cx,by,19,[(0,10.4),(.2,11.4),(.7,11),(1,8.6)],['f4e4c0','d8c090','b09464','806840','50401f']); mancha(f,cx,by-20,10,5.4,lambda a:1+.05*math.sin(a*5),fr,a=.3,k=.35)
    for q in range(24): a=q*2.4; d=(q/24)**.5; mancha(f,cx+8*d*math.cos(a),by-21+3.8*d*math.sin(a),1.9,1.5,lambda z:1,fr,a=.05+.02*(q%7),k=.5)
    [f.px(cx+x,by-9+round(1.5*math.sin(x)),'806840') for x in range(-8,9,2)]
def frasco2(f,cx,by,n):
    fr=(ORO,NOG,['e47070','ac3434','701c20','400c10'],VER,CANA)[n%5]; vasija(f,cx,by,17,[(0,5),(.2,6.4),(.9,6.4),(1,5)],['eefcff','c8e4ec','98bcc8','6890a0']); [mancha(f,cx+random.randint(-4,4),by-random.randint(2,11),1.7,1.5,lambda a:1,fr,a=.1+.4*random.random(),k=.4) for _ in range(20)]; mancha(f,cx,by-17,6.4,2.8,lambda a:1,COLS[n%6],a=.15,k=.4); f.R(cx-4,by-14,cx-4,by-4,'ffffff')
def canasto(f,cx,by,n):
    for y in range(11): w=8+2.6*(1-y/10); [f.px(cx+x,by-10+y,ramp(CANA,.22+.2*x/w+(.34 if ((x+20)//3+y//2)%2 else 0)+(.2 if y==0 else 0)+r(.04))) for x in range(-round(w),round(w)+1)]
    for q in range(13): mancha(f,cx-8+q%7*2.7,by-11-q//7*2.6,2.2,2,lambda a:1,(NOG,ORO,GRE)[(n+q%3)%3],a=.2,k=.5)
# --- colgantes: f, x centro, y de arriba, numero, largo
def manta_c(f,cx,y0,n,L):
    w=15
    for y in range(L):
        for x in range(-w,w+1):
            fo=1.6*math.sin(x*.42+n); Y=y0+y+round(fo*.5); b=(y+n*5)%24; ks=COLS[(n+(0 if b<9 else 1 if b<12 else 3 if b<21 else 1))%6]; z=abs((x+45)%12-6)+abs((b if b<9 else b-12)%9-4.5)
            f.px(cx+x,Y,ramp(['fff8e8','ecdcc0','c8b090'] if z<3.2 else ks,.26+.20*math.sin(x*.42+n+1.2)+.10*y/L+(.10 if (x+y)%2 else 0)+r(.03)))
    for x in range(-w,w+1,2): [f.px(cx+x,y0+L+j,COLS[n%6][1+j//3]) for j in range(5+x%3)]
def macrame(f,cx,y0,n,L):                                        # tejido de nudos con flecos en punta
    HI=(['fffaf0','ecdfc8','c4b090','907c5c'],COLS[(n+2)%6],COLS[(n+4)%6])[n%3]; linea(f,cx-15,y0,cx+15,y0+1,NOG[1],2)
    for x in range(-13,14):
        lim=L-abs(x)*1.4+4*math.cos(x*.5)
        for y in range(2,int(lim)):
            a,b=(x+y)%8,(x-y)%8; red=y<L*.55
            if (a<2 or b<2) if red else (x+13)%3!=2: f.px(cx+x,y0+y,ramp(HI,.15+.2*((a<2)+(b<2 and a>1))+.2*y/L+(.2*math.sin(y*.9+x) if not red else 0)+r(.05)))
            if red and a<2 and b<2: f.px(cx+x,y0+y,HI[0])
def atrapa(f,cx,y0,n,L):
    ks=COLS[(n*2)%6]; cy=y0+15
    linea(f,cx,y0,cx,y0+4,NOG[2])
    for q in range(120): a=q/60*math.pi; [f.px(round(cx+d*math.cos(a)),round(cy+d*math.sin(a)),ks[1 if a>2.4 and a<5.4 else 2]) for d in (11,12)]
    for q in range(8): a=q*math.pi/4; linea(f,round(cx+11*math.cos(a)),round(cy+11*math.sin(a)),round(cx+5*math.cos(a+.5)),round(cy+5*math.sin(a+.5)),CAL[1]); linea(f,round(cx+5*math.cos(a+.5)),round(cy+5*math.sin(a+.5)),round(cx+5*math.cos(a+1.28)),round(cy+5*math.sin(a+1.28)),CAL[2])
    mancha(f,cx,cy,2,2,lambda a:1,GLASS[n%5],a=.1)
    for x,l in ((-8,16),(0,24),(8,17)): linea(f,cx+x,cy+(8 if x else 12),cx+x,cy+l,CAL[3]); mancha(f,cx+x,cy+l,1.8,1.8,lambda a:1,GLASS[(n+x)%5],a=.1); [f.px(cx+x+e,cy+l+2+j,ramp([ks[0],ks[1],ks[2]],.2*abs(e)+.05*j)) for j in range(9) for e in range(-2,3) if abs(e)<=2.4*math.sin((j+1)/10*math.pi)]
def gotas(f,cx,y0,n,L):                                          # hilera de vidrios colgando
    linea(f,cx,y0,cx,y0+L,CAL[3])
    for q in range(L//11): mancha(f,cx,y0+7+q*11,4 if q%2 else 3,4.6,lambda a:1-.22*(math.sin(a)<-.7),GLASS[(n+q)%5],a=.10,k=.5); f.px(cx-1,y0+5+q*11,'ffffff')
def semillas(f,cx,y0,n,L):                                       # calabaza con semillas y ceramicas
    vasija(f,cx,y0+22,22,[(0,2),(.3,3.4),(.45,2.8),(.95,11),(1,10.4)],PINO,(.72,.86))
    for q in range(5):
        X=cx-8+q*4; l=L-22-abs(q-2)*7+(q%2)*4; linea(f,X,y0+23,X,y0+22+l,NOG[3]); [mancha(f,X,y0+27+j*7,2.2+(j+q)%2*.8,2.6,lambda a:.95+.1*math.sin(a*3),(GRE,COLS[2],PINO,GRE)[(j+q)%4],a=.15,k=.5) for j in range(max(1,int(l//7)))]
def cinturon(f,cx,y0,n,L): 
    for q in range(3): ks=(NOG,GRE,COLS[(n+1)%6])[q]; X=cx-9+q*8; [f.px(X+e+round(1.2*math.sin(y/12+q)),y0+y,ramp(ks,.2+.18*e+(.4 if y%6==3 and e==1 else 0)+r(.04))) for y in range(L-q*7) for e in range(4)]; f.R(X-1,y0,X+4,y0+4,ORO[1]); f.R(X+1,y0+1,X+2,y0+3,ORO[4])
def cart_c(f,cx,y0,n,L): linea(f,cx-5,y0+18,cx,y0,NOG[3]); linea(f,cx+5,y0+18,cx,y0,NOG[3]); cartera(f,cx,y0+34,n)
def cuchara(f,cx,y0,n,L): [ (linea(f,cx-10+q*7,y0,cx-10+q*7,y0+20+q%2*6,(PINO,NOG)[q%2][1],2),mancha(f,cx-10+q*7+.5,y0+25+q%2*6,3.2,5,lambda a:1,(PINO,NOG)[q%2],a=.2,k=.45)) for q in range(4)]
def ristra(f,cx,y0,n,L):                                         # frutas y ajies secos en hilo
    ks=(ROJ,ORO,GRE)[n%3]
    for q in range(L//5): s=1 if q%2 else -1; mancha(f,cx+s*3,y0+4+q*5,4.4,2.6,lambda a:1-.2*math.cos(a)*s,ks,a=.2,k=.5); f.px(cx,y0+2+q*5,VER[2])
OF=dict(telar=('TELAR',0,manta_c,(doblada,ovillo,gorro),(ovillo,doblada),6),greda=('GREDA',1,semillas,(olla,),(olla,),4),vidrio=('VIDRIO',2,gotas,(cristal,),(cristal,),7),piedras=('PIEDRAS',3,atrapa,(gema,collar,aros),(gema,collar),5),
 cuero=('CUERO',1,cart_c,(cartera,sombrero),(sombrero,cartera),6),madera=('MADERA',4,cuchara,(mate,tallado,cuenco),(tallado,mate,cuenco),5),frutos=('FRUTOS SECOS',0,ristra,(frasco2,),(canasto,frasco2),7),macrame=('MACRAME',5,macrame,(ovillo,gorro),(doblada,ovillo),5))
PW=228
def fondo_p(k,seed):                                             # fondo del puesto: techo de totora, cenefa de tela, repisas y colgantes
    rot,c0,col,arr,_,nc=OF[k]; ks=COLS[c0]; k2=COLS[(c0+1)%6]; f=Fa(PW,196,seed); by=190
    vetas(f,14,50,PW-15,by-1,['8a5c38','6a4226','4a2c18','30190c','1c0e06'],13,.20); [f.mul(x,y,.62+.0022*(y-50)) for x in range(14,PW-14) for y in range(50,by)]
    pal=(['f07a5a','c84a34','8e2a22','561414'],['7ab0ea','3c74bc','234c88','122c54'],['ffd870','e0a428','a47014','684208'])
    for i,X in enumerate((8,PW-17)):                             # postes torcidos pintados
        for y in range(36,by): q=X+1.6*math.sin(y/23+i*2); [f.px(round(q+e),y,ramp(pal[(seed+i)%3],.08+.10*e+(.18 if y%29==0 else 0)+r(.04))) for e in range(9)]
    for j,(Y) in enumerate((100,140)):                           # dos repisas de tabla rustica
        for x in range(18,PW-18): e=round(1.1*math.sin(x/9.+j)); [f.px(x,Y+q,ramp(PINO,(.04,.16,.22,.40,.80)[max(0,min(4,q-(e if q>2 else 0)))]+r(.04))) for q in range(5)]; [f.mul(x,Y+5+q,.62+.09*q) for q in range(4)]
        n=9 if k in('greda','vidrio','frutos') else 8; [arr[(i+j)%len(arr)](f,round(32+i*(PW-64)/(n-1)),Y,i+j*3+seed) for i in range(n)]
    [f.mul(x,y,.80) for x in range(14,PW-14) for y in range(52,64)]
    for i in range(nc):                                          # colgantes a los lados y arriba
        X=round(30+i*(PW-60)/(nc-1)); m=abs(i-(nc-1)/2)/((nc-1)/2)
        if k in('telar','macrame','greda','piedras'): (i in(0,nc-1) or k in('vidrio',)) and col(f,X,56,i+seed,round(58+34*m) if k!='telar' else 74)
        else: col(f,X,56,i+seed,round(20+46*m*m) if k in('vidrio','frutos') else 34+round(26*m)) if (m>.55 or k in('vidrio','frutos')) else None
    for x in range(PW):                                          # techo de totora desflecado
        top=6+round(4*math.sin(x/PW*math.pi*1.0)*-1+4)+round(1.3*math.sin(x*1.7)+r(.8)); fl=38+round(2.5*math.sin(x*.9)+1.5*math.sin(x*2.3))
        for y in range(max(0,top),fl): f.px(x,y,ramp(CANA,.14+.34*(y-top)/32+.20*math.sin(x*2.1+y*.10)*.6+(.30 if y in(top+13,top+14) else 0)+(.18 if (x*7+y//6*3)%11==0 else 0)+r(.06)))
        [f.mul(x,fl+j,.6+.07*j) for j in range(6) if fl+j<by]
    for x in range(6,PW-6):                                      # cenefa de tela con ondas y bordado
        u=(x-6)%27; caida=round(5.5*math.sin(u/27*math.pi)**.7); g=(x-6)//27
        for y in range(38,52+caida): kk=ks if g%2==0 else k2; e=52+caida-y; f.px(x,y,ramp(kk,.20+.10*math.sin(u/27*math.pi*2+.6)+.012*(y-38)+r(.03)) if e>3 else ('fff4dc' if e==3 else kk[2]))
        if u in(12,13,14): f.px(x,43+abs(u-13),'fff4dc'); f.px(x,47-abs(u-13),'fff4dc')
    n=f.ancho(rot)+18; X0=PW//2-n                                # letrero tallado en tronco
    for x in range(X0,X0+2*n+1):
        t=(x-X0)/(2*n); a=16+round(1.6*math.sin(x/11.)+3*abs(2*t-1)**7); b=40-round(1.4*math.sin(x/8.+1)+3*abs(2*t-1)**7); [f.px(x,y,ramp(NOG,.20+.012*(y-a)+.07*math.sin(y*1.4+math.sin(x/13.)*2)+(-.18 if y==a else .4 if y>=b-1 else 0)+r(.03))) for y in range(a,b+1)]; [f.mul(x,b+1+j,.65+.1*j) for j in range(3)]
    grande(f,rot,PW//2-f.ancho(rot),24,['fffbe8','ffe49a','f0b848'],NOG[5]); [mancha(f,PW//2+s*(n-7),28,3.6,4,lambda a:.75+.25*abs(math.cos(a*2.5)),ks,a=.1,k=.4) for s in (-1,1)]
    return f,by,(8,PW-9,10)
def meson_p(k,seed):                                             # meson de tronco con manta colgada y mercaderia; canastos al pie
    rot,c0,_,arr,ab,_=OF[k]; ks=COLS[c0]; f=Fa(PW,88,seed+50); by=82; suelo(f,6,PW-7,by-1,6,130)
    for y in range(40,by):
        for x in range(12,PW-12): b=(x-12)%17; f.px(x,y,ramp(NOG,.26+.20*math.sin(b/17*math.pi*2-1)+.06*math.sin(y/5+x//17)+(.34 if b==0 else 0)+(y-40)*.004+r(.04)))
    for x in range(44,PW-44):                                    # manta diaguita al frente
        fin=66+round(3*math.sin((x-44)/9.)+1.5*math.sin(x/4.))
        for y in range(40,fin):
            j=(y-40); m=(x-44)%20; paso=abs(m-10)//2+abs(j-13)//2; k3=ks if j<5 or j>21 else (['fffaf0','e8dcc4','c4b08e'] if paso<4 else ['5a4038','38241e','1e120e'] if paso<6 else ks); f.px(x,y,ramp(k3,.24+.18*math.sin((x-44)/9.+1)+.008*j+(.08 if (x+y)%2 else 0)+r(.03)))
        [f.px(x,fin+q,ks[1+q//2]) for q in range(4) if x%2]
    for x in range(4,PW-4):                                      # cubierta de tabla gruesa con canto natural
        e=round(1.4*math.sin(x/17.)+.8*math.sin(x/5.)); 
        for y in range(26,41+e): f.px(x,y,ramp(PINO,.14+.012*(y-26)+.07*math.sin(y*1.1+2*math.sin(x/24.))+(-.10 if y==26 else .42 if y>37+e else 0)+r(.03)))
        [f.mul(x,41+e+q,.62+.12*q) for q in range(3)]
    n=9
    for i in range(n): 
        if i==n//2: continue                                     # se deja un claro para ver a quien atiende
        ab[i%len(ab)](f,round(20+i*(PW-40)/(n-1)),33+(i%2)*2,i*2+seed)
    for X,q in ((22,0),(PW-24,1)): (saco if k in('frutos','madera') else canasto if k!='greda' else olla)(f,X,by-1,seed+q)
    return f,by,(4,PW-5,34)
def pueblito():
    W,H,YM=1024,944,150; cx=W//2; S=Salon('pueblito_artesanos','Pueblito de los Artesanos',W,H); f=Fa(W,H,171)
    for y in range(YM,H-14):                                     # baldosa con ruedas dibujadas, como la del pasillo
        for x in range(8,W-8):
            i,j=(x-8)%72-36,(y-YM)%72-36; d=math.hypot(i,j); a=math.atan2(j,i); q=(x-8)%36; w=(y-YM)%36
            anillo=(abs(d-33)<1.2)*.22+(abs(d-24)<.9)*.16+(abs(d-12)<.9)*.14+(.12 if 26<d<31 and math.sin(a*20)>.2 else 0)+(.11 if 14<d<22 and math.sin(a*12+d*.4)>.35 else 0)+(.14 if d<9 and math.sin(a*6)>.3 else 0)
            f.px(x,y,ramp(['f4e8d4','dac8ac','b8a284','8e785c','62503a'],.20+anillo+.06*math.sin(x/47+y/61)+(.26 if q==0 or w==0 else 0)+r(.035)))
    TIN=[['e88a74','c45a48','8c3628'],['8cc49a','52926a','2e6044'],['f4d078','d8a038','9c6c1c'],['88b4dc','4c7eb4','2a5080'],['cc98b8','a06088','6c385c']]
    def losas(x0,x1,y0,y1):                                      # camino de losas de colores, puestas al sesgo
        for y in range(y0,y1):
            for x in range(x0,x1):
                X=x+(y-y0)*.32; u,v=int(X//46),(y-y0)//22; X+=v%2*19; u=int(X//46); a,b=X%46,(y-y0)%22; ks=TIN[(u*3+v*7+u*v)%5]; borde=a<2.2 or b<2; f.px(x,y,ramp(PIED,.62+r(.10)) if borde else ramp(ks,.32+.10*math.sin(a/7+v)+.05*math.sin(b/3+u)-(.22 if a<4 or b<4 else 0)+(.2 if a>43.6 or b>20 else 0)+r(.06)))
    losas(cx-66,cx+66,352,H-14); losas(270,W-270,470,560)
    f.G(8,0,W-9,YM-6,CAL,.14,.22,.20,.03)
    for x in range(8,W-8):                                       # zocalo de laja irregular
        for y in range(YM-34,YM): d=sorted((math.hypot((x-a)*.8,y-b),n) for n,(a,b) in enumerate(((x//19+q)*19+((x//19+q)*7+z*11)%15,YM-34+z*12+((x//19+q)*5+z*3)%9) for q in (-1,0,1) for z in range(3)))[:2]; k=((d[0][1]//3+x//19-1)*37+d[0][1]%3*17)%7*.05; f.px(x,y,ramp(PIED,.78) if d[1][0]-d[0][0]<1.5 else ramp(['f4dcb0','d8b480','b08c58','7c6038'],.14+k+.02*d[0][0]+r(.05)))
        f.px(x,YM-35,CAL[4])
    # mural del centro: cerros, sol con rayos y luna
    x0,x1,y0,y1=cx-168,cx+168,18,108
    caja(f,x0-7,y0-7,x1+7,y1+7,NOG,.25,.25,.3); [f.mul(x,y1+8+j,.65+.08*j) for x in range(x0-6,x1+9) for j in range(4)]
    for y in range(y0,y1+1):
        for x in range(x0,x1+1):
            f.px(x,y,ramp(['3c88c8','2460a4','184080','102a5c'],.80-.6*(y-y0)/90+.06*math.sin(x/9+y/5)+r(.04)))
    sx,sy=x1-52,48
    for q in range(14): a=q*math.pi/7; [mancha(f,sx+d*math.cos(a+.12*math.sin(d/3)),sy+d*math.sin(a+.12*math.sin(d/3)),3.4*(1-(d-19)/15)+.6,3.4*(1-(d-19)/15)+.6,lambda z:1,COLS[0 if q%2 else 1],a=.2,k=.3) for d in range(19,34 if q%2 else 30)]
    mancha(f,sx,sy,17,17,lambda a:1,COLS[1],a=.15,k=.4); mancha(f,sx,sy,11,11,lambda a:1,COLS[0],a=.2,k=.4); mancha(f,sx,sy,6,6,lambda a:.8+.2*math.cos(a*6),COLS[1],a=.05,k=.4)
    for y in range(26,64): [f.px(x,y,ramp(['d8fff8','8ae4dc','3cb0b0'],.1+.02*(y-26)+r(.04))) for x in range(x0+16,x0+58) if math.hypot(x-x0-37,y-45)<18 and math.hypot(x-x0-45,y-41)>15]
    for q in range(40): X,Y=random.randint(x0+4,x1-4),random.randint(y0+3,y0+44); math.hypot(X-sx,Y-sy)>36 and math.hypot(X-x0-37,Y-45)>20 and f.px(X,Y,'fff6c8')
    for n,(mx,mh,mw,ks) in enumerate(((x0+50,40,74,COLS[3]),(x0+250,44,86,COLS[2]),(x0+150,34,80,COLS[5]),(x0+20,24,60,COLS[1]),(x0+205,26,70,COLS[0]),(x0+310,24,58,COLS[1]),(x0+110,16,90,COLS[4]))):
        for x in range(max(x0,mx-mw),min(x1,mx+mw)+1):
            t=abs(x-mx)/mw; yt=y1-round(mh*(1-t**1.25)+2.2*math.sin(x/6.+n)); [f.px(x,y,ramp(ks,.22+.25*(x>mx+2*math.sin(y/4.))+.006*(y-yt)+(.24 if (y-yt)%9==3+round(1.5*math.sin(x/7.)) else 0)-(.2 if y-yt<2 else 0)+r(.04))) for y in range(max(y0,yt),y1+1)]
    for X,h in ((x0+92,20),(x0+104,14),(x0+232,18)): [mancha(f,X,y1-3-q,2.6,2,lambda a:1,VER,a=.3,k=.4) for q in range(h)]; [mancha(f,X+s*(5-(q>3)*0),y1-h//2-q,1.7,1.7,lambda a:1,VER,a=.3,k=.4) for s in (-1,1) for q in range(6)]; [f.px(X+s*q,y1-h//2,VER[2]) for s in (-1,1) for q in range(5)]
    for t,y,g in (('BIENVENIDOS',34,1),('PUEBLITO DE LOS ARTESANOS',58,0)):
        if g: grande(f,t,cx-f.ancho(t)-12,y-6,['ffffff','fff4d0','ffdc80'],'0a1a3c')
        else: f.txt(t,cx-f.ancho(t)//2-12,y,'ffe9a8','0a1a3c')
    for x in range(8,W-8,64):                                    # vigas redondas
        if x0-20<x<x1+14: continue
        for y in range(0,YM-35): [f.px(x+i,y,ramp(NOG,.10+.10*i+.05*math.sin(y/7.+i)+r(.03))) for i in range(8)]; [f.mul(x+8+j,y,.75+.06*j) for j in range(4)]
    oscuro(f,8,W-9,0,16,.6); oscuro(f,8,W-9,YM,9,.55)
    C6=[k[1] for k in COLS]
    def banderines(xa,xb,y,ca,n0=0):                             # guirnalda de banderines de tela
        for x in range(xa,xb): f.px(x,y+round(ca*math.sin((x-xa)/(xb-xa)*math.pi)),CAL[4])
        for n,X in enumerate(range(xa+6,xb-12,19)):
            for i in range(13): t=(X+i-xa)/(xb-xa); Y=y+round(ca*math.sin(t*math.pi)); L=round(15*(1-abs(i-6)/6.6)); [f.px(X+i+(j>8 and n%2),Y+j,ramp(COLS[(n+n0)%6],.22+.10*math.sin(i*.6+j*.2)+.015*j+r(.03))) for j in range(L)]
    banderines(12,cx-176,14,16); banderines(cx+176,W-12,14,16,3)
    for a,b,k in ((cx-180,470,1.10),(cx+190,640,1.10),(cx,820,1.09),(220,700,1.07),(820,840,1.07)): charco(f,a-120,a+120,b-60,b+60,k)
    for q in range(46):                                          # sombra movediza del parron sobre el piso
        X,Y=random.choice((random.randint(14,250),random.randint(W-250,W-14),random.randint(300,W-300))),random.randint(YM+190,H-50); R0=random.randint(7,17); [f.mul(X+a,Y+b,.93) for a in range(-R0,R0+1) for b in range(-R0//2,R0//2+1) if 8<X+a<W-8 and (a/R0)**2+(b/(R0/2))**2<.8+.25*math.sin(math.atan2(b*2,a)*5)]
    bordes(f,CAL,0,16,NEG[2]); portal(f,cx,NEG,46); felpudo(f,cx,'HECHO A MANO',['a83a2a','7c2418','4c120c']); S.fondo(f)
    def parra2(seed,w=210):
        g=Fa(w,86,seed); [[g.px(x,y+j+round(1.2*math.sin(x/17.+y)),ramp(NOG,.1+.18*j+r(.04))) for j in range(4)] for x in range(w) for y in (4,24)]
        for _ in range(w*2):
            x=random.uniform(8,w-9); y=max(5,min(54,random.gauss(22,13)+7*math.sin(x/19.+seed))); k=random.uniform(.05,.55)+.004*y; R0=random.uniform(4.4,7.4); a0=random.random()*6; mancha(g,x,y,R0,R0*.85,lambda a:.72+.28*abs(math.cos((a+a0)*2.5)),VER,a=k,k=.25)
        for _ in range(w//24):
            x,y=random.randint(16,w-17),random.randint(34,54)
            for q in range(17): fila=int((math.sqrt(8*q+1)-1)/2); pos=q-fila*(fila+1)//2; mancha(g,x+(pos-fila/2)*4.4+r(.8),y+(5-fila)*4,2.7,2.7,lambda a:1,['f0b8f0','a854b8','682880','3a1450'],a=.15,k=.5)
        return g,82,None
    def banco_arbol():                                           # arbol viejo con banca redonda de mosaico
        g=Fa(210,214,71); bx,by=105,204; suelo(g,24,186,by-10,20,120)
        for (rx,ry,dy,ks) in ((74,24,0,PIED),(74,24,-13,COLS[2])):
            for y in range(-ry,ry+1):
                for x in range(-rx,rx+1):
                    d=(x/rx)**2+(y/ry)**2
                    if d<=1: 
                        X,Y=bx+x,by-20+dy+y; a=math.atan2(y/ry,x/rx)
                        if dy==0: g.px(X,Y,ramp(PIED,.35+.3*x/rx+(.25 if int((a+4)*7)%2==0 and y>0 else 0)+r(.06)))
                        elif d>.50: ks2=COLS[int((a+math.pi)*4.6)%6]; e=((a+math.pi)*4.6)%1; g.px(X,Y,ramp(PIED,.5) if e<.07 or d<.55 or d>.95 else ramp(ks2,.10+.25*d+.25*((X*3+Y*5)%7<2)+r(.05)))
                        else: g.px(X,Y,ramp(['8a5c38','5e3a20','3c2210'],.3+r(.3)))
            if dy==0: [g.px(bx+x,by-20-13+round(ry*math.sqrt(max(0,1-(x/rx)**2)))+j,ramp(PIED,.22+.3*x/rx+.03*j+(.26 if (x+80)%13==0 else 0)+r(.05))) for x in range(-rx,rx+1) for j in range(13)]
        for q,ks in ((-30,'rosa'),(28,'oro'),(-18,'rojo'),(16,'lila')): [mancha(g,bx+q+random.randint(-7,7),by-36+random.randint(-3,5),3,2.6,lambda a:.8+.2*math.sin(a*5),P(ks) if i%2 else VER,a=.15,k=.5) for i in range(8)]
        for j in range(100):
            t=j/100; w=11*(1-t)**.7+5; X=bx+9*math.sin(t*3.2)-3; [g.px(round(X+e),by-36-j,ramp(NOG,.34+.34*e/w+.12*math.sin(e*1.1+j*.16+2*math.sin(j*.09))+r(.05))) for e in range(-round(w),round(w)+1)]
        for s,h in ((-1,60),(1,72),(-1,82)): [[g.px(round(bx+s*q*1.05+e),round(by-36-h-q*.7+4*math.sin(q/7)),ramp(NOG,.3+.1*e+r(.05))) for e in range(max(2,round(6-q*.1)))] for q in range(44)]
        M=[(random.gauss(0,42),random.gauss(0,21)) for _ in range(150)]
        for a,b in sorted(M,key=lambda q:q[1]):
            a=max(-82,min(82,a)); b=max(-46,min(46,b)); R0=random.uniform(9,16); k=.40+.0028*(a+b*2.4)+random.uniform(-.09,.09); a0=random.random()*6; mancha(g,bx+a,62+b,R0,R0*.72,lambda z:.80+.13*math.sin(z*7+a0)+.08*math.sin(z*11),VER,a=k,k=.30)
            for _ in range(7): X,Y=round(bx+a+random.uniform(-R0,R0)*.7),round(62+b+random.uniform(-R0,R0)*.5); linea(g,X,Y,X+2,Y+1,ramp(VER,k-.2 if random.random()<.6 else k+.3))
            if random.random()<.42: X,Y=bx+a+random.uniform(-6,6),62+b+random.uniform(-4,4); [mancha(g,X+i*3-3,Y+abs(i-1)*2+2,1.9,2,lambda z:1,['ffd0d8','f07088','b83050','701830'],a=.15,k=.5) for i in range(3)]
        return g,by,(32,178,34)
    def banca():                                                 # banca de tronco con cojines tejidos
        g=Fa(108,54,8); by=48; suelo(g,6,102,by-1,5,120)
        for X in (18,86): mancha(g,X,by-7,7,8,lambda a:1,NOG,a=.35,k=.35)
        for x in range(5,103): [g.px(x,24+q+round(1.3*math.sin(x/13.)),ramp(PINO,.08+.05*q+.06*math.sin(x/8.+q)+(.3 if q>9 else 0)+r(.04))) for q in range(13)]
        for X,c0 in ((30,0),(54,2),(78,1)): cojin(g,X,18,11,9,COLS[c0],1)
        return g,by,(6,102,16)
    def muestra():                                               # caballete con telar a medio tejer
        g=Fa(84,96,9); by=90; suelo(g,10,74,by-1,5,115); [linea(g,a,8,b,by-1,PINO[1],4) for a,b in ((14,8),(64,72))]; [linea(g,8,y,74,y+1,PINO[2],4) for y in (10,66)]
        for x in range(19,65,2): linea(g,x,13,x,66,CAL[1])
        for y in range(36,66):
            for x in range(18,66): b=(y-36)//6; ks=COLS[(b*2)%6]; z=(x+y%6*(1 if b%2 else -1))%12; g.px(x,y,ramp(['fffaf0','e4d4b8'] if z<3 else ks,.2+.2*((x+y)%2)+.1*(x-18)/48+r(.04)))
        linea(g,14,34,70,31,NOG[1],2); ovillo(g,22,by-1,0,7); ovillo(g,36,by+1,1,6); return g,by,(8,74,14)
    def mesita():
        g,by,q=mesa(62,32,K(GRE),COLS[2]+COLS[2][-1:],servida(1),3); return g,by,q
    for n,k in enumerate(OF): S.pieza(k+'_fondo',fondo_p(k,3+n*7)); S.pieza(k+'_meson',meson_p(k,3+n*7))
    L=[('telar',22,330),('greda',264,330),('vidrio',532,330),('piedras',774,330),('cuero',22,584),('madera',774,584),('frutos',22,838),('macrame',774,838)]
    for k,x,y in L: S.pon(k+'_fondo',x,y-46); S.pon(k+'_meson',x,y)
    S.pieza('arbol',banco_arbol()); S.pieza('banca',banca()); S.pieza('muestra',muestra()); S.pieza('mesita',mesita()); [S.pieza('silla_'+c0,silla_tapiz(COLS[i*4],c0)) for i,c0 in enumerate(('este','oeste'))]
    S.pieza('maceta',maceta(GRE,['ffb0c8','f05a88','a8204c'],1.15,6)); S.pieza('verde',maceta(COLS[3],None,1.3,9)); S.pieza('cactus',cactus()); [S.pieza(f'parra{i}',parra2(5+i)) for i in (0,1)]
    f2=Fa(40,124,4); f2.R(20,0,20,16,NOG[3]); semillas(f2,20,14,3,104); S.pieza('movil',(f2,122,None))
    S.pon('arbol',cx-105,604); S.pon('banca',284,690); S.pon('banca',632,690); S.pon('muestra',286,480); S.pon('mesita',654,470); S.pon('silla_este',626,470); S.pon('silla_oeste',716,470)
    S.pon('mesita',300,850); S.pon('silla_este',272,850); S.pon('silla_oeste',362,850); S.pon('muestra',650,850)
    for x,y in ((492,250),(256,592),(736,592),(420,900),(568,900)): S.pon('maceta',x-2,y)
    for x,y in ((256,860),(734,850),(400,720),(588,720)): S.pon('verde',x,y)
    S.pon('cactus',410,470); S.pon('cactus',572,470)
    for x,i in ((4,0),(122,1),(692,0),(810,1)): S.pon(f'parra{i}',x,YM-68+(i*6))
    for x in (250,732): S.pon('movil',x,YM-6)
    for n,(k,x,y) in enumerate(L):                               # quien atiende, entre el fondo y el meson
        q=dict(telar='tejedora',greda='artesana',vidrio='vidriero',piedras='orfebre',cuero='talabartero',madera='tallador',frutos='frutera',macrame='macrame')[k]
        if q=='artesana' or os.path.exists(f'Reports/Dispatch/arte/personal/listo/{q}.png'): S.gente(q,x+PW//2,y-45)
    D8=dict(telar='Cada manta me toma tres semanas. Toque la lana, es de verdad.',greda='Ollas de greda para el pastel de choclo. Se curan con leche.',vidrio='Era una botella botada. Ahora es un florero, y usted lo va a querer.',piedras='Piedras azules sacadas del cerro. La suerte no viene incluida.',cuero='Esta cartera le va a durar más que el celular.',madera='La llamita la tallé mirando a la de mi vecino. Salió con la misma cara.',frutos='Pruebe una pasa. Una. Le estoy contando.',macrame='Son puros nudos. Lo difícil es saber cuándo parar.')
    for k,x,y in L: S.punto(k,x+PW//2,y+14,D8[k],'Hablar',38)
    S.punto('arbol',cx,626,'Un pimiento viejo. A su sombra se han cerrado casi todos los tratos del pueblo.','Mirar',40)
    S.muro(0,0,W,YM+4); S.muro(0,0,8,H); S.muro(W-8,0,W,H); S.muro(0,H-18,cx-32,H); S.muro(cx+32,H-18,W,H)
    for k,x,y in L: S.muro(x+8,y-50,x+16,y-8); S.muro(x+PW-17,y-50,x+PW-9,y-8)
    S.ent=(cx,H-36); S.sal=(cx-26,H-14,cx+26,H); S.guarda(Q+'05_pueblito_artesanos.png')
if __name__=='__main__': pueblito()
