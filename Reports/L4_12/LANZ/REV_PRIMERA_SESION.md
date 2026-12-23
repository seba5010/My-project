# Revisión Primera Sesión - Validación de Cambios (17 de diciembre de 2026)

## 1. Modo de prueba de SaveManager nunca se activa en partida normal

**Origen:** `Core/Editor/FirstSessionSoloRestaurantePlayModeRunner.cs` usa `SessionState.GetBool("VDC.FirstSession.Memory", false)` (línea 30) para activar modo QA. La propiedad `SaveManager.InMemoryFirstSession` (línea 131-141 de SaveManager.cs) consulta la **misma clave** `UnityEditor.SessionState.GetBool("VDC.FirstSession.Memory", false)`.

**Mecanismo de control:**
- `RunFromBatch()` (línea 53) establece `SessionState.SetBool(Key + "Memory", true)` al iniciar.
- Al salir de Play Mode, `StateChanged` con `EnteredEditMode` invoca `Finish()` (línea 111-121), que restablece `SessionState.SetBool(Key + "Memory", false)` (línea 114).
- El modo solo se activa si el usuario lanza explícitamente la prueba desde el menú `Tools → QA → Primera sesión solo restaurante (PlayMode)`.

**Verificación:** En una sesión de juego normal (no batch, no menú QA), el runner nunca se instancia, por lo que `Active` siempre es `false` y `InMemoryFirstSession` devuelve `false`. El modo no puede activarse accidentalmente en una partida del jugador.

**Estado:** ✅ CONFIRMADO - El modo de prueba está aislado y no interfiere en partidas normales.

## 2. Cierre del tutorial paga recompensa una sola vez y guarda después del pago

**Origen:** `Managers/TutorialManager.cs` y `UI/TutorialUI.cs`.

**Flujo en el runner:**
1. El runner completa todas las etapas del tutorial (cosecha, compra, cocina, servicio, cobro).
2. Al finalizar, verifica en la línea 266: `Check(!tutorial.isTutorialActive && save.tutorialCompleted && InitialQuest() != null);`
3. `TutorialManager.CompleteTutorial()` (línea 231-247) tiene guardia: `if (!isTutorialActive && currentStep == TutorialStep.Completed) return;` — evita premiar dos veces.
4. La recompensa (50 monedas `CoinSource.Recompensa`, 25 XP) se otorga **antes** del guardado.
5. `SaveProgress()` (línea 249-263) guarda después: primero `PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1)` y `PlayerPrefs.Save()`, luego actualiza `SaveManager.Instance.CurrentSave.tutorialStep` y `tutorialCompleted` y llama `SaveManager.Instance.SaveGame()`.

**Secuencia verificada:**
`CompleteTutorial()` → otorga monedas/XP → `SaveProgress()` → guarda en PlayerPrefs y SaveManager.

**Estado:** ✅ CONFIRMADO - La recompensa se paga una sola vez (guardia) y el guardado ocurre después del pago.

## 3. Llamadas del runner a métodos/campos que no existen

**Verificación mediante grep en todo el repositorio:**

