# AUDIT_R34_INVOKE · Eventos estáticos invocados con `?.Invoke`

**Fecha:** 2026-12-23
**Alcance:** `Assets/_Projet/Scripts/**/*.cs`
**Tipo:** auditoría de solo lectura (no se ejecutó Unity ni se modificó código de juego)
**Regla auditada:** R34 (AGENTS.md) — todo evento estático multicast debe recorrerse con `GetInvocationList()`, omitir destinos `UnityEngine.Object` destruidos y aislar cada delegado en `try-catch`.
**Referencia previa:** `Reports/L4_12/AGY/AUDIT_R34_NUEVOS.md`

---

## 1. Método

1. Búsqueda de declaraciones `static event`, `static Action/Func/UnityAction` y de invocaciones `?.Invoke(` / `.Invoke(` en `Assets/_Projet/Scripts`.
2. Para cada evento estático: búsqueda de **todas** sus apariciones (declaración, disparo y altas/bajas `+=` / `-=`) en todo `Scripts`, incluidos parciales.
3. Lectura del código de cada disparo y de cada suscriptor para clasificar el riesgo.
4. Verificación manual del estado de los casos ya migrados al patrón seguro.

Criterio de riesgo solicitado: **ALTO** si los suscriptores son `MonoBehaviour` que pueden destruirse (cambio de escena, pool) **y** el evento se dispara seguido; **BAJO** en caso contrario.

---

## 2. Resumen ejecutivo

- Quedan **23 eventos estáticos** (fuera de `GameEvents`) invocados con `?.Invoke` en **26 sitios**.
- **0** invocaciones directas del tipo `OnEvento.Invoke(...)` sin guarda.
- **Riesgo ALTO:** `MiracleManager.OnMiracleActivated` y `MiracleManager.OnMiracleDeactivated` (3 sitios). `MiracleManager` es `DontDestroyOnLoad` (:74) mientras sus suscriptores (`CharacterMiracleAura` sobre el jugador, botones/HUD) son objetos de escena destruibles; `OnMiracleDeactivated` además se dispara desde `Update()` (:115).
- El caso denunciado `DayNightVisualController.OnVisualStateChanged` **ya está mitigado en el árbol actual**: `DayNightVisualController.cs:604-622` usa `GetInvocationList()`, omite targets Unity destruidos y captura excepciones por suscriptor. No hay acción pendiente ahí.
- El resto de hallazgos son de riesgo **BAJO** por ausencia de suscriptores o baja frecuencia, pero comparten exactamente el mismo patrón de fallo y el mismo arreglo de 2 líneas.
- `ChapterUnlockedEvents.OnChapterUnlocked` (`Chapter01_02_PrimerFuego.cs:286`) es el único pendiente **BAJO con suscriptor `MonoBehaviour` real** (`Chapter12_CampanaCompleta`), aparte de los milagros.

---

## 3. Incidencia de referencia: `DayNightVisualController`

**Estado verificado: mitigada.**

- `Environment/DayNightVisualController.cs:604-622` implementa `NotifyVisualStateChanged`, que copia el delegado, recorre `GetInvocationList()`, omite `UnityEngine.Object` destruidos y encapsula cada llamada en `try-catch` con `Debug.LogWarning`.
- Suscriptores conocidos: `TimedLightProp` (:57), `NightVariantController` (:82), `WindowLightController` (:90), `StreetLampController` (:54), `StallVisualStateController` (:114) y pruebas de Editor.
- `NightVariantController` además se da de baja en `OnDisable` y `OnDestroy` (:89, :98).

No se requiere cambio en este archivo dentro de esta auditoría.

---

## 4. Hallazgos pendientes (invocación insegura)

> Los números de línea corresponden al árbol de trabajo en el momento de esta auditoría y pueden desplazarse por ediciones paralelas de otros agentes.

