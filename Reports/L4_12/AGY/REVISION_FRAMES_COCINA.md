# Villa del Chef · Revisión de frames y cocina

21 de diciembre de 2026 · Revisión estática para decisión del dueño

**Prioridad artística**. Revisar primero los cuerpos dobles o cortados de cocina y servicio, la conversación de Dana y las franjas del uniforme blanco. Hay poses equivocadas aun cuando el clip y el controlador apuntan a la fila contractual. Conservar los originales hasta decidir cada caso.

**Prioridad de distribución**. Los 15 módulos del plano están en su sitio. El corredor tiene 48 casillas libres de mobiliario y de colisiones sólidas serializadas. R15 asigna la casilla (22,1) tanto al extremo del mostrador de tres casillas como al carrito. La escena usa dos casillas para el mostrador y evita el conflicto.

## Alcance y lectura de la evidencia

- Leí AGENTS.md, en particular la regla 4, R10, R15, R18 y §§4.5 y 4.7, y `Assets/_Projet/Documentation/SPRITESHEET_INGESTION_GUIDE.md`. Contrasté REV_PERSONAJES, FRAMES_UNIFORMES, FRAMES_SALTOS, FRAMES_MARCHA, FRAMES_ARTE, FRAMES_SEBAS y PERSONAJES_LUIS en esta carpeta con los archivos actuales y [fix_1219](../FRAMES/fix_1219/). Los conteos históricos corresponden a otras versiones.
- Las rutas de juego parten de `Assets/_Projet/`. Para cada ID, **R, N, B** son `Generated/CharacterSprites/<id>/movimientos_{rnormal,rnchef,rbchef}_reconstructed.png` en ese orden. N significa chef negro y B chef blanco. **E** es `Extended/movimientos_extended_reconstructed.png` dentro de la misma carpeta. Número de celda desde cero, de izquierda a derecha y de arriba abajo. Ejemplo, N41 de Duvan es la segunda pose de Cook_Left en su hoja negra.
- Los enlaces de la tabla individual abren las tiras nuevas de `Temp/QA_V2/<id>/qa_strip_<id>_revision_1221.png`. Abrir al 100 %. Cada bloque mide 512 × 2048 más el encabezado común de 24 px. Línea roja detrás de la pose en Y local 121. Temp es efímero y puede vaciarse al cerrar el editor.
- Medí todas las celdas activas a resolución nativa de 128 × 128 y revisé visualmente el conjunto por hojas y recortes 1:1 de las acciones, con ampliación de la revisión en casos dudosos. La inspección visual individual a 1:1 fue por muestreo. Los índices citados son evidencia localizada, sin garantía de detectar cada defecto sutil. No ejecuté Unity ni evalué movimiento, físicas o renderizado en vivo. Ningún cambio en Assets.

## A · Elenco

### Alta · Anatomía, continuidad y vestuario

| Archivo y personaje | Evidencia visible | Arreglo propuesto para aprobación |
|---|---|---|
| andres_arica N/B32,40–47, mauricio N32–39 y N40/44, andrea B32–39, bastian B32 y B36–39, dafne B32–36, diego_vallenar B32–35 | Quedan manos de reposo bajo los brazos que cocinan, cortes horizontales o un segundo torso. Andrés incluso tiene los pies de un cuerpo pequeño sobre el inferior. Mauricio cambia de escala y orientación dentro de un mismo ciclo. | Recomponer por dirección desde el material fuente. Conservar únicamente piernas y calzado compatibles bajo la cintura, con ojos y coronilla alineados al reposo. Revisar también las transiciones laterales. |
| duvan N41, N57–58 y B56–59 | Botas a media altura sobre otro par de piernas, con un fragmento de mano en servicio. La bandeja blanca recupera camiseta y pantalón corto de calle. B20–23 y B28–31 apoyan en Y114–115 mientras quedan residuos aislados en otros frames. | Separar los cuerpos, elegir la chaqueta correcta para servicio y comparar suelas después de limpiar los residuos. Conservar ambos controladores. |
| dana E48–63 | Talk recorta los pies de frente y las piernas de espaldas y de perfil. En E60–63 aparecen zapatos separados encima del pelo. | Volver a segmentar la fuente por columna, recuperar las piernas de cada pose y controlar las fronteras de fila. |
| nico R/N/B36–39, maty_hermano E44–47, tori N/B32 y 34 | Nico tiene una franja transparente entre torso y zapatos. Maty pasa de sentado con piernas en Eat_Left a un busto agrandado al comer hacia la derecha. Tori alterna dos escalas y superpone el cuerpo de reposo. | Recuperar la unión anatómica y usar el mismo tamaño de cabeza que en la dirección opuesta. Comprobar la postura sobre la silla. |
| benja_bacaba, camilo, diego_serena, erin, mario, maty_hermano, nico, rafa, seba, sebas y tori, especialmente B0, B20, B32, B36, B40 y B57 | Áreas blancas con límite horizontal atravesando ropa, mochila, brazos, sartén o plato. Se distingue bien en Camilo B40, Diego Serena B20, Mario B32 y Seba B8. En varios N aún se reconoce la ropa normal oscurecida. | Comparar con el uniforme aprobado de cada persona. Delimitar tela, botones y mangas individualmente, proteger manos y utensilios. Ningún recoloreado en lote. |
| bastian B40–47, diego_vallenar B40/44, jorge B57, millaray B32/40, nikol B32/40, zack B57 | El blanco invade metal o bandeja, o deja cortes y manchas. En Millaray incluso cambia el interior de la sartén respecto de R y N. | Revisar las máscaras de esas poses y recuperar el objeto desde la versión correspondiente. |
| bruno R56–59, lucas R40–47 y 56–59, tori R/N/B58 | Suelas sobre fragmentos oscuros separados. Lucas tiene restos de pelo debajo del plato y el cabello superior cortado. La última fila con alfa da un falso apoyo. | Aislar el cuerpo antes de medir la base, recuperar el borde superior y alinear el pie de apoyo. Preservar el pie levantado de la marcha. |

### Alta · La orientación que se dibuja difiere de la solicitada

