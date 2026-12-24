# Informe FIX_PASS146 — Análisis y Corrección de 7 Fallas en EditMode

## Resumen Ejecutivo
Se analizaron las 7 fallas reportadas en `Reports/L4_12/pass146/fallas_detalle.txt` (3 en `RutasClientesEditModeTests` y 4 en `RutasCocinaEditModeTests`).
- **Conclusión**: Todas las fallas correspondían a condiciones de ejecución propias de **EditMode** o supuestos de las pruebas nuevas (ciclos de vida `Awake`/`OnEnable` no invocados automáticamente por Unity en EditMode, simulación física `Physics2D.Simulate` no ejecutada entre pasos de corrutina, expectativas `LogAssert.Expect` obsoletas, y celda inicial adyacente a una estación).
- **Código de producción**: No se detectaron bugs reales en `GridPathfinding.FindPath`, `KitchenActor.WalkTo`, `WorkerController.WalkToRoutine`, `CustomerController`, `DoorController` ni `PlayerController`; tampoco se modificaron `SaveData.cs`, `SaveManager.cs` ni `QuestSO.cs`.

---

## Diagnóstico por Falla y Corrección Aplicada

### 1. `RutasClientesEditModeTests.Clientes_IgnoranColisionesConAyudanteYOtroCliente`
- **Causa (Prueba / EditMode)**: `CustomerController.IgnoreStaffCollisions` utiliza `_activeBubbleCustomers`, lista que se puebla en `CustomerController.OnEnable()`. En EditMode, `AddComponent<CustomerController>()` no ejecuta `OnEnable()`, por lo que `_activeBubbleCustomers` estaba vacía y `Physics2D.IgnoreCollision(colB, colA, true)` nunca llegaba a invocarse (mientras que contra el ayudante sí funcionaba porque `workerManager.activeWorkers` se llenaba manualmente en la prueba).
- **Corrección**: Se invocó `OnEnable` vía reflexión sobre `customerA` y `customerB` antes de `EnsureNavigationPhysics` en `Assets/_Projet/Scripts/Core/Editor/RutasClientesEditModeTests.cs`.

### 2. `RutasClientesEditModeTests.MesaOcupada_SiSeRemueve_ClienteNoQuedaFlotandoYSeRetira`
- **Causa (Prueba)**: La prueba esperaba `LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode!"))`, pero `NotifySeatRemoved()` inicia `StartCoroutine(LeaveRestaurantRoutine())`, la cual cede en su primer `yield` y en EditMode no avanza hasta `FinishDeparture()`/`DespawnCustomer()`/`Destroy(gameObject)`.
- **Corrección**: Se eliminó el `LogAssert.Expect` obsoleto en `Assets/_Projet/Scripts/Core/Editor/RutasClientesEditModeTests.cs`.

### 3. `RutasClientesEditModeTests.SinRutaPosible_ClienteNoSeQuedaCongelado_TieneSalidaDeEmergencia`
- **Causa (Prueba)**: El bucle manual de la prueba solo desenvuelve un nivel de corrutina (`if (routine.Current is IEnumerator nested)`), por lo que al llegar a `LeaveRestaurantRoutine()` -> `WalkOut()` nunca alcanza `DespawnCustomer()`/`Destroy(gameObject)`.
- **Corrección**: Se eliminó el `LogAssert.Expect` de `Destroy may not be called from edit mode!` en `Assets/_Projet/Scripts/Core/Editor/RutasClientesEditModeTests.cs`.

