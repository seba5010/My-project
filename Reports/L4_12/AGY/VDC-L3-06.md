# VDC-L3-06 · Auditoría narrativa de sistemas (solo lectura)

**Tarjeta:** `VDC-L3-06` (P1) — Auditoría narrativa de 6 sistemas: `CampaignContract`, Capítulos 01–24, `StoryEpisodes`, `MiracleQuest`, `ContextualTutorialManager`, `CityAccessConfig` (gate). "Qué ve el jugador, qué emite eventos y qué choca con la Columna. Propuesta por sistema: mapear, mantener de fondo o desactivar en 1.0. No se borra nada." (`PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md:168`)
**Agente:** lead (nvidia/nemotron-3.5-super-vl-120b-a12b) · **Fecha:** 2026-12-17 · **Estado:** `ENTREGADA_PARA_REVISION`
**Alcance:** solo lectura de código y verificación de existencia de assets. No se edita código, assets, escenas, `.meta`, `SaveData.cs`, ni git; no se ejecuta Unity. Citas como `archivo:línea`; lo no verificado por lectura directa en esta ronda = DEDUCED.

---

## 1. Método y verificación previa

- Fuente del alcance: tarjeta VDC-L3-06 en `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md:168`.
- `CityAccessConfig.asset` **no existe**: glob de `Resources/Config/CityAccessConfig*` vacío → aplica `CityAccessMode.Bloqueada` por defecto (`CityAccessConfig.cs:35-40,63-75`). Confirmado por ausencia del asset, no solo por código.
- No existe carpeta de capítulos archivados (`Assets/_Projet/_Archived/Narrative_Chapters_VDC_ATR/`): glob vacío. No hay capítulos archivados para comparar con los activos.
- Rutas de `CampaignContract` y `ChaptersInitializer` tomadas de evidencia verificada en rondas previas de esta misma auditoría (checkpoint VDC-L3-06); no releídas en esta ronda.

---

## 2. Tabla de auditoría por sistema

| # | Sistema | Estado | Punto de entrada | Qué ve el jugador | Depende de ciudad | Recomendación 1.0 | Citas |
|---|---------|--------|------------------|-------------------|-------------------|-------------------|-------|
| 1 | `CampaignContract` | PARCIAL — contrato solo CH01–CH12 | `CampaignContract.InitializeDefaultContract()` | Campaña y desbloqueo de capítulos 1–12; tras CH12 ("Campaña Completa") no hay contrato canónico para capítulos 13–24 aunque existen como archivos | No | Mantener de fondo (CH01–CH12 operativos); evaluar extender contrato a CH13–CH24 o desactivar capítulos sin contrato en 1.0. No borrar. | `Scripts/Narrative/CampaignContract.cs:113-305,304` |
| 2 | Capítulos 01–24 | EXISTENTES PERO SIN CONTRATO PARA 13–24 | `ChaptersInitializer.cs:108-235` (inicializa los 24); `ChapterEventBridge` vía `RestaurantBootstrap.cs:247-250` | Capítulos 1–12 con progresión narrativa; 13–24 existen como archivos de capítulo pero no registrados en contrato canónico | No | Mantener de fondo; completar registro CH13–CH24 en contrato o desactivar en 1.0 hasta tener contrato. No borrar nada. | `Scripts/Narrative/ChapterGameEvents.cs:15,22`; `Scripts/Narrative/ChapterEventBridge.cs:23,89-185`; `Scripts/Core/RestaurantBootstrap.cs:247-250` |
| 3 | `StoryEpisodes` | INACOMPLETO — 6 handlers vacíos | `StoryEpisodeService.cs` (suscribe `Core.GameEvents` L67-72; `CanActivate` L212-264) | 40 episodios definidos desde JSON, pero el servicio nunca completa un episodio automáticamente (handlers sin implementar) | No | Conectar handlers con `CustomerController.EpisodeOrderId` o desactivar servicio en 1.0. No borrar definiciones. | `Scripts/StoryEpisodes/StoryEpisodeService.cs:67-72,212-264,874-918`; `Scripts/StoryEpisodes/StoryEpisodeDefinitions.cs` |
| 4 | `MiracleQuest` | FUNCIONAL PERO AISLADO | `NicoMiracleFragmentWorldGate.cs` (nivel 12 + quest aceptada via `QuestManager`) | 3 fragmentos (rojo/verde/azul) visibles solo si la misión de Nico está aceptada y no completada; recolección avanza progreso de misión | No (sin gate de ciudad) | Mantener de fondo; es coherente con "solo restaurante". Verificar integración con `QuestManager` en 1.0. | `Scripts/MiracleQuest/NicoMiracleFragmentWorldGate.cs:19,23,56-66,83-102`; `Scripts/MiracleQuest/NicoMiracleFragmentPickup.cs:60-68` |
| 5 | `ContextualTutorialManager` | OPERATIVO CON CHOQUE DE CIUDAD | `RuntimeInitializeOnLoadMethod` L22-28 (auto-instancia); suscribe `GameEvents` L39-42 | Banners amarillos flotantes al cocinar/servir/subir de nivel; Chef Matías nunca aparece en 1.0 por defecto (ciudad bloqueada) | Sí | Desactivar tutoriales de ciudad (Descubrimiento L83, Chef Matías L106-115) en 1.0 o gatearlos por `CityAccessConfig`; mantener Experimentación/Maestría/Niveles. | `Scripts/Managers/ContextualTutorialManager.cs:22-28,39-42,76-84,106-115` |
| 6 | `CityAccessConfig` (gate) | CONFIGURADO PARA BLOQUEAR CIUDAD EN 1.0 | `CityAccessConfig.Instance` (Resources load L63; default si no hay asset) | Aviso "La ciudad abre pronto..." en puerta, HUD y teléfono; puerta de salida bloqueada ("Termina el tutorial para salir a Vicuña") | Es el propio gate | Mantener bloqueada en 1.0; crear `.asset` solo cuando Dirección decida abrir; documentar que capítulos 13–24 y tutoriales de ciudad quedan en segundo plano hasta entonces. | `Scripts/Core/CityAccessConfig.cs:11-19,35-40,63-75,86-105` |

