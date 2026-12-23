# FIX_ORDERCARD_TIMER

## Alcance
- Tarea: verificar y reducir trabajo caro por frame en la tarjeta de pedido (`OrderCardUI`) y su updater.
- Archivos editados (únicos): 
  - `Assets/_Projet/Scripts/UI/OrderCardUI.cs`
  - `Assets/_Projet/Scripts/Core/Editor/FixOrderCardTimerEditModeTests.cs`
  - `Reports/L4_12/AGY/FIX_ORDERCARD_TIMER.md` (este reporte)
- No se tocó: `HUDController`, `ShiftSummary`, `DayStatsTracker`, arte, escenas, `QuestSO` original, `SaveData`, fórmulas de precios/tiempos. No se ejecutó Unity ni comandos git.

## Verificación del hallazgo

### ¿Se actualiza por frame?
- **Falso positivo como "por frame" en `OrderCardUI`**: `OrderCardUI` no tiene `Update()` (búsqueda en `Assets/_Projet/Scripts/UI/OrderCardUI.cs`: sin `Update()`; solo `Initialize`, `RefreshTimer`, `RefreshDisplay`, etc.).
- **Updater real**: `OrderBoardUI.Update()` (`Assets/_Projet/Scripts/UI/OrderBoardUI.cs:152-189`) refresca con throttle de `CardRefreshInterval` (0.25 s) y solo cuando el board está abierto (`_isOpen`). Llama a `RefreshAllCards()` (`:474-483`) que itera `_activeCards` y llama `card.RefreshTimer()`.
- **No hay otros callers** de `RefreshTimer()` en `Assets/_Projet/Scripts/UI/` (grep: solo definición en `OrderCardUI.cs` y llamada en `OrderBoardUI.cs:480`).

### ¿Había trabajo caro?
- No se encontraron `Find*`, `GetComponent*`, ni layout rebuild forzado en el refresh.
- El código ya tenía cachés: estado (`_hasCachedState`/`_lastOrderState`) y paciencia por segundo/flag (`_lastPatienceSecond`, `_lastPatienceWarning`, `_lastPatienceRatio`, `_hasCachedPatience`).
- `PatienceTimeText` (en `OrderBoardService.ActiveOrderInfo`) formatea string (`FormatTime`), pero `OrderCardUI` solo lo lee cuando cambia el segundo mostrado o el estado de warning; **no era por frame** y ya estaba acotado.
- Costo residual observado: la barra de paciencia se reescribía en cada refresh de 0.25 s mientras la ratio cambiara, porque el guard usaba `Mathf.Approximately` (umbral muy estricto). Eso implica sets de `fillAmount`/`sizeDelta`/color 4 veces por segundo por tarjeta visible (no por frame, pero reducible).

## Cambio mínimo aplicado

### `OrderCardUI.cs`
- En `UpdatePatienceDisplay()` se reemplazó el guard de barra `!Mathf.Approximately(_lastPatienceRatio, ratio)` por `ratioChanged` con umbral pequeño:
  - `Mathf.Abs(_lastPatienceRatio - ratio) >= 0.002f` (imperceptible visualmente)
  - o primer refresco (`!_hasCachedPatience`)
  - o cruce por límites (`<= 0.001f` / `>= 0.999f`) para mantener el ocultado/llenado correcto.
- Esto evita reescrituras redundantes de barra cuando la variación es mínima entre ticks de 0.25 s.
- No se cambió la lógica de temporizador ni el formato MM:SS; sigue actualizando texto solo cuando cambia el segundo mostrado.
- **R28.3 conservado**: la barra no-filled mantiene `anchorMin/anchorMax/pivot = Vector2.zero` (comentario R28.3 ya presente en el archivo actual) para evitar desborde por ancho dinámico.

## Test agregado
- `Assets/_Projet/Scripts/Core/Editor/FixOrderCardTimerEditModeTests.cs` (categoría `FIX_ORDERCARD_TIMER`).
- Cubre:
  - No reescribe texto de paciencia si el segundo mostrado no cambia.
  - Actualiza texto cuando cambia el segundo mostrado (`00:44`).
  - Barra anclada en `Vector2.zero` y oculta con paciencia 0 (R28.3).
  - No reescribe la barra ante cambio de ratio imperceptible (< 0.002) con mismo segundo mostrado.
- Cumple reglas de compilación pedidas: usa solo miembros públicos, no usa `GetInstanceID`, declara variables explícitas.

## No cambiado / pendiente
- No se modificó `OrderBoardUI.cs` porque ya throttlea el refresh a 0.25 s y el cambio mínimo suficiente estaba en `OrderCardUI`.
- No se pudo ejecutar Unity/EditMode tests en este entorno (tarea lo prohíbe). Validación realizada por inspección estática y grep de usos/firmas.
- Cualquier otro optimizador de UI fuera de los archivos permitidos queda pendiente para el agente dueño de esos archivos.
