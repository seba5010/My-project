$projectPath = "D:\escritorio\juego creado\My project"
$env:TEMP = "D:\tmp_render_vdc"; $env:TMP = "D:\tmp_render_vdc"
if (Get-Process -Name Unity -ErrorAction SilentlyContinue) { "Unity abierto; no se compila"; exit 1 }
Remove-Item "$projectPath\Temp\UnityLockfile" -ErrorAction SilentlyContinue
$p = Start-Process -FilePath "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe" -ArgumentList "-projectPath `"$projectPath`" -batchmode -nographics -quit -executeMethod VillaDelChef.EditorTools.BuildWindows.BuildFromBatch -scope SoloRestaurante -logFile `"$projectPath\Reports\L4_12\pass165\build2.log`"" -PassThru
$p.WaitForExit(); "BUILD EXIT $($p.ExitCode)"; exit $p.ExitCode
