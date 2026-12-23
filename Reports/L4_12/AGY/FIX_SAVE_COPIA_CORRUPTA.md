# FIX — Copia forense de save rechazado (H2/H3)

**Fecha:** 2026-12-20  
**Alcance:** `Assets/_Projet/Scripts/Save/SaveManager.cs` + test EditMode nuevo.  
**Sin Unity ejecutado. Sin cambios en criterio de validación ni en tests existentes de Codex.**

## Cambio aplicado

En `LoadOrCreateData()` (`SaveManager.cs`), cuando falla la carga/validación del save principal **o** del `.bak`, ahora se preserva el archivo rechazado antes de continuar al fallback (`CreateDefaultSave()` / futuro `SaveGame()`):

- Se llama a `TryPreserveCorruptSave(saveFilePath)` en el `catch` del principal.
- Se llama a `TryPreserveCorruptSave(backupPath)` en el `catch` del `.bak`.

Esto cubre H2 (principal inválido sin `.bak`) y H3 (principal y `.bak` inválidos): el archivo rechazado queda copiado antes de cualquier sobrescritura.

## Comportamiento de la copia forense

- Método privado estático `TryPreserveCorruptSave(string sourcePath)`.
- Si la ruta es nula/vacía o el archivo no existe, no hace nada.
- Copia con `File.Copy(source, corruptPath, false)` (nunca mover ni borrar el original).
- Destino junto al save: `mismo nombre + ".corrupt-" + yyyyMMdd-HHmmss` (UTC).
- Si colisiona el nombre en el mismo segundo, agrega sufijo corto GUID para evitar sobrescritura.
- Log de éxito/advertencia con `Debug.LogWarning`.
- Todo envuelto en `try/catch` (la carga continúa con el flujo existente).

## Límite de copias

- `TryPruneCorruptCopies(sourcePath)` conserva como máximo las 3 copias `.corrupt-*` más recientes **por archivo** (principal y `.bak` se limitan por separado por prefijo exacto).
- Solo elimina archivos cuyo nombre empieza exactamente por `"<nombreArchivo>.corrupt-"` dentro del mismo directorio.
- La poda va en `try/catch` separado; si falla, no afecta la copia forense ni la carga.

## Restricciones respetadas

- No se cambió `HasSavedStats` / `HasSavedProgress` ni el criterio de validación.
- No se modificaron tests existentes de Codex.
- No se ejecutó Unity.
- No se usó git commit/push/reset/checkout/clean/stash/add.
- No se borraron archivos del proyecto; no se instalaron paquetes; no se tocó arte.
- Variables declaradas antes de uso.

## Test EditMode agregado

`Assets/_Projet/Scripts/Core/Editor/SaveCorruptForensicCopyEditModeTests.cs`

Casos (solo API pública, carpeta temporal, nunca ruta real del save):
1. Principal rechazado sin `.bak`: crea copia forense con el contenido original y luego el save principal queda reemplazado por default válido.
2. Principal y `.bak` rechazados: crea copia forense para ambos.
3. Poda: al existir 3 copias forenses previas, tras un nuevo rechazo se conservan máximo 3 por archivo (se elimina la más antigua).
4. Save válido: no crea copias forenses.

## Validación

- Revisión estática del diff/manual: las llamadas de preservación están en los `catch` de rechazo y ocurren antes de `CreateDefaultSave()`.
- No se ejecutaron tests en Unity (prohibido por instrucción / entorno no solicitado).
