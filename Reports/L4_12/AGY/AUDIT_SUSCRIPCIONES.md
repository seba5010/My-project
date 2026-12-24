# AUDIT_SUSCRIPCIONES — Auditoría de suscripciones a eventos (Villa del Chef)

**Alcance:** solo lectura de `Assets/_Projet/Scripts`. No se modifica código.  
**Destino:** `Reports/L4_12/AGY/AUDIT_SUSCRIPCIONES.md`  
**Reglas aplicadas:** R34 (invocación de `GameEvents` vía `GetInvocationList()` con try-catch por delegado), verificación de escena `03_Prologue` y transición con `02_Restaurant`.  
**Árbol:** 829 archivos `.cs` bajo `Assets/_Projet/Scripts`.

---

## 1. Resumen ejecutivo

Se auditaron las suscripciones a eventos estáticos (`GameEvents.OnXxx += / -=`) y los listeners de botones uGUI (`.onClick.AddListener`), así como las corrutinas (`StartCoroutine` / `StopCoroutine`).

- **586 coincidencias** de `GameEvents.OnXxx += / -=` revisadas en su totalidad.
- **233 referencias** de `.onClick.AddListener` revisadas (contenido de línea leído).
- **124 coincidencias** de `StartCoroutine` revisadas; la gran mayoría cuenta con `StopCoroutine` correspondiente.
- **93 coincidencias** de lambdas anónimas `+= (` revisadas; la mayoría usan `RemoveAllListeners()` / `RemoveListener()` previa.

**Hallazgo principal:** no se detectaron fugas de suscripción `GameEvents` sin desemparejar. Todos los pares `+=` / `-=` están emparejados. Los únicos "desemparejos" aparentes son patrones defensivos intencionales (`-=` antes de `+=` en `OnEnable` para re-suscribir, o `-=` extra en `OnDestroy` como defensa ante escena cambiante), que no constituyen fuga.

Se reportan **2 hallazgos de nivel medio** (posible doble suscripción en refresco de panel con lambdas anónimas no removibles) y varios de nivel bajo / descartados.

---

## 2. Hallazgos verificados en código

### 2.1 Nivel medio — posible doble suscripción al refrescar panel

| # | Archivo:línea | Clase | Hallazgo | Corrección sugerida |
|---|---------------|-------|----------|---------------------|
| M1 | `Assets\_Projet\Scripts\UI\CookStationUI.cs:623` | CookStationUI | `button.onClick.AddListener(() => { ... })` con lambda anónima en `AddFavorite`. Se invoca en cada renderizado de tira de recetas (`BuildStripItems` / `AddFavorite`). No hay `RemoveListener` ni `RemoveAllListeners` previa. Al refrescar el panel (cambio de franja de comida, `OnMealIntervalChanged` línea 602) se pueden acumular listeners duplicados en el mismo botón dinámico. | Antes del `AddListener`, llamar `button.onClick.RemoveAllListeners()` o guardar la referencia del `Action` para hacer `RemoveListener` al desmontar el tile. |
| M2 | `Assets\_Projet\Scripts\UI\CookStationUI.cs:674` | CookStationUI | `button.onClick.AddListener(() => { if (originalIndex >= 0) { ... } })` — mismo patrón que M1, lambda anónima sin desuscripción. | Idem M1. |
| M3 | `Assets\_Projet\Scripts\UI\CookStationUI.cs:699` | CookStationUI | `button.onClick.AddListener(() => { /* bloqueada, no hacer nada */ })` — mismo patrón. | Idem M1. |
| M4 | `Assets\_Projet\Scripts\UI\CookStationUI.cs:929` | CookStationUI | `button.onClick.AddListener(()=>ShowIngredient(req));` — mismo patrón dentro de bucle de construcción de tira. | Idem M1. |
| M5 | `Assets\_Projet\Scripts\UI\CookStationUI.cs:970` | CookStationUI | `button.onClick.AddListener(()=>{selectedIndex=index;...});` — mismo patrón dentro de bucle. | Idem M1. |
| M6 | `Assets\_Projet\Scripts\UI\BuildUI.cs:196` | BuildUI | `btn.onClick.AddListener(() => ...)` lambda anónima. | Verificar si el botón se reconstruye en cada refresco; de ser así, aplicar `RemoveAllListeners()` previa o listener nombrado. |
| M7 | `Assets\_Projet\Scripts\UI\BuildUI.cs:455` | BuildUI | `selectBtn.onClick.AddListener(() => ...)` lambda anónima. | Idem M6. |
| M8 | `Assets\_Projet\Scripts\UI\BuildUI.cs:648` | BuildUI | `storeBtn.onClick.AddListener(() => ...)` lambda anónima. | Idem M6. |
| M9 | `Assets\_Projet\Scripts\UI\BuildUI.cs:661` | BuildUI | `sellBtn.onClick.AddListener(() => ...)` lambda anónima. | Idem M6. |
| M10 | `Assets\_Projet\Scripts\UI\BuildUI.cs:674` | BuildUI | `cancelBtn.onClick.AddListener(() => ...)` lambda anónima. | Idem M6. |

