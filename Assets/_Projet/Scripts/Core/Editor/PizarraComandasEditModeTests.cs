#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("QA_PIZARRA_COMANDAS")]
    public sealed class PizarraComandasEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private OrderBoardService service;
        private Table table;
        private RecipeSO recipe;

        [SetUp]
        public void SetUp()
        {
            EscapeRouter.ResetForTests();
            service = Track(new GameObject("PizarraQA_OrderBoardService")).AddComponent<OrderBoardService>();
            service.Initialize();

            table = Track(new GameObject("PizarraQA_Table")).AddComponent<Table>();
            table.tableNumber = 1;

            recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_pizarra_qa";
            recipe.recipeName = "Cazuela de Vacuno Tradicional con Choclo y Papa";
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();
            if (service != null) service.Shutdown();
            foreach (Object obj in createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            createdObjects.Clear();
        }

        [Test]
        public void T1_GhostCard_RemovedWhenTicketRemovedOrServedDuringRefresh()
        {
            OrderBoardUI board = CreateBoard(out RectTransform content);
            board.Open();

            CustomerController customer = CreateWaitingCustomer("PizarraQA_GhostCust", recipe, 50f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            MethodInfo onOrdersChanged = typeof(OrderBoardUI).GetMethod("OnOrdersChanged", BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo refreshAllCards = typeof(OrderBoardUI).GetMethod("RefreshAllCards", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(onOrdersChanged);
            Assert.IsNotNull(refreshAllCards);

            onOrdersChanged.Invoke(board, null);
            Assert.AreEqual(1, content.GetComponentsInChildren<OrderCardUI>(true).Length);

            // Simula salida cortés o entrega sin esperar a FinishDeparture/PayAndLeave.
            table.RemoveDinerOrder(customer);
            refreshAllCards.Invoke(board, null);

            Assert.AreEqual(0, content.GetComponentsInChildren<OrderCardUI>(true).Length,
                "Las tarjetas fantasma de clientes cuya comanda ya fue retirada deben desaparecer al refrescar.");
        }

        [Test]
        public void T2_ReloadAndRestore_DoesNotDuplicateOrderCards()
        {
            OrderBoardUI board = CreateBoard(out RectTransform content);
            CustomerController customer = CreateWaitingCustomer("PizarraQA_ReloadCust", recipe, 45f);
            table.RegisterDinerOrder(customer, recipe);

            GameEvents.TriggerCustomerOrdered(customer);
            Assert.IsTrue(service.RestoreOrderFromTable(table, customer, recipe));
            service.Initialize();

            board.Open();

            OrderCardUI[] cards = content.GetComponentsInChildren<OrderCardUI>(true);
            Assert.AreEqual(1, cards.Length, "Recargar o restaurar la comanda no debe duplicar tarjetas.");
            Assert.AreEqual(1, service.GetActiveOrders().Count);
        }

        [Test]
        public void T3_ClosedBoard_DoesNotBlockHud_AndCloseWorksByButtonDimmerAndEscapeRouter()
        {
            OrderBoardUI board = CreateBoard(out _);
            Canvas canvas = board.GetComponent<Canvas>();
            GraphicRaycaster raycaster = board.GetComponent<GraphicRaycaster>();

            Assert.AreEqual(200, canvas.sortingOrder);
            Assert.IsFalse(raycaster.enabled);
            Assert.IsFalse(board.backdropRoot.activeSelf);
            Assert.IsFalse(board.panelRoot.activeSelf);
            Assert.IsFalse(board.panelCanvasGroup.blocksRaycasts);

            board.Open();
            Assert.IsTrue(raycaster.enabled);
            Assert.IsTrue(board.backdropRoot.activeSelf);
            Assert.IsTrue(board.panelRoot.activeSelf);
            Assert.IsTrue(board.panelCanvasGroup.blocksRaycasts);
            Assert.AreEqual(board.closeButton.transform.parent.childCount - 1, board.closeButton.transform.GetSiblingIndex(),
                "El botón de cerrar debe quedar último en jerarquía (SetAsLastSibling).");

            // Cierre por EscapeRouter
            Assert.IsTrue(EscapeRouter.HandleBackPress(true));
            Assert.IsFalse(raycaster.enabled);
            Assert.IsFalse(board.backdropRoot.activeSelf);
            Assert.IsFalse(board.panelRoot.activeSelf);

            // Cierre por dimmer
            board.Open();
            board.backdropRoot.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(raycaster.enabled);
            Assert.IsFalse(board.backdropRoot.activeSelf);
        }

        [Test]
        public void T4_LongRecipeName_WrapsWithoutTruncation_AndIconHasNoWhiteBoxWhenNull()
        {
            OrderBoardUI board = CreateBoard(out RectTransform content);
            CustomerController customer = CreateWaitingCustomer("PizarraQA_LongRecipeCust", recipe, 40f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            board.Open();

            OrderCardUI card = content.GetComponentInChildren<OrderCardUI>(true);
            Assert.IsNotNull(card);
            Assert.AreEqual(recipe.recipeName, card.recipeNameText.text);
            Assert.AreEqual(HorizontalWrapMode.Wrap, card.recipeNameText.horizontalOverflow);
            Assert.AreEqual(VerticalWrapMode.Overflow, card.recipeNameText.verticalOverflow);
            Assert.IsFalse(card.dishSpriteImage.enabled, "R27: Sin sprite asignado el icono debe estar deshabilitado.");
        }

        [Test]
        public void T5_ReadyCard_RevertsToPendingWhenDishBurns()
        {
            OrderBoardUI board = CreateBoard(out RectTransform content);
            CustomerController customer = CreateWaitingCustomer("PizarraQA_BurnCust", recipe, 55f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            CookingStation station = Track(new GameObject("PizarraQA_Station")).AddComponent<CookingStation>();
            station.currentRecipe = recipe;
            DishInstance dish = Track(new GameObject("PizarraQA_Dish")).AddComponent<DishInstance>();
            dish.Setup(recipe);
            dish.isCooked = true;
            dish.isReserved = false;
            station.finishedDish = dish;

            GameEvents.TriggerDishReady(dish);
            board.Open();

            OrderCardUI readyCard = content.GetComponentInChildren<OrderCardUI>(true);
            Assert.IsNotNull(readyCard);
            Assert.AreEqual(OrderBoardService.OrderState.Ready, readyCard.OrderInfo.state);
            Assert.AreEqual("Listo", readyCard.stateText.text);

            // El plato se quema en la estación
            dish.isCooked = false;
            GameEvents.TriggerDishBurnt(station);

            MethodInfo refreshAllCards = typeof(OrderBoardUI).GetMethod("RefreshAllCards", BindingFlags.NonPublic | BindingFlags.Instance);
            refreshAllCards.Invoke(board, null);

            OrderCardUI updatedCard = content.GetComponentInChildren<OrderCardUI>(true);
            Assert.IsNotNull(updatedCard);
            Assert.AreEqual(OrderBoardService.OrderState.Pending, updatedCard.OrderInfo.state,
                "Al quemarse el plato, la comanda Ready debe revertirse a Pending.");
            Assert.AreEqual("Pendiente", updatedCard.stateText.text);
        }

        [Test]
        public void T6_PatienceBar_AnchoredAtZero_AndScrollHasRectMask2D()
        {
            OrderBoardUI board = CreateBoard(out RectTransform content);
            Assert.IsNotNull(board.scrollRect.viewport.GetComponent<RectMask2D>());

            CustomerController customer = CreateWaitingCustomer("PizarraQA_PatienceCust", recipe, 30f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);
            board.Open();

            OrderCardUI card = content.GetComponentInChildren<OrderCardUI>(true);
            Assert.IsNotNull(card);
            Assert.AreEqual(Vector2.zero, card.patienceFillImage.rectTransform.anchorMin);
            Assert.AreEqual(Vector2.zero, card.patienceFillImage.rectTransform.anchorMax);
            Assert.AreEqual(Vector2.zero, card.patienceFillImage.rectTransform.pivot);
        }

        [Test]
        public void T7_NullBurntDish_WithDestroyedReadyDish_RevertsReadyCardToPending()
        {
            OrderBoardUI board = CreateBoard(out RectTransform content);
            CustomerController customer = CreateWaitingCustomer("PizarraQA_NullBurnCust", recipe, 55f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            CookingStation station = Track(new GameObject("PizarraQA_Station_NullBurn")).AddComponent<CookingStation>();
            station.currentRecipe = recipe;
            DishInstance dish = Track(new GameObject("PizarraQA_Dish_NullBurn")).AddComponent<DishInstance>();
            dish.Setup(recipe);
            dish.isCooked = true;
            dish.isReserved = false;
            station.finishedDish = dish;

            GameEvents.TriggerDishReady(dish);
            board.Open();

            OrderCardUI readyCard = content.GetComponentInChildren<OrderCardUI>(true);
            Assert.IsNotNull(readyCard);
            Assert.AreEqual(OrderBoardService.OrderState.Ready, readyCard.OrderInfo.state);

            // Simula el caso de QA punto 4: FinishedDish ya nulo y el plato listo destruido.
            station.finishedDish = null;
            Object.DestroyImmediate(dish);

            GameEvents.TriggerDishBurnt(station);

            MethodInfo refreshAllCards = typeof(OrderBoardUI).GetMethod("RefreshAllCards", BindingFlags.NonPublic | BindingFlags.Instance);
            refreshAllCards.Invoke(board, null);

            OrderCardUI updatedCard = content.GetComponentInChildren<OrderCardUI>(true);
            Assert.IsNotNull(updatedCard);
            Assert.AreEqual(OrderBoardService.OrderState.Pending, updatedCard.OrderInfo.state,
                "Si el plato se quema y la referencia se perdió (FinishedDish nulo / plato destruido), la comanda debe volver a Pendiente y no desaparecer.");
            Assert.AreEqual("Pendiente", updatedCard.stateText.text);
        }

        private OrderBoardUI CreateBoard(out RectTransform content)
        {
            GameObject canvasGo = Track(new GameObject("PizarraQA_Canvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.sortingOrder = 200;
            canvasGo.GetComponent<GraphicRaycaster>().enabled = false;

            GameObject backdropGo = Track(new GameObject("PanelRoot", typeof(RectTransform), typeof(Image), typeof(Button)));
            backdropGo.transform.SetParent(canvasGo.transform, false);
            backdropGo.GetComponent<Image>().raycastTarget = true;
            backdropGo.SetActive(false);

            GameObject panelGo = Track(new GameObject("OrderBoardPanel", typeof(RectTransform), typeof(CanvasGroup)));
            panelGo.transform.SetParent(backdropGo.transform, false);
            panelGo.SetActive(false);

            GameObject headerGo = Track(new GameObject("Header", typeof(RectTransform)));
            headerGo.transform.SetParent(panelGo.transform, false);
            GameObject closeBtnGo = Track(new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button)));
            closeBtnGo.transform.SetParent(headerGo.transform, false);
            CreateText(closeBtnGo.transform, "Icon", 20);

            GameObject scrollGo = Track(new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect)));
            scrollGo.transform.SetParent(panelGo.transform, false);
            ScrollRect scrollRect = scrollGo.GetComponent<ScrollRect>();

            GameObject viewportGo = Track(new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D)));
            viewportGo.transform.SetParent(scrollGo.transform, false);

            GameObject contentGo = Track(new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup)));
            contentGo.transform.SetParent(viewportGo.transform, false);
            content = contentGo.GetComponent<RectTransform>();
            scrollRect.viewport = viewportGo.GetComponent<RectTransform>();
            scrollRect.content = content;

            GameObject cardPrefab = Track(new GameObject("PizarraQA_CardPrefab", typeof(RectTransform)));
            cardPrefab.SetActive(false);
            OrderCardUI cardUi = cardPrefab.AddComponent<OrderCardUI>();
            cardUi.tableNumberText = CreateText(cardPrefab.transform, "TableNumberText", 16);
            cardUi.customerNameText = CreateText(cardPrefab.transform, "CustomerNameText", 14);
            cardUi.recipeNameText = CreateText(cardPrefab.transform, "RecipeNameText", 14);
            cardUi.stateText = CreateText(cardPrefab.transform, "StateText", 14);
            cardUi.patienceTimeText = CreateText(cardPrefab.transform, "PatienceTimeText", 15);
            cardUi.priorityText = CreateText(cardPrefab.transform, "PriorityText", 14);

            GameObject dishGo = Track(new GameObject("DishSpriteImage", typeof(RectTransform), typeof(Image)));
            dishGo.transform.SetParent(cardPrefab.transform, false);
            cardUi.dishSpriteImage = dishGo.GetComponent<Image>();

            GameObject barGo = Track(new GameObject("PatienceFill", typeof(RectTransform), typeof(Image)));
            barGo.transform.SetParent(cardPrefab.transform, false);
            cardUi.patienceFillImage = barGo.GetComponent<Image>();

            OrderBoardUI board = canvasGo.AddComponent<OrderBoardUI>();
            board.backdropRoot = backdropGo;
            board.panelRoot = panelGo;
            board.panelCanvasGroup = panelGo.GetComponent<CanvasGroup>();
            board.closeButton = closeBtnGo.GetComponent<Button>();
            board.scrollRect = scrollRect;
            board.contentContainer = content;
            board.orderCardPrefab = cardPrefab;
            backdropGo.GetComponent<Button>().onClick.AddListener(board.Close);
            board.SetupCloseButton();
            board.Close();
            return board;
        }

        private Text CreateText(Transform parent, string name, int fontSize)
        {
            GameObject go = Track(new GameObject(name, typeof(RectTransform), typeof(Text)));
            go.transform.SetParent(parent, false);
            Text txt = go.GetComponent<Text>();
            txt.fontSize = fontSize;
            return txt;
        }

        private CustomerController CreateWaitingCustomer(string name, RecipeSO orderedRecipe, float patience)
        {
            CustomerController customer = Track(new GameObject(name)).AddComponent<CustomerController>();
            customer.OnSpawnFromPool();
            customer.assignedTable = table;
            customer.orderedDish = orderedRecipe;
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 60f;
            customer.currentPatience = patience;
            return customer;
        }

        private T Track<T>(T createdObject) where T : Object
        {
            if (createdObject != null) createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
#endif
