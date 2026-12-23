# REV_CRUZADO_CODEX · Revisión Cruzada de Cambios de Codex

**Fecha:** 2026-12-22  
**Revisor:** Antigravity (Gemini Hydrogen Medium)  
**Alcance revisado:**
1. `Reports/L4_12/AGY/REV_LOOP_SERVICIO.md` (secciones *Cuatro correcciones* y *FIX_LOOP2*: `CraftingManager`, `RecipeManager`, `CustomerController`, `OrderBoardService`, `DeliveryCounter`, `PhoneShopService`, y `ServiceLoopEditModeTests`).
2. `Reports/L4_12/AGY/FIX_CIUDAD_BLOQUEADA.md` (`SaveManager.GetTargetGameplayScene`, `ShopTransitionManager`, `RestaurantExitDoorTrigger`, y `CiudadBloqueadaEditModeTests`).
3. `Reports/L4_12/AGY/REV_RENDIMIENTO_MOVIL.md` (sección *REND_COCINA*).

**Restricciones respetadas:** No se ejecutó Unity, no se usaron comandos destructivos de `git`, no se modificaron `Scripts/Workers/`, `WorkerManager.cs`, `Scripts/Phone/`, `MobileTouchControlsUI.cs`, `SaveData`, fórmulas, escenas ni arte.

---

## Resultado de Compilación (Roslyn .NET 10.0.401 / C# 9)

Compilado con los archivos de respuesta en `Temp/RevCruzado1222/`:

| Ensamblado | Errores | Advertencias | Log |
| --- | ---: | ---: | --- |
| `Assembly-CSharp.dll` | 0 | 78 | `Temp/RevCruzado1222/Assembly-CSharp.log` |
| `Assembly-CSharp-Editor.dll` | 0 | 0 | `Temp/RevCruzado1222/Assembly-CSharp-Editor.log` |

---

## 1. `REV_LOOP_SERVICIO` y `FIX_LOOP2`

| Cambio | Archivo y línea | Veredicto | Análisis crítico |
| --- | --- | --- | --- |
| Recuperación de preparaciones de `MesaAmasado` al cargar | `Managers/CraftingManager.cs:216-225`, `Cooking/ApplianceWorkstation.cs:186-195` | **OK** | `IsTablePreparation(prep)` valida `null`, `StationType.MesaPreparacion`, `outputIngredient != null` y `ProductionRecipeValidation.Valid(recipe)`. `prep.recipeID == entry.currentCraftID` evita falsos positivos y `ApplianceWorkstation.Ensure(station).PreparationCraft(prep)` restaura progreso, salida y tiempo offline sin romper `CraftingRecipeSO`. |
| Reconocimiento de `MesaAmasado` para intermedios de `MesaPreparacion` | `Managers/RecipeManager.cs:527-535` | **OK** | Verifica `appliance.isActiveAndEnabled`, `Craft != null`, `Craft.isActiveAndEnabled`, `!Craft.AwaitingSurface` y `stationType == CraftingStationType.MesaAmasado`. Coincide con `ApplianceWorkstation.IsTablePreparation` y pasa la prueba `KneadingTableEnablesPapayaChainWithStove`. |
| Filtrado por `IsSafeToServe` en mostrador y preferencias | `Managers/RecipeManager.cs:380-408`, `Customers/CustomerController.cs:2291-2306,2360` | **OK** | `IsReadyForOrder` exige `isCooked && !isReserved && recipeData != null && !string.IsNullOrEmpty(recipeData.recipeID) && dish.IsSafeToServe()`. Impide ofertar platos vencidos si no existe estación alternativa; coherente con `DeliveryCounter.FindMatchingDish` y `CustomerController`. |
| Registro de comanda y evento antes del diálogo / entrega rápida | `Customers/CustomerController.cs:2613-2660`, `UI/OrderBoardService.cs:147-187,356-380` | **OK** | `ConfirmOrderTaken` registra la orden en la mesa, inicializa `maxPatience`/`currentPatience` y llama a `PublishOrderEventOnce()`. `OnCustomerServedHandler` filtra por `customerSessionId` y estado distinto de `Delivered`/`Cancelled`, evitando resultados duplicados. |
| Conservación de excedentes en mostrador sin retirar platos de otras mesas | `Restaurant/DeliveryCounter.cs:73-137`, `Customers/CustomerController.cs:1659-1670` | **OK** | `CustomerController` remueve su comanda de la mesa antes de llamar `StoreUnclaimedDishesForRecipe`. `GetSurplusDishes` cuenta pedidos activos no servidos ni reservados en `WaitingForFood` (`CountPendingServings`) y solo entrega el excedente a `PreservationManager.StorePreparedDish`, iterando sobre una lista copia para no mutar `readyDishes` durante el `foreach`. |
| Caché de compatibilidad musical por género y preferencias | `Customers/CustomerController.cs:420-447,1124,1187,1250` | **OK** | `MatchesMusicPreferences` compara referencia del arreglo `preferredMusicGenres` y `lastMusicGenre` antes de llamar `MusicTasteTipPolicy.IsGenreCompatible`. `musicListeningSeconds` se reinicia en los 3 caminos de setup/pool. |
| Evitar lectura de `recipeNameText.text` cuando está oculto | `Customers/CustomerController.cs:678-693,834` | **OK** | `VisibleRecipeText` retorna `null` si `!recipeNameVisibleInBubble || recipeNameText == null`, evitando lecturas y comparaciones innecesarias por frame. |
| Entrega fresca de `ing_cebolla` e `ing_choclo` en tienda del teléfono | `Phone/PhoneShopService.cs:36-42,213-224,309,440,597` | **OK** | `FreshDeliveryIngredientIDs` incluye `"ing_cebolla"`, `"ing_choclo"`, `"ing_lettuce"` e `"ing_zapallo"`. Tanto `TryOrder` como `ExecuteCheckoutCart` y `TryClaim` entregan el ID base esperado por `craft_cebolla_picada` y `craft_choclo_pastelera`, sin cobros ni entregas duplicadas. (No se modificó `Scripts/Phone/`). |

