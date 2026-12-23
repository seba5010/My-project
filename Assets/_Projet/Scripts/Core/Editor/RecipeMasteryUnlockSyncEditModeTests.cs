#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    // Inventario y maestría sincronizan incluso en EditMode. Aislar la partida abierta.
    public sealed class RecipeTestSave : SaveManager
    {
        public override SaveData CurrentSave { get; set; } = new SaveData();
        public override SaveData SaveData => CurrentSave;
        public override void MarkDirty() => isSaveDirty = true;
        public override bool SaveGame() => true;
    }

    public sealed class RecipeMasteryUnlockSyncEditModeTests
    {
        private readonly List<Object> created = new List<Object>();
        private List<CookingStation> savedStations;
        private object previousSave, previousRecipes, previousMastery;

        [SetUp]
        public void SetUp()
        {
            savedStations = new List<CookingStation>(CookingStation.allActiveStations);
            CookingStation.allActiveStations.Clear();
            previousSave = SetStatic(typeof(SaveManager), "_instance", CreateManager<RecipeTestSave>("TestSave"));
            previousRecipes = SetStatic(typeof(RecipeManager), "_instance", CreateManager<RecipeManager>("EmptyRecipes"));
            previousMastery = SetStatic(typeof(RecipeMasteryManager), "_instance", null);
        }

        [TearDown]
        public void TearDown()
        {
            CookingStation.allActiveStations.Clear();
            if (savedStations != null) CookingStation.allActiveStations.AddRange(savedStations);
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
            SetStatic(typeof(RecipeManager), "_instance", previousRecipes);
            SetStatic(typeof(RecipeMasteryManager), "_instance", previousMastery);
            SetStatic(typeof(SaveManager), "_instance", previousSave);
        }

        private static object SetStatic(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"No se encontró el campo estático '{fieldName}'.");
            var previous = field.GetValue(null);
            field.SetValue(null, value);
            return previous;
        }

        private static T GetPrivateField<T>(object instance, string fieldName) where T : class
        {
            FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"No se encontró el campo privado '{fieldName}'.");
            return field.GetValue(instance) as T;
        }

        private T CreateManager<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            created.Add(go);
            var component = go.AddComponent<T>();
            return component;
        }

        private RecipeSO MakeRecipe(string id, StationType station = StationType.Cocina, int unlockLevel = 1)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = id;
            recipe.recipeName = id;
            recipe.requiredStation = station;
            recipe.unlockLevel = unlockLevel;
            recipe.discoveryMode = RecipeDiscoveryMode.Automatico;
            recipe.requiredIngredients = new List<IngredientRequirement>();
            created.Add(recipe);
            return recipe;
        }

        private CookingStation CreateActiveStation(StationType type)
        {
            var go = new GameObject($"Station_{type}");
            created.Add(go);
            var station = go.AddComponent<CookingStation>();
            station.stationType = type;
            CookingStation.allActiveStations.Add(station);
            return station;
        }

        [Test]
        public void EvaluateMasteryUnlocks_Silencioso_SincronizaSinMarcarRecetaConocidaComoNueva()
        {
            var prereq = MakeRecipe("rec_prereq");
            var dependent = MakeRecipe("rec_dep");
            dependent.requiredMasteryRecipeID = prereq.recipeID;
            dependent.requiredMasteryStars = 2;

            var recipeManager = CreateManager<RecipeManager>("RM");
            SetStatic(typeof(RecipeManager), "_instance", recipeManager);
            recipeManager.allRecipes = new List<RecipeSO> { prereq, dependent };
            var unlocked = GetPrivateField<HashSet<string>>(recipeManager, "unlockedRecipeIDs");
            unlocked.Clear();
            unlocked.Add(prereq.recipeID);
            typeof(RecipeManager).GetProperty("IsInitialized").SetValue(recipeManager, true);

            var mastery = CreateManager<RecipeMasteryManager>("MM");
            SetStatic(typeof(RecipeMasteryManager), "_instance", mastery);
            var save = new SaveData();
            save.recipeMastery.Add(new RecipeMasteryEntry { recipeID = prereq.recipeID, successfulServings = 8, preparationCount = 8 });
            mastery.LoadFromSaveData(save);

            // LoadFromSaveData debe sincronizar dependencia por maestría sin necesidad de anunciar.
            Assert.That(recipeManager.IsRecipeUnlocked(dependent.recipeID), Is.True,
                "La receta dependiente por maestría debe desbloquearse al sincronizar carga.");
            Assert.That(recipeManager.IsRecipeUnlocked(prereq.recipeID), Is.True,
                "Una receta ya conocida no debe perderse al re-evaluar desbloqueos.");

            // Llamada repetida no debe duplicar ni romper estado.
            recipeManager.EvaluateMasteryUnlocks(false);
            Assert.That(recipeManager.IsRecipeUnlocked(dependent.recipeID), Is.True);
        }

        [Test]
        public void EvaluateMasteryUnlocks_NoAnunciaNiDesbloqueaAntesDeInicializar()
        {
            var recipe = MakeRecipe("rec_lvl1");
            var recipeManager = CreateManager<RecipeManager>("RM_NotInit");
            SetStatic(typeof(RecipeManager), "_instance", recipeManager);
            recipeManager.allRecipes = new List<RecipeSO> { recipe };
            var unlocked = GetPrivateField<HashSet<string>>(recipeManager, "unlockedRecipeIDs");
            unlocked.Clear();

            // Sin inicializar: no debe tocar estado (evita falsos positivos en carga temprana).
            recipeManager.EvaluateMasteryUnlocks(false);

            Assert.That(recipeManager.IsRecipeUnlocked(recipe.recipeID), Is.False,
                "No debe desbloquear recetas antes de que RecipeManager termine su carga inicial.");
        }

        [Test]
        public void RecordSuccessfulServing_PersisteYSeRehidrataSinDuplicarToken()
        {
            var mastery = CreateManager<RecipeMasteryManager>("MM_Persist");
            SetStatic(typeof(RecipeMasteryManager), "_instance", mastery);
            mastery.LoadFromSaveData(new SaveData());

            bool first = mastery.RecordSuccessfulServing("rec_pan", "order_1");
            bool duplicate = mastery.RecordSuccessfulServing("rec_pan", "order_1");
            bool second = mastery.RecordSuccessfulServing("rec_pan", "order_2");

            Assert.That(first, Is.True);
            Assert.That(duplicate, Is.False, "El mismo token de servicio no debe sumar estrellas dos veces.");
            Assert.That(second, Is.True);
            Assert.That(mastery.GetServings("rec_pan"), Is.EqualTo(2));

            var save = new SaveData();
            mastery.PopulateSaveData(save);

            var reloaded = CreateManager<RecipeMasteryManager>("MM_Reload");
            SetStatic(typeof(RecipeMasteryManager), "_instance", reloaded);
            reloaded.LoadFromSaveData(save);

            Assert.That(reloaded.GetServings("rec_pan"), Is.EqualTo(2), "Los servicios deben persistir al cargar.");
            Assert.That(reloaded.GetStars("rec_pan"), Is.EqualTo(0), "2 servicios no alcanzan 1 estrella.");

            // Nuevo token tras cargar debe poder contabilizarse normalmente.
            Assert.That(reloaded.RecordSuccessfulServing("rec_pan", "order_3"), Is.True);
            Assert.That(reloaded.GetServings("rec_pan"), Is.EqualTo(3));
            Assert.That(reloaded.GetStars("rec_pan"), Is.EqualTo(1));
        }

        [Test]
        public void IsRecipeOrderable_ExcluyeSinEstacionOPreparacionYPermiteCuandoHayEstacion()
        {
            var dish = MakeRecipe("rec_pedible", StationType.Cocina, 1);
            var recipeManager = CreateManager<RecipeManager>("RM_Orderable");
            SetStatic(typeof(RecipeManager), "_instance", recipeManager);
            recipeManager.allRecipes = new List<RecipeSO> { dish };
            var unlocked = GetPrivateField<HashSet<string>>(recipeManager, "unlockedRecipeIDs");
            unlocked.Clear();
            unlocked.Add(dish.recipeID);
            typeof(RecipeManager).GetProperty("IsInitialized").SetValue(recipeManager, true);

            Assert.That(recipeManager.IsRecipeOrderable(dish, includePreparedCounter: false), Is.False,
                "Sin estación disponible no debe aparecer como pedible.");

            CreateActiveStation(StationType.Cocina);
            Assert.That(recipeManager.IsRecipeOrderable(dish, includePreparedCounter: false), Is.True,
                "Con estación activa y receta válida debe ser pedible.");
        }
    }
}
#endif
