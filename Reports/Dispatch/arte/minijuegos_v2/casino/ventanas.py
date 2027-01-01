# Montajes de las ventanas a 1920x1080 para juzgar los paneles nuevos (muestras: no son capturas del juego).
from motor import *
BT=RES+'UI/Buttons/ui_button_%s_9slice.png'; FT=RES+'Fonts/Fredoka-Bold.ttf'
def nueve(i,w,h,b,e):                                            # estira en 9 partes; e = unidades por pixel, b = (izq,abajo,der,arriba)
    L_,B,R_,T=b; W,H=i.size; xs=[0,L_,W-R_,W]; ys=[0,T,H-B,H]; X=[0,round(L_*e),w-round(R_*e),w]; Y=[0,round(T*e),h-round(B*e),h]; o=Image.new('RGBA',(w,h),(0,0,0,0))
    for a in range(3):
        for c in range(3):
            if X[a+1]>X[a] and Y[c+1]>Y[c] and xs[a+1]>xs[a] and ys[c+1]>ys[c]: o.paste(i.crop((xs[a],ys[c],xs[a+1],ys[c+1])).resize((X[a+1]-X[a],Y[c+1]-Y[c]),0),(X[a],Y[c]))
    return o
S=lambda n:Image.open(SAL+n+'.png').convert('RGBA')
class V:
    def __init__(s,fondo): s.T=fondo.convert('RGBA').resize((1920,1080),0)
    def im(s,i,x,y): s.T.alpha_composite(i,(round(960+x-i.width/2),round(540-y-i.height/2)))
    def p(s,n,x,y,w,h,b): s.im(nueve(S(n),w,h,b,3),x,y)
    def t(s,t,x,y,z,k,an='mm'):
        F=ImageFont.truetype(FT,z); d=ImageDraw.Draw(s.T); d.text((960+x,540-y),t,font=F,fill=k,anchor=an)
    def b(s,t,e,x,y,w,h): i=Image.open(BT%e).convert('RGBA'); s.im(nueve(i,w,h,(14,)*4,min(3.125,h*.45/14)),x,y); s.t(t,x,y+2,24,(255,255,255))
def junta():
    v=V(Image.open(RES+'UI/Casino/fondo_casino.png')); v.p('barra_superior_9slice',0,468,1480,84,(46,14,46,13)); v.t('Tu plata: $243.000',-420,468,28,(255,246,226)); v.t('Hoy: +$19.000',60,468,26,(140,240,120))
    v.p('marco_tablero_9slice',-280,-34,828,828,(54,)*4); rec=['rec_completo_italiano','rec_mote_huesillos','rec_te','rec_ensalada_chilena','rec_leche_asada','rec_humitas','44_frenchfries']; import random; R=random.Random(3); c0=np.array(S('casilla_junta')).astype(float)
    for x in range(7):
        for y in range(7):
            k=(1,.92,.74) if (x+y)%2==0 else (.95,.79,.56); c=c0.copy(); c[...,:3]*=k; X,Y=-280+(x-3)*98,-34+(y-3)*98; v.im(Image.fromarray(c.astype('uint8')).resize((93,93),0),X,Y); g=comida(rec[R.randint(0,6)]); e=84/max(g.size); v.im(g.resize((round(g.width*e),round(g.height*e)),0),X,Y)
    i=S('remate_tablero'); v.im(i.resize((i.width*3,i.height*3),0),-280,-34+414+6)
    v.p('panel_casino_9slice',460,-46,640,800,(54,)*4); D_=(66,38,22); Y=-34; i=S('remate_panel_casino'); v.im(i.resize((i.width*3,i.height*3),0),460,Y+388+15)
    v.t('JUNTA Y GANA',460,Y+305,38,D_); v.t('Puntos: 3.120',460,Y+235,36,(120,64,34)); v.t('Jugadas: 11',460,Y+185,28,D_); v.p('surco_9slice',460,Y+115,520,42,(14,6,14,6)); b=Image.new('RGBA',(230,16),(72,173,64,255)); v.im(b,460-125,Y+115)
    for q,(a,b) in enumerate((('2800','$1.000'),('3800','$2.000'),('5000','$4.000'),('6500','$8.000'))): v.t(f'{a} pts  ->  {b}',460,Y+48-q*42,24,D_)
    v.t('Modo práctica gratis (sin premio).',460,Y-135,22,(190,60,50)); v.b('JUGAR $2.000 (3 hoy)','success',460,Y-225,420,74); v.b('PRACTICAR GRATIS','primary',460,Y-310,420,68); v.b('X','danger',900,480,64,64); return v.T
def tacos():
    A=Image.open('Reports/QA_Capturas/interiores/38_cachivache.png').convert('RGBA'); A=A.resize((1920,round(A.height*1920/A.width)),0).crop((0,0,1920,1080)); A=Image.blend(A,Image.new('RGBA',A.size,(0,0,0,255)),.72); v=V(A)
    v.p('panel_pool_9slice',0,-20,1130,806,(54,)*4); i=S('remate_panel_pool'); v.im(i.resize((i.width*3,i.height*3),0),0,-20+403+18); D_=(66,38,22); v.t('TACOS DE POOL - EL CACHIVACHE',0,318,38,D_); v.t('Los tres juegan igual: solo cambia el dibujo y te ahorran el arriendo.',0,270,20,(110,72,44)); v.t('Tu plata: $243.000',0,218,24,D_)
    for q,(t,f) in enumerate((('Taco de Pino - $25.000','pino'),('Taco de Lenga - $60.000','lenga'),('Taco del Maestro - $150.000','maestro'))):
        y=96-q*156; v.p('caja_madera_9slice',0,y,1010,138,(22,)*4); v.t(t,-450,y+30,26,(255,246,226),'lm'); i=Image.open(RES+f'UI/Pool/pool_taco_{f}.png').convert('RGBA'); v.im(i.resize((i.width*2,i.height*2),0),-225,y-22); v.b('COMPRAR','success',370,y,220,62)
    v.b('X','danger',900,480,64,64); return v.T
if __name__=='__main__': junta().convert('RGB').save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/v1.png'); tacos().convert('RGB').save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/v2.png')
