from pathlib import Path
import re,subprocess
for name in ['Assembly-CSharp','Assembly-CSharp-Editor']:
 t=Path(name+'.csproj').read_text(encoding='utf-8-sig')
 lines=['-target:library','-nostdlib','-langversion:9','-unsafe','-out:Temp/'+name+'.dll','-define:'+re.search('<DefineConstants>(.*?)</DefineConstants>',t)[1]]
 lines+=['-r:"'+r+'"' for r in re.findall('<HintPath>(.*?)</HintPath>',t) if Path(r).exists()]
 if name.endswith('Editor'):lines+=['-r:Temp/Assembly-CSharp.dll']
 lines+=['"'+r+'"' for r in re.findall('<Compile Include="([^"]+)"',t) if Path(r).exists()]
 Path('Temp/lados.rsp').write_text('\n'.join(lines),encoding='utf-8-sig')
 r=subprocess.run(['dotnet','C:/Program Files/dotnet/sdk/10.0.401/Roslyn/bincore/csc.dll','@Temp/lados.rsp'],stdout=subprocess.PIPE)
 print(name,r.returncode,len(lines));print('\n'.join(l for l in r.stdout.decode(errors='replace').splitlines() if 'error ' in l)[:1200])
 if r.returncode:break
