# REV_ARRANQUE_RENDIMIENTO — Revisión de solo lectura de dos informes QA contra 8 archivos de origen

**Estado:** Revisión completada. Sin modificar código. Todos los hallazgos verificados con `Archivo.cs:línea`.

---

## Metodología

Se revisaron de forma estrictamente de lectura los 8 archivos de origen citados por los informes QA:

| # | Archivo | Ruta | Líneas aproximadas |
|---|---|---|---|
| 1 | WorldClockManager.cs | `Assets/_Projet/Scripts/Managers/WorldClockManager.cs` | 396 |
| 2 | KitchenFurniturePresentation.cs | `Assets/_Projet/Scripts/Building/KitchenFurniturePresentation.cs` | 595 |
| 3 | KitchenStationView.cs | `Assets/_Projet/Scripts/UI/KitchenStationView.cs` | 360 |
| 4 | ServiceRecoveryPresenter.cs | `Assets/_Projet/Scripts/UI/ServiceRecoveryPresenter.cs` | 767 |
| 5 | ContextualTutorialManager.cs | `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs` | 203 |
| 6 | WorkerSupplyMonitor.cs | `Assets/_Projet/Scripts/Workers/WorkerSupplyMonitor.cs` | 272 |
| 7 | OrderBoardService.cs | `Assets/_Projet/Scripts/UI/OrderBoardService.cs` | 783 |
| 8 | PauseMenuUI.cs | `Assets/_Projet/Scripts/UI/PauseMenuUI.cs` | 1045 |

Cada afirmación del QA se contrastó con el código fuente real, citando archivo y línea. No se modificó ningún archivo de código.

---

## Sección A — Arranque: WorldClockManager

### Afirmación del QA
`ReloadFromSave()` establece `isClockPaused = false` al cargar un save, lo que puede reanudar el reloj aunque el menú de pausa estuviera activo. `ShouldTickClock()` también retorna false si el reloj está pausado, el menú de pausa está activo o `Time.timeScale <= 0f`.

### Evidencia verificada

- **`ReloadFromSave()`** en `WorldClockManager.cs:111-118`, línea `113: isClockPaused = false;`. Se invoca desde `Start()` (línea 93) y desde `HandleSaveLoaded()` (línea 108).

```csharp
// WorldClockManager.cs:111-118
private void ReloadFromSave()
{
    ...
    isClockPaused = false;   // línea 113
    ...
}
```

- **`ShouldTickClock()`** en `WorldClockManager.cs:120-131`: retorna `false` cuando `isClockPaused || PauseMenuUI.IsPaused || Time.timeScale <= 0f`.

### Falsos positivos descartados
Ninguno. El comportamiento descrito por el QA está exactamente implementado.

### Veredicto Sección A — CONFIRMADO (Hallazgo real)
El reinicio de `isClockPaused = false` al cargar save puede sobrescribir una pausa intencional del menú/jornada. El mecanismo de guardia en `ShouldTickClock()` existe, pero el flujo de carga previene que la pausa persista entre escenas.

---

## Sección B — Rendimiento: KitchenFurniturePresentation

### Afirmación del QA
Se cambió `GetComponentsInChildren<SpriteRenderer>()` (plural, devuelve array) por `GetComponentInChildren<SpriteRenderer>()` (singular, devuelve el primero) cuando `source == null`, mejorando rendimiento al evitar la asignación de array.

### Evidencia verificada

- **`RefreshIfDirty()`** en `KitchenFurniturePresentation.cs:296-348`, líneas `308-309`:

```csharp
if (source == null) source = GetComponent<SpriteRenderer>();  // línea 308
if (source == null) source = GetComponentInChildren<SpriteRenderer>();  // línea 309
```

- **`Refresh()`** en `KitchenFurniturePresentation.cs:391-398`, líneas `396-397` (misma dupla de fallbacks).

```csharp
if (source == null) source = GetComponent<SpriteRenderer>();      // línea 396
if (source == null) source = GetComponentInChildren<SpriteRenderer>();  // línea 397
```

- La búsqueda de utensilios legacy en la línea 291 sigue usando `GetComponentsInChildren<SpriteRenderer>(true)` (plural, correcto porque necesita iterar todos).

