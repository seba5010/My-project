"""Resume una pasada Unity en pocas líneas: totales y pruebas fallidas (nombre + 1 línea de mensaje)."""
import sys, xml.etree.ElementTree as ET
from pathlib import Path
d = Path(sys.argv[1])
x = d / "editmode.xml"
if not x.exists():
    log = (d / "step1.log")
    err = [l for l in log.read_text(errors="replace").splitlines() if "error CS" in l][:8] if log.exists() else []
    print("SIN_XML (no compiló o no corrió)"); print("\n".join(err)); sys.exit(1)
r = ET.parse(x).getroot()
print(f"total={r.get('total')} pasan={r.get('passed')} fallan={r.get('failed')} omitidas={r.get('skipped')}")
for t in r.iter("test-case"):
    if t.get("result") == "Failed":
        m = t.find(".//message")
        print("FALLA", t.get("name"), "|", ((m.text or "").strip().splitlines() or [""])[0][:160])
