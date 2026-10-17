using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Cooking
{
    public class DishInstance : MonoBehaviour
    {
        [Header("Dish Data")]
        public RecipeSO recipeData;
        public RecipeSO recipe { get => recipeData; set => recipeData = value; }
        public bool isCooked = true;
        public bool kitchenMasteryCredited = false;
        [System.NonSerialized] public object targetCustomer;
        [System.NonSerialized] public object targetTable;
        [System.NonSerialized] public object targetDinerOrder;
        [System.NonSerialized] public bool isReserved = false;

        [Header("Aderezos & Condimentos")]
        public IngredientSO appliedDressing;
        public float dressingTipBonus = 0f;

        [Header("Temperatura & Preservación")]
        public bool isChilled = false;
        public bool isFrozen = false;
        public float heatLevel = 1.0f; // 1.0 = recién hecho humeante, 0.2 = refrigerado, 0.0 = congelado

        [Header("Visuals & Animation")]
        public SpriteRenderer dishRenderer;
        public FoodMotionAnimator motionAnimator;

        public void Setup(RecipeSO recipe, object customer = null, object table = null)
        {
            this.recipeData = recipe;
            this.targetCustomer = customer;
            this.targetTable = table;

            if (dishRenderer == null)
            {
                dishRenderer = GetComponent<SpriteRenderer>();
                if (dishRenderer == null)
                {
                    dishRenderer = gameObject.AddComponent<SpriteRenderer>();
                }
            }

            if (dishRenderer != null && recipe != null)
            {
                dishRenderer.sprite = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
                dishRenderer.sortingOrder = 10;
            }

            // Ensure motion animator is active and configured
            if (motionAnimator == null)
            {
                motionAnimator = GetComponent<FoodMotionAnimator>();
                if (motionAnimator == null)
                {
                    motionAnimator = gameObject.AddComponent<FoodMotionAnimator>();
                }
            }

            if (motionAnimator != null && recipe != null)
            {
                // Hot dishes have rising steam
                bool isHotDish = recipe.category == RecipeCategory.PlatoPrincipal ||
                                 recipe.category == RecipeCategory.Acompanamiento ||
                                 recipe.recipeID.Contains("cazuela") ||
                                 recipe.recipeID.Contains("ramen") ||
                                 recipe.recipeID.Contains("asado") ||
                                 recipe.recipeID.Contains("pizza") ||
                                 recipe.recipeID.Contains("completo") ||
                                 recipe.recipeID.Contains("pastel") ||
                                 recipe.recipeID.Contains("steak") ||
                                 recipe.recipeID.Contains("roscas") ||
                                 recipe.recipeID.Contains("burger");

                motionAnimator.SetBaseTransform(transform.localPosition, Vector3.one);
                motionAnimator.SetupSteam(isHotDish);
                motionAnimator.SetState(FoodMotionState.IdleFloating);
                motionAnimator.TriggerSpawnBounce();
            }
        }

        public void SetMotionState(FoodMotionState state)
        {
            if (motionAnimator == null)
            {
                motionAnimator = GetComponent<FoodMotionAnimator>();
                if (motionAnimator == null) motionAnimator = gameObject.AddComponent<FoodMotionAnimator>();
            }
            motionAnimator.SetState(state);
        }

        public void TriggerSpawnBounce(float peakScaleMultiplier = 1.35f, float duration = 0.38f)
        {
            motionAnimator?.TriggerSpawnBounce(peakScaleMultiplier, duration);
        }

        public void TriggerServeBounce(float dropHeight = 0.12f, float duration = 0.3f)
        {
            motionAnimator?.TriggerServeBounce(dropHeight, duration);
        }

        public void TriggerBiteJiggle(float intensity = 0.04f, float duration = 0.22f)
        {
            motionAnimator?.TriggerBiteJiggle(intensity, duration);
        }

        public void ApplyDressing(IngredientSO dressing)
        {
            if (dressing == null) return;
            appliedDressing = dressing;
            dressingTipBonus = (dressing.category == IngredientCategory.Aderezo) ? 0.25f : 0.15f;
            TriggerSpawnBounce(1.15f, 0.2f);
        }

        public void ChillDish()
        {
            isChilled = true;
            isFrozen = false;
            heatLevel = 0.2f;
            if (dishRenderer != null)
            {
                dishRenderer.color = new Color(0.85f, 0.92f, 1f, 1f); // Tono frío / refrigerado
            }
            motionAnimator?.SetupSteam(false);
        }

        public void FreezeDish()
        {
            isChilled = false;
            isFrozen = true;
            heatLevel = 0.0f;
            if (dishRenderer != null)
            {
                dishRenderer.color = new Color(0.72f, 0.88f, 1.0f, 1f); // Tono escarchado criogénico
            }
            motionAnimator?.SetupSteam(false);
        }

        public void ReheatDish()
        {
            isChilled = false;
            isFrozen = false;
            heatLevel = 1.0f;
            if (dishRenderer != null)
            {
                dishRenderer.color = Color.white; // Color vibrante restaurado
            }

            bool isHotDish = recipeData != null && (
                recipeData.category == RecipeCategory.PlatoPrincipal ||
                recipeData.category == RecipeCategory.Acompanamiento ||
                recipeData.recipeID.Contains("cazuela") ||
                recipeData.recipeID.Contains("ramen") ||
                recipeData.recipeID.Contains("asado") ||
                recipeData.recipeID.Contains("pizza") ||
                recipeData.recipeID.Contains("completo") ||
                recipeData.recipeID.Contains("pastel") ||
                recipeData.recipeID.Contains("steak") ||
                recipeData.recipeID.Contains("roscas") ||
                recipeData.recipeID.Contains("burger")
            );

            motionAnimator?.SetupSteam(isHotDish);
            TriggerSpawnBounce(1.3f, 0.35f);
        }
    }
}
