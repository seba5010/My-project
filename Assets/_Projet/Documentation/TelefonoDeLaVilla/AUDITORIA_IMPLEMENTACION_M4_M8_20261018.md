# Auditoría de implementación — Manual del Teléfono V2 (M4–M8)

Fecha: 2026-10-18.
Método: revisión estática del código + `dotnet build` de ambos csproj (**0 errores**). **No** se ejecutó Unity Play Mode ni prueba en dispositivo físico.
Fuente normativa: `TELEFONO_DE_LA_VILLA_MANUAL_DE_CONSTRUCCION_V2.docx` (texto extraído para contraste).
Código revisado: `Assets/_Projet/Scripts/Phone/*`, `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (2.280 líneas), `Assets/_Projet/Scripts/Save/SaveData.cs`, `Assets/_Projet/Scripts/UI/MainMenuController.cs`.

> Este documento contrasta la **especificación** del Word con el **código real**. No acredita QA visual ni comportamiento en dispositivo. El Manual es el plan; no debe citarse como prueba de implementación.

> **Actualización 2026-10-18 (misma jornada): M4 — carrito implementado.** Se agregó `PhoneCartService` (nuevo), `PhoneShopService.TryCheckoutCart` (un único cobro por el total, reversión completa de monedas/inventario/pedidos) y las vistas `View.Carrito` / `View.CarritoResultado` en `PhoneUIController` (acceso desde la Tienda, botón "Añadir al carrito", modalidad para todo el carrito, subtotal/recargo/total, boleta y retroceso integrado). Persistencia en `SaveData.phoneCartItems` con guard de migración en `SaveManager`. Compila en ambos csproj (0 errores); **QA en Unity Play Mode y guardado/carga siguen pendientes**. Las filas M4 "sin carrito" y M5–M8 de este documento reflejan el estado **antes** de esta implementación. Registro: `AI_SESSION_LOG.md` → `VDC-TELEFONO-CARRITO-01`.

## QA rápido del carrito (para root/NVIDIA en Play Mode)

1. Tienda → "Ver Carrito de Compras (vacío)" → estado vacío correcto.
2. Seleccionar 2+ productos distintos, ajustar cantidad y usar "Añadir al carrito" en cada uno; el contador del botón crece y el estado muestra confirmación.
3. En el carrito: "+", "-", "✕ Quitar", "Seguir comprando" y retroceso del teléfono (debe volver a la Tienda).
4. Cambiar modalidad: Directo (+25 % del total de la línea) y Paquete (+5 por producto); subtotal/recargo/total deben coincidir con la suma de líneas.
5. Saldo insuficiente: el botón de confirmar queda apagado y aparece el aviso "Te faltan…".
6. Confirmar con saldo (Directo): monedas descontadas **una sola vez**, todo el inventario entregado, boleta con líneas y total; el carrito queda vacío.
7. Paquete: boleta con acceso a "Ver Mis Pedidos en Camino"; a los 120 s el paquete queda listo y el retiro suma al inventario.
8. Guardar/cargar: llenar carrito → salir → volver a entrar; el carrito persiste. Partida antigua sin `phoneCartItems` debe cargar con carrito vacío y sin errores.
9. Doble toque rápido en "Confirmar": no debe duplicar cobro ni pedidos (flujo síncrono; verificar en GameView).

---

## 1. Resumen ejecutivo

El teléfono actual es un prototipo funcional con:

- Tienda de **un producto por compra** (no carrito multi-ítem).
- Dos modalidades: entrega directa al inventario y paquete con temporizador UTC de 120 s.
- Retiro idempotente con reversión si falla el guardado, y componente opcional de buzón físico.
- Radio local (archivos del usuario), puente de estado de Spotify, enlace oficial a YouTube Music.
- Chat local con contactos fijos y perfil con datos reales del jugador.
- Badge numérico de paquetes listos en el HUD.

**No existen**: `PhoneCartService`, `PhoneOrderService`, pantalla CART/CHECKOUT/SHOPRESULT, `PhoneNotificationService`, centro de notificaciones, edición de perfil ni backend social. El estado `PENDIENTE`/`PARCIAL v0.1` que marca el Word para M4–M8 sigue siendo correcto en las piezas listadas abajo.

---

## 2. Estado por hito

| Hito | Estado | Implementado (evidencia) | Faltante principal |
|---|---|---|---|
| **M4 · Carrito, compra y recibos** | **PARCIAL — sin carrito** | `PhoneShopService.TryOrder`: compra de 1 ítem con cantidad, gating por `unlockLevel`, precio validado, recargo directo +25 %, paquete +5, máximo 20, rollback por inventario y por fallo de guardado, `orderID` y registro en `phoneShopOrders`. `PhoneShopPricing` con subtotal/recargo/`int.MaxValue`. | `PhoneCartService`, jerarquías CART/CHECKOUT/SHOPRESULT, carrito multi-ítem con edición, checkout con destino, recibo visual, lock idempotente explícito, recuperación tras crash, cálculo de total multi-ítem. |
| **M5 · Paquetes, espera y retiro** | **IMPLEMENTADO PARCIAL** | `ShowPaquetes`; estados `EnCamino → ListoParaRetirar → Entregado`; UTC (`DateTimeOffset.UtcNow`) y 120 s; `TryClaim`/`TryClaimFirstReady` con reversión; `PhoneParcelPickup` (IInteractable opcional); aceleración con fee; badge con `ReadyParcelCount()`. | Estados `Created`/`Claiming` separados, notificación única por cambio de estado, historial filtrable (hoy `ClearDeliveredOrders` borra), ETA offline verificada, ruta del buzón en escena. |
| **M6 · Música y proveedores** | **PARCIAL** | Vista Música con 3 pestañas. `CustomRadioManager` carga `.mp3/.wav/.ogg` locales y silencia el BGM. `SpotifyRemoteBridge` con estados `Desconectado/Conectando/ActivoRemoto/Error` y campos de SDK. YouTube Music vía `Application.OpenURL("https://music.youtube.com/")`. Volumen musical persistido en `SaveData.musicVolume`, ajustable desde el menú principal (`MainMenuController`), no desde el teléfono. | Playlist de pistas autorizadas del juego (`MusicLibrarySO`), ajustes de audio dentro del teléfono, audio focus móvil, controles Spotify reales (hoy es puente de estado, no SDK/OAuth), eliminar cualquier ambigüedad de "vinculado". |
| **M7 · Chat local, NPC y social** | **PARCIAL** | `ShowChat` con pestañas Conversaciones/Amigos/Perfil; contactos fijos (Sofía, Diego Serena, Elena, Don Mateo); saludo por defecto; `PhoneChatMessage` con `threadID`, `isPlayerMessage`, `localOnly`; persistencia en `phoneChatMessages`; `SaveLocalMessage` valida 1–300 caracteres; no finge envío online. | `PhoneChatStore` dedicado, contactos data-driven desde el elenco real, mensajes NPC por Quest/Event IDs, vista de amigos con datos reales, persistencia incremental con límites, teclado móvil verificado. |
| **M8 · Perfil y notificaciones** | **PARCIAL** | `ShowProfile` con nombre real (`SaveData.playerName`, fallback "Chef"), retrato del protagonista, nivel del restaurante y título honorífico alternable; atajos a paquetes/música/tienda. Badge del HUD = paquetes listos. | Vista/centro de notificaciones, `PhoneNotificationService` o event bus, leído/no leído, edición de perfil, ajustes sociales/privacidad, toggles persistentes desde el teléfono. |

---

## 3. Detalle de brechas por tarea del Manual

### M4 — Carrito, compra y recibos

| Tarea | Estado | Nota |
|---|---|---|
| M4-001 jerarquía CART | ❌ No implementada | El enum `View` no tiene `Cart` |
| M4-002 comportamiento CART | ❌ No implementada | No existe `PhoneCartService` |
| M4-003 vista CART | ❌ No implementada | — |
| M4-004 jerarquía CHECKOUT | ❌ No implementada | La modalidad se elige dentro de la ficha de producto |
| M4-005 comportamiento CHECKOUT | ⚠️ Parcial | Modalidad, gastos, total y confirmación por 1 ítem; sin carrito ni destino |
| M4-006 vista CHECKOUT | ❌ No implementada | — |
| M4-007 jerarquía SHOPRESULT | ❌ No implementada | — |
| M4-008 comportamiento SHOPRESULT | ⚠️ Parcial | `PhoneShopOrder` + mensaje de confirmación; sin boleta visual ni seguimiento dedicado |
| M4-009 vista SHOPRESULT | ❌ No implementada | — |
| M4-010 persistencia temporal del carrito | ❌ No aplica | No hay carrito; los pedidos sí persisten |
| M4-011 cálculo comprobable | ✅ | `PhoneShopPricing` valida precios, cantidad y desborde |
| M4-012 checkout idempotente | ⚠️ Parcial | No hay lock/token explícito; el flujo es síncrono de un solo paso |
| M4-013 atomicidad ante crash | ⚠️ Parcial | Reversión en memoria si falla `SaveGame`; no hay diario preparado/confirmado |
| M4-014 respaldo temporal | ✅ | Reversión de moneda e ítem si falla inventario o guardado |

### M5 — Paquetes

| Tarea | Estado | Nota |
|---|---|---|
| M5-001 a M5-009 (vistas/estados/retiro) | ✅/⚠️ | `ShowPaquetes`, detalle inline, `TryClaim`, componente físico opcional |
| M5-010 máquina de estados | ⚠️ Parcial | 3 estados (`EnCamino/ListoParaRetirar/Entregado`), sin `Created/Claiming` |
| M5-011 persistencia UTC | ✅ | `availableAtUtc` persistido; reloj UTC |
| M5-012 buzón interactuable | ✅ | `PhoneParcelPickup` implementa `IInteractable`; prefab/arte manual pendiente |
| M5-013 cajas en mundo | ⏳ | Sin asset/prefab integrado |
| M5-014 notificación de llegada | ⚠️ Parcial | Badge de paquetes listos; sin alerta única por transición |

### M6 — Música

| Tarea | Estado | Nota |
|---|---|---|
| M6-001 a M6-009 (vista y pestañas) | ✅/⚠️ | 3 pestañas; Spotify como puente de estado; YouTube por enlace oficial |
| M6-004/005/006 playlist local autorizada | ⚠️ | `CustomRadioManager` reproduce archivos locales del usuario, no una `MusicLibrarySO` del juego |
| M6-010 a M6-015 YouTube/Radio | ✅/⚠️ | Enlace oficial y radio local; no hay emisoras licenciadas integradas |
| M6-016 a M6-018 ajustes en teléfono | ❌ | Los sliders están en el menú principal, no en la app Música |
| M6-019 a M6-024 separación/facade/audio focus | ⚠️ | Puente y radio separados; audio focus móvil no verificado |

### M7 — Chat

| Tarea | Estado | Nota |
|---|---|---|
| M7-001 a M7-009 vistas CHATS/THREAD/FRIENDS | ✅/⚠️ | Vista y pestañas existen; contactos fijos, sin store dedicado |
| M7-010 a M7-012 NPCCHAT | ❌/⚠️ | No hay mensajes NPC vinculados a Quest/Event |
| M7-013 canales local/online | ✅ | `localOnly = true`; no simula usuario real |
| M7-014 persistencia limitada | ⚠️ | Guardado completo de la lista; sin límite/rate limit |
| M7-015 diálogos NPC data-driven | ❌ | Contactos y saludos fijos en código |
| M7-016 teclado móvil | ⏳ | No verificado en dispositivo |
| M7-017 backend social futuro | ✅ (spec) | Correctamente no implementado |

### M8 — Perfil y notificaciones

| Tarea | Estado | Nota |
|---|---|---|
| M8-001 a M8-003 PROFILE | ✅/⚠️ | Nombre, retrato, nivel y título reales; sin edición |
| M8-004 a M8-009 PROFILEEDIT/SOCIALSET | ❌ | No existen vistas de edición ni ajustes sociales |
| M8-010 a M8-012 NOTIFICATIONS | ❌ | No hay vista ni servicio de notificaciones |
| M8-013 progreso perfil | ✅ | `playerName`, avatar y nivel desde SaveData/Progression |
| M8-014 notification event bus | ❌ | Sólo badge de paquetes |
| M8-015 preferencias persistentes | ⚠️ | `musicVolume`/`sfxVolume` persisten, pero se ajustan fuera del teléfono |
| M8-016 privacidad futura | ✅ (spec) | No hay servicios falsos anunciados |

Leyenda: ✅ implementado · ⚠️ parcial · ❌ no implementado · ⏳ requiere Unity/dispositivo.

---

## 4. Conclusión y siguientes pasos sugeridos

1. **M4**: si se quiere cumplir el Word, crear `PhoneCartService` + vista CART + CHECKOUT + recibo; mientras no exista, el Manual debe marcar M4 como **NO IMPLEMENTADO** (no "parcial").
2. **M5**: completar notificación única por transición y verificar ETA offline; el resto está sustancialmente cubierto.
3. **M6**: decidir si la radio local de archivos del usuario reemplaza a `MusicLibrarySO` o si se restringe a pistas autorizadas; mover los sliders de audio al teléfono si el Manual es contractual.
4. **M7**: reemplazar contactos fijos por el elenco real y vincular mensajes a Quest/Event IDs.
5. **M8**: implementar centro de notificaciones o retirar la promesa del Manual.
6. **QA**: todo lo anterior requiere Play Mode y, para M6/M7, prueba en dispositivo físico antes de declarar PASS.

> Ninguna de estas brechas bloquea el restaurante ni la plaza. Son alcance del hito Teléfono (M4–M8), no del cierre actual de la cuadra.
