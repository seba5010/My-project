# FIX_CIUDAD_BLOQUEADA

## Cambios

Las rutas de código son relativas a `Assets/_Projet/Scripts/`.

| Archivo y línea | Resultado |
| --- | --- |
| `Save/SaveManager.cs:1230` | Al continuar una partida iniciada en Vicuña o una tienda, consulta `CityAccessConfig.IsCityAccessAllowed`. Si el acceso está cerrado, elige `02_Restaurant` incluso si falta la marca de prólogo completado. La consulta conserva los datos de la partida. |
| `NPC/ShopTransitionManager.cs:156`, `:284`, `:490` | El retorno interior se indica en memoria. Al entrar al restaurante se consume una vez, descarta un retorno pendiente obsoleto y usa `DefaultRestaurantInteriorSpawn` (0, 3, 0). Se conserva la posición exterior guardada. El reinicio para pruebas limpia la señal. |
| `NPC/ShopTransitionManager.cs:321`, `:336` | Comprueba disponibilidad y acceso. Muestra el aviso configurado con texto flotante o un aviso temporal cuando la tienda suspende los demás canvas. |
| `NPC/ShopTransitionManager.cs:365`, `:409`, `:436` | Protege la entrada a tienda, el regreso desde tienda hacia la ciudad y la salida directa del restaurante antes de modificar el estado o cargar escenas. Se permite volver al restaurante. |
| `NPC/RestaurantExitDoorTrigger.cs:118`, `:127`, `:144` | Conserva la prioridad del tutorial y el bloqueo previo a guardar o retirar clientes. Añade un aviso si falta el gestor de textos flotantes y corrige la tilde de «Próximamente». |

Con acceso abierto y prólogo completo se mantiene el destino anterior. Vicuña se reanuda si la escena está disponible. Una partida guardada en tienda vuelve al restaurante sin forzar la posición de la puerta.

## Verificación

- `Core/Editor/CiudadBloqueadaEditModeTests.cs:78`, `:103`, `:116` añade ocho casos sobre retorno, conservación de datos, acceso abierto y transiciones directas. El desmontaje en `:56` llama a `ClearOverrideForTests` y restaura el estado de prueba.
- Se revisaron con búsqueda de código y se recompilaron las suites EditMode de AndroidSoloRestaurante, SceneSplitR1, LanzSoloRestaurante, SceneCycleAuditD20 y PrologoMejoras.
- Roslyn con SDK .NET 10.0.401 generó `Temp/FixCiudadRoslyn/Assembly-CSharp.dll` (386 fuentes, 0 errores, 75 advertencias) y `Assembly-CSharp-Editor.dll` (344 fuentes, 0 errores, 0 advertencias). Ninguna advertencia señaló los archivos modificados.
- Por instrucción del usuario no se ejecutó Unity. Quedan sin verificación en ejecución las pruebas EditMode, la posición del jugador y la presentación de los avisos.
