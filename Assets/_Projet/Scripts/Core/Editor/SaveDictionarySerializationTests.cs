using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.Save;
using VillaDelChef.Narrative;
using VillaDelChef.Customers;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Cooking;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;

namespace VillaDelChef.Core.Tests
{
    [TestFixture]
    public class SaveDictionarySerializationTests
    {
        [Test]
        public void SaveData_MerchantRelationshipsAndStoryChapters_SurviveJsonRoundtrip()
        {
            var original = new SaveData();
            original.NormalizeCollections();

            original.merchantRelationships["don_tito"] = 85;
            original.merchantRelationships["dona_elena"] = 92;
            original.merchantStoryChapters["don_tito"] = 4;
            original.workerPolicies["worker_helper_01"] = "PrepFirst";
            original.workerBlockReasons["worker_helper_01"] = 3;

            string json = JsonUtility.ToJson(original, true);
            Assert.IsFalse(string.IsNullOrEmpty(json), "El JSON generado no debe ser nulo ni vacío.");

            var restored = JsonUtility.FromJson<SaveData>(json);
            Assert.IsNotNull(restored, "El objeto deserializado no debe ser nulo.");
            Assert.IsNotNull(restored.merchantRelationships, "merchantRelationships no debe ser nulo.");
            Assert.AreEqual(2, restored.merchantRelationships.Count, "Debe contener exactamente 2 relaciones comerciales.");
            Assert.AreEqual(85, restored.merchantRelationships["don_tito"]);
            Assert.AreEqual(92, restored.merchantRelationships["dona_elena"]);

            Assert.IsNotNull(restored.merchantStoryChapters, "merchantStoryChapters no debe ser nulo.");
            Assert.AreEqual(4, restored.merchantStoryChapters["don_tito"]);

            Assert.IsNotNull(restored.workerPolicies, "workerPolicies no debe ser nulo.");
            Assert.AreEqual("PrepFirst", restored.workerPolicies["worker_helper_01"]);

            Assert.IsNotNull(restored.workerBlockReasons, "workerBlockReasons no debe ser nulo.");
            Assert.AreEqual(3, restored.workerBlockReasons["worker_helper_01"]);
        }

        [Test]
        public void SaveData_NotebookPagesAndStoryEpisodes_SurviveJsonRoundtrip()
        {
            var original = new SaveData();
            original.NormalizeCollections();

            original.notebookPages["vc_nota_01"] = new NotebookPage
            {
                pageId = "vc_nota_01",
                title = "Secretos de la Greda",
                content = "Una crónica sobre la cocción tradicional.",
                isUnlocked = true,
                unlockedDay = 5
            };

            var ep = new StoryEpisodeState
            {
                story_id = "vdc_story_001",
                status = EpisodeStatus.Completed,
                rewardClaimed = true,
                startedTimestampSeconds = 1000,
                completedTimestampSeconds = 2000
            };
            ep.SetFlag("conocio_a_tito", true);
            original.storyEpisodes["vdc_story_001"] = ep;

            string json = JsonUtility.ToJson(original, true);
            var restored = JsonUtility.FromJson<SaveData>(json);

            Assert.IsNotNull(restored.notebookPages);
            Assert.IsTrue(restored.notebookPages.ContainsKey("vc_nota_01"));
            Assert.AreEqual("Secretos de la Greda", restored.notebookPages["vc_nota_01"].title);
            Assert.IsTrue(restored.notebookPages["vc_nota_01"].isUnlocked);

            Assert.IsNotNull(restored.storyEpisodes);
            Assert.IsTrue(restored.storyEpisodes.ContainsKey("vdc_story_001"));
            Assert.AreEqual(EpisodeStatus.Completed, restored.storyEpisodes["vdc_story_001"].status);
            Assert.IsTrue(restored.storyEpisodes["vdc_story_001"].rewardClaimed);
            Assert.IsTrue(restored.storyEpisodes["vdc_story_001"].GetFlag("conocio_a_tito"));
        }