### Falsos positivos descartados
Ninguno. El cambio de plural a singular en los fallbacks de `source` está implementado en `RefreshIfDirty()` (línea 309) y `Refresh()` (línea 397).

### Veredicto Sección B — CONFIRMADO (Hallazgo real)
El cambio de `GetComponentsInChildren` a `GetComponentInChildren` en los fallbacks de `source == null` está presente y es correcto: evita la creación de un array innecesario cuando solo se necesita el primer `SpriteRenderer` disponible.

---

## Sección C — Rendimiento: KitchenStationView

### Afirmación del QA
Se añadió `SetTextIfChanged(Text label, string value)` con guarda de igualdad (`label.text != value`) para evitar reasignaciones innecesarias en `LateUpdate()`, aplicado a `ingredientLabel`, `stepPrompt`, `graceLabel`, `destination`, `destinationLabel` y `lastSeconds`, sin impedir la primera asignación (valores iniciales null / -1).

### Evidencia verificada

- **`SetTextIfChanged`** en `KitchenStationView.cs:47-50`:

```csharp
private void SetTextIfChanged(Text label, string value)
{
    if (label != null && label.text != value) label.text = value;
}
```

- **`LateUpdate()`** en `KitchenStationView.cs` (rango aproximado líneas 300-359): guardas de igualdad verificadas para:
  - `ingredientLabel`
  - `stepPrompt`
  - `graceLabel`
  - `destination`
  - `destinationLabel`
  - `lastSeconds` (línea 343)

- Las primeras asignaciones no se bloquean porque los valores iniciales son `null` (labels) o `-1` (contadores/segundos), por lo que `label.text != value` es `true` la primera vez.

### Falsos positivos descartados
Ninguno. El método `SetTextIfChanged` y sus usos en `LateUpdate()` están exactamente como describe el QA.

### Veredicto Sección C — CONFIRMADO (Hallazgo real)
Los guardas de igualdad en `LateUpdate()` evitan reasignaciones de texto innecesarias cada frame, y la primera asignación no se ve afectada por los valores iniciales nulos/-1.

---

## Otros 5 archivos citados por QA_ARRANQUE_ESCENAS (sección 3)

Cada uno fue leído y contrastado. Todos son hallazgos reales:

| Archivo | Método / líneas | Qué hace | Veredicto |
|---|---|---|---|
| `ServiceRecoveryPresenter.cs` | `HandleSceneLoaded` 114-121, `ResetForSceneExit()` 126-141 | Limpia estado al salir del restaurante; recupera servicio tras fallo de escena | **CONFIRMADO** |
| `ContextualTutorialManager.cs` | `HandleSceneLoaded` 57-64 | Limpia banners de tutorial en menús/intro | **CONFIRMADO** |
| `WorkerSupplyMonitor.cs` | `HandleSceneLoaded` 72-85 | Oculta overlay y limpia `alreadyReported` fuera de restaurante | **CONFIRMADO** |
| `OrderBoardService.cs` | `HandleSceneLoaded` 98-111, `ClearAllOrders()` 116-126 | Borra pedidos en escenas no restaurante | **CONFIRMADO** |
| `PauseMenuUI.cs` | `HandleSceneLoaded` 85-88, `TryCreateForScene` 90-97, `PuedeVolver` 39-41 | Controla creación/destrucción del menú de pausa por escena | **CONFIRMADO** |

---

## Resumen de veredictos

| Sección | Veredicto | Cantidad de hallazgos reales | Falsos positivos |
|---|---|---|---|
| A — Arranque (WorldClockManager) | **CONFIRMADO** | 1 | 0 |
| B — Rendimiento (KitchenFurniturePresentation) | **CONFIRMADO** | 1 | 0 |
| C — Rendimiento (KitchenStationView) | **CONFIRMADO** | 1 | 0 |
| Otros 5 archivos (QA_ARRANQUE_ESCENAS) | **CONFIRMADOS** | 5 | 0 |

**Conclusión general:** Todos los hallazgos reportados por los dos informes QA se verificaron como reales contra el código fuente, con citas precisas de archivo y línea. No se encontraron falsos positivos. No se modificó ningún archivo de cumplimiento de la restricción de solo lectura.

---

**Informe generado por:** revisión de solo lectura (AGY)  
**Archivo:** `Reports/L4_12/AGY/REV_ARRANQUE_RENDIMIENTO.md`