| Personaje y archivo | Evidencia | Propuesta |
|---|---|---|
| amaro, andres_arica y bastian N/B40–47, belial N40–47 | Cook_Left empieza hacia la derecha y Cook_Right hacia la izquierda. En Belial B los dos perfiles sí se distinguen en el sentido esperado. | Validar el intercambio de las secuencias laterales completas solo donde las cuatro poses concuerden. Resolver primero la anatomía. |
| dana N/B40–47, mauricio N40–47, duvan N40–47 | Dana mira a la derecha en 40–42, izquierda en 43–46 y derecha en 47. Mauricio alterna lados y escalas. Duvan incluye teléfono y brazos cruzados en Cook_Right. | Elegir las poses una por una. Intercambiar dos filas completas mantendría giros o acciones ajenas. |
| andres_arica E40–47 y E56–63, seba E40–47, bastian y nikol E56–63 | Eat o Talk izquierdos miran a la derecha y viceversa en los ciclos indicados. | Validar los dos perfiles, sincronizar `frames` y los dos clips por acción. |
| seba E26/30, zack E20–23 | Seba gira al lado contrario en el ápice de ambos saltos. Zack salta hacia arriba de perfil izquierdo salvo en E22, que sí muestra la espalda. | En Seba probar 30 como ápice izquierdo y 26 como derecho. En Zack recuperar despegue y aterrizaje de espaldas. |
| millaray E56–63, sebas E57/59, tori E56–63 | Millaray invierte 56–58 con 60–62, pero 59 y 63 ya terminan en el lado esperado. Sebas alterna derecha e izquierda al hablar hacia la izquierda. Tori cambia de derecha a izquierda y vuelve en el mismo gesto. | Corregir por pose conservando el gesto. En Sebas repetir 58 eliminaría la mano abierta. |

### Media · Cobertura, escala y acceso

- **Bandeja en los 36 personajes**. Los 94 controladores reutilizan `Carry_Serve.anim` en Carry y Serve. Cada uno recorre 56–59 sin selector cardinal. Ejemplos visibles de frente y perfil dentro del mismo ciclo en Alex y Lucas, o de frente en Elena. `Scripts/Core/CharacterAnimationUtility.cs` trata CarryServe como estado sin dirección y `Scripts/Core/Editor/CharacterPipelineEditor.cs` pide Down. No hay cuatro recorridos independientes que certificar. Para exigirlos, definir cuatro secuencias por traje y un selector direccional, con aprobación del arte faltante.
- **Salto de Diego Serena**. El clip y el conjunto izquierdos usan 24,26,26,27. A la derecha usan 31,29,30,31. E25 y E29 son idénticos y miran a la derecha, E28 mira a la izquierda. La selección actual evita esos giros a costa de repetir el ápice izquierdo y reutilizar el aterrizaje derecho. Proponer una fase ascendente izquierda y una salida derecha propias.
- **Fichas seleccionables**. En `Resources/Characters/{camilo,seba,sebas}.asset` faltan ambas vistas previas de chef. En Tori falta la negra. `Scripts/ScriptableObjects/CharacterSO.cs` líneas 566–580 y 607–620 puede devolver otro traje si se permite la sustitución y considera incompleto un traje sin preview. Vincular retratos aprobados. Los animadores sí existen. Andrés Arica usa `andres_rbnormal.png` como preview blanco, pero el clip blanco usa B. Verificar la imagen antes de normalizar el nombre.
- **Siete fichas de cobertura limitada**. Amelia, Bruno, Elena, Lucas, Marina, Sofía y Tomás tienen exclusivamente R y los tres indicadores de jugador, ayudante y cliente en cero. Carecen de N, B, E, sus clips y conjuntos. No asumir que una ficha desactivada para esos roles deba habilitarse. Si se amplían sus roles, preparar los recursos antes. Las siete copias `movimientos_<id>_rnormal_reconstructed.png` difieren en píxeles de R y no son la hoja usada por sus clips normales.
- **Escena de arranque**. `Scenes/02_Restaurant.unity` desde línea 32169, PlayerAvatar_Chef tiene Belial y su controlador negro, pero conserva el sprite inicial `Generated/CharacterSprites/belial/movimientos_rnchef_normalized.png`, fileID `-2030519359901745227`, rect 66 × 114 y alineación 0 centrada. El controlador usa la reconstruida de pivote inferior. `Scripts/Characters/CharacterAppearanceController.cs` reasigna y evalúa el Animator de inmediato. Hay riesgo de salto en previsualización o antes de la evaluación. Proponer el mismo N0 para el sprite inicial tras validarlo.
- **Altura**. El ajuste en `CharacterAppearanceController.cs` líneas 104–136 usa la altura del rectángulo. A 128 px y 16 PPU la escala objetivo es 0,15. Una diferencia dibujada de 10 px sigue representando 0,094 unidades aproximadamente. Comparar dentro de cada personaje antes de igualar alturas entre personas.


### Baja · Fuentes y mantenimiento

- En `Art/Characters/Friends/` hay 29 carpetas de personajes y 151 PNG. 148 tienen PPU 16. Las fuentes de Alex `movimientos_rnchef.png` y `movimientos_rbchef.png` y de Amaro `movimientos_rbchef.png` tienen 28,736841 por excepción explícita de `Scripts/Core/Editor/PixelArtAssetPostprocessor.cs`. Los 151 indican Point y compresión predeterminada 0. Las fuentes van desde hojas sin segmentar hasta cortes irregulares. En Mario `movimientos_rnormal (2).png` y Zack `movimientos_r{b,n}chef.png` hay modo múltiple sin entradas de sprite. Camilo y Millaray tienen retratos sin hoja de movimiento en Friends. Belial conserva variantes singular y plural. Documentar la fuente válida por personaje antes de regenerar. El contrato de 64 no se extrapola a esas fuentes ni a `*_normalized.png`.
- Los 64 nombres efectivos de cada hoja E coinciden con sus internalID en `nameFileIdTable`. Esa tabla también guarda nombres históricos y suma 138–143 entradas. Contar los rectángulos de `spriteSheet.sprites` para evitar falsos positivos. Mantener los GUID e identificadores vigentes.
- Luis y Luis Óscar siguen como candidatos de `Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/` según [PERSONAJES_LUIS](PERSONAJES_LUIS.md). No tienen ficha, controlador ni carpeta de elenco en los tres inventarios auditados. No se cuentan como personajes integrados.

### Lo que está correcto en el elenco

