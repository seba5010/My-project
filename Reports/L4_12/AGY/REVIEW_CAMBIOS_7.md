# Review de cambios 7 — Telefono, Misiones e Inventario

Fecha: 2026-12-21  
Alcance revisado (solo lectura): `Reports/L4_12/AGY/FIX_TELEFONO.md`, `Reports/L4_12/AGY/FIX_MISIONES_AUDIT.md`, `Reports/L4_12/AGY/FIX_INVENTARIO.md` y código citado: `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`, `Assets/_Projet/Scripts/UI/PhoneUIController.cs`, `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs`, `Assets/_Projet/Scripts/Managers/QuestManager.cs`, `Assets/_Projet/Scripts/Inventory/InventoryManager.cs`. También se revisaron tests relacionados (`InventoryLoadSanityEditModeTests`, `CrossAuditWave1EditModeTests`, `QuestColumnEditModeTests`, `PhoneCartService`, `SaveDictionarySerializationTests`, referencias de `GetItemCount`/`GetObjectiveText`/`CanPreviewLevelLockedArc` en `Assets/_Projet/Scripts/Core/Editor`).

Método: inspección estática de código/reportes y búsqueda de referencias. **No se ejecutó Unity**, no se compiló y no se ejecutaron tests.

## Hallazgos

### R7-1 — `PhoneMessageUI.ApplySprite` oculta fondos/badges/botones si el sprite del recurso es `null`
- **Severidad:** Media
- **Archivo/línea:** `Assets/_Projet/Scripts/UI/PhoneMessageUI.cs:860-867` (helper) usado por `:291` (badge), `:492` (card), `:501` (botón acción), `:578` (fila de mensaje), `:680` (selección de fila).
- **Evidencia:** `ApplySprite` hace `img.sprite = sprite; img.color = color; img.enabled = sprite != null;` (`:863-866`). Antes del arreglo, un `Image` sin sprite podía degradar a rectángulo de color; ahora queda deshabilitado.
- **Escenario:** `Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice")` / `ui_phone_pill_active_9slice` / `ui_phone_pill_inactive_9slice` devuelve `null` (recurso faltante en build, ruta incorrecta, carga fallida). También aplica si en el futuro se reutiliza `ApplySprite` para otro control con sprite opcional.
- **Impacto:** Las tarjetas, el badge de no leídos y los botones de acción del panel de mensajes pierden su fondo/forma y quedan visualmente invisibles (solo texto, si lo hay). El arreglo R27 buscaba evitar avatares vacíos; los avatares sí quedaron tratados por separado (`:403-407`, `:617-621`, `:687-703`), pero el cambio en el helper compartido amplía el efecto a todo el chrome de la UI.
- **Nota:** Los 3 sprites existen hoy en `Assets/_Projet/Resources/UI/Phone/` y `Assets/_Projet/Art/UI/Phone/`, por lo que no se observa ruptura en el estado actual del repo; el riesgo es de robustez/regresión ante ausencia de recurso.

### R7-2 — `InventoryManager.RemoveItem` devuelve `true` para IDs en blanco
- **Severidad:** Baja
- **Archivo/línea:** `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:194-197`.
- **Evidencia:** `if (string.IsNullOrWhiteSpace(itemID) || amount <= 0) return true;` y luego valida stock por ID normalizado. Con ID en blanco/espacios y `amount > 0`, la normalización produce vacío y `GetItemCountNormalized("")` devuelve `0` (`:158-165`), por lo que el comportamiento anterior efectivo era devolver `false` por stock insuficiente; ahora retorna `true`.
- **Escenario:** Llamador pasa `""` / `"   "` con `amount > 0` (dato corrupto o ID no resuelto).
- **Impacto:** El llamador interpreta que la remoción se realizó, aunque no se quitó ningún ítem. No afecta IDs válidos; el riesgo es una falsificación silenciosa de éxito en datos inválidos.
- **Compatibilidad:** No encontré tests existentes que dependan de este caso.

