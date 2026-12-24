# QA_CADENA_FRIO — Auditoría de Cadena de Frío, Descongelado y Procesado

- **Fecha**: 2026-12-24
- **Alcance**: Auditoría de código y datos (`IngredientSO`, `CraftingRecipeSO`, `RecipeSO`) sobre `PhoneShopService.cs`, `PreservationManager.cs`, estaciones de congelar/descongelar (`ApplianceWorkstation.cs`, `PreservationUI.cs`, `MicrowaveUI.cs`) y pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/CadenaFrioEditModeTests.cs`.
- **Restricciones respetadas**: Sin ejecutar Unity, sin `git commit/push/reset/checkout/clean/stash/add`, sin modificar precios, tiempos, fórmulas, `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte ni escenas, y sin editar ScriptableObjects (solo reportados).

---

## 1. Resumen Ejecutivo

- **Total de `IngredientSO` en `Assets/_Projet/Resources/Ingredients`**: 144.
- **Total de ingredientes comprables (`IsPurchasable == true`: `buyPrice > 0 && preservationState != Descompuesto`)**: **131**.
- **Compra en teléfono (`PhoneShopService.GetFrozenDeliveryVariant`) + descongelación**: **0 mutaciones de ID** en los 131 ingredientes comprables tras la ampliación de `FreshDeliveryIngredientIDs` en `PhoneShopService.cs`.
  - 10 ingredientes viajan congelados desde la tienda y descongelan 1:1 a su ID exacto (`ing_carne_cerdo`, `ing_carne_pollo`, `ing_carne_vacuno`, `ing_cebolla_lavada`, `ing_choclo_lavado`, `ing_lettuce_lavada`, `ing_palta_lavada`, `ing_potato`, `ing_tomate_lavado`, `ing_zapallo_lavado`).
  - Los 9 ingredientes que mutarían de ID al descongelar (`ing_cebolla`, `ing_choclo`, `ing_lettuce`, `ing_lettuce_cosechada`, `ing_meat`, `ing_palta`, `ing_papa_lavada`, `ing_tomate`, `ing_zapallo`) se entregan frescos (`FreshDeliveryIngredientIDs`).
- **Pérdida de cantidad**: **Ninguna** en los ciclos de compra, congelación (`FreezeIngredient`, `StoreInColdStorage`, `ApplianceWorkstation.Freeze`), almacenamiento en frío (`RetrieveFromColdStorage`, `RetrieveColdItemForProduction`) ni descongelación (`ThawIngredient`, `QuickDefrostInMicrowave`, `ApplianceWorkstation.Defrost`); todas las operaciones conservan relación **1:1**. Las variaciones de cantidad observadas en procesado pertenecen únicamente a `CraftingRecipeSO` (diseño de recetas de crafteo, p. ej. `2 -> 1` o `1 -> 2`).
- **Mutación de ID en ciclo congelar -> descongelar dentro de la cocina (datos SO, solo reportado sin tocar)**: **8 ingredientes comprables** tienen `frozenVariant` apuntando a un `*_congelado`/`*_congelada` cuyo `thawedVariant` devuelve a un ID distinto (principalmente su versión `_lavada`, `ing_carne_vacuno` o `ing_potato`).

---

## 2. Qué se corrigió en código (archivo y método) y cobertura de pruebas

### 2.1 `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`
- **`FreshDeliveryIngredientIDs`** (campo estático de lista blanca): Se agregaron `"ing_lettuce_cosechada"`, `"ing_meat"`, `"ing_palta"`, `"ing_papa_lavada"` e `"ing_tomate"` junto a los ya presentes `"ing_cebolla"`, `"ing_choclo"`, `"ing_lettuce"` e `"ing_zapallo"`, evitando que `GetFrozenDeliveryVariant` los convierta a una variante congelada cuyo `thawedVariant` muta el `ingredientID` original.
- **`GetEffectivePlayerLevel()` / `ExecuteOrder()` / `ExecuteCheckoutCart()`**: Uso unificado de `GetEffectivePlayerLevel()` y `SaveManager.Instance?.RequestSaveSoon(...)` tras compra directa o de carrito.

