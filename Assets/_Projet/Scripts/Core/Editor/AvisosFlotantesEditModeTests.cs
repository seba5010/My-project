#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public sealed class AvisosFlotantesEditModeTests
    {
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private sealed class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private object prevSaveManager;
        private object prevHudInstance;
        private object prevTrackerInstance;
        private object prevFloatingTextInstance;
        private object prevNarrativeBubbleInstance;
        private object prevLevelUpInstance;
        private object prevPauseInstance;
        private float prevTimeScale;

        [SetUp]
        public void SetUp()
        {
            prevSaveManager = GetStaticField(typeof(SaveManager), "_instance");
            prevHudInstance = GetStaticProperty(typeof(HUDController), nameof(HUDController.Instance));
            prevTrackerInstance = GetStaticProperty(typeof(QuestHUDTrackerUI), nameof(QuestHUDTrackerUI.Instance));
            prevFloatingTextInstance = GetStaticProperty(typeof(FloatingTextManager), nameof(FloatingTextManager.Instance));
            prevNarrativeBubbleInstance = GetStaticProperty(typeof(NarrativeBubbleUI), nameof(NarrativeBubbleUI.Instance));
            prevLevelUpInstance = GetStaticProperty(typeof(LevelUpModalUI), nameof(LevelUpModalUI.Instance));
            prevPauseInstance = GetStaticField(typeof(PauseMenuUI), "instance");
            prevTimeScale = Time.timeScale;

            var saveGo = Track(new GameObject("AvisosTest_SaveManager"));
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();
            }
            finally
            {
                Time.timeScale = prevTimeScale;
                SetStaticField(typeof(SaveManager), "_instance", prevSaveManager);
                SetStaticProperty(typeof(HUDController), nameof(HUDController.Instance), prevHudInstance);
                SetStaticProperty(typeof(QuestHUDTrackerUI), nameof(QuestHUDTrackerUI.Instance), prevTrackerInstance);
                SetStaticProperty(typeof(FloatingTextManager), nameof(FloatingTextManager.Instance), prevFloatingTextInstance);
                SetStaticProperty(typeof(NarrativeBubbleUI), nameof(NarrativeBubbleUI.Instance), prevNarrativeBubbleInstance);
                SetStaticProperty(typeof(LevelUpModalUI), nameof(LevelUpModalUI.Instance), prevLevelUpInstance);
                SetStaticField(typeof(PauseMenuUI), "instance", prevPauseInstance);
            }
        }

        [Test]
        public void FloatingText_NeverCoversWhatACustomerSays()
        {
            var bubble = Track(new GameObject("AvisosTest_Globo"));
            bubble.transform.position = new Vector3(500f, 500f, 0f); // lejos de la cámara: solo cuenta el globo
            var panel = VillaDelChef.Customers.CustomerSpeechPanel.For(bubble);
            panel.Show("Las buenas historias se cuentan entre amigos.", 0, 10);
            typeof(VillaDelChef.Customers.CustomerSpeechPanel).GetMethod("OnEnable", InstanceFlags).Invoke(panel, null);
            try
            {
                var manager = Track(new GameObject("AvisosTest_Textos")).AddComponent<FloatingTextManager>();
                Vector2 half = FloatingText.MeasureHalf("Tarjeta: $6.493");
                float rise = FloatingText.RiseFor("Tarjeta: $6.493");
                Vector3 customer = bubble.transform.position;
                Assert.IsTrue(VillaDelChef.Customers.CustomerSpeechPanel.CoversSpeech(customer, half, rise));
                var place = typeof(FloatingTextManager).GetMethod("ResolveNonOverlappingPosition", InstanceFlags);
                var free = (Vector3)place.Invoke(manager, new object[] { customer, half, rise });
                Assert.IsFalse(VillaDelChef.Customers.CustomerSpeechPanel.CoversSpeech(free, half, rise), "El aviso tapó el globo en " + free);
                Assert.Less(Mathf.Abs(free.y - customer.y), 4f, "El aviso se fue demasiado lejos.");
            }
            finally
            {
                typeof(VillaDelChef.Customers.CustomerSpeechPanel).GetMethod("OnDisable", InstanceFlags).Invoke(panel, null);
            }
        }

        [Test]
        public void SpeechBubble_PushesDownNoticesAlreadyOnScreen()
        {
            var manager = Track(new GameObject("AvisosTest_Textos")).AddComponent<FloatingTextManager>();
            manager.Show("+$140 por tu atención", new Vector3(500f, 500f, 0f), Color.green);
            var texts = GetInstanceField<System.Collections.Generic.List<FloatingText>>(manager, "activeTexts");
            Assert.AreEqual(1, texts.Count);
            FloatingText notice = texts[0];
            var speech = notice.transform.position + Vector3.up * 0.4f;
            var half = new Vector2(1.5f, 0.4f);

            manager.MakeRoomForSpeech(speech, half);

            Assert.Less(notice.transform.position.y + notice.RemainingRise + notice.HalfSize.y, speech.y - half.y, "El aviso pasa por encima del globo.");
            Vector3 settled = notice.transform.position;
            manager.MakeRoomForSpeech(speech, half);
            Assert.AreEqual(settled, notice.transform.position, "Si ya no estorba, no se mueve más.");
        }

        [Test]
        public void HUDNotification_QueuesConsecutiveMessages_CapsQueue_AndDisablesRaycasts()
        {
            var canvasGo = Track(new GameObject("AvisosTest_HUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)));
            var hud = canvasGo.AddComponent<HUDController>();
            SetStaticProperty(typeof(HUDController), nameof(HUDController.Instance), hud);

            hud.ShowNotification("Primer aviso", 3f);
            Assert.IsTrue(hud.IsNotificationVisible);

            for (int i = 0; i < HUDController.MaxQueuedNotifications + 5; i++)
            {
                hud.ShowNotification($"Aviso en cola {i}", 2f);
            }

            Assert.AreEqual(HUDController.MaxQueuedNotifications, hud.QueuedNotificationCount,
                "La cola de notificaciones del HUD debe respetar su límite máximo.");

            var panel = GetInstanceField<GameObject>(hud, "notificationPanel");
            var text = GetInstanceField<Text>(hud, "notificationText");
            Assert.IsNotNull(panel);
            Assert.IsNotNull(text);
            Assert.AreEqual("Primer aviso", text.text, "El segundo aviso no debe sobrescribir inmediatamente al primero.");

            var bg = panel.GetComponent<Image>();
            Assert.IsNotNull(bg);
            Assert.IsFalse(bg.raycastTarget, "El fondo del aviso HUD no debe bloquear toques.");
            Assert.IsFalse(text.raycastTarget, "El texto del aviso HUD no debe bloquear toques.");
        }

        [Test]
        public void HUDNotification_DoesNotExpireDuringPause_AndAdvancesToNextQueued()
        {
            var canvasGo = Track(new GameObject("AvisosTest_HUDPauseCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)));
            var hud = canvasGo.AddComponent<HUDController>();
            SetStaticProperty(typeof(HUDController), nameof(HUDController.Instance), hud);

            hud.ShowNotification("Aviso A", 1.5f);
            hud.ShowNotification("Aviso B", 1.5f);

            float beforePause = GetInstanceField<float>(hud, "notificationRemaining");
            Time.timeScale = 0f;

            InvokeInstanceMethod(hud, "Update");
            float duringPause = GetInstanceField<float>(hud, "notificationRemaining");
            Assert.AreEqual(beforePause, duringPause, 0.0001f,
                "Durante la pausa (timeScale == 0) el temporizador del aviso no debe consumirse.");
            Assert.IsTrue(hud.IsNotificationVisible);

            Time.timeScale = 1f;
            SetInstanceField(hud, "notificationRemaining", 0.0001f);
            InvokeInstanceMethod(hud, "Update");

            var text = GetInstanceField<Text>(hud, "notificationText");
            Assert.IsTrue(hud.IsNotificationVisible, "Debe mostrarse el siguiente aviso en cola al terminar el primero.");
            Assert.AreEqual("Aviso B", text.text);
        }

        [Test]
        public void QuestRewardToast_QueuesConsecutiveToasts_CapsQueue_AndIsNonBlocking()
        {
            var rootGo = Track(new GameObject("AvisosTest_TrackerRoot", typeof(RectTransform), typeof(Canvas)));
            var tracker = rootGo.AddComponent<QuestHUDTrackerUI>();
            SetStaticProperty(typeof(QuestHUDTrackerUI), nameof(QuestHUDTrackerUI.Instance), tracker);
            tracker.EnsureLayout();

            Assert.IsTrue(tracker.ShowMilestoneToast("Hito 1"));
            Assert.IsTrue(tracker.IsRewardToastVisible);

            for (int i = 0; i < QuestHUDTrackerUI.MaxQueuedToasts + 4; i++)
            {
                tracker.ShowMilestoneToast($"Hito en cola {i}");
            }

            Assert.AreEqual(QuestHUDTrackerUI.MaxQueuedToasts, tracker.QueuedToastCount,
                "La cola de toasts de recompensa debe tener límite.");
            Assert.AreEqual("Hito 1", tracker.rewardToastText.text);
            Assert.IsFalse(tracker.rewardToastCanvasGroup.blocksRaycasts,
                "El toast de recompensa no debe bloquear raycasts.");
            Assert.IsNull(tracker.rewardToastPanel.GetComponent<GraphicRaycaster>(),
                "El canvas del toast de recompensa no debe tener GraphicRaycaster.");
            foreach (Graphic g in tracker.rewardToastPanel.GetComponentsInChildren<Graphic>(true))
            {
                Assert.IsFalse(g.raycastTarget, $"El gráfico {g.name} del toast debe tener raycastTarget = false.");
            }
            InvokeInstanceMethod(tracker, "OnDisable");
            Assert.IsFalse(tracker.IsRewardToastVisible);
            Assert.AreEqual(0, tracker.QueuedToastCount);
            InvokeInstanceMethod(tracker, "OnEnable");
            Assert.IsTrue(tracker.ShowMilestoneToast("Nuevo"));
            Assert.AreEqual("Nuevo", tracker.rewardToastText.text);
        }

        [Test]
        public void NarrativeBubble_WritesTextBeforeActivatingPooledObject()
        {
            var go = Track(new GameObject("AvisosTest_BubbleText"));
            var bubble = go.AddComponent<NarrativeBubbleUI>();
            bubble.ShowNarrativeAtPosition(Vector3.zero, "Hola", 2f);
            var queue = GetInstanceField<object>(bubble, "_messageQueue");
            var message = queue.GetType().GetMethod("Dequeue").Invoke(queue, null);
            var display = (System.Collections.IEnumerator)InvokeInstanceMethod(bubble, "DisplayMessage", message);
            Assert.IsTrue(display.MoveNext());
            Assert.AreEqual("Hola", go.GetComponentInChildren<TextMesh>().text);
            bubble.ClearAll();
        }

        [Test]
        public void NarrativeBubble_CapsQueue_AndClearsOnSceneLoaded()
        {
            var go = Track(new GameObject("AvisosTest_NarrativeBubble"));
            var bubble = go.AddComponent<NarrativeBubbleUI>();
            SetStaticProperty(typeof(NarrativeBubbleUI), nameof(NarrativeBubbleUI.Instance), bubble);

            for (int i = 0; i < NarrativeBubbleUI.MaxQueueSize + 6; i++)
            {
                bubble.ShowNarrativeAtPosition(Vector3.zero, $"Mensaje narrativo {i}", 2f);
            }

            Assert.LessOrEqual(bubble.PendingMessageCount, NarrativeBubbleUI.MaxQueueSize,
                "NarrativeBubbleUI debe limitar la cola para no acumular cientos de avisos.");

            InvokeInstanceMethod(bubble, "HandleSceneLoaded", SceneManager.GetActiveScene(), LoadSceneMode.Single);
            Assert.AreEqual(0, bubble.PendingMessageCount, "Al cambiar de escena la cola debe limpiarse.");
            Assert.AreEqual(0, bubble.ActiveBubbleCount, "Al cambiar de escena no deben quedar burbujas activas huérfanas.");
        }

        [Test]
        public void FloatingTextManager_CapsActiveTexts_AndClearsCleanly()
        {
            var go = Track(new GameObject("AvisosTest_FloatingTextManager"));
            var ftm = go.AddComponent<FloatingTextManager>();
            SetStaticProperty(typeof(FloatingTextManager), nameof(FloatingTextManager.Instance), ftm);

            for (int i = 0; i < 24; i++)
            {
                ftm.ShowGold(100 + i, Vector3.zero);
            }

            Assert.LessOrEqual(ftm.ActiveCount, 16, "FloatingTextManager debe limitar los textos activos simultáneos.");
            foreach (Text t in go.GetComponentsInChildren<Text>(true))
            {
                Assert.IsFalse(t.raycastTarget, "Todo FloatingText debe tener raycastTarget = false.");
            }

            ftm.ClearAllActive();
            Assert.AreEqual(0, ftm.ActiveCount, "ClearAllActive debe devolver todos los textos activos.");
        }

        [Test]
        public void LevelUpModal_RemainsVisibleDuringPause_AndIsTopRightAnchored()
        {
            var canvasGo = Track(new GameObject("AvisosTest_LevelUpCanvas", typeof(RectTransform), typeof(Canvas)));
            var modalGo = Track(new GameObject("AvisosTest_LevelUpModal", typeof(RectTransform), typeof(Image)));
            modalGo.transform.SetParent(canvasGo.transform, false);

            var modal = modalGo.AddComponent<LevelUpModalUI>();
            SetStaticProperty(typeof(LevelUpModalUI), nameof(LevelUpModalUI.Instance), modal);
            modal.ConfigureLayout();

            var pauseGo = Track(new GameObject("AvisosTest_PauseProxy"));
            var pause = pauseGo.AddComponent<PauseMenuUI>();
            SetStaticField(typeof(PauseMenuUI), "instance", pause);
            SetInstanceField(pause, "isPaused", true);
            Time.timeScale = 0f;

            modal.HandleLevelUp(3);
            Assert.IsTrue(modal.panelRoot.activeSelf, "El aviso de subida de nivel no debe perderse durante la pausa.");

            var rect = (RectTransform)modal.panelRoot.transform;
            Assert.AreEqual(Vector2.one, rect.anchorMin, "El aviso de nivel debe anclarse arriba a la derecha (R14).");
            Assert.AreEqual(Vector2.one, rect.anchorMax, "El aviso de nivel debe anclarse arriba a la derecha (R14).");

            SetInstanceField(modal, "openedFrame", Time.frameCount - 1);
            InvokeInstanceMethod(modal, "LateUpdate");
            Assert.IsTrue(modal.panelRoot.activeSelf, "LateUpdate no debe cerrar el aviso de nivel mientras está pausado.");
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private static object GetStaticField(Type type, string name)
        {
            var field = type.GetField(name, StaticFlags);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{name}");
            return field.GetValue(null);
        }

        private static void SetStaticField(Type type, string name, object value)
        {
            var field = type.GetField(name, StaticFlags);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{name}");
            field.SetValue(null, value);
        }

        private static object GetStaticProperty(Type type, string name)
        {
            var prop = type.GetProperty(name, StaticFlags);
            Assert.IsNotNull(prop, $"No se encontró la propiedad estática {type.Name}.{name}");
            return prop.GetValue(null);
        }

        private static void SetStaticProperty(Type type, string name, object value)
        {
            var prop = type.GetProperty(name, StaticFlags);
            Assert.IsNotNull(prop, $"No se encontró la propiedad estática {type.Name}.{name}");
            prop.SetValue(null, value);
        }

        private static T GetInstanceField<T>(object target, string name)
        {
            var field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"No se encontró el campo {target.GetType().Name}.{name}");
            return (T)field.GetValue(target);
        }

        private static void SetInstanceField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"No se encontró el campo {target.GetType().Name}.{name}");
            field.SetValue(target, value);
        }

        private static object InvokeInstanceMethod(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, InstanceFlags);
            Assert.IsNotNull(method, $"No se encontró el método {target.GetType().Name}.{name}");
            return method.Invoke(target, args);
        }
    }
}
#endif
