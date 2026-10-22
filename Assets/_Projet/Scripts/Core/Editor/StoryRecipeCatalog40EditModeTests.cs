#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_STORY_40")]
    public sealed class StoryRecipeCatalog40EditModeTests
    {
        [Test]
        public void Catalog_HasFortyUniqueStoryAndRecipeIds()
        {
            StoryRecipeCatalog40.ClearCacheForTests();
            Assert.IsTrue(StoryRecipeCatalog40.TryLoad(out StoryRecipePack40 pack));
            Assert.AreEqual(40, pack.stories.Length);
            HashSet<string> storyIds = new HashSet<string>();
            HashSet<string> recipeIds = new HashSet<string>();
            foreach (StoryRecipeEpisode40 story in pack.stories)
            {
                Assert.IsTrue(storyIds.Add(story.story_id), "Historia duplicada: " + story.story_id);
                Assert.IsTrue(recipeIds.Add(story.recipe.recipe_id), "Receta duplicada: " + story.recipe.recipe_id);
                Assert.IsNotEmpty(story.narrative.dialogue_order);
                Assert.IsNotEmpty(story.narrative.dialogue_success);
            }
        }

        [Test]
        public void Catalog_RecipesResolveToExistingScriptableObjects()
        {
            Assert.IsTrue(StoryRecipeCatalog40.TryLoad(out StoryRecipePack40 pack));
            foreach (StoryRecipeEpisode40 story in pack.stories)
            {
                var recipe = StoryRecipeCatalog40.ResolveRecipe(story);
                Assert.IsNotNull(recipe, "RecipeSO no encontrada: " + story.recipe.recipe_id);
                Assert.AreEqual(story.recipe.recipe_id, recipe.recipeID);
                Assert.IsNull(recipe.outputIngredient, "Historia vinculada a receta intermedia");
            }
        }
    }
}
#endif
