"""Nemotron VL analiza imágenes satelitales (sin cargos, API gratuita). La clave nunca se imprime."""
import base64, json, os, sys, time, urllib.request
from pathlib import Path
from PIL import Image
import io
out, prompt, imgs = sys.argv[1], sys.argv[2], sys.argv[3:]
key = Path(os.path.expanduser("~/.nvidia_api_key.txt")).read_text().strip()
content = [{"type": "text", "text": prompt}]
for p in imgs:
    im = Image.open(p).convert("RGB"); im.thumbnail((1280, 1280)); b = io.BytesIO(); im.save(b, "JPEG", quality=88)
    content.append({"type": "image_url", "image_url": {"url": "data:image/jpeg;base64," + base64.b64encode(b.getvalue()).decode()}})
body = {"model": "nvidia/nemotron-3.5-super-vl-120b-a12b", "temperature": 0.2, "max_tokens": 131072,
        "chat_template_kwargs": {"enable_thinking": False},
        "messages": [{"role": "system", "content": "/no_think"}, {"role": "user", "content": content}]}
t = time.time()
req = urllib.request.Request("https://integrate.api.nvidia.com/v1/chat/completions", data=json.dumps(body).encode(),
                             headers={"Content-Type": "application/json", "Authorization": "Bearer " + key})
d = json.load(urllib.request.urlopen(req, timeout=None))
text = d["choices"][0]["message"]["content"] or ""
Path(out).write_text(text + f"\n\n---\n{round(time.time()-t)} s", encoding="utf-8")
sys.stdout.reconfigure(encoding="utf-8"); print(text)
