# Informe PRUEBAS_INTRO_LAZY

## Resumen
Se revisaron `PrologueController` y `HelperIntroDialogUI` para detectar desalineaciones o desbordes entre listas de IDs del catálogo (`availableCharacterIds`) y listas de `CharacterSO` (`availableCharacters`), así como restricciones de selección bloqueada (`playerCharacterLocked`). Se aplicaron correcciones mínimas en `PrologueController.cs`, se creó la suite EditMode `IntroCargaPerezosaEditModeTests.cs` y se verificó la precompilación sin errores en las 4 configuraciones.

## Revisión de código
1. **`Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`**:
   - No mantiene listas paralelas de IDs y `CharacterSO`. Utiliza `availableFriends` (`List<CharacterSO>`) poblada desde `GetEligibleHelperFriends()` (que consulta `CharacterCatalog.GetIds(CharacterFilter.Helper)` y carga cada candidato con `CharacterCatalog.Load(id)`) y la recorre directamente en `PopulateGrid()`. No requirió cambios.

2. **`Assets/_Projet/Scripts/UI/PrologueController.cs`**:
   - Se agregaron los helpers `GetCarouselCount()` (`Mathf.Max(availableCharacters.Count, availableCharacterIds.Count)`) y `GetCarouselCharacterId(int index)` (prioriza `availableCharacterIds[index]` cuando no es nulo/vacío y cae a `availableCharacters[index]?.characterID`).
   - **`Start()`**: Reemplaza el límite `availableCharacterIds.Count` por `GetCarouselCount()` y usa `GetCarouselCharacterId(i)` al buscar `save.selectedPlayerCharacterID`.
   - **`EnsureCarouselCharacterLoaded(int index)`**: Usa `GetCarouselCount()`, protege contra `availableCharacters == null` o más corta que `availableCharacterIds` (rellenando con `null` hasta `safeIndex` antes de asignar), y retorna `null` si el ID está vacío o fuera de rango.
   - **`PreloadCarouselWindow(int centerIndex)`**: Usa `GetCarouselCount()` y `GetCarouselCharacterId(...)` para poblar `keepIds`. Al descargar elementos fuera de ventana (`i != center, prev, next`), solo anula `availableCharacters[i]` si existe un ID válido en `availableCharacterIds[i]` para recargarlo después, evitando destruir referencias `CharacterSO` agregadas manualmente sin respaldo de ID.
   - **`SkipIntro()`**: Comprueba `GetCarouselCount() == 0` antes de llamar a `LoadAvailableCharacters()`. Si `save.playerCharacterLocked` está activo y `selectedCharacter` apunta a un personaje distinto a `save.selectedPlayerCharacterID`, lo limpia para buscar al personaje bloqueado recorriendo `GetCarouselCount()`, validando tanto `GetCarouselCharacterId(i)` como `candidate.characterID`.
   - **`OnPrevCharacter()`, `OnNextCharacter()`, `UpdateCharacterDisplay()`, `OnSelectCharacterClicked()`**: Usan `GetCarouselCount()` en lugar de `availableCharacters.Count`, y `UpdateCharacterDisplay()` actualiza `characterPositionText` incluso cuando `ch == null`.

## Pruebas EditMode agregadas
Archivo: `Assets/_Projet/Scripts/Core/Editor/IntroCargaPerezosaEditModeTests.cs` (`[Category("VDC_INTRO_LAZY")]`):
- `SkipIntro_ConSoloIdsDelCatalogoYNullsEnListaSO_CargaYCompletaPrologo`
- `SkipIntro_ConSoloCharacterSOYListaIdsVacia_UsaCharacterSODirecto`
- `NavegarCarrusel_AdelanteYAtrasConWrap_CargaVecinosYActualizaIndice`
- `SkipIntro_ConPersonajeBloqueado_RespetaSelectedPlayerCharacterID`
- `NavegarCarrusel_ConSoloCharacterSO_NoDestruyeReferenciasFueraDeVentana`

Las pruebas mantienen el `GameObject` anfitrión inactivo en EditMode (sin ejecutar `Awake` ni `Start`) y llaman a `CharacterCatalog.ResetCacheForTests()` tanto en `SetUp` como en `TearDown`.

## Verificación
Comando ejecutado:
```powershell
python Reports/Dispatch/precompila.py
```
Resultado (exit code `0`):
- `Assembly-CSharp`: 0 errores (6 archivos nuevos)
- `Assembly-CSharp-Editor`: 0 errores (105 archivos nuevos)
- `Jugador-PC`: 0 errores (6 archivos nuevos)
- `Jugador-Android`: 0 errores (6 archivos nuevos)
