# FIX de Rendimiento Móvil — Hallazgos 1, 3, 6, 7, 8, 10 y 11

- **Fecha**: 2026-12-22
- **Fuente**: `Reports/L4_12/AGY/AUDIT_RENDIMIENTO_MOVIL.md`
- **Ámbito**: solo los 5 archivos permitidos por la tarea. Sin commits, sin tocar arte/escenas/`QuestSO`/`SaveData`, sin cambiar fórmulas de precios ni tiempos, sin ejecutar Unity (compilación y suites quedan pendientes para la corrida posterior).
- **Método**: cada hallazgo se verificó en el código real antes de cambiarlo. Si algo no coincidía con el informe, se dice explícitamente en la sección "Discrepancias".

---

## Hallazgo 1 (ALTO) — KitchenVisualOverlayAddon: strings y `Text.text` por frame → ✅ corregido

**Archivo**: `Assets/VillaDelChef/UIEnhancement/Scripts/KitchenVisualOverlayAddon.cs`

- Se añadió una caché de presentación (campos `lastBannerShown`, `lastSecondShown`, `lastTitleCount`, `lastFirstTable/Seconds/Urgency`, `lastFirstTint`, `lastSecondTable/Seconds/State`, `lastBannerSize/Pos`, `lastInnerWidth`).
- `RefreshOrders()` ahora reconstruye cada string **solo cuando sus entradas cambiaron**:
  - Título: solo si cambió `list.Count`.
  - Comanda 1: solo si cambió la mesa, el segundo restante (`FloorToInt`, idéntico al piso que aplica `FormatSeconds`) o el nivel de urgencia. El contador visual baja 1 vez por segundo, no 6-7 veces por refresco.
  - Comanda 2: solo si cambió mesa, segundos o estado.
  - Color, tamaño/posición del banner y anchos internos: solo si cambiaron.
- `banner.gameObject.SetActive(...)` y `secondOrder.SetActive(...)` pasaron por helpers cacheados (`SetBannerVisible`, `lastSecondShown`), de modo que no se tocan si el estado no cambió → sin reconstrucción de layout en el Canvas.
- Cadencia de refresco: se conserva el timer de 0.15 s (es ya "por evento/temporizado", no por frame).
- **Desviación respecto al informe (documentada)**: el informe sugiere mover todo a un evento `OnOrdersChanged`. Implementarlo requería tocar `OrderBoardUI.cs` u otro archivo **no permitido** en esta tarea → queda como **pendiente**. La solución aplicada elimina ya las asignaciones redundantes de `Text.text` y las concatenaciones en frío, que es lo que el hallazgo señala como cuello de botella.

## Hallazgo 6 (MEDIUM) — KitchenVisualOverlayAddon: allocations por refresco → ✅ corregido

- Mismo archivo, mismo cambio anterior. `CustomerPatienceCountdownUI.FormatSeconds()` **no se modificó**: es una utilidad compartida y tiene tests propios (`OrderPresentationEditModeTests.T1_CountdownFormat_*`). En su lugar, se le pasa ya el entero con piso (`Mathf.FloorToInt`), que produce exactamente el mismo texto, y el string completo solo se arma cuando el valor cambió.

## Hallazgo 3 (MEDIUM) — OrderBoardService.GetActiveOrders(): LINQ → ✅ corregido

**Archivo**: `Assets/_Projet/Scripts/UI/OrderBoardService.cs`

- `GetActiveOrders()` reescrito con `foreach` explícito + `List.Sort(Comparison)`:
  - Sin `.Where/.Select/.OrderBy/.ThenBy/.ToList` → cero delegados/cierres/tuplas por consulta.
  - **Semántica idéntica**: filtra `Delivered/Cancelled`, descarta tickets nulos o ya servidos (`FindTicket`), aplica `CreateProjection` y ordena por paciencia ascendente y luego por `orderTime` ascendente.
  - Se agregó desempate determinista por `orderId` (`string.CompareOrdinal`) porque `List.Sort` no es estable (LINQ `OrderBy` sí lo era). Los tests no dependían del orden en empates (T4 usa paciencias distintas; el resto usan `Single()`/`Count`), y en play mode `orderTime` distingue por sí solo.
  - **Sigue devolviendo una lista nueva en cada llamada**: es obligatorio, porque `OrderBoardServiceEditModeTests` la indexa, usa `.Single()` y la retiene; una lista compartida "snapshot" rompería esos tests y obligaría a tocar `OrderBoardUI.cs` (no permitido) → el patrón snapshot queda como **pendiente**.
- `using System.Linq` se conserva: sigue usándose en `OnCustomerLeftHandler` (no es código por frame, fuera del alcance de este hallazgo).

## Hallazgo 7 (MEDIUM) — NotifyOrdersChanged(): `GetInvocationList()` por evento → ✅ corregido (con matiz)

