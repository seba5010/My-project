# uso: python gemma_tarea.py NOMBRE archivo1 [archivo2...]  (lee gemma/NOMBRE.txt, adjunta archivos, guarda Reports/L4_12/GEMMA/NOMBRE.md)
import sys, json, urllib.request, pathlib
n=sys.argv[1]; base=pathlib.Path(__file__).parent
prompt=(base/f'{n}.txt').read_text(encoding='utf8')
for f in sys.argv[2:]:
    t=pathlib.Path(f).read_text(encoding='utf8',errors='replace')[:24000]
    prompt+=f'\n\n=== ARCHIVO {f} ===\n{t}'
req=urllib.request.Request('http://localhost:11434/api/generate',data=json.dumps({'model':'gemma3:12b','prompt':prompt,'stream':False,'options':{'num_ctx':16384,'temperature':0.3}}).encode(),headers={'Content-Type':'application/json'})
r=json.load(urllib.request.urlopen(req,timeout=3600))
out=pathlib.Path('../L4_12/GEMMA')/f'{n}.md'; out.write_text(r['response'],encoding='utf8'); print('ok',out)
