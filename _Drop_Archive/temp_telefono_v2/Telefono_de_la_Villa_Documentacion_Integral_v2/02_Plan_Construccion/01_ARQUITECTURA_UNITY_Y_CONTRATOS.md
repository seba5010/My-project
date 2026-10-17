# Arquitectura Unity — prefabs, navegación, estados y persistencia

## 1. Prefabs/árbol canónico (propuesta sin alterar sistemas existentes)

```text
Canvas_GameHUD (existente, no destruir)
└── PhoneDock [nuevo prefab hijo del HUD o Canvas overlay aislado]
    ├── BtnPhone_Tab [anclado inferior derecho; permanece visible]
    │   ├── IconPhone
    │   ├── Label_Telefono
    │   └── Badge_Unread
    ├── PhoneRoot [deslizante con RectTransform/CanvasGroup]
    │   ├── OverlayRaycastBlocker [solo rectángulo del panel]
    │   ├── PhoneFrame [9-slice y corner decor]
    │   │   ├── StatusBar [hora ficticia? NO: mostrar hora de juego si corresponde]
    │   │   ├── Header [Btn_Back, Title, Btn_Close]
    │   │   ├── AppViewport [ScreenHost]
    │   │   │   ├── LauncherScreen (HOME)
    │   │   │   ├── StoreScreens (ShopCatalog, ShopProduct, ShopCart, Checkout, Receipt)
    │   │   │   ├── ParcelScreens (OrderInbox, OrderDetail, PickupReceipt)
    │   │   │   ├── MusicScreens (ProviderHome, MusicLocal, SpotifyExternal, YouTubeExternal, Radio, Settings)
    │   │   │   ├── ChatScreens (ChatInbox, Thread, Friends, NPCMessages)
    │   │   │   └── ProfileScreens (Profile, Editor, Privacy, Notifications)
    │   │   ├── BottomNav (Home, Back, OptionalNotifications)
    │   │   └── ToastHost
    │   └── ModalHost [confirm, error, unlock]
    └── EventSystem [REUTILIZAR EL DE ESCENA, NO CREAR SEGUNDO]
```

## 2. Assets data-driven

```text
Assets/_Projet/
├── Scripts/Phone/
│   ├── Core/PhoneAppDefinitionSO.cs; PhoneScreenDefinitionSO.cs
│   ├── Core/PhoneNavigationController.cs; PhoneMenuRegistry.cs
│   ├── Store/PhoneCatalogService.cs; PhoneCartService.cs; PhoneOrderService.cs
│   ├── Delivery/PhoneParcelService.cs; PhoneParcelPickup.cs
│   ├── Music/PhoneMusicFacade.cs; PhoneMusicProviderAdapter.cs
│   ├── Social/PhoneChatStore.cs; PhoneNPCMessageService.cs; PhoneSocialServiceContract.cs
│   └── Notifications/PhoneNotificationService.cs
├── Scripts/UI/Phone/
│   ├── PhoneShellUI.cs; PhoneScreenHost.cs; PhoneTabBar.cs
│   ├── ShopScreenUI.cs; CartUI.cs; CheckoutUI.cs; ParcelsUI.cs
│   ├── MusicUI.cs; ChatUI.cs; ProfileUI.cs
│   └── Components/ProductCardUI.cs; OrderRowUI.cs; ChatBubbleUI.cs
├── Prefabs/UI/Phone/...
├── Resources/Phone/Apps/ [PhoneAppDefinitionSO]
├── Resources/Phone/Menus/ [PhoneScreenDefinitionSO]
├── Resources/Phone/Catalog/ [catálogo digital opcional]
├── Art/UI/Phone/ [arte nuevo aprobado: botones, logos oficiales, cajas]
└── Documentation/ [documentos y resultados de QA]
```

**Los nombres anteriores son propuesta de estructura v2, no archivos que ya existan.** Emplear nombres estables y prefabs serializados; los generadores de UI procedural sirven como fallback temporal y no deben ser el resultado artístico final.

## 3. Generador reutilizable de submenús

Diseñar `PhoneScreenDefinitionSO` con:
- `screenId`, `parentId`, `titleKey`, `icon`, `sortOrder`, `screenPrefab`, `layoutMode`;
- `items[]`: `buttonId`, `label`, `icon`, `actionId`, `targetScreen`, `predicateId`, `disabledReasonKey`, `analyticsEventId`;
- `selectedTab`, `filterState`, `canNavigateBack`, `lockWorldInput`, `refreshPolicy`;
- `featureGate`: `LocalReady`, `ExternalLinkOnly`, `RequiresOAuth`, `RequiresBackend`.

El `PhoneMenuRegistry` resuelve el ID y muestra UI compartida; `PhoneNavigationController` mantiene backstack y navegación; el `UIActionRouter` despacha acciones tipadas y no ejecuta callbacks inventados desde strings arbitrarios. **Nunca serializar delegates ni confiar en IDs externos sin validación.**

## 4. Lógica general de navegación y botones

