#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_TEXTO_GRANDE: Verifica la persistencia de VDC_TextScale, el reescalado en vivo
    /// de textos registrados sin acumulación ni división por canvas.scaleFactor (R28.4),
    /// y la ausencia de recortes en SettingsTextScaleCard a 1280x720 con Texto Grande.
    /// </summary>
    [Category("VDC_QA_TEXTO_GRANDE")]
    public class QaTextoGrandeEditModeTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private bool hadTextScaleKey;
        private float prevTextScale;

        [SetUp]
        public void SetUp()
        {
            hadTextScaleKey = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            prevTextScale = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, UIFontHelper.NormalTextScale);
            UIFontHelper.SetLargeTextEnabled(false);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            if (hadTextScaleKey)
            {
                PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, prevTextScale);
                PlayerPrefs.Save();
            }
            else
            {
                PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
                PlayerPrefs.Save();
            }
        }

        private Text CreateTestText(string name, Transform parent = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            createdObjects.Add(go);
            return go.GetComponent<Text>();
        }

        [Test]
        public void PersistPreference_SurvivesSimulatedReopen_AndNeverDropsBelowNormal()
        {
            PhoneUIController.SetTextScaleSetting(true);

            Assert.IsTrue(PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey), "Debe persistir VDC_TextScale en PlayerPrefs.");
            Assert.AreEqual(UIFontHelper.LargeTextScale, PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey), 0.001f);
            Assert.IsTrue(UIFontHelper.IsLargeTextEnabled());
            Assert.Greater(UIFontHelper.ScaleFontSize(16), 16);

            // Simular preferencia corrupta o menor a 1.0: nunca debe achicar textos (R28.4)
            PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, 0.5f);
            PlayerPrefs.Save();
            Assert.AreEqual(UIFontHelper.NormalTextScale, UIFontHelper.GetTextScale(), 0.001f);
            Assert.AreEqual(16, UIFontHelper.ScaleFontSize(16));

            PhoneUIController.SetTextScaleSetting(false);
            Assert.IsFalse(UIFontHelper.IsLargeTextEnabled());
            Assert.AreEqual(UIFontHelper.NormalTextScale, UIFontHelper.GetTextScale(), 0.001f);
        }

        [Test]
        public void ScaleFontSize_NeverDividesByCanvasScaleFactor_R28()
        {
            GameObject canvasGO = new GameObject("QaTextoGrande_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            createdObjects.Add(canvasGO);
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            UIFontHelper.SetLargeTextEnabled(true);
            int expectedLarge = UIFontHelper.ScaleFontSize(16);

            float[] factors = new float[] { 0.5f, 1.0f, 2.0f };
            for (int i = 0; i < factors.Length; i++)
            {
                canvas.scaleFactor = factors[i];
                Text txt = CreateTestText("ScaleFactorText_" + i, canvasGO.transform);
                UIFontHelper.ApplyCozyStyle(txt, 16, Color.white, false);
                Assert.AreEqual(expectedLarge, txt.fontSize,
                    $"R28.4: El tamaño de fuente no debe dividirse por canvas.scaleFactor ({factors[i]}).");
            }
        }

        [Test]
        public void SetTextScale_RefreshesLiveTrackedTexts_WithoutCompounding()
        {
            Text cozyText = CreateTestText("TrackedCozyText");
            Text modernText = CreateTestText("TrackedModernText");

            UIFontHelper.ApplyCozyStyle(cozyText, 16, Color.white, false);
            UIFontHelper.ApplyModernStyle(modernText, 15, Color.white, false);
            Assert.AreEqual(16, cozyText.fontSize);
            Assert.AreEqual(15, modernText.fontSize);

            int eventCalls = 0;
            float lastScale = 0f;
            System.Action<float> handler = s =>
            {
                eventCalls++;
                lastScale = s;
            };
            UIFontHelper.OnTextScaleChanged += handler;
            try
            {
                UIFontHelper.SetLargeTextEnabled(true);
                UIFontHelper.SetLargeTextEnabled(true);

                int expectedCozy = Mathf.RoundToInt(16 * UIFontHelper.LargeTextScale);
                int expectedModern = Mathf.RoundToInt(15 * UIFontHelper.LargeTextScale);
                Assert.AreEqual(2, eventCalls);
                Assert.AreEqual(UIFontHelper.LargeTextScale, lastScale, 0.001f);
                Assert.AreEqual(expectedCozy, cozyText.fontSize, "No debe acumular multiplicadores al reaplicar.");
                Assert.AreEqual(expectedModern, modernText.fontSize, "ApplyModernStyle también debe actualizarse en vivo.");

                UIFontHelper.SetLargeTextEnabled(false);
                Assert.AreEqual(16, cozyText.fontSize);
                Assert.AreEqual(15, modernText.fontSize);
            }
            finally
            {
                UIFontHelper.OnTextScaleChanged -= handler;
            }
        }

        [Test]
        public void BestFitTrackedText_UpdatesMaxSize_WhenLargeTextEnabled()
        {
            Text bestFitText = CreateTestText("BestFitText");
            bestFitText.resizeTextForBestFit = true;
            bestFitText.resizeTextMinSize = 14;
            bestFitText.resizeTextMaxSize = 16;

            UIFontHelper.ApplyCozyStyle(bestFitText, 16, Color.white, false);
            UIFontHelper.SetLargeTextEnabled(true);

            Assert.Greater(bestFitText.fontSize, 16);
            Assert.GreaterOrEqual(bestFitText.resizeTextMaxSize, bestFitText.fontSize,
                "BestFit no debe recortar el tamaño máximo por debajo del tamaño escalado.");
        }

        [Test]
        public void SettingsTextScaleCard_At1280x720_LargeText_UsesWrapAndExpandedHeights()
        {
            GameObject canvasGO = new GameObject("PhoneCanvas_1280x720", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            createdObjects.Add(canvasGO);
            RectTransform canvasRt = canvasGO.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(1280f, 720f);
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            GameObject phoneGO = new GameObject("PhoneUIController_Test", typeof(RectTransform));
            phoneGO.transform.SetParent(canvasGO.transform, false);
            createdObjects.Add(phoneGO);
            PhoneUIController phone = phoneGO.AddComponent<PhoneUIController>();

            UIFontHelper.SetLargeTextEnabled(true);
            phone.ShowAjustes();

            FieldInfo contentField = typeof(PhoneUIController).GetField("screenContent", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(contentField, "Debe existir el campo screenContent en PhoneUIController.");
            RectTransform content = contentField.GetValue(phone) as RectTransform;
            Assert.IsNotNull(content, "ShowAjustes debe construir screenContent.");

            Transform cardTr = content.Find("SettingsTextScaleCard");
            Assert.IsNotNull(cardTr, "Debe existir SettingsTextScaleCard.");
            LayoutElement cardLe = cardTr.GetComponent<LayoutElement>();
            Assert.IsNotNull(cardLe);
            Assert.AreEqual(-1f, cardLe.preferredHeight, "La tarjeta debe crecer con el contenido.");
            Assert.GreaterOrEqual(cardLe.minHeight, 188f,
                "En Texto Grande la tarjeta SettingsTextScaleCard debe ampliar su altura para evitar cortes.");

            Transform statusTr = cardTr.Find("TextScaleStatusLabel");
            Assert.IsNotNull(statusTr, "Debe existir TextScaleStatusLabel.");
            Text statusText = statusTr.GetComponent<Text>();
            Assert.IsNotNull(statusText);
            Assert.AreEqual(HorizontalWrapMode.Wrap, statusText.horizontalOverflow);
            Assert.AreEqual(VerticalWrapMode.Overflow, statusText.verticalOverflow);
            LayoutElement statusLe = statusTr.GetComponent<LayoutElement>();
            Assert.IsNotNull(statusLe);
            Assert.GreaterOrEqual(statusLe.preferredHeight, 40f,
                "En Texto Grande TextScaleStatusLabel debe reservar altura suficiente para 2 líneas.");
        }
    }
}
#endif
