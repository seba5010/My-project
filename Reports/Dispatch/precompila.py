# Compilacion rapida (sin Unity) de Assembly-CSharp y Assembly-CSharp-Editor.
# Usa las rsp de Reports/L4_12/AGY/RoslynCruzado2 como plantilla y agrega los .cs nuevos.
import os, re, subprocess, sys, glob

sys.stdout.reconfigure(errors='replace')
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
os.chdir(ROOT)
TPL = os.path.join('Reports', 'L4_12', 'AGY', 'RoslynCruzado2')
OUT = os.path.join('Reports', 'L4_12', 'precompila', 'p%d' % os.getpid())  # una carpeta por corrida: dos agentes pueden revisar a la vez
os.makedirs(OUT, exist_ok=True)
DOTNET = r'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Data\DotNetSdk\dotnet.exe'
CSC = r'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Data\DotNetSdk\sdk\8.0.318\Roslyn\bincore\csc.dll'

def read(p):
    return open(p, encoding='utf-8-sig').read().splitlines()

def is_cs(l):
    return l.strip().strip('"').lower().endswith('.cs')

rt = read(os.path.join(TPL, 'Assembly-CSharp.rsp'))
ed = read(os.path.join(TPL, 'Assembly-CSharp-Editor.rsp'))
known = set(l.strip().strip('"').replace('/', '\\').lower() for l in rt + ed if is_cs(l))

new_rt, new_ed = [], []
for p in glob.glob('Assets/_Projet/**/*.cs', recursive=True):
    w = p.replace('/', '\\')
    if w.lower() in known:
        continue
    (new_ed if '\\editor\\' in w.lower() else new_rt).append('"%s"' % w)

def build(lines, extra, name):
    res = []
    for l in lines:
        if is_cs(l):
            if os.path.exists(l.strip().strip('"')):
                res.append(l)
            continue
        if l.startswith('/out:') or l.startswith('-out:'):
            l = '/out:%s' % os.path.join(OUT, name + '.dll')
        m = re.match(r'[-/]r(?:eference)?:"?([A-Za-z]:[^"]+)', l)
        if m and not os.path.exists(m[1]):
            continue  # modulo de Unity que ya no esta instalado (WebGL): csc se cortaba sin revisar nada
        l = l.replace('Reports\\L4_12\\AGY\\RoslynCruzado2\\Assembly-CSharp.dll', OUT + '\\Assembly-CSharp.dll')
        res.append(l)
    res += extra
    rsp = os.path.join(OUT, name + '.rsp')
    open(rsp, 'w', encoding='utf-8').write('\n'.join(res) + '\n')
    r = subprocess.run([DOTNET, CSC, '/noconfig', '@' + rsp], capture_output=True, text=True, encoding='utf-8', errors='replace')
    errs = sorted(set(x for x in (r.stdout + r.stderr).splitlines() if re.search(r'\berror CS\d+', x)))
    if r.returncode and not errs:
        errs = ['el compilador fallo sin decir por que: ' + (r.stdout + r.stderr)[-500:]]
    return errs

def player(lines, android):
    res = []
    for l in lines:
        base = os.path.basename(l.strip().strip('"')).lower()
        if (l.startswith('/reference:') or l.startswith('-r:')) and base.startswith('unityeditor'):
            continue
        if l.startswith('/define:') or l.startswith('-define:'):
            pre, defs = l.split(':', 1)
            ds = [d for d in defs.split(';') if d and not d.startswith('UNITY_EDITOR')]
            if android:
                ds = [d for d in ds if not d.startswith('UNITY_STANDALONE')] + ['UNITY_ANDROID']
            else:
                ds.append('DEVELOPMENT_BUILD')  # el build de PC es de desarrollo; Android cubre la version final
            l = pre + ':' + ';'.join(ds)
        res.append(l)
    return res

# Las tres del juego no dependen entre si y van a la vez; la del editor usa la dll de la primera.
from concurrent.futures import ThreadPoolExecutor
juego = (('Assembly-CSharp', rt, new_rt), ('Jugador-PC', player(rt, False), new_rt), ('Jugador-Android', player(rt, True), new_rt))
total = 0
def informe(name, errs, extra):
    print('%s: %d errores (%d archivos nuevos)' % (name, len(errs), len(extra)), flush=True)
    for e in errs[:40]:
        print('  ' + e)
    return len(errs)
with ThreadPoolExecutor(3) as pool:
    for (name, _, extra), errs in zip(juego, pool.map(lambda j: build(j[1], j[2], j[0]), juego)):
        total += informe(name, errs, extra)
if not total:
    total += informe('Assembly-CSharp-Editor', build(ed, new_ed, 'Assembly-CSharp-Editor'), new_ed)
import shutil
shutil.rmtree(OUT, ignore_errors=True)
sys.exit(1 if total else 0)
