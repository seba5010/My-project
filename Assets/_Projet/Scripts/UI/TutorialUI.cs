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
                return;
            }

            if (panelRoot != null) panelRoot.SetActive(false);

            if (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1)
            {
                if (panelRoot != null) panelRoot.SetActive(false);
                gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            if (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1)
            {
                if (panelRoot != null) panelRoot.SetActive(false);
                gameObject.SetActive(false);
                return;
            }

            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.OnTutorialStepChanged += HandleStepChanged;
                TutorialManager.Instance.OnTutorialFinished += HandleTutorialFinished;

                if (!TutorialManager.Instance.isTutorialActive || TutorialManager.Instance.currentStep >= TutorialStep.Completed)
                {
                    if (panelRoot != null) panelRoot.SetActive(false);
                    gameObject.SetActive(false);
                }
                else
                {
                    TutorialManager.Instance.TriggerCurrentStepMessage();
                }
            }

            if (speakerNameText != null)
            {
                UIFontHelper.ApplyCozyStyle(speakerNameText, 18, new Color(1f, 0.9f, 0.6f), true);
            }
            if (instructionText != null)
            {
                UIFontHelper.ApplyCozyStyle(instructionText, 15, Color.white, true);
            }

            if (nextButton != null)
            {
                UIFontHelper.SetupButton(nextButton);
                var btnTxt = nextButton.GetComponentInChildren<Text>();
                if (btnTxt != null) UIFontHelper.ApplyCozyStyle(btnTxt, 16, Color.white, true);

                nextButton.onClick.AddListener(() =>
                {
                    TutorialManager.Instance?.NextStepFromButton();
                });
            }

            if (skipButton != null)
            {
                UIFontHelper.SetupButton(skipButton);
                var btnTxt = skipButton.GetComponentInChildren<Text>();
                if (btnTxt != null) UIFontHelper.ApplyCozyStyle(btnTxt, 14, new Color(0.85f, 0.85f, 0.85f), true);

                skipButton.onClick.AddListener(() =>
                {
                    TutorialManager.Instance?.SkipTutorial();
                });
            }
        }

        private void OnDestroy()
        {
            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.OnTutorialStepChanged -= HandleStepChanged;
                TutorialManager.Instance.OnTutorialFinished -= HandleTutorialFinished;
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

