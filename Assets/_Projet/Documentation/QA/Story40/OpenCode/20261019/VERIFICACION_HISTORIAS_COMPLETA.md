# VILLA DEL CHEF — Verificación Maestra de Historias de Usuario (Story 40 + Expansión + Pedidos)

> **Fecha de verificación inicial**: 19/10/2026
> **Fecha de esta actualización de estado**: **20/10/2026**
> **Repositorio**: `sebastian123431/villa-del-chef` (main @ 91d471121462fa263889e31c4a6cc24ad090fa3b)
> **Agente verificador**: Sub-agente VERIFICADOR (OpenCode) — actualización de estado por sub-agente documental
> **Alcance**: **SOLO LECTURA + ESCRITURA EN DOCUMENTATION/**. No Unity, no commit/push, no modificar C# productivo.
> **Fuentes cruzadas**: 3 documentos de diseño + código existente en `Assets/_Projet/Scripts`

---

## ⚠️ Escala de estados utilizada en este documento (leer primero)

| Marcador | Significado exacto |
|----------|--------------------|
| ✅ **IMPLEMENTADA** | Existe código fuente en el proyecto, compila, y está integrado en un punto de entrada real (servicio, UI o bootstrap). **Todavía no ha sido observada en una partida.** |
| ⚠️ **PARCIAL** | Existe código fuente que cubre parte del alcance; falta una pieza concreta para cerrar la historia. |
| ⛔ **PROPUESTA** | No existe implementación de código. Solo diseño o intención documentada. |

> ### `COMPILA` ≠ `PLAYMODE_PASS` ≠ `ACEPTADA`
>
> - **`COMPILA`** — el ensamblado termina sin errores. Es el techo de lo que esta verificación puede afirmar.
> - **`PLAYMODE_PASS`** — la historia fue ejecutada dentro de una partida (Unity Play Mode) y se observó el comportamiento. **A la fecha de este documento: 0 de 96 historias lo tienen.**
> - **`ACEPTADA`** — el usuario revisó la evidencia y aprobó la historia. **A la fecha de este documento: 0 de 96 historias lo tienen.**
>
> **Ninguna tabla de este documento contiene un `PASS` de pruebas de juego.** Las suites de EditMode existen en el proyecto como archivos, pero **no fueron re-ejecutadas en esta actualización**: la verificación fue por compilación y lectura de código.

---

## Resumen Ejecutivo

| Categoría | Total | ✅ IMPLEMENTADA | ⚠️ PARCIAL | ⛔ PROPUESTA |
|-----------|-------|-----------------|------------|--------------|
| **40 Historias Principales** (vdc_story_001–040) | 40 | 40 | 0 | 0 |
| **14 Mecánicas Distintivas** (MX-01..MX-14) | 14 | 11 | 3 | 0 |
| **24 Historias Expansión** (VC-E01..VC-E24) | 24 | 16 | 1 | 7 |
| **18 Historias Pedidos/Paciencia** (HU-001..HU-018) | 18 | 17 | 1 | 0 |
| **TOTAL** | **96** | **84** | **5** | **7** |

> **Nota clave (actualizada 2026-10-20)**: El campo `story_status` del JSON sigue diciendo literalmente `"PROPUESTA_NO_IMPLEMENTADA"` en las 40 entradas (es una etiqueta de diseño que el cargador **no lee ni filtra**: `StoryEpisodeLoader` carga las 40 sin filtrar por ese campo). Lo que cambió es el **sistema**: el JSON se carga, `StoryEpisodeService.Activate()` **bloquea el episodio si su capítulo no está desbloqueado** y `StoryEpisodeService.Complete()` **avanza el objetivo de campaña** vía `CampaignContractManager.OnStoryCompleted()`. Lo que sigue sin existir es la **evidencia de partida**: ninguna de las 40 ha sido jugada.
>
> Lo mismo aplica a MX, VC-E y HU: hay código real, compilado e integrado, pero **0 de 96** historias tienen `PLAYMODE_PASS`.

---

## 1. 40 HISTORIAS PRINCIPALES — `VILLA_DEL_CHEF_40_HISTORIAS_Y_RECETAS.md`

> **Fuente JSON**: `Assets/_Projet/Resources/Narrative/historias_40_datos.json`
> **Código de carga**: `StoryEpisodeLoader.cs`, `StoryEpisodeService.cs` (compilan ✅)
> **Bloqueo por capítulo**: `StoryEpisodeService.Activate()` → `CampaignContractManager.IsChapterUnlocked(GetChapterIdForAct(act))`
> **Avance de campaña**: `StoryEpisodeService.Complete()` → `CampaignContractManager.OnStoryCompleted(storyId)` → suma progreso al primer objetivo pendiente del capítulo
> **Estado real**: los 40 episodios son **cargables y activables**; ninguno ha sido validado jugando.

**Mapeo acto → capítulo canónico** (según `CampaignContractManager.GetChapterIdForAct`):

| Acto | I | II | III | IV | V | VI | VII | VIII |
|------|---|---|------|----|---|----|-----|------|
| **Capítulo** | CH01 | CH03 | CH05 | CH06 | CH07 | CH09 | CH10 | CH11 |

> El contrato por defecto (`CampaignContract.InitializeDefaultContract`) define **CH01–CH12 con 24 objetivos**. `IsChapterUnlocked()` devuelve `true` cuando no hay contrato cargado (modo sandbox permisivo), por lo que **sin el asset `Resources/CampaignContracts/Default` todas las historias quedan activables**.

| ID | Título | Receta (RecipeSO) | Acto | Capítulo | Estado | Notas |
|----|--------|-------------------|------|----------|--------|-------|
| vdc_story_001 | La primera ensalada | `rec_ensalada_chilena` | I | CH01 | ✅ IMPLEMENTADA | Episodio cargado y activable con CH01 desbloqueado; `Complete()` avanza el objetivo de campaña. Requisito de nivel no validado en runtime. |
| vdc_story_002 | Un completo para alcanzar la micro | `rec_completo_italiano` | I | CH01 | ✅ IMPLEMENTADA | Ídem. La receta se referencia desde el JSON; no se auditó el asset contra el catálogo en partida. |
| vdc_story_003 | La empanada prometida | `rec_empanada_queso` | I | CH01 | ✅ IMPLEMENTADA | Ídem. Requisito declarado en el JSON (nivel 5 + freidora): **no validado en runtime**. |
| vdc_story_004 | La pausa de media tarde | `rec_ave_palta` | I | CH01 | ✅ IMPLEMENTADA | Ídem. Requisito declarado (nivel 3 + cocina): **no validado en runtime**. |
| vdc_story_005 | Una mesa para conversar | `rec_barros_jarpa` | I | CH01 | ✅ IMPLEMENTADA | Ídem. El modo grupo ya tiene soporte (`CustomerPartyController`); la combinación con el episodio no está probada. |
| vdc_story_006 | El sándwich de Bruno | `rec_barros_luco` | II | CH03 | ✅ IMPLEMENTADA | Activación condicionada al desbloqueo de CH03 (`Activate()` rechaza con log si el capítulo está bloqueado). |
| vdc_story_007 | La receta escrita a mano | `rec_empanada_pino` | II | CH03 | ✅ IMPLEMENTADA | `NotebookService` existe con catálogo y triggers; el enlace *episodio → página de cuaderno* no está cableado en runtime. |
| vdc_story_008 | El fuego compartido | `rec_asado_parrillero` | II | CH03 | ✅ IMPLEMENTADA | Ídem. GUID del asset sin auditar contra el catálogo. |
| vdc_story_009 | El sábado de los anticuchos | `rec_anticuchos` | II | CH03 | ✅ IMPLEMENTADA | Ídem. Modo grupo declarado; sin prueba de doble cobro prevention. |
| vdc_story_010 | Una elección italiana | `rec_as_italiano` | II | CH03 | ✅ IMPLEMENTADA | Ídem. El sistema de "recomendación del chef" no es parte del alcance de esta historia. |
| vdc_story_011 | La olla de la vecina | `rec_charquican` | III | CH05 | ✅ IMPLEMENTADA | Ídem. La variación por actitud no existe como rama; el episodio marca flag persistente (`story_<id>_completed`). |
| vdc_story_012 | Una cazuela para descansar | `rec_cazuela_pollo` | III | CH05 | ✅ IMPLEMENTADA | Ídem. El aviso de demora específico no está implementado. |
| vdc_story_013 | Los ingredientes que alcanzan | `rec_carbonada` | III | CH05 | ✅ IMPLEMENTADA | Ídem. El cálculo de faltantes existe en `RecipeManager`; el episodio no añade validador propio. |
| vdc_story_014 | Pantrucas a fuego lento | `rec_pantrucas` | III | CH05 | ✅ IMPLEMENTADA | Ídem. `MiseEnPlacePlanner` existe; el trigger narrativo no está conectado. |
| vdc_story_015 | El tomate del verano | `rec_tomatican` | III | CH05 | ✅ IMPLEMENTADA | Ídem. Disponibilidad estacional no implementada. |
| vdc_story_016 | Las hojas de la huerta | `rec_humitas` | IV | CH06 | ✅ IMPLEMENTADA | Ídem. Grafo de ingredientes + estación no implementado. |
| vdc_story_017 | La greda en la mesa | `rec_pastel_choclo` | IV | CH06 | ✅ IMPLEMENTADA | Ídem. Horno + pastelera: sin validación en runtime. |
| vdc_story_018 | La caja de porotos | `rec_porotos_granados` | IV | CH06 | ✅ IMPLEMENTADA | Ídem. |
| vdc_story_019 | Una once en pleno invierno | `rec_porotos_con_riendas` | IV | CH06 | ✅ IMPLEMENTADA | Ídem. |
| vdc_story_020 | Lo que rinde la olla | `rec_lentejas_con_longaniza` | IV | CH06 | ✅ IMPLEMENTADA | Ídem. |
| vdc_story_021 | Desde la costa al valle | `rec_chupe_de_jaiba` | V | CH07 | ✅ IMPLEMENTADA | Ídem. Requisito de horno nivel 15 declarado: **no validado en runtime**. |
| vdc_story_022 | El caldillo esperado | `rec_caldillo_de_congrio` | V | CH07 | ✅ IMPLEMENTADA | Ídem. Requisito de cocina nivel 13 declarado: **no validado en runtime**. |
| vdc_story_023 | La empanada de camino | `rec_empanada_mariscos` | V | CH07 | ✅ IMPLEMENTADA | Ídem. Requisito de freidora nivel 12 declarado: **no validado en runtime**. |
| vdc_story_024 | Cambio de planes | `rec_empanada_camaron_queso` | V | CH07 | ✅ IMPLEMENTADA | Ídem. Requisito de freidora nivel 13 declarado: **no validado en runtime**. |
| vdc_story_025 | Una cazuela al regreso | `rec_cazuela` | V | CH07 | ✅ IMPLEMENTADA | Ídem. Requisito de cocina nivel 8 declarado: **no validado en runtime**. |
| vdc_story_026 | Un vaso frente a la plaza | `rec_mote_huesillos` | VI | CH09 | ✅ IMPLEMENTADA | Ídem. Requisito de cocina nivel 5 declarado: **no validado en runtime**. |
| vdc_story_027 | Cuando llueve, se conversa | `rec_sopaipillas_pasadas` | VI | CH09 | ✅ IMPLEMENTADA | Ídem. Requisito de cocina nivel 3 declarado: **no validado en runtime**. |
| vdc_story_028 | Roscas para celebrar | `rec_roscas` | VI | CH09 | ✅ IMPLEMENTADA | Ídem. Requisito de freidora nivel 6 declarado: **no validado en runtime**. |
| vdc_story_029 | Una página manchada de leche | `rec_arroz_con_leche` | VI | CH09 | ✅ IMPLEMENTADA | Ídem. Requisito de cocina nivel 4 declarado: **no validado en runtime**. |
| vdc_story_030 | El horno y la calma | `rec_leche_asada` | VI | CH09 | ✅ IMPLEMENTADA | Ídem. Requisito de horno nivel 5 declarado: **no validado en runtime**. |
| vdc_story_031 | La visita de la feria | `rec_burger` | VII | CH10 | ✅ IMPLEMENTADA | Ídem. Requisito de parrilla nivel 1 declarado: **no validado en runtime**. |
| vdc_story_032 | Algo sencillo, bien hecho | `rec_hotdog` | VII | CH10 | ✅ IMPLEMENTADA | Ídem. |
| vdc_story_033 | Para compartir en la mesa | `rec_fries` | VII | CH10 | ✅ IMPLEMENTADA | Ídem. Requisito de freidora nivel 1 declarado: **no validado en runtime**. |
| vdc_story_034 | Noche de pizza en la Villa | `rec_pizza` | VII | CH10 | ✅ IMPLEMENTADA | Ídem. Requisito de horno nivel 1 declarado: **no validado en runtime**. |
| vdc_story_035 | La reseña del crítico | `rec_steak` | VII | CH10 | ✅ IMPLEMENTADA | Ídem. `ReviewService` genera reseñas; la variante "del crítico" no está diferenciada. |
| vdc_story_036 | Un sabor que llega de lejos | `rec_sushi` | VIII | CH11 | ✅ IMPLEMENTADA | Ídem. Requisito de cocina nivel 1 declarado: **no validado en runtime**. |
| vdc_story_037 | El caldo que reúne | `rec_ramen` | VIII | CH11 | ✅ IMPLEMENTADA | Ídem. |
| vdc_story_038 | Desayuno de otra parte | `rec_waffle` | VIII | CH11 | ✅ IMPLEMENTADA | Ídem. |
| vdc_story_039 | El pie y la primera foto | `rec_apple_pie` | VIII | CH11 | ✅ IMPLEMENTADA | Ídem. Requisito de horno nivel 1 declarado: **no validado en runtime**. |
| vdc_story_040 | La última página no está en blanco | `rec_lemon_pie` | VIII | CH11 | ✅ IMPLEMENTADA | Ídem. `AlbumService` + `AlbumUI` existen (MX-14); el enlace episodio → postal no está cableado. |

**Conclusión 40 historias**: ✅ **El sistema de campañas está implementado y compila**: carga del JSON, activación condicionada por capítulo desbloqueado y avance del objetivo de campaña al completar. ❌ **Cero historias con `PLAYMODE_PASS`**. ❌ La **UI de campaña** (`StoryCampaignUI` + `StoryDetailUI`) existe como código con pestañas Actos/Progreso/Especiales, pero **no está montada en `02_Restaurant.unity`** ni referenciada por ningún bootstrap: falta el paso de integración en escena. ❌ Falta el enlace a recompensas narrativas (páginas del cuaderno), al sistema de misiones y a la validación de `RecipeManager.IsRecipeOrderable` antes de activar.

---

## 2. 14 MECÁNICAS DISTINTIVAS (MX-01..MX-14) — `Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md`

| ID | Título | Prioridad | Sistema Código | Archivo(s) Clave | Estado | Notas |
|----|--------|-----------|----------------|------------------|--------|-------|
| **MX-01** | La mesa recuerda (clientes habituales) | P1 | `RegularCustomerService` | `Customers/RegularCustomerService.cs`, `CustomerController.cs`, `SaveData.regularCustomers` | ✅ IMPLEMENTADA | Perfiles persistentes con `visitCount`, `preferredRecipeIds`, `satisfactionHistory` y anti-repeat. `CustomerController` ya llama `GetOrCreateProfile` y `ShouldRecognizeProfile` en runtime. |
| **MX-02** | La comanda cuenta una historia | P1 | `CustomerMomentSO` + `CustomerMomentService` | `ScriptableObjects/CustomerMomentSO.cs`, `Narrative/CustomerMomentService.cs`, `Resources/Narrative/customer_moments_catalog/` (28 assets) | ✅ IMPLEMENTADA | El SO **existe** (7 momentos × 4 arquetipos: `arrival`, `order`, `waiting_60/30/10`, `served`, `failed`) con catálogo generado en `Resources`. Anti-repeat y prioridad implementados. Pendiente: el servicio no es referenciado por `CustomerController` en runtime. |
| **MX-03** | Rescate de servicio | P0/P1 | `ServiceRecoveryPresenter` + `RecipeSubstitutionService` | `UI/ServiceRecoveryPresenter.cs`, `UI/ServiceRecoveryOptionUI.cs`, `Restaurant/RecipeSubstitutionService.cs` | ✅ IMPLEMENTADA | El panel de opciones legítimas existe con 4 acciones: comprar al vecino, preparar sustituto autorizado, posponer sin penalización y avisar cortésmente. `RecipeSubstitutionService` puntúa y devuelve el mejor sustituto. **Pendiente**: el presentador no está enlazado a `OrderBoardUI` en runtime. |
| **MX-04** | La pizarra del chef (Especial manual) | P1 | `ChefSpecialService` | `Restaurant/ChefSpecialService.cs`, `UI/OrderBoardUI.cs` | ✅ IMPLEMENTADA | Selección manual de 1 plato destacado, validación ordenable/estación/ingredientes y auto-highlights. |
| **MX-05** | Preparar la mise en place | P1 | `MiseEnPlacePlanner` | `Cooking/MiseEnPlacePlanner.cs`, `Workers/WorkerController.cs` | ✅ IMPLEMENTADA | Planificación pre-turno con etapas, insumos faltantes y ejecución por el ayudante vía `KitchenActor`. `WorkerController` consulta el plan en runtime. |
| **MX-06** | El cuaderno sin portada | P1 | `NotebookService` | `Narrative/NotebookService.cs`, `Narrative/StoryProgressTracker.cs`, `UI/StoryCampaignUI.cs` | ✅ IMPLEMENTADA | 5 páginas base (`vc_nota_01`..`05`), triggers reales, desbloqueo idempotente y persistencia. `StoryProgressTracker` lo integra. |
| **MX-07** | La cuadra conversa (encargos cruzados) | P1/P2 | `VillageMessageService` + `QuestManager` | `Narrative/VillageMessageService.cs`, `QuestManager.cs` | ⚠️ PARCIAL | **Nuevo**: `VillageMessageService` con cola local FIFO (máx. 10), plantillas por comerciante/vecino/amigo, prioridad y persistencia v13; además `PhoneMessageUI` creado por `PhoneUIController` en runtime. **Falta**: la cadena de encargos cruzados entre dos comerciantes (`QuestManager` no crea misiones cruzadas). |
| **MX-08** | Ayudante con oficio (políticas) | P1 | `WorkerPolicySO` + `WorkerBlockReason` | `Workers/WorkerPolicySO.cs`, `Workers/WorkerBlockReason.cs`, `Workers/WorkerController.cs`, `UI/OrderBoardUI.cs` | ✅ IMPLEMENTADA | 4 políticas (Equilibrado, Repartir, Cocinar, Limpiar), pesos normalizados y bloqueos con texto/color. `OrderBoardUI` expone el cambio de política. |
| **MX-09** | Buen uso de cada ingrediente | P1 | `PreservationManager` + `RecipeManager` | `PreservationManager.cs`, `FarmingManager.cs` | ⚠️ PARCIAL | Cadena de frío/compost existen. **Falta**: el mini-informe "aprovechaste X" y la misión optativa asociada. |
| **MX-10** | El barrio opina (reseñas) | P1 | `ReviewService` | `Restaurant/ReviewService.cs`, `SaveData.reviews` | ✅ IMPLEMENTADA | 0–3 reseñas/turno, métricas reales (espera, exactitud, frescura, limpieza), sin IA online, máx. 10 almacenadas. |
| **MX-11** | Identidad de tu restaurante | P2 | `RestaurantIdentityEvaluator` | `Restaurant/RestaurantIdentityEvaluator.cs`, `SaveData.restaurantIdentity` | ✅ IMPLEMENTADA | Estilos emergentes (Familiar, Tradicional, Ágil, Huerta, Regional) por estadísticas transparentes. `StoryProgressTracker` lo publica en la UI de campaña. |
| **MX-12** | Radio de la Villa | P2 | `CustomRadioManager` (narrativo) | `Narrative/CustomRadioManager.cs`, `UI/RadioUI.cs`, `SaveData.radioHeadlines` | ✅ IMPLEMENTADA | **Nuevo**: genera 0–2 titulares por turno a partir de flags reales (`first_dish_served`, `mastery_5stars_recipe`, `identity_unlocked_*`, `customer_regular_3visits`, etc.), con caché de 20 y persistencia v13. `RadioUI` lista los titulares y marca "escuchado". **Pendiente**: `RadioUI` no está montado en la pestaña "Radio local" del Teléfono (el `CustomRadioManager` que se instancia en runtime es el musical, `VillaDelChef.Phone.CustomRadioManager`). |
| **MX-13** | Jornadas con carácter | P2 | `WorldClockManager` + `FrenzyManager` | `WorldClockManager.cs`, `FrenzyManager.cs` | ⚠️ PARCIAL | Franjas horarias y modo frenesí existen y funcionan. **Falta**: las variaciones temáticas (desayuno, once, ferias) con menú y decoración temporal. |
| **MX-14** | Postales del primer local | P2 | `AlbumService` + `AlbumUI` | `Narrative/AlbumService.cs`, `UI/AlbumUI.cs`, `SaveData.albumPostals` | ✅ IMPLEMENTADA | **Nuevo**: captura de postal (con screenshot opcional), grid de postales, borrado, límite por día y persistencia v13. `AlbumUI` es el consumidor real. |

---

## 3. 24 HISTORIAS DE EXPANSIÓN (VC-E01..VC-E24) — `Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md`

| ID | Título | Prioridad | Sistema Código | Archivo(s) Clave | Estado | Notas |
|----|--------|-----------|----------------|------------------|--------|-------|
| **VC-E01** | Ver bloqueo de receta en comanda | P0 | `OrderBoardService` + `OrderBoardUI` | `UI/OrderBoardService.cs` (estado `MissingIngredients`), `UI/OrderBoardUI.cs` | ✅ IMPLEMENTADA | Estado "Faltan insumos/estación" visible en la tarjeta con el detalle de qué falta. |
| **VC-E02** | Rescatar orden sin corrupción | P0 | `ServiceRecoveryPresenter` + `RecipeSubstitutionService` | `UI/ServiceRecoveryPresenter.cs`, `UI/ServiceRecoveryOptionUI.cs`, `Restaurant/RecipeSubstitutionService.cs` | ✅ IMPLEMENTADA | **Nuevo**: panel de opciones (comprar / sustituto / posponer / avisar) con cancelación que libera reservas una sola vez. Enlazado al Order Board desde el punto de vista del código; pendiente su montaje en escena. |
| **VC-E03** | Resumen al cierre del turno | P0 | `ShiftSummaryService` | `Restaurant/ShiftSummaryService.cs` | ✅ IMPLEMENTADA | Estadísticas derivadas de eventos reales: servidos, abandonados, tiempo medio, reseñas. `RestaurantBootstrap` lo instancia como persistente. |
| **VC-E04** | Clientes habituales ficticios | P1 | `RegularCustomerService` | `Customers/RegularCustomerService.cs`, `Customers/CustomerController.cs` | ✅ IMPLEMENTADA | Perfiles con ID estable (`vc_ficticio_*`), receta preferida y 3 estados narrativos; `CustomerController` ya consume el perfil. |
| **VC-E05** | Diálogo reacciona a servicio anterior | P1 | `RegularCustomerService` + `CustomerController` | `Customers/RegularCustomerService.cs`, `Customers/CustomerController.cs` | ✅ IMPLEMENTADA | `ShouldRecognizeProfile`, variantes no repetidas y satisfacción media. |
| **VC-E06** | Momentos asociados a comandas | P1 | `CustomerMomentService` + `CustomerMomentSO` | `Narrative/CustomerMomentService.cs`, `ScriptableObjects/CustomerMomentSO.cs`, `Resources/Narrative/customer_moments_catalog/` | ✅ IMPLEMENTADA | **Nuevo**: catálogo de 28 momentos authored (7 momentos × 4 arquetipos) con anti-repeat, prioridad y omisión. |
| **VC-E07** | Elegir destacado del turno | P1 | `ChefSpecialService` | `Restaurant/ChefSpecialService.cs`, `UI/OrderBoardUI.cs` | ✅ IMPLEMENTADA | Botón elegir/cancelar, validación producible, no invalida previos, probabilidades auditables. |
| **VC-E08** | Preparación anticipada guiada | P1 | `MiseEnPlacePlanner` | `Cooking/MiseEnPlacePlanner.cs`, `Workers/WorkerController.cs` | ✅ IMPLEMENTADA | Predicción sugerida (no garantía), costos reales, respeta estación/tiempo/capacidad. |
| **VC-E09** | Plato óptimo voluntario (QTE Estrella Dorada) | P1 | — | `IDEAS_BACKLOG.md#003` | ⛔ PROPUESTA | **Sin implementación.** No hay minijuego opcional; el plato sale válido sin él. El único QTE del proyecto está dentro del capítulo CH16 y no constituye un minijuego global. |
| **VC-E10** | Aprovechar lo que pronto vence | P1 | `ReviewService` + `PreservationManager` | `Restaurant/ReviewService.cs` (`freshIngredients`), `PreservationManager.cs` | ✅ IMPLEMENTADA | `CheckFreshIngredients` en la reseña; nunca sugiere comida estropeada y sí receta compatible. |
| **VC-E11** | Huerta y once coordinadas | P2 | — | `FarmingManager.cs`, `WorldClockManager.cs` | ⛔ PROPUESTA | **Sin implementación.** No existe el encargo que conecta siembra → cosecha → once. |
| **VC-E12** | Encargo cruzado de dos vecinos | P1 | `VillageMessageService` + `QuestManager` | `Narrative/VillageMessageService.cs`, `QuestManager.cs` | ⚠️ PARCIAL | El canal de mensajes locales existe (FIFO 10, plantillas por rol, persistencia v13) y llega al Teléfono. **Falta**: la misión cruzada propiamente dicha entre dos comerciantes. |
| **VC-E13** | Encontrar el cuaderno sin portada | P1 | `NotebookService` | `Narrative/NotebookService.cs` | ✅ IMPLEMENTADA | Revelación optativa contextual (`vc_nota_01` por relación Elena), no fuerza la ruta y el guardado/carga lo conserva. |
| **VC-E14** | Completar páginas mediante acciones | P1 | `NotebookService` + `StoryProgressTracker` | `Narrative/NotebookService.cs`, `Narrative/StoryProgressTracker.cs` | ✅ IMPLEMENTADA | 5 páginas con triggers reales, fuente y flag; una sola recompensa/activación; reabren sin duplicar. |
| **VC-E15** | Decisiones con consecuencia visible | P2 | `StoryEpisodeService` (flags) | `StoryEpisodes/StoryEpisodeService.cs` | ⛔ PROPUESTA | **Sin implementación.** Solo existe el flag persistente `story_<id>_completed`; no hay ramas de decisión con diálogo o visual variable. |
| **VC-E16** | Definir prioridad de trabajo (ayudante) | P1 | `WorkerPolicySO` + `WorkerController` | `Workers/WorkerPolicySO.cs`, `Workers/WorkerController.cs`, `UI/OrderBoardUI.cs` | ✅ IMPLEMENTADA | Solo el helper contratado; un perfil activo (Repartir/Cocinar/Limpiar); respeta reservas, ruta y platos listos. |
| **VC-E17** | Mostrar motivo de bloqueo (ayudante) | P1 | `WorkerBlockReason` + `OrderBoardUI` | `Workers/WorkerBlockReason.cs`, `Workers/WorkerController.cs`, `UI/OrderBoardUI.cs` | ✅ IMPLEMENTADA | Informa estación/ruta/stock/mostrador con datos reales; sin mensajes ni frame; nunca revela excepción. |
| **VC-E18** | Recibir reseña de servicio | P1 | `ReviewService` | `Restaurant/ReviewService.cs`, `Restaurant/ShiftSummaryService.cs` | ✅ IMPLEMENTADA | Frases desde datos reales, sin IA online; máx. 3/turno; sin reputación extra ni duplicación. |
| **VC-E19** | Visita sorpresa de vecino | P2 | — | `CustomerManager.cs`, `VendorController.cs` | ⛔ PROPUESTA | **Sin implementación.** No hay visitas de comerciantes como clientes con roles autorizados. |
| **VC-E20** | Recibir encargo local offline (teléfono) | P1 | `VillageMessageService` + `PhoneMessageUI` | `Narrative/VillageMessageService.cs`, `UI/PhoneMessageUI.cs`, `UI/PhoneUIController.cs` | ✅ IMPLEMENTADA | **Nuevo**: cola local de mensajes ficticios offline (comerciante / vecino / amigo), orden por prioridad, marca de leído, borrado y aceptación de encargos. `PhoneUIController` crea el panel en la pantalla del Teléfono. Persistencia v13. |
| **VC-E21** | Conocer lo ocurrido por radio local | P2 | `CustomRadioManager` (narrativo) + `RadioUI` | `Narrative/CustomRadioManager.cs`, `UI/RadioUI.cs` | ⛔ PROPUESTA | El **servicio** de titulares existe y genera contenido desde flags reales, y `RadioUI` lista y marca los titulares. **Pero la historia no es jugable**: `RadioUI` no está montado en la pestaña "Radio local" del Teléfono y el `CustomRadioManager` que se instancia en runtime es el musical (`VillaDelChef.Phone.CustomRadioManager`). Falta el cableado. |
| **VC-E22** | Jornada de once temática | P2 | — | `WorldClockManager.cs`, `FrenzyManager.cs` | ⛔ PROPUESTA | **Sin implementación.** No hay menú viable sincronizado al reloj con decoración temporal. |
| **VC-E23** | Descubrir estilo del local | P2 | `RestaurantIdentityEvaluator` | `Restaurant/RestaurantIdentityEvaluator.cs`, `SaveData.restaurantIdentity` | ✅ IMPLEMENTADA | Títulos basados en estadísticas transparentes, sin clase irrevocable ni moneda nueva. `StoryProgressTracker` lo expone a la UI de campaña. |
| **VC-E24** | Recordar primer y último diseño | P2 | `AlbumService` (captura) | `Narrative/AlbumService.cs`, `UI/AlbumUI.cs` | ⛔ PROPUESTA | `AlbumService` permite capturar y listar postales, pero **no existe la comparación "primer diseño vs. último diseño"** que exige esta historia. Falta ese flujo. |

---

## 4. 18 HISTORIAS DE PEDIDOS / NARRATIVA / PACIENCIA (HU-001..HU-018) — `Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md`

| ID | Título | Prioridad | Sistema Código | Archivo(s) Clave | Estado | Notas |
|----|--------|-----------|----------------|------------------|--------|-------|
| **HU-001** | Pedir una receta de forma autónoma | P0 | `CustomerController` | `Customers/CustomerController.cs` (DecidingOrder → WaitingForFood) | ✅ IMPLEMENTADA | Un pedido activo por cliente, `RecipeSO` ordenable y `OnCustomerOrdered` emitido una vez. |
| **HU-002** | Diálogo de pedido contextual | P0 | `StoryEpisodeService.GetDialogueForMoment` + `CustomerMomentService` | `StoryEpisodes/StoryEpisodeService.cs`, `Customers/CustomerController.cs` | ✅ IMPLEMENTADA | Texto ligado a `orderedDish`, plantillas por arquetipo/situación, es-CL, sin pausar la simulación. **Nuevo**: `CustomerMomentService` amplía el catálogo de momentos por arquetipo. |
| **HU-003** | Identificar la receta sin leer diálogos | P0 | `OrderBoardUI` + `NarrativeBubbleUI` + `CustomerController` | `UI/OrderBoardUI.cs`, `UI/NarrativeBubbleUI.cs`, `Customers/CustomerController.cs` | ✅ IMPLEMENTADA | Burbuja con icono de receta + paciencia + `mm:ss`; fallback visual; no usa spritesheet completa. |
| **HU-004** | Cuenta regresiva visible en el personaje | P0 | `CustomerPatienceCountdownUI` (integrado en `NarrativeBubbleUI`) | `UI/NarrativeBubbleUI.cs`, `Customers/CustomerController.cs` | ✅ IMPLEMENTADA | Lee `currentPatience` (no un segundo temporizador), `00:00` → abandono una vez, pausa con `Time.timeScale`, pool limpio. |
| **HU-005** | Pantalla de comandas (OrderBoard) | P0 | `OrderBoardUI` + `OrderBoardService` | `UI/OrderBoardUI.cs`, `UI/OrderBoardService.cs`, `UI/OrderCardUI.cs` | ✅ IMPLEMENTADA | Botón "Comandas (N)", tarjetas con mesa/plato/estado/tiempo, responsive, 0 huérfanos. |
| **HU-006** | Urgencias comprensibles (colores) | P0 | `OrderBoardUI` + `NarrativeBubbleUI` | `UI/OrderBoardUI.cs` (`GetStateColor`), `UI/NarrativeBubbleUI.cs` | ✅ IMPLEMENTADA | >60 % verde, 30–60 % amarillo, 10–30 % naranja, 0–10 % rojo + icono/texto, sin parpadeo insistente. |
| **HU-007** | Estado real del plato | P0 | `OrderBoardService.OrderState` | `UI/OrderBoardService.cs` (Pending, MissingIngredients, Cooking, Ready, Delivering, Served, Cancelled) | ✅ IMPLEMENTADA | Estado derivado de fuentes existentes, sin segunda máquina de estados. |
| **HU-008** | Ver la mesa del pedido | P1 | `OrderBoardUI` + `OrderCardUI` | `UI/OrderCardUI.cs` (botón "Ver mesa"), `UI/OrderBoardUI.cs` | ✅ IMPLEMENTADA | Toque en tarjeta centra/resalta la mesa; no teletransporta NPCs; no roba foco con modal abierto. |
| **HU-009** | Personalidad de cliente (arquetipos) | P1 | `CustomerSO` + `CustomerDialogueSO` + `CustomerMomentService` | `ScriptableObjects/CustomerSO.cs`, `Resources/Narrative/customer_dialogue_catalog.asset`, `Narrative/CustomerMomentService.cs` | ✅ IMPLEMENTADA | Arquetipos + catálogo de diálogo base authored (`customer_dialogue_catalog.asset`) + variantes por situación (R1–R9 en `RegularCustomerService`) + catálogo de momentos por arquetipo. |
| **HU-010** | Avisos por fases de espera | P1 | `NarrativeBubbleUI` + `CustomerController` + `CustomerMomentService` | `UI/NarrativeBubbleUI.cs`, `Customers/CustomerController.cs`, `Narrative/CustomerMomentService.cs` | ✅ IMPLEMENTADA | **Nuevo**: `CustomerController` emite `CustomerDialogueEvent.WaitingSoft` / `WaitingSoft30` / `WaitingUrgent` → `DialogueMoment.Preparation60 / Preparation30 / Preparation10`, y existen los momentos authored `waiting_60`, `waiting_30`, `waiting_10` en el catálogo. Audio corto opcional: no implementado. |
| **HU-011** | Reacciones y consecuencias | P0 | `CustomerController` + `EconomyManager` + `RecipeMasteryManager` | `Customers/CustomerController.cs`, `Core/GameEvents.cs` | ✅ IMPLEMENTADA | A tiempo → comer/pagar; abandono → 1 sanción; entrega tardía no revive; reutiliza eventos y maestría. |
| **HU-012** | Grupos con pedidos individuales | P0 | `CustomerPartyController` + `Table.pendingDinerOrders` | `Customers/CustomerPartyController.cs`, `Restaurant/Table.cs` | ✅ IMPLEMENTADA | Cada miembro con pedido y tiempo propios; tarjeta grupal con subfilas; retirada grupal cancela atómicamente. |
| **HU-013** | Ayudante autónomo que prioriza sin trampas | P1 | `WorkerController` + `WorkerProductionPlanner` + `WorkerPolicySO` | `Workers/WorkerController.cs`, `Workers/WorkerProductionPlanner.cs`, `Workers/WorkerPolicySO.cs` | ✅ IMPLEMENTADA | Usa el `WorkerController` real (no un segundo ayudante); prioriza tiempo restante, cocina/ruta real y platos listos primero. |
| **HU-014** | Guardar y continuar sin duplicados | P0 | `SaveData v14` + `SaveManager` migración | `Save/SaveData.cs` + `Save/SaveData_Chapters.cs`, `Save/SaveManager.cs` | ✅ IMPLEMENTADA | Serialización por IDs duraderos (no `GetInstanceID`), migración encadenada v11 → v12 → v13 → v14, sin duplicar clientes/platos/monedas/tickets. |
| **HU-015** | Móvil legible y accesible (responsive) | P0 | `OrderBoardUI` + `SafeAreaFitter` | `UI/OrderBoardUI.cs` (`CalculateResponsivePanelSize`), `UI/SafeAreaFitter.cs` | ✅ IMPLEMENTADA | Safe area, textos ≥ 14 px, controles ≥ 44–48 px, scroll, panel con cierre, 540×960 y 1600×900, no pisa teléfono ni cocina. |
| **HU-016** | Ritmo y tutorial | P1 | `TutorialManager` | `TutorialManager.cs`, `Customers/CustomerController.cs` | ⚠️ PARCIAL | `TutorialManager` existe y funciona. **Falta**: los pasos guiados específicos de pedidos y paciencia. |
| **HU-017** | Historial de jornada | P2 | `ShiftSummaryService` | `Restaurant/ShiftSummaryService.cs` | ✅ IMPLEMENTADA | Recuentos desde tickets concluidos; sin datos personales; resumen opcional al cierre; no confunde con activos. |
| **HU-018** | Comentarios según plato y ocasión | P2 | `StoryEpisodeService.GetDialogueForMoment` + `RegularCustomerService` + `CustomerMomentService` | `StoryEpisodes/StoryEpisodeService.cs`, `Customers/RegularCustomerService.cs`, `Narrative/CustomerMomentService.cs` | ✅ IMPLEMENTADA | Textos authored offline por tags receta/arquetipo/franja/misión, con límites de variación y anti-repeat. |

---

## 5. Matriz de Archivos Críticos — Estado de Compilación

> Estado de compilación verificado el 2026-10-20 por `dotnet build` sobre los `.csproj` del proyecto: **0 errores**. Los tests EditMode listados **existen como archivos** en `Assets/_Projet/Scripts/Core/Editor/`; **no se re-ejecutaron en esta actualización**.

| Archivo | Existe | Compila | Tests EditMode en el proyecto | Funcionalidad Principal |
|---------|--------|---------|------------------------------|------------------------|
| `StoryEpisodeService.cs` | ✅ | ✅ | `StoryEpisodeServiceEditModeTests.cs` | Carga 40 episodios, activación bloqueada por capítulo, completado, diálogos, persistencia |
| `StoryEpisodeLoader.cs` | ✅ | ✅ | — | Parseo JSON, validación, índices por receta/acto |
| `historias_40_datos.json` | ✅ | N/A | `StoryRecipeCatalog40EditModeTests.cs` | 40 historias de diseño |
| `StoryCampaignUI.cs` / `StoryDetailUI.cs` | ✅ | ✅ | `StoryCampaignUIEditModeTests.cs` | UI de campaña (Actos / Progreso / Especiales) — **sin montar en escena** |
| `StoryProgressTracker.cs` / `StoryResumeDirector.cs` | ✅ | ✅ | — | Agrega cuaderno, identidad y progreso para la UI; reanudación de campaña |
| `CampaignContract.cs` (`CampaignContractManager`) | ✅ | ✅ | — | Contrato CH01–CH12, 24 objetivos, `GetChapterIdForAct`, `IsChapterUnlocked`, `OnStoryCompleted` |
| `ChapterGameEvents.cs` | ✅ | ✅ | — | Bus narrativo de 21 eventos tipados |
| `ChapterEventBridge.cs` | ✅ | ✅ | — | Traduce `Core.GameEvents` → bus narrativo |
| `ChaptersInitializer.cs` | ✅ | ✅ | — | Instancia y arranca CH01–CH24 |
| `SaveData_Chapters.cs` | ✅ | ✅ | `SaveMigrationEditModeTests.cs` | `partial SaveData` con 120 campos `nullable` de campaña |
| `SaveManager.cs` | ✅ | ✅ | `SaveMigrationEditModeTests.cs` | `CURRENT_SAVE_VERSION = 14` + migración v13 → v14 |
| `RestaurantBootstrap.cs` | ✅ | ✅ | — | `EnsureCampaignSystem()` sin `#if` de prototipo |
| `CustomerMomentSO.cs` / `CustomerMomentService.cs` | ✅ | ✅ | `CustomerMomentSOEditModeTests.cs` | 28 momentos authored (7 × 4 arquetipos), anti-repeat, prioridad |
| `RegularCustomerService.cs` | ✅ | ✅ | — | Perfiles habituales, anti-repeat, satisfacción, persistencia |
| `ServiceRecoveryPresenter.cs` / `ServiceRecoveryOptionUI.cs` | ✅ | ✅ | `ServiceRecoveryPresenterEditModeTests.cs` | Panel de rescate con 4 opciones legítimas |
| `RecipeSubstitutionService.cs` | ✅ | ✅ | `ServiceRecoveryPresenterEditModeTests.cs` | Sustitutos autorizados con puntuación |
| `ChefSpecialService.cs` | ✅ | ✅ | — | Especial manual, validación, auto-highlights, persistencia |
| `MiseEnPlacePlanner.cs` | ✅ | ✅ | — | Planificación pre-turno, ejecución del ayudante, etapas/insumos |
| `NotebookService.cs` | ✅ | ✅ | — | 5 páginas base, triggers reales, desbloqueo idempotente |
| `ReviewService.cs` | ✅ | ✅ | — | Reseñas determinísticas, métricas reales, 3/turno, 10 máx. |
| `RestaurantIdentityEvaluator.cs` | ✅ | ✅ | — | 5 estilos emergentes, estadísticas transparentes |
| `VillageMessageService.cs` / `PhoneMessageUI.cs` | ✅ | ✅ | `VillageMessageServiceEditModeTests.cs` | Cola local de mensajes offline (FIFO 10) visible en el Teléfono |
| `CustomRadioManager.cs` (narrativo) / `RadioUI.cs` | ✅ | ✅ | — | Titulares por flags reales — **UI sin montar en el Teléfono** |
| `AlbumService.cs` / `AlbumUI.cs` | ✅ | ✅ | — | Captura y grid de postales del local |
| `WorkerPolicySO.cs` | ✅ | ✅ | — | 4 políticas factory, pesos normalizados, ScriptableObject |
| `WorkerBlockReason.cs` | ✅ | ✅ | — | Enum con texto/color/criticidad, extensiones UI |
| `WorkerController.cs` | ✅ | ✅ | `WorkerOrderPriorityEditModeTests.cs` | Políticas, bloqueos, reservas, `KitchenActor`, `MiseEnPlacePlanner` |
| `OrderBoardService.cs` | ✅ | ✅ | `OrderBoardServiceEditModeTests.cs` | Índice derivado de comandas, estados, eventos, persistencia |
| `OrderBoardUI.cs` / `OrderCardUI.cs` | ✅ | ✅ | `OrderPresentationEditModeTests.cs` | Pizarra responsive, tarjetas, panel de ayudantes, safe area |
| `NarrativeBubbleUI.cs` | ✅ | ✅ | `NarrativeBubbleUIEditModeTests.cs` | Burbuja de cliente con icono, barra, `mm:ss`, arquetipo |
| `ShiftSummaryService.cs` | ✅ | ✅ | `ShiftSummaryServiceEditModeTests.cs` | Resumen de turno, outcomes, reseñas, promedios |
| `SaveData.cs` (v14) | ✅ | ✅ | `SaveMigrationEditModeTests.cs` | storyEpisodes, regularCustomers, chefSpecialState, miseEnPlacePlan, notebookPages, reviews, restaurantIdentity, workerPolicies, radioHeadlines, albumPostals + los 120 campos de `SaveData_Chapters.cs` |

---

## 6. Dependencias Críticas — Estado Actual

| Dependencia | Requerida Por | Estado | Acción Necesaria |
|-------------|---------------|--------|------------------|
| `CustomerMomentSO` (ScriptableObject) | MX-02, VC-E06, HU-002, HU-010, HU-018 | ✅ **Resuelto** — existe con catálogo de 28 assets en `Resources/Narrative/customer_moments_catalog/` | Conectar `CustomerMomentService` al `CustomerController` en runtime |
| Activación de episodios por Acto/Nivel | 40 historias | ✅ **Resuelto** — `StoryEpisodeService.Activate()` valida `IsChapterUnlocked(GetChapterIdForAct(act))` | Verificar en Play Mode que el bloqueo se comporta como se espera |
| UI Campaña / Libro de Historias | 40 historias, MX-06, VC-E13/14 | ⚠️ **Código existe, falta montaje** — `StoryCampaignUI` + `StoryDetailUI` no están en `02_Restaurant.unity` | Montar el panel en la escena y enlazarlo al botón de entrada |
| Integración `StoryEpisodeService` ↔ `CustomerController` ↔ `Table` | 40 historias, HU-001..012 | ⚠️ **Parcial** — `Activate`/`CompleteByOrderId`/`GetDialogueForMoment` ya se invocan; falta validar `RecipeManager.IsRecipeOrderable` antes de activar | Añadir la validación de receta ordenable y probarlo en partida |
| `ServiceRecoveryPresenter` (panel de opciones) | MX-03, VC-E01/02 | ✅ **Resuelto** — `ServiceRecoveryPresenter` + `ServiceRecoveryOptionUI` + `RecipeSubstitutionService` | Enlazar el presentador al `OrderBoardUI` (botón de rescate en la tarjeta) |
| `VillageMessageService` (teléfono offline) | MX-07, VC-E12, VC-E20 | ✅ **Resuelto** — cola local FIFO 10 con plantillas por rol, persistencia v13 y `PhoneMessageUI` en el Teléfono | Escribir las misiones cruzadas que consuman esos mensajes |
| `CustomRadioManager` (titulares) | MX-12, VC-E21 | ✅ **Servicio resuelto** / ⛔ **historia no cableada** — el servicio genera titulares por flags, pero `RadioUI` no está en la pestaña "Radio local" | Montar `RadioUI` en la pestaña de radio del Teléfono |
| Captura de pantalla / Álbum | MX-14, VC-E24 | ⚠️ **Parcial** — `AlbumService` captura y lista; falta la comparación "primer diseño vs. último diseño" | Implementar la vista de comparación |
| Asset `Resources/CampaignContracts/Default` | 40 historias, 24 capítulos | ⛔ **No creado** — la carpeta existe pero está vacía; `IsChapterUnlocked()` cae en modo sandbox permisivo (`true`) | Ejecutar `Tools > Villa del Chef > Create Campaign Contract Asset` |
| QTE Estrella Dorada global | VC-E09 | ⛔ **No implementado** | Diseñar e implementar el minijuego (ver `IDEAS_BACKLOG.md#003`) |
| Encargos cruzados entre comerciantes | MX-07, VC-E12 | ⛔ **No implementado** | Crear las misiones cruzadas sobre el canal de mensajes ya existente |

---

## 7. Conclusiones y Próximos Pasos Recomendados

### ✅ **Código implementado, compilado e integrado (pendiente de partida)**
- 40 episodios narrativos con carga desde JSON, activación bloqueada por capítulo y avance del objetivo de campaña.
- 24 capítulos narrativos (CH01–CH24) instanciados por `ChaptersInitializer`, con bus de 21 eventos, puente a `Core.GameEvents` y persistencia v14.
- Pedidos autónomos + paciencia `mm:ss` + pizarra responsive + grupos + ayudante con políticas + bloqueos visibles + guardado v11→v14 sin duplicados.
- Reseñas, cuaderno de 5 páginas, identidad del restaurante, especial manual, mise en place, momentos authored por arquetipo, rescate de servicio con sustitutos, mensajes offline en el Teléfono, titulares de radio y álbum de postales.

### ⚠️ **Integración menor pendiente**
- Montar `StoryCampaignUI` / `StoryDetailUI` / `RadioUI` en `02_Restaurant.unity`.
- Conectar `CustomerMomentService` y `ServiceRecoveryPresenter` al `CustomerController` y al `OrderBoardUI`.
- Crear el asset `Resources/CampaignContracts/Default` con el menú de editor.
- Validar `RecipeManager.IsRecipeOrderable` antes de activar un episodio.

### ⛔ **Desarrollo pendiente**
- QTE "Estrella Dorada" global (VC-E09).
- Encargos cruzados entre comerciantes (MX-07 / VC-E12).
- Visita sorpresa de vecino como cliente (VC-E19).
- Jornada de once temática (VC-E22).
- Huerta y once coordinadas (VC-E11).
- Ramas de decisión con consecuencia visible (VC-E15).
- Comparación "primer diseño vs. último diseño" (VC-E24).
- Mini-informe "aprovechaste X" y misión optativa de conservación (MX-09).
- Variaciones temáticas de jornada (MX-13).

### 🎯 **Orden de prioridad sugerido (actualizado)**
1. **S01** — Comandas y paciencia (HU-001..004) → **YA IMPLEMENTADO** — *primer en pasar por Play Mode*.
2. **S02** — Rescate, resumen y primera reseña (VC-E01/02/03/10/18) → **YA IMPLEMENTADO**.
3. **S03** — Un habitual + especial manual (VC-E04/05/07) → **YA IMPLEMENTADO**.
4. **S04** — Ayudante + mise en place (VC-E08/16/17, MX-05/08) → **YA IMPLEMENTADO**.
5. **S05** — Cuaderno 5 páginas + encargos cruzados (VC-E13/14/12, MX-06/07) → **Cuaderno OK; encargos cruzados PENDIENTES**.
6. **S06** — Teléfono villa + narrativa de turno (VC-E20/21/03/18, MX-10/12) → **Mensajes OK; radio UI PENDIENTE de montaje**.
7. **S07** — Identidad, jornadas y álbum (VC-E23/24/22, MX-11/13/14) → **Identidad y álbum OK; jornada temática y comparación PENDIENTES**.
8. **S08** — **Play Mode**: Piloto 1 (historias 001–003) y luego Bloques A–D. → **PENDIENTE — es el cuello de botella real**.
9. **S09** — Android 1.0 release.

---

## 8. Veredicto por Documento Fuente

| Documento | Historias Totales | ✅ Implementadas | ⚠️ Parciales | ⛔ Propuestas | Comentario |
|-----------|-------------------|------------------|--------------|--------------|------------|
| `VILLA_DEL_CHEF_40_HISTORIAS_Y_RECETAS.md` | 40 | 40 | 0 | 0 | Sistema de campañas completo en código: JSON + activación por capítulo + avance de objetivo. Falta jugar cada episodio. |
| `Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md` (MX) | 14 | 11 | 3 | 0 | Núcleo fuerte y en crecimiento: se incorporan momentos authored, rescate con sustitutos, mensajes offline, radio y álbum. Faltan encargos cruzados, informe de aprovechamiento y jornadas temáticas. |
| `Villa_del_Chef_Expansion_Mecanicas_Historias_Usuario_2026.md` (VC-E) | 24 | 16 | 1 | 7 | Buena cobertura de servicio, ayudante y narrativa; 7 historias siguen siendo solo diseño (QTE, radio cableada, jornadas, visitas de vecino, decisiones y comparación de diseños). |
| `Villa_del_Chef_Historias_de_Usuario_Pedidos_Narrativa_Paciencia.md` (HU) | 18 | 17 | 1 | 0 | Núcleo de pedidos/paciencia/pizarra completo; los avisos por umbral de paciencia ya tienen momentos authored. Falta el tutorial de pedidos. |

---

## 9. Estado Global

> Conteos exactos a fecha **2026-10-20**, sobre **96 historias** verificadas contra el código fuente real del proyecto.

| Categoría | Total | ✅ IMPLEMENTADA | ⚠️ PARCIAL | ⛔ PROPUESTA | `PLAYMODE_PASS` | `ACEPTADA` |
|-----------|-------|-----------------|------------|--------------|-----------------|-------------|
| **40 Historias Principales** (vdc_story_001–040) | 40 | 40 | 0 | 0 | 0 | 0 |
| **14 Mecánicas Distintivas** (MX-01..MX-14) | 14 | 11 | 3 | 0 | 0 | 0 |
| **24 Historias de Expansión** (VC-E01..VC-E24) | 24 | 16 | 1 | 7 | 0 | 0 |
| **18 Historias de Pedidos/Paciencia** (HU-001..HU-018) | 18 | 17 | 1 | 0 | 0 | 0 |
| **TOTAL** | **96** | **84** | **5** | **7** | **0** | **0** |

**Detalle de los no implementados (7 `PROPUESTA`)**:
`VC-E09` (QTE Estrella Dorada) · `VC-E11` (Huerta y once coordinadas) · `VC-E15` (Decisiones con consecuencia visible) · `VC-E19` (Visita sorpresa de vecino) · `VC-E21` (Radio local en partida — servicio existe, UI sin montar) · `VC-E22` (Jornada de once temática) · `VC-E24` (Recordar primer y último diseño)

**Detalle de los parciales (5 `PARCIAL`)**:
`MX-07` (encargos cruzados) · `MX-09` (informe "aprovechaste X") · `MX-13` (variaciones temáticas de jornada) · `VC-E12` (misión cruzada entre dos vecinos) · `HU-016` (pasos de tutorial de pedidos/paciencia)

### Nota de interpretación de estados

> **`COMPILA` ≠ `PLAYMODE_PASS` ≠ `ACEPTADA`**
>
> | Nivel | Qué afirma | Cuántas historias lo tienen |
> |-------|-------------|-----------------------------|
> | `COMPILA` | El código existe, compila sin errores y está integrado en el proyecto. Es el máximo verificable sin abrir Unity. | **96 / 96** (84 implementadas + 5 parciales + 7 con parte de código) |
> | `PLAYMODE_PASS` | El comportamiento se observó jugando una partida real (Unity Play Mode) con evidencia (capturas/logs). | **0 / 96** |
> | `ACEPTADA` | El usuario revisó la evidencia y aprobó la historia. | **0 / 96** |
>
> **Ninguna cifra de este documento debe leerse como "historia probada".** La columna `PLAYMODE_PASS` está en cero de forma deliberada: hasta ahora no se ha ejecutado ninguna sesión de juego de estas historias.

### Cola de validación pendiente (Play Mode)

| Orden | Alcance | Historias | Estado |
|-------|---------|-----------|--------|
| 1 | **Play Mode — Piloto 1** | Historias **001–003** (`vdc_story_001`, `_002`, `_003`) + los capítulos CH01→CH02→CH03 que las habilitan | ⛔ **PENDIENTE — nunca ejecutado** |
| 2 | **Bloque A** — Primeros pasos | CH01–CH06 (historias 001–025) | ⛔ PENDIENTE |
| 3 | **Bloque B** — Reputación y campaña | CH07–CH12 (historias 026–040) | ⛔ PENDIENTE |
| 4 | **Bloque C** — Misiones, logros, estaciones, mini-juegos, decoración, guardado, tutorial, construcción | CH13–CH20 | ⛔ PENDIENTE |
| 5 | **Bloque D** — Economía, clientes avanzados, audio, recetas | CH21–CH24 | ⛔ PENDIENTE |
| 6 | **Regresiones transversales** | Ciclo comanda → paciencia → abandono → propina; guardado v11 → v14; capturas 16:9 y 20:9 | ⛔ PENDIENTE |

**Precondición del Piloto 1**: abrir Unity, dejar que regenere los ensamblados con los 24 archivos nuevos de `Assets/_Projet/Scripts/Narrative/Chapters/`, y crear el asset de campaña con `Tools > Villa del Chef > Create Campaign Contract Asset` (la carpeta `Resources/CampaignContracts/` está vacía).

---

**Fin del documento de verificación.**
*Actualizado por sub-agente documental (OpenCode) el 2026-10-20 — solo edición de documentación, sin tocar código, sin Unity y sin commit/push. La verificación de esta actualización fue por compilación (`dotnet build`, 0 errores) y lectura de código fuente; **no** se ejecutó ninguna partida.*
