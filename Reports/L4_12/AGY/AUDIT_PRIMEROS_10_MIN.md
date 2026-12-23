# Auditoría: primeros 10 minutos (Android, jugador nuevo)

**Alcance (solo lectura):** recorrido por código de `00_Boot` → `01_MainMenu` → `03_Prologue` → `02_Restaurant` → tutorial de Don Mateo → primer cliente → primera receta → entrega → cobro → fin de tutorial.  
**Fecha:** 2026-12-23. **Sin cambios de código/assets/escenas.**  
**Nota:** no se ejecutó Unity. Los riesgos se basan en evidencia de scripts; comportamientos dependientes de escena/Resources (catálogo de recetas, mesas precolocadas, prefabs UI) se marcan como supuestos.

## Flujo observado (qué script lo maneja)

| Paso | Qué ocurre | Script(s) clave |
|---|---|---|
| Boot | Crea/asegura `SaveManager`, fija `targetFrameRate`/multitouch, espera 1s realtime y carga escena por nombre (por defecto `01_MainMenu`). | `Assets/_Projet/Scripts/Core/BootManager.cs:16-73` |
| Menú principal | Muestra Continuar solo si hay save válida; “Jugar” inicia partida nueva (con confirmación si hay save) o va a escena inicial de gameplay; transición con fade y `LoadSceneAsync`. | `Assets/_Projet/Scripts/UI/MainMenuController.cs:93-105,273-445` |
| Nueva partida | `StartNewGame()` resetea save, marca `hasStartedGame=true`, `prologueCompleted=false`, `restaurantOpen=false`, guarda. | `Assets/_Projet/Scripts/Save/SaveManager.cs:1347-1377,1379-1407` |
| Prólogo | `03_Prologue`: carta de Don Mateo, nombre, selección de personaje, confirmación, uniforme (o calle), bienvenida y entrada a restaurante. Guarda identidad/progreso por paso; al completar fija `prologueCompleted=true`, `hasStartedGame=true`, `restaurantOpen=false`, `currentSceneName=02_Restaurant`. | `Assets/_Projet/Scripts/UI/PrologueController.cs:130-201,664-731,785-1068,1070-1181` |
| Entrada a restaurante | `RestaurantBootstrap.SetupMVP()` asegura managers/UI, da starter pack una sola vez, registra objetos de escena, instala HUD/teléfono/tutorial/cocina. | `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:39-117,546-552,689-703,1094-1116,2524+` |
| Estado inicial restaurante | Restaurante inicia CERRADO; `RestaurantOperatingManager` carga `restaurantOpen` del save. | `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:68-89`; `SaveData.restaurantOpen` default `false` en `SaveManager.cs:1392` y prólogo `1100-1101/1097` |
| Tutorial Don Mateo | `TutorialManager` usa save como autoridad, activa pasos y escucha eventos; `TutorialUI` muestra banner con Siguiente/Saltar. | `Assets/_Projet/Scripts/Managers/TutorialManager.cs:70-98,100-165,247-320`; `Assets/_Projet/Scripts/UI/TutorialUI.cs:71-197,813-891` |
| Primer cliente | `CustomerManager` solo genera clientes si restaurante abierto, hay mesas disponibles y dentro de límite/rampa. | `Assets/_Projet/Scripts/Managers/CustomerManager.cs:38-47,109-117,426-475,590-607` |
| Primera receta | Estación cocina (`CookingStation`) abre `CookStationUI`; al iniciar cocina dispara `OnCookingStarted`; tutorial avanza en `CookFirstDish`. | `Assets/_Projet/Scripts/Cooking/CookingStation.cs:258-266,281-336`; `Assets/_Projet/Scripts/UI/CookStationUI.cs:300-336,780-815`; `Assets/_Projet/Scripts/Managers/TutorialManager.cs:129-145` |
| Entrega | Jugador recoge plato listo de estación (`CollectFinishedDish`/actor) y lo entrega al cliente (`ReceiveDishFrom` al interactuar con cliente, o vía flujo de mesón/ayudante). | `Assets/_Projet/Scripts/Cooking/CookingStation.cs:261-266,397-403`; `Assets/_Projet/Scripts/Customers/CustomerController.cs:221-294,2670-2738` |
| Cobro | Al terminar de comer, pasa a `Paying`, calcula pago/propina, dispara `OnCustomerServed(this,true)` y luego rutina de salida. | `Assets/_Projet/Scripts/Customers/CustomerController.cs:1781-1920,2030-2105,2099` |
| Fin tutorial | `OnCustomerServed` satisfecho avanza de `ServeCustomer` a explicación; botones Siguiente/Finalizar avanzan hasta `CompleteTutorial()` (recompensa + guardado). | `Assets/_Projet/Scripts/Managers/TutorialManager.cs:158-164,229-304`; `Assets/_Projet/Scripts/UI/TutorialUI.cs:491-510,846-891` |

