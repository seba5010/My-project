$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$p = "D:\escritorio\juego creado\My project"
while (Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*\Editor\Unity.exe" }) { Start-Sleep -Seconds 15 }
Remove-Item "$p\Temp\UnityLockfile" -ErrorAction SilentlyContinue
$proc = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$p`" -batchmode -nographics -quit -executeMethod VillaDelChef.EditorTools.EconomySimulator.RunEconomyBatch -logFile `"$p\Reports\L4_12\ECONOMIA\economia_batch.log`"" -Wait -PassThru
"EXIT $($proc.ExitCode)"
