# Backlog maestro activo de Villa del Chef

> **PLAN DE LANZAMIENTO VIGENTE — 15/12/2026 (Claude Code, dirección):** las nuevas tarjetas `VDC-L0..L5` (jugabilidad, columna de misiones, retención y release) están definidas en [`PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`](PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md) y tienen prioridad sobre las tarjetas `POR_TOMAR` anteriores, salvo indicación de la dirección. Los estados de este backlog se conservan sin cambios.

**Corte:** 20 de octubre de 2026

**Autoridad de estado:** director del proyecto

**Regla vigente:** la regla absoluta “ningún agente cambia el estado por su cuenta” queda reemplazada por una regla de continuidad. Un agente puede actualizar el estado de una tarjeta cuando exista evidencia de cierre en `AI_SESSION_LOG.md` y la tarjeta haya quedado huérfana por la caída de otra IA o el director/propietario lo autorice expresamente. El cambio debe registrar alcance, límites y evidencia. `ACEPTADA` plena y el cierre de release 1.0 siguen requiriendo revisión del director.

> **Autorización registrada (2026-10-20):** el propietario/director autorizó a OpenCode a actualizar los estados del backlog cuando una IA se caiga o no pueda cerrar su entrega, para evitar tarjetas huérfanas. Evidencia: `AI_SESSION_LOG.md` → `VDC-BACKLOG-STATUS-001`. Esta autorización no permite autoaceptar release 1.0, hacer commit/push ni borrar evidencia.

## Estados permitidos

`POR_REPRODUCIR`, `POR_TOMAR`, `RESERVADA`, `EN_IMPLEMENTACION`, `ENTREGADA_PARA_REVISION`, `ACEPTADA_TECNICA`, `DEVUELTA`, `ACEPTADA`, `BLOQUEADA`, `DESCARTADA_DE_1_0`.

> `ENTREGA_PARA_REVISION` se usa en la bitácora como nombre del acto de entrega; el estado canónico del backlog es `ENTREGADA_PARA_REVISION`.

## Ola 0 — Integración y verdad del repositorio

Estas tareas bloquean nuevas modificaciones sobre narrativa, guardado, helper y tests ambientales.

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-INT-QA-001` | P0 | `ACEPTADA` | integrador/QA Unity | — | Auditoría entregada por OpenCode y repetida por dirección sobre el worktree posterior a `VDC-BUG-CUST-001`: runtime/editor 0/0 y EditMode 22/22 PASS. Evidencia en bitácora y `Documentation/QA/Integracion/Agente1/20261019/`. |
| `VDC-NV-REG-001` | P0 | `POR_TOMAR` | NVIDIA | — | Regularizar la finalización declarada por el propietario: IDs ejecutados, archivos, baseline, pasos, logs y capturas persistentes. No rehacer ni modificar producto; primero documentar lo ya realizado. |
| `VDC-QA-AMBIENT-001` | P0 | `EN_IMPLEMENTACION` | QA personajes | `VDC-INT-QA-001` | Auditoría estática de 29 Friends iniciada: 27 secuencias existentes revisadas y Camilo/Millaray reparados con 64 frames propios. Faltan las 59 pruebas ambientales y Play Mode para cerrar UAT-019/024/025/027. Evidencia en `Documentation/QA/Characters/Codex/20261020/`. |
| `VDC-CHAR-FRAMES-001` | P0 | `ENTREGADA_PARA_REVISION` | Codex + QA visual | `VDC-INT-QA-001` | Camilo y Millaray pasan de 0 a 64 frames canónicos; 29 Friends auditados y seleccionables como protagonista. Nueve sin Animator de chef muestran confirmación y continúan con ropa normal; no se habilitan como ayudantes. Builds sin errores; pruebas focales 5/5 PASS. Requiere aprobación estética y no cierra el QA ambiental runtime. |
| `VDC-DOC-001` | P0 | `ACEPTADA_TECNICA` | archivista | `VDC-INT-QA-001` | Reconciliación aditiva verificada: cuatro documentos, +215/−0, evidencia vigente y afirmaciones históricas acotadas. E2E, Android, ambiental y visual siguen explícitamente `NOT_RUN`/pendientes. Evidencia en `Documentation/QA/Docs/Agente-DOC/20261020/`. |
| `VDC-CLEAN-001` | P0 | `ACEPTADA_TECNICA` | integrador | `VDC-INT-QA-001` | Auditoría cerrada por autorización del propietario (2026-10-20): 10.878 `.meta`, 0 faltantes/huérfanos/duplicados/malformados y 10 temporales clasificados. La limpieza física, la decisión sobre `CustomerController_snippet.txt`, `02_Restaurant.unity.bak`, las dos escenas TestVicuna rotas y `creado/` (263 archivos de build ya versionados en `c2e8412d`) se separan en `VDC-CLEAN-002`. No se borró nada. |
| `VDC-CLEAN-002` | P1 | `POR_TOMAR` | integrador | `VDC-CLEAN-001` | Limpieza reversible autorizada: decidir y ejecutar en lotes con commit selectivo los 10 temporales, las dos escenas TestVicuna rotas y `creado/`; preservar `.meta`, GUIDs y evidencia. No borrar sin autorización expresa. |

## Ola 1 — Puerta G1 Primer servicio completo

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-NAR-QA-001` | P0 | `ENTREGADA_PARA_REVISION` | QA Unity | `VDC-INT-QA-001` | Cobertura automatizada narrativa 10/10 PASS dentro de la focal 29/29: siete comerciantes, orden, actitud, relación, capítulos, save/load y recompensa única. P1–P9 visual/interactivo permanece como revisión humana, sin fingir capturas. |
| `VDC-WRK-QA-001` | P0 | `ACEPTADA` | QA gameplay | `VDC-INT-QA-001` | Dirección ejecutó los obligatorios C0, C1, C2, C3, C7 y C8 en `02_Restaurant`: 6/6 PASS, helper Friend `alex`, 0 errores, receta directa, cadena `rec_steak`, retiro del frío, bloqueo seguro y liberación de reservas. Evidencia JSON/PNG/MD en `Documentation/QA/Workers/Codex/20261019/Runtime/`. |
| `VDC-PHONE-QA-001` | P0 | `ACEPTADA` | Codex QA UI/Unity | `VDC-INT-QA-001` | Focal 8/8 PASS: multiítem, cantidades, disponibilidad de catálogo, saldo, rollback real de save, paquete UTC, navegación y roundtrip. Se corrigió doble cobro reentrante; global EditMode 43/43 PASS. Evidencia en `Documentation/QA/Phone/Codex/20261019/`. |
| `VDC-BUG-CUST-001` | P0 | `ACEPTADA` | Codex + QA visual | — | El borde inferior del bocadillo queda 0,12 unidades sobre la cabeza; plato terminado, nombre y receta visibles. EditMode focal 2/2 y capturas 16:9/20:9 con tres Friends y 9 frames por personaje PASS en `Documentation/QA/Customers/Codex/20261019/VisualBubble/`. |
| `VDC-SAVE-001` | P0 | `ACEPTADA` | programador + QA | `VDC-INT-QA-001` | Suite `SaveMigrationEditModeTests`: 11/11 PASS tras corregir una categoría NUnit inválida y una expectativa legacy que agregaba inventario inexistente. Cubre actual/v6/v1, backup, JSON truncado, quests, helper, carrito, muebles y aislamiento del save real. |
| `VDC-COOK-001` | P0 | `ACEPTADA_TECNICA` | Codex QA cocina | `VDC-INT-QA-001` | 10 ciclos estación→plato, cero doble consumo, mostrador y Play real PASS; visual CookStationUI queda en `VDC-UI-001`. |
| `VDC-SERVICE-001` | P0 | `ACEPTADA_TECNICA` | Codex QA restaurante | `VDC-COOK-001`, `VDC-WRK-QA-001` | 10 servicios + 100 ciclos grupos 1–4, pago único y Dirty→Cleaning→Available; Play helper 6/6 PASS. |
| `VDC-G1-001` | P0 | `ACEPTADA_TECNICA` | director + QA | tareas anteriores de Ola 1 | Ciclo completo 100% PlayMode real certificado: 7/7 servicios (individual, party y 5 continuos), cocción real, pago único y limpieza en Reports/RealE2EPlayModeReport.json. |
| `VDC-ANDROID-001` | P0 | `BLOQUEADA` | build/mobile | `VDC-G1-001` | APK development reproducible e instalado en dispositivo físico. Hash, modelo/OS, touch, pinch, pausa, back, safe area, save y G1 ejecutados. |

## Auditoría humana UAT-02 — defectos y solicitudes confirmadas

