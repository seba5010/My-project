# Mecánicas Complementarias - Implementación F6 (Continuación)

**Fecha:** 2026-10-19  
**Sub-agente:** F6-continuación  
**Repositorio:** D:\escritorio\My project  
**Branch:** main (sin commit/push)

---

## Resumen

Implementación completa de las 3 mecánicas complementarias del sistema Villa del Chef:

1. **RegularCustomerService** - Servicio de clientes habituales con perfiles persistentes y variantes de diálogo anti-repeat (R1-R9)
2. **ChefSpecialService** - Servicio del "Especial del Chef" con selección de receta, auto-highlights por franja horaria y limpieza al cerrar turno
3. **MiseEnPlacePlanner** - Planificador de mise en place para preparación anticipada con ejecución delegada al ayudante

---

## Archivos Creados/Modificados

### Nuevos Archivos (ya existían, completados e integrados)
- `Assets/_Projet/Scripts/Customers/RegularCustomerService.cs` - Singleton con perfiles persistentes, variantes de diálogo R1-R9 por arquetipo/momento
- `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs` - Singleton con estado `ChefSpecialState`, selección validada, auto-highlights (1-3)
- `Assets/_Projet/Scripts/Cooking/MiseEnPlacePlanner.cs` - Singleton con `PrepPlan`/`PreparableStage`, generación por turno, ejecución secuencial

### Archivos Modificados

#### 1. `Assets/_Projet/Scripts/Save/SaveData.cs`
- Añadido `using VillaDelChef.Restaurant; using VillaDelChef.Cooking; using VillaDelChef.Customers;`
- Añadido campo `chefSpecialState` (tipo `ChefSpecialState`)
- Añadido campo `miseEnPlacePlan` (tipo `PrepPlan`)
- Campo `regularCustomers` ahora usa `VillaDelChef.Customers.RegularCustomerProfile` (eliminado duplicado local)

#### 2. `Assets/_Projet/Scripts/Save/SaveManager.cs`
- `CURRENT_SAVE_VERSION` actualizado a **9**
- `NormalizeCollections()` inicializa `chefSpecialState`, `miseEnPlacePlan`, `regularCustomers`
- `MigrateSaveIfNeeded()`: migración v8→v9 para nuevos campos

#### 3. `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- En `Setup()`: integración `RegularCustomerService.ShouldRecognizeProfile()` → log de cliente reconocido
- En `OrderAndEatRoutine()`: diálogo de introducción para clientes habituales (`DialogueMoment.Introduction`)
- En bucle `WaitingForFood`: diálogos de preparación en umbrales 60%/30%/10% (`DialogueMoment.Preparation60/30/10`)
- En `Paying` (éxito): diálogo de éxito (`DialogueMoment.Success`)
- En timeout de paciencia (fallo): diálogo de fallo (`DialogueMoment.Failure`)
- Todos usan `RegularCustomerService.GetDialogueVariant(archetype, moment, profile)` con anti-repeat R1-R9

#### 4. `Assets/_Projet/Scripts/Restaurant/Table.cs`
- **Ya implementado en F3**: `DinerOrderInfo.episodeOrderId` guardado en `RegisterDinerOrder()`
- Verificado: líneas 313, 328, 339

#### 5. `Assets/_Projet/Scripts/Workers/WorkerController.cs`
- Añadido `using VillaDelChef.Inventory;`
- En `CheckForWork()`: **PRIORITY 0** - `MiseEnPlacePlanner.Instance.IsExecuting` → `TryExecuteNextMiseEnPlaceStage()`
- Nuevos métodos privados:
  - `TryExecuteNextMiseEnPlaceStage()` - busca siguiente etapa pendiente y la ejecuta
  - `TryObtainMissingIngredientsForMiseEnPlace()` - usa `WorkerProductionPlanner`
  - `ExecuteMiseEnPlaceCookingStage()` / `ExecuteMiseEnPlaceCraftingStage()` - delegan a actor
  - `FindFreeStationForRecipe()` / `FindFreeApplianceForCraft()` - utilidades de búsqueda

#### 6. `Assets/_Projet/Scripts/Cooking/MiseEnPlacePlanner.cs` (correcciones)
- Añadido `using System.Linq;` para `.Sum()`
- `FindCraftRecipeForOutput()` hecho **public** para acceso desde `WorkerController`
- `StationType.Crafting` → `StationType.MesaPreparacion`
- `WorkerManager.HasActiveWorker` → `WorkerManager.Instance.activeWorkers.Count > 0`
- `WorkerManager.ActiveWorker` → `WorkerManager.Instance.activeWorkers[0]`
- `worker.KitchenActor` → `worker.GetComponent<KitchenActor>()`
- `worker.WorkerID` → `worker.workerData?.workerID`
- Variable `mastery` → `RecipeMasteryManager.Instance` en `GetTargetRecipesForShift`
- Corregido `yield return StartCoroutine(...)` assignment → pattern secuencial

