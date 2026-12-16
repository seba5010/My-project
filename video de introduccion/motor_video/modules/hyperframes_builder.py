"""
Módulo 1: HyperFrames Anima
Genera la composición HTML/CSS/GSAP determinista 1920x1080 @ 30fps para HyperFrames:
  - Tarjetas animadas de alto impacto (Amanecer Elqui, ¡Fuego en la Cocina!, Secretos del Valle)
  - Sprites reales pixel art de platos chilenos (rec_completo_italiano, rec_empanada_pino, etc.)
  - Clips de gameplay cortados por Whisper con zoom dinámico, marcos cinematográficos y badges
  - Subtítulos cinéticos sincronizados palabra por palabra con resaltado dorado
  - Gran Final animado de logo "VILLA DEL CHEF" con rayos de sol y platos orbitando
  - Audio separado (voz maestra + música en 3 actos) siguiendo el contrato oficial de HyperFrames
"""
import html
import json
import shutil
from pathlib import Path


FEATURED_DISHES = [
    "rec_completo_italiano.png",
    "rec_empanada_pino.png",
    "rec_cazuela.png",
    "rec_pan_amasado.png",
    "rec_pastel_choclo.png",
    "rec_mote_huesillos.png",
]


def copy_dish_assets(dishes_dir: Path, hf_assets_dir: Path) -> list[str]:
    out_dir = hf_assets_dir / "dishes"
    out_dir.mkdir(parents=True, exist_ok=True)
    copied = []
    for name in FEATURED_DISHES:
        src = dishes_dir / name
        if src.exists():
            shutil.copy2(src, out_dir / name)
            copied.append(f"assets/dishes/{name}")
    return copied


