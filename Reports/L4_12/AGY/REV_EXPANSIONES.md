# REV_EXPANSIONES — Revisión del flujo de compra y persistencia de expansiones

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Ámbito**: Revisión estática de código y escena `02_Restaurant.unity` para `exp_crops`, `exp_terrace`, `exp_crafting`, `exp_market` y `exp_kitchen`.
- **Restricciones cumplidas**: Sin ejecutar Unity, sin `git`, sin tocar arte, escenas, `SaveData`, fórmulas ni precios.

---

## 1. Resumen por expansión

| Expansión | Cartel interior en `02_Restaurant.unity` | Precio en `ChileEconomyPrices.cs` | Sala en `02_Restaurant.unity` | Puerta / Muro compartido | Estado |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `exp_crops` (Huerto) | `( -8.2, -0.5, 0 )` (`02_Restaurant.unity:12228`) | `300000` (`ChileEconomyPrices.cs:128`) | `RestaurantExpansionRoom` (`02_Restaurant.unity:22371`, `roomBounds: (-16, -5.5, 7, 10)`) | `Wall_Left` | OK (con correcciones de carga) |
| `exp_terrace` (Terraza) | `( -5.5, 4.15, 0 )` (`02_Restaurant.unity:6870`) | `359100` (`ChileEconomyPrices.cs:129`) | `RestaurantExpansionRoom` (`02_Restaurant.unity:7196`, `roomBounds: (-9, 6, 7, 5.5)`) | `Wall_Top_Left` | OK (con correcciones de carga) |
| `exp_crafting` (Taller) | `( 8.2, 1.25, 0 )` (`02_Restaurant.unity:3658`) | `220300` (`ChileEconomyPrices.cs:128`) | `RestaurantExpansionRoom` (`02_Restaurant.unity:20523`, `roomBounds: (9, -2, 6.5, 6.5)`) | `Wall_Right` | OK (con correcciones de carga) |
| `exp_market` (Mercado) | `( 8.2, -4.2, 0 )` (`02_Restaurant.unity:22550`) | `551600` (`ChileEconomyPrices.cs:129`) | `RestaurantExpansionRoom` (`02_Restaurant.unity:23700`, `roomBounds: (9, -11.5, 6.5, 9)`) | `Wall_Right` | OK (con correcciones de carga) |
| `exp_kitchen` (Cocina) | Sin cartel ni sala interior en `02_Restaurant.unity` | `476300` (`ChileEconomyPrices.cs:128`) | Bloqueada por `ExpansionCatalogGate.KitchenExpansionSellable = false` (`ExpansionCatalogGate.cs:16`) | N/A | Bloqueada a propósito (R37 / `EXP_KITCHEN2`) |

---

## 2. Verificación punto por punto

1. **Cartel visible del lado interior**:
   - Los 4 carteles (`ExpansionSign_exp_crafting`, `ExpansionSign_exp_terrace`, `ExpansionSign_exp_crops`, `ExpansionSign_exp_market`) están colocados dentro del perímetro interior del restaurante (`02_Restaurant.unity:3658`, `6870`, `12228`, `22550`).
   - `RestaurantBootstrap.cs:1357-1362` contiene una reubicación legacy de `exp_crops` a `(-13, 7.5)` cuando `respectAuthoredWorldLayout == false`, pero en `02_Restaurant.unity:14830` `respectAuthoredWorldLayout: 1`, por lo que no se ejecuta.
   - `exp_kitchen` está omitida en `RestaurantBootstrap.SpawnInitialExpansionSigns` (`RestaurantBootstrap.cs:2550`), `ExpansionSign.CanInteract` (`ExpansionSign.cs:62`) y `ExpansionManager.CanUnlockExpansion` (`ExpansionManager.cs:106`).

2. **Precio mostrado igual al cobrado**:
   - `ChileEconomyPrices.ApplyToLoadedResources()` (`ChileEconomyPrices.cs:378-383`, ejecutado en `BeforeSceneLoad` en `ChileEconomyPrices.cs:414`) asigna `costGold` sobre los `ExpansionSO` cargados desde `Resources/Expansions`.
   - `ExpansionUI.RefreshUI()` (`ExpansionUI.cs:206`) muestra `currentExpansion.costGold` y `ExpansionManager.CanUnlockExpansion` / `UnlockExpansion` (`ExpansionManager.cs:120, 185`) validan y debitan exactamente `exp.costGold` de la misma instancia.

3. **Dinero insuficiente da aviso claro**:
   - `ExpansionUI.RefreshUI()` (`ExpansionUI.cs:201-244`) pinta `costText` en rojo (`#FF5555`), deshabilita `unlockButton.interactable` y muestra `"🪙 Monedas Insuficientes"` en `unlockButtonText`.
   - `ExpansionManager.CanUnlockExpansion()` (`ExpansionManager.cs:120-124`) retorna `false` con el mensaje `"Saldo insuficiente. Requiere ... (tienes ...)."`.
   - Si el saldo alcanza pero dejaría menos de `10000` CLP sin poder reponer el plato más barato, `OperatingCashConfirmation` (`ExpansionManager.cs:179-180`, `OperatingCashConfirmation.cs:24-43`) pide segunda confirmación mostrando advertencia en `ExpansionUI`.

