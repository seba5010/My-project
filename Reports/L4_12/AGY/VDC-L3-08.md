# VDC-L3-08 — Menú por franja y Favoritos fijados arriba

- **Agente**: subq (SubQ Savant 1.4 Free vía OpenCode)
- **Fecha**: 2026-12-17
- **Estado**: `ENTREGADA_PARA_REVISION`
- **Fuente**: `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md` (tarjeta VDC-L3-08, GDD §45.2 y §49.2)
- **Alcance**: solo código. Sin escenas, sin arte, sin `.meta`, sin `SaveData.cs`, sin commits.

## 1. Verificación previa (qué existía y no se duplicó)

| Pieza | Estado previo | Evidencia |
|---|---|---|
| Franjas horarias | Ya existe: 7 bandas (`Madrugada, Desayuno, Prealmuerzo, Almuerzo, Once, Cena, Noche`) | `Managers/WorldClockManager.cs:11-20` |
| Evento de cambio de franja | Ya existe `OnMealIntervalChanged` (Action\<string\>) | `Core/GameEvents.cs:185-186`; se dispara en `WorldClockManager.cs` (`TriggerMealIntervalChanged`) |
| Demanda real por franja | Ya existe la ponderación por categoría/franja/recomendados para pedidos de clientes | `Managers/RecipeManager.cs` (`BandDemand`, hoy en `:366-455`; `ChooseOrderRecipe` en `:457`) |
| Favoritos del panel de cocina | Ya existen, persistidos en `PlayerPrefs` (`VDC_FavoriteRecipes`) | `Managers/RecipeMenuOrdering.cs:10-23` |
| Favoritos del recetario del teléfono | Ya existen en `SaveData.recipeBookFavorites` (campo existente; NO se tocó `SaveData.cs`) | `Save/SaveData_RecipeBook.cs:8`; `UI/PhoneUIController.RecipeBook.cs:192-207` |
| Panel de recetas de cocina | Ya ordenaba por franja y favoritos **al abrirse** y al togglear favorito | `UI/CookStationUI.cs` (`SortMenu`, `AddFavorite`) |

## 2. Qué faltaba y se completó

1. **Reordenamiento en vivo del panel al cambiar de franja** (`UI/CookStationUI.cs:55-56,375-383`):
   - Se suscribe/desuscribe a `GameEvents.OnMealIntervalChanged` en `OnEnable`/`OnDisable`.
   - Al cambiar de franja, si el panel de una estación está abierto, vuelve a ordenar (`SortMenu`), conserva la receta seleccionada por identidad (`ResolveSelectionIndex`) y reconstruye tanto el carrusel horizontal como la lista móvil.
   - No aplica al panel de electrodomésticos (sus operaciones no dependen de la franja) ni con el panel cerrado.
2. **Lógica pura compartida y testeable** (`Managers/RecipeMenuOrdering.cs:26-48`):
   - `Order(...)`: favoritos arriba y, dentro de cada grupo, mayor demanda de la franja; orden estable ante empates.
   - `PinFavorites(...)`: fija favoritos arriba conservando el orden de catálogo dentro de cada grupo (usada por el recetario del teléfono).
   - `ResolveSelectionIndex(...)`: índice de la receta conservada tras reordenar; si desapareció, acota el índice anterior.
3. **Recetario del teléfono** (`UI/PhoneUIController.RecipeBook.cs:77,85-86`):
   - Se agregó el botón de filtro **Favoritas** (el enum `BookFilter.Favoritas` ya existía pero no tenía botón).
   - La lista fija los favoritos arriba usando el campo existente `SaveData.recipeBookFavorites` (sin cambios en `SaveData.cs`).