1. **Importación**. Las 94 hojas principales y 29 E usadas miden 512 × 2048. Las 123 y las siete copias adicionales cumplen modo Multiple, tipo Sprite, PPU 16, Point, compresión predeterminada 0, alfa de transparencia activo y 64 cortes. Cada sprite lleva alineación 7 y pivote (0,5 · 0). Para fila y columna desde cero, el rectángulo es `(col*128, (15-row)*128, 128, 128)`. No se usó el pivote global de la textura para juzgar los sub-sprites.
2. **Referencias**. Las 36 fichas `Resources/Characters/<id>.asset` tienen ID consistente y 64 entradas ordenadas en normalMovementSprites. Los 94 controladores en `Art/Animations/Characters/<id>/{Normal,ChefBlack,ChefWhite}/` referencian sus 16 clips locales. Los árboles Idle, Walk y Cook apuntan a cada dirección en su eje. Los 1.504 clips principales usan los cuatro GUID/fileID esperados por fila. Ninguna mezcla de hojas de chef en los controladores actuales de Duvan, Mauricio, Sebas o los demás. Tori sí tiene los tres controladores. En los 1.968 clips de personaje, las claves de m_Sprite coinciden con pptrCurveMapping.
3. **Extended**. Cada `Resources/CharacterExtendedAnimations/<id>.asset` enlaza su textura, sus 16 clips de `Generated/CharacterSprites/<id>/Extended/Animations/<id>_<acción>_<dirección>.anim` y los mismos 64 pasos que esos clips, incluidas las excepciones de salto. El reproductor `Scripts/Characters/CharacterExtendedAnimationPlayer.cs` líneas 41, 66 y 93 usa GetFrames. Las acciones viven fuera del controlador de locomoción. Se verificaron los 464 clips y sus conjuntos.
4. **Remapeos vigentes**. Camilo, Diego Vallenar, Erin y Rafa usan izquierda 24,25,30,27 y derecha 28,29,26,31. Dafne usa 28–31 a la izquierda y 24–27 a la derecha, coherente con su dibujo. Diego Serena se detalla arriba. Son los únicos 12 clips fuera de la secuencia lineal. Camilo y Rafa conservan salida y aterrizaje del lado correcto. En Erin los ápices se parecen mucho, conviene revisar el gesto en movimiento antes de cambiarlo.
5. **Contenido**. Se midieron 7.872 celdas de las hojas que alimentan clips, sin vacías y sin alfa ≥128 en el borde exterior. Los cortes internos de pelo, extremidades y ropa sí son visibles. Hubo 7.580 imágenes distintas y 292 repeticiones extra al comparar RGBA con RGB transparente neutralizado. Se distribuyen en 244 de reposo, 18 de marcha, 17 de cocina, 2 de servicio, 2 de salto, 1 de sentarse y 8 de otras acciones. Ninguna coincidencia exacta cruzó de hoja o personaje. Hay 26 ciclos de reposo con las cuatro poses idénticas. Una pose sostenida puede ser deliberada.

### Contraste de las 20 propuestas específicas de fix_1219

| Archivos de la propuesta | Comparación con Assets y recomendación |
|---|---|
| Bruno, Elena, Marina, Mauricio y Sofía, PNG R | Coinciden píxel por píxel. No volver a aplicar. Persisten algunos defectos distintos a los corregidos. |
| Amelia, PNG R | Difiere en 8–23 y 27–31. Revisar la [comparativa](../FRAMES/fix_1219/amelia/qa_strip_amelia.png) por el borde del sombrero y el apoyo de R16. La propuesta tampoco modifica 24–26. |
| Lucas, PNG R y Walk_Left/Right, Tomás, Walk_Left/Right | Lucas ya mira a izquierda en 20–23 y a derecha en 28–31, igual que Tomás. El PNG invierte solo 20–23 de Lucas. Los cuatro clips candidatos intercambian filas completas. Conservar los actuales. |
| Camilo, Erin y Rafa, seis jump_left/right | Las propuestas intercambian las dos filas enteras. Difieren de los remapeos parciales vigentes y cambiarían también el despegue y el aterrizaje. Descartar ese intercambio. |
| Sebas, tres Cook_Right | 44–47 actuales miran a la derecha con utensilio. 48–51 de la propuesta normal son Think. En ChefBlack el GUID empieza en 0cb1fa05 (N) pero el primer fileID −4346464327861929618 pertenece a B48. En ChefWhite el GUID empieza en 55e9d14d (B) y 5643042433033816443 pertenece a N48. Los ocho pares de chef propuestos no resuelven en su respectivo .meta. Conservar los clips actuales y revisar solo la cadencia. |

### Fichas individuales

En cada fila rige la comprobación común anterior. **Completo** indica R/N/B/E, no aprobación artística. **Solo R** cubre reposo, marcha, cocina y servicio normal, sin las otras hojas. Los enlaces apuntan a la QA local.

