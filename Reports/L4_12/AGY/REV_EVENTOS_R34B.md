# REV_EVENTOS_R34B — Continuación R34 (Phone / Narrative sin Chapters / Save)

Fecha: 2026-12-22  
Alcance revisado (solo lectura + fixes mínimos en alcance):  
- `Assets/_Projet/Scripts/Phone/`
- `Assets/_Projet/Scripts/Narrative/` (excluido `Assets/_Projet/Scripts/Narrative/Chapters/`)
- `Assets/_Projet/Scripts/Save/`

Restricciones respetadas: no se ejecutó Unity; no git; no se borraron archivos; no se tocaron arte/escenas/QuestSO/SaveData ni fórmulas de precios/tiempos; no se cambiaron firmas públicas; cambios mínimos.

## Hallazgos reales corregidos

### 1) Fuga/stale subscription al cambiar de escena (03_Prologue <-> 02_Restaurant / recarga)
- **Archivo:** `Assets/_Projet/Scripts/Narrative/VillageMessageService.cs`
- **Evidencia (antes):** `SubscribeToEvents()` (líneas ~189-198) hacía `RestaurantOperatingManager.Instance.OnOperatingPhaseChanged += OnOperatingPhaseChanged;` y `GameEvents.OnClockTick += OnClockTickHandler;` sin `-=` previo ni guarda de idempotencia. `UnsubscribeFromEvents()` desuscribía usando `RestaurantOperatingManager.Instance` (puede ser otra instancia/nulo al cambiar de escena), no la instancia realmente suscrita. No había rebind en `SceneManager.sceneLoaded`.
- **Riesgo real:** `RestaurantOperatingManager` es un manager de escena; al cambiar entre `03_Prologue` y `02_Restaurant` (o recargar) la instancia se reemplaza. El servicio (DontDestroyOnLoad) quedaba suscrito a la instancia vieja/destruida y no se enganchaba a la nueva; además el `-=` contra `Instance` podía no quitar el handler original. Fuga/stale subscription + pérdida de generación de mensajes al cierre de turno tras cambio de escena.
- **Corrección mínima:** se añadió `_boundOperatingManager`, `RebindOperatingManager()` y `HandleSceneLoaded(...)` (patrón ya usado por `Narrative/CustomRadioManager.cs`), `SubscribeToEvents()` ahora hace `-=`/`+=` idempotente para `SceneManager.sceneLoaded` y `GameEvents.OnClockTick`, y `UnsubscribeFromEvents()` desuscribe la instancia enlazada real (fallback a `Instance` solo si no hay bound). Sin cambios de firmas públicas.

### 2) Invocación multicast sin protección en bus de eventos narrativo (excepción de un suscriptor bloquea a los demás)
- **Archivo:** `Assets/_Projet/Scripts/Narrative/ChapterGameEvents.cs`
- **Evidencia (antes):** todos los `Trigger*` invocaban con `?.Invoke(...)` directo (líneas ~25-115), sin `GetInvocationList()`, sin salto de targets `UnityEngine.Object` destruidos y sin `try/catch` por suscriptor.
- **Riesgo real:** cualquier suscriptor que lance excepción interrumpe la cadena y deja a suscriptores posteriores sin notificación (inconsistencia de capítulos/progreso narrativo). Targets Unity destruidos también pueden provocar fallos en cadena.
- **Corrección mínima:** se agregaron helpers privados `SafeInvoke`/`SafeInvokeAction` (mismo patrón R34 que `Core.GameEvents`) y se enroutaron todos los `Trigger*` públicos existentes. No se cambiaron firmas públicas ni nombres de eventos.

### 3) Invocaciones multicast de eventos propios sin protección (Phone)
- **Archivo:** `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs`
- **Evidencia (antes):** eventos de instancia (`OnUnifiedTrackEnded`, `OnLibraryRescanned`, `OnPlaybackError`, `OnTrackChanged`, `OnPlayStateChanged`, `OnStatusMessage`) se invocaban con `?.Invoke(...)` directo.
- **Riesgo real:** un suscriptor que lance excepción corta el flujo de reproducción/UI de radio.
- **Corrección mínima:** helpers privados `SafeInvoke` (Action y Action<T>) con aislamiento por suscriptor + salto de target Unity destruido; invocaciones reemplazadas. Sin cambio de firmas públicas.

- **Archivo:** `Assets/_Projet/Scripts/Phone/MusicProviders/LocalMusicImportService.cs`
- **Evidencia (antes):** `OnImportCompleted?.Invoke(...)` / `OnImportError?.Invoke(...)` directos.
- **Corrección mínima:** helper privado `SafeInvoke<T>` y reemplazo de las 3 invocaciones. Sin cambio de firmas públicas.

