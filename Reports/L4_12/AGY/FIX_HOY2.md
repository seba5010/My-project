# Villa del Chef · Correcciones del 21 de diciembre de 2026

Revisé primero `AUDIT_PROGRESION.md` y después `AUDIT_COCINA.md` contra los scripts y recursos actuales. Las rutas de código que siguen parten de `Assets/_Projet/Scripts/`.

## A. Misiones

En `Managers/QuestManager.cs` mantuve el máximo de una historia y tres secundarias. Los arcos manuales y las diarias gestionadas ya tienen tratamiento separado. El informe exageraba la disponibilidad inicial. El salmón ya tenía nivel 9 y solo tres secundarias pueden estar simultáneamente activas en una partida nueva.

Elegí la siguiente distribución para dejar libre un cupo inicial. Los requisitos existentes siguen aplicándose.

| Requisito mínimo | Misiones |
|---|---|
| Nivel 1 | `quest_amelia_kitchen`, `quest_serve_burgers` |
| Nivel 2 | `quest_earn_coins`, `quest_bake_pizzas`, `quest_bruno_grill` |
| Nivel 3 | `quest_sofia_prestige`, `quest_tomas_flour` |
| Nivel 9 existente | `quest_marina_salmon` |
| Huerto comprado | `quest_elena_garden`, `quest_harvest_strawberries` |
| Terraza comprada | `quest_lucas_terrace` |

Las compras vuelven a evaluar la cola. La terraza se reconoce como adquirida cuando entra su misión, incluso si tuvo que esperar un cupo. Las entradas antiguas bloqueadas se conservan al guardar y se recuperan con su progreso. Las secundarias ya listas para cobrar o completadas se mantienen. Se conserva la regla previa de `story_04_huerta`.

`GetObjectiveText` usa el objetivo de cocción y la cantidad efectiva. Bruno pide cuatro completos italianos y la especialidad de la casa pide cinco. El título original de esta última ya era correcto. El salmón se prepara, la pizza margarita admite horno industrial y el texto de Sofía refleja la meta monetaria vigente. El HUD, el diario y el teléfono ya consultaban este método. También lo usa ahora `UI/NPCConversationDialogueUI.cs`. No edité los QuestSO, los objetivos ni los premios.

Al aceptar o restaurar `quest_lucas_02`, el diario reconoce un `GridObject` activo con `kitchen_worktop`. El plano inicial incluye dos. Solo se acredita una unidad y el cobro sigue siendo manual. Si el mesón no está presente, sigue disponible el evento normal de colocación.

### Recetas de recompensa · solo documentación

Contrasté las referencias de los siete recursos `quest_*_01` con las recetas y con `GetArcRequiredLevel`, `RecipeManager.CanUnlockRecipe` y `UnlockRecipe`. El nivel de la receta objetivo y el de la recompensa pueden diferir.

| Comerciante | Nivel del encargo | Receta y nivel automático | Resultado al nivel mínimo |
|---|---:|---|---|
| Elena | 1 | `rec_ensalada_chilena` 1 | Redundante |
| Tomás | 2 | `rec_dobladitas` 2 | Depende de tener una estrella en `rec_pan_amasado` |
| Bruno | 3 | `rec_chacarero` 4 | Puede anticipar el desbloqueo |
| Sofía | 4 | `rec_pebre` 2 | Redundante |
| Lucas | 5 | `rec_sopaipillas` 3 | Redundante |
| Marina | 6 | `rec_pescado_frito` 7 | Puede anticipar el desbloqueo |
| Amelia | 7 | `rec_arroz_con_leche` 4 | Redundante |

## B. Cocina

