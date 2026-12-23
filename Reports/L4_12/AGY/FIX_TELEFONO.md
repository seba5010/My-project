# Corrección de hallazgos del Teléfono

**Proyecto:** Villa del Chef (Unity)
**Referencia:** `Reports/L4_12/AGY/AUDIT_TELEFONO.md`
**Alcance corregido:** hallazgos 2, 3 y 4. El hallazgo 1 se dejó intacto (no se tocó el toast ni su `raycastTarget`).
**Método:** inspección y edición estática de código. **No se ejecutó Unity** ni se compilaron escenas.

---

## Hallazgo 2 — Mensajes del jugador guardados como entrantes

### Cambios en `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`
- **`SaveLocalMessage`** ahora marca los mensajes que envía el jugador:
  - `PhoneShopService.cs:768` → `isPlayerMessage = true` al crear el `PhoneChatMessage`.
- **Normalización al cargar** (para chats ya guardados):
  - `PhoneShopService.cs:721-729` → `GetMessagesForThread` normaliza la lista antes de devolverla.
  - `PhoneShopService.cs:731-745` → nuevo helper privado `NormalizePlayerMessageFlags`: si `localOnly == true`, `isPlayerMessage == false` y `senderID` coincide con `Data.selectedPlayerCharacterID` (comparación `OrdinalIgnoreCase`), se marca `isPlayerMessage = true`.
  - `PhoneShopService.cs:714-719` → `GetLocalMessages` aplica la misma normalización por consistencia.
  - No se altera la firma pública de ningún método. `using System;` ya estaba presente (se usa `StringComparison`), no se requirieron usings nuevos.

### Ajuste necesario en `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `PhoneUIController.cs:2808-2809` → la burbuja se dibuja con `CreateChatBubble(msg.body, !msg.isPlayerMessage)`.
  - **Motivo:** `CreateChatBubble(text, incoming)` interpreta `incoming = true` como mensaje del contacto (`BubbleIn`, alineado a la izquierda; los saludos por defecto se dibujan así). Al marcar `isPlayerMessage = true`, pasar el flag directo habría invertido los mensajes del jugador a "entrantes". Con la negación, los mensajes del jugador quedan como `BubbleOut` y los del contacto como `BubbleIn`. Es la única línea fuera de `PhoneShopService` incluida en este hallazgo.

---

## Hallazgo 3 — Botón `-` del carrito eliminaba la línea al llegar a 1

- **`Assets/_Projet/Scripts/UI/PhoneUIController.cs:2499-2504`**: el botón `-` ahora solo decrementa si `line.quantity > 1`; al llegar a 1 no hace nada (se mantiene en 1).
- **Botón de quitar:** sí existe (`"✕ Quitar"`, `PhoneUIController.cs:2514-2518`), por lo que la eliminación de una línea queda exclusivamente a cargo de ese botón (`PhoneCartService.Remove`).
- `PhoneCartService.SetQuantity` no se modificó; su comportamiento `quantity <= 0` → `Remove` sigue disponible para otros llamadores.

---

## Hallazgo 4 — Avatares con `Image` visible y `sprite == null` (R27)

Todo en `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs`:
- **Icono de detalle al construirse:** `PhoneMessageUI.cs:403-407` → el `Image` se crea con `enabled = false` (sin sprite no se muestra el cuadro verde).
- **Avatar de la lista:** `PhoneMessageUI.cs:617-621` → si no hay retrato, `avImg.enabled = false` en lugar de asignar color.
- **Panel de detalle:** `PhoneMessageUI.cs:687-703` → con retrato se asigna sprite, color blanco y `enabled = true` (`:695`); sin retrato se pone `sprite = null` y `enabled = false` (`:699-701`).
- **`ApplySprite`:** `PhoneMessageUI.cs:860-867` → asigna sprite/color y hace `img.enabled = sprite != null`, con guarda `if (img == null) return;`. Ningún `Image` queda visible sin sprite.

---

## Verificación y límites
- Revisión estática de los archivos editados: no se agregaron usings, no se cambiaron firmas públicas y las referencias usadas existen (`Image.enabled`, `StringComparison` con `using System;`).
- **No se ejecutó Unity** (prohibido por la instrucción), por lo que no se generaron log de compilación ni capturas.
- No se tocaron `InventoryManager.cs`, `BuildManager.cs`, `WorkerManager.cs`, `WorkerController.cs`, `StaffMenuUI.cs` ni `CustomerManager.cs`.
- No se ejecutaron comandos git, no se borraron archivos, no se instalaron paquetes y no se tocó arte.
