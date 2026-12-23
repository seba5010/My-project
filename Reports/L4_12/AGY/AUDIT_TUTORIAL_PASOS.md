# Auditoría de Pasos del Tutorial de Don Mateo (Pasos 1–4)

**Alcance**: Solo lectura del código fuente (`TutorialManager.cs`, `TutorialUI.cs`, `TutorialTargetIndicator.cs`, `CookingStation.cs`, `CookStationUI.cs`, `CustomerController.cs`, `CustomerManager.cs`, `RestaurantOperatingManager.cs`, `KitchenActor.cs`, `PlayerController.cs`, `HUDController.cs`, `PhoneUIController.cs`, `InventoryManager.cs`, `SaveManager.cs`).
**Exclusión**: Paso 0 (`HarvestFirstCrop = 0`) excluido según alcance solicitado; solo se referencia cuando su transición afecta a pasos posteriores.

---

## 1. Resumen por Paso (después del Paso 0)

### Paso 1: `CookFirstDish` (Paso 2 de 5 en UI: *"Cocina el Plato"*)

- **Qué acción lo completa**:
  - **Automática por evento**: `GameEvents.OnCookingStarted` cuando `ProducesDish(recipe)` es `true` (`recipe != null && recipe.outputIngredient == null`), lo que ocurre en `CookingStation.CommitCooking` (`Assets/_Projet/Scripts/Cooking/CookingStation.cs:335`) al iniciar la cocción de un plato (no espera a que termine de cocinarse). Listener en `TutorialManager.HandleCookingStarted` (`Assets/_Projet/Scripts/Managers/TutorialManager.cs:125-132`).
  - **Manual**: Botón **"Siguiente ➜"** (`TutorialUI.cs:500-516`) o atajos `N` / `Gamepad.buttonWest` (`TutorialUI.cs:96-114, 146`), que invocan `TutorialManager.NextStepFromButton()` (`TutorialManager.cs:256-266`).
- **¿Puede quedar atascado si hace las cosas en otro orden?**:
  - **Si ya cocinó antes (en Paso 0)**: `TutorialManager.HandleCookingStarted` guarda `cookedDishBeforeStep = true` (`TutorialManager.cs:131`), y al avanzar a `CookFirstDish`, `ResolveEffectiveStep` (`TutorialManager.cs:226-243`) salta automáticamente a `ServeCustomer` si `cookedDishBeforeStep || HasActiveOrReadyDishOnStation()`.
  - **Riesgo de desincronización si recarga partida**: `cookedDishBeforeStep` es un `bool` en memoria y **no se persiste** en `SaveData` (`TutorialManager.cs:105-106, 353-366`). Si cocinó durante el Paso 0, retiró el plato de la estación (al `DeliveryCounter` o al inventario/comensal) y guardó/recargó antes de terminar el Paso 0, `HasActiveOrReadyDishOnStation()` (`TutorialManager.cs:245-254`) solo revisa `CookingStation.allActiveStations` (`Cooking`, `Preparing`, `DishReady`) y no `DeliveryCounter`, por lo que volverá a pedir cocinar.
  - **Si se acabó el ingrediente**: No hay entrega automática de ingredientes de respaldo en el tutorial. El jugador puede comprar en la tienda del teléfono (`TutorialUI.SyncPhoneRaycastBlock` en `TutorialUI.cs:212-227` desactiva el raycaster del banner para permitir usar el teléfono) o usar **"Siguiente ➜"** / **"Saltar"**.
- **¿El texto explica bien qué tocar en móvil y en PC?**:
  - **Móvil**: *"¡Excelente! Ahora toca la Cocina a Gas (o usa el joystick y el botón de acción) para preparar tu primer platillo."* (`TutorialManager.cs:283`).
  - **PC**: *"¡Excelente! Ahora haz clic en la Cocina a Gas (o acércate con WASD y pulsa E) para preparar tu primer platillo."* (`TutorialManager.cs:284`).
  - **Evaluación**: Diferencia correctamente móvil vs PC para interactuar con la estación. Sin embargo, al abrir `CookStationUI` no indica que dentro del panel debe elegir una receta y pulsar cocinar, aunque `CookStationUI` tiene `sortingOrder = 10000` (`CookStationUI.cs:138`), por lo que no queda tapado por `TutorialUI` (`TutorialSortingOrder = 300`, `TutorialUI.cs:38`). En PC, el botón secundario muestra `"Siguiente\nN / X"` (`TutorialUI.cs:842`), donde `X` corresponde a gamepad (`buttonWest`), lo cual puede confundir a usuarios de teclado.
