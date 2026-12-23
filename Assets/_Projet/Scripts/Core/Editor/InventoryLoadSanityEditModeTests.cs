#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Inventory;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Regresiones L4_12 hallazgos 1, 2 y 4 de InventoryManager:
    /// carga saneada/fusionada, conteo normalizado y suma saturada.
    /// En EditMode Awake/Start no se ejecutan automaticamente, por lo que la
    /// carga se invoca mediante reflexion.
    /// </summary>
    public class InventoryLoadSanityEditModeTests
    {
        private GameObject saveGo;
        private GameObject inventoryGo;
        private SaveManager saveManager;
        private InventoryManager inventory;
        private object previousSaveManagerInstance;
        private object previousApplicationQuitting;

        [SetUp]
        public void SetUp()
        {
            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(instanceField, "No se encontro SaveManager._instance.");
            previousSaveManagerInstance = instanceField.GetValue(null);

            FieldInfo quittingField = typeof(SaveManager).GetField(
                "_applicationQuitting", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(quittingField, "No se encontro SaveManager._applicationQuitting.");
            previousApplicationQuitting = quittingField.GetValue(null);
            quittingField.SetValue(null, false);
            instanceField.SetValue(null, null);
        }

        [TearDown]
        public void TearDown()
        {
            if (inventoryGo != null) UnityEngine.Object.DestroyImmediate(inventoryGo);
            if (saveGo != null) UnityEngine.Object.DestroyImmediate(saveGo);
            inventoryGo = null;
            saveGo = null;
            inventory = null;
            saveManager = null;

            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (instanceField != null) instanceField.SetValue(null, previousSaveManagerInstance);

            FieldInfo quittingField = typeof(SaveManager).GetField(
                "_applicationQuitting", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (quittingField != null) quittingField.SetValue(null, previousApplicationQuitting);
        }

        [Test]
        public void LoadFromSaveOrDefaults_IgnoresInvalidAndMergesEquivalentEntries()
        {
            var save = new SaveData { starterItemsGranted = true };
            save.inventory.Add(new InventoryItemEntry { itemID = "ing_tomate", amount = 3 });
            save.inventory.Add(new InventoryItemEntry { itemID = "ing_tomate", amount = 4 });
            save.inventory.Add(new InventoryItemEntry { itemID = "ing_TOMATE", amount = 5 });
            save.inventory.Add(new InventoryItemEntry { itemID = "ing_papa", amount = 2 });
            save.inventory.Add(new InventoryItemEntry { itemID = "ing_potato", amount = 3 });
            save.inventory.Add(new InventoryItemEntry { itemID = "", amount = 9 });
            save.inventory.Add(new InventoryItemEntry { itemID = "   ", amount = 9 });
            save.inventory.Add(new InventoryItemEntry { itemID = null, amount = 9 });
            save.inventory.Add(new InventoryItemEntry { itemID = "ing_palta", amount = 0 });
            save.inventory.Add(new InventoryItemEntry { itemID = "ing_palta", amount = -4 });
            save.inventory.Add(null);

            InitializeInventory(save);
            InvokeLoadFromSaveOrDefaults();

            Assert.AreEqual(12, inventory.GetItemCount("ing_tomate"));
            Assert.AreEqual(12, inventory.GetItemCount("ing_TOMATE"));
            Assert.AreEqual(5, inventory.GetItemCount("ing_potato"));
            Assert.AreEqual(5, inventory.GetItemCount("ing_papa"));
            Assert.AreEqual(0, inventory.GetItemCount("ing_palta"));

            IReadOnlyDictionary<string, int> items = inventory.GetAllItems();
            Assert.AreEqual(2, items.Count, "Las claves equivalentes deben colapsar en una sola clave canonica.");
            Assert.IsTrue(items.ContainsKey("ing_tomate"));
            Assert.IsTrue(items.ContainsKey("ing_papa"));
            Assert.IsFalse(items.ContainsKey(""));
            Assert.IsFalse(items.ContainsKey("ing_TOMATE"));
            Assert.IsFalse(items.ContainsKey("ing_potato"));

            Assert.AreEqual(2, save.inventory.Count, "El colapso canonico debe reflejarse en el save en memoria.");
            Assert.AreEqual(12, save.inventory.Find(e => e.itemID == "ing_tomate").amount);
            Assert.AreEqual(5, save.inventory.Find(e => e.itemID == "ing_papa").amount);
        }

        [Test]
        public void GetItemCount_ReturnsNormalizedTotal_WhenEquivalentKeysCoexist()
        {
            InitializeInventory(new SaveData { starterItemsGranted = true });
            Dictionary<string, int> raw = GetPrivateField<Dictionary<string, int>>(inventory, "inventory");
            raw.Clear();
            raw["ing_tomate"] = 2;
            raw["ing_TOMATE"] = 3;
            raw["ing-tomate"] = 1;
            raw["ing_meat"] = 4;
            raw["ing_carne_vacuno"] = 5;
            raw["ing_zanahoria"] = -7;

            Assert.AreEqual(6, inventory.GetItemCount("ing_tomate"));
            Assert.AreEqual(6, inventory.GetItemCount("ing_TOMATE"));
            Assert.AreEqual(6, inventory.GetItemCount("ingrediente_tomate"));
            Assert.AreEqual(9, inventory.GetItemCount("ing_meat"));
            Assert.AreEqual(9, inventory.GetItemCount("ing_carne_vacuno"));
            Assert.AreEqual(0, inventory.GetItemCount("ing_zanahoria"));
            Assert.AreEqual(0, inventory.GetItemCount("no_existe"));
            Assert.AreEqual(
                inventory.GetItemCountNormalized("ing_tomate"),
                inventory.GetItemCount("ing_tomate"),
                "GetItemCount debe coincidir con el total normalizado.");
        }

        [Test]
        public void AddItem_SaturatesAtIntMax_AndNeverBecomesNegative()
        {
            var save = new SaveData { starterItemsGranted = true };
            InitializeInventory(save);

            Assert.IsTrue(inventory.AddItem("ing_tomate", int.MaxValue - 5));
            Assert.AreEqual(int.MaxValue - 5, inventory.GetItemCount("ing_tomate"));

            Assert.IsTrue(inventory.AddItem("ing_TOMATE", 10));
            Assert.AreEqual(int.MaxValue, inventory.GetItemCount("ing_tomate"));
            Assert.AreEqual(int.MaxValue, inventory.GetItemCount("ing_TOMATE"));
            Assert.GreaterOrEqual(inventory.GetAllItems()["ing_tomate"], 0);

            Assert.IsTrue(inventory.AddItem("ing_tomate", int.MaxValue));
            Assert.AreEqual(int.MaxValue, inventory.GetAllItems()["ing_tomate"]);
            Assert.AreEqual(1, inventory.GetAllItems().Count);

            Assert.IsTrue(inventory.AddItem("ing_carne_vacuno", int.MaxValue));
            Assert.IsTrue(inventory.AddItem("ing_meat", 25));
            Assert.AreEqual(int.MaxValue, inventory.GetItemCount("ing_meat"));
            Assert.AreEqual(int.MaxValue, inventory.GetItemCount("ing_carne_vacuno"));

            InventoryItemEntry savedTomate = save.inventory.Find(e => e.itemID == "ing_tomate");
            Assert.IsNotNull(savedTomate);
            Assert.AreEqual(int.MaxValue, savedTomate.amount);
        }

        [Test]
        public void RemoveItem_ReturnsFalseForBlankIdWhenAmountPositive_AndKeepsNoOpForNonPositiveAmount()
        {
            var save = new SaveData { starterItemsGranted = true };
            InitializeInventory(save);
            Assert.IsTrue(inventory.AddItem("ing_tomate", 3));

            Assert.IsFalse(inventory.RemoveItem("", 1), "ID vacio con amount > 0 no debe reportar exito.");
            Assert.IsFalse(inventory.RemoveItem("   ", 2), "ID en blanco con amount > 0 no debe reportar exito.");
            Assert.IsFalse(inventory.RemoveItem(null, 1), "ID null con amount > 0 no debe reportar exito.");
            Assert.AreEqual(3, inventory.GetItemCount("ing_tomate"), "Un ID invalido no debe remover items.");

            Assert.IsTrue(inventory.RemoveItem("", 0), "amount <= 0 conserva el no-op exitoso.");
            Assert.IsTrue(inventory.RemoveItem("   ", -1), "amount <= 0 conserva el no-op exitoso.");
            Assert.IsTrue(inventory.RemoveItem(null, 0), "amount <= 0 conserva el no-op exitoso.");
            Assert.AreEqual(3, inventory.GetItemCount("ing_tomate"), "Los no-op no deben alterar el inventario.");
        }

        private void InitializeInventory(SaveData save)
        {
            saveGo = new GameObject("InventorySanity_SaveManager");
            saveGo.SetActive(false);
            saveManager = saveGo.AddComponent<SaveManager>();
            saveManager.CurrentSave = save;

            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(instanceField, "No se encontro SaveManager._instance.");
            instanceField.SetValue(null, saveManager);

            inventoryGo = new GameObject("InventorySanity_Inventory");
            inventoryGo.SetActive(false);
            inventory = inventoryGo.AddComponent<InventoryManager>();
        }

        private void InvokeLoadFromSaveOrDefaults()
        {
            MethodInfo method = typeof(InventoryManager).GetMethod(
                "LoadFromSaveOrDefaults",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, "No se encontro InventoryManager.LoadFromSaveOrDefaults.");
            method.Invoke(inventory, null);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, "No se encontro el campo " + fieldName + ".");
            return (T)field.GetValue(target);
        }
    }
}
#endif