        [Test]
        public void SaveData_RegularCustomers_SurviveJsonRoundtrip()
        {
            var original = new SaveData();
            original.NormalizeCollections();

            var customer = new RegularCustomerProfile
            {
                fictionalCustomerId = "vc_ficticio_carmen_01",
                visitCount = 5,
                lastVisitDay = 12,
                baseArchetype = CustomerArchetype.CriticoGastronomico
            };
            customer.preferredRecipeIds.Add("rec_completo_italiano");
            customer.preferredRecipeIds.Add("rec_humita");
            customer.satisfactionHistory.Add(0.95f);
            customer.satisfactionHistory.Add(1.0f);

            original.regularCustomers["vc_ficticio_carmen_01"] = customer;

            string json = JsonUtility.ToJson(original, true);
            var restored = JsonUtility.FromJson<SaveData>(json);

            Assert.IsNotNull(restored.regularCustomers);
            Assert.IsTrue(restored.regularCustomers.ContainsKey("vc_ficticio_carmen_01"));
            var loadedCustomer = restored.regularCustomers["vc_ficticio_carmen_01"];
            Assert.AreEqual(5, loadedCustomer.visitCount);
            Assert.AreEqual(12, loadedCustomer.lastVisitDay);
            Assert.AreEqual(CustomerArchetype.CriticoGastronomico, loadedCustomer.baseArchetype);
            Assert.AreEqual(2, loadedCustomer.preferredRecipeIds.Count);
            Assert.Contains("rec_completo_italiano", loadedCustomer.preferredRecipeIds);
        }

        [Test]
        public void SaveData_CompositePreAndroidFixture_SurvivesJsonRoundtripWithoutLoss()
        {
            var original = new SaveData();
            original.NormalizeCollections();

            original.coins = 4321;
            original.experience = 987;
            original.level = 7;
            original.reputation = 42;
            original.gameTimeMinutes = 0;
            original.gameDay = 9;
            original.currentDay = 9;
            original.worldClockInitialized = true;
            original.hasStartedGame = true;
            original.selectedPlayerCharacterID = "amaro";
            original.selectedHelperCharacterID = "dafne";
            original.prologueCompleted = true;
            original.customersServedTotal = 88;
            original.inventory.Add(new InventoryItemEntry { itemID = "ing_palta", amount = 12 });
            original.unlockedRecipes.Add("rec_completo_italiano");
            original.unlockedExpansions.Add("expansion_patio");
            original.unlockedMiracles.Add("milagro_cosecha");
            original.miraclePoints = 4;
            original.currentSeason = "primavera";
            original.seasonProgress = 0.75f;
            original.dayOfSeason = 12;

            original.merchantRelationships["don_tito"] = 7;
            original.merchantStoryChapters["don_tito"] = 2;
            original.workerPolicies["worker_helper_01"] = "PrepFirst";
            original.workerBlockReasons["worker_helper_01"] = 3;

            original.placedFurniture.Add(new PlacedFurnitureData
            {
                furnitureID = "table_wood", gridX = 8, gridY = 8,
                rotationDegrees = 90, instanceID = "stable_tbl_1", isDirty = true
            });
            original.quests.Add(new QuestSaveData
            {
                questID = "quest_ready", currentProgress = 2, isCompleted = false,
                merchantID = "don_tito", relationshipChange = 1, merchantArcProgress = 1,
                isAccepted = true
            });
            original.activeCookingStations.Add(new CookingStationSaveEntry
            {
                instanceID = "stove_1", stationID = "station_cocina", gridX = 9, gridY = 1,
                currentRecipeID = "rec_cazuela", currentTimer = 8f, totalTimer = 20f,
                isCooking = true, isReadyToCollect = false, finishTimestampSeconds = 1234
            });
            original.deliveryCounterDishes.Add(new ReadyDishSaveEntry
            {
                recipeID = "rec_completo_italiano", appliedDressingID = "ing_mayonesa",
                dressingTipBonus = 0.1f, heatLevel = 0.8f, slotIndex = 2
            });
            original.kitchenCarriedDishes.Add(new ReadyDishSaveEntry
            {
                recipeID = "rec_humita", slotIndex = 1, heatLevel = 1f
            });
            original.recipeMastery.Add(new RecipeMasteryEntry
            {
                recipeID = "rec_completo_italiano", completedBatches = 4,
                successfulServings = 9, preparationCount = 12, masteryStars = 3
            });
            original.cropPlots.Add(new CropPlotData
            {
                plotIndex = 1, gridX = 4, gridY = 3, cropID = "crop_tomate",
                isPlanted = true, isFertilized = true, plantTimestampSeconds = 777
            });
            original.vendors.Add(new VendorSaveData
            {
                vendorID = "don_tito", nextRestockTimestampSeconds = 999,
                stock = new List<VendorStockSaveEntry>
                {
                    new VendorStockSaveEntry { itemID = "ing_tomate", currentStock = 6 }
                }
            });
            original.craftingStations.Add(new CraftingStationSaveEntry
            {
                instanceID = "craft_1", stationID = "station_molino", stationType = "Molino",
                totalDuration = 12f, gridX = 21, gridY = 5, currentCraftID = "craft_harina",
                remainingTime = 4f, isReadyToCollect = true
            });
            original.applianceJobs.Add(new ApplianceJobSaveEntry
            {
                instanceID = "appliance_1", gridX = 22, gridY = 5,
                family = "Microondas", operationID = "reheat", inputID = "rec_humita",
                outputID = "rec_humita", totalSeconds = 5f, finishUtc = 456, isReady = false
            });
            original.coldStorageInventory.Add(new ColdStorageItemEntry
            {
                itemID = "ing_palta", amount = 3, isFrozen = true, storedTimestampSeconds = 888
            });
            original.storedPreparedDishes.Add(new StoredPreparedDishEntry
            {
                storageID = "storage_1", recipeID = "rec_humita", isFrozen = false,
                heatLevel = 0.5f, storedTimestampSeconds = 889
            });
            original.perishableTrackers.Add(new PerishableTrackerEntry
            {
                itemID = "ing_palta", freshnessTimerSeconds = 120f, lastUpdateTimestampSeconds = 890
            });
            original.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "order_1", itemID = "ing_tomate", itemName = "Tomate",
                quantity = 2, totalPaid = 40, orderedAtUtc = 1000, availableAtUtc = 1120,
                deliveryMode = PhoneDeliveryMode.Directo, status = PhoneOrderStatus.EnCamino
            });
            original.phoneCartItems.Add(new PhoneCartLine("ing_palta", 5));
            original.phoneChatMessages.Add(new PhoneChatMessage
            {
                messageID = "msg_1", threadID = "thread_don_tito", senderID = "don_tito",
                body = "Hola, vecino.", createdAtUtc = 1234, isPlayerMessage = false,
                localOnly = true
            });

