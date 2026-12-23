# Capítulo 64: Vicuña Viva — Plaza, Movilidad, Ciclo Diurno Unificado y Auditoría de Jugabilidad

## 1. Contexto y alcance del capítulo

Este capítulo documenta las nuevas funcionalidades de jugabilidad, ciudad, interfaz y ciclo día/noche desarrolladas entre el 15 y el 17 de diciembre de 2026 para *Villa del Chef*. El trabajo se enmarca en el **Plan de Lanzamiento: Jugabilidad, Misiones y Retención** (versión 2026-12-15) y abarca avances en tres frentes críticos:

- **Fase L6 (Vicuña viva):** composición y horneado de la plaza Gabriela Mistral y su entorno urbano (calles, manzanas, afueras), movilidad exterior del jugador (velocidad, cámara, atajo "volver al restaurante") y unificación del ciclo día/tarde/noche.
- **Fase L4 (Pulido y bugs):** auditoría estática del Lote A de la Auditoría v2 (UAT-003, 007, 016, 017, 018, 021, 030, 032, 037, 043, 049) con correcciones de código y nuevas pruebas EditMode.
- **Fase L2 (Columna de Progresión):** tracker de misiones y celebración de cobro, encargos diarios con racha, resumen del cierre del día, beneficios de comerciantes, hitos de reputación, milagros con enseñanza de Don Mateo y app en el teléfono, menú por franja horaria, recetario.
- **Fase L3 (Sistemas Vivos):** beneficios de comerciantes, hitos de reputación, milagros, menú por franja, recetario.
- **Infraestructura (Fase L0):** corrección de la ruta del proyecto en los 28 scripts de build/pruebas y regeneración de los `.csproj` para que el entorno compile sin copias temporales.

## 2. Fase L6 — Vicuña viva: plaza, calles, manzanas y afueras

### 2.1 Generador único: `PlazaCompositionBuilder.VicunaCity2026.cs`

Toda la geometría urbana de la escena `05_Vicuna.unity` se produce en una única pasada del editor mediante `BuildVicunaCity2026Batch`. El generador (`Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs`) ejecuta, en orden:

1. **CALLES2 (pasada 24):** trama vial ortogonal a partir de datos OSM, con poda de extremos libres (umbral 6 casillas), solera en esquinas en L y filtrado de vías de servicio y pasajes de tierra sin conexión pavimentada. Entregada y verificada en Unity.
2. **MANZANAS1 (pasada 25):** identificación de componentes cerradas de suelo entre vías, reserva de tiendas y hitos (POI), encaje de módulos de fachada (casonas coloniales, rellenos con balcón, portón, reja, zaguán, parrón) y plantaciones de pimiento (10×10 celdas). Se eliminó la casona suelta heredada `Casona_Colonial_1`. Entregada y verificada en Unity.
3. **MANZANAS2 (pasada 26):** patio del Pueblito Artesanal (zaguán X 50–52, Y 57–64; patio 30×22 en X [36,66), Y [64,86)), cinco talleres con toldo y mercancía (telar, greda, papayas, pisco con dulces, lapislázuli), adoquín perimetral, pimiento central, bancas, faroles y macetas de lavanda. Se crearon cinco sprites nuevos en `Art/Environment/Manzanas2/` (`puesto_telares`, `puesto_greda`, `puesto_papayas`, `puesto_pisco_dulces`, `puesto_lapislazuli`) a 96×80, PPU 16, Point, sin compresión.
4. **MANZANAS3 (pasada 27):** reparto por turnos de crujías frontales y alas laterales sobre los frentes registrados en MANZANAS1; techos concentrados en pocos bloques por cuadra (máx. 9 componentes, ≥80 % de superficie en los 4 mayores). Suelo privado con adoquín teñido de greda en Tile independiente. Sin arte nuevo.
5. **MANZANAS4 (pasada 29):** ampliación del casco urbano a `[-100,210) × [-95,194)` para incluir la vía Independencia y cuadras al norte (Y 99–189). Hilera de solares en `[200,210) × [-85,190)`. Cenefa de adoquín gris/azulado, dos bancas, dos maceteros de lavanda y dos faroles en el Pueblito. Entregada y verificada en Unity.
6. **AFUERAS1 (pasada 28):** viviendas aisladas (4 variantes de fachada con portón/zaguán, pirca con acceso de maicillo, pimiento/parrón lateral, galpón ocasional; probabilidad 1/23 por distancia), cuarteles de parronal (24×24, uva madura, plantas en flor, caminos de maicillo 5–7 celdas). Capas `Tilemap_Afueras`, `Tilemap_CaminosAgricolas`, cajas por tramo continuo y módulo sólido en sectores 32×32 (`Afueras_Solidos`).

