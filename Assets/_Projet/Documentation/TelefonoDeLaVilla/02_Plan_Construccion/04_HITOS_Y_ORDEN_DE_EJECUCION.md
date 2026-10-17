# Hitos y secuencia de construcción del teléfono

**Regla principal:** no pasar de hito por cantidad de scripts creados; pasar cuando su prueba de aceptación está ejecutada y documentada.

## M0 — Auditoría y contrato seguro
**Propósito:** Diagnóstico sin modificaciones; ramas, assets, validadores, versionado. **11 tareas**.

**Orden de ejecución:**

- [x] `M0-001` · **Revisar ramas** — Comprobar heads main y feature y elegir base con propietario. **Evidencia:** hash y diff de ramas en bitácora. Responsable: Director/Arquitecto.
- [x] `M0-002` · **Auditar código v0.1** — Leer prototipo y listar funciones reales vs maquetas. **Evidencia:** matriz de cobertura no inflada. Responsable: Director/Arquitecto.
- [x] `M0-003` · **Consolidar reglas AGENTS** — Contrastar límites de arte, LFS y prohibición de push. **Evidencia:** contrato de alcance. Responsable: Director/Arquitecto.
- [x] `M0-004` · **Mapear escenas** — Inspeccionar Restaurant, HUD y EventSystem. **Evidencia:** captura jerarquía real. Responsable: Director/Arquitecto.
- [x] `M0-005` · **Identificar dependencias** — Revisar Economy, Inventory, Vendor, Save y Build. **Evidencia:** diagrama de referencia. Responsable: Director/Arquitecto.
- [x] `M0-006` · **Backups + baseline** — Guardar respaldo externo del proyecto/JSON. **Evidencia:** archivo y checksum. Responsable: Director/Arquitecto.
- [x] `M0-007` · **Resolver versión save** — Diseñar migración exacta desde v4 y v5. **Evidencia:** prueba ida y vuelta sin perder campos. Responsable: Director/Arquitecto.
- [x] `M0-008` · **Catalogar activos** — Clasificar IngredientSO/FurnitureSO en categorías viables. **Evidencia:** reporte de IDs y iconos reales. Responsable: Director/Arquitecto.
- [x] `M0-009` · **Contrato QA** — Aprobar métricas visuales, categorías, precios y tiempos provisionales. **Evidencia:** lista de decisiones abiertas. Responsable: Director/Arquitecto.
- [x] `M0-010` · **Revisar legal música** — Validar accesos externos, marca, música propia. **Evidencia:** no reproducción ilícita. Responsable: Director/Arquitecto.
- [x] `M0-011` · **Describir no-objetivos** — Sin mundo abierto/multiplayer real en este hito. **Evidencia:** alcance firmado. Responsable: Director/Arquitecto.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---

## M1 — Contenedor y pestaña HUD
**Propósito:** Safe area, gesto abrir/cerrar, input aislado. **6 tareas**.

**Orden de ejecución:**

- [x] `M1-001` · **Crear jerarquía HUD** — Construir Prefab o panel Canvas > SafeArea > PhoneDock > BtnPhone; PanelPhone desliza desde lateral con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M1-002` · **Desarrollar comportamiento HUD** — Entrada en esquina inferior derecha; el restaurante continúa visible. Integración: PhoneNavigation; bandeja pedidos. Casos: Bloquear input de mundo bajo panel; dejar safe area, sin duplicar EventSystem. **Evidencia:** Caso E2E: abrir/cerrar táctil y mouse sin tocar cocinas detrás. Responsable: Programador Unity.
- [x] `M1-003` · **Validar vista HUD** — Comprobar cada botón BTN-HUD, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M1-004` · **Desplegado/plegado animado** — Tween unscaled time con cancelar. **Evidencia:** sin panel fantasma ni input de mundo. Responsable: Programador Unity.
- [x] `M1-005` · **Orden Canvas/Touch** — GraphicRaycaster bloquea click-through solo en región visible. **Evidencia:** no se activan muebles tras panel. Responsable: Programador Unity.
- [x] `M1-006` · **Soporte Landscape** — Probar 16:9 19.5:9 20:9 notch y safe-area. **Evidencia:** CTA visible. Responsable: Programador Unity.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---

