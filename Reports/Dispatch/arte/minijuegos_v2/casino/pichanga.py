# Super Pichanga: se parte de los dibujos instalados y solo se tallan marcos, rieles, aros, madera, visores y botones. Ninguna medida cambia.
from muebles import *
import json
UI=RES+'UI/Casino/'; PIN=json.load(open(UI+'pinball_mesa.json'))
A=lambda n:Image.open(UI+n+'.png').convert('RGBA')
def base(n): i=A(n); l=L(i.width,i.height,4); pega(l,i.convert('RGB').convert('RGBA'),0,0,i.width,i.height); l.base=np.array(i.convert('RGB').resize((i.width*4,i.height*4),0))/255.; l.C[...]=l.base; l.A[...]=1; return l,i
def salva(l,i,n):                                                # donde no se toco nada queda el pixel original exacto
    r=np.array(l.reduce(0,45)); o=np.array(i); q=4; t=(np.abs(l.C-l.base).max(2)>.012).reshape(i.height,q,i.width,q).any((1,3)); o[t,:3]=r[t,:3]; Image.fromarray(o,'RGBA').save(SAL+n+'.png'); print(n,'%.0f%% intacto'%(100*(1-t.mean())))
def marco(l,x0,y0,x1,y1,g,esq=1,ks=ORO,abajo=1):                 # moldura de tres cuerpos con cordon y hojas en las esquinas
    X,Y=l.X,l.Y; d=-np.minimum(np.minimum(X-x0,x1-X),np.minimum(Y-y0,(y1-Y) if abajo else 999)); m=(d<0)&(d>-g); s=X+Y
    h=filete(d,-g*.27,g*.27)+filete(d,-g*.66,g*.15)+.45*np.sin(np.where(np.minimum(X-x0,x1-X)<np.minimum(Y-y0,(y1-Y) if abajo else 999),Y,X)*2.0)*(np.abs(d+g*.66)<g*.15)+filete(d,-g*.92,g*.09); l.relieve(m,ks,h,.38+.10*((X-x0)/(x1-x0)-.5),.30); l.som((d<=-g)&(d>-g-2.2),.58)
    if esq:
        H=np.zeros(l.A.shape)
        for sx,cx in((1,x0),(-1,x1)):
            for sy,cy in(((1,y0),(-1,y1)) if abajo else ((1,y0),)):
                p,q=cx+sx*g*.55,cy+sy*g*.55; trazo(l,H,espiral(p+sx*2,q+sy*2,g*.62,math.atan2(-sy,-sx),1.25,sx*sy,40),g*.20,g*.13,1.15)
                acanto(l,H,p+sx*4,q,0 if sx>0 else math.pi,g*2.3,g*.55,5,1.1); acanto(l,H,p,q+sy*4,sy*math.pi/2,g*2.3,g*.55,5,1.1)
        l.som(np.roll(H,(5,4),(0,1))>.3,.7); l.relieve(H>.25,ks,H,.34,.3)
def visor(l,x0,y0,x1,y1,g):                                      # visor con marco de esquinas suaves y vidrio
    X,Y=l.X,l.Y; d=caja(X,Y,x0-g,y0-g,x1+g,y1+g,g*.9); l.relieve(d<0,ORO,filete(d,-g*.42,g*.42)+filete(d,-g*.9,g*.12),.36+.08*(X-x0)/(x1-x0),.3); m=caja(X,Y,x0,y0,x1,y1,g*.5)<0; l.pinta(m,ramp(['45101a','260810','100306'],(Y-y0)/(y1-y0))); l.som(m&(Y<y0+1.3),.5); l.luz(m&(Y<y0+(y1-y0)*.45-(X-x0)*.02),'ff9a90',.10)
def riel(l,P,g,ks,cord=0):                                       # riel redondo sobre los mismos puntos del choque
    H=np.zeros(l.A.shape); Q=[]
    for (a,b),(c0,d0) in zip(P,P[1:]): n=max(2,int(math.hypot(c0-a,d0-b)*4)); Q+=[(a+(c0-a)*k/n,b+(d0-b)*k/n) for k in range(n)]
    trazo(l,H,Q,g); m=H>.2; l.relieve(m,ks,H+(.35*np.sin((l.X*.9+l.Y*1.1)*2.0) if cord else 0),.38,.30)