**Archivo**: `Assets/_Projet/Scripts/UI/OrderBoardService.cs`

- Se implementó la caché del array: `lastCachedHandlers` (última referencia del delegado multicast) + `cachedHandlersList`. El delegado es inmutable, así que su referencia **solo cambia al suscribirse/desuscribirse**; `GetInvocationList()` se ejecuta únicamente en ese caso. Si `handlers == null`, se limpia la caché.
- **No se convirtió el evento en accessors personalizados a propósito**: `OrderPresentationEditModeTests.T4` (línea 87) lee el *backing field* del evento por reflexión con `GetField("OnOrdersChanged", Static | NonPublic)`. Usar `add/remove` propios habría renombrado ese campo y **roto el test**. El enfoque elegido conserva el evento field-like intacto.
- **Sugerencia N° 2 del informe (mover el `try-catch` fuera del bucle) NO aplicada**: contradice la **regla R34 del AGENTS.md**, que exige aislar `try-catch` individual por cada delegado. R34 tiene prioridad. (De hecho, `SceneCycleAuditD20EditModeTests` (~líneas 245-255) verifica exactamente ese comportamiento: un suscriptor destruido y uno que tira excepción no deben impedir que el válido reciba el evento.)

## Hallazgo 8 (BAJO) — DayNightVisualController.Update(): recálculo por frame → ✅ corregido

**Archivo**: `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`

- `Update()` ya **no** llama a `UpdateDayNightVisuals(false)` cada frame. Ahora:
  1. Acumula un timer (`FallbackVisualsInterval = 0.5f` s) → la reevaluación ocurre como máximo cada 0.5 s.
  2. **Solo recalcula si cambió la franja horaria**: compara `GetVisualState(hour)` contra `lastAppliedState` (cacheados en campos `lastAppliedState`/`hasAppliedState`, que `UpdateDayNightVisuals` actualiza siempre que aplica).
- El detalle fino dentro de una misma franja (interpolación de cielo/tinte, faroles, audio ambiental, partículas) **lo sigue aportando `HandleClockTick`** en cada tic del reloj, igual que antes → ninguna transición se pierde.
- `visibilityDirty` (descubrimiento de objetos por pooling) sigue evaluándose cada frame, pero es un simple chequeo de bool que solo trabaja cuando está en true.
- Se extrajo `GetCurrentHour()` (privado, estático) para que `Update()` y `UpdateDayNightVisuals()` compartan exactamente la misma lógica de hora (incluido el fallback a 9f sin reloj). **Ninguna firma pública cambió**.
- Verificado contra tests: `UatP0RegressionTests` dispara los cambios vía `GameEvents.TriggerClockTick` → `HandleClockTick` → `UpdateDayNightVisuals` (ruta no afectada); `DayNightLightingEditModeTests` y `DayNightVisualQARunner` llaman `GetVisualState`/`UpdateDayNightVisuals(true)` directamente (rutas no afectadas). En edit mode `Update()` no se ejecuta.

## Hallazgo 10 (BAJO) — PreservationManager: `Debug.Log` de flujo → ✅ corregido

**Archivo**: `Assets/_Projet/Scripts/Managers/PreservationManager.cs`

Los 4 `Debug.*` reales del archivo quedaron envueltos en `#if UNITY_EDITOR` (cero allocación y cero logging en builds de Android/PC; en editor y suites se conservan igual):

- Línea 210: `Debug.Log($"...Offline spoilage: {spoiledCount}...")` (flujo).
- Línea 272: `Debug.LogWarning($"...{spoilID} caducó...")` — alcanzable desde `Update()` vía `TickAmbientSpoilage`, con interpolación.
- Línea 608: `Debug.Log($"...Platillo {dish.recipeData.recipeName} conservado...")` (flujo).
- Línea 635: `Debug.LogWarning("...mostrador de entrega...")` (string estático, pero flujo → igualmente acotado al editor).

Los `FloatingTextManager.Show(...)` (feedback real al jugador) **no se tocaron**.

## Hallazgo 11 (BAJO) — FrenzyManager: `Debug.Log` de activación → ✅ corregido

**Archivo**: `Assets/_Projet/Scripts/Managers/FrenzyManager.cs`

- Línea 157: `Debug.Log($"<color=orange>...{duration}s...x{goldMultiplier}...")` → envuelto en `#if UNITY_EDITOR` (es la que allocaba con interpolación).
- Línea 169: `Debug.Log("[FrenzyManager] Modo Frenesí finalizado...")` → envuelto en `#if UNITY_EDITOR` (es de flujo).
- Línea 146 (`Debug.LogWarning` estático de "restaurante cerrado"): **se mantuvo** — es un aviso estático sin interpolación (cero allocations) con información útil, y no es log de flujo. Si se desea silenciar también en builds, es un cambio de 1 línea (documentado como opcional).
- Los silencios `AudioManager`/`GameEvents.TriggerFrenzyModeChanged` no se tocaron.

