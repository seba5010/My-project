"""
Módulo 2: Whisper Corta Video + Mezcla Musical Dinámica
1. Transcribe cada segmento narrado con faster-whisper (word_timestamps=True).
2. Calcula la línea de tiempo exacta de cada corte de video sincronizada a la voz y tarjetas de título.
3. Corta y prepara los clips MP4 desde el video fuente con FFmpeg (1080p, 30fps, speed ramp).
4. Ensambla la pista de voz maestra + la banda sonora dinámica en 3 actos (Día -> Horda -> Noche -> Final)
   con ducking automático cuando habla el narrador.
"""
import json
import subprocess
from pathlib import Path
from faster_whisper import WhisperModel
from pydub import AudioSegment


def run_ffmpeg(args: list[str]) -> None:
    cmd = ["ffmpeg", "-y", "-hide_banner", "-loglevel", "error"] + args
    res = subprocess.run(cmd, capture_output=True, text=True)
    if res.returncode != 0:
        raise RuntimeError(f"FFmpeg falló:\nCMD: {' '.join(cmd)}\nERR: {res.stderr}")


def cut_video_clip(
    source_video: Path,
    out_mp4: Path,
    src_start: float,
    src_end: float,
    target_duration: float,
    speed: float = 1.0,
) -> None:
    """
    Corta un clip desde source_video y lo ajusta a target_duration exactamente,
    normalizando a 1920x1080 @ 30fps H.264 sin audio (el audio maestro va aparte).
    """
    raw_span = max(0.5, src_end - src_start)
    # Effective speed so the source window fills at least target_duration
    eff_speed = min(speed, max(0.85, raw_span / max(0.25, target_duration)))
    pts_factor = 1.0 / eff_speed

    vf = (
        f"setpts={pts_factor:.5f}*PTS,"
        f"fps=30,"
        f"scale=1920:1080:force_original_aspect_ratio=increase,"
        f"crop=1920:1080,"
        f"eq=contrast=1.06:saturation=1.10:brightness=0.01"
    )
    run_ffmpeg([
        "-ss", f"{src_start:.3f}",
        "-t", f"{raw_span:.3f}",
        "-i", str(source_video),
        "-an",
        "-vf", vf,
        "-t", f"{target_duration:.3f}",
        "-c:v", "libx264",
        "-preset", "fast",
        "-crf", "19",
        "-pix_fmt", "yuv420p",
        "-movflags", "+faststart",
        str(out_mp4),
    ])


def align_words_to_script(words: list[dict], script_text: str) -> list[dict]:
    """Claude v5: reemplaza el texto reconocido por Whisper por las palabras exactas del guion,
    conservando los tiempos. Usa alineación difflib sobre tokens normalizados."""
    import difflib
    import re as _re
    toks = script_text.split()
    if not words or not toks:
        return []
    norm = lambda w: _re.sub(r"[^a-z0-9áéíóúñü]", "", w.lower())
    a = [norm(w["word"]) for w in words]
    b = [norm(t) for t in toks]
    out = []
    sm = difflib.SequenceMatcher(a=a, b=b, autojunk=False)
    for op, i1, i2, j1, j2 in sm.get_opcodes():
        if op == "equal":
            for k in range(i2 - i1):
                w = dict(words[i1 + k]); w["word"] = toks[j1 + k]; out.append(w)
        elif op in ("replace", "insert"):
            if i2 > i1:
                t0, t1 = words[i1]["start"], words[i2 - 1]["end"]
                seg_id = words[i1]["segment_id"]
            elif out:
                t0 = t1 = out[-1]["end"]; seg_id = out[-1]["segment_id"]
            else:
                t0 = t1 = words[0]["start"]; seg_id = words[0]["segment_id"]
            n = j2 - j1
            if i2 == i1 and out:  # palabras del guion sin audio reconocido: pegarlas a la anterior
                out[-1]["word"] = out[-1]["word"] + " " + " ".join(toks[j1:j2])
                continue
            step = (t1 - t0) / max(1, n)
            for k in range(n):
                out.append({"word": toks[j1 + k], "start": round(t0 + k * step, 3),
                            "end": round(t0 + (k + 1) * step, 3), "segment_id": seg_id})
        # "delete": palabras que Whisper inventó y no están en el guion -> se descartan
    return out


