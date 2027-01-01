@echo off
chcp 65001 >nul
cd /d "%~dp0"
powershell -NoProfile -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut([Environment]::GetFolderPath('Startup')+'\Servidor Villa del Chef.lnk'); $s.TargetPath='%~dp02_INICIAR_SERVIDOR.bat'; $s.WorkingDirectory='%~dp0'; $s.Save()" && echo Listo: el servidor partira solo cuando entres a Windows.
pause
