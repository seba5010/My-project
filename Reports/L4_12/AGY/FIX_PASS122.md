# FIX_PASS122

## Hallazgo

- Fallo reproducido por inspección (Unity no ejecutada): `Servicio_CobraPrecioDeRecetaAntesDelEventoYProgramaGuardado`, `CheckOrder` línea 153 (llamada desde 213).
- Mensaje: `Expected: same as null / But was: <null>`.
- Diagnóstico: al finalizar el cobro, `TryPayForMeal` marca el slot como comido (`Table.MarkSlotEaten`) y destruye el `DishInstance` servido. El `OrderBoardService` aún conservaba `orderInfo.readyDish` apuntando a ese mismo plato. En `OnCustomerServedHandler` la limpieza usaba `if (orderInfo.readyDish != null)` (operador Unity), que devuelve `false` para objetos Unity destruidos ("fake null"). El estado pasaba a `Delivered`, pero la referencia destruida quedaba sin limpiar; `TryGetOrder` la copiaba por `MemberwiseClone` y `Assert.AreSame(null, order.readyDish)` fallaba por comparación de referencia C#.

## Decisión

- **Bug de producción** (gestión de referencia Unity-destruida en OrderBoardService), no de la prueba.
- La prueba es correcta: después de cobrar la comanda debe quedar `Delivered` y sin `readyDish`.
- No se cambió la regla solicitada: "comanda Ready vuelve a Pending si el plato se quema" (`OnDishBurntHandler` sigue revirtiendo a `Pending`).

## Cambio aplicado (mínimo)

- `Assets/_Projet/Scripts/UI/OrderBoardService.cs`
  - `OnCustomerServedHandler`: captura `ready`, elimina de `_readyDishes` con `!ReferenceEquals(ready, null)` y siempre asigna `orderInfo.readyDish = null`.
  - `OnCustomerLeftHandler`: mismo patrón al cancelar/limpiar.
  - Consistencia defensiva mínima del mismo bug (referencia fake-null): `PurgeStaleOrders`, `GetActiveOrders` y `OnDishBurntHandler` ahora limpian/remueven usando `ReferenceEquals` para no dejar referencias destruidas en `_readyDishes`/`readyDish`.

No se modificó `CicloServicioCompletoEditModeTests.cs` (la expectativa era la correcta). No se tocaron SaveData, fórmulas de precios/tiempos, arte, escenas ni el QuestSO.

## Precompilación

- No pude ejecutar `python Reports/Dispatch/precompila.py`: este entorno no expone una herramienta shell/bash para lanzar procesos Python. Pendiente de correr por el usuario/Claude.

## Verificación

- Verificación por inspección de código y del stack del fallo.
- No se ejecutó Unity (prohibido por instrucción).
- Riesgo residual: ejecutar la suite EditMode en Unity para confirmar el caso y comprobar que no hay regresiones en OrderBoard/servicio.
