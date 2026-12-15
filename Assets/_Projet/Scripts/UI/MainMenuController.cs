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
        public Button multiplayerButton;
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

        private bool sceneTransitionRunning;
        private static readonly Vector3[] panelCorners = new Vector3[4];

        private void Start()
        {
#if UNITY_2023_1_OR_NEWER
            if (visualController == null) visualController = FindAnyObjectByType<VillaDelChef.UI.MainMenu.MainMenuVisualController>();
#else
            if (visualController == null) visualController = FindObjectOfType<VillaDelChef.UI.MainMenu.MainMenuVisualController>();
#endif

            if (multiplayerButton == null && playButton != null)
            {
                multiplayerButton = CreateFallbackMultiplayerButton();
            }

            Button[] buttons = { playButton, continueButton, multiplayerButton, optionsButton, creditsButton, quitButton,
                confirmNewGameBtn, cancelNewGameBtn, closeOptionsButton, closeCreditsButton,
                fpsToggle30Button, fpsToggle60Button };
            foreach (Button button in buttons)
            {
                if (button == null) continue;
                var feedback = button.GetComponent<MainMenu.JuicyButton>();
                if (feedback == null) feedback = button.gameObject.AddComponent<MainMenu.JuicyButton>();
                feedback.playClickSound = false; // The callbacks already play one click.
            }
            StartCoroutine(CleanLabelsAfterStyling(buttons));
            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);

            if (continueButton != null)
            {
                bool canContinue = VillaDelChef.Save.SaveManager.Instance != null 
                    ? VillaDelChef.Save.SaveManager.Instance.CanContinueGame() 
                    : VillaDelChef.Save.SaveManager.HasSaveFile();
                continueButton.interactable = canContinue;
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            if (multiplayerButton != null)
            {
                multiplayerButton.onClick.RemoveListener(OnMultiplayerClicked);
                multiplayerButton.onClick.AddListener(OnMultiplayerClicked);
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
            if (sceneTransitionRunning) return;
            AudioManager.Instance?.PlayButtonClick();
            bool canContinue = VillaDelChef.Save.SaveManager.Instance != null
                ? VillaDelChef.Save.SaveManager.Instance.CanContinueGame()
                : VillaDelChef.Save.SaveManager.HasSaveFile();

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
            if (sceneTransitionRunning || (continueButton != null && !continueButton.IsInteractable())) return;
            AudioManager.Instance?.PlayButtonClick();
            string targetScene = VillaDelChef.Save.SaveManager.Instance != null 
                ? VillaDelChef.Save.SaveManager.Instance.GetTargetGameplayScene() 
                : restaurantSceneName;
            
            RequestScene(targetScene);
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

        public void OnMultiplayerClicked()
        {
            AudioManager.Instance?.PlayButtonClick();
            VillaDelChef.UI.Multiplayer.MultiplayerLobbyUI.ShowLobby();
        }

        private Button CreateFallbackMultiplayerButton()
        {
            Transform parent = playButton.transform.parent;
            RectTransform parentRt = parent as RectTransform;
            if (parentRt != null && parentRt.sizeDelta.y < 495f)
            {
                parentRt.sizeDelta = new Vector2(parentRt.sizeDelta.x, 500f);
                // Reacomodar botones en columna limpia sin solapes (paso 62px)
                SetAnchoredY(continueButton, 158f);
                SetAnchoredY(playButton, 96f);
                SetAnchoredY(optionsButton, -28f);
                SetAnchoredY(creditsButton, -90f);
                SetAnchoredY(quitButton, -152f);
            }

            GameObject btnGO = new GameObject("MultiplayerBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(parent, false);

            int index = playButton != null ? playButton.transform.GetSiblingIndex() + 1 : 0;
            btnGO.transform.SetSiblingIndex(index);

            RectTransform rt = btnGO.GetComponent<RectTransform>();
            RectTransform playRt = playButton.GetComponent<RectTransform>();
            rt.anchorMin = playRt != null ? playRt.anchorMin : new Vector2(0.5f, 0.5f);
            rt.anchorMax = playRt != null ? playRt.anchorMax : new Vector2(0.5f, 0.5f);
            rt.pivot = playRt != null ? playRt.pivot : new Vector2(0.5f, 0.5f);
            rt.sizeDelta = playRt != null ? new Vector2(playRt.sizeDelta.x, 52f) : new Vector2(310f, 52f);
            rt.anchoredPosition = new Vector2(0f, 34f);

            Image img = btnGO.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice")
                      ?? Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            if (img.sprite != null) img.type = Image.Type.Sliced;
            img.color = new Color(0.24f, 0.45f, 0.65f, 1f);
            Button btn = btnGO.GetComponent<Button>();
            btn.targetGraphic = img;

            GameObject tGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tGO.transform.SetParent(btnGO.transform, false);
            RectTransform trt = tGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            Text txt = tGO.GetComponent<Text>();
            txt.text = "MULTIJUGADOR";
            UIFontHelper.ApplyCozyStyle(txt, 20, Color.white, true);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;

            UIFontHelper.SetupButton(btn, 1.06f, 0.94f);
            return btn;
        }

        private static void SetAnchoredY(Button btn, float y)
        {
            if (btn == null) return;
            RectTransform rt = btn.GetComponent<RectTransform>();
            if (rt != null) rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y);
        }

        private void StartNewGameAndLoad()
        {
            if (sceneTransitionRunning || !CanLoadScene("03_Prologue")) return;
            VillaDelChef.Save.SaveManager.Instance?.StartNewGame();
            RequestScene("03_Prologue");
        }

        private bool CanLoadScene(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName)) return true;
            Debug.LogError($"[MainMenuController] Scene '{sceneName}' is unavailable. Check Build Settings before starting a game.", this);
            return false;
        }

        private void RequestScene(string targetScene)
        {
            if (sceneTransitionRunning || !CanLoadScene(targetScene)) return;
            sceneTransitionRunning = true;
            StartCoroutine(TransitionAndLoad(targetScene));
        }

        private System.Collections.IEnumerator TransitionAndLoad(string targetScene)
        {
            if (visualController != null) yield return visualController.FadeToBlackRoutine();
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(targetScene); }
            catch (System.Exception error)
            {
                Debug.LogException(error, this);
            }
            if (operation != null) yield return operation;
            else
            {
                sceneTransitionRunning = false;
                if (visualController != null) yield return visualController.FadeFromBlackRoutine();
            }
        }

        private bool menuHiddenForModal;

        private void LateUpdate()
        {
            FitModal(optionsPanel);
            FitModal(creditsPanel);
            FitModal(confirmNewGamePanel);
            if (visualController != null && visualController.menuButtonsCanvasGroup != null)
            {
                bool modalOpen = (optionsPanel != null && optionsPanel.activeSelf) ||
                    (creditsPanel != null && creditsPanel.activeSelf) ||
                    (confirmNewGamePanel != null && confirmNewGamePanel.activeSelf);
                if (modalOpen)
                {
                    visualController.menuButtonsCanvasGroup.alpha = 0;
                    menuHiddenForModal = true;
                }
                else if (menuHiddenForModal)
                {
                    visualController.menuButtonsCanvasGroup.alpha = 1;
                    menuHiddenForModal = false;
                }
                bool interactive = !sceneTransitionRunning && !modalOpen && visualController.IsMenuRevealed &&
                    visualController.menuButtonsCanvasGroup.alpha >= 0.99f;
                visualController.menuButtonsCanvasGroup.interactable = interactive;
                visualController.menuButtonsCanvasGroup.blocksRaycasts = interactive;
            }
        }

        private static void FitModal(GameObject panel)
        {
            if (panel == null || !panel.activeInHierarchy) return;
            var rect = panel.transform as RectTransform;
            var parent = rect != null ? rect.parent as RectTransform : null;
            if (parent == null) return;
            bool portrait = Screen.height > Screen.width;
            float fit = Mathf.Min(portrait ? float.PositiveInfinity : 1f,
                Mathf.Max(1f, parent.rect.width - 48f) * (portrait ? 0.92f : 1f) / Mathf.Max(1f, rect.rect.width),
                Mathf.Max(1f, parent.rect.height - 48f) * (portrait ? 0.85f : 1f) / Mathf.Max(1f, rect.rect.height));
            rect.localScale = Vector3.one * fit;
            ClampPanelToParent(rect, 24f);
        }

        internal static void ClampPanelToParent(RectTransform panel, float padding, float topPaddingExtra = 0f)
        {
            var parent = panel.parent as RectTransform;
            if (parent == null) return;
            panel.GetWorldCorners(panelCorners);
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            foreach (Vector3 corner in panelCorners)
            {
                Vector2 local = parent.InverseTransformPoint(corner);
                min = Vector2.Min(min, local);
                max = Vector2.Max(max, local);
            }
            Rect bounds = parent.rect;
            Vector2 delta = Vector2.zero;
            if (min.x < bounds.xMin + padding) delta.x += bounds.xMin + padding - min.x;
            if (max.x + delta.x > bounds.xMax - padding) delta.x += bounds.xMax - padding - max.x - delta.x;
            if (min.y < bounds.yMin + padding) delta.y += bounds.yMin + padding - min.y;
            float topLimit = bounds.yMax - padding - topPaddingExtra;
            if (max.y + delta.y > topLimit) delta.y += topLimit - max.y - delta.y;
            panel.anchoredPosition += delta;
        }

        private void ShowFallbackConfirmationModal()
        {
            if (confirmNewGamePanel != null) { confirmNewGamePanel.SetActive(true); return; }
            GameObject modalGO = new GameObject("Fallback_ConfirmModal");
            confirmNewGamePanel = modalGO;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null && visualController != null && visualController.menuButtonsPanel != null)
                canvas = visualController.menuButtonsPanel.GetComponentInParent<Canvas>();
            if (canvas == null) { Destroy(modalGO); return; }
            Transform modalParent = visualController != null && visualController.menuButtonsPanel != null
                ? visualController.menuButtonsPanel.parent : canvas.transform;
            modalGO.transform.SetParent(modalParent, false);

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
            UIFontHelper.ApplyCozyStyle(t, 22, UIDesignTheme.ColorTextDark, false);
            t.alignment = TextAnchor.MiddleCenter;
            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.anchoredPosition = new Vector2(0f, 40f);
            trt.sizeDelta = new Vector2(560, 120);

            // Confirm Button
            GameObject cfmGO = new GameObject("ConfirmBtn");
            cfmGO.transform.SetParent(modalGO.transform, false);
            Image cfmBg = cfmGO.AddComponent<Image>();
            cfmBg.color = UIDesignTheme.ColorDanger;
            Button cfmBtn = cfmGO.AddComponent<Button>();
            UIFontHelper.SetupButton(cfmBtn, 1.06f, 0.94f);
            RectTransform cfmRT = cfmGO.GetComponent<RectTransform>();
            cfmRT.anchoredPosition = new Vector2(130f, -80f);
            cfmRT.sizeDelta = new Vector2(180, 55);
            GameObject cfmTextGO = new GameObject("Text");
            cfmTextGO.transform.SetParent(cfmGO.transform, false);
            Text cfmT = cfmTextGO.AddComponent<Text>();
            cfmT.text = "CONFIRMAR";
            UIFontHelper.ApplyCozyStyle(cfmT, 18, UIDesignTheme.ColorTextDark, true);
            cfmT.alignment = TextAnchor.MiddleCenter;
            StretchLabel(cfmT);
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
            UIFontHelper.SetupButton(cclBtn, 1.06f, 0.94f);
            RectTransform cclRT = cclGO.GetComponent<RectTransform>();
            cclRT.anchoredPosition = new Vector2(-130f, -80f);
            cclRT.sizeDelta = new Vector2(180, 55);
            GameObject cclTextGO = new GameObject("Text");
            cclTextGO.transform.SetParent(cclGO.transform, false);
            Text cclT = cclTextGO.AddComponent<Text>();
            cclT.text = "CANCELAR";
            UIFontHelper.ApplyCozyStyle(cclT, 18, UIDesignTheme.ColorTextDark, true);
            cclT.alignment = TextAnchor.MiddleCenter;
            StretchLabel(cclT);
            cclBtn.onClick.AddListener(() => Destroy(modalGO));
        }

        private static void StretchLabel(Text label)
        {
            label.fontSize = 18;
            label.raycastTarget = false;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(8, 4);
            label.rectTransform.offsetMax = new Vector2(-8, -4);
        }

        private System.Collections.IEnumerator CleanLabelsAfterStyling(Button[] buttons)
        {
            // The existing juice controller applies its labels during Start, which may
            // run after this controller. Clean once after that styling has completed.
            yield return null;
            foreach (Button button in buttons)
            {
                if (button == null) continue;
                foreach (Text label in button.GetComponentsInChildren<Text>(true))
                    label.text = System.Text.RegularExpressions.Regex.Replace(label.text,
                        @"[\p{Cs}\p{So}\uFE0F]", "").Trim();
            }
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
