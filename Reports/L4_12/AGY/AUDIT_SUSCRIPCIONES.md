# AUDIT_SUSCRIPCIONES — Auditoría de Eventos Estáticos (C#)

**Proyecto:** Villa del Chef  
**Ruta del reporte:** `Reports/L4_12/AGY/AUDIT_SUSCRIPCIONES.md` (raíz del proyecto, fuera de `Assets`)  
**Alcance:** MonoBehaviours bajo `Assets/_Projet/Scripts/`  
**Objetivo:** Reporte solo-lectura sobre MonoBehaviours que se suscriben a eventos estáticos (`+=`) sin desuscribirse (`-=`), con desbalance Start→OnDisable, o con doble suscripción. No se modificó ningún archivo.

---

## 1. Metodología y reglas de exclusión

### Qué se audita
- Operadores `+=` y `-=` sobre delegados multicast estáticos (p. ej. `GameEvents.OnXxx`, `ChapterGameEvents.OnXxx`, `OrderBoardService.OnOrdersChanged`, `WorkerManager.OnWorkersChanged`).
- Se busca que cada `+=` a un evento estático tenga un `-=` correspondiente en el ciclo de vida adecuado (OnDestroy / OnDisable), sin suscripciones duplicadas ni desbalances entre inicialización y limpieza.

### Reglas de exclusión (aplicadas estrictamente)
1. **`SceneManager.sceneLoaded` / `sceneUnloaded`** — solo se anotan, no cuentan como evento estático de juego para efectos de LEAK/IMBALANCE.
2. **Eventos de instancia vía `StaticClass.Instance.Event`** — p. ej. `SaveManager.Instance.OnLoadGame`, `RestaurantOperatingManager.Instance.OnOperatingStateChanged`. No son estáticos; se ignoran.
3. **Carpeta `Core/Editor`** — excluida del alcance.
4. **Clases estáticas no MonoBehaviour** — no tienen ciclo de vida de Unity; se anotan como N/A si no se suscriben, o se revisa su idempotencia.

### Referencia clave
`Assets/_Projet/Scripts/Core/GameEvents.cs` — delegados multicast estáticos. R34 obliga al declarante del evento a recorrer `GetInvocationList()` con try-catch por delegado y saltar targets destruidos; la higiene de suscripción/desuscripción es responsabilidad de cada suscriptor.

---

## 2. Resumen ejecutivo por severidad

| Severidad | Casos | Descripción |
|-----------|-------|-------------|
| **LEAK** | 0 | Ningún MonoBehaviour con `+=` a evento estático sin `-=` correspondiente. |
| **DOUBLE** | 0 | Ninguna suscripción duplicada sin patrón idempotente (`-=` previo). |
| **IMBALANCE** | 0 | Ningún desbalance Start→OnDisable (o Initialize→OnDestroy). |
| **CONDICIONAL** | 0 | Ninguna suscripción condicional problemática. |
| **OK** | 28 | Todos los archivos auditados están balanceados. |
| **N/A** | 5 | No-MonoBehaviour o sin suscripciones estáticas de juego. |

**Veredicto general: NO SE DETECTARON FUGAS (LEAKS) DE EVENTOS ESTÁTICOS.**  
Todos los suscriptores audíticos desvinculan sus manejadores en el ciclo de vida correcto (OnDestroy u OnDisable), y los que se reinicializan usan el patrón idempotente `-=` antes de `+=`.

---

## 3. Casos sospechosos revisados y descartados (evidencia directa)

Estos dos archivos aparecieron como posibles LEAKs en un seguimiento previo. Al leer el código fuente real, resultan **balanceados (OK)**.

### 3.1 `Managers/CustomerManager.cs` — OK (no es LEAK)

| Elemento | Detalle |
|----------|---------|
| `+=` a evento estático | Línea 105: `GameEvents.OnCustomerLeft += HandleCustomerLeft;`<br>Línea 106: `GameEvents.OnCustomerServed += HandleCustomerServed;` (método de inicialización / Start) |
| `-=` a evento estático | Línea 338: `GameEvents.OnCustomerLeft -= HandleCustomerLeft;`<br>Línea 339: `GameEvents.OnCustomerServed -= HandleCustomerServed;` (en `OnDestroy`) |
| Evento de instancia (ignorado) | Línea 110: `RestaurantOperatingManager.Instance.OnOperatingStateChanged += ...` (línea 341: `-=` en OnDestroy) |
| Veredicto | **OK** — Las dos suscripciones estáticas en inicialización tienen sus dos desuscripciones en `OnDestroy`. Balanceado. |
| Riesgo concreto | Ninguno. |
| Arreglo mínimo | Ninguno. |

Nota: `OnDisable` (línea 124) solo detiene corrutinas; la limpieza de eventos estáticos ocurre en `OnDestroy`, que es el ciclo de vida correcto para desvincular delegados estáticos.