4. **Bug de clasificación por subcadena** (`Managers/RecipeManager.cs:325-363`): `Contains("te")` marcaba como desayuno/once a `rec_pastel_de_choclo`, `rec_lentejas_con_longaniza`, `rec_mote_huesillos`, `rec_steak`, etc. Ahora se compara el **token exacto** del ID (`HasIDToken`): `rec_te` sí coincide; `pastel`, `lentejas`, `mote` y `steak` no. Documentado como pendiente de esta tarjeta en `PlanLanzamiento/TRAZABILIDAD_WORD_V1.md:150`.
5. **IDs de recomendados inexistentes** (`Managers/WorldClockManager.cs:189-227`): la tabla se extrajo a `GetRecommendedRecipes(MealTimeInterval)` (la instancia delega, misma API pública disponible) y se corrigieron `rec_lentejas_longaniza → rec_lentejas_con_longaniza` y `rec_costillar_cerdo → rec_costillar_de_cerdo` (los assets reales existen en `Resources/Recipes`).

## 3. Demanda real de los clientes

`RecipeMenuOrdering` es solo de presentación: `RecipeManager.ChooseOrderRecipe` (`:457`) calcula el pedido con `BandDemand` y **nunca lee favoritos**. Favoritear no altera pesos, pedidos ni la selección de clientes; la prueba `Favorites_DoNotChangeRealCustomerDemand` lo fija para las 7 franjas. La única alteración de demanda es la corrección del bug de tokens (punto 4), que es la clasificación correcta según el GDD.

## 4. Supuestos

- Las 7 franjas reales del reloj sustituyen a las 4 nominales de la tarjeta ("mañana, almuerzo, tarde, noche"); se respeta lo existente.
- El panel de recetas canónico de la franja es el de la estación de cocina (`CookStationUI`); el recetario del teléfono se completa en favoritos/filtro, no en demanda.
- Existen dos almacenes de favoritos ya establecidos: `PlayerPrefs` (panel de cocina) y `SaveData.recipeBookFavorites` (teléfono). No se unificaron porque requeriría migración de datos y decisión del propietario; no falta ningún campo.
- `GameEvents.OnMealIntervalChanged` se dispara solo en cambios reales de franja y ya es seguro ante suscriptores destruidos (R34).

## 5. Pendientes

- Compilar y ejecutar la suite EditMode: `NOT_RUN` en esta sesión (regla del brief: no ejecutar Unity).
- QA visual del reordenamiento en vivo con el panel abierto al cruzar una franja (no verificable en EditMode).
- `Narrative/CustomRadioManager.cs:615` y `Restaurant/RestaurantIdentityEvaluator.cs:233` conservan los IDs legacy `rec_lentejas_longaniza`/`rec_costillar_cerdo`: fuera de alcance de esta tarjeta (no intervienen en el menú por franja).

## 6. Tests

Archivo nuevo: `Assets/_Projet/Scripts/Core/Editor/MenuFranjaEditModeTests.cs` (10 pruebas).

- `Favorites_StayPinnedOnTop_InEveryBand`
- `BandChange_ReordersNonFavorites`
- `RecommendedRecipe_GetsBandBoost`
- `Favorites_DoNotChangeRealCustomerDemand`
- `EqualDemand_KeepsCatalogOrder`
- `PinFavorites_KeepsCatalogOrderWithinGroups`
- `SelectionIndex_FollowsRecipe_WhenBandReorders`
- `SelectionIndex_Clamps_WhenRecipeIsGone`
- `TeToken_MatchesOnlyWholeIDToken`
- `EveryRecommendedRecipeID_ResolvesInResources`

Resultado: **`NOT_RUN`** en esta sesión. El archivo también se registró en `Assembly-CSharp-Editor.csproj` (una línea `<Compile Include>`, igual que entregas previas).

## 7. Archivos tocados

- `Assets/_Projet/Scripts/Managers/RecipeMenuOrdering.cs`
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs`
- `Assets/_Projet/Scripts/Managers/WorldClockManager.cs`
- `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs`
- `Assets/_Projet/Scripts/Core/Editor/MenuFranjaEditModeTests.cs` (NUEVO)
- `Assembly-CSharp-Editor.csproj` (una línea de compilación)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (entrada de sesión)