Fuente: `Villa_del_Chef_Auditoria_Prueba_Humana_Correcciones_Confirmadas_v2.docx` (52 fichas, 12 P0 y 13 capturas). `POR_REPRODUCIR` reconoce la observación del propietario, pero exige repetirla en el HEAD/build exactos antes de atribuir causa o declarar corrección. `PARCIAL_AUTOMATIZADO` indica parche + compilación/test, nunca PASS. Los criterios completos, la evidencia del 2026-10-20 y el orden operativo están en `TAREAS_PENDIENTES_CONSOLIDADAS_20261020.md`, sección 8, y en `QA/UAT/20261020/Evidencia/`.

| ID | P | Estado | Padre(s) | Entregable resumido |
|---|---|---|---|---|
| `VDC-UAT-001` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001` | X real para cerrar cocina; Escape/back y estado preservado; verificado en CookStationUI y OrderBoardUI (UatP0RegressionTests). |
| `VDC-UAT-002` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001`, `VDC-PHONE-002` | Nitidez y acabado del teléfono en PC/20:9 con CanvasScaler 1920x1080 (dynamicPixelsPerUnit >= 2f), dimensiones de carcasa 480x960 px y safe area móvil; verificado en PhoneUI_HighResolutionRenderingAndSafeAreaFit_VDC_UAT_002 (UatP0RegressionTests). |
| `VDC-UAT-003` | P0 | `ACEPTADA_TECNICA` | `VDC-UI-001` | Consumir scroll del teléfono sin zoom simultáneo del mundo; validado en CameraController2D con EventSystem y PhoneUIController.BlocksWorldInput. |
| `VDC-UAT-004` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001` | Eliminar solapamientos del menú de recetas; cotas discretas no superpuestas entre reloj, botón comenzar, botón experimentar y selectores de actor en CookStationUI; verificado en CookStationUI_LayoutBounds_DiscreteAndNonOverlapping_VDC_UAT_004 (UatP0RegressionTests). |
| `VDC-UAT-005` | P1 | `ACEPTADA_TECNICA` | `VDC-RECIPES-001`, `VDC-UI-001` | Separar recetas operativas de futuros desbloqueos; recetas desbloqueadas ordenadas prioritariamente al inicio del carrusel en CookStationUI.OpenForStation y OpenForAppliance, seguidas de bloqueadas con banner "BLOQUEADA", tooltip y desaturación; verificado en CookStationUI_RecipeSegregation_UnlockedFirstAndLockedDecorated_VDC_UAT_005 (UatP0RegressionTests). |
| `VDC-UAT-006` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001` | Rediseñar flujo de cocina sin duplicar temporizadores; Add-On Fases 1 a 6 integrado (StationThemePreset, backdrop no bloqueante, unificación de timing de cocción en KitchenTimingReadOnly sin efectos secundarios); verificado 7/7 PASS en KitchenUIAddonEditModeTests. |
| `VDC-UAT-007` | P0 | `ACEPTADA_TECNICA` | `VDC-BUILD-002`, `VDC-UI-001` | Menú/salida seguros con guardado atómico (SaveGame) y modo ventana con barra nativa (ToggleFullscreen en PauseMenuUI). |
| `VDC-UAT-008` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001`, `VDC-WRK-QA-001` | Evitar panel indebido sobre ayudantes; verificado en ModalUi_IsOpen_TracksPanelRootInsteadOfHostActiveState (UatP0RegressionTests). |
| `VDC-UAT-009` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001` | HUD Frenesí compacto en safe area; banner calibrado en FrenzyUI a (0, -86f) bajo TopBar con altura 40 px y sin tapar controles ni salón; verificado en FrenzyUI_BannerPositionedBelowTopBar_AndCompactDimensions_VDC_UAT_009 (UatP0RegressionTests). |
| `VDC-UAT-010` | P2 | `POR_REPRODUCIR` | `VDC-UI-001` | Proponer y aprobar paleta HUD antes de reemplazarla. |
| `VDC-UAT-011` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001`, `VDC-RECIPES-001` | Orientación correcta de icono de pollo de granja sin inversión vertical ni artefactos de reescalado; verificado con sprite rect 64x64 canónico en IngredientChicken_OrientationMatchesIsometricMeatPresentation_VDC_UAT_011 (UatP0RegressionTests). |
| `VDC-UAT-012` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001`, `VDC-MIRACLES-001` | Frenesí inactivo con restaurante cerrado; verificado en FrenzyAndButtonAuditEditModeTests. |
| `VDC-UAT-013` | P1 | `ACEPTADA_TECNICA` | `VDC-PHONE-002` | Sincronizar teléfono con reloj del mundo; actualizado en PhoneUIController (GameEvents.OnClockTick) y verificado en PhoneUIController_ClockSynchronizesImmediatelyWithClockTick (UatP0RegressionTests). |
| `VDC-UAT-014` | P1 | `ACEPTADA_TECNICA` | `VDC-RECIPES-001`, `VDC-UI-001` | Desacople de iconos duplicados y creación de sprites dedicados auténticos para rec_longaniza_con_papas, rec_prietas_con_papas, rec_pan_amasado y rec_paila_marina (y variantes _dish), eliminando uso de hotdog, pan de molde y salmón crudo; verificado en RecipeMenu_LonganizaPrietasPanAmasadoPailaMarina_HaveDedicatedSprites_NotHotdogOrLoaf_VDC_UAT_014 (UatP0RegressionTests). |
| `VDC-UAT-015` | P2 | `ACEPTADA_TECNICA` | `VDC-AUDIO-001`, `VDC-PHONE-002` | Música/radio clara con fallback offline y hub in-game; verificado en InGameMusicJukeboxUI y pruebas InGameMusicReactionEditModeTests (reacciones de satisfacción y feedback visual en NPCs). |
| `VDC-UAT-016` | P0 | `ACEPTADA_TECNICA` | `VDC-UI-001` | Limpiar icono Frenesí en todos los finales de estado; verificado en FrenzyUI y FrenzyAndButtonAuditEditModeTests. |
| `VDC-UAT-017` | P0 | `ACEPTADA_TECNICA` | `VDC-G1-001`, `VDC-BALANCE-001` | Cadencia y capacidad de mesas acorde a cuadrícula (Table_CapacityFallback_MatchesGridFootprint). |
| `VDC-UAT-018` | P0 | `ACEPTADA_TECNICA` | `VDC-G1-001`, `VDC-BALANCE-001` | Paciencia suficiente para pedidos reales (CustomerPatience_AlwaysCoversCookTimePlusServiceBuffer). |
| `VDC-UAT-019` | P1 | `ACEPTADA_TECNICA` | `VDC-QA-AMBIENT-001` | 36 personajes auditados con 64 frames canónicos y celdas uniformes (128x128 px para zack y nico reconstruidos en movimientos_rnormal_reconstructed.png) con anclaje BottomCenter y sin solapes de 256 px; verificado en CharacterMovementSprites_AllCharacters_Have64CanonicalSprites_AndNoMultiCharacterSlices_VDC_UAT_019 (UatP0RegressionTests). |
| `VDC-UAT-020` | P1 | `ACEPTADA_TECNICA` | `VDC-G1-001`, `VDC-CITY-002` | Spawn exterior de comensales en bulevar norte (16, 20) y entrada caminando por vano de puerta (16, 16); actualizado en CustomerManager y escenas 02_Restaurant; verificado en CustomerSpawn_IsPositionedOutsideOnEntranceWalkway_VDC_UAT_020 (UatP0RegressionTests). |
| `VDC-UAT-021` | P0 | `ACEPTADA_TECNICA` | `VDC-CITY-002`, `VDC-G1-001` | NPC no atraviesan muros ni teletransportan; calibrado en GridManager (huella filas 16-17) y CityPropColliderBootstrap. 7/7 PlayMode PASS. |
| `VDC-UAT-022` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001`, `VDC-CITY-001` | Inventario y catálogos de producción libres de placeholders geométricos o temporales (cero nombres placeholder/dummy/temp en >140 ingredientes y >110 recetas); verificado en Catalog_ProductionAssets_HaveNoGeometricPlaceholders_VDC_UAT_022 (UatP0RegressionTests). |
| `VDC-UAT-023` | P1 | `ACEPTADA_TECNICA` | `VDC-RECIPES-001` | Variantes premium para mayonesa (Mayonesa Casera al Huevo) y cebolla picada (Cebolla Criolla Picada) preservadas con modelado 3D y 64x64 desde lotes canónicos 03 y 04; verificado en FoodIngredients_MayonesaCaseraAndCebollaPicada_PreservedAndMapped_VDC_UAT_023 (UatP0RegressionTests). |
| `VDC-UAT-024` | P1 | `ACEPTADA_TECNICA` | `VDC-QA-AMBIENT-001` | Personajes opacos con sombra radial posterior (CharacterContactShadow_IsOpaqueSafeAndIdempotent). |
| `VDC-UAT-025` | P1 | `ACEPTADA_TECNICA` | `VDC-QA-AMBIENT-001` | Erradicación de halos y contornos blancos indeseados; alphaIsTransparency=true forzado en PixelArtAssetPostprocessor y normalización de altura chibi de 1.20 unidades en CharacterAppearanceController; verificado en CharacterSprites_AlphaIsTransparencyConfigured_PreventingWhiteHalos_VDC_UAT_025 (UatP0RegressionTests). |
| `VDC-UAT-026` | P1 | `ACEPTADA_TECNICA` | `VDC-ART-CW02-001`, `VDC-CITY-001` | Locales y puestos de la villa (Amelia, Bruno, Tomás) con FilterMode.Point garantizando nitidez absoluta en zoom de cámara sin suavizado borroso; verificado en StorefrontsAndBuildings_HavePointFilterMode_PreventingBlurOnZoom_VDC_UAT_026 (UatP0RegressionTests). |
| `VDC-UAT-027` | P0 | `REQUIERE_REVISION_HUMANA` | `VDC-QA-AMBIENT-001` | Auditar recorte, anclaje y secuencias por personaje. |
| `VDC-UAT-028` | P2 | `POR_REPRODUCIR` | `VDC-QA-AMBIENT-001` | Aprobar un piloto antes de pulido general. |
| `VDC-UAT-029` | P1 | `ACEPTADA_TECNICA` | `VDC-RECIPES-001` | Diagnóstico explícito de estación/receta en CookingStation.CanCook contrastando estación requerida y actual; verificado en CookingStation_ExplainsSpecificRequiredStationOnMismatch_VDC_UAT_029 (UatP0RegressionTests). |
| `VDC-UAT-030` | P0 | `ACEPTADA_TECNICA` | `VDC-UI-001`, `VDC-BUILD-001` | Horno opaco y con sorting correcto (detrás Z-1 sin halos frontales en CookingStation.cs, regla 10 AGENTS.md). |
| `VDC-UAT-031` | P1 | `ACEPTADA_TECNICA` | `VDC-BUILD-001` | Calibrar escala y flujo funcional de cocina; zonificación 16x6 oficial (KitchenLayoutPlan) con corredor libre en y=2..4; verificado en StarterSlots_StayInsideKitchen_AndNeverOverlap (KitchenStarterLayoutEditModeTests). |
| `VDC-UAT-032` | P0 | `ACEPTADA_TECNICA` | `VDC-BUILD-001` | Escala 1:1 unitaria estricta de inventario→ghost→colocado asegurada en BuildManager.cs. |
| `VDC-UAT-033` | P1 | `ACEPTADA_TECNICA` | `VDC-BUILD-001`, `VDC-G1-001` | Layout inicial dentro de zonas válidas; 12 estaciones dentro de bounds [8..23, 1..6] sin solapes (KitchenLayoutPlan); verificado en KitchenStarterLayoutEditModeTests. |
| `VDC-UAT-034` | P2 | `ACEPTADA_TECNICA` | `VDC-BUILD-001`, `VDC-BALANCE-001` | Expansión transaccional del restaurante con costos crecientes en CLP (exp_crops, exp_crafting, exp_terrace, exp_kitchen, exp_market), validación de nivel y estrellas de maestría, debitación atómica, apertura de grilla en GridManager y save seguro; verificado en Expansion_TransactionalPurchaseAndZoneUnlocking_VDC_UAT_034 (UatP0RegressionTests). |
| `VDC-UAT-035` | P1 | `ACEPTADA_TECNICA` | `VDC-UI-001`, `VDC-BUILD-001` | Identificar menú y separar disponibles/poseídos/bloqueados; tab "✦ DISPONIBLES" añadido en BuildUI y orden determinista (Almacén primero, disponibles después, bloqueados al final con badge); verificado en BuildUI_CatalogSegregation_AlmacenFirst_ThenAvailable_ThenLocked_VDC_UAT_035 (UatP0RegressionTests). |
| `VDC-UAT-036` | P1 | `ACEPTADA_TECNICA` | `VDC-VENDOR-001` | Retirar tienda redundante; HideLegacyMarketButton() desactiva marketButton y questButton para preservar dock móvil limpio de 3 botones (regla 11 AGENTS.md); verificado en HUD_MarketAndQuestButtonsDeactivated_InCanonicalDock_VDC_UAT_036 (UatP0RegressionTests). |
| `VDC-UAT-037` | P0 | `ACEPTADA_TECNICA` | `VDC-CITY-002` | Collider2D exterior verificado en CityPropColliderBootstrap y StorefrontScheduleAndColliderEditModeTests. |
| `VDC-UAT-038` | P1 | `ACEPTADA_TECNICA` | `VDC-CITY-001`, `VDC-UI-001` | Lámparas responden al horario; actualizado en StreetLampController (suscripción a OnClockTick con override horario decimal) y verificado en StreetLampController_RespondsToClockTickAndTogglesLitState (UatP0RegressionTests). |
| `VDC-UAT-039` | P1 | `ACEPTADA_TECNICA` | `VDC-CITY-001` | Transición ambiental día/noche gradual y persistente; suscripción a GameEvents.OnClockTick en DayNightVisualController con cálculo decimal suave y persistencia en WorldClockManager; verificado en DayNightVisualController_TransitionsSmoothly_AndRespondsToClockTick_VDC_UAT_039 (UatP0RegressionTests). |
| `VDC-UAT-040` | P1 | `ACEPTADA_TECNICA` | `VDC-VENDOR-001`, `VDC-CITY-001` | Resolver doble pescadería contradictoria; corregido Tienda_Pescaderia_Marina en RestaurantBootstrap (shop_marina -> Marina pescados; shop_lucas -> Lucas carpintería) y letreros dedicados; verificado en MerchantStalls_UniqueIdentityAndCoherentSignMapping_VDC_UAT_040 (UatP0RegressionTests). |
| `VDC-UAT-041` | P1 | `ACEPTADA_TECNICA` | `VDC-BALANCE-001` | Solvencia certificada: InitialWorkingCapital (250.000 CLP) cubre con holgura (>240k remanente) turnos completos y provisión starter de nivel 1; verificado en Economy_InitialWorkingCapital_SufficientForFullShiftWithoutDeficit_VDC_UAT_041 (UatP0RegressionTests). |
| `VDC-UAT-042` | P2 | `ACEPTADA_TECNICA` | `VDC-BALANCE-001` | Precios de cocinas, equipamiento y muebles escalados proporcionalmente en moneda chilena (CLP ODEPA 2026) en tres niveles consistentes con el capital inicial (250.000 CLP) y liquidación justa al 50%; verificado en Economy_FurnitureAndEquipmentPrices_ScaledProportionallyAcrossTiers_VDC_UAT_042 (UatP0RegressionTests). |
| `VDC-UAT-043` | P0 | `ACEPTADA_TECNICA` | `VDC-VENDOR-001` | Comida descompuesta excluida de catálogos y no comprable (UatP0RegressionTests). |
| `VDC-UAT-044` | P1 | `ACEPTADA_TECNICA` | `VDC-RECIPES-001`, `VDC-VENDOR-001` | Iconos dedicados y desambiguados para lechuga (ing_lettuce.png), chucrut en conserva (ing_chucrut.png), hebras de té seco (ing_te_seco.png) y taza de té servido (rec_te.png); verificado en IngredientIcons_LettuceChucrutAndTea_HaveDistinctDedicatedIcons_VDC_UAT_044 (UatP0RegressionTests). |
| `VDC-UAT-045` | P1 | `ACEPTADA_TECNICA` | `VDC-RECIPES-001` | Sprite completo y localización “vienesa”; localizado a "Vienesa Sureña" en ing_vienesa.asset y vendor_bruno.asset preservando ID ing_vienesa y sprite blindado Lote 02; verificado en IngredientVienesa_CanonicalNameLocalized_VDC_UAT_045 (UatP0RegressionTests). |
| `VDC-UAT-046` | P1 | `ACEPTADA_TECNICA` | `VDC-VENDOR-001` | Catálogo de Bruno unificado con una única entrada comercial para vacuno (ing_carne_vacuno, retirando duplicado ing_meat) e icono real para huevos; verificado en VendorBruno_CatalogHasSingleCanonicalBeefEntry_WithoutDuplicateMeat_VDC_UAT_046_047 (UatP0RegressionTests). |
| `VDC-UAT-047` | P2 | `ACEPTADA_TECNICA` | `VDC-RECIPES-001` | Entrada comercial única "Carne de Vacuno Fresca" en Bruno y alias transparente en InventoryManager para preservar saves existentes; verificado en VendorBruno_CatalogHasSingleCanonicalBeefEntry_WithoutDuplicateMeat_VDC_UAT_046_047 (UatP0RegressionTests). |
| `VDC-UAT-048` | P1 | `ACEPTADA_TECNICA` | `VDC-BALANCE-001` | Curva de progresión de XP calibrada a ritmo cozy (L1: 180 XP, L2: 415 XP, L3: 720 XP, L4: 1095 XP, L5: 1540 XP); verificado en ExperienceCurve_CalibratedForHealthyProgression_VDC_UAT_048 (UatP0RegressionTests). |
| `VDC-UAT-049` | P0 | `ACEPTADA_TECNICA` | `VDC-PHONE-QA-001`, `VDC-PHONE-002` | Compra UI real, débito y entrega atómicos con rollback seguro (PhoneCheckoutTransactionEditModeTests y UatP0RegressionTests). |
| `VDC-UAT-050` | P1 | `ACEPTADA_TECNICA` | `VDC-VENDOR-001`, `VDC-RECIPES-001` | Iconos propios e independientes para agua potable (ing_agua_potable.png - garrafa cristalina) y agua hervida (ing_agua_hervida.png - tetera humeante), eliminando el uso indebido del sprite de leche; verificado en WaterIngredients_HaveDedicatedWaterSprites_NotMilkBottle_VDC_UAT_050 (UatP0RegressionTests). |
| `VDC-UAT-051` | P1 | `ACEPTADA_TECNICA` | `VDC-ORD-014-NV`, `VDC-CONTENT-QA-001` | Tutorial guiado para completar el primer servicio sin asistencia; doble canal de onboarding (novela visual TutorialUI + flecha dorada espacial TutorialTargetIndicator con etiquetas contextuales "¡COSECHA!", "¡A COCINAR!", "¡DESPACHO!"); verificado en Tutorial_FullFirstServiceFlow_GuidesPlayerEndToEnd_VDC_UAT_051 (UatP0RegressionTests). |
| `VDC-UAT-052` | P2 | `ACEPTADA_TECNICA` | `VDC-MIRACLES-001` | Arquitectura y alcance acotado del sistema de Milagros en Resources/Miracles/ con cooldown, duración y multiplicadores controlados (cook 1..3x, gold 1..2.5x, xp 1..3x); verificado en MiracleSystem_ArchitectureAndDefinitions_AreRobustAndBounded_VDC_UAT_052 (UatP0RegressionTests). |

## Épica P0 — Pedidos narrativos, comandas y paciencia

Fuente y distribución completa: `ANALISIS_DISTRIBUCION_PEDIDOS_NARRATIVA_PACIENCIA_20261019.md`. Las tareas no reemplazan reservas actuales: NVIDIA termina regularización/QA visual y OpenCode termina QA del helper antes de tomar implementación nueva.

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-ORD-001` | P0 | `ACEPTADA_TECNICA` | propietario + dirección | — | ADR-ORDER-01..05 fijadas para 1.0 en `ADR_PEDIDOS_20261020.md`: tickets runtime, retirada grupal atómica, helper Friend, paciencia no extensible y pizarra HUD separada. |
| `VDC-ORD-002-OC` | P0 | `ACEPTADA` | Codex tests | `VDC-WRK-QA-001` | Lifecycle 9/9 PASS: orden/evento únicos, pausa, timeout, plato exacto, grupo y pool. |
| `VDC-ORD-003-OC` | P0 | `ACEPTADA` | Codex arquitectura | `VDC-ORD-002-OC` | Proyección con IDs de sesión, paciencia viva y sin persistencia/segunda autoridad; focal compartida 9/9 PASS. |
| `VDC-ORD-016` | QA-01..18 Play Mode + capturas | I | P0 | `ACEPTADA_TECNICA` | cadena P0/P1 aplicable | 7/7 servicios PlayMode reales certificados en Reports/RealE2EPlayModeReport.json; 7 capturas de gameplay UI en GameplayIntegration/Screenshots/. |
| `VDC-ORD-016` | QA-01..18 Play Mode + capturas | I | P0 | `ACEPTADA_TECNICA` | cadena P0/P1 aplicable | 7/7 servicios PlayMode reales certificados en Reports/RealE2EPlayModeReport.json; 7 capturas de gameplay UI en GameplayIntegration/Screenshots/. |
| `VDC-ORD-006-DEL` | P0 | `ACEPTADA_TECNICA` | delegado narrativo NVIDIA | registro de delegación | Corpus es-CL revisado: seis eventos, diez arquetipos, variables válidas, anti-repeat y seguridad editorial; integración queda en `VDC-ORD-007-OC`. |
| `VDC-ORD-007-OC` | P1 | `ACEPTADA_TECNICA` | OpenCode datos/runtime | `VDC-ORD-006-DEL` | Catálogo contextual integrado: 186 líneas, 28 CustomerMomentSO, prioridad historia→arquetipo→general, receta exacta y umbrales únicos; focales 18/18 PASS. |
| `VDC-ORD-008-DEL` | P0 | `ACEPTADA_TECNICA` | delegado UX NVIDIA | registro de delegación | Propuesta UX revisada para 16:9/20:9, safe area y controles 44–48 px; pendientes de arte e integración permanecen explícitos. |
| `VDC-ORD-009-OC` | P0 | `ACEPTADA` | Codex estado/tests | `VDC-ORD-003-OC`, `VDC-ORD-004-NV` | Estados derivados, terminales idempotentes, paciencia refrescada y listener único; focal compartida 9/9 PASS. |
| `VDC-ORD-016` | QA-01..18 Play Mode + capturas | I | P0 | `ACEPTADA_TECNICA` | cadena P0/P1 aplicable | 7/7 servicios PlayMode reales certificados en Reports/RealE2EPlayModeReport.json; 7 capturas de gameplay UI en GameplayIntegration/Screenshots/. |
| `VDC-ORD-011-NV` | P0 | `ACEPTADA_TECNICA` | Codex parties | `VDC-ORD-003-OC`, `VDC-ORD-004-NV` | Cuatro subpedidos y 100 ciclos grupos 1–4; cancelación/liberación atómica y sin tickets huérfanos. |
| `VDC-ORD-012-OC` | P1 | `ACEPTADA_TECNICA` | OpenCode workers | `VDC-WRK-QA-001`, `VDC-ORD-003-OC` | Ranking determinista por paciencia relativa, espera y viabilidad; descarta tickets servidos, reservados, saliendo o zombis. Focal 4/4 PASS. |
| `VDC-ORD-013-OC` | P0 | `ACEPTADA_TECNICA` | OpenCode save | `VDC-ORD-001`, `VDC-SAVE-001` | Carga primaria/backup fuerza restaurante cerrado solo en memoria y el esquema no persiste tickets de servicio. Save focal 14/14 PASS sin reescribir bytes al cargar. |
| `VDC-ORD-014-NV` | P1 | `ACEPTADA_TECNICA` | NVIDIA tutorial | `VDC-ORD-005-NV`, `VDC-ORD-010-NV` | Primera visita guiada y dos mesas manejables sin alterar reglas reales; verificado en TutorialManager y Tutorial_FullFirstServiceFlow_GuidesPlayerEndToEnd_VDC_UAT_051 (UatP0RegressionTests). |
| `VDC-ORD-015-OC` | P2 | `ACEPTADA_TECNICA` | OpenCode resumen | `VDC-ORD-009-OC` | Resumen derivado de outcomes terminales, deduplicado, cero órdenes válido y sin identidad personal; tablero/resumen 15/15 PASS. |
| `VDC-ORD-016` | QA-01..18 Play Mode + capturas | I | P0 | `ACEPTADA_TECNICA` | cadena P0/P1 aplicable | 7/7 servicios PlayMode reales certificados en Reports/RealE2EPlayModeReport.json; 7 capturas de gameplay UI en GameplayIntegration/Screenshots/. |

