#!/bin/bash
# HyperFrames con el ffmpeg y el ffprobe guardados en el disco D. Uso: hf.sh [-7] comando ...   (-7 = carpeta entrega_720)
export HYPERFRAMES_FFMPEG_PATH='D:\herramientas\pylibs\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe' HYPERFRAMES_FFPROBE_PATH='D:\herramientas\ffprobe\package\ffprobe.exe'
export HYPERFRAMES_NO_TELEMETRY=1 DO_NOT_TRACK=1
d="$(dirname "$0")"; [ "$1" = "-7" ] && { d="$d/entrega_720"; shift; }
cd "$d" && node /c/Users/seba5/.claude/skills/hyperframes/scripts/plugin-cli.mjs "$@"