            var episode = new StoryEpisodeState
            {
                story_id = "vdc_story_001", status = EpisodeStatus.Completed,
                rewardClaimed = true, startedTimestampSeconds = 1000,
                completedTimestampSeconds = 2000
            };
            episode.SetFlag("conocio_a_tito", true);
            original.storyEpisodes["vdc_story_001"] = episode;
            original.notebookPages["vc_nota_01"] = new NotebookPage
            {
                pageId = "vc_nota_01", title = "Greda", content = "Crónica de barro.",
                isUnlocked = true, unlockedDay = 5
            };
            var customer = new RegularCustomerProfile
            {
                fictionalCustomerId = "vc_ficticio_carmen_01",
                visitCount = 5, lastVisitDay = 12,
                baseArchetype = CustomerArchetype.CriticoGastronomico
            };
            customer.preferredRecipeIds.Add("rec_completo_italiano");
            original.regularCustomers["vc_ficticio_carmen_01"] = customer;

            string json = JsonUtility.ToJson(original, true);
            var restored = JsonUtility.FromJson<SaveData>(json);
            restored.NormalizeCollections();

            Assert.AreEqual(4321, restored.coins);
            Assert.AreEqual(0, restored.gameTimeMinutes);
            Assert.AreEqual(9, restored.gameDay);
            Assert.IsTrue(restored.worldClockInitialized);
            Assert.AreEqual("dafne", restored.selectedHelperCharacterID);
            Assert.AreEqual(1, restored.inventory.Count);
            Assert.AreEqual(12, restored.inventory[0].amount);
            Assert.AreEqual(1, restored.placedFurniture.Count);
            Assert.AreEqual("stable_tbl_1", restored.placedFurniture[0].instanceID);
            Assert.AreEqual(1, restored.quests.Count);
            Assert.AreEqual(2, restored.quests[0].currentProgress);
            Assert.AreEqual(1, restored.activeCookingStations.Count);
            Assert.AreEqual(8f, restored.activeCookingStations[0].currentTimer, 0.01f);
            Assert.AreEqual(1, restored.deliveryCounterDishes.Count);
            Assert.AreEqual(1, restored.recipeMastery.Count);
            Assert.AreEqual(3, restored.recipeMastery[0].masteryStars);
            Assert.AreEqual(1, restored.cropPlots.Count);
            Assert.AreEqual("crop_tomate", restored.cropPlots[0].cropID);
            Assert.AreEqual(1, restored.vendors.Count);
            Assert.AreEqual(6, restored.vendors[0].stock[0].currentStock);
            Assert.AreEqual(1, restored.craftingStations.Count);
            Assert.AreEqual(1, restored.applianceJobs.Count);
            Assert.AreEqual(1, restored.coldStorageInventory.Count);
            Assert.AreEqual(1, restored.storedPreparedDishes.Count);
            Assert.AreEqual(1, restored.perishableTrackers.Count);
            Assert.AreEqual(1, restored.phoneShopOrders.Count);
            Assert.AreEqual(2, restored.phoneShopOrders[0].quantity);
            Assert.AreEqual(1, restored.phoneCartItems.Count);
            Assert.AreEqual(5, restored.phoneCartItems[0].quantity);
            Assert.AreEqual(1, restored.phoneChatMessages.Count);
            Assert.AreEqual(7, restored.merchantRelationships["don_tito"]);
            Assert.AreEqual(2, restored.merchantStoryChapters["don_tito"]);
            Assert.AreEqual("PrepFirst", restored.workerPolicies["worker_helper_01"]);
            Assert.AreEqual(3, restored.workerBlockReasons["worker_helper_01"]);
            Assert.AreEqual(EpisodeStatus.Completed, restored.storyEpisodes["vdc_story_001"].status);
            Assert.IsTrue(restored.storyEpisodes["vdc_story_001"].GetFlag("conocio_a_tito"));
            Assert.AreEqual("Greda", restored.notebookPages["vc_nota_01"].title);
            Assert.AreEqual(5, restored.regularCustomers["vc_ficticio_carmen_01"].visitCount);
            Assert.AreEqual(4, restored.miraclePoints);
            Assert.AreEqual("primavera", restored.currentSeason);
        }

        [Test]
        public void SaveData_RestaurantIdentityMetrics_SurvivesJsonRoundtrip()
        {
            var original = new SaveData();
            original.NormalizeCollections();

            original.restaurantIdentity.dominantStyle = RestaurantStyle.Tradicional;
            original.restaurantIdentity.title = "Sabores Ancestrales de Vicuña";
            original.restaurantIdentity.unlockedDecorIds.Add("decor_clay_pot_display");
            original.restaurantIdentity.metrics["traditionalRecipesRatio"] = 0.85f;
            original.restaurantIdentity.metrics["fastRecipesRatio"] = 0.15f;
            original.restaurantIdentity.metrics["totalDishesServed"] = 120f;
            original.restaurantIdentity.metrics["avgServiceTimeMinutes"] = 4.2f;

            string json = JsonUtility.ToJson(original, true);
            Assert.IsFalse(string.IsNullOrEmpty(json), "El JSON generado no debe estar vacío.");

            var restored = JsonUtility.FromJson<SaveData>(json);
            Assert.IsNotNull(restored, "SaveData restaurado no debe ser nulo.");
            Assert.IsNotNull(restored.restaurantIdentity, "restaurantIdentity no debe ser nulo.");
            Assert.AreEqual(RestaurantStyle.Tradicional, restored.restaurantIdentity.dominantStyle);
            Assert.AreEqual("Sabores Ancestrales de Vicuña", restored.restaurantIdentity.title);
            Assert.AreEqual(1, restored.restaurantIdentity.unlockedDecorIds.Count);
            Assert.AreEqual("decor_clay_pot_display", restored.restaurantIdentity.unlockedDecorIds[0]);

            Assert.IsNotNull(restored.restaurantIdentity.metrics, "metrics no debe ser nulo tras deserializar.");
            Assert.AreEqual(4, restored.restaurantIdentity.metrics.Count, "Debe contener las 4 métricas serializadas.");
            Assert.AreEqual(0.85f, restored.restaurantIdentity.metrics["traditionalRecipesRatio"], 0.001f);
            Assert.AreEqual(0.15f, restored.restaurantIdentity.metrics["fastRecipesRatio"], 0.001f);
            Assert.AreEqual(120f, restored.restaurantIdentity.metrics["totalDishesServed"], 0.001f);
            Assert.AreEqual(4.2f, restored.restaurantIdentity.metrics["avgServiceTimeMinutes"], 0.001f);
        }

        [Test]
        public void SaveData_NormalizeCollections_InitializesServiceLists()
        {
            // Servicio en curso: un save viejo puede traer estas listas nulas y
            // reventar al restaurar mesas, superficies o comensales en espera.
            var legacy = new SaveData
            {
                waitingDiners = null,
                tableServings = null,
                surfaceSlotHosts = null
            };

            legacy.NormalizeCollections();

            Assert.IsNotNull(legacy.waitingDiners, "waitingDiners debe quedar inicializado (comensales en espera).");
            Assert.IsNotNull(legacy.tableServings, "tableServings debe quedar inicializado (mesas con servicio).");
            Assert.IsNotNull(legacy.surfaceSlotHosts, "surfaceSlotHosts debe quedar inicializado (superficies).");
        }
    }
}
