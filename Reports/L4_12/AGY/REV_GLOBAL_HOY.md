# REV_GLOBAL_HOY | Villa del Chef | 23-12-2026

Revisión estática de 56 scripts de producción por fecha local de modificación, excluyendo Editor y pruebas. Comparación de 51 archivos con HEAD (4c358f1e, 16 de diciembre) y lectura de 5 nuevos. El diff acumulado incluye cambios anteriores a hoy. Otros agentes trabajaban en paralelo.

Sin riesgos altos o críticos confirmados. No se modificó el juego ni se ejecutó Unity. Queda sin verificar el comportamiento en partida.

## Hallazgos por gravedad

| Gravedad | Archivo y líneas | Condición y efecto |
|---|---|---|
| Media condicional | Farming/CropPlot.cs:298-316 | Harvest vacía la parcela antes de acreditar la cosecha. Si falta el inventario o el ingrediente, o AddItem rechaza la entrega, igualmente notifica éxito y progreso. La secuencia ya estaba en HEAD. No se confirmó que falten dependencias en partida. |
| Baja por probabilidad | UI/KitchenEquipmentView.cs:70-77 | Buy cobra y anuncia +1 sin verificar la cantidad entregada. Si el stock alcanza int.MaxValue se pierde el pago. InventoryManager.cs:185-222 muestra que solo la sobrecarga con out informa la cantidad real. Los tres insumos actuales tienen ID y precio válidos. |

## Controles revisados

- BuildManager.cs:1540-1546 y PrologueController.cs:732-734 protegen AssetDatabase con UNITY_EDITOR. PrologueController.cs:1115-1121 exige además estar fuera de Play para la salida de prueba.
- MusicSearchCoordinator.cs:82-96 limita MoveNext manual a EditMode. WorkerController.cs:1314-1319 y 1523-1527 conservan las esperas mediante yield.
- Table.cs:500-514 depura referencias y KitchenActor.cs:71-126 limpia registros. UIInputFocusGuard.cs:21-22 y EscapeRouter.cs:31-39 limitan el bloqueo por cierre o consumo al fotograma.
- Sin hallazgos graves confirmados en las zonas reservadas de pantallas, tutorial y acceso a ciudad.

## Archivos revisados

Rutas relativas a Assets/_Projet/Scripts. El resultado se limita a los riesgos solicitados.

| Archivo | Base | Gravedad detectada |
|---|---|---|
| Building/BuildManager.cs | Diff HEAD | Sin riesgo grave identificado |
| Cooking/ApplianceWorkstation.cs | Diff HEAD | Sin riesgo grave identificado |
| Cooking/CookingStation.cs | Diff HEAD | Sin riesgo grave identificado |
| Cooking/FoodMotionAnimator.cs | Diff HEAD | Sin riesgo grave identificado |
| Cooking/KitchenActor.cs | Diff HEAD | Sin riesgo grave identificado |
| Core/BootManager.cs | Diff HEAD | Sin riesgo grave identificado |
| Core/ChapterEvents.cs | Diff HEAD | Sin riesgo grave identificado |
| Core/GameEvents.cs | Diff HEAD | Sin riesgo grave identificado |
| Customers/CustomerController.cs | Diff HEAD | Sin riesgo grave identificado |
| Discovery/RecipeExperimentService.cs | Diff HEAD | Sin riesgo grave identificado |
| Economy/MusicTasteTipPolicy.cs | Diff HEAD | Sin riesgo grave identificado |
| Farming/CropPlot.cs | Diff HEAD | Media condicional |
| Managers/CustomerManager.cs | Diff HEAD | Sin riesgo grave identificado |
| Narrative/V8/V8ConversationCoordinator.cs | Diff HEAD | Sin riesgo grave identificado |
| Phone/AndroidNowPlayingSource.cs | Nuevo | Sin riesgo grave identificado |
| Phone/CustomRadioManager.cs | Diff HEAD | Sin riesgo grave identificado |
| Phone/DeviceNowPlayingService.cs | Nuevo | Sin riesgo grave identificado |
| Phone/MusicProviders/AudiusProvider.cs | Diff HEAD | Sin riesgo grave identificado |
| Phone/MusicProviders/CcMixterProvider.cs | Diff HEAD | Sin riesgo grave identificado |
| Phone/MusicProviders/LocalMusicProvider.cs | Diff HEAD | Sin riesgo grave identificado |
| Phone/MusicProviders/LocalTrackMetadata.cs | Nuevo | Sin riesgo grave identificado |
| Phone/MusicProviders/MusicSearchCoordinator.cs | Diff HEAD | Sin riesgo grave identificado |
| Phone/MusicProviders/OpenverseProvider.cs | Diff HEAD | Sin riesgo grave identificado |
| Phone/UnifiedMusicHub.cs | Diff HEAD | Sin riesgo grave identificado |
| Phone/WindowsNowPlayingSource.cs | Nuevo | Sin riesgo grave identificado |
| Progression/ProgressionManager.cs | Diff HEAD | Sin riesgo grave identificado |
| Restaurant/ShiftSummaryService.cs | Diff HEAD | Sin riesgo grave identificado |
| Restaurant/Table.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/AlbumUI.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/CookStationUI.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/CraftingUI.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/CropSelectionUI.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/DaySummaryUI.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/EscapeRouter.cs | Nuevo | Sin riesgo grave identificado |
| UI/ExpansionUI.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/KitchenEquipmentView.cs | Diff HEAD | Baja condicional |
| UI/KitchenReferenceLayout.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/KitchenStationView.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/MainMenuController.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/Music/InGameMusicJukeboxUI.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/OrderBoardInitializer.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/OrderCardUI.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/PauseMenuUI.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/PhoneUIController.Apps.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/PhoneUIController.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/PhoneUIController.Mapa.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/PhoneUIController.Milagros.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/PhoneUIController.Missions.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/PhoneUIController.Multijugador.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/PhoneUIController.MusicUnified.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/PrologueController.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/UIFontHelper.cs | Diff HEAD | Sin riesgo grave identificado |
| UI/UIInputFocusGuard.cs | Diff HEAD | Sin riesgo grave identificado |
| Urban/VicunaGeoCityMapManager.cs | Diff HEAD | Sin riesgo grave identificado |
| Workers/WorkerController.cs | Diff HEAD | Sin riesgo grave identificado |
| Workers/WorkerProductionPlanner.cs | Diff HEAD | Sin riesgo grave identificado |

## Precompilación

python Reports/Dispatch/precompila.py finalizó con código 0.

    Assembly-CSharp: 0 errores (5 archivos nuevos)
    Assembly-CSharp-Editor: 0 errores (61 archivos nuevos)
    Jugador-PC: 0 errores (5 archivos nuevos)
    Jugador-Android: 0 errores (5 archivos nuevos)
