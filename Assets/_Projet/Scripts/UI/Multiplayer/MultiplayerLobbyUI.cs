using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network;
using VillaDelChef.Network.Transport;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Interfaz del Lobby Multijugador P2P de Villa del Chef.
    /// Permite crear salas locales (Wi-Fi LAN / Bluetooth), buscar anfitriones automáticamente
    /// por UDP Broadcast, o ingresar IP manual para cooperativo, versus y trade.
    /// </summary>
    public class MultiplayerLobbyUI : MonoBehaviour
    {
        public static MultiplayerLobbyUI Instance { get; private set; }

        [Header("Root Panel")]
        [SerializeField] private GameObject lobbyRoot;
        public RectTransform windowTransform;

        [Header("Mode Buttons")]
        [SerializeField] private Button coopModeButton;
        [SerializeField] private Button chefVsChefModeButton;
        [SerializeField] private Button tradeModeButton;

        [Header("Host & Join Actions")]
        [SerializeField] private Button createRoomButton;
        [SerializeField] private Button searchLanRoomsButton;
        [SerializeField] private InputField manualIpInput;
        [SerializeField] private Button manualConnectButton;
        [SerializeField] private Button disconnectButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button qaVsToggleButton;
        [SerializeField] private Button openModeViewButton;
        private Text _qaVsToggleText;

        [Header("Status & Lists")]
        [SerializeField] private Text statusText;
        [SerializeField] private Button createOnlineButton;
        [SerializeField] private Button joinOnlineButton;
        [SerializeField] private InputField onlineCodeInput;
        [SerializeField] private Transform hostListContainer;
        [SerializeField] private GameObject hostItemPrefab;

        private MultiplayerGameMode _selectedMode = MultiplayerGameMode.Coop;
        private readonly List<GameObject> _spawnedHostItems = new List<GameObject>();

        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;
        private float _lastScaleFactor = -1f;
        // Cache del Canvas: AdaptToScreen corre en LateUpdate y no debe pagar
        // GetComponentInParent cada frame mientras el lobby está abierto.
        private Canvas _cachedCanvas;

        /// <summary>
        /// Muestra el lobby multijugador, asegurando su existencia procedural y anidado en el Canvas de pantalla adecuado.
        /// </summary>
        public static MultiplayerLobbyUI ShowLobby()
        {
            MultiplayerLobbyUI ui = Instance;
            if (ui == null)
            {
#if UNITY_2023_1_OR_NEWER
                ui = UnityEngine.Object.FindAnyObjectByType<MultiplayerLobbyUI>(FindObjectsInactive.Include);
#else
                ui = UnityEngine.Object.FindObjectOfType<MultiplayerLobbyUI>();
#endif
            }

            if (ui == null)
            {
                Canvas canvas = UICanvasHelper.GetModalOverlayCanvas();
                GameObject rootGO = new GameObject("Modal_MultiplayerLobby", typeof(RectTransform));
                rootGO.transform.SetParent(canvas.transform, false);
                ui = rootGO.AddComponent<MultiplayerLobbyUI>();
            }

            ui.EnsureUIHierarchy();
            ui.Show();
            ui.AdaptToScreen(true);
            return ui;
        }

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

            EnsureUIHierarchy();
            if (lobbyRoot != null && lobbyRoot != gameObject) lobbyRoot.SetActive(false);
            RegisterListeners();
        }

        private void Start()
        {
            if (LanDiscoveryBeacon.Instance != null)
            {
                LanDiscoveryBeacon.Instance.OnHostsUpdated += RefreshHostsList;
            }

            if (MultiplayerManager.Instance != null)
            {
                MultiplayerManager.Instance.OnSessionStarted += HandleSessionStarted;
                MultiplayerManager.Instance.OnSessionEnded += HandleSessionEnded;
                MultiplayerManager.Instance.OnOnlineRoomCreated += HandleOnlineRoom;
                MultiplayerManager.Instance.OnOnlineError += HandleOnlineError;
            }
        }

        private void Update()
        {
            if (Junta3UI.Abierta)
            {
                if (lobbyRoot != null && lobbyRoot.activeSelf) Hide(); // empezó la partida
                return;
            }
            if (lobbyRoot != null && lobbyRoot.activeSelf && EscapeRouter.TryConsume(EscapePriority.Panel))
            {
                Hide();
            }
        }

        private void LateUpdate()
        {
            if (lobbyRoot != null && lobbyRoot.activeSelf)
            {
                AdaptToScreen(false);
            }
        }

        public void AdaptToScreen(bool force = false)
        {
            if (windowTransform == null) return;
            if (_cachedCanvas == null) _cachedCanvas = windowTransform.GetComponentInParent<Canvas>();
            Canvas canvas = _cachedCanvas;
            if (canvas == null) return;

            float scaleFactor = canvas.rootCanvas != null ? Mathf.Max(0.01f, canvas.rootCanvas.scaleFactor) : 1f;
            Rect safe = Screen.safeArea;
            Vector2Int currentScreen = new Vector2Int(Screen.width, Screen.height);

            if (!force && safe == _lastSafeArea && currentScreen == _lastScreenSize && Mathf.Approximately(scaleFactor, _lastScaleFactor))
            {
                return;
            }

            _lastSafeArea = safe;
            _lastScreenSize = currentScreen;
            _lastScaleFactor = scaleFactor;

            float safeLogicalWidth = safe.width / scaleFactor;
            float safeLogicalHeight = safe.height / scaleFactor;

            const float baseWidth = 760f;
            const float baseHeight = 540f;
            const float margin = 24f;

            float fitScale = Mathf.Min(1f, (safeLogicalWidth - margin) / baseWidth, (safeLogicalHeight - margin) / baseHeight);
            fitScale = Mathf.Clamp(fitScale, 0.45f, 1.0f);

            windowTransform.localScale = Vector3.one * fitScale;
            windowTransform.sizeDelta = new Vector2(baseWidth, baseHeight);
            windowTransform.anchoredPosition = Vector2.zero;

            MainMenuController.ClampPanelToParent(windowTransform, 16f);
        }

        public void EnsureUIHierarchy()
        {
            if (lobbyRoot != null && windowTransform != null) return;

            lobbyRoot = gameObject;
            RectTransform rootRt = GetComponent<RectTransform>();
            if (rootRt == null) rootRt = gameObject.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;
            rootRt.localScale = Vector3.one;

            // 1. Backdrop oscuro de pantalla completa (clic para cerrar)
            Transform existingBd = transform.Find("Backdrop");
            if (existingBd == null)
            {
                GameObject bd = new GameObject("Backdrop", typeof(RectTransform), typeof(Image), typeof(Button));
                bd.transform.SetParent(transform, false);
                RectTransform bdRt = bd.GetComponent<RectTransform>();
                bdRt.anchorMin = Vector2.zero;
                bdRt.anchorMax = Vector2.one;
                bdRt.offsetMin = Vector2.zero;
                bdRt.offsetMax = Vector2.zero;
                Image bdImg = bd.GetComponent<Image>();
                bdImg.color = new Color(0f, 0f, 0f, 0.72f);
                bdImg.raycastTarget = true;
                Button bdBtn = bd.GetComponent<Button>();
                bdBtn.transition = Selectable.Transition.None;
                bdBtn.onClick.AddListener(Hide);
            }

            // 2. Ventana Modal Centrada (Window)
            Transform existingWin = transform.Find("Window");
            GameObject winGO;
            if (existingWin == null)
            {
                winGO = new GameObject("Window", typeof(RectTransform), typeof(Image), typeof(Outline));
                winGO.transform.SetParent(transform, false);
                windowTransform = winGO.GetComponent<RectTransform>();
                windowTransform.anchorMin = new Vector2(0.5f, 0.5f);
                windowTransform.anchorMax = new Vector2(0.5f, 0.5f);
                windowTransform.pivot = new Vector2(0.5f, 0.5f);
                windowTransform.sizeDelta = new Vector2(760f, 540f);
                windowTransform.anchoredPosition = Vector2.zero;

                Image winImg = winGO.GetComponent<Image>();
                winImg.color = new Color(0.12f, 0.13f, 0.18f, 0.98f);
                winImg.raycastTarget = true;

                Outline winOutline = winGO.GetComponent<Outline>();
                winOutline.effectColor = new Color(0.85f, 0.65f, 0.25f, 0.45f);
                winOutline.effectDistance = new Vector2(2f, -2f);
            }
            else
            {
                winGO = existingWin.gameObject;
                windowTransform = winGO.GetComponent<RectTransform>();
            }

            // 3. Encabezado
            if (winGO.transform.Find("Header") == null)
            {
                GameObject hGO = new GameObject("Header", typeof(RectTransform), typeof(Text));
                hGO.transform.SetParent(winGO.transform, false);
                RectTransform hRt = hGO.GetComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0f, 1f);
                hRt.anchorMax = new Vector2(1f, 1f);
                hRt.pivot = new Vector2(0.5f, 1f);
                hRt.sizeDelta = new Vector2(0f, 36f);
                hRt.anchoredPosition = new Vector2(0f, -12f);
                Text hTxt = hGO.GetComponent<Text>();
                hTxt.text = "JUGAR CON OTRO CHEF";
                UIFontHelper.ApplyCozyStyle(hTxt, 20, new Color(1f, 0.88f, 0.28f), true);
                hTxt.alignment = TextAnchor.MiddleCenter;
            }

            // 4. Botón de cierre '✕'
            if (closeButton == null)
            {
                Transform cBtnTrans = winGO.transform.Find("CloseBtn");
                GameObject cBtnGO;
                if (cBtnTrans == null)
                {
                    cBtnGO = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                    cBtnGO.transform.SetParent(winGO.transform, false);
                    RectTransform cRt = cBtnGO.GetComponent<RectTransform>();
                    cRt.anchorMin = new Vector2(1f, 1f);
                    cRt.anchorMax = new Vector2(1f, 1f);
                    cRt.pivot = new Vector2(1f, 1f);
                    cRt.sizeDelta = new Vector2(36f, 36f);
                    cRt.anchoredPosition = new Vector2(-12f, -12f);
                    Image cImg = cBtnGO.GetComponent<Image>();
                    cImg.color = new Color(0.85f, 0.25f, 0.25f, 1f);

                    GameObject cTxtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
                    cTxtGO.transform.SetParent(cBtnGO.transform, false);
                    RectTransform ctRt = cTxtGO.GetComponent<RectTransform>();
                    ctRt.anchorMin = Vector2.zero;
                    ctRt.anchorMax = Vector2.one;
                    ctRt.offsetMin = ctRt.offsetMax = Vector2.zero;
                    Text ct = cTxtGO.GetComponent<Text>();
                    ct.text = "✕";
                    UIFontHelper.ApplyCozyStyle(ct, 18, Color.white, true);
                    ct.alignment = TextAnchor.MiddleCenter;
                }
                else
                {
                    cBtnGO = cBtnTrans.gameObject;
                }
                closeButton = cBtnGO.GetComponent<Button>();
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Hide);
                UIFontHelper.SetupButton(closeButton, 1.10f, 0.90f);
            }

            // 5. Subtítulo explicativo
            if (winGO.transform.Find("Subtitle") == null)
            {
                GameObject subGO = new GameObject("Subtitle", typeof(RectTransform), typeof(Text));
                subGO.transform.SetParent(winGO.transform, false);
                RectTransform subRt = subGO.GetComponent<RectTransform>();
                subRt.anchorMin = new Vector2(0f, 1f);
                subRt.anchorMax = new Vector2(1f, 1f);
                subRt.pivot = new Vector2(0.5f, 1f);
                subRt.sizeDelta = new Vector2(-40f, 22f);
                subRt.anchoredPosition = new Vector2(0f, -48f);
                Text subTxt = subGO.GetComponent<Text>();
                subTxt.text = "Crea una sala y pásale el código a tu amigo, o jueguen en el mismo Wi-Fi.";
                UIFontHelper.ApplyCozyStyle(subTxt, 14, new Color(0.80f, 0.85f, 0.90f), true);
                subTxt.alignment = TextAnchor.MiddleCenter;
            }

            // 6. Barra de Selección de Modos (Coop, Vs, Trade)
            Transform tabsTrans = winGO.transform.Find("ModeTabs");
            GameObject tabsGO;
            if (tabsTrans == null)
            {
                tabsGO = new GameObject("ModeTabs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                tabsGO.transform.SetParent(winGO.transform, false);
                RectTransform tabsRt = tabsGO.GetComponent<RectTransform>();
                tabsRt.anchorMin = new Vector2(0f, 1f);
                tabsRt.anchorMax = new Vector2(1f, 1f);
                tabsRt.pivot = new Vector2(0.5f, 1f);
                tabsRt.sizeDelta = new Vector2(-36f, 34f);
                tabsRt.anchoredPosition = new Vector2(0f, -74f);

                HorizontalLayoutGroup hlg = tabsGO.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 8f;
                hlg.childControlWidth = true;
                hlg.childControlHeight = true;
                hlg.childForceExpandWidth = true;
                hlg.childForceExpandHeight = true;

                coopModeButton = CreateModeTabButton(tabsGO.transform, "TabCoop", "COOPERATIVO", new Color(0.20f, 0.42f, 0.25f));
                chefVsChefModeButton = CreateModeTabButton(tabsGO.transform, "TabVs", "CHEF VS CHEF", new Color(0.45f, 0.22f, 0.22f));
                tradeModeButton = CreateModeTabButton(tabsGO.transform, "TabTrade", "INTERCAMBIO", new Color(0.35f, 0.25f, 0.48f));
            }

            // 7. Fila por internet: crear sala con código o entrar con el código de un amigo
            if (winGO.transform.Find("OnlineRow") == null)
            {
                GameObject onGO = new GameObject("OnlineRow", typeof(RectTransform));
                onGO.transform.SetParent(winGO.transform, false);
                RectTransform onRt = onGO.GetComponent<RectTransform>();
                onRt.anchorMin = new Vector2(0f, 1f);
                onRt.anchorMax = new Vector2(1f, 1f);
                onRt.pivot = new Vector2(0.5f, 1f);
                onRt.sizeDelta = new Vector2(-36f, 38f);
                onRt.anchoredPosition = new Vector2(0f, -116f);

                createOnlineButton = CreateActionButton(onGO.transform, "CreateOnlineBtn", "Crear sala por internet",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    Vector2.zero, new Vector2(350f, 36f), new Color(0.24f, 0.54f, 0.28f));
                onlineCodeInput = CreateInput(onGO.transform, "OnlineCodeInput", "Código de tu amigo");
                onlineCodeInput.characterLimit = 9;
                joinOnlineButton = CreateActionButton(onGO.transform, "JoinOnlineBtn", "Entrar",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    Vector2.zero, new Vector2(105f, 36f), new Color(0.72f, 0.50f, 0.18f));
            }

            // 7b. Fila por Wi-Fi: crear, buscar o entrar por IP
            Transform actTrans = winGO.transform.Find("ActionRow");
            if (actTrans == null)
            {
                GameObject actGO = new GameObject("ActionRow", typeof(RectTransform));
                actGO.transform.SetParent(winGO.transform, false);
                RectTransform actRt = actGO.GetComponent<RectTransform>();
                actRt.anchorMin = new Vector2(0f, 1f);
                actRt.anchorMax = new Vector2(1f, 1f);
                actRt.pivot = new Vector2(0.5f, 1f);
                actRt.sizeDelta = new Vector2(-36f, 38f);
                actRt.anchoredPosition = new Vector2(0f, -162f);

                // Botón Crear Sala
                createRoomButton = CreateActionButton(actGO.transform, "CreateRoomBtn", "Crear por Wi-Fi",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0f), new Vector2(170f, 36f), new Color(0.24f, 0.54f, 0.28f));

                // Botón Buscar Salas LAN
                searchLanRoomsButton = CreateActionButton(actGO.transform, "SearchLanBtn", "Buscar por Wi-Fi",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(180f, 0f), new Vector2(170f, 36f), new Color(0.22f, 0.40f, 0.62f));

                // Campo Input de IP manual
                manualIpInput = CreateInput(actGO.transform, "IpInput", "IP del otro equipo");

                // Botón Conectar IP Manual
                manualConnectButton = CreateActionButton(actGO.transform, "ManualConnectBtn", "Conectar",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(0f, 0f), new Vector2(105f, 36f), new Color(0.72f, 0.50f, 0.18f));
            }

            // 8. Tarjeta de Estado
            Transform stTrans = winGO.transform.Find("StatusCard");
            if (stTrans == null)
            {
                GameObject stGO = new GameObject("StatusCard", typeof(RectTransform), typeof(Image));
                stGO.transform.SetParent(winGO.transform, false);
                RectTransform stRt = stGO.GetComponent<RectTransform>();
                stRt.anchorMin = new Vector2(0f, 1f);
                stRt.anchorMax = new Vector2(1f, 1f);
                stRt.pivot = new Vector2(0.5f, 1f);
                stRt.sizeDelta = new Vector2(-36f, 32f);
                stRt.anchoredPosition = new Vector2(0f, -208f);

                Image stImg = stGO.GetComponent<Image>();
                stImg.color = new Color(0.08f, 0.09f, 0.13f, 0.90f);

                GameObject stTxtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
                stTxtGO.transform.SetParent(stGO.transform, false);
                RectTransform sttRt = stTxtGO.GetComponent<RectTransform>();
                sttRt.anchorMin = Vector2.zero; sttRt.anchorMax = Vector2.one;
                sttRt.offsetMin = new Vector2(12, 4); sttRt.offsetMax = new Vector2(-12, -4);
                statusText = stTxtGO.GetComponent<Text>();
                UIFontHelper.ApplyCozyStyle(statusText, 13, new Color(0.92f, 0.92f, 0.96f), true);
                statusText.alignment = TextAnchor.MiddleLeft;
                statusText.supportRichText = true;
                statusText.raycastTarget = false;
                stImg.raycastTarget = false;
            }

            // 9. Título de la lista de salas
            if (winGO.transform.Find("ListHeader") == null)
            {
                GameObject lhGO = new GameObject("ListHeader", typeof(RectTransform), typeof(Text));
                lhGO.transform.SetParent(winGO.transform, false);
                RectTransform lhRt = lhGO.GetComponent<RectTransform>();
                lhRt.anchorMin = new Vector2(0f, 1f);
                lhRt.anchorMax = new Vector2(1f, 1f);
                lhRt.pivot = new Vector2(0f, 1f);
                lhRt.sizeDelta = new Vector2(-36f, 22f);
                lhRt.anchoredPosition = new Vector2(18f, -248f);
                Text lhTxt = lhGO.GetComponent<Text>();
                lhTxt.text = "Salas en tu Wi-Fi:";
                UIFontHelper.ApplyCozyStyle(lhTxt, 13, new Color(1f, 0.88f, 0.40f), true);
                lhTxt.alignment = TextAnchor.MiddleLeft;
                lhTxt.raycastTarget = false;
            }

            // 10. Scroll de Salas
            Transform scTrans = winGO.transform.Find("ScrollContainer");
            if (scTrans == null)
            {
                GameObject scGO = new GameObject("ScrollContainer", typeof(RectTransform), typeof(ScrollRect));
                scGO.transform.SetParent(winGO.transform, false);
                RectTransform scRt = scGO.GetComponent<RectTransform>();
                scRt.anchorMin = Vector2.zero;
                scRt.anchorMax = Vector2.one;
                scRt.offsetMin = new Vector2(18f, 54f);
                scRt.offsetMax = new Vector2(-18f, -276f);

                ScrollRect sr = scGO.GetComponent<ScrollRect>();
                sr.horizontal = false;
                sr.vertical = true;
                sr.movementType = ScrollRect.MovementType.Clamped;
                sr.scrollSensitivity = 25f;

                GameObject vpGO = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
                vpGO.transform.SetParent(scGO.transform, false);
                RectTransform vpRt = vpGO.GetComponent<RectTransform>();
                vpRt.anchorMin = Vector2.zero; vpRt.anchorMax = Vector2.one;
                vpRt.offsetMin = vpRt.offsetMax = Vector2.zero;

                GameObject cntGO = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
                cntGO.transform.SetParent(vpGO.transform, false);
                RectTransform cntRt = cntGO.GetComponent<RectTransform>();
                cntRt.anchorMin = new Vector2(0f, 1f);
                cntRt.anchorMax = new Vector2(1f, 1f);
                cntRt.pivot = new Vector2(0.5f, 1f);
                cntRt.sizeDelta = new Vector2(0f, 50f);

                VerticalLayoutGroup vlg = cntGO.GetComponent<VerticalLayoutGroup>();
                vlg.spacing = 6f;
                vlg.padding = new RectOffset(4, 4, 4, 4);
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;

                ContentSizeFitter csf = cntGO.GetComponent<ContentSizeFitter>();
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                sr.viewport = vpRt;
                sr.content = cntRt;
                hostListContainer = cntGO.transform;
            }

            // 11. Barra Inferior con botón Desconectar
            Transform footTrans = winGO.transform.Find("FooterRow");
            if (footTrans == null)
            {
                GameObject footGO = new GameObject("FooterRow", typeof(RectTransform));
                footGO.transform.SetParent(winGO.transform, false);
                RectTransform footRt = footGO.GetComponent<RectTransform>();
                footRt.anchorMin = new Vector2(0f, 0f);
                footRt.anchorMax = new Vector2(1f, 0f);
                footRt.pivot = new Vector2(0.5f, 0f);
                footRt.sizeDelta = new Vector2(-36f, 36f);
                footRt.anchoredPosition = new Vector2(0f, 12f);

                qaVsToggleButton = CreateActionButton(footGO.transform, "QaVsToggleBtn", "Probar VS: no",
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(0f, 0f), new Vector2(195f, 32f), new Color(0.32f, 0.28f, 0.18f));
                _qaVsToggleText = qaVsToggleButton.GetComponentInChildren<Text>();

                openModeViewButton = CreateActionButton(footGO.transform, "OpenModeViewBtn", "Abrir este modo",
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(10f, 0f), new Vector2(170f, 32f), new Color(0.22f, 0.44f, 0.56f));

                disconnectButton = CreateActionButton(footGO.transform, "DisconnectBtn", "Salir de la sala",
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                    new Vector2(0f, 0f), new Vector2(170f, 32f), new Color(0.55f, 0.20f, 0.20f));
            }

            if (closeButton != null) closeButton.transform.SetAsLastSibling();
            RefreshVsLockPresentation();
            RegisterListeners();
        }

        private InputField CreateInput(Transform parent, string name, string placeholder)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(-115f, 0f);
            rt.sizeDelta = new Vector2(220f, 36f);
            go.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.12f, 0.95f);

            InputField input = go.GetComponent<InputField>();
            input.placeholder = CreateInputText(go.transform, "Placeholder", placeholder, new Color(0.6f, 0.6f, 0.65f), false);
            input.textComponent = CreateInputText(go.transform, "Text", "", Color.white, true);
            input.textComponent.supportRichText = false;
            return input;
        }

        private static Text CreateInputText(Transform parent, string name, string value, Color color, bool bold)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(10f, 4f);
            rt.offsetMax = new Vector2(-10f, -4f);
            Text text = go.GetComponent<Text>();
            text.text = value;
            UIFontHelper.ApplyCozyStyle(text, 14, color, bold);
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }

        private Button CreateModeTabButton(Transform parent, string name, string label, Color color)
        {
            GameObject bGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            bGO.transform.SetParent(parent, false);
            Image img = bGO.GetComponent<Image>();
            img.color = color;
            Button btn = bGO.GetComponent<Button>();

            GameObject tGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tGO.transform.SetParent(bGO.transform, false);
            RectTransform trt = tGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            Text txt = tGO.GetComponent<Text>();
            txt.text = label;
            UIFontHelper.ApplyCozyStyle(txt, 13, Color.white, true);
            txt.alignment = TextAnchor.MiddleCenter;

            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);
            return btn;
        }

        private Button CreateActionButton(Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            GameObject bGO = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            bGO.transform.SetParent(parent, false);
            RectTransform rt = bGO.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = bGO.GetComponent<Image>();
            img.color = color;
            Button btn = bGO.GetComponent<Button>();

            GameObject tGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tGO.transform.SetParent(bGO.transform, false);
            RectTransform trt = tGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            Text txt = tGO.GetComponent<Text>();
            txt.text = label;
            UIFontHelper.ApplyCozyStyle(txt, 14, Color.white, true);
            txt.alignment = TextAnchor.MiddleCenter;

            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);
            return btn;
        }

        private void RegisterListeners()
        {
            if (coopModeButton != null)
            {
                coopModeButton.onClick.RemoveAllListeners();
                coopModeButton.onClick.AddListener(() => SelectMode(MultiplayerGameMode.Coop));
            }
            if (chefVsChefModeButton != null)
            {
                chefVsChefModeButton.onClick.RemoveAllListeners();
                chefVsChefModeButton.onClick.AddListener(() => SelectMode(MultiplayerGameMode.ChefVsChef));
            }
            if (tradeModeButton != null)
            {
                tradeModeButton.onClick.RemoveAllListeners();
                tradeModeButton.onClick.AddListener(() => SelectMode(MultiplayerGameMode.RecipeTrading));
            }

            if (createRoomButton != null)
            {
                createRoomButton.onClick.RemoveAllListeners();
                createRoomButton.onClick.AddListener(OnCreateRoomClicked);
            }
            if (createOnlineButton != null)
            {
                createOnlineButton.onClick.RemoveAllListeners();
                createOnlineButton.onClick.AddListener(OnCreateOnlineClicked);
            }
            if (joinOnlineButton != null)
            {
                joinOnlineButton.onClick.RemoveAllListeners();
                joinOnlineButton.onClick.AddListener(OnJoinOnlineClicked);
            }
            if (searchLanRoomsButton != null)
            {
                searchLanRoomsButton.onClick.RemoveAllListeners();
                searchLanRoomsButton.onClick.AddListener(OnSearchLanClicked);
            }
            if (manualConnectButton != null)
            {
                manualConnectButton.onClick.RemoveAllListeners();
                manualConnectButton.onClick.AddListener(OnManualConnectClicked);
            }
            if (disconnectButton != null)
            {
                disconnectButton.onClick.RemoveAllListeners();
                disconnectButton.onClick.AddListener(OnDisconnectClicked);
            }
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Hide);
            }
            if (qaVsToggleButton != null)
            {
                qaVsToggleButton.gameObject.SetActive(VillaDelChef.Network.Modes.ChefVsChefController.CanPlaytestVs);
                qaVsToggleButton.onClick.RemoveAllListeners();
                qaVsToggleButton.onClick.AddListener(OnToggleQaVsClicked);
            }
            if (openModeViewButton != null)
            {
                openModeViewButton.onClick.RemoveAllListeners();
                openModeViewButton.onClick.AddListener(OnOpenModeViewClicked);
            }
        }

        public void Show()
        {
            EnsureUIHierarchy();
            if (lobbyRoot != null) lobbyRoot.SetActive(true);
            EscapeRouter.Register(this, Hide);
            UpdateStatus("Elige un modo y crea una sala.");
            SelectMode(MultiplayerGameMode.Coop);
        }

        public void Hide()
        {
            EscapeRouter.Unregister(this);
            if (lobbyRoot != null) lobbyRoot.SetActive(false);
            if (LanDiscoveryBeacon.Instance is var lanDiscoveryBeaconRef && lanDiscoveryBeaconRef != null) lanDiscoveryBeaconRef.StopListening();
        }

        private void SelectMode(MultiplayerGameMode mode)
        {
            if (mode == MultiplayerGameMode.ChefVsChef && !VillaDelChef.Network.Modes.ChefVsChefController.IsVsModeUnlocked)
            {
                UpdateStatus($"<color=orange>{VillaDelChef.Network.Modes.ChefVsChefController.VsLockedReason}</color>");
                return;
            }

            _selectedMode = mode;
            UpdateStatus($"Modo elegido: <b>{NombreModo(mode)}</b>");

            // Actualizar realce visual de las pestañas
            if (coopModeButton != null)
            {
                var img = coopModeButton.GetComponent<Image>();
                if (img != null) img.color = mode == MultiplayerGameMode.Coop ? new Color(0.24f, 0.54f, 0.28f) : new Color(0.18f, 0.20f, 0.26f, 0.85f);
            }
            if (chefVsChefModeButton != null)
            {
                var img = chefVsChefModeButton.GetComponent<Image>();
                if (img != null) img.color = mode == MultiplayerGameMode.ChefVsChef ? new Color(0.60f, 0.25f, 0.25f) : new Color(0.18f, 0.20f, 0.26f, 0.85f);
            }
            if (tradeModeButton != null)
            {
                var img = tradeModeButton.GetComponent<Image>();
                if (img != null) img.color = mode == MultiplayerGameMode.RecipeTrading ? new Color(0.45f, 0.28f, 0.60f) : new Color(0.18f, 0.20f, 0.26f, 0.85f);
            }
        }

        private void OnCreateRoomClicked()
        {
            if (_selectedMode == MultiplayerGameMode.ChefVsChef && !VillaDelChef.Network.Modes.ChefVsChefController.IsVsModeUnlocked)
            {
                UpdateStatus($"<color=orange>{VillaDelChef.Network.Modes.ChefVsChefController.VsLockedReason}</color>");
                return;
            }

            string roomName = "Sala de Chef";
            if (Save.SaveManager.Instance != null && Save.SaveManager.Instance.CurrentSave != null && !string.IsNullOrEmpty(Save.SaveManager.Instance.CurrentSave.playerName))
            {
                roomName = $"Restaurante de {Save.SaveManager.Instance.CurrentSave.playerName}";
            }

            bool success = MultiplayerManager.Instance.HostSession(roomName, _selectedMode, 7777);
            if (success)
            {
                UpdateStatus($"<color=#55FF55>Sala creada en tu Wi-Fi.</color> Esperando al otro chef...");
            }
            else
            {
                UpdateStatus("<color=#FF6666>No se pudo crear la sala. Revisa tu conexión Wi-Fi.</color>");
            }
        }

        private void OnSearchLanClicked()
        {
            UpdateStatus("Buscando salas en tu Wi-Fi...");
            if (LanDiscoveryBeacon.Instance is var lanDiscoveryBeaconRef && lanDiscoveryBeaconRef != null) lanDiscoveryBeaconRef.StartListening();
        }

        private void OnCreateOnlineClicked()
        {
            if (_selectedMode == MultiplayerGameMode.ChefVsChef && !VillaDelChef.Network.Modes.ChefVsChefController.IsVsModeUnlocked)
            {
                UpdateStatus($"<color=orange>{VillaDelChef.Network.Modes.ChefVsChefController.VsLockedReason}</color>");
                return;
            }
            UpdateStatus("Creando la sala...");
            MultiplayerManager.Instance.HostOnline(_selectedMode);
        }

        private void OnJoinOnlineClicked()
        {
            string codigo = onlineCodeInput != null ? onlineCodeInput.text.Trim() : "";
            if (codigo.Length == 0)
            {
                UpdateStatus("Escribe el código que te pasó tu amigo.");
                return;
            }
            UpdateStatus("Entrando a la sala...");
            MultiplayerManager.Instance.JoinOnline(codigo);
        }

        private void HandleOnlineRoom(string codigo) =>
            UpdateStatus($"Código de la sala: <color=#FFE066><b>{codigo}</b></color>. Pásaselo a tu amigo.");

        private void HandleOnlineError(string motivo) => UpdateStatus($"<color=#FF9090>{motivo}</color>");

        private void OnManualConnectClicked()
        {
            string ip = manualIpInput != null ? manualIpInput.text.Trim() : "";
            if (ip.Length == 0)
            {
                UpdateStatus("Escribe la IP del otro equipo, o usa Buscar por Wi-Fi.");
                return;
            }

            bool success = MultiplayerManager.Instance.JoinSession(ip, 7777, _selectedMode);
            if (success)
            {
                UpdateStatus($"<color=#55FF55>Conectando con {ip}...</color>");
            }
            else
            {
                UpdateStatus($"<color=#FF6666>No se pudo entrar a {ip}. Revisa que el otro chef haya creado la sala.</color>");
            }
        }

        private void OnDisconnectClicked()
        {
            if (MultiplayerManager.Instance is var multiplayerManagerRef && multiplayerManagerRef != null) multiplayerManagerRef.DisconnectSession();
            UpdateStatus("Saliste de la sala.");
        }

        private void RefreshHostsList(List<DiscoveredHost> hosts)
        {
            foreach (var item in _spawnedHostItems)
            {
                if (item != null) Destroy(item);
            }
            _spawnedHostItems.Clear();

            if (hosts == null || hosts.Count == 0)
            {
                UpdateStatus("Todavía no hay salas en tu Wi-Fi.");
                return;
            }

            UpdateStatus($"<color=#55FF55>Salas encontradas: {hosts.Count}</color>");

            if (hostListContainer == null) return;

            foreach (var host in hosts)
            {
                GameObject go = new GameObject($"HostItem_{host.hostName}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(hostListContainer, false);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(0f, 44f);
                Image img = go.GetComponent<Image>();
                img.color = new Color(0.18f, 0.20f, 0.26f, 0.95f);

                GameObject infoGO = new GameObject("Info", typeof(RectTransform), typeof(Text));
                infoGO.transform.SetParent(go.transform, false);
                RectTransform irt = infoGO.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 0f);
                irt.anchorMax = new Vector2(1f, 1f);
                irt.offsetMin = new Vector2(14f, 4f);
                irt.offsetMax = new Vector2(-120f, -4f);
                Text itxt = infoGO.GetComponent<Text>();
                itxt.text = $"<b>{host.hostName}</b>  <color=#88CCFF>{(Enum.TryParse(host.gameMode, true, out MultiplayerGameMode modo) ? NombreModo(modo) : "")}</color>  <color=#A0AAB8>{host.ipAddress}:{host.port}</color>";
                UIFontHelper.ApplyCozyStyle(itxt, 13, Color.white, true);
                itxt.alignment = TextAnchor.MiddleLeft;

                GameObject joinBtnGO = new GameObject("JoinBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                joinBtnGO.transform.SetParent(go.transform, false);
                RectTransform jrt = joinBtnGO.GetComponent<RectTransform>();
                jrt.anchorMin = new Vector2(1f, 0.5f);
                jrt.anchorMax = new Vector2(1f, 0.5f);
                jrt.pivot = new Vector2(1f, 0.5f);
                jrt.anchoredPosition = new Vector2(-10f, 0f);
                jrt.sizeDelta = new Vector2(100f, 32f);
                Image jimg = joinBtnGO.GetComponent<Image>();
                jimg.color = new Color(0.24f, 0.54f, 0.28f, 1f);
                Button jbtn = joinBtnGO.GetComponent<Button>();

                GameObject jtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
                jtGO.transform.SetParent(joinBtnGO.transform, false);
                RectTransform jtrt = jtGO.GetComponent<RectTransform>();
                jtrt.anchorMin = Vector2.zero; jtrt.anchorMax = Vector2.one;
                jtrt.offsetMin = jtrt.offsetMax = Vector2.zero;
                Text jtxt = jtGO.GetComponent<Text>();
                jtxt.text = "Unirse";
                UIFontHelper.ApplyCozyStyle(jtxt, 13, Color.white, true);
                jtxt.alignment = TextAnchor.MiddleCenter;

                string ip = host.ipAddress;
                int port = host.port;
                string hostModeRaw = host.gameMode;
                jbtn.onClick.AddListener(() =>
                {
                    MultiplayerGameMode joinMode = Enum.TryParse(hostModeRaw, true, out MultiplayerGameMode parsed)
                        ? parsed
                        : _selectedMode;
                    MultiplayerManager.Instance.JoinSession(ip, port, joinMode);
                });
                UIFontHelper.SetupButton(jbtn, 1.05f, 0.95f);

                _spawnedHostItems.Add(go);
            }
        }

        private void HandleSessionStarted(NetworkRole role, MultiplayerGameMode mode)
        {
            if (mode == MultiplayerGameMode.ChefVsChef)
            {
                // La partida se abre sola cuando los dos chefs están dentro.
                if (!Junta3UI.Abierta && !MultiplayerManager.Instance.EsOnline) UpdateStatus("Sala lista. Esperando al otro chef...");
                return;
            }
            UpdateStatus($"<color=#55FF55>Están jugando: {NombreModo(mode)}</color>");
            OpenViewForMode(mode);
        }

        private void OnToggleQaVsClicked()
        {
            VillaDelChef.Network.Modes.ChefVsChefController.QaPlaytestUnlockEnabled =
                !VillaDelChef.Network.Modes.ChefVsChefController.QaPlaytestUnlockEnabled;
            RefreshVsLockPresentation();
            if (VillaDelChef.Network.Modes.ChefVsChefController.IsVsModeUnlocked)
            {
                SelectMode(MultiplayerGameMode.ChefVsChef);
            }
        }

        private void OnOpenModeViewClicked()
        {
            if (_selectedMode == MultiplayerGameMode.ChefVsChef &&
                !VillaDelChef.Network.Modes.ChefVsChefController.IsVsModeUnlocked)
            {
                UpdateStatus($"<color=orange>{VillaDelChef.Network.Modes.ChefVsChefController.VsLockedReason}</color>");
                return;
            }
            OpenViewForMode(_selectedMode);
        }

        private void OpenViewForMode(MultiplayerGameMode mode)
        {
            switch (mode)
            {
                case MultiplayerGameMode.Coop:
                    CoopSessionHUD.ShowHUD();
                    break;
                case MultiplayerGameMode.RecipeTrading:
                    Hide();
                    RecipeTradingUI.ShowTradingModal();
                    break;
                case MultiplayerGameMode.ChefVsChef:
                    if (VillaDelChef.Network.Modes.ChefVsChefController.IsVsModeUnlocked)
                    {
                        // Con una sala abierta se espera al rival; sin sala, se practica contra la máquina.
                        if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.Role != NetworkRole.None)
                        {
                            UpdateStatus("Ya tienes una sala abierta. Esperando al otro chef...");
                            return;
                        }
                        Hide();
                        Junta3UI.Practicar();
                    }
                    break;
            }
        }

        private void RefreshVsLockPresentation()
        {
            bool unlocked = VillaDelChef.Network.Modes.ChefVsChefController.IsVsModeUnlocked;
            if (chefVsChefModeButton != null)
            {
                Text lbl = chefVsChefModeButton.GetComponentInChildren<Text>();
                if (lbl != null)
                {
                    lbl.text = unlocked ? "CHEF VS CHEF" : "CHEF VS CHEF (PRONTO)";
                }
            }
            if (_qaVsToggleText != null)
            {
                _qaVsToggleText.text = unlocked ? "Probar VS: sí" : "Probar VS: no";
            }
            if (qaVsToggleButton != null)
            {
                Image img = qaVsToggleButton.GetComponent<Image>();
                if (img != null)
                {
                    img.color = unlocked ? new Color(0.24f, 0.52f, 0.28f) : new Color(0.32f, 0.28f, 0.18f);
                }
            }
        }

        private static string NombreModo(MultiplayerGameMode mode)
        {
            switch (mode)
            {
                case MultiplayerGameMode.Coop: return "Cooperativo";
                case MultiplayerGameMode.ChefVsChef: return "Chef VS Chef";
                case MultiplayerGameMode.RecipeTrading: return "Intercambio de recetas";
                default: return "Individual";
            }
        }

        private void HandleSessionEnded()
        {
            UpdateStatus("La sala se cerró.");
        }

        private void UpdateStatus(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
            Debug.Log($"[MultiplayerLobbyUI] {message}");
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            if (LanDiscoveryBeacon.Instance != null)
            {
                LanDiscoveryBeacon.Instance.OnHostsUpdated -= RefreshHostsList;
            }
            if (MultiplayerManager.Instance != null)
            {
                MultiplayerManager.Instance.OnSessionStarted -= HandleSessionStarted;
                MultiplayerManager.Instance.OnSessionEnded -= HandleSessionEnded;
                MultiplayerManager.Instance.OnOnlineRoomCreated -= HandleOnlineRoom;
                MultiplayerManager.Instance.OnOnlineError -= HandleOnlineError;
            }
        }
    }
}
