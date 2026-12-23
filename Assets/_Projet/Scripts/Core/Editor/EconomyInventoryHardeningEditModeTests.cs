#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// REV_ECONOMIA_INVENTARIO: regresiones de monedas/inventario.
    /// Cubre no-negativos, un solo evento por cambio real, compras rechazadas,
    /// apilado por ID normalizado (base/lavado/congelado) y persistencia en memoria.
    /// </summary>
    [Category("REV_ECONOMIA_INVENTARIO")]
    public class EconomyInventoryHardeningEditModeTests
    {
        private GameObject economyGo;
        private EconomyManager economy;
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

            economyGo = new GameObject("EconomyHardening_Test");
            economy = economyGo.AddComponent<EconomyManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (inventoryGo != null) UnityEngine.Object.DestroyImmediate(inventoryGo);
            if (saveGo != null) UnityEngine.Object.DestroyImmediate(saveGo);
            if (economyGo != null) UnityEngine.Object.DestroyImmediate(economyGo);
            inventoryGo = null;
            saveGo = null;
            economyGo = null;
            inventory = null;
            saveManager = null;
            economy = null;

            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (instanceField != null) instanceField.SetValue(null, previousSaveManagerInstance);

            FieldInfo quittingField = typeof(SaveManager).GetField(
                "_applicationQuitting", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (quittingField != null) quittingField.SetValue(null, previousApplicationQuitting);
        }

        [Test]
        public void SpendCoins_InsufficientFunds_DoesNotDeductAndDoesNotFireCoinChanged()
        {
            var save = CreateSaveContext(new SaveData { coins = 100, starterItemsGranted = true });
            BindSaveToEconomy(save);
            SetPrivateField(economy, "coins", 100);

            int changedEvents = 0;
            int lastCoins = -1;
            Action<int> handler = c => { changedEvents++; lastCoins = c; };
            VillaDelChef.Core.GameEvents.OnCoinsChanged += handler;
            try
            {
                bool result = economy.SpendCoins(200, CoinSpendSource.Compra);
                Assert.IsFalse(result, "Una compra rechazada no debe descontar.");
                Assert.AreEqual(100, economy.Coins, "El saldo no debe cambiar si no alcanza.");
                Assert.AreEqual(100, save.coins, "El save no debe cambiar si no alcanza.");
                Assert.AreEqual(0, changedEvents, "No debe disparar OnCoinsChanged si no hubo gasto real.");
                Assert.AreEqual(-1, lastCoins);
            }
            finally
            {
                VillaDelChef.Core.GameEvents.OnCoinsChanged -= handler;
            }
        }

        [Test]
        public void AddCoins_And_SpendCoins_FireOnCoinsChangedOncePerRealChange()
        {
            var save = CreateSaveContext(new SaveData { coins = 0, starterItemsGranted = true });
            BindSaveToEconomy(save);
            SetPrivateField(economy, "coins", 0);

            int changedEvents = 0;
            Action<int> handler = _ => changedEvents++;
            VillaDelChef.Core.GameEvents.OnCoinsChanged += handler;
            try
            {
                economy.AddCoins(500, CoinSource.Venta);
                Assert.AreEqual(1, changedEvents, "Una ganancia real debe disparar OnCoinsChanged una sola vez.");

                bool spent = economy.SpendCoins(200, CoinSpendSource.Compra);
                Assert.IsTrue(spent);
                Assert.AreEqual(2, changedEvents, "Un gasto real debe disparar OnCoinsChanged una sola vez.");
            }
            finally
            {
                VillaDelChef.Core.GameEvents.OnCoinsChanged -= handler;
            }
        }

        [Test]
        public void AddCoins_NegativeOrSaturated_DoesNotMakeCoinsNegativeNorFireSpuriousEvent()
        {
            var save = CreateSaveContext(new SaveData { coins = 50, starterItemsGranted = true });
            BindSaveToEconomy(save);
            SetPrivateField(economy, "coins", 50);

            int changedEvents = 0;
            Action<int> handler = _ => changedEvents++;
            VillaDelChef.Core.GameEvents.OnCoinsChanged += handler;
            try
            {
                economy.AddCoins(-10, CoinSource.Otro);
                Assert.AreEqual(50, economy.Coins, "Monto negativo no debe alterar saldo.");
                Assert.AreEqual(0, changedEvents);

                SetPrivateField(economy, "coins", int.MaxValue);
                save.coins = int.MaxValue;
                economy.AddCoins(100, CoinSource.Venta);
                Assert.AreEqual(int.MaxValue, economy.Coins, "Saturacion no debe volver negativo el saldo.");
                Assert.AreEqual(0, changedEvents, "Saturacion sin credito real no debe disparar evento.");
            }
            finally
            {
                VillaDelChef.Core.GameEvents.OnCoinsChanged -= handler;
            }
        }

        [Test]
        public void RecordServiceIncome_AddsOnceAndDoesNotEmitSpuriousOnSaturatedWallet()
        {
            var save = CreateSaveContext(new SaveData { coins = 1000, starterItemsGranted = true });
            BindSaveToEconomy(save);
            SetPrivateField(economy, "coins", 1000);
            economy.ResetAccounting();

            int changedEvents = 0;
            Action<int> handler = _ => changedEvents++;
            VillaDelChef.Core.GameEvents.OnCoinsChanged += handler;
            try
            {
                economy.RecordServiceIncome(300, 50, 20, 10, "cliente");
                Assert.AreEqual(1000 + 380, economy.Coins, "Pago de cliente debe sumar una sola vez.");
                Assert.AreEqual(1, changedEvents, "RecordServiceIncome debe disparar OnCoinsChanged una sola vez.");

                SetPrivateField(economy, "coins", int.MaxValue);
                save.coins = int.MaxValue;
                economy.RecordServiceIncome(5000, 1000, 500, 500, "overflow");
                Assert.AreEqual(int.MaxValue, economy.Coins);
                Assert.AreEqual(1, changedEvents, "Sin credito real no debe disparar evento extra.");
            }
            finally
            {
                VillaDelChef.Core.GameEvents.OnCoinsChanged -= handler;
            }
        }

        [Test]
        public void Inventory_AddRemove_StacksByNormalizedId_AndKeepsNoZeroOrNegativeEntries()
        {
            var save = new SaveData { starterItemsGranted = true };
            InitializeInventory(save);

            save.inventory = null;
            Assert.IsTrue(inventory.AddItem("ing_tomate_lavado", 2));
            Assert.IsNotNull(save.inventory);
            Assert.IsTrue(inventory.AddItem("ING_Tomate_Lavado", 3));
            Assert.IsTrue(inventory.AddItem("ing_tomate_congelado", 1));
            Assert.IsTrue(inventory.AddItem("ing_tomate", 4));

            Assert.AreEqual(5, inventory.GetItemCount("ing_tomate_lavado"), "Mismo ID normalizado debe apilar.");
            Assert.AreEqual(1, inventory.GetItemCount("ing_tomate_congelado"), "Congelado no debe duplicar/mezclar con lavado.");
            Assert.AreEqual(4, inventory.GetItemCount("ing_tomate"), "Base no debe mezclarse con variantes.");

            Assert.IsFalse(inventory.AddItem("ing_", 1), "ID con normalizacion vacia debe rechazarse.");
            Assert.IsFalse(inventory.AddItem("ing_", 1, out int added), "Sobrecarga out tambien debe rechazar ID invalido.");
            Assert.AreEqual(0, added);

            Assert.IsFalse(inventory.RemoveItem("ing_tomate", 99), "No debe remover si no alcanza.");
            Assert.AreEqual(4, inventory.GetItemCount("ing_tomate"), "Un remove rechazado no debe alterar stock.");

            Assert.IsTrue(inventory.RemoveItem("ing_tomate", 4));
            Assert.AreEqual(0, inventory.GetItemCount("ing_tomate"));
            Assert.IsFalse(inventory.GetAllItems().ContainsKey("ing_tomate"), "No deben quedar entradas en 0 visibles.");

            int negativeOrZero = 0;
            foreach (var pair in inventory.GetAllItems())
            {
                if (pair.Value <= 0) negativeOrZero++;
                Assert.IsFalse(string.IsNullOrWhiteSpace(pair.Key));
            }
            Assert.AreEqual(0, negativeOrZero, "No deben existir cantidades negativas o cero en inventario.");

            AssertSaveInventoryHasNoInvalidEntries(save);
        }

        [Test]
        public void Inventory_AddItemOut_ReportsPartialSaturation_AndSaveLoadPreservesExactValues()
        {
            var save = new SaveData { starterItemsGranted = true, coins = 12345, reputation = 7 };
            InitializeInventory(save);

            Assert.IsTrue(inventory.AddItem("ing_papa", int.MaxValue - 2));
            bool addedOk = inventory.AddItem("ing_papa", 5, out int addedAmount);
            Assert.IsTrue(addedOk, "Debe aceptar la parte que cabe.");
            Assert.AreEqual(2, addedAmount, "Debe reportar solo lo agregado realmente.");
            Assert.AreEqual(int.MaxValue, inventory.GetItemCount("ing_papa"));

            // Persistencia exacta en memoria de save (lo que SaveManager serializa).
            SyncInventoryToSave();
            InventoryItemEntry potato = save.inventory.Find(e => Normalize(e.itemID) == "potato" || Normalize(e.itemID) == "papa");
            Assert.IsNotNull(potato, "El item debe persistir en save.");
            Assert.AreEqual(int.MaxValue, potato.amount);

            // Recarga desde save: conserva cantidades exactas y no duplica.
            Dictionary<string, int> raw = GetPrivateField<Dictionary<string, int>>(inventory, "inventory");
            raw.Clear();
            InvokePrivate(inventory, "LoadFromSaveOrDefaults");
            Assert.AreEqual(int.MaxValue, inventory.GetItemCount("ing_papa"));
            Assert.AreEqual(1, CountSaveEntriesByNormalizedId(save, "ing_papa"));

            // Monedas/reputacion exactas por snapshot/restore.
            BindSaveToEconomy(save);
            economy.RestoreCoinsSnapshot(save.coins);
            economy.RestoreReputationSnapshot(save.reputation);
            Assert.AreEqual(12345, economy.Coins);
            Assert.AreEqual(7, economy.Reputation);
            Assert.AreEqual(12345, save.coins);
            Assert.AreEqual(7, save.reputation);
        }

        private void InitializeInventory(SaveData save)
        {
            saveGo = new GameObject("InventoryHardening_SaveManager");
            saveGo.SetActive(false);
            saveManager = saveGo.AddComponent<SaveManager>();
            saveManager.CurrentSave = save;

            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(instanceField, "No se encontro SaveManager._instance.");
            instanceField.SetValue(null, saveManager);

            inventoryGo = new GameObject("InventoryHardening_Inventory");
            inventoryGo.SetActive(false);
            inventory = inventoryGo.AddComponent<InventoryManager>();
            InvokePrivate(inventory, "LoadFromSaveOrDefaults");
        }

        private SaveData CreateSaveContext(SaveData save)
        {
            saveGo = new GameObject("EconomyHardening_SaveManager");
            saveGo.SetActive(false);
            saveManager = saveGo.AddComponent<SaveManager>();
            saveManager.CurrentSave = save;

            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(instanceField, "No se encontro SaveManager._instance.");
            instanceField.SetValue(null, saveManager);
            return save;
        }

        private void BindSaveToEconomy(SaveData save)
        {
            // Asegura que EconomyManager lea/escriba el save de prueba.
            if (saveManager != null)
            {
                saveManager.CurrentSave = save;
                MethodInfo bind = typeof(EconomyManager).GetMethod(
                    "BindSaveManager", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (bind != null) bind.Invoke(economy, null);
                MethodInfo load = typeof(EconomyManager).GetMethod(
                    "LoadFromSaveData", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (load != null) load.Invoke(economy, new object[] { save });
            }
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, "No se encontro el metodo " + methodName + ".");
            method.Invoke(target, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, "No se encontro el campo " + fieldName + ".");
            field.SetValue(target, value);
        }

        private void SyncInventoryToSave()
        {
            MethodInfo method = typeof(InventoryManager).GetMethod(
                "SyncToSave", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, "No se encontro InventoryManager.SyncToSave.");
            method.Invoke(inventory, null);
        }

        private static string Normalize(string itemID)
        {
            return InventoryManager.NormalizeItemID(itemID);
        }

        private static int CountSaveEntriesByNormalizedId(SaveData save, string itemID)
        {
            string normalized = Normalize(itemID);
            int count = 0;
            foreach (var entry in save.inventory)
            {
                if (entry != null && Normalize(entry.itemID) == normalized) count++;
            }
            return count;
        }

        private static void AssertSaveInventoryHasNoInvalidEntries(SaveData save)
        {
            foreach (var entry in save.inventory)
            {
                Assert.IsNotNull(entry);
                Assert.IsFalse(string.IsNullOrWhiteSpace(entry.itemID));
                Assert.Greater(entry.amount, 0);
            }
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
