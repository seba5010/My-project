# Mesón norte de 02_Restaurant

En partida nueva, `BuildManager` sustituía el mesón de orden 2 por otro de orden 10. La batidora y los potes seguían en orden 3 con el anclaje anterior. Además, los pivotes inferiores incluyen 42 y 77 píxeles de margen transparente, respectivamente. La tabla con cuchillo forma parte de `kitchen_worktop_der` y alcanzaba la franja sombreada del canto.

## Cambios bajo Assets/_Projet

- `Scripts/Building/BuildManager.cs` líneas 62–86, 1752–1754, 1765–1770 y 1804. Conserva el mesón inicial y vuelve a enlazar los adornos al módulo frontal de (16,5) al reconstruir la cocina.
- `Scripts/Building/KitchenFurniturePresentation.cs` líneas 349–392, 457 y 580–588. Sube la tabla y su sombra 3 px en orden +1 y prolonga el canto con el mismo sprite. Sin cambios en PNG ni en la mesa de amasado.
- `Scripts/Core/Editor/RestaurantSceneSetupEditor.cs` líneas 148 y 491–497. Fija la vista `_back` usada para medir las bases. `ScenePositioningAndTilemapRepairEditor.cs` líneas 952–959, 968–969 y 1142–1143. Ajusta anclas y sockets con orden +2.
- `Scenes/02_Restaurant.unity` líneas 5683–5688, 9862, 20344, 29730, 29783, 29809–29811, 30440, 30493 y 30519–30521. Posiciones y órdenes serializados. La pasada `VillaDelChef.EditorTools.RestaurantSceneSetupEditor.RepairRestaurantSceneStations` reaplica los anclajes.
- `Scripts/Core/Editor/CharacterAndRestaurantVisualRegressionTests.cs` líneas 489–544. Nueva prueba de enlace, orden, apoyos y unión lateral.

## Verificación

Roslyn compiló juego y editor sin errores. La medición del alfa y la escena sitúa las bases a 9 y 10 px del borde trasero, antes del canto que comienza en la fila 11. El acero ocupa las dos casillas completas, a ras de la madera y con menos de un píxel de diferencia respecto al congelador. Se mantienen el pasillo y la iluminación. Quedan pendientes la prueba EditMode y la captura PlayMode en Unity.
