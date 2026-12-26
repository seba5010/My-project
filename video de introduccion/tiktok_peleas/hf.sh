#!/bin/bash
# HyperFrames con el ffmpeg y el ffprobe guardados en el disco D
export HYPERFRAMES_FFMPEG_PATH='D:\herramientas\pylibs\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe' HYPERFRAMES_FFPROBE_PATH='D:\herramientas\ffprobe\package\ffprobe.exe'
cd "$(dirname "$0")/hf" && node /c/Users/seba5/.claude/skills/hyperframes/scripts/plugin-cli.mjs "$@"
