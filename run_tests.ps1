$cmd = '""C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe"" -batchmode -quit -projectPath ""D:\escritorio\My project"" -executeMethod VillaDelChef.Core.Editor.QAValidationSuiteR01R13.RunAllTestsBatch -logFile ""D:\escritorio\My project\unity_batch.log""'
Write-Host "Iniciando Unity en batchmode via cmd..."
cmd /c $cmd
Write-Host "Unity ejecución completada con exit code: $LASTEXITCODE"
