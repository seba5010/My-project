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
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("QA_TABLERO_COMANDAS")]
    public sealed class OrderBoardQaEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private OrderBoardService service;
        private Table table;
        private RecipeSO recipe;

        [SetUp]
        public void SetUp()
        {
            service = Track(new GameObject("QA_OrderBoardService")).AddComponent<OrderBoardService>();
            service.Initialize();

            table = Track(new GameObject("QA_Table")).AddComponent<Table>();
            table.tableNumber = 1;

            recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_qa_completo";
            recipe.recipeName = "Completo Italiano";
        }

        [TearDown]
        public void TearDown()
        {
            if (service != null) service.Shutdown();
            foreach (Object obj in createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            createdObjects.Clear();
        }

        [Test]
        public void T1_OrderAppearsOnce_AndDisappearsOnServeOrCustomerLeave()
        {
            OrderBoardUI board = CreateBoardWithScroll(out RectTransform content);
            board.Open();

            CustomerController customerA = CreateWaitingCustomer("QA_Cust_A", recipe, 55f);
            table.RegisterDinerOrder(customerA, recipe);
            GameEvents.TriggerCustomerOrdered(customerA);
            GameEvents.TriggerCustomerOrdered(customerA);
            RefreshBoard(board);

            Assert.AreEqual(1, service.GetActiveOrders().Count);
            OrderCardUI[] cardsAfterOrder = content.GetComponentsInChildren<OrderCardUI>(true);
            Assert.AreEqual(1, cardsAfterOrder.Length);
            Assert.IsTrue(cardsAfterOrder[0].gameObject.activeSelf, "La tarjeta de comanda debe ser visible (prefab programático es inactivo).");

            GameEvents.TriggerCustomerServed(customerA, true);
            RefreshBoard(board);
            Assert.AreEqual(0, service.GetActiveOrders().Count);
            Assert.AreEqual(0, content.GetComponentsInChildren<OrderCardUI>(true).Length);

            CustomerController customerB = CreateWaitingCustomer("QA_Cust_B", recipe, 45f);
            table.RegisterDinerOrder(customerB, recipe);
            GameEvents.TriggerCustomerOrdered(customerB);
            RefreshBoard(board);
            OrderCardUI[] cardsAfterSecondOrder = content.GetComponentsInChildren<OrderCardUI>(true);
            Assert.AreEqual(1, cardsAfterSecondOrder.Length);
            Assert.IsTrue(cardsAfterSecondOrder[0].gameObject.activeSelf);

            GameEvents.TriggerCustomerLeft(customerB);
            RefreshBoard(board);
            Assert.AreEqual(0, service.GetActiveOrders().Count);
            Assert.AreEqual(0, content.GetComponentsInChildren<OrderCardUI>(true).Length);
        }

        [Test]
        public void T2_PatienceBars_AnchorAtVector2ZeroAndDoNotOverflow()
        {
            GameObject cardGo = Track(new GameObject("QA_OrderCard", typeof(RectTransform)));
            OrderCardUI card = cardGo.AddComponent<OrderCardUI>();

            GameObject barParentGo = Track(new GameObject("PatienceParent", typeof(RectTransform)));
            barParentGo.transform.SetParent(cardGo.transform, false);
            RectTransform barParentRect = barParentGo.GetComponent<RectTransform>();
            barParentRect.sizeDelta = new Vector2(100f, 8f);

            GameObject fillGo = Track(new GameObject("PatienceFill", typeof(RectTransform), typeof(Image)));
            fillGo.transform.SetParent(barParentGo.transform, false);
            RectTransform fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchoredPosition = new Vector2(18f, 4f);
            Image fillImage = fillGo.GetComponent<Image>();
            fillImage.type = Image.Type.Simple;
            card.patienceFillImage = fillImage;

            OrderBoardService.ActiveOrderInfo info = new OrderBoardService.ActiveOrderInfo
            {
                recipe = recipe,
                maxPatience = 60f,
                patienceRemaining = 60f,
                state = OrderBoardService.OrderState.Pending
            };

            card.Initialize(info, null);
            info.patienceRemaining = 30f;
            card.RefreshTimer();

            Assert.AreEqual(Vector2.zero, fillRect.anchorMin);
            Assert.AreEqual(Vector2.zero, fillRect.anchorMax);
            Assert.AreEqual(Vector2.zero, fillRect.pivot);
            Assert.AreEqual(Vector2.zero, fillRect.anchoredPosition);
            Assert.LessOrEqual(fillRect.sizeDelta.x, barParentRect.sizeDelta.x + 0.01f);

            GameObject canvasGo = Track(new GameObject("QA_HUDCanvas", typeof(RectTransform), typeof(Canvas)));
            TableOrderNotesUI notes = Track(new GameObject("QA_Notes", typeof(RectTransform))).AddComponent<TableOrderNotesUI>();
            notes.transform.SetParent(canvasGo.transform, false);
            notes.EnsureLayout();

            CustomerController customer = CreateWaitingCustomer("QA_Cust_Bar", recipe, 45f);
            table.RegisterDinerOrder(customer, recipe);
            notes.RefreshNotes();

            Transform slipTransform = notes.notesContainer.GetChild(0);
            RectTransform slipRect = slipTransform.GetComponent<RectTransform>();
            RectTransform slipBarRect = slipTransform.Find("PatienceBar").GetComponent<RectTransform>();

            Assert.AreEqual(Vector2.zero, slipBarRect.anchorMin);
            Assert.AreEqual(Vector2.zero, slipBarRect.anchorMax);
            Assert.AreEqual(Vector2.zero, slipBarRect.pivot);
            Assert.LessOrEqual(slipBarRect.anchoredPosition.x + slipBarRect.sizeDelta.x, slipRect.sizeDelta.x + 0.01f);
        }

        [Test]
        public void T3_HighSortingOrderCanvas_DoesNotBlockClicksWhenHidden()
        {
            OrderBoardUI board = CreateBoardWithScroll(out _);
            Canvas canvas = board.GetComponent<Canvas>();
            GraphicRaycaster raycaster = board.GetComponent<GraphicRaycaster>();
            Image backdropImg = board.backdropRoot.GetComponent<Image>();

            Assert.Greater(canvas.sortingOrder, 100);
            Assert.IsTrue(backdropImg.raycastTarget);

            // Estado inicial oculto: no debe bloquear clics
            Assert.IsFalse(raycaster.enabled);
            Assert.IsFalse(board.backdropRoot.activeSelf);
            Assert.IsFalse(board.panelRoot.activeSelf);
            Assert.IsFalse(board.panelCanvasGroup.blocksRaycasts);

            board.Open();
            Assert.IsTrue(raycaster.enabled);
            Assert.IsTrue(board.backdropRoot.activeSelf);
            Assert.IsTrue(board.panelRoot.activeSelf);
            Assert.IsTrue(board.panelCanvasGroup.blocksRaycasts);

            board.Close();
            Assert.IsFalse(raycaster.enabled);
            Assert.IsFalse(board.backdropRoot.activeSelf);
            Assert.IsFalse(board.panelRoot.activeSelf);
            Assert.IsFalse(board.panelCanvasGroup.blocksRaycasts);
        }

        [Test]
        public void T4_FourOrMoreOrders_UsesRectMask2DAndFitsPcAndAndroidScreens()
        {
            OrderBoardUI board = CreateBoardWithScroll(out RectTransform content);
            for (int i = 0; i < 5; i++)
            {
                RecipeSO itemRecipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
                itemRecipe.recipeID = $"rec_qa_{i}";
                itemRecipe.recipeName = $"Plato {i + 1}";
                CustomerController customer = CreateWaitingCustomer($"QA_Cust_{i}", itemRecipe, 60f - i * 5f);
                table.RegisterDinerOrder(customer, itemRecipe);
                GameEvents.TriggerCustomerOrdered(customer);
            }

            board.Open();

            OrderCardUI[] cards = content.GetComponentsInChildren<OrderCardUI>(true);
            Assert.AreEqual(5, cards.Length);
            foreach (OrderCardUI card in cards)
                Assert.IsTrue(card.gameObject.activeSelf, "Las tarjetas deben estar activas para ser visibles en scroll.");
            Assert.IsNotNull(board.scrollRect);
            Assert.IsNotNull(board.scrollRect.viewport);
            Assert.IsNotNull(board.scrollRect.viewport.GetComponent<RectMask2D>());

            Vector2 pcSize = OrderBoardUI.CalculateResponsivePanelSize(new Vector2(1920f, 1080f));
            Assert.LessOrEqual(pcSize.x, 1920f);
            Assert.LessOrEqual(pcSize.y, 1080f);

            Vector2 androidPortrait = OrderBoardUI.CalculateResponsivePanelSize(new Vector2(540f, 960f));
            Assert.LessOrEqual(androidPortrait.x, 540f);
            Assert.LessOrEqual(androidPortrait.y, 960f);

            Vector2 androidSmall = OrderBoardUI.CalculateResponsivePanelSize(new Vector2(360f, 640f));
            Assert.LessOrEqual(androidSmall.x, 360f);
            Assert.LessOrEqual(androidSmall.y, 640f);
        }

        [Test]
        public void T5_RecipeIcons_NoWhiteSquaresWhenNull_AndTextsAtLeast14Pt()
        {
            OrderBoardUI board = CreateBoardWithScroll(out RectTransform content);
            CustomerController customer = CreateWaitingCustomer("QA_Cust_Icon", recipe, 40f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            board.Open();

            OrderCardUI card = content.GetComponentInChildren<OrderCardUI>(true);
            Assert.IsNotNull(card);
            Assert.IsTrue(card.gameObject.activeSelf, "La tarjeta debe estar activa para ser visible.");
            Assert.IsNotNull(card.dishSpriteImage);
            Assert.IsFalse(card.dishSpriteImage.enabled, "Sin sprite asignado no debe mostrarse cuadro blanco.");
            Assert.IsNull(card.dishSpriteImage.sprite);

            foreach (Text text in card.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(text.fontSize, 14, $"Texto {text.name} en OrderCardUI debe ser >= 14 pt.");
            }

            // Con sprite asignado debe habilitarse
            Texture2D tex = Track(new Texture2D(4, 4));
            Sprite dishSprite = Track(Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)));
            recipe.finishedDishSprite = dishSprite;
            service.UpdateOrderDishSprite(table, customer, recipe, dishSprite);
            RefreshBoard(board);

            card = content.GetComponentInChildren<OrderCardUI>(true);
            Assert.IsTrue(card.dishSpriteImage.enabled);
            Assert.AreSame(dishSprite, card.dishSpriteImage.sprite);

            // Verificar TableOrderNotesUI también
            GameObject canvasGo = Track(new GameObject("QA_HUDCanvas_T5", typeof(RectTransform), typeof(Canvas)));
            TableOrderNotesUI notes = Track(new GameObject("QA_Notes_T5", typeof(RectTransform))).AddComponent<TableOrderNotesUI>();
            notes.transform.SetParent(canvasGo.transform, false);
            notes.EnsureLayout();
            notes.RefreshNotes();

            foreach (Text text in notes.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(text.fontSize, TableOrderNotesUI.MinFontSize,
                    $"Texto {text.name} en TableOrderNotesUI debe ser >= 14 pt.");
            }

            recipe.finishedDishSprite = null;
            recipe.icon = null;
            notes.RefreshNotes();
            Image slipIcon = notes.notesContainer.GetChild(0).Find("DishIcon").GetComponent<Image>();
            Assert.IsFalse(slipIcon.enabled, "Sin sprite de receta en TableOrderNotesUI no debe mostrarse cuadro blanco.");
        }

        [Test]
        public void T6_ScrollViewport_ReceivesRaycasts_ForEmptyAreaDrag_WithoutBlockingOrderButtons()
        {
            GameObject parentGo = Track(new GameObject("QA_ScrollParent", typeof(RectTransform)));
            MethodInfo createScrollView = typeof(OrderBoardInitializer).GetMethod(
                "CreateScrollView",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(createScrollView, "OrderBoardInitializer.CreateScrollView debe existir para construir la pizarra programática.");

            GameObject scrollViewGo = Track((GameObject)createScrollView.Invoke(null, new object[] { parentGo.transform }));
            Assert.IsNotNull(scrollViewGo);

            ScrollRect scrollRect = scrollViewGo.GetComponent<ScrollRect>();
            Assert.IsNotNull(scrollRect, "El ScrollView debe tener ScrollRect.");
            Assert.IsFalse(scrollRect.horizontal);
            Assert.IsTrue(scrollRect.vertical);

            Transform viewportTransform = scrollViewGo.transform.Find("Viewport");
            Assert.IsNotNull(viewportTransform, "El ScrollView debe tener Viewport.");
            Image viewportImage = viewportTransform.GetComponent<Image>();
            Assert.IsNotNull(viewportImage, "El Viewport debe tener Image para recibir raycasts en áreas vacías.");
            Assert.IsTrue(viewportImage.raycastTarget, "El Viewport debe aceptar raycasts para permitir arrastre táctil en espacios vacíos.");
            Assert.LessOrEqual(viewportImage.color.a, 0.001f, "El Viewport debe mantenerse transparente para no alterar la UI.");
            Assert.IsNotNull(viewportTransform.GetComponent<RectMask2D>(), "El Viewport debe conservar RectMask2D para no desbordar comandas.");

            Assert.AreSame((RectTransform)viewportTransform, scrollRect.viewport);
            RectTransform content = scrollViewGo.transform.Find("Viewport/Content") as RectTransform;
            Assert.IsNotNull(content);
            Assert.AreSame(content, scrollRect.content);

            GameObject orderButtonGo = Track(new GameObject("OrderActionButton", typeof(RectTransform), typeof(Image), typeof(Button)));
            orderButtonGo.transform.SetParent(content, false);
            Button orderButton = orderButtonGo.GetComponent<Button>();
            Image orderButtonImage = orderButtonGo.GetComponent<Image>();
            Assert.IsTrue(orderButton.interactable, "Los botones de pedido deben seguir siendo interactuables.");
            Assert.IsTrue(orderButtonImage.raycastTarget, "Los botones de pedido deben seguir recibiendo raycasts por encima del viewport.");

            GameObject canvasGo = Track(new GameObject("QA_OrderBoardCanvas_T6", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.sortingOrder = 200;
            canvasGo.GetComponent<GraphicRaycaster>().enabled = false; // nace oculto como en juego
            GameObject backdropGo = Track(new GameObject("PanelRoot", typeof(RectTransform), typeof(Image)));
            backdropGo.transform.SetParent(canvasGo.transform, false);
            backdropGo.GetComponent<Image>().raycastTarget = true;
            backdropGo.SetActive(false);
            GameObject panelGo = Track(new GameObject("OrderBoardPanel", typeof(RectTransform), typeof(CanvasGroup)));
            panelGo.transform.SetParent(backdropGo.transform, false);
            panelGo.SetActive(false);
            OrderBoardUI board = canvasGo.AddComponent<OrderBoardUI>();
            board.backdropRoot = backdropGo;
            board.panelRoot = panelGo;
            board.panelCanvasGroup = panelGo.GetComponent<CanvasGroup>();
            board.Close();

            Assert.IsFalse(board.GetComponent<GraphicRaycaster>().enabled, "Con tablero oculto, el canvas no debe bloquear clics del HUD/mundo.");
            Assert.IsFalse(backdropGo.activeSelf);
            Assert.IsFalse(panelGo.activeSelf);
        }

        private static void RefreshBoard(OrderBoardUI board)
        {
            board.Close();
            board.Open();
        }

        private OrderBoardUI CreateBoardWithScroll(out RectTransform content)
        {
            GameObject canvasGo = Track(new GameObject("QA_OrderBoardCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.sortingOrder = 200;
            // Igual que en juego: el tablero nace oculto y sin raycaster (sección 4.6.1).
            canvasGo.GetComponent<GraphicRaycaster>().enabled = false;

            GameObject backdropGo = Track(new GameObject("PanelRoot", typeof(RectTransform), typeof(Image)));
            backdropGo.transform.SetParent(canvasGo.transform, false);
            backdropGo.GetComponent<Image>().raycastTarget = true;
            backdropGo.SetActive(false);

            GameObject panelGo = Track(new GameObject("OrderBoardPanel", typeof(RectTransform), typeof(CanvasGroup)));
            panelGo.transform.SetParent(backdropGo.transform, false);
            CanvasGroup cg = panelGo.GetComponent<CanvasGroup>();
            cg.alpha = 0f;
            cg.blocksRaycasts = false;
            cg.interactable = false;
            panelGo.SetActive(false);

            GameObject scrollGo = Track(new GameObject("ScrollView", typeof(RectTransform), typeof(ScrollRect)));
            scrollGo.transform.SetParent(panelGo.transform, false);
            ScrollRect scrollRect = scrollGo.GetComponent<ScrollRect>();

            GameObject viewportGo = Track(new GameObject("Viewport", typeof(RectTransform)));
            viewportGo.transform.SetParent(scrollGo.transform, false);
            RectTransform viewportRect = viewportGo.GetComponent<RectTransform>();

            GameObject contentGo = Track(new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup)));
            contentGo.transform.SetParent(viewportGo.transform, false);
            content = contentGo.GetComponent<RectTransform>();

            scrollRect.viewport = viewportRect;
            scrollRect.content = content;

            GameObject cardPrefab = Track(new GameObject("QA_OrderCardPrefab", typeof(RectTransform)));
            cardPrefab.SetActive(false);
            OrderCardUI cardUi = cardPrefab.AddComponent<OrderCardUI>();
            cardUi.tableNumberText = CreateChildText(cardPrefab.transform, "TableNumberText", 16);
            cardUi.customerNameText = CreateChildText(cardPrefab.transform, "CustomerNameText", 14);
            cardUi.recipeNameText = CreateChildText(cardPrefab.transform, "RecipeNameText", 14);
            cardUi.stateText = CreateChildText(cardPrefab.transform, "StateText", 14);
            cardUi.patienceTimeText = CreateChildText(cardPrefab.transform, "PatienceTimeText", 15);
            cardUi.priorityText = CreateChildText(cardPrefab.transform, "PriorityText", 14);

            GameObject dishGo = Track(new GameObject("DishSpriteImage", typeof(RectTransform), typeof(Image)));
            dishGo.transform.SetParent(cardPrefab.transform, false);
            Image dishImg = dishGo.GetComponent<Image>();
            dishImg.enabled = false;
            cardUi.dishSpriteImage = dishImg;

            GameObject btnGo = Track(new GameObject("ViewTableButton", typeof(RectTransform), typeof(Image), typeof(Button)));
            btnGo.transform.SetParent(cardPrefab.transform, false);
            CreateChildText(btnGo.transform, "Label", 14);
            cardUi.viewTableButton = btnGo.GetComponent<Button>();

            OrderBoardUI board = canvasGo.AddComponent<OrderBoardUI>();
            board.backdropRoot = backdropGo;
            board.panelRoot = panelGo;
            board.panelCanvasGroup = panelGo.GetComponent<CanvasGroup>();
            board.scrollRect = scrollRect;
            board.contentContainer = content;
            board.orderCardPrefab = cardPrefab;
            board.Close();
            return board;
        }

        private Text CreateChildText(Transform parent, string name, int fontSize)
        {
            GameObject go = Track(new GameObject(name, typeof(RectTransform), typeof(Text)));
            go.transform.SetParent(parent, false);
            Text text = go.GetComponent<Text>();
            text.fontSize = fontSize;
            return text;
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
