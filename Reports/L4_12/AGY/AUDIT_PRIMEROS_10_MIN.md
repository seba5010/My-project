# AUDITORÍA — Primeros 10 minutos de jugador nuevo

**Alcance:** `03_Prologue` → fin del tutorial en `02_Restaurant`. Auditoría de solo lectura (no se editó ningún script, escena, arte, SaveData ni fórmula; no se ejecutó Unity).
**Artefacto:** `Reports/L4_12/AGY/AUDIT_PRIMEROS_10_MIN.md`
**Formato de filas:** Riesgo | Archivo:línea | Gravedad | Corrección sugerida
**Estado:** borrador para revisión; se marcan explícitamente los falsos positivos sin modificar nada.

---

## 1. Resumen ejecutivo

Se revisaron los sistemas que rigen los primeros 10 minutos: `PrologueController` (selección de personaje/outfit, salto de intro, entrada al restaurante), `TutorialManager` (los 6 pasos del tutorial: cosecha → cocina → servicio → mercado → misiones → fin), `CustomerManager` (spawn de clientes, umbral del ayudante), `TutorialUI` (panel, siguiente, salto con confirmación) y `HelperIntroDialogUI` (modal del ayudante).

**Hallazgo principal:** existen varios puntos de hard block del tutorial (paso 0 si ni la cosecha ni la entrega del teléfono ocurren; paso 1 si la receta tutorial no califica como "plato"; paso 2 si no hay clientes o no se puede cobrar), además de una inconsistencia entre el salto del prólogo (sin confirmación) y el salto del tutorial (con confirmación de 3 s).

---

## 2. Tabla de hallazgos