## M2 — Navegación y sistema de submenús
**Propósito:** Router declarativo con backstack, estilos, estados. **10 tareas**.

**Orden de ejecución:**

- [x] `M2-001` · **Crear jerarquía HOME** — Construir Prefab o panel PhoneRoot > AppHome > Header/Clock/AppGrid/BadgeDock con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M2-002` · **Desarrollar comportamiento HOME** — Cinco aplicaciones y notificaciones. Integración: PhoneNavigation; PhoneNotificationService. Casos: No cambiar escenas; volver conserva estado del carrito. **Evidencia:** Caso E2E: abrir cada app y regresar sin reiniciar procesos. Responsable: Programador Unity.
- [x] `M2-003` · **Validar vista HOME** — Comprobar cada botón BTN-HOME, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M2-004` · **Crear jerarquía DIALOG** — Construir Prefab o panel Overlay > DialogHost > DialogPrefab con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M2-005` · **Desarrollar comportamiento DIALOG** — Confirmar/cancelar/error/deshacer/nivel bloqueado. Integración: UIActionRouter; error codes. Casos: No cerrar pantalla inesperadamente; foco y back consistentes. **Evidencia:** Caso E2E: ninguna transacción crítica sin confirmación. Responsable: Programador Unity.
- [x] `M2-006` · **Validar vista DIALOG** — Comprobar cada botón BTN-DIALOG, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M2-007` · **Definir AppDefinitionSO** — Registrar appId, icono, disponibilidad, vista inicial. **Evidencia:** nuevo app sin editar switch monolítico. Responsable: Programador Unity.
- [x] `M2-008` · **Definir PhoneMenuDefinitionSO** — Registrar submenuId, parentId, orden, estado, permiso. **Evidencia:** mismo generador para todas apps. Responsable: Programador Unity.
- [x] `M2-009` · **Router con pila** — Push/Pop/Reset, back Android y Escape PC. **Evidencia:** navegación sin estados huérfanos. Responsable: Programador Unity.
- [x] `M2-010` · **Componentes UI comunes** — PhoneHeader, TabBar, ProductCard, EmptyState, Confirmation. **Evidencia:** prefabs compartidos sin duplication. Responsable: Programador Unity.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---

## M3 — Tienda: catálogo y fichas
**Propósito:** Categorias reales, producto, filtros, precios. **11 tareas**.

**Orden de ejecución:**

- [x] `M3-001` · **Crear jerarquía SHOP** — Construir Prefab o panel Apps/Shop/Catalog > Search/Filters/Categories/ProductGrid/CartBar con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M3-002` · **Desarrollar comportamiento SHOP** — Catálogo real por categorías con filtros y stock informado. Integración: PhoneCatalogService; IngredientSO; VendorSO si se aprueba. Casos: No mostrar stock ilimitado falso; no vender item inexistente; distinguir mueble de ingrediente. **Evidencia:** Caso E2E: categorías correctas y lista data-driven sin duplicados. Responsable: Programador Unity.
- [x] `M3-003` · **Validar vista SHOP** — Comprobar cada botón BTN-SHOP, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M3-004` · **Crear jerarquía PRODUCT** — Construir Prefab o panel Apps/Shop/ProductDetail > Hero/Price/Stock/Quantity/Buttons con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M3-005` · **Desarrollar comportamiento PRODUCT** — Detalle, cantidad, desbloqueo y agregado al carrito. Integración: PhoneCartService; CatalogEntry; InventoryManager. Casos: No permitir quantity 0, negativa, >máximo ni overflow; bloquear level. **Evidencia:** Caso E2E: costo y cantidad coinciden con carrito y checkout. Responsable: Programador Unity.
- [x] `M3-006` · **Validar vista PRODUCT** — Comprobar cada botón BTN-PRODUCT, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M3-007` · **Adaptador de catálogo de Ingredientes** — Recursos reales por IDs estables. **Evidencia:** no IDs ficticios. Responsable: Programador Unity.
- [x] `M3-008` · **Clasificador de categorías** — Mapping de enum+tags explícitos y verificables. **Evidencia:** categorías sin mezclar. Responsable: Programador Unity.
- [x] `M3-009` · **Visibilidad por desbloqueo** — Gating por nivel del jugador. **Evidencia:** bloqueo y motivo. Responsable: Programador Unity.
- [x] `M3-010` · **Stock digital separado** — Decidir stock tienda vs VendorController y registrar decisión. **Evidencia:** no contradicción con NPC. Responsable: Programador Unity.
- [x] `M3-011` · **Catálogo de muebles futuro** — FurnitureSO vía BuildManager y pendingFurnitureToPlace. **Evidencia:** sin agregar muebles a InventoryManager. Responsable: Programador Unity.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---

