# REV_AYUDANTE_IA · Villa del Chef

Revisión del 22 de diciembre de 2026 según AGENTS.md R19 y §4.5. Las referencias de código son relativas a `Assets/_Projet/Scripts/` y corresponden al estado final revisado.

## Hallazgos y correcciones

| Código | Hallazgo y resultado | Pruebas EditMode¹ |
|---|---|---|
| `Workers/WorkerController.cs:208–274,1262–1307,1309–1340` | Una cancelación durante la limpieza podía dejar la mesa en `Cleaning`. Se detiene la tarea anidada, se liberan las reservas de plato, comanda, limpieza y toma de orden y se devuelve a `Dirty` solo la limpieza propia interrumpida. Una mesa ya ocupada queda intacta. Se cancela la tarea de cocina antes de resolver el plato que el actor puede transferir al ayudante. | 123, 268 |
| `Workers/WorkerController.cs:1440–1497,1568–1583` | Una ruta por coordenadas podía seguir hacia una mesa retirada o un cliente que ya no esperaba. Se revalida el destino en cada paso y al confirmar. Si desaparece la grilla al volver de física se aborta. Oscilar sin acercarse ya no reinicia el tiempo de bloqueo. | 101, 123 |
| `Workers/WorkerController.cs:1010–1051,1078–1125,1215–1247` | El pedido podía cambiar después de elegir el plato. Se comprueban la mesa, el cliente activo, su receta, la reserva, la presencia en el mostrador antes de retirar y la vigencia del plato. Si el pedido se sirve por otra vía, la tarea libera la comanda y devuelve la comida todavía válida. | 167, 196 |
| `Workers/WorkerController.cs:1164–1213,1236–1247` | La devolución con el mostrador lleno podía esperar indefinidamente. Tras tres intentos se usa el desborde existente. Un plato vencido en tránsito o durante la espera se descarta sin volver al mostrador ni reembolsarse. | 196, 228 |
| `Workers/WorkerController.cs:891–945` | La lista de respaldo de clientes reincorporaba un pedido que el recorrido de las mesas había excluido por estar reservado o servido. Ahora respeta la reserva de ese comensal y evita volver a cocinar su plato. | 249 |
| `Managers/WorkerManager.cs:42–60,130–147,234–286` | El arranque y la carga pueden encontrar al mismo Friend. Se reutiliza una sola instancia activa, se depuran referencias repetidas y se reemplazan instancias deshabilitadas. Al cargar se liberan las reservas de la sesión anterior. Guardar o repetir el arranque conserva la tarea. Al cambiar o despedir se libera antes de desactivar el objeto. | 268, 309, 340 |
| `Managers/WorkerManager.cs:81–89,213–232,251–272`, `Save/SaveData_Chapters.cs:73–83` | Un perfil suelto o la entrada de QA podían eludir la contratación. Se usa `ResolveHelper()`, que valida personaje del elenco, elegibilidad, uniforme y exclusión del protagonista. Sin contrato válido se retira el ayudante gestionado. | 293, 309, 340 |

¹ Líneas de `Workers/Editor/WorkerLifecycleEditModeTests.cs`. La corrida interrumpida ya había dejado cambios en el controlador y el gestor y el archivo de metadatos de esta prueba. Se completó la revisión sobre ese estado y se creó el archivo C# faltante. Se conservó sin intervenir el cambio previo de tiempos en `Workers/WorkerProductionPlanner.cs`.

## Verificaciones adicionales

- `Cooking/CookingStation.cs:77` y `Cooking/ApplianceWorkstation.cs:71` ya cancelan al propietario al desactivarse. `Cooking/KitchenActor.cs:731` ya interrumpe la ruta ante destrucción o desplazamiento del objetivo. La prueba de la línea 268 ejercita la cancelación de estación. No se modificó cocina.
- `Workers/WorkerController.cs:408–416` usa tiempo escalado. La pausa con delta cero conserva el temporizador (prueba 328). Al cargar se vuelve a evaluar el trabajo pendiente. Las corrutinas no se serializan. `Cooking/KitchenActor.cs:809–838` ya deduplica platos transportados y `Restaurant/DeliveryCounter.cs:257–273` los traslada a la cola al restaurar.
- `Core/RestaurantBootstrap.cs:849–857,885–891` ya desactiva los dummies de escena y protege al ayudante gestionado. `Core/Editor/WorkerAutonomyRuntimeQA.cs:215` y `Core/Editor/Protocol26Uat.cs:1393` intentan montar un Friend directamente. Si no coincide con el contrato, esa llamada queda sin efecto. Esas herramientas están fuera del alcance autorizado.

## Validación

Roslyn del SDK .NET 10.0.401 compiló `Assembly-CSharp` (386 fuentes) y `Assembly-CSharp-Editor` (348 fuentes) con salida 0 en ambos. Se comprobó que el segundo compiló contra la DLL recién generada e incluyó explícitamente la nueva suite de 20 casos. Los registros en `Temp/RevAyudanteIA/` contienen advertencias ajenas a los archivos revisados. `git diff --check` pasó para el controlador y el gestor.

No se ejecutó Unity por instrucción expresa. Los casos EditMode quedaron compilados y pendientes de ejecución. No se validaron en vivo la física, las corrutinas ni el ciclo de guardado en disco.