## Comprobaciones sin regresión demostrable

- **Compilación (inspección):** no se observaron errores obvios de sintaxis/usings en los archivos revisados. `QuestManager` incluye `System.Runtime.CompilerServices` (`QuestManager.cs:2`) y usa `ConditionalWeakTable` (`:110`), coherente con la API usada (`GetOrCreateValue`/`Remove`, `:1194`, `:1201-1202`).
- **`GetItemCount` exacto vs. normalizado:** el cambio (`InventoryManager.cs:111-114` delega siempre a `GetItemCountNormalized`) es consistente con la canonicalización añadida en carga/adición (`:86-96`, `:179-192`, `:290-342`). Búsqueda en `Assets/_Projet/Scripts/Core/Editor` no mostró tests que esperen coincidencia exacta de clave; los existentes compatibles con normalización pasan por inspección (`CrossAuditWave1EditModeTests.cs:335-352,365-376`, `InventoryLoadSanityEditModeTests.cs:80-146`).
- **Carrito mínimo:** el cambio solo limita el botón `-` de UI a `quantity > 1` (`PhoneUIController.cs:2499-2504`); `PhoneCartService.SetQuantity` no fue modificado y mantiene `quantity <= 0 => Remove` (`PhoneCartService.cs:75-99`). No hay dependencia rota demostrable.
- **Burbujas de chat:** `SaveLocalMessage` marca `isPlayerMessage = true` (`PhoneShopService.cs:768`) y la UI renderiza con `CreateChatBubble(msg.body, !msg.isPlayerMessage)` (`PhoneUIController.cs:2808-2809`), lo que preserva jugador=saliente/contacto=entrante. La normalización solo afecta mensajes `localOnly` cuyo `senderID` coincide con el personaje seleccionado (`PhoneShopService.cs:731-745`), evitando reclasificar mensajes de terceros.
- **Ofertas de misiones de teléfono:** `CanPreviewLevelLockedArc` oculta historias `quest_hist_` solo cuando falta nivel de receta (`QuestManager.cs:519-524`) y se usa en `PhoneUIController.Missions.cs:540`; conserva vista previa cuando solo falta nivel de misión. Esto coincide con el fix declarado y no encontré tests previos que dependan del comportamiento contrario.
- **Suscripciones/desuscripción:** `InventoryManager` suscribe/desuscribe `OnLoadGame` en `OnEnable/OnDisable/OnDestroy` y evita doble suscripción por instancia (`InventoryManager.cs:34-72`). `QuestManager` desuscribe en `OnDestroy` los eventos suscritos en `Start` (`QuestManager.cs:178-190`, `:210-219`).
- **Bucles de carga:** `HandleSaveGameLoaded` recarga inventario (`InventoryManager.cs:74-77`) y `LoadFromSaveOrDefaults`/`SyncToSave` solo mutan memoria/estructura del save; no llaman `SaveGame()` ni disparan carga. `QuestManager.HandleSaveLoaded` recarga desde save (`QuestManager.cs:194-208`) y `SyncToSave` solo marca dirty (`:2034-2068`).
- **NullReference en partidas antiguas:** `EnsureData` crea listas de pedidos/mensajes (`PhoneShopService.cs:55-66`); normalización y carga de inventario validan nulos/blancos (`PhoneShopService.cs:735-745`, `InventoryManager.cs:84-97`, `:290-314`). `GetItemCountNormalized` ignora IDs vacíos (`InventoryManager.cs:158-172`).

## Límites de esta revisión

- No se verificó compilación real en Unity ni ejecución de EditMode/PlayMode tests.
- No se revisaron los `.asset` de quests uno por uno; la revisión de misiones se centró en el código citado por los fixes y en referencias de UI/tests.
- No se encontraron otros cambios de código fuera de los archivos citados por los 3 reportes; la ausencia de regresión no demostrable no equivale a prueba de ausencia de bugs.