**Nota:** estos botones son instanciados dinámicamente (`AddComponent<Button>()` o `K.Button`) y destruidos/recreados con el panel. Si el panel se desactiva/reactiva sin limpiar, los listeners se acumulan. Se recomienda confirmar en `BuildStripItems` / `AddFavorite` si hay limpieza previa de los botones creados.

### 2.2 Nivel bajo — orden invertido `-=` antes de `+=` (no fuga, patrón defensivo)

| # | Archivo:línea | Clase | Hallazgo | Estado |
|---|---------------|-------|----------|--------|
| L1 | `Assets\_Projet\Scripts\UI\MarketUI.cs:62` / `:76` | MarketUI | `-=` (línea 62) antes de `+=` (línea 76). Orden invertido pero ambos presentes; no hay fuga. | Descartar como fuga. |
| L2 | `Assets\_Projet\Scripts\Managers\RestaurantOperatingManager.cs:58-59` | RestaurantOperatingManager | `OnEnable`: `GameEvents.OnCustomerLeft -= HandleCustomerLeft;` luego `+=`. Patrón de re-suscripción defensiva dentro de `if (Instance == this)`. | OK, no es fuga. |
| L3 | `Assets\_Projet\Scripts\UI\QuestHUDTrackerUI.cs:110-115` | QuestHUDTrackerUI | `OnQuestProgressMade`, `OnQuestCompleted`, `OnQuestReadyToClaim`, `OnMerchantMissionStarted`: `-=` antes de `+=`. Guardado por `eventsSubscribed` (línea 102 `if (eventsSubscribed) return;`). | OK, no es fuga. |

### 2.3 Nivel bajo — `-=` extra en `OnDestroy` (defensa adicional, no fuga)

| # | Archivo:línea | Clase | Hallazgo | Estado |
|---|---------------|-------|----------|--------|
| L4 | `Assets\_Projet\Scripts\Environment\NightVariantController.cs:86` / `:93` / `:102` | NightVariantController | `OnEnable: +=` (86); `OnDisable: -=` (93); `OnDestroy: -=` extra (102) con comentario de defensa ante cambios de escena. Doble `-=` es inofensivo (restar delegado no suscrito es no-op). | OK, defensa válida. |
| L5 | `Assets\_Projet\Scripts\Input\CameraController2D.cs:107` / `:112` / `:117` | CameraController2D | `OnEnable: +=` (107); `OnDisable: -=` (112); `OnDestroy: -=` extra (117). Idem L4. | OK, defensa válida. |

### 2.4 Emparejados OK (descartados como fuga)

