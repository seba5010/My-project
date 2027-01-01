# Autos, colectivos, camionetas y buses propios (sin marcas), 16 px por casilla. Vistas: lado (mira a la derecha), frente y atras.
import sys,math,random; sys.path.insert(0,'Reports/Dispatch/arte/fachadas')
from piezas import *
from PIL import ImageDraw
PAL={'amarillo':['fff0a0','ffd83a','f2b41c','c98812','8a5a0c'],'blanco':['ffffff','f1f4f7','d5dce3','a3aeb9','6d7884'],'rojo':['ff9a8c','e8453a','c42a26','931a1c','5c0f14'],
 'azul':['9cc8f5','4a8ddc','2c66b4','1c4788','102c58'],'gris':['dde3e9','a6b0bb','7b8692','56606c','353d47'],'verde':['a8e0c0','4fae84','2f8262','1e5c46','113a2c'],'negro':['7b8088','34373e','212329','15161a','0b0c0f'],'lila':['fbe6fb','ecc3ee','d29ad8','a56fb0','6d4478'],'naranjo':['ffd0a0','fb9a48','e0742a','ab5118','6e310e']}
NG=['5a5f68','3b3f47','2a2d34','1c1e24','121318']; PL=['ffffff','dfe6ea','b4c0c8','84919b','55626d']; GL=['cfeaf7','86b8d6','4f83ac','2c5679','182f47']
def masc(f,pts):
    m=Image.new('L',(f.W,f.H),0); ImageDraw.Draw(m).polygon(pts,fill=255); return m.load()
def poli(f,pts,g):                                                # g(x,y)->color
    M=masc(f,pts)
    for y in range(f.H):
        for x in range(f.W):
            if M[x,y]: f.px(x,y,g(x,y))
def contorno(f,k='14141c'):                                       # borde oscuro exterior de 1 px
    P=f.P; Q=[(x,y) for y in range(f.H) for x in range(f.W) if P[x,y][3]==0 and any(0<=x+a<f.W and 0<=y+b<f.H and P[x+a,y+b][3]==255 for a,b in((1,0),(-1,0),(0,1),(0,-1)))]
    for q in Q: P[q]=c(k)
def rueda(f,cx,cy,R0,giro,llanta=.62):
    for y in range(int(cy-R0-1),int(cy+R0+2)):
        for x in range(int(cx-R0-1),int(cx+R0+2)):
            d=math.hypot(x-cx,y-cy)
            if d<=R0:
                if d>R0*llanta: k=ramp(NG,.45+.35*(y-cy)/R0+(.0 if d>R0-1 else .2))
                elif d<R0*.2: k=c('ffffff')
                else:
                    a=(math.degrees(math.atan2(y-cy,x-cx))-giro)%72
                    k=ramp(PL,.12+.3*(y-cy)/R0) if a<36 else ramp(NG,.35)
                f.px(x,y,k)
def paso(f,cx,cy,R0):                                              # arco de la rueda
    for y in range(int(cy-R0-1),int(cy+R0+2)):
        for x in range(int(cx-R0-1),int(cx+R0+2)):
            if math.hypot(x-cx,y-cy)<=R0 and f.P[x,y][3]: f.px(x,y,'101116')
def vid(f,pts,x0,x1,y0,y1,noche=1):
    M=masc(f,pts)
    for y in range(f.H):
        for x in range(f.W):
            if M[x,y]:
                t=.18+.42*(x-x0)/max(1,x1-x0)+.30*(y-y0)/max(1,y1-y0); q=(x+y-x0-y0)%19
                f.px(x,y,ramp(GL,t-(.30 if q in(4,5,8) else 0)+r(.015))); 
                if noche: f.VID.add((x,y))
