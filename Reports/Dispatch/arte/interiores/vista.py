# Vista de los cerros para los locales con terraza: la misma del cerro de la Virgen (aprobada por el dueño).
from salon import *
def vista(f,base,x0=106):                                        # misma vista de dia del cerro de la Virgen: cordones con quebradas, pueblo, iglesia y torre
    E='Reports/Dispatch/arte/escenarios/cerro_v3/'; BY=[[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]; Q=['2f79c4','3f8fd4','62aee4','8ecbf0','b8e0f2','e6eed8']
    for y in range(base+4):
        for x in range(f.W): t=y/(base-26)*5; k=int(t); f.px(x,y,Q[min(5,k+(1 if (t-k)*16>BY[y%4][x%4] else 0))])
    n=Image.open(E+'fx_nubes_dia.png').convert('RGBA'); n=n.resize((n.width//3,n.height//3),0)
    for i,(cx,cy) in enumerate(((262,-8),(392,-14),(520,0),(150,-14),(588,-20))):
        q=n.crop((i%3*110,0,i%3*110+110,40)).load(); [f.px(cx+a,cy+b,q[a,b][:3]+(255,)) for a in range(110) for b in range(40) if q[a,b][3]>99 and cy+b>=0]
    v=Image.open(E+'dia/fuentes_cerro/01_valle.png').convert('RGB').load()
    for x in range(f.W):
        u=x-x0; u=-u-1 if u<0 else u; u=1067-u if u>533 else u
        for y in range(70,142):
            R,G_,B=v[u,y]
            if R>G_*3+60 and B>G_*3+60: continue
            if y>=103 and B>G_ and B>R*.8 and max(R,G_,B)<130: B*=.82; G_*=1.10
            m=1.0 if y<103 else 1.16; f.px(x,y-142+base+4,tuple(min(255,round(z)) for z in (R*m*.98,G_*m*1.05,B*m*1.02))+(255,))
def baranda(f,x0,x1,y):                                         # baranda de fierro con tensores, como la del mirador
    for x in range(x0,x1): f.px(x,y-14,'4a4e58'); f.px(x,y-13,'2a2d36'); f.px(x,y-7,'3a3e48')
    for x in range(x0+6,x1,38): f.R(x,y-15,x+2,y,'2a2d36'); f.R(x,y-15,x,y,'5e636f')
