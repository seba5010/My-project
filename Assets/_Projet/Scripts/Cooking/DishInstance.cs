using System;
using UnityEngine;
using VillaDelChef.Save;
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
        public PreparedDishState preservationState = PreparedDishState.Fresh;
        public long stateChangedTimestampSeconds;
        public int reheatCount;

        [Header("Visuals & Animation")]
        public SpriteRenderer dishRenderer;
        public FoodMotionAnimator motionAnimator;
        private const float ServingWorldSize = 0.55f;
        private bool _hasCustomSurfaceFit;
        private Vector2 _customSurfaceFitBox;

        public void SetCustomSurfaceFit(Vector2 maxWorldSize)
        {
            if (maxWorldSize.x > 0f && maxWorldSize.y > 0f)
            {
                _hasCustomSurfaceFit = true;
                _customSurfaceFitBox = maxWorldSize;
                RefreshPresentationScale();
            }
        }

        public void ClearCustomSurfaceFit()
        {
            _hasCustomSurfaceFit = false;
            _customSurfaceFitBox = Vector2.zero;
            RefreshPresentationScale();
        }

        // Sprite import density varies by family. A serving retains its size on counters, trays and tables.
        public void RefreshPresentationScale()
        {
            if (dishRenderer == null || dishRenderer.sprite == null) return;
            Vector3 localScale = _hasCustomSurfaceFit
                ? FitLocalScale(dishRenderer.sprite, transform.parent, _customSurfaceFitBox)
                : ServingLocalScale(dishRenderer.sprite, transform.parent);
            transform.localScale = localScale;
            motionAnimator?.SetBaseTransform(transform.localPosition, localScale);
        }

        public static Vector3 FitLocalScale(Sprite sprite, Transform parent, Vector2 maxWorldSize)
        {
            if (sprite == null) return Vector3.one;
            Vector2 size = sprite.bounds.size;
            if (size.x <= 0.0001f || size.y <= 0.0001f) return Vector3.one;
            float scale = Mathf.Min(maxWorldSize.x / size.x, maxWorldSize.y / size.y);
            Vector3 parentScale = parent != null ? parent.lossyScale : Vector3.one;
            return new Vector3(
                scale / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
                scale / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)),
                1f);
        }

        public static Vector3 ServingLocalScale(Sprite sprite, Transform parent, float worldSize = ServingWorldSize)
        {
            if (sprite == null) return Vector3.one;
            Vector2 size = sprite.bounds.size;
            float nativeSize = Mathf.Max(size.x, size.y);
            if (nativeSize <= 0f) return Vector3.one;
            float scale = worldSize / nativeSize;
            Vector3 parentScale = parent != null ? parent.lossyScale : Vector3.one;
            return new Vector3(scale / Mathf.Max(0.001f, Mathf.Abs(parentScale.x)),
                scale / Mathf.Max(0.001f, Mathf.Abs(parentScale.y)), 1f);
        }

        private void OnTransformParentChanged() => RefreshPresentationScale();

        public void Setup(RecipeSO recipe, object customer = null, object table = null)
        {
            this.recipeData = recipe;
            this.targetCustomer = customer;
            this.targetTable = table;
            MarkFresh();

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

                RefreshPresentationScale();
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
            preservationState = PreparedDishState.Chilled;
            stateChangedTimestampSeconds = UtcNowSeconds();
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
            preservationState = PreparedDishState.Frozen;
            stateChangedTimestampSeconds = UtcNowSeconds();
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
            preservationState = PreparedDishState.Reheated;
            stateChangedTimestampSeconds = UtcNowSeconds();
            reheatCount++;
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

        public void BeginThaw()
        {
            isChilled = false;
            isFrozen = false;
            heatLevel = 0.05f;
            preservationState = PreparedDishState.Thawing;
            stateChangedTimestampSeconds = UtcNowSeconds();
            motionAnimator?.SetupSteam(false);
        }

        public void MarkExpired()
        {
            preservationState = PreparedDishState.Expired;
            heatLevel = 0f;
            isChilled = false;
            isFrozen = false;
            motionAnimator?.SetupSteam(false);
        }

        public bool IsSafeToServe(long nowUtcSeconds = 0)
        {
            long now = nowUtcSeconds > 0 ? nowUtcSeconds : UtcNowSeconds();
            if (stateChangedTimestampSeconds <= 0) stateChangedTimestampSeconds = now;
            long age = Math.Max(0, now - stateChangedTimestampSeconds);
            if (preservationState == PreparedDishState.Fresh)
                return age < Managers.PreservationManager.FreshServingWindowSeconds;
            if (preservationState == PreparedDishState.Reheated)
                return reheatCount <= Managers.PreservationManager.MaxReheatCount &&
                       age < Managers.PreservationManager.ReheatedServingWindowSeconds;
            return false;
        }

        public bool CanBeStored(long nowUtcSeconds = 0)
        {
            return IsSafeToServe(nowUtcSeconds) && reheatCount < Managers.PreservationManager.MaxReheatCount;
        }

        private void MarkFresh()
        {
            isChilled = false;
            isFrozen = false;
            heatLevel = 1f;
            preservationState = PreparedDishState.Fresh;
            stateChangedTimestampSeconds = UtcNowSeconds();
            reheatCount = 0;
        }

        private static long UtcNowSeconds() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

#if UNITY_6000_6_OR_NEWER
        public new string GetEntityId() => gameObject.GetEntityId().ToString();
#else
        public string GetEntityId() => gameObject.GetInstanceID().ToString();
#endif
    }
}