**Resultado medible (pasada 29):** ~35 cuadras cerradas evaluadas, patio del Pueblito con 336 celdas libres conectadas y 5 mostradores alcanzables (BFS radio 0,35), cobertura periférica >35 % (objetivo <65 % descubierto).

### 2.2 Arte reutilizado y nuevos assets

| Carpeta | Contenido clave |
|---|---|
| `Art/Exterior/Facades` | `facade_casona_colonial_vicuna`, `facade_casona_colonial_blanca`, `facade_pueblito_artesanos_vicuna`, fachadas dedicadas de POI (Municipalidad, Iglesia, Museo Arte Sacro, Pueblito, Casa Cultura, Teatro, Cruz Verde, Hotel Terral). |
| `Art/Environment/SectoresV1` | `relleno_fachada_colonial_balcon`, `_porton`, `_reja`, `_zaguan`, `patio_parron`, `tejado_manzana_arcilla`, `tejado_manzana_ocre`, `pirca_baja_recta`, `pirca_baja_vertical`, `parronal_borde`, `galpon_huerto`. |
| `Resources/Decorations` | `PlazaV2/adoquin`, `decor_arbol_pimiento`, `street_lamp_vicuna`, `decor_banca_vicuna`. |
| `Art/Furniture/Plants` | `plant_lavanda`. |
| `Art/Environment/Manzanas2` (nuevo) | 5 sprites de puestos del Pueblito (ver §2.1). |

Las tiendas (Verdulería Elena, Carnicería Bruno, Panadería Tomás, Condimentos, Pescadería Marina, Quesería Sofía, Bazar Amelia) y las 4 etapas del restaurante conservan sus prefabs y posiciones; el frente del restaurante queda entre Y = −14 y −6 (ancho 10×8).

### 2.3 Interior de manzanas según vista satelital (MANZANAS5)

El análisis de la vista satelital real de Vicuña informa la composición interna de las manzanas residenciales (MANZANAS5):

- **~60 % techos profundos** de teja y plancha (crujías continuas, pocas terrazas transitables).
- **~25 % huertos arbolados densos** (parronales, frutales, sombra continua).
- **~10 % patios pequeños** descubiertos.
- **Estructura de parcela:** cada casa tiene su patio trasero propio, separado del vecino por muros o pircas de piedra.
- **Ausencia de terrazas transitables** en viviendas comunes: la cubierta se resuelve como techo continuo (Tilemap de tejados) sin suelo transitable superior.
- **Implementación pendiente:** reparto de crujías traseras, capas de huerto/techo por parcela, máscara de navegación interior para NPCs y jugador.

MANZANAS5 fue entregada y verificada en Unity el 17-dic. Interior de manzanas con patio propio por casa, muros medianeros y pircas, mezcla de techos ocre y arcilla, 7 plazoletas.

### 2.4 Verificación técnica (compilación y EditMode)

- **Compilador:** Roslyn externo SDK .NET 10.0.401 con referencias Bee (`1900b0aE.dag`), sin analizadores de Unity.
- **Resultado:** `Assembly-CSharp` y `Assembly-CSharp-Editor` terminan con código 0 (0 errores; advertencias CS: 2 en runtime, 20 en editor).
- **EditMode (pasada 27, ejecutada por Claude en sesión licenciada):** 1004 pruebas totales, 1003 passed, **1 falla** (puesto papayas: colisionador desalineado), **0 omitidas**. La falla fue corregida en caliente.
- **EditMode (pasada 28):** 1011 pruebas totales, 1007 passed, **1 falla** (test nuevo de L4-08 con nombre de campo erróneo, corregido por Claude, pendiente de nueva pasada), **3 omitidas** (Radio Elqui en batch: Audius sin ID, stream ccMixter no disponible, audio local inactivo).
- **EditMode (pasada 31, vigente):** 1023 pruebas totales, 1020 passed, **0 fallas**, **3 omitidas** (Radio Elqui en batch).
- **Baseline L0-02:** 1005 pruebas totales, 1002 passed, 0 fallas, 3 omitidas (Radio Elqui).
- **Pruebas nuevas/actualizadas en `VicunaCity2026EditModeTests.cs`:**
  - `Manzanas1_FachadasSolidasFueraDeCalzadaYVereda`
  - `Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral` (ampliada en MANZANAS4 a ≥35 cuadras, ≤35 % tierra por cuadra/tramo)
  - `Manzanas3_TechosConcentradosEnPocosBloquesPorCuadra`
  - `Afueras1_CoberturaYRespetoDeVias` (>100 casas, <65 % descubierto)
  - `RestaurantFrontage_…_NoOldHuertoRemnants`

