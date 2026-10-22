using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Interaction;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Crafting
{
    public enum CraftingState
    {
        Idle,
        Crafting,
        ReadyToCollect,
        Burnt
    }

    public class CraftingStation : GridObject, IInteractable
    {
        public string InteractionPrompt => (currentState == CraftingState.ReadyToCollect) 
            ? "Recoger Producto" 
            : (currentState == CraftingState.Crafting ? "Ver Elaboración" : "Elaborar Insumo");

        public bool CanInteract => true;
        public void Interact() => OnInteract();

        [Header("Station Configuration")]
        public CraftingStationType stationType = CraftingStationType.Molino;
        public string stationName = "Estación de Crafting";

        [Header("Runtime State")]
        public CraftingState currentState = CraftingState.Idle;
        public CraftingRecipeSO currentRecipe;
        public float currentCraftTimer = 0f;
        public float totalCraftTime = 0f;
        public float readyElapsed;
        public float savedGraceSeconds;
        public float GraceSeconds=>savedGraceSeconds>0?savedGraceSeconds:VillaDelChef.Cooking.CookingRules.GracePeriod(totalCraftTime,currentRecipe!=null?currentRecipe.collectionGraceSeconds:0);
        public bool CanSpoil=>currentRecipe!=null&&currentRecipe.canSpoilOnStation;
        public long craftStartTimestampUTC = 0;
        public long craftFinishTimestampUTC = 0;

        [Header("Visual Feedback")]
        public SpriteRenderer stationRenderer;
        public SpriteRenderer readyIndicator;
        public GameObject activeFX;
        public Transform outputSpawnPoint;

        private void Awake()
        {
            CalibrateCollider();
            VillaDelChef.Cooking.ApplianceWorkstation.Ensure(this);
        }

        private void Start()
        {
            CalibrateCollider();
            if (CraftingManager.Instance != null)
            {
                CraftingManager.Instance.RegisterStation(this);
            }
            UpdateVisuals();
        }

        public void CalibrateCollider()
        {
            var box = GetComponent<BoxCollider2D>();
            if (box != null && !box.isTrigger)
            {
                float w = CurrentSizeX > 1 ? 1.5f : 0.8f;
                box.size = new Vector2(w, 0.8f);
                box.offset = new Vector2(0f, -0.3f);
            }
        }

        public void TickCrafting(float deltaSeconds, long nowUtc)
        {
            if(currentState==CraftingState.ReadyToCollect&&CanSpoil)
            {
                readyElapsed+=Mathf.Max(0,deltaSeconds);
                if(readyElapsed>=GraceSeconds){currentState=CraftingState.Burnt;UpdateVisuals();CraftingManager.Instance?.SaveToCurrentSave();}
                return;
            }
            if (currentState == CraftingState.Crafting)
            {
                if (craftFinishTimestampUTC > 0 && nowUtc >= craftFinishTimestampUTC)
                {
                    OnCraftFinished();
                }
                else
                {
                    currentCraftTimer += deltaSeconds;
                    if (currentCraftTimer >= totalCraftTime)
                    {
                        OnCraftFinished();
                    }
                }
            }
        }

        public void OnInteract()
        {
            VillaDelChef.Cooking.ApplianceWorkstation.Ensure(this).Interact();
        }

        public bool StartCrafting(CraftingRecipeSO recipe)=>VillaDelChef.Cooking.ApplianceWorkstation.Ensure(this).RequestStart(VillaDelChef.Cooking.ApplianceWorkstation.FromCraft(recipe));
        internal bool StartCraftingImmediate(CraftingRecipeSO recipe)
        {
            if (currentState != CraftingState.Idle || recipe == null || !recipe.availableInRecipeBook) return false;

            if(!VillaDelChef.Cooking.KitchenEquipment.Check(recipe.requiredToolIDs,VillaDelChef.Cooking.ProductionProfiles.ForCraft(stationType),out _))return false;

            // R13: Validar contratos completos de la receta antes de cualquier mutación de estado
            if (string.IsNullOrEmpty(recipe.craftID))
            {
                Debug.LogWarning($"[CraftingStation] Receta rechazada: craftID nulo o vacío.");
                return false;
            }

            if (recipe.requiredStation != stationType)
            {
                Debug.LogWarning($"[CraftingStation] Receta {recipe.craftID} incompatible con estación {stationType} (requiere {recipe.requiredStation}).");
                return false;
            }

            if (!VillaDelChef.Cooking.ProductionRecipeValidation.Valid(recipe))
            {
                Debug.LogWarning($"[CraftingStation] Receta {recipe.craftID} inválida: resultado nulo o cantidad <= 0 ({recipe.resultAmount}).");
                return false;
            }

            if (recipe.craftTimeSeconds < 0f)
            {
                Debug.LogWarning($"[CraftingStation] Receta {recipe.craftID} inválida: tiempo negativo ({recipe.craftTimeSeconds}).");
                return false;
            }

            if (recipe.requiredIngredients == null || recipe.requiredIngredients.Count == 0)
            {
                Debug.LogWarning($"[CraftingStation] Receta {recipe.craftID} inválida: sin ingredientes requeridos.");
                return false;
            }

            for (int i = 0; i < recipe.requiredIngredients.Count; i++)
            {
                var req = recipe.requiredIngredients[i];
                if (req == null || req.ingredient == null || req.amount <= 0)
                {
                    Debug.LogWarning($"[CraftingStation] Receta {recipe.craftID} inválida: ingrediente requerido nulo o cantidad <= 0 en índice {i}.");
                    return false;
                }
            }

            if (ProgressionManager.Instance != null && ProgressionManager.Instance.CurrentLevel < recipe.requiredPlayerLevel)
            {
                Debug.LogWarning($"[CraftingStation] Nivel insuficiente para {recipe.recipeName} (requiere nivel {recipe.requiredPlayerLevel}, actual: {ProgressionManager.Instance.CurrentLevel}).");
                return false;
            }

            if (InventoryManager.Instance != null && !InventoryManager.Instance.HasIngredients(recipe.requiredIngredients))
            {
                Debug.LogWarning($"[CraftingStation] No tienes los ingredientes requeridos para {recipe.recipeName}.");
                return false;
            }

            // Consume ingredients
            if (InventoryManager.Instance == null || !InventoryManager.Instance.ConsumeIngredients(recipe.requiredIngredients)) return false;

            currentRecipe = recipe;
            totalCraftTime = VillaDelChef.Cooking.CookingRules.EffectiveCookTime(recipe.craftTimeSeconds,RecipeManager.Instance!=null?RecipeManager.Instance.GetMasteryStars("craft:"+recipe.craftID):0);
            currentCraftTimer = 0f;readyElapsed=0;savedGraceSeconds=0;
            currentState = CraftingState.Crafting;

            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            craftStartTimestampUTC = now;
            craftFinishTimestampUTC = now + (long)Mathf.Ceil(totalCraftTime);

            GameEvents.TriggerCraftStarted(this, recipe);
            UpdateVisuals();
            CraftingManager.Instance?.SaveToCurrentSave();
            Debug.Log($"[CraftingStation] Iniciada elaboración de {recipe.recipeName} ({recipe.craftTimeSeconds}s).");
            return true;
        }

        public void OnCraftFinished()
        {
            readyElapsed=Mathf.Max(0,System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()-craftFinishTimestampUTC);
            currentState = CraftingState.ReadyToCollect;
            currentCraftTimer = totalCraftTime;

            if (currentRecipe != null)
            {
                GameEvents.TriggerCraftCompleted(this, currentRecipe);
            }

            UpdateVisuals();
            CraftingManager.Instance?.SaveToCurrentSave();
            Debug.Log($"[CraftingStation] ¡{currentRecipe?.recipeName} completado! Listo para recolectar.");
        }

        public bool CollectCraftedItem()=>VillaDelChef.Cooking.KitchenActor.DefaultActor!=null && VillaDelChef.Cooking.KitchenActor.DefaultActor.RequestApplianceCollect(VillaDelChef.Cooking.ApplianceWorkstation.Ensure(this));
        internal bool CollectCraftedItemImmediate()
        {
            if (currentState != CraftingState.ReadyToCollect || currentRecipe == null || currentRecipe.outputKind!=CraftOutputKind.Ingredient || InventoryManager.Instance==null) return false;

            // F09: Guardar variables locales y resetear estado a Idle PRIMERO,
            // antes de que cualquier listener o guardado síncrono pueda duplicar la recolección
            CraftingRecipeSO recipe = currentRecipe;
            int amount = recipe.resultAmount;
            string recipeName = recipe.recipeName;
            int xp = recipe.experienceReward;
            IngredientSO result = recipe.resultIngredient;
            string craftId = recipe.craftID;

            currentRecipe = null;
            currentState = CraftingState.Idle;
            currentCraftTimer = 0f;
            totalCraftTime = 0f;
            craftStartTimestampUTC = 0;
            craftFinishTimestampUTC = 0;
            UpdateVisuals();

            if (InventoryManager.Instance != null && result != null)
            {
                InventoryManager.Instance.AddItem(result.ingredientID, amount);
            }

            if (ProgressionManager.Instance != null && xp > 0)
            {
                ProgressionManager.Instance.AddExperience(xp);
            }

            GameEvents.TriggerCraftCollected(this, recipe, amount);
            GameEvents.TriggerQuestProgressMade(QuestType.CraftItems, craftId, amount);

            VillaDelChef.UI.FloatingTextManager.Instance?.ShowSuccess($"+{amount} {recipeName}", transform.position + Vector3.up * 0.8f);
            if (xp > 0)
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.ShowXP(xp, transform.position + Vector3.up * 1.1f);
            }

            Debug.Log($"[CraftingStation] Recolectado {amount}x {recipeName}. Recompensa: +{xp} XP");
            CraftingManager.Instance?.SaveToCurrentSave();
            return true;
        }

        internal VillaDelChef.Cooking.DishInstance TakeCraftedDishImmediate()
        {
            var r=currentRecipe;
            if(currentState!=CraftingState.ReadyToCollect||r==null||r.outputKind!=CraftOutputKind.PreparedDish||r.resultDish==null)return null;
            currentRecipe=null;currentState=CraftingState.Idle;currentCraftTimer=totalCraftTime=0;craftStartTimestampUTC=craftFinishTimestampUTC=0;UpdateVisuals();
            var go=new GameObject("CraftedDish_"+r.craftID);go.transform.position=transform.position+Vector3.up*0.4f;var dish=go.AddComponent<VillaDelChef.Cooking.DishInstance>();dish.Setup(r.resultDish);
            if(r.experienceReward>0)ProgressionManager.Instance?.AddExperience(r.experienceReward);
            GameEvents.TriggerCraftCollected(this,r,1);GameEvents.TriggerQuestProgressMade(QuestType.CraftItems,r.craftID,1);CraftingManager.Instance?.SaveToCurrentSave();return dish;
        }

        internal bool DiscardBurnt()
        {
            if(currentState!=CraftingState.Burnt)return false;
            currentRecipe=null;currentState=CraftingState.Idle;currentCraftTimer=totalCraftTime=readyElapsed=savedGraceSeconds=0;craftStartTimestampUTC=craftFinishTimestampUTC=0;
            var save=Save.SaveManager.Instance?.CurrentSave;if(save!=null)save.kitchenWasteCount++;
            UpdateVisuals();CraftingManager.Instance?.SaveToCurrentSave();return true;
        }
        public void SpeedUpInstantly()
        {
            if (currentState == CraftingState.Crafting)
            {
                currentCraftTimer = totalCraftTime;
                craftFinishTimestampUTC = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                OnCraftFinished();
            }
        }

        public float GetProgress()
        {
            if (totalCraftTime <= 0f) return 0f;
            return Mathf.Clamp01(currentCraftTimer / totalCraftTime);
        }

        public float GetRemainingSeconds()
        {
            return Mathf.Max(0f, totalCraftTime - currentCraftTimer);
        }

        public void UpdateVisuals()
        {
            if (readyIndicator != null)
            {
                bool isReady = (currentState == CraftingState.ReadyToCollect);
                readyIndicator.gameObject.SetActive(isReady);
                if (isReady && currentRecipe != null && currentRecipe.icon != null)
                {
                    readyIndicator.sprite = currentRecipe.icon;
                }
            }

            if (activeFX != null)
            {
                activeFX.SetActive(currentState == CraftingState.Crafting);
            }
        }

        private void OnMouseDown()
        {
            if(VillaDelChef.PlayerInput.TouchInputManager.Instance!=null)return;
            if (UnityEngine.EventSystems.EventSystem.current == null || !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                OnInteract();
            }
        }

        protected override void OnDestroy()
        {
            if (CraftingManager.Instance != null)
            {
                CraftingManager.Instance.UnregisterStation(this);
            }
            base.OnDestroy();
        }
    }
}

