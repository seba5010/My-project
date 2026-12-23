# FIX_DUPLICADOS_AMARO · 18 de diciembre de 2026

## Cocina

En la [captura 49](../../QA_Capturas/16_cocina_runtime.png) se distinguen la tabla vertical y el cuchillo sobre el dibujo de amasado. La olla plateada de BasicPack se superpone con la olla animada de Unidos, cuyo asa y cuerpo oscuro quedan parcialmente visibles. No encontré una sartén independiente en la escena ni un prop separado de masa.

En 02_Restaurant desactivé los SpriteRenderer de Prop_Prep_CuttingBoard, Prop_Prep_ChefKnife y Prop_CookingPot. RestaurantSceneSetupEditor y las dos rutas de reparación de ScenePositioningAndTilemapRepairEditor aplican la misma lista de KitchenFurniturePresentation al generar, anclar y conectar decoraciones. Antes se dependía de forceRenderingOff en ejecución. Se conservan las referencias serializadas, sockets, herramientas funcionales, hornillas y el hijo Olla animado. No cambié el plano.

La prueba EditMode CharacterAndRestaurantVisualRegressionTests.RestaurantScene_IntegratedUtensilsStayHiddenAfterRepair verifica la escena, reactiva las tres decoraciones para simular una versión antigua, repara anclajes y sockets y comprueba que sigan ocultas y la batidora visible.

## Amaro

[Respaldo previo](../FRAMES/respaldo_amaro_1218/) · [Tira QA inspeccionada](../../../Temp/QA_V2/amaro/qa_strip_amaro.png) · [Medición inicial](../FRAMES/idle_integrado_1218.csv) · [Medición final](../FRAMES/idle_amaro_fix.csv)

Resolví las referencias de cada Idle mediante los clips y sus metadatos. Siguiendo AMARO_RIGHT, conservé la primera pose completa de cada dirección en los cuatro tiempos. En los perfiles de chef se conserva el pie adelantado original. La guía roja está inmediatamente bajo la suela en y local 121. Verifiqué por comparación RGBA las tres hojas completas contra el respaldo con solo las copias previstas en Idle. Las demás acciones permanecen idénticas.

| Atuendo | Máximo inicial | Máximo final |
|---|---:|---:|
| Normal | 15,3 % | 0 % |
| ChefBlack | 6,9 % | 0 % |
| ChefWhite | 7,4 % | 0 % |

Los 12 clips tienen desplazamiento del centroide y variación de límites de 0 px según python Reports/Dispatch/tools/medir_idle.py Reports/L4_12/FRAMES/idle_amaro_fix.csv.

Roslyn C# 9 compiló Assembly-CSharp y Assembly-CSharp-Editor sin errores con referencias de los proyectos locales. Por instrucción no se ejecutó Unity. Quedan sin verificar en motor la importación, la prueba EditMode y la vista de cocina en ejecución.
