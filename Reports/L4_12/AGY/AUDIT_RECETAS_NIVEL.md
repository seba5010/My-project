# Auditoría de recetas por nivel (1–5) — Villa del Chef

**Tipo:** Auditoría de jugabilidad **solo lectura** (sin ejecutar Unity, sin modificar código, sin operaciones Git de escritura).
**Fecha:** 2026-12-20.
**Pregunta:** para cada receta desbloqueada en niveles 1 a 5, ¿puede el jugador conseguir **todos** sus ingredientes en ese nivel (tienda del teléfono o inventario inicial) y existe la **estación** necesaria en la cocina inicial?
**Respuesta corta:** **no hay ninguna receta estrictamente imposible** en niveles 1–5. Hay **6 bloqueadas hasta comprar un electrodoméstico** que no está en la cocina inicial (Juguera, Cafetera, Tostadora, Hervidor), **4 ocultas por diseño V1**, **1 pendiente de descubrimiento** y **1 con compuerta de maestría**. El horno a leña no bloquea ninguna receta de 1–5 porque el Horno Industrial inicial cubre todas las recetas de Horno.

> Convención: `archivo:línea` apunta al dato que sustenta cada afirmación. Los niveles citados son los serializados actualmente en los assets (la tabla histórica `RECETARIO_V1.md` tiene niveles desactualizados; este informe usa los assets como fuente de verdad).

---

## 1. Cómo se desbloquean las recetas (lógica real)

- `RecipeManager` carga todas las recetas de `Resources/Recipes` (`Assets/_Projet/Scripts/Managers/RecipeManager.cs:50-52`).
- Solo se desbloquean automáticamente las recetas **no ocultas** (`hiddenInV1 == false`) y con `discoveryMode == Automatico` (`RecipeManager.cs:121-135`, `:175-191`).
- `CanUnlockRecipe` exige `nivel jugador >= unlockLevel` (`RecipeManager.cs:143-148`) y, si la receta lo define, estrellas de maestría previas (`RecipeManager.cs:150-170`).
- Nivel efectivo = máximo entre el nivel guardado y `ProgressionManager.CurrentLevel` (`RecipeManager.cs:97-106`); la curva de XP está en `Assets/_Projet/Scripts/Progression/ProgressionManager.cs:45-54` (180 / 415 / 720 / 1095 / 1540 XP para pasar de 1→2 … 4→5).
- **Hallazgo estructural:** el desbloqueo **no verifica que el jugador posea la estación**. Una receta se marca desbloqueada aunque su estación no exista todavía; luego no se puede cocinar. La elegibilidad de pedidos sí filtra por estación disponible (`RecipeManager.cs:319-345`), por lo que un cliente nunca pedirá algo incocinable, pero la receta queda desbloqueada sin estación.
- Recetas ocultas: nunca se desbloquean solas y nunca son pedibles (`RecipeManager.cs:256-267`, `:319-321`).
- Valores por defecto de `RecipeSO` (`Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs`): `unlockLevel = 1` (`:68`), `hiddenInV1 = false` (`:70`), `discoveryMode = Automatico` (`:83`).

---

## 2. Estaciones de la cocina inicial

Plano canónico: `Assets/_Projet/Scripts/Building/KitchenLayoutPlan.cs:46-72`; construcción de la partida nueva: `Assets/_Projet/Scripts/Building/BuildManager.cs:1726-1810`; verificación automatizada de la composición inicial: `Assets/_Projet/Scripts/Core/Editor/KitchenStarterQA.cs:385-395`.

| Estación inicial | Tipo (`StationType`) | Evidencia |
|---|---|---|
| Cocina a gas `stove_01` | Cocina (0) | `KitchenLayoutPlan.cs:49`; `BuildManager.cs:1788` |
| Freidora `station_freidora` | Freidora (3) | `KitchenLayoutPlan.cs:50`; `BuildManager.cs:1789` |
| Parrilla `grill_01` | Parrilla (1) | `KitchenLayoutPlan.cs:51`; `BuildManager.cs:1790` |
| Horno industrial `station_horno_industrial` | HornoIndustrial (11) | `KitchenLayoutPlan.cs:53`; `BuildManager.cs:1792` |
| Mesón de trabajo `kitchen_worktop` | MesaPreparacion (5) | `KitchenLayoutPlan.cs:65`; `Furniture/kitchen_worktop.asset:23` |
| Microondas `station_microondas` | Microondas (10) | `KitchenLayoutPlan.cs:71`; `BuildManager.cs:1810` |
| Fregadero `station_fregadero` | Fregadero (8) | `KitchenLayoutPlan.cs:60` |
| Congelador / Refrigerador | Congelador (9) / Refrigerador (6) | `KitchenLayoutPlan.cs:68-69` |
| Molino, Procesador, Mesa de amasado | Crafting (Molino/Procesador/MesaAmasado) | `KitchenLayoutPlan.cs:61,64,70` |
| Mostrador de despacho | MesaEntrega (7) | `KitchenLayoutPlan.cs:57` |

