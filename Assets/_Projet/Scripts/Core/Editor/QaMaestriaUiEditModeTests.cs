#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de QA_MAESTRIA_UI (R27, R28, 4.6.1) para RecipeMasteryUI y RecipeLockTooltip.
    /// </summary>
    [TestFixture]
    [Category("VDC_QA_MAESTRIA_UI")]
    public class QaMaestriaUiEditModeTests
    {
        private GameObject canvasGO;
        private Canvas canvas;
        private CanvasScaler scaler;

        [SetUp]
        public void SetUp()
        {
            canvasGO = new GameObject("TestMasteryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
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
        public void MasteryIcons_DisableImageWhenMissingSprite_AndFallbackToOutputIngredientOrFoodInUse()
        {
            var panel = new GameObject("MasteryModal", typeof(RectTransform));
            panel.transform.SetParent(canvasGO.transform, false);
            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(panel.transform, false);

            var ui = panel.AddComponent<RecipeMasteryUI>();
            ui.panelRoot = panel;
            ui.listContainer = content;

            var missingRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            missingRecipe.recipeID = "__missing_qa_recipe__";
            missingRecipe.recipeName = "Plato Sin Icono";
            missingRecipe.sellPrice = 50;

            var tex = new Texture2D(16, 16);
            var ingSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            var outIng = ScriptableObject.CreateInstance<IngredientSO>();
            outIng.ingredientID = "__out_ing_qa__";
            outIng.icon = ingSprite;

            var outIngRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            outIngRecipe.recipeID = "__out_ing_recipe__";
            outIngRecipe.recipeName = "Plato Con OutputIngredient";
            outIngRecipe.outputIngredient = outIng;
            outIngRecipe.sellPrice = 60;

            var foodInUseRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            foodInUseRecipe.recipeID = "rec_completo_italiano";
            foodInUseRecipe.recipeName = "Completo Italiano";
            foodInUseRecipe.sellPrice = 80;

            try
            {
                var createCard = typeof(RecipeMasteryUI).GetMethod("CreateRecipeMasteryCard", BindingFlags.Instance | BindingFlags.NonPublic);
                var createClue = typeof(RecipeMasteryUI).GetMethod("CreateRecipeClueCard", BindingFlags.Instance | BindingFlags.NonPublic);

                createCard.Invoke(ui, new object[] { missingRecipe, true });
                createCard.Invoke(ui, new object[] { outIngRecipe, true });
                createClue.Invoke(ui, new object[] { foodInUseRecipe });

                var missingImg = content.GetChild(0).Find("Icon").GetComponent<Image>();
                Assert.IsFalse(missingImg.enabled, "Receta sin sprite debe deshabilitar Image para evitar cuadro blanco.");

                var outIngImg = content.GetChild(1).Find("Icon").GetComponent<Image>();
                Assert.IsTrue(outIngImg.enabled, "Receta con fallback outputIngredient.icon debe habilitar Image.");
                Assert.AreEqual(ingSprite, outIngImg.sprite);

                var foodInUseImg = content.GetChild(2).Find("Icon").GetComponent<Image>();
                Assert.IsTrue(foodInUseImg.enabled, "Receta sin icon pero con sprite en Resources/Food/InUse debe habilitar Image.");
                Assert.IsNotNull(foodInUseImg.sprite);
            }
            finally
            {
                Object.DestroyImmediate(missingRecipe);
                Object.DestroyImmediate(outIng);
                Object.DestroyImmediate(outIngRecipe);
                Object.DestroyImmediate(foodInUseRecipe);
                Object.DestroyImmediate(ingSprite);
                Object.DestroyImmediate(tex);
            }
        }

        [TestCase(2400f, 1080f)]
        [TestCase(1280f, 720f)]
        [TestCase(1920f, 1080f)]
        public void MasteryCardsAndTooltip_Min14Pt_RectMask2D_AndNonOverlappingLayout(float width, float height)
        {
            canvasGO.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            var modal = RecipeMasteryUI.CreateFallbackModal();
            Assert.IsNotNull(modal, "CreateFallbackModal debe construir el modal cuando no hay bloqueo.");
            modal.transform.SetParent(canvasGO.transform, false);
            modal.AdaptToScreen(true);

            Assert.IsNotNull(modal.scrollRect, "ScrollRect debe existir.");
            Assert.IsNotNull(modal.scrollRect.viewport, "Viewport debe existir.");
            Assert.IsNotNull(modal.scrollRect.viewport.GetComponent<RectMask2D>(), "Viewport debe usar RectMask2D.");

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "__long_name_qa__";
            recipe.recipeName = "Cazuela Campesina Tradicional del Valle";
            recipe.sellPrice = 120;
            recipe.unlockLevel = 4;

            var tooltipHost = new GameObject("LockedTile", typeof(RectTransform));
            tooltipHost.transform.SetParent(canvasGO.transform, false);
            var tooltip = tooltipHost.AddComponent<RecipeLockTooltip>();
            tooltip.Configure("Receta bloqueada. Sube al nivel 4 para prepararla.");

            try
            {
                var createCard = typeof(RecipeMasteryUI).GetMethod("CreateRecipeMasteryCard", BindingFlags.Instance | BindingFlags.NonPublic);
                createCard.Invoke(modal, new object[] { recipe, true });

                Transform card = modal.listContainer.GetChild(modal.listContainer.childCount - 1);
                // En EditMode no hay layout pass automático; forzar rebuild para medir rects reales.
                Canvas.ForceUpdateCanvases();
                if (modal.windowTransform != null) LayoutRebuilder.ForceRebuildLayoutImmediate(modal.windowTransform);
                LayoutRebuilder.ForceRebuildLayoutImmediate(modal.listContainer as RectTransform);
                LayoutRebuilder.ForceRebuildLayoutImmediate(card as RectTransform);
                Canvas.ForceUpdateCanvases();

                Text titleTxt = card.Find("Title").GetComponent<Text>();
                Text detailTxt = card.Find("Detail").GetComponent<Text>();

                Assert.GreaterOrEqual(titleTxt.fontSize, 14, "Titulo de tarjeta debe ser >= 14 pt.");
                Assert.GreaterOrEqual(detailTxt.fontSize, 14, "Detalle de tarjeta debe ser >= 14 pt.");

                RectTransform titleRt = titleTxt.rectTransform;
                RectTransform detailRt = detailTxt.rectTransform;
                Assert.GreaterOrEqual(titleRt.rect.width, 250f, "Ancho de titulo debe ser >= 250 px.");
                // rect.yMin/yMax son relativos al pivot de cada RectTransform (titulo: pivot superior,
                // detalle: pivot central), por lo que compararlos directamente daba un falso solapamiento.
                // Se proyectan ambos al espacio local de la tarjeta (padre comun) antes de medir.
                float titleBottom = titleRt.localPosition.y + titleRt.rect.yMin;
                float detailTop = detailRt.localPosition.y + detailRt.rect.yMax;
                Assert.GreaterOrEqual(titleBottom, detailTop - 0.5f, "Titulo y detalle no deben solaparse verticalmente.");

                Transform bubble = tooltipHost.transform.Find("TooltipBubble");
                Assert.IsNotNull(bubble, "TooltipBubble debe existir.");
                Text bubbleText = bubble.Find("TooltipText").GetComponent<Text>();
                Assert.GreaterOrEqual(bubbleText.fontSize, 14, "Texto de RecipeLockTooltip debe ser >= 14 pt.");
            }
            finally
            {
                Object.DestroyImmediate(recipe);
                Object.DestroyImmediate(tooltipHost);
                Object.DestroyImmediate(modal.gameObject);
            }
        }

        [Test]
        public void MasteryUI_CloseButtonLastSibling_BackdropNoRaycastOnClose_AndEscapeSupport()
        {
            var modal = RecipeMasteryUI.CreateFallbackModal();
            Assert.IsNotNull(modal);
            modal.transform.SetParent(canvasGO.transform, false);

            try
            {
                Assert.IsTrue(modal.IsOpen, "Modal debe iniciar abierto tras CreateFallbackModal.");
                Assert.IsNotNull(modal.closeButton, "CloseBtn debe existir.");
                Assert.AreEqual(modal.closeButton.transform.parent.childCount - 1, modal.closeButton.transform.GetSiblingIndex(),
                    "CloseBtn debe quedar al frente (SetAsLastSibling).");

                Assert.IsNotNull(modal.backdrop, "Backdrop de toque exterior debe existir.");
                Image bdImg = modal.backdrop.GetComponent<Image>();
                Assert.IsTrue(bdImg.raycastTarget, "Backdrop activo debe recibir toque exterior cuando el modal esta abierto.");
                Assert.IsTrue(modal.backdrop.activeSelf);

                modal.Close();
                Assert.IsFalse(modal.IsOpen, "IsOpen debe ser false al cerrar.");
                Assert.IsFalse(modal.backdrop.activeSelf, "Backdrop debe desactivarse al cerrar.");
                Assert.IsFalse(bdImg.raycastTarget, "Backdrop cerrado no debe dejar raycastTarget activo.");

                // Verificar que IsOpen no reporte true cuando panelRoot esta cerrado y el componente vive en un host activo
                var host = new GameObject("MasteryHost", typeof(RectTransform));
                host.transform.SetParent(canvasGO.transform, false);
                var childPanel = new GameObject("ChildPanel", typeof(RectTransform));
                childPanel.transform.SetParent(host.transform, false);
                childPanel.SetActive(false);
                var hostedUi = host.AddComponent<RecipeMasteryUI>();
                hostedUi.panelRoot = childPanel;
                Assert.IsFalse(hostedUi.IsOpen, "IsOpen debe ser false cuando panelRoot esta inactivo aunque el host este activo.");
                Object.DestroyImmediate(host);
            }
            finally
            {
                Object.DestroyImmediate(modal.gameObject);
            }
        }

        [Test]
        public void MasteryUI_BlocksOpeningWhenTutorialIsActive()
        {
            var tutGO = new GameObject("TutorialMock", typeof(RectTransform));
            tutGO.transform.SetParent(canvasGO.transform, false);
            var tutPanel = new GameObject("TutPanel", typeof(RectTransform));
            tutPanel.transform.SetParent(tutGO.transform, false);
            var tut = tutGO.AddComponent<TutorialUI>();
            tut.panelRoot = tutPanel;
            tutPanel.SetActive(true);

            // En EditMode Awake no corre: fijar singleton por campo de respaldo (setter privado).
            var prevTut = TutorialUI.Instance;
            var tutorialInstanceProp = typeof(TutorialUI).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(tutorialInstanceProp, "TutorialUI.Instance not found");
            tutorialInstanceProp.SetValue(null, tut);
            try
            {
                Assert.IsTrue(RecipeMasteryUI.IsBlockedByPhoneOrTutorial(), "Debe detectar tutorial activo.");
                Assert.IsNull(RecipeMasteryUI.CreateFallbackModal(), "CreateFallbackModal no debe abrirse encima del tutorial.");
            }
            finally
            {
                tutorialInstanceProp.SetValue(null, prevTut);
                Object.DestroyImmediate(tutGO);
            }
        }

        [Test]
        public void MasteryUI_RefreshesOnCookingEvents_WithoutRecreatingEveryFrame()
        {
            string scriptPath = Path.GetFullPath("Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs");
            string src = File.ReadAllText(scriptPath);
            Assert.IsTrue(src.Contains("GameEvents.OnRecipeMasteryUpgraded"), "Debe suscribirse a OnRecipeMasteryUpgraded.");
            Assert.IsTrue(src.Contains("GameEvents.OnCustomerServed"), "Debe suscribirse a OnCustomerServed.");
            Assert.IsTrue(src.Contains("GameEvents.OnDishReady"), "Debe suscribirse a OnDishReady.");
            Assert.IsTrue(src.Contains("IsEscapePressed"), "Debe soportar cierre por Escape (New Input System + Legacy).");
            Assert.IsFalse(src.Contains("RefreshUI();\n        private static bool IsEscapePressed"), "No debe recrear la lista cada frame en Update.");
        }

        [Test]
        public void RecipeLockTooltip_HidesOnDisable_SoItNeverSticksAfterClosingPanel()
        {
            var host = new GameObject("LockedCard", typeof(RectTransform));
            host.transform.SetParent(canvasGO.transform, false);
            var tooltip = host.AddComponent<RecipeLockTooltip>();
            tooltip.Configure("Receta bloqueada. Sube al nivel 2 para prepararla.");

            var evt = new PointerEventData(EventSystem.current);
            tooltip.OnPointerClick(evt);

            Transform bubble = host.transform.Find("TooltipBubble");
            Assert.IsNotNull(bubble);
            Assert.IsTrue(bubble.gameObject.activeSelf, "Tooltip debe mostrarse al tocar la tarjeta bloqueada.");

            host.SetActive(false);
            // En EditMode OnDisable puede no ejecutarse al desactivar; invocamos el contrato explícitamente.
            var onDisableMethod = typeof(RecipeLockTooltip).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(onDisableMethod, "RecipeLockTooltip.OnDisable not found");
            onDisableMethod.Invoke(tooltip, null);
            Assert.IsFalse(bubble.gameObject.activeSelf, "Tooltip debe ocultarse en OnDisable para no quedar pegado al cerrar el panel.");

            host.SetActive(true);
            Assert.IsFalse(bubble.gameObject.activeSelf, "Al reabrir el panel, el tooltip no debe reaparecer pegado.");
        }
    }
}
#endif