| ID | Cobertura | Prioridad y revisión propuesta |
|---|---|---|
| [alex](../../../Temp/QA_V2/alex/qa_strip_alex_revision_1221.png) | Completo | Media. B20 y B24 ya distinguen los dos lados. Revisar las motas junto al plato N57 y la transición entre frente y perfil. |
| [amaro](../../../Temp/QA_V2/amaro/qa_strip_amaro_revision_1221.png) | Completo | Alta. Inversión al cocinar N/B. Los doce reposos son fijos, incluso el paso abierto de N/B16. E13 ya mira a derecha. |
| [amelia](../../../Temp/QA_V2/amelia/qa_strip_amelia_revision_1221.png) | Solo R | Media. R16 llega a Y117. Revisar el sombrero con la propuesta antes de aceptar 27–31. |
| [andrea](../../../Temp/QA_V2/andrea/qa_strip_andrea_revision_1221.png) | Completo | Alta. Retirar los brazos adicionales en B32–39. B16 sostiene un paso en reposo. |
| [andres_arica](../../../Temp/QA_V2/andres_arica/qa_strip_andres_arica_revision_1221.png) | Completo | Alta. Corregir doble cuerpo, perfiles de cocina y E de comer y hablar. Revisar B13 y el contorno del pelo en N20. |
| [bastian](../../../Temp/QA_V2/bastian/qa_strip_bastian_revision_1221.png) | Completo | Alta. Corregir escala y manos B32–39, perfiles de cocina y conversación. B33 crece bruscamente desde B32. |
| [belial](../../../Temp/QA_V2/belial/qa_strip_belial_revision_1221.png) | Completo | Alta. Revisar Cook izquierdo y derecho en N, conservar B. La fuente singular adicional no afecta al enlace actual. |
| [benja_bacaba](../../../Temp/QA_V2/benja_bacaba/qa_strip_benja_bacaba_revision_1221.png) | Completo | Alta. El blanco corta la mochila, el torso y el bol. N/B16 congelan un paso largo, seleccionar una postura de reposo. |
| [bruno](../../../Temp/QA_V2/bruno/qa_strip_bruno_revision_1221.png) | Solo R | Alta. En R12 los pies terminan planos y en R56–59 hay restos inferiores. Mantener el ajuste de altura de marcha ya integrado. |
| [camilo](../../../Temp/QA_V2/camilo/qa_strip_camilo_revision_1221.png) | Completo | Alta. Recuperar blanco sin tapar la sartén y resolver previews. Conservar saltos parciales. |
| [carlos](../../../Temp/QA_V2/carlos/qa_strip_carlos_revision_1221.png) | Completo | Media. N/B40–47 tienen dos poses distintas por lado, casi de frente. R40/44 terminan en pantalón sin zapatos visibles. Revisar el apoyo y la cadencia. |
| [conny](../../../Temp/QA_V2/conny/qa_strip_conny_revision_1221.png) | Completo | Baja. Perfiles y salto distinguibles. Revisar únicamente que la textura más suave de B conserve la misma nitidez que N. |
| [dafne](../../../Temp/QA_V2/dafne/qa_strip_dafne_revision_1221.png) | Completo | Alta. B32–36 superpone extremidades. Mantener el intercambio de saltos, coherente con la fuente. |
| [dana](../../../Temp/QA_V2/dana/qa_strip_dana_revision_1221.png) | Completo | Alta. Priorizar piernas y zapatos de Talk, después orientar los dos ciclos laterales de cocina de chef. |
| [diego_serena](../../../Temp/QA_V2/diego_serena/qa_strip_diego_serena_revision_1221.png) | Completo | Alta. B conserva una franja negra superior y blanco sobre el bol. R56/57 tienen coronilla plana. Falta fase de salto izquierda distinta. |
| [diego_vallenar](../../../Temp/QA_V2/diego_vallenar/qa_strip_diego_vallenar_revision_1221.png) | Completo | Alta. Revisar brazos superpuestos B32–35 y franja de B40/44. Conservar el remapeo del ápice. |
| [duvan](../../../Temp/QA_V2/duvan/qa_strip_duvan_revision_1221.png) | Completo | Alta. Corregir N41 y servicio doble. En B el pie se eleva y en servicio cambia a pantalón corto. |
| [elena](../../../Temp/QA_V2/elena/qa_strip_elena_revision_1221.png) | Solo R | Alta. R36–39 ya apoyan en Y121. R44–47 y R56–59 pierden parte del pelo sobre las gafas. Recuperar la coronilla. |
| [erin](../../../Temp/QA_V2/erin/qa_strip_erin_revision_1221.png) | Completo | Alta. Revisar blanco en torso y sartén B32/40 y pasos B20. Mantener el despegue actual. |
| [jorge](../../../Temp/QA_V2/jorge/qa_strip_jorge_revision_1221.png) | Completo | Media. Revisar franja de B57 y borde del pelo en B37. Las marchas muestran perfiles opuestos. |
| [juan](../../../Temp/QA_V2/juan/qa_strip_juan_revision_1221.png) | Completo | Media. N40–43 tienen una primera línea de 41–44 píxeles opacos en el cabello. Revisar el corte y el cambio de proporción de E41 a E45. |
| [lucas](../../../Temp/QA_V2/lucas/qa_strip_lucas_revision_1221.png) | Solo R | Alta. Conservar las marchas. Recuperar pelo y quitar los restos bajo las botas al cocinar y servir. |
| [marina](../../../Temp/QA_V2/marina/qa_strip_marina_revision_1221.png) | Solo R | Baja. R56–59 ya apoyan cerca de la guía. Conservar la reparación y verificar al reproducir la transición con el gorro. |
| [mario](../../../Temp/QA_V2/mario/qa_strip_mario_revision_1221.png) | Completo | Alta. Comparar B32/36/40 con R. Corregir la franja que invade bol, espalda y mano sin perder las piernas reconstruidas. |
| [maty_hermano](../../../Temp/QA_V2/maty_hermano/qa_strip_maty_hermano_revision_1221.png) | Completo | Alta. Reconstruir el cuerpo sentado E44–47 y las mangas blancas en B20 y B40. |
| [mauricio](../../../Temp/QA_V2/mauricio/qa_strip_mauricio_revision_1221.png) | Completo | Alta. N32–47 conserva manos, escalas y lados incompatibles. R57=59, ambos con corte superior. Revisar también residuos inferiores en R32. |
| [millaray](../../../Temp/QA_V2/millaray/qa_strip_millaray_revision_1221.png) | Completo | Alta. Corregir Talk por pose y separar sartén de la ropa blanca. Conservar la dirección final de E59 y E63. |
| [nico](../../../Temp/QA_V2/nico/qa_strip_nico_revision_1221.png) | Completo | Alta. Cerrar la separación de piernas de 36–39 en los tres trajes y corregir la banda blanca. |
| [nikol](../../../Temp/QA_V2/nikol/qa_strip_nikol_revision_1221.png) | Completo | Alta. El sombrero permite confirmar inversión de Talk. Revisar manchas de B32/40 y conservar los perfiles de marcha. |
| [rafa](../../../Temp/QA_V2/rafa/qa_strip_rafa_revision_1221.png) | Completo | Alta. Corregir el límite horizontal de B5/20/32. La secuencia de salto actual mantiene la orientación del despegue. |
| [seba](../../../Temp/QA_V2/seba/qa_strip_seba_revision_1221.png) | Completo | Alta. E11 repite E8 de pie y rompe el final sentado, E26/30 y Eat giran. Revisar B y previews. |
| [sebas](../../../Temp/QA_V2/sebas/qa_strip_sebas_revision_1221.png) | Completo | Alta. E57/59 cambian de lado. Revisar B y previews. En R/N/B44–47 hay dos pares duplicados, pero el perfil es derecho. |
| [sofia](../../../Temp/QA_V2/sofia/qa_strip_sofia_revision_1221.png) | Solo R | Media. R12–15 muestran borde plano en la coronilla. R32 termina en vestido sin pies visibles. Recuperar el contorno. |
| [tomas](../../../Temp/QA_V2/tomas/qa_strip_tomas_revision_1221.png) | Solo R | Baja. Conservar R20–23 y R28–31. El gorro blanco forma parte de R, no acredita otro controlador. |
| [tori](../../../Temp/QA_V2/tori/qa_strip_tori_revision_1221.png) | Completo | Alta. Revisar alternancia de escala frontal, residuos bajo 58, B y orientación de Talk. Completar preview negra. |
| [zack](../../../Temp/QA_V2/zack/qa_strip_zack_revision_1221.png) | Completo | Alta. Corregir Jump_Up. En 40/44 de los tres trajes domina la vista frontal con olla. Acentuar el perfil y revisar B57. |


## B · Cocina de 02_Restaurant

Referencias de línea a `Scenes/02_Restaurant.unity`, `Scripts/Building/KitchenLayoutPlan.cs` (Slots), `Resources/Furniture/<id>.asset` y scripts de presentación. Coordenadas de centro calculadas con origen (−16,−12), celda 1 y ancho modular real. Para ancho 2 el centro queda media unidad a la derecha del centro de la casilla inicial.