### 2.5 Capturas de referencia (QA visual)

Ubicadas en `Reports/QA_Capturas/` y `Reports/QA_Arte/`:
- `08_mapa_general.png`, `09_ciudad_general.png`, `11_ciudad_barrios.png`: damero ortogonal, cruces limpios con soleras, fachadas continuadas, patio del Pueblito visible al norte de la plaza.
- `calles_osm_vs_unity.png`: comparativa OSM (izquierda) vs Unity (derecha) validada por Codex.
- Pendiente: capturas a 07:00, 13:00, 19:00, 22:00 en 1920×1080 y 2400×1080 para QA visual final (tarjeta `VDC-L6-07`).

## 3. Fase L6 — Movilidad exterior (VDC-L6-04A, `ENTREGADA_PARA_REVISION`)

### 3.1 Control del jugador en `05_Vicuna`

**Archivo:** `Assets/_Projet/Scripts/Characters/PlayerController.cs` (líneas 22, 113, 357).

- **Velocidad máxima exterior:** 7 unidades/s (serializada).
- **Aceleración exterior:** 42 unidades/s² (serializada).
- **Tiempo a velocidad máxima:** ~0,17 s con entrada plena.
- **Frenado:** inmediato al soltar el control.
- **Interior:** conserva `moveSpeed` por defecto (4,2 unidades/s).
- **Margen de pies:** 0,5 unidades respecto al perímetro urbano (evita quedar "pegado" a colisionadores).

### 3.2 Cámara en exterior

**Archivo:** `Assets/_Projet/Scripts/Input/CameraController2D.cs` (líneas 26, 32, 126, 176, 211, 301, 310, 416).

- **Seguimiento:** centrado en el jugador.
- **Tamaño ortográfico inicial:** 9.
- **Límites de zoom:** `minZoom = 3.5`, `maxZoom = 12` (ciudad).
- **Límites mundiales:** lee las caras internas de los 4 `BoxCollider2D` de `WorldBounds_Vicuna2026`; si falta el perímetro completo, usa límites de respaldo.
- **Clamping interpolado:** la posición interpolada también se acota al cambiar el zoom.
- **Protección de entrada:** ignora input si hay foco de texto o el teléfono está abierto; conserva filtrado táctil de `TouchInputManager`.

### 3.3 Atajo "Volver al restaurante"

**Archivo:** `Assets/_Projet/Scripts/UI/PauseMenuUI.cs` (líneas 27, 34, 114, 196).

- **Disponibilidad:** solo en escena `05_Vicuna`.
- **Ubicación:** botón junto a "Pausa" en el menú de pausa.
- **Activación:** clic, toque, tecla `H`, botón superior derecho del mando (RB/R1).
- **Comportamiento:** sin modal; guarda la partida y llama a `ShopTransitionManager` con retorno frente a la puerta del restaurante (`NPC/RestaurantDoorTrigger.cs:52`). Si falta la puerta, usa el punto exterior predeterminado del gestor.
- **Bloqueos:** deshabilitado durante pausa, transición, escritura o teléfono abierto.

### 3.4 Pruebas EditMode (`L6_04_MovilidadEditModeTests.cs`)

- **Casos:** comparan velocidades/aceleración interior vs exterior; verifican disponibilidad del botón en ciudad, restaurante, tienda y escena vacía; comprueban zoom con límites normales y restringidos.
- **Estado:** compilación Roslyn (SDK 8.0.318, Bee adaptado) exitosa, 0 errores, 22 advertencias totales (ninguna en los 4 archivos modificados). `git diff --check` limpio.
- **Pendiente:** verificación en Play Mode de respuesta de controles, encuadre en bordes y disposición del botón en móvil (20:9). Las pruebas de disponibilidad cubren la condición de creación del botón, no la transición real.

