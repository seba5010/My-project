# AUDITORÍA DE LA PRIMERA SESIÓN — Tutorial y onboarding

- **Fecha:** 2026-12-21
- **Modo:** SOLO LECTURA. No se editó ningún archivo del juego, no se ejecutó Unity ni PlayMode y no se hizo ninguna operación Git. El único archivo escrito es este informe.
- **Alcance:** `MainMenuController` → prólogo → `02_Restaurant` → `TutorialManager`/`TutorialUI` → primer ayudante → primeras comandas/receta → dinero inicial → primeras misiones.
- **Método:** lectura estática de scripts, escenas YAML y assets. Cada sospecha se contrastó con el código real; las que no se sostuvieron pasaron a la sección **Descartados**.
- **Limitación:** sin ejecución no puedo confirmar visualmente el recorte de textos ni el aspecto en un dispositivo. Lo indico en cada hallazgo que dependa de geometría.
- **Nota sobre líneas:** las referencias `archivo:línea` corresponden al estado de los archivos en el momento de escribir este informe y fueron re-verificadas al final de la sesión.

---

## Resumen

| ID | Severidad | Área | Título |
| :--- | :--- | :--- | :--- |
| H-01 | **Alta** | Tutorial paso 0 / Tienda del teléfono | La compra no avanza el tutorial si el ingrediente llega congelado |
| M-01 | **Media** | Tutorial / Controles | Gamepad y teclado no pueden pulsar Siguiente ni Saltar |
| M-02 | **Media** | Tutorial paso 0 / Tienda | El modo Paquete deja el paso 0 esperando 120 s sin aviso |
| L-01 | Baja | Texto del paso 2 | «Toca CERRADO» es incorrecto si el restaurante ya está abierto |
| L-02 | Baja | Texto del paso 3 | Sugiere huerto/puestos según la ciudad, pero no según el huerto |
| L-03 | Baja | Accesibilidad | Las instrucciones largas se pueden truncar con «Texto grande» |
| L-04 | Baja | Primer ayudante | `hireCost` existe y vale 29.300, pero contratar no cobra nada |
| L-05 | Baja | Texto del paso 3 | Afirma que el cliente dejó propina aunque la propina sea 0 |
| L-06 | Baja | Texto del paso 4 | Remite a «Abrir las puertas» antes de que la misión esté activa |
| L-07 | Baja | Táctil | El botón Saltar mide 90×26 (objetivo táctil pequeño) |
| L-08 | Baja | Puerta de salida | El aviso promete Vicuña al terminar el tutorial, pero la ciudad sigue cerrada |
| L-09 | Baja | Texto del botón final | El último paso informativo dice «¡A Cocinar! ➜» y en realidad termina el tutorial |

---

## Hallazgos

### H-01 (Alta) — La compra no avanza el tutorial si el ingrediente llega congelado

**Archivos:**
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:307-308, 314, 325, 347` (pedido directo)
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:402, 466, 495` (carrito)
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs:141-148`
- `Assets/_Projet/Resources/Ingredients/ing_tomate.asset:27` → variante `ing_tomate_congelado`
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:211-248` (`GetFrozenDeliveryVariant`)

**Escenario:**
1. Partida nueva sin `exp_crops`. El tutorial muestra «Abre el teléfono y compra tus primeros ingredientes en la tienda» (`TutorialManager.cs:43`).
2. El jugador abre la Tienda y compra, por ejemplo, tomate fresco en modo Directo (el modo por defecto, `PhoneUIController.cs:90`).
3. `PhoneShopService` resuelve la entrega con cadena de frío: `deliveredItem = ing_tomate_congelado` y guarda `order.itemID = "ing_tomate_congelado"`; añade **ese** ítem al inventario.
4. Al confirmar la compra emite `GameEvents.TriggerPhoneShopPurchased(requested.ingredientID, quantity)`, es decir, `"ing_tomate"` (el ID pedido, no el entregado).
5. `TutorialManager.TryAdvanceHarvestStepFromPhone` comprueba `InventoryManager.GetItemCount(itemID) > 0` con `"ing_tomate"`. En el inventario solo hay `ing_tomate_congelado`, así que devuelve 0 y **el paso 0 no avanza**.