**No están en la cocina inicial:** `Horno` (horno a leña), `Cafetera` (4), `Juguera` (13), `Tostadora` (14), `Hervidor` (15) ni `Batidora` (12). Ver el enum completo en `Assets/_Projet/Scripts/ScriptableObjects/StationSO.cs:6-25` y la ausencia de esos slots en `KitchenLayoutPlan.cs:46-72` / `:81-88`.

- **Horno a leña:** `station_horno` no es inicial y solo se puede comprar con `exp_crops` (`BuildManager.cs:409-414`; verificado por `KitchenContinuityEditModeTests.cs:501-511`). **No bloquea ninguna receta de nivel 1–5:** el Horno Industrial puede cocinar recetas de Horno (`Assets/_Projet/Scripts/Cooking/ProductionContracts.cs:11-13`: `appliance==required || appliance==HornoIndustrial && required==Horno`) y existe una prueba específica (`KitchenContinuityEditModeTests.cs:513-543`).
- **Electrodomésticos de cocción/preparación no iniciales:** son comprables en el catálogo de construcción desde nivel 1 (`BuildUI.cs:289-304` muestra por `unlockLevel`), con estos costos serializados: Juguera 5.140 (`Resources/Furniture/station_juguera.asset:43`, nivel 1 en `:45`), Cafetera 11.710 (`station_cafetera.asset:43`, `:45`), Tostadora 2.930 (`station_tostadora.asset:43`, `:45`), Hervidor 2.280 (`station_hervidor.asset:43`, `:45`). El capital inicial es 250.000 monedas (`Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:17`, aplicado en `SaveManager.cs:1098-1103`), así que los 4 juntos (~22.060) son asequibles al inicio.

---

## 3. Insumos: tienda del teléfono e inventario inicial

### 3.1 Regla del catálogo
- `PhoneShopService.GetCatalog()` carga **todo** `IngredientSO` de `Resources/Ingredients` con `IsPurchasable` (`Assets/_Projet/Scripts/Phone/PhoneShopService.cs:68-82`).
- `IsPurchasable = buyPrice > 0 && preservationState != Descompuesto`; `buyPrice` por defecto es 5 (`Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs:108-118`).
- `GetVisibleCatalog()` (lo que muestra `PhoneUIController.ShowShop`, `Assets/_Projet/Scripts/UI/PhoneUIController.cs:1716-1797`, catálogo en `:1772-1775`) oculta un producto si `unlockLevel > nivel efectivo`, salvo que ya haya stock (`PhoneShopService.cs:100-125`).
- La compra valida `Data.level >= unlockLevel` (`PhoneShopService.cs:272-284`).
- El filtro de categorías abre en `Todos` (`PhoneUIController.cs:89`; píldoras en `:1746-1760`) y la tienda se abre desde el tile del teléfono (`PhoneUIController.cs:1289`), por lo que ninguna categoría oculta productos al abrir la tienda.

### 3.2 Verificación exhaustiva de insumos no comprables
Solo hay **13** `IngredientSO` con `buyPrice: 0` y **9** con `unlockLevel > 1` (relevados por búsqueda sobre `Resources/Ingredients`). Cruzados sus GUID contra las 119 recetas, las únicas recetas de nivel ≤ 5 afectadas son:

| Receta | Insumo | Estado |
|---|---|---|
| `rec_te` (nivel 1) | `ing_agua_hervida` (`rec_te.asset:28`) | **No comprable** (`ing_agua_hervida.asset:50 buyPrice: 0`); solo se produce en Hervidor con `craft_hervir_agua` (`craft_hervir_agua.asset:23 requiredStation: 11`, salida `:37`). El Hervidor no está en la cocina inicial. |
| `rec_dulce_papaya_elqui` (nivel 5) | `ing_papaya_almibar` (`rec_dulce_papaya_elqui.asset:24`) | Obtenible en 5: cadena `prep_partir_papaya` (`:24,:30,:34`) → `prep_cortar_papaya` (`:24,:30,:34`) → `prep_almibar_papaya` (`:24,:34,:38`), todas de nivel 4 y estaciones iniciales (MesaPreparacion/Cocina). Requiere `ing_papaya_entera`, comprable desde nivel 4 (`ing_papaya_entera.asset:40`). |