## M4 — Carrito y transacciones
**Propósito:** Checkout, rollback, recibos, validación de costos. **14 tareas**.

**Orden de ejecución:**

- [x] `M4-001` · **Crear jerarquía CART** — Construir Prefab o panel Apps/Shop/Cart > ItemRows/Summary/PrimaryCTA con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M4-002` · **Desarrollar comportamiento CART** — Edición de artículos antes de compra. Integración: PhoneCartService. Casos: Eliminar última unidad no deja item negativo, confirma vaciado. **Evidencia:** Caso E2E: resumen suma todos ítems y conserva selección. Responsable: Programador Unity.
- [x] `M4-003` · **Validar vista CART** — Comprobar cada botón BTN-CART, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M4-004` · **Crear jerarquía CHECKOUT** — Construir Prefab o panel Apps/Shop/Checkout > DeliveryTabs/Destination/OrderSummary/Confirm con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M4-005` · **Desarrollar comportamiento CHECKOUT** — Destino, modalidad de entrega, gastos, total y confirmación. Integración: PhoneOrderService; EconomyManager; SaveManager. Casos: Deshabilitar doble envío; rollback si fallo, no cobrar sin entregar o registrar. **Evidencia:** Caso E2E: un solo pedido por confirmación y saldo correcto. Responsable: Programador Unity.
- [x] `M4-006` · **Validar vista CHECKOUT** — Comprobar cada botón BTN-CHECKOUT, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M4-007` · **Crear jerarquía SHOPRESULT** — Construir Prefab o panel Apps/Shop/OrderResult > Receipt/Status/Buttons con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M4-008` · **Desarrollar comportamiento SHOPRESULT** — Boleta del pedido, seguimiento y acceso a paquetes. Integración: PhoneOrderRecord. Casos: Si error mostrar explicación sin celebrar compra. **Evidencia:** Caso E2E: pedido con ID y cantidad verificables. Responsable: Programador Unity.
- [x] `M4-009` · **Validar vista SHOPRESULT** — Comprobar cada botón BTN-SHOPRESULT, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M4-010` · **CartStore persistencia temporal** — Cambios de pantalla conservan carrito. **Evidencia:** no desaparece al cerrar teléfono. Responsable: Programador Unity.
- [x] `M4-011` · **Cálculo comprobable** — Subtotal, envío, recargo, max int, moneda CLP. **Evidencia:** pruebas parametrizadas. Responsable: Programador Unity.
- [x] `M4-012` · **Checkout idempotente** — Tap doble con token/lock. **Evidencia:** un cargo por confirmación. Responsable: Programador Unity.
- [x] `M4-013` · **Atomicidad frente a crash** — Diseñar estado preparado/confirmado y recovery. **Evidencia:** no pérdida/duplicado tras reiniciar. Responsable: Programador Unity.
- [x] `M4-014` · **Respaldo temporal** — Rechazo por inventario/capacidad cancela sin cobrar. **Evidencia:** no saldo negativo. Responsable: Programador Unity.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---

## M5 — Paquetes y entrega
**Propósito:** Estados, cronómetro UTC, buzón, inventario idempotente. **14 tareas**.

**Orden de ejecución:**