SED=dict(L=74,cuerpo=[(4,17),(9,15),(20,14),(57,15),(66,17),(70,20),(71,24),(70,28),(3,28),(2,22)],cab=[(15,15),(23,5),(27,3),(43,3),(47,5),(57,15)],techo=(25,44),v=[[(20,13),(26,6),(34,6),(34,13)],[(37,13),(37,6),(43,6),(51,13)]],r=(17,55),puertas=(35,52),dos=1)
HAT=dict(L=64,cuerpo=[(4,16),(10,15),(45,15),(56,17),(60,20),(61,24),(60,28),(3,28),(2,21)],cab=[(4,16),(8,5),(12,3),(33,3),(37,5),(47,15)],techo=(10,34),v=[[(9,13),(12,6),(22,6),(22,13)],[(25,13),(25,6),(33,6),(41,13)]],r=(14,47),puertas=(23,42),dos=0)
CAM=dict(L=82,cuerpo=[(3,15),(38,15),(66,15),(75,17),(79,20),(79,28),(3,28),(2,20)],cab=[(33,15),(35,4),(38,3),(53,3),(57,5),(66,15)],techo=(36,54),v=[[(37,13),(38,6),(45,6),(45,13)],[(48,13),(48,6),(53,6),(60,13)]],r=(17,64),puertas=(46,62),dos=0,pick=1)
def espejo(f):                                                     # misma pieza mirando a la izquierda
    f.im=f.im.transpose(0); f.P=f.im.load(); f.VID={(f.W-1-x,y) for x,y in f.VID}; f.LUZ={(f.W-1-x,y) for x,y in f.LUZ}; return f
def lado(m,col,giro=0,letrero=None,seed=5,izq=0):
    k=PAL[col]; L=m['L']; f=Fa(L,38,seed); gy=28.5
    poli(f,m['cab'],lambda x,y:ramp(k,.10+.07*(y-3)+.12*(x/L)))
    poli(f,m['cuerpo'],lambda x,y:ramp(k,(.02 if y<=16 else .20+.055*(y-16))+.13*(x/L)-(.14 if y==19 else 0)+(.20 if y==20 else 0)+(.18 if y>=26 else 0)+r(.012)))
    a,b=m['techo']; f.R(a+1,1,b-1,1,k[0]); f.R(a,2,b,3,k[0]); f.R(a-1,3,b+1,3,k[1])            # techo visto desde arriba
    for p in m['v']: vid(f,p,p[0][0],p[2][0]+6,6,13)
    for x in m['puertas']: 
        for y in range(14,27): f.mul(x,y,.72); f.mul(x+1,y,1.06)
        f.R(x-7,18,x-4,18,k[0]); f.R(x-7,19,x-4,19,k[4])
    if m.get('pick'):                                              # caja de carga
        f.R(5,13,32,14,k[3]); f.R(5,13,32,13,k[0]); f.R(6,12,31,12,'2a2d34'); f.R(4,18,4,24,'c92a20')
    L1=L-4; f.R(L1-3,19,L1,21,'fff6cf'); f.R(L1-3,19,L1,19,'ffffff'); f.LUZ|={(x,y) for x in range(L1-3,L1+1) for y in(19,20,21)}
    f.R(3,18,5,21,'e8302a'); f.R(3,18,5,18,'ff8a7a'); f.LUZ|={(x,y) for x in(3,4,5) for y in range(18,22)}; f.R(6,18,6,21,'ff9a3a')
    f.R(2,25,L-4,26,NG[1]); f.R(2,25,L-4,25,NG[0]); f.R(m['r'][0]+8,27,m['r'][1]-8,28,NG[3])
    e=m['v'][1][3][0]; f.R(e-1,11,e+2,13,k[1]); f.R(e-1,11,e+2,11,k[0]); f.R(e-1,14,e+2,14,k[4])            # espejo
    for w in m['r']: paso(f,w,gy,8); 
    contorno(f)
    for w in m['r']: rueda(f,w,gy,6.4,giro)
    if izq: espejo(f); a,b=L-1-b,L-1-a
    if letrero: 
        w=f.ancho(letrero,L3)+4; x=(a+b)//2-w//2; sub=Fa(L,44,1); sub.im.paste(f.im,(0,6)); sub.VID={(p,q+6) for p,q in f.VID}; sub.LUZ={(p,q+6) for p,q in f.LUZ}; f=sub
        f.R(x,0,x+w,7,'14141c'); f.R(x+1,1,x+w-1,6,'fff6cf'); f.txt(letrero,x+3,1,'1c1e24',None,L3); f.LUZ|={(p,q) for p in range(x+1,x+w) for q in range(1,7)}
    f.suelo=(1,L-2); return f
