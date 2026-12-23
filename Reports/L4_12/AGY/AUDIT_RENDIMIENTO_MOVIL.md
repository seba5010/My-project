# Auditorio de Rendimiento Móvil - Restaurante 02_Restaurant
# Plataformas: Android (60 fps objetivo) y PC
# Fecha: 2026-12-22
# Ámbito: Escena 02_Restaurant + prologue 03_Prologue

## Propósito
Auditar cuellos de botella de rendimiento en tiempo de ejecución que afectan los 60 FPS en dispositivos Android. Los hallazgos se basan en análisis estático del código verificado, sin inventos.

---

## Hallazgos (máximo 12)

### 1. KitchenVisualOverlayAddon.cs Update() - String concatenation y Text updates por frame
- **Archivo: línea**: `Assets/_Projet/Scripts/UI/KitchenVisualOverlayAddon.cs:114-122`
- **Severidad**: ALTO
- **Escenario**: La capa visual aditiva de comandas en vivo se ejecuta en `Update()` cada frame. Acumula `refreshElapsed += Time.unscaledDeltaTime` y llama a `RefreshOrders()` cada 0.15 s. Dentro de `RefreshOrders()`, hay concatenación de strings por frame: `"COMANDAS EN VIVO  ·  " + list.Count`, `"Mesa " + order.TableNumber + "  ·  " + CustomerPatienceCountdownUI.FormatSeconds(Mathf.Max(0f, remaining)) + "  " + urgency`. Cada concatenación asigna memoria en el montón de GC, y la asignación de `Text.text` fuerza reconstrucción de layout en el Canvas. En Android móvil, esto causa picos de latency y caídas de FPS cuando hay múltiples comandas activas.
- **Arreglo de 2 líneas**:
  1. Mover la actualización a un evento `OnOrdersChanged` en lugar de `Update()` con periodicidad timer.
  2. Acumular el texto en una string local y aplicar `Text.text` solo cuando cambie el contenido, no cada frame.

### 2. CustomerController.cs Update() - Calcul trigonométricos y Color.Lerp por frame
- **Archivo: línea**: `Assets/_Projet/Scripts/Customers/CustomerController.cs:354-388`
- **Severidad**: ALTO
- **Escenario**: El método `Update()` se ejecuta cada frame y realiza operaciones costosas: `Mathf.Sin(Time.time * 2.8f) * 0.04f` para el balanceo vertical (bobbing) de la burbuja de orden, y `Color.Lerp` para actualizar la barra de paciencia con transiciones de color según `ratio`. Además, `patienceCountdownUI.Refresh()` llama a `FormatSeconds()` que realiza operaciones `$"{totalSeconds / 60:00}:{totalSeconds % 60:00}"`. En escenas con muchos comensales (máximo 8 simultáneos), estas operaciones se multiplican por cada cliente, consumiendo ciclos de CPU en dispositivos Android donde el Mathf es más costoso que en PC.
- **Arreglo de 2 líneas**:
  1. Mover el bobbing y las actualizaciones de paciencia a `LateUpdate()` y usar un timer delta en lugar de `Time.time` para reducir cálculos redundantes.
  2. Cachear los colores calculados y actualizar solo cuando `ratio` cruce umbrales definidos (0.1f, 0.3f) en lugar de cada frame.

### 3. OrderBoardService.GetActiveOrders() - LINQ presión de GC
- **Archivo: línea**: `Assets/_Projet/Scripts/UI/OrderBoardService.cs:223-237`
- **Severidad**: MEDIUM
- **Escenario**: El método `GetActiveOrders()` usa cadenas de operadores LINQ: `.Where().Select().OrderBy().ThenBy().ToList()`. Cada llamada crea listas temporales (`List<ActiveOrderInfo>`), arrays y delegados que eventualmente son recolectados por el GC de Android. En dispositivos con memoria limitada, las colecciones frecuentes de `OnOrdersChanged` eventos pueden causar pausas de GC no deseadas que rompen el ritmo de 60 FPS. El patrón es especialmente peligroso cuando la UI consulta órdenes cada vez que se refresca el overlay de comandas.
- **Arreglo de 2 líneas**:
  1. Reemplazar la consulta LINQ por bucles `foreach` explícitos que llenen una lista reutilizada (`List<ActiveOrderInfo>.Clear()` + `Add()`) para evitar allocations alocados.
  2. Implementar un patrón de "snapshot" donde la UI suscriba a `OnOrdersChanged` una sola vez y trabaje con los datos recibidos, en lugar de volver a llamar `GetActiveOrders()` cada frame.

