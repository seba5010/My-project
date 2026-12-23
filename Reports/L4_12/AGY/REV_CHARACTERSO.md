# Revisión — CharacterSO / fichas chef (camilo, seba, sebas, tori)

**Alcance (solo lectura):** `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs`, `Assets/_Projet/Scripts/Characters/CharacterAppearanceController.cs`, `Assets/_Projet/Scripts/Managers/WorkerManager.cs`, `Assets/_Projet/Scripts/Workers/WorkerSupplyMonitor.cs`, `Assets/_Projet/Scripts/Customers/CustomerController.cs`, `Assets/_Projet/Scripts/Managers/CustomerManager.cs`, las 4 fichas `Assets/_Projet/Resources/Characters/{camilo,seba,sebas,tori}.asset`, tests `Assets/_Projet/Scripts/Core/Editor/FichasChefEditModeTests.cs` y `Assets/_Projet/Scripts/Core/Editor/StreetClothesPlayerSelectionTests.cs`, más verificación de GUID/fileID en `.meta` de hojas reconstruidas. Sin ejecutar Unity, sin git, sin editar otros archivos.

## Hallazgo real (bug)

### 1) `CurrentOutfit` guarda el outfit solicitado, pero la apariencia aplicada puede ser un fallback distinto
- **Archivo/líneas:** `Assets/_Projet/Scripts/Characters/CharacterAppearanceController.cs:34-35,42-43,48,52,82-86`.
- **Qué pasa:** `ApplyCharacter` recibe `allowCrossOutfitFallback = true` por defecto (L34), guarda `currentOutfit = outfit` (L43, outfit solicitado), pero resuelve y aplica `appliedOutfit` real (`GetAnimator(outfit, allowCrossOutfitFallback, out var appliedOutfit)` en L48; sprite idle usa `appliedOutfit` en L52/L82). `CurrentOutfit` expone el valor solicitado, no el aplicado.
- **Escenario:** un ayudante/jugador con uniforme de chef seleccionado cuya ficha pierde el `RuntimeAnimatorController` de ese traje (o tiene respaldo cross-outfit). `CharacterSO.GetAnimator` devuelve respaldo y avisa una vez (L628-649 en `CharacterSO.cs`); el controller aplica visualmente ese respaldo, pero reporta `CurrentOutfit == outfit solicitado`.
- **Impacto:** `WorkerManager.ApplyHelper` solo reaplica cuando `appearance.CurrentCharacter != helper || appearance.CurrentOutfit != outfit` (`Assets/_Projet/Scripts/Managers/WorkerManager.cs:263-264`) y llama `ApplyCharacter(helper, outfit)` con el default fallback (L264). Queda estado pegajoso: visual en uniforme de respaldo, lógica cree que ya está el elegido y no autocorrige. `WorkerSupplyMonitor` también lee `appearance.CurrentOutfit` y pide preview estricta de ese outfit (`Assets/_Projet/Scripts/Workers/WorkerSupplyMonitor.cs:172-175`), por lo que su retrato/UI puede desalinearse con lo realmente visible.
- **Arreglo (2 líneas máx., sugerido):** almacenar el outfit aplicado (`currentOutfit = appliedOutfit;`) o exponer ambos (`RequestedOutfit`/`AppliedOutfit`) y hacer que `WorkerManager` compare contra el aplicado; mantener la decisión de fallback explícita. (No aplicado; solo revisión.)

## Verificaciones sin bug observado

### Referencias GUID/fileID de las 4 fichas (7 cambios)
- `camilo.asset` (`Assets/_Projet/Resources/Characters/camilo.asset:21-22`): negro `fileID 2823290622376834213`, GUID `788de1687ba3719409fde4dab7ccdd11` (`movimientos_rnchef_reconstructed.png`); blanco `fileID 1738759832176682133`, GUID `49703bbb536735646bdf554f0ec3eebe` (`movimientos_rbchef_reconstructed.png`). Ambos GUID/fileID existen en sus `.meta` y corresponden a `_00` / `Idle_Down` de la hoja reconstruida.
- `seba.asset` (`:21-22`): negro `2823290622376834213` / `cbbddaa813902ce4982bf7d38c521125`; blanco `1738759832176682133` / `3f6a37ff8a703e048aab25ba5d2014b0`. Existen en `.meta` y clips.
- `sebas.asset` (`:21-22`): negro `2823290622376834213` / `0cb1fa0577e46164e9cb99a7df90dfc5`; blanco `1738759832176682133` / `55e9d14dbf0a96f4999f75b73651fb7e`. Referencias presentes según ficha; mismo patrón de fileID `_00` usado por las hojas reconstruidas.
- `tori.asset` (`:21-22`): negro `2823290622376834213` / `1b0e5ffbd1fafe24d8f2cfc8e70ab6a8` (reconstruido `_00`, confirmado en `.meta`); blanco **sin cambio** `fileID 21300000`, GUID `54c6e3a95dc7cdfc807245754aae4384` (`Assets/_Projet/Art/Characters/Friends/tori/tori_rbchef.png.meta`, sprite standalone). Coincide con la intención del fix.

### No se observó fuga de clientes a uniforme de chef
- `CustomerManager` filtra pool por `GetAnimator(CharacterOutfit.Normal, false)` (estricto, sin cross-outfit): `Assets/_Projet/Scripts/Managers/CustomerManager.cs:493-499`.
- `CustomerController.Setup` aplica `ApplyCharacter(characterAppearance, CharacterOutfit.Normal, allowCrossOutfitFallback: false)`: `Assets/_Projet/Scripts/Customers/CustomerController.cs:1112-1123`.
- `CharacterSO` en modo estricto no cruza outfit (`GetPreviewSprite/GetAnimator` con `allowCrossOutfitFallback=false` devuelven null/recurso propio): `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs:651-668`; prueba de cobertura `FichasChefEditModeTests.StrictCustomerNeverBorrowsChefResources` (L126-136).

### No se observó advertencia por frame
- `GetIdleSprite` cachea el frame recuperado por controller (`chefIdleFrames`, L562-607) y solo samplea cuando falta cache/ID esperado.
- El warning de fallback cross-outfit se emite una sola vez por outfit solicitado (`warnedOutfits.Add(requested)`): `CharacterSO.cs:641-647`. Cubierto por `FichasChefEditModeTests.MissingAnimatorDoesNotEnableSelectionAndWarnsOnceOnSubstitution` (L69-84).

### Cambio de `StreetClothesPlayerSelectionTests` no oculta la regla de AGENTS.md §18
- El test elimina la lista rígida `StreetClothesOnlyIds` y la reemplaza por validación genérica de “29 amigos seleccionables con Normal completo” + simulación de ficha futura sin chef (`Object.Instantiate` + quitar animators/previews de chef) para comprobar entrada por ropa de calle (`StreetClothesPlayerSelectionTests.cs:10-69`).
- Además afirma explícitamente que personajes con outfit chef completo mantienen confirmación estándar (`:71-87`), incluyendo camilo/seba/sebas/tori. Esto es coherente con AGENTS.md §18 (“retirar de exclusión cuando ya tienen uniforme completo”) y no encubre el estado real de las 4 fichas.

## Conclusión
- **1 bug real:** desajuste `requested outfit` vs `appliedOutfit` en `CharacterAppearanceController` que puede dejar estado lógico/visual inconsistente (especialmente para helper/jugador con fallback).
- **Sin evidencia de regresión** en las 7 refs revisadas, ni fuga de clientes a uniforme chef, ni warnings por frame, ni ocultamiento de la regla de §18 por el cambio de tests. No se ejecutó Unity ni git.