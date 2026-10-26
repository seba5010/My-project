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
        private bool buttonsHooked;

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

            if (menuRoot != null) menuRoot.SetActive(false);
        }

        private void Start()
        {
            HookButtons();
        }

        private void HookButtons()
        {
            if (buttonsHooked) return;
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

        public static void CreateFallbackModal()
        {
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
            OpenSelectionPanel();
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
            if (menuRoot == null)
            {
                CreateFallbackMenuUI();
            }

            if (menuRoot == null) return;

            menuRoot.SetActive(true);
            // Sin ayudante contratado, mostrar inmediatamente los personajes elegibles.
            // Evita abrir una ficha vacía que parece un panel roto.
            if (ResolveCurrentHelper() == null) OpenSelectionPanel();
            else OpenOverviewPanel();
        }

        public void Close()
        {
            if (menuRoot != null) menuRoot.SetActive(false);
        }

        private static Canvas FindInterfaceCanvas()
        {
            HUDController hud = Object.FindAnyObjectByType<HUDController>();
            Canvas hudCanvas = hud != null ? hud.GetComponentInParent<Canvas>() : null;
            if (hudCanvas != null && hudCanvas.rootCanvas.renderMode != RenderMode.WorldSpace) return hudCanvas.rootCanvas;
            foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
                if (canvas.isRootCanvas && canvas.renderMode != RenderMode.WorldSpace && canvas.name != "PhoneCanvas_Root") return canvas;
            GameObject go = new GameObject("StaffCanvas_Root", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas created = go.GetComponent<Canvas>();
            created.renderMode = RenderMode.ScreenSpaceOverlay;
            created.sortingOrder = 520;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            return created;
        }

        private void LateUpdate()
        {
            if (menuRoot == null || !menuRoot.activeInHierarchy) return;
            RectTransform rect = menuRoot.transform as RectTransform;
            Canvas canvas = menuRoot.GetComponentInParent<Canvas>();
            if (rect == null || canvas == null || canvas.rootCanvas.renderMode == RenderMode.WorldSpace) return;
            float scale = Mathf.Max(0.01f, canvas.rootCanvas.scaleFactor);
            float fit = Mathf.Min(Screen.height > Screen.width ? float.PositiveInfinity : 1f,
                Mathf.Max(1, Screen.safeArea.width / scale - 40) / Mathf.Max(1, rect.rect.width),
                Mathf.Max(1, Screen.safeArea.height / scale - 40) / Mathf.Max(1, rect.rect.height));
            rect.localScale = Vector3.one * fit;
            MainMenuController.ClampPanelToParent(rect, 20);
        }

        private void OpenOverviewPanel()
        {
            if (overviewPanel != null) overviewPanel.SetActive(true);
            if (selectionPanel != null) selectionPanel.SetActive(false);

            RefreshOverviewDisplay();
        }

        private void RefreshOverviewDisplay()
        {
            CharacterOutfit outfit = SaveManager.Instance?.SaveData?.helperChefOutfit ?? CharacterOutfit.ChefWhite;
            CharacterSO helperSO = ResolveCurrentHelper();

            if (helperSO != null)
            {
                if (currentHelperNameText != null) currentHelperNameText.text = helperSO.displayName;
                if (currentHelperStatusText != null) currentHelperStatusText.text = "<b>Rol:</b> Ayudante de Cocina Activo";
                if (currentHelperPreview != null)
                {
                    // Fallback solo de presentación: no cambia el uniforme guardado ni habilita
                    // acciones para un outfit incompleto.
                    currentHelperPreview.sprite = helperSO.GetPreviewSprite(outfit, allowCrossOutfitFallback: false)
                        ?? helperSO.normalPreview
                        ?? helperSO.portrait;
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
            string helperID = SaveManager.Instance?.SaveData?.selectedHelperCharacterID ?? "";
            if (string.IsNullOrWhiteSpace(helperID)) return null;

            string normalizedID = helperID.Trim();
            CharacterSO direct = Resources.Load<CharacterSO>($"Characters/{normalizedID}");
            if (direct != null) return direct;

            // Recupera partidas antiguas con diferencias de mayúsculas o con el nombre
            // del asset en vez del characterID canónico.
            foreach (CharacterSO candidate in Resources.LoadAll<CharacterSO>("Characters"))
            {
                if (candidate == null) continue;
                if (string.Equals(candidate.characterID, normalizedID, System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(candidate.name, normalizedID, System.StringComparison.OrdinalIgnoreCase))
                    return candidate;
            }
            return null;
        }

        private void SetCurrentHelperOutfit(CharacterOutfit outfit)
        {
            string helperID = SaveManager.Instance?.SaveData?.selectedHelperCharacterID ?? "";
            if (string.IsNullOrEmpty(helperID)) return;

            CharacterSO helperSO = Resources.Load<CharacterSO>($"Characters/{helperID}");
            if (helperSO == null || !helperSO.HasCompleteOutfit(outfit))
            {
                Debug.LogWarning($"[StaffMenuUI] No se puede cambiar al uniforme {outfit} porque no está completo para '{(helperSO != null ? helperSO.displayName : helperID)}'.");
                return;
            }

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.helperChefOutfit = outfit;
                SaveManager.Instance.SaveGame();
            }

            HelperIntroDialogUI.ApplyHelperToRestaurant(helperSO, outfit);
            RefreshOverviewDisplay();
        }

        private void OnDismissHelperClicked()
        {
            string oldHelperID = SaveManager.Instance?.SaveData?.selectedHelperCharacterID ?? "";
            if (string.IsNullOrEmpty(oldHelperID)) return;

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.selectedHelperCharacterID = "";
                SaveManager.Instance.SaveGame();
            }

            // Despawnear worker activo en runtime para no dejar huérfanos visuales
            if (WorkerManager.Instance != null && WorkerManager.Instance.activeWorkers.Count > 0)
            {
                var worker = WorkerManager.Instance.activeWorkers[0];
                WorkerManager.Instance.DespawnWorker(worker);
            }

            Debug.Log($"[StaffMenuUI] Ayudante '{oldHelperID}' retirado. Reingresa de inmediato al pool de comensales elegibles.");
            RefreshOverviewDisplay();
        }

        private void OpenSelectionPanel()
        {
            if (overviewPanel != null) overviewPanel.SetActive(false);
            if (selectionPanel != null) selectionPanel.SetActive(true);

            LoadEligibleFriends();
        }

        private void LoadEligibleFriends()
        {
            availableFriends.Clear();
            var allCharacters = Resources.LoadAll<CharacterSO>("Characters");

            string playerID = SaveManager.Instance?.SaveData?.selectedPlayerCharacterID ?? "";
            string currentHelperID = SaveManager.Instance?.SaveData?.selectedHelperCharacterID ?? "";

            foreach (var ch in allCharacters)
            {
                if (ch == null) continue;
                // Excluir al protagonista (Sección 10)
                if (!string.IsNullOrEmpty(playerID) && ch.characterID.Equals(playerID, System.StringComparison.OrdinalIgnoreCase)) continue;
                // Excluir al ayudante que ya está contratado
                if (!string.IsNullOrEmpty(currentHelperID) && ch.characterID.Equals(currentHelperID, System.StringComparison.OrdinalIgnoreCase)) continue;
                if (!ch.selectableAsHelper) continue;

                availableFriends.Add(ch);
            }

            // REGLA CRÍTICA FASE 7.0.2: NO preseleccionar automáticamente al primer amigo (podría ser comensal activo)
            // Sin embargo, preservar pendingSelectedFriend si ya hay uno seleccionado y sigue siendo elegible
            bool friendStillEligible = availableFriends.Exists(f => f.characterID.Equals(pendingSelectedFriend?.characterID, System.StringComparison.OrdinalIgnoreCase));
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
                friendsGridContainer.GetChild(i).gameObject.SetActive(false);
                Destroy(friendsGridContainer.GetChild(i).gameObject);
            }

            foreach (var friend in availableFriends)
            {
                bool isCurrentlyCustomer = CustomerManager.Instance != null && CustomerManager.Instance.IsFriendCurrentlyCustomer(friend.characterID);

                CharacterCardUI.CreateProceduralCard(
                    friendsGridContainer,
                    friend,
                    isCurrentlyCustomer,
                    (selected) =>
                    {
                        pendingSelectedFriend = selected;
                        UpdateSelectionDisplay();
                    }
                );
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
                    selectionPreviewImage.sprite = pendingSelectedFriend.GetPreviewSprite(pendingSelectedOutfit, allowCrossOutfitFallback: false)
                        ?? pendingSelectedFriend.normalPreview
                        ?? pendingSelectedFriend.portrait;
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

            string playerID = SaveManager.Instance?.SaveData?.selectedPlayerCharacterID ?? "";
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
                FloatingTextManager.Instance?.ShowWarning("Este amigo está visitando el restaurante", Vector3.zero);
                return;
            }

            string oldHelperID = SaveManager.Instance?.SaveData?.selectedHelperCharacterID ?? "";

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                var data = SaveManager.Instance.SaveData;
                data.selectedHelperCharacterID = pendingSelectedFriend.characterID;
                data.helperChefOutfit = pendingSelectedOutfit;
                data.helperIntroTriggered = true;
                data.helperSelectionSkipped = false;
                SaveManager.Instance.SaveGame();
            }

            // Aplicar nuevo helper a la escena de restaurante
            HelperIntroDialogUI.ApplyHelperToRestaurant(pendingSelectedFriend, pendingSelectedOutfit);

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

            RectTransform rt = root.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(620, 420);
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
            RectTransform nRT = nameGO.GetComponent<RectTransform>();
            nRT.anchoredPosition = new Vector2(80f, 60f);
            nRT.sizeDelta = new Vector2(280, 40);

            // Status
            GameObject statGO = new GameObject("Status");
            statGO.transform.SetParent(overviewPanel.transform, false);
            currentHelperStatusText = statGO.AddComponent<Text>();
            currentHelperStatusText.text = "";
            UIFontHelper.ApplyCozyStyle(currentHelperStatusText, 15, new Color(0.85f, 0.88f, 0.92f), true);
            currentHelperStatusText.alignment = TextAnchor.MiddleLeft;
            RectTransform stRT = statGO.GetComponent<RectTransform>();
            stRT.anchoredPosition = new Vector2(80f, 10f);
            stRT.sizeDelta = new Vector2(280, 50);

            // Change Outfit Buttons
            changeOutfitBlackBtn = CreateButton(overviewPanel.transform, new Vector2(0f, -50f), new Vector2(130, 40), "Uniforme Negro", new Color(0.2f, 0.2f, 0.2f));
            changeOutfitWhiteBtn = CreateButton(overviewPanel.transform, new Vector2(140f, -50f), new Vector2(130, 40), "Uniforme Blanco", new Color(0.85f, 0.85f, 0.85f));
            Text wTxt = changeOutfitWhiteBtn.GetComponentInChildren<Text>();
            if (wTxt != null) wTxt.color = Color.black;

            // Change Helper Btn
            changeHelperBtn = CreateButton(overviewPanel.transform, new Vector2(-70f, -120f), new Vector2(180, 45), "CAMBIAR AYUDANTE", new Color(0.2f, 0.65f, 0.35f));

            // Dismiss Helper Btn
            dismissHelperBtn = CreateButton(overviewPanel.transform, new Vector2(120f, -120f), new Vector2(160, 45), "RETIRAR", new Color(0.75f, 0.25f, 0.25f));

            // Close Btn
            closeBtn = CreateButton(overviewPanel.transform, new Vector2(260f, 175f), new Vector2(40, 40), "✕", new Color(0.4f, 0.4f, 0.4f));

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
            sTitleRT.anchoredPosition = new Vector2(0f, 170f);
            sTitleRT.sizeDelta = new Vector2(450, 35);

            // Container Grid
            GameObject gridGO = new GameObject("GridContainer");
            gridGO.transform.SetParent(selectionPanel.transform, false);
            friendsGridContainer = gridGO.transform;
            RectTransform gridRT = gridGO.AddComponent<RectTransform>();
            gridRT.anchoredPosition = new Vector2(-90f, 10f);
            gridRT.sizeDelta = new Vector2(360, 240);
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
            glg.cellSize = new Vector2(100, 110);
            glg.spacing = new Vector2(10, 10);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            ContentSizeFitter fitter = gridContent.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Selection Preview & Details
            GameObject sPrevGO = new GameObject("SelPreview");
            sPrevGO.transform.SetParent(selectionPanel.transform, false);
            selectionPreviewImage = sPrevGO.AddComponent<Image>();
            selectionPreviewImage.preserveAspect = true;
            RectTransform sPrevRT = sPrevGO.GetComponent<RectTransform>();
            sPrevRT.anchoredPosition = new Vector2(180f, 50f);
            sPrevRT.sizeDelta = new Vector2(120, 140);

            GameObject sNameGO = new GameObject("SelName");
            sNameGO.transform.SetParent(selectionPanel.transform, false);
            selectionNameText = sNameGO.AddComponent<Text>();
            selectionNameText.text = "";
            UIFontHelper.ApplyCozyStyle(selectionNameText, 16, Color.white, true);
            selectionNameText.alignment = TextAnchor.MiddleCenter;
            RectTransform snRT = sNameGO.GetComponent<RectTransform>();
            snRT.anchoredPosition = new Vector2(180f, -30f);
            snRT.sizeDelta = new Vector2(160, 30);

            selectOutfitBlackBtn = CreateButton(selectionPanel.transform, new Vector2(120f, -80f), new Vector2(90, 35), "Negro", new Color(0.2f, 0.2f, 0.2f));
            selectOutfitWhiteBtn = CreateButton(selectionPanel.transform, new Vector2(220f, -80f), new Vector2(90, 35), "Blanco", new Color(0.85f, 0.85f, 0.85f));
            Text swTxt = selectOutfitWhiteBtn.GetComponentInChildren<Text>();
            if (swTxt != null) swTxt.color = Color.black;

            confirmSelectionBtn = CreateButton(selectionPanel.transform, new Vector2(170f, -140f), new Vector2(160, 45), "CONFIRMAR", new Color(0.2f, 0.65f, 0.35f));
            cancelSelectionBtn = CreateButton(selectionPanel.transform, new Vector2(-150f, -140f), new Vector2(140, 45), "VOLVER", new Color(0.5f, 0.5f, 0.5f));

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
            t.raycastTarget = false;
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
