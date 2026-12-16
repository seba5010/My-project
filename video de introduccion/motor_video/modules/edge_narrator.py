"""
Módulo 4: Microsoft Edge Narra (edge-tts)
Genera la narración neuronal en español chileno/latino segmento por segmento,
limpia silencios muertos al inicio/fin y guarda metadata de tiempos.
"""
import asyncio
import json
from pathlib import Path
import edge_tts
from pydub import AudioSegment
from pydub.silence import detect_nonsilent


def trim_silence(audio: AudioSegment, silence_thresh_db: int = -42, pad_ms: int = 90) -> AudioSegment:
    ranges = detect_nonsilent(audio, min_silence_len=80, silence_thresh=silence_thresh_db)
    if not ranges:
        return audio
    start_ms = max(0, ranges[0][0] - pad_ms)
    end_ms = min(len(audio), ranges[-1][1] + pad_ms)
    return audio[start_ms:end_ms]


async def _synth_one(text: str, voice: str, rate: str, pitch: str, out_path: Path) -> None:
    communicate = edge_tts.Communicate(text=text, voice=voice, rate=rate, pitch=pitch)
    await communicate.save(str(out_path))


async def generate_narration(script_path: Path, work_dir: Path) -> dict:
    script = json.loads(script_path.read_text(encoding="utf-8"))
    voice = script.get("voice", "es-CL-LorenzoNeural")
    rate = script.get("voice_rate", "+8%")
    pitch = script.get("voice_pitch", "+0Hz")

    voice_dir = work_dir / "voice"
    voice_dir.mkdir(parents=True, exist_ok=True)

    results = []
    for seg in script["segments"]:
        seg_id = seg["id"]
        # Claude v3: la narración puede ser texto o lista de frases con prosodia propia:
        # [{"text": "...", "rate": "+10%", "pitch": "+5Hz", "pause_ms": 300}, ...]
        narr = seg.get("narration", "")
        phrases = narr if isinstance(narr, list) else ([{"text": narr}] if str(narr).strip() else [])
        text = " ".join(p["text"].strip() for p in phrases).strip()
        if not text:
            print(f"[Edge TTS] Segmento musical sin voz: {seg_id}")
            results.append({
                "id": seg_id,
                "text": "",
                "wav_path": "",
                "duration": 0.0,
            })
            continue
        raw_mp3 = voice_dir / f"{seg_id}_raw.mp3"
        clean_wav = voice_dir / f"{seg_id}.wav"

        print(f"[Edge TTS] Narrando {seg_id} ({voice}): {text}")
        trimmed = AudioSegment.empty()
        for p_idx, ph in enumerate(phrases):
            part_mp3 = voice_dir / f"{seg_id}_p{p_idx}.mp3"
            await _synth_one(ph["text"].strip(), ph.get("voice", voice), ph.get("rate", rate), ph.get("pitch", pitch), part_mp3)
            part = trim_silence(AudioSegment.from_file(str(part_mp3)))
            trimmed += part
            if p_idx < len(phrases) - 1:
                trimmed += AudioSegment.silent(duration=int(ph.get("pause_ms", 180)), frame_rate=part.frame_rate)
        # Presencia: compresión suave para que la voz suene más cercana y pareja
        from pydub.effects import compress_dynamic_range
        trimmed = compress_dynamic_range(trimmed, threshold=-22.0, ratio=2.5, attack=5.0, release=60.0)
        # Normalize voice loudness cleanly to -14 dBFS for crisp presence
        if trimmed.dBFS != float("-inf"):
            change = -14.0 - trimmed.dBFS
            trimmed = trimmed.apply_gain(change)
        trimmed.export(str(clean_wav), format="wav")

        dur_s = round(len(trimmed) / 1000.0, 3)
        results.append({
            "id": seg_id,
            "text": text,
            "wav_path": str(clean_wav),
            "duration": dur_s,
        })

    manifest = {
        "voice": voice,
        "rate": rate,
        "segments": results,
    }
    manifest_path = work_dir / "narration_manifest.json"
    manifest_path.write_text(json.dumps(manifest, indent=2, ensure_ascii=False), encoding="utf-8")
    print(f"[Edge TTS] Listo: {len(results)} segmentos narrados.")
    return manifest


def run(script_path: Path, work_dir: Path) -> dict:
    return asyncio.run(generate_narration(script_path, work_dir))


if __name__ == "__main__":
    base = Path(__file__).resolve().parent.parent
    run(base / "script_trailer.json", base / "work")

