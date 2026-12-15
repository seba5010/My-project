#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.EditorTools;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    public class StoryQuestGeneratorEditModeTests
    {
        private const string QuestsFolder = "Assets/_Projet/Resources/Quests";

        private static readonly string[] ExpectedStoryQuestIDs =
        {
            "story_01_abrir",
            "story_02_completo",
            "story_03_elena",
            "story_04_huerta",
            "story_05_tomas",
            "story_06_reputacion",
            "story_07_bruno",
            "story_08_sofia",
            "story_09_ampliar",
            "story_10_lucas",
            "story_11_maestria",
            "story_12_marina",
            "story_13_amelia",
            "story_14_arcos",
            "story_15_gran_cena"
        };

        [Test]
        public void GenerateStoryQuests_CreatesValidStoryColumnAndReferences()
        {
            StoryQuestGenerator.GenerateStoryQuests();

            var storyQuests = new List<QuestSO>(ExpectedStoryQuestIDs.Length);
            foreach (string storyID in ExpectedStoryQuestIDs)
            {
                string assetPath = $"{QuestsFolder}/{storyID}.asset";
                QuestSO quest = AssetDatabase.LoadAssetAtPath<QuestSO>(assetPath);
                Assert.IsNotNull(quest, $"Debe existir el asset de historia {assetPath}.");
                Assert.AreEqual(storyID, quest.questID, $"questID no coincide en {assetPath}.");
                Assert.AreEqual(QuestCategory.Historia, quest.category, $"La misión {storyID} debe tener categoría Historia.");
                storyQuests.Add(quest);
            }

            Assert.AreEqual(15, storyQuests.Count, "Deben existir exactamente 15 misiones de Historia (story_01 a story_15).");

            QuestSO[] allQuests = Resources.LoadAll<QuestSO>("Quests");
            var allQuestIDs = new HashSet<string>();
            foreach (QuestSO quest in allQuests)
            {
                if (quest != null && !string.IsNullOrEmpty(quest.questID))
                {
                    allQuestIDs.Add(quest.questID);
                }
            }

            foreach (QuestSO storyQuest in storyQuests)
            {
                allQuestIDs.Add(storyQuest.questID);
            }

            // Verificar que cada prerrequisito apunta a un questID existente.
            foreach (QuestSO quest in allQuests.Concat(storyQuests).Distinct())
            {
                if (quest == null || quest.prerequisiteQuestIDs == null)
                {
                    continue;
                }

                foreach (string prereqID in quest.prerequisiteQuestIDs)
                {
                    if (string.IsNullOrEmpty(prereqID))
                    {
                        continue;
                    }

                    Assert.IsTrue(
                        allQuestIDs.Contains(prereqID),
                        $"La misión '{quest.questID}' tiene un prerrequisito inexistente: '{prereqID}'.");
                }
            }

            // Verificar que no hay dos misiones de Historia con el mismo sortOrder.
            var seenSortOrders = new HashSet<int>();
            foreach (QuestSO storyQuest in storyQuests)
            {
                Assert.IsTrue(
                    seenSortOrders.Add(storyQuest.sortOrder),
                    $"sortOrder duplicado ({storyQuest.sortOrder}) en misión de Historia '{storyQuest.questID}'.");
            }

            // Verificar que requiredLevel es no decreciente según sortOrder.
            List<QuestSO> orderedStory = storyQuests.OrderBy(q => q.sortOrder).ToList();
            for (int i = 1; i < orderedStory.Count; i++)
            {
                QuestSO prev = orderedStory[i - 1];
                QuestSO curr = orderedStory[i];
                Assert.GreaterOrEqual(
                    curr.requiredLevel,
                    prev.requiredLevel,
                    $"requiredLevel decrece entre '{prev.questID}' (nivel {prev.requiredLevel}) y '{curr.questID}' (nivel {curr.requiredLevel}).");
            }

            // Verificar objetivos de story_02 y story_04 y existencia de sus assets en Resources.
            QuestSO story02 = storyQuests.First(q => q.questID == "story_02_completo");
            Assert.AreEqual("rec_completo_italiano", story02.targetID, "story_02_completo debe apuntar a rec_completo_italiano.");

            QuestSO story04 = storyQuests.First(q => q.questID == "story_04_huerta");
            Assert.AreEqual("crop_tomate", story04.targetID, "story_04_huerta debe apuntar a crop_tomate.");

            RecipeSO[] allRecipes = Resources.LoadAll<RecipeSO>("Recipes");
            bool completoExists = allRecipes.Any(r => r != null && r.recipeID == "rec_completo_italiano");
            Assert.IsTrue(completoExists, "Debe existir una receta con recipeID 'rec_completo_italiano' en Resources/Recipes.");

            CropSO[] allCrops = Resources.LoadAll<CropSO>("Crops");
            bool tomateExists = allCrops.Any(c => c != null && c.cropID == "crop_tomate");
            Assert.IsTrue(tomateExists, "Debe existir un cultivo con cropID 'crop_tomate' en Resources/Crops.");
        }
    }
}
#endif
