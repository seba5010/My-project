using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Save;

namespace VillaDelChef.Progression
{
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance { get; private set; }

        public const int MaxLevel = 50;

        [Header("Progression Values")]
        [SerializeField] private int currentLevel = 1;
        [SerializeField] private int currentExperience = 0;

        private SaveManager boundSaveManager;

        public int CurrentLevel => currentLevel;
        public int CurrentExperience => currentExperience;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            UnbindSaveManager();
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            BindSaveManager();
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                HydrateFromSave(SaveManager.Instance.CurrentSave);
                return;
            }
            currentLevel = Mathf.Clamp(currentLevel, 1, MaxLevel);
            currentExperience = Mathf.Max(0, currentExperience);
            GameEvents.TriggerExperienceChanged(currentExperience, currentLevel);
        }

        private void BindSaveManager()
        {
            UnbindSaveManager();
            boundSaveManager = SaveManager.ExistingInstance != null ? SaveManager.ExistingInstance : SaveManager.Instance;
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame += HandleLoadGame;
                boundSaveManager.OnSaveGame += HandleSaveGame;
            }
        }

        private void UnbindSaveManager()
        {
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame -= HandleLoadGame;
                boundSaveManager.OnSaveGame -= HandleSaveGame;
                boundSaveManager = null;
            }
        }

        private void HandleLoadGame(SaveData save)
        {
            if (save == null) return;
            HydrateFromSave(save);
        }

        private void HandleSaveGame(SaveData save)
        {
            if (save == null) return;
            save.level = currentLevel;
            save.experience = currentExperience;
        }

        private void HydrateFromSave(SaveData save)
        {
            currentLevel = Mathf.Clamp(save.level, 1, MaxLevel);
            currentExperience = Mathf.Max(0, save.experience);
            if (currentLevel >= MaxLevel)
            {
                currentExperience = Mathf.Min(currentExperience, GetExperienceRequiredForLevel(MaxLevel));
            }
            GameEvents.TriggerExperienceChanged(currentExperience, currentLevel);
        }

        private void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.level = currentLevel;
                SaveManager.Instance.CurrentSave.experience = currentExperience;
            }
        }

        public int GetExperienceRequiredForLevel(int level)
        {
            if (level <= 1) return 180;
            // Curva de progresion cozy balanceada (VDC-UAT-048):
            // Requiere turnos reales de servicio (~10 a 12 platos + misiones por nivel temprano)
            // preservando el ritmo y valor de los desbloqueos a 10, 30 y 60 min.
            // Nivel 1: 180 XP | Nivel 2: 415 XP | Nivel 3: 720 XP | Nivel 4: 1095 XP | Nivel 5: 1540 XP
            int step = level - 1;
            return 180 + step * 200 + step * step * 35;
        }

        public void AddExperience(int amount)
        {
            if (amount <= 0) return;

            float miracleXP = Managers.MiracleManager.Instance != null ? Managers.MiracleManager.Instance.GetActiveMultiplier("xp") : 1f;
            int effectiveAmount = Mathf.RoundToInt(amount * miracleXP);
            if (effectiveAmount <= 0) return;

            if (currentLevel >= MaxLevel)
            {
                currentLevel = MaxLevel;
                int maxCap = GetExperienceRequiredForLevel(MaxLevel);
                if (currentExperience >= maxCap) return;
                currentExperience = Mathf.Min(currentExperience + effectiveAmount, maxCap);
                SyncToSave();
                GameEvents.TriggerExperienceChanged(currentExperience, currentLevel);
                return;
            }

            currentExperience += effectiveAmount;
            int startLevel = currentLevel;
            int xpRequired = GetExperienceRequiredForLevel(currentLevel);

            while (currentLevel < MaxLevel && currentExperience >= xpRequired)
            {
                currentExperience -= xpRequired;
                currentLevel++;
                xpRequired = GetExperienceRequiredForLevel(currentLevel);
            }

            if (currentLevel >= MaxLevel)
            {
                currentLevel = MaxLevel;
                currentExperience = Mathf.Min(currentExperience, GetExperienceRequiredForLevel(MaxLevel));
            }

            SyncToSave();

            if (currentLevel > startLevel)
            {
                OnLevelUp();
            }

            GameEvents.TriggerExperienceChanged(currentExperience, currentLevel);
        }

        private void OnLevelUp()
        {
            Debug.Log($"[ProgressionManager] LEVEL UP! You reached Level {currentLevel}!");
            GameEvents.TriggerLevelUp(currentLevel);
        }
    }
}
