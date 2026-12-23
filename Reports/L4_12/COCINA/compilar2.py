from pathlib import Path
import subprocess,re
root=Path('Reports/L4_12/COCINA')
bee=Path('Library/Bee/artifacts/1900b0aE.dag')
for n in ['Assembly-CSharp','Assembly-CSharp-Editor']:
 s=(bee/(n+'.rsp')).read_text(encoding='utf-8-sig')
 s=re.sub(r'^-refout:.*','',s,flags=re.M)
 s=s.replace(str(bee.as_posix())+'/'+n+'.dll',str(root.as_posix())+'/'+n+'.dll').replace(str(bee.as_posix())+'/Assembly-CSharp.ref.dll',str(root.as_posix())+'/Assembly-CSharp.dll')
 # Prueba aislada. El men? y QA geom?trico tienen errores independientes.
 path='Assets/_Projet/Scripts/UI/MainMenu/AmbientPath.cs'
 tmp=root/'AmbientPath.cs.txt'
 tmp.write_bytes(subprocess.check_output(['git','show','HEAD:'+path]))
 s=s.replace(path,tmp.as_posix())
 s='\n'.join(l for l in s.splitlines() if not any(x in l for x in ('QAGeometricoEditModeTests.cs','QAGeometricoRestaurante.cs','MainMenuAmbientDebugTests.cs')))
 if n=='Assembly-CSharp' and 'KitchenRunContinuity.cs' not in s:
  s+='\n"Assets/_Projet/Scripts/Building/KitchenRunContinuity.cs"\n'
 rsp=root/(n+'.rsp')
 rsp.write_text(s,encoding='utf8')
 r=subprocess.run(['dotnet','C:/Program Files/dotnet/sdk/10.0.401/Roslyn/bincore/csc.dll','@'+str(rsp)],stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
 (root/(n+'.log')).write_bytes(r.stdout)
 print(r.returncode,[l for l in r.stdout.splitlines() if b'error ' in l][:3])
 if r.returncode:break