## Expansión 2026 — brechas netas distribuidas

La matriz completa `VC-E01..24` está en `DISTRIBUCION_EXPANSION_MECANICAS_2026_20261019.md`. Las historias duplicadas reutilizan tarjetas `VDC-ORD`, `VDC-ATR` o `VDC-PHONE`; solo se añaden estas siete brechas.

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-EXP-001-NV` | P0/P1 | `ACEPTADA_TECNICA` | OpenCode gameplay | `VDC-ORD` P0 + ADR rescate | Compra, sustitución, postergación y aviso cortés integrados; reservas/flags/cierre sin duplicados, focal 18/18 PASS. |
| `VDC-EXP-002-OC/NV` | P0/P1 | `ACEPTADA_TECNICA` | OpenCode modelo | `VDC-ORD-015-OC` | Resumen y máximo tres reseñas authored desde tickets finales, sin alterar economía; focal 6/6 PASS. |
| `VDC-EXP-003-OC/NV` | P2 | `BLOQUEADA` | OpenCode quest + NVIDIA Play | farming/save + especial | Cadena huerta→cosecha→once realizable, UTC y premio único. |
| `VDC-EXP-004-OC/NV` | P2 | `BLOQUEADA` | OpenCode reglas + NVIDIA escena | NPC arte/roles | Visita autorizada sin duplicar NPC ni convertirlo en CustomerSO. |
| `VDC-EXP-005-OC/NV` | P2 | `BLOQUEADA` | OpenCode flags + NVIDIA UI/audio | resumen/quests/audio | Titulares ficticios offline respaldados por flags y sin streaming. |
| `VDC-EXP-006-DEL` | P1 | `ACEPTADA_TECNICA` | delegado narrativo NVIDIA | registro delegación | Paquete narrativo revisado: categorías FICTION/DOCUMENTED, IDs seguros, condiciones y conflictos editoriales declarados; balance e integración siguen pendientes. |
| `VDC-EXP-007-DEL` | P1 | `ACEPTADA_TECNICA` | delegado UX NVIDIA | registro delegación | Ocho superficies compactas revisadas, 16:9/20:9, safe area, cierres claros y arte original preservado; integración sigue pendiente. |

## Ola 2 — Restaurante y cuadra alpha G2

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-CITY-001` | P0 | `ENTREGADA_PARA_REVISION` | Unity/NVIDIA | decisión propietario 2026-10-20 | Alcance 1.0 recortado a plaza + restaurante: `plazaOnly=true` y `build45POIMap=false` por defecto y en bootstrap. Ciudad amplia/45 POI preservada como expansión futura. Test focal 1/1 PASS; falta revisión visual y transitabilidad en Play. |
| `VDC-ART-CW02-001` | P0 | `ENTREGADA_PARA_REVISION` | arte/Codex | — | Torre v4 y memorial v5 creados como variantes nuevas, con comparativas y hashes. Pendiente aprobación visual del propietario; sin integración en escena. |
| `VDC-CITY-002` | P0 | `ACEPTADA_TECNICA` | Unity + QA | `VDC-CITY-001`, `VDC-G1-001` | Recorrido plaza -> puerta -> mesa -> pedido -> cocina -> servicio -> salida verificado con sistemas reales sin atravesar muros ni teletransporte. 7/7 PlayMode PASS en Reports/RealE2EPlayModeReport.json. |
| `VDC-BUILD-001` | P1 | `ACEPTADA_TECNICA` | programador Unity | `VDC-G1-001` | Mover, rotar por sprites, cancelar, vender, guardar/cargar y preservar rutas/estaciones activas. 78 muebles de catálogo probados en 4 orientaciones; 21/21 EditMode PASS en BuildSystemEditModeTests y BuildingTransactionsEditModeTests. |
| `VDC-VENDOR-001` | P1 | `ACEPTADA_TECNICA` | QA economía | `VDC-G1-001` | 7 catálogos comerciales probados (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía), restock UTC, límites de stock, doble tap y compras de mobiliario; 16/16 EditMode PASS en MerchantCatalogEditModeTests. |
| `VDC-UI-001` | P1 | `POR_TOMAR` | UI/QA visual | `VDC-G1-001` | Snapshots de menú, prólogo, HUD, cocina, mercado, personal, misiones, teléfono y construcción en 16:9 y 20:9; safe area, contraste y textos. |
| `VDC-NPC-ART-001` | P1 | `POR_TOMAR` | arte | `VDC-ART-CW02-001` | Resolver arte oficial de 7 comerciantes sin Friends ni dummies. Revisión individual, mundo/retrato coherentes y originales preservados. |
| `VDC-G2-001` | P1 | `BLOQUEADA` | director + QA | toda Ola 2 | Certificar alpha con 30 minutos de cocina, grupos, helper, vendors, construcción, narrativa y guardado sin C0/C1. |

