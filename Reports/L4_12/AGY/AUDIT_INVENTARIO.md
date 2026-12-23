# Auditoría de Inventario — Villa del Chef (solo lectura)

**Fecha:** 2026-12-21  
**Alcance:** `InventoryManager`, UI de inventario, despensa/refrigerador/congelador, perecibles, paquete del buzón (phone shop/mailbox).  
**Método:** revisión estática de código (sin ejecutar Unity, sin modificar archivos del proyecto).  
**Restricción cumplida:** no se ejecutaron comandos Git destructivos ni se modificaron assets/código; solo se generó este informe.

## Resumen ejecutivo

Se identificaron bugs concretos en 4 áreas: (1) normalización/carga del inventario que permite duplicados y pérdidas al cargar; (2) consultas de stock que pueden mostrar cantidades distintas al inventario real; (3) perecibles de platos almacenados en frío que caducan por reloj real UTC aunque el juego esté en pausa; (4) UI de conservación/microondas con IDs hardcodeados que no coinciden con IDs canónicos y pueden bloquear operaciones aunque haya stock.

---

## Hallazgos

### 1) [ALTA] Carga del inventario sobrescribe entradas duplicadas y no sanea cantidades (pérdida silenciosa al cargar + cantidades negativas)

- **Archivo/línea:** `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:42-53`
- **Evidencia:** `LoadFromSaveOrDefaults()` limpia el diccionario y asigna directamente `inventory[entry.itemID] = entry.amount;` sin normalizar, sin fusionar claves equivalentes, sin ignorar IDs vacíos y sin rechazar `amount <= 0` o negativos.
- **Escenario:** 
  - El guardado contiene dos entradas con el mismo `itemID` (por duplicación previa o migración): al cargar, la segunda sobrescribe a la primera y la cantidad anterior desaparece.
  - El guardado contiene una entrada con `amount = -3` (corrupción, overflow o edición): se carga tal cual al diccionario.
- **Impacto:** items desaparecen al cargar; pueden quedar cantidades negativas en memoria/save.
- **Severidad:** Alta.

### 2) [ALTA] `GetItemCount` prioriza coincidencia exacta y oculta stock duplicado bajo claves equivalentes (UI/stock real desincronizado)

- **Archivo/línea:** `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:67-71`, `115-129`, `140-146`, `200-209`
- **Evidencia:** `GetItemCount()` devuelve el valor exacto si existe la clave (`TryGetValue`) y solo usa `GetItemCountNormalized()` cuando no hay coincidencia exacta. `AddItem()` intenta fusionar por clave normalizada (`FindExistingNormalizedKey`), pero si no encuentra (o por orden de diccionario) puede conservar/crear claves distintas; además guarda la clave tal cual cuando no existe.
- **Escenario:** en inventario quedan dos claves equivalentes (`tomate` y `TOMATE`, o `ing_Tomate` y `ing_tomate`, o variantes con prefijo/alias no colapsadas al mismo string guardado). La UI consulta `GetItemCount("ing_tomate")` y recibe solo el bucket exacto, no el total normalizado; mientras `HasIngredients/ConsumeIngredients` usan `GetItemCountNormalized`.
- **Impacto:** la UI puede mostrar menos stock del real; sistemas que validan por normalizado pueden consumir stock que la UI no mostraba completo. Esto también habilita duplicados lógicos por mayúsculas/variantes.
- **Severidad:** Alta.

### 3) [ALTA] El inventario no se vuelve a hidratar en carga de partida (`OnLoadGame`) y depende solo de `Start()`

- **Archivo/línea:** `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:37-65`; comparación con `Assets/_Projet/Scripts/Save/SaveManager.cs:451-455`, `522-536`
- **Evidencia:** `InventoryManager` carga solo en `Start()` leyendo `CurrentSave`. No se suscribe a `SaveManager.OnLoadGame`. `SaveManager` notifica `OnLoadGame` cuando carga/rehidrata datos.
- **Escenario:** cualquier flujo que recargue datos de guardado después de que el `InventoryManager` ya inició (carga de partida, restauración, rehidratación por evento) actualiza `CurrentSave` pero no refresca el diccionario en memoria del `InventoryManager`.
- **Impacto:** el inventario en memoria puede quedar desfasado respecto al save (items "desaparecen" o reaparecen según el estado viejo en memoria); la UI mostrará ese estado incorrecto.
- **Severidad:** Alta.

### 4) [MEDIA] `AddItem` puede overflowear a cantidades negativas; `Load`/`Sync` no protegen valores inválidos

