# Correcciones de la revisión 4

21 de diciembre de 2026

| Hallazgo | Cambio |
| --- | --- |
| 1 | `QuestManager` recupera el progreso por ID si se regenera la misma diaria el mismo día. Conserva el índice original durante la carga y reinicia el avance al cambiar de día. |
| 2 | `ShiftSummaryService` vuelve a enlazarse al activarse y al cargar una escena. `RestaurantBootstrap` cubre el gestor creado después de la carga. El servicio desconecta al gestor anterior y evita suscribirse dos veces al mismo. |
| 5 | La ficha y la cuadrícula llaman a `GetProductStock`. Suman las existencias del ID pedido y de la variante de entrega si su ID es distinto. |
| 6 | `Comprable` permite que la cebolla fresca aparezca en Verduras. Se mantiene la exclusión de Procesado, Aderezo y Conserva. |
| 7 | Condimentos reconoce `sal` como palabra del ID. Incluye sal de mar y salsa de tomate y excluye el salmón. |

## Verificación

Roslyn compiló `Assembly-CSharp` y `Assembly-CSharp-Editor` con **0 errores en ambos**. El editor usó la referencia recién compilada del juego. Hubo dos advertencias fuera de los cambios, CS0414 en `DayStatsTracker.cs` y UAC1015 en `SaveData_CharacterAffinity.cs`.

Se añadieron 12 casos EditMode con miembros públicos para los hallazgos 1, 5, 6 y 7. Cubren el avance de 4/6 tras recargar, el cambio de día, el stock congelado, mixto y sin variante, y los filtros. Se compilaron sin ejecutar Unity. Quedan sin verificar en ejecución las pruebas y el regreso desde Vicuña.