**Impacto:** el primer objetivo del juego no se cumple tras una compra legítima. Peor aún: repetir la compra del mismo producto sigue sin avanzar, porque siempre llega la variante congelada. Afecta a carnes y a la mayoría de perecederos y cultivables (`ing_tomate`, `ing_cebolla`, `ing_carne_vacuno`, `ing_potato`, etc.; solo `ing_lettuce` e `ing_zapallo` están en `FreshDeliveryIngredientIDs`, `PhoneShopService.cs:36-40`). El jugador solo avanza comprando otro producto o uno que ya tenga fresco en el inventario.

**Por qué no lo detectan las pruebas:** `Lanz2EditModeTests.cs:149-150` (y `:201-202`) añaden `ing_tomate` al inventario a mano y después disparan el evento; nunca pasan por `PhoneShopService.ExecuteOrder`, que es donde se sustituye por la variante congelada. El runner PlayMode `FirstSessionSoloRestaurantePlayModeRunner.cs:73-78` compra el producto más barato del catálogo: si es perecedero, la aserción `tutorial.currentStep == CookFirstDish` fallaría; si es uno no perecedero, pasa sin cubrir el caso.

**Arreglo propuesto (mínimo y centralizado):**
- En `PhoneShopService`, emitir el ID realmente entregado: `GameEvents.TriggerPhoneShopPurchased(order.itemID, quantity)` en el pedido directo y el ID entregado de cada línea en el carrito. La guarda de inventario de `TutorialManager` (C-03) sigue impidiendo avanzar en modo Paquete antes de tiempo, porque el paquete aún no está en el inventario.
- Alternativa sin cambiar el payload: en `TutorialManager.TryAdvanceHarvestStepFromPhone`, aceptar también la variante congelada resuelta con `PhoneShopService.Instance.GetFrozenDeliveryVariant(...)` (método ya público) o un helper compartido `ResolveDeliveredItemID`.
- Actualizar el runner PlayMode que compara `purchased == item.ingredientID` con el ID entregado.
- **Misma raíz, adyacente:** `PhoneShopService.NotifyDeliveredIngredients` (`:565-567`) recorta `"_congelado"` (9 caracteres) también para IDs terminados en `"_congelada"`, dejando un guion bajo residual (`ing_papa_`). Conviene normalizar con el sufijo exacto detectado.

---

### M-01 (Media) — Gamepad y teclado no pueden pulsar Siguiente ni Saltar

**Archivos:**
- `Assets/_Projet/Scripts/UI/TutorialUI.cs:360-428` (botón Siguiente) y `:431-512` (Saltar): son botones uGUI sin foco inicial ni atajo.
- `Assets/_Projet/Scenes/02_Restaurant.unity:19431` → `m_FirstSelected: {fileID: 0}`.
- No existe ninguna llamada `EventSystem.SetSelectedGameObject` en el flujo salvo para *limpiar* la selección: `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs:33, 40`.
- El gamepad sí se soporta en el mundo: `Assets/_Projet/Scripts/Characters/PlayerController.cs:258-330` (palanca, botón A para interactuar).

**Escenario:** el jugador completa los pasos 0-2 jugando con gamepad (la palanca y el botón A funcionan). Llega al paso 3 («Ingredientes») y al 4 («Misiones»), que **solo** se superan pulsando Siguiente. Con gamepad no hay ningún objeto seleccionado en el EventSystem, así que A/Submit no hace nada; con teclado, Enter tampoco. El tutorial queda abierto para siempre, `story_01_abrir` sigue bloqueada (`QuestManager.cs:765-771`) y la puerta de salida sigue bloqueada (`RestaurantExitDoorTrigger.cs:54-69`).

**Matiz:** es parte de una carencia general de navegación UI por gamepad, pero en la primera sesión el tutorial es la compuerta que convierte esa carencia en un bloqueo de progreso.

**Arreglo propuesto:**
- Al mostrar el panel (`TutorialUI.ShowStep`), si el EventSystem no tiene selección, seleccionar `nextButton`.
- En `TutorialUI.Update`, aceptar el atajo global mientras el tutorial esté activo: `Input.GetButtonDown("Submit")` / `Gamepad.current.buttonSouth.wasPressedThisFrame` / `KeyCode.Return` → `NextStepFromButton()`; un atajo equivalente para Saltar (o mantener el foco en los botones con navegación estándar).
- Re-enfocar al cerrar teléfono/pausa si el panel sigue visible.

