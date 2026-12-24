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
            currentExperience = currentLevel >= MaxLevel ? 0 : Mathf.Max(0, save.experience);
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
            long effectiveAmount = Mathf.Approximately(miracleXP, 1f)
                ? amount
                : (long)System.Math.Round(System.Math.Min((double)amount * miracleXP, int.MaxValue));
            if (effectiveAmount <= 0) return;

            if (currentLevel >= MaxLevel)
            {
                currentLevel = MaxLevel;
                if (currentExperience != 0)
                {
                    currentExperience = 0;
                    SyncToSave();
                    GameEvents.TriggerExperienceChanged(currentExperience, currentLevel);
                }
                return;
            }

            long totalExperience = (long)Mathf.Max(0, currentExperience) + effectiveAmount;
            int startLevel = currentLevel;
            int xpRequired = GetExperienceRequiredForLevel(currentLevel);

            while (currentLevel < MaxLevel && totalExperience >= xpRequired)
            {
                totalExperience -= xpRequired;
                currentLevel++;
                xpRequired = GetExperienceRequiredForLevel(currentLevel);
            }

            if (currentLevel >= MaxLevel)
            {
                currentLevel = MaxLevel;
                currentExperience = 0;
            }
            else
            {
                currentExperience = (int)System.Math.Min(totalExperience, int.MaxValue);
            }

            SyncToSave();

            int reachedLevel = currentLevel;
            for (int level = startLevel + 1; level <= reachedLevel; level++)
                OnLevelUp(level);

            GameEvents.TriggerExperienceChanged(currentExperience, currentLevel);
        }

        private void OnLevelUp(int level)
        {
            Debug.Log($"[ProgressionManager] LEVEL UP! You reached Level {level}!");
            GameEvents.TriggerLevelUp(level);
        }
    }
}
