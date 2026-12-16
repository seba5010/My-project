$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"
$projectPath = "D:\escritorio\juego creado\My project"
$out = "$projectPath\Reports\L4_12\pass8"
New-Item -ItemType Directory -Force $out | Out-Null

$methods = @(
  "VillaDelChef.EditorTools.StoryQuestGenerator.GenerateStoryQuests",
  "VillaDelChef.EditorTools.MiracleAssetGenerator.GenerateGddMiracles",
  "VillaDelChef.EditorTools.PlazaCompositionBuilder.BuildBatch"
)
$i = 0
foreach ($m in $methods) {
  $i++
  Remove-Item "$projectPath\Temp\UnityLockfile" -ErrorAction SilentlyContinue
  $log = "$out\step$i.log"
  $p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -nographics -quit -executeMethod $m -logFile `"$log`"" -Wait -PassThru
  "STEP $i $m EXIT $($p.ExitCode)"
}

Remove-Item "$projectPath\Temp\UnityLockfile" -ErrorAction SilentlyContinue
$xml = "$out\editmode.xml"
$p = Start-Process -FilePath $unity -ArgumentList "-projectPath `"$projectPath`" -batchmode -nographics -runTests -testPlatform EditMode -testResults `"$xml`" -logFile `"$out\tests.log`"" -Wait -PassThru
"TESTS EXIT $($p.ExitCode)"
if (Test-Path $xml) {
  [xml]$r = Get-Content $xml
  $run = $r.'test-run'
  "total=$($run.total) passed=$($run.passed) failed=$($run.failed) skipped=$($run.skipped)"
}
