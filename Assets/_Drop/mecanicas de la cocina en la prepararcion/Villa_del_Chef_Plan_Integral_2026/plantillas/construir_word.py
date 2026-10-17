from pathlib import Path
from docx import Document
from docx.shared import Inches,Pt,RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT,WD_CELL_VERTICAL_ALIGNMENT
from docx.enum.text import WD_BREAK
from docx.enum.style import WD_STYLE_TYPE
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
import re
BASE=Path(__file__).resolve().parents[1]
OUT=BASE/'VILLA_DEL_CHEF_PLAN_MAESTRO_2026.docx'
files=[
 BASE/'00_LEEME_Y_DIAGNOSTICO.md',
 BASE/'documentacion'/'01_PLAN_MAESTRO_DE_DESARROLLO.md',
 BASE/'documentacion'/'02_BIBLIA_NARRATIVA_Y_MISIONES.md',
 BASE/'documentacion'/'03_ESPECIFICACION_DE_SISTEMAS.md',
 BASE/'documentacion'/'04_PROTOCOLO_SUBAGENTES_BITACORA.md',
 BASE/'documentacion'/'05_PLAN_QA_Y_PRUEBAS.md',
 BASE/'documentacion'/'08_REGISTRO_DECISIONES_Y_CONFLICTOS.md',
 BASE/'documentacion'/'10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md',
 BASE/'documentacion'/'11_SPRINT_DE_ARRANQUE_PASO_A_PASO.md',
]
doc=Document()
sec=doc.sections[0];sec.page_height=Inches(11.69);sec.page_width=Inches(8.27);sec.top_margin=Inches(.84);sec.bottom_margin=Inches(.68);sec.left_margin=Inches(.78);sec.right_margin=Inches(.72)
styles=doc.styles
styles['Normal'].font.name='Aptos';styles['Normal'].font.size=Pt(9.4);styles['Normal'].font.color.rgb=RGBColor(34,44,57)
styles['Normal'].paragraph_format.space_after=Pt(5)
styles['Normal'].paragraph_format.line_spacing=1.08
for n,size,color in [('Title',27,(24,52,69)),('Heading 1',17,(18,65,83)),('Heading 2',12.5,(25,75,95)),('Heading 3',10.5,(23,93,107))]:
 st=styles[n];st.font.name='Aptos Display';st.font.size=Pt(size);st.font.bold=True;st.font.color.rgb=RGBColor(*color);st.paragraph_format.space_before=Pt(9 if n!='Title' else 22);st.paragraph_format.space_after=Pt(5)
if 'CodeMono' not in [s.name for s in styles]:
 code=styles.add_style('CodeMono',WD_STYLE_TYPE.PARAGRAPH);code.font.name='Consolas';code.font.size=Pt(7.6);code.paragraph_format.left_indent=Inches(.15);code.paragraph_format.space_after=Pt(2)
footer=sec.footer.paragraphs[0];footer.alignment=WD_ALIGN_PARAGRAPH.RIGHT
r=footer.add_run('VILLA DEL CHEF • PLAN DE DESARROLLO 2026  |  ');r.font.size=Pt(8);r.font.color.rgb=RGBColor(90,105,115)
fld=OxmlElement('w:fldSimple');fld.set(qn('w:instr'),'PAGE');footer._p.append(fld)
head=sec.header.paragraphs[0];head.alignment=WD_ALIGN_PARAGRAPH.RIGHT
r=head.add_run('VILLA DEL CHEF    /    DOCUMENTO DE TRABAJO');r.font.size=Pt(8);r.font.color.rgb=RGBColor(112,137,147)

# cover
p=doc.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.paragraph_format.space_before=Pt(115)
r=p.add_run('VILLA DEL CHEF');r.bold=True;r.font.name='Aptos Display';r.font.size=Pt(34);r.font.color.rgb=RGBColor(21,67,83)
p=doc.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('Plan maestro de desarrollo integral');r.font.size=Pt(18);r.bold=True;r.font.color.rgb=RGBColor(185,112,51)
p=doc.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER
r=p.add_run('Arquitectura • Cocina • Narrativa • Vicuña 2026 • Subagentes • QA');r.font.size=Pt(12)
p=doc.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.paragraph_format.space_before=Pt(40)
p.add_run('Versión de planificación 1.0   |   16 de octubre de 2026\nComplemento de diseño y procedimiento, no sustituto de los Word originales')
p=doc.add_paragraph();p.alignment=WD_ALIGN_PARAGRAPH.CENTER;p.paragraph_format.space_before=Pt(54)
r=p.add_run('ESTADO: PROPUESTA DOCUMENTAL / NO ES UNA BUILD VALIDADA');r.bold=True;r.font.color.rgb=RGBColor(147,81,34);r.font.size=Pt(10)
doc.add_page_break()