- [x] `M5-001` · **Crear jerarquía PARCELS** — Construir Prefab o panel Apps/Parcels/Inbox > Tabs/OrderRows/Filter con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M5-002` · **Desarrollar comportamiento PARCELS** — Estados En camino, Listos, Historial. Integración: PhoneOrderService; UTC. Casos: No reclamar En camino ni reclamado, refrescar al abrir y al volver. **Evidencia:** Caso E2E: filtros separan estados sin perder historial. Responsable: Programador Unity.
- [x] `M5-003` · **Validar vista PARCELS** — Comprobar cada botón BTN-PARCELS, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M5-004` · **Crear jerarquía PARCELDETAIL** — Construir Prefab o panel Apps/Parcels/Detail > Tracking/Items/Events/Actions con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M5-005` · **Desarrollar comportamiento PARCELDETAIL** — Pedido, contenido, ETA, destino y estado detallado. Integración: PhoneOrderRecord. Casos: UTC offline y cambios de reloj; no exponer tiempo negativo. **Evidencia:** Caso E2E: ETA y estado robustos tras guardar y recargar. Responsable: Programador Unity.
- [x] `M5-006` · **Validar vista PARCELDETAIL** — Comprobar cada botón BTN-PARCELDETAIL, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M5-007` · **Crear jerarquía PICKUP** — Construir Prefab o panel Apps/Parcels/Pickup > Summary/BtnClaim/Receipt con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M5-008` · **Desarrollar comportamiento PICKUP** — Reclamar al teléfono o buzón físico opcional. Integración: PhoneOrderService; InventoryManager; BuildManager si es mueble. Casos: Entrega idempotente ante clic doble, crash, reload; valida inventario. **Evidencia:** Caso E2E: solo una entrega por orderID y mensajes claros. Responsable: Programador Unity.
- [x] `M5-009` · **Validar vista PICKUP** — Comprobar cada botón BTN-PICKUP, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M5-010` · **Máquina de estados pedidos** — Created->EnCamino->Ready->Claiming->Delivered. **Evidencia:** sin transiciones imposibles. Responsable: Programador Unity.
- [x] `M5-011` · **Persistencia UTC** — availableAtUtc contra reloj UTC + offline. **Evidencia:** tras reinicio no resetea. Responsable: Programador Unity.
- [x] `M5-012` · **Buzón interactuable opcional** — IInteractable sin bloquear puertas o rutas. **Evidencia:** rutas válidas. Responsable: Programador Unity.
- [x] `M5-013` · **Cajas en mundo futuro** — Referencia aprobada y assets con sombra contact. **Evidencia:** sin sobrescribir sprites. Responsable: Programador Unity.
- [x] `M5-014` · **Notificación de llegada** — Emitir solo una alerta por cambio de estado. **Evidencia:** badge correcto. Responsable: Programador Unity.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---

## M6 — Música legal e interfaz
**Propósito:** Local playable, links Spotify/YT, radio autorizada, ajustes. **24 tareas**.

**Orden de ejecución:**

