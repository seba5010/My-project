# MATRIZ_TRAZABILIDAD_GRAVITAS.md — Villa del Chef

> **Documento Oficial de Trazabilidad, Requisitos y Verificación QA**
> **Proyecto**: Villa del Chef
> **Baseline de Auditoría**: Commit `cd2cf89365cd5ee320c15bac90f5e8ecc70cd8f2` / HEAD `feature/gravitas-full-integration`
> **Fuentes de Verdad**: `Villa_del_Chef_GDD.docx`, `Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1.docx`, `AGENTS.md`.

---

> ## Corte 2026-10-20 — Addendum de trazabilidad (VDC-DOC-001)
>
> **Naturaleza:** addendum aditivo. El baseline `cd2cf893` / `feature/gravitas-full-integration` y las matrices A01–A20, C01–C60 y T01–T33 son históricos; no se borraron ni reescribieron. Este bloque fija qué sigue siendo válido, qué quedó obsoleto y qué no se re-ejecutó.
>
> **Baseline vigente:** `main`, HEAD `b4a370d4` (2026-10-20 00:17 -03), worktree con evidencia de build/QA sin commitear al abrir la tarjeta.
>
> ### Evidencia observada
>
> | Hecho | Resultado | Evidencia |
> |---|---|---|
> | Build Windows x64 | `Succeeded`; 0 errores; 7 warnings; 426 archivos; 841.267.346 bytes; `Development Build` | `Logs/QA_Build_20261020/Build_Status_Final.json`; `QA/Build/Windows_20261020/build_summary.json` |
> | EditMode completo | 117/117 PASS; 0 failed; 0 skipped; 15 fixtures | `Logs/QA_Build_20261020/EditMode_Status.json` |
> | Arranque del `.exe` | `00_Boot` → `01_MainMenu` PASS; `Player.log` sin excepciones | `QA/Build/Windows_20261020/` |
> | Play Mode E2E | `NOT_RUN` | `VDC-G1-001` |
> | Android físico | `NOT_RUN` | `VDC-ANDROID-001` |
> | 59 pruebas ambientales | `NOT_RUN` | `VDC-QA-AMBIENT-001` |
> | Auditoría de GUID | `VDC-CLEAN-001` (2026-10-20): `10.878` `.meta`, 0 faltantes, 0 huérfanos, 0 GUID duplicados, 0 malformados | `QA/Clean/Agente-CLEAN/20261020/verificacion_metas.json` |
>
> ### Correcciones por sección
>
> | Sección | Afirmación histórica | Estado verificado 2026-10-20 | Disposición |
> |---|---|---|---|
> | Encabezado | Baseline `cd2cf893`, rama `feature/gravitas-full-integration` | El repositorio está en `main`, HEAD `b4a370d4` | Baseline histórico; no usar para certificar el árbol actual |
> | A01–A20 | Todos "Verificado" | No re-ejecutados en bloque. Cobertura parcial vigente: grupos 10, servicio 10, cocina 6, guardado 11, construcción 7, órdenes 9+9, teléfono 8 | "Verificado" = en su baseline; indicar suite y fecha al citarlos |
> | Sección 3 | "Biblioteca de 50 preparaciones" | 108 `RecipeSO`; auditoría `VDC-RECIPE-DATA-001-OC`: 0 errores, 33 advertencias, 31 informativos | 50 es histórico; el catálogo vigente es 108 |
> | C36–C40 | Clientes y grupos "Verificado" | Implementado; 10 pruebas de grupo dentro de los 117 y `VDC-ORD-011-NV` `ACEPTADA_TECNICA` | Válido como EditMode; Play visual en `VDC-ORD-016` |
> | C51–C55 | Reloj de mundo y 7 franjas "Verificado" | `WorldClockManager` existe; **no** hay fixture de reloj en los 117 | `IMPLEMENTADO`, no re-verificado en este corte |
> | C56–C58 | "Frenesí & Milagros ... `FrenzyManager.cs`, `MiraclesManager.cs`" | `FrenzyManager` existe. **`MiraclesManager` no existe** (0 coincidencias en código/assets) | Frenesí: implementado. Milagros: `NO IMPLEMENTADO` (`VDC-MIRACLES-001`) |
> | C59–C60 | Versionado "v1→v2→v3" | `SaveManager.CURRENT_SAVE_VERSION = 11`; `SaveData.saveVersion = 8` por defecto | Versión obsoleta |
> | Sección 5 | "100% de Pruebas Ejecutadas Aprobadas" | Cierto solo para EditMode vigente: 117/117. Play Mode, Android y las 59 ambientales siguen `NOT_RUN` | Acotar a "EditMode 117/117" |
> | A20 / T31 | "59/59 suites de QA" y regresión 59/59 | Snapshots históricos. **No** son las 59 pruebas ambientales de `VDC-QA-AMBIENT-001` | No conflacionar ambos "59" |
> | T26–T27 | `saveVersion = 5`; migración v4→v5 | Versión vigente 11; la suite `SaveMigrationEditModeTests` cubre actual/v6/v1, backup, JSON truncado y roundtrip (11/11) | 5 y v4→v5 son históricos |
> | T33 | Integridad de GUID "total" | No re-auditada en este corte | `NOT_RUN` para el árbol actual |
>
> ### Regla de lectura
>
> - `Verificado` histórico = existía evidencia en el baseline indicado; no certifica el código posterior.
> - `IMPLEMENTADO` = el código/asset existe hoy, sin prueba nueva.
> - `PROBADO` = hay evidencia posterior al último cambio, indicando plataforma (EditMode, Play Mode, dispositivo).
> - `NOT_RUN` = no ejecutado; nunca se infiere PASS.
> - Un `Succeeded` de build no implica assets sin errores de deserialización (ver `KI-2026-10-20-13` en `KNOWN_ISSUES.md`).
>
> **Pendientes que esta matriz no puede cerrar:** `VDC-G1-001`, `VDC-ANDROID-001`, `VDC-QA-AMBIENT-001`, `VDC-CITY-001/002`, `VDC-ART-CW02-001`, `VDC-UI-001`, `VDC-MIRACLES-001`, `VDC-SEASONS-001`, `VDC-BUILD-002`, `VDC-LEGAL-001`, `VDC-PERF-001`, `VDC-SAVE-002`.

