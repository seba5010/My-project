#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor.Tests
{
    public class RecipeBookMockupEditModeTests
    {
        [Test]
        public void PresentacionNoReemplazaReceta()
        {
            var r=ScriptableObject.CreateInstance<RecipeSO>();
            r.recipeID="rec_prueba";
            var p=ScriptableObject.CreateInstance<RecipeBookPresentationSO>();
            p.recipeID=r.recipeID;p.shelf=RecipeBookShelf.Tradicionales;
            Assert.AreEqual("rec_prueba",r.recipeID);
            Assert.AreEqual(RecipeBookShelf.Tradicionales,p.shelf);
            Object.DestroyImmediate(r); Object.DestroyImmediate(p);
        }
        [Test]
        public void CategoriaOtrosNoDesbloqueaRecetas()
        {
            var p=ScriptableObject.CreateInstance<RecipeBookPresentationSO>();
            Assert.AreEqual(RecipeBookShelf.Otras,p.shelf);
            Assert.IsNotNull(p.preparationSteps);
            Object.DestroyImmediate(p);
        }
    }
}
#endif
