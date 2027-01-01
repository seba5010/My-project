# AGENTS.md — Villa del Chef

> **TikTok y motor de video** ? Antes de proponer el guion, montar o renderizar un TikTok, lee [el historial de rendimiento](video%20de%20introduccion/motor_video/METRICAS_TIKTOK.md). Separa la presentaci?n promocionada de los dos videos sin promoci?n y explica qu? probar?s en el primer segundo.

> **Contexto para Agentes de IA**: Este documento es la guía técnica oficial para cualquier agente (Antigravity, etc.) o desarrollador que trabaje en el repositorio **Villa del Chef**. Contiene la arquitectura del proyecto, la relación entre subsistemas, convenciones de código, flujos de trabajo en Unity y estado actual del desarrollo.

---

## 1. Resumen del Proyecto

- **Nombre**: Villa del Chef
- **Género**: Simulación de Gestión de Restaurante + Farming (Granja) + Construcción (Tycoon / Cozy 2D)
- **Estilo Visual**: Pixel Art 2D (PPU = 16, FilterMode = Point, No Compression)
- **Plataforma Objetivo**: Mobile (Android / iOS) y PC (Standalone)
- **Motor**: Unity 2022.3+ (o superior) con 2D Template
- **Repositorio**: `sebastian123431/villa-del-chef`

---

## 2. Reglas Críticas del Proyecto (IMPORTANTE)

1. **Git & LFS**:
   - **NO** usar Git LFS para imágenes (`.png`), audios (`.wav`, `.mp3`) ni assets estándar del proyecto.
   - La cuenta de GitHub tiene límite de cuota LFS alcanzado.
   - Todos los assets visuales son pixel art ligero (~6 MB en total), por lo que Git estándar los maneja perfectamente sin superar el límite de 100 MB por archivo.
2. **Estructura de Carpetas**:
   - Todo el código, assets y escenas de nuestro juego residen estrictamente dentro de **`Assets/_Projet/`**.
   - No crear scripts ni carpetas huérfanas en la raíz de `Assets/`.
   - La carpeta `Assets/_Drop/` es una zona de intercambio para nuevos packs de sprites descargados.
3. **Manejo de Pixel Art**:
   - Todo Sprite importado debe tener: `TextureType = Sprite (2D and UI)`, `SpriteMode = Single` o `Multiple`, `Pixels Per Unit = 16`, `Filter Mode = Point (no filter)`, `Compression = None`.
   - La herramienta automatizada `PixelArtAssetPostprocessor.cs` aplica esto automáticamente al importar.
4. **Ingesta y Calibración de Spritesheets de Personajes**:
   - **NUNCA** asumir geometría homogénea ni 64 frames fijos para todos los personajes. Consultar siempre `Assets/_Projet/Documentation/SPRITESHEET_INGESTION_GUIDE.md`.
   - Para animaciones de medio cuerpo (cocina, bandejas), **NUNCA** anclar la cintura al suelo; se debe realizar recomposición anatómica con las piernas de reposo manteniendo la altura erguida de la cabeza.
   - En hojas con columnas desalineadas (ej. Diego Serena), usar segmentación per-columna.
   - Generar e inspeccionar siempre la tira de QA visual (`Temp/QA_V2/{nombre}/qa_strip_{nombre}.png`) con línea guía roja en el piso antes de autorizar cualquier cambio.
   - **Contrato Canónico de Hojas Extendidas (Sit, Jump, Eat, Talk)**: Las hojas de acciones aditivas bajo `Assets/_Projet/Generated/CharacterSprites/{character}/Extended/movimientos_extended_reconstructed.png` se estructuran en cuadrícula uniforme de 4 columnas x 16 filas (512x2048 px) con celdas de 128x128 px. Al importarse en Unity, su `.meta` debe mantener estrictamente: `TextureType = Sprite (2D and UI)`, `SpriteMode = Multiple`, `Pixels Per Unit (PPU) = 16`, `Filter Mode = Point (no filter)`, `Compression = None`, `alphaIsTransparency = 1` y los 64 sprites segmentados con `rect: (col * 128, (15 - row) * 128, 128, 128)` y `pivot: {x: 0.5, y: 0}` (`BottomCenter`), garantizando paridad dimensional absoluta con el jugador y los NPCs.
   - **PROHIBIDO** hacer commit o push a Git sin revisión visual y autorización expresa del usuario.
5. **Prohibición Estricta de Modificaciones Visuales Masivas No Solicitadas (Regla de Oro de Arte)**:
   - **NUNCA** reemplazar, alterar o rediseñar masivamente sprites existentes (ingredientes base, platillos preparados, fases de cocción o elementos del mundo) por iniciativa propia ni mediante scripts automáticos en lote.
   - **ÚNICAMENTE** se pueden intervenir, rediseñar o mejorar sprites si el usuario lo solicita explícitamente o si envía una captura de pantalla (pantallazo) del asset específico pidiendo su mejora.
   - Si un asset ya cuenta con un pixel art original detallado, característico y funcional (por ejemplo, ingredientes como `ing_choclo`, `ing_palta`, `ing_vienesa`, `rec_humita`), está **terminantemente prohibido** sobreescribirlo con plantillas genéricas. Los assets no solicitados deben preservarse intactos.
6. **Prohibición Estricta de Diseños Excesivamente Simples o Planos (Estándar de Calidad Pixel Art)**:
   - **DIRECTIVA EXPRESA DEL USUARIO**: El usuario ha estipulado taxativamente que **NO QUIERE DISEÑOS MUY SIMPLES**, planos, monocolor o de aspecto geométrico rudimentario tipo "placeholder".
   - Todo asset visual que se cree, mejore o intervenga (decoraciones urbanas, mobiliario, edificaciones, herramientas, estaciones o elementos del entorno) debe cumplir con un estándar premium de pixel art cozy:
     - **Volumen y Modelado 3D**: Sombras degradadas, medios tonos, luces y reflejos especulares direccionales coherentes (luz desde arriba a la izquierda).
     - **Paleta Rica**: Mínimo de 4 a 6 tonos bien calibrados por material (madera, hierro forjado, bronce/latón, tela, piedra, etc.).
     - **Micro-detalles y Texturas**: Inclusión de remaches, herrajes, biseles, vetas de madera, nervaduras, ranuras y rebordes que aporten profundidad tangible.
     - **Sombra de Contacto**: Todo objeto asentado en el suelo debe proyectar su sombra de oclusión ambiental/contacto para no flotar.
     - **Contratos Pixel Art**: PPU = 16, FilterMode = Point (no filter), Compression = None.
7. **Estándar Canónico de Pixel Art Culinario y Alimentos (Referencia 'Completo Italiano' - 64x64 Isométrico 3D)**:
   - **DIRECTIVA EXPRESA DEL USUARIO (MANDATORIA PARA TODA IMAGEN DE ALIMENTOS O MATERIALES)**:
     - El usuario ha ordenado explícitamente que **TODAS LAS IMÁGENES DE RECETAS, PLATOS, MATERIALES E INGREDIENTES** (presentes y futuras) deben tener **la misma calidad, densidad de píxeles, textura y diseño tridimensional que el Completo Italiano** (`Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_completo_italiano.png`).
     - **Especificaciones Técnicas Obligatorias del Pipeline de Alimentos**:
       - **Resolución y Geometría**: Sprites finales de 64x64 píxeles en formato RGBA, renderizados con supersampling (canvas 256x256 reescalado con Lanczos de alta fidelidad).
       - **Perspectiva Isométrica 3/4**: Ángulo picado superior-frontal que exhiba volumen, profundidad y capas de ingredientes.
       - **Presentación Gastronómica Tradicional Chilena**:
         - *Platos de Olla, Guisos y Cazuelas*: Paila de greda chilena horneada con brillo vidriado y oclusión cóncava interior.
         - *Sándwiches, Completos y Frituras*: Canastilla plástica roja tradicional con papel mantequilla encerado a cuadros blancos y rojos.
         - *Cortes de Carne, Pescados y Tablas*: Tabla artesanal de madera noble (nogal/roble) con cantos biselados 3D y brillo perimetral.
         - *Postres y Cremas*: Cuencos cerámicos glaseados o vasos de cristal con refracción y reflejos luminosos.
       - **Paleta y Sombreado**: Mínimo de 5 a 8 tonos por material. Sombra de oclusión ambiental suave en la base (`draw_shadow`), medios tonos apetitosos y destellos especulares en jugos, mayonesa o vidriados.
       - **Micro-detalles Sensoriales**: Inclusión de vapor caliente ascendente (`draw_steam_wisps`), cintas de mayonesa en zigzag ondulado, queso fundido elástico con burbujas tostadas, granos de choclo, cilantro fresco picado y costras doradas.
       - **Contrato de Importación en Unity**: `TextureType = Sprite (2D and UI)`, `SpriteMode = Single`, `Pixels Per Unit = 16`, `Filter Mode = Point (no filter)`, `Compression = None`.
     - **Blindaje y Protección Patrimonial de Alimentos (LOTES 01 a 08 CONSOLIDADOS)**:
       - **DIRECTIVA TAXATIVA DEL USUARIO**: Los diseños gastronómicos integrados desde `Villa_del_Chef_Comida_LOTES_01_a_08_COMPLETO.zip` representan el canon oficial y definitivo del juego.
       - **ESTÁ TERMINANTEMENTE PROHIBIDO TOCAR, REHACER, RETOCAR O SOBREESCRIBIR ESTOS ASSETS**.
       - Inventario blindado:
         - *Lote 01 (Platos Preparados)*: `44_frenchfries`, `45_frenchfries_dish`, `95_steak`, `96_steak_dish`, `97_sushi`, `98_sushi_dish`, `rec_leche_asada`, `rec_mote_huesillos`, `ing_flour_con_polvo`.
         - *Lote 02 (Ingredientes Rediseñados)*: `ing_aji_chileno`, `ing_cebolla`, `ing_chimichurri` (campesino en greda), `ing_choclo`, `ing_huesillo`, `ing_mote`, `ing_palta`, `ing_porotos`, `ing_tomate`, `ing_vienesa`.
         - *Lote 03 (Preparaciones Aprobadas)*: `ing_cebolla_picada`, `ing_choclo_desgranado`, `ing_huevo_frito`, `ing_masa_amasada` (versión canónica aprobada), `ing_palta_molida`, `ing_pollo_desmenuzado`, `ing_tomate_picado`, `ing_vacuno_asado`.
         - *Lote 04 (Condimentos & Aderezos)*: `ing_mayonesa`, `ing_mostaza`, `ing_chimichurri_frasco`, `ing_aceite_oliva`, `ing_aji_polvo`, `ing_merken`, `ing_oregano`, `ing_pimienta`, `ing_sal`, `ing_salsa_tomate`.
         - *Lote 05 (Frutas Rediseñadas)*: `apple_red`, `banana`, `blueberry`, `cherry`, `lemon`, `mandarin`, `peach`, `pineapple`, `strawberry`, `watermelon`.
         - *Lote 06 (Rescate de Estados I)*: `ing_choclo_entero`, `ing_lettuce_cosechada`, `ing_lettuce_lavada`, `ing_palta_congelada`, `ing_palta_cortada`, `ing_palta_entera`, `ing_palta_lavada`, `ing_tomate_entero`, `ing_tomate_lavado`, `ing_zapallo`.
         - *Lote 07 (Rescate de Estados II)*: `ing_cebolla_asada`, `ing_cebolla_congelada`, `ing_cebolla_frita`, `ing_cebolla_lavada`, `ing_choclo_cocido`, `ing_choclo_congelado`, `ing_choclo_lavado`.
         - *Lote 08 (Familia de la Papa)*: `ing_papa_entera`, `ing_papa_lavada`, `ing_papa_congelada`, `ing_papa_cocida`, `ing_papa_frita`, `ing_papa_pelada`, `ing_papa_cortada` (junto con la preservación intacta de `ing_papa_asada`).
       - Ningún agente ni proceso automatizado podrá modificar estos archivos `.png` ni sus respectivos `.meta` sin autorización humana expresa previa.

