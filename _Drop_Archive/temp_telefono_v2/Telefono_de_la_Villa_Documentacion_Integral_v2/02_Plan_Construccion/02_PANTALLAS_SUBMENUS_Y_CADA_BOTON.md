# TELÉFONO DE LA VILLA — ESPECIFICACIÓN DE CADA PANTALLA Y CONTROL

**Estado:** diseño de producto / interfaces pendientes de implementación completa. Las PNG son referencias visuales, no evidencia de una escena de Unity.
**Convención:** `BTN-*` tiene orden, acción, condición y comportamiento de error en `03_MATRIZ_COMPLETA_BOTONES.csv`. Diseño de acciones futuras no significa funcionalidad lista.

## Navegación canónica

```text
Restaurant / HUD
 └─ TELÉFONO [pestaña, abajo derecha]
     └─ HOME [launcher]
         ├─ Tienda → Catálogo → Producto → Carrito → Confirmación → Resultado
         ├─ Paquetes → En camino | Listos | Historial → Pedido → Reclamar
         ├─ Música → Local | Spotify | YouTube Music | Radio → Ajustes
         ├─ Chat → Conversaciones → Hilo | Amigos | NPC
         ├─ Perfil → Ver | Editar | Privacidad
         └─ Notificaciones → Paquetes | NPC | Sistema
```

### Norma de navegación
- Botón Volver: último destino en la pila, nunca borra el carrito ni el pedido. X: cerrar teléfono. Pestaña TELÉFONO: abre/cierra global. Escape/Android Back: cierra modal primero, luego submenú, luego teléfono.
- Un solo panel modal activo; sin escenas adicionales, salvo enlace externo al usuario; overlay no pausa necesariamente el reloj de la cocina.
- Cada pantalla debe implementar Loading, Empty, Ready, Error, Disabled (cuando aplique). Textos de bloqueo deben decir la causa.
- Los elementos ordenados aquí se leen **de arriba hacia abajo, y en cada fila de izquierda a derecha**; el prefab debe usar navegación por foco en el mismo orden.

## Definición visual y funcional por vista

