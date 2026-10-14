# AI_SESSION_LOG.md — Villa del Chef

Bitácora de sesiones de trabajo de IA y agentes. Cada sesión registra su entrada al cierre del trabajo.

============================================================
AI SESSION 023

Fecha:
2026-09-25

Objetivo solicitado:
Corrección integral del sistema de sprites, calibración y animaciones para eliminar desmembramientos anatómicos y errores de recorte. Diagnóstico y reparación de Alex (13 filas, 52 frames) y Andrés Arica (10 filas, 40 frames), auditoría de los 18 Friends, playback semántico para Cook/Pickup/CarryServe, desacoplamiento de la regla rígida de 16 filas en CharacterPipelineEditor y CharacterFrameAuditWindow, y ampliación de tests a 46 pruebas automatizadas.

Contexto leído:
- AGENTS.md
- Assets/_Projet/Documentation/SPRITESHEET_INGESTION_GUIDE.md
- Assets/_Projet/Documentation/KNOWN_ISSUES.md
- Assets/_Projet/Documentation/ROADMAP.md
- Código C# de pipeline, SOs, animators y tests

Trabajo ejecutado:
1. Confirmación de los 7 hallazgos previos (A hasta G) en los archivos locales.
2. Ensamblado de `movimientos_rnormal_normalized.png` para Alex (464×1820 px, 4 columnas × 13 filas, 116×140 px por frame, apoyo de pies $Y=9$ px) con su `.meta` de 52 sprites.
3. Actualización de `alex_sprite_profile.asset` con métricas reales y enum `0` (`Valid`).
4. Configuración de `alex.asset` con 52 sprites y 16 asignaciones explícitas de `customActionSequences` mapeando columnas cardinales a animaciones.
5. Revinculación de los 16 `.anim` de Alex Normal a la hoja normalizada.
6. Reparación de Andrés Arica: ensamblado de hoja derivada (608×1920 px, 4 columnas × 10 filas, 152×192 px por frame, pies en $Y=8$ px), `.meta` de 40 sprites, actualización de `andres_arica_sprite_profile.asset` y `andres_arica.asset`.
7. Actualización de 16 perfiles con enum `validationStatus: 0` (`Valid`).
8. Refactorización de `CharacterAnimationUtility.cs`, `AmbientSpriteAnimator.cs`, `CharacterSO.cs`, `CharacterPipelineEditor.cs` y `CharacterFrameAuditWindow.cs`.
9. Ampliación de `AmbientCharacterSystemTest.cs` a 46 pruebas.
10. Generación de tiras de validación QA en `Temp/QA_V2/alex/` y `Temp/QA_V2/andres_arica/`.
11. Compilación verificada: `Assembly-CSharp.dll` y `Assembly-CSharp-Editor.dll` con 0 errores y 0 advertencias.

============================================================
AI SESSION 024

Fecha:
2026-09-25

Objetivo solicitado:
Continuación de la corrección del sistema de personajes de Villa del Chef tras los hallazgos de la auditoría externa en commit 2e3a9448571c51b095a1bbbe964ebe63ac121c48:
1. Corrección del mapeo de Andrés Arica (desacoplar cocina/recogida asignadas a Walk, validar Cook/Think/Pickup/CarryServe/Celebrate y reposos de 1 frame).
2. Aislamiento de vestuarios en CharacterPipelineEditor (evitar mezcla de normal con ChefBlack y ChefWhite).
3. Eliminación de fallbacks silenciosos en CharacterSO (modo layout personalizado estricto sin volver al contrato canónico).
4. Corrección de acciones de Alex (eliminar platos servidos asignados a Cook, mapear CarryServe [40-43], Pickup [24-27], Think [28-31], Celebrate [48-51], corregir Walk Left).
5. Protección del pipeline de slice (eliminar división ciega height / 16f, exigir perfil verificado o NeedsReview).
6. Sustitución de pruebas superficiales 44-46 en AmbientCharacterSystemTest por 4 tests profundos (Playback UI, One-Shot single callback, Contrato custom layout, Regresiones de datos Alex/Andrés/Chef).
7. Mantenimiento estricto del Main Menu (sólo Walk e Idle) y generación de evidencias QA versionables en Assets/_Projet/Documentation/QA/.

