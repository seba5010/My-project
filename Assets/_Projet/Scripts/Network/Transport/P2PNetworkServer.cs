using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using VillaDelChef.Network.Core;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.Network.Transport
{
    /// <summary>
    /// Servidor P2P TCP asíncrono (Anfitrión) basado en AcceptTcpClientAsync/ReadAsync
    /// y CancellationTokenSource, sin bloqueo de hilos dedicados por socket.
    /// </summary>
    public class P2PNetworkServer
    {
        public int Port { get; private set; }
        public bool IsRunning { get; private set; }

        public event Action<string> OnClientConnected;
        public event Action<string> OnClientDisconnected;
        public event Action<string, NetworkPacket> OnPacketReceived;

        private TcpListener _listener;
        private CancellationTokenSource _serverCts;
        private volatile bool _serverRunning;

        private readonly ConcurrentDictionary<string, ClientSession> _clients = new ConcurrentDictionary<string, ClientSession>();

        private class ClientSession
        {
            public string Id;
            public TcpClient Client;
            public NetworkStream Stream;
            public CancellationTokenSource Cts;
            public volatile bool IsActive;
            public readonly object SendLock = new object();
        }

        public bool StartServer(int port = 7777)
        {
            if (IsRunning) StopServer();

            Port = port;
            try
            {
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();

                _serverRunning = true;
                IsRunning = true;
                _serverCts = new CancellationTokenSource();

                _ = AcceptLoopAsync(_serverCts.Token);

                Debug.Log($"[P2PNetworkServer] Servidor P2P iniciado exitosamente en puerto {port}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[P2PNetworkServer] Error iniciando servidor en puerto {port}: {ex.Message}");
                StopServer();
                return false;
            }
        }

        public void StopServer()
        {
            _serverRunning = false;
            IsRunning = false;

            try { _serverCts?.Cancel(); } catch { }
            try { _serverCts?.Dispose(); } catch { }
            _serverCts = null;

            try { _listener?.Stop(); } catch { }
            _listener = null;

            foreach (var kvp in _clients)
            {
                CloseSession(kvp.Value, notify: false);
            }
            _clients.Clear();

            Debug.Log("[P2PNetworkServer] Servidor detenido.");
        }

        private async Task AcceptLoopAsync(CancellationToken token)
        {
            try
            {
                while (_serverRunning && !token.IsCancellationRequested && _listener != null)
                {
                    TcpClient tcpClient = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
                    if (!_serverRunning || token.IsCancellationRequested)
                    {
                        try { tcpClient.Close(); } catch { }
                        break;
                    }

                    tcpClient.NoDelay = true;
                    string clientId = Guid.NewGuid().ToString("N").Substring(0, 8);
                    var session = new ClientSession
                    {
                        Id = clientId,
                        Client = tcpClient,
                        Stream = tcpClient.GetStream(),
                        Cts = CancellationTokenSource.CreateLinkedTokenSource(token),
                        IsActive = true
                    };

                    _clients[clientId] = session;
                    UnityMainThreadDispatcher.Enqueue(() => OnClientConnected?.Invoke(clientId));
                    _ = ClientReadLoopAsync(session, session.Cts.Token);
                }
            }
            catch (ObjectDisposedException)
            {
                // Listener cerrado normalmente en StopServer()
            }
            catch (SocketException)
            {
                // Listener detenido
            }
            catch (Exception ex)
            {
                if (_serverRunning)
                {
                    Debug.LogError($"[P2PNetworkServer] Error en AcceptLoopAsync: {ex}");
                }
            }
        }

        private async Task ClientReadLoopAsync(ClientSession session, CancellationToken token)
        {
            byte[] readBuffer = new byte[8192];
            byte[] accumulator = new byte[65536];
            int accumulatedBytes = 0;

            try
            {
                while (session.IsActive && _serverRunning && !token.IsCancellationRequested)
                {
                    int read = await session.Stream.ReadAsync(readBuffer, 0, readBuffer.Length, token).ConfigureAwait(false);
                    if (read <= 0)
                    {
                        break;
                    }

                    if (accumulatedBytes + read > accumulator.Length)
                    {
                        Debug.LogError($"[P2PNetworkServer] Buffer overflow en cliente {session.Id}. Desconectando.");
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
                            string sender = session.Id;
                            UnityMainThreadDispatcher.Enqueue(() => OnPacketReceived?.Invoke(sender, packet));
                        }
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // Desconexión esperada
            }
            catch (ObjectDisposedException)
            {
                // Socket cerrado
            }
            catch (Exception ex)
            {
                if (session.IsActive && _serverRunning)
                {
                    Debug.LogWarning($"[P2PNetworkServer] Error leyendo cliente {session.Id}: {ex.Message}");
                }
            }
            finally
            {
                CloseSession(session, notify: true);
            }
        }

        private void CloseSession(ClientSession session, bool notify)
        {
            if (session == null || !session.IsActive) return;
            session.IsActive = false;

            try { session.Cts?.Cancel(); } catch { }
            try { session.Cts?.Dispose(); } catch { }
            try { session.Stream?.Close(); } catch { }
            try { session.Client?.Close(); } catch { }

            _clients.TryRemove(session.Id, out _);

            if (notify)
            {
                string cid = session.Id;
                UnityMainThreadDispatcher.Enqueue(() => OnClientDisconnected?.Invoke(cid));
            }
        }

        public void SendToClient(string clientId, NetworkPacket packet)
        {
            if (!IsRunning || packet == null) return;
            if (_clients.TryGetValue(clientId, out var session) && session.IsActive)
            {
                try
                {
                    byte[] framed = NetworkMessageFraming.Pack(packet);
                    lock (session.SendLock)
                    {
                        if (!session.IsActive) return;
                        session.Stream.Write(framed, 0, framed.Length);
                        session.Stream.Flush();
                    }
                }
                catch
                {
                    CloseSession(session, notify: true);
                }
            }
        }

        public void SendToAll(NetworkPacket packet, string excludeClientId = null)
        {
            if (!IsRunning || packet == null) return;
            byte[] framed = NetworkMessageFraming.Pack(packet);

            foreach (var kvp in _clients)
            {
                if (kvp.Key == excludeClientId) continue;
                var session = kvp.Value;
                if (!session.IsActive) continue;

                try
                {
                    lock (session.SendLock)
                    {
                        if (!session.IsActive) continue;
                        session.Stream.Write(framed, 0, framed.Length);
                        session.Stream.Flush();
                    }
                }
                catch
                {
                    CloseSession(session, notify: true);
                }
            }
        }

        public int ConnectedClientsCount => _clients.Count;
    }
}