def tablero():
    l,i=base('pinball_tablero'); X,Y=l.X,l.Y; cx,cy=150,182; d=np.hypot(X-cx,Y-cy); a=np.arctan2(Y-cy,X-cx)
    # rueda: aro esmaltado, aro dorado, rayos en relieve y sombra propia
    l.relieve(np.abs(d-99)<2.1,CEL,filete(d,99,2.1),.40+.12*np.cos(a-.8),.34); [bolita(l,cx+99*math.cos(q*math.pi/20),cy+99*math.sin(q*math.pi/20),1.25,ORO) for q in range(40)]
    li=~((Y>137.5)&(Y<202.5)&(((X>87)&(X<145.5))|((X>153)&(X<211.5)))|(Y>202)&(Y<227)&(X>86)&(X<214)); l.relieve((np.abs(d-65)<2.2)&li,ORO,filete(d,65,2.2)+.28*np.sin(a*110),.36+.12*np.cos(a-.8),.32); l.relieve(np.abs(d-95.9)<.9,ORO,filete(d,95.9,.9),.4,.3)
    e=(np.degrees(np.arctan2(X-cx,cy-Y))+9)%18; e=np.minimum(e,18-e)*math.pi/180*d; m=(d>67.2)&(d<95)&(e<1.15); l.relieve(m,ORO,filete(e,0,1.15),.40,.3); se=(d>67.2)&(d<95.0)&(e>=1.15); l.som(se&(e<2.3),.80); l.som(se&(d<69.2),.78); l.luz(se&(d>91.6),'ffffff',.22); l.som((d<62.8)&(d>59.6)&li,.72)
    for t in range(8): x0,y0=(97 if t<4 else 163),146+t%4*16; q=caja(X,Y,x0-9.4,y0-7.4,x0+47.6,y0+7.6,3.4); l.relieve((q<0)&(q>-1.6),ORO,filete(q,-.8,.9),.36,.3); l.som((q>=0)&(q<1.2)&(Y>y0),.7)
    for x in(90,132,174): visor(l,x,211,x+36,223,2.6)
    visor(l,96,44,204,66,4.2); H=np.zeros(l.A.shape); [acanto(l,H,150+s*60,55,0 if s>0 else math.pi,11,4.6,4,1.1) for s in(-1,1)]; l.som(np.roll(H,(5,4),(0,1))>.3,.7); l.relieve(H>.25,ORO,H,.34,.3)
    marco(l,0,0,300,300,9.4); salva(l,i,'pinball_tablero')
def mesa():
    l,i=base('pinball_mesa'); X,Y=l.X,l.Y; W=270; C=((Y>=90)&(X>=14)&(X<=256))|(((X-135)/121)**2+((Y-90)/76)**2<=1); f=~C|(Y>286)
    l.relieve(f,CAO,.45*veta(X,Y,12,0),.52+.14*(X/W-.5),.32); dd=np.where(Y<90,(np.hypot((X-135)/121,(Y-90)/76)-1)*90,np.maximum(14-X,X-256)); l.som(f&(dd<7)&(Y<286),.62); l.relieve(f&(np.abs(dd-9.5)<.8)&(Y<90),ORO,filete(dd,9.5,.8),.36,.3)       # filete embutido que sigue el arco
    H=np.zeros(l.A.shape)
    for s in(-1,1): x=135+s*121; acanto(l,H,x-s*1,13,math.pi/2 if 0 else (math.pi-.9 if s>0 else .9)*0+(math.pi/2+s*.55),24,8,6,1.,s*.5); trazo(l,H,espiral(x-s*6,16.4,5.2,0,1.4,s,46),1.5,.8)
    l.relieve((H>.25)&f,ORO,H,.34,.3)
    c=C&(X>236)&(X<255.6)&(Y>62)&(Y<286.5); l.relieve(c,['ffe8b8','f0c080','cc8c48','94582a','5a3014'],.5*veta(X,Y,3,0)+1.0*np.cos((X-245.5)/10*1.5),.34,.26); l.som(c&(X<239),.72); l.som(c&(X>252),.8)
    for q in range(6):                                           # flechas incrustadas del carril
        y0=100+q*28; v=np.abs(X-245.3)+(y0-Y); m=c&(np.abs(X-245.3)<5.4)&(np.abs(Y-y0-np.abs(X-245.3))<1.35); l.som(m,.5); l.pinta(c&(np.abs(X-245.3)<5.0)&(np.abs(Y-y0-np.abs(X-245.3))<.85),ramp(ORO,.10+.09*np.abs(X-245.3)))
    for h in PIN['hoyos']:                                       # hoyos: mismo radio, con bisel, fondo hondo y reflejo
        v=l.vent(h['x'],h['y'],13,13); x,y=v.X-h['x'],v.Y-h['y']; d=np.hypot(x,y); s=(x+y)/14; v.som((d>9.6)&(np.hypot(x-1,y-1.6)<10.6),.55); v.relieve((d<=9.6)&(d>6.6),ORO,filete(d,8.2,1.5)+.25*np.cos(np.arctan2(y,x)*20),.38,.32); m=d<=6.7; v.pinta(m,ramp(['3c5048','16201c','060a08','010202'],.72-.62*s+.10*(d/7)**3)); v.pinta(m&(d>5.7),ramp(['8c5a1c','3c2208','120802'],.55-.5*s))
    for q in PIN['rebotes']:
        x0,y0,k=q['x'],q['y'],q['r']; v=l.vent(x0,y0,k+4,k+4); x,y=v.X-x0,v.Y-y0; d=np.hypot(x,y); v.relieve((d<=k+2)&(d>k-1.2),CRO,filete(d,k+.4,1.7),.36,.34); m=d<=k-1.2; v.som(m&(d>k-3),.78); v.luz(m&(np.hypot(x+k*.32,(y+k*.42)*1.5)<k*.40),'ffffff',.50); v.luz(m&(d>k-2.6)&(x+y>k*.7),'ffffff',.28)
    for j,mu in enumerate(PIN['muros']):
        P=mu['puntos']; riel(l,P,4.0 if j==0 else 2.9,ORO if j==0 else CRO,j==0)
        if j>1: riel(l,[(a,b-3) for a,b in P],1.9,ROJ)
    riel(l,[(234,84),(254,74)],1.2,ORO)
    marco(l,0,0,270,300,6.2)
    d=cartela(X,Y,86,285.4,162,299.8,.09); l.relieve(d<0,ORO,filete(d,-.9,1.1),.36,.3); l.pinta(d<-1.7,'120608')
    n='pinball_mesa'; salva(l,i,n); im=Image.open(SAL+n+'.png'); pixel(im,'PICHANGA',124,289,['fff0a0','ffc23a'],'5a1008'); im.save(SAL+n+'.png')