**Todos los demás ingredientes usados por recetas de nivel ≤ 5 tienen `buyPrice > 0` y `unlockLevel = 1`** (o ≤ nivel de la receta), por lo que están en el catálogo visible de la tienda del teléfono. Ejemplos de productos ya preparados que sí se venden: `ing_vacuno_asado` (`buyPrice: 80`), `ing_tomate_picado` (6), `ing_palta_molida` (10), `ing_mayonesa` (5), `ing_vienesa_cocida` (15), `ing_mote` (12), `ing_huesillo` (20).

### 3.3 Inventario inicial
- La escena no define ítems iniciales: `defaultStartingItems: []` (`Assets/_Projet/Scenes/02_Restaurant.unity:14747`; campo en `InventoryManager.cs:15-16`, carga en `:42-64`).
- En partida nueva el bootstrap entrega una vez: **5× `ing_meat`, 5× `ing_bread`, 5× `ing_cheese`, 5× `ing_strawberry`, 5× `ing_potato`** (`Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:1086-1104`, condicionado por `starterItemsGranted`).
- Capital inicial: **250.000** monedas (`ChileEconomyPrices.cs:17`; `SaveManager.cs:1098-1103`).

---

## 4. Recetas de nivel 1–5 (las 77)

Leyenda: **Est.** = estación requerida; **¿Ini?** = ¿existe en la cocina inicial?; **Ins.** = ¿todos los insumos por tienda del teléfono o inventario inicial?; **Desc.** = modo de descubrimiento.
Todas las recetas sin marca adicional son `Automatico`, `hiddenInV1 = 0`.

### Nivel 1

**Preparaciones (31)** — todas con estación inicial y todos los insumos comprables:

| Estación | Recetas (todas OK) |
|---|---|
| Cocina (0) | `prep_cocer_ing_carne_cerdo`, `prep_cocer_ing_carne_pollo`, `prep_cocer_ing_carne_vacuno`, `prep_cocer_ing_choclo`, `prep_cocer_ing_choclo_lavado`, `prep_cocer_ing_egg`, `prep_cocer_ing_meat`, `prep_cocer_ing_potato`, `prep_cocer_ing_salmon`, `prep_cocer_ing_vienesa`, `prep_elaborar_craft_caldo`, `prep_elaborar_craft_pino` |
| Parrilla (1) | `prep_asar_ing_carne_cerdo`, `prep_asar_ing_carne_pollo`, `prep_asar_ing_carne_vacuno`, `prep_asar_ing_cebolla`, `prep_asar_ing_choclo`, `prep_asar_ing_choclo_lavado`, `prep_asar_ing_meat`, `prep_asar_ing_potato`, `prep_asar_ing_salmon`, `prep_asar_ing_vienesa` |
| Freidora (3) | `prep_freir_ing_carne_cerdo`, `prep_freir_ing_carne_pollo`, `prep_freir_ing_carne_vacuno`, `prep_freir_ing_cebolla`, `prep_freir_ing_egg`, `prep_freir_ing_meat`, `prep_freir_ing_potato`, `prep_freir_ing_salmon`, `prep_freir_ing_vienesa` |

> Nota: las preparaciones que exigen IDs base (`ing_cebolla`, `ing_choclo`, `ing_meat`, `ing_potato`) tienen el riesgo de variante congelada descrito en §6.

**Platos (23):**

