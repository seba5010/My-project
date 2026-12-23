# REV_EVENTOS_R34 — Revisión R34 / fugas y doble suscripción de eventos estáticos

Fecha: 2026-12-22  
Alcance auditado: `Assets/_Projet/Scripts/Core/GameEvents.cs` y suscriptores de eventos estáticos en `Assets/_Projet/Scripts` (excluidos `Narrative/`, `Save/`, `Phone/`).  
Restricciones respetadas: sin ejecución de Unity, sin git, sin borrados, sin installs, sin cambios de arte/escenas/QuestSO originales/SaveData/fórmulas. No se cambiaron firmas de eventos.

## 1) GameEvents.cs (R34)

**Resultado: ya cumplía R34. Sin cambios.**

- `Assets/_Projet/Scripts/Core/GameEvents.cs:9-26` — `SafeInvoke<T>` despacha por `GetInvocationList()`, omite delegates nulos, omite targets `UnityEngine.Object` destruidos (`target is UnityEngine.Object unityTarget && unityTarget == null`) y encapsula cada delegate en `try/catch` individual.
- `Assets/_Projet/Scripts/Core/GameEvents.cs:29-53` — `SafeInvokeNoArgs` aplica el mismo patrón para `Action`.
- `Assets/_Projet/Scripts/Core/GameEvents.cs:55-407` — los eventos públicos disparan mediante `SafeInvoke`/`SafeInvokeNoArgs`; no se encontraron invocaciones directas inseguras `?.Invoke(...)` sobre eventos multicast fuera de estos helpers.

Grep de uso de firmas en `Assets/_Projet/Scripts/Core/Editor/`: no aplicaba (no se cambió ninguna firma).

## 2) Hallazgos reales corregidos

### R34-SUB-001 (corregido) — doble suscripción en `TableOrderNotesUI`
- **Archivo:** `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs:72-117`
- **Evidencia:**
  - `Start()` llama `RegisterEvents()` en `:76`.
  - `OnEnable()` llama `RegisterEvents()` en `:82`.
  - `RegisterEvents()` suscribe `OrderBoardService.OnOrdersChanged += HandleOrdersChanged` (`:109`) y `GameEvents.OnOrderTaken += HandleOrderTaken` (`:110`) sin guarda de idempotencia.
  - `OnDisable()`/`OnDestroy()` desuscriben (`:86-96`).
- **Riesgo real:** en la primera activación Unity ejecuta `OnEnable` y luego `Start`; el mismo componente quedaba registrado dos veces para ambos eventos. Eso produce refrescos/handlers duplicados (doble trabajo UI) hasta el siguiente `OnDisable`.
- **Corrección mínima aplicada:** guarda `eventsRegistered` para hacer `RegisterEvents()`/`UnregisterEvents()` idempotentes, sin cambiar firmas ni comportamiento funcional.
  - Campo: `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs:46`
  - Guarda: `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs:110-125`

## 3) Suscriptores auditados sin cambio (balanceados / idempotentes / falso positivo)

Se verificó que cada `+=` de `GameEvents` en alcance tuviera `-=` simétrico o guarda de idempotencia, y que no hubiera doble alta por `Start`+`OnEnable` no protegida.

### Patrón OnEnable/OnDisable balanceado
- `Assets/_Projet/Scripts/Building/Decorations/TuliluffyActionBridge.cs:45-59` (`+=` en `OnEnable`, `-=` en `OnDisable`).
- `Assets/_Projet/Scripts/Discovery/RecipeDiscoveryService.cs:30-31`.
- `Assets/_Projet/Scripts/Discovery/SecretRecipeCache.cs:35-36`.
- `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs:110-124`.
- `Assets/_Projet/Scripts/Environment/NightVariantController.cs:71-79`.
- `Assets/_Projet/Scripts/Environment/TimedLightProp.cs:53-60`.
- `Assets/_Projet/Scripts/Input/CameraController2D.cs:98-107`.
- `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs:89-101`.
- `Assets/_Projet/Scripts/Managers/MiracleManager.cs:88-98`.
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs:111-119` (además de guarda interna en `BindRuntime`).
- `Assets/_Projet/Scripts/NPC/ChefMatiasVendorController.cs:48-56`.
- `Assets/_Projet/Scripts/NPC/VendorBuilding.cs:48-63`.
- `Assets/_Projet/Scripts/NPC/VendorScheduleController.cs:60-72`.
- `Assets/_Projet/Scripts/Restaurant/ExpansionRoomController.cs:39-52`.
- `Assets/_Projet/Scripts/Restaurant/RestaurantExpansionRoom.cs:48-57`.
- `Assets/_Projet/Scripts/Restaurant/RestaurantFacadeStage.cs:39-49`.
- `Assets/_Projet/Scripts/UI/BuildUI.cs:68-78`.
- `Assets/_Projet/Scripts/UI/CookStationUI.cs:70-71`.
- `Assets/_Projet/Scripts/UI/DayNightClockUI.cs:45-58`.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs:291-311` (suscripción en `OnEnable`, baja en `OnDisable`; no está en carpeta `Phone/`).