- **Formas de recuperarse**:
  - Botón **"Siguiente ➜"** siempre visible (`TutorialUI.cs:837`).
  - Botón **"Saltar"** con doble confirmación de 3s (`TutorialUI.cs:43, 569-597`) que llama `SkipTutorial()` -> `CompleteTutorial()` (otorga recompensa completa: 15.000 monedas y 25 XP, `TutorialManager.cs:320-322`).
  - `TutorialTargetIndicator.UpdateTargetForStep` (`TutorialTargetIndicator.cs:535-558`) apunta con flecha flotante a la `StationType.Cocina`.

---

### Paso 2: `ServeCustomer` (Paso 3 de 5 en UI: *"Servicio al Comensal"*)

- **Qué acción lo completa**:
  - **Automática por evento**: `GameEvents.OnCustomerServed` con `satisfied == true` (`CustomerController.cs:2099`), verificado por `TutorialManager.ShouldAdvanceAfterPaidService` (`TutorialManager.cs:139-142`) en `HandleCustomerServed` (`TutorialManager.cs:183-189`). Avanza al **cobrar** el servicio, no al entregar el plato.
  - **Manual**: Botón **"Siguiente ➜"** o atajos `N` / `Gamepad.buttonWest`.
- **¿Puede quedar atascado si hace las cosas en otro orden?**:
  - **Si ya sirvió antes (en Paso 0 o 1)**: `servedCustomerBeforeStep` (`TutorialManager.cs:106, 188`) salta automáticamente a `ExplainMarketAndFarming` en `ResolveEffectiveStep` (`TutorialManager.cs:238-241`). Al igual que `cookedDishBeforeStep`, `servedCustomerBeforeStep` es solo en memoria y se pierde al recargar partida.
  - **Si el cliente se fue enojado**: `CustomerController` dispara `GameEvents.TriggerCustomerServed(this, false)` (`CustomerController.cs:1816`). `TutorialManager` lo ignora (`satisfied == false`) y permanece en el Paso 2. Si el restaurante está abierto, `CustomerManager.SpawnLoop()` (`CustomerManager.cs:425-470`) generará un nuevo comensal tras `waitTime` (8–18s ajustado por reputación/frenesí/reloj).
  - **Si cerró el local**:
    - Si el local ya estaba cerrado al entrar al Paso 2, el texto antepone *"Si está cerrado, toca/haz clic en CERRADO para abrir."* (`TutorialManager.cs:286-290`) y `TutorialTargetIndicator.RefreshServiceTarget` (`TutorialTargetIndicator.cs:135-140`) apunta al botón `openCloseButton` del HUD.
    - **Riesgo**: Si el local estaba **abierto** al iniciar el Paso 2 y el jugador lo **cierra después**, `TutorialManager` no está suscrito a `RestaurantOperatingManager.OnOperatingStateChanged` / `OnOperatingPhaseChanged`, por lo que el texto del banner **no se actualiza** para indicar que debe reabrir el local. Además, mientras el estado sea `RestaurantOperatingState.Closing` (p. ej. queda un comensal saliendo), ni el mensaje ni `RefreshServiceTarget` detectan el cierre porque ambos solo comprueban `State == RestaurantOperatingState.Closed` (`TutorialManager.cs:287`, `TutorialTargetIndicator.cs:136`), mientras `CustomerManager.SpawnLoop()` exige `IsOpen` (`false` en `Closing`).
  - **Si se quemó el plato o se acabó el ingrediente**: Como el Paso 1 avanza al **iniciar** la cocción (`OnCookingStarted`), el jugador llega al Paso 2 con el plato aún cocinándose. Si el plato se quema (`StationState.Burnt`) o el siguiente cliente pide otra receta y no quedan ingredientes ni monedas, no hay reintento automático ni ingredientes de respaldo; el jugador depende de **"Siguiente ➜"** o **"Saltar"**.
