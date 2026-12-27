# Pone en el juego las 11 fachadas del barrio (27-12) y actualiza la farmacia Don Alivio.
import re,os,glob,shutil
src=open('Reports/Dispatch/arte/fachadas/instala_hoteles.py',encoding='utf-8').read(); exec(src[:src.index('n=0\n')]); exec(src[src.index('def cam('):src.index("J=[(")])
F={'VIC-031':'bomberos','VIC-033':'registro_civil','VIC-037':'hostal_cieloraso','VIC-038':'bar_guatero','VIC-039':'hostal_nana','VIC-040':'liceo','VIC-041':'colegio_aplicados','VIC-042':'colegio_recreo','VIC-043':'tienda_cachivache','VIC-044':'escuela_trabalenguas','VIC-045':'carniceria_huachalomo'}
n=0
for k in F.values():
    fs=glob.glob(f'{S}facade_{k}_vicuna*.png'); assert len(fs)==6,(k,fs)
    for f in fs:
        for d in (A,R): pon(f,d+os.path.basename(f)); n+=1
for f in glob.glob(f'{S}facade_farmacia_alivio_vicuna*.png'):
    for d in (A,R): assert os.path.exists(d+os.path.basename(f)); shutil.copy(f,d+os.path.basename(f)); n+=1
E_='Assets/_Projet/Scripts/Core/Editor/'; P='Assets/_Projet/Art/Exterior/Facades/facade_%s_vicuna.png'
def nl(p): return '\r\n' if '\r\n' in open(p,encoding='utf-8-sig',newline='').read() else '\n'
q=E_+'PlazaCompositionBuilder.VicunaCity2026.cs'; a='                { "VIC-036", "%s" }'%(P%'restaurante_reloj'); cam(q,[(a,a+','+nl(q)+(','+nl(q)).join('                { "%s", "%s" }'%(i,P%k) for i,k in F.items()))])
q=E_+'VicunaCity2026EditModeTests.cs'; cam(q,[('"facade_restaurante_reloj_vicuna"','"facade_restaurante_reloj_vicuna",'+nl(q)+'                '+(','+nl(q)+'                ').join('"facade_%s_vicuna"'%k for k in F.values()))])
q=E_+'CiudadFachadas243EditModeTests.cs'; a='            ("VIC-036", "facade_restaurante_reloj_vicuna")'; cam(q,[(a,a+','+nl(q)+(','+nl(q)).join('            ("%s", "facade_%s_vicuna")'%x for x in F.items()))])
print(n,'archivos')
