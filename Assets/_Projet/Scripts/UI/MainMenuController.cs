using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Network.Registro;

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
        [Tooltip("Selector de ventana/pantalla completa. Si falta, se crea en tiempo de ejecución dentro de optionsPanel.")]
        public Button fullscreenToggleButton;

        [Header("Credits Panel")]
        public GameObject creditsPanel;
        public Button closeCreditsButton;

        [Header("Scene Navigation")]
        public string restaurantSceneName = "02_Restaurant";

        [Header("Visual Controller Integration")]
        public VillaDelChef.UI.MainMenu.MainMenuVisualController visualController;

        private bool sceneTransitionRunning;
#if UNITY_EDITOR
        private System.Action<string> transitionForTests = null;
#endif
        private GameObject sceneErrorModal;
        private static readonly Vector3[] panelCorners = new Vector3[4];
        private Text fullscreenSelectorLabel;

        private void Start()
        {
            Time.timeScale = 1f;
            AudioManager.MenuPaused = false;
            if (VillaDelChef.Phone.CustomRadioManager.Instance != null)
            {
                VillaDelChef.Phone.CustomRadioManager.Instance.StopRadio();
            }
            if (AudioManager.ExistingInstance != null)
            {
                AudioManager.ExistingInstance.EnsureMusicPlaying();
            }
            // Defensive: normal flow is 00_Boot -> 01_MainMenu, but if the menu scene is run directly
            // SaveManager must exist so corrupt/empty saves fall back to a safe default (no Continue).
            if (VillaDelChef.Save.SaveManager.Instance == null)
            {
                var smGO = new GameObject("SaveManager");
                smGO.AddComponent<VillaDelChef.Save.SaveManager>();
            }

#if UNITY_2023_1_OR_NEWER
            if (visualController == null) visualController = FindAnyObjectByType<VillaDelChef.UI.MainMenu.MainMenuVisualController>();
#else
            if (visualController == null) visualController = FindObjectOfType<VillaDelChef.UI.MainMenu.MainMenuVisualController>();
#endif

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
                // Launch requirement: Continuar visible only when there is a valid save.
                continueButton.gameObject.SetActive(canContinue);
                continueButton.interactable = canContinue;
                continueButton.onClick.AddListener(OnContinueClicked);
            }

            if (multiplayerButton != null)
            {
                // Launch 1.0: multiplayer/Chef VS Chef is blocked (not a launch feature).
                multiplayerButton.onClick.RemoveListener(OnMultiplayerClicked);
                multiplayerButton.gameObject.SetActive(false);
                multiplayerButton.interactable = false;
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
                if ((VillaDelChef.Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null) != null)
                {
                    musicVolumeSlider.value = VillaDelChef.Save.SaveManager.Instance.CurrentSave.musicVolume;
                }
                musicVolumeSlider.onValueChanged.AddListener(val =>
                {
                    // A1/A6: el setter es la vía única (escribe SaveData.musicVolume y
                    // marca el guardado sucio). Se elimina la clave legacy del teléfono
                    // para que un PlayerPrefs antiguo no revierta este ajuste al reabrir.
                    if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.SetMusicVolume(val);
                    PlayerPrefs.DeleteKey(PhoneUIController.MusicVolumePrefsKey);
                    PlayerPrefs.Save();
                });
            }
            if (sfxVolumeSlider != null)
            {
                if ((VillaDelChef.Save.SaveManager.Instance is var saveManagerRef3 && saveManagerRef3 != null ? saveManagerRef3.CurrentSave : null) != null)
                {
                    sfxVolumeSlider.value = VillaDelChef.Save.SaveManager.Instance.CurrentSave.sfxVolume;
                }
                sfxVolumeSlider.onValueChanged.AddListener(val =>
                {
                    // A1/A6: ídem música.
                    if (AudioManager.Instance is var audioManagerRef2 && audioManagerRef2 != null) audioManagerRef2.SetSFXVolume(val);
                    PlayerPrefs.DeleteKey(PhoneUIController.SfxVolumePrefsKey);
                    PlayerPrefs.Save();
                });
            }

            if (fpsToggle30Button != null) fpsToggle30Button.onClick.AddListener(() =>
            {
                if (AudioManager.Instance is var audioManagerRef3 && audioManagerRef3 != null) audioManagerRef3.PlayButtonClick();
                Application.targetFrameRate = 30;
                if ((VillaDelChef.Save.SaveManager.Instance is var saveManagerRef5 && saveManagerRef5 != null ? saveManagerRef5 : null) != null)
                {
                    if (saveManagerRef5.CurrentSave != null) saveManagerRef5.CurrentSave.targetFrameRate = 30;
                    saveManagerRef5.MarkDirty();
                }
            });
            if (fpsToggle60Button != null) fpsToggle60Button.onClick.AddListener(() =>
            {
                if (AudioManager.Instance is var audioManagerRef4 && audioManagerRef4 != null) audioManagerRef4.PlayButtonClick();
                Application.targetFrameRate = 60;
                if ((VillaDelChef.Save.SaveManager.Instance is var saveManagerRef6 && saveManagerRef6 != null ? saveManagerRef6 : null) != null)
                {
                    if (saveManagerRef6.CurrentSave != null) saveManagerRef6.CurrentSave.targetFrameRate = 60;
                    saveManagerRef6.MarkDirty();
                }
            });

            if (VillaDelChef.Save.SaveManager.Instance != null && VillaDelChef.Save.SaveManager.Instance.CurrentSave != null)
            {
                int savedFps = VillaDelChef.Save.SaveManager.Instance.CurrentSave.targetFrameRate;
                if (savedFps == 30 || savedFps == 60)
                {
                    Application.targetFrameRate = savedFps;
                }
            }

            ConfigureFullscreenSelector();
        }

        /// <summary>
        /// Modo de ventana alterno: desde ventana se va a pantalla completa y desde cualquier
        /// otro estado se vuelve a ventana (mismo comportamiento que PauseMenuUI).
        /// </summary>
        public static FullScreenMode NextFullscreenMode(FullScreenMode current)
        {
            return current == FullScreenMode.Windowed ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        }

        /// <summary>
        /// Garantiza el selector de ventana/pantalla completa en el panel de opciones y lo deja
        /// cableado una sola vez. El botón puede venir de la escena o crearse aquí (UAT-007).
        /// </summary>
        private void ConfigureFullscreenSelector()
        {
            bool isMobile = Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer;
            if (isMobile)
            {
                if (fullscreenToggleButton != null) fullscreenToggleButton.gameObject.SetActive(false);
                return;
            }
            EnsureFullscreenSelector();
            if (fullscreenToggleButton == null) return;
            fullscreenToggleButton.onClick.RemoveListener(ToggleFullscreenMode);
            fullscreenToggleButton.onClick.AddListener(ToggleFullscreenMode);
            RefreshFullscreenSelectorLabel();
        }

        private void EnsureFullscreenSelector()
        {
            if (fullscreenToggleButton != null || optionsPanel == null) return;

            GameObject btnGO = new GameObject("FullscreenBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(optionsPanel.transform, false);
            RectTransform rt = btnGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(280f, 44f);
            rt.anchoredPosition = new Vector2(0f, -135f);

            Image img = btnGO.GetComponent<Image>();
            img.color = new Color(0.42f, 0.33f, 0.22f, 1f);

            Button btn = btnGO.GetComponent<Button>();
            btn.targetGraphic = img;

            GameObject labelGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGO.transform.SetParent(btnGO.transform, false);
            RectTransform lrt = labelGO.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(8f, 2f);
            lrt.offsetMax = new Vector2(-8f, -2f);
            Text label = labelGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(label, 18, Color.white, true);
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;

            fullscreenSelectorLabel = label;
            fullscreenToggleButton = btn;
        }

        private void ToggleFullscreenMode()
        {
            if (AudioManager.Instance is var audioManagerRef5 && audioManagerRef5 != null) audioManagerRef5.PlayButtonClick();
            FullScreenMode nextMode = NextFullscreenMode(Screen.fullScreenMode);
            if (nextMode == FullScreenMode.Windowed)
            {
                Screen.fullScreenMode = FullScreenMode.Windowed;
                Screen.SetResolution(1280, 720, false);
            }
            else
            {
                // Use currentResolution (display the window is on) instead of Display.main
                // to avoid wrong resolution on multi-monitor setups and editor quirks.
                Resolution native = Screen.currentResolution;
                if (native.width > 0 && native.height > 0)
                    Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
                else
                    Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            }
            RefreshFullscreenSelectorLabel();
        }

        private void RefreshFullscreenSelectorLabel()
        {
            if (fullscreenSelectorLabel == null && fullscreenToggleButton != null)
            {
                fullscreenSelectorLabel = fullscreenToggleButton.GetComponentInChildren<Text>(true);
            }
            if (fullscreenSelectorLabel != null)
            {
                fullscreenSelectorLabel.text = Screen.fullScreenMode == FullScreenMode.Windowed ? "Pantalla completa" : "Modo ventana";
            }
        }

        private void OnPlayClicked()
        {
            if (sceneTransitionRunning) return;
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            bool canContinue = VillaDelChef.Save.SaveManager.Instance != null
                ? VillaDelChef.Save.SaveManager.Instance.CanContinueGame()
                : VillaDelChef.Save.SaveManager.HasSaveFile();

            if (canContinue)
            {
                // Active game exists: prompt for confirmation before wiping progress
                if (confirmNewGamePanel != null)
                {
                    confirmNewGamePanel.SetActive(true);
                    // Gamepad/keyboard: focus the safe option (cancel) by default.
                    SelectUiButton(cancelNewGameBtn, confirmNewGameBtn);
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
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            string targetScene = VillaDelChef.Save.SaveManager.Instance != null 
                ? VillaDelChef.Save.SaveManager.Instance.GetTargetGameplayScene() 
                : restaurantSceneName;
            
            RequestScene(targetScene);
        }

        public void ConfirmNewGame()
        {
            if (sceneTransitionRunning) return;
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            StartNewGameAndLoad();
        }

        public void CancelNewGame()
        {
            if (sceneTransitionRunning) return;
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
            SelectDefaultMainButton();
        }

        public void OnMultiplayerClicked()
        {
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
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
            img.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice") is var spriteRef && spriteRef != null ? spriteRef
                      : Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice"));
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
            if (sceneTransitionRunning) return;
            string targetScene = SceneAvailability.GetInitialGameplayScene();
            if (!CanLoadScene(targetScene)) return;
            if (VillaDelChef.Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null)
            {
                saveManagerRef.StartNewGame();
                if (saveManagerRef.CurrentSave != null)
                {
                    if (musicVolumeSlider != null) musicVolumeSlider.SetValueWithoutNotify(saveManagerRef.CurrentSave.musicVolume);
                    if (sfxVolumeSlider != null) sfxVolumeSlider.SetValueWithoutNotify(saveManagerRef.CurrentSave.sfxVolume);
                }
            }
            ResetStaticAndNoticeStateForNewGame();
            RequestScene(targetScene);
        }

        /// <summary>
        /// Limpia contadores estáticos, pilas de entrada/Escape, órdenes y colas de avisos
        /// de sesiones anteriores antes de cargar una nueva partida.
        /// </summary>
        private static void ResetStaticAndNoticeStateForNewGame()
        {
            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.ClearDayHistory();

            EscapeRouter.ResetForTests();
            UIInputFocusGuard.ReleaseTextFocus();

            if (OrderBoardService.Instance != null)
            {
                OrderBoardService.Instance.ClearAllOrders();
            }
            if (HUDController.Instance != null)
            {
                HUDController.Instance.ClearNotificationQueue();
            }
            if (QuestHUDTrackerUI.Instance != null)
            {
                QuestHUDTrackerUI.Instance.HideRewardToast();
            }
            if (NarrativeBubbleUI.Instance != null)
            {
                NarrativeBubbleUI.Instance.ClearAll();
            }
        }

        private bool CanLoadScene(string sceneName)
        {
            if (SceneAvailability.CanLoad(sceneName)) return true;
            Debug.LogError($"[MainMenuController] Scene '{sceneName}' is unavailable. Check Build Settings before starting a game.", this);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
            ShowSceneLoadError(sceneName);
            return false;
        }

        private void RequestScene(string targetScene)
        {
            if (sceneTransitionRunning || !CanLoadScene(targetScene)) return;
            sceneTransitionRunning = true;
            SetTransitionButtonsInteractable(false);
#if UNITY_EDITOR
            if (!Application.isPlaying && transitionForTests != null)
            {
                transitionForTests(targetScene);
                return;
            }
#endif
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
                SetTransitionButtonsInteractable(true);
                if (visualController != null) yield return visualController.FadeFromBlackRoutine();
                if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
                ShowSceneLoadError(targetScene);
            }
        }

        private void SetTransitionButtonsInteractable(bool interactable)
        {
            if (playButton != null) playButton.interactable = interactable;
            if (continueButton != null)
            {
                bool canContinue = interactable && (VillaDelChef.Save.SaveManager.Instance != null
                    ? VillaDelChef.Save.SaveManager.Instance.CanContinueGame()
                    : VillaDelChef.Save.SaveManager.HasSaveFile());
                continueButton.interactable = canContinue;
            }
            if (optionsButton != null) optionsButton.interactable = interactable;
            if (creditsButton != null) creditsButton.interactable = interactable;
            if (quitButton != null) quitButton.interactable = interactable;
            if (confirmNewGameBtn != null) confirmNewGameBtn.interactable = interactable;
            if (cancelNewGameBtn != null) cancelNewGameBtn.interactable = interactable;
        }

        private void ShowSceneLoadError(string sceneName)
        {
            if (sceneErrorModal != null)
            {
                Destroy(sceneErrorModal);
                sceneErrorModal = null;
            }

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null && visualController != null && visualController.menuButtonsPanel != null)
                canvas = visualController.menuButtonsPanel.GetComponentInParent<Canvas>();
            if (canvas == null)
                canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            Transform modalParent = visualController != null && visualController.menuButtonsPanel != null
                ? visualController.menuButtonsPanel.parent : canvas.transform;

            GameObject modalGO = new GameObject("SceneErrorModal", typeof(RectTransform), typeof(Image));
            modalGO.transform.SetParent(modalParent, false);
            modalGO.transform.SetAsLastSibling();
            sceneErrorModal = modalGO;

            RectTransform rt = modalGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(620f, 280f);
            rt.anchoredPosition = Vector2.zero;

            Image bg = modalGO.GetComponent<Image>();
            bg.color = UIDesignTheme.ColorParchment;

            GameObject textGO = new GameObject("Message", typeof(RectTransform), typeof(Text));
            textGO.transform.SetParent(modalGO.transform, false);
            Text t = textGO.GetComponent<Text>();
            t.text = $"No se pudo cargar la escena '{sceneName}'.\nVerifica Build Settings y vuelve al menú.";
            UIFontHelper.ApplyCozyStyle(t, 20, UIDesignTheme.ColorTextDark, false);
            t.alignment = TextAnchor.MiddleCenter;
            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.anchoredPosition = new Vector2(0f, 36f);
            trt.sizeDelta = new Vector2(560f, 120f);

            GameObject okGO = new GameObject("OkBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            okGO.transform.SetParent(modalGO.transform, false);
            Image okBg = okGO.GetComponent<Image>();
            okBg.color = UIDesignTheme.ColorWoodBase;
            Button okBtn = okGO.GetComponent<Button>();
            UIFontHelper.SetupButton(okBtn, 1.06f, 0.94f);
            RectTransform okRT = okGO.GetComponent<RectTransform>();
            okRT.anchoredPosition = new Vector2(0f, -72f);
            okRT.sizeDelta = new Vector2(180f, 52f);

            GameObject okTextGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            okTextGO.transform.SetParent(okGO.transform, false);
            Text okT = okTextGO.GetComponent<Text>();
            okT.text = "VOLVER";
            UIFontHelper.ApplyCozyStyle(okT, 18, UIDesignTheme.ColorTextDark, true);
            okT.alignment = TextAnchor.MiddleCenter;
            StretchLabel(okT);

            okBtn.onClick.AddListener(() =>
            {
                if (sceneErrorModal == modalGO) sceneErrorModal = null;
                if (Application.isPlaying) Destroy(modalGO);
                else DestroyImmediate(modalGO);
                SelectDefaultMainButton();
            });
            SelectUiButton(okBtn);
        }

        private bool menuHiddenForModal;

        private void Update()
        {
            // Android back button is mapped to Escape. Close modals first; at root exit on mobile.
            if (EscapeRouter.TryConsume(EscapePriority.Dialog))
                HandleBackPressed();
        }

        private void HandleBackPressed()
        {
            if (sceneTransitionRunning) return;

            if (sceneErrorModal != null && sceneErrorModal.activeSelf)
            {
                GameObject modal = sceneErrorModal;
                sceneErrorModal = null;
                if (Application.isPlaying) Destroy(modal);
                else DestroyImmediate(modal);
                SelectDefaultMainButton();
                return;
            }
            if (optionsPanel != null && optionsPanel.activeSelf)
            {
                OnCloseOptionsClicked();
                return;
            }
            if (creditsPanel != null && creditsPanel.activeSelf)
            {
                OnCloseCreditsClicked();
                return;
            }
            if (confirmNewGamePanel != null && confirmNewGamePanel.activeSelf)
            {
                CancelNewGame();
                return;
            }

            // Android back at menu root: quit cleanly. PC keeps the explicit Salir button.
            if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer)
                OnQuitClicked();
        }

        private void SelectUiButton(Button preferred, Button fallback = null)
        {
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es == null) return;
            Button target = (preferred != null && preferred.gameObject.activeInHierarchy && preferred.IsInteractable()) ? preferred : fallback;
            if (target != null && target.gameObject.activeInHierarchy && target.IsInteractable())
                es.SetSelectedGameObject(target.gameObject);
        }

        private void SelectDefaultMainButton()
        {
            SelectUiButton(continueButton, playButton);
        }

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
                bool restoreFocus = menuHiddenForModal && !modalOpen;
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
                if (restoreFocus && interactive) SelectDefaultMainButton();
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
                if (confirmNewGamePanel == modalGO) confirmNewGamePanel = null;
                if (Application.isPlaying) Destroy(modalGO);
                else DestroyImmediate(modalGO);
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
            cclBtn.onClick.AddListener(() =>
            {
                if (confirmNewGamePanel == modalGO) confirmNewGamePanel = null;
                if (Application.isPlaying) Destroy(modalGO);
                else DestroyImmediate(modalGO);
                SelectDefaultMainButton();
            });

            // Gamepad/keyboard: focus safe action (cancel) when fallback confirm is shown.
            cancelNewGameBtn = cclBtn;
            confirmNewGameBtn = cfmBtn;
            SelectUiButton(cclBtn, cfmBtn);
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
            if (sceneTransitionRunning) return;
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            InstalarInterruptorErrores();
            if (optionsPanel != null) optionsPanel.SetActive(true);
            if (creditsPanel != null) creditsPanel.SetActive(false);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
            SelectUiButton(closeOptionsButton, fullscreenToggleButton);
        }

        /// <summary>Agranda Opciones y le pone abajo controles extra (texto e informes).</summary>
        public void InstalarInterruptorErrores()
        {
            if (optionsPanel == null || optionsPanel.transform.Find("ErrorReportsBtn") != null) return;
            EnsureFullscreenSelector();
            var panel = optionsPanel.transform as RectTransform;
            if (panel == null) return;
            panel.sizeDelta += new Vector2(0f, 170f);
            foreach (RectTransform hijo in panel)
                if (hijo.anchorMin.y == 0.5f && hijo.anchorMax.y == 0.5f)
                    hijo.anchoredPosition += new Vector2(0f, 85f);

            Text explicacion = CrearTextoOpciones(panel, "ErrorReportsDesc", RegistroErrores.Explicacion, 15, new Color(0.20f, 0.12f, 0.08f));
            ColocarEnOpciones(explicacion.rectTransform, -170f, new Vector2(600f, 44f));

            var go = new GameObject("ErrorReportsBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(panel, false);
            ColocarEnOpciones((RectTransform)go.transform, -227f, new Vector2(420f, 44f));
            var fondo = go.GetComponent<Image>();
            var referencia = closeOptionsButton != null ? closeOptionsButton.image : null;
            if (referencia != null)
            {
                fondo.sprite = referencia.sprite;
                fondo.type = referencia.type;
            }
            fondo.color = referencia != null && referencia.sprite != null ? referencia.color : new Color(0.42f, 0.33f, 0.22f);
            Text etiqueta = CrearTextoOpciones(go.transform, "Label", "", 16, Color.white);
            etiqueta.rectTransform.anchorMin = Vector2.zero;
            etiqueta.rectTransform.anchorMax = Vector2.one;
            etiqueta.rectTransform.offsetMin = etiqueta.rectTransform.offsetMax = Vector2.zero;
            System.Action pintar = () => etiqueta.text = "Enviar informes de errores: " + (RegistroErrores.Activo ? "Sí" : "No");
            pintar();
            go.GetComponent<Button>().onClick.AddListener(() =>
            {
                RegistroErrores.Activo = !RegistroErrores.Activo;
                pintar();
            });

            InstalarSelectorTamanoTexto(panel, referencia);
        }

        private void InstalarSelectorTamanoTexto(RectTransform panel, Image referencia)
        {
            if (panel == null || panel.Find("TextScaleBtn") != null) return;

            Text titulo = CrearTextoOpciones(panel, "TextScaleTitle", "Tamaño de letra e interfaz", 15, new Color(0.20f, 0.12f, 0.08f));
            ColocarEnOpciones(titulo.rectTransform, -282f, new Vector2(420f, 28f));

            var go = new GameObject("TextScaleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(panel, false);
            ColocarEnOpciones((RectTransform)go.transform, -322f, new Vector2(420f, 44f));
            var fondo = go.GetComponent<Image>();
            if (referencia != null)
            {
                fondo.sprite = referencia.sprite;
                fondo.type = referencia.type;
            }
            fondo.color = referencia != null && referencia.sprite != null ? referencia.color : new Color(0.42f, 0.33f, 0.22f);

            Text etiqueta = CrearTextoOpciones(go.transform, "Label", "", 16, Color.white);
            etiqueta.rectTransform.anchorMin = Vector2.zero;
            etiqueta.rectTransform.anchorMax = Vector2.one;
            etiqueta.rectTransform.offsetMin = etiqueta.rectTransform.offsetMax = Vector2.zero;
            System.Action pintar = () =>
            {
                string modo = UIFontHelper.IsVeryLargeTextEnabled() ? "Muy grande"
                    : (UIFontHelper.IsLargeTextEnabled() ? "Grande" : "Normal");
                etiqueta.text = "Tamaño: " + modo;
            };
            pintar();
            go.GetComponent<Button>().onClick.AddListener(() =>
            {
                if (!UIFontHelper.IsLargeTextEnabled())
                    UIFontHelper.SetLargeTextEnabled(true);
                else if (!UIFontHelper.IsVeryLargeTextEnabled())
                    UIFontHelper.SetVeryLargeTextEnabled(true);
                else
                    UIFontHelper.SetLargeTextEnabled(false);
                pintar();
            });
        }

        private static Text CrearTextoOpciones(Transform padre, string nombre, string texto, int tamano, Color color)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(padre, false);
            var label = go.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(label, tamano, color, true);
            label.text = texto;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        private static void ColocarEnOpciones(RectTransform rt, float y, Vector2 tamano)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = tamano;
            rt.anchoredPosition = new Vector2(0f, y);
        }

        private void OnCloseOptionsClicked()
        {
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            PersistMenuSettings();
            if (optionsPanel != null) optionsPanel.SetActive(false);
            SelectDefaultMainButton();
        }

        /// <summary>
        /// Guarda los ajustes del menú al cerrar Opciones con la misma vía única que usa
        /// PauseMenuUI (SaveManager.SaveGame), sin duplicar la lógica de guardado (UAT-007).
        /// </summary>
        private void PersistMenuSettings()
        {
            if (VillaDelChef.Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.SaveGame();
        }

        private void OnCreditsClicked()
        {
            if (sceneTransitionRunning) return;
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            if (optionsPanel != null && optionsPanel.activeSelf) PersistMenuSettings();
            if (creditsPanel != null) creditsPanel.SetActive(true);
            if (optionsPanel != null) optionsPanel.SetActive(false);
            if (confirmNewGamePanel != null) confirmNewGamePanel.SetActive(false);
            SelectUiButton(closeCreditsButton);
        }

        private void OnCloseCreditsClicked()
        {
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            if (creditsPanel != null) creditsPanel.SetActive(false);
            SelectDefaultMainButton();
        }

        private void OnQuitClicked()
        {
            if (sceneTransitionRunning) return;
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
            if (VillaDelChef.Save.SaveManager.Instance != null && VillaDelChef.Save.SaveManager.Instance.isSaveDirty)
            {
                VillaDelChef.Save.SaveManager.Instance.SaveGame();
            }
            Application.Quit();
        }
    }
}
