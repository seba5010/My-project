#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_L4_12_R27_PRODUCT_CARDS")]
    public class ProductCardLayoutEditModeTests
    {
        private GameObject panel;
        private RectTransform content;
        private FurnitureSO furniture;
        private IngredientSO ingredient;

        [SetUp]
        public void SetUp()
        {
            panel = new GameObject("Panel", typeof(RectTransform));
            panel.GetComponent<RectTransform>().sizeDelta = new Vector2(920, 170);
            content = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup))
                .GetComponent<RectTransform>();
            content.SetParent(panel.transform, false);
            var grid = content.GetComponent<GridLayoutGroup>();
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            grid.spacing = new Vector2(15, 15);
            furniture = ScriptableObject.CreateInstance<FurnitureSO>();
            furniture.furnitureID = "test_r27";
            furniture.furnitureName = "Puerta Vaiven Menta Bistro Vidrio Esmerilado";
            ingredient = ScriptableObject.CreateInstance<IngredientSO>();
            ingredient.ingredientID = "test_r27";
            ingredient.ingredientName = "Tiras de Vacuno Salteadas / Fritas";
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(panel);
            Object.DestroyImmediate(furniture);
            Object.DestroyImmediate(ingredient);
        }

        private RectTransform AddViewport(float width)
        {
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(ScrollRect))
                .GetComponent<RectTransform>();
            viewport.SetParent(panel.transform, false);
            viewport.sizeDelta = new Vector2(width, 400);
            viewport.GetComponent<ScrollRect>().viewport = viewport;
            content.SetParent(viewport, false);
            return viewport;
        }

        private static void CreateCard(Component ui, string method, params object[] args)
        {
            ui.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ui, args);
        }

        [Test]
        public void Inventory_WrapsBothNames_AndReflowsAtOneColumn()
        {
            var viewport = AddViewport(684);
            var ui = panel.AddComponent<InventoryUI>();
            ui.panelRoot = panel;
            ui.itemsContainer = content;
            ui.EnsureLayoutIntegrity();
            CreateCard(ui, "CreateFurnitureCard", furniture, 1);
            CreateCard(ui, "CreateItemCard", ingredient, 1);
            foreach (float width in new[] { 684f, 320f })
            {
                viewport.sizeDelta = new Vector2(width, 400);
                LayoutRebuilder.ForceRebuildLayoutImmediate(content);
                CheckName(content.GetChild(0), "Name", furniture.furnitureName, "CountBadge");
                CheckName(content.GetChild(1), "Name", ingredient.ingredientName, "CountBadge");
                float rowDistance = Mathf.Abs(content.GetChild(0).localPosition.y - content.GetChild(1).localPosition.y);
                if (width == 320f) Assert.GreaterOrEqual(rowDistance, content.GetComponent<GridLayoutGroup>().cellSize.y);
                else Assert.AreEqual(0f, rowDistance, 0.01f);
            }
        }

        [Test]
        public void Market_WrapsName_AboveFullWidthStock()
        {
            AddViewport(738);
            var ui = panel.AddComponent<MarketUI>();
            ui.panelRoot = panel;
            ui.itemsContainer = content;
            ui.EnsureLayoutIntegrity();
            CreateCard(ui, "CreateMarketCard", ingredient);
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            var card = content.GetChild(0);
            CheckName(card, "Name", ingredient.ingredientName, "Stock");
            Assert.GreaterOrEqual(((RectTransform)card.Find("Stock")).rect.width, 250f);
        }

        [Test]
        public void Build_WrapsName_BetweenIconAndPrice()
        {
            var ui = panel.AddComponent<BuildUI>();
            ui.panelRoot = panel;
            ui.itemsContainer = content;
            ui.catalogItems.Add(furniture);
            ui.PopulateCatalog();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            CheckName(content.Find(furniture.furnitureName), "NameText", furniture.furnitureName, "PriceText");
        }

        private void CheckName(Transform card, string field, string expected, string below)
        {
            var viewport = (RectTransform)content.parent;
            Assert.IsNotNull(viewport.GetComponent<RectMask2D>());
            var label = card.Find(field).GetComponent<Text>();
            Assert.AreEqual(expected, label.text);
            Assert.AreEqual(HorizontalWrapMode.Wrap, label.horizontalOverflow);
            Assert.IsTrue(label.resizeTextForBestFit);
            Assert.GreaterOrEqual(label.resizeTextMinSize, 14);
            Assert.AreEqual(new Color(0.20f, 0.12f, 0.08f), label.color);
            var rect = label.rectTransform;
            Assert.GreaterOrEqual(rect.rect.width, 250f);
            Assert.LessOrEqual(rect.rect.width, ((RectTransform)card).rect.width);
            Assert.LessOrEqual(((RectTransform)card).rect.width, viewport.rect.width);
            var icon = (RectTransform)card.Find("Icon");
            var badge = (RectTransform)card.Find(below);
            Assert.LessOrEqual(rect.localPosition.y + rect.rect.yMax, icon.localPosition.y + icon.rect.yMin);
            Assert.GreaterOrEqual(rect.localPosition.y + rect.rect.yMin, badge.localPosition.y + badge.rect.yMax);
            // R1: el nombre debe caber en la banda de 48 px y, con un texto largo, saltar de línea en vez de truncarse.
            Assert.LessOrEqual(label.preferredHeight, 48f, "El nombre debe caber en la banda de 48 px");
            AssertWrapsLongName(label);
            // R1: el último elemento de la tarjeta (badge/precio) no debe salirse por abajo.
            Assert.GreaterOrEqual(badge.localPosition.y + badge.rect.yMin, ((RectTransform)card).rect.yMin - 0.01f,
                $"'{below}' debe quedar dentro de la tarjeta");
        }

        private static void AssertWrapsLongName(Text label)
        {
            string original = label.text;
            label.text = $"{original} {original} {original}";
            float wrappedHeight = label.preferredHeight;
            label.text = original;
            Assert.Greater(wrappedHeight, label.fontSize * 1.5f,
                $"'{label.name}' debe ocupar 2+ líneas con un nombre largo, no una sola truncada");
        }
    }
}
#endif
