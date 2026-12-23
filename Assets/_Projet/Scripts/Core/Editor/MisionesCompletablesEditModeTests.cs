#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class MisionesCompletablesEditModeTests
    {
        [Test]
        public void TodasLasMisionesDeDescubrirRecetaExperimentandoApuntanARecipeIDExistente()
        {
            QuestSO[] allQuests = Resources.LoadAll<QuestSO>("Quests");
            Assert.Greater(allQuests.Length, 0, "No se encontraron misiones en Resources/Quests");

            for (int i = 0; i < allQuests.Length; i++)
            {
                QuestSO quest = allQuests[i];
                if (quest == null) continue;
                if (quest.questType != QuestType.DescubrirRecetaExperimentando) continue;

                Assert.IsFalse(string.IsNullOrEmpty(quest.targetID),
                    quest.questID + ": DescubrirRecetaExperimentando requiere targetID con recipeID, pero está vacío.");

                RecipeSO recipe = Resources.Load<RecipeSO>("Recipes/" + quest.targetID);
                Assert.IsNotNull(recipe,
                    quest.questID + ": targetID '" + quest.targetID + "' no existe como receta en Resources/Recipes.");
            }
        }
    }
}
#endif
