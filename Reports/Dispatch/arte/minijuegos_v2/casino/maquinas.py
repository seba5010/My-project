# Tragamonedas y gabinete grande de Junta y Gana para la sala. Mismo lienzo, pies y choque que hoy.
from muebles import *
from casino_salon import simbolo
import piezas, random
def simb(i,x,y,n): f=piezas.Fa(i.width,i.height,1); simbolo(f,x,y,n); i.alpha_composite(f.im)
def estrella(l,cx,cy,R,ks=ORO):
    X,Y=l.X-cx,l.Y-cy; a=np.arctan2(Y,X)+math.pi/2; r=np.hypot(X,Y); q=(a+math.pi/5)%(2*math.pi/5)-math.pi/5; rr=R*.42/np.maximum(.2,np.cos(math.pi/5-np.abs(q)))*1.0; rr=R*math.sin(math.radians(18))/np.maximum(.05,np.sin(math.radians(18)+0*q)*1.0)*1/(1+2.05*np.abs(q)/(math.pi/5)*.72); m=r<rr; h=np.clip((rr-r),0,9)*.9; l.som(np.hypot(X-.8,Y-1)<R*.7,.6); l.relieve(m,ks,h,.30,.30)
def maquina(ks,seed,tit):
    l=L(62,104); X,Y=l.X,l.Y; cx=30.5; cla,med,osc=ks[0],ks[2],ks[4]
    # patas de garra y bandeja
    for s in(-1,1): torno(l,cx+s*17,[(93.5,3.0),(95,3.6),(96.2,3.0),(97.4,4.0),(98,4.2)],ORO,.30)
    # mueble de cintura curva
    t=(Y-30)/66; w=20.4-2.9*np.sin(np.clip((t-.52)/.48,0,1)*math.pi)+2.2*suave(.90,.98,t)+1.0*np.exp(-((t-.52)/.05)**2); u=(X-cx)/w; m=(np.abs(u)<1)&(Y>28)&(Y<96); d=np.maximum((np.abs(u)-1)*w,Y-96); th=np.arcsin(np.clip(u,-1,1))
    l.relieve(m,ks,domo(d,3.2)*1.1,.48+.15*np.sin(th)+.16*t,.27)
    for a0,g,k in((-3.6,.9,ORO),): l.relieve(m&(np.abs(d-a0)<g),k,filete(d,a0,g),.34+.14*u,.3)
    neon=m&(np.abs(d+1.7)<.62)&(Y>34)&(Y<92); l.pinta(neon,'ffffff'); l.luz(m&(np.abs(d+1.7)<1.9)&(Y>33)&(Y<93),ks[1],.55)
    # copete: concha de rayos con ampolletas
    yc=30; dx,dy=X-cx,Y-yc; a=np.arctan2(-dy,dx); rr=np.hypot(dx/1.0,dy/1.12); lob=22.6*(1+.040*np.cos((a-math.pi/2)*14)); m=(rr<lob)&(Y<33.5); d=np.maximum(rr-lob,Y-33.5); l.relieve(m,ORO,domo(d,2.6),.34+.10*dx/23,.26)
    mi=m&(d<-3.0); ray=np.cos(a*13); l.relieve(mi,ks,1.3*np.abs(ray)**.6*np.clip(rr/14,0,1),.20+.40*np.clip(rr/21,0,1)**1.6,.22); l.brillo(cx,18,18,15,'ffffff',.85)
    for q in range(7): b=math.pi*(q+1)/8; foquito(l,cx+20.9*math.cos(b),yc-20.9*1.12*math.sin(b),('fff0a0','ff9cd4')[q%2],1.25)
    im={'COMPLETO':'rec_completo_italiano','CHOCLO':'ing_choclo','HUEVO':'ing_huevo_frito','GUINDA':'cherry'}.get(tit); X0,Y0,s=cx,15.6,17
    if im or tit=='OLLA': g=comida(im) if im else Image.open(RES+'UI/Casino/olla_tapada.png').convert('RGBA'); g=g.crop(g.getbbox()); e=s/max(g.size); ww,hh=g.width*e,g.height*e; [pega(l,Image.merge('RGBA',[Image.new('L',g.size,v) for v in(24,6,30)]+[g.getchannel('A')]),X0-ww/2+ox,Y0-hh/2+oy,ww,hh) for ox,oy in((-.8,0),(.8,0),(0,-.8),(0,1.1))]; pega(l,g,X0-ww/2,Y0-hh/2,ww,hh)
    else: estrella(l,X0,Y0,9.8)
    d=cartela(X,Y,cx-21.8,23.2,cx+21.8,33.6,.13); l.som(cartela(X-.6,Y-1.4,cx-21.8,23.2,cx+21.8,33.6,.13)<0,.5); l.relieve(d<0,ORO,filete(d,-.8,1.0),.34+.1*(X-cx)/20,.3); l.pinta(d<-1.5,ramp([ks[4],ks[5]],(Y-24)/9))
    # ventana de rodillos con marco de esquinas talladas
    d=caja(X,Y,cx-18.4,34.6,cx+18.4,56.4,4.2); l.relieve(d<0,ORO,filete(d,-1.1,1.2)+filete(d,-2.9,.5),.36+.12*(X-cx)/18+.05*(Y-45)/11,.3); g=caja(X,Y,cx-15.6,37.2,cx+15.6,53.8,2.2)<0; l.pinta(g,'0c0412')
    for q in range(3):
        x0=cx-15.3+q*10.3; r=g&(X>x0)&(X<x0+9.6); v=np.abs(Y-45.5)/8.6; l.pinta(r,ramp(['ffffff','f8f0e0','d4c4ac','84726c','3a2c34'],.95*v**2.1+.12*np.abs((X-x0-4.8)/4.8)**4))
    H=np.zeros(l.A.shape); [acanto(l,H,cx+s*17.2,yy,ang,5.2,2.8,3) for s in(-1,1) for yy,ang in((36,math.pi/2),(55,-math.pi/2))]; l.relieve(H>.2,ORO,H,.30,.3)
    # visor de premio
    d=caja(X,Y,cx-13.5,57.4,cx+13.5,64.6,2.4); l.relieve(d<0,CRO,domo(d,1.0),.40,.3); l.pinta(d<-1.0,ramp(['3a0810','12030a'],(Y-58)/6))
    # botonera inclinada
    v=(Y-65.2)/8.6; w=20.2+2.6*v; u=(X-cx)/w; yb=73.6+1.4*np.sqrt(np.clip(1-u*u,0,1)); m=(np.abs(u)<1)&(Y>65.2)&(Y<yb); d=np.maximum(np.maximum(65.2-Y,Y-yb),(np.abs(u)-1)*w); l.som((np.abs(u)<1)&(Y>=yb)&(Y<yb+2.4),.45); l.relieve(m,CRO,domo(d,1.3),.36+.12*u+.16*v,.3); l.pinta(m&(Y>yb-1.1),ramp(ORO,.34+.2*u))
    for q,k in enumerate((ROJ,NAJ,LIM,CEL)): torno(l,cx-15.6+q*6.4,[(69.0,1.9),(70.6,2.3)],k,.62); l.pinta(np.hypot(X-(cx-16.1+q*6.4),(Y-68.5)*1.5)<.65,'ffffff')
    torno(l,cx+13.4,[(67.8,3.3),(70.2,3.9)],ORO,.60); torno(l,cx+13.4,[(66.6,2.7),(68.4,3.0)],TER,.62); l.pinta(np.hypot(X-cx-12.4,(Y-65.9)*1.6)<.9,'ffe8ec')
    # vientre de vidrio con ficha dorada y rayos
    d=cartela(X,Y,cx-15.8,76.4,cx+15.8,91.6,.10); l.relieve(d<0,ORO,filete(d,-.8,1.0),.36+.12*(X-cx)/16,.3); g=d<-1.7; a=np.arctan2(Y-84,X-cx); r=np.hypot((X-cx)/14,(Y-84)/7); l.pinta(g,ramp([ks[1],ks[3],ks[5]],.10+.75*r+.14*(np.sin(a*12)>0))); l.brillo(cx,84,11,7,ks[0],.35)
    torno(l,cx,[(83.4,5.2),(84.6,5.3)],ORO,.94); q=np.hypot(X-cx,(Y-83.4)/.94); l.pinta((q<4.2)&(q>3.5),ramp(ORO,.62))
    l.luz(g&(np.abs(X-cx+8-(84-Y)*.6)<1.2),'ffffff',.45)
    # bandeja con monedas
    d=caja(X,Y,cx-13.4,92.2,cx+13.4,96.6,1.6); l.relieve(d<0,CRO,domo(d,.9),.46,.3); l.pinta(d<-.9,'0c0610'); R=random.Random(seed); [torno(l,cx-10.6+q*3.05+R.uniform(-.4,.4),[(94.2+R.uniform(-.6,.4),1.8),(95.4,1.9)],ORO,.5) for q in range(8)]
    # palanca
    d=caja(X,Y,cx+19.6,59.4,cx+27.0,66.4,2.2); l.relieve(d<0,CRO,domo(d,1.8),.44,.3); H=np.zeros(l.A.shape); trazo(l,H,curva([(cx+23.4,62.5),(cx+25.4,54),(cx+24.6,40.5)]),1.05,.85); l.relieve(H>.2,CRO,H,.36,.32); torno(l,cx+23.4,[(60.6,2.0),(62.4,2.6)],ORO,.5); bolita(l,cx+24.5,37.6,3.9,ROJ)
    i=l.reduce(.38)
    for q in range(3): simb(i,round(cx-15.3+q*10.3),42,seed+q*2)
    pixel(i,tit,cx,26,['ffffff','fff2b0'],None,1,'L3'); pixel(i,('777','250','999')[seed%3],cx,59,'ff6a58',None,1,'L3'); dibu(i,PESO,round(cx)-4,80,{'o':'6a3408'})
    return con_suelo(i,6,56,97,6,150)
