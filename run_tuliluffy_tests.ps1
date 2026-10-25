$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\My project"
$testResults = "D:\escritorio\My project\Logs\tuliluffy_test_results.xml"
$logPath = "D:\escritorio\My project\Logs\tuliluffy_tests.log"

Write-Host "Ejecutando pruebas EditMode de Tuliluffy V3 en Unity 6..." -ForegroundColor Cyan

$proc = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-projectPath", "`"$projectPath`"", "-runTests", "-testPlatform", "EditMode", "-testFilter", "VillaDelChef.EditorTools.Tests.TuliluffyIntegrationEditModeTests", "-testResults", "`"$testResults`"", "-logFile", "`"$logPath`"" -PassThru -NoNewWindow

$proc.WaitForExit()

Write-Host "Unity terminó con código de salida: $($proc.ExitCode)" -ForegroundColor Yellow

if (Test-Path $testResults) {
    [xml]$xml = Get-Content $testResults
    $passed = $xml.SelectNodes("//test-case[@result='Passed']").Count
    $failed = $xml.SelectNodes("//test-case[@result='Failed']").Count
    Write-Host "RESULTADOS TULILUFFY NUNIT: PASSED = $passed, FAILED = $failed" -ForegroundColor Green
} else {
    Write-Host "No se generó el archivo de resultados XML" -ForegroundColor Red
}

exit $proc.ExitCode
