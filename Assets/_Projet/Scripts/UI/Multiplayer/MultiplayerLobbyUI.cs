using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;
using VillaDelChef.Characters;
using VillaDelChef.Network.Transport;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Pantalla para vincularse con otro chef: sala por internet con código, sala por Wi-Fi o IP a mano,
    /// en cooperativo, versus e intercambio. Arriba se ve a los dos chefs frente a frente.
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
        private Text _openModeText;
        private Text _codigoText;
        private Text _centroText;
        private Text _nombreYoText;
        private Text _nombreRivalText;
        private Text _incognitaText;
        private Button _copiarButton;
        private RectTransform _puestoYo;
        private RectTransform _puestoRival;
        private Junta3Chef _chefYo;
        private Junta3Chef _chefRival;
        private string _codigo = "";

        [Header("Status & Lists")]
        [SerializeField] private Text statusText;
        [SerializeField] private Button createOnlineButton;
        [SerializeField] private Button joinOnlineButton;
        [SerializeField] private InputField onlineCodeInput;
        [SerializeField] private Transform hostListContainer;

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
        public static bool Visible => Instance != null && Instance.lobbyRoot != null && Instance.lobbyRoot.activeInHierarchy;

        /// <summary>Bajo el nivel 5 la pantalla explica por qué y no abre ni busca salas.</summary>
        private bool Cerrado()
        {
            if (VillaDelChef.Core.MultijugadorAcceso.PermitidoConPrueba(out string motivo)) return false;
            UpdateStatus($"<color=#8A3F00>{motivo}</color>");
            return true;
        }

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
                MultiplayerManager.Instance.OnRemoteChefKnown += PintarChefs;
            }
        }

        private void Update()
        {
            if (Junta3UI.Abierta)
            {
                if (lobbyRoot != null && lobbyRoot.activeSelf) Hide(); // empezó la partida
                return;
            }
            if (AmigosPanelUI.Abierto || DialogoSocial.Abierto) return; // ellos atienden Atrás
            if (lobbyRoot != null && lobbyRoot.activeSelf && EscapeRouter.TryConsume(EscapePriority.Panel))
            {
                Hide();
            }
        }

        private void LateUpdate()
        {
            if (lobbyRoot == null || !lobbyRoot.activeSelf) return;
            AdaptToScreen(false);
            if (_halo != null)
            {
                _halo.gameObject.SetActive(_centroText.text.Length > 0);
                _halo.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 4f));
                _centroText.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)), 6f));
            }
            if (_incognitaText != null && _incognitaText.enabled)
                _incognitaText.rectTransform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.unscaledTime * 3f));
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

            const float baseWidth = Ancho;
            const float baseHeight = Alto;
            const float margin = 24f;

            float maxScale = MobileTouchControlsUI.MaxEscalaVentana;
            float fitScale = Mathf.Min(maxScale, (safeLogicalWidth - margin) / baseWidth, (safeLogicalHeight - margin) / baseHeight);
            fitScale = Mathf.Clamp(fitScale, 0.45f, maxScale);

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

            FondoVs.Crear(transform, 0.5f);
            var velo = Junta3UI.Imagen("Backdrop", transform, null, new Color(0f, 0f, 0f, 0.25f), Vector2.zero, Vector2.zero);
            velo.raycastTarget = true;
            Junta3UI.Estirar(velo.rectTransform);
            var cerrarAfuera = velo.gameObject.AddComponent<Button>();
            cerrarAfuera.transition = Selectable.Transition.None;
            cerrarAfuera.navigation = new Navigation { mode = Navigation.Mode.None };
            cerrarAfuera.onClick.AddListener(Hide);

            var ventana = Panel("Window", transform, Madera, Vector2.zero, new Vector2(Ancho, Alto));
            ventana.raycastTarget = true;
            windowTransform = ventana.rectTransform;
            var cartel = Junta3UI.Imagen("CartelTitulo", windowTransform, VsPiezas.Una("cartel_anuncio"), Color.white, new Vector2(0f, 414f), new Vector2(940f, 112f));
            Junta3UI.Contorno(Junta3UI.Texto("Header", cartel.rectTransform, "JUGAR CON OTRO CHEF", 44, Dorado, new Vector2(0f, 2f), new Vector2(800f, 64f)), 3f);
            closeButton = Junta3UI.Boton("CloseBtn", windowTransform, "X", "danger", new Vector2(622f, 428f), new Vector2(68f, 64f), Hide);

            coopModeButton = Pestana("TabCoop", "COOPERATIVO", -386f);
            chefVsChefModeButton = Pestana("TabVs", "CHEF VS CHEF", 0f);
            tradeModeButton = Pestana("TabTrade", "INTERCAMBIO", 386f);

            // Los dos chefs frente a frente, con el código de la sala al medio.
            _puestoYo = Puesto("PuestoYo", -430f, new Color(0.62f, 0.20f, 0.14f), out _nombreYoText);
            _puestoRival = Puesto("PuestoRival", 430f, new Color(0.16f, 0.33f, 0.54f), out _nombreRivalText);
            _nombreYoText.text = MiNombre;
            _incognitaText = Junta3UI.Texto("Incognita", _puestoRival, "?", 130, new Color(1f, 1f, 1f, 0.55f), new Vector2(0f, 22f), new Vector2(200f, 170f));
            _halo = Junta3UI.Imagen("Halo", windowTransform, VsEfectos.Brillo, new Color(1f, 0.66f, 0.16f, 0.6f), new Vector2(0f, 170f), new Vector2(560f, 330f)).rectTransform;
            _centroText = Junta3UI.Texto("Centro", windowTransform, "", 150, Dorado, new Vector2(0f, 172f), new Vector2(440f, 190f));
            Junta3UI.Contorno(_centroText, 7f);
            _codigoText = Junta3UI.Texto("Codigo", windowTransform, "", 64, Tinta, new Vector2(0f, 178f), new Vector2(460f, 90f));
            _copiarButton = Junta3UI.Boton("CopiarBtn", windowTransform, "COPIAR CÓDIGO", "success", new Vector2(0f, 98f), new Vector2(270f, 60f), CopiarCodigo);
            statusText = Junta3UI.Texto("StatusText", windowTransform, "", 24, Tinta, new Vector2(0f, 20f), new Vector2(1160f, 40f));
            statusText.supportRichText = true;
            statusText.resizeTextForBestFit = true;
            statusText.resizeTextMinSize = 16;
            statusText.resizeTextMaxSize = 24;

            // Por internet
            var internet = Panel("Internet", windowTransform, Pergamino, new Vector2(-300f, -165f), new Vector2(580f, 310f)).rectTransform;
            Cinta(internet, "POR INTERNET", new Color(0.62f, 0.20f, 0.14f));
            createOnlineButton = Junta3UI.Boton("CreateOnlineBtn", internet, "CREAR SALA", "success", new Vector2(0f, 48f), new Vector2(490f, 72f), OnCreateOnlineClicked);
            Junta3UI.Texto("Ayuda", internet, "o entra con el código de tu amigo", 22, Tinta, new Vector2(0f, -16f), new Vector2(490f, 32f));
            onlineCodeInput = CreateInput(internet, "OnlineCodeInput", "Código", new Vector2(-95f, -78f), new Vector2(300f, 70f), 32);
            onlineCodeInput.characterLimit = 9;
            joinOnlineButton = Junta3UI.Boton("JoinOnlineBtn", internet, "ENTRAR", "primary", new Vector2(155f, -78f), new Vector2(180f, 72f), OnJoinOnlineClicked);

            // En el mismo Wi-Fi
            var wifi = Panel("Wifi", windowTransform, Pergamino, new Vector2(300f, -165f), new Vector2(580f, 310f)).rectTransform;
            Cinta(wifi, "EN EL MISMO WI-FI", new Color(0.16f, 0.33f, 0.54f));
            createRoomButton = Junta3UI.Boton("CreateRoomBtn", wifi, "CREAR", "success", new Vector2(-126f, 52f), new Vector2(240f, 64f), OnCreateRoomClicked);
            searchLanRoomsButton = Junta3UI.Boton("SearchLanBtn", wifi, "BUSCAR", "primary", new Vector2(126f, 52f), new Vector2(240f, 64f), OnSearchLanClicked);
            hostListContainer = Lista(wifi, new Vector2(0f, -30f), new Vector2(492f, 88f));
            manualIpInput = CreateInput(wifi, "IpInput", "IP del otro equipo", new Vector2(-88f, -110f), new Vector2(316f, 54f), 22);
            manualConnectButton = Junta3UI.Boton("ManualConnectBtn", wifi, "CONECTAR", "secondary", new Vector2(164f, -110f), new Vector2(170f, 56f), OnManualConnectClicked);

            openModeViewButton = Junta3UI.Boton("OpenModeViewBtn", windowTransform, "", "primary", new Vector2(0f, -374f), new Vector2(440f, 70f), OnOpenModeViewClicked);
            _openModeText = openModeViewButton.GetComponentInChildren<Text>();
            disconnectButton = Junta3UI.Boton("DisconnectBtn", windowTransform, "SALIR DE LA SALA", "danger", new Vector2(430f, -374f), new Vector2(300f, 64f), OnDisconnectClicked);
            qaVsToggleButton = Junta3UI.Boton("QaVsToggleBtn", windowTransform, "", "secondary", new Vector2(-440f, -374f), new Vector2(260f, 56f), OnToggleQaVsClicked);
            _qaVsToggleText = qaVsToggleButton.GetComponentInChildren<Text>();

            Junta3UI.Boton("AmigosBtn", windowTransform, "AMIGOS", "primary", new Vector2(-574f, 420f), new Vector2(184f, 72f), () => AmigosPanelUI.Abrir(windowTransform));
            closeButton.transform.SetAsLastSibling();
            RefreshVsLockPresentation();
            RegisterListeners();
            PintarSala();
        }

        private const float Ancho = 1350f;
        private const float Alto = 960f;
        private const string Madera = "ui_wood_panel_9slice";
        private const string Pergamino = "ui_parchment_9slice";
        private static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
        private static readonly Color Tinta = new Color(0.24f, 0.13f, 0.07f);

        private static readonly Color Dorado = new Color(1f, 0.83f, 0.42f);
        private RectTransform _halo;

        /// <summary>Título de una sección, en una cinta del color de su lado.</summary>
        private static void Cinta(RectTransform padre, string texto, Color color)
        {
            var cinta = Junta3UI.Placa("Titulo", padre, color, new Vector2(0f, 116f), new Vector2(492f, 50f));
            Junta3UI.Contorno(Junta3UI.Texto("Texto", cinta.rectTransform, texto, 28, Color.white, Vector2.zero, new Vector2(470f, 42f)), 2f);
        }

        private static string MiNombre
        {
            get
            {
                string nombre = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave?.playerName : null;
                return string.IsNullOrEmpty(nombre) ? "Tú" : nombre;
            }
        }

        private static Image Panel(string nombre, Transform padre, string dibujo, Vector2 lugar, Vector2 medida)
        {
            var panel = Junta3UI.Imagen(nombre, padre, Resources.Load<Sprite>("UI/Panels/" + dibujo), Color.white, lugar, medida);
            if (panel.sprite != null) panel.type = Image.Type.Sliced;
            return panel;
        }

        private Button Pestana(string nombre, string rotulo, float x) =>
            Junta3UI.Boton(nombre, windowTransform, rotulo, "secondary", new Vector2(x, 316f), new Vector2(376f, 72f), () => { });

        private RectTransform Puesto(string nombre, float x, Color fondo, out Text rotulo)
        {
            var marco = Panel(nombre, windowTransform, Madera, new Vector2(x, 160f), new Vector2(360f, 236f)).rectTransform;
            // La cocina teñida del color de su lado, con luz detrás del chef.
            var ventana = Junta3UI.Imagen("Fondo", marco, null, fondo, new Vector2(0f, 4f), new Vector2(320f, 198f));
            ventana.gameObject.AddComponent<RectMask2D>();
            Junta3UI.Imagen("Cocina", ventana.rectTransform, VsPiezas.Una("fondo_cocina"), new Color(1f, 1f, 1f, 0.45f), new Vector2(-x * 0.35f, 26f), new Vector2(674f, 320f));
            Junta3UI.Imagen("Luz", ventana.rectTransform, VsEfectos.Brillo, Color.Lerp(fondo, new Color(1f, 0.92f, 0.7f), 0.6f), new Vector2(0f, 6f), new Vector2(330f, 270f));
            var cinta = Junta3UI.Imagen("Cinta", marco, null, new Color(0.08f, 0.03f, 0.02f, 0.82f), new Vector2(0f, -76f), new Vector2(320f, 40f));
            Junta3UI.Imagen("FiloCinta", cinta.rectTransform, null, Dorado, new Vector2(0f, 21f), new Vector2(320f, 4f));
            rotulo = Junta3UI.Texto("Nombre", cinta.rectTransform, "", 24, Crema, Vector2.zero, new Vector2(264f, 36f));
            rotulo.resizeTextForBestFit = true;
            rotulo.resizeTextMinSize = 16;
            rotulo.resizeTextMaxSize = 24;
            return marco;
        }

        private static Transform Lista(Transform padre, Vector2 lugar, Vector2 medida)
        {
            var fondo = Junta3UI.Imagen("ScrollContainer", padre, null, new Color(0.24f, 0.13f, 0.07f, 0.14f), lugar, medida);
            fondo.raycastTarget = true;
            fondo.gameObject.AddComponent<RectMask2D>();
            var scroll = fondo.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 25f;
            var contenido = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contenido.transform.SetParent(fondo.transform, false);
            var rt = (RectTransform)contenido.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = Vector2.zero;
            var filas = contenido.GetComponent<VerticalLayoutGroup>();
            filas.spacing = 4f;
            filas.childControlHeight = false;
            filas.childForceExpandHeight = false;
            contenido.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = fondo.rectTransform;
            scroll.content = rt;
            return contenido.transform;
        }

        private static InputField CreateInput(Transform padre, string nombre, string ayuda, Vector2 lugar, Vector2 medida, int letra)
        {
            var fondo = Junta3UI.Imagen(nombre, padre, null, new Color(1f, 0.98f, 0.92f), lugar, medida);
            fondo.raycastTarget = true;
            var borde = fondo.gameObject.AddComponent<Outline>();
            borde.effectColor = Tinta;
            borde.effectDistance = new Vector2(3f, -3f);
            var campo = fondo.gameObject.AddComponent<InputField>();
            Vector2 caja = medida - new Vector2(24f, 8f);
            campo.placeholder = Junta3UI.Texto("Placeholder", fondo.rectTransform, ayuda, letra, new Color(0.24f, 0.13f, 0.07f, 0.45f), Vector2.zero, caja);
            campo.textComponent = Junta3UI.Texto("Text", fondo.rectTransform, "", letra, Tinta, Vector2.zero, caja);
            campo.textComponent.supportRichText = false;
            return campo;
        }

        /// <summary>El centro muestra el código si hay sala por internet; si no, el modo elegido.</summary>
        private void PintarSala()
        {
            if (_codigoText == null) return;
            bool conCodigo = _codigo.Length > 0;
            _codigoText.text = conCodigo ? _codigo : "";
            _copiarButton.gameObject.SetActive(conCodigo);
            _centroText.text = conCodigo ? "" : _selectedMode == MultiplayerGameMode.ChefVsChef ? "VS" : "+";
            bool enSala = MultiplayerManager.Instance != null && MultiplayerManager.Instance.Role != NetworkRole.None;
            disconnectButton.gameObject.SetActive(enSala);
            bool vs = _selectedMode == MultiplayerGameMode.ChefVsChef;
            _openModeText.text = vs ? "PRACTICAR CON LA MÁQUINA" : "ABRIR ESTE MODO";
            openModeViewButton.gameObject.SetActive(!(vs && enSala));
        }

        private void PintarChefs()
        {
            QuitarChefs();
            if (!Application.isPlaying || _puestoYo == null || lobbyRoot == null || !lobbyRoot.activeSelf) return;
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (_nombreYoText != null) _nombreYoText.text = MiNombre;
            string yo = string.IsNullOrEmpty(save?.selectedPlayerCharacterID) ? "camilo" : save.selectedPlayerCharacterID;
            _chefYo = PonerChef(_puestoYo, yo, PlayerController.ResolveSavedOutfit(save), Vector2.right);
            var remoto = MultiplayerManager.Instance != null ? MultiplayerManager.Instance.ChefRemoto : null;
            _incognitaText.enabled = remoto == null;
            _nombreRivalText.text = remoto == null ? "Esperando…" : string.IsNullOrEmpty(remoto.playerName) ? "Chef" : remoto.playerName;
            if (remoto != null)
                _chefRival = PonerChef(_puestoRival, remoto.characterId, Enum.TryParse(remoto.outfit, true, out CharacterOutfit traje) ? traje : CharacterOutfit.ChefWhite, Vector2.left);
        }

        private static Junta3Chef PonerChef(RectTransform puesto, string id, CharacterOutfit traje, Vector2 mirada)
        {
            var chef = Junta3Chef.Crear(puesto, id, Junta3UI.TrajeDeChef(traje), mirada, 188f);
            chef.Transformado = true; // en guardia si ya tiene sus dibujos de pelea
            chef.Rect.anchoredPosition = new Vector2(0f, 12f);
            chef.transform.SetSiblingIndex(1); // sobre el fondo y bajo la cinta del nombre
            return chef;
        }

        private void QuitarChefs()
        {
            if (_chefYo != null) Destroy(_chefYo.gameObject);
            if (_chefRival != null) Destroy(_chefRival.gameObject);
            _chefYo = _chefRival = null;
        }

        private void CopiarCodigo()
        {
            GUIUtility.systemCopyBuffer = _codigo;
            UpdateStatus("Código copiado. Pégalo en un mensaje para tu amigo.");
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
            SelectMode(_selectedMode == MultiplayerGameMode.SinglePlayer ? MultiplayerGameMode.Coop : _selectedMode);
            RefreshVsLockPresentation();
            PintarChefs();
            if (PlayerPrefs.GetInt("VDC_OnlineActivityNoticeShown", 0) == 0)
            {
                PlayerPrefs.SetInt("VDC_OnlineActivityNoticeShown", 1);
                PlayerPrefs.Save();
                UpdateStatus("Quien administra el juego ve tu nivel, tu tiempo jugado y tus resultados (se apaga en Ajustes).");
            }
            Cerrado();
        }

        public void Hide()
        {
            EscapeRouter.Unregister(this);
            if (AmigosPanelUI.Abierto) AmigosPanelUI.Activo.Cerrar();
            QuitarChefs();
            if (lobbyRoot != null) lobbyRoot.SetActive(false);
            if (LanDiscoveryBeacon.Instance is var lanDiscoveryBeaconRef && lanDiscoveryBeaconRef != null) lanDiscoveryBeaconRef.StopListening();
        }

        private void SelectMode(MultiplayerGameMode mode)
        {
            if (mode == MultiplayerGameMode.ChefVsChef && !VillaDelChef.Network.Modes.ChefVsChefController.IsVsModeUnlocked)
            {
                UpdateStatus($"<color=#8A3F00>{VillaDelChef.Network.Modes.ChefVsChefController.VsLockedReason}</color>");
                return;
            }

            _selectedMode = mode;
            UpdateStatus(QueEs(mode));
            Resaltar(coopModeButton, mode == MultiplayerGameMode.Coop);
            Resaltar(chefVsChefModeButton, mode == MultiplayerGameMode.ChefVsChef);
            Resaltar(tradeModeButton, mode == MultiplayerGameMode.RecipeTrading);
            PintarSala();
        }

        private static string QueEs(MultiplayerGameMode mode) =>
            mode == MultiplayerGameMode.Coop ? "Cocinen juntos en el mismo restaurante. Crea una sala o entra a la de tu amigo."
            : mode == MultiplayerGameMode.ChefVsChef ? "Elige Duelo Completo, Solo Conecta 3 o Pura Pelea y compite contra otro chef."
            : "Cambien recetas que ya desbloquearon.";

        private static void Resaltar(Button pestana, bool elegida)
        {
            if (pestana != null && pestana.targetGraphic is Image fondo)
                fondo.sprite = Resources.Load<Sprite>($"UI/Buttons/ui_button_{(elegida ? "primary" : "secondary")}_9slice");
        }

        private void OnCreateRoomClicked()
        {
            if (Cerrado()) return;
            if (_selectedMode == MultiplayerGameMode.ChefVsChef)
            {
                if (!ChefVsChefController.IsVsModeUnlocked)
                {
                    UpdateStatus($"<color=#8A3F00>{ChefVsChefController.VsLockedReason}</color>");
                    return;
                }
                ElegirModoVsUI.Abrir("ELIGE EL MODO DE LA SALA", CrearSalaWifi);
                return;
            }
            CrearSalaWifi(ModoVs.Completo);
        }

        private void CrearSalaWifi(ModoVs modoVs)
        {
            if (MultiplayerManager.Instance == null)
            {
                UpdateStatus("<color=#A32018>El servicio de red no está disponible.</color>");
                return;
            }
            string roomName = "Sala de Chef";
            if (Save.SaveManager.Instance != null && Save.SaveManager.Instance.CurrentSave != null && !string.IsNullOrEmpty(Save.SaveManager.Instance.CurrentSave.playerName))
            {
                roomName = $"Restaurante de {Save.SaveManager.Instance.CurrentSave.playerName}";
            }

            MultiplayerManager.Instance.ModoVs = modoVs;
            bool success = MultiplayerManager.Instance.HostSession(roomName, _selectedMode, 7777);
            if (success)
            {
                UpdateStatus($"<color=#1E6B2A>Sala creada en tu Wi-Fi.</color> Esperando al otro chef...");
            }
            else
            {
                UpdateStatus("<color=#A32018>No se pudo crear la sala. Revisa tu conexión Wi-Fi.</color>");
            }
        }

        private void OnSearchLanClicked()
        {
            if (Cerrado()) return;
            UpdateStatus("Buscando salas en tu Wi-Fi...");
            if (LanDiscoveryBeacon.Instance is var lanDiscoveryBeaconRef && lanDiscoveryBeaconRef != null) lanDiscoveryBeaconRef.StartListening();
        }

        private void OnCreateOnlineClicked()
        {
            if (Cerrado()) return;
            if (_selectedMode == MultiplayerGameMode.ChefVsChef)
            {
                if (!ChefVsChefController.IsVsModeUnlocked)
                {
                    UpdateStatus($"<color=#8A3F00>{ChefVsChefController.VsLockedReason}</color>");
                    return;
                }
                ElegirModoVsUI.Abrir("ELIGE EL MODO DE LA SALA", CrearSalaOnline);
                return;
            }
            CrearSalaOnline(ModoVs.Completo);
        }

        private void CrearSalaOnline(ModoVs modoVs)
        {
            if (MultiplayerManager.Instance == null)
            {
                UpdateStatus("<color=#A32018>El servicio de red no está disponible.</color>");
                return;
            }
            MultiplayerManager.Instance.ModoVs = modoVs;
            UpdateStatus("Creando la sala...");
            MultiplayerManager.Instance.HostOnline(_selectedMode);
        }

        private void OnJoinOnlineClicked()
        {
            if (Cerrado()) return;
            if (MultiplayerManager.Instance == null)
            {
                UpdateStatus("<color=#A32018>El servicio de red no está disponible.</color>");
                return;
            }
            string codigo = onlineCodeInput != null ? onlineCodeInput.text.Trim() : "";
            if (codigo.Length == 0)
            {
                UpdateStatus("Escribe el código que te pasó tu amigo.");
                return;
            }
            EscuelaPelea.PreguntarSiHaceFalta(() =>
            {
                if (MultiplayerManager.Instance == null) return;
                UpdateStatus("Entrando a la sala...");
                MultiplayerManager.Instance.JoinOnline(codigo);
            });
        }

        /// <summary>Entra con el código de una invitación, igual que si se escribiera a mano.</summary>
        public void EntrarConCodigo(string codigo)
        {
            if (onlineCodeInput != null) onlineCodeInput.text = codigo;
            OnJoinOnlineClicked();
        }

        private void HandleOnlineRoom(string codigo)
        {
            _codigo = codigo;
            UpdateStatus("Pásale este código a tu amigo. La partida empieza sola cuando entre.");
            PintarSala();
        }

        private void HandleOnlineError(string motivo) => UpdateStatus($"<color=#A32018>{motivo}</color>");

        private void OnManualConnectClicked()
        {
            if (Cerrado()) return;
            if (MultiplayerManager.Instance == null)
            {
                UpdateStatus("<color=#A32018>El servicio de red no está disponible.</color>");
                return;
            }
            string ip = manualIpInput != null ? manualIpInput.text.Trim() : "";
            if (ip.Length == 0)
            {
                UpdateStatus("Escribe la IP del otro equipo, o usa Buscar por Wi-Fi.");
                return;
            }

            bool success = MultiplayerManager.Instance.JoinSession(ip, 7777, _selectedMode);
            if (success)
            {
                UpdateStatus($"<color=#1E6B2A>Conectando con {ip}...</color>");
            }
            else
            {
                UpdateStatus($"<color=#A32018>No se pudo entrar a {ip}. Revisa que el otro chef haya creado la sala.</color>");
            }
        }

        private void OnDisconnectClicked()
        {
            if (MultiplayerManager.Instance is var multiplayerManagerRef && multiplayerManagerRef != null) multiplayerManagerRef.DisconnectSession();
            UpdateStatus("Saliste de la sala.");
            PintarSala();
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

            UpdateStatus($"<color=#1E6B2A>Salas encontradas: {hosts.Count}</color>");

            if (hostListContainer == null) return;

            foreach (var host in hosts)
            {
                var fila = Junta3UI.Imagen($"HostItem_{host.hostName}", hostListContainer, null, new Color(1f, 0.98f, 0.92f), Vector2.zero, new Vector2(0f, 58f));
                string modoSala = Enum.TryParse(host.gameMode, true, out MultiplayerGameMode modo) ? NombreModo(modo) : "";
                var info = Junta3UI.Texto("Info", fila.rectTransform, $"{host.hostName} · {modoSala}", 22, Tinta, new Vector2(-75f, 0f), new Vector2(320f, 50f));
                info.resizeTextForBestFit = true;
                info.resizeTextMinSize = 14;
                info.resizeTextMaxSize = 22;
                string ip = host.ipAddress;
                int port = host.port;
                string hostModeRaw = host.gameMode;
                Junta3UI.Boton("JoinBtn", fila.rectTransform, "UNIRSE", "success", new Vector2(168f, 0f), new Vector2(140f, 50f), () =>
                {
                    if (Cerrado()) return;
                    if (MultiplayerManager.Instance == null)
                    {
                        UpdateStatus("<color=#A32018>El servicio de red no está disponible.</color>");
                        return;
                    }
                    var modoElegido = Enum.TryParse(hostModeRaw, true, out MultiplayerGameMode parsed) ? parsed : _selectedMode;
                    EscuelaPelea.PreguntarSiHaceFalta(() =>
                    {
                        if (MultiplayerManager.Instance != null)
                            MultiplayerManager.Instance.JoinSession(ip, port, modoElegido);
                    });
                });
                _spawnedHostItems.Add(fila.gameObject);
            }
        }

        private void HandleSessionStarted(NetworkRole role, MultiplayerGameMode mode)
        {
            PintarSala();
            if (mode == MultiplayerGameMode.ChefVsChef)
            {
                // La partida se abre sola cuando los dos chefs están dentro.
                if (!Junta3UI.Abierta && !MultiplayerManager.Instance.EsOnline) UpdateStatus("Sala lista. Esperando al otro chef...");
                return;
            }
            UpdateStatus($"<color=#1E6B2A>Están jugando: {NombreModo(mode)}</color>");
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
            if (Cerrado()) return;
            if (_selectedMode == MultiplayerGameMode.ChefVsChef &&
                !VillaDelChef.Network.Modes.ChefVsChefController.IsVsModeUnlocked)
            {
                UpdateStatus($"<color=#8A3F00>{VillaDelChef.Network.Modes.ChefVsChefController.VsLockedReason}</color>");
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
                        ElegirModoVsUI.Abrir("¿CÓMO QUIERES JUGAR?", modo => Junta3UI.Practicar(modo));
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
                    lbl.text = unlocked ? "CHEF VS CHEF" : "VS (NIVEL 5)";
                }
            }
            if (qaVsToggleButton != null)
            {
                qaVsToggleButton.gameObject.SetActive(VillaDelChef.Network.Modes.ChefVsChefController.CanPlaytestVs &&
                    !VillaDelChef.Core.MultijugadorAcceso.Permitido(out _));
            }
            if (_qaVsToggleText != null)
            {
                _qaVsToggleText.text = unlocked ? "PROBAR VS: SÍ" : "PROBAR VS: NO";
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
            _codigo = "";
            PintarSala();
            PintarChefs();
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
                MultiplayerManager.Instance.OnRemoteChefKnown -= PintarChefs;
            }
        }
    }
}
