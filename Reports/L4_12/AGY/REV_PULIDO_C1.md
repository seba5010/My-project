# REV_PULIDO_C1 — Informe de revisión de código (solo lectura)

**Proyecto:** Villa del Chef  
**Ámbito:** Revisión estática de los cambios de `Reports/L4_12/AGY/FIX_PULIDO_C1.md` y `Reports/L4_12/AGY/FIX_PASS83.md` sobre los 4 archivos UI afectados.  
**Directorio de trabajo:** `D:\escritorio\juego creado\My project`  
**Reglas aplicadas:** AGENTS.md — solo lectura de `.cs`, sin Unity, sin git, sin edición de código.  
**Salida:** este archivo (`Reports/L4_12/AGY/REV_PULIDO_C1.md`).

---

## 1. Resumen ejecutivo

Se revisaron estáticamente los cambios de los dos informes de referencia contra los 4 archivos fuente UI. No se encontró ningún bug funcional en los cambios revisados: el volumen de radio se aplica en tiempo real, la receta ya conocida se captura antes de completar la misión, los textos de UI en los archivos revisados respetan el mínimo de 14 pt (R28), el `LateUpdate` del botón de almacén de respaldo no afecta al botón de escena, y las pruebas EditMode no cambian expectativa. Se documenta una observación menor de rendimiento (no bug) y se señalan textos < 14 pt en archivos **fuera del scope** de esta revisión.

Archivos revisados (solo lectura):
- `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.Apps.cs`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- `Assets/_Projet/Scripts/UI/HUDController.cs`

---

## 2. Tarea 1 — Receta ya conocida al cobrar encargos (Missions.cs)

### 2.1 ¿Qué cambiaron los informes?

- `PhoneUIController.Missions.cs:445-457` — helper `IsRecipeRewardAlreadyUnlocked(QuestSO)` que resuelve la receta visible con `QuestManager.ResolveVisibleRecipeReward` y consulta si ya está desbloqueada.
- `PhoneUIController.Missions.cs:828-838` — captura `recipeAlreadyUnlocked` **antes** de `manager.CompleteQuest(quest)` y lo pasa a `ShowMissionRewardSummary(data, quest, recipeAlreadyUnlocked)`.
- `PhoneUIController.Missions.cs:460, 482-488` — `ShowMissionRewardSummary` solo muestra "Receta desbloqueada" cuando `questData.unlockedRecipeReward != null && !recipeAlreadyUnlocked` y `visibleReward != null` (guarda de null en línea 485).

### 2.2 Veredicto: CORRECTO, no es bug

**Escenario verificado:** Jugador cobra un encargo cuya recompensa es una receta que ya conocía.  
- `IsRecipeRewardAlreadyUnlocked` (línea 445-457) devuelve `true` antes de `CompleteQuest`.  
- `ShowMissionRewardSummary` (línea 482) entra en la rama pero la condición `!recipeAlreadyUnlocked` es `false`, por lo que no se muestra texto duplicado de "Receta desbloqueada".  
- La guarda `visibleReward != null` (línea 485) protege contra `NullReferenceException` si `ResolveVisibleRecipeReward` devolviera `null` en la segunda llamada (línea 484).

**Riesgo menor (no bug):** `ResolveVisibleRecipeReward` se llama dos veces (líneas 448 y 484). Si devolviera resultados inconsistentes entre llamadas, podría haber inconsistencia entre el booleano capturado y lo que se muestra. Estáticamente no hay evidencia de eso; la doble llamada es inofensiva porque la segunda está protegida por `visibleReward != null`.

**Pruebas EditMode:** `PhoneMissionsTabEditModeTests.cs:228-271` usa una misión sin `unlockedRecipeReward`, por lo que `IsRecipeRewardAlreadyUnlocked` retorna `false` de inmediato (línea 447 de `Missions.cs`) y no hay aserción sobre texto de recompensa. Seguro.

---

## 3. Tarea 2 — Volumen de Radio (Apps.cs / PauseMenuUI.cs)

### 3.1 ¿Qué cambiaron los informes?

- `PhoneUIController.Apps.cs:27` — `RadioVolumePrefsKey` comparte clave con `CustomRadioManager` (R29).
- `PhoneUIController.Apps.cs:694-699` — `GetSavedRadioVolume()` lee `radio.Volume` si la radio existe, o `PlayerPrefs` como respaldo.
- `PhoneUIController.Apps.cs:701-717` — `SetRadioVolumeSetting(float)` aplica `radio.SetVolume(clamped)` a `CustomRadioManager.Instance` cuando existe (línea 708); si no existe, persiste en `PlayerPrefs` con guarda `Application.isPlaying`.
- `PauseMenuUI.cs:306-309` — `CreateVolumeRow` para "Radio" usa `GetSavedRadioVolume()` / `SetRadioVolumeSetting`.
- `PauseMenuUI.cs:768-785` — `SyncVolumeControls()` refresca slider + label al abrir pausa.
- `PauseMenuUI.cs:811` — `Pause()` llama `SyncVolumeControls()`.

