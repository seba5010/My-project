@echo off
cd /d "D:\escritorio\juego creado\My project"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File Reports\Dispatch\unity_captura_telefono.ps1 > Reports\L4_12\captura7_out.txt 2>&1
echo captura7 fin %TIME:~0,5%>> Reports\L1_04\lanzar_1219.txt
