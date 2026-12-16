using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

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
        private bool buttonsHooked;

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
                Destroy(gameObject);
                return;
            }

            if (modalRoot != null) modalRoot.SetActive(false);
        }

        private void Start()
        {
            HookButtons();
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

        public static void ShowIfAvailable()
        {
            if (Instance != null)
            {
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
            HookButtons();
            strangerCandidate = candidateOverride ?? ResolveStrangerCandidate();

            if (modalRoot != null) modalRoot.SetActive(true);
            if (invitePanel != null) invitePanel.SetActive(true);
            if (selectionPanel != null) selectionPanel.SetActive(false);

            ApplySilhouetteVisual(strangerCandidate);

            if (inviteTitleText != null) inviteTitleText.text = StrangerDialogTitle;
            if (inviteBodyText != null) inviteBodyText.text = StrangerDialogBody;
            if (chooseHelperButton != null)
            {
                chooseHelperButton.interactable = strangerCandidate != null;
            }
        }

        /// <summary>
        /// Devuelve los personajes elegibles del pool oficial Resources/Characters (Friends),
        /// excluyendo al protagonista y exigiendo al menos un uniforme de chef completo (AGENTS 4.5).
        /// </summary>
        public static List<CharacterSO> GetEligibleHelperFriends()
        {
            var eligible = new List<CharacterSO>();
            var allCharacters = Resources.LoadAll<CharacterSO>("Characters");
            if (allCharacters == null || allCharacters.Length == 0) return eligible;

            string playerID = SaveManager.Instance != null && SaveManager.Instance.SaveData != null
                ? SaveManager.Instance.SaveData.selectedPlayerCharacterID
                : "";

            foreach (var ch in allCharacters)
            {
                if (ch == null || string.IsNullOrEmpty(ch.characterID)) continue;
                if (!string.IsNullOrEmpty(playerID) &&
                    string.Equals(ch.characterID, playerID, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (!ch.selectableAsHelper) continue;
                if (!ch.HasCompleteOutfit(CharacterOutfit.ChefWhite) &&
                    !ch.HasCompleteOutfit(CharacterOutfit.ChefBlack))
                {
                    continue;
                }

                eligible.Add(ch);
            }

            eligible.Sort((a, b) => string.Compare(a.characterID, b.characterID, StringComparison.OrdinalIgnoreCase));
            return eligible;
        }

        /// <summary>
        /// Selecciona un candidato Friend real de Resources/Characters que no esté visitando como comensal.
        /// Nunca inventa un dummy procedimental (AGENTS 4.5).
        /// </summary>
        public static CharacterSO ResolveStrangerCandidate()
        {
            var eligible = GetEligibleHelperFriends();
            foreach (var ch in eligible)
            {
                bool isVisiting = CustomerManager.Instance != null &&
                                  CustomerManager.Instance.IsFriendCurrentlyCustomer(ch.characterID);
                if (!isVisiting)
                {
                    return ch;
                }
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

            Sprite silhouetteSprite = candidate != null
                ? (candidate.GetPreviewSprite(CharacterOutfit.Normal, allowCrossOutfitFallback: false) ?? candidate.portrait)
                : null;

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
            CharacterSO candidate = strangerCandidate ?? ResolveStrangerCandidate();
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

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                var data = SaveManager.Instance.SaveData;
                data.selectedHelperCharacterID = candidate.characterID;
                data.helperChefOutfit = outfit;
                data.helperIntroTriggered = true;
                data.helperSelectionSkipped = false;
                SaveManager.Instance.SaveGame();
            }

            ApplyHelperToRestaurant(candidate, outfit);

            if (modalRoot != null) modalRoot.SetActive(false);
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

            if (modalRoot != null) modalRoot.SetActive(false);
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
            if (previewImage != null) previewImage.sprite = null;
            if (confirmHelperBtn != null) confirmHelperBtn.interactable = false;

            var allCharacters = Resources.LoadAll<CharacterSO>("Characters");

            string playerID = SaveManager.Instance != null && SaveManager.Instance.SaveData != null
                ? SaveManager.Instance.SaveData.selectedPlayerCharacterID
                : "";

            foreach (var ch in allCharacters)
            {
                if (ch == null) continue;
                // REGLA CRÍTICA: Excluir al protagonista
                if (!string.IsNullOrEmpty(playerID) && ch.characterID == playerID) continue;
                if (!ch.selectableAsHelper) continue;

                availableFriends.Add(ch);
            }

            PopulateGrid();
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
                }

                if (confirmHelperBtn != null)
                {
                    confirmHelperBtn.interactable = selectedHelperCharacter.HasCompleteOutfit(selectedHelperOutfit);
                }
            }
            else
            {
                if (previewImage != null) previewImage.sprite = null;
                if (blackOutfitBtn != null) blackOutfitBtn.interactable = false;
                if (whiteOutfitBtn != null) whiteOutfitBtn.interactable = false;
                if (confirmHelperBtn != null) confirmHelperBtn.interactable = false;
            }
        }

        private void OnConfirmHelperClicked()
        {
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

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                var data = SaveManager.Instance.SaveData;
                data.selectedHelperCharacterID = selectedHelperCharacter.characterID;
                data.helperChefOutfit = selectedHelperOutfit;
                data.helperIntroTriggered = true;
                data.helperSelectionSkipped = false;
                SaveManager.Instance.SaveGame();
            }

            // Spawn or update worker in WorkerManager
            ApplyHelperToRestaurant(selectedHelperCharacter, selectedHelperOutfit);

            if (modalRoot != null) modalRoot.SetActive(false);
            Debug.Log($"[HelperIntroDialogUI] ¡Ayudante {selectedHelperCharacter.displayName} contratado con uniforme {selectedHelperOutfit}!");
        }

        private void OnCancelSelectionClicked()
        {
            if (selectionPanel != null) selectionPanel.SetActive(false);
            if (invitePanel != null) invitePanel.SetActive(true);
        }

        public static void ApplyHelperToRestaurant(CharacterSO helperCharacter, CharacterOutfit outfit)
        {
            if (helperCharacter == null || string.IsNullOrEmpty(helperCharacter.characterID)) return;

            // REGLA CRÍTICA FASE 7.0.2: Validar outfit solicitado antes de aplicar
            if (!helperCharacter.HasCompleteOutfit(outfit))
            {
                Debug.LogError($"[HelperIntroDialogUI] No se puede aplicar el ayudante '{helperCharacter.displayName}' con vestuario {outfit} porque no está completo.");
                return;
            }

            // Garantizar que no se activen popups sobre la cabeza del ayudante (UAT-008 / VDC-L4-11)
            WorkerController.ShowHelperBubbles = false;

            if (WorkerManager.Instance != null)
            {
                // Buscar si ya hay un worker activo para asignarle apariencia
                if (WorkerManager.Instance.activeWorkers.Count > 0)
                {
                    var worker = WorkerManager.Instance.activeWorkers[0];
                    var app = worker.GetComponent<CharacterAppearanceController>();
                    if (app == null) app = worker.gameObject.AddComponent<CharacterAppearanceController>();
                    app.ApplyCharacter(helperCharacter, outfit);
                }
                else
                {
                    // REGLA CANÓNICA: El ayudante SIEMPRE debe ser uno de los personajes creados (Friends pool), nunca un dummy del sistema.
                    var helperWorkerSO = ScriptableObject.CreateInstance<WorkerSO>();
                    helperWorkerSO.workerID = $"worker_{helperCharacter.characterID}";
                    helperWorkerSO.workerName = helperCharacter.displayName;
                    helperWorkerSO.movementSpeed = 3.5f;
                    helperWorkerSO.carryCapacity = 1;
                    helperWorkerSO.canCleanTables = true;
                    helperWorkerSO.canCollectDishes = true;

                    Vector2Int spawnPos = WorkerManager.Instance.initialWorkerGrid;
                    if (spawnPos.x < 8 || spawnPos.x > 23 || spawnPos.y < 1 || spawnPos.y > 6)
                    {
                        spawnPos = new Vector2Int(16, 4);
                    }
                    WorkerManager.Instance.SpawnWorker(helperWorkerSO, spawnPos);
                    if (WorkerManager.Instance.activeWorkers.Count > 0)
                    {
                        var worker = WorkerManager.Instance.activeWorkers[0];
                        var app = worker.GetComponent<CharacterAppearanceController>();
                        if (app == null) app = worker.gameObject.AddComponent<CharacterAppearanceController>();
                        app.ApplyCharacter(helperCharacter, outfit);
                    }
                }
            }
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
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(620f, 380f);
            rt.anchoredPosition = Vector2.zero;

            Image bg = root.AddComponent<Image>();
            bg.color = new Color(0.12f, 0.14f, 0.18f, 0.98f);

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
            silRT.anchoredPosition = new Vector2(95f, 20f);
            silRT.sizeDelta = new Vector2(120f, 170f);
            dialog.candidateSilhouetteImage = silImg;

            // Título del diálogo con el desconocido
            GameObject titleGO = new GameObject("InviteTitle", typeof(RectTransform));
            titleGO.transform.SetParent(root.transform, false);
            Text titleTxt = titleGO.AddComponent<Text>();
            UIFontHelper.ApplyCozyStyle(titleTxt, 20, new Color(1f, 0.90f, 0.62f), true);
            titleTxt.alignment = TextAnchor.MiddleLeft;
            titleTxt.raycastTarget = false;
            RectTransform titleRT = titleGO.GetComponent<RectTransform>();
            titleRT.anchoredPosition = new Vector2(75f, 110f);
            titleRT.sizeDelta = new Vector2(400f, 44f);
            dialog.inviteTitleText = titleTxt;

            // Diálogo corto con el desconocido
            GameObject bodyGO = new GameObject("InviteBody", typeof(RectTransform));
            bodyGO.transform.SetParent(root.transform, false);
            Text bodyTxt = bodyGO.AddComponent<Text>();
            UIFontHelper.ApplyCozyStyle(bodyTxt, 16, Color.white, false);
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.raycastTarget = false;
            RectTransform bodyRT = bodyGO.GetComponent<RectTransform>();
            bodyRT.anchoredPosition = new Vector2(75f, 10f);
            bodyRT.sizeDelta = new Vector2(400f, 140f);
            dialog.inviteBodyText = bodyTxt;

            // Botón Aceptar
            GameObject acceptGO = new GameObject("AcceptBtn", typeof(RectTransform));
            acceptGO.transform.SetParent(root.transform, false);
            Image aBg = acceptGO.AddComponent<Image>();
            aBg.color = new Color(0.20f, 0.62f, 0.34f);
            Button aBtn = acceptGO.AddComponent<Button>();
            UIFontHelper.SetupButton(aBtn, 1.06f, 0.94f);
            RectTransform aRT = acceptGO.GetComponent<RectTransform>();
            aRT.anchoredPosition = new Vector2(130f, -125f);
            aRT.sizeDelta = new Vector2(190f, 50f);
            dialog.chooseHelperButton = aBtn;

            GameObject aTextGO = new GameObject("Label", typeof(RectTransform));
            aTextGO.transform.SetParent(acceptGO.transform, false);
            Text aTxt = aTextGO.AddComponent<Text>();
            aTxt.text = "ACEPTAR";
            UIFontHelper.ApplyCozyStyle(aTxt, 17, Color.white, true);
            aTxt.alignment = TextAnchor.MiddleCenter;
            aTxt.raycastTarget = false;
            aTextGO.GetComponent<RectTransform>().sizeDelta = aRT.sizeDelta;

            // Botón Rechazar
            GameObject rejectGO = new GameObject("RejectBtn", typeof(RectTransform));
            rejectGO.transform.SetParent(root.transform, false);
            Image rBg = rejectGO.AddComponent<Image>();
            rBg.color = new Color(0.45f, 0.48f, 0.52f);
            Button rBtn = rejectGO.AddComponent<Button>();
            UIFontHelper.SetupButton(rBtn, 1.06f, 0.94f);
            RectTransform rRT = rejectGO.GetComponent<RectTransform>();
            rRT.anchoredPosition = new Vector2(-130f, -125f);
            rRT.sizeDelta = new Vector2(190f, 50f);
            dialog.notNowButton = rBtn;

            GameObject rTextGO = new GameObject("Label", typeof(RectTransform));
            rTextGO.transform.SetParent(rejectGO.transform, false);
            Text rTxt = rTextGO.AddComponent<Text>();
            rTxt.text = "RECHAZAR";
            UIFontHelper.ApplyCozyStyle(rTxt, 17, Color.white, true);
            rTxt.alignment = TextAnchor.MiddleCenter;
            rTxt.raycastTarget = false;
            rTextGO.GetComponent<RectTransform>().sizeDelta = rRT.sizeDelta;

            dialog.HookButtons();
            dialog.OpenInviteModal();
        }
    }
}