---

## 2. `FIX_CIUDAD_BLOQUEADA`

| Cambio | Archivo y línea | Veredicto | Análisis crítico |
| --- | --- | --- | --- |
| Redirección segura a `02_Restaurant` al continuar con ciudad bloqueada | `Save/SaveManager.cs:1228-1248` | **OK** | Si `started && IsNonRestaurantGameplayScene(scene) && !CityAccessConfig.IsCityAccessAllowed(out _)`, fija `PendingInteriorEntry = true` y retorna `"02_Restaurant"` sin mutar `SaveData` ni requerir `prologueCompleted`. Al abrir la ciudad, `redirect` pasa a `false` y limpia `PendingInteriorEntry`. |
| Consumo único de entrada interior y descarte de retorno obsoleto | `NPC/ShopTransitionManager.cs:156,284-314,490-507` | **OK** | `ConsumePendingSpawnPosition` consume `PendingInteriorEntry` una sola vez, limpia `HasReturnPosition` y retorna `DefaultRestaurantInteriorSpawn` `(0, 3, 0)` sin borrar la posición exterior guardada en `SaveData`. `ResetTransitionStateForTests` limpia toda la bandera y `PlayerPrefs`. |
| Aviso de bloqueo sin duplicación de canvas | `NPC/ShopTransitionManager.cs:321-359` | **OK** | Usa `FloatingTextManager.Instance` cuando está disponible o crea un único `CityAccessWarning` temporal (`if (accessWarning != null) return;`) destruido a los `2f` s. |
| Compuertas en transiciones directas | `NPC/ShopTransitionManager.cs:365-445` | **OK** | `EnterShop`, `ExitShop` (cuando no retorna a `02_Restaurant`) y `ExitRestaurantToVicuna` validan `CanEnterUrbanScene` antes de modificar estado o cargar escena. |
| Puerta de salida del restaurante | `NPC/RestaurantExitDoorTrigger.cs:112-160` | **OK** | Valida `IsTransitioning`, `IsCityAccessAllowed` y `SceneAvailability.CanLoad` antes de guardar o liberar clientes. Usa `ShopTransitionManager.ShowAccessWarning` si falta `FloatingTextManager` y corrige la tilde en `"Próximamente"`. |

---

## 3. `REND_COCINA`

