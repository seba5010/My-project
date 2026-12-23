# Fix: abrir carpeta de música de la radio en móvil

Fecha: 2026-12-20

## Cambio
- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs`
  - `OpenMusicFolder()` ahora es null-safe: si `musicDirectoryPath` está vacío, intenta `InitDirectory()`.
  - En móvil (`Application.isMobilePlatform`) **no** llama a `Application.OpenURL("file://...")`; publica la ruta mediante el nuevo evento `OnStatusMessage`.
  - En PC se mantiene igual: abre la carpeta con `Application.OpenURL`.
  - Si la carpeta no existe, informa la ruta en lugar de fallar en silencio.
- `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs`
  - Se suscribe a `CustomRadioManager.OnStatusMessage` en `OnEnable` y se desuscribe en `OnDisable`.
  - El mensaje se escribe en `info`, que la UI de Radio ya muestra en `PhoneUIController.MusicUnified.cs` (`musicHub.Info`), por lo que el jugador ve dónde copiar sus canciones.

## Verificación con grep
- `OpenMusicFolder`: única referencia activa en `CustomRadioManager.cs` (línea 644). No hay llamadores en escenas, prefabs, assets ni scripts activos; solo aparecía en archivos `.bak` antiguos, que no se compilan.
- No existe botón activo "Abrir carpeta" en la UI actual de Radio, por lo que no hubo texto que ocultar o cambiar en móvil.
- `OnStatusMessage` / `OnRadioStatusMessage`: solo en los dos archivos modificados.
- `SaveData.cs` no se tocó (R29).

## Notas
- No se ejecutó Unity.
- No se hicieron operaciones de git, borrados, instalaciones ni cambios de arte.
