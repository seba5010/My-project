using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.Restaurant
{
    public class DeliveryCounter : GridObject, IInteractable
    {
        public static DeliveryCounter Instance { get; private set; }

        public string InteractionPrompt => readyDishes.Count > 0 ? $"Mostrador de Entrega ({readyDishes.Count}/{GetEffectiveCapacity()}) - Toca para Guardar en Frío" : $"Mostrador de Entrega ({readyDishes.Count}/{GetEffectiveCapacity()})";
        public bool CanInteract => true;
        public void Interact()
        {
            var actor = KitchenActor.DefaultActor;
            if (actor != null && actor.CarriedDish != null)
            {
                if (!actor.RequestDeposit(this)) UI.FloatingTextManager.Instance?.ShowWarning("Mesón lleno, personaje ocupado o sin acceso", transform.position + Vector3.up);
                return;
            }
            if (readyDishes.Count > 0)
            {
                if (UI.PreservationUI.Instance != null)
                {
                    UI.PreservationUI.Instance.OpenTab(UI.PreservationTab.Congelador);
                }
            }
            else
            {
                UI.FloatingTextManager.Instance?.Show("Mostrador despejado y limpio.", transform.position + Vector3.up * 0.8f, Color.white);
            }
        }

        public bool StoreAllUnclaimedDishesInColdStorage(bool asFrozen = false)
        {
            if (readyDishes.Count == 0 || Managers.PreservationManager.Instance == null) return false;

            var dishesToStore = new List<DishInstance>(readyDishes);
            int count = 0;
            foreach (var d in dishesToStore)
            {
                if (d != null && !d.isReserved)
                {
                    if (Managers.PreservationManager.Instance.StorePreparedDish(d, asFrozen))
                    {
                        count++;
                    }
                }
            }
            RealignDishes();
            return count > 0;
        }

        /// <summary>
        /// Conserva los platos ya cocinados de una receta cuyo comensal abandonó
        /// la mesa. Los platos reservados por un ayudante se dejan intactos: ese
        /// flujo los conserva al detectar que la orden dejó de ser válida.
        /// </summary>
        public int StoreUnclaimedDishesForRecipe(RecipeSO recipe, bool asFrozen = false)
        {
            if (recipe == null || readyDishes.Count == 0 || Managers.PreservationManager.Instance == null)
                return 0;

            var dishesToStore = new List<DishInstance>();
            foreach (DishInstance dish in readyDishes)
            {
                if (dish == null || dish.isReserved || dish.recipeData == null) continue;
                if (dish.recipeData.recipeID == recipe.recipeID) dishesToStore.Add(dish);
            }

            int stored = 0;
            foreach (DishInstance dish in dishesToStore)
            {
                if (Managers.PreservationManager.Instance.StorePreparedDish(dish, asFrozen)) stored++;
            }
            if (stored > 0) RealignDishes();
            return stored;
        }

        [Header("Counter Settings")]
        [Range(1, 3)]
        public int counterLevel = 2; // Level 1 = 2, Level 2 = 4, Level 3 = 6
        public int maxCapacity = 4;
        public List<Transform> dishSlots = new List<Transform>();

        [Header("Dishes on Counter")]
        public List<DishInstance> readyDishes = new List<DishInstance>();

        private void Awake()
        {
            if (Instance == null || Instance.gameObject == null || !Instance.gameObject.activeInHierarchy)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            if (Save.SaveManager.Instance != null && Save.SaveManager.Instance.CurrentSave != null)
            {
                RestoreFromSave(Save.SaveManager.Instance.CurrentSave);
            }
        }

        public void PopulateSaveData(Save.SaveData data)
        {
            if (data == null) return;
            if (data.deliveryCounterDishes == null)
            {
                data.deliveryCounterDishes = new List<Save.ReadyDishSaveEntry>();
            }
            data.deliveryCounterDishes.Clear();

            for (int i = 0; i < readyDishes.Count; i++)
            {
                var d = readyDishes[i];
                if (d != null && d.recipeData != null)
                {
                    data.deliveryCounterDishes.Add(new Save.ReadyDishSaveEntry
                    {
                        recipeID = d.recipeData.recipeID,
                        appliedDressingID = d.appliedDressing != null ? d.appliedDressing.ingredientID : "",
                        dressingTipBonus = d.dressingTipBonus,
                        heatLevel = d.heatLevel,
                        kitchenMasteryCredited = d.kitchenMasteryCredited,
                        slotIndex = i
                    });
                }
            }

            if (WorkerManager.Instance != null && WorkerManager.Instance.activeWorkers != null)
            {
                foreach (var w in WorkerManager.Instance.activeWorkers)
                {
                    if (w != null && w.carryingDish != null && w.carryingDish.recipeData != null)
                    {
                        data.deliveryCounterDishes.Add(new Save.ReadyDishSaveEntry
                        {
                            recipeID = w.carryingDish.recipeData.recipeID,
                            appliedDressingID = w.carryingDish.appliedDressing != null ? w.carryingDish.appliedDressing.ingredientID : "",
                            dressingTipBonus = w.carryingDish.dressingTipBonus,
                            heatLevel = w.carryingDish.heatLevel,
                            kitchenMasteryCredited = w.carryingDish.kitchenMasteryCredited,
                            slotIndex = data.deliveryCounterDishes.Count
                        });
                    }
                }
            }
        }

        private bool restoredFromSave;
        public void RestoreFromSave(Save.SaveData data)
        {
            if (data == null || restoredFromSave) return;
            restoredFromSave = true;
            var restored = new List<Save.ReadyDishSaveEntry>();
            if (data.deliveryCounterDishes != null) restored.AddRange(data.deliveryCounterDishes);
            if (data.kitchenCarriedDishes != null) restored.AddRange(data.kitchenCarriedDishes);
            foreach (var entry in restored)
            {
                if (entry == null || string.IsNullOrEmpty(entry.recipeID)) continue;
                RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{entry.recipeID}");
                if (recipe != null)
                {
                    GameObject dishGO = new GameObject($"Dish_{recipe.recipeName}");
                    dishGO.transform.position = transform.position + new Vector3(0f, 0.3f, 0f);
                    var newDish = dishGO.AddComponent<DishInstance>();
                    newDish.Setup(recipe);
                    newDish.kitchenMasteryCredited = entry.kitchenMasteryCredited;
                    if (!string.IsNullOrEmpty(entry.appliedDressingID))
                    {
                        IngredientSO dressing = Resources.Load<IngredientSO>($"Ingredients/{entry.appliedDressingID}");
                        if (dressing != null) newDish.ApplyDressing(dressing);
                    }
                    newDish.heatLevel = entry.heatLevel;
                    if (entry.heatLevel <= 0.05f) newDish.FreezeDish();
                    else if (entry.heatLevel <= 0.35f) newDish.ChillDish();
                    else newDish.ReheatDish();

                    if (!AddDish(newDish)) ForceAddOverflowDish(newDish);
                }
            }
            data.kitchenCarriedDishes?.Clear();
            Save.SaveManager.Instance?.MarkDirty();
        }

        public int GetEffectiveCapacity()
        {
            switch (counterLevel)
            {
                case 1: return 2;
                case 2: return 4;
                case 3: return 6;
                default: return Mathf.Max(2, maxCapacity);
            }
        }

        private readonly HashSet<KitchenActor> kitchenSlots = new HashSet<KitchenActor>();
        public bool HasKitchenReservations => kitchenSlots.Count > 0;
        public bool HasSpace() => readyDishes.Count + kitchenSlots.Count < GetEffectiveCapacity();
        public bool TryReserveKitchenSlot(KitchenActor actor)
        {
            kitchenSlots.RemoveWhere(a => a == null || !a.isActiveAndEnabled);
            if (actor == null) return false;
            if (kitchenSlots.Contains(actor)) return true;
            if (!HasSpace()) return false;
            kitchenSlots.Add(actor); return true;
        }
        public void ReleaseKitchenSlot(KitchenActor actor) => kitchenSlots.Remove(actor);
        public bool DepositKitchenDish(KitchenActor actor, DishInstance dish)
        {
            if (dish == null || !kitchenSlots.Contains(actor)) return false;
            kitchenSlots.Remove(actor);
            if (!AddDish(dish)) return false;
            RecipeManager.Instance?.RecordKitchenBatch(dish);
            return true;
        }

        public bool AddDish(DishInstance dish)
        {
            if (!HasSpace() || dish == null || readyDishes.Contains(dish)) return false;

            readyDishes.Add(dish);
            RealignDishes();

            GameEvents.TriggerDishReady(dish);
            return true;
        }

        public void ForceAddOverflowDish(DishInstance dish)
        {
            if (dish == null || readyDishes.Contains(dish)) return;
            readyDishes.Add(dish);
            RealignDishes();
            GameEvents.TriggerDishReady(dish);
            Debug.LogWarning($"[DeliveryCounter] Plato {dish.recipeData?.recipeName} añadido en búfer de desborde seguro del mostrador.");
        }

        public DishInstance FindMatchingDish(RecipeSO recipe)
        {
            if (recipe == null || readyDishes.Count == 0) return null;

            for (int i = 0; i < readyDishes.Count; i++)
            {
                if (readyDishes[i] != null && !readyDishes[i].isReserved && readyDishes[i].IsSafeToServe() &&
                    readyDishes[i].recipeData != null && readyDishes[i].recipeData.recipeID == recipe.recipeID)
                {
                    return readyDishes[i];
                }
            }
            return null;
        }

        public DishInstance TakeSpecificDish(DishInstance targetDish)
        {
            if (targetDish == null || !readyDishes.Contains(targetDish)) return null;

            targetDish.isReserved = false;
            readyDishes.Remove(targetDish);
            RealignDishes();
            return targetDish;
        }

        public DishInstance TakeNextDish()
        {
            if (readyDishes.Count == 0) return null;

            for (int i = 0; i < readyDishes.Count; i++)
            {
                if (readyDishes[i] != null && !readyDishes[i].isReserved && readyDishes[i].IsSafeToServe())
                {
                    DishInstance dish = readyDishes[i];
                    readyDishes.RemoveAt(i);
                    RealignDishes();
                    return dish;
                }
            }
            return null;
        }

        private void RealignDishes()
        {
            SpriteRenderer counterSR = GetComponent<SpriteRenderer>();
            int baseOrder = counterSR != null ? counterSR.sortingOrder : 10;
            int count = readyDishes.Count;
            int effectiveCap = GetEffectiveCapacity();

            for (int i = 0; i < count; i++)
            {
                if (readyDishes[i] == null) continue;

                Vector3 targetLocalPos;
                int sortingOffset = 2;

                if (dishSlots != null && i < dishSlots.Count && dishSlots[i] != null)
                {
                    readyDishes[i].transform.SetParent(dishSlots[i]);
                    targetLocalPos = Vector3.zero;
                }
                else
                {
                    readyDishes[i].transform.SetParent(transform);
                    if (effectiveCap >= 6 && count > 4)
                    {
                        // 2 Staggered rows for 5-6 dishes: back row staggered in X between front plates
                        int row = i % 2; // 0 = front, 1 = back
                        int col = i / 2; // 0, 1, 2
                        float x = (row == 0) ? (col - 1f) * 0.70f : (col - 0.5f) * 0.70f;
                        float y = row == 0 ? 0.12f : 0.32f;
                        targetLocalPos = new Vector3(x, y, 0f);
                        sortingOffset = row == 0 ? 3 : 1;
                    }
                    else
                    {
                        // Wide spacing that prevents overlap (each dish is 0.55f wide)
                        float step = effectiveCap <= 2 ? 0.90f : 0.60f;
                        float startX = -((count - 1) * step) * 0.5f;
                        targetLocalPos = new Vector3(startX + i * step, 0.20f, 0f);
                        sortingOffset = 2;
                    }
                }

                readyDishes[i].transform.localPosition = targetLocalPos;
                readyDishes[i].RefreshPresentationScale();
                readyDishes[i].SetMotionState(FoodMotionState.IdleFloating);
                readyDishes[i].motionAnimator?.RecalibrateOrigin(targetLocalPos);

                SpriteRenderer dishSR = readyDishes[i].dishRenderer != null ? readyDishes[i].dishRenderer : readyDishes[i].GetComponent<SpriteRenderer>();
                if (dishSR != null)
                {
                    dishSR.sortingOrder = baseOrder + sortingOffset;
                }
                var childRenderers = readyDishes[i].GetComponentsInChildren<SpriteRenderer>();
                foreach (var cr in childRenderers)
                {
                    if (cr != dishSR) cr.sortingOrder = baseOrder + sortingOffset + 1;
                }
            }
        }
    }
}


