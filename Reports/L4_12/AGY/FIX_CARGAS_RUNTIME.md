# FIX_CARGAS_RUNTIME

**Ámbito**: `Reports/L4_12/AGY/AUDIT_CARGAS_RUNTIME.md`, sección 1 (prioridad crítica).
**Regla aplicada**: cambios mínimos; caches que nunca devuelven objetos Unity destruidos (`== null` fuerza recarga). No se ejecutó Unity.

---

## 1. Cambios aplicados

### 1.1. `Assets/_Projet/Scripts/Narrative/V8/V8ConversationCoordinator.cs`

**Hallazgo 1.1 (tercero) verificado**: el bucle `AmbientLoop` ejecutaba `FindAnyObjectByType<VicunaPedestrianSpawner>()` en cada vuelta (cada 18–28 s). Se cacheó la referencia.

- **Línea 84** (antes/después):
  ```csharp
  // ANTES
  private int _ambientDay = -1;

  // DESPUÉS
  private int _ambientDay = -1;
  private VicunaPedestrianSpawner _cachedPedestrianSpawner;
  ```
- **Línea 806** (antes/después):
  ```csharp
  // ANTES
  if (UnityEngine.Object.FindAnyObjectByType<VicunaPedestrianSpawner>() == null) continue;

  // DESPUÉS
  if (GetPedestrianSpawner() == null) continue;
  ```
- **Líneas 811–818** (nuevo):
  ```csharp
  private VicunaPedestrianSpawner GetPedestrianSpawner()
  {
      // La búsqueda en escena se hacía en cada vuelta del bucle ambiental.
      // Se cachea y, si el objeto fue destruido, == null fuerza a buscarlo de nuevo.
      if (_cachedPedestrianSpawner == null)
          _cachedPedestrianSpawner = UnityEngine.Object.FindAnyObjectByType<VicunaPedestrianSpawner>();
      return _cachedPedestrianSpawner;
  }
  ```
- **Comportamiento visible**: idéntico. Si el spawner se destruye, la comprobación `== null` de Unity vuelve a buscar en lugar de devolver el objeto muerto.
- **Parte del hallazgo pendiente**: el escaneo de `PedestrianWalker[]` (línea 822) sigue igual. Requiere un registro estático de walkers activos, que debe vivir en `Assets/_Projet/Scripts/Urban/VicunaPedestrianSpawner.cs` (crea/destruye los peatones); ese archivo no está en el alcance de esta tarea. **Pendiente documentado.**

### 1.2. `Assets/_Projet/Scripts/UI/CookStationUI.cs`

Los tres `Resources.Load` verificados son reales. Se cachearon.

- **Líneas 65–67** (nuevo campo + cache estático):
  ```csharp
  // ANTES
  private Sprite mobilePanelSprite, mobileCardSprite, mobileButtonSprite, mobileSuccessSprite;

  // DESPUÉS
  private Sprite mobilePanelSprite, mobileCardSprite, mobileButtonSprite, mobileSuccessSprite, mobilePrimaryButtonSprite;
  // Cache de personajes y del sprite primario: evita Resources.Load por cliente/abertura.
  private static readonly Dictionary<string, CharacterSO> characterCache = new Dictionary<string, CharacterSO>();
  ```
- **Líneas 337–350** (`OpenForAppliance`, descongelando platos guardados):
  ```csharp
  // ANTES (dentro del foreach de platos)
  var dish = Resources.Load<RecipeSO>("Recipes/" + entry.recipeID);

  // DESPUÉS (una consulta al singleton por apertura)
  var recipeManager = RecipeManager.Instance;
  foreach (var entry in cold.GetStoredDishes())
  {
      ...
      var dish = recipeManager != null
          ? recipeManager.GetRecipeByID(entry.recipeID)
          : Resources.Load<RecipeSO>("Recipes/" + entry.recipeID);
  ```
  `RecipeManager.GetRecipeByID` busca primero en `allRecipes` y conserva el fallback a `Resources.Load`, así que el resultado es el mismo.
- **Líneas 565–578** (`UpdatePortrait`):
  ```csharp
  // ANTES
  var character=!string.IsNullOrEmpty(id)?Resources.Load<CharacterSO>("Characters/"+id):null;

  // DESPUÉS
  var character=LoadCharacterCached(id);

  private static CharacterSO LoadCharacterCached(string id)
  {
      if (string.IsNullOrEmpty(id)) return null;
      // Un asset puede descargarse; la comprobación == null de Unity obliga a recargar.
      if (characterCache.TryGetValue(id, out var cached) && cached != null) return cached;
      var loaded = Resources.Load<CharacterSO>("Characters/"+id);
      if (loaded != null) characterCache[id] = loaded;
      else characterCache.Remove(id);
      return loaded;
  }
  ```