| Riesgo | Archivo:línea | Gravedad | Corrección sugerida |
|--------|---------------|----------|---------------------|
| **Paso 0 (HarvestFirstCrop) hard block:** si ni la cosecha de la primera parcela (`OnCropHarvested`) ni la entrega de la compra del teléfono (`OnPhoneShopDelivered`, solo cuando `!cropsExpansionUnlocked`) ocurren, el paso 0 nunca avanza y el tutorial queda parado para siempre. | `Assets/_Projet/Scripts/Managers/TutorialManager.cs:190-260` (`HandleCropHarvested`, `HandlePhoneShopDelivered`, `ShouldAdvanceAfterPhonePurchase`) | Bloqueadora / Alta | Añadir fallback de avance tras timeout o tras abrir el teléfono, y log de diagnóstico que indique qué condición falta. |
| **Paso 1 (CookFirstDish) hard block:** `HandleCookingStarted` avanza solo si `ProducesDish(recipe)` == `recipe.outputIngredient == null`. Si la receta del tutorial no califica como "plato" (o `station.DisplayRecipe` no lo califica en `HasActiveOrReadyDishOnStation`), el paso nunca avanza ni siquiera por plato listo en estación. | `TutorialManager.cs:260-343` (`HandleCookingStarted`); `:300` (`ProducesDish`); `:404-421` (`HasActiveOrReadyDishOnStation`) | Alta | Validar en diseño que la receta del tutorial tenga `outputIngredient == null`; ampliar `ProducesDish` o añadir avance también por `OnDishDelivered` / plato listo. |
| **Paso 2 (ServeCustomer) atascado:** `HandleCustomerServed` avanza a `ExplainMarketAndFarming` solo al cobrar con `satisfied == true`. Si no hay clientes, no se puede entregar o no se puede cobrar, el jugador se queda parado. `servedCustomerBeforeStep` solo aplica si ya se atendió un cliente antes de entrar al paso. | `TutorialManager.cs:345-352` (`HandleCustomerServed`); `:386-402` (`ResolveEffectiveStep`) | Alta | Garantizar spawn de al menos un cliente en el paso ServeCustomer; considerar avanzar también al entregar el plato; mensaje que indique "entrega y cobra para avanzar". |
| **Transición Prólogo → `02_Restaurant`:** `CompletePrologueAndEnterRestaurant()` delega en `TransitionToTargetScene` / `SceneAvailability.CanLoad`; si la escena no está en Build Settings falla, se resetea el estado de reintento y se muestra un banner de error (pantalla bloqueada hasta corregir los Build Settings). | `Assets/_Projet/Scripts/UI/PrologueController.cs:845-846` (llamada a `CompletePrologueAndEnterRestaurant` y comprobación de `!isEnteringRestaurant`); delega en `TransitionToTargetScene` / `SceneAvailability` (lín. no verificadas esta sesión) | Media-Alta | Verificar que `02_Restaurant` esté registrada en Build Settings; añadir fallback `SceneManager.LoadScene("02_Restaurant")` si el resolvedor falla. |
| **Helper intro puede no mostrarse nunca:** si el jugador contrata a un ayudante antes de atender 3 clientes, `CustomerManager.HandleCustomerServed` pone `helperIntroTriggered = true` y retorna **sin** llamar `ShowIfAvailable()`; el tutorial del ayudante se salta silenciosamente. | `Assets/_Projet/Scripts/Customers/CustomerManager.cs:328` (`helperIntroCustomersRequired = 3`); `:418-443` (`HandleCustomerServed`) | Media | Llamar `ShowIfAvailable()` también al contratar un ayudante, o marcar `helperIntroTriggered` solo tras mostrar el modal. |
| **Helper intro dobles / nunca:** `ShowIfAvailable()` re-chequea `helperIntroTriggered || helperSelectionSkipped`; si los flags se desincronizan entre `CustomerManager` y el dialog, el modal puede no mostrarse o mostrarse dos veces. | `Assets/_Projet/Scripts/Customers/CustomerManager.cs:418-443`; `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs` (`ShowIfAvailable`, `TryMarkHelperIntroSeenIfAlreadyHired`) | Media | Centralizar la decisión de mostrar en una sola fuente de verdad y resetear flags tras mostrar/ocultar. |
| **Salto del prólogo sin confirmación:** `PrologueController.SkipIntro()` se ejecuta al primer clic / tap / tecla (JoystickButton7 o botón Start del mando) y el botón "Saltar intro" está **siempre visible**; un toque accidental salta todo el prólogo (nombre, personaje, outfit, bienvenida de Don Mateo). | `PrologueController.cs:770-847` (`SkipIntro`); `:220-231` (input de salto en `Update`); `:1367-1368`, `:1800` (botón "Saltar intro") | Media | Añadir doble confirmación ("¿Seguro? ✕") o mover el botón fuera del flujo táctil principal; diferenciar salto de prólogo vs. salto de tutorial. |
| **Texto confuso paso 0:** cuando `cropsExpansionUnlocked == false`, el mensaje apunta a comprar en el teléfono (`HarvestPhoneShopMessage`) sin indicar dónde está el teléfono ni los pasos para comprar. | `TutorialManager.cs` (`GetMessageForStep`, caso `HarvestFirstCrop`, rango `:430-521`) | Baja-Media | Añadir pista visual de ubicación del teléfono y micro-pasos de compra (abrir tienda → seleccionar → comprar → entregar). |
| **Texto confuso paso ServeCustomer:** GetMessageForStep indica "al cobrar avanzarás", pero el avance ocurre solo al cobrar con cliente satisfecho, no al entregar el plato; el jugador puede entregar y creer que está atascado. | `TutorialManager.cs:345-352`; `GetMessageForStep` caso `ServeCustomer` (rango `:511-521`) | Baja | Reescribir: "Entrega el plato y luego cóbralo para avanzar al siguiente paso". |
| **Inconsistencia entre saltos:** `TutorialUI` usa doble confirmación de 3 s (`SkipConfirmationSeconds=3f`, `ArmSkipConfirmation`, `SkipConfirmLabel="¿Seguro? ✕"`) para el panel del tutorial, pero `PrologueController.SkipIntro` salta sin confirmación. | `TutorialUI.cs:1-300` y `:501-700` (salto con confirmación); `PrologueController.cs:770-847` (salto sin confirmación) | Baja | Unificar comportamiento de salto o documentar explícitamente la diferencia en el UX. |
| **Recompensa de final de tutorial:** `CompleteTutorial()` otorga 15000 monedas (`CoinSource.Recompensa`) y 25 XP (`prog.AddExperience(25)`) y recarga misiones; es un ajuste de balance, no un bloqueo, pero conviene revisarlo si la economía temprana se siente desbalanceada. | `TutorialManager.cs:524-540` (`CompleteTutorial`, `:531-535`) | Baja (observación) | Validar contra la economía de los primeros 10 minutos; no es requisito de este auditoría de lectura. |

