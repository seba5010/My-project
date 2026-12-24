# Informe QA_COCINA_UI — Interfaz de Estaciones de Cocina

**Fecha**: 2026-12-24  
**Agente**: Antigravity (L4_12 / AGY)  
**Alcance**: Revisión estática en código de `CookStationUI`, `KitchenStationView`, `CookingStation`, `ApplianceWorkstation`, `CraftingStation`, `KitchenActor`, `PhoneUIController`, `EscapeRouter` y `UIInputFocusGuard` (incluyendo paneles unificados de refrigerador, congelador, microondas, fregadero, procesador, horno, parrilla y freidora).

---

## 1. Resumen Ejecutivo

Todas las estaciones de cocina (`CookingStation`: cocina, horno, parrilla, freidora; y `ApplianceWorkstation`: refrigerador, congelador, microondas, fregadero, procesador, molino; además de `MicrowaveUI` y `PreservationUI` que delegan a `ApplianceWorkstation`) comparten `CookStationUI` como interfaz de selección/inicio y `KitchenStationView` como interfaz de progreso/retiro en mundo.

Durante la auditoría se confirmaron **4 bugs reales** y se verificó que las protecciones críticas de negocio (consumo único de ingredientes, bloqueo de recetas no desbloqueadas, manos llenas al retirar platos y R10 sin halos frontales) ya estaban cubiertas en código.

---

## 2. Bugs Confirmados y Corregidos

### B1. `CookStationUI` no se registraba en `EscapeRouter`
- **Archivo**: `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- **Hallazgo**: `OpenForStation` y `OpenForAppliance` activaban el overlay sin llamar a `EscapeRouter.Register(this, Close)`, y `Close()` no llamaba a `EscapeRouter.Unregister(this)`. Si se invocaba `EscapeRouter.HandleBackPress()`, `CookStationUI` no estaba en la pila LIFO.
- **Corrección**: Se registró `EscapeRouter.Register(this, Close)` al abrir en `OpenForStation` y `OpenForAppliance`, y `EscapeRouter.Unregister(this)` en `Close()`, manteniendo intacto `UIInputFocusGuard.KitchenClosed()` / `KitchenBackPressed`.

### B2. Abrir el teléfono no cerraba `CookStationUI`
- **Archivos**: `Assets/_Projet/Scripts/UI/PhoneUIController.cs`, `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- **Hallazgo**: `PhoneUIController.TogglePhone()` y `PhoneUIController.OpenToView()` cerraban `StaffMenuUI.Instance` al abrir el teléfono, pero no cerraban `CookStationUI.Instance`. Además, `CookStationUI.Update()` no verificaba `UIInputFocusGuard.IsPhoneBlockingWorld`.
- **Corrección**:
  - En `PhoneUIController.TogglePhone()` y `OpenToView()`: al abrir, cierra `CookStationUI.Instance` si `CookStationUI.IsVisible`.
  - En `CookStationUI.Update()`: si `UIInputFocusGuard.IsPhoneBlockingWorld` es verdadero, invoca `Close()` y retorna.

### B3. `CookStationUI` permanecía abierta si el jugador se alejaba de la estación
- **Archivo**: `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- **Hallazgo**: `CookStationUI.Update()` validaba el estado de la estación pero no comprobaba si el jugador (`PlayerController.Instance`) se había alejado tras abrir el panel.
- **Corrección**: Se guarda `openPlayerPosition` al abrir (`RecordOpenPlayerPosition()`) y en `Update()` se cierra automáticamente el panel si `PlayerController.Instance` se encuentra a más de `3.5f` unidades de la estación y se desplazó más de `1.5f` unidades desde su posición de apertura (evitando falsos cierres cuando el jugador toca una estación desde lejos en pantalla).

### B4. R27: Falta de fallback a `IngredientSO` en íconos y posible truncamiento de nombres largos en escritorio
- **Archivo**: `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- **Hallazgo**:
  - En `RenderSelectedRecipe()` y `RefreshMobileContent()`, el ícono del ingrediente usaba `req.ingredient.icon` directamente sin consultar el fallback canónico `Resources.Load<IngredientSO>("Ingredients/" + req.ingredient.ingredientID)?.icon` cuando `icon` es nulo. (La prevención de cuadros blancos `image.enabled = sprite != null` ya estaba presente en `K.Image`, `MobileImage` y `MobileSkin`).
  - En la vista escritorio de `RenderSelectedRecipe()`, `RecipeName` (`350x60` a `30 pt`) no tenía `resizeTextForBestFit`, por lo que nombres de recetas largos podían truncarse verticalmente.
