$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\juego creado\My project"
$log = "$projectPath\Reports\L4_12\LANZ\servicio_e2e_unity.log"
while (Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*\Editor\Unity.exe" }) { Start-Sleep 20 }
$p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -executeMethod VillaDelChef.EditorTools.ServicioE2EPlayModeRunner.RunFromBatch -logFile `"$log`"" -PassThru; $p.WaitForExit()
"EXIT $($p.ExitCode)"
Get-Content "$projectPath\Reports\L4_12\LANZ\servicio_e2e_playmode.txt"
