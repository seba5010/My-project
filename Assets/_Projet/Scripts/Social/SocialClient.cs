using System;
using System.Collections.Generic;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Core;
using VillaDelChef.Network.Core;
using VillaDelChef.Network.Transport;
using VillaDelChef.Save;

namespace VillaDelChef.Social
{
    public sealed class SocialHttpResult<T>
    {
        public bool Ok;
        public long StatusCode;
        public T Data;
        public string ErrorCode = "";
        public string ErrorDetail = "";
    }

    /// <summary>
    /// Cliente HTTP y WebSocket para amigos, mensajes y llamadas de voz (villa_chef_api/SOCIAL.md).
    /// Se crea solo cuando alguien lo pide. Sin servidor configurado no abre conexiones ni escribe errores.
    /// </summary>
    public sealed partial class SocialClient : MonoBehaviour
    {
        private static SocialClient _instance;

        /// <summary>Proveedor de URL base (por defecto BackendConfig.UrlBase; reemplazable en pruebas).</summary>
        public static Func<string> ResolveUrlBase = () => BackendConfig.UrlBase;

        /// <summary>Reemplazo opcional del transporte HTTP para pruebas EditMode.</summary>
        public Func<string, string, string, Task<SocialHttpResult<string>>> EnviarHttpOverride;

        /// <summary>Reemplazo opcional del envío WebSocket para pruebas EditMode.</summary>
        public Func<string, Task> EnviarWsOverride;

        public static bool HayServidorDisponible => !string.IsNullOrEmpty(ObtenerUrlBase());

        public static SocialClient ExistingInstance => _instance;