### 2.2 `Assets/_Projet/Scripts/Managers/PreservationManager.cs`
- **`Update()`**: Guardia `Time.timeScale <= 0f` para no avanzar descomposición en pausa.
- **`LoadColdStorageFromSaveData()`**: Normalización de `itemID` vía `InventoryManager.NormalizeItemID(...)` y fusión segura de entradas duplicadas (evitando overflow con suma en `long` y conservando el mayor `freshnessTimerSeconds`).
- **`ApplyOfflineSpoilage()` y `TickAmbientSpoilage()`**: Guardia `if (!enableSpoilage) return;` y `if (deltaSeconds <= 0f || InventoryManager.Instance == null) return;`, más tope `maxSpoilOffline - spoiledCount` para no exceder el máximo de unidades caducadas offline.
- **`StoreInColdStorage()`, `RetrieveFromColdStorage()`, `RetrieveColdItemForProduction()`, `IsPerishableStillTracked()`**: Normalización de `itemID` con `InventoryManager.NormalizeItemID(...)` para mantener consistencia entre inventario ambiental y almacenamiento en frío sin pérdida de cantidad ni contadores huérfanos.

### 2.3 Estaciones de congelar y descongelar verificadas (sin cambios adicionales requeridos en esta auditoría)
- **`ApplianceWorkstation.cs`**:
  - `Operations()` (líneas 113–114): genera operaciones `Defrost` (`ing.thawedVariant ?? ing.previousStage`, 1:1) y `Freeze` (`ing.frozenVariant`, 1:1), además de `StoreIngredient` / `RetrieveIngredient` en `ColdStorage`.
  - `Commit()` y `CollectIngredient()`: consumen e insertan la cantidad exacta (`1` por lote de conversión, con rollback si `AddItem` falla).
- **`PreservationUI.cs`** (`PopulatePreservationTab`) y **`MicrowaveUI.cs`** (`PopulateDefrostTab`): delegan en `PreservationManager.FreezeIngredient`, `PreservationManager.ThawIngredient` y `PreservationManager.QuickDefrostInMicrowave`, todos 1:1 en cantidad.

### 2.4 Pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/CadenaFrioEditModeTests.cs`
- `AllPurchasableIngredients_PhoneDeliveryAndThaw_PreservesOriginalIngredientID`: valida los 131 ingredientes comprables (`IsPurchasable`) respecto a `GetFrozenDeliveryVariant` + `thawedVariant`/`previousStage`.
- `FreshDeliveryIngredients_ReturnExactBaseID`: verifica los 9 IDs de entrega fresca.
- `PreservationManager_FreezeAndThawRoundTrip_PreservesIDAndQuantity`: valida ida y vuelta 1:1 (`FreezeIngredient` -> `ThawIngredient` y `QuickDefrostInMicrowave`) para las 10 variantes con ciclo simétrico.
- `PreservationManager_ColdStorage_StoreAndRetrieve_PreservesExactIDAndQuantity`: valida `StoreInColdStorage` / `RetrieveFromColdStorage` 1:1.
- `PreservationManager_WashIngredient_PreservesQuantityAndProducesWashedVariant`: valida lavado 1:1.
- `PreservationManager_FrozenIngredient_DoesNotSpoilDuringTick`: valida deterioro `0` en congelados.
- `AllVendorInventoryItems_ExistInIngredientsCatalog`: valida que todos los ítems de inventario en `Resources/Vendors` existan en `Resources/Ingredients`.

---

## 3. Problemas de datos de ScriptableObjects y referencias (SOLO REPORTADOS, SIN TOCAR)