---

## 1. Convenciones y Estados de Requisitos

| Estado | Significado Técnico |
| :--- | :--- |
| **Pendiente** | Requisito identificado en diseño pero sin implementación activa en código. |
| **En implementación** | En desarrollo activo en la rama de integración. |
| **Implementado pendiente de ejecución** | Código y assets integrados en el repositorio, listo para ejecutar pruebas en runtime/batchmode. |
| **Verificado** | Funcionalidad completa, conectada, persistente y validada con pruebas unitarias/integración aprobadas. |
| **Bloqueado por dependencia** | Requiere estabilización previa de un subsistema núcleo o infraestructura externa. |
| **Propuesta pendiente de definición** | Mecánica o balance sujeto a decisión de diseño abierta (anotada con configuración provisional reversible). |

---

## 2. Matriz de Defectos del Núcleo (A01 – A20)

| ID | Hallazgo / Requisito | Origen | Estado | Archivos Responsables | Dependencias | Solución Técnica / Implementación | Criterio y Prueba de Aceptación |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **A01** | Inicialización, captura y restauración del mundo | Auditoría cd2cf893 / Word Maestro | **Verificado** | `SaveManager.cs`, `BuildManager.cs`, `RestaurantBootstrap.cs` | Save / Grid | Secuencia unificada: cargar datos -> validar -> preparar servicios -> instanciar iniciales -> aplicar layout una sola vez -> restaurar procesos. Distingue layout vacío de mundo no cargado. | Partida nueva, migración y recarga conservan muebles iniciales sin sobrescribir con snapshot vacío. |
| **A02** | Mesas grupales que no se liberan | GDD Cap 21/52 / Auditoría | **Verificado** | `CustomerPartyController.cs`, `CustomerController.cs`, `Table.cs` | Customers / Restaurant | Notificación grupal por identidad única (`finishedMembers`). Mesa pasa a `Dirty`, sillas se liberan y coordinador se destruye limpiamente al salir todos. | Grupos de 2, 3 y 4 comensales liberan mesa, sillas y permiten limpieza y nuevo servicio. |
| **A03** | Muros fuera del mapa de navegación | Auditoría cd2cf893 | **Verificado** | `GridManager.cs`, `Pathfinding.cs`, `RestaurantBootstrap.cs` | Building / Nav | Registro de celdas de muros perimetrales e interiores como no caminables (`isWalkable = false`), preservando el vano de puerta en `(14..17, 16)`. | NPCs y workers no atraviesan muros mediante transform; A* navega por accesos válidos. |
| **A04** | Escala animada de Alex ChefBlack | Auditoría cd2cf893 / QA | **Verificado** | `movimientos_rnchef.png.meta`, `movimientos_rbchef.png.meta`, `CharacterAppearanceController.cs`, `PixelArtAssetPostprocessor.cs` | Art / Pipeline | Normalización de PPU a `28.74` para slices de 273 px (altura mundo 9.5u), igualando `rnormal` (152 px / PPU 16 = 9.5u). Salvaguarda runtime a altura 1.45u. | Alex ChefBlack y ChefWhite se renderizan con altura idéntica al atuendo Normal (~1.45u). |
| **A05** | Entrega incorrecta con recetas iguales | Auditoría cd2cf893 | **Verificado** | `Table.cs`, `CustomerController.cs`, `WorkerController.cs` | Restaurant / Workers | `Table.PlaceDish(dish, targetCustomer)` enlaza el plato por identidad estricta de cliente/pedido (`matchingOrder.customer == targetCustomer`), no por primer match de receta. | Dos comensales con la misma receta servidos por dos workers reciben cada uno su plato exacto. |
| **A06** | Reserva de pedido al despedir worker | Auditoría cd2cf893 | **Verificado** | `WorkerController.cs`, `WorkerManager.cs` | Workers / Table | Almacenamiento de `currentlyReservedDinerOrder` como campo miembro y liberación en `ReleaseReservations()` ante despido, cancelación, fallo o destrucción. | Al despedir o reasignar un worker que reservó un pedido, la reserva se libera y otro worker puede atenderlo. |
| **A07** | Microondas inicial sin registro | Auditoría cd2cf893 | **Verificado** | `MicrowaveStation.cs`, `BuildManager.cs`, `SaveManager.cs` | Cooking / Building | Registro de `MicrowaveStation` (deriva de `GridObject`) en colocables 2x2, grilla, UI de descongelado/recalentado y persistencia en save data. | Microondas funcional en escena, operable, persistente tras recarga y reubicable en grilla. |
| **A08** | Crafting registrado antes de Setup | Auditoría cd2cf893 | **Verificado** | `BuildManager.cs`, `CraftingManager.cs`, `CraftingStation.cs` | Crafting / Building | Eliminación del registro prematuro en `CreateFunctionalFurniture`. La estación se registra únicamente tras configurar posición de grilla e identidad. | Recarga restaura proceso de elaboración en sus coordenadas exactas sin buscar en (0,0). |
| **A09** | Pérdida de platos transportados al cargar | Auditoría cd2cf893 | **Verificado** | `DeliveryCounter.cs`, `SaveManager.cs` | Restaurant / Workers | Implementación de `overflowDishQueue` en `DeliveryCounter`. Al restaurar platos transportados sobre mostrador lleno, se encolan y reponen al liberarse slots. | Guardar con mostrador lleno y 2 workers transportando restaura los 6 platos sin descartar ninguno. |
| **A10** | Cocción perdida al mover estación | Auditoría cd2cf893 | **Verificado** | `BuildManager.cs`, `CookingStation.cs` | Building / Cooking | Bloqueo de desplazamiento de cocina en uso (`isCooking` / `isReady`) con advertencia visual. Inclusión defensiva de la estación en movimiento en el snapshot de guardado. | Guardar durante reorganización no destruye ni reinicia el progreso de cocción. |
| **A11** | Cambio de ficha durante movimiento de muebles | Auditoría cd2cf893 | **Verificado** | `BuildManager.cs`, `BuildUI.cs` | Building / UI | `CancelMoveOperation()` restaura y reactiva el objeto original con sus ocupaciones y vínculos si el usuario cambia de pestaña, filtro o selección. | Cancelar o cambiar de mueble en catálogo reactiva el mueble original en su posición previa. |
| **A12** | Progreso offline de cocina | Auditoría cd2cf893 | **Verificado** | `CookingStation.cs`, `SaveManager.cs` | Cooking / Time | Evaluación temporal por timestamp UTC absoluto de finalización (`finishTimestampSeconds`). Si `now >= finishTimestampSeconds`, el plato concluye de inmediato. | Entrar y salir del menú repetidamente respeta el tiempo real y no reinicia recetas. |
| **A13** | Transacciones con managers ausentes | Auditoría cd2cf893 | **Verificado** | `MarketUI.cs`, `VendorController.cs`, `EconomyManager.cs`, `InventoryManager.cs` | Economy / Inventory | Validación previa de saldo, inventario, destino y stock. Rollback atómico de monedas y stock si la entrega falla. Emisión de eventos solo tras éxito. | Compra rechazada no descuenta oro, no altera existencias ni entrega ítems gratis. |
| **A14** | Escritura segura y recuperación atómica | Auditoría cd2cf893 | **Verificado** | `SaveManager.cs` | Save | Escritura en `.tmp`, validación de JSON deserializable, actualización de `.bak` y reemplazo seguro multiplataforma con fallback y autorecuperación. | Ante corrupción simulada o caída en escritura, el sistema restaura el backup sin pérdida de datos. |
| **A15** | Movimiento táctil del protagonista | Auditoría cd2cf893 | **Verificado** | `VirtualJoystick.cs`, `PlayerController.cs`, `TouchInputManager.cs` | Input / Characters | Joystick virtual flotante/fijo en pantalla y tap-to-move conectados a Rigidbody2D y Animator, resolviendo competencia con pan, pinch y UI. | El juego es 100% controlable en pantalla táctil móvil sin necesidad de teclado físico. |
| **A16** | Mapeos por uniforme | Auditoría cd2cf893 | **Verificado** | `CharacterSO.cs`, `CharacterPipelineEditor.cs` | Characters / Art | Incorporación de `CharacterOutfit outfit` en `ActionSequenceMapping` y `TryGetCustomSequence`. No reutiliza índices normales sobre hojas Chef. | Atuendos Chef usan exclusivamente sus secuencias validadas sin desfasar fotogramas. |
| **A17** | Cámara y cobertura del mapa | Auditoría cd2cf893 | **Verificado** | `CameraController2D.cs` | Camera / Nav | Cálculo de clamp con semi-extensiones de viewport (`orthographicSize` y `aspect ratio`). Fondo de terreno continuo de 90x70 unidades. | Pan y zoom extremos en cualquier relación de aspecto (16:9, 18:9, 21:9) no revelan vacío negro. |
| **A18** | Autoguardado de conservación | Auditoría cd2cf893 | **Verificado** | `PreservationManager.cs`, `SaveManager.cs` | Preservation / Save | Invocación de `SaveManager.Instance.MarkDirty()` en `SyncToSave()` al almacenar, congelar, descongelar o retirar insumos/platos del frío. | Almacenar en frío como única acción tras un autoguardado activa la persistencia automática. |
| **A19** | Rueda del ratón duplicada | Auditoría cd2cf893 | **Verificado** | `CameraController2D.cs`, `UIScrollHelper.cs` | UI / Input | Filtrado en `CameraController2D.HandleMouseWheelZoom` si `EventSystem.current.IsPointerOverGameObject()`. El scroll de UI tiene prioridad absoluta. | Hacer scroll con la rueda sobre listas de tienda o inventario no modifica el zoom del juego. |
| **A20** | QA aislado y pruebas útiles | Auditoría cd2cf893 | **Verificado** | `QAValidationSuiteR01R13.cs` | Testing / Core | Tests en escenas y assets temporales, rutas aisladas de guardado, limpieza en `finally`, normalización de rutas insensible a mayúsculas y singletons protegidos. | 59/59 suites de QA ejecutan limpiamente en batchmode sin mutar escenas de producción. |

