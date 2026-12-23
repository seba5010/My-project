# FIX_CAPITULOS_WIRING (L4_12 / AGY)

**Alcance:** cableado de CH13 (misiones) y CH14 (logros); CH16 solo documentación.
**Archivos editados:** `Assets/_Projet/Scripts/Narrative/ChapterEventBridge.cs`, `Assets/_Projet/Scripts/Narrative/Chapters/Chapter13_SistemaMisiones.cs`, `Assets/_Projet/Scripts/Narrative/Chapters/Chapter14_LogrosTrofeos.cs` y la prueba nueva `Assets/_Projet/Scripts/Core/Editor/CapitulosWiringEditModeTests.cs`.
**No tocado:** `QuestSO.cs`, `QuestManager.cs`, `SaveData`/`Save/`, escenas, arte, economía, precios, tiempos ni el `QuestSO` original. No se ejecutó Unity ni git.

---

## 1. Hallazgos verificados (archivo:línea)

| # | Hallazgo | Evidencia | Estado |
|---|---|---|---|
| 1 | CH13 no avanzaba: el bus narrativo tenía los eventos pero nadie los emitía. | Definiciones `ChapterGameEvents.cs:95-100`; único consumidor `Chapter13_SistemaMisiones.cs:74` y `:89`; el bridge anterior ignoraba la misión real (`ChapterEventBridge.cs:176-181` antes del fix). `grep TriggerMissionStarted` solo mostraba definición/consumidor. | **Confirmado y corregido** |
| 2 | CH14 no avanzaba: `ActualizarProgresoLogro` no tenía callers de producción. | Definición `Chapter14_LogrosTrofeos.cs:306`; únicos usos en prueba `ChapterCampaignResumeEditModeTests.cs:163` y `:171`. `grep Achievement/Logros/Trofeo` no muestra otro sistema de logros fuera de CH14. | **Confirmado: no hay sistema real externo; no se inventa wiring** |
| 3 | CH16 no avanza porque nadie invoca los minijuegos. | `Chapter16_MiniJuegosOpcionales.JugarMiniJuego` (`Chapter16_MiniJuegosOpcionales.cs:150`) no tiene callers (`grep JugarMiniJuego` = solo definición). | **Confirmado; solo documentado** |
| 4 | La fuente real de misiones es `GameEvents.OnQuestCompleted`, emitida al **cobrar** la misión (después de persistir recompensa). | `GameEvents.cs:147-148`; emisión en `QuestManager.CompleteQuest` (`QuestManager.cs:1465`), tras `SyncToSave()` (`:1462`) y antes de `RaiseQuestsChanged()` (`:1467`). | **Verificado y usado** |
| 5 | El cambio de diario real es `QuestManager.OnQuestsChanged`; sirve para contar activas sin inventar eventos. | Declaración `QuestManager.cs:77`; emisión central `RaiseQuestsChanged()` (`:1602`) llamada también al cargar (`:1216`), aceptar arco (`:653`), progresar (`:1357`) y completar (`:1467`). | **Verificado y usado** |
| 6 | Clasificación canónica de misión de ciudad: `QuestManager.IsCityBoundDailyQuest`. | `QuestManager.cs:1884-1898` (solo diarias con tipos de comerciante/mundo); acceso `CityAccessConfig.IsCityAccessAllowed` (`CityAccessConfig.cs:108-111`). Las misiones de arco normal se aceptan por teléfono y no se clasifican como ciudad. | **Verificado y usado** |
| 7 | El comentario previo del bridge («CH13 gestiona su propio catálogo; no se mezclan») ya no era cierto. | `ChapterEventBridge.cs:179-180` (texto anterior). CH13 consume `MissionSO` del bus común. | **Falso supuesto corregido** (comentario obsoleto) |

No se encontraron falsos positivos adicionales que ameritaran revertir: los conteos negativos de «activas» sí eran posibles (`totalMisionesActivas--` sin clamp) y se corrigieron.

---

## 2. Cambios realizados

### `ChapterEventBridge.cs`
- Suscripción **idempotente** (`subscribed`): llamar `Subscribe()` dos veces (Awake + pruebas/scene reload) ya no duplica handlers.
- `HandleQuestCompleted(QuestSO)` (`:221`) ahora traduce la misión real al bus narrativo mediante un **adaptador estable `QuestSO → MissionSO`** cacheado por `questID` (`ResolveMissionAdapter`, `:288`) y emite `ChapterGameEvents.TriggerMissionCompleted` con `reward = 0`: la recompensa real ya la pagó `QuestManager` y no se propaga para que ningún suscriptor pueda pagarla dos veces.
- `HandleQuestsChanged` (`:238`): sincroniza misiones activas reales con `TriggerMissionStarted`. En la **primera lectura (carga de partida / recarga de escena) solo siembra la línea base**, porque CH13 ya restauró sus activas del save; después solo suma IDs nuevos. `SeedActiveQuestBaselineIfLoaded` (`:79`) cubre el caso de un bridge creado tarde (diario ya cargado).
- `IsCityLockedQuest` (`:277`): excluye diarias de ciudad cuando `CityAccessConfig` está bloqueada. Una misión de ciudad ya vista se marca como conocida para que al abrir la ciudad no se recuente como nueva.
- `OnDestroy` limpia adaptadores (`Destroy`/`DestroyImmediate` según `Application.isPlaying`) y desuscribe también `QuestManager.OnQuestsChanged`.