### Media · Decisiones sobre el plano

| Ubicación | Evidencia | Arreglo propuesto |
|---|---|---|
| Despacho, DeliveryCounter L26881 y Prop_CartService L29999 | R15 pide 3×1 desde (20,1), que ocuparía 20–22. `counter_delivery.asset` tiene sizeX y kitchenModuleWidth 2, profundidad 1. `KitchenFurniturePresentation.cs` líneas 78–81 prioriza ancho explícito sobre el valor de reserva 3. Centro real (5,−10,5), caja de ancho 1,4 y frente unido de 64 px. Carro en 22 y planta en 23. | Recomiendo formalizar 2×1 en R15 si se conserva el carrito. Para exigir tres casillas habría que redistribuir el despacho y revisar sprite, colisión y punto de servicio juntos. Ampliar solo el SO ocuparía el sitio del carrito. |
| Sur, Station_MesonAuxiliar L30784 | R15 no enumera el compacto en (14,1). El plano y la escena sí. Cierra la separación entre la parrilla 12–13 y el horno industrial 15–16. | Registrar la excepción en R15 si se aprueba la continuidad actual. No hay invasión del corredor. |
| Reordenación, `KitchenLayoutPlan.TryArrange` | Hay dos slots con el mismo ID kitchen_worktop, primero sur y luego norte. FirstOrDefault distingue por ID y uso, sin preferir la fila original. Si los dos llegan en orden inverso podrían permutarse los anfitriones y sus accesorios. Los elementos fuera de Slots se vuelven a registrar donde estaban. | Preferir coincidencia de ID y celda, luego fila, antes del primer candidato libre. Validar el resultado incluyendo la mesa con batidora y los objetos adicionales. Riesgo del reordenamiento, sin evidencia de permuta en el archivo actual. |

### Baja · Ajustes visuales para comprobar

- **Papelera y carrito**. Los renderizadores raíz están apagados. Los hijos FloorVisual L32995 y L20332 están activos. Con rect y pivote de cada sprite, transformaciones acumuladas y alfa >0, la papelera cubre aproximadamente X −4,038…−3,170 e Y −7,037…−6,084. Sobresale 0,037 hacia la fila 4. El carrito cubre X 5,999…7,005 e Y −10,967…−9,988. Ambos rozan el límite visual, sin bloquear el paso. Revisar el contacto bajo zoom antes de moverlos. El orden 6 de la papelera coincide con el del jugador y merece una prueba de cruce.
- **Preparación**. Los límites rectangulares de contenedores y batidora se cruzan en X 1,438…1,683. Al proyectar los recortes reales de BasicPack en la posición guardada a 800 px por unidad, las máscaras con alfa ≥128 comparten cero píxeles. La batidora alcanza X 2,123, algo sobre el extremo X 2 del mesón. Verificar con el arcón ya calibrado. Ambos tienen el mismo host 302683207 y desplazamiento de orden +2. Si hubiera roce en juego, ajustar el anclaje de la batidora.
- **Especiero**. La raíz está en (−7,45, −10,5) y el borde opaco inferior guardado ronda −10,678 frente a −10,94 del mobiliario. `Scripts/Restaurant/KitchenPropFunctionsInstaller.cs` centra el dibujo en X −7,5 y compensa las filas transparentes al instalarse desde RestaurantBootstrap L93. Comprobar después de la instalación antes de corregir el desplazamiento en la escena.
- **Aparición**. PlayerAvatar_Chef L32169 se guarda en (−2,5, −8), distinto de PlayerSpawnWorld (−3,5, −8,5) del plano L18. Ambas posiciones quedan en el pasillo. `BuildManager.MovePlayerToStarterSpawn` usa el segundo punto al reubicar. Unificar solo si se espera la misma vista inicial.

### Lo que está correcto en la cocina

**Los 15 slots están presentes una vez cada uno por ID y posición.** Coinciden grilla, centro mundial, orientación 0°, rotación identidad, sin volteo X/Y, con useKitchenModules activo. No hay módulos en la fila 6 delante de la puerta. La columna de orden indica fuente y, si cambia, visual de encimera prevista. La última columna da el recurso frontal del SO y el sufijo previsto en `Resources/Furniture/Unidos/`. Las bases auxiliares usan kitchen_worktop.

| Zona e ID | Línea | (x,y) | Ancho × fondo | Centro X | Orden | Frente y unión |
|---|---:|---|---|---:|---|---|
| Cocción · stove_01 |17685|9,1|2×1|−6|2|station_stove_pro · izq|
| station_freidora |31674|11,1|1×1|−4,5|2|station_fryer_basket · med|
| grill_01 |32515|12,1|2×1|−3|2|station_grill_iron · med|
| kitchen_worktop_compact |30784|14,1|1×1|−1,5|2|station_prep_table_steel · kitchen_worktop_med ajustado a una celda|
| station_horno_industrial |27092|15,1|2×1|0|2|station_oven_industrial · med|
| kitchen_worktop sur |4516|17,1|2×1|2|2|station_prep_table_steel · med|
| Despacho · counter_delivery |26881|20,1|2×1|5|2|counter_delivery · der|
| Lavado · station_fregadero |3875|9,5|2×1|−6|2|station_sink_double · izq|
| station_procesador |28387|11,5|1×1|−4,5|3→4|station_procesador · base der|
| Preparación · station_mesaamasado |6108|14,5|2×1|−1|3|station_mesaamasado · izq|
| kitchen_worktop norte |5503|16,5|2×1|1|2|station_prep_table_steel · der|
| Almacén · station_congelador |12860|18,5|1×1|2,5|2|station_freezer|
| station_refrigerador |19833|19,5|2×1|4|2|station_refrigerator_tall|
| station_molino |24989|21,5|1×1|5,5|3→4|station_molino · base izq|
| station_microondas |29506|22,5|1×1|6,5|2→3|station_microwave · base der|