def build_soundtrack(
    music_dir: Path,
    act_spans: list[dict],
    voice_track: AudioSegment,
    voice_windows: list[tuple[float, float]],
    total_duration: float,
    out_voice_mp3: Path,
    out_music_mp3: Path,
    music_plan: list | None = None,
    calm_bed: dict | None = None,
) -> None:
    """
    Crea la banda sonora dinámica usando las 3 pistas del usuario:
      - day    -> sonido de fondo de dia.mp3
      - horde  -> horda de gente.mp3
      - night  -> sonido de fondo de noche.mp3
      - finale -> sonido de fondo de dia.mp3 (clímax final brillante)
    Aplica crossfades suaves entre actos y ducking automático donde habla la voz.
    """
    tracks = {
        "day": AudioSegment.from_file(str(music_dir / "sonido de fondo de dia.mp3")),
        "horde": AudioSegment.from_file(str(music_dir / "horda de gente.mp3")),
        "night": AudioSegment.from_file(str(music_dir / "sonido de fondo de noche.mp3")),
    }
    hora_pico_path = music_dir / "hora pico.mp3"
    if hora_pico_path.exists():
        tracks["hora_pico"] = AudioSegment.from_file(str(hora_pico_path))
    else:
        tracks["hora_pico"] = tracks["horde"]
    # Normalize music stems to -17 dBFS baseline
    for k, seg in tracks.items():
        if seg.dBFS != float("-inf"):
            tracks[k] = seg.apply_gain(-17.0 - seg.dBFS)

    # Offsets musicales:
    # intro_hype:     inicio de "hora pico.mp3" (0:00) antes de que entre la voz
    # day:            "sonido de fondo de dia.mp3" (0:02)
    # horde:          "horda de gente.mp3" (0:10)
    # hora_pico_drop: "hora pico.mp3" desde los 2:00 (120000 ms) en la parte de paciencia/milagros
    # night:          "sonido de fondo de noche.mp3" (0:00)
    # finale:         clímax de "hora pico.mp3" desde 2:25 (145000 ms)
    offsets_ms = {
        "intro_hype": 0,
        "day": 2000,
        "horde": 10000,
        "hora_pico_drop": 120000,
        "night": 0,
        "finale": 145000,
    }

    total_ms = int(round(total_duration * 1000))
    music_master = AudioSegment.silent(duration=total_ms)

    # Claude v3: plan musical continuo con "hora pico.mp3" (pedido del dueño: usar de 2:00 en adelante).
    # Tramos empalmados en golpes de ritmo (103 BPM, medidos con librosa); el último tramo termina
    # en el final natural de la canción (3:20) alineado con el final del tráiler.
    if music_plan and hora_pico_path.exists():
        song = tracks["hora_pico"]
        xf = 250
        pieces = [[int(p[0] * 1000), int(p[1] * 1000)] for p in music_plan]
        planned = sum(b - a for a, b in pieces) - xf * (len(pieces) - 1)
        diff = planned - total_ms
        if len(pieces) >= 2:
            # Ajusta el largo moviendo el final del penúltimo tramo (antes del salto),
            # así se conservan la intro, el golpe de 2:00 y el final natural de la canción.
            pieces[-2][1] = max(pieces[-2][0] + 2000, pieces[-2][1] - diff)
        built = AudioSegment.empty()
        for i, (a, b) in enumerate(pieces):
            chunk = song[a:b]
            built = chunk if i == 0 else built.append(chunk, crossfade=xf)
        if len(built) < total_ms:
            built = AudioSegment.silent(duration=total_ms - len(built)).append(built, crossfade=0)
        music_master = built[-total_ms:].fade_in(400).fade_out(900).apply_gain(+1.5)
        act_spans = []  # sin ambientes encima

    # Claude v6 (pedido del dueño): todo lo que no sea el tramo de enojo/Milagros usa una sola
    # pista tranquila estilo lofi, continua (sin saltos entre segmentos).
    calm_off_ms = 0
    if calm_bed:
        tracks["calm"] = AudioSegment.from_file(str(music_dir / calm_bed["file"]))
        if tracks["calm"].dBFS != float("-inf"):
            tracks["calm"] = tracks["calm"].apply_gain(-17.0 - tracks["calm"].dBFS + calm_bed.get("gain_db", 0.0))
        calm_off_ms = int(calm_bed.get("offset_s", 0) * 1000)
        keep = set(calm_bed.get("keep_acts", ["hora_pico_drop"]))
        act_spans = [dict(sp, act=(sp["act"] if sp["act"] in keep else "calm")) for sp in act_spans]

    # Merge contiguous spans with same act
    merged: list[dict] = []
    for sp in act_spans:
        if merged and merged[-1]["act"] == sp["act"]:
            merged[-1]["end"] = sp["end"]
        else:
            merged.append(dict(sp))

    crossfade_ms = 650
    for idx, sp in enumerate(merged):
        act = sp["act"]
        stem_key = "hora_pico" if act in ("intro_hype", "hora_pico_drop", "finale") else act
        stem = tracks[stem_key]
        start_ms = int(round(sp["start"] * 1000))
        end_ms = int(round(sp["end"] * 1000))
        span_ms = max(200, end_ms - start_ms)

        # Pad edges for smooth crossfade
        pad_l = crossfade_ms if idx > 0 else 0
        pad_r = crossfade_ms if idx < len(merged) - 1 else 0
        need_ms = span_ms + pad_l + pad_r

        if act == "calm":
            off = (calm_off_ms + max(0, start_ms - pad_l)) % max(1000, len(stem) - need_ms - 1000)
        else:
            off = offsets_ms.get(act, 5000) % max(1000, len(stem) - need_ms - 1000)
        chunk = stem[off : off + need_ms]
        if len(chunk) < need_ms:
            chunk = (chunk * 2)[:need_ms]

        if act in ("horde", "intro_hype", "hora_pico_drop"):
            chunk = chunk.apply_gain(+1.8)
        elif act == "finale":
            chunk = chunk.apply_gain(+2.4)

        if idx == 0:
            chunk = chunk.fade_in(500)
        else:
            chunk = chunk.fade_in(crossfade_ms)

        if idx == len(merged) - 1:
            chunk = chunk.fade_out(1600)
        else:
            chunk = chunk.fade_out(crossfade_ms)

        place_at = max(0, start_ms - pad_l)
        music_master = music_master.overlay(chunk, position=place_at)

    # Smooth ducking under voice narration (-7.5 dB when speaking, full volume on title slams & finale)
    # Build gain envelope in 50ms chunks for click-free ducking
    step_ms = 50
    ducked = AudioSegment.empty()
    for pos in range(0, total_ms, step_ms):
        t_sec = pos / 1000.0
        in_voice = any((vs - 0.12) <= t_sec <= (ve + 0.15) for vs, ve in voice_windows)
        piece = music_master[pos : pos + step_ms]
        if in_voice:
            piece = piece.apply_gain(-7.5)
        ducked += piece

    ducked = ducked[:total_ms]
    voice_padded = voice_track[:total_ms]
    if len(voice_padded) < total_ms:
        voice_padded += AudioSegment.silent(duration=total_ms - len(voice_padded))

    voice_padded.export(str(out_voice_mp3), format="mp3", bitrate="192k")
    ducked.export(str(out_music_mp3), format="mp3", bitrate="192k")
    print(f"[Audio] Pistas maestras exportadas ({total_duration:.2f}s): voz + música 3 actos.")


