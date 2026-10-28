$unityPath = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\My project"
$logPath = "D:\escritorio\My project\unity_build_android.log"

Write-Host "Iniciando prueba de compilación Android..."
$process = Start-Process -FilePath $unityPath -ArgumentList "-batchmode -quit -projectPath `"$projectPath`" -executeMethod VillaDelChef.EditorTools.BuildAndroid.BuildFromBatch -logFile `"$logPath`"" -PassThru -NoNewWindow
$process.WaitForExit()

Write-Host "Proceso Android finalizado con exit code: $($process.ExitCode)"
