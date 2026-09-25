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
