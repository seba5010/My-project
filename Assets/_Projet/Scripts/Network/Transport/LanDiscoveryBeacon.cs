using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace VillaDelChef.Network.Transport
{
    [Serializable]
    public class DiscoveredHost
    {
        public string hostName;
        public string ipAddress;
        public int port;
        public string gameMode;
        public int currentPlayers;
        public int maxPlayers;
        public float lastSeenTime;
    }

    /// <summary>
    /// Descubrimiento LAN zero-config por UDP broadcast (puerto 7779) usando ReceiveAsync
    /// y drenado concurrente en Update() con listas preasignadas sin asignaciones por frame.
    /// </summary>
    public class LanDiscoveryBeacon : MonoBehaviour
    {
        public const int DiscoveryPort = 7779;
        private const string BeaconPrefix = "VDC_BEACON_V1";

        private static LanDiscoveryBeacon _instance;
        public static LanDiscoveryBeacon Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
#if UNITY_2023_1_OR_NEWER
                    _instance = FindAnyObjectByType<LanDiscoveryBeacon>();
#else
                    _instance = FindObjectOfType<LanDiscoveryBeacon>();
#endif
                    if (_instance == null)
                    {
                        var go = new GameObject("LanDiscoveryBeacon");
                        _instance = go.AddComponent<LanDiscoveryBeacon>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        public bool IsBroadcasting { get; private set; }
        public bool IsListening { get; private set; }

        public event Action<List<DiscoveredHost>> OnHostsUpdated;

        private UdpClient _udpBroadcaster;
        private UdpClient _udpListener;
        private CancellationTokenSource _listenCts;
        private volatile bool _listeningRunning;

        private string _broadcastHostName = "Restaurante";
        private string _broadcastGameMode = "Coop";
        private int _broadcastPort = 7777;
        private int _broadcastCurrentPlayers = 1;
        private int _broadcastMaxPlayers = 2;
        private byte[] _cachedBeaconBytes;
        private readonly IPEndPoint _broadcastEndpoint = new IPEndPoint(IPAddress.Broadcast, DiscoveryPort);
        private float _lastBroadcastTime;
        private float _lastHostsNotifyTime;

        private readonly Dictionary<string, DiscoveredHost> _discoveredHosts = new Dictionary<string, DiscoveredHost>();
        private readonly ConcurrentQueue<(string ip, string message)> _incomingPackets = new ConcurrentQueue<(string, string)>();
        private readonly List<DiscoveredHost> _hostsSnapshot = new List<DiscoveredHost>(8);
        private readonly List<string> _expiredKeys = new List<string>(8);

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                // Puede crearse como hijo de MultiplayerManager (también persistente).
                // DontDestroyOnLoad solo es válido sobre una raíz.
                if (transform.parent == null) DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        public void StartBroadcasting(string hostName, string gameMode, int gamePort, int currentPlayers, int maxPlayers)
        {
            StopBroadcasting();
            _broadcastHostName = string.IsNullOrEmpty(hostName) ? "Mi Restaurante" : hostName.Replace("|", "-");
            _broadcastGameMode = string.IsNullOrEmpty(gameMode) ? "Coop" : gameMode;
            _broadcastPort = gamePort;
            _broadcastCurrentPlayers = currentPlayers;
            _broadcastMaxPlayers = maxPlayers;

            string message = $"{BeaconPrefix}|{_broadcastHostName}|{_broadcastGameMode}|{_broadcastPort}|{_broadcastCurrentPlayers}|{_broadcastMaxPlayers}";
            _cachedBeaconBytes = Encoding.UTF8.GetBytes(message);

            try
            {
                _udpBroadcaster = new UdpClient();
                _udpBroadcaster.EnableBroadcast = true;
                IsBroadcasting = true;
                _lastBroadcastTime = -999f;
                Debug.Log($"[LanDiscoveryBeacon] Iniciando broadcast de sala '{hostName}' ({gameMode}) en puerto UDP {DiscoveryPort}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LanDiscoveryBeacon] Error iniciando broadcaster: {ex.Message}");
                IsBroadcasting = false;
            }
        }

        public void StopBroadcasting()
        {
            IsBroadcasting = false;
            _cachedBeaconBytes = null;
            try { _udpBroadcaster?.Close(); } catch { }
            _udpBroadcaster = null;
        }

        public void StartListening()
        {
            StopListening();
            _discoveredHosts.Clear();
            while (_incomingPackets.TryDequeue(out _)) { }

            try
            {
                _udpListener = new UdpClient();
                _udpListener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _udpListener.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
                _udpListener.EnableBroadcast = true;

                _listeningRunning = true;
                IsListening = true;
                _listenCts = new CancellationTokenSource();
                _ = ListenLoopAsync(_listenCts.Token);

                Debug.Log($"[LanDiscoveryBeacon] Escuchando beacons LAN en puerto {DiscoveryPort}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LanDiscoveryBeacon] No se pudo enlazar el receptor UDP en puerto {DiscoveryPort}: {ex.Message}");
                StopListening();
            }
        }

        public void StopListening()
        {
            _listeningRunning = false;
            IsListening = false;

            try { _listenCts?.Cancel(); } catch { }
            try { _listenCts?.Dispose(); } catch { }
            _listenCts = null;

            try { _udpListener?.Close(); } catch { }
            _udpListener = null;
        }

        private void Update()
        {
            float now = Time.realtimeSinceStartup;

            if (IsBroadcasting && now - _lastBroadcastTime >= 1.5f)
            {
                _lastBroadcastTime = now;
                SendBeacon();
            }

            if (!IsListening) return;

            bool changed = false;
            while (_incomingPackets.TryDequeue(out var pkt))
            {
                if (ProcessBeaconPacket(pkt.ip, pkt.message, now))
                {
                    changed = true;
                }
            }

            if (_discoveredHosts.Count > 0)
            {
                _expiredKeys.Clear();
                foreach (var kvp in _discoveredHosts)
                {
                    if (now - kvp.Value.lastSeenTime > 5.0f)
                    {
                        _expiredKeys.Add(kvp.Key);
                    }
                }

                if (_expiredKeys.Count > 0)
                {
                    for (int i = 0; i < _expiredKeys.Count; i++)
                    {
                        _discoveredHosts.Remove(_expiredKeys[i]);
                    }
                    changed = true;
                }
            }

            if (changed || (now - _lastHostsNotifyTime >= 1.5f && _discoveredHosts.Count > 0))
            {
                _lastHostsNotifyTime = now;
                _hostsSnapshot.Clear();
                foreach (var host in _discoveredHosts.Values)
                {
                    _hostsSnapshot.Add(host);
                }
                OnHostsUpdated?.Invoke(_hostsSnapshot);
            }
        }

        private void SendBeacon()
        {
            if (_udpBroadcaster == null || _cachedBeaconBytes == null) return;
            try
            {
                _udpBroadcaster.SendAsync(_cachedBeaconBytes, _cachedBeaconBytes.Length, _broadcastEndpoint);
            }
            catch (Exception)
            {
                // Broadcast silencioso en caso de interfaz temporalmente no disponible
            }
        }

        private async Task ListenLoopAsync(CancellationToken token)
        {
            try
            {
                while (_listeningRunning && !token.IsCancellationRequested && _udpListener != null)
                {
                    UdpReceiveResult result = await _udpListener.ReceiveAsync().ConfigureAwait(false);
                    if (!_listeningRunning || token.IsCancellationRequested) break;

                    string raw = Encoding.UTF8.GetString(result.Buffer);
                    if (!string.IsNullOrEmpty(raw) && raw.StartsWith(BeaconPrefix, StringComparison.Ordinal))
                    {
                        string ip = result.RemoteEndPoint.Address.ToString();
                        _incomingPackets.Enqueue((ip, raw));
                    }
                }
            }
            catch (ObjectDisposedException)
            {
                // Cierre normal al llamar StopListening()
            }
            catch (SocketException)
            {
                // Cierre normal del socket UDP
            }
            catch (Exception ex)
            {
                if (_listeningRunning)
                {
                    Debug.LogWarning($"[LanDiscoveryBeacon] Error en ListenLoopAsync: {ex.Message}");
                }
            }
        }

        private bool ProcessBeaconPacket(string ip, string raw, float now)
        {
            string[] parts = raw.Split('|');
            if (parts.Length < 6) return false;

            int port = int.TryParse(parts[3], out int p) ? p : 7777;
            int curr = int.TryParse(parts[4], out int c) ? c : 1;
            int max = int.TryParse(parts[5], out int m) ? m : 2;
            string key = $"{ip}:{port}";

            bool isNewOrModified = false;
            if (!_discoveredHosts.TryGetValue(key, out var host))
            {
                host = new DiscoveredHost
                {
                    ipAddress = ip,
                    port = port
                };
                _discoveredHosts[key] = host;
                isNewOrModified = true;
            }
            else if (host.hostName != parts[1] || host.gameMode != parts[2] || host.currentPlayers != curr || host.maxPlayers != max)
            {
                isNewOrModified = true;
            }

            host.hostName = parts[1];
            host.gameMode = parts[2];
            host.port = port;
            host.currentPlayers = curr;
            host.maxPlayers = max;
            host.lastSeenTime = now;

            return isNewOrModified;
        }

        private void OnDestroy()
        {
            StopBroadcasting();
            StopListening();
            if (Instance == this) Instance = null;
        }
    }
}
