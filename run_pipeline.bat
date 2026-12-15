@echo off
set "PROJ=%~dp0"
set "PROJ=%PROJ:~0,-1%"
"C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe" -batchmode -quit -projectPath "%PROJ%" -executeMethod VillaDelChef.Core.Editor.CharacterPipelineEditor.BuildCharacterDatabaseAndAnimators -logFile "%~dp0Logs\pipeline_build.log"
echo Pipeline finished with code %ERRORLEVEL%
