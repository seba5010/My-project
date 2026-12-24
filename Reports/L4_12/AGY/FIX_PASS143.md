# FIX_PASS143 — Corrección de pruebas EditMode (`CadenaFrioEditModeTests` y `TiendaTelefonoEditModeTests`)

## Resumen
Se resolvieron las fallas reportadas en `Reports/L4_12/pass143/fallas_detalle.txt` para las dos clases asignadas, sin modificar `PreservationManager.cs`, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs` ni `PhoneShopService.cs`.

---

## 1. `CadenaFrioEditModeTests` (7 fallas en `SetUp`)
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/CadenaFrioEditModeTests.cs`
- **Causa raíz**: `SetUp()` invocaba `PreservationManager.Awake()` por reflexión (`InvokeLifecycle(preservation, "Awake")`), lo que ejecutaba `DontDestroyOnLoad(gameObject)` en EditMode y lanzaba `System.InvalidOperationException`.
- **Corrección**:
  - Se eliminó la invocación por reflexión de `PreservationManager.Awake()` en `SetUp()`.
  - Se agregó el helper `SetSingleton<T>(string propName, T value)` (reutilizado también por `ResetSingleton<T>`) para asignar `PreservationManager.Instance` directamente por reflexión, manteniendo intacto `PreservationManager.cs`.
  - Los demás campos de instancia de `PreservationManager` (`activePerishableTimers`, `coldStorage`, `storedDishes`, `checkTimer`, `spoiledFoodID`, etc.) ya cuentan con inicializadores de campo válidos.

---

## 2. `TiendaTelefonoEditModeTests` (2 fallas)
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/TiendaTelefonoEditModeTests.cs`

### 2.1 `SelectorCantidadUI_NoBajaDeUnoYNoCobraSiFaltaOro`
- **Causa raíz**: Los botones de cantidad (`-`, `5 un.`) ejecutan `ShowShop()`, lo que llama a `BeginScreen(...)` y reconstruye el contenido de `screenContent`, destruyendo el `SelectedProductCard` y su `QtyRow` anteriores. La prueba conservaba referencias a `qtyRow` y `content` previas al refresco y fallaba con `MissingReferenceException` sobre `UnityEngine.RectTransform`.
- **Corrección**: Tras `minusBtn.onClick.Invoke()` y tras `fiveBtn.onClick.Invoke()`, se vuelven a obtener `screenContent` (mediante `GetField<RectTransform>(phoneUI, "screenContent")`) y `SelectedProductCard/QtyRow` antes de buscar `PillBtn_5 un.` y `PillBtn_+ Al Carrito`.

### 2.2 `TodasCategoriasR11YContratosR27_PresentesYSinProductosHuerfanos`
- **Verificación en código de producción (`Assets/_Projet/Scripts/UI/PhoneUIController.cs`)**:
  - En `BuildUI()` (líneas 999 y 1010), `PhoneUIController` **sí agrega `RectMask2D`** tanto en `screenArea` como en `viewport` (el contenedor asignado a `contentScroll.viewport` del `ScrollRect`). No existe bug de producción.
- **Causa raíz en la prueba**: La prueba buscaba `phoneUI.GetComponentsInChildren<RectMask2D>(true)`, pero `PhoneUIController` construye su UI bajo el canvas raíz `PhoneCanvas_Root` (`phoneCanvas`), no como hijos del `GameObject` que aloja el componente `PhoneUIController`. Por ello la búsqueda devolvía 0.
- **Corrección**: Se actualizó la aserción para obtener `contentScroll` (`ScrollRect`) desde `phoneUI` por reflexión y verificar directamente `scroll.viewport.GetComponent<RectMask2D>() != null`.

---

## 3. Verificación (`precompila.py`)
Comando ejecutado: `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp`: `0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor`: `0 errores (171 archivos nuevos)`
- `Jugador-PC`: `0 errores (7 archivos nuevos)`
- `Jugador-Android`: `0 errores (7 archivos nuevos)`
