# REV_TUTORIAL_FLUJO — Tutorial primera partida (lanzamiento 02_Restaurant)

**Alcance (únicos archivos editados permitidos):** `Assets/_Projet/Scripts/Managers/TutorialManager.cs`, `Assets/_Projet/Scripts/UI/TutorialUI.cs`, `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs`.  
**Sin cambios de código:** no se detectó bug real que requiera modificar estos 3 scripts; los hallazgos son verificación/evidencia. No se tocó `SaveData`, fórmulas, escenas, arte, QuestSO original ni otros scripts.

## Contexto verificado (código)

- Lanzamiento objetivo: solo `02_Restaurant` + intro `03_Prologue` (AGENTS R37). La salida por `RestaurantExitDoorTrigger` queda bloqueada hasta tutorial completo (R37 / `RestaurantExitDoorTrigger.IsCityAccessAllowed`).
- Capital inicial nueva partida: `250000` CLP (`ChileEconomyPrices.InitialWorkingCapital`, `SaveData.coins` default = 250000).
- Pack inicial bootstrap: si `starterItemsGranted` es false, `RestaurantBootstrap` entrega `ing_meat/bread/cheese/strawberry/potato x5` + `ing_tomate_picado x4` + `ing_cebolla_picada x2` (“Ingredientes exactos para 2 platos de rec_ensalada_chilena (nivel 1, Cocina a Gas) en Paso 1 del tutorial”, `RestaurantBootstrap.cs:1109-1116`). Marca `starterItemsGranted` y guarda.
- Recetas: `RecipeManager.LoadUnlockedRecipes()` desbloquea recetas automáticas nivel 1/no ocultas (`RecipeManager.cs:156-173`).
- Ciudad bloqueada en lanzamiento: `CityAccessConfig.IsCityAccessAllowed` default/bloqueada (config por defecto; tests Lanz2/LanzSoloRestaurante cubren modo bloqueado).
- Huerto/expansión cultivos: `QuestManager.IsCropsExpansionUnlocked()` depende de `exp_crops` (`QuestManager.cs:1901-1916`); en partida nueva no está desbloqueado.

## Recorrido paso a paso (partida nueva)

