#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Crafting;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public class InventarioFlujoEditModeTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private object previousSaveManagerInstance;
        private object previousApplicationQuitting;

        [SetUp]
        public void SetUp()
        {
            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (instanceField != null)
            {
                previousSaveManagerInstance = instanceField.GetValue(null);
                instanceField.SetValue(null, null);
            }

            FieldInfo quittingField = typeof(SaveManager).GetField(
                "_applicationQuitting", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (quittingField != null)
            {
                previousApplicationQuitting = quittingField.GetValue(null);
                quittingField.SetValue(null, false);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (instanceField != null) instanceField.SetValue(null, previousSaveManagerInstance);

            FieldInfo quittingField = typeof(SaveManager).GetField(
                "_applicationQuitting", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (quittingField != null) quittingField.SetValue(null, previousApplicationQuitting);
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) created.Add(obj);
            return obj;
        }

        private (SaveManager saveMgr, InventoryManager invMgr) CreateInventoryContext(SaveData save)
        {
            var saveGo = Track(new GameObject("InvFlujo_Save"));
            var saveMgr = saveGo.AddComponent<SaveManager>();
            saveMgr.CurrentSave = save;

            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (instanceField != null) instanceField.SetValue(null, saveMgr);

            var invGo = Track(new GameObject("InvFlujo_Inventory"));
            var invMgr = invGo.AddComponent<InventoryManager>();
            SetStaticProperty(typeof(InventoryManager), "Instance", invMgr);
            InvokePrivate(invMgr, "LoadFromSaveOrDefaults");
            return (saveMgr, invMgr);
        }

        private PreservationManager CreatePreservationContext()
        {
            var presGo = Track(new GameObject("InvFlujo_Preservation"));
            var presMgr = presGo.AddComponent<PreservationManager>();
            SetStaticProperty(typeof(PreservationManager), "Instance", presMgr);
            return presMgr;
        }

        [Test]
        public void InventoryUI_RefreshInventory_DeduplicatesAliasIngredients_AndRefreshesOnUpdate()
        {
            var save = new SaveData { starterItemsGranted = true };
            var (_, invMgr) = CreateInventoryContext(save);
            Assert.IsTrue(invMgr.AddItem("ing_meat", 5));

            var uiGo = Track(new GameObject("InvFlujo_UI", typeof(RectTransform)));
            var panelRoot = Track(new GameObject("PanelRoot", typeof(RectTransform)));
            panelRoot.transform.SetParent(uiGo.transform, false);
            var container = Track(new GameObject("ItemsContainer", typeof(RectTransform)));
            container.transform.SetParent(panelRoot.transform, false);

            var ui = uiGo.AddComponent<InventoryUI>();
            ui.panelRoot = panelRoot;
            ui.itemsContainer = container.transform;
            ui.currentTab = InventoryUI.InventoryTab.Ingredientes;

            ui.RefreshInventory();
            Assert.AreEqual(1, container.transform.childCount,
                "ing_meat e ing_carne_vacuno no deben renderizar tarjetas duplicadas.");

            // Verificar que la imagen cumple R27 (nunca sprite null con Image.enabled == true)
            foreach (Image img in container.GetComponentsInChildren<Image>(true))
            {
                if (img.gameObject.name == "Icon" && img.enabled)
                {
                    Assert.IsNotNull(img.sprite, "R27: ningun icono habilitado puede tener sprite null.");
                }
            }

            // Simular compra/actualizacion con panel abierto
            Assert.IsTrue(invMgr.AddItem("ing_tomate", 3));
            InvokePrivate(ui, "HandleInventoryUpdated", "ing_tomate", 3);
            Assert.AreEqual(2, container.transform.childCount,
                "El inventario abierto debe refrescarse al agregarse un nuevo ingrediente.");
        }

        [Test]
        public void PreservationManager_ColdStorage_NormalizesAliasIDs_WithoutDuplication()
        {
            var save = new SaveData { starterItemsGranted = true };
            var (_, invMgr) = CreateInventoryContext(save);
            var presMgr = CreatePreservationContext();

            Assert.IsTrue(invMgr.AddItem("ing_meat", 4));
            Assert.IsTrue(presMgr.StoreInColdStorage("ing_meat", 2, true));
            Assert.IsTrue(presMgr.StoreInColdStorage("ing_carne_vacuno", 1, true));

            Assert.AreEqual(1, invMgr.GetItemCount("ing_meat"));
            Assert.AreEqual(1, presMgr.GetColdStorageItems().Count,
                "Alias equivalentes en frio deben consolidarse en una sola entrada.");
            Assert.AreEqual(3, presMgr.GetColdStorageItems()[0].amount);
            Assert.IsTrue(presMgr.HasColdItem("ing_carne_vacuno", true, 3));

            Assert.IsTrue(presMgr.RetrieveFromColdStorage("ing_carne_vacuno", 2));
            Assert.AreEqual(3, invMgr.GetItemCount("ing_meat"));
            Assert.AreEqual(1, presMgr.GetColdStorageItems()[0].amount);
        }

        [Test]
        public void PreservationManager_LoadColdStorage_SanitizesAndMergesDuplicates()
        {
            var save = new SaveData { starterItemsGranted = true };
            save.coldStorageInventory.Add(new ColdStorageItemEntry { itemID = "ing_meat", amount = 2, isFrozen = true });
            save.coldStorageInventory.Add(new ColdStorageItemEntry { itemID = "ing_carne_vacuno", amount = 3, isFrozen = true });
            save.coldStorageInventory.Add(new ColdStorageItemEntry { itemID = "ing_tomate", amount = 0, isFrozen = false });
            save.coldStorageInventory.Add(new ColdStorageItemEntry { itemID = "ing_cebolla", amount = -5, isFrozen = false });
            save.coldStorageInventory.Add(new ColdStorageItemEntry { itemID = "   ", amount = 4, isFrozen = false });
            save.coldStorageInventory.Add(null);

            CreateInventoryContext(save);
            var presMgr = CreatePreservationContext();

            InvokePrivate(presMgr, "LoadColdStorageFromSaveData", save);
            Assert.AreEqual(2, save.coldStorageInventory[0].amount);
            InvokePrivate(presMgr, "LoadColdStorageFromSaveData", save);
            var loaded = presMgr.GetColdStorageItems();
            Assert.AreEqual(1, loaded.Count);
            Assert.AreEqual(5, loaded[0].amount);

            presMgr.SyncToSave();
            Assert.AreEqual(1, save.coldStorageInventory.Count);
            Assert.AreEqual(5, save.coldStorageInventory[0].amount);
            InvokePrivate(presMgr, "LoadColdStorageFromSaveData", save);
            Assert.AreEqual(5, presMgr.GetColdStorageItems()[0].amount);
        }

        [Test]
        public void ColdStorage_AliasPreservesAgeAcrossReloadAndRetrieval()
        {
            var save = new SaveData { starterItemsGranted = true };
            var (_, inv) = CreateInventoryContext(save);
            var pres = CreatePreservationContext();
            Assert.IsTrue(inv.AddItem("ing_meat", 1));
            InvokePrivate(pres, "TickAmbientSpoilage", 100f);
            Assert.IsTrue(pres.StoreInColdStorage("ing_carne_vacuno", 1));
            Assert.AreEqual(100f, save.coldStorageInventory[0].freshnessTimerSeconds);
            InvokePrivate(pres, "LoadColdStorageFromSaveData", save);
            Assert.IsTrue(inv.AddItem("ing_carne_vacuno", 1));
            Assert.IsTrue(pres.RetrieveColdItemForProduction("ing_meat", true, 1));
            Assert.AreEqual(2, inv.GetItemCount("ing_meat"));
            Assert.IsEmpty(save.coldStorageInventory);
            Assert.IsTrue(save.perishableTrackers.Exists(t =>
                t.itemID == "ing_carne_vacuno" && t.freshnessTimerSeconds == 100f));
        }

        [Test]
        public void PreservationManager_OfflineSpoilage_RespectsEnableFlag_AndZeroDeltaPause()
        {
            var save = new SaveData { starterItemsGranted = true };
            var (saveMgr, invMgr) = CreateInventoryContext(save);
            var presMgr = CreatePreservationContext();

            Assert.IsTrue(invMgr.AddItem("ing_tomate", 4));
            PropertyInfo offlineProp = typeof(SaveManager).GetProperty(
                "OfflineSecondsElapsed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(offlineProp);
            offlineProp.SetValue(saveMgr, 10000L);

            presMgr.enableSpoilage = false;
            InvokePrivate(presMgr, "ApplyOfflineSpoilage");
            Assert.AreEqual(4, invMgr.GetItemCount("ing_tomate"),
                "Con enableSpoilage=false no debe caducar comida offline.");

            // Delta <= 0 (pausa) no debe avanzar descomposición
            presMgr.enableSpoilage = true;
            InvokePrivate(presMgr, "TickAmbientSpoilage", 0f);
            InvokePrivate(presMgr, "TickAmbientSpoilage", -5f);
            Assert.AreEqual(4, invMgr.GetItemCount("ing_tomate"));
        }

        [Test]
        public void CraftingStation_CollectCraftedItemImmediate_DoesNotLoseItemWhenSaturated()
        {
            var save = new SaveData { starterItemsGranted = true };
            var (_, invMgr) = CreateInventoryContext(save);

            var resultIng = Track(ScriptableObject.CreateInstance<IngredientSO>());
            resultIng.ingredientID = "ing_tomate_picado";
            resultIng.ingredientName = "Tomate Picado";

            var recipe = Track(ScriptableObject.CreateInstance<CraftingRecipeSO>());
            recipe.craftID = "craft_tomate_picado_test";
            recipe.recipeName = "Tomate Picado";
            recipe.requiredStation = CraftingStationType.Procesador;
            recipe.outputKind = CraftOutputKind.Ingredient;
            recipe.resultIngredient = resultIng;
            recipe.resultAmount = 2;

            Assert.IsTrue(invMgr.AddItem(resultIng.ingredientID, int.MaxValue - 1));

            var stationGo = Track(new GameObject("Procesador_Test"));
            var station = stationGo.AddComponent<CraftingStation>();
            station.stationType = CraftingStationType.Procesador;
            station.currentRecipe = recipe;
            station.currentState = CraftingState.ReadyToCollect;

            MethodInfo collectMethod = typeof(CraftingStation).GetMethod(
                "CollectCraftedItemImmediate", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(collectMethod);
            bool collected = (bool)collectMethod.Invoke(station, null);

            Assert.IsFalse(collected, "No debe recolectar si el inventario esta saturado.");
            Assert.AreEqual(CraftingState.ReadyToCollect, station.currentState,
                "La estacion debe conservar el producto listo para no perderlo.");
            Assert.IsNotNull(station.currentRecipe);
        }

        private static void SetStaticProperty(Type type, string propertyName, object value)
        {
            PropertyInfo prop = type.GetProperty(
                propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(prop, $"No se encontro propiedad {type.Name}.{propertyName}");
            prop.SetValue(null, value);
        }

        private static object InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"No se encontro metodo {target.GetType().Name}.{methodName}");
            return method.Invoke(target, args);
        }
    }
}
#endif