- **Archivo/línea:** `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:48-52`, `136-146`, `237-251`
- **Evidencia:** `AddItem` hace `current + amount` sin `checked` ni clamp a `int.MaxValue`; C# entero por defecto es unchecked y puede desbordar a negativo. `LoadFromSaveOrDefaults` acepta cualquier `entry.amount`; `SyncToSave` persiste todos los pares tal cual.
- **Escenario:** acumulación extrema (exploits, bugs de recompensas, datos corruptos) lleva un contador a overflow; el resultado queda negativo y se persiste.
- **Impacto:** cantidades negativas visibles/persistidas; bloqueos en consumo (`GetItemCountNormalized` ignora valores <= 0 pero la clave exacta puede devolver negativo).
- **Severidad:** Media.

### 5) [MEDIA] Platos almacenados en frío caducan por reloj real UTC aunque el juego esté en pausa

- **Archivo/línea:** `Assets/_Projet/Scripts/Managers/PreservationManager.cs:67-74`, `418-454`, `508-545`; UI: `Assets/_Projet/Scripts/UI/PreservationUI.cs:214-229`; `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:152-191` (consume estado evaluado por manager)
- **Evidencia:** el deterioro ambiental por inventario usa `Time.deltaTime` en `Update()` (se detiene con `timeScale = 0`). En cambio, `EvaluatePreparedDishState()` compara `nowUtcSeconds` (`DateTimeOffset.UtcNow`) contra `expiresAtTimestampSeconds`; `GetStoredDishes()` evalúa con UTC actual y la UI refresca/actúa sobre esos estados.
- **Escenario:** el jugador guarda un plato en refrigerador/congelador, pausa el juego o deja el menú abierto con pausa; al reanudar/consultar, `EvaluatePreparedDishState` marca `Expired` si pasó el tiempo real UTC.
- **Impacto:** perecibles (platos preparados almacenados) caducan durante pausa por tiempo de pared, no por tiempo de juego.
- **Severidad:** Media.

### 6) [MEDIA] UI de conservación usa IDs hardcodeados que no coinciden con IDs canónicos (stock no operable / acciones fallidas)

- **Archivo/línea:** `Assets/_Projet/Scripts/UI/PreservationUI.cs:129-137`, `246-301`, `313-327`; `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:197-235`, `264-295`
- **Evidencia:** la UI usa listas fijas (`ing_papa`, `ing_lettuce_cosechada/lavada/congelada`, etc.) y carga SO con `Resources.Load<IngredientSO>($"Ingredients/{rawID}")`. El ID canónico de papa es `ing_potato` (ver `Assets/_Projet/Scripts/Core/Editor/AssetDatabasePopulator.cs:34`, congelada `ing_papa_congelada:131`).
- **Escenario:** el inventario contiene `ing_potato` (canónico). `GetItemCount("ing_papa")` puede devolver stock por normalización, pero `FindIngredient`/`Resources.Load("Ingredients/ing_papa")` falla al no existir ese SO; la acción de lavar/congelar/descongelar no encuentra variante y no ejecuta correctamente. Además, solo se listan IDs hardcodeados: items perecibles fuera de la lista no aparecen en la UI aunque existan en inventario.
- **Impacto:** UI muestra/gestiona stock de forma incompleta o inconsistente respecto al inventario real; acciones de conservación pueden fallar para IDs alias.
- **Severidad:** Media.

### 7) [MEDIA] El paquete del buzón puede entregar un item con ID "congelado" que no mapea al flujo de descongelado canónico del jugador

- **Archivo/línea:** `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:307-323`, `547-567`, `569-603`; `Assets/_Projet/Scripts/Managers/PreservationManager.cs:612-647`; `Assets/_Projet/Scripts/UI/MicrowaveUI.cs:197-235`
- **Evidencia:** al pedir, se entrega `GetFrozenDeliveryVariant()` y se guarda `order.itemID = deliveredID` (puede ser congelado). `TryClaim()` hace `InventoryManager.Instance.AddItem(order.itemID, order.quantity)` tal cual. `NotifyDeliveredIngredients()` mapea algunos congelados a base para quest, pero el inventario recibe el ID congelado real. La UI de microondas solo contempla una lista fija de congelados; `QuickDefrostInMicrowave` intenta fallback por nombre, pero depende de IDs/recursos existentes.
- **Escenario:** compra de producto perecible cuya variante congelada usa ID no contemplado en la lista hardcodeada (o con alias distinto). El paquete se reclama y entra al inventario, pero no aparece en el flujo de descongelado de microondas y el usuario no puede procesarlo desde esa UI.
- **Impacto:** item presente en inventario pero "invisible" para descongelado en UI; confusión de stock funcional.
- **Severidad:** Media.

