# REV_CADENA_FRIO — Villa del Chef
24 de diciembre de 2026 · Revisión estática de QA_CADENA_FRIO §2 y QA_RECETAS_ALCANZABLES contrastada con código y datos locales.

## Compras y misiones

Sin cambios en PhoneShopService.cs. GetFrozenDeliveryVariant comprueba FreshDeliveryIngredientIDs antes de frozenVariant. ExecuteOrder y ExecuteCheckoutCart guardan el ID de entrega. La entrega directa y el retiro del buzón añaden order.itemID al inventario. NotifyDeliveredIngredients exige Entregado, cantidad positiva e ID válido. El evento PhoneShopDelivered conserva ese ID y cantidad, que TutorialManager.HandlePhoneShopDelivered verifica en inventario. Para CollectIngredients se usa la siguiente correspondencia.

| ID entregado | ID para misión | Estado y shelfLifeSeconds del asset |
|---|---|---|
| ing_meat | ing_carne_vacuno | Ambiente 720 |
| ing_palta | ing_palta | Ambiente 720 |
| ing_tomate | ing_tomate | Ambiente 720 |
| ing_papa_lavada | ing_papa_lavada | Lavado 1200 |
| ing_lettuce_cosechada | ing_lettuce | Ambiente 720 |

QuestManager.ApplyQuestProgress admite objetivo vacío o coincidencia exacta. Los objetivos de ingredientes encontrados en los .asset de Assets/_Projet son ing_apple, ing_salmon, ing_carne_vacuno (quest_bruno_01) e ing_lettuce (quest_elena_01). Ninguno exige congelados. La papa lavada antes habría notificado ing_potato por la conversión de ing_papa_congelada. No hay objetivo actual que dependa de ello. InventoryManager.NormalizeItemID equipara ing_meat e ing_carne_vacuno, por lo que la diferencia de ID por sí sola no demuestra el bloqueo de recetas descrito en QA_RECETAS_ALCANZABLES para rutas que usan HasIngredients.

## Caducidad y pausa

Los cinco assets de Resources/Ingredients tienen isPerishable activo. Según IngredientSO y PreservationManager.TickAmbientSpoilage, los cuatro de ambiente pasan a deteriorarse con el multiplicador ambiental y la papa lavada aplica además 0,65. Pierden la protección del congelado, como corresponde a la entrega fresca. El contador se comparte por clave de inventario. Una compra puede incorporarse a existencias ya envejecidas.

Update acumula Time.deltaTime y conserva el parcial al salir por timeScale <= 0. PauseMenuUI pone la escala a cero y la restablece a uno. Abrir PhoneUIController activa el panel sin cambiar la escala, así que el deterioro continúa si el juego sigue activo. Los platos preparados se evalúan por UTC por separado.

Start llama a ApplyOfflineSpoilage. HandleSaveLoaded solo recarga y notifica. SaveManager limita el intervalo a ocho horas. Con deterioro activo y más de 60 segundos, solo entran perecederos Ambiente que alcancen el umbral con el intervalo offline. La papa lavada queda excluida. El mínimo entre disponibles, dos y el cupo restante limita a tres unidades totales (por ejemplo, 2 + 1). No se modificaron tiempos ni fórmulas.

## Dos fallos corregidos en PreservationManager.cs

1. LoadColdStorageFromSaveData añadía la referencia original de ColdStorageItemEntry. Fusionar 2 y 3 modificaba la fuente a 5 y 3. Una segunda carga del mismo SaveData antes de sincronizar daba 8. Ahora se copian los cinco campos antes de fusionar. Se mantiene el primer ID, la mayor antigüedad y la separación por isFrozen. SyncToSave vacía y repuebla la lista. La recarga de la suma consolidada conserva 5.
2. StoreInColdStorage consultaba el contador por el alias solicitado y TryRetrieveFromColdEntry lo restauraba por el ID frío aunque AddItem reutilizara otra clave equivalente. Esto podía reiniciar el deterioro. InventoryKeyFor sigue la selección de clave de InventoryManager.FindExistingNormalizedKey antes de retirar del ambiente y después de devolver al inventario. Se preserva el ID real con prefijo, pues NormalizeItemID solo sirve para comparar.

Para cantidades representables, guardar resta y agrega la misma cantidad. Retirar comprueba capacidad y revierte altas incompletas. RetrieveColdItemForProduction filtra también por estado. Límite existente del formato: si duplicados de una partida externa suman más de int.MaxValue por clave y estado, la carga satura y pierde el excedente. StoreInColdStorage rechaza esa suma antes de descontar unidades. No se detectó una ruta normal de guardado que genere ese desbordamiento.

## Verificación

Amplié InventarioFlujoEditModeTests.cs con doble carga, sincronización y recarga, y un caso de conservación de antigüedad y cantidad con alias distintos al almacenar y retirar para producción. Son pruebas compiladas, pendientes de ejecución por la restricción de no iniciar Unity. Los ejemplos numéricos anteriores son trazas por lectura de código.

python Reports/Dispatch/precompila.py terminó con código 0 y cero errores en Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android. En el primer intento apareció CS1061 en CoccionEstadosEditModeTests.cs. La referencia ya había desaparecido al revisar el archivo y no lo edité. git diff --check de PreservationManager.cs pasó.
