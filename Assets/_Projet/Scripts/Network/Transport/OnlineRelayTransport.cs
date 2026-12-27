using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Network.Core;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.Network.Transport
{
    /// <summary>
    /// Conecta a dos chefs por internet: pide un pase de invitado a Django y abre un WebSocket
    /// que reenvía los mismos NetworkPacket que usa el modo Wi-Fi. Todos los eventos llegan en el hilo principal.
    /// </summary>
    public sealed class OnlineRelayTransport
    {
        [Serializable]
        public sealed class Mensaje
        {
            public string t = "";
            public string mode = "";
            public string code = "";
            public string name = "";
            public string peer = "";
            public string d = "";
            public string err = "";
            public string detail = "";
            public int[] mine;
            public int[] theirs;
            public bool won;
            public bool draw;
            public int wins;
            public int losses;
            public int draws;
            public int v = 1;
        }

        [Serializable] private sealed class PaseInvitado { public string device_id; }
        [Serializable] private sealed class Pase { public string access; }

        public event Action<string> SalaCreada;
        public event Action<string, string> Unido;      // modo, nombre del rival
        public event Action<string> RivalEntro;
        public event Action RivalSalio;
        public event Action<NetworkPacket> PaqueteRecibido;
        public event Action<string> Fallo;
        public event Action<int, int> RecordRecibido;   // ganadas, perdidas
        public event Action<int, int, int> RecordConEmpatesRecibido; // ganadas, perdidas, empatadas
        public event Action Cerrado;

        public string Codigo { get; private set; } = "";
        public bool HayRival { get; private set; }

        private const int MaxMensaje = 70000;
        private readonly SemaphoreSlim _turnoEnvio = new SemaphoreSlim(1, 1);
        private readonly CancellationTokenSource _cancelar = new CancellationTokenSource();
        private ClientWebSocket _socket;
        private volatile bool _cerrado;

        public void CrearSala(string modo, string nombre) =>
            _ = ConectarAsync(new Mensaje { t = "create", mode = modo, name = nombre });

        public void UnirseASala(string codigo, string nombre) =>
            _ = ConectarAsync(new Mensaje { t = "join", code = NormalizarCodigo(codigo), name = nombre });

        public static string NormalizarCodigo(string codigo) =>
            (codigo ?? "").Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();

        public void Enviar(NetworkPacket paquete)
        {
            if (paquete != null && HayRival) _ = EnviarAsync(new Mensaje { t = "pkt", d = JsonUtility.ToJson(paquete) });
        }

        /// <summary>Cuenta al servidor cómo terminó. Solo lo guarda si el otro equipo dice lo mismo.</summary>
        public void EnviarResultado(int[] misVentas, int[] susVentas, bool gane) =>
            EnviarResultado(misVentas, susVentas, gane, false, "completo");

        /// <summary>Cuenta al servidor cómo terminó en cualquiera de los 3 modos, incluyendo empate.</summary>
        public void EnviarResultado(int[] misVentas, int[] susVentas, bool gane, bool empate, string modo)
        {
            if (HayRival) _ = EnviarAsync(new Mensaje
            {
                t = "result",
                mine = misVentas,
                theirs = susVentas,
                won = gane && !empate,
                draw = empate,
                mode = string.IsNullOrEmpty(modo) ? "completo" : modo
            });
        }

        public void Cerrar()
        {
            if (_cerrado) return;
            _cerrado = true;
            HayRival = false;
            _cancelar.Cancel();
            try { _socket?.Abort(); } catch (ObjectDisposedException) { }
            _socket?.Dispose();
        }

        private async Task ConectarAsync(Mensaje primero)
        {
            try
            {
                string url = BackendConfig.UrlBase;
                if (string.IsNullOrEmpty(url))
                {
                    AvisarFallo("El juego por internet todavía no está disponible. Prueba con el mismo Wi-Fi.");
                    return;
                }

                string token = await PedirPaseAsync(url);
                if (_cerrado) return;
                if (string.IsNullOrEmpty(token))
                {
                    AvisarFallo("No se pudo hablar con el servidor. Revisa tu internet e inténtalo de nuevo.");
                    return;
                }

                _socket = new ClientWebSocket();
                using (var limite = CancellationTokenSource.CreateLinkedTokenSource(_cancelar.Token))
                {
                    limite.CancelAfter(10000);
                    await _socket.ConnectAsync(new Uri(BackendConfig.UrlPartidas(url, token)), limite.Token).ConfigureAwait(false);
                }
                await EnviarAsync(primero).ConfigureAwait(false);
                await LeerAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (_cerrado) return;
                EnPrincipal(() => Debug.LogWarning($"[OnlineRelayTransport] Conexión interrumpida: {ex.GetType().Name}"));
                AvisarFallo("Se perdió la conexión con el servidor.");
            }
            finally
            {
                bool avisar = !_cerrado;
                Cerrar();
                if (avisar) EnPrincipal(() => Cerrado?.Invoke());
            }
        }

        public static async Task<string> PedirPaseAsync(string url)
        {
            string cuerpo = JsonUtility.ToJson(new PaseInvitado { device_id = BackendConfig.IdEquipo });
            using (var pedido = new UnityWebRequest(url + "/api/v1/auth/guest", UnityWebRequest.kHttpVerbPOST))
            {
                pedido.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpo));
                pedido.downloadHandler = new DownloadHandlerBuffer();
                pedido.SetRequestHeader("Content-Type", "application/json");
                pedido.timeout = 10;
                var espera = new TaskCompletionSource<bool>();
                pedido.SendWebRequest().completed += _ => espera.TrySetResult(true);
                await espera.Task;
                if (pedido.result != UnityWebRequest.Result.Success) return null;
                try { return JsonUtility.FromJson<Pase>(pedido.downloadHandler.text)?.access; }
                catch (ArgumentException) { return null; }
            }
        }

        private async Task EnviarAsync(Mensaje mensaje)
        {
            if (_cerrado || _socket == null) return;
            byte[] datos = Encoding.UTF8.GetBytes(JsonUtility.ToJson(mensaje));
            if (datos.Length > MaxMensaje) return;
            try
            {
                // ClientWebSocket solo admite un envío a la vez.
                await _turnoEnvio.WaitAsync(_cancelar.Token).ConfigureAwait(false);
                try
                {
                    if (!_cerrado && _socket.State == WebSocketState.Open)
                        await _socket.SendAsync(new ArraySegment<byte>(datos), WebSocketMessageType.Text, true, _cancelar.Token).ConfigureAwait(false);
                }
                finally { _turnoEnvio.Release(); }
            }
            catch (Exception)
            {
                // La lectura detecta el corte y avisa una sola vez.
            }
        }

        private async Task LeerAsync()
        {
            var bufer = new byte[8192];
            using (var acumulado = new MemoryStream())
            {
                while (!_cerrado && _socket.State == WebSocketState.Open)
                {
                    WebSocketReceiveResult r = await _socket.ReceiveAsync(new ArraySegment<byte>(bufer), _cancelar.Token).ConfigureAwait(false);
                    if (r.MessageType == WebSocketMessageType.Close) return;
                    acumulado.Write(bufer, 0, r.Count);
                    if (acumulado.Length > MaxMensaje * 2) throw new InvalidDataException("Mensaje demasiado grande");
                    if (!r.EndOfMessage) continue;
                    string json = Encoding.UTF8.GetString(acumulado.GetBuffer(), 0, (int)acumulado.Length);
                    acumulado.SetLength(0);
                    EnPrincipal(() => Procesar(json));
                }
            }
        }

        internal void Procesar(string json)
        {
            if (_cerrado) return;
            Mensaje m;
            try { m = JsonUtility.FromJson<Mensaje>(json); }
            catch (ArgumentException) { return; }
            if (m == null) return;

            switch (m.t)
            {
                case "created":
                    Codigo = m.code;
                    SalaCreada?.Invoke(m.code);
                    break;
                case "joined":
                    Codigo = m.code;
                    HayRival = true;
                    Unido?.Invoke(m.mode, m.peer);
                    break;
                case "peer_joined":
                    HayRival = true;
                    RivalEntro?.Invoke(m.peer);
                    break;
                case "peer_left":
                    HayRival = false;
                    RivalSalio?.Invoke();
                    break;
                case "pkt":
                    NetworkPacket paquete = null;
                    try { paquete = JsonUtility.FromJson<NetworkPacket>(m.d); }
                    catch (ArgumentException) { }
                    if (paquete != null) PaqueteRecibido?.Invoke(paquete);
                    break;
                case "final":
                    RecordRecibido?.Invoke(m.wins, m.losses);
                    RecordConEmpatesRecibido?.Invoke(m.wins, m.losses, m.draws);
                    break;
                case "error":
                    // Un resultado que no se pudo guardar no corta la partida.
                    if (m.err == "resultado_distinto" || m.err == "resultado_invalido") Debug.LogWarning($"[OnlineRelayTransport] {m.detail}");
                    else if (m.err != "muy_rapido") Fallo?.Invoke(string.IsNullOrEmpty(m.detail) ? "El servidor rechazó la acción." : m.detail);
                    break;
            }
        }

        private void AvisarFallo(string texto) => EnPrincipal(() => Fallo?.Invoke(texto));

        private static void EnPrincipal(Action accion) => UnityMainThreadDispatcher.Enqueue(accion);
    }
}
