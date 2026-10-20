# PROJECT_ALIGNMENT.md — Villa del Chef
## Matriz de Alineación de Sistemas, Fuentes de Verdad y Estado de Implementación

> **Propósito**: Este documento establece el estado verificado de cada subsistema de Villa del Chef contrastando:
> 1. Decisiones explícitas del propietario (Prioridad 1)
> 2. Documento Maestro de Diseño, Modo de Juego y Metodología Técnica (Prioridad 2)
> 3. Game Design Document (GDD) (Prioridad 3)
> 4. Implementación física en código fuente (Prioridad 4)

---

> ## Corte 2026-10-20 — Addendum de reconciliación (VDC-DOC-001)
>
> **Naturaleza:** addendum aditivo. La matriz y el resumen de calidad siguientes son fotografías históricas de Fase 7.0.4 / 7.UI; no se borraron ni reescribieron. Este bloque fija la lectura vigente y señala las filas que ya no describen el repositorio.
>
> **Baseline:** `main`, HEAD `b4a370d4` (2026-10-20 00:17 -03), worktree con evidencia de build/QA sin commitear al abrir la tarjeta.
>
> ### Evidencia vigente
>
> | Hecho | Resultado | Fuente |
> |---|---|---|
> | Build Windows x64 | `Succeeded`; 0 errores; 7 warnings; 426 archivos; 841.267.346 bytes; `Development Build` | `Logs/QA_Build_20261020/Build_Status_Final.json`; `QA/Build/Windows_20261020/build_summary.json` |
> | EditMode completo | 117/117 PASS; 0 failed; 0 skipped | `Logs/QA_Build_20261020/EditMode_Status.json` |
> | Arranque del `.exe` | `00_Boot` → `01_MainMenu` PASS; `Player.log` sin excepciones | `QA/Build/Windows_20261020/` |
> | Play Mode E2E | `NOT_RUN` | `VDC-G1-001` |
> | Android físico | `NOT_RUN` | `VDC-ANDROID-001` |
> | 59 pruebas ambientales | `NOT_RUN` | `VDC-QA-AMBIENT-001` |
>
> ### Correcciones a filas y totales de este documento
>
> | Fila / sección | Afirmación histórica | Estado verificado 2026-10-20 | Disposición |
> |---|---|---|---|
> | Elenco Social (fila 1) | "19 Friends" | 29 carpetas en `Art/Characters/Friends` y 36 `CharacterSO` en `Resources/Characters`; la elegibilidad no está certificada | No fijar 19 como total vigente; el conteo lo certifica `VDC-QA-AMBIENT-001` |
> | Customer Parties | `[DESIGN FUTURE]` | `CustomerPartyController` y `Table.maxDinersCapacity` implementados; 10 pruebas de grupo dentro de los 117; `VDC-ORD-011-NV` `ACEPTADA_TECNICA` | Leer como `IMPLEMENTADO`; Play visual en `VDC-ORD-016` |
> | Catálogo de 50 recetas | `[DESIGN FUTURE]` con "12 recetas base" | 108 `RecipeSO` auditados (0 errores, 33 advertencias, 31 informativos) | 50 y 12 son históricos; el catálogo vigente es 108 |
> | Dominio de recetas | `[DESIGN FUTURE]` | `RecipeMasteryManager` existe y la maestría está integrada | `IMPLEMENTADO`; no `DESIGN FUTURE` |
> | Milagros del Chef | `[DESIGN FUTURE]` | Correcto: no existe `MiraclesManager` ni archivo `*Miracles*` | Se mantiene `NO IMPLEMENTADO` (`VDC-MIRACLES-001`) |
> | Reloj y franjas | `[DESIGN FUTURE]` | `WorldClockManager` existe y las 7 franjas están integradas | `IMPLEMENTADO`; no `DESIGN FUTURE` |
> | Eventos estacionales & calendario | `[DESIGN FUTURE]` | Correcto: sin calendario, feriados ni eventos | Se mantiene pendiente (`VDC-SEASONS-001`) |
> | Multijugador | `[DESIGN FUTURE]` | Correcto como alcance | Poslanzamiento; `DESCARTADA_DE_1_0`, no bloquea 1.0 |
> | Resumen de calidad | "82/88", "53/59", "61/61", "100%" | Totales de suites históricas. La suite global vigente es 117/117 EditMode; la suite ambiental de 59 pruebas **no** está incluida y sigue `NOT_RUN` | No usar esos totales como estado actual |
> | Resumen de calidad | "0 advertencias" | Los builds `dotnet` históricos daban 0/0; el build Unity 2026-10-20 reporta **7 warnings**, uno con riesgo runtime (`System.Windows.Forms.dll`) y otro de serialización (`UAC1015`) | Acotar "0 advertencias" a `dotnet build`; registrar los 7 warnings como deuda |
>
> ### Estados vigentes para leer esta matriz
>
> - `[OK — STATIC]` histórico = implementado y validado en su baseline `cd2cf893`; no equivale a prueba vigente.
> - `IMPLEMENTADO` = el código/asset existe hoy.
> - `PROBADO` = existe evidencia posterior al último cambio relevante (EditMode, Play Mode o dispositivo, indicando cuál).
> - `PENDIENTE_VISUAL` = requiere captura y aprobación; no se acepta por compilación.
> - `NOT_RUN` = no ejecutado; no se infiere PASS.
>
> **No se declara el juego terminado ni listo para release.** El detalle de pendientes vive en `BACKLOG_MAESTRO_ACTIVO.md` (Olas 1–4).

