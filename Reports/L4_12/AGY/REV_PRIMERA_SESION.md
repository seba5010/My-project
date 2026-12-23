# Revisión — Primera Sesión (FIX_PRIMERA_SESION + código)

**Fecha:** 2026-12-22  
**Alcance (solo lectura):** `Reports/L4_12/AGY/FIX_PRIMERA_SESION.md`, `RecipeManager.AreIngredientsObtainable/CanObtainOrProduceIngredient/IsRecipeOrderable/GetAvailableMenuRecipes/ChooseOrderRecipe/GetRandomUnlockedRecipe`, `RestaurantBootstrap` (starter pack), y pruebas Editor que llaman esas APIs.  
**No se editó código ni se ejecutó Unity.**

## Resumen

- El fix de starter pack para `rec_ensalada_chilena` es coherente con la receta real: nivel 1, `Cocina`, automática, no oculta (`Resources/Recipes/rec_ensalada_chilena.asset`: `unlockLevel: 1`, `requiredStation: 0`, `hiddenInV1: 0`) y requiere `ing_tomate_picado` x2 + `ing_cebolla_picada` x1 (`rec_ensalada_chilena.asset` líneas 24-27). Los ingredientes son comprables (`ing_tomate_picado.asset` buyPrice 6, `ing_cebolla_picada.asset` buyPrice 19), así que el filtro nuevo no los bloquearía.
- El filtro recursivo en `RecipeManager` evita el falso positivo de auditoría de papaya (cadena producible), pero introduce cambios de comportamiento/costo en selección de pedidos y en runners/tests que asumían recetas ordenables con menos precondiciones.

## Hallazgos

### 1) [Medio] Costo por pedido: `IsRecipeOrderable` ahora hace validación recursiva y se llama en bucle varias veces por cliente

**Evidencia**
- Nueva lógica recursiva: `RecipeManager.IsRecipeOrderable` llama `HasAvailableStationFor` y `AreIngredientsObtainable` (`Assets/_Projet/Scripts/Managers/RecipeManager.cs:321-404`). `CanObtainOrProduceIngredient` recorre productores en `allRecipes` y, si hay appliances activos, también crafts (`:343-404`).
- `GetAvailableMenuRecipes()` itera todas las recetas y llama `IsRecipeOrderable` por cada una (`:304-315`). `GetRandomUnlockedRecipe()` hace `GetAvailableMenuRecipes()` + `ChooseOrderRecipe()` (`:703-706`).
- `ChooseOrderRecipe()` vuelve a llamar `IsRecipeOrderable` para el compañero y para cada candidato (`:589-623`).
- `CustomerController.SelectDishFromMenu()` llama `IsRecipeOrderable` por cada plato listo en mostrador (`Assets/_Projet/Scripts/Customers/CustomerController.cs:2256-2285`), luego `GetAvailableMenuRecipes()` (`:2293`), luego `ChooseOrderRecipe()` (`:2304`), luego `IsRecipeOrderable` por preferencia (`:2315`) y fallback a `GetRandomUnlockedRecipe()` (`:2328`).
- Además `CustomerController` ya había validado/reintentado con `IsRecipeOrderable/GetRandomUnlockedRecipe` antes de pedir (`:1499-1508`).

**Escenario/impacto**
- Se ejecuta al elegir pedido de cada cliente (hot path de gameplay móvil). Para ~80-90 `RecipeSO` (incluye `prep_*`) y 1-5 ingredientes por receta, cada `IsRecipeOrderable` puede hacer: escaneo de platos listos + escaneo de estaciones + escaneo de recetas para buscar productores por ingrediente. En el peor caso son varios miles de comprobaciones C# simples por decisión de pedido; normalmente barato en CPU, pero es más trabajo que antes y hay redundancia clara.
- Hay patrón O(n²) sobre mostrador: `SelectDishFromMenu` recorre `readyDishes` llamando `IsRecipeOrderable` (`CustomerController.cs:2260-2263`) y `IsRecipeOrderable` vuelve a recorrer `readyDishes` internamente (`RecipeManager.cs:325-327`). `GetCandidateRecipesOrdered()` repite el mismo patrón (`CustomerController.cs:2347-2358`).
- Mitigación actual: no llama `Resources.LoadAll<CraftingRecipeSO>` en el caso común porque solo entra al bloque de crafts si `ApplianceWorkstation.Active.Count > 0` (`RecipeManager.cs:368-375,419-423`).