### 8) [BAJA] Duplicados por normalización no colapsada en persistencia (claves distintas para el mismo concepto)

- **Archivo/línea:** `Assets/_Projet/Scripts/Inventory/InventoryManager.cs:73-113`, `140-146`, `237-251`; `Assets/_Projet/Scripts/Save/SaveData.cs:22-26`
- **Evidencia:** `NormalizeItemID()` normaliza para comparar (minúsculas, quita acentos, `-`/espacios, prefijos `ing_`/`ingredient_`/`ingrediente_` y algunos alias concretos), pero el diccionario guarda y persiste la clave original (`key = FindExistingNormalizedKey(itemID) ?? itemID`; `SyncToSave` guarda `pair.Key`). No existe canonicalización fuerte al guardar ni migración de claves antiguas.
- **Escenario:** entradas antiguas/nuevas coexisten como `ing_carne_vacuno` y `ing_meat`, o `Tomate`/`tomate`/`ing_tomate`, o IDs con guion/espacio. La comparación los reconoce parcialmente, pero el save puede mantener múltiples IDs distintos para el mismo ítem.
- **Impacto:** duplicados por claves distintas en save/UI, dificultad de auditoría y riesgo de desincronización visual (ver hallazgo 2).
- **Severidad:** Baja.

### 9) [BAJA] La UI de inventario solo muestra ingredientes con `IngredientSO` en `Resources/Ingredients` (stock no representado)

- **Archivo/línea:** `Assets/_Projet/Scripts/UI/InventoryUI.cs:325-383`
- **Evidencia:** en la pestaña "INSUMOS Y COMIDA" carga `Resources.LoadAll<IngredientSO>("Ingredients")` y renderiza solo los que tienen `count > 0`. No muestra IDs de inventario que no tengan SO cargable en esa ruta; la pestaña de almacén usa `pendingFurnitureToPlace`, no inventario genérico.
- **Escenario:** un ítem válido existe en `InventoryManager` (por entrega, migración o ID fuera de `Resources/Ingredients`) pero no tiene `IngredientSO` resoluble en esa carpeta.
- **Impacto:** el item está en el inventario real pero desaparece de la UI de inventario.
- **Severidad:** Baja.

---

## Cobertura de los riesgos pedidos

- **Cantidades negativas:** confirmada la falta de saneo en carga/sync y riesgo de overflow en suma (`InventoryManager.cs:48-52`, `136-146`, `237-251`).
- **Ítems duplicados por claves distintas (mayúsculas, variantes congeladas):** confirmado por carga sin normalización, comparación exacta primero y persistencia de clave cruda (`InventoryManager.cs:48-52`, `67-71`, `140`, `237-251`); variantes congeladas tratadas como IDs distintos con listas hardcodeadas (`PreservationUI/MicrowaveUI`).
- **Ítems que desaparecen al cargar:** confirmado por sobrescritura de clave duplicada exacta al cargar (`InventoryManager.cs:50`) y por no rehidratar en `OnLoadGame` (`InventoryManager.cs:37-65`).
- **Perecibles que caducan con el juego en pausa:** confirmado para platos almacenados evaluados por UTC real (`PreservationManager.cs:418-454`); el deterioro ambiental por `deltaTime` no avanza en pausa (`PreservationManager.cs:67-74`).
- **UI que muestra stock distinto al real:** confirmado por `GetItemCount` exact-first (`InventoryManager.cs:67-71`) y por UIs que dependen de IDs hardcodeados/`Resources.Load` (`PreservationUI.cs`, `MicrowaveUI.cs`, `InventoryUI.cs:329-348`).

## Notas (sin hallazgo crítico)

- **Paquete del buzón / reclamo:** el flujo de `TryClaim` sí intenta revertir en memoria si falla el guardado (`PhoneShopService.cs:569-603`) y revierte dinero+inventario en compra directa/checkout ante fallo de guardado (`PhoneShopService.cs:322-341`, `462-516`). No vi evidencia de pérdida directa por reclamo exitoso, pero sí dependencias de IDs/normalización.
- **No se ejecutó Unity** ni pruebas en runtime; hallazgos basados en evidencia estática.
