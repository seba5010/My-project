# Mesa de pool, bolas rodando, taco, tiza, marcador y fondo de la sala. Pixeles de 640x360, el juego los muestra a x3.
import sys; sys.path[:0]=['Reports/Dispatch/arte/interiores','Reports/Dispatch/arte/casino2']
from plantas import *
from casino_salon import *
from casino_salon import brillo
from geometria import POOL,S
import numpy as np
from PIL import ImageDraw,ImageFont
PANO=['7fe0b0','37a878','1f7d58','145a42','0c3c2e']; CAO=['e0a070','b06a3c','8a4826','642e16','42190c','260c06']; LAT=['fffbe0','f4dc98','cfa650','8c6426','4e3412']; CUE=['7a6a60','4a3c36','2c221e','18100e','0a0605']
TR=POOL['troneras']; RT=POOL['radioTronera']; X0,Y0,X1,Y1=POOL['x0'],POOL['y0'],POOL['x1'],POOL['y1']
def grano(x,y,s=1.0): return .035*math.sin(x*.9*s+y*.31)+.03*math.sin(y*1.1*s-x*.23)
def mesa():
    W,H=POOL['ancho'],POOL['alto']; f=Fa(W,H,5); L=40; ax,ay,bx,by=X0-L,Y0-L,X1+L,Y1+L
    def redondo(x,y,a,b,c_,d,R): 
        u=max(a+R-x,x-(c_-R),0); v=max(b+R-y,y-(d-R),0); return math.hypot(u,v)-R
    for y in range(H):
        for x in range(W):
            q=redondo(x,y,ax,ay,bx,by,26)
            if q>0:
                q2=redondo(x-5,y-9,ax,ay,bx,by,28)
                if q2<4: f.P[x,y]=(8,6,10,int(150*min(1,(4-q2)/9)))
                continue
            dx=min(x-X0,X1-x); dy=min(y-Y0,Y1-y); den=min(dx,dy)
            if den>=0:                                           # pano, con la luz de la lampara al medio
                t=.30+.42*math.hypot((x-320)/330,(y-150)/165)**1.7+grano(x,y)*.8+r(.025); k=ramp(PANO,max(0,min(.99,t)))
                f.px(x,y,k)
            elif den>-12:                                        # banda de goma forrada, mas clara arriba y con filo
                e=-den; lado=(dx<dy); s=((x<320) if lado else (y<160)); t=(.62-.045*e if s else .10+.035*e)+(.16 if e<2 and s else 0)+grano(x,y)*.6+r(.02); f.px(x,y,ramp(PANO,max(0,min(.99,t))))
            else:                                                # marco de caoba con veta larga
                e=min(x-ax,bx-x,y-ay,by-y); lado=(dx<dy) ; a,b=(y,x) if lado else (x,y); v=.05*math.sin(a/15+2.4*math.sin(b/5.0)+b*.6)+.035*math.sin(a/4.6+b*1.7); arr=(x+y*1.4)<(320+160*1.4)
                t=.30+v+.10*(x/W)+.14*(y/H)+r(.02)+(-.20 if e<2 and arr else .30 if e<2 else -.08 if e<4 and arr else 0)+(.26 if -den<14 else 0); f.px(x,y,ramp(CAO,max(0,min(.99,t))))
                if e in(7,8) : f.px(x,y,ramp(LAT,.25+.35*(e-7)+.25*(x/W)))
    # sombra que bota la banda sobre el pano
    for y in range(Y0,Y1+1):
        for x in range(X0,X1+1):
            a=min((x-X0)/9,(y-Y0)/11); 
            if a<1: f.mul(x,y,.66+.34*a)
    # punto y linea de saque
    for y in range(Y0+2,Y1-1): f.P[POOL['cabeceraX'],y]=mez(f.P[POOL['cabeceraX'],y],c('eafff4'),.26+.05*(y%3))
    for x in(POOL['cabeceraX'],POOL['pieX']): mancha(f,x,160,2.6,2.4,lambda a:1,['ffffff','e0f4ea','a8ccbc'])
    # rombos de nacar en el marco
    nac=['ffffff','e8f4ff','cfe0ee','a894b8']
    def rombo(x,y):
        for j in range(-4,5):
            for i in range(-3,4):
                if abs(i)/3+abs(j)/4<=1: f.px(x+i,y+j,ramp(nac,.15+.09*(i+j+4)))
        [f.mul(x+i,y+5-abs(i),.6) for i in range(-3,4)]
    for s in(1,2,3): 
        for a,b in((TR[0][0],TR[1][0]),(TR[1][0],TR[2][0])):
            x=round(a+(b-a)*s/4); rombo(x,ay+17); rombo(x,by-17)
    for s in(1,2,3): y=round(TR[0][1]+(TR[3][1]-TR[0][1])*s/4); rombo(ax+17,y); rombo(bx-17,y)
    # troneras: boca abierta en la banda, bolsa de cuero trenzado y cantonera de laton
    for n,(tx,ty) in enumerate(TR):
        esq=n in(0,2,3,5); sx=(1 if tx<320 else -1) if esq else 0; sy=1 if ty<160 else -1
        for y in range(ty-34,ty+35):                             # boca: el pano entra hacia la tronera
            for x in range(tx-34,tx+35):
                if not(0<=x<W and 0<=y<H) or f.P[x,y][3]<255: continue
                dx,dy=x-tx,y-ty; d=math.hypot(dx,dy)
                if esq: u=(dx*sx+dy*sy)/2**.5; v=abs(dx*-sy+dy*sx)/2**.5; boca=0<u<24 and v<RT*.86+u*.30
                else: u=dy*sy; v=abs(dx); boca=0<u<13 and v<RT*.92+u*.42
                den=min(x-X0,X1-x,y-Y0,Y1-y)
                if boca and den<0: f.px(x,y,ramp(PANO,max(0,min(.99,.66-.012*u+grano(x,y)+r(.02)))))
        for y in range(ty-30,ty+31):
            for x in range(tx-30,tx+31):
                if not(0<=x<W and 0<=y<H) or f.P[x,y][3]<255: continue
                dx,dy=x-tx,y-ty; d=math.hypot(dx,dy); an=math.atan2(dy,dx); fuera=(dx*sx+dy*sy)<(4 if esq else 1)
                luz=-(dx*.5+dy*.8)/(d+.1)
                if RT+3<d<=RT+9 and fuera: t=.36-.30*luz*(1 if d>RT+6 else -1)+.10*((math.degrees(an)%14)<2)+r(.03); f.px(x,y,ramp(LAT,max(0,min(.99,t))))
                elif RT<d<=RT+3: f.px(x,y,ramp(CUE,max(0,min(.99,.30-.25*luz+.2*(int(math.degrees(an))%16<5)+r(.03)))))
                elif d<=RT: t=.42+.50*(1-d/RT)-(.30 if dy>0 and d>RT*.55 and (int(dx*1.0+dy)%4==0 or int(dx-dy)%4==0) else 0)+(.25 if dy<-RT*.2 else 0); f.px(x,y,ramp(CUE,max(0,min(.99,t))))
        if esq: [mancha(f,round(tx-sx*(12*k1)),round(ty-sy*(12*k2)),1.8,1.8,lambda a:1,LAT) for k1,k2 in((1.55,.45),(.45,1.55))]
        else: [mancha(f,tx+s*20,ty-sy*8,1.8,1.8,lambda a:1,LAT) for s in(-1,1)]
    f.R(296,by-24,344,by-13,LAT[4]); f.G(297,by-23,343,by-14,LAT[:4],.1,.45,.4); f.txt('CHUECO',320-f.ancho('CHUECO')//2,by-22,'42190c')
    f.im.save(S+'pool_mesa.png'); return f
KOL={1:('f8c820','8a5a04'),2:('2458d0','0a1c60'),3:('e02c30','6c0a12'),4:('7a34b4','2c0c50'),5:('f47c20','8a3604'),6:('149458','043c22'),7:('9a2030','3c060e'),8:('26262e','040408')}
def bolas():
    n=6; R_=8.0; T=18; hoja=np.zeros((16*T,16*T,4),np.float64); fo=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',150)
    ys,xs=np.mgrid[0:T*n,0:T*n]; u=(xs+.5)/n-T/2; v=(ys+.5)/n-T/2; d=np.hypot(u,v); den=d<=R_; a=np.where(den,u/R_,0); b=np.where(den,v/R_,0); z=np.sqrt(np.clip(1-a*a-b*b,0,1))
    LZ=np.array([-.42,-.62,.66]); LZ=LZ/np.linalg.norm(LZ); lam=np.clip(a*LZ[0]+b*LZ[1]+z*LZ[2],0,1); h=LZ+np.array([0,0,1]); h/=np.linalg.norm(h); esp=np.clip(a*h[0]+b*h[1]+z*h[2],0,1)**70
    for bola_ in range(16):
        cl,os_=(np.array(c(q)[:3],float) for q in KOL.get(bola_ if bola_<9 else bola_-8,('f6f2e4','a89a80')))
        num=Image.new('L',(200,200),0)
        if bola_: dr=ImageDraw.Draw(num); t=str(bola_); B=dr.textbbox((0,0),t,font=fo); dr.text((100-(B[0]+B[2])/2,100-(B[1]+B[3])/2),t,font=fo,fill=255)
        num=np.array(num)/255.
        for fila in range(16):
            an=(fila%8)*math.pi/4; ca,sa=math.cos(an),math.sin(an)
            if fila<8: tx,ty,tz=a*ca-z*sa,b,a*sa+z*ca            # rueda en horizontal
            else: tx,ty,tz=a,b*ca-z*sa,b*sa+z*ca                 # rueda en vertical
            k=np.broadcast_to(cl,(T*n,T*n,3)).copy(); som=np.broadcast_to(os_,(T*n,T*n,3)).copy(); marfil,marfilO=np.array([250,246,232.]),np.array([150,136,120.])
            if bola_>8: m=np.abs(ty)>.52; k[m]=marfil; som[m]=marfilO
            if bola_:
                rr=np.hypot(tx,ty); m=rr<.50; k[m]=marfil; som[m]=marfilO
                gx=np.clip((tx*np.sign(tz)/.50*100+100).astype(int),0,199); gy=np.clip((ty/.50*100+100).astype(int),0,199); g=num[gy,gx]*m; k=k*(1-g[...,None])+np.array([20,18,24.])*g[...,None]; som=som*(1-g[...,None])+np.array([6,5,10.])*g[...,None]
            else:
                m=np.hypot(tx,ty)<.17; k[m]=(214,60,60); som[m]=(110,20,24)   # punto rojo de la blanca, para ver el giro
            t=np.clip(lam*1.25-.02,0,1)[...,None]; col=som*(1-t)+k*t; reb=np.clip((b*.7+a*.35)-.45,0,1)[...,None]*(1-z[...,None]); col=col+reb*np.array([40,120,84.])*.9; col=col*(1-esp[...,None]*.95)+255*esp[...,None]*.95
            c4=np.concatenate([col*den[...,None],den[...,None]*255.],2); q=c4.reshape(T,n,T,n,4).mean((1,3)); al=q[...,3:]/255; q[...,:3]=np.where(al>0,q[...,:3]/np.maximum(al,.001),0); q[...,3]=np.where(q[...,3]>110,255,0)
            hoja[fila*T:(fila+1)*T,bola_*T:(bola_+1)*T]=q
    Image.fromarray(np.clip(hoja,0,255).round().astype('uint8')).save(S+'pool_bolas.png')
def taco(nom,inc=('fff6d8','f0d8a0','c09a58','7a5a28'),cul=('5a2a4a','3c1830','260c20','14060f'),hil=('e8f0f4','8aa0ac','465660','20282e'),fle=('fff0c8','f0cc88','d09a50','946028'),anillo=LAT,dib=0):
    f=Fa(220,9,4)
    for x in range(220):                                         # taco: culata torneada, hilo, flecha larga, casquillo y suela
        w=4.2-2.7*(x/219)**.9
        for y in range(9):
            e=(y-4)/(w+.01)
            if abs(y-4)<=w:
                s=.40+.34*e; ks=CAO
                if x<4: ks=NEG; 
                elif x<70: 
                    pic=abs(((x-20)%25)-12.5)/12.5; ks=list(inc) if abs(e)<.9*(1-pic) and x>16 else list(cul)
                    if x in(14,15,66,67): ks=anillo
                elif x<104: ks=list(hil); s+=.22*((x+y)%3==0)
                elif x in(104,105,106): ks=anillo
                elif x<208: ks=list(fle); s+=.06*math.sin(x/7+y)
                elif x<216: ks=['ffffff','f4f0e4','d0c8b4']
                else: ks=['9ad0f4','4a90cc','205a94']
                f.px(x,y,ramp(ks,max(0,min(.99,s+r(.03)))))
    f.im.save(S+nom+'.png')
def chicos():
    im=Image.new('RGBA',(20,12)); P=im.load()
    for y in range(12):
        for x in range(20): d=math.hypot((x-9.5)/9.5,(y-5.5)/5.5); P[x,y]=(4,18,14,int(150*max(0,1-d)**.7)) if d<1 else (0,0,0,0)
    im.save(S+'pool_sombra.png')
    taco('pool_taco',cul=('a8a49c','7c7870','56524c','34312d'),inc=('c8c4b8','a09c90','78746a','504c44'),fle=('f4e2c0','d8bc8c','b08c58','7c5c34'))      # el del local, gastado
    taco('pool_taco_pino',cul=('ffd79a','d9924a','a05c28','5a3413'),inc=('fff6e0','ffe0a0','e0a850','946028'),hil=('8ae0b0','2c9a68','145a3c','08301f'))
    taco('pool_taco_lenga',cul=('f0906a','b8482c','7a2418','400e0a'),inc=('fff8e8','f4dcb0','c89c60','805828'),hil=('9ab8ff','3458c0','182c78','0a1440'),fle=('ffe8d0','f0b890','cc8058','8c4a30'))
    taco('pool_taco_maestro',cul=('6a5a9a','30205a','160c34','080418'),inc=('fff6c0','ffd75a','f0a020','8a5208'),hil=('ffffff','d8dce8','8c94b0','484e68'),fle=('ffffff','f8f0dc','dcc8a0','a08858'),anillo=ORO)
    f=Fa(14,14,6)
    for y in range(14):
        for x in range(14):
            if x<9 and y>3 or (y<=3 and 2+ (3-y)<x<13-y*0+0) or (x>=9 and x<13 and y<12): pass
            tapa=(y<6 and y>=1 and 1+(5-y)*.8<=x<=8.5+(5-y)*.8); izq=1<=x<=8 and 6<=y<=12; der=8<x<=12 and (6-(x-8)*1.1)<=y<=(12-(x-8)*1.1)
            if tapa: d=math.hypot((x-7)/3.4,(y-3.4)/2); f.px(x,y,ramp(['c8f0ff','6ac0f0','2c80c8'],.75 if d<1 else .15+r(.1)))
            elif izq: f.px(x,y,ramp(['3a90d8','1c60a8','103e74'],.2+.06*(y-6)+r(.08)) if y not in(8,9) else ('fff0b0' if x%3 else 'e8b030'))
            elif der: f.px(x,y,ramp(['1a5698','0c3464','061c3c'],.3+r(.1)))
    f.im.save(S+'pool_tiza.png')
def marco():
    f=Fa(640,34,8)
    for y in range(34):
        for x in range(640):
            u=abs(x-319.5)/320; b=33-round(3.2*(1-abs(math.cos(x*math.pi/64)))) if abs(x-320)>58 else 33
            if y<=b: v=.05*math.sin(x/19+2*math.sin(y/3.))+.03*math.sin(x/5+y*1.6); f.px(x,y,ramp(LAT,.15+.5*(y-b+2)/3) if y>=b-1 else ramp(CAO,max(0,min(.99,.34+v+.010*y+r(.02)))))
    for x0,x1,m in((8,236,1),(404,632,-1)):                      # dos placas de pizarra para los nombres
        for y in range(3,29):
            for x in range(x0,x1+1):
                q=math.hypot(max(x0+9-x,x-x1+9,0),max(12-y,y-19,0)); 
                if q<=9.6: f.px(x,y,ramp(LAT,.10+.6*((x-x0)/(x1-x0)*.5+(y-3)/26*.5)) if q>8 or y in(3,4,27,28) else ramp(['3c4c4a','26302f','161d1d'],.15+.6*(y-5)/22+.08*math.sin(x*.21+y*.5)+r(.05)))
    t='EL TACO CHUECO'; grande(f,'POOL',320-f.ancho('POOL'),5,['fffbe0','ffe27a','f0a830','b86a14'],'2a0c04'); f.txt(t,320-f.ancho(t,L3)//2,24,'ffe9b8','2a0c04',L3)
    for s in(-1,1): X=320+s*68; mancha(f,X,15,8,8,lambda a:1,[('ffe890','f8c820','b07c08','6a4604'),('70707c','30303a','14141a','060608')][s>0]); mancha(f,X,15,3.6,3.6,lambda a:1,['ffffff','f4f0e4','d0c8b8']); f.txt('18'[s>0],X-(0 if s<0 else 1),13,'14121a',None,L3); f.R(X-5,10,X-3,11,'ffffff')
    f.im.save(S+'pool_marco.png')
def fondo():
    W,H=640,360; f=Fa(W,H,12)                                    # piso de tabla oscura alrededor de la mesa, con luz calida
    vetas(f,0,0,W-1,H-1,['a8744c','7c5030','5a371f','3e2413','26150a'],22,.34,1,.30,150)
    for y in range(H):
        for x in range(W): d=math.hypot((x-320)/400,(y-185)/235); f.mul(x,y,(max(.22,1.10-.85*d*d),max(.20,1.02-.86*d*d),max(.26,.94-.78*d*d)))
    f.im.save(S+'pool_fondo.png')
def muestra():
    f=Image.open(S+'pool_fondo.png').convert('RGBA'); A=lambda n:Image.open(S+f'pool_{n}.png').convert('RGBA'); f.alpha_composite(A('mesa'),(0,30)); B=A('bolas'); so=A('sombra'); random.seed(3)
    P=[(188,160,0,0)]+[]; k=[1,9,2,10,8,3,11,4,12,5,13,6,14,7,15]; i=0
    for q in range(5):
        for j in range(q+1): P.append((452+q*14.4,160+(j-q/2)*16.6,k[i],0)); i+=1
    P=[p if p[2] not in(3,11,12,6) else (random.randint(90,400),random.randint(80,240),p[2],random.randint(0,15)) for p in P]
    for x,y,b,fi in P: f.alpha_composite(so,(round(x)-7,round(y)+30-2))
    for x,y,b,fi in P: f.alpha_composite(B.crop((b*18,fi*18,b*18+18,fi*18+18)),(round(x)-9,round(y)+30-9))
    T=A('taco'); lz=Image.new('RGBA',(460,460)); lz.alpha_composite(T,(230-220-14,226)); lz=lz.rotate(-9,Image.NEAREST); f.alpha_composite(lz.crop((max(0,230-188),0,460,460)),(0,0),(0,40)) if 0 else f.alpha_composite(lz,(0,0),(230-188,230-190))
    f.alpha_composite(A('tiza'),(500,33)); f.alpha_composite(A('marco'),(0,0)); z=Image.new('RGBA',(16*18,16*18),(31,125,88,255)); z.alpha_composite(B); o=Image.new('RGBA',(640*3,360*3+4*18*3+6),(20,20,24,255)); o.paste(f.resize((1920,1080),0),(0,0)); o.paste(z.crop((0,0,288,72)).resize((864,216),0),(0,1086)); o.paste(z.crop((0,144,288,216)).resize((864,216),0),(900,1086)); o.convert('RGB').save('Reports/QA_Capturas/pool_mesa.png')
if __name__=='__main__':
    for k in sys.argv[1:]: globals()[k]()
