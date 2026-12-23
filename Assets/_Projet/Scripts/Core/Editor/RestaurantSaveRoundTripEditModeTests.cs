#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    public class RestaurantSaveRoundTripEditModeTests
    {
        private sealed class MemorySave : SaveManager
        {
            public string Json;
            public override bool SaveGame()
            {
                Json = JsonUtility.ToJson(CurrentSave, true);
                return true;
            }

            public SaveData Reload()
            {
                var read = typeof(SaveManager).GetMethod("ReadSave", BindingFlags.NonPublic | BindingFlags.Static);
                Assert.NotNull(read);
                CurrentSave = (SaveData)read.Invoke(null, new object[] { Json });
                CurrentSave.NormalizeCollections();
                return CurrentSave;
            }
        }

        private GameObject root;
        private MemorySave memory;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("RestaurantSaveMemory");
            root.SetActive(false); // Sin Awake, singleton ni acceso al disco.
            memory = root.AddComponent<MemorySave>();
            memory.CurrentSave = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION };
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(root);

        [Test]
        public void Restaurant_TwoCyclesKeepProgressAndOptions()
        {
            var s = memory.CurrentSave;
            s.coins = 0;
            s.starterItemsGranted = true;
            s.inventory.Add(new InventoryItemEntry { itemID = "ing_papa", amount = 7 });
            s.storedPreparedDishes.Add(new StoredPreparedDishEntry { recipeID = "rec_pan", storageID = "fridge", isFrozen = true });
            s.deliveryCounterDishes.Add(new ReadyDishSaveEntry { recipeID = "rec_sopa", heatLevel = .5f });
            s.hasSavedFurnitureLayout = true;
            s.placedFurniture.Add(new PlacedFurnitureData { furnitureID = "chair_wood", gridX = 13, gridY = 9, rotationDegrees = 270 });
            s.cropPlots.Add(new CropPlotData { plotIndex = 3, gridX = 4, gridY = 8, cropID = "papa",
                isPlanted = true, isFertilized = true, plantTimestampSeconds = 3000000001L });
            s.unlockedExpansions.Add("exp_crops");
            s.quests.Add(new QuestSaveData { questID = "q1", isCompleted = true, currentProgress = 5 });
            s.tutorialCompleted = true;
            s.musicVolume = 0;
            s.sfxVolume = .25f;
            s.targetFrameRate = 30;

            for (int i = 0; i < 2; i++)
            {
                Assert.IsTrue(memory.SaveGame());
                var r = memory.Reload();
                Assert.AreNotSame(s, r);
                Assert.AreEqual(0, r.coins);
                Assert.IsTrue(r.starterItemsGranted);
                Assert.IsTrue(r.inventory.Exists(x => x.itemID == "ing_papa" && x.amount == 7));
                Assert.IsTrue(r.storedPreparedDishes.Exists(x => x.recipeID == "rec_pan" && x.storageID == "fridge" && x.isFrozen));
                Assert.IsTrue(r.deliveryCounterDishes.Exists(x => x.recipeID == "rec_sopa" && x.heatLevel == .5f));
                Assert.IsTrue(r.hasSavedFurnitureLayout);
                Assert.IsTrue(r.placedFurniture.Exists(x => x.furnitureID == "chair_wood" && x.gridX == 13 && x.gridY == 9 && x.rotationDegrees == 270));
                Assert.IsTrue(r.cropPlots.Exists(x => x.plotIndex == 3 && x.gridX == 4 && x.gridY == 8 && x.cropID == "papa"
                    && x.isPlanted && x.isFertilized && x.plantTimestampSeconds == 3000000001L));
                CollectionAssert.AreEqual(new[] { "exp_crops" }, r.unlockedExpansions);
                Assert.IsTrue(r.quests.Exists(x => x.questID == "q1" && x.isCompleted && x.currentProgress == 5));
                Assert.IsTrue(r.tutorialCompleted);
                Assert.AreEqual(0f, r.musicVolume);
                Assert.AreEqual(.25f, r.sfxVolume);
                Assert.AreEqual(30, r.targetFrameRate);
                s = r;
            }
        }

        [Test]
        public void Legacy_MissingAndNullListsBecomeUsable()
        {
            memory.Json = "{\"coins\":4321}";
            var s = memory.Reload();
            s.inventory = null;
            s.placedFurniture = null;
            s.cropPlots = null;
            s.recipeMastery = null;
            s.quests = null;
            s.unlockedExpansions = null;
            s.storedPreparedDishes = null;
            s.deliveryCounterDishes = null;
            s.NormalizeCollections();
            Assert.IsEmpty(s.inventory);
            Assert.IsEmpty(s.placedFurniture);
            Assert.IsEmpty(s.cropPlots);
            Assert.IsEmpty(s.recipeMastery);
            Assert.IsEmpty(s.quests);
            Assert.IsEmpty(s.unlockedExpansions);
            Assert.IsEmpty(s.storedPreparedDishes);
            Assert.IsEmpty(s.deliveryCounterDishes);
            memory.SaveGame();
            Assert.AreEqual(4321, memory.Reload().coins);
        }

        [Test]
        public void Mastery_KeepsLateProductionAndLegacyServicesSeparate()
        {
            var manager = root.AddComponent<RecipeMasteryManager>();
            var hydrate = typeof(RecipeMasteryManager).GetMethod("HydrateRecords", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(hydrate);
            var s = memory.CurrentSave;
            s.recipeMastery.Add(new RecipeMasteryEntry { recipeID = "old", preparationCount = 8 });
            s.recipeMastery.Add(new RecipeMasteryEntry { recipeID = "pan", completedBatches = 6, preparationCount = 6, successfulServings = 3 });
            hydrate.Invoke(manager, new object[] { s });
            s.recipeMastery[1].completedBatches++;
            s.recipeMastery[1].preparationCount++;
            s.recipeMastery.Add(new RecipeMasteryEntry { recipeID = "new", completedBatches = 4, preparationCount = 4 });
            manager.PopulateSaveData(s);
            memory.SaveGame();
            var r = memory.Reload();
            hydrate.Invoke(manager, new object[] { r });
            Assert.AreEqual(3, r.recipeMastery.Count);
            Assert.IsTrue(r.recipeMastery.Exists(x => x.recipeID == "pan" && x.completedBatches == 7 && x.preparationCount == 7));
            Assert.AreEqual(3, manager.GetServings("pan"));
            Assert.AreEqual(8, manager.GetServings("old"));
            Assert.AreEqual(0, manager.GetServings("new"));
            Assert.AreEqual(0, manager.GetStars("new"));
        }
    }
}
#endif
