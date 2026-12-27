"""Todas las animaciones de dos personajes en bucle, sin pelear. Uso: muestra_animaciones.py idA idB SALIDA.mp4"""
import sys, os, subprocess
from PIL import Image, ImageDraw, ImageFont
A,B,SAL=sys.argv[1:4]; FPS=30; W,H=1920,1080; SEG=8
FF=os.path.abspath('video de introduccion/motor_video/.venv/Lib/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe')
G='Assets/_Projet/Generated/CharacterSprites/'; f=lambda n:ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',n); F1,F2,F3=f(44),f(36),f(21)
BASE=['Quieto, frente','Camina, frente','Quieto, espalda','Camina, espalda','Quieto, izquierda','Camina, izquierda','Quieto, derecha','Camina, derecha','Cocina, frente','Cocina, espalda','Cocina, izquierda','Cocina, derecha','Piensa','Toma una caja','Lleva un plato','Celebra']
EXT=[f'{v}, {d}' for v in ('Se sienta','Salta','Come','Conversa') for d in ('frente','espalda','izquierda','derecha')]
PEL=[('En guardia',[0]),('Camina',[0,4,12,4]),('Agachado',[1]),('Puño',[0,2,3,2]),('Patada',[0,4,5,4]),('Defensa',[8]),('Salto',[1,6,6,1]),('Patada aérea',[6,7,7,6]),('Barrida',[1,14,15,14]),('Gancho',[16,17,18,19]),('Remate',[21,22,22,20]),('Recibe golpe',[0,9,9,0]),('Sale volando',[9,23,23,10]),('Caído',[10]),('Victoria',[11]),('Giro',[20,21,22,22])]
def hoja(ruta,c):
    h=Image.open(ruta).convert('RGBA'); return [h.crop((k%4*c,k//4*c,k%4*c+c,k//4*c+c)).resize((192,192),Image.NEAREST if c==128 else Image.LANCZOS) for k in range(h.width//c*(h.height//c))]
def pag(i,k):
    if k=='pelea': h=hoja(f'Assets/_Projet/Resources/Characters/Pelea/{i}_negro.png',320); return [(t,[h[c] for c in cs]) for t,cs in PEL]
    if k=='ext': h=hoja(G+f'{i}/Extended/movimientos_extended_reconstructed.png',128); return [(t,h[r*4:r*4+4]) for r,t in enumerate(EXT)]
    h=hoja(G+f'{i}/movimientos_{k}_reconstructed.png',128); return [(t,h[r*4:r*4+4]) for r,t in enumerate(BASE)]
P=subprocess.Popen([FF,'-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r',str(FPS),'-i','-','-c:v','libx264','-crf','17','-pix_fmt','yuv420p','-movflags','+faststart',SAL],stdin=subprocess.PIPE)
hojas=[]
for tit,k in (('ROPA NORMAL','rnormal'),('UNIFORME NEGRO','rnchef'),('UNIFORME BLANCO','rbchef'),('SENTARSE, SALTAR, COMER Y CONVERSAR','ext'),('MOVIMIENTOS DE PELEA','pelea')):
    fondo=Image.new('RGB',(W,H),(38,42,58)); d=ImageDraw.Draw(fondo); w=d.textlength(tit,F1); d.text(((W-w)/2,14),tit,font=F1,fill=(255,220,120))
    datos=[pag(A,k),pag(B,k)]; pos=[]
    for q,(n,c) in enumerate(((A,(95,190,255)),(B,(255,130,115)))):
        x0=q*960; t=n.replace('_',' ').upper(); w=d.textlength(t,F2); d.text((x0+(960-w)/2,68),t,font=F2,fill=c)
        for i,(t,_) in enumerate(datos[q]):
            x=x0+18+i%4*232; y=122+i//4*236; d.rounded_rectangle((x,y,x+226,y+228),12,fill=(58,64,84)); w=d.textlength(t,F3); d.text((x+(226-w)/2,y+200),t,font=F3,fill=(225,228,238)); pos.append((q,i,x+17,y+6))
    ant=None
    for t in range(SEG*FPS):
        c=t//5
        if c!=ant:
            o=fondo.copy(); ant=c
            for q,i,x,y in pos: fr=datos[q][i][1]; im=fr[c%len(fr)]; o.paste(im,(x,y),im)
            b=o.tobytes()
        if t==40: hojas.append(o.resize((960,540)))
        P.stdin.write(b)
P.stdin.close(); P.wait(); c=Image.new('RGB',(1920,1620))
for i,p in enumerate(hojas): c.paste(p,(i%2*960,i//2*540))
c.save('Reports/QA_Capturas/muestra_animaciones_prueba.png'); print('LISTO',os.path.getsize(SAL)//1024,'KB')