def fondo():
    l,i=base('pinball_fondo'); X,Y=l.X,l.Y
    for x0,x1 in((4,324),(320,610)):
        m=(X>x0)&(X<x1)&(Y<310)&((X<x0+12)|(X>x1-12)|(Y<8)); d=-np.minimum(np.minimum(X-x0,x1-X),Y+4); l.relieve(m,CAO,domo(d,5)+.4*veta(X,Y,x0,0),.48,.32)
        for c0,g in((-2.0,1.8),(-8.6,1.0)): z=m&(np.abs(d-c0)<g); l.relieve(z,ORO,filete(d,c0,g)+.35*np.sin((X+Y)*1.9)*(g>1.5),.36,.3)
    # botonera: laca azul con bisel, cama hundida para los botones y canto de luz
    m=Y>306; l.relieve(m,['a8f0ff','48b4f4','1c74d0','104a98','0a2c64','051838'],1.6*np.sqrt(np.clip(1-((Y-331)/26)**2,0,1))+.10*fbm(X/40,Y/.7,3),.36+.30*(Y-306)/54,.30,esp=.2)
    l.luz(m&(np.abs(Y-311.6-1.2*np.sin(X/90))<1.0),'ffffff',.30)
    for x0,x1 in((8,368),(371,508),(511,636)):
        d=caja(X,Y,x0,309.6,x1,346.4,9); l.relieve((d<1.4)&(d>-1.6),ORO,filete(d,-.1,1.5),.36,.3); c=d<=-1.6; l.pinta(c,ramp(['0a2450','123c80','1c5cae'],(Y-310)/36)); l.som(c&(d>-4)&(Y<322),.6); l.luz(c&(d>-3)&(Y>338),'80d8ff',.35)
    for y0,g in((307,2.3),(350.6,1.5),(358,1.9)): l.relieve(np.abs(Y-y0)<g,ORO,filete(Y,y0,g)+.35*np.sin(X*1.3),.36,.3)
    z=(Y>352)&(Y<356.2); l.pinta(z,ramp(['e8ffd0','8cf05c','2ca03c'],np.abs(Y-354)/2.2)); l.som(z&(np.abs((X%8)-4)>3.4),.55); l.brillo(320,350,330,6,'90ff60',.10)
    salva(l,i,'pinball_fondo')