---

## 3. Detalle por sistema

### 3.1 `CampaignContract` — contrato canónico truncado en CH12

`CampaignContract.InitializeDefaultContract()` registra **solo capítulos CH01–CH12** y emite el log `"CH01-CH12"` al terminar. Existen 23 archivos de capítulo (`Chapter01_02_PrimerFuego` combina CH01+CH02; `Chapter03`…`Chapter24` individuales), por lo que los capítulos **CH13–CH24 no tienen entrada en el contrato canónico**. Ese es el hallazgo principal de esta auditoría: mismatch entre contrato y capítulos existentes.

- Estado: PARCIAL.
- Depende de ciudad: No.
- Recomendación: Mantener de fondo CH01–CH12; extender contrato a CH13–CH24 o desactivar capítulos sin contrato en 1.0. No borrar nada (regla de la tarjeta).

Citas: `Scripts/Narrative/CampaignContract.cs:113-305` (registro CH01–CH12), `:304` (log `"CH01-CH12"`).

### 3.2 Capítulos 01–24 — bus narrativo operativo, capítulos 13–24 huérfanos de contrato

`ChaptersInitializer.cs:108-235` inicializa los 24 capítulos al arrancar. El bus narrativo `ChapterGameEvents` (`Scripts/Narrative/ChapterGameEvents.cs:15,22`) es independiente de `Core.GameEvents`; `ChapterEventBridge.cs:23` traduce eventos reales (`TriggerGoldChanged`, `TriggerLevelUp`, `TriggerCustomerServed`, `TriggerOrderStarted/Completed`, `TriggerRecipeStarted/Cooked`, `TriggerRecipeMasteryUpgraded`, `TriggerInventoryChanged`, `TriggerGameMinuteChanged`, `TriggerChapterUnlocked`) al bus narrativo. El puente es creado por `RestaurantBootstrap.EnsureCampaignSystem()` en `RestaurantBootstrap.cs:247-250`.

Ningún capítulo consulta `CityAccessConfig` (sin gate de ciudad en `CanActivate`; gates: receta ordenable, nivel, flags narrativas — DEDUCED de lectura previa).

- Estado: EXISTENTES PERO SIN CONTRATO PARA 13–24.
- Depende de ciudad: No.
- Recomendación: Mantener de fondo; completar registro en contrato o desactivar en 1.0.

Citas: `Scripts/Narrative/Chapters/ChaptersInitializer.cs:108-235`; `Scripts/Narrative/ChapterGameEvents.cs:15,22`; `Scripts/Narrative/ChapterEventBridge.cs:23,89-185`; `Scripts/Core/RestaurantBootstrap.cs:247-250`.

### 3.3 `StoryEpisodes` — definiciones cargadas, servicio sin conexión a clientes

`StoryEpisodeService.cs` (`Scripts/StoryEpisodes/StoryEpisodeService.cs`, 920 L) suscribe a `Core.GameEvents` (L67-72) y su `CanActivate` (L212-264) tiene gates de receta ordenable, nivel y flags narrativas, **sin gate de ciudad**. Seis handlers de integración están vacíos (L874-918): `OnCustomerOrderedHandler`, `OnCustomerServedHandler`, `OnCustomerLeftHandler`, `OnRecipeMasteryUpgradedHandler`, `OnQuestCompletedHandler`, `OnMealIntervalChangedHandler` — todos con comentario "Implementación pendiente de integración en `CustomerController`".