## Riesgos concretos (con evidencia)

### 1) Paso 0 del tutorial puede quedar “bloqueado” por espera/descubrimiento de tienda del teléfono (si no hay huerto)
- **Evidencia:** con huerto bloqueado, el paso 0 muestra “Compra en la tienda del teléfono… Paquete, espera 2 minutos…” (`TutorialManager.cs:47-55,259-286`). El avance solo ocurre al entregar compra por teléfono y con cantidad > 0 en inventario (`TutorialManager.cs:121-127,151-156`).
- **Por qué bloquea al jugador nuevo Android:** no hay acción en mundo que complete el paso; debe descubrir la pestaña del teléfono y el flujo de compra/recogida. Elegir “Paquete” introduce espera real de 2 minutos.
- **Probabilidad:** **Alta** (UX/bloqueo percibido). **Media** de bloqueo real si elige Directo y encuentra la app.

### 2) Restaurante cerrado por defecto: sin clientes hasta que el jugador pulse ABRIR
- **Evidencia:** prólogo guarda `restaurantOpen=false` (`PrologueController.cs:1097`, `SaveManager.cs:1392/1374`). `RestaurantOperatingManager` inicia en `Closed` leyendo save (`RestaurantOperatingManager.cs:68-89`). `CustomerManager` no spawnea si no está abierto (`CustomerManager.cs:439-447,600-607`).
- **Mitigación en código:** el tutorial de servicio indica “Si está cerrado, toca CERRADO para abrir…” (`TutorialManager.cs:268-276`) y el HUD expone botón de abrir/cerrar (`HUDController.cs:134-147,619-633,663-676,705-748`).
- **Riesgo:** jugador nuevo puede ignorar el texto y esperar clientes que nunca llegan.
- **Probabilidad:** **Media-alta**.

### 3) Primer spawn de cliente depende de mesas disponibles + rampa de apertura
- **Evidencia:** además de estar abierto, requiere `HasAvailableTables()` y límite por nivel/rampa (`SpawnLimit` nivel 1-2 = hasta 2, `openGraceSeconds=3`, ventana inicial 30s, `maxCustomersDuringFirstWindow=2`) (`CustomerManager.cs:38-47,426-475,590-607,476-489`).
- **Riesgo:** si la escena cargada no tiene mesas/sillas válidas registradas, no aparecerá ningún cliente y el paso de servir no puede completarse.
- **Probabilidad:** **Baja** en escena prehorneada correcta; **Alta** si falta mobiliario/registro de escena (depende de escena).

### 4) Cocinar la primera receta: posible falta de ingrediente/receta no visible en UI
- **Evidencia:** `RestaurantBootstrap` entrega starter pack con `ing_tomate_picado x4`, `ing_cebolla_picada x2` “para 2 platos de rec_ensalada_chilena (nivel 1, Cocina a Gas) en Paso 1 del tutorial” (`RestaurantBootstrap.cs:1109-1116`). `CookStationUI` solo lista recetas de la estación desbloqueadas/no ocultas y `BeginSelected` exige `CanCook/RequestStart` (`CookStationUI.cs:314-336,780-806`). `CookingStation.CanCook` valida receta/estación/desbloqueo/ingredientes (`CookingStation.cs:281-299`).
- **Riesgo:** si el asset `rec_ensalada_chilena` no está disponible/desbloqueado o sus requisitos no coinciden con el starter pack, el botón “¡Comenzar!” queda deshabilitado con motivo (“Faltan ingredientes/Receta bloqueada”). 
- **Probabilidad:** **Baja-media** (depende de datos en `Resources/Recipes`; el bootstrap intenta mitigarlo).

### 5) Interacción táctil para tomar pedido/servir puede ser ambigua
- **Evidencia:** el tutorial dice “Toca la mesa…” para tomar pedido y luego servir en mesa (`TutorialManager.cs:268-276`). La lógica de tomar pedido/entregar plato en interacción directa está en `CustomerController.Interact()` (confirma pedido, entrega si lleva plato compatible, o pide servir desde mostrador) (`CustomerController.cs:221-294,2750-2812`).
- **Riesgo:** en móvil, tocar la mesa puede no ser el mismo objetivo táctil que tocar el cliente (según colisionadores/orden de raycast). El jugador puede entender que “no responde”.
- **Probabilidad:** **Media**.

