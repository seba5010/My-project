"""Envía una tarea a un modelo de la API gratuita de NVIDIA (sin cargos).

Uso: python Reports/Dispatch/nv_tarea.py NOMBRE MODELO
Misma tarea que qwen_tarea.py (Reports/Dispatch/qwen/NOMBRE.txt + ficha).
La clave se lee de ~/.nvidia_api_key.txt y nunca se imprime.
"""
import json, os, sys, time, urllib.request
from pathlib import Path
sys.path.insert(0, str(Path(__file__).parent))
from qwen_tarea import expand, ROOT

name, model = sys.argv[1], sys.argv[2]
sin_razonar = "--sin-razonar" in sys.argv
esfuerzo = next((a.split("=", 1)[1] for a in sys.argv if a.startswith("--esfuerzo=")), None)  # respuestas directas, sin cadena de pensamiento larga
key = Path(os.path.expanduser("~/.nvidia_api_key.txt")).read_text().strip()
ficha = (ROOT / "Reports/Dispatch/FICHA_MODELO_LOCAL.md").read_text(encoding="utf-8")
tarea = expand((ROOT / f"Reports/Dispatch/qwen/{name}.txt").read_text(encoding="utf-8"))
body = {"model": model, "temperature": 0.2, "max_tokens": 131072,
        "messages": [{"role": "user", "content": ficha + "\n\n" + tarea}]}
if sin_razonar:
    body["messages"].insert(0, {"role": "system", "content": "/no_think"})
    body["chat_template_kwargs"] = {"enable_thinking": False, "thinking": False}
t = time.time()
req = urllib.request.Request("https://integrate.api.nvidia.com/v1/chat/completions",
                             data=json.dumps(body).encode(),
                             headers={"Content-Type": "application/json", "Authorization": "Bearer " + key})
d = json.load(urllib.request.urlopen(req, timeout=None))
text = d["choices"][0]["message"]["content"] or ""
if esfuerzo:
    body["reasoning_effort"] = esfuerzo
    body["chat_template_kwargs"] = {"reasoning_effort": esfuerzo, "reasoning_budget": {"low": 1500, "medium": 4000, "high": 12000}.get(esfuerzo, 4000)}
short = model.split("/")[-1] + ("_sinrazonar" if sin_razonar else "") + (f"_{esfuerzo}" if esfuerzo else "")
stats = f"\n\n---\n{model} · {round(time.time() - t)} s · uso {d.get('usage')}"
(ROOT / f"Reports/L1_04/nv_{name}_{short}.md").write_text(text + stats, encoding="utf-8")
sys.stdout.reconfigure(encoding="utf-8"); print(text + stats)
