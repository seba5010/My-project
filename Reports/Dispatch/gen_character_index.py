#!/usr/bin/env python3
"""
Genera Assets/_Projet/Resources/Characters/character_index.json leyendo
los archivos .asset de CharacterSO en Assets/_Projet/Resources/Characters/.
"""
import glob
import json
import os
import re

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
CHAR_DIR = os.path.join(ROOT, "Assets", "_Projet", "Resources", "Characters")
OUT_PATH = os.path.join(CHAR_DIR, "character_index.json")


def parse_yaml_scalar(raw: str) -> str:
    val = raw.strip()
    if len(val) >= 2 and val[0] == '"' and val[-1] == '"':
        # YAML doble comilla: decodificar escapes como \xED o \u00ED (Unity los usa para tildes).
        inner = val[1:-1]
        return re.sub(r"\\x([0-9A-Fa-f]{2})|\\u([0-9A-Fa-f]{4})",
                      lambda m: chr(int(m.group(1) or m.group(2), 16)), inner).replace('\\"', '"')
    if len(val) >= 2 and val[0] == "'" and val[-1] == "'":
        val = val[1:-1].replace("''", "'")
    return val


def parse_asset(path: str) -> dict:
    with open(path, "r", encoding="utf-8-sig") as f:
        text = f.read()

    stem = os.path.splitext(os.path.basename(path))[0]

    def get_str(field: str, default: str = "") -> str:
        m = re.search(rf"^  {re.escape(field)}:\s*(.*)$", text, re.MULTILINE)
        return parse_yaml_scalar(m.group(1)) if m else default

    def get_bool(field: str, default: bool = False) -> bool:
        m = re.search(rf"^  {re.escape(field)}:\s*(\d+|true|false)\b", text, re.MULTILINE | re.IGNORECASE)
        if not m:
            return default
        v = m.group(1).lower()
        return v in ("1", "true")

    cid = get_str("characterID", stem) or stem
    display_name = get_str("displayName", cid)
    return {
        "id": cid,
        "displayName": display_name,
        "selectableAsPlayer": get_bool("selectableAsPlayer", True),
        "selectableAsHelper": get_bool("selectableAsHelper", True),
        "selectableAsCustomer": get_bool("canAppearAsCustomer", True),
    }


def main() -> int:
    asset_paths = sorted(glob.glob(os.path.join(CHAR_DIR, "*.asset")))
    entries = [parse_asset(p) for p in asset_paths]
    payload = {"characters": entries}
    with open(OUT_PATH, "w", encoding="utf-8", newline="\n") as f:
        json.dump(payload, f, ensure_ascii=False, indent=2)
        f.write("\n")
    print(f"Generado {OUT_PATH} con {len(entries)} personajes.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
