# FIX_PASS44 · 2026-12-18

## Amaro

El XML de pass44 muestra la primera divergencia en Idle_Down. El test 59 compara tasa, curvas, tiempos y nombres antes y después de BuildOutfitAnimator con la ruta original. Al iniciar esta tarea los 16 clips Normal apuntaban a la original fbd1e438a6849be49993723014fbcb08 y CharacterSO a la reconstruida 410f297dd945b8440b0a3dcb72c570c6. El informe AMARO_RIGHT ya estaba presente.

CharacterPipelineEditor resuelve la reconstruida de Amaro en la generación completa y directa de Normal. Si falta, conserva la ruta recibida. Reenlacé curvas y tablas de referencias de los 16 clips. Verifiqué en disco los 64 IDs contra la ficha y el meta, el orden por acción, los tiempos y las tasas. ChefBlack y ChefWhite quedaron intactos.

## Paseo del menú

Medí el primer alfa positivo de 560 celdas horizontales de 35 fichas, sin Juan como en el spawner. La cuadrícula y los IDs coinciden. Walk mantiene 6 px. Idle derecho tiene 3 px en amelia, carlos y nico, 4 en nikol, tori y zack y 5 en sebas y tomas. Tori también tiene 4 a la izquierda.

CheckPixels abre directamente el PNG y exige tanto el rectángulo exacto como la fila 6. Un desplazamiento del actor o del pivote no cambia esa lectura. Como medida temporal, menuIdleSolePixels registra ambos márgenes y HasMenuFrames deja fuera del paseo a esas ocho fichas. Se conservan las cinco obligatorias. La elegibilidad fuera del menú queda intacta. La prueba adicional Menu_SoleCalibrationMatchesSourceIncludingPendingSheets comprueba también las hojas pendientes. Para reincorporarlas hace falta corregir las celdas de origen y devolver sus márgenes a (6, 6). No se modificaron los PNG ni las aserciones existentes.

## Sillas

Verifiqué las ocho sillas verticales de 02_Restaurant por GameObject, rotación y GUID. Las cuatro del sur ya tienen 180° y chair_wood_back, las cuatro del norte 0° y chair_wood. La captura coincide con los dos dibujos, que comparten la silueta superior del respaldo. La variante trasera oculta el asiento. La diferencia visual seguirá siendo sutil con este arte.

El generador delega la orientación en UpdateChairFacing sin preasignarla. RestaurantBootstrap vuelve a orientar cada silla al enlazarla y elimina la imposición del frontal durante la migración. Chair.Start recalcula la orientación de las ya vinculadas. ChairFacing_RestoresDirectionalSpriteAfterLoad prueba ambos sentidos con el sprite inicial equivocado, giro lógico, flipX y rotación del transform. Sin edición de escena.

## Validación pendiente

Comprobaciones estáticas y lectura de imágenes únicamente. No ejecuté Unity. Quedan pendientes la compilación, EditMode y una captura posterior a la carga.