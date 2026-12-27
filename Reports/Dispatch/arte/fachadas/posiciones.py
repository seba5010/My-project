# Lista donde esta cada edificio en 05_Vicuna.unity (posicion mundial) y su dibujo.
import re,glob,os
g={};tr={};go_tr={};sp={}
guid={}
for m in glob.glob('Assets/_Projet/**/*.png.meta',recursive=True):
    t=open(m,encoding='utf-8',errors='ignore').read(200); k=re.search(r'guid: (\w+)',t); guid[k[1]]=os.path.basename(m)[:-9] if k else ''
cur=None;kind=None;buf={}
def fin():
    if kind=='1' : g[cur]=buf.get('n')
    elif kind in('4','224'): tr[cur]=(buf.get('go'),buf.get('p'),buf.get('f')); go_tr[buf.get('go')]=cur
    elif kind=='212': sp[buf.get('go')]=buf.get('s')
for l in open('Assets/_Projet/Scenes/05_Vicuna.unity',encoding='utf-8',errors='ignore'):
    if l.startswith('--- !u!'):
        fin(); m=re.match(r'--- !u!(\d+) &(-?\d+)',l); kind,cur=m[1],m[2]; buf={}
    elif kind in('1','4','224','212'):
        if l.startswith('  m_Name: '): buf['n']=l[10:].strip()
        elif l.startswith('  m_GameObject: '): buf['go']=re.search(r'fileID: (-?\d+)',l)[1]
        elif l.startswith('  m_LocalPosition: '): buf['p']=tuple(float(v) for v in re.findall(r'[xyz]: (-?[\d.e-]+)',l))
        elif l.startswith('  m_Father: '): buf['f']=re.search(r'fileID: (-?\d+)',l)[1]
        elif l.startswith('  m_Sprite: '):
            k=re.search(r'guid: (\w+)',l); buf['s']=guid.get(k[1],'?') if k else '-'
fin(); R=[]
for i,n in g.items():
    if not n or not re.match(r'(Store_|Landmark_|Tienda_|Hotel_|Casona|Hostal|Edificio|Restaurant|Fachada|Casa_)',n): continue
    t=go_tr.get(i); x=y=0
    while t and t in tr:
        p=tr[t][1]; x+=p[0]; y+=p[1]; t=tr[t][2]
    R.append((round(y),x,n,y,sp.get(i)))
for _,x,n,y,s in sorted(R,key=lambda r:(-r[0],r[1])): print(f'{n:48s} {x:7.1f} {y:7.1f}  {s}')