---

## Discrepancias verificadas (falsos positivos / números desactualizados)

1. **Hallazgo 10, líneas del informe**: el audit lista `105,118,121,415,443,553,604,624,644,721,729,777` y dice que `Update()` contiene `Debug.Log`. **Falso en el detalle**: `PreservationManager.Update()` (líneas 121-132) no tiene ningún `Debug.*`; el archivo completo tiene exactamente 4 (210, 272, 608, 635). La sustancia del hallazgo sí es cierta (logs con interpolación en flujo alcanzable desde `Update`), por lo que se corrigieron los 4 reales.
2. **Hallazgo 11, líneas**: el audit dice "`Update()` o métodos de activación ... líneas 157-169". `FrenzyManager.Update()` no registra logs; los logs están en `TriggerFrenzy` (157) y `EndFrenzy` (169). Corregidos esos dos.
3. **Hallazgo 1, "por frame"**: el refresco ya era cada 0.15 s, no cada frame; el problema real (concatenaciones + asignación de `Text.text` en cada refresco) sí existía y quedó eliminado.
4. **Hallazgo 8, "llamada constante"**: `UpdateDayNightVisuals` ya tenía early-out por `cachedTime`, por lo que el desperdicio por frame era menor de lo descrito; aun así se aplicó el throttle de 0.5 s + gate por franja, que es lo pedido.

## Firma/uso verificado antes de tocar nada (grep en `Assets/_Projet/Scripts/Core/Editor/`)

- No se cambió **ninguna firma pública ni privada existente**; solo se añadieron campos/métodos privados nuevos (`GetCurrentHour`, `SetBannerVisible`, cachés).
- `GetActiveOrders()`: usada por `OrderBoardServiceEditModeTests` (índice, `Single()`, `Count`) y `OrderBoardUI.cs:354` → se preservó la firma y el contrato de "lista nueva".
- `OnOrdersChanged`: `OrderPresentationEditModeTests:87` (reflexión sobre el backing field), `SceneCycleAuditD20EditModeTests:245-261` (R34), `OrderBoardUI`/`TableOrderNotesUI` (`+=`/`-=`) → evento field-like intacto.
- `DayNightVisualController.UpdateDayNightVisuals/GetVisualState/IsDecorativeLightActive`: `DayNightLightingEditModeTests`, `DayNightVisualQARunner`, `Protocol26Uat`, `UatP0RegressionTests`, `VillaChefAuditMcpBridge` → sin cambios de firma.
- `PreservationManager` / `FrenzyManager`: `DespachoPersistenciaEditModeTests`, `FrenzyAndButtonAuditEditModeTests`, `CodexPlayModeUat` → sin cambios de firma ni de lógica; ningún test usa `LogAssert` sobre estos mensajes (verificado).

## Pendientes (requieren archivos no permitidos)

1. **Evento `OnOrdersChanged` para el addon (hallazgo 1, sugerencia principal)**: mover el refresco de `KitchenVisualOverlayAddon` a suscripción de `OrderBoardService.OnOrdersChanged` exige tocar `OrderBoardUI.cs` o el propio servicio fuera del alcance.
2. **Patrón snapshot compartido en `GetActiveOrders` (hallazgo 3, sugerencia 2)**: exige adaptar `OrderBoardUI.cs` (y revisar los tests) para que consuma la lista de forma no mutable.
3. **`OnCustomerLeftHandler` (OrderBoardService)**: aún usa `.Where().Select().ToList()`; es por evento (no por frame), se puede dejar en bucles con el mismo criterio cuando se autorice.
4. **Hallazgos 2, 4, 5, 9 y 12 del audit**: no asignados a esta tarea (`CustomerController`, `WorkerController`, `CustomerManager`, `RestaurantBootstrap`).
5. **Opcional**: envolver también el `Debug.LogWarning` estático de `FrenzyManager:146` en `#if UNITY_EDITOR`.

## Verificación

- Revisión estática completa de los 5 archivos editados tras el cambio (sintaxis, rutas de null, estados iniciales de la caché, rutas de test).
- **No se ejecutó Unity** (prohibido en esta tarea). Pendiente para la corrida posterior: compilar y correr las suites afectadas — `VDC_ORD_003_OC`, `VDC_ORD_005_010_UI`, `VDC_KITCHEN_UI_ADDON`, `DayNightLightingEditModeTests`, `UatP0RegressionTests`, `SceneCycleAuditD20EditModeTests`, `DespachoPersistenciaEditModeTests`, `FrenzyAndButtonAuditEditModeTests`.
