# Informe: Fix Guardado y Servicio 2 (Hallazgos 4, 6 y 12)

- **Fecha**: 2026-12-21
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Base**: `Reports/L4_12/AGY/PROPUESTA_GUARDADO_SERVICIO.md` (aprobación de Claude y decisión del dueño-delegado para el hallazgo 6)
- **Alcance**: Implementación en C# de producción de los hallazgos 4, 6 y 12 + pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/GuardadoServicio2EditModeTests.cs`. Sin ejecutar Unity ni shell, sin git, sin tocar arte, escenas, `QuestSO`, `SaveData.cs` ni archivos reservados por Codex (`ExpansionManager.cs`, `BuildManager.cs`, `PhoneShopService.cs`, `PhoneUIController.cs`, `ChileEconomyPrices.cs`). El hallazgo 5 queda sin implementar por decisión pendiente del dueño.

---

## Resumen de cambios por hallazgo

| # | Archivo | Líneas | Cambio aplicado |
|---|---|---|---|
| 4 | `Assets/_Projet/Scripts/Customers/CustomerController.cs` | 1456–1460 | En `ResumeWaiting`, tras `SeatAtAssignedChair()`, calcula `seatedDirection` desde `assignedChair.rotationDegrees`, invoca `UpdateSeatedSortingOrder()` y `EnterSeatedPose()` antes de `EnsureSeatedIdlePose()`. |
| 6 | `Assets/_Projet/Scripts/Save/SaveManager.cs` | 322–326 | En `OnApplicationPause(false)`, elimina el bucle que llamaba a `CookingStation.AdvanceSuspendedTime(elapsed)` y únicamente reinicia `kitchenPauseTimestamp = 0`, congelando cocción con paridad respecto a electrodomésticos y paciencia. |
| 12 | `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs` | 259–266 | En `DiscardUnsafeDishes()`, captura el nombre del plato antes de destruirlo y, si `Application.isPlaying` y `UI.FloatingTextManager.Instance != null`, muestra un aviso visual `ShowWarning($"¡{dishName} venció en mostrador!", transform.position + Vector3.up)`. |

---

## Detalle de cambios

### Hallazgo 4 — Pose sentada y sorting order al restaurar comensales
- **Archivo y método**: `Assets/_Projet/Scripts/Customers/CustomerController.cs:1450-1461` (`ResumeWaiting`).
- **Motivo**: `ResumeWaiting` llamaba a `EnsureSeatedIdlePose()`, pero al no haberse ejecutado `EnterSeatedPose()`, `seatedPoseActive` permanecía en `false` y el método retornaba de inmediato dejando al cliente de pie y sin recalcular su `sortingOrder` ni desactivar `appearanceController`.
- **Cambio exacto**:
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs:1456-1459`:
    ```csharp
    seatedDirection = Characters.CharacterExtendedAnimationPlayer.DirectionFromChairRotation(
        assignedChair != null ? assignedChair.rotationDegrees : 0);
    UpdateSeatedSortingOrder();
    EnterSeatedPose();
    ```

### Hallazgo 6 — Congelación de cocción y paciencia en pausa / segundo plano
- **Archivo y método**: `Assets/_Projet/Scripts/Save/SaveManager.cs:308-327` (`OnApplicationPause`).
- **Motivo**: Al volver de pausa (`pauseStatus == false`), solo `CookingStation.allActiveStations` recibía `AdvanceSuspendedTime(elapsed)`, pudiendo quemar platos mientras `ApplianceWorkstation` y la paciencia de los clientes permanecían congelados. Siguiendo la decisión del dueño-delegado, durante pausa/segundo plano no se avanza tiempo ni se queman platos.
- **Cambio exacto**:
  - `Assets/_Projet/Scripts/Save/SaveManager.cs:322-326`: reemplazado el bucle sobre `CookingStation.allActiveStations` por `kitchenPauseTimestamp = 0;`.

### Hallazgo 12 — Aviso visual al descartar platos vencidos en mostrador
- **Archivo y método**: `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:245-272` (`DiscardUnsafeDishes`).
- **Motivo**: `HasSpace()` llama a `DiscardUnsafeDishes()` y destruía platos vencidos no reservados sin dar retroalimentación visual al jugador.
- **Cambio exacto**:
  - `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:259-266`: obtiene `dishName` desde `dish.recipeData` (respaldo `"Plato"`), destruye `dish.gameObject` y, cuando `Application.isPlaying` y `UI.FloatingTextManager.Instance != null`, llama a `floatingText.ShowWarning(...)`.

---

## Pruebas EditMode agregadas

Archivo nuevo: `Assets/_Projet/Scripts/Core/Editor/GuardadoServicio2EditModeTests.cs` (`[Category("L4_12_GUARDADO_SERVICIO")]`), siguiendo el patrón de `ServicioFlujoFixEditModeTests.cs`:

1. `CustomerRestorePose_SetsSeatedPoseActive_AndDisablesAppearanceController` (`GuardadoServicio2EditModeTests.cs:54-89`)
2. `CustomerRestorePose_AppliesNorthSouthSortingOrder` (`GuardadoServicio2EditModeTests.cs:92-136`)
3. `OnApplicationPause_Resume_DoesNotBurnCookingStationDish` (`GuardadoServicio2EditModeTests.cs:139-168`)
4. `OnApplicationPause_CookingAndAppliance_StaySynchronized` (`GuardadoServicio2EditModeTests.cs:171-202`)
5. `DiscardUnsafeDishes_RemovesExpiredUnreservedDish_AndPreservesSafeOrReserved` (`GuardadoServicio2EditModeTests.cs:205-236`)

---

## Pendientes y verificación

- **Unity / EditMode**: `NOT_RUN` en esta sesión por restricción explícita de no ejecutar Unity ni comandos de shell. Queda pendiente compilar y ejecutar la categoría `L4_12_GUARDADO_SERVICIO` en Unity.
- **Hallazgo 5**: No implementado (pendiente de decisión del dueño, según instrucción).
- **Archivos reservados por Codex**: No modificados ni requeridos para estos tres arreglos.
