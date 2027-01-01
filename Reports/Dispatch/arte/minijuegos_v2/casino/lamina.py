# Sala armada con el json del juego y lamina de antes y despues.
from motor import *
import json
from pichanga import muestra, UI
import ventanas
J=json.load(open(INT+'casino_peso_perdido.json',encoding='utf-8'))
def sala(nuevo):
    def G(n): n=n.split('/')[-1]+'.png'; return Image.open(SAL+n if nuevo and os.path.exists(SAL+n) else INT+n).convert('RGBA')
    T=G(J['fondo']); H=J['altoPx']; Q=[(m['pieY'],G(m['sprite']),m['x'],m['pieY']-m['desdePieSprite']) for m in J['muebles']]
    for p in J['personas']: i=Image.open(f"Reports/Dispatch/arte/personal/listo/{p['personaje']}.png").convert('RGBA').crop((0,0,128,128)).resize((40,40),Image.LANCZOS); Q.append((p['pieY'],i,p['x']-20,p['pieY']-1))
    for _,i,x,b in sorted(Q,key=lambda q:-q[0]): y=H-b-i.height; sx,sy=max(0,-x),max(0,-y); T.alpha_composite(i.crop((sx,sy,i.width,i.height)),(max(0,x),max(0,y)))
    return T
def lamina():
    W=1300; M=30; A=W*2+M*3; F=ImageFont.truetype(RES+'Fonts/Fredoka-Bold.ttf',46); f2=ImageFont.truetype(RES+'Fonts/Fredoka-Bold.ttf',26); filas=[]
    R=lambda i:i.convert('RGB').resize((W,round(i.height*W/i.width)),0 if W%i.width==0 else Image.LANCZOS)
    C='Reports/QA_Capturas/ciudad_letreros/int_01_casino_peso_perdido_'; filas.append(('SALA DEL CASINO',R(sala(0).resize((2816,2240),0)),R(sala(1).resize((2816,2240),0)),'Armada con las posiciones del juego'))
    for t,c0,n in(('CAJA, BARRA Y JUNTA Y GANA, DE CERCA',(20,60,346,250),''),('BARRA Y MÁQUINAS, DE CERCA',(420,60,704,250),''),('PICHANGAS Y POSTES, DE CERCA',(90,320,374,480),''),('MESA Y SILLONES, DE CERCA',(400,330,684,490),'')): filas.append((t,*[R(sala(k).crop(c0).resize(((c0[2]-c0[0])*6,(c0[3]-c0[1])*6),0)) for k in(0,1)],n))
    filas.append(('VENTANA JUNTA Y GANA',R(Image.open(C+'junta_gana.png')),R(ventanas.junta()),'Después: montaje; el marco grande y los remates piden un ajuste de código'))
    filas.append(('PANEL DE LA TIENDA DE TACOS',R(Image.open('Reports/QA_Capturas/ciudad_letreros/int_02_tienda_cachivache_tienda_tacos.png')),R(ventanas.tacos()),'Después: montaje'))
    filas.append(('SÚPER PICHANGA',R(muestra('no/').resize((1920,1080),0)),R(muestra(SAL).resize((1920,1080),0)),'Mismos hoyos, clavos, ruleta y botones, en el mismo lugar'))
    H=sum(max(a.height,b.height)+110 for _,a,b,_ in filas)+110; T=Image.new('RGB',(A,H),(26,20,30)); d=ImageDraw.Draw(T); y=20; d.text((M,y),'ANTES',font=F,fill=(255,150,130)); d.text((W+2*M,y),'DESPUÉS',font=F,fill=(140,240,150)); y+=70
    for t,a,b,n in filas: d.text((M,y+10),t,font=F,fill=(255,216,110)); d.text((W+2*M,y+26),n,font=f2,fill=(200,190,210)); y+=74; T.paste(a,(M,y)); T.paste(b,(W+2*M,y)); y+=max(a.height,b.height)+36
    T.save('Reports/QA_Capturas/minijuegos_v2/ANTES_Y_DESPUES_CASINO.png'); print(T.size)
if __name__=='__main__': sala(1).resize((1408,1120),0).convert('RGB').save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/desp.png'); sala(1).crop((0,60,352,250)).resize((1760,950),0).convert('RGB').save('C:/Users/seba5/AppData/Local/Temp/claude/s/974752538324/scratchpad/z1.png'); lamina()
