# AUDIT_TUTORIAL_PASOS — Informe de Auditoría de los Pasos del Tutorial

**Proyecto:** Villa del Chef  
**Ámbito:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs` (560 líneas) y `Assets/_Projet/Scripts/UI/TutorialUI.cs` (908 líneas)  
**Tipo de auditoría:** Solo lectura (read-only). No se modifica código, `SaveData`, fórmulas, `QuestSO`, arte ni escenas.  
**Destino del informe:** `Reports/L4_12/AGY/AUDIT_TUTORIAL_PASOS.md`  
**Capital inicial del jugador:** 250 000 CLP (`SaveData.coins` default 250000)

---

## 1. Resumen Ejecutivo

El tutorial de Villa del Chef es una secuencia lineal de 6 estados (`TutorialStep`) gestionada por `TutorialManager` y presentada por `TutorialUI`. Cada paso avanza únicamente cuando el jugador cumple una acción de juego verificable (cosechar, cocinar, servir con pago satisfactorio) o avanza por pantallas informativas. El tutorial bloquea la salida a la ciudad de Vicuña hasta su finalización y persiste su estado tanto en el savegame como en `PlayerPrefs`.

La auditoría verifica que:

1. Cada paso es **alcanzable con el capital inicial de 250 000 CLP** y la cocina de inicio (Cocina a Gas).
2. El avance de `ServeCustomer` (paso 2) requiere un **servicio realmente pagado y satisfecho** (`TriggerCustomerServed(customer, true)` solo se dispara tras `RecordServiceIncome`, no al abandonar).
3. La UI no intercepta clics del mundo: fondo, pergamino, retratos y textos tienen `raycastTarget = false`.
4. El botón **Saltar** exige doble confirmación con plazo de 3 segundos.
5. **No existe** botón de cierre `✕`, cierre por `ESC` ni cierre por toque exterior en `TutorialUI` (ver sección 8, hallazgos falsos positivos).
6. La salida a ciudad queda bloqueada mientras el tutorial esté activo o el paso sea distinto de `Completed`.

---

## 2. Alcance y Método

- Se leyó `TutorialManager.cs` completo (560 líneas).
- Se leyó `TutorialUI.cs` completo (908 líneas), incluidas las secciones medias que no habían sido verificadas previamente (líneas ~100–880).
- Se corroboró `CustomerController.cs` (línea 2219: `GameEvents.TriggerCustomerServed(this, true)` solo tras cobro; línea 1898: `false` al abandonar).
- Se corroboró `RestaurantExitDoorTrigger.IsExitAllowedByTutorial()` y `CityAccessConfig.IsCityAccessAllowed()`.
- Toda afirmación está referenciada a líneas de código reales. No se realizaron cambios de código.

---

## 3. Arquitectura del Tutorial

### 3.1 Máquina de estados (`TutorialStep`)

| Valor | Nombre | Descripción |
|-------|--------|-------------|
| 0 | `HarvestFirstCrop` | Cosechar el primer ingrediente (o comprar por teléfono si el huerto está bloqueado) |
| 1 | `CookFirstDish` | Cocinar el primer plato en la Cocina a Gas |
| 2 | `ServeCustomer` | Servir a un cliente y cobrar satisfactoriamente |
| 3 | `ExplainMarketAndFarming` | Explicar reposición de ingredientes (puestos de la villa / tienda del teléfono) |
| 4 | `ExplainQuestsAndFinish` | Explicar misiones y finalizar |
| 5 | `Completed` | Tutorial completado |

### 3.2 Flujo de control

`TutorialManager` es un `MonoBehaviour` singleton. En `Start()` lee `save.tutorialStep` (clampado a [0,5]) y `save.tutorialCompleted`; si la partida está completa, `isTutorialActive = false`. `PlayerPrefs` (`VillaDelChef_TutorialCompleted`) se mantiene sincronizado con el save para dispositivos que no tienen save cargado.

Los eventos de juego que avanzan el tutorial se registran en `RegisterEvents()` y se manejan en:

- `HandleCropHarvested(crop, amount)` → avanza `HarvestFirstCrop → CookFirstDish`.
- `HandleCookingStarted(station, recipe)` → avanza `CookFirstDish → ServeCustomer` si el plato es un plato preparado (`recipe.outputIngredient == null`); si ocurre antes del paso 1, se guarda `cookedDishBeforeStep = true`.
- `HandleCustomerServed(customer, satisfied)` → avanza `ServeCustomer → ExplainMarketAndFarming` solo si `isTutorialActive && satisfied`. Si ocurre antes del paso 2, se guarda `servedCustomerBeforeStep = true`.
- `HandlePhoneShopDelivered(order)` → gestiona la compra por teléfono para el paso 0 cuando el huerto está bloqueado.

`ResolveEffectiveStep()` reconfigura el paso actual usando las banderas `cookedDishBeforeStep`, `servedCustomerBeforeStep` y `step0BaselineCaptured` para proteger casos de acciones realizadas fuera de orden o antes de que el paso correspondiente estuviera activo.

---

## 4. Detalle por Paso

### Paso 0 — `HarvestFirstCrop`

**Mensaje canónico** (`GetHarvestStepMessage`):
- Si `QuestManager.IsCropsExpansionUnlocked()` es true: `"¡Bienvenido a Villa del Chef! Comencemos cosechando tu primer ingrediente fresco en la parcela de cultivo."`
- Si false: `"Abre el teléfono en la pestaña de la esquina inferior derecha y compra en la app Tienda. Directo llega al instante; Paquete tarda 2 minutos y retíralo en la app Paquetes."`

**Condición de avance:** `HandleCropHarvested` avanza a `CookFirstDish`. Si el huerto está bloqueado y el jugador compra por teléfono, `ShouldAdvanceAfterPhonePurchase` permite avanzar a `CookFirstDish` al recibir la entrega con stock por encima del marcador inicial (`CaptureStep0Baseline` marca órdenes y stock previos para no contar órdenes antiguas ni el pack inicial).

**Verificabilidad con 250 000 CLP:** Sí. La parcela de cultivo existe en la escena de inicio; si el huerto estuviera bloqueado, la tienda del teléfono acepta compras con el capital inicial.

---

### Paso 1 — `CookFirstDish`

**Mensaje canónico:** Si hay un plato quemado en la estación, se muestra el mensaje de quemado (varía móvil/PC y acceso a ciudad). De lo contrario:
- Móvil: `"¡Excelente! Ahora toca la Cocina a Gas (o usa el joystick y el botón de acción) para preparar tu primer platillo."`
- PC: `"¡Excelente! Ahora haz clic en la Cocina a Gas (o acércate con WASD y pulsa E) para preparar tu primer platillo."`

**Condición de avance:** `HandleCookingStarted` avanza a `ServeCustomer` cuando se inicia la cocción de un plato preparado en una estación activa.

**Verificabilidad con 250 000 CLP:** Sí. La Cocina a Gas es la estación de inicio; los ingredientes base son cosechables o comprables con el capital inicial.

---

### Paso 2 — `ServeCustomer`

**Mensaje canónico:** Si el restaurante está cerrado, añade indicación de abrirlo. Si hay plato quemado, mensaje de quemado. De lo contrario:
- Móvil: `"Usa el joystick, toca la estación para retirar el plato, llévalo a la mesa y cobra al cliente contento."`
- PC: `"Usa WASD, haz clic en la estación o pulsa E para retirar el plato, llévalo a la mesa y cobra al cliente contento."`

**Condición de avance:** `ShouldAdvanceAfterPaidService(step, active, satisfied)` retorna true solo si `active && step == ServeCustomer && satisfied`. `TriggerCustomerServed(customer, true)` en `CustomerController` línea 2219 solo se ejecuta tras `RecordServiceIncome` (cobro efectivo), `ShowGold`, `ShowReputation` y `RecordSuccessfulServing`. El abandono dispara `TriggerCustomerServed(customer, false)` (línea 1898), que no avanza.

**Verificabilidad con 250 000 CLP:** Sí. Con ingredientes ya disponibles y mesas de comedor en la escena, se puede cocinar y servir a un cliente que pague.

---

### Paso 3 — `ExplainMarketAndFarming`

**Mensaje canónico:** `"¡Primer servicio cobrado! ..."` seguido de instrucción para reponer ingredientes en puestos de la villa o tienda del teléfono, y abrir el teléfono (pestaña esquina inferior derecha, o tecla P en PC). Si el acceso a ciudad no está permitido, se omite la mención a puestos de la villa.

**Condición de avance:** Pantalla informativa; el jugador avanza con el botón **Siguiente** (`NextStepFromButton`).

**Verificabilidad con 250 000 CLP:** Sí, es puramente informativa.

---

### Paso 4 — `ExplainQuestsAndFinish`

**Mensaje canónico:** `"Al terminar el tutorial, busca «Abrir las puertas» en Misiones del teléfono. Atiende a tres clientes y cobra tu recompensa."`

**Condición de avance:** El botón pasa a decir **Finalizar**; al pulsarlo se ejecuta `CompleteTutorial()`.

---

### Paso 5 — `Completed`

`CompleteTutorial()`:
1. Establece `isTutorialActive = false`, `currentStep = Completed`.
2. Otorga recompensa: 15 000 monedas (`CoinSource.Recompensa`, no alimenta misiones EarnCoins) + 25 XP.
3. Reproduce sonido de nivel (`AudioManager.PlayLevelUp`).
4. Recarga misiones (`QuestManager.ReloadQuests`).
5. Guarda progreso (`SaveProgress`) e invoca `OnTutorialFinished`.

---

## 5. Persistencia y Reanudación

`SaveProgress()` escribe en `SaveManager.Instance.CurrentSave`:
- `tutorialStep = (int)currentStep`
- `tutorialCompleted = (currentStep == TutorialStep.Completed)`

Y llama a `SaveManager.Instance.SaveGame()` (serialización JSON en `villadelchef_save.json`). Además, si el paso es `Completed` y no es primera sesión en memoria, establece `PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1)` + `PlayerPrefs.Save()`.

En `Start()` (reanudación):
- Si hay save: `currentStep = save.tutorialCompleted ? Completed : clamp(save.tutorialStep, 0, 5)`; `isTutorialActive = currentStep != Completed`.
- Si no hay save pero `PlayerPrefs` indica completado: `isTutorialActive = false`.

`RefreshTutorialPresentation()` en `TutorialUI` es idempotente: oculta el panel si el save o `PlayerPrefs` indican completado, de lo contrario lo muestra y sincroniza con el manager.

---

## 6. Bloqueo de Salida a la Ciudad

`RestaurantExitDoorTrigger.IsExitAllowedByTutorial()` impide salir por `Entrance_DoubleDoors` a Vicuña mientras `TutorialManager` esté activo o el paso sea distinto de `Completed`, mostrando el aviso:

> `"Termina el tutorial para salir a Vicuña"`

Tras completar el tutorial, el acceso a ciudad depende de `CityAccessConfig` (por defecto `Bloqueada`). Esto garantiza que el jugador no salga al mapa urbano sin haber completado el tutorial.

---

## 7. Interfaz de Usuario (`TutorialUI`)

### 7.1 Jerarquía visual y raycastTarget

Todos los elementos decorativos y de lectura tienen `raycastTarget = false`, garantizando que los clics/tactiles atraviesen el panel y lleguen a los botones del mundo o a los propios botones de acción del tutorial:

| Elemento | Línea | `raycastTarget` |
|----------|-------|-----------------|
| `panelBackground` (marco madera 9-slice) | 315 | `false` |
| `innerParchment` (pergamino interior) | 343 | `false` |
| `avatarImage` (retrato Chef Mentor) | 375 | `false` |
| `avatarFrame` (marco del retrato) | 377 | `false` |
| `speakerNameText` | 394 | `false` |
| `stepBadgeText` | 412 | `false` |
| `instructionText` | 429 | `false` |
| Botones `NextBtn` / `SkipBtn` | configurados con `SetupButton` | nativo (interactivos) |

El orden de dibujo del tutorial es `sortingOrder = 300`: por encima del HUD (100) y del tablero de comandas (200), por debajo del teléfono (850) y la pausa (5000).

### 7.2 Botón Siguiente (`NextBtn`)

Siempre visible en pasos activos (nunca `Completed`). Texto:
- `Siguiente` para pasos 0–2.
- `Finalizar` para el paso 4.
- En PC añade `"\nN / X"`; en pasos ≥ `ExplainMarketAndFarming` añade `"\nEnter / A"`.
- En móvil solo la acción (`Siguiente` / `Finalizar`).

Al pulsarlo en el paso `ServeCustomer`, `NextStepFromButton()` solo vuelve a disparar el mensaje del paso (recuerda que solo el cobro satisfactorio acredita el servicio); en otros pasos avanza `AdvanceStep(currentStep + 1)` o `CompleteTutorial()`.

### 7.3 Botón Saltar (`SkipBtn`) — doble confirmación

- Primera pulsación: arma la confirmación (`ArmSkipConfirmation()`), cambia el label a `"¿Seguro? ✕"`.
- Segunda pulsación dentro de 3 segundos (`SkipConfirmationSeconds = 3f`): ejecuta `SkipTutorial()` → `CompleteTutorial()` y oculta el panel.
- Si pasa el plazo sin segunda pulsación, se rearma automáticamente (`ResetSkipConfirmation`).
- Si `TutorialManager.Instance` es nulo al confirmar, establece `PlayerPrefs` directamente y oculta el panel.

### 7.4 Atajos de teclado y gamepad

`Update()` lee `N`, `Backspace` y `Submit` (Enter/A), además de botones de gamepad (`buttonWest`/`JoystickButton2` para siguiente; `leftShoulder`/`JoystickButton4` para saltar; `buttonSouth` para submit). `ShortcutsAllowed()` exige que el panel esté activo, interactivo, con alpha > 0, tutorial activo, `timeScale > 0`, sin foco de texto, sin teléfono bloqueando entrada y sin modal de ayuda introductoria visible.

`CanUseSubmit()` restringe Enter/A a pasos ≥ `ExplainMarketAndFarming` y `< Completed`, para que en los pasos jugables Enter/A siga interactuando con el mundo (cocinar, servir, etc.).

### 7.5 Teléfono abierto

`SyncPhoneRaycastBlock()` desactiva `tutorialRaycaster` y `canvasGroup.blocksRaycasts`/`interactable` mientras `PhoneUIController.BlocksWorldInput` es true, restaurándolos al cerrar el teléfono.

### 7.6 Indicador de objetivo

`TutorialTargetIndicator` muestra una flecha guía en el mundo reposicionada cada frame para no solaparse con el objetivo actual (`RelocateIfOverlappingTarget`).

### 7.7 Cierre del panel

El panel se oculta mediante `HideTutorialPanel()` (alpha 0, interactable/bloqueo de raycasts desactivados, `panelRoot.SetActive(false)`, flecha oculta) cuando:
- El save o `PlayerPrefs` indican tutorial completado (`RefreshTutorialPresentation`).
- `CompleteTutorial()` invoca `HandleTutorialFinished`.
- El jugador confirma el salto.

**No hay botón de cierre `✕`, ni cierre por tecla ESC, ni cierre por toque exterior** en `TutorialUI` (ver sección 8).

---

## 8. Hallazgos Falsos Positivos (elementos que NO existen)

Se buscó explícitamente en `TutorialUI.cs` y no se encontró:

1. **Botón de cierre `✕`**: no existe `CloseBtn`, `closeButton` ni equivalente. El único cierre programático es `HideTutorialPanel()` llamado desde `HandleTutorialFinished`, el listener del salto confirmado y `RefreshTutorialPresentation` cuando ya está completado.
2. **Cierre por ESC**: no hay referencia a `KeyCode.Escape` en el archivo.
3. **Cierre por toque exterior / clic fuera del panel**: no hay `PointerClick`, `PointerUp`, `OnPointer`, ni detección de toque fuera del área del panel.

Esto significa que el jugador no puede descartar el tutorial mediante un clic fuera ni con una tecla de cierre dedicada; solo puede avanzar con **Siguiente** o confirmar el **Saltar** (doble pulsación, 3 s). Esto es intencional y no constituye un defecto, pero debe documentarse para evitar reportes de "falta de botón X".

---

## 9. Casos Edge y Protecciones

| Caso | Protección implementada |
|------|-------------------------|
| Acción realizada antes de que su paso esté activo (ej. cocinar antes del paso 1) | `cookedDishBeforeStep`, `servedCustomerBeforeStep` leídos por `ResolveEffectiveStep` |
| Orden antiguo de teléfono entregado antes del tutorial | `CaptureStep0Baseline` marca órdenes y stock previos; `IsBaselineDeliveredOrder` los excluye |
| Inventario no disponible al capturar baseline paso 0 | `pendingStep0InventoryCheck = true` para reintentar luego |
| `TutorialManager` se crea después de `TutorialUI.Start` | `Update` reintenta `RefreshTutorialPresentation` cuando el manager exista |
| Evento de paso emitido antes de que exista el panel | `RefreshTutorialPresentation` llama `HandleStepChanged` si el texto está vacío |
| Teléfono abierto mientras tutorial visible | `SyncPhoneRaycastBlock` desactiva raycasts del tutorial |
| Segundo clic en Saltar después del plazo | Se rearma la confirmación; no se salta accidentalmente |
| Guardado sin sesión en memoria vs. primera sesión | `PlayerPrefs` solo se sincroniza cuando `!SaveManager.InMemoryFirstSession` |

---

## 10. Verificación de Alcanzabilidad con 250 000 CLP

Todos los pasos son alcanzables con el capital inicial y la cocina de inicio:

1. **Cosechar**: parcela de cultivo disponible en escena (o compra por teléfono si huerto bloqueado).
2. **Cocinar**: Cocina a Gas es la estación de inicio; ingredientes base cosechables o comprables.
3. **Servir con pago**: mesas de comedor existentes; `TriggerCustomerServed(customer, true)` solo tras cobro.
4. **Mercado/agricultura**: pantalla informativa, sin costo.
5. **Misiones/finalizar**: pantalla informativa; `CompleteTutorial` otorga 15 000 CLP de recompensa.

No se requieren compras adicionales para completar el tutorial.

---

## 11. Conclusión y Recomendaciones (solo lectura)

El diseño del tutorial cumple sus requisitos funcionales: avance condicionado a acciones reales de juego, persistencia robusta, bloqueo de salida a ciudad hasta la finalización, y UI que no interfiere con la interacción del mundo (`raycastTarget = false` en fondos y textos).

Dado el carácter **read-only** de esta auditoría, no se propone modificación de código. Si se desea mejorar la experiencia, los candidatos naturales (fuera del alcance de este informe) serían: añadir botón de cierre `✕`, cierre por `ESC`, o cierre por toque exterior, y documentar explícitamente que el único modo de salir del tutorial es completarlo o confirmar el salto con doble pulsación.

---

**Evidencia de código consultada:**
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs` (líneas 1–560)
- `Assets/_Projet/Scripts/UI/TutorialUI.cs` (líneas 1–908)
- `Assets/_Projet/Scripts/Customers/CustomerController.cs` (líneas 1898, 2219)
- `Assets/_Projet/Scripts/Managers/RestaurantExitDoorTrigger.cs` (`IsExitAllowedByTutorial`)
- `Assets/_Projet/Scripts/Save/SaveData.cs` (`coins` default 250000)
