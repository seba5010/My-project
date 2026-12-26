param([string]$name="vs3", [string]$chefs="", [switch]$teclado)
$projectPath = "D:\escritorio\juego creado\My project"
while (Get-Process -Name "Unity" -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "*\Editor\Unity.exe" }) { Start-Sleep 10 }
$env:TEMP = "D:\tmp_render_vdc"; $env:TMP = "D:\tmp_render_vdc"
& "$projectPath\Reports\Dispatch\build_pc.ps1"
Select-String -Path "$projectPath\Reports\L4_12\pass165\build2.log" -Pattern "error CS|Resultado:" | ForEach-Object { $_.Line } | Select-Object -Unique
& "$projectPath\Reports\Dispatch\vs_auto.ps1" -name $name -modo corta -chefs $chefs -teclado:$teclado
