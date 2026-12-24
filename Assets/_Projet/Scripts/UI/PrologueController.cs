using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Controlador del Prólogo y Creación de Identidad del Jugador (Fase 7).
    /// Flujo:
    /// 0. Presentación de Don Mateo (mentor y objetivo).
    /// 1. Narrador: "¿Cómo te llamas?" (Validación nombre 1-20 chars).
    /// 2. Selector de Protagonista con preview casual (rnormal).
    /// 3. Confirmación obligatoria de personaje permanente.
    /// 4. Elección de Uniforme de Cocina: CHEF NEGRO vs CHEF BLANCO.
    /// 5. Guardado e ingreso al restaurante (02_Restaurant).
    /// </summary>
    public class PrologueController : MonoBehaviour
    {
        public static PrologueController Instance { get; private set; }

        public static event System.Action<int> OnStepChanged;

        [Header("Screens / Steps")]
        public GameObject mentorIntroPanel;
        public GameObject nameInputPanel;
        public GameObject characterSelectPanel;
        public GameObject confirmCharacterPanel;
        public GameObject outfitSelectPanel;
        public GameObject welcomeStoryPanel;

        [Header("HUD Overlay (Always Visible)")]
        public Button skipIntroBtn;
        public Text stepIndicatorText;

        [Header("0. Mentor Intro (Don Mateo)")]
        public Image mentorPortraitImage;
        public Text mentorTitleText;
        public Text mentorBodyText;
        public Button mentorContinueBtn;

        [Header("1. Name Input")]
        public InputField nameInputField;
        public Button submitNameBtn;
        public Text nameErrorText;

        [Header("2. Character Selection (rnormal)")]
        public Image characterPreviewImage;
        public Text characterNameText;
        public Text characterPositionText;
        public Text characterLoreText;
        public Button prevCharacterBtn;
        public Button nextCharacterBtn;
        public Button selectCharacterBtn;
        public Button backFromCharacterBtn;

        [Header("3. Confirmation Modal")]
        public Text confirmPromptText;
        public Button confirmCharacterBtn;
        public Button backToSelectionBtn;

        [Header("4. Outfit Selection")]
        public Image blackUniformPreviewImage;
        public Image whiteUniformPreviewImage;
        public Button chooseBlackOutfitBtn;
        public Button chooseWhiteOutfitBtn;
        public Button backFromOutfitBtn;
        public Text outfitErrorText;

        [Header("5. Welcome Story Outro")]
        public Text welcomeStoryText;
        public Button enterRestaurantBtn;
        public Button backFromWelcomeBtn;

        [Header("Navigation")]
        public string restaurantSceneName = "02_Restaurant";

        private List<CharacterSO> availableCharacters = new List<CharacterSO>();
        private readonly List<string> availableCharacterIds = new List<string>();
        private int currentCharacterIndex = 0;
        private int currentStep = 0;
        private string validatedPlayerName = "Chef";
        private CharacterSO selectedCharacter;
        private CharacterOutfit selectedOutfit = CharacterOutfit.ChefBlack;
        private bool outfitConfirmedThisSession = false;
        private bool isEnteringRestaurant = false;
        private int lastAdvanceFrame = -1;
        private PrologueVisualController visual;
        private Text entryErrorText;
        private bool skipConfirmationArmed;
        private float skipConfirmationDeadline;
        internal const float SkipConfirmationSeconds = 3f;
        internal const string SkipConfirmLabel = "¿Seguro?";
#if UNITY_EDITOR
        private System.Action<string> transitionForTests;
#endif

        public CharacterSO SelectedCharacter => selectedCharacter;
        public CharacterOutfit SelectedOutfit => selectedOutfit;
        public bool OutfitConfirmedThisSession => outfitConfirmedThisSession;
        public int CurrentStep => currentStep;
        public bool IsEnteringRestaurant => isEnteringRestaurant;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    foreach (var candidate in root.GetComponentsInChildren<PrologueVisualController>())
                    {
                        if (!candidate.enabled || !candidate.gameObject.activeInHierarchy) continue;
                        if (visual == null) visual = candidate;
                        else
                        {
                            candidate.enabled = false;
                            Destroy(candidate);
                        }
                    }
                }
                if (visual == null) visual = gameObject.AddComponent<PrologueVisualController>();
                visual.prologueController = this;
            }
            else if (Instance != this)
            {
                Destroy(this);
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            AudioManager.MenuPaused = false;
            var manager = SaveManager.Instance;
            var save = manager != null ? manager.SaveData : null;
            if (save != null && save.prologueCompleted)
            {
                isEnteringRestaurant = true;
                if (!save.hasStartedGame)
                {
                    save.hasStartedGame = true;
                    manager.SaveGame();
                }
                TransitionToTargetScene(manager.GetTargetGameplayScene(), immediate: true);
                if (isEnteringRestaurant) return;
                // Si la transición falla, continuar con inicialización normal para no congelar la pantalla.
            }

            LoadAvailableCharacters();
            EnsureEnhancedUIElements();
            ApplyCanonicalTexts();
            HookUIEvents();
            if (visual != null) visual.BeginPrologue();

            int targetStep = 0;
            if (save != null)
            {
                if (!string.IsNullOrEmpty(save.playerName))
                {
                    validatedPlayerName = save.playerName;
                    if (nameInputField != null) nameInputField.text = save.playerName;
                }

                if (!string.IsNullOrEmpty(save.selectedPlayerCharacterID))
                {
                    int carouselCount = GetCarouselCount();
                    for (int i = 0; i < carouselCount; i++)
                    {
                        if (string.Equals(GetCarouselCharacterId(i), save.selectedPlayerCharacterID, System.StringComparison.OrdinalIgnoreCase))
                        {
                            currentCharacterIndex = i;
                            PreloadCarouselWindow(i);
                            selectedCharacter = EnsureCarouselCharacterLoaded(i);
                            break;
                        }
                    }
                }

                selectedOutfit = save.selectedChefOutfit;

                if (selectedCharacter != null && UsesStreetClothesOnly(selectedCharacter))
                {
                    bool shouldPersistStreetClothes = save.selectedChefOutfit != CharacterOutfit.Normal ||
                                                      save.prologueStep == 4;
                    selectedOutfit = CharacterOutfit.Normal;
                    save.selectedChefOutfit = CharacterOutfit.Normal;
                    if (save.prologueStep >= 4)
                    {
                        save.prologueStep = 5;
                    }
                    if (shouldPersistStreetClothes)
                    {
                        SaveManager.Instance.SaveGame();
                    }
                }

                // Resolución centralizada y determinista del paso al reanudar (Fase 7.0.4)
                targetStep = ResolveResumeStep(save, selectedCharacter);
                Debug.Log($"[PrologueController] Reanudando prólogo en paso resuelto: {targetStep}.");

                outfitConfirmedThisSession = (targetStep == 5);
            }

            ShowStep(targetStep);
        }

        private void Update()
        {
            if (isEnteringRestaurant) return;
            if (Time.frameCount == lastAdvanceFrame) return;

            if (EscapeRouter.IsEscapePressedThisFrame())
            {
                if (UIInputFocusGuard.IsTextInputFocused && currentStep == 1)
                {
                    UIInputFocusGuard.ReleaseTextFocus();
                }
                lastAdvanceFrame = Time.frameCount;
                HandleBackPressed();
                return;
            }

            if (UIInputFocusGuard.IsTextInputFocused && currentStep == 1) return;

            if (skipConfirmationArmed && Time.unscaledTime >= skipConfirmationDeadline)
            {
                ResetSkipConfirmation();
            }

            bool skipPressed = false;
            try { skipPressed = Input.GetKeyDown(KeyCode.JoystickButton7); }
            catch (System.InvalidOperationException) { }
#if ENABLE_INPUT_SYSTEM
            var gamepad = UnityEngine.InputSystem.Gamepad.current;
            if (gamepad != null && gamepad.startButton.wasPressedThisFrame) skipPressed = true;
#endif
            if (skipPressed)
            {
                lastAdvanceFrame = Time.frameCount;
                OnSkipIntroPressed();
                return;
            }

            bool isNarrativeStep = (currentStep == 0 || currentStep == 5);
            if (!isNarrativeStep) return;

            bool advanceKey = Input.GetKeyDown(KeyCode.Return) ||
                              Input.GetKeyDown(KeyCode.KeypadEnter) ||
                              Input.GetKeyDown(KeyCode.Space) ||
                              Input.GetButtonDown("Submit") ||
                              Input.GetKeyDown(KeyCode.JoystickButton0);

#if ENABLE_INPUT_SYSTEM
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null && pad.buttonSouth.wasPressedThisFrame)
            {
                advanceKey = true;
            }