### HUD — Pestaña del teléfono en HUD
**Objetivo:** Entrada en esquina inferior derecha; el restaurante continúa visible.
**Jerarquía Unity propuesta:** `Canvas > SafeArea > PhoneDock > BtnPhone; PanelPhone desliza desde lateral`.
**Conexiones:** PhoneNavigation; bandeja pedidos.
**Invariantes y fallos:** Bloquear input de mundo bajo panel; dejar safe area, sin duplicar EventSystem.
**Hito:** `M1`. **Criterio de cierre:** abrir/cerrar táctil y mouse sin tocar cocinas detrás.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-HUD-01` | TELÉFONO | toggle abre/cierra PhoneRoot | visible en Restaurant | si panel abierto evita touches a mundo |
| 2 · `BTN-HUD-02` | Badge número | abrir Paquetes / contador informativo | solo si hay pendientes | no marca leído hasta ver lista |
| 3 · `BTN-HUD-03` | X cerrar | cerrar panel y volver foco a juego | panel abierto | sin disparar input de world |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### HOME — Inicio / lanzador de apps
**Objetivo:** Cinco aplicaciones y notificaciones.
**Jerarquía Unity propuesta:** `PhoneRoot > AppHome > Header/Clock/AppGrid/BadgeDock`.
**Conexiones:** PhoneNavigation; PhoneNotificationService.
**Invariantes y fallos:** No cambiar escenas; volver conserva estado del carrito.
**Hito:** `M2`. **Criterio de cierre:** abrir cada app y regresar sin reiniciar procesos.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-HOME-01` | Tienda | navegar SHOP | siempre | mantener selección app |
| 2 · `BTN-HOME-02` | Paquetes | navegar PARCELS | siempre | refrescar pedidos |
| 3 · `BTN-HOME-03` | Música | navegar MUSIC | siempre | estado honesto plataformas |
| 4 · `BTN-HOME-04` | Chat | navegar CHATS | siempre | sin conectividad falsa |
| 5 · `BTN-HOME-05` | Mi perfil | navegar PROFILE | siempre | datos guardado |
| 6 · `BTN-HOME-06` | Notificaciones | navegar NOTIFICATIONS | siempre | marcar vistas solo al abrir |
| 7 · `BTN-HOME-07` | Inicio | volver HOME | siempre | sin perder carrito |
| 8 · `BTN-HOME-08` | X | cerrar teléfono | siempre | no perder estado |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### SHOP — Tienda: catálogo
**Objetivo:** Catálogo real por categorías con filtros y stock informado.
**Jerarquía Unity propuesta:** `Apps/Shop/Catalog > Search/Filters/Categories/ProductGrid/CartBar`.
**Conexiones:** PhoneCatalogService; IngredientSO; VendorSO si se aprueba.
**Invariantes y fallos:** No mostrar stock ilimitado falso; no vender item inexistente; distinguir mueble de ingrediente.
**Hito:** `M3`. **Criterio de cierre:** categorías correctas y lista data-driven sin duplicados.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-SHOP-01` | Volver | volver HOME | siempre | persistir carrito |
| 2 · `BTN-SHOP-02` | Buscar | filtrar por nombre e ID | texto valido | sin coincidencia muestra vacío |
| 3 · `BTN-SHOP-03` | Borrar búsqueda | limpiar filtro | siempre | restaura vista |
| 4 · `BTN-SHOP-04` | Todos | filtrar todo | siempre | sin duplicados |
| 5 · `BTN-SHOP-05` | Verduras | filtrar vegetales | catálogo existente | vacío real |
| 6 · `BTN-SHOP-06` | Carnes | filtrar carnes | catálogo existente | no inventar stock |
| 7 · `BTN-SHOP-07` | Despensa | filtrar despensa | catálogo existente | stock explícito |
| 8 · `BTN-SHOP-08` | Semillas | filtrar semillas | activos existentes | puede estar pendiente si no hay asset |
| 9 · `BTN-SHOP-09` | Procesados | filtrar procesados | activos existentes | identidad insumo |
| 10 · `BTN-SHOP-10` | Decoración | filtrar decoración | furniture service activo | indicar disponible o futuro |
| 11 · `BTN-SHOP-11` | Muebles | filtrar muebles | furniture integrado | nunca a Ingredient inventory |
| 12 · `BTN-SHOP-12` | Electrodomésticos | filtrar estaciones | furniture integrado | valida placement |
| 13 · `BTN-SHOP-13` | Ordenar precio | alternar asc/desc | lista > 1 | estable tie-break ID |
| 14 · `BTN-SHOP-14` | Solo disponibles | mostrar stock/level válidos | conocer stock | estado separado |
| 15 · `BTN-SHOP-15` | Tarjeta producto | abrir PRODUCT | ítem válido | si inválido advertir |
| 16 · `BTN-SHOP-16` | Agregar rápido | sumar 1 al carrito | desbloqueado | actualizar badge o error |
| 17 · `BTN-SHOP-17` | - cantidad tarjeta | decrementar propuesta | cantidad >1 | mínimo 1 |
| 18 · `BTN-SHOP-18` | + cantidad tarjeta | incrementar propuesta | bajo límite | mostrar límite |
| 19 · `BTN-SHOP-19` | Ver carrito | abrir CART | siempre | carrito vacío explícito |
| 20 · `BTN-SHOP-20` | Recargar | volver a consultar catálogo | siempre | no vaciar carrito |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### PRODUCT — Tienda: ficha de producto
**Objetivo:** Detalle, cantidad, desbloqueo y agregado al carrito.
**Jerarquía Unity propuesta:** `Apps/Shop/ProductDetail > Hero/Price/Stock/Quantity/Buttons`.
**Conexiones:** PhoneCartService; CatalogEntry; InventoryManager.
**Invariantes y fallos:** No permitir quantity 0, negativa, >máximo ni overflow; bloquear level.
**Hito:** `M3`. **Criterio de cierre:** costo y cantidad coinciden con carrito y checkout.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-PRODUCT-01` | Volver | regresar SHOP | siempre | conservar filtro |
| 2 · `BTN-PRODUCT-02` | Imagen | mostrar preview legible | asset válido | fallback sin reemplazar sprite |
| 3 · `BTN-PRODUCT-03` | - cantidad | decrementar | qty >1 | desactivado en mínimo |
| 4 · `BTN-PRODUCT-04` | + cantidad | incrementar | qty <máx | desactivado en máximo |
| 5 · `BTN-PRODUCT-05` | Máximo | poner máximo válido | stock/qty conocido | no exceder permitido |
| 6 · `BTN-PRODUCT-06` | Agregar al carrito | agregar qty | desbloqueado | error sin cobro |
| 7 · `BTN-PRODUCT-07` | Comprar ahora | abrir CHECKOUT con item | desbloqueado | requiere confirmación posterior |
| 8 · `BTN-PRODUCT-08` | Ver requisitos | mostrar nivel/stock | siempre | texto claro |
| 9 · `BTN-PRODUCT-09` | Cerrar | volver SHOP | siempre | no borra carrito |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### CART — Tienda: carrito
**Objetivo:** Edición de artículos antes de compra.
**Jerarquía Unity propuesta:** `Apps/Shop/Cart > ItemRows/Summary/PrimaryCTA`.
**Conexiones:** PhoneCartService.
**Invariantes y fallos:** Eliminar última unidad no deja item negativo, confirma vaciado.
**Hito:** `M4`. **Criterio de cierre:** resumen suma todos ítems y conserva selección.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-CART-01` | Volver | volver SHOP | siempre | preservar artículos |
| 2 · `BTN-CART-02` | - unidad | reducir item | cantidad >1 | qty 1 eliminar confirmado |
| 3 · `BTN-CART-03` | + unidad | aumentar ítem | stock y máximo | advertir stock |
| 4 · `BTN-CART-04` | Eliminar | quitar ítem | siempre | confirmar si se desea |
| 5 · `BTN-CART-05` | Vaciar carrito | vaciar todos | carrito no vacío | confirmación |
| 6 · `BTN-CART-06` | Continuar comprando | SHOP | siempre | mantener totales |
| 7 · `BTN-CART-07` | Entrega directa | elegir modo | items compatibles | recalcula recargo |
| 8 · `BTN-CART-08` | Por paquete | elegir modo | items compatibles | recalcula ETA |
| 9 · `BTN-CART-09` | Confirmar pedido | abrir CHECKOUT | no vacío | solo navegar, no cobrar |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### CHECKOUT — Tienda: confirmar pedido
**Objetivo:** Destino, modalidad de entrega, gastos, total y confirmación.
**Jerarquía Unity propuesta:** `Apps/Shop/Checkout > DeliveryTabs/Destination/OrderSummary/Confirm`.
**Conexiones:** PhoneOrderService; EconomyManager; SaveManager.
**Invariantes y fallos:** Deshabilitar doble envío; rollback si fallo, no cobrar sin entregar o registrar.
**Hito:** `M4`. **Criterio de cierre:** un solo pedido por confirmación y saldo correcto.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-CHECKOUT-01` | Volver carrito | volver CART | siempre | sin cobrar |
| 2 · `BTN-CHECKOUT-02` | Entrega inmediata | elegir Directo | productos compatibles | mostrar recargo transparente |
| 3 · `BTN-CHECKOUT-03` | Enviar paquete | elegir Paquete | productos compatibles | mostrar duración y cuota |
| 4 · `BTN-CHECKOUT-04` | Destino inventario | elegir inventario | solo ingredient | entrega directa o claim |
| 5 · `BTN-CHECKOUT-05` | Destino buzón | elegir retiro físico | buzón registrado | si falta buzón mostrar no disponible |
| 6 · `BTN-CHECKOUT-06` | Desglose | expandir subtotal y envío | siempre | total validado |
| 7 · `BTN-CHECKOUT-07` | Política de stock | abrir información | siempre | sin vender promesas |
| 8 · `BTN-CHECKOUT-08` | Confirmar compra | procesar pedido una vez | stock saldo y capacidad | bloquear CTA durante operación |
| 9 · `BTN-CHECKOUT-09` | Cancelar compra | volver CART | siempre | ningún cargo |
| 10 · `BTN-CHECKOUT-10` | Cerrar | cerrar pedido y mantener carrito | siempre | no cambia saldo |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### SHOPRESULT — Tienda: resultado
**Objetivo:** Boleta del pedido, seguimiento y acceso a paquetes.
**Jerarquía Unity propuesta:** `Apps/Shop/OrderResult > Receipt/Status/Buttons`.
**Conexiones:** PhoneOrderRecord.
**Invariantes y fallos:** Si error mostrar explicación sin celebrar compra.
**Hito:** `M4`. **Criterio de cierre:** pedido con ID y cantidad verificables.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-SHOPRESULT-01` | Ver pedido | abrir PARCELDETAIL | pedido creado | muestra ID |
| 2 · `BTN-SHOPRESULT-02` | Ir a paquetes | abrir PARCELS | siempre | actualiza lista |
| 3 · `BTN-SHOPRESULT-03` | Seguir comprando | abrir SHOP | siempre | carrito reset tras éxito |
| 4 · `BTN-SHOPRESULT-04` | Cerrar | volver HOME | siempre | recibo consultable |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### PARCELS — Paquetes: bandeja
**Objetivo:** Estados En camino, Listos, Historial.
**Jerarquía Unity propuesta:** `Apps/Parcels/Inbox > Tabs/OrderRows/Filter`.
**Conexiones:** PhoneOrderService; UTC.
**Invariantes y fallos:** No reclamar En camino ni reclamado, refrescar al abrir y al volver.
**Hito:** `M5`. **Criterio de cierre:** filtros separan estados sin perder historial.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-PARCELS-01` | Volver | volver HOME | siempre | preservar filtro |
| 2 · `BTN-PARCELS-02` | En camino | filtrar pedidos activos | siempre | ETA claro |
| 3 · `BTN-PARCELS-03` | Listos | filtrar retirables | siempre | badges |
| 4 · `BTN-PARCELS-04` | Historial | filtrar entregados | siempre | no eliminar |
| 5 · `BTN-PARCELS-05` | Todos | mostrar todos | siempre | orden UTC |
| 6 · `BTN-PARCELS-06` | Actualizar | releer UTC | siempre | no fuerza entrega |
| 7 · `BTN-PARCELS-07` | Fila pedido | abrir PARCELDETAIL | ID existe | evita null |
| 8 · `BTN-PARCELS-08` | Reclamar | abrir PICKUP | estado listo | deshabilitar en camino |
| 9 · `BTN-PARCELS-09` | Ir a tienda | navegar SHOP | siempre | mantener estado |
| 10 · `BTN-PARCELS-10` | Ayuda | mostrar explicación | siempre | no altera datos |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### PARCELDETAIL — Paquetes: seguimiento
**Objetivo:** Pedido, contenido, ETA, destino y estado detallado.
**Jerarquía Unity propuesta:** `Apps/Parcels/Detail > Tracking/Items/Events/Actions`.
**Conexiones:** PhoneOrderRecord.
**Invariantes y fallos:** UTC offline y cambios de reloj; no exponer tiempo negativo.
**Hito:** `M5`. **Criterio de cierre:** ETA y estado robustos tras guardar y recargar.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-PARCELDETAIL-01` | Volver | volver PARCELS | siempre | preservar scroll |
| 2 · `BTN-PARCELDETAIL-02` | Ver contenido | desplegar ítems | siempre | tipo correcto |
| 3 · `BTN-PARCELDETAIL-03` | Seguimiento | desplegar estado ETA | siempre | sin tiempos negativos |
| 4 · `BTN-PARCELDETAIL-04` | Reclamar | abrir PICKUP | estado listo | si no aviso |
| 5 · `BTN-PARCELDETAIL-05` | Reintentar actualización | consultar estado | siempre | sin duplicar |
| 6 · `BTN-PARCELDETAIL-06` | Ver buzón | enfocar objeto en mapa | si existe | si no disponible informar |
| 7 · `BTN-PARCELDETAIL-07` | Cerrar | volver lista | siempre | no cambia pedido |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### PICKUP — Paquetes: retiro
**Objetivo:** Reclamar al teléfono o buzón físico opcional.
**Jerarquía Unity propuesta:** `Apps/Parcels/Pickup > Summary/BtnClaim/Receipt`.
**Conexiones:** PhoneOrderService; InventoryManager; BuildManager si es mueble.
**Invariantes y fallos:** Entrega idempotente ante clic doble, crash, reload; valida inventario.
**Hito:** `M5`. **Criterio de cierre:** solo una entrega por orderID y mensajes claros.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-PICKUP-01` | Volver | volver PARCELDETAIL | siempre | pedido permanece |
| 2 · `BTN-PICKUP-02` | Abrir paquete | ejecutar claim transaccional | ListoParaRetirar | única recompensa |
| 3 · `BTN-PICKUP-03` | Retirar todo | claim secuencial seguro | todos listos | fallos independientes con resumen |
| 4 · `BTN-PICKUP-04` | Ver inventario | abrir InventoryUI | claim exitoso | no bloquea mundo |
| 5 · `BTN-PICKUP-05` | Volver a paquetes | PARCELS | siempre | refresh |
| 6 · `BTN-PICKUP-06` | Cerrar | volver HOME | siempre | historial persistente |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### MUSIC — Música: menú
**Objetivo:** Selector local, Spotify, YouTube Music y radio.
**Jerarquía Unity propuesta:** `Apps/Music/Home > ProviderTabs/ConnectionCards/MiniPlayer`.
**Conexiones:** PhoneMusicFacade; AudioManager.
**Invariantes y fallos:** No afirmar vinculado si solo se abre enlace.
**Hito:** `M6`. **Criterio de cierre:** cada proveedor muestra capacidades reales.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-MUSIC-01` | Spotify | abrir SPOTIFY | siempre | proveedor separado |
| 2 · `BTN-MUSIC-02` | YouTube Music | abrir YTMUSIC | siempre | no controlar playback ajeno |
| 3 · `BTN-MUSIC-03` | Música local | abrir MUSICLOCAL | siempre | audio autorizado |
| 4 · `BTN-MUSIC-04` | Radio local | abrir RADIO | siempre | contenido licenciado |
| 5 · `BTN-MUSIC-05` | Ajustes | abrir MUSICSET | siempre | persistencia |
| 6 · `BTN-MUSIC-06` | Volver | HOME | siempre | local puede seguir sonando |
| 7 · `BTN-MUSIC-07` | MiniPlayer | abrir MUSICLOCAL | si pista local | estado exacto |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### MUSICLOCAL — Música: biblioteca local
**Objetivo:** Playlist de pistas autorizadas del juego.
**Jerarquía Unity propuesta:** `Apps/Music/Local > Playlist/TrackRows/Player`.
**Conexiones:** AudioManager; MusicLibrarySO.
**Invariantes y fallos:** No cargar música ajena ni reproducir sin licencia.
**Hito:** `M6`. **Criterio de cierre:** play/pause/prev/next y volumen de audio propio.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-MUSICLOCAL-01` | Play | reproducir pista local | audio válido | cambio AudioManager |
| 2 · `BTN-MUSICLOCAL-02` | Pausa | pausar pista local | reproduciendo | no afecta SFX |
| 3 · `BTN-MUSICLOCAL-03` | Anterior | pista previa | playlist>1 | wrap opcional |
| 4 · `BTN-MUSICLOCAL-04` | Siguiente | pista siguiente | playlist>1 | skip válido |
| 5 · `BTN-MUSICLOCAL-05` | Barra progreso | seek | solo si soportado | si no, deshabilitar |
| 6 · `BTN-MUSICLOCAL-06` | Volumen | ajustar música | siempre | guardado |
| 7 · `BTN-MUSICLOCAL-07` | Mute | silenciar local | siempre | SFX preservado |
| 8 · `BTN-MUSICLOCAL-08` | Repetir | cambiar repeat | local | estado marcado |
| 9 · `BTN-MUSICLOCAL-09` | Aleatorio | cambiar shuffle | local | reproducible |
| 10 · `BTN-MUSICLOCAL-10` | Fila pista | seleccionar canción | asset legal | nombre y autor |
| 11 · `BTN-MUSICLOCAL-11` | Playlists | abrir lista | siempre | seleccionar local |
| 12 · `BTN-MUSICLOCAL-12` | Volver | MUSIC | siempre | no pausa sin política |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### SPOTIFY — Música: Spotify
**Objetivo:** Estado de vinculación; acceso oficial externo, integración futura.
**Jerarquía Unity propuesta:** `Apps/Music/Spotify > State/Connect/ExternalLink/Info`.
**Conexiones:** SDK/OAuth solo tras estudio permisos.
**Invariantes y fallos:** UI no simula control ni acceso si no existe API autorizada.
**Hito:** `M6`. **Criterio de cierre:** botón enlace funciona y estado indica No vinculado por defecto.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-SPOTIFY-01` | Vincular cuenta | inicio OAuth/SDK | solo SDK implementado | si no, mostrar próximamente |
| 2 · `BTN-SPOTIFY-02` | Abrir Spotify | enlace oficial | siempre | Application.OpenURL |
| 3 · `BTN-SPOTIFY-03` | Actualizar estado | consultar sesión SDK | solo integración real | sin falsos positivos |
| 4 · `BTN-SPOTIFY-04` | Desvincular | revocar token | solo si OAuth real | limpia acceso |
| 5 · `BTN-SPOTIFY-05` | Ver ayuda | texto requisitos | siempre | no copiar música |
| 6 · `BTN-SPOTIFY-06` | Volver | MUSIC | siempre | estado conservado |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### YTMUSIC — Música: YouTube Music
**Objetivo:** Acceso a servicio oficial y estado honesto.
**Jerarquía Unity propuesta:** `Apps/Music/YouTubeMusic > State/ExternalLink/Info`.
**Conexiones:** Application.OpenURL; servicio oficial.
**Invariantes y fallos:** Prohibido extraer audio/video o esconder player para audio-only.
**Hito:** `M6`. **Criterio de cierre:** enlace abre web/app y juego mantiene control propio.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-YTMUSIC-01` | Abrir YouTube Music | enlace oficial | siempre | no audio extract |
| 2 · `BTN-YTMUSIC-02` | Ver opciones | explicar integración permitida | siempre | sin promesas |
| 3 · `BTN-YTMUSIC-03` | Vincular | solo OAuth autorizada futura | cuando aprobada | si no disabled |
| 4 · `BTN-YTMUSIC-04` | Desvincular | borrar auth real | si conectado | no simular |
| 5 · `BTN-YTMUSIC-05` | Volver | MUSIC | siempre | continúa audio propio |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### RADIO — Música: radio local
**Objetivo:** Emisoras o pistas locales debidamente autorizadas.
**Jerarquía Unity propuesta:** `Apps/Music/Radio > StationList/NowPlaying/Info`.
**Conexiones:** AudioManager o streaming autorizado futuro.
**Invariantes y fallos:** No incluir streaming sin derechos ni URLs ficticias.
**Hito:** `M6`. **Criterio de cierre:** solo emisoras/pistas legalmente disponibles.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-RADIO-01` | Lista emisoras | mostrar fuentes licenciadas | si existen | mostrar sin contenido si ninguna |
| 2 · `BTN-RADIO-02` | Play emisora | reproducir fuente autorizada | URL válida/licencia | fallo red tratado |
| 3 · `BTN-RADIO-03` | Pausar | pausar fuente | si streaming activo | sin buffer infinito |
| 4 · `BTN-RADIO-04` | Favorita | alternar lista local | si existe | guardar |
| 5 · `BTN-RADIO-05` | Volumen | ajustar fuente | siempre | sin afectar SFX |
| 6 · `BTN-RADIO-06` | Actualizar | reconectar fuente | con red | mostrar error |
| 7 · `BTN-RADIO-07` | Volver | MUSIC | siempre | según política audio |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### MUSICSET — Música: ajustes
**Objetivo:** Volumen, prioridad SFX, reproducción al volver, privacidad.
**Jerarquía Unity propuesta:** `Apps/Music/Settings > AudioSliders/Toggles/Help`.
**Conexiones:** AudioManager; SaveData musicVolume.
**Invariantes y fallos:** Persistir preferencias; evitar audio doble móvil.
**Hito:** `M6`. **Criterio de cierre:** ajustes permanecen tras reinicio.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-MUSICSET-01` | Volumen música | cambiar musicVolume | siempre | persistir |
| 2 · `BTN-MUSICSET-02` | Volumen efectos | cambiar sfxVolume | siempre | persistir |
| 3 · `BTN-MUSICSET-03` | Silenciar cuando minimizada | toggle audio focus | móvil | respetar plataforma |
| 4 · `BTN-MUSICSET-04` | Reproducir en segundo plano | toggle condicionado | plataforma permite | sin garantía externa |
| 5 · `BTN-MUSICSET-05` | Restaurar valores | reset prefs | confirmación | no toca progreso |
| 6 · `BTN-MUSICSET-06` | Volver | MUSIC | siempre | guarda cambios |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### CHATS — Chat: conversaciones
**Objetivo:** Bandeja mensajes locales y NPC; futuro online separado.
**Jerarquía Unity propuesta:** `Apps/Chat/Inbox > Tabs/Threads/Search/Unread`.
**Conexiones:** PhoneChatStore; NarrativeMessages.
**Invariantes y fallos:** No inventar amigos conectados ni fingir chats enviados.
**Hito:** `M7`. **Criterio de cierre:** lista muestra solo datos reales locales.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-CHATS-01` | Conversaciones | filtrar todo | siempre | solo locales/NPC |
| 2 · `BTN-CHATS-02` | NPC | filtrar personajes | si hay mensajes | no inventar jugadores |
| 3 · `BTN-CHATS-03` | Amigos | abrir FRIENDS | siempre | distinguir cuentas |
| 4 · `BTN-CHATS-04` | Buscar | filtrar hilos | texto válido | vacío claro |
| 5 · `BTN-CHATS-05` | Hilo | abrir THREAD | ID existe | carga mensajes |
| 6 · `BTN-CHATS-06` | Nuevo mensaje | crear hilo local | modo permitido | no simular online |
| 7 · `BTN-CHATS-07` | Notificaciones | abrir NOTIFICATIONS | siempre | badge no duplicado |
| 8 · `BTN-CHATS-08` | Perfil | abrir PROFILE | siempre | única identidad |
| 9 · `BTN-CHATS-09` | Volver | HOME | siempre | persistencia |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### THREAD — Chat: conversación
**Objetivo:** Burbujas, teclado móvil, adjuntos futuros y estado.
**Jerarquía Unity propuesta:** `Apps/Chat/Thread > Header/MessageScroll/Composer`.
**Conexiones:** PhoneChatStore; ChatMessage.
**Invariantes y fallos:** Estado Local / Enviado / No disponible honesto; sanitizar texto.
**Hito:** `M7`. **Criterio de cierre:** enviar texto local, regresar y restaurar historial.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-THREAD-01` | Volver | CHATS | siempre | conservar scroll |
| 2 · `BTN-THREAD-02` | Enviar | guardar texto local | no vacío y <=límite | mostrar local guardado, NO enviado online |
| 3 · `BTN-THREAD-03` | Emoji | abrir teclado emoji | si soportado | inserta unicode |
| 4 · `BTN-THREAD-04` | Borrar texto | limpiar composer | si hay texto | sin borrar historial |
| 5 · `BTN-THREAD-05` | Perfil contacto | abrir ficha | ID válido | NPC o real marcado |
| 6 · `BTN-THREAD-06` | Silenciar | toggle notificación | chat válido | persistir |
| 7 · `BTN-THREAD-07` | Bloquear | bloquear cuenta real | solo online | si no, deshabilitado |
| 8 · `BTN-THREAD-08` | Reportar | abrir reporte | online real | moderación necesaria |
| 9 · `BTN-THREAD-09` | Adjuntar | abrir adjuntos | futuro | disabled explícito |
| 10 · `BTN-THREAD-10` | Reintentar | reenvío real | solo backend futuro | no duplicación |
| 11 · `BTN-THREAD-11` | Más | abrir menú | siempre | acciones según estado |
| 12 · `BTN-THREAD-12` | Cerrar | volver CHATS | siempre | ninguna pérdida |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### FRIENDS — Chat: amigos
**Objetivo:** Personajes/amistades disponibles y solicitudes futuras.
**Jerarquía Unity propuesta:** `Apps/Chat/Friends > Search/FriendRows/Actions`.
**Conexiones:** Friend cast; social backend futuro.
**Invariantes y fallos:** No usar Friend NPC como usuario externo real.
**Hito:** `M7`. **Criterio de cierre:** distinguir NPC local de cuenta social.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-FRIENDS-01` | Buscar | filtrar amigos | local o backend | vacío claro |
| 2 · `BTN-FRIENDS-02` | NPC amigos | mostrar contactos ficticios | elenco activo | etiqueta NPC |
| 3 · `BTN-FRIENDS-03` | Solicitudes | abrir invitaciones | online real | si no deshabilitado |
| 4 · `BTN-FRIENDS-04` | Agregar amigo | invitar cuenta | online real | si no deshabilitado |
| 5 · `BTN-FRIENDS-05` | Ver perfil | abrir perfil | ID válido | cuidado privacidad |
| 6 · `BTN-FRIENDS-06` | Escribir | abrir THREAD | contacto permitido | si NPC narrativa |
| 7 · `BTN-FRIENDS-07` | Volver | CHATS | siempre | no inventar online |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### NPCCHAT — Chat: NPC y misiones
**Objetivo:** Mensajes narrativos y pistas sin cambiar progresión.
**Jerarquía Unity propuesta:** `Apps/Chat/NPCMessages > Characters/Thread/QuestLink`.
**Conexiones:** NPCSO; QuestManager; story assets.
**Invariantes y fallos:** Mensajes solo se activan por eventos válidos y no otorgan doble premio.
**Hito:** `M7`. **Criterio de cierre:** evento genera mensaje trazable y consultable.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-NPCCHAT-01` | Elegir NPC | abrir hilo | NPC definido | no suplantar humano |
| 2 · `BTN-NPCCHAT-02` | Ver misión | abrir QuestUI | misión existente | sin recompensas duplicadas |
| 3 · `BTN-NPCCHAT-03` | Marcar leído | actualizar local | mensajes nuevos | notificación resta |
| 4 · `BTN-NPCCHAT-04` | Responder | opción narrativa | decisión válida | efecto según quest |
| 5 · `BTN-NPCCHAT-05` | Volver | CHATS | siempre | guardar progreso |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### PROFILE — Mi perfil
**Objetivo:** Avatar seleccionado, nombre, nivel y progreso del chef.
**Jerarquía Unity propuesta:** `Apps/Profile/Home > Avatar/Stats/Badges/Settings`.
**Conexiones:** SaveData, ProgressionManager, CharacterSO.
**Invariantes y fallos:** No modificar identidad del prólogo sin reglas de compatibilidad.
**Hito:** `M8`. **Criterio de cierre:** datos del jugador coinciden con juego.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-PROFILE-01` | Editar | abrir PROFILEEDIT | siempre | no altera selectedPlayerCharacterID |
| 2 · `BTN-PROFILE-02` | Insignias | mostrar maestría | si existe | datos de RecipeMasteryManager |
| 3 · `BTN-PROFILE-03` | Estadísticas | mostrar nivel/clientes | SaveData listo | 0 real si falta |
| 4 · `BTN-PROFILE-04` | Amigos | abrir FRIENDS | siempre | etiquetas claras |
| 5 · `BTN-PROFILE-05` | Privacidad | abrir SOCIALSET | siempre | online futuro |
| 6 · `BTN-PROFILE-06` | Notificaciones | abrir NOTIFICATIONS | siempre | contador |
| 7 · `BTN-PROFILE-07` | Compartir | opción futura | backend/expor autorizado | disabled |
| 8 · `BTN-PROFILE-08` | Volver | HOME | siempre | perfil correcto |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### PROFILEEDIT — Mi perfil: editar
**Objetivo:** Preferencias visuales / biografía futura.
**Jerarquía Unity propuesta:** `Apps/Profile/Edit > Form/Save/Cancel`.
**Conexiones:** ProfileSettings; SaveData para datos locales.
**Invariantes y fallos:** No permitir cambio de ID canónico sin migración.
**Hito:** `M8`. **Criterio de cierre:** guardar/cancelar no cambia identidad erróneamente.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-PROFILEEDIT-01` | Cambiar descripción | editar biografía local | permitido | límite chars |
| 2 · `BTN-PROFILEEDIT-02` | Cambiar avatar | usar Friend existente | política identidad | no editar rostro asset |
| 3 · `BTN-PROFILEEDIT-03` | Guardar | persistir preferencias locales | válidos | no sobreescribe prologo |
| 4 · `BTN-PROFILEEDIT-04` | Cancelar | volver PROFILE | siempre | revierte cambios |
| 5 · `BTN-PROFILEEDIT-05` | Volver | PROFILE | siempre | confirmar descartar si cambios |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### SOCIALSET — Social: privacidad
**Objetivo:** Notificaciones, bloqueo, reporte y ajustes futuros.
**Jerarquía Unity propuesta:** `Apps/Profile/SocialSettings > Options/Privacy/Help`.
**Conexiones:** backend futuro (N/D local).
**Invariantes y fallos:** Funciones no implementadas aparecen no disponibles.
**Hito:** `M8`. **Criterio de cierre:** no hay botones sin efecto o aparentando servicio real.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-SOCIALSET-01` | Permitir solicitudes | toggle futuro | cuentas reales | solo si backend |
| 2 · `BTN-SOCIALSET-02` | Mensajes privados | toggle futuro | cuentas reales | no falsa seguridad |
| 3 · `BTN-SOCIALSET-03` | Ocultar estado | toggle futuro | cuentas reales | sin falso online |
| 4 · `BTN-SOCIALSET-04` | Bloqueados | abrir lista | backend real | si no deshabilitado |
| 5 · `BTN-SOCIALSET-05` | Reportes | abrir centro | backend real | si no deshabilitado |
| 6 · `BTN-SOCIALSET-06` | Borrar caché | limpiar mensajes descargados | si hay backend | no borrar misiones |
| 7 · `BTN-SOCIALSET-07` | Ayuda | mostrar advertencias | siempre | privacidad clara |
| 8 · `BTN-SOCIALSET-08` | Volver | PROFILE | siempre | persistir opciones locales |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### NOTIFICATIONS — Notificaciones
**Objetivo:** Alertas de paquetes, NPC, actividad interna.
**Jerarquía Unity propuesta:** `Apps/Notifications > Filters/NotificationRows`.
**Conexiones:** PhoneNotificationService; PhoneOrderService.
**Invariantes y fallos:** No generar notificaciones duplicadas en cada Update.
**Hito:** `M8`. **Criterio de cierre:** contador y leído/no leído coherentes.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-NOTIFICATIONS-01` | Todos | ver todas | siempre | sin duplicados |
| 2 · `BTN-NOTIFICATIONS-02` | Paquetes | filtrar entregas | siempre | orden UTC |
| 3 · `BTN-NOTIFICATIONS-03` | NPC | filtrar misiones | siempre | solo eventos |
| 4 · `BTN-NOTIFICATIONS-04` | Marcar leído | set visto | ID válido | no borra |
| 5 · `BTN-NOTIFICATIONS-05` | Abrir notificación | navegar destino | destino válido | fallback seguro |
| 6 · `BTN-NOTIFICATIONS-06` | Borrar aviso | ocultar local | si permitido | no borrar pedido |
| 7 · `BTN-NOTIFICATIONS-07` | Volver | HOME | siempre | contador coherente |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---