### 3.5 Interacciones de plaza (L6-04B, `ENTREGADA_PARA_REVISION`)

En desarrollo paralelo: interacciones específicas de la plaza Gabriela Mistral.
- **Banca:** sentarse/levantarse con animación y recuperación de energía pasiva.
- **Carrito de mote con huesillo:** compra directa (precio fijo, inventario diario limitado), diálogo de vendedor ambientado, VFX de vapor y partículas de durazno.
- **Integración:** usan el mismo `InteractionPrompt` del sistema general; requieren colliders de zona y nodos de navegación en el patio central de la plaza.

## 4. Fase L6 — Ciclo día/tarde/noche unificado (VDC-L6-06, `ACEPTADA_TECNICA` / `ENTREGADA_PARA_REVISION`)

La unificación del ciclo diario ha completado su implementación técnica base y validación de arte candidato.

### 4.1 Tabla canónica `DayPhaseSchedule` (L6-06-DEV-A y DEV-B, `ACEPTADA_TECNICA`)

Implementada por DeepSeek (D2, D3) y verificada por Dirección:
- **ScriptableObject** `DayPhaseSchedule` con franjas: Madrugada (05:00–08:30), Día (08:30–18:00), Tarde (18:00–20:30), Noche (20:30–05:00).
- **Migración de `Street*Manager`:** campos `openHour`/`closingHour` marcados `[Obsolete] + [HideInInspector]`; lógica de puestos y faroles redirigida a `DayPhaseSchedule.CurrentPhase`.
- **Luz global y tinte:** `DayNightVisualController` interpola `Color` e `intensity` del `Light2D` global sin saltos al cruzar umbrales.
- **Compilación:** 0 errores en `Assembly-CSharp` y `Assembly-CSharp-Editor`.

### 4.2 Variantes horarias de arte (L6-06-ART fase 2, `ACEPTADA` como candidato)

Generadas por Codex y aprobadas por Dirección:
- **12 sprites** de gradación cromática pura (paleta R33) para fachadas, suelos, vegetación y props.
- **0 píxeles de silueta alterados** respecto a los assets base diurnos; solo cambian canales de color.
- **Inventario:** 106 PNG regenerados entre `Art/` y `Resources/` + 12 hojas QA comparativas. Documentados en `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/VariantesHorarias/README.md`.
- **Estado:** arte candidato aprobado visualmente; pendiente integración en `DayPhaseSchedule` (asignación de variante por fase) y bake final en escena.

### 4.3 Pendientes de la fase L6-06

| Tarea | Estado | Tarjeta |
|---|---|---|
| QA visual en 4 horas × 2 resoluciones (07:00, 13:00, 19:00, 22:00) | `POR_TOMAR` | `VDC-L6-07` |
| Integración de variantes horarias en `DayPhaseSchedule` (swap automático) | `POR_TOMAR` | `VDC-L6-06C` (resto) |
| Validación de faroles, ventanas y puestos en cruce de fases y carga de partida | `POR_TOMAR` | `VDC-L6-06C` (resto) |

## 5. Fase L2 — Columna de Progresión (Misiones, Tracker, Celebración)

Todas las tarjetas listadas a continuación fueron **entregadas para revisión el 15-dic (Antigravity)** y **aceptadas técnicamente (compilan 0 errores)** tras revisión de Dirección al reanudar el 17-dic.

| Funcionalidad | Tarjeta(s) | Estado | Detalle clave |
|---|---|---|---|
| **Tracker de misiones HUD** + **Celebración de cobro** | `VDC-L2-07`, `VDC-L2-08` | `ACEPTADA_TECNICA` | Panel lateral colapsable, progreso por objetivo, animación de confeti/monedas al completar; integra `QuestManager.OnQuestCompleted`. |
| **Fuentes de progreso corregidas** (teléfono, `EarnCoins`) | `VDC-L2-05`, `VDC-L2-06` | `ACEPTADA_TECNICA` | `PhoneShopService` y `CoinWallet` emiten eventos `QuestProgress` tipados; tests EditMode cubren compra exprés y venta local. |
| **Tutorial → Capítulo 1** (flujo guiado) | `VDC-L2-03` (implícito en L2-05/06) | `ACEPTADA_TECNICA` | Secuencia de quests encadenadas; desbloquea `Chapter1_01` al cerrar. |