---

### Estados Permitidos
- `[OK — STATIC]`: Implementado en código y validado formalmente mediante compilación, pruebas estáticas o suite de tests en Editor.
- `[OK — PLAYMODE]`: Probado y validado en sesión activa de Play Mode.
- `[PARTIAL — PLAYMODE PENDING]`: Implementado técnicamente, pendiente de confirmación en Play Mode / dispositivo.
- `[DESIGN FUTURE]`: Diseño aprobado para una fase futura planificada (ej: Fases 7.1 a 10).
- `[BROKEN]`: Implementado pero presenta fallos o regresiones activas.

---

## 1. Matriz de Alineación Integral (Fase 7.0.4)

| Subsistema / Requisito | Fuente de Verdad | Código / Asset Actual | Estado | Detalle Técnico / Comportamiento |
| :--- | :--- | :--- | :--- | :--- |
| **Elenco Social Dinámico (Friends)** | Regla Propietario / GDD / Doc Maestro | `Assets/_Projet/Art/Characters/Friends/` (19 Friends) | `[OK — STATIC]` | Los 19 Friends forman Player, Helper y Customers. Exclusión mutua dinámica verificada en `CustomerManager`. |
| **Outfits por Rol (rnormal / rnchef / rbchef)** | Convención Oficial Propietario / CHARACTERS.md | `CharacterSO.cs`, `CharacterOutfit` | `[OK — STATIC]` | Player/Helper usan `rnchef` / `rbchef`. Customers usan estrictamente `rnormal`. |
| **Fallback Estricto de Customer Normal** | Doc Maestro / Regla Propietario | `CharacterSO.cs`, `CharacterAppearanceController.cs` | `[OK — STATIC]` | `allowCrossOutfitFallback: false` garantizado en comensales. Si falta arte normal se marca error de datos; nunca se viste de chef. |
| **Validación Estricta de Uniforme del Protagonista en Prólogo** | Regla Propietario / Auditoría Fase 7.0.3 / 7.0.4 | `PrologueController.cs` | `[OK — STATIC]` | `UpdateOutfitDisplay()` desactiva botones de trajes incompletos con `HasCompleteOutfit()`, usa previews con `allowCrossOutfitFallback: false`. `OnOutfitChosen()` implementa doble guarda que rechaza con `LogError` atuendos incompletos. Reanudar con traje incompleto fuerza deterministamente retorno al Paso 4 vía `ResolveResumeStep`. |
| **Protección de Identidad del Protagonista** | Regla Propietario / Auditoría Fase 7.0.3 / 7.0.4 | `PrologueController.CanEnterRestaurant()` | `[OK — STATIC]` | `CanEnterRestaurant()` valida estrictamente que `selectedCharacter != null` (0 fallback silencioso a "alex"), consistencia de ID con partidas bloqueadas y disponibilidad completa del atuendo. Aborta con error antes de guardar o cargar escena. |
| **Auto-Binding y Fallback Defensivo en Tarjetas** | Auditoría Fase 7.0.3 / UI | `CharacterCardUI.cs`, `HelperIntroDialogUI.cs`, `StaffMenuUI.cs` | `[OK — STATIC]` | `CharacterCardUI` soporta `TryAutoBindReferences()` por convención ("Icon", "Name", "Status", "Button"). `Bind()` retorna booleano defensivo. Si el prefab asignado está incompleto, se destruye y `CreateProceduralCard()` genera tarjeta de reemplazo operativa sin NRE. |
| **Selector Real de Ayudante (Helper UI)** | Regla Propietario / Especificación 7.0.1 | `HelperIntroDialogUI.cs`, `StaffMenuUI.cs` | `[OK — STATIC]` | Se genera grid real de tarjetas seleccionables con preview y nombre. Excluye al protagonista y amigos comensales activos. Permite seleccionar traje (Negro/Blanco) y confirmar. Elimina auto-pick silencioso. |
| **Menú de Personal / Relevo de Helper** | Regla Propietario / GDD Fase 7 | `StaffMenuUI.cs`, `HUDController.cs` | `[OK — STATIC]` | Botón "PERSONAL" en HUD. Permite alternar uniforme chef, relevar ayudante (el anterior reingresa al pool de clientes inmediatamente) o retirarlo. |
| **Generación de 64 Frames (16 Filas)** | Especificación Oficial 7.0.1 | `CharacterPipelineEditor.cs` | `[OK — STATIC]` | Las 16 filas de las hojas 4x16 se exportan como clips dedicados (Idle, Walk, Cook en 4 direcciones, Think, Pickup, Carry_Serve, Celebrate). Pipeline 100% idempotente. |
| **Animator Direccional 2D con Memoria** | Especificación Oficial 7.0.1 | `CharacterPipelineEditor.cs`, Controllers | `[OK — STATIC]` | Locomoción y cocina mediante BlendTrees SimpleDirectional2D (`MoveX`, `MoveY`). Al detenerse (`Speed = 0`), retiene el último vector direccional para mantener el Idle en la orientación correcta. |
| **Pathfinding de Comensal sin Teletransporte y Recuperación de Mesa** | Bug Audit Fase 7 / Problemas 3-4 | `CustomerController.WalkToRoutine()`, `Table.cs` | `[OK — STATIC]` | Si el comensal no encuentra camino a la mesa, no se teletransporta. Llama a `Table.CancelCustomerReservation(this)` atómicamente, liberando silla y mesa a `Available` sin afectar mesas `Dirty`/`Cleaning`, y despawnea al salir. |
| **Seguridad de Ayudante sin Auto-Preselección** | Bug Audit Fase 7.0.2 / Seguridad de Elenco | `StaffMenuUI.cs`, `CharacterCardUI.cs` | `[OK — STATIC]` | Abre con selección nula ("Selecciona un amigo") y confirmar deshabilitado. Requiere clic explícito. Valida en tiempo real en Confirmar contra comensales activos y carreras. |
| **Data-Binding Reutilizable en Tarjetas** | Bug Audit Fase 7.0.2 / UI | `CharacterCardUI.cs`, `HelperIntroDialogUI.cs` | `[OK — STATIC]` | `CharacterCardUI` enlaza imagen, nombre, estado y callback de forma idéntica en prefab y generación por código. Deshabilita comensales activos. |
| **Cero Duplicación de Identidad Social** | Bug Audit Fase 7.0.2 / Unicidad | `CustomerManager.SelectEligibleFriendAppearance()` | `[OK — STATIC]` | Si todos los amigos elegibles están en el restaurante, retorna `null`. El comensal usa apariencia/comportamiento legacy de `CustomerSO` y nunca clona un Friend. |
| **Validación de Outfits Incompletos** | Regla Propietario / Seguridad de Vestuarios | `CharacterSO.HasCompleteOutfit()`, `HelperIntroDialogUI.cs`, `StaffMenuUI.cs` | `[OK — STATIC]` | Trajes incompletos (ej. ChefWhite en Andrés Arica) tienen botones deshabilitados, preview estricto sin fallback cruzado, y son rechazados con LogError en runtime. |
| **Idempotencia de Pipeline sin Fuga de Sub-Assets** | Auditoría Fase 7.0.2 / Deuda Técnica | `CharacterPipelineEditor.cs` | `[OK — STATIC]` | Destrucción preventiva de sub-assets `BlendTree` huérfanos antes de recrear estados. Generación 100% idempotente (mismo conteo de líneas/sub-assets). |
| **Reciclaje Limpio de Object Pool** | Problema 6 / Higiene Visual | `CustomerController.cs`, `CharacterAppearanceController.cs` | `[OK — STATIC]` | `OnReturnToPool()` limpia triggers de Animator, parámetros direccionales y el sprite previo (`spriteRenderer.sprite = null`), evitando persistencia de apariencia al cambiar de identidad. |
| **Validadores de Datos Blindados** | Problema 5 / Protocolo QA | `GameDataValidatorEditor.cs` | `[OK — STATIC]` | Falta de `normalPreview` o `normalAnimator` en `canAppearAsCustomer = true` es ERROR estricto. Valida que Player y Helper cuenten con atuendos de chef completos. `ValidateAllGameData`: 0 errores. |
| **Prólogo Reanudable Determinista (Resume)** | Doc Maestro / GDD Prólogo | `PrologueController.ResolveResumeStep()` | `[PARTIAL — PLAYMODE PENDING]` | Carga `prologueStep` guardado (1..5), restaura nombre y selecciones. Si el atuendo guardado en paso 5 no es completo, fuerza retorno a paso 4 sin mutar el archivo de guardado silenciosamente. |
| **Persistencia Incremental del Prólogo** | Doc Maestro / Requisito Persistencia | `PrologueController.cs` | `[PARTIAL — PLAYMODE PENDING]` | Guarda en cada hito completado (`OnSubmitName`, `OnConfirmCharacter`, `OnOutfitChosen`). |
| **Restaurante Inicia Cerrado** | Regla Propietario / Doc Maestro | `PrologueController.cs` | `[PARTIAL — PLAYMODE PENDING]` | Al completar el prólogo se establece `restaurantOpen = false` con mensaje invitando a revisar el restaurante antes de abrir. |
| **Control de Apertura / Cierre (Operating)** | GDD / Doc Maestro | `RestaurantOperatingManager.cs`, `HUDController.cs` | `[OK — STATIC]` | Validación defensiva en `CustomerManager`: si el restaurante está cerrado o el manager falta, no se generan comensales. Los comensales que ya estaban dentro terminan su comida normalmente. |
| **Comerciantes Oficiales (7 NPCs)** | GDD / Doc Maestro | `Assets/_Projet/Resources/NPC/` (7 NPCs) | `[OK — STATIC]` | Puestos en `y = 20`. Preservan estado `[PENDIENTE ARTE NPC OFICIAL]`, desacoplados de los Friends. |
| **Ciclo de Mesas y Suciedad (Dirty Tables)** | GDD Actualizado / Doc Maestro | `Table.cs`, `WorkerController.cs`, `CustomerController.cs` | `[OK — STATIC]` | Implementado: `Available` -> `Reserved` -> `Occupied` -> `WaitingFood` -> `Eating` -> `Dirty` -> `Cleaning` -> `Available`. |
| **Entrega de Platos Atómica (Delivery)** | Doc Maestro | `WorkerController.cs`, `DeliveryCounter.cs`, `CustomerController.cs` | `[OK — STATIC]` | Sin carreras: reserva atómica de plato y mesa sucia. Mozo acciona `Pickup`, `IsCarrying` y `Serve`. |
| **Identidad Visual, Living Main Menu, Ambient Characters & Prólogo** | Regla Propietario / UI_DESIGN_SYSTEM.md | `UI_DESIGN_SYSTEM.md`, `MainMenuVisualController.cs`, `AmbientCharacterSpawner.cs`, `PrologueVisualController.cs`, `SafeAreaController.cs` | `[OK — MAIN MENU & PROLOGUE COMPLETE]` | Living Main Menu (7.UI.B), Sistema de Personajes Ambientales (7.UI.C) y Rediseño Visual del Prólogo (7.UI.D) 100% operativos: Ilustración oficial de fondo (1670x941 px) con AspectRatioFitter Cover, StartPrompt sin texto duplicado, panel de menú integrado en madera/pergamino, 4 personajes iniciales inmediatos en frame 1 sobre 4 rutas predefinidas con verificación defensiva de parámetros del Animator, object pooling (8 actores), 0 duplicados, fondo inmersivo continuo y AtmosphericOverlay en `03_Prologue.unity`, paneles rediseñados en pergamino/madera, transiciones suaves y 61/61 tests automatizados pasando al 100%. |
| **Pipeline Canónico de Spritesheets 4x16 y Calibración Visual Ambiental (7.UI.C.1)** | Regla Propietario / Especificación 7.UI.C.1 | `CharacterAnimationUtility.cs`, `AmbientSpriteAnimator.cs`, `CharacterSO.cs`, `AmbientCharacterActor.cs`, `AmbientCharacterSpawner.cs`, `CharacterPipelineEditor.cs` | `[OK — STATIC]` | Especificación canónica oficial (1 PNG, 4 columnas x 16 filas = 64 frames, orden visual superior->inferior, origen invertido Unity corregido con ordenamiento Y desc, X asc). Erradicación de miniaturas y vibración: Bounding box estable con pivot inferior (0.5, 0) y altura visual controlada (`nearVisualHeight = 125 px`, `farVisualHeight = 85 px`, clamps duros 75–140 px). Eliminación estricta de fallback a preview: personajes sin 64 frames (ej. `juan`) son formalmente excluidos del pool de spawn. `AmbientSpriteAnimator` renderiza en `Image.sprite` a 4 FPS (Idle), 8 FPS (Walk), 5 FPS (Think), 8 FPS (Celebrate) sin allocations por frame. 23/23 tests automatizados en `AmbientCharacterSystemTest.cs`. |
| **Integridad de Frames y Normalización Derivada No Destructiva (7.UI.C.1B)** | Regla Propietario / Auditoría Visual Real | `Assets/_Projet/Generated/CharacterSprites/`, `CharacterFrameAuditWindow.cs`, `CharacterSO.cs` | `[OK — STATIC]` | Resolución del corte de cuerpos por desalineación en PNGs no divisibles (ej. Amaro 724x2172 = 135.75 px/fila) y márgenes agrupados (Alex). Generación no destructiva de hojas derivadas exactamente divisibles (W%4==0, H%16==0) en `Generated/CharacterSprites/{friend}/` con proporciones acumuladas y gutters transparentes; colocado en Bottom-Center sin interpolación de píxeles (0 bilinear, 0 distorsión). 18 CharacterSO vinculados a sprites normalizados. Juan preservado como ambiguo. Ventana de auditoría visual `CharacterFrameAuditWindow` en Tools. Tests 17-23 implementados (7/7 PASS). Integridad visual frame-by-frame de cuerpos humanos clasificada como `[PARTIAL — PLAYMODE PENDING]` hasta confirmación por video del propietario. |
| **Calibración Per-Character & Normalización Anatómica 2D (7.UI.C.1D)** | Regla Propietario / Diagnóstico Real de Video | `CharacterSpriteExtractionProfile.cs`, `CharacterSO.cs`, `AmbientCharacterActor.cs`, `CharacterFrameAuditWindow.cs` | `[OK — STATIC]` | Erradicación total del desmembramiento anatómico (pies pegados a cabezas inferiores). Causa raíz: forzar 16 filas en hojas de 13 filas (Alex) o 10 filas (Andrés Arica). Eliminados todos los frames corruptos. Implementada extracción 2D por componente contorneado respetando las filas reales de cada amigo (Alex: 52 frames, Andrés: 40 frames, restantes: 64 frames). 1,114 frames extraídos con 0 errores de corte confirmados algorítmicamente. Arquitectura de separación de responsabilidades: ActorRoot (posición física de suelo/pies, pivot 0.5,0) inmune a cambios de frame o visual offset; VisualRoot (ajuste visual, escala corporal por ReferenceBodyPixelHeight). ScriptableObject CharacterSpriteExtractionProfile por Friend. Tests 24 a 32 (32/32 PASSED en AmbientCharacterSystemTest, 61/61 tests totales del proyecto). |
| **Sistema Semántico de Animación & Política Walk / Idle Only en Main Menu (7.UI.C.1E)** | Regla Propietario / Especificación 7.UI.C.1E | `CharacterAnimationUtility.cs`, `AmbientSpriteAnimator.cs`, `AmbientCharacterActor.cs`, `AmbientCharacterSpawner.cs`, `CharacterSO.cs` | `[OK — STATIC]` | Sistema semántico `CharacterAnimationResolver` mapeando Acción + Dirección hacia frames del contrato canónico de 64 frames sin números mágicos en gameplay. Política estricta `AmbientAnimationPolicy.WalkIdleOnly`: Peatones del Living Main Menu ÚNICAMENTE ejecutan Walk e Idle. Prohibición estricta de Think, Celebrate, Cook, Pickup, CarryServe en portada (preservadas en resolver para gameplay). Erradicación de Random para selección de acciones. Continuidad de ciclo sin reinicio artificial de frames. Retención de última dirección al detenerse. Object Pool reset completo y Safety Assert en Editor con fallback automático a Idle. Tests 33 a 43 añadidos a `AmbientCharacterSystemTest.cs` (43/43 PASSED). |
| **Integridad de Locomoción Continua y Tránsito vs Parada (7.UI.C.1F)** | Regla Propietario / Diagnóstico Real de Video | `AmbientWaypoint.cs`, `AmbientCharacterActor.cs`, `AmbientSpriteAnimator.cs`, `CharacterSO.cs` | `[OK — STATIC]` | Erradicación total de la caminata "a impulsos" en el Main Menu. Causa raíz: `FollowPathRoutine` introducía pausas aleatorias de 0.5s–1.5s y transiciones a `Idle` en cada waypoint técnico. Solución arquitectónica: `AmbientWaypointType.Transit` (marcha continua, sin pausa, sin Idle, sin reset de zancada) frente a `AmbientWaypointType.Stop` (detención intencional, cambio a Idle y espera temporizada). Continuidad de zancada preservando cadencia en giros. Auditoría de ciclos Walk para los 18 Friends elegibles: 0 ciclos estáticos A-A-A-A. Contrato canónico oficial estricto de 64 frames en `CharacterSO.HasCanonicalMovementSprites` (32 frames rechazados; custom layouts validados por `IsAmbientEligible`). Tests 48 a 52 en `AmbientCharacterSystemTest.cs`. |
| **Coreografía Peatonal, Rutas Curadas y Perspectiva de Profundidad (7.UI.C.2)** | Regla Propietario / Diagnóstico Real de Video | `AmbientObstacleZone.cs`, `AmbientPath.cs`, `AmbientCharacterSpawner.cs`, `AmbientRouteAuditTool.cs` | `[OK — STATIC]` | Erradicación total de peatones atravesando la fuente. Zonas de exclusión formalizadas con comprobación geométrica determinista: Fuente Central (`Rect(-340, -425, 680, 435)`), Kiosco Cocina Chilena (`Rect(-960, -240, 410, 480)`) y Puesto de Mercado (`Rect(550, -240, 410, 460)`). 4 rutas curadas con 0 intersecciones de obstáculos (`Front_Promenade_LtoR`, `Front_Promenade_RtoL`, `Cocina_Chilena_To_Plaza`, `Market_To_Plaza`). Escala de profundidad continua Y (`nearVisualHeight = 125 px` en Y=-450 a `farVisualHeight = 85 px` en Y=-120, Near/Far ratio = 0.68) estrictamente monotónica. Ordenamiento Y en `LateUpdate` para capas visuales correctas. Tests 53 a 55 en `AmbientCharacterSystemTest.cs`. |
| **Customer Parties / Grupos en Mesas** | GDD Sección Grupos | N/A (Comensales individuales actuales) | `[DESIGN FUTURE]` | Asignado formalmente a **FASE 7.1 — CUSTOMER PARTIES Y MESAS POR GRUPO**. |
| **Catálogo de 50 Recetas Chilenas** | GDD Catálogo Gastronómico | N/A (12 recetas base actuales) | `[DESIGN FUTURE]` | Asignado formalmente a **FASE 8 — RECETAS, DOMINIO Y MILAGROS**. |
| **Dominio de Recetas (Mastery)** | GDD | N/A | `[DESIGN FUTURE]` | Asignado a **FASE 8**. |
| **Milagros del Chef (Miracles)** | GDD | N/A | `[DESIGN FUTURE]` | Asignado a **FASE 8**. |
| **Reloj de Restaurante y Franjas Horarias** | GDD | N/A | `[DESIGN FUTURE]` | Asignado a **FASE 9 — HORARIOS Y EVENTOS ESTACIONALES**. |
| **Eventos Estacionales & Calendario** | GDD | N/A | `[DESIGN FUTURE]` | Asignado a **FASE 9**. |
| **Multiplayer Cooperativo / Versus** | GDD | N/A | `[DESIGN FUTURE]` | Asignado a **FASE 10 — MULTIPLAYER & FUNCIONES SOCIALES**. |

