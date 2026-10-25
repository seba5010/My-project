$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\My project"
$logPath = "D:\escritorio\My project\Logs\tuliluffy_capture.log"

Write-Host "Ejecutando captura de evidencias visuales de Tuliluffy en Unity 6..." -ForegroundColor Cyan

$proc = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$projectPath`"", "-executeMethod", "VillaDelChef.EditorTools.TuliluffyEvidenceCaptureRunner.CaptureAllTuliluffyEvidence", "-logFile", "`"$logPath`"" -PassThru -NoNewWindow

$proc.WaitForExit()

Write-Host "Captura finalizada con exit code: $($proc.ExitCode)" -ForegroundColor Yellow

if (Test-Path $logPath) {
    Get-Content $logPath | Select-String "TuliluffyEvidence" | Select-Object -Last 20
}

exit $proc.ExitCode
