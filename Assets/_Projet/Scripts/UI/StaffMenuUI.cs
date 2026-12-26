using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Menú de Personal / Equipo (Fase 7.0.1 — Secciones 15, 16, 56, 57, 74).
    /// Permite al jugador ver el ayudante actual, alternar su uniforme (ChefBlack / ChefWhite),
    /// cambiar de ayudante (relevo con reincorporación dinámica del anterior al pool de clientes),
    /// o retirarlo del restaurante.
    /// </summary>
    public class StaffMenuUI : MonoBehaviour
    {
        public static StaffMenuUI Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private GameObject overviewPanel;
        [SerializeField] private GameObject selectionPanel;

        [Header("Overview Elements")]
        [SerializeField] private Image currentHelperPreview;
        [SerializeField] private Text currentHelperNameText;
        [SerializeField] private Text currentHelperStatusText;
        [SerializeField] private Button changeOutfitBlackBtn;
        [SerializeField] private Button changeOutfitWhiteBtn;
        [SerializeField] private Button changeHelperBtn;
        [SerializeField] private Button dismissHelperBtn;
        [SerializeField] private Button closeBtn;

        [Header("Selection Elements")]
        [SerializeField] private Transform friendsGridContainer;
        [SerializeField] private Image selectionPreviewImage;
        [SerializeField] private Text selectionNameText;
        [SerializeField] private Button selectOutfitBlackBtn;
        [SerializeField] private Button selectOutfitWhiteBtn;
        [SerializeField] private Button confirmSelectionBtn;
        [SerializeField] private Button cancelSelectionBtn;

        private CharacterSO pendingSelectedFriend;
        private CharacterOutfit pendingSelectedOutfit = CharacterOutfit.ChefWhite;
        private List<CharacterSO> availableFriends = new List<CharacterSO>();
        private GameObject backdropRoot;
        private bool buttonsHooked;
        private bool ownsMenuRoot;

        // Cache de layout: evita GetComponentInParent<Canvas> y escrituras de escala/clamp cada frame.
        private Canvas layoutCanvas;
        private RectTransform layoutRect;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private Vector2 lastRectSize;
        private float lastCanvasScaleFactor = -1f;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                if (menuRoot != null) menuRoot.SetActive(false);
                if (backdropRoot != null) backdropRoot.SetActive(false);
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            if (menuRoot != null) menuRoot.SetActive(false);
            if (backdropRoot != null) backdropRoot.SetActive(false);
        }

        private void OnEnable()
        {
            Core.GameEvents.OnBuildModeToggled += HandleBuildModeToggled;
        }

        private void OnDestroy()
        {
            Core.GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
            EscapeRouter.Unregister(this);
            // El menú generado cuelga del Canvas, no del controlador.
            if (ownsMenuRoot && menuRoot != null)
            {
                if (Application.isPlaying) Destroy(menuRoot);
                else DestroyImmediate(menuRoot);
            }
            if (backdropRoot != null)
            {
                if (Application.isPlaying) Destroy(backdropRoot);
                else DestroyImmediate(backdropRoot);
                backdropRoot = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnDisable()
        {
            Core.GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
            Close();
        }

        private void HandleBuildModeToggled(bool isBuildMode)
        {
            if (isBuildMode) Close();
        }

        private void Update()
        {
            if (menuRoot == null || !menuRoot.activeInHierarchy) return;
            if (PauseMenuUI.IsPaused) return;
            if (UIInputFocusGuard.IsTextInputFocused) return;

            if (EscapeRouter.TryConsume(EscapePriority.Panel, EscapeRouter.IsEscapePressedThisFrame()))
            {
                Close();
            }
        }

        private void Start()
        {
            HookButtons();
        }

        private void HookButtons()
        {
            if (buttonsHooked || menuRoot == null) return;
            if (closeBtn != null) closeBtn.onClick.AddListener(Close);
            if (changeHelperBtn != null) changeHelperBtn.onClick.AddListener(OpenSelectionPanel);
            if (dismissHelperBtn != null) dismissHelperBtn.onClick.AddListener(OnDismissHelperClicked);
            if (changeOutfitBlackBtn != null) changeOutfitBlackBtn.onClick.AddListener(() => SetCurrentHelperOutfit(CharacterOutfit.ChefBlack));
            if (changeOutfitWhiteBtn != null) changeOutfitWhiteBtn.onClick.AddListener(() => SetCurrentHelperOutfit(CharacterOutfit.ChefWhite));

            if (selectOutfitBlackBtn != null) selectOutfitBlackBtn.onClick.AddListener(() => SetPendingOutfit(CharacterOutfit.ChefBlack));
            if (selectOutfitWhiteBtn != null) selectOutfitWhiteBtn.onClick.AddListener(() => SetPendingOutfit(CharacterOutfit.ChefWhite));
            if (confirmSelectionBtn != null) confirmSelectionBtn.onClick.AddListener(OnConfirmSelectionClicked);
            if (cancelSelectionBtn != null) cancelSelectionBtn.onClick.AddListener(OpenOverviewPanel);
            buttonsHooked = true;
        }

        public bool IsOpen => menuRoot != null && menuRoot.activeInHierarchy;

        public static bool IsBlockedFromOpening()
        {
            if (PauseMenuUI.IsPaused) return true;
            if (UIInputFocusGuard.KitchenBlocksInput) return true;
            if (UIInputFocusGuard.IsPhoneBlockingWorld) return true;
            if (UIInputFocusGuard.IsBuildModeActive) return true;
            if (HelperIntroDialogUI.Instance != null && HelperIntroDialogUI.Instance.IsModalVisible) return true;
            TutorialUI tut = TutorialUI.Instance;
            if (tut != null && tut.isActiveAndEnabled)
            {
                GameObject tutRoot = tut.panelRoot != null ? tut.panelRoot : tut.gameObject;
                if (tutRoot != null && tutRoot.activeInHierarchy) return true;
            }
            return false;
        }

        private static void CloseSiblingHudPanels()
        {
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen())
                InventoryUI.Instance.Close();
            if (RecipeMasteryUI.Instance != null && RecipeMasteryUI.Instance.IsOpen)
                RecipeMasteryUI.Instance.Close();
            if (OrderBoardUI.Instance != null && OrderBoardUI.Instance.panelRoot != null && OrderBoardUI.Instance.panelRoot.activeInHierarchy)
                OrderBoardUI.Instance.Close();
            if (QuestUI.Instance != null && QuestUI.Instance.IsOpen())
                QuestUI.Instance.Close();
        }

        public static void CreateFallbackModal()
        {
            if (IsBlockedFromOpening()) return;
            if (Instance == null)
            {
                Canvas canvas = FindInterfaceCanvas();
                if (canvas == null) return;
                GameObject go = new GameObject("StaffMenu_Auto");
                go.transform.SetParent(canvas.transform, false);
                Instance = go.AddComponent<StaffMenuUI>();
            }
            Instance.Open();
        }

        public void OpenHelperSelection()
        {
            Open();
            if (IsOpen) OpenSelectionPanel();
        }

        public void Toggle()
        {
            if (menuRoot != null && menuRoot.activeSelf)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            if (!IsOpen && IsBlockedFromOpening()) return;
            CloseSiblingHudPanels();

            if (menuRoot == null)
            {
                CreateFallbackMenuUI();
            }

            if (menuRoot == null) return;

            // Revalidar Canvas/escala la próxima vez que LateUpdate corra con el menú abierto.
            layoutCanvas = null;
            layoutRect = null;
            lastCanvasScaleFactor = -1f;

            EnsureBackdrop();
            if (backdropRoot != null)
            {
                backdropRoot.SetActive(true);
                backdropRoot.transform.SetAsLastSibling();
            }

            menuRoot.SetActive(true);
            menuRoot.transform.SetAsLastSibling();
            if (closeBtn != null) closeBtn.transform.SetAsLastSibling();
            EscapeRouter.Register(this, Close);

            // Sin ayudante contratado, mostrar inmediatamente los personajes elegibles.
            // Evita abrir una ficha vacía que parece un panel roto.
            if (ResolveCurrentHelper() == null) OpenSelectionPanel();
            else OpenOverviewPanel();
        }

        public void Close()
        {
            EscapeRouter.Unregister(this);
            if (menuRoot != null) menuRoot.SetActive(false);
            if (backdropRoot != null) backdropRoot.SetActive(false);
        }

        private void EnsureBackdrop()
        {
            if (backdropRoot != null || menuRoot == null) return;

            Transform parent = menuRoot.transform.parent;
            if (parent == null) return;

            GameObject bdGO = new GameObject("StaffMenu_Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
            bdGO.transform.SetParent(parent, false);

            RectTransform bdRT = bdGO.GetComponent<RectTransform>();
            bdRT.anchorMin = Vector2.zero;
            bdRT.anchorMax = Vector2.one;
            bdRT.offsetMin = Vector2.zero;
            bdRT.offsetMax = Vector2.zero;

            Image bdImg = bdGO.GetComponent<Image>();
            bdImg.color = new Color(0f, 0f, 0f, 0.55f);
            bdImg.raycastTarget = true;

            Button bdBtn = bdGO.GetComponent<Button>();
            bdBtn.transition = Selectable.Transition.None;
            bdBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            bdBtn.onClick.AddListener(Close);

            backdropRoot = bdGO;
            backdropRoot.SetActive(false);
        }

        private static Canvas FindInterfaceCanvas()
        {
            return UICanvasHelper.FindInterfaceCanvas();
        }

        private void LateUpdate()
        {
            if (menuRoot == null || !menuRoot.activeInHierarchy) return;
            RectTransform rect = menuRoot.transform as RectTransform;
            if (rect == null) return;

            // Cachear el Canvas: Transform.Find/GetComponentInParent no se repite cada frame.
            if (layoutCanvas == null || layoutRect != rect)
            {
                layoutCanvas = menuRoot.GetComponentInParent<Canvas>();
                layoutRect = rect;
                lastCanvasScaleFactor = -1f;
            }
            if (layoutCanvas == null || layoutCanvas.rootCanvas == null || layoutCanvas.rootCanvas.renderMode == RenderMode.WorldSpace) return;

            float scale = Mathf.Max(0.01f, layoutCanvas.rootCanvas.scaleFactor);
            Rect safeArea = Screen.safeArea;
            Vector2Int screenSize = new Vector2Int(Screen.width, Screen.height);
            Vector2 rectSize = rect.rect.size;
            if (Mathf.Approximately(scale, lastCanvasScaleFactor) && safeArea == lastSafeArea &&
                screenSize == lastScreenSize && rectSize == lastRectSize) return;

            lastCanvasScaleFactor = scale;
            lastSafeArea = safeArea;
            lastScreenSize = screenSize;
            lastRectSize = rectSize;

            float fit = Mathf.Min(Screen.height > Screen.width ? float.PositiveInfinity : MobileTouchControlsUI.MaxEscalaVentana,
                Mathf.Max(1, safeArea.width / scale - 40) / Mathf.Max(1, rectSize.x),
                Mathf.Max(1, safeArea.height / scale - 40) / Mathf.Max(1, rectSize.y));
            rect.localScale = Vector3.one * fit;
            MainMenuController.ClampPanelToParent(rect, 20);
        }

        private void OpenOverviewPanel()
        {
            if (overviewPanel != null) overviewPanel.SetActive(true);
            if (selectionPanel != null) selectionPanel.SetActive(false);
            if (closeBtn != null) closeBtn.transform.SetAsLastSibling();

            RefreshOverviewDisplay();
        }

        private void RefreshOverviewDisplay()
        {
            CharacterOutfit outfit = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.SaveData?.helperChefOutfit : (CharacterOutfit?)null) ?? CharacterOutfit.ChefWhite;
            CharacterSO helperSO = ResolveCurrentHelper();

            if (helperSO != null)
            {
                if (currentHelperNameText != null) currentHelperNameText.text = helperSO.displayName;
                if (currentHelperStatusText != null) currentHelperStatusText.text = "<b>Rol:</b> Ayudante de Cocina Activo";
                if (currentHelperPreview != null)
                {
                    // Fallback solo de presentación: no cambia el uniforme guardado ni habilita
                    // acciones para un outfit incompleto.
                    currentHelperPreview.sprite = (helperSO.GetPreviewSprite(outfit, allowCrossOutfitFallback: false) is var spriteRef && spriteRef != null ? spriteRef
                        : (helperSO.normalPreview != null ? helperSO.normalPreview
                        : helperSO.portrait));
                }

                if (changeOutfitBlackBtn != null)
                {
                    changeOutfitBlackBtn.gameObject.SetActive(true);
                    changeOutfitBlackBtn.interactable = helperSO.HasCompleteOutfit(CharacterOutfit.ChefBlack);
                }
                if (changeOutfitWhiteBtn != null)
                {
                    changeOutfitWhiteBtn.gameObject.SetActive(true);
                    changeOutfitWhiteBtn.interactable = helperSO.HasCompleteOutfit(CharacterOutfit.ChefWhite);
                }
                if (dismissHelperBtn != null) dismissHelperBtn.gameObject.SetActive(true);
                if (changeHelperBtn != null)
                {
                    Text btnTxt = changeHelperBtn.GetComponentInChildren<Text>();
                    if (btnTxt != null) btnTxt.text = "CAMBIAR AYUDANTE";
                }
            }
            else
            {
                if (currentHelperNameText != null) currentHelperNameText.text = "Sin Ayudante Asignado";
                if (currentHelperStatusText != null) currentHelperStatusText.text = "Contrata a uno de tus amigos para que te asista en el servicio del restaurante.";
                if (currentHelperPreview != null) currentHelperPreview.sprite = null;

                if (changeOutfitBlackBtn != null) changeOutfitBlackBtn.gameObject.SetActive(false);
                if (changeOutfitWhiteBtn != null) changeOutfitWhiteBtn.gameObject.SetActive(false);
                if (dismissHelperBtn != null) dismissHelperBtn.gameObject.SetActive(false);
                if (changeHelperBtn != null)
                {
                    Text btnTxt = changeHelperBtn.GetComponentInChildren<Text>();
                    if (btnTxt != null) btnTxt.text = "CONTRATAR AYUDANTE";
                }
            }
            if (currentHelperPreview != null) currentHelperPreview.enabled = currentHelperPreview.sprite != null;
        }

        private CharacterSO ResolveCurrentHelper()
        {
            var manager = SaveManager.ExistingInstance;
            return manager != null ? manager.CurrentSave?.ResolveHelper() : null;
        }

        private void SetCurrentHelperOutfit(CharacterOutfit outfit)
        {
            var helperSO = ResolveCurrentHelper();
            if (helperSO == null) return;
            if (!helperSO.HasCompleteOutfit(outfit))
            {
                Debug.LogWarning($"[StaffMenuUI] Uniforme {outfit} incompleto para '{helperSO.displayName}'.");
                return;
            }

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.helperChefOutfit = outfit;
                if (WorkerManager.Instance != null) WorkerManager.Instance.ReconcileHelper(SaveManager.Instance.CurrentSave);
                SaveManager.Instance.SaveGame();
            }
            RefreshOverviewDisplay();
        }

        private void OnDismissHelperClicked()
        {
            string oldHelperID = ResolveCurrentHelper()?.characterID;
            if (string.IsNullOrEmpty(oldHelperID)) return;

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.selectedHelperCharacterID = "";
                if (WorkerManager.Instance != null) WorkerManager.Instance.ReconcileHelper(SaveManager.Instance.CurrentSave);
                SaveManager.Instance.SaveGame();
            }

            Debug.Log($"[StaffMenuUI] Ayudante '{oldHelperID}' retirado. Reingresa de inmediato al pool de comensales elegibles.");
            RefreshOverviewDisplay();
        }

        private void OpenSelectionPanel()
        {
            if (overviewPanel != null) overviewPanel.SetActive(false);
            if (selectionPanel != null) selectionPanel.SetActive(true);
            if (closeBtn != null) closeBtn.transform.SetAsLastSibling();

            LoadEligibleFriends();
        }

        private void LoadEligibleFriends()
        {
            availableFriends.Clear();
            string currentHelperID = ResolveCurrentHelper()?.characterID;
            var eligible = HelperIntroDialogUI.GetEligibleHelperFriends();

            foreach (var ch in eligible)
            {
                if (ch == null) continue;
                // Excluir al ayudante que ya está contratado
                if (!string.IsNullOrEmpty(currentHelperID) && ch.characterID.Equals(currentHelperID, System.StringComparison.OrdinalIgnoreCase)) continue;
                availableFriends.Add(ch);
            }

            // REGLA CRÍTICA FASE 7.0.2: NO preseleccionar automáticamente al primer amigo (podría ser comensal activo)
            // Sin embargo, preservar pendingSelectedFriend si ya hay uno seleccionado y sigue siendo elegible
            bool friendStillEligible = availableFriends.Exists(f => f.characterID.Equals((pendingSelectedFriend != null ? pendingSelectedFriend.characterID : null), System.StringComparison.OrdinalIgnoreCase));
            if (!friendStillEligible)
            {
                pendingSelectedFriend = null;
            }
            pendingSelectedOutfit = CharacterOutfit.ChefWhite;

            PopulateFriendsGrid();
            UpdateSelectionDisplay();
        }

        private void PopulateFriendsGrid()
        {
            if (friendsGridContainer == null) return;

            // Limpiar hijos previos
            for (int i = friendsGridContainer.childCount - 1; i >= 0; i--)
            {
                GameObject childGO = friendsGridContainer.GetChild(i).gameObject;
                childGO.SetActive(false);
                if (Application.isPlaying) Destroy(childGO);
                else DestroyImmediate(childGO);
            }

            foreach (var friend in availableFriends)
            {
                bool isCurrentlyCustomer = CustomerManager.Instance != null && CustomerManager.Instance.IsFriendCurrentlyCustomer(friend.characterID);

                GameObject cardGO = CharacterCardUI.CreateProceduralCard(
                    friendsGridContainer,
                    friend,
                    isCurrentlyCustomer,
                    (selected) =>
                    {
                        pendingSelectedFriend = selected;
                        UpdateSelectionDisplay();
                    }
                );

                ConfigureCardLegibility(cardGO);
            }
        }

        private static void ConfigureCardLegibility(GameObject cardGO)
        {
            if (cardGO == null) return;
            CharacterCardUI cardUI = cardGO.GetComponent<CharacterCardUI>();
            if (cardUI == null) return;

            if (cardUI.PreviewImage != null)
            {
                cardUI.PreviewImage.enabled = cardUI.PreviewImage.sprite != null;
            }

            if (cardUI.NameText != null)
            {
                // Base fija (no leer fontSize ya escalado) para no acumular multiplicadores con VDC_TextScale.
                cardUI.NameText.fontSize = UIFontHelper.ScaleFontSize(15);
                UIFontHelper.RegisterScaledText(cardUI.NameText, 15);
                cardUI.NameText.resizeTextForBestFit = true;
                cardUI.NameText.resizeTextMinSize = 14;
                cardUI.NameText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(15);
                cardUI.NameText.horizontalOverflow = HorizontalWrapMode.Wrap;
                cardUI.NameText.verticalOverflow = VerticalWrapMode.Overflow;
                RectTransform nameRT = cardUI.NameText.rectTransform;
                nameRT.anchorMin = new Vector2(0.03f, 0.17f);
                nameRT.anchorMax = new Vector2(0.97f, 0.44f);
                nameRT.offsetMin = Vector2.zero;
                nameRT.offsetMax = Vector2.zero;
            }

            if (cardUI.StatusText != null)
            {
                cardUI.StatusText.fontSize = UIFontHelper.ScaleFontSize(14);
                UIFontHelper.RegisterScaledText(cardUI.StatusText, 14);
                cardUI.StatusText.resizeTextForBestFit = true;
                cardUI.StatusText.resizeTextMinSize = 14;
                cardUI.StatusText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(14);
                RectTransform statusRT = cardUI.StatusText.rectTransform;
                statusRT.anchorMin = new Vector2(0.02f, 0.01f);
                statusRT.anchorMax = new Vector2(0.98f, 0.18f);
                statusRT.offsetMin = Vector2.zero;
                statusRT.offsetMax = Vector2.zero;
            }
        }

        private void SetPendingOutfit(CharacterOutfit outfit)
        {
            pendingSelectedOutfit = outfit;
            UpdateSelectionDisplay();
        }

        private void UpdateSelectionDisplay()
        {
            if (pendingSelectedFriend != null)
            {
                if (selectionNameText != null) selectionNameText.text = pendingSelectedFriend.displayName;

                bool blackAvailable = pendingSelectedFriend.HasCompleteOutfit(CharacterOutfit.ChefBlack);
                bool whiteAvailable = pendingSelectedFriend.HasCompleteOutfit(CharacterOutfit.ChefWhite);

                if (selectOutfitBlackBtn != null) selectOutfitBlackBtn.interactable = blackAvailable;
                if (selectOutfitWhiteBtn != null) selectOutfitWhiteBtn.interactable = whiteAvailable;

                // Si el traje seleccionado no está completo para este amigo, alternar al que sí esté disponible
                if (!pendingSelectedFriend.HasCompleteOutfit(pendingSelectedOutfit))
                {
                    if (whiteAvailable) pendingSelectedOutfit = CharacterOutfit.ChefWhite;
                    else if (blackAvailable) pendingSelectedOutfit = CharacterOutfit.ChefBlack;
                }

                if (selectionPreviewImage != null)
                {
                    selectionPreviewImage.sprite = (pendingSelectedFriend.GetPreviewSprite(pendingSelectedOutfit, allowCrossOutfitFallback: false) is var spriteRef && spriteRef != null ? spriteRef
                        : (pendingSelectedFriend.normalPreview != null ? pendingSelectedFriend.normalPreview
                        : pendingSelectedFriend.portrait));
                }

                if (confirmSelectionBtn != null)
                {
                    confirmSelectionBtn.interactable = pendingSelectedFriend.HasCompleteOutfit(pendingSelectedOutfit);
                }
            }
            else
            {
                if (selectionNameText != null) selectionNameText.text = "Selecciona un amigo";
                if (selectionPreviewImage != null) selectionPreviewImage.sprite = null;
                if (selectOutfitBlackBtn != null) selectOutfitBlackBtn.interactable = false;
                if (selectOutfitWhiteBtn != null) selectOutfitWhiteBtn.interactable = false;
                if (confirmSelectionBtn != null) confirmSelectionBtn.interactable = false;
            }
            if (selectionPreviewImage != null) selectionPreviewImage.enabled = selectionPreviewImage.sprite != null;
        }

        private void OnConfirmSelectionClicked()
        {
            if (pendingSelectedFriend == null) return;

            string playerID = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.SaveData?.selectedPlayerCharacterID : null) ?? "";
            if (pendingSelectedFriend.characterID.Equals(playerID, System.StringComparison.OrdinalIgnoreCase) || !pendingSelectedFriend.selectableAsHelper)
            {
                Debug.LogError($"[StaffMenuUI] Amigo inválido para ayudante: '{pendingSelectedFriend.characterID}'.");
                return;
            }

            if (!pendingSelectedFriend.HasCompleteOutfit(pendingSelectedOutfit))
            {
                Debug.LogWarning($"[StaffMenuUI] El traje {pendingSelectedOutfit} no está completo para '{pendingSelectedFriend.displayName}'.");
                return;
            }

            // REGLA CRÍTICA FASE 7.0.2: Proteger contra condición de carrera.
            // Si el amigo ingresó como comensal entre la apertura del menú y la confirmación, rechazar la contratación.
            if (CustomerManager.Instance != null && CustomerManager.Instance.IsFriendCurrentlyCustomer(pendingSelectedFriend.characterID))
            {
                Debug.LogWarning($"[StaffMenuUI] Este amigo ({pendingSelectedFriend.displayName}) está visitando el restaurante como comensal. Podrás elegirlo cuando termine su visita.");
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowWarning("Este amigo está visitando el restaurante", Vector3.zero);
                return;
            }

            string oldHelperID = ResolveCurrentHelper()?.characterID;

            if (!HelperIntroDialogUI.TryHireHelper(pendingSelectedFriend, pendingSelectedOutfit)) return;

            Debug.Log($"[StaffMenuUI] ¡Relevo completado! Antiguo ayudante '{oldHelperID}' reincorporado a comensales. Nuevo ayudante: '{pendingSelectedFriend.displayName}' con uniforme {pendingSelectedOutfit}.");

            OpenOverviewPanel();
        }

        private void CreateFallbackMenuUI()
        {
            Canvas canvas = FindInterfaceCanvas();
            if (canvas == null) return;

            GameObject root = new GameObject("StaffMenu_Fallback");
            root.transform.SetParent(canvas.transform, false);
            menuRoot = root;
            ownsMenuRoot = true;

            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(680, 450);
            rt.anchoredPosition = Vector2.zero;

            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.12f, 0.16f, 0.98f);

            // Overview Panel
            overviewPanel = new GameObject("OverviewPanel");
            overviewPanel.transform.SetParent(root.transform, false);
            RectTransform ovRT = overviewPanel.AddComponent<RectTransform>();
            ovRT.sizeDelta = rt.sizeDelta;

            // Title
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(overviewPanel.transform, false);
            Text titleTxt = titleGO.AddComponent<Text>();
            titleTxt.text = "<b>PERSONAL Y EQUIPO DE COCINA</b>";
            UIFontHelper.ApplyCozyStyle(titleTxt, 20, new Color(1f, 0.85f, 0.3f), true);
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchoredPosition = new Vector2(0f, 170f);
            titleRT.sizeDelta = new Vector2(500, 40);

            // Preview
            GameObject prevGO = new GameObject("Preview");
            prevGO.transform.SetParent(overviewPanel.transform, false);
            currentHelperPreview = prevGO.AddComponent<Image>();
            currentHelperPreview.preserveAspect = true;
            currentHelperPreview.enabled = false;
            RectTransform prevRT = prevGO.GetComponent<RectTransform>();
            prevRT.anchoredPosition = new Vector2(-150f, 20f);
            prevRT.sizeDelta = new Vector2(160, 200);

            // Name
            GameObject nameGO = new GameObject("Name");
            nameGO.transform.SetParent(overviewPanel.transform, false);
            currentHelperNameText = nameGO.AddComponent<Text>();
            currentHelperNameText.text = "";
            UIFontHelper.ApplyCozyStyle(currentHelperNameText, 22, Color.white, true);
            currentHelperNameText.alignment = TextAnchor.MiddleLeft;
            currentHelperNameText.resizeTextForBestFit = true;
            currentHelperNameText.resizeTextMinSize = 14;
            currentHelperNameText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(22);
            RectTransform nRT = nameGO.GetComponent<RectTransform>();
            nRT.anchoredPosition = new Vector2(85f, 75f);
            nRT.sizeDelta = new Vector2(310, 44);

            // Status
            GameObject statGO = new GameObject("Status");
            statGO.transform.SetParent(overviewPanel.transform, false);
            currentHelperStatusText = statGO.AddComponent<Text>();
            currentHelperStatusText.text = "";
            UIFontHelper.ApplyCozyStyle(currentHelperStatusText, 15, new Color(0.85f, 0.88f, 0.92f), true);
            currentHelperStatusText.alignment = TextAnchor.MiddleLeft;
            currentHelperStatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            currentHelperStatusText.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform stRT = statGO.GetComponent<RectTransform>();
            stRT.anchoredPosition = new Vector2(85f, 18f);
            stRT.sizeDelta = new Vector2(310, 72);

            // Change Outfit Buttons
            changeOutfitBlackBtn = CreateButton(overviewPanel.transform, new Vector2(0f, -50f), new Vector2(145, 40), "Uniforme Negro", new Color(0.2f, 0.2f, 0.2f));
            changeOutfitWhiteBtn = CreateButton(overviewPanel.transform, new Vector2(155f, -50f), new Vector2(145, 40), "Uniforme Blanco", new Color(0.85f, 0.85f, 0.85f));
            Text wTxt = changeOutfitWhiteBtn.GetComponentInChildren<Text>();
            if (wTxt != null) wTxt.color = Color.black;

            // Change Helper Btn
            changeHelperBtn = CreateButton(overviewPanel.transform, new Vector2(-75f, -120f), new Vector2(195, 45), "CAMBIAR AYUDANTE", new Color(0.2f, 0.65f, 0.35f));

            // Dismiss Helper Btn
            dismissHelperBtn = CreateButton(overviewPanel.transform, new Vector2(130f, -120f), new Vector2(160, 45), "RETIRAR", new Color(0.75f, 0.25f, 0.25f));

            // Selection Panel
            selectionPanel = new GameObject("SelectionPanel");
            selectionPanel.transform.SetParent(root.transform, false);
            RectTransform selRT = selectionPanel.AddComponent<RectTransform>();
            selRT.sizeDelta = rt.sizeDelta;

            GameObject selTitle = new GameObject("SelTitle");
            selTitle.transform.SetParent(selectionPanel.transform, false);
            Text sTitleTxt = selTitle.AddComponent<Text>();
            sTitleTxt.text = "<b>SELECCIONA UN AMIGO DE LA VILLA</b>";
            UIFontHelper.ApplyCozyStyle(sTitleTxt, 18, Color.white, true);
            sTitleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform sTitleRT = selTitle.GetComponent<RectTransform>();
            sTitleRT.anchoredPosition = new Vector2(-15f, 185f);
            sTitleRT.sizeDelta = new Vector2(480, 36);

            // Container Grid
            GameObject gridGO = new GameObject("GridContainer");
            gridGO.transform.SetParent(selectionPanel.transform, false);
            friendsGridContainer = gridGO.transform;
            RectTransform gridRT = gridGO.AddComponent<RectTransform>();
            gridRT.anchoredPosition = new Vector2(-115f, 18f);
            gridRT.sizeDelta = new Vector2(380, 268);
            Image gridBg = gridGO.AddComponent<Image>();
            gridBg.color = new Color(0f, 0f, 0f, 0.18f);
            gridBg.raycastTarget = true;
            gridGO.AddComponent<RectMask2D>();
            ScrollRect friendScroll = gridGO.AddComponent<ScrollRect>();
            friendScroll.horizontal = false;
            friendScroll.vertical = true;
            friendScroll.scrollSensitivity = 30;
            friendScroll.viewport = gridRT;
            GameObject gridContent = new GameObject("FriendsContent", typeof(RectTransform));
            gridContent.transform.SetParent(gridGO.transform, false);
            RectTransform contentRT = gridContent.GetComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0, 1);
            contentRT.anchorMax = Vector2.one;
            contentRT.pivot = new Vector2(0.5f, 1);
            contentRT.sizeDelta = Vector2.zero;
            friendsGridContainer = contentRT;
            friendScroll.content = contentRT;
            GridLayoutGroup glg = gridContent.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(114, 144);
            glg.spacing = new Vector2(8, 8);
            glg.padding = new RectOffset(6, 6, 6, 6);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            ContentSizeFitter fitter = gridContent.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Selection Preview & Details
            GameObject sPrevGO = new GameObject("SelPreview");
            sPrevGO.transform.SetParent(selectionPanel.transform, false);
            selectionPreviewImage = sPrevGO.AddComponent<Image>();
            selectionPreviewImage.preserveAspect = true;
            selectionPreviewImage.enabled = false;
            RectTransform sPrevRT = sPrevGO.GetComponent<RectTransform>();
            sPrevRT.anchoredPosition = new Vector2(200f, 70f);
            sPrevRT.sizeDelta = new Vector2(120, 140);

            GameObject sNameGO = new GameObject("SelName");
            sNameGO.transform.SetParent(selectionPanel.transform, false);
            selectionNameText = sNameGO.AddComponent<Text>();
            selectionNameText.text = "";
            UIFontHelper.ApplyCozyStyle(selectionNameText, 16, Color.white, true);
            selectionNameText.alignment = TextAnchor.MiddleCenter;
            selectionNameText.resizeTextForBestFit = true;
            selectionNameText.resizeTextMinSize = 14;
            selectionNameText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(18);
            RectTransform snRT = sNameGO.GetComponent<RectTransform>();
            snRT.anchoredPosition = new Vector2(200f, -24f);
            snRT.sizeDelta = new Vector2(210, 44);

            selectOutfitBlackBtn = CreateButton(selectionPanel.transform, new Vector2(145f, -84f), new Vector2(96, 56), "Negro", new Color(0.2f, 0.2f, 0.2f));
            selectOutfitWhiteBtn = CreateButton(selectionPanel.transform, new Vector2(255f, -84f), new Vector2(96, 56), "Blanco", new Color(0.85f, 0.85f, 0.85f));
            Text swTxt = selectOutfitWhiteBtn.GetComponentInChildren<Text>();
            if (swTxt != null) swTxt.color = Color.black;

            confirmSelectionBtn = CreateButton(selectionPanel.transform, new Vector2(200f, -154f), new Vector2(180, 56), "CONFIRMAR", new Color(0.2f, 0.65f, 0.35f));
            cancelSelectionBtn = CreateButton(selectionPanel.transform, new Vector2(-180f, -154f), new Vector2(150, 56), "VOLVER", new Color(0.5f, 0.5f, 0.5f));

            Sprite frameSprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (frameSprite != null)
            {
                GameObject frame = new GameObject("StaffWoodFrame", typeof(RectTransform), typeof(Image));
                frame.transform.SetParent(root.transform, false);
                RectTransform frameRT = frame.GetComponent<RectTransform>();
                frameRT.anchorMin = Vector2.zero; frameRT.anchorMax = Vector2.one;
                frameRT.offsetMin = frameRT.offsetMax = Vector2.zero;
                Image frameImage = frame.GetComponent<Image>();
                frameImage.sprite = frameSprite; frameImage.type = Image.Type.Sliced;
                frameImage.fillCenter = false; frameImage.raycastTarget = false;
                frameImage.pixelsPerUnitMultiplier = canvas.referencePixelsPerUnit / Mathf.Max(1, frameSprite.pixelsPerUnit);
            }

            // Close Btn en la raíz para estar visible y al frente tanto en Overview como en Selection
            closeBtn = CreateButton(root.transform, new Vector2(300f, 188f), new Vector2(48, 56), "✕", new Color(0.4f, 0.4f, 0.4f));
            closeBtn.transform.SetAsLastSibling();

            HookButtons();
            OpenOverviewPanel();
        }

        private Button CreateButton(Transform parent, Vector2 pos, Vector2 size, string text, Color color)
        {
            GameObject btnGO = new GameObject(text + "Btn");
            btnGO.transform.SetParent(parent, false);
            Image img = btnGO.AddComponent<Image>();
            img.color = color;
            string skin = color.g > color.r + 0.1f ? "ui_button_success_9slice" :
                (color.r > color.g + 0.1f || text.Length <= 2) ? "ui_button_danger_9slice" :
                color.r > 0.75f ? "ui_button_primary_9slice" : "ui_button_secondary_9slice";
            Sprite buttonSprite = Resources.Load<Sprite>("UI/Buttons/" + skin);
            if (buttonSprite != null)
            {
                img.sprite = buttonSprite; img.type = Image.Type.Sliced; img.color = Color.white;
                img.pixelsPerUnitMultiplier = 100f / Mathf.Max(1, buttonSprite.pixelsPerUnit);
            }
            Button btn = btnGO.AddComponent<Button>();
            RectTransform rt = btnGO.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size.x, Mathf.Max(56, size.y));

            GameObject tGO = new GameObject("Label");
            tGO.transform.SetParent(btnGO.transform, false);
            Text t = tGO.AddComponent<Text>();
            t.text = text;
            UIFontHelper.ApplyCozyStyle(t, 14, Color.white, true);
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 14;
            t.resizeTextMaxSize = Mathf.Max(14, UIFontHelper.ScaleFontSize(14));
            RectTransform trt = tGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(6, 3);
            trt.offsetMax = new Vector2(-6, -3);

            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);
            return btn;
        }
    }
}