---

### M-02 (Media) — El modo Paquete deja el paso 0 esperando 120 s sin aviso

**Archivos:**
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:317` (`availableAtUtc = now + PhoneShopPricing.DeliverySeconds` en modo Paquete)
- `Assets/_Projet/Scripts/Phone/PhoneShopModels.cs:61` (`DeliverySeconds = 120`)
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1941-1945` (botón «Paquete Buzón» en la Tienda)
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs:124-139` (no avanza al confirmar; solo al reclamar)

**Escenario:** en la Tienda del teléfono el jugador pulsa «Paquete Buzón» y compra. El pedido se cobra y se guarda, pero el tutorial sigue en el paso 0 (correcto por C-03: el ingrediente no está en el inventario). El texto no cambia ni explica que debe esperar 2 minutos reales y reclamar en la app Paquetes; la flecha sigue apuntando a la tienda. Muchos jugadores interpretarán que la compra no funcionó. Si cierra el juego, el pedido persiste, pero el paso 0 sigue esperando el reclamo.

**No es un bloqueo duro:** Siguiente permite avanzar y el reclamo existe. Pero es el primer minuto del juego.

**Arreglo propuesto:**
- Mientras `TutorialStep.HarvestFirstCrop` esté activo y `exp_crops` bloqueado, forzar/priorizar la entrega Directa (o deshabilitar Paquete con nota «en Directo llega al instante»).
- Si se mantiene Paquete, añadir al mensaje del paso: «Si pides como paquete, espera 2 min y reclámalo en Paquetes», y hacer que el indicador apunte a la app Paquetes cuando haya un pedido en camino.
- No avanzar al confirmar el pedido: la guarda de inventario es correcta.

---

### L-01 (Baja) — «Toca CERRADO» es incorrecto si el restaurante ya está abierto

**Archivos:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:248`; `Assets/_Projet/Scripts/UI/HUDController.cs:551-563`; `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:94-105`.

**Escenario:** el jugador abre el restaurante mientras está en los pasos 0-1 (el botón está siempre disponible). Al llegar al paso 2 el texto dice «Toca CERRADO arriba para abrir», pero el botón ya muestra «ABIERTO»; si lo pulsa, lo cierra. La flecha (`TutorialTargetIndicator.RefreshServiceTarget`) sí comprueba el estado real y apunta a la mesa, así que texto y flecha se contradicen.

**Arreglo propuesto:** generar el mensaje según `RestaurantOperatingManager.State`: si está cerrado, «Toca CERRADO para abrir»; si está abierto, «El restaurante ya está abierto: toca la mesa…».

---

### L-02 (Baja) — El texto del paso 3 sugiere huerto/puestos según la ciudad, pero no según el huerto

