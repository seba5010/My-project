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

        public string InteractionPrompt => readyDishes.Count > 0 ? $"Mostrador de Entrega ({readyDishes.Count}/{GetEffectiveCapacity()}) - Opciones de frío" : $"Mostrador de Entrega ({readyDishes.Count}/{GetEffectiveCapacity()})";
        public bool CanInteract => true;
        public void Interact()
        {
            var actor = KitchenActor.DefaultActor;
            if (actor != null && actor.CarriedDish != null)
            {
                if (!actor.RequestDeposit(this))
                {
                    bool counterFull = !HasSpace();
                    if (counterFull && UI.PreservationUI.Instance != null && Managers.PreservationManager.Instance != null
                        && actor.CarriedDish != null && actor.CarriedDish.CanBeStored())
                        UI.PreservationUI.Instance.OpenTab(UI.PreservationTab.Congelador);
                    else if (UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null)
                        floatingTextManagerRef.ShowWarning(counterFull ? "Mesón lleno: guarda el plato en frío o libera espacio" : "Mesón lleno, personaje ocupado o sin acceso", transform.position + Vector3.up);
                }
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
                if (UI.FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.Show("Mostrador despejado y limpio.", transform.position + Vector3.up * 0.8f, Color.white);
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

            int stored = 0;
            foreach (DishInstance dish in GetSurplusDishes(recipe))
            {
                if (Managers.PreservationManager.Instance.StorePreparedDish(dish, asFrozen)) stored++;
            }
            if (stored > 0) RealignDishes();
            return stored;
        }

        private List<DishInstance> GetSurplusDishes(RecipeSO recipe)
        {
            // La mesa ya quitó la comanda vencida. Dejar un plato servible
            // por pedido pendiente, en el mismo orden que FindMatchingDish.
            int needed = CountPendingServings(recipe);
            var dishesToStore = new List<DishInstance>();
            foreach (DishInstance dish in readyDishes)
            {
                if (!CanServeRecipe(dish, recipe)) continue;
                if (needed > 0) needed--;
                else dishesToStore.Add(dish);
            }

            return dishesToStore;
        }

        private static bool CanServeRecipe(DishInstance dish, RecipeSO recipe) =>
            dish != null && dish.isCooked && !dish.isReserved && dish.recipeData != null &&
            dish.recipeData.recipeID == recipe.recipeID && dish.IsSafeToServe();

        public bool IsRecipeStillNeeded(RecipeSO recipe)
        {
            return recipe != null && CountPendingServings(recipe) > 0;
        }

        private static int CountPendingServings(RecipeSO recipe)
        {
            var build = BuildManager.Instance;
            int count = 0;
            if (build != null)
            {
                foreach (var furniture in build.activeFurniture)
                    if (furniture is Table table) CountAtTable(table);
            }
            else
            {
#if UNITY_6000_0_OR_NEWER
                foreach (var table in FindObjectsByType<Table>()) CountAtTable(table);
#else
                foreach (var table in FindObjectsOfType<Table>()) CountAtTable(table);
#endif
            }
            return count;

            void CountAtTable(Table table)
            {
                if (table == null || !table.isActiveAndEnabled) return;
                foreach (var order in table.pendingDinerOrders)
                {
                    // Las entregas en curso ya tienen su propio plato reservado.
                    if (order == null || order.isServed || order.isDeliveryReserved ||
                        order.customer == null || !order.customer.isActiveAndEnabled ||
                        order.customer.currentState != Customers.CustomerState.WaitingForFood) continue;
                    if (order.recipe != null && order.recipe.recipeID == recipe.recipeID) count++;
                }
            }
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

        public override void Setup(FurnitureSO data, Vector2Int pos, int rotation = 0)
        {
            base.Setup(data, pos, rotation);
            // El mostrador creado desde el catálogo no hereda los sockets de la escena.
            if (data == null || data.sockets == null || !data.sockets.Exists(s => s != null && s.kind == SocketKind.Bandeja))
                return;
            var host = GetComponent<FurnitureSocketHost>();
            if (host == null) host = gameObject.AddComponent<FurnitureSocketHost>();
            host.EnsureSockets();
            dishSlots.Clear();
            foreach (var socket in data.sockets)
            {
                if (socket == null || socket.kind != SocketKind.Bandeja) continue;
                var slot = host.GetSocket(socket.id);
                if (slot != null) dishSlots.Add(slot);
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
                        linkedQuestIDs = deferredLinks.TryGetValue(d, out var ids) ? ids :
                            QuestManager.Instance != null ? QuestManager.Instance.GetLinkedQuestIDs(d) : null,
                        appliedDressingID = d.appliedDressing != null ? d.appliedDressing.ingredientID : "",
                        dressingTipBonus = d.dressingTipBonus,
                        heatLevel = d.heatLevel,
                        kitchenMasteryCredited = d.kitchenMasteryCredited,
                        preservationState = d.preservationState,
                        stateChangedTimestampSeconds = d.stateChangedTimestampSeconds,
                        reheatCount = d.reheatCount,
                        slotIndex = i
                    });
                }
            }
        }

        // El mostrador puede restaurarse antes del Start de QuestManager.
        private readonly Dictionary<DishInstance, List<string>> deferredLinks = new Dictionary<DishInstance, List<string>>();

        internal void RestorePendingQuestLinks(QuestManager manager)
        {
            foreach (var pair in deferredLinks)
            {
                if (pair.Key != null && readyDishes.Contains(pair.Key))
                    manager.RestoreDishLinks(pair.Key, pair.Value);
            }
            deferredLinks.Clear();
        }

        private void RemoveDishAt(int index)
        {
            var dish = readyDishes[index];
            // Un objeto destruido por Unity aún puede ser una clave del diccionario.
            if (!ReferenceEquals(dish, null)) deferredLinks.Remove(dish);
            readyDishes.RemoveAt(index);
        }

        private bool restoredFromSave;
        public void RestoreFromSave(Save.SaveData data)
        {
            if (data == null || restoredFromSave) return;
            restoredFromSave = true;
            // El mostrador de escena puede ser provisional. Transferir también la
            // propiedad en el guardado para que su reemplazo lea la misma cola.
            data.deliveryCounterDishes ??= new List<Save.ReadyDishSaveEntry>();
            if (data.kitchenCarriedDishes != null)
            {
                foreach (var carried in data.kitchenCarriedDishes)
                {
                    if (carried == null || string.IsNullOrEmpty(carried.recipeID)) continue;
                    carried.slotIndex = data.deliveryCounterDishes.Count;
                    data.deliveryCounterDishes.Add(carried);
                }
                data.kitchenCarriedDishes.Clear();
            }
            foreach (var entry in data.deliveryCounterDishes)
            {
                if (entry == null || string.IsNullOrEmpty(entry.recipeID)) continue;
                RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{entry.recipeID}");
                if (recipe != null)
                {
                    GameObject dishGO = new GameObject($"Dish_{recipe.recipeName}");
                    dishGO.transform.position = transform.position + new Vector3(0f, 0.3f, 0f);
                    var newDish = dishGO.AddComponent<DishInstance>();
                    newDish.Setup(recipe);
                    if (entry.linkedQuestIDs != null && entry.linkedQuestIDs.Count > 0)
                        deferredLinks[newDish] = entry.linkedQuestIDs;
                    newDish.pendingDishReady = false;
                    newDish.kitchenMasteryCredited = entry.kitchenMasteryCredited;
                    if (!string.IsNullOrEmpty(entry.appliedDressingID))
                    {
                        IngredientSO dressing = Resources.Load<IngredientSO>($"Ingredients/{entry.appliedDressingID}");
                        if (dressing != null) newDish.ApplyDressing(dressing);
                    }
                    newDish.RestoreThermalState(entry.preservationState, entry.heatLevel, entry.reheatCount, entry.stateChangedTimestampSeconds);

                    if (!AddDish(newDish)) ForceAddOverflowDish(newDish);
                }
            }
            var manager = QuestManager.Instance;
            if (manager != null && manager.QuestsLoaded) RestorePendingQuestLinks(manager);
            if (Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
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
        public int DiscardUnsafeDishes()
        {
            if (readyDishes.Count == 0) return 0;
            int removed = 0;
            for (int i = readyDishes.Count - 1; i >= 0; i--)
            {
                DishInstance dish = readyDishes[i];
                if (dish == null)
                {
                    RemoveDishAt(i);
                    removed++;
                    continue;
                }
                if (dish.isReserved || dish.IsSafeToServe()) continue;
                string dishName = dish.recipeData != null ? dish.recipeData.recipeName : "Plato";
                RemoveDishAt(i);
                if (Application.isPlaying)
                {
                    Destroy(dish.gameObject);
                    if (UI.FloatingTextManager.Instance is var floatingText && floatingText != null)
                        floatingText.ShowWarning($"¡{dishName} venció en mostrador!", transform.position + Vector3.up);
                }
                else DestroyImmediate(dish.gameObject);
                removed++;
            }
            if (removed > 0) RealignDishes();
            return removed;
        }
        public bool HasSpace()
        {
            DiscardUnsafeDishes();
            return readyDishes.Count + kitchenSlots.Count < GetEffectiveCapacity();
        }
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
            if (!AddDish(dish))
            {
                // La reserva ya era válida: no perderla por un desborde ajeno.
                if (!PlaceDish(dish))
                {
                    kitchenSlots.Add(actor);
                    return false;
                }
            }
            if (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null) recipeManagerRef.RecordKitchenBatch(dish);
            return true;
        }

        public bool AddDish(DishInstance dish)
        {
            return HasSpace() && PlaceDish(dish);
        }

        private bool PlaceDish(DishInstance dish)
        {
            if (dish == null || readyDishes.Contains(dish)) return false;
            // Un plato en mostrador queda libre para cualquier pedido compatible.
            // Evita metadatos obsoletos de un intento de entrega anterior.
            dish.targetCustomer = null;
            dish.targetTable = null;
            dish.targetDinerOrder = null;
            dish.isReserved = false;
            readyDishes.Add(dish);
            RealignDishes();

            if (dish.pendingDishReady)
            {
                dish.pendingDishReady = false;
                GameEvents.TriggerDishReady(dish);
            }
            return true;
        }

        public void ForceAddOverflowDish(DishInstance dish)
        {
            if (!PlaceDish(dish)) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogWarning($"[DeliveryCounter] Plato {(dish.recipeData != null ? dish.recipeData.recipeName : null)} añadido en búfer de desborde seguro del mostrador.");
#endif
        }

        /// <summary>Platos libres y en buen estado de esta receta sobre el mesón.</summary>
        public int CountServable(RecipeSO recipe)
        {
            if (recipe == null) return 0;
            int count = 0;
            foreach (var dish in readyDishes)
                if (CanServeRecipe(dish, recipe)) count++;
            return count;
        }

        public DishInstance FindMatchingDish(RecipeSO recipe)
        {
            if (recipe == null || readyDishes.Count == 0) return null;

            for (int i = 0; i < readyDishes.Count; i++)
            {
                if (CanServeRecipe(readyDishes[i], recipe))
                {
                    return readyDishes[i];
                }
            }
            return null;
        }

        public bool DiscardDish(DishInstance dish)
        {
            if (dish == null || dish.isReserved) return false;
            int index = readyDishes.IndexOf(dish);
            if (index < 0) return false;
            dish.ClearCustomSurfaceFit();
            RemoveDishAt(index);
            if (Application.isPlaying) Destroy(dish.gameObject);
            else DestroyImmediate(dish.gameObject);
            RealignDishes();
            return true;
        }

        public static bool TryStoreCounterDish(DishInstance dish)
        {
            var counter = Instance;
            var manager = PreservationManager.Instance;
            return counter != null && counter.isActiveAndEnabled && manager != null &&
                dish != null && !dish.isReserved && counter.readyDishes.Contains(dish) &&
                manager.StorePreparedDish(dish, false);
        }

        public static bool TryReheatToCounter(Save.StoredPreparedDishEntry entry)
        {
            var counter = Instance;
            var manager = PreservationManager.Instance;
            return counter != null && counter.isActiveAndEnabled && manager != null &&
                manager.ReheatStoredDish(entry) != null;
        }

        public DishInstance TakeSpecificDish(DishInstance targetDish)
        {
            if (targetDish == null || targetDish.isReserved) return null;
            return RemoveForPickup(targetDish);
        }

        public DishInstance TakeReservedDish(DishInstance dish, MonoBehaviour owner)
        {
            if (dish == null || !dish.isReserved || owner == null) return null;
            if (owner is KitchenActor actor && actor.OwnsDishReservation(dish) ||
                owner is WorkerController worker && worker.OwnsDishReservation(dish))
                return RemoveForPickup(dish);
            return null;
        }

        private DishInstance RemoveForPickup(DishInstance targetDish)
        {
            int index = readyDishes.IndexOf(targetDish);
            if (index < 0) return null;
            RemoveDishAt(index);
            targetDish.isReserved = false;
            targetDish.ClearCustomSurfaceFit();
            // Sacarlo de la bandeja antes de que Occupy oculte los hijos decorativos.
            targetDish.transform.SetParent(null, true);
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
                    return RemoveForPickup(readyDishes[i]);
                }
            }
            return null;
        }

        // Las tres plazas de bandeja y los platos extra comparten el mismo ancho.
        private float ServingPitch(int count, out float centerX)
        {
            float width = 3f;
            centerX = transform.position.x;
            var source = GetComponent<SpriteRenderer>();
            if (source != null && source.sprite != null &&
                KitchenSurfaceAnchor.TryResolveHostVisual(transform, false, out Bounds bounds, out _, out _) &&
                bounds.size.x > 0.05f)
            {
                width = bounds.size.x;
                centerX = bounds.center.x;
            }
            return Mathf.Min(0.75f, width / Mathf.Max(3, count));
        }

        private static void FitCounterDish(DishInstance dish, float pitch, float worldX, Vector3 localPosition)
        {
            Transform parent = dish.transform.parent;
            Vector3 world = parent.TransformPoint(localPosition);
            world.x = worldX;
            dish.transform.position = world;
            dish.SetCustomSurfaceFit(Vector2.one * Mathf.Min(DishInstance.ServingWorldSize, pitch * 0.92f));
            dish.SetMotionState(FoodMotionState.IdleFloating);
            if (dish.motionAnimator != null) dish.motionAnimator.RecalibrateOrigin(dish.transform.localPosition);
        }

        private void RealignDishes()
        {
            // Al salir de PlayMode la jerarquía se está desactivando/destruyendo.
            // Reparentar los platos en ese momento dispara la aserción de Unity.
            if (RuntimeLifecycle.IsQuitting) return;

            FurnitureSocketHost socketHost = GetComponent<FurnitureSocketHost>();
            if (socketHost != null)
            {
                RealignDishesWithSockets(socketHost);
                return;
            }

            int count = readyDishes.Count;
            float pitch = ServingPitch(count, out float centerX);
            bool staggered = GetEffectiveCapacity() >= 6 && count > 4;

            for (int i = 0; i < count; i++)
            {
                if (readyDishes[i] == null) continue;

                Vector3 targetLocalPos;
                int targetOrder = 10;

                if (dishSlots != null && i < dishSlots.Count && dishSlots[i] != null)
                {
                    readyDishes[i].transform.SetParent(dishSlots[i]);
                    targetLocalPos = Vector3.zero;
                }
                else
                {
                    readyDishes[i].transform.SetParent(transform);
                    bool front = i % 2 == 0;
                    float y = staggered ? (front ? 0.12f : 0.32f) : 0.20f;
                    targetLocalPos = Vector3.up * y;
                    if (staggered && !front) targetOrder = 9;
                }

                FitCounterDish(readyDishes[i], pitch, centerX + (i - (count - 1) * 0.5f) * pitch, targetLocalPos);

                SpriteRenderer dishSR = readyDishes[i].dishRenderer != null ? readyDishes[i].dishRenderer : readyDishes[i].GetComponent<SpriteRenderer>();
                if (dishSR != null)
                {
                    dishSR.sortingOrder = targetOrder;
                }
                var childRenderers = readyDishes[i].GetComponentsInChildren<SpriteRenderer>();
                foreach (var cr in childRenderers)
                {
                    if (cr != dishSR) cr.sortingOrder = targetOrder + 1;
                }
            }
            EnsureTrayVisuals(null, null);
        }

        public void EnsureCanonicalTrayVisual()
        {
            FurnitureSocketHost socketHost = GetComponent<FurnitureSocketHost>();
            EnsureTrayVisuals(socketHost, new HashSet<string>(_occupiedTraySockets));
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

            float plateSize = Mathf.Min(0.70f, ServingPitch(readyDishes.Count, out _) * 0.94f);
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
                    var occupant = socketHost.GetOccupant(id);
                    if (occupied && occupant != null) plateWorldPos.x = occupant.transform.position.x;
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
                    Vector2.one * plateSize,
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
            float pitch = ServingPitch(count, out float centerX);
            bool staggered = GetEffectiveCapacity() >= 6 && count > 4;

            for (int i = 0; i < count; i++)
            {
                DishInstance dish = readyDishes[i];
                if (dish == null) continue;

                Vector3 targetLocalPos;
                int targetOrder = 10;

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
                    bool front = i % 2 == 0;
                    float y = staggered ? (front ? 0.12f : 0.32f) : 0.20f;
                    targetLocalPos = Vector3.up * y;
                    targetOrder = staggered && !front ? 9 : 10;
                }

                float x = centerX + (i - (Mathf.Max(3, count) - 1) * 0.5f) * pitch;
                FitCounterDish(dish, pitch, x, targetLocalPos);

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


