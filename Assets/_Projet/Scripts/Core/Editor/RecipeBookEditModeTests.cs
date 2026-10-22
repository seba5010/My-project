#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.UI;
namespace VillaDelChef.EditorTests
{
    public class RecipeBookEditModeTests
    {
        [Test]
        public void Favorites_SaveWithJsonUtility()
        {
            SaveData old = new SaveData();
            old.recipeBookFavorites.Add("rec_empanada_pino");
            SaveData restored=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(old));
            Assert.IsNotNull(restored.recipeBookFavorites);
            Assert.IsTrue(restored.recipeBookFavorites.Contains("rec_empanada_pino"));
        }
        [Test]
        public void Recetario_MustHaveThreePhoneViews()
        {
            Assert.IsTrue(System.Enum.IsDefined(typeof(PhoneUIController.View),"Recetario"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(PhoneUIController.View),"RecetaPagina"));
            Assert.IsTrue(System.Enum.IsDefined(typeof(PhoneUIController.View),"RecetarioLaboratorio"));
        }
        [Test]
        public void UIArtworkLoadedByResources()
        {
            var paths=new[] {"icon_app_recipebook","recipe_page_paper","recipe_fragment","recipe_locked","recipe_open_book"};
            foreach(string name in paths)
                Assert.IsNotNull(Resources.Load<Sprite>("UI/Phone/RecipeBook/"+name), "Falta " + name);
        }
    }
}
#endif
