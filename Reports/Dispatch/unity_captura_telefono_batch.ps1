$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\juego creado\My project"
$log = "$projectPath\Reports\QA_Capturas\telefono_unity.log"
while (Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*\Editor\Unity.exe" }) { Start-Sleep 15 }
Remove-Item "$projectPath\Temp\UnityLockfile" -ErrorAction SilentlyContinue
$p = Start-Process -FilePath $unity -ArgumentList "-batchmode -projectPath `"$projectPath`" -screen-width 1080 -screen-height 1920 -executeMethod VillaDelChef.EditorTools.PhoneAppsCaptureRunner.RunFromBatch -logFile `"$log`"" -PassThru
if (-not $p.WaitForExit(900000)) { Stop-Process -Id $p.Id -Force; "TIMEOUT" }
"EXIT $($p.ExitCode)"
