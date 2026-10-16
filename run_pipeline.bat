@echo off
"C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe" -batchmode -quit -projectPath "D:\escritorio\My project" -executeMethod VillaDelChef.Core.Editor.CharacterPipelineEditor.BuildCharacterDatabaseAndAnimators -logFile "D:\escritorio\My project\Logs\pipeline_build.log"
echo Pipeline finished with code %ERRORLEVEL%