## 6. Fase L3 — Sistemas Vivos (Encargos, Cierre, Milagros, Menú, Recetario, Reputación, Comerciantes)

Todas las tarjetas listadas fueron **entregadas para revisión el 15-dic** (Antigravity, DeepSeek, Codex, OpenCode) y **aceptadas técnicamente (compilan 0 errores)** tras revisión de Dirección al 17-dic.

| Funcionalidad | Tarjeta(s) | Estado | Detalle clave |
|---|---|---|---|
| **Encargos diarios con racha** | `VDC-L3-01`, `VDC-L3-03-DATA` | `ACEPTADA_TECNICA` | Generación procedural por `DailyCommissionGenerator`; racha de 7 días con recompensa exponencial; migración `SaveData` segura, nulls saneados. |
| **Resumen del cierre del día (DaySummaryUI)** | `VDC-L3-03` (Q2) | `ACEPTADA_TECNICA` | Panel abajo-centro, raíz sin `Image` bloqueante, cierre por ESC/✕; muestra ganancias, reputación, encargos, hitos. |
| **Beneficios de comerciantes** | `VDC-L3-04` | `ACEPTADA_TECNICA` | Descuentos escalonados (Bronce/Plata/Oro) por `VendorController`; persistencia en `SaveData.vendorBenefits`. |
| **Hitos de reputación** | `VDC-L3-05` | `ACEPTADA_TECNICA` | Umbrales 100/250/500/1000/2000; desbloquean recetas, slots de ayudante, skins de delantal; evento `ReputationMilestoneReached`. |
| **Milagros: enseñanza de Don Mateo** + **App en teléfono** | `VDC-L3-07d`, `VDC-L3-07e`, `VDC-L3-07i`, `VDC-L3-07b` | `ACEPTADA_TECNICA` | HUD `MiracleLessonHUD` (RectMask2D, R27) muestra pasos; app `MiracleApp` en teléfono equipa milagro activo; íconos 19 PNG (PPU16, Point, GUID únicos). |
| **Menú por franja horaria** | `VDC-L3-08` | `ACEPTADA_TECNICA` | `MenuByPhaseSO` ligado a `DayPhaseSchedule`; transiciones suaves al cruzar fases; fallback a menú base si falta franja. |
| **Recetario (Recetario V1)** | `VDC-L3-09`, `VDC-L3-13` | `ACEPTADA` (Codex) / `ACEPTADA_TECNICA` (DeepSeek D10) | Documento `RECETARIO_V1.md` aceptado; implementación `RecipeBookUI` con filtros, favoritos, búsqueda; `RecipeSimulator` para validación de coste/tiempo. |
| **Simulador de recetas** | `VDC-L3-11` | `ACEPTADA_TECNICA` | `RecipeSimulator` en EditMode: valida ingredientes, estaciones, tiempo, coste, beneficio; 0 errores csproj. |

## 7. Fase L4 — Auditoría v2, Lote A y Pulido (VDC-L4-08, `ENTREGADA_PARA_REVISION`)

Revisión estática de 11 UAT del lote A (pérdida de dinero, bloqueos, controles). Rutas base: `Assets/_Projet/Scripts/`.

