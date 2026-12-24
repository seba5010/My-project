# Villa del Chef · RENDIMIENTO_GC_ANDROID

Revisión estática de 02_Restaurant para Android. El objetivo de 60 FPS deja unos 16,67 ms por cuadro. Sin ejecutar Unity ni medir en dispositivo, quedan pendientes los tiempos de cuadro y los bytes asignados.

## Cambios

Rutas relativas a `Assets/_Projet/Scripts/`. Las líneas corresponden al árbol de trabajo al terminar.

| Archivo y líneas | Motivo y comportamiento conservado |
|---|---|
| Utilities/GridPathfinding.cs:116,139–140,171–188 | A* reutiliza una lista local con capacidad para cuatro vecinos durante cada búsqueda. Evita la lista, su almacenamiento y el arreglo de direcciones por nodo expandido. Conserva el orden norte, este, sur, oeste. |
| Utilities/GridPathfinding.cs:143–161 | El diccionario ya indica si el nodo se descubrió. Tras descartar los cerrados, todo nodo conocido sigue abierto. Se evitan búsquedas lineales con Contains sin cambiar costos, mejoras de ruta ni orden de inserción. |
| Utilities/GridPathfinding.cs:255–256,268,286 | Se llena directamente el resultado para una celda libre y se reutilizan las direcciones para recorrer el perímetro bloqueado. Cada llamada devuelve su propia lista. |
| UI/OrderBoardUI.cs:75–76,631–638 | Se formatea el contador de ayudantes al cambiar la cantidad. Se conserva la comparación con el texto visible porque el estado vacío también escribe ahí. |
| UI/OrderBoardUI.cs:696–697,798–804 | Se comparan nombre y política antes de interpolarlos en cada refresco de 0,25 s. Detecta cambios en la misma política. |
| UI/OrderBoardUI.cs:702,826–833 | Se compara el motivo y su contexto antes de construir el mensaje detallado. Un cambio de mesa actualiza el texto aunque el motivo sea el mismo. |
| Customers/CustomerController.cs:35–38,1490,1529,1644,3317 | Reutiliza esperas fijas de 0,2, 0,5, 2 y 0,3 segundos. |
| Workers/WorkerController.cs:35–37,1287,1560,1773 | Reutiliza esperas de 1, 0,8 y 0,3 segundos. La limpieza mantiene su duración variable. |
| Cooking/KitchenActor.cs:21–22,195,244,479,528 | Las dos secuencias comparten instrucciones de espera de 0,45 y 0,35 segundos. Se conserva cada punto de suspensión y el tiempo escalado. |

## Alcance de la revisión

Se buscaron patrones de asignación y consultas en Update, LateUpdate, FixedUpdate y corrutinas. Se conservaron las cachés previas de CustomerController, TouchInputManager y DayNightVisualController. CameraController2D ya limita el reintento al perder al jugador. CookingStation conserva su referencia al renderer y HUDController actualiza los indicadores económicos por eventos.

OrderCardUI ya limita el formateo del reloj por segundo o aviso. La prioridad se escribe durante la inicialización. OrderBoardService recorre colecciones concretas y entrega copias a sus consumidores. Compartir esas copias podría alterar su aislamiento. AmbientCharacterSpawner pertenece al menú y usa retardos variables. No se introdujo una caché de rutas entre cuadros porque la ocupación puede cambiar. Se conservaron las fórmulas, la paciencia y los tiempos de cocción.

## Verificación

- Core/Editor/RendimientoGcEditModeTests.cs:33–54 prepara una grilla explícita y un SaveManager simulado en memoria, y restaura los singleton anteriores.
- Líneas 57, 74 y 91 cubren desempate, desvío, destino inaccesible, origen igual al destino, independencia de vecinos y actualización de política y contexto.
- `python Reports/Dispatch/precompila.py` terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada uno.
- Pruebas EditMode compiladas, sin ejecución por la restricción de no abrir Unity. Para medir el efecto, comparar GC.Alloc y CPU en dispositivo con igual cantidad de clientes, pizarra abierta y rutas simultáneas.