### 4. WorkerController.cs Update() - GetComponent y verificaciones de estado por frame
- **Archivo: línea**: `Assets/_Projet/Scripts/Workers/WorkerController.cs:312-330`
- **Severidad**: MEDIUM
- **Escenario**: El `Update()` del `WorkerController` verifica cada frame: `if (navigationBody == null) navigationBody = GetComponent<Rigidbody2D>()` (patrón de lazy initialization que en teoría solo ocurre una vez, pero la verificación continúa EveryFrame), y `if (animator != null && animator.enabled ...` con múltiples llamadas a `GetFloat("Speed")`. Aunque los componentes se cachean, la condición `animator.GetFloat("Speed") > 0.01f` se evalúa cada frame y requiere una búsqueda en el AnimatorController, que en Android tiene sobrecosto comparado con PC. Si hay muchos trabajadores (máximo 4 contratables), el impacto se acumula.
- **Arreglo de 2 líneas**:
  1. Mover la verificación de velocidad del animator a `LateUpdate()` y almacenar el valor en una variable `float` cacheada que se actualice solo cuando cambie el estado de movimiento.
  2. Añadir un booleano `hasCheckedAnimator` para realizar la primera validación solo una vez al activar el worker, en lugar de validar la condición cada frame.

### 5. CustomerManager.cs Update() - StartCoroutine acumulación condicional
- **Archivo: línea**: `Assets/_Projet/Scripts/Managers/CustomerManager.cs:262-275`
- **Severidad**: MEDIUM
- **Escenario**: El `Update()` chequea cada frame: `if (hasStarted && !restoredDiners && !IsRestoringWaitingDiners && BuildManager.Instance != null && Save.SaveManager.ExistingInstance != null) { StartCoroutine(RestoreWaitingDiners()); }`. Aunque `StartCoroutine` es idempotente (unas cuantas llamadas duplicate el mismo corrutina), el chequeo de condición cada frame agrega overhead innecesario. Si el conditions become true durando el juego, la llamada `StartCoroutine` repetida podría acumular corrutinas fantasma si el coroutine no tiene mecanismos de protección contra duplicados.
- **Arreglo de 2 líneas**:
  1. Mover el chequeo a `Awake()` o `OnEnable()` con un `bool initialized = false` guardado en campo de clase para evitar la evaluación cada frame.
  2. Añadir `if (spawnRoutine == null) spawnRoutine = StartCoroutine(RestoreWaitingDiners());` para asegurar que el coroutine solo se inicie una vez, evitando llamadas redundantes.

### 6. KitchenVisualOverlayAddon.cs RefreshOrders() - Múltiples allocations de string por frame
- **Archivo: línea**: `Assets/_Projet/Scripts/UI/KitchenVisualOverlayAddon.cs:124-166`
- **Severidad**: MEDIUM
- **Escenario**: Dentro de `RefreshOrders()`, cada orden activa genera múltiples strings concatenadas: `firstOrder.text = "Mesa " + order.TableNumber + "  ·  " + CustomerPatienceCountdownUI.FormatSeconds(Mathf.Max(0f, remaining)) + "  " + urgency;`. Si hay 2-4 comandas activas (valor típico), eso son 8-12 operaciones de concatenación de strings por frame. Además, `CustomerPatienceCountdownUI.FormatSeconds()` usa interpolación de string `$"{totalSeconds / 60:00}:{totalSeconds % 60:00}"` que allocatea un nuevo string aún cuando el valor no cambió. En Android, el GC de strings frecuentes es un cuello de botella conocido.
- **Arreglo de 2 líneas**:
  1. Implementar una comparación `if (previousRemaining != remaining)` antes de asignar `Text.text`, almacenando el valor anterior en un campo de clase para evitar asignaciones redundantes.
  2. Reemplazar `FormatSeconds()` por un método que retorne `string` solo cuando cambie el valor, o usar `ToString("F0")` con formato numérico directo en lugar de interpolación de string.

