param([string]$name, [string]$model)
$L = "D:\escritorio\juego creado\My project\Reports\L1_04"
"$(Get-Date) inicio $name ($model)" | Add-Content "$L\nv_cola.log"
& "C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\nv\run.ps1" -name $name -model $model | Out-File -Encoding utf8 "$L\nv_$name.exit.txt"
"$(Get-Date) fin $name" | Add-Content "$L\nv_cola.log"
New-Item -ItemType File -Force "$L\nv_$name.done" | Out-Null
