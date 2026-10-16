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

        [Header("Counter Settings")]
        [Range(1, 3)]
        public int counterLevel = 2; // Level 1 = 2, Level 2 = 4, Level 3 = 6
        public int maxCapacity = 4;
        public List<Transform> dishSlots = new List<Transform>();

        [Header("Dishes on Counter")]
        public List<DishInstance> readyDishes = new List<DishInstance>();

        private void Awake()
        {
            if (Instance == null || !Instance || Instance.gameObject == null || !Instance.gameObject.activeInHierarchy)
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
                            slotIndex = data.deliveryCounterDishes.Count
                        });
                    }
                }
            }
        }

        public void RestoreFromSave(Save.SaveData data)
        {
            if (data == null || data.deliveryCounterDishes == null || data.deliveryCounterDishes.Count == 0) return;

            foreach (var entry in data.deliveryCounterDishes)
            {
                if (entry == null || string.IsNullOrEmpty(entry.recipeID)) continue;
                RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{entry.recipeID}");
                if (recipe != null && HasSpace())
                {
                    GameObject dishGO = new GameObject($"Dish_{recipe.recipeName}");
                    dishGO.transform.position = transform.position + new Vector3(0f, 0.3f, 0f);
                    var newDish = dishGO.AddComponent<DishInstance>();
                    newDish.Setup(recipe);
                    if (!string.IsNullOrEmpty(entry.appliedDressingID))
                    {
                        IngredientSO dressing = Resources.Load<IngredientSO>($"Ingredients/{entry.appliedDressingID}");
                        if (dressing != null) newDish.ApplyDressing(dressing);
                    }
                    newDish.heatLevel = entry.heatLevel;
                    if (entry.heatLevel <= 0.05f) newDish.FreezeDish();
                    else if (entry.heatLevel <= 0.35f) newDish.ChillDish();
                    else newDish.ReheatDish();

                    if (HasSpace())
                    {
                        AddDish(newDish);
                    }
                    else
                    {
                        ForceAddOverflowDish(newDish);
                    }
                }
            }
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

        public bool HasSpace()
        {
            return readyDishes.Count < GetEffectiveCapacity();
        }

        public bool AddDish(DishInstance dish)
        {
            if (!HasSpace() || dish == null) return false;

            readyDishes.Add(dish);
            RealignDishes();

            GameEvents.TriggerDishReady(dish);
            return true;
        }

        public void ForceAddOverflowDish(DishInstance dish)
        {
            if (dish == null) return;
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
                if (readyDishes[i] != null && !readyDishes[i].isReserved && readyDishes[i].recipeData != null && readyDishes[i].recipeData.recipeID == recipe.recipeID)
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
                if (readyDishes[i] != null && !readyDishes[i].isReserved)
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
            for (int i = 0; i < readyDishes.Count; i++)
            {
                if (readyDishes[i] == null) continue;

                Vector3 targetLocalPos;
                if (dishSlots != null && i < dishSlots.Count && dishSlots[i] != null)
                {
                    readyDishes[i].transform.SetParent(dishSlots[i]);
                    targetLocalPos = Vector3.zero;
                }
                else
                {
                    readyDishes[i].transform.SetParent(transform);
                    targetLocalPos = new Vector3((i - (GetEffectiveCapacity() / 2f) + 0.5f) * 0.35f, 0.2f, 0f);
                }
                readyDishes[i].transform.localPosition = targetLocalPos;
                readyDishes[i].motionAnimator?.RecalibrateOrigin(targetLocalPos);
            }
        }
    }
}