#### 7. `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs` (correcciones)
- Añadido `using VillaDelChef.Cooking;` para `CookingStation` y `StationState`

#### 8. `Assets/_Projet/Scripts/Customers/RegularCustomerService.cs` (correcciones)
- Añadido `using VillaDelChef.Managers;` para `WorldClockManager`
- Añadido `using VillaDelChef.Save;` para `SaveData`
- `Random.value` → `UnityEngine.Random.value`
- `Random.Range` → `UnityEngine.Random.Range`
- Callbacks `OnSaveGame`/`OnLoadGame` usan `VillaDelChef.Customers.RegularCustomerProfile`

#### 9. `Assembly-CSharp.csproj`
- Añadidos `Compile Include` para:
  - `RegularCustomerService.cs`
  - `ChefSpecialService.cs`
  - `MiseEnPlacePlanner.cs`

---

## Validación

```bash
dotnet build Assembly-CSharp.csproj --no-restore
# Resultado: 0 errores, 3 warnings (campos _hydrated no usados, variable interval no usada)

dotnet build Assembly-CSharp-Editor.csproj --no-restore
# Resultado: 0 errores, 0 warnings
```

---

## Detalles de Integración

### RegularCustomerService ↔ CustomerController
- Cliente reconocido: `visitCount >= 2` (`IsRecognized`)
- Variantes de diálogo por `(CustomerArchetype, DialogueMoment)` con pool de 9 (R1-R9)
- Anti-repeat: `profile.unlockedDialogueVariants` trackea usadas, resetea al agotar
- Momentos cubiertos: `Introduction`, `Preparation60/30/10`, `Success`, `Failure`, `Recovery`

### ChefSpecialService ↔ SaveSystem
- `ChefSpecialState` serializado en `SaveData.chefSpecialState`
- Migración v9 inicializa estado vacío
- Limpieza automática en `RestaurantOperatingManager.OnOperatingStateChanged(false)`
- Auto-highlights se refrescan en `OnMealIntervalChanged` y apertura de restaurante

### MiseEnPlacePlanner ↔ WorkerController
- Plan generado vía `GeneratePlanForCurrentShift()` o `GeneratePlan(start, end)`
- Ejecución iniciada por UI (`ExecutePlan(worker)`) → `IsExecuting = true`
- `WorkerController.CheckForWork()` prioridad 0 ejecuta `TryExecuteNextMiseEnPlaceStage()`
- Etapas `PreparableStage` pueden ser:
  - **Cocción** (`sourceRecipe != null`): usa `CookingStation` + `KitchenActor.RequestCook()`
  - **Crafting** (`sourceRecipe == null`): usa `ApplianceWorkstation` + `KitchenActor.RequestAppliance()`
- Respeta ingredientes, estaciones, capacidad mostrador, tiempos reales

---

## Pruebas Recomendadas (Post-Implementación)

1. **RegularCustomerService**
   - Cliente visita 2+ veces → diálogo de introducción cambia (R1-R9, no repetido)
   - Espera 60/30/10% paciencia → variante de preparación distinta
   - Servicio exitoso → variante de éxito; timeout → variante de fallo
   - Verificar persistencia en `villadelchef_save.json` → `regularCustomers`

2. **ChefSpecialService**
   - Seleccionar receta como especial → válida solo día actual
   - Cerrar restaurante → especial limpiado
   - Cambiar franja horaria → auto-highlights actualizados (1-3 recetas)
   - Verificar `chefSpecialState` en save

3. **MiseEnPlacePlanner**
   - Generar plan turno → muestra etapas, ingredientes, faltantes
   - Ejecutar con ayudante → tareas encoladas, ingredientes consumidos, outputs en inventario
   - Cancelar plan → limpieza estado
   - Verificar `miseEnPlacePlan` en save (no persistente entre sesiones, solo turno)

---

## Notas Técnicas

- **No commit/push** realizado según instrucciones
- **No validaciones Play Mode** realizadas
- Código listo para testing en Unity Editor
- Arquitectura sigue patrones existentes: singletons `DontDestroyOnLoad`, eventos `GameEvents`, callbacks `SaveManager.OnSaveGame/OnLoadGame`
- Compatibilidad con sistema de episodios narrativos (`StoryEpisodeService`) mantenida
- Tipos serializables (`[Serializable]`) para persistencia JSON