| UAT | Estado | Evidencia (archivo:línea) | Test / Comprobación |
|---|---|---|---|
| **UAT-003** | **CERRADO** | `Input/CameraController2D.cs:183-205` bloquea rueda con teléfono abierto. `Input/TouchInputManager.cs:118,253-261,359,512-520` comprueba teléfono y origen sobre UI antes de paneo. | Cobertura en código actual. |
| **UAT-007** | **REQUIERE_PLAYMODE** | `UI/PauseMenuUI.cs:640-670` guarda, vuelve, alterna ventana y sale. `UI/MainMenuController.cs:109-157,487-491` carece de selector y cierra opciones sin guardar explícitamente. | Validar ventana nativa, Alt+Enter, retorno y salida en Windows standalone. |
| **UAT-016** | **CERRADO** | `UI/FrenzyUI.cs:48-56,298-303,354-369` oculta ambos paneles y detiene rutinas al cesar frenesí. | Sin cambio. |
| **UAT-017** | **CERRADO** | `Managers/CustomerManager.cs:37-41,215-242` gracia 3 s, máx. 2 clientes en 30 s, probabilidad grupo 0 en esa ventana. | Sin cambio. |
| **UAT-018** | **REQUIERE_PLAYMODE** | `Customers/CustomerController.cs:72-76,1142-1146` usa cocción y margen sin computar etapas previas (descongelado, lavado, preparación, trayectos). | Cronometrar pedidos iniciales sin ayudante. |
| **UAT-021** | **REQUIERE_PLAYMODE** | `Customers/CustomerController.cs:969-978,1008,2131-2135` distingue asiento individual/grupo y retira si falla salida. `Core/RestaurantBootstrap.cs:1270-1278` deshabilita colisiones. | Seguir grupos al sentarse/salir, bloquear salida, comprobar fachadas activas. |
| **UAT-030** | **REQUIERE_PLAYMODE** | `Cooking/CookingStation.cs:118-139` y `Environment/DayNightVisualController.cs:481-493` protegen orden de luz. `Resources/Stations/station_horno_industrial.asset:15` enlaza sprite con alfa 0 en (32,36) y (32,38), origen sup. izq. | `Core/Editor/Protocol26Uat.cs:1015-1025` caso 4.4; revisar piso visible en captura. |
| **UAT-032** | **CORREGIDO** | `Building/BuildManager.cs:887-889,1786-1788` copia escala raíz del prefab al actualizar vista previa y restaura escala unitaria si falta. Se conserva `Building/KitchenFurniturePresentation.cs:89-95`. | Test nuevo `UAT032_VistaPreviaRespetaEscalaYLaRestableceSinPrefab`. |
| **UAT-037** | **REQUIERE_PLAYMODE** | `Core/RestaurantBootstrap.cs:1270-1278,1875-1895` desactiva colisiones y crea sillas sin colisionador explícito. `Urban/VicunaCityWorldManager.cs:121-156,582-590,1121-1201`, `Urban/PlazaGabrielaMistralManager.cs:175-190`, `Urban/CityPropColliderBootstrap.cs:54-99` no garantizan cobertura conjunta. | Inspeccionar colisionadores efectivos tras carga; probar sillas, memorial, estatua, señales, bolardos, fachadas sin bloquear accesos. |
| **UAT-043** | **CERRADO** | `ScriptableObjects/IngredientSO.cs:118` excluye `Descompuesto`. `Phone/PhoneShopService.cs:59`, `UI/MarketUI.cs:274,337,429,472`, `NPC/VendorController.cs:295` aplican filtro. | Sin cambio. |
| **UAT-049** | **CORREGIDO** | `Phone/PhoneShopService.cs:102-115,143-191,213-226,286-359,458-493` protección contra reentrada, restaura saldo sin ingreso, emite progreso por línea tras guardar. Exprés valida cobro y revierte plazo, estado y saldo si falla guardado. | `UAT049_EnvioExpresRevierteSaldoEstadoYPlazoSiFallaGuardado` + regresión `Core/Editor/PhoneCheckoutTransactionEditModeTests.cs:191`. |

**Nuevas pruebas EditMode:** `Core/Editor/L4_08_LoteAEditModeTests.cs` (incluye tests de UAT-032 y UAT-049).  
**Compilación Roslyn (externo, Bee actualizado):** `Assembly-CSharp` y `Assembly-CSharp-Editor` código 0, 0 errores, advertencias presentes.  
**Ejecución Unity/EditMode completa Lote A:** **PENDIENTE** (Claude a cargo según bitácora; pasada 28 mostró 1 falla en test nuevo de L4-08 por nombre de campo, corregido en código, pendiente re-ejecución).

### 7.1 Otras tarjetas L4 entregadas/aceptadas (15-16 dic)