def inline(p,t):
 # bold/inline code styling with simple split
 for seg in re.split(r'(\*\*.*?\*\*|`[^`]+`)',t):
  if not seg:continue
  if seg.startswith('**') and seg.endswith('**'):r=p.add_run(seg[2:-2]);r.bold=True
  elif seg.startswith('`') and seg.endswith('`'):r=p.add_run(seg[1:-1]);r.font.name='Consolas';r.font.size=Pt(8);r.font.color.rgb=RGBColor(40,102,120)
  else:p.add_run(seg)

def tbl(rows):
 if len(rows)<2:return
 rows=[list(map(lambda x:x.strip(),re.split(r'(?<!\\)\|',x.strip().strip('|')))) for x in rows]
 rows=[r for r in rows if not all(re.fullmatch(r':?-{3,}:?',c or '') for c in r)]
 if not rows:return
 n=min(max(len(x) for x in rows),6)
 t=doc.add_table(rows=0,cols=n);t.style='Table Grid';t.alignment=WD_TABLE_ALIGNMENT.CENTER
 for i,row in enumerate(rows):
  cells=t.add_row().cells
  for k in range(n):
   cells[k].vertical_alignment=WD_CELL_VERTICAL_ALIGNMENT.CENTER
   cells[k].text=''
   par=cells[k].paragraphs[0]
   par.paragraph_format.space_after=Pt(2);par.paragraph_format.space_before=Pt(2)
   z=(row[k] if k<len(row) else '')
   inline(par,z[:1200])
   for run in par.runs:
    run.font.size=Pt(7.4 if n>=4 else 8.3)
    if i==0:run.bold=True;run.font.color.rgb=RGBColor(255,255,255)
   if i==0:
    tcPr=cells[k]._tc.get_or_add_tcPr();shade=OxmlElement('w:shd');shade.set(qn('w:fill'),'174B60');tcPr.append(shade)
  if i==0:
   trPr=t.rows[0]._tr.get_or_add_trPr();rpt=OxmlElement('w:tblHeader');rpt.set(qn('w:val'),'true');trPr.append(rpt)
 doc.add_paragraph().paragraph_format.space_after=Pt(1)

for ix,fp in enumerate(files):
 if ix:doc.add_page_break()
 lines=fp.read_text(encoding='utf-8').splitlines();cache=[];code=False
 def flush():
  global cache
  if cache:
   tbl(cache);cache=[]
 for ln in lines:
  s=ln.rstrip()
  if s.startswith('```'):
   flush();code=not code;continue
  if code:
   p=doc.add_paragraph(style='CodeMono');p.add_run(s if s else ' ');continue
  if s.startswith('|') and s.endswith('|'):
   cache.append(s);continue
  flush()
  if not s.strip():continue
  if s.startswith('#'):
   n=len(s)-len(s.lstrip('#'));t=s[n:].strip();style='Heading 1' if n==1 else 'Heading 2' if n==2 else 'Heading 3'
   p=doc.add_paragraph(style=style);inline(p,t);continue
  if s.startswith('---'):doc.add_paragraph('—'*35);continue
  if s.startswith('- ') or s.startswith('* '):
   p=doc.add_paragraph(style='Normal');p.paragraph_format.left_indent=Inches(.2);p.add_run('•  ');inline(p,s[2:]);continue
  if re.match(r'^\d+\. ',s):
   p=doc.add_paragraph(style='Normal');p.paragraph_format.left_indent=Inches(.2);inline(p,s);continue
  if s.startswith('> '):
   p=doc.add_paragraph(style='Normal');p.paragraph_format.left_indent=Inches(.24);inline(p,s[2:]);continue
  p=doc.add_paragraph();inline(p,s)
 flush()

# closure
doc.add_page_break();doc.add_heading('Material adicional incluido en la carpeta de entrega',level=1)
for s in ['06_BACKLOG_PRIORIZADO.md: 122 tareas con dependencias y aceptación.','09_INDICE_DE_FUENTES_Y_COBERTURA.md: índice cruzado para localizar capítulos de seis Word.','BACKLOG_TRAZABILIDAD.csv: matriz editable.','07_PROMPT_MAESTRO_PARA_ANTIGRAVITY.md: instrucción operativa lista para el agente.','10_BIBLIA_DE_HISTORIAS_PROFUNDAS.md: trasfondo, 7 arcos de vecinos y escenas.',
'11_SPRINT_DE_ARRANQUE_PASO_A_PASO.md: seis iteraciones ejecutables.',
'Plantillas de bitácora y ADR, scripts que generan matrices.','Los Word originales no se han modificado ni sobrescrito.','No se realizó commit, push ni ejecución de Unity o Android en esta sesión.']:
 p=doc.add_paragraph();p.style='Normal';p.add_run('• '+s)
doc.core_properties.title='Villa del Chef - Plan Maestro de Desarrollo Integral 2026'
doc.core_properties.subject='Arquitectura, narrativa, roadmap, sistema de agentes, QA y estado de evidencia'
doc.core_properties.author='Documento de trabajo de planificación'
doc.save(OUT)
print('CREATED',OUT,OUT.stat().st_size,'paragraphs',len(doc.paragraphs),'tables',len(doc.tables))