Contexto leído:
- AGENTS.md
- Commit auditado 2e3a9448571c51b095a1bbbe964ebe63ac121c48
- Assets/_Projet/Documentation/SPRITESHEET_INGESTION_GUIDE.md
- Assets/_Projet/Documentation/KNOWN_ISSUES.md
- Archivos YAML, C# y assets de animación

Trabajo ejecutado:
1. CharacterSO.cs: incorporado campo booleano serializado `usesCustomLayout` y propiedad `HasCustomLayout`. Cuando está activo, las consultas de acciones y locomoción resuelven exclusivamente mediante secuencias declaradas válidas, sin fallback a cortes canónicos por fila. Índices inválidos o deshabilitados devuelven null controlado. `HasValidWalkAndIdle` valida la presencia e integridad de las 4 direcciones.
2. AmbientSpriteAnimator.cs: añadida propiedad `LastPlaySucceeded`. Ante secuencia inválida o ausente, detiene la animación (`isPlaying = false`), limpia el callback sin ejecutarlo, emite advertencia controlada y preserva la pose actual o recurre a reposo válido. En `UpdateAnimation`, `onCompleteCallback` se nulifica antes de su invocación garantizando una sola ejecución.
3. CharacterPipelineEditor.cs: en `ConfigureMovementSpritesheet`, se eliminó la división ciega `height / 16f` y se exige un perfil verificado de extracción; si falta calibración, se reporta `NeedsReview` sin alterar el asset. En `BuildCharacterDatabaseAndAnimators`, se procesan primero los sprites y metadatos del CharacterSO, y se implementó `GetOutfitActionFrames` asegurando que Normal utilice sprites normales, y ChefBlack y ChefWhite utilicen exclusivamente sus respectivas hojas de uniforme sin mezcla ni fallbacks cruzados.
4. andres_arica.asset: corregida la serialización YAML (`usesCustomLayout: 1`, `isValid: 1`). Walk reasignado rigurosamente: Down [0-3], Up [4-7], Left [8-11], Right [12-15]. Idles definidos con 1 frame de reposo estático: Down [0], Up [5], Left [8], Right [12]. Acciones verificadas e incorporadas: Cook Down [16-19] y Cook Up [20-23] (Left/Right ausentes); Think [24-27], Pickup de caja [28-31], CarryServe [32-35], Celebrate [36-39].
5. alex.asset: corregida la serialización YAML (`usesCustomLayout: 1`). Eliminadas las secuencias erróneas de Cook (que contenían platos servidos 40-43 repetidos 4 veces). Asignadas poses estáticas y orientaciones cardinales por columna: Walk Down [0,4,8,12], Up [2,6,10,14], Left [9,13,17,21], Right [3,7,11,15]. Idle de 1 frame: Down [0], Up [2], Left [9], Right [3]. Pickup [24-27], Think [28-31], CarryServe [40-43], Celebrate [48-51].
6. Regeneración de Clips .anim: reconstruidos los 16 clips de Alex Normal y los 16 clips de Andrés Normal con curvas directas a los sprites validados, sin residuos ni contaminación cruzada.
7. CharacterNormalizationTool.cs: creada herramienta reproducible de menú (`Tools > Villa del Chef > Characters > 3. Rebuild Verified Character Clips & Assets`).
8. AmbientCharacterSystemTest.cs: ampliado a 47 pruebas con 4 tests profundos (44: Playback y avance de frames en UI.Image; 45: Finalización y callback único de acciones puntuales Pickup/Celebrate; 46: Contrato estricto de secuencias personalizadas sin degradación canónica; 47: Detección de regresiones de datos en Alex, Andrés y aislamiento de ChefBlack/ChefWhite).
9. Evidencias visuales generadas en `Assets/_Projet/Documentation/QA/`: láminas de contacto (`alex_actions_contact_sheet.png`, `andres_actions_contact_sheet.png`), poses de reposo (`alex_idle_poses.png`, `andres_idle_poses.png`) y animaciones GIF (`alex_walk_cycle.gif`, `andres_walk_cycle.gif`, `andres_cook_cycle.gif`).
10. Compilación C# verificada: 0 errores, 0 advertencias en `Assembly-CSharp.csproj` y `Assembly-CSharp-Editor.csproj`.

