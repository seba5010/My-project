@echo off
if exist "Temp\UnityLockfile" del /f /q "Temp\UnityLockfile"
if exist "D:\escritorio\My" del /f /q "D:\escritorio\My"
echo Starting Unity EditMode tests via batch...
"C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe" -batchmode -projectPath "D:\escritorio\My project" -runTests -testPlatform EditMode -testResults "D:\escritorio\My project\Reports\EditModeTestResults.xml" -logFile "D:\escritorio\My project\unity_test_runner.log"
echo Unity completed with exit code %ERRORLEVEL%
exit /b %ERRORLEVEL%
