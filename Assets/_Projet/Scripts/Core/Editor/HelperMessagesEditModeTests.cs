#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    public sealed class HelperMessagesEditModeTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private bool originalShowHelperBubbles;

        [SetUp]
        public void SetUp()
        {
            originalShowHelperBubbles = WorkerController.ShowHelperBubbles;
            WorkerController.ShowHelperBubbles = false;
        }

        [TearDown]
        public void TearDown()
        {
            WorkerController.ShowHelperBubbles = originalShowHelperBubbles;

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        [Test]
        public void WorkerController_ShowHelperBubbles_IsFalseByDefault()
        {
            Assert.IsFalse(originalShowHelperBubbles,
                "WorkerController.ShowHelperBubbles debe ser false por defecto (UAT-008 / VDC-L4-07).");
        }

        // En EditMode Unity no ejecuta Awake al agregar componentes: se invoca a mano
        // para replicar el orden real (WorkerController.Awake agrega KitchenActor y este cachea al worker).
        private static KitchenActor CreateHelperActor(GameObject go)
        {
            var wc = go.AddComponent<WorkerController>();
            InvokeAwake(wc);
            var actor = go.GetComponent<KitchenActor>() ?? go.AddComponent<KitchenActor>();
            InvokeAwake(actor);
            return actor;
        }

        private static void InvokeAwake(object target)
        {
            var m = target.GetType().GetMethod("Awake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            Assert.IsNotNull(m, $"{target.GetType().Name}.Awake not found");
            try { m.Invoke(target, null); } catch (System.Reflection.TargetInvocationException) { }
        }

        [Test]
        public void KitchenActor_HelperSelect_DoesNotSpawnFloatingText_AndNotifiesPlayerHUD()
        {
            var ftmGo = Track(new GameObject("Test_FloatingTextManager"));
            ftmGo.AddComponent<FloatingTextManager>();

            var hudGo = Track(new GameObject("Test_HUDController"));
            var hud = hudGo.AddComponent<HUDController>();

            var helperGo = Track(new GameObject("Test_Helper"));
            var actor = CreateHelperActor(helperGo);
            Assert.IsNotNull(actor, "WorkerController.Awake debe garantizar KitchenActor en el ayudante.");

            int activeBefore = Object.FindObjectsByType<FloatingText>(FindObjectsInactive.Exclude).Length;

            actor.Select();

            int activeAfter = Object.FindObjectsByType<FloatingText>(FindObjectsInactive.Exclude).Length;
            Assert.AreEqual(activeBefore, activeAfter,
                "Seleccionar al ayudante no debe instanciar FloatingText sobre su cabeza cuando ShowHelperBubbles es false.");
            Assert.IsTrue(hud.IsNotificationVisible,
                "El aviso de selección del ayudante debe mostrarse en el canal de notificaciones del HUD.");
            Assert.IsTrue(hud.LastNotificationMessage.Contains("ayudante"),
                "El aviso del HUD debe estar redactado para el jugador haciendo referencia a su ayudante.");
        }

        [Test]
        public void KitchenActor_HelperActionFailure_DoesNotSpawnFloatingText()
        {
            var ftmGo = Track(new GameObject("Test_FloatingTextManager_Warn"));
            ftmGo.AddComponent<FloatingTextManager>();

            var helperGo = Track(new GameObject("Test_Helper_Warn"));
            var actor = CreateHelperActor(helperGo);

            int activeBefore = Object.FindObjectsByType<FloatingText>(FindObjectsInactive.Exclude).Length;

            bool started = actor.RequestCook(null, null);

            int activeAfter = Object.FindObjectsByType<FloatingText>(FindObjectsInactive.Exclude).Length;
            Assert.IsFalse(started);
            Assert.AreEqual(activeBefore, activeAfter,
                "Una acción fallida del ayudante no debe instanciar FloatingText sobre él.");
        }

        [Test]
        public void HUDController_ShowNotification_UsesNonBlockingCornerBanner_R14()
        {
            var hudGo = Track(new GameObject("Test_HUDController_R14"));
            var hud = hudGo.AddComponent<HUDController>();

            const string sampleMessage = "Tu ayudante llevó el plato a la mesa 3.";
            hud.ShowNotification(sampleMessage);

            Assert.IsTrue(hud.IsNotificationVisible);
            Assert.AreEqual(sampleMessage, hud.LastNotificationMessage);

            Transform banner = hudGo.transform.Find("HUDNotificationCanvas/HUDNotificationBanner");
            Assert.IsNotNull(banner, "Debe crearse HUDNotificationBanner dentro de HUDNotificationCanvas.");

            RectTransform rect = banner.GetComponent<RectTransform>();
            Assert.AreEqual(new Vector2(0.5f, 1f), rect.anchorMin,
                "El aviso debe anclarse arriba al centro, en la zona libre bajo la barra superior (R14/R22).");
            Assert.AreEqual(new Vector2(0.5f, 1f), rect.anchorMax,
                "El aviso debe anclarse arriba al centro, en la zona libre bajo la barra superior (R14/R22).");

            Image bg = banner.GetComponent<Image>();
            Assert.IsNotNull(bg);
            Assert.IsFalse(bg.raycastTarget, "El banner de aviso del HUD debe ser no bloqueante (raycastTarget = false).");
        }
    }
}
#endif
