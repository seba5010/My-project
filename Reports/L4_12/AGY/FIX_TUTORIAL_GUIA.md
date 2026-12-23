# Informe FIX_TUTORIAL_GUIA

**Fecha**: 2026-12-23
**Referencia**: [AUDIT_TUTORIAL_PASOS.md](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/AUDIT_TUTORIAL_PASOS.md)
**Estado**: Implementado (sin ejecución de Unity ni comandos Git destructivos, según restricción de la tarea).

---

## 1. Cambios Realizados

### 1.1 Suscripción de `TutorialManager` a `RestaurantOperatingManager`
- **Archivo**: `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
- Se agregaron `OnEnable()` y `OnDisable()` con `SubscribeOperatingManager()` / `UnsubscribeOperatingManager()` (también invocado en `RegisterEvents()`, `TriggerCurrentStepMessage()` y limpieza en `OnDestroy()`).
- `TutorialManager` se suscribe a `RestaurantOperatingManager.Instance.OnOperatingStateChanged` para refrescar el texto del banner (`TriggerCurrentStepMessage()`) cuando el jugador abre o cierra el restaurante durante `TutorialStep.ServeCustomer`.
- En `GetMessageForStep(TutorialStep.ServeCustomer)` y `TutorialTargetIndicator.RefreshServiceTarget()`, tanto `RestaurantOperatingState.Closed` como `RestaurantOperatingState.Closing` se consideran cerrados para admisión, mostrando la indicación para reabrir el local.

### 1.2 Retiro del plato en `ServeCustomer` y flecha hacia `CookingStation`
- **Archivos**: `Assets/_Projet/Scripts/Managers/TutorialManager.cs`, `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs`
- El texto de `TutorialStep.ServeCustomer` ahora detalla cómo retirar el plato de la estación:
  - **Móvil**: *"Cuando el plato esté listo, toca la estación para retirarlo y sírvelo en la mesa; al cobrar avanzarás."*
  - **PC**: *"Cuando el plato esté listo, haz clic en la estación (o pulsa E) para retirarlo y sírvelo en la mesa; al cobrar avanzarás."*
- En `TutorialTargetIndicator.RefreshServiceTarget()`, cuando no hay un plato listo ya colocado en `DeliveryCounter` ni pedidos pendientes por tomar, se busca una `CookingStation` activa en estado `StationState.DishReady` (con `TutorialManager.ProducesDish(station.DisplayRecipe)`) y se apunta la flecha a la estación con la etiqueta `"¡RETIRAR PLATO!"`.

### 1.3 Guía de teléfono y avance en `ExplainMarketAndFarming`
- **Archivo**: `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
- `GetMessageForStep(TutorialStep.ExplainMarketAndFarming)` indica explícitamente cómo abrir el teléfono:
  - **Móvil**: *"Abre el teléfono tocando la pestaña de la esquina inferior derecha..."*
  - **PC**: *"Abre el teléfono con P o haz clic en la pestaña de la esquina inferior derecha..."*
- Ambos casos indican *"Pulsa Siguiente para continuar."* al final del mensaje.

### 1.4 Recuperación si el plato se quema durante el tutorial
- **Archivos**: `Assets/_Projet/Scripts/Core/GameEvents.cs`, `Assets/_Projet/Scripts/Cooking/CookingStation.cs`, `Assets/_Projet/Scripts/Managers/TutorialManager.cs`, `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs`
- Se añadió `GameEvents.OnDishBurnt` / `GameEvents.TriggerDishBurnt(object station)`, disparado al final de `CookingStation.BurnDish()`.
- `TutorialManager` se suscribe a `GameEvents.OnDishBurnt` (`RegisterEvents()` / `OnDestroy()`) para refrescar el mensaje si el plato se quema durante `CookFirstDish` o `ServeCustomer`.
- Cuando `HasBurntDishOnStation()` detecta una estación en `StationState.Burnt`, `GetBurntDishMessage(isMobile)` explica que se puede limpiar la estación y cocinar otro plato, e indica cómo conseguir ingredientes (tienda del teléfono en la esquina inferior derecha cuando la ciudad está bloqueada; parcela, puestos de la villa o tienda del teléfono cuando está abierta).
- En `TutorialTargetIndicator.RefreshServiceTarget()`, si un comensal espera plato y hay una estación en `StationState.Burnt`, la flecha apunta a la estación con `"¡LIMPIAR!"`.

### 1.5 Tipografía y Raycasts
- Verificado en `TutorialUI.cs`: todos los textos del banner (`speakerNameText` 20 pt, `stepBadgeText` 15 pt, `instructionText` 18 pt, `nextButtonText` 15 pt, `skipButtonText` 15 pt) son mayores o iguales a 14 pt.
- Verificado en `TutorialTargetIndicator.cs`: `statusArrow` y `pulseHighlightImage` mantienen `raycastTarget = false`.

---

## 2. Pruebas EditMode Agregadas
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/FixTutorialGuiaEditModeTests.cs`
- Categoría: `[Category("VDC_FIX_TUTORIAL_GUIA")]`
- Pruebas incluidas (usando únicamente APIs públicas/reflexión estándar, sin llamadas `internal` y sin ejecutar Unity):
  1. `ServeCustomer_RefreshesBannerOnOperatingStateChange_AndUnsubscribesOnDisable`
  2. `ServeCustomer_ExplainsHowToWithdrawDish_MobileAndPC`
  3. `ServeCustomer_IndicatorPointsToCookingStation_WhenDishIsReady`
  4. `ExplainMarketAndFarming_ExplainsPhoneTabAndNextButton`
  5. `BurntDishDuringTutorial_ExplainsCookingAnotherAndIngredients_AndRefreshesOnEvent`
  6. `TutorialUI_TextsAtLeast14Pt_AndHighlightsHaveRaycastTargetFalse`

---

## 3. Archivos Modificados / Creados (y Restricciones Respetadas)
- Modificados:
  - `Assets/_Projet/Scripts/Core/GameEvents.cs`
  - `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
  - `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
  - `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs`
- Creados:
  - `Assets/_Projet/Scripts/Core/Editor/FixTutorialGuiaEditModeTests.cs`
  - `Reports/L4_12/AGY/FIX_TUTORIAL_GUIA.md`
- Intactos (no tocados): `Table.cs`, `PlayerController.cs`, `TouchInputManager.cs`, `CustomerController.cs`, `SaveData.cs`, `CustomerManager.cs`, `WorkerManager.cs`, arte, escenas, fórmulas de economía y recompensas.
