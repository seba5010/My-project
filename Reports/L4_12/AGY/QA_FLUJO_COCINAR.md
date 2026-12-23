# QA_FLUJO_COCINAR — Revisión del Flujo Completo de Cocina (PC y Móvil)

**Fecha**: 2026-12-23  
**Alcance revisado**:
- [CookingStation.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Cooking/CookingStation.cs)
- [ApplianceWorkstation.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs)
- [KitchenActor.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Cooking/KitchenActor.cs)
- [CookStationUI.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/CookStationUI.cs)
- Apoyo verificado en solo lectura: [KitchenStationView.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/KitchenStationView.cs), [DeliveryCounter.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs), [CookingRules.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Cooking/CookingRules.cs), [KitchenReferenceLayout.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/KitchenReferenceLayout.cs), [PhoneUIController.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/UI/PhoneUIController.cs).

---

## Resultado por Punto de Verificación

### 1. Descuento y devolución única de ingredientes
- **Estado**: OK (sin bugs).
- **Análisis**:
  - `CookingStation.ReservePreparation` y `ApplianceWorkstation.Reserve` solo reservan la estación en `StationState.Preparing` sin descontar ingredientes.
  - El consumo ocurre una única vez al finalizar la preparación en `CookingStation.CommitCooking` (protegido por la bandera `committing` ante reentrancia desde `OnInventoryUpdated`) y en `ApplianceWorkstation.Commit` (cambiando `state` a `StationState.Cooking` antes de consumir).
  - Si se cancela durante `Preparing` (`KitchenActor.CancelTask` → `FinishTask` → `ReleaseTask`), la estación vuelve a `Idle` sin haber descontado stock, evitando pérdidas o devoluciones duplicadas.

### 2. Transición Cocinando → Listo → Quemado y respeto de pausa
- **Estado**: OK (sin bugs).
- **Análisis**:
  - `CookingStation.Update` avanza `currentCookTimer` con `Time.deltaTime * _cachedCombinedCookSpeed` y `readyElapsed` con `Time.deltaTime`. Al alcanzar `totalCookTime` (`CookingRules.EffectiveCookTime`) ejecuta `OnCookingFinished()` (`StationState.DishReady`) y al alcanzar `GraceSeconds` (si `canSpoilOnStation`) ejecuta `BurnDish()` (`StationState.Burnt`).
  - `ApplianceWorkstation.TickProduction(Time.deltaTime)` y `CraftingStation.TickCrafting` (con guardia `if (Time.timeScale <= 0f) return;`) también usan `Time.deltaTime`, por lo que `Time.timeScale = 0f` detiene el avance del tiempo en pausa.

### 3. Retiro del plato a manos del jugador o al mostrador sin duplicación
- **Estado**: OK (sin bugs).
- **Análisis**:
  - `CookingStation.CollectFinishedDish` → `KitchenActor.TryRequestCollect` reserva un slot en `DeliveryCounter.TryReserveKitchenSlot` (cuando no es `outputIngredient`) y llama a `CookingStation.ReservePickup` (`TaskOwner != null` bloquea un segundo actor).
  - `CookingStation.TakeFinishedDish` nulifica `finishedDish` y llama a `ResetStation()` antes de retornar el `DishInstance`. `CollectPreparedIngredient` también nulifica `finishedDish` antes de `InventoryManager.AddItem`.
  - `DeliveryCounter.DepositKitchenDish` y `PlaceDish` verifican `!readyDishes.Contains(dish)`. Si la caminata al mostrador falla, `KitchenActor` conserva `CarriedDish` (o lo transfiere a `worker.carryingDish` si es ayudante) sin duplicar instancias.

### 4. Dos estaciones cocinando simultáneamente no se mezclan
- **Estado**: OK (sin bugs).
- **Análisis**:
  - `currentState`, `currentRecipe`, `currentCookTimer`, `totalCookTime`, `readyElapsed`, `finishedDish`, `TaskOwner` y `occupiedSocketId` son campos de instancia en cada `CookingStation` (y análogamente en `ApplianceWorkstation`).
  - `CommitCooking` / `Commit` liberan `TaskOwner = null` al pasar a `Cooking`, permitiendo al mismo actor iniciar otra estación de inmediato sin interferir con la primera.

### 5. Alejarse o abrir el teléfono mientras cocina no pierde el plato
- **Estado**: OK (sin bugs).
- **Análisis**:
  - Durante `StationState.Cooking` y `StationState.DishReady`, `CookingStation.Update` corre de forma independiente al `KitchenActor` (`TaskOwner == null`).
  - `PhoneUIController` no modifica `Time.timeScale` ni cancela estaciones en cocción; abrir el teléfono o cancelar una tarea posterior en `KitchenActor` no altera ni pierde el plato en cocción o listo.

### 6. Panel de cocina en móvil: botón cerrar visible y textos ≥ 14 pt
- **Estado**: OK (sin bugs).
- **Análisis**:
  - En `CookStationUI.LayoutMobileView`: `mobileStationTitle` ocupa `(16, 12, mobileWidth - 120, 56)`, `mobileClose` ocupa `(mobileWidth - 96, 16, 80, 48)` (sin solapamiento horizontal) y `mobileViewport` comienza en `y = 82` (debajo del botón cerrar que termina en `y = 64`). Además, `mobileClose.transform.SetAsLastSibling()` se invoca en `BuildMobileView` y `LayoutMobileView`.
  - `CookStationUI.MobileText` fuerza `Mathf.Max(14, size)` y `UIFontHelper.ScaleFontSize(baseSize, 14)`. Los textos más pequeños en móvil (`mobileActorStatus`, `Name` y `TimeOrLevel` en `BuildMobileRecipes`) usan `14 pt`, cumpliendo el mínimo de `>= 14 pt`.

---

## Cambios Realizados
- **Código de producción**: Sin modificaciones (no se detectaron bugs reales en los 4 scripts auditados).
- **Pruebas EditMode agregadas**: [QaFlujoCocinarEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/QaFlujoCocinarEditModeTests.cs)
  - `CookStart_DeductsIngredientsOnce_AndCancelDuringPrep_LeavesStockIntact`
  - `Cooking_TransitionsCookingToReadyToBurnt_AndPauseStopsTime`
  - `TakeFinishedDish_MovesToActorOrCounter_WithoutDuplication`
  - `TwoStationsCookingSimultaneously_DoNotMixStateOrTimers`
  - `WalkingAwayOrCancellingActorWhileCooking_DoesNotLoseDish`
  - `CookStationUI_MobileView_DoesNotCoverCloseButton_AndAllTextsAtLeast14Pt`
  - *Nota*: Por restricción explícita de no ejecutar Unity, las pruebas fueron redactadas y verificadas por inspección estática sin ejecución del Test Runner.