def eje(col,W=36,largo=(5,4,12,8,9,9),frente=1,letrero=None,pick=0,seed=6,giro=0):  # auto en vertical; camara desde arriba
    k=PAL[col]; H=sum(largo)+8; f=Fa(W,H+8,seed); y=6; A=[]
    for h in largo: A.append((y,y+h-1)); y+=h
    cx=(W-1)/2
    def franja(y0,y1,w0,w1,g):
        for yy in range(y0,y1+1):
            w=w0+(w1-w0)*(yy-y0)/max(1,y1-y0)
            for x in range(round(cx-w/2),round(cx+w/2)+1): f.px(x,yy,g(x,yy,(x-cx)/(w/2)))
    lat=lambda u:.13*abs(u)**3+.05*u
    T,VT,RO,VD,CA,FR=A                                              # lejos: tapa, vidrio, techo, vidrio, capo, cara
    franja(T[0],T[1],W-10,W-6,lambda x,y,u:ramp(k,.30+lat(u)+.02*(y-T[0])))
    franja(VT[0],VT[1],W-9,W-11,lambda x,y,u:ramp(GL,.45+.1*u))
    franja(RO[0],RO[1],W-11,W-9,lambda x,y,u:ramp(k,.02+.10*(y-RO[0])/12+lat(u)*1.2+r(.01)))
    franja(VD[0],VD[1],W-9,W-6,lambda x,y,u:ramp(k,.35+lat(u)))
    v0=len(f.VID)
    for yy in range(VD[0]+1,VD[1]):
        w=(W-13)+3*(yy-VD[0])/8
        for x in range(round(cx-w/2),round(cx+w/2)+1):
            q=(x+yy)%17; f.px(x,yy,ramp(GL,.22+.35*(x-cx+w/2)/w+.25*(yy-VD[0])/8-(.3 if q in(3,4,7) else 0))); f.VID.add((x,yy))
    if pick: 
        franja(RO[0]-(VT[1]-T[0])-1,RO[0]-1,W-7,W-7,lambda x,y,u:ramp(NG,.4+.2*u)) if frente else franja(VD[1]+1,CA[1],W-6,W-6,lambda x,y,u:ramp(k,.3+lat(u)) if abs(u)>.82 or y>CA[1]-2 else ramp(NG,.35+.05*((x)%3)))
    if not(pick and not frente): franja(CA[0],CA[1],W-6,W-5,lambda x,y,u:ramp(k,.10+.16*(y-CA[0])/9+lat(u)+(.10 if abs(abs(u)-.62)<.05 else 0)))
    y0,y1=FR; franja(y0,y1,W-5,W-5,lambda x,y,u:ramp(k,.40+.06*(y-y0)+lat(u)*1.3-(.25 if y==y0 else 0)))
    a,b=round(cx-(W-5)/2),round(cx+(W-5)/2)
    if frente:
        f.R(a+9,y0+2,b-9,y0+4,NG[2]); [f.R(x,y0+2,x,y0+4,PL[2]) for x in range(a+10,b-9,3)]
        for x0 in(a+1,b-7): f.R(x0,y0+1,x0+6,y0+4,'fffbe6'); f.R(x0,y0+1,x0+6,y0+1,'ffffff'); f.R(x0+(0 if x0<cx else 6),y0+2,x0+(0 if x0<cx else 6),y0+4,'ff9a3a'); f.LUZ|={(p,q) for p in range(x0,x0+7) for q in range(y0+1,y0+5)}
    else:
        for x0 in(a+1,b-6): f.R(x0,y0+1,x0+5,y0+4,'e8302a'); f.R(x0,y0+1,x0+5,y0+1,'ff9a8a'); f.R(x0+1,y0+4,x0+4,y0+4,'fff0e0'); f.LUZ|={(p,q) for p in range(x0,x0+6) for q in range(y0+1,y0+5)}
        f.R(a+9,y0+2,b-9,y0+2,k[4])
    f.R(a,y1-2,b,y1,NG[1]); f.R(a,y1-2,b,y1-2,NG[0]); f.R(round(cx)-5,y1-3,round(cx)+5,y1,'fffdf4'); f.R(round(cx)-4,y1-2,round(cx)+4,y1-1,'8f9aa3'); [f.px(x,y1-2,'2a2d34') for x in range(round(cx)-3,round(cx)+4,2)]
    yb=VD[0]+3
    for x0,x1 in((a-1,a+1),(b-1,b+1)): f.R(x0,yb,x1,yb+2,k[2]); f.R(x0,yb,x1,yb,k[0])
    contorno(f)
    for x0 in(a+1,b-6):                                              # neumaticos asomando
        for q in range(4): f.R(x0,y1+1+q,x0+5,y1+1+q,NG[(2 if (q+giro)%2 else 3)]); 
        f.R(x0-1,y1+1,x0-1,y1+4,'14141c'); f.R(x0+6,y1+1,x0+6,y1+4,'14141c'); f.R(x0,y1+5,x0+5,y1+5,'14141c')
    if letrero:
        w=f.ancho(letrero,L3)+4; x=round(cx-w/2); y=RO[0]+1; f.R(x,y,x+w,y+8,'14141c'); f.R(x+1,y+1,x+w-1,y+7,'fff6cf'); f.txt(letrero,x+3,y+2,'1c1e24',None,L3); f.LUZ|={(p,q) for p in range(x+1,x+w) for q in range(y+1,y+8)}
    f.suelo=(a,b); return f
