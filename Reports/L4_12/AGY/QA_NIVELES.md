# QA_NIVELES — Auditoría de Progresión del Restaurante (`02_Restaurant`)

**Fecha:** 2026-12-24  
**Alcance:** `ProgressionManager`, curva de XP (niveles 1 a 50), desbloqueos por nivel de recetas y muebles, `LevelUpModalUI`, `HUDController` (barra de XP), `BuildUI` y `CookStationUI`.  
**Nota de ejecución:** Por restricción del entorno/tarea, **no se ejecutó Unity ni comandos de terminal**; las pruebas EditMode fueron redactadas y revisadas estáticamente sin ejecución en batchmode.

---

## 1. Bugs Confirmados y Corregidos

### BUG-01: Nivel máximo 50 seguía sumando XP y `AddExperience` podía desbordar `int`
- **Archivo:** `Assets/_Projet/Scripts/Progression/ProgressionManager.cs`
- **Causa raíz:**
  1. En `AddExperience(int amount)`, al estar en `currentLevel >= MaxLevel` (50), el código seguía sumando `effectiveAmount` a `currentExperience` hasta alcanzar `GetExperienceRequiredForLevel(MaxLevel)` (`94015`), sincronizando al save y emitiendo `OnExperienceChanged`.
  2. Al subir del nivel 49 al 50 con XP excedente, `currentExperience` conservaba XP residual en lugar de quedar en `0` al tope.
  3. `currentExperience += effectiveAmount` operaba en `int` de 32 bits sin acumulador `long`, pudiendo desbordar a negativo con montos extremos.
- **Corrección mínima:**
  - En `MaxLevel` (50), `HydrateFromSave` y `AddExperience` dejan `currentExperience = 0` y `AddExperience` retorna sin acumular más XP ni emitir eventos innecesarios.
  - El cálculo de suma y bucle de subida de niveles usa `long totalExperience` para evitar desbordamiento de `int`.

### BUG-02: Subir varios niveles de golpe perdía desbloqueos intermedios y mostraba aviso incoherente (y "En nivel 51" en nivel 50)
- **Archivo:** `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs`
- **Causa raíz:**
  1. `ProgressionManager.AddExperience` dispara `OnLevelUp(level)` en bucle para cada nivel intermedio (`startLevel + 1 .. reachedLevel`), pero `LevelUpModalUI.HandleLevelUp(int newLevel)` sobrescribía `pendingLevel`, `levelNumberText` y `rewardText` con el último nivel alcanzado, ocultando las monedas y las recetas desbloqueadas en los niveles intermedios.
  2. En nivel 50 (`MaxLevel`), `Describe` mostraba `"En nivel 51: ..."` pese a no existir nivel 51.
- **Corrección mínima:**
  - Se registran todos los niveles del salto en `pendingLevels` y la suma total en `pendingCoinsTotal` hasta que se cierra el modal (`Close()`).
  - Si hay múltiples niveles en el salto, el título muestra `¡NIVELES X–Y!`, la recompensa muestra el total acumulado, y `Describe(IReadOnlyList<int>, ...)` incluye todas las recetas desbloqueadas en todos los niveles del rango.
  - En `maxLevel >= ProgressionManager.MaxLevel`, se muestra `"¡Has alcanzado el nivel máximo!"` en lugar de `"En nivel 51: ..."`.

### BUG-03: Muebles desbloqueados por nivel no se reflejaban en el catálogo abierto hasta cerrar/reabrir o reiniciar
- **Archivo:** `Assets/_Projet/Scripts/UI/BuildUI.cs`
- **Causa raíz:** `BuildUI` escuchaba `OnExpansionUnlocked`, `OnBuildModeToggled` y `OnCoinsChanged`, pero no estaba suscrito a `GameEvents.OnLevelUp`. Si el jugador subía de nivel con el catálogo de construcción abierto, los muebles recién desbloqueados seguían apareciendo bloqueados o ausentes en la pestaña `Disponibles`.
- **Corrección mínima:** Suscripción a `GameEvents.OnLevelUp` en `OnEnable()` / `OnDisable()` con `HandleLevelUp`, que llama a `PopulateCatalog()` cuando el panel está abierto.

