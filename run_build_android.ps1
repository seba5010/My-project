$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = $PSScriptRoot
$log = Join-Path $PSScriptRoot 'unity_build_android.log'

Write-Host "Iniciando compilacion de Android APK..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode -quit -projectPath `"$project`" -executeMethod VillaDelChef.EditorTools.BuildAndroid.BuildFromBatch -logFile `"$log`"" -PassThru -Wait
Write-Host "Android build completada con exit code: $($process.ExitCode)"
exit $process.ExitCode
