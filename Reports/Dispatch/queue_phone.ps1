$s="C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
$q="C:\Users\seba5\AppData\Local\Temp\claude\b71a0c5d72f61e73\45ee1829-239f-4925-9041-53fad336dd18\tasks\bruedespv.output"
while (-not (Select-String -Path $q -Pattern "QUEUE DONE" -Quiet)) { Start-Sleep 60 }
foreach ($n in "P2","P3","P4") { "START $n $(Get-Date -f HH:mm)"; & "$s\agy\run.ps1" -name $n | Select-Object -First 1 }
"PHONE QUEUE DONE $(Get-Date -f HH:mm)"
