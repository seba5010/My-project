# Capítulo 64: Vicuña Viva — Plaza, Movilidad, Ciclo Diurno Unificado y Auditoría de Jugabilidad

## 1. Contexto y alcance del capítulo

Este capítulo documenta las nuevas funcionalidades de jugabilidad, ciudad, interfaz y ciclo día/noche desarrolladas entre el 15 y el 17 de diciembre de 2026 para *Villa del Chef*. El trabajo se enmarca en el **Plan de Lanzamiento: Jugabilidad, Misiones y Retención** (versión 2026-12-15) y abarca avances en tres frentes críticos:

- **Fase L6 (Vicuña viva):** composición y horneado de la plaza Gabriela Mistral y su entorno urbano (calles, manzanas, afueras), movilidad exterior del jugador (velocidad, cámara, atajo "volver al restaurante") y unificación del ciclo día/tarde/noche.
- **Fase L4 (Pulido y bugs):** auditoría estática del Lote A de la Auditoría v2 (UAT-003, 007, 016, 017, 018, 021, 030, 032, 037, 043, 049) con correcciones de código y nuevas pruebas EditMode.
- **Infraestructura (Fase L0):** corrección de la ruta del proyecto en los 28 scripts de build/pruebas y regeneración de los `.csproj` para que el entorno compile sin copias temporales.

No se incluyen funcionalidades de la Columna de Progresión (Fase L2), encargos diarios (L3-01), cierre del día (L3-03), milagros (L3-07) ni recetario (L3-09), pues sus tarjetas permanecen en estado `POR_TOMAR` a 17 de diciembre.

## 2. Fase L6 — Vicuña viva: plaza, calles, manzanas y afueras

### 2.1 Generador único: `PlazaCompositionBuilder.VicunaCity2026.cs`

Toda la geometría urbana de la escena `05_Vicuna.unity` se produce en una única pasada del editor mediante `BuildVicunaCity2026Batch`. El generador (`Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs`) ejecuta, en orden:

1. **CALLES2 (pasada 24):** trama vial ortogonal a partir de datos OSM, con poda de extremos libres (umbral 6 casillas), solera en esquinas en L y filtrado de vías de servicio y pasajes de tierra sin conexión pavimentada.
2. **MANZANAS1 (pasada 25):** identificación de componentes cerradas de suelo entre vías, reserva de tiendas y hitos (POI), encaje de módulos de fachada (casonas coloniales, rellenos con balcón, portón, reja, zaguán, parrón) y plantaciones de pimiento (10×10 celdas). Se eliminó la casona suelta heredada `Casona_Colonial_1`.
3. **MANZANAS2 (pasada 26):** patio del Pueblito Artesanal (zaguán X 50–52, Y 57–64; patio 30×22 en X [36,66), Y [64,86)), cinco talleres con toldo y mercancía (telar, greda, papayas, pisco con dulces, lapislázuli), adoquín perimetral, pimiento central, bancas, faroles y macetas de lavanda. Se crearon cinco sprites nuevos en `Art/Environment/Manzanas2/` (`puesto_telares`, `puesto_greda`, `puesto_papayas`, `puesto_pisco_dulces`, `puesto_lapislazuli`) a 96×80, PPU 16, Point, sin compresión.
4. **MANZANAS3 (pasada 27):** reparto por turnos de crujías frontales y alas laterales sobre los frentes registrados en MANZANAS1; techos concentrados en pocos bloques por cuadra (máx. 9 componentes, ≥80 % de superficie en los 4 mayores). Suelo privado con adoquín teñido de greda en Tile independiente. Sin arte nuevo.
5. **MANZANAS4 (pasada 29):** ampliación del casco urbano a `[-100,210) × [-95,194)` para incluir la vía Independencia y cuadras al norte (Y 99–189). Hilera de solares en `[200,210) × [-85,190)`. Cenefa de adoquín gris/azulado, dos bancas, dos maceteros de lavanda y dos faroles en el Pueblito.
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

### 2.3 Verificación técnica (compilación y EditMode)

