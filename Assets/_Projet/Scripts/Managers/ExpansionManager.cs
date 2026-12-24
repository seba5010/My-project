using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    public class ExpansionManager : MonoBehaviour
    {
        public static ExpansionManager Instance { get; private set; }

        [Header("Expansions Data")]
        [SerializeField] private List<ExpansionSO> allExpansions = new List<ExpansionSO>();

        private HashSet<string> unlockedIDs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private Dictionary<string, ExpansionSign> activeSigns = new Dictionary<string, ExpansionSign>(StringComparer.OrdinalIgnoreCase);
        private SaveManager boundSaveManager;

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

        private void OnEnable()
        {
            if (Instance == this)
            {
                BindSaveManager();
            }
        }

        private void OnDisable()
        {
            UnbindSaveManager();
        }

        private void OnDestroy()
        {
            UnbindSaveManager();
            if (Instance == this) Instance = null;
        }

        private void BindSaveManager()
        {
            SaveManager save = SaveManager.ExistingInstance ?? SaveManager.Instance;
            if (boundSaveManager == save) return;
            UnbindSaveManager();
            boundSaveManager = save;
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame += HandleSaveLoaded;
            }
        }

        private void UnbindSaveManager()
        {
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame -= HandleSaveLoaded;
                boundSaveManager = null;
            }
        }

        private void HandleSaveLoaded(SaveData data)
        {
            LoadFromSaveData(data);
        }

        private void Start()
        {
            BindSaveManager();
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

            if (!activeSigns.TryGetValue(id, out ExpansionSign existing) || existing == null)
            {
                activeSigns[id] = sign;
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

            // EXP_KITCHEN2: compuerta común de toda compra (cartel, UI o llamada directa).
            // exp_kitchen no se vende hasta que exista su sala interior. La carga de
            // partidas antiguas usa ApplyExpansion y no pasa por aquí.
            if (!ExpansionCatalogGate.IsSellable(exp.expansionID))
            {
                reason = ExpansionCatalogGate.NotSellableReason;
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

        internal readonly OperatingCashConfirmation CashConfirmation = new OperatingCashConfirmation();

        public bool UnlockExpansion(ExpansionSO exp)
        {
            if (!CanUnlockExpansion(exp, out string reason))
            {
                CashConfirmation.Clear();
                Debug.LogWarning($"[ExpansionManager] No se puede desbloquear '{(exp != null ? exp.displayName : null)}': {reason}");
                return false;
            }

            if (exp.costGold > 0 && EconomyManager.Instance != null &&
                !CashConfirmation.CanProceed(exp, exp.costGold, EconomyManager.Instance.Coins)) return false;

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
            SaveManager.Instance?.RequestSaveSoon("compra_expansion");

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
            ApplyInitialLockState();
            foreach (var id in data.unlockedExpansions)
            {
                ExpansionSO exp = allExpansions.Find(e => e != null && string.Equals(e.expansionID, id, StringComparison.OrdinalIgnoreCase));
                if (exp != null)
                {
                    ApplyExpansion(exp, isPurchase: false);
                }
                else if (!string.IsNullOrEmpty(id))
                {
                    unlockedIDs.Add(id);
                }
            }

            SyncSceneRoomsAndCamera();
        }

        private void SyncSceneRoomsAndCamera()
        {
            var rooms = FindObjectsByType<RestaurantExpansionRoom>(FindObjectsInactive.Include);
            for (int i = 0; i < rooms.Length; i++)
            {
                RestaurantExpansionRoom room = rooms[i];
                if (room == null || string.IsNullOrEmpty(room.expansionID)) continue;
                room.ApplyLockState(IsExpansionUnlocked(room.expansionID), notifyCamera: false);
            }

            var roomControllers = FindObjectsByType<ExpansionRoomController>(FindObjectsInactive.Include);
            for (int i = 0; i < roomControllers.Length; i++)
            {
                ExpansionRoomController ctrl = roomControllers[i];
                if (ctrl == null || string.IsNullOrEmpty(ctrl.expansionId)) continue;
                ctrl.ApplyLockState(IsExpansionUnlocked(ctrl.expansionId), notifyCamera: false);
            }

            if (CameraController2D.Instance != null && CameraController2D.Instance.dynamicRoomBounds)
            {
                CameraController2D.Instance.RefreshInteriorRoomBounds();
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

            Sprite checkerSprite = (Resources.Load<Sprite>("Floor/floor_kitchen_checker") is var spriteRef && spriteRef != null ? spriteRef
                                : (Resources.Load<Sprite>("Environment/Tiles/floor_kitchen_checker") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                : Resources.Load<Sprite>("Art/Environment/Tiles/floor_kitchen_checker")));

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
            var allRenderers = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude);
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
