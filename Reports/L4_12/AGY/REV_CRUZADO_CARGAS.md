# REV_CRUZADO_CARGAS

**Ámbito revisado**: `Reports/L4_12/AGY/FIX_CARGAS_RUNTIME.md` + revisión directa de los archivos que cambiaron según el reporte (verificados por lectura y por grep de los símbolos nuevos).  
**Restricción respetada**: no se ejecutó Unity; no se editó `CookStationUI.cs`, `AlbumUI.cs`, `KitchenStationView.cs` ni archivos de pool de textos flotantes. No se usó `git diff` por no disponer de shell; la evidencia de alcance se tomó del reporte y de grep (`characterCache|PrimaryButtonSprite|GetPedestrianSpawner|_cachedPedestrianSpawner` aparecen solo en los 3 archivos del fix).

---

## 1. Archivos revisados (cambios de subq)

| Archivo | Estado |
|---|---|
| `Assets/_Projet/Scripts/Narrative/V8/V8ConversationCoordinator.cs` | Revisado. Sin bug claro encontrado. |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs` | Revisado solo lectura (Codex lo edita). Sin bug claro encontrado en el cambio; hallazgos = ninguno accionable por mí. |
| `Assets/_Projet/Scripts/Core/Editor/FixCargasRuntimeEditModeTests.cs` | Revisado. Sin bug claro encontrado. |

---

## 2. Checklist solicitado

### 2.1. Ningún cache devuelve objetos Unity destruidos tras cambio de escena / destrucción

- **V8ConversationCoordinator (`_cachedPedestrianSpawner`)**: campo de instancia (no estático), cachea `VicunaPedestrianSpawner` y lo invalida con `if (_cachedPedestrianSpawner == null)` antes de devolverlo (`V8ConversationCoordinator.cs:811-818`). El operador `==` de Unity hace que una referencia destruida entre como null y fuerce `FindAnyObjectByType` de nuevo. OK.
- **Escena 03_Prologue → 02_Restaurant**: el coordinador es un `MonoBehaviour` de escena (no usa `DontDestroyOnLoad`; verificado por grep). Al cambiar de escena se destruye el componente y su campo de instancia desaparece; además `OnDestroy` limpia `_instance` (`:105-114`). No queda cache de escena retenido. OK.
- **CookStationUI (`characterCache`)**: cache estático de `CharacterSO` (asset de `Resources`, no objeto de escena). `LoadCharacterCached` devuelve solo si `cached != null` (`:576`), y si el asset fue destruido/descargado vuelve a cargar (`:577-580`). No devuelve objeto destruido. OK.
- **CookStationUI (`mobilePrimaryButtonSprite`)**: campo de instancia; recarga si `== null` (`:968-970`). Se destruye con la UI. OK.

### 2.2. Ningún cache estático retiene objetos de una escena descargada

- `characterCache` es el único cache estático nuevo. Guarda `CharacterSO` cargados por `Resources.Load("Characters/"+id)` (assets), no instancias de escena. No retiene objetos de escena descargada. OK.
- `_cachedPedestrianSpawner` y `mobilePrimaryButtonSprite` no son estáticos. OK.

### 2.3. Sprites / recursos cacheados son los mismos que antes

- `LoadCharacterCached` carga exactamente `Resources.Load<CharacterSO>("Characters/"+id)` como antes (`:577`), solo envuelto en cache. Misma ruta/mismo tipo. OK.
- `PrimaryButtonSprite` carga exactamente `Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice")` (`:969`), misma ruta usada antes en línea (`:947` antes cargaba inline). El recurso existe en `Assets/_Projet/Resources/UI/Buttons/ui_button_primary_9slice.png`. OK.
- `OpenForAppliance` usa `RecipeManager.Instance.GetRecipeByID(entry.recipeID)` con fallback a `Resources.Load<RecipeSO>("Recipes/" + entry.recipeID)` (`:350-352` de `RecipeManager.cs` busca primero en `allRecipes` y luego hace el mismo `Resources.Load`). Mismo resultado funcional. OK.

### 2.4. Comportamiento visible no cambia

- Spawner: solo cambia la frecuencia de búsqueda (de cada vuelta a primera vez / tras destrucción). El criterio `== null continue` se mantiene (`:806`). OK.
- Retrato de cliente: mismo `CharacterSO`/portrait, solo evita cargas repetidas. OK.
- Sprite de botón primario en recetas móviles: mismo sprite. OK.
- Platos descongelándose en electrodoméstico: misma selección de `RecipeSO`; solo cambia la fuente preferida al catálogo del `RecipeManager` con fallback idéntico. OK.

### 2.5. Caso "objeto creado después de llenar el cache" (ej. estación comprada en modo construir)

- Los cambios no cachean listas de estaciones ni instancias de cocina construidas. No afectan el flujo de compra/colocación en modo construir. OK.
- V8 spawner: si no había spawner (cache vacío/null), cada vuelta vuelve a buscar y encontrará uno creado después. Si el cacheado se destruye, también vuelve a buscar. OK.
- `GetRecipeByID` consulta `allRecipes` del `RecipeManager` (catálogo vivo) antes del fallback a `Resources.Load`; no introduce un cache nuevo que bloquee recetas nuevas. OK.

---

## 3. Verificaciones adicionales

- `RecipeManager.GetRecipeByID` existe y tiene el fallback documentado (`Assets/_Projet/Scripts/Managers/RecipeManager.cs:347-351`). Confirmado.
- Los símbolos nuevos no aparecen en otros archivos de scripts fuera de los 3 del fix (grep). No hay cambios colaterales detectados.
- `FixCargasRuntimeEditModeTests.cs` usa reflexión privada, no usa `GetInstanceID`, declara variables y limpia estado estático en `TearDown` (`ClearCharacterCache`, destrucción de GOs creados, limpieza de `V8ConversationBubbleUI.Instance`). Compila en convención del proyecto (asmdef de editor / carpeta `Core/Editor`).
- La prueba de sprite primario depende de `UI/Buttons/ui_button_primary_9slice` en Resources; el asset existe, por lo que la asunción es consistente con el proyecto.

---

## 4. Hallazgos / acciones

- **Bugs claros en archivos editables por mí (V8ConversationCoordinator.cs / test)**: ninguno encontrado. **No se aplicaron cambios de código.**
- **Bugs claros en `CookStationUI.cs`**: ninguno encontrado en la revisión de lectura. No lo edité (Codex lo está editando).
- **Hallazgos en `AlbumUI.cs` / `KitchenStationView.cs` / pool de textos flotantes**: no revisados en profundidad funcional por código ajeno al diff de subq; el reporte de subq ya marcó `KitchenStationView` como mitigado (cache por clave) y los otros están reservados por la instrucción. Sin acción.

## 5. Pendientes (ya documentados por subq, no editables en esta tarea)

Se mantienen los pendientes del reporte original (todos fuera de mi alcance de edición): `CustomerController.cs` (FindObjects/Resources.Load por cliente), `WorkerController.cs:1380`, `WorkerProductionPlanner.cs:101`, `ApplianceWorkstation.cs` (Resources.Load/LoadAll), `AmbientCharacterSpawner.cs` (debug OnGUI), registro estático de walkers en `VicunaPedestrianSpawner.cs`, y pooling 1.3 estructural.

**Conclusión**: el fix revisado cumple el checklist pedido; no hay corrección mínima adicional clara que aplicar dentro de los archivos que tengo permitidos editar. La validación final de compilación/ejecución queda para Unity (usuario).