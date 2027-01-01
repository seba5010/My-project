# Exporta las piezas de la plaza con sus horas del dia y el plano con el alto exacto de la base. Uso: exporta_plaza.py [--instala]
import sys,json,os,shutil; sys.path.insert(0,'Reports/Dispatch/arte/plaza')
from piezas_plaza import *
L=O+'listo/'; os.makedirs(L,exist_ok=True); J=json.load(open(O+'plaza_piezas.json')); M={}
for n in Z:
    f,by,col=Z[n](); 
    if n=='farol_alto': [f.LUZ.append((x,y)) if isinstance(f.LUZ,list) else f.LUZ.add((x,y)) for y in range(7,21) for x in range(f.W) if f.P[x,y][3]>200 and f.P[x,y][0]>200 and f.P[x,y][1]>150]
    f.variantes(L+'plaza_'+n); M[n]=dict(ancho=f.W,alto=f.H,base=round((f.H-by)/16,4))
    if n!='farol_alto':
        for s in('_night_lit','_night_unlit'): os.path.exists(L+'plaza_'+n+s+'.png') and os.remove(L+'plaza_'+n+s+'.png')     # solo el farol se enciende
for p in J['piezas']: p['base']=M[p['pieza']]['base']
J['pileta']['base']=0; json.dump(J,open(O+'plaza_piezas_final.json','w'),indent=1)
if '--instala' in sys.argv:
    A='Assets/_Projet/Art/Environment/PlazaNueva/'; os.makedirs(A,exist_ok=True); n=0
    for q in os.listdir(L): shutil.copy(L+q,A+q); n+=1
    shutil.copy(O+'plaza_piezas_final.json','Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/plaza_piezas_nuevas.json'); print('instaladas',n)
H=Image.new('RGB',(1200,330),(40,52,44)); x=8
for v in('','_dawn','_sunset','_night_lit'):
    for n in('farol_alto','jacaranda_a','banca_sur'):
        q=L+'plaza_'+n+v+'.png'; q=q if os.path.exists(q) else L+'plaza_'+n+'_night.png'; i=Image.open(q); H.paste(i,(x,320-i.height),i); x+=i.width-14
H.save('Reports/QA_Capturas/plaza_horas.png')
