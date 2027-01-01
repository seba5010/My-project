#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.EditorTests;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    [Category("W8_PANELES")]
    public class PanelesLegiblesEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value ?? new SaveData(); }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
            public override bool SaveGame() => true;
        }

        private EditModeStaticScope _scope;
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();
        private readonly List<ScriptableObject> _assets = new List<ScriptableObject>();
        private bool _hadTextScale;
        private float _prevTextScale;

        [SetUp]
        public void SetUp()
        {
            _hadTextScale = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            _prevTextScale = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, UIFontHelper.NormalTextScale);

            _scope = new EditModeStaticScope(
                typeof(SaveManager),
                typeof(InventoryUI),
                typeof(StaffMenuUI),
                typeof(RecipeMasteryUI),
                typeof(RecipeManager),
                typeof(RecipeMasteryManager),
                typeof(VillaDelChef.Progression.ProgressionManager),
                typeof(VillaDelChef.Economy.EconomyManager));

            CleanupSingletons();

            var saveGo = Track(new GameObject("MockSaveManager_Paneles"));
            var save = saveGo.AddComponent<MockSaveManager>();
            save.CurrentSave = new SaveData { hasStartedGame = true, tutorialCompleted = true, selectedPlayerCharacterID = "", selectedHelperCharacterID = "" };
            SetStaticField(typeof(SaveManager), "_instance", save);
        }

        [TearDown]
        public void TearDown()
        {
            CleanupSingletons();
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) UnityEngine.Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
            for (int i = _assets.Count - 1; i >= 0; i--)
            {
                if (_assets[i] != null) UnityEngine.Object.DestroyImmediate(_assets[i]);
            }
            _assets.Clear();

            _scope?.Dispose();

            if (_hadTextScale) PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, _prevTextScale);
            else PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
            PlayerPrefs.Save();
            UIFontHelper.RefreshTrackedTexts();
        }

        [Test]
        public void Inventario_EscalaNormalYMuyGrande_LegibleSinCortes()
        {
            RunForScales(root =>
            {
                InventoryUI ui = BuildInventoryUI(root);
                ui.Open();
                return (ui.panelRoot.transform, ui.closeButton != null ? ui.closeButton.transform : null);
            });
        }

        [Test]
        public void Personal_EscalaNormalYMuyGrande_LegibleSinCortes()
        {
            RunForScales(root =>
            {
                var go = Track(new GameObject("StaffMenuUI_Test"));
                go.transform.SetParent(root, false);
                var staff = go.AddComponent<StaffMenuUI>();
                SetStaticPropertyBacking(typeof(StaffMenuUI), "Instance", staff);
                staff.Open();
                GameObject menuRoot = GetInstanceField<GameObject>(staff, "menuRoot");
                Button close = GetInstanceField<Button>(staff, "closeBtn");
                Assert.IsNotNull(menuRoot);
                return (menuRoot.transform, close != null ? close.transform : null);
            });
        }

        [Test]
        public void Maestria_EscalaNormalYMuyGrande_LegibleSinCortes()
        {
            RunForScales(root =>
            {
                RecipeMasteryUI ui = RecipeMasteryUI.CreateFallbackModal();
                Assert.IsNotNull(ui, "No se pudo crear la ventana de Maestría.");
                _created.Add(ui.gameObject);
                Transform window = ui.windowTransform != null ? ui.windowTransform : ui.transform.Find("Window");
                return (window != null ? window : ui.transform, ui.closeButton != null ? ui.closeButton.transform : null);
            });
        }

        private void RunForScales(Func<Transform, (Transform panel, Transform closeBtn)> build)
        {
            float[] scales = { UIFontHelper.NormalTextScale, UIFontHelper.VeryLargeTextScale };
            for (int i = 0; i < scales.Length; i++)
            {
                CleanupSingletons();
                UIFontHelper.SetTextScale(scales[i]);
                Canvas canvas = CreateCanvas($"Canvas_{scales[i]:0.00}");
                var built = build(canvas.transform);
                AssertPanel(built.panel, built.closeBtn, scales[i]);
            }
        }

        private void AssertPanel(Transform panel, Transform closeBtn, float scale)
        {
            Assert.IsNotNull(panel, "Panel nulo.");
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel as RectTransform);
            Canvas.ForceUpdateCanvases();

            Image bg = panel.GetComponent<Image>();
            if (bg != null && bg.enabled && bg.sprite == null)
                Assert.IsTrue(IsLight(bg.color), $"Fondo debe ser claro en escala {scale}. Color={bg.color}");
            else if (bg != null && bg.enabled)
                Assert.IsTrue(IsLight(bg.color) || bg.color.a < 0.01f || bg.color == Color.white, $"Fondo debe ser claro/blanco en escala {scale}. Color={bg.color}");

            List<string> bad = new List<string>();
            Text[] texts = panel.GetComponentsInChildren<Text>(true);
            int darkCount = 0;
            for (int t = 0; t < texts.Length; t++)
            {
                Text text = texts[t];
                if (text == null || !text.gameObject.activeInHierarchy || !text.enabled) continue;
                if (string.IsNullOrEmpty(text.text)) continue;

                if (IsDark(text.color)) darkCount++;

                if (text.verticalOverflow == VerticalWrapMode.Truncate && !text.resizeTextForBestFit)
                {
                    float rectH = text.rectTransform.rect.height;
                    float prefH = text.preferredHeight;
                    if (rectH > 0f && prefH > rectH + 2f)
                        bad.Add($"{text.gameObject.name}: pref {prefH:F1} > rect {rectH:F1} texto='{Trim(text.text)}'");
                }
            }

            Assert.Greater(darkCount, 0, $"Debe haber textos oscuros sobre fondo claro en escala {scale}.");
            Assert.AreEqual(0, bad.Count, $"Textos truncados en escala {scale}:\n" + string.Join("\n", bad));

            Assert.IsNotNull(closeBtn, "Debe existir botón de cierre.");
            RectTransform closeRt = closeBtn as RectTransform;
            Assert.IsNotNull(closeRt, "Close button debe tener RectTransform.");
            Assert.GreaterOrEqual(closeRt.rect.width, 56f - 0.5f, "Botón cerrar debe medir 56px o más (ancho).");
            Assert.GreaterOrEqual(closeRt.rect.height, 56f - 0.5f, "Botón cerrar debe medir 56px o más (alto).");
            Assert.AreEqual(closeBtn.parent.childCount - 1, closeBtn.GetSiblingIndex(), "El botón cerrar debe ser el último hijo.");
        }

        private InventoryUI BuildInventoryUI(Transform root)
        {
            var invHost = Track(new GameObject("InventoryUI_Host", typeof(RectTransform)));
            invHost.transform.SetParent(root, false);

            var panel = Track(new GameObject("PanelRoot", typeof(RectTransform), typeof(Image)));
            panel.transform.SetParent(invHost.transform, false);
            panel.SetActive(false);
            panel.GetComponent<Image>().color = new Color(0.09f, 0.12f, 0.24f, 0.96f);

            var title = Track(new GameObject("Title", typeof(RectTransform), typeof(Text)));
            title.transform.SetParent(panel.transform, false);
            title.GetComponent<Text>().text = "Mochila de Ingredientes";

            var scrollGo = Track(new GameObject("InventoryScroll", typeof(RectTransform)));
            scrollGo.transform.SetParent(panel.transform, false);
            var viewport = Track(new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D)));
            viewport.transform.SetParent(scrollGo.transform, false);
            var content = Track(new GameObject("Content", typeof(RectTransform)));
            content.transform.SetParent(viewport.transform, false);

            var emptyGo = Track(new GameObject("EmptyMessage", typeof(RectTransform), typeof(Text)));
            emptyGo.transform.SetParent(panel.transform, false);

            var ui = invHost.AddComponent<InventoryUI>();
            ui.panelRoot = panel;
            ui.itemsContainer = content.transform;
            ui.emptyMessageText = emptyGo.GetComponent<Text>();

            SetStaticField(typeof(InventoryUI), "_instance", ui);
            return ui;
        }

        private Canvas CreateCanvas(string name)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            return canvas;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            _created.Add(obj);
            return obj;
        }

        private static bool IsLight(Color c)
        {
            float lum = (c.r * 0.299f) + (c.g * 0.587f) + (c.b * 0.114f);
            return lum >= 0.45f && c.a >= 0.5f;
        }

        private static bool IsDark(Color c)
        {
            float lum = (c.r * 0.299f) + (c.g * 0.587f) + (c.b * 0.114f);
            return lum <= 0.35f && c.a >= 0.8f;
        }

        private static string Trim(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            string clean = value.Replace("\n", " ").Replace("\r", " ");
            return clean.Length <= 60 ? clean : clean.Substring(0, 57) + "...";
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                var field = t.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null) { field.SetValue(null, value); return; }
            }
            var f2 = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (f2 != null) { f2.SetValue(null, value); return; }
            Assert.Fail($"Static field '{fieldName}' not found on {type.Name}");
        }

        private static void SetStaticPropertyBacking(Type type, string propName, object value)
        {
            var field = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) { field.SetValue(null, value); return; }
            var prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite) { prop.SetValue(null, value); return; }
            Assert.Fail($"{type.Name}.{propName} backing field not found");
        }

        private static T GetInstanceField<T>(object target, string fieldName) where T : class
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{fieldName} not found");
            return field.GetValue(target) as T;
        }

        private void CleanupSingletons()
        {
            foreach (StaffMenuUI s in UnityEngine.Object.FindObjectsByType<StaffMenuUI>(FindObjectsInactive.Include))
                if (s != null) UnityEngine.Object.DestroyImmediate(s.gameObject);
            foreach (RecipeMasteryUI m in UnityEngine.Object.FindObjectsByType<RecipeMasteryUI>(FindObjectsInactive.Include))
                if (m != null) UnityEngine.Object.DestroyImmediate(m.gameObject);
            foreach (InventoryUI inv in UnityEngine.Object.FindObjectsByType<InventoryUI>(FindObjectsInactive.Include))
                if (inv != null) UnityEngine.Object.DestroyImmediate(inv.gameObject);
            var modal = GameObject.Find("ModalOverlay_Canvas");
            if (modal != null) UnityEngine.Object.DestroyImmediate(modal);

            SetStaticField(typeof(InventoryUI), "_instance", null);
            SetStaticPropertyBacking(typeof(StaffMenuUI), "Instance", null);
            SetStaticField(typeof(RecipeMasteryUI), "_instance", null);
        }
    }
}
#endif
