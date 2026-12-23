$L = 'D:\escritorio\juego creado\My project\Reports\L1_04\lanzar_1219.txt'
Add-Content $L ("lanzando agy_qa_texto_grande " + (Get-Date -Format HH:mm))
& 'C:\Users\seba5\AppData\Local\Temp\claude\s\974752538324\scratchpad\agy\run.ps1' -name QA_TEXTO_GRANDE -model gemini-4-hydrogen-medium
Add-Content $L ("agy_qa_texto_grande fin " + (Get-Date -Format HH:mm))
