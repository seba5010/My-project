#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Auditoria de coherencia de datos de recetas, ingredientes y estaciones (QA_DATOS_RECETAS).
    /// Verifica: IDs unicos, nombres en espanol no vacios, iconos asignados, precios y tiempos > 0,
    /// existencia y obtenibilidad de ingredientes (tienda del telefono, huerto o preparacion),
    /// y existencia + disponibilidad/desbloqueo de estaciones.
    /// </summary>
    [Category("VDC_QA_DATOS_RECETAS")]
    public sealed class QaDatosRecetasEditModeTests
    {
        private RecipeSO[] allRecipes;
        private IngredientSO[] allIngredients;
        private StationSO[] allStations;
        private CropSO[] allCrops;
        private CraftingRecipeSO[] allCraftRecipes;
        private FurnitureSO[] allFurniture;
        private ExpansionSO[] allExpansions;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            allRecipes = Resources.LoadAll<RecipeSO>("Recipes");
            allIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            allStations = Resources.LoadAll<StationSO>("Stations");
            allCrops = Resources.LoadAll<CropSO>("Crops");
            allCraftRecipes = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            allFurniture = Resources.LoadAll<FurnitureSO>("Furniture");
            allExpansions = Resources.LoadAll<ExpansionSO>("Expansions");
        }

        [Test]
        public void T1_CatalogosBase_CarganDesdeResources()
        {
            Assert.IsNotNull(allRecipes);
            Assert.IsNotEmpty(allRecipes, "Debe existir al menos una receta en Resources/Recipes.");
            Assert.IsNotNull(allIngredients);
            Assert.IsNotEmpty(allIngredients, "Debe existir al menos un ingrediente en Resources/Ingredients.");
            Assert.IsNotNull(allStations);
            Assert.IsNotEmpty(allStations, "Debe existir al menos una estacion en Resources/Stations.");
        }

        [Test]
        public void T2_Recetas_TienenIdUnico_NombreNoVacio_EIconoAsignado()
        {
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            var duplicateIds = new List<string>();
            var emptyIds = new List<string>();
            var emptyNames = new List<string>();
            var missingIcons = new List<string>();

            for (int i = 0; i < allRecipes.Length; i++)
            {
                RecipeSO recipe = allRecipes[i];
                if (recipe == null) continue;

                string label = string.IsNullOrWhiteSpace(recipe.recipeID) ? recipe.name : recipe.recipeID;

                if (string.IsNullOrWhiteSpace(recipe.recipeID))
                {
                    emptyIds.Add(recipe.name);
                }
                else if (!seenIds.Add(recipe.recipeID))
                {
                    duplicateIds.Add(recipe.recipeID);
                }

                if (string.IsNullOrWhiteSpace(recipe.recipeName))
                {
                    emptyNames.Add(label);
                }

                if (recipe.icon == null)
                {
                    missingIcons.Add(label);
                }
            }

            Assert.IsEmpty(emptyIds, "Recetas con recipeID vacio: " + string.Join(", ", emptyIds));
            Assert.IsEmpty(duplicateIds, "Recetas con recipeID duplicado: " + string.Join(", ", duplicateIds));
            Assert.IsEmpty(emptyNames, "Recetas con recipeName vacio: " + string.Join(", ", emptyNames));
            Assert.IsEmpty(missingIcons, "Recetas sin icono asignado: " + string.Join(", ", missingIcons));
        }

        [Test]
        public void T3_Recetas_TienenTiempoYPrecioMayoresQueCero()
        {
            var invalidCookTime = new List<string>();
            var invalidDishPrice = new List<string>();
            var intermediateZeroPrice = new List<string>();

            for (int i = 0; i < allRecipes.Length; i++)
            {
                RecipeSO recipe = allRecipes[i];
                if (recipe == null) continue;

                string label = string.IsNullOrWhiteSpace(recipe.recipeID) ? recipe.name : recipe.recipeID;

                if (float.IsNaN(recipe.cookTimeSeconds) || float.IsInfinity(recipe.cookTimeSeconds) || recipe.cookTimeSeconds <= 0f)
                {
                    invalidCookTime.Add($"{label} ({recipe.cookTimeSeconds}s)");
                }

                if (recipe.sellPrice <= 0)
                {
                    if (recipe.outputIngredient == null)
                    {
                        invalidDishPrice.Add($"{label} (sellPrice={recipe.sellPrice})");
                    }
                    else
                    {
                        intermediateZeroPrice.Add(label);
                    }
                }
            }

            Assert.IsEmpty(invalidCookTime, "Recetas con cookTimeSeconds <= 0: " + string.Join(", ", invalidCookTime));
            Assert.IsEmpty(invalidDishPrice, "Platos finales (outputIngredient == null) con sellPrice <= 0: " + string.Join(", ", invalidDishPrice));

            if (intermediateZeroPrice.Count > 0)
            {
                Assert.Ignore(
                    $"{intermediateZeroPrice.Count} recetas intermedias (prep_*, outputIngredient != null) tienen sellPrice = 0 por diseno (no se venden directamente): " +
                    string.Join(", ", intermediateZeroPrice));
            }
        }

        [Test]
        public void T4_Recetas_IngredientesExistenYCantidadesSonValidas()
        {
            var ingredientSet = new HashSet<IngredientSO>(allIngredients.Where(x => x != null));
            var issues = new List<string>();

            for (int i = 0; i < allRecipes.Length; i++)
            {
                RecipeSO recipe = allRecipes[i];
                if (recipe == null) continue;

                string label = string.IsNullOrWhiteSpace(recipe.recipeID) ? recipe.name : recipe.recipeID;

                if (recipe.requiredIngredients == null || recipe.requiredIngredients.Count == 0)
                {
                    issues.Add($"{label}: sin requiredIngredients");
                    continue;
                }

                for (int j = 0; j < recipe.requiredIngredients.Count; j++)
                {
                    IngredientRequirement req = recipe.requiredIngredients[j];
                    if (req == null || req.ingredient == null)
                    {
                        issues.Add($"{label}: ingrediente nulo en indice {j}");
                        continue;
                    }

                    if (!ingredientSet.Contains(req.ingredient))
                    {
                        issues.Add($"{label}: ingrediente {req.ingredient.name} no esta en Resources/Ingredients");
                    }

                    if (string.IsNullOrWhiteSpace(req.ingredient.ingredientID))
                    {
                        issues.Add($"{label}: ingrediente {req.ingredient.name} sin ingredientID");
                    }

                    if (req.amount <= 0)
                    {
                        issues.Add($"{label}: cantidad <= 0 para {req.ingredient.ingredientID}");
                    }
                }
            }

            Assert.IsEmpty(issues, "Problemas de existencia/cantidad de ingredientes:\n" + string.Join("\n", issues));
        }

        [Test]
        public void T5_Recetas_EstacionExisteYTieneCaminoInicialODesbloqueo()
        {
            var stationTypesInResources = new HashSet<StationType>();
            for (int i = 0; i < allStations.Length; i++)
            {
                if (allStations[i] != null)
                {
                    stationTypesInResources.Add(allStations[i].stationType);
                }
            }

            bool hasExpCrops = allExpansions != null && allExpansions.Any(e => e != null && e.expansionID == "exp_crops");
            var issues = new List<string>();

            for (int i = 0; i < allRecipes.Length; i++)
            {
                RecipeSO recipe = allRecipes[i];
                if (recipe == null) continue;

                string label = string.IsNullOrWhiteSpace(recipe.recipeID) ? recipe.name : recipe.recipeID;
                StationType required = recipe.requiredStation;

                if (required == StationType.None)
                {
                    issues.Add($"{label}: requiredStation es None");
                    continue;
                }

                if (!stationTypesInResources.Contains(required))
                {
                    issues.Add($"{label}: no existe StationSO para {required}");
                    continue;
                }

                if (!HasStarterOrUnlockPath(required, hasExpCrops))
                {
                    issues.Add($"{label}: la estacion {required} no esta en cocina inicial ni tiene mueble comprable/desbloqueable");
                }
            }

            Assert.IsEmpty(issues, "Problemas de estacion o camino de desbloqueo:\n" + string.Join("\n", issues));
        }

        [Test]
        public void T6_IngredientesUsados_SonConseguiblesPorTiendaHuertoOPreparacion()
        {
            HashSet<IngredientSO> obtainable = BuildObtainableIngredientClosure();
            var unobtainable = new List<string>();

            for (int i = 0; i < allRecipes.Length; i++)
            {
                RecipeSO recipe = allRecipes[i];
                if (recipe == null || recipe.requiredIngredients == null) continue;

                string label = string.IsNullOrWhiteSpace(recipe.recipeID) ? recipe.name : recipe.recipeID;

                for (int j = 0; j < recipe.requiredIngredients.Count; j++)
                {
                    IngredientRequirement req = recipe.requiredIngredients[j];
                    if (req == null || req.ingredient == null) continue;

                    if (!obtainable.Contains(req.ingredient))
                    {
                        unobtainable.Add($"{label} -> {req.ingredient.ingredientID} ({req.ingredient.name}, buyPrice={req.ingredient.buyPrice}, state={req.ingredient.preservationState})");
                    }
                }
            }

            Assert.IsEmpty(unobtainable, "Ingredientes usados sin fuente alcanzable (tienda/huerto/preparacion):\n" + string.Join("\n", unobtainable));
        }

        private bool HasStarterOrUnlockPath(StationType required, bool hasExpCrops)
        {
            if (allFurniture == null) return false;

            for (int i = 0; i < allFurniture.Length; i++)
            {
                FurnitureSO f = allFurniture[i];
                if (f == null || string.IsNullOrWhiteSpace(f.furnitureID)) continue;

                bool providesStation = FurnitureProvidesStation(f, required);
                if (!providesStation) continue;

                if (KitchenLayoutPlan.IsStarterFurniture(f.furnitureID))
                {
                    return true;
                }

                // Camino de desbloqueo via catalogo de construccion (ej. station_horno con exp_crops,
                // o electrodomesticos de craft como cafetera/juguera/tostadora/hervidor).
                if (BuildManager.CanPurchaseFurniture(f.furnitureID, hasExpCrops) && f.cost > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool FurnitureProvidesStation(FurnitureSO f, StationType required)
        {
            if (f.category == FurnitureCategory.Cocina || f.useExplicitCookingStation)
            {
                StationType provided = ResolveCookingStationType(f);
                if (provided != StationType.None && ProductionProfiles.CanCook(provided, required))
                {
                    return true;
                }
            }

            if (ProductionProfiles.TryGetCraftApplianceType(required, out CraftingStationType craftRequired))
            {
                if (f.useExplicitCraftStation && f.craftStationType == craftRequired)
                {
                    return true;
                }

                string fid = f.furnitureID.ToLowerInvariant();
                if (craftRequired == CraftingStationType.Cafetera && fid.Contains("cafetera")) return true;
                if (craftRequired == CraftingStationType.Juguera && (fid.Contains("juguera") || fid.Contains("licuadora"))) return true;
                if (craftRequired == CraftingStationType.Tostadora && fid.Contains("tostadora")) return true;
                if (craftRequired == CraftingStationType.Hervidor && fid.Contains("hervidor")) return true;
                if (craftRequired == CraftingStationType.Batidora && (fid.Contains("batidora") || fid.Contains("mixer"))) return true;
            }

            return false;
        }

        private static StationType ResolveCookingStationType(FurnitureSO f)
        {
            if (f.useExplicitCookingStation) return f.cookingStationType;
            if (f.category != FurnitureCategory.Cocina) return StationType.None;

            string fid = f.furnitureID.ToLowerInvariant();
            if (fid.Contains("preparacion")) return StationType.MesaPreparacion;
            if (fid == "station_parrilla" || fid == "grill_01" || fid.Contains("parrilla") || fid.Contains("grill")) return StationType.Parrilla;
            if (fid == "station_freidora" || fid.Contains("freidora") || fid.Contains("fryer")) return StationType.Freidora;
            if (fid == "station_horno_industrial" || fid.Contains("horno_industrial")) return StationType.HornoIndustrial;
            if (fid == "station_horno" || fid.Contains("horno") || fid.Contains("oven")) return StationType.Horno;
            if (fid == "station_cafetera" || fid.Contains("cafetera")) return StationType.Cafetera;
            if (fid == "station_microondas" || fid.Contains("microondas")) return StationType.Microondas;
            if (fid == "station_refrigerador" || fid.Contains("refrigerador")) return StationType.Refrigerador;
            if (fid == "station_congelador" || fid.Contains("congelador")) return StationType.Congelador;
            if (fid == "station_fregadero" || fid.Contains("fregadero") || fid.Contains("lavado")) return StationType.Fregadero;
            if (fid == "stove_01" || fid.Contains("cocina") || fid.Contains("stove")) return StationType.Cocina;
            return StationType.None;
        }

        private HashSet<IngredientSO> BuildObtainableIngredientClosure()
        {
            var obtainable = new HashSet<IngredientSO>();

            // 1. Tienda del telefono (misma regla que PhoneShopService.GetCatalog)
            for (int i = 0; i < allIngredients.Length; i++)
            {
                IngredientSO ing = allIngredients[i];
                if (ing != null && ing.IsPurchasable && !string.IsNullOrWhiteSpace(ing.ingredientID))
                {
                    obtainable.Add(ing);
                }
            }

            // 2. Huerto (CropSO.harvestIngredient)
            if (allCrops != null)
            {
                for (int i = 0; i < allCrops.Length; i++)
                {
                    CropSO crop = allCrops[i];
                    if (crop != null && crop.harvestIngredient != null)
                    {
                        obtainable.Add(crop.harvestIngredient);
                    }
                }
            }

            // 3. Cierre por preparacion (RecipeSO.outputIngredient, CraftingRecipeSO.resultIngredient y variantes de IngredientSO)
            bool changed = true;
            while (changed)
            {
                changed = false;

                for (int i = 0; i < allRecipes.Length; i++)
                {
                    RecipeSO r = allRecipes[i];
                    if (r == null || r.outputIngredient == null || obtainable.Contains(r.outputIngredient)) continue;
                    if (AllRequirementsObtainable(r.requiredIngredients, obtainable))
                    {
                        obtainable.Add(r.outputIngredient);
                        changed = true;
                    }
                }

                if (allCraftRecipes != null)
                {
                    for (int i = 0; i < allCraftRecipes.Length; i++)
                    {
                        CraftingRecipeSO cr = allCraftRecipes[i];
                        if (cr == null || cr.outputKind != CraftOutputKind.Ingredient || cr.resultIngredient == null) continue;
                        if (obtainable.Contains(cr.resultIngredient)) continue;
                        if (AllRequirementsObtainable(cr.requiredIngredients, obtainable))
                        {
                            obtainable.Add(cr.resultIngredient);
                            changed = true;
                        }
                    }
                }

                var snapshot = obtainable.ToList();
                for (int i = 0; i < snapshot.Count; i++)
                {
                    IngredientSO src = snapshot[i];
                    if (AddIfNotNull(obtainable, src.washedVariant)) changed = true;
                    if (AddIfNotNull(obtainable, src.frozenVariant)) changed = true;
                    if (AddIfNotNull(obtainable, src.thawedVariant)) changed = true;
                    if (AddIfNotNull(obtainable, src.roastedVariant)) changed = true;
                    if (AddIfNotNull(obtainable, src.friedVariant)) changed = true;
                    if (AddIfNotNull(obtainable, src.boiledVariant)) changed = true;
                    if (AddIfNotNull(obtainable, src.nextStage)) changed = true;
                }
            }

            return obtainable;
        }

        private static bool AllRequirementsObtainable(List<IngredientRequirement> requirements, HashSet<IngredientSO> obtainable)
        {
            if (requirements == null || requirements.Count == 0) return false;
            for (int i = 0; i < requirements.Count; i++)
            {
                IngredientRequirement req = requirements[i];
                if (req == null || req.ingredient == null || !obtainable.Contains(req.ingredient))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool AddIfNotNull(HashSet<IngredientSO> set, IngredientSO ing)
        {
            return ing != null && set.Add(ing);
        }
    }
}
#endif
