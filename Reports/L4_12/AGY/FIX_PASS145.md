# FIX_PASS145

## Causa raíz
En los cambios recientes de carga perezosa del carrusel en `Assets/_Projet/Scripts/UI/PrologueController.cs`, se introdujo `availableCharacterIds` junto con `EnsureCarouselCharacterLoaded(int index)`.

En `EnsureCarouselCharacterLoaded(int index)`:
- Cuando `availableCharacters[safeIndex]` ya tenía una instancia cargada pero `IsCarouselCharacterComplete(...)` era `false` (por ejemplo, un `CharacterSO` sin `normalPreview` inyectado manualmente en `availableCharacters` por `QaPrologoUiEditModeTests.MissingSprites_DisableImagesWithoutWhitePlaceholder_AndKeepFlowUsable`), el método anulaba `availableCharacters[safeIndex] = null` y luego retornaba `null` porque `availableCharacterIds` estaba vacío (`safeIndex >= availableCharacterIds.Count`).
- Al recibir `null` en `UpdateCharacterDisplay()` durante `ShowStep(2)`, el método retornaba temprano sin emitir el error esperado:
  `[PrologueController] El personaje 'no_preview' no tiene preview Normal visible.`
- Posteriormente, al ejecutar `ShowStep(4)`, `UpdateOutfitDisplay()` emitía:
  `[PrologueController] El personaje seleccionado 'no_preview' no posee ningún uniforme de chef completo.`
  lo que provocaba el fallo de `LogAssert.Expect` por llegada fuera de orden.

## Cambio realizado
- **Archivo**: `Assets/_Projet/Scripts/UI/PrologueController.cs` (`EnsureCarouselCharacterLoaded(int index)`, líneas 537–548).
- Cuando `availableCharacters[safeIndex]` ya está poblado y **no** está respaldado por un ID en `availableCharacterIds` (`!hasCatalogId`), se conserva y retorna la referencia existente (coherente con el criterio ya aplicado en `PreloadCarouselWindow`), permitiendo que `UpdateCharacterDisplay()` muestre el personaje, deshabilite `characterPreviewImage` sin cuadro blanco y emita el `Debug.LogError` de preview Normal faltante en `ShowStep(2)` antes del `Debug.LogError` de uniforme en `ShowStep(4)`.
- Cuando sí existe respaldo en `availableCharacterIds` (`hasCatalogId == true`), se mantiene intacta la validación `IsCarouselCharacterComplete` y la omisión de personajes incompletos del catálogo en producción, así como la guarda en `OnSelectCharacterClicked()`.
- No se modificaron pruebas existentes, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte ni escenas.

## Verificación
- Ejecutado `python Reports/Dispatch/precompila.py` después de la edición (código de salida `0`):
  - `Assembly-CSharp: 0 errores (7 archivos nuevos)`
  - `Assembly-CSharp-Editor: 0 errores (174 archivos nuevos)`
  - `Jugador-PC: 0 errores (7 archivos nuevos)`
  - `Jugador-Android: 0 errores (7 archivos nuevos)`
- Nota: No se ejecutó Unity (prohibido por instrucciones de la tarea).