- **Compilador:** Roslyn externo SDK .NET 10.0.401 con referencias Bee (`1900b0aE.dag`), sin analizadores de Unity.
- **Resultado:** `Assembly-CSharp` y `Assembly-CSharp-Editor` terminan con código 0 (0 errores; advertencias CS: 2 en runtime, 20 en editor).
- **EditMode (pasada 29, ejecutada por Claude en sesión licenciada):** 1006 pruebas totales, 1003 passed, 0 failed, 3 skipped (Radio Elqui: Audius sin ID, stream ccMixter no disponible, audio local inactivo en batch).
- **Pruebas nuevas/actualizadas en `VicunaCity2026EditModeTests.cs`:**
  - `Manzanas1_FachadasSolidasFueraDeCalzadaYVereda`
  - `Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral` (ampliada en MANZANAS4 a ≥35 cuadras, ≤35 % tierra por cuadra/tramo)
  - `Manzanas3_TechosConcentradosEnPocosBloquesPorCuadra`
  - `Afueras1_CoberturaYRespetoDeVias` (>100 casas, <65 % descubierto)
  - `RestaurantFrontage_…_NoOldHuertoRemnants`

### 2.4 Capturas de referencia (QA visual)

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

## 4. Fase L6 — Ciclo día/tarde/noche unificado (pendiente, tarjeta `VDC-L6-06`)

Según el Plan de Lanzamiento (§9.6), **la unificación del ciclo diario sigue pendiente** (estado `POR_TOMAR`). La situación actual (diagnosticada en D6 y §9.6 del plan):

- **Fragmentación:** 5 controladores + `Light2D` dentro de 4 managers de calles (`Street*Manager`).
- **Desacuerdo de hora de tarde:** R21 (regla de calles) inicia la tarde a las 17:00; R33 (regla de iluminación) a las 18:00.
- **Decisión por defecto (propietario, 2026-12-15):** usar R33 como tabla canónica:
  - Madrugada: 05:00–08:30
  - Día: 08:30–18:00
  - Tarde: 18:00–20:30
  - Noche: 20:30–05:00
- **Estados de puestos (R21, se mantienen):** 20:30–23:30 cerrados con luz; 23:30–05:00 cerrados a oscuras.
- **Entregable `VDC-L6-06`:** una sola tabla canónica `DayPhaseSchedule` leída por todos los sistemas; luz global y tinte interpolan sin saltos; faroles, ventanas y puestos cambian a la hora correcta; Codex genera variantes horarias faltantes (gradación cromática pura, R33). Tests a 07:00, 13:00, 19:00, 22:00, 02:00 y cruce de medianoche/carga de partida. Cubre UAT-038 y UAT-039.

**Nota:** La parte A de movilidad (`VDC-L6-04A`) no incluye rutas peatonales curadas, interacciones en plaza (sentarse, comprar mote con huesillo) ni misiones que lleven a la plaza (`VDC-L6-05`), que permanecen en `POR_TOMAR`.

## 5. Fase L4 — Auditoría v2, Lote A (VDC-L4-08, revisión estática 17-dic)

Revisión estática de 11 UAT del lote A (pérdida de dinero, bloqueos, controles). Rutas base: `Assets/_Projet/Scripts/`.