Restricciones verificadas:
- PNGs y .meta originales en Assets/_Projet/Art/Characters/Friends/ 100% intactos.
- Cero commits, cero push, cero merges.
- Fase 7.UI.F permanece en estado PENDIENTE de revisión visual del usuario.


---

## Sesion 2026-09-25 - Cierre de Fases 7.UI.C.1F (Locomotion Integrity) + 7.UI.C.2 (Pedestrian Choreography) + 7.UI.F Hardening

Objetivo solicitado:
Resolver los diagnosticos del propietario tras pruebas con video real en 01_MainMenu:
1. Erradicar la marcha "a impulsos" (paradas indeseadas en cada waypoint) y el deslizamiento estatico.
2. Lograr ciclos de marcha continuos de 4 fases (Abre -> Cierra -> Abre contrario -> Cierra) con preservacion de zancada en giros.
3. Prohibir que los peatones atraviesen la fuente central o kioscos; rodear obstaculos de forma determinista.
4. Escalamiento de profundidad progresivo y continuo con perspectiva (mas pequeno al fondo, mas grande al frente).
5. Mantener politica estricta de Main Menu: solo Walk e Idle.
6. Auditar ciclos Walk de los 18 Friends elegibles y actualizar contrato estricto de 64 frames (Seccion 52).
7. Actualizar suite de tests a 55 pruebas (Tests 48 a 55 anadidos), compilar con 0 errores, documentar en Markdown y Word, committear y pushear a main.

Trabajo ejecutado:
1. AmbientWaypoint.cs: Incorporada tipologia semantica explicita AmbientWaypointType { Transit, Stop } y propiedad booleana shouldPause. Los waypoints de transito nunca pausan ni inducen estado Idle.
2. AmbientCharacterActor.cs: FollowPathRoutine actualizado para pausar y pasar a Idle unicamente cuando targetWp.shouldPause es verdadero. Se asigna velocidad continua y constante por actor (0.95x-1.05x). Filtro IsAmbientEligible activo.
3. AmbientSpriteAnimator.cs: Continuidad de zancada entre transiciones de Walk para conservar el avance del paso (currentFrameIndex % 4) sin reinicios a frame 0 al doblar esquinas.
4. AmbientObstacleZone.cs: Nueva clase con deteccion geometrica matematica de interseccion segmento-rectangulo y contencion de puntos. Definidas 3 zonas: Fountain_Water_And_Statue, Left_Kiosk_Cocina_Chilena, Right_Kiosk_Market.
5. AmbientPath.cs: Capacidad de validacion determinista contra obstaculos (ValidateRouteAgainstObstacles) y control de aforo por ruta (maxConcurrentActors).
6. AmbientCharacterSpawner.cs: Trazadas 4 rutas peatonales curadas (Front_Promenade_LtoR, Front_Promenade_RtoL, Cocina_Chilena_To_Plaza, Market_To_Plaza) con 0 intersecciones de obstaculos. Incorporado Y-sorting en LateUpdate para renderizado correcto en profundidad. Visualizacion de gizmos en escena.
7. CharacterSO.cs: Contrato oficial estricto de 64 frames en HasCanonicalMovementSprites (normalMovementSprites.Length == 64 y sin nulos). Incorporada propiedad IsAmbientEligible. Soporte para extraccion de secuencias desde CharacterSpriteExtractionProfile.
8. AmbientRouteAuditTool.cs: Herramienta del Editor en Tools > Villa del Chef > Main Menu > Audit Ambient Routes para certificar la no-colision de rutas y limites espaciales.
9. AmbientCharacterSystemTest.cs: Ampliada la suite a 55 pruebas automatizadas (Tests 48 a 55 anadidos, cubriendo locomocion de transito, continuidad de frame, ciclos de los 18 friends, contrato estricto de 64 frames, playback semantico con loops/FPS/callbacks, rutas libres de obstaculos, monotonia de profundidad y estabilidad de ActorRoot).
10. Compilacion C# verificada: 0 errores, 0 advertencias en Assembly-CSharp y Assembly-CSharp-Editor.
11. Documentacion tecnica actualizada en ROADMAP.md, PROJECT_ALIGNMENT.md, TECHNICAL_DECISIONS.md, KNOWN_ISSUES.md, UI_DESIGN_SYSTEM.md y archivos Word (.docx).

