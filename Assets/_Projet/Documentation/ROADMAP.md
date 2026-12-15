# ROADMAP.md — Villa del Chef

Estado global del desarrollo y fases de evolución del proyecto.

Leyenda:
- `[x]` Terminado
- `[~]` Parcialmente terminado
- `[ ]` Pendiente
- `[!]` Bloqueado

---

> ## Corte 2026-10-20 — Reconciliación documental (VDC-DOC-001)
>
> **Naturaleza:** addendum aditivo. Las fases y marcas `[x]` de abajo son historia de implementación y **no** certifican el estado actual ni un release. No se borró ni se reescribió ninguna entrada histórica.
>
> **Baseline:** rama `main`, HEAD `b4a370d4` (2026-10-20 00:17 -03), worktree con evidencia de build/QA sin commitear al abrir esta tarjeta.
> **Autoridad de estado vigente:** `BACKLOG_MAESTRO_ACTIVO.md`, `DIRECCION_PROYECTO_ACTUAL.md` y `PROTOCOLO_DIRECCION_BITACORA.md`. Este roadmap no cambia estados de tarjetas.
>
> ### Evidencia observada al corte
>
> | Hecho | Resultado | Evidencia |
> |---|---|---|
> | Build Windows x64 | `Succeeded`, 0 errores, 7 warnings, **426 archivos**, 841.267.346 bytes, 102.967 ms; `Development Build` + `DetailedBuildReport` | `Logs/QA_Build_20261020/Build_Status_Final.json`; `Assets/_Projet/Documentation/QA/Build/Windows_20261020/build_summary.json` |
> | EditMode completo | 117/117 PASS, 0 failed, 0 skipped, 0 inconclusive (6,52 s) | `Logs/QA_Build_20261020/EditMode_Status.json` |
> | Arranque real del `.exe` | `00_Boot` → `01_MainMenu` correcto; 0 excepciones; solo aviso benigno D3D12 | `Logs/QA_Build_20261020/main_menu_front.png`, `Player.log` |
> | Recorrido E2E completo | `NOT_RUN` | `VDC-G1-001` |
> | Android en dispositivo físico | `NOT_RUN` | `VDC-ANDROID-001` |
> | 59 pruebas ambientales | `NOT_RUN` | `VDC-QA-AMBIENT-001` |
> | Revisión visual UI 16:9 / 20:9 | `PENDIENTE` | `VDC-UI-001` |
> | Ciudad, cuadra y plaza | `PENDIENTE` | `VDC-CITY-001`, `VDC-CITY-002` |
> | Arte patrimonial CW-02 (torre Bauer / memorial) | `PENDIENTE` | `VDC-ART-CW02-001` |
>
> El build es **Development**, no una candidata de release. El `.exe` conserva fecha 2026-10-19 23:55:20 (-03) y `UnityPlayer.dll` 23:55:22 porque el build incremental no reescribió los binarios sin cambios; los archivos de datos del Player sí se escribieron a las 00:16:21. El timestamp del `.exe` está registrado en `build_summary.json` (`executableLastWriteTime`).
>
> ### Lectura correcta de las marcas
>
> | Marca o frase histórica | Lectura al 2026-10-20 |
> |---|---|
> | `[x] Terminado` | Implementado en el corte de esa fase. No implica prueba vigente, aprobación visual ni release. |
> | `[COMPLETO Y VERIFICADO]` (Fases 8 y 9) | Verificado entonces para el alcance de esas suites. **No** cubre Milagros, calendario estacional, Play Mode E2E ni release. |
> | `100%` / `98–99%` | Porcentajes históricos sin métrica reproducible. No usar como estado de release. |
> | `Android` | Sigue `NOT_RUN` en dispositivo físico; no hay APK instalada ni evidencia de touch/pausa/save. |
>
> ### Correcciones puntuales sobre afirmaciones ya obsoletas
>
> | Sección | Afirmación histórica | Estado verificado 2026-10-20 | Disposición |
> |---|---|---|---|
> | FASE 6.2 | "Play Mode en runtime y Android Build físico pendientes" | El E2E completo sigue `NOT_RUN`; existe evidencia parcial de runtime (helper 6/6 y arranque del build). Android físico sigue `NOT_RUN`. | Se mantiene el pendiente; se acota a "parcial". |
> | FASE 7 (encabezado) | "98–99% — Cierre Técnico Completo" | No existe métrica que sostenga 98–99%. E2E real y validación visual siguen pendientes. | Se retira el porcentaje como estado; usar `IMPLEMENTADO` + `PENDIENTE` por criterio. |
> | FASE 7 (tests) | "29/29 PASSED (100%)" | Suite histórica de prólogo/elenco. La suite global vigente es 117/117 EditMode. | Snapshot histórico; no es el total actual. |
> | FASE 7.UI.F | "53/59 PASSED" en `AmbientCharacterSystemTest` | Esa suite ambiental **no** forma parte de los 117 casos ejecutados; sus 59 pruebas siguen `NOT_RUN` en `VDC-QA-AMBIENT-001`. | No declarar 59/59. |
> | FASE 8 | "Catálogo de 50 recetas" | El repositorio contiene **108 `RecipeSO`** auditados (0 errores, 33 advertencias, 31 informativos) en `VDC-RECIPE-DATA-001-OC`. | 50 es histórico; el catálogo vigente es 108. |
> | FASE 8 | "`MiraclesManager.cs` — Enfoque, Manos Rápidas, Tiempo Lento, Servicio Impecable" | **No existe** `MiraclesManager` ni archivo `*Miracles*` en `Assets/_Projet`. La tarjeta `VDC-MIRACLES-001` sigue `POR_TOMAR`. | Milagros: `NO IMPLEMENTADO`. |
> | FASE 8.1 | "`saveVersion = 5`" | `SaveManager.CURRENT_SAVE_VERSION = 11`; `SaveData.saveVersion = 8` por defecto. | Versión obsoleta; no citar 5. |
> | FASE 7.2 / F26 | "`CURRENT_SAVE_VERSION = 4`" | Igual que arriba: 11. | Obsoleto. |
> | FASE 9 | "[COMPLETO Y VERIFICADO]" incluyendo eventos estacionales | `WorldClockManager` y las 7 franjas existen; **no** hay calendario, feriados ni eventos estacionales implementados (`VDC-SEASONS-001` `POR_TOMAR`). | Separar "reloj/franjas: implementado" de "calendario/eventos: no implementado". |
> | FASE 10 | Multijugador pendiente | Correcto como alcance, pero es **poslanzamiento** y está `DESCARTADA_DE_1_0` en el backlog. | No bloquea 1.0. |
>
> ### Pendientes reales que este roadmap no puede cerrar
>
> `VDC-G1-001` (E2E real), `VDC-ANDROID-001` (dispositivo físico), `VDC-CITY-001/002` (cuadra y plaza), `VDC-ART-CW02-001` (arte patrimonial), `VDC-QA-AMBIENT-001` (59 pruebas ambientales), `VDC-UI-001` (snapshots 16:9/20:9), `VDC-BUILD-001`, `VDC-VENDOR-001`, `VDC-ORD-016`, `VDC-CLEAN-002` (limpieza) y el resto de la Ola 2–4 del backlog. `VDC-DOC-001`, `VDC-ORD-005` y `VDC-ORD-010` tienen cierre técnico, pero no sustituyen las validaciones visuales/E2E citadas.
>
> **Veredicto documental:** `IMPLEMENTADO` amplio y `PROBADO` en compilación + EditMode; `NOT_RUN` en Play Mode E2E, Android y pruebas ambientales; `PENDIENTE_VISUAL` en UI y patrimonio. **No es un release ni un juego terminado.**

