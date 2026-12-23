# Platos y misiones — corrección 3

Se corrigieron los dos hallazgos de `REV_PLATOS2.md`. Se conservan la versión y el formato del guardado.

## Un plato acredita una sola misión

En `Assets/_Projet/Scripts/Managers/QuestManager.cs`, `pendingDeliveries` guarda un único ID por instancia de plato. `RegisterDish` selecciona la primera misión pendiente válida en el orden de `activeQuests`. Al restaurar una partida con varios IDs, limita la selección a los IDs guardados. Un registro repetido conserva el vínculo original.

`GetLinkedQuestIDs` devuelve una lista de un elemento si la misión sigue pendiente. En caso contrario devuelve `null`. Al entregar, se consume el vínculo antes de acreditar. `ApplyQuestProgress` interrumpe el recorrido tras el primer crédito vinculado y mantiene la sincronización y las notificaciones finales. Los eventos generales de progreso conservan su comportamiento.

## Retiro antes de cargar las misiones

En `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs`, `RemoveDishAt` retira la clave de `deferredLinks` al sacar el plato de la lista. Lo usan la recogida para entrega o frío, el descarte manual y la limpieza de platos inseguros o destruidos. `RestorePendingQuestLinks` solo registra objetos vivos presentes en `readyDishes` y luego vacía el diccionario.

## Verificación

Se añadieron siete casos en `Assets/_Projet/Scripts/Core/Editor/PlatosMisionPersistenciaEditModeTests.cs`.

- Dos casos comprueban el ID exportado y el crédito único con dos misiones pendientes, al cocinar y al restaurar varios IDs. Ambos repiten el aviso de entrega.
- Cinco casos cubren entrega, retiro para frío, descarte manual, vencimiento y retiro externo. Comprueban la limpieza inmediata en las rutas del mostrador y la ausencia de crédito tras cargar misiones. El caso de frío prueba `TakeSpecificDish`, que es el retiro usado por `StorePreparedDish`. No ejecuta el ciclo completo de refrigeración.

Roslyn del SDK .NET 10.0.401 compiló con C# 9. El ensamblado de editor usó la DLL de ejecución recién compilada. Respuestas y registros en `Temp/PlatosMisionRoslyn/Correccion3/`.

| Ensamblado | Código de salida | Errores | Advertencias |
| --- | ---: | ---: | ---: |
| Assembly-CSharp | 0 | 0 | 55 |
| Assembly-CSharp-Editor | 0 | 0 | 0 |

Ninguna advertencia corresponde a los tres archivos modificados. Las pruebas EditMode quedaron compiladas y pendientes de ejecución. No se ejecutó Unity.
