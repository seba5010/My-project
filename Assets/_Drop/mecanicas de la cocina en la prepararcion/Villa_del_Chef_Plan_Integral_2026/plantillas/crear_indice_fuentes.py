from docx import Document
from pathlib import Path
import re, hashlib
BASE=Path(__file__).resolve().parents[1]
SRC=Path('/mnt/data')
FILES=[
('GDD base','Villa_del_Chef_GDD(6).docx'),
('GDD ampliado','Villa_del_Chef_GDD_Actualizado(2).docx'),
('Maestro metodología','Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1(6).docx'),
('Investigación unificada','Investigacion_Vicuna_Unificada_2026(3).docx'),
('Investigación patrimonio','Investigacion_Ciudad_de_Vicuna(4).docx'),
('Investigación patrimonio variante','Investigacion_Ciudad_de_Vicuna_Actualizada(2).docx')]
with (BASE/'documentacion'/'09_INDICE_DE_FUENTES_Y_COBERTURA.md').open('w',encoding='utf-8') as g:
 g.write('# ÍNDICE Y COBERTURA DE LOS WORD RECIBIDOS\n\nEste índice **no sustituye** los Word originales: permite a agentes hallar fuente, capítulo y concepto. Índice calculado a partir de encabezados/textos estructurados DOCX; NO son pruebas de sistemas Unity. Las posiciones `¶` son índices de párrafo DOCX, no números de página.\n\n')
 for tag,name in FILES:
  p=SRC/name;h=hashlib.sha256(p.read_bytes()).hexdigest();d=Document(p)
  g.write(f'## {tag} — `{name}`\n\n- {len(d.paragraphs)} párrafos, {len(d.tables)} tablas, SHA256 `{h[:24]}…`.\n\n')
  if 'GDD' in tag:
   subset=lambda t,i: i<400 and (re.match(r'^(?:\d{1,2}(?:\.\d+)?\. |Anexo [A-Z]\. )',t) is not None)
  elif 'Maestro' in tag:
   subset=lambda t,i: i<600 and ((re.match(r'^\d{1,2}\. ',t) is not None) or 'Fase ' in t[:15])
  elif 'unificada' in tag:
   subset=lambda t,i: any(t.startswith(x) for x in ['1 ','2 ','3 ','4 ','5 ','6 ','7 ','8 ','9 ','10 ','11 ']) and len(t)<125
  else:subset=lambda t,i: t.startswith('Capítulo') or re.match(r'^7\.\d',t) is not None
  g.write('| Párrafo DOCX | Sección localizada | Qué hacer en el proyecto |\n|---|---|---|\n')
  n=0
  for i,par in enumerate(d.paragraphs):
   t=par.text.strip().replace('|','/').replace('\n',' ')
   if not t or len(t)>140 or not subset(t,i):continue
   kw=t.lower()
   if 'cocin' in kw or 'plato' in kw or 'receta' in kw or 'ingrediente' in kw:dest='F01/F06: cocina, recetas, estado de ingredientes'
   elif 'mundo' in kw or 'plaza' in kw or 'urban' in kw or 'vicun' in kw or 'vicuna' in kw or 'vicuña' in kw:dest='F03/F14: cuadra 2026, luego mapa futuro'
   elif 'cliente' in kw or 'mesa' in kw or 'ayudant' in kw or 'npc' in kw:dest='F02/F04: servicio y proveedores'
   elif 'anim' in kw or 'sprite' in kw or 'arte' in kw or 'ui' in kw or 'visual' in kw:dest='F05/F10: visual, interacción y arte'
   elif 'event' in kw or 'horar' in kw or 'tempor' in kw or 'milagro' in kw:dest='F08: horario y eventos'
   elif 'qa' in kw or 'prueba' in kw or 'test' in kw or 'metodolog' in kw:dest='F00/F11/F12: metodología y pruebas'
   elif 'historia' in kw or 'diálogo' in kw or 'narrativa' in kw:dest='F09: Biblia narrativa y misiones'
   elif 'nivel' in kw or 'maestr' in kw or 'prestigio' in kw or 'econom' in kw:dest='F07: economía y progresión'
   else:dest='Consultar plan y clasificar requisito antes de implementar'
   g.write(f'| ¶{i} | {t[:100]} | {dest} |\n');n+=1
  g.write(f'\nSe indexan {n} apartados identificables; la cobertura detallada de tablas, imágenes y párrafos narrativos sigue requiriendo abrir el archivo original.\n\n')
 g.write('## Conflictos destacados\n- GDD base y actualizado incluyen capítulos muy similares; la versión actualizada añade sistema culinario 3 fases, CLP/lukas, premios PDF, vegetación, urbano, puertas y móvil.\n- El GDD actualizado y el Maestro contienen capítulos agregados con numeración repetida; usar ID temático, nunca únicamente número de capítulo, en bitácoras.\n- Investigación Unificada 2026 corrige alcance de otras investigaciones: cocina y cuadra ahora, plaza cenital y ciudad abierta después; no crear arquitectura colonial o ubicación exacta no documentada.\n- Los GDD y AGENTS discrepan en economía/PPU/Vicuña; consultar DEC-001..DEC-020.\n\n## Reglas de uso\nUn agente debe abrir el párrafo y las tablas pertinentes en el Word original antes de programar, no basarse en este índice como si contuviera todos los contenidos. Los contenidos añadidos en la Biblia Narrativa son PROPUESTAS, no requisitos confirmados.\n')
