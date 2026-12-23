#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de la caché de presentación del comensal y del reinicio
    /// de la restauración de comensales (REV_CLIENTES_REND, hallazgos 1.1,
    /// 1.2, 1.3, 1.4, 2.1 y 3.1). Los miembros privados se acceden por reflexión
    /// porque el ensamblado de pruebas no ve internal/private.
    /// </summary>
    [TestFixture]
    [Category("L4_12_CLIENTES_CACHE")]
    public sealed class ClientesCacheFixEditModeTests
    {
        private readonly List<Object> created = new List<Object>();
        private GameObject customerObject;

        [SetUp]
        public void SetUp()
        {
            customerObject = Track(new GameObject("Customer_CacheTest"));
            SpriteRenderer renderer = customerObject.AddComponent<SpriteRenderer>();
            Texture2D texture = new Texture2D(16, 32);
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, 16f, 32f),
                new Vector2(0.5f, 0f),
                16f);
            renderer.sprite = sprite;
            Track(texture);
            Track(sprite);
            customerObject.transform.localScale = Vector3.one * 0.6f;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        [Test]
        public void OrderBubble_RelayoutsWhenPatienceBarActivatesAfterLayout()
        {
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            controller.RefreshOrderBubblePresentation();
            controller.orderBubble.SetActive(true);

            // Estado conocido: layout cacheado con la barra oculta.
            controller.patienceBar.SetActive(false);
            InvokeInstance(controller, "Update");
            Vector3 withoutBar = controller.orderBubble.transform.localPosition;

            controller.patienceBar.SetActive(true);
            InvokeInstance(controller, "Update");
            Vector3 withBar = controller.orderBubble.transform.localPosition;

            // La diferencia proviene solo del ancla (el bobbing es despreciable
            // entre dos llamadas del mismo frame): sin el fix sería ~0.
            Assert.Greater(withBar.y, withoutBar.y + 0.02f,
                "Activar la barra de paciencia debe reanclar la burbuja por encima de ella.");
        }

        [Test]
        public void OrderBubble_RelayoutsWhenRecipeTextBecomesVisibleWithoutRefresh()
        {
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            controller.RefreshOrderBubblePresentation();
            controller.orderBubble.SetActive(true);

            // Cambio de visibilidad del texto sin pasar por RefreshOrderBubblePresentation.
            controller.recipeNameText.text = "Demostración";
            InvokeInstance(controller, "UpdateBubbleContentVisibility");
            Assert.IsTrue(controller.recipeNameText.gameObject.activeSelf);

            Vector3 beforePosition = controller.recipeNameText.transform.localPosition;
            float beforeScale = controller.recipeNameText.transform.localScale.x;

            InvokeInstance(controller, "Update");

            Assert.AreNotEqual(beforePosition, controller.recipeNameText.transform.localPosition,
                "El Update siguiente debe recolocar el texto que se volvió visible.");
            Assert.Greater(Mathf.Abs(controller.recipeNameText.transform.localScale.x),
                Mathf.Abs(beforeScale) + 0.01f,
                "La escala del texto debe compensar la escala reducida de la burbuja.");
        }

        [Test]
        public void SeatedSorting_InvalidatesCachedDepthOrder_AndPoolResetsIt()
        {
            SpriteRenderer renderer = customerObject.GetComponent<SpriteRenderer>();
            CustomerController customer = customerObject.AddComponent<CustomerController>();
            customer.characterRenderer = renderer;
            customer.currentState = CustomerState.Entering;
            customerObject.transform.position = new Vector3(0f, -9f, 0f);

            InvokeInstance(customer, "LateUpdate");
            Assert.AreEqual(100, renderer.sortingOrder);
            Assert.AreEqual(100, GetPrivateField<int>(customer, "_cachedDepthSortingOrder"));

            GameObject tableObject = Track(new GameObject("Table_Sort"));
            tableObject.AddComponent<SpriteRenderer>().sortingOrder = 10;
            Table table = tableObject.AddComponent<Table>();

            GameObject chairObject = Track(new GameObject("Chair_South"));
            chairObject.transform.SetParent(tableObject.transform, false);
            chairObject.transform.localPosition = new Vector3(0f, -1.2f, 0f);
            Chair chair = chairObject.AddComponent<Chair>();

            customer.assignedTable = table;
            customer.assignedChair = chair;
            customer.UpdateSeatedSortingOrder();
            Assert.AreEqual(14, renderer.sortingOrder,
                "La silla sur debe dibujar al comensal delante de la mesa.");
            Assert.AreEqual(int.MinValue, GetPrivateField<int>(customer, "_cachedDepthSortingOrder"),
                "Sentarse debe invalidar la caché de profundidad.");

            // Al salir desde la misma Y de entrada, el orden caminando debe recuperarse.
            customer.currentState = CustomerState.Leaving;
            InvokeInstance(customer, "LateUpdate");
            Assert.AreEqual(100, renderer.sortingOrder,
                "La caché invalidada debe permitir reponer el orden de profundidad al caminar.");

            customer.OnSpawnFromPool();
            Assert.AreEqual(int.MinValue, GetPrivateField<int>(customer, "_cachedDepthSortingOrder"),
                "El pool debe invalidar la caché de profundidad.");
        }

        [Test]
        public void PoolSpawn_ResetsPatiencePresentationCache()
        {
            CustomerController customer = customerObject.AddComponent<CustomerController>();
            customer.EnsureOrderBubbleVisual();
            customer.orderBubble.SetActive(true);
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 10f;
            customer.currentPatience = 9.7f;

            InvokeInstance(customer, "Update");
            Assert.AreEqual(9, GetPrivateField<int>(customer, "_lastPatienceCountdownSecond"));

            customer.OnSpawnFromPool();

            Assert.AreEqual(-1, GetPrivateField<int>(customer, "_lastPatienceCountdownSecond"));
            Assert.AreEqual(-1f, GetPrivateField<float>(customer, "_lastPatienceBarRatio"));
            Assert.AreEqual(-1f, GetPrivateField<float>(customer, "_lastPatienceColorRatio"));
        }

        [Test]
        public void NarrativeDialogue_RestoresPatienceBarWhileWaitingForFood()
        {
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            controller.RefreshOrderBubblePresentation();
            controller.orderBubble.SetActive(true);
            controller.patienceBar.SetActive(true);
            controller.currentState = CustomerState.WaitingForFood;

            IEnumerator dialogue = (IEnumerator)InvokeInstance(controller, "ShowNarrativeDialogue", "¡Hola!", 0f);
            Assert.IsNotNull(dialogue);
            // Duración 0: la rutina se ejecuta completa en un único MoveNext.
            Assert.IsFalse(dialogue.MoveNext());

            Assert.IsTrue(controller.patienceBar.activeSelf,
                "Al terminar el diálogo, la barra de paciencia debe reaparecer si el comensal sigue esperando el plato.");
        }

        [Test]
        public void CustomerManager_OpeningRestaurant_ClearsRestoringFlag()
        {
            GameObject managerObject = Track(new GameObject("Test_CustomerManager"));
            CustomerManager manager = managerObject.AddComponent<CustomerManager>();

            MethodInfo restoreMethod = typeof(CustomerManager).GetMethod(
                "RestoreWaitingDiners", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(restoreMethod);
            IEnumerator restore = (IEnumerator)restoreMethod.Invoke(manager, null);
            Coroutine routine = manager.StartCoroutine(restore);
            SetPrivateField(manager, "restoreRoutine", routine);
            SetPrivateField(manager, "<IsRestoringWaitingDiners>k__BackingField", true);
            Assert.IsTrue(manager.IsRestoringWaitingDiners);

            InvokeInstance(manager, "HandleOperatingStateChanged", true);

            Assert.IsFalse(manager.IsRestoringWaitingDiners,
                "Detener la restauración al abrir no debe dejar el flag bloqueando los reintentos de Update.");
            Assert.IsNull(GetPrivateField<Coroutine>(manager, "restoreRoutine"));
        }

        private T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        private static object InvokeInstance(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método {methodName} en {target.GetType().Name}.");
            return method.Invoke(target, args);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }
    }
}
#endif