4. **Puerta interior, evento `OnExpansionUnlocked`, cámara y horno a leña**:
   - `ExpansionManager.UnlockExpansion()` (`ExpansionManager.cs:175-230`) debita el oro primero (`SpendCoins`), aplica la expansión, emite `GameEvents.TriggerExpansionUnlocked(exp)` (`ExpansionManager.cs:221`) y guarda (`SaveManager.Instance.SaveGame()`).
   - `RestaurantExpansionRoom.HandleExpansionUnlocked()` (`RestaurantExpansionRoom.cs:75-81`) abre `openDoorVisual`, activa `openDoorTrigger`, desactiva `lockedDoorBlocker` y `lockedInteriorOverlay`, y activa `unlockedInteriorGroup` y `hiddenWhileLocked`.
   - `CameraController2D.HandleExpansionUnlocked()` (`CameraController2D.cs:99-105`) y `RestaurantExpansionRoom.ApplyLockState()` (`RestaurantExpansionRoom.cs:110-113`) llaman `RefreshInteriorRoomBounds()` (`CameraController2D.cs:387-409`), ampliando `minBounds`/`maxBounds` desde `baseMinBounds`/`baseMaxBounds` (`02_Restaurant.unity:9691-9693`, `dynamicRoomBounds: 1`).
   - Horno a leña (`station_horno` / `station_horno_stone`): bloqueado hasta desbloquear `exp_crops` en `BuildManager.CanPurchaseFurniture()` (`BuildManager.cs:419-424`), filtrado en `BuildUI.cs:310` y refrescado al recibir `OnExpansionUnlocked` con `exp_crops` en `BuildUI.RefreshExpansion()` (`BuildUI.cs:76-80`).

5. **Soft locks revisados**:
   - **Comprar dos veces**: bloqueado por `unlockedIDs.Contains(exp.expansionID)` en `CanUnlockExpansion` (`ExpansionManager.cs:97-101`), `ExpansionSign.isPurchased` (`ExpansionSign.cs:57`) y `ExpansionUI.Close()` tras compra exitosa (`ExpansionUI.cs:264`).
   - **Cobrar sin abrir**: `SpendCoins` se ejecuta antes de `ApplyExpansion` y `TriggerExpansionUnlocked`; si `SpendCoins` falla retorna `false` (`ExpansionManager.cs:185-190`).
   - **Puerta abierta sin comprar / desincronización al cargar**: corregido (ver sección 3).

---

## 3. Hallazgos reales corregidos

1. **`ExpansionManager.cs:238-283` (`LoadFromSaveData` no sincronizaba habitaciones ni cámara)**:
   - **Problema**: Al cargar partida vía `LoadFromSaveData` (por ejemplo, si `LoadFromSaveData` corre después de `Start()` o en recarga de partida), `ApplyExpansion(..., isPurchase: false)` actualizaba `GridManager` y carteles, pero no actualizaba `RestaurantExpansionRoom`, `ExpansionRoomController` ni `CameraController2D.RefreshInteriorRoomBounds()`.
   - **Corrección**: Se agregó `SyncSceneRoomsAndCamera()` al final de `LoadFromSaveData` sin emitir `GameEvents.OnExpansionUnlocked` (preservando el contrato de `ExpansionManager_LoadFromSaveData_DoesNotTriggerPurchaseEvent`). También se normalizaron `unlockedIDs` y `activeSigns` con `StringComparer.OrdinalIgnoreCase` (`ExpansionManager.cs:21-22, 69-72`).

2. **`RestaurantExpansionRoom.cs:62-78` (`IsPurchasedInRuntime` usaba fallback `isUnlocked` aunque existieran gestores)**:
   - **Problema**: Si `ExpansionManager` o `SaveData` indicaban que la expansión NO estaba comprada, `IsPurchasedInRuntime` devolvía igualmente el campo serializado `isUnlocked` al final del método, permitiendo puerta abierta sin comprar si `isUnlocked` quedaba en `true`.
   - **Corrección**: Si `ExpansionManager.Instance != null || save != null`, se retorna `false` cuando no figura desbloqueada en ninguno de los dos; `isUnlocked` solo queda como fallback cuando ambos gestores están ausentes.

3. **`ExpansionRoomController.cs:49-71` (`Start` sin fallback a `SaveData`)**:
   - **Problema**: `ExpansionRoomController.Start()` solo consultaba `ExpansionManager.Instance.IsExpansionUnlocked(expansionId)`. Si `Start()` corría antes que `ExpansionManager.Start()`, la habitación quedaba cerrada pese a estar comprada en `SaveData`.
   - **Corrección**: Se agregó la consulta de respaldo a `SaveManager.ExistingInstance.CurrentSave.unlockedExpansions` (paridad con `RestaurantExpansionRoom`).

4. **`ExpansionSign.cs:91-106` (`OnExpansionPurchased` sobre objeto inactivo)**:
   - **Problema**: Llamar `StartCoroutine(DisappearRoutine())` si el GameObject del cartel está inactivo en jerarquía genera error en Unity.
   - **Corrección**: Guardia temprana `if (!gameObject.activeInHierarchy) { gameObject.SetActive(false); return; }`.

---

## 4. Verificación

- **Unity EditMode/PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Verificación estática**: Balance de llaves verificado (`diff = 0`) en los 4 scripts modificados.