---

## Sesion 2026-10-14 - Pipeline de Fases Culinarias (Mise en Place), Assets de Recetas y Platos Servidos, Sistema Monetario Criollo y Modo Frenesi

Objetivo solicitado:
1. Implementar fases de ingredientes culinarios (Mise en Place) con interactividad visual para recetas chilenas y clasicas (Palta entera/cortada/molida, Choclo entero/desgranado/pastelera, Tomate entero/picado, Cebolla entera/picada, Carne cruda/pino salteado, Harina + huevo/masa amasada).
2. Generar y enlazar los assets de todas las 20 recetas del juego en sus 3 fases: Fase 1 (Preparacion / En proceso), Fase 2 (Plato terminado / Icono) y Fase 3 (Plato servido en mesa para comensales).
3. Disenar e implementar el Modo Frenesi (Frenzy Mode) con alerta en pantalla ('SE ACERCA UNA HORDA DE COMENSALES, PREPARATE' -> 'LLEGO EL FRENESI A MAXIMA POTENCIA'), coccion y atencion acelerada, y doble ganancia (x2).
4. Adaptar la economia y mercado interno a la moneda chilena (Pesos CLP para montos < .000 y Lukas para billetes >= .000).
5. Documentar todos los avances en la Bitacora Oficial (AI_SESSION_LOG.md) y en los documentos maestros Word (Villa_del_Chef_GDD.docx y Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1.docx).

Trabajo ejecutado:
1. Fases de Ingredientes (Mise en Place):
   - Creado el enum PreparationStage (EnteroCrudo, PeladoCortado, MolidoProcesado, CozinadoFinal) y los campos nextStage y previousStage en IngredientSO.cs.
   - Generados 17 sprites 16x16 pixel-perfect con PPU=16 y Point Filter en Assets/_Projet/Art/Food/InUse/Ingredients/Stages/.
   - Creados los ScriptableObjects .asset para los insumos procesados intermedios en Resources/Ingredients/ (ing_palta_molida, ing_choclo_pastelera, ing_tomate_picado, ing_cebolla_picada, ing_pino_carne, ing_masa_amasada).
2. Recetas de Crafting Intermedio (Mise en Place):
   - En CraftingRecipeSO y AssetDatabasePopulator.cs, implementadas 6 recetas de preparacion:
     - craft_palta_molida: 1x Palta Hass -> 1x Palta Molida en Pocillo (Procesador, 5s).
     - craft_choclo_pastelera: 2x Choclo -> 2x Pastelera con Albahaca en Paila (Procesador, 8s).
     - craft_tomate_picado: 1x Tomate -> 1x Tomate Picado en Cubos (Procesador, 4s).
     - craft_cebolla_picada: 1x Cebolla -> 1x Cebolla Picada en Brunoise (Procesador, 4s).
     - craft_pino: 1x Carne + 1x Cebolla Picada -> 2x Pino Tradicional Salteado (Procesador/Cocina, 10s).
     - craft_masa: 1x Harina + 1x Huevo -> 2x Masa de Empanada Amasada (Mesa de Amasado, 8s).
