#if UNITY_EDITOR
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class CustomerOrderBubbleTests
    {
        private GameObject customerObject;
        private Texture2D characterTexture;
        private Sprite characterSprite;

        [SetUp]
        public void SetUp()
        {
            customerObject = new GameObject("Customer_Test");
            SpriteRenderer characterRenderer = customerObject.AddComponent<SpriteRenderer>();
            characterTexture = new Texture2D(16, 32);
            characterSprite = Sprite.Create(
                characterTexture,
                new Rect(0f, 0f, 16f, 32f),
                new Vector2(0.5f, 0f),
                16f);
            characterRenderer.sprite = characterSprite;
            customerObject.transform.localScale = Vector3.one * 0.6f;
        }

        [TearDown]
        public void TearDown()
        {
            if (customerObject != null) Object.DestroyImmediate(customerObject);
            if (characterSprite != null) Object.DestroyImmediate(characterSprite);
            if (characterTexture != null) Object.DestroyImmediate(characterTexture);
        }

        [Test]
        public void OrderBubble_IsAboveCharacter_WithProportionalWorldScale()
        {
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            controller.RefreshOrderBubblePresentation();
            controller.orderBubble.SetActive(true);

            float headY = controller.characterRenderer.bounds.max.y;
            float bubbleBottomY = GetBubbleBottomY(controller);
            Assert.Greater(bubbleBottomY, headY);
            Assert.AreEqual(0.12f, bubbleBottomY - headY, 0.001f);

            float characterWidth = controller.characterRenderer.bounds.size.x;
            float bubbleWidth = GetBubbleBackground(controller).bounds.size.x;
            Assert.That(bubbleWidth, Is.EqualTo(characterWidth * 1.05f).Within(0.02f),
                "El ancho de la nube debe ser proporcional al ancho del personaje.");
            Assert.LessOrEqual(bubbleWidth, 1.0f);
        }

        [Test]
        public void OrderBubble_ShowsCanonicalNames_AndFinishedDishSprite()
        {
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            CharacterSO character = ScriptableObject.CreateInstance<CharacterSO>();
            CustomerSO customerType = ScriptableObject.CreateInstance<CustomerSO>();
            RecipeSO recipe = ScriptableObject.CreateInstance<RecipeSO>();
            Texture2D iconTexture = new Texture2D(16, 16);
            Texture2D dishTexture = new Texture2D(64, 64);
            Sprite iconSprite = Sprite.Create(iconTexture, new Rect(0f, 0f, 16f, 16f), new Vector2(0.5f, 0.5f), 16f);
            Sprite dishSprite = Sprite.Create(dishTexture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 16f);

            try
            {
                character.displayName = "Dafne";
                customerType.customerTitle = "Cliente normal";
                recipe.recipeName = "Completo italiano";
                recipe.icon = iconSprite;
                recipe.finishedDishSprite = dishSprite;
                controller.characterAppearance = character;
                controller.customerData = customerType;
                controller.orderedDish = recipe;

                controller.RefreshOrderBubblePresentation();

                Assert.AreEqual("Dafne", controller.customerNameText.text);
                Assert.AreEqual("Completo italiano", controller.recipeNameText.text);
                Assert.AreSame(dishSprite, controller.orderIconRenderer.sprite);
                Assert.IsTrue(controller.orderIconRenderer.enabled);

                Bounds cloud = GetBubbleBackground(controller).bounds;
                float expectedIconWorldSize = Mathf.Min(cloud.size.x, cloud.size.y) * 0.42f;
                Assert.AreEqual(expectedIconWorldSize, Mathf.Max(
                    controller.orderIconRenderer.bounds.size.x,
                    controller.orderIconRenderer.bounds.size.y), 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(character);
                Object.DestroyImmediate(customerType);
                Object.DestroyImmediate(recipe);
                Object.DestroyImmediate(iconSprite);
                Object.DestroyImmediate(dishSprite);
                Object.DestroyImmediate(iconTexture);
                Object.DestroyImmediate(dishTexture);
            }
        }

        [Test]
        public void OrderBubble_IconStaysInsideCloudBounds()
        {
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            RecipeSO recipe = ScriptableObject.CreateInstance<RecipeSO>();
            Texture2D dishTexture = new Texture2D(64, 64);
            Sprite dishSprite = Sprite.Create(dishTexture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 16f);

            try
            {
                recipe.finishedDishSprite = dishSprite;
                controller.orderedDish = recipe;
                controller.RefreshOrderBubblePresentation();
                controller.orderBubble.SetActive(true);

                Bounds cloud = GetBubbleBackground(controller).bounds;
                Bounds icon = controller.orderIconRenderer.bounds;
                const float tolerance = 0.001f;
                Assert.GreaterOrEqual(icon.min.x, cloud.min.x - tolerance);
                Assert.LessOrEqual(icon.max.x, cloud.max.x + tolerance);
                Assert.GreaterOrEqual(icon.min.y, cloud.min.y - tolerance);
                Assert.LessOrEqual(icon.max.y, cloud.max.y + tolerance);
            }
            finally
            {
                Object.DestroyImmediate(recipe);
                Object.DestroyImmediate(dishSprite);
                Object.DestroyImmediate(dishTexture);
            }
        }

        [Test]
        public void OrderBubble_PatienceBarHangsBelowCloudWithoutCoveringIt()
        {
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            controller.RefreshOrderBubblePresentation();
            controller.orderBubble.SetActive(true);
            controller.patienceBar.SetActive(true);

            Bounds cloud = GetBubbleBackground(controller).bounds;
            SpriteRenderer barRenderer = controller.patienceBar
                .transform.Find("PBarBG")
                .GetComponent<SpriteRenderer>();
            Bounds bar = barRenderer.bounds;

            Assert.LessOrEqual(bar.max.y, cloud.min.y + 0.001f,
                "La barra de paciencia debe quedar pegada por debajo de la nube, sin taparla.");
            Assert.Greater(bar.max.y, cloud.min.y - 0.05f,
                "La barra debe quedar contigua a la nube.");
        }

        [Test]
        public void OrderBubble_NameTextIsLegibleInWorldSpace()
        {
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            controller.RefreshOrderBubblePresentation();
            controller.orderBubble.SetActive(true);

            Assert.GreaterOrEqual(controller.customerNameText.characterSize, 0.08f);
            Assert.AreEqual(1f, Mathf.Abs(controller.customerNameText.transform.lossyScale.x), 0.01f);
        }

        [Test]
        public void Chair_SitPosition_AnchorsCustomerWhenNoAuthoredAnchor()
        {
            GameObject chairObject = new GameObject("Chair_Anchor");
            try
            {
                chairObject.transform.position = new Vector3(2f, -3f, 0f);
                Chair chair = chairObject.AddComponent<Chair>();
                Assert.AreEqual(chairObject.transform.position, chair.GetSitPosition());

                GameObject anchor = new GameObject("SitPosition");
                anchor.transform.SetParent(chairObject.transform, false);
                anchor.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                chair.sitPosition = anchor.transform;
                Assert.AreEqual(new Vector3(2f, -2.75f, 0f), chair.GetSitPosition());
            }
            finally
            {
                Object.DestroyImmediate(chairObject);
            }
        }

        [Test]
        public void Chair_CollidersNeverBlockThePlayer()
        {
            GameObject chairObject = new GameObject("Chair_Collider");
            try
            {
                BoxCollider2D collider = chairObject.AddComponent<BoxCollider2D>();
                collider.isTrigger = false;
                Chair chair = chairObject.AddComponent<Chair>();

                chair.EnsureNonBlockingColliders();

                Assert.IsTrue(collider.isTrigger,
                    "Las sillas deben ser no bloqueantes para el jugador.");
            }
            finally
            {
                Object.DestroyImmediate(chairObject);
            }
        }

        [Test]
        public void SeatedCustomer_UsesSitFrames_AndDoesNotRecalibrateToExtendedCell()
        {
            GameObject seatedCustomerObject = new GameObject("Customer_Seated");
            GameObject tableObject = new GameObject("Table_Seated");
            GameObject chairObject = new GameObject("Chair_Seated");
            CustomerSO customerType = ScriptableObject.CreateInstance<CustomerSO>();

            try
            {
                SpriteRenderer renderer = seatedCustomerObject.AddComponent<SpriteRenderer>();
                CustomerController controller = seatedCustomerObject.AddComponent<CustomerController>();
                controller.characterRenderer = renderer;

                Table table = tableObject.AddComponent<Table>();
                tableObject.AddComponent<SpriteRenderer>().sortingOrder = 5;

                chairObject.transform.SetParent(tableObject.transform, false);
                chairObject.transform.localPosition = new Vector3(1f, 0f, 0f);
                Chair chair = chairObject.AddComponent<Chair>();
                chair.rotationDegrees = 90;

                controller.assignedTable = table;
                controller.assignedChair = chair;

                CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(
                    "Assets/_Projet/Resources/Characters/alex.asset");
                Assert.IsNotNull(character, "Falta el CharacterSO canónico alex.");
                controller.Setup(customerType, character, Vector2Int.zero, Vector2Int.zero, asParty: true);

                Vector3 standingScale = controller.transform.localScale;

                MethodInfo sitMethod = typeof(CustomerController).GetMethod(
                    "PlaySitAnimationForAssignedChair",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(sitMethod);
                IEnumerator routine = (IEnumerator)sitMethod.Invoke(controller, null);
                Assert.IsNotNull(routine);
                Assert.IsTrue(routine.MoveNext(), "La rutina debe iniciar la pose Sit.");

                IEnumerator sitPlayback = routine.Current as IEnumerator;
                Assert.IsNotNull(sitPlayback, "Debe reproducirse la acción Extended Sit.");
                Assert.IsTrue(sitPlayback.MoveNext(), "El primer frame de sentado debe aplicarse.");

                CharacterExtendedAnimationSetSO set = AssetDatabase.LoadAssetAtPath<CharacterExtendedAnimationSetSO>(
                    "Assets/_Projet/Resources/CharacterExtendedAnimations/alex.asset");
                Assert.IsNotNull(set);
                Sprite expectedFirstSitFrame = set.GetFrames(
                    CharacterExtendedAction.Sit, CharacterDirection.Right)[0];
                Assert.IsNotNull(expectedFirstSitFrame, "La hoja Extended de alex debe tener frames Sit.");
                Assert.AreSame(expectedFirstSitFrame, controller.characterRenderer.sprite);

                Assert.IsFalse(controller.appearanceController.enabled,
                    "La calibración de escala debe suspenderse durante la pose sentada.");
                Assert.AreEqual(standingScale.x, controller.transform.localScale.x, 0.0001f,
                    "Los frames Extended no deben recalibrar la escala del personaje.");
            }
            finally
            {
                Object.DestroyImmediate(chairObject);
                Object.DestroyImmediate(tableObject);
                Object.DestroyImmediate(seatedCustomerObject);
                Object.DestroyImmediate(customerType);
            }
        }

        [Test]
        public void SeatedCustomer_SortingOrder_IsBehindNorthChair_AndInFrontOfSouthChair()
        {
            GameObject seatedCustomerObject = new GameObject("Customer_Sort");
            GameObject tableObject = new GameObject("Table_Sort");
            GameObject northChairObject = new GameObject("Chair_North");
            GameObject southChairObject = new GameObject("Chair_South");

            try
            {
                SpriteRenderer renderer = seatedCustomerObject.AddComponent<SpriteRenderer>();
                CustomerController customer = seatedCustomerObject.AddComponent<CustomerController>();
                customer.characterRenderer = renderer;

                Table table = tableObject.AddComponent<Table>();
                tableObject.AddComponent<SpriteRenderer>().sortingOrder = 10;

                northChairObject.transform.SetParent(tableObject.transform, false);
                northChairObject.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                Chair northChair = northChairObject.AddComponent<Chair>();

                southChairObject.transform.SetParent(tableObject.transform, false);
                southChairObject.transform.localPosition = new Vector3(0f, -1.2f, 0f);
                Chair southChair = southChairObject.AddComponent<Chair>();

                customer.assignedTable = table;
                customer.assignedChair = northChair;
                customer.UpdateSeatedSortingOrder();
                Assert.AreEqual(9, renderer.sortingOrder,
                    "El comensal de la silla norte debe dibujarse por detrás de la mesa.");

                customer.assignedChair = southChair;
                customer.UpdateSeatedSortingOrder();
                Assert.AreEqual(14, renderer.sortingOrder,
                    "El comensal de la silla sur debe dibujarse por delante de la mesa.");
            }
            finally
            {
                Object.DestroyImmediate(northChairObject);
                Object.DestroyImmediate(southChairObject);
                Object.DestroyImmediate(tableObject);
                Object.DestroyImmediate(seatedCustomerObject);
            }
        }

        private static SpriteRenderer GetBubbleBackground(CustomerController controller)
        {
            return controller.orderBubble.transform.Find("BubbleBG").GetComponent<SpriteRenderer>();
        }

        private static float GetBubbleBottomY(CustomerController controller)
        {
            float bottomY = float.PositiveInfinity;
            foreach (SpriteRenderer renderer in controller.orderBubble.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer != null && renderer.sprite != null)
                {
                    bottomY = Mathf.Min(bottomY, renderer.bounds.min.y);
                }
            }
            return bottomY;
        }
    }
}
#endif
