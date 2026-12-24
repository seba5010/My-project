# QA_EXPANSIONES_FLUJO — Revisión de punta a punta de las 4 expansiones (R37)

**Fecha:** 2026-12-24  
**Alcance:** `exp_crops` (Huerto), `exp_terrace` (Terraza), `exp_crafting` (Taller) y `exp_market` (Mercado) según regla R37 de `AGENTS.md`.  
**Modo de verificación:** Revisión estática de código/escena/assets + pruebas EditMode + `python Reports/Dispatch/precompila.py` (sin ejecutar Unity).

---

## 1. Resumen de hallazgos

| Punto auditado | Estado | Detalle |
| --- | --- | --- |
| Precios canónicos (220.300 a 551.600 CLP) | OK | `ChileEconomyPrices.ExpansionPrices` aplica en `BeforeSceneLoad` los montos `exp_crafting: 220300`, `exp_crops: 300000`, `exp_terrace: 359100`, `exp_market: 551600`. |
| Bloqueo sin saldo suficiente / doble cobro | OK | `ExpansionManager.CanUnlockExpansion` y `UnlockExpansion` validan `unlockedIDs`, `ExpansionCatalogGate.IsSellable`, nivel, maestría y `EconomyManager.SpendCoins` antes de aplicar expansión o disparar evento. |
| `ExpansionSign` y desaparición tras compra | OK | `ExpansionSign.CanInteract` bloquea si `isPurchased` o si `ExpansionManager.IsExpansionUnlocked` es `true`. `ApplyExpansion(..., isPurchase: true)` llama `OnExpansionPurchased()`, y `LoadFromSaveData` + `RegisterSign` desactivan el cartel (`SetActive(false)`). |
| `ExpansionUI` | Corregido (mínimo) | `ExpansionUI.RefreshUI()` ahora también comprueba `alreadyUnlocked` (`ExpansionManager.Instance.IsExpansionUnlocked(...)`) para deshabilitar `unlockButton` y mostrar `"✓ Ya Desbloqueada"` si se abriera el modal sobre una expansión ya comprada. |
| `RestaurantExpansionRoom` y puerta interior | OK | En `02_Restaurant.unity`, las 4 salas usan `RestaurantExpansionRoom` con `lockedDoorBlocker`, `openDoorVisual`, `openDoorTrigger` y `roomBounds` configurados. Al comprar o recargar, `ApplyLockState` abre puerta, activa trigger y habilita el cruce por `sharedWallName`. |
| `GameEvents.OnExpansionUnlocked` | OK | Se dispara exactamente 1 vez al comprar en `ExpansionManager.UnlockExpansion` y no se re-dispara en `LoadFromSaveData`. |
| `CameraController2D` (`dynamicRoomBounds`) | OK | `baseMinBounds (-9, -12)` / `baseMaxBounds (9, 6)` y `RefreshInteriorRoomBounds()` expanden `minBounds`/`maxBounds` sumando `RoomBounds` de cada `RestaurantExpansionRoom` desbloqueada. |
| Horno a leña (`station_horno`) con `exp_crops` | OK | `BuildManager.CanPurchaseFurniture` habilita `station_horno` y `station_horno_stone` únicamente cuando `exp_crops` está desbloqueada; `BuildUI` refresca catálogo al recibir `OnExpansionUnlocked`. |
| Parcelas `CropPlot` del huerto | OK | `CropPlot.IsHuertoUnlocked()` bloquea interacción, siembra, fertilización y cosecha hasta que `exp_crops` esté en `ExpansionManager` o `SaveData`. |
| Restauración al cargar partida guardada | OK | `ExpansionManager.Start()` ejecuta `ApplyInitialLockState()` seguido de `SyncWithSaveData()` -> `LoadFromSaveData()` -> `SyncSceneRoomsAndCamera()`, y `RestaurantExpansionRoom.Start()` tiene fallback directo a `SaveData.unlockedExpansions`. |

---

## 2. Cambio realizado

- [ExpansionUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/ExpansionUI.cs): en `RefreshUI()`, se agregó `alreadyUnlocked` para impedir que `unlockButton` quede interactuable si se invoca `Open()` sobre una expansión ya desbloqueada.
- [ExpansionesFlujoEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/ExpansionesFlujoEditModeTests.cs): nuevas pruebas EditMode complementarias a `QaExpansionesEditModeTests` y `ExpansionesEditModeTests` (sin duplicarlas):
  - `ExpansionUI_ClickUnlock_RespectsInsufficientCoins_AndCompletesValidPurchase`
  - `ReloadViaStart_WithAllFourExpansionsSaved_OpensAllRooms_HidesSigns_AndPreventsDoubleCharge`

---

## 3. Verificación (`precompila.py`)

Comando ejecutado: `python Reports/Dispatch/precompila.py`

```text
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (110 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```

- **Nota:** Unity no fue ejecutado por restricción explícita de la tarea; las pruebas EditMode quedaron compiladas sin errores y listas para correr en Test Runner.
