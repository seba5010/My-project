# Informe de auditoría y reparación de frames de personajes

**Fecha:** 20 de octubre de 2026  
**Responsable:** Codex  
**Tarea:** `VDC-CHAR-FRAMES-001`  
**Estado:** `ENTREGADA_PARA_REVISION`

## Alcance

Se auditaron los 29 personajes ubicados en `Assets/_Projet/Art/Characters/Friends/` y sus referencias `CharacterSO`. Se preservaron intactos todos los PNG fuente de `Friends/`.

Antes de esta intervención, 27 personajes poseían secuencias utilizables. `camilo` y `millaray` tenían `normalMovementSprites: []`, por lo que dependían del fallback y no contaban con animación propia.

## Resultado

- Camilo: 64 frames canónicos, canvas 128×128, hoja 512×2048.
- Millaray: 64 frames canónicos, canvas 160×128, hoja 640×2048.
- Ambos: 0 frames vacíos, 0 contactos con bordes, 0 duplicados exactos y margen de piso uniforme de 8 px.
- Ambos: pivote `BottomCenter`, PPU 16, `FilterMode.Point`, sin mipmaps y compresión desactivada.
- Ambos: `CharacterSO.normalMovementSprites` contiene 64 referencias y `normalAnimator` fue reconstruido.
- Inventario total: 29 Friends auditados, ninguno con frames vacíos.
- No se forzó a 64 frames a personajes con layouts válidos declarados de 40, 52, 60 o 72 frames.

## Reparación aplicada

Las nuevas hojas se derivaron de los previews canónicos de Camilo y Millaray y de la plantilla declarada de 16 acciones. La segmentación se calibró por fila/columna, se eliminó transparencia residual y se recompuso cada cuerpo completo sobre una línea de piso común. Las poses de cocina, bandeja, pensamiento, recogida y celebración conservan cabeza, torso y piernas; no se anclaron torsos de medio cuerpo al suelo.

Assets finales:

- `Assets/_Projet/Generated/CharacterSprites/camilo/movimientos_rnormal_normalized.png`
- `Assets/_Projet/Generated/CharacterSprites/millaray/movimientos_rnormal_normalized.png`
- `Assets/_Projet/Generated/CharacterFramesV2/camilo/`
- `Assets/_Projet/Generated/CharacterFramesV2/millaray/`
- `Assets/_Projet/Resources/Characters/camilo.asset`
- `Assets/_Projet/Resources/Characters/millaray.asset`

La operación es repetible desde `Tools > Villa del Chef > Characters > Repair Missing Camilo and Millaray Frames`.

## Evidencia

- `qa_strip_camilo.png`: revisión de los 64 frames con guía roja de piso.
- `qa_strip_millaray.png`: revisión de los 64 frames con guía roja de piso.
- `actions_*.png`: muestra por acciones para los 29 Friends.
- `frame_geometry_audit.json`: geometría detallada de los dos reparados.
- `all_characters_geometry_audit.json`: inventario estático de los 29 Friends.
- `unity_import_report.json`: resultado de importación y reconstrucción de Animator.
- `editmode-results.xml`: 2/2 pruebas focales aprobadas.

## Comandos y coordinación Unity

1. Confirmar que no exista otro Unity Editor del proyecto.
2. Importar y reconstruir:
   `Unity.exe -batchmode -nographics -quit -projectPath "D:\escritorio\My project" -executeMethod VillaDelChef.Core.Editor.MissingCharacterFramesRepairEditor.RepairMissingFrames -logFile Logs\CharacterFrameRepair\unity_import.log`
3. Registrar PID/hora y esperar el proceso hasta 220 segundos. Al cerrarse, esperar 2 segundos adicionales antes de leer JSON/XML/logs.
4. Compilar:
   `dotnet restore Assembly-CSharp.csproj`
   `dotnet restore Assembly-CSharp-Editor.csproj`
   `dotnet build Assembly-CSharp.csproj --no-restore`
   `dotnet build Assembly-CSharp-Editor.csproj --no-restore`
5. Ejecutar prueba focal:
   `Unity.exe -batchmode -nographics -projectPath "D:\escritorio\My project" -runTests -testPlatform EditMode -testFilter VillaDelChef.Core.Editor.MissingCharacterFramesRepairTests -testResults Logs\CharacterFrameRepair\editmode-results.xml -logFile Logs\CharacterFrameRepair\unity_tests.log`

No iniciar una segunda compilación mientras el PID anterior siga activo. PowerShell puede devolver control antes de que Unity haya terminado de importar.

## Validación

- Importación Unity: PASS, 64/64 para ambos.
- `Assembly-CSharp.csproj`: PASS, 0 errores; 5 advertencias preexistentes no relacionadas.
- `Assembly-CSharp-Editor.csproj`: PASS, 0 errores.
- EditMode focal: PASS, 2/2.
- QA visual estático: PASS técnico para los 29 Friends; Camilo, Millaray y Mauricio revisados en hojas completas.
- Advertencias ajenas detectadas por Unity: dos `.meta` Markdown malformados ya existentes en documentación; no bloquearon la importación y no se modificaron.

## Pendiente para cierre pleno

`VDC-UAT-019` y `VDC-UAT-027` permanecen `POR_REPRODUCIR`: falta ejecutar el spawn aleatorio y las 59 pruebas ambientales en Play Mode para confirmar ausencia de saltos, halos o desplazamientos dentro de la escena real. La aprobación estética final de Camilo y Millaray corresponde al propietario antes de commit/push.

## Selección temporal con ropa de calle

Los 29 Friends quedan disponibles como protagonistas. Camilo, Millaray, Nico, Nikol, Rafa, Seba, Sebas, Tori y Zack no poseen Animator de chef completo, por lo que el modal de confirmación muestra exclusivamente para ellos: **“Este personaje no tiene ropa de chef. ¿Deseas continuar con su ropa de calle?”**.

Si el jugador confirma, el prólogo omite el selector de uniforme, guarda `CharacterOutfit.Normal` y el restaurante conserva el Animator normal. Los personajes que sí tienen uniforme mantienen sin cambios la elección ChefBlack/ChefWhite. Los nueve personajes temporales continúan excluidos como ayudantes hasta disponer de un uniforme de chef animado.

Validación: `Assembly-CSharp` y `Assembly-CSharp-Editor` compilan con 0 errores; `StreetClothesPlayerSelectionTests` 3/3 PASS. Resultado XML: `Logs/StreetClothesSelection/editmode-results.xml`.
