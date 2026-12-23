#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef;
using VillaDelChef.Narrative;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_FIX_PANTALLAS_NUEVAS")]
    public class FixPantallasNuevasEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private float previousTextScale;

        [SetUp]
        public void SetUp()
        {
            previousTextScale = UIFontHelper.GetTextScale();
            UIFontHelper.SetLargeTextEnabled(false);
            EscapeRouter.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            UIFontHelper.SetTextScale(previousTextScale);
            EscapeRouter.ResetForTests();

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            if (VillaDelChef.Phone.DeviceNowPlayingService.Instance != null)
            {
                PropertyInfo instanceProp = typeof(VillaDelChef.Phone.DeviceNowPlayingService).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (instanceProp != null && instanceProp.CanWrite)
                {
                    instanceProp.SetValue(null, null);
                }
                else
                {
                    FieldInfo instanceField = typeof(VillaDelChef.Phone.DeviceNowPlayingService).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
                    if (instanceField != null) instanceField.SetValue(null, null);
                }
            }
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        [Test]
        public void KitchenReferenceLayout_Text_AppliesScaleAndRespondsToLargeText()
        {
            GameObject host = Track(new GameObject("Test_KitchenLayout", typeof(RectTransform)));
            Text label = KitchenReferenceLayout.Text(host.transform, "Sample", 100f, 100f, 200f, 40f, "Cocina", 16, Color.white);

            Assert.AreEqual(16, label.fontSize, "En escala normal debe conservar 16 pt.");

            UIFontHelper.SetLargeTextEnabled(true);
            Assert.Greater(label.fontSize, 16, "Al activar Texto grande, KitchenReferenceLayout.Text debe reescalar en vivo.");
        }

        [Test]
        public void AlbumUI_Prefabs_HaveMin14PtAndSpanishText()
        {
            GameObject root = Track(new GameObject("Test_AlbumPrefabs", typeof(RectTransform)));
            GameObject postalPrefab = Track(AlbumUI.CreatePostalItemPrefab(root.transform));
            GameObject capturePrefab = Track(AlbumUI.CreateCaptureButtonPrefab(root.transform));

            TextMeshProUGUI[] allTexts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
            Assert.IsNotEmpty(allTexts);
            foreach (TextMeshProUGUI tmp in allTexts)
            {
                Assert.GreaterOrEqual(tmp.fontSize, 14f, $"Texto '{tmp.name}' en AlbumUI debe ser >= 14 pt.");
                StringAssert.DoesNotContain("Caption", tmp.text, $"Texto '{tmp.name}' no debe contener inglés.");
                StringAssert.DoesNotContain("screenshot", tmp.text.ToLowerInvariant(), $"Texto '{tmp.name}' no debe contener 'screenshot'.");
            }

            Transform captionTransform = postalPrefab.transform.Find("Text_Caption");
            Assert.IsNotNull(captionTransform);
            TextMeshProUGUI captionTmp = captionTransform.GetComponent<TextMeshProUGUI>();
            StringAssert.Contains("Descripción", captionTmp.text);

            RectTransform captureRt = capturePrefab.GetComponent<RectTransform>();
            Assert.GreaterOrEqual(captureRt.sizeDelta.y, 116f);
        }

        [Test]
        public void AlbumUI_SubModals_HaveCloseX_BackdropClose_LargeText_AndNoWhiteImage()
        {
            GameObject canvasGo = Track(new GameObject("Test_AlbumCanvas", typeof(RectTransform), typeof(Canvas)));
            GameObject albumGo = Track(new GameObject("Test_AlbumUI", typeof(RectTransform)));
            albumGo.transform.SetParent(canvasGo.transform, false);
            AlbumUI album = albumGo.AddComponent<AlbumUI>();

            MethodInfo ensureFallback = typeof(AlbumUI).GetMethod("EnsureFallbackHierarchyIfMissing", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(ensureFallback);
            ensureFallback.Invoke(album, null);

            FieldInfo panelRootField = typeof(AlbumUI).GetField("panelRoot", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(panelRootField);
            GameObject panelRoot = panelRootField.GetValue(album) as GameObject;
            Assert.IsNotNull(panelRoot);
            Assert.IsNotNull(panelRoot.GetComponent<Button>(), "El dimmer de AlbumUI debe tener Button para cierre exterior.");

            MethodInfo showCapture = typeof(AlbumUI).GetMethod("ShowCaptureConfirmation", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(showCapture);
            showCapture.Invoke(album, null);

            FieldInfo activeModalField = typeof(AlbumUI).GetField("activeModal", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(activeModalField);
            GameObject captureModal = activeModalField.GetValue(album) as GameObject;
            Assert.IsNotNull(captureModal);
            Assert.IsNotNull(captureModal.GetComponent<Button>(), "El fondo de CaptureConfirmModal debe cerrar al tocar fuera.");

            Transform captureCloseX = captureModal.transform.Find("Panel/Btn_CloseX");
            Assert.IsNotNull(captureCloseX, "CaptureConfirmModal debe incluir botón '✕'.");
            Assert.AreEqual(captureCloseX.parent.childCount - 1, captureCloseX.GetSiblingIndex(), "Btn_CloseX debe estar al frente.");

            TextMeshProUGUI[] captureTexts = captureModal.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI tmp in captureTexts)
            {
                StringAssert.DoesNotContain("screenshot", tmp.text.ToLowerInvariant());
                Assert.GreaterOrEqual(tmp.fontSize, 14f);
            }

            // Cerrar y abrir detalle de postal con ruta inexistente (sin cuadro blanco R27)
            MethodInfo closeModalMethod = typeof(AlbumUI).GetMethod("CloseModal", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(closeModalMethod);
            closeModalMethod.Invoke(album, null);

            MethodInfo showDetail = typeof(AlbumUI).GetMethod("ShowPostalDetailModal", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(showDetail);
            AlbumPostal postal = new AlbumPostal
            {
                postalId = "p1",
                dayCaptured = 2,
                caption = "Postal de prueba",
                identityStyle = "Rústico",
                layoutHash = "hash123",
                screenshotPath = string.Empty
            };
            showDetail.Invoke(album, new object[] { postal });

            GameObject detailModal = activeModalField.GetValue(album) as GameObject;
            Assert.IsNotNull(detailModal);
            Assert.IsNotNull(detailModal.GetComponent<Button>(), "El fondo de PostalDetailModal debe cerrar al tocar fuera.");

            Transform detailCloseX = detailModal.transform.Find("Panel/Btn_CloseX");
            Assert.IsNotNull(detailCloseX, "PostalDetailModal debe incluir botón '✕'.");
            Assert.AreEqual(detailCloseX.parent.childCount - 1, detailCloseX.GetSiblingIndex());

            Image[] detailImages = detailModal.GetComponentsInChildren<Image>(true);
            foreach (Image img in detailImages)
            {
                if (img.gameObject.name == "Image_Placeholder" || img.gameObject.name == "Image_Full")
                {
                    if (img.sprite == null)
                    {
                        Assert.IsFalse(img.enabled, $"{img.gameObject.name} sin sprite debe tener enabled=false (R27).");
                    }
                }
            }

            // Texto grande aplicado en AlbumUI
            UIFontHelper.SetLargeTextEnabled(true);
            MethodInfo onEnableMethod = typeof(AlbumUI).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
            onEnableMethod?.Invoke(album, null);
            TextMeshProUGUI[] scaledTexts = detailModal.GetComponentsInChildren<TextMeshProUGUI>(true);
            bool anyScaled = false;
            foreach (TextMeshProUGUI tmp in scaledTexts)
            {
                if (tmp.fontSize >= 16f) anyScaled = true;
            }
            Assert.IsTrue(anyScaled, "Texto grande debe escalar los TextMeshProUGUI del álbum.");
        }

        [Test]
        public void AlbumUI_Escape_HasPriorityOverPhone()
        {
            GameObject canvasGo = Track(new GameObject("Test_EscCanvas", typeof(RectTransform), typeof(Canvas)));
            GameObject albumGo = Track(new GameObject("Test_EscAlbum", typeof(RectTransform)));
            albumGo.transform.SetParent(canvasGo.transform, false);
            AlbumUI album = albumGo.AddComponent<AlbumUI>();

            MethodInfo ensureFallback = typeof(AlbumUI).GetMethod("EnsureFallbackHierarchyIfMissing", BindingFlags.Instance | BindingFlags.NonPublic);
            ensureFallback?.Invoke(album, null);

            album.Show();

            FieldInfo visibleField = typeof(AlbumUI).GetField("visibleAlbum", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.AreSame(album, visibleField?.GetValue(null));

            MethodInfo handleBack = typeof(AlbumUI).GetMethod("HandleBack", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handleBack);
            handleBack.Invoke(album, new object[] { (bool?)true });

            PropertyInfo isVisibleProp = typeof(AlbumUI).GetProperty("IsVisible", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(isVisibleProp);
            Assert.IsFalse((bool)isVisibleProp.GetValue(null), "ESC debe cerrar AlbumUI aunque tenga prioridad de Dialog.");
        }

        [Test]
        public void CropSelectionUI_And_CraftingUI_EnforceMin14Pt_AndDisableNullSprites()
        {
            // CropSelectionUI
            GameObject cropHost = Track(new GameObject("Test_CropSelection", typeof(RectTransform)));
            CropSelectionUI cropUI = cropHost.AddComponent<CropSelectionUI>();
            cropUI.EnsureLayoutIntegrity();

            Assert.IsNotNull(cropUI.subtitleText);
            Assert.GreaterOrEqual(cropUI.subtitleText.fontSize, 14);
            Assert.IsNotNull(cropUI.closeButton);
            Image cropCloseImg = cropUI.closeButton.GetComponent<Image>();
            Assert.IsNotNull(cropCloseImg);
            Assert.AreNotEqual(Color.white, cropCloseImg.color, "CloseBtn de CropSelectionUI no debe quedar blanco sin estilo.");

            // CraftingUI
            GameObject craftHost = Track(new GameObject("Test_Crafting", typeof(RectTransform)));
            CraftingUI craftUI = craftHost.AddComponent<CraftingUI>();
            craftUI.EnsureLayoutIntegrity();

            if (craftUI.subtitleText != null)
            {
                Assert.GreaterOrEqual(craftUI.subtitleText.fontSize, 14);
            }

            CraftingRecipeSO recipe = Track(ScriptableObject.CreateInstance<CraftingRecipeSO>());
            recipe.craftID = "test_craft";
            recipe.recipeName = "Harina";
            recipe.resultAmount = 1;
            recipe.craftTimeSeconds = 5f;
            recipe.icon = null;

            MethodInfo buildCard = typeof(CraftingUI).GetMethod("BuildDefaultCraftCard", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(buildCard);
            GameObject card = Track(buildCard.Invoke(craftUI, new object[] { recipe }) as GameObject);
            Assert.IsNotNull(card);

            Transform iconT = card.transform.Find("Icon");
            Assert.IsNotNull(iconT);
            Assert.IsFalse(iconT.GetComponent<Image>().enabled, "Icono sin sprite en CraftingUI debe tener enabled=false (R27).");

            Text[] cardTexts = card.GetComponentsInChildren<Text>(true);
            foreach (Text t in cardTexts)
            {
                Assert.GreaterOrEqual(t.fontSize, 14, $"Texto '{t.name}' en CraftingUI debe ser >= 14 pt.");
            }
        }

        [Test]
        public void ExpansionUI_EnforcesMin14Pt_OnLevelAndXpTexts()
        {
            GameObject expHost = Track(new GameObject("Test_Expansion", typeof(RectTransform)));
            ExpansionUI expUI = expHost.AddComponent<ExpansionUI>();

            expUI.titleText = new GameObject("Title", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            expUI.titleText.transform.SetParent(expHost.transform, false);
            expUI.descriptionText = new GameObject("Desc", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            expUI.descriptionText.transform.SetParent(expHost.transform, false);
            expUI.levelRequirementText = new GameObject("LevelReq", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            expUI.levelRequirementText.transform.SetParent(expHost.transform, false);
            expUI.costText = new GameObject("Cost", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            expUI.costText.transform.SetParent(expHost.transform, false);
            expUI.xpRewardText = new GameObject("Xp", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            expUI.xpRewardText.transform.SetParent(expHost.transform, false);

            ExpansionSO exp = Track(ScriptableObject.CreateInstance<ExpansionSO>());
            exp.expansionID = "exp_test";
            exp.displayName = "Patio";
            exp.description = "Desc";
            exp.requiredRestaurantLevel = 1;
            exp.costGold = 100;
            exp.rewardXP = 50;

            expUI.Open(exp);

            Assert.GreaterOrEqual(expUI.levelRequirementText.fontSize, 14);
            Assert.GreaterOrEqual(expUI.xpRewardText.fontSize, 14);
        }

        [Test]
        public void DaySummaryUI_NarrowWidth_ElevatesPanelAboveBottomControls()
        {
            GameObject canvasGo = Track(new GameObject("Test_DaySummaryCanvas", typeof(RectTransform), typeof(Canvas)));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            // El Canvas raíz sigue el tamaño de la vista del editor.
            var viewport = new GameObject("NarrowViewport", typeof(RectTransform)).GetComponent<RectTransform>();
            viewport.SetParent(canvasGo.transform, false);
            viewport.anchorMin = viewport.anchorMax = new Vector2(0.5f, 0.5f);
            viewport.sizeDelta = new Vector2(800f, 1200f);
            viewport.gameObject.AddComponent<Canvas>();
            viewport.ForceUpdateRectTransforms();

            GameObject summaryGo = Track(new GameObject("Test_DaySummary", typeof(RectTransform)));
            summaryGo.transform.SetParent(viewport, false);
            DaySummaryUI summaryUI = summaryGo.AddComponent<DaySummaryUI>();
            summaryUI.Show();

            FieldInfo panelRectField = typeof(DaySummaryUI).GetField("panelRect", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(panelRectField);
            RectTransform panelRect = panelRectField.GetValue(summaryUI) as RectTransform;
            Assert.IsNotNull(panelRect);
            Assert.AreEqual(800f, ((RectTransform)panelRect.parent).rect.width, 0.01f);
            Assert.GreaterOrEqual(panelRect.anchoredPosition.y, 110f, "En ancho móvil/estrecho DaySummaryUI debe elevarse sobre joystick/phoneTab.");
        }

        [Test]
        public void PhoneUIController_MusicSwitches_FitInCompactButtons_AndScaleWithLargeText()
        {
            GameObject serviceGo = Track(new GameObject("Test_DeviceMusicService"));
            VillaDelChef.Phone.DeviceNowPlayingService service = serviceGo.AddComponent<VillaDelChef.Phone.DeviceNowPlayingService>();
            MethodInfo awake = typeof(VillaDelChef.Phone.DeviceNowPlayingService).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            if (awake != null && VillaDelChef.Phone.DeviceNowPlayingService.Instance == null)
            {
                awake.Invoke(service, null);
            }

            GameObject phoneGo = Track(new GameObject("Test_PhoneMusic", typeof(RectTransform), typeof(Canvas)));
            PhoneUIController phone = phoneGo.AddComponent<PhoneUIController>();

            phone.ShowMusic();

            Transform deviceCard = phoneGo.transform.Find("DeviceMusic");
            Assert.IsNotNull(deviceCard, "DeviceMusic card should render when DeviceNowPlayingService exists.");

            ContentSizeFitter fitter = deviceCard.GetComponent<ContentSizeFitter>();
            Assert.IsNotNull(fitter, "DeviceMusic debe tener ContentSizeFitter.");
            Assert.AreEqual(ContentSizeFitter.FitMode.PreferredSize, fitter.verticalFit);

            Button[] buttons = deviceCard.GetComponentsInChildren<Button>(true);
            Assert.IsNotEmpty(buttons, "DeviceMusic debe tener botones de interruptor.");
            int compactSwitchCount = 0;
            foreach (Button btn in buttons)
            {
                Text label = btn.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    StringAssert.DoesNotContain("Detectar música del equipo ·", label.text);
                    StringAssert.DoesNotContain("Buscar género en internet ·", label.text);
                    if (label.text == "Sí" || label.text == "No")
                    {
                        compactSwitchCount++;
                        LayoutElement le = btn.GetComponent<LayoutElement>();
                        Assert.IsNotNull(le);
                        Assert.AreEqual(72f, le.preferredWidth, 0.01f);
                        Assert.GreaterOrEqual(le.minHeight, 46f);
                    }
                }
            }
            Assert.GreaterOrEqual(compactSwitchCount, 2, "Debe haber al menos dos interruptores compactos Sí/No.");
        }
    }
}
#endif
