# FIX_QA_EXPANSIONES — Diagnóstico y Corrección de Pruebas EditMode

**Fecha**: 2026-12-23  
**Archivo corregido**: `Assets/_Projet/Scripts/Core/Editor/QaExpansionesEditModeTests.cs`  
**Fuente de fallos**: `Reports/L4_12/pass100/editmode.xml` (4 pruebas fallidas de 5 en `QaExpansionesEditModeTests`)

---

## 1. Causa raíz común en las 4 pruebas fallidas

Todas las fallas reportadas en `pass100/editmode.xml` registraron el mismo rechazo en `ExpansionManager.CanUnlockExpansion`:

```text
[ExpansionManager] No se puede desbloquear 'Huerto Alto del Valle': Requiere 1 estrellas de maestría culinaria acumuladas (Tienes 0).
[ExpansionManager] No se puede desbloquear 'Terraza del Jardín': Requiere 1 estrellas de maestría culinaria acumuladas (Tienes 0).
```

### ¿Por qué `RecipeMasteryManager.GetTotalMasteryStars()` devolvía `0`?

En `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs` (`ReadRecords`, líneas 123-146), el sistema **no lee** `RecipeMasteryEntry.masteryStars` como fuente de verdad, sino que recalcula las estrellas a partir de `successfulServings` (o `preparationCount`) usando `CalculateStarsFromServings(servings)` y los umbrales canónicos `CumulativeThresholds = { 0, 3, 8, 15, 25, 40 }`:

- `0` servicios → `0` estrellas
- `3` servicios → `1` estrella
- `8` servicios → `2` estrellas
- `15` servicios → `3` estrellas
- `25` servicios → `4` estrellas
- `40` servicios → `5` estrellas (máximo por receta)

En `QaExpansionesEditModeTests.CreateMasteryManager(int stars)`, la prueba solo asignaba `masteryStars = stars` dejando `successfulServings = 0` y `preparationCount = 0`, por lo que `ReadRecords` calculaba `0` estrellas acumuladas.

Además, un único `RecipeMasteryEntry` tiene un tope de **5 estrellas** (`40` servicios), por lo que para preparar `stars = 12` en las pruebas se deben distribuir múltiples entradas de receta (por ejemplo `5 + 5 + 2` estrellas con `40`, `40` y `8` `successfulServings`).

---

## 2. Causa adicional en ciclo de vida EditMode (`OnEnable` / `OnDisable`)

En pruebas **EditMode**, Unity no ejecuta `Awake`, `OnEnable` ni `Start` automáticamente al llamar `AddComponent<T>()`:

- `RestaurantExpansionRoom` (`Assets/_Projet/Scripts/Restaurant/RestaurantExpansionRoom.cs`) se suscribe a `GameEvents.OnExpansionUnlocked += HandleExpansionUnlocked` en `OnEnable()` y se desuscribe en `OnDisable()`.
- `CameraController2D` (`Assets/_Projet/Scripts/Input/CameraController2D.cs`) se suscribe a `GameEvents.OnExpansionUnlocked += HandleExpansionUnlocked` en `OnEnable()` y se desuscribe en `OnDisable()` / `OnDestroy()`.

Sin invocar `OnEnable()` explícitamente en `CreateRoom` y `CreateCameraController` (y `OnDisable()` en `TearDown`), el evento `GameEvents.OnExpansionUnlocked` disparado por `ExpansionManager.UnlockExpansion` no habría abierto la habitación ni actualizado `CameraController2D.minBounds` en `PurchaseFlow_ChargesCoins_FiresEvent_OpensDoor_AndExpandsCamera`.

---

## 3. Detalle por cada prueba fallida

1. **`PurchaseFlow_ChargesCoins_FiresEvent_OpensDoor_AndExpandsCamera` (línea 192)**  
   - **Falla**: `expManager.UnlockExpansion(expCrops)` devolvió `false` porque `CreateMasteryManager(12)` dejó `successfulServings = 0` (`GetTotalMasteryStars() == 0 < 1`).  
   - **Falla latente de ciclo de vida**: `RestaurantExpansionRoom` y `CameraController2D` tampoco tenían `OnEnable()` ejecutado para recibir `GameEvents.OnExpansionUnlocked`.
2. **`PurchaseFlow_BlocksWithoutEnoughCoins_AndPreventsDoublePurchase` (línea 227)**  
   - **Falla**: El primer intento con `299999` falló correctamente por saldo insuficiente (compuerta previa), pero tras `economy.RestoreCoinsSnapshot(700000)` la compra con saldo suficiente llegó a la compuerta de maestría y devolvió `false` por `GetTotalMasteryStars() == 0`.
3. **`WoodFiredOven_UnlocksOnlyWithExpCrops` (línea 250)**  
   - **Falla**: `expManager.UnlockExpansion(expTerrace)` devolvió `false` en la compuerta de maestría de `exp_terrace` (`requiredMasteryStars: 1`, `Tienes 0`).
4. **`ReloadSave_PreservesUnlockedExpansions_OpenDoors_CameraBounds_AndOven` (línea 279)**  
   - **Falla**: `expManager.UnlockExpansion(expCrops)` devolvió `false` en la compuerta de maestría (`Tienes 0`).

---

## 4. Verificación de código del juego

No se detectaron bugs en la lógica de producción de `ExpansionManager`, `RecipeMasteryManager`, `ExpansionCatalogGate`, `OperatingCashConfirmation`, `BuildManager`, `RestaurantExpansionRoom` ni `CameraController2D`. No se modificó ningún script de juego, `SaveData`, recompensas, fórmulas de economía, arte ni escenas.

---

## 5. Cambios aplicados en la prueba

En `Assets/_Projet/Scripts/Core/Editor/QaExpansionesEditModeTests.cs`:
- `CreateMasteryManager(int stars)` ahora distribuye `stars` en entradas `RecipeMasteryEntry` asignando `successfulServings = RecipeMasteryManager.CumulativeThresholds[entryStars]` (en bloques de hasta 5 estrellas por receta).
- `CreateCameraController()` y `CreateRoom(...)` invocan `OnEnable()` vía reflexión (`InvokeInstanceMethod`) y registran los componentes en `enabledBehaviours` para invocar `OnDisable()` en `TearDown()`.
