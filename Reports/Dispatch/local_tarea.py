"""Envía una tarea al programador local (Qwen2.5-Coder 14B en Ollama).

Uso:  python Reports/Dispatch/qwen_tarea.py NOMBRE
Lee   Reports/Dispatch/qwen/NOMBRE.txt  (la tarea; puede incluir líneas
      @archivo:INICIO-FIN para adjuntar fragmentos de código del repo)
Antepone la ficha Reports/Dispatch/FICHA_MODELO_LOCAL.md y guarda la
respuesta en Reports/L1_04/" + MODEL.split(":")[0] + "_NOMBRE.md.
El modelo solo propone; el supervisor (Claude o Codex) revisa y aplica.
"""
import json
import re
import sys
import time
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
import os
MODEL = os.environ.get("MODELO_LOCAL", "qwen2.5-coder:14b")
NUM_CTX = 12288


def expand(text: str) -> str:
    def repl(m):
        path, a, b = m.group(1), int(m.group(2)), int(m.group(3))
        lines = (ROOT / path).read_text(encoding="utf-8", errors="replace").splitlines()
        body = "\n".join(f"{i}: {lines[i - 1]}" for i in range(a, min(b, len(lines)) + 1))
        return f"Archivo {path}, líneas {a}-{b}:\n```csharp\n{body}\n```"
    return re.sub(r"^@(\S+):(\d+)-(\d+)\s*$", repl, text, flags=re.M)


def main():
    name = sys.argv[1]
    ficha = (ROOT / "Reports/Dispatch/FICHA_MODELO_LOCAL.md").read_text(encoding="utf-8")
    tarea = expand((ROOT / f"Reports/Dispatch/qwen/{name}.txt").read_text(encoding="utf-8"))
    prompt = ficha + "\n\n" + tarea
    body = {"model": MODEL, "prompt": prompt, "stream": False,
            "options": {"num_ctx": NUM_CTX, "temperature": 0.2}}
    t = time.time()
    req = urllib.request.Request("http://127.0.0.1:11434/api/generate",
                                 data=json.dumps(body).encode(),
                                 headers={"Content-Type": "application/json"})
    d = json.load(urllib.request.urlopen(req, timeout=3600))
    out = ROOT / f"Reports/L1_04/{MODEL.split(':')[0]}_{name}.md"
    stats = (f"\n\n---\n{MODEL} · {round(time.time() - t)} s · "
             f"prompt {d.get('prompt_eval_count')} tokens · salida {d.get('eval_count')} tokens")
    if d.get("prompt_eval_count", 0) >= NUM_CTX - 200:
        stats += " · AVISO: el prompt llenó el contexto, puede haberse truncado"
    out.write_text(d["response"] + stats, encoding="utf-8")
    print(d["response"] + stats)


if __name__ == "__main__":
    main()
