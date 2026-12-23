# Fix de Inventario — L4_12 (hallazgos 1, 2, 3, 4 y 8)

**Archivos modificados/creados:**
- `Assets/_Projet/Scripts/Inventory/InventoryManager.cs`
- `Assets/_Projet/Scripts/Core/Editor/InventoryLoadSanityEditModeTests.cs` (nuevo)

No se ejecutó Unity. No se tocaron `SaveData.cs`, arte, otros scripts ni se ejecutaron comandos Git destructivos.

## Cambios en `Assets/_Projet/Scripts/Inventory/InventoryManager.cs`

### Hallazgo 3 — Rehidratación por `SaveManager.OnLoadGame`
- **Líneas 19-20:** nuevos campos privados `subscribedSaveManager` y `hydratedFromSave` para evitar suscripciones duplicadas y carga duplicada en `Start()`.
- **Líneas 34-42:** `OnEnable()` suscribe al `SaveManager` actual y `OnDisable()` desuscribe.
- **Líneas 44-48:** `OnDestroy()` también desuscribe antes de limpiar `Instance`.
- **Líneas 50-54:** `Start()` asegura la suscripción si `OnEnable()` no encontró al manager y solo llama a `LoadFromSaveOrDefaults()` si aún no se hidrató por evento, evitando duplicar la carga.
- **Líneas 56-63:** `SubscribeToSaveManager()` engancha `subscribedSaveManager.OnLoadGame += HandleSaveGameLoaded` (con guardas de nulo y de misma instancia).
- **Líneas 65-72:** `UnsubscribeFromSaveManager()` desengancha `HandleSaveGameLoaded` y limpia la referencia.
- **Líneas 74-77:** `HandleSaveGameLoaded(SaveData data)` rehidrata llamando a `LoadFromSaveOrDefaults()`.

### Hallazgo 1 — Carga ignora IDs/cantidades inválidas y fusiona equivalentes
- **Líneas 79-109:** `LoadFromSaveOrDefaults()` ahora:
  - marca `hydratedFromSave = true`;
  - recorre el save saltando entradas nulas;
  - usa `MergeIntoCanonicalInventory(...)` (línea 89), que ignora IDs vacíos/blancos y `amount <= 0`, y suma por ID normalizado en lugar de sobrescribir (`inventory[...] = ...` fue reemplazado);
  - sincroniza el save canónico (línea 92) y emite `TriggerInventoryUpdated` una vez por clave final con el total fusionado (líneas 93-96).
- **Líneas 290-314:** nuevo helper privado `MergeIntoCanonicalInventory(...)`: valida `itemID` y `amount > 0`, normaliza con `NormalizeItemID`, busca clave equivalente existente y suma saturada; si no existe, crea la entrada con `itemID.Trim()`.

### Hallazgo 2 — `GetItemCount` devuelve total normalizado
- **Líneas 111-114:** `GetItemCount(string itemID)` ahora delega siempre en `GetItemCountNormalized(itemID)` (sin priorizar coincidencia exacta).
- **Líneas 158-172:** `GetItemCountNormalized(...)` suma las claves normalizadas equivalentes con `SaturatingAdd(...)` (evita overflow) y sigue ignorando valores `<= 0`.
- **Líneas 194-197:** `RemoveItem(...)` valida `string.IsNullOrWhiteSpace(itemID)` de forma coherente con la normalización.

### Hallazgo 4 — `AddItem` con suma saturada y nunca negativa
- **Líneas 179-192:** `AddItem(...)`:
  - rechaza IDs nulos/blancos o normalización vacía;
  - conserva la clave canónica existente o crea con `itemID.Trim()`;
  - calcula el nuevo total con `SaturatingAdd(current, total)` (línea 186), evitando overflow a negativo;
  - persiste y notifica el total final.
- **Líneas 283-288:** nuevo helper privado estático `SaturatingAdd(int current, int amount)`: devuelve `int.MaxValue` si `current > int.MaxValue - amount`, y trata valores `<= 0` sin producir negativos.
- **Líneas 316-342:** `SyncToSave()` ahora pasa el inventario por `MergeIntoCanonicalInventory(...)` antes de persistir, colapsando claves equivalentes en una sola clave canónica, descartando entradas inválidas/no positivas y evitando persistir duplicados o cantidades negativas.

### Hallazgo 8 — Colapso de claves equivalentes al cargar y persistir
- **Líneas 86-92:** la carga fusiona todas las entradas equivalentes en una única clave canónica (primera clave válida encontrada, por ejemplo `ing_papa` absorbe `ing_potato`), y `SyncToSave()` refleja ese colapso en `SaveData.inventory`.
- **Líneas 290-314 y 316-342:** la canonicalización se centraliza en `MergeIntoCanonicalInventory(...)` / `SyncToSave()`.

## Test nuevo
`Assets/_Projet/Scripts/Core/Editor/InventoryLoadSanityEditModeTests.cs`:
- **Líneas 61-97:** `LoadFromSaveOrDefaults_IgnoresInvalidAndMergesEquivalentEntries` — cubre hallazgo 1 (IDs vacíos/nulos, cantidades `0`/negativas, duplicados exactos y equivalentes por normalización) y hallazgo 8 (colapso a claves canónicas únicas y reflejo en el save en memoria).
- **Líneas 99-123:** `GetItemCount_ReturnsNormalizedTotal_WhenEquivalentKeysCoexist` — cubre hallazgo 2 inyectando claves equivalentes por reflexión (`BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public`) y verificando que `GetItemCount` coincide con `GetItemCountNormalized`.
- **Líneas 125-151:** `AddItem_SaturatesAtIntMax_AndNeverBecomesNegative` — cubre hallazgo 4 verificando saturación en `int.MaxValue`, valores no negativos y persistencia saturada.
- **Líneas 153-185:** helpers de setup e invocación por reflexión (`LoadFromSaveOrDefaults` privado) usando únicamente miembros públicos o reflexión con `BindingFlags.Public | BindingFlags.NonPublic`, sin depender de `Start()`.