- **¿El texto explica bien qué tocar en móvil y en PC?**:
  - **Móvil**: *"(Si está cerrado, toca CERRADO para abrir. )Toca la mesa (o usa el joystick y el botón de acción) para tomar el pedido. Cuando el plato esté listo, retíralo de la estación y sírvelo en la mesa; al cobrar avanzarás."* (`TutorialManager.cs:288-295`).
  - **PC**: *"(Si está cerrado, haz clic en CERRADO para abrir. )Haz clic en la mesa (o acércate con WASD y pulsa E) para tomar el pedido. Cuando el plato esté listo, retíralo de la estación y sírvelo en la mesa; al cobrar avanzarás."* (`TutorialManager.cs:288-295`).
  - **Evaluación**: Explica bien la apertura y la toma de pedido en ambas plataformas. Para retirar el plato de la estación no detalla el gesto (tocar/clic/E), y `TutorialTargetIndicator.RefreshServiceTarget` (`TutorialTargetIndicator.cs:148-167`) solo muestra `¡SERVIR!` cuando `KitchenActor.TryFindReadyOrder` encuentra el plato ya en `DeliveryCounter` (`KitchenActor.cs:279-297`), pero mientras el plato está listo en la `CookingStation` muestra `"ESPERA SU PLATO"` apuntando a la **mesa** en lugar de señalar la estación para retirarlo.
- **Formas de recuperarse**:
  - **"Siguiente ➜"** / **"Saltar"** siempre disponibles.
  - Llegada automática de nuevos clientes si el local está abierto (`CustomerManager.SpawnLoop`).

---

### Paso 3: `ExplainMarketAndFarming` (Paso 4 de 5 en UI: *"Ingredientes"*)

- **Qué acción lo completa**:
  - **Únicamente manual**: Botón **"Siguiente ➜"** (`TutorialUI.cs:500-516`) o atajos `N` / `Enter` (`Submit`) / `Gamepad.buttonWest` / `Gamepad.buttonSouth` (`TutorialUI.cs:96-114, 118-126`). No hay ningún evento de juego que lo complete automáticamente.
- **¿Puede quedar atascado si hace las cosas en otro orden?**:
  - No puede quedar atascado por orden de acciones de gameplay porque es puramente informativo.
  - **Riesgo menor de flujo**: Si el jugador tiene abierto el teléfono (`PhoneUIController.BlocksWorldInput`), `SyncPhoneRaycastBlock()` desactiva el raycaster del tutorial para permitir usar el teléfono y re-habilita al cerrarlo.
- **¿El texto explica bien qué tocar en móvil y en PC?**:
  - Texto con ciudad bloqueada: *"¡Primer servicio cobrado! Usa la tienda del teléfono para reponer ingredientes."* (`TutorialManager.cs:297-298`).
  - Texto con ciudad permitida: *"¡Primer servicio cobrado! Repón ingredientes en los puestos de la villa o en la tienda del teléfono."* (`TutorialManager.cs:299`).
  - **Evaluación**: **Deficiencia de UX**: No indica cómo abrir el teléfono (tocar la pestaña del teléfono en la esquina inferior derecha en móvil / tecla correspondiente en PC) ni indica al jugador que debe pulsar **"Siguiente"** (o `Enter` / `N`) para avanzar. Además, `TutorialTargetIndicator.UpdateTargetForStep` (`TutorialTargetIndicator.cs:564-568`) ejecuta `Hide()`, por lo que no hay flecha señalando el teléfono ni el botón "Siguiente".
- **Formas de recuperarse**:
  - **"Siguiente ➜"** y **"Saltar"** siempre activos.

---

### Paso 4: `ExplainQuestsAndFinish` (Paso 5 de 5 en UI: *"Misiones"*)

- **Qué acción lo completa**:
  - **Únicamente manual**: Botón **"Finalizar"** (`nextButton`, etiqueta cambiada en `TutorialUI.cs:840`) o atajos `N` / `Enter` (`Submit`) / `Gamepad.buttonWest` / `Gamepad.buttonSouth` (`TutorialUI.cs:96-114, 118-126`), lo cual llama `NextStepFromButton()` -> `AdvanceStep(Completed)` -> `CompleteTutorial()` (`TutorialManager.cs:256-264, 314-329`).