3. Assets de las 20 Recetas del Juego en sus 3 Fases:
   - Incorporado el campo public Sprite cookingPhaseSprite en RecipeSO.cs.
   - Creados 20 sprites de Fase de Preparacion (32x32) en Assets/_Projet/Art/Food/InUse/CookingPhases/ (prep_burger, prep_fries, prep_pizza, prep_steak, prep_tacos, prep_strawberry_cake, prep_apple_pie, prep_lemon_pie, prep_sushi, prep_hotdog, prep_ramen, prep_waffle, prep_cazuela, prep_pastel_choclo, prep_empanada_pino, prep_charquican, prep_porotos_granados, prep_completo_italiano, prep_asado_parrillero, prep_mote_huesillos).
   - Creados 11 sprites de Plato Servido en Mesa para comensales en Assets/_Projet/Art/Food/InUse/PreparedDishes/ (87_ramen_dish, rec_cazuela_dish, rec_pastel_choclo_dish, rec_empanada_pino_dish, rec_charquican_dish, rec_porotos_granados_dish, rec_completo_italiano_dish, rec_asado_parrillero_dish, rec_mote_huesillos_dish, rec_humita_dish, rec_leche_asada_dish).
   - Enlazados todos los .asset de recetas en Resources/Recipes/ con sus sprites de Fase 1 (Preparacion), Fase 2 (Icono) y Fase 3 (Servido en Mesa).
4. Interfaz de Cocina Visual (CookStationUI):
   - Cada tarjeta de receta muestra la tira de progresion visual: [PrepIcon 38x38] -> [DishIcon 46x46], subtitulo de fases y desglose de etiquetas semanticas ([Picado], [Molido], [Mise en Place]).
5. Estaciones Fisicas en Escena (RestaurantBootstrap):
   - Spawneadas en el patio exterior / taller culinario contiguo al huerto: Molino de Grano (x=12, y=17), Procesador Culinario (x=14, y=17) y Mesa de Amasado (x=16, y=17).
6. Sistema Monetario Criollo (Pesos y Lukas):
   - Formateador ChileanCurrencyFormatter.cs que convierte valores < .000 a Pesos y >= .000 a Lukas (ej. ' pesos', '1.5 Lukas (.500)').
   - Integrado en MarketUI, EconomyManager y textos flotantes de propina.
7. Modo Frenesi (Frenzy Mode):
   - Bucle de frenesi periodico en CustomerManager.cs y CookingStation.cs con banner central en letras gigantes animadas: 'SE ACERCA UNA HORDA DE COMENSALES, PREPARATE' -> 'LLEGO EL FRENESI A MAXIMA POTENCIA', coccion instantanea acelerada, llegada de comensales en oleada y multiplicador de dinero x2.
8. Documentacion Oficial:
   - Capitulos 53, 54, 55 y 56 insertados en Villa_del_Chef_GDD.docx y Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1.docx.
   - Compilacion C# verificada: 0 errores y 0 advertencias (dotnet build).

---

## Sesion 2026-10-14 (Continuacion) - Escalado de Calidad Pixel Art a 32x32 (4x Densidad de Pixeles) e Ingesta de Packs desde _Drop

Objetivo solicitado:
1. Elevar la calidad y resolucion de pixeles de los assets culinarios (ingredientes, fases de preparacion y platos chilenos terminados) para que tengan mas pixeles, sombreado y detalle visual.
2. Procesar e implementar los assets dejados en la carpeta _Drop (food_pack_16x16.zip y roguelike_indoors.zip).

