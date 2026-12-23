# FIX_TESTS3 — Corrección de fallos EditMode en `GuardadoServicio2EditModeTests` (pass75)

**Fecha:** 2026-12-21  
**Agente:** Antigravity (Gemini Hydrogen Medium)  
**Tarjeta / Referencia:** `FIX_TESTS3` (seguimiento de `FIX_GUARDADO2`, `Reports/L4_12/pass75/editmode.xml` y `tests.log`)

---

## 1. Resumen de fallos en `pass75`

De las 1599 pruebas EditMode ejecutadas en `pass75` (`1591 passed`, `3 failed`, `5 skipped`), las 3 fallas correspondían a `VillaDelChef.EditorTests.GuardadoServicio2EditModeTests`:

1. **`DiscardUnsafeDishes_RemovesExpiredUnreservedDish_AndPreservesSafeOrReserved`**  
   - Error en log: `[Error] SteamPuff_0: Destroy may not be called from edit mode! Use DestroyImmediate instead.`
2. **`OnApplicationPause_CookingAndAppliance_StaySynchronized`**  
   - Error de aserción: `No se encontró el campo MockSaveManager.kitchenPauseTimestamp`.
3. **`OnApplicationPause_Resume_DoesNotBurnCookingStationDish`**  
   - Error de aserción: `No se encontró el campo MockSaveManager.kitchenPauseTimestamp`.

---

## 2. Cambios realizados (`archivo:linea`)

### (a) Destrucción segura de partículas de vapor en EditMode (código de producción)

- **`Assets/_Projet/Scripts/Cooking/FoodMotionAnimator.cs:474-479`** (`ClearSteamPuffs`):  
  - **Causa:** Al llamar `DishInstance.MarkExpired()` (`DishInstance.cs:270`), se invoca `motionAnimator.SetupSteam(false)`, y además al destruir el plato en `DeliveryCounter.DiscardUnsafeDishes()` (`DeliveryCounter.cs:265`) se dispara `FoodMotionAnimator.OnDisable()`. Ambas rutas ejecutan `ClearSteamPuffs()`, que llamaba directamente a `Destroy(steamPuffs[i].go)` en EditMode.
  - **Corrección:** Se aplicó el patrón del proyecto:
    ```csharp
    if (Application.isPlaying) Destroy(steamPuffs[i].go);
    else DestroyImmediate(steamPuffs[i].go);
    ```

### (b) Resolución de miembros privados heredados por reflexión y comportamiento en `-batchmode`

- **`Assets/_Projet/Scripts/Core/Editor/GuardadoServicio2EditModeTests.cs:298-339`** (`FindField`, `FindMethod`, `GetField<T>`, `SetField`, `Invoke`):  
  - **Causa:** `GetField<T>`, `SetField` e `Invoke` buscaban únicamente en `target.GetType()` (`MockSaveManager`), sin subir por `BaseType`, por lo que no encontraban los miembros privados `kitchenPauseTimestamp` ni `OnApplicationPause` declarados en `SaveManager`.
  - **Corrección:** Se extrajeron `FindField` y `FindMethod` para recorrer `for (Type current = type; current != null; current = current.BaseType)` con `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly`, actualizando `GetField<T>`, `SetField` e `Invoke`.

- **`Assets/_Projet/Scripts/Save/SaveManager.cs:308-324`** (`OnApplicationPause`):  
  - **Causa adicional detectada al revisar la ruta:** `SaveManager.OnApplicationPause` tenía `if (Application.isBatchMode) return;` al inicio del método. Como las pruebas de `pass75` se ejecutan con Unity en `-batchmode`, `OnApplicationPause(false)` retornaba sin reiniciar `kitchenPauseTimestamp = 0`, lo que habría provocado un segundo fallo en `OnApplicationPause_Resume_DoesNotBurnCookingStationDish`.
  - **Corrección:** Se movió `if (Application.isBatchMode) return;` dentro de la rama `if (pauseStatus)` (evitando así escribir en disco vía `SaveGame()` durante `-batchmode`), permitiendo que la rama de reanudación (`else`) reinicie `kitchenPauseTimestamp = 0` también en `-batchmode`.

---

## 3. Revisión de otros tests en `GuardadoServicio2EditModeTests.cs`

Se revisaron los 5 tests del archivo (`CustomerRestorePose_SetsSeatedPoseActive_AndDisablesAppearanceController`, `CustomerRestorePose_AppliesNorthSouthSortingOrder`, `OnApplicationPause_Resume_DoesNotBurnCookingStationDish`, `OnApplicationPause_CookingAndAppliance_StaySynchronized`, `DiscardUnsafeDishes_RemovesExpiredUnreservedDish_AndPreservesSafeOrReserved`) y todos los helpers (`SetStatic`, `GetField`, `SetField`, `Invoke`, `CallResumeWaiting`):
- No quedan llamadas a `GetField`/`SetField`/`Invoke` sin recorrido de `BaseType`.
- `SetStatic` recibe explícitamente `typeof(SaveManager)`.
- `CallResumeWaiting` apunta explícitamente a `typeof(CustomerController)`.

---

## 4. Verificación

- **Unity EditMode / PlayMode / Shell:** `NOT_RUN` en esta sesión (por restricción explícita de no ejecutar Unity ni comandos de shell).
- Pendiente re-ejecución de `GuardadoServicio2EditModeTests` (`L4_12_GUARDADO_SERVICIO`) por Dirección/Claude.
