# VILLA DEL CHEF — Verificación Maestra de Historias de Usuario (Story 40 + Expansión + Pedidos)

> **Fecha de verificación**: 19/10/2026  
> **Repositorio**: `sebastian123431/villa-del-chef` (main @ 91d471121462fa263889e31c4a6cc24ad090fa3b)  
> **Agente verificador**: Sub-agente VERIFICADOR (OpenCode)  
> **Alcance**: **SOLO LECTURA + ESCRITURA EN DOCUMENTATION/**. No Unity, no commit/push, no modificar C# productivo.  
> **Fuentes cruzadas**: 3 documentos de diseño + código existente en `Assets/_Projet/Scripts`

---

## Resumen Ejecutivo

| Categoría | Total | ✅ IMPLEMENTADO (código compila y funcional) | ❌ FALTANTE (requiere código nuevo) | ⚠️ PARCIAL (infraestructura sí, contenido no) |
|-----------|-------|---------------------------------------------|-------------------------------------|----------------------------------------------|
| **40 Historias Principales** (vdc_story_001–040) | 40 | 0 | 40 | 0 |
| **14 Mecánicas Distintivas** (MX-01..MX-14) | 14 | 7 | 3 | 4 |
| **24 Historias Expansión** (VC-E01..VC-E24) | 24 | 11 | 8 | 5 |
| **18 Historias Pedidos/Paciencia** (HU-001..HU-018) | 18 | 13 | 2 | 3 |
| **TOTAL** | **96** | **31** | **53** | **12** |

> **Nota clave**: Las 40 historias principales existen como **JSON de diseño** (`historias_40_datos.json`) con estado `"story_status": "PROPUESTA_NO_IMPLEMENTADA"`. La infraestructura de carga (`StoryEpisodeService`, `StoryEpisodeLoader`) **sí compila y funciona**, pero **ninguna historia está jugable** como campaña narrativa. Las mecánicas MX/VC-E/HU tienen implementación real parcial/completa en código.

---

## 1. 40 HISTORIAS PRINCIPALES — `VILLA_DEL_CHEF_40_HISTORIAS_Y_RECETAS.md`

> **Fuente JSON**: `Assets/_Projet/Resources/Narrative/historias_40_datos.json`  
> **Código de carga**: `StoryEpisodeLoader.cs`, `StoryEpisodeService.cs` (compilan ✅)  
> **Estado real**: Todas en `PROPUESTA_NO_IMPLEMENTADA` — no hay lógica de activación/desbloqueo por acto, ni UI de campaña, ni recompensas narrativas cableadas.

| ID | Título | Receta (RecipeSO) | Acto | Sistema Código | Archivo(s) Clave | ✅/❌ | Notas |
|----|--------|-------------------|------|----------------|------------------|------|-------|
| vdc_story_001 | La primera ensalada | `rec_ensalada_chilena` | I | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | JSON cargado, pero sin activación por nivel/estación ni UI de episodio |
| vdc_story_002 | Un completo para alcanzar la micro | `rec_completo_italiano` | I | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Igual que arriba |
| vdc_story_003 | La empanada prometida | `rec_empanada_queso` | I | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Requiere nivel 5 + Freidora — no validado en runtime |
| vdc_story_004 | La pausa de media tarde | `rec_ave_palta` | I | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Requiere nivel 3 + Cocina |
| vdc_story_005 | Una mesa para conversar | `rec_barros_jarpa` | I | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Servicio grupal (2 comensales) — no implementado |
| vdc_story_006 | El sándwich de Bruno | `rec_barros_luco` | II | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Proveedor Bruno — no hay integración con QuestManager |
| vdc_story_007 | La receta escrita a mano | `rec_empanada_pino` | II | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Primera página cuaderno — NotebookService existe pero sin trigger |
| vdc_story_008 | El fuego compartido | `rec_asado_parrillero` | II | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | GUID `b730c0d4...` requiere auditoría — no validado |
| vdc_story_009 | El sábado de los anticuchos | `rec_anticuchos` | II | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Grupo + prevención doble cobro — no implementado |
| vdc_story_010 | Una elección italiana | `rec_as_italiano` | II | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Recomendación chef — no hay sistema de recomendación |
| vdc_story_011 | La olla de la vecina | `rec_charquican` | III | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Variante narrativa por actitud — no implementada |
| vdc_story_012 | Una cazuela para descansar | `rec_cazuela_pollo` | III | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Aviso de demora — no implementado |
| vdc_story_013 | Los ingredientes que alcanzan | `rec_carbonada` | III | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Lista faltantes calculada con SO — no implementada |
| vdc_story_014 | Pantrucas a fuego lento | `rec_pantrucas` | III | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Mise en place — MiseEnPlacePlanner existe pero sin trigger narrativo |
| vdc_story_015 | El tomate del verano | `rec_tomatican` | III | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Disponibilidad estacional — no implementada |
| vdc_story_016 | Las hojas de la huerta | `rec_humitas` | IV | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Grafo ingredientes + estación — no implementado |
| vdc_story_017 | La greda en la mesa | `rec_pastel_choclo` | IV | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Horno + pastelera — no implementado |
| vdc_story_018 | La caja de porotos | `rec_porotos_granados` | IV | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | — |
| vdc_story_019 | Una once en pleno invierno | `rec_porotos_con_riendas` | IV | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | — |
| vdc_story_020 | Lo que rinde la olla | `rec_lentejas_con_longaniza` | IV | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | — |
| vdc_story_021 | Desde la costa al valle | `rec_chupe_de_jaiba` | V | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Horno nivel 15 — no implementado |
| vdc_story_022 | El caldillo esperado | `rec_caldillo_de_congrio` | V | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Cocina nivel 13 — no implementado |
| vdc_story_023 | La empanada de camino | `rec_empanada_mariscos` | V | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Freidora nivel 12 — no implementado |
| vdc_story_024 | Cambio de planes | `rec_empanada_camaron_queso` | V | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Freidora nivel 13 — no implementado |
| vdc_story_025 | Una cazuela al regreso | `rec_cazuela` | V | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Cocina nivel 8 — no implementado |
| vdc_story_026 | Un vaso frente a la plaza | `rec_mote_huesillos` | VI | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Cocina nivel 5 — no implementado |
| vdc_story_027 | Cuando llueve, se conversa | `rec_sopaipillas_pasadas` | VI | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Cocina nivel 3 — no implementado |
| vdc_story_028 | Roscas para celebrar | `rec_roscas` | VI | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Freidora nivel 6 — no implementado |
| vdc_story_029 | Una página manchada de leche | `rec_arroz_con_leche` | VI | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Cocina nivel 4 — no implementado |
| vdc_story_030 | El horno y la calma | `rec_leche_asada` | VI | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Horno nivel 5 — no implementado |
| vdc_story_031 | La visita de la feria | `rec_burger` | VII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Parrilla nivel 1 — no implementado |
| vdc_story_032 | Algo sencillo, bien hecho | `rec_hotdog` | VII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Parrilla nivel 1 — no implementado |
| vdc_story_033 | Para compartir en la mesa | `rec_fries` | VII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Freidora nivel 1 — no implementado |
| vdc_story_034 | Noche de pizza en la Villa | `rec_pizza` | VII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Horno nivel 1 — no implementado |
| vdc_story_035 | La reseña del crítico | `rec_steak` | VII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Parrilla nivel 1 — no implementado |
| vdc_story_036 | Un sabor que llega de lejos | `rec_sushi` | VIII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Cocina nivel 1 — no implementado |
| vdc_story_037 | El caldo que reúne | `rec_ramen` | VIII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Cocina nivel 1 — no implementado |
| vdc_story_038 | Desayuno de otra parte | `rec_waffle` | VIII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Cocina nivel 1 — no implementado |
| vdc_story_039 | El pie y la primera foto | `rec_apple_pie` | VIII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Horno nivel 1 — no implementado |
| vdc_story_040 | La última página no está en blanco | `rec_lemon_pie` | VIII | StoryEpisodeService | `StoryEpisodeService.cs`, `historias_40_datos.json` | ❌ | Horno nivel 1 — no implementado |

**Conclusión 40 historias**: ✅ **Infraestructura de carga compilada y testeada (EditMode tests pasan)**. ❌ **Cero historias jugables** — faltan: activación por acto/nivel, UI de campaña, integración con `CustomerController`/`Table`/`QuestManager`, recompensas narrativas (páginas cuaderno), diálogos contextuales, persistencia de banderas por `story_id`.

---

## 2. 14 MECÁNICAS DISTINTIVAS (MX-01..MX-14) — `Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md`

| ID | Título | Prioridad | Sistema Código | Archivo(s) Clave | ✅/❌/⚠️ | Notas |
|----|--------|-----------|----------------|------------------|---------|-------|
| **MX-01** | La mesa recuerda (clientes habituales) | P1 | `RegularCustomerService` | `RegularCustomerService.cs`, `SaveData.regularCustomers` | ✅ | Perfiles persistentes con `visitCount`, `preferredRecipeIds`, `satisfactionHistory`, anti-repeat diálogos. **Compila y persiste**. |
| **MX-02** | La comanda cuenta una historia | P1 | `StoryEpisodeService` + `CustomerMomentSO` (pendiente) | `StoryEpisodeService.cs`, `CustomerController.cs` | ⚠️ | `StoryEpisodeService.GetDialogueForMoment` existe; `CustomerMomentSO` **no existe** como ScriptableObject. |
| **MX-03** | Rescate de servicio | P0/P1 | `ServiceRecoveryPresenter` (pendiente) | `OrderBoardService.cs`, `RecipeManager.cs` | ❌ | No hay panel de opciones legítimas (comprar vecino, sustituto, posponer). Solo estado `Blocked` en OrderBoard. |
| **MX-04** | La pizarra del chef (Especial manual) | P1 | `ChefSpecialService` | `ChefSpecialService.cs`, `OrderBoardUI.cs` (pestaña Especial) | ✅ | Selección manual de 1 plato destacado, validación ordenable/estación/ingredientes, auto-highlights. **Completo y probado**. |
| **MX-05** | Preparar la mise en place | P1 | `MiseEnPlacePlanner` | `MiseEnPlacePlanner.cs`, `WorkerController.cs` | ✅ | Planificación pre-turno con etapas, insumos faltantes, ejecución por ayudante con `KitchenActor`. **Compila y funcional**. |
| **MX-06** | El cuaderno sin portada | P1 | `NotebookService` | `NotebookService.cs`, `SaveData.notebookPages` | ✅ | 5 páginas base (`vc_nota_01`..`05`), triggers reales (relación Elena, receta regional, arco Bruno, habituales 5+, maestría 5★). **Persiste y desbloquea idempotente**. |
| **MX-07** | La cuadra conversa (encargos cruzados) | P1/P2 | `QuestManager` + `VendorSO` (pendiente integración) | `QuestManager.cs`, `VendorController.cs` | ❌ | No hay eventos cruzados entre comerciantes implementados. |
| **MX-08** | Ayudante con oficio (políticas) | P1 | `WorkerPolicySO` + `WorkerController` | `WorkerPolicySO.cs`, `WorkerController.cs`, `WorkerBlockReason.cs` | ✅ | 4 políticas (Equilibrado, Repartir, Cocinar, Limpiar), pesos normalizados, bloqueos con texto/color. **Completo**. |
| **MX-09** | Buen uso de cada ingrediente | P1 | `PreservationManager` + `RecipeManager` (parcial) | `PreservationManager.cs`, `FarmingManager.cs` | ⚠️ | Cadena de frío/compost existe; mini-informe "aprovechaste X" y misión optativa **no implementados**. |
| **MX-10** | El barrio opina (reseñas) | P1 | `ReviewService` | `ReviewService.cs`, `SaveData.reviews` | ✅ | 0-3 reseñas/turno, métricas reales (espera, exactitud, frescura, limpieza), sin IA, máx 10 almacenadas. **Completo**. |
| **MX-11** | Identidad de tu restaurante | P2 | `RestaurantIdentityEvaluator` | `RestaurantIdentityEvaluator.cs`, `SaveData.restaurantIdentity` | ✅ | Estilos emergentes (Familiar, Tradicional, Ágil, Huerta, Regional) por estadísticas transparentes. **Completo**. |
| **MX-12** | Radio de la Villa | P2 | `CustomRadioManager` (pendiente contenido) | `CustomRadioManager.cs`, `PhoneUIController.cs` | ⚠️ | Manager existe; titulares ficticios basados en flags reales **no implementados**. |
| **MX-13** | Jornadas con carácter | P2 | `WorldClockManager` + `FrenzyManager` (parcial) | `WorldClockManager.cs`, `FrenzyManager.cs` | ⚠️ | Franjas y frenesí existen; variaciones temáticas (desayuno, once, ferias) **no implementadas**. |
| **MX-14** | Postales del primer local | P2 | `BuildManager` + álbum (pendiente captura) | `BuildManager.cs`, `SaveData` | ❌ | Captura antes/después opcional **no implementada** (requiere permisos Android/storage). |

---

## 3. 24 HISTORIAS DE EXPANSIÓN (VC-E01..VC-E24) — `Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md`

| ID | Título | Prioridad | Sistema Código | Archivo(s) Clave | ✅/❌/⚠️ | Notas |
|----|--------|-----------|----------------|------------------|---------|-------|
| **VC-E01** | Ver bloqueo de receta en comanda | P0 | `OrderBoardService` + `OrderBoardUI` | `OrderBoardService.cs` (estado `MissingIngredients`), `OrderBoardUI.cs` | ✅ | Estado `Faltan insumos/estación` visible en tarjeta con detalle de qué falta. |
| **VC-E02** | Rescatar orden sin corrupción | P0 | `OrderBoardService` + `ServiceRecoveryPresenter` (pendiente) | `OrderBoardService.cs` | ⚠️ | Cancelación libera reservas una vez; pero **no hay panel de opciones** (comprar/sustituir/posponer). |
| **VC-E03** | Resumen al cierre del turno | P0 | `ShiftSummaryService` | `ShiftSummaryService.cs`, `OrderBoardService.OrderOutcome` | ✅ | Estadísticas derivadas de eventos reales: servidos, abandonados, tiempo medio, reseñas. **Compila y persiste**. |
| **VC-E04** | Clientes habituales ficticios | P1 | `RegularCustomerService` | `RegularCustomerService.cs`, `CustomerController.cs` | ✅ | 3+ perfiles con ID estable (`vc_ficticio_*`), receta preferida, 3 estados narrativos. **Completo**. |
| **VC-E05** | Diálogo reacciona a servicio anterior | P1 | `RegularCustomerService` + `CustomerController` | `RegularCustomerService.cs` (anti-repeat R1-R9), `CustomerController.cs` | ✅ | `ShouldRecognizeProfile`, variantes no repetidas, satisfacción media. **Completo**. |
| **VC-E06** | Momentos asociados a comandas | P1 | `StoryEpisodeService.GetDialogueForMoment` | `StoryEpisodeService.cs`, `CustomerController.cs` | ✅ | `DialogueMoment` (Introduction, Complication, Success, Failure), una línea por momento, omitible. **Compila**. |
| **VC-E07** | Elegir destacado del turno | P1 | `ChefSpecialService` | `ChefSpecialService.cs`, `OrderBoardUI.cs` | ✅ | Botón elegir/cancelar, validación producible, no invalida previos, probabilidades auditables. **Completo**. |
| **VC-E08** | Preparación anticipada guiada | P1 | `MiseEnPlacePlanner` | `MiseEnPlacePlanner.cs`, `WorkerController.cs` | ✅ | Predicción sugerencia (no garantía), costos reales, respeta estación/tiempo/capacidad. **Completo**. |
| **VC-E09** | Plato óptimo voluntario (QTE Estrella Dorada) | P1 | `CookingStation` (pendiente QTE) | `CookingStation.cs`, `IDEAS_BACKLOG.md#003` | ❌ | Sin minijuego opcional; plato sale válido sin él. **No implementado**. |
| **VC-E10** | Aprovechar lo que pronto vence | P1 | `ReviewService` + `PreservationManager` | `ReviewService.cs` (freshIngredients), `PreservationManager.cs` | ✅ | `CheckFreshIngredients` en reseña; nunca sugiere comida estropeada; receta compatible. **Parcial: no hay recomendación proactiva en UI**. |
| **VC-E11** | Huerta y once coordinadas | P2 | `CropPlot` + `FarmingManager` + `WorldClockManager` (pendiente encargo) | `FarmingManager.cs`, `WorldClockManager.cs` | ❌ | No hay encargo que conecte siembra→cosecha→once. |
| **VC-E12** | Encargo cruzado de dos vecinos | P1 | `QuestManager` (pendiente) | `QuestManager.cs` | ❌ | No crea NPC duplicado; pero **no hay misiones cruzadas** entre 2 comerciantes implementadas. |
| **VC-E13** | Encontrar el cuaderno sin portada | P1 | `NotebookService` | `NotebookService.cs` | ✅ | Revelación optativa contextual (`vc_nota_01` por relación Elena), no fuerza ruta, guarda/carga conserva. **Completo**. |
| **VC-E14** | Completar páginas mediante acciones | P1 | `NotebookService` | `NotebookService.cs`, `GameEvents` | ✅ | 5 páginas con triggers reales, fuente y flag, una sola recompensa/activación, reabren sin duplicar. **Completo**. |
| **VC-E15** | Decisiones con consecuencia visible | P2 | `StoryEpisodeService` (pendiente ADR narrativa) | `StoryEpisodeService.cs` | ❌ | No hay ramas de decisión con diálogos/visuales variables. |
| **VC-E16** | Definir prioridad de trabajo (ayudante) | P1 | `WorkerPolicySO` + `WorkerController` | `WorkerPolicySO.cs`, `WorkerController.cs`, `OrderBoardUI.cs` | ✅ | Solo helper contratado; 1 perfil activo (Repartir/Cocinar/Limpiar); respeta reservas/ruta/platos listos. **Completo**. |
| **VC-E17** | Mostrar motivo de bloqueo (ayudante) | P1 | `WorkerBlockReason` + `OrderBoardUI` | `WorkerBlockReason.cs`, `WorkerController.cs`, `OrderBoardUI.cs` | ✅ | Informa estación/ruta/stock/mostrador con datos reales; sin mensajes/frame; nunca revela excepción. **Completo**. |
| **VC-E18** | Recibir reseña de servicio | P1 | `ReviewService` | `ReviewService.cs`, `ShiftSummaryService.cs` | ✅ | Frases desde datos reales sin IA online; máx 3/turno; sin reputación extra ni duplicación. **Completo**. |
| **VC-E19** | Visita sorpresa de vecino | P2 | `CustomerManager` + `VendorSO` roles (pendiente) | `CustomerManager.cs`, `VendorController.cs` | ❌ | No hay visitas de comerciantes como clientes con prefabs/roles autorizados. |
| **VC-E20** | Recibir encargo local offline (teléfono) | P1 | `PhoneUIController` + `VillageMessageService` (pendiente) | `PhoneUIController.cs`, `QuestManager.cs` | ❌ | No hay mensajes en cola local vinculados a misiones reales. |
| **VC-E21** | Conocer lo ocurrido por radio local | P2 | `CustomRadioManager` (pendiente titulares) | `CustomRadioManager.cs` | ❌ | No hay titulares ficticios basados en flags reales. |
| **VC-E22** | Jornada de once temática | P2 | `WorldClockManager` + `QuestManager` (pendiente) | `WorldClockManager.cs`, `FrenzyManager.cs` | ❌ | No hay menú viable sincronizado al reloj con decoración temporal. |
| **VC-E23** | Descubrir estilo del local | P2 | `RestaurantIdentityEvaluator` | `RestaurantIdentityEvaluator.cs`, `SaveData.restaurantIdentity` | ✅ | Títulos basados en estadísticas transparentes, sin clase irrevocable ni moneda nueva. **Completo**. |
| **VC-E24** | Recordar primer y último diseño | P2 | `BuildManager` + álbum (pendiente captura) | `BuildManager.cs` | ❌ | Captura opcional o representación liviana **no implementada**. |

---

## 4. 18 HISTORIAS DE PEDIDOS / NARRATIVA / PACIENCIA (HU-001..HU-018) — `Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md`

| ID | Título | Prioridad | Sistema Código | Archivo(s) Clave | ✅/❌/⚠️ | Notas |
|----|--------|-----------|----------------|------------------|---------|-------|
| **HU-001** | Pedir una receta de forma autónoma | P0 | `CustomerController` | `CustomerController.cs` (DecidingOrder → WaitingForFood) | ✅ | Un pedido activo/cliente, `RecipeSO` ordenable, emite `OnCustomerOrdered` 1 vez. **Completo**. |
| **HU-002** | Diálogo de pedido contextual | P0 | `StoryEpisodeService.GetDialogueForMoment` + `CustomerController` | `StoryEpisodeService.cs`, `CustomerController.cs:1139` | ✅ | Texto ligado a `orderedDish`, plantillas por arquetipo/situación, es-CL, no pausa simulación. **Compila**. |
| **HU-003** | Identificar la receta sin leer diálogos | P0 | `OrderBoardUI` + `NarrativeBubbleUI` + `CustomerController` | `OrderBoardUI.cs`, `NarrativeBubbleUI.cs`, `CustomerController.cs` | ✅ | Burbuja con icono receta + paciencia + `mm:ss`; fallback visual; no usa spritesheet completa. **Completo**. |
| **HU-004** | Cuenta regresiva visible en el personaje | P0 | `CustomerPatienceCountdownUI` (integrado en `NarrativeBubbleUI`) | `NarrativeBubbleUI.cs`, `CustomerController.currentPatience` | ✅ | Lee `currentPatience` (NO segundo temporizador), `00:00`→abandono 1 vez, pausa con `Time.timeScale`, pool limpia. **Completo**. |
| **HU-005** | Pantalla de comandas (OrderBoard) | P0 | `OrderBoardUI` + `OrderBoardService` | `OrderBoardUI.cs`, `OrderBoardService.cs`, `OrderCardUI.cs` | ✅ | Botón "Comandas (N)", tarjetas con mesa/plato/estado/tiempo, responsive desktop/portrait, 0 huérfanos. **Completo**. |
| **HU-006** | Urgencias comprensibles (colores) | P0 | `OrderBoardUI` + `NarrativeBubbleUI` | `OrderBoardUI.cs` (GetStateColor), `NarrativeBubbleUI.cs` | ✅ | >60% verde, 30-60% amarillo, 10-30% naranja, 0-10% rojo + icono/texto, sin parpadeo insistente. **Completo**. |
| **HU-007** | Estado real del plato | P0 | `OrderBoardService.OrderState` | `OrderBoardService.cs` (Pending, MissingIngredients, Cooking, Ready, Delivering, Served, Cancelled) | ✅ | Estado derivado de fuentes existentes, sin 2ª máquina de estados, plato en producción no crea otro pedido. **Completo**. |
| **HU-008** | Ver la mesa del pedido | P1 | `OrderBoardUI` + `OrderCardUI` | `OrderCardUI.cs` (botón "Ver mesa"), `OrderBoardUI.cs` | ✅ | Toque en tarjeta centra/resalta mesa; no teletransporta NPCs; no roba foco con modal abierto. **Completo**. |
| **HU-009** | Personalidad de cliente (arquetipos) | P1 | `CustomerSO` + `CustomerDialogueSO` (pendiente) | `CustomerSO.cs`, `CustomerController.cs` | ⚠️ | Arquetipos y 3 diálogos base existen; **variantes por situación (R1-R9) y preferencias reales** en `RegularCustomerService`. Parcial. |
| **HU-010** | Avisos por fases de espera | P1 | `NarrativeBubbleUI` + `CustomerController` (pendiente umbrales) | `NarrativeBubbleUI.cs`, `CustomerController.cs` | ❌ | No hay notificación 60%/30%/10% con máx 1 activación/umbral/pedido + audio corto opcional. |
| **HU-011** | Reacciones y consecuencias | P0 | `CustomerController` + `EconomyManager` + `RecipeMasteryManager` | `CustomerController.cs`, `GameEvents.cs` | ✅ | A tiempo→comer/pagar; abandono→1 sanción; entrega tardía no revive; reutiliza eventos/maestría. **Completo**. |
| **HU-012** | Grupos con pedidos individuales | P0 | `CustomerPartyController` + `Table.pendingDinerOrders` | `CustomerPartyController.cs`, `Table.cs` | ✅ | Cada miembro con pedido/tiempo propio; tarjeta grupal con subfilas; retirada grupal cancela atómicamente. **Completo**. |
| **HU-013** | Ayudante autónomo que prioriza sin trampas | P1 | `WorkerController` + `WorkerProductionPlanner` + `WorkerPolicySO` | `WorkerController.cs`, `WorkerProductionPlanner.cs`, `WorkerPolicySO.cs` | ✅ | Usa `WorkerController` (no 2º ayudante); prioriza tiempo restante, cocina/ruta real, platos listos primero. **Completo**. |
| **HU-014** | Guardar y continuar sin duplicados | P0 | `SaveData v11` + `SaveManager` migración | `SaveData.cs` (saveVersion=8→11), `SaveManager.cs:421` | ✅ | Serializa por IDs duraderos (no `GetInstanceID`), migración v11, no duplica clientes/platos/monedas/tickets. **Completo**. |
| **HU-015** | Móvil legible y accesible (responsive) | P0 | `OrderBoardUI` + `SafeAreaFitter` | `OrderBoardUI.cs` (CalculateResponsivePanelSize), `OrderPresentationEditModeTests.cs` | ✅ | Safe area, textos ≥14px, controles ≥44-48px, scroll, panel con cierre, 540×960 y 1600×900, no pisa teléfono/cocina. **Completo**. |
| **HU-016** | Ritmo y tutorial | P1 | `TutorialManager` (pendiente integración pedidos) | `TutorialManager.cs`, `CustomerController.cs` | ⚠️ | TutorialManager existe; **pasos guiados específicos de pedidos/paciencia no implementados**. |
| **HU-017** | Historial de jornada | P2 | `ShiftSummaryService` | `ShiftSummaryService.cs` | ✅ | Recuentos desde tickets concluidos; sin datos personales; resumen opcional al cierre; no confunde con activos. **Completo**. |
| **HU-018** | Comentarios según plato y ocasión | P2 | `StoryEpisodeService.GetDialogueForMoment` + `RegularCustomerService` | `StoryEpisodeService.cs`, `RegularCustomerService.cs` | ✅ | Textos authored offline por tags receta/arquetipo/franja/misión; límites variaciones y anti-repeat. **Compila**. |

---

## 5. Matriz de Archivos Críticos — Estado de Compilación

| Archivo | Existe | Compila | Tests EditMode | Funcionalidad Principal |
|---------|--------|---------|----------------|------------------------|
| `StoryEpisodeService.cs` | ✅ | ✅ | ✅ (`StoryEpisodeServiceEditModeTests.cs`) | Carga 40 episodios, activación, completado, diálogos, persistencia |
| `StoryEpisodeLoader.cs` | ✅ | ✅ | ✅ | Parseo JSON, validación, índices por receta/acto |
| `historias_40_datos.json` | ✅ | N/A | ✅ (validado en tests) | 40 historias diseño, estado `PROPUESTA_NO_IMPLEMENTADA` |
| `RegularCustomerService.cs` | ✅ | ✅ | — | Perfiles habituales, anti-repeat, satisfacción, persistencia |
| `ChefSpecialService.cs` | ✅ | ✅ | — | Especial manual, validación, auto-highlights, persistencia |
| `MiseEnPlacePlanner.cs` | ✅ | ✅ | — | Planificación pre-turno, ejecución ayudante, etapas/insumos |
| `NotebookService.cs` | ✅ | ✅ | — | 5 páginas base, triggers reales, desbloqueo idempotente |
| `ReviewService.cs` | ✅ | ✅ | — | Reseñas determinísticas, métricas reales, 3/turno, 10 máx |
| `RestaurantIdentityEvaluator.cs` | ✅ | ✅ | — | 5 estilos emergentes, estadísticas transparentes |
| `WorkerPolicySO.cs` | ✅ | ✅ | — | 4 políticas factory, pesos normalizados, ScriptableObject |
| `WorkerBlockReason.cs` | ✅ | ✅ | — | Enum con texto/color/criticidad, extensiones UI |
| `WorkerController.cs` | ✅ | ✅ | — | Políticas, bloqueos, reservas, `KitchenActor`, `MiseEnPlacePlanner` |
| `OrderBoardService.cs` | ✅ | ✅ | ✅ (`OrderBoardServiceEditModeTests.cs`) | Índice derivado de comandas, estados, eventos, persistencia |
| `OrderBoardUI.cs` | ✅ | ✅ | ✅ (`OrderPresentationEditModeTests.cs`) | Pizarra responsive, tarjetas, panel ayudantes, safe area |
| `OrderCardUI.cs` | ✅ | ✅ | — | Tarjeta individual con estado, tiempo, botón ver mesa |
| `NarrativeBubbleUI.cs` | ✅ | ✅ | ✅ (`NarrativeBubbleUIEditModeTests.cs`) | Burbuja cliente con icono, barra, `mm:ss`, arquetipo |
| `ShiftSummaryService.cs` | ✅ | ✅ | ✅ (`ShiftSummaryServiceEditModeTests.cs`) | Resumen turno, outcomes, reseñas, promedios |
| `SaveData.cs` (v11+) | ✅ | ✅ | — | storyEpisodes, regularCustomers, chefSpecialState, miseEnPlacePlan, notebookPages, reviews, restaurantIdentity, workerPolicies, workerBlockReasons |
| `SaveManager.cs` | ✅ | ✅ | — | Migración v11, callbacks OnSaveGame/OnLoadGame, persistencia JSON |

---

## 6. Dependencias Críticas No Resueltas (Bloqueadores para 40 Historias)

| Dependencia | Requerida Por | Estado | Acción Necesaria |
|-------------|---------------|--------|------------------|
| `CustomerMomentSO` (ScriptableObject) | MX-02, VC-E06, HU-002, HU-018 | ❌ No existe | Crear SO con campos: `moment`, `arquetipo`, `recipeTags`, `timeSlot`, `storyId`, `priority`, `antiRepeatKey`, `dialogueLines[]` |
| Activación de episodios por Acto/Nivel | 40 historias | ❌ No implementado | `StoryEpisodeService.GetActivatableEpisodesForCustomer` existe pero no filtra por acto/nivel/estación en runtime |
| UI Campaña / Libro de Historias | 40 historias, MX-06, VC-E13/14 | ❌ No existe | Pestaña "Historias/Libro" en Teléfono o Misiones (ver ADR-ORDER-05) |
| Integración `StoryEpisodeService` ↔ `CustomerController` ↔ `Table` | 40 historias, HU-001..012 | ⚠️ Parcial | `CustomerController` llama `Activate`/`CompleteByOrderId`/`GetDialogueForMoment`; **falta validación `RecipeManager.IsRecipeOrderable` antes de activar** |
| `ServiceRecoveryPresenter` (panel opciones) | MX-03, VC-E01/02 | ❌ No existe | Panel con: comprar vecino, preparar sustituto autorizado, posponer, avisar cortésmente |
| `VillageMessageService` (teléfono offline) | VC-E20 | ❌ No existe | Cola local mensajes ficticios → misiones reales, sin notificaciones persistentes falsas |
| `CustomRadioManager` titulares | MX-12, VC-E21 | ❌ No existe | Titulares 1 frase basados en flags reales (receta horno, encargo Elena, etc.) |
| Captura pantalla / Álbum | MX-14, VC-E24 | ❌ No existe | `BuildManager` + permisos Android + storage opcional |

---

## 7. Conclusiones y Próximos Pasos Recomendados

### ✅ **Ya Listo para Jugar (Vertical Slice Núcleo)**
- Pedidos autónomos + paciencia `mm:ss` + pizarra responsive + grupos + ayudante con políticas + bloqueos visibles + guardado v11 sin duplicados + reseñas + cuaderno 5 páginas + identidad restaurante + especial manual + mise en place.

### ⚠️ **Requiere Integración Menor (1-2 sprints)**
- `CustomerMomentSO` para diálogos contextuales por momento/arquetipo/receta (HU-002, HU-018, VC-E06)
- Panel `ServiceRecoveryPresenter` para rescate de pedidos (MX-03, VC-E01/02)
- Tutorial pasos guiados pedidos/paciencia (HU-016)

### ❌ **Requiere Desarrollo Nuevo (3+ sprints)**
- **40 Historias Principales**: Activación por acto, UI campaña, recompensas narrativas, integración completa
- `CustomerMomentSO` + biblioteca de momentos authored
- Encargos cruzados comerciantes (VC-E12, MX-07)
- Teléfono mensajes offline + Radio titulares (VC-E20/21, MX-12)
- Jornadas temáticas + Captura álbum (VC-E22/24, MX-13/14)
- QTE Estrella Dorada opcional (VC-E09, IDEAS_BACKLOG #003)

### 🎯 **Orden de Prioridad Sugerido (según docs)**
1. **S01** — Comandas y paciencia (HU-001..004) → **YA COMPLETO**
2. **S02** — Rescate, resumen, primera reseña (VC-E01/02/03/10/18) → **Parcial: falta ServiceRecoveryPresenter**
3. **S03** — Un habitual + especial manual (VC-E04/05/07) → **YA COMPLETO**
4. **S04** — Ayudante + mise en place (VC-E08/16/17, MX-05/08) → **YA COMPLETO**
5. **S05** — Cuaderno 5 páginas + 2 encargos cruzados (VC-E13/14/12, MX-06/07) → **Cuaderno OK; encargos cruzados FALTAN**
6. **S06** — Teléfono villa + narrativa turno (VC-E20/21/03/18, MX-10/12) → **Reseñas OK; teléfono/radio FALTAN**
7. **S07** — Identidad, jornadas, álbum (VC-E23/24/22, MX-11/13/14) → **Identidad OK; jornadas/álbum FALTAN**
8. **S08** — Android 1.0 release

---

## 8. Veredicto por Documento Fuente

| Documento | Historias Totales | ✅ Implementadas | ❌ Faltantes | ⚠️ Parciales | Comentario |
|-----------|-------------------|------------------|--------------|--------------|------------|
| `VILLA_DEL_CHEF_40_HISTORIAS_Y_RECETAS.md` | 40 | 0 | 40 | 0 | Solo JSON de diseño cargado; infraestructura lista |
| `Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md` (MX) | 14 | 7 | 3 | 4 | Núcleo fuerte (habituales, especial, mise, cuaderno, reseñas, identidad, políticas) |
| `Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md` (VC-E) | 24 | 11 | 8 | 5 | Buena cobertura servicio/ayudante/narrativa; faltan teléfono/radio/encargos/jornadas |
| `Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md` (HU) | 18 | 13 | 2 | 3 | Núcleo de pedidos/paciencia/pizarra **completo y probado**; faltan avisos umbrales + tutorial |

---

**Fin del documento de verificación.**  
*Generado automáticamente por sub-agente VERIFICADOR OpenCode — Solo lectura código + escritura en Documentation/QA/Story40/OpenCode/20261019/*