| UAT | Estado | Evidencia (archivo:línea) | Test / Comprobación manual |
|---|---|---|---|
| **UAT-003** | **CERRADO** | `Input/CameraController2D.cs:183-205` bloquea rueda con teléfono abierto. `Input/TouchInputManager.cs:118,253-261,359,512-520` comprueba teléfono y origen sobre UI antes de paneo (ambas rutas). | Sin cambio; cobertura en código actual. |
| **UAT-007** | **REQUIERE_PLAYMODE** | `UI/PauseMenuUI.cs:640-670` guarda, vuelve, alterna ventana y sale. `UI/MainMenuController.cs:109-157,487-491` carece de selector y cierra opciones sin guardar explícitamente. | Validar ventana nativa, Alt+Enter, retorno y salida en Windows standalone fuera del Editor. |
| **UAT-016** | **CERRADO** | `UI/FrenzyUI.cs:48-56,298-303,354-369` oculta ambos paneles y detiene rutinas al cesar frenesí. | Sin cambio. |
| **UAT-017** | **CERRADO** | `Managers/CustomerManager.cs:37-41,215-242` gracia 3 s, máx. 2 clientes en 30 s, probabilidad grupo 0 en esa ventana. | Sin cambio. |
| **UAT-018** | **REQUIERE_PLAYMODE** | `Customers/CustomerController.cs:72-76,1142-1146` usa cocción y margen sin computar etapas previas (descongelado, lavado, preparación, trayectos). | Cronometrar pedidos iniciales sin ayudante. |
| **UAT-021** | **REQUIERE_PLAYMODE** | `Customers/CustomerController.cs:969-978,1008,2131-2135` distingue asiento individual/grupo y retira si falla salida. `Core/RestaurantBootstrap.cs:1270-1278` deshabilita colisiones. | Seguir grupos al sentarse/salir, bloquear salida, comprobar fachadas activas. |
| **UAT-030** | **REQUIERE_PLAYMODE** | `Cooking/CookingStation.cs:118-139` y `Environment/DayNightVisualController.cs:481-493` protegen orden de luz. `Resources/Stations/station_horno_industrial.asset:15` enlaza sprite con alfa 0 en (32,36) y (32,38), origen sup. izq. | `Core/Editor/Protocol26Uat.cs:1015-1025` caso 4.4; revisar piso visible en captura (proporción no descarta huecos). |
| **UAT-032** | **CORREGIDO** | `Building/BuildManager.cs:887-889,1786-1788` copia escala raíz del prefab al actualizar vista previa y restaura escala unitaria si falta. Se conserva `Building/KitchenFurniturePresentation.cs:89-95`. | Test nuevo `UAT032_VistaPreviaRespetaEscalaYLaRestableceSinPrefab`. |
| **UAT-037** | **REQUIERE_PLAYMODE** | `Core/RestaurantBootstrap.cs:1270-1278,1875-1895` desactiva colisiones y crea sillas sin colisionador explícito. `Urban/VicunaCityWorldManager.cs:121-156,582-590,1121-1201`, `Urban/PlazaGabrielaMistralManager.cs:175-190`, `Urban/CityPropColliderBootstrap.cs:54-99` no garantizan cobertura conjunta. | Inspeccionar colisionadores efectivos tras carga; probar sillas, memorial, estatua, señales, bolardos, fachadas sin bloquear accesos. |
| **UAT-043** | **CERRADO** | `ScriptableObjects/IngredientSO.cs:118` excluye `Descompuesto`. `Phone/PhoneShopService.cs:59`, `UI/MarketUI.cs:274,337,429,472`, `NPC/VendorController.cs:295` aplican filtro. | Sin cambio. |
| **UAT-049** | **CORREGIDO** | `Phone/PhoneShopService.cs:102-115,143-191,213-226,286-359,458-493` protección contra reentrada, restaura saldo sin ingreso, emite progreso por línea tras guardar. Exprés valida cobro y revierte plazo, estado y saldo si falla guardado. | `UAT049_EnvioExpresRevierteSaldoEstadoYPlazoSiFallaGuardado` + regresión `Core/Editor/PhoneCheckoutTransactionEditModeTests.cs:191`. |

**Nuevas pruebas EditMode:** `Core/Editor/L4_08_LoteAEditModeTests.cs` (incluye los tests de UAT-032 y UAT-049).  
**Compilación Roslyn (externo, Bee actualizado):** `Assembly-CSharp` y `Assembly-CSharp-Editor` código 0, 0 errores, advertencias presentes.  
**Ejecución Unity/EditMode:** **pendiente** (Claude a cargo según bitácora).

## 6. Fase L0 — Entorno que funciona (VDC-L0-01 y VDC-L0-02)

### 6.1 Corrección de rutas en scripts de build/pruebas (VDC-L0-01, `ACEPTADA_TECNICA`)

- **Problema:** 28 scripts `.ps1`/`.bat` en la raíz, `Assembly-CSharp.csproj` y §11.2 del protocolo usaban `D:\escritorio\My project` (ruta inexistente). El proyecto real está en `D:\escritorio\juego creado\My project`.
- **Solución:** los scripts resuelven la ruta con `$PSScriptRoot` (PowerShell) / `%~dp0` (Batch) en lugar de ruta fija. Se corrigió §11.2 del protocolo y la guía de pruebas.
- **Aceptación técnica:** `grep "escritorio\\My project"` = 0 en scripts activos; un script focal corre de punta a punta.

### 6.2 Regeneración de `.csproj` y baseline EditMode (VDC-L0-02, `ACEPTADA`)

- **Acción:** Claude abrió el proyecto en **Unity 6000.6.2f1** desde la ruta correcta, forzó regeneración de `.csproj` y ejecutó la suite EditMode completa.
- **Resultado baseline (diciembre):** 1005 pruebas totales, 1002 passed, 0 failed, 3 skipped (Radio Elqui). `dotnet build` de runtime y editor en **0 errores sin copias temporales**.
- **Artefactos:** XML, log y capturas publicados como baseline de diciembre.

## 7. Integración con la Columna de Progresión (Fase L2) — Estado actual

Todas las tarjetas de la **Fase L2 (Columna de misiones coherente)** permanecen en `POR_TOMAR` a 17-dic, salvo `L2-01` y `L2-02` (`ACEPTADA_TECNICA`). Por tanto, **no hay cambios en `QuestSO`, `QuestManager`, tracker HUD, celebración de cobro, tutorial→Capítulo 1, ni corrección de fuentes de progreso (teléfono, `EarnCoins`)** en este período. Lo documentado aquí es exclusivamente infraestructura, ciudad, movilidad y auditoría de bugs.

