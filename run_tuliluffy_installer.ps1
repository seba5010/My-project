$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\My project"
$logPath = "D:\escritorio\My project\Logs\tuliluffy_install.log"

if (-not (Test-Path "D:\escritorio\My project\Logs")) {
    New-Item -ItemType Directory -Path "D:\escritorio\My project\Logs" -Force | Out-Null
}

Write-Host "Ejecutando TuliluffyMasterInstaller.InstallAll en Unity 6..." -ForegroundColor Cyan

$proc = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$projectPath`"", "-executeMethod", "VillaDelChef.EditorTools.TuliluffyMasterInstaller.InstallAll", "-logFile", "`"$logPath`"" -PassThru -NoNewWindow

$proc.WaitForExit()

Write-Host "Unity terminó con código de salida: $($proc.ExitCode)" -ForegroundColor Yellow

if (Test-Path $logPath) {
    Get-Content $logPath | Select-String "Tuliluffy" | Select-Object -Last 30
}
exit $proc.ExitCode