def build_hyperframes_composition(script_path: Path, work_dir: Path, hf_dir: Path) -> Path:
    script = json.loads(script_path.read_text(encoding="utf-8"))
    timeline = json.loads((work_dir / "whisper_timeline.json").read_text(encoding="utf-8"))
    captions = json.loads((work_dir / "captions.json").read_text(encoding="utf-8"))

    dishes = copy_dish_assets(Path(script["dishes_dir"]), hf_dir / "assets")
    total_dur = float(timeline["total_duration"])

    title_text = html.escape(timeline["project_title"])
    subtitle_text = html.escape(timeline["subtitle"])
    cta_text = html.escape(timeline["cta"])
    question_text = html.escape(timeline.get("end_question", ""))

    # Build HTML elements & GSAP tween instructions
    video_clips_html = []
    badge_clips_html = []
    card_clips_html = []
    caption_clips_html = []
    tween_js_lines = []

    # 1. Gameplay Video Clips + Corner Badges
    for seg in timeline["segments"]:
        for clip in seg["clips"]:
            cid = clip["id"]
            c_start = clip["start"]
            c_dur = clip["duration"]
            c_zoom = clip["zoom"]
            c_act = clip["act"]
            badge = html.escape(clip.get("badge", ""))

            video_clips_html.append(f'''
      <video
        id="{cid}"
        class="clip gameplay-video"
        src="{clip['asset_path']}"
        muted
        playsinline
        preload="auto"
        data-start="{c_start:.3f}"
        data-duration="{c_dur:.3f}"
        data-track-index="0"
      ></video>''')

            # Subtle energetic punch-in zoom on each clip
            tween_js_lines.append(
                f'tl.fromTo("#{cid}", {{ scale: 1.0 }}, {{ scale: {c_zoom:.3f}, duration: {c_dur:.3f}, ease: "power1.out" }}, {c_start:.3f});'
            )

            # Flash transition on rush/finale cuts for Cult-of-the-Lamb punch
            if c_act in ("horde", "finale"):
                # Claude v3: immediateRender:false evita que el destello quede pegado
                # al 42 % encima del video (causa del velo gris en v2).
                tween_js_lines.append(
                    f'tl.fromTo("#impact-flash", {{ opacity: 0.30 }}, {{ opacity: 0, duration: 0.14, ease: "power2.out", immediateRender: false }}, {c_start:.3f});'
                )

            # Claude v3: el video original ya trae sus propios títulos arriba;
            # las insignias los tapaban. Solo se muestran si el clip pide badge_safe.
            if badge and clip.get("badge_safe"):
                bid = f"badge_{cid}"
                act_cls = f"badge-{c_act}"
                badge_clips_html.append(f'''
      <div id="{bid}" class="clip badge-host" data-start="{c_start:.3f}" data-duration="{c_dur:.3f}" data-track-index="1" data-track-kind="graphics">
        <div class="badge-pill {act_cls}">
          <span class="badge-dot"></span>
          <span class="badge-label">{badge}</span>
        </div>
      </div>''')
                tween_js_lines.append(
                    f'tl.fromTo("#{bid} .badge-pill", {{ x: -48, opacity: 0 }}, {{ x: 0, opacity: 1, duration: 0.24, ease: "back.out(1.7)" }}, {c_start:.3f});'
                )
                fade_out_t = max(c_start + 0.25, c_start + c_dur - 0.18)
                tween_js_lines.append(
                    f'tl.to("#{bid} .badge-pill", {{ opacity: 0, x: -24, duration: 0.16, ease: "power2.in" }}, {fade_out_t:.3f});'
                )

        # Claude v5: rótulo de capítulo animado (esquina inferior izquierda, sobre la franja)
        chap = html.escape(seg.get("chapter", "") or "")
        if chap and seg["clips"]:
            ch_start = seg["clips"][0]["start"] + 0.2
            # Claude v5b: el rótulo entra, se lee y se va (no tapa textos de la UI del juego)
            ch_dur = min(2.8, max(1.2, sum(c["duration"] for c in seg["clips"]) - 0.45))
            ch_id = f"chap_{seg['id']}"
            badge_clips_html.append(f'''
      <div id="{ch_id}" class="clip chapter-host" data-start="{ch_start:.3f}" data-duration="{ch_dur:.3f}" data-track-index="1" data-track-kind="graphics">
        <div class="chapter-bar"></div>
        <div class="chapter-label">{chap}</div>
      </div>''')
            tween_js_lines.append(f'tl.fromTo("#{ch_id} .chapter-bar", {{ scaleX: 0 }}, {{ scaleX: 1, duration: 0.32, ease: "power3.out", transformOrigin: "left center" }}, {ch_start:.3f});')
            tween_js_lines.append(f'tl.fromTo("#{ch_id} .chapter-label", {{ x: -40, opacity: 0 }}, {{ x: 0, opacity: 1, duration: 0.34, ease: "back.out(1.8)" }}, {ch_start + 0.08:.3f});')
            tween_js_lines.append(f'tl.to("#{ch_id}", {{ opacity: 0, duration: 0.2, ease: "power2.in" }}, {ch_start + ch_dur - 0.22:.3f});')
        # Claude v5: destello de luz cálida al cambiar de parte (día→noche, cierre)
        if seg.get("act") in ("night", "finale", "hora_pico_drop") and seg["clips"]:
            lk_t = seg["clips"][0]["start"]
            tween_js_lines.append(f'tl.fromTo("#light-leak", {{ opacity: 0, x: -260 }}, {{ opacity: 0.55, x: 0, duration: 0.35, ease: "power2.out", immediateRender: false }}, {max(0, lk_t - 0.2):.3f});')
            tween_js_lines.append(f'tl.to("#light-leak", {{ opacity: 0, x: 220, duration: 0.6, ease: "power2.in" }}, {lk_t + 0.15:.3f});')

        # 2. Title Cards (Sunrise / Rush / Night)
        tc = seg.get("title_card")
        if tc:
            tc_id = f"card_{seg['id']}"
            tc_start = tc["start"]
            tc_dur = tc["duration"]
            tc_style = tc["style"]
            kicker = html.escape(tc["kicker"])
            headline = html.escape(tc["headline"])

            dish_imgs = ""
            if dishes:
                pick = dishes[:3] if tc_style == "sunrise" else dishes[1:4] if tc_style == "rush" else dishes[3:6]
                for d_idx, d_src in enumerate(pick):
                    dish_imgs += f'<img class="card-dish dish-{d_idx}" src="{d_src}" alt="" />'

            card_clips_html.append(f'''
      <div id="{tc_id}" class="clip card-host" data-start="{tc_start:.3f}" data-duration="{tc_dur:.3f}" data-track-index="2" data-track-kind="graphics">
        <div class="title-card card-{tc_style}">
          <div class="card-rays"></div>
          <div class="card-inner">
            <div class="card-kicker">{kicker}</div>
            <div class="card-headline">{headline}</div>
            <div class="card-dishes">{dish_imgs}</div>
          </div>
        </div>
      </div>''')

            tween_js_lines.append(
                f'tl.fromTo("#{tc_id} .card-kicker", {{ y: -26, opacity: 0 }}, {{ y: 0, opacity: 1, duration: 0.28, ease: "power3.out" }}, {tc_start + 0.08:.3f});'
            )
            tween_js_lines.append(
                f'tl.fromTo("#{tc_id} .card-headline", {{ scale: 0.62, opacity: 0 }}, {{ scale: 1, opacity: 1, duration: 0.36, ease: "back.out(2.0)" }}, {tc_start + 0.16:.3f});'
            )
            tween_js_lines.append(
                f'tl.fromTo("#{tc_id} .card-dish", {{ y: 50, scale: 0.4, opacity: 0 }}, {{ y: 0, scale: 1, opacity: 1, duration: 0.34, stagger: 0.08, ease: "back.out(2.2)" }}, {tc_start + 0.28:.3f});'
            )
            tween_js_lines.append(
                f'tl.to("#{tc_id} .card-rays", {{ rotation: 38, duration: {tc_dur:.3f}, ease: "none" }}, {tc_start:.3f});'
            )
            exit_t = max(tc_start + 0.4, tc_start + tc_dur - 0.22)
            tween_js_lines.append(
                f'tl.to("#{tc_id} .title-card", {{ opacity: 0, scale: 1.06, duration: 0.20, ease: "power2.in" }}, {exit_t:.3f});'
            )

        # 3. Grand Finale Logo Slam
        outro = seg.get("outro")
        if outro:
            o_start = outro["start"]
            o_dur = outro["duration"]
            orbit_html = ""
            for d_idx, d_src in enumerate(dishes):
                orbit_html += f'<img class="finale-dish fdish-{d_idx}" src="{d_src}" alt="" />'

            card_clips_html.append(f'''
      <div id="finale_card" class="clip card-host" data-start="{o_start:.3f}" data-duration="{o_dur:.3f}" data-track-index="2" data-track-kind="graphics">
        <div class="finale-bg">
          <div class="finale-rays"></div>
          <div class="finale-dishes-row">{orbit_html}</div>
          <div class="finale-center">
            <div class="finale-badge">★ PROYECTO EN DESARROLLO · PIXEL ART ★</div>
            <div class="finale-logo">{title_text}</div>
            <div class="finale-sub">{subtitle_text}</div>
            <div class="finale-cta">{cta_text}</div>
            <div class="finale-question">{question_text}</div>
          </div>
        </div>
      </div>''')

            tween_js_lines.append(
                f'tl.fromTo("#finale_card .finale-bg", {{ opacity: 0 }}, {{ opacity: 1, duration: 0.35, ease: "power2.out" }}, {o_start:.3f});'
            )
            tween_js_lines.append(
                f'tl.fromTo("#finale_card .finale-logo", {{ scale: 0.5, y: 30, opacity: 0 }}, {{ scale: 1, y: 0, opacity: 1, duration: 0.55, ease: "back.out(1.9)" }}, {o_start + 0.15:.3f});'
            )
            tween_js_lines.append(
                f'tl.fromTo("#finale_card .finale-sub", {{ y: 20, opacity: 0 }}, {{ y: 0, opacity: 1, duration: 0.40, ease: "power3.out" }}, {o_start + 0.45:.3f});'
            )
            tween_js_lines.append(
                f'tl.fromTo("#finale_card .finale-dish", {{ y: 40, scale: 0.3, opacity: 0 }}, {{ y: 0, scale: 1, opacity: 1, duration: 0.42, stagger: 0.08, ease: "back.out(2.1)" }}, {o_start + 0.55:.3f});'
            )
            tween_js_lines.append(
                f'tl.fromTo("#finale_card .finale-cta", {{ scale: 0.7, opacity: 0 }}, {{ scale: 1, opacity: 1, duration: 0.38, ease: "back.out(2.0)" }}, {o_start + 1.05:.3f});'
            )
            tween_js_lines.append(
                f'tl.to("#finale_card .finale-rays", {{ rotation: 60, duration: {o_dur:.3f}, ease: "none" }}, {o_start:.3f});'
            )
            tween_js_lines.append(
                f'tl.fromTo("#finale_card .finale-question", {{ y: 16, opacity: 0 }}, {{ y: 0, opacity: 1, duration: 0.4, ease: "power3.out" }}, {o_start + 1.6:.3f});'
            )

    # 4. Kinetic Whisper Subtitles (word-by-word highlight!)
    for g in captions["groups"]:
        gid = g["id"]
        g_start = g["start"]
        g_dur = g["duration"]
        word_spans = []
        for w_idx, w in enumerate(g["words"]):
            wid = f"{gid}_w{w_idx}"
            w_txt = html.escape(w["word"])
            word_spans.append(f'<span id="{wid}" class="cap-word">{w_txt}</span>')
            w_s = max(g_start, w["start"])
            w_e = max(w_s + 0.08, w["end"])
            tween_js_lines.append(
                f'tl.to("#{wid}", {{ color: "#FFD166", scale: 1.08, duration: 0.08, ease: "power2.out" }}, {w_s:.3f});'
            )
            tween_js_lines.append(
                f'tl.to("#{wid}", {{ color: "#FFFDF7", scale: 1.0, duration: 0.10, ease: "power1.in" }}, {w_e:.3f});'
            )

        caption_clips_html.append(f'''
      <div id="{gid}" class="clip caption-host" data-start="{g_start:.3f}" data-duration="{g_dur:.3f}" data-track-index="3" data-track-kind="captions">
        <div class="caption-box">{' '.join(word_spans)}</div>
      </div>''')
        tween_js_lines.append(
            f'tl.fromTo("#{gid} .caption-box", {{ y: 18, opacity: 0, scale: 0.94 }}, {{ y: 0, opacity: 1, scale: 1, duration: 0.14, ease: "back.out(1.6)" }}, {g_start:.3f});'
        )

    index_html = f'''<!doctype html>
<html lang="es">
  <head>
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=1920, height=1080" />
    <script src="https://cdn.jsdelivr.net/npm/gsap@3.15.0/dist/gsap.min.js"></script>
    <style>
      :root {{
        --ground: #120c08;
        --cream: #fffdf7;
        --gold: #ffd166;
        --amber: #f4a261;
        --chili: #e63946;
        --night: #1d2d50;
        --font-display: "Segoe UI", "Trebuchet MS", Arial, sans-serif;
      }}
      * {{
        margin: 0;
        padding: 0;
        box-sizing: border-box;
      }}
      html, body {{
        width: 1920px;
        height: 1080px;
        overflow: hidden;
        background: var(--ground);
        font-family: var(--font-display);
      }}
      #root {{
        position: relative;
        width: 1920px;
        height: 1080px;
        overflow: hidden;
        background: var(--ground);
      }}

      /* Gameplay clips */
      .gameplay-video {{
        position: absolute;
        inset: 0;
        width: 1920px;
        height: 1080px;
        object-fit: cover;
        z-index: 1;
      }}

      /* Subtle cinematic frame & vignette */
      .vignette-layer {{
        position: absolute;
        inset: 0;
        z-index: 5;
        pointer-events: none;
        background: radial-gradient(ellipse at center, rgba(0,0,0,0) 70%, rgba(12,7,4,0.30) 100%);
      }}
      .letterbox-top, .letterbox-bot {{
        position: absolute;
        left: 0;
        width: 1920px;
        height: 36px;
        background: #0e0906;
        z-index: 6;
        pointer-events: none;
      }}
      .letterbox-top {{ top: 0; }}
      .letterbox-bot {{ bottom: 0; }}

      #impact-flash {{
        position: absolute;
        inset: 0;
        background: #fff7e6;
        opacity: 0;
        z-index: 12;
        pointer-events: none;
      }}

      /* Corner badges */
      .badge-host {{
        position: absolute;
        top: 68px;
        left: 72px;
        z-index: 15;
        pointer-events: none;
      }}
      .badge-pill {{
        display: inline-flex;
        align-items: center;
        gap: 20px;
        padding: 14px 28px;
        border-radius: 999px;
        border: 3px solid rgba(255, 209, 102, 0.9);
        background: rgba(24, 15, 10, 0.86);
        box-shadow: 0 10px 28px rgba(0, 0, 0, 0.55);
      }}
      .badge-pill.badge-horde {{
        border-color: #ff6b6b;
        background: rgba(58, 12, 16, 0.90);
      }}
      .badge-pill.badge-night {{
        border-color: #72efdd;
        background: rgba(15, 23, 48, 0.90);
      }}
      .badge-dot {{
        width: 14px;
        height: 14px;
        border-radius: 50%;
        background: var(--gold);
      }}
      .badge-pill.badge-horde .badge-dot {{ background: #ff6b6b; }}
      .badge-pill.badge-night .badge-dot {{ background: #72efdd; }}
      .badge-label {{
        color: var(--cream);
        font-size: 28px;
        font-weight: 900;
        letter-spacing: 0.08em;
        text-transform: uppercase;
      }}

      /* Animated Title Cards */
      .card-host {{
        position: absolute;
        inset: 0;
        z-index: 20;
      }}
      .title-card {{
        position: relative;
        width: 1920px;
        height: 1080px;
        display: flex;
        align-items: center;
        justify-content: center;
        overflow: hidden;
      }}
      .card-sunrise {{
        background: radial-gradient(circle at 50% 45%, #5c2c16 0%, #2b1309 62%, #140804 100%);
      }}
      .card-rush {{
        background: radial-gradient(circle at 50% 45%, #8f1d24 0%, #3d090e 60%, #170305 100%);
      }}
      .card-night {{
        background: radial-gradient(circle at 50% 45%, #233966 0%, #0f1a33 62%, #070c18 100%);
      }}
      .card-rays {{
        position: absolute;
        width: 2400px;
        height: 2400px;
        opacity: 0.16;
        background: repeating-conic-gradient(
          from 0deg,
          rgba(255, 209, 102, 0.9) 0deg 10deg,
          transparent 10deg 24deg
        );
      }}
      .card-night .card-rays {{
        background: repeating-conic-gradient(
          from 0deg,
          rgba(114, 239, 221, 0.7) 0deg 8deg,
          transparent 8deg 24deg
        );
      }}
      .card-inner {{
        position: relative;
        z-index: 2;
        display: flex;
        flex-direction: column;
        align-items: center;
        text-align: center;
        gap: 24px;
        padding: 0 120px;
      }}
      .card-kicker {{
        color: var(--gold);
        font-size: 36px;
        font-weight: 800;
        letter-spacing: 0.24em;
        text-transform: uppercase;
        padding: 10px 30px;
        border-radius: 999px;
        background: rgba(0, 0, 0, 0.35);
        border: 2px solid rgba(255, 209, 102, 0.55);
      }}
      .card-headline {{
        color: var(--cream);
        font-size: 116px;
        font-weight: 900;
        letter-spacing: -0.02em;
        line-height: 1.02;
        text-shadow: 0 10px 0 rgba(0, 0, 0, 0.5), 0 22px 45px rgba(0, 0, 0, 0.65);
      }}
      .card-dishes {{
        display: flex;
        align-items: center;
        justify-content: center;
        gap: 44px;
        margin-top: 16px;
      }}
      .card-dish {{
        width: 128px;
        height: 128px;
        image-rendering: pixelated;
        filter: drop-shadow(0 14px 18px rgba(0, 0, 0, 0.65));
      }}

      /* Grand Finale Logo Card */
      .finale-bg {{
        position: relative;
        width: 1920px;
        height: 1080px;
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        background: radial-gradient(circle at 50% 44%, #6e3514 0%, #2c1408 58%, #120804 100%);
        overflow: hidden;
      }}
      .finale-rays {{
        position: absolute;
        width: 2600px;
        height: 2600px;
        opacity: 0.20;
        background: repeating-conic-gradient(
          from 0deg,
          rgba(255, 209, 102, 1) 0deg 9deg,
          transparent 9deg 22deg
        );
      }}
      .finale-center {{
        position: relative;
        z-index: 3;
        display: flex;
        flex-direction: column;
        align-items: center;
        gap: 20px;
      }}
      .finale-badge {{
        color: #1c0f08;
        background: var(--gold);
        font-size: 28px;
        font-weight: 900;
        letter-spacing: 0.16em;
        padding: 10px 30px;
        border-radius: 999px;
        box-shadow: 0 8px 24px rgba(0, 0, 0, 0.45);
      }}
      .finale-logo {{
        color: var(--cream);
        font-size: 148px;
        font-weight: 900;
        letter-spacing: 0.02em;
        line-height: 1;
        text-shadow: 0 12px 0 #7a2e0e, 0 24px 55px rgba(0, 0, 0, 0.75);
      }}
      .finale-sub {{
        color: var(--gold);
        font-size: 44px;
        font-weight: 800;
        letter-spacing: 0.28em;
      }}
      .finale-cta {{
        margin-top: 22px;
        color: var(--cream);
        background: #d62828;
        border: 4px solid var(--gold);
        font-size: 40px;
        font-weight: 900;
        letter-spacing: 0.18em;
        padding: 18px 56px;
        border-radius: 18px;
        box-shadow: 0 14px 36px rgba(0, 0, 0, 0.6);
      }}
      .finale-dishes-row {{
        position: relative;
        z-index: 3;
        display: flex;
        gap: 38px;
        margin-bottom: 24px;
      }}
      .finale-dish {{
        width: 112px;
        height: 112px;
        image-rendering: pixelated;
        filter: drop-shadow(0 12px 16px rgba(0, 0, 0, 0.65));
      }}

      /* Claude v5: capítulos, grano y destello */
      .chapter-host {{
        position: absolute;
        left: 64px;
        bottom: 250px;
        z-index: 16;
        pointer-events: none;
      }}
      .chapter-bar {{
        position: absolute;
        left: 0; top: 0; bottom: 0;
        width: 100%;
        background: linear-gradient(90deg, rgba(214,40,40,0.95), rgba(214,40,40,0.75));
        border-left: 8px solid var(--gold);
        border-radius: 6px;
        box-shadow: 0 10px 26px rgba(0,0,0,0.5);
      }}
      .chapter-label {{
        position: relative;
        padding: 12px 30px 12px 26px;
        color: var(--cream);
        font-size: 40px;
        font-weight: 900;
        letter-spacing: 0.12em;
        text-transform: uppercase;
        text-shadow: 0 3px 0 rgba(0,0,0,0.45);
        white-space: nowrap;
      }}
      .grain-layer {{
        position: absolute;
        inset: 0;
        z-index: 7;
        pointer-events: none;
        opacity: 0.07;
        mix-blend-mode: overlay;
        background-image: url("data:image/svg+xml;utf8,<svg xmlns='http://www.w3.org/2000/svg' width='240' height='240'><filter id='n'><feTurbulence type='fractalNoise' baseFrequency='0.9' numOctaves='2' stitchTiles='stitch'/></filter><rect width='240' height='240' filter='url(%23n)'/></svg>");
      }}
      #light-leak {{
        position: absolute;
        inset: -10%;
        z-index: 11;
        pointer-events: none;
        opacity: 0;
        mix-blend-mode: screen;
        background: radial-gradient(ellipse at 20% 30%, rgba(255,170,80,0.9) 0%, rgba(255,120,40,0.35) 30%, rgba(0,0,0,0) 60%);
      }}
      .finale-question {{
        margin-top: 18px;
        color: var(--gold);
        font-size: 38px;
        font-weight: 800;
        letter-spacing: 0.02em;
        text-shadow: 0 4px 0 rgba(0,0,0,0.6);
      }}

      /* Kinetic Subtitles (Whisper word-synced) */
      /* Claude v3: franja inferior opaca que tapa el rótulo propio del video
         original mientras habla la narradora (antes se encimaban dos textos). */
      .caption-host {{
        position: absolute;
        left: 0;
        right: 0;
        bottom: 0;
        height: 230px;
        z-index: 30;
        display: flex;
        align-items: flex-end;
        justify-content: center;
        padding: 0 192px 58px;
        pointer-events: none;
        background: linear-gradient(to bottom, rgba(16,10,6,0) 0%, rgba(16,10,6,0.97) 28%, rgba(16,10,6,1) 42%);
      }}
      .caption-box {{
        display: inline-flex;
        flex-wrap: wrap;
        justify-content: center;
        gap: 20px;
        padding: 16px 34px;
        border-radius: 20px;
        background: rgba(16, 10, 6, 0.84);
        border: 2px solid rgba(255, 209, 102, 0.48);
        box-shadow: 0 12px 32px rgba(0, 0, 0, 0.65);
      }}
      .cap-word {{
        display: inline-block;
        color: var(--cream);
        font-size: 50px;
        font-weight: 900;
        letter-spacing: 0.01em;
        text-shadow: 0 4px 0 rgba(0, 0, 0, 0.85);
      }}
    </style>
  </head>
  <body>
    <div
      id="root"
      data-composition-id="main"
      data-start="0"
      data-duration="{total_dur:.3f}"
      data-width="1920"
      data-height="1080"
    >
      <!-- Gameplay Clips (Whisper-timed) -->
      {''.join(video_clips_html)}

      <!-- Cinematic Vignette & Letterbox -->
      <div class="vignette-layer" data-layout-allow-overlap></div>
      <div class="letterbox-top" data-layout-allow-overlap></div>
      <div class="letterbox-bot" data-layout-allow-overlap></div>
      <div id="impact-flash" data-layout-allow-overlap></div>
      <div id="light-leak" data-layout-allow-overlap></div>
      <div class="grain-layer" data-layout-allow-overlap></div>

      <!-- Dynamic Corner Badges -->
      {''.join(badge_clips_html)}

      <!-- HyperFrames Title Cards & Finale -->
      {''.join(card_clips_html)}

      <!-- Kinetic Subtitles (Whisper word-by-word) -->
      {''.join(caption_clips_html)}

      <!-- Master Audio Tracks (Voiceover + 3-Act Ducked Music) -->
      <audio
        id="voice-track"
        class="clip"
        src="{timeline['voice_asset']}"
        data-start="0"
        data-duration="{total_dur:.3f}"
        data-track-index="4"
      ></audio>
      <audio
        id="music-track"
        class="clip"
        src="{timeline['music_asset']}"
        data-start="0"
        data-duration="{total_dur:.3f}"
        data-track-index="5"
      ></audio>
    </div>

    <script>
      const tl = gsap.timeline({{ paused: true }});
      {chr(10).join('      ' + line for line in tween_js_lines)}
      window.__timelines = window.__timelines || {{}};
      window.__timelines["main"] = tl;
      tl.seek(0);
    </script>
  </body>
</html>
'''

    out_html = hf_dir / "index.html"
    out_html.write_text(index_html, encoding="utf-8")
    print(f"[HyperFrames] Composición generada en {out_html} ({total_dur:.2f}s)")
    return out_html


if __name__ == "__main__":
    base = Path(__file__).resolve().parent.parent
    build_hyperframes_composition(base / "script_trailer.json", base / "work", base / "hf_trailer")