- **Corrección**:
  - Se añadió `ResolveIngredientIcon(IngredientSO)` con fallback a `Resources/Ingredients/{ingredientID}` y se aplicó en escritorio y móvil.
  - Se habilitó `resizeTextForBestFit = true` (`resizeTextMinSize = 16`, `resizeTextMaxSize = recipeNameText.fontSize`) en `RecipeName`.

---

## 3. Puntos Auditados Sin Bug (Comportamiento Correcto Verificado)

- **Elegir receta y favoritos**: `BuildStripItems`, `MealIntervalChanged` y `AddFavorite` ordenan correctamente con `RecipeMenuOrdering` y actualizan la selección por `recipeID`.
- **Receta bloqueada**: `CookingStation.CanCook` y `CommitCooking` verifican `RecipeManager.Instance.IsRecipeUnlocked`, `ApplianceWorkstation.CheckForActor` verifica `Unlocked(op)`, y `CookStationUI` deshabilita el botón `start` e impide iniciar cocción.
- **Consumo de ingredientes (sin cocción gratis ni doble descuento)**: `ReservePreparation`/`Reserve` solo reservan y validan; el descuento ocurre una sola vez en `CommitCooking` (protegido por `committing`) o en `ApplianceWorkstation.Commit` / `CraftingStation.StartCraftingImmediate`.
- **Retirar plato sin espacio en las manos**: `KitchenActor.TryRequestCollect` y `RequestApplianceCollect` exigen `Available` (`CarriedDish == null`), rechazando el retiro si el actor ya carga un plato.
- **Progreso y retiro (listo o quemado)**: `KitchenStationView.LateUpdate()` muestra anillos de progreso, temporizador, botón `ReadyOrSpoiledDish` para recoger o limpiar quemados, y oculta pasos manuales cuando el ayudante IA está preparando.
- **Cerrar con botón `SetAsLastSibling` y dimmer**: `closeButton.transform.SetAsLastSibling()` y `mobileClose.transform.SetAsLastSibling()` se invocan en construcción, layout y render; `RestaurantDim` invoca `Close()`.
- **R10 (sin halos frontales sobre estaciones)**: `CookingStation.EnsureCookingFX()` y `CraftingStation.EnsureActiveFXBehindStation()` fuerzan `sortingOrder <= stationRenderer.sortingOrder - 1` y alfa `<= 0.45f`; `DayNightVisualController.CleanupKitchenStationResidualHalos` elimina `Station_NightEmber` y `LightHalo` residuales.
- **Estación abierta mientras otra cocina**: `CookStationUI` opera ligado a `targetStation` / `targetAppliance` y no mezcla datos de otras estaciones.

---

## 4. Pruebas EditMode Agregadas

Archivo creado: `Assets/_Projet/Scripts/Core/Editor/CocinaUiEditModeTests.cs` (sin `DontDestroyOnLoad`, usando `EditModeStaticScope`, `KitchenTestSaveManager` y reflexión `Public|NonPublic|Instance` / `Static`):
1. `CloseButton_IsLastSibling_AndCloseHidesView`
2. `EscapeRouter_BackPress_ClosesCookStationUI`
3. `PhoneOpening_ClosesCookStationUI`
4. `PlayerMovingAway_ClosesCookStationUI`
5. `R27_IngredientIconFallback_AndNoWhiteSquareWhenMissing`
6. `LongRecipeName_EnablesBestFit_ToPreventTruncation`
7. `BlockedRecipe_CannotBeCooked`
8. `CannotCollectDish_WhenActorHandsAreFull`
9. `R10_CookingStationFX_RendersBehindStation`

---

## 5. Verificación de Compilación (`precompila.py`)

Comando ejecutado después de la última edición:
`python Reports/Dispatch/precompila.py`

Resultado (exit code `0`):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (147 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