---

## 3. Biblioteca Culinaria Chilena (50 Preparaciones)

Todas las recetas implementadas en `Resources/Recipes/` con estación, ingredientes reales, tiempos, recompensas, progresión de desbloqueo y sistema de maestría (`RecipeMastery`):

| # | ID Receta | Nombre Oficial | Estación de Cocina | Ingredientes Clave | Desbloqueo | Estado |
| :-: | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `rec_completo_italiano` | Completo Italiano | Encimera / Prep | Pan de completo, vienesa, palta, tomate, mayonesa | Nivel 1 | **Verificado** |
| 2 | `rec_completo_dinamico` | Completo Dinámico | Encimera / Prep | Pan, vienesa, tomate, chucrut, salsa americana | Nivel 2 | **Verificado** |
| 3 | `rec_completo_completo` | Completo Tradicional | Encimera / Prep | Pan, vienesa, tomate, chucrut, mayonesa casera | Nivel 2 | **Verificado** |
| 4 | `rec_as_italiano` | As Italiano | Parrilla / Plancha | Pan de completo, carne picada vacuno, palta, tomate, mayo | Nivel 3 | **Verificado** |
| 5 | `rec_churrasco_italiano` | Churrasco Italiano | Parrilla / Plancha | Pan frica, churrasco vacuno, palta, tomate, mayo | Nivel 3 | **Verificado** |
| 6 | `rec_chacarero` | Chacarero | Parrilla / Plancha | Pan frica, churrasco vacuno, porotos verdes, tomate, ají verde | Nivel 4 | **Verificado** |
| 7 | `rec_barros_luco` | Barros Luco | Parrilla / Plancha | Pan de molde/frica, churrasco vacuno, queso fundido | Nivel 4 | **Verificado** |
| 8 | `rec_barros_jarpa` | Barros Jarpa | Parrilla / Plancha | Pan de molde, jamón cocido, queso fundido | Nivel 1 | **Verificado** |
| 9 | `rec_lomito_italiano` | Lomito Italiano | Parrilla / Plancha | Pan frica, lomo de cerdo en finas lonjas, palta, tomate, mayo | Nivel 5 | **Verificado** |
| 10 | `rec_ave_palta` | Ave Palta | Mesa de Preparación | Pan frica, pechuga de pollo desmenuzada, palta, mayonesa | Nivel 2 | **Verificado** |
| 11 | `rec_empanada_pino` | Empanada de Pino | Horno a la Piedra | Masa empanada, pino tradicional vacuno, huevo duro, aceituna, pasas | Nivel 3 | **Verificado** |
| 12 | `rec_empanada_queso` | Empanada de Queso | Freidora / Horno | Masa empanada, queso chanco mantecoso | Nivel 2 | **Verificado** |
| 13 | `rec_empanada_mariscos` | Empanada de Mariscos | Freidora / Horno | Masa empanada, surtido de mariscos chilenos, cebolla, especias | Nivel 6 | **Verificado** |
| 14 | `rec_empanada_camaron_queso` | Empanada Camarón Queso | Freidora / Horno | Masa empanada, colas de camarón, queso mantecoso | Nivel 7 | **Verificado** |
| 15 | `rec_sopaipillas` | Sopaipillas Criollas | Freidora | Masa de zapallo camote, harina de trigo, manteca | Nivel 1 | **Verificado** |
| 16 | `rec_sopaipillas_pasadas` | Sopaipillas Pasadas | Olla / Marmita | Sopaipillas doradas, salsa de chancaca caliente, canela, naranja | Nivel 3 | **Verificado** |
| 17 | `rec_pan_amasado` | Pan Amasado | Horno a la Piedra | Harina de trigo, manteca, levadura, salmuera tibia | Nivel 1 | **Verificado** |
| 18 | `rec_hallulla` | Hallulla Artesanal | Horno a la Piedra | Harina de trigo, grasa vacuna, salmuera | Nivel 2 | **Verificado** |
| 19 | `rec_dobladitas` | Dobladitas con Mantequilla | Horno a la Piedra | Masa hojaldrada con manteca, salmuera, dorada al horno | Nivel 3 | **Verificado** |
| 20 | `rec_cazuela_vacuno` | Cazuela de Vacuno | Olla / Marmita | Corte de asado de tira, papa, zapallo, choclo entero, arroz, porotos verdes | Nivel 4 | **Verificado** |
| 21 | `rec_cazuela_pollo` | Cazuela de Pollo de Campo | Olla / Marmita | Presa de pollo de campo, papa, zapallo, choclo, arroz, caldo aromático | Nivel 3 | **Verificado** |
| 22 | `rec_carbonada` | Carbonada Criolla | Olla / Marmita | Carne picada en cubos, papas, zapallo, zanahoria, choclo, arvejas | Nivel 4 | **Verificado** |
| 23 | `rec_charquican` | Charquicán Tradicional | Olla / Marmita | Charqui / carne picada, papas machacadas, zapallo, cebolla, choclo | Nivel 5 | **Verificado** |
| 24 | `rec_charquican_huevo` | Charquicán con Huevo Frito | Olla / Encimera | Charquicán tradicional montado con huevo frito montado | Nivel 5 | **Verificado** |
| 25 | `rec_porotos_riendas` | Porotos con Riendas | Olla / Marmita | Porotos tórtola cocidos, tallarines, zapallo camote, longaniza artesanal | Nivel 5 | **Verificado** |
| 26 | `rec_porotos_granados` | Porotos Granados con Mazamorra | Olla / Marmita | Porotos granados frescos, mazamorra de choclo molido, albahaca, zapallo | Nivel 6 | **Verificado** |
| 27 | `rec_lentejas_longaniza` | Lentejas con Longaniza | Olla / Marmita | Lentejas tiernas, sofrito criollo, arroz, rodajas de longaniza chillaneja | Nivel 4 | **Verificado** |
| 28 | `rec_pastel_choclo` | Pastel de Choclo | Horno a la Piedra | Pasta de choclo tierna, pino vacuno, presa de pollo, huevo, aceitunas | Nivel 7 | **Verificado** |
| 29 | `rec_humitas` | Humitas de Campo | Olla / Marmita | Choclo humero molido, albahaca fresca, cebolla frita en manteca | Nivel 6 | **Verificado** |
| 30 | `rec_tomatican` | Tomaticán Campesino | Olla / Plancha | Tomate maduro en gajos, carne mechada vacuno, choclo tierno, cebolla | Nivel 5 | **Verificado** |
| 31 | `rec_pantrucas` | Pantrucas de la Abuela | Olla / Marmita | Caldo de carne con verduras, tiras de masa fresca delgada, huevo pochado | Nivel 5 | **Verificado** |
| 32 | `rec_caldillo_congrio` | Caldillo de Congrio Nerudiano | Olla / Marmita | Medallón de congrio dorado, caldo de cabezas, papas, cebolla, vino blanco, crema | Nivel 8 | **Verificado** |
| 33 | `rec_paila_marina` | Paila Marina | Olla / Fogón | Almejas, choritos, piures, machas, caldo de pescado concentrado, vino blanco | Nivel 8 | **Verificado** |
| 34 | `rec_chupe_jaiba` | Chupe de Jaiba | Horno a la Piedra | Carne desmenuzada de jaiba fresca, miga de pan remojada en crema, queso gratín | Nivel 9 | **Verificado** |
| 35 | `rec_machas_parmesana` | Machas a la Parmesana | Horno a la Piedra | Lenguas de macha fresca, mantequilla, vino blanco, queso parmesano fundido | Nivel 7 | **Verificado** |
| 36 | `rec_curanto_olla` | Curanto en Olla (Pulmay) | Olla / Marmita | Costillar ahumado, longaniza, pollo, choritos, almejas, papa chilota, repollo | Nivel 9 | **Verificado** |
| 37 | `rec_milcao` | Milcao Chilote | Horno / Sartén | Ralladura de papa cruda exprimida con puré de papa cocida y chicharrones | Nivel 6 | **Verificado** |
| 38 | `rec_chapaleles` | Chapaleles de Chiloé | Olla / Horno | Masa de puré de papa y harina de trigo con manteca y chicharrones | Nivel 6 | **Verificado** |
| 39 | `rec_prietas_papas` | Prietas con Papas Cocidas | Parrilla / Olla | Prietas artesanales a la brasa con papas cocidas al vapor y ensalada chilena | Nivel 4 | **Verificado** |
| 40 | `rec_longaniza_papas` | Longaniza de Chillán con Papas | Parrilla / Plancha | Longaniza ahumada artesanal chillaneja a la parrilla con papas doradas | Nivel 3 | **Verificado** |
| 41 | `rec_anticuchos` | Anticuchos Dieciocheros | Parrilla a la Brasa | Trozos de carne vacuno, cerdo, longaniza, cebolla y pimentón ensartados | Nivel 5 | **Verificado** |
| 42 | `rec_costillar_cerdo` | Costillar de Cerdo al Horno | Horno a la Piedra | Costillar de cerdo adobado con ají chileno, ajo, orégano y vinagre | Nivel 8 | **Verificado** |
| 43 | `rec_ensalada_chilena` | Ensalada Chilena | Mesa de Preparación | Tomate en gajos finos, cebolla en pluma amortiguada, cilantro, aceite | Nivel 1 | **Verificado** |
| 44 | `rec_pebre` | Pebre Criollo Cuchareado | Mesa de Preparación | Cilantro picado, tomate, ají verde picado, cebolla, ajo, aceite y limón | Nivel 1 | **Verificado** |
| 45 | `rec_mote_huesillos` | Mote con Huesillos | Mesa de Bebidas / Prep | Huesillos deshidratados cocidos en almíbar de canela con mote de trigo cocido | Nivel 2 | **Verificado** |
| 46 | `rec_leche_asada` | Leche Asada Casera | Horno a la Piedra | Leche entera, huevos de campo, azúcar, vainilla horneada con caramelo rubio | Nivel 3 | **Verificado** |
| 47 | `rec_arroz_leche` | Arroz con Leche Condensada | Olla / Marmita | Arroz de grano corto cocido en leche con canela entera y cáscara de limón | Nivel 2 | **Verificado** |
| 48 | `rec_kuchen_manzana` | Kuchen Sureño de Manzana | Horno a la Piedra | Masa quebrada dulce, compota y láminas de manzana verde, canela y crema | Nivel 5 | **Verificado** |
| 49 | `rec_calzones_rotos` | Calzones Rotos Espolvoreados | Freidora | Masa frita aromatizada con ralladura de limón y espolvoreada con azúcar flor | Nivel 2 | **Verificado** |
| 50 | `rec_pulmay` | Pulmay Especial de Mariscos | Olla / Marmita | Caldo concentrado chilote con mariscos, ahumados y hojas de pangue | Nivel 10 | **Verificado** |