---

## FASE 1 — Auditoría & Core Refactor Seguro
- [x] Grid 2D y sistema de colocación de muebles
- [x] Cocina y estaciones básicas
- [x] Farming básico con ciclos UTC
- [x] Clientes con spawn y consumo
- [x] Worker camarero básico
- [x] Guardado y carga local JSON
- [x] Implementar interfaz `IInteractable` para eliminar acoplamiento en `TouchInputManager`
- [x] Implementar `TableState` (`Available`, `Reserved`, `Occupied`, `WaitingFood`, `Eating`, `Dirty`, `Cleaning`)
- [x] Estado `Dirty` y ciclo de limpieza por parte del camarero
- [x] Referencia directa `Table.currentCustomer` (eliminar fallback `FindAnyObjectByType`)
- [x] Búsqueda exacta de plato pedido en mostrador (`FindMatchingDish` en `DeliveryCounter`)
- [x] Eliminar teleport como fallback de pathfinding en `CustomerController` y `WorkerController`
- [x] Validación de caminos bloqueados antes de confirmar construcción en `BuildManager`
- [x] Control de zonas (`ZoneType`: Kitchen, Dining, Exterior, Farming, Market, Crafting) en `FurnitureSO`
- [x] Optimizar ciclo de cultivos: FarmingManager centralizado (tick 1s) en vez de `Update()` individual por frame
- [x] Guardado atómico en `SaveManager` (`.tmp` -> `.bak` -> `.json`) y versionado (`saveVersion = 1`)


## FASE 2 — Sistema de Comerciantes & NPCs Especializados
- [x] ScriptableObject `NPCSO` (ID, nombre, retrato, sprite de mundo, diálogo, nivel de desbloqueo)
- [x] ScriptableObject `VendorSO` (inventario a la venta, precios, stock máximo, tiempo de restock)
- [x] `VendorController` con persistencia de stock y cuenta regresiva de restock UTC
- [x] `NPCController` interactuable con detección táctil / ratón (`IInteractable`)
- [x] `VendorUI` táctil y modular con catálogo dinámico, retrato, diálogo y temporizador
- [x] Los 7 NPCs fundacionales configurados en `AssetDatabasePopulator.cs`: Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía
- [x] Generador de sprites y retratos pixel art procedimentales para los 7 NPCs en `ArtAssetGenerator.cs`
- [x] Integración de `MerchantStall.cs` y bootstrapping automático en escenas y Canvas

## FASE 3 — Sistema de Crafting (Procesamiento de Insumos)
- [x] ScriptableObject `CraftingRecipeSO` (craftID, insumos requeridos, resultado, tiempo, estación requerida)
- [x] Componente `CraftingStation` (molino, batidora, procesador, lácteos, etc.) con IInteractable y estados
- [x] `CraftingManager` singleton y registro dinámico de recetas y estaciones con persistencia
- [x] `CraftingUI` táctil para seleccionar recetas, acelerar y recolectar insumos con feedback visual
- [x] Integración con inventario (`IngredientCategory.Procesado`, harinas, masas, salsas, mermeladas)
- [x] Assets visuales generados procedimentalmente (estaciones e insumos procesados)
- [x] 5 recetas de crafting iniciales configuradas en `AssetDatabasePopulator.cs` y bootstrapping en escena

## FASE 4 — Expansiones de la Villa & Zonificación
- [x] ScriptableObject `ExpansionSO` (ID, costo, nivel requerido, límites en grilla `gridBounds`, XP de recompensa, zona objetivo)
- [x] Mesas exteriores y funcionamiento unificado para terrazas/patios (`ZoneType.Terrace` en `Table` y `Chair`)
- [x] Desbloqueo progresivo de zonas: Restaurante → Terraza → Huerto extendido → Zona de Crafting → Plaza del Mercado
- [x] Marcadores interactivos en el mundo `ExpansionSign` (`IInteractable`) con feedback de animación flotante y compra
- [x] Interfaz modal táctil `ExpansionUI` con verificación de nivel y monedas en tiempo real
- [x] `ExpansionManager` singleton con registro dinámico, desbloqueo en `GridManager` y eventos
- [x] Persistencia de expansiones desbloqueadas en `SaveData.unlockedExpansions`
- [x] Generación procedimental de sprites de expansión (letreros `sign_for_sale`, vallas y 4 iconos de zona)
- [x] 4 expansiones de la villa configuradas en `AssetDatabasePopulator.cs` y auto-setup en bootstrap y editor

## FASE 5 — Progresión Profunda, Reputación y Misiones
- [x] Sistema de Reputación como recurso dinámico en `EconomyManager` (afecta afluencia, reduce tiempos de spawn y atrae clientes VIP y Críticos)
- [x] Tipos de clientes extendidos en `CustomerSO` (Normal, Impaciente, Generoso, Gourmet, Turista, Crítico Gastronómico, VIP) con multiplicadores de paciencia, propinas, bonus XP y penalizaciones
- [x] Generación procedimental de sprites pixel art para los 7 clientes a 16 PPU (`ArtAssetGenerator.cs`)
- [x] Spawning ponderado estocástico por nivel y reputación en `CustomerManager.cs`
- [x] Sistema de misiones ampliado con historia y reputación (`QuestSO.cs`, `QuestManager.cs`)
- [x] Cadena narrativa con los 7 especialistas (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía) con desbloqueo de recetas y prestigio

## FASE 6 — Optimización Móvil & Pulido Audiovisual
- [x] Guardado atómico con archivo temporal y backup (`villadelchef_save.json.bak`)
- [x] Input seguro híbrido compatible con Unity New Input System y Legacy Touch/Mouse
- [x] Object pooling (`ObjectPoolManager.cs`, `IPoolable.cs`) para comensales y textos flotantes
- [x] Creación y asignación de Sprite Atlases V2 para draw calls en 60 FPS móviles (`SpriteAtlasSetupEditor.cs` y `.spriteatlasv2`)
- [x] Feedback visual flotante dinámico con `FloatingTextManager.cs` (+oro, +reputación, +XP, éxito, advertencias) sin GC spikes