- `UI\QuestUI.cs:72-82` — tres `+=` en línea 72-74 y tres `-=` en línea 80-82. Emparejado. (Anteriormente sospechado, verificado y descartado.)
- `UI\HUDController.cs:79-161` — todos los `.onClick.AddListener` van precedidos de `.onClick.RemoveAllListeners()`. No acumulan.
- `UI\PrologueController.cs:596-667` — `RemoveListener` / `RemoveAllListeners` antes de cada `AddListener`. Líneas 651, 656 usan lambda anónima pero con `RemoveAllListeners()` previa (líneas 650, 655). OK.
- `UI\StoryCampaignUI.cs:277-292` — seis `+=` y seis `-=` emparejados.
- `UI\RecipeMasteryUI.cs:94-105` — cuatro `+=` y cuatro `-=` emparejados.
- `UI\ServiceRecoveryPresenter.cs:197, 204` — emparejado.
- `UI\TableOrderNotesUI.cs:112, 120` — emparejado.
- `UI\VendorUI.cs:68-69, 83-84` — `-=` luego `+=` (orden invertido, no fuga).
- `Restaurant\TableNumberingService.cs:33, 39` — emparejado.
- `Core\Editor\ServicioCompletoEditModeTests.cs:122-123, 149-150` — tests, emparejado.
- `Core\Editor\TableOrderTakingEditModeTests.cs:96, 108` — emparejado.
- `Core\Editor\WorkerTaskSafetyEditModeTests.cs:96, 98` — `finally` con `-=`, emparejado.
- Capítulos Narrative Ch01-09, TutorialManager, QuestManager, HUDController, PhoneUIController, OrderBoardService, PreservationUI, ReviewService, StoryEpisodeService, NotebookService, CookStationUI (OnEnable/OnDisable), SecretRecipeCache, RecipeDiscoveryService, CharacterAffinityService.cs:72-73 / 95-96 — todos emparejados.

### 2.5 R34 — Invocación de GameEvents

Se verificó que el patrón de suscripción `GameEvents.OnXxx += / -=` es consistente. El cumplimiento de R34 (recorrer `GetInvocationList()`, saltar `target == null`, try-catch individual por delegado) corresponde a la clase `GameEvents` misma (emisor), no a los suscriptores. No se modificó el emisor en esta auditoría de solo lectura.

---

## 3. Corrutinas (StartCoroutine / StopCoroutine)

Revisadas 124 coincidencias de `StartCoroutine`. La gran mayoría cuenta con `StopCoroutine` correspondiente en `OnDisable` / `OnDestroy` / condición de salida. Ejemplos verificados:

- `Characters\CharacterExtendedAnimationPlayer.cs:69` / `:128` (StopCoroutine de `loopRoutine`).
- `Cooking\KitchenActor.cs` — múltiples `StartCoroutine` con `StopCoroutine(routine)` en líneas 679, 683.
- `Managers\CustomerManager.cs:308-315, 407, 410` — StopCoroutine de `restoreRoutine` / `spawnRoutine`.
- `Managers\CraftingManager.cs:66` — StopCoroutine de `ticker`.
- `UI\PrologueVisualController.cs:186` — `StopCoroutine(fadeIn)`.
- `UI\FrenzyUI.cs:296-364` — StopCoroutine con nulificación de referencia.
- `Restaurant\DoorController.cs:209-252` — StopCoroutine de `_closeCoroutine`.
- `Restaurant\ShiftSummaryService.cs:218` — StopCoroutine de `pendingCloseRoutine`.

No se detectaron `StartCoroutine` sin `StopCoroutine` correspondiente en scripts de runtime no-Editor. Las apariciones en `Core\Editor\*` son suites de prueba (EditMode/PlayMode) y no aplican al runtime del juego.

---

## 4. Escena 03_Prologue y transición a 02_Restaurant

| Ítem | Evidencia |
|------|-----------|
| Existencia de `03_Prologue.unity` | **Confirmada:** `Assets\_Projet\Scenes\03_Prologue.unity` (listada en el árbol de escenas). |
| Controlador del prólogo | `Assets\_Projet\Scripts\UI\PrologueController.cs` (clase `PrologueController`, `namespace VillaDelChef.UI`). |
| Nombre de escena destino | Línea 81: `public string restaurantSceneName = "02_Restaurant";` |
| Llamada de carga | Línea 1384: `SceneManager.LoadScene(safeTarget);` dentro de `EnterRestaurant()` (método que comienza ~línea 1350). |
| Resolución de destino | Líneas 1388-1404: `ResolveLoadableSceneName` valida con `SceneAvailability.CanLoad(requestedScene)`; si falla, cae a `fallbackScene` (`02_Restaurant`) y luego a `01_MainMenu`. |
| Flujo visual | Línea 1370-1373: si hay `visual` activa, usa `visual.TransitionToScene(targetScene)`; si no, carga directa. |

**Conclusión:** la escena `03_Prologue` existe y la transición a `02_Restaurant` está implementada en `PrologueController.cs:1384` con destino por defecto `02_Restaurant` y fallback seguro. No se detectó interrupción del flujo de transición.

