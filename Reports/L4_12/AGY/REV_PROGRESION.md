# REV_PROGRESION.md — Informe de Regresiones (Antigravity)

**Tarea:** TAREA REV_PROGRESION (Villa del Chef)  
**Alcance:** Revisión de sólo lectura (sin editar código) de los dos arreglos de Antigravity documentados en `Reports/L4_12/AGY/QA_PROGRESION_MISIONES.md`.  
**Veredicto general:** Ambos arreglos están correctamente aplicados y no se detectan regresiones en los cuatro puntos revisados (modal de nivel, sincronización retroactiva de maestría, doble pago al recargar, misiones de ciudad). Los hallazgos pendientes del checkpoint se descartan como falsos positivos tras verificación en código.

---

## 1. Contexto

Los dos arreglos revisados:

| ID | Arreglo | Archivo | Líneas |
|----|---------|---------|--------|
| Bug 1 | LevelUpModalUI no se autocierra en el frame en que se abre | `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs` | 169, 182 |
| Bug 2 | Sync retroactivo de progreso de maestría (`ReachRecipeStars`, `MasterRecipe`) | `Assets/_Projet/Scripts/Managers/QuestManager.cs` | 1881-1890 |

---

## 2. Bug 1 — LevelUpModalUI autocierre (aplicado y sin regresiones)

### 2.1 Verificación del arreglo

`Assets/_Projet/Scripts/UI/LevelUpModalUI.cs`

- Línea 169: `HandleLevelUp` establece `openedFrame = Time.frameCount`.
- Líneas 182-185: `LateUpdate` condiciona el cierre a `Time.frameCount > openedFrame`, por lo que el modal **no puede cerrarse en el mismo frame en que se abre**.
- Líneas 118-120: `claimButton.onClick` → `Close()` (elimina listeners previos y añade `Close`).
- `Close()` (línea 202-205) es idempotente (`panelRoot.SetActive(false)`).

### 2.2 Regresiones revisadas y descartadas

#### a) Modal que ya no se cierra — DESCARTADO (no es regresión)

El cierre ocurre en el frame **siguiente** al de apertura, siempre que se pulse Escape (`EscapeRouter.TryConsume`) o se haga clic **fuera** del rectángulo del panel (`RectangleContainsScreenPoint` devuelve `false`). Clic **dentro** del panel no cierra (por diseño: requiere el botón "Cerrar ×"). Comportamiento intencional, no bloqueo.

#### b) Dos modales apilados al subir dos niveles seguidos — DESCARTADO (falso positivo)

- `LevelUpModalUI` es un singleton (`Awake` destruye duplicados), por lo que no puede haber dos instancias de `panelRoot` activas a la vez.
- `ProgressionManager.AddExperience` (`Assets/_Projet/Scripts/Progression/ProgressionManager.cs`, línea 158) dispara `OnLevelUp()` **una sola vez por llamada**, incluso cuando el bucle `while` sube varios niveles de nivel (líneas 141-146). Por tanto, un salto de varios niveles genera un único evento y un único modal con la información del nivel final. No hay apilamiento.

#### c) Bloqueo táctil en móvil — DESCARTADO (no es regresión, comportamiento por diseño)

- `bg.raycastTarget = true` (línea 94) hace que el fondo del modal bloquee toques/clics sobre el mundo detrás del panel. Esto es intencional: un modal debe acaparar la interacción mientras está visible.
- `TouchInputManager` (`Assets/_Projet/Scripts/Input/TouchInputManager.cs`) audita cada toque con `EventSystem.current.IsPointerOverGameObject(touchId)` (líneas 89, 274, 484), así que un toque iniciado sobre el modal **no se transfiere a la cámara**. No hay fuga de entrada táctil al mundo.
- No se usa `EventSystem.IsPointerOverGameObject` de forma omitida en el modal; el cierre por toque exterior ya cubre el caso de clic fuera del panel.

#### d) Protección contra modales apilados — OBSERVACIÓN (no es regresión del arreglo)

`HandleLevelUp` activa `panelRoot` sin verificar si ya hay un modal abierto. Dado que es un singleton y `AddExperience` dispara `OnLevelUp` una sola vez, en la práctica no se apilan. Si en el futuro se llamara a `HandleLevelUp` desde dos orígenes distintos en el mismo frame, el segundo llamado sobrescribiría el texto y reiniciaría `openedFrame` (mismo frame), retrasando un frame el cierre por toque exterior. No es una regresión del arreglo actual; se menciona como nota de diseño.

---

## 3. Bug 2 — Sincronización retroactiva de maestría (aplicado y sin regresiones)

### 3.1 Verificación del arreglo

`Assets/_Projet/Scripts/Managers/QuestManager.cs`, método `SyncOneTimeQuestProgress()` (línea 1847)

- Líneas 1881-1884: caso `QuestType.ReachRecipeStars` consulta `RecipeMasteryManager.Instance.GetStars(q.questData.targetID)` con guardia nula en `RecipeMasteryManager.Instance` y `targetID`.
- Líneas 1886-1890: caso `QuestType.MasterRecipe` consulta `RecipeMasteryManager.Instance.IsRecipeMastered(q.questData.targetID)` con guardia nula equivalente.

### 3.2 Regresiones revisadas y descartadas

#### a) Auto-completo de misiones y pago automático sin cobrar — DESCARTADO (falso positivo)

`SyncOneTimeQuestProgress()` **solo avanza `currentProgress`** (línea 1900) cuando `q.currentProgress < targetProgress` (línea 1897) y, únicamente si la misión pasa a estar lista para cobrar, emite `GameEvents.TriggerQuestReadyToClaim(q.questData)` (línea 1904).

