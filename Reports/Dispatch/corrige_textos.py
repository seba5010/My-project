# Aplica los reemplazos exactos de TEXTOS.md solo si el texto actual aparece tal cual en el archivo indicado.
import re,sys,io
B='Assets/_Projet/'; ap='--aplicar' in sys.argv; ok=no=0
for l in open('Reports/L4_12/AGENTES/TEXTOS.md',encoding='utf-8'):
    c=[x.strip() for x in l.strip().strip('|').split('|')]
    if len(c)<4 or not c[0].startswith('`') or not re.match(r'^\d+',c[1]): continue
    f=c[0].strip('`'); a=re.search(r'`([^`]+)`',c[2]); b=re.search(r'`([^`]+)`',c[3])
    if not a or not b or f.endswith('.cs'): print('MANUAL',f,c[1],c[2][:70]); continue
    a,b=a.group(1),b.group(1); s=open(B+f,encoding='utf-8',newline='').read()
    if a in s and a!=b:
        ok+=1
        if ap: open(B+f,'w',encoding='utf-8',newline='').write(s.replace(a,b,1))
    else: no+=1; print('NO ESTA',f,c[1],a[:80])
print('ok',ok,'no',no)
