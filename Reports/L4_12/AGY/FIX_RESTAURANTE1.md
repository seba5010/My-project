# FIX_RESTAURANTE1 · Reconstrucción del 18 de diciembre

Reconstruido con el encargo original, el registro de sesión y el diff de los archivos afectados. El árbol incluye trabajo concurrente y archivos sin seguimiento, entre ellos DiningLayoutPlan.cs. El diff acumulado no identifica autoría individual. Las rutas parten de Assets/_Projet/Scripts.

| Punto | Causa y cambio observado | Prueba EditMode |
|---|---|---|
| B-01 | La sesión arranca cerrada. Managers/TutorialManager.cs:224 indica tocar CERRADO. UI/TutorialTargetIndicator.cs:108–137 apunta a openCloseButton y el reparador asigna tutorialPointer. | CharacterAndRestaurantVisualRegressionTests.RestaurantScene_InteriorEntranceAndLockedRooms comprueba botón y sprite. La flecha en movimiento requiere revisión en juego. |
| C-01 | El servicio se solicita en mesa. UI/TutorialTargetIndicator.cs:138–165 consulta Cooking/KitchenActor.TryFindReadyOrder y distingue pedido pendiente y espera. | JugabilidadCoherenceEditModeTests.Tutorial_ServiceRequiresMatchingFreeDishAndWaitingDiner y Tutorial_OnlyAdvancesOnSuccessfulPaidService |
| C-02 | Una preparación podía avanzar el tutorial sin plato. Managers/TutorialManager.cs:130–137 exige receta válida sin outputIngredient. | Tutorial_OnlyDishRecipesCountForFirstCook |
| Sillas | El margen transparente separaba visualmente las sillas. Restaurant/Chair.cs:65–100 y Building/GridObject.cs aplican orientación y desplazamiento manteniendo celdas adyacentes. Core/Editor/RestaurantSceneSetupEditor.ApplyDiningPlan reconstruye vínculos con las cuatro mesas de madera. Las sillas sur miran al norte a 180°. | RestaurantScene_InitialTables_UseHumbleWoodTables |
| Entrada y exterior | Core/Editor/RestaurantSceneSetupEditor.cs:2457–2482 desactiva Entrance_Archway y encaja la puerta doble existente a escala 0,75 sobre un tramo de muro interior de 4×2. Compensa el trigger. | RestaurantScene_InteriorEntranceAndLockedRooms |
| Carteles | El plano Building/DiningLayoutPlan.cs:215,220 sitúa cuadro oeste en (7,13) y jardinera sureste en (22,7). ApplyDiningPlan coloca los adornos. | RestaurantScene_InteriorEntranceAndLockedRooms comprueba que los límites no intersecten HUERTO y MERCADO. |
| Salas bloqueadas | El reparador reúne los renderizadores de terraza, huerto y parcelas. Restaurant/RestaurantExpansionRoom.cs aplica hiddenWhileLocked según desbloqueo. | RestaurantScene_InteriorEntranceAndLockedRooms comprueba ambos pisos y seis parcelas. |
| T9 | Building/BuildManager.SellObject consulta HasMounted y FurnitureSocketHost.HasMountedGridObjects antes de desmontar y vender el mesón. | BuildSystemEditModeTests.T9_CountertopWithMountedAppliance_BlocksSale |

El registro anterior consigna compilación Roslyn correcta. Pendientes del director la ejecución de RepairRestaurantSceneStations, EditMode y la comprobación visual en Unity. No se atribuye una pasada de Unity a este informe.