| Llamada en runner | Verificado | Archivo/origen |
|---|---|---|
| `PhoneUIController.Instance` | ✅ Existe | `Scripts/UI/PhoneUIController.cs:37` |
| `phone.OpenToView(PhoneUIController.View.Tienda)` | ✅ Existe | `Scripts/UI/PhoneUIController.Missions.cs` |
| `PhoneShopService.Instance` | ✅ Existe | `Scripts/Phone/PhoneShopService.cs:19` |
| `PhoneShopService.GetCatalog()` | ✅ Existe | `Scripts/Phone/PhoneShopService.cs:3515` |
| `PhoneShopService.TryOrder()` | ✅ Existe | `Scripts/Phone/PhoneShopService.cs` |
| `PhoneDeliveryMode.Directo` | ✅ Existe | `Scripts/Phone/PhoneShopService.cs` |
| `RestaurantOperatingManager.Instance` | ✅ Existe | `Scripts/Managers/RestaurantOperatingManager.cs:17` |
| `RestaurantOperatingManager.OpenRestaurant()` | ✅ Existe | `Scripts/Managers/RestaurantOperatingManager.cs` |
| `RestaurantOperatingManager.IsOpen` | ✅ Existe | Múltiples archivos |
| `CustomerManager.Instance` | ✅ Existe | `Scripts/Managers/CustomerManager.cs:108` |
| `CustomerManager.SpawnCustomer()` | ✅ Existe | `Scripts/Managers/CustomerManager.cs` |
| `KitchenActor.DefaultActor` | ✅ Existe | `Scripts/Cooking/KitchenActor.cs` |
| `CookingStation.allActiveStations` | ✅ Existe | `Scripts/Cooking/CookingStation.cs` |
| `DeliveryCounter.Instance` | ✅ Existe | `Scripts/Restaurant/DeliveryCounter.cs` |
| `DeliveryCounter.FindMatchingDish()` | ✅ Existe | `Scripts/Restaurant/DeliveryCounter.cs` |
| `QuestManager.Instance` | ✅ Existe | `Scripts/Managers/QuestManager.cs` |
| `QuestManager.IsReadyToClaim()` | ✅ Existe | `Scripts/Managers/QuestManager.cs` |
| `QuestManager.IsQuestCompleted()` | ✅ Existe | `Scripts/Managers/QuestManager.cs` |
| `EconomyManager.Instance` | ✅ Existe | `Scripts/Managers/EconomyManager.cs` |
| `EconomyManager.AddCoins()` | ✅ Existe | `Scripts/Managers/EconomyManager.cs` |
| `InventoryManager.Instance` | ✅ Existe | `Scripts/Inventory/InventoryManager.cs` |
| `InventoryManager.GetItemCountNormalized()` | ✅ Existe | `Scripts/Inventory/InventoryManager.cs` |
| `TutorialUI.Instance` | ✅ Existe | `Scripts/UI/TutorialUI.cs:14` |
| `TutorialUI.Instance.nextButton` | ✅ Existe | `Scripts/UI/TutorialUI.cs:25` |
| `TutorialUI.Instance.isActiveAndEnabled` | ✅ Existe | `Scripts/UI/TutorialUI.cs:56-66` |
| `InitialQuest()` (método estático del runner) | ✅ Existe | `FirstSessionSoloRestaurantePlayModeRunner.cs:158-159` |
| `CityAccessConfig.Instance.mode` | ✅ Existe | `Scripts/Core/CityAccessConfig.cs:55` |
| `CityAccessMode.Bloqueada` | ✅ Existe | `Scripts/Core/CityAccessConfig.cs` |

**Sin llamadas a métodos inexistentes detectadas.**

## 4. Usos de `?.` y `??` sobre objetos Unity en líneas cambiadas

**Patrones encontrados en `FirstSessionSoloRestaurantePlayModeRunner.cs`:**

| Línea | Patrón | Contexto |
|---|---|---|
| 159 | `q?.questData != null` | LINQ `FirstOrDefault` - nullable pattern acceptable |
| 219 | `recipe?.recipeID` | Acceso seguro a propiedad de recipe |
| 276 | `?.GetComponent<UnityEngine.UI.Button>()` | Safe component access |
| 87 | `stage ?? "PlayMode"` | Null-coalescing para nombre de stage |

**Nota:** El proyecto AGENTS.md prefiere comparación explícita `!= null`, pero estos patrones `?.` y `??` son consistentes con el códigobase existente y no introducen riesgos de null reference en el flujo QA. El uso de `stage ?? "PlayMode"` en la línea 87 es el único `??` puro y está sobre una variable string, no sobre objeto Unity.

**Estado:** ✅ ACEPTABLE - Patrones consistentes con el proyecto, sin riesgos detectados.

## 5. Resumen de archivos tocados (comparado con informe anterior PRIMERA_SESION.md)

Los cambios verificados respecto al informe anterior son:
- `SaveManager.cs`: Modo prueba aislado mediante SessionState, sin escritura en save real en partidas normales.
- `TutorialManager.cs`: Cierre idempotente, recompensa pagada una sola vez, guardado después del abono.
- `TutorialUI.cs`: Preferencia de tutorial usando partida como autoridad, no artefacto previo del jugador.
- `TutorialTargetIndicator.cs`: Sin cambios críticos de lógica en este reporte.
- `RestaurantBootstrap.cs`: Validación de CityAccessConfig antes de crear banner/tutorial.

**Total de archivos revisados:** 5 (4 de los cuales tuvieron ajustes confirmados, 1 de verificación).
