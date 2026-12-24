#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de QA_INVENTARIO_UI (R27, R28, 4.6.1) para los paneles INVENTARIO y ALMACEN del dock.
    /// </summary>
    [TestFixture]
    [Category("VDC_QA_INVENTARIO_UI")]
    public class QaInventarioUiEditModeTests
    {
        private GameObject canvasGO;
        private Canvas canvas;
        private CanvasScaler scaler;

        [SetUp]
        public void SetUp()
        {
            canvasGO = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        [TearDown]
        public void TearDown()
        {
            if (canvasGO != null) Object.DestroyImmediate(canvasGO);
        }

        [Test]
        public void InventoryUI_IconsDisableImageWhenMissingSprite_AndFallbackToSpriteFront()
        {
            var panel = new GameObject("InventoryPanel", typeof(RectTransform));
            panel.transform.SetParent(canvasGO.transform, false);
            var content = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(panel.transform, false);

            var ui = panel.AddComponent<InventoryUI>();
            ui.panelRoot = panel;
            ui.itemsContainer = content;
            ui.EnsureLayoutIntegrity();

            var missingIng = ScriptableObject.CreateInstance<IngredientSO>();
            missingIng.ingredientID = "__missing_qa_ing__";
            missingIng.ingredientName = "Ingrediente Sin Icono";
            missingIng.icon = null;

            var missingFurn = ScriptableObject.CreateInstance<FurnitureSO>();
            missingFurn.furnitureID = "__missing_qa_furn__";
            missingFurn.furnitureName = "Mueble Sin Icono";
            missingFurn.shopIcon = null;
            missingFurn.spriteFront = null;

            var tex = new Texture2D(16, 16);
            var fallbackSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            var frontOnlyFurn = ScriptableObject.CreateInstance<FurnitureSO>();
            frontOnlyFurn.furnitureID = "__front_only_qa_furn__";
            frontOnlyFurn.furnitureName = "Mueble Con SpriteFront";
            frontOnlyFurn.shopIcon = null;
            frontOnlyFurn.spriteFront = fallbackSprite;

            try
            {
                var createItem = typeof(InventoryUI).GetMethod("CreateItemCard", BindingFlags.Instance | BindingFlags.NonPublic);
                var createFurn = typeof(InventoryUI).GetMethod("CreateFurnitureCard", BindingFlags.Instance | BindingFlags.NonPublic);

                createItem.Invoke(ui, new object[] { missingIng, 3 });
                createFurn.Invoke(ui, new object[] { missingFurn, 1 });
                createFurn.Invoke(ui, new object[] { frontOnlyFurn, 2 });

                var ingImg = content.GetChild(0).Find("Icon").GetComponent<Image>();
                Assert.IsFalse(ingImg.enabled, "Ingrediente sin sprite debe deshabilitar Image para evitar cuadro blanco.");

                var furnMissingImg = content.GetChild(1).Find("Icon").GetComponent<Image>();
                Assert.IsFalse(furnMissingImg.enabled, "Mueble sin sprite debe deshabilitar Image para evitar cuadro blanco.");

                var furnFallbackImg = content.GetChild(2).Find("Icon").GetComponent<Image>();
                Assert.IsTrue(furnFallbackImg.enabled, "Mueble con spriteFront debe usar fallback y habilitar Image.");
                Assert.AreEqual(fallbackSprite, furnFallbackImg.sprite);
            }
            finally
            {
                Object.DestroyImmediate(missingIng);
                Object.DestroyImmediate(missingFurn);
                Object.DestroyImmediate(frontOnlyFurn);
                Object.DestroyImmediate(fallbackSprite);
                Object.DestroyImmediate(tex);
            }
        }

        [TestCase(2400f, 1080f)]
        [TestCase(1280f, 720f)]
        [TestCase(1920f, 1080f)]
        public void InventoryAndBuild_NamesMin250PxAnd14Pt_WithRectMask2D(float width, float height)
        {
            canvasGO.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            var invPanel = new GameObject("InventoryModal", typeof(RectTransform));
            invPanel.transform.SetParent(canvasGO.transform, false);
            invPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(760f, 540f);
            var invContent = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            invContent.SetParent(invPanel.transform, false);

            var invUI = invPanel.AddComponent<InventoryUI>();
            invUI.panelRoot = invPanel;
            invUI.itemsContainer = invContent;
            invUI.EnsureLayoutIntegrity();

            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = "qa_ing_long";
            ing.ingredientName = "Pechuga de Pollo Asada al Romero con Papas";

            var buildPanel = new GameObject("BuildPanel", typeof(RectTransform));
            buildPanel.transform.SetParent(canvasGO.transform, false);
            buildPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(width, 170f);
            var buildContent = new GameObject("CatalogContainer", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            buildContent.SetParent(buildPanel.transform, false);

            var buildUI = buildPanel.AddComponent<BuildUI>();
            buildUI.panelRoot = buildPanel;
            buildUI.itemsContainer = buildContent;
            var furn = ScriptableObject.CreateInstance<FurnitureSO>();
            furn.furnitureID = "qa_furn_long";
            furn.furnitureName = "Meson de Preparacion Inoxidable Colonial";
            buildUI.catalogItems.Add(furn);

            try
            {
                typeof(InventoryUI).GetMethod("CreateItemCard", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(invUI, new object[] { ing, 5 });
                buildUI.PopulateCatalog();

                LayoutRebuilder.ForceRebuildLayoutImmediate(invContent);
                LayoutRebuilder.ForceRebuildLayoutImmediate(buildContent);

                var invViewport = invContent.parent;
                Assert.IsNotNull(invViewport.GetComponent<RectMask2D>(), "InventoryUI debe usar RectMask2D en el viewport.");
                var invName = invContent.GetChild(0).Find("Name").GetComponent<Text>();
                Assert.GreaterOrEqual(invName.rectTransform.rect.width, 250f);
                Assert.GreaterOrEqual(invName.resizeTextMinSize, 14);
                Assert.AreEqual(HorizontalWrapMode.Wrap, invName.horizontalOverflow);

                var buildViewport = buildContent.parent;
                Assert.IsNotNull(buildViewport.GetComponent<RectMask2D>(), "BuildUI debe usar RectMask2D en el viewport.");
                var buildCard = buildContent.Find(furn.furnitureName);
                Assert.IsNotNull(buildCard);
                var buildName = buildCard.Find("NameText").GetComponent<Text>();
                Assert.GreaterOrEqual(buildName.rectTransform.rect.width, 250f);
                Assert.GreaterOrEqual(buildName.resizeTextMinSize, 14);
                Assert.AreEqual(HorizontalWrapMode.Wrap, buildName.horizontalOverflow);
            }
            finally
            {
                Object.DestroyImmediate(ing);
                Object.DestroyImmediate(furn);
            }
        }

        [Test]
        public void InventoryUI_CloseButtonLastSibling_OutsideClickAndRaycastCleanupWhenClosed()
        {
            var invPanel = new GameObject("InventoryModal", typeof(RectTransform), typeof(Image));
            invPanel.transform.SetParent(canvasGO.transform, false);
            var content = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(invPanel.transform, false);

            var invUI = invPanel.AddComponent<InventoryUI>();
            invUI.panelRoot = invPanel;
            invUI.itemsContainer = content;
            invPanel.SetActive(false);

            invUI.EnsureLayoutIntegrity();

            var backdropTr = canvasGO.transform.Find("Inventory_Backdrop");
            Assert.IsNotNull(backdropTr, "Debe existir Inventory_Backdrop para cierre por toque exterior.");
            Assert.IsFalse(backdropTr.gameObject.activeSelf, "Backdrop debe estar inactivo cuando el panel inicia cerrado.");
            Assert.IsFalse(backdropTr.GetComponent<Image>().raycastTarget, "Backdrop cerrado no debe tener raycastTarget activo.");

            invUI.Open();
            Assert.IsTrue(invUI.IsOpen());
            Assert.IsTrue(backdropTr.gameObject.activeSelf, "Backdrop debe activarse al abrir.");
            Assert.IsTrue(backdropTr.GetComponent<Image>().raycastTarget, "Backdrop abierto debe capturar toque exterior.");
            Assert.AreEqual(invPanel.transform.childCount - 1, invUI.closeButton.transform.GetSiblingIndex(),
                "CloseBtn debe quedar como último hermano (SetAsLastSibling).");

            // Simular toque exterior
            backdropTr.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(invUI.IsOpen(), "Toque exterior debe cerrar InventoryUI.");
            Assert.IsFalse(backdropTr.gameObject.activeSelf, "Backdrop debe desactivarse al cerrar.");
            Assert.IsFalse(backdropTr.GetComponent<Image>().raycastTarget, "Backdrop cerrado no debe bloquear raycasts.");
        }

        [Test]
        public void BuildUI_CloseButtonLastSibling_AndCloseWithoutBuildManager()
        {
            var buildPanel = new GameObject("BuildPanel", typeof(RectTransform), typeof(Image));
            buildPanel.transform.SetParent(canvasGO.transform, false);
            var closeGO = new GameObject("DoneBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeGO.transform.SetParent(buildPanel.transform, false);
            var content = new GameObject("CatalogContainer", typeof(RectTransform), typeof(GridLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(buildPanel.transform, false);

            var buildUI = buildPanel.AddComponent<BuildUI>();
            buildUI.panelRoot = buildPanel;
            buildUI.closeButton = closeGO.GetComponent<Button>();
            buildUI.itemsContainer = content;
            buildPanel.SetActive(false);

            typeof(BuildUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(buildUI, null);
            buildUI.OpenStorageTab();

            Assert.IsTrue(buildPanel.activeSelf);
            Assert.AreEqual(BuildUI.BuildFilter.Almacen, buildUI.currentFilter);
            Assert.AreEqual(buildPanel.transform.childCount - 1, buildUI.closeButton.transform.GetSiblingIndex(),
                "BuildUI.closeButton debe quedar con SetAsLastSibling.");

            buildUI.closeButton.onClick.Invoke();
            Assert.IsFalse(buildPanel.activeSelf, "Botón cerrar de BuildUI debe cerrar panelRoot incluso sin BuildManager.");
        }

        [Test]
        public void InventoryAndBuild_DoNotOpenOverTutorialOrPhone()
        {
            var invPanel = new GameObject("InventoryModal", typeof(RectTransform));
            invPanel.transform.SetParent(canvasGO.transform, false);
            var invUI = invPanel.AddComponent<InventoryUI>();
            invUI.panelRoot = invPanel;
            invPanel.SetActive(false);

            var buildPanel = new GameObject("BuildPanel", typeof(RectTransform));
            buildPanel.transform.SetParent(canvasGO.transform, false);
            var buildUI = buildPanel.AddComponent<BuildUI>();
            buildUI.panelRoot = buildPanel;
            buildPanel.SetActive(false);

            // 1. Tutorial activo
            var tutGO = new GameObject("TutorialUI", typeof(RectTransform));
            tutGO.transform.SetParent(canvasGO.transform, false);
            var tutUI = tutGO.AddComponent<TutorialUI>();
            tutUI.panelRoot = tutGO;
            // En EditMode Awake no corre: fijar singleton por campo de respaldo (setter privado).
            var prevTut = TutorialUI.Instance;
            var tutorialInstanceProp = typeof(TutorialUI).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(tutorialInstanceProp, "TutorialUI.Instance not found");
            tutorialInstanceProp.SetValue(null, tutUI);
            try
            {
                Assert.IsTrue(InventoryUI.IsBlockedByPhoneOrTutorial());
                invUI.Open();
                buildUI.OpenStorageTab();
                Assert.IsFalse(invUI.IsOpen(), "InventoryUI no debe abrirse encima del tutorial.");
                Assert.IsFalse(buildPanel.activeSelf, "Almacén (BuildUI) no debe abrirse encima del tutorial.");

                // 2. Tutorial cerrado, Teléfono abierto
                tutGO.SetActive(false);
                Assert.IsFalse(InventoryUI.IsBlockedByPhoneOrTutorial());

                var phoneGO = new GameObject("PhoneUI", typeof(RectTransform));
                phoneGO.transform.SetParent(canvasGO.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();
                typeof(PhoneUIController).GetField("opened", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(phone, true);

                // Asegurar que PhoneUIController.Instance resuelve al mock (active cache puede estar stale).
                var phoneActiveField = typeof(PhoneUIController).GetField("active", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.IsNotNull(phoneActiveField, "PhoneUIController.active not found");
                var prevPhoneActive = phoneActiveField.GetValue(null) as PhoneUIController;
                phoneActiveField.SetValue(null, phone);
                try
                {
                    Assert.IsTrue(InventoryUI.IsBlockedByPhoneOrTutorial());
                    invUI.Open();
                    buildUI.OpenStorageTab();
                    Assert.IsFalse(invUI.IsOpen(), "InventoryUI no debe abrirse encima del teléfono.");
                    Assert.IsFalse(buildPanel.activeSelf, "Almacén (BuildUI) no debe abrirse encima del teléfono.");
                }
                finally
                {
                    phoneActiveField.SetValue(null, prevPhoneActive);
                }
            }
            finally
            {
                tutorialInstanceProp.SetValue(null, prevTut);
            }
        }

        [Test]
        public void InventoryAndBuild_HandleEscapeAndEventDrivenRefreshInSource()
        {
            string root = Path.Combine(Application.dataPath, "..");
            string invSrc = File.ReadAllText(Path.Combine(root, "Assets/_Projet/Scripts/UI/InventoryUI.cs"));
            string buildSrc = File.ReadAllText(Path.Combine(root, "Assets/_Projet/Scripts/UI/BuildUI.cs"));

            StringAssert.Contains("GameEvents.OnInventoryUpdated += HandleInventoryUpdated;", invSrc);
            Assert.IsTrue(
                invSrc.Contains("EscapeRouter.TryConsume") || invSrc.Contains("EscapeRouter.Register") || invSrc.Contains("KeyCode.Escape"),
                "InventoryUI debe manejar Escape/Atrás vía EscapeRouter (TryConsume/Register) o KeyCode.Escape.");
            Assert.IsTrue(
                invSrc.Contains("EscapeRouter.IsEscapePressedThisFrame()") || invSrc.Contains("KeyCode.Escape"),
                "InventoryUI debe detectar pulsación de Escape/Atrás.");
            Assert.IsTrue(
                buildSrc.Contains("EscapeRouter.TryConsume") || buildSrc.Contains("KeyCode.Escape"),
                "BuildUI debe manejar Escape/Atrás vía EscapeRouter.TryConsume o KeyCode.Escape.");
            StringAssert.Contains("IsBlockedByPhoneOrTutorial()", invSrc);
            StringAssert.Contains("IsBlockedByPhoneOrTutorial()", buildSrc);
        }
    }
}
#endif