### `Chapter13_SistemaMisiones.cs`
- `MissionSO` gana `missionID` (`:259`) para deduplicar por identidad estable.
- `Initialize` (`:44`) desuscribe antes de suscribir (`:58-61`), evitando doble conteo al re-inicializar; reconcilia el umbral con `CheckCH13Progress()` (`:65`) para partidas que ya lo cumplían.
- `OnMissionStarted` (`:74`) registra la misión una sola vez.
- `OnMissionCompleted` (`:89`) ignora misiones ya completadas, marca la entrada persistida y solo decrementa activas si realmente existía como activa (con `Mathf.Max(0, ...)`).
- `BuscarMision` (`:129`), `PersistirProgreso` (`:164`) y clamp de conteos: reabrir/recargar no duplica progreso ni vuelve a emitir el unlock (guard `ch13Unlocked`).

### `Chapter14_LogrosTrofeos.cs`
- Nota de wiring documentada en la cabecera (`:13-17`): no existe sistema externo de logros; no se inventan correspondencias evento→logro.
- Reconciliación al reabrir (`:101-112`): `totalLogrosDesbloqueados = max(persistido, desbloqueados reales)` y recálculo de `progresoGeneral`, sin duplicar; `CheckCH14Progress()` se reconcilia una vez.
- `CalcularProgresoGeneral` (`:367`) protegido contra lista vacía.

### CH16 (solo documentación)
- `JugarMiniJuego` (`Chapter16_MiniJuegosOpcionales.cs:150`) sigue sin caller. No se inventó UI ni sistema de minijuegos; queda pendiente de que el sistema dueño lo invoque.

---

## 3. Por qué no duplica al reabrir o recargar

- El progreso de CH13 se persiste inmediatamente en `SaveData.totalMisionesCompletadas` / `listaMisiones` y se deduplica por `missionID`.
- La lista de activas se siembra sin emitir eventos en la primera sincronización tras carga; solo se emiten IDs nuevos.
- `QuestManager` solo emite `OnQuestCompleted` al cobrar y una misión completada no vuelve a cobrarse tras recargar (`QuestManager.cs:1369` guarda `isCompleted`).
- CH13/CH14 desbloquean con guard `ch13Unlocked`/`ch14Unlocked`, por lo que un reinicio no repite el evento de recompensa de capítulo.
- El bridge nunca otorga oro/XP: la recompensa sigue siendo responsabilidad exclusiva de `QuestManager`.

---

## 4. Prueba EditMode nueva

`Assets/_Projet/Scripts/Core/Editor/CapitulosWiringEditModeTests.cs` (`[Category("VDC_L4_12_FIX_CAPITULOS_WIRING")]`):
1. Una misión real completada suma a CH13 una vez aunque `Subscribe` se invoque dos veces, y el bridge reenvía recompensa `0` (no repaga).
2. Re-inicializar CH13 no duplica el conteo de la misma misión.
3. Misión de ciudad bloqueada no cuenta; al abrir la ciudad sí cuenta.
4. La sincronización de activas siembra línea base al cargar y solo suma misiones nuevas una vez.
5. CH14 reconcilia su conteo al reabrir sin duplicar.

**Ejecución de pruebas:** no ejecutada (la tarea prohíbe ejecutar Unity en este entorno).

---

## 5. Pendientes documentados

- **CH14:** sin sistema de logros real externo. Para conectarlo hace falta que el sistema dueño defina la semántica de cada `TipoLogro` (p. ej. recetas únicas vs. platos totales, oro acumulado vs. saldo) y exponga eventos confiables. No se inventó.
- **CH16:** `JugarMiniJuego` sigue sin invocación desde UI/sistema de minijuegos.
- **Carga de otra partida en la misma sesión:** el bridge no re-siembra su línea base en `SaveManager.OnLoadGame`; al ser una operación poco frecuente y fuera del alcance pedido, no se modificó. Una recarga de escena o reapertura completa sí queda cubierta.
- **Abandono de misión sin completar:** `QuestManager` no emite un evento específico de abandono; el conteo de activas de CH13 podría quedar alto (no afecta desbloqueos ni recompensas).