**Archivo:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:249-252`.

**Escenario:** con la ciudad accesible (`CityAccessConfig` en `Abierta` o `PorNivel`) pero `exp_crops` sin comprar, el mensaje dice «visita los puestos de la villa… o cosecha en tu huerto». El huerto está cerrado hasta comprar la expansión, así que la mitad de la frase es inalcanzable. En el lanzamiento actual la ciudad está bloqueada por defecto (`CityAccessConfig.cs:40`), por lo que no se ve hoy, pero es una inconsistencia latente si se abre la ciudad antes que el huerto.

**Arreglo propuesto:** mismo criterio que el paso 0: mencionar el huerto solo si `QuestManager.IsCropsExpansionUnlocked()`; si no, «usa la Tienda del teléfono».

---

### L-03 (Baja) — Las instrucciones largas se pueden truncar con «Texto grande»

**Archivos:** `Assets/_Projet/Scripts/UI/TutorialUI.cs:212` (alto fijo 136), `:345-352` (rect de instrucción y fuente 18), `Assets/_Projet/Scripts/UI/UIFontHelper.cs:55-62` (escala hasta 1.35). El Text de la escena tiene `m_VerticalOverflow: 0` (Truncate) y `m_BestFit: 0` (`02_Restaurant.unity:11827-11834`).

**Escenario:** con la accesibilidad «Texto grande» (escala 1.35), la fuente del paso 2 sube de 18 a 24. El área útil es de unos 586×76 (referencia 1920×1080): caben ~2 líneas largas, mientras que el mensaje del paso 2 tiene 153 caracteres y necesita ~3. El texto se corta y el jugador pierde instrucciones clave. (Estimación geométrica; no verificado en dispositivo.)

**Arreglo propuesto:** `verticalOverflow = Overflow` + `ContentSizeFitter` en el panel (o alto dinámico), o `resizeTextForBestFit` con mínimo legible; probar con `VDC_TextScale = 1.35`.

---

### L-04 (Baja) — `hireCost` existe y vale 29.300, pero contratar no cobra nada

**Archivos:** `Assets/_Projet/Scripts/ScriptableObjects/WorkerSO.cs:22` (`hireCost = 150`), `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:368` (lo fija en 29.300, «Cargo de incorporacion»), `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs:467-486` (`TryHireHelper`), `Assets/_Projet/Scripts/UI/StaffMenuUI.cs:376-409`.

**Escenario:** tanto la oferta del primer ayudante como la contratación desde Personal asignan el ayudante y guardan sin consultar monedas. El campo `hireCost` solo lo leen las pruebas (`ChileEconomy2026EditModeTests.cs:179-185`). Si contratar era gratis por diseño, el dato y su prueba son engañosos; si debía cobrarse, el primer ayudante sale gratis.

**Arreglo propuesto:** decidir la intención. Si se cobra: validar `EconomyManager.HasCoins(worker.hireCost)` y `SpendCoins` dentro de `TryHireHelper`, mostrando el precio en la oferta/menú. Si es gratis: retirar `hireCost` y la aserción, o documentarlo.

---

### L-05 (Baja) — «dejó propina» aunque la propina sea 0

**Archivos:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:252`; `Assets/_Projet/Scripts/Customers/CustomerController.cs:1591, 1706` (la propina depende de `tipProbability` y puede ser 0).

**Escenario:** el primer cliente paga sin propina; el tutorial igualmente dice «El cliente pagó en pesos chilenos y dejó propina».

**Arreglo propuesto:** «El cliente pagó su cuenta» y añadir «y dejó propina» solo si hubo propina (requiere pasar el dato o consultarlo al cliente).

---

### L-06 (Baja) — El paso 4 remite a «Abrir las puertas» antes de que la misión esté activa

**Archivos:** `Assets/_Projet/Scripts/Managers/TutorialManager.cs:253-256`; `:262-278` (`CompleteTutorial` → `ReloadQuests` en `:273`); `Assets/_Projet/Scripts/Managers/QuestManager.cs:765-771`.

**Escenario:** el mensaje «Abre Misiones… reclama tu recompensa en Abrir las puertas» se muestra cuando el tutorial entra al paso 4. `story_01_abrir` recién se activa al pulsar Siguiente (que completa el tutorial). Si el jugador abre Misiones antes de pulsar, no verá esa misión.

**Arreglo propuesto:** activar la misión al entrar al paso 4 (ReloadQuests antes de mostrar el mensaje) o redactar «Al terminar aparecerá Abrir las puertas en Misiones».

---

### L-07 (Baja) — El botón Saltar mide 90×26

**Archivo:** `Assets/_Projet/Scripts/UI/TutorialUI.cs:460`.

**Escenario:** en móvil, Saltar (y la segunda confirmación) queda por debajo del objetivo táctil recomendado (≈44 px de alto); junto al borde superior derecho es fácil fallar el toque. Es la única salida del tutorial además de jugar.

**Arreglo propuesto:** ampliar a ≥120×44 (o convertirlo en enlace de texto con padding) y mantener la confirmación de 3 s.

---

### L-08 (Baja) — El aviso de la puerta promete Vicuña al terminar el tutorial, pero la ciudad sigue cerrada

**Archivos:** `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs:19` («Termina el tutorial para salir a Vicuña»), `:76-91`; `Assets/_Projet/Scripts/Core/CityAccessConfig.cs:36, 40` (por defecto, ciudad bloqueada).

**Escenario:** durante el tutorial la puerta muestra el mensaje del tutorial. Al terminarlo, el jugador descubre que Vicuña sigue cerrada («La ciudad abre pronto…»). El mensaje del tutorial es técnicamente cierto pero incompleto en el build de lanzamiento.

**Arreglo propuesto:** mientras la ciudad esté bloqueada, priorizar/mezclar el aviso: «Termina el tutorial para continuar. Vicuña abrirá más adelante»; o mostrar siempre el motivo de ciudad cuando el tutorial ya esté completo.

