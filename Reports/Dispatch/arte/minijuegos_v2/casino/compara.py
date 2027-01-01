from motor import *
def fila(ns,z,ruta,W=1500):
    x=y=10; hm=0; T=Image.new('RGBA',(W,2400),(70,40,86,255))
    for n in ns:
        for d in(INT,SAL):
            p=f'{d}casino_peso_perdido_{n}.png'
            if not os.path.exists(p): continue
            i=Image.open(p).convert('RGBA'); i=i.resize((i.width*z,i.height*z),0)
            if x+i.width>W: x=10; y+=hm+10; hm=0
            T.alpha_composite(i,(x,y)); x+=i.width+10; hm=max(hm,i.height)
    T.crop((0,0,W,y+hm+10)).convert('RGB').save(ruta)
if __name__=='__main__': fila(sys.argv[3:],int(sys.argv[1]),sys.argv[2])