8. **Prohibición Absoluta de Diseños Geométricos o Rudimentarios en Vegetación y Entorno (Precedente Taxativo del 'Árbol de Pimientos')**:
   - **DIRECTIVA EXPRESA, INFLEXIBLE Y TAXATIVA DEL USUARIO**: El usuario ha ordenado explícitamente: *"ese arbol de pimientos esta horrible porfavor dale ese nivel de detalle como se hizo con el completo y documenta porfavor que este tipo de imples en si no la aceptare porfavor"*.
   - **QUEDA ESTRICTAMENTE PROHIBIDO** crear, proponer o introducir árboles, arbustos, flores o cualquier elemento del entorno que consista en formas geométricas primitivas (círculos o elipses planas de color uniforme, troncos como palitos rectos, hojas tipo cerdas de cepillo o patrones simplistas de tipo 'placeholder'). **ESTE TIPO DE IMPLEMENTACIONES NO SERÁ ACEPTADO BAJO NINGUNA CIRCUNSTANCIA**.
   - **Estándar Botánico Patrimonial Exigido (Paridad Total con Completo Italiano)**:
     - **Resolución y Supersampling**: Mínimo 4x de resolución interna en canvas de dibujo (ej. 256x384 para árboles de 64x96 px) reescalado con filtro Lanczos de alta fidelidad.
     - **Riqueza Cromática**: Mínimo de 1.500 a 2.500 colores únicos degradados por asset vegetal (el nuevo `decor_arbol_pimiento.png` cuenta con 2.474 colores únicos).
     - **Volumen y Anatomía Real**:
       - *Tronco y Raíces*: Troncos añosos retorcidos con volumen cilíndrico 3D, corteza profundamente surcada con estrías oscuras, labios de luz en nudos leñosos y poderosas raíces que emergen y se aferran al suelo.
       - *Copa y Follaje Llorón*: Silueta asimétrica orgánica (nunca domos esféricos monótonos), masas foliares modeladas con luces direccionales (arriba a la izquierda) y sombras oclusivas inferiores, ramas leñosas visibles que abrazan los grupos de hojas, y guías péndulas lloronas en cascada con micro-hojas pinadas plumosas.
       - *Frutos y Flores*: Racimos orgánicos péndulos con bayas esféricas 3D (como la pimienta rosa del *Schinus molle* con sombra carmín, cuerpo coral y destellos especulares blancos).
       - *Sombra de Contacto*: Elipse suave de oclusión ambiental proyectada sobre el pavimento o césped.
9. **Estándar Canónico de Variantes Nocturnas y Cierre en Fachadas y Puestos (Prohibición de Parches y Cuadros Negros)**:
   - **DIRECTIVA EXPRESA, INFLEXIBLE Y TAXATIVA DEL USUARIO**: Queda estrictamente prohibido colocar cuadros negros, cajas planas o parches oscuros sobre fachadas, ventanas, puertas o puestos para simular la noche o el cierre comercial. Tampoco se aceptan assets reconstruidos desde cero que alteren el estilo base.
   - **Regla de Modificación Quirúrgica**:
     - El asset base diurno original es sagrado y debe conservarse íntegro (paredes de adobe/estuco, zócalos, molduras, tejados coloniales, pilares y mesones de madera).
     - Para fachadas residenciales y comerciales de noche: ÚNICAMENTE se modifican los píxeles interiores de las ventanas y puertas. Las ventanas nocturnas deben mostrar luz cálida interior filtrada (2400K, crema suave) manteniendo la carpintería original (marcos, travesaños y cortinas en silueta), o penumbra nocturna profunda respetando los travesaños. Las puertas cerradas deben respetar la madera y moldura colonial original, sin parches negros.
     - Para puestos de feria (`stall_*`): Distinguir siempre entre puestos de feria abiertos y tiendas cerradas. Los puestos son estructuras de madera con toldo; su versión cerrada o nocturna debe reflejar lonas rústicas o arpillera atada prolijamente sobre los cajones de mercadería, manteniendo siempre visible el armazón de madera y los colores del toldo original, sin persianas metálicas modernas ni bloques negros.
     - Para tiendas edificadas (`store_*`): La vitrina y la puerta se cierran respetando el marco original con postigos de madera colonial y puerta de madera con picaporte, sin pintar franjas que invadan los muros de estuco.