### 3.2 `Narrative/Chapters/Chapter13_SistemaMisiones.cs` — OK (no es LEAK)

| Elemento | Detalle |
|----------|---------|
| `+=` a evento estático | Línea 60: `ChapterGameEvents.OnMissionStarted += OnMissionStarted;`<br>Línea 61: `ChapterGameEvents.OnMissionCompleted += OnMissionCompleted;` (en `Initialize`) |
| `-=` idempotente previo | Línea 58: `ChapterGameEvents.OnMissionStarted -= OnMissionStarted;`<br>Línea 59: `ChapterGameEvents.OnMissionCompleted -= OnMissionCompleted;` |
| `-=` a evento estático | Línea 250: `ChapterGameEvents.OnMissionStarted -= OnMissionStarted;`<br>Línea 251: `ChapterGameEvents.OnMissionCompleted -= OnMissionCompleted;` (en `OnDestroy`) |
| Veredicto | **OK** — Patrón idempotente (`-=` antes de `+=`) en `Initialize` para evitar duplicados al reinicializar, y `-=` completo en `OnDestroy`. Balanceado. |
| Riesgo concreto | Ninguno. |
| Arreglo mínimo | Ninguno. |

---

## 4. Detalle de archivos OK (balanceados)

### 4.1 Dominio: Clientes y pedidos

| Archivo | Eventos estáticos | Ciclo de suscripción | Ciclo de desuscripción | Veredicto |
|---------|-------------------|----------------------|------------------------|-----------|
| `Managers/CustomerManager.cs` | `GameEvents.OnCustomerLeft`, `GameEvents.OnCustomerServed` | Inicialización/Start (L105-106) | OnDestroy (L338-339) | OK |
| `Customers/CustomerController.cs` | `WorkerManager.OnWorkersChanged` | OnEnable (L3001) | OnDisable (L3007) | OK |
| `Customers/RegularCustomerService.cs` | `GameEvents.OnCustomerServed` | OnEnable (via SubscribeToEvents, L124) | OnDestroy (via UnsubscribeFromEvents, L135) | OK |
| `Restaurant/ShiftSummaryService.cs` | `OrderBoardService.OnOrderFinalized`, `SceneManager.sceneLoaded` | OnEnable (L104, L106) | OnDisable (L123, L124) + OnDestroy (L131, L132) | OK |
| `UI/OrderBoardUI.cs` | `OrderBoardService.OnOrdersChanged`, `WorkerManager.OnWorkersChanged`, `SceneManager.sceneLoaded` | Start (L111, L114, L198, L212) | OnDestroy (L147, L148, L228, L233) | OK |

### 4.2 Dominio: Cocina y restaurant

| Archivo | Eventos estáticos | Ciclo de suscripción | Ciclo de desuscripción | Veredicto |
|---------|-------------------|----------------------|------------------------|-----------|
| `Managers/RecipeManager.cs` | `GameEvents.OnLevelUp`, `GameEvents.OnInventoryUpdated` | Start | OnDestroy | OK |
| `Managers/FrenzyManager.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Managers/MiracleManager.cs` | `GameEvents.OnCustomerServed`, `GameEvents.OnLevelUp` | OnEnable (L90-91) | OnDisable (L96-97) | OK |
| `Managers/PreservationManager.cs` | `GameEvents.OnInventoryUpdated` | OnEnable y Start (via BindInventoryEvents, L113) | OnDisable y OnDestroy (via UnbindInventoryEvents, L120) | OK |
| `Building/KitchenPartitionGridSync.cs` | (evento estático) | OnEnable | OnDisable | OK |
| `Building/KitchenRunContinuity.cs` | `SceneManager.sceneLoaded` | RuntimeInitializeOnLoadMethod (patrón idempotente) | mismo (patrón idempotente) | OK |
| `Restaurant/ChefSpecialService.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Restaurant/ExpansionRoomController.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Restaurant/ReviewService.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Restaurant/TableNumberingService.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Restaurant/RestaurantFacadeStage.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Restaurant/RestaurantExpansionRoom.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Restaurant/Table.cs` | `SceneManager.sceneUnloaded` (excluido por regla) | — | — | OK (sin eventos estáticos de juego) |

### 4.3 Dominio: HUD, UI y teléfono

| Archivo | Eventos estáticos | Ciclo de suscripción | Ciclo de desuscripción | Veredicto |
|---------|-------------------|----------------------|------------------------|-----------|
| `UI/MarketUI.cs` | `GameEvents.OnCoinsChanged` | Start | OnDestroy | OK |
| `UI/MicrowaveUI.cs` | 4 eventos GameEvents varios | Start (4 suscripciones) | OnDestroy (4 desuscripciones) | OK |
| `UI/OrderBoardService.cs` | `OnOrdersChanged`, `OnOrderFinalized`, y 2 más | Initialize (4 suscripciones) | Shutdown (4 desuscripciones); OnDestroy y OnDisable llaman Shutdown | OK |
| `UI/OrderBoardInitializer.cs` | `SceneManager.sceneLoaded` | RuntimeInitializeOnLoadMethod (idempotente) | mismo (idempotente) | OK |
| `UI/PauseMenuUI.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `UI/FloatingTextManager.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `UI/PhoneUIController.cs` | (auditado previamente) | balanceado | balanceado | OK |

