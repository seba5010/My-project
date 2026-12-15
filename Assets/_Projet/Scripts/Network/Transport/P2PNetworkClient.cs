using System;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VillaDelChef.Network.Core;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.Network.Transport
{
    /// <summary>
    /// Cliente P2P TCP asíncrono sobre Socket/NetworkStream usando Task + CancellationToken
    /// para evitar bloqueos del hilo principal en Connect/Read y eliminar hilos raw por socket.
    /// </summary>
    public class P2PNetworkClient
    {
        public bool IsConnected { get; private set; }
        public bool IsConnecting { get; private set; }
        public string ServerIp { get; private set; }
        public int ServerPort { get; private set; }

        public event Action OnConnected;
        public event Action OnDisconnected;
        public event Action<NetworkPacket> OnPacketReceived;

        private TcpClient _client;
        private NetworkStream _stream;
        private CancellationTokenSource _cts;
        private volatile bool _isRunning;
        private readonly object _sendLock = new object();

        public bool Connect(string hostIp, int port)
        {
            if (string.IsNullOrWhiteSpace(hostIp) || port <= 0 || port > 65535)
                return false;

            Disconnect();

            ServerIp = hostIp;
            ServerPort = port;
            IsConnecting = true;
            _isRunning = true;
            _cts = new CancellationTokenSource();

            _ = ConnectAndRunAsync(hostIp, port, 4000, _cts.Token);
            return true;
        }

        public async Task<bool> ConnectAsync(string hostIp, int port, int timeoutMs = 4000, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(hostIp) || port <= 0 || port > 65535)
                return false;

            Disconnect();

            ServerIp = hostIp;
            ServerPort = port;
            IsConnecting = true;
            _isRunning = true;
            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            bool connected = await EstablishConnectionAsync(hostIp, port, timeoutMs, _cts.Token).ConfigureAwait(false);
            if (connected)
            {
                _ = ReadLoopAsync(_cts.Token);
            }
            return connected;
        }

        private async Task ConnectAndRunAsync(string hostIp, int port, int timeoutMs, CancellationToken token)
        {
            bool connected = await EstablishConnectionAsync(hostIp, port, timeoutMs, token).ConfigureAwait(false);
            if (connected && !token.IsCancellationRequested && _isRunning)
            {
                await ReadLoopAsync(token).ConfigureAwait(false);
            }
        }

        private async Task<bool> EstablishConnectionAsync(string hostIp, int port, int timeoutMs, CancellationToken token)
        {
            try
            {
                var client = new TcpClient { NoDelay = true };
                _client = client;

                Task connectTask = client.ConnectAsync(hostIp, port);
                Task timeoutTask = Task.Delay(timeoutMs, token);
                Task completed = await Task.WhenAny(connectTask, timeoutTask).ConfigureAwait(false);

                if (completed != connectTask || token.IsCancellationRequested || !_isRunning)
                {
                    Debug.LogWarning($"[P2PNetworkClient] Timeout al conectar con {hostIp}:{port}");
                    CleanupClient(notifyDisconnected: true);
                    return false;
                }

                // Propagar excepción real de ConnectAsync si falló
                await connectTask.ConfigureAwait(false);

                if (!_isRunning || token.IsCancellationRequested)
                {
                    CleanupClient(notifyDisconnected: false);
                    return false;
                }

                _stream = client.GetStream();
                IsConnected = true;
                IsConnecting = false;

                UnityMainThreadDispatcher.Enqueue(() => OnConnected?.Invoke());
                Debug.Log($"[P2PNetworkClient] Conectado exitosamente con {hostIp}:{port}");
                return true;
            }
            catch (OperationCanceledException)
            {
                CleanupClient(notifyDisconnected: false);
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[P2PNetworkClient] Error conectando con {hostIp}:{port}: {ex.Message}");
                CleanupClient(notifyDisconnected: true);
                return false;
            }
        }

        public void Disconnect()
        {
            CleanupClient(notifyDisconnected: false);
        }

        private void CleanupClient(bool notifyDisconnected)
        {
            bool wasActive = IsConnected || IsConnecting || _isRunning;
            _isRunning = false;
            IsConnected = false;
            IsConnecting = false;

            try { _cts?.Cancel(); } catch { }
            try { _cts?.Dispose(); } catch { }
            _cts = null;

            try { _stream?.Close(); } catch { }
            try { _client?.Close(); } catch { }
            _stream = null;
            _client = null;

            if (notifyDisconnected && wasActive)
            {
                UnityMainThreadDispatcher.Enqueue(() => OnDisconnected?.Invoke());
            }
        }

        private async Task ReadLoopAsync(CancellationToken token)
        {
            byte[] readBuffer = new byte[8192];
            byte[] accumulator = new byte[65536];
            int accumulatedBytes = 0;

            try
            {
                while (_isRunning && !token.IsCancellationRequested && _client != null && _stream != null)
                {
                    int read = await _stream.ReadAsync(readBuffer, 0, readBuffer.Length, token).ConfigureAwait(false);
                    if (read <= 0)
                    {
                        break;
                    }

                    if (accumulatedBytes + read > accumulator.Length)
                    {
                        Debug.LogError("[P2PNetworkClient] Buffer overflow. Desconectando.");
                        break;
                    }

                    Buffer.BlockCopy(readBuffer, 0, accumulator, accumulatedBytes, read);
                    accumulatedBytes += read;

                    while (NetworkMessageFraming.TryUnpack(accumulator, accumulatedBytes, out var packet, out int consumed))
                    {
                        int remaining = accumulatedBytes - consumed;
                        if (remaining > 0)
                        {
                            Buffer.BlockCopy(accumulator, consumed, accumulator, 0, remaining);
                        }
                        accumulatedBytes = remaining;

                        if (packet != null)
                        {
                            UnityMainThreadDispatcher.Enqueue(() => OnPacketReceived?.Invoke(packet));
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Cancelación normal al desconectar
            }
            catch (ObjectDisposedException)
            {
                // Stream cerrado desde Disconnect()
            }
            catch (Exception ex)
            {
                if (_isRunning)
                {
                    Debug.LogWarning($"[P2PNetworkClient] Error leyendo red: {ex.Message}");
                }
            }
            finally
            {
                if (_isRunning)
                {
                    CleanupClient(notifyDisconnected: true);
                }
            }
        }

        public bool Send(NetworkPacket packet)
        {
            if (!IsConnected || _stream == null || packet == null) return false;

            try
            {
                byte[] framed = NetworkMessageFraming.Pack(packet);
                lock (_sendLock)
                {
                    if (!IsConnected || _stream == null) return false;
                    _stream.Write(framed, 0, framed.Length);
                    _stream.Flush();
                }
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[P2PNetworkClient] Error enviando paquete: {ex.Message}");
                CleanupClient(notifyDisconnected: true);
                return false;
            }
        }
    }
}
