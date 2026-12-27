using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Economy;
using VillaDelChef.Environment;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Un cliente puede pedir un plato sin stock: el juego debe decir qué falta y poder comprarlo de una vez.
    /// </summary>
    public class ComprarFaltantesEditModeTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
        }

        private static OrderShopping.Context Empty(int level) => new OrderShopping.Context
        {
            ingredients = Resources.LoadAll<IngredientSO>("Ingredients"),
            recipes = Resources.LoadAll<RecipeSO>("Recipes"),
            crafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes"),
            level = level
        };

        private static RecipeSO Recipe(string id) => Resources.LoadAll<RecipeSO>("Recipes").First(r => r.recipeID == id);
        private static int Amount(OrderShopping.Plan plan, string id) =>
            plan.items.Where(i => i.ingredient.ingredientID == id).Sum(i => i.amount);

        [Test]
        public void GuiaDeCocina_SeSubeSobreLaFranja_SoloSiSeTapan()
        {
            var bar = new Rect(400f, 100f, 400f, 60f);
            var half = new Vector2(150f, 90f);
            Assert.AreEqual(256f, KitchenStationView.AvoidBar(new Vector2(420f, 180f), half, bar, 700f));
            Assert.AreEqual(180f, KitchenStationView.AvoidBar(new Vector2(100f, 180f), half, bar, 700f), "Al costado no estorba");
            Assert.AreEqual(400f, KitchenStationView.AvoidBar(new Vector2(420f, 400f), half, bar, 700f), "Más arriba tampoco");
            Assert.AreEqual(180f, KitchenStationView.AvoidBar(new Vector2(420f, 180f), half, default, 700f), "Sin franja no se mueve");
        }

        [Test]
        public void GuiaDeCocina_EsquivaElRelojDeLaEstacionVecina()
        {
            var content = Rect.MinMaxRect(-215f, -95f, 215f, 57f);
            var centers = Rect.MinMaxRect(230f, 0f, 1330f, 500f);
            // Medidas de la captura donde el reloj de la olla tapaba el primer ingrediente.
            var clocks = new List<Rect> { new Rect(300f, 220f, 96f, 118f) };
            var center = new Vector2(565f, 265f);
            Vector2 moved = KitchenStationView.AvoidStations(center, content, clocks, centers);
            Assert.AreEqual(new Vector2(617f, 265f), moved, "Se corre lo justo, hacia el lado más corto");

            var away = new Vector2(900f, 265f);
            Assert.AreEqual(away, KitchenStationView.AvoidStations(away, content, clocks, centers), "Si no se tapan, no se mueve");

            clocks.Add(new Rect(850f, 220f, 96f, 118f));
            moved = KitchenStationView.AvoidStations(center, content, clocks, centers);
            var placed = new Rect(content.position + moved, content.size);
            Assert.IsFalse(clocks.Any(c => c.Overlaps(placed)), "Entre dos relojes no puede quedar tapando ninguno");

            var tight = Rect.MinMaxRect(565f, 0f, 565f, 265f);
            Assert.AreEqual(center, KitchenStationView.AvoidStations(center, content, clocks, tight), "Sin espacio se queda donde está");
        }

        [Test]
        public void TodoPlatoALaVenta_SePuedeCompletar_ConGanancia_YSinQuedarBloqueado()
        {
            var shop = new GameObject("Tienda").AddComponent<PhoneShopService>();
            created.Add(shop.gameObject);
            var problems = new List<string>();
            int count = 0;
            foreach (var recipe in Resources.LoadAll<RecipeSO>("Recipes"))
            {
                if (recipe.outputIngredient != null || recipe.hiddenInV1 || recipe.sellPrice <= 0) continue;
                count++;
                var context = Empty(Mathf.Max(1, recipe.unlockLevel));
                var plan = OrderShopping.Build(new[] { recipe }, context);
                if (plan.unavailable.Count > 0) { problems.Add(recipe.recipeID + " sin origen: " + plan.unavailable[0].ingredientID); continue; }
                if (plan.items.Count == 0) { problems.Add(recipe.recipeID + " no pide nada con la despensa vacía"); continue; }
                long cost = OrderShopping.Cost(plan, 1);
                if (cost <= 0 || cost >= recipe.sellPrice) problems.Add($"{recipe.recipeID} cuesta {cost} y se vende a {recipe.sellPrice}");

                var stocked = Empty(context.level);
                foreach (var item in plan.items) stocked.Store(shop.GetFrozenDeliveryVariant(item.ingredient).ingredientID, item.amount);
                var after = OrderShopping.Build(new[] { recipe }, stocked);
                if (after.blocked.Count > 0) problems.Add(recipe.recipeID + " sigue faltando tras comprar");
            }
            Assert.Greater(count, 50);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [Test]
        public void DosPedidosIguales_ConStockParaUno_PidenSoloLoDelSegundo()
        {
            var recipe = Recipe("rec_completo_italiano");
            var context = Empty(1);
            foreach (var need in recipe.requiredIngredients) context.Store(need.ingredient.ingredientID, need.amount);
            var plan = OrderShopping.Build(new[] { recipe, recipe }, context);
            foreach (var need in recipe.requiredIngredients)
                Assert.AreEqual(need.amount, Amount(plan, need.ingredient.ingredientID), need.ingredient.ingredientID);
        }

        [Test]
        public void LoQueSePuedePrepararConLaDespensa_NoSeOfreceComprar()
        {
            var craft = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes").First(c =>
                c.availableInRecipeBook && c.outputKind == CraftOutputKind.Ingredient && c.resultIngredient != null &&
                c.resultIngredient.ingredientID == "ing_tomate_picado");
            var salad = Recipe("rec_ensalada_chilena");
            var context = Empty(Mathf.Max(1, craft.requiredPlayerLevel));
            foreach (var need in craft.requiredIngredients) context.Store(need.ingredient.ingredientID, need.amount * 4);
            var plan = OrderShopping.Build(new[] { salad }, context);
            Assert.AreEqual(0, Amount(plan, "ing_tomate_picado"));
            Assert.AreEqual(1, Amount(plan, "ing_cebolla_picada"));
        }

        [Test]
        public void SinUtensilio_ParaPrepararlo_SeOfreceComprarloHecho()
        {
            var context = Empty(1);
            context.canCraft = _ => false;
            context.canCook = _ => false;
            context.Store("ing_tomate", 10);
            Assert.AreEqual(2, Amount(OrderShopping.Build(new[] { Recipe("rec_ensalada_chilena") }, context), "ing_tomate_picado"));
        }

        [Test]
        public void LaFranja_ApareceTrasUnSegundo_SeCierra_YVuelveSiCambiaLoQueFalta()
        {
            var go = new GameObject("Franja", typeof(RectTransform));
            created.Add(go);
            var bar = go.AddComponent<MissingIngredientsBarUI>();
            const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic;
            if (go.transform.childCount == 0) typeof(MissingIngredientsBarUI).GetMethod("Awake", any).Invoke(bar, null);
            var panel = go.transform.Find("Panel").gameObject;
            var one = OrderShopping.Build(new[] { Recipe("rec_completo_italiano") }, Empty(1));
            var two = OrderShopping.Build(new[] { Recipe("rec_completo_italiano"), Recipe("rec_lemon_pie") }, Empty(1));

            bar.Show(one, 10f);
            Assert.IsFalse(panel.activeSelf, "no parpadea por un hueco de un instante");
            bar.Show(one, 11.1f);
            Assert.IsTrue(panel.activeSelf);
            foreach (var image in panel.GetComponentsInChildren<UnityEngine.UI.Image>())
                if (image.name.StartsWith("Icon")) Assert.IsTrue(!image.enabled || image.sprite != null, "sin cuadros blancos");

            typeof(MissingIngredientsBarUI).GetMethod("Dismiss", any).Invoke(bar, null);
            bar.Show(one, 15f);
            Assert.IsFalse(panel.activeSelf, "cerrada por el jugador");
            bar.Show(two, 16f);
            bar.Show(two, 17.1f);
            Assert.IsTrue(panel.activeSelf, "otro pedido vuelve a avisar");
            bar.Show(new OrderShopping.Plan(), 18f);
            Assert.IsFalse(panel.activeSelf);
        }

        [Test]
        public void SiFaltaUnUtensilio_LaFranjaLoDice_SinOfrecerCompra()
        {
            var go = new GameObject("Franja", typeof(RectTransform));
            created.Add(go);
            var bar = go.AddComponent<MissingIngredientsBarUI>();
            if (go.transform.childCount == 0)
                typeof(MissingIngredientsBarUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(bar, null);
            var panel = go.transform.Find("Panel");
            var plan = new OrderShopping.Plan();
            var recipe = Recipe("rec_completo_italiano");
            plan.blocked.Add(recipe);
            plan.unavailable.Add(recipe.requiredIngredients[0].ingredient);

            bar.Show(plan, 10f);
            bar.Show(plan, 11.1f);
            Assert.IsTrue(panel.gameObject.activeSelf, "antes el cliente esperaba sin explicación");
            StringAssert.Contains("utensilio", panel.Find("Title").GetComponent<UnityEngine.UI.Text>().text);
            Assert.IsFalse(panel.Find("Btn_Comprar").gameObject.activeSelf);

            var normal = OrderShopping.Build(new[] { recipe }, Empty(1));
            bar.Show(normal, 12f);
            Assert.IsTrue(panel.Find("Btn_Comprar").gameObject.activeSelf);
        }

        [Test]
        public void ComprarPapas_AvisaQueLleganCongeladas()
        {
            var shop = new GameObject("Tienda").AddComponent<PhoneShopService>();
            created.Add(shop.gameObject);
            var potato = Resources.LoadAll<IngredientSO>("Ingredients").First(i => i.ingredientID == "ing_potato");
            var bread = Resources.LoadAll<IngredientSO>("Ingredients").First(i => i.ingredientID == "ing_bread");
            var plan = new OrderShopping.Plan();
            plan.items.Add(new OrderShopping.Item { ingredient = bread, amount = 1 });
            StringAssert.Contains("A cocinar", MissingIngredientsBarUI.PurchaseMessage(plan, shop));
            plan.items.Add(new OrderShopping.Item { ingredient = potato, amount = 1 });
            StringAssert.Contains("microondas", MissingIngredientsBarUI.PurchaseMessage(plan, shop));
        }

        [Test]
        public void FueraDelRestaurante_ElFondoEsNegro_YAlAireLibreHayCielo()
        {
            Scene scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var camera = new GameObject("Camara").AddComponent<Camera>();
                created.Add(camera.gameObject);
                SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                DayNightVisualController.PaintSky(camera, Color.cyan);
                Assert.AreEqual(Color.cyan, camera.backgroundColor);
                scene.name = "02_Restaurant";
                DayNightVisualController.PaintSky(camera, Color.cyan);
                Assert.AreEqual(Color.black, camera.backgroundColor);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }
    }
}
