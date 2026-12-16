$S='C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad'; $L='D:\escritorio\juego creado\My project\Reports\L1_04'
"$(Get-Date) espera cuota imagen (16:15)" | Add-Content "$L\cadena_npc.log"
while ((Get-Date) -lt (Get-Date "16:15")) { Start-Sleep 60 }
for ($i=1; $i -le 4; $i++) {
  "$(Get-Date) inicio NPC_V2B intento $i" | Add-Content "$L\cadena_npc.log"
  & "$S\agy\run.ps1" -name NPC_V2B | Out-Null
  $n = (Get-ChildItem 'D:\escritorio\juego creado\My project\_Drop_Archive\npc_v2\npc_*.png' | Where-Object { $_.Name -notmatch 'v2a' -and $_.LastWriteTime -gt (Get-Date '16:00') }).Count
  "$(Get-Date) fin intento $i, NPC listos: $n" | Add-Content "$L\cadena_npc.log"
  if ($n -ge 7) { break }; Start-Sleep 1800 }
"$(Get-Date) CADENA NPC TERMINADA" | Add-Content "$L\cadena_npc.log"

