# Revisión de estaciones de cocina

Revisión estática del 23 de diciembre de 2026 mediante git diff, QA_ESTACIONES_COCINA.md y lectura de las rutas de inventario, elaboración, conservación y guardado. El diff compartido incluye otros cambios previos.

| Corrección revisada | Resultado |
| --- | --- |
| Restore | Respeta estaciones ocupadas y descarta salidas inexistentes o cantidades de ingrediente inválidas. ReheatDish requiere receta. Craft valida la receta de elaboración. Se añadió tolerancia a entradas nulas. |
| RetrieveIngredient | La validación corta antes de leer un ingrediente nulo. El retiro vuelve a comprobar stock. |
| ThawDish | La comprobación del gestor es defensiva. La reserva ya busca el plato congelado. La descongelación conserva la porción en frío. |
| ReservePreparation | La comprobación de TaskOwner evita sustituir al propietario. Una reserva rechazada no consume insumos. |

## Riesgos adicionales corregidos

- ConsumeIngredients publica OnInventoryUpdated después del descuento. Una cancelación síncrona podía borrar currentRecipe antes de iniciar la cocción. ReleaseTask respeta la sección protegida por committing. T02 simula esa cancelación y comprueba el estado y el saldo.
- Durante una transferencia inmediata, Commit pasa brevemente por Cooking. Guardar desde un evento podía serializar el ingrediente transferido como otra salida recogible. PopulateSaveData y Restore admiten solo trabajos con resultado en la estación. T05 toma una instantánea durante el descuento del refrigerador.

La elaboración delega el consumo a CraftingStation cuando existe. Las conversiones directas consumen en Commit. La recogida de ingredientes comprueba capacidad y revierte altas parciales. La cancelación antes del descuento libera la reserva. Un producto listo conserva su estado al liberar la recogida.

Una operación corrupta sin salida recuperable se descarta sin inventar un reembolso. No se puede garantizar la recuperación de insumos ya consumidos en una partida dañada.

## Pruebas y límites

QaEstacionesCocinaEditModeTests usa una partida en memoria y registra SaveManager y PreservationManager por reflexión para evitar la carga real y DontDestroyOnLoad. Inicializa explícitamente los actores y adaptadores. T06 comprueba el rechazo sin gestor durante la reserva. T07 espera el error deliberado con LogAssert, incluye una entrada nula y verifica la estación por su identificador.

Roslyn del SDK .NET 10 compiló el código del juego y después las dos pruebas en un ensamblado separado con UNITY_EDITOR. Se usaron las referencias locales de Bee y se incluyó LocalTrackMetadata.cs, ausente en la lista de fuentes en caché. Las salidas temporales están en Temp/QA_TelEst_*. No se ejecutó Unity ni se corrieron las pruebas EditMode.
