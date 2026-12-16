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
        private readonly List<string> _occupiedTraySockets = new List<string>();
        private static Sprite _cachedBandejaDespacho;
        private static Sprite _cachedPlatoLoza;
        private const string TrayVisualsRootName = "ServingVisuals";
        private const string TrayBannerName = "BandejaDespacho";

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
            EnsureCanonicalTrayVisual();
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
            targetDish.ClearCustomSurfaceFit();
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
                    dish.ClearCustomSurfaceFit();
                    readyDishes.RemoveAt(i);
                    RealignDishes();
                    return dish;
                }
            }
            return null;
        }

        private void RealignDishes()
        {
            FurnitureSocketHost socketHost = GetComponent<FurnitureSocketHost>();
            if (socketHost != null)
            {
                RealignDishesWithSockets(socketHost);
                return;
            }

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
            EnsureTrayVisuals(null, null);
        }

        public void EnsureCanonicalTrayVisual()
        {
            FurnitureSocketHost socketHost = GetComponent<FurnitureSocketHost>();
            EnsureTrayVisuals(socketHost, null);
        }

        private void EnsureTrayVisuals(FurnitureSocketHost socketHost, HashSet<string> occupiedSocketIds)
        {
            bool hasVisual = KitchenSurfaceAnchor.TryResolveHostVisual(
                transform,
                allowPresentationRefresh: false,
                out Bounds visualBounds,
                out _,
                out int hostSortLayerID);

            Vector3 visualCenter = hasVisual ? visualBounds.center : transform.position;
            float scaleX = (hasVisual && visualBounds.size.x > 0.05f) ? (visualBounds.size.x / 1.5f) : 1f;
            float scaleY = (hasVisual && visualBounds.size.y > 0.05f) ? (visualBounds.size.y / 1.0f) : 1f;

            Transform visualsRoot = transform.Find(TrayVisualsRootName);
            if (visualsRoot == null)
            {
                GameObject rootGO = new GameObject(TrayVisualsRootName);
                visualsRoot = rootGO.transform;
                visualsRoot.SetParent(transform, false);
                visualsRoot.localPosition = Vector3.zero;
                visualsRoot.localRotation = Quaternion.identity;
                visualsRoot.localScale = Vector3.one;
            }

            if (_cachedBandejaDespacho == null)
                _cachedBandejaDespacho = Resources.Load<Sprite>("Furniture/Serving/bandeja_despacho");
            if (_cachedPlatoLoza == null)
                _cachedPlatoLoza = Resources.Load<Sprite>("Furniture/Serving/plato_loza");

            // Emplatado_V1.md: bandeja_despacho en (0, 0.140625) desde C, 1.3125 x 0.1875, sortingOrder = 8
            Vector3 trayWorldPos = new Vector3(visualCenter.x, visualCenter.y + 0.140625f * scaleY, transform.position.z);
            Vector3 trayLocalPos = visualsRoot.InverseTransformPoint(trayWorldPos);
            trayLocalPos.z = 0f;
            ConfigureCounterPiece(
                visualsRoot, TrayBannerName, _cachedBandejaDespacho,
                trayLocalPos,
                new Vector2(1.3125f * scaleX, 0.1875f * scaleY),
                hostSortLayerID, 8, active: true);

            // Bajoplato plato_loza en cada plaza ocupada de la bandeja (sortingOrder = 9, 0.28125 x 0.28125)
            string[] trayIds = { "bandeja_1", "bandeja_2", "bandeja_3" };
            float[] trayXs = { -0.4375f, 0f, 0.4375f };
            for (int i = 0; i < trayIds.Length; i++)
            {
                string id = trayIds[i];
                bool occupied = occupiedSocketIds != null && occupiedSocketIds.Contains(id);
                string plateName = $"PlatoLoza_{id}";

                Vector3 plateWorldPos;
                Transform sockT = socketHost != null ? socketHost.GetSocket(id) : null;
                if (sockT != null)
                {
                    plateWorldPos = sockT.position;
                }
                else
                {
                    plateWorldPos = new Vector3(visualCenter.x + trayXs[i] * scaleX, visualCenter.y + 0.140625f * scaleY, transform.position.z);
                }

                Vector3 plateLocalPos = visualsRoot.InverseTransformPoint(plateWorldPos);
                plateLocalPos.z = 0f;

                ConfigureCounterPiece(
                    visualsRoot, plateName, _cachedPlatoLoza,
                    plateLocalPos,
                    new Vector2(0.28125f * scaleX, 0.28125f * scaleY),
                    hostSortLayerID, 9, active: occupied);
            }
        }

        private static void ConfigureCounterPiece(
            Transform parent,
            string pieceName,
            Sprite sprite,
            Vector3 localPos,
            Vector2 desiredWorldSize,
            int sortingLayerID,
            int sortingOrder,
            bool active)
        {
            Transform child = parent.Find(pieceName);
            if (!active)
            {
                if (child != null) child.gameObject.SetActive(false);
                return;
            }

            GameObject go;
            if (child == null)
            {
                go = new GameObject(pieceName);
                child = go.transform;
                child.SetParent(parent, false);
            }
            else
            {
                go = child.gameObject;
            }

            go.SetActive(true);
            child.localPosition = localPos;
            child.localRotation = Quaternion.identity;

            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerID = sortingLayerID;
            sr.sortingOrder = sortingOrder;
            sr.enabled = (sprite != null);

            if (sprite != null)
            {
                Vector2 spriteSize = sprite.bounds.size;
                Vector3 parentLossy = parent.lossyScale;
                float px = Mathf.Max(0.001f, Mathf.Abs(parentLossy.x));
                float py = Mathf.Max(0.001f, Mathf.Abs(parentLossy.y));
                float sx = spriteSize.x > 0.0001f ? (desiredWorldSize.x / spriteSize.x) / px : 1f;
                float sy = spriteSize.y > 0.0001f ? (desiredWorldSize.y / spriteSize.y) / py : 1f;
                child.localScale = new Vector3(sx, sy, 1f);
            }
            else
            {
                child.localScale = Vector3.one;
            }
        }

        private void RealignDishesWithSockets(FurnitureSocketHost socketHost)
        {
            socketHost.EnsureSockets(allowPresentationRefresh: true);

            for (int s = 0; s < _occupiedTraySockets.Count; s++)
            {
                socketHost.Release(_occupiedTraySockets[s]);
            }
            _occupiedTraySockets.Clear();

            var occupiedSet = new HashSet<string>(System.StringComparer.Ordinal);
            socketHost.TryGetHostVisualSorting(out _, out int hostSortLayerID);
            int count = readyDishes.Count;
            int effectiveCap = GetEffectiveCapacity();

            for (int i = 0; i < count; i++)
            {
                DishInstance dish = readyDishes[i];
                if (dish == null) continue;

                Vector3 targetLocalPos;
                int targetOrder = 10;
                bool placedOnTraySocket = false;

                Transform traySocket = socketHost.GetFreeSocket(SocketKind.Bandeja);
                if (traySocket != null &&
                    socketHost.TryGetSocketId(traySocket, out string socketId) &&
                    socketHost.Occupy(socketId, dish.gameObject))
                {
                    _occupiedTraySockets.Add(socketId);
                    occupiedSet.Add(socketId);
                    dish.transform.SetParent(traySocket, false);
                    targetLocalPos = new Vector3(0f, 0.0140625f, 0f);
                    targetOrder = 10;
                    placedOnTraySocket = true;
                }
                else if (dishSlots != null && i < dishSlots.Count && dishSlots[i] != null)
                {
                    dish.transform.SetParent(dishSlots[i], false);
                    targetLocalPos = Vector3.zero;
                    targetOrder = 10;
                }
                else
                {
                    dish.transform.SetParent(transform, false);
                    if (effectiveCap >= 6 && count > 4)
                    {
                        int row = i % 2; // 0 = front, 1 = back
                        int col = i / 2;
                        float x = (row == 0) ? (col - 1f) * 0.70f : (col - 0.5f) * 0.70f;
                        float y = row == 0 ? 0.12f : 0.32f;
                        targetLocalPos = new Vector3(x, y, 0f);
                        targetOrder = row == 0 ? 10 : 9;
                    }
                    else
                    {
                        float step = effectiveCap <= 2 ? 0.90f : 0.60f;
                        float startX = -((count - 1) * step) * 0.5f;
                        targetLocalPos = new Vector3(startX + i * step, 0.20f, 0f);
                        targetOrder = 10;
                    }
                }

                dish.transform.localPosition = targetLocalPos;
                if (placedOnTraySocket)
                {
                    dish.SetCustomSurfaceFit(new Vector2(0.23625f, 0.203125f));
                }
                else
                {
                    dish.RefreshPresentationScale();
                }
                dish.SetMotionState(FoodMotionState.IdleFloating);
                dish.motionAnimator?.RecalibrateOrigin(targetLocalPos);

                SpriteRenderer dishSR = dish.dishRenderer != null ? dish.dishRenderer : dish.GetComponent<SpriteRenderer>();
                if (dishSR != null)
                {
                    dishSR.sortingLayerID = hostSortLayerID;
                    dishSR.sortingOrder = targetOrder;
                }
                var childRenderers = dish.GetComponentsInChildren<SpriteRenderer>();
                foreach (var cr in childRenderers)
                {
                    if (cr != dishSR)
                    {
                        cr.sortingLayerID = hostSortLayerID;
                        cr.sortingOrder = targetOrder + 1;
                    }
                }
            }

            EnsureTrayVisuals(socketHost, occupiedSet);
        }
    }
}