### DIALOG — Modales generales
**Objetivo:** Confirmar/cancelar/error/deshacer/nivel bloqueado.
**Jerarquía Unity propuesta:** `Overlay > DialogHost > DialogPrefab`.
**Conexiones:** UIActionRouter; error codes.
**Invariantes y fallos:** No cerrar pantalla inesperadamente; foco y back consistentes.
**Hito:** `M2`. **Criterio de cierre:** ninguna transacción crítica sin confirmación.

**Controles ordenados (foco/lectura):**

| Orden / ID | Botón o elemento | Acción exacta | Condición | Estado negativo |
|---|---|---|---|---|
| 1 · `BTN-DIALOG-01` | Confirmar | ejecutar acción pendiente | validaciones pasan | desactivar click doble |
| 2 · `BTN-DIALOG-02` | Cancelar | volver pantalla anterior | siempre | sin cambio de dinero |
| 3 · `BTN-DIALOG-03` | X | cerrar modal no destructivo | siempre | respetar proceso |
| 4 · `BTN-DIALOG-04` | Reintentar | ejecutar tras error corregible | no concurrente | no repetir cobros |
| 5 · `BTN-DIALOG-05` | Ver detalles | expandir error | siempre | mensaje humanizado |

**Rendición visual obligatoria:** captura Game View a 1920×1080 y 2340×1080, estado normal y estado vacío/error; registrar diferencias respecto de PNG aprobada.

---
