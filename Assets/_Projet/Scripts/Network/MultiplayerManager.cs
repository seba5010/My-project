using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Network.Core;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Network.Transport;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Network
{
    public enum NetworkRole
    {
        None,
        Host,
        Client
    }

    public enum MultiplayerGameMode
    {
        SinglePlayer,
        Coop,
        ChefVsChef,
        RecipeTrading,
        Pool
    }

    /// <summary>
    /// Administrador maestro del multijugador de Villa del Chef, por Wi-Fi o por internet.
    /// Orquesta servidor, cliente, descubrimiento por beacon LAN, sincronización de chefs
    /// y delegación a los controladores de modo (Cooperativo, Chef VS Chef y Recipe Trading).
    /// </summary>
    public class MultiplayerManager : MonoBehaviour
    {
        private static MultiplayerManager _instance;
        public static MultiplayerManager Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
#if UNITY_2023_1_OR_NEWER
                    _instance = FindAnyObjectByType<MultiplayerManager>();
#else
                    _instance = FindObjectOfType<MultiplayerManager>();
#endif
                    if (_instance == null)
                    {
                        var go = new GameObject("MultiplayerManager_Auto");
                        _instance = go.AddComponent<MultiplayerManager>();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        /// <summary>El administrador si ya existe; no crea uno.</summary>
        public static MultiplayerManager Existente => _instance;

        /// <summary>Cuenta del último rival por internet (0 por Wi-Fi). Sigue puesta al cerrarse la sala.</summary>
        public long UltimoRivalId { get; private set; }
        public string UltimoRivalNombre { get; private set; } = "";

        public NetworkRole Role { get; private set; } = NetworkRole.None;
        public MultiplayerGameMode ActiveMode { get; private set; } = MultiplayerGameMode.SinglePlayer;
        public ModoVs ModoVs { get; set; } = ModoVs.Completo;
        public bool IsConnected => Role != NetworkRole.None && (_server != null && _server.IsRunning || _client != null && _client.IsConnected || _online != null && _online.HayRival);
        public bool EsOnline => _online != null;
        /// <summary>Código de la sala por internet; vacío si no hay.</summary>
        public string OnlineCode => _online != null ? _online.Codigo : "";

        public event Action<NetworkRole, MultiplayerGameMode> OnSessionStarted;
        public event Action OnSessionEnded;
        public event Action<string> OnRemotePlayerJoined;
        public event Action<string> OnRemotePlayerLeft;
        public event Action<string> OnOnlineRoomCreated;
        public event Action<string> OnOnlineError;
        /// <summary>El servidor guardó la partida: ganadas y perdidas en total.</summary>
        public event Action<int, int> OnOnlineRecord;
        /// <summary>El servidor guardó la partida: ganadas, perdidas y empatadas en total.</summary>
        public event Action<int, int, int> OnOnlineRecordConEmpates;
        public static event Action<NetworkPacket> OnPoolPacketReceived;
        public static event Action OnPoolRemoteLeft;
        public static event Action<bool> OnPoolRemoteLeftConMotivo;

        private static void NotificarPoolRemoteLeft(bool seSalio)
        {
            OnPoolRemoteLeft?.Invoke();
            OnPoolRemoteLeftConMotivo?.Invoke(seSalio);
        }

        [Header("Prefabs & References")]
        [SerializeField] private RemoteChefActor remoteChefPrefab;

        private P2PNetworkServer _server;
        private P2PNetworkClient _client;
        private OnlineRelayTransport _online;
        private HandshakePayload _remoto;
        /// <summary>Datos del otro chef de la sala; null mientras no haya entrado.</summary>
        public HandshakePayload ChefRemoto => _remoto;
        public event Action OnRemoteChefKnown;
        private RemoteChefActor _spawnedRemoteChef;

        private float _lastTransformSyncTime;
        private Vector3 _lastSentPosition;

        private void Awake()
        {
            // Se compara el campo y no la propiedad: la propiedad busca en la escena y se encuentra a este mismo objeto.
            if (_instance == null || _instance == this)
            {
                Instance = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
                InitializeNetworkSubsystems();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void InitializeNetworkSubsystems()
        {
            // Garantizar que el despachador de hilo principal exista
            _ = UnityMainThreadDispatcher.Instance;

            // Asegurar que el beacon de descubrimiento exista
            if (LanDiscoveryBeacon.Instance == null)
            {
                var beaconGo = new GameObject("LanDiscoveryBeacon");
                beaconGo.transform.SetParent(transform, false);
                beaconGo.AddComponent<LanDiscoveryBeacon>();
            }

            // Asegurar que los controladores de modo existan
            if (ChefVsChefController.Instance == null)
            {
                var cvcGo = new GameObject("ChefVsChefController");
                cvcGo.transform.SetParent(transform, false);
                cvcGo.AddComponent<ChefVsChefController>();
            }

            if (RecipeTradingController.Instance == null)
            {
                var tradeGo = new GameObject("RecipeTradingController");
                tradeGo.transform.SetParent(transform, false);
                tradeGo.AddComponent<RecipeTradingController>();
            }
        }

        /// <summary>Salas, cooperativo, recetas y VS piden nivel 5. El pool vive en la ciudad y ya queda cubierto por ella.</summary>
        private bool AccesoCerrado(MultiplayerGameMode mode)
        {
            if (mode == MultiplayerGameMode.Pool || VillaDelChef.Core.MultijugadorAcceso.PermitidoConPrueba(out string motivo)) return false;
            OnOnlineError?.Invoke(motivo);
            return true;
        }

        public bool HostSession(string roomName, MultiplayerGameMode mode, int port = 7777)
        {
            if (AccesoCerrado(mode)) return false;
            var modoVs = ModoVs;
            DisconnectSession();
            AnotarRival(0, "");
            ModoVs = modoVs;

            _server = new P2PNetworkServer();
            _server.OnClientConnected += HandleServerClientConnected;
            _server.OnClientDisconnected += HandleServerClientDisconnected;
            _server.OnPacketReceived += HandleServerPacketReceived;

            if (!_server.StartServer(port))
            {
                _server = null;
                return false;
            }

            Role = NetworkRole.Host;
            ActiveMode = mode;

            // Iniciar broadcast de beacon LAN
            if (LanDiscoveryBeacon.Instance is var lanDiscoveryBeaconRef && lanDiscoveryBeaconRef != null) lanDiscoveryBeaconRef.StartBroadcasting(roomName, mode.ToString(), port, 1, 2);

            // Inicializar sub-controladores con delegados de envío
            if (ChefVsChefController.Instance is var chefVsChefControllerRef && chefVsChefControllerRef != null) chefVsChefControllerRef.Initialize(SendPacket);
            if (RecipeTradingController.Instance is var recipeTradingControllerRef && recipeTradingControllerRef != null) recipeTradingControllerRef.Initialize(SendPacket);

            if (mode == MultiplayerGameMode.ChefVsChef)
            {
                if (ChefVsChefController.Instance is var chefVsChefControllerRef2 && chefVsChefControllerRef2 != null) chefVsChefControllerRef2.ResetMatch();
            }
            else if (mode == MultiplayerGameMode.RecipeTrading)
            {
                if (RecipeTradingController.Instance is var recipeTradingControllerRef2 && recipeTradingControllerRef2 != null) recipeTradingControllerRef2.StartTradeSession();
            }

            OnSessionStarted?.Invoke(Role, ActiveMode);
            Debug.Log($"[MultiplayerManager] Sesión P2P creada como ANFITRIÓN ({mode}) en puerto {port}");
            return true;
        }

        public bool JoinSession(string hostIp, int port, MultiplayerGameMode mode)
        {
            if (AccesoCerrado(mode)) return false;
            DisconnectSession();
            AnotarRival(0, "");

            _client = new P2PNetworkClient();
            _client.OnConnected += HandleClientConnected;
            _client.OnDisconnected += HandleClientDisconnected;
            _client.OnPacketReceived += HandleClientPacketReceived;

            if (!_client.Connect(hostIp, port))
            {
                _client = null;
                return false;
            }

            Role = NetworkRole.Client;
            ActiveMode = mode;

            if (ChefVsChefController.Instance is var chefVsChefControllerRef && chefVsChefControllerRef != null) chefVsChefControllerRef.Initialize(SendPacket);
            if (RecipeTradingController.Instance is var recipeTradingControllerRef && recipeTradingControllerRef != null) recipeTradingControllerRef.Initialize(SendPacket);

            OnSessionStarted?.Invoke(Role, ActiveMode);
            Debug.Log($"[MultiplayerManager] Conectando a sesión P2P como CLIENTE ({mode}) en {hostIp}:{port}");
            return true;
        }

        /// <summary>Abre una sala por internet. El código llega en OnOnlineRoomCreated.</summary>
        public void HostOnline(MultiplayerGameMode mode)
        {
            if (AccesoCerrado(mode)) return;
            var modoVs = ModoVs;
            AbrirOnline();
            ModoVs = modoVs;
            Role = NetworkRole.Host;
            ActiveMode = mode;
            PrepararControladores();
            _online.CrearSala(mode.ToString(), NombreLocal());
        }

        /// <summary>Entra a la sala de otro chef. El modo lo decide quien creó la sala.</summary>
        public void JoinOnline(string code)
        {
            AbrirOnline();
            Role = NetworkRole.Client;
            PrepararControladores();
            _online.UnirseASala(code, NombreLocal());
        }

        private void AbrirOnline()
        {
            DisconnectSession();
            AnotarRival(0, "");
            var online = new OnlineRelayTransport();
            _online = online;
            online.SalaCreada += codigo => { if (_online == online) OnOnlineRoomCreated?.Invoke(codigo); };
            online.Unido += (modo, rival) =>
            {
                if (_online != online) return;
                ActiveMode = Enum.TryParse(modo, out MultiplayerGameMode recibido) ? recibido : MultiplayerGameMode.SinglePlayer;
                // El modo se sabe recién al entrar: sin nivel se sale y la sala sigue libre para otro.
                if (AccesoCerrado(ActiveMode)) { DisconnectSession(); return; }
                AnotarRival(online.RivalUserId, rival);
                EntrarOnline(rival);
            };
            online.RivalEntro += rival => { if (_online == online) { AnotarRival(online.RivalUserId, rival); EntrarOnline(rival); } };
            online.PaqueteRecibido += paquete => { if (_online == online) ProcessPacket(paquete); };
            online.RivalSalio += () =>
            {
                if (_online != online) return;
                if (Junta3UI.Activa != null) Junta3UI.Activa.RivalSeFue(true); // lo confirma el servidor: pierde su apuesta
                NotificarPoolRemoteLeft(true);
                TerminarOnline("El otro chef salió de la sala.");
            };
            online.Cerrado += () => { if (_online == online) TerminarOnline(null); };
            online.RecordRecibido += (ganadas, perdidas) => { if (_online == online) OnOnlineRecord?.Invoke(ganadas, perdidas); };
            online.RecordConEmpatesRecibido += (ganadas, perdidas, empatadas) => { if (_online == online) OnOnlineRecordConEmpates?.Invoke(ganadas, perdidas, empatadas); };
            online.Fallo += texto => { if (_online == online) TerminarOnline(texto); };
        }

        private void AnotarRival(long userId, string nombre)
        {
            UltimoRivalId = userId;
            UltimoRivalNombre = nombre ?? "";
        }

        private void EntrarOnline(string rival)
        {
            HandleClientConnected();
            OnRemotePlayerJoined?.Invoke(rival);
            OnSessionStarted?.Invoke(Role, ActiveMode);
        }

        private void TerminarOnline(string motivo)
        {
            DisconnectSession();
            if (!string.IsNullOrEmpty(motivo)) OnOnlineError?.Invoke(motivo);
        }

        private void PrepararControladores()
        {
            if (ChefVsChefController.Instance != null) ChefVsChefController.Instance.Initialize(SendPacket);
            if (RecipeTradingController.Instance == null) return;
            RecipeTradingController.Instance.Initialize(SendPacket);
            if (ActiveMode == MultiplayerGameMode.RecipeTrading) RecipeTradingController.Instance.StartTradeSession();
        }

        /// <summary>Guarda en el servidor el final de un VS por internet. Por Wi-Fi no hace nada.</summary>
        public void ReportarResultadoVs(int[] misVentas, int[] susVentas, bool gane) => _online?.EnviarResultado(misVentas, susVentas, gane);

        /// <summary>Guarda en el servidor el final de un VS por internet indicando modo y si hubo empate.</summary>
        public void ReportarResultadoVs(int[] misVentas, int[] susVentas, bool gane, bool empate, ModoVs modo)
        {
            string nombreModo = modo == ModoVs.SoloConecta3 ? "conecta3" : modo == ModoVs.SoloPelea ? "pelea" : "completo";
            _online?.EnviarResultado(misVentas, susVentas, gane, empate, nombreModo);
        }

        private static string NombreLocal()
        {
            string nombre = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave?.playerName : null;
            return string.IsNullOrEmpty(nombre) ? "Chef" : nombre;
        }

        public void DisconnectSession()
        {
            var online = _online;
            _online = null; // primero, para que sus avisos de cierre ya no cuenten
            online?.Cerrar();
            _remoto = null;
            if (Junta3UI.Activa != null) Junta3UI.Activa.RivalSeFue();
            NotificarPoolRemoteLeft(false);

            if (LanDiscoveryBeacon.Instance is var lanDiscoveryBeaconRef && lanDiscoveryBeaconRef != null) lanDiscoveryBeaconRef.StopBroadcasting();
            if (LanDiscoveryBeacon.Instance is var lanDiscoveryBeaconRef2 && lanDiscoveryBeaconRef2 != null) lanDiscoveryBeaconRef2.StopListening();

            if (_server != null)
            {
                _server.StopServer();
                _server = null;
            }

            if (_client != null)
            {
                _client.Disconnect();
                _client = null;
            }

            if (_spawnedRemoteChef != null)
            {
                Destroy(_spawnedRemoteChef.gameObject);
                _spawnedRemoteChef = null;
            }

            if (CoopKitchenFusionService.Instance is var coopKitchenFusionServiceRef && coopKitchenFusionServiceRef != null) coopKitchenFusionServiceRef.RestoreSoloKitchen();

            // El cooperativo no tiene pantalla de resultado: al cerrarse se ofrece agregar al otro chef.
            if (ActiveMode == MultiplayerGameMode.Coop && UltimoRivalId > 0 && Application.isPlaying)
                RivalSocialUI.MostrarTarjeta(UltimoRivalId, UltimoRivalNombre);

            Role = NetworkRole.None;
            ActiveMode = MultiplayerGameMode.SinglePlayer;
            ModoVs = ModoVs.Completo;

            OnSessionEnded?.Invoke();
        }

        public void SendPacket(NetworkPacket packet)
        {
            if (!IsConnected || packet == null) return;

            if (Role == NetworkRole.Host && _server != null)
            {
                _server.SendToAll(packet);
            }
            else if (Role == NetworkRole.Client && _client != null)
            {
                _client.Send(packet);
            }
            else if (_online != null)
            {
                _online.Enviar(packet);
            }
        }

        private void HandleServerClientConnected(string clientId)
        {
            Debug.Log($"[MultiplayerManager] Cliente remoto conectado: {clientId}");

            // Enviar saludo de handshake con nuestra identidad
            SendHandshake();

            OnRemotePlayerJoined?.Invoke(clientId);
        }

        private void HandleServerClientDisconnected(string clientId)
        {
            Debug.Log($"[MultiplayerManager] Cliente remoto desconectado: {clientId}");
            if (_spawnedRemoteChef != null)
            {
                Destroy(_spawnedRemoteChef.gameObject);
                _spawnedRemoteChef = null;
            }
            if (Junta3UI.Activa != null) Junta3UI.Activa.RivalSeFue();
            NotificarPoolRemoteLeft(false);
            ApuestaUI.Cerrar(); // sin rival no hay con quién acordar: se vuelve a la sala, que sigue abierta
            OnRemotePlayerLeft?.Invoke(clientId);
        }

        private void HandleClientConnected()
        {
            Debug.Log("[MultiplayerManager] Conexión establecida con el Anfitrión");
            SendHandshake();

            if (ActiveMode == MultiplayerGameMode.Coop)
            {
                var layoutPayload = CoopKitchenFusionService.CreateLocalKitchenExportPayload();
                SendPacket(new NetworkPacket(NetworkPacketType.CoopKitchenLayoutSync, "Local", layoutPayload));
            }
        }

        private void HandleClientDisconnected()
        {
            Debug.Log("[MultiplayerManager] Conexión con el Anfitrión terminada");
            DisconnectSession();
        }

        private void SendHandshake()
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

            var payload = new HandshakePayload
            {
                playerName = NombreLocal(),
                characterId = save != null ? save.selectedPlayerCharacterID : "camilo",
                outfit = Characters.PlayerController.ResolveSavedOutfit(save).ToString(),
                gameMode = ActiveMode.ToString(),
                vsMode = (int)ModoVs,
                protocolVersion = 2,
                escenarios = Contenido.ContenidoRemoto.ClavesEscenarios()
            };

            SendPacket(new NetworkPacket(NetworkPacketType.HelloHandshake, "Local", payload));
        }

        private void HandleServerPacketReceived(string clientId, NetworkPacket packet)
        {
            ProcessPacket(packet);
        }

        private void HandleClientPacketReceived(NetworkPacket packet)
        {
            ProcessPacket(packet);
        }

        private void ProcessPacket(NetworkPacket packet)
        {
            if (packet == null) return;

            switch (packet.Type)
            {
                case NetworkPacketType.HelloHandshake:
                    var handshake = packet.GetPayload<HandshakePayload>();
                    if (handshake != null)
                    {
                        _remoto = handshake;
                        if (Role == NetworkRole.Client && ActiveMode == MultiplayerGameMode.ChefVsChef)
                            ModoVs = ParseModoVs(handshake.vsMode);
                        OnRemoteChefKnown?.Invoke();
                        if (ActiveMode != MultiplayerGameMode.ChefVsChef && ActiveMode != MultiplayerGameMode.Pool)
                            SpawnOrUpdateRemoteChef(handshake.playerName, handshake.characterId, handshake.outfit);
                        else if (ActiveMode == MultiplayerGameMode.ChefVsChef)
                        {
                            if (Application.isPlaying) AbrirApuesta();
                            else if (Role == NetworkRole.Host) EmpezarVs(0); // pruebas sin pantalla
                        }
                    }
                    break;

                case NetworkPacketType.ChefVsChefStart:
                    var inicio = packet.GetPayload<ChefVsChefStartPayload>();
                    if (inicio != null && ActiveMode == MultiplayerGameMode.ChefVsChef && Role == NetworkRole.Client)
                    {
                        ModoVs = ParseModoVs(inicio.vsMode);
                        // Solo se juega por lo que este jugador aceptó en pantalla.
                        if (inicio.bet == 0 || (ApuestaUI.Activa != null && ApuestaUI.Activa.Vale(inicio.bet))) AbrirVs(inicio.seed, inicio.bet, inicio.escenarios);
                        else TerminarOnline("No se pusieron de acuerdo en la apuesta.");
                    }
                    break;

                case NetworkPacketType.ChefVsChefBet:
                    if (ApuestaUI.Activa != null) ApuestaUI.Activa.Recibir(packet.GetPayload<ChefVsChefBetPayload>());
                    break;

                case NetworkPacketType.ChefVsChefSwap:
                    if (Junta3UI.Activa != null) Junta3UI.Activa.JugadaRival(packet.GetPayload<ChefVsChefSwapPayload>());
                    break;

                case NetworkPacketType.ChefVsChefPunch:
                    if (Junta3UI.Activa != null) Junta3UI.Activa.GolpeRival(packet.GetPayload<ChefVsChefPunchPayload>());
                    break;

                case NetworkPacketType.ChefVsChefTieVote:
                    if (Junta3UI.Activa != null) Junta3UI.Activa.VotoEmpateRival(packet.GetPayload<ChefVsChefTieVotePayload>());
                    break;

                case NetworkPacketType.PoolTiro:
                case NetworkPacketType.PoolApunta:
                case NetworkPacketType.PoolEstado:
                case NetworkPacketType.PoolOtra:
                case NetworkPacketType.PoolApuesta:
                case NetworkPacketType.PoolParte:
                    OnPoolPacketReceived?.Invoke(packet);
                    break;

                case NetworkPacketType.PlayerTransformSync:
                    var transformPayload = packet.GetPayload<TransformSyncPayload>();
                    if (transformPayload != null && _spawnedRemoteChef != null)
                    {
                        _spawnedRemoteChef.ApplyTransformSync(transformPayload);
                    }
                    break;

                case NetworkPacketType.ChefVsChefScoreSync:
                    var cvcPayload = packet.GetPayload<ChefVsChefPayload>();
                    if (cvcPayload != null && cvcPayload.round == 4 && Junta3UI.Activa != null)
                        Junta3UI.Activa.SincronizarRonda4(cvcPayload);
                    else if (ChefVsChefController.Instance is var chefVsChefControllerRef2 && chefVsChefControllerRef2 != null)
                        chefVsChefControllerRef2.ApplyOpponentScoreSync(cvcPayload);
                    break;

                case NetworkPacketType.RecipeTradeOffer:
                case NetworkPacketType.RecipeTradeConfirm:
                    var tradePayload = packet.GetPayload<RecipeTradePayload>();
                    if (RecipeTradingController.Instance is var recipeTradingControllerRef && recipeTradingControllerRef != null) recipeTradingControllerRef.ApplyTradeOfferFromNetwork(tradePayload);
                    break;

                case NetworkPacketType.CoopKitchenLayoutSync:
                    var fusionPayload = packet.GetPayload<CoopKitchenLayoutPayload>();
                    if (fusionPayload != null && Role == NetworkRole.Host)
                    {
                        if (CoopKitchenFusionService.Instance == null)
                        {
                            new GameObject("CoopKitchenFusionService").AddComponent<CoopKitchenFusionService>();
                        }
                        CoopKitchenFusionService.Instance.ApplyGuestKitchenLayout(fusionPayload);
                    }
                    break;

                case NetworkPacketType.Disconnect:
                    if (Junta3UI.Activa != null) Junta3UI.Activa.RivalSeFue(true);
                    NotificarPoolRemoteLeft(true);
                    if (_spawnedRemoteChef != null)
                    {
                        Destroy(_spawnedRemoteChef.gameObject);
                        _spawnedRemoteChef = null;
                    }
                    break;
            }
        }

        /// <summary>El anfitrión reparte la semilla: los dos tableros parten iguales.</summary>
        public void EmpezarVs(int apuesta)
        {
            int semilla = UnityEngine.Random.Range(1, int.MaxValue);
            string[] comunes = Contenido.ContenidoLogica.Compartidos(Contenido.ContenidoRemoto.ClavesEscenarios(), _remoto?.escenarios);
            if (!AbrirVs(semilla, apuesta, comunes)) return;
            SendPacket(new NetworkPacket(NetworkPacketType.ChefVsChefStart, "Local", new ChefVsChefStartPayload { seed = semilla, bet = apuesta, vsMode = (int)ModoVs, escenarios = comunes }));
        }

        private static ModoVs ParseModoVs(int raw) =>
            Enum.IsDefined(typeof(ModoVs), raw) ? (ModoVs)raw : ModoVs.Completo;

        /// <summary>Con los dos chefs adentro, primero acuerdan cuánto apuestan.</summary>
        private void AbrirApuesta()
        {
            if (!ChefVsChefController.IsVsModeUnlocked || ApuestaUI.Activa != null || Junta3UI.Abierta) return;
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            ApuestaUI.Abrir(this, NombreLocal(), save != null ? save.selectedPlayerCharacterID : "camilo",
                Junta3UI.TrajeDeChef(Characters.PlayerController.ResolveSavedOutfit(save)), RivalRemoto());
        }

        private Junta3UI.Rival RivalRemoto()
        {
            var rival = new Junta3UI.Rival();
            if (_remoto == null) return rival;
            rival.Nombre = string.IsNullOrEmpty(_remoto.playerName) ? "Chef" : _remoto.playerName;
            rival.Personaje = _remoto.characterId;
            if (Enum.TryParse(_remoto.outfit, true, out CharacterOutfit traje)) rival.Traje = traje;
            return rival;
        }

        private bool AbrirVs(int semilla, int apuesta, string[] escenarios)
        {
            var vs = ChefVsChefController.Instance;
            if (vs == null || vs.EnPartida) return false;
            vs.Modo = ModoVs;
            if (!vs.TryStartMatch(out _)) return false;
            if (!Application.isPlaying) return true; // pruebas sin pantalla
            ApuestaUI.Cerrar();
            Junta3UI.AbrirConRival(vs, semilla, Role == NetworkRole.Host, RivalRemoto(), apuesta, ModoVs, escenarios);
            return true;
        }

        private void SpawnOrUpdateRemoteChef(string pName, string cId, string outfit)
        {
            if (_spawnedRemoteChef == null)
            {
                var go = new GameObject($"RemoteChef_{pName}");
                _spawnedRemoteChef = go.AddComponent<RemoteChefActor>();
                // Posicionar cerca de la entrada o mesón
                _spawnedRemoteChef.transform.position = new Vector3(-2f, -8f, 0f);
            }

            _spawnedRemoteChef.SetupIdentity(pName, cId, outfit);
            Debug.Log($"[MultiplayerManager] Chef remoto configurado: {pName} ({cId})");
        }

        private void LateUpdate()
        {
            if (!IsConnected || ActiveMode == MultiplayerGameMode.ChefVsChef || ActiveMode == MultiplayerGameMode.Pool) return;

            // Sincronizar transformación del jugador local (12 ticks por segundo)
            if (Time.time - _lastTransformSyncTime > 0.083f)
            {
                _lastTransformSyncTime = Time.time;
                SyncLocalPlayerTransform();
            }
        }

        private void SyncLocalPlayerTransform()
        {
            var player = Characters.PlayerController.Instance != null
                ? Characters.PlayerController.Instance
                : FindAnyObjectByType<Characters.PlayerController>();
            if (player == null) return;

            Vector3 currentPos = player.transform.position;
            if (Vector3.Distance(currentPos, _lastSentPosition) < 0.01f) return;

            _lastSentPosition = currentPos;

            var payload = new TransformSyncPayload
            {
                posX = currentPos.x,
                posY = currentPos.y,
                moveX = player.MoveInput.x,
                moveY = player.MoveInput.y,
                isCooking = false,
                heldDishId = ""
            };

            SendPacket(new NetworkPacket(NetworkPacketType.PlayerTransformSync, "Local", payload));
        }

        private void OnDestroy()
        {
            if (_instance != null && _instance != this) return; // un duplicado no corta la sesión buena
            DisconnectSession();
        }
    }
}