### Patrón Start/Awake + OnDestroy balanceado
- `Assets/_Projet/Scripts/Cooking/MiseEnPlacePlanner.cs:113-122`.
- `Assets/_Projet/Scripts/Customers/RegularCustomerService.cs:122-130` (`Bind/Unbind` idempotente por flag).
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs:100-122`.
- `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs:63-120` (clase estática; `Initialize` hace `-=` antes de `+=`, idempotente).
- `Assets/_Projet/Scripts/Managers/FarmingManager.cs:44-58`.
- `Assets/_Projet/Scripts/Managers/FrenzyManager.cs:63-72`.
- `Assets/_Projet/Scripts/Managers/QuestManager.cs:181-200`.
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs:86-96`.
- `Assets/_Projet/Scripts/Managers/RestaurantOperatingManager.cs:49-66` (`OnEnable` con `-=`/`+=` y baja en `OnDisable`).
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs:99-167` (guarda `eventsRegistered`).
- `Assets/_Projet/Scripts/Progression/ReputationMilestones.cs:99-107`.
- `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs:77-84`.
- `Assets/_Projet/Scripts/Restaurant/ReviewService.cs:75-86`.
- `Assets/_Projet/Scripts/Restaurant/TableNumberingService.cs:31-38`.
- `Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeService.cs:84-116`.
- `Assets/_Projet/Scripts/UI/CraftingUI.cs:97-104`.
- `Assets/_Projet/Scripts/UI/FrenzyUI.cs:40-61`.
- `Assets/_Projet/Scripts/UI/InventoryUI.cs:68-87`.
- `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs:43-51`.
- `Assets/_Projet/Scripts/UI/MarketUI.cs:61-77`.
- `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:55-73`.
- `Assets/_Projet/Scripts/UI/PreservationUI.cs:47-63`.
- `Assets/_Projet/Scripts/UI/QuestUI.cs:72-83`.
- `Assets/_Projet/Scripts/UI/ServiceRecoveryPresenter.cs:92-195` (guarda `eventsRegistered`).
- `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs:231-291`.
- `Assets/_Projet/Scripts/UI/VendorUI.cs:66-85`.
- `Assets/_Projet/Scripts/Workers/WorkerSupplyMonitor.cs:45-53`.

### Idempotentes / doble registro evitado por guarda
- `Assets/_Projet/Scripts/Managers/AudioManager.cs:381-407` — guarda `eventsRegistered`; desuscribe en `OnDestroy`.
- `Assets/_Projet/Scripts/UI/HUDController.cs:293-346` — `-=` antes de `+=` y baja en `OnDestroy`.
- `Assets/_Projet/Scripts/UI/OrderBoardService.cs:54-91` — guarda `subscribed`; `OnEnable/Initialize` y `OnDisable/Shutdown/OnDestroy` balanceados.
- `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs:74-131` — llamada desde `OnEnable` y `Start`, pero `SubscribeToQuestEvents()` es idempotente (`-=` antes de cada `+=`) y hay baja en `OnDisable/OnDestroy`.

### Falsos positivos / fuera de alcance
- `Assets/_Projet/Scripts/Building/Editor/RevMesasSillasEditModeTests.cs:295` — suscripción de test/editor (no runtime de gameplay); no corregida.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs.radioelqui.bak` y `Assets/_Projet/Scripts/UI/PhoneUIController.cs.radioelqui.bak` — archivos `.bak` fuera de runtime; no corregidos.
- Carpetas excluidas por alcance: `Assets/_Projet/Scripts/Narrative/`, `Assets/_Projet/Scripts/Save/`, `Assets/_Projet/Scripts/Phone/`.

## 4) Pruebas añadidas

- `Assets/_Projet/Scripts/Core/Editor/RevEventosR34EditModeTests.cs`
  - `GameEvents_SafeInvoke_ContinuesAfterSubscriberException`: valida aislamiento por delegado (R34).
  - `GameEvents_SafeInvoke_SkipsDestroyedUnityObjectTarget`: valida salto de targets `UnityEngine.Object` destruidos (R34).
  - `TableOrderNotesUI_RegisterEvents_IsIdempotent_NoDoubleSubscription`: valida que doble registro no duplica handlers y que la baja es idempotente.

## 5) Validación ejecutada

- No se ejecutó Unity ni tests (restricción del encargo).
- Validación estática: inspección de código + greps de suscripciones/desuscripciones en alcance.
- Compilación Unity/EditMode tests: **no ejecutada** (entorno sin ejecución de Unity en esta tarea).