def gran():
    l=L(152,136); X,Y=l.X,l.Y; cx=76; u=(X-cx)/62
    # cuerpo con vientre curvo
    t=(Y-26)/103; w=61-3.5*np.sin(np.clip((t-.70)/.30,0,1)*math.pi)+4*suave(.93,.99,t); q=(X-cx)/w; yb=127.6-4.5*(1-np.sqrt(np.clip(1-q*q,0,1))); m=(np.abs(q)<1)&(Y>24)&(Y<yb); d=np.maximum((np.abs(q)-1)*w,Y-yb); l.relieve(m,VIO,domo(d,4),.54+.12*q+.12*t,.27)
    # columnas de neon torneadas
    for s in(-1,1):
        torno(l,cx+s*57.5,[(30,4.4),(33,4.2),(35,2.8),(36.5,3.6),(38,2.4),(41,2.9),(88,2.9),(91,2.4),(92.5,3.6),(94,2.8),(97,4.6),(99,4.8)],ORO,.34); g=(np.abs(X-cx-s*57.5)<2.2)&(Y>41)&(Y<88); l.pinta(g,ramp(['ffffff','a8f4ff','28b0f0','0c58a8'],np.abs(X-cx-s*57.5)/2.2)); l.pinta(g&(np.abs(((Y+s*(X-cx)*.8)%9)-4.5)<.7),ramp(ORO,.3)); l.brillo(cx+s*57.5,64,9,34,'60d8ff',.30)
    # copete tallado
    au=np.abs(X-cx)/66; yt=13.0-8.5*np.exp(-(au*2.4)**2)+5.0*suave(.2,.74,au)-4.0*suave(.82,1.,au); yb=31.6+1.4*np.cos(au*math.pi*3); m=(au<1)&(Y>yt)&(Y<yb); d=np.maximum(np.maximum(yt-Y,Y-yb),(au-1)*66); l.relieve(m,MAG,.5*fbm(X/3,Y/3,4),.62+.012*(Y-18),.2); l.relieve(m&(d>-4.0),ORO,filete(d,-1.4,1.6)+filete(d,-3.4,.6),.36+.08*(X-cx)/66,.3)
    H=np.zeros(l.A.shape)
    for s in(-1,1): trazo(l,H,espiral(cx+s*60,17.6,5.2,-math.pi/2,1.5,-s,60),1.6,.8,1.1); acanto(l,H,cx+s*49,23.5,math.pi if s<0 else 0,9,4.2,4,1.,-s*.6)
    l.relieve(H>.25,ORO,H,.34,.3)
    for q in range(14): x=-1+2*q/13; a=abs(x)*.80; y=13.0-8.5*math.exp(-(a*2.4)**2)+5.0*float(suave(.2,.74,np.array(a))); abs(x)>.16 and foquito(l,cx+x*52.8,y+2.1,('fff2a0','8af0ff','ffa8dc')[q%3],1.0)
    d=cartela(X,Y,cx-46,11.5,cx+46,30.5,.12); l.som(cartela(X-1,Y-1.6,cx-46,11.5,cx+46,30.5,.12)<0,.5); l.relieve(d<0,ORO,filete(d,-1.2,1.3),.36,.3); l.pinta(d<-2.3,ramp(['6a2090','300c50','120424'],.1+.8*(Y-12)/18)); l.brillo(cx,21,38,9,'ff80e0',.30); H=np.zeros(l.A.shape); [acanto(l,H,cx+s*3,8.6,-math.pi/2+s*1.05,13,4.4,5,1.,s*.5) for s in(-1,1)]; l.relieve(H>.25,ORO,H,.34,.3); estrella(l,cx,7.4,6.4)
    # tablero: marco dorado con hojas en las esquinas
    d=caja(X,Y,cx-53.6,32.8,cx+53.6,98.4,5); l.som(caja(X-1,Y-1.6,cx-53.6,32.8,cx+53.6,98.4,5)<0,.55); l.relieve(d<0,ORO,filete(d,-1.4,1.6)+filete(d,-3.7,.7)+.35*np.sin((X+Y)*1.5)*(np.abs(d+1.4)<1.2),.36+.10*u+.06*(Y-65)/33,.3); l.pinta(d<-4.4,'14061e')
    for j in range(5):
        for i in range(8):
            x,y=cx-48+i*12,37.6+j*11; z=caja(X,Y,x+.3,y+.2,x+11.6,y+10.6,2.0); l.relieve(z<0,CREMA if (i+j)%2==0 else ['ffeccc','f8d8a4','ecbe7c','cc9450','946030'],domo(z,1.5),.20+.02*(X-x+Y-y)*.6,.22)
    x,y=cx-48+3*12,37.6+22; l.brillo(x+6,y+5.4,25,10,'fff040',.75)
    H=np.zeros(l.A.shape); [(acanto(l,H,cx+s*52,y0,math.pi/2 if y0<60 else -math.pi/2,11,4.6,4,1.,(s if y0<60 else -s)*.5),acanto(l,H,cx+s*52,y0,0 if s<0 else math.pi,11,4.6,4,1.,(-s if y0<60 else s)*-.5)) for s in(-1,1) for y0 in(34.4,96.8)]; l.relieve(H>.25,ORO,H,.32,.3)
    l.luz((d<-4.4)&(np.abs(X-cx-26+(Y-40)*.9)<3.4),'ffffff',.16); l.luz((d<-4.4)&(np.abs(X-cx-36+(Y-40)*.9)<1.0),'ffffff',.18)
    # consola curva con palancas y botones
    v=(Y-99.2)/9; w=59+3.2*v; q=(X-cx)/w; yb=109.6-4.0*(1-np.sqrt(np.clip(1-q*q,0,1))); m=(np.abs(q)<1)&(Y>99.2)&(Y<yb); l.som((np.abs(q)<1)&(Y>=yb)&(Y<yb+3.4),.42); d=np.maximum(np.maximum(99.2-Y,Y-yb),(np.abs(q)-1)*w); l.relieve(m,CRO,domo(d,1.8),.36+.14*q+.14*v,.3); l.relieve(m&(Y>yb-2.2),ORO,filete(Y-yb,-1.1,1.2),.36+.16*q,.3)
    for s in(-1,1):
        torno(l,cx+s*38,[(102.6,3.4),(104.2,4.2)],NEG,.5); H=np.zeros(l.A.shape); trazo(l,H,[(cx+s*38+s*k*.03,103-k*.25) for k in range(24)],.95); l.relieve(H>.2,CRO,H,.36,.3); bolita(l,cx+s*38.7,95.6,3.7,ROJ)
        for j,k in enumerate((LIM,CEL,NAJ)): torno(l,cx+s*(17.5+j*6.0),[(102.6,2.1),(104.4,2.6)],k,.62); l.pinta(np.hypot(X-(cx+s*(17.5+j*6.0)-.6),(Y-102)*1.5)<.7,'ffffff')
    d=caja(X,Y,cx-11,99.8,cx+11,107.4,2.4); l.relieve(d<0,ORO,domo(d,1.1),.38,.3); l.pinta(d<-1.1,ramp(['3a0810','12030a'],(Y-100)/7))
    # zocalo acolchado
    U,sx,dd,hh,y1,m=mostrador(l,cx-58,cx+58,108,111,127,0,4.4); vy=dd*hh; m&=(vy>1.6)&(vy<13.6); h=cuero_capitone(l,sx,vy-7.6,8.4,9,2.); l.relieve(m,VIO,h,.56+.12*U,.26); botones(l,sx,vy-7.6,m&(vy>2.6)&(vy<12.6),8.4,9)
    for y0 in(1.4,13.8): H=filete(vy,y0,.95)*(np.abs(U)<1); l.relieve(H>.2,ORO,H,.36+.12*U,.3)
    i=l.reduce(.36); pixel(i,'JUNTA Y GANA',cx,18,['ffffff','fff0a0','ffc23a'],'1a0428'); pixel(i,'20',cx,101,'ffd040',None,1,'L3'); R=random.Random(9)
    for j in range(5):
        for k in range(8): simb(i,cx-48+k*12+1,38+j*11+1,4 if j==2 and k in(2,3,4) else R.randint(0,5))
    return con_suelo(i,8,143,128,8,150)
COL=dict(zip(range(1,7),((CEL,'COMPLETO'),(NAJ,'CHOCLO'),(MAG,'HUEVO'),(LIM,'ESTRELLA'),(VIO,'OLLA'),(TER,'GUINDA'))))
P={**{f'maquina{n}':(lambda n=n:maquina(COL[n][0],n,COL[n][1])) for n in COL},'gran':gran}
if __name__=='__main__':
    for n in sys.argv[1:] or P: P[n]().save(SAL+f'casino_peso_perdido_{n}.png'); print(n)
