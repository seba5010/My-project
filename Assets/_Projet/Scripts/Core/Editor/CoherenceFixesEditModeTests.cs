#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-COH-01: coherencia entre misiones, recetas visibles y estaciones canónicas.
    /// Sólo lee assets reales de Resources; no modifica datos ni escenas.
    /// </summary>
    [Category("VDC_COH_01")]
    public class CoherenceFixesEditModeTests
    {
        private static Dictionary<string, RecipeSO> LoadRecipesById()
        {
            var recipes = new Dictionary<string, RecipeSO>(System.StringComparer.OrdinalIgnoreCase);
            foreach (RecipeSO recipe in Resources.LoadAll<RecipeSO>("Recipes"))
            {
                if (recipe == null || string.IsNullOrEmpty(recipe.recipeID)) continue;
                if (!recipes.ContainsKey(recipe.recipeID)) recipes.Add(recipe.recipeID, recipe);
            }
            return recipes;
        }

        private static QuestSO[] LoadQuests()
        {
            return Resources.LoadAll<QuestSO>("Quests");
        }

        [Test]
        public void NoQuestPointsToHiddenRecipe()
        {
            Dictionary<string, RecipeSO> recipes = LoadRecipesById();
            Assert.Greater(recipes.Count, 0, "Deben existir recetas en Resources/Recipes.");

            var offenders = new List<string>();
            foreach (QuestSO quest in LoadQuests())
            {
                if (quest == null || string.IsNullOrWhiteSpace(quest.targetID)) continue;
                if (!recipes.TryGetValue(quest.targetID, out RecipeSO recipe)) continue;
                if (RecipeManager.IsHiddenInV1(recipe) || recipe.hiddenInV1)
                    offenders.Add($"{quest.questID} -> {recipe.recipeID}");
            }

            Assert.IsEmpty(offenders, "Misiones que apuntan a recetas hiddenInV1: " + string.Join(", ", offenders));
        }

        [Test]
        public void CookDishesQuestsMeetRecipeUnlockLevel()
        {
            Dictionary<string, RecipeSO> recipes = LoadRecipesById();
            QuestSO[] quests = LoadQuests();
            Assert.Greater(quests.Length, 0, "Deben existir misiones en Resources/Quests.");

            var issues = new List<string>();
            int cookDishQuests = 0;
            foreach (QuestSO quest in quests)
            {
                if (quest == null || quest.questType != QuestType.CookDishes) continue;
                cookDishQuests++;
                if (string.IsNullOrWhiteSpace(quest.targetID) ||
                    !recipes.TryGetValue(quest.targetID, out RecipeSO recipe))
                {
                    issues.Add($"{quest.questID}: receta objetivo inexistente '{quest.targetID}'");
                    continue;
                }
                if (quest.requiredLevel < recipe.unlockLevel)
                {
                    issues.Add($"{quest.questID}: requiredLevel {quest.requiredLevel} < unlockLevel {recipe.unlockLevel} ({recipe.recipeID})");
                }
            }

            Assert.Greater(cookDishQuests, 0, "Deben existir misiones CookDishes.");
            Assert.IsEmpty(issues, "Misiones CookDishes con nivel insuficiente: " + string.Join("; ", issues));
        }

        [Test]
        public void ChurrascaQuesoCabraUsesParrilla()
        {
            RecipeSO churrasca = Resources.Load<RecipeSO>("Recipes/rec_churrasca_queso_cabra");
            Assert.IsNotNull(churrasca, "Falta el asset Resources/Recipes/rec_churrasca_queso_cabra.asset.");
            Assert.AreEqual(StationType.Parrilla, churrasca.requiredStation,
                "rec_churrasca_queso_cabra debe exigir Parrilla (valor 1).");
            Assert.AreEqual(1, (int)churrasca.requiredStation);
        }
    }
}
#endif
