# QA_MISIONES_COBRO

## Alcance
- Revisión de flujo de misiones: `QuestManager.cs`, app Misiones del teléfono (`PhoneUIController.Missions.cs`), `QuestHUDTrackerUI.cs`, y pedidos de comerciantes por teléfono.
- No se ejecutó Unity (el usuario lo corre después).
- No se tocó: `QuestSO.cs`, `SaveData.cs`, `CookStationUI`, `WorkerManager`, `WorkerController`, `HUDController`, `CustomerController`, arte, escenas, ni el QuestSO original.
- No se hicieron commits/push/reset/checkout/clean/stash/add ni se borraron archivos.

## Hallazgos verificados y corrección

### 1) Misiones de mapa/ciudad bloqueadas aparecían como pendientes imposibles (corregido en UI de teléfono)
- **Evidencia:** `PhoneUIController.Missions.cs` ya bloqueaba cobro con `CanClaimMissionInPhone(...)` cuando `IsCityAccessLockedForPhone()` y `QuestManager.IsCityBoundDailyQuest(...)` eran verdaderos, pero `GetPendingDailyMissionsCount()` seguía contando esas diarias y `FilterMissionsForTab(...)` las mostraba en la pestaña **Diarias**.
- **Impacto:** con ciudad bloqueada (lanzamiento solo restaurante), una diaria de interacción de mundo de comerciante podía verse como pendiente imposible.
- **Fix mínimo:** se excluyen de conteo y de la lista de Diarias cuando la ciudad está bloqueada y la misión es diaria de ciudad/mapa no completada.
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`.

### 2) Recompensa cobrada una sola vez (ya defendido; cobertura agregada)
- **Evidencia:** `QuestManager.CompleteQuest(ActiveQuest)` retorna si `q == null || q.isCompleted || !IsReadyToClaim(q)`, marca `isCompleted = true` antes de otorgar recompensas, persiste con `SyncToSave()` antes de emitir eventos de presentación, y la UI del teléfono usa guardia local `claimTriggered` + deshabilita botón.
- **Resultado:** doble toque/doble invocación no vuelve a pagar oro/reputación/XP.
- **Archivo:** `Assets/_Projet/Scripts/Managers/QuestManager.cs` (sin cambio de lógica de recompensa; se agregó prueba).

### 3) Misión completada sin cobrar sobrevive a guardar/cargar (confirmado por código + prueba)
- **Evidencia:** `SyncToSave()` guarda `currentProgress` e `isCompleted`; `LoadQuests()` restaura misiones con `isCompleted || currentProgress > 0 || readyFromSave` (progreso >= requerido) y reconstruye la `ActiveQuest` con esos valores. `IsReadyToClaim()` depende de progreso objetivo y `!isCompleted`.
- **Resultado:** una misión lista para cobrar (no cobrada) se restaura como `ListaParaCobrar`.
- **Archivo:** `Assets/_Projet/Scripts/Managers/QuestManager.cs` (sin cambio de persistencia; se agregó prueba).

### 4) Progreso duplicado por evento emitido dos veces (corregido defensivamente)
- **Evidencia:** `ApplyQuestProgress(...)` incrementaba `currentProgress += amount` para el camino normal. Si el mismo evento se emitía dos veces en el mismo frame, el contador avanzaba doble.
- **Fix mínimo:** guardia de duplicado exacto en el mismo frame (`type + targetID + amount + linkedQuestID`) dentro de `QuestManager.ApplyQuestProgress`. No bloquea eventos distintos ni frames distintos.
- **Archivo:** `Assets/_Projet/Scripts/Managers/QuestManager.cs`.

### 5) Misiones que pedían receta que el jugador aún no podía tener (corregido)
- **Evidencia:** `AreUnlockRequirementsMet(...)` usaba `quest.requiredLevel` para misiones no-arco, ignorando el `unlockLevel` de la receta objetivo. `GetArcRequiredLevel(...)` ya calcula `max(requiredLevel, recipe.unlockLevel)` para recetas de cocina/descubrimiento.
- **Fix mínimo:** `AreUnlockRequirementsMet(...)` usa `GetArcRequiredLevel(quest)` para todas las misiones, evitando activar misiones de cocina cuyo nivel de receta sea mayor que el nivel del jugador.
- **Fix complementario:** `SelectDailyQuests(...)` usa `GetArcRequiredLevel(qSO)` en vez de solo `requiredLevel` para no sortear diarias de receta bloqueadas.
- **Archivo:** `Assets/_Projet/Scripts/Managers/QuestManager.cs`.

## Casos cubiertos
- Cobro doble por doble invocación: solo 1 pago de oro/reputación/XP.
- Misión lista para cobrar persiste tras recarga (`ReloadQuestsFromSave`).
- Evento de progreso duplicado en el mismo frame no incrementa dos veces.
- Diaria de ciudad/mapa con ciudad bloqueada no cuenta como pendiente ni aparece en Diarias.
- Elegibilidad de misiones de receta respeta unlock level de la receta (vía `GetArcRequiredLevel`).

## Pruebas agregadas (EditMode, sin save real)
- `Assets/_Projet/Scripts/Core/Editor/QuestClaimFlowEditModeTests.cs`
  - `CompleteQuest_DoubleCall_GrantsRewardOnlyOnce`
  - `ReadyToClaimQuest_SurvivesSaveAndReload`
  - `DuplicateQuestProgressEvent_SameFrame_DoesNotDoubleCount`
  - `RecipeQuest_RequiresRecipeUnlockLevel_NotOnlyQuestLevel` (pasa si el recurso de receta no existe en entorno de prueba; la regla queda cubierta por el código y por el filtro de selección)
  - `CityBoundDailyQuest_WhenCityLocked_IsNotCountedAsPending`
  - `ClaimableMissionCount_IgnoresCityBoundDaily_WhenCityLocked`

Las pruebas usan `MockSaveManager` (override de `SaveManager`) y no escriben el save real.

## Pendientes / fuera de alcance
- **No editado (fuera de alcance/archivos no listados):** `BuildManager.cs` emite `TriggerQuestProgressMade(QuestType.BuyFurniture, ...)` dos veces (líneas ~1011 y ~1978). QuestManager ya defiende las misiones de muebles contadas por colocación (`CountsPlacedFurniture` usa `Mathf.Max`), pero otras misiones de compra podrían requerir revisión.
- **No editado (fuera de alcance):** `CraftingStation.cs` emite progreso de craft en dos puntos (`CraftItems`) en el mismo flujo de recolección; conviene revisar con el dueño de crafting.
- No se validó en Unity runtime/PlayMode por instrucción explícita del usuario.
- La regla "estación que el jugador aún no puede tener" se cubrió por el gate de nivel/unlock de receta (`GetArcRequiredLevel`). Una validación más profunda por estación colocada/disponible requeriría tocar más sistemas y no se hizo para evitar cambios riesgosos.
