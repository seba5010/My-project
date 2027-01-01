# Base de los escenarios nuevos: lienzo 534x254 (pixel de 3), piso desde y=154.
import sys; sys.path[:0]=['Reports/Dispatch/arte/fachadas','Reports/Dispatch/arte/interiores','Reports/Dispatch/arte/plaza']
from piezas_plaza import *
import numpy as np
AN,AL,PI=534,254,154; OUT='Reports/Dispatch/arte/escenarios/nuevos/'
def luz(f,cx,cy,rx,ry,col,k=.5,p=1.6):                            # resplandor suave en escalones
    for y in range(max(0,int(cy-ry)),min(AL,int(cy+ry)+1)):
        for x in range(max(0,int(cx-rx)),min(AN,int(cx+rx)+1)):
            d=math.hypot((x-cx)/rx,(y-cy)/ry)
            if d<1: t=round((1-d)**p*k*9+((x+y)%2)*.4)/9; q=f.P[x,y]; f.P[x,y]=tuple(min(255,round(a+(b-a*.35)*t)) for a,b in zip(q[:3],col))+(255,)
def tinte(f,fn):
    for y in range(AL):
        for x in range(AN): m=fn(x,y); q=f.P[x,y]; f.P[x,y]=tuple(max(0,min(255,round(a*b))) for a,b in zip(q[:3],m))+(255,)
def pega(f,i,x,y,esc=1,tono=None):                                # x centro, y pie
    if esc!=1: i=i.resize((max(1,round(i.width*esc)),max(1,round(i.height*esc))),Image.LANCZOS); a=np.array(i); a[...,3]=np.where(a[...,3]>110,255,0); i=Image.fromarray(a)
    if tono: a=np.array(i).astype(float); a[...,:3]=np.clip(a[...,:3]*tono,0,255); i=Image.fromarray(a.astype('uint8'))
    x0,y0=round(x-i.width/2),round(y-i.height); f.im.alpha_composite(i.crop((max(0,-x0),max(0,-y0),min(i.width,AN-x0),min(i.height,AL-y0))),(max(0,x0),max(0,y0))); f.P=f.im.load()
def guarda(f,n):
    i=Image.new('RGBA',(AN,AL),(10,10,14,255)); i.alpha_composite(f.im); i=i.resize((1602,762),0).crop((1,1,1601,761)).convert('RGB'); i.save(f'{OUT}fondo_{n}.png'); i.save(f'Reports/QA_Capturas/escenario_{n}.png'); print(n,len(set(i.get_flattened_data())),'colores')