def botones():
    for n in [f'boton_{t}' for t in range(8)]+['rojo','azul']:
        for h in('','_hundido'):
            i=A(f'pinball_{n}{h}'); l=L(40,30); pega(l,i,0,0,40,30); hh=2 if h else 0; X,Y=l.X,l.Y; q=np.abs((X-20)/19.4)**4+np.abs((Y-hh-12)/11.6)**3; d=(q-1)*6
            l.relieve((q<1)&(q>.72),ORO if n[0]=='b' else CRO,filete(q,.86,.15,1.3),.36+.10*(X-20)/20,.34); l.som((q<=.72)&(q>.60),.75); r=np.hypot(X-20,Y-12.5-hh); l.luz((q<.60)&(Y<hh+8.6)&(Y>hh+4.4-0*X)&(r>(10.4 if n[0]=='b' else 0)),'ffffff',.55 if not h else .25)
            z=np.array(l.reduce(0,30)); o=np.array(i); z[...,3]=o[...,3]; z[o[...,3]==0]=0; Image.fromarray(z,'RGBA').save(SAL+f'pinball_{n}{h}.png')
    print('botones')
def pieza():                                                     # la maquina de la sala: cabezal tallado, mesa inclinada y patas torneadas
    l=L(84,150); X,Y=l.X,l.Y; cx=42; T=Image.open(SAL+'pinball_tablero.png').convert('RGBA'); M=Image.open(SAL+'pinball_mesa.png').convert('RGBA')
    for s in(-1,1): torno(l,cx+s*33,[(116,3.0),(130,2.6),(132,3.8),(133.4,2.6),(135,3.2),(138,2.3),(140,1.7),(141,2.8),(142.6,3.4)],CRO,.32)
    t=(Y-14)/82; w=33.5-3.2*np.sin(np.clip((t-.74)/.26,0,1)*math.pi)+1.4*np.exp(-((t-.03)/.05)**2); q=(X-cx)/w; m=(np.abs(q)<1)&(Y>12)&(Y<92); d=(np.abs(q)-1)*w; l.relieve(m,CEL,domo(d,3),.56+.12*q+.14*t,.28); l.pinta(m&(np.abs(d+1.6)<.6)&(Y>22)&(Y<82),'ffffff'); l.luz(m&(np.abs(d+1.6)<1.6)&(Y>21)&(Y<83),'80f0ff',.6)
    # copete
    au=np.abs(X-cx)/36.5; yt=10.5-8.6*np.exp(-(au*1.9)**2)+3.6*suave(.35,.8,au)-3.2*suave(.84,1.,au); yb=20.4+.6*np.cos(au*9); m=(au<1)&(Y>yt)&(Y<yb); d=np.maximum(np.maximum(yt-Y,Y-yb),(au-1)*36.5); l.relieve(m,['8cd0ff','3a86e8','1c4cb4','102c78','081648'],domo(d,3)*.4,.36+.03*(Y-8),.2); l.relieve(m&(d>-2.6),ORO,filete(d,-1.2,1.3),.36,.3)
    H=np.zeros(l.A.shape); [trazo(l,H,espiral(cx+s*33.4,12.2,3.2,-math.pi/2,1.4,-s,44),1.15,.6) for s in(-1,1)]; l.relieve(H>.2,ORO,H,.34,.3)
    for k in range(7): a=(k-3)/3*.72; y=10.5-8.6*math.exp(-(abs(a)*1.9)**2)+3.6*float(suave(.35,.8,np.array(abs(a)))); foquito(l,cx+a*36.5,y+1.3,('fff2a0','ffa0d8','8af0ff')[k%3],1.05)
    # tablero de luces con marco
    d=caja(X,Y,cx-31.5,20.4,cx+31.5,82.6,3.4); l.relieve(d<0,ORO,filete(d,-1.3,1.4)+.35*np.sin((X+Y)*1.7)*(np.abs(d+1.3)<1),.36+.1*(X-cx)/31,.3); pega(l,T.crop((9,9,291,291)),cx-28.7,23.0,57.4,57.4); l.som((d<-2.7)&(Y<24.4),.6); l.luz((d<-2.7)&(np.abs(X-cx-6+(Y-30)*.8)<3.2),'ffffff',.20)
    # mesa inclinada: mas ancha adelante, con barandas de madera
    v=(Y-84)/38; w=30+8.6*np.clip(v,0,1); q=(X-cx)/w; m=(np.abs(q)<1)&(v>=0)&(v<=1); d=np.maximum((np.abs(q)-1)*w,84-Y); l.relieve(m,CAO,domo(d,3.4)+.3*veta(X,Y,2,0),.50+.12*q,.30); l.relieve(m&(np.abs(d+3.0)<.9),ORO,filete(d,-3.0,.9),.34,.3)
    g=m&(d<-3.7); A_=np.array(M.resize((270,300)).convert('RGB'))/255.; uu=np.clip(((X-cx)/(w-3.7)+1)/2*256+7,0,269).astype(int); vv=np.clip(((Y-87.7)/(122-87.7))*276+10,0,299).astype(int)
    B=np.stack([np.array(Image.fromarray((A_[...,k]*255).astype('uint8')).filter(ImageFilter.BoxBlur(1.4))) for k in range(3)],-1)/255.; l.pinta(g,B[vv,uu]); l.som(g&(Y<89.6),.6); l.luz(g&(np.abs(X-cx+14-(Y-90)*.5)<2.6),'ffffff',.22); l.luz(g&(np.abs(X-cx+8-(Y-90)*.5)<.7),'ffffff',.25)
    # frente curvo con botones y moldura
    q=(X-cx)/39.4; yb=133-3.0*(1-np.sqrt(np.clip(1-q*q,0,1))); m=(np.abs(q)<1)&(Y>121)&(Y<yb); d=np.maximum(np.maximum(121-Y,Y-yb),(np.abs(q)-1)*39.4); l.relieve(m,CEL,domo(d,2.4),.50+.14*q,.28); l.relieve(np.abs(Y-122.2-0*q)*1.0<1.3*(np.abs(q)<1),ORO,filete(Y,122.2,1.3)+.3*np.sin(X*1.9),.36+.1*q,.3); l.relieve(m&(Y>yb-1.8),ORO,filete(Y-yb,-.9,1.0),.36+.14*q,.3)
    for k,c0 in enumerate(('d83a44','e88a2c','2c8a4c','8a4cb8','4c5c6c','2c78c8','e05a9a','6a4a32')): x=cx-32+k*5.6; l.pinta(np.hypot(X-x,(Y-127.4)*1.1)<2.3,ramp(ORO,.35)); l.pinta(np.hypot(X-x,(Y-127)*1.1)<1.75,c0); l.pinta(np.hypot(X-x+.5,(Y-126.4)*1.2)<.65,'ffffff')
    for k,c0 in enumerate((ROJ,CEL,ROJ)): torno(l,cx+17+k*6.6,[(126.4,2.5),(128,2.9)],CRO,.66); torno(l,cx+17+k*6.6,[(125.6,1.9),(126.8,2.1)],c0,.66)
    H=np.zeros(l.A.shape); trazo(l,H,[(cx+37,121.4-k*.4) for k in range(18)],1.0); l.relieve(H>.2,CRO,H,.38,.3); bolita(l,cx+37.2,113.4,2.8,ROJ)
    i=l.reduce(.36); pixel(i,'PICHANGA',cx,11,['ffffff','ffe890'],'081038',1,'L3'); con_suelo(i,6,78,141,7,150).save(SAL+'casino_peso_perdido_pichanga.png'); print('pieza')
