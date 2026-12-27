# Saca las fotos del Banco Patito en la ciudad (necesita tarjeta de video, sin -nographics).
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\juego creado\My project"
$env:TEMP = "D:\tmp_render_vdc"; $env:TMP = "D:\tmp_render_vdc"
$p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -quit -executeMethod VillaDelChef.EditorTools.QASceneCaptureTool.CaptureBancoPatito -logFile `"$projectPath\Reports\L4_12\ciudad233\foto.log`"" -PassThru; $p.WaitForExit()
"FOTO EXIT $($p.ExitCode)"