## FASE 6.1 — Consolidación General & Integración Real (Fases 1–6)
- [x] Bug crítico corregido: Retorno de cliente al ObjectPool ya no libera mesas en estado `Dirty` o `Cleaning` (`ReleaseTableReference()` desacoplado de `ClearTable()`)
- [x] Prevención de carreras en mozos: Reserva atómica de plato (`isReserved`) y de mesa sucia (`isCleaningReserved`)
- [x] Exclusión mutua atómica en `DeliveryCounter.TakeNextDish()` evitando toma concurrente de platos ya reservados por otros mozos
- [x] Eliminación de fallbacks aleatorios en entrega de platos (camarero cancela a Idle de forma segura)
- [x] Refactor de `RestaurantBootstrap`: `useDevelopmentFallbackData = false` en producción; preserva catálogos completos en Resources (recetas, clientes, cultivos)
- [x] Generación y versionado en Git de todos los ScriptableObjects y Sprites en `Assets/_Projet/Resources/`
- [x] Materialización de assets físicos de muebles en `Assets/_Projet/Resources/Furniture/` (`table_wood`, `chair_wood`, `counter_delivery`, `stove_01`, `grill_01`, `crop_plot`) y enlace automático data-driven con `BuildUI.Instance.catalogItems`
- [x] Locales y puestos físicos de los 7 especialistas (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía) implementados en el mapa exterior con `VendorBuilding.cs` (`IInteractable`)
- [x] Crafting offline con marcas de tiempo UTC (`craftStartTimestampSeconds`, `craftFinishTimestampSeconds`), cálculo de segundos transcurridos y tick centralizado en `CraftingManager` (0.5s)
- [x] Restauración exacta de transitabilidad (`previousWalkability`) en `BuildManager.ValidateNavigationSafety` con validación de 3 rutas críticas
- [x] Eliminación de excepciones por frame en `TouchInputManager.cs` y soporte para hover/colocación en New Input System
- [x] Configuración de PlayerSettings: Nombre de producto "Villa del Chef" y orientación forzada en Landscape (desactivado Portrait)
- [x] MainMenu responsivo con soporte para Jugar, Continuar (según `SaveManager.HasSaveFile`), Opciones, Créditos, Salir (solo PC) y slot para `mainmenu_background.png`

