while (Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -match 'cola_agy_fix107c|cola_cadena_107' }) { Start-Sleep 15 }
& "D:/escritorio/juego creado/My project/Reports/Dispatch/cola_agy_dedupe.ps1"