### 3.2 Veredicto: CORRECTO, no es bug

**Escenario verificado:** Usuario mueve el deslizador de Radio en el menú de pausa.  
- El invocador del slider llama `SetRadioVolumeSetting(v)` (línea 701-717), que aplica `radio.SetVolume(clamped)` **en tiempo real** (línea 708). La radio cambia de volumen inmediatamente, no solo al reiniciar.  
- Al reabrir la pausa, `Pause()` → `SyncVolumeControls()` lee `GetSavedRadioVolume()` que devuelve `radio.Volume` (línea 696-697), por lo que el slider refleja el valor actual.  
- Si `CustomRadioManager` no existe (ej. fuera de juego), se guarda en `PlayerPrefs` para la próxima sesión (línea 715).

**Conclusión:** La hipótesis inicial de "volumen no aplicado en tiempo real" se **descarta**: `SetRadioVolumeSetting` sí aplica el volumen a `CustomRadioManager.Instance.SetVolume` cuando la radio está viva.

### 3.3 Pausa / reanudación de radio (PauseMenuUI.cs)

- `Pause()` (línea 793-812): llama `SyncVolumeControls()` (768-785) y `radio.SetMenuPaused(true)` (línea ~799-800). Correcto.  
- `ReleasePause()` (línea ~822-823): reanuda la radio. Correcto.

---

## 4. Tarea 3 — Tipografía (R28, mínimo 14 pt)

### 4.1 Archivos dentro del scope de esta revisión

Se buscó todo uso de `AddLabel`, `ApplyCozyStyle` y `UIFontHelper` en los 4 archivos. Tamaños mínimos encontrados:

| Archivo | Tamaños de texto encontrados | Mínimo |
|---|---|---|
| `PhoneUIController.Missions.cs` | 14, 15, 17, 18, 19 | **14 pt** |
| `PhoneUIController.Apps.cs` | 14, 15, 16, 17, 18 | **14 pt** |
| `PauseMenuUI.cs` | 14, 16 (línea 461, 692-694) | **14 pt** |
| `HUDController.cs` | 14, 15, 16, 17 | **14 pt** |

**Veredicto: CUMPLE R28.** Ningún texto en los 4 archivos revisados usa menos de 14 pt. Ejemplos canónicos:
- `Missions.cs:477,480,486` — `AddLabel(..., 15, ...)` para reputación, relación y receta desbloqueada.
- `Missions.cs:783,799` — `AddLabel(..., 14, ...)` para progreso y recompensa.
- `Apps.cs:541,550,559` — etiquetas de volumen (Música/Radio/Efectos) a 15 pt.
- `PauseMenuUI.cs:692-694` — `CreateText` para el label de volumen de radio a 16 pt.
- `HUDController.cs:262,777` — `ApplyCozyStyle(..., 14, ...)` para XP y etiqueta del botón de almacén de respaldo.

### 4.2 Archivos fuera del scope (no modificados por los informes de referencia)

Se encontraron textos menores a 14 pt en otros archivos UI que **no están en el alcance de FIX_PULIDO_C1 ni FIX_PASS83**, por lo que no se reportan como hallazgos de esta revisión:
- `PhoneUIController.cs:2837` (12 pt), `:2871` (12 pt), `:3099` (13 pt), `:3218` (13 pt), `:3219-3220` (11 pt), `:3237` (11 pt), `:3356` (12 pt), `:3358` (11 pt), `:3455` (11 pt)
- `PhoneUIController.Mapa.cs:161` (13 pt), `:501` (12 pt)
- `PhoneUIController.Multijugador.cs:94` (13 pt)

Estos archivos no fueron tocados por los cambios revisados; cualquier corrección de tipografía en ellos corresponde a una tarea separada.

---

## 5. Tarea 4 — LateUpdate y botón de almacén de respaldo (HUDController.cs)

### 5.1 ¿Qué cambiaron los informes?

