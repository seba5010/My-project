using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Save;

namespace VillaDelChef.Progression
{
    public class ProgressionManager : MonoBehaviour
    {
        public static ProgressionManager Instance { get; private set; }

        [Header("Progression Values")]
        [SerializeField] private int currentLevel = 1;
        [SerializeField] private int currentExperience = 0;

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
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                currentLevel = SaveManager.Instance.CurrentSave.level;
                currentExperience = SaveManager.Instance.CurrentSave.experience;
            }
            GameEvents.TriggerExperienceChanged(currentExperience, currentLevel);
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

            currentExperience += effectiveAmount;
            int xpRequired = GetExperienceRequiredForLevel(currentLevel);

            while (currentExperience >= xpRequired)
            {
                currentExperience -= xpRequired;
                currentLevel++;
                if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
                {
                    SaveManager.Instance.CurrentSave.level = currentLevel;
                    SaveManager.Instance.CurrentSave.experience = currentExperience;
                }
                OnLevelUp();
                xpRequired = GetExperienceRequiredForLevel(currentLevel);
            }

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.level = currentLevel;
                SaveManager.Instance.CurrentSave.experience = currentExperience;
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
