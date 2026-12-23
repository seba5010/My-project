# QA_TABLERO_COMANDAS — Informe de Revisión del Tablero de Comandas (PC y Android)

- **Fecha**: 2026-12-23
- **Alcance**: `OrderBoardService`, `OrderBoardInitializer`, `OrderBoardUI`, `OrderCardUI`, `TableOrderNotesUI` y pruebas EditMode asociadas.
- **Restricciones respetadas**: Sin ejecución de Unity, sin comandos git destructivos ni commits/push, sin tocar arte, escenas, `SaveData`, fórmulas de economía ni los scripts protegidos (`CustomerController`, `Table`, `DeliveryCounter`, `CookingStation`, `PhoneUIController`, `CustomerManager`, `WorkerManager`, `CharacterSO`, `QuestManager`).

---

## 1. Resultados de la Auditoría por Criterio

### 1) Unicidad de pedidos y desaparición al entregarse o irse el cliente
- **Estado**: **OK**
- **Hallazgos**:
  - `OrderBoardService` indexa cada comanda mediante clave única `{customer.CustomerSessionId}_{recipe.recipeID}` (`GetOrderKey`), actualizando en sitio si `OnCustomerOrdered` se dispara más de una vez.
  - `OnCustomerServedHandler` marca la orden como `Delivered`/`Cancelled` y `GetActiveOrders()` filtra órdenes finalizadas o con `ticket.isServed == true`.
  - `OnCustomerLeftHandler` elimina la entrada de `_activeOrders` y notifica `OnOrdersChanged`.
  - `OrderBoardUI.RebuildOrderList()` destruye las tarjetas previas y reconstruye desde `GetActiveOrders()`; `TableOrderNotesUI.RefreshNotes()` desactiva las fichas sobrantes cuando baja el conteo de pedidos activos.

### 2) Barras de paciencia ancladas en `Vector2.zero` sin desbordes (R28 punto 3)
- **Estado**: **Corregido (cambio mínimo)**
- **Hallazgos**:
  - En `TableOrderNotesUI.BindSlip()`, `PatienceBar` ancla correctamente en `Vector2.zero` (`anchorMin`, `anchorMax`, `pivot`), usa `anchoredPosition = (2f, 2f)` y limita el ancho a `slipWidth - 4f`.
  - En `OrderCardUI.UpdatePatienceDisplay()`, en modo `Simple`, se asignaban `anchorMin`, `anchorMax` y `pivot` a `Vector2.zero`, pero no se reiniciaba `anchoredPosition = Vector2.zero`. Si un prefab o instancia tenía un offset horizontal previo en `anchoredPosition`, el ancho dinámico podía desbordar el contenedor padre.
- **Corrección aplicada**:
  - En `Assets/_Projet/Scripts/UI/OrderCardUI.cs`, se añadió `fillRect.anchoredPosition = Vector2.zero;` dentro del bloque de actualización de barra en modo no-`Filled`.

### 3) Canvas con `sortingOrder` alto sin bloqueo de clics cuando está oculto (Sección 4.6.1)
- **Estado**: **OK**
- **Hallazgos**:
  - `OrderBoardInitializer.CreateProgrammaticOrderBoard()` crea `OrderBoardCanvas` con `sortingOrder = 200` y desactiva `PanelRoot` (`panelRoot.SetActive(false)`).
  - `OrderBoardUI.Awake()` desactiva `panelRoot`, `backdropRoot`, `workersPanelRoot`, deja `panelCanvasGroup.blocksRaycasts = false`, `interactable = false`, `alpha = 0f` y deshabilita `GraphicRaycaster` (`SetCanvasRaycasterEnabled(false)`).
  - `OrderBoardUI.Open()` reactiva `backdropRoot`, `panelRoot`, `GraphicRaycaster` y `blocksRaycasts`; `OrderBoardUI.Close()` y `HandleSceneLoaded` (al salir de `02_Restaurant`) vuelven a desactivar todo.

### 4) Comportamiento con 4 o más pedidos: contención en pantalla y `RectMask2D` (R27)
- **Estado**: **Corregido (cambio mínimo)**
- **Hallazgos**:
  - `OrderBoardInitializer.CreateScrollView()` agrega `RectMask2D` en `Viewport` y `OrderBoardUI.EnsureScrollMasks()` lo garantiza tanto en `scrollRect` como en `workersContentContainer`.
  - `OrderBoardUI.CalculateResponsivePanelSize()` limita el panel a `min(520, available.x - 24)` × `min(720, available.y - 24)` para PC y Android (portrait/landscape/pantallas pequeñas).
  - En `OrderBoardUI.Open()`, `ApplySafeArea()` se invocaba **antes** de `backdropRoot.SetActive(true)`, por lo que si `PanelRoot` estaba inactivo y aún no tenía `rect.size` calculado, `ApplySafeArea()` podía caer al fallback en píxeles físicos (`Screen.safeArea`) en lugar del rectángulo en unidades del Canvas.
- **Corrección aplicada**:
  - En `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`, `Open()` ahora activa `backdropRoot` antes de llamar a `ApplySafeArea()`.

### 5) Iconos de receta sin cuadros blancos y textos >= 14 pt
- **Estado**: **OK**
- **Hallazgos**:
  - `OrderCardUI.RefreshDisplay()` deshabilita `dishSpriteImage` (`sprite = null; enabled = false`) cuando `_orderInfo.finishedDishSprite == null`.
  - `TableOrderNotesUI.BindSlip()` asigna `slip.icon.enabled = slip.icon.sprite != null;` evitando cuadros blancos.
  - Todos los textos en `OrderBoardInitializer`, `OrderCardUI`, `OrderBoardUI` (`WorkerCardUI`) y `TableOrderNotesUI` (`MinFontSize = 14`) utilizan tamaños >= 14 pt.
  - *Nota informativa*: El script editor opcional `CreateOrderBoardPrefabs.cs` (no usado en runtime porque no existen prefabs en `Resources/UI/`) define `13` pt y `11` pt en el generador de prefab, aunque `OrderCardUI` los sobrescribe a `14` pt en tiempo de ejecución.

---

## 2. Archivos Modificados y Pruebas Agregadas

- **Modificados**:
  - `Assets/_Projet/Scripts/UI/OrderCardUI.cs` (reseteo de `fillRect.anchoredPosition = Vector2.zero` en barra de paciencia).
  - `Assets/_Projet/Scripts/UI/OrderBoardUI.cs` (invocación de `ApplySafeArea()` tras activar `backdropRoot` en `Open()`).
- **Agregados**:
  - `Assets/_Projet/Scripts/Core/Editor/OrderBoardQaEditModeTests.cs` (`[Category("QA_TABLERO_COMANDAS")]`, pruebas `T1` a `T5` cubriendo los 5 puntos sin llamadas a miembros `internal` y con `using VillaDelChef.Managers`).

## 3. Verificación

- Por directiva explícita (`NO ejecutes Unity`), las pruebas EditMode no fueron ejecutadas en batchmode en esta sesión; quedan listas para su ejecución en Unity Test Runner bajo la categoría `QA_TABLERO_COMANDAS`.
