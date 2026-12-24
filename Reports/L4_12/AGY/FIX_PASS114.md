# FIX_PASS114

El [XML de la pasada 114](../pass114/editmode.xml) registra 2396 éxitos y tres fallos. Por indicación del usuario no ejecuté Unity. Queda pendiente confirmar los tres casos en EditMode.

## MainMenuAmbientDebugTests

Las tres hojas reconstruidas de Reinaldo (rnormal, rbchef y rnchef) tenían 8 px de margen inferior en las 64 celdas de cada ropa. Desplacé cada pose completa 2 px hacia abajo, de Y 119 a 121. Verifiqué con Python que invertir el desplazamiento recuperaba los bytes RGBA de cada celda y que los PNG finales de 512 × 2048 tienen 6 px de margen en las 192 poses. Sin recorte ni cambio de escala. Conservé Extended, originales, metadatos y menuIdleSolePixels.

Regeneré e inspeccioné la [tira QA con guía roja](../../../Temp/QA_V2/reinaldo/qa_strip_reinaldo.png). Actualicé los fotogramas 4–7 y 40–43 de cada ropa en la [lámina](lamina_reinaldo.png), conservando los retratos.

En los PNG normales comprobé las celdas 16–31 con alfa > 0 desde abajo, altura superior 100–126 y menos de 32 píxeles con alfa > 80 en la fila superior. Las 128 celdas cumplen la calibración de Menu_SoleCalibrationMatchesSourceIncludingPendingSheets. Reinaldo, gabriel, jerry, luis, luis_oscar, camilo y seba dan 6 px siempre. Sebas da 5 px en 24–27 y 6 en el resto, conforme a su ajuste (6, 5). Es la única excepción al criterio fijo de 6 px de CheckPixels. La transformación de la UI de Menu_UsesCompleteDirectionalFramesOnThePavement requiere Unity.

## FixTutorialGuiaEditModeTests

En ServeCustomer_IndicatorPointsToCookingStation_WhenDishIsReady, GetField buscaba currentRecipe con BindingFlags.NonPublic aunque CookingStation lo declara público. El operador ?. omitía SetValue y DisplayRecipe quedaba en null. RefreshServiceTarget busca DishReady con requireDish activo. FindStationInState descarta la estación porque TutorialManager.ProducesDish exige una receta existente sin outputIngredient. Sin otro objetivo se oculta la flecha.

Corregí la prueba con asignación directa a station.currentRecipe y una comprobación del registro tras OnEnable. SetUp guarda la lista original de estaciones y usa una nueva por prueba. TearDown restaura la original tras destruir los objetos temporales. Se mantienen las llamadas explícitas a Awake y OnEnable. OrderedTableCache consulta la escena en EditMode. No hizo falta cambiar producción. git diff --check del archivo pasó con aviso de conversión de LF a CRLF.
