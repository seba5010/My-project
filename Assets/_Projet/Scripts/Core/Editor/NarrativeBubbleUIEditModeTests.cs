#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_NARRATIVE_UI")]
    public sealed class NarrativeBubbleUIEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private NarrativeBubbleUI narrative;

        [SetUp]
        public void SetUp()
        {
            narrative = Track(new GameObject("NarrativeBubbleUI_Test")).AddComponent<NarrativeBubbleUI>();
            narrative.initialPoolSize = 1;
            Invoke(narrative, "Awake");
        }

        [TearDown]
        public void TearDown()
        {
            if (narrative != null) Invoke(narrative, "OnDestroy");
            foreach (Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();
        }

        [Test]
        public void T1_InitialPool_HasConfiguredUniqueBubble()
        {
            Assert.AreEqual(1, narrative.PooledBubbleCount);
            Assert.AreEqual(0, narrative.ActiveBubbleCount);
            Assert.AreEqual(0, narrative.PendingMessageCount);
        }

        [Test]
        public void T2_ExhaustedPool_CreatesDistinctBubbleNotStillQueued()
        {
            GameObject first = (GameObject)Invoke(narrative, "GetPooledBubble");
            GameObject second = (GameObject)Invoke(narrative, "GetPooledBubble");

            Assert.AreNotSame(first, second);
            Assert.AreEqual(0, narrative.PooledBubbleCount);
        }

        [Test]
        public void T3_ReturnToPool_IsIdempotent()
        {
            GameObject bubble = (GameObject)Invoke(narrative, "GetPooledBubble");

            Invoke(narrative, "ReturnToPool", bubble);
            Invoke(narrative, "ReturnToPool", bubble);

            Assert.AreEqual(1, narrative.PooledBubbleCount);
        }

        [Test]
        public void T4_VisualAlpha_UpdatesSpriteAndTextMesh()
        {
            GameObject bubble = (GameObject)Invoke(narrative, "GetPooledBubble");

            Invoke(narrative, "SetBubbleAlpha", bubble, 0.5f);

            SpriteRenderer background = bubble.GetComponent<SpriteRenderer>();
            TextMesh text = bubble.GetComponentInChildren<TextMesh>();
            Assert.AreEqual(narrative.backgroundColor.a * 0.5f, background.color.a, 0.003f);
            Assert.AreEqual(narrative.textColor.a * 0.5f, text.color.a, 0.003f);
        }

        [TestCase("Breve", 2f)]
        [TestCase("Este texto tiene una longitud intermedia para lectura", 3.4f)]
        public void T5_Duration_IsClampedAndProportional(string text, float expected)
        {
            float duration = (float)Invoke(narrative, "CalculateDuration", text);
            Assert.AreEqual(expected, duration, 0.15f);
            Assert.That(duration, Is.InRange(narrative.minDuration, narrative.maxDuration));
        }

        private static object Invoke(object target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró {methodName}.");
            return method.Invoke(target, arguments);
        }

        private T Track<T>(T createdObject) where T : Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
#endif
