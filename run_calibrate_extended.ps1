$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_calibrate_extended.log"

Write-Host "Iniciando Calibracion Extendida en Unity..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-quit", "-projectPath", "`"$project`"", "-executeMethod", "VillaDelChef.Core.Editor.UniversalCharacterReconstructionEditor.CalibrateExtendedSheets", "-logFile", "`"$log`"" -PassThru -Wait
Write-Host "Calibracion completada con exit code: $($process.ExitCode)"
exit $process.ExitCode