| Funcionalidad | Tarjeta | Estado | Nota |
|---|---|---|---|
| **Pasada móvil (L4-03)** | `VDC-L4-03` | `ACEPTADA_TECNICA` | TouchInputManager, joystick virtual, botones contextuales, safe area; compila 0 errores. |
| **Grupos grandes (≥5 en mesas largas)** | `VDC-L4-09` | `ACEPTADA_TECNICA` | `GroupSeatingResolver` con mesas 2×6 y 2×8; formación en U; compila 0 errores (DeepSeek). |
| **Grilla de construcción + validación fantasma** | `VDC-L4-10` | `ACEPTADA_TECNICA` | `BuildGridOverlay` (toggle G), `GhostValidator` (verde/rojo), snap a 0,5u; compila 0 errores (Antigravity). |
| **Primer ayudante: silueta, diálogo, bug prefab tarjetas** | `VDC-L4-11` | `ACEPTADA_TECNICA` | Silueta negra (`CandidateSilhouetteImage`, `color=Color.black`, `preserveAspect=true`) en modal de invitación; diálogo ramificado; fix prefab tarjetas `AssistantCard` (missing refs). Compila 0 errores. |
| **Suite verde (7 tests fallando desde cc02e72a)** | `VDC-L4-12` | `ACEPTADA_TECNICA` | OpenCode: 7 tests restaurados a verde (aislamiento de estado, mocks de `Time`, `Input`, `SceneManager`); compila 0 errores. |

## 8. Fase L0 — Entorno que funciona

### 8.1 Corrección de rutas en scripts de build/pruebas (VDC-L0-01, `ACEPTADA_TECNICA`)

- **Problema:** 28 scripts `.ps1`/`.bat` en la raíz, `Assembly-CSharp.csproj` y §11.2 del protocolo usaban `D:\escritorio\My project` (ruta inexistente). El proyecto real está en `D:\escritorio\juego creado\My project`.
- **Solución:** los scripts resuelven la ruta con `$PSScriptRoot` (PowerShell) / `%~dp0` (Batch) en lugar de ruta fija. Se corrigió §11.2 del protocolo y la guía de pruebas.
- **Aceptación técnica:** `grep "escritorio\\My project"` = 0 en scripts activos; un script focal corre de punta a punta.

### 8.2 Regeneración de `.csproj` y baseline EditMode (VDC-L0-02, `ACEPTADA`)

- **Acción:** Claude abrió el proyecto en **Unity 6000.6.2f1** desde la ruta correcta, forzó regeneración de `.csproj` y ejecutó la suite EditMode completa.
- **Resultado baseline (diciembre):** 1005 pruebas totales, 1002 passed, 0 failed, 3 skipped (Radio Elqui). `dotnet build` de runtime y editor en **0 errores sin copias temporales**.
- **Artefactos:** XML, log y capturas publicados como baseline de diciembre.

## 9. Estado consolidado y pendientes críticos

