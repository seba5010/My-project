"""Lee las puertas ya horneadas en las 16 secciones y escribe la tabla que usa la guia del mapa.
Correr despues de cada horneado: python Reports/Dispatch/puertas_ciudad.py"""
import re,glob,json,sys
SAL='Assets/_Projet/Resources/Urban/Vicuna2026/puertas_ciudad.json'
cs=open('Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs',encoding='utf-8').read()
poi={b:a for a,b in re.findall(r'\{ "((?:VIC|EXT)-\w+)", \("(\w+)",\s*"[^"]*",',cs)}
out={}
for f in sorted(glob.glob('Assets/_Projet/Scenes/Ciudad/*.unity')):
    d=re.split(r'(?m)^--- !u!(\d+) &(-?\d+).*$',open(f,encoding='utf-8',errors='ignore').read())
    tr={};go={};ps=[]
    for i in range(1,len(d),3):
        k,fid,b=d[i],d[i+1],d[i+2]
        if k in('4','224'):
            p=re.search(r'm_LocalPosition: \{x: ([-\d.e]+), y: ([-\d.e]+)',b)
            tr[fid]=(float(p[1]),float(p[2]),re.search(r'm_Father: \{fileID: (-?\d+)',b)[1])
            go[re.search(r'm_GameObject: \{fileID: (-?\d+)',b)[1]]=fid
        elif k=='114' and 'ShopDoorTrigger' in b and 'returnOffset' in b:
            r=re.search(r'returnOffset: \{x: ([-\d.e]+), y: ([-\d.e]+)',b)
            ps.append((re.search(r'm_GameObject: \{fileID: (-?\d+)',b)[1],re.search(r'shopID: (.*)',b)[1].strip(),float(r[1]),float(r[2])))
    def mundo(q):
        x=y=0
        while q in tr: x+=tr[q][0];y+=tr[q][1];q=tr[q][2]
        return x,y
    for g,s,rx,ry in ps:
        q=go[g];px,py=mundo(q);bx,by=mundo(tr[q][2]) if tr[q][2] in tr else (px,py)
        i=poi.get(s)
        if i is None: continue
        if i in out: sys.exit('puerta repetida '+s)
        out[i]=dict(id=i,interior=s,puertaX=round(px,2),puertaY=round(py,2),frenteX=round(bx+rx,2),frenteY=round(by+ry,2))
falta=sorted(set(poi.values())-set(out))
json.dump(dict(puertas=[out[k] for k in sorted(out)]),open(SAL,'w',encoding='utf-8',newline='\n'),ensure_ascii=False,indent=1)
print(len(out),'puertas; sin puerta en las secciones:',falta or 'ninguna')
if falta: sys.exit(1)