### 2) [Medio] Falso negativo posible para recetas cocinables cuyos insumos solo se obtienen por mecánicas no modeladas por RecipeSO/CraftingRecipeSO

**Evidencia**
- El nuevo criterio de obtenibilidad solo acepta: comprable (`buyPrice > 0` y no `Descompuesto`), stock suficiente en `InventoryManager`, productor `RecipeSO` desbloqueado con estación activa, o `CraftingRecipeSO` de ingrediente en appliance activo (`RecipeManager.cs:343-404`).
- No considera transformaciones por lavado/preservación realizadas por estaciones de lavado/preservación (no hay ruta equivalente a “lavar ingrediente” en este filtro). La pregunta pedía revisar “ingredientes con PreservationState lavado o congelado”.

**Verificación de datos (casos revisados)**
- Los ingredientes lavados revisados son comprables y no quedan fuera por estado: `ing_lettuce_lavada.asset` (`buyPrice: 8`, `preservationState: 1`) y `ing_tomate_lavado.asset` (`buyPrice: 8`, `preservationState: 1`).
- Los únicos ingredientes con `buyPrice: 0` encontrados son 13 (`ing_papaya_*` intermedios, masa/churrasca/cabrito, agua hervida y experimentales/descompuesta/quemada) — no hay evidencia de un ingrediente lavado/congelado base no comprable bloqueando recetas de nivel 1-5.

**Escenario**
- Si en el futuro una receta de nivel 1-5 exige un ingrediente `buyPrice == 0` que solo se obtiene lavando/congelando/transformando fuera de `RecipeSO/CraftingRecipeSO`, `IsRecipeOrderable` lo marcaría no pedible aunque el jugador pueda producirlo en cocina. Hoy no veo un caso concreto de nivel 1-5 en los assets revisados; queda como riesgo de diseño.

### 3) [Bajo] Nulos/ciclos en EditMode: mayormente cubiertos, con un matiz de prueba

**Evidencia**
- Nulos cubiertos: `AreIngredientsObtainable` tolera `requirements` nulo/vacío y requisitos nulos (`RecipeManager.cs:332-341`); `CanObtainOrProduceIngredient` tolera ingrediente/ID nulo, `InventoryManager.Instance` nulo y `CraftingManager` nulo (`:343-375`); `HasAvailableStationFor` tolera ausencia de estaciones/appliances y usa `ProductionProfiles.CanCook` (`:411-433`); `IsRecipeOrderable` retorna temprano por receta inválida/oculta/no desbloqueada y tolera `DeliveryCounter.Instance` nulo (`:321-330`).
- Ciclos: `visitedIngredientIDs` evita recursión infinita (`Add` falla => `false`, y se elimina al salir) (`:351-403`).

**Matiz**
- No vi riesgo de excepción nula por falta de `InventoryManager` o estaciones en EditMode en estos métodos. Sí hay dependencia de estado global: `IsRecipeOrderable` consulta `CookingStation.allActiveStations` y `DeliveryCounter.Instance` (singletons estáticos). Esto no rompe por nulos, pero hace que el resultado dependa del contexto de escena/estado estático.

### 4) [Bajo] Starter pack: no se duplica por carga normal; se entrega solo cuando `starterItemsGranted` es false

**Evidencia**
- `RestaurantBootstrap.CreateDefaultDataAndObjects()` solo da pack en rama de no-dev, si hay `SaveManager.CurrentSave` y `starterItemsGranted == false`; luego lo marca `true` y guarda (`Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:1094-1116`).
- `SaveManager` carga en `Awake` (`Assets/_Projet/Scripts/Save/SaveManager.cs:205-239`), antes del `Start()` normal de `RestaurantBootstrap`.
- `starterItemsGranted` por defecto es `false` al crear save nuevo (`SaveManager.cs:1299-1308`) y la migración v2 lo fuerza a `true` para saves con progreso (`:640-664`).

**Escenario**
- Carga normal de partida existente: no duplica (flag persistido/migrado).
- Partida nueva: se entrega una vez.
- Caso borde: si `SaveManager.Instance == null` o `CurrentSave == null` en bootstrap, el pack se omite silenciosamente (no duplica, pero tampoco repara). No vi guardado diferido/reintento.

## Pruebas Editor que llaman estas APIs (impacto esperado)

