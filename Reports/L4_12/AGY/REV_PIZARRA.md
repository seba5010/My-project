# REV_PIZARRA — Revisión crítica (Pizarra de Comandas)

## Alcance
- Revisado: `Reports/L4_12/AGY/QA_PIZARRA_COMANDAS.md`, `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`, `Assets/_Projet/Scripts/UI/OrderCardUI.cs`, `Assets/_Projet/Scripts/UI/OrderBoardService.cs`, `Assets/_Projet/Scripts/Core/Editor/PizarraComandasEditModeTests.cs`.
- Contexto revisado (solo lectura): `Assets/_Projet/Scripts/Core/Editor/OrderBoardServiceEditModeTests.cs`, `Assets/_Projet/Scripts/Core/Editor/FixComandasListoEditModeTests.cs`, uso de `RestoreOrderFromTable` en `CustomerController.cs` y usos de `OnDishBurnt`/`Ready`.
- Restricciones respetadas: sin Unity, sin git commit/push/reset/checkout/clean/stash/add, sin borrar archivos, sin instalar paquetes, sin tocar arte, sin tocar `SaveData.cs` ni fórmulas de precios/tiempos. No se cambiaron firmas públicas.
- Verificación de firmas/usos en Editor: `grep` en `Assets/_Projet/Scripts/Core/Editor/` para `RestoreOrderFromTable`, `OnDishBurnt`, `RefreshAllCards` y estados `Ready`.

## Verificación de los 5 puntos del QA (AGY)

1. **`OrderBoardUI.RefreshAllCards()` (fantasmas/desync): CONFIRMADO Y VÁLIDO.**
   - Antes solo refrescaba timers sobre tarjetas cacheadas; si la comanda ya no existía en `OrderBoardService` o cambió de estado sin reconstrucción, la UI podía quedar desincronizada.
   - El fix actual compara `GetActiveOrders()` con `_activeCards` por `Count`, `orderId`, `state` y `finishedDishSprite`, y reconstruye solo cuando hay diferencia. Si no hay diferencia, solo llama `RefreshTimer()`.
   - No reconstruye “cada frame”: `Update()` tiene throttle de `0.25s` (`CardRefreshInterval`). La reconstrucción solo ocurre cuando hay diff real.

2. **Inicialización/raycast tras `Awake` (HUD bloqueado / estado inicial): CONFIRMADO Y VÁLIDO.**
   - `ApplyClosedVisualState()` centraliza el estado cerrado y se llama en `Awake()`, `Start()` (si no está abierto), `HandleSceneLoaded` para escena no-restaurante y `Close()`.
   - `SetCanvasRaycasterEnabled()` usa `GetComponent<GraphicRaycaster>() ?? GetComponentInParent<GraphicRaycaster>(true)`, cubriendo el caso de raycaster en padre/canvas.
   - `Start()` reasegura `SetupCloseButton()` porque en la ruta programática el botón puede asignarse después de `Awake()`.

3. **Texto largo de receta truncado (`OrderCardUI.RefreshDisplay`): CONFIRMADO Y VÁLIDO.**
   - `recipeNameText` fuerza `HorizontalWrapMode.Wrap` y `VerticalWrapMode.Overflow`, además de alineación/estilo.
   - No oculta la receta por truncado por defecto de `Text`. (El tamaño final del prefab/escena sigue siendo responsabilidad de la UI en Unity, pero el bug de overflow por configuración por defecto queda cubierto.)

4. **Reversión `Ready -> Pending` al quemarse (`OrderBoardService.OnDishBurntHandler`): CONFIRMADO Y VÁLIDO, compatible con FIX_PASS122.**
   - Ya no retorna temprano cuando `station.FinishedDish == null`.
   - Ruta principal: si el plato quemado coincide por referencia con `readyDish` de una orden `Ready`, limpia el vínculo, lo quita de `_readyDishes` y revierte a `Pending`.
   - Fallback (caso QA): si `burntDish == null` (o no hay vínculo directo pero el plato estaba trackeado), busca una orden `Ready` de la misma receta cuyo `readyDish` sea nulo/inseguro (`!isCooked || !IsSafeToServe()`), evitando revertir platos sanos de la misma receta.
   - Compatibilidad con FIX_PASS122: mantiene `ReferenceEquals` para remover referencias potencialmente destruidas de `_readyDishes` (consistente con `PurgeStaleOrders/GetActiveOrders/served/left`).
   - No elimina la comanda: solo cambia estado a `Pending`, por lo que no desaparece de la pizarra.

