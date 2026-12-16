#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.EditorTools;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L3-09-APLICAR: valida la tabla del Recetario V1 y el filtro de recetas ocultas.
    /// No modifica assets reales: solo lee la tabla estática y usa RecipeSO en memoria.
    /// </summary>
    [Category("VDC_L3_09_RECETARIO")]
    public class RecipeBookV1EditModeTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in created) if (o != null) Object.DestroyImmediate(o);
            created.Clear();
        }

        private RecipeSO MakeRecipe(string id, bool hidden)
        {
            var r = ScriptableObject.CreateInstance<RecipeSO>();
            r.recipeID = id;
            r.recipeName = id;
            r.hiddenInV1 = hidden;
            created.Add(r);
            return r;
        }

        [Test]
        public void LevelTable_MapsPebreToLevel2_AndCostillarToLevel20()
        {
            Assert.AreEqual(22, RecipeBookV1Applier.UnlockLevels.Count, "La curva aprobada tiene 22 filas.");
            Assert.AreEqual(2, RecipeBookV1Applier.UnlockLevels["rec_pebre"]);
            Assert.AreEqual(20, RecipeBookV1Applier.UnlockLevels["rec_costillar_de_cerdo"]);
            Assert.AreEqual(1, RecipeBookV1Applier.UnlockLevels["rec_completo_italiano"]);
            Assert.AreEqual(16, RecipeBookV1Applier.UnlockLevels["rec_pastel_choclo"]);
        }

        [Test]
        public void LevelTable_CoversEveryLevelFrom1To20_WithThreeOpeners()
        {
            var perLevel = new Dictionary<int, int>();
            foreach (var pair in RecipeBookV1Applier.UnlockLevels)
                perLevel[pair.Value] = (perLevel.TryGetValue(pair.Value, out int n) ? n : 0) + 1;
            Assert.AreEqual(3, perLevel[1], "Nivel 1 abre con tres platos.");
            for (int level = 2; level <= 20; level++)
                Assert.AreEqual(1, perLevel.TryGetValue(level, out int c) ? c : 0, $"Nivel {level} debe sumar un plato.");
        }

        [Test]
        public void HiddenList_HasSixRecipes_NotPresentInLevelCurve()
        {
            Assert.AreEqual(6, RecipeBookV1Applier.HiddenRecipeIds.Count);
            CollectionAssert.Contains(RecipeBookV1Applier.HiddenRecipeIds, "rec_cazuela");
            foreach (string id in RecipeBookV1Applier.HiddenRecipeIds)
                Assert.IsFalse(RecipeBookV1Applier.UnlockLevels.ContainsKey(id), $"{id} no puede estar oculta y en la curva.");
        }

        [Test]
        public void TableIds_ResolveToExistingRecipeAssets()
        {
            var ids = new List<string>(RecipeBookV1Applier.UnlockLevels.Keys);
            ids.AddRange(RecipeBookV1Applier.HiddenRecipeIds);
            foreach (string id in ids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<RecipeSO>($"{RecipeBookV1Applier.RecipesFolder}/{id}.asset");
                Assert.IsNotNull(asset, $"Falta el asset {id}.asset");
            }
        }

        [Test]
        public void ExcludeHiddenInV1_RemovesHiddenRecipes()
        {
            var visible = MakeRecipe("rec_visible_test", false);
            var hidden = MakeRecipe("rec_hidden_test", true);
            var result = RecipeManager.ExcludeHiddenInV1(new List<RecipeSO> { visible, hidden, null });

            Assert.AreEqual(1, result.Count);
            Assert.AreSame(visible, result[0]);
            Assert.IsTrue(RecipeManager.IsHiddenInV1(hidden));
            Assert.IsFalse(RecipeManager.IsHiddenInV1(visible));
            Assert.IsFalse(RecipeManager.IsHiddenInV1(null));
        }

        [Test]
        public void IsRecipeOrderable_RejectsHiddenRecipe_EvenWhenUnlocked()
        {
            var go = new GameObject("RecipeBookV1Test_RecipeManager");
            created.Add(go);
            var manager = go.AddComponent<RecipeManager>();
            var hidden = MakeRecipe("rec_hidden_orderable_test", true);
            manager.allRecipes = new List<RecipeSO> { hidden };
            // Se marca desbloqueada por reflexión para no tocar SaveManager (R19): simula una partida antigua.
            var field = typeof(RecipeManager).GetField("unlockedRecipeIDs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(field, "RecipeManager.unlockedRecipeIDs no encontrado.");
            ((HashSet<string>)field.GetValue(manager)).Add(hidden.recipeID);

            Assert.IsTrue(manager.IsRecipeUnlocked(hidden.recipeID), "El avance guardado se conserva.");
            Assert.IsFalse(manager.IsRecipeOrderable(hidden), "Una receta oculta en V1 no entra en pedidos.");
            CollectionAssert.DoesNotContain(manager.GetAvailableMenuRecipes(), hidden);
        }
    }
}
#endif