- **Zonas y complementos**. Y del sur −10,5 y norte −6,5. Especiero (8,1) orden 5 L20886. Base de vajilla y escurridor (19,1) órdenes 2/3 L31879/9666. Carrito (22,1) orden 4. Plantas en (23,1), (8,5) y (23,5), orden 4 L21887/15163/19212. Papelera (12,5) L19573. Contenedores y batidora L30413/29703 orden 4 sobre el mesón norte. Los accesorios son objetos auxiliares, no slots de GridObject. El horno a leña no ocupa la cocina inicial. El industrial termina en 16 y el mesón sur empieza en 17.
- **Paso y colisiones**. Ningún BoxCollider2D sólido activo invade el interior de X [−8,8] e Y [−10,−7]. Las 15 cajas de módulos están activas y sin trigger, 1,4 × 0,34 en los dobles y 0,7 × 0,34 en los simples, offset (0, −0,25). Sus bandas Y son [−10,92, −10,58] y [−6,92, −6,58]. La puerta L27817 en (−2,5, −5) tiene orden 4, sprite door_kitchen_closed y trigger local 1,2 × 1,8 a escala 0,5. Los tabiques L8400/16808 dejan X −3…−2 libre y (13,5) despejada. El instalador de accesorios crea triggers para plantas, especiero, papelera y carro. Worker_Tomas L6397 está inactivo.
- **Pisos y capas**. Floor_Kitchen L9960 mide 16×6 centrado en (0,−8), usa floor_kitchen_checker a −30. Floor_Dining L32731 mide 16×9 a −30. Muros perimetrales a −20, particiones a −10. Los 15 renderizadores fuente de estaciones están apagados en capa 0 y los 15 objetos tienen KitchenFurniturePresentation. Su Refresh crea KitchenVisual y apaga la fuente. No interpretar esa bandera aislada como mueble ausente. No se encontraron objetos llamados LightHalo o Station_NightEmber en esta escena.
- **Variantes**. En los 14 FurnitureSO distintos se resuelven frente, espalda y lateral derecho a 32 PPU según §4.7. Las 15 referencias de escena coinciden con spriteFront. Trece tipos tienen lateral izquierdo propio. El congelador usa el derecho reflejado al oeste según `FurnitureSO.GetDirectionalSprite`. `GridObject.ApplyRotationVisuals` conserva el transform. Las variantes de unión previstas existen a 32 PPU. Los sufijos izq/der designan extremos de la serie, no el lado al que mira el aparato.
- **Apoyo y utensilios**. `KitchenModuleJoin.Fit` usa Foot 0,06 y 32 px por celda. Los frentes unidos arrancan en Y −10,94 o −6,94. La parte alta puede proyectarse sobre la fila de paso sin ocuparla físicamente. `KitchenRunContinuity.cs` L189–260 añade la base de vajilla a la serie y genera soportes bajo procesador, molino y microondas, respetando X13 norte. `KitchenFurniturePresentation.cs` L257–284 y 410–475 coloca el aparato delante, distingue utensilios antiguos desactivados y genera la olla de gas. Existen los 17 sprites de `Unidos/stove_01/olla` y ocho por hoja de KitchenMotion para freidora_med, fregadero_izq, horno industrial_med, grill_01_med, molino y procesador. La mesa unida de amasado incluye la zona de trabajo dibujada. No duplicar los objetos heredados de olla, tabla y cuchillo.
- **Límite de verificación**. La escena tiene respectAuthoredWorldLayout activo L14784. La reparación que desplazaría el carrito en RestaurantBootstrap L1372–1385 está condicionada a desactivarlo. Sin ejecutar el editor no se certifican el orden final al cocinar, oclusiones en movimiento, transiciones de Animator, navegación del ayudante ni restauración de partidas. La revisión de esas rutas es de código y datos.


## Anexo · Mediciones por hoja a 128 px

Coordenadas en píxeles desde arriba, contando desde cero. Se retienen filas con al menos cinco píxeles de alfa ≥128 para reducir el efecto de motas. La altura incluye sombreros, objetos y posibles residuos. La base es la última fila significativa y no siempre equivale a la suela. Los fragmentos separados se describen en los hallazgos. Las cifras permiten localizar cambios de tamaño sin confundirlos con la elevación intencional del salto.

En R/N/B las columnas I, M, C y S dan rangos de altura de reposo (0–3, 8–11, 16–19, 24–27), marcha (4–7, 12–15, 20–23, 28–31), cocina (32–47) y servicio (56–59). En E las cuatro columnas pasan a ser Sit, Jump, Eat y Talk, 16 poses consecutivas por acción. Cada grupo direccional sigue abajo, arriba, izquierda y derecha. La base excluye Jump y las acciones principales ajenas al encargo. La última columna agrupa cada conjunto de celdas idénticas en toda la hoja, incluidas las acciones auxiliares.