| Paso | Mensaje/UI | Evento/condición que completa | Evento dispara en restaurante con recursos iniciales | Evidencia |
|---|---|---|---|---|
| 0 `HarvestFirstCrop` | Si `exp_crops` desbloqueado: “cosechando tu primer ingrediente…” (`GetHarvestStepMessage(true)`). Si NO desbloqueado (lanzamiento): “Compra en la tienda del teléfono…” con Directo/Paquete 2 min (`GetHarvestStepMessage(false)`). Título badge: “Tienda del teléfono” cuando huerto bloqueado. | `OnCropHarvested` avanza siempre (`HandleCropHarvested`). `OnPhoneShopDelivered(itemID,qty)` avanza solo si `qty>0 && ShouldAdvanceAfterPhonePurchase(step,active,cropsUnlocked==false) && InventoryManager.GetItemCount(itemID)>0` (`TutorialManager.cs:112-124`). | **Sí (camino lanzamiento = compra teléfono).** `PhoneShopService` notifica entrega en directo y en reclamo de paquete: `NotifyDeliveredIngredients` dispara `TriggerPhoneShopDelivered(order.itemID, order.quantity)` (`PhoneShopService.cs:560-583,610`), y se llama tras compra directa (`346,502`) y tras claim (`610`). Directo añade al inventario antes de notificar (`323-346,476-502`); paquete añade al reclamar (`595-610`). Capital 250000 cubre compras. `Tile_Tienda` existe (`PhoneUIController.cs:1292,1657`). | `TutorialManager.cs:43-55,104-124,214-220`; `GameEvents.cs:81-82`; `PhoneShopService.cs:317-356,476-520,560-617`; `PhoneUIController.cs:1290-1293,1654-1706`; `TutorialUI.cs:727`. |
| 1 `CookFirstDish` | “¡Excelente! Ahora toca la Cocina a Gas para preparar tu primer platillo.” | `OnCookingStarted(station,recipe)` avanza si `ProducesDish(recipe)` (`recipe != null && recipe.outputIngredient == null`) (`TutorialManager.cs:126-135`). | **Sí.** `CookingStation.StartCooking` dispara `GameEvents.TriggerCookingStarted(this, currentRecipe)` (`CookingStation.cs:312`). Starter incluye ingredientes exactos para 2 `rec_ensalada_chilena` nivel 1 en Cocina a Gas (`RestaurantBootstrap.cs:1109-1112`); receta nivel 1 automática se desbloquea (`RecipeManager.cs:156-173`). | `TutorialManager.cs:126-135,220-221`; `CookingStation.cs:312`; `RestaurantBootstrap.cs:1109-1116`; `RecipeManager.cs:156-173`. |
| 2 `ServeCustomer` | Si restaurante cerrado añade “Si está cerrado, toca CERRADO para abrir.” + instrucción tomar pedido, retirar plato y servir; “al cobrar avanzarás”. | `OnCustomerServed(customer,satisfied)` avanza solo si `satisfied==true` (`ShouldAdvanceAfterPaidService`, `TutorialManager.cs:137-155`). | **Sí, en flujo normal de restaurante.** `CustomerController` dispara `TriggerCustomerServed(this, true)` al cobrar/servicio exitoso (`CustomerController.cs:1944`) y `false` al irse enojado (`CustomerController.cs:1676`). Requiere abrir restaurante, atender cliente, cocinar y entregar/cobrar; mensaje guía la apertura. | `TutorialManager.cs:137-155,222-227`; `GameEvents.cs:130-131`; `CustomerController.cs:1676,1944`. |
| 3 `ExplainMarketAndFarming` | Ciudad bloqueada (lanzamiento): “¡Primer servicio cobrado! Usa la tienda del teléfono para reponer ingredientes.” Ciudad permitida: menciona “puestos de la villa o en la tienda del teléfono”. | **Manual**: botón `Siguiente`/`NextStepFromButton()` (`TutorialUI` botón llama `TutorialManager.NextStepFromButton()`). No depende de evento de gameplay. | **Sí.** Botón activo para pasos != Completed (`TutorialUI.cs:699-711`). | `TutorialManager.cs:187-198,227-230`; `TutorialUI.cs:455-476,699-711`. |
| 4 `ExplainQuestsAndFinish` | “Al terminar el tutorial, busca «Abrir las puertas» en Misiones del teléfono. Atiende a tres clientes y cobra tu recompensa.” | **Manual**: `Siguiente/Finalizar` -> `NextStepFromButton()` avanza a `Completed` y dispara `CompleteTutorial()`. | **Sí.** UI muestra “Finalizar” en este paso (`TutorialUI.cs:703-707`). Completar da recompensa, recarga quests y guarda (`TutorialManager.cs:238-254`). | `TutorialManager.cs:187-198,231-233,238-254`; `TutorialUI.cs:699-711,725-735`. |

## Indicadores (`TutorialTargetIndicator`) — objetos en 02_Restaurant

| Paso | Objetivo del indicador | Existe en 02_Restaurant / HUD | Evidencia |
|---|---|---|---|
| 0 (huerto bloqueado, lanzamiento) | Pestaña teléfono (`PhoneUIController.PhoneTab`) o `Tile_Tienda` activo dentro del canvas del teléfono. | **Sí, esperado.** Teléfono UI runtime (`PhoneUIController` crea `PhoneTab`/canvas) y tile `Tile_Tienda` creado por launcher (`CreateAppTile(...,"Tienda",...)`). Si no lo encuentra, oculta flecha (no apunta a objeto inexistente). | `TutorialTargetIndicator.cs:168-206,231-253`; `PhoneUIController.cs:1292,1657`. |
| 0 (huerto desbloqueado, no lanzamiento) | `CropPlot` con cultivo o cualquier `CropPlot`. | Depende de expansión/escena; en lanzamiento no se usa este camino porque `IsCropsExpansionUnlocked()` es false. Si no hay plots, oculta. | `TutorialTargetIndicator.cs:365-393`. |
| 1 | `CookingStation` tipo `Cocina` (fallback: primera estación). | **Sí.** Cocina a gas/stove en restaurante. Fallback evita null. | `TutorialTargetIndicator.cs:395-420`; R15/Bootstrap. |
| 2 | Dinámico: botón `HUDController.openCloseButton` si cerrado; si abierto, mesa con pedido pendiente por tomar, o mesa esperando plato lista para servir; oculta si no hay objetivo. | **Sí, HUD/mesas/counter del restaurante.** | `TutorialTargetIndicator.cs:108-166,420-423`. |
| 3/4/Completed | Oculta indicador. | N/A. | `TutorialTargetIndicator.cs:424-430`. |

