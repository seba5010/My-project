"""Animación de dos chefs mostrando todos sus movimientos, por turnos. Uso: muestra_dos.py idA idB SALIDA.mp4"""
import sys, os, math, subprocess
from PIL import Image, ImageDraw, ImageFont
A,B,SAL=sys.argv[1:4]; FPS=30; W,H=1280,720; S=1.25; PISO=655
FF=os.path.abspath('video de introduccion/motor_video/.venv/Lib/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe')
def hoja(i):
    h=Image.open(f'Assets/_Projet/Resources/Characters/Pelea/{i}_negro.png').convert('RGBA'); n=int(320*S)
    return [h.crop((k%4*320,k//4*320,k%4*320+320,k//4*320+320)).resize((n,n),Image.NEAREST) for k in range(24)]
DA=hoja(A); DB=[f.transpose(Image.FLIP_LEFT_RIGHT) for f in hoja(B)]
fondo=Image.open('Assets/_Projet/Resources/UI/VS/fondo_plaza.png').convert('RGB'); e=max(W/fondo.width,H/fondo.height); fondo=fondo.resize((round(fondo.width*e),round(fondo.height*e)),Image.NEAREST)
fondo=fondo.crop(((fondo.width-W)//2,fondo.height-H,(fondo.width-W)//2+W,fondo.height)); fondo=Image.blend(fondo,Image.new('RGB',(W,H),(20,22,34)),.18)
fx=[Image.open(f'Assets/_Projet/Resources/UI/VS/{n}.png').convert('RGBA') for n in ('fx_golpe','fx_bloqueo')]; fx=[[f.crop((i*f.height,0,(i+1)*f.height,f.height)).resize((170,170),Image.NEAREST) for i in range(f.width//f.height)] for f in fx]
F1=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',46); F2=ImageFont.truetype('C:/Windows/Fonts/arialbd.ttf',34)
nom=lambda i:i.replace('_',' ').upper()
# nombre, cuadros, duración, avance hacia el rival, salto, reacción (cuadro), fx, cuándo pega
M=[('EN GUARDIA',[0],.9,0,0,0,None,0),('CAMINA',[0,4,12,4]*2,1.3,70,0,0,None,0),('AGACHADO',[1],.7,0,0,0,None,0),('PUÑO',[2,3,3,2],.75,150,0,9,0,.4),('PATADA',[4,5,5,4],.8,120,0,9,0,.4),
   ('DEFENSA',[8],.9,0,0,3,1,.35),('SALTO',[6],.8,0,170,0,None,0),('PATADA AÉREA',[7],.85,150,150,9,0,.5),('BARRIDA',[14,15,15,14],.85,110,0,9,0,.4),('GANCHO',[16,17,18,19],.95,165,60,9,0,.5),('REMATE',[21,22,22,20],1.2,130,0,23,0,.45)]
P=subprocess.Popen([FF,'-y','-loglevel','error','-f','rawvideo','-pix_fmt','rgb24','-s',f'{W}x{H}','-r',str(FPS),'-i','-','-c:v','libx264','-crf','18','-pix_fmt','yuv420p','-movflags','+faststart',SAL],stdin=subprocess.PIPE)
prueba=[]
def cuadro(ka,kb,xa,ya,xb,yb,texto,quien,f=None,guarda=False):
    o=fondo.copy(); d=ImageDraw.Draw(o,'RGBA'); n=int(320*S)
    for x,y in ((xa,ya),(xb,yb)): r=95-y*.25; d.ellipse((x-r,PISO-14,x+r,PISO+12),fill=(0,0,0,95))
    par=[(DB[kb],xb,yb),(DA[ka],xa,ya)]
    if quien==1: par.reverse()
    for im,x,y in par: o.paste(im,(round(x-n/2),round(PISO-306*S-y)),im)
    if f is not None: o.paste(f[0],(round(f[1]-85),round(f[2]-85)),f[0])
    for t,x,c,on in ((nom(A),60,(95,190,255),quien==0),(nom(B),W-60,(255,120,110),quien==1)):
        w=d.textlength(t,F1); x0=x if x<W/2 else x-w; d.text((x0,28),t,font=F1,fill=c if on or quien==2 else (170,175,190),stroke_width=4,stroke_fill=(15,16,26))
    w=d.textlength(texto,F1); d.text(((W-w)/2,96),texto,font=F1,fill=(255,220,120),stroke_width=5,stroke_fill=(15,16,26))
    P.stdin.write(o.tobytes())
    if guarda: prueba.append(o.resize((640,360)))
XA,XB=440,840
for nombre,cs,dur,av,sal,rea,ef,pega in M:
    for q in (0,1):
        N=round(dur*FPS); s=1 if q==0 else -1
        for t in range(N):
            u=t/N; k=cs[min(len(cs)-1,int(u*len(cs)))]; ida=math.sin(math.pi*min(1,u*1.0)); dx=av*(ida if nombre!='CAMINA' else ida); y=sal*math.sin(math.pi*u)
            golpe=rea and u>=pega; r=0; rx=ry=0
            if rea:
                if nombre=='DEFENSA': r=[2,3,3,2][min(3,int(u*4))]; rx=-150*ida
                elif golpe: r=rea; v=(u-pega)/(1-pega); rx=(70 if rea!=23 else 130)*math.sin(math.pi*min(1,v*.9+.1)) ; ry=(90*math.sin(math.pi*v) if rea==23 else 0)
            f=None
            if ef is not None and 0<=u-pega<.2: xc=(XA+XB)/2+s*(40 if nombre!='DEFENSA' else -60); f=(fx[ef][min(len(fx[ef])-1,int((u-pega)/.2*len(fx[ef])))],xc,PISO-(210 if nombre!='BARRIDA' else 60))
            if q==0: cuadro(k,r,XA+dx,y,XB+rx,ry,nombre,0,f,t==int(N*.5))
            else: cuadro(r,k,XA-rx,ry,XB-dx,y,nombre,1,f,t==int(N*.5))
        for _ in range(5): cuadro(0,0,XA,0,XB,0,nombre,q)
for q in (0,1):
    for t in range(int(1.4*FPS)):
        y=abs(math.sin(t/7))*12; cuadro(*( (11,10) if q==0 else (10,11)),XA,y if q==0 else 0,XB,y if q else 0,'VICTORIA',q,None,t==20)
P.stdin.close(); P.wait()
c=Image.new('RGB',(640*4,360*((len(prueba)+3)//4)))
for i,p in enumerate(prueba): c.paste(p,(i%4*640,i//4*360))
c.save('Reports/QA_Capturas/muestra_dos_prueba.png'); print('LISTO',os.path.getsize(SAL)//1024,'KB')