# ---------------- buses
def bus_lado(k1,k2,giro=0,dos=0,nombre='',L=136,seed=9,izq=0):
    k=PAL[k1]; z=PAL[k2]; H=62 if dos else 48; f=Fa(L,H+14,seed); b=H; t0=5
    M=[(4,t0+3),(8,t0),(L-12,t0),(L-6,t0+4),(L-3,b-14),(L-3,b),(3,b),(3,t0+5)]
    poli(f,M,lambda x,y:ramp(k,.04+.34*(y-t0)/(b-t0)+.12*x/L+r(.01)))
    f.R(10,t0-3,L-16,t0-1,k[0]); f.R(8,t0-1,L-13,t0-1,k[1]); f.R(30,t0-5,56,t0-3,PL[1]); f.R(30,t0-5,56,t0-5,'ffffff'); f.R(30,t0-3,56,t0-3,PL[3])
    MM=masc(f,M)
    for y in range(t0,b+1):                                        # franjas curvas de color
        for x in range(L):
            if MM[x,y]:
                s=(b-4)-(x/L)**1.9*(b-t0)*.78
                if y>s: f.px(x,y,ramp(z,.18+.35*(y-t0)/(b-t0)+.12*x/L+(.0 if y>s+2 else -.18)))
                elif y>s-3: f.px(x,y,ramp(k,.0))
    filas=((t0+4,t0+15),(t0+25,t0+36)) if dos else ((t0+5,t0+19),)
    for i,(y0,y1) in enumerate(filas):
        x1=L-22; f.R(8,y0-1,x1+1,y1+1,NG[3]); vid(f,[(9,y0),(x1,y0),(x1,y1),(9,y1)],9,x1,y0,y1)
        for x in range(9+17,x1,17): f.R(x,y0,x+1,y1,NG[3])
        if i==0: G_=['artesana','mesero_barba','optica_ximena','garzon_joven','recepcionista','banquera_nelda','acomodador','guia_museo','garzona','garzona_trenza','barman','banquera_ruth','banquero_ivan','banquero_osvaldo']; random.seed(len(nombre)*7+3); random.shuffle(G_)
        for j,x in enumerate(range(9,x1-8,17)):                     # pasajeros: gente de verdad, sentada mirando por la ventana
            if random.random()<.7: asoma(f,G_[(i*7+j)%14],x+(9 if j else 8),y0+(1 if dos else 2),y1,24,x+1,x+16)
    if dos: vid(f,[(L-20,t0+3),(L-10,t0+3),(L-6,t0+17),(L-20,t0+17)],L-20,L-5,t0+3,t0+17)
    y0,y1=(t0+24,b-14) if dos else (t0+5,b-14)
    vid(f,[(L-18,y0),(L-7,y0),(L-4,y1),(L-18,y1)],L-18,L-4,y0,y1); f.R(L-19,y0,L-19,b-2,NG[2])
    f.R(L-33,b-26,L-21,b-2,NG[2]); vid(f,[(L-32,b-25),(L-22,b-25),(L-22,b-4),(L-32,b-4)],L-32,L-22,b-25,b-4); f.R(L-27,b-25,L-27,b-4,NG[1])
    for x in range(22,L-40,24): 
        for y in range(b-11,b-2): f.mul(x,y,.8)
        f.R(x+9,b-6,x+13,b-6,PL[1])
    if izq: espejo(f)
    if nombre: w=f.ancho(nombre,L5); f.txt(nombre,L-14-w if izq else 14,(t0+17 if dos else t0+22),'ffffff' if k1!='blanco' else z[2],z[4] if k1!='blanco' else None,L5)
    if izq: espejo(f)
    f.R(L-7,b-9,L-3,b-5,'fff6cf'); f.R(L-7,b-9,L-3,b-9,'ffffff'); f.R(3,b-12,4,b-5,'e8302a'); f.LUZ|={(x,y) for x in range(L-7,L-2) for y in range(b-9,b-4)}|{(x,y) for x in(3,4) for y in range(b-12,b-4)}
    f.R(3,b-1,L-4,b,NG[2]); f.R(3,b-2,L-4,b-2,NG[0])
    f.R(L-6,t0+(20 if dos else 6),L-1,t0+(21 if dos else 7),NG[1]); f.R(L-3,t0+(21 if dos else 7),L-1,t0+(28 if dos else 13),NG[2])
    W=(24,39,L-42) if dos else (26,L-42)
    for w in W: paso(f,w,b+1,9)
    contorno(f)
    for w in W: rueda(f,w,b+1,7.4,giro,.6)
    if izq: espejo(f)
    f.suelo=(3,L-4); return f
