# Medidas de la maquina Super Pichanga y de la mesa de pool. De aqui salen el dibujo y los .json que lee el juego.
import json,math,os
S='Reports/Dispatch/arte/casino2/salida/'; os.makedirs(S,exist_ok=True)
def arco(n=28): return [[round(135-121*math.cos(math.pi*i/n),2),round(90-76*math.sin(math.pi*i/n),2)] for i in range(n+1)]
filas=[(98,(52,100,148,196)),(126,(30,76,172,218)),(154,(52,100,148,196)),(182,(30,76,124,172,218)),(210,(76,124,172))]
hoyos=[]; [hoyos.append(dict(n=len(hoyos)+1,x=x,y=y,r=7)) for y,xs in filas for x in xs]
clavos=[dict(x=h['x']+d,y=h['y']-13,r=1.8) for h in hoyos for d in(-12,12)]; v={(c['x'],c['y']) for c in clavos}; clavos=[dict(x=a,y=b,r=1.8) for a,b in sorted(v,key=lambda q:(q[1],q[0])) if 20<a<229 and math.hypot(a-124,b-126)>15]
PIN=dict(ancho=270,alto=300,radioBola=5,muros=[dict(puntos=[[14,286]]+arco()+[[256,286]]),dict(puntos=[[234,286],[234,84]]),dict(puntos=[[14,226],[92,268]]),dict(puntos=[[234,226],[156,268]])],
    compuerta=dict(x1=234,y1=84,x2=256,y2=74),hoyos=hoyos,clavos=clavos,rebotes=[dict(x=124,y=126,r=10),dict(x=86,y=60,r=9),dict(x=162,y=60,r=9)],
    paletas=[dict(x=92,y=268,largo=25,lado=1),dict(x=156,y=268,largo=25,lado=-1)],salida=dict(x=245,y=272),desagueY=291)
POOL=dict(ancho=640,alto=320,x0=56,y0=52,x1=584,y1=268,radioBola=8,radioTronera=15,troneras=[[51,47],[320,42],[589,47],[51,273],[320,278],[589,273]],cabeceraX=188,pieX=452,centroY=160)
def guarda(): json.dump(PIN,open(S+'pinball_mesa.json','w'),indent=1); json.dump(POOL,open(S+'pool_mesa.json','w'),indent=1); print(len(hoyos),'hoyos',len(clavos),'clavos')
if __name__=='__main__': guarda()
