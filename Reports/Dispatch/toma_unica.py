# Pasa una grabacion del juego (cuadros + audio) a un video de una sola toma.
# uso: toma_unica.py CARPETA INICIO SALIDA.mp4 [cancion.mp3 [volumen]]
import glob,re,sys,os,subprocess
D,I,S=sys.argv[1],float(sys.argv[2]),sys.argv[3]; C=sys.argv[4] if len(sys.argv)>4 else None; V=sys.argv[5] if len(sys.argv)>5 else '.35'
FF=os.path.abspath('video de introduccion/motor_video/.venv/Lib/site-packages/imageio_ffmpeg/binaries/ffmpeg-win-x86_64-v9.0.2.exe')
fs=sorted(glob.glob(D+'/video/f_*.jpg')); p=[(f,int(re.search(r'f_(\d+)',f)[1])/1000) for f in fs]; p=[x for x in p if x[1]>=I]
with open(D+'/lista.txt','w') as o:
    for (f,t),(g,u) in zip(p,p[1:]+[(None,p[-1][1]+.033)]): o.write(f"file 'video/{os.path.basename(f)}'\nduration {u-t:.4f}\n")
L=p[-1][1]-p[0][1]
cmd=[FF,'-v','error','-y','-f','concat','-safe','0','-i',D+'/lista.txt','-ss',str(I),'-i',D+'/video/audio.wav']
if C: cmd+=['-stream_loop','-1','-i',C,'-filter_complex',f'[2:a]aresample=48000,volume={V},afade=t=out:st={L-2.5:.2f}:d=2.5[m];[1:a][m]amix=inputs=2:duration=first:normalize=0,alimiter=limit=0.95[a]','-map','0:v','-map','[a]']
else: cmd+=['-map','0:v','-map','1:a']
cmd+=['-vf','vflip,scale=1920:1080:in_range=full:out_range=tv,format=yuv420p','-t',f'{L:.2f}','-r','30','-c:v','libx264','-preset','medium','-profile:v','high','-level','4.1','-crf','23','-maxrate','5M','-bufsize','10M','-c:a','aac','-b:a','160k','-ar','48000','-movflags','+faststart',S]
subprocess.run(cmd,check=True); print(S,round(L,1),'s',os.path.getsize(S)//1000000,'MB')
