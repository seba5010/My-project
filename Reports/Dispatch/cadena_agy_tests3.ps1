$S = "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$ev = "D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt"
"lanzando agy_tests3 $(Get-Date -Format HH:mm)" | Add-Content $ev
& "$S\agy\run.ps1" -name FIX_TESTS3 -model "gemini-4-hydrogen-medium" | Out-Null
"agy_tests3 fin $(Get-Date -Format HH:mm)" | Add-Content $ev
$P = "D:\escritorio\juego creado\My project"
while (Get-Process Unity -ErrorAction SilentlyContinue) { Start-Sleep 15 }
"pass76 inicia $(Get-Date -Format HH:mm)" | Add-Content $ev
$p = Start-Process powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$P\Reports\Dispatch\unity_pass76.ps1`"" -PassThru -WindowStyle Hidden
$p.WaitForExit()
"pass76 fin $(Get-Date -Format HH:mm)" | Add-Content $ev