---

## 3. Falsos positivos (marcados explícitamente, sin cambios)

| # | Afirmación revisada | Veredicto | Evidencia |
|---|---------------------|-----------|-----------|
| FP-1 | "`SkipIntro` del prólogo tiene doble confirmación de 3 s (`ArmSkipConfirmation` + deadline)." | **Falso positivo.** La doble confirmación de 3 s pertenece a `TutorialUI.cs` (salto del panel tutorial dentro del restaurante). `PrologueController.SkipIntro()` (`PrologueController.cs:770-847`) se ejecuta al primer clic/tap/Start sin confirmación. | `TutorialUI.cs` (`SkipConfirmationSeconds=3f`, `ArmSkipConfirmation`, `SkipConfirmLabel="¿Seguro? ✕"`); `PrologueController.cs:770-847` sin confirmación. |
| FP-2 | "El botón de salto del tutorial puede dispararse dos veces y avanzar dos pasos." | **Falso positivo.** `TutorialUI` desarma la confirmación tras ejecutar (`ResetSkipConfirmation`) y oculta el panel (`HideTutorialPanel`); `TutorialManager.SkipTutorial()` llama `CompleteTutorial()` que deja `isTutorialActive = false`, por lo que pulsaciones posteriores son ignoradas. | `TutorialUI.cs` (`HandleTutorialFinished`, `Next` button); `TutorialManager.cs` (`SkipTutorial`, `:510-519` aprox; `CompleteTutorial`, `:524-540`). |
| FP-3 | "`CustomerManager.HandleCustomerServed` avanza el paso del tutorial `ServeCustomer`." | **Falso positivo.** El avance del tutorial en `ServeCustomer` está en `TutorialManager.HandleCustomerServed` (`TutorialManager.cs:345-352`); `CustomerManager.HandleCustomerServed` (`CustomerManager.cs:418-443`) solo lleva el contador de clientes atendidos y gestiona el helper intro. | `TutorialManager.cs:345-352`; `CustomerManager.cs:418-443`. |
| FP-4 | "`servedCustomerBeforeStep` provoca un doble avance al entrar al paso `ServeCustomer`." | **Falso positivo.** `ResolveEffectiveStep` aplica `servedCustomerBeforeStep` solo una vez al entrar al paso (`TutorialManager.cs:397-399`); `AdvanceStep` rechaza cualquier `nextStep <= currentStep` (`TutorialManager.cs:371`). | `TutorialManager.cs:369-402`. |

---

## 4. Textos confusos / UX (no bloqueantes, recopilados)