| Archivo:línea | Evento | Suscriptores conocidos | Riesgo | Arreglo sugerido |
|---|---|---|---|---|
| `Managers/MiracleManager.cs:115` | `OnMiracleDeactivated` (desde `Update`) | `CharacterMiracleAura` (MB sobre jugador), `MiracleHUDButton` (MB UI) | **ALTO** | Sustituir por helper seguro (`GetInvocationList` + salto de target destruido + `try-catch`). `GameEvents.SafeInvokeAction` es `internal` del mismo ensamblado de ejecución: reutilizarlo si aplica. |
| `Managers/MiracleManager.cs:232` | `OnMiracleActivated` | `CharacterMiracleAura` (:84), `DayStatsTracker` (:76, clase estática), `MiracleHUDButton` (:72) | **ALTO** | Ídem. |
| `Managers/MiracleManager.cs:251` | `OnMiracleDeactivated` | `CharacterMiracleAura` (:85), `MiracleHUDButton` (:73) | **ALTO** | Ídem. |
| `Managers/MiracleManager.cs:316` | `OnMiraclePointsChanged` | Ninguno en runtime (solo pruebas) | BAJO | Ídem. |
| `Managers/MiracleManager.cs:342` | `OnMiracleUnlocked` | `HUDController` (MB UI), `MiracleHUDButton` (MB UI) | BAJO | Ídem. |
| `Managers/MiracleManager.cs:372` | `OnMiraclePointsChanged` | Ninguno en runtime (solo pruebas) | BAJO | Ídem. |
| `Managers/MiracleManager.cs:440` | `OnMiracleEquipped` | `CharacterMiracleAura` (:86), `MiracleHUDButton` (:75) | BAJO | Ídem. |
| `Managers/MiracleManager.cs:450` | `OnMiracleUnequipped` | `CharacterMiracleAura` (:87) | BAJO | Ídem. |
| `Managers/SeasonManager.cs:163` | `OnSeasonChanged` | Ninguno encontrado | BAJO | Ídem. |
| `Managers/SeasonManager.cs:201` | `OnEventStarted` | Ninguno encontrado | BAJO | Ídem. |
| `Managers/SeasonManager.cs:222` | `OnEventEnded` | Ninguno encontrado | BAJO | Ídem. |
| `StoryEpisodes/StoryEpisodeService.cs:418` | `OnStoryEpisodeActivated` | Ninguno encontrado | BAJO | Ídem. |
| `StoryEpisodes/StoryEpisodeService.cs:419` | `OnStoryDialogueReady` | Ninguno encontrado | BAJO | Ídem. |
| `StoryEpisodes/StoryEpisodeService.cs:469` | `OnStoryEpisodeCompleted` | Ninguno encontrado | BAJO | Ídem. |
| `StoryEpisodes/StoryEpisodeService.cs:481` | `OnStoryDialogueReady` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter01_02_PrimerFuego.cs:286` | `ChapterUnlockedEvents.OnChapterUnlocked` | `Chapter12_CampanaCompleta` (MB; suscribe :76-77, baja en `OnDestroy` :256), pruebas de Editor | BAJO | Ídem; es el único pendiente con suscriptor `MonoBehaviour` real además de milagros. |
| `Narrative/Chapters/Chapter03_IngredienteFaltante.cs:338` | `Chapter03Events.OnCH03Unlocked` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter04_HelperFriend.cs:267` | `Chapter04Events.OnCH04Unlocked` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter05_MemoriaServicios.cs:305` | `Chapter05Events.OnCH05Unlocked` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter06_ModoFrenesi.cs:284` | `Chapter06Events.OnCH06Unlocked` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter07_ReputacionResenas.cs:248` | `Chapter07Events.OnCH07Unlocked` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter08_ResenasFeedback.cs:323` | `Chapter08Events.OnCH08Unlocked` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter09_InventoryIngredientes.cs:299` | `Chapter09Events.OnCH09Unlocked` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter10_SistemaPedidos.cs:280` | `Chapter10Events.OnCH10Unlocked` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter11_ProgresionFinal.cs:253` | `Chapter11Events.OnCH11Unlocked` | Ninguno encontrado | BAJO | Ídem. |
| `Narrative/Chapters/Chapter12_CampanaCompleta.cs:269` | `Chapter12Events.OnCH12Unlocked` | Ninguno encontrado | BAJO | Ídem. |

**Notas de clasificación**

- La etiqueta BAJO en los `MiracleManager` restantes es por **frecuencia**, no por inocuidad: comparten los mismos suscriptores destruibles. Se recomienda migrar los 6 eventos de milagro en un solo cambio.
- `MiracleManager` es persistente (`DontDestroyOnLoad`, :74) y `CharacterMiracleAura` vive en `PlayerController` (:95), que se recrea al cambiar de escena: es exactamente el patrón del incidente `DayNight`.
- Los eventos de `SeasonManager`, `StoryEpisodeService` y `ChapterXXEvents` no tienen suscriptores en el código actual; el `?.Invoke` es hoy inofensivo, pero queda como trampa para futuros suscriptores.

---

## 5. Eventos estáticos que ya cumplen R34

| Archivo | Evento(s) | Mecanismo verificado |
|---|---|---|
| `Core/GameEvents.cs` | ~80 eventos (excluido por la tarea) | `SafeInvoke` (:9-30) y todos los `Trigger*` vía `SafeInvokeAction`. |
| `Narrative/ChapterGameEvents.cs` | 24 eventos | `SafeInvoke` (:24-45); todos los `Trigger*`. |
| `Core/ChapterEvents.cs` | `OnChapterUnlocked`, `OnRecipeCooked`, `OnChapterProgress` | Delegan en `GameEvents.SafeInvokeAction` (:9-15). |
| `Managers/WorkerManager.cs` | `OnWorkersChanged` | `RaiseWorkersChanged` (:149-168). |
| `Urban/FastTravelStop.cs` | `OnFastTravelCompleted`, `OnFastTravelMenuRequested` | `SafeInvokeCompleted` / `SafeInvokeMenuRequested` (:226-266). |
| `Managers/QuestManager.cs` | `OnQuestRewardClaimed`, `OnQuestsChanged`, `OnDailyStreakBonusAwarded` | Copia local + `GetInvocationList` + `try-catch` (:1620-1670). |
| `Economy/EconomyManager.cs` | `OnCoinsEarned`, `OnCoinsSpent` | Copia local + `GetInvocationList` (:100-140). |
| `UI/OrderBoardService.cs` | `OnOrdersChanged`, `OnOrderFinalized` | `NotifyOrdersChanged` (con caché por `ReferenceEquals`) y `NotifyOrderFinalized` (:461-518). |
| `UI/UIFontHelper.cs` | `OnTextScaleChanged` | `GameEvents.SafeInvokeAction` (:38). |
| `Restaurant/ShiftSummaryService.cs` | `OnSummaryReady` | `GameEvents.SafeInvokeAction` (:190). |
| `Discovery/RecipeExperimentService.cs` | `OnExperimentResolved` | `GameEvents.SafeInvokeAction` (:239). |
| `UI/PrologueController.cs` | `OnStepChanged` | `GameEvents.SafeInvokeAction` (:642). |
| `UI/Music/InGameMusicJukeboxUI.cs` | `OnTrackSwitched` | `GameEvents.SafeInvokeAction` (:25). |
| `Environment/DayNightVisualController.cs` | `OnVisualStateChanged` | `NotifyVisualStateChanged` (:604-622). |

---

## 6. Delegados estáticos que no son eventos (puntos de sustitución de pruebas)

| Archivo:línea | Delegado | Uso | Riesgo | Arreglo |
|---|---|---|---|---|
| `Save/SaveManager.cs:76-77` | `PersistentDataPathProviderForTests`, `EnsureDirectoryForTests` | Comprobación de `null` + llamada directa (:129-130, :154-156) | BAJO | Ninguno. No son multicast ni notificaciones. |
| `Core/SceneAvailability.cs:17` | `CanLoadForTests` | `null` check (:23) | BAJO | Ninguno. |
| `UI/PrologueVisualController.cs:46` | `LoadSceneAsyncForTests` | `null` check (:302) | BAJO | Ninguno. |
| `UI/OrderBoardService.cs:465` | `lastCachedHandlers` | Caché de un delegado multicast; no se invoca | BAJO | Ninguno; la caché se invalida por `ReferenceEquals`. |

---

## 7. Fuera de alcance observado

Hay eventos **de instancia** que también usan `?.Invoke` (p. ej. `ChefSpecialService.cs:188`, `SpotifyRemoteBridge.cs:70`, `TutorialManager.cs:252`, `RestaurantOperatingManager.cs:87`, `MiseEnPlacePlanner.cs:230`, `MultiplayerManager.cs:153`, `RecipeTradingController.cs:86`, `ChefVsChefController.cs:100`, `CoopKitchenFusionService.cs:148`, `P2PNetworkServer.cs:115`). R34 tal como está escrita cubre buses estáticos multicast; estos no se clasifican aquí. Si el dueño quiere extender la regla a eventos de instancia con suscriptores Unity, conviene hacerlo como tarea aparte.

---

## 8. Patrón de arreglo recomendado (no aplicado en esta auditoría)

Para cada sitio pendiente, reemplazar:

```csharp
OnEvento?.Invoke(args);
```

por una de estas dos variantes:

1. Si el ensamblado puede acceder al helper existente:

```csharp
GameEvents.SafeInvokeAction(OnEvento, args, nameof(OnEvento));
```

2. Si no (p. ej. otro ensamblado), replicar el patrón local ya usado en `WorkerManager.RaiseWorkersChanged` o `DayNightVisualController.NotifyVisualStateChanged`:

```csharp
Action<T> handlers = OnEvento;
if (handlers == null) return;
foreach (Delegate d in handlers.GetInvocationList())
{
    try
    {
        if (d.Target is UnityEngine.Object uo && uo == null) continue;
        ((Action<T>)d)(args);
    }
    catch (Exception ex)
    {
        Debug.LogWarning($"[Clase] Excepción aislada en {nameof(OnEvento)}: {ex.Message}");
    }
}
```

---

## 9. Cobertura de pruebas encontrada

- `AuditR34NuevosEditModeTests`: `UIFontHelper.OnTextScaleChanged`, `InGameMusicJukeboxUI.OnTrackSwitched`, `GameEvents.OnPhoneShopDelivered`, `DeviceNowPlayingService.Changed`.
- `SceneCycleAuditD20EditModeTests`: `WorkerManager.OnWorkersChanged`, `OrderBoardService.OnOrdersChanged`, `EconomyManager.OnCoinsEarned`.
- `RevEventosR34BEditModeTests`: `ChapterGameEvents` (destino destruido, excepción y contador posterior).
- `RevEventosR34EditModeTests`: caché de suscripciones de `OrderBoardService.OnOrdersChanged`.
- **Sin cobertura R34 específica encontrada** para: `MiracleManager`, `SeasonManager`, `StoryEpisodeService`, `ChapterUnlockedEvents` / `ChapterXXEvents`.

---

## 10. Limitaciones

- Análisis estático únicamente; no se ejecutó Unity ni las suites EditMode/PlayMode.
- La búsqueda de suscriptores es textual (`+=` sobre el nombre del evento); no detecta suscripciones por reflexión ni cadenas.
- Los números de línea pueden variar por las ediciones paralelas de otros agentes en el mismo árbol.
- No se modificó ningún archivo del juego; este informe es el único entregable.
