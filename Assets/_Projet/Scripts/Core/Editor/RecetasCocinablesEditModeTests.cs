using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Regresiones de recetas jugables (QA_RECETAS R1, R2 y R3):
    /// toda receta debe poder ejecutarse con el mobiliario inicial y la tienda del
    /// teléfono debe entregar el ID exacto de ingrediente que las recetas exigen.
    /// </summary>
    [TestFixture]
    [Category("VDC_RECETAS_COCINABLES")]
    public class RecetasCocinablesEditModeTests
    {
        [Test]
        public void R1_PreparationRecipes_AreServableAtTheStarterKneadingTable()
        {
            Assert.IsTrue(KitchenLayoutPlan.IsStarterFurniture("station_mesaamasado"),
                "La mesa de amasado debe existir en la cocina inicial (R15).");

            int preparations = 0;
            foreach (RecipeSO preparation in Resources.LoadAll<RecipeSO>("Recipes"))
            {
                if (preparation == null || preparation.requiredStation != StationType.MesaPreparacion) continue;

                CraftingRecipeSO craft = ApplianceWorkstation.BuildPreparationCraft(preparation);
                try
                {
                    Assert.IsNotNull(craft,
                        $"{preparation.recipeID} exige MesaPreparacion y no puede ejecutarse en ningún mueble de la cocina inicial.");
                    Assert.AreEqual(CraftingStationType.MesaAmasado, craft.requiredStation,
                        $"{preparation.recipeID} debe poder elaborarse en la mesa de amasado.");
                    Assert.IsTrue(ProductionRecipeValidation.Valid(craft),
                        $"{preparation.recipeID} genera una elaboración de crafting inválida.");
                    if (preparation.outputIngredient != null)
                    {
                        Assert.AreSame(preparation.outputIngredient, craft.resultIngredient,
                            $"{preparation.recipeID} debe conservar su ingrediente de salida.");
                    }
                }
                finally
                {
                    if (craft != null) Object.DestroyImmediate(craft);
                }
                preparations++;
            }

            Assert.Greater(preparations, 0, "Debe existir al menos una receta que exija MesaPreparacion.");
        }

        [Test]
        public void R1_KneadingTable_OffersThePreparationOperations()
        {
            var root = new GameObject("RecetasCocinables_MesaAmasado");
            try
            {
                var station = root.AddComponent<CraftingStation>();
                station.stationType = CraftingStationType.MesaAmasado;
                station.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_mesaamasado");
                ApplianceWorkstation appliance = ApplianceWorkstation.Ensure(station);
                Assert.IsNotNull(appliance);

                var operations = appliance.Operations();
                int preparations = 0;
                foreach (RecipeSO preparation in Resources.LoadAll<RecipeSO>("Recipes"))
                {
                    if (preparation == null || preparation.requiredStation != StationType.MesaPreparacion
                        || preparation.outputIngredient == null) continue;
                    Assert.IsTrue(operations.Exists(o => o != null && o.craft != null && o.craft.craftID == preparation.recipeID),
                        $"{preparation.recipeID} no aparece entre las elaboraciones de la mesa de amasado.");
                    preparations++;
                }
                Assert.Greater(preparations, 0, "Debe existir al menos una preparación ejecutable en la mesa de amasado.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void R2R3_PhoneShop_DeliversFreshBaseLettuceAndZapallo()
        {
            var root = new GameObject("RecetasCocinables_PhoneShop");
            try
            {
                var shop = root.AddComponent<PhoneShopService>();
                foreach (string id in new[] { "ing_lettuce", "ing_zapallo" })
                {
                    IngredientSO fresh = Resources.Load<IngredientSO>("Ingredients/" + id);
                    Assert.IsNotNull(fresh, $"Falta {id} en Resources/Ingredients.");
                    IngredientSO delivered = shop.GetFrozenDeliveryVariant(fresh);
                    Assert.IsNotNull(delivered, $"La tienda no entrega {id}.");
                    Assert.AreEqual(id, delivered.ingredientID,
                        $"La tienda debe entregar {id} fresco: las recetas exigen ese ID exacto y no aceptan su variante lavada.");
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void R2R3_EveryRecipeThatRequiresBaseLettuceOrZapallo_MatchesThePhoneShopDelivery()
        {
            var root = new GameObject("RecetasCocinables_PhoneShop_Match");
            int checkedRequirements = 0;
            try
            {
                var shop = root.AddComponent<PhoneShopService>();
                foreach (RecipeSO recipe in Resources.LoadAll<RecipeSO>("Recipes"))
                {
                    if (recipe == null || recipe.requiredIngredients == null) continue;
                    foreach (IngredientRequirement requirement in recipe.requiredIngredients)
                    {
                        if (requirement == null || requirement.ingredient == null) continue;
                        string requiredID = requirement.ingredient.ingredientID;
                        if (requiredID != "ing_lettuce" && requiredID != "ing_zapallo") continue;

                        IngredientSO delivered = shop.GetFrozenDeliveryVariant(requirement.ingredient);
                        Assert.IsNotNull(delivered);
                        Assert.AreEqual(requiredID, delivered.ingredientID,
                            $"{recipe.recipeID} exige {requiredID} pero la tienda entrega {delivered.ingredientID}.");
                        checkedRequirements++;
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            Assert.Greater(checkedRequirements, 0, "Debe haber recetas que exijan lechuga o zapallo en su estado base.");
        }
    }
}
