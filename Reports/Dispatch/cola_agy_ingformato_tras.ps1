while (Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -match 'cola_agy_fixpantallas' }) { Start-Sleep -Seconds 15 }
& "D:/escritorio/juego creado/My project/Reports/Dispatch/cola_agy_ingformato.ps1"
