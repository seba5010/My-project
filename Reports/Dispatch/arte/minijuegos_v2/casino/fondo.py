# Fondo de la sala: se conserva la alfombra instalada tal cual y se rehace el muro, el letrero, las lamparas, los bordes y el felpudo.
from muebles import *
from casino_salon import brillo,neon,grande
import piezas
W,H,YM=704,560,132
def columna(l,cx):
    acan=lambda a,y: .20*np.abs(np.cos(a*4.5))**3-.05
    torno(l,cx,[(116,12.2),(118,13.6),(120,13.8),(121.5,11.8),(124,12.4),(126,14.4),(131.8,14.6)],ORO,.12); torno(l,cx,[(27,10.8),(60,11.6),(112,12.0),(116,12.4)],['ffffff','f4e6f2','cfb4d2','9a7aa6','5e4270','34204a'],.12,acan,0); torno(l,cx,[(24,11),(25,12.4),(27,12.2)],ORO,.14)
    H=np.zeros(l.A.shape)
    for q in range(5): acanto(l,H,cx-11+q*5.5,26.5,-math.pi/2+(q-2)*.10,11.5,4.4,4,1.,(q-2)*.35)
    for s in(-1,1): trazo(l,H,espiral(cx+s*11.6,13.6,3.8,math.pi/2,1.4,-s,46),1.4,.8,1.15)
    trazo(l,H,[(cx-9+q*.5,16.4) for q in range(37)],.9); l.pinta((np.abs(l.X-cx)<12)&(l.Y>12)&(l.Y<26),ramp(ORO,.62)); l.relieve(H>.2,ORO,H,.34,.3)
def arana(l,cx,y):                                               # lampara de dos coronas con sartas de cristal
    X,Y=l.X,l.Y; H=np.zeros(l.A.shape); trazo(l,H,[(cx,q*.5) for q in range(int(y*2))],.8); l.relieve(H>.2,ORO,H,.4,.3); l.brillo(cx,y+14,70,48,'ffd880',.40)
    def gota(x,yy,g=1.): l.vent(x,yy,3,4).pinta(np.abs(l.vent(x,yy,3,4).X-x)+np.abs(l.vent(x,yy,3,4).Y-yy)*.62<1.15*g,ramp(['ffffff','d0f4ff','86bcec','5a86c4'],(l.vent(x,yy,3,4).X-x+l.vent(x,yy,3,4).Y-yy+1.6)/3.4))
    def sarta(a,b,c0,n):
        for k in range(n+1): t=k/n; x,yy=a[0]+(b[0]-a[0])*t,a[1]+(b[1]-a[1])*t+c0*math.sin(math.pi*t); gota(x,yy,.72)
    for k in range(-6,7): a_=k/6*1.25; sarta((cx+4*math.sin(a_),y+2),(cx+23*math.sin(a_),y+13+2*math.cos(a_)),2.4,9) if k%2==0 else None
    for k in range(-5,6): a_=k/5*1.3; sarta((cx+21*math.sin(a_),y+16+2*math.cos(a_)),(cx+2.6*math.sin(a_),y+30),4.2,9) if k%2 else None
    torno(l,cx,[(y-3,1),(y-1,3.0),(y+1,1.8),(y+4,2.6),(y+6,1.6)],ORO,.34); [gota(cx,y+31+q*2.4,1.5-.4*q) for q in range(3)]
    for R0,yy,n in((24.5,y+14,9),):
        H=np.zeros(l.A.shape); trazo(l,H,[(cx+R0*math.cos(k*math.pi/60),yy+4.2*math.sin(k*math.pi/60)) for k in range(61)],1.5); l.relieve(H>.2,ORO,H+.3*np.sin(X*2.2),.36,.3)
        for k in range(n):
            b=math.pi*(k+.5)/n; x1=cx+(R0+1.6)*math.cos(b); y1=yy+4.2*math.sin(b)-1.6; H=np.zeros(l.A.shape); trazo(l,H,[(x1,y1+q*.4) for q in range(5)],1.5,.8); l.relieve(H>.2,ORO,H,.36,.3); v=l.vent(x1,y1-4,4,8); v.pinta((np.abs(v.X-x1)<.8)&(v.Y>y1-4.6)&(v.Y<y1-.4),'fffaf0'); l.brillo(x1,y1-6.4,6,7,'ffe080',.75); q=np.hypot((v.X-x1)/1.15,(v.Y-y1+6.4)/2.2); v.pinta(q<1,ramp(['ffffff','fff4b0','ffb838'],q)); gota(x1,y1+4.6,1.1); gota(x1,y1+7.2,.7)