- **Líneas 944 y 962–967** (`BuildMobileRecipes`, dentro del `for` de recetas):
  ```csharp
  // ANTES
  MobileSkin(tile,i==selectedIndex?Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice"):mobileCardSprite,true);

  // DESPUÉS
  MobileSkin(tile,i==selectedIndex?PrimaryButtonSprite():mobileCardSprite,true);

  private Sprite PrimaryButtonSprite()
  {
      // Se carga una sola vez; si el asset se descarga, == null fuerza a recargarlo.
      if (mobilePrimaryButtonSprite == null)
          mobilePrimaryButtonSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
      return mobilePrimaryButtonSprite;
  }
  ```
- **Comportamiento visible**: idéntico. Los caches validan con `!= null` / `== null` de Unity y recargan si el objeto fue destruido o descargado.

### 1.3. Prueba EditMode nueva

- `Assets/_Projet/Scripts/Core/Editor/FixCargasRuntimeEditModeTests.cs`
  - `CookStationUI_CacheDePersonajes_ReutilizaYDescartaDestruidos`: inserta un `CharacterSO` temporal en el cache, comprueba que se reutiliza y que, tras destruirlo, el cache no lo devuelve.
  - `CookStationUI_SpritePrimario_SeCargaUnaSolaVez`: dos llamadas devuelven la misma referencia de sprite y queda almacenada en el campo.
  - `V8ConversationCoordinator_CacheaSpawnerYRefrescaSiSeDestruye`: con cache válido devuelve el spawner; al destruirlo, deja de devolverlo.
  - Usa reflexión para miembros privados (mismo patrón que `RecetasPedibleCacheEditModeTests`), no usa `GetInstanceID` ni toca internals.

---

## 2. Hallazgos verificados sin cambio

| Hallazgo | Verificación | Decisión |
| :--- | :--- | :--- |
| `UI/KitchenStationView.cs:258,269,297,307` (1.4) | Ya hay caché por clave (`ingredientKey`, `promptKey`, `lastGrace`, `destination`); solo concatena al cambiar de valor. | **Falso positivo / ya mitigado**. Sin cambio. |
| `UI/MainMenu/AmbientCharacterSpawner.cs:506-508,522` (1.4) | El bloque `OnGUI` retorna de inmediato salvo `debugAmbientCharacters == true` (telemetría de depuración). Archivo de menú principal. | **No editable por esta tarea** (otro agente). Pendiente. |
| `UI/VendorUI.cs:470,477` (1.4) | Solo 1 asignación por segundo con la tienda abierta. | Costo bajo; sin cambio. |
| `UI/CookStationUI.cs:471` (1.4) | La concatenación `"Recipe_" + recipeID` solo ocurre si `navigationDirty == true`. | Costo bajo; sin cambio. |
| `Urban/VicunaDocumentationMap.cs:201,209,214` (1.4) | `VicunaDocumentationMap` solo está serializado en `04_Vicuna_Documentacion.unity`, escena **ausente** de `ProjectSettings/EditorBuildSettings.asset`. No corre en el build Android. | **Falso positivo para el build**. Sin cambio. |

---

## 3. Pendientes documentados

### Por pertenecer a archivos reservados a otros agentes
- `Customers/CustomerController.cs:3023-3025` (`IgnoreStaffCollisions` → `FindObjectsByType` por cliente): verificado, real. Debe usar `PlayerController.Instance` y un registro de workers.
- `Customers/CustomerController.cs:516,519,571,590` (`EnsureOrderBubbleVisual` → 4 `Resources.Load<Sprite>` por cliente): verificado, real.
- `Workers/WorkerController.cs:1380` (`NotifyPlayerAttending` → `FindObjectsByType<WorkerController>`): verificado, real.
- `Workers/WorkerProductionPlanner.cs:101` (`Resources.Load<IngredientSO>` pese a `cachedIngredients`): verificado, real; conviene un diccionario por ID.
- `Cooking/ApplianceWorkstation.cs:98,106,118,128,178,381,422,425` (`Resources.LoadAll` y `Resources.Load` en `Operations()`): verificado, real.
- `UI/MainMenu/AmbientCharacterSpawner.cs` (ver tabla): pendiente.

### Por no ser necesario para esta tarea
- **1.3 Pooling** de `DishInstance`, burbujas, `KitchenActor.ShowIngredientCarry/ShowTool`, vapor de `FoodMotionAnimator`: se deja pendiente. Es un cambio estructural y no trivialmente seguro; el ciclo actual funciona y `FloatingTextManager`/`CustomerController.DespawnCustomer` ya usan pool.
- **1.1 Walkers**: registro estático de `PedestrianWalker` en `VicunaPedestrianSpawner.cs` (fuera del alcance de archivos de esta tarea).

---

## 4. Verificación

- No se ejecutó Unity (lo corre el usuario después).
- La prueba EditMode está en `Scripts/Core/Editor`, carpeta que ya compila como assembly de editor del proyecto.
- Ningún cambio tocó arte, escenas, `SaveData`, fórmulas de precios/tiempos ni el `QuestSO` original.