- No llama a `CompleteQuest` en ninguna ruta.
- No suma monedas, gemas ni reputación directamente.
- Los suscriptores de `OnQuestReadyToClaim` (`QuestUI`, `QuestHUDTrackerUI`, tests) solo manejan notificación de UI, nunca pago.
- El pago real ocurre solo en `QuestManager.CompleteQuest`, invocado desde `PhoneUIController.Missions.cs` (línea 858) bajo el guardia `claimTriggered`.

#### b) Doble pago al recargar — DESCARTADO (falso positivo)

- Línea 1857: `SyncOneTimeQuestProgress` salta misiones `q.isCompleted || !q.isAccepted`. Una misión ya cobrada y completada no se vuelve a tocar.
- Línea 1897: solo avanza progreso si `currentProgress < targetProgress`. Al recargar, el progreso ya está en el objetivo, por lo que no entra en el bloque ni marca `changed = true`, ni llama a `SyncToSave()` (líneas 1909-1912).
- `claimTriggered` en `PhoneUIController.Missions.cs` (líneas 845-861) evita un segundo cobro de la misma misión en una sola sesión.
- Test `Quest_ClaimReward_GoldAndReputation_OnceOnly_AndPersistsOnReload` (`ProgresionMisionesFlujoEditModeTests.cs`, líneas 122-151) valida: no se paga antes de cobrar, segundo cobro no duplica, y tras `ReloadQuestsFromSave` la misión permanece `Completada`.

#### c) Orden de persistencia en `CompleteQuest` — OBSERVACIÓN (sin cambio)

`CompleteQuest` llama a `SyncToSave()` (línea ~1499) antes de emitir eventos de recompensa. Esto ya existía antes del arreglo y no se modifica. Es seguro porque el cobro está protegido por `claimTriggered` y el estado `isCompleted` evita reprocesamiento.

---

## 4. Misiones de la ciudad — sin desbloqueos indebidos

- `CityAccessConfig` (`Assets/_Projet/Scripts/Core/CityAccessConfig.cs`, línea 40): `mode = CityAccessMode.Bloqueada` por defecto; `IsCityAccessAllowed(out _)` retorna `false` cuando no hay asset override.
- `PhoneUIController.IsCityAccessLockedForPhone()` retorna `true` con la configuración por defecto (validado en test `PhoneMissions_TabsFilter_AndCityRemainsLocked`, línea 157).
- Las misiones diarias de ciudad (`QuestType.StartMerchantMission` / categoría `Diaria`) se filtran y quedan ocultas mientras la ciudad esté bloqueada (test, línea 191: `diarias.Count == 0`).
- `SyncOneTimeQuestProgress` no toca `CityAccessConfig` ni desbloquea misiones de ciudad. **Sin regresión.**

---

## 5. Resumen de hallazgos

| Área | Hallazgo | Gravedad | Estado |
|------|----------|----------|--------|
| LevelUpModalUI autocierre | Arreglo aplicado correctamente (líneas 169, 182) | — | OK |
| Modales apilados | Imposible en la práctica (singleton + un `OnLevelUp` por `AddExperience`) | — | Falso positivo descartado |
| Bloqueo táctil móvil | `raycastTarget` por diseño; `TouchInputManager` audita toques sobre UI | — | Falso positivo descartado |
| Sync maestría `ReachRecipeStars` / `MasterRecipe` | Arreglos aplicados con guardia nula (líneas 1881-1890) | — | OK |
| Auto-pago por sincronización | `SyncOneTimeQuestProgress` solo avanza progreso y emite evento; no paga | — | Falso positivo descartado |
| Doble pago al recargar | Guardia `isCompleted` + `currentProgress < targetProgress` + `claimTriggered` | — | Falso positivo descartado |
| Misiones de ciudad desbloqueadas | `CityAccessConfig` sigue `Bloqueada`; diarias filtradas | — | Falso positivo descartado |
| Observación de diseño | `HandleLevelUp` no verifica modal previo (singleton lo mitiga) | Baja | Nota, no regresión |

---

## 6. Correcciones sugeridas

Ninguna corrección de código es obligatoria: ambos arreglos de Antigravity están aplicados y no hay regresiones confirmadas.

Sugerencia opcional (baja prioridad, fuera del alcance de este arreglo): si se desea blindar `HandleLevelUp` contra llamadas repetidas mientras el modal ya está abierto, añadir una comprobación al inicio de `HandleLevelUp` (`Assets/_Projet/Scripts/UI/LevelUpModalUI.cs`, línea 162) que salga temprano si `panelRoot.activeInHierarchy` y el nivel no ha cambiado. Esto es una mejora de robustez, no una corrección de regresión.

---

**Archivos inspeccionados (solo lectura):**
- `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs`
- `Assets/_Projet/Scripts/Managers/QuestManager.cs`
- `Assets/_Projet/Scripts/Progression/ProgressionManager.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`
- `Assets/_Projet/Scripts/Core/CityAccessConfig.cs`
- `Assets/_Projet/Scripts/Input/TouchInputManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/ProgresionMisionesFlujoEditModeTests.cs`

**Conclusión:** No se detectan regresiones. Los cuatro puntos pendientes del checkpoint (modales apilados, bloqueo táctil móvil, doble pago en recarga, misiones de ciudad desbloqueadas) se descartan como falsos positivos tras verificación en código. El informe está listo para entrega sin modificar ningún archivo de código.
