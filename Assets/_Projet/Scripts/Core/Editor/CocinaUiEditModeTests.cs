#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("QA_COCINA_UI")]
    public sealed class CocinaUiEditModeTests
    {
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private GameObject root;
        private readonly List<Object> createdAssets = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            EscapeRouter.ResetForTests();
            root = new GameObject("CocinaUiEditModeTests_Root", typeof(RectTransform));
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();
            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null) Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();
            if (root != null) Object.DestroyImmediate(root);
        }

        private GameObject Child(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root.transform, false);
            return go;
        }

        private T CreateAsset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            createdAssets.Add(asset);
            return asset;
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"Field '{name}' not found on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static object GetField(object target, string name)
        {
            var field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"Field '{name}' not found on {target.GetType().Name}");
            return field.GetValue(target);
        }

        private static void InvokeInstance(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(method, $"Method '{methodName}' not found on {target.GetType().Name}");
            method.Invoke(target, args);
        }

        private CookStationUI BuildMinimalCookUI(out GameObject viewGo)
        {
            var uiGo = Child("CookUI");
            var ui = uiGo.AddComponent<CookStationUI>();
            viewGo = Child("OverlayView");
            var artboardGo = new GameObject("Artboard", typeof(RectTransform));
            artboardGo.transform.SetParent(viewGo.transform, false);

            SetField(ui, "view", viewGo);
            SetField(ui, "artboard", artboardGo.GetComponent<RectTransform>());
            SetField(ui, "ingredients", Child("IngredientsLeft").transform);
            SetField(ui, "recipeDetail", Child("RecipeDetailRight").transform);
            SetField(ui, "guideText", Child("GuideWords").AddComponent<Text>());
            SetField(ui, "clock", Child("Clock").AddComponent<Text>());
            SetField(ui, "selectionText", Child("ActorSelection").AddComponent<Text>());
            SetField(ui, "start", Child("StartBtn").AddComponent<Button>());
            SetField(ui, "startLabel", Child("StartLabel").AddComponent<Text>());
            SetField(ui, "stationImage", Child("StationImg").AddComponent<Image>());
            SetField(ui, "dishImage", Child("DishImg").AddComponent<Image>());
            SetField(ui, "stationTitleText", Child("StationTitle").AddComponent<Text>());

            var mobileRoot = Child("MobileRoot").GetComponent<RectTransform>();
            mobileRoot.gameObject.SetActive(false);
            SetField(ui, "mobileRoot", mobileRoot);

            return ui;
        }

        [Test]
        public void CloseButton_IsLastSibling_AndCloseHidesView()
        {
            var ui = BuildMinimalCookUI(out var viewGo);
            ui.panelRoot = Child("PanelRoot");
            Child("SiblingBefore").transform.SetParent(ui.panelRoot.transform, false);

            ui.EnsureLayoutIntegrity();

            Assert.IsNotNull(ui.closeButton, "CloseBtn debe crearse si no existe.");
            Assert.AreEqual(ui.panelRoot.transform.childCount - 1, ui.closeButton.transform.GetSiblingIndex(),
                "El botón de cierre debe quedar como último hermano (SetAsLastSibling).");

            viewGo.SetActive(true);
            ui.Close();
            Assert.IsFalse(viewGo.activeSelf, "Close() debe ocultar la vista.");
        }

        [Test]
        public void EscapeRouter_BackPress_ClosesCookStationUI()
        {
            var ui = BuildMinimalCookUI(out var viewGo);
            viewGo.SetActive(true);
            EscapeRouter.Register(ui, ui.Close);

            Assert.AreEqual(1, EscapeRouter.BackStackCount);
            bool handled = EscapeRouter.HandleBackPress(true);

            Assert.IsTrue(handled, "EscapeRouter debe consumir el Atrás para CookStationUI.");
            Assert.IsFalse(viewGo.activeSelf, "CookStationUI debe cerrarse al presionar Atrás/ESC.");
            Assert.AreEqual(0, EscapeRouter.BackStackCount, "Close() debe desregistrar CookStationUI de EscapeRouter.");
        }

        [Test]
        public void PhoneOpening_ClosesCookStationUI()
        {
            using var scope = new EditModeStaticScope();
            var activeField = typeof(PhoneUIController).GetField("active", StaticFlags);
            Assert.IsNotNull(activeField, "PhoneUIController.active field not found");
            var previousPhone = activeField.GetValue(null);
            activeField.SetValue(null, null);

            try
            {
                var ui = BuildMinimalCookUI(out var viewGo);
                var stationGo = Child("Station");
                var station = stationGo.AddComponent<CookingStation>();
                SetField(ui, "targetStation", station);
                viewGo.SetActive(true);

                var phoneGo = Child("Phone");
                var phone = phoneGo.AddComponent<PhoneUIController>();
                activeField.SetValue(null, phone);
                SetField(phone, "opened", true);

                InvokeInstance(ui, "Update");

                Assert.IsFalse(viewGo.activeSelf, "CookStationUI no debe quedar abierta si el teléfono está abierto.");
            }
            finally
            {
                activeField.SetValue(null, previousPhone);
            }
        }

        [Test]
        public void PlayerMovingAway_ClosesCookStationUI()
        {
            using var scope = new EditModeStaticScope(typeof(PlayerController));
            var ui = BuildMinimalCookUI(out var viewGo);
            var stationGo = Child("Station");
            stationGo.transform.position = Vector3.zero;
            var station = stationGo.AddComponent<CookingStation>();

            var playerGo = Child("Player");
            playerGo.transform.position = Vector3.zero;
            var player = playerGo.AddComponent<PlayerController>();
            typeof(PlayerController).GetProperty("Instance", StaticFlags)?.SetValue(null, player);

            SetField(ui, "targetStation", station);
            SetField(ui, "openPlayerPosition", Vector2.zero);
            viewGo.SetActive(true);

            // Simular que el jugador se aleja de la estación
            playerGo.transform.position = new Vector3(10f, 0f, 0f);
            InvokeInstance(ui, "Update");

            Assert.IsFalse(viewGo.activeSelf, "CookStationUI debe cerrarse automáticamente si el jugador se aleja.");
        }

        [Test]
        public void R27_IngredientIconFallback_AndNoWhiteSquareWhenMissing()
        {
            var resolveMethod = typeof(CookStationUI).GetMethod("ResolveIngredientIcon", StaticFlags);
            Assert.IsNotNull(resolveMethod, "CookStationUI.ResolveIngredientIcon debe existir.");

            var ingMissing = CreateAsset<IngredientSO>();
            ingMissing.ingredientID = "ing_inexistente_qa_test";
            ingMissing.icon = null;

            Sprite resolvedMissing = (Sprite)resolveMethod.Invoke(null, new object[] { ingMissing });
            Assert.IsNull(resolvedMissing);

            var img = KitchenReferenceLayout.Image(root.transform, "TestIcon", 0, 0, 64, 64, resolvedMissing);
            Assert.IsFalse(img.enabled, "R27: Image.enabled debe ser false cuando el sprite es null para evitar cuadros blancos.");

            var ingTomate = Resources.Load<IngredientSO>("Ingredients/ing_tomate");
            if (ingTomate != null && ingTomate.icon != null)
            {
                var ingFallback = CreateAsset<IngredientSO>();
                ingFallback.ingredientID = "ing_tomate";
                ingFallback.icon = null;
                Sprite resolvedFallback = (Sprite)resolveMethod.Invoke(null, new object[] { ingFallback });
                Assert.AreSame(ingTomate.icon, resolvedFallback, "R27: debe hacer fallback al sprite canónico de Resources/Ingredients.");
            }
        }

        [Test]
        public void LongRecipeName_EnablesBestFit_AndPreventsTruncation()
        {
            var ui = BuildMinimalCookUI(out var viewGo);
            var station = Child("Station").AddComponent<CookingStation>();
            SetField(ui, "targetStation", station);

            var recipe = CreateAsset<RecipeSO>();
            recipe.recipeID = "rec_larga_qa";
            recipe.recipeName = "Cazuela de Vacuno Tradicional Campesina del Valle del Elqui con Choclo";
            recipe.cookTimeSeconds = 10f;
            SetField(ui, "selectedRecipe", recipe);

            InvokeInstance(ui, "RenderSelectedRecipe");

            var detailTr = (Transform)GetField(ui, "recipeDetail");
            var nameText = detailTr.Find("RecipeName")?.GetComponent<Text>();
            Assert.IsNotNull(nameText, "RecipeName debe renderizarse en el panel de detalle.");
            Assert.IsTrue(nameText.resizeTextForBestFit, "RecipeName debe usar resizeTextForBestFit para no truncar nombres largos.");
            Assert.GreaterOrEqual(nameText.resizeTextMinSize, 14, "Tamaño mínimo legible.");
        }

        [Test]
        public void BlockedRecipe_CannotBeCooked()
        {
            using var scope = new EditModeStaticScope(typeof(SaveManager), typeof(RecipeManager));
            var host = Child("Managers");
            host.SetActive(false);
            var saveMgr = host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, saveMgr);

            var recipeMgr = host.AddComponent<RecipeManager>();
            EditModeStaticScope.InstanceField(typeof(RecipeManager)).SetValue(null, recipeMgr);
            SetField(recipeMgr, "unlockedRecipeIDs", new HashSet<string>());

            var station = Child("Station").AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;

            var ing = CreateAsset<IngredientSO>();
            ing.ingredientID = "ing_test_qa";
            var recipe = CreateAsset<RecipeSO>();
            recipe.recipeID = "rec_bloqueada_qa";
            recipe.recipeName = "Receta Bloqueada";
            recipe.requiredStation = StationType.Cocina;
            recipe.cookTimeSeconds = 5f;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 1 }
            };

            bool canCook = station.CanCook(recipe, out string reason);
            Assert.IsFalse(canCook, "Una receta bloqueada nunca debe poder cocinarse.");
            Assert.AreEqual("Receta bloqueada", reason);
        }

        [Test]
        public void CannotCollectDish_WhenActorHandsAreFull()
        {
            var actorGo = Child("ChefActor");
            var actor = actorGo.AddComponent<KitchenActor>();
            var dishGo = Child("CarriedDish");
            var carried = dishGo.AddComponent<DishInstance>();

            typeof(KitchenActor).GetProperty("CarriedDish", InstanceFlags)?.SetValue(actor, carried);

            var station = Child("Station").AddComponent<CookingStation>();
            station.currentState = StationState.DishReady;

            bool ok = actor.TryRequestCollect(station, out string reason);
            Assert.IsFalse(ok, "No debe permitir retirar un plato si el personaje ya lleva uno en las manos.");
            Assert.IsFalse(string.IsNullOrEmpty(reason));
        }

        [Test]
        public void R10_CookingStationFX_RendersBehindStation()
        {
            var stationGo = Child("StationR10");
            var stationSR = stationGo.AddComponent<SpriteRenderer>();
            stationSR.sortingOrder = 5;

            var station = stationGo.AddComponent<CookingStation>();
            station.EnsureCookingFX();

            Assert.IsNotNull(station.cookingFX, "EnsureCookingFX debe crear Station_CookingFX.");
            var fxSR = station.cookingFX.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(fxSR);
            Assert.Less(fxSR.sortingOrder, stationSR.sortingOrder,
                "R10: el resplandor de cocción debe renderizarse estrictamente DETRÁS de la estación.");
            Assert.LessOrEqual(fxSR.color.a, 0.45f,
                "R10: el resplandor no debe opacar la estación.");
        }
    }
}
#endif
