# FIX_PASS150 — Corrección de `InventarioDespensaEditModeTests`

## Diagnóstico
En la pasada 150 (`Reports/L4_12/pass150/fallas_detalle.txt`), las 7 pruebas de `VillaDelChef.EditorTests.InventarioDespensaEditModeTests` fallaron en `SetUp()` con `InvalidOperationException` al invocar por reflexión `PreservationManager.Awake()`, ya que `PreservationManager.Awake()` llama a `DontDestroyOnLoad(gameObject)`, operación no permitida en EditMode.

## Cambio aplicado
- **Archivo modificado**: `Assets/_Projet/Scripts/Core/Editor/InventarioDespensaEditModeTests.cs`
- En `SetUp()`:
  - Se eliminó `InvokeLifecycle(preservationManager, "Awake");`.
  - Se asignó `PreservationManager.Instance` mediante `EditModeStaticScope.InstanceField(typeof(PreservationManager)).SetValue(null, preservationManager)`.
  - Se agregó `InitializePreservationManager(preservationManager)` (apoyado en el helper `SetField`) para inicializar explícitamente por reflexión los campos y colecciones privadas requeridas (`checkTimer`, `activePerishableTimers`, `coldStorage`, `storedDishes`, `boundSaveManager`, `inventoryEventsBound`).
  - Se mantuvo `InvokeLifecycle(preservationManager, "OnEnable");` para enlazar eventos de guardado e inventario.
- No se modificó código de producción, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte, escenas ni fórmulas de economía.

## Verificación
- **Pendiente de ejecución en Unity**: No se ejecutó Unity ni el runner de pruebas EditMode (prohibido por instrucciones de la tarea).
- Revisión estática: Se verificó que `PreservationManager` no invoca `DontDestroyOnLoad` fuera de `Awake()`, y que `InventoryManager` no invoca `DontDestroyOnLoad`.