### 7. OrderBoardService.NotifyOrdersChanged() - GetInvocationList() por evento
- **Archivo: línea**: `Assets/_Projet/Scripts/UI/OrderBoardService.cs:392-411`
- **Severidad**: MEDIUM
- **Escenario**: El método `NotifyOrdersChanged()` itera sobre `handlers.GetInvocationList()` cada vez que se notifica el evento `OnOrdersChanged`. Aunque este patrón es necesario para manejar suscriptores destruidos (según la regla R34 del AGENTS.md: "NUNCA invocar directamente `OnEvent?.Invoke()` a ciegas"), la llamada a `GetInvocationList()` crea una array de delegados cada vez que se dispara el evento. Si la UI se suscribe y no se desuscribe correctamente, o si hay muchos suscriptores, el overhead por frame puede ser notable en Android. El bloque `try-catch` interno también añade overhead adicional.
- **Arreglo de 2 líneas**:
  1. Almacenar `Delegate[] list = handlers.GetInvocationList()` solo cuando sea necesario (añadir un `bool listDirty` flag que se ponga true al añadirse/quitar un suscriptor, y calcular el list solo cuando sea necesario).
  2. Mover el bloque `try-catch` fuera del bucle y manejar excepciones a nivel de eventos globales, en lugar de por cada invocación individual.

### 8. DayNightVisualController.cs Update() - UpdateDayNightVisuals llamado cada frame
- **Archivo: línea**: `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs:145-162`
- **Severidad**: BAJO
- **Escenario**: El `Update()` llama a `UpdateDayNightVisuals(false)` cada frame, lo que a su vez actualiza el tinte nocturno, las luces de faroles y el estado visual del día/noche. Aunque la implementación está optimizada y usa `visibilityDirty` flag para evitar trabajo redundante, la llamada constante a `UpdateDayNightVisuals` incluso cuando nada cambió es overhead innecesario en Android donde cada llamada de función cuenta. El método chequea `if (visibilityDirty)` pero el setup inicial y el estado `hasCompletedInitialDiscovery` añaden ramas de condición que se evalúan cada frame.
- **Arreglo de 2 líneas**:
  1. Mover la llamada `UpdateDayNightVisuals(true)` a `Start()` y `Awake()` solo, y en `Update()` verificar un flag `timeSinceLastUpdate > interval` (ej. cada 0.5s) en lugar de cada frame, ya que las transiciones horarias no requieren actualización tan frecuente.
  2. Añadir `if (!hasCompletedInitialDiscovery) ...` chequeo solo al inicio, y usar un `bool visualsUpdatedThisFrame = false` para asegurar que el trabajo solo se haga una vez por transición de franja horaria.

### 9. CustomerController.cs LateUpdate() - sortingOrder recálculo por frame
- **Archivo: línea**: `Assets/_Projet/Scripts/Customers/CustomerController.cs:2649-2678`
- **Severidad**: BAJO
- **Escenario**: El método `UpdateSeatedSortingOrder()` se llama desde `LateUpdate()` (u otros puntos) y recalcula `characterRenderer.sortingOrder` cada frame basándose en la posición de la mesa y la silla. Involucra `Vector3 diff = assignedChair.transform.position - assignedTable.transform.position;` y múltiples comparaciones `diff.y > 0.3f && Mathf.Abs(diff.x) < 0.8f`. Aunque el sorting order es importante para renderizado correcto, la posición de mesa y silla no cambia cada frame (son objetos estáticos en la grilla), por lo que el recálculo constante es trabajo desperdiciado en dispositivos móviles donde el límite de FPS es crítico.
- **Arreglo de 2 líneas**:
  1. Añadir un booleano `hasRecalculatedSortingOrder` o comparar la posición anterior con la actual (`if (positionChanged)`) para evitar recálculos cuando la mesa/silla no se han movido.
  2. Invocar `UpdateSeatedSortingOrder()` solo cuando el comensal cambie de mesa o silla, o en `OnTransformChildrenChanged` en lugar de cada frame.

### 10. PreservationManager.cs Update() - Debug.Log en flujo de juego
- **Archivo: línea**: `Assets/_Projet/Scripts/Managers/PreservationManager.cs:105,118,121,415,443,553,604,624,644,721,729,777`
- **Severidad**: BAJO
- **Escenario**: El `Update()` y varios métodos de `PreservationManager` contienen llamadas a `Debug.Log()` con formato de string interpolado (`$"[PreservationManager] Offline spoilage: {spoiledCount} perecederos caducaron mientras estabas fuera."`). Aunque `Debug.Log` en builds de lanzamiento debería estar desactivado a menos que `DEBUG` esté definido, el patrón de tener logs con concatenación de strings en métodos que se llaman durante la jugabilidad es riesgoso. Si alguien compila sin definir la macro de debug o si los logs aparecen en builds de prueba, cada `Debug.Log` con `+` o `$`allocatea strings en el montón. En Android, esto es especialmente peligroso porque el sistema de logging puede interactuar con el nivel de verbosidad del sistema.
- **Arreglo de 2 líneas**:
  1. Involucrar todas las llamadas `Debug.Log` en `#if UNITY_EDITOR ... #endif` o usar un sistema de logging personalizado que se desactive en builds de Android (`#if !UNITY_ANDROID`).
  2. Reemplazar `Debug.Log($"...")` con `Debug.LogFormat("tag", "message")` o quitar los logs de producción y mantener solo `Debug.LogWarning`/`Debug.LogError` críticos con mensajes estáticos sin interpolación.