| Funcionalidad | Estado | Referencia (ID de tarjeta) |
|---|---|---|
| Corrección de rutas en 28 scripts build/pruebas y protocolo | `ACEPTADA_TECNICA` | `VDC-L0-01` |
| Regeneración `.csproj` + baseline EditMode (1002/1005 pass) | `ACEPTADA` | `VDC-L0-02` |
| Generador urbano unificado (CALLES2 → MANZANAS1–4, AFUERAS1) | `ENTREGADA_PARA_REVISION` (bake + EditMode pass) | `VDC-L6-01` a `VDC-L6-03` |
| Assets nuevos: 5 sprites puestos Pueblito (Manzanas2) | `ENTREGADA_PARA_REVISION` | Parte de `VDC-L6-02` / `MANZANAS2` |
| Interior de manzanas (vista satelital: 60% techos, 25% huertos, 10% patios, muros/pircas) | `ENTREGADA` | `MANZANAS5` |
| Movilidad exterior: velocidad, aceleración, frenado, margen pies | `ENTREGADA_PARA_REVISION` | `VDC-L6-04A` |
| Cámara exterior: seguimiento, zoom 3.5–12, límites WorldBounds, clamping interpolado | `ENTREGADA_PARA_REVISION` | `VDC-L6-04A` |
| Atajo "Volver al restaurante" en menú pausa (solo 05_Vicuna) | `ENTREGADA_PARA_REVISION` | `VDC-L6-04A` |
| Interacciones plaza: banca y carrito mote con huesillo | `ENTREGADA_PARA_REVISION` | `VDC-L6-04B` |
| Pruebas EditMode movilidad (3 pruebas, 6 casos) | `ENTREGADA_PARA_REVISION` | `L6_04_MovilidadEditModeTests.cs` |
| Ciclo día/tarde/noche unificado: tabla canónica `DayPhaseSchedule` | `ACEPTADA_TECNICA` | `VDC-L6-06-DEV-A/B` |
| Variantes horarias arte (12 sprites, 0 px silueta alterados) | `ACEPTADA` (candidato) | `VDC-L6-06-ART fase 2` |
| Integración variantes en `DayPhaseSchedule` + QA visual 4h×2res | `POR_TOMAR` | `VDC-L6-06C`, `VDC-L6-07` |
| Rutas peatonales curadas, misiones en plaza | `POR_TOMAR` | `VDC-L6-05` |
| Auditoría v2 Lote A: UAT-003, 016, 017, 032, 043, 049 | `CERRADO` / `CORREGIDO` (código) | `VDC-L4-08` |
| Auditoría v2 Lote A: UAT-007, 018, 021, 030, 037 | `REQUIERE_PLAYMODE` | `VDC-L4-08` |
| Nuevas pruebas EditMode Lote A (`L4_08_LoteAEditModeTests.cs`) | `ENTREGADA_PARA_REVISION` (compilación OK) | `VDC-L4-08` |
| Ejecución Unity/EditMode completa Lote A | `PENDIENTE` (Claude) | `VDC-L4-08` |
| Tracker misiones HUD + celebración cobro | `ACEPTADA_TECNICA` | `VDC-L2-07`, `VDC-L2-08` |
| Encargos diarios con racha | `ACEPTADA_TECNICA` | `VDC-L3-01`, `L3-03-DATA` |
| Cierre del día (DaySummaryUI) | `ACEPTADA_TECNICA` | `VDC-L3-03` (Q2) |
| Beneficios comerciantes | `ACEPTADA_TECNICA` | `VDC-L3-04` |
| Hitos reputación | `ACEPTADA_TECNICA` | `VDC-L3-05` |
| Milagros: enseñanza Don Mateo + app teléfono | `ACEPTADA_TECNICA` | `VDC-L3-07d/e/i/b` |
| Menú por franja horaria | `ACEPTADA_TECNICA` | `VDC-L3-08` |
| Recetario + Simulador | `ACEPTADA` / `ACEPTADA_TECNICA` | `VDC-L3-09`, `L3-11`, `L3-13` |
| Pasada móvil | `ACEPTADA_TECNICA` | `VDC-L4-03` |
| Grupos grandes (≥5) | `ACEPTADA_TECNICA` | `VDC-L4-09` |
| Grilla construcción + fantasma | `ACEPTADA_TECNICA` | `VDC-L4-10` |
| Primer ayudante (silueta, diálogo, prefab) | `ACEPTADA_TECNICA` | `VDC-L4-11` |
| Suite verde (7 tests) | `ACEPTADA_TECNICA` | `VDC-L4-12` |
| Trazabilidad con 3 documentos Word del propietario | `ACEPTADA_TECNICA` (solo lectura) | `VDC-L1-04` |
| Prueba humana 30 min (PC/móvil) | `POR_TOMAR` | `VDC-L1-01` |
| PlayMode "primera sesión" save aislado | `POR_TOMAR` | `VDC-L1-02` |
| Verificación PlayMode parcelas iniciales, mentor, 11 UAT P0 | `POR_TOMAR` | `VDC-L1-03` |
| MANZANAS4 (ampliación casco urbano, vía Independencia) | `ENTREGADA` | `VDC-L6-03` (pasada 29) |

---

**Nota final:** Este capítulo cierra el registro técnico del 15–17 de diciembre de 2026. La siguiente ventana de desarrollo (S2, 22–28 dic) debe atacar el camino crítico: **Fase L6-06C (integración variantes horarias + QA visual L6-07)**, **Fase L4-08 (PlayMode lote A completo)**, **Fase L6-04B (interacciones plaza)**, **Fase L6-05 (misiones en plaza)**, **MANZANAS5 (interior real de manzanas)** y **Fase L1-01/02/03 (pruebas humanas y PlayMode de arranque)**, según el orden de ejecución del §5 del Plan de Lanzamiento.

## 10. Decisión de lanzamiento (17-dic)

El primer lanzamiento se centra en el restaurante; el mapa de la ciudad queda bloqueado con aviso Próximamente mientras el jugador gana experiencia; la forma de apertura (por nivel o por actualización) está por decidir. En paralelo: rediseño de 8 estaciones de cocina con estilo coherente apoyadas al piso y auditoría de frames de los personajes (0 frames vacíos, 24 candidatos a corrección por direcciones invertidas, saltos de escala y cortes de cabeza).