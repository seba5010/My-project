@echo off
chcp 65001 >nul
title Villa del Chef - Instalar servidor
cd /d "%~dp0"
set "PY="
py -3 -c "import sys;sys.exit(sys.version_info<(3,10))" >nul 2>&1 && set "PY=py -3"
if not defined PY python -c "import sys;sys.exit(sys.version_info<(3,10))" >nul 2>&1 && set "PY=python"
if not defined PY (
  echo Falta Python 3.10 o mas nuevo. Instalalo desde https://www.python.org/downloads/
  echo Al instalar marca la casilla "Add python.exe to PATH" y vuelve a abrir este archivo.
  goto fin
)
echo [1/5] Preparando Python...
if not exist ".venv\Scripts\python.exe" %PY% -m venv .venv || goto error
echo [2/5] Instalando programas (necesita internet, tarda unos minutos)...
".venv\Scripts\python.exe" -m pip install --disable-pip-version-check -q -r requirements.txt || goto error
for %%w in (ruedas\salas_rs*.whl) do ".venv\Scripts\python.exe" -m pip install --disable-pip-version-check -q --force-reinstall "%%w" || goto error
echo [3/5] Creando los ajustes...
".venv\Scripts\python.exe" servidor.py ajustes || goto error
echo [4/5] Preparando la base de datos...
".venv\Scripts\python.exe" servidor.py respaldo || goto error
".venv\Scripts\python.exe" manage.py migrate --noinput || goto error
".venv\Scripts\python.exe" manage.py collectstatic --noinput -v 0 || goto error
echo [5/5] Cuenta de administrador
".venv\Scripts\python.exe" servidor.py administrador || goto error
echo.
echo LISTO. Ahora abre 2_INICIAR_SERVIDOR.bat
goto fin
:error
echo.
echo ALGO FALLO. Saca una foto de esta ventana y mandala.
:fin
echo.
pause
