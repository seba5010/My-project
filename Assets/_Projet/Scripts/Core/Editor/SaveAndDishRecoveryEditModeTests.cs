#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class SaveAndDishRecoveryEditModeTests
    {
        private string savePath;
        private GameObject host;
        private SaveManager manager;

        [SetUp]
        public void SetUp()
        {
            string directory = Path.Combine(Path.GetTempPath(), "VDC_Recovery_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            savePath = Path.Combine(directory, "save.json");
            SaveManager.SetSaveFilePathForTests(savePath);
            host = new GameObject("RecoveryTest");
            host.SetActive(false);
            manager = host.AddComponent<SaveManager>();
        }

        [TearDown]
        public void TearDown()
        {
            SaveManager.ClearSaveFilePathForTests();
            UnityEngine.Object.DestroyImmediate(host);
            Directory.Delete(Path.GetDirectoryName(savePath), true);
        }

        [TestCase("{}")]
        [TestCase("{\"saveVersion\":16,\"economyPriceVersion\":1,\"lastSaveTimestampSeconds\":123}")]
        [TestCase("{\"hasStartedGame\":true,\"inventory\":[],\"other\":{\"coins\":42}}")]
        public void EmptyPrimary_RestoresBackup_AndPreservesItThroughNextSave(string primary)
        {
            File.WriteAllText(savePath, primary);
            File.WriteAllText(savePath + ".bak", JsonUtility.ToJson(new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION, economyPriceVersion = 1, coins = 765
            }));
            byte[] before = File.ReadAllBytes(savePath + ".bak");

            manager.LoadOrCreateData();

            Assert.IsTrue(manager.RestoredFromBackup);
            Assert.AreEqual(765, manager.CurrentSave.coins);
            Assert.IsTrue(manager.SaveGame());
            CollectionAssert.AreEqual(before, File.ReadAllBytes(savePath + ".bak"));
            Assert.AreEqual(765, JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath)).coins);
        }

        [Test]
        public void EmptyPrimary_MigratesLegacyBackupWithoutRotatingIt()
        {
            const string legacy = "{\"currentDay\":9,\"coins\":543,\"economyPriceVersion\":1}";
            File.WriteAllText(savePath, "{}");
            File.WriteAllText(savePath + ".bak", legacy);
            manager.LoadOrCreateData();

            Assert.AreEqual(543, manager.CurrentSave.coins);
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, manager.CurrentSave.saveVersion);
            Assert.AreEqual(legacy, File.ReadAllText(savePath + ".bak"));
            Assert.AreEqual(543, JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath)).coins);
        }

        [Test]
        public void VersionlessZeroBalance_IsMigrated_AndLaterEmptyPrimaryCannotReplaceBackup()
        {
            const string legacy = "{\"coins\":0,\"economyPriceVersion\":1}";
            File.WriteAllText(savePath, legacy);
            manager.LoadOrCreateData();
            Assert.AreEqual(0, manager.CurrentSave.coins);
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, manager.CurrentSave.saveVersion);
            Assert.AreEqual(legacy, File.ReadAllText(savePath + ".bak"));

            File.WriteAllText(savePath, "{}");
            Assert.IsTrue(manager.SaveGame());
            Assert.AreEqual(legacy, File.ReadAllText(savePath + ".bak"));
        }

        [Test]
        public void Restore_IncludingCarriedOverflow_AndReturn_AreSilent()
        {
            var counter = host.AddComponent<DeliveryCounter>();
            counter.counterLevel = 1;
            var data = new SaveData();
            for (int i = 0; i < counter.GetEffectiveCapacity(); i++)
                data.deliveryCounterDishes.Add(new ReadyDishSaveEntry { recipeID = "rec_completo_italiano" });
            data.kitchenCarriedDishes.Add(new ReadyDishSaveEntry { recipeID = "rec_completo_italiano" });

            var events = new List<object>();
            GameEvents.OnDishReady += events.Add;
            try
            {
                counter.RestoreFromSave(data);
                Assert.AreEqual(3, counter.readyDishes.Count);
                var returned = counter.TakeSpecificDish(counter.readyDishes[0]);
                counter.ForceAddOverflowDish(returned);
                Assert.AreEqual(3, counter.readyDishes.Count);
                Assert.IsEmpty(events);
            }
            finally { GameEvents.OnDishReady -= events.Add; }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void NewDish_AnnouncedOnce_EvenIfReturned(bool overflow)
        {
            var counter = host.AddComponent<DeliveryCounter>();
            var dish = new GameObject("NewDish").AddComponent<DishInstance>();
            dish.transform.SetParent(host.transform);
            dish.Setup(Resources.Load<RecipeSO>("Recipes/rec_completo_italiano"));
            var events = new List<object>();
            GameEvents.OnDishReady += events.Add;
            try
            {
                if (overflow) counter.ForceAddOverflowDish(dish);
                else Assert.IsTrue(counter.AddDish(dish));
                CollectionAssert.AreEqual(new object[] { dish }, events);
                Assert.AreSame(dish, counter.TakeSpecificDish(dish));
                Assert.IsTrue(counter.AddDish(dish));
                Assert.AreEqual(1, events.Count);
            }
            finally { GameEvents.OnDishReady -= events.Add; }
        }
    }
}
#endif
