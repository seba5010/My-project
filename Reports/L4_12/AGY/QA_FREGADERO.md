# QA_FREGADERO — Claude (2026-12-24)

Revisé por lectura de código: WashStation → ApplianceWorkstation (lavar, procesar, congelar), PreservationManager.WashIngredient y WasteBinFunction.

| Caso pedido | Resultado |
|---|---|
| Lavar consume y no entrega, o entrega doble | No ocurre: CollectIngredient tiene un candado `completing` y llama a Reset() una sola vez |
| Inventario lleno pierde unidades | No ocurre: si AddItem queda corto, se revierte lo agregado y el resultado sigue en la estación |
| Papelera tira un plato reservado | No aplica: la papelera solo bota ingredientes descompuestos, nunca platos |
| Procesador acepta un ingrediente sin receta | No ocurre: las operaciones salen de AcceptsCraft/ProductionRecipeValidation, así que no se ofrece |
| Estación ocupada para siempre al cancelar | No ocurre: OnDisable cancela la tarea del actor y TaskOwner se limpia al terminar |

Bugs confirmados: ninguno. No cambié código de producción.
Pruebas nuevas en `Core/Editor/FregaderoEditModeTests.cs`: la papelera detecta qué está descompuesto y CountUnits ignora valores negativos y nulos. Ya existían pruebas en CocinaFuncionesEditModeTests, CadenaFrioEditModeTests e InventarioDespensaEditModeTests.
Pendiente: confirmarlo en la próxima pasada de Unity.
