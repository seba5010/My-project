import re,subprocess
from pathlib import Path
d=Path(__file__).parent/'check_fusion'
d.mkdir(exist_ok=True)
for n in ['Assembly-CSharp','Assembly-CSharp-Editor']:
 p=Path(n+'.csproj').read_text(encoding='utf-8-sig')
 args=['/nologo','/nostdlib','/target:library','/langversion:9','/unsafe','/out:"'+str(d/(n+'.dll'))+'"','/define:'+re.search('<DefineConstants>(.*?)</DefineConstants>',p)[1]]
 refs=re.findall('<HintPath>(.*?)</HintPath>',p)
 for ref in re.findall('<ProjectReference Include="(.*?).csproj"',p):
  refs.append(str((d if ref=='Assembly-CSharp' else Path('Library/ScriptAssemblies'))/(ref+'.dll')))
 args+=['/reference:"'+r+'"' for r in refs if Path(r).exists()]
 args+=['"'+r+'"' for r in re.findall('<Compile Include="(.*?)"',p) if Path(r).exists()]
 f=d/(n+'.rsp')
 f.write_text('\n'.join(args),encoding='utf-8-sig')
 c=subprocess.run(['dotnet',r'C:\Program Files\dotnet\sdk\10.0.401\Roslyn\bincore\csc.dll','@'+str(f)],stdout=subprocess.PIPE)
 (d/(n+'.log')).write_bytes(c.stdout)
 print(n,c.returncode)
 if c.returncode:print('\n'.join(x for x in c.stdout.decode('cp1252',errors='replace').splitlines() if 'error' in x)[:1200]);break

