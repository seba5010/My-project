# Villa del Chef · FIX_HOY3

Revisión del 21 de diciembre de 2026. Contrasté los apartados 5, 6, 8, 11 y 14 a 17 de `Reports/L1_04/codex_review8.log` con el código de la carpeta de trabajo.

## Cocina

| Hallazgo | Evidencia y cambio |
| --- | --- |
| 5 · Confirmado | `PreservationUI.OpenTab` deriva al adaptador y `CookStationUI.OpenForAppliance` consume `Operations()`. El microondas solo ofrecía recalentar platos ya fríos. Agregué `ThawDish` al final del enum para conservar los índices serializados. La operación busca el `storageID` al validar y al confirmar, llama a `BeginThawPreparedDish` y libera el aparato. La porción permanece almacenada durante los 60 s de descongelación. Una nueva consulta del catálogo permite recalentarla cuando pasa a `Chilled`. |
| 6 · Confirmado | El mostrador lleno abría el congelador, pero el catálogo solo enumeraba platos del mesón y `Begin` exigía manos vacías. Ahora el portador puede guardar su propia porción apta directamente, sin reservarla en el mesón. El ayudante hace como máximo tres intentos de devolución, con dos esperas de un segundo. Si sigue lleno y no puede conservar el plato apto, usa el desborde del mostrador. Los platos caducados se descartan sin reembolsar ingredientes. Se distingue caducidad de frío o descongelación. |
| 8 · Confirmado en parte | `CraftingStation.TickCrafting` ya respetaba la pausa. El problema de elaboración estaba en `CraftingManager.RestoreStationFromSave`, que con ausencia positiva prefería el vencimiento UTC. Ahora resta la ausencia al tiempo restante y aplica solo el excedente a la edad del producto listo. `ApplianceWorkstation` avanza con tiempo escalado y guarda `remainingSeconds` y `hasRemainingSeconds` en `ApplianceJobSaveEntry`. Marca la lista reconstruida con `CookingRules.MarkLiveSnapshot` para evitar descontar dos veces la ausencia. |
| 11 · Confirmado | El catálogo y la reserva omitían `CanBeStored()`. Se comprueba al ofrecer, reservar, retirar y confirmar. El retiro libera primero la reserva propia. Si falla o se cancela el traslado, `FinishTask` recupera la porción en el mostrador, con desborde si corresponde. Sin mostrador activo, el portador conserva el plato apto. |

Los trabajos antiguos de electrodomésticos sin tiempo restante conservan la lectura de `finishUtc`. Esos datos no permiten reconstruir cuánto tiempo estuvo pausada la partida antes del guardado. El siguiente guardado de la estación usa el formato nuevo.

## Aislamiento de EditMode

- **14 y 15 ya corregidos.** H-03 ya acepta campos de respaldo de propiedades. H-02 ya prepara los caducados directamente y comprueba la poda de `HasSpace()`. Son falsos positivos para esta versión.
- **16 parcialmente vigente.** Save1 ya registraba el mostrador y el gestor de ayudantes. El auxiliar común limpiaba solo `IList`, ignoraba `suspendedCarriers` y perdía el contenido previo de `ActiveActors`. Cambié la preparación y limpieza de `KitchenBugFixesEditModeTests` sin modificar los casos H-02, H-03 ni Save1.
- **17 confirmado.** `QuestColumnEditModeTests` ya no destruye gestores globales ni borra la ruta de guardado ajena. Las dependencias que buscan gestores de escena tienen instancias de prueba. `AudioVolumePersistenceEditModeTests` desuscribe el audio y recupera gestores y preferencias. `DespachoPersistenciaEditModeTests` aísla también WorkerManager, selección, actores activos y suspendidos, cuadrícula y estaciones. La suscripción manual del inventario se libera en `finally`.
- `EditModeStaticScope` conserva y restaura los campos estáticos y suscriptores previos. Las pruebas usan gestores de guardado en memoria, registran las instancias por reflexión y destruyen únicamente objetos propios. No se añadió `InternalsVisibleTo`.

## Verificación

Añadí diez casos EditMode en `Assets/_Projet/Scripts/Core/Editor/DespachoPersistenciaEditModeTests.cs`, contando las variantes parametrizadas. Cubren aislamiento anidado, descongelación entre porciones idénticas, guardado desde las manos con fallo al confirmar, tarjeta obsoleta, caducidad durante el retiro, dos devoluciones del ayudante, pausa y recarga de electrodomésticos y dos duraciones de ausencia en elaboración.

Compilé con Roslyn del SDK .NET 10.0.401 mediante copias de las respuestas de `Library/FixHoy2Check`, con el nuevo auxiliar incluido y salidas en `Library/FixHoy3Check/`. Verifiqué la definición `UNITY_EDITOR`, las rutas de las cuatro suites y los nombres de las pruebas nuevas en el ensamblado.

| Ensamblado | Salida | Errores | Advertencias |
| --- | --- | --- | --- |
| Assembly-CSharp | 0 | 0 | 2 CS0618 en RestaurantBootstrap y 1 CS0414 en DayStatsTracker |
| Assembly-CSharp-Editor | 0 | 0 | 0 |

No ejecuté Unity ni la suite EditMode. Quedan sin verificación dinámica la interacción completa con la interfaz, las corrutinas en juego y la ejecución de las pruebas. No modifiqué los gestores excluidos, escenas, arte ni QuestSO originales. No realicé operaciones de escritura en Git.