5. **Duplicados tras recarga: CONFIRMADO COMO “YA CUBIERTO”.**
   - `GetOrderKey` usa `CustomerSessionId + recipeID`; `RegisterOrUpdateOrder` actualiza existente; `PurgeStaleOrders()` limpia referencias destruidas; `RestoreOrderFromTable()` rehidrata desde la mesa y notifica.
   - `CustomerController` usa `RestoreOrderFromTable(...)` (uso existente verificado). No vi regresión introducida por este cambio.

## Bugs buscados (resultado)

- **“RefreshAllCards destruye y recrea tarjetas cada frame (rendimiento Android)”: FALSO POSITIVO / NO CONFIRMADO.** Se ejecuta con throttle 0.25s y solo reconstruye ante diff real. No hay loop de reconstrucción continua por paciencia (la paciencia no forma parte del diff).
- **“Tarjetas que desaparecen al quemarse en vez de volver a Pending”: NO CONFIRMADO en código actual.** El handler revierte a `Pending`; la proyección sigue activa. Cubierto por T5 y por T7 (caso `FinishedDish` nulo / plato destruido).
- **“Comandas perdidas al recargar”: NO CONFIRMADO por estos cambios.** La restauración sigue por `RestoreOrderFromTable` y la limpieza por `PurgeStaleOrders/ClearAllOrders` según escena.
- **“Pérdida del vínculo plato-comanda”: NO CONFIRMADO como regresión nueva de AGY.** Existe el comportamiento preexistente H3/H6 (si el plato `Ready` queda reservado/faltante/inseguro, se revierte y se limpia el vínculo). Esto está cubierto por `FixComandasListoEditModeTests` y no lo modifiqué.
- **“Texto recortado que oculta la receta”: CONFIRMADO COMO CORREGIDO** por wrap/overflow.

## Bug confirmado introducido por el cambio y corrección mínima aplicada

### B1 — Salto de scroll al refrescar (UX/regresión de interacción)
- **Dónde:** `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`, método `RefreshAllCards()`.
- **Causa:** Al detectar diff, `RefreshAllCards()` llamaba `RebuildOrderList()`, y `RebuildOrderList()` fuerza `scrollRect.verticalNormalizedPosition = 1f` (tope). Como AGY añadió detección de cambios en el refresco periódico (0.25s), cualquier cambio de estado (ej. `Pending -> Ready`, quemado -> `Pending`) reconstruía y devolvía la lista al inicio mientras el usuario scrolleaba.
- **Por qué es confirmado:** es consecuencia directa del nuevo camino de rebuild periódico; el comportamiento previo solo reconstruía en eventos/abrir.
- **Corrección mínima:** guardar `verticalNormalizedPosition` antes de `RebuildOrderList()` en el rebuild disparado por `RefreshAllCards()` y restaurarlo después. No se cambió la firma de `RebuildOrderList()` ni el comportamiento de `Open()`/`OnOrdersChanged()`.

## Tests / cobertura

- **Editado:** `Assets/_Projet/Scripts/Core/Editor/PizarraComandasEditModeTests.cs`
- **Añadido:** `T7_NullBurntDish_WithDestroyedReadyDish_RevertsReadyCardToPending`
  - Valida el caso explícito del QA punto 4: plato listo destruido + `station.finishedDish == null` + `OnDishBurnt` => la comanda vuelve a `Pending` y no desaparece.
- No ejecuté Unity/Test Runner (prohibido por instrucción). Compilación/runner quedan para Claude/Unity.

## Archivos tocados por esta revisión

- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs` (fix mínimo B1: preservar scroll en rebuild por refresco)
- `Assets/_Projet/Scripts/Core/Editor/PizarraComandasEditModeTests.cs` (T7 para caso null/destroyed en burn)
- `Reports/L4_12/AGY/REV_PIZARRA.md` (este informe)

## Riesgos / pendientes (no corregidos)

- **H3/H6 (preexistente, no de AGY):** cuando un plato `Ready` queda reservado, `GetActiveOrders()/PurgeStaleOrders()` revierten la orden y limpian el vínculo; la proyección la muestra como `Cooking` si el ticket está `isDeliveryReserved`. Si una reserva se deshace sin reemitir `OnDishReady`, el tablero puede quedar en `Pending` aunque el plato siga físicamente listo. No lo cambié porque rompería el contrato esperado por `FixComandasListoEditModeTests` (H3) y requiere validación de flujo de entrega/reserva fuera del alcance mínimo.
- **Prueba faltante del repo (no creada aquí):** no agregué prueba de EditMode para “unreserve -> vuelve a Ready”, porque la semántica actual H3 la haría roja; queda como pendiente funcional a definir.
