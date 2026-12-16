"""
Módulo 3: Subtitula (Sincronización cinética palabra por palabra desde Whisper)
Agrupa las palabras detectadas por Whisper en frases cortas de alto impacto (3-5 palabras)
con glosario ortográfico chileno (Vicuña, Valle de Elqui, Villa del Chef, Milagros del Chef)
para evitar errores fonéticos, y exporta captions.json + trailer_subtitles.srt.
"""
import json
import re
from pathlib import Path


WORD_REPLACEMENTS = [
    (r"\b[Bb]icuña\b", "Vicuña"),
    (r"\b[Vv]icuña\b", "Vicuña"),
    (r"\b[Ee]lki\b", "Elqui"),
    (r"\b[Ee]lqui\b", "Elqui"),
    (r"\b[Qq]uí\b", "Elqui"),
    (r"\b[Qq]ui\b", "Elqui"),
    (r"\b[Cc]hef\b", "Chef"),
]


def normalize_word(w: str) -> str:
    out = w
    for pattern, repl in WORD_REPLACEMENTS:
        out = re.sub(pattern, repl, out)
    return out


def fix_word_pairs(words: list[dict]) -> list[dict]:
    """Corrige secuencias fonéticas como 'del quí' -> 'de Elqui'."""
    fixed = []
    i = 0
    while i < len(words):
        cur = dict(words[i])
        cur["word"] = normalize_word(cur["word"])
        if i + 1 < len(words):
            nxt_raw = words[i + 1]["word"]
            if cur["word"].lower() == "del" and re.match(r"^[Qq]u(i|í|ique)[.,!?…]*$", nxt_raw):
                punct = re.sub(r"^[Qq]u(i|í|ique)", "", nxt_raw)
                cur["word"] = "de"
                nxt = dict(words[i + 1])
                nxt["word"] = "Elqui" + punct
                fixed.append(cur)
                fixed.append(nxt)
                i += 2
                continue
        fixed.append(cur)
        i += 1
    return fixed


def _fmt_srt_time(seconds: float) -> str:
    ms = int(round(max(0.0, seconds) * 1000))
    h, rem = divmod(ms, 3600000)
    m, rem = divmod(rem, 60000)
    s, ms = divmod(rem, 1000)
    return f"{h:02d}:{m:02d}:{s:02d},{ms:03d}"


def build_subtitles(work_dir: Path, max_words_per_group: int = 4) -> dict:
    timeline = json.loads((work_dir / "whisper_timeline.json").read_text(encoding="utf-8"))
    words = fix_word_pairs(timeline.get("words", []))

    groups = []
    cur = []

    def flush():
        nonlocal cur
        if not cur:
            return
        start = cur[0]["start"]
        end = max(cur[-1]["end"], start + 0.35)
        groups.append({
            "id": f"cap_{len(groups):03d}",
            "start": round(start, 3),
            "end": round(end, 3),
            "duration": round(end - start, 3),
            "text": " ".join(w["word"] for w in cur),
            "words": cur,
        })
        cur = []

    # Claude v3: nunca cerrar un bloque en palabra funcional ("Cada jornada en el").
    weak = {"de", "del", "en", "el", "la", "los", "las", "y", "e", "o", "tu", "tus", "un", "una",
            "a", "al", "que", "con", "por", "para", "su", "sus", "mi", "se", "lo", "le", "cuando"}

    def is_weak(word: str) -> bool:
        return re.sub(r"[^\wáéíóúñü]", "", word.lower()) in weak

    for w in words:
        if cur:
            prev = cur[-1]
            gap = w["start"] - prev["end"]
            same_seg = w["segment_id"] == prev["segment_id"]
            ends_punct = prev["word"].endswith((".", "!", "?", "…", ":", ","))
            hard = (not same_seg) or gap > 0.45
            soft = len(cur) >= max_words_per_group or (ends_punct and len(cur) >= 2)
            closes_sentence = w["word"].endswith(("?", "!", ".", "…")) and not ends_punct
            if soft and closes_sentence and len(cur) < max_words_per_group + 2 and not hard:
                soft = False  # no dejar sola la última palabra de una frase
            # Claude v5: no separar nombres propios compuestos ("Radio | Elqui")
            if soft and not ends_punct and prev["word"][:1].isupper() and w["word"][:1].isupper() and len(cur) > 1:
                soft = False
            if hard or (soft and not is_weak(prev["word"])) or len(cur) >= max_words_per_group + 2:
                flush()
        cur.append(w)
    flush()

    # Prevent overlaps; bridge short gaps so the caption band does not flicker
    for i in range(len(groups) - 1):
        nxt = groups[i + 1]["start"]
        if groups[i]["end"] > nxt - 0.03 or (nxt - groups[i]["end"]) < 0.6:
            groups[i]["end"] = round(max(groups[i]["start"] + 0.20, nxt - 0.03), 3)
            groups[i]["duration"] = round(groups[i]["end"] - groups[i]["start"], 3)

    cap_data = {"groups": groups}
    (work_dir / "captions.json").write_text(json.dumps(cap_data, indent=2, ensure_ascii=False), encoding="utf-8")

    srt_lines = []
    for idx, g in enumerate(groups, start=1):
        srt_lines.append(str(idx))
        srt_lines.append(f"{_fmt_srt_time(g['start'])} --> {_fmt_srt_time(g['end'])}")
        srt_lines.append(g["text"])
        srt_lines.append("")
    (work_dir / "trailer_subtitles.srt").write_text("\n".join(srt_lines), encoding="utf-8")

    print(f"[Subtitula] Generados {len(groups)} bloques de subtítulos cinéticos + trailer_subtitles.srt")
    return cap_data


if __name__ == "__main__":
    base = Path(__file__).resolve().parent.parent
    build_subtitles(base / "work")