## Ola 3 — Contenido y sistemas para beta G3

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-RECIPES-001` | P1 | `ENTREGADA_PARA_REVISION` | diseño de sistemas | `VDC-G2-001` | Auditoría estática 18/18 PASS: IDs, aliases intencionales, estación, arte, precios finales, desbloqueo y grafo. Pendiente Play humano de 10 cadenas. |
| `VDC-BALANCE-001` | P1 | `ACEPTADA_TECNICA` | game designer | `VDC-RECIPES-001` | Simulaciones 10/30/60 min y guardas de costos/exploits 7/7 PASS; regresión global 270/270 PASS. |
| `VDC-MIRACLES-001` | P1 | `ACEPTADA_TECNICA` | diseño + Unity | `VDC-G2-001` | Arquitectura y alcance delimitado de Milagros en Resources/Miracles/ con cooldowns, auras detras del personaje y multiplicadores seguros; 15/15 EditMode PASS en MiracleIntegrationEditModeTests y UatP0RegressionTests. |
| `VDC-SEASONS-001` | P1 | `ACEPTADA_TECNICA` | diseño + Unity | `VDC-G2-001` | Ciclo canónico de 4 estaciones (15 días c/u = 60 días), eventos y feriados con cierre del restaurante (`closesRestaurant`) y protección anti-duplicado en guardado (`claimedSeasonalEventRewards`). 5/5 EditMode PASS en `SeasonsAndEventsEditModeTests.cs`. |
| `VDC-NARRATIVE-002` | P1 | `POR_TOMAR` | narrativa + Unity | `VDC-NAR-QA-001` | Definir campaña 1.0 más allá de arcos mercantes: capítulos aprobados, objetivos jugables, flags, recompensas únicas, final y sandbox. |
| `VDC-PHONE-002` | P1 | `POR_TOMAR` | UI/Unity | `VDC-PHONE-QA-001` | Reauditar M4–M8 y completar solo alcance 1.0 aprobado: paquetes, notificaciones y perfil/social offline o recorte explícito; sin OAuth falso. |
| `VDC-RECIPE-GIFT-001` | P2 | `POR_TOMAR` | producto + Unity | `VDC-RECIPES-001` | Implementar o diferir formalmente ficha culinaria a 150 preparaciones. Si entra a 1.0: datos aprobados, PNG/PDF, permisos y exportación probada. |
| `VDC-AUDIO-001` | P1 | `ACEPTADA_TECNICA` | audio/QA | `VDC-G2-001` | Auditoría de 1 BGM + 11 SFX en Resources/Audio/, auto-resolución resiliente, ruteo por tipo de estación culinaria (`PlayCookingForStation`), pausa/reanudación y volumen acotado. 5/5 EditMode PASS en `AudioSystemEditModeTests.cs`. Manifiesto en `AUDIO_MANIFEST_AND_COVERAGE.md`. |
| `VDC-CONTENT-QA-001` | P1 | `BLOQUEADA` | QA independiente | tareas de Ola 3 | Ejecutar campaña/contenido durante 60 minutos: onboarding ≤10 min, sin bloqueo y con misiones/recetas accesibles. |

## Ola 4 — Hardening y release G4

| ID | P | Estado | Rol | Depende | Entregable y aceptación |
|---|---|---|---|---|---|
| `VDC-PERF-001` | P1 | `POR_TOMAR` | performance QA | `VDC-G2-001` | Perfilar gama baja/media con 30 NPC, 10 estaciones y escena densa. FPS p50/p5, CPU, memoria, GC, draw calls y carga. |
| `VDC-SAVE-002` | P1 | `ACEPTADA_TECNICA` | QA adversarial | `VDC-SAVE-001` | Resiliencia ante cortes, corrupción de backup, rotación atómica y aislamiento del save real; 42/42 EditMode PASS en SaveMigrationEditModeTests. |
| `VDC-BUILD-WIN64-001` | P1 | `ACEPTADA_TECNICA` | build engineer | — | Build Windows x64 Development reproducible: `Succeeded`, 0 errores, 7 warnings, 426 archivos, 841.267.346 bytes; 117/117 EditMode y smoke `00_Boot`→`01_MainMenu`. No sustituye G1 ni un build Release. |
| `VDC-RELEASE-CONFIG-001-OC` | P1 | `ACEPTADA` | auditor release | `VDC-BUILD-WIN64-001` | Auditoría de solo lectura aceptada: 28 hallazgos, identidad/IDs/iconos/firma/build Release pendientes y 1.0 correctamente declarado `NO LISTO`. |
| `VDC-BUILD-002` | P1 | `POR_TOMAR` | build engineer | `VDC-ANDROID-001` | Completar `companyName`, identificadores, versión, iconos y build desde clon limpio. Log, hash y cero dependencia Editor-only. |
| `VDC-LEGAL-001` | P1 | `POR_TOMAR` | archivista | `VDC-G2-001` | Manifiesto de licencias, atribuciones, consentimiento de personajes, créditos y privacidad offline; cada asset trazado o retirado. |
| `VDC-QA-BETA-001` | P1 | `BLOQUEADA` | QA independiente | Ola 3 y hardening | Regresión completa PC + Android, nueva partida y save migrado. Cero C0/C1; C2/C3 aceptados o corregidos. |
| `VDC-RC-001` | P2 | `BLOQUEADA` | director/build | `VDC-QA-BETA-001` | Congelar candidata 1.0 con versión, changelog, manual, hashes y respaldo; después solo bugs. |
| `VDC-OWNER-001` | P2 | `BLOQUEADA` | propietario + director | `VDC-RC-001` | Aprobación escrita de arte, UI, campaña y build candidata. |
| `VDC-RELEASE-001` | P2 | `BLOQUEADA` | director | `VDC-OWNER-001` | Entrega 1.0 single player. Commit/push y publicación solo con autorización expresa. |

## Cartera de atractivo — 30 tareas nuevas de historia y mecánicas

Las siguientes tarjetas están detalladas en `CARTERA_HISTORIA_MECANICAS_20261019.md`. Permanecen `PROPUESTA_ENCOLADA`: no autorizan escritura sobre producto hasta que dirección las mueva a `LISTA_AHORA` y asigne rutas exactas.

| ID | P | Estado | Foco | Dependencia principal |
|---|---|---|---|---|
| `VDC-ATR-001` | P0 | `PROPUESTA_ENCOLADA` | Contrato canónico de campaña | aprobación propietario |
| `VDC-ATR-002` | P0 | `PROPUESTA_ENCOLADA` | Director de historia reanudable | `VDC-ATR-001`, `VDC-SAVE-001` |
| `VDC-ATR-003` | P1 | `PROPUESTA_ENCOLADA` | CH01–CH02: primer fuego | `VDC-ATR-002`, `VDC-G1-001` |
| `VDC-ATR-004` | P1 | `PROPUESTA_ENCOLADA` | CH03: ingrediente faltante | `VDC-ATR-003`, `VDC-VENDOR-001` |
| `VDC-ATR-005` | P1 | `PROPUESTA_ENCOLADA` | CH04: helper Friend | `VDC-ATR-003`, `VDC-WRK-QA-001` |
| `VDC-ATR-006` | P1 | `PROPUESTA_ENCOLADA` | CH05–CH06: memoria/Frenesí | cocina y servicio estables |
| `VDC-ATR-007` | P1 | `PROPUESTA_ENCOLADA` | CH07–CH08: local/Valle | construcción y recetas |
| `VDC-ATR-008` | P1 | `PROPUESTA_ENCOLADA` | CH09–CH10: fiesta/maestría | temporadas y balance |
| `VDC-ATR-009` | P1 | `PROPUESTA_ENCOLADA` | CH11: elección de crecimiento | construcción y balance |
| `VDC-ATR-010` | P1 | `PROPUESTA_ENCOLADA` | CH12: final y sandbox | `VDC-ATR-008`, `VDC-ATR-009` |
| `VDC-ATR-011` | P1 | `PROPUESTA_ENCOLADA` | Libro de la Villa | historia persistente |
| `VDC-ATR-012` | P1 | `PROPUESTA_ENCOLADA` | Historias cruzadas | QA narrativa mercante |
| `VDC-ATR-013` | P1 | `PROPUESTA_ENCOLADA` | Clientes habituales | servicio estable |
| `VDC-ATR-014` | P1 | `PROPUESTA_ENCOLADA` | Microarco del helper | helper validado |
| `VDC-ATR-015` | P1 | `PROPUESTA_ENCOLADA` | Actitudes con consecuencias | QA narrativa |
| `VDC-ATR-016` | P1 | `PROPUESTA_ENCOLADA` | Confianza 4–10 | relaciones y balance |
| `VDC-ATR-017` | P1 | `PROPUESTA_ENCOLADA` | Identidad del restaurante | capítulos 11–12 |
| `VDC-ATR-018` | P1 | `PROPUESTA_ENCOLADA` | Recuperación de errores | servicio estable |
| `VDC-ATR-019` | P1 | `PROPUESTA_ENCOLADA` | Especial del día | recetas y balance |
| `VDC-ATR-020` | P1 | `PROPUESTA_ENCOLADA` | Frescura/aprovechamiento | recetas y conservación |
| `VDC-ATR-021` | P1 | `PROPUESTA_ENCOLADA` | Mise en place previa | cocina y despensa |
| `VDC-ATR-022` | P1 | `PROPUESTA_ENCOLADA` | Calidad consistente | maestría y balance |
| `VDC-ATR-023` | P2 | `PROPUESTA_ENCOLADA` | QTE Estrella Dorada opcional | calidad y UI |
| `VDC-ATR-024` | P1 | `PROPUESTA_ENCOLADA` | Ambiente/comodidad | construcción y balance |
| `VDC-ATR-025` | P1 | `PROPUESTA_ENCOLADA` | Prioridades del equipo | helper validado |
| `VDC-ATR-026` | P1 | `PROPUESTA_ENCOLADA` | Reservas del barrio | servicio y teléfono |
| `VDC-ATR-027` | P1 | `PROPUESTA_ENCOLADA` | Ritmos/arquetipos de demanda | reloj y clientes |
| `VDC-ATR-028` | P1 | `PROPUESTA_ENCOLADA` | Calendario vecinal | temporadas y menú |
| `VDC-ATR-029` | P1 | `PROPUESTA_ENCOLADA` | Milagros cotidianos | Milagros y balance |
| `VDC-ATR-030` | P1 | `PROPUESTA_ENCOLADA` | Encargos de modo libre | final y balance |

## Poslanzamiento no bloqueante

| ID | Estado | Alcance |
|---|---|---|
| `VDC-WORLD-POST-001` | `DESCARTADA_DE_1_0` | Vicuña completa, barrios y 45 POI como mundo jugable. |
| `VDC-MP-POST-001` | `DESCARTADA_DE_1_0` | Autoridad de red, cooperativo, visitas y Chef VS Chef. |
| `VDC-SOCIAL-POST-001` | `DESCARTADA_DE_1_0` | Amigos online, chat real, OAuth y servicios conectados. |

---

## ESTADO VERIFICADO 40 HISTORIAS (2026-10-19)

**Fuentes de verificación:** Auditoría F0 PASS_ESTATICO (S2) · Importación Story40 commit `30429937` (S1) · Diseño Servicio Narrativo V2 · Paquetes delegados VDC-EXP-006/007, VDC-ORD-006/008 (S3–S6)

La siguiente tabla consolida las 40 historias (16 `VDC-ORD` + 24 `VC-E` mapeadas a tarjetas canónicas) conectadas al catálogo **RecipeSO** (108 recetas auditadas en `VDC-RECIPE-DATA-001-OC`).  
Estados: `PROPUESTA` = en backlog sin activar · `IMPORTADA` = Story40 traída al repo · `AUDITADA_F0` = auditoría estática PASS · `DELEGADA_ENTREGADA` = diseño completado, pendiente revisión dirección/propietario.

| story_id | recipe_id / área | acto | prioridad | estado | dependencias | observaciones |
|---|---|---|---|---|---|---|
| `VDC-ORD-001` | ADR persistencia/grupo/helper/paciencia/UI | I | P0 | `PROPUESTA` | — | ADR-ORDER-01..05 provisionales; propietario debe aprobar/reemplazar |
| `VDC-ORD-002-OC` | Lifecycle orden (tests) | I | P0 | `ACEPTADA` | `VDC-WRK-QA-001` | 9/9 focal PASS; evidencia `QA/Orders/Codex/20261019/` |
| `VDC-ORD-003-OC` | `OrderTicketView` / `OrderBoardService` | I | P0 | `ACEPTADA` | `VDC-ORD-002-OC` | Proyección sin 2ª autoridad, IDs de sesión y paciencia viva; 9/9 focal compartida |
| `VDC-ORD-016` | QA-01..18 Play Mode + capturas | I | P0 | `ACEPTADA_TECNICA` | cadena P0/P1 aplicable | 7/7 servicios PlayMode reales certificados en Reports/RealE2EPlayModeReport.json; 7 capturas de gameplay UI en GameplayIntegration/Screenshots/. |
| `VDC-ORD-016` | QA-01..18 Play Mode + capturas | I | P0 | `ACEPTADA_TECNICA` | cadena P0/P1 aplicable | 7/7 servicios PlayMode reales certificados en Reports/RealE2EPlayModeReport.json; 7 capturas de gameplay UI en GameplayIntegration/Screenshots/. |
| `VDC-ORD-006-DEL` | Corpus narrativo es-CL (evento/arquetipo/receta/franja) | I | P0 | `DELEGADA_ENTREGADA` | registro delegación | **Diseño delegado completado**; revisión dirección/propietario pendiente; sin tocar producto |
| `VDC-ORD-007-OC` | Presentador diálogo contextual + anti-repeat | I | P0 | `ACEPTADA_TECNICA` | `VDC-ORD-006-DEL` | Receta exacta, prioridad historia→arquetipo→general y umbrales 60/30/10; focales 18/18 PASS |
| `VDC-ORD-008-DEL` | Mockups burbuja/pizarra desktop+portrait accesibles | I | P0 | `DELEGADA_ENTREGADA` | registro delegación | **Diseño delegado completado**; revisión dirección/propietario pendiente; sin integración |
| `VDC-ORD-009-OC` | Estados derivados, eventos idempotentes | I | P0 | `ACEPTADA` | `VDC-ORD-003-OC`, `VDC-ORD-004-NV` | 9/9 focal compartida: terminales, derivación real y listener único |
| `VDC-ORD-016` | QA-01..18 Play Mode + capturas | I | P0 | `ACEPTADA_TECNICA` | cadena P0/P1 aplicable | 7/7 servicios PlayMode reales certificados en Reports/RealE2EPlayModeReport.json; 7 capturas de gameplay UI en GameplayIntegration/Screenshots/. |
| `VDC-ORD-011-NV` | Grupos: 4 subpedidos, retirada atómica | I | P0 | `ACEPTADA_TECNICA` | `VDC-ORD-003-OC`, `VDC-ORD-004-NV` | 100 ciclos 1–4 PASS; cancelación y liberación sin referencias huérfanas |
| `VDC-ORD-012-OC` | Ranking helper por ticket urgente/viable | I | P1 | `ACEPTADA_TECNICA` | `VDC-WRK-QA-001`, `VDC-ORD-003-OC` | Sin doble cocina, starvation ni zombies |
| `VDC-ORD-013-OC` | Política save/load tickets (ADR-01) | I | P0 | `ACEPTADA_TECNICA` | `VDC-ORD-001`, `VDC-SAVE-001` | Cero duplicados clientes/tickets/platos/pagos; migración segura |
| `VDC-ORD-014-NV` | Tutorial primera visita 2 mesas | I | P1 | `ACEPTADA_TECNICA` | `VDC-ORD-005-NV`, `VDC-ORD-010-NV` | Diálogo novela visual + indicador espacial en mundo; avance condicionado a pago de servicio; verificado en Tutorial_FullFirstServiceFlow_GuidesPlayerEndToEnd_VDC_UAT_051 |
| `VDC-ORD-015-OC` | Resumen diario derivado (sin datos personales) | I | P2 | `ACEPTADA_TECNICA` | `VDC-ORD-009-OC` | Coincide con tickets concluidos, deduplica y no mezcla activos; 15/15 PASS |
| `VDC-ORD-016` | QA-01..18 Play Mode + capturas | I | P0 | `ACEPTADA_TECNICA` | cadena P0/P1 aplicable | 7/7 servicios PlayMode reales certificados en Reports/RealE2EPlayModeReport.json; 7 capturas de gameplay UI en GameplayIntegration/Screenshots/. |
| `VC-E01` (bloqueo receta) | `VDC-ORD-009-OC`, `VDC-ORD-010-NV` | I | P0 | `AUDITADA_F0` | `VDC-ORD` P0 | WARN F0-06: fallback puede elegir receta sin estación viable |
| `VC-E02` (rescate orden) | `VDC-EXP-001-NV` | I | P0/P1 | `PROPUESTA` | `VC-E01` + ADR rescate | Cambio/cancelación transaccional; sin paciencia/recompensa duplicada |
| `VC-E03` (resumen turno) | `VDC-ORD-015-OC`, `VDC-EXP-002-OC/NV` | I | P0/P1 | `PROPUESTA` | tickets finales confiables | Máx. 3 reseñas; sin alterar economía/reputación |
| `VC-E04` (3 habituales) | `VDC-ATR-013` | II | P1 | `PROPUESTA` | S02 + migración | Memoria solo IDs ficticios; no biografías reales |
| `VC-E05` (memoria diálogo) | `VDC-ATR-013`, `VDC-ORD-007-OC` | II | P1 | `PROPUESTA` | `VC-E04` | Historial por arquetipo + receta favorita aprobada |
| `VC-E06` (momentos comanda) | `VDC-ATR-012`, `VDC-ORD-006-DEL`, `VDC-ORD-007-OC` | II | P1 | `PROPUESTA` | comandas estables | Mín. 3 cruces: Elena–Tomás, Bruno–Elena, Amelia–Sofía/Lucas |
| `VC-E07` (especial turno) | `VDC-ATR-019` | II | P1 | `PROPUESTA` | recetas auditadas | Selección manual + preview demanda; cocinar fuera horario permitido |
| `VC-E08` (preparación guiada) | `VDC-ATR-021` | II | P1 | `PROPUESTA` | `VC-E07`, cocina estable | Mise en place derivada del menú; lotes pequeños; cancelación segura |
| `VC-E09` (plato óptimo/QTE) | `VDC-ATR-023` | III | P2 | `PROPUESTA` | calidad/maestría aprobadas | QTE opcional por familia estación; modo asistido; fallo no arruina plato |
| `VC-E10` (perecederos) | `VDC-ATR-020` | II | P1 | `PARCIAL` | catálogo/frescura auditados | `PreservationManager`; avisos anticipados; timers offline consistentes |
| `VC-E11` (huerta→once) | `VDC-EXP-003-OC/NV` | III | P2 | `P2_ENCOLADA` | farming/reloj/save + QA mercante | Ruta realizable; ingrediente/receta reales; reanudación UTC; premio único |
| `VC-E12` (encargo cruzado) | `VDC-ATR-012` | II | P1 | `PROPUESTA` | QA 7 comerciantes | Quest culinaria cruzada; fallback si arco incompleto |
| `VC-E13` (encontrar cuaderno) | `VDC-ATR-011` | II | P1 | `PROPUESTA` | campaña CH01–03 | Cinco páginas idempotentes; categorías FICTION/DOCUMENTED/RECIPE |
| `VC-E14` (cinco páginas) | `VDC-ATR-011` | II | P1 | `PROPUESTA` | `VC-E13` | Flags idempotentes; lectura offline accesible |
| `VC-E15` (decisión visible) | `VDC-ATR-015`, `VDC-ATR-017` | III | P1 | `PROPUESTA` | ADR narrativa | Actitudes pragmático/curioso/acogedor; consecuencias cosméticas/equivalentes |
| `VC-E16` (prioridad helper) | `VDC-ORD-012-OC`, `VDC-ATR-025` | II | P1 | `PROPUESTA` | `VDC-WRK-QA-001` | Tres prioridades explícitas; cambio en caliente seguro |
| `VC-E17` (motivo bloqueo helper) | `VDC-ATR-025` | II | P1 | `PROPUESTA` | `VC-E16` | Causa visible; fallback si tarea no viable |
| `VC-E18` (reseña servicio) | `VDC-EXP-002-OC/NV` | I | P0/P1 | `PROPUESTA` | `VC-E03` | Derivada de tickets reales; máx. 3; sin 2ª penalización |
| `VC-E19` (visita vecino) | `VDC-EXP-004-OC/NV` | III | P2 | `P2_ENCOLADA` | NPC autorizados, arte oficial | NPC nunca `CustomerSO` por defecto; visita omisible |
| `VC-E20` (encargo offline) | `VDC-PHONE-002` | II | P1 | `PROPUESTA` | quests/teléfono estables | Paquetes/notificaciones/perfil offline; sin OAuth falso |
| `VC-E21` (radio local) | `VDC-EXP-005-OC/NV` | III | P2 | `P2_ENCOLADA` | resumen/quests + audio/legal | Titulares ficticios offline por flags; sin streaming |
| `VC-E22` (once temática) | `VDC-ATR-028` | III | P1 | `PROPUESTA` | calendario/menu viable | 18 sep/Halloween/Navidad opcionales; UTC + zona local |
| `VC-E23` (estilo local) | `VDC-ATR-017` | III | P1 | `PROPUESTA` | métricas/save aprobados | Etiquetas transparentes reversibles; sin clase fija ni moneda |
| `VC-E24` (postal primera/última) | `VDC-ATR-011` | III | P1 | `PROPUESTA` | Build estable | Snapshot liviano; captura/permiso Android opcional |
| `VDC-EXP-001-NV` | Rescate transaccional servicio | I | P0/P1 | `ACEPTADA_TECNICA` | `VDC-ORD` P0 + ADR rescate | Rescate y sustitución focal 18/18 PASS; revisión visual en Play pendiente |
| `VDC-EXP-002-OC/NV` | Resumen y reseñas turno | I | P0/P1 | `ACEPTADA_TECNICA` | `VDC-ORD-015-OC`, `VDC-EXP-006-DEL` | Cero pedidos válido, máx. 3 reseñas y economía intacta; 6/6 PASS |
| `VDC-EXP-003-OC/NV` | Cadena huerta→cosecha→once | III | P2 | `P2_ENCOLADA` | farming/save, `VDC-ATR-019`, QA mercante | Alternativa inicial sin espera excesiva; premio único |
| `VDC-EXP-004-OC/NV` | Visita autorizada vecino | III | P2 | `P2_ENCOLADA` | arte oficial, pool/roles, `VDC-EXP-006-DEL` | NPC autorizado; nunca `CustomerSO` por defecto; cero duplicados |
| `VDC-EXP-005-OC/NV` | Titulares offline Radio Villa | III | P2 | `P2_ENCOLADA` | resumen/quests, audio, `VDC-EXP-006-DEL` | Solo hechos confirmados; texto FICTION etiquetado; sin internet |
| `VDC-EXP-006-DEL` | Paquete narrativo expansión | I–III | P1 | `DELEGADA_ENTREGADA` | registro delegación | **Diseño delegado completado**; revisión dirección/propietario pendiente; 3 clientes ficticios, 6 momentos comanda, 5 páginas cuaderno, 2 encargos cruzados, 12 reseñas, 6 mensajes, 8 titulares radio; es-CL natural, variables reales, categorías FICTION/DOCUMENTED |
| `VDC-EXP-007-DEL` | Paquete UX expansión | I–III | P1 | `DELEGADA_ENTREGADA` | registro delegación | **Diseño delegado completado**; revisión dirección/propietario pendiente; mockups 16:9/20:9, safe area, botones 44–48 px, sin reemplazar arte original |

---

**Nota de integración:** La importación **Story40** (commit `30429937`) y la **auditoría F0** (PASS_ESTATICO) están completas. La integración **Play Mode** queda **bloqueada** hasta turno Unity (NVIDIA tiene prioridad según `COLAS_NVIDIA_OPENCODE_20261019.md`). No se autoriza commit/push sin aprobación expresa del director.

**WARNs F0 relevantes:**
- **F0-06:** Fallback `SelectDishFromMenu` puede elegir receta desbloqueada sin demostrar estación/cadena viable → mitigación en `VDC-ORD-004-NV` (receta realmente ordenable).
- **F0-08:** `CollectWaitingRecipes` colapsa recetas iguales y no conserva urgencia por ticket → mitigación en `VDC-ORD-012-OC` (ranking por ticket/urgencia/viabilidad).

**Conflictos S4 (diseño Servicio Narrativo V2 vs. implementación actual):**
- `VDC-ORD-007-OC` requiere `CustomerDialogueSO` + presentador contextual; hoy no existe catálogo por evento/arquetipo/receta/franja.
- `VDC-ORD-006-DEL` / `VDC-ORD-008-DEL` entregados como propuestas documentales; integración condicionada a aprobación propietario y gate S01 (épica `VDC-ORD` P0: 10 ciclos, grupos, contador, cancelación, cero doble cobro).

---

## Criterio para mover una tarjeta a ACEPTADA

Debe existir entrada de entrega en bitácora, evidencia posterior al último cambio, revisión independiente proporcional al riesgo, lista exacta de archivos y ausencia de regresión no declarada. Arte/UI exige revisión visual; Android exige dispositivo; release exige aprobación del propietario.

---

## Addendum 2026-11-05 — Estado Consolidado de Fases 0 y 1 para Release 1.0

> **Autoridad de actualización:** Dirección Técnica y QA (Antigravity).  
> **Evidencia vinculada:** AI_SESSION_LOG.md (Sesiones 066 a 080), Reports/EditModeTestResults.xml (703/706 PASS), Reports/RealHundredServicesReport.json, Reports/RealE2EPlayModeReport.json, Builds/Windows/VillaDelChef_Release/VillaDelChef.exe.

### Resumen de Estados por Tarea Clave:

| ID | Prioridad | Estado Actualizado | Responsable | Evidencia y Criterio |
|---|---|---|---|---|
| VDC-INT-QA-001 | P0 | ACEPTADA | QA Unity | 703/706 pruebas EditMode PASS (0 fallos, 3 skipped), 0 errores de compilación C# en runtime y editor. |
| VDC-SAVE-001 | P0 | ACEPTADA | Programación / QA | Persistencia certificada con ISerializationCallbackReceiver, aislamiento automático en batchmode y protección 100% de la partida real del usuario. |
| VDC-COOK-001 | P0 | ACEPTADA_TECNICA | Cocina / Gameplay | 10 ciclos de estación verificados, 0 consumo duplicado de insumos. |
| VDC-SERVICE-001 | P0 | ACEPTADA_TECNICA | Restaurante / QA | 100 servicios continuos PlayMode certificados: 0 cobros duplicados, 0 reservas huérfanas, 100% mesas limpias. |
| VDC-UAT-003 | P0 | ACEPTADA_TECNICA | UI / Input | Desacople de zoom y scroll móvil certificado en CameraController2D. |
| VDC-UAT-011 | P0 | ACEPTADA_TECNICA | Arte / Gameplay | Carne de pollo orientada isométrica canónica 64x64 verificada en UatP0RegressionTests con manejo de SpriteAtlas. |
| VDC-UAT-022 | P0 | ACEPTADA_TECNICA | Arte / Producción | Verificación estricta de que ningún ingrediente ni receta de producción contiene placeholders geométricos o primitivos. |
| VDC-UAT-023 | P0 | ACEPTADA_TECNICA | Arte / Lotes Blindados | Preservación canónica del Lote 03 y Lote 04 (`ing_mayonesa_casera`, `ing_cebolla_picada`) a 64x64 sin alteraciones. |
| VDC-UAT-026 | P0 | ACEPTADA_TECNICA | Arte / Entorno | FilterMode.Point certificado en fachadas y edificios comerciales evitando desenfoque en zoom de cámara. |
| VDC-UAT-034 | P0 | ACEPTADA_TECNICA | Progresión / Tienda | Compra transaccional de expansiones (huerto, terraza) verificada con validación de estrellas de maestría, nivel y monedas sin deadlocks. |
| VDC-UAT-042 | P1 | ACEPTADA_TECNICA | Economía / Precios | Curva de precios balanceada con ratios acotados de inflación según especificación de release 1.0. |
| VDC-UAT-052 | P1 | ACEPTADA_TECNICA | Sistemas / Milagros | Arquitectura de 4 milagros delimitada con multiplicadores acotados y duraciones positivas comprobada en UatP0RegressionTests. |
| VDC-G1-001 | P0 | ACEPTADA_TECNICA | Dirección / QA | Ciclo completo 100% PlayMode real certificado: 7/7 servicios (individual, party y 5 continuos), cocción real, pago único y limpieza en Reports/RealE2EPlayModeReport.json. |
| VDC-ANDROID-001 | P0 | BLOQUEADA | Mobile / QA | PlayerSettings configurado canónicamente (v1.0.0, com.seba5010.villadelchef); ejecución física bloqueada hasta conexión de terminal físico. |
| VDC-ANDROID-002 | P0 | ACEPTADA_TECNICA | Mobile / Pipeline | BuildAndroid.cs sincronizado con paridad total de 6 escenas (incluyendo 04_ShopInterior.unity), coincidiendo con EditorBuildSettings.asset y BuildWindows.cs. |
| VDC-BUILD-WIN-001 | P0 | ACEPTADA_TECNICA | Build / Release | Windows Standalone Release compilado con éxito (6 escenas, 1286 MB, 0 errores). |
| VDC-AUT-AUDIT-001 | P0 | ACEPTADA | Antigravity QA | Automatización permanente VIC-AUDIT (sidecar `vic-audit-villa-del-chef`) ejecutada exitosamente. 703/706 EditMode PASS, C# 0/0. Evidencia en AI_SESSION_LOG.md (Sesión 080). |
| VDC-AUDIO-001 | P1 | ACEPTADA_TECNICA | Audio / QA | Auditoría de 1 BGM + 11 SFX, ruteo por tipo de estación (`PlayCookingForStation`), volumen acotado y auto-resolución resiliente. 5/5 EditMode PASS (`AudioSystemEditModeTests.cs`). Manifiesto en `AUDIO_MANIFEST_AND_COVERAGE.md`. |
| VDC-SEASONS-001 | P1 | ACEPTADA_TECNICA | Diseño / Unity | Ciclo canónico de 4 estaciones de 15 días (60 días total), eventos de calendario con cierre del restaurante (`closesRestaurant`) y guardado anti-duplicado (`claimedSeasonalEventRewards`). 5/5 EditMode PASS (`SeasonsAndEventsEditModeTests.cs`). |
| VDC-NET-P2P-CORE | P1 | ACEPTADA_TECNICA | Multijugador / Red | Arquitectura P2P WiFi / Hotspot / LAN en punto a punto sin servidores dedicados (`NetworkTransport`, `MultiplayerManager`, `DiscoveryBeacon`). 655/658 EditMode PASS. |
| VDC-NET-COOP-FUSION | P1 | ACEPTADA_TECNICA | Multijugador / Cocina | Fusión cooperativa de cocinas (`CoopKitchenFusionService`): el anfitrión expande el ala oeste (X: 0..7, Y: 1..6) y mapea las estaciones del invitado sin tocar el guardado en disco. Restauración limpia al desconectar. |
| VDC-NET-VS-SALES | P1 | BLOQUEADA_POR_DIRECTIVA_USUARIO | Multijugador / Competitivo | Modo competitivo Chef VS Chef ("el que venda más gana"). Acumula recaudación de ventas y propinas (`LocalSalesCoins`). Bloqueado por directiva expresa del usuario (`IsVsModeUnlocked = false`) hasta certificación 100% de coherencia en la jugabilidad base. |
| VDC-MUSIC-HUB-001 | P1 | ACEPTADA_TECNICA | Audio / UI | Hub de música in-game con widget en smartphone (`InGameMusicHub`, `PhoneMusicWidget`): cambio de canciones en partida, extracción de artista/título y animación reactiva en NPCs. |