#endif

            // El EventSystem procesa Submit en Volver o Saltar intro. No avanzar/entrar también desde Update.
            if (advanceKey && EventSystem.current != null)
            {
                var selectedGO = EventSystem.current.currentSelectedGameObject;
                if ((currentStep == 5 && backFromWelcomeBtn != null && selectedGO == backFromWelcomeBtn.gameObject) ||
                    (skipIntroBtn != null && selectedGO == skipIntroBtn.gameObject))
                {
                    return;
                }
            }

            bool tapAnywhere = false;
            if (Input.GetMouseButtonDown(0))
            {
                tapAnywhere = !IsPointerOverAnyButton();
            }
            else if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                tapAnywhere = !IsPointerOverAnyButton();
            }

            if (advanceKey || tapAnywhere)
            {
                lastAdvanceFrame = Time.frameCount;
                if (currentStep == 0)
                {
                    OnMentorContinue();
                }
                else if (currentStep == 5)
                {
                    OnEnterRestaurant();
                }
            }
        }

        /// <summary>
        /// Maneja el botón Atrás de Android / Escape en el prólogo sin saltar la intro:
        /// retrocede paso a paso o vuelve al menú principal desde el paso 0.
        /// </summary>
        public void HandleBackPressed()
        {
            if (isEnteringRestaurant) return;

            switch (currentStep)
            {
                case 5:
                case 4:
                    OnBackToCharacterPicker();
                    break;
                case 3:
                    OnBackToCharacterSelection();
                    break;
                case 2:
                    OnBackToNameInput();
                    break;
                case 1:
                    PlayButtonClickSFX();
                    ShowStep(0);
                    break;
                case 0:
                default:
                    if (SceneAvailability.CanLoad("01_MainMenu"))
                    {
                        PlayButtonClickSFX();
                        UIInputFocusGuard.ReleaseTextFocus();
                        Time.timeScale = 1f;
                        AudioManager.MenuPaused = false;
                        // LoadScene termina en el siguiente frame. Bloquear Saltar.
                        isEnteringRestaurant = true;
                        TransitionToTargetScene("01_MainMenu", immediate: true);
                    }
                    break;
            }
        }

        private static bool IsPointerOverAnyButton()
        {
            var es = EventSystem.current;
            if (es == null) return false;

            var pointerData = new PointerEventData(es)
            {
                position = Input.touchCount > 0 ? (Vector2)Input.GetTouch(0).position : (Vector2)Input.mousePosition
            };
            var results = new List<RaycastResult>();
            es.RaycastAll(pointerData, results);
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].gameObject != null && results[i].gameObject.GetComponentInParent<Button>() != null)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Resuelve de forma pura y determinista a qué paso del prólogo debe reanudar la partida.
        /// Si no hay guardado o el paso es 0, inicia en la carta de Don Mateo (paso 0).
        /// Si el prólogo ya está completado, retorna 5.
        /// Si el paso guardado es 5 pero el uniforme guardado no está completo para el personaje actual,
        /// FORZAR retorno a paso 4 para que el jugador elija explícitamente un uniforme disponible (Fase 7.0.4 — Secciones 4–6).
        /// </summary>
        public static int ResolveResumeStep(SaveData save, CharacterSO selectedChar)
        {
            if (save == null)
            {
                return 0;
            }

            if (save.prologueCompleted)
            {
                return 5;
            }

            if (save.prologueStep <= 0)
            {
                return 0;
            }

            if (save.prologueStep == 1)
            {
                return 1;
            }

            int step = Mathf.Clamp(save.prologueStep, 1, 5);

            if (step >= 2 && string.IsNullOrEmpty(save.playerName))
            {
                return 1;
            }

            if (step >= 4 && selectedChar == null)
            {
                return 2;
            }

            if (step == 5)
            {
                if (selectedChar == null) return 2;

                if (!selectedChar.HasCompleteOutfit(save.selectedChefOutfit))
                {
                    Debug.LogWarning($"[PrologueController] El uniforme guardado '{save.selectedChefOutfit}' ya no está completo para '{selectedChar.characterID}'. Forzando regreso al Paso 4 para selección explícita.");
                    return 4;
                }
            }

            return step;
        }

        /// <summary>
        /// Valida de forma estricta si es seguro ingresar al restaurante sin corromper la identidad ni guardar atuendos inválidos.
        /// Elimina cualquier fallback silencioso hacia 'alex' cuando el personaje es nulo o inconsistente (Fase 7.0.4 — Secciones 8–10).
        /// </summary>
        public static bool CanEnterRestaurant(SaveData save, CharacterSO selectedChar, CharacterOutfit outfit, out string reason)
        {
            if (save == null)
            {
                reason = "SaveData nulo.";
                return false;
            }

            if (selectedChar == null)
            {
                reason = "Ningún personaje seleccionado (selectedCharacter es null).";
                return false;
            }

            if (save.playerCharacterLocked)
            {
                if (string.IsNullOrEmpty(save.selectedPlayerCharacterID))
                {
                    reason = "Partida bloqueada sin ID de personaje registrado en guardado.";
                    return false;
                }

                if (!save.selectedPlayerCharacterID.Equals(selectedChar.characterID, System.StringComparison.OrdinalIgnoreCase))
                {
                    reason = $"Discrepancia de identidad: Personaje bloqueado es '{save.selectedPlayerCharacterID}' pero se intentó ingresar con '{selectedChar.characterID}'.";
                    return false;
                }
            }

            if (!selectedChar.HasCompleteOutfit(outfit))
            {
                reason = $"El personaje '{selectedChar.characterID}' no posee el uniforme '{outfit}' completo.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        public static bool HasCompleteChefOutfit(CharacterSO character)
        {
            return character != null &&
                   (character.HasCompleteOutfit(CharacterOutfit.ChefBlack) ||
                    character.HasCompleteOutfit(CharacterOutfit.ChefWhite));
        }

        public static bool UsesStreetClothesOnly(CharacterSO character)
        {
            return character != null &&
                   character.HasCompleteOutfit(CharacterOutfit.Normal) &&
                   !HasCompleteChefOutfit(character);
        }

        private void LoadAvailableCharacters()
        {
            availableCharacters.Clear();
            availableCharacterIds.Clear();

            var playerIds = VillaDelChef.Characters.CharacterCatalog.GetIds(VillaDelChef.Characters.CharacterFilter.Player);
            var save = SaveManager.ExistingInstance?.SaveData;
            bool resumeJuan = save != null && save.playerCharacterLocked &&
                string.Equals(save.selectedPlayerCharacterID, "juan", System.StringComparison.OrdinalIgnoreCase);
            for (int i = 0; i < playerIds.Count; i++)
            {
                string id = playerIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                // Conservar la identidad de partidas antiguas sin ofrecer a Juan en partidas nuevas.
                if (!resumeJuan && string.Equals(id, "juan", System.StringComparison.OrdinalIgnoreCase)) continue;
                availableCharacterIds.Add(id);
                availableCharacters.Add(null);
            }

            // Fallback si no hay ScriptableObjects aún creados en tiempo de ejecución
            if (availableCharacters.Count == 0)
            {
                Debug.LogWarning("[PrologueController] No se encontraron CharacterSO en Resources/Characters. Se creará fallback temporal.");
                var fallback = ScriptableObject.CreateInstance<CharacterSO>();
                fallback.characterID = "alex";
                fallback.displayName = "Alex";
                availableCharacterIds.Add(fallback.characterID);
                availableCharacters.Add(fallback);
            }
            else
            {
                PreloadCarouselWindow(currentCharacterIndex);
            }
        }

        private int GetCarouselCount()
        {
            int charCount = availableCharacters != null ? availableCharacters.Count : 0;
            int idCount = availableCharacterIds != null ? availableCharacterIds.Count : 0;
            return Mathf.Max(charCount, idCount);
        }

        private string GetCarouselCharacterId(int index)
        {
            if (index < 0) return null;
            if (availableCharacterIds != null && index < availableCharacterIds.Count &&
                !string.IsNullOrEmpty(availableCharacterIds[index]))
            {
                return availableCharacterIds[index];
            }
            if (availableCharacters != null && index < availableCharacters.Count &&
                availableCharacters[index] != null &&
                !string.IsNullOrEmpty(availableCharacters[index].characterID))
            {
                return availableCharacters[index].characterID;
            }
            return null;
        }

        public static bool IsCarouselCharacterComplete(CharacterSO character)
        {
            return character != null &&
                   character.selectableAsPlayer &&
                   character.HasCompleteOutfit(CharacterOutfit.Normal);
        }

        private CharacterSO EnsureCarouselCharacterLoaded(int index)
        {
            int count = GetCarouselCount();
            if (count == 0) return null;
            int safeIndex = WrapCharacterIndex(index, count);
            if (availableCharacters == null) availableCharacters = new List<CharacterSO>();
            if (safeIndex < availableCharacters.Count && availableCharacters[safeIndex] != null)
            {
                bool hasCatalogId = availableCharacterIds != null &&
                                    safeIndex < availableCharacterIds.Count &&
                                    !string.IsNullOrEmpty(availableCharacterIds[safeIndex]);
                // Si el slot fue poblado manualmente sin ID en catálogo (p. ej. fallback o tests),
                // conservar la referencia para que UpdateCharacterDisplay pueda mostrarlo o diagnosticar su preview.
                if (!hasCatalogId || IsCarouselCharacterComplete(availableCharacters[safeIndex]))
                {
                    return availableCharacters[safeIndex];
                }
                availableCharacters[safeIndex] = null;
            }
            if (safeIndex < 0 || safeIndex >= availableCharacterIds.Count) return null;

            string id = availableCharacterIds[safeIndex];
            if (string.IsNullOrEmpty(id)) return null;
            CharacterSO ch = VillaDelChef.Characters.CharacterCatalog.Load(id);
            if (!IsCarouselCharacterComplete(ch))
            {
                if (ch != null)
                {
                    Debug.LogError($"[PrologueController] Se omitio '{ch.characterID}' del selector porque su preview o animator Normal no esta completo.");
                }
                availableCharacterIds.RemoveAt(safeIndex);
                if (safeIndex < availableCharacters.Count)
                {
                    availableCharacters.RemoveAt(safeIndex);
                }
                if (availableCharacterIds.Count > 0)
                {
                    currentCharacterIndex = WrapCharacterIndex(safeIndex, availableCharacterIds.Count);
                    return EnsureCarouselCharacterLoaded(currentCharacterIndex);
                }
                return null;
            }
            while (availableCharacters.Count <= safeIndex)
            {
                availableCharacters.Add(null);
            }
            availableCharacters[safeIndex] = ch;
            return ch;
        }

        private void PreloadCarouselWindow(int centerIndex)
        {
            int count = GetCarouselCount();
            if (count == 0) return;

            int center = WrapCharacterIndex(centerIndex, count);
            int prev = WrapCharacterIndex(center - 1, count);
            int next = WrapCharacterIndex(center + 1, count);

            EnsureCarouselCharacterLoaded(center);
            if (prev != center) EnsureCarouselCharacterLoaded(prev);
            if (next != center && next != prev) EnsureCarouselCharacterLoaded(next);

            var keepIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            string centerId = GetCarouselCharacterId(center);
            string prevId = GetCarouselCharacterId(prev);
            string nextId = GetCarouselCharacterId(next);
            if (!string.IsNullOrEmpty(centerId)) keepIds.Add(centerId);
            if (!string.IsNullOrEmpty(prevId)) keepIds.Add(prevId);
            if (!string.IsNullOrEmpty(nextId)) keepIds.Add(nextId);
            if (selectedCharacter != null && !string.IsNullOrEmpty(selectedCharacter.characterID))
            {
                keepIds.Add(selectedCharacter.characterID);
            }

            bool releasedAny = false;
            int charCount = availableCharacters != null ? availableCharacters.Count : 0;
            for (int i = 0; i < count; i++)
            {
                if (i == center || i == prev || i == next) continue;
                // Solo descargar slots respaldados por ID en catalogo; si availableCharacters fue poblado
                // manualmente sin availableCharacterIds, anularlo destruiria la referencia sin forma de recargar.
                if (i < charCount && availableCharacters[i] != null &&
                    i < availableCharacterIds.Count && !string.IsNullOrEmpty(availableCharacterIds[i]))
                {
                    availableCharacters[i] = null;
                    releasedAny = true;
                }
            }

            if (releasedAny || VillaDelChef.Characters.CharacterCatalog.CachedCount > keepIds.Count)
            {
                VillaDelChef.Characters.CharacterCatalog.ReleaseAllExcept(keepIds);
            }
        }

        private void HookUIEvents()
        {
            if (skipIntroBtn != null)
            {
                skipIntroBtn.onClick.RemoveListener(SkipIntro);
                skipIntroBtn.onClick.RemoveListener(OnSkipIntroPressed);
                skipIntroBtn.onClick.AddListener(OnSkipIntroPressed);
            }
            if (mentorContinueBtn != null)
            {
                mentorContinueBtn.onClick.RemoveListener(OnMentorContinue);
                mentorContinueBtn.onClick.AddListener(OnMentorContinue);
            }
            if (submitNameBtn != null)
            {
                submitNameBtn.onClick.RemoveListener(OnSubmitName);
                submitNameBtn.onClick.AddListener(OnSubmitName);
            }
            if (nameInputField != null)
            {
                nameInputField.characterLimit = 20;
                nameInputField.onSubmit.RemoveListener(OnNameFieldSubmit);
                nameInputField.onSubmit.AddListener(OnNameFieldSubmit);
                nameInputField.onEndEdit.RemoveListener(OnNameFieldEndEdit);
                nameInputField.onEndEdit.AddListener(OnNameFieldEndEdit);
            }
            if (prevCharacterBtn != null)
            {
                prevCharacterBtn.onClick.RemoveListener(OnPrevCharacter);
                prevCharacterBtn.onClick.AddListener(OnPrevCharacter);
            }
            if (nextCharacterBtn != null)
            {
                nextCharacterBtn.onClick.RemoveListener(OnNextCharacter);
                nextCharacterBtn.onClick.AddListener(OnNextCharacter);
            }
            if (selectCharacterBtn != null)
            {
                selectCharacterBtn.onClick.RemoveListener(OnSelectCharacterClicked);
                selectCharacterBtn.onClick.AddListener(OnSelectCharacterClicked);
            }
            if (backFromCharacterBtn != null)
            {
                backFromCharacterBtn.onClick.RemoveListener(OnBackToNameInput);
                backFromCharacterBtn.onClick.AddListener(OnBackToNameInput);
            }
            if (confirmCharacterBtn != null)
            {
                confirmCharacterBtn.onClick.RemoveListener(OnConfirmCharacter);
                confirmCharacterBtn.onClick.AddListener(OnConfirmCharacter);
            }
            if (backToSelectionBtn != null)
            {
                backToSelectionBtn.onClick.RemoveListener(OnBackToCharacterSelection);
                backToSelectionBtn.onClick.AddListener(OnBackToCharacterSelection);
            }
            if (chooseBlackOutfitBtn != null)
            {
                chooseBlackOutfitBtn.onClick.RemoveAllListeners();
                chooseBlackOutfitBtn.onClick.AddListener(() => OnOutfitChosen(CharacterOutfit.ChefBlack));
            }
            if (chooseWhiteOutfitBtn != null)
            {
                chooseWhiteOutfitBtn.onClick.RemoveAllListeners();
                chooseWhiteOutfitBtn.onClick.AddListener(() => OnOutfitChosen(CharacterOutfit.ChefWhite));
            }
            if (backFromOutfitBtn != null)
            {
                backFromOutfitBtn.onClick.RemoveListener(OnBackToCharacterPicker);
                backFromOutfitBtn.onClick.AddListener(OnBackToCharacterPicker);
            }
            if (enterRestaurantBtn != null)
            {
                enterRestaurantBtn.onClick.RemoveListener(OnEnterRestaurant);
                enterRestaurantBtn.onClick.AddListener(OnEnterRestaurant);
            }
            if (backFromWelcomeBtn != null)
            {
                backFromWelcomeBtn.onClick.RemoveListener(OnBackToCharacterPicker);
                backFromWelcomeBtn.onClick.AddListener(OnBackToCharacterPicker);
            }
        }

        private void OnNameFieldSubmit(string _)
        {
            OnSubmitName();
        }

        private void OnNameFieldEndEdit(string _)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                OnSubmitName();
            }
        }

        public void ShowStep(int step)
        {
            // El primer paso puede venir de una redirección fallida en Start.
            if (entryErrorText != null && lastAdvanceFrame >= 0)
                entryErrorText.transform.parent.gameObject.SetActive(false);
            ResetSkipConfirmation();
            currentStep = step;
            lastAdvanceFrame = Time.frameCount;

            if (mentorIntroPanel != null) mentorIntroPanel.SetActive(step == 0);
            if (nameInputPanel != null) nameInputPanel.SetActive(step == 1);
            if (characterSelectPanel != null) characterSelectPanel.SetActive(step == 2);
            if (confirmCharacterPanel != null) confirmCharacterPanel.SetActive(step == 3);
            if (outfitSelectPanel != null) outfitSelectPanel.SetActive(step == 4);
            if (welcomeStoryPanel != null) welcomeStoryPanel.SetActive(step == 5);

            if (stepIndicatorText != null)
            {
                stepIndicatorText.text = step <= 0 ? "Presentación" : $"Paso {Mathf.Clamp(step, 1, 5)} de 5";
            }

            if (skipIntroBtn != null)
            {
                skipIntroBtn.gameObject.SetActive(true);
                skipIntroBtn.transform.SetAsLastSibling();
            }

            if (step == 0)
            {
                UpdateMentorIntroDisplay();
                SetEventSystemFocus(mentorContinueBtn != null ? mentorContinueBtn.gameObject : null);
            }
            else if (step == 1)
            {
                if (nameInputField != null)
                {
                    nameInputField.Select();
                    nameInputField.ActivateInputField();
                }
                else
                {
                    SetEventSystemFocus(submitNameBtn != null ? submitNameBtn.gameObject : null);
                }
            }
            else if (step == 2)
            {
                UpdateCharacterDisplay();
                SetEventSystemFocus(selectCharacterBtn != null ? selectCharacterBtn.gameObject : null);
            }
            else if (step == 3)
            {
                SetEventSystemFocus(confirmCharacterBtn != null ? confirmCharacterBtn.gameObject : null);
            }
            else if (step == 4)
            {
                UpdateOutfitDisplay();
                GameObject focusTarget = null;
                if (chooseBlackOutfitBtn != null && chooseBlackOutfitBtn.interactable) focusTarget = chooseBlackOutfitBtn.gameObject;
                else if (chooseWhiteOutfitBtn != null && chooseWhiteOutfitBtn.interactable) focusTarget = chooseWhiteOutfitBtn.gameObject;
                else if (backFromOutfitBtn != null) focusTarget = backFromOutfitBtn.gameObject;
                SetEventSystemFocus(focusTarget);
            }
            else if (step == 5)
            {
                if (enterRestaurantBtn != null) enterRestaurantBtn.gameObject.SetActive(true);
                UpdateWelcomeStoryDisplay();
                SetEventSystemFocus(enterRestaurantBtn != null ? enterRestaurantBtn.gameObject : null);
            }

            VillaDelChef.Core.GameEvents.SafeInvokeAction(OnStepChanged, step, nameof(OnStepChanged));
        }

        private static void SetEventSystemFocus(GameObject target)
        {
            if (target == null || !target.activeInHierarchy) return;
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(target);
            }
        }

        private static void PlayButtonClickSFX()
        {
            var audio = AudioManager.ExistingInstance;
            if (audio != null)
            {
                audio.PlayButtonClick();
            }
        }

        // ==========================================
        // SALTAR INTRO (SIEMPRE VISIBLE)
        // ==========================================
        /// <summary>
        /// Manejador de botón/teclado/mando con doble confirmación para evitar saltos accidentales.
        /// SkipIntro() permanece como salto directo para pruebas existentes.
        /// </summary>
        public void OnSkipIntroPressed()
        {
            if (isEnteringRestaurant) return;
            if (!skipConfirmationArmed)
            {
                ArmSkipConfirmation();
                return;
            }

            if (Time.unscaledTime > skipConfirmationDeadline)
            {
                ArmSkipConfirmation();
                return;
            }

            ResetSkipConfirmation();
            SkipIntro();
        }

        private void ArmSkipConfirmation()
        {
            skipConfirmationArmed = true;
            skipConfirmationDeadline = Time.unscaledTime + SkipConfirmationSeconds;
            SetButtonText(skipIntroBtn, SkipConfirmLabel);
        }

        internal void ResetSkipConfirmation()
        {
            skipConfirmationArmed = false;
            SetButtonText(skipIntroBtn, "Saltar intro");
        }

        public void SkipIntro()
        {
            if (isEnteringRestaurant) return;
            ResetSkipConfirmation();
            UIInputFocusGuard.ReleaseTextFocus();
            Time.timeScale = 1f;
            AudioManager.MenuPaused = false;
            if (skipIntroBtn != null) skipIntroBtn.interactable = false;
            PlayButtonClickSFX();

            if (string.IsNullOrWhiteSpace(validatedPlayerName) || validatedPlayerName == "Chef")
            {
                string fieldName = nameInputField != null ? nameInputField.text.Trim() : string.Empty;
                if (!string.IsNullOrEmpty(fieldName))
                {
                    validatedPlayerName = fieldName.Length > 20 ? fieldName.Substring(0, 20) : fieldName;
                }
                else
                {
                    validatedPlayerName = "Chef";
                }
            }

            if (GetCarouselCount() == 0)
            {
                LoadAvailableCharacters();
            }

            var save = SaveManager.Instance != null ? SaveManager.Instance.SaveData : null;
            bool locked = save != null && save.playerCharacterLocked;
            if (locked && selectedCharacter != null &&
                !string.Equals(selectedCharacter.characterID, save.selectedPlayerCharacterID, System.StringComparison.OrdinalIgnoreCase))
            {
                selectedCharacter = null;
            }

            if (!HasPlayableOutfit(selectedCharacter))
            {
                int count = GetCarouselCount();
                for (int i = 0; i < count; i++)
                {
                    string candidateId = GetCarouselCharacterId(i);
                    if (locked &&
                        !string.Equals(candidateId, save.selectedPlayerCharacterID, System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    var candidate = EnsureCarouselCharacterLoaded(i);
                    if (candidate == null) continue;
                    if (locked &&
                        !string.Equals(candidate.characterID, save.selectedPlayerCharacterID, System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (HasPlayableOutfit(candidate))
                    {
                        selectedCharacter = candidate;
                        currentCharacterIndex = i;
                        break;
                    }
                }
            }

            if (!HasPlayableOutfit(selectedCharacter))
            {
                ShowStep(4);
                if (outfitErrorText == null || !outfitErrorText.isActiveAndEnabled)
                    ShowEntryError("No hay un atuendo disponible para tu personaje. Pulsa Volver para elegir otro.");
                if (skipIntroBtn != null) skipIntroBtn.interactable = true;
                return;
            }

            if (!selectedCharacter.HasCompleteOutfit(selectedOutfit) ||
                (selectedOutfit == CharacterOutfit.Normal && HasCompleteChefOutfit(selectedCharacter)))
            {
                if (selectedCharacter.HasCompleteOutfit(CharacterOutfit.ChefBlack))
                    selectedOutfit = CharacterOutfit.ChefBlack;
                else if (selectedCharacter.HasCompleteOutfit(CharacterOutfit.ChefWhite))
                    selectedOutfit = CharacterOutfit.ChefWhite;
                else
                    selectedOutfit = CharacterOutfit.Normal;
            }

            CompletePrologueAndEnterRestaurant();
            if (!isEnteringRestaurant && skipIntroBtn != null) skipIntroBtn.interactable = true;
        }

        private static bool HasPlayableOutfit(CharacterSO character)
        {
            return character != null && (HasCompleteChefOutfit(character) || character.HasCompleteOutfit(CharacterOutfit.Normal));
        }

        // ==========================================
        // PASO 0: PRESENTACIÓN DE DON MATEO
        // ==========================================
        private void OnMentorContinue()
        {
            if (currentStep != 0) return;
            PlayButtonClickSFX();
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null && SaveManager.Instance.SaveData.prologueStep < 1)
            {
                SaveManager.Instance.SaveData.prologueStep = 1;
                SaveManager.Instance.SaveGame();
            }
            ShowStep(1);
        }

        private void UpdateMentorIntroDisplay()
        {
            if (mentorTitleText != null)
            {
                mentorTitleText.text = "Una carta de Don Mateo";
            }
            if (mentorBodyText != null)
            {
                mentorBodyText.text = "Hola, chef:\n\nSoy Don Mateo, el maestro de esta cocina. Hoy te entrego las llaves.\n\nAtiende con cariño, cocina sin apuro y abre tu propio restaurante.\n\n— Don Mateo";
            }
            if (mentorPortraitImage != null)
            {
                Sprite portrait = LoadMentorPortraitSprite();
                mentorPortraitImage.sprite = portrait;
                mentorPortraitImage.preserveAspect = true;
                mentorPortraitImage.enabled = portrait != null;
            }
        }

        private static Sprite LoadMentorPortraitSprite()
        {
            Sprite s = Resources.Load<Sprite>("UI/chef_mentor_portrait");
            if (s == null) s = Resources.Load<Sprite>("Characters/Player/chef_mentor_portrait");
#if UNITY_EDITOR
            if (s == null) s = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Characters/Player/chef_mentor_portrait.png");
#endif
            return s;
        }

        // ==========================================
        // PASO 1: NOMBRE
        // ==========================================
        private void OnSubmitName()
        {
            if (currentStep != 1) return;
            PlayButtonClickSFX();

            string entered = nameInputField != null ? nameInputField.text.Trim() : "";
            if (string.IsNullOrEmpty(entered))
            {
                if (nameErrorText != null) nameErrorText.text = "Escribe un nombre de 1 a 20 letras.";
                return;
            }

            if (entered.Length > 20)
            {
                entered = entered.Substring(0, 20);
            }

            if (nameErrorText != null) nameErrorText.text = string.Empty;
            validatedPlayerName = entered;

            // Persistencia inmediata del hito
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.playerName = validatedPlayerName;
                SaveManager.Instance.SaveData.prologueStep = 2;
                SaveManager.Instance.SaveGame();
            }

            ShowStep(2);
        }

        // ==========================================
        // PASO 2: PERSONAJE (Preview rnormal)
        // ==========================================
        public static int WrapCharacterIndex(int index, int count)
        {
            if (count <= 0) return 0;
            return ((index % count) + count) % count;
        }

        public static string FormatCharacterPosition(int indexZeroBased, int count)
        {
            if (count <= 0) return "0 / 0";
            int safeIndex = WrapCharacterIndex(indexZeroBased, count);
            return $"{safeIndex + 1} / {count}";
        }

        private void OnPrevCharacter()
        {
            int count = GetCarouselCount();
            if (count == 0) return;
            PlayButtonClickSFX();
            currentCharacterIndex = WrapCharacterIndex(currentCharacterIndex - 1, count);
            UpdateCharacterDisplay();
        }

        private void OnNextCharacter()
        {
            int count = GetCarouselCount();
            if (count == 0) return;
            PlayButtonClickSFX();
            currentCharacterIndex = WrapCharacterIndex(currentCharacterIndex + 1, count);
            UpdateCharacterDisplay();
        }

        private void UpdateCharacterDisplay()
        {
            int count = GetCarouselCount();
            if (count == 0)
            {
                if (characterPositionText != null) characterPositionText.text = FormatCharacterPosition(0, 0);
                if (characterPreviewImage != null)
                {
                    characterPreviewImage.sprite = null;
                    characterPreviewImage.enabled = false;
                }
                return;
            }

            currentCharacterIndex = WrapCharacterIndex(currentCharacterIndex, count);
            PreloadCarouselWindow(currentCharacterIndex);
            var ch = EnsureCarouselCharacterLoaded(currentCharacterIndex);
            if (ch == null)
            {
                if (characterPositionText != null) characterPositionText.text = FormatCharacterPosition(currentCharacterIndex, count);
                if (characterPreviewImage != null)
                {
                    characterPreviewImage.sprite = null;
                    characterPreviewImage.enabled = false;
                }
                return;
            }
            if (characterNameText != null) characterNameText.text = ch.displayName;
            if (characterPositionText != null) characterPositionText.text = FormatCharacterPosition(currentCharacterIndex, count);
            if (characterLoreText != null) characterLoreText.text = string.IsNullOrEmpty(ch.description) ? "Un cocinero con ganas de aprender." : ch.description;

            // Regla oficial: En el selector se muestra la ropa normal (rnormal) sin fallback a chef
            if (characterPreviewImage != null)
            {
                Sprite preview = ch.GetPreviewSprite(CharacterOutfit.Normal, allowCrossOutfitFallback: false);
                characterPreviewImage.sprite = preview;
                characterPreviewImage.preserveAspect = true;
                characterPreviewImage.color = Color.white;
                // R27: nunca dejar una Image con sprite null habilitada (cuadro blanco).
                characterPreviewImage.enabled = preview != null;

                if (preview == null)
                {
                    Debug.LogError($"[PrologueController] El personaje '{ch.characterID}' no tiene preview Normal visible.");
                }
            }
        }

        private void OnSelectCharacterClicked()
        {
            if (GetCarouselCount() == 0) return;
            PlayButtonClickSFX();
            selectedCharacter = EnsureCarouselCharacterLoaded(currentCharacterIndex);
            if (!IsCarouselCharacterComplete(selectedCharacter)) return;

            if (confirmPromptText != null)
            {
                confirmPromptText.text = GetCharacterConfirmationMessage(selectedCharacter);
            }

            ShowStep(3);
        }

        private void OnBackToNameInput()
        {
            PlayButtonClickSFX();
            ShowStep(1);
        }

        public static string GetCharacterConfirmationMessage(CharacterSO character)
        {
            if (character == null) return string.Empty;

            if (UsesStreetClothesOnly(character))
            {
                return $"¿Elegir a <b>{character.displayName}</b>?\n\n" +
                       "Este personaje no tiene ropa de chef. Usará ropa de calle.\n" +
                       "¿Deseas continuar así? No podrás cambiarlo después.";
            }

            return $"¿Elegir a <b>{character.displayName}</b>?\n\n" +
                   "Será tu protagonista en esta partida.\n" +
                   "No podrás cambiarlo después.";
        }

        // ==========================================
        // PASO 3: CONFIRMACIÓN PERMANENTE
        // ==========================================
        private void OnConfirmCharacter()
        {
            PlayButtonClickSFX();
            bool useStreetClothes = UsesStreetClothesOnly(selectedCharacter);

            if (selectedCharacter != null && SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.selectedPlayerCharacterID = selectedCharacter.characterID;
                SaveManager.Instance.SaveData.playerCharacterLocked = true;
                SaveManager.Instance.SaveData.selectedChefOutfit = useStreetClothes
                    ? CharacterOutfit.Normal
                    : selectedOutfit;
                SaveManager.Instance.SaveData.prologueStep = useStreetClothes ? 5 : 4;
                if (useStreetClothes)
                {
                    SaveManager.Instance.SaveData.prologueCompleted = true;
                    SaveManager.Instance.SaveData.hasStartedGame = true;
                }
                SaveManager.Instance.SaveGame();
            }

            if (useStreetClothes)
            {
                selectedOutfit = CharacterOutfit.Normal;
                outfitConfirmedThisSession = true;
                UpdateWelcomeStoryDisplay();
                ShowStep(5);
                return;
            }

            ShowStep(4);
        }

        private void OnBackToCharacterSelection()
        {
            PlayButtonClickSFX();
            ShowStep(2);
        }

        // ==========================================
        // PASO 4: ELECCIÓN DE UNIFORME CHEF
        // ==========================================
        private void UpdateOutfitDisplay()
        {
            if (UsesStreetClothesOnly(selectedCharacter))
            {
                ConfirmOutfitSelection(CharacterOutfit.Normal);
                return;
            }

            bool blackAvailable = selectedCharacter != null && selectedCharacter.HasCompleteOutfit(CharacterOutfit.ChefBlack);
            bool whiteAvailable = selectedCharacter != null && selectedCharacter.HasCompleteOutfit(CharacterOutfit.ChefWhite);

            if (chooseBlackOutfitBtn != null) chooseBlackOutfitBtn.interactable = blackAvailable;
            if (chooseWhiteOutfitBtn != null) chooseWhiteOutfitBtn.interactable = whiteAvailable;

            // Mostrar el sprite de uniforme negro (rnchef) estricto sin fallback cross-outfit
            if (blackUniformPreviewImage != null)
            {
                Sprite blackSprite = blackAvailable
                    ? selectedCharacter.GetPreviewSprite(CharacterOutfit.ChefBlack, allowCrossOutfitFallback: false)
                    : null;
                blackUniformPreviewImage.sprite = blackSprite;
                blackUniformPreviewImage.enabled = blackAvailable && blackSprite != null;
            }

            // Mostrar el sprite de uniforme blanco (rbchef) estricto sin fallback cross-outfit
            if (whiteUniformPreviewImage != null)
            {
                Sprite whiteSprite = whiteAvailable
                    ? selectedCharacter.GetPreviewSprite(CharacterOutfit.ChefWhite, allowCrossOutfitFallback: false)
                    : null;
                whiteUniformPreviewImage.sprite = whiteSprite;
                whiteUniformPreviewImage.enabled = whiteAvailable && whiteSprite != null;
            }

            if (!blackAvailable && !whiteAvailable)
            {
                if (selectedCharacter != null)
                    Debug.LogError($"[PrologueController] El personaje seleccionado '{selectedCharacter.characterID}' no posee ningún uniforme de chef completo.");
                if (outfitErrorText != null)
                {
                    outfitErrorText.text = "Sin atuendo disponible. Pulsa Volver.";
                }
            }
            else if (outfitErrorText != null)
            {
                outfitErrorText.text = string.Empty;
            }
        }

        private void OnBackToCharacterPicker()
        {
            if (isEnteringRestaurant) return;
            PlayButtonClickSFX();
            outfitConfirmedThisSession = false;
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.prologueCompleted = false;
                SaveManager.Instance.SaveData.playerCharacterLocked = false;
                SaveManager.Instance.SaveData.prologueStep = 2;
                SaveManager.Instance.SaveGame();
            }
            ShowStep(2);
        }

        private void OnOutfitChosen(CharacterOutfit outfit)
        {
            if (selectedCharacter == null)
            {
                Debug.LogError("[PrologueController] No se ha seleccionado ningún personaje al elegir uniforme.");
                return;
            }

            if (!selectedCharacter.HasCompleteOutfit(outfit))
            {
                Debug.LogError($"[PrologueController] El personaje '{selectedCharacter.characterID}' no tiene un uniforme completo para '{outfit}'. Selección rechazada.");
                return;
            }

            PlayButtonClickSFX();
            ConfirmOutfitSelection(outfit);
        }

        private void ConfirmOutfitSelection(CharacterOutfit outfit)
        {
            selectedOutfit = outfit;
            outfitConfirmedThisSession = true;

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.selectedChefOutfit = selectedOutfit;
                SaveManager.Instance.SaveData.prologueStep = 5;
                SaveManager.Instance.SaveData.prologueCompleted = true;
                SaveManager.Instance.SaveData.hasStartedGame = true;
                SaveManager.Instance.SaveGame();
            }

            UpdateWelcomeStoryDisplay();
            ShowStep(5);
        }

        private void UpdateWelcomeStoryDisplay()
        {
            if (welcomeStoryText != null)
            {
                string outfitDesc;
                switch (selectedOutfit)
                {
                    case CharacterOutfit.ChefBlack:
                        outfitDesc = "elegante uniforme negro";
                        break;
                    case CharacterOutfit.ChefWhite:
                        outfitDesc = "inmaculado uniforme blanco";
                        break;
                    default:
                        outfitDesc = "ropa de calle";
                        break;
                }
                welcomeStoryText.text = $"¡Bienvenido a Villa del Chef, <b>{validatedPlayerName}</b>!\n\nCon tu {outfitDesc}, la cocina ya es tuya.\n\nPrepara los fogones, planifica tus compras y abre tu propio restaurante cuando estés listo.";
            }
        }

        // ==========================================
        // PASO 5: INGRESO AL JUEGO Y GUARDADO
        // ==========================================
        private void OnEnterRestaurant()
        {
            if (isEnteringRestaurant) return;
            PlayButtonClickSFX();
            CompletePrologueAndEnterRestaurant();
        }

        private void CompletePrologueAndEnterRestaurant()
        {
            if (isEnteringRestaurant) return;

            var saveData = SaveManager.Instance != null ? SaveManager.Instance.SaveData : null;

            // Validación estricta sin fallback silencioso a "alex" (Fase 7.0.4 — Secciones 8–10)
            if (!CanEnterRestaurant(saveData, selectedCharacter, selectedOutfit, out string failureReason))
            {
                Debug.LogError($"[PrologueController] No se puede ingresar al restaurante: {failureReason}. Abortando ingreso.");
                ShowEntryError(failureReason);
                return;
            }

            isEnteringRestaurant = true;
            UIInputFocusGuard.ReleaseTextFocus();
            Time.timeScale = 1f;
            AudioManager.MenuPaused = false;
            if (enterRestaurantBtn != null) enterRestaurantBtn.interactable = false;
            if (backFromWelcomeBtn != null) backFromWelcomeBtn.interactable = false;
            if (skipIntroBtn != null) skipIntroBtn.interactable = false;

            saveData.playerName = validatedPlayerName;
            saveData.selectedPlayerCharacterID = selectedCharacter.characterID;
            saveData.selectedChefOutfit = selectedOutfit;
            saveData.playerCharacterLocked = true;
            saveData.prologueCompleted = true;
            saveData.hasStartedGame = true;
            saveData.currentSceneName = restaurantSceneName;
            saveData.prologueStep = 5;
            saveData.restaurantOpen = false; // REGLA OFICIAL: El restaurante inicia CERRADO tras el prólogo
            SaveManager.Instance.SaveGame();

            TransitionToTargetScene(restaurantSceneName);
        }

        internal void ResetEntryStateForRetry()
        {
            isEnteringRestaurant = false;
            if (enterRestaurantBtn != null)
            {
                // Sin panel de bienvenida, el botón independiente permite reintentar la carga.
                enterRestaurantBtn.gameObject.SetActive(currentStep == 5 || welcomeStoryPanel == null);
                enterRestaurantBtn.interactable = true;
            }
            if (backFromWelcomeBtn != null) backFromWelcomeBtn.interactable = true;
            if (skipIntroBtn != null) skipIntroBtn.interactable = true;
        }

        private void ShowEntryError(string reason)
        {
            if (currentStep == 5 && welcomeStoryText != null && welcomeStoryText.isActiveAndEnabled)
            {
                welcomeStoryText.text = reason + "\n\nPulsa Volver para elegir de nuevo.";
                return;
            }

            // Aviso común fuera de los paneles, incluso durante la presentación de Don Mateo.
            if (entryErrorText == null)
            {
                var banner = new GameObject("EntryError", typeof(RectTransform), typeof(Image));
                banner.transform.SetParent(transform, false);
                var background = banner.GetComponent<Image>();
                background.color = UIDesignTheme.ColorWoodDark;
                background.raycastTarget = false;
                var rt = background.rectTransform;
                rt.anchorMin = new Vector2(0.04f, 0f);
                rt.anchorMax = new Vector2(0.96f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(0f, 72f);

                var label = new GameObject("Reason", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(rt, false);
                entryErrorText = label.GetComponent<Text>();
                entryErrorText.rectTransform.anchorMin = Vector2.zero;
                entryErrorText.rectTransform.anchorMax = Vector2.one;
                entryErrorText.rectTransform.sizeDelta = new Vector2(-20f, 0f);
                entryErrorText.alignment = TextAnchor.MiddleCenter;
                UIFontHelper.ApplyCozyStyle(entryErrorText, 24, Color.white);
                entryErrorText.raycastTarget = false;
                entryErrorText.resizeTextForBestFit = true;
                entryErrorText.resizeTextMinSize = 16;
                entryErrorText.resizeTextMaxSize = 24;
            }
            entryErrorText.text = reason;
            entryErrorText.transform.parent.gameObject.SetActive(true);
        }

        private void TransitionToTargetScene(string targetScene, bool immediate = false)
        {
            if (string.IsNullOrEmpty(targetScene)) targetScene = restaurantSceneName;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                transitionForTests?.Invoke(targetScene);
                return;
            }
#endif
            if (!immediate && visual != null && visual.isActiveAndEnabled)
            {
                visual.TransitionToScene(targetScene);
            }
            else
            {
                string safeTarget = ResolveLoadableSceneName(targetScene, restaurantSceneName);
                if (string.IsNullOrEmpty(safeTarget))
                {
                    Debug.LogWarning($"[PrologueController] No se encontró escena cargable para '{targetScene}'. Se cancela la transición.");
                    ResetEntryStateForRetry();
                    ShowEntryError("No se pudo abrir la escena destino. Reintenta.");
                    return;
                }
                SceneManager.LoadScene(safeTarget);
            }
        }

        private static string ResolveLoadableSceneName(string requestedScene, string fallbackScene)
        {
            if (SceneAvailability.CanLoad(requestedScene)) return requestedScene;
            if (!string.IsNullOrEmpty(fallbackScene) &&
                !string.Equals(requestedScene, fallbackScene, System.StringComparison.OrdinalIgnoreCase) &&
                SceneAvailability.CanLoad(fallbackScene))
            {
                return fallbackScene;
            }
            const string menuScene = "01_MainMenu";
            if (!string.Equals(requestedScene, menuScene, System.StringComparison.OrdinalIgnoreCase) &&
                SceneAvailability.CanLoad(menuScene))
            {
                return menuScene;
            }
            return null;
        }

        // ==========================================
        // CONSTRUCCIÓN Y CALIBRACIÓN DE UI (MEJORAS 1, 2, 5, 6, 11)
        // ==========================================
        internal void EnsureEnhancedUIElements()
        {
            if (skipIntroBtn == null)
            {
                skipIntroBtn = CreatePrologueButton(
                    transform,
                    "SkipIntroBtn",
                    "Saltar intro",
                    new Vector2(1f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(-28f, -24f),
                    new Vector2(210f, 60f),
                    new Color(0.361f, 0.220f, 0.118f, 0.95f),
                    Color.white);
            }

            if (stepIndicatorText == null)
            {
                var stepGO = new GameObject("StepIndicator", typeof(RectTransform), typeof(Text));
                stepGO.transform.SetParent(transform, false);
                var rt = stepGO.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0f, 1f);
                rt.anchoredPosition = new Vector2(28f, -28f);
                rt.sizeDelta = new Vector2(260f, 44f);
                stepIndicatorText = stepGO.GetComponent<Text>();
                stepIndicatorText.alignment = TextAnchor.MiddleLeft;
                UIFontHelper.ApplyCozyStyle(stepIndicatorText, 24, Color.white, true);
            }

            if (mentorIntroPanel == null)
            {
                BuildMentorIntroPanel();
            }

            if (backFromCharacterBtn == null && characterSelectPanel != null)
            {
                backFromCharacterBtn = CreatePrologueButton(
                    characterSelectPanel.transform,
                    "BackFromCharBtn",
                    "Volver",
                    new Vector2(0f, 0f),
                    new Vector2(0f, 0f),
                    new Vector2(0f, 0f),
                    new Vector2(36f, 28f),
                    new Vector2(170f, 64f),
                    UIDesignTheme.ColorWoodBase,
                    Color.white);
            }

            if (backFromOutfitBtn == null && outfitSelectPanel != null)
            {
                backFromOutfitBtn = CreatePrologueButton(
                    outfitSelectPanel.transform,
                    "BackFromOutfitBtn",
                    "Volver",
                    new Vector2(0f, 0f),
                    new Vector2(0f, 0f),
                    new Vector2(0f, 0f),
                    new Vector2(36f, 24f),
                    new Vector2(170f, 64f),
                    UIDesignTheme.ColorWoodBase,
                    Color.white);
            }

            if (backFromWelcomeBtn == null && welcomeStoryPanel != null)
            {
                backFromWelcomeBtn = CreatePrologueButton(
                    welcomeStoryPanel.transform, "BackFromWelcomeBtn", "Volver",
                    Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(28f, 56f),
                    new Vector2(170f, 68f), UIDesignTheme.ColorWoodBase, Color.white);
            }

            if (outfitErrorText == null && outfitSelectPanel != null)
            {
                var errGO = new GameObject("OutfitErrorText", typeof(RectTransform), typeof(Text));
                errGO.transform.SetParent(outfitSelectPanel.transform, false);
                var rt = errGO.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.anchoredPosition = new Vector2(0f, 26f);
                rt.sizeDelta = new Vector2(560f, 52f);
                outfitErrorText = errGO.GetComponent<Text>();
                outfitErrorText.alignment = TextAnchor.MiddleCenter;
                outfitErrorText.horizontalOverflow = HorizontalWrapMode.Wrap;
                UIFontHelper.ApplyCozyStyle(outfitErrorText, 24, UIDesignTheme.ColorDanger, false);
            }

            EnsureCharacterPositionText();

            EnforceTouchButtonSizes();
            ConfigureButtonNavigation();
        }

        private void EnsureCharacterPositionText()
        {
            if (characterPositionText != null)
            {
                EnforceCharacterPositionTextStyle();
                return;
            }

            Transform parent = null;
            Vector2 anchorMin = new Vector2(0.5f, 1f);
            Vector2 anchorMax = new Vector2(0.5f, 1f);
            Vector2 pivot = new Vector2(0.5f, 1f);
            Vector2 anchoredPosition = new Vector2(0f, -120f);
            Vector2 size = new Vector2(160f, 30f);
            TextAnchor alignment = TextAnchor.MiddleCenter;

            if (characterNameText != null)
            {
                parent = characterNameText.transform.parent;
                RectTransform nameRt = characterNameText.rectTransform;
                anchorMin = nameRt.anchorMin;
                anchorMax = nameRt.anchorMax;
                pivot = nameRt.pivot;
                // En la misma línea del nombre, a la derecha: debajo del nombre se montaba sobre la descripción (feedback del dueño 2026-12-24).
                float nameWidth = Mathf.Max(300f, nameRt.sizeDelta.x);
                anchoredPosition = nameRt.anchoredPosition + new Vector2(nameWidth * 0.5f - 20f, 0f);
                size = new Vector2(90f, Mathf.Max(30f, nameRt.sizeDelta.y));
                alignment = TextAnchor.MiddleRight;
            }
            else if (characterSelectPanel != null)
            {
                parent = characterSelectPanel.transform;
            }

            if (parent == null) return;

            var go = new GameObject("CharacterPositionText", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;

            characterPositionText = go.GetComponent<Text>();
            characterPositionText.alignment = alignment;
            characterPositionText.raycastTarget = false;
            UIFontHelper.ApplyCozyStyle(characterPositionText, 18, Color.white, true);
            EnforceCharacterPositionTextStyle();

            if (characterNameText != null)
            {
                go.transform.SetSiblingIndex(characterNameText.transform.GetSiblingIndex() + 1);
            }
        }

        private void EnforceCharacterPositionTextStyle()
        {
            if (characterPositionText == null) return;
            if (characterPositionText.fontSize < 16) characterPositionText.fontSize = 16;
            characterPositionText.raycastTarget = false;
        }

        private void BuildMentorIntroPanel()
        {
            mentorIntroPanel = new GameObject("Step0_MentorIntroPanel", typeof(RectTransform), typeof(Image));
            mentorIntroPanel.transform.SetParent(transform, false);
            var panelRT = mentorIntroPanel.GetComponent<RectTransform>();
            panelRT.anchorMin = new Vector2(0.5f, 0.5f);
            panelRT.anchorMax = new Vector2(0.5f, 0.5f);
            panelRT.pivot = new Vector2(0.5f, 0.5f);
            panelRT.sizeDelta = new Vector2(820f, 540f);

            var panelImg = mentorIntroPanel.GetComponent<Image>();
            Sprite parchment = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (parchment == null) parchment = Resources.Load<Sprite>("UI/ui_parchment_9slice");
            if (parchment != null)
            {
                panelImg.sprite = parchment;
                panelImg.type = Image.Type.Sliced;
                panelImg.color = Color.white;
            }
            else
            {
                panelImg.color = new Color(UIDesignTheme.ColorParchment.r, UIDesignTheme.ColorParchment.g, UIDesignTheme.ColorParchment.b, 0.97f);
            }

            var portraitGO = new GameObject("MentorPortrait", typeof(RectTransform), typeof(Image));
            portraitGO.transform.SetParent(mentorIntroPanel.transform, false);
            var pRT = portraitGO.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0f, 0.5f);
            pRT.anchorMax = new Vector2(0f, 0.5f);
            pRT.pivot = new Vector2(0f, 0.5f);
            pRT.anchoredPosition = new Vector2(44f, 18f);
            pRT.sizeDelta = new Vector2(160f, 160f);
            mentorPortraitImage = portraitGO.GetComponent<Image>();
            mentorPortraitImage.raycastTarget = false;
            mentorPortraitImage.preserveAspect = true;
            mentorPortraitImage.enabled = false; // R27: se habilita en UpdateMentorIntroDisplay cuando hay sprite.

            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGO.transform.SetParent(mentorIntroPanel.transform, false);
            var tRT = titleGO.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0.5f, 1f);
            tRT.anchorMax = new Vector2(0.5f, 1f);
            tRT.pivot = new Vector2(0.5f, 1f);
            tRT.anchoredPosition = new Vector2(0f, -34f);
            tRT.sizeDelta = new Vector2(720f, 56f);
            mentorTitleText = titleGO.GetComponent<Text>();
            mentorTitleText.alignment = TextAnchor.MiddleCenter;
            mentorTitleText.text = "Una carta de Don Mateo";
            UIFontHelper.ApplyCozyStyle(mentorTitleText, 36, UIDesignTheme.ColorTextDark, false);

            var bodyGO = new GameObject("Body", typeof(RectTransform), typeof(Text));
            bodyGO.transform.SetParent(mentorIntroPanel.transform, false);
            var bRT = bodyGO.GetComponent<RectTransform>();
            bRT.anchorMin = new Vector2(0f, 0.5f);
            bRT.anchorMax = new Vector2(1f, 0.5f);
            bRT.pivot = new Vector2(0.5f, 0.5f);
            bRT.offsetMin = new Vector2(228f, -110f);
            bRT.offsetMax = new Vector2(-44f, 120f);
            mentorBodyText = bodyGO.GetComponent<Text>();
            mentorBodyText.alignment = TextAnchor.MiddleLeft;
            mentorBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            mentorBodyText.lineSpacing = 1.15f;
            mentorBodyText.text = "Hola, chef:\n\nSoy Don Mateo, el maestro de esta cocina. Hoy te entrego las llaves.\n\nAtiende con cariño, cocina sin apuro y abre tu propio restaurante.\n\n— Don Mateo";
            UIFontHelper.ApplyCozyStyle(mentorBodyText, 24, UIDesignTheme.ColorTextDark, false);

            mentorContinueBtn = CreatePrologueButton(
                mentorIntroPanel.transform,
                "MentorContinueBtn",
                "Empezar ▶",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 34f),
                new Vector2(260f, 68f),
                UIDesignTheme.ColorSuccess,
                Color.white);

            mentorIntroPanel.SetActive(false);
        }

        private static Button CreatePrologueButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 size,
            Color bgColor,
            Color textColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            img.color = bgColor;
            img.raycastTarget = true;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var txtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGO.transform.SetParent(go.transform, false);
            var txtRT = txtGO.GetComponent<RectTransform>();
            txtRT.anchorMin = Vector2.zero;
            txtRT.anchorMax = Vector2.one;
            txtRT.offsetMin = new Vector2(10f, 4f);
            txtRT.offsetMax = new Vector2(-10f, -4f);

            var txt = txtGO.GetComponent<Text>();
            txt.text = label;
            txt.alignment = TextAnchor.MiddleCenter;
            UIFontHelper.ApplyCozyStyle(txt, 24, textColor, true);

            return btn;
        }

        private void EnforceTouchButtonSizes()
        {
            EnforceMinSize(prevCharacterBtn, 96f, 96f);
            EnforceMinSize(nextCharacterBtn, 96f, 96f);
            EnforceMinSize(chooseBlackOutfitBtn, 280f, 64f);
            EnforceMinSize(chooseWhiteOutfitBtn, 280f, 64f);
            EnforceMinSize(backFromCharacterBtn, 160f, 64f);
            EnforceMinSize(backFromOutfitBtn, 160f, 64f);
            EnforceMinSize(submitNameBtn, 240f, 64f);
            EnforceMinSize(selectCharacterBtn, 260f, 64f);
            EnforceMinSize(confirmCharacterBtn, 200f, 64f);
            EnforceMinSize(backToSelectionBtn, 180f, 64f);
            EnforceMinSize(enterRestaurantBtn, 300f, 68f);
        }

        private static void EnforceMinSize(Button btn, float minWidth, float minHeight)
        {
            if (btn == null) return;
            var rt = btn.GetComponent<RectTransform>();
            if (rt == null) return;
            Vector2 s = rt.sizeDelta;
            if (s.x < minWidth) s.x = minWidth;
            if (s.y < minHeight) s.y = minHeight;
            rt.sizeDelta = s;
        }

        private void ConfigureButtonNavigation()
        {
            if (enterRestaurantBtn != null && backFromWelcomeBtn != null)
            {
                enterRestaurantBtn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit, selectOnLeft = backFromWelcomeBtn, selectOnUp = skipIntroBtn
                };
                backFromWelcomeBtn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit, selectOnRight = enterRestaurantBtn, selectOnUp = skipIntroBtn
                };
            }

            if (prevCharacterBtn != null && nextCharacterBtn != null && selectCharacterBtn != null)
            {
                prevCharacterBtn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnRight = nextCharacterBtn,
                    selectOnDown = selectCharacterBtn
                };
                nextCharacterBtn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = prevCharacterBtn,
                    selectOnDown = selectCharacterBtn
                };
                selectCharacterBtn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = nextCharacterBtn,
                    selectOnLeft = backFromCharacterBtn
                };
                if (backFromCharacterBtn != null)
                {
                    backFromCharacterBtn.navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        selectOnUp = prevCharacterBtn,
                        selectOnRight = selectCharacterBtn
                    };
                }
            }

            if (confirmCharacterBtn != null && backToSelectionBtn != null)
            {
                confirmCharacterBtn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = backToSelectionBtn,
                    selectOnRight = backToSelectionBtn
                };
                backToSelectionBtn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = confirmCharacterBtn,
                    selectOnRight = confirmCharacterBtn
                };
            }

            if (chooseBlackOutfitBtn != null && chooseWhiteOutfitBtn != null)
            {
                chooseBlackOutfitBtn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnRight = chooseWhiteOutfitBtn,
                    selectOnDown = backFromOutfitBtn
                };
                chooseWhiteOutfitBtn.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnLeft = chooseBlackOutfitBtn,
                    selectOnDown = backFromOutfitBtn
                };
                if (backFromOutfitBtn != null)
                {
                    backFromOutfitBtn.navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        selectOnUp = chooseBlackOutfitBtn
                    };
                }
            }
        }

        internal void ApplyCanonicalTexts()
        {
            if (nameInputPanel != null)
            {
                SetChildText(nameInputPanel.transform, "Title", "¡Hola, chef!");
                SetChildText(nameInputPanel.transform, "Prompt", "¿Cómo te llamas?");
                if (nameInputField != null && nameInputField.placeholder is Text placeholderTxt)
                {
                    placeholderTxt.text = "Escribe tu nombre…";
                }
                SetButtonText(submitNameBtn, "Continuar ▶");
            }

            if (characterSelectPanel != null)
            {
                SetChildText(characterSelectPanel.transform, "Title", "Elige tu personaje");
                SetChildText(characterSelectPanel.transform, "Subtitle", "Así te verán tus clientes.");
                SetButtonText(selectCharacterBtn, "Elegir este chef ▶");
                SetButtonText(backFromCharacterBtn, "Volver");
            }

            if (confirmCharacterPanel != null)
            {
                SetChildText(confirmCharacterPanel.transform, "Title", "Confirmar personaje");
                SetButtonText(confirmCharacterBtn, "Confirmar");
                SetButtonText(backToSelectionBtn, "Volver");
            }

            if (outfitSelectPanel != null)
            {
                SetChildText(outfitSelectPanel.transform, "Title", "¿Qué uniforme usarás?");
                SetChildText(outfitSelectPanel.transform, "Subtitle", "Elige cómo empezar tu primer día en la cocina.");
                SetButtonText(chooseBlackOutfitBtn, "Elegir negro");
                SetButtonText(chooseWhiteOutfitBtn, "Elegir blanco");
                SetButtonText(backFromOutfitBtn, "Volver");
            }

            if (welcomeStoryPanel != null)
            {
                SetChildText(welcomeStoryPanel.transform, "Title", "¡Tu restaurante te espera!");
                SetButtonText(enterRestaurantBtn, "Abrir mi restaurante ▶");
            }

            SetButtonText(skipIntroBtn, "Saltar intro");
            SetButtonText(mentorContinueBtn, "Empezar ▶");
        }

        private static void SetChildText(Transform root, string childName, string value)
        {
            if (root == null) return;
            var t = root.Find(childName);
            if (t == null) return;
            var txt = t.GetComponent<Text>();
            if (txt != null) txt.text = value;
        }

        private static void SetButtonText(Button btn, string value)
        {
            if (btn == null) return;
            var txt = btn.GetComponentInChildren<Text>(true);
            if (txt != null) txt.text = value;
        }
    }
}
