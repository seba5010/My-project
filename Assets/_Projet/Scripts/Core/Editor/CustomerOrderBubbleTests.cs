#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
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
        public void OrderBubble_IsAboveCharacter_WithStableWorldScale()
        {
            CustomerController controller = customerObject.AddComponent<CustomerController>();
            controller.RefreshOrderBubblePresentation();
            controller.orderBubble.SetActive(true);

            float headY = controller.characterRenderer.bounds.max.y;
            float bubbleBottomY = GetBubbleBottomY(controller);
            Assert.Greater(bubbleBottomY, headY);
            Assert.AreEqual(0.12f, bubbleBottomY - headY, 0.001f);
            Assert.AreEqual(0.48f, Mathf.Abs(controller.orderBubble.transform.lossyScale.x), 0.001f);
            Assert.AreEqual(0.48f, Mathf.Abs(controller.orderBubble.transform.lossyScale.y), 0.001f);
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
                Assert.AreEqual(0.46f, Mathf.Max(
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