def muro():
    l=L(W,YM); X,Y=l.X,l.Y; l.pinta(X>-1,'1c0a30')
    # terciopelo en pliegues con damasco apenas marcado
    p=X/22*math.pi*2+.35*np.sin(Y/26); ix=np.floor(X/22); dx=(X%22)-11; dy=((Y+(ix%2)*15)%30)-15; a=np.arctan2(dy,dx); rr=np.hypot(dx,dy*.75); flor=rr<6.8*np.abs(np.cos(a*2))**.6+1.6; l.relieve(X>-1,['c088d8','8a48ac','602a80','421858','2a0c3c','16041f'],2.2*np.sin(p)+.5*flor,.54-.07*flor+.10*Y/YM,.17,esp=.12)
    # zocalo: paneles de nogal con moldura curva y roseton
    z=Y>103; VT=veta(X,Y,5); l.relieve(z,NOG,.4*VT,.56,.3)
    for q in range(16):
        c0=q*44+22; L0=l; l=l.vent(c0,117,24,14); X,Y=l.X,l.Y; z=Y>103; VT2=np.roll(VT,(q*37,q*211),(0,1))[int(102*4):,:X.shape[1]][:X.shape[0]]; d=cartela(X,Y,c0-19.6,107.4,c0+19.6,127.2,.10); l.relieve(z&(d<0),NOG,domo(d,3.4)*1.2+.35*VT2,.50,.32); l.relieve(z&(np.abs(d+2.7)<.8),ORO,filete(d,-2.7,.8),.42,.3); l=L0; X,Y=l.X,l.Y; z=Y>103; HR=HR if q else np.zeros(l.A.shape); [acanto(l,HR,c0,117.4,b,8.4,3.2,4) for b in(0,math.pi)]; trazo(l,HR,[(c0,117.4)],2.2)
    l.relieve(HR>.2,ORO,HR,.40,.3)
    for y0,g in((104.4,1.7),(107,.6),(129.6,1.9)): h=filete(Y,y0,g); l.relieve(np.abs(Y-y0)<g,ORO,h+(.4*np.sin(X*1.5) if g==1.7 else 0),.36,.3)
    l.som(z&(Y>105.9)&(Y<106.5),.5)
    # guardamalleta: ondas con pliegue, fleco y borlas
    per=64; s=np.abs(np.sin(X*math.pi/per)); d_=22+11*s**.8; m=(Y<d_)&(Y>6); hh=1.9*np.sin((X%per-per/2)*(.55+.18*(1-(Y-6)/28)))*np.clip((Y-4)/14,.3,1); l.som((Y>=d_)&(Y<d_+7),.55); l.relieve(m,TER,hh,.46+.012*(Y-8),.22,esp=.2)
    f=(Y>=d_-.2)&(Y<d_+3.6); l.pinta(f&(np.sin(X*3.4)>-.45),ramp(ORO,.18+.12*(Y-d_)+.12*np.sin(X*3.4))); l.relieve(np.abs(Y-d_+.4)<1.3,ORO,filete(Y,d_-.4,1.3)+.4*np.sin(X*2.1),.34,.3)
    l.som((Y>9)&(Y<14),.6)
    for x in range(64,W-30,64):
        if min(abs(x-c0) for c0 in(15,183,521,689))<20: continue
        torno(l,x,[(18,1.4),(20,2.8),(22,1.4),(23,2.6),(25,3.0),(31,3.8),(32,3.6)],ORO,.3,lambda a,y:(.22*(np.sin(a*9)>0) if y>24 else 0))
    h=filete(Y,2.6,2.8)+filete(Y,6.9,1.6)+.5*np.abs(np.sin(X*.52))*(np.abs(Y-6.9)<1.5); l.relieve(Y<9,ORO,h,.38,.3)
    for c0 in(15,183,521,689): l.som((np.abs(X-c0-3)<16)&(Y>9),.72); columna(l,c0)
    # letrero mayor tallado
    cx=W/2; d=cartela(X,Y,cx-129,29,cx+129,101,.075); l.som(cartela(X-2,Y-3.4,cx-129,29,cx+129,101,.075)<0,.45); l.relieve(d<0,ORO,filete(d,-3.4,3.5)+filete(d,-7.7,.9),.36+.08*(X-cx)/129+.05*(Y-65)/35,.3); g=d<-8.6; l.pinta(g,ramp(['7a2ca4','481872','260a44','10031f'],.06+.62*np.hypot((X-cx)/118,(Y-60)/34))); l.relieve(g&(np.abs(d+10.2)<.6),MAG,filete(d,-10.2,.6),.3,.3)
    H=np.zeros(l.A.shape)
    for s in(-1,1): acanto(l,H,cx+s*126,65,math.pi if s>0 else 0,24,8.4,6,1.); trazo(l,H,espiral(cx+s*127,52,6.4,math.pi/2,1.5,-s,60),1.9,1.0); trazo(l,H,espiral(cx+s*127,78,6.4,-math.pi/2,1.5,s,60),1.9,1.0)
    l.relieve(H>.25,ORO,H,.34,.3)
    n=44
    for i in range(n):                                           # ampolletas sobre la moldura
        x=-112+224*(i%(n//2))/(n//2-1); u=x/129; hb=36*(1-.075+.075*math.cos(u*math.pi*2))-3.4; foquito(l,cx+x,65+(hb if i>=n//2 else -hb),('fff0a0','ff9cd8','8af0ff')[i%3],1.35)
    d=cartela(X,Y,cx-82,62.5,cx+82,91,.07); l.relieve(d<0,ORO,filete(d,-1.3,1.4),.38,.3); l.pinta(d<-2.5,ramp(['2c0610','120308','080104'],(Y-64)/24)); l.brillo(cx,80,70,14,'ff3020',.34); l.brillo(cx,46,104,16,'ff60c8',.30)
    arana(l,106,16); arana(l,W-106,16)
    i=l.reduce(0,50); f=piezas.Fa(W,YM,3); f.im=i; f.P=i.load(); return f
def felpudo(cx,y0):                                              # tapete tejido SUERTE, con greca, trebol y fleco
    l=L(92,30); X,Y=l.X,l.Y; c0=46; d=cartela(X,Y,5,2.5,87,26.5,.09); fl=(cartela(X,Y,1.6,3.5,90.4,25.5,.07)<0)&(d>=-.3)&(np.sin(Y*3.6)>-.35)&(np.abs(X-c0)>35); l.pinta(fl,ramp(ORO,.22+.25*np.abs(np.sin(Y*3.6)))); l.pinta(d<0,'08241c')
    tej=.5*np.sin(X*2.7)*np.sin(Y*2.7); l.relieve(d<0,ESM,.5*tej+domo(d,1.4),.62+.10*fbm(X/6,Y/6,3),.24,esp=.1); l.relieve(np.abs(d+2.0)<1.05,ORO,filete(d,-2.0,1.05)+.4*np.sin((X+Y)*2.4),.34,.3); l.relieve(np.abs(d+4.3)<.5,ORO,filete(d,-4.3,.5),.46,.2)
    for s in(-1,1):
        for k in range(4): a=k*math.pi/2+math.pi/4; x,y=c0+s*31+2.1*math.cos(a),14.2+2.1*math.sin(a); l.pinta(np.hypot(X-x,Y-y)<1.8,ramp(LIM,.22+.12*(X-x+Y-y)))
        l.pinta((np.abs(X-c0-s*31-(Y-16)*.25)<.5)&(Y>15.5)&(Y<20),LIM[3])
    i=l.reduce(0); pixel(i,'SUERTE',c0,11,['ffffff','fff0a0','ffc23a'],'062018'); return i
def todo():
    F=Image.open(INT+'casino_peso_perdido_fondo.png').convert('RGBA'); m=muro(); cx=W//2
    f=m; t='EL PESO PERDIDO'; grande(f,t,cx-f.ancho(t),42,['ffffff','ffe0f4','ff7ac8'],'3a0a40'); t='PREMIO MAYOR'; f.txt(t,cx-f.ancho(t,piezas.L3)//2,67,'ffd75a',None,piezas.L3); g=piezas.Fa(80,8,1); g.txt('500000',0,0,'ff5a4a',None,piezas.L3); w=g.ancho('500000',piezas.L3); [f.R(cx-w+i*2,76+j*2,cx-w+i*2+1,76+j*2+1,'ff7a5c' if j<3 else 'ff4040') for i in range(w) for j in range(5) if g.P[i,j][3]]
    for s in(-1,1):                                              # guindas de neon
        X=cx+s*152; [neon(f,lambda t,a=a:(X+a+6*math.cos(t),76+6*math.sin(t)),0,2*math.pi,'ffe0e4','ff3058') for a in(-8,8)]; neon(f,lambda t:(X-8+10*t,70-22*t+4*t*t),0,1,'e0ffd8','40e070',20); neon(f,lambda t:(X+8-6*t,70-20*t),0,1,'e0ffd8','40e070',20)
    A=np.array(F); B=np.array(f.im); A[:YM]=B; A[:YM,:,3]=255
    A[510:538,311:394]=A[482:510,311:394]                        # la alfombra roja se repite cada 28: tapa el felpudo viejo
    F=Image.fromarray(A,'RGBA')
    # bordes de madera con moldura y arco de entrada
    l=L(W,H,2); X,Y=l.X,l.Y; b=(X<8)|(X>W-8)|(Y>H-16); d=np.where(Y>H-16,Y-(H-16),np.minimum(X,W-X)*-1+8); m=b&((Y>=YM)); l.relieve(m,NOG,.4*np.where(Y>H-16,veta(X,Y,4),veta(X,Y,6,0))+2.2*np.sqrt(np.clip(1-((d-8.5)/8.5)**2,0,1))*(d>2.6),.52,.28); l.relieve(m&(d>.4)&(d<2.8),ORO,filete(d,1.6,1.3)+.35*np.sin((X+Y)*1.6),.36,.3); l.pinta(m&(d<=.4),'1c0a10')
    i=l.reduce(0,40); q=np.array(i); q[H-24:,cx-41:cx+42]=0; F.alpha_composite(Image.fromarray(q,'RGBA'))
    l=L(W,H,2) if 0 else L(92,30); X,Y=l.X,l.Y; c0=46            # portal: dos pilares torneados y umbral de luz
    l.pinta((np.abs(X-c0)<38)&(Y>4),'1a0a12'); l.pinta((np.abs(X-c0)<29)&(Y>12),ramp(['fffdf0','fff0c4','e8cc90'],.05+.75*(Y-12)/18+.10*fbm(X/7,Y/3,2))); l.som((np.abs(X-c0)<29)&(Y>12)&(Y<15),.7)
    for s in(-1,1): torno(l,c0+s*34,[(5,3.2),(6.4,5.4),(8,5.0),(9.4,3.6),(11,4.6),(13,4.4),(26,4.8),(27.4,5.8),(31,6)],CAO,.30,lambda a,y:.16*np.abs(np.cos(a*4))**4); torno(l,c0+s*34,[(6.6,5.6),(7.6,5.2)],ORO,.3); torno(l,c0+s*34,[(12.2,5.0),(13,4.8)],ORO,.3); bolita(l,c0+s*34,4.2,3.0,ORO)
    F.alpha_composite(l.reduce(.2),(cx-46,H-30))
    t=felpudo(cx,0); so=Image.new('RGBA',t.size,(20,4,10,0)); so.putalpha(t.getchannel('A').point(lambda v:v*120//255)); F.alpha_composite(so,(cx-46+1,H-30-22+2)); F.alpha_composite(t,(cx-46,H-30-22)); return F
if __name__=='__main__':
    F=todo(); F.save(SAL+'casino_peso_perdido_fondo.png'); a,b=np.array(F),np.array(Image.open(INT+'casino_peso_perdido_fondo.png').convert('RGBA')); print('alfombra igual:',(a[YM:500,8:-8]==b[YM:500,8:-8]).all(),F.size)
