#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("QA_CADENA_FRIO")]
    public sealed class CadenaFrioEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private InventoryManager inventory;
        private PreservationManager preservation;
        private PhoneShopService phoneShop;

        [SetUp]
        public void SetUp()
        {
            ResetSingleton<InventoryManager>("Instance");
            ResetSingleton<PreservationManager>("Instance");
            ResetSingleton<PhoneShopService>("Instance");

            inventory = Track(new GameObject("CadenaFrioTest_Inventory")).AddComponent<InventoryManager>();
            InvokeLifecycle(inventory, "Awake");

            preservation = Track(new GameObject("CadenaFrioTest_Preservation")).AddComponent<PreservationManager>();
            SetSingleton("Instance", preservation);

            phoneShop = Track(new GameObject("CadenaFrioTest_PhoneShop")).AddComponent<PhoneShopService>();
            InvokeLifecycle(phoneShop, "Awake");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object obj in createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            }
            createdObjects.Clear();

            ResetSingleton<PhoneShopService>("Instance");
            ResetSingleton<PreservationManager>("Instance");
            ResetSingleton<InventoryManager>("Instance");
        }

        [Test]
        public void AllPurchasableIngredients_PhoneDeliveryAndThaw_PreservesOriginalIngredientID()
        {
            IngredientSO[] allIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            Assert.IsTrue(allIngredients.Length > 0, "No se encontraron IngredientSO en Resources/Ingredients.");

            var mismatches = new List<string>();
            foreach (IngredientSO ing in allIngredients)
            {
                if (ing == null || !ing.IsPurchasable || string.IsNullOrWhiteSpace(ing.ingredientID)) continue;
                if (ing.preservationState == PreservationState.Congelado) continue;

                IngredientSO delivered = phoneShop.GetFrozenDeliveryVariant(ing);
                Assert.IsNotNull(delivered, $"GetFrozenDeliveryVariant devolvió null para {ing.ingredientID}");

                if (delivered.ingredientID == ing.ingredientID) continue;

                IngredientSO thawed = delivered.thawedVariant != null ? delivered.thawedVariant : delivered.previousStage;
                if (thawed == null)
                {
                    mismatches.Add($"{ing.ingredientID} -> {delivered.ingredientID} -> null");
                }
                else if (!string.Equals(thawed.ingredientID, ing.ingredientID, StringComparison.Ordinal))
                {
                    mismatches.Add($"{ing.ingredientID} -> {delivered.ingredientID} -> {thawed.ingredientID}");
                }
            }

            Assert.IsEmpty(mismatches, "Entregas del teléfono que cambian el ingrediente al descongelar:\n" + string.Join("\n", mismatches));
        }

        [Test]
        public void FreshDeliveryIngredients_ReturnExactBaseID()
        {
            string[] mustArriveFresh =
            {
                "ing_cebolla",
                "ing_choclo",
                "ing_lettuce",
                "ing_lettuce_cosechada",
                "ing_meat",
                "ing_palta",
                "ing_papa_lavada",
                "ing_tomate",
                "ing_zapallo"
            };

            foreach (string id in mustArriveFresh)
            {
                IngredientSO ing = Resources.Load<IngredientSO>("Ingredients/" + id);
                Assert.IsNotNull(ing, $"No se encontró IngredientSO '{id}'.");
                IngredientSO delivered = phoneShop.GetFrozenDeliveryVariant(ing);
                Assert.IsNotNull(delivered, $"GetFrozenDeliveryVariant devolvió null para '{id}'.");
                Assert.AreEqual(id, delivered.ingredientID, $"'{id}' debe entregarse fresco para no mutar de ID al descongelar.");
            }
        }

        [Test]
        public void PreservationManager_FreezeAndThawRoundTrip_PreservesIDAndQuantity()
        {
            string[] roundTripIDs =
            {
                "ing_carne_vacuno",
                "ing_carne_cerdo",
                "ing_carne_pollo",
                "ing_potato",
                "ing_cebolla_lavada",
                "ing_choclo_lavado",
                "ing_lettuce_lavada",
                "ing_palta_lavada",
                "ing_tomate_lavado",
                "ing_zapallo_lavado"
            };

            foreach (string id in roundTripIDs)
            {
                IngredientSO ing = Resources.Load<IngredientSO>("Ingredients/" + id);
                Assert.IsNotNull(ing, $"Falta IngredientSO '{id}'.");
                Assert.IsNotNull(ing.frozenVariant, $"'{id}' debe tener frozenVariant.");

                const int qty = 4;
                Assert.IsTrue(inventory.AddItem(id, qty));
                Assert.IsTrue(preservation.FreezeIngredient(id, qty), $"Falló FreezeIngredient para {id}");
                Assert.AreEqual(0, inventory.GetItemCount(id), $"El stock base de {id} debe quedar en 0 tras congelar.");
                Assert.AreEqual(qty, inventory.GetItemCount(ing.frozenVariant.ingredientID), $"Cantidad congelada incorrecta para {id}.");

                Assert.IsTrue(preservation.ThawIngredient(ing.frozenVariant.ingredientID, qty), $"Falló ThawIngredient para {ing.frozenVariant.ingredientID}");
                Assert.AreEqual(0, inventory.GetItemCount(ing.frozenVariant.ingredientID));
                Assert.AreEqual(qty, inventory.GetItemCount(id), $"Ciclo congelar->descongelar alteró la cantidad o ID de {id}.");

                // Probar también QuickDefrostInMicrowave
                Assert.IsTrue(preservation.FreezeIngredient(id, qty));
                Assert.IsTrue(preservation.QuickDefrostInMicrowave(ing.frozenVariant.ingredientID, qty));
                Assert.AreEqual(qty, inventory.GetItemCount(id), $"QuickDefrostInMicrowave alteró la cantidad o ID de {id}.");

                Assert.IsTrue(inventory.RemoveItem(id, qty));
            }
        }

        [Test]
        public void PreservationManager_ColdStorage_StoreAndRetrieve_PreservesExactIDAndQuantity()
        {
            const string id = "ing_tomate";
            const int qty = 5;
            Assert.IsTrue(inventory.AddItem(id, qty));
            Assert.IsTrue(preservation.StoreInColdStorage(id, qty, asFrozen: true));
            Assert.AreEqual(0, inventory.GetItemCount(id));
            Assert.IsTrue(preservation.HasColdItem(id, frozen: true, amount: qty));

            Assert.IsTrue(preservation.RetrieveFromColdStorage(id, qty));
            Assert.AreEqual(qty, inventory.GetItemCount(id));
            Assert.IsFalse(preservation.HasColdItem(id, frozen: true, amount: 1));
        }

        [Test]
        public void PreservationManager_WashIngredient_PreservesQuantityAndProducesWashedVariant()
        {
            const int qty = 3;
            Assert.IsTrue(inventory.AddItem("ing_tomate", qty));
            Assert.IsTrue(preservation.WashIngredient("ing_tomate", qty));
            Assert.AreEqual(0, inventory.GetItemCount("ing_tomate"));
            Assert.AreEqual(qty, inventory.GetItemCount("ing_tomate_lavado"));
        }

        [Test]
        public void PreservationManager_FrozenIngredient_DoesNotSpoilDuringTick()
        {
            const string frozenId = "ing_vacuno_congelado";
            Assert.IsTrue(inventory.AddItem(frozenId, 2));

            MethodInfo tickMethod = typeof(PreservationManager).GetMethod("TickAmbientSpoilage", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(tickMethod, "No se encontró TickAmbientSpoilage en PreservationManager.");
            tickMethod.Invoke(preservation, new object[] { 100000f });

            Assert.AreEqual(2, inventory.GetItemCount(frozenId));
            Assert.AreEqual(0, inventory.GetItemCount(preservation.spoiledFoodID));
        }

        [Test]
        public void AllVendorInventoryItems_ExistInIngredientsCatalog()
        {
            VendorSO[] vendors = Resources.LoadAll<VendorSO>("Vendors");
            Assert.IsTrue(vendors.Length > 0, "No se encontraron VendorSO en Resources/Vendors.");

            foreach (VendorSO vendor in vendors)
            {
                if (vendor == null || vendor.catalog == null) continue;
                foreach (VendorItemEntry entry in vendor.catalog)
                {
                    if (entry == null || !entry.isInventoryItem) continue;
                    IngredientSO ing = Resources.Load<IngredientSO>("Ingredients/" + entry.itemID);
                    Assert.IsNotNull(ing, $"Vendor '{vendor.name}' vende '{entry.itemID}' pero no existe en Resources/Ingredients.");
                }
            }
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void ResetSingleton<T>(string propName)
        {
            SetSingleton<T>(propName, default);
        }

        private static void SetSingleton<T>(string propName, T value)
        {
            PropertyInfo prop = typeof(T).GetProperty(propName, BindingFlags.Public | BindingFlags.Static);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            FieldInfo backingField = typeof(T).GetField($"<{propName}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static);
            if (backingField != null) backingField.SetValue(null, value);
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo m = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (m != null) m.Invoke(target, null);
        }
    }
}
#endif
