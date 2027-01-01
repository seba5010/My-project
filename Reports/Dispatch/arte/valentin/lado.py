# pone a Valentin al lado de Belial y Alex, cuadros tal como los usa el juego. Uso: lado.py hoja_valentin salida
import sys; from PIL import Image, ImageDraw
G='Assets/_Projet/Generated/CharacterSprites/'; R=[('Belial (juego)',G+'belial/movimientos_%s_reconstructed.png'),('Alex (juego)',G+'alex/movimientos_%s_reconstructed.png')]
import os; r=sys.argv[3] if len(sys.argv)>3 else 'rnormal'
L=[(n,p%r) for n,p in R if os.path.exists(p%r)]+[(os.path.basename(v)[:28],v) for v in sys.argv[1].split(',')]
C=[(0,0),(1,0),(2,0),(4,0),(5,0),(6,0),(7,0)] if 0 else [(0,0),(0,1),(2,1),(0,2),(0,4),(0,5),(0,6),(0,8),(2,12),(0,15)]
z=3; W=Image.new('RGB',(len(C)*96*z//2*1,len(L)*(128*z//2*1+16)),(108,120,104)); 
W=Image.new('RGB',(150+len(C)*170,len(L)*270),(108,120,104)); d=ImageDraw.Draw(W)
for j,(n,p) in enumerate(L):
    im=Image.open(p).convert('RGBA'); d.text((6,j*270+120),n,fill='white'); print(n,im.size)
    for i,(c,f) in enumerate(C): q=im.crop((c*128,f*128,c*128+128,f*128+128)).resize((256,256),0); W.paste(q,(150+i*170-43,j*270+6),q)
W.save(sys.argv[2])