### 3.1 Ciclos `Freeze -> Thaw` que cambian el `ingredientID` por asimetría en `IngredientSO`
Al congelar directamente en cocina (`PreservationManager.FreezeIngredient` o `ApplianceWorkstation` `Freeze`) y luego descongelar (`ThawIngredient` / `QuickDefrostInMicrowave` / `ApplianceWorkstation` `Defrost`), estos **8 ingredientes comprables** cambian de ID:

| Ingrediente inicial | `frozenVariant` (SO) | `thawedVariant` del congelado (SO) | Efecto al completar ciclo |
| :--- | :--- | :--- | :--- |
| `ing_cebolla` | `ing_cebolla_congelada` | `ing_cebolla_lavada` | Cambia `ing_cebolla` -> `ing_cebolla_lavada` (3 recetas piden `ing_cebolla`; 0 piden `ing_cebolla_lavada`, aunque existe `craft_preparar_ing_cebolla_lavada`). |
| `ing_choclo` | `ing_choclo_congelado` | `ing_choclo_lavado` | Cambia `ing_choclo` -> `ing_choclo_lavado`. |
| `ing_lettuce_cosechada` | `ing_lettuce_congelada` | `ing_lettuce_lavada` | Cambia `ing_lettuce_cosechada` -> `ing_lettuce_lavada`. |
| `ing_meat` | `ing_vacuno_congelado` | `ing_carne_vacuno` | Cambia `ing_meat` -> `ing_carne_vacuno` (5 recetas y `craft_caldo`/`craft_pino` piden `ing_meat`). |
| `ing_palta` | `ing_palta_congelada` | `ing_palta_lavada` | Cambia `ing_palta` -> `ing_palta_lavada`. |
| `ing_papa_lavada` | `ing_papa_congelada` | `ing_potato` | Cambia `ing_papa_lavada` -> `ing_potato`. |
| `ing_tomate` | `ing_tomate_congelado` | `ing_tomate_lavado` | Cambia `ing_tomate` -> `ing_tomate_lavado`. |
| `ing_zapallo` | `ing_zapallo_congelado` | `ing_zapallo_lavado` | Cambia `ing_zapallo` -> `ing_zapallo_lavado` (9 recetas piden `ing_zapallo`, solo 2 piden `ing_zapallo_lavado`). |

### 3.2 Observaciones menores en datos / listas UI (solo reportadas)
1. **ID inexistente en lista UI (`PreservationUI.cs:255`)**: `freezeCandidates` incluye `"ing_papa"`, pero en `Resources/Ingredients` existen `ing_potato` e `ing_papa_lavada` (no existe `ing_papa.asset`).
2. **Ítems congelados comprables directamente**: Los 10 `*_congelado`/`*_congelada` tienen `buyPrice > 0` (`IsPurchasable == true`). Si se compran directamente por ID congelado, al descongelarse entregan su `thawedVariant` esperado (`ing_carne_*`, `*_lavado`/`*_lavada` o `ing_potato`).

---

## 4. Auditoría completa por ingrediente comprable (131 ítems)

> Leyenda:
> - **Compra (Teléfono)**: ID entregado por `PhoneShopService.GetFrozenDeliveryVariant`.
> - **Congelado**: `frozenVariant` del `IngredientSO`, o `ColdStorage` si se almacena en frío sin cambiar de ID.
> - **Descongelado**: `thawedVariant`/`previousStage` del ítem congelado, o `ColdStorage(1:1)` al retirar del almacenamiento en frío.
> - **Procesado**: `washedVariant`, `nextStage` y `CraftingRecipeSO` donde participa como entrada.

