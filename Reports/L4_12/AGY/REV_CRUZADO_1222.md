# REV_CRUZADO · Villa del Chef · 22 de diciembre de 2026

Revisión de los cuatro informes, el diff acumulado y las fuentes actuales. Las rutas de código parten de `Assets/_Projet/Scripts/`. Los números de línea corresponden a la copia revisada. El diff incluye trabajo concurrente y anterior. Por sí solo no identifica al autor de cada cambio.

| Agente e informe | Veredicto | Resultado |
| --- | --- | --- |
| Antigravity · QA_UI_R27 | OK | La nueva posición de Experimentar cabe. La prueba UAT usa valores antiguos. |
| Antigravity · QA_HUD_MOVIL | OK en PhoneUIController | Los textos respetan el bloqueo de ciudad. Hay un problema previo de concordancia entre la guía y las pruebas del dock. |
| subq · REV_RENDIMIENTO_MOVIL y FIX_RENDIMIENTO_UI | Corregido | Se corrigieron referencias obsoletas en HUD, radio y estación. |
| iceman · REV_PROLOGO_FLUJO | Corregido | Dos pruebas de recuperación habrían fallado. Se corrigió también la recuperación del paso final y del aviso inicial. |

## Antigravity · QA_UI_R27

- `Core/Editor/UatP0RegressionTests.cs:591-609` calcula constantes con X = 1040 y ancho 180. Pasa incluso si se desplaza el botón a una posición incorrecta. Comprobé aparte las cotas extraídas de `UI/CookStationUI.cs:150,164-183,256-259,703`. Experimentar ocupa X 1015–1235 e Y 552–600 dentro de MasteryPanel. Comenzar acaba en X 878 y ActorSelection en 945. Efficiency termina en Y 532, la tira empieza en 615 y su sombra en 616. Quedan 20 px arriba y 15 abajo en coordenadas del diseño. El cierre de respaldo y el fondo conservan los contratos de interacción en `UI/CookStationUI.cs:92-108,137,187`. No modifiqué la prueba.
- `UI/InventoryUI.cs:208,305,415-419,488-498` mantiene el cierre al frente y desactiva imágenes sin sprite. Los cambios de raycast y aspecto no modifican las bandas de texto ni la cuadrícula que comprueba `Core/Editor/ProductCardLayoutEditModeTests.cs:65-82,116-135`.
- `UI/OrderBoardUI.cs:268-294,340-344` tolera referencias ausentes y evita duplicar máscaras. El inicializador ya crea RectMask2D y asigna el viewport en `UI/OrderBoardInitializer.cs:272,297`. Las tres cotas de `Core/Editor/OrderPresentationEditModeTests.cs:112-139` coinciden con el cálculo actual. La máscara no cambia el tamaño del panel.
- `UI/RecipeMasteryUI.cs:450,502-516,558,625,719-723,764,859` conserva las alturas de tarjeta de 102 y 92 px porque el grupo no controla su altura. Summary termina a 76 px y las pestañas empiezan a 78. En `UI/PhoneUIController.RecipeBook.cs:249-271` la ficha bloqueada necesita 323 px incluyendo márgenes y espacios, dispone de 328 y usa crema sin papel. No encontré pruebas que exijan las alturas previas.

## Antigravity · QA_HUD_MOVIL

- `UI/PhoneUIController.cs:2917-2925,3013-3021,3035-3040` condiciona las ubicaciones y los saludos. Conserva la baldosa Mapa en `UI/PhoneUIController.cs:1295` y el bloqueo en `UI/PhoneUIController.Mapa.cs:155-168`. La cuadrícula de 16 aplicaciones sigue el contrato de `Core/Editor/PhoneLauncherHomeEditModeTests.cs:156-170`.
- **Problema documental fuera del cambio de textos.** La conformidad con R11 declarada en el informe es parcial. `AGENTS.md:107,113` pide Misiones en el dock. `UI/RestaurantHUDPresentation.cs:75-80,177-182` y `UI/HUDController.cs:241-245` usan Construir, Almacén e Inventario y ocultan Misiones. Es lo que exigen `Core/Editor/MobileLayoutEditModeTests.cs:257-267` y `Core/Editor/UatP0RegressionTests.cs:745`. Se mantuvo el comportamiento probado.

## subq · rendimiento y ciclo de vida

