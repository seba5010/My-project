# FIX_RECETAS — Corrección de R1, R2 y R3 (QA_RECETAS)

- **Tarea:** L4_12 · agente opencode · corregir únicamente R1, R2 y R3 del informe `Reports/L4_12/AGY/QA_RECETAS.md`.
- **Método:** verificación estática de cada hallazgo en código, `.asset` y escena antes de tocar nada; cambios mínimos en scripts existentes; pruebas EditMode nuevas. **No se ejecutó Unity**, no se tocaron escenas, `.meta`, arte ni archivos de la lista prohibida.
- **Fecha:** 2026-12-18.

---

## 1. Verificación previa de los hallazgos

### R1 — Estación `MesaPreparacion` inexistente: **CONFIRMADO**

- `Assets/_Projet/Resources/Recipes/prep_partir_papaya.asset:22`, `prep_cortar_papaya.asset:22` y `prep_amasar_churrasca.asset:22` → `requiredStation: 5` (`StationType.MesaPreparacion`).
- `Assets/_Projet/Scripts/ScriptableObjects/StationSO.cs:14` declara `MesaPreparacion = 5`.
- `Assets/_Projet/Resources/Stations/station_mesapreparacion.asset:21` → `stationType: 5` (StationSO huérfano).
- `Assets/_Projet/Resources/Furniture` y `Assets/_Projet/Scenes/02_Restaurant.unity`: **cero** coincidencias de `cookingStationType: 5` / `stationType: 5`. La escena no tiene ninguna `CookingStation` de preparación.
- `Station_Mesa de Preparacion` es un `KitchenWorkSurface` (`02_Restaurant.unity:5658-5662`, `gridPosition: {x: 16, y: 5}`), no una estación de cocina; la mesa de amasado es un `CraftingStation` (`02_Restaurant.unity:6156-6168`, `stationType: 1` = `MesaAmasado`).
- `Assets/_Projet/Scripts/Building/KitchenLayoutPlan.cs:64` confirma que la mesa de amasado existe en la cocina inicial (`StarterFurnitureIDs` en `:83`).
- Los ingredientes intermedios (`ing_papaya_partida`, `ing_papaya_cortada`, `ing_papaya_almibar`, `ing_masa_churrasca`, `ing_churrasca_dorada`) tienen `buyPrice: 0` (p. ej. `ing_papaya_almibar.asset:38`, `ing_masa_churrasca.asset:38`) y solo los producen las `prep_`.
- `Assets/_Projet/Scripts/Progression/ReputationMilestones.cs:85` entrega `rec_dulce_papaya_elqui`, cuya cadena depende de esas preparaciones.

**Aclaración (dato desactualizado fuera del informe QA):** `rec_churrasca_queso_cabra.asset:22` hoy exige `requiredStation: 1` (Parrilla), no `MesaPreparacion`. La afirmación de `AUDITORIA_COHERENCIA_V1.md:15` ya no aplica al asset actual.

### R2 — `rec_salmon_grill` pedible pero incocible por la lechuga: **CONFIRMADO**

- `rec_salmon_grill.asset:28` exige `ing_lettuce` (GUID `96e7b303…`); `:22` `requiredStation: 1` (Parrilla, existente); `:33` nivel 9.
- `ing_lettuce.asset:24` `isPerishable: 1`, `:38` `buyPrice: 10` (aparece en la tienda del teléfono).
- `PhoneShopService.GetFrozenDeliveryVariant` aplicaba cadena de frío a todo alimento perecedero/cultivable, cargando `ing_lettuce_congelada`.
- `ing_lettuce_congelada.asset:28` → `thawedVariant` = `538b7a53…`, GUID de `ing_lettuce_lavada.asset.meta:2`.
- `InventoryManager.HasIngredients` compara por ID normalizado exacto (`InventoryManager.cs:160-176`): `lettuce` ≠ `lettuce_lavada`.
- No existe `crop_lettuce` ni receta que produzca `ing_lettuce`; el único vendedor fresco está en `05_Vicuna` (bloqueada).

### R3 — Zapallo del teléfono inservible para 8 recetas visibles: **CONFIRMADO**

- `ing_zapallo.asset:27` `frozenVariant: cd9bb1cb…`; `ing_zapallo_congelado.asset:28` → `thawedVariant: a5dedf63…` = `ing_zapallo_lavado.asset.meta:2`.
- Recetas que exigen `ing_zapallo` base (GUID `e6282ecc…`): `rec_carbonada`, `rec_cazuela` (oculta), `rec_cazuela_pollo`, `rec_cazuela_vacuno`, `rec_charquican`, `rec_charquican_con_huevo`, `rec_lentejas_con_longaniza`, `rec_porotos_con_riendas`, `rec_porotos_granados`.

