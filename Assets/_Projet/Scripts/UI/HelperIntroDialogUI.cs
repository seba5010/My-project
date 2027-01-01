using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Escenario 1.5 — Invitación del Primer Ayudante (GDD §11 / Fase 7 / VDC-L4-11).
    /// Se dispara cuando el jugador sirve 3 clientes. Muestra la silueta negra del candidato
    /// (siempre un personaje Friend de Resources/Characters, nunca un dummy), un diálogo corto
    /// con el desconocido, y opciones Aceptar o Rechazar.
    /// </summary>
    public class HelperIntroDialogUI : MonoBehaviour
    {
        public static HelperIntroDialogUI Instance { get; private set; }

        public static readonly Color SilhouetteTintColor = Color.black;
        public const string StrangerDialogTitle = "Un desconocido en la puerta";
        public const string StrangerDialogBody = "«Buenas, chef. Vi que el local se llenó y me encanta la cocina.\n¿Te puedo dar una mano en el servicio?»";

        [Header("UI Panels")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private GameObject invitePanel;
        [SerializeField] private GameObject selectionPanel;

        [Header("Invite Panel Elements")]
        [SerializeField] private Image candidateSilhouetteImage;
        [SerializeField] private Text inviteTitleText;
        [SerializeField] private Text inviteBodyText;
        [SerializeField] private Button chooseHelperButton;
        [SerializeField] private Button notNowButton;

        [Header("Selection Panel Elements")]
        [SerializeField] private Transform characterGridContainer;
        [SerializeField] private GameObject characterCardPrefab;
        [SerializeField] private Button blackOutfitBtn;
        [SerializeField] private Button whiteOutfitBtn;
        [SerializeField] private Image previewImage;
        [SerializeField] private Text selectedFriendNameText;
        [SerializeField] private Button confirmHelperBtn;
        [SerializeField] private Button cancelSelectionBtn;

        private CharacterSO strangerCandidate;
        private CharacterSO selectedHelperCharacter;
        private CharacterOutfit selectedHelperOutfit = CharacterOutfit.ChefWhite;
        private List<CharacterSO> availableFriends = new List<CharacterSO>();
        private readonly Dictionary<Text, int> sceneBaseFontSizes = new Dictionary<Text, int>();
        private bool buttonsHooked;
        private int openedFrame = -1;

        public CharacterSO CurrentStrangerCandidate => strangerCandidate;
        public Image CandidateSilhouetteImage => candidateSilhouetteImage;
        public Button AcceptButton => chooseHelperButton;
        public Button RejectButton => notNowButton;
        public bool IsModalVisible => modalRoot != null && modalRoot.activeSelf;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                // En EditMode (herramientas y tests) Destroy no está permitido; se usa DestroyImmediate.
                if (Application.isPlaying)
                {
                    Destroy(gameObject);
                }
                else
                {
                    DestroyImmediate(gameObject);
                }
                return;
            }

            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void Start()
        {
            HookButtons();
        }

        private float nextHiredCheck;
        private static readonly Vector3[] panelCorners = new Vector3[4];

        /// <summary>La invitación queda bajo la barra superior y se cierra si ya se contrató desde PERSONAL.</summary>
        private void LateUpdate()
        {
            if (!IsModalVisible) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "02_Restaurant")
            {
                HideTransient(); // al volver al menú principal quedaba encima del título
                return;
            }
            if (invitePanel == null || !invitePanel.activeSelf) return;
            if (Time.unscaledTime >= nextHiredCheck)
            {
                nextHiredCheck = Time.unscaledTime + 1f;
                if (TryMarkHelperIntroSeenIfAlreadyHired())
                {
                    HideTransient();
                    return;
                }
            }
            if (!(invitePanel.transform is RectTransform panel)) return;
            panel.GetWorldCorners(panelCorners); // en un canvas superpuesto son píxeles de pantalla
            float extra = panelCorners[1].y - (Screen.height - RestaurantHUDPresentation.HeaderPixels - 8f);
            if (extra > 0.5f) panel.position += Vector3.down * extra;
        }

        private void Update()
        {
            if (!IsModalVisible || PauseMenuUI.IsPaused || UIInputFocusGuard.IsTextInputFocused)
            {
                return;
            }
            if (openedFrame == Time.frameCount)
            {
                return;
            }

            bool backPressed = EscapeRouter.TryConsume(EscapePriority.Dialog, EscapeRouter.IsBackOrEscapePressedThisFrame());
            if (!backPressed) return;

            if (selectionPanel != null && selectionPanel.activeSelf && invitePanel != null && invitePanel != selectionPanel)
            {
                OnCancelSelectionClicked();
            }
            else
            {
                OnNotNowClicked();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void HookButtons()
        {
            if (buttonsHooked) return;
            if (chooseHelperButton != null) chooseHelperButton.onClick.AddListener(OnChooseHelperClicked);
            if (notNowButton != null) notNowButton.onClick.AddListener(OnNotNowClicked);
            if (blackOutfitBtn != null) blackOutfitBtn.onClick.AddListener(() => SetOutfit(CharacterOutfit.ChefBlack));
            if (whiteOutfitBtn != null) whiteOutfitBtn.onClick.AddListener(() => SetOutfit(CharacterOutfit.ChefWhite));
            if (confirmHelperBtn != null) confirmHelperBtn.onClick.AddListener(OnConfirmHelperClicked);
            if (cancelSelectionBtn != null) cancelSelectionBtn.onClick.AddListener(OnCancelSelectionClicked);
            buttonsHooked = true;
        }

        internal static bool HasHiredHelper(SaveData data)
        {
            if (data == null || string.IsNullOrWhiteSpace(data.selectedHelperCharacterID))
                return false;

            var resolved = CharacterSO.ResolveByID(data.selectedHelperCharacterID);
            if (resolved != null)
            {
                return resolved.selectableAsHelper &&
                       !string.Equals(resolved.characterID, data.selectedPlayerCharacterID, StringComparison.OrdinalIgnoreCase);
            }

            return true;
        }

        private static bool TryMarkHelperIntroSeenIfAlreadyHired()
        {
            var manager = SaveManager.ExistingInstance != null ? SaveManager.ExistingInstance : SaveManager.Instance;
            var data = manager != null ? manager.CurrentSave : null;
            if (!HasHiredHelper(data)) return false;

            if (!data.helperIntroTriggered)
            {
                data.helperIntroTriggered = true;
                data.helperSelectionSkipped = false;
                manager.SaveGame();
            }

            return true;
        }

        public static void ShowIfAvailable()
        {
            if (TryMarkHelperIntroSeenIfAlreadyHired()) return;

            var manager = SaveManager.ExistingInstance != null ? SaveManager.ExistingInstance : SaveManager.Instance;
            var data = manager != null ? manager.CurrentSave : null;
            if (data != null && (data.helperIntroTriggered || data.helperSelectionSkipped)) return;

            if (Instance != null)
            {
                if (Instance.IsModalVisible) return;
                Instance.OpenInviteModal();
            }
            else
            {
                // Fallback dinámico si no existe en la escena
                CreateFallbackModal();
            }
        }

        public void OpenInviteModal()
        {
            OpenInviteModal(ResolveStrangerCandidate());
        }

        public void OpenInviteModal(CharacterSO candidateOverride)
        {
            if (TryMarkHelperIntroSeenIfAlreadyHired())
            {
                HideTransient();
                return;
            }

            HookButtons();
            openedFrame = Time.frameCount;
            strangerCandidate = (candidateOverride != null ? candidateOverride : ResolveStrangerCandidate());

            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
                modalRoot.transform.SetAsLastSibling();
            }
            if (invitePanel != null) invitePanel.SetActive(true);
            if (selectionPanel != null) selectionPanel.SetActive(false);

            ApplySilhouetteVisual(strangerCandidate);

            if (inviteTitleText != null)
            {
                inviteTitleText.text = StrangerDialogTitle;
                ApplyScaledSceneText(inviteTitleText, 16, true);
            }
            if (inviteBodyText != null)
            {
                int nivelSueldo = SueldoAyudante.NivelRestaurante();
                inviteBodyText.text = StrangerDialogBody + "\nSueldo: " + ChileanCurrency.Format(SueldoAyudante.SueldoDelMes(nivelSueldo))
                    + " al mes (" + SueldoAyudante.JornadaEtiqueta(nivelSueldo) + "), pagado por quincena.";
                inviteBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
                ApplyScaledSceneText(inviteBodyText, 16, true);
            }
            if (chooseHelperButton != null)
            {
                chooseHelperButton.interactable = strangerCandidate != null;
                chooseHelperButton.transform.SetAsLastSibling();
                EnsureMinLabelFontSize(chooseHelperButton, 16);
            }
            if (notNowButton != null)
            {
                notNowButton.transform.SetAsLastSibling();
                EnsureMinLabelFontSize(notNowButton, 16);
            }
        }

        private void EnsureMinLabelFontSize(Button button, int minSize)
        {
            if (button == null) return;
            Text label = button.GetComponentInChildren<Text>(true);
            ApplyScaledSceneText(label, minSize, true);
        }

        private void ApplyScaledSceneText(Text text, int minSize, bool enableVerticalOverflow)
        {
            if (text == null) return;
            if (!sceneBaseFontSizes.TryGetValue(text, out int baseSize))
            {
                baseSize = text.fontSize > 0 ? Mathf.Max(minSize, text.fontSize) : minSize;
                sceneBaseFontSizes[text] = baseSize;
            }

            int targetSize = UIFontHelper.ScaleFontSize(baseSize, minSize);
            text.fontSize = targetSize;
            if (text.resizeTextForBestFit && text.resizeTextMaxSize > 0 && text.resizeTextMaxSize < targetSize)
            {
                text.resizeTextMaxSize = targetSize;
            }
            if (enableVerticalOverflow)
            {
                text.verticalOverflow = VerticalWrapMode.Overflow;
            }
            UIFontHelper.RegisterScaledText(text, baseSize, minSize);
        }

        /// <summary>
        /// Devuelve los personajes elegibles del pool oficial Resources/Characters (Friends),
        /// excluyendo al protagonista y exigiendo al menos un uniforme de chef completo (AGENTS 4.5).
        /// </summary>
        public static List<CharacterSO> GetEligibleHelperFriends()
        {
            var eligible = new List<CharacterSO>();
            foreach (var id in IdsDeAyudantes())
            {
                var ch = CargarSiSirveDeAyudante(id);
                if (ch != null) eligible.Add(ch);
            }

            eligible.Sort((a, b) => string.Compare(a.characterID, b.characterID, StringComparison.OrdinalIgnoreCase));
            return eligible;
        }

        private static string IdDelJugador() => SaveManager.Instance != null && SaveManager.Instance.SaveData != null
            ? SaveManager.Instance.SaveData.selectedPlayerCharacterID
            : "";

        /// <summary>Candidatos según el índice, en orden y sin el protagonista. No carga hojas.</summary>
        private static List<string> IdsDeAyudantes()
        {
            var ids = VillaDelChef.Characters.CharacterCatalog.GetIds(VillaDelChef.Characters.CharacterFilter.Helper);
            string playerID = IdDelJugador();
            ids.RemoveAll(id => string.IsNullOrEmpty(id) ||
                string.Equals(id, playerID, StringComparison.OrdinalIgnoreCase));
            ids.Sort(StringComparer.OrdinalIgnoreCase);
            return ids;
        }

        private static CharacterSO CargarSiSirveDeAyudante(string id)
        {
            var ch = VillaDelChef.Characters.CharacterCatalog.Load(id);
            if (ch == null || string.IsNullOrEmpty(ch.characterID)) return null;
            if (string.Equals(ch.characterID, IdDelJugador(), StringComparison.OrdinalIgnoreCase)) return null;
            if (!ch.selectableAsHelper) return null;
            if (!ch.HasCompleteOutfit(CharacterOutfit.ChefWhite) &&
                !ch.HasCompleteOutfit(CharacterOutfit.ChefBlack)) return null;
            return ch;
        }

        // ---- Fichas para las tarjetas: retrato y nombre, sin las hojas de movimiento. ----
        private static readonly Dictionary<string, CharacterSO> Fichas =
            new Dictionary<string, CharacterSO>(StringComparer.OrdinalIgnoreCase);

        public static void VaciarFichas() => Fichas.Clear();

        /// <summary>Lo que muestran las tarjetas. En el juego son fichas livianas; en el editor, los assets.</summary>
        public static List<CharacterSO> AyudantesParaMostrar() =>
            Application.isPlaying ? FichasDeAyudantes() : GetEligibleHelperFriends();

        public static List<CharacterSO> FichasDeAyudantes()
        {
            var retratos = Resources.Load<RetratosPersonajesSO>(RetratosPersonajesSO.Ruta);
            var lista = new List<CharacterSO>();
            foreach (var id in IdsDeAyudantes())
            {
                var entrada = retratos != null ? retratos.Buscar(id) : null;
                if (entrada == null)
                {
                    // Personaje nuevo que todavía no está en los retratos: se carga como antes.
                    var real = CargarSiSirveDeAyudante(id);
                    if (real != null) lista.Add(real);
                    continue;
                }
                if (!entrada.puedeAyudar) continue;
                if (!Fichas.TryGetValue(id, out var ficha) || ficha == null)
                {
                    ficha = ScriptableObject.CreateInstance<CharacterSO>();
                    ficha.name = ficha.characterID = entrada.id;
                    ficha.displayName = entrada.nombre;
                    ficha.normalPreview = ficha.portrait = entrada.retrato;
                    ficha.selectableAsHelper = true;
                    Fichas[id] = ficha;
                }
                lista.Add(ficha);
            }
            return lista;
        }

        /// <summary>Del elegido sí se carga el asset completo.</summary>
        public static CharacterSO FichaCompleta(CharacterSO elegido)
        {
            if (elegido == null || !Fichas.TryGetValue(elegido.characterID, out var ficha) || ficha != elegido) return elegido;
            var real = VillaDelChef.Characters.CharacterCatalog.Load(elegido.characterID);
            return real != null ? real : elegido;
        }

        /// <summary>
        /// Selecciona un candidato Friend real de Resources/Characters que no esté visitando como comensal.
        /// Nunca inventa un dummy procedimental (AGENTS 4.5).
        /// </summary>
        public static CharacterSO ResolveStrangerCandidate()
        {
            foreach (var id in IdsDeAyudantes())
            {
                var ch = CargarSiSirveDeAyudante(id);
                if (ch == null) continue;
                bool isVisiting = CustomerManager.Instance != null &&
                                  CustomerManager.Instance.IsFriendCurrentlyCustomer(ch.characterID);
                if (!isVisiting)
                {
                    return ch;
                }
                VillaDelChef.Characters.CharacterCatalog.Release(id);
            }
            return null;
        }

        public static CharacterOutfit ResolveDefaultChefOutfit(CharacterSO character)
        {
            if (character != null)
            {
                if (character.HasCompleteOutfit(CharacterOutfit.ChefWhite)) return CharacterOutfit.ChefWhite;
                if (character.HasCompleteOutfit(CharacterOutfit.ChefBlack)) return CharacterOutfit.ChefBlack;
            }
            return CharacterOutfit.ChefWhite;
        }

        private void ApplySilhouetteVisual(CharacterSO candidate)
        {
            if (candidateSilhouetteImage == null) return;

            // Las láminas de vista previa y los retratos tienen fondo opaco: teñidos de negro son un
            // rectángulo. El cuadro de reposo está recortado y sí dibuja la silueta.
            Sprite silhouetteSprite = candidate != null ? candidate.GetIdleSprite(CharacterOutfit.Normal) : null;

            candidateSilhouetteImage.sprite = silhouetteSprite;
            candidateSilhouetteImage.color = SilhouetteTintColor;
            candidateSilhouetteImage.preserveAspect = true;
            candidateSilhouetteImage.raycastTarget = false;
            candidateSilhouetteImage.enabled = silhouetteSprite != null;
        }

        /// <summary>
        /// Cierra solamente la presentación transitoria, sin marcar la invitación
        /// como aceptada o pospuesta ni escribir cambios en la partida.
        /// </summary>
        public void HideTransient()
        {
            if (selectionPanel != null) selectionPanel.SetActive(false);
            if (invitePanel != null) invitePanel.SetActive(false);
            if (modalRoot != null) modalRoot.SetActive(false);
        }

        /// <summary>
        /// Abre el panel de selección de amigos (cuando está cableado en la escena/prefab).
        /// </summary>
        public void OpenSelectionPanel()
        {
            if (invitePanel != null) invitePanel.SetActive(false);
            if (selectionPanel != null) selectionPanel.SetActive(true);

            LoadAvailableFriends();
        }

        /// <summary>
        /// Acepta al desconocido (candidato Friend de Resources/Characters), guarda la contratación
        /// e instancia el ayudante en la cocina sin popups sobre su cabeza.
        /// </summary>
        public bool AcceptStrangerOffer()
        {
            if (TryMarkHelperIntroSeenIfAlreadyHired())
            {
                HideTransient();
                return false;
            }

            CharacterSO candidate = (strangerCandidate != null ? strangerCandidate : ResolveStrangerCandidate());
            if (candidate == null || string.IsNullOrEmpty(candidate.characterID) || !candidate.selectableAsHelper)
            {
                Debug.LogWarning("[HelperIntroDialogUI] No hay ningún personaje Friend elegible en Resources/Characters para contratar como ayudante.");
                return false;
            }

            string playerID = SaveManager.Instance != null && SaveManager.Instance.SaveData != null
                ? SaveManager.Instance.SaveData.selectedPlayerCharacterID
                : "";
            if (!string.IsNullOrEmpty(playerID) &&
                string.Equals(candidate.characterID, playerID, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"[HelperIntroDialogUI] El candidato '{candidate.characterID}' es el protagonista y no puede ser contratado como ayudante.");
                return false;
            }

            if (CustomerManager.Instance != null && CustomerManager.Instance.IsFriendCurrentlyCustomer(candidate.characterID))
            {
                Debug.LogWarning($"[HelperIntroDialogUI] Este amigo ({candidate.displayName}) está visitando el restaurante como comensal.");
                return false;
            }

            CharacterOutfit outfit = ResolveDefaultChefOutfit(candidate);
            if (!candidate.HasCompleteOutfit(outfit))
            {
                Debug.LogError($"[HelperIntroDialogUI] El candidato '{candidate.displayName}' no tiene uniforme de chef completo.");
                return false;
            }

            if (!TryHireHelper(candidate, outfit, allowReplace: false)) return false;

            HideTransient();
            Debug.Log($"[HelperIntroDialogUI] ¡Ayudante {candidate.displayName} contratado con uniforme {outfit}!");
            return true;
        }

        /// <summary>
        /// Rechaza la oferta del desconocido: marca el intro como pospuesto y NO instancia ningún NPC en cocina.
        /// </summary>
        public void RejectStrangerOffer()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.helperIntroTriggered = true;
                SaveManager.Instance.SaveData.helperSelectionSkipped = true;
                SaveManager.Instance.SaveGame();
            }

            HideTransient();
            Debug.Log("[HelperIntroDialogUI] Oferta del primer ayudante rechazada por el jugador; no se instancia NPC en cocina.");
        }

        private void OnChooseHelperClicked()
        {
            if (selectionPanel != null && characterGridContainer != null)
            {
                OpenSelectionPanel();
                return;
            }

            AcceptStrangerOffer();
        }

        private void OnNotNowClicked()
        {
            RejectStrangerOffer();
        }

        private void LoadAvailableFriends()
        {
            availableFriends.Clear();
            selectedHelperCharacter = null;
            if (selectedFriendNameText != null) selectedFriendNameText.text = "Selecciona un amigo";
            if (previewImage != null)
            {
                previewImage.sprite = null;
                previewImage.enabled = false;
            }
            if (confirmHelperBtn != null) confirmHelperBtn.interactable = false;

            availableFriends.AddRange(AyudantesParaMostrar());

            EnsureScrollableGrid();
            PopulateGrid();
        }

        private void EnsureScrollableGrid()
        {
            if (characterGridContainer == null) return;

            RectTransform contentRT = characterGridContainer as RectTransform;
            if (contentRT == null) return;

            // Ya está contenido por un ScrollRect con máscara (instancia de escena o llamada previa).
            ScrollRect existingScroll = contentRT.GetComponentInParent<ScrollRect>();
            if (existingScroll != null)
            {
                RectTransform viewportRT = existingScroll.viewport != null
                    ? existingScroll.viewport
                    : existingScroll.GetComponent<RectTransform>();
                if (viewportRT != null && viewportRT.GetComponent<RectMask2D>() == null)
                {
                    viewportRT.gameObject.AddComponent<RectMask2D>();
                }
                return;
            }

            Transform originalParent = contentRT.parent;
            if (originalParent == null) return;
            int siblingIndex = contentRT.GetSiblingIndex();

            // Viewport: envuelve el contenedor original para preservar referencias y tamaño de tarjetas.
            GameObject viewportGO = new GameObject("FriendsScrollViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            viewportGO.transform.SetParent(originalParent, false);
            viewportGO.transform.SetSiblingIndex(siblingIndex);

            RectTransform viewportRTNew = viewportGO.GetComponent<RectTransform>();
            viewportRTNew.anchorMin = contentRT.anchorMin;
            viewportRTNew.anchorMax = contentRT.anchorMax;
            viewportRTNew.pivot = contentRT.pivot;
            viewportRTNew.anchoredPosition = contentRT.anchoredPosition;
            viewportRTNew.sizeDelta = contentRT.sizeDelta;
            viewportRTNew.localScale = contentRT.localScale;
            viewportRTNew.localRotation = contentRT.localRotation;

            Image viewportBg = viewportGO.GetComponent<Image>();
            viewportBg.color = new Color(0f, 0f, 0f, 0.001f);
            viewportBg.raycastTarget = true;

            contentRT.SetParent(viewportRTNew, false);
            contentRT.anchorMin = new Vector2(0f, 1f);
            contentRT.anchorMax = new Vector2(1f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.anchoredPosition = Vector2.zero;
            contentRT.sizeDelta = new Vector2(0f, contentRT.sizeDelta.y);

            if (contentRT.GetComponent<GridLayoutGroup>() == null)
            {
                GridLayoutGroup grid = contentRT.gameObject.AddComponent<GridLayoutGroup>();
                grid.cellSize = new Vector2(100f, 130f); // coincide con CharacterCardUI.CreateProceduralCard
                grid.spacing = new Vector2(8f, 8f);
                grid.padding = new RectOffset(6, 6, 6, 6);
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = 3;
                grid.childAlignment = TextAnchor.UpperCenter;
            }

            if (contentRT.GetComponent<ContentSizeFitter>() == null)
            {
                ContentSizeFitter fitter = contentRT.gameObject.AddComponent<ContentSizeFitter>();
                fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            ScrollRect scrollRect = viewportGO.GetComponent<ScrollRect>();
            scrollRect.viewport = viewportRTNew;
            scrollRect.content = contentRT;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 30f;
        }

        private void PopulateGrid()
        {
            if (characterGridContainer == null) return;

            // Limpiar tarjetas previas de forma segura tanto en PlayMode como en EditMode
            for (int i = characterGridContainer.childCount - 1; i >= 0; i--)
            {
                var childGO = characterGridContainer.GetChild(i).gameObject;
                if (Application.isPlaying) Destroy(childGO);
                else DestroyImmediate(childGO);
            }

            foreach (var ch in availableFriends)
            {
                bool isVisiting = CustomerManager.Instance != null && CustomerManager.Instance.IsFriendCurrentlyCustomer(ch.characterID);

                GameObject cardGO = null;
                if (characterCardPrefab != null)
                {
                    cardGO = Instantiate(characterCardPrefab, characterGridContainer);
                    cardGO.name = $"Card_{ch.characterID}";
                    var cardUI = cardGO.GetComponent<CharacterCardUI>();
                    if (cardUI == null) cardUI = cardGO.AddComponent<CharacterCardUI>();
                    bool bound = cardUI.Bind(ch, isVisiting, SelectCharacter);
                    if (!bound)
                    {
                        Debug.LogWarning($"[HelperIntroDialogUI] El prefab '{characterCardPrefab.name}' no tiene la estructura requerida. Creando tarjeta procedural de respaldo para '{ch.characterID}'.");
                        if (Application.isPlaying) Destroy(cardGO);
                        else DestroyImmediate(cardGO);
                        cardGO = CharacterCardUI.CreateProceduralCard(characterGridContainer, ch, isVisiting, SelectCharacter);
                    }
                }
                else
                {
                    cardGO = CharacterCardUI.CreateProceduralCard(characterGridContainer, ch, isVisiting, SelectCharacter);
                }
            }
        }

        private void SelectCharacter(CharacterSO character)
        {
            character = FichaCompleta(character);
            selectedHelperCharacter = character;
            if (selectedFriendNameText != null && character != null)
            {
                selectedFriendNameText.text = character.displayName;
            }
            UpdatePreview();
        }

        private void SetOutfit(CharacterOutfit outfit)
        {
            selectedHelperOutfit = outfit;
            UpdatePreview();
        }

        private void UpdatePreview()
        {
            if (selectedHelperCharacter != null)
            {
                bool blackAvailable = selectedHelperCharacter.HasCompleteOutfit(CharacterOutfit.ChefBlack);
                bool whiteAvailable = selectedHelperCharacter.HasCompleteOutfit(CharacterOutfit.ChefWhite);

                if (blackOutfitBtn != null) blackOutfitBtn.interactable = blackAvailable;
                if (whiteOutfitBtn != null) whiteOutfitBtn.interactable = whiteAvailable;

                if (!selectedHelperCharacter.HasCompleteOutfit(selectedHelperOutfit))
                {
                    if (whiteAvailable) selectedHelperOutfit = CharacterOutfit.ChefWhite;
                    else if (blackAvailable) selectedHelperOutfit = CharacterOutfit.ChefBlack;
                }

                if (previewImage != null)
                {
                    previewImage.sprite = selectedHelperCharacter.GetPreviewSprite(selectedHelperOutfit, allowCrossOutfitFallback: false);
                    previewImage.enabled = previewImage.sprite != null;
                }

                if (confirmHelperBtn != null)
                {
                    confirmHelperBtn.interactable = selectedHelperCharacter.HasCompleteOutfit(selectedHelperOutfit);
                }
            }
            else
            {
                if (previewImage != null)
                {
                    previewImage.sprite = null;
                    previewImage.enabled = false;
                }
                if (blackOutfitBtn != null) blackOutfitBtn.interactable = false;
                if (whiteOutfitBtn != null) whiteOutfitBtn.interactable = false;
                if (confirmHelperBtn != null) confirmHelperBtn.interactable = false;
            }
        }

        private void OnConfirmHelperClicked()
        {
            if (TryMarkHelperIntroSeenIfAlreadyHired())
            {
                HideTransient();
                return;
            }

            if (selectedHelperCharacter == null) return;

            if (!selectedHelperCharacter.HasCompleteOutfit(selectedHelperOutfit))
            {
                Debug.LogError($"[HelperIntroDialogUI] El vestuario {selectedHelperOutfit} no está completo para {selectedHelperCharacter.displayName}.");
                return;
            }

            // REGLA CRÍTICA FASE 7.0.2: Proteger contra condición de carrera con comensal activo
            if (CustomerManager.Instance != null && CustomerManager.Instance.IsFriendCurrentlyCustomer(selectedHelperCharacter.characterID))
            {
                Debug.LogWarning($"[HelperIntroDialogUI] Este amigo ({selectedHelperCharacter.displayName}) está visitando el restaurante como comensal.");
                return;
            }

            if (!TryHireHelper(selectedHelperCharacter, selectedHelperOutfit, allowReplace: false)) return;

            if (modalRoot != null) modalRoot.SetActive(false);
            Debug.Log($"[HelperIntroDialogUI] ¡Ayudante {selectedHelperCharacter.displayName} contratado con uniforme {selectedHelperOutfit}!");
        }

        private void OnCancelSelectionClicked()
        {
            if (selectionPanel != null) selectionPanel.SetActive(false);
            if (invitePanel != null) invitePanel.SetActive(true);
        }

        public static bool TryHireHelper(CharacterSO candidate, CharacterOutfit outfit)
        {
            return TryHireHelper(candidate, outfit, allowReplace: true);
        }

        public static bool TryHireHelper(CharacterSO candidate, CharacterOutfit outfit, bool allowReplace)
        {
            var manager = SaveManager.Instance;
            var data = manager != null ? manager.CurrentSave : null;
            if (data == null || candidate == null || !candidate.selectableAsHelper ||
                string.IsNullOrWhiteSpace(candidate.characterID) ||
                (outfit != CharacterOutfit.ChefWhite && outfit != CharacterOutfit.ChefBlack) ||
                !candidate.HasCompleteOutfit(outfit) ||
                (!string.IsNullOrWhiteSpace(data.selectedPlayerCharacterID) &&
                 string.Equals(candidate.characterID, data.selectedPlayerCharacterID, StringComparison.OrdinalIgnoreCase)) ||
                candidate == CharacterSO.ResolveByID(data.selectedPlayerCharacterID) ||
                (CustomerManager.Instance != null && CustomerManager.Instance.IsFriendCurrentlyCustomer(candidate.characterID)))
                return false;

            if (!allowReplace && HasHiredHelper(data))
            {
                if (!data.helperIntroTriggered)
                {
                    data.helperIntroTriggered = true;
                    data.helperSelectionSkipped = false;
                    manager.SaveGame();
                }
                return false;
            }

            data.selectedHelperCharacterID = candidate.characterID;
            data.helperChefOutfit = outfit;
            data.helperIntroTriggered = true;
            data.helperSelectionSkipped = false;
            data.helperHistory ??= new List<string>();
            if (!data.helperHistory.Contains(candidate.characterID)) data.helperHistory.Add(candidate.characterID);
            if (WorkerManager.Instance != null) WorkerManager.Instance.ReconcileHelper(data);
            manager.SaveGame();
            SaveManager.Instance?.RequestSaveSoon("contratar_ayudante");
            return true;
        }

        // Entrada para las herramientas de QA que montan un personaje sin escribir una partida.
        public static void ApplyHelperToRestaurant(CharacterSO helperCharacter, CharacterOutfit outfit)
        {
            if (WorkerManager.Instance == null || helperCharacter == null ||
                string.IsNullOrWhiteSpace(helperCharacter.characterID) || !helperCharacter.HasCompleteOutfit(outfit)) return;
            var manager = SaveManager.ExistingInstance;
            WorkerManager.Instance.ApplyHelper(helperCharacter, outfit, manager != null ? manager.CurrentSave : null);
        }

        /// <summary>Usa el arte de la interfaz y, si falta, un color liso.</summary>
        private static void Skin(Image image, string path, Color fallback)
        {
            image.sprite = Resources.Load<Sprite>(path);
            image.type = Image.Type.Sliced;
            image.color = image.sprite != null ? Color.white : fallback;
        }

        private static void CreateFallbackModal()
        {
            Canvas canvas = UICanvasHelper.FindInterfaceCanvas();
            if (canvas == null) return;

            GameObject root = new GameObject("HelperIntroModal_Fallback", typeof(RectTransform));
            root.transform.SetParent(canvas.transform, false);

            var dialog = root.AddComponent<HelperIntroDialogUI>();
            if (Instance == null) Instance = dialog;
            dialog.modalRoot = root;
            dialog.invitePanel = root;

            RectTransform rt = root.GetComponent<RectTransform>();
            // Bajo la barra superior y a la izquierda: la sala y la cocina quedan a la vista.
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(560f, 272f);
            rt.anchoredPosition = new Vector2(16f, -96f);

            Image bg = root.AddComponent<Image>();
            Skin(bg, "UI/Panels/ui_parchment_9slice", new Color(0.96f, 0.90f, 0.76f));

            // Silueta negra del candidato (GDD §11)
            GameObject silGO = new GameObject("CandidateSilhouette", typeof(RectTransform));
            silGO.transform.SetParent(root.transform, false);
            Image silImg = silGO.AddComponent<Image>();
            silImg.color = SilhouetteTintColor;
            silImg.preserveAspect = true;
            silImg.raycastTarget = false;
            silImg.enabled = false;
            RectTransform silRT = silGO.GetComponent<RectTransform>();
            silRT.anchorMin = new Vector2(0f, 0.5f);
            silRT.anchorMax = new Vector2(0f, 0.5f);
            silRT.pivot = new Vector2(0.5f, 0.5f);
            silRT.anchoredPosition = new Vector2(92f, 0f);
            silRT.sizeDelta = new Vector2(200f, 200f);
            dialog.candidateSilhouetteImage = silImg;

            // Título del diálogo con el desconocido
            GameObject titleGO = new GameObject("InviteTitle", typeof(RectTransform));
            titleGO.transform.SetParent(root.transform, false);
            Text titleTxt = titleGO.AddComponent<Text>();
            UIFontHelper.ApplyCozyStyle(titleTxt, 22, new Color(0.45f, 0.20f, 0.08f), false);
            titleTxt.alignment = TextAnchor.MiddleLeft;
            titleTxt.raycastTarget = false;
            titleTxt.resizeTextForBestFit = true;
            titleTxt.resizeTextMinSize = 16;
            titleTxt.resizeTextMaxSize = Mathf.Max(16, titleTxt.fontSize);
            RectTransform titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchoredPosition = new Vector2(82f, 98f);
            titleRT.sizeDelta = new Vector2(350f, 36f);
            dialog.inviteTitleText = titleTxt;

            // Diálogo corto con el desconocido
            GameObject bodyGO = new GameObject("InviteBody", typeof(RectTransform));
            bodyGO.transform.SetParent(root.transform, false);
            Text bodyTxt = bodyGO.AddComponent<Text>();
            UIFontHelper.ApplyCozyStyle(bodyTxt, 18, new Color(0.20f, 0.12f, 0.08f), false);
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyTxt.raycastTarget = false;
            bodyTxt.resizeTextForBestFit = true;
            bodyTxt.resizeTextMinSize = 16;
            bodyTxt.resizeTextMaxSize = Mathf.Max(16, bodyTxt.fontSize);
            RectTransform bodyRT = bodyGO.GetComponent<RectTransform>();
            bodyRT.anchoredPosition = new Vector2(82f, 18f);
            bodyRT.sizeDelta = new Vector2(350f, 112f);
            dialog.inviteBodyText = bodyTxt;

            // Botón Aceptar
            GameObject acceptGO = new GameObject("AcceptBtn", typeof(RectTransform));
            acceptGO.transform.SetParent(root.transform, false);
            Image aBg = acceptGO.AddComponent<Image>();
            Skin(aBg, "UI/Buttons/ui_button_success_9slice", new Color(0.20f, 0.62f, 0.34f));
            Button aBtn = acceptGO.AddComponent<Button>();
            UIFontHelper.SetupButton(aBtn, 1.06f, 0.94f);
            RectTransform aRT = acceptGO.GetComponent<RectTransform>();
            aRT.anchoredPosition = new Vector2(172f, -84f);
            aRT.sizeDelta = new Vector2(168f, 54f);
            dialog.chooseHelperButton = aBtn;

            GameObject aTextGO = new GameObject("Label", typeof(RectTransform));
            aTextGO.transform.SetParent(acceptGO.transform, false);
            Text aTxt = aTextGO.AddComponent<Text>();
            aTxt.text = "ACEPTAR";
            UIFontHelper.ApplyCozyStyle(aTxt, 17, Color.white, true);
            aTxt.alignment = TextAnchor.MiddleCenter;
            aTxt.raycastTarget = false;
            aTxt.resizeTextForBestFit = true;
            aTxt.resizeTextMinSize = 16;
            aTxt.resizeTextMaxSize = Mathf.Max(16, aTxt.fontSize);
            aTextGO.GetComponent<RectTransform>().sizeDelta = aRT.sizeDelta;

            // Botón Rechazar
            GameObject rejectGO = new GameObject("RejectBtn", typeof(RectTransform));
            rejectGO.transform.SetParent(root.transform, false);
            Image rBg = rejectGO.AddComponent<Image>();
            Skin(rBg, "UI/Buttons/ui_button_secondary_9slice", new Color(0.45f, 0.48f, 0.52f));
            Button rBtn = rejectGO.AddComponent<Button>();
            UIFontHelper.SetupButton(rBtn, 1.06f, 0.94f);
            RectTransform rRT = rejectGO.GetComponent<RectTransform>();
            rRT.anchoredPosition = new Vector2(-8f, -84f);
            rRT.sizeDelta = new Vector2(168f, 54f);
            dialog.notNowButton = rBtn;

            GameObject rTextGO = new GameObject("Label", typeof(RectTransform));
            rTextGO.transform.SetParent(rejectGO.transform, false);
            Text rTxt = rTextGO.AddComponent<Text>();
            rTxt.text = "RECHAZAR";
            UIFontHelper.ApplyCozyStyle(rTxt, 17, Color.white, true);
            rTxt.alignment = TextAnchor.MiddleCenter;
            rTxt.raycastTarget = false;
            rTxt.resizeTextForBestFit = true;
            rTxt.resizeTextMinSize = 16;
            rTxt.resizeTextMaxSize = Mathf.Max(16, rTxt.fontSize);
            rTextGO.GetComponent<RectTransform>().sizeDelta = rRT.sizeDelta;

            dialog.HookButtons();
            dialog.OpenInviteModal();
        }
    }
}