def muestra(D,ruta=None):
    import glob
    def G(n): p=f'{D}pinball_{n}.png'; return Image.open(p if os.path.exists(p) else f'{UI}pinball_{n}.png').convert('RGBA')
    T=G('fondo'); T.alpha_composite(G('tablero'),(14,6)); T.alpha_composite(G('mesa'),(330,6))
    for t in range(8): T.alpha_composite(G(f'boton_{t}'+('_hundido' if t==2 else '')),(14+44*t,312))
    for n,x in(('rojo',376),('azul',420),('rojo',464)): T.alpha_composite(G(n),(x,312))
    for t,q in((2,3),(5,2),(0,1)): [T.alpha_composite(G(f'ficha_{t}'),(14+(97 if t<4 else 163)+k*13-5,6+146+t%4*16-5)) for k in range(q)]
    a=math.radians(72); T.alpha_composite(G('luz'),(14+round(150+82*math.sin(a))-17,6+round(182-82*math.cos(a))-17)); T.alpha_composite(G('bola'),(440,86)); T.alpha_composite(G('resorte'),(569,254)); p=G('paleta'); T.alpha_composite(p.rotate(-24,expand=True,resample=0),(418,268)); T.alpha_composite(p.transpose(0).rotate(24,expand=True,resample=0),(461,268)); T.alpha_composite(G('vidrio'),(330,6))
    return T
if __name__=='__main__':
    for k in sys.argv[1:] or ['tablero','mesa','fondo','botones','pieza']: globals()[k]()
    muestra(SAL).resize((1920,1080),0).convert('RGB').save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/pich.png')