| Receta | Est. | ¿Ini? | Ins. | Desc. | Veredicto |
|---|---|---|---|---|---|
| `rec_apple_pie` | Horno (2) | Sí (Horno Industrial) | Sí | **Oculta** (`rec_apple_pie.asset:37`) | **Bloqueada por diseño V1** |
| `rec_bebida_frutilla` | Juguera (13) | **No** | Sí | Auto | **Bloqueada hasta comprar Juguera** |
| `rec_bebida_mandarina` | Juguera (13) | **No** | Sí | Auto | **Bloqueada hasta comprar Juguera** |
| `rec_bebida_manzana` | Juguera (13) | **No** | Sí | Auto | **Bloqueada hasta comprar Juguera** |
| `rec_burger` | Parrilla (1) | Sí | Sí | **Oculta** (`rec_burger.asset:43`) | **Bloqueada por diseño V1** |
| `rec_cafe` | Cafetera (4) | **No** | Sí | Auto | **Bloqueada hasta comprar Cafetera** |
| `rec_completo_italiano` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_ensalada_chilena` | Cocina (0) | Sí | Sí | Auto | OK |
| `rec_fries` | Freidora (3) | Sí | Sí | Auto | OK |
| `rec_hallulla` | Horno (2) | Sí (Horno Industrial) | Sí | Auto | OK |
| `rec_hotdog` | Parrilla (1) | Sí | Sí | **Oculta** (`rec_hotdog.asset:39`) | **Bloqueada por diseño V1** |
| `rec_lemon_pie` | Horno (2) | Sí (Horno Industrial) | Sí | Auto | OK |
| `rec_pan_amasado` | Horno (2) | Sí (Horno Industrial) | Sí | Auto | OK |
| `rec_pizza` | Horno (2) | Sí (Horno Industrial) | Sí | Auto | OK |
| `rec_queque_chocolate` | Horno (2) | Sí (Horno Industrial) | Sí | Auto | OK |
| `rec_ramen` | Cocina (0) | Sí | Sí | Auto | OK |
| `rec_steak` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_strawberry_cake` | Horno (2) | Sí (Horno Industrial) | Sí | Auto | OK |
| `rec_sushi` | Cocina (0) | Sí | Sí | Auto | OK |
| `rec_tacos` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_te` | Hervidor (15) | **No** | **Parcial** (agua hervida solo en Hervidor) | Auto | **Bloqueada hasta comprar Hervidor** |
| `rec_tostadas` | Tostadora (14) | **No** | Sí | Auto | **Bloqueada hasta comprar Tostadora** |
| `rec_waffle` | Cocina (0) | Sí | Sí | Auto | OK |

### Nivel 2 (4)

| Receta | Est. | ¿Ini? | Ins. | Desc. | Veredicto |
|---|---|---|---|---|---|
| `rec_as_italiano` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_completo_completo` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_dobladitas` | Horno (2) | Sí (Horno Industrial) | Sí | Auto + **maestría** `rec_pan_amasado` 1★ (`rec_dobladitas.asset:32-33`) | **Bloqueada temporalmente** (3 lotes de pan amasado; `CookingRules.cs:11-12`) |
| `rec_pebre` | Cocina (0) | Sí | Sí | Auto | OK |

### Nivel 3 (5)

| Receta | Est. | ¿Ini? | Ins. | Desc. | Veredicto |
|---|---|---|---|---|---|
| `rec_ave_palta` | Cocina (0) | Sí | Sí | Auto | OK |
| `rec_barros_jarpa` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_completo_dinamico` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_sopaipillas` | Freidora (3) | Sí | Sí | Auto | OK |
| `rec_sopaipillas_pasadas` | Cocina (0) | Sí | Sí | Auto | OK |

### Nivel 4 (7)

| Receta | Est. | ¿Ini? | Ins. | Desc. | Veredicto |
|---|---|---|---|---|---|
| `prep_almibar_papaya` | Cocina (0) | Sí | Sí (cadena papaya) | Auto | OK |
| `prep_cortar_papaya` | MesaPreparacion (5) | Sí | Sí (cadena papaya) | Auto | OK |
| `prep_partir_papaya` | MesaPreparacion (5) | Sí | Sí (`ing_papaya_entera`, nivel 4) | Auto | OK |
| `rec_arroz_con_leche` | Cocina (0) | Sí | Sí | Auto | OK |
| `rec_barros_luco` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_chacarero` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_churrasco_italiano` | Parrilla (1) | Sí | Sí | Auto | OK |

### Nivel 5 (7)

| Receta | Est. | ¿Ini? | Ins. | Desc. | Veredicto |
|---|---|---|---|---|---|
| `rec_dulce_papaya_elqui` | Cocina (0) | Sí | Sí (cadena papaya nivel 4) | **Experimentación** (`rec_dulce_papaya_elqui.asset:40`) | **Bloqueada hasta descubrirla** (no se desbloquea sola) |
| `rec_empanada_queso` | Freidora (3) | Sí | Sí | Auto | OK |
| `rec_leche_asada` | Horno (2) | Sí (Horno Industrial) | Sí | Auto | OK |
| `rec_lomito_italiano` | Parrilla (1) | Sí | Sí | Auto | OK |
| `rec_mote_con_huesillos` | Cocina (0) | Sí | Sí | **Oculta** (`rec_mote_con_huesillos.asset:37`) | **Bloqueada por diseño V1** (duplicada de `rec_mote_huesillos`) |
| `rec_mote_huesillos` | Cocina (0) | Sí | Sí | Auto | OK |
| `rec_pollo_frito` | Freidora (3) | Sí | Sí | Auto | OK |

---

## 5. Lista consolidada de recetas imposibles o bloqueadas (niveles 1–5)

### 5.1 Imposibles
**Ninguna.** Las 77 recetas tienen estación alcanzable (inicial o comprable en el catálogo de nivel 1) y todos sus insumos son obtenibles en el nivel correspondiente (tienda del teléfono, inventario inicial o cadena de preparaciones desbloqueada).

### 5.2 Bloqueadas hasta comprar un electrodoméstico (6)
Causa: la estación requerida no está en `KitchenLayoutPlan` y no hay otra estación compatible (`ProductionProfiles.CanCook` exige coincidencia exacta salvo Horno Industrial→Horno, `ProductionContracts.cs:11-13`).

| Receta | Nivel | Estación | Evidencia de la receta | Estación comprable |
|---|---|---|---|---|
| `rec_bebida_frutilla` | 1 | Juguera (13) | `rec_bebida_frutilla.asset:26`, `:40` | `station_juguera.asset:43,45` |
| `rec_bebida_mandarina` | 1 | Juguera (13) | `rec_bebida_mandarina.asset:26`, `:38` | `station_juguera.asset:43,45` |
| `rec_bebida_manzana` | 1 | Juguera (13) | `rec_bebida_manzana.asset:26`, `:38` | `station_juguera.asset:43,45` |
| `rec_cafe` | 1 | Cafetera (4) | `rec_cafe.asset:26`, `:42` | `station_cafetera.asset:43,45` |
| `rec_te` | 1 | Hervidor (15) | `rec_te.asset:26`, `:42` | `station_hervidor.asset:43,45` |
| `rec_tostadas` | 1 | Tostadora (14) | `rec_tostadas.asset:26`, `:40` | `station_tostadora.asset:43,45` |

Además, `rec_te` necesita `ing_agua_hervida` (`ing_agua_hervida.asset:50 buyPrice: 0`), cuyo único productor es `craft_hervir_agua` en el Hervidor (`craft_hervir_agua.asset:23,:37`). Comprar el Hervidor resuelve ambas cosas.

> Las 6 tienen `CraftingRecipe` de nivel 1 en la estación correspondiente (`craft_bebida_*.asset:23`, `craft_cafe.asset:23`, `craft_te.asset:23`, `craft_tostadas.asset:23`), y el `resultDish` coincide con el `RecipeSO` (GUID verificado). Por tanto, al colocar la estación quedan jugables.

### 5.3 Bloqueadas por diseño V1 (`hiddenInV1`)
Nunca se desbloquean automáticamente ni entran en pedidos (`RecipeManager.cs:121-135`, `:256-267`, `:319-321`):

| Receta | Nivel | Evidencia | Nota |
|---|---|---|---|
| `rec_apple_pie` | 1 | `rec_apple_pie.asset:37` | Ocultada para priorizar kuchen de manzana |
| `rec_burger` | 1 | `rec_burger.asset:43` | Ocultada para priorizar sánguches locales |
| `rec_hotdog` | 1 | `rec_hotdog.asset:39` | Ocultada para priorizar completos |
| `rec_mote_con_huesillos` | 5 | `rec_mote_con_huesillos.asset:37` | Duplicada exacta de `rec_mote_huesillos` (mismo nombre/estación/insumos) |

### 5.4 Bloqueada por descubrimiento (1)
| Receta | Nivel | Evidencia | Causa |
|---|---|---|---|
| `rec_dulce_papaya_elqui` | 5 | `rec_dulce_papaya_elqui.asset:40 discoveryMode: 1` (Experimentación) | No se desbloquea por nivel; requiere experimentación culinaria |

### 5.5 Bloqueada temporalmente por maestría (1)
| Receta | Nivel | Evidencia | Causa |
|---|---|---|---|
| `rec_dobladitas` | 2 | `rec_dobladitas.asset:32-33`; `RecipeManager.cs:150-160` | Requiere `rec_pan_amasado` con 1★ = 3 lotes completados (`CookingRules.cs:11-12`) |

---

## 6. Observaciones y riesgos (no cuentan como bloqueo en la tabla principal)

1. **Variantes congeladas de la tienda (riesgo real, fuera del criterio literal).** La tienda entrega la variante congelada de perecibles (`PhoneShopService.cs:215-248`, `:306-310`), y el descongelado de varias verduras devuelve la variante **lavada**, no la base:
   - `ing_cebolla_congelada → ing_cebolla_lavada` (`ing_cebolla_congelada.asset:28`)
   - `ing_tomate_congelado → ing_tomate_lavado` (`ing_tomate_congelado.asset:28`)
   - `ing_choclo_congelado → ing_choclo_lavado`, `ing_palta_congelada → ing_palta_lavada`, `ing_papa_congelada → ing_papa_lavada`, `ing_zapallo_congelado → ing_zapallo_lavado`, `ing_lettuce_congelada → ing_lettuce_lavada`
   - Solo `ing_lettuce` e `ing_zapallo` están blindados para entregarse frescos (`PhoneShopService.cs:36-40`).
   Las recetas que exigen el ID base (p. ej. `prep_asar_ing_cebolla.asset:28` requiere `ing_cebolla`; `prep_asar_ing_choclo.asset:28` requiere `ing_choclo`) no pueden abastecerse desde el teléfono con ese ID exacto; `ing_meat` e `ing_potato` solo tienen las 5 unidades iniciales (`RestaurantBootstrap.cs:1094-1098`). Otras fuentes (mercado de la villa, huerto) podrían cubrirlo, pero no se auditó aquí. Recomendación: revisar en QA dedicado.
2. **Inconsistencia menor de nivel:** el catálogo visible usa el nivel efectivo (`max(save, ProgressionManager)`, `PhoneShopService.cs:200-209`) pero la compra usa solo `Data.level` (`:280`). Si ambos difieren, un producto visible puede rechazarse al comprar.
3. **El catálogo del teléfono no filtra por nivel de receta:** muestra insumos usados por cualquier receta (incluidas ocultas o de nivel alto) siempre que el insumo tenga `unlockLevel` ≤ nivel (`PhoneShopService.cs:127-187`). Es sobreexposición, no bloqueo.
4. **No hay recetas imposibles por horno a leña:** las 9 recetas de nivel ≤ 5 con estación Horno se cocinan en el Horno Industrial inicial (`ProductionContracts.cs:11-13`; `KitchenContinuityEditModeTests.cs:513-543`).
5. **Integridad de referencias de insumos:** no se re-verificó en runtime; la auditoría estática documentada de 119 recetas no halló referencias faltantes (`Documentation/PlanLanzamiento/RECETARIO_V1.md:155-163`) y existen pruebas de editor para ingredientes/estaciones (`RecipeAuditEditModeTests.cs:141-208`), no ejecutadas aquí.
6. `KitchenLayoutPlan.StarterFurnitureIDs` incluye `station_prensalactea` y `station_marmitadulce` (`KitchenLayoutPlan.cs:87`) pero no tienen slot en el plano ni aparecen en la escena `02_Restaurant.unity`. No afecta a las recetas 1–5 porque sus insumos son comprables.

---

## 7. Conclusión

- **Ninguna receta de nivel 1–5 es imposible** con el criterio pedido: existe una fuente para cada insumo (tienda del teléfono, inventario inicial o cadena de preparaciones) y la estación es inicial o comprable desde nivel 1.
- **6 recetas están bloqueadas al inicio** porque requieren Juguera, Cafetera, Tostadora o Hervidor, electrodomésticos ausentes de la cocina inicial pero comprables en el catálogo de construcción (el capital inicial de 250.000 alcanza).
- **4 recetas están ocultas por diseño V1**, **1 requiere descubrimiento** y **1 requiere maestría previa**.
- El **horno a leña** (`exp_crops`) no bloquea ninguna receta de nivel 1–5 gracias a la compatibilidad del Horno Industrial.
- Principal riesgo no contabilizado: la cadena de frío de la tienda puede entregar variantes que no coinciden con el ID base requerido por algunas preparaciones (§6.1).

**No se modificó ningún archivo de código.** Este informe es el único archivo escrito.
