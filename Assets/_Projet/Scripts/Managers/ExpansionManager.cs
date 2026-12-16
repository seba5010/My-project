using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    public class ExpansionManager : MonoBehaviour
    {
        public static ExpansionManager Instance { get; private set; }

        [Header("Expansions Data")]
        [SerializeField] private List<ExpansionSO> allExpansions = new List<ExpansionSO>();

        private HashSet<string> unlockedIDs = new HashSet<string>();
        private Dictionary<string, ExpansionSign> activeSigns = new Dictionary<string, ExpansionSign>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                LoadAllExpansionDefinitions();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            ApplyInitialLockState();
            SyncWithSaveData();
        }

        private void LoadAllExpansionDefinitions()
        {
            if (allExpansions == null || allExpansions.Count == 0)
            {
                allExpansions = new List<ExpansionSO>(Resources.LoadAll<ExpansionSO>("Expansions"));
            }
            Debug.Log($"[ExpansionManager] {allExpansions.Count} definiciones de expansión cargadas.");
        }

        private void ApplyInitialLockState()
        {
            if (GridManager.Instance == null) return;

            // Lock areas defined in all expansions by default
            foreach (var exp in allExpansions)
            {
                if (exp != null && exp.gridBounds.width > 0 && exp.gridBounds.height > 0)
                {
                    GridManager.Instance.LockZoneArea(exp.gridBounds, exp.targetZone);
                }
            }
        }

        public void RegisterSign(ExpansionSign sign)
        {
            if (sign == null || sign.expansionData == null) return;
            string id = sign.expansionData.expansionID;

            if (!activeSigns.ContainsKey(id))
            {
                activeSigns.Add(id, sign);
            }

            // If already unlocked, hide or disable sign
            if (unlockedIDs.Contains(id))
            {
                sign.gameObject.SetActive(false);
            }
        }

        public bool IsExpansionUnlocked(string id)
        {
            return unlockedIDs.Contains(id);
        }

        public bool CanUnlockExpansion(ExpansionSO exp, out string reason)
        {
            reason = string.Empty;
            if (exp == null)
            {
                reason = "Expansión inválida.";
                return false;
            }

            if (unlockedIDs.Contains(exp.expansionID))
            {
                reason = "Esta zona ya está desbloqueada.";
                return false;
            }

            int currentLevel = (ProgressionManager.Instance != null) ? ProgressionManager.Instance.CurrentLevel : 1;
            if (currentLevel < exp.requiredRestaurantLevel)
            {
                reason = $"Requiere nivel {exp.requiredRestaurantLevel} de restaurante (Actual: {currentLevel}).";
                return false;
            }

            int currentCoins = (EconomyManager.Instance != null) ? EconomyManager.Instance.Coins : 0;
            if (currentCoins < exp.costGold)
            {
                reason = $"Saldo insuficiente. Requiere {ChileanCurrency.Format(exp.costGold)} (tienes {ChileanCurrency.Format(currentCoins)}).";
                return false;
            }

            if (exp.requiredMasteryStars > 0)
            {
                int totalStars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetTotalMasteryStars() : 0;
                if (totalStars < exp.requiredMasteryStars)
                {
                    reason = $"Requiere {exp.requiredMasteryStars} estrellas de maestría culinaria acumuladas (Tienes {totalStars}).";
                    return false;
                }
            }

            return true;
        }

        public void ApplyExpansion(ExpansionSO exp, bool isPurchase)
        {
            if (exp == null) return;

            if (GridManager.Instance != null)
            {
                if (exp.targetZone == ZoneType.Kitchen)
                {
                    GridManager.Instance.ExpandKitchenArea(exp.gridBounds);
                    SpawnKitchenExpansionVisuals(exp);
                }
                else
                {
                    GridManager.Instance.UnlockZoneArea(exp.gridBounds, exp.targetZone);
                }
            }

            if (!unlockedIDs.Contains(exp.expansionID))
            {
                unlockedIDs.Add(exp.expansionID);
            }

            if (activeSigns.TryGetValue(exp.expansionID, out ExpansionSign sign) && sign != null)
            {
                if (isPurchase)
                {
                    sign.OnExpansionPurchased();
                }
                else
                {
                    sign.gameObject.SetActive(false);
                }
            }
        }

        public bool UnlockExpansion(ExpansionSO exp)
        {
            if (!CanUnlockExpansion(exp, out string reason))
            {
                Debug.LogWarning($"[ExpansionManager] No se puede desbloquear '{exp?.displayName}': {reason}");
                return false;
            }

            // Debitar antes de conceder expansión, XP o evento de compra.
            // La validación previa no sustituye confirmar el resultado del cobro.
            if (exp.costGold > 0 &&
                (EconomyManager.Instance == null || !EconomyManager.Instance.SpendCoins(exp.costGold)))
            {
                Debug.LogWarning($"[ExpansionManager] Cobro rechazado para '{exp.displayName}'. No se desbloqueó la expansión.");
                return false;
            }

            // Add XP
            if (ProgressionManager.Instance != null && exp.rewardXP > 0)
            {
                ProgressionManager.Instance.AddExperience(exp.rewardXP);
            }

            // Aplicar expansión de forma canónica
            ApplyExpansion(exp, isPurchase: true);

            // Audio & events
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayLevelUp();
            }

            GameEvents.TriggerExpansionUnlocked(exp);
            GameEvents.TriggerQuestProgressMade(QuestType.UnlockExpansion, exp.expansionID, 1);

            // Save state
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGame();
            }

            Debug.Log($"[ExpansionManager] ¡Expansión '{exp.displayName}' desbloqueada con éxito!");
            return true;
        }

        public void PopulateSaveData(SaveData data)
        {
            if (data == null) return;
            data.unlockedExpansions = new List<string>(unlockedIDs);
        }

        public void LoadFromSaveData(SaveData data)
        {
            if (data == null || data.unlockedExpansions == null) return;

            unlockedIDs.Clear();
            foreach (var id in data.unlockedExpansions)
            {
                ExpansionSO exp = allExpansions.Find(e => e != null && e.expansionID == id);
                if (exp != null)
                {
                    ApplyExpansion(exp, isPurchase: false);
                }
                else
                {
                    unlockedIDs.Add(id);
                }
            }
        }

        private void SyncWithSaveData()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                LoadFromSaveData(SaveManager.Instance.CurrentSave);
            }
        }

        public List<ExpansionSO> GetAllExpansions() => allExpansions;

        public void SpawnKitchenExpansionVisuals(ExpansionSO exp)
        {
            if (exp == null) return;
            string floorGOName = $"Floor_Kitchen_Expansion_{exp.expansionID}";
            if (GameObject.Find(floorGOName) != null) return;

            GameObject structureRoot = GameObject.Find("--- RESTAURANT STRUCTURE & FLOORS ---");
            if (structureRoot == null) structureRoot = new GameObject("--- RESTAURANT STRUCTURE & FLOORS ---");

            Sprite checkerSprite = Resources.Load<Sprite>("Floor/floor_kitchen_checker")
                                ?? Resources.Load<Sprite>("Environment/Tiles/floor_kitchen_checker")
                                ?? Resources.Load<Sprite>("Art/Environment/Tiles/floor_kitchen_checker");

            Vector3 center = GridManager.Instance != null
                ? GridManager.Instance.GridToWorld(new Vector2Int(exp.gridBounds.xMin, exp.gridBounds.yMin), exp.gridBounds.width, exp.gridBounds.height)
                : new Vector3(-11.5f, -8.5f, 0f);

            GameObject floorGO = new GameObject(floorGOName);
            floorGO.transform.SetParent(structureRoot.transform);
            floorGO.transform.position = center;

            SpriteRenderer sr = floorGO.AddComponent<SpriteRenderer>();
            sr.sprite = checkerSprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(exp.gridBounds.width, exp.gridBounds.height);
            sr.sortingOrder = -50;

            // Remove or disable any interior wall object between the original kitchen and the expansion
            var allRenderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude);
            foreach (var r in allRenderers)
            {
                if (r == null || r.gameObject == null) continue;
                string goName = r.gameObject.name.ToLower();
                if (goName.Contains("wall_kitchen_west") || goName.Contains("wall_west_kitchen") || goName.Contains("dividing_wall_kitchen"))
                {
                    r.gameObject.SetActive(false);
                }
            }
        }
    }
}