### BUG-04: Recetas desbloqueadas por nivel no se desbloqueaban en la tira de `CookStationUI` para `CookingStation` hasta reabrir la estación
- **Archivo:** `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- **Causa raíz:** `LevelChanged(int)` marcaba `refreshPending = true`, pero `Update()` solo reconstruía la lista y la tira de tarjetas cuando `targetAppliance != null`. Para estaciones `CookingStation` (`targetStation != null`), únicamente llamaba a `RenderSelectedRecipe()`, dejando los botones `RecipeBlocked_*` con el cartel `BLOQUEADA`.
- **Corrección mínima:** Cuando `refreshPending` es verdadero y `targetStation != null && menuSource != null`, se reordena `SortMenu()`, se preserva la selección y se reconstruye la tira con `BuildStripItems(...)` antes de `RenderSelectedRecipe()`.

### BUG-05: Barra de XP del HUD en nivel máximo 50 mostraba `0 / 94015 XP` (vacía)
- **Archivo:** `Assets/_Projet/Scripts/UI/HUDController.cs`
- **Causa raíz:** `UpdateXP(int currentXP, int currentLevel)` mostraba siempre `"{currentXP} / {requiredXP} XP"` incluso en el nivel máximo `50`, donde ya no existe siguiente nivel.
- **Corrección mínima:** Para `currentLevel >= ProgressionManager.MaxLevel`, el `xpSlider` se fija lleno (`maxValue = 1`, `value = 1`) y `xpText.text` muestra `"NIVEL MÁX."`.

---

## 2. Verificaciones Sin Bug Confirmado

- **XP por cliente (`CustomerController.TryPayForMeal`):** `TryBeginPayment()` protege con `paymentCommitted` para que un mismo cliente no pague ni otorgue XP dos veces por la misma visita.
- **Recompensas de nivel al recargar save (`ProgressionManager` / `SaveManager` / `EconomyManager`):** `HydrateFromSave` restaura `currentLevel` y `currentExperience` y solo dispara `GameEvents.TriggerExperienceChanged` (nunca `OnLevelUp`), por lo que `LevelUpModalUI.HandleLevelUp` no entrega monedas al recargar una partida.
- **HUD tras cargar (`HUDController`):** `HUDController.Start()` lee el estado actual de `ProgressionManager.Instance` y se suscribe a `GameEvents.OnExperienceChanged`, por lo que `HydrateFromSave` actualiza la barra de XP al cargar.

---

## 3. Archivos Modificados y Creados

| Archivo | Acción | Propósito |
| :--- | :--- | :--- |
| `Assets/_Projet/Scripts/Progression/ProgressionManager.cs` | Modificado | Tope estricto en nivel 50 sin sumar XP extra y acumulador `long` anti-desbordamiento. |
| `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs` | Modificado | Acumulación de niveles intermedios en saltos múltiples y mensaje de nivel máximo en 50. |
| `Assets/_Projet/Scripts/UI/BuildUI.cs` | Modificado | Refresco inmediato del catálogo al recibir `GameEvents.OnLevelUp`. |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs` | Modificado | Reconstrucción de la tira de recetas de `CookingStation` al recibir `OnLevelUp`. |
| `Assets/_Projet/Scripts/UI/HUDController.cs` | Modificado | Visualización llena (`NIVEL MÁX.`) en `UpdateXP` al alcanzar nivel 50. |
| `Assets/_Projet/Scripts/Core/Editor/NivelesEditModeTests.cs` | Creado | Suite de pruebas EditMode para progresión, saltos multinivel, UI, carga y nivel 50. |
| `Reports/L4_12/AGY/QA_NIVELES.md` | Creado | Informe final de QA. |

---

## 4. Pruebas EditMode Agregadas (`NivelesEditModeTests.cs`)

1. `CustomerPayment_AwardsExperienceOncePerCustomerVisit` — Verifica que `TryPayForMeal` solo otorga XP una vez por visita del cliente.
2. `MultiLevelJump_PreservesIntermediateUnlocks_AndModalShowsCoherentSummary` — Verifica subida de nivel 1 → 3 de golpe, desbloqueo de receta intermedia de nivel 2, título `2–3` y suma total de bonificación (`$25.000`).
3. `BuildUI_OpenCatalog_RefreshesFurnitureImmediatelyOnLevelUp` — Verifica que el catálogo abierto de muebles muestra de inmediato el mueble desbloqueado al subir de nivel.
4. `CookStationUI_OpenStation_UnlocksNewRecipeOnLevelUpWithoutReopening` — Verifica que la tira de recetas de `CookingStation` reemplaza `RecipeBlocked_*` por `Recipe_*` al subir de nivel sin reabrir el panel.
5. `HUD_XPBar_UpdatesOnSaveLoad_AndShowsMaxAtLevel50` — Verifica actualización de `xpSlider` y textos tras `HydrateFromSave`, y estado `"NIVEL MÁX."` en nivel 50.
6. `MaxLevel50_DoesNotAddMoreXP_AndDoesNotOverflow` — Verifica que `int.MaxValue` XP no desborda y que en nivel 50 no se suma más XP.
7. `ReloadSave_DoesNotAwardLevelUpRewardsTwice` — Verifica que recargar el save (`HandleLoadGame` / `HandleSaveLoaded`) no dispara `OnLevelUp` ni duplica bonificaciones.
