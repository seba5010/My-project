#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("FIX_ORDERCARD_TIMER")]
    public class FixOrderCardTimerEditModeTests
    {
        private readonly List<Object> spawned = new List<Object>();

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null) spawned.Add(obj);
            return obj;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                Object obj = spawned[i];
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }
            spawned.Clear();
        }

        [Test]
        public void RefreshTimer_DoesNotRewriteTextWhenDisplayedSecondUnchanged()
        {
            GameObject cardGo = Track(new GameObject("Card", typeof(RectTransform)));
            OrderCardUI card = cardGo.AddComponent<OrderCardUI>();

            GameObject textGo = Track(new GameObject("PatienceText", typeof(RectTransform), typeof(Text)));
            textGo.transform.SetParent(cardGo.transform, false);
            Text patienceText = textGo.GetComponent<Text>();
            card.patienceTimeText = patienceText;

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeName = "Cazuela";

            OrderBoardService.ActiveOrderInfo info = new OrderBoardService.ActiveOrderInfo
            {
                recipe = recipe,
                maxPatience = 60f,
                patienceRemaining = 45.2f,
                state = OrderBoardService.OrderState.Pending
            };

            card.Initialize(info, null);
            string sentinel = "__SENTINEL__";
            patienceText.text = sentinel;

            info.patienceRemaining = 45.1f;
            card.RefreshTimer();

            Assert.AreEqual(sentinel, patienceText.text,
                "Si el segundo mostrado no cambia, RefreshTimer no debe reescribir el texto.");
        }

        [Test]
        public void RefreshTimer_UpdatesTextWhenDisplayedSecondChanges()
        {
            GameObject cardGo = Track(new GameObject("Card", typeof(RectTransform)));
            OrderCardUI card = cardGo.AddComponent<OrderCardUI>();

            GameObject textGo = Track(new GameObject("PatienceText", typeof(RectTransform), typeof(Text)));
            textGo.transform.SetParent(cardGo.transform, false);
            Text patienceText = textGo.GetComponent<Text>();
            card.patienceTimeText = patienceText;

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeName = "Cazuela";

            OrderBoardService.ActiveOrderInfo info = new OrderBoardService.ActiveOrderInfo
            {
                recipe = recipe,
                maxPatience = 60f,
                patienceRemaining = 45.2f,
                state = OrderBoardService.OrderState.Pending
            };

            card.Initialize(info, null);
            string before = patienceText.text;

            info.patienceRemaining = 44.9f;
            card.RefreshTimer();

            Assert.AreNotEqual(before, patienceText.text,
                "Cuando cambia el segundo mostrado, el timer debe actualizarse.");
            Assert.AreEqual("00:44", patienceText.text);
        }

        [Test]
        public void RefreshTimer_PatienceBar_AnchorsAtZeroAndHidesWhenEmpty()
        {
            GameObject cardGo = Track(new GameObject("Card", typeof(RectTransform)));
            OrderCardUI card = cardGo.AddComponent<OrderCardUI>();

            GameObject fillGo = Track(new GameObject("PatienceFill", typeof(RectTransform), typeof(Image)));
            fillGo.transform.SetParent(cardGo.transform, false);
            Image fillImage = fillGo.GetComponent<Image>();
            fillImage.type = Image.Type.Simple;
            card.patienceFillImage = fillImage;

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeName = "Empanada";

            OrderBoardService.ActiveOrderInfo info = new OrderBoardService.ActiveOrderInfo
            {
                recipe = recipe,
                maxPatience = 50f,
                patienceRemaining = 0f,
                state = OrderBoardService.OrderState.Pending
            };

            card.Initialize(info, null);

            Assert.IsFalse(fillImage.enabled, "Con paciencia 0 no debe quedar linea suelta visible.");
            Assert.AreEqual(Vector2.zero, fillImage.rectTransform.anchorMin, "R28.3: anchorMin debe ser Vector2.zero.");
            Assert.AreEqual(Vector2.zero, fillImage.rectTransform.anchorMax, "R28.3: anchorMax debe ser Vector2.zero.");
            Assert.AreEqual(Vector2.zero, fillImage.rectTransform.pivot, "R28.3: pivot debe ser Vector2.zero.");

            info.patienceRemaining = 25f;
            card.RefreshTimer();

            Assert.IsTrue(fillImage.enabled, "Con paciencia > 0 la barra debe mostrarse.");
            Assert.AreEqual(Vector2.zero, fillImage.rectTransform.anchorMin, "R28.3: anchorMin debe mantenerse en Vector2.zero.");
            Assert.AreEqual(Vector2.zero, fillImage.rectTransform.anchorMax, "R28.3: anchorMax debe mantenerse en Vector2.zero.");
            Assert.AreEqual(Vector2.zero, fillImage.rectTransform.pivot, "R28.3: pivot debe mantenerse en Vector2.zero.");
        }

        [Test]
        public void RefreshTimer_DoesNotRewriteBarForImperceptibleRatioChange()
        {
            GameObject cardGo = Track(new GameObject("Card", typeof(RectTransform)));
            OrderCardUI card = cardGo.AddComponent<OrderCardUI>();

            GameObject fillGo = Track(new GameObject("PatienceFill", typeof(RectTransform), typeof(Image)));
            fillGo.transform.SetParent(cardGo.transform, false);
            Image fillImage = fillGo.GetComponent<Image>();
            fillImage.type = Image.Type.Simple;
            card.patienceFillImage = fillImage;

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeName = "Sopaipilla";

            OrderBoardService.ActiveOrderInfo info = new OrderBoardService.ActiveOrderInfo
            {
                recipe = recipe,
                maxPatience = 100f,
                patienceRemaining = 50.2f,
                state = OrderBoardService.OrderState.Pending
            };

            card.Initialize(info, null);
            Vector2 sentinelSize = new Vector2(123f, 7f);
            fillImage.rectTransform.sizeDelta = sentinelSize;

            info.patienceRemaining = 50.1f; // mismo segundo mostrado, delta ratio 0.001 (< 0.002)
            card.RefreshTimer();

            Assert.AreEqual(sentinelSize, fillImage.rectTransform.sizeDelta,
                "Un cambio de ratio imperceptible no debe reescribir la barra en cada refresh.");
        }
    }
}
#endif
