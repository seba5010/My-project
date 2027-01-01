#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.EditorTests;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class TelefonoLetraGrandeEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private EditModeStaticScope _scope;
        private PhoneUIController _phone;
        private GameObject _saveGo;
        private bool _hadTextScale;
        private float _prevTextScale;

        [SetUp]
        public void SetUp()
        {
            _hadTextScale = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            _prevTextScale = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, UIFontHelper.NormalTextScale);
            UIFontHelper.SetTextScale(UIFontHelper.VeryLargeTextScale);

            _scope = new EditModeStaticScope();
            foreach (PhoneUIController existing in UnityEngine.Object.FindObjectsByType<PhoneUIController>(FindObjectsInactive.Include))
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            GameObject canvas = GameObject.Find("PhoneCanvas_Root");
            if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas);
            foreach (SaveManager existing in UnityEngine.Object.FindObjectsByType<SaveManager>(FindObjectsInactive.Include))
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);

            _saveGo = new GameObject("MockSaveManager");
            var mockSave = _saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData { hasStartedGame = true, tutorialCompleted = true, bankPending = 12500, bankSavings = 220300 };
            SetStaticField(typeof(SaveManager), "_instance", mockSave);

            _phone = PhoneUIController.EnsureInstalled();
            Assert.IsNotNull(_phone);
        }

        [TearDown]
        public void TearDown()
        {
            if (_phone != null) UnityEngine.Object.DestroyImmediate(_phone.gameObject);
            GameObject canvas = GameObject.Find("PhoneCanvas_Root");
            if (canvas != null) UnityEngine.Object.DestroyImmediate(canvas);
            if (_saveGo != null) UnityEngine.Object.DestroyImmediate(_saveGo);
            SetStaticField(typeof(SaveManager), "_instance", null);
            _scope?.Dispose();

            if (_hadTextScale) PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, _prevTextScale);
            else PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
            PlayerPrefs.Save();
            UIFontHelper.RefreshTrackedTexts();
        }

        [Test]
        public void Inicio_MuyGrande_TextosVisiblesNoSeCortan()
        {
            _phone.OpenToView(PhoneUIController.View.Inicio);
            AssertNoTruncatedVisibleTexts("Inicio");
            AssertLabelVisible("Inicio", "Multijugador");
            AssertLabelVisible("Inicio", "Recetario");
        }

        [Test]
        public void Ajustes_MuyGrande_BotonesMuestranTextoCompleto()
        {
            _phone.OpenToView(PhoneUIController.View.Ajustes);
            AssertNoTruncatedVisibleTexts("Ajustes");
            AssertLabelContains("Ajustes", "Muy grande");
            AssertLabelContains("Ajustes", "Normal");
        }

        [Test]
        public void Misiones_MuyGrande_FiltrosYEncabezadoVisibles()
        {
            _phone.OpenToView(PhoneUIController.View.Misiones);
            AssertNoTruncatedVisibleTexts("Misiones");
            AssertLabelVisible("Misiones", "Comerciantes");
            AssertLabelVisible("Misiones", "Historia");
            AssertLabelContains("Misiones", "Objetivos del Restaurante");
        }

        [Test]
        public void Mapa_MuyGrande_ControlesYResumenVisibles()
        {
            _phone.OpenToView(PhoneUIController.View.Mapa);
            AssertNoTruncatedVisibleTexts("Mapa");
            AssertLabelVisible("Mapa", "Dónde estoy");
        }

        [Test]
        public void Banco_MuyGrande_TextosVisiblesNoSeCortan()
        {
            _phone.OpenToView(PhoneUIController.View.Banco);
            AssertNoTruncatedVisibleTexts("Banco");
            AssertLabelContains("Banco", "Por depositar");
            AssertLabelContains("Banco", "Te queda libre");
        }

        [Test]
        public void Mensajes_MuyGrande_SinHuecoRetratoYTextoVisible()
        {
            _phone.OpenToView(PhoneUIController.View.Mensajes);
            AssertNoTruncatedVisibleTexts("Mensajes");
        }

        private void AssertNoTruncatedVisibleTexts(string screenName)
        {
            Canvas.ForceUpdateCanvases();
            Transform content = FindScreenContent();
            LayoutRebuilder.ForceRebuildLayoutImmediate(content as RectTransform);
            Canvas.ForceUpdateCanvases();

            Text[] texts = content.GetComponentsInChildren<Text>(true);
            List<string> bad = new List<string>();
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (t == null || !t.gameObject.activeInHierarchy) continue;
                if (!t.enabled) continue;
                if (string.IsNullOrEmpty(t.text)) continue;
                if (t.verticalOverflow != VerticalWrapMode.Truncate) continue;
                if (t.resizeTextForBestFit) continue;

                RectTransform rt = t.rectTransform;
                float rectH = rt.rect.height;
                float prefH = t.preferredHeight;
                if (rectH > 0f && prefH > rectH + 2f)
                    bad.Add($"{t.gameObject.name}: pref {prefH:F1} > rect {rectH:F1} texto='{Trim(t.text)}'");
            }

            Assert.AreEqual(0, bad.Count, screenName + " tiene textos truncados en Muy grande:\n" + string.Join("\n", bad));
        }

        private void AssertLabelVisible(string screenName, string expected)
        {
            Assert.IsTrue(FindText(screenName, t => t.text == expected), screenName + " no muestra '" + expected + "' en Muy grande.");
        }

        private void AssertLabelContains(string screenName, string expected)
        {
            Assert.IsTrue(FindText(screenName, t => t.text.IndexOf(expected, StringComparison.OrdinalIgnoreCase) >= 0),
                screenName + " no muestra texto con '" + expected + "' en Muy grande.");
        }

        private bool FindText(string screenName, Func<Text, bool> match)
        {
            Transform content = FindScreenContent();
            Text[] texts = content.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (t == null || !t.gameObject.activeInHierarchy || !t.enabled) continue;
                if (match(t)) return true;
            }
            return false;
        }

        private Transform FindScreenContent()
        {
            GameObject canvas = GameObject.Find("PhoneCanvas_Root");
            Assert.IsNotNull(canvas, "No se encontró PhoneCanvas_Root.");
            Transform content = FindDeep(canvas.transform, "ScreenContent");
            Assert.IsNotNull(content, "No se encontró ScreenContent.");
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

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                var field = t.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null) { field.SetValue(null, value); return; }
            }
            Assert.Fail($"Static field '{fieldName}' not found on {type.Name}");
        }

        private static string Trim(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            string clean = value.Replace("\n", " ").Replace("\r", " ");
            return clean.Length <= 60 ? clean : clean.Substring(0, 57) + "...";
        }
    }
}
#endif
