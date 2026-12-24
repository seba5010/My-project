# Informe FIX_R34_MILAGROS

## Resumen
Se corrigieron las 5 invocaciones directas (`?.Invoke`) de eventos estáticos en `Assets/_Projet/Scripts/Managers/MiracleManager.cs` para cumplir con la regla R34 (aislamiento de excepciones por suscriptor mediante `GameEvents.SafeInvokeAction`), manteniendo intactas las firmas públicas de los eventos.

## Cambios realizados

### 1. `Assets/_Projet/Scripts/Managers/MiracleManager.cs`
Se reemplazaron las invocaciones directas por `GameEvents.SafeInvokeAction<T>(Action<T> evt, T arg, string name)` (sobrecarga genérica `internal static` ya existente en `VillaDelChef.Core.GameEvents`):

- **Línea 316 (`TryUnlockMiracle`)**: `OnMiraclePointsChanged?.Invoke(currentMiraclePoints)` -> `GameEvents.SafeInvokeAction(OnMiraclePointsChanged, currentMiraclePoints, nameof(OnMiraclePointsChanged))`
- **Línea 342 (`EvaluateFeatUnlocks`)**: `OnMiracleUnlocked?.Invoke(miracle)` -> `GameEvents.SafeInvokeAction(OnMiracleUnlocked, miracle, nameof(OnMiracleUnlocked))`
- **Línea 372 (`AddMiraclePoints`)**: `OnMiraclePointsChanged?.Invoke(currentMiraclePoints)` -> `GameEvents.SafeInvokeAction(OnMiraclePointsChanged, currentMiraclePoints, nameof(OnMiraclePointsChanged))`
- **Línea 440 (`EquipMiracle`)**: `OnMiracleEquipped?.Invoke(miracle)` -> `GameEvents.SafeInvokeAction(OnMiracleEquipped, miracle, nameof(OnMiracleEquipped))`
- **Línea 450 (`UnequipMiracle`)**: `OnMiracleUnequipped?.Invoke(prevMiracle)` -> `GameEvents.SafeInvokeAction(OnMiracleUnequipped, prevMiracle, nameof(OnMiracleUnequipped))`

### 2. `Assets/_Projet/Scripts/Core/Editor/MilagrosR34EditModeTests.cs`
Se creó la suite EditMode `MilagrosR34EditModeTests` con 5 pruebas que ejercitan cada uno de los 5 puntos de emisión por su camino de producción:
- `OnMiraclePointsChanged_AddMiraclePoints_IsolatesSubscriberException`
- `OnMiraclePointsChanged_TryUnlockMiracle_IsolatesSubscriberException`
- `OnMiracleUnlocked_EvaluateFeatUnlocks_IsolatesSubscriberException`
- `OnMiracleEquipped_EquipMiracle_IsolatesSubscriberException`
- `OnMiracleUnequipped_UnequipMiracle_IsolatesSubscriberException`

Cada prueba suscribe un primer manejador que lanza `InvalidOperationException` y un segundo manejador normal, valida el warning registrado por `GameEvents` mediante `LogAssert.Expect(LogType.Warning, ...)` y verifica que el segundo manejador se ejecute con el argumento esperado. En `[TearDown]` se limpian todas las suscripciones dentro de un bloque `try/finally`, no se invoca `Awake()`, y el acceso al campo estático privado `_instance` de `SaveManager` se realiza por reflexión.

## Verificación
- **No ejecutada en Unity / terminal** por restricción explícita de la tarea (sin ejecución de Unity ni comandos de terminal). Los archivos fueron verificados mediante lectura directa tras su edición/creación.
