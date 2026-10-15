using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    public class TutorialUI : MonoBehaviour
    {
        public static TutorialUI Instance { get; private set; }

        [Header("UI Root")]
        public GameObject panelRoot;
        public Image avatarImage;
        public Text speakerNameText;
        public Text instructionText;
        public Button nextButton;
        public Button skipButton;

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

        private void Start()
        {
            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.OnTutorialStepChanged += HandleStepChanged;
                TutorialManager.Instance.OnTutorialFinished += HandleTutorialFinished;

                if (!TutorialManager.Instance.isTutorialActive)
                {
                    if (panelRoot != null) panelRoot.SetActive(false);
                }
                else
                {
                    TutorialManager.Instance.TriggerCurrentStepMessage();
                }
            }

            if (nextButton != null)
            {
                nextButton.onClick.AddListener(() =>
                {
                    TutorialManager.Instance?.NextStepFromButton();
                });
            }

            if (skipButton != null)
            {
                skipButton.onClick.AddListener(() =>
                {
                    TutorialManager.Instance?.SkipTutorial();
                });
            }
        }

        private void HandleStepChanged(TutorialStep step, string message)
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            if (instructionText != null) instructionText.text = message;

            // Next button is always available to advance or acknowledge the step
            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(true);
                Text btnText = nextButton.GetComponentInChildren<Text>();
                if (btnText != null)
                {
                    btnText.text = (step == TutorialStep.ExplainQuestsAndFinish) ? "¡A Cocinar! ➜" : "Siguiente ➜";
                }
            }

            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(step != TutorialStep.Completed);
            }
        }

        private void HandleTutorialFinished()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }
    }
}

