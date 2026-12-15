@echo off
set "PROJ=%~dp0"
set "PROJ=%PROJ:~0,-1%"
if exist "Temp\UnityLockfile" del /f /q "Temp\UnityLockfile"
if exist "D:\escritorio\My" del /f /q "D:\escritorio\My"
echo Starting Unity EditMode tests via batch...
"C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe" -batchmode -projectPath "%PROJ%" -runTests -testPlatform EditMode -testResults "%~dp0Reports\EditModeTestResults.xml" -logFile "%~dp0unity_test_runner.log"
echo Unity completed with exit code %ERRORLEVEL%
exit /b %ERRORLEVEL%