- **Corregido** en `UI/HUDController.cs:164-167,299-310,548-558`. El indicador booleano seguía verdadero después de destruir el gestor enlazado. Ahora la referencia de Unity controla el reintento de un segundo. BindOperatingManager ya actualiza la vista al suscribirse. El inicio y el clic conservan el enlace inmediato.
- **Corregido** en `UI/RadioElquiTimelineView.cs:25-54`. Reinicializar con otras etiquetas en el mismo segundo omitía escribir sus valores. Ahora se invalidan ambos segundos y el arrastre. Si desaparece el hub se busca la instancia vigente y, mientras falte, se deshabilita el slider y se limpian los tiempos anteriores. `Core/Editor/RadioElquiTimelineTests.cs:9-16` prueba FormatTime, sin cambios.
- **Corregido** en `UI/KitchenStationView.cs:15,127-150`. IProductionFeedback es una interfaz. Compararla directamente con null no detecta un componente destruido. Ahora se comprueba como UnityEngine.Object, se ocultan los controles sin estación u objeto y se busca un reemplazo como máximo una vez por segundo mientras falte. El Canvas se recupera si fue reemplazado. La cámara se valida en `Core/MainCameraCache.cs:13-21`.
- **OK** en `Restaurant/DoorController.cs:145-159`. El singleton tiene prioridad y la referencia de respaldo se comprueba antes de usarla. `UI/DaySummaryUI.cs:84-105,127-136,323-340` enlaza al habilitar e iniciar y reintenta si desaparece el gestor. `Core/Editor/DaySummaryUIEditModeTests.cs:92-104` lo enlaza explícitamente. Las comprobaciones de posición y fuente de `Core/Editor/MobileLayoutEditModeTests.cs:190-209` no dependen del sondeo.
- **OK** en `UI/OrderBoardUI.cs:156-170,219-232,307,326-327,435-444,563-570`. Los 0,25 s solo limitan el refresco periódico. Abrir y los eventos reconstruyen en el acto. Las tarjetas inicializan su contenido en `UI/OrderCardUI.cs:37-43` y `UI/OrderBoardUI.cs:639`. La prueba de estado vacío invoca RebuildOrderList y RefreshAllCards directamente en `Core/Editor/PapaTeOrdenesFixEditModeTests.cs:120-132`, sin esperar Update.

## iceman · prólogo

- **Corregido** en `UI/PrologueController.cs:584,1050-1060`. `UI/PrologueVisualController.cs:306-322` delega el reintento. El montaje de `Core/Editor/PrologoCargaSeguraEditModeTests.cs:62-85` parte del paso 0 sin panel de bienvenida. La condición exclusiva del paso 5 dejaba inactivo el botón que se exige activo en las líneas 191 y 237. Ahora se recupera el botón independiente. Con panel, un fallo al saltar desde pasos anteriores lo mantiene oculto y ShowStep lo reactiva al llegar al paso 5.
- **Corregido** en `UI/PrologueController.cs:142-145,200,524-526,1122-1125`. Cuando falla la redirección inicial, ShowStep ocultaba el aviso en el mismo arranque. El primer paso lo conserva y los cambios posteriores vuelven a limpiarlo, como requiere `Core/Editor/PrologoMejorasEditModeTests.cs:228-243`.
- Se conservan el bloqueo de doble entrada y la ruta de transición de EditMode en `UI/PrologueController.cs:205-219,1019-1034,1106-1112` y `UI/PrologueVisualController.cs:179-198`. La ruta real de carga inmediata no se ejecuta en EditMode.

## Verificación y alcance

- Roslyn C# 9 con SDK 10.0.401, referencias y símbolos de `Reports/L4_12/AGY/check_fusion`, enumeración actual de fuentes y referencia al juego recién compilado. Respuestas y logs en `Temp/RevCruzado1222/`. Juego con 386 fuentes, 0 errores y 75 advertencias. Editor y pruebas con 343 fuentes, 0 errores y 0 advertencias. Entre los cuatro archivos corregidos solo aparece CS0649 en `UI/PrologueController.cs:94`, campo de prueba asignado por reflexión.
- Comprobaciones independientes sobre el código fuente satisfactorias para las cotas de cocina, los tres tamaños de la pizarra y 15 aserciones literales de `Core/Editor/HUDFixEditModeTests.cs:24-41,66-80,123-130`. `git diff --check` sin errores en los cuatro scripts intervenidos.
- Unity, EditMode y PlayMode **no ejecutados**. No hay validación visual ni medición en dispositivo. La compilación no confirma por sí sola el resultado de NUnit.
- El diff incluye también audio de puertas, navegación de cocina y otras funciones del teléfono ajenas a los informes. No se revirtieron ni se atribuyeron a estos agentes. WorkerController figura en REV_RENDIMIENTO_MOVIL y quedó fuera por reserva expresa. Sin cambios en pruebas, archivos reservados, escenas, arte, assets, SaveData ni fórmulas.