        public static SocialClient Instance
        {
            get
            {
                if (_instance == null && !RuntimeLifecycle.IsQuitting)
                {
                    _instance = UnityEngine.Object.FindAnyObjectByType<SocialClient>(FindObjectsInactive.Include);
                    if (_instance == null)
                    {
                        var go = new GameObject("SocialClient");
                        _instance = go.AddComponent<SocialClient>();
                        if (Application.isPlaying) DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        public event Action<SocialMessage, string> MensajeRecibido;
        public event Action<SocialFriendRequest> SolicitudRecibida;
        public event Action AmistadCambio;
        public event Action<long, bool> PresenciaCambio;
        public event Action<SocialCallInfo> LlamadaCambio;
        public event Action<int, int> NoLeidosCambio;
        public event Action<string> Fallo;
        public event Action<long, long> LecturaRecibida;
        public event Action<byte[], int> AudioRecibido;
        public event Action ConexionCambio;
        public event Action HelloRecibido;

        public SocialProfile MiPerfil { get; private set; }
        public List<SocialProfile> Amigos { get; } = new List<SocialProfile>();
        public List<SocialFriendRequest> SolicitudesEntrantes { get; } = new List<SocialFriendRequest>();
        public List<SocialFriendRequest> SolicitudesSalientes { get; } = new List<SocialFriendRequest>();
        public List<SocialBlockEntry> Bloqueados { get; } = new List<SocialBlockEntry>();
        public SocialCallInfo LlamadaActual { get; private set; } = new SocialCallInfo();

        public int NoLeidosMensajes { get; private set; }
        public int SolicitudesPendientes { get; private set; }
        public int TotalNoLeidos => Mathf.Max(0, NoLeidosMensajes) + Mathf.Max(0, SolicitudesPendientes);
        public bool EstaConectado { get; private set; }
        public bool EstaConectando { get; private set; }
        public int IntentosConexion { get; private set; }
        public long ConversacionAbiertaUserId { get; set; }
        public bool CuentaBorradaEnSesion { get; private set; }
        public int TramasAudioEnviadas => Volatile.Read(ref _tramasAudioEnviadas);
        public int TramasAudioRecibidas => Volatile.Read(ref _tramasAudioRecibidas);

        private const int MaxMensajeWs = 65536;
        private const int MaxAudioBytes = 2048;
        private const double RenovacionPaseSegundos = 12.0 * 60.0;
        private const float IntervaloPingSegundos = 25f;
        private static readonly int[] EsperaReconexionSegundos = { 2, 5, 30, 60, 120, 300, 600 };

        private readonly SemaphoreSlim _turnoEnvio = new SemaphoreSlim(1, 1);
        private CancellationTokenSource _cicloCts;
        private ClientWebSocket _socket;
        private Task<string> _paseEnCurso;
        private string _token = "";
        private DateTime _tokenEmitidoUtc = DateTime.MinValue;
        private bool _activo;
        private bool _destruido;
        private bool _perfilSincronizado;
        private float _proximoPing;
        private float _proximaRevisionPase;
        private int _tramasAudioEnviadas;
        private int _tramasAudioRecibidas;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            _instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        }

        private void Update()
        {
            if (!_activo || _destruido || !HayServidorDisponible) return;

            float ahora = Time.unscaledTime;
            if (EstaConectado && ahora >= _proximoPing)
            {
                _proximoPing = ahora + IntervaloPingSegundos;
                _ = EnviarTextoWsAsync(JsonUtility.ToJson(new SocialWsPing()));
            }

            if (ahora >= _proximaRevisionPase)
            {
                _proximaRevisionPase = ahora + 30f;
                if (!string.IsNullOrEmpty(_token) && PasePorVencer())
                {
                    _ = AsegurarPaseAsync(true);
                }
            }
        }

        private void OnApplicationQuit()
        {
            Desconectar();
        }

        private void OnDestroy()
        {
            _destruido = true;
            Desconectar();
            if (_instance == this) _instance = null;
        }

        public static string ObtenerUrlBase()
        {
            string url = ResolveUrlBase != null ? ResolveUrlBase() : BackendConfig.UrlBase;
            return BackendConfig.Normalizar(url);
        }

        public static string UrlSocialWs(string urlBase, string token) =>
            (urlBase.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? "wss://" + urlBase.Substring(8)
                : "ws://" + urlBase.Substring(7)) + "/ws/social/?token=" + Uri.EscapeDataString(token ?? "");

        public static string NormalizarCodigoAmigo(string codigo) =>
            (codigo ?? "").Replace(" ", "").Replace("-", "").Trim().ToUpperInvariant();

        public static string DescribirFinLlamada(string reason)
        {
            switch (reason)
            {
                case "rechazada": return "Llamada rechazada.";
                case "sin_respuesta": return "No hubo respuesta.";
                case "ocupado": return "El chef está en otra llamada.";
                case "no_conectado": return "El chef no está conectado ahora.";
                case "colgada": return "Llamada finalizada.";
                case "desconexion": return "Se cortó la conexión.";
                case "limite": return "Se alcanzó el tiempo máximo de llamada.";
                default: return "Llamada terminada.";
            }
        }

        public void ReiniciarContadoresAudio()
        {
            Interlocked.Exchange(ref _tramasAudioEnviadas, 0);
            Interlocked.Exchange(ref _tramasAudioRecibidas, 0);
        }

        public void PermitirReconexionTrasBorrado()
        {
            CuentaBorradaEnSesion = false;
        }

        /// <summary>Permite simular estado conectado en pruebas EditMode sin abrir WebSocket real.</summary>
        public void EstablecerConectadoParaPruebas(bool conectado)
        {
            EstaConectado = conectado;
        }

        public void Conectar()
        {
            if (_destruido || _activo || CuentaBorradaEnSesion || !HayServidorDisponible || EnviarHttpOverride != null) return;
            _activo = true;
            _cicloCts?.Cancel();
            _cicloCts?.Dispose();
            _cicloCts = new CancellationTokenSource();
            _proximaRevisionPase = Time.unscaledTime + 30f;
            _ = BucleWebSocketAsync(_cicloCts.Token);
        }

        /// <summary>El jugador pidió reintentar: salta la espera y abre la conexión otra vez.</summary>
        public void Reintentar()
        {
            EsperaServidor.Forzar();
            if (EstaConectado) return;
            Desconectar();
            Conectar();
        }

        public void Desconectar()
        {
            _activo = false;
            EstaConectado = false;
            EstaConectando = false;
            var cts = _cicloCts;
            _cicloCts = null;
            if (cts != null)
            {
                try { cts.Cancel(); } catch (ObjectDisposedException) { }
                cts.Dispose();
            }
            CerrarSocketActual();
        }

        private void CerrarSocketActual()
        {
            var ws = _socket;
            _socket = null;
            if (ws == null) return;
            try { ws.Abort(); } catch (ObjectDisposedException) { } catch (Exception) { }
            try { ws.Dispose(); } catch (Exception) { }
        }

        /// <summary>El pase que ya se tiene, o vacío. Nunca pide uno nuevo.</summary>
        public string PaseVigente => PasePorVencer() ? "" : _token;

        private bool PasePorVencer() =>
            string.IsNullOrEmpty(_token) || (DateTime.UtcNow - _tokenEmitidoUtc).TotalSeconds >= RenovacionPaseSegundos;

        private async Task<string> AsegurarPaseAsync(bool forzar)
        {
            string url = ObtenerUrlBase();
            if (string.IsNullOrEmpty(url)) return null;
            if (!forzar && !PasePorVencer()) return _token;

            if (_paseEnCurso != null) return await _paseEnCurso;

            Task<string> pedido = PedirNuevoPaseAsync(url);
            _paseEnCurso = pedido;
            try
            {
                return await pedido;
            }
            finally
            {
                if (ReferenceEquals(_paseEnCurso, pedido)) _paseEnCurso = null;
            }
        }

        private async Task<string> PedirNuevoPaseAsync(string url)
        {
            string nuevo = await OnlineRelayTransport.PedirPaseAsync(url, true);
            if (!string.IsNullOrEmpty(nuevo))
            {
                _token = nuevo;
                _tokenEmitidoUtc = DateTime.UtcNow;
            }
            return nuevo;
        }

        private async Task BucleWebSocketAsync(CancellationToken ct)
        {
            int intento = 0;
            while (_activo && !_destruido && !ct.IsCancellationRequested)
            {
                string url = ObtenerUrlBase();
                if (string.IsNullOrEmpty(url))
                {
                    _activo = false;
                    return;
                }

                try
                {
                    while (!EsperaServidor.PuedeIntentar) await Task.Delay(1000, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                EstaConectando = true;
                IntentosConexion++;
                InvocarSeguro(ConexionCambio, nameof(ConexionCambio));

                bool forzarPase = false;
                try
                {
                    string token = await AsegurarPaseAsync(false);
                    if (ct.IsCancellationRequested || !_activo) return;
                    if (string.IsNullOrEmpty(token))
                    {
                        EstaConectando = false;
                        EstaConectado = false;
                        InvocarSeguro(ConexionCambio, nameof(ConexionCambio));
                    }
                    else
                    {
                        var ws = new ClientWebSocket();
                        _socket = ws;
                        using (var limite = CancellationTokenSource.CreateLinkedTokenSource(ct))
                        {
                            limite.CancelAfter(EsperaServidor.PlazoPantallaMs);
                            await ws.ConnectAsync(new Uri(UrlSocialWs(url, token)), limite.Token);
                        }

                        if (ct.IsCancellationRequested || !_activo)
                        {
                            CerrarSocketActual();
                            return;
                        }

                        EsperaServidor.Reiniciar();
                        intento = 0;
                        EstaConectando = false;
                        EstaConectado = true;
                        _proximoPing = Time.unscaledTime + IntervaloPingSegundos;
                        InvocarSeguro(ConexionCambio, nameof(ConexionCambio));

                        WebSocketCloseStatus? cierre = await LeerWsAsync(ws, ct);
                        if (cierre.HasValue && (int)cierre.Value == 4401)
                        {
                            forzarPase = true;
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception)
                {
                    // La reconexión vuelve a intentar con espera escalonada sin llenar la consola.
                }
                finally
                {
                    CerrarSocketActual();
                    bool cambio = EstaConectado || EstaConectando;
                    EstaConectado = false;
                    EstaConectando = false;
                    if (LlamadaActual.State != SocialCallState.Inactiva && !_destruido)
                    {
                        CerrarLlamadaPorDesconexion();
                    }
                    if (cambio && !_destruido) InvocarSeguro(ConexionCambio, nameof(ConexionCambio));
                }

                if (!_activo || _destruido || ct.IsCancellationRequested) break;

                if (forzarPase) _token = "";
                int espera = EsperaReconexionSegundos[Mathf.Min(intento, EsperaReconexionSegundos.Length - 1)];
                intento++;
                try
                {
                    await Task.Delay(espera * 1000, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private void CerrarLlamadaPorDesconexion()
        {
            string callId = LlamadaActual.CallId;
            var terminada = new SocialCallInfo
            {
                State = SocialCallState.Terminada,
                CallId = callId,
                PeerUserId = LlamadaActual.PeerUserId,
                PeerName = LlamadaActual.PeerName,
                PeerCharacterId = LlamadaActual.PeerCharacterId,
                EndReason = "desconexion"
            };
            LlamadaActual = new SocialCallInfo();
            InvocarSeguro(LlamadaCambio, terminada, nameof(LlamadaCambio));
        }

        private async Task<WebSocketCloseStatus?> LeerWsAsync(ClientWebSocket ws, CancellationToken ct)
        {
            var bufer = new byte[4096];
            using (var acumulado = new MemoryStream())
            {
                while (_activo && !_destruido && !ct.IsCancellationRequested && ws.State == WebSocketState.Open)
                {
                    WebSocketReceiveResult r = await ws.ReceiveAsync(new ArraySegment<byte>(bufer), ct).ConfigureAwait(false);
                    if (r.MessageType == WebSocketMessageType.Close) return ws.CloseStatus;

                    if (r.MessageType == WebSocketMessageType.Binary)
                    {
                        if (r.EndOfMessage && acumulado.Length == 0)
                        {
                            if (r.Count > 0 && r.Count <= MaxAudioBytes)
                            {
                                var copia = new byte[r.Count];
                                Buffer.BlockCopy(bufer, 0, copia, 0, r.Count);
                                InvocarAudio(copia, r.Count);
                            }
                            continue;
                        }
                        if (acumulado.Length + r.Count <= MaxAudioBytes)
                        {
                            acumulado.Write(bufer, 0, r.Count);
                        }
                        if (!r.EndOfMessage) continue;
                        int len = (int)acumulado.Length;
                        if (len > 0 && len <= MaxAudioBytes)
                        {
                            var copia = new byte[len];
                            Buffer.BlockCopy(acumulado.GetBuffer(), 0, copia, 0, len);
                            InvocarAudio(copia, len);
                        }
                        acumulado.SetLength(0);
                        continue;
                    }

                    acumulado.Write(bufer, 0, r.Count);
                    if (acumulado.Length > MaxMensajeWs) throw new InvalidDataException("Mensaje social demasiado grande");
                    if (!r.EndOfMessage) continue;

                    string json = Encoding.UTF8.GetString(acumulado.GetBuffer(), 0, (int)acumulado.Length);
                    acumulado.SetLength(0);
                    UnityMainThreadDispatcher.Enqueue(() =>
                    {
                        if (!_destruido) ProcesarMensajeWs(json);
                    });
                }
            }
            return ws.CloseStatus;
        }

        private void InvocarAudio(byte[] datos, int largo)
        {
            Interlocked.Increment(ref _tramasAudioRecibidas);
            var handler = AudioRecibido;
            if (handler == null) return;
            try { handler.Invoke(datos, largo); }
            catch (Exception) { }
        }

        private async Task EnviarTextoWsAsync(string json)
        {
            if (EnviarWsOverride != null)
            {
                if (!string.IsNullOrEmpty(json)) await EnviarWsOverride(json);
                return;
            }
            var ws = _socket;
            if (_destruido || ws == null || ws.State != WebSocketState.Open || string.IsNullOrEmpty(json)) return;
            byte[] datos = Encoding.UTF8.GetBytes(json);
            if (datos.Length > MaxMensajeWs) return;
            var ct = _cicloCts != null ? _cicloCts.Token : CancellationToken.None;
            try
            {
                await _turnoEnvio.WaitAsync(ct).ConfigureAwait(false);
                try
                {
                    if (!_destruido && _socket == ws && ws.State == WebSocketState.Open)
                        await ws.SendAsync(new ArraySegment<byte>(datos), WebSocketMessageType.Text, true, ct).ConfigureAwait(false);
                }
                finally { _turnoEnvio.Release(); }
            }
            catch (Exception) { }
        }

        /// <summary>Envía una trama binaria de audio (mu-law 16 kHz mono) durante una llamada activa.</summary>
        public void EnviarAudio(byte[] datos, int largo)
        {
            if (_destruido || datos == null || largo <= 0 || largo > MaxAudioBytes) return;
            if (LlamadaActual.State != SocialCallState.Activa) return;
            var ws = _socket;
            if (ws == null || ws.State != WebSocketState.Open) return;
            // Si hay un envío en curso, se descarta esta trama de voz para no acumular retraso.
            if (!_turnoEnvio.Wait(0)) return;
            var copia = new byte[largo];
            Buffer.BlockCopy(datos, 0, copia, 0, largo);
            _ = EnviarBinarioConTurnoAsync(ws, copia);
        }

        private async Task EnviarBinarioConTurnoAsync(ClientWebSocket ws, byte[] copia)
        {
            var ct = _cicloCts != null ? _cicloCts.Token : CancellationToken.None;
            try
            {
                if (!_destruido && _socket == ws && ws.State == WebSocketState.Open)
                {
                    await ws.SendAsync(new ArraySegment<byte>(copia), WebSocketMessageType.Binary, true, ct).ConfigureAwait(false);
                    Interlocked.Increment(ref _tramasAudioEnviadas);
                }
            }
            catch (Exception) { }
            finally { _turnoEnvio.Release(); }
        }

        // ---------- Comandos de llamada por WebSocket ----------

        public void IniciarLlamadaWs(long toUserId, string nombre, string characterId)
        {
            if (LlamadaActual != null && LlamadaActual.State != SocialCallState.Inactiva)
            {
                NotificarFallo("Ya hay una llamada en curso.");
                return;
            }
            if (!EstaConectado || toUserId <= 0)
            {
                NotificarFallo("Sin conexión con el servidor para iniciar la llamada.");
                return;
            }
            LlamadaActual = new SocialCallInfo
            {
                State = SocialCallState.Llamando,
                CallId = "",
                PeerUserId = toUserId,
                PeerName = nombre ?? "",
                PeerCharacterId = characterId ?? ""
            };
            InvocarSeguro(LlamadaCambio, LlamadaActual, nameof(LlamadaCambio));
            _ = EnviarTextoWsAsync(JsonUtility.ToJson(new SocialWsCallStart { t = "call.start", to = toUserId }));
        }

        public void AceptarLlamadaWs(string callId)
        {
            if (string.IsNullOrEmpty(callId)) return;
            _ = EnviarTextoWsAsync(JsonUtility.ToJson(new SocialWsCallAction { t = "call.accept", call = callId }));
        }

        public void RechazarLlamadaWs(string callId)
        {
            if (string.IsNullOrEmpty(callId)) return;
            _ = EnviarTextoWsAsync(JsonUtility.ToJson(new SocialWsCallAction { t = "call.decline", call = callId }));
        }

        public void ColgarLlamadaWs(string callId)
        {
            if (string.IsNullOrEmpty(callId))
            {
                if (LlamadaActual.State != SocialCallState.Inactiva)
                {
                    LlamadaActual = new SocialCallInfo();
                    InvocarSeguro(LlamadaCambio, LlamadaActual, nameof(LlamadaCambio));
                }
                return;
            }
            _ = EnviarTextoWsAsync(JsonUtility.ToJson(new SocialWsCallAction { t = "call.end", call = callId }));
        }

        // ---------- Procesamiento de mensajes WebSocket (público para pruebas EditMode) ----------

        public void ProcesarMensajeWs(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            SocialWsIncoming m;
            try { m = JsonUtility.FromJson<SocialWsIncoming>(json); }
            catch (ArgumentException) { return; }
            if (m == null || string.IsNullOrEmpty(m.t)) return;

            switch (m.t)
            {
                case "hello":
                    NoLeidosMensajes = Mathf.Max(0, m.unread);
                    SolicitudesPendientes = Mathf.Max(0, m.requests);
                    EmitirNoLeidos();
                    InvocarSeguro(HelloRecibido, nameof(HelloRecibido));
                    // Hay transferencias esperando cobro: se cobran al conectarse.
                    if (m.transfers > 0) _ = SincronizarTransferenciasAsync();
                    break;

                case "transfer":
                    ProcesarAvisoTransferencia(m.transfer);
                    break;

                case "message":
                    if (m.message != null && m.message.id > 0)
                    {
                        ProcesarMensajeEntrante(m.message, m.name);
                    }
                    break;

                case "read":
                    InvocarSeguro(LecturaRecibida, m.user_id, m.up_to, nameof(LecturaRecibida));
                    break;

                case "request":
                    if (m.request != null && m.request.id > 0)
                    {
                        if (!SolicitudesEntrantes.Exists(r => r.id == m.request.id))
                        {
                            SolicitudesEntrantes.Insert(0, m.request);
                            SolicitudesPendientes = Mathf.Max(SolicitudesPendientes + 1, SolicitudesEntrantes.Count);
                            EmitirNoLeidos();
                        }
                        InvocarSeguro(SolicitudRecibida, m.request, nameof(SolicitudRecibida));
                    }
                    break;

                case "accepted":
                    if (m.friend != null && m.friend.user_id > 0)
                    {
                        InsertarOActualizarAmigo(m.friend);
                        int quitadasEntrantes = SolicitudesEntrantes.RemoveAll(r => r.user_id == m.friend.user_id);
                        SolicitudesSalientes.RemoveAll(r => r.user_id == m.friend.user_id);
                        if (quitadasEntrantes > 0)
                        {
                            SolicitudesPendientes = Mathf.Max(0, SolicitudesPendientes - quitadasEntrantes);
                            EmitirNoLeidos();
                        }
                        InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
                    }
                    break;

                case "removed":
                    // Según SOCIAL.md: quitar de la lista sin mostrar aviso al jugador.
                    int idx = Amigos.FindIndex(a => a.user_id == m.user_id);
                    if (idx >= 0)
                    {
                        int sinLeer = Amigos[idx].unread;
                        Amigos.RemoveAt(idx);
                        if (sinLeer > 0)
                        {
                            NoLeidosMensajes = Mathf.Max(0, NoLeidosMensajes - sinLeer);
                            EmitirNoLeidos();
                        }
                    }
                    InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
                    break;

                case "presence":
                    SocialProfile amigo = Amigos.Find(a => a.user_id == m.user_id);
                    if (amigo != null) amigo.online = m.online;
                    InvocarSeguro(PresenciaCambio, m.user_id, m.online, nameof(PresenciaCambio));
                    break;

                case "call.incoming":
                    if (LlamadaActual != null && LlamadaActual.State != SocialCallState.Inactiva)
                    {
                        if (!string.IsNullOrEmpty(m.call))
                        {
                            RechazarLlamadaWs(m.call);
                        }
                        break;
                    }
                    LlamadaActual = new SocialCallInfo
                    {
                        State = SocialCallState.Entrante,
                        CallId = m.call ?? "",
                        PeerUserId = m.user_id,
                        PeerName = m.name ?? "",
                        PeerCharacterId = m.character_id ?? ""
                    };
                    InvocarSeguro(LlamadaCambio, LlamadaActual, nameof(LlamadaCambio));
                    break;

                case "call.ringing":
                    if (LlamadaActual == null || LlamadaActual.State != SocialCallState.Llamando ||
                        (!string.IsNullOrEmpty(LlamadaActual.CallId) && !string.IsNullOrEmpty(m.call) && LlamadaActual.CallId != m.call))
                    {
                        if (!string.IsNullOrEmpty(m.call)) ColgarLlamadaWs(m.call);
                        break;
                    }
                    LlamadaActual.State = SocialCallState.Llamando;
                    LlamadaActual.CallId = m.call ?? "";
                    InvocarSeguro(LlamadaCambio, LlamadaActual, nameof(LlamadaCambio));
                    break;

                case "call.accepted":
                    if (LlamadaActual != null && LlamadaActual.State == SocialCallState.Llamando)
                    {
                        if (!string.IsNullOrEmpty(LlamadaActual.CallId) && !string.IsNullOrEmpty(m.call) && LlamadaActual.CallId != m.call)
                        {
                            ColgarLlamadaWs(m.call);
                            break;
                        }
                        LlamadaActual.State = SocialCallState.Activa;
                        if (!string.IsNullOrEmpty(m.call)) LlamadaActual.CallId = m.call;
                        InvocarSeguro(LlamadaCambio, LlamadaActual, nameof(LlamadaCambio));
                    }
                    else if (LlamadaActual != null && LlamadaActual.State == SocialCallState.Entrante &&
                        !string.IsNullOrEmpty(LlamadaActual.CallId) && LlamadaActual.CallId == m.call)
                    {
                        LlamadaActual.State = SocialCallState.Activa;
                        InvocarSeguro(LlamadaCambio, LlamadaActual, nameof(LlamadaCambio));
                    }
                    else
                    {
                        if (!string.IsNullOrEmpty(m.call)) ColgarLlamadaWs(m.call);
                    }
                    break;

                case "call.ended":
                    if (LlamadaActual.State == SocialCallState.Inactiva) break;
                    bool coincideId = !string.IsNullOrEmpty(LlamadaActual.CallId) && LlamadaActual.CallId == m.call;
                    bool llamandoSinId = LlamadaActual.State == SocialCallState.Llamando && string.IsNullOrEmpty(LlamadaActual.CallId);
                    if (coincideId || llamandoSinId)
                    {
                        var fin = new SocialCallInfo
                        {
                            State = SocialCallState.Terminada,
                            CallId = string.IsNullOrEmpty(m.call) ? LlamadaActual.CallId : m.call,
                            PeerUserId = LlamadaActual.PeerUserId,
                            PeerName = LlamadaActual.PeerName,
                            PeerCharacterId = LlamadaActual.PeerCharacterId,
                            EndReason = m.reason ?? ""
                        };
                        LlamadaActual = new SocialCallInfo();
                        InvocarSeguro(LlamadaCambio, fin, nameof(LlamadaCambio));
                    }
                    break;

                case "pong":
                    break;

                case "invite":
                    ProcesarInvitacion(m);
                    break;

                case "error":
                    if (LlamadaActual.State == SocialCallState.Llamando && string.IsNullOrEmpty(LlamadaActual.CallId))
                    {
                        var fallida = new SocialCallInfo
                        {
                            State = SocialCallState.Terminada,
                            CallId = "",
                            PeerUserId = LlamadaActual.PeerUserId,
                            PeerName = LlamadaActual.PeerName,
                            PeerCharacterId = LlamadaActual.PeerCharacterId,
                            EndReason = ""
                        };
                        LlamadaActual = new SocialCallInfo();
                        InvocarSeguro(LlamadaCambio, fallida, nameof(LlamadaCambio));
                    }
                    if (m.err != "muy_rapido")
                    {
                        NotificarFallo(string.IsNullOrEmpty(m.detail) ? "El servidor rechazó la acción." : m.detail);
                    }
                    break;
            }
        }

        private void ProcesarMensajeEntrante(SocialMessage msg, string nombreRemitente)
        {
            long miId = MiPerfil != null ? MiPerfil.user_id : 0;
            bool esPropio = miId > 0 && msg.@from == miId;
            long otroId = esPropio ? msg.to : msg.@from;

            SocialProfile amigo = Amigos.Find(a => a.user_id == otroId);
            if (amigo != null)
            {
                amigo.last_message = msg;
                if (!esPropio && ConversacionAbiertaUserId != otroId)
                {
                    amigo.unread++;
                }
            }

            if (!esPropio && ConversacionAbiertaUserId != otroId)
            {
                NoLeidosMensajes++;
                EmitirNoLeidos();
            }

            InvocarSeguro(MensajeRecibido, msg, nombreRemitente ?? "", nameof(MensajeRecibido));
        }

        public void AplicarResumenAmigos(SocialFriendsOverview resumen)
        {
            Amigos.Clear();
            SolicitudesEntrantes.Clear();
            SolicitudesSalientes.Clear();

            int sumaNoLeidos = 0;
            if (resumen != null)
            {
                if (resumen.friends != null)
                {
                    for (int i = 0; i < resumen.friends.Length; i++)
                    {
                        if (resumen.friends[i] == null) continue;
                        Amigos.Add(resumen.friends[i]);
                        sumaNoLeidos += Mathf.Max(0, resumen.friends[i].unread);
                    }
                }
                if (resumen.incoming != null)
                {
                    for (int i = 0; i < resumen.incoming.Length; i++)
                        if (resumen.incoming[i] != null) SolicitudesEntrantes.Add(resumen.incoming[i]);
                }
                if (resumen.outgoing != null)
                {
                    for (int i = 0; i < resumen.outgoing.Length; i++)
                        if (resumen.outgoing[i] != null) SolicitudesSalientes.Add(resumen.outgoing[i]);
                }
            }

            NoLeidosMensajes = sumaNoLeidos;
            SolicitudesPendientes = SolicitudesEntrantes.Count;
            EmitirNoLeidos();
            InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
        }

        public void RegistrarLeidoLocal(long userId)
        {
            SocialProfile amigo = Amigos.Find(a => a.user_id == userId);
            int descontar = 0;
            if (amigo != null && amigo.unread > 0)
            {
                descontar = amigo.unread;
                amigo.unread = 0;
            }
            else if (NoLeidosMensajes > 0 && amigo == null)
            {
                descontar = 1;
            }

            if (descontar > 0)
            {
                NoLeidosMensajes = Mathf.Max(0, NoLeidosMensajes - descontar);
                EmitirNoLeidos();
            }
        }

        public void NotificarFallo(string mensaje)
        {
            if (string.IsNullOrEmpty(mensaje)) return;
            InvocarSeguro(Fallo, mensaje, nameof(Fallo));
        }

        private void InsertarOActualizarAmigo(SocialProfile amigo)
        {
            int idx = Amigos.FindIndex(a => a.user_id == amigo.user_id);
            if (idx >= 0) Amigos[idx] = amigo;
            else Amigos.Add(amigo);
        }

        private void EmitirNoLeidos() =>
            InvocarSeguro(NoLeidosCambio, NoLeidosMensajes, SolicitudesPendientes, nameof(NoLeidosCambio));

        // ---------- Peticiones HTTP /api/v1/social/ ----------

        public async Task<SocialHttpResult<SocialProfile>> CargarPerfilAsync()
        {
            var res = await EnviarHttpAsync<SocialProfile>("GET", "me", null);
            if (res.Ok && res.Data != null)
            {
                MiPerfil = res.Data;
                if (!_perfilSincronizado)
                {
                    _perfilSincronizado = true;
                    _ = SincronizarIdentidadLocalSiFaltaAsync(res.Data);
                }
            }
            return res;
        }

        private async Task SincronizarIdentidadLocalSiFaltaAsync(SocialProfile actual)
        {
            if (actual == null || !HayServidorDisponible) return;
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null) return;

            string nombreLocal = (save.playerName ?? "").Trim();
            string charLocal = (save.selectedPlayerCharacterID ?? "").Trim();
            bool faltaNombre = !string.IsNullOrEmpty(nombreLocal) && actual.name.StartsWith("Chef-", StringComparison.Ordinal);
            bool faltaChar = !string.IsNullOrEmpty(charLocal) && string.IsNullOrEmpty(actual.character_id);
            if (!faltaNombre && !faltaChar) return;

            string nombreFinal = faltaNombre ? nombreLocal : actual.name;
            if (nombreFinal.Length > 24) nombreFinal = nombreFinal.Substring(0, 24).Trim();
            if (string.IsNullOrEmpty(nombreFinal)) return;

            await ActualizarPerfilAsync(nombreFinal, faltaChar ? charLocal : actual.character_id);
        }

        public async Task<SocialHttpResult<SocialProfile>> ActualizarPerfilAsync(string nombre, string characterId)
        {
            var body = new SocialPatchProfileBody { name = nombre ?? "", character_id = characterId ?? "" };
            var res = await EnviarHttpAsync<SocialProfile>("PATCH", "me", JsonUtility.ToJson(body));
            if (res.Ok && res.Data != null) MiPerfil = res.Data;
            return res;
        }

        public async Task<SocialHttpResult<SocialProfile>> ActualizarAceptarSolicitudesAsync(bool aceptar)
        {
            var body = new SocialPatchAcceptBody { accept_requests = aceptar };
            var res = await EnviarHttpAsync<SocialProfile>("PATCH", "me", JsonUtility.ToJson(body));
            if (res.Ok && res.Data != null) MiPerfil = res.Data;
            return res;
        }

        public async Task<SocialHttpResult<SocialFriendsOverview>> CargarAmigosAsync()
        {
            var res = await EnviarHttpAsync<SocialFriendsOverview>("GET", "friends", null);
            if (res.Ok && res.Data != null) AplicarResumenAmigos(res.Data);
            return res;
        }

        public async Task<SocialHttpResult<SocialSendRequestResponse>> EnviarSolicitudAsync(string codigo)
        {
            string limpio = NormalizarCodigoAmigo(codigo);
            var res = await EnviarHttpAsync<SocialSendRequestResponse>("POST", "requests", JsonUtility.ToJson(new SocialCodeBody { code = limpio }));
            if (res.Ok && res.Data != null)
            {
                if (res.Data.EsAmigoDirecto)
                {
                    InsertarOActualizarAmigo(res.Data.friend);
                    SolicitudesEntrantes.RemoveAll(r => r.user_id == res.Data.friend.user_id);
                    SolicitudesPendientes = SolicitudesEntrantes.Count;
                    EmitirNoLeidos();
                }
                else if (res.Data.id > 0)
                {
                    SolicitudesSalientes.Insert(0, new SocialFriendRequest
                    {
                        id = res.Data.id,
                        user_id = res.Data.user_id,
                        name = res.Data.name,
                        character_id = res.Data.character_id,
                        created_at = res.Data.created_at
                    });
                }
                InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
            }
            return res;
        }

        public async Task<SocialHttpResult<SocialFriendResponse>> AceptarSolicitudAsync(long requestId)
        {
            var res = await EnviarHttpAsync<SocialFriendResponse>("POST", $"requests/{requestId}/accept", "{}");
            if (res.Ok && res.Data != null && res.Data.friend != null)
            {
                InsertarOActualizarAmigo(res.Data.friend);
                SolicitudesEntrantes.RemoveAll(r => r.id == requestId || r.user_id == res.Data.friend.user_id);
                SolicitudesPendientes = SolicitudesEntrantes.Count;
                EmitirNoLeidos();
                InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
            }
            return res;
        }

        public async Task<SocialHttpResult<bool>> RechazarOCancelarSolicitudAsync(long requestId)
        {
            var res = await EnviarHttpNoContentAsync("DELETE", $"requests/{requestId}", null);
            if (res.Ok)
            {
                int quitadas = SolicitudesEntrantes.RemoveAll(r => r.id == requestId);
                SolicitudesSalientes.RemoveAll(r => r.id == requestId);
                if (quitadas > 0)
                {
                    SolicitudesPendientes = SolicitudesEntrantes.Count;
                    EmitirNoLeidos();
                }
                InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
            }
            return res;
        }

        public async Task<SocialHttpResult<bool>> EliminarAmigoAsync(long userId)
        {
            var res = await EnviarHttpNoContentAsync("DELETE", $"friends/{userId}", null);
            if (res.Ok)
            {
                int idx = Amigos.FindIndex(a => a.user_id == userId);
                if (idx >= 0)
                {
                    int sinLeer = Amigos[idx].unread;
                    Amigos.RemoveAt(idx);
                    if (sinLeer > 0)
                    {
                        NoLeidosMensajes = Mathf.Max(0, NoLeidosMensajes - sinLeer);
                        EmitirNoLeidos();
                    }
                }
                InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
            }
            return res;
        }

        public async Task<SocialHttpResult<SocialBlocksResponse>> CargarBloqueadosAsync()
        {
            var res = await EnviarHttpAsync<SocialBlocksResponse>("GET", "blocks", null);
            if (res.Ok && res.Data != null)
            {
                Bloqueados.Clear();
                if (res.Data.blocks != null) Bloqueados.AddRange(res.Data.blocks);
            }
            return res;
        }

        public async Task<SocialHttpResult<bool>> BloquearUsuarioAsync(long userId)
        {
            var res = await EnviarHttpNoContentAsync("POST", "blocks", JsonUtility.ToJson(new SocialUserIdBody { user_id = userId }));
            if (res.Ok)
            {
                int idx = Amigos.FindIndex(a => a.user_id == userId);
                if (idx >= 0)
                {
                    int sinLeer = Amigos[idx].unread;
                    Amigos.RemoveAt(idx);
                    if (sinLeer > 0) NoLeidosMensajes = Mathf.Max(0, NoLeidosMensajes - sinLeer);
                }
                SolicitudesEntrantes.RemoveAll(r => r.user_id == userId);
                SolicitudesSalientes.RemoveAll(r => r.user_id == userId);
                SolicitudesPendientes = SolicitudesEntrantes.Count;
                EmitirNoLeidos();
                OlvidarBloqueado(userId);
                InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
            }
            return res;
        }

        public async Task<SocialHttpResult<bool>> DesbloquearUsuarioAsync(long userId)
        {
            var res = await EnviarHttpNoContentAsync("DELETE", $"blocks/{userId}", null);
            if (res.Ok)
            {
                Bloqueados.RemoveAll(b => b.user_id == userId);
            }
            return res;
        }

        public Task<SocialHttpResult<SocialMessagesPage>> CargarMensajesAsync(long userId, long beforeId = 0)
        {
            string ruta = beforeId > 0 ? $"messages/{userId}?before={beforeId}" : $"messages/{userId}";
            return EnviarHttpAsync<SocialMessagesPage>("GET", ruta, null);
        }

        public async Task<SocialHttpResult<SocialMessage>> EnviarMensajeAsync(long userId, string texto, string clientId = null)
        {
            string idLocal = string.IsNullOrEmpty(clientId) ? Guid.NewGuid().ToString("N") : clientId;
            var body = new SocialSendMessageBody { text = texto ?? "", client_id = idLocal };
            var res = await EnviarHttpAsync<SocialMessage>("POST", $"messages/{userId}", JsonUtility.ToJson(body));
            if (res.Ok && res.Data != null)
            {
                SocialProfile amigo = Amigos.Find(a => a.user_id == userId);
                if (amigo != null) amigo.last_message = res.Data;
            }
            return res;
        }

        public async Task<SocialHttpResult<bool>> MarcarLeidoAsync(long userId, long upToId)
        {
            if (upToId <= 0) return new SocialHttpResult<bool> { Ok = true, Data = true };
            var res = await EnviarHttpNoContentAsync("POST", $"messages/{userId}/read", JsonUtility.ToJson(new SocialMarkReadBody { up_to = upToId }));
            if (res.Ok) RegistrarLeidoLocal(userId);
            return res;
        }

        public Task<SocialHttpResult<bool>> ReportarUsuarioAsync(long userId, string reason, long messageId = 0, string text = "")
        {
            string json = messageId > 0
                ? JsonUtility.ToJson(new SocialReportMessageBody { user_id = userId, reason = reason ?? "otro", message_id = messageId, text = text ?? "" })
                : JsonUtility.ToJson(new SocialReportBody { user_id = userId, reason = reason ?? "otro", text = text ?? "" });
            return EnviarHttpNoContentAsync("POST", "reports", json);
        }

        public async Task<SocialHttpResult<bool>> BorrarCuentaAsync()
        {
            var res = await EnviarHttpNoContentAsync("DELETE", "/api/v1/account", null);
            if (res.Ok)
            {
                CuentaBorradaEnSesion = true;
                Desconectar();
                _token = "";
                OnlineRelayTransport.OlvidarPase();
                _tokenEmitidoUtc = DateTime.MinValue;
                _perfilSincronizado = false;
                if (LlamadaActual.State != SocialCallState.Inactiva)
                {
                    LlamadaActual = new SocialCallInfo();
                    InvocarSeguro(LlamadaCambio, LlamadaActual, nameof(LlamadaCambio));
                }
                MiPerfil = null;
                Amigos.Clear();
                SolicitudesEntrantes.Clear();
                SolicitudesSalientes.Clear();
                Bloqueados.Clear();
                Recientes.Clear();
                LimpiarTransferenciasLocales();
                DescartarInvitacion();
                NoLeidosMensajes = 0;
                SolicitudesPendientes = 0;
                ConversacionAbiertaUserId = 0;
                EmitirNoLeidos();
                InvocarSeguro(ConexionCambio, nameof(ConexionCambio));
                InvocarSeguro(AmistadCambio, nameof(AmistadCambio));
            }
            return res;
        }

        private async Task<SocialHttpResult<T>> EnviarHttpAsync<T>(string metodo, string ruta, string cuerpoJson) where T : class
        {
            var raw = await EjecutarHttpConReintentoAsync(metodo, ruta, cuerpoJson);
            var salida = new SocialHttpResult<T>
            {
                Ok = raw.Ok,
                StatusCode = raw.StatusCode,
                ErrorCode = raw.ErrorCode,
                ErrorDetail = raw.ErrorDetail
            };
            if (raw.Ok && !string.IsNullOrEmpty(raw.Data))
            {
                try { salida.Data = JsonUtility.FromJson<T>(raw.Data); }
                catch (ArgumentException)
                {
                    salida.Ok = false;
                    salida.ErrorDetail = "La respuesta del servidor no se pudo leer.";
                }
            }
            return salida;
        }

        private async Task<SocialHttpResult<bool>> EnviarHttpNoContentAsync(string metodo, string ruta, string cuerpoJson)
        {
            var raw = await EjecutarHttpConReintentoAsync(metodo, ruta, cuerpoJson);
            return new SocialHttpResult<bool>
            {
                Ok = raw.Ok,
                StatusCode = raw.StatusCode,
                Data = raw.Ok,
                ErrorCode = raw.ErrorCode,
                ErrorDetail = raw.ErrorDetail
            };
        }

        private async Task<SocialHttpResult<string>> EjecutarHttpConReintentoAsync(string metodo, string ruta, string cuerpoJson)
        {
            if (EnviarHttpOverride != null)
            {
                return await EnviarHttpOverride(metodo, ruta, cuerpoJson);
            }

            string urlBase = ObtenerUrlBase();
            if (string.IsNullOrEmpty(urlBase))
            {
                return new SocialHttpResult<string> { Ok = false, ErrorCode = "sin_servidor", ErrorDetail = "" };
            }

            string token = await AsegurarPaseAsync(false);
            if (string.IsNullOrEmpty(token))
            {
                return new SocialHttpResult<string> { Ok = false, ErrorCode = "sin_conexion", ErrorDetail = "No se pudo hablar con el servidor." };
            }

            var res = await EnviarUnaVezAsync(urlBase, token, metodo, ruta, cuerpoJson);
            if (res.StatusCode == 401)
            {
                token = await AsegurarPaseAsync(true);
                if (!string.IsNullOrEmpty(token))
                {
                    res = await EnviarUnaVezAsync(urlBase, token, metodo, ruta, cuerpoJson);
                }
            }
            return res;
        }

        private static async Task<SocialHttpResult<string>> EnviarUnaVezAsync(string urlBase, string token, string metodo, string ruta, string cuerpoJson)
        {
            string url = !string.IsNullOrEmpty(ruta) && ruta.StartsWith("/", StringComparison.Ordinal)
                ? urlBase + ruta
                : urlBase + "/api/v1/social/" + ruta;
            if (!EsperaServidor.PuedeIntentar)
            {
                return new SocialHttpResult<string> { Ok = false, ErrorCode = "sin_conexion", ErrorDetail = EsperaServidor.Mensaje + "." };
            }
            using (var pedido = new UnityWebRequest(url, metodo))
            {
                if (cuerpoJson != null)
                {
                    pedido.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpoJson));
                    pedido.SetRequestHeader("Content-Type", "application/json");
                }
                pedido.downloadHandler = new DownloadHandlerBuffer();
                pedido.SetRequestHeader("Authorization", "Bearer " + token);
                pedido.timeout = 12;

                var espera = new TaskCompletionSource<bool>();
                pedido.SendWebRequest().completed += _ => espera.TrySetResult(true);
                await espera.Task;
                EsperaServidor.Registrar(pedido.responseCode);

                string texto = pedido.downloadHandler != null ? pedido.downloadHandler.text : "";
                if (pedido.result == UnityWebRequest.Result.Success && pedido.responseCode >= 200 && pedido.responseCode < 300)
                {
                    return new SocialHttpResult<string> { Ok = true, StatusCode = pedido.responseCode, Data = texto };
                }

                SocialErrorDto err = null;
                if (!string.IsNullOrEmpty(texto))
                {
                    try { err = JsonUtility.FromJson<SocialErrorDto>(texto); }
                    catch (ArgumentException) { }
                }

                string detalle = err != null && !string.IsNullOrEmpty(err.detail)
                    ? err.detail
                    : pedido.responseCode == 0
                        ? "No se pudo conectar con el servidor."
                        : "El servidor no pudo completar la acción.";
                return new SocialHttpResult<string>
                {
                    Ok = false,
                    StatusCode = pedido.responseCode,
                    ErrorCode = err != null ? (err.error ?? "") : "red",
                    ErrorDetail = detalle
                };
            }
        }

        // ---------- Invocación resiliente (R34) ----------

        private static void InvocarSeguro(Action evt, string nombre)
        {
            if (evt == null) return;
            Delegate[] lista = evt.GetInvocationList();
            for (int i = 0; i < lista.Length; i++)
            {
                Delegate d = lista[i];
                if (d == null) continue;
                if (d.Target is UnityEngine.Object obj && obj == null) continue;
                try { ((Action)d)(); }
                catch (Exception ex) { Debug.LogWarning($"[SocialClient] Error en suscriptor de {nombre}: {ex.Message}"); }
            }
        }

        private static void InvocarSeguro<T>(Action<T> evt, T arg, string nombre)
        {
            if (evt == null) return;
            Delegate[] lista = evt.GetInvocationList();
            for (int i = 0; i < lista.Length; i++)
            {
                Delegate d = lista[i];
                if (d == null) continue;
                if (d.Target is UnityEngine.Object obj && obj == null) continue;
                try { ((Action<T>)d)(arg); }
                catch (Exception ex) { Debug.LogWarning($"[SocialClient] Error en suscriptor de {nombre}: {ex.Message}"); }
            }
        }

        private static void InvocarSeguro<T1, T2>(Action<T1, T2> evt, T1 a1, T2 a2, string nombre)
        {
            if (evt == null) return;
            Delegate[] lista = evt.GetInvocationList();
            for (int i = 0; i < lista.Length; i++)
            {
                Delegate d = lista[i];
                if (d == null) continue;
                if (d.Target is UnityEngine.Object obj && obj == null) continue;
                try { ((Action<T1, T2>)d)(a1, a2); }
                catch (Exception ex) { Debug.LogWarning($"[SocialClient] Error en suscriptor de {nombre}: {ex.Message}"); }
            }
        }
    }
}