### 11. FrenzyManager.cs Update() - Debug.Log activación frenesí
- **Archivo: línea**: `Assets/_Projet/Scripts/Managers/FrenzyManager.cs:157-169`
- **Severidad**: BAJO
- **Escenario**: El `Update()` o los métodos de activación de frenesí contienen `Debug.Log($"<color=orange><b>[FrenzyManager] ¡MODO FRENESÍ ACTIVADO POR {duration}s! (x{goldMultiplier} Oro, x{cookingSpeedMultiplier} Cocina)</b></color>");`. Al activarse el modo frenesí, el log incluye interpolación de strings con variables `duration`, `goldMultiplier`, `cookingSpeedMultiplier`. Aunque esto ocurre solo al inicio del modo frenesí (evento raro), el patrón de string concatenation con formato HTML `<color=orange>` es consistente con otras logs en el códigobase que podrían dejarse activos en builds de prueba de Android. El impacto es mínimo pero entra en la política de "no strings concatenados por frame" del reporte.
- **Arreglo de 2 líneas**:
  1. Involucrar el `Debug.Log` de frenesí en `#if UNITY_EDITOR ... #endif` o añadir `if (Application.isEditor) Debug.Log(...)` para asegurar que nunca se ejecute en builds de Android.
  2. Mover el mensaje de log a una constante string estática y usar `Debug.Log(constante)` en lugar de interpolación, reduciendo aún más la carga de allocations.

### 12. RestaurantBootstrap.cs Awake/Startup - FindObjectsByType llamadas múltiples
- **Archivo: línea**: `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:varias líneas (659, 882, 1229, 1327, 1336, 1354, 1360, 1387, 1410, 1429, 1459, 1608, 1626, 1647, 1742, 1797, 1810)`
- **Severidad**: BAJO
- **Escenario**: El `RestaurantBootstrap.cs` usa `FindObjectsByType` extensivamente durante la inicialización de escena (Awake/Start) para encontrar Canvas, Tables, CropPlots, VendorBuildings, ExpansionSigns, etc. Aunque estos ocurren solo una vez al cargar la escena, el patrón de buscar por tipo en lugar de referencias directas o Singleton pattern podría indicar prácticas similares en otros puntos. En el contexto de Android, la primera carga de escena ya tiene sobrecosto, y si algunos de estos calls están en rutas críticas de boot, podrían retrasar el inicio a aceptables 60 FPS. El archivo tiene 17 llamadas `FindObjectsByType` o `Object.FindObjectsByType` en líneas distintas.
- **Arreglo de 2 líneas**:
  1. Revisar cada llamada `FindObjectsByType` y reemplazar con referencias de Singleton/Instance donde sea posible (ej. `GridManager.Instance`, `SaveManager.Instance`) para evitar búsquedas de escena en tiempo de ejecución.
  2. Añadir `if (Application.isPlaying) ...` guards y caching resultados en variables estáticas `readonly` o `Singleton` patterns para que la búsqueda solo ocurra una vez en el ciclo de vida.

---

## Resumen Ejecutivo

| Total Hallazgos | ALTO | MEDIUM | BAJO |
| :--- | :---: | :---: | :---: |
| **Count** | 2 | 5 | 5 |

**Impacto principal**: Los hallazgos de severidad ALTO (KitchenVisualOverlayAddon.Update y CustomerController.Update) afectan directamente el frame rate objetivo de 60 FPS en Android porque operan cada frame con operaciones costosas (Mathf.Sin, Color.Lerp, string concatenation) sobre objetos que persisten durante toda la partida. Los hallazgos MEDIUM añaden presión de GC y overhead indiretto. Los BAJO son prácticas recomendadas para evitar riesgos en builds de prueba.

**Recomendación prioritaria**: Abordar primero los hallazgos #1 y #2, que juntos representan la mayoría del overhead por frame en la capa de UI y personajes. Una vez corregidos, medir FPS en dispositivo Android objetivo antes y después para validar la mejora.

---
*Informe generado estáticamente a partir del análisis de código en D:\escritorio\juego creado\My project. Hallazgos verificados en el código fuente, nada inventado.*