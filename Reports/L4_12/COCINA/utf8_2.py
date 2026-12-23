from pathlib import Path
import re
for name in ['Reports/L4_12/COCINA/COCINA_ARTE2.md','Assets/_Projet/Documentation/AI_SESSION_LOG.md']:
 p=Path(name)
 data=p.read_bytes()
 start=0 if name.startswith('Reports') else data.rindex(b'### 2026-12-17 ? Codex ? COCINA_ARTE2')
 s=data[start:].decode()
 for word in 'módulos fijé ejecuté sobrescribió tamaño después máximo árbol usó integró Comparé explícitos obstáculos Tomás Contrasté estático idénticas idéntico automáticos sí añadió jerarquía menú geométrico'.split():
  s=s.replace(word.encode('ascii','replace').decode(),word)
 s=s.replace('i?n','ión').replace('233?234','233–234').replace('1?1','1×1').replace('627 ? 627','627 × 627').replace('1254 ? 1254','1254 × 1254')
 s=re.sub(r'\?(?=\d)','−',s).replace(' ? ',' · ')
 print(re.findall(r'\S*\?\S*',s))
 p.write_bytes(data[:start]+s.encode())
