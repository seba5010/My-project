# Villa del Chef · Decisiones del 21 de diciembre de 2026

## Paciencia y admisión

En `Customers/CustomerController.cs`, `AdvancePatience` aplica un factor de **0,6** al desgaste mientras se trabaja en el pedido y **1,0** el resto del tiempo. Se conservan los factores de franja horaria y milagro, así como los cálculos de propina y reputación. Con delta escalado cero tampoco avanza el intervalo de consulta.

`IsOrderInProgress` consulta cada 0,25 segundos de juego los registros activos de cocina y personal, sin buscar objetos en la escena. El cambio de ritmo puede tardar ese intervalo en reflejarse. Se reinicia la consulta al comenzar cada espera.

- Se compara la receta por referencia o por ID no vacío. Cuenta una estación en `Cooking` que produce ese plato, incluido el recalentado. `CraftingStation` ya se registra mediante `ApplianceWorkstation.Ensure`. Se excluyen almacenamiento, insumos y platos listos sin recoger.
- Se comprueba el plato transportado por `KitchenActor` o por la IA de `WorkerController`. La reserva de entrega se verifica para el comensal concreto en su mesa. Si dos personas pidieron la misma receta, la cocción o el transporte de esa receta puede beneficiar a ambas.

En `Managers/CustomerManager.cs`, `SpawnLimit` limita la entrada a dos clientes en niveles 1 y 2, respetando límites configurados más bajos. Sin gestor de progresión se usa nivel 1, igual que en la selección de clientes. Desde nivel 3 rige el máximo configurado. El bucle de aparición y la admisión final de individuos o grupos usan el mismo límite. No se expulsa a clientes ya presentes ni se modifican `RestoreWaitingDiners` o `PopulateWaitingDiners`.

## Audio de pausa · A2

`UI/PauseMenuUI.cs` y `Phone/CustomRadioManager.cs` pausan las fuentes activas mediante `Pause` y las reanudan con `UnPause`. La pausa manual de Radio Elqui se conserva. Se libera la pausa al continuar, volver al menú, salir o destruir el menú de pausa.

Radio Elqui no interpreta la pausa como fin de pista. Si termina una descarga, se difiere su reproducción hasta continuar. También se difiere el retorno de la música de fondo si se cancela la cola durante la pausa. La señal proviene del menú, independientemente de `Time.timeScale`, por lo que abrir el teléfono no activa esta pausa. Los efectos de sonido quedan sin cambios.

No se escriben volúmenes, preferencias ni datos de radio. Se conserva el contrato de `FIX_AUDIO.md` y R29. Sin cambios de precios de expansión (220.000–550.000), arte, escenas ni QuestSO.

## Verificación

- Se revisaron los cambios locales antes de editar. `git diff --check` pasó en los cuatro archivos de producción.
- Roslyn de .NET SDK 10.0.401 compiló con las referencias y símbolos de `Reports/L4_12/AGY/RoslynHorno`, actualizando la lista de fuentes y enlazando el editor contra el ensamblado recién generado. Respuestas, ensamblados y registros locales en `Temp/RoslynDecisiones/`.
- `Assembly-CSharp` compiló 383 fuentes con 0 errores y 48 advertencias, ninguna atribuida a los archivos modificados. `Assembly-CSharp-Editor` compiló 319 fuentes con 0 errores y 0 advertencias.
- `Assets/_Projet/Scripts/Core/Editor/OwnerDecisionsEditModeTests.cs` incorpora 13 casos de paciencia, admisión y audio. Usa componentes y datos en memoria, aislamiento de estáticos y reflexión sin depender de `Awake`. Los dos casos de posición real requieren salida de audio y se omiten en modo batch o si el editor no reproduce audio.
- **No se ejecutó Unity** por instrucción del dueño. Las pruebas quedaron compiladas, pendientes de ejecución. También queda por comprobar en juego la descarga que finaliza durante la pausa y la continuidad al abrir el teléfono.
