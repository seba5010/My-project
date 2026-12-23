# LAYOUT_R15 · 22 de diciembre de 2026

Las rutas de código parten de `Assets/_Projet/Scripts/`. Las referencias de escena corresponden a `Assets/_Projet/Scenes/02_Restaurant.unity`, leída como texto (SHA-256 abreviado 042049c3b006). Se resolvieron los GUID de mobiliario y pisos contra los metadatos locales.

## UAT 004

Corregí `Core/Editor/UatP0RegressionTests.cs:592-648`. La prueba construye la vista con `BuildReferenceView`, asigna una receta temporal e invoca `RenderSelectedRecipe` para crear también `Efficiency`. Mide las cuatro esquinas de cada RectTransform en coordenadas locales de `ReferenceComposition`. Exige dimensiones positivas, contención de Experimentar en MasteryPanel, separación vertical de Efficiency y DishCarousel y ausencia de intersección con ChooseHelper, ActorSelection, StartRecipe (botón Comenzar) y StartGoldRim. Conserva las comprobaciones reloj–Comenzar y Chef–Ayudante con medidas reales. Libera la vista independiente, el objeto de prueba y la receta.

En `UI/CookStationUI.cs:143-156,164-188,258-263,664-683,719` y `UI/KitchenReferenceLayout.cs:13-16,33-40`, las cotas de diseño actuales de Experimentar son X 1015–1235 e Y 552–600 desde arriba. Quedan 20 px hasta Efficiency y 15 px hasta el carrusel. Son cálculos de lectura del código, independientes de las aserciones. La prueba ya no usa X 1040 ni ancho 180.

## Cocina

Comparé `AGENTS.md:114-123` con `Building/KitchenLayoutPlan.cs:46-78`, `Core/Editor/RestaurantSceneSetupEditor.cs:509-530,627-679,1662-1666,2190-2223` y la escena. Los 15 módulos coinciden en ID, casilla y centro de mundo. Ocupan 24 casillas distintas según las dimensiones modulares de `Building/KitchenFurniturePresentation.cs:76-85`. La tabla indica X de origen, ancho entre paréntesis y línea de escena en el mismo orden. Los elementos decorativos se verificaron por Transform.

| Fila | Elementos | X (ancho) | 02_Restaurant.unity |
| --- | --- | --- | --- |
| 1 | Especiero, cocina a gas, freidora, parrilla | 8 (1), 9 (2), 11 (1), 12 (2) | 20740, 17562, 31724, 32565 |
| 1 | Mesón auxiliar, horno industrial, mesón sur | 14 (1), 15 (2), 17 (2) | 30938, 26922, 4565 |
| 1 | Base con vajilla, mostrador, carrito, planta | 19 (1), 20 (2), 22 (1), 23 (1) | 31906 y 9693, 26714, 30025, 21739 |
| 5 | Planta, fregadero, procesador, papelera | 8 (1), 9 (2), 11 (1), 12 (1) | 15015, 3927, 28438, 19425 |
| 5 | Mesa de amasado, mesón de preparación, congelador | 14 (2), 16 (2), 18 (1) | 6159, 5661, 13016 |
| 5 | Refrigerador, molino, microondas, planta | 19 (2), 21 (1), 22 (1), 23 (1) | 19710, 24866, 29557, 19064 |

- Las 48 celdas de y=2..4 y el acceso (13,5) quedan libres de mobiliario. La olla en `02_Restaurant.unity:17939` es un sprite sobre la cocina, sin huella de grilla ni BoxCollider2D. La puerta de (13,6) está en (-2.5, -5, 0), entre los tabiques de las líneas 8427 y 16661 (`02_Restaurant.unity:27625`, `RestaurantSceneSetupEditor.cs:584-586,2164-2166`).
- En (17,1) hay un `kitchen_worktop` de dos celdas, contiguo al horno industrial. No aparece horno a leña inicial. La reparación sustituye el horno anterior en `RestaurantSceneSetupEditor.cs:808-822`. La compra depende de exp_crops en `Building/BuildManager.cs:442-447`, cubierta por `Core/Editor/KitchenContinuityEditModeTests.cs:501-511`.
- **Diferencia con la letra de R15**. `AGENTS.md:117` pide 3×1 desde (20,1) y carrito en (22,1). La tercera celda coincidiría con el carrito. Conservé el mostrador 2×1 en X 20–21 y el carrito independiente en X 22, escala 0.18. Coinciden escena, catálogo, generador y prueba EditMode (`02_Restaurant.unity:26691,26713-26714,30025-30026`, `Assets/_Projet/Resources/Furniture/counter_delivery.asset:41-45`, `RestaurantSceneSetupEditor.cs:72-110,675-677,2464-2483`). Es la resolución documentada en `Reports/L4_12/COCINA/ORDEN_COCINA.md:7`.
- R15 no enumera el mesón compacto de (14,1) ni reserva esa celda como paso. Se conserva por continuidad entre parrilla y horno, según `Reports/L4_12/AGY/MUEBLES_UNIDOS_V2.md:17,22` y `Core/Editor/CharacterAndRestaurantVisualRegressionTests.cs:270-277`. No encontré otra divergencia que requiriera modificar el plano o el generador.

## Comedor y R18

`AGENTS.md:123,364-372` y `Reports/Dispatch/DECISION_COMEDOR_2026-12-17.txt:1` coinciden con `Building/DiningLayoutPlan.cs:28-29,166-203` y `Core/Editor/RestaurantSceneSetupEditor.cs:2560-2598`. Verifiqué las cuatro mesas 2×2 `table_wood` y las 16 `chair_wood` por referencia de mobiliario, casilla y vínculo attachedTable. No hay mesas de mantel, bistró ni caoba iniciales.

| Origen | Mesa en 02_Restaurant.unity | Cuatro sillas en 02_Restaurant.unity |
| --- | --- | --- |
| (11,9) | 18327-18328 | 12221, 31542, 31056, 24461 |
| (19,9) | 4381-4382 | 9248, 7942, 15510, 17019 |
| (11,12) | 5771-5772 | 2858, 13084, 9534, 5101 |
| (19,12) | 3455-3456 | 11140, 13248, 18053, 28342 |

La escena incluye tres cuadros y pizarra (`02_Restaurant.unity:13604,17102,18196,30533`). Las cuatro macetas usan el sprite de buganvilia con ficha de respaldo plant_potted (`02_Restaurant.unity:12849,17901,25572,27226`, `RestaurantSceneSetupEditor.cs:2609-2627`).

Conforme a `AGENTS.md:144-150`, Floor_Kitchen usa floor_kitchen_checker 16×6 y Floor_Dining usa floor_restaurant_wood 16×9, ambos a −30 (`02_Restaurant.unity:10039-10046,32799-32806`). Wall_Left, Wall_Right y Wall_Bottom están a −20 (`02_Restaurant.unity:22857,4842,15907`).

## Verificación

Roslyn del SDK .NET 10.0.401 con los archivos de respuesta de `Library/Bee/artifacts/1900b0aE.dag` y salidas aisladas en `obj/LayoutR15Roslyn/`. Editor referencia el juego recién compilado. Sin excluir fuentes.

| Ensamblado | Fuentes | Errores | Advertencias |
| --- | ---: | ---: | ---: |
| Assembly-CSharp | 386 | 0 | 32 |
| Assembly-CSharp-Editor | 353 | 0 | 2 |

Unity no se ejecutó. Las pruebas EditMode quedaron compiladas, sin ejecución. La revisión estática no valida navegación en juego ni renderizado. No se modificaron escenas, arte, fichas, plano ni generador.