## Cierre de app a mitad del tutorial (resume)

- **Se retoma por diseño normal.** `SaveProgress()` guarda en cada avance intermedio (`AdvanceStep` no completado) y al completar: escribe `tutorialStep` y `tutorialCompleted` en `SaveManager.CurrentSave` y llama `SaveManager.Instance.SaveGame()` (`TutorialManager.cs:182-185,238-270`). 
- **Carga:** en `Start()` la autoridad es la partida guardada: lee `save.tutorialCompleted/tutorialStep`, restaura paso activo, sincroniza PlayerPrefs solo como espejo (`0/1`) cuando hay save, registra eventos y dispara mensaje actual (`TutorialManager.cs:70-97`). Si save ya marca completado, no activa tutorial.
- **Si se cierra antes del primer avance (sigue en paso 0):** el save por defecto tiene `tutorialStep=0`, `tutorialCompleted=false` (`SaveData.cs:396-397`) => vuelve a paso 0 (equivalente a continuar).
- **Si se cierra tras completar:** save + PlayerPrefs=1 => no reaparece.
- **Riesgo residual (no corregido, no reproducido como bug en flujo normal):** PlayerPrefs solo guarda completado (1) y no el paso intermedio; si `SaveManager.Instance` existe pero `CurrentSave` fuera null por un orden de carga anómalo, el fallback caería a PlayerPrefs (0) y reiniciaría en paso 0. En flujo normal `Start()` corre después de `Awake()` y `SaveManager` carga en `Awake`, por lo que el save debería estar disponible. No se cambió por ser cambio de persistencia sensible y por la regla “save es la autoridad”.

## Hallazgos

1. **No se hallaron pasos que esperen eventos imposibles en lanzamiento.** Paso 0 tiene dos caminos reales; el de lanzamiento (teléfono) dispara por `OnPhoneShopDelivered` en compra directa y reclamo de paquete. Pasos 1-2 disparan por `OnCookingStarted` y `OnCustomerServed(true)`. Pasos 3-4 son manuales.
2. **Sin mención de ciudad/plaza/tiendas exteriores en el camino de lanzamiento.** La única mención “puestos de la villa” (`TutorialManager.cs:230`) está detrás de `CityAccessConfig.IsCityAccessAllowed(out _)`; cuando está bloqueado retorna mensaje solo-teléfono (`TutorialManager.cs:228-229`). No hay “plaza”, “Vicuña”, “mercado” ni “exterior”.
3. **Indicadores no apuntan a objetos inexistentes en 02_Restaurant.** Todos los objetivos son teléfono/HUD/estación/mesas; cuando falta objetivo, el indicador se oculta.
4. **Observación (no bug):** `HandleCropHarvested` no exige huerto desbloqueado; si existiera una parcela cosechable en escena, también completaría paso 0. No rompe lanzamiento (el camino guiado es teléfono) y `RestaurantBootstrap` coloca parcelas con cultivo maduro en setup de grilla, pero el indicador de lanzamiento guía al teléfono. No se modificó para evitar cambio de comportamiento.
5. **Observación (no bug):** `SaveProgress()` guarda en cada avance, por lo que el resume depende del guardado normal de `SaveManager`. No se detectó pérdida de paso en código.

## Cambios aplicados

- Ninguno en código (solo este reporte). No hubo bug real confirmado dentro de los 3 archivos permitidos que justificara cambio seguro.

## Limitación

- No se ejecutó Unity ni pruebas runtime (prohibido por instrucción). Verificación estática por lectura de código y grep de disparadores/usos.
