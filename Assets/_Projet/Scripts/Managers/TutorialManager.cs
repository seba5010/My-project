using System;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.Managers
{
    public enum TutorialStep
    {
        HarvestFirstCrop = 0,
        CookFirstDish = 1,
        ServeCustomer = 2,
        ExplainMarketAndFarming = 3,
        ExplainQuestsAndFinish = 4,
        Completed = 5
    }

    public class TutorialManager : MonoBehaviour
    {
        private static TutorialManager _instance;
        public static TutorialManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = UnityEngine.Object.FindAnyObjectByType<TutorialManager>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        public TutorialStep currentStep = TutorialStep.HarvestFirstCrop;
        public bool isTutorialActive = true;

        public event Action<TutorialStep, string> OnTutorialStepChanged;
        public event Action OnTutorialFinished;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            // La partida guardada es la autoridad: PlayerPrefs pertenece al dispositivo,
            // no a una partida. Una nueva partida nunca debe heredar el tutorial anterior.
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                currentStep = save.tutorialCompleted
                    ? TutorialStep.Completed
                    : (TutorialStep)Mathf.Clamp(save.tutorialStep, 0, (int)TutorialStep.Completed);
                isTutorialActive = currentStep != TutorialStep.Completed;
                int expectedFlag = isTutorialActive ? 0 : 1;
                if (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) != expectedFlag)
                {
                    PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", expectedFlag);
                    PlayerPrefs.Save();
                }
            }
            else if (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1)
            {
                isTutorialActive = false;
                currentStep = TutorialStep.Completed;
            }

            if (!isTutorialActive) return;
            RegisterEvents();
            TriggerCurrentStepMessage();
        }

        private bool eventsRegistered;

        private void RegisterEvents()
        {
            if (eventsRegistered) return;
            GameEvents.OnCropHarvested += HandleCropHarvested;
            GameEvents.OnCookingStarted += HandleCookingStarted;
            // Se avanza al cobrar, no solo al entregar el plato.
            GameEvents.OnCustomerServed += HandleCustomerServed;
            eventsRegistered = true;
        }

        private void HandleCropHarvested(object plot, VillaDelChef.ScriptableObjects.CropSO crop, int amount)
        {
            if (isTutorialActive && currentStep == TutorialStep.HarvestFirstCrop)
                AdvanceStep(TutorialStep.CookFirstDish);
        }

        private void HandleCookingStarted(object station, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (isTutorialActive && currentStep == TutorialStep.CookFirstDish)
                AdvanceStep(TutorialStep.ServeCustomer);
        }

        public static bool ShouldAdvanceAfterPaidService(TutorialStep step, bool active, bool satisfied)
        {
            return active && satisfied && step == TutorialStep.ServeCustomer;
        }

        private void HandleCustomerServed(object customer, bool satisfied)
        {
            if (ShouldAdvanceAfterPaidService(currentStep, isTutorialActive, satisfied))
                AdvanceStep(TutorialStep.ExplainMarketAndFarming);
        }

        private void OnDestroy()
        {
            if (eventsRegistered)
            {
                GameEvents.OnCropHarvested -= HandleCropHarvested;
                GameEvents.OnCookingStarted -= HandleCookingStarted;
                GameEvents.OnCustomerServed -= HandleCustomerServed;
                eventsRegistered = false;
            }
            if (Instance == this) Instance = null;
        }

        public void AdvanceStep(TutorialStep nextStep)
        {
            if (nextStep <= currentStep) return;
            isTutorialActive = true;
            currentStep = nextStep;
            SaveProgress();

            if (currentStep >= TutorialStep.Completed)
            {
                CompleteTutorial();
            }
            else
            {
                TriggerCurrentStepMessage();
            }
        }

        public void NextStepFromButton()
        {
            if (!isTutorialActive) isTutorialActive = true;
            if (currentStep < TutorialStep.Completed)
            {
                AdvanceStep(currentStep + 1);
            }
            else
            {
                CompleteTutorial();
            }
        }

        public void SkipTutorial()
        {
            CompleteTutorial();
        }

        public void TriggerCurrentStepMessage()
        {
            if (!isTutorialActive) return;

            string message = GetMessageForStep(currentStep);
            OnTutorialStepChanged?.Invoke(currentStep, message);
        }

        private string GetMessageForStep(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.HarvestFirstCrop:
                    return "¡Bienvenido a Villa del Chef! Comencemos cosechando tu primer ingrediente fresco en la parcela de cultivo.";
                case TutorialStep.CookFirstDish:
                    return "¡Excelente cosecha! Ahora toca la Cocina a Gas para preparar tu primer platillo.";
                case TutorialStep.ServeCustomer:
                    return "¡En cocción! Cuando esté listo, retira el plato y sírvelo en la mesa. El tutorial avanzará cuando el cliente pague.";
                case TutorialStep.ExplainMarketAndFarming:
                    return "¡El cliente pagó en pesos chilenos y dejó propina! Si te faltan ingredientes, visita los puestos de la villa, usa la Tienda del teléfono o cosecha en tu huerto.";
                case TutorialStep.ExplainQuestsAndFinish:
                    return "¡Experimenta en tus equipos (horno, parrilla, cocina) con el botón 🧪 para descubrir recetas secretas y ganar Maestría Culinaria! Cumple misiones y conversa con Don Mateo en la plaza. ¡Buena suerte, chef!";
                default:
                    return "";
            }
        }

        private void CompleteTutorial()
        {
            isTutorialActive = false;
            currentStep = TutorialStep.Completed;
            PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1);
            PlayerPrefs.Save();
            SaveProgress();

            // Reward (CoinSource.Recompensa para no alimentar misiones EarnCoins, L2-03)
            EconomyManager.Instance?.AddCoins(50, CoinSource.Recompensa);
            ProgressionManager.Instance?.AddExperience(25);
            AudioManager.Instance?.PlayLevelUp();

            QuestManager.Instance?.ReloadQuests();

            OnTutorialFinished?.Invoke();
            Debug.Log("[TutorialManager] ¡Tutorial completado con éxito! Recompensa otorgada y guardado permanente.");
        }

        private void SaveProgress()
        {
            if (currentStep == TutorialStep.Completed)
            {
                PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1);
                PlayerPrefs.Save();
            }

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.tutorialStep = (int)currentStep;
                SaveManager.Instance.CurrentSave.tutorialCompleted = (currentStep == TutorialStep.Completed);
                SaveManager.Instance.SaveGame();
            }
        }
    }
}