| Cambio | Archivo y línea | Veredicto | Análisis crítico |
| --- | --- | --- | --- |
| Caché de `SpriteRenderer` en `CookingFX` | `Cooking/CookingStation.cs:47,135,203-205` | **OK** | Verifica `cookingFXRenderer == null || cookingFXRenderer.gameObject != cookingFX` y resuelve con `TryGetComponent`, manejando recreación o destrucción sin `GetComponent` por frame. |
| Caché de adaptador en `MicrowaveStation` | `Cooking/MicrowaveStation.cs:34-38,53` | **OK** | Obtiene `adapter` en `Awake` y usa `if (adapter == null && !TryGetComponent(out adapter)) return;` en `LateUpdate`. |
| Listas predeterminadas de solo lectura y previsualización cacheada | `Cooking/KitchenEquipment.cs:34-40,49-54,67`, `Cooking/ApplianceWorkstation.cs:242-243` | **OK** | `ReadRequired` cachea listas por `ProductionAction` sin alterar `Required` mutable. `Preview` valida `cached != null` para regenerar si el `ScriptableObject` fue destruido. |
| Caché de actor, prompt, utensilio y predicado de perímetro | `Cooking/KitchenActor.cs:24-40,455-460,515-525,696-715` | **OK** | `DefaultActor` valida `playerActor.gameObject == chef.gameObject`. `AtInteractionPoint` valida que `target` ocupe su celda y verifica el perímetro ortogonal exacto (o `start == end` para `1x1` transitable), evitando `GridPathfinding.FindPath` en el caso común. |
| Evitar `ToLowerInvariant` en claves canónicas de milagros | `Managers/MiracleManager.cs:263-265` | **OK** | Atajo sin allocaciones para `"cookspeed"`, `"patiencedecay"` y `"movespeed"`, manteniendo compatibilidad para entradas externas. |
| Caché de etiqueta de actor y `Canvas`/`CanvasScaler` | `UI/CookStationUI.cs:41,431-441,478-485` | **OK** | Solo reformatea `actorLabel` cuando cambian `role` o `status`, e inicializa `actorLabel == null` para garantizar la primera asignación. |
| Caché de textos de pasos, gracia, destino y segundos | `UI/KitchenStationView.cs:37-43,149-150,201-273` | **OK** | `lastSeconds = -1` y `lastGrace = -1` aseguran el primer formateo incluso en `0`. `rootCanvas` se cachea en `Build()`. |
| Caché de reloj, monedas y estrellas en teléfono | `UI/PhoneUIController.cs:70-73,562-580,610-626` | **OK** | `clockLabel`, `coinsLabel` y `starsLabel` inician en `null`, garantizando la primera actualización incluso con `0` monedas o `0.0` estrellas. |
| Caché de `Canvas` en modal de maestría | `UI/RecipeMasteryUI.cs:103-113,125-128,171-186` | **OK** | Verifica `layoutCanvas == null || root != layoutRoot || root.parent != layoutParent || layoutCanvas.renderMode != RenderMode.ScreenSpaceOverlay || !root.IsChildOf(layoutCanvas.transform)` antes de ejecutar `EnsureCanvasIntegrity()`. |
| Caché de `CanvasGroup` y orden condicional en menú principal | `UI/MainMenu/AmbientCharacterActor.cs:35-43`, `UI/MainMenu/AmbientCharacterSpawner.cs:331,387-418` | **OK** | `VisibilityGroup` cachea `CanvasGroup`; `RefreshPresentation` solo ordena si detecta inversión de profundidad y solo actualiza `alpha` o `SetSiblingIndex` cuando cambian. |
| Caché de mesas y botón de tienda en tutorial | `UI/TutorialTargetIndicator.cs:109,141-146,234-263` | **OK** | Usa `OrderedTableCache` basado en `Table.ActiveTables` y cachea `shopTileCache` verificando `activeInHierarchy` e `IsChildOf(tab.parent)`. |
| Reutilización de hasta 5 fichas de comandas y `OrderedTableCache` | `UI/TableOrderNotesUI.cs:42,260-336,478-513,578-607` | **OK** | `lastCount = -1` asegura el título inicial. `BindSlip` actualiza `slip.table` y `slip.number`, por lo que el listener de clic apunta siempre a la mesa vigente. `OrderedTableCache` detecta cambios en `Table.ActiveTables` o mesas inactivas/destruidas manteniendo el orden original. |
| Evitar reconstrucción de jerarquía fuera de frenesí | `UI/FrenzyUI.cs:287-305` | **OK** | Retorna temprano cuando `!FrenzyManager.IsFrenzyActive`, limpiando banner/alerta si existían. |
| Calificación explícita `UnityEngine.Object` | `Managers/ExpansionManager.cs:320` | **OK** | Resuelve ambigüedad `CS0104` sin alterar comportamiento. |

---

## Conclusión

No se detectaron regresiones, `NullReferenceException` potenciales, cachés obsoletos, cobros o entregas duplicadas, ni cambios fuera de alcance en los cambios revisados de Codex. La compilación completa con Roslyn (`Assembly-CSharp` y `Assembly-CSharp-Editor`) finalizó con **0 errores**. Queda pendiente únicamente la ejecución en Unity Test Runner de las suites EditMode (`ServiceLoopEditModeTests` y `CiudadBloqueadaEditModeTests`) cuando se habilite Unity.
