# FIX QC-05 + Estado vacío de Mensajes

- **Proyecto**: Villa del Chef (Unity 6, 2D)
- **Fecha**: 2026-12-20
- **Origen**: `Reports/L4_12/AGY/QA_CLIENTES.md` (QC-05) y encargo directo del estado vacío del app Mensajes.
- **Método**: revisión y edición estática. No se ejecutó Unity ni el Test Runner en esta sesión (lo ejecuta Claude), no se hizo git y no se tocó arte ni PNG.

---

## 1. QC-05 — La salida del cliente cierra episodios abiertos

### Problema
`StoryEpisodeService.OnCustomerLeftHandler` estaba suscrito a `GameEvents.OnCustomerLeft` pero su cuerpo era un no-op comentado. Un episodio activado para un cliente podía quedar abierto para siempre si el cliente salía por una vía distinta al abandono de pedido (grupo disuelto, ruta fallida, retirada temprana).

### Corrección
- `Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeService.cs`
  - `OnCustomerLeftHandler` ahora:
    1. Ignora salidas sin cliente o sin `CurrentEpisodeOrderId`.
    2. Solo actúa si el `order_id` sigue en `_activeOrderToStory` y su estado sigue `EpisodeStatus.Active`.
    3. Cierra con `CompleteByOrderId(orderId, false)`.
  - Los episodios ya completados (éxito o fallo) no se tocan: no están en el mapa activo o su estado ya no es `Active`, y el handler retorna sin invocar nada.
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
  - `currentEpisodeOrderId`/`currentEpisodeStoryId` se conservaban hasta `LeaveRestaurantRoutine` los limpiaba **antes** de caminar a la salida y emitir `OnCustomerLeft`; el handler habría recibido siempre un id nulo.
  - Se movió la limpieza a **después** de `GameEvents.TriggerCustomerLeft(this)` (y antes de `DespawnCustomer()`). `OnReturnToPool` sigue limpiando ambos campos como respaldo.
  - No cambia el flujo de servicio exitoso (ya limpiaba el id al servir) ni el de abandono (ya cerraba como fallo antes).

### Pruebas EditMode añadidas
`Assets/_Projet/Scripts/Core/Editor/StoryEpisodeServiceEditModeTests.cs`

| Test | Verifica |
| :--- | :--- |
| `StoryService_16_CustomerLeft_ClosesOpenEpisodeAsFailed` | Con un episodio `Active` y su `order_id` mapeado, `GameEvents.TriggerCustomerLeft(customer)` lo deja en `Failed`, limpia `current_order_id` y lo saca de `_activeOrderToStory`. |
| `StoryService_17_CustomerLeft_DoesNotTouchAlreadyCompletedEpisode` | Con un episodio `Completed` + `rewardClaimed` (y un mapeo obsoleto a propósito), el evento no altera el estado, la recompensa ni el mapeo. |

Ambos tests crean el servicio en un GameObject de prueba, invocan `Awake`/`SubscribeToEvents` por reflexión y limpian con `DestroyImmediate` en `finally`.

---

## 2. App Mensajes — estado vacío legible

### Problema
El app Mensajes (`PhoneUIController.ShowMessages` → `PhoneMessageUI`) mostraba un recuadro vacío cuando no había mensajes. Dos causas:
- Si `VillageMessageService.Instance` aún no existía, `RefreshMessageList` retornaba antes de activar el estado vacío.
- El estado vacío competía en altura con el `ScrollRect` (que tenía `flexibleHeight`) y su texto quedaba sin espacio visible.

### Corrección
`Assets/_Projet/Scripts/UI/PhoneMessageUI.cs`

- Sin servicio de mensajes se trata como lista vacía (ya no se abandona el panel en blanco).
- Al no haber mensajes:
  - Se oculta el `ScrollRect` de la lista para que el estado vacío ocupe todo el alto disponible.
  - Se activa `EmptyState` y se envía al frente (`SetAsLastSibling`).
- El estado vacío ahora contiene:
  - Título **“Aún no tienes mensajes”**, 16 pt, negrita, centrado.
  - Línea secundaria **“Tus clientes y amigos te escribirán aquí”**, 14 pt, centrada.
  - Color cálido oscuro `Color(0.20f, 0.12f, 0.08f)` en ambos textos (R28).
  - `LayoutElement` con `minHeight = 120` y `flexibleHeight = 1`, `VerticalLayoutGroup` centrado (`MiddleCenter`), sin imágenes ni `Image` con sprite nulo (R27).

---

## 3. Archivos tocados

| Archivo | Cambio |
| :--- | :--- |
| `Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeService.cs` | Implementación de `OnCustomerLeftHandler` con guard de episodio activo. |
| `Assets/_Projet/Scripts/Customers/CustomerController.cs` | El `order_id` del episodio sobrevive hasta `OnCustomerLeft`. |
| `Assets/_Projet/Scripts/Core/Editor/StoryEpisodeServiceEditModeTests.cs` | Tests `StoryService_16` y `StoryService_17` + helpers de reflexión. |
| `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs` | Estado vacío con textos, color y tamaños canónicos + manejo de servicio nulo. |
| `Reports/L4_12/AGY/FIX_QC05_MENSAJES.md` | Este informe. |

---

## 4. Cumplimiento de restricciones

- Sin `git commit/push/reset/checkout/clean/stash/add`; no se borraron archivos.
- No se instalaron paquetes ni se ejecutó Unity.
- No se tocó arte, PNG, `QuestSO` originales ni el formato de guardado.
- `SaveManager` conserva sus propiedades virtuales (R19).
- Radio Elqui no se agregó a `SaveData` (R29).
- Pendiente: compilación y ejecución de los tests EditMode por parte de Claude en Unity.
