# QA_GUARDADO_IDA_VUELTA — 02_Restaurant

Revisión estática del 23 de diciembre de 2026. Rutas relativas a Assets/_Projet/Scripts. Las líneas de producción corresponden al resultado final salvo indicación expresa.

## Correcciones

| Archivo y línea | Antes | Después |
|---|---|---|
| Managers/RecipeManager.cs:256-261 y Managers/RecipeMasteryManager.cs:415-445 (antes 415-430) | Cocina incrementaba completedBatches y preparationCount directamente. Al sincronizar un servicio se vaciaba la lista, se perdían los lotes y desaparecían recetas producidas después de la hidratación. | Se combinan los servicios con las filas actuales por ID. Se conservan las recetas solo cocinadas y ambos contadores de producción. En duplicados se conserva el máximo de cada contador sin sumarlos. |
| Managers/RecipeMasteryManager.cs:147-149 | Con cero servicios se leían las preparaciones como servicios incluso con lotes registrados. Cuatro lotes sin servir podían aparecer como cuatro servicios al volver a cargar. | Si hay lotes se respeta el cero. Sin lotes ni servicios positivos se mantiene la lectura histórica de preparationCount. No se modificaron umbrales ni fórmulas de estrellas. |

No se cambió SaveData. Los contadores ya perdidos en archivos anteriores no pueden reconstruirse con certeza.

## Recorrido revisado

Save/SaveManager.cs:1154-1215 sincroniza la escena y notifica a los suscriptores. Save/SaveManager.cs:1242 serializa con JsonUtility. Save/SaveManager.cs:475-489,539-553 lee sobre una instancia nueva, migra y avisa a los gestores. Save/SaveManager.cs:669 y Save/SaveData.cs:545-616 normalizan las listas incluso con versión actual. No se detectaron listas principales del alcance sin inicializar tras esa normalización.

| Estado | Escritura | Restauración y observaciones |
|---|---|---|
| Oro | Economy/EconomyManager.cs:253,311,342 | Economy/EconomyManager.cs:222. Save/SaveManager.cs:602-607 aplica el mínimo de capital solo en la migración económica anterior a v1. Se conservó esta regla. |
| Ingredientes | Inventory/InventoryManager.cs:370-374 | Inventory/InventoryManager.cs:90-92 distingue inventario vacío ya iniciado mediante starterItemsGranted. |
| Platos | Managers/PreservationManager.cs:870-875 y Restaurant/DeliveryCounter.cs:206-230 | Managers/PreservationManager.cs:192-194 y Restaurant/DeliveryCounter.cs:263-296. Los platos transportados se vuelcan al mostrador. slotIndex no se aplica directamente, se recorre la lista en orden. dressingTipBonus se vuelve a calcular con el aderezo en Cooking/DishInstance.cs:172-176. Se mantuvieron ambas conductas. |
| Muebles | Building/BuildManager.cs:1556,1621 | Building/BuildManager.cs:1771 pasa posición y rotación a Setup. Save/SaveManager.cs:1170 protege el plano hasta su inicialización. |
| Parcelas | Managers/FarmingManager.cs:143-169 | Managers/FarmingManager.cs:193-212 prioriza índice y usa coordenadas como respaldo. Farming/CropPlot.cs:271,350 conserva el instante de plantación y calcula el tiempo transcurrido. |
| Expansiones | Managers/ExpansionManager.cs:234 | Managers/ExpansionManager.cs:237-251 reconstruye el conjunto y conserva identificadores desconocidos. |
| Misiones | Managers/QuestManager.cs:2165-2180 | Managers/QuestManager.cs:1010,1102,1128 recupera progreso y finalización. |
| Tutorial | Managers/TutorialManager.cs:267 | Managers/TutorialManager.cs:77 y Core/RestaurantBootstrap.cs:2527 consultan el indicador de finalización. |
| Opciones | Managers/AudioManager.cs:543,559 y Core/GameManager.cs:62 | Managers/AudioManager.cs:275-276 y Save/SaveManager.cs:337 aplican volúmenes y FPS. |

Pedidos pendientes y dinero de mesa sin cobrar quedan sin cambios, pendientes de decisión del dueño.

## Verificación

Core/Editor/RestaurantSaveRoundTripEditModeTests.cs:15-31 usa un SaveManager inactivo con JSON en memoria y llama a ReadSave por reflexión. No llama a SaveGame de la clase base ni resuelve rutas de disco.

- Línea 47. Dos ciclos con oro cero, ingredientes, platos, posición y giro, marca temporal de 64 bits, expansión, misión, tutorial y opciones.
- Línea 91. JSON mínimo y listas explícitamente nulas antes de normalizar.
- Línea 117. Hidratación y escritura reales de maestría, producción posterior a la carga y compatibilidad antigua.

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada uno.

Unity no se ejecutó por instrucción. Las pruebas EditMode quedaron compiladas, pendientes de ejecución. El doble en memoria no reproduce migraciones completas, eventos de escena, escritura física ni el paso real del tiempo.
