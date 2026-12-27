#if UNITY_EDITOR
using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.EditorTests;
using VillaDelChef.Social;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class AjustesTelefonoEditModeTests
    {
        private EditModeStaticScope _scope;
        private PhoneUIController _phone;
        private bool _hadTextScale;
        private float _prevTextScale;
        private bool _hadShareActivity;
        private int _prevShareActivity;

        [SetUp]
        public void SetUp()
        {
            _hadTextScale = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            _prevTextScale = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, UIFontHelper.NormalTextScale);
            _hadShareActivity = PlayerPrefs.HasKey(EstadisticasClient.ShareActivityPrefsKey);
            _prevShareActivity = PlayerPrefs.GetInt(EstadisticasClient.ShareActivityPrefsKey, 1);

            UIFontHelper.SetLargeTextEnabled(false);
            EstadisticasClient.CompartirActividadHabilitado = true;

            _scope = new EditModeStaticScope();
            foreach (PhoneUIController existingPhone in UnityEngine.Object.FindObjectsByType<PhoneUIController>(FindObjectsInactive.Include))
            {
                if (existingPhone != null) UnityEngine.Object.DestroyImmediate(existingPhone.gameObject);
            }
            GameObject existingCanvas = GameObject.Find("PhoneCanvas_Root");
            if (existingCanvas != null) UnityEngine.Object.DestroyImmediate(existingCanvas);

            _phone = PhoneUIController.EnsureInstalled();
            Assert.IsNotNull(_phone);
        }

        [TearDown]
        public void TearDown()
        {
            if (_phone != null) UnityEngine.Object.DestroyImmediate(_phone.gameObject);
            GameObject canvas = GameObject.Find("PhoneCanvas_Root");
            if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas);
            _scope?.Dispose();

            if (_hadTextScale) PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, _prevTextScale);
            else PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);

            if (_hadShareActivity) PlayerPrefs.SetInt(EstadisticasClient.ShareActivityPrefsKey, _prevShareActivity);
            else PlayerPrefs.DeleteKey(EstadisticasClient.ShareActivityPrefsKey);

            PlayerPrefs.Save();
            UIFontHelper.RefreshTrackedTexts();
        }

        [Test]
        public void Ajustes_CuatroBotones_TienenMascaraCompartida_FondoDistintoATarjeta_YContrasteMinimo45()
        {
            _phone.OpenToView(PhoneUIController.View.Ajustes);

            Transform content = FindScreenContent();
            Transform audioCard = FindDeep(content, "SettingsAudioCard");
            Transform textCard = FindDeep(content, "SettingsTextScaleCard");
            Transform activityCard = FindDeep(content, "SettingsActivityCard");
            Assert.IsNotNull(audioCard);
            Assert.IsNotNull(textCard);
            Assert.IsNotNull(activityCard);

            Assert.GreaterOrEqual(audioCard.GetComponent<VerticalLayoutGroup>().padding.left, 20);
            Assert.GreaterOrEqual(textCard.GetComponent<VerticalLayoutGroup>().padding.left, 20);
            Assert.GreaterOrEqual(activityCard.GetComponent<VerticalLayoutGroup>().padding.left, 20);

            AssertSettingsButton(textCard, "BtnTextScale_Normal", expectSelected: true);
            AssertSettingsButton(textCard, "BtnTextScale_Large", expectSelected: false);
            AssertSettingsButton(activityCard, "BtnShareActivity_On", expectSelected: true);
            AssertSettingsButton(activityCard, "BtnShareActivity_Off", expectSelected: false);
        }

        [Test]
        public void Ajustes_TocarCadaBoton_CambiaValorYMarca()
        {
            _phone.OpenToView(PhoneUIController.View.Ajustes);

            ClickButton(FindScreenContent(), "BtnTextScale_Large");
            Assert.IsTrue(UIFontHelper.IsLargeTextEnabled());
            AssertHasCheckPrefix(FindDeep(FindScreenContent(), "BtnTextScale_Large"), true);
            AssertHasCheckPrefix(FindDeep(FindScreenContent(), "BtnTextScale_Normal"), false);

            ClickButton(FindScreenContent(), "BtnTextScale_Normal");
            Assert.IsFalse(UIFontHelper.IsLargeTextEnabled());
            AssertHasCheckPrefix(FindDeep(FindScreenContent(), "BtnTextScale_Normal"), true);
            AssertHasCheckPrefix(FindDeep(FindScreenContent(), "BtnTextScale_Large"), false);

            ClickButton(FindScreenContent(), "BtnShareActivity_Off");
            Assert.IsFalse(EstadisticasClient.CompartirActividadHabilitado);
            AssertHasCheckPrefix(FindDeep(FindScreenContent(), "BtnShareActivity_Off"), true);
            AssertHasCheckPrefix(FindDeep(FindScreenContent(), "BtnShareActivity_On"), false);

            ClickButton(FindScreenContent(), "BtnShareActivity_On");
            Assert.IsTrue(EstadisticasClient.CompartirActividadHabilitado);
            AssertHasCheckPrefix(FindDeep(FindScreenContent(), "BtnShareActivity_On"), true);
            AssertHasCheckPrefix(FindDeep(FindScreenContent(), "BtnShareActivity_Off"), false);
        }

        [Test]
        public void Misiones_Filtros_TienenMascaraCompartida_YContrasteMinimo45()
        {
            _phone.OpenToView(PhoneUIController.View.Misiones);
            AssertMissionFilterPills();

            ClickButton(FindScreenContent(), "Pill_Comerciantes");
            Assert.AreEqual(PhoneUIController.MissionTab.Comerciantes, _phone.CurrentMissionTab);
            AssertMissionFilterPills();
        }

        private void AssertMissionFilterPills()
        {
            Transform content = FindScreenContent();
            Transform tabRow = FindDeep(content, "MissionsFilterTabs");
            Assert.IsNotNull(tabRow);
            Color rowColor = tabRow.GetComponent<Image>().color;

            string[] pillNames = { "Pill_Historia", "Pill_Comerciantes", "Pill_Diarias", "Pill_Hechas" };
            foreach (string pillName in pillNames)
            {
                Transform pill = FindDeep(tabRow, pillName);
                Assert.IsNotNull(pill, "Falta el filtro " + pillName);

                Image img = pill.GetComponent<Image>();
                AssertSharedMask(img, pillName);

                LayoutElement le = pill.GetComponent<LayoutElement>();
                Assert.GreaterOrEqual(le.minHeight, 44f, pillName + " debe tener alto táctil mínimo 44");

                Text txt = pill.GetComponentInChildren<Text>(true);
                Assert.IsNotNull(txt);
                float contrast = ContrastRatio(txt.color, img.color);
                Assert.GreaterOrEqual(contrast, 4.5f, $"{pillName} contraste insuficiente: {contrast:F2}");

                bool isSelected = pillName == "Pill_" + _phone.CurrentMissionTab;
                if (isSelected)
                {
                    Assert.Greater(ColorDistance(img.color, rowColor), 0.1f, pillName + " activo debe distinguirse de la barra");
                }
            }
        }

        private static void AssertSettingsButton(Transform card, string buttonName, bool expectSelected)
        {
            Transform btnTr = FindDeep(card, buttonName);
            Assert.IsNotNull(btnTr, "Falta el botón " + buttonName);

            Image img = btnTr.GetComponent<Image>();
            AssertSharedMask(img, buttonName);

            LayoutElement le = btnTr.GetComponent<LayoutElement>();
            Assert.GreaterOrEqual(le.minHeight, 44f, buttonName + " debe tener alto táctil mínimo 44");

            Color cardColor = card.GetComponent<Image>().color;
            Assert.Greater(ColorDistance(img.color, cardColor), 0.05f, buttonName + " debe tener fondo distinto al de la tarjeta");

            Text txt = btnTr.GetComponentInChildren<Text>(true);
            Assert.IsNotNull(txt);
            float contrast = ContrastRatio(txt.color, img.color);
            Assert.GreaterOrEqual(contrast, 4.5f, $"{buttonName} contraste insuficiente: {contrast:F2}");

            Assert.IsNotNull(btnTr.GetComponent<Outline>(), buttonName + " debe tener borde visible");
            AssertHasCheckPrefix(btnTr, expectSelected);
        }

        private static void AssertSharedMask(Image img, string name)
        {
            Assert.IsNotNull(img, name + " sin Image");
            Assert.IsTrue(img.enabled, name + " Image deshabilitada");
            Assert.IsNotNull(img.sprite, name + " sin Sprite");
            Assert.IsNotNull(img.sprite.texture, name + " sin textura en Sprite");
            Assert.AreEqual("PhoneButtonMask", img.sprite.texture.name, name + " debe usar la máscara compartida sin márgenes transparentes");
        }

        private static void AssertHasCheckPrefix(Transform btnTr, bool expected)
        {
            Assert.IsNotNull(btnTr);
            Text txt = btnTr.GetComponentInChildren<Text>(true);
            Assert.IsNotNull(txt);
            bool hasPrefix = txt.text.StartsWith("✓ ", StringComparison.Ordinal)
                || txt.text.StartsWith("• ", StringComparison.Ordinal)
                || txt.text.StartsWith("* ", StringComparison.Ordinal);
            Assert.AreEqual(expected, hasPrefix, $"Marca inesperada en {btnTr.name}: '{txt.text}'");
        }

        private static void ClickButton(Transform root, string buttonName)
        {
            Transform btnTr = FindDeep(root, buttonName);
            Assert.IsNotNull(btnTr, "No se encontró el botón " + buttonName);
            Button btn = btnTr.GetComponent<Button>();
            Assert.IsNotNull(btn, buttonName + " no tiene Button");
            btn.onClick.Invoke();
        }

        private Transform FindScreenContent()
        {
            GameObject canvas = GameObject.Find("PhoneCanvas_Root");
            Assert.IsNotNull(canvas);
            Transform content = FindDeep(canvas.transform, "ScreenContent");
            Assert.IsNotNull(content);
            return content;
        }

        private static Transform FindDeep(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDeep(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static float ColorDistance(Color a, Color b)
        {
            float dr = a.r - b.r;
            float dg = a.g - b.g;
            float db = a.b - b.b;
            return Mathf.Sqrt(dr * dr + dg * dg + db * db);
        }

        private static float ContrastRatio(Color a, Color b)
        {
            float la = RelativeLuminance(a);
            float lb = RelativeLuminance(b);
            float lighter = Mathf.Max(la, lb);
            float darker = Mathf.Min(la, lb);
            return (lighter + 0.05f) / (darker + 0.05f);
        }

        private static float RelativeLuminance(Color c)
        {
            float r = Linearize(c.r);
            float g = Linearize(c.g);
            float b = Linearize(c.b);
            return 0.2126f * r + 0.7152f * g + 0.0722f * b;
        }

        private static float Linearize(float channel)
        {
            return channel <= 0.03928f
                ? channel / 12.92f
                : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        }
    }
}
#endif
