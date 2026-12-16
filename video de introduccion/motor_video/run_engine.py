"""
Motor de Video Completo — Villa del Chef
Pipeline de 4 etapas:
  1) Microsoft Edge Narra   (edge-tts -> voz neuronal chilena es-CL-LorenzoNeural)
  2) Whisper Corta Video    (faster-whisper word_timestamps -> cortes exactos + mezcla musical 3 actos)
  3) Subtitula              (subtítulos cinéticos palabra por palabra + .srt)
  4) HyperFrames Anima      (composición HTML/GSAP 1920x1080 @ 30fps + render MP4)
"""
import argparse
import os
import shutil
import subprocess
import sys
from pathlib import Path

BASE_DIR = Path(__file__).resolve().parent
sys.path.insert(0, str(BASE_DIR))

from modules import edge_narrator, whisper_cutter, subtitle_builder, hyperframes_builder


def ensure_ffmpeg_in_path() -> None:
    if shutil.which("ffmpeg") and shutil.which("ffprobe"):
        return
    # Look in standard Windows WinGet packages path for Gyan.FFmpeg
    winget_links = Path.home() / "AppData/Local/Microsoft/WinGet/Links"
    if winget_links.exists():
        os.environ["PATH"] = str(winget_links) + os.pathsep + os.environ.get("PATH", "")
    if shutil.which("ffmpeg") and shutil.which("ffprobe"):
        return
    winget_pkgs = Path.home() / "AppData/Local/Microsoft/WinGet/Packages"
    if winget_pkgs.exists():
        for exe in winget_pkgs.rglob("ffmpeg.exe"):
            os.environ["PATH"] = str(exe.parent) + os.pathsep + os.environ.get("PATH", "")
            break


def run_cmd(cmd: list[str], cwd: Path, check: bool = True) -> subprocess.CompletedProcess:
    print(f"[CMD] {' '.join(cmd)}")
    res = subprocess.run(cmd, cwd=str(cwd), shell=(os.name == "nt"))
    if check and res.returncode != 0:
        raise RuntimeError(f"Comando falló con código {res.returncode}: {' '.join(cmd)}")
    return res


def main() -> None:
    parser = argparse.ArgumentParser(description="Motor de Video Villa del Chef (4 módulos)")
    parser.add_argument("--script", default=str(BASE_DIR / "script_trailer.json"))
    parser.add_argument("--output-name", default="Villa_del_Chef_Trailer_OFICIAL", help="Nombre base del MP4 y SRT final")
    parser.add_argument("--skip-render", action="store_true", help="Solo genera assets, subtítulos y HTML sin renderizar MP4")
    parser.add_argument("--fps", type=int, default=30)
    parser.add_argument("--workers", type=int, default=4)
    args = parser.parse_args()

    ensure_ffmpeg_in_path()
    script_path = Path(args.script)
    work_dir = BASE_DIR / "work"
    hf_dir = BASE_DIR / "hf_trailer"
    hf_assets = hf_dir / "assets"
    work_dir.mkdir(parents=True, exist_ok=True)
    hf_assets.mkdir(parents=True, exist_ok=True)

    print("=" * 64)
    print("  MOTOR DE VIDEO — VILLA DEL CHEF")
    print("  1) Edge TTS  ->  2) Whisper Cut  ->  3) Subtitles  ->  4) HyperFrames")
    print("=" * 64)

    # Etapa 1: Microsoft Edge Narra
    edge_narrator.run(script_path, work_dir)

    # Etapa 2: Whisper Corta Video + Banda Sonora Dinámica 3 Actos
    whisper_cutter.run(script_path, work_dir, hf_assets)

    # Etapa 3: Subtitula (cinéticos + .srt)
    subtitle_builder.build_subtitles(work_dir)

    # Etapa 4: HyperFrames Anima (composición HTML/GSAP)
    hyperframes_builder.build_hyperframes_composition(script_path, work_dir, hf_dir)

    if args.skip_render:
        print("[OK] Pipeline completado sin render (--skip-render).")
        return

    # Validación con HyperFrames check
    print("[HyperFrames] Validando composición con hyperframes check...")
    run_cmd(["npx", "hyperframes", "check"], cwd=hf_dir, check=False)

    # Render determinista a MP4 (usando caché en D: para no llenar C:)
    renders_dir = hf_dir / "renders"
    renders_dir.mkdir(parents=True, exist_ok=True)
    out_mp4 = renders_dir / f"{args.output_name}.mp4"
    cache_dir = BASE_DIR / "hf_cache"
    cache_dir.mkdir(parents=True, exist_ok=True)

    print(f"[HyperFrames] Renderizando MP4 final ({args.fps} fps, {args.workers} workers)...")
    run_cmd(
        [
            "npx",
            "hyperframes",
            "render",
            "--fps", str(args.fps),
            "--quality", "high",
            "--workers", str(args.workers),
            "--frames-cache-dir", str(cache_dir),
            "--gpu",          # Claude v3: codificación con la NVIDIA RTX (NVENC)
            "--browser-gpu",  # Claude v3: Chrome dibuja los cuadros con la GPU
            "--output", str(out_mp4),
        ],
        cwd=hf_dir,
        check=True,
    )

    # Copiar el tráiler final y los subtítulos a la carpeta principal del usuario
    user_root = BASE_DIR.parent
    final_dest = user_root / f"{args.output_name}.mp4"
    srt_dest = user_root / f"{args.output_name}.srt"
    shutil.copy2(out_mp4, final_dest)
    shutil.copy2(work_dir / "trailer_subtitles.srt", srt_dest)

    print("=" * 64)
    print(f"  ¡LISTO! Tráiler final generado en:\n  {final_dest}")
    print(f"  Subtítulos .srt:\n  {srt_dest}")
    print("=" * 64)


if __name__ == "__main__":
    main()

