#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_QA_CATALOGO_CONSTRUIR")]
    public class QaCatalogoConstruirEditModeTests
    {
        private GameObject canvasGO;
        private GameObject buildPanel;
        private RectTransform content;
        private BuildUI buildUI;
        private readonly List<Object> createdAssets = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            canvasGO = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            buildPanel = new GameObject("BuildPanel", typeof(RectTransform), typeof(Image));
            buildPanel.transform.SetParent(canvasGO.transform, false);
            var bpRt = buildPanel.GetComponent<RectTransform>();
            bpRt.anchorMin = new Vector2(0f, 0f);
            bpRt.anchorMax = new Vector2(1f, 0f);
            bpRt.pivot = new Vector2(0.5f, 0f);
            bpRt.sizeDelta = new Vector2(0f, 170f);
            buildPanel.GetComponent<Image>().color = new Color(0.10f, 0.10f, 0.14f, 0.95f);

            var rotateGO = new GameObject("RotateBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            rotateGO.transform.SetParent(buildPanel.transform, false);
            var rRt = rotateGO.GetComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0f, 0.5f);
            rRt.anchorMax = new Vector2(0f, 0.5f);
            rRt.pivot = new Vector2(0f, 0.5f);
            rRt.anchoredPosition = new Vector2(25f, 0f);
            rRt.sizeDelta = new Vector2(110f, 90f);

            var closeGO = new GameObject("DoneBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGO.transform.SetParent(buildPanel.transform, false);
            var cRt = closeGO.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 0.5f);
            cRt.anchorMax = new Vector2(1f, 0.5f);
            cRt.pivot = new Vector2(1f, 0.5f);
            cRt.anchoredPosition = new Vector2(-25f, 0f);
            cRt.sizeDelta = new Vector2(110f, 90f);

            var contentGO = new GameObject("CatalogContainer", typeof(RectTransform), typeof(GridLayoutGroup));
            contentGO.transform.SetParent(buildPanel.transform, false);
            content = contentGO.GetComponent<RectTransform>();

            buildUI = buildPanel.AddComponent<BuildUI>();
            buildUI.panelRoot = buildPanel;
            buildUI.itemsContainer = content;
            buildUI.rotateButton = rotateGO.GetComponent<Button>();
            buildUI.closeButton = closeGO.GetComponent<Button>();
            buildUI.currentFilter = BuildUI.BuildFilter.Todos;
        }

        [TearDown]
        public void TearDown()
        {
            typeof(BuildManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
            if (canvasGO != null) Object.DestroyImmediate(canvasGO);
            for (int i = 0; i < createdAssets.Count; i++)
            {
                if (createdAssets[i] != null) Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();
        }

        private FurnitureSO MakeFurniture(string id, string displayName, FurnitureCategory category, int cost, int unlockLevel, Sprite shopIcon = null, Sprite spriteFront = null)
        {
            var so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = displayName;
            so.category = category;
            so.cost = cost;
            so.unlockLevel = unlockLevel;
            so.shopIcon = shopIcon;
            so.spriteFront = spriteFront;
            createdAssets.Add(so);
            return so;
        }

        private Sprite MakeTestSprite()
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            createdAssets.Add(tex);
            var sp = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            createdAssets.Add(sp);
            return sp;
        }

        [Test]
        public void Cards_HideNullIcons_UseSpriteFallback_WrapNamesAndFormatCurrency()
        {
            var fallbackSprite = MakeTestSprite();
            var noSpriteItem = MakeFurniture("qa_no_sprite", "Mesa Sin Icono Ni Sprite", FurnitureCategory.Mesa, 12500, 1);
            var fallbackItem = MakeFurniture("qa_fallback", "Estación Cocina Industrial de Acero Inoxidable", FurnitureCategory.Cocina, 250000, 1, null, fallbackSprite);

            buildUI.catalogItems = new List<FurnitureSO> { noSpriteItem, fallbackItem };
            buildUI.PopulateCatalog();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);

            var noSpriteCard = content.Find(noSpriteItem.furnitureName);
            Assert.IsNotNull(noSpriteCard);
            var noSpriteImg = noSpriteCard.Find("Icon").GetComponent<Image>();
            Assert.IsNull(noSpriteImg.sprite);
            Assert.IsFalse(noSpriteImg.enabled, "Icono sin sprite debe tener Image.enabled = false para evitar cuadro blanco.");

            var fallbackCard = content.Find(fallbackItem.furnitureName);
            Assert.IsNotNull(fallbackCard);
            var fallbackImg = fallbackCard.Find("Icon").GetComponent<Image>();
            Assert.AreEqual(fallbackSprite, fallbackImg.sprite, "Debe usar spriteFront como fallback cuando shopIcon es null.");
            Assert.IsTrue(fallbackImg.enabled);

            var nameTxt = fallbackCard.Find("NameText").GetComponent<Text>();
            Assert.GreaterOrEqual(nameTxt.rectTransform.rect.width, 250f);
            Assert.GreaterOrEqual(nameTxt.fontSize, 14);
            Assert.AreEqual(HorizontalWrapMode.Wrap, nameTxt.horizontalOverflow);

            var priceTxt = fallbackCard.Find("PriceText").GetComponent<Text>();
            Assert.AreEqual(ChileanCurrency.Format(250000), priceTxt.text);
        }

        [Test]
        public void LockedCard_ShowsRequiredLevel_AndCannotBeSelectedForPurchase()
        {
            var lockedItem = MakeFurniture("qa_locked_table", "Mesa VIP Nivel Alto", FurnitureCategory.Mesa, 50000, 99);
            var bmGO = new GameObject("BuildManager", typeof(BuildManager));
            bmGO.transform.SetParent(canvasGO.transform, false);
            var bm = bmGO.GetComponent<BuildManager>();
            typeof(BuildManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(bm, null);

            buildUI.catalogItems = new List<FurnitureSO> { lockedItem };
            buildUI.PopulateCatalog();

            var card = content.Find(lockedItem.furnitureName);
            Assert.IsNotNull(card);
            var priceTxt = card.Find("PriceText").GetComponent<Text>();
            StringAssert.Contains("Nivel 99", priceTxt.text);

            card.GetComponent<Button>().onClick.Invoke();
            Assert.IsNull(bm.selectedFurniture, "Una tarjeta bloqueada por nivel no debe poder comprarse ni seleccionarse.");
        }

        [Test]
        public void UnaffordableCard_IsVisuallyMarked_WithFormattedPrice()
        {
            var ecoGO = new GameObject("EconomyManager", typeof(EconomyManager));
            ecoGO.transform.SetParent(canvasGO.transform, false);
            var eco = ecoGO.GetComponent<EconomyManager>();
            eco.RestoreCoinsSnapshot(1000);

            var affordable = MakeFurniture("qa_cheap", "Silla Económica", FurnitureCategory.Silla, 500, 1);
            var expensive = MakeFurniture("qa_expensive", "Horno Caro", FurnitureCategory.Cocina, 75000, 1);

            buildUI.catalogItems = new List<FurnitureSO> { affordable, expensive };
            buildUI.PopulateCatalog();

            var cheapCard = content.Find(affordable.furnitureName);
            var expCard = content.Find(expensive.furnitureName);
            Assert.IsNotNull(cheapCard);
            Assert.IsNotNull(expCard);

            var cheapPrice = cheapCard.Find("PriceText").GetComponent<Text>();
            var expPrice = expCard.Find("PriceText").GetComponent<Text>();
            Assert.AreEqual(ChileanCurrency.Format(500), cheapPrice.text);
            StringAssert.Contains(ChileanCurrency.Format(75000), expPrice.text);
            StringAssert.Contains("Sin fondos", expPrice.text);
            Assert.AreNotEqual(cheapPrice.color, expPrice.color, "Tarjeta impagable debe diferenciarse visualmente de la pagable.");
            Assert.AreNotEqual(cheapCard.GetComponent<Image>().color, expCard.GetComponent<Image>().color);
        }

        [Test]
        public void CategoryTabs_RectMask2D_CloseButtonLastSibling_AndMobileLayouts()
        {
            var mesa = MakeFurniture("qa_mesa", "Mesa Comedor", FurnitureCategory.Mesa, 1000, 1);
            var piso = MakeFurniture("qa_piso", "Piso Madera", FurnitureCategory.Piso, 500, 1);
            buildUI.catalogItems = new List<FurnitureSO> { mesa, piso };

            var startMethod = typeof(BuildUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(startMethod);
            startMethod.Invoke(buildUI, null);

            // Verificar RectMask2D en el viewport
            var viewport = content.parent as RectTransform;
            Assert.IsNotNull(viewport);
            Assert.IsNotNull(viewport.GetComponent<RectMask2D>(), "El scroll del catálogo debe tener RectMask2D.");

            // Verificar botón cerrar en último lugar de jerarquía
            Assert.AreEqual(buildPanel.transform.childCount - 1, buildUI.closeButton.transform.GetSiblingIndex());

            // Verificar que Btn_Almacen fallback no queda fuera de pantalla por la izquierda
            if (buildUI.storageButton != null)
            {
                var sRt = buildUI.storageButton.GetComponent<RectTransform>();
                Assert.GreaterOrEqual(sRt.anchoredPosition.x, 0f, "Btn_Almacen no debe quedar fuera de pantalla a la izquierda.");
            }

            // Verificar pestañas por categoría en 2400x1080, 1280x720 y 1920x1080
            Vector2[] resolutions = { new Vector2(2400f, 1080f), new Vector2(1280f, 720f), new Vector2(1920f, 1080f) };
            var canvasRt = canvasGO.GetComponent<RectTransform>();
            foreach (var res in resolutions)
            {
                canvasRt.sizeDelta = res;
                LayoutRebuilder.ForceRebuildLayoutImmediate(canvasRt);
                Assert.IsNotNull(buildUI.tabsContainer);
                Assert.AreEqual(8, buildUI.tabsContainer.childCount);
                for (int i = 0; i < buildUI.tabsContainer.childCount; i++)
                {
                    var tabLabel = buildUI.tabsContainer.GetChild(i).GetComponentInChildren<Text>();
                    Assert.GreaterOrEqual(tabLabel.fontSize, 14);
                }
            }

            // Probar filtro Comedor vs Pisos
            var comedorTab = buildUI.tabsContainer.Find("Tab_Comedor")?.GetComponent<Button>();
            Assert.IsNotNull(comedorTab);
            comedorTab.onClick.Invoke();
            Assert.AreEqual(BuildUI.BuildFilter.Comedor, buildUI.currentFilter);
            Assert.IsNotNull(content.Find(mesa.furnitureName));
            Assert.IsNull(content.Find(piso.furnitureName));

            var pisosTab = buildUI.tabsContainer.Find("Tab_Pisos")?.GetComponent<Button>();
            Assert.IsNotNull(pisosTab);
            pisosTab.onClick.Invoke();
            Assert.AreEqual(BuildUI.BuildFilter.Pisos, buildUI.currentFilter);
            Assert.IsNull(content.Find(mesa.furnitureName));
            Assert.IsNotNull(content.Find(piso.furnitureName));
        }

        [Test]
        public void SelectingFurnitureToPlace_CollapsesCatalogOverlay_SoPlacementZoneIsNotBlocked()
        {
            var mesa = MakeFurniture("qa_place_mesa", "Mesa Para Colocar", FurnitureCategory.Mesa, 1000, 1);
            buildUI.catalogItems = new List<FurnitureSO> { mesa };

            var bmGO = new GameObject("BuildManager", typeof(BuildManager));
            bmGO.transform.SetParent(canvasGO.transform, false);
            var bm = bmGO.GetComponent<BuildManager>();
            typeof(BuildManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(bm, null);

            var startMethod = typeof(BuildUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(startMethod);
            startMethod.Invoke(buildUI, null);

            var syncMethod = typeof(BuildUI).GetMethod("SyncCatalogPlacementCollapse", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(syncMethod);

            bm.SelectFurnitureToBuild(mesa);
            syncMethod.Invoke(buildUI, null);

            Assert.IsFalse(content.parent.gameObject.activeSelf, "Al seleccionar un mueble, el viewport del catálogo debe ocultarse para no tapar la zona de colocación.");
            Assert.IsFalse(buildUI.tabsContainer.gameObject.activeSelf);
            Assert.IsFalse(buildPanel.GetComponent<Image>().raycastTarget, "El fondo del panel no debe bloquear toques en el mundo durante la colocación.");
            Assert.IsTrue(buildUI.rotateButton.gameObject.activeInHierarchy);
            Assert.IsTrue(buildUI.closeButton.gameObject.activeInHierarchy);

            bm.CancelSelection();
            syncMethod.Invoke(buildUI, null);

            Assert.IsTrue(content.parent.gameObject.activeSelf, "Al cancelar la selección, el catálogo debe reaparecer.");
            Assert.IsTrue(buildUI.tabsContainer.gameObject.activeSelf);
            Assert.IsTrue(buildPanel.GetComponent<Image>().raycastTarget);
        }
    }
}
#endif
