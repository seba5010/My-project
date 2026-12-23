# Auditoría funcional — Teléfono (`PhoneUIController` + apps)

**Alcance (solo lectura):** `Assets/_Projet/Scripts/UI/PhoneUIController.cs`, `PhoneUIController.Apps.cs`, `PhoneUIController.Missions.cs`, `PhoneUIController.MusicUnified.cs`, `PhoneUIController.RecipeBook.cs`, `PhoneUIController.Multijugador.cs`, `PhoneUIController.Mapa.cs`, `PhoneUIController.Milagros.cs`, `PhoneUIController.BookMockup.cs`, `PhoneUIController.SecretClues.cs`; servicios relacionados `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`, `PhoneCartService.cs`, `PhoneMerchantPricing.cs`, `PhoneShopModels.cs`; app Mensajes `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs`; guardia de foco `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs`.

**Método:** inspección estática de código (sin ejecución de Unity). Se reportan solo hallazgos demostrables en código.

**Fuera de alcance / descartado por falta de evidencia:** no se observó uso de `Time.timeScale`/pausa en el teléfono; `BlocksWorldInput` depende de `opened` (`PhoneUIController.cs:1149`) y el cierre (`TogglePhone`/`ForceClosePhone`/`ApplyPhoneReveal`) limpia `opened` y raycasts (`1124-1169`, `341-349`, `735-748`); no se encontró doble suscripción de listeners al reabrir pantallas porque `BeginScreen()` destruye y reconstruye el contenido (`1229-1251`) y las suscripciones globales se balancean en `OnEnable/OnDisable` (`287-307`, `68-75`); las compras directas/paquete/carrito tienen lock y rollback en servicio (`PhoneShopService.cs:255-270`, `366-380`, `297-342`, `438-516`). No se evidenció cobro sin entrega o entrega sin cobro en esos flujos.

---

## Hallazgos

### 1) [Alta] El toast de estado tapa los toques del área inferior durante 4 segundos
- **Archivo/línea:** `Assets/_Projet/Scripts/UI/PhoneUIController.cs:965-977`, `3801-3810` (también overlay activo `740-746`).
- **Evidencia:** el toast se crea con `Image` de fondo (`toastBackground`) sin `raycastTarget = false` (`972-976`). Al mostrar estado, se activa y se pone al frente con `SetAsLastSibling()` (`3806-3808`) y permanece visible hasta que `toastRemaining` llega a 0 (`519-523`, timeout 4 s en `3808`).
- **Escenario concreto:** abrir Tienda, pulsar `+ Al Carrito` o confirmar una compra; `SetStatus(...)` muestra el toast (`1958`, `2320`, `2528`). Durante los siguientes ~4 s, el usuario intenta tocar un botón en la franja inferior del teléfono (p. ej. botones cercanos al borde inferior del viewport/contenido visible). 
- **Impacto:** el `Image` del toast captura el raycast y los botones debajo no responden temporalmente. Afecta cualquier app que use `SetStatus` (Tienda/Carrito/Perfil/Misiones, etc.).
- **Severidad:** Alta.

### 2) [Alta] Los mensajes enviados por el jugador en Chat se guardan y se muestran como mensajes entrantes del contacto
- **Archivo/línea:** `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:732-761`; `Assets/_Projet/Scripts/Phone/PhoneShopModels.cs:24-35`; `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2799-2811`, `2828-2891`.
- **Evidencia:** `SaveLocalMessage` crea `PhoneChatMessage` con `threadID`, `senderID`, `body`, `localOnly`, `createdAtUtc`, pero nunca asigna `isPlayerMessage` (`PhoneShopService.cs:742-751`). El modelo define `isPlayerMessage = false` por defecto (`PhoneShopModels.cs:32`). La UI renderiza cada mensaje del hilo con `CreateChatBubble(msg.body, msg.isPlayerMessage)` (`PhoneUIController.cs:2808-2809`). Las acciones rápidas y el composer guardan con `SaveLocalMessage(...)` (`2831`, `2838`, `2845`, `2888`).
- **Escenario concreto:** abrir Teléfono > Chat > Sofía, tocar `¡Hola!` o escribir "Pedido listo" y pulsar `Enviar`; al refrescarse el chat (`ShowChat()`), el mensaje queda almacenado en el hilo y se dibuja como burbuja entrante (`incoming=true`) del contacto.
- **Impacto:** la conversación invierte el sentido de los mensajes del jugador, confundiendo contactos/historial local. No hay pérdida de datos, pero sí bug funcional de UI/estado visible.
- **Severidad:** Alta.

### 3) [Media] El botón `-` del carrito elimina la línea al llegar de 1 a 0 (comportamiento inconsistente y destructivo)
- **Archivo/línea:** `Assets/_Projet/Scripts/UI/PhoneUIController.cs:2500-2505`; `Assets/_Projet/Scripts/Phone/PhoneCartService.cs:75-100`.
- **Evidencia:** la UI del carrito llama `PhoneCartService.SetQuantity(item.ingredientID, line.quantity - 1, out _)` al pulsar `-` (`2501-2504`). `SetQuantity` interpreta `quantity <= 0` como eliminación: `if (quantity <= 0) return Remove(itemID, out message);` (`90`). En cambio, el selector de cantidad de Tienda sí clampa a mínimo 1 (`1910-1914`).
- **Escenario concreto:** carrito con "Tomate x1"; el usuario pulsa `-` esperando dejarlo en 1 o no bajar más; la línea se elimina del carrito.
- **Impacto:** borrado accidental de líneas del carrito y comportamiento inconsistente entre Tienda (`mínimo 1`) y Carrito (`-` elimina en 1). El servicio/total no queda corrupto, pero la acción del botón no corresponde al control de cantidad.
- **Severidad:** Media.

### 4) [Media] Mensajes (PhoneMessageUI) muestra avatares como cuadro visible con `sprite == null` cuando no hay retrato (R27)
- **Archivo/línea:** `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs:401-407`, `605-623`, `684-698`, `855-866`.
- **Evidencia:** el icono de detalle se crea como `Image` habilitada con color sólido y sin sprite (`403-407`). En la lista, si no hay retrato se asigna `avImg.color = EmeraldGreen` pero no se deshabilita ni se asigna sprite (`609-623`). En detalle, cuando no hay retrato se hace `sprite = null`, `color = EmeraldGreen` y se deja visible (`695-698`). `ApplySprite` tampoco deshabilita cuando `sprite == null` (`855-866`).
- **Escenario concreto:** abrir Teléfono > Mensajes con un remitente cuyo retrato no resuelve `V8IdentityResolver.GetPortrait(...)`; la fila y/o panel de detalle muestran un cuadrado verde vacío (imagen habilitada sin sprite). Antes de seleccionar mensaje, el icono de detalle también queda como cuadro verde vacío.
- **Impacto:** incumple R27 ("nunca dejar un Image visible con sprite == null" / evitar placeholders visibles) y muestra un placeholder gráfico no deseado en la app Mensajes.
- **Severidad:** Media.

---

## Resumen
- **Hallazgos confirmados:** 4.
- **Riesgo principal:** bloqueo temporal de interacción por el toast superpuesto (afecta varias apps) y corrupción semántica de la conversación de Chat (mensajes propios renderizados como entrantes).
- **No demostrados:** pausa/timeScale al cerrar, bloqueo de input persistente al cerrar, doble suscripción de listeners al reabrir, cobro sin entrega/entrega sin cobro, cantidades `+/-/1/5/10` mal calculadas en Tienda, carrito que no se vacía tras checkout exitoso.