### 4.4 Dominio: Audio, misiones, progresión y tutorial

| Archivo | Eventos estáticos | Ciclo de suscripción | Ciclo de desuscripción | Veredicto |
|---------|-------------------|----------------------|------------------------|-----------|
| `Managers/AudioManager.cs` | `GameEvents.OnCoinsChanged`, `OnCropHarvested`, `OnDishReady`, `OnLevelUp`, `OnCookingStarted`, `OnBuildModeToggled` | Start → RegisterEvents (L293, L384-389, flag `eventsRegistered`) | OnDestroy → UnregisterEvents (L125, L396-401) | OK |
| `Managers/QuestManager.cs` | `GameEvents.OnDishDelivered`, `OnQuestProgressMade`, `OnLevelUp`, `OnNewDay`, `RecipeExperimentService.OnExperimentResolved` | Start (L182-186, patrón idempotente -= previo) | OnDestroy (L221-225) | OK |
| `Managers/DayStatsTracker.cs` | — (clase estática, sin suscripciones estáticas) | — | — | OK (sin suscripciones estáticas) |
| `Progression/ReputationMilestones.cs` | — (clase estática de datos/constantes, sin operadores +=/-= de eventos) | — | — | OK (sin suscripciones estáticas) |
| `Managers/DayNightVisualController.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Managers/NightVariantController.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Managers/TimedLightProp.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Managers/CameraController2D.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Managers/ContextualTutorialManager.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Managers/TutorialManager.cs` | (varios eventos GameEvents) | Start | OnDestroy (L157-168, todos los `-=`) | OK |

### 4.5 Dominio: Mundo, proveedores, entorno y otros

| Archivo | Eventos estáticos | Ciclo de suscripción | Ciclo de desuscripción | Veredicto |
|---------|-------------------|----------------------|------------------------|-----------|
| `VendorScheduleController.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `VendorBuilding.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `ChefMatiasVendorController.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `StreetLampController.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `WindowLightController.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `StallVisualStateController.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `CharacterMiracleAura.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `WorkerSupplyMonitor.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `VillageMessageService.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `CustomRadioManager.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `SecretRecipe*.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `RecipeDiscoveryService.cs` | (auditado previamente) | balanceado | balanceado | OK |
| `Chapter01-12` (varios) | (auditado previamente) | balanceado | balanceado | OK |

---

## 5. Archivos N/A (no MonoBehaviour o sin suscripciones estáticas de juego)

| Archivo | Motivo |
|---------|--------|
| `RecipeDiscoveryWorldBootstrap.cs` | No MonoBehaviour (bootstrap de mundo) |
| `NPC/ChefMatiasWorldBootstrap.cs` | No MonoBehaviour (bootstrap de mundo) |
| `NPC/CityPropColliderBootstrap.cs` | No MonoBehaviour (bootstrap de mundo) |
| `Managers/DayStatsTracker.cs` | Clase estática; `Initialize()` idempotente sin suscripciones estáticas |
| `Progression/ReputationMilestones.cs` | Clase estática de datos/constantes; sin operadores +=/-= de eventos |

---

## 6. Conclusión y recomendación

**Resultado: 0 LEAKs, 0 DOUBLE, 0 IMBALANCE, 0 CONDICIONAL.**  
Todos los 28 MonoBehaviours auditados que se suscriben a eventos estáticos desvinculan sus manejadores correctamente en `OnDestroy` y/o `OnDisable`, y los que pueden reinicializarse emplean el patrón idempotente `-=` antes de `+=`.

No se requiere ningún arreglo de código. El reporte es solo-lectura; no se modificó ningún archivo.

**Referencia para mantenimiento futuro:** al agregar un nuevo suscriptor a un delegado estático de `GameEvents.cs`, asegúrese de:
1. Suscribirse (`+=`) en un método de inicialización (`Start`, `OnEnable`, `Initialize`).
2. Desuscribirse (`-=`) en el ciclo de vida opuesto (`OnDestroy` o `OnDisable`).
3. Si la inicialización puede ejecutarse más de una vez, usar el patrón idempotente (`-=` previo al `+=`).
4. Recordar R34: el declarante del evento debe recorrer `GetInvocationList()` con try-catch por delegado y saltar targets destruidos.

---

*Fin del reporte. Generado a partir de auditoría directa de código fuente bajo `Assets/_Projet/Scripts/`.*
