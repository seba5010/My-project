using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Economy;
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
        [SerializeField] private Text sueldoInfoText;
        [SerializeField] private Button pagarCajaBtn;
        [SerializeField] private Button pagarDebitoBtn;
        [SerializeField] private Button pagarMitadBtn;
        private bool sueldoHooked;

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
            GancharSueldo();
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
                if (currentHelperStatusText != null) currentHelperStatusText.text = "<b>Rol:</b> Ayudante de Cocina Activo" + (SueldoAyudante.TotalExigible > 0 ? "\nLa deuda del sueldo sigue igual si lo cambia o retira." : "");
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
            ActualizarSueldoDisplay(helperSO);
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
            var eligible = HelperIntroDialogUI.AyudantesParaMostrar();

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
                        pendingSelectedFriend = HelperIntroDialogUI.FichaCompleta(selected);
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
                RectTransform imgRt = cardUI.PreviewImage.rectTransform;
                imgRt.anchorMin = new Vector2(0.5f, 1f);
                imgRt.anchorMax = new Vector2(0.5f, 1f);
                imgRt.pivot = new Vector2(0.5f, 1f);
                imgRt.anchoredPosition = new Vector2(0f, -8f);
                imgRt.sizeDelta = new Vector2(110f, 120f);
            }

            if (cardUI.NameText != null)
            {
                // Base fija (no leer fontSize ya escalado) para no acumular multiplicadores con VDC_TextScale.
                cardUI.NameText.fontSize = UIFontHelper.ScaleFontSize(22);
                UIFontHelper.RegisterScaledText(cardUI.NameText, 22);
                cardUI.NameText.resizeTextForBestFit = true;
                cardUI.NameText.resizeTextMinSize = 16;
                cardUI.NameText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(22);
                cardUI.NameText.horizontalOverflow = HorizontalWrapMode.Wrap;
                cardUI.NameText.verticalOverflow = VerticalWrapMode.Overflow;
                cardUI.NameText.alignment = TextAnchor.MiddleCenter;
                cardUI.NameText.color = new Color(0.20f, 0.12f, 0.08f);
                RectTransform nameRT = cardUI.NameText.rectTransform;
                nameRT.anchorMin = new Vector2(0.03f, 0.12f);
                nameRT.anchorMax = new Vector2(0.97f, 0.40f);
                nameRT.offsetMin = Vector2.zero;
                nameRT.offsetMax = Vector2.zero;
            }

            if (cardUI.StatusText != null)
            {
                cardUI.StatusText.fontSize = UIFontHelper.ScaleFontSize(20);
                UIFontHelper.RegisterScaledText(cardUI.StatusText, 20);
                cardUI.StatusText.resizeTextForBestFit = true;
                cardUI.StatusText.resizeTextMinSize = 16;
                cardUI.StatusText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(20);
                cardUI.StatusText.color = new Color(0.20f, 0.12f, 0.08f);
                RectTransform statusRT = cardUI.StatusText.rectTransform;
                statusRT.anchorMin = new Vector2(0.02f, 0.01f);
                statusRT.anchorMax = new Vector2(0.98f, 0.14f);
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
                if (selectionNameText != null) selectionNameText.text = pendingSelectedFriend.displayName + (SueldoAyudante.TotalExigible > 0 ? "\nLa deuda del sueldo sigue igual." : "");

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
            rt.sizeDelta = new Vector2(1024, 590);
            rt.anchoredPosition = new Vector2(0f, -10f);

            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.96f, 0.92f, 0.82f, 0.98f);
            Sprite panelWood = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (panelWood != null)
            {
                bg.sprite = panelWood;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }

            GameObject inner = new GameObject("ParchmentInner", typeof(RectTransform), typeof(Image));
            inner.transform.SetParent(root.transform, false);
            RectTransform innerRt = inner.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(18f, 18f);
            innerRt.offsetMax = new Vector2(-18f, -18f);
            Image innerImg = inner.GetComponent<Image>();
            Sprite parchment = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (parchment != null) { innerImg.sprite = parchment; innerImg.type = Image.Type.Sliced; innerImg.color = Color.white; }
            else innerImg.color = new Color(0.96f, 0.92f, 0.82f, 0.98f);
            innerImg.raycastTarget = false;

            // Overview Panel
            overviewPanel = new GameObject("OverviewPanel");
            overviewPanel.transform.SetParent(root.transform, false);
            RectTransform ovRT = overviewPanel.AddComponent<RectTransform>();
            ovRT.anchorMin = Vector2.zero;
            ovRT.anchorMax = Vector2.one;
            ovRT.offsetMin = Vector2.zero;
            ovRT.offsetMax = Vector2.zero;

            // Title
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(overviewPanel.transform, false);
            Text titleTxt = titleGO.AddComponent<Text>();
            titleTxt.text = "<b>PERSONAL Y EQUIPO DE COCINA</b>";
            UIFontHelper.ApplyCozyStyle(titleTxt, 30, new Color(0.20f, 0.12f, 0.08f), true);
            titleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1f);
            titleRT.anchorMax = new Vector2(0.5f, 1f);
            titleRT.pivot = new Vector2(0.5f, 1f);
            titleRT.anchoredPosition = new Vector2(0f, -28f);
            titleRT.sizeDelta = new Vector2(760, 52);

            // Preview
            GameObject prevGO = new GameObject("Preview");
            prevGO.transform.SetParent(overviewPanel.transform, false);
            currentHelperPreview = prevGO.AddComponent<Image>();
            currentHelperPreview.preserveAspect = true;
            currentHelperPreview.enabled = false;
            RectTransform prevRT = prevGO.GetComponent<RectTransform>();
            prevRT.anchoredPosition = new Vector2(-210f, 40f);
            prevRT.sizeDelta = new Vector2(220, 260);

            // Name
            GameObject nameGO = new GameObject("Name");
            nameGO.transform.SetParent(overviewPanel.transform, false);
            currentHelperNameText = nameGO.AddComponent<Text>();
            currentHelperNameText.text = "";
            UIFontHelper.ApplyCozyStyle(currentHelperNameText, 24, new Color(0.20f, 0.12f, 0.08f), true);
            currentHelperNameText.alignment = TextAnchor.MiddleLeft;
            currentHelperNameText.resizeTextForBestFit = true;
            currentHelperNameText.resizeTextMinSize = 18;
            currentHelperNameText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(24);
            RectTransform nRT = nameGO.GetComponent<RectTransform>();
            nRT.anchoredPosition = new Vector2(150f, 120f);
            nRT.sizeDelta = new Vector2(420, 48);

            // Status
            GameObject statGO = new GameObject("Status");
            statGO.transform.SetParent(overviewPanel.transform, false);
            currentHelperStatusText = statGO.AddComponent<Text>();
            currentHelperStatusText.text = "";
            UIFontHelper.ApplyCozyStyle(currentHelperStatusText, 20, new Color(0.20f, 0.12f, 0.08f), true);
            currentHelperStatusText.alignment = TextAnchor.MiddleLeft;
            currentHelperStatusText.horizontalOverflow = HorizontalWrapMode.Wrap;
            currentHelperStatusText.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform stRT = statGO.GetComponent<RectTransform>();
            stRT.anchoredPosition = new Vector2(150f, 52f);
            stRT.sizeDelta = new Vector2(420, 96);

            // Change Outfit Buttons
            changeOutfitBlackBtn = CreateButton(overviewPanel.transform, new Vector2(60f, -40f), new Vector2(190, 56), "Uniforme Negro", new Color(0.2f, 0.2f, 0.2f));
            changeOutfitWhiteBtn = CreateButton(overviewPanel.transform, new Vector2(260f, -40f), new Vector2(190, 56), "Uniforme Blanco", new Color(0.85f, 0.85f, 0.85f));
            Text wTxt = changeOutfitWhiteBtn.GetComponentInChildren<Text>();
            if (wTxt != null) wTxt.color = Color.black;

            // Change Helper Btn
            changeHelperBtn = CreateButton(overviewPanel.transform, new Vector2(-40f, -158f), new Vector2(260, 58), "CAMBIAR AYUDANTE", new Color(0.2f, 0.65f, 0.35f));

            // Dismiss Helper Btn
            dismissHelperBtn = CreateButton(overviewPanel.transform, new Vector2(240f, -158f), new Vector2(220, 58), "RETIRAR", new Color(0.75f, 0.25f, 0.25f));

            // Selection Panel
            selectionPanel = new GameObject("SelectionPanel");
            selectionPanel.transform.SetParent(root.transform, false);
            RectTransform selRT = selectionPanel.AddComponent<RectTransform>();
            selRT.anchorMin = Vector2.zero;
            selRT.anchorMax = Vector2.one;
            selRT.offsetMin = Vector2.zero;
            selRT.offsetMax = Vector2.zero;

            GameObject selTitle = new GameObject("SelTitle");
            selTitle.transform.SetParent(selectionPanel.transform, false);
            Text sTitleTxt = selTitle.AddComponent<Text>();
            sTitleTxt.text = "<b>SELECCIONA UN AMIGO DE LA VILLA</b>";
            UIFontHelper.ApplyCozyStyle(sTitleTxt, 30, new Color(0.20f, 0.12f, 0.08f), true);
            sTitleTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform sTitleRT = selTitle.GetComponent<RectTransform>();
            sTitleRT.anchorMin = new Vector2(0.5f, 1f);
            sTitleRT.anchorMax = new Vector2(0.5f, 1f);
            sTitleRT.pivot = new Vector2(0.5f, 1f);
            sTitleRT.anchoredPosition = new Vector2(0f, -28f);
            sTitleRT.sizeDelta = new Vector2(760, 52);

            // Container Grid
            GameObject gridGO = new GameObject("GridContainer");
            gridGO.transform.SetParent(selectionPanel.transform, false);
            friendsGridContainer = gridGO.transform;
            RectTransform gridRT = gridGO.AddComponent<RectTransform>();
            gridRT.anchorMin = new Vector2(0.5f, 0.5f);
            gridRT.anchorMax = new Vector2(0.5f, 0.5f);
            gridRT.pivot = new Vector2(0.5f, 0.5f);
            gridRT.anchoredPosition = new Vector2(-170f, -10f);
            gridRT.sizeDelta = new Vector2(560, 420);
            Image gridBg = gridGO.AddComponent<Image>();
            gridBg.color = new Color(0.72f, 0.62f, 0.48f, 0.18f);
            gridBg.raycastTarget = true;
            gridGO.AddComponent<RectMask2D>();
            ScrollRect friendScroll = gridGO.AddComponent<ScrollRect>();
            friendScroll.horizontal = false;
            friendScroll.vertical = true;
            friendScroll.scrollSensitivity = 35;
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
            glg.cellSize = new Vector2(160, 210);
            glg.spacing = new Vector2(12, 12);
            glg.padding = new RectOffset(8, 8, 8, 8);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.childAlignment = TextAnchor.UpperCenter;
            ContentSizeFitter fitter = gridContent.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Selection Preview & Details
            GameObject sPrevGO = new GameObject("SelPreview");
            sPrevGO.transform.SetParent(selectionPanel.transform, false);
            selectionPreviewImage = sPrevGO.AddComponent<Image>();
            selectionPreviewImage.preserveAspect = true;
            selectionPreviewImage.enabled = false;
            RectTransform sPrevRT = sPrevGO.GetComponent<RectTransform>();
            sPrevRT.anchorMin = new Vector2(0.5f, 0.5f);
            sPrevRT.anchorMax = new Vector2(0.5f, 0.5f);
            sPrevRT.pivot = new Vector2(0.5f, 0.5f);
            sPrevRT.anchoredPosition = new Vector2(300f, 90f);
            sPrevRT.sizeDelta = new Vector2(170, 200);

            GameObject sNameGO = new GameObject("SelName");
            sNameGO.transform.SetParent(selectionPanel.transform, false);
            selectionNameText = sNameGO.AddComponent<Text>();
            selectionNameText.text = "";
            UIFontHelper.ApplyCozyStyle(selectionNameText, 22, new Color(0.20f, 0.12f, 0.08f), true);
            selectionNameText.alignment = TextAnchor.MiddleCenter;
            selectionNameText.resizeTextForBestFit = true;
            selectionNameText.resizeTextMinSize = 18;
            selectionNameText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(24);
            RectTransform snRT = sNameGO.GetComponent<RectTransform>();
            snRT.anchorMin = new Vector2(0.5f, 0.5f);
            snRT.anchorMax = new Vector2(0.5f, 0.5f);
            snRT.pivot = new Vector2(0.5f, 0.5f);
            snRT.anchoredPosition = new Vector2(300f, -28f);
            snRT.sizeDelta = new Vector2(280, 48);

            selectOutfitBlackBtn = CreateButton(selectionPanel.transform, new Vector2(240f, -96f), new Vector2(120, 56), "Negro", new Color(0.2f, 0.2f, 0.2f));
            selectOutfitWhiteBtn = CreateButton(selectionPanel.transform, new Vector2(370f, -96f), new Vector2(120, 56), "Blanco", new Color(0.85f, 0.85f, 0.85f));
            Text swTxt = selectOutfitWhiteBtn.GetComponentInChildren<Text>();
            if (swTxt != null) swTxt.color = Color.black;

            confirmSelectionBtn = CreateButton(selectionPanel.transform, new Vector2(305f, -170f), new Vector2(240, 58), "CONFIRMAR", new Color(0.2f, 0.65f, 0.35f));
            cancelSelectionBtn = CreateButton(selectionPanel.transform, new Vector2(305f, -236f), new Vector2(240, 58), "VOLVER", new Color(0.5f, 0.5f, 0.5f));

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
            closeBtn = CreateButton(root.transform, new Vector2(468f, 252f), new Vector2(56, 56), "✕", new Color(0.75f, 0.25f, 0.25f));
            closeBtn.transform.SetAsLastSibling();

            HookButtons();
            OpenOverviewPanel();
        }

        // ------------------------------------------------------------- sueldo del ayudante

        private void GancharSueldo()
        {
            if (sueldoHooked) return;
            if (pagarCajaBtn != null) pagarCajaBtn.onClick.AddListener(() => PagarSueldo(false, false));
            if (pagarDebitoBtn != null) pagarDebitoBtn.onClick.AddListener(() => PagarSueldo(true, false));
            if (pagarMitadBtn != null) pagarMitadBtn.onClick.AddListener(() => PagarSueldo(false, true));
            if (pagarCajaBtn != null && pagarDebitoBtn != null && pagarMitadBtn != null) sueldoHooked = true;
        }

        private void PagarSueldo(bool conDebito, bool mitad)
        {
            bool ok = mitad
                ? SueldoAyudante.PagarMitad(false) || SueldoAyudante.PagarMitad(true)
                : SueldoAyudante.Pagar(conDebito);
            if (ok)
                HUDController.NotifyPlayer(mitad ? "Pagaste la mitad del sueldo. El resto queda para la próxima fecha." : "Sueldo del ayudante pagado.", 5f);
            else
                HUDController.NotifyPlayer("No te alcanza la plata para el sueldo.", 5f);
            RefreshOverviewDisplay();
        }

        private void EnsureSueldoUI()
        {
            GancharSueldo();
            if (overviewPanel == null) return;

            if (sueldoInfoText == null)
            {
                GameObject infoGO = new GameObject("SueldoInfo", typeof(RectTransform));
                infoGO.transform.SetParent(overviewPanel.transform, false);
                sueldoInfoText = infoGO.AddComponent<Text>();
                sueldoInfoText.text = "";
                UIFontHelper.ApplyCozyStyle(sueldoInfoText, 16, new Color(0.20f, 0.12f, 0.08f), false);
                sueldoInfoText.alignment = TextAnchor.MiddleLeft;
                sueldoInfoText.horizontalOverflow = HorizontalWrapMode.Wrap;
                sueldoInfoText.verticalOverflow = VerticalWrapMode.Overflow;
                sueldoInfoText.resizeTextForBestFit = true;
                sueldoInfoText.resizeTextMinSize = 16;
                sueldoInfoText.resizeTextMaxSize = Mathf.Max(16, UIFontHelper.ScaleFontSize(16));
                UIFontHelper.RegisterScaledText(sueldoInfoText, 16, 16);
                sueldoInfoText.raycastTarget = false;
                RectTransform infoRT = sueldoInfoText.GetComponent<RectTransform>();
                infoRT.anchoredPosition = new Vector2(150f, -98f);
                infoRT.sizeDelta = new Vector2(470, 58);
            }

            if (pagarCajaBtn == null)
                pagarCajaBtn = CreateButton(overviewPanel.transform, new Vector2(-155f, -218f), new Vector2(170, 56), "PAGAR CAJA", new Color(0.85f, 0.65f, 0.20f));
            if (pagarDebitoBtn == null)
                pagarDebitoBtn = CreateButton(overviewPanel.transform, new Vector2(25f, -218f), new Vector2(180, 56), "PAGAR DÉBITO", new Color(0.25f, 0.45f, 0.75f));
            if (pagarMitadBtn == null)
                pagarMitadBtn = CreateButton(overviewPanel.transform, new Vector2(215f, -218f), new Vector2(190, 56), "PAGAR LA MITAD", new Color(0.20f, 0.65f, 0.35f));

            GancharSueldo();
        }

        private void ActualizarSueldoDisplay(CharacterSO helperSO)
        {
            EnsureSueldoUI();
            SueldoAyudante.RefrescarAyudante();

            int nivel = SueldoAyudante.NivelRestaurante();
            int juntado = SueldoAyudante.Acumulado;
            int porPagar = SueldoAyudante.PorPagar;
            int exigible = SueldoAyudante.TotalExigible;
            bool mostrar = helperSO != null || exigible > 0;

            if (sueldoInfoText != null)
            {
                sueldoInfoText.gameObject.SetActive(mostrar);
                if (mostrar)
                {
                    string atraso = SueldoAyudante.EstaAtrasado ? " · ¡Atrasado!" : "";
                    string gracia = porPagar > 0 && !SueldoAyudante.EstaAtrasado ? " · en gracia" : "";
                    sueldoInfoText.text =
                        $"Sueldo del mes: {ChileanCurrency.Format(SueldoAyudante.SueldoDelMes(nivel))} ({SueldoAyudante.JornadaEtiqueta(nivel)})\n" +
                        $"Juntado: {ChileanCurrency.Format(juntado)} · Por pagar: {ChileanCurrency.Format(porPagar)}\n" +
                        $"Próximo pago en {SueldoAyudante.DiasParaProximoPago} días{gracia}{atraso}";
                }
            }

            var caja = EconomyManager.Instance;
            int mitad = SueldoAyudante.Mitad;
            if (pagarCajaBtn != null)
            {
                pagarCajaBtn.gameObject.SetActive(mostrar);
                pagarCajaBtn.interactable = mostrar && exigible > 0 && caja != null && caja.Coins >= exigible;
            }
            if (pagarDebitoBtn != null)
            {
                pagarDebitoBtn.gameObject.SetActive(mostrar);
                pagarDebitoBtn.interactable = mostrar && exigible > 0 && BancoAhorro.Saldo >= exigible;
            }
            if (pagarMitadBtn != null)
            {
                pagarMitadBtn.gameObject.SetActive(mostrar);
                pagarMitadBtn.interactable = mostrar && mitad > 0 &&
                    ((caja != null && caja.Coins >= mitad) || BancoAhorro.Saldo >= mitad);
            }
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
            UIFontHelper.ApplyCozyStyle(t, 20, Color.white, true);
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.raycastTarget = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 16;
            t.resizeTextMaxSize = Mathf.Max(20, UIFontHelper.ScaleFontSize(22));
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
