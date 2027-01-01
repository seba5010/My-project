@echo off
chcp 65001 >nul
title Villa del Chef - Servidor (no cerrar)
cd /d "%~dp0"
if not exist ".venv\Scripts\python.exe" (
  echo Primero abre 1_INSTALAR.bat
  pause
  exit /b 1
)
".venv\Scripts\python.exe" servidor.py iniciar
pause