> **Nota 2026-10-20:** las filas de Customer Parties, catálogo de recetas, dominio, reloj/franjas y los totales de tests quedaron desactualizadas; ver la tabla de correcciones del addendum "Corte 2026-10-20". Milagros, calendario estacional y multijugador siguen correctamente como no implementados / poslanzamiento.

---

## 2. Resumen de Calidad de Fase 7.0.4 / 7.UI
> **Nota 2026-10-20:** los conteos de esta sección (9/9, 20/20, 53/59, 82/88, 61/61) son snapshots de sus suites y fechas. La suite global vigente es **117/117 EditMode PASS** (`Logs/QA_Build_20261020/EditMode_Status.json`); la suite ambiental de 59 pruebas no forma parte de esa corrida y sigue `NOT_RUN` (`VDC-QA-AMBIENT-001`).
- **Compilación C#**: 0 errores, 0 advertencias en `Assembly-CSharp` y `Assembly-CSharp-Editor` (`dotnet build`).
- **Suite de Prólogo Dedicada (`PrologueIntegrationTest.cs`)**: 100% PASS (9/9 pruebas especializadas ejecutadas en Unity Batchmode).
- **Suite de Integración Social (`SocialCastIntegrationTest.cs`)**: 100% PASS (20/20 suites verificadas en Unity Batchmode con Test 20 integrado a `CanEnterRestaurant`).
- **Suite de Personajes Ambientales y Normalización (`AmbientCharacterSystemTest.cs`)**: 53/59 pruebas pasando en Unity Batchmode (Tests 44 al 59 100% operativos; correcciones de elegibilidad, identidad direccional, aforo, OneShot de `CarryServe` y test de idempotencia real integrados).
- **Total Tests Automatizados**: 82/88 ejecutados pasando (Tests 44-59 del subsistema ambiental y core 100% PASS; 6 tests legacy previos documentados como pendientes de refactorización histórica).
- **Validador de Base de Datos (`GameDataValidatorEditor.cs`)**: 0 errores, 3 advertencias benignas documentadas.
- **Validador de Personajes (`ValidateCharacterDatabaseOnly`)**: 0 errores, 1 advertencia benigna documentada (Andrés Arica ChefWhite faltante).
- **Herramienta de Auditoría de Rutas (`AmbientRouteAuditTool.cs`)**: 4/4 rutas certificadas sin intersección contra obstáculos sólidos (Fuente, Kiosco, Mercado).
- **Nivel de Madurez Técnica Fase 7**: Verificado automatizadamente en Unity Batchmode; PlayMode interactivo y validación visual clasificados honestamente como `[PENDING_OWNER_VISUAL_QA]` hasta confirmación de video del propietario.