`StoryEpisodeDefinitions.cs` (`Scripts/StoryEpisodes/`, 218 L) define 40 stories cargadas desde `Resources/Narrative/historias_40_datos` (JSON).

- Estado: INACOMPLETO — como el servicio nunca recibe eventos de `CustomerController`, el jugador nunca ve un episodio completarse automáticamente desde este sistema.
- Depende de ciudad: No.
- Recomendación: Conectar los 6 handlers con `CustomerController.EpisodeOrderId` o desactivar el servicio en 1.0; conservar las definiciones de los 40 episodios.

Citas: `Scripts/StoryEpisodes/StoryEpisodeService.cs:67-72,212-264,874-918`; `Scripts/StoryEpisodes/StoryEpisodeDefinitions.cs`.

### 3.4 `MiracleQuest` — funcional, aislado, sin gate de ciudad

`NicoMiracleFragmentWorldGate.cs` (`Scripts/MiracleQuest/`, 104 L): `CanonicalQuestId = "quest_nico_tres_fragmentos"` (L19), `minimumPlayerLevel = 12` (L23). `HasAcceptedActiveQuest()` (L56-66) requiere `SaveManager`, `QuestManager`, nivel ≥ 12 y la quest aceptada no completada. `TryCollect` (L83-102) emite `GameEvents.TriggerQuestProgressMade(CollectIngredients, "nico_fragmento", 1)` (L98) y marca el save como sucio. `NicoMiracleFragmentPickup.cs` (72 L) oculta visuales/colliders hasta que la misión esté aceptada (`SetWorldVisible(false)` en `Awake` L34) y permite recolección por proximidad (`Interact` L60-68).

No hay referencia a `CityAccessConfig` en ningún archivo de `MiracleQuest` (DEDUCED: depende de `QuestManager` y nivel 12, no de ciudad).

- Estado: FUNCIONAL PERO AISLADO — coherente con lanzamiento solo restaurante.
- Depende de ciudad: No.
- Recomendación: Mantener de fondo; verificar integración con `QuestManager` en 1.0.

Citas: `Scripts/MiracleQuest/NicoMiracleFragmentWorldGate.cs:19,23,56-66,83-102`; `Scripts/MiracleQuest/NicoMiracleFragmentPickup.cs:60-68`.

### 3.5 `ContextualTutorialManager` — tutoriales de ciudad chocan con ciudad bloqueada

`ContextualTutorialManager.cs` (`Scripts/Managers/ContextualTutorialManager.cs`, 123 L): se auto-instancia via `RuntimeInitializeOnLoadMethod` (L22-28) y suscribe `GameEvents.OnCookingStarted`, `OnDishDelivered`, `OnLevelUp` (L39-42). Emite banners: Experimentación (L66-74), Descubrimiento (L76-84; texto "¡Has interactuado con una pista! Explora Vicuña..." L83), Maestría (L86-94), Niveles (L96-104) y Chef Matías (L106-115). **Chef Matías está gateado por `CityAccessConfig.IsCityAccessAllowed()` (L108)** y su mensaje dice "Chef Matías visita la plaza de Vicuña..." (L114). Con `CityAccessMode.Bloqueada` por defecto, el banner de Chef Matías nunca se muestra en 1.0, y Descubrimiento invita a explorar una ciudad a la que no se puede entrar.

- Estado: OPERATIVO CON CHOQUE DE CIUDAD.
- Depende de ciudad: Sí (Chef Matías gateado L108; Descubrimiento menciona ciudad sin gate L83).
- Recomendación: Desactivar tutoriales de ciudad (Descubrimiento y Chef Matías) en 1.0, o gatear todos por `CityAccessConfig`; mantener Experimentación/Maestría/Niveles (sin dependencia de ciudad).

Citas: `Scripts/Managers/ContextualTutorialManager.cs:22-28,39-42,76-84,106-115`.

### 3.6 `CityAccessConfig` — el gate que cierra la ciudad en 1.0

`CityAccessConfig.cs` (`Scripts/Core/CityAccessConfig.cs`, 155 L): enum `CityAccessMode { Bloqueada=0, PorNivel=1, Abierta=2 }` (L11-19); `mode = CityAccessMode.Bloqueada` por defecto (L40); carga `Resources.Load<CityAccessConfig>("Config/CityAccessConfig")` (L63) y, al no existir el asset, usa `CreateInstance` con `HideFlags.HideAndDontSave` (L67-75) y mensaje por defecto `"La ciudad abre pronto. ¡Sigue haciendo crecer tu restaurante!"` (L36). `IsCityAccessible` (L86-105) devuelve `false` con el motivo de bloqueo.