def bus_eje(k1,k2,frente=1,dos=0,letra='',seed=10,giro=0):
    k=PAL[k1]; z=PAL[k2]; W=50; techo=56; cara=46 if dos else 34; f=Fa(W,techo+cara+16,seed); a,b=4,W-5; y0=3; ym=y0+techo; y1=ym+cara; cx=(a+b)/2
    lat=lambda x:.16*abs((x-cx)/21)**4+.05*(x-cx)/21
    for y in range(y0,ym):
        q=2 if y<y0+2 else 0
        for x in range(a+q,b-q+1):
            t=.03+lat(x)+(.10 if (y-y0)%14==0 else 0)+r(.01); f.px(x,y,ramp(k,t)); 
            if abs(x-cx-6*math.sin(y/14))>12 and abs(x-cx-6*math.sin(y/14))<16: f.px(x,y,ramp(z,t+.1))
    for yy,h in((y0+8,12),(y0+34,8)):                             # aire y escotilla
        f.R(15,yy,34,yy+h,PL[4]); f.G(16,yy+1,33,yy+h-1,PL,.05,.3,.3); [f.R(18,q,31,q,PL[3]) for q in range(yy+3,yy+h-1,3)]
        for x in range(16,36): f.mul(x,yy+h+1,.8)
    for y in range(ym,y1+1):
        for x in range(a,b+1): f.px(x,y,ramp(k if y<y1-12 else z,.16+.35*(y-ym)/cara+lat(x)))
    f.R(a,ym,b,ym,k[0]); f.R(a,ym+1,b,ym+1,k[3])
    def cristal(p,q): f.R(a+2,p-1,b-2,q+1,NG[3]); vid(f,[(a+3,p),(b-3,p),(b-3,q),(a+3,q)],a+3,b-3,p,q)
    if frente:
        if dos: cristal(ym+3,ym+14); cristal(ym+22,ym+33); ly=ym+16
        else: cristal(ym+9,ym+22); ly=ym+2
        w=f.ancho(letra,L3); f.R(round(cx-w/2)-2,ly,round(cx+w/2)+2,ly+6,NG[4]); f.txt(letra,round(cx-w/2)+1,ly+1,'ffb03a',None,L3); f.LUZ|={(x,y) for x in range(round(cx-w/2)-2,round(cx+w/2)+3) for y in range(ly,ly+7)}
        for x0 in(12,30): 
            for i in range(9): f.px(x0+i,(ym+33 if dos else ym+22)-i//2,NG[4])
        for x0 in(a+1,b-8): f.R(x0,y1-9,x0+7,y1-5,'fffbe6'); f.R(x0,y1-9,x0+7,y1-9,'ffffff'); f.LUZ|={(p,q) for p in range(x0,x0+8) for q in range(y1-9,y1-4)}
        f.R(a+12,y1-8,b-12,y1-5,NG[2]); [f.R(x,y1-8,x,y1-5,PL[2]) for x in range(a+13,b-11,3)]
        for s,x in((-1,a),(1,b)): f.R(min(x,x+s*3),ym+(17 if dos else 9),max(x,x+s*3),ym+(18 if dos else 10),NG[1]); f.R(min(x+s*2,x+s*3),ym+(18 if dos else 10),max(x+s*2,x+s*3),ym+(27 if dos else 18),NG[2])
    else:
        cristal(ym+4,ym+(14 if dos else 13)); f.R(a+8,y1-18,b-8,y1-12,z[3]); [f.R(a+9,q,b-9,q,z[4]) for q in range(y1-17,y1-12,2)]
        for x0 in(a+1,b-4): f.R(x0,y1-20,x0+3,y1-6,'e8302a'); f.R(x0,y1-20,x0+3,y1-18,'ff9a3a'); f.R(x0,y1-8,x0+3,y1-6,'fff0e0'); f.LUZ|={(p,q) for p in range(x0,x0+4) for q in range(y1-20,y1-5)}
        if dos: w=f.ancho(letra,L3); f.txt(letra,round(cx-w/2)+1,ym+18,'ffffff',z[4],L3)
    f.R(a,y1-3,b,y1,NG[1]); f.R(a,y1-3,b,y1-3,NG[0]); f.R(19,y1-4,30,y1,'fffdf4'); f.R(20,y1-3,29,y1-1,'8f9aa3'); [f.px(x,y1-2,'2a2d34') for x in range(21,30,2)]
    contorno(f)
    for x0 in(a+2,b-9):
        for q in range(5): f.R(x0,y1+1+q,x0+7,y1+1+q,NG[2 if (q+giro)%2 else 3])
        f.R(x0-1,y1+1,x0-1,y1+5,'14141c'); f.R(x0+8,y1+1,x0+8,y1+5,'14141c'); f.R(x0,y1+6,x0+7,y1+6,'14141c')
    f.suelo=(a,b); return f
if __name__=='__main__':
    V=[lado(SED,'amarillo',0,'COLECTIVO'),eje('amarillo',letrero='12'),eje('amarillo',frente=0,letrero='12'),lado(SED,'blanco'),eje('blanco'),eje('blanco',frente=0),lado(HAT,'rojo'),eje('rojo',34),eje('rojo',34,frente=0),lado(CAM,'azul'),eje('azul',38,(10,4,11,8,9,9),1,None,1),eje('azul',38,(8,3,12,7,16,9),0,None,1),
       bus_lado('rojo','blanco',0,0,'MICRO CENTRO'),bus_eje('rojo','blanco',1,0,'CENTRO'),bus_eje('rojo','blanco',0),bus_lado('lila','azul',0,1,'ÚLTIMO ASIENTO',156),bus_eje('lila','azul',1,1,'LA SERENA'),bus_eje('lila','azul',0,1,'')]
    Z=4; S=Image.new('RGB',(1500,1560),(74,78,84)); pos=[]; x=y=10; fila=0
    for i,f in enumerate(V):
        g=f.im.resize((f.W*Z,f.H*Z),0)
        if x+g.width>1490: x=10; y+=fila+14; fila=0
        S.paste(g,(x,y),g); x+=g.width+20; fila=max(fila,g.height)
    S.crop((0,0,1500,y+fila+10)).save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/autos.png'); print(y+fila)
