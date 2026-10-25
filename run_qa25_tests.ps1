$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_qa25_tests.log"
$method = "VillaDelChef.Tests.Editor.GameplayMasterQA25Tests.RunMasterQA25"

Write-Host "Iniciando Bateria QA-01 a QA-25 en Unity 6..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-logFile", "`"$log`"", "-executeMethod", $method -PassThru -Wait
Write-Host "Unity ejecucion completada con exit code: $($process.ExitCode)"

if (Test-Path $log) {
    Get-Content $log | Select-String -Pattern "QA-|PASS|FAIL|CERTIFICACION|COMPLETADA"
}
