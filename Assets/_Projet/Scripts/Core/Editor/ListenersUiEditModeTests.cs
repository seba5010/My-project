#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public sealed class ListenersUiEditModeTests
    {
        const BindingFlags Member = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        readonly Dictionary<FieldInfo, object> originals = new Dictionary<FieldInfo, object>();
        GameObject root;
        CookStationUI cook;
        readonly List<ScriptableObject> assets = new List<ScriptableObject>();

        sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData();
            public override SaveData SaveData => CurrentSave;
            public override void MarkDirty() { }
        }

        void Replace(System.Type type, string name, object value)
        {
            var field = type.GetField(name, Static);
            originals.Add(field, field.GetValue(null));
            field.SetValue(null, value);
        }

        static T Read<T>(object target, string name) =>
            (T)target.GetType().GetField(name, Member).GetValue(target);
        static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Member).SetValue(target, value);
        static void Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Member).Invoke(target, args);

        T Asset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return asset;
        }

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Listeners", typeof(RectTransform), typeof(Canvas));
            Replace(typeof(SaveManager), "_instance", root.AddComponent<MockSaveManager>());
            Replace(typeof(BuildManager), "<Instance>k__BackingField", null);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (cook != null && cook.panelRoot != null) Object.DestroyImmediate(cook.panelRoot);
                Object.DestroyImmediate(root);
                foreach (var asset in assets) Object.DestroyImmediate(asset);
                assets.Clear();
            }
            finally
            {
                foreach (var entry in originals) entry.Key.SetValue(null, entry.Value);
                originals.Clear();
            }
        }

        // GetPersistentEventCount omite las lambdas. Consultar la lista que Invoke va a recorrer
        // permite detectar incluso dos asignaciones idénticas que dejan el mismo estado final.
        static Button Single(Button button)
        {
            Assert.IsNotNull(button);
            var prepare = typeof(UnityEventBase).GetMethod("PrepareInvoke", Member);
            Assert.IsNotNull(prepare, "Revisar la API interna de UnityEventBase");
            var calls = (IList)prepare.Invoke(button.onClick, null);
            Assert.AreEqual(1, calls.Count, button.name);
            return button;
        }

        static Button Single(Transform parent, string path) =>
            Single(parent.Find(path).GetComponent<Button>());

        [Test]
        public void Cocina_TrasCuatroRefrescos_SeleccionDetalleYBloqueo()
        {
            var manager = root.AddComponent<RecipeManager>();
            Replace(typeof(RecipeManager), "_instance", manager);
            cook = root.AddComponent<CookStationUI>();
            Call(cook, "BuildReferenceView");
            Set(cook, "mobileWidth", 640f);
            var recipes = Read<List<RecipeSO>>(cook, "recipes");
            foreach (var id in new[] { "uno", "dos", "bloqueada" })
            {
                var recipe = Asset<RecipeSO>();
                recipe.recipeID = recipe.recipeName = id;
                recipes.Add(recipe);
                if (id != "bloqueada") Read<HashSet<string>>(manager, "unlockedRecipeIDs").Add(id);
            }
            var ingredient = Asset<IngredientSO>();
            ingredient.ingredientID = ingredient.ingredientName = "PruebaUI";
            recipes[0].requiredIngredients.Add(new IngredientRequirement { ingredient = ingredient });
            Set(cook, "selectedRecipe", recipes[1]);
            for (int i = 0; i < 4; i++)
            {
                Call(cook, "BuildStripItems", (object)null);
                Call(cook, "RenderSelectedRecipe");
            }
            var strip = Read<Transform>(cook, "stripContent");
            Single(strip, "Recipe_uno/Favorite"); // Toggle escribe PlayerPrefs.
            Single(strip, "Recipe_uno").onClick.Invoke();
            Assert.AreSame(recipes[0], Read<RecipeSO>(cook, "selectedRecipe"));
            Single(strip, "RecipeBlocked_bloqueada").onClick.Invoke();
            Assert.AreSame(recipes[0], Read<RecipeSO>(cook, "selectedRecipe"));
            var body = Read<Transform>(cook, "mobileContent");
            for (int i = 0; i < 4; i++) Call(cook, "RefreshMobileContent");
            Single(body, "Ingredient_0").onClick.Invoke();
            StringAssert.Contains("PruebaUI", Read<Text>(cook, "guideText").text);
            Single(body, "RecipeCarousel/Recipes/Recipe_dos/Favorite");
            Single(body, "RecipeCarousel/Recipes/Recipe_dos").onClick.Invoke();
            Assert.AreSame(recipes[1], Read<RecipeSO>(cook, "selectedRecipe"));
        }

        [Test]
        public void Catalogo_TrasCuatroRefrescos_UnFiltroYUnaAccionPorTarjeta()
        {
            var ui = root.AddComponent<BuildUI>();
            ui.panelRoot = root;
            ui.itemsContainer = new GameObject("Items", typeof(RectTransform)).transform;
            ui.itemsContainer.SetParent(root.transform, false);
            int total = 0;
            for (int i = 0; i < 4; i++)
            {
                Call(ui, "SetupCategoryTabs");
                ui.PopulateCatalog();
                if (i == 0) total = ui.itemsContainer.childCount;
                Assert.AreEqual(total, ui.itemsContainer.childCount, $"Refresco {i + 1}");
            }
            Assert.Greater(total, 0);
            var tabs = Read<Transform>(ui, "tabsContainer");
            Single(tabs, "Tab_Almacen").onClick.Invoke();
            Assert.AreEqual(BuildUI.BuildFilter.Almacen, ui.currentFilter);
            Assert.AreEqual(1, ui.itemsContainer.childCount);
            Assert.AreEqual("AlmacenVacioMsg", ui.itemsContainer.GetChild(0).name);
            Single(tabs, "Tab_Todos").onClick.Invoke();
            Assert.AreEqual(BuildUI.BuildFilter.Todos, ui.currentFilter);
            Assert.IsNull(ui.itemsContainer.Find("AlmacenVacioMsg"));
            Assert.AreEqual(total, ui.itemsContainer.childCount);
            foreach (Transform card in ui.itemsContainer)
            {
                var button = card.GetComponent<Button>();
                Assert.IsNotNull(button, $"Falta Button en Items/{card.name}");
                Single(button);
            }
        }

        [Test]
        public void BarraContextual_CuatroReaperturas_UnaAccionPorBoton()
        {
            var ui = root.AddComponent<BuildUI>();
            var manager = root.AddComponent<BuildManager>();
            typeof(BuildManager).GetProperty("Instance", Static).SetValue(null, manager);
            var moving = root.AddComponent<GridObject>();
            for (int i = 0; i < 4; i++)
            {
                Set(manager, "movingObject", null);
                Call(ui, "UpdateContextualBar");
                Set(manager, "movingObject", moving);
                Call(ui, "UpdateContextualBar");
            }
            var bar = Read<GameObject>(ui, "contextualBar").transform;
            Assert.AreEqual(3, bar.childCount);
            Set(manager, "movingObject", null);
            manager.selectedFurniture = Asset<FurnitureSO>();
            foreach (var name in new[] { "Btn_Almacenar", "Btn_Vender", "Btn_Cancelar" })
            {
                var button = Single(bar, name);
                // Con movimiento vacío los métodos salen sin modificar la economía.
                button.onClick.Invoke();
                Assert.AreEqual(name != "Btn_Cancelar", manager.HasSelection, name);
            }
        }
    }
}
#endif