---

### L-09 (Baja) — El último paso informativo dice «¡A Cocinar! ➜» y en realidad termina el tutorial

**Archivo:** `Assets/_Projet/Scripts/UI/TutorialUI.cs:611`.

**Escenario:** en el paso 4 el botón sugiere ir a cocinar, pero al pulsarlo el tutorial se completa (sin acción de cocina). Puede desorientar al jugador que espera una transición a la cocina.

**Arreglo propuesto:** etiqueta «¡Entendido! ➜» o «Empezar a jugar ➜».

---

## Descartados

Sospechas revisadas que **no** se sostienen en el código actual:

| ID | Sospecha | Veredicto y evidencia |
| :--- | :--- | :--- |
| D-01 | El tutorial bloquea el joystick virtual del móvil | **Falso.** El panel está anclado arriba (`TutorialUI.cs:203-213`) y todos sus fondos, retrato y textos tienen `raycastTarget = false` (`:223, :251, :285, :304, :324, :344, :401, :477`); `SetupButton` desactiva los gráficos hijos (`UIFontHelper.cs:203-211`). El joystick vive abajo a la izquierda (`MobileTouchControlsUI.cs:248`). |
| D-02 | Cerrar el juego a mitad del tutorial pierde el progreso | **Falso.** Cada avance llama `SaveProgress` (`TutorialManager.cs:207, 275, 280-294`), que escribe `tutorialStep`/`tutorialCompleted` y `SaveGame` persiste (`SaveManager.cs:1009-1151`). Al reabrir, `TutorialManager.Start` restaura desde la partida (`TutorialManager.cs:70-97`), con la partida como autoridad sobre `PlayerPrefs`. |
| D-03 | El paso 0 no se puede completar nunca con el huerto bloqueado | **Falso como regla general.** Existe el camino de compra por teléfono (LANZ2) además de la cosecha. El caso de entrega congelada que sí lo bloquea es H-01. |
| D-04 | `OnCookingStarted` nunca se emite o las recetas de plato no cuentan | **Falso.** `CookingStation.cs:309` lo emite al confirmar la cocción, y los pedidos de clientes son siempre platos terminados (`RecipeManager.cs:321` excluye `outputIngredient != null`). |
| D-05 | `OnCustomerServed` no se emite al cobrar | **Falso.** Se emite con `satisfied = true` en el pago real (`CustomerController.cs:1774`) y con `false` al abandonar. El tutorial exige `satisfied` (`TutorialManager.cs:161-164`). |
| D-06 | Los fondos del tutorial interceptan los botones del HUD | **Falso.** Ver D-01; además el Canvas del tutorial es propio con orden 300, sobre el HUD 100 (`TutorialUI.cs:519-547`). |
| D-07 | El tutorial es un modal central que tapa el restaurante (R14) | **Falso.** Está anclado arriba, ancho 880 y 136 de alto (`TutorialUI.cs:203-213`), y la prueba `TutorialToStoryEditModeTests.cs:200-204` lo fija. |
| D-08 | `story_01_abrir` se activa antes de terminar el tutorial | **Falso.** `QuestManager.cs:765-771` la bloquea mientras el tutorial esté activo y sin completar; se recarga después de `CompleteTutorial` (`TutorialManager.cs:273`). |
| D-09 | La recompensa del tutorial se puede pagar dos veces | **Falso.** Guarda idempotente en `TutorialManager.cs:264`: si el tutorial ya terminó no vuelve a pagar. |
| D-10 | Un `PlayerPrefs` de otra partida desactiva el tutorial | **Falso.** La partida manda (`TutorialManager.cs:70-97`); `StartNewGame` limpia las claves (`SaveManager.cs:1178-1191`). |
| D-11 | «Jugar» con una partida existente la sobrescribe sin confirmación | **Falso.** `MainMenuController.cs:242-266` muestra el modal de confirmación antes de `StartNewGame`. |
| D-12 | El prólogo se queda atascado al reanudar en el paso 5 | **Falso.** `ResolveResumeStep` valida el uniforme y vuelve al paso 4 si no es válido (`PrologueController.cs:142-173`). |
| D-13 | La puerta de salida queda bloqueada para siempre por el tutorial | **Falso.** Saltar o completar desbloquea el tutorial (`RestaurantExitDoorTrigger.cs:54-69`); el bloqueo de ciudad es un sistema aparte (configurable). |
| D-14 | Cocinar antes de que el tutorial lo pida rompe el paso | **Falso.** El manejador solo avanza si `currentStep == CookFirstDish` (`TutorialManager.cs:150-154`); se puede cocinar de nuevo y Siguiente siempre está disponible. |
| D-15 | Las diarias de cosecha son imposibles con el huerto bloqueado | **Falso.** `SelectDailyQuests` las excluye mientras `exp_crops` esté bloqueado (`QuestManager.cs:1651`). |
| D-16 | El dinero inicial no es 250.000 | **Falso.** `ChileEconomyPrices.InitialWorkingCapital = 250000` (`ChileEconomyPrices.cs:17`), valor por defecto en `SaveData.cs:266` y `EconomyManager.cs:53`, y piso de migración (`SaveManager.cs:506`). |
| D-17 | El tutorial exige más o menos clientes de los que dice | **Falso.** `story_01_abrir.asset:21` tiene `requiredAmount: 3` y el texto dice «tres clientes» (`TutorialManager.cs:255`). |
| D-18 | El botón TIENDA genérico del HUD sigue existiendo | **Falso.** `marketButton.gameObject.SetActive(false)` (`HUDController.cs:240`); la tienda es el teléfono y los puestos. |
| D-19 | El fondo de comandas bloquea el HUD al inicio | **Falso.** `OrderBoardUI` desactiva panel y backdrop en `Awake` (`OrderBoardUI.cs:85-86`) y no hay `OrderBoard` serializado en `02_Restaurant.unity`. |
| D-20 | El modo de entrada de Unity impide los clics uGUI | **Falso.** `activeInputHandler: 2` (ambos) en `ProjectSettings.asset`, y las 3 escenas tienen `StandaloneInputModule`. |

