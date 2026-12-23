"""Prueba/uso de Gemma 3 12B (Ollama local) como revisor visual. Uso: python gemma_vision.py SALIDA.md "PROMPT" IMG [IMG...]"""
import base64, json, sys, time, urllib.request
out, prompt, imgs = sys.argv[1], sys.argv[2], sys.argv[3:]
body = {"model": "gemma3:12b", "prompt": prompt, "stream": False,
        "images": [base64.b64encode(open(p, "rb").read()).decode() for p in imgs],
        "options": {"temperature": 0.1, "num_ctx": 8192}}
t = time.time()
r = json.load(urllib.request.urlopen(urllib.request.Request("http://127.0.0.1:11434/api/generate", data=json.dumps(body).encode(), headers={"Content-Type": "application/json"}), timeout=None))
open(out, "w", encoding="utf-8").write(r["response"] + f"\n\n---\ngemma3:12b · {time.time()-t:.0f} s\n")
print(r["response"])