## 8. Estado y pendientes

| Funcionalidad | Estado | Referencia (ID de tarjeta) |
|---|---|---|
| Corrección de rutas en 28 scripts build/pruebas y protocolo | `ACEPTADA_TECNICA` | `VDC-L0-01` |
| Regeneración `.csproj` + baseline EditMode (1002/1005 pass) | `ACEPTADA` | `VDC-L0-02` |
| Generador urbano unificado (CALLES2 → MANZANAS1–4, AFUERAS1) | `ENTREGADA_PARA_REVISION` (bake + EditMode pass) | `VDC-L6-01` a `VDC-L6-03` (implícito en pasadas 24–29) |
| Assets nuevos: 5 sprites puestos Pueblito (Manzanas2) | `ENTREGADA_PARA_REVISION` | Parte de `VDC-L6-02` / `MANZANAS2` |
| Movilidad exterior: velocidad, aceleración, frenado, margen pies | `ENTREGADA_PARA_REVISION` | `VDC-L6-04A` |
| Cámara exterior: seguimiento, zoom 3.5–12, límites WorldBounds, clamping interpolado | `ENTREGADA_PARA_REVISION` | `VDC-L6-04A` |
| Atajo "Volver al restaurante" en menú pausa (solo 05_Vicuna) | `ENTREGADA_PARA_REVISION` | `VDC-L6-04A` |
| Pruebas EditMode movilidad (3 pruebas, 6 casos) | `ENTREGADA_PARA_REVISION` | `L6_04_MovilidadEditModeTests.cs` |
| Ciclo día/tarde/noche unificado (tabla canónica, interpolación, variantes horarias) | `POR_TOMAR` | `VDC-L6-06` |
| Rutas peatonales curadas, interacciones plaza, misiones en plaza | `POR_TOMAR` | `VDC-L6-04` (resto), `VDC-L6-05` |
| QA visual comparativo 4 horas × 2 resoluciones | `POR_TOMAR` | `VDC-L6-07` |
| Auditoría v2 Lote A: UAT-003, 016, 017, 032, 043, 049 | `CERRADO` / `CORREGIDO` (código) | `VDC-L4-08` |
| Auditoría v2 Lote A: UAT-007, 018, 021, 030, 037 | `REQUIERE_PLAYMODE` | `VDC-L4-08` |
| Nuevas pruebas EditMode Lote A (`L4_08_LoteAEditModeTests.cs`) | `ENTREGADA_PARA_REVISION` (compilación OK) | `VDC-L4-08` |
| Ejecución Unity/EditMode completa Lote A | `PENDIENTE` (Claude) | `VDC-L4-08` |
| Columna de Progresión (QuestSO, QuestManager, tracker, datos misiones) | `POR_TOMAR` | `VDC-L2-01` a `VDC-L2-08` |
| Encargos diarios, cierre del día, milagros, recetario, menú por franja | `POR_TOMAR` | `VDC-L3-01`, `L3-03`, `L3-07`, `L3-09`, `L3-08` |
| Primer ayudante (silueta, diálogo, bug prefab tarjetas) | `POR_TOMAR` | `VDC-L4-11` |
| Construcción: grilla visible y validación fantasma | `POR_TOMAR` | `VDC-L4-10` |
| Grupos ≥5 en mesas largas | `POR_TOMAR` | `VDC-L4-09` |
| Suite verde (7 tests fallando desde cc02e72a) | `POR_TOMAR` | `VDC-L4-12` |
| Trazabilidad con 3 documentos Word del propietario | `ACEPTADA_TECNICA` (solo lectura) | `VDC-L1-04` |
| Prueba humana 30 min (PC/móvil) | `POR_TOMAR` | `VDC-L1-01` |
| PlayMode "primera sesión" save aislado | `POR_TOMAR` | `VDC-L1-02` |
| Verificación PlayMode parcelas iniciales, mentor, 11 UAT P0 | `POR_TOMAR` | `VDC-L1-03` |

---

**Nota final:** Este capítulo cierra el registro técnico del 15–17 de diciembre de 2026. La siguiente ventana de desarrollo (S2, 22–28 dic) debe atacar el camino crítico: **Fase L2 (columna de misiones)**, **Fase L6-06 (ciclo diurno unificado)**, **Fase L4-08 (PlayMode lote A)** y **Fase L1-01 (prueba humana)**, según el orden de ejecución del §5 del Plan de Lanzamiento.