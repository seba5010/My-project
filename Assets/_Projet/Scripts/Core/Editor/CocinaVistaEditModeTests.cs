#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("QA_COCINA_VISTA")]
    public sealed class CocinaVistaEditModeTests
    {
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private GameObject root;
        private readonly List<Object> createdAssets = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            EscapeRouter.ResetForTests();
            root = new GameObject("CocinaVistaTests_Root", typeof(RectTransform));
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

        private T CreateAsset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            createdAssets.Add(asset);
            return asset;
        }

        private static object GetField(object target, string name)
        {
            var field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"Field '{name}' not found on {target.GetType().Name}");
            return field.GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"Field '{name}' not found on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static void Invoke(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(method, $"Method '{methodName}' not found on {target.GetType().Name}");
            method.Invoke(target, args);
        }

        private CookStationUI BuildFullCookUI(out RectTransform artboard, out GameObject viewGo)
        {
            var uiGo = new GameObject("CookUI", typeof(RectTransform));
            uiGo.transform.SetParent(root.transform, false);
            var ui = uiGo.AddComponent<CookStationUI>();
            Invoke(ui, "BuildReferenceView");
            viewGo = (GameObject)GetField(ui, "view");
            artboard = (RectTransform)GetField(ui, "artboard");
            Assert.IsNotNull(viewGo, "BuildReferenceView debe crear CookingReferenceOverlay.");
            Assert.IsNotNull(artboard, "BuildReferenceView debe crear ReferenceComposition.");
            viewGo.SetActive(true);
            Canvas.ForceUpdateCanvases();
            return ui;
        }

        private static Rect GetArtboardRect(RectTransform rt, RectTransform artboard)
        {
            Vector3[] corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 min = artboard.InverseTransformPoint(corners[0]);
            Vector2 max = artboard.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void AssertNoOverlap(string aName, Rect a, string bName, Rect b)
        {
            bool overlaps = a.xMin < b.xMax - 0.5f && a.xMax > b.xMin + 0.5f &&
                            a.yMin < b.yMax - 0.5f && a.yMax > b.yMin + 0.5f;
            Assert.IsFalse(overlaps, $"'{aName}' ({a}) se monta con '{bName}' ({b}).");
        }

        [TestCase(1280f, 720f)]
        [TestCase(1920f, 1080f)]
        [TestCase(2400f, 1080f)]
        [TestCase(1024f, 768f)]
        public void NingunPanelSeMontaConOtro_YTodoDentroDeLaPantallaEnCuatroProporciones(float screenW, float screenH)
        {
            BuildFullCookUI(out var artboard, out var viewGo);

            // Simular escala del CanvasScaler (1350x727, match 0.5) y FitToSafeArea para la proporción dada.
            float canvasScale = Mathf.Sqrt((screenW / 1350f) * (screenH / 727f));
            float logicalW = screenW / canvasScale;
            float logicalH = screenH / canvasScale;
            float fitScale = Mathf.Min(logicalW / 1350f, logicalH / 727f);
            artboard.localScale = Vector3.one * fitScale;

            var header = GetArtboardRect((RectTransform)artboard.Find("HeaderSign"), artboard);
            var bubble = GetArtboardRect((RectTransform)artboard.Find("Guide/SpeechPaper"), artboard);
            var left = GetArtboardRect((RectTransform)artboard.Find("LeftPanelRoot"), artboard);
            var center = GetArtboardRect((RectTransform)artboard.Find("CenterStage"), artboard);
            var right = GetArtboardRect((RectTransform)artboard.Find("RightPanelRoot"), artboard);
            var shelf = GetArtboardRect((RectTransform)artboard.Find("RecipeShelfRoot"), artboard);
            var close = GetArtboardRect((RectTransform)artboard.Find("CloseBtn"), artboard);

            // 1. Todo dentro del lienzo 1350x727 (que a escala fitScale cabe íntegro en screenW x screenH).
            Rect bounds = Rect.MinMaxRect(-675f, -363.5f, 675f, 363.5f);
            foreach (var pair in new[] {
                ("HeaderSign", header), ("SpeechPaper", bubble), ("LeftPanelRoot", left),
                ("CenterStage", center), ("RightPanelRoot", right), ("RecipeShelfRoot", shelf), ("CloseBtn", close) })
            {
                Assert.GreaterOrEqual(pair.Item2.xMin, bounds.xMin - 0.5f, $"{screenW}x{screenH}: {pair.Item1} sale por la izquierda.");
                Assert.LessOrEqual(pair.Item2.xMax, bounds.xMax + 0.5f, $"{screenW}x{screenH}: {pair.Item1} sale por la derecha.");
                Assert.GreaterOrEqual(pair.Item2.yMin, bounds.yMin - 0.5f, $"{screenW}x{screenH}: {pair.Item1} sale por abajo.");
                Assert.LessOrEqual(pair.Item2.yMax, bounds.yMax + 0.5f, $"{screenW}x{screenH}: {pair.Item1} sale por arriba.");
            }
            Assert.LessOrEqual(1350f * fitScale * canvasScale, screenW + 0.5f);
            Assert.LessOrEqual(727f * fitScale * canvasScale, screenH + 0.5f);

            // 2. Ningún panel se monta con otro.
            AssertNoOverlap("HeaderSign", header, "SpeechPaper", bubble);
            AssertNoOverlap("HeaderSign", header, "CloseBtn", close);
            AssertNoOverlap("SpeechPaper", bubble, "CloseBtn", close);
            AssertNoOverlap("SpeechPaper", bubble, "RightPanelRoot", right);
            AssertNoOverlap("LeftPanelRoot", left, "CenterStage", center);
            AssertNoOverlap("CenterStage", center, "RightPanelRoot", right);
            AssertNoOverlap("LeftPanelRoot", left, "RecipeShelfRoot", shelf);
            AssertNoOverlap("CenterStage", center, "RecipeShelfRoot", shelf);
            AssertNoOverlap("RightPanelRoot", right, "RecipeShelfRoot", shelf);

            Object.DestroyImmediate(viewGo);
        }

        [Test]
        public void BotonCerrar_QuedaArribaDeTodoYLibre()
        {
            var ui = BuildFullCookUI(out var artboard, out var viewGo);
            var closeTr = artboard.Find("CloseBtn") as RectTransform;
            Assert.IsNotNull(closeTr);
            Assert.AreEqual(artboard.childCount - 1, closeTr.GetSiblingIndex(), "CloseBtn debe ser el último hermano de artboard.");
            Assert.GreaterOrEqual(closeTr.sizeDelta.x, 44f, "Área de toque mínima 44 px.");
            Assert.GreaterOrEqual(closeTr.sizeDelta.y, 44f, "Área de toque mínima 44 px.");
            Assert.IsTrue(closeTr.GetComponent<Image>().raycastTarget, "CloseBtn debe recibir toques.");

            var bubble = GetArtboardRect((RectTransform)artboard.Find("Guide/SpeechPaper"), artboard);
            var right = GetArtboardRect((RectTransform)artboard.Find("RightPanelRoot"), artboard);
            var close = GetArtboardRect(closeTr, artboard);
            AssertNoOverlap("CloseBtn", close, "SpeechPaper", bubble);
            AssertNoOverlap("CloseBtn", close, "RightPanelRoot", right);

            ui.Close();
            Assert.IsFalse(viewGo.activeSelf);
            Object.DestroyImmediate(viewGo);
        }

        [Test]
        public void CuatroIngredientesCabenSinDeslizar_YQuintoRequiereDeslizar()
        {
            var ui = BuildFullCookUI(out var artboard, out var viewGo);
            var station = root.AddComponent<CookingStation>();
            SetField(ui, "targetStation", station);

            var ing = CreateAsset<IngredientSO>();
            ing.ingredientID = "ing_test_fit";
            ing.ingredientName = "Tomate";

            var recipe4 = CreateAsset<RecipeSO>();
            recipe4.recipeID = "rec_4_ing";
            recipe4.recipeName = "Ensalada Cuatro";
            recipe4.requiredIngredients = new List<IngredientRequirement>();
            for (int i = 0; i < 4; i++) recipe4.requiredIngredients.Add(new IngredientRequirement { ingredient = ing, amount = 1 });

            SetField(ui, "selectedRecipe", recipe4);
            Invoke(ui, "RenderSelectedRecipe");

            var left = (Transform)GetField(ui, "ingredients");
            var vp = (RectTransform)left.Find("IngredientViewport");
            var content = (RectTransform)vp.Find("IngredientContent");
            Assert.LessOrEqual(content.sizeDelta.y, vp.sizeDelta.y, "4 ingredientes deben caber sin deslizar.");
            Assert.IsNull(left.Find("MoreIngredients"), "Con 4 ingredientes no debe mostrarse aviso de deslizar.");

            var recipe5 = CreateAsset<RecipeSO>();
            recipe5.recipeID = "rec_5_ing";
            recipe5.recipeName = "Cazuela Cinco";
            recipe5.requiredIngredients = new List<IngredientRequirement>(recipe4.requiredIngredients)
            {
                new IngredientRequirement { ingredient = ing, amount = 1 }
            };
            SetField(ui, "selectedRecipe", recipe5);
            Invoke(ui, "RenderSelectedRecipe");

            vp = (RectTransform)left.Find("IngredientViewport");
            content = (RectTransform)vp.Find("IngredientContent");
            Assert.Greater(content.sizeDelta.y, vp.sizeDelta.y, "5 ingredientes deben requerir desplazamiento.");
            Assert.IsNotNull(left.Find("MoreIngredients"), "Con 5 ingredientes debe mostrarse aviso de deslizar.");

            Object.DestroyImmediate(viewGo);
        }

        [Test]
        public void IngredienteFaltante_MuestraFaltanN()
        {
            using var scope = new EditModeStaticScope(typeof(InventoryManager), typeof(SaveManager));
            var host = new GameObject("Managers");
            host.transform.SetParent(root.transform, false);
            host.SetActive(false);
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, host.AddComponent<KitchenTestSaveManager>());
            typeof(InventoryManager).GetProperty("Instance", StaticFlags)?.SetValue(null, null);
            var inv = host.AddComponent<InventoryManager>();
            Invoke(inv, "Awake");

            var ing = CreateAsset<IngredientSO>();
            ing.ingredientID = "ing_palta_vista";
            ing.ingredientName = "Palta Hass";
            inv.AddItem(ing.ingredientID, 1);

            var recipe = CreateAsset<RecipeSO>();
            recipe.recipeID = "rec_palta_vista";
            recipe.recipeName = "Palta Reina";
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 3 }
            };

            var ui = BuildFullCookUI(out _, out var viewGo);
            SetField(ui, "targetStation", root.AddComponent<CookingStation>());
            SetField(ui, "selectedRecipe", recipe);
            Invoke(ui, "RenderSelectedRecipe");

            var left = (Transform)GetField(ui, "ingredients");
            var row = left.Find("IngredientViewport/IngredientContent/Ingredient_0");
            Assert.IsNotNull(row);
            var missTxt = row.Find("MissingBadge_0/MissingText")?.GetComponent<Text>();
            Assert.IsNotNull(missTxt, "Debe mostrarse etiqueta roja de faltantes.");
            Assert.AreEqual("Faltan 2", missTxt.text);
            var qtyTxt = row.Find("Quantity_0")?.GetComponent<Text>();
            Assert.IsNotNull(qtyTxt);
            Assert.AreEqual("Tienes 1 · Usas 3", qtyTxt.text);

            Object.DestroyImmediate(viewGo);
        }

        [Test]
        public void RecetaBloqueada_NoSePuedeElegir()
        {
            using var scope = new EditModeStaticScope(typeof(SaveManager), typeof(RecipeManager));
            var host = new GameObject("Managers");
            host.transform.SetParent(root.transform, false);
            host.SetActive(false);
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, host.AddComponent<KitchenTestSaveManager>());
            var rm = host.AddComponent<RecipeManager>();
            EditModeStaticScope.InstanceField(typeof(RecipeManager)).SetValue(null, rm);

            var rUnlocked = CreateAsset<RecipeSO>();
            rUnlocked.recipeID = "rec_ok";
            rUnlocked.recipeName = "Té Caliente";
            rUnlocked.unlockLevel = 1;

            var rLocked = CreateAsset<RecipeSO>();
            rLocked.recipeID = "rec_lock";
            rLocked.recipeName = "Salmón Dorado";
            rLocked.unlockLevel = 5;

            SetField(rm, "unlockedRecipeIDs", new HashSet<string> { "rec_ok" });

            var ui = BuildFullCookUI(out var artboard, out var viewGo);
            SetField(ui, "targetStation", root.AddComponent<CookingStation>());
            var list = (List<RecipeSO>)GetField(ui, "recipes");
            list.Add(rUnlocked);
            list.Add(rLocked);
            SetField(ui, "selectedIndex", 0);
            SetField(ui, "selectedRecipe", rUnlocked);

            Invoke(ui, "BuildStripItems", new object[] { null });
            Invoke(ui, "RenderSelectedRecipe");

            var blockedCard = artboard.Find("RecipeShelfRoot/DishCarousel/Content/RecipeBlocked_rec_lock");
            Assert.IsNotNull(blockedCard, "La receta bloqueada debe existir en la repisa.");
            Assert.IsNotNull(blockedCard.Find("Padlock"), "La receta bloqueada debe mostrar candado.");
            Assert.AreEqual("Nv.5", blockedCard.Find("TimePlaque/Duration")?.GetComponent<Text>()?.text);

            blockedCard.GetComponent<Button>().onClick.Invoke();
            Assert.AreSame(rUnlocked, GetField(ui, "selectedRecipe"), "Al tocar una receta bloqueada no debe cambiar la selección.");

            Object.DestroyImmediate(viewGo);
        }

        [Test]
        public void B1_RecetasPedidasVanPrimero_ConservanOrdenDeFavoritos_YMuestranCintaPedido()
        {
            using var scope = new EditModeStaticScope(typeof(SaveManager), typeof(RecipeManager));
            var host = new GameObject("Managers");
            host.transform.SetParent(root.transform, false);
            host.SetActive(false);
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, host.AddComponent<KitchenTestSaveManager>());
            var rm = host.AddComponent<RecipeManager>();
            EditModeStaticScope.InstanceField(typeof(RecipeManager)).SetValue(null, rm);

            var rFav = CreateAsset<RecipeSO>();
            rFav.recipeID = "rec_fav_a";
            rFav.recipeName = "Cazuela";

            var rOrd = CreateAsset<RecipeSO>();
            rOrd.recipeID = "rec_ord_b";
            rOrd.recipeName = "Ensalada Chilena";

            var rFavOrd = CreateAsset<RecipeSO>();
            rFavOrd.recipeID = "rec_fav_ord_c";
            rFavOrd.recipeName = "Pastel de Choclo";

            SetField(rm, "unlockedRecipeIDs", new HashSet<string> { "rec_fav_a", "rec_ord_b", "rec_fav_ord_c" });

            // Orden base (favoritos primero): rFav, rFavOrd, rOrd
            var baseOrdered = new List<RecipeSO> { rFav, rFavOrd, rOrd };
            var activeOrders = new HashSet<string> { "rec_ord_b", "rec_fav_ord_c" };

            var prioritized = CookStationUI.PrioritizeOrderedRecipes(baseOrdered, activeOrders);
            Assert.AreEqual(3, prioritized.Count);
            Assert.AreSame(rFavOrd, prioritized[0], "Favorito pedido va primero entre los pedidos.");
            Assert.AreSame(rOrd, prioritized[1], "No favorito pedido va después del favorito pedido.");
            Assert.AreSame(rFav, prioritized[2], "Favorito sin pedido queda después de los pedidos.");

            var ui = BuildFullCookUI(out var artboard, out var viewGo);
            SetField(ui, "targetStation", root.AddComponent<CookingStation>());
            var list = (List<RecipeSO>)GetField(ui, "recipes");
            list.AddRange(prioritized);
            var orderedSet = (HashSet<string>)GetField(ui, "orderedRecipeIDs");
            orderedSet.Add("rec_ord_b");
            SetField(ui, "selectedIndex", 0);
            SetField(ui, "selectedRecipe", rFavOrd);

            Invoke(ui, "BuildStripItems", new object[] { null });
            Invoke(ui, "RenderSelectedRecipe");

            var ordCard = artboard.Find("RecipeShelfRoot/DishCarousel/Content/Recipe_rec_ord_b");
            Assert.IsNotNull(ordCard);
            var orderLabel = ordCard.Find("OrderRibbon/OrderLabel")?.GetComponent<Text>();
            Assert.IsNotNull(orderLabel);
            Assert.AreEqual("PEDIDO", orderLabel.text);
            Assert.IsTrue(orderLabel.verticalOverflow == VerticalWrapMode.Overflow || orderLabel.preferredHeight <= orderLabel.rectTransform.rect.height,
                "B1: el texto de la cinta PEDIDO debe verse completo.");

            var timePlaque = ordCard.Find("TimePlaque") as RectTransform;
            var ribbonRect = ordCard.Find("OrderRibbon") as RectTransform;
            Assert.IsNotNull(timePlaque);
            Assert.IsNotNull(ribbonRect);
            Assert.IsFalse(GetArtboardRect(timePlaque, artboard).Overlaps(GetArtboardRect(ribbonRect, artboard)),
                "B1: la cinta PEDIDO no debe tapar el reloj de la tarjeta.");

            var favCard = artboard.Find("RecipeShelfRoot/DishCarousel/Content/Recipe_rec_fav_a");
            Assert.IsNull(favCard.Find("OrderRibbon"), "Receta sin pedido no debe mostrar cinta PEDIDO.");

            var detailTr = (Transform)GetField(ui, "recipeDetail");
            Assert.AreEqual("0 / 3", detailTr.Find("MasteryCount")?.GetComponent<Text>()?.text);

            Object.DestroyImmediate(viewGo);
        }

        [Test]
        public void B3_RecetasHomonimas_MuestranIngredienteDistintivo()
        {
            using var scope = new EditModeStaticScope(typeof(SaveManager), typeof(RecipeManager));
            var host = new GameObject("Managers");
            host.transform.SetParent(root.transform, false);
            host.SetActive(false);
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, host.AddComponent<KitchenTestSaveManager>());
            var rm = host.AddComponent<RecipeManager>();
            EditModeStaticScope.InstanceField(typeof(RecipeManager)).SetValue(null, rm);

            var ingEntero = CreateAsset<IngredientSO>();
            ingEntero.ingredientID = "ing_choclo";
            ingEntero.ingredientName = "Choclo Entero";

            var ingLavado = CreateAsset<IngredientSO>();
            ingLavado.ingredientID = "ing_choclo_lavado";
            ingLavado.ingredientName = "Choclo Lavado";

            var r1 = CreateAsset<RecipeSO>();
            r1.recipeID = "prep_cocer_ing_choclo";
            r1.recipeName = "Choclo Cocido Tierno";
            r1.requiredIngredients = new List<IngredientRequirement> { new IngredientRequirement { ingredient = ingEntero, amount = 1 } };

            var r2 = CreateAsset<RecipeSO>();
            r2.recipeID = "prep_cocer_ing_choclo_lavado";
            r2.recipeName = "Choclo Cocido Tierno";
            r2.requiredIngredients = new List<IngredientRequirement> { new IngredientRequirement { ingredient = ingLavado, amount = 1 } };

            SetField(rm, "unlockedRecipeIDs", new HashSet<string> { r1.recipeID, r2.recipeID });

            var ui = BuildFullCookUI(out var artboard, out var viewGo);
            SetField(ui, "targetStation", root.AddComponent<CookingStation>());
            var list = (List<RecipeSO>)GetField(ui, "recipes");
            list.Add(r1);
            list.Add(r2);
            SetField(ui, "selectedIndex", 0);
            SetField(ui, "selectedRecipe", r1);

            Invoke(ui, "BuildStripItems", new object[] { null });
            Invoke(ui, "RenderSelectedRecipe");

            var sub1 = artboard.Find("RecipeShelfRoot/DishCarousel/Content/Recipe_prep_cocer_ing_choclo/RecipeSubtitle")?.GetComponent<Text>();
            var sub2 = artboard.Find("RecipeShelfRoot/DishCarousel/Content/Recipe_prep_cocer_ing_choclo_lavado/RecipeSubtitle")?.GetComponent<Text>();
            Assert.IsNotNull(sub1, "B3: debe mostrar subtítulo distintivo en la primera receta.");
            Assert.IsNotNull(sub2, "B3: debe mostrar subtítulo distintivo en la segunda receta.");
            Assert.AreEqual("con choclo entero", sub1.text);
            Assert.AreEqual("con choclo lavado", sub2.text);

            Object.DestroyImmediate(viewGo);
        }

        [Test]
        public void B6_StationView_OcultaAyudanteYCentraChef_CuandoNoHayAyudante()
        {
            var stationGo = new GameObject("TestStation");
            stationGo.transform.SetParent(root.transform, false);
            var station = stationGo.AddComponent<CookingStation>();
            station.currentState = StationState.DishReady;
            var view = stationGo.AddComponent<KitchenStationView>();
            Invoke(view, "Awake");
            Invoke(view, "Start");
            Invoke(view, "LateUpdate");

            var roleButtons = (Transform)GetField(view, "roleButtons");
            Assert.IsNotNull(roleButtons);
            Assert.IsTrue(roleButtons.gameObject.activeSelf);

            var chefBtn = roleButtons.Find("Chef") as RectTransform;
            var helperBtn = roleButtons.Find("Helper") as RectTransform;
            Assert.IsNotNull(chefBtn);
            Assert.IsNotNull(helperBtn);
            Assert.IsFalse(helperBtn.gameObject.activeSelf, "B6: sin ayudante contratado no debe verse el botón Ayudante.");
            Assert.AreEqual(135f, chefBtn.anchoredPosition.x, 1f, "B6: sin ayudante, Chef debe quedar centrado.");
        }

        [Test]
        public void SinImagenesBlancasVacias_EnTodaLaVista()
        {
            var ui = BuildFullCookUI(out _, out var viewGo);
            var ing = CreateAsset<IngredientSO>();
            ing.ingredientID = "ing_no_sprite";
            ing.ingredientName = "Insumo sin sprite";
            ing.icon = null;

            var recipe = CreateAsset<RecipeSO>();
            recipe.recipeID = "rec_vista_clean";
            recipe.recipeName = "Plato de Prueba";
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 1 }
            };

            SetField(ui, "targetStation", root.AddComponent<CookingStation>());
            var list = (List<RecipeSO>)GetField(ui, "recipes");
            list.Add(recipe);
            SetField(ui, "selectedIndex", 0);
            SetField(ui, "selectedRecipe", recipe);

            Invoke(ui, "BuildStripItems", new object[] { null });
            Invoke(ui, "RenderSelectedRecipe");

            foreach (var img in viewGo.GetComponentsInChildren<Image>(true))
            {
                if (!img.enabled || img.sprite != null) continue;
                Assert.LessOrEqual(img.color.a, 0.01f,
                    $"Imagen '{img.name}' está habilitada sin sprite y con alpha {img.color.a} (cuadro blanco R27).");
            }

            Object.DestroyImmediate(viewGo);
        }
    }
}
#endif