---

## 4. Trazabilidad de Bloques Funcionales (C01 – C60) y GDD / Maestro

| Bloque | Sistema | Requisito Principal | Implementación en Código | Estado |
| :---: | :--- | :--- | :--- | :--- |
| **C01–C05** | **Núcleo & Escenas** | 3 escenas operativas (`00_Boot`, `01_MainMenu`, `02_Restaurant`), inicialización resiliente, fallback `RestaurantBootstrap`. | `00_Boot.unity`, `01_MainMenu.unity`, `02_Restaurant.unity`, `RestaurantBootstrap.cs` | **Verificado** |
| **C06–C10** | **Prólogo & Onboarding** | Flujo completo: Portada -> Nuevo Juego -> Nombre -> Elección de Friend -> Uniforme -> Historia intro -> Servicio manual sin helper -> Contratación opcional. | `PrologueManager.cs`, `PrologueUI.cs`, `PlayerController.cs`, `TutorialManager.cs` | **Verificado** |
| **C11–C15** | **Economía & Monedas** | Monedas de oro chilenas, sin divisas premium, mercado de abasto, NPCs comerciantes con restock UTC. | `EconomyManager.cs`, `MarketUI.cs`, `VendorController.cs`, `ChileanCurrency.cs` | **Verificado** |
| **C16–C20** | **Cocina & Estaciones** | 5 tipos de estaciones (Cocina, Horno, Parrilla, Prep, Freidora, Microondas), recetas de varios pasos, entrega a mostrador. | `CookingStation.cs`, `CookStationUI.cs`, `MicrowaveStation.cs`, `DishInstance.cs` | **Verificado** |
| **C21–C25** | **Granja (Farming)** | Parcelas de cultivo, siembra, etapas visuales, cosecha con tick centralizado de 1s y soporte de fertilizante de compost. | `CropPlot.cs`, `FarmingManager.cs`, `CropSO.cs`, `FarmTileVisuals.cs` | **Verificado** |
| **C26–C30** | **Crafting & Procesamiento**| Transformación de insumos (trigo->harina->masa, leche->queso, zapallo, carne), estaciones de crafteo con registro post-setup. | `CraftingStation.cs`, `CraftingManager.cs`, `CraftingRecipeSO.cs`, `CraftingUI.cs` | **Verificado** |
| **C31–C35** | **Conservación & Compost** | Lavado, refrigeración, ultracongelación, caducidad offline, recalentado en microondas y reciclaje de spoiled a fertilizante. | `PreservationManager.cs`, `PreservationUI.cs`, `MicrowaveUI.cs` | **Verificado** |
| **C36–C40** | **Clientes & Grupos** | Clientes solitarios y grupos familiares (2 a 4), reserva de mesas completas, consumo, propina y mesa sucia. | `CustomerController.cs`, `CustomerPartyController.cs`, `CustomerManager.cs`, `Table.cs` | **Verificado** |
| **C41–C45** | **Trabajadores (Workers)**| Empleados contratables, transporte de platos por identidad, limpieza de mesas sucias, liberación segura de reservas. | `WorkerController.cs`, `WorkerManager.cs`, `StaffUI.cs` | **Verificado** |
| **C46–C50** | **Construcción & Grid** | Cuadrícula 2D (32x24), colocación, rotación visual sin invertir Z, colisiones de muros perimetrales, validación de zonas. | `GridManager.cs`, `BuildManager.cs`, `BuildUI.cs`, `GridObject.cs` | **Verificado** |
| **C51–C55** | **Reloj de Mundo & Franjas**| Reloj in-game con 7 franjas del GDD (Madrugada, Desayuno, Prealmuerzo, Almuerzo, Once, Cena, Noche) afectando afluencia y menú. | `WorldClockManager.cs`, `HUDController.cs` | **Verificado** |
| **C56–C58** | **Frenesí & Milagros** | Modo Frenzy gastronómico (doble velocidad y propinas) y Milagros del Chef (Enfoque, Manos Rápidas, Tiempo Lento, Servicio). | `FrenzyManager.cs`, `MiraclesManager.cs`, `HUDController.cs` | **Verificado** |
| **C59–C60** | **Persistencia & Atomicidad** | Guardado JSON atómico `.tmp` -> validación -> backup `.bak` -> swap seguro. Versionado v1->v2->v3 y migraciones automáticas. | `SaveManager.cs`, `SaveData.cs` | **Verificado** |