---

## 2. Correcciones aplicadas

### R2 + R3 — La tienda del teléfono entrega lechuga y zapallo frescos

- **Archivo:** `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`
  - `:24-29` → conjunto `FreshDeliveryIngredientIDs` con `ing_lettuce` e `ing_zapallo`.
  - `:83` → `GetFrozenDeliveryVariant` devuelve el ingrediente base sin cadena de frío para esos IDs (antes de resolver `frozenVariant` y de la búsqueda `<id>_congelado/_congelada`).
- **Efecto:** la compra (directa o paquete) entrega exactamente `ing_lettuce` / `ing_zapallo`, los mismos IDs que exigen `rec_salmon_grill`, las cazuelas, charquicán, porotos, carbonada y lentejas. No cambia precios ni el catálogo; el congelado sigue disponible desde congelador/huerto.
- Se conserva la cadena de frío para carnes y demás perecederos (`PhoneShopTests.PerishableFoodsArriveFrozenForMicrowaveDefrosting` sigue vigente: usa carne y azúcar).

### R1 — La mesa de amasado atiende las recetas de `MesaPreparacion`

- **Archivo:** `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs`
  - `:35` → caché `preparationCrafts`.
  - `:73-74` → limpieza de las elaboraciones sintéticas al destruirse la estación.
  - `:99-103` → al abrir un `CraftingStation`, se anexan las operaciones de preparación.
  - `:138-147` → `AppendPreparationOperations`: solo en `CraftingStationType.MesaAmasado`, convierte cada `RecipeSO` `MesaPreparacion` válida en una operación.
  - `:149-156` → `PreparationCraft` (caché por `recipeID`).
  - `:163-185` → `BuildPreparationCraft`: elaboración equivalente con los mismos ingredientes, tiempo, herramientas, salida y XP, declarando `requiredStation = CraftingStationType.MesaAmasado`.
- **Por qué la mesa de amasado y no el mesón:** `KitchenWorkSurface` no declara tipo de estación y no es una `CookingStation`; convertirlo habría exigido duplicar una estación en la misma casilla y exponerla al guardado de muebles (`placedFurniture`). La mesa de amasado ya es un `CraftingStation` con el canal de producción `ApplianceWorkstation` existente, está en la cocina inicial y ya tiene tabla de picar y cuchillo.
- No se crearon muebles ni arte. `station_horno` y `station_horno_industrial` no se tocaron.

---

## 3. Pruebas EditMode agregadas

**Archivo nuevo:** `Assets/_Projet/Scripts/Core/Editor/RecetasCocinablesEditModeTests.cs` (categoría `VDC_RECETAS_COCINABLES`).

| Prueba | Línea | Qué garantiza |
|---|---|---|
| `R1_PreparationRecipes_AreServableAtTheStarterKneadingTable` | 21 | Toda receta `MesaPreparacion` se convierte en una elaboración válida de la mesa de amasado (que está en el plano inicial) conservando su salida. |
| `R1_KneadingTable_OffersThePreparationOperations` | 57 | Las operaciones de preparación aparecen realmente en las opciones del mueble de amasado. |
| `R2R3_PhoneShop_DeliversFreshBaseLettuceAndZapallo` | 87 | La tienda entrega `ing_lettuce` e `ing_zapallo` con su ID base (no la variante congelada/lavada). |
| `R2R3_EveryRecipeThatRequiresBaseLettuceOrZapallo_MatchesThePhoneShopDelivery` | 110 | Para todas las recetas que exigen lechuga o zapallo base, el ID que entrega la tienda coincide exactamente con el exigido. |

---

## 4. Limitaciones y notas

- No se ejecutó Unity ni las pruebas; la validación es estática (compilación revisada a mano).
- Si el jugador guarda la partida **a mitad** de una preparación en la mesa de amasado, `CraftingManager.RestoreStationFromSave` no encontrará la receta sintética (`CraftingManager.cs:196-197` retorna sin error) y el trabajo en curso se perderá con sus ingredientes. La cadena sigue siendo completable; antes era totalmente imposible.
- Las variantes `ing_lettuce_lavada` / `ing_zapallo_lavado` siguen existiendo para el flujo congelador→microondas; solo cambió la entrega de la tienda.
- No se tocaron `ChileEconomyPrices.cs`, `TutorialManager.cs`, `LevelUpModalUI.cs`, `QuestManager.cs`, `EconomyManager.cs`, `BuildManager.cs`, `KitchenModuleJoin.cs`, `KitchenFurniturePresentation.cs` ni `SaveManager.cs`.
- Durante la tarea se detectó una edición concurrente de otro proceso en `PhoneShopService.cs` (una segunda comprobación de los mismos IDs); se consolidó en una única comprobación equivalente sin perder comportamiento.
