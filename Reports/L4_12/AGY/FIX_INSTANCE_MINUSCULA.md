# Fix Instance Minuscula (AGY) — L4_12

## Alcance

Corrección de los 6 casos documentados en `Reports/L4_12/AGY/FIX_REFLEXION_PRUEBAS.md` (sección "Hallazgos") donde pruebas EditMode fijaban por reflexión un campo llamado `instance` (minúscula) que **no existe** en la clase, por lo que la prueba no preparaba/restauraba el singleton real.

No se ejecutó Unity. No se hicieron commits. No se tocó código de juego, ni arte, ni escenas, ni `SaveData`, ni fórmulas de precios/tiempos, ni `QuestSO` original. No se tocaron `SaveManagerLifecycleEditModeTests`, `SmokeDiaEditModeTests`, `QaTransicionesEditModeTests` ni `QaPrologoUiEditModeTests`.

## Verificación previa (grep)

Se verificó el nombre real del respaldo del singleton en cada clase antes de cambiar:

- `GridManager` (`Assets/_Projet/Scripts/Building/GridManager.cs:41`): `public static GridManager Instance { get; private set; }` (auto-prop) → backing field real: `<Instance>k__BackingField`.
- `BuildManager` (`Assets/_Projet/Scripts/Building/BuildManager.cs:13`): `public static BuildManager Instance { get; private set; }` (auto-prop) → backing field real: `<Instance>k__BackingField`.
- `EconomyManager` (`Assets/_Projet/Scripts/Economy/EconomyManager.cs:41-50`): `private static EconomyManager _instance;` + propiedad manual `Instance` → campo real: `_instance`.
- `InventoryManager` (`Assets/_Projet/Scripts/Inventory/InventoryManager.cs:13`): `public static InventoryManager Instance { get; private set; }` (auto-prop) → backing field real: `<Instance>k__BackingField`.

Confirmación post-fix: `grep GetField("instance"` (minúscula) en los 3 archivos editados = sin coincidencias.

## Casos corregidos (6/6)

### Caso 1 — `BuildSystemEditModeTests.cs:199` (antes)
- **Clase:** `GridManager` (auto-prop `Instance`).
- **Antes (TearDown, línea 199 original):**
  ```csharp
  typeof(GridManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
  ```
- **Después (SetUp guarda previo + TearDown restaura con nombre real y Assert):**
  ```csharp
  // SetUp
  FieldInfo gridInstanceField = typeof(GridManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(gridInstanceField, "GridManager.<Instance>k__BackingField field not found");
  previousGridManagerInstance = gridInstanceField.GetValue(null);

  // TearDown
  FieldInfo gridInstanceField = typeof(GridManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(gridInstanceField, "GridManager.<Instance>k__BackingField field not found");
  gridInstanceField.SetValue(null, previousGridManagerInstance);
  ```
- **Campo agregado:** `private object previousGridManagerInstance;`

### Caso 2 — `BuildSystemEditModeTests.cs:200` (antes)
- **Clase:** `BuildManager` (auto-prop `Instance`).
- **Antes (TearDown, línea 200 original):**
  ```csharp
  typeof(BuildManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
  ```
- **Después (SetUp guarda previo + TearDown restaura con nombre real y Assert):**
  ```csharp
  // SetUp
  FieldInfo buildInstanceField = typeof(BuildManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(buildInstanceField, "BuildManager.<Instance>k__BackingField field not found");
  previousBuildManagerInstance = buildInstanceField.GetValue(null);

  // TearDown
  FieldInfo buildInstanceField = typeof(BuildManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(buildInstanceField, "BuildManager.<Instance>k__BackingField field not found");
  buildInstanceField.SetValue(null, previousBuildManagerInstance);
  ```
- **Campo agregado:** `private object previousBuildManagerInstance;`

### Caso 3 — `BuildSystemEditModeTests.cs:201` (antes)
- **Clase:** `EconomyManager` (campo manual `_instance`).
- **Antes (TearDown, línea 201 original):**
  ```csharp
  typeof(EconomyManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
  ```