1. Touch/Mouse sobre `BtnPhone_Tab` => `PhoneNavigationController.Toggle()`.
2. Al abrir: cargar pantalla actual o HOME según contrato, registrar listeners una sola vez y aplicar safe area.
3. Tap app => Push destino, actualizar cabecera, resaltar pestaña, dibujar contenido y estado (`Loading`, `Ready`, `Empty`, `Error`, `Disabled`).
4. Botón Back => Pop en pila; si vacío => HOME; si HOME => cerrar teléfono.
5. Botón X => cierra sin cambiar progreso de cocina; no destruir Service persistent ni corromper referencias.
6. Esc/Android Back => primero modal, luego submenú, finalmente teléfono.
7. Cuando teléfono abierto, overlay recibe UI clicks. Input de mundo no procesa clicks sobre su región. No crear EventSystem duplicado.

## 5. Contrato técnico de transacción/entrega

- `CatalogEntry` referencia ID de `IngredientSO` o `FurnitureSO` y tipo. Precios CLP del juego calculados con `long` antes de validar `int`.
- `CartLine`: `sku`, `itemType`, `quantity`, `unitPriceSnapshot`, `maxAvailable`, `unlockRequirement`.
- `Order` contiene `orderID GUID`, `transactionToken`, `items[]`, `subtotal`, `shippingFee`, `total`, `deliveryMode`, `destination`, `createdAtUTC`, `readyAtUTC`, `status`, `deliveredAtUTC`.
- Transiciones de orden: `Created` → `Confirmed` → (`Delivered` directo O `InTransit` paquete) → `ReadyToClaim` → `ClaimInProgress` → `Delivered`.
- Antes de confirmar: validar nivel, saldo, stock, tipo, destino e inventario; bloquear UI. Aplicar cobro y guardar con transacción idempotente y estrategia de recuperación. Si falla cualquier paso, rollback o estado recuperable sin pérdida y sin duplicación.
- Para ingrediente: `InventoryManager.AddItem(itemID, qty)`; para mueble/electrodoméstico: reservar en `SaveData.pendingFurnitureToPlace` o `BuildManager` con API existente, jamás como ingrediente inventariable.
- Si hay perecederos, definir expresamente si su frescura empieza al comprar o al reclamar; NO inferirlo.
- Para entregas en mundo, `PhoneParcelPickup` solo llama al servicio; no guarda un segundo estado de pedido en GameObject.

## 6. Guardado y migraciones

- Base `main` save 4, base `feature/gravitas-full-integration` save 5, según revisión 17-10-2026. Elegir rama de instalación antes de tocar nada.
- Definir siguiente versión única y migración (p.ej. v6 **solo si se aprueba**) con pruebas de v4→nueva y v5→nueva, backup `.bak` y validación JSON.
- Inicializar listas cuando `null`; conservar colecciones existentes, inventario y progresión. No alterar `CURRENT_SAVE_VERSION` hacia atrás.
- `SaveManager.SaveGame()` debe conservar sus hooks de otros sistemas. Evitar write dentro de callbacks que causen reentrancia.
- Persistir settings de usuario: `musicVolume`, filtros si se desea, mensajes locales con límite, y órdenes con tokens para no claim duplicado.

## 7. Reglas de música y social

- Spotify y YouTube Music: enlaces a plataformas oficiales en v0.1, NO reproductores internos. Si un futuro SDK autorizado conecta una cuenta, mostrar estado conectado solo después de confirmación real del proveedor. Nunca pedir contraseñas dentro de la interfaz ni almacenar tokens sin almacenamiento seguro.
- YouTube embeds requieren video visible conforme a requisitos; no simular radio extrayendo audio. No utilizar marcas en formas no aprobadas.
- La app Música sí puede controlar **música propia/licenciada** mediante `AudioManager`. Controles externos no soportados deben estar deshabilitados con aviso.
- Chat v1: notas/mensajes locales y conversaciones ficticias de NPC etiquetadas. Chat real requiere backend seguro, moderación, bloqueo/reporte, consentimiento, límites de envío y revisión de privacidad de menores.

## 8. Layout, UX y accesibilidad

- Landscape 1920x1080 base, CanvasScaler ScaleWithScreenSize, Match 0.5 como punto de partida; validar 16:9, 18:9, 19.5:9, 20:9, pantalla PC y Device Simulator con safe area.
- PhoneTab anclada bottom-right de `SafeArea`. El panel nace fuera del borde derecho y entra con Tween unscaledTime. Botones tactiles de al menos ~48 px lógicos equivalentes (ajustar según resolución real), margen 12-20, texto contrastado.
- PhoneRoot usa `RectMask2D`, listas con `ScrollRect`, `ContentSizeFitter` usado con cuidado para evitar recomposiciones por frame, imágenes de 9-slice para marcos.
- Al abrir teclado de chat reubicar Composer; navegación accesible keyboard/gamepad si se soporta.
- Reutilizar gama crema, madera, verde salvia y turquesa oscuro de UI actual. **No sobrescribir** sprites culinarios, vegetación ni personajes. Logos oficiales se importan según reglas de cada marca.