| ID y hoja | I / Sit | M / Jump | C / Eat | S / Talk | Base Y | Repeticiones exactas |
|---|---:|---:|---:|---:|---:|---|
| alex R | 100–110 | 100–107 | 104–114 | 109–114 | 119–121 | — |
| alex N | 100–110 | 100–107 | 104–113 | 111–114 | 120–121 | 24=27 · 25=26 |
| alex B | 100–109 | 100–107 | 104–113 | 111–113 | 120–121 | — |
| alex E | 88–109 | 83–95 | 89–95 | 100–109 | 115–121 | — |
| amaro R | 102–109 | 100–108 | 104–114 | 112–114 | 120–121 | 0=1=2=3 · 8=9=10=11 · 16=17=18=19 · 24=25=26=27 |
| amaro N | 102–109 | 100–106 | 105–114 | 108–112 | 119–121 | 0=1=2=3 · 8=9=10=11 · 16=17=18=19=20 · 24=25=26=27 · 41=42 · 45=46 · 60=61 · 62=63 |
| amaro B | 100–109 | 100–106 | 104–114 | 111–113 | 120–121 | 0=1=2=3 · 8=9=10=11 · 16=17=18=19=20 · 24=25=26=27 |
| amaro E | 89–109 | 82–93 | 88–96 | 101–110 | 119–121 | — |
| amelia R | 101–105 | 96–104 | 105–113 | 111–114 | 117–121 | 24=27 · 25=26 |
| andrea R | 102–110 | 101–107 | 105–114 | 111–114 | 120–121 | — |
| andrea N | 100–105 | 99–105 | 102–111 | 109–111 | 118–121 | — |
| andrea B | 100–108 | 100–107 | 102–113 | 110–112 | 119–121 | 16=17=18=19=20 · 24=27 · 25=26 |
| andrea E | 89–109 | 82–94 | 88–97 | 100–109 | 120–121 | — |
| andres_arica R | 100–108 | 99–105 | 102–108 | 111–113 | 119–121 | 0=1=2=3=4 · 8=9=10=11 · 16=17=18=19=20 · 24=27 · 25=26 |
| andres_arica N | 100–108 | 99–107 | 105–114 | 111–114 | 119–121 | 16=17=18=19=20 · 24=27 · 25=26 |
| andres_arica B | 99–110 | 99–108 | 105–114 | 112–114 | 120–121 | 16=17=18=19=20 · 24=27 · 25=26 |
| andres_arica E | 88–108 | 82–95 | 86–96 | 100–109 | 115–121 | — |
| bastian R | 101–110 | 101–108 | 104–113 | 112–114 | 120–121 | — |
| bastian N | 99–108 | 99–106 | 102–113 | 111–113 | 119–121 | 16=17=18=19=20 · 24=27 · 25=26 |
| bastian B | 98–107 | 100–106 | 104–113 | 110–113 | 119–121 | 16=17=18=19=20 · 24=27 · 25=26 |
| bastian E | 89–108 | 84–95 | 89–96 | 101–110 | 120–121 | — |
| belial R | 102–111 | 101–107 | 104–114 | 112–114 | 120–121 | 0=3 · 1=2 · 8=11 · 9=10 · 16=19 · 17=18 · 24=27 · 25=26 |
| belial N | 101–110 | 98–106 | 103–114 | 111–113 | 118–121 | 0=3 · 1=2 · 8=11 · 9=10 · 16=19 · 17=18 · 24=27 · 25=26 |
| belial B | 100–107 | 99–107 | 104–112 | 111–114 | 120–121 | 0=3 · 1=2 · 8=11 · 9=10 · 16=19 · 17=18 · 24=27 · 25=26 |
| belial E | 89–108 | 83–95 | 88–96 | 100–109 | 119–121 | — |
| benja_bacaba R | 102–110 | 101–106 | 105–114 | 112–114 | 120–121 | — |
| benja_bacaba N | 99–108 | 99–105 | 105–114 | 112–114 | 119–121 | 8=11 · 9=10 · 16=17=18=19=20 · 24=27 · 25=26 |
| benja_bacaba B | 98–108 | 99–107 | 105–114 | 112–114 | 118–121 | 16=17=18=19=20 · 24=27 · 25=26 |
| benja_bacaba E | 88–108 | 83–94 | 88–96 | 101–110 | 120–121 | — |
| bruno R | 98–105 | 99–105 | 104–114 | 111–114 | 120–121 | 16=19 · 17=18 · 24=27 · 25=26 |
| camilo R | 101–109 | 100–106 | 104–113 | 110–113 | 120–121 | — |
| camilo N | 101–109 | 100–106 | 104–113 | 110–113 | 120–121 | — |
| camilo B | 101–109 | 100–106 | 104–113 | 110–113 | 120–121 | — |
| camilo E | 88–109 | 83–93 | 88–96 | 101–109 | 120–121 | — |
| carlos R | 98–107 | 98–104 | 100–112 | 110–111 | 117–121 | 24=27 · 25=26 |
| carlos N | 98–106 | 98–105 | 102–112 | 108–112 | 118–120 | 16=17=18=19=20 · 24=27 · 25=26 · 40=41 · 42=43 · 44=45 · 46=47 |
| carlos B | 98–107 | 97–104 | 101–112 | 109–111 | 117–120 | 16=17=18=19=20 · 24=27 · 25=26 · 40=41 · 42=43 · 44=45 · 46=47 · 48=49 · 53=54 |
| carlos E | 88–109 | 84–94 | 89–96 | 101–110 | 119–121 | — |
| conny R | 102–110 | 100–108 | 104–114 | 110–113 | 120–121 | — |
| conny N | 101–108 | 100–107 | 104–114 | 112–113 | 120–121 | — |
| conny B | 101–108 | 100–106 | 104–113 | 111–113 | 119–121 | — |
| conny E | 89–108 | 83–95 | 88–97 | 100–108 | 119–121 | — |
| dafne R | 101–110 | 101–108 | 105–114 | 112–114 | 120–121 | — |
| dafne N | 100–110 | 99–106 | 102–112 | 110–112 | 118–121 | 24=27 · 25=26 · 48=49 |
| dafne B | 100–110 | 100–106 | 104–114 | 110–112 | 120–121 | — |
| dafne E | 89–109 | 84–95 | 88–96 | 101–109 | 117–121 | — |
| dana R | 101–111 | 101–108 | 105–114 | 111–113 | 120–121 | 24=27 · 25=26 |
| dana N | 100–109 | 100–107 | 104–113 | 110–113 | 120–121 | 16=17=18=19=20 · 24=27 · 25=26 |
| dana B | 100–108 | 101–108 | 105–114 | 110–114 | 120–121 | 16=17=18=19=20 · 24=27 · 25=26 |
| dana E | 89–109 | 82–95 | 90–97 | 102–110 | 120–121 | — |
| diego_serena R | 101–108 | 100–107 | 103–113 | 112–114 | 120–121 | — |
| diego_serena N | 100–107 | 98–105 | 102–110 | 107–110 | 118–121 | — |
| diego_serena B | 100–107 | 98–105 | 102–110 | 107–110 | 118–121 | — |
| diego_serena E | 88–110 | 82–94 | 88–96 | 99–109 | 116–121 | 25=29 |
| diego_vallenar R | 101–108 | 100–107 | 104–113 | 111–113 | 120–121 | — |
| diego_vallenar N | 98–107 | 100–105 | 101–111 | 109–113 | 119–121 | 16=19 · 17=18 · 24=27 · 25=26 · 53=54 |
| diego_vallenar B | 100–110 | 99–108 | 103–111 | 110–113 | 119–121 | — |
| diego_vallenar E | 89–110 | 83–95 | 88–97 | 101–109 | 120–121 | — |
| duvan R | 101–110 | 101–108 | 105–114 | 112–114 | 120–121 | 16=19 · 17=18 |
| duvan N | 100–105 | 99–105 | 103–111 | 111–113 | 119–121 | 0=3 · 1=2 · 16=19 · 17=18 · 24=27 · 25=26 |
| duvan B | 99–107 | 96–102 | 101–114 | 112–114 | 114–121 | 16=19 · 17=18 · 24=27 · 25=26 |
| duvan E | 89–109 | 83–93 | 89–97 | 100–109 | 120–121 | — |
| elena R | 99–105 | 98–101 | 96–114 | 112–114 | 121 | — |
| erin R | 100–110 | 100–106 | 104–114 | 111–113 | 120–121 | 8=11 · 9=10 |
| erin N | 100–110 | 100–106 | 99–113 | 111–113 | 117–121 | 8=11 · 9=10 |
| erin B | 100–110 | 100–106 | 104–114 | 111–113 | 120–121 | 8=11 · 9=10 |
| erin E | 87–109 | 81–93 | 89–96 | 99–108 | 119–121 | — |
| jorge R | 99–109 | 99–107 | 103–113 | 110–113 | 120–121 | — |
| jorge N | 97–109 | 98–105 | 102–111 | 107–110 | 119–121 | 24=27 · 25=26 |
| jorge B | 100–109 | 102–108 | 106–114 | 110–113 | 120–121 | — |
| jorge E | 87–105 | 82–93 | 88–94 | 100–108 | 118–121 | — |
| juan R | 100–108 | 97–105 | 101–112 | 110–112 | 117–121 | 24=27 · 25=26 |
| juan N | 101–110 | 102–107 | 105–114 | 112–114 | 119–121 | — |
| juan B | 101–111 | 101–106 | 102–114 | 109–114 | 119–121 | 24=27 · 25=26 |
| juan E | 88–108 | 83–94 | 86–96 | 99–109 | 117–121 | — |
| lucas R | 100–109 | 100–107 | 98–114 | 112–114 | 115–121 | — |
| marina R | 98–102 | 94–102 | 100–113 | 103–104 | 120–121 | 8=11 · 9=10 |
| mario R | 100–108 | 99–106 | 102–113 | 109–111 | 120–121 | — |
| mario N | 100–108 | 99–106 | 102–113 | 109–111 | 120–121 | — |
| mario B | 100–108 | 99–106 | 102–113 | 109–111 | 120–121 | — |
| mario E | 88–108 | 83–94 | 88–96 | 100–110 | 120–121 | — |
| maty_hermano R | 99–109 | 100–106 | 103–114 | 111–113 | 120–121 | — |
| maty_hermano N | 99–109 | 100–106 | 103–114 | 111–113 | 120–121 | — |
| maty_hermano B | 99–109 | 100–106 | 103–114 | 111–113 | 120–121 | — |
| maty_hermano E | 88–109 | 83–95 | 88–95 | 100–109 | 118–121 | — |
| mauricio R | 99–106 | 98–105 | 102–114 | 106–109 | 117–121 | 16=19 · 17=18 · 24=27 · 25=26 · 57=59 · 60=62 · 61=63 |
| mauricio N | 99–109 | 98–106 | 102–111 | 110–112 | 120–121 | 16=19 · 17=18 · 24=27 · 25=26 · 28=31 · 38=39 |
| mauricio B | 98–109 | 97–104 | 100–111 | 109–111 | 119–121 | 24=27 · 25=26 · 56=58 |
| mauricio E | 88–106 | 84–95 | 89–96 | 100–110 | 118–121 | — |
| millaray R | 101–109 | 100–106 | 104–114 | 110–113 | 120–121 | — |
| millaray N | 101–109 | 100–106 | 104–114 | 110–113 | 120–121 | — |
| millaray B | 101–109 | 100–106 | 104–114 | 110–113 | 120–121 | — |
| millaray E | 90–109 | 83–94 | 88–97 | 100–109 | 120–121 | — |
| nico R | 96–107 | 98–105 | 100–111 | 104–107 | 117–121 | 8=11 · 9=10 · 24=27 · 25=26 |
| nico N | 96–107 | 98–105 | 100–111 | 104–107 | 117–121 | 8=11 · 9=10 · 24=27 · 25=26 |
| nico B | 96–107 | 98–105 | 100–111 | 104–107 | 117–121 | 8=11 · 9=10 · 24=27 · 25=26 |
| nico E | 88–109 | 83–94 | 89–95 | 100–110 | 115–121 | — |
| nikol R | 101–108 | 98–107 | 100–113 | 110–112 | 119–121 | 16=19 · 17=18 · 24=27 · 25=26 |
| nikol N | 101–108 | 98–107 | 100–113 | 110–112 | 119–121 | 16=19 · 17=18 · 24=27 · 25=26 |
| nikol B | 101–108 | 98–107 | 100–113 | 110–112 | 119–121 | 16=19 · 17=18 · 24=27 · 25=26 |
| nikol E | 88–109 | 83–95 | 89–96 | 100–109 | 120–121 | — |
| rafa R | 100–108 | 99–106 | 103–113 | 110–112 | 119–121 | — |
| rafa N | 100–108 | 99–106 | 103–113 | 110–112 | 119–121 | — |
| rafa B | 100–108 | 99–106 | 103–113 | 110–112 | 119–121 | — |
| rafa E | 87–108 | 84–90 | 88–96 | 101–110 | 116–121 | — |
| seba R | 100–108 | 100–106 | 104–112 | 111–113 | 120–121 | 16=19 · 17=18 |
| seba N | 100–108 | 100–106 | 104–112 | 111–113 | 120–121 | 16=19 · 17=18 · 22=23 |
| seba B | 100–108 | 100–106 | 104–112 | 111–113 | 120–121 | 16=19 · 17=18 · 22=23 |
| seba E | 88–109 | 84–91 | 89–96 | 101–109 | 120–121 | 8=11 |
| sebas R | 100–108 | 98–105 | 102–111 | 109–112 | 118–121 | 24=27 · 25=26 · 44=45 · 46=47 |
| sebas N | 100–108 | 98–105 | 102–111 | 109–112 | 118–121 | 24=27 · 25=26 · 44=45 · 46=47 |
| sebas B | 100–108 | 98–105 | 102–111 | 109–112 | 118–121 | 24=27 · 25=26 · 44=45 · 46=47 |
| sebas E | 88–109 | 82–90 | 88–96 | 100–108 | 120–121 | 20=23 |
| sofia R | 95–102 | 95–102 | 105–114 | 112–114 | 120–121 | 0=3 · 1=2 |
| tomas R | 101–106 | 100–106 | 105–113 | 109–111 | 117–121 | 24=27 · 25=26 |
| tori R | 100–106 | 96–104 | 99–110 | 109–112 | 118–121 | 8=11 · 9=10 · 16=19 · 17=18 · 24=27 · 25=26 |
| tori N | 100–106 | 96–104 | 99–110 | 109–112 | 118–121 | 8=11 · 9=10 · 16=19 · 17=18 · 24=27 · 25=26 |
| tori B | 100–106 | 96–104 | 99–110 | 109–112 | 118–121 | 8=11 · 9=10 · 16=19 · 17=18 · 24=27 · 25=26 |
| tori E | 88–109 | 83–91 | 88–96 | 101–108 | 120–121 | — |
| zack R | 99–107 | 99–105 | 104–113 | 108–110 | 117–121 | 24=27 · 25=26 |
| zack N | 100–109 | 100–107 | 104–112 | 108–111 | 117–121 | — |
| zack B | 99–110 | 100–107 | 104–113 | 107–112 | 117–121 | 24=27 · 25=26 |
| zack E | 89–108 | 82–90 | 88–96 | 101–110 | 120–121 | — |