- **Archivo:** `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs`
- **Evidencia (antes):** `OnUpdated?.Invoke()` (vía `Notify()`) y `OnGenreChanged?.Invoke(...)` directos.
- **Corrección mínima:** `Notify()`/`NotifyGenreChanged()` usan helpers privados `SafeInvoke` con aislamiento por suscriptor. Sin cambio de firmas públicas.

## Revisados sin cambio (sin fuga/doble suscripción real detectada)

- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`: sin suscripciones a eventos; solo singleton `OnDestroy` limpia `Instance`.
- `Assets/_Projet/Scripts/Phone/SpotifyRemoteBridge.cs`: todo bajo `#if VDC_ENABLE_STREAMING_BRIDGES` (no compila por defecto); no se tocó.
- `Assets/_Projet/Scripts/Phone/PhoneCartService.cs`, `PhoneShopModels.cs`, `PhoneMerchantPricing.cs`, `PhoneParcelPickup.cs`, `PlaylistImportParser.cs`, `RadioElquiFederatedProviders.cs`, `MusicProviders/*` (excepto fix de invoke en `LocalMusicImportService.cs`): sin `+=` de eventos/sin lifecycle de suscripción relevante.
- `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs`: suscripción a `localImport` en `Awake` balanceada en `OnDestroy`; suscripciones de `radio` en `OnEnable` con `-=`/`+=` idempotente y baja en `OnDisable` (patrón correcto). Sin doble sub.
- `Assets/_Projet/Scripts/Narrative/AlbumService.cs`: `Start` subscribe / `OnDestroy` unsubscribe a `SaveManager` save/load. Balanceado, sin doble sub.
- `Assets/_Projet/Scripts/Narrative/CampaignContract.cs` (`CampaignContractManager`): `OnEnable` `+=` / `OnDisable` `-=` a SaveManager. Balanceado (idempotente por ciclo enable/disable de Unity).
- `Assets/_Projet/Scripts/Narrative/ChapterEventBridge.cs`: `Subscribe/Unsubscribe` con guarda `subscribed`, Awake/OnDestroy. Balanceado e idempotente.
- `Assets/_Projet/Scripts/Narrative/CustomerMomentService.cs`: sin suscripciones a eventos.
- `Assets/_Projet/Scripts/Narrative/NotebookService.cs`: Start subscribe / OnDestroy unsubscribe a 5 eventos de `GameEvents`. Balanceado.
- `Assets/_Projet/Scripts/Narrative/CustomRadioManager.cs` (Narrative): subscribe en Start con `-=`/`+=` idempotente para sceneLoaded/ClockTick/SaveManager y rebind de `RestaurantOperatingManager` por escena; unsubscribe en OnDestroy. Balanceado.
- `Assets/_Projet/Scripts/Narrative/StoryProgressTracker.cs`, `StoryResumeDirector.cs`, `V8/*`: sin `+=`/suscripciones de eventos estáticos detectadas.
- `Assets/_Projet/Scripts/Save/CharacterAffinityService.cs`: Awake subscribe (GameEvents + SaveManager) / OnDestroy unsubscribe. Balanceado.
- `Assets/_Projet/Scripts/Save/SaveManager.cs`: `RegisterEventHooks` en `OnEnable` / `UnregisterEventHooks` en `OnDisable` y también en `OnDestroy`; `NotifyLoadGame/NotifySaveGame` ya aíslan por suscriptor con `GetInvocationList()` + try/catch. Balanceado y seguro.

## Fuera de alcance / no tocado
- `Assets/_Projet/Scripts/Narrative/Chapters/*` (excluido explícitamente; allí hay `?.Invoke()` directos pero no se modificaron).
- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs.radioelqui.bak` y `Assets/_Projet/Scripts/Phone/SpotifyRemoteBridge.cs` (`#if VDC_ENABLE_STREAMING_BRIDGES`): no runtime por defecto; no modificados.
- No se tocó `SaveData` ni firmas públicas.

## Prueba añadida (EditMode, solo miembros públicos)
- `Assets/_Projet/Scripts/Core/Editor/RevEventosR34BEditModeTests.cs`
  - `ChapterGameEvents_SafeInvoke_ContinuesAfterSubscriberException`
  - `ChapterGameEvents_SafeInvoke_SkipsDestroyedUnityObjectTarget`
  - `ChapterGameEvents_SafeInvoke_MultiArg_ContinuesAfterSubscriberException`
  - `ChapterGameEvents_SafeInvoke_DictionaryPayload_ContinuesAfterSubscriberException`

## Validación
- No se ejecutó Unity ni EditMode tests (restricción del encargo).
- Validación estática: revisión de `+=/-=`/OnEnable/OnDisable/OnDestroy y de invocaciones de eventos en Phone, Narrative (sin Chapters) y Save.
- Compilación Unity: **no ejecutada** (pendiente en Unity del usuario).
