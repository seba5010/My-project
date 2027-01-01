#!/bin/bash
# Render 720p, compresion para entrega y lamina (un cuadro por segundo, a mitad de cada golpe)
cd "$(dirname "$0")"; F=/d/herramientas/pylibs/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe; S="$1"
bash hf.sh -7 render -f 30 -q delivery --crf 18 --quiet -o "$(pwd -W)/renders/intro_720_maestra.mp4" || exit 1
O="../../Reports/QA_Capturas/Intro nueva.mp4"; M=renders/intro_720_maestra.mp4
V="-c:v libx264 -preset veryslow -tune animation -b:v 2850k -maxrate 6500k -bufsize 9000k -pix_fmt yuv420p -profile:v high -r 30"
$F -v error -y -i $M $V -pass 1 -passlogfile "$S/p" -an -f null -
$F -v error -y -i $M $V -pass 2 -passlogfile "$S/p" -c:a aac -b:a 160k -ar 44100 -movflags +faststart "$O"
mkdir -p "$S/lam"; $F -v error -y -i "$O" -vf "select='eq(mod(n,30),24)'" -fps_mode vfr "$S/lam/%02d.png"
/d/Python310/python.exe - "$S" <<'E'
import glob,sys
from PIL import Image,ImageDraw,ImageFont
fs=sorted(glob.glob(sys.argv[1]+'/lam/*.png'));c=4;w,h=640,360;r=(len(fs)+c-1)//c
im=Image.new('RGB',(c*w,r*(h+26)),(24,20,18));d=ImageDraw.Draw(im);ft=ImageFont.truetype('arial.ttf',18)
for i,f in enumerate(fs):
    x,y=i%c*w,i//c*(h+26);im.paste(Image.open(f).convert('RGB').resize((w-4,h-4),1),(x+2,y+26));d.text((x+8,y+3),f'{i+.8:.1f} s'.replace('.',','),font=ft,fill=(255,225,160))
im.save('../../Reports/QA_Capturas/intro_nueva_lamina.png');print(len(fs),im.size)
E