- [x] `M6-001` · **Crear jerarquía MUSIC** — Construir Prefab o panel Apps/Music/Home > ProviderTabs/ConnectionCards/MiniPlayer con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M6-002` · **Desarrollar comportamiento MUSIC** — Selector local, Spotify, YouTube Music y radio. Integración: PhoneMusicFacade; AudioManager. Casos: No afirmar vinculado si solo se abre enlace. **Evidencia:** Caso E2E: cada proveedor muestra capacidades reales. Responsable: Programador Unity.
- [x] `M6-003` · **Validar vista MUSIC** — Comprobar cada botón BTN-MUSIC, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M6-004` · **Crear jerarquía MUSICLOCAL** — Construir Prefab o panel Apps/Music/Local > Playlist/TrackRows/Player con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M6-005` · **Desarrollar comportamiento MUSICLOCAL** — Playlist de pistas autorizadas del juego. Integración: AudioManager; MusicLibrarySO. Casos: No cargar música ajena ni reproducir sin licencia. **Evidencia:** Caso E2E: play/pause/prev/next y volumen de audio propio. Responsable: Programador Unity.
- [x] `M6-006` · **Validar vista MUSICLOCAL** — Comprobar cada botón BTN-MUSICLOCAL, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M6-007` · **Crear jerarquía SPOTIFY** — Construir Prefab o panel Apps/Music/Spotify > State/Connect/ExternalLink/Info con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M6-008` · **Desarrollar comportamiento SPOTIFY** — Estado de vinculación; acceso oficial externo, integración futura. Integración: SDK/OAuth solo tras estudio permisos. Casos: UI no simula control ni acceso si no existe API autorizada. **Evidencia:** Caso E2E: botón enlace funciona y estado indica No vinculado por defecto. Responsable: Programador Unity.
- [x] `M6-009` · **Validar vista SPOTIFY** — Comprobar cada botón BTN-SPOTIFY, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M6-010` · **Crear jerarquía YTMUSIC** — Construir Prefab o panel Apps/Music/YouTubeMusic > State/ExternalLink/Info con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M6-011` · **Desarrollar comportamiento YTMUSIC** — Acceso a servicio oficial y estado honesto. Integración: Application.OpenURL; servicio oficial. Casos: Prohibido extraer audio/video o esconder player para audio-only. **Evidencia:** Caso E2E: enlace abre web/app y juego mantiene control propio. Responsable: Programador Unity.
- [x] `M6-012` · **Validar vista YTMUSIC** — Comprobar cada botón BTN-YTMUSIC, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M6-013` · **Crear jerarquía RADIO** — Construir Prefab o panel Apps/Music/Radio > StationList/NowPlaying/Info con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M6-014` · **Desarrollar comportamiento RADIO** — Emisoras o pistas locales debidamente autorizadas. Integración: AudioManager o streaming autorizado futuro. Casos: No incluir streaming sin derechos ni URLs ficticias. **Evidencia:** Caso E2E: solo emisoras/pistas legalmente disponibles. Responsable: Programador Unity.
- [x] `M6-015` · **Validar vista RADIO** — Comprobar cada botón BTN-RADIO, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M6-016` · **Crear jerarquía MUSICSET** — Construir Prefab o panel Apps/Music/Settings > AudioSliders/Toggles/Help con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M6-017` · **Desarrollar comportamiento MUSICSET** — Volumen, prioridad SFX, reproducción al volver, privacidad. Integración: AudioManager; SaveData musicVolume. Casos: Persistir preferencias; evitar audio doble móvil. **Evidencia:** Caso E2E: ajustes permanecen tras reinicio. Responsable: Programador Unity.
- [x] `M6-018` · **Validar vista MUSICSET** — Comprobar cada botón BTN-MUSICSET, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M6-019` · **Separar audio propio/externo** — Facade: local, external link, external remote (futuro). **Evidencia:** capabilities explícitas. Responsable: Programador Unity.
- [x] `M6-020` · **Playlists locales** — Pistas AudioClip originales/licenciadas. **Evidencia:** sin descargar canciones. Responsable: Programador Unity.
- [x] `M6-021` · **Spotify enlace oficial** — Link HTTPS sin afirmar cuenta vinculada. **Evidencia:** abre dispositivo seguro. Responsable: Programador Unity.
- [x] `M6-022` · **YouTube Music enlace oficial** — Link a servicio sin audio-only embebido. **Evidencia:** no falsos controles. Responsable: Programador Unity.
- [x] `M6-023` · **Evaluar SDK solo posterior** — Documentar API OAuth/permissions/costes. **Evidencia:** bloqueado hasta decisión. Responsable: Programador Unity.
- [x] `M6-024` · **Mobile audio focus** — Pausa/reanudación al salir de Unity. **Evidencia:** sin doble música ni crasheos. Responsable: Programador Unity.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---

## M7 — Chat local y narrativa
**Propósito:** Chats locales reales, NPC, esquema backend futuro. **17 tareas**.

**Orden de ejecución:**