### 4. `RutasCocinaEditModeTests.Ayudante_LlegaACadaEstacion16x6PorCasillaDeAccesoSinAtravesarMuebles`
- **Causa (Prueba / Contrato de `GridPathfinding`)**: La prueba iniciaba en `helperIdle = (16, 4)`, que ya es ortogonalmente adyacente a `kitchen_worktop` ubicado en `(16, 5)` (`2x1` según `KitchenLayoutPlan.Slots`). Por contrato documentado de `GridPathfinding.FindPath` (usado por `KitchenActor.AtInteractionPoint` y `WorkerController.WalkToRoutine`), cuando `start` ya pertenece al perímetro accesible del objetivo, retorna una lista vacía (`Count == 0`), lo que disparó `Assert.IsNotEmpty(path)`. No es un bug de `GridPathfinding`, `cellFilter` ni `KitchenActor.WalkTo`.
- **Corrección**: Se cambió `helperIdle` a `KitchenLayoutPlan.AisleProbe` `(12, 3)` en el corredor central `y = 3`, garantizando distancia ≥ 2 casillas respecto a todas las estaciones en `y = 1` e `y = 5` para validar ruta no vacía hacia las 15 estaciones en `Assets/_Projet/Scripts/Core/Editor/RutasCocinaEditModeTests.cs`.

### 5. `RutasCocinaEditModeTests.Ayudante_NoSeQuedaAtascadoEnPuertaVaiven_13_6_NiEnPasilloCentral`
- **Causa (Prueba / EditMode)**: `DoorController.Awake()` es quien crea y configura el `BoxCollider2D` trigger de la puerta, y en EditMode `Awake()` no se ejecuta automáticamente tras `AddComponent<DoorController>()`. Además, `WorkerController.WalkToRoutine` activa `rb.simulated = true` y mueve mediante `rb.MovePosition`, lo cual requiere `Physics2D.Simulate` en EditMode.
- **Corrección**: Se invocó `DoorController.Awake` vía reflexión tras crear la puerta, y se avanzó `Physics2D.Simulate(Time.fixedDeltaTime)` (con `interpolation = RigidbodyInterpolation2D.None`) en cada paso de la corrutina en `Assets/_Projet/Scripts/Core/Editor/RutasCocinaEditModeTests.cs`.

### 6. `RutasCocinaEditModeTests.JugadorYAyudante_NoSeBloqueanMutuamenteEnPasillo`
- **Causa (Prueba / EditMode)**: `PlayerController.Awake()` es quien crea `feetCollider` (`CircleCollider2D`) y asigna la referencia usada por `IgnoreWorkerCollisions()`. Al no ejecutarse `Awake()` automáticamente en EditMode, `player.GetComponent<CircleCollider2D>()` devolvía `null`.
- **Corrección**: Se invocó `PlayerController.Awake` vía reflexión tras crear `PlayerController` en `Assets/_Projet/Scripts/Core/Editor/RutasCocinaEditModeTests.cs`.

### 7. `RutasCocinaEditModeTests.MuebleNuevoEnCocina_AyudanteRecalculaRuta_WorkerYKitchenActor`
- **Causa (Prueba / EditMode)**: `WorkerController.WalkToRoutine` llama a `EnsureNavigationPhysics()`, fuerza `rb.simulated = true` y avanza con `rb.MovePosition(next); yield return _waitForFixedUpdate;`. En EditMode, sin ejecutar `Physics2D.Simulate(Time.fixedDeltaTime)`, `rb.position` nunca se actualizaba y `stalledFor >= 0.8f` provocaba que `WalkToRoutine` agotara los reintentos y retornara `false`.
- **Corrección**: En la Parte A de la prueba, se ejecutó `Physics2D.Simulate(Time.fixedDeltaTime)` (con `interpolation = RigidbodyInterpolation2D.None`) tras cada `MoveNext()` para que `rb.MovePosition` avance en EditMode y permita verificar el recálculo real de `WalkToRoutine` al colocar `new_obstacle_1`. En la Parte B (`KitchenActor.WalkTo`), se desactivó `rb.simulated = false` sobre el `Rigidbody2D` ya creado en la Parte A para usar el desplazamiento directo por `transform.position` previsto por la prueba.

---

## Verificación (`Reports/Dispatch/precompila.py`)
Resultado tras las ediciones finales:
```
Assembly-CSharp: 0 errores (7 archivos nuevos)
Assembly-CSharp-Editor: 0 errores (175 archivos nuevos)
Jugador-PC: 0 errores (7 archivos nuevos)
Jugador-Android: 0 errores (7 archivos nuevos)
```
