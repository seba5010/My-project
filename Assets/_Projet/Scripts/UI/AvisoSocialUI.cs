using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Network.Transport;
using VillaDelChef.Social;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Aviso superior liviano (4 s) para mensajes de amigos y tarjeta de llamada entrante.
    /// No tapa el centro, no pausa el juego, no bloquea toques fuera de su tarjeta y se oculta
    /// durante Junta3UI, ApuestaUI, el tutorial o cuando el jugador silenció avisos.
    /// </summary>
    public sealed partial class AvisoSocialUI : MonoBehaviour
    {
        public const string ClaveSilenciar = "social_avisos_silenciados";
        public const float DuracionAvisoSegundos = 4f;
        private const float IntervaloTimbreSegundos = 2.2f;

        private static readonly Color FondoCrema = new Color(0.98f, 0.96f, 0.91f, 0.98f);
        private static readonly Color TintaOscura = new Color(0.16f, 0.14f, 0.13f, 1f);
        private static readonly Color TintaSecundaria = new Color(0.34f, 0.30f, 0.26f, 1f);
        private static readonly Color VerdeContestar = new Color(0.14f, 0.52f, 0.28f, 1f);
        private static readonly Color RojoRechazar = new Color(0.72f, 0.22f, 0.18f, 1f);

        private static AvisoSocialUI _instance;
        public static AvisoSocialUI ExistingInstance => _instance;

        public static bool Silenciados
        {
            get => PlayerPrefs.GetInt(ClaveSilenciar, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(ClaveSilenciar, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public bool AvisoVisible => _tarjetaMensaje != null && _tarjetaMensaje.activeSelf;
        public bool LlamadaVisible => _tarjetaLlamada != null && _tarjetaLlamada.activeSelf;
        public int AvisosGuardadosComoNoLeidos { get; private set; }
        public long UltimoUsuarioAviso { get; private set; }
        /// <summary>Suprime temporalmente avisos y llamadas (simula VS/apuesta/tutorial en pruebas).</summary>
        public bool SupresionTemporalForzada { get; set; }

        private Canvas _canvas;
        private GameObject _tarjetaMensaje;
        private Text _msgNombre;
        private Text _msgCuerpo;
        private float _msgRestante;
        private string _ultimoRemitente = "";

        private GameObject _tarjetaLlamada;
        private Text _llamadaTitulo;
        private Text _llamadaDetalle;
        private float _proximoTimbre;
        private string _llamadaDescartadaId = "";
        private AudioClip _clipTimbre;
        private Sprite _spriteRespaldo;
        private SocialClient _clienteSuscrito;

        // Aviso del servidor (mantenimiento): usa la misma tarjeta, una vez por texto y por sesión.
        public const float DuracionAvisoServidorSegundos = 12f;
        private static readonly HashSet<string> _textosMostrados = new HashSet<string>();
        private string _pendienteServidor = "";
        private float _esperaServidor;
        private bool _avisoServidor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void OlvidarAvisosServidor() => _textosMostrados.Clear();

        /// <summary>Lo deja esperando: se muestra en el menú o el restaurante cuando no estorbe.</summary>
        public void AvisarServidor(string texto)
        {
            _pendienteServidor = texto ?? "";
            _esperaServidor = 2f; // que la escena y el tutorial alcancen a partir
        }

        /// <summary>Devuelve true si se mostró. No lo silencia el ajuste de avisos de amigos.</summary>
        public bool MostrarAvisoServidor(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto) || _textosMostrados.Contains(texto) || ServidorSuprimido()) return false;
            if (_tarjetaMensaje == null) ConstruirUI();
            string limpio = texto.Replace('\r', ' ').Replace('\n', ' ').Trim();
            float alto = Mathf.Clamp(20f * Mathf.Ceil(limpio.Length / 40f), 34f, 170f);
            MedirTarjeta(alto, true);
            _avisoServidor = true;
            UltimoUsuarioAviso = 0; // así tocarla solo la cierra
            if (_msgNombre != null) _msgNombre.text = "Aviso (toca para cerrar)";
            if (_msgCuerpo != null) _msgCuerpo.text = limpio;
            _msgRestante = DuracionAvisoServidorSegundos;
            _tarjetaMensaje.SetActive(true);
            PosicionarBajoAreaSegura(_tarjetaMensaje.GetComponent<RectTransform>(), 16f);
            _textosMostrados.Add(texto);
            return true;
        }

        private bool ServidorSuprimido() =>
            SupresionTemporalForzada || DebeOcultarAviso(Junta3UI.Abierta, ApuestaUI.Activa != null,
                TutorialManager.IsTutorialInProgress || TutorialUI.IsPanelShowing, false);

        private void RevisarAvisoServidor()
        {
            if (_pendienteServidor.Length == 0) return;
            _esperaServidor -= Time.unscaledDeltaTime;
            if (_esperaServidor > 0f) return;
            string escena = SceneManager.GetActiveScene().name;
            if (escena != "01_MainMenu" && escena != "02_Restaurant") return;
            if (MostrarAvisoServidor(_pendienteServidor) || _textosMostrados.Contains(_pendienteServidor)) _pendienteServidor = "";
        }

        private void MedirTarjeta(float altoCuerpo, bool ajustarLetra)
        {
            if (_tarjetaMensaje == null || _msgCuerpo == null) return;
            var medida = _msgCuerpo.GetComponent<LayoutElement>();
            medida.minHeight = medida.preferredHeight = altoCuerpo;
            var rt = _tarjetaMensaje.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, 54f + altoCuerpo);
            _msgCuerpo.resizeTextForBestFit = ajustarLetra;
            _msgCuerpo.resizeTextMinSize = 12;
            _msgCuerpo.resizeTextMaxSize = _msgCuerpo.fontSize;
        }

        private void VolverATarjetaSocial()
        {
            if (!_avisoServidor) return;
            _avisoServidor = false;
            MedirTarjeta(34f, false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegistrarGanchoEscena()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneLoaded += AlCargarEscena;
        }

        private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
        {
            if (!BackendConfig.HayServidor) return;
            if (escena.name == "00_Boot" || escena.name == "01_MainMenu") return;
            EnsureInstalled();
            SocialClient cliente = SocialClient.Instance;
            if (!cliente.CuentaBorradaEnSesion) cliente.Conectar();
        }

        public static AvisoSocialUI EnsureInstalled()
        {
            if (_instance != null) return _instance;
            if (RuntimeLifecycle.IsQuitting) return null;

            _instance = UnityEngine.Object.FindAnyObjectByType<AvisoSocialUI>(FindObjectsInactive.Include);
            if (_instance != null) return _instance;

            var go = new GameObject("AvisoSocialUI");
            _instance = go.AddComponent<AvisoSocialUI>();
            if (Application.isPlaying) DontDestroyOnLoad(go);
            return _instance;
        }

        public static bool DebeOcultarAviso(bool enJunta3, bool enApuesta, bool enTutorial, bool silenciados) =>
            enJunta3 || enApuesta || enTutorial || silenciados;

        public static bool EstaSuprimidoAhora() =>
            DebeOcultarAviso(
                Junta3UI.Abierta,
                ApuestaUI.Activa != null,
                TutorialManager.IsTutorialInProgress || TutorialUI.IsPanelShowing,
                Silenciados);

        public static string RecortarTexto(string texto, int maximo = 60)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";
            string limpio = texto.Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (limpio.Length <= maximo) return limpio;
            return limpio.Substring(0, Math.Max(1, maximo - 1)).TrimEnd() + "…";
        }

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
            ConstruirUI();
            SuscribirCliente();
        }

        private void OnEnable() => SuscribirCliente();

        /// <summary>Suscribe manualmente en pruebas EditMode donde Awake/OnEnable no se ejecutan.</summary>
        public void PrepararParaPruebas() => SuscribirCliente();

        private void OnDestroy()
        {
            DesuscribirCliente();
            if (_canvas != null)
            {
                if (Application.isPlaying) Destroy(_canvas.gameObject);
                else DestroyImmediate(_canvas.gameObject);
                _canvas = null;
            }
            if (_spriteRespaldo != null)
            {
                Texture2D tex = _spriteRespaldo.texture;
                if (Application.isPlaying) { Destroy(_spriteRespaldo); Destroy(tex); }
                else { DestroyImmediate(_spriteRespaldo); DestroyImmediate(tex); }
                _spriteRespaldo = null;
            }
            if (_instance == this) _instance = null;
        }

        private bool EstaSuprimido() => SupresionTemporalForzada || EstaSuprimidoAhora();

        private void Update()
        {
            ActualizarVisibilidadAvisos();
            RevisarAvisoServidor();

            if (AvisoVisible && (_avisoServidor || !EstaSuprimido()))
            {
                _msgRestante -= Time.unscaledDeltaTime;
                if (_msgRestante <= 0f) _tarjetaMensaje.SetActive(false);
            }

            if (EstaSuprimido())
            {
                return;
            }

            if (LlamadaVisible && Time.unscaledTime >= _proximoTimbre)
            {
                _proximoTimbre = Time.unscaledTime + IntervaloTimbreSegundos;
                SonarTimbre();
            }
        }

        /// <summary>
        /// Sincroniza la visibilidad de avisos y de la tarjeta de llamada entrante con la supresión actual.
        /// </summary>
        public void ActualizarVisibilidadAvisos()
        {
            if (_clienteSuscrito == null && SocialClient.ExistingInstance != null)
            {
                SuscribirCliente();
            }

            ActualizarInvitacion();

            if (EstaSuprimido())
            {
                if (AvisoVisible && (!_avisoServidor || ServidorSuprimido())) _tarjetaMensaje.SetActive(false);
                if (LlamadaVisible) _tarjetaLlamada.SetActive(false);
                return;
            }

            if (_clienteSuscrito != null)
            {
                SocialCallInfo call = _clienteSuscrito.LlamadaActual;
                if (call != null && call.State == SocialCallState.Entrante)
                {
                    bool yaRespondida = !string.IsNullOrEmpty(_llamadaDescartadaId) && _llamadaDescartadaId == call.CallId;
                    if (!LlamadaVisible && !yaRespondida)
                    {
                        MostrarTarjetaLlamada(call);
                    }
                }
                else if (LlamadaVisible)
                {
                    _tarjetaLlamada.SetActive(false);
                }
            }
        }

        private void SuscribirCliente()
        {
            SocialClient cliente = SocialClient.ExistingInstance;
            if (cliente == null || cliente == _clienteSuscrito) return;
            DesuscribirCliente();
            _clienteSuscrito = cliente;
            _clienteSuscrito.MensajeRecibido += AlRecibirMensaje;
            _clienteSuscrito.LlamadaCambio += AlCambiarLlamada;
            _clienteSuscrito.Fallo += AlRecibirFallo;
        }

        private void DesuscribirCliente()
        {
            if (_clienteSuscrito == null) return;
            _clienteSuscrito.MensajeRecibido -= AlRecibirMensaje;
            _clienteSuscrito.LlamadaCambio -= AlCambiarLlamada;
            _clienteSuscrito.Fallo -= AlRecibirFallo;
            _clienteSuscrito = null;
        }

        private void AlRecibirFallo(string mensaje)
        {
            if (mensaje != LlamadaVoz.MensajeSinMicrofono) return;
            if (EstaSuprimido()) return;
            bool telefonoAbierto = PhoneUIController.Instance != null && PhoneUIController.Instance.IsOpenForTests;
            if (telefonoAbierto) return;

            if (_tarjetaMensaje == null) ConstruirUI();
            VolverATarjetaSocial();
            UltimoUsuarioAviso = 0;
            if (_msgNombre != null) _msgNombre.text = "Llamada de voz";
            if (_msgCuerpo != null) _msgCuerpo.text = mensaje;
            _msgRestante = DuracionAvisoSegundos;
            _tarjetaMensaje.SetActive(true);
            PosicionarBajoAreaSegura(_tarjetaMensaje.GetComponent<RectTransform>(), 16f);
        }

        private void AlRecibirMensaje(SocialMessage msg, string remitente)
        {
            if (msg == null) return;
            SocialClient cliente = SocialClient.ExistingInstance;
            if (cliente != null && cliente.MiPerfil != null && msg.@from == cliente.MiPerfil.user_id) return;

            bool mirandoEsteChat = cliente != null &&
                cliente.ConversacionAbiertaUserId == msg.@from &&
                PhoneUIController.Instance != null &&
                PhoneUIController.Instance.IsOpenForTests;
            if (mirandoEsteChat) return;

            RecibirAvisoMensaje(msg, remitente, false);
        }

        /// <summary>
        /// Muestra el aviso superior de mensaje o lo deja guardado como no leído si está suprimido.
        /// Devuelve true si se mostró en pantalla; false si se guardó sin interrumpir.
        /// </summary>
        public bool RecibirAvisoMensaje(SocialMessage msg, string remitente, bool forzarOculto = false)
        {
            if (msg == null) return false;
            UltimoUsuarioAviso = msg.@from;
            _ultimoRemitente = string.IsNullOrWhiteSpace(remitente) ? "Chef amigo" : remitente;

            if (forzarOculto || EstaSuprimido())
            {
                AvisosGuardadosComoNoLeidos++;
                if (_tarjetaMensaje != null) _tarjetaMensaje.SetActive(false);
                return false;
            }

            if (_tarjetaMensaje == null) ConstruirUI();
            VolverATarjetaSocial();
            if (_msgNombre != null) _msgNombre.text = RecortarTexto(_ultimoRemitente, 26);
            if (_msgCuerpo != null) _msgCuerpo.text = RecortarTexto(msg.text, 64);
            _msgRestante = DuracionAvisoSegundos;
            _tarjetaMensaje.SetActive(true);
            PosicionarBajoAreaSegura(_tarjetaMensaje.GetComponent<RectTransform>(), 16f);
            return true;
        }

        public void LimpiarEstadoPruebas()
        {
            AvisosGuardadosComoNoLeidos = 0;
            UltimoUsuarioAviso = 0;
            _msgRestante = 0f;
            _llamadaDescartadaId = "";
            SupresionTemporalForzada = false;
            _pendienteServidor = "";
            _textosMostrados.Clear();
            VolverATarjetaSocial();
            if (_tarjetaMensaje != null) _tarjetaMensaje.SetActive(false);
            if (_tarjetaLlamada != null) _tarjetaLlamada.SetActive(false);
            if (_tarjetaInvitacion != null) _tarjetaInvitacion.SetActive(false);
        }

        private void AlCambiarLlamada(SocialCallInfo info)
        {
            if (info == null) return;
            if (info.State == SocialCallState.Entrante)
            {
                if (_llamadaDescartadaId != info.CallId) _llamadaDescartadaId = "";
                if (EstaSuprimido())
                {
                    AvisosGuardadosComoNoLeidos++;
                    return;
                }
                MostrarTarjetaLlamada(info);
            }
            else
            {
                _llamadaDescartadaId = "";
                if (_tarjetaLlamada != null) _tarjetaLlamada.SetActive(false);
            }
        }

        private void MostrarTarjetaLlamada(SocialCallInfo info)
        {
            if (_tarjetaLlamada == null) ConstruirUI();
            if (_tarjetaMensaje != null) _tarjetaMensaje.SetActive(false);
            string nombre = string.IsNullOrWhiteSpace(info.PeerName) ? "Chef amigo" : RecortarTexto(info.PeerName, 26);
            if (_llamadaTitulo != null) _llamadaTitulo.text = nombre;
            if (_llamadaDetalle != null) _llamadaDetalle.text = "Te está llamando por voz";
            _tarjetaLlamada.SetActive(true);
            PosicionarBajoAreaSegura(_tarjetaLlamada.GetComponent<RectTransform>(), 16f);
            _proximoTimbre = Time.unscaledTime + IntervaloTimbreSegundos;
            SonarTimbre();
        }

        private void SonarTimbre()
        {
            if (AudioManager.MenuPaused) return;
            AudioManager am = AudioManager.ExistingInstance;
            if (am == null) return;
            if (_clipTimbre == null)
            {
                _clipTimbre = Resources.Load<AudioClip>("SFX/dish_ready");
                if (_clipTimbre == null) _clipTimbre = am.dishReadySFX;
                if (_clipTimbre == null) _clipTimbre = Resources.Load<AudioClip>("SFX/coin_clink");
                if (_clipTimbre == null) _clipTimbre = am.coinSFX;
            }
            if (_clipTimbre != null) am.PlaySFX(_clipTimbre, 0.7f);
        }

        private void AbrirConversacionDesdeAviso()
        {
            if (_tarjetaMensaje != null) _tarjetaMensaje.SetActive(false);
            if (UltimoUsuarioAviso <= 0) return;
            PhoneUIController phone = PhoneUIController.EnsureInstalled();
            if (phone != null) phone.AbrirConversacionSocial(UltimoUsuarioAviso, _ultimoRemitente);
        }

        private void ContestarDesdeTarjeta()
        {
            _llamadaDescartadaId = SocialClient.ExistingInstance != null && SocialClient.ExistingInstance.LlamadaActual != null
                ? (SocialClient.ExistingInstance.LlamadaActual.CallId ?? "")
                : "";
            if (_tarjetaLlamada != null) _tarjetaLlamada.SetActive(false);
            if (!LlamadaVoz.Instance.ContestarLlamada(out string error) && !string.IsNullOrEmpty(error))
            {
                SocialClient clienteFallo = SocialClient.ExistingInstance;
                if (clienteFallo != null) clienteFallo.NotificarFallo(error);
                if (_tarjetaMensaje != null)
                {
                    VolverATarjetaSocial();
                    UltimoUsuarioAviso = 0;
                    if (_msgNombre != null) _msgNombre.text = "Llamada de voz";
                    if (_msgCuerpo != null) _msgCuerpo.text = error;
                    _msgRestante = DuracionAvisoSegundos;
                    _tarjetaMensaje.SetActive(true);
                }
            }
        }

        private void RechazarDesdeTarjeta()
        {
            _llamadaDescartadaId = SocialClient.ExistingInstance != null && SocialClient.ExistingInstance.LlamadaActual != null
                ? (SocialClient.ExistingInstance.LlamadaActual.CallId ?? "")
                : "";
            if (_tarjetaLlamada != null) _tarjetaLlamada.SetActive(false);
            LlamadaVoz.Instance.RechazarLlamada();
        }

        // ---------- Construcción de UI (sin bloqueador de pantalla completa) ----------

        private void ConstruirUI()
        {
            if (_canvas != null) return;

            var canvasGo = new GameObject("AvisoSocial_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            if (Application.isPlaying) DontDestroyOnLoad(canvasGo);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 875; // sobre el teléfono (850), bajo ApuestaUI (895) y Junta3UI (900)

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Font fuente = UIFontHelper.GetModernFont();
            Sprite spriteTarjeta = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            if (spriteTarjeta == null) spriteTarjeta = ObtenerSpriteRespaldo();
            Sprite spriteBoton = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            if (spriteBoton == null) spriteBoton = spriteTarjeta;

            // 1. Tarjeta chica superior de mensaje (4 s)
            _tarjetaMensaje = new GameObject("AvisoMensajeCard", typeof(RectTransform));
            _tarjetaMensaje.transform.SetParent(_canvas.transform, false);
            var msgRt = _tarjetaMensaje.GetComponent<RectTransform>();
            AnclarArribaCentro(msgRt, 440f, 88f, 16f);

            Image msgBg = _tarjetaMensaje.AddComponent<Image>();
            AplicarFondo(msgBg, spriteTarjeta, FondoCrema);
            msgBg.raycastTarget = true;

            Button msgBtn = _tarjetaMensaje.AddComponent<Button>();
            msgBtn.targetGraphic = msgBg;
            msgBtn.onClick.AddListener(AbrirConversacionDesdeAviso);

            var msgLayout = _tarjetaMensaje.AddComponent<VerticalLayoutGroup>();
            msgLayout.padding = new RectOffset(18, 18, 10, 10);
            msgLayout.spacing = 4f;
            msgLayout.childAlignment = TextAnchor.MiddleLeft;
            msgLayout.childControlWidth = true;
            msgLayout.childControlHeight = true;
            msgLayout.childForceExpandWidth = true;
            msgLayout.childForceExpandHeight = false;

            _msgNombre = CrearTexto(_tarjetaMensaje.transform, "Remitente", fuente, 17, TintaOscura, true, 26f);
            _msgNombre.supportRichText = false;
            _msgCuerpo = CrearTexto(_tarjetaMensaje.transform, "Mensaje", fuente, 15, TintaSecundaria, false, 34f);
            _msgCuerpo.supportRichText = false;
            _tarjetaMensaje.SetActive(false);

            // 2. Tarjeta superior de llamada entrante
            _tarjetaLlamada = new GameObject("AvisoLlamadaCard", typeof(RectTransform));
            _tarjetaLlamada.transform.SetParent(_canvas.transform, false);
            var callRt = _tarjetaLlamada.GetComponent<RectTransform>();
            AnclarArribaCentro(callRt, 450f, 144f, 16f);

            Image callBg = _tarjetaLlamada.AddComponent<Image>();
            AplicarFondo(callBg, spriteTarjeta, FondoCrema);
            callBg.raycastTarget = true;

            var callLayout = _tarjetaLlamada.AddComponent<VerticalLayoutGroup>();
            callLayout.padding = new RectOffset(18, 18, 12, 12);
            callLayout.spacing = 8f;
            callLayout.childAlignment = TextAnchor.MiddleLeft;
            callLayout.childControlWidth = true;
            callLayout.childControlHeight = true;
            callLayout.childForceExpandWidth = true;
            callLayout.childForceExpandHeight = false;

            _llamadaTitulo = CrearTexto(_tarjetaLlamada.transform, "LlamadaNombre", fuente, 18, TintaOscura, true, 28f);
            _llamadaTitulo.supportRichText = false;
            _llamadaDetalle = CrearTexto(_tarjetaLlamada.transform, "LlamadaDetalle", fuente, 15, TintaSecundaria, false, 24f);
            _llamadaDetalle.supportRichText = false;

            var filaBotones = new GameObject("BotonesLlamada", typeof(RectTransform));
            filaBotones.transform.SetParent(_tarjetaLlamada.transform, false);
            var filaLe = filaBotones.AddComponent<LayoutElement>();
            filaLe.minHeight = filaLe.preferredHeight = 46f;
            var hlg = filaBotones.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = hlg.childForceExpandHeight = true;

            CrearBotonTarjeta(filaBotones.transform, "ContestarBtn", "CONTESTAR", VerdeContestar, spriteBoton, fuente, ContestarDesdeTarjeta);
            CrearBotonTarjeta(filaBotones.transform, "RechazarBtn", "RECHAZAR", RojoRechazar, spriteBoton, fuente, RechazarDesdeTarjeta);
            _tarjetaLlamada.SetActive(false);
        }

        private static void AnclarArribaCentro(RectTransform rt, float ancho, float alto, float margenSuperior)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(ancho, alto);
            rt.anchoredPosition = new Vector2(0f, -margenSuperior);
        }

        private void PosicionarBajoAreaSegura(RectTransform rt, float margenBase)
        {
            if (rt == null || _canvas == null) return;
            float escala = _canvas.scaleFactor > 0f ? _canvas.scaleFactor : 1f;
            float recorteArriba = Mathf.Max(0f, Screen.height - Screen.safeArea.yMax) / escala;
            rt.anchoredPosition = new Vector2(0f, -(margenBase + recorteArriba));
        }

        private static Text CrearTexto(Transform padre, string nombre, Font fuente, int tamano, Color color, bool negrita, float alto)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = alto;
            var txt = go.AddComponent<Text>();
            txt.font = fuente;
            txt.fontSize = Mathf.Max(14, tamano);
            txt.color = color;
            txt.fontStyle = negrita ? FontStyle.Bold : FontStyle.Normal;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Truncate;
            txt.raycastTarget = false;
            return txt;
        }

        private static void CrearBotonTarjeta(Transform padre, string nombre, string rotulo, Color fondo, Sprite sprite, Font fuente, Action accion)
        {
            var go = new GameObject(nombre, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            var img = go.AddComponent<Image>();
            AplicarFondo(img, sprite, fondo);
            img.raycastTarget = true;

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => accion?.Invoke());

            var lblGo = new GameObject("Label", typeof(RectTransform));
            lblGo.transform.SetParent(go.transform, false);
            var rt = lblGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var txt = lblGo.AddComponent<Text>();
            txt.font = fuente;
            txt.text = rotulo;
            txt.fontSize = 16;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
        }

        private static void AplicarFondo(Image img, Sprite sprite, Color color)
        {
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.enabled = sprite != null;
        }

        private Sprite ObtenerSpriteRespaldo()
        {
            if (_spriteRespaldo != null) return _spriteRespaldo;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                name = "AvisoSocialBgFallback",
                filterMode = FilterMode.Point
            };
            Color[] pix = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(pix);
            tex.Apply(false, true);
            _spriteRespaldo = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.one * 0.5f, 16f);
            return _spriteRespaldo;
        }
    }
}