- [x] `M7-001` · **Crear jerarquía CHATS** — Construir Prefab o panel Apps/Chat/Inbox > Tabs/Threads/Search/Unread con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M7-002` · **Desarrollar comportamiento CHATS** — Bandeja mensajes locales y NPC; futuro online separado. Integración: PhoneChatStore; NarrativeMessages. Casos: No inventar amigos conectados ni fingir chats enviados. **Evidencia:** Caso E2E: lista muestra solo datos reales locales. Responsable: Programador Unity.
- [x] `M7-003` · **Validar vista CHATS** — Comprobar cada botón BTN-CHATS, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M7-004` · **Crear jerarquía THREAD** — Construir Prefab o panel Apps/Chat/Thread > Header/MessageScroll/Composer con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M7-005` · **Desarrollar comportamiento THREAD** — Burbujas, teclado móvil, adjuntos futuros y estado. Integración: PhoneChatStore; ChatMessage. Casos: Estado Local / Enviado / No disponible honesto; sanitizar texto. **Evidencia:** Caso E2E: enviar texto local, regresar y restaurar historial. Responsable: Programador Unity.
- [x] `M7-006` · **Validar vista THREAD** — Comprobar cada botón BTN-THREAD, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M7-007` · **Crear jerarquía FRIENDS** — Construir Prefab o panel Apps/Chat/Friends > Search/FriendRows/Actions con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M7-008` · **Desarrollar comportamiento FRIENDS** — Personajes/amistades disponibles y solicitudes futuras. Integración: Friend cast; social backend futuro. Casos: No usar Friend NPC como usuario externo real. **Evidencia:** Caso E2E: distinguir NPC local de cuenta social. Responsable: Programador Unity.
- [x] `M7-009` · **Validar vista FRIENDS** — Comprobar cada botón BTN-FRIENDS, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M7-010` · **Crear jerarquía NPCCHAT** — Construir Prefab o panel Apps/Chat/NPCMessages > Characters/Thread/QuestLink con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M7-011` · **Desarrollar comportamiento NPCCHAT** — Mensajes narrativos y pistas sin cambiar progresión. Integración: NPCSO; QuestManager; story assets. Casos: Mensajes solo se activan por eventos válidos y no otorgan doble premio. **Evidencia:** Caso E2E: evento genera mensaje trazable y consultable. Responsable: Programador Unity.
- [x] `M7-012` · **Validar vista NPCCHAT** — Comprobar cada botón BTN-NPCCHAT, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M7-013` · **Canales locales vs online** — Thread.source NPC/Local/Online con UI diferenciada. **Evidencia:** no simula usuario real. Responsable: Programador Unity.
- [x] `M7-014` · **Persistencia limitada chat** — Guardado incremental, largo max, rate limit local. **Evidencia:** no pérdida ni crecimiento infinito. Responsable: Programador Unity.
- [x] `M7-015` · **Dialogos NPC data-driven** — Mensajes vinculados a Quest/Event IDs. **Evidencia:** sin duplicar recompensa. Responsable: Programador Unity.
- [x] `M7-016` · **Teclado móvil** — Ajustar viewport al teclado táctil. **Evidencia:** composer visible. Responsable: Programador Unity.
- [x] `M7-017` · **Backend social futuro** — Modelo usuario estable, bloqueo/reporte, consentimiento. **Evidencia:** solo especificación sin anunciar disponible. Responsable: Programador Unity.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---

## M8 — Perfil y notificaciones
**Propósito:** Perfil guardado, eventos, permisos futuros. **16 tareas**.

**Orden de ejecución:**

