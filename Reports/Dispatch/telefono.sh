#!/bin/bash
# Prueba el juego en el telefono conectado. Uso: telefono.sh ver | instala APK | abre [argumentos -qa] | foto NOMBRE | registro NOMBRE | medidas | trae
export MSYS_NO_PATHCONV=1
A="C:/Program Files/Unity/Hub/Editor/6000.6.2f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe"
P=com.seba5010.villadelchef; S="D:/escritorio/juego creado/My project/Reports/QA_Capturas/telefono"; mkdir -p "$S"
case "$1" in
 ver) n=$("$A" devices | grep -c "device$"); "$A" devices | grep -q unauthorized && echo "FALTA ACEPTAR EL PERMISO EN LA PANTALLA"; echo "telefonos listos: $n"
      [ "$n" = 1 ] && for k in ro.product.model ro.build.version.release ro.product.cpu.abi; do echo "$k $("$A" shell getprop $k)"; done && "$A" shell wm size && "$A" shell df -h /data | tail -1;;
 instala) "$A" install -r -d "$2" 2>&1 | tail -2;;
 abre) shift; E=$("$A" shell cmd package resolve-activity --brief $P | tail -1 | tr -d '\r'); "$A" logcat -c; "$A" shell "am start -S -n $E -e unity '$*'";;
 foto) "$A" exec-out screencap -p > "$S/$2.png"; ls -la "$S/$2.png";;
 registro) "$A" logcat -d -v time Unity:V AndroidRuntime:E DEBUG:E '*:S' > "$S/$2.log"; grep -c . "$S/$2.log"; grep -n "Exception\|FATAL\|signal " "$S/$2.log" | head -20;;
 medidas) "$A" shell dumpsys meminfo $P | grep -E "TOTAL PSS|Graphics|Native Heap" | head -4; "$A" shell dumpsys battery | grep -E "level|temperature";;
 trae) "$A" pull "/sdcard/Android/data/$P/files/qa" "$S/" | tail -1;;
esac
