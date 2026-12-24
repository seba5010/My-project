using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Network.Core;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Network.Transport;
using VillaDelChef.Save;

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
        RecipeTrading
    }

    /// <summary>
    /// Administrador maestro del multijugador P2P de Villa del Chef.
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

        public NetworkRole Role { get; private set; } = NetworkRole.None;
        public MultiplayerGameMode ActiveMode { get; private set; } = MultiplayerGameMode.SinglePlayer;
        public bool IsConnected => Role != NetworkRole.None && (_server != null && _server.IsRunning || _client != null && _client.IsConnected);

        public event Action<NetworkRole, MultiplayerGameMode> OnSessionStarted;
        public event Action OnSessionEnded;
        public event Action<string> OnRemotePlayerJoined;
        public event Action<string> OnRemotePlayerLeft;

        [Header("Prefabs & References")]
        [SerializeField] private RemoteChefActor remoteChefPrefab;

        private P2PNetworkServer _server;
        private P2PNetworkClient _client;
        private RemoteChefActor _spawnedRemoteChef;

        private float _lastTransformSyncTime;
        private Vector3 _lastSentPosition;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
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

        public bool HostSession(string roomName, MultiplayerGameMode mode, int port = 7777)
        {
            DisconnectSession();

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
            DisconnectSession();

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

        public void DisconnectSession()
        {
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

            Role = NetworkRole.None;
            ActiveMode = MultiplayerGameMode.SinglePlayer;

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
            string pName = (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null) ? SaveManager.Instance.CurrentSave.playerName : "Chef";
            string cId = (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null) ? SaveManager.Instance.CurrentSave.selectedPlayerCharacterID : "camilo";

            var payload = new HandshakePayload
            {
                playerName = pName,
                characterId = cId,
                outfit = "ChefWhite",
                gameMode = ActiveMode.ToString(),
                protocolVersion = 1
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
                        SpawnOrUpdateRemoteChef(handshake.playerName, handshake.characterId, handshake.outfit);
                        if (ActiveMode == MultiplayerGameMode.ChefVsChef && Role == NetworkRole.Host)
                        {
                            if (ChefVsChefController.Instance is var chefVsChefControllerRef && chefVsChefControllerRef != null) chefVsChefControllerRef.TryStartMatch(out _);
                        }
                    }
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
                    if (ChefVsChefController.Instance is var chefVsChefControllerRef2 && chefVsChefControllerRef2 != null) chefVsChefControllerRef2.ApplyOpponentScoreSync(cvcPayload);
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
                    if (_spawnedRemoteChef != null)
                    {
                        Destroy(_spawnedRemoteChef.gameObject);
                        _spawnedRemoteChef = null;
                    }
                    break;
            }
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
            if (!IsConnected) return;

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
            DisconnectSession();
        }
    }
}