| ID Comprable | Compra (Teléfono) | Congelado | Descongelado | Procesado | Estado ciclo / Observación |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `ing_agua_potable` | `ing_agua_potable` | `ColdStorage` | `ColdStorage(1:1)` | craft_cafe(in:1->out:dishx1,book=1); craft_hervir_agua(in:1->out:ing_agua_hervidax1,book=1) | OK (1:1) |
| `ing_aji_chileno` | `ing_aji_chileno` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_aji_color` | `ing_aji_color` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_albahaca` | `ing_albahaca` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_apple` | `ing_apple` | `ColdStorage` | `ColdStorage(1:1)` | craft_apple_jam(in:2->out:ing_jamx1); craft_bebida_manzana(in:2->out:dishx1) | OK (1:1) |
| `ing_arroz` | `ing_arroz` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_azucar` | `ing_azucar` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_bacon` | `ing_bacon` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_banana` | `ing_banana` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_blueberry` | `ing_blueberry` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_bread` | `ing_bread` | `ColdStorage` | `ColdStorage(1:1)` | craft_tostadas(in:1->out:dishx1,book=1) | OK (1:1) |
| `ing_cabrito_crudo` | `ing_cabrito_crudo` | `ColdStorage` | `ColdStorage(1:1)` | next->ing_cabrito_guisado | OK (1:1) |
| `ing_cafe_molido` | `ing_cafe_molido` | `ColdStorage` | `ColdStorage(1:1)` | craft_cafe(in:1->out:dishx1,book=1) | OK (1:1) |
| `ing_caldo` | `ing_caldo` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_camaron` | `ing_camaron` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_carne_cerdo` | `ing_cerdo_congelado` | `ing_cerdo_congelado` | `ing_carne_cerdo` | next->ing_cerdo_trozado; craft_congelar_cerdo(1->1); craft_preparar_ing_carne_cerdo(1->ing_cerdo_trozadox1) | OK (1:1) |
| `ing_carne_pollo` | `ing_pollo_congelado` | `ing_pollo_congelado` | `ing_carne_pollo` | next->ing_pollo_desmenuzado; craft_congelar_pollo(1->1); craft_preparar_ing_carne_pollo(1->ing_pollo_desmenuzadox1) | OK (1:1) |
| `ing_carne_vacuno` | `ing_vacuno_congelado` | `ing_vacuno_congelado` | `ing_carne_vacuno` | next->ing_vacuno_picado; craft_congelar_vacuno(1->1); craft_preparar_ing_carne_vacuno(1->ing_vacuno_picadox1) | OK (1:1) |
| `ing_cebolla` | `ing_cebolla` | `ing_cebolla_congelada` | `ing_cebolla_lavada` | lavado->ing_cebolla_lavada; craft_caldo(1->x2); craft_cebolla_picada(1->1); craft_lavar_cebolla(1->1) | CONGELAR MUTA SO: ing_cebolla->ing_cebolla_congelada->ing_cebolla_lavada |
| `ing_cebolla_asada` | `ing_cebolla_asada` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_cebolla_congelada` | `ing_cebolla_congelada` | `ColdStorage` | `ing_cebolla_lavada` | — | OK (1:1) |
| `ing_cebolla_frita` | `ing_cebolla_frita` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_cebolla_lavada` | `ing_cebolla_congelada` | `ing_cebolla_congelada` | `ing_cebolla_lavada` | next->ing_cebolla_picada; craft_preparar_ing_cebolla_lavada(1->ing_cebolla_picadax1) | OK (1:1) |
| `ing_cebolla_picada` | `ing_cebolla_picada` | `ColdStorage` | `ColdStorage(1:1)` | craft_chimichurri(1->x2); craft_pebre(1->x2); craft_pino(1->x2); craft_salsa_tartara(1->x2) | OK (1:1) |
| `ing_cerdo_asado` | `ing_cerdo_asado` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_cerdo_cocido` | `ing_cerdo_cocido` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_cerdo_congelado` | `ing_cerdo_congelado` | `ColdStorage` | `ing_carne_cerdo` | — | OK (1:1) |
| `ing_cerdo_frito` | `ing_cerdo_frito` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_cerdo_trozado` | `ing_cerdo_trozado` | `ColdStorage` | `ColdStorage(1:1)` | next->ing_cerdo_asado | OK (1:1) |
| `ing_chancaca` | `ing_chancaca` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_cheese` | `ing_cheese` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_cherry` | `ing_cherry` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_chimichurri` | `ing_chimichurri` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_choclo` | `ing_choclo` | `ing_choclo_congelado` | `ing_choclo_lavado` | lavado->ing_choclo_lavado; next->ing_choclo_pastelera; craft_choclo_pastelera(2->x2); craft_lavar_choclo(1->1) | CONGELAR MUTA SO: ing_choclo->ing_choclo_congelado->ing_choclo_lavado |
| `ing_choclo_asado` | `ing_choclo_asado` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_choclo_cocido` | `ing_choclo_cocido` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_choclo_congelado` | `ing_choclo_congelado` | `ColdStorage` | `ing_choclo_lavado` | — | OK (1:1) |
| `ing_choclo_lavado` | `ing_choclo_congelado` | `ing_choclo_congelado` | `ing_choclo_lavado` | next->ing_choclo_pastelera; craft_preparar_ing_choclo_lavado(2->ing_choclo_pastelerax2) | OK (1:1) |
| `ing_choclo_pastelera` | `ing_choclo_pastelera` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_chocolate` | `ing_chocolate` | `ColdStorage` | `ColdStorage(1:1)` | craft_mezcla_chocolate(1->ing_mezcla_chocolatex1) | OK (1:1) |
| `ing_chucrut` | `ing_chucrut` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_comino_molido` | `ing_comino_molido` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_congrio` | `ing_congrio` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_dough` | `ing_dough` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_egg` | `ing_egg` | `ColdStorage` | `ColdStorage(1:1)` | craft_dough(1->x2); craft_fideos(1->x2); craft_masa(1->x2); craft_mayonesa(1->x2); craft_mezcla_reposteria(1->1); craft_tortillas(1->x2) | OK (1:1) |
| `ing_fertilizante_organico` | `ing_fertilizante_organico` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_fideos_ramen` | `ing_fideos_ramen` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_flour` | `ing_flour` | `ColdStorage` | `ColdStorage(1:1)` | craft_dough(1->x2); craft_fideos(1->x2); craft_flour_con_polvo(1->x2); craft_masa(1->x2); craft_mezcla_reposteria(1->1); craft_mostaza(1->x2); craft_tortillas(1->x2) | OK (1:1) |
| `ing_flour_con_polvo` | `ing_flour_con_polvo` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_huesillo` | `ing_huesillo` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_huevo_cocido` | `ing_huevo_cocido` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_huevo_frito` | `ing_huevo_frito` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_jaiba` | `ing_jaiba` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_jam` | `ing_jam` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_ketchup` | `ing_ketchup` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_leche` | `ing_leche` | `ColdStorage` | `ColdStorage(1:1)` | craft_bebida_frutilla(1->dishx1); craft_mezcla_reposteria(1->1); craft_prensar_queso(2->ing_cheesex1) | OK (1:1) |
| `ing_lemon` | `ing_lemon` | `ColdStorage` | `ColdStorage(1:1)` | craft_aji_chileno(1->x2); craft_chimichurri(1->x2); craft_ketchup(1->x2); craft_mayonesa(1->x2); craft_mostaza(1->x2); craft_pebre(1->x2); craft_salsa_tartara(1->x2) | OK (1:1) |
| `ing_lentejas` | `ing_lentejas` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_lettuce` | `ing_lettuce` | `ColdStorage` | `ColdStorage(1:1)` | craft_lavar_lettuce(1->ing_lettuce_lavadax1) | OK (1:1) |
| `ing_lettuce_congelada` | `ing_lettuce_congelada` | `ColdStorage` | `ing_lettuce_lavada` | — | OK (1:1) |
| `ing_lettuce_cosechada` | `ing_lettuce_cosechada` | `ing_lettuce_congelada` | `ing_lettuce_lavada` | lavado->ing_lettuce_lavada | CONGELAR MUTA SO: ing_lettuce_cosechada->ing_lettuce_congelada->ing_lettuce_lavada |
| `ing_lettuce_lavada` | `ing_lettuce_congelada` | `ing_lettuce_congelada` | `ing_lettuce_lavada` | — | OK (1:1) |
| `ing_levadura` | `ing_levadura` | `ColdStorage` | `ColdStorage(1:1)` | craft_dough(1->x2) | OK (1:1) |
| `ing_longaniza` | `ing_longaniza` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_machas` | `ing_machas` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_mariscos` | `ing_mariscos` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_masa_amasada` | `ing_masa_amasada` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_mayonesa` | `ing_mayonesa` | `ColdStorage` | `ColdStorage(1:1)` | craft_salsa_tartara(1->ing_salsa_tartarax2) | OK (1:1) |
| `ing_meat` | `ing_meat` | `ing_vacuno_congelado` | `ing_carne_vacuno` | craft_caldo(1->x2); craft_pino(1->x2) | CONGELAR MUTA SO: ing_meat->ing_vacuno_congelado->ing_carne_vacuno |
| `ing_mezcla_chocolate` | `ing_mezcla_chocolate` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_mezcla_reposteria` | `ing_mezcla_reposteria` | `ColdStorage` | `ColdStorage(1:1)` | craft_mezcla_chocolate(1->ing_mezcla_chocolatex1) | OK (1:1) |
| `ing_mostaza` | `ing_mostaza` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_mote` | `ing_mote` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_nori` | `ing_nori` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_orange` | `ing_orange` | `ColdStorage` | `ColdStorage(1:1)` | craft_bebida_mandarina(2->dishx1) | OK (1:1) |
| `ing_oregano_elqui` | `ing_oregano_elqui` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_palta` | `ing_palta` | `ing_palta_congelada` | `ing_palta_lavada` | lavado->ing_palta_lavada; next->ing_palta_molida; craft_lavar_palta(1->1); craft_palta_molida(1->1) | CONGELAR MUTA SO: ing_palta->ing_palta_congelada->ing_palta_lavada |
| `ing_palta_congelada` | `ing_palta_congelada` | `ColdStorage` | `ing_palta_lavada` | — | OK (1:1) |
| `ing_palta_lavada` | `ing_palta_congelada` | `ing_palta_congelada` | `ing_palta_lavada` | next->ing_palta_molida; craft_preparar_ing_palta_lavada(1->ing_palta_molidax1) | OK (1:1) |
| `ing_palta_molida` | `ing_palta_molida` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_papa_asada` | `ing_papa_asada` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_papa_cocida` | `ing_papa_cocida` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_papa_congelada` | `ing_papa_congelada` | `ColdStorage` | `ing_potato` | — | OK (1:1) |
| `ing_papa_frita` | `ing_papa_frita` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_papa_lavada` | `ing_papa_lavada` | `ing_papa_congelada` | `ing_potato` | — | CONGELAR MUTA SO: ing_papa_lavada->ing_papa_congelada->ing_potato |
| `ing_papaya_entera` | `ing_papaya_entera` | `ColdStorage` | `ColdStorage(1:1)` | next->ing_papaya_partida | OK (1:1) |
| `ing_peach` | `ing_peach` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_pebre` | `ing_pebre` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_pescado_frito` | `ing_pescado_frito` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_pineapple` | `ing_pineapple` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_pino_carne` | `ing_pino_carne` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_pollo_cocido` | `ing_pollo_cocido` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_pollo_congelado` | `ing_pollo_congelado` | `ColdStorage` | `ing_carne_pollo` | — | OK (1:1) |
| `ing_pollo_desmenuzado` | `ing_pollo_desmenuzado` | `ColdStorage` | `ColdStorage(1:1)` | next->ing_pollo_dorado | OK (1:1) |
| `ing_pollo_dorado` | `ing_pollo_dorado` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_pollo_frito` | `ing_pollo_frito` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_polvo_hornear` | `ing_polvo_hornear` | `ColdStorage` | `ColdStorage(1:1)` | craft_flour_con_polvo(1->ing_flour_con_polvox2) | OK (1:1) |
| `ing_porotos` | `ing_porotos` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_potato` | `ing_papa_congelada` | `ing_papa_congelada` | `ing_potato` | lavado->ing_papa_lavada; craft_flour(2->x2); craft_sauce(2->x2) | OK (1:1) |
| `ing_prieta` | `ing_prieta` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_queso_cabra` | `ing_queso_cabra` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_rosas` | `ing_rosas` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_sal_mar` | `ing_sal_mar` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_salmon` | `ing_salmon` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_salmon_asado` | `ing_salmon_asado` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_salmon_cocido` | `ing_salmon_cocido` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_salsa_tartara` | `ing_salsa_tartara` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_sauce` | `ing_sauce` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_strawberry` | `ing_strawberry` | `ColdStorage` | `ColdStorage(1:1)` | craft_bebida_frutilla(2->dishx1); craft_strawberry_jam(2->ing_jamx1) | OK (1:1) |
| `ing_te_seco` | `ing_te_seco` | `ColdStorage` | `ColdStorage(1:1)` | craft_te(1->dishx1,book=1) | OK (1:1) |
| `ing_tomate` | `ing_tomate` | `ing_tomate_congelado` | `ing_tomate_lavado` | lavado->ing_tomate_lavado; next->ing_tomate_picado; craft_aji_chileno(1->x2); craft_ketchup(2->x2); craft_lavar_tomate(1->1); craft_tomate_picado(1->1) | CONGELAR MUTA SO: ing_tomate->ing_tomate_congelado->ing_tomate_lavado |
| `ing_tomate_congelado` | `ing_tomate_congelado` | `ColdStorage` | `ing_tomate_lavado` | — | OK (1:1) |
| `ing_tomate_lavado` | `ing_tomate_congelado` | `ing_tomate_congelado` | `ing_tomate_lavado` | next->ing_tomate_picado; craft_preparar_ing_tomate_lavado(1->ing_tomate_picadox1) | OK (1:1) |
| `ing_tomate_picado` | `ing_tomate_picado` | `ColdStorage` | `ColdStorage(1:1)` | craft_pebre(1->ing_pebrex2) | OK (1:1) |
| `ing_tortilla` | `ing_tortilla` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_uva` | `ing_uva` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_vacuno_asado` | `ing_vacuno_asado` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_vacuno_cocido` | `ing_vacuno_cocido` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_vacuno_congelado` | `ing_vacuno_congelado` | `ColdStorage` | `ing_carne_vacuno` | — | OK (1:1) |
| `ing_vacuno_frito` | `ing_vacuno_frito` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_vacuno_picado` | `ing_vacuno_picado` | `ColdStorage` | `ColdStorage(1:1)` | next->ing_vacuno_asado | OK (1:1) |
| `ing_vienesa` | `ing_vienesa` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_vienesa_asada` | `ing_vienesa_asada` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_vienesa_cocida` | `ing_vienesa_cocida` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_vienesa_frita` | `ing_vienesa_frita` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_walnut` | `ing_walnut` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_watermelon` | `ing_watermelon` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_zanahoria` | `ing_zanahoria` | `ColdStorage` | `ColdStorage(1:1)` | — | OK (1:1) |
| `ing_zapallo` | `ing_zapallo` | `ing_zapallo_congelado` | `ing_zapallo_lavado` | lavado->ing_zapallo_lavado | CONGELAR MUTA SO: ing_zapallo->ing_zapallo_congelado->ing_zapallo_lavado |
| `ing_zapallo_congelado` | `ing_zapallo_congelado` | `ColdStorage` | `ing_zapallo_lavado` | — | OK (1:1) |
| `ing_zapallo_lavado` | `ing_zapallo_congelado` | `ing_zapallo_congelado` | `ing_zapallo_lavado` | — | OK (1:1) |
