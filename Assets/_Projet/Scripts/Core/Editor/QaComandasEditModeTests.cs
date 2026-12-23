#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_QA_COMANDAS")]
    public sealed class QaComandasEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private OrderBoardUI previousBoardInstance;
        private TableOrderNotesUI previousNotesInstance;
        private DaySummaryUI previousSummaryInstance;
        private OrderBoardService previousServiceInstance;

        [SetUp]
        public void SetUp()
        {
            previousBoardInstance = OrderBoardUI.Instance;
            previousNotesInstance = TableOrderNotesUI.Instance;
            previousSummaryInstance = DaySummaryUI.Instance;
            previousServiceInstance = OrderBoardService.Instance;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object obj in createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            }
            createdObjects.Clear();

            SetStaticProperty(typeof(OrderBoardUI), "Instance", previousBoardInstance);
            SetStaticProperty(typeof(TableOrderNotesUI), "Instance", previousNotesInstance);
            SetStaticProperty(typeof(DaySummaryUI), "Instance", previousSummaryInstance);
            SetStaticProperty(typeof(OrderBoardService), "Instance", previousServiceInstance);
        }

        [TestCase(2400f, 1080f)]
        [TestCase(1280f, 720f)]
        [TestCase(1920f, 1080f)]
        public void T1_OrderBoardProgrammatic_DefaultsClosed_HasRectMask2D_AndMin14PtFonts(float width, float height)
        {
            InvokeStaticPrivate(typeof(OrderBoardInitializer), "CreateProgrammaticOrderBoard");
            OrderBoardUI board = UnityEngine.Object.FindAnyObjectByType<OrderBoardUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(board);
            Track(board.gameObject);
            if (board.orderCardPrefab != null) Track(board.orderCardPrefab);

            InvokePrivate(board, "Awake");

            Assert.IsFalse(board.backdropRoot.activeSelf, "backdropRoot debe iniciar desactivado.");
            Assert.IsFalse(board.panelRoot.activeSelf, "panelRoot debe iniciar desactivado.");
            Assert.IsFalse(board.panelCanvasGroup.blocksRaycasts, "blocksRaycasts debe iniciar desactivado.");
            Assert.IsFalse(board.panelCanvasGroup.interactable, "interactable debe iniciar desactivado.");

            var raycaster = board.GetComponent<GraphicRaycaster>();
            Assert.IsNotNull(raycaster);
            Assert.IsFalse(raycaster.enabled, "GraphicRaycaster debe estar desactivado mientras OrderBoard esta cerrado.");

            Assert.IsNotNull(board.scrollRect);
            Assert.IsNotNull(board.scrollRect.viewport);
            Assert.IsNotNull(board.scrollRect.viewport.GetComponent<RectMask2D>(), "El scroll debe usar RectMask2D.");

            Vector2 panelSize = OrderBoardUI.CalculateResponsivePanelSize(new Vector2(width, height));
            Assert.LessOrEqual(panelSize.x, width);
            Assert.LessOrEqual(panelSize.y, height);

            var cardPrefab = board.orderCardPrefab;
            Assert.IsNotNull(cardPrefab);
            foreach (Text txt in cardPrefab.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(txt.fontSize, 14, $"Texto '{txt.name}' debe tener >= 14 pt.");
                Assert.IsFalse(txt.resizeTextForBestFit && txt.resizeTextMinSize < 14,
                    $"Texto '{txt.name}' no debe encoger debajo de 14 pt.");
            }
        }

        [Test]
        public void T2_OrderBoard_CloseButtonSetAsLastSiblingAfterRefresh_AndCardsRemovedWithoutOrphans()
        {
            InvokeStaticPrivate(typeof(OrderBoardInitializer), "CreateProgrammaticOrderBoard");
            OrderBoardUI board = UnityEngine.Object.FindAnyObjectByType<OrderBoardUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(board);
            Track(board.gameObject);
            if (board.orderCardPrefab != null) Track(board.orderCardPrefab);

            GameObject serviceGo = Track(new GameObject("QA_OrderBoardService"));
            OrderBoardService service = serviceGo.AddComponent<OrderBoardService>();
            service.Initialize();

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeName = "Cazuela de Vacuno Tradicional";

            GameObject tableGo = Track(new GameObject("QA_Table"));
            Table table = tableGo.AddComponent<Table>();
            table.tableNumber = 3;

            GameObject customerGo = Track(new GameObject("QA_Customer"));
            CustomerController customer = customerGo.AddComponent<CustomerController>();
            customer.maxPatience = 60f;
            customer.currentPatience = 45f;
            customer.orderedDish = recipe;
            customer.assignedTable = table;

            var order = new Table.DinerOrderInfo
            {
                customer = customer,
                recipe = recipe,
                isServed = false
            };
            table.pendingDinerOrders.Add(order);
            service.RestoreOrderFromTable(table, customer, recipe);

            InvokePrivate(board, "Awake");
            board.Open();

            Assert.AreEqual(1, board.contentContainer.childCount, "Debe crearse exactamente 1 tarjeta.");
            OrderCardUI card = board.contentContainer.GetComponentInChildren<OrderCardUI>(true);
            Assert.IsNotNull(card);
            Assert.IsFalse(card.dishSpriteImage.enabled, "Sin sprite, Image.enabled debe ser false para evitar cuadros blancos.");

            // Simular entrega y verificar que no queden tarjetas huerfanas tras el refresco
            order.isServed = true;
            InvokePrivate(board, "RebuildOrderList");

            Assert.AreEqual(0, board.contentContainer.childCount, "Al entregar la orden no deben quedar tarjetas huerfanas.");
            Assert.AreEqual(board.closeButton.transform.parent.childCount - 1,
                board.closeButton.transform.GetSiblingIndex(),
                "closeButton debe permanecer como ultimo hermano tras cada refresco.");

            // Cierre por toque exterior (backdrop)
            Button backdropBtn = board.backdropRoot.GetComponent<Button>();
            Assert.IsNotNull(backdropBtn);
            backdropBtn.onClick.Invoke();
            Assert.IsFalse(board.panelRoot.activeSelf, "Toque exterior debe cerrar OrderBoard.");
            Assert.IsFalse(board.backdropRoot.activeSelf, "backdropRoot debe desactivarse al cerrar.");
        }

        [Test]
        public void T3_PatienceBars_AnchoredAtVector2Zero_NoOverflow_NoStrayLineWhenZeroOrNaN()
        {
            GameObject canvasGo = Track(new GameObject("QA_NotesCanvas", typeof(Canvas)));
            TableOrderNotesUI notes = TableOrderNotesUI.EnsureInstalled();
            Track(notes.gameObject);
            notes.transform.SetParent(canvasGo.transform, false);
            notes.EnsureLayout();

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeName = "Pastel de Choclo";

            var entry = new TableOrderNotesUI.TableOrderEntry
            {
                table = null,
                tableNumber = 1,
                recipe = recipe,
                customer = null,
                status = TableOrderNotesUI.OrderSlipStatus.WaitingFood,
                patienceRatio = float.NaN
            };
            InvokePrivate(notes, "CreateSlipItem", entry);

            Transform slip = notes.notesContainer.Find("Slip_Table_1");
            Assert.IsNotNull(slip);
            Transform barTransform = slip.Find("PatienceBar");
            Assert.IsNotNull(barTransform);
            RectTransform barRect = barTransform as RectTransform;
            Image barImg = barTransform.GetComponent<Image>();

            Assert.AreEqual(Vector2.zero, barRect.anchorMin, "R28.3: PatienceBar anchorMin debe ser Vector2.zero.");
            Assert.AreEqual(Vector2.zero, barRect.anchorMax, "R28.3: PatienceBar anchorMax debe ser Vector2.zero.");
            Assert.AreEqual(Vector2.zero, barRect.pivot, "R28.3: PatienceBar pivot debe ser Vector2.zero.");
            Assert.IsFalse(float.IsNaN(barRect.sizeDelta.x), "No debe propagar NaN a sizeDelta.");
            Assert.IsFalse(barImg.enabled, "Con paciencia 0/NaN no debe quedar linea suelta visible.");

            // Verificar barra opcional de OrderCardUI
            GameObject cardGo = Track(new GameObject("QA_Card", typeof(RectTransform)));
            OrderCardUI card = cardGo.AddComponent<OrderCardUI>();
            GameObject fillGo = Track(new GameObject("PatienceFill", typeof(RectTransform), typeof(Image)));
            fillGo.transform.SetParent(cardGo.transform, false);
            card.patienceFillImage = fillGo.GetComponent<Image>();
            card.patienceFillImage.type = Image.Type.Simple;

            var info = new OrderBoardService.ActiveOrderInfo
            {
                recipe = recipe,
                maxPatience = 50f,
                patienceRemaining = 0f,
                state = OrderBoardService.OrderState.Pending
            };
            card.Initialize(info, null);
            Assert.IsFalse(card.patienceFillImage.enabled, "PatienceFill en 0 no debe dejar linea suelta.");
            Assert.AreEqual(Vector2.zero, card.patienceFillImage.rectTransform.anchorMin);
        }

        [Test]
        public void T4_DaySummaryUI_CoherentNonNegativeStats_AndCloseButtonNotCovered()
        {
            GameObject canvasGo = Track(new GameObject("QA_DaySummaryCanvas", typeof(Canvas), typeof(CanvasScaler)));
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject summaryGo = Track(new GameObject("QA_DaySummary", typeof(RectTransform)));
            summaryGo.transform.SetParent(canvasGo.transform, false);
            DaySummaryUI summary = summaryGo.AddComponent<DaySummaryUI>();
            summary.EnsureUI();

            DayStatsTracker.Reset();
            typeof(DayStatsTracker).GetProperty("Income").SetValue(null, 1500);
            typeof(DayStatsTracker).GetProperty("CustomersServed").SetValue(null, 1);
            typeof(DayStatsTracker).GetProperty("Tips").SetValue(null, 200);

            summary.Show();
            Assert.IsTrue(summary.IsVisible);
            Assert.AreEqual("Ingresos: $1.500", summary.IncomeText.text);
            Assert.AreEqual("Clientes atendidos: 1", summary.CustomersServedText.text);
            Assert.AreEqual("Propinas: $200", summary.TipsText.text);
            Assert.AreEqual(summary.PanelRect.childCount - 1, summary.CloseButton.transform.GetSiblingIndex(),
                "El boton cerrar debe quedar al frente (ultimo hermano).");
            Assert.GreaterOrEqual(summary.IncomeText.fontSize, 14);
            Assert.GreaterOrEqual(summary.TomorrowObjectiveText.fontSize, 14);

            summary.HandleEscapePressed();
            Assert.IsFalse(summary.IsVisible, "ESC debe cerrar DaySummaryUI.");
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontro {methodName}");
            method.Invoke(target, args);
        }

        private static void InvokeStaticPrivate(Type type, string methodName, params object[] args)
        {
            MethodInfo method = type.GetMethod(methodName, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontro {methodName}");
            method.Invoke(null, args);
        }

        private static void SetStaticProperty(Type type, string propName, object value)
        {
            PropertyInfo prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite) prop.SetValue(null, value);
        }
    }
}
#endif