| Texto | Archivo:línea | Problema | Sugerencia |
|-------|---------------|----------|------------|
| Paso 0 apunta a compra en el teléfono si `!cropsExpansionUnlocked` | `TutorialManager.cs:430-521` (`GetMessageForStep`) | No dice dónde está el teléfono ni cómo comprar. | Añadir ubicación y pasos de compra. |
| ServeCustomer: "al cobrar avanzarás" | `TutorialManager.cs:511-521` (`GetMessageForStep`) | El avance es al cobrar con cliente satisfecho, no al entregar. | "Entrega el plato y luego cóbralo para avanzar". |
| Paso 4 outfit sin atuendo disponible | `PrologueController.cs:827-831` | Mensaje obliga a "pulsar Volver" sin decir por qué faltan atuendos. | Explicar que se necesita un outfit de chef o normal completo. |
| Paso final (ExplainQuestsAndFinish): "busca «Abrir las puertas» en Misiones del teléfono…" | `TutorialManager.cs:511-521` | Referencia a misión del teléfono que puede no estar clara para un jugador nuevo. | Añadir pista de dónde está la app Misiones en el teléfono. |
| Salto móvil: "Saltar ✕"; PC: "Saltar\nRetroceso / LB"; confirmación: "¿Seguro? ✕" | `TutorialUI.cs` (`SkipLabel`, `SkipConfirmLabel`) | Consistencia aceptable; el ✕ móvil puede no ser obvio en todos los dispositivos. | Considerar icono universal de cierre. |

---

## 5. Metodología y archivos revisados

**Árbol de archivos consultado (solo lectura):**
- `Assets/_Projet/Scripts/UI/PrologueController.cs` (1820 líneas): `Update` con input de salto (líneas 207-269), `HookUIEvents` (583-607), `SkipIntro` (770-847), `HasPlayableOutfit` (849-852), `EnsureEnhancedUIElements` y textos del botón (1361-1376, 1800-1802), paso 0 de mentor (857+).
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs` (558 líneas): `Start`/`HandleOperatingStateChanged` (1-190), `HandleCropHarvested`/`HandlePhoneShopDelivered` (190-260), `HandleCookingStarted`/`ProducesDish`/`ShouldAdvanceAfterPhonePurchase` (260-343), `HandleCustomerServed`/`ResolveEffectiveStep`/`HasActiveOrReadyDishOnStation` (344-421), `HasBurntDishOnStation`/`GetBurntDishMessage`/`NextStepFromButton`/`SkipTutorial`/`TriggerCurrentStepMessage`/`GetMessageForStep` (430-519), `CompleteTutorial`/`SaveProgress` (524-558).
- `Assets/_Projet/Scripts/Customers/CustomerManager.cs`: campos de spawn (`helperIntroCustomersRequired = 3` en la línea 328), `HandleOperatingStateChanged`, `HandleCustomerServed` (418-443), `SpawnLoop`/`SpawnCustomer`/`TrySpawnCustomerParty` (478-839 aprox), `ReleaseAllActiveCustomersToPool`.
- `Assets/_Projet/Scripts/UI/TutorialUI.cs` (893 líneas): jerarquía visual, botón Siguiente → `NextStepFromButton`, salto con confirmación de 3 s, `HandleTutorialFinished`, `GetStepTitle` (líneas 880-892).
- `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`: `ShowIfAvailable`, `TryMarkHelperIntroSeenIfAlreadyHired`, `HasHiredHelper`.
- Tests de Editor (solo lectura, sin ejecución): `PrologueIntegrationTest.cs`, `HelperIntroDialogEditModeTests.cs` (stub vacío), `TutorialTargetIndicatorEditModeTests.cs`, `QaTutorialUiEditModeTests.cs`.

**Notas de cobertura:** no se leyó el cuerpo completo de `CustomerManager.SpawnLoop` (~478-739) ni la definición de `CanAdmitCustomers`; esos no afectan los hallazgos de bloqueo del tutorial, que depende de eventos explícitos (`OnCropHarvested`, `OnPhoneShopDelivered`, `OnCookingStarted`, `OnCustomerServed`) y no del spawneo aleatorio.

**Estado del directorio de salida:** `Reports/L4_12/` existía; `Reports/L4_12/AGY/` se creó con este artefacto.

---
*Fin del reporte. Auditoría de solo lectura: no se modificó ningún archivo del proyecto.*