---

## Verificado correcto (sin hallazgo)

- **Flujo de escenas:** `01_MainMenu` → `03_Prologue` (registrado en `EditorBuildSettings.asset:18-19`) → `02_Restaurant`; «Continuar» reanuda el prólogo o el restaurante según `prologueCompleted` (`SaveManager.cs:1158-1174`).
- **Prólogo:** nombre obligatorio, personaje permanente confirmado, uniforme validado y sin fallback silencioso a otro personaje; el restaurante entra cerrado (`PrologueController.cs:546-575`).
- **Paso 0 del tutorial:** con el huerto bloqueado guía al teléfono; con el huerto desbloqueado mantiene la cosecha. (Excepto H-01.)
- **Paso 1:** se cumple al cocinar un plato en cualquier estación de cocina real.
- **Paso 2:** se cumple al cobrar un servicio; un cliente insatisfecho no avanza.
- **Pasos 3-4:** Siguiente siempre visible; Saltar pide confirmación y es idempotente.
- **Guardado/reanudación:** `tutorialStep`/`tutorialCompleted` persisten; al reabrir se restaura el paso y se re-suscribe a los eventos.
- **Raycast del panel:** fondos, pergamino, retrato y textos no interceptan; solo Siguiente/Saltar.
- **Primeras comandas:** los pedidos de cliente son platos terminados con estación activa; el pago emite el evento que espera el tutorial.
- **Primera receta:** el recetario de nivel 1 se auto-desbloquea y el catálogo del teléfono cubre los ingredientes comprables.
- **Primer ayudante:** la oferta aparece tras 3 servicios cobrados y no instancia un NPC si se rechaza (`HelperIntroDialogUI.cs:292-303`). (Costo: ver L-04.)
- **Dinero inicial:** 250.000 CLP consistentes en código, save y migración.

---

## Limitaciones de esta auditoría

1. No se ejecutó Unity, EditMode ni PlayMode (por indicación expresa): los hallazgos son estáticos. H-01 y M-01 están demostrados por lectura de código; L-03 es una estimación geométrica.
2. No se probaron gestos táctiles reales ni el gamepad en dispositivo.
3. Las pruebas existentes (`FirstSessionFlowTests`, `Lanz2EditModeTests`, `TutorialToStoryEditModeTests`, runner PlayMode) cubren el camino feliz, pero no la entrega congelada real ni la navegación UI por gamepad.
