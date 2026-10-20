using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas de regresión de las correcciones P0 que pueden validarse sin abrir
    /// la escena de gameplay. No sustituyen las pruebas de runtime de la UAT.
    /// </summary>
    public class UatP0RegressionTests
    {
        [Test]
        public void Ingredient_SpoiledOrFree_IsNotPurchasable()
        {
            IngredientSO spoiled = ScriptableObject.CreateInstance<IngredientSO>();
            spoiled.ingredientID = "test_spoiled";
            spoiled.buyPrice = 10;
            spoiled.preservationState = PreservationState.Descompuesto;
            Assert.IsFalse(spoiled.IsPurchasable, "La comida descompuesta no debe ser comprable.");

            IngredientSO free = ScriptableObject.CreateInstance<IngredientSO>();
            free.ingredientID = "test_free";
            free.buyPrice = 0;
            free.preservationState = PreservationState.Ambiente;
            Assert.IsFalse(free.IsPurchasable, "Un ítem sin precio no debe ser comprable.");

            IngredientSO valid = ScriptableObject.CreateInstance<IngredientSO>();
            valid.ingredientID = "test_valid";
            valid.buyPrice = 10;
            valid.preservationState = PreservationState.Ambiente;
            Assert.IsTrue(valid.IsPurchasable, "Un ítem con precio y estado válido debe seguir siendo comprable.");

            Object.DestroyImmediate(spoiled);
            Object.DestroyImmediate(free);
            Object.DestroyImmediate(valid);
        }

        [Test]
        public void VendorCatalog_RejectsSpoiledIngredientEntry()
        {
            var go = new GameObject("VendorCatalogTest");
            var vendor = go.AddComponent<VendorController>();
            try
            {
                IngredientSO spoiled = Resources.Load<IngredientSO>("Ingredients/ing_comida_descompuesta");
                Assert.IsNotNull(spoiled, "Debe existir el asset canónico de comida descompuesta.");
                Assert.IsFalse(vendor.IsCatalogEntryPurchasable(new VendorItemEntry
                {
                    itemID = "ing_comida_descompuesta",
                    buyPrice = 10,
                    isInventoryItem = true
                }), "El vendedor no debe aceptar una entrada de comida descompuesta.");

                IngredientSO lettuce = Resources.Load<IngredientSO>("Ingredients/ing_lettuce");
                if (lettuce != null)
                {
                    Assert.IsTrue(vendor.IsCatalogEntryPurchasable(new VendorItemEntry
                    {
                        itemID = "ing_lettuce",
                        buyPrice = 10,
                        isInventoryItem = true
                    }), "Un ingrediente fresco y con precio debe seguir siendo comprable.");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CustomerPatience_AlwaysCoversCookTimePlusServiceBuffer()
        {
            Assert.AreEqual(40f, CustomerController.ComputePatienceForRecipe(30f, 22f, 18f), 0.001f,
                "Un cliente impaciente con receta de 22 s debe recibir al menos 40 s.");
            Assert.AreEqual(60f, CustomerController.ComputePatienceForRecipe(60f, 22f, 18f), 0.001f,
                "La paciencia normal no debe reducirse.");
            Assert.AreEqual(33f, CustomerController.ComputePatienceForRecipe(30f, 15f, 18f), 0.001f,
                "La receta rápida también debe conservar el margen de servicio.");
        }

        [Test]
        public void CityPropCollider_AddsNonTriggerBoxOnlyOnce()
        {
            var go = new GameObject("TestCityProp");
            var renderer = go.AddComponent<SpriteRenderer>();
            var texture = new Texture2D(16, 16);
            renderer.sprite = Sprite.Create(texture, new Rect(0f, 0f, 16f, 16f), new Vector2(0.5f, 0f), 16f);

            Assert.IsTrue(CityPropColliderBootstrap.EnsureCollider(go, true), "Debe añadir el collider faltante.");
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(box);
            Assert.IsFalse(box.isTrigger, "El prop debe bloquear físicamente.");
            Assert.IsFalse(CityPropColliderBootstrap.EnsureCollider(go, true), "No debe duplicar colliders.");

            Object.DestroyImmediate(go);
            Object.DestroyImmediate(texture);
        }
    }
}