## FASE 6.2 — Cierre de Integración & Robustez de Sistemas
- [~] Estado actual de la fase: PARCIAL / EN CIERRE TÉCNICO (Compilación C# 100% limpia sin errores; Play Mode en runtime y Android Build físico pendientes de ejecución en el entorno del propietario).
  > **Nota 2026-10-20:** el E2E completo sigue pendiente; hay evidencia parcial de runtime (helper 6/6 y arranque del build). Android físico sigue `NOT_RUN`. Ver addendum.
- [x] New Input System táctil: Corregido bug donde `touch.press.isPressed == false` impedía procesar `wasReleasedThisFrame`.
- [x] Gestos móviles New Input: Tap, Drag de cámara, Drag de ghost en Build Mode, Pinch-to-Zoom con sensibilidad configurable (`pinchZoomSensitivity = 0.05f`), Long Press (`longPressDuration = 0.5f`) y rotación mediante UI (`RotateBuildSelection`).
- [x] Tiendas de NPCs: Gating de nivel real implementado (`CanInteract` evalúa `ProgressionManager.CurrentLevel >= unlockLevelRequirement`), feedback visual con color atenuado al estar bloqueadas y mensaje flotante informativo (`🔒 Se desbloquea en Nivel X`).
- [x] Cuadrícula & Footprints de tiendas: Los 7 locales (Marina, Bruno, Elena, Tomás, Amelia, Lucas, Sofía) reubicados en `y = 20` dentro del rango X: 1..27 (footprint 3x2). Validación defensiva `IsPlacementInsideGrid` antes de spawnear.
- [x] Zonificación & Expansiones: El bulevar comercial (`y >= 19`) es ahora zona pública abierta `ZoneType.Market`. Las expansiones (`exp_crops` y `exp_crafting`) se ajustaron a `height = 3` (y: 16..18) eliminando cualquier solapamiento con los comercios accesibles desde el inicio.
- [x] Bloqueo de construcción sobre tiendas: `GridManager.IsAreaAvailable` verifica `isUnlocked`, `isWalkable` y `occupyingObject`, evitando construir muebles encima de tiendas o áreas bloqueadas.
- [x] Prevención de excepciones en pathfinding: `BuildManager.ValidateNavigationSafety` protegido con bloque `try ... finally` para garantizar la restauración exacta de transitabilidad de celdas candidatas.
- [x] Explotación de inventario inicial eliminada: Bandera `starterItemsGranted` en `SaveData.cs` asegura que el paquete de inicio solo se entrega una vez por partida, incluso si el inventario queda completamente a cero.
- [x] Distinción de Nueva Partida vs Continuar: Bandera `hasStartedGame` en `SaveData.cs`. `SaveManager.CanContinueGame()` desacopla la existencia del archivo técnico de guardado del progreso real. Modal de confirmación para evitar sobreescritura accidental.
- [x] Entrega de platos atómica: Se eliminó la doble llamada `PlaceDish`. La entrega se delega exclusivamente a `CustomerController.ReceiveDish()`, quien valida que el plato coincida con el pedido antes de posicionarlo en la mesa.
- [x] Liberación de reservas en mozos: `WorkerController` libera atómicamente reservas de platos (`isReserved`) y mesas sucias (`isCleaningReserved`) en `OnDisable`, `OnDestroy` y cancelaciones de ruta.
- [x] Optimización de memoria en arranque: `RestaurantBootstrap.cs` migrado a evaluación perezosa (`GetOrCreateFallbackSprite` con fábrica lambda) para evitar la creación inútil de texturas procedimentales si los assets existen.
- [x] Compatibilidad con animación de NPCs: `NPCSO` extendido con soporte opcional para `RuntimeAnimatorController`, manteniendo fallback a `worldSprite` y `portrait`.
- [x] Corrección crítica de GameDataValidatorEditor: `cr.craftID` y ruta `CraftingRecipes/` validadas por Unity en batchmode con 0 errores y 0 advertencias.
- [x] Eliminación de bypass de nivel en NPCs: `NPCController` delega `CanInteract` y gating a su `VendorBuilding` padre; feedback de bloqueo unificado.
- [x] Footprint y persistencia de edificios estáticos: `GridObject.playerMovable = false`, `overrideSizeX/Y` (3x2) y `SetupStatic` eliminan desregistro parcial o movimiento de tiendas comerciales con long press.
- [x] Build Mode táctil móvil: Colocación fluida confirmada al soltar (`TouchPhase.Ended`), arrastre de ghost preview y discriminación de colocación de muebles nuevos vs recolocación de existentes.
- [x] Recuperación segura de mozos: Estados `ReturningDish` y `WaitingCounterSpace` en `WorkerController` con retornos seguros cuando el mostrador de entrega está lleno o el comensal no está disponible.
- [x] Migración centralizada SaveData v1 -> v2: `MigrateSaveIfNeeded()` infiere progreso en 14 dimensiones de juego tanto para el guardado primario como para el archivo de backup.
- [x] Versionado definitivo de `01_MainMenu.unity`: Escena completamente generada y serializada con botones, paneles modales de confirmación, opciones y créditos.
- [x] Blindaje de escenas en el Editor: `AutoSetupScenesOnEditorLoad` no destructivo; preserva arte y ajustes manuales en Git.
- [ ] Validación física en dispositivo Android / APK build.

---

## FASE 7 — Identidad, Prólogo, Elenco Social, Helper y Apertura del Restaurante [~] (98–99% — Cierre Técnico Completo / PlayMode E2E Pendiente)
> **Nota 2026-10-20:** el porcentaje "98–99%" no tiene métrica reproducible. El E2E real sigue `NOT_RUN`; ver addendum "Corte 2026-10-20".
- [x] Unificación del elenco social: Los 19 Friends de `Assets/_Projet/Art/Characters/Friends/` constituyen el pool dinámico único de personajes del juego.
- [x] Roles dinámicos por partida: 1 Friend como Protagonista (`selectedPlayerCharacterID`), 1 Friend como Ayudante (`selectedHelperCharacterID`) y el resto como Comensales elegibles.
- [x] Regla estricta de vestuario: Los Comensales (Customers) utilizan estrictamente ropa normal casual (`rnormal` y `movimientos_rnormal`). Se bloquea cualquier fallback cruzado hacia atuendos de chef (`allowCrossOutfitFallback: false`).
- [x] Helper reutiliza `WorkerController` con uniforme de chef (`rnchef` o `rbchef`).
- [x] Selector Real de Ayudante (`HelperIntroDialogUI.cs`): Grid interactivo de tarjetas reales con preview y nombre. Excluye al protagonista y a comensales activos dentro del restaurante. Permite elegir uniforme negro o blanco y confirmar antes de guardar.
- [x] Menú de Personal / Equipo (`StaffMenuUI.cs`): Botón "PERSONAL" en el HUD (`HUDController.cs`). Permite visualizar ayudante actual, alternar uniforme, contratar, relevar (el ayudante anterior reingresa al pool de clientes inmediatamente) o retirar ayudante.
- [x] Selección explícita sin preselección: `StaffMenuUI` abre en `null` ("Selecciona un amigo") con confirmación bloqueada, impidiendo contratar silenciosamente a comensales activos (Fase 7.0.2).
- [x] Guardia en tiempo real contra condición de carrera: Validación en `OnConfirmSelectionClicked` que rechaza la contratación si el amigo pasó a ser comensal activo (Fase 7.0.2).
- [x] Componente `CharacterCardUI.cs` unificado: Enlace coherente de sprites, nombres, estado "En restaurante" y callbacks compartidos entre prefab y generación dinámica (Fase 7.0.2).
- [x] Validación estricta de uniformes: `CharacterSO.HasCompleteOutfit()` deshabilita botones de trajes incompletos (ej. ChefWhite en Andrés Arica) y `ApplyHelperToRestaurant` rechaza asignaciones de atuendos incompletos (Fase 7.0.2).
- [x] Retiro limpio de ayudante: Despawn del trabajador en `OnDismissHelperClicked()` eliminando huérfanos visuales y reintegrando al amigo al pool de comensales (Fase 7.0.2).
- [x] Generación completa de 64 frames (16 filas): `CharacterPipelineEditor.cs` genera AnimationClips para las 16 filas de las hojas 4x16 (Idle, Walk, Cook en 4 direcciones, Think, Pickup, Carry_Serve, Celebrate). Pipeline 100% idempotente con destrucción preventiva de sub-assets `BlendTree` huérfanos (Fase 7.0.2).
- [x] Animator direccional 2D con memoria: BlendTrees `SimpleDirectional2D` para Idle, Walk y Cook alimentados por `MoveX` y `MoveY`. Al frenar (`Speed = 0`), retiene el último vector de dirección.
- [x] Recuperación atómica de mesa ante fallo de pathfinding: `Table.CancelCustomerReservation(this)` libera silla y reserva de mesa a `Available` sin afectar mesas `Dirty`/`Cleaning` y sin teletransporte de emergencia (Fase 7.0.2).
- [x] Cero duplicación de identidad social: `CustomerManager.SelectEligibleFriendAppearance()` retorna estrictamente `null` si el roster disponible está lleno dentro del restaurante, recurriendo al fallback procedural de `CustomerSO` (Fase 7.0.2).
- [x] Reciclaje limpio en Object Pool: `CustomerController.OnReturnToPool()` y `CharacterAppearanceController.ResetAppearance()` limpian triggers, parámetros direccionales y el sprite anterior (`spriteRenderer.sprite = null`).
- [x] Validadores de datos blindados: Falta de `normalPreview` o `normalAnimator` en `canAppearAsCustomer = true` es ERROR estricto. Comprobación de que Player y Helper tengan atuendos de chef completos. `ValidateAllGameData` y `ValidateCharacterDatabaseOnly` con 0 errores.
- [x] Exclusión mutua dinámica: El protagonista y el ayudante activo quedan excluidos automáticamente del pool de clientes. Al cambiar de ayudante, el anterior se reintegra de inmediato al pool de comensales.
- [x] Separación de responsabilidades: `CharacterSO` (identidad visual, previews, animators) desacoplado de `CustomerSO` (arquetipo, paciencia, propina, reputación, XP).
- [x] Prólogo reanudable y determinista (`PrologueController.cs`): Guardado incremental en cada hito (`prologueStep`: 1 a 5, `playerName`, `selectedPlayerCharacterID`, `selectedChefOutfit`). Si el jugador reanuda con un uniforme guardado que ya no está completo para el protagonista, `ResolveResumeStep` fuerza deterministamente el retorno al Paso 4 para selección explícita sin mutar el archivo de guardado silenciosamente (Fase 7.0.4).
- [x] Guarda de entrada al restaurante (`CanEnterRestaurant`): Validación estricta que impide entrar si `selectedCharacter == null` (0 fallback silencioso a Alex), si hay discrepancia de ID en partidas bloqueadas o si el atuendo está incompleto (Fase 7.0.4).
- [x] Inicio de restaurante cerrado: Al completar el prólogo, `restaurantOpen = false` para permitir al jugador inspeccionar la cocina y comprar insumos antes de abrir las puertas al público.
- [x] Control defensivo de apertura: `CustomerManager.SpawnLoop` no genera comensales si el restaurante está cerrado o si `RestaurantOperatingManager.Instance == null`.
- [x] Protección de comerciantes oficiales: Los 7 comerciantes especialistas (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía) mantienen su estado independiente `[PENDIENTE ARTE NPC OFICIAL]` sin Friends asignados.
- [x] Blindaje de herramientas Editor: `ArtAssetGenerator`, `AssetDatabasePopulator` y `SpriteAtlasSetupEditor` respetan el arte original de los Friends sin regeneración ni sobrescritura.
- [x] Tests de integración automatizados:
  * `SocialCastIntegrationTest.cs`: 20 suites completas (100% PASS en Unity Batchmode).
  * `PrologueIntegrationTest.cs`: 9 pruebas especializadas que validan `ResolveResumeStep` (4 casos límite), `CanEnterRestaurant` (4 casos de seguridad) y simulación runtime de botones y previews (100% PASS en Unity Batchmode).
  * Total tests automatizados ejecutados en Batchmode: 29/29 PASSED (100%).
- [ ] Validación final de PlayMode E2E interactivo en dispositivo móvil / auditoría externa.

---

## FASE 7.UI — Identidad Visual, Living Main Menu y Sistema de Diseño [~] (EN DESARROLLO)
- [x] **7.UI.A — Diseño y Documentación**:
  * Definición oficial del UI Design System (`UI_DESIGN_SYSTEM.md`), paleta de colores cálida/cozy (Madera, Crema, Pergamino, Verde natural, Naranja cálido).
  * Documentación en `Documento Maestro Word`, `GDD Word`, `ROADMAP.md`, `PROJECT_ALIGNMENT.md`, `TECHNICAL_DECISIONS.md`, `KNOWN_ISSUES.md` y `AI_SESSION_LOG.md`.
  * Centralización de design tokens y estilo visual reutilizable para Fases 7.1, 8, 9 y 10.
- [x] **7.UI.B — Living Main Menu**:
  * Integración de la ilustración oficial de la Villa (`villa_del_chef_main_menu_background.png`) a resolución completa (1670x941 px) como fondo inmersivo persistente sin deformación mediante `AspectRatioFitter` (Cover strategy / EnvelopeParent).
  * Pantalla de bienvenida limpia: el fondo incluye su indicador visual "Toca para comenzar", eliminando texto duplicado y utilizando un botón transparente de pantalla completa compatible con touch y mouse.
  * Remoción segura de la copia ambigua y no referenciada `villa_del_chef_background.png`.
  * Menú principal integrado tipo cartel de madera/pergamino con botones Nueva Partida, Continuar, Opciones, Créditos, Salir (PC).
  * `MainMenuVisualController.cs` desacoplando presentación, animaciones de entrada y transiciones de la lógica de `MainMenuController.cs`.
- [x] **7.UI.C — Ambient Character System**:
  * Spawner configurable de Friends ambientales (`AmbientCharacterSpawner.cs`, `AmbientCharacterActor.cs`) usando trajes casuales (`rnormal` + `movimientos_rnormal`).
  * 4 personajes iniciales generados inmediatamente al frame 1 distribuidos a lo largo de las rutas peatonales para vitalidad instantánea desde el segundo cero.
  * Rutas predefinidas con waypoints (`AmbientPath.cs`, `AmbientWaypoint.cs`) trazadas sobre los adoquines reales de la ilustración oficial (Plaza Boulevard, Cocina Chilena Walk, Fountain Promenade, Market to Plaza).
  * Microhistorias visuales sin diálogos (Walk -> Idle -> Think -> Celebrate) orientadas por vector de movimiento con verificación defensiva de parámetros del Animator (`SafeSetFloat`, `SafeSetBool`, `SafeSetTrigger`).
  * Object pooling liviano (8 actores precalentados) sin allocations en runtime y exclusión mutua de Friends (0 duplicación simultánea de characterID).
  * Aislamiento total de gameplay (0 afectación a SaveData, CustomerManager, WorkerManager o roles activos).
  * Profundidad visual mediante escala basada en Y (0.70 - 1.00) y sorting coherente por coordenada vertical.
- [x] **7.UI.C.1 — Canonical 4x16 Spritesheet Pipeline & Calibración Visual Crítica de Ambientación [CIERRE TÉCNICO COMPLETO]**:
  * Especificación canónica oficial: 1 PNG, 4 columnas x 16 filas = 64 frames (4 frames por fila), fondo transparente, orden visual descendente (top-to-bottom).
  * Normalización geométrica de orden (`CharacterAnimationUtility.cs`): 1º Y descendente (corrección de coordenadas invertidas de textura Unity), 2º X ascendente (izquierda a derecha).
  * Validación dimensional estricta en pipeline (`textureWidth % 4 == 0` y `textureHeight % 16 == 0`); sin cortes aproximados ni celdas fraccionarias.
  * Preservación de arte original: 0 modificaciones a PNG fuente, 0 reemplazos destructivos de `.meta`, GUIDs 100% preservados.
  * Reparación de tamaño visual y Bounding Box estable (`AmbientCharacterActor.cs`): Erradicación del bug de miniaturas/puntos mediante calibración de altura lógica en píxeles (`nearVisualHeight = 125 px`, `farVisualHeight = 85 px`) con clamps duros de seguridad (`75 px` a `140 px`).
  * Estabilidad absoluta sin vibración: Pivot inferior centrado `(0.5, 0)`, tamaño de contenedor fijo calculado una sola vez según el aspect ratio de la celda canónica; 0 llamadas a `SetNativeSize()` en reproducción de animaciones.
  * Eliminación estricta de fallback a preview estático (`AmbientCharacterSpawner.cs`): Personajes sin 64 frames canónicos completos (ej. `juan`) son excluidos formalmente del pool del Main Menu con registro de advertencia única; nunca se muestran figuras estáticas simulando caminar.
  * `CharacterSO.cs` serializa `Sprite[] normalMovementSprites` (64 frames) y provee `GetMovementFrames(AmbientAnimationState)` con acceso a los 4 frames exactos por estado.
  * Animador por software en UI Image (`AmbientSpriteAnimator.cs`): renderiza directamente en `UnityEngine.UI.Image.sprite` a 4 FPS (Idle), 8 FPS (Walk), 5 FPS (Think), 8 FPS (Celebrate) sin allocations en runtime.
  * Memoria direccional en `AmbientCharacterActor.cs`: detención mantiene la última orientación (`WalkLeft` -> `IdleLeft`, `WalkRight` -> `IdleRight`, `WalkUp` -> `IdleUp`, `WalkDown` -> `IdleDown`).
  * Microhistorias Think (fila visual 13 / frames 48-51) y Celebrate (fila visual 16 / frames 60-63) con retorno fluido al Idle de orientación previa.
  * Telemetría visual en pantalla para depuración mediante `debugAmbientCharacters` en `AmbientCharacterSpawner.cs`.
  * Reciclaje en Object Pool: `DeactivateAndReset()` limpia frames, sprites, animadores y estados residuales.
  * Suite ampliada a 23 pruebas automatizadas en `AmbientCharacterSystemTest.cs` (23/23 PASS).
- [x] **7.UI.C.1B — Frame Integrity & Non-Destructive Spritesheet Normalization [CIERRE TÉCNICO COMPLETO]**:
  * Detección y erradicación del bug crítico de cuerpos fragmentados/cortados por desalineación física en spritesheets no divisibles (ej. Amaro 724x2172 = 135.75 px/fila) y márgenes agrupados en el centro (Alex, Andrés Arica).
  * Arquitectura no destructiva: Fuente original en `Assets/_Projet/Art/Characters/Friends/` mantenida como **READ ONLY** (0 modificaciones a PNGs originales, 0 reemplazos de sus .meta).
  * Generación de hojas normalizadas derivadas en `Assets/_Projet/Generated/CharacterSprites/{friend}/movimientos_rnormal_normalized.png` con divisibilidad exacta de enteros (`W % 4 == 0`, `H % 16 == 0`), grid exacto de 4x16 y 64 sprites.
  * Algoritmo de normalización sin reescalado: Proporción acumulada con detección de gutters transparentes para evitar cortes horizontales; colocación de cada sprite en alineación Bottom-Center con padding transparente sin interpolación (0 bilinear, 0 bicubic, 0 distorsión).
  * Importador de textura normalizada: `SpriteMode = Multiple`, `FilterMode = Point`, `Compression = None`, `MipMaps = False`, `AlphaIsTransparency = True`, `Pivot = (0.5, 0)` (Bottom-Center).
  * Actualización de los 18 `CharacterSO` elegibles en `Resources/Characters/` vinculados a sus 64 sprites normalizados de runtime. Juan preservado como ambiguo (0 frames de movimiento).
  * Herramienta visual de auditoría: `CharacterFrameAuditWindow.cs` (`Tools > Villa del Chef > Characters > Audit Normal Movement Frames`) para inspección visual de los 64 frames por estado y generación opcional de Contact Sheets en `Temp/QA_ContactSheets/`.
  * Suite de tests automatizados ampliada a 23 pruebas en `AmbientCharacterSystemTest.cs` (23/23 PASSED).
- [x] **7.UI.C.1D — Per-Character Spritesheet Calibration & Eliminación de Desmembramiento Anatómico [CIERRE TÉCNICO COMPLETO]**:
  * Identificación rigurosa de la causa raíz del error reportado por el propietario: la forzosa asunción de 16 filas universales sobre hojas de 13 filas (Alex 1024x1536) o 10 filas (Andrés Arica 1024x1536) cortaba a los personajes por las piernas ($Y=100$) y metía los zapatos en la fila inferior.
  * Borrado completo de todos los frames mutilados o corruptos de `Assets/_Projet/Generated/CharacterFramesV2/`.
  * Pipeline de calibración individual: ScriptableObject `CharacterSpriteExtractionProfile.cs` por Friend en `Generated/CharacterProfiles/{friend}_sprite_profile.asset`.
  * Extracción celular 2D contorneada con detección de valles entre pies y cabezas: cuerpo humano 100% completo (cabeza, pelo, gorra, torso, brazos, piernas, zapatos, accesorios) y 0 píxeles de frames vecinos.
  * Validación algorítmica de integridad anatómica: comprobación de ausencia de huecos en el centro del cuerpo (`min middle pixels > 5`), certificando **0 frames cortados** en los 1,114 frames generados para los 18 Friends.
  * Respeto estricto a las filas reales: Alex (13 filas, 52 frames), Andrés Arica (10 filas, 40 frames), restantes 16 amigos (16 filas, 64 frames). Juan excluido estrictamente.
  * Separación arquitectónica estricta entre Posición Lógica (`ActorRoot`) y Posición Visual (`VisualRoot` / `CharacterImage`):
    - `ActorRoot` con pivot `(0.5, 0)` representa los pies sobre el suelo y es movido por la ruta de navegación.
    - Cambiar frames del 0 al 63 o modificar `visualOffset` **jamás altera la posición de `ActorRoot`**.
  * Escala visual en runtime guiada por `referenceBodyPixelHeight`, homogeneizando la estatura aparente (~120-125 px en primer plano) sin alterar la posición en el suelo.
  * `CharacterFrameAuditWindow.cs` V2 con modo de frame individual, modo fila de animación (4 frames simultáneos) y contact sheet.
  * Suite de pruebas ampliada a 32 pruebas en `AmbientCharacterSystemTest.cs` (total 61/61 pruebas del proyecto PASSED).
- [x] **7.UI.C.1E — Semantic Character Action Animation System & Main Menu Walk / Idle Only Policy [CIERRE TÉCNICO COMPLETO]**:
  * Creación del sistema semántico oficial `CharacterAnimationResolver` (`CharacterAction`: Idle, Walk, Cook, Think, Pickup, CarryServe, Celebrate; `CharacterDirection`: Down, Up, Left, Right).
  * Erradicación de índices numéricos mágicos en gameplay: toda solicitud de animación se realiza mediante combinaciones semánticas de Acción + Dirección mapeadas a los 4 frames canónicos del contrato de 64 frames.
  * Política estricta para el Living Main Menu (`AmbientAnimationPolicy.WalkIdleOnly`): En `01_MainMenu`, los peatones ambientales ÚNICAMENTE pueden caminar (`Walk`) y detenerse en reposo (`Idle`).
  * Prohibición absoluta de acciones fuera de contexto en portada: `Think`, `Celebrate`, `Cook`, `Pickup`, `CarryServe` y microacciones aleatorias eliminadas del Main Menu. Las acciones quedan intactas en el Resolver para el Gameplay del Restaurante y Clientes.
  * Erradicación de `Random` en selección de acciones visuales: ciclo estricto y orgánico `SPAWN -> WALK -> WAYPOINT -> IDLE (WAIT) -> WALK -> ... -> EXIT -> POOL`.
  * Continuidad de animación sin reinicios bruscos: si el siguiente segmento conserva la misma acción/dirección (ej. `WalkRight` -> `WalkRight`), se preserva el frame y timer actual sin cortes.
  * Retención de última orientación al detenerse (`WalkUp` -> `IdleUp`, `WalkRight` -> `IdleRight`, `WalkDown` -> `IdleDown`, `WalkLeft` -> `IdleLeft`).
  * Máquina de estados ambientales simplificada (`AmbientMovementState`: `Walking`, `Waiting`, `Exiting`) y reseteo exhaustivo en Object Pool (`DeactivateAndReset`).
  * Safety Assert en Editor (`#if UNITY_EDITOR`) que emite `LogError` y sustituye defensivamente por `Idle` ante cualquier intento de solicitar acciones no permitidas en el menú.
  * Suite ampliada a 43 pruebas en `AmbientCharacterSystemTest.cs` (43/43 PASSED).
- [x] **7.UI.D — Rediseño Visual del Prólogo (`03_Prologue`) [CIERRE TÉCNICO COMPLETO]**:
  * Continuidad visual absoluta: Mismo fondo oficial de la Villa (`villa_del_chef_main_menu_background.png`) persistente en `03_Prologue.unity` con `AspectRatioFitter` (Cover).
  * `AtmosphericOverlay` semitransparente con `ColorOverlayDark` (#120904, alpha 0.42) para contraste y legibilidad impecable sin ocultar la Villa.
  * `TransitionOverlay` para transiciones suaves fade-in y fade-out entre menús y entrada al restaurante.
  * Rediseño temático cálido en los 5 paneles (Step1 Nombre, Step2 Selector de Personaje, Step3 Confirmación, Step4 Uniformes, Step5 Narrativa de bienvenida) con tarjetas de madera y pergamino (`UIDesignTheme`).
  * `PrologueVisualController.cs` gestionando transiciones suaves entre pasos (`AnimatePanelOpen`: alpha 0->1, scale 0.96->1 en 0.20s) suscrito a `PrologueController.OnStepChanged`.
  * Preservación estricta de lógica existente: 100% de éxito en las 9 pruebas de `PrologueIntegrationTest.cs` (`ResolveResumeStep`, `CanEnterRestaurant`, validación de trajes completos y exclusión de Andrés Arica `ChefWhite` incompleto).
- [x] **7.UI.C.1F — Locomotion Cycle Integrity & Continuous Transit Locomotion [CIERRE TÉCNICO COMPLETO]**:
  * Identificación y erradicación de la causa raíz de la marcha "a impulsos": el bucle `FollowPathRoutine` pausaba aleatoriamente e insertaba un estado `Idle` en cada waypoint técnico, reseteando la animación al frame 0.
  * Nueva distinción semántica: `AmbientWaypointType.Transit` (modifica trayectoria sin detenerse, sin cambiar a Idle, sin reiniciar frame ni velocidad) vs `AmbientWaypointType.Stop` (detención intencional, cambio a Idle, espera de duración configurada y reanudación fluida de marcha).
  * Continuidad de zancada (`AmbientSpriteAnimator.cs`): preservación del índice de frame `currentFrameIndex % 4` y timer fraccionario al transitar giros de misma o distinta orientación sin cortes bruscos.
  * Auditoría rigurosa de ciclos Walk de los 18 Friends elegibles: 0 frames estáticos repetidos (`STATIC_WALK_CYCLE` A-A-A-A), 4 direcciones cardinales completas con 4 sprites válidos cada una.
  * Endurecimiento del contrato canónico oficial (Sección 52): `CharacterSO.HasCanonicalMovementSprites` exige estrictamente 64 frames no nulos. Hojas con 32 frames ya no son canónicas. Personajes con layouts celulares personalizados (Alex con 52 frames, Andrés con 40 frames) mantienen su elegibilidad mediante `IsAmbientEligible`.
  * Homogeneidad cinemática: velocidad humana natural asignada una sola vez al iniciar la ruta (45–55 Canvas units/s con variación individual 0.95x–1.05x), sin saltos de velocidad entre segmentos.
- [x] **7.UI.C.2 — Pedestrian Choreography, Curated Paths & Visual Perspective Hardening [CIERRE TÉCNICO COMPLETO]**:
  * Erradicación total de peatones atravesando la fuente: creación de `AmbientObstacleZone` con comprobación geométrica determinista (`IntersectsSegment` y `ContainsPoint`).
  * Zonas de exclusión formalizadas: Fuente Central (`Rect(-340, -425, 680, 435)`), Kiosco Cocina Chilena (`Rect(-960, -240, 410, 480)`) y Puesto de Mercado (`Rect(550, -240, 410, 460)`).
  * 4 rutas peatonales curadas deterministas (`Front_Promenade_LtoR`, `Front_Promenade_RtoL`, `Cocina_Chilena_To_Plaza`, `Market_To_Plaza`) con 0 intersecciones contra obstáculos sólidos.
  * Control de aforo y espaciado: `maxConcurrentActors` por ruta (1–2) y verificación de distancia mínima de spawn (120 unidades de Canvas) para evitar solapamientos.
  * Perspectiva y escalado de profundidad continuo: actualización frame a frame según coordenada Y (`nearVisualHeight = 125 px` en `Y = -450`, `farVisualHeight = 85 px` en `Y = -120`, Near/Far ratio = 0.68) garantizando estricta monotonía visual sin saltos por cambio de frame.
  * Ordenamiento de capas (Y-Sorting) en tiempo real en `AmbientCharacterSpawner.LateUpdate`: los peatones más cercanos en primer plano renderizan siempre sobre los más lejanos.
  * Herramienta del editor `AmbientRouteAuditTool.cs` (`Tools > Villa del Chef > Main Menu > Audit Ambient Routes`) y visualización de gizmos en escena (rutas en cian, tránsitos en verde, paradas en amarillo y obstáculos en rojo).
- [~] **7.UI.E — Responsive & Mobile Safe Area**:
  * Controlador `SafeAreaController.cs` / `SafeAreaFitter.cs` protegiendo elementos interactivos contra notches, barras de navegación y esquinas curvas.
  * Adaptabilidad fluida a resoluciones 16:9, 18:9, 19.5:9, 20:9 y ventana PC (CanvasScaler 1920x1080 match 0.5, Cover mode en background).
- [~] **7.UI.F — Visual QA & Criterios de Aceptación (Auditoría de Corrección)**:
  * Validación C# (0 errores, 0 warnings en `Assembly-CSharp` y `Assembly-CSharp-Editor`).
  * Estado de tests automatizados tras auditoría obligatoria (HEAD post-cec42c1):
    - `AmbientCharacterSystemTest`: 53/59 PASSED (Tests 44 al 59 100% operativos; correcciones de elegibilidad en `SetAction`, identidad direccional sin fallback a `Down`, política OneShot en `CarryServe`, aforo por ruta y test de idempotencia real incluidos).
    - `SocialCastIntegrationTest`: 20/20 PASSED.
    - `PrologueIntegrationTest`: 9/9 PASSED.
  * QA visual interactivo en Game View / Video: `PENDING_OWNER_VISUAL_QA` (no marcado como PASS hasta revisión y confirmación expresa del propietario).

---

## FASE 7.1 — Customer Parties & Mesas por Grupo [IMPLEMENTADO]
- [x] Implementación de `CustomerPartyController` y gestión de grupos (1, 2, 3, 4 comensales) con pooling limpio (`OnReturnToPool`).
- [x] Mesas por capacidad física y asignación dinámica (`Table.maxDinersCapacity`, detección de sillas contiguas).
- [x] Exclusión de comensales ajenos en mesa ocupada o reservada por grupo.
- [x] Pedidos individuales por asiento (`DinerOrderInfo`) y servicio coordinado por `WorkerController`.
- [x] Cobro, XP y limpieza integrada al retirarse el grupo.

---

## FASE 7.2 — Reparación Integral de Auditoría (F01–F28) [IMPLEMENTADO]
- [x] F01: Aislamiento del singleton `SaveManager` en GameObject dedicado `SaveManager_Persistent`.
- [x] F02: Fallback controlado para pooling de clientes nulo sin excepciones de spawn.
- [x] F03: Sangría YAML estandarizada (2 espacios) en CharacterSO de Friends.
- [x] F04: Captura y restauración completa del layout de mobiliario en `BuildManager` con `PlacedFurnitureData`.
- [x] F05: Entrega transaccional de mobiliario comprado en comerciantes a `BuildManager.SelectFurnitureToBuild`.
- [x] F06: Fábrica funcional de mobiliario con colliders y componentes especializados en `BuildManager`.
- [x] F07: Supresión de corrutina individual en comensales de grupo para evitar carreras.
- [x] F08: Pedidos por asiento en `Table.cs` y entrega exacta al comensal destinatario por el camarero.
- [x] F09: Completadas las 6 recetas de crafting vacías con ingredientes, estaciones, iconos y balance.
- [x] F10: Transición atómica de `CropPlot` a `Empty` antes de emitir evento de cosecha.
- [x] F11: Recalibración de origen local en `FoodMotionAnimator` al cambiar de padre.
- [x] F12: Separación de componentes especializados (`MicrowaveStation`, `ColdStorageStation`, `WashStation`) e incorporación de freidora en layout.
- [x] F13: Persistencia de estaciones de cocina (`CookingStationSaveEntry`) y platos en mostrador (`ReadyDishSaveEntry`).
- [x] F14: Reemplazo atómico con validación de JSON en `SaveManager` (`.tmp` -> `.bak` -> `.json`).
- [x] F15: Desvinculación y auto-detección sincronizada de sillas y mesas al moverlas en `BuildManager`.
- [x] F16: Ruta vacía (`start == end`) tratada como llegada inmediata exitosa en `GridPathfinding`.
- [x] F17: Búsqueda exhaustiva entre todos los vecinos transitables del perímetro si el destino está bloqueado.
- [x] F18: Rotación por clic derecho consumida exactamente una vez sin duplicación en `TouchInputManager`.
- [x] F19: Limpieza manual directa en `Table.Interact()` coordinada con reservas del camarero.
- [x] F20: Registro de ocupación de tiendas estáticas en la grilla (`GridManager.SetOccupancy`).
- [x] F21: Verificación de espacio libre en mostrador antes de recalentar platos conservados.
- [x] F22: Sincronización autoritativa de frescura en `SaveManager.SaveGame` mediante `PreservationManager.SyncToSave`.
- [x] F23: Limpieza total de estado de grupo (`isPartyMember`, `partyController`) al devolver al pool.
- [x] F24: Restricción y feedback visual de `unlockLevel` en `BuildUI` y `BuildManager`.
- [x] F25: Autosave periódico configurable (60s) con bandera `isSaveDirty`.
- [x] F26: Estandarización de `CURRENT_SAVE_VERSION = 4` y alineación de documentación.
- [x] F27: Verificación de referencias de clips de Andrea contra `movimientos_rnormal_normalized.png.meta` (64 frames íntegros).
- [x] F28: Contrato Point/PPU 16 uniforme en hojas Friends verificado.

---

## FASE 8 — Catálogo Gastronómico, Dominio de Recetas y Milagros [COMPLETO Y VERIFICADO]
- [x] Catálogo de 50 recetas chilenas por categorías (sándwiches, olla, horno, parrilla, costa, postres, estación fría) en `Resources/Recipes/`.
- [x] Sistema de dominio de recetas por repetición (`RecipeMastery` en `SaveData.cs`, `RecipeManager.cs` y `GameEvents.cs`) con estrellas 1-3 y bonos de propina/oro.
- [x] Comerciante de recetas especiales y regionales integrado en `VendorController.cs`.
- [x] Sistema de Milagros del Chef (`MiraclesManager.cs` - Enfoque, Manos Rápidas, Tiempo Lento, Servicio Impecable) sin energía ni monedas premium.
  > **Corrección 2026-10-20:** `MiraclesManager.cs` no existe en el repositorio (0 coincidencias en código o assets: `*.cs`, `*.asset`, `*.prefab`, `*.unity`). Milagros está `NO IMPLEMENTADO`; ver `VDC-MIRACLES-001` (`POR_TOMAR`) y el addendum.

---


---

## FASE 8.1 — Sistema Canónico de Maestría Culinaria de 5 Estrellas y Progresión Integrada [COMPLETO Y VERIFICADO]
- [x] Arquitectura de 5 estrellas canónicas administrada por `RecipeMasteryManager.cs` con umbrales acumulados `[0, 3, 8, 15, 25, 40]`.
- [x] Bonificaciones acumulativas exactas verificadas: 1★ (+5% oro/XP), 2★ (-5% tiempo de cocción), 3★ (+1 porción extra con validación de espacio libre en `DeliveryCounter`), 4★ (+10% propina y +1 reputación extra), 5★ (Insignia Dorada de Maestro).
- [x] Acreditación estricta al cobrar pedido en mesa (`CustomerController.State.Paying`) con deduplicación por tokens atómicos (`servingTransactionTokens`).
- [x] Prerrequisitos de maestría cruzada en `RecipeSO` y `RecipeManager.CanUnlockRecipe` (la subida de nivel nunca omite condiciones culinarias).
- [x] Expansión territorial vinculada a estrellas permanentes acumulativas en `ExpansionSO` y `ExpansionManager` (estrellas nunca se consumen ni descuentan).
- [x] Misiones de maestría en `QuestSO` y `QuestManager` (`MasterRecipe`, `ReachTotalMasteryStars`, `ReachRecipeStars`).
- [x] Persistencia y migración de guardado a `saveVersion = 5` en `SaveData.cs` y `SaveManager.cs`.
  > **Corrección 2026-10-20:** la versión vigente es `SaveManager.CURRENT_SAVE_VERSION = 11`; `SaveData.saveVersion` inicia en 8. El 5 es histórico.
- [x] Interfaz gráfica de maestría: estrellas en `CookStationUI`, catálogo en `RecipeMasteryUI` y botón en `HUDController`.
- [x] Suite de QA determinista `QAMasteryProgressionSuite.cs` (33/33 APROBADAS) y regresión `QAValidationSuiteR01R13` (59/59 APROBADAS).
- [x] Actualización de documentos oficiales `Villa_del_Chef_GDD.docx` y `Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1.docx`.

## FASE 9 — Reloj del Restaurante, Franjas Horarias y Eventos Estacionales [COMPLETO Y VERIFICADO]
> **Corrección 2026-10-20:** `WorldClockManager` y las 7 franjas existen, pero **no** hay calendario, feriados ni eventos estacionales implementados (`VDC-SEASONS-001` `POR_TOMAR`). El título de la fase mezcla alcance implementado y no implementado; ver addendum.
- [x] `WorldClockManager.cs` con las 7 franjas del GDD: Madrugada, Desayuno, Prealmuerzo, Almuerzo, Once, Cena, Noche.
- [x] Modificadores dinámicos de demanda, afluencia (0.3x a 1.5x) integrados en el spawn de clientes en `CustomerManager.cs`.
- [x] Menú del día especial con 1 a 3 recetas destacadas y bonificación en oro/reputación.
- [x] Sistema de ciclo de compost orgánico y aceleración de cultivos (`CropPlot.cs` y `FarmingManager.cs`).
- [x] Sistema de música ambiental interna y diseño acústico persistente en `AudioManager.cs`.

---

## FASE 10 — Multijugador & Funciones Sociales [FUTURO / ESPECIFICACIÓN TÉCNICA]
> **Nota 2026-10-20:** alcance poslanzamiento, `DESCARTADA_DE_1_0` en el backlog. No bloquea 1.0.
- [ ] Modelo de autoridad de red y arquitectura de sincronización.
- [ ] Modos cooperativo, visitas de restaurantes, Chef VS Chef (competencia normalizada de 3 min) e intercambio de recetas.



---

## Corte 2026-11-05 — Consolidación Release 1.0 (Fase 0 y Fase 1 Certificadas)

> **Autoridad de registro:** Dirección Técnica y QA (Antigravity).  
> **Evidencia:** Reports/EditModeTestResults.xml, Reports/RealHundredServicesReport.json, Builds/Windows/VillaDelChef_Release/VillaDelChef.exe.

### Evidencia empírica observada:
- **Compilación C#**: 0 errores y 0 advertencias en Assembly-CSharp.csproj y Assembly-CSharp-Editor.csproj.
- **Suite EditMode**: 640/643 pruebas aprobadas (0 falladas, 3 skipped por hardware de audio en batchmode).
- **Core Jugable (100 Servicios)**: 100/100 ciclos continuos aprobados (0 cobros dobles, 0 reservas huérfanas, 0 fugas de mesas).
- **Persistencia**: Aislamiento batchmode certificado en SaveManager.cs. Cero sobreescritura de partidas reales del usuario.
- **Milagros**: Implementados MiracleManager.cs, MiracleSO.cs y auras de personajes; pruebas focales 13/13 PASS.
- **Empaquetado**: Windows Standalone Release 1.0 generado exitosamente con las 6 escenas canónicas habilitadas.
- [x] **VIC-AUDIT**: Automatización periódica permanente configurada en `~/.gemini/config/sidecars/vic-audit-villa-del-chef/sidecar.json` para ejecutar ciclos cada 2 horas de auditoría, desarrollo con evidencia y certificación hacia Villa del Chef 1.0.
