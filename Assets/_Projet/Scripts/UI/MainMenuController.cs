using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    public class MainMenuController : MonoBehaviour
    {
        [Header("Background Graphic")]
        [Tooltip("Assign mainmenu_background.png when available in Assets/_Projet/Art/UI/MainMenu/")]
        public Image backgroundImage;

        [Header("Menu Buttons")]
        public Button playButton;
        public Button continueButton;
        public Button optionsButton;
        public Button creditsButton;
        public Button quitButton;

        [Header("New Game Confirmation Modal")]
        public GameObject confirmNewGamePanel;
        public Button confirmNewGameBtn;
        public Button cancelNewGameBtn;

        [Header("Options Panel")]
        public GameObject optionsPanel;
        public Slider musicVolumeSlider;
        public Slider sfxVolumeSlider;
        public Button closeOptionsButton;
        public Button fpsToggle30Button;
        public Button fpsToggle60Button;

        [Header("Credits Panel")]
        public GameObject creditsPanel;
        public Button closeCreditsButton;

        [Header("Scene Navigation")]
        public string restaurantSceneName = "02_Restaurant";

        [Header("Visual Controller Integration")]
        public VillaDelChef.UI.MainMenu.MainMenuVisualController visualController;

        private void Start()
        {
#if UNITY_2023_1_OR_NEWER
            if (visualController == null) visualController = FindAnyObjectByType<VillaDelChef.UI.MainMenu.MainMenuVisualController>();
#else
            if (visualController == null) visualController = FindObjectOfType<VillaDelChef.UI.MainMenu.MainMenuVisualController>();
#endif

            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);

            if (continueButton != null)
            {
                bool canContinue = VillaDelChef.Save.SaveManager.Instance != null 
                    ? VillaDelChef.Save.SaveManager.Instance.CanContinueGame() 
                    : VillaDelChef.Save.SaveManager.HasSaveFile();
                continueButton.interactable = canContinue;
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            if (optionsButton != null) optionsButton.onClick.AddListener(OnOptionsClicked);
            if (closeOptionsButton != null) closeOptionsButton.onClick.AddListener(OnCloseOptionsClicked);

            if (creditsButton != null) creditsButton.onClick.AddListener(OnCreditsClicked);
            if (closeCreditsButton != null) closeCreditsButton.onClick.AddListener(OnCloseCreditsClicked);

            if (confirmNewGameBtn != null) confirmNewGameBtn.onClick.AddListener(ConfirmNewGame);
            if (cancelNewGameBtn != null) cancelNewGameBtn.onClick.AddListener(CancelNewGame);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);

            if (quitButton != null)
            {
                // Quit button only visible on desktop / PC standalone
                bool isMobile = Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer;
                quitButton.gameObject.SetActive(!isMobile);
                quitButton.onClick.AddListener(OnQuitClicked);
            }

            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (creditsPanel != null) creditsPanel.SetActive(false);

            if (musicVolumeSlider != null)
            {
                if (VillaDelChef.Save.SaveManager.Instance?.CurrentSave != null)
                {
                    musicVolumeSlider.value = VillaDelChef.Save.SaveManager.Instance.CurrentSave.musicVolume;
                }
                musicVolumeSlider.onValueChanged.AddListener(val =>
                {
                    AudioManager.Instance?.SetMusicVolume(val);
                    if (VillaDelChef.Save.SaveManager.Instance?.CurrentSave != null)
                    {
                        VillaDelChef.Save.SaveManager.Instance.CurrentSave.musicVolume = val;
                    }
                });
            }
            if (sfxVolumeSlider != null)
            {
                if (VillaDelChef.Save.SaveManager.Instance?.CurrentSave != null)
                {
                    sfxVolumeSlider.value = VillaDelChef.Save.SaveManager.Instance.CurrentSave.sfxVolume;
                }
                sfxVolumeSlider.onValueChanged.AddListener(val =>
                {
                    AudioManager.Instance?.SetSFXVolume(val);
                    if (VillaDelChef.Save.SaveManager.Instance?.CurrentSave != null)
                    {
                        VillaDelChef.Save.SaveManager.Instance.CurrentSave.sfxVolume = val;
                    }
                });
            }

            if (fpsToggle30Button != null) fpsToggle30Button.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayButtonClick();
                Application.targetFrameRate = 30;
                if (VillaDelChef.Save.SaveManager.Instance?.CurrentSave != null)
                {
                    VillaDelChef.Save.SaveManager.Instance.CurrentSave.targetFrameRate = 30;
                }
            });
            if (fpsToggle60Button != null) fpsToggle60Button.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayButtonClick();
                Application.targetFrameRate = 60;
                if (VillaDelChef.Save.SaveManager.Instance?.CurrentSave != null)
                {
                    VillaDelChef.Save.SaveManager.Instance.CurrentSave.targetFrameRate = 60;
                }
            });
        }

        private void OnPlayClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            bool canContinue = VillaDelChef.Save.SaveManager.Instance != null && VillaDelChef.Save.SaveManager.Instance.CanContinueGame();

            if (canContinue)
            {
                // Active game exists: prompt for confirmation before wiping progress
                if (confirmNewGamePanel != null)
                {
                    confirmNewGamePanel.SetActive(true);
                }
                else
                {
                    ShowFallbackConfirmationModal();
                }
            }
            else
            {
                StartNewGameAndLoad();
            }
        }

        private void OnContinueClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            string targetScene = VillaDelChef.Save.SaveManager.Instance != null 
                ? VillaDelChef.Save.SaveManager.Instance.GetTargetGameplayScene() 
                : restaurantSceneName;
            
            if (visualController != null)
            {
                StartCoroutine(TransitionAndLoad(targetScene));
            }
            else
            {
                SceneManager.LoadScene(targetScene);
            }
        }

        public void ConfirmNewGame()
        {
            AudioManager.Instance?.PlayButtonClick();
            StartNewGameAndLoad();
        }

        public void CancelNewGame()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
        }

        private void StartNewGameAndLoad()
        {
            VillaDelChef.Save.SaveManager.Instance?.StartNewGame();
            if (visualController != null)
            {
                StartCoroutine(TransitionAndLoad("03_Prologue"));
            }
            else
            {
                SceneManager.LoadScene("03_Prologue");
            }
        }

        private System.Collections.IEnumerator TransitionAndLoad(string targetScene)
        {
            if (visualController != null)
            {
                yield return visualController.FadeToBlackRoutine();
            }
            SceneManager.LoadScene(targetScene);
        }

        private void ShowFallbackConfirmationModal()
        {
            GameObject modalGO = new GameObject("Fallback_ConfirmModal");
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) modalGO.transform.SetParent(canvas.transform, false);

            RectTransform rt = modalGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(620, 320);
            rt.anchoredPosition = Vector2.zero;

            Image bg = modalGO.AddComponent<Image>();
            bg.color = UIDesignTheme.ColorParchment;

            GameObject textGO = new GameObject("Text");
            textGO.transform.SetParent(modalGO.transform, false);
            Text t = textGO.AddComponent<Text>();
            t.text = "¿Comenzar una nueva partida?\nSe perderá el progreso guardado actual.";
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 24;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = UIDesignTheme.ColorTextDark;
            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.anchoredPosition = new Vector2(0f, 40f);
            trt.sizeDelta = new Vector2(560, 120);

            // Confirm Button
            GameObject cfmGO = new GameObject("ConfirmBtn");
            cfmGO.transform.SetParent(modalGO.transform, false);
            Image cfmBg = cfmGO.AddComponent<Image>();
            cfmBg.color = UIDesignTheme.ColorDanger;
            Button cfmBtn = cfmGO.AddComponent<Button>();
            RectTransform cfmRT = cfmGO.GetComponent<RectTransform>();
            cfmRT.anchoredPosition = new Vector2(130f, -80f);
            cfmRT.sizeDelta = new Vector2(180, 55);
            GameObject cfmTextGO = new GameObject("Text");
            cfmTextGO.transform.SetParent(cfmGO.transform, false);
            Text cfmT = cfmTextGO.AddComponent<Text>();
            cfmT.text = "CONFIRMAR";
            cfmT.font = t.font;
            cfmT.alignment = TextAnchor.MiddleCenter;
            cfmT.color = UIDesignTheme.ColorTextLight;
            cfmBtn.onClick.AddListener(() =>
            {
                Destroy(modalGO);
                StartNewGameAndLoad();
            });

            // Cancel Button
            GameObject cclGO = new GameObject("CancelBtn");
            cclGO.transform.SetParent(modalGO.transform, false);
            Image cclBg = cclGO.AddComponent<Image>();
            cclBg.color = UIDesignTheme.ColorWoodBase;
            Button cclBtn = cclGO.AddComponent<Button>();
            RectTransform cclRT = cclGO.GetComponent<RectTransform>();
            cclRT.anchoredPosition = new Vector2(-130f, -80f);
            cclRT.sizeDelta = new Vector2(180, 55);
            GameObject cclTextGO = new GameObject("Text");
            cclTextGO.transform.SetParent(cclGO.transform, false);
            Text cclT = cclTextGO.AddComponent<Text>();
            cclT.text = "CANCELAR";
            cclT.font = t.font;
            cclT.alignment = TextAnchor.MiddleCenter;
            cclT.color = UIDesignTheme.ColorTextLight;
            cclBtn.onClick.AddListener(() => Destroy(modalGO));
        }

        private void OnOptionsClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (optionsPanel != null) optionsPanel.SetActive(true);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
        }

        private void OnCloseOptionsClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (optionsPanel != null) optionsPanel.SetActive(false);
        }

        private void OnCreditsClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (creditsPanel != null) creditsPanel.SetActive(true);
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
        }

        private void OnCloseCreditsClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            if (creditsPanel != null) creditsPanel.SetActive(false);
        }

        private void OnQuitClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            Application.Quit();
        }
    }
}