El asset `.asset` no existe en el repositorio (glob vacío), por tanto el bloqueo aplica desde el arranque. Consumidores del gate: `RestaurantExitDoorTrigger.cs:36,84,118` (puerta de salida al exterior), `ContextualTutorialManager.cs:108` (Chef Matías), `TutorialManager.cs:221,225` (pasos de tutorial), `QuestManager.cs:1601` (descarte de diarias de ciudad), `RecipeDiscoveryWorldBootstrap.cs:81` (fragmentos de recetas de mundo), `PhoneUIController.Missions.cs:514` (teléfono como canal cuando la ciudad está cerrada).

- Estado: CONFIGURADO PARA BLOQUEAR CIUDAD EN 1.0 (línea de lanzamiento "solo restaurante").
- Depende de ciudad: Es el propio gate.
- Recomendación: Mantener bloqueada en 1.0; crear el asset solo cuando Dirección autorice la apertura; documentar que capítulos 13–24 y tutoriales de ciudad quedan en segundo plano hasta entonces.

Citas: `Scripts/Core/CityAccessConfig.cs:11-19,35-40,63-75,86-105`.

---

## 4. Hallazgos principales

1. **Mismatch de contrato:** `CampaignContract` registra solo CH01–CH12 (`Scripts/Narrative/CampaignContract.cs:113-305,304`) pero existen capítulos hasta CH24 (`Scripts/Narrative/Chapters/`, 23 archivos) → capítulos 13–24 sin contrato canónico.
2. **StoryEpisodes sin conexión:** 6 handlers vacíos en `StoryEpisodeService.cs:874-918` → los 40 episodios definidos nunca se completan automáticamente desde el servicio.
3. **Ciudad bloqueada por defecto:** no existe `CityAccessConfig.asset` → `CityAccessMode.Bloqueada` aplica desde el inicio (`CityAccessConfig.cs:40,63-75`) → tutoriales que mencionan Vicuña/Chef Matías chocan (`ContextualTutorialManager.cs:83,108`).
4. **MiracleQuest aislado:** sin gate de ciudad (solo nivel 12 + quest aceptada via `QuestManager`) → seguro para 1.0 solo restaurante (`NicoMiracleFragmentWorldGate.cs:23,56-66`).
5. **Bus narrativo operativo:** `ChapterEventBridge` está wired en `RestaurantBootstrap.cs:247-250`, pero capítulos no se registran en contrato más allá de CH12.

---

## 5. Propuesta por sistema (1.0, sin borrar nada)

| Sistema | Propuesta |
|---------|-----------|
| `CampaignContract` | Mantener de fondo (CH01–CH12). Extender contrato a CH13–CH24 o desactivar capítulos sin contrato en 1.0. |
| Capítulos 01–24 | Mantener de fondo. |
| `StoryEpisodes` | Desactivar en 1.0 (o conectar handlers a `CustomerController`). |
| `MiracleQuest` | Mantener de fondo (sin gate de ciudad). |
| `ContextualTutorialManager` | Desactivar tutoriales de ciudad en 1.0 (Descubrimiento, Chef Matías). |
| `CityAccessConfig` | Mantener bloqueada en 1.0; mapear consumidores (puerta, tutoriales, diarias, descubrimientos, teléfono). |

---

## 6. Supuestos

- Rutas de `CampaignContract` y `ChaptersInitializer` verificadas en rondas previas de esta auditoría (checkpoint VDC-L3-06); no releídas en esta ronda.
- Ausencia de `CityAccessConfig.asset` verificada por glob vacío de `Resources/Config/CityAccessConfig*`.
- Los capítulos no consultan `CityAccessConfig` (DEDUCED de lectura previa de `CanActivate`: gates son receta ordenable, nivel y flags narrativas).
- MiracleQuest depende de `QuestManager` y nivel 12, no de ciudad (DEDUCED: ninguna referencia a `CityAccessConfig` en `Scripts/MiracleQuest/`).

---

## 7. Pendientes / no hecho

- Dirección/propietario debe decidir: apertura de ciudad (crear `CityAccessConfig.asset` con `PorNivel`/`Abierta`) y registro de capítulos CH13–CH24 en el contrato canónico.
- No se ejecutó Unity ni la suite EditMode (tarea de solo auditoría).
- No se creó ni modificó código, assets, escenas, `.meta`, `SaveData.cs`; no hay operaciones de git.

---

## 8. Archivos de referencia

- `Reports/L4_12/AGY/VDC-L3-06.md` — este informe.
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` — entrada de bitácora agregada al final.
- `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md:168` — tarjeta de origen.
