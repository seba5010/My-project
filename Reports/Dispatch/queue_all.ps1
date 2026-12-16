$s="C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad"
foreach ($n in "L207","Q1","Q2","Q3","Q4","Q5","Q6","Q7","Q8","Q9","Q10") { "START $n $(Get-Date -f HH:mm)"; & "$s\agy\run.ps1" -name $n | Select-Object -First 1 }
"QUEUE DONE $(Get-Date -f HH:mm)"