- **Después (SetUp guarda previo + TearDown restaura con nombre real y Assert):**
  ```csharp
  // SetUp
  FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
  previousEconomyManagerInstance = economyInstanceField.GetValue(null);

  // TearDown
  FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
  economyInstanceField.SetValue(null, previousEconomyManagerInstance);
  ```
- **Campo agregado:** `private object previousEconomyManagerInstance;`

### Caso 4 — `MerchantCatalogEditModeTests.cs:62` (antes)
- **Clase:** `EconomyManager` (campo manual `_instance`).
- **Antes (TearDown, línea 62 original):**
  ```csharp
  typeof(EconomyManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
  ```
- **Después (SetUp guarda previo + TearDown restaura con nombre real y Assert):**
  ```csharp
  // SetUp
  FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
  previousEconomyManagerInstance = economyInstanceField.GetValue(null);

  // TearDown
  FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
  economyInstanceField.SetValue(null, previousEconomyManagerInstance);
  ```
- **Campo agregado:** `private object previousEconomyManagerInstance;`

### Caso 5 — `MerchantCatalogEditModeTests.cs:63` (antes)
- **Clase:** `InventoryManager` (auto-prop `Instance`).
- **Antes (TearDown, línea 63 original):**
  ```csharp
  typeof(InventoryManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
  ```
- **Después (SetUp guarda previo + TearDown restaura con nombre real y Assert):**
  ```csharp
  // SetUp
  FieldInfo inventoryInstanceField = typeof(InventoryManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(inventoryInstanceField, "InventoryManager.<Instance>k__BackingField field not found");
  previousInventoryManagerInstance = inventoryInstanceField.GetValue(null);

  // TearDown
  FieldInfo inventoryInstanceField = typeof(InventoryManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(inventoryInstanceField, "InventoryManager.<Instance>k__BackingField field not found");
  inventoryInstanceField.SetValue(null, previousInventoryManagerInstance);
  ```
- **Campo agregado:** `private object previousInventoryManagerInstance;`

### Caso 6 — `RestaurantServicePartyEditModeTests.cs:284` (antes)
- **Clase:** `EconomyManager` (campo manual `_instance`).
- **Antes (fin del test T11, línea 284 original):**
  ```csharp
  // HALLAZGO (no convertido a Assert): "instance" (minúscula) no existe en EconomyManager (usa _instance). Se deja para revisión.
  typeof(EconomyManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
  ```
- **Después:** se eliminó la limpieza manual con nombre incorrecto dentro del test y se agregó guardado/restauración en SetUp/TearDown con el nombre real y `Assert.IsNotNull`:
  ```csharp
  // SetUp
  FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
  previousEconomyManagerInstance = economyInstanceField.GetValue(null);

  // TearDown
  FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
  Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
  economyInstanceField.SetValue(null, previousEconomyManagerInstance);
  ```
- **Campo agregado:** `private object previousEconomyManagerInstance;`
- **Nota:** la restauración se movió a SetUp/TearDown (como pide la tarea) para garantizar limpieza incluso si el test falla antes del final.

## Archivos editados

- `Assets/_Projet/Scripts/Core/Editor/BuildSystemEditModeTests.cs` (casos 1-3)
- `Assets/_Projet/Scripts/Core/Editor/MerchantCatalogEditModeTests.cs` (casos 4-5; además se agregó `Assert.IsNotNull` al `GetField("coins")` ya existente en SetUp para no dejar reflexión silenciosa en el mismo archivo tocado)
- `Assets/_Projet/Scripts/Core/Editor/RestaurantServicePartyEditModeTests.cs` (caso 6)

## Lo que NO se cambió

- No se cambió lo que verifica ninguna prueba ni sus valores esperados/asserts de comportamiento.
- No se tocó código de juego.
- No se tocó `SaveData`, ni fórmulas de precios/tiempos, ni `QuestSO`, ni escenas/arte.
- No se tocaron `SaveManagerLifecycleEditModeTests`, `SmokeDiaEditModeTests`, `QaTransicionesEditModeTests`, `QaPrologoUiEditModeTests`.
- No se ejecutó Unity. No se hizo commit/push.
