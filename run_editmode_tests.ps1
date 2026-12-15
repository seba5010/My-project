$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = $PSScriptRoot
$log = Join-Path $PSScriptRoot 'unity_test_runner.log'
$xml = Join-Path $PSScriptRoot 'Reports\EditModeTestResults.xml'

Write-Host "Iniciando ejecucion de EditMode Tests en Unity..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode -projectPath `"$project`" -runTests -testPlatform EditMode -testResults `"$xml`" -logFile `"$log`"" -PassThru -Wait
Write-Host "Unity EditMode tests completados con exit code: $($process.ExitCode)"