**Llamadas encontradas (`Assets/_Projet/Scripts/Core/Editor`)**
- `IsRecipeOrderable`: `PrimeraSesionFixEditModeTests.cs:137,141,165`; `Protocol26Uat.cs:1782`; `RecipeBookV1EditModeTests.cs:95-109`; `StoryEpisodeServiceEditModeTests.cs:489` (solo nombre del test, no llama API); `StoryEpisodeServiceValidator.cs:145,161`.
- `GetAvailableMenuRecipes`: `RecipeBookV1EditModeTests.cs:109`; `ServicioE2EPlayModeRunner.cs:1345`.
- `ChooseOrderRecipe`: `TableOrderCohesionAndVariationEditModeTests.cs:111,133,160`.
- `GetRandomUnlockedRecipe`: `RealE2EKitchenFlowPlayModeRunner.cs:465,702`.

**Posibles fallos/afectaciones**
- `RecipeBookV1EditModeTests.IsRecipeOrderable_RejectsHiddenRecipe_EvenWhenUnlocked` (`RecipeBookV1EditModeTests.cs:95-110`): **probable no falla**. La receta es oculta y `IsRecipeOrderable` retorna `false` al inicio por `hiddenInV1` antes de estaciones/ingredientes (`RecipeManager.cs:323`).
- `TableOrderCohesionAndVariationEditModeTests` (`TableOrderCohesionAndVariationEditModeTests.cs:98-167`): **probable no falla**. Las recetas de prueba no definen `requiredIngredients` (lista vacía), están desbloqueadas y hay una `CookingStation` activa; `AreIngredientsObtainable` acepta lista vacía (`RecipeManager.cs:332-340`) y `HasAvailableStationFor` encuentra estación activa (`:411-417`).
- `PrimeraSesionFixEditModeTests` (`PrimeraSesionFixEditModeTests.cs:110-176`): **diseñada para pasar** con el nuevo contrato; valida explícitamente estación faltante/presente y cadena de papaya.
- `RealE2EKitchenFlowPlayModeRunner` (`RealE2EKitchenFlowPlayModeRunner.cs:465-472,700-726`): **alto riesgo de fallo en runtime/playmode** por cambio de comportamiento. Ahora `GetRandomUnlockedRecipe()` puede devolver `null` con más frecuencia (requiere estación activa + ingredientes obtenibles). El runner usa `recipe.requiredStation`/`recipe.recipeID` y más abajo llama `EnsureRecipeIngredients(recipe)`, `CanCook(recipe, ...)` y `RegisterDinerOrder` sin null-check cuando vino por fallback (`:465-505`); en el flujo de grupo usa `partyRecipe.requiredStation` y `partyRecipe.recipeID` sin null-check (`:702-753`). Antes el filtro era más laxo; con el filtro nuevo, cualquier setup incompleto de estación/insumos producibles puede terminar en NRE o pedido inválido.
- `ServicioE2EPlayModeRunner` (`ServicioE2EPlayModeRunner.cs:1341-1357`): **riesgo medio de cambio funcional** (no NRE inmediato en ese bloque). `GetAvailableMenuRecipes()` ahora excluye recetas no obtenibles; el runner intenta `EnsureIngredients(candidate)` después, pero la receta ya pudo quedar fuera por no tener insumos obtenibles/stock/producción detectable. Puede reducir candidatos y devolver `null` de reemplazo más a menudo.
- `Protocol26Uat.cs:1782` y `StoryEpisodeServiceValidator.cs:145-161`: **sin fallo de compilación esperado**; son filtros/diagnóstico. Pueden reportar menos recetas ordenables (cambio esperado por el nuevo filtro).

## Comprobaciones rápidas (sin Unity)

- `RecipeManager` references/signature: usos en runtime/editor encontrados solo para `IsRecipeOrderable/GetAvailableMenuRecipes/ChooseOrderRecipe/GetRandomUnlockedRecipe` (grep en `Assets/_Projet/Scripts`).
- `SaveData.starterItemsGranted` existe y está migrado para saves con progreso (`SaveManager.cs:659`).

## No verificado

- No ejecuté EditMode/PlayMode en Unity (prohibido por la tarea).
- No validé en escena real si algún `RecipeSO` nivel 1-5 depende de un ingrediente de buyPrice 0 no cubierto por producers de RecipeSO/CraftingRecipeSO (revisé IDs/precios puntuales y la lista de `buyPrice: 0`).
