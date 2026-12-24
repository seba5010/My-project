#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class RecetasAlcanzablesEditModeTests
    {
        private static readonly HashSet<StationType> StarterCookingStations = new HashSet<StationType>
        {
            StationType.Cocina,
            StationType.Parrilla,
            StationType.Horno, // Cubierto por HornoIndustrial en KitchenLayoutPlan
            StationType.Freidora,
            StationType.HornoIndustrial
        };

        private static readonly HashSet<CraftingStationType> StarterCraftStations = new HashSet<CraftingStationType>
        {
            CraftingStationType.Molino,
            CraftingStationType.MesaAmasado,
            CraftingStationType.Procesador,
            CraftingStationType.FregaderoLavado,
            CraftingStationType.CongeladorPreservacion
        };

        [Test]
        public void AllUnlockableRecipesHaveIconStationAndObtainableIngredientsAtUnlockLevel()
        {
            RecipeSO[] allRecipes = Resources.LoadAll<RecipeSO>("Recipes");
            IngredientSO[] allIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            CraftingRecipeSO[] allCrafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            CropSO[] allCrops = Resources.LoadAll<CropSO>("Crops");
            FurnitureSO[] allFurniture = Resources.LoadAll<FurnitureSO>("Furniture");

            Assert.IsTrue(allRecipes.Length > 0, "No se encontraron RecipeSO en Resources/Recipes.");

            var recipeById = new Dictionary<string, RecipeSO>(StringComparer.OrdinalIgnoreCase);
            var prepByOutput = new Dictionary<string, List<RecipeSO>>(StringComparer.OrdinalIgnoreCase);
            foreach (RecipeSO r in allRecipes)
            {
                if (r == null || string.IsNullOrEmpty(r.recipeID)) continue;
                recipeById[r.recipeID] = r;
                if (r.outputIngredient != null && !string.IsNullOrEmpty(r.outputIngredient.ingredientID))
                {
                    if (!prepByOutput.TryGetValue(r.outputIngredient.ingredientID, out var list))
                        prepByOutput[r.outputIngredient.ingredientID] = list = new List<RecipeSO>();
                    list.Add(r);
                }
            }

            var craftsByResultIng = new Dictionary<string, List<CraftingRecipeSO>>(StringComparer.OrdinalIgnoreCase);
            var craftsByResultDish = new Dictionary<string, List<CraftingRecipeSO>>(StringComparer.OrdinalIgnoreCase);
            foreach (CraftingRecipeSO c in allCrafts)
            {
                if (c == null || !c.availableInRecipeBook) continue;
                if (c.outputKind == CraftOutputKind.Ingredient && c.resultIngredient != null &&
                    !string.IsNullOrEmpty(c.resultIngredient.ingredientID))
                {
                    if (!craftsByResultIng.TryGetValue(c.resultIngredient.ingredientID, out var list))
                        craftsByResultIng[c.resultIngredient.ingredientID] = list = new List<CraftingRecipeSO>();
                    list.Add(c);
                }
                else if (c.outputKind == CraftOutputKind.PreparedDish && c.resultDish != null &&
                         !string.IsNullOrEmpty(c.resultDish.recipeID))
                {
                    if (!craftsByResultDish.TryGetValue(c.resultDish.recipeID, out var list))
                        craftsByResultDish[c.resultDish.recipeID] = list = new List<CraftingRecipeSO>();
                    list.Add(c);
                }
            }

            var cropsByIng = new Dictionary<string, List<CropSO>>(StringComparer.OrdinalIgnoreCase);
            foreach (CropSO crop in allCrops)
            {
                if (crop == null || crop.harvestIngredient == null || string.IsNullOrEmpty(crop.harvestIngredient.ingredientID))
                    continue;
                if (!cropsByIng.TryGetValue(crop.harvestIngredient.ingredientID, out var list))
                    cropsByIng[crop.harvestIngredient.ingredientID] = list = new List<CropSO>();
                list.Add(crop);
            }

            var craftStationUnlockLevel = new Dictionary<CraftingStationType, int>();
            foreach (CraftingStationType st in Enum.GetValues(typeof(CraftingStationType)))
                craftStationUnlockLevel[st] = StarterCraftStations.Contains(st) ? 1 : int.MaxValue;

            foreach (FurnitureSO f in allFurniture)
            {
                if (f == null || !f.useExplicitCraftStation) continue;
                if (!BuildManager.CanPurchaseFurniture(f.furnitureID, cropsUnlocked: false) &&
                    !KitchenLayoutPlan.IsStarterFurniture(f.furnitureID))
                    continue;
                int lvl = Mathf.Max(1, f.unlockLevel);
                if (!craftStationUnlockLevel.TryGetValue(f.craftStationType, out int cur) || lvl < cur)
                    craftStationUnlockLevel[f.craftStationType] = lvl;
            }

            // Mapa de conversiones de fregadero / congelador / microondas
            var washedFrom = new Dictionary<string, List<IngredientSO>>(StringComparer.OrdinalIgnoreCase);
            var frozenFrom = new Dictionary<string, List<IngredientSO>>(StringComparer.OrdinalIgnoreCase);
            var thawedFrom = new Dictionary<string, List<IngredientSO>>(StringComparer.OrdinalIgnoreCase);
            foreach (IngredientSO ing in allIngredients)
            {
                if (ing == null || string.IsNullOrEmpty(ing.ingredientID)) continue;
                if (ing.washedVariant != null && ing.washedVariant != ing && !string.IsNullOrEmpty(ing.washedVariant.ingredientID))
                {
                    if (!washedFrom.TryGetValue(ing.washedVariant.ingredientID, out var l))
                        washedFrom[ing.washedVariant.ingredientID] = l = new List<IngredientSO>();
                    l.Add(ing);
                }
                if (ing.frozenVariant != null && ing.frozenVariant != ing && !string.IsNullOrEmpty(ing.frozenVariant.ingredientID))
                {
                    if (!frozenFrom.TryGetValue(ing.frozenVariant.ingredientID, out var l))
                        frozenFrom[ing.frozenVariant.ingredientID] = l = new List<IngredientSO>();
                    l.Add(ing);
                }
                if (ing.preservationState == PreservationState.Congelado)
                {
                    IngredientSO thawed = ing.thawedVariant != null ? ing.thawedVariant : ing.previousStage;
                    if (thawed != null && thawed != ing && !string.IsNullOrEmpty(thawed.ingredientID))
                    {
                        if (!thawedFrom.TryGetValue(thawed.ingredientID, out var l))
                            thawedFrom[thawed.ingredientID] = l = new List<IngredientSO>();
                        l.Add(ing);
                    }
                }
            }

            bool CanObtain(IngredientSO ing, int maxLevel, HashSet<string> visited)
            {
                if (ing == null || string.IsNullOrEmpty(ing.ingredientID)) return false;
                if (!visited.Add(ing.ingredientID)) return false;

                if (ing.IsPurchasable && ing.unlockLevel <= maxLevel)
                {
                    visited.Remove(ing.ingredientID);
                    return true;
                }

                if (cropsByIng.TryGetValue(ing.ingredientID, out var crops))
                {
                    if (crops.Any(c => c.unlockLevel <= maxLevel))
                    {
                        visited.Remove(ing.ingredientID);
                        return true;
                    }
                }

                if (craftsByResultIng.TryGetValue(ing.ingredientID, out var crafts))
                {
                    foreach (CraftingRecipeSO c in crafts)
                    {
                        int reqLvl = Mathf.Max(c.requiredPlayerLevel, craftStationUnlockLevel[c.requiredStation]);
                        if (reqLvl > maxLevel) continue;
                        if (c.requiredIngredients != null && c.requiredIngredients.All(req => req != null && req.amount > 0 && CanObtain(req.ingredient, maxLevel, visited)))
                        {
                            visited.Remove(ing.ingredientID);
                            return true;
                        }
                    }
                }

                if (prepByOutput.TryGetValue(ing.ingredientID, out var preps))
                {
                    foreach (RecipeSO p in preps)
                    {
                        if (p.hiddenInV1 || p.unlockLevel > maxLevel) continue;
                        if (p.requiredIngredients != null && p.requiredIngredients.All(req => req != null && req.amount > 0 && CanObtain(req.ingredient, maxLevel, visited)))
                        {
                            visited.Remove(ing.ingredientID);
                            return true;
                        }
                    }
                }

                if (washedFrom.TryGetValue(ing.ingredientID, out var wList) &&
                    wList.Any(b => Mathf.Max(b.unlockLevel, ing.unlockLevel) <= maxLevel && CanObtain(b, maxLevel, visited)))
                {
                    visited.Remove(ing.ingredientID);
                    return true;
                }

                if (frozenFrom.TryGetValue(ing.ingredientID, out var fList) &&
                    fList.Any(b => Mathf.Max(b.unlockLevel, ing.unlockLevel) <= maxLevel && CanObtain(b, maxLevel, visited)))
                {
                    visited.Remove(ing.ingredientID);
                    return true;
                }

                if (thawedFrom.TryGetValue(ing.ingredientID, out var tList) &&
                    tList.Any(b => CanObtain(b, maxLevel, visited)))
                {
                    visited.Remove(ing.ingredientID);
                    return true;
                }

                visited.Remove(ing.ingredientID);
                return false;
            }

            var failures = new List<string>();
            foreach (RecipeSO recipe in allRecipes)
            {
                if (recipe == null || recipe.hiddenInV1) continue;

                if (recipe.icon == null)
                    failures.Add($"{recipe.recipeID}: icon es null.");

                if (StarterCookingStations.Contains(recipe.requiredStation))
                {
                    // Cubierta por cocina inicial 16x6
                }
                else if (recipe.requiredStation == StationType.MesaPreparacion)
                {
                    if (recipe.outputIngredient == null)
                        failures.Add($"{recipe.recipeID}: MesaPreparacion requiere outputIngredient != null.");
                }
                else if (ProductionProfiles.IsCraftApplianceStation(recipe.requiredStation))
                {
                    if (!craftsByResultDish.TryGetValue(recipe.recipeID, out var dishCrafts) ||
                        !dishCrafts.Any(c => Mathf.Max(c.requiredPlayerLevel, craftStationUnlockLevel[c.requiredStation]) <= recipe.unlockLevel))
                    {
                        failures.Add($"{recipe.recipeID}: estación {recipe.requiredStation} sin CraftingRecipeSO alcanzable a nivel {recipe.unlockLevel}.");
                    }
                }
                else
                {
                    failures.Add($"{recipe.recipeID}: estación {recipe.requiredStation} no disponible.");
                }

                if (!string.IsNullOrEmpty(recipe.requiredMasteryRecipeID) && recipe.requiredMasteryStars > 0)
                {
                    if (!recipeById.TryGetValue(recipe.requiredMasteryRecipeID, out var prereq) || prereq.hiddenInV1 || prereq.unlockLevel > recipe.unlockLevel)
                        failures.Add($"{recipe.recipeID}: prerrequisito de maestría '{recipe.requiredMasteryRecipeID}' inválido u oculto.");
                }

                if (recipe.requiredIngredients == null || recipe.requiredIngredients.Count == 0)
                {
                    failures.Add($"{recipe.recipeID}: sin ingredientes requeridos.");
                }
                else
                {
                    foreach (IngredientRequirement req in recipe.requiredIngredients)
                    {
                        if (req == null || req.ingredient == null || req.amount <= 0)
                        {
                            failures.Add($"{recipe.recipeID}: requisito de ingrediente nulo o cantidad <= 0.");
                            continue;
                        }
                        if (!CanObtain(req.ingredient, recipe.unlockLevel, new HashSet<string>(StringComparer.OrdinalIgnoreCase)))
                            failures.Add($"{recipe.recipeID} (Nv.{recipe.unlockLevel}): ingrediente '{req.ingredient.ingredientID}' no obtenible a ese nivel.");
                    }
                }
            }

            Assert.IsEmpty(failures, "Problemas de alcanzabilidad en recetas:\n" + string.Join("\n", failures));
        }

        [Test]
        public void IngMeatArrivesFreshSoPrepMeatRecipesAreCookable()
        {
            var go = new GameObject("PhoneShopService_MeatTest");
            var service = go.AddComponent<PhoneShopService>();
            var ingMeat = Resources.Load<IngredientSO>("Ingredients/ing_meat");

            Assert.IsNotNull(ingMeat, "Ingredients/ing_meat debe existir.");
            Assert.AreEqual(ingMeat, service.GetFrozenDeliveryVariant(ingMeat),
                "ing_meat debe entregarse fresco porque ing_vacuno_congelado descongela a ing_carne_vacuno y no a ing_meat.");

            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
#endif
