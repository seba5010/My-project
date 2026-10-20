#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_ORD_005_010_UI")]
    public sealed class OrderPresentationEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private OrderBoardUI board;

        [TearDown]
        public void TearDown()
        {
            if (board != null) InvokePrivate(board, "UnsubscribeFromService");
            foreach (UnityEngine.Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) UnityEngine.Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();
            Time.timeScale = 1f;
        }

        [TestCase(-10f, "00:00")]
        [TestCase(0f, "00:00")]
        [TestCase(5.9f, "00:05")]
        [TestCase(65f, "01:05")]
        public void T1_CountdownFormat_ClampsAndUsesMinutesSeconds(float seconds, string expected)
        {
            Assert.AreEqual(expected, CustomerPatienceCountdownUI.FormatSeconds(seconds));
        }

        [Test]
        public void T2_Countdown_BindsToLiveCustomerPatience()
        {
            CustomerController customer = CreateCustomer("OrderPresentation_Countdown");
            GameObject root = Track(new GameObject("CountdownRoot"));
            CustomerPatienceCountdownUI countdown = root.AddComponent<CustomerPatienceCountdownUI>();
            customer.currentPatience = 42.8f;

            countdown.Bind(customer);
            Assert.AreEqual("00:42", countdown.CountdownText.text);

            customer.currentPatience = -3f;
            countdown.Refresh();
            Assert.AreEqual("00:00", countdown.CountdownText.text);
        }

        [Test]
        public void T3_CustomerPoolLifecycle_HidesCountdownWithPatienceRoot()
        {
            CustomerController customer = CreateCustomer("OrderPresentation_Pool");
            customer.EnsureOrderBubbleVisual();
            customer.patienceBar.SetActive(true);
            customer.currentPatience = 19f;
            customer.patienceCountdownUI.Refresh();
            Assert.AreEqual("00:19", customer.patienceCountdownUI.CountdownText.text);

            customer.OnReturnToPool();
            Assert.IsFalse(customer.patienceBar.activeSelf);
            customer.OnSpawnFromPool();
            Assert.IsFalse(customer.patienceBar.activeSelf);
        }

        [Test]
        public void T4_RepeatedSubscribe_KeepsOneOrderAndOneWorkerListener()
        {
            OrderBoardService service = Track(new GameObject("OrderPresentation_Service")).AddComponent<OrderBoardService>();
            InvokePrivate(service, "OnEnable");
            WorkerManager workers = Track(new GameObject("OrderPresentation_Workers")).AddComponent<WorkerManager>();
            InvokePrivate(workers, "Awake");
            board = Track(new GameObject("OrderPresentation_Board")).AddComponent<OrderBoardUI>();
            InvokePrivate(board, "Awake");

            InvokePrivate(board, "SubscribeToService");
            InvokePrivate(board, "SubscribeToService");
            InvokePrivate(board, "SubscribeToService");

            Assert.AreEqual(1, CountHandlers(typeof(OrderBoardService), "OnOrdersChanged", board));
            Assert.AreEqual(1, CountHandlers(typeof(WorkerManager), "OnWorkersChanged", board));
        }

        [Test]
        public void T5_OpenClose_DoesNotPauseSimulationAndUpdatesInteractionState()
        {
            GameObject boardObject = Track(new GameObject("OrderPresentation_OpenClose"));
            board = boardObject.AddComponent<OrderBoardUI>();
            board.panelRoot = Track(new GameObject("OrderPresentation_Panel"));
            board.panelCanvasGroup = board.panelRoot.AddComponent<CanvasGroup>();
            InvokePrivate(board, "Awake");
            Time.timeScale = 0.75f;

            board.Open();
            Assert.AreEqual(0.75f, Time.timeScale);
            Assert.IsTrue(board.panelRoot.activeSelf);
            Assert.IsTrue(board.panelCanvasGroup.blocksRaycasts);

            board.Close();
            Assert.AreEqual(0.75f, Time.timeScale);
            Assert.IsFalse(board.panelCanvasGroup.blocksRaycasts);
            Assert.IsFalse(board.panelCanvasGroup.interactable);
        }

        [TestCase(540f, 960f, 516f, 720f)]
        [TestCase(1600f, 900f, 520f, 720f)]
        [TestCase(320f, 480f, 296f, 456f)]
        public void T6_ResponsivePanelSize_FitsPortraitLandscapeAndSmallScreens(
            float width, float height, float expectedWidth, float expectedHeight)
        {
            Vector2 size = OrderBoardUI.CalculateResponsivePanelSize(new Vector2(width, height));
            Assert.AreEqual(expectedWidth, size.x);
            Assert.AreEqual(expectedHeight, size.y);
        }

        [Test]
        public void T7_SafeArea_IsAppliedToCanvasWithoutStretchingCompactPanel()
        {
            GameObject canvasObject = Track(new GameObject("OrderPresentation_Canvas"));
            canvasObject.AddComponent<Canvas>();
            GameObject panelObject = Track(new GameObject("OrderPresentation_CompactPanel"));
            panelObject.transform.SetParent(canvasObject.transform, false);
            RectTransform panelRect = panelObject.AddComponent<RectTransform>();
            board = canvasObject.AddComponent<OrderBoardUI>();
            board.panelRoot = panelObject;

            InvokePrivate(board, "ApplySafeArea");

            Assert.IsNotNull(canvasObject.GetComponent<SafeAreaFitter>());
            Assert.IsNull(panelObject.GetComponent<SafeAreaFitter>());
            Assert.LessOrEqual(panelRect.sizeDelta.x, 520f);
            Assert.LessOrEqual(panelRect.sizeDelta.y, 720f);
        }

        private CustomerController CreateCustomer(string name)
        {
            CustomerController customer = Track(new GameObject(name)).AddComponent<CustomerController>();
            customer.OnSpawnFromPool();
            return customer;
        }

        private static int CountHandlers(Type ownerType, string eventName, object target)
        {
            FieldInfo field = ownerType.GetField(eventName, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró evento {eventName}.");
            Delegate handlers = field.GetValue(null) as Delegate;
            return handlers?.GetInvocationList().Count(handler => ReferenceEquals(handler.Target, target)) ?? 0;
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró {methodName}.");
            method.Invoke(target, null);
        }

        private T Track<T>(T createdObject) where T : UnityEngine.Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
#endif