| ID | Verificación y cambio | Archivos |
|---|---|---|
| H-04 | El intervalo de ausencia persistía entre escenas. Las listas de estaciones reconstruidas durante la sesión se identifican por referencia débil y reciben cero segundos extra. Una deserialización nueva puede aplicar la ausencia a todas sus estaciones. Se conserva el valor global para otros sistemas. En elaboración se respeta el tiempo restante de la captura en sesión. | `Cooking/CookingRules.cs`, `Cooking/CookingStation.cs`, `Managers/CraftingManager.cs` |
| H-10 | El retiro general y el almacenamiento rechazan reservas. El retiro reservado comprueba el plato que tiene asignado el chef o trabajador. Las tarjetas filtran reservas y revalidan la presencia en el mostrador al pulsar. | `Restaurant/DeliveryCounter.cs`, `Cooking/DishInstance.cs`, `Cooking/KitchenActor.cs`, `Workers/WorkerController.cs`, `UI/MicrowaveUI.cs`, `UI/PreservationUI.cs` |
| H-11 | La bandeja podía ocultar al hijo anterior al reasignarse. Los retiros por referencia, reserva y orden de llegada separan el plato antes de realinear. | `Restaurant/DeliveryCounter.cs` |
| H-12 | Las llamadas directas individuales y por lote exigen un mostrador activo antes de entrar al método que consume la entrada. La producción con estación tiene su propio destino y se mantiene. | `Restaurant/DeliveryCounter.cs`, `UI/MicrowaveUI.cs`, `UI/PreservationUI.cs` |
| H-21 | Riesgo real de orden entre los dos métodos Start. Si la partida ya está cargada, el inventario se hidrata en OnEnable antes de que conservación consulte las existencias. Se conserva la suscripción a cargas posteriores y la inicialización por defecto. | `Inventory/InventoryManager.cs` |
| H-22 | El arranque normal crea el gestor, pero una estación sin registro o sin gestor en marcha podía quedar bloqueada. Avanza localmente solo si la corrutina central no la atiende y respeta la pausa. La corrutina se detiene y reinicia al desactivar y reactivar el gestor. | `Crafting/CraftingStation.cs`, `Managers/CraftingManager.cs` |

**Límite de H-10 y H-12.** Las rutas directas de las interfaces antiguas son latentes. Los accesos normales delegan en `ApplianceWorkstation`. Se protegieron los llamadores encontrados en el proyecto. `PreservationManager.cs` quedó intacto por encargo. Una futura llamada directa a `ReheatStoredDish` podría saltarse el control de destino. Para tarjetas del mostrador se debe usar `TryStoreCounterDish` porque el gestor también admite platos en mano.

### Hallazgos sin cambio

| ID | Motivo |
|---|---|
| H-13 | Observación de diseño. El teléfono bloquea la entrada al mundo y la simulación continúa. No encontré un contrato que exija pausar. Alterar la escala temporal afectaría también a clientes, reloj y producción. |
| H-14 | Baja. La restauración reconstruye la frescura mediante Setup, aunque conserva la edad de gracia de estación. |
| H-15 | Baja. La estimación recorre recetas intermedias y suma tiempos de lavado y descongelado sin reconstruir todas las variantes de origen. |
| H-19 | Baja. OpenTab delega en la estación y la lista antigua incluye `ing_papa` sin recurso homónimo. No cambié el catálogo ni la navegación. |
| H-20 | Baja. DefaultActor conserva al personaje seleccionado y el inicio valida disponibilidad. Cambiarlo automáticamente alteraría la selección explícita. |

Se excluyeron H-08 y H-09 y los hallazgos que ya figuraban como resueltos. No modifiqué escenas, PNG, recursos de misiones, SaveData, PreservationManager, CustomerManager, EconomyManager ni ClockManager.

## Pruebas y verificación

En `Core/Editor/` amplié las siguientes suites.

- `QuestColumnEditModeTests.cs` cubre la distribución inicial, la subida de nivel, la conservación de progreso tras recarga, las dos compras, cuatro descripciones sin modificar el original, el monto de Sofía y la aceptación y recarga con mesón instalado.
- `DespachoPersistenciaEditModeTests.cs` cubre recarga de cocina y elaboración sin doble avance, tres tipos de reserva, tarjeta obsoleta, recalentado sin mostrador o con mostrador desactivado, inventario antes de Start y elaboración sin gestor con pausa.
- `FurnitureSocketEditModeTests.cs` amplía la prueba de bandejas a dos platos y comprueba que ambos salgan activos y sin padre.

Roslyn del SDK .NET 10.0.401 compiló `Assembly-CSharp` y `Assembly-CSharp-Editor` con código de salida 0. Usé copias de los archivos de respuesta de Bee de `1900b0aE.dag`, sin analizadores externos, con salidas aisladas en `Library/FixHoy2Check/`. Las tres advertencias corresponden a `RestaurantBootstrap.cs` y `DayStatsTracker.cs`, fuera del cambio. Comprobé que las tres suites estaban incluidas en la compilación.

No ejecuté Unity ni las pruebas EditMode. Queda pendiente su ejecución por Claude, incluida la comprobación en juego de la ida y vuelta a Vicuña y del orden de arranque.