### Cocina por estaciones y traslado físico — propuesta 2026-10-16

Recetario con ingredientes/plato/tiempo, preparación secuencial por el personaje elegido, retiro de la cocina, transporte y depósito al mesón. Se conserva el servicio existente del ayudante a las mesas y el arte actual. Estados y maestría persistentes; sin energía. Estado: código preparado, revisión de sintaxis y parche; pendiente compilación, revisión visual y Play/Android. Véase KITCHEN_FLOW_IMPLEMENTATION.md.


### Rectificación visual de cocina V2

La propuesta de tarjetas anterior no cumple la referencia del usuario. Se reemplaza por la composición detallada en VISUAL_REFERENCE_SPEC.md y las dos capturas. Código y maquetas preparados; falta validación en Unity. Los assets de comida y personajes se preservan.


### Producción y distribución V3 — propuesta revisable

101 elaboraciones de receta, 28 conversiones y conservación contextual catalogadas; batidora y juguera tienen contratos y recetas separados. Recetas de insumos cocidos cierran cadenas a platos existentes; pino/caldo se reasignan a Cocina. Proporciones compactas y plano de cocina responden a la foto del propietario. Estado: [PREPARADO — PENDIENTE COMPILACIÓN/PLAY/VISUAL]. Se conserva arte original; faltan direcciones oficiales de dos muebles e iconos definitivos de resultados nuevos. No equivale a los resultados históricos de compilación/tests consignados en secciones anteriores.


## Revisión V4 — instrumentos y soportes físicos, 2026-10-17

Solicitud: ZIP con lógica y arte de frente/espalda/lados para instrumentos faltantes. Se agregan 23 atlas de cuatro vistas, 15 KitchenToolSO, cinco aparatos de sobremesa y seis apoyos (tres reutilizan arte existente). Los pequeños requieren KitchenWorkSurface real, con plazas y guardado por ID; se incluye base donde falta y cabe. Recetas exclusivas de tostadora/cafetera/hervidor y suministros comprables; tostadas con quemado/limpieza. Utensilios reutilizables integrados en pasos de preparación. SaveData v7 conserva números de enums e identidad al compartir coordenadas. Catálogo de producción: 105 recetas, 28 conversiones y cuatro acciones contextuales.

Se conserva arte original y flujo UI aprobado. No se alteran escenas, no se hace commit/push. Validación local: sintaxis, datos, atlas y aplicación/reconstrucción de parches; Unity/Editor/Play/Android pendientes. Ver BASIC_KITCHEN_PACK_V4.md para contratos y casos de aceptación.