- [x] `M8-001` · **Crear jerarquía PROFILE** — Construir Prefab o panel Apps/Profile/Home > Avatar/Stats/Badges/Settings con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M8-002` · **Desarrollar comportamiento PROFILE** — Avatar seleccionado, nombre, nivel y progreso del chef. Integración: SaveData, ProgressionManager, CharacterSO. Casos: No modificar identidad del prólogo sin reglas de compatibilidad. **Evidencia:** Caso E2E: datos del jugador coinciden con juego. Responsable: Programador Unity.
- [x] `M8-003` · **Validar vista PROFILE** — Comprobar cada botón BTN-PROFILE, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M8-004` · **Crear jerarquía PROFILEEDIT** — Construir Prefab o panel Apps/Profile/Edit > Form/Save/Cancel con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M8-005` · **Desarrollar comportamiento PROFILEEDIT** — Preferencias visuales / biografía futura. Integración: ProfileSettings; SaveData para datos locales. Casos: No permitir cambio de ID canónico sin migración. **Evidencia:** Caso E2E: guardar/cancelar no cambia identidad erróneamente. Responsable: Programador Unity.
- [x] `M8-006` · **Validar vista PROFILEEDIT** — Comprobar cada botón BTN-PROFILEEDIT, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M8-007` · **Crear jerarquía SOCIALSET** — Construir Prefab o panel Apps/Profile/SocialSettings > Options/Privacy/Help con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M8-008` · **Desarrollar comportamiento SOCIALSET** — Notificaciones, bloqueo, reporte y ajustes futuros. Integración: backend futuro (N/D local). Casos: Funciones no implementadas aparecen no disponibles. **Evidencia:** Caso E2E: no hay botones sin efecto o aparentando servicio real. Responsable: Programador Unity.
- [x] `M8-009` · **Validar vista SOCIALSET** — Comprobar cada botón BTN-SOCIALSET, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M8-010` · **Crear jerarquía NOTIFICATIONS** — Construir Prefab o panel Apps/Notifications > Filters/NotificationRows con referencias serializadas y nombres estables. **Evidencia:** Prefab compilable, estados visuales documentados. Responsable: Diseñador UI / Unity.
- [x] `M8-011` · **Desarrollar comportamiento NOTIFICATIONS** — Alertas de paquetes, NPC, actividad interna. Integración: PhoneNotificationService; PhoneOrderService. Casos: No generar notificaciones duplicadas en cada Update. **Evidencia:** Caso E2E: contador y leído/no leído coherentes. Responsable: Programador Unity.
- [x] `M8-012` · **Validar vista NOTIFICATIONS** — Comprobar cada botón BTN-NOTIFICATIONS, safe area y estados vacíos/errores. **Evidencia:** captura Game View + informe QA y lista botones. Responsable: QA / Diseñador.
- [x] `M8-013` · **Progreso perfil** — Nombre y avatar SaveData real. **Evidencia:** muestra personaje correcto. Responsable: Programador Unity.
- [x] `M8-014` · **Notification event bus** — OrderReady, NPCMessage, System real. **Evidencia:** contador determinista. Responsable: Programador Unity.
- [x] `M8-015` · **Preferencias persistentes** — Volumen y toggles locales guardados. **Evidencia:** sin afectar identidad prologo. Responsable: Programador Unity.
- [x] `M8-016` · **Privacidad futura** — Deshabilitar controles que requieren servidor. **Evidencia:** no fake online. Responsable: Programador Unity.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---

## M9 — Arte, QA y liberación
**Propósito:** Evidencia, Android, regresiones, bitácoras, aprobación. **9 tareas**.

**Orden de ejecución:**

- [x] `M9-001` · **QA de contrato de datos** — Doble click, overflow, crash, rollback y migración. **Evidencia:** PASS tras última mutación. Responsable: Programador Unity.
- [x] `M9-002` · **QA visual propietario** — Capturas reales comparadas con mockups. **Evidencia:** aprobación expresa. Responsable: Programador Unity.
- [x] `M9-003` · **Tests EditMode** — Probar pure pricing/status/filter/router. **Evidencia:** informe N/N. Responsable: Programador Unity.
- [x] `M9-004` · **Tests PlayMode E2E** — Abrir, comprar, reclamar, música, chat. **Evidencia:** log con evidencia. Responsable: Programador Unity.
- [x] `M9-005` · **Android físico** — Instalar en dispositivo, prueba landscape safe area/input. **Evidencia:** video o capturas. Responsable: Programador Unity.
- [x] `M9-006` · **Regresión del restaurante** — Cocina, clientes, mesas y save intactos. **Evidencia:** suite sin fallos nuevos. Responsable: Programador Unity.
- [x] `M9-007` · **Documentar bitácora** — Actualizar AI_SESSION_LOG ROADMAP KNOWN_ISSUES. **Evidencia:** IDs y commits bien clasificados. Responsable: Programador Unity.
- [x] `M9-008` · **Comparar rama limpia** — git diff auditar y revisar arte. **Evidencia:** sin cambios masivos de sprites. Responsable: Programador Unity.
- [x] `M9-009` · **Solicitar autorización Git** — Revisión visual antes de commit/push. **Evidencia:** no enviar sin sí del dueño. Responsable: Programador Unity.

**Puerta de aceptación del hito:** todas las tareas con pruebas posteriores al último cambio, 0 regresiones nuevas, captura real de UI y actualización del registro de decisiones/incidencias; si no hay Android físico, marcar `ANDROID PENDING` y no afirmar terminado.

---
