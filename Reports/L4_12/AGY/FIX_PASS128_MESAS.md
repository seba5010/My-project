# FIX_PASS128_MESAS — Corrección de prueba MesasGruposEditModeTests

## Falla observada (pasada 128)
`VillaDelChef.EditorTests.MesasGruposEditModeTests.LimiteClientes_Nivel1y2_CuentaIntegrantesDeGrupo`
Error: `ProgressionManager.currentXP no existe` (vía `SetInstance`, que resuelve el campo con `GetField` y falla con `Assert.IsNotNull`).

## Verificación en código de producción
- `Assets/_Projet/Scripts/Progression/ProgressionManager.cs`:
  - Campos privados serializados reales: `currentLevel` (línea 14) y `currentExperience` (línea 15).
  - Propiedades públicas: `CurrentLevel` (línea 19) y `CurrentExperience` (línea 20).
  - No existe ningún campo ni propiedad `currentXP`. El fallo era un nombre de miembro incorrecto en la prueba (no un falso positivo de producción).
- `Assets/_Projet/Scripts/Economy/EconomyManager.cs`: no almacena el nivel del restaurante; su método `AddExperience` delega en `ProgressionManager.Instance.AddExperience` (línea 365-368). El nivel efectivo que consumen los límites de clientes se lee de `ProgressionManager.Instance.CurrentLevel` (campo `currentLevel`), tal como hace `CustomerManager.SpawnLimit` (líneas 677-685) y confirman pruebas canónicas existentes (`AperturaDiaEditModeTests.cs` líneas 337/356/359, `QaGruposClientesEditModeTests.cs`, `RevGruposEditModeTests.cs`).
- `CustomerManager` (líneas 677-693): `SpawnLimit` es propiedad privada y devuelve `2` si `CurrentLevel <= 2`; `CanAdmitCustomers(int)` es método privado y compara contra `SpawnLimit - ActiveCustomerCount`. `ActiveCustomerCount` cuenta clientes activos en `activeCustomers`.

## Cambio realizado
Único archivo de código editado: `Assets/_Projet/Scripts/Core/Editor/MesasGruposEditModeTests.cs`, método `LimiteClientes_Nivel1y2_CuentaIntegrantesDeGrupo`:
1. Se añadieron aserciones explícitas de existencia de los campos reales `currentLevel` y `currentExperience` en `ProgressionManager` antes de fijarlos (nombre exacto verificado contra producción).
2. Se reemplazó el miembro inexistente `currentXP` por `currentExperience` = 0.
3. Se fijan y verifican ambos niveles que exige el nombre de la prueba: nivel 1 (`currentLevel = 1`) y nivel 2 (`currentLevel = 2`), comprobando en cada uno `ActiveCustomerCount == 2`, `SpawnLimit == 2` y `CanAdmitCustomers(1) == false`.
4. No se añadieron bucles `while` ni esperas; no se tocaron `QuestSO.cs`, `SaveData.cs`, producción, escenas ni arte. No se ejecutó Unity ni Git.

## Pendientes / notas
- No se verificó en ejecución de Unity (prohibido en esta tarea); queda para la próxima pasada del runner.
- Las otras dos fallas de la pasada 128 (`SaveMigrationEditModeTests.Quit_KeepsManagerAvailableDuringFinalSync` y `SegundoPlanoEditModeTests.SaveManager_PauseAndFocusLost_SavesOnce`) pertenecen a otros archivos y no se tocaron por estar fuera del alcance asignado.