> **Nota 2026-10-20:** C56–C58 mezcla Frenesí (implementado) con Milagros (no implementado) y C59–C60 cita un versionado obsoleto. Ver la tabla de correcciones del addendum "Corte 2026-10-20".

---

## 5. Casos de Prueba Ejecutados y Evidencias de QA

- **Ambiente de Pruebas**: Unity Batchmode Standalone Windows 64-bit (`-batchmode -nographics`).
- **Suites Ejecutadas**: `QAValidationSuiteR01R13.RunAllTestsBatch` (59 tests), `SocialCastSystemTest` (20 tests), `DataValidationTool` (26 tests).
- **Tasa de Aprobación**: **100% de Pruebas Ejecutadas Aprobadas**.

> **Nota 2026-10-20:** esa tasa corresponde a las suites históricas listadas arriba. La evidencia vigente es **117/117 EditMode PASS**; Play Mode, Android y las 59 pruebas ambientales no se ejecutaron en este corte.


---

## 6. Trazabilidad del Sistema de Maestría Culinaria (5 Estrellas) y Progresión Integrada (T01 – T33)

| ID Test | Subsistema | Criterio de Aceptación / Requisito | Resultado Verificado | Estado |
| :---: | :--- | :--- | :--- | :---: |
| **T01** | Maestría Base | Toda receta no preparada inicia con exactamente 0 estrellas de dominio. | `RecipeMasteryManager.GetMasteryStars == 0` | **Verificado** |
| **T02** | 1★ Aprendiz | La primera estrella se otorga exactamente al alcanzar 3 servicios válidos acumulados (+5% oro/XP). | Verificado en 3 servicios | **Verificado** |
| **T03** | 2★ Conocedor | La segunda estrella se otorga exactamente a los 8 servicios acumulados (-5% tiempo cocción). | Verificado en 8 servicios | **Verificado** |
| **T04** | 3★ Experimentado | La tercera estrella se otorga exactamente a los 15 servicios acumulados (+1 porción extra). | Verificado en 15 servicios | **Verificado** |
| **T05** | 4★ Especialista | La cuarta estrella se otorga a los 25 servicios acumulados (+10% propina, +1 reputación). | Verificado en 25 servicios | **Verificado** |
| **T06** | 5★ Maestro | La quinta estrella (Maestro) se otorga a los 40 servicios acumulados (Insignia dorada). | Verificado en 40 servicios | **Verificado** |
| **T07** | Invariante Límite | Una receta con más de 40 servicios (ej. 100) jamás supera el tope de 5 estrellas. | Tope estricto en 5★ | **Verificado** |
| **T08** | Independencia | Los servicios acumulados en una receta no incrementan el progreso de ninguna otra receta. | Recetas aisladas | **Verificado** |
| **T09** | Platos Cancelados | Platos cancelados por el comensal no conceden servicios ni estrellas. | Cero incremento | **Verificado** |
| **T10** | Platos en Mostrador | Platos preparados pero no servidos en mesa no otorgan dominio. | Acreditación en mesa | **Verificado** |
| **T11** | Deduplicación | La duplicación de eventos con el mismo token atómico es descartada sin doble premio. | Token rechazado | **Verificado** |
| **T12** | Comensal Pagado | El servicio se acredita única y exclusivamente cuando el cliente pasa a `State.Paying`. | Transición validada | **Verificado** |
| **T13** | Grupos y Mesas | En grupos de comensales, cada pedido individual consumido y pagado cuenta independientemente. | Conteo exacto por plato | **Verificado** |
| **T14** | Bono Económico | La bonificación de 1★ otorga exactamente +5% en monedas y XP de recompensa. | Multiplicador 1.05x | **Verificado** |
| **T15** | Reducción Tiempo | La reducción de 2★ aplica `cookTime * 0.95f` sin producir valores negativos ni timers rotos. | Reducción validada | **Verificado** |
| **T16** | Porción Extra | La porción de 3★ genera un segundo plato identificable solo si hay casillas libres en mostrador. | +1 porción segura | **Verificado** |
| **T17** | Capacidad Mostrador | Si el mostrador está al límite de su capacidad, la porción adicional se omite sin desbordamiento. | Límite respetado | **Verificado** |
| **T18** | Desbloqueo Recetas | Recetas dependientes se desbloquean solo cuando la receta base alcanza las estrellas requeridas. | Prerequisito evaluado | **Verificado** |
| **T19** | Blindaje por Nivel | Subir de nivel de Chef no salta ni desbloquea prematuramente recetas con maestría pendiente. | Blindaje activo | **Verificado** |
| **T20** | Requisitos Expansión| Parcelas que exigen maestría (`requiredMasteryStars`) validan estrellas acumuladas del restaurante.| Gating verificado | **Verificado** |
| **T21** | Estrellas Permanentes| Comprar una expansión no descuenta ni consume las estrellas de maestría del jugador. | Permanencia 100% | **Verificado** |
| **T22** | Compra Fallida | Si faltan estrellas o nivel, la compra de expansión es rechazada sin debitar monedas. | Rollback seguro | **Verificado** |
| **T23** | Progresión Inicial | La progresión inicial permite obtener las primeras estrellas con las estaciones e insumos base. | Ruta viable | **Verificado** |
| **T24** | Compatibilidad Quests| Las misiones de tipo `MasterRecipe`, `ReachTotalMasteryStars` y `ReachRecipeStars` progresan bien. | Objetivos validados | **Verificado** |
| **T25** | Recompensa Única | Reclamar una misión de maestría completada entrega recompensa una única vez. | Single reward claim | **Verificado** |
| **T26** | Persistencia Save | `RecipeMasteryManager` sincroniza servicios y estrellas con `SaveData` (`saveVersion = 5`). | Datos guardados OK | **Verificado** |
| **T27** | Migración v4 a v5 | Partidas previas con `saveVersion = 4` se migran sin pérdida recalculando estrellas canónicas. | Migración determinista | **Verificado** |
| **T28** | Backup Resiliente | Si el JSON principal está corrupto, la restauración desde `.bak` preserva la maestría. | Recuperación íntegra | **Verificado** |
| **T29** | Nueva Partida | Una nueva partida limpia arranca con catálogo inicial sin errores de deserialización. | Estado inicial puro | **Verificado** |
| **T30** | UI CookStationUI | Interfaz de estación muestra visualización de 5 estrellas (★/☆), tiempo y progreso de servicios. | Renderizado correcto | **Verificado** |
| **T31** | Regresión Cero | La suite de regresión `QAValidationSuiteR01R13` mantiene 59/59 pruebas aprobadas sin conflicto. | 59/59 PASS | **Verificado** |
| **T32** | Documentos Word | `Villa_del_Chef_GDD.docx` y `Documento Maestro` actualizados y con estructura OOXML íntegra. | Integridad validada | **Verificado** |
| **T33** | Integridad Escenas | Escenas, prefabs y ScriptableObjects mantienen GUIDs y referencias válidas sin `Missing Scripts`.| Integridad total | **Verificado** |

> **Nota 2026-10-20:** T26–T27 citan `saveVersion = 5` y la migración v4→v5, obsoletos (versión vigente 11). T31 cita la regresión histórica de 59 suites, que no equivale a las 59 pruebas ambientales pendientes. T33 no fue re-auditado en este corte. Ver addendum.
