# Fix H01/H11 — Resolución canónica de identidad del ayudante

## Resumen
- **Fecha**: 2026-12-21
- **Alcance**: corrección mínima de H01 (Alta) y H11 (Media) del `AUDIT_AYUDANTE.md`.
- **Sin ejecución de Unity**. Sin compilación/tests ejecutados en este entorno.
- **Sin cambios prohibidos**: no se tocó `WorkerController.cs` ni `RestaurantOperatingManager.cs`; no se hizo `git commit/push/reset/checkout/clean/stash/add`; no se borró nada; no se instaló nada; no se tocó arte.

## Causa raíz
- `RestaurantBootstrap` cargaba el ayudante con `Resources.Load<CharacterSO>($"Characters/{selectedHelperCharacterID}")`, que exige coincidencia exacta (mayúsculas/minúsculas y ruta) y falla cuando el save trae el nombre del asset en vez del `characterID` canónico.
- `StaffMenuUI.ResolveCurrentHelper()` ya tenía la lógica de fallback (mayúsculas/nombre de asset vs `characterID`), pero estaba duplicable/privada.
- `CustomerManager.GetEligibleFriends()` excluía al ayudante comparando el ID crudo del save contra `characterID`, por lo que un ID legacy/alias no excluía correctamente.
- `CustomerManager.RestoreWaitingDiners()` comparaba helper/jugador con `==` (case-sensitive) y buscaba el `CharacterSO` del comensal con `==`, permitiendo doble identidad o descarte silencioso.

## Cambio aplicado (mínimo)
1. **`Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs`**
   - Se agregó una única función pública estática reutilizable: `CharacterSO.ResolveByID(string id)`.
   - Lógica (reutilizada de `StaffMenuUI`): null/whitespace -> `null`; `Trim`; intento rápido `Resources.Load<CharacterSO>("Characters/<id>")`; fallback recorriendo `Resources.LoadAll<CharacterSO>("Characters")` comparando `characterID` y `name` con `StringComparison.OrdinalIgnoreCase`.
   - Null-safe y sin efectos secundarios.

2. **`Assets/_Projet/Scripts/UI/StaffMenuUI.cs`**
   - `ResolveCurrentHelper()` ahora delega en `CharacterSO.ResolveByID(...)` (sin duplicar la lógica).
   - `SetCurrentHelperOutfit()` usa `CharacterSO.ResolveByID(...)` en vez de `Resources.Load` exacto (mismo patrón, consistencia mínima).

3. **`Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`**
   - Al restaurar el ayudante en carga, usa `CharacterSO.ResolveByID(save.selectedHelperCharacterID)`.
   - Si no se resuelve, registra `Debug.LogWarning` con el ID guardado (diagnóstico, sin cambiar flujo de guardado).

4. **`Assets/_Projet/Scripts/Managers/CustomerManager.cs`**
   - `GetEligibleFriends()`: resuelve el helper guardado con `CharacterSO.ResolveByID(...)` y excluye comparando el `characterID` canónico resuelto (`helperCanonicalID`) con `OrdinalIgnoreCase`.
   - `RestoreWaitingDiners()`: resuelve helper/jugador una vez con `CharacterSO.ResolveByID(...)`; compara con `StringComparison.OrdinalIgnoreCase` y también contra `characterID`/`name` canónicos resueltos (alias/mayúsculas). La búsqueda del `friend` en `availableFriends` también compara `characterID`/`name` con `OrdinalIgnoreCase`.

## Tests EditMode añadidos
- **`Assets/_Projet/Scripts/Core/Editor/HelperIdentityResolutionEditModeTests.cs`**
  - `ResolveByID_NullOrWhitespace_ReturnsNull`: cubre `null`, vacío y espacios.
  - `ResolveByID_UnknownId_ReturnsNull`: ID inexistente.
  - `ResolveByID_AllCharacters_ResolveByCanonicalIdNameAndCaseVariants`: carga todos los `CharacterSO` de `Resources/Characters` y valida resolución por `characterID`, mayúsculas/minúsculas, nombre de asset y nombre con espacios/mayúsculas mixtas.
  - `ResolveByID_UsesTrimmedValue`: valida trim.
- Todos los miembros son públicos; cada variable se declara antes de usarse.

## Archivos modificados/creados
- Modificados: `Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs`, `Assets/_Projet/Scripts/UI/StaffMenuUI.cs`, `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`, `Assets/_Projet/Scripts/Managers/CustomerManager.cs`
- Creados: `Assets/_Projet/Scripts/Core/Editor/HelperIdentityResolutionEditModeTests.cs`, `Reports/L4_12/AGY/FIX_AYUDANTE_ID.md`

## Notas / riesgo residual
- La corrección elimina la pérdida del ayudante por casing/alias en las rutas auditadas (H01/H11). No modifica el flujo de guardado ni las políticas de worker.
- Quedan fuera (por alcance) los hallazgos H02-H16 del audit (doble fuente de verdad de contratación, progreso de capítulo, relevo/políticas, reservas/coroutines, etc.).
- No se ejecutó Unity/Test Runner; se recomienda correr `HelperIdentityResolutionEditModeTests` en EditMode.