Trabajo ejecutado:
1. Escalado y Redibujado de Assets a 32x32 (1.024 pixeles, 4x resolucion):
   - Redibujados los 21 sprites de ingredientes y fases en Assets/_Projet/Art/Food/InUse/Ingredients/Stages/ (Palta entera/cortada/molida, Choclo entero/desgranado/pastelera, Tomate entero/picado, Cebolla entera/picada, Carne cruda/pino/asada, Huevo entero/frito, Masa amasada, Papa, Zapallo, Porotos, Mote, Huesillo) pasando de 16x16 a 32x32 con paletas ricas, sombreados volumetricos, reflejos especulares y detalles de tenedor/semillas/chala.
   - Redibujados los 10 iconos de platos chilenos en Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_*.png a 32x32 de alta densidad (Cazuela, Pastel de Choclo, Empanada de Pino, Charquican, Porotos Granados, Completo Italiano, Asado Parrillero, Mote con Huesillos, Humita y Leche Asada).
   - Verificados los 11 platos servidos en mesa (*_dish.png) y los 20 sprites de preparacion (prep_*.png) en 32x32.
2. Ingesta e Integracion de Packs desde Assets/_Drop/:
   - Descomprimido e integrado food_pack_16x16.zip con 188 nuevos sprites de alimentos organizados en Assets/_Projet/Art/Food/Library_FoodPack/food/ con sus respectivos archivos .meta (Point Filter, PPU 16, Sin Compresion).
   - Descomprimido e integrado roguelike_indoors.zip en Assets/_Projet/Art/Furniture/Library_RoguelikeIndoors/ con spritesheets de mobiliario y paredes interiores.
3. Compilacion y Estabilidad:
   - Verificada compilacion con 0 errores y 0 advertencias en Assembly-CSharp.csproj (dotnet build).

---

## Sesión 2026-10-14 (Continuación 2) - Sistema Integral de Conservación de Alimentos, Diferenciación de Carnes (Vacuno, Cerdo, Pollo), Verduras Lavadas y Congeladas, Estaciones de Frío e Higiene, y Ciclo de Compostaje Orgánico

Objetivo solicitado:
1. Diferenciar claramente los tipos de carnes del juego: Vacuno (Beef), Cerdo (Pork) y Pollo (Chicken), con sus respectivas fases crudas, trozadas/picadas, cocinadas/asadas y congeladas.
2. Implementar estados de verduras lavadas (higienizadas para cocina con gotitas de agua y brillo de frescura) y congeladas (con escarcha gélida para preservación indefinida).
3. Diseñar e implementar una lógica profunda de conservación de comida (Food Preservation System) que evite la descomposición de alimentos perecederos mediante frío (Refrigerador y Congelador) y premie la higiene (Fregadero / Lavado).
4. Implementar las estaciones interactivas de Fregadero (`station_fregadero`) y Refrigerador Industrial (`station_refrigerador`), junto con la interfaz interactiva `PreservationUI`.
5. Cerrar el ciclo orgánico con la transformación de comida descompuesta a temperatura ambiente en Fertilizante Orgánico para la huerta exterior.

Trabajo ejecutado:
1. 29 Nuevos Sprites 32x32 de Alta Densidad Pixel Art:
   - Carnes Domiciliadas:
     - Vacuno: `ing_carne_vacuno.png` (corte grueso veteado marmolado), `ing_vacuno_picado.png` (molida en pocillo), `ing_vacuno_asado.png` (marcas de parrilla y jugo), `ing_vacuno_congelado.png` (bloque con escarcha).
     - Cerdo: `ing_carne_cerdo.png` (chuleta rosa tierno con grasa blanca), `ing_cerdo_trozado.png` (dados para guiso), `ing_cerdo_asado.png` (costillar con cuero crujiente dorado), `ing_cerdo_congelado.png` (cerdo congelado).
     - Pollo: `ing_carne_pollo.png` (trutro crudo de campo con hueso limpio), `ing_pollo_desmenuzado.png` (hebras suaves en cuenco), `ing_pollo_dorado.png` (presa dorada crujiente al horno), `ing_pollo_congelado.png` (presa congelada con hielo).
   - Verduras Lavadas e Higienizadas (Brillo, destellos y gotas de agua cristalinas):
     - `ing_tomate_lavado.png`, `ing_choclo_lavado.png`, `ing_palta_lavada.png`, `ing_cebolla_lavada.png`, `ing_lettuce_lavada.png`, `ing_papa_lavada.png`, `ing_zapallo_lavado.png`.
   - Verduras Congeladas (Escarcha y cristales gélidos criogénicos):
     - `ing_tomate_congelado.png`, `ing_choclo_congelado.png`, `ing_palta_congelada.png`, `ing_cebolla_congelada.png`, `ing_lettuce_congelada.png`, `ing_papa_congelada.png`, `ing_zapallo_congelado.png`.
   - Ciclo Orgánico:
     - `ing_comida_descompuesta.png` (plato con descomposición verdosa mohosa).
     - `ing_fertilizante_organico.png` (saco de arpillera con abono y brote verde).
