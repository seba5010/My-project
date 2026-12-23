while (Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -match 'cola_agy_privacidad' }) { Start-Sleep -Seconds 15 }
& "D:/escritorio/juego creado/My project/Reports/Dispatch/cola_agy_pass102a.ps1"
