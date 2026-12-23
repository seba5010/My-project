#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_QA_BURBUJAS_CLIENTES")]
    public sealed class QaBurbujasClientesEditModeTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in _created.AsEnumerable().Reverse())
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            _created.Clear();
        }

        [Test]
        public void T1_OrderBubble_SortingOrderStaysAboveCustomerAndFurniture_BelowUI()
        {
            CustomerController customer = CreateCustomer("Customer_South", new Vector3(0f, -9.0f, 0f), 100);
            customer.RefreshOrderBubblePresentation();
            customer.orderBubble.SetActive(true);

            SpriteRenderer bg = customer.orderBubble.transform.Find("BubbleBG").GetComponent<SpriteRenderer>();
            Assert.Greater(bg.sortingOrder, customer.characterRenderer.sortingOrder,
                "La burbuja de pedido debe dibujarse por encima del cliente y mobiliario.");
            Assert.Less(bg.sortingOrder, 190,
                "La burbuja en mundo debe quedar por debajo de los Canvas de interfaz (>= 190).");

            if (customer.patienceCountdownUI != null && customer.patienceCountdownUI.CountdownText != null)
            {
                MeshRenderer countdownMr = customer.patienceCountdownUI.CountdownText.GetComponent<MeshRenderer>();
                Assert.Greater(countdownMr.sortingOrder, customer.characterRenderer.sortingOrder);
                Assert.Less(countdownMr.sortingOrder, 190);
            }
        }

        [Test]
        public void T2_OrderBubble_RestoresDishIconAfterNarrativeDialogue()
        {
            CustomerController customer = CreateCustomer("Customer_Dialogue", Vector3.zero, 10);
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            Texture2D tex = Track(new Texture2D(32, 32));
            Sprite dishSprite = Track(Sprite.Create(tex, new Rect(0f, 0f, 32f, 32f), new Vector2(0.5f, 0.5f), 16f));
            recipe.recipeName = "Completo Italiano";
            recipe.finishedDishSprite = dishSprite;

            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            customer.RefreshOrderBubblePresentation();
            customer.orderBubble.SetActive(true);
            customer.patienceBar.SetActive(true);

            MethodInfo showDialogue = typeof(CustomerController).GetMethod("ShowNarrativeDialogue", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(showDialogue);
            IEnumerator routine = (IEnumerator)showDialogue.Invoke(customer, new object[] { "¡Qué rico aroma!", 0f });
            while (routine.MoveNext()) { }

            Assert.IsTrue(customer.orderIconRenderer.enabled,
                "El icono del plato debe volver a mostrarse al terminar el diálogo narrativo.");
            Assert.AreSame(dishSprite, customer.orderIconRenderer.sprite);
            Assert.IsTrue(customer.patienceBar.activeSelf,
                "La barra de paciencia debe reaparecer si el cliente sigue esperando su plato.");
        }

        [Test]
        public void T3_OrderBubble_NeighboringCustomersDeOverlapBubbles()
        {
            CustomerController c1 = CreateCustomer("Customer_A", new Vector3(0f, 0f, 0f), 10);
            CustomerController c2 = CreateCustomer("Customer_B", new Vector3(0.35f, 0f, 0f), 10);

            c1.RefreshOrderBubblePresentation();
            c2.RefreshOrderBubblePresentation();
            c1.orderBubble.SetActive(true);
            c2.orderBubble.SetActive(true);

            MethodInfo updateLayout = typeof(CustomerController).GetMethod("UpdateOrderBubbleLayout", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(updateLayout);
            updateLayout.Invoke(c1, new object[] { 0f });
            updateLayout.Invoke(c2, new object[] { 0f });

            float separationY = Mathf.Abs(c1.orderBubble.transform.position.y - c2.orderBubble.transform.position.y);
            Assert.GreaterOrEqual(separationY, 0.55f,
                "Dos clientes vecinos deben escalonar verticalmente sus burbujas para no superponerse de forma ilegible.");
        }

        [Test]
        public void T4_OrderBubble_HidesOnDisableAndDoesNotDuplicateOnEnsure()
        {
            CustomerController customer = CreateCustomer("Customer_Pool", Vector3.zero, 10);
            customer.RefreshOrderBubblePresentation();
            customer.orderBubble.SetActive(true);
            customer.patienceBar.SetActive(true);

            customer.EnsureOrderBubbleVisual();
            int bubbleRoots = 0;
            foreach (Transform child in customer.transform)
            {
                if (child.name == "OrderBubbleRoot") bubbleRoots++;
            }
            Assert.AreEqual(1, bubbleRoots, "No debe duplicarse OrderBubbleRoot al recargar o re-inicializar.");

            customer.gameObject.SetActive(false);
            // En EditMode OnDisable puede no ejecutarse al desactivar; invocamos el contrato explícitamente.
            InvokePrivate(customer, "OnDisable");
            Assert.IsFalse(customer.orderBubble.activeSelf, "La burbuja debe ocultarse al desactivar/ir el cliente.");
            Assert.IsFalse(customer.patienceBar.activeSelf, "La barra de paciencia debe ocultarse al desactivar/ir el cliente.");
        }

        [Test]
        public void T5_NarrativeBubble_SkipsInactiveCustomerAndPreservesUnstretchedText()
        {
            NarrativeBubbleUI narrative = Track(new GameObject("NarrativeBubbleUI_QA")).AddComponent<NarrativeBubbleUI>();
            narrative.initialPoolSize = 1;
            InvokePrivate(narrative, "Awake");

            CustomerController customer = CreateCustomer("Customer_Inactive", Vector3.zero, 50);
            customer.gameObject.SetActive(false);

            MethodInfo displayMethod = typeof(NarrativeBubbleUI).GetMethod("DisplayMessage", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(displayMethod);

            System.Type msgType = typeof(NarrativeBubbleUI).GetNestedType("NarrativeMessage", BindingFlags.NonPublic);
            object msg = System.Activator.CreateInstance(msgType);
            msgType.GetField("customer").SetValue(msg, customer);
            msgType.GetField("text").SetValue(msg, "No debería quedar flotando");
            msgType.GetField("duration").SetValue(msg, 2f);
            msgType.GetField("moment").SetValue(msg, DialogueMoment.Introduction);

            IEnumerator routine = (IEnumerator)displayMethod.Invoke(narrative, new object[] { msg });
            Assert.IsFalse(routine.MoveNext(), "No debe mostrarse una burbuja narrativa para un cliente ya inactivo/despawneado.");
            Assert.AreEqual(0, narrative.ActiveBubbleCount);

            GameObject bubble = (GameObject)InvokePrivate(narrative, "GetPooledBubble");
            TextMesh tm = bubble.GetComponentInChildren<TextMesh>();
            tm.text = "Texto largo de prueba para verificar escala sin deformación";
            InvokePrivate(narrative, "AutoSizeBubble", bubble, tm);
            Vector3 worldScale = tm.transform.lossyScale;
            Assert.AreEqual(1f, worldScale.x, 0.05f, "El texto de NarrativeBubble no debe quedar estirado.");
            Assert.AreEqual(1f, worldScale.y, 0.05f, "El texto de NarrativeBubble no debe quedar aplastado.");

            InvokePrivate(narrative, "OnDestroy");
        }

        [Test]
        public void T6_ServiceRecovery_ClosesWhenCustomerLeavesAndFitsMobileAndPC()
        {
            GameObject canvasGO = Track(new GameObject("RootCanvas_QA"));
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<CanvasScaler>();

            GameObject presenterGO = Track(new GameObject("ServiceRecoveryPresenter_QA"));
            presenterGO.transform.SetParent(canvasGO.transform, false);
            ServiceRecoveryPresenter presenter = presenterGO.AddComponent<ServiceRecoveryPresenter>();
            GameObject panelRoot = Track(new GameObject("PanelRoot_QA", typeof(RectTransform)));
            panelRoot.transform.SetParent(presenterGO.transform, false);
            presenter.panelRoot = panelRoot;
            presenter.panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();
            InvokePrivate(presenter, "Awake");

            Assert.IsFalse(presenter.panelCanvasGroup.blocksRaycasts, "Cerrado no debe bloquear raycasts.");
            Assert.IsNull(canvasGO.GetComponent<SafeAreaFitter>(), "No debe inyectar SafeAreaFitter al Canvas raíz compartido.");

            Vector2 sizeMobile20x9 = ServiceRecoveryPresenter.CalculateResponsivePanelSize(new Vector2(2400f, 1080f));
            Vector2 sizeMobile16x9 = ServiceRecoveryPresenter.CalculateResponsivePanelSize(new Vector2(1280f, 720f));
            Vector2 sizePC = ServiceRecoveryPresenter.CalculateResponsivePanelSize(new Vector2(1920f, 1080f));
            Assert.LessOrEqual(sizeMobile20x9.x, 560f);
            Assert.LessOrEqual(sizeMobile16x9.y, 720f);
            Assert.LessOrEqual(sizePC.x, 560f);

            CustomerController customer = CreateCustomer("Customer_Recovery", Vector3.zero, 10);
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeName = "Cazuela";
            presenter.ShowRecoveryOptions(customer, recipe, "ing_papa");
            Assert.IsTrue(presenter.IsOpen);

            customer.currentState = CustomerState.Leaving;
            InvokePrivate(presenter, "Update");
            Assert.IsFalse(presenter.IsOpen, "El panel de rescate debe cerrarse si el cliente se va.");

            InvokePrivate(presenter, "OnDestroy");
        }

        private CustomerController CreateCustomer(string name, Vector3 pos, int sortingOrder)
        {
            GameObject go = Track(new GameObject(name));
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Texture2D tex = Track(new Texture2D(16, 32));
            sr.sprite = Track(Sprite.Create(tex, new Rect(0f, 0f, 16f, 32f), new Vector2(0.5f, 0f), 16f));
            sr.sortingOrder = sortingOrder;
            CustomerController controller = go.AddComponent<CustomerController>();
            controller.characterRenderer = sr;
            return controller;
        }

        private static object InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método {methodName}.");
            return method.Invoke(target, args);
        }

        private T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }
    }
}
#endif