### 6) Flujo de entrega tiene varias condiciones y puede percibirse como que “no agarra” el plato
- **Evidencia:** para entregar directo, el cliente debe estar `WaitingForFood` y el actor debe llevar el plato correcto y seguro (`CustomerController.cs:250-274,2672-2738`). Si el plato está en mostrador, el cliente intenta despachar servicio (`2672-294`). Recoger de estación lista usa `KitchenActor.DefaultActor.TryRequestCollect` (`CookingStation.cs:397-403`).
- **Riesgo:** jugador nuevo puede cocinar pero no recoger/transportar/entregar en el orden esperado (especialmente en táctil, con selección de actor por defecto). 
- **Probabilidad:** **Media**.

### 7) El tutorial no termina automáticamente tras cobrar: requiere pulsar Siguiente/Finalizar
- **Evidencia:** cobrar dispara `OnCustomerServed(true)` y el tutorial avanza a pasos explicativos (`CustomerController.cs:2099`; `TutorialManager.cs:158-164,179-195`). Completar tutorial real ocurre con `NextStepFromButton()`/`SkipTutorial()` (`TutorialManager.cs:229-245`) y la UI muestra botones Siguiente/Finalizar (`TutorialUI.cs:491-510,846-863`).
- **Riesgo:** jugador cree que terminó al cobrar, pero quedan pasos/manual y la recompensa de tutorial no se otorga hasta completar.
- **Probabilidad:** **Media**.

### 8) Botones/overlays de UI pueden tapar interacción del mundo en móvil
- **Evidencia:** `TutorialUI` usa `CanvasGroup.blocksRaycasts/interactable` activo cuando visible y solo los desactiva al ocultarse o cuando el teléfono bloquea (`TutorialUI.cs:214-247`). `CookStationUI` marca foco de cocina al abrir/cierra con `UIInputFocusGuard.KitchenClosed()` (`CookStationUI.cs:322,382,437`).
- **Riesgo:** paneles abiertos (cocina/tutorial/teléfono/HUD) pueden impedir taps sobre estación/cliente si el jugador no entiende que debe cerrar. En tutorial, el banner intenta no bloquear mundo excepto sus controles, pero sigue siendo superficie activa.
- **Probabilidad:** **Media-baja**.

### 9) Carga de prólogo/escena con fallback: en fallo extremo devuelve al jugador a menú/error
- **Evidencia:** `PrologueVisualController` intenta `LoadSceneAsync` con fallback a `02_Restaurant`/`01_MainMenu`; si todo falla restaura overlay y botón (`PrologueVisualController.cs:260-324`). `PrologueController` también hace fallback de carga inmediata (`PrologueController.cs:1155-1200`).
- **Riesgo:** no es corrupción, pero sí bloqueo de progreso (vuelve a intentar o cae a menú). Más visible en instalaciones con Build Settings incompletas.
- **Probabilidad:** **Baja** en build correcto.

## Comprobaciones sin hallazgo bloqueante claro

- **Boot:** hay fallback si escena destino no está en build (`BootManager.cs:56-102`).
- **Prólogo mobile:** maneja back/Escape y reintento de entrada; evita doble transición (`PrologueController.cs:203-317,1070-1114`).
- **Cobro:** se ejecuta por rutina de cliente y dispara `OnCustomerServed(true)` (`CustomerController.cs:1911-2105`), que es la condición que espera el tutorial (`TutorialManager.cs:158-164`).
- **Starter pack:** existe entrega única de ingredientes iniciales para arranque de tutorial (`RestaurantBootstrap.cs:1094-1116`).

## Recomendación de validación manual (cuando corras Unity)
1. Partida nueva en Android: confirmar que paso 0 del tutorial apunta a una acción realizable sin huerto (compra teléfono directa + recogida en Paquetes).
2. Verificar que el botón `CERRADO/ABIERTO` sea visible y entendible sobre el HUD táctil.
3. Confirmar que tocar mesa y tocar cliente ambos permiten tomar pedido en móvil (o ajustar texto del tutorial).
4. Completar una ensalada chilena en Cocina a Gas con starter pack y comprobar que “Siguiente/Finalizar” queda claramente visible tras el cobro.