- **¿Puede quedar atascado si hace las cosas en otro orden?**:
  - No puede quedar atascado por orden de acciones de gameplay porque es puramente informativo.
- **¿El texto explica bien qué tocar en móvil y en PC?**:
  - Texto: *"Al terminar el tutorial, busca «Abrir las puertas» en Misiones del teléfono. Atiende a tres clientes y cobra tu recompensa."* (`TutorialManager.cs:301`).
  - **Evaluación**: Igual que el Paso 3, es idéntico en móvil y PC, no indica qué tocar para abrir Misiones del teléfono y no menciona pulsar **"Finalizar"** para cerrar el tutorial (aunque el botón verde cambia su texto a `"Finalizar"` / `"Finalizar\nEnter / A"`). `TutorialTargetIndicator` está oculto (`TutorialTargetIndicator.cs:565-568`).
- **Formas de recuperarse**:
  - **"Finalizar"** (`nextButton`) y **"Saltar"** (`skipButton`) ambos completan el tutorial y otorgan la recompensa.

---

## 2. Riesgos Concretos Detectados

| # | Archivo:Línea | Descripción del Riesgo | Probabilidad |
|---|---|---|---|
| 1 | `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs:148-167` y `KitchenActor.cs:279-297` | En Paso 2 (`ServeCustomer`), mientras el plato está listo en la `CookingStation` y aún no se ha llevado al `DeliveryCounter`, `TryFindReadyOrder` devuelve `false` y `RefreshServiceTarget` apunta a la mesa con `"ESPERA SU PLATO"` en lugar de señalar la estación de cocina donde debe retirarse el plato. El jugador puede quedar esperando frente a la mesa sin saber que debe recoger el plato de la cocina. | **Alta** |
| 2 | `Assets/_Projet/Scripts/Managers/TutorialManager.cs:287-291` y `TutorialTargetIndicator.cs:136` | `TutorialManager` no escucha `RestaurantOperatingManager.OnOperatingStateChanged`. Si el jugador cierra el restaurante *después* de entrar al Paso 2 (`ServeCustomer`), el texto de Don Mateo no se actualiza para pedir que lo reabra; además, durante `RestaurantOperatingState.Closing`, ni el texto ni `RefreshServiceTarget` muestran aviso de apertura porque solo evalúan `State == Closed`. | **Media** |
| 3 | `Assets/_Projet/Scripts/Managers/TutorialManager.cs:105-106, 226-243` | `cookedDishBeforeStep` y `servedCustomerBeforeStep` son campos en memoria que no se guardan en `SaveData`. Si el jugador cocina o sirve durante el Paso 0 y guarda/recarga antes de completarlo (con el plato ya retirado de la estación o servido), al avanzar posteriormente perderá el progreso adelantado y deberá repetir la cocción/servicio (aunque puede usar `Siguiente`). | **Baja** |
| 4 | `Assets/_Projet/Scripts/Managers/TutorialManager.cs:125-132` y `CookingStation.cs:335` | El Paso 1 (`CookFirstDish`) avanza a `ServeCustomer` al **iniciar** la cocción (`OnCookingStarted`), no al completarla ni al recoger el plato. Si el plato se quema antes de retirarlo o el jugador se queda sin ingredientes/monedas tras un fallo, no existen ingredientes de respaldo ni reintento guiado; la única salida sin dinero es `Siguiente` o `Saltar`. | **Baja–Media** |
| 5 | `Assets/_Projet/Scripts/Managers/TutorialManager.cs:296-302` y `TutorialTargetIndicator.cs:564-568` | Los Pasos 3 (`ExplainMarketAndFarming`) y 4 (`ExplainQuestsAndFinish`) no indican al jugador cómo abrir el teléfono ni que debe pulsar **Siguiente / Finalizar** para avanzar, y ocultan la flecha guía (`Hide()`). En móvil o PC un jugador puede intentar buscar la tienda/misiones antes de cerrar el paso sin saber cómo continuar. | **Media** |
| 6 | `Assets/_Projet/Scripts/UI/TutorialUI.cs:842` | En PC, el botón `Siguiente` muestra `"Siguiente\nN / X"` para los pasos 0–2. `X` hace referencia a `buttonWest` del gamepad, lo que puede inducir a error en usuarios de teclado que pulsen la tecla `X` esperando avanzar. | **Baja** |
