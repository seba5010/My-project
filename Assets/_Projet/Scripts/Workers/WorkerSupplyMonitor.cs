using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Workers
{
    /// <summary>
    /// Read-only stock assistant. Runs independently from player interaction and
    /// kitchen step bubbles; it never opens a store or starts a purchase.
    /// </summary>
    public sealed class WorkerSupplyMonitor : MonoBehaviour
    {
        private sealed class Shortage
        {
            public IngredientSO ingredient;
            public int available;
            public int units;
            public int severity; // 1 = low stock, 2 = pending-order blocker
        }

        private readonly Dictionary<string, int> alreadyReported = new Dictionary<string, int>();
        private float nextAllowedMessage;
        private GameObject overlay;
        private Image portrait;
        private Text label;
        private Coroutine hideRoutine;
        private Coroutine periodicRoutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (FindAnyObjectByType<WorkerSupplyMonitor>() != null) return;
            GameObject manager = new GameObject("WorkerSupplyMonitor");
            DontDestroyOnLoad(manager);
            manager.AddComponent<WorkerSupplyMonitor>();
        }

        private void OnEnable()
        {
            GameEvents.OnInventoryUpdated -= InventoryChanged;
            GameEvents.OnInventoryUpdated += InventoryChanged;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            if (periodicRoutine != null) StopCoroutine(periodicRoutine);
            periodicRoutine = StartCoroutine(PeriodicCheck());
        }
        private void OnDisable()
        {
            GameEvents.OnInventoryUpdated -= InventoryChanged;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (periodicRoutine != null)
            {
                StopCoroutine(periodicRoutine);
                periodicRoutine = null;
            }
            if (hideRoutine != null)
            {
                StopCoroutine(hideRoutine);
                hideRoutine = null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "02_Restaurant" && scene.name != "Restaurant")
            {
                if (hideRoutine != null)
                {
                    StopCoroutine(hideRoutine);
                    hideRoutine = null;
                }
                if (overlay != null) overlay.SetActive(false);
                alreadyReported.Clear();
                nextAllowedMessage = 0f;
            }
        }

        private IEnumerator PeriodicCheck()
        {
            // Workers, menu and save data can initialize after the first inventory event.
            yield return new WaitForSecondsRealtime(5f);
            while (isActiveAndEnabled)
            {
                CheckSupplies();
                yield return new WaitForSecondsRealtime(8f);
            }
        }

        private void InventoryChanged(string itemId, int count)
        {
            // Coalesce bursts from multi-ingredient consumption and vendor purchases.
            CheckSupplies();
        }

        private WorkerController FirstActiveHelper()
        {
            if (WorkerManager.Instance == null) return null;
            foreach (WorkerController worker in WorkerManager.Instance.activeWorkers)
                if (worker != null && worker.isActiveAndEnabled && worker.workerData != null)
                    return worker;
            return null;
        }

        public void CheckSupplies()
        {
            var worker = FirstActiveHelper();
            var inventory = InventoryManager.Instance;
            var recipes = RecipeManager.Instance;
            if (worker == null || inventory == null || recipes == null) return;

            var requirements = new Dictionary<string, Shortage>();
            foreach (RecipeSO recipe in recipes.GetAvailableMenuRecipes())
            {
                if (recipe == null || recipe.requiredIngredients == null) continue;
                foreach (IngredientRequirement req in recipe.requiredIngredients)
                {
                    if (req == null || req.ingredient == null || req.amount <= 0) continue;
                    string id = req.ingredient.ingredientID;
                    if (string.IsNullOrEmpty(id)) continue;
                    if (!requirements.TryGetValue(id, out Shortage existing))
                    {
                        existing = new Shortage { ingredient = req.ingredient, units = req.amount };
                        requirements.Add(id, existing);
                    }
                    existing.units = Mathf.Max(existing.units, req.amount);
                }
            }

            // Increase urgency if an accepted order cannot be prepared.
            HashSet<string> urgentIds = new HashSet<string>();
            if (BuildManager.Instance != null)
            {
                foreach (GridObject furniture in BuildManager.Instance.activeFurniture)
                {
                    Table table = furniture as Table;
                    if (table == null || table.pendingDinerOrders == null) continue;
                    foreach (Table.DinerOrderInfo diner in table.pendingDinerOrders)
                    {
                        if (diner == null || diner.isServed || diner.recipe == null ||
                            diner.recipe.requiredIngredients == null) continue;
                        if (inventory.HasIngredients(diner.recipe.requiredIngredients)) continue;
                        foreach (IngredientRequirement req in diner.recipe.requiredIngredients)
                            if (req != null && req.ingredient != null &&
                                inventory.GetItemCountNormalized(req.ingredient.ingredientID) < req.amount)
                                urgentIds.Add(req.ingredient.ingredientID);
                    }
                }
            }

            Shortage selected = null;
            foreach (var pair in requirements)
            {
                Shortage shortage = pair.Value;
                shortage.available = inventory.GetItemCountNormalized(pair.Key);
                bool urgent = urgentIds.Contains(pair.Key);
                shortage.severity = urgent ? 2 : shortage.available <= shortage.units * 2 ? 1 : 0;
                if (shortage.severity == 0)
                {
                    // Rearm after restocking above the threshold.
                    alreadyReported.Remove(pair.Key);
                    continue;
                }
                if (alreadyReported.TryGetValue(pair.Key, out int level) && level >= shortage.severity)
                    continue;
                if (selected == null || shortage.severity > selected.severity ||
                    (shortage.severity == selected.severity && shortage.available < selected.available))
                    selected = shortage;
            }

            if (selected == null || Time.unscaledTime < nextAllowedMessage) return;
            string key = selected.ingredient.ingredientID;
            alreadyReported[key] = selected.severity;
            nextAllowedMessage = Time.unscaledTime + 50f;
            string itemName = selected.ingredient.ingredientName;
            if (WorkerController.ShowHelperBubbles)
            {
                string legacyMessage = selected.severity == 2
                    ? "¡Chef! Nos falta " + itemName + " para un pedido. Hay que reabastecer."
                    : "¡Chef! Se nos está acabando " + itemName + ". ¿Compramos más suministros?";
                Display(worker, legacyMessage);
                return;
            }

            string playerMessage = selected.severity == 2
                ? "Te falta " + itemName + " para un pedido pendiente. Reabastece tus insumos."
                : "Te queda poco " + itemName + " en despensa. Conviene reabastecer.";
            VillaDelChef.UI.HUDController.NotifyPlayer(playerMessage, 6f);
        }

        private void Display(WorkerController worker, string message)
        {
            EnsureUI();
            if (overlay == null) return;
            var appearance = worker.GetComponent<CharacterAppearanceController>();
            CharacterSO character = appearance != null ? appearance.CurrentCharacter : null;
            portrait.sprite = character != null
                ? character.GetPreviewSprite(appearance.CurrentOutfit, false)
                : worker.workerData != null ? worker.workerData.characterSprite : null;
            portrait.enabled = portrait.sprite != null;
            string characterId = character != null ? character.characterID : string.Empty;
            label.text = PersonalityDatabase.GetLine(characterId, PersonalityDatabase.ComoAyudante, message);
            overlay.SetActive(true);
            if (hideRoutine != null) StopCoroutine(hideRoutine);
            hideRoutine = StartCoroutine(HideAfterDelay());
        }

        private IEnumerator HideAfterDelay()
        {
            yield return new WaitForSecondsRealtime(7f);
            if (overlay != null) overlay.SetActive(false);
            hideRoutine = null;
        }

        private static RectTransform NewRect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private void EnsureUI()
        {
            if (overlay != null) return;
            GameObject canvasObject = new GameObject("WorkerSupplyCanvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform panel = NewRect(canvasObject.transform, "SupplyNotice",
                new Vector2(420, 106), new Vector2(-228, -88));
            panel.anchorMin = panel.anchorMax = new Vector2(1, 1);
            panel.pivot = new Vector2(0.5f, 0.5f);
            Image background = panel.gameObject.AddComponent<Image>();
            background.color = new Color(0.95f, 0.91f, 0.79f, 0.98f);
            background.raycastTarget = false;
            RectTransform face = NewRect(panel, "HelperPortrait", new Vector2(78, 78), new Vector2(-160, 0));
            portrait = face.gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;

            RectTransform textRect = NewRect(panel, "MessageText", new Vector2(309, 86), new Vector2(36, 0));
            label = textRect.gameObject.AddComponent<Text>();
            label.font = VillaDelChef.UI.UIFontHelper.GetCozyFont();
            label.fontSize = 18;
            label.color = new Color(0.16f, 0.15f, 0.13f, 1f);
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            overlay = panel.gameObject;
            overlay.SetActive(false);
        }
    }
}
