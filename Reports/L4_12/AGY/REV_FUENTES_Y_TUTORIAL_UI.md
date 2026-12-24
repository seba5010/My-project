# Revisión de fuentes y tutorial móvil · 2026-12-24

Revisión estática de 02_Restaurant tras leer FIX_FUENTES_RECORTE.md y QA_FUENTES_MOVIL.md. Sin ejecutar Unity. Las medidas de Pillow con Resources/Fonts/Fredoka-Bold.ttf estiman el ajuste de uGUI.

## a) Tarjeta y saludos

CharacterCardUI.CreateProceduralCard llama a Bind y ConfigureCaption. Usa Wrap, Truncate y BestFit con mínimo 14. A 14 pt «En restaurante» mide 102 y «restaurante» 81. En StaffMenuUI (114×144) caben 102 en 110 útiles. En HelperIntroDialogUI (100×130) caben dos líneas en 96×37, con altura estimada de 2 × (14 + 4) = 36. El margen vertical es de una unidad. A 19 pt la palabra larga mide 103 y BestFit puede bajar hasta 14. Sin recorte demostrado. Falta comprobar el redondeo de Unity.

VendorUI no impone un máximo de dos líneas. Medí los nueve greetingDialogue de Resources/NPC por palabras a 394 de ancho, respetando saltos explícitos. A 14 pt los ocho comerciantes dan dos líneas y Matías 15. A 19 pt Amelia, Condimentos, Lucas y Sofía dan tres, los demás comerciantes dos y Matías 19. Tres líneas de 24 exceden los 58 disponibles. GreetingViewport usa RectMask2D, ScrollRect vertical y ContentSizeFitter para leer el resto. DialogueManager y Matías pueden sustituir el texto. No acorté los diálogos ni cambié el diseño. El desplazamiento efectivo queda pendiente de prueba visual.

## b) Legibilidad R28

En los scripts de UI y Core del flujo principal revisados, excluidos Editor y multijugador, no encontré asignaciones directas de fuente o mínimo BestFit inferiores a 14 ni divisiones tipográficas por escala o DPI. El XP de la escena figura a 12, pero la referencia 538790688 corresponde a xpText y HUDController aplica 14. PhoneUIController.AddFullText fuerza al menos 15. TutorialUI usa 20/15/18/15 y divide dimensiones de botones por escala. UIFontHelper.ScaleFontSize conserva como mínimo el tamaño base, por lo que por sí solo no garantiza 14 para entradas menores. No se certifican prefabs alternativos ni todos los estados dinámicos.

## c) Tutorial y HUD

RestaurantHUDPresentation reserva hasta 140 px arriba y 68 abajo en móvil apilado. TutorialUI reserva ceil(145/s) y ceil(96/s) unidades para escala s inferior a 1. Con CanvasScaler 1920×1080 y ajuste 0,5, s = √(ancho × alto / 2073600). Cálculos con padre de pantalla completa y sin recortes de área segura.

| Formato | Pantalla | s | Alto disponible entre reservas en unidades | Alto mínimo por botones |
|---|---|---:|---:|---:|
| 16:9 | 1280×720 | 0,667 | 718 | 168 |
| 19,5:9 | 1560×720 | 0,736 | 649,3 | 156 |
| 4:3 | 960×720 | 0,577 | 828,1 | 190 |
| 16:9 | 640×360 | 0,333 | 357 | 300 |

Caso geométrico reproducible a 640×360 con panel mínimo de 300 unidades (100 px) y objetivo central a 200 px del borde superior. Los intervalos 145–245 y 164–264 cubren el objetivo. El antiguo tercer candidato empezaba a 16 unidades (5,3 px), dentro de la cabecera de 140 px. Es una colisión demostrable para esa entrada, sin confirmar qué paso real sitúa ahí el objetivo.

En Assets/_Projet/Scripts/UI/TutorialUI.cs retiré los dos candidatos a 16 unidades. Si las dos posiciones cubren el objetivo, se conserva la superior y el objetivo puede quedar oculto. La inferior exige espacio para ambas reservas. Limité el desplazamiento superior al recorrido disponible en el padre. Si el alto real no excede la columna de espacio disponible, las dos posiciones quedan dentro de pantalla y despejan esas bandas. El ancho de 880 cabe en los cuatro casos. El alto depende de preferredHeight. Si supera el espacio disponible, no se garantiza despeje simultáneo. Quedan por comprobar en Unity los textos dinámicos, áreas seguras y redondeos.

## Verificación

python Reports/Dispatch/precompila.py terminó con código 0. Assembly-CSharp, Assembly-CSharp-Editor, Jugador-PC y Jugador-Android dieron 0 errores cada uno. git diff --check de TutorialUI.cs sin incidencias. Únicos cambios propios en TutorialUI.cs y este informe.
