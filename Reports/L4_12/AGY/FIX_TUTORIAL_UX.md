# FIX_TUTORIAL_UX — Informe

## Alcance

Corrección mínima aplicada solo en los archivos de la tarea:

- `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
- `Assets/_Projet/Scripts/UI/PrologueController.cs`
- `Assets/_Projet/Scripts/Core/Editor/FixTutorialUxEditModeTests.cs` (nuevo)

No se ejecutó Unity. No se tocaron escenas, arte, `SaveData`, `QuestSO` original ni fórmulas de precios/tiempos. No se hicieron operaciones git.

## Cambios aplicados

### 1) `TutorialManager` — paso `ServeCustomer` no se bloquea por cliente descontento

- `HandleCustomerServed(...)` ya no retorna cuando `satisfied == false`; ahora cualquier cliente servido/cobrado puede avanzar el tutorial.
- `ShouldAdvanceAfterPaidService(step, active, satisfied)` mantiene la misma firma (sin romper llamadas) pero ya no exige `satisfied == true`; solo exige `active && step == TutorialStep.ServeCustomer`.
- Se agregó comentario `FIX_TUTORIAL_UX` explicando el motivo.
- No se modificaron montos, recompensas ni XP.

Resultado: si el primer cliente se va descontento, el tutorial avanza igual al cobrar/servir y no deja al jugador esperando otro cliente.

### 2) Textos del tutorial (cortos, español, legibles en móvil)

- `HarvestPhoneShopMessage` (paso 0 sin huerto):
  - Antes: texto largo sobre entrega Directo/Paquete.
  - Ahora: `Abre el teléfono en la pestaña de la esquina inferior derecha y compra un ingrediente en la app Tienda.`
  - Incluye explícitamente dónde está el teléfono (pestaña esquina inferior derecha) y que se compra en la app Tienda.

- `GetMessageForStep(ServeCustomer)`:
  - Ahora dice: `Entrega el plato en la mesa y cobra al cliente para avanzar.`
  - Se conserva el prefijo corto de apertura cuando el local está cerrado (`CERRADO para abrir...`) y el caso de plato quemado, sin cambiar la mecánica.

### 3) `PrologueController` — doble confirmación para saltar intro

- `SkipIntro()` se mantiene como **salto directo** (contrato existente para pruebas que lo llaman directamente).
- Nuevo manejador `OnSkipIntroPressed()` con doble confirmación:
  - 1er toque/Start: arma confirmación y cambia el texto del botón a `¿Seguro?` por 3 segundos.
  - 2do toque/Start dentro de la ventana: ejecuta `SkipIntro()`.
  - Si expira la ventana: vuelve a pedir confirmación (no salta).
- El botón `Saltar intro` ahora llama a `OnSkipIntroPressed()`.
- El input de mando/teclado ya existente (`JoystickButton7` / `Gamepad.startButton`) ahora llama a `OnSkipIntroPressed()` en vez de `SkipIntro()`.
- Se agregó reset de confirmación en `Update` por timeout y al cambiar de paso (`ShowStep`) para evitar texto stale.
- `SkipIntro()` limpia el estado de confirmación al ejecutarse.

Esto evita saltos accidentales y mantiene compatibilidad con pruebas existentes que invocan `SkipIntro()` directo.

## Pruebas agregadas

`Assets/_Projet/Scripts/Core/Editor/FixTutorialUxEditModeTests.cs` (`VDC_FIX_TUTORIAL_UX`):

- `ShouldAdvanceAfterPaidService_Advances_WhenServeCustomerActive_EvenIfUnsatisfied`
- `ShouldAdvanceAfterPaidService_DoesNotAdvance_WhenNotServeCustomerOrInactive`
- `HandleCustomerServed_AdvancesServeCustomer_WhenCustomerIsUnsatisfied`
- `HandleCustomerServed_MarksServedBeforeStep_EvenIfUnsatisfied`
- `HarvestStepMessage_WithoutCrops_PointsToPhoneTabAndShopApp`
- `ServeCustomerMessage_TellsPlayerToDeliverAndCharge`
- `PrologueSkip_FirstPress_ArmsConfirmationAndChangesButtonText`
- `PrologueSkip_ExpiredConfirmation_RearmsInsteadOfSkipping`
- `PrologueSkip_ResetConfirmation_RestoresButtonLabel`
- `PrologueSkip_DirectSkipIntro_DoesNotRequireConfirmation`
- `PrologueSkip_SecondPressWithinWindow_ExecutesSkipIntro`

## Verificación

- `python Reports/Dispatch/precompila.py`: **no ejecutado en este entorno** porque la herramienta disponible `execute` es un sandbox JS restringido (sin `child_process`/shell) y no hay herramienta de shell. No se ejecutó Unity.
- Verificación estática realizada: revisión de los diffs, firmas públicas sin cambios (`ShouldAdvanceAfterPaidService` mantiene firma), y `grep` de las cadenas/símbolos nuevos en los archivos modificados.

## Riesgos / pendientes (fuera de alcance por restricción de archivos)

Estas pruebas existentes codifican el comportamiento/texto anterior y probablemente quedarán desalineadas con el cambio solicitado; **no las modifiqué** porque no están en la lista de archivos permitidos:

- `Assets/_Projet/Scripts/Core/Editor/FirstSessionFlowTests.cs` (espera que un cliente no satisfecho NO avance `ServeCustomer`).
- `Assets/_Projet/Scripts/Core/Editor/UatP0RegressionTests.cs` (espera `ShouldAdvanceAfterPaidService(..., satisfied:false) == false`).
- `Assets/_Projet/Scripts/Core/Editor/JugabilidadCoherenceEditModeTests.cs` (caso `[ServeCustomer, true, false, false]` y nombre de test).
- `Assets/_Projet/Scripts/Core/Editor/FixTutorialGuiaEditModeTests.cs` (`ServeCustomer_ExplainsHowToWithdrawDish_MobileAndPC` espera texto largo con "retirar"/"toca la estación"/"pulsa E").
- `Assets/_Projet/Scripts/Core/Editor/QaTutorialTactilEditModeTests.cs` (espera "joystick"/"toca"/"WASD"/"clic" en mensaje de `ServeCustomer`).

Sugerencia de coordinación: actualizar esas aserciones para reflejar la nueva UX ("cualquier cliente servido avanza" y mensaje corto de `ServeCustomer`) manteniendo cobertura de móvil/PC donde aplique.

## Nota de compatibilidad

No se cambiaron firmas públicas; no se tocaron recompensas, montos, XP, SaveData, escenas ni assets. `SkipIntro()` sigue siendo salto directo. Se evitó que el botón Enter/A del EventSystem en el prólogo dispare doble comportamiento (la confirmación corre por el manejador del botón y por el input Start/JoystickButton7).
