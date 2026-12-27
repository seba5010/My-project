"""Pone en el juego los interiores ya dibujados. Uso: instala.py id [id ...]. Se puede repetir: solo reemplaza lo que él mismo instaló."""
import sys,os,shutil,re,uuid,json,glob
D='Reports/Dispatch/arte/interiores/'; I='Assets/_Projet/Resources/Interiores/'; P=I+'Personal/'; BASE=I+'banco_patito_meson.png.meta'
def meta(dst,src):
    if os.path.exists(dst+'.meta'): return
    t=open(src,encoding='utf-8').read(); t=re.sub(r'guid: [0-9a-f]{32}','guid: '+uuid.uuid4().hex,t,1); t=re.sub(r'spriteID: \w+','spriteID: '+uuid.uuid4().hex,t); open(dst+'.meta','w',encoding='utf-8',newline='\n').write(t)
for i in sys.argv[1:]:
    j=json.load(open(f'{D}{i}.json',encoding='utf-8')); usados={i+'_fondo'}|{m['sprite'].split('/')[-1] for m in j['muebles']}
    for u in sorted(usados): shutil.copy(f'{D}{u}.png',I+u+'.png'); meta(I+u+'.png',BASE)
    json.dump(j,open(I+i+'.json','w',encoding='utf-8',newline='\n'),ensure_ascii=False,indent=2); meta(I+i+'.json',I+'banco_patito.json.meta')
    falta=[p['personaje'] for p in j['personas'] if not os.path.exists(P+p['personaje']+'.png')]
    print(i,len(usados),'dibujos','| falta dibujar a:' if falta else '',*falta)