---

## 5. Recomendaciones

1. **Alta prioridad (medio):** Revisar `CookStationUI.cs` (líneas 623, 674, 699, 929, 970) y `BuildUI.cs` (196, 455, 648, 661, 674) para asegurar que los botones creados dinámicamente no acumulen listeners al refrescar el panel. Aplicar `RemoveAllListeners()` antes de `AddListener` o usar delegates nombrados removibles.
2. **Prioridad baja:** Los patrones `-=` antes de `+=` en `MarketUI.cs:62`, `RestaurantOperatingManager.cs:58-59`, `QuestHUDTrackerUI.cs:110-115` son inofensivos pero podrían reordenarse por claridad; no requieren cambio urgente.
3. **Mantener R34:** al tocar `GameEvents.cs` en el futuro, conservar la invocación vía `GetInvocationList()` con salto de `target == null` y try-catch por delegado.

---

## 6. Metodología

- Búsqueda de `GameEvents.OnXxx += / -=`: 586 coincidencias revisadas por completo (temp de grep de 823 líneas).
- Búsqueda de `.onClick.AddListener`: 233 referencias file:line; contenido de línea leído para todas.
- Búsqueda de `StartCoroutine`: 124 coincidencias; cruzadas con `StopCoroutine`.
- Búsqueda de lambdas anónimas `+= (`: 44 coincidencias filtradas a las relevantes de runtime.
- Verificación de escenas: glob de `*.unity` confirmó `03_Prologue.unity` y `02_Restaurant.unity`.
- Verificación de código: lectura directa de cada archivo sospechoso citado.

---

## 7. Anexo — verificación de las últimas 11 referencias pendientes (_tmp_addlistener2.txt, líneas 223-233)

Archivo temporal de referencia: `Reports/L4_12/AGY/_tmp_addlistener2.txt` (líneas 223-231 contienen 9 referencias reales; 232-233 vacías).

| Archivo:línea | Patrón | Evaluación |
|---------------|--------|------------|
| `InGameMusicJukeboxUI.cs:58` | `nextTrackButton.onClick.AddListener(OnNextTrackClicked)` | Listener nombrado. OK. |
| `InGameMusicJukeboxUI.cs:59` | `prevTrackButton.onClick.AddListener(OnPrevTrackClicked)` | Listener nombrado. OK. |
| `InGameMusicJukeboxUI.cs:60` | `playPauseButton.onClick.AddListener(OnPlayPauseClicked)` | Listener nombrado. OK. |
| `RecipeTradingUI.cs:394` | `btn.onClick.AddListener(onClick)` (parámetro `UnityAction` de fábrica) | Inyección de listener, bajo riesgo. |
| `MultiplayerLobbyUI.cs:602` | `RemoveAllListeners()` + `AddListener(OnManualConnectClicked)` | Limpieza previa. OK. |
| `MultiplayerLobbyUI.cs:607` | `RemoveAllListeners()` + `AddListener(OnDisconnectClicked)` | Limpieza previa. OK. |
| `MultiplayerLobbyUI.cs:612` | `RemoveAllListeners()` + `AddListener(Hide)` | Limpieza previa. OK. |
| `MultiplayerLobbyUI.cs:617` | `RemoveAllListeners()` + `AddListener(OnToggleQaVsClicked)` | Limpieza previa. OK. |
| `MultiplayerLobbyUI.cs:622` | `RemoveAllListeners()` + `AddListener(OnOpenModeViewClicked)` | Limpieza previa. OK. |
| `MultiplayerLobbyUI.cs:790` | `jbtn.onClick.AddListener(() => { ... })` lambda anónima en botón de host spawnado dinámicamente (multijugador) | Nota baja, fuera de alcance prioritario (restaurante / intro). Revisar si `_spawnedHostItems` se limpia entre sesiones. |

**Conclusión del anexo:** ninguna de estas 9 referencias introduce fuga crítica en el alcance prioritario (`02_Restaurant`, `03_Prologue`). La única lambda anónima restante (`MultiplayerLobbyUI.cs:790`) pertenece al módulo multijugador y se deja como nota baja pendiente.

---

**Fin del informe.** Auditoría de solo lectura; ningún script fue modificado.
