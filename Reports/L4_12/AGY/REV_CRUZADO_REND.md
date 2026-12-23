# REV_CRUZADO_REND — Revisión cruzada optimización por frame (L4_12)

**Fecha**: 2026-12-22  
**Alcance revisado**: cambios reportados en `FIX_UPDATE_PESADO_A.md`, `FIX_UPDATE_PESADO_B.md`, `FIX_STAFF_Y_REFLEXION.md` y `FIX_PASS97_A.md` (solo revisión de código; Unity no ejecutado).  
**Restricciones respetadas**: sin git, sin Unity, sin borrar archivos, sin tocar arte/escenas/`QuestSO` original/`SaveData`/fórmulas. No se editaron archivos excluidos: pruebas, `EscapeRouter.cs`, `BuildUI.cs`, `HelperIntroDialogUI.cs`, `MainMenuController.cs`, `PauseMenuUI.cs`, `PrologueController.cs`, `RecipeMasteryUI.cs`, `ShiftSummaryService.cs`.

## Hallazgos corregidos (bugs claros)

1. **`Assets/_Projet/Scripts/UI/KitchenStationView.cs:142-164` — gravedad media (regresión visual)**
   - **Problema**: la optimización de clamp (cache por cámara/estación/pantalla/safe area) saltaba el reposicionamiento cuando la vista volvía a mostrarse pero cámara/estación/pantalla no habían cambiado. El tablero podía reaparecer en una posición/escala vieja tras ocultarse.
   - **Corrección mínima**: al ocultar (`station` nulo, objeto nulo o `!visible`) se invalida `_lastClampCamera = null` antes de retornar, forzando reclamp en la próxima muestra. No cambia el cálculo de posición/escala.

2. **`Assets/_Projet/Scripts/UI/PhoneUIController.cs:519-532` — gravedad media (regresión visual en resize/safe area)**
   - **Problema**: `ApplyPhoneReveal()` quedó gateado por cambios de `opened/revealProgress/shopShade`, pero `ApplySafeArea()` no disparaba reveal. Antes se recalculaba cada frame; tras el cambio, un cambio de safe area/resolución/`canvas.scaleFactor` podía dejar el panel del teléfono con X/posición stale hasta el siguiente cambio de reveal.
   - **Corrección mínima**: se captura `safeAreaChanged` y se incluye en la condición de `ApplyPhoneReveal()` (además de seguir llamando a `ApplySafeArea()`). Misma fórmula de reveal.

## Revisado sin bug claro (no cambiado)

- **`CustomerController.cs:701-745,851-872`** (burbuja vecino): `shouldRefreshNeighbor` refresca por movimiento (>0.02), cambio de estado/pose/count, o cada 0.15s; `UpdateOrderBubbleLayout` recalcula y actualiza caché. El caso "vecino se va" queda cubierto por cambio de `_activeBubbleCustomers.Count` y por el poll de 0.15s (que también poda nulos/destruidos dentro de `ComputeNeighborBubbleOffset`). No vi caso "nunca se actualiza".
- **`MicrowaveStation.cs:52-97`**: caché de renderers por owner y guarda `lastOperatingFXState`; mantiene null checks Unity. Sin regresión clara.
- **`HUDController.cs:414-910`**: caché de fallback de botón almacenamiento con safe area/screen/rect; `ApplyFallbackStorageButtonLayout` actualiza las 4 claves. Sin regresión clara.
- **`PhoneUIController.cs:548-575,581-622`**: throttles de reloj (0.25s abierto, 1s cerrado) y fase de status bar; `HandleClockTick` sigue refrescando inmediato. No afecta catálogo/saldo (el saldo del shop se construye en `ShowShop()` y `HandleGoldChanged` solo refresca barra de estado; comportamiento preexistente, no de esta pasada).
- **`KitchenStationView.cs:196-315`**: dirty-checks de rings/progreso (umbral 0.002f y extremos 0/1) mantienen actualización visual; clamp cache ahora invalidado al ocultar.
- **`CookingStation.cs:197-227`**: multiplicador de milagro cacheado 0.25s y FX a ~15Hz; retraso máximo 0.25s en velocidad de cocción es tradeoff pequeño, no "nunca actualiza".
- **`KitchenPartitionGridSync.cs:16-207`** (cambiado por otro reporte, no excluido): refresco por dirty/eventos + `ForceRefresh()`; caché de colliders poda destruidos por checks `IsPartitionWall` (`wall != null`). Riesgo residual solo si una partición cambia fuera de eventos/build/expansión; no se observó ruta clara rota.
- **`TableOrderNotesUI.cs:595-635`**: usa `Table.ActiveTables` (pruneado por lifecycle en `Table.cs`) y fallback EditMode; detecta cambios por count/identidad/null/inactivo. No vi pérdida de mesas.
- **`CameraController2D.cs:153-277`**: retry de jugador throttled a 1s cuando no hay target, pero Start intenta inmediato y el primer Update también reintenta (`_nextPlayerSearchTime` inicia en 0). Hay retraso máximo ~1s si el jugador aparece tarde, pero no "nunca encuentra". No lo cambié por ser tradeoff de perf ya elegido.
- **`MiracleHUDButton.cs:89-196`**: sigue refrescando por eventos + poll 0.25s; caché evita escrituras redundantes pero recalcula estado. No encontré estado pegado.
- **`OrderBoardUI.cs:611-853`**: caché de políticas y de textos/estado de worker cards; colores de indicadores siguen actualizándose siempre. `OnOrdersChanged`/rebuild de pedidos no fue alterado por esta pasada.
- **`UIInputFocusGuard.cs:30-73`** (pass97): `GetExistingSingleton` por `_instance` para Inventory/RecipeMastery/CropSelection/Vendor/Market/Crafting evita auto-creación FindAnyObjectByType. Verificado que esos campos existen en las clases. **Cocina/comandas/personal** siguen bloqueando por rutas no cambiadas: `KitchenBlocksInput` (`CookStationUI.IsVisible || RecipeExperimentUI.IsVisible`) y `OrderBoardUI.Instance.panelRoot`/`StaffMenuUI` menu root.
- **`StaffMenuUI.cs` (FIX_STAFF_Y_REFLEXION)**: solo throttle de layout; no afecta apertura/bloqueo.

## No corregido / pendiente (no claro o fuera de alcance)

- **`OrderCardUI.cs`**: el reporte B señaló timer por tarjeta de pedido pendiente de optimizar; no lo toqué (fuera de mi alcance de corrección y sin bug claro reportado por esta revisión).
- **BuildUI/RecipeMasteryUI**: tienen cambios de perf según reportes A/B pero están en la lista de archivos que otros agentes editan ahora; no los toqué.
- **Balance del catálogo Phone Shop**: `HandleGoldChanged` solo refresca status bar; la píldora de monedas del shop se actualiza al reconstruir `ShowShop()`. Es comportamiento preexistente (no introducido por estos 4 fixes) y no lo cambié para evitar efecto colateral en UI.

## Verificación

- `lsp_diagnostics`: no disponible en este entorno (no hay servidor LSP configurado).
- Unity EditMode/PlayMode: **NOT RUN** (prohibido por tarea).
- Cambios limitados a 2 archivos de código + este reporte.
