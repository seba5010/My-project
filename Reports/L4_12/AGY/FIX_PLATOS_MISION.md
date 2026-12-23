# Persistencia de platos de misión

La asociación de cada plato con sus misiones solo existía en `QuestManager.pendingDeliveries`. Al reconstruir el plato se perdía la identidad de la instancia. Ahora cada entrada guarda los IDs de las misiones elegibles al cocinar que siguen pendientes. La entrega consume el vínculo una sola vez.

## Cambios

Rutas relativas a `Assets/_Projet/Scripts/`.

| Archivo y línea | Cambio |
| --- | --- |
| `Save/SaveData.cs:64` | Único campo añadido a `ReadyDishSaveEntry`, la lista opcional `linkedQuestIDs`. Si falta o está vacía, el plato se recupera sin otorgar crédito por coincidencia de receta. |
| `Save/SaveManager.cs:72` | Se mantiene la versión 16, sin migración. |
| `Managers/QuestManager.cs:1245-1277` | Exporta los IDs del plato concreto. Al restaurar, exige ID guardado, misión activa y aceptada, sin completar ni progreso, tipo de descubrimiento y receta automática coincidente. |
| `Restaurant/DeliveryCounter.cs:174-175` | Guarda los vínculos de cada plato del mostrador, incluidos los que esperan la carga de misiones. |
| `Cooking/KitchenActor.cs:787-807` | El serializador común captura los platos del actor y de `WorkerController.carryingDish`, con deduplicación por instancia. |
| `Restaurant/DeliveryCounter.cs:190-196,206-227,241` y `Managers/QuestManager.cs:194,210-212` | Los platos transportados vuelven al mostrador con su entrada completa. Si las misiones se cargan después, el mostrador conserva los IDs hasta poder asociarlos con las nuevas instancias de `ActiveQuest`. |
| `Managers/QuestManager.cs:1279-1287` | Se conserva la entrega existente y el consumo del registro. Las fórmulas y `QuestSO.cs` permanecen intactos. |

## Verificación

`Core/Editor/PlatosMisionPersistenciaEditModeTests.cs` incluye cinco casos.

- Líneas 68 y 76. Guardado JSON y recarga con `SaveManager.ReadSave`, gestor nuevo y entrega desde el mostrador o desde un plato transportado por el trabajador. Se cubren ambos órdenes de carga y una segunda misión de la misma receta aceptada después de cocinar.
- Línea 117. JSON antiguo sin el campo, restauración sin excepción y entrega sin crédito retroactivo.
- Línea 132. Se descartan los vínculos de misiones no aceptadas o completadas al cargar.

Roslyn externo del SDK .NET 10.0.401, C# 9. Se usaron las referencias y símbolos de los proyectos locales y se incluyeron las fuentes nuevas. El editor se compiló contra la DLL de ejecución recién generada. Respuestas y registros locales en `Temp/PlatosMisionRoslyn/`.

| Ensamblado | Salida | Errores | Advertencias |
| --- | --- | --- | --- |
| Assembly-CSharp | 0 | 0 | 54 |
| Assembly-CSharp-Editor | 0 | 0 | 0 |

Ninguna advertencia señala los archivos modificados. No se ejecutó Unity. Queda pendiente ejecutar los cinco casos EditMode con Claude.

## Correccion 2

Se confirmó el hallazgo de `REV_PLATOS.md`. Tras restaurar el plato, `ReloadQuestsFromSave()` (también llamado desde `OnLoadGame`) reconstruía las instancias de `ActiveQuest`. Las referencias anteriores en `pendingDeliveries` ya no coincidían con las misiones vigentes. Esto impedía acreditar la entrega y eliminaba el vínculo en el siguiente guardado.

En `Managers/QuestManager.cs`, cada plato conserva un conjunto de `questID` en la tabla de claves débiles. Al guardar y entregar se consultan las misiones vigentes por ID y se comprueba que sigan aceptadas, sin completar, sin progreso y con el tipo y la receta correspondientes. La entrega consume el registro una sola vez. Se mantienen el campo `linkedQuestIDs`, la versión 16 del guardado y las fórmulas.

La nueva prueba en `Core/Editor/PlatosMisionPersistenciaEditModeTests.cs:117` restaura un plato y vuelve a cargar las misiones. Verifica que la instancia cambió, que al guardar el plato pendiente se conserva solo el ID original y que dos avisos de entrega suman un único punto a la misión vigente. También comprueba que la otra misión de la misma receta queda en cero y que, tras la entrega, el vínculo se consumió incluso si se reinicia el progreso de prueba.

Roslyn externo del SDK .NET 10.0.401 compiló ambos ensamblados con C# 9. El editor se compiló contra la DLL de ejecución recién generada. Registros y respuestas en `Temp/PlatosMisionRoslyn/Correccion2/`.

| Ensamblado | Salida | Errores | Advertencias |
| --- | --- | --- | --- |
| Assembly-CSharp | 0 | 0 | 54 |
| Assembly-CSharp-Editor | 0 | 0 | 0 |

Ninguna advertencia corresponde a los archivos modificados. Los seis casos EditMode quedaron compilados y pendientes de ejecución. No se ejecutó Unity.
