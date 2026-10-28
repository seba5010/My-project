$unityExe = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$project = "d:\escritorio\My project"
$log = "d:\escritorio\My project\unity_npc_tests.log"
$xml = "d:\escritorio\My project\Reports\NPCTestResults.xml"

Write-Host "Iniciando ejecucion de NPC y Music EditMode Tests en Unity..."
$process = Start-Process -FilePath $unityExe -ArgumentList "-batchmode", "-projectPath", "`"$project`"", "-runTests", "-testPlatform", "EditMode", "-testFilter", "VillaDelChef.EditorTests", "-testResults", "`"$xml`"", "-logFile", "`"$log`"" -PassThru -Wait
Write-Host "Unity EditMode tests completados con exit code: $($process.ExitCode)"
exit $process.ExitCode
