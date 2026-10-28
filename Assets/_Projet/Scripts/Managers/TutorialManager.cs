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
        public static TutorialManager Instance { get; private set; }

        public TutorialStep currentStep = TutorialStep.HarvestFirstCrop;
        public bool isTutorialActive = true;

        public event Action<TutorialStep, string> OnTutorialStepChanged;
        public event Action OnTutorialFinished;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            // Verificación temprana en Awake con PlayerPrefs y SaveManager
            if (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1)
            {
                isTutorialActive = false;
                currentStep = TutorialStep.Completed;
            }
        }

        private void Start()
        {
            if (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1)
            {
                isTutorialActive = false;
                currentStep = TutorialStep.Completed;
                return;
            }

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                if (SaveManager.Instance.CurrentSave.tutorialCompleted)
                {
                    isTutorialActive = false;
                    currentStep = TutorialStep.Completed;
                    PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1);
                    PlayerPrefs.Save();
                    return;
                }
                currentStep = (TutorialStep)SaveManager.Instance.CurrentSave.tutorialStep;
            }

            RegisterEvents();
            TriggerCurrentStepMessage();
        }

        private void RegisterEvents()
        {
            GameEvents.OnCropHarvested += (plot, crop, amount) =>
            {
                if (isTutorialActive && currentStep == TutorialStep.HarvestFirstCrop)
                {
                    AdvanceStep(TutorialStep.CookFirstDish);
                }
            };

            GameEvents.OnCookingStarted += (station, recipe) =>
            {
                if (isTutorialActive && currentStep == TutorialStep.CookFirstDish)
                {
                    AdvanceStep(TutorialStep.ServeCustomer);
                }
            };

            GameEvents.OnDishDelivered += (counter, dish) =>
            {
                if (isTutorialActive && currentStep == TutorialStep.ServeCustomer)
                {
                    AdvanceStep(TutorialStep.ExplainMarketAndFarming);
                }
            };
        }

        public void AdvanceStep(TutorialStep nextStep)
        {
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
            if (currentStep < TutorialStep.Completed)
            {
                AdvanceStep(currentStep + 1);
            }
        }

        public void SkipTutorial()
        {
            AdvanceStep(TutorialStep.Completed);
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
                    return "¡En cocción! En cuanto termine, tu ayudante llevará el platillo a la mesa del cliente.";
                case TutorialStep.ExplainMarketAndFarming:
                    return "¡El cliente pagó en pesos chilenos y dejó propina! Si te quedas sin ingredientes, cómpralos en el MERCADO o cultiva en tu huerto.";
                case TutorialStep.ExplainQuestsAndFinish:
                    return "¡Experimenta en tus equipos (horno, parrilla, cocina) con el botón 🧪 para descubrir recetas secretas y ganar Maestría Culinaria! Cumple misiones y conversa con el Chef Matías en la plaza. ¡Buena suerte, chef!";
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

            // Reward
            EconomyManager.Instance?.AddCoins(50);
            ProgressionManager.Instance?.AddExperience(25);
            AudioManager.Instance?.PlayLevelUp();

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
