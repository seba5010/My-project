"""Los movimientos nuevos de pelea, cada uno en bucle y por separado. Uso: muestra_pelea.py SALIDA.mp4 id [id...]"""
import sys, os, subprocess
from PIL import Image, ImageDraw, ImageFont
SAL,*IDS=sys.argv[1:]; FPS=24; W,H=1920,1080; SEG=7; PASO=4
FF=os.path.abspath('video de introduccion/motor_video/.venv/Lib/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe')
f=lambda n:ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',n); F1,F3=f(48),f(28)
PEL=[('En guardia',[0]),('Camina',[0,4,12,4]),('Agachado',[1]),('Salto',[1,6,6,1]),('Puño',[0,2,3,2]),('Patada',[0,4,5,4]),('Patada aérea',[6,7,7,6]),('Barrida',[1,14,15,14]),
     ('Gancho',[16,17,18,19]),('Remate',[21,22,22,20]),('Defensa',[8]),('Recibe golpe',[0,9,9,0]),('Sale volando',[9,23,23,10]),('Caído',[10]),('Victoria',[11])]
P=subprocess.Popen([FF,'-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r',str(FPS),'-i','-','-c:v','libx264','-preset','veryfast','-crf','17','-pix_fmt','yuv420p','-movflags','+faststart',SAL],stdin=subprocess.PIPE)
pr=[]
for n in IDS:
    h=Image.open(f'Assets/_Projet/Resources/Characters/Pelea/{n}_negro.png').convert('RGBA'); c=[h.crop((k%4*320,k//4*320,k%4*320+320,k//4*320+320)) for k in range(24)]
    o=Image.new('RGB',(W,H),(38,42,58)); d=ImageDraw.Draw(o); t=n.replace('_',' ').upper(); d.text(((W-d.textlength(t,F1))/2,8),t,font=F1,fill=(255,220,120)); pos=[]
    for i,(t,_) in enumerate(PEL):
        x=12+i%5*380; y=70+i//5*336; d.rounded_rectangle((x,y,x+372,y+328),14,fill=(58,64,84)); d.text((x+(372-d.textlength(t,F3))/2,y+290),t,font=F3,fill=(230,232,240)); pos.append((x+26,y-20))
    cuadros=[]
    for k in range(4):
        z=o.copy()
        for (x,y),(_,cs) in zip(pos,PEL): im=c[cs[k%len(cs)]]; z.paste(im,(x,y),im)
        cuadros.append(z)
    pr.append(cuadros[2]); b=[z.tobytes() for z in cuadros]
    for t in range(SEG*FPS): P.stdin.write(b[t//PASO%4])
P.stdin.close(); P.wait(); q=Image.new('RGB',(W,H*len(pr)))
for i,z in enumerate(pr): q.paste(z,(0,i*H))
q.save('Reports/QA_Capturas/muestra_pelea_prueba.png'); print('LISTO',os.path.getsize(SAL)//1024,'KB')
