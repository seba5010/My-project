"""Revisa a pie cada interior: entrada libre y salida, pasos y puntos alcanzables. Uso: alcance.py [id ...] (sin id, todos)."""
import json,sys,glob,os,collections
D='Reports/Dispatch/arte/interiores/'; RX,RY,s=9,6,4     # medio cuerpo del jugador a la altura de los pies, en px
def revisa(j):
    R=[(r['x'],r['y'],r['ancho'],r['alto']) for r in j['muros']]
    for m in j['muebles']:
        c=m.get('colisionador')
        if c and c['ancho']>0 and c['alto']>0: R.append((m['x']+c['x'],m['pieY']+c['y'],c['ancho'],c['alto']))
    W,H=int(j['anchoPx'])//s,int(j['altoPx'])//s; b=bytearray(W*H)
    for x,y,w,h in R:
        for gy in range(max(0,int((y-RY)//s)),min(H,int((y+h+RY)//s)+1)):
            for gx in range(max(0,int((x-RX)//s)),min(W,int((x+w+RX)//s)+1)):
                if x-RX<gx*s<x+w+RX and y-RY<gy*s<y+h+RY: b[gy*W+gx]=1
    e=(int(j['entradaX']//s),int(j['entradaY']//s)); mal=[]
    if b[e[1]*W+e[0]]: mal.append('entrada tapada')
    q=collections.deque([e]); v={e}
    while q:
        a,c=q.popleft()
        for n in((a+1,c),(a-1,c),(a,c+1),(a,c-1)):
            if 0<=n[0]<W and 0<=n[1]<H and n not in v and not b[n[1]*W+n[0]]: v.add(n); q.append(n)
    for p in j['puntos']+j.get('pasos',[]):
        if not any((a*s-p['x'])**2+(c*s-p['y'])**2<=p['radio']**2 for a,c in v): mal.append('no se llega a '+p['id'])
    for p in j.get('pasos',[]):
        if (int(p['llegadaX']//s),int(p['llegadaY']//s)) not in v: mal.append('llegada mala '+p['id'])
        if p['destino']!='@volver' and not os.path.exists(D+p['destino']+'.json'): mal.append('destino falta '+p['destino'])
    r=j['salida']
    if r['ancho']>0 and not any(r['x']-RX<=a*s<=r['x']+r['ancho']+RX and r['y']-RY<=c*s<=r['y']+r['alto']+RY for a,c in v): mal.append('no se llega a la salida')
    return mal
if __name__=='__main__':
    n=0
    for f in ([D+i+'.json' for i in sys.argv[1:]] or sorted(glob.glob(D+'*.json'))):
        j=json.load(open(f,encoding='utf-8'))
        if not isinstance(j,dict) or 'muros' not in j: continue
        n+=1; m=revisa(j)
        if m: print(j['id'],m)
    print('revisados',n)