10. **Prohibición Estricta de Halos o Luces Frontales que Opaquen los Objetos e Interfaz de la Cocina (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA EXPRESA DEL USUARIO**: *"recuerda que los obejos dentro de la cocina no los puede opacar la luz cuando estan prendidos ya que dañas la interfaz de la vista profavor"*.
    - Los objetos y estaciones de cocina (hornos, parrillas, cocinas, mesones, etc.) e ingredientes/platillos en cocción NUNCA deben ser opacados, blanqueados ni enturbiados por halos, círculos o manchas de luz frontales cuando están encendidos o durante la noche.
    - Todo resplandor ambiental o calidez lumínica debe renderizarse estrictamente **DETRÁS** del mueble (`sortingOrder = stationRenderer.sortingOrder - 1`), proyectando una suave calidez sobre los azulejos de la pared y piso de fondo, manteniendo el pixel art del mueble, la comida en cocción (`sortingOrder = 9/10`) y la interfaz visual 100% nítidos, contrastados y sin obstáculos visuales.
    - Queda prohibido asociar componentes emisores con halos frontales (`LightHalo` o `Station_NightEmber`) a estaciones de cocina.
11. **Canon de Tiendas, Comercio y Experiencia Móvil (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA EXPRESA DEL USUARIO**: El botón genérico o rudimentario "TIENDA" en el HUD del restaurante es redundante y queda terminantemente prohibido.
    - **Canales Oficiales y Exclusivos de Comercio**:
      1. *Comercio Físico en la Villa*: Compras directas e interacciones narrativas con comerciantes locales en sus puestos y tiendas de la plaza/villa (`MarketUI`, `NPC_Merchant`).
      2. *Comercio Digital en el Teléfono (`PhoneUIController.ShowShop`)*: Catálogo digital integral con filtrado semántico por categorías (`Todos`, `Verduras`, `Carnes`, `Despensa`, `Condimentos`, `Procesados`), tarjeta de producto seleccionada destacada en la parte superior con stock actual en despensa, selector de cantidad (`-`, `1`, `5`, `10`, `+`), modalidades de entrega clara (`Directo +25%` vs `Paquete Buzón +5🪙`), y opciones de compra inmediata o adición al carrito multilínea con feedback sonoro de monedas (`AudioManager.PlayCoin`).
    - **HUD sin botones al costado (enmienda del propietario 2026-12-24)**:
      - `CONSTRUIR`, `INVENTARIO` y `ALMACÉN` se abren **solo desde el teléfono** (primera fila del inicio, junto a `BANCO`). Queda eliminado el dock de acciones (`RestaurantActionDock`), en PC y en móvil.
      - La barra superior se mantiene igual: nivel, dinero, reputación, `ABIERTO/CERRADO`, `PERSONAL`, `MAESTRÍA`, reloj y `PAUSA`.
      - En pantalla solo quedan además la pestaña `TELÉFONO`, el objetivo, las comandas y el botón `COBRAR` mientras haya efectivo pendiente.
    - **Luz, agua y gas (2026-12-26)**: una sola boleta en Banco Patito cada 7 días trabajados, según lo que se usó (cerca del 5 % de las ventas), con empresas inventadas; la primera llega después del tutorial a mitad de precio. Si se atrasa más de 2 días hay un recargo único de 5 % y la luz titila al abrir. **Nunca se corta la cocina.** Código en `CuentasDelMes.cs`. **Enmienda del propietario (2026-12-28):** ahora sí se corta la luz del restaurante si no se paga (aviso al día 2, corte al día 3), con escena del electricista que corta y otra que repone al pagar. Siempre tiene que existir una salida para el jugador sin plata y no hay corte durante el tutorial.
    - **Don Voltio, agua y sueldo del ayudante (enmienda del propietario 2027-01-01)**: cuando llega el corte de luz, el jugador elige entre **pagar** o **pelear con Don Voltio** (el electricista). Si gana, tiene luz por 3 días más, pero la deuda sigue; si pierde, se corta y paga un cargo extra. El agua también se corta por no pagar (día 5) y se puede seguir lavando con bidones que cuestan plata. El ayudante gana el **sueldo mínimo por mes**, en quincenas; si no se le paga, se aburre, se sienta y no trabaja hasta que le paguen. Código: `CuentasDelMes.cs`, `EscenaCorteLuz.cs`, `HistoriaDonVoltio.cs`, `SueldoAyudante.cs`.
    - **Sin nombres reales (enmienda del propietario 2027-01-01)**: los negocios y edificios de la ciudad llevan nombres inventados para evitar problemas de derechos de autor. Excepción: Hostal Aspahay y Restaurante Los Virgos, que son de la familia del dueño. Reemplaza la numeración y los nombres reales pedidos en el punto 17; la forma de los edificios sigue siendo fiel.
    - **Tarjetas y presupuesto (2026-12-26)**: la **débito** usa la plata propia (el ahorro) y la **CTM** es plata prestada con comisión, en 3, 6 o 12 cuotas. Si no se paga a tiempo hay penalizaciones por escalones, siempre con tope y **sin cortar la cocina**. La plata prestada sí se puede apostar en el VS. El banco y el resumen del día muestran lo que viene (cuentas, cuotas y meta de ahorro) para que el jugador aprenda a administrarse: informa, no bloquea compras. Código en `TarjetaCtm.cs` y `Presupuesto.cs`.
    - **Pagos y boletas (2026-12-24)**: efectivo con boleta a mano y tarjeta con boleta digital del ficticio **Banco Patito**; una boleta por mesa con un renglón por plato. Al terminar de comer el cliente **pide la cuenta** (globo); el jugador lo toca, la boleta se escribe en 3 a 5 s, paga y se va. Si nadie va, a los 5 s puede ir el ayudante y a los 20 s deja el pago en la caja, sin castigo. Detalle en el capítulo 64 del Documento Maestro.
12. **Canon de Interfaz de Misiones: Prohibición de Modales Centrales Intrusivos y Doble Canal Esquina/Teléfono [R14] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: Queda estrictamente prohibido colocar modales o ventanas de misiones (`QuestModal`, etc.) anclados en el centro absoluto de la pantalla (`anchorMin = anchorMax = 0.5`) que tapen u ocluyan la vista del restaurante, la cocina o los comensales.
    - **Arquitectura de Doble Canal para Misiones**:
      1. *Canal Flotante de Esquina (HUD)*: Toda interfaz de seguimiento o consulta rápida en el HUD (`QuestHUDTrackerUI`, `QuestModal` compacto) debe estar anclada a la esquina superior (esquina superior derecha, `anchorMin = anchorMax = 1.0`, `pivot = 1.0, 1.0`, `sizeDelta = 440x560`), ocupando un ancho compacto con marco rústico y botón de cierre accesible.
      2. *Canal Integral Digital en el Smartphone (`PhoneUIController.ShowMissions`)*: El acceso completo, consulta detallada por categorías ("En Curso", "Completadas", "Comerciantes") y cobro de recompensas (oro y reputación) se realiza a través de la app dedicada **Misiones** dentro del smartphone, accesible desde el icono de aplicaciones del teléfono o al pulsar el botón "MISIONES" del dock de acciones.
13. **Arquitectura Modular Canónica de Cocina 16x6 por Zonas Funcionales [R15] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: El orden de la cocina en `02_Restaurant.unity` y en los planos de colocación (`KitchenLayoutPlan.cs`) debe respetar estrictamente la zonificación oficial de 16×6 casillas (`x: 8..23`, `y: 1..6`) delimitada en la infografía canónica (`media_1792713176376.jpg`) y en el paquete `BasicPack V4`:
      1. *Zona de Cocción (Rojo - Pared Sur x: 8..17, y: 1, worldY = -10.5)*: Especiero bajo en (8,1), Cocina a gas con olla al fuego (`stove_01`) en (9,1) [2x1], Freidora profesional (`station_freidora`) en (11,1) [1x1], Parrilla de hierro (`grill_01`) en (12,1) [2x1], Horno industrial (`station_horno_industrial`) en (15,1) [2x1], mesón (`kitchen_worktop`) en (17,1) [2x1] unido al industrial. El horno a leña (`station_horno`) se desbloquea con la expansión Huerto (`exp_crops`), decisión del dueño 2026-12-18.
      2. *Zona de Emplatado / Despacho (Morado - Pared Sur x: 18..23, y: 1, worldY = -10.5)*: Mesa con vajilla apilada en (19,1), Mostrador de entrega al comedor (`DeliveryCounter`) en (20,1) [3x1], Carrito móvil de servicio rodante de 3 pisos (`cart_service_wood_front`) en (22,1), Planta esquinera decorativa en (23,1).
      3. *Corredor Central Libre de 3 Casillas (y = 2, 3, 4, worldY = -9.5, -8.5, -7.5)*: Suelo de damero azul y blanco (`floor_checker_blue.png`). Queda terminantemente prohibido colocar electrodomésticos, muebles o recipientes en las filas centrales `y = 2`, `y = 3` o `y = 4`. Este pasillo debe permanecer 100% transitable para la IA del Chef y su Ayudante.
      4. *Zona de Lavado (Azul - Pared Norte x: 8..12, y: 5, worldY = -6.5)*: Planta esquinera en (8,5), Fregadero doble de acero inoxidable (`station_fregadero`) en (9,5) [2x1], Procesador culinario (`station_procesador`) en (11,5) [1x1], Papelera de residuos (`waste_bin`) en (12,5) [1x1].
      5. *Puerta Interior (Marrón - Centro x: 13, y: 6)*: Puerta batiente de vaivén centrada en `(-2.5, -5.0, 0)` conectando comedor y cocina, con pasillo despejado de entrada en `(13, 5)`.
      6. *Zona de Preparación (Verde - Pared Norte x: 14..18, y: 5, worldY = -6.5)*: Mesa de amasado y picado con tabla y cuchillo de chef (`station_mesaamasado`) en (14,5) [2x1], Mesón continuo de trabajo (`kitchen_worktop`) con contenedores mise-en-place y batidora en (16,5) [2x1].
      7. *Zona de Almacenamiento (Amarillo - Pared Norte x: 19..23, y: 5, worldY = -6.5)*: Arcón congelador (`station_congelador`) en (18,5) [1x1], Refrigerador alto de doble puerta con display (`station_refrigerador`) en (19,5) [2x1], Molino de grano (`station_molino`) en (21,5) [1x1], Microondas gourmet (`station_microondas`) en (22,5) [1x1], Planta esquinera en (23,5).
      8. *Comedor y Estilo Visual*: Comedor inicial humilde (decisión del dueño del 2026-12-17, registrada en `Reports/Dispatch/DECISION_COMEDOR_2026-12-17.txt` y en la sección 4.6): 4 mesas de madera rústicas (`table_wood`) con sillas de madera (`chair_wood`), cuadros en paredes, pizarra de menú y buganvilias esquineras. Las mesas elegantes (`table_dining_white` con mantel, `table_round_wood` de caoba y `table_bistro_small`) se compran después en el catálogo conforme el restaurante progresa. Escala modular coherente en todos los módulos (`KitchenFurniturePresentation` con `useKitchenModules = true`).
14. **Estándar Canónico de Pavimentación en Cemento Gris y Red Vial de Vicuña (Prohibición Estricta de Fondos Vacíos y Tonos Café) [R16] *(Ámbito R37: aplica a `05_Vicuna.unity`)* (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: El pavimento urbano y las veredas de Vicuña son estrictamente de **cemento/hormigón gris neutro**, **NUNCA DE COLOR CAFÉ NI TERRACOTA**. Asimismo, queda estrictamente prohibido dejar áreas transitables exteriores, calles, edificios o espacios públicos flotando sobre fondos vacíos o sobre el color de despeje de cámara (negro/azul oscuro).
    - **Especificaciones Técnicas Obligatorias de Pavimento**:
      1. *Veredas y Pavimento Urbano*: Uso exclusivo de `floor_cement_vicuna.png` ($32\times 32$ px, PPU = 16, FilterMode = Point, No Compression), estructurado en 4 baldosas biseladas por tile con micro-textura de cemento y promedio RGB estrictamente neutro (~`130, 133, 138`, sin dominantes café ni rojizas).
      2. *Calzadas*: Asfalto gris oscuro neutro (`road_asphalt_vicuna.png`) y soleras de andesita gris (`floor_solera_vicuna.png`). Queda terminantemente prohibido usar adoquines cafés o baldosas anaranjadas en la red vial urbana.
      3. *Red Vial Canónica Completa de Vicuña*:
         - *Calle San Martín (Oeste)* y *Calle Arturo Prat (Este)*: Se extienden de manera continua desde $Y = -22$ hasta $Y = 42$.
         - *Calle Gabriela Mistral (Norte)* y *Calle Chacabuco (Sur)*: Se extienden de forma continua desde $X = 18$ hasta $X = 74$.
         - *Calle Infante (Eje Sur Paralelo)*: Ubicada en $Y = -18$ ($Y: -22 \dots -14$, $X: 18 \dots 74$), con su calzada de asfalto gris, soleras de andesita y veredas norte ($Y = -15$) y sur ($Y = -21$).
         - *Manzana Sur de Casonas*: Asiento de vereda gris y patio bajo las casonas coloniales ($Y: -14 \dots -6$, $X: 26 \dots 54$) para eliminar cualquier vacío negro.
      4. *Bulevar de Expansión del Mercado Este*: El callejón lateral entre el muro este del restaurante ($X = 8.5$) y Calle San Martín ($X = 18$) debe estar pavimentado en cemento gris (`sortingOrder = -55`) y delimitado con soleras de andesita a lo largo de $X = 18$ para evitar que una futura expansión se fusione indiscriminadamente o colisione visualmente con la plaza.
15. **Estándar Canónico de Letreros Comerciales y Carteles de Expansión [R17] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: Queda estrictamente prohibido colocar carteles vacíos, en blanco o sin título, tanto en los puestos comerciales como en los carteles de desbloqueo de expansión del restaurante.
    - **Carteles de Expansión del Restaurante**:
      1. Los 4 carteles de expansión (`ExpansionSign`) deben utilizar sus sprites pixel art dedicados ($56\times 48$ px, PPU = 16) con tallado de alta legibilidad, letras doradas/crema y micro-icono temático característico:
         - `sign_expansion_crops.png`: Título **"HUERTO"** + micro-icono de zanahoria/cultivo fresco.
         - `sign_expansion_terrace.png`: Título **"TERRAZA"** + micro-icono de taza de café humeante y sombrilla.
         - `sign_expansion_crafting.png`: Título **"TALLER"** + micro-icono de espiga de trigo dorado y yunque.
         - `sign_expansion_market.png`: Título **"MERCADO"** + micro-icono de toldo rayado y moneda de oro.
      2. No usar tablones de madera en blanco (`sign_wood.png`) huérfanos.
16. **Inviolabilidad Estructural y de Pisos del Restaurante [R18] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: El recinto del restaurante es un edificio cerrado sagrado e inviolable. Queda **TERMINANTEMENTE PROHIBIDO** generar, inyectar, solapar o colocar adoquines de calle, pavimento exterior, veredas o fondos urbanos dentro de la huella del restaurante ($X: -8.5 \dots 8.5$, $Y: -11.5 \dots 5.0$).
    - **Integridad Invariable de Pisos y Muros Interiores**:
      1. El piso del comedor (`Floor_Dining`) es de madera noble (`floor_restaurant_wood.png`, $16\times 9$).
      2. El piso de la cocina (`Floor_Kitchen`) es el damero azul y blanco (`floor_kitchen_checker.png`, $16\times 6$).
      3. Ambos deben mantenerse estrictamente en `sortingOrder = -30`, por encima de cualquier terreno o pavimento exterior (`sortingOrder <= -55`), y por debajo del mobiliario (`sortingOrder >= 0`).
      4. Los muros (`Wall_Left`, `Wall_Right`, `Wall_Bottom`) deben residir en `sortingOrder = -20` (o superior) para no ser tapados jamás por fondos o elementos exteriores.
      5. La modificación de fondos exteriores o urbanismo NUNCA debe alterar la jerarquía de capas ni tocar los GameObjects dentro de `--- RESTAURANT STRUCTURE & FLOORS ---`.
17. **Fidelidad Territorial Canónica 2026 de Vicuña y Catálogo Comercial [R22] *(Ámbito R37: aplica a `05_Vicuna.unity`)* (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: La recreación urbana de Vicuña debe apegarse estrictamente a los 45 puntos de referencia e hitos comerciales documentados en `Investigacion_Vicuna_Unificada_2026.docx` y validados en Google Maps.
    - Se prohíben fachadas genéricas o tiendas inventadas. Toda fachada en las 4 calles que enmarcan la Plaza Gabriela Mistral debe representar un establecimiento real con su numeración municipal y tipología (Heladería La Bilbaína, Café Zamora, Fuente de Soda El Cobre, Chivato Negro, Farmacia Cruz Verde, BancoEstado, Supermercado Unimarc, La Casona 234, Terral Hotel & Spa, Teatro Municipal, etc.).
    - **Enmienda del propietario (2026-12-26)**: el BancoEstado de Chacabuco 384 es el **Banco Patito** (ficticio) en la ciudad y en el mapa, en la misma ubicación real. No debe aparecer ningún banco real en el juego. Los demás nombres se cambian solo cuando el dueño apruebe la lista.
    - **Enmienda del propietario (2026-12-26), ciudad por secciones**: Vicuña centro se juega en **16 secciones** (S1 a S16) cortadas por el eje de las calles, que se cargan y se sueltan al caminar, en PC y en celular, al estilo de los juegos clásicos de aventura. Tabla en `CiudadSecciones.cs`; plano aprobado en `Reports/QA_Capturas/mapa_16_secciones.png`. `05_Vicuna.unity` queda como fuente y no se borra. El **teléfono muestra siempre el mapa completo**, aunque haya una sola sección cargada, con guía hasta el lugar que elija el jugador.
18. **Blindaje Perimetral del Mundo y Prohibición de Caída a la Zona Negra [R23] *(Ámbito R37: límites urbanos en `05_Vicuna.unity`; interior cerrado con fondo negro exterior en `02_Restaurant.unity`)* (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: Queda terminantemente prohibido que el jugador pueda caminar hacia la zona negra o fondo vacío exterior.
    - La escena debe contar con un sistema cerrado de colisionadores de contención perimetral (`WorldBounds_North`, `WorldBounds_South`, `WorldBounds_East`, `WorldBounds_West`), asegurando que todo movimiento quede restringido al pavimento urbano continuo.
    - El corredor de conexión entre el restaurante y la plaza debe estar claramente guiado por soleras, bulevares pavimentados, jardineras y señalética, sin discontinuidades de piso ni aberturas hacia el vacío.
19. **Distinción Estricta entre Red Vial Vehicular y Paseos Peatonales de la Plaza [R24] *(Ámbito R37: aplica a `05_Vicuna.unity`)* (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: La Plaza Gabriela Mistral es un parque histórico exclusivamente peatonal, NO una calzada vehicular.
    - Queda **estrictamente prohibido** colocar asfalto vehicular (`road_asphalt_vicuna`) o líneas amarillas discontinuas de carretera dentro del cuadrante de la plaza ($X \in [26, 86], Y \in [2, 52]$, centro $(56, 27)$, 60×50 tiles; ampliación plaza R2 2026-12-16, decisión del dueño).
    - Los senderos interiores y anillos ovales/diagonales (`PlazaTile_diagonales5`, `PlazaV3_AnilloMedio`, `PlazaV3_AnilloExterior`, `PlazaV3_CirculoCentral`) se pavimentan exclusivamente con baldosas/adoquines peatonales.
    - El asfalto vehicular (`road_asphalt_vicuna.png`) se reserva única y exclusivamente para las calzadas perimetrales exteriores y la red vial OSM de Vicuña (`vicuna_trama.json`).
    - El Escenario Cultural de la plaza (`cand_decor_escenario_plaza_mistral.png`, GUID `cb3d8148638a480da9a7a1abceb1c836`) debe permanecer serializado en $(X = 56.0, Y = 6.0)$ con `sortingOrder = 8` y su respectivo `BoxCollider2D` (ampliación plaza 60×50 R2 2026-12-16, decisión del dueño).
20. **Perspectiva de Damero Colonial, Intersecciones e Integridad sin Zonas Negras [R25] *(Ámbito R37: aplica a `05_Vicuna.unity`)* (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: Las calles no deben terminar abruptamente en el aire al llegar a las esquinas. En el damero colonial español de Vicuña, las calles perpendiculares se cruzan formando intersecciones reales de 4 esquinas según la trama real OSM (`Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/OSM/vicuna_trama.json`, 1 tile = 3 m con exageración local de plaza 60×50).
    - Alrededor de la Plaza Gabriela Mistral ($X \in [26, 86], Y \in [2, 52]$, centro $(56, 27)$), las 4 calles perimetrales se desplazan hacia afuera: Calle San Martín (Oeste, $X \approx 22$), Calle Arturo Prat (Este, $X \approx 90$), Calle Gabriela Mistral (Norte, $Y \approx 56$) y Calle Chacabuco (Sur, $Y \approx -2$, frente comercial del restaurante y proveedores).
    - Dentro de los límites del mundo de `05_Vicuna.unity` (`playable_bounds` y `world_bounds` de `vicuna_trama.json`), no debe existir ningún pixel de fondo negro o vacío desatendido: todo el suelo se cubre mediante `Tilemap_GroundBase` (`floor_cement_vicuna` dentro del área caminable y valle/cerros fuera), preservando siempre `WorldBounds` cerrados (R23) y la huella del restaurante interior en `02_Restaurant.unity` (R18/R37).
21. **Contrato uGUI de Catálogos y Prevención de Placeholders Blancos [R27] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: Ningún menú, modal de compras, inventario o catálogo del juego puede mostrar cuadrados blancos vacíos ni textos de recetas o productos truncados por falta de espacio.
    - **Reglas de Implementación en uGUI**:
      1. **Búsqueda Jerárquica Confiable**: `Transform.Find` no es recursivo. Si un icono o texto está encapsulado en un marco decorativo (`IconFrame`), debe buscarse como `Find("IconFrame/Icon")` o de forma recursiva.
      2. **Fallback Canónico de Sprites**: Los datos de venta deben enlazar al sprite canónico del item. En caso de ausencia en el catálogo, debe consultarse dinámicamente el `IngredientSO` (`Resources.Load<IngredientSO>("Ingredients/" + itemID).icon`) o `Food/InUse/` correspondiente.
      3. **Blindaje contra Placeholders**: Si un sprite no está asignado, `Image.enabled` debe ser `false`. Queda prohibido dejar componentes `Image` con `sprite = null` y color blanco renderizando cuadros en pantalla.
      4. **Dimensionamiento Textual y Contraste**: Los nombres de productos deben disponer de mínimo 250 px de ancho con fuentes legibles y colores cálidos oscuros (`Color(0.20f, 0.12f, 0.08f)`), sin solapamientos con la barra de herramientas o textos de relación del NPC.
      5. **Contención de Scroll**: Los contenedores con desplazamiento deben implementar `RectMask2D` para evitar que los ítems desborden sobre los encabezados o modales padres.
22. **Contrato Canónico de Controles Móviles, Desaglomeración de HUD y Calibración Tipográfica [R28] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**:
      1. *Controles Táctiles Exclusivos para Móvil*: En dispositivos móviles y táctiles, la interfaz debe contar con un **Joystick Virtual de movimiento en la esquina inferior izquierda** (`ui_touch_joystick_base` + `ui_touch_joystick_knob`) y un **Botón Circular de Acción en la esquina inferior derecha** (`ui_touch_action_button`) para interactuar, cocinar y cosechar. En PC (escritorio), estos controles deben permanecer **estrictamente desactivados y ocultos** (`gameObject.SetActive(false)`), manteniendo la vista 100% limpia para teclado y ratón.
      1b. *Según lo que se usa (enmienda del propietario 2026-12-26)*: los controles táctiles aparecen solo mientras el jugador toca la pantalla y se esconden apenas usa teclado, ratón o mando, también en la pelea del VS. La fuente única es `EntradaActual` (`Scripts/Input/EntradaActual.cs`); ningún menú debe decidirlo por su cuenta.
      2. *Desaglomeración del HUD*: Queda estrictamente prohibido apilar torres continuas de botones (`COMANDAS` + `CONSTRUIR/INVENTARIO/MISIONES` + `TELÉFONO`) en el lateral de la pantalla que tapen las calles o el restaurante. Los botones deben contar con espaciado respirable; la barra superior debe centrar los controles de operaciones (`ABIERTO`, `PERSONAL`, `MAESTRÍA`), y el botón de `PAUSA` jamás debe solaparse con el reloj.
      3. *Integridad de Widgets de Comandas*: Las barras de progreso o paciencia en comandas deben anclarse en `Vector2.zero` para que su ancho dinámico jamás desborde ni genere líneas horizontales anómalas sobre el escenario.
      4. *Legibilidad Tipográfica*: Los tamaños de fuente no deben dividirse por el factor de escala de pantalla. En móvil, los textos de menú, estado y misiones deben tener un tamaño mínimo de 14-16 pt con alto contraste para una lectura natural.
23. **Regla Canónica de Audio & Multimedia — Radio Elqui V2 [R29] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**:
      1. *Interfaz Única de Audio*: La pantalla de música del teléfono móvil es única y exclusivamente **Radio Elqui**. Queda terminantemente prohibido reintroducir interfaces, botones, pestañas o integraciones a Spotify o YouTube Music. El tile del lanzador del teléfono y la cabecera del reproductor deben llevar el nombre canónico **Radio Elqui**.
      2. *Fuentes Autorizadas y Privacidad*: La reproducción musical se restringe estrictamente a las APIs públicas autorizadas de Audius, ccMixter (solo CC BY) y Openverse (solo CC0/CC BY), y a los archivos locales personales del jugador (`.mp3`, `.wav`, `.ogg`). Está prohibido solicitar contraseñas, tokens, credenciales o utilizar scrapers que eludan DRM.
      2b. *Detección de Música del Dispositivo (enmienda del propietario 2026-12-23)*: Se autoriza que el juego **identifique** la canción que suena en el aparato del jugador desde cualquier app (Spotify, YouTube Music, navegador, etc.), al estilo del estado "Escuchando" de Discord, leyendo únicamente el título y el artista que expone el sistema operativo (controles multimedia de Windows; acceso a notificaciones de medios en Android con permiso explícito del jugador). Es solo lectura: no se reproduce, controla ni descarga esa música, no se usan APIs de Spotify/YouTube ni cuentas, contraseñas o tokens. El género puede buscarse en un catálogo público gratuito sin clave solo si el jugador activa la opción, con caché en `RadioElqui/musica_usuario.json`. Sigue prohibido reintroducir interfaces o pestañas de Spotify/YouTube en el teléfono.
      3. *Aislamiento Estricto de Persistencia*: Toda persistencia de playlists, canciones en cola e historial musical debe guardarse atómicamente en `Application.persistentDataPath/RadioElqui/musica_usuario.json`. Queda terminantemente prohibido modificar `SaveData.cs` para datos de usuario de la radio, garantizando la inviolabilidad del savegame principal del restaurante.
      4. *Parser CSV/TXT Riguroso*: El desentrecomillado de metadatos importados debe realizarse de forma simétrica con `Unquote()` (verificando que inicie y termine simultáneamente con comillas) y nunca mediante llamadas directas a `Trim('"')` para evitar mutilar obras o artistas con comillas internas legítimas (ej. `Grupo "Elqui"`).
24. **Regla de Composición de Test Runners en Unity Batchmode [R30] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA**: Los métodos ejecutores de suites de pruebas individuales (`RunAllTestsBatch`, `RunCanonTestsBatch`, `RunVerification`, etc.) deben retornar siempre un estado booleano o de recuento de aserciones y **NUNCA DEBEN INVOCAR `EditorApplication.Exit()` DIRECTAMENTE**.
    - La terminación del proceso batchmode de Unity debe ser potestad exclusiva y centralizada del método de lanzamiento raíz (Master Launcher / CI Dispatcher) tras completar secuencialmente todas las suites programadas y volcar los reportes de integración a disco.
25. **Invocación de Unity CLI en PowerShell con Rutas con Espacios [R31] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TÉCNICA OBLIGATORIA**: Al invocar el ejecutable de Unity desde PowerShell mediante `Start-Process`, el parámetro `-ArgumentList` debe pasarse como una **única cadena de texto unificada** con comillas dobles internas escapadas para evitar que PowerShell particione los argumentos en rutas con espacios como `D:\escritorio\My project`.
    - Patrón canónico: `-ArgumentList "-projectPath `"$projectPath`" -batchmode -quit -licensingIpc LicenseClient-seba5 -executeMethod Namespace.Class.Method -logfile `"$logPath`"".`
26. **Salvaguarda Táctil de Cámara en Dispositivos Móviles (`TouchInputManager`) [R32] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TÉCNICA OBLIGATORIA**: En `TouchInputManager`, cada toque en fase inicial (`TouchPhase.Began` o `InputActionPhase.Started`) debe auditar si se originó sobre un elemento interactivo del Canvas (`EventSystem.current.IsPointerOverGameObject(touchId)`).
    - Mientras un toque haya iniciado sobre la interfaz de usuario, queda **estrictamente prohibido** transferir su desplazamiento o delta de movimiento a la cámara ortográfica del mundo, garantizando que el uso de joysticks virtuales, scrolls o botones no desplace accidentalmente la vista del restaurante o la villa.
27. **Estándar Canónico de Variantes Horarias en Arquitectura (Muros, Puertas y Edificios en 4 Fases) [R33] (DIRECTIVA EXPRESA)**:
    - **DIRECTIVA TAXATIVA DEL USUARIO**: Al generar variantes horarias para muros, puertas y edificios (estados de día, mañana, tarde y noche), queda **TERMINANTEMENTE PROHIBIDO alterar, redibujar o deformar la geometría, silueta o detalles del pixel art base original**.
    - **Regla de Gradación Cromática Pura**:
      1. *Mañana (`_dawn`, 05:00 - 08:30)*: Atmósfera fresca matutina del valle; sombras sutiles con tono lavanda/azulino suave y realces suaves en melocotón/oro pálido desde el este.
      2. *Día (Base, 08:30 - 18:00)*: Sprite original diurno sagrado e intacto.
      3. *Tarde (`_sunset`, 18:00 - 20:30)*: Puesta de sol dorada del Elqui; tonos cálidos ámbar, terracota y ocre, sombras crepusculares cálidas.
      4. *Noche (`_night`, `_night_lit`, `_night_unlit`, 20:30 - 05:00)*: Tinte nocturno índigo/pizarra con reflejo lunar superior. Ventanas iluminadas con resplandor cálido (2400K) en `_night_lit` y penumbra en `_night_unlit`. Prohibición absoluta de parches negros planos.
    - **Sincronización Dual**: Todo activo debe existir tanto en `Art/` como en `Resources/` con sus respectivos `.meta` (PPU = 16, Point Filter, No Compression).
18. **Estándar de Sincronización entre Generadores de Escena, Metadatos de Personajes y Suites de Regresión [R18] (DIRECTIVA EXPRESA)**:
    - **Invariante Escena-Test**: Todo ajuste a generadores procedurales (`RestaurantSceneSetupEditor.cs`, `BuildManager.cs`, etc.) en rutas de sprites de puertas (`door_kitchen_closed.png`), mobiliario o utilería (`Prop_CartService`, escala canónica 0.18, posición `(6.5, -10.5, 0)`) debe mantener paridad total y actualizar sincrónicamente las expectativas en `CharacterAndRestaurantVisualRegressionTests.cs` y viceversa.
    - **Invariante de Atuendos de Personajes**: Cuando un personaje recibe controladores de animación de chef (`ChefBlack`/`ChefWhite`) y atuendos completos (como Millaray), debe actualizarse su estatus y retirarse de las listas de exclusión de ropa de calle única (`StreetClothesOnlyIds` en `StreetClothesPlayerSelectionTests.cs`) para reflejar su nueva capacidad culinaria.
    - **Ejecución en Modo Batch sin Audio**: Las pruebas que dependen de flujos de reproducción de audio en tiempo real (`RadioElquiTimelineFunctionalQaTests`) deben verificar `Application.isBatchMode` o ausencia de hardware de audio para omitir gracefully con `Assert.Ignore`, previniendo fallos espurios en entornos de integración continua (CI) y compilación batch.
19. **Contratos Canónicos de Persistencia Polimórfica y Rutinas de IA [R19] (DIRECTIVA EXPRESA)**:
    - **Persistencia en Mocks (`SaveManager`)**: Las propiedades clave de `SaveManager` (`CurrentSave`, `SaveData`, `MarkDirty`) son estrictamente `virtual`. Cualquier mock de prueba debe extender `SaveManager`, sobreescribir con `override` y registrarse en el GameObject de prueba, garantizando que llamadas a través del singleton `SaveManager.Instance` escriban en el mock sin corromper archivos reales.
    - **Transiciones de Horario Comercial (`VendorScheduleController`)**: El estado `_tradingOpen` es la fuente de verdad persistida. Los eventos de reloj (`ClockTick`) comparan `shouldOpen` contra `_tradingOpen`, actualizan sprites visuales (abierto/cerrado) y ejecutan desplazamientos verificados (`onComplete`) antes de transicionar estados.
    - **Liberación Atómica de Reservas de Ayudantes (`WorkerController`)**: En `ReleaseReservations()`, es obligatorio limpiar tanto `isCleaningReserved` como `isOrderTakingReserved` en la mesa asignada, y llamar a `GetComponent<KitchenActor>()?.CancelTask()` para desocupar estaciones y electrodomésticos, previniendo estados huérfanos o mesas permanentemente bloqueadas.
20. **Estándar Canónico de Huerto Lateral, Bulevar Norte y Escena Interior de Tiendas [R20] (DIRECTIVA EXPRESA)**:
    - **Zonificación del Huerto Oeste y Delimitación Rústica**:
      - Los cultivos agrícolas (`CropPlot`) residen exclusivamente en el huerto lateral oeste ($X: -18 \dots -10$, $Y: -4 \dots 0$) estructurados en cuadrícula limpia 3×2 con índices únicos de parcela (0 a 5).
      - El perímetro del huerto está delimitado por cercado rústico (`fence_rustic.png`, PPU 16) con colisionadores físicos, manteniendo un acceso libre y despejado en $X = -22, Y = 2$ junto al cartel de expansión (`ExpansionSign_exp_crops`).
      - **Queda estrictamente prohibido** colocar parcelas de tierra en la vereda frontal o frente a las puertas y ventanales del restaurante ($Y = 6.0$).
    - **Bulevar Comercial Norte y Pavimentación Continua**:
      - Los puestos comerciales y sus fachadas coloniales se sitúan en el bulevar norte en $Y = 21.0$ con separación horizontal de 6 unidades entre puestos ($X = -18, -12, -6, 0, 6, 12, 18$), proporcionando amplitud y respiración respecto a la pared trasera del restaurante.
      - Todo el bulevar norte cuenta con base continua de baldosas de cemento gris (`floor_cement_vicuna.png`, PPU 16, `sortingOrder = -60`), extendida desde $X = -20$ hasta la red vial este.
    - **Arquitectura Canónica de Tiendas Interiores (`04_ShopInterior`)**:
      - Cada local comercial exterior (`VendorBuilding`) permite el ingreso a su espacio interior en la escena dedicada `04_ShopInterior.unity` vía `ShopTransitionManager.EnterShop(...)`.
      - Toda tienda interior se construye con piso de madera noble ($16\times 12$ unidades), muros perimetrales, **mostrador principal de madera** (`Mostrador_Principal`), comerciante especializado detrás del mostrador con prompt táctil (`[Tocar para Comprar]`), estanterías temáticas organizadas por rubro culinario (Lotes 01 a 08 de alimentos canónicos), puerta de salida hacia la villa con restauración de posición del jugador (`RestaurantBootstrap.RestorePlayerExteriorPosition`) y banner HUD con botón de salida.
    - **Higiene de Raycasts en UI y Mentor Don Mateo**:
      - En pancartas de tutorial (`TutorialUI`), los fondos de pergamino (`innerParchment`), retratos y bloques de texto deben tener estrictamente `raycastTarget = false` para garantizar que los clics del usuario lleguen con total fluidez a los botones `NextBtn` y `SkipBtn`.
      - El avatar del Chef Mentor Don Mateo se representa como un chef humano mayor, cálido y venerable en retrato circular con marco de madera colonial (72×72 px, PPU 16), prohibiéndose representaciones geométricas o placeholders simplistas.
21. **Estándar Canónico de Fachadas Comerciales, Colisionadores 4×5 y Ciclo Horario Dinámico [R21] *(Ámbito R37: tiendas y `RestaurantFacade` en `05_Vicuna.unity`)* (DIRECTIVA EXPRESA)**:
    - **Geometría y Colisionadores Físicos Completos**:
      - Toda fachada de edificio comercial o tienda (tamaño 4×5 tiles / 64×80 px) DEBE poseer un `BoxCollider2D` sólido (`isTrigger = false`) con `size: (4.0, 5.0)` y `offset: (0.0, 2.5)` (con pivot `BottomCenter`).
      - Está terminantemente prohibido usar colisionadores de media altura o dejar el tejado/ventanal superior sin colisión que permita al jugador atravesar la estructura.
    - **Zonificación en Bulevar Norte (Calle Gabriela Mistral)**:
      - Las 7 tiendas del bulevar norte (`Tienda_Pescaderia_Lucas`, `Tienda_Carniceria_Bruno`, `Tienda_Verduleria_Elena`, `Tienda_Panaderia_Tomas`, `Tienda_Especias_Condimentos`, `Tienda_Bazar_Amelia`, `Tienda_Queseria_Sofia`) se ubican a $Y = 21.0$ en coordenadas $X: -18, -12, -6, 0, 6, 12, 18$.
      - Sus techos alcanzan $Y = 26.0$, dejando 1 unidad de margen antes de la vereda sur de Gabriela Mistral ($Y = 27.0$) y liberando 15 unidades de bulevar transitable continuo con baldosas de cemento gris hacia el restaurante.
    - **Higiene Visual de Puestos Coexistentes**:
      - Cuando un objeto comercial en `PuestosMercado` aloje a un NPC vendedor, su `SpriteRenderer` de puesto de feria genérico (`shop_market_stall.png`) debe estar deshabilitado (`m_Enabled = 0`) para evitar solapamientos de toldos anaranjados sobre la fachada del edificio.
      - El NPC vendedor debe situarse en posición local `(-0.6, -0.5, 0)` para quedar visible en el umbral/mostrador.
    - **Ciclo Horario Comercial de 5 Estados**:
      - `StallVisualStateController` coordina las transiciones visuales mediante las 5 variantes PNG canónicas:
        1. *Mañana (05:00 - 08:30)*: `_dawn` (vitrina abierta, sol naciente).
        2. *Día (08:30 - 17:00)*: Sprite base diurno abierto.
        3. *Tarde (17:00 - 20:30)*: `_sunset` (vitrina abierta, calidez crepuscular).
        4. *Noche con luz (20:30 - 23:30)*: `_night` o `_closed_lit` (cerrado a la venta, luz cálida 2400K tras el cristal).
        5. *Madrugada (23:30 - 05:00)*: `_closed` (postigos de madera bajados en penumbra).
      - `VendorScheduleController`: Horario de atención comercial oficial de 06:00 a 20:30 (`openAtMinute = 360`, `closeAtMinute = 1230`).
28. **Invocación Resiliente en el Bus de Eventos Estáticos (`GameEvents`) [R34] (DIRECTIVA TÉCNICA OBLIGATORIA)**:
    - **DIRECTIVA TÉCNICA OBLIGATORIA**: En delegados multicast estáticos con múltiples observadores (como `OnClockTick`), **NUNCA invocar directamente `OnEvent?.Invoke()` a ciegas**.
    - Se debe recorrer `GetInvocationList()`, omitir instancias de `UnityEngine.Object` destruidas (`target == null`) y encapsular la llamada de cada delegado en un bloque `try-catch` individual para impedir que una excepción aislada en un suscriptor interrumpa la cadena de eventos del juego.
29. **Canon de Equidad, Aislamiento y Gating en el Modo Chef VS Chef [R35] (DIRECTIVA EXPRESA)**:
    - **Enmienda del propietario (2026-12-27), nivel 5**: la **ciudad** y el **multijugador** (salas, cooperativo, recetas y VS) se abren al llegar al **nivel 5**, cada uno con su tutorial, una vez por partida. Reemplaza el "bloqueado hasta certificar" de abajo y el lanzamiento solo con restaurante. Código: `CityAccessConfig.cs`, `MultijugadorAcceso.cs`, `TutorialNivel5.cs`. Los escenarios de pelea nuevos, las novedades, el mensaje de mantenimiento y los interruptores de ciudad y multijugador salen del panel de Django (`villa_chef_api/contenido`, `ContenidoRemoto.cs`); sin servidor, el juego funciona igual. Mapas, personajes y mecánicas nuevas necesitan otra versión del juego.
    - **DIRECTIVA EXPRESA DEL USUARIO**: El modo versus opera bajo la regla de "el que venda más gana", pero **permanece estrictamente bloqueado (`ChefVsChefController.IsVsModeUnlocked = false`) hasta que la jugabilidad base esté 100% certificada**.
    - En la arena de competencia (`ArenaVsLayoutBuilder`, `ArenaVsSandboxInventory`), ambos jugadores reciben una dotación simétrica idéntica de estaciones, recetas e ingredientes en memoria sandbox. La partida individual de guardado está 100% protegida y aislada.
    - **Enmienda del propietario (2026-12-25)**: el VS son **3 rondas**. Las 2 primeras son de conectar 3 platillos, 90 segundos cada una; gana la ronda quien vende más, y con 5 % de diferencia o menos nadie la gana. Si después de las 2 quedan iguales, la tercera es la pelea: los chefs rompen los tableros en una cinemática, aparece el VS con los dos personajes y pelean **en tiempo real, como un juego de pelea clásico: pad para moverse y saltar, y botones de puño, patada y defensa; nunca por turnos**. Es de **puros combos, al estilo Street Fighter**; los milagros serán habilidades más adelante y todavía NO se implementan. Los cuadros de pelea se **dibujan desde cero** (nunca armados con recortes) y van en `Resources/Characters/Pelea/{id}_negro|_blanco.png` (1280x1920, 24 poses, se arman con `Reports/Dispatch/arte/empaqueta_pelea.py`). Dura hasta 60 segundos o hasta el nocaut. En los últimos 15 segundos de cada ronda suena la música de suspenso. Se juega contra la máquina, por Wi-Fi o por internet con código de sala. Reemplaza a la arena de cocinas espejo. Sigue bloqueado para el público. Detalle: capítulo 66 del Documento Maestro.
    - **Enmienda del propietario (2026-12-26), tres modos a elegir**: antes de practicar o de crear una sala, el jugador elige en `ElegirModoVsUI`: **Duelo completo** (las 3 rondas de arriba), **Solo conecta 3** (al mejor de 3 rondas de 90 s, sin pelea; si quedan iguales en rondas gana quien vendió más en total) o **Pura pelea** (al mejor de 3 asaltos de hasta 60 s). Quien crea la sala decide el modo y el otro chef lo ve antes de apostar. El ranking por internet solo cuenta el Duelo completo. En la pelea, los golpes fuertes hacen caer **billetes** (antes ingredientes): es solo un dibujo, no mueve plata. Al terminar, cada chef dice una frase escrita como habla en la vida real (`FrasesVs.cs`; no corregir su ortografía, sin garabatos fuertes).
    - **Enmienda del propietario (2026-12-26), diagonales y presentación**: los platillos se mueven y se juntan también **en diagonal** (8 direcciones). Para que las cadenas no se hagan eternas hay **7 platillos** distintos (`Junta3Logica.Tipos`); no bajar ese número sin volver a medir. El menú de modos (`ElegirModoVsUI`) muestra cada modo jugándose en su tarjeta y la rotura de tableros es una cinemática (`Junta3UI.Pelea.cs`, `PantallaRota.cs`); no volver a versiones simples.
    - **Enmienda del propietario (2026-12-26), empate y ronda 4**: si la partida queda empatada, una escena corta muestra el empate y los dos chefs eligen entre **quedar empatados** o el **desempate final (ronda 4)**. La ronda 4 solo se juega si los dos la aceptan, lleva la canción más pesada (`Music/VS/metal_4`) y nunca hay ronda 5. Con empate las apuestas se devuelven. Código en `DesempateVs.cs` y `Junta3UI.Empate.cs`.
    - **Enmienda del propietario (2026-12-25), apuestas**: antes de un VS entre dos personas, los chefs pueden acordar una apuesta de **monto libre** (tope: 20 % de la plata del que tiene menos). Los dos tienen que aceptar el mismo monto; se descuenta al partir y el ganador se lleva el pozo. Quien abandona pierde su apuesta; si falla la conexión, se devuelve. No hay apuestas contra la máquina. Es la única excepción a que el VS no toque la partida guardada, y queda anotada en el Banco CTM. La plata del juego nunca se podrá comprar con dinero real.
30. **Canon de Métodos de Juego Tripartitos (PC, Táctil y Gamepad) [R36] (DIRECTIVA EXPRESA)**:
    - Villa del Chef ofrece paridad de control en PC (WASD/flechas + click/E/Enter), Táctil Móvil (Joystick Virtual en cuadrante inferior izquierdo + tap contextual) y Gamepad (stick analógico 360° + botón A para interactuar + botón Y para teléfono).
    - Todo control de cámara y movimiento respeta `UIInputFocusGuard` y el bloqueo de interfaz del teléfono para evitar zooms o movimientos inadvertidos al manipular menús.
31. **Separación Canónica entre Restaurante Interior (`02_Restaurant`) y Ciudad de Vicuña (`05_Vicuna`) [R37] (DIRECTIVA EXPRESA — Decisión del propietario 2026-12-16, aclaración R1C)**:
    - **`02_Restaurant.unity` (Solo Interior del Edificio rodeado de Fondo Negro)**: Contiene exclusivamente el interior del edificio del restaurante: comedor, cocina 16×6 (R15 intacto), muros y pisos interiores (R18 intacto), mobiliario, ayudante, jugador, y comensales que aparecen y se retiran en el **umbral interior de `Entrance_DoubleDoors` `(16, 15)`**. Todo lo exterior a los muros del edificio es **fondo negro sólido (`Camera.backgroundColor = Color.black`, `CameraClearFlags.SolidColor`)**, sin patio exterior, sin parronales, sin maicillo, sin cercos, sin árboles exteriores, sin banca ni faroles exteriores.
    - **Habitaciones Interiores de Expansión (`Restaurant_Expansion_Rooms`)**: Las 4 expansiones (`exp_crops` Huerto = patio de luz interior techado con las 6 `CropPlot` 3×2; `exp_terrace` Terraza = galería interior con piso de baldosa de greda; `exp_crafting` Taller = sala interior; `exp_market` Mercado = sala interior) son **habitaciones del mismo edificio pegadas a sus muros**, con muros, piso y puerta interior, rodeadas de negro. Permanecen **bloqueadas** (muro sellado con `ExpansionSign` del lado interior y sin puerta abierta) hasta ser compradas; al comprarse (`RestaurantExpansionRoom` + `GameEvents.OnExpansionUnlocked`), se abre su puerta interior y `CameraController2D` expande dinámicamente sus límites de clamp.
    - **Cámara Interior (`CameraController2D`)**: Sigue al jugador centrado (`isFollowing = true`, `followOffset = Vector2.zero`), acotada a los muros del edificio base + habitaciones desbloqueadas (`dynamicRoomBounds = true`, `useCustomBounds = true`), con zoom por defecto cercano (`defaultZoom = 5.0f`) para que cocina y comedor sean legibles en móvil.
    - **`05_Vicuna.unity` (Escena Propia de la Ciudad)**: Contiene íntegramente la ciudad de Vicuña (Plaza Gabriela Mistral V3 con diagonales, anillos ovales, memorial v5 protegido al centro, escenario y 8 puestos; bulevar norte con las 7 tiendas `VendorBuilding`/`ShopDoor`; feria, alameda, manzanas, calles, fachadas, Torre Bauer v4 protegida, cerros, NPCs y `WorldBounds` urbanos). Los builders `PlazaCompositionBuilder` y `BuildPlazaV3AndSectorsBatch` construyen en `05_Vicuna.unity`.
    - **Edificio `RestaurantFacade` y Puertas**: En `05_Vicuna.unity` donde se ubicaba el restaurante existe `RestaurantFacade` (`SpriteRenderer`, `BoxCollider2D` sólido R21 `4×5` con `offset (0, 2.5)`, `RestaurantFacadeStage` que carga `Resources/Decorations/restaurant_facade_stage0..3` con respaldo temporal `facade_casona_colonial_vicuna` + marcador `TODO_ARTE_restaurant_facade`, e hijo trigger `RestaurantDoor` con `RestaurantDoorTrigger`).
    - **Transiciones y Persistencia Null-Safe**: `ShopTransitionManager` gestiona `02_Restaurant` ↔ `05_Vicuna` ↔ `04_ShopInterior`, preservando la posición exterior frente a `RestaurantDoor` o la tienda correspondiente. `SaveData` persiste `currentSceneName` y `hasExteriorPosition`/`exteriorPosX..Z` de forma null-safe; saves antiguos sin estos campos arrancan siempre en `02_Restaurant`.
    - **Bloqueo por Tutorial y Restricción de Construcción**: Salir por `Entrance_DoubleDoors` (`RestaurantExitDoorTrigger`) queda bloqueado mientras `TutorialManager` no marque el tutorial completo, mostrando el aviso `"Termina el tutorial para salir a Vicuña"`. El modo construcción (`BuildManager`) solo se permite dentro de `02_Restaurant`. Reloj, economía, misiones y Radio Elqui operan en ambas escenas.
    - **Batch R1 / R1C (R30)**: `PlazaCompositionBuilder.SplitRestaurantAndCityBatch()` y `PlazaCompositionBuilder.PolishRestaurantInteriorBatch()` operan sin `EditorApplication.Exit()`, registran `05_Vicuna.unity` en `EditorBuildSettings` y guardan las escenas.

---

## 3. Estructura de Directorios (`Assets/_Projet`)

```text
Assets/_Projet/
├── Art/
│   ├── Characters/         # Sprites de Jugador, Clientes, Trabajadores, NPCs
│   ├── Construction/       # Paredes, Suelos, Puertas, Ventanas
│   ├── Environment/        # Tilesets de terreno, césped, caminos
│   ├── Exterior/           # Vallas, huertos, cultivos
│   ├── Food/               # Ingredientes crudos y platos preparados
│   ├── Furniture/          # Mesas, Sillas, Mostradores, Estaciones de cocina
│   ├── UI/                 # Iconos, botones, paneles, fondos
│   └── _Unused_Library/    # Banco de iconos y assets listos para clasificar
├── Audio/
│   ├── Music/              # Música de fondo ambiental / cozy
│   └── SFX/                # Sonidos de monedas, cocción, level up, etc.
├── Prefabs/
│   ├── Characters/         # Prefabs de Clientes y Trabajadores con IA
│   ├── Construction/       # Prefabs de muros y suelos
│   ├── Crops/              # Prefabs de parcelas de cultivo
│   ├── Furniture/          # Prefabs de mesas, sillas, delivery counter
│   ├── Kitchen/            # Prefabs de estaciones de cocina (horno, parrilla, etc.)
│   └── UI/                 # Modales, HUDs, flotantes
├── Resources/              # ScriptableObjects cargables en tiempo de ejecución
│   ├── Crops/
│   ├── Furniture/
│   ├── Ingredients/
│   ├── Quests/
│   ├── Recipes/
│   └── Stations/
├── Scenes/
│   ├── 00_Boot.unity       # Inicializa managers persistentes y salta a MainMenu
│   ├── 01_MainMenu.unity   # Título, botón jugar, opciones
│   └── 02_Restaurant.unity # Escena principal del juego (Gameplay loop)
├── ScriptableObjects/      # Definiciones de datos (Data-Driven Architecture)
└── Scripts/                # Código fuente C#
    ├── Building/           # Sistema de cuadrícula (Grid) y modo construcción
    ├── Cooking/            # Lógica de estaciones de cocina y platos
    ├── Core/               # GameEvents, GameManager, Bootstrap, Boot
    │   └── Editor/         # Herramientas y generadores de Unity Editor
    ├── Customers/          # Máquina de estados de clientes
    ├── Economy/            # Monedas, gemas y mercado de compra/venta
    ├── Farming/            # Parcelas, siembra, crecimiento, cosecha
    ├── Input/              # Touch móvil, gestos de cámara (pinch/pan)
    ├── Inventory/          # Gestión de inventario e ítems
    ├── Managers/           # Audio, Misiones, Recetas, Tutorial, Trabajadores
    ├── Progression/        # Niveles del restaurante, experiencia y desbloqueos
    ├── Restaurant/         # Mesas, sillas y mostradores
    ├── Save/               # Sistema de persistencia en JSON
    ├── ScriptableObjects/  # Clases de definición SO (RecipeSO, CropSO, etc.)
    ├── UI/                 # Controladores de interfaz y Safe Area
    ├── Utilities/          # Pathfinding en grilla (A*)
    └── Workers/            # Controladores de IA de empleados
```

---

## 4. Arquitectura y Patrones de Software

### 4.1. Desacoplamiento por Eventos (`GameEvents.cs`)
En lugar de acoplar referencias directas entre scripts, los sistemas emiten y escuchan eventos estáticos de C#:
- `OnGoldChanged(int newGold)`, `OnGemsChanged(int newGems)`
- `OnDishPrepared(DishInstance dish)`, `OnDishDelivered(DishInstance dish)`
- `OnCropHarvested(CropSO crop, int amount)`
- `OnCustomerServed(CustomerController customer)`
- `OnLevelUp(int newLevel)`
- `OnQuestCompleted(QuestSO quest)`

### 4.2. Inicialización y Bootstrap (`RestaurantBootstrap.cs`)
Si una escena de gameplay se ejecuta sola en el editor sin pasar por `00_Boot`:
- `RestaurantBootstrap.cs` detecta los managers faltantes (`SaveManager`, `GridManager`, `BuildManager`, `EconomyManager`, `FarmingManager`, `CustomerManager`, `WorkerManager`, `RecipeManager`, `InventoryManager`, etc.) y los instancia dinámicamente con configuración MVP funcional por defecto.

### 4.3. Persistencia de Datos (`SaveManager.cs` y `SaveData.cs`)
- Almacenamiento local mediante serialización JSON en:
  `Application.persistentDataPath/villadelchef_save.json`
- Guarda: oro, gemas, nivel, XP, inventario de ingredientes y platos, estado de parcelas (tipo de cultivo, tiempo restante), objetos colocados en la grilla y misiones completadas.
- Soporta guardado automático periódico y guardado en `OnApplicationPause`/`OnApplicationQuit`.

### 4.4. Entrada y Soporte Móvil (`TouchInputManager.cs` y `CameraController2D.cs`)
- Diseñado para pantallas táctiles móviles con soporte retroactivo para ratón en PC.
- Arrastre con un dedo/clic para paneo de cámara.
- Gesto de pellizco (Pinch-to-zoom) con dos dedos o rueda del ratón para zoom orthographic con límites suaves.
- `SafeAreaFitter.cs` ajusta los Canvas a notches e islas dinámicas en dispositivos iOS y Android.

### 4.5. Elenco Social Dinámico (Friends)
- Todos los personajes de `Assets/_Projet/Art/Characters/Friends/` forman el elenco social dinámico del juego.
- En cada partida:
  - 1 Friend es elegido como **Protagonista (Player)** (Uniforme de chef negro o blanco).
  - 1 Friend es contratado como **Ayudante (Helper/Worker)** (Uniforme de chef negro o blanco).
  - **Todos los Friends restantes** forman el pool principal de **Clientes** que visitan el restaurante como comensales con ropa normal casual (`rnormal` + `movimientos_rnormal`).
- **Regla Canónica del Ayudante y Prohibición de Dummies en Restaurante (DIRECTIVA EXPRESA)**:
  - El ayudante del restaurante **DEBE ser siempre uno de los personajes creados por el usuario** (`Assets/_Projet/Art/Characters/Friends/` / `Resources/Characters/`), nunca un dummy o NPC procedimental inventado por el sistema.
  - Si el jugador no ha contratado un ayudante aún, **NO se debe instanciar ningún NPC dentro de la cocina**.
  - **Preservación del 'Mono' / Tomas**: El sprite y asset del mono (`worker_helper.png`, `npc_tomas.png`, `worker_tomas.asset`) **NO se debe borrar**; queda reservado en el repositorio para un uso futuro (ej. evento, NPC de la villa o tienda externa).
- **Regla de Exclusión Dinámica**: El Player y el Helper activo están excluidos del pool de clientes. Si el helper cambia, el helper anterior vuelve a ser cliente elegible y el nuevo pasa a ser helper.
- **Separación de Responsabilidades**: `CharacterSO` define la apariencia e identidad visual. `CustomerSO` define el comportamiento de juego (arquetipo, paciencia, propina, reputación, XP).

### 4.6. Capacidad de Mesas y Comensales (Mecánica de Dimensiones y Sillas)
El tamaño físico de una mesa en la cuadrícula (`GridManager`) dicta estrictamente la **capacidad máxima de comensales** (`Capacity` / `maxDinersCapacity`) y la cantidad de sillas adyacentes vinculables:
- **Mesa Bistró Pequeña (1x1)**: Capacidad para **1 a 2 comensales**. Diseñada para clientes individuales o parejas en citas rápidas. Admite hasta 2 sillas en lados opuestos o adyacentes.
- **Mesa Estándar de Comedor / Redonda / Terraza (2x2)**: Capacidad para **hasta 4 comensales**. Superficie de 64x64 px (2x2 casillas de grilla). Permite colocar y enlazar automáticamente hasta 4 sillas alrededor de su perímetro (Norte, Sur, Este, Oeste).
- **Mesa Larga / Banquete Familiar (3x2 o 4x2)**: Capacidad para **6 a 8 comensales**. Diseñada para grupos comensales numerosos (`CustomerPartyController`) que asisten juntos al restaurante.
- **Mobiliario Inicial Humilde (Inicio Progresivo - DIRECTIVA EXPRESA)**:
  - El jugador empieza el juego con lo básico y modesto: las 4 mesas iniciales del comedor en `02_Restaurant` son **estrictamente mesas rústicas humildes de madera (`table_wood`)** emparejadas con sillas básicas de madera (`chair_wood`).
  - Las mesas elegantes y avanzadas (mesa redonda de caoba noble `table_round_wood`, mesa bistró pequeña `table_bistro_small`, mesa con mantel blanco `table_dining_white`) están reservadas para desbloquearse y comprarse en la tienda de muebles (`BuildManager` / Catálogo) conforme el restaurante progresa de nivel.
- **Lógica de Vinculación Automática (`AutoDetectAdjacentChairs` / `AutoDetectAdjacentTable`)**: Al colocar o mover una mesa o silla en el modo construcción (`BuildManager`) o al inicializar la escena (`Table.Start`), el sistema escanea el perímetro exterior contiguo en la grilla y asocia las sillas automáticamente a la mesa más cercana hasta agotar su capacidad física. Si la mesa se retira o destruye, las sillas se desvinculan limpiamente.

---

### 4.6.1. Gestión Estricta de Canvas, Overlays y Raycast Targets en UI
- **Prohibición de Bloqueadores Fantasma en Canvas Superiores**:
  - Todo Canvas o panel raíz con `sortingOrder` superior al HUD (ej. `OrderBoardCanvas` en `sortingOrder = 200`, `CookingReferenceOverlay` en `sortingOrder = 10000`) que posea un fondo semitransparente o `Image` con `raycastTarget = true` **DEBE estar desactivado (`SetActive(false)`) por defecto** mientras el panel no esté en uso.
  - Dejar fondos o contenedores activos con `raycastTarget = true` intercepta la totalidad de los eventos del ratón/touch, rompiendo los botones del HUD (`sortingOrder = 100`: Construir, Inventario, Misiones, Tienda, Teléfono, Pausa) y la interacción táctil en el mundo.
- **Prioridad Visual y Táctil de Botones de Cierre ('✕')**:
  - Todo botón de cierre en modales o ventanas de trabajo (cocina, refrigerador, comandas, etc.) debe llamar explícitamente a `transform.SetAsLastSibling()` tras poblar paneles y en cada refresco dinámico de contenido, garantizando que quede siempre en la cúspide de la jerarquía de raycasts y nunca sea cubierto por guías, recetas o viewport catchers.
  - Además del botón '✕', se debe proveer cierre alternativo por toque exterior en el dimmer (`shadeBtn`) y tecla ESC para accesibilidad y usabilidad móvil.
- **Directiva de Ingesta para Add-Ons Visuales de Interfaz**:
  - Todo Add-on visual de UI debe integrarse de forma estrictamente aditiva y no destructiva mediante un máximo de 3 hooks mínimos en la UI anfitriona.
  - Los backdrops temáticos y banners informativos DEBEN instanciarse con `raycastTarget = false` y `CanvasGroup.blocksRaycasts = false`.
  - El botón de cierre '✕' debe conservar su orden al frente (`SetAsLastSibling()`).
  - Queda prohibido alterar fórmulas de gameplay, tiempos de cocción, paciencia o estructuras de guardado (`villadelchef_save.json`) desde un Add-On de presentación.

---

### 4.7. Mobiliario y Estaciones de Cocina Multidireccionales
- **Desacoplamiento Estricto de Rotación 2D**:
  - **NUNCA** rotar GameObjects de mobiliario o estaciones en el eje Z (`Quaternion.Euler(0, 0, Z)`) para orientarlos en el restaurante. En perspectiva top-down / isométrica 3/4, una rotación de 180° pone los muebles de cabeza (patas arriba) y hace flotar las sombras de suelo.
  - La rotación lógica en grilla (`GridObject.rotation = 0, 90, 180, 270`) debe comunicarse mediante `GridObject.ApplyRotationVisuals(rotation)`, manteniendo siempre `transform.rotation = Quaternion.identity` e intercambiando el sprite activo en el `SpriteRenderer` (`spriteFront`, `spriteBack`, `spriteSideRight`) con `sr.flipX = true` para orientaciones hacia el oeste (270°).
- **Convención Canónica de Nombres y Estándar de Sprites**:
  - Todo mueble o estación debe contar con 3 variantes de sprite:
    - `[nombre].png` (Frente / 0° / Sur)
    - `[nombre]_back.png` (Espalda / 180° / Norte)
  - PPU Estricto: Sillas, Mesas, Estaciones de Cocina, Muebles y Mostradores: `PPU = 32` (escala uniforme 1.0 idéntica para mobiliario de comedor y cocina). NPCs: `PPU = 100`.
- **Auto-Facing Inteligente de Sillas (`Chair.UpdateChairFacing`)**:
  - Las sillas adyacentes a una mesa detectan automáticamente la posición del centro de la mesa y adoptan la orientación cardinal correspondiente (la silla al sur se orienta de espaldas a la cámara mirando hacia la mesa; las sillas laterales se orientan de perfil; la silla al norte mira de frente hacia el sur).
- **Extensión de Nuevos Muebles**: Al crear cualquier nuevo ScriptableObject derivado de `FurnitureSO` o `StationSO`, es obligatorio enlazar sus sprites frontales, traseros y laterales en el Inspector o vía código antes de instanciarlos en escena.

---

### 4.8. Ambientación Territorial y Urbanismo Patrimonial de Vicuña (Valle de Elqui, IV Región)
- **Marco Territorial y Casona Gastronómica del Jugador**:
  - El restaurante del jugador está situado en el casco histórico de **Vicuña** (Valle del Elqui, IV Región de Coquimbo), frente al paseo peatonal de la **Plaza de Armas (Plaza Gabriela Mistral)**, delimitada por las calles San Martín y Gabriela Mistral.
  - Se prohíbe el uso de asfalto moderno genérico o mobiliario urbano estadounidense. El entorno debe respetar la identidad colonial y rural elquina:
    - **Calzada de Adoquines de Río (`road_cobblestone_elqui.png`, PPU 16)**: Piedra volcánica y andesita con juntas de tierra y textura mineral.
    - **Paseo Peatonal y Vereda Colonial (`floor_vereda_vicuna.png`, PPU 16)**: Baldosas cerámicas de terracota/arenisca con biseles y solera de piedra.
    - **Torre Bauer Monumental (`decor_torre_bauer.png`, 64x128 px, PPU 16)**: Hito iconográfico de madera de pino oregón rojo bermellón, molduras blancas y reloj alemán de cuatro esferas, emplazado en la perspectiva norte de la calle contigua.
    - **Blindaje Patrimonial Inmutable — Memorial de Gabriela Mistral v5 y Torre Bauer v4 (DIRECTIVA EXPRESA DEL PROPIETARIO)**:
      - Los diseños canónicos definitivos son exclusivamente el **rostro pétreo reclinado de Gabriela Mistral v5** (`cand_memorial_rostro_mistral_v5.png`, SHA-256 `D15DF0B9363E207928FE8911E223292D56A7D311EE14FD72E907CF92A9A84FA8`) y la **Torre Bauer roja almenada v4** (`cand_torre_bauer_almenada_v4.png`, SHA-256 `18DC504A34E82092B4A173E84F5B77AA68D50A7F5D8324A75DE995C231578C59`).
      - **ESTOS DOS DISEÑOS NO SON REEMPLAZABLES.** Queda terminantemente prohibido borrarlos, rediseñarlos, regenerarlos, simplificarlos, recolorearlos, sobrescribirlos, sustituirlos por placeholders, bustos genéricos, torres alternativas o nuevas interpretaciones, mover sus fuentes fuera de las rutas registradas o modificar sus `.meta`/GUID sin autorización humana previa y expresa del propietario.
      - Las copias activas protegidas son `Art/Environment/Decorations/decor_monumento_mistral.png`, `Resources/Decorations/decor_monumento_mistral.png`, `Art/Environment/Decorations/decor_torre_bauer.png`, `Resources/Decorations/decor_torre_bauer.png` y ambas copias `decor_torre_bauer_night_lit.png`. La variante nocturna debe conservar exactamente la arquitectura, silueta y detalle de la Torre Bauer v4; solo se permitiría una intervención lumínica quirúrgica expresamente autorizada.
      - Los respaldos `VicunaGeo2026/Candidatos/cand_memorial_rostro_mistral_v5.png`, `cand_torre_bauer_almenada_v4.png`, sus fuentes supersampled y láminas QA también son patrimonio protegido y no deben eliminarse ni reutilizarse como archivos temporales.
      - Ningún importador, generador procedural, herramienta de setup, sincronización a `Resources` o proceso automático puede escribir sobre estas rutas. Ante cualquier colisión, el proceso debe detenerse, conservar ambos archivos y solicitar revisión humana.
      - Registro autoritativo y procedimiento de recuperación: `Assets/_Projet/Documentation/PATRIMONIO_VISUAL_INMUTABLE_GABRIELA_TORRE_BAUER.md`.
    - **Faroles Coloniales Elquinos (`street_lamp_vicuna.png`, 32x64 px, PPU 16)**: Faroles de hierro forjado negro con linterna hexagonal y luz cálida dorada a lo largo del paseo peatonal.
    - **Pircas y Vegetación del Elqui (`decor_pirca_elqui.png`, `decor_planter_bougainvillea.png`)**: Muros de piedra seca tradicional elquina y jardineras de greda con buganvilias fucsias exuberantes.
- **Walkability y Colisiones**: Todos los elementos decorativos urbanos deben preservar el corredor libre hacia el portal de doble puerta (`Entrance_DoubleDoors`) para garantizar el flujo sin obstáculos de comensales y empleados.

## 5. Herramientas del Editor (Menú Superior en Unity)

Dentro de la barra de menú de Unity, bajo **`Tools > Villa del Chef/`**:

1. **`Setup ALL Scenes (Boot, Menu, Restaurant)`**:
   - Genera automáticamente los assets pixel art procedimentales.
   - Configura los ScriptableObjects en `Assets/_Projet/Resources`.
   - Construye y configura las escenas con toda la jerarquía de cámaras, canvas y managers.
2. **`Import & Organize Assets from _Drop`**:
   - Descomprime archivos `.zip` en `Assets/_Drop/` y clasifica imágenes en las carpetas de arte adecuadas según palabras clave.
3. **`Populate ScriptableObjects Database`**:
   - Crea o actualiza todos los ScriptableObjects (recetas, ingredientes, cultivos, muebles, etc.) con balance de precios y tiempos.

---

## 6. Estado Actual de Implementación

| Sistema | Estado | Detalles |
| :--- | :--- | :--- |
| **Núcleo & Escenas** | ✅ Completo | 3 escenas operativas (`00_Boot`, `01_MainMenu`, `02_Restaurant`). |
| **Economía & Monedas** | ✅ Completo | Monedas de oro, gemas, mercado de compras y venta (`EconomyManager`, `MarketUI`). |
| **Cocina (Cooking)** | ✅ Completo | Estaciones de cocina configurables, temporizadores, verificación de ingredientes, output de platos (`CookingStation`, `DishInstance`, `CookStationUI`). |
| **Granja (Farming)** | ✅ Completo | Siembra, etapas visuales de maduración, recolección al inventario (`CropPlot`, `FarmingManager`). |
| **Clientes (Customers)** | ✅ Completo | Spawn periódico, búsqueda de mesa/silla libre, pedido, consumo, propina y retirada (`CustomerController`, `CustomerManager`). |
| **Trabajadores (Workers)** | ✅ Completo | Empleados contratables que transportan platos y asisten en tareas (`WorkerController`, `WorkerManager`). |
| **Construcción & Grid** | ✅ Completo | Cuadrícula 2D, colocación de muebles, validación de ocupación (`GridManager`, `BuildManager`, `BuildUI`). |
| **Progresión & Misiones**| ✅ Completo | Niveles 1-50, curva de XP, misiones principales y secundarias (`ProgressionManager`, `QuestManager`, `QuestUI`). |
| **Tutorial Onboarding** | ✅ Completo | Pasos guiados interactivos para nuevos jugadores (`TutorialManager`, `TutorialUI`). |
| **Guardado (Save/Load)** | ✅ Completo | Guardado y carga robusta en JSON con fallback de datos (`SaveManager`, `SaveData`). |

---

## 7. Próximos Pasos Recomendados para Futuros Agentes

1. **Expansión de Arte y Animaciones**:
   - Reemplazar sprites generados procedimentalmente con hojas de sprites animadas en `Assets/_Projet/Art/Animations/`.
2. **Audio & Música**:
   - Añadir más pistas de audio ambientales y efectos de sonido en `Assets/_Projet/Audio/`.
3. **Mini-juegos de Cocina**:
   - Implementar QTEs (Quick Time Events) táctiles opcionales al cocinar para obtener platos con calidad "Estrella Dorada".
4. **Optimización Móvil**:
   - Probar build en Android (APK) y verificar rendimiento a 60 FPS con Sprite Atlases (`.spriteatlasv2`).