2. Arquitectura de C# y Extensiones de Datos:
   - `IngredientSO.cs`: Incorporados enums `MeatType` (None, Vacuno, Cerdo, Pollo, Pescado), `PreservationState` (Ambiente, Lavado, Refrigerado, Congelado, Descompuesto), y nuevos estados en `PreparationStage` (LavadoHigienico, CongeladoPreservado) e `IngredientCategory` (Carnico, Conserva).
   - Añadidos campos `isPerishable`, `shelfLifeSeconds` (12 min base), `washedVariant`, `frozenVariant`, `thawedVariant` y `hygieneBonus`.
   - `StationSO.cs` y `CraftingRecipeSO.cs`: Añadidos `Fregadero` y `Congelador` a `StationType` y `CraftingStationType`.
   - `SaveData.cs`: Añadidas listas serializables `ColdStorageItemEntry` y `PerishableTrackerEntry` con migración v4 automática.
   - `GameEvents.cs`: Añadidos eventos `OnFoodWashed`, `OnFoodFrozen`, `OnFoodThawed`, `OnFoodSpoiled` y `OnColdStorageUpdated`.
3. Gestor de Preservación (`PreservationManager.cs`):
   - Monitoreo ambiental en tiempo real con temporizadores de caducidad.
   - Si no se lavan ni congelan, los perecederos caducan y se transforman en `ing_comida_descompuesta`.
   - Protección offline: cálculo amortiguado al cargar partida para no castigar al jugador.
   - Operaciones de lavado en fregadero (+50% duración y bono de higiene en recetas).
   - Operaciones de ultracongelación (0% deterioro mientras esté congelado).
   - Descongelación instantánea para cocinar.
   - Almacenamiento en despensa fría / refrigerador.
   - Reciclaje de compost: 3x comidas descompuestas -> 1x Fertilizante Orgánico para huerto.
4. Muebles y Estaciones Interactivas en Escena:
   - `WashStation.cs`: Fregadero interactivo colocado en cocina (`station_sink_double`).
   - `ColdStorageStation.cs`: Refrigerador industrial interactivo colocado en cocina (`station_refrigerator_tall`).
   - `PreservationUI.cs`: Interfaz modal con 3 pestañas dinámicas (Fregadero/Lavado, Congelador/Frío, Compostera/Abono).
   - Auto-instanciados en `RestaurantBootstrap.cs` y registrados en `Assembly-CSharp.csproj`.
5. Población de Catálogos y Comerciantes (`AssetDatabasePopulator.cs`):
   - Bruno vende ahora: Carne de Vacuno, Pulpa de Cerdo, Pollo de Granja, Carne Fresca, Tocino Ahumado, Huevos.
   - Amelia vende ahora: Refrigerador Industrial ($160) y Fregadero Doble ($120).
   - Enlazados los ScriptableObjects .asset de todos los insumos, estaciones y muebles en `Assets/_Projet/Resources/`.
6. Compilación Verificada:
   - `dotnet build .\Assembly-CSharp.csproj`: 0 advertencias, 0 errores.

