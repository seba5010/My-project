"""Nemotron redacta un capítulo del Word maestro a partir de fuentes reales (sin ficha de programación)."""
import json, os, sys, time, urllib.request
from pathlib import Path
ROOT = Path(__file__).resolve().parents[2]
name, model = sys.argv[1], sys.argv[2]
key = Path(os.path.expanduser("~/.nvidia_api_key.txt")).read_text().strip()
tarea = (ROOT / f"Reports/Dispatch/qwen/{name}.txt").read_text(encoding="utf-8")
fuentes = ""
for linea in tarea.splitlines():
    if linea.startswith("@"):
        p = ROOT / linea[1:].strip()
        fuentes += f"\n\n===== FUENTE: {linea[1:].strip()} =====\n" + p.read_text(encoding="utf-8", errors="replace")[:60000]
body = {"model": model, "temperature": 0.3, "max_tokens": 131072, "stream": True,
        "chat_template_kwargs": {"enable_thinking": False, "thinking": False},
        "messages": [{"role": "system", "content": "/no_think"},
                     {"role": "user", "content": tarea + fuentes}]}
t = time.time()
req = urllib.request.Request("https://integrate.api.nvidia.com/v1/chat/completions", data=json.dumps(body).encode(),
                             headers={"Content-Type": "application/json", "Authorization": "Bearer " + key})
# Streaming: las respuestas largas sin stream se cortaban por inactividad (RemoteDisconnected).
out = ROOT / f"Reports/L1_04/nv_{name}.md"
partes, usage = [], None
with urllib.request.urlopen(req, timeout=600) as resp:
    for raw in resp:
        line = raw.decode("utf-8", errors="replace").strip()
        if not line.startswith("data:"):
            continue
        data = line[5:].strip()
        if data == "[DONE]":
            break
        try:
            ev = json.loads(data)
        except json.JSONDecodeError:
            continue
        usage = ev.get("usage") or usage
        for ch in ev.get("choices") or []:
            piece = (ch.get("delta") or {}).get("content")
            if piece:
                partes.append(piece)
                if len(partes) % 200 == 0:
                    out.write_text("".join(partes), encoding="utf-8")  # avance parcial por si se corta
text = "".join(partes)
out.write_text(text, encoding="utf-8")
sys.stdout.reconfigure(encoding="utf-8"); print(f"{round(time.time()-t)} s · {len(text)} caracteres · {usage}")
