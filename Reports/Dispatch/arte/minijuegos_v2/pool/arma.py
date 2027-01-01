# Arma la sala del pool con su json. uso: arma(carpeta_piezas) -> imagen; las piezas que falten salen de Assets
import json,os
from PIL import Image
AS='Assets/_Projet/Resources/Interiores/'; SAL='Reports/Dispatch/arte/minijuegos_v2/pool/salida/Interiores/'
def pieza(n,car):
    p=car+n+'.png'
    return Image.open(p if os.path.exists(p) else AS+n+'.png').convert('RGBA')
def arma(car):
    J=json.load(open(AS+'pool_taco.json',encoding='utf-8')); H=J['altoPx']; im=pieza('pool_taco_fondo',car).copy()
    for m in sorted(J['muebles'],key=lambda m:-m['pieY']):
        s=pieza(m['sprite'].split('/')[1],car); im.alpha_composite(s,(int(m['x']),int(H-m['pieY']+m['desdePieSprite']-s.height)))
    return im