- `HUDController.cs:209` — `presentation.Configure(this, ...)` se ejecuta **antes** del bloque de fallback (`CreateFallbackStorageButton` en líneas 211-214).
- `HUDController.cs:320-324` — `LateUpdate()` solo ejecuta `ApplyFallbackStorageButtonLayout` si `storageButtonIsFallback && storageButton != null`.
- `HUDController.cs:751-790` — `CreateFallbackStorageButton()` crea el botón de respaldo, marca `storageButtonIsFallback = true` (línea 783), y **no** llama `RefreshResponsiveLayout()` (líneas 787-788).
- `HUDController.cs:792-802` — `ApplyFallbackStorageButtonLayout()` re-aplica anchors, pivot, posición y tamaño cada frame solo para el fallback.

### 5.2 Veredicto: CORRECTO funcionalmente, observación menor de rendimiento

**Escenario verificado:** Botón de almacén de la escena normal (no fallback).  
- `LateUpdate()` retorna inmediatamente en la línea 322 porque `storageButtonIsFallback` es `false`. Costo nulo. No pisa el botón de escena. **No es bug.**

**Escenario verificado:** Botón de almacén de respaldo (fallback).  
- `LateUpdate()` corre cada frame y re-aplica el mismo layout (anchors `0.5,0`, pivot `0.5,0`, `anchoredPosition (0,80)`, `sizeDelta (100,48)`).  
- **Observación menor (no bug):** aplicar el mismo `RectTransform` layout cada frame tiene un costo de CPU pequeño pero constante mientras el fallback exista. Como el layout es idéntico cada frame, no hay parpadeo visual ni conflicto con el dock (el fallback no pertenece al dock y no se ancla a `(0,1)`). No afecta al botón de escena.

**Conclusión:** El botón de escena normal no se ve afectado. El fallback es autónomo y acotado.

---

## 6. Tarea 5 — Pruebas EditMode

| Prueba | Archivo:línea | Estado | Comentario |
|---|---|---|---|
| Misión sin `unlockedRecipeReward` → `IsRecipeRewardAlreadyUnlocked` retorna `false` | `PhoneMissionsTabEditModeTests.cs:228-271` | Seguro | No hay aserción sobre texto de recompensa; la misión de prueba no define `unlockedRecipeReward`. |
| `ResolveVisibleRecipeReward` sin modificar | `Recetas2EditModeTests.cs:218-234` | Seguro | El método no fue alterado por los informes. |
| `PreservacionLoteFrioEditModeTests` | — | Sin cambios | Sin modificación de expectativas. |
| `HUDRestosEditModeTests` | — | Sin cambios | La expectativa ya validaba el criterio canónico de almacén. |

**Veredicto: NINGUNA PRUEBA EditMode se ve afectada por los cambios revisados.**

---

## 7. Hallazgos consolidados

### 7.1 Bugs reales encontrados

**Ninguno.** Todos los cambios revisados son estáticamente correctos.

### 7.2 Qué está bien (verificado)

| Área | Archivo:línea | Veredicto |
|---|---|---|
| Captura de receta ya conocida antes de `CompleteQuest` | `PhoneUIController.Missions.cs:828-838` | OK |
| Guarda contra receta duplicada / NRE | `PhoneUIController.Missions.cs:482-488` | OK |
| Volumen de radio aplicado en tiempo real | `PhoneUIController.Apps.cs:701-717` (línea 708) | OK |
| Lectura de volumen guardado al reabrir pausa | `PhoneUIController.Apps.cs:694-699` | OK |
| Refresco de sliders al abrir pausa | `PauseMenuUI.cs:768-785, 811` | OK |
| Tipografía >= 14 pt en archivos revisados | Los 4 archivos (véase tabla 4.1) | OK (R28) |
| `LateUpdate` no afecta botón de escena | `HUDController.cs:320-324` | OK |
| Fallback no usa `RefreshResponsiveLayout` | `HUDController.cs:787-788` | OK |
| Pruebas EditMode sin cambios de expectativa | `PhoneMissionsTabEditModeTests.cs`, `Recetas2EditModeTests.cs` | OK |

### 7.3 Observación menor (no bug)

- `HUDController.cs:320-324`: `LateUpdate()` re-aplica el layout del botón de almacén de respaldo cada frame. Costo de rendimiento menor, sin impacto funcional. No se recomienda cambiar a menos que se perfiele como cuello de botella.

### 7.4 Fuera del scope de esta revisión

Textos < 14 pt en `PhoneUIController.cs`, `PhoneUIController.Mapa.cs` y `PhoneUIController.Multijugador.cs` (sección 4.2). Estos archivos no fueron modificados por los informes de referencia y su corrección corresponde a una tarea independiente.

---

## 8. Conclusión

Los cambios de `FIX_PULIDO_C1.md` y `FIX_PASS83.md` son estáticamente válidos. No hay bugs funcionales que bloquear. Se puede proceder con la revisión como aprobada desde el punto de vista de solo lectura estática.