def run(script_path: Path, work_dir: Path, hf_assets_dir: Path) -> dict:
    script = json.loads(script_path.read_text(encoding="utf-8"))
    narration = json.loads((work_dir / "narration_manifest.json").read_text(encoding="utf-8"))
    narr_by_id = {s["id"]: s for s in narration["segments"]}

    source_video = Path(script["source_video"])
    music_dir = Path(script["music_dir"])

    clips_out_dir = hf_assets_dir / "clips"
    audio_out_dir = hf_assets_dir / "audio"
    clips_out_dir.mkdir(parents=True, exist_ok=True)
    audio_out_dir.mkdir(parents=True, exist_ok=True)

    print("[Whisper] Cargando modelo faster-whisper (small, int8)...")
    model = WhisperModel("small", device="cpu", compute_type="int8")
    whisper_prompt = script.get(
        "whisper_prompt",
        "Villa del Chef, Vicuña, Valle de Elqui, Milagros del Chef, Nico, Pan Amasado.",
    )

    timeline_segments = []
    all_words = []
    act_spans = []
    voice_windows = []

    cursor = 0.0
    voice_master = AudioSegment.silent(duration=0)
    sfx_events = []

    for seg_idx, seg in enumerate(script["segments"]):
        seg_id = seg["id"]
        act = seg.get("act", "day")
        narr_info = narr_by_id[seg_id]
        wav_path = Path(narr_info["wav_path"])
        narr_dur = float(narr_info["duration"])

        seg_start = round(cursor, 3)

        # Optional HyperFrames Title Card slam before the gameplay clips
        title_card_info = None
        tc = seg.get("title_card")
        if tc:
            tc_dur = float(tc.get("duration", 1.8))
            title_card_info = {
                "start": round(cursor, 3),
                "duration": tc_dur,
                "kicker": tc.get("kicker", ""),
                "headline": tc.get("headline", ""),
                "style": tc.get("style", "sunrise"),
            }
            cursor += tc_dur

        has_voice = bool(narr_info.get("wav_path")) and narr_dur > 0.05
        seg_words = []

        if has_voice:
            voice_start = round(cursor, 3)
            print(f"[Whisper] Analizando tiempos de palabra para {seg_id}...")
            w_segments, _ = model.transcribe(
                str(wav_path),
                language="es",
                initial_prompt=whisper_prompt,
                word_timestamps=True,
                vad_filter=False,
            )
            for ws in w_segments:
                if not ws.words:
                    continue
                for w in ws.words:
                    w_text = w.word.strip()
                    if not w_text:
                        continue
                    entry = {
                        "word": w_text,
                        "start": round(voice_start + float(w.start), 3),
                        "end": round(voice_start + float(w.end), 3),
                        "segment_id": seg_id,
                    }
                    seg_words.append(entry)
                    all_words.append(entry)

            # Claude v5: el texto de los subtítulos sale del guion; Whisper solo aporta los tiempos.
            narr = seg.get("narration", "")
            script_text = " ".join(p["text"] for p in narr) if isinstance(narr, list) else str(narr)
            fixed = align_words_to_script(seg_words, script_text)
            if fixed:
                for w_old in seg_words:
                    all_words.remove(w_old)
                seg_words = fixed
                all_words.extend(fixed)

            wav_audio = AudioSegment.from_file(str(wav_path))
            voice_start_ms = max(0, int(round(voice_start * 1000)))
            need_len = voice_start_ms + len(wav_audio) + 500
            if len(voice_master) < need_len:
                voice_master += AudioSegment.silent(duration=need_len - len(voice_master))
            voice_master = voice_master.overlay(wav_audio, position=voice_start_ms)
            voice_windows.append((voice_start, voice_start + narr_dur))

        clips_def = seg.get("clips", [])
        if has_voice:
            beat_pad = 0.65 if act != "finale" else 0.40
            min_dur = float(seg.get("min_duration", 0.0))
            gameplay_total = max(narr_dur + beat_pad, len(clips_def) * 1.45, min_dur)
        else:
            gameplay_total = float(seg.get("silent_duration", max(3.6, len(clips_def) * 2.1)))

        # Distribute clip durations proportionally to their source spans (snappy indie pacing!)
        spans = [max(0.5, c["src_end"] - c["src_start"]) / c.get("speed", 1.0) for c in clips_def]
        span_sum = sum(spans) if spans else 1.0

        cut_clips = []
        clip_cursor = cursor
        for c_idx, c in enumerate(clips_def):
            c_dur = round(gameplay_total * (spans[c_idx] / span_sum), 3)
            # Ensure last clip closes cleanly at exact boundary
            if c_idx == len(clips_def) - 1:
                c_dur = round((cursor + gameplay_total) - clip_cursor, 3)

            clip_filename = f"{seg_id}_clip_{c_idx:02d}.mp4"
            clip_out = clips_out_dir / clip_filename
            print(f"[Whisper Cutter] Cortando {clip_filename}: src {c['src_start']}s-{c['src_end']}s -> {c_dur}s")
            cut_video_clip(
                source_video=source_video,
                out_mp4=clip_out,
                src_start=float(c["src_start"]),
                src_end=float(c["src_end"]),
                target_duration=c_dur,
                speed=float(c.get("speed", 1.15)),
            )
            cut_clips.append({
                "id": f"{seg_id}_clip_{c_idx:02d}",
                "asset_path": f"assets/clips/{clip_filename}",
                "start": round(clip_cursor, 3),
                "duration": c_dur,
                "zoom": float(c.get("zoom", 1.06)),
                "badge": c.get("badge", ""),
                "act": act,
            })
            for ev in c.get("sfx", []):  # Claude v5: efecto en un momento del clip (segundos de salida)
                sfx_events.append((clip_cursor + min(float(ev.get("t", 0.0)), max(0.0, c_dur - 0.1)), ev["name"]))
            clip_cursor = round(clip_cursor + c_dur, 3)

        cursor = round(clip_cursor, 3)

        # Optional Grand Finale Logo Outro
        outro_info = None
        if seg.get("outro_duration"):
            outro_dur = float(seg["outro_duration"])
            outro_info = {
                "start": round(cursor, 3),
                "duration": outro_dur,
            }
            cursor = round(cursor + outro_dur, 3)

        act_spans.append({
            "act": act,
            "start": seg_start,
            "end": cursor,
        })

        timeline_segments.append({
            "id": seg_id,
            "act": act,
            "start": seg_start,
            "end": cursor,
            "title_card": title_card_info,
            "clips": cut_clips,
            "outro": outro_info,
            "word_count": len(seg_words),
            "chapter": seg.get("chapter", ""),
        })

        # Claude v5: eventos de efectos de sonido (automáticos + definidos en el guion)
        if title_card_info:
            sfx_events.append((title_card_info["start"], "whoosh"))
            sfx_events.append((title_card_info["start"] + 0.18, "impact"))
        if act in ("horde", "hora_pico_drop"):
            for cc in cut_clips[1:]:
                sfx_events.append((cc["start"] - 0.12, "whoosh"))
        if outro_info:
            sfx_events.append((outro_info["start"] + 0.15, "impact"))
            sfx_events.append((outro_info["start"] + 0.55, "bell"))
        first_clip_t = cut_clips[0]["start"] if cut_clips else seg_start
        for ev in seg.get("sfx", []):
            sfx_events.append((first_clip_t + float(ev.get("t", 0.0)), ev["name"]))

    total_duration = round(cursor, 3)

    # Claude: "no_voice" = sin voz de IA (decision del dueno). Se conserva el ritmo y los
    # textos en pantalla que da la narracion, pero la voz no suena y la musica no baja.
    if script.get("no_voice"):
        voice_master = AudioSegment.silent(duration=int(total_duration * 1000) + 500)
        voice_windows = []

    # Mix voiceover + 3-act soundtrack with ducking
    voice_mp3 = audio_out_dir / "voice_master.mp3"
    music_mp3 = audio_out_dir / "music_master.mp3"
    build_soundtrack(
        music_dir=music_dir,
        act_spans=act_spans,
        voice_track=voice_master,
        voice_windows=voice_windows,
        total_duration=total_duration,
        out_voice_mp3=voice_mp3,
        out_music_mp3=music_mp3,
        music_plan=script.get("music_plan"),
        calm_bed=script.get("calm_bed"),
    )

    # Claude v5: mezclar efectos de sonido sobre la música (después del ducking)
    if sfx_events and script.get("sfx_enabled", True):
        from modules import sfx_lib
        music_seg = AudioSegment.from_file(str(music_mp3))
        cache = {}
        for t_ev, name in sorted(sfx_events):
            if name not in sfx_lib.LIB:
                continue
            if name not in cache:
                cache[name] = sfx_lib.render(name)
            music_seg = music_seg.overlay(cache[name], position=max(0, int(t_ev * 1000)))
        music_seg.export(str(music_mp3), format="mp3", bitrate="192k")
        print(f"[SFX] {len(sfx_events)} efectos de sonido mezclados.")

    timeline = {
        "project_title": script.get("project_title", "VILLA DEL CHEF"),
        "subtitle": script.get("subtitle", "VICUÑA · VALLE DE ELQUI"),
        "cta": script.get("cta", "PRÓXIMAMENTE"),
        "total_duration": total_duration,
        "voice_asset": "assets/audio/voice_master.mp3",
        "music_asset": "assets/audio/music_master.mp3",
        "segments": timeline_segments,
        "words": all_words,
        "end_question": script.get("end_question", ""),
    }

    out_json = work_dir / "whisper_timeline.json"
    out_json.write_text(json.dumps(timeline, indent=2, ensure_ascii=False), encoding="utf-8")
    print(f"[Whisper Cutter] Timeline completo generado: {total_duration:.2f}s, {len(all_words)} palabras.")
    return timeline


if __name__ == "__main__":
    base = Path(__file__).resolve().parent.parent
    run(base / "script_trailer.json", base / "work", base / "hf_trailer" / "assets")

