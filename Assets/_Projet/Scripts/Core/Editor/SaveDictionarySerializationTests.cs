using NUnit.Framework;
using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.Save;
using VillaDelChef.Narrative;
using VillaDelChef.Customers;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.ScriptableObjects;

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
    }
}
