using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Network.Transport;
using VillaDelChef.Social;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Pantallas sociales del teléfono: Amigos, Perfil del amigo, Conversación y Bloqueados.
    /// Textos de otros jugadores siempre con supportRichText = false; contraste oscuro sobre crema y texto >= 14 pt.
    /// </summary>
    public sealed partial class PhoneUIController
    {
        private static readonly Color SocialOnlineDot = new Color(0.16f, 0.72f, 0.28f, 1f);
        private static readonly Color SocialOfflineDot = new Color(0.60f, 0.58f, 0.54f, 1f);
        private static readonly Color SocialDangerBg = new Color(0.74f, 0.22f, 0.18f, 1f);
        private static readonly Color SocialCallBg = new Color(0.16f, 0.44f, 0.68f, 1f);

        private static readonly string[] ReportReasonCodes = { "spam", "insultos", "acoso", "nombre", "otro" };
        private static readonly string[] ReportReasonLabels = { "Spam", "Insultos", "Acoso", "Nombre", "Otro" };

        private struct BorradorEnvioPendiente
        {
            public string Texto;
            public string ClientId;
        }

        private bool _socialEventosConectados;
        private bool _socialCargandoAmigos;
        private bool _socialDatosCargados;
        private bool _socialCargandoBloqueados;
        private bool _socialBloqueadosCargados;
        private bool _socialCargandoChat;
        private bool _socialFalloAmigos;
        private bool _socialFalloBloqueados;
        private bool _socialFalloChat;
        private bool _socialEnviandoMensaje;
        private bool _socialBorrandoCuenta;
        private string _socialCodigoEntrada = "";
        private long _socialAmigoActivoId;
        private string _socialAmigoRespaldoNombre = "";
        private readonly List<SocialMessage> _socialChatMensajes = new List<SocialMessage>();
        private bool _socialChatHayMas;
        private long _socialChatCargadoParaId;
        private int _socialChatCargaSeq;
        private bool _socialChatInicialOk;
        private bool _socialChatPendienteRecarga;
        private bool _socialTuvoHello;
        private bool _socialScrollAlFinal;
        private readonly Dictionary<long, string> _socialBorradoresChat = new Dictionary<long, string>();
        private readonly Dictionary<long, BorradorEnvioPendiente> _socialClientIdsPendientes = new Dictionary<long, BorradorEnvioPendiente>();
        private string _socialConfirmacionAccion = "";
        private long _socialConfirmacionObjetivoId;
        private string _socialMotivoReporte = "spam";
        private InputField _socialCodeInput;
        private InputField _socialChatInput;
        private long _socialChatInputOwnerId;
        private InputField _socialFocoPendiente;
        private int _socialFocoFase;
        private RectTransform _socialChatComposerBar;

        public IReadOnlyList<SocialMessage> MensajesConversacionSocial => _socialChatMensajes;
        public long ConversacionSocialCargadaId => _socialChatCargadoParaId;
        public string TextoInputChatActual => _socialChatInput != null ? (_socialChatInput.text ?? "") : "";

        public string ObtenerBorradorSocial(long userId) =>
            userId > 0 && _socialBorradoresChat.TryGetValue(userId, out string texto) ? texto : "";

        public void EstablecerBorradorSocial(long userId, string texto)
        {
            if (userId <= 0) return;
            string valor = texto ?? "";
            if (string.IsNullOrEmpty(valor)) _socialBorradoresChat.Remove(userId);
            else _socialBorradoresChat[userId] = valor;

            if (_socialChatInput != null && _socialChatInputOwnerId == userId && _socialChatInput.text != valor)
            {
                _socialChatInput.SetTextWithoutNotify(valor);
            }
        }

        public Task EnviarMensajeSocialAsync(long userId, string texto) => EnviarMensajeChatUIAsync(userId, texto);

        private void SuscribirEventosSociales()
        {
            if (_socialEventosConectados || !SocialClient.HayServidorDisponible) return;
            SocialClient cliente = SocialClient.Instance;
            cliente.MensajeRecibido += AlRecibirMensajeSocial;
            cliente.SolicitudRecibida += AlRecibirSolicitudSocial;
            cliente.AmistadCambio += AlCambiarAmistadSocial;
            cliente.PresenciaCambio += AlCambiarPresenciaSocial;
            cliente.LlamadaCambio += AlCambiarLlamadaSocial;
            cliente.NoLeidosCambio += AlCambiarNoLeidosSocial;
            cliente.LecturaRecibida += AlRecibirLecturaSocial;
            cliente.ConexionCambio += AlCambiarConexionSocial;
            cliente.HelloRecibido += AlRecibirHelloSocial;
            cliente.Fallo += AlRecibirFalloSocial;
            _socialEventosConectados = true;
        }

        private void DesuscribirEventosSociales()
        {
            if (!_socialEventosConectados) return;
            _socialEventosConectados = false;
            SocialClient cliente = SocialClient.ExistingInstance;
            if (cliente == null) return;
            cliente.MensajeRecibido -= AlRecibirMensajeSocial;
            cliente.SolicitudRecibida -= AlRecibirSolicitudSocial;
            cliente.AmistadCambio -= AlCambiarAmistadSocial;
            cliente.PresenciaCambio -= AlCambiarPresenciaSocial;
            cliente.LlamadaCambio -= AlCambiarLlamadaSocial;
            cliente.NoLeidosCambio -= AlCambiarNoLeidosSocial;
            cliente.LecturaRecibida -= AlRecibirLecturaSocial;
            cliente.ConexionCambio -= AlCambiarConexionSocial;
            cliente.HelloRecibido -= AlRecibirHelloSocial;
            cliente.Fallo -= AlRecibirFalloSocial;
        }

        private void LimpiarFocoConversacionSocial()
        {
            _socialChatInputOwnerId = 0;
            SocialClient cliente = SocialClient.ExistingInstance;
            if (cliente != null) cliente.ConversacionAbiertaUserId = 0;
            OcultarBarraCompositorSocial();
        }

        private void OcultarBarraCompositorSocial()
        {
            if (_socialChatComposerBar != null)
            {
                RemoveUIObject(_socialChatComposerBar.gameObject);
                _socialChatComposerBar = null;
            }
            if (contentScroll != null && contentScroll.viewport != null)
            {
                contentScroll.viewport.offsetMin = new Vector2(12f, 16f);
            }
        }

        /// <summary>Abre el teléfono directamente en la conversación con un amigo (usado por AvisoSocialUI).</summary>
        public void AbrirConversacionSocial(long userId, string nombreRespaldo = "")
        {
            if (userId <= 0) return;
            if (!string.IsNullOrWhiteSpace(nombreRespaldo)) _socialAmigoRespaldoNombre = nombreRespaldo;
            else if (_socialAmigoActivoId != userId) _socialAmigoRespaldoNombre = "";
            _socialAmigoActivoId = userId;
            OpenToView(View.Conversacion);
        }

        // =========================================================================
        // PANTALLA 1: AMIGOS (código, agregar, solicitudes, lista, silenciar avisos)
        // =========================================================================
        public void ShowAmigos()
        {
            if (screenContent == null) EnsureUIBuilt();
            bool yaEnAmigos = currentView == View.Amigos;
            bool restaurarFocoCodigo = yaEnAmigos && TieneFocoInput(_socialCodeInput);
            if (_socialCodeInput != null) _socialCodigoEntrada = _socialCodeInput.text ?? _socialCodigoEntrada;
            BeginScreen(View.Amigos, "AMIGOS");
            LimpiarFocoConversacionSocial();
            if (!yaEnAmigos || (_socialConfirmacionAccion != "delete_account" && _socialConfirmacionAccion != "block_recent")) ResetearConfirmacionSocial();

            if (!SocialClient.HayServidorDisponible)
            {
                AddInfoText("La función de amigos necesita conexión con el servidor. Mientras tanto puedes jugar sin internet con normalidad.", 96);
                CreateButton("Volver", SageLight, ShowMultijugador, 46);
                FinishExpansionsScreen();
                return;
            }

            AvisoSocialUI.EnsureInstalled();
            SuscribirEventosSociales();
            SocialClient cliente = SocialClient.Instance;
            if (!_socialBorrandoCuenta)
            {
                cliente.PermitirReconexionTrasBorrado();
                // Abrir la pantalla fuerza un intento; los repintados no.
                if (!yaEnAmigos && !cliente.EstaConectado && !cliente.EstaConectando) cliente.Reintentar();
                else cliente.Conectar();
                if (!yaEnAmigos) EsperaServidor.Forzar();

                if (!_socialDatosCargados && !_socialCargandoAmigos && (!yaEnAmigos || !_socialFalloAmigos))
                {
                    _ = RefrescarAmigosAsync();
                }
            }

            RenderBarraLlamadaActiva();

            if ((!cliente.EstaConectado || _socialFalloAmigos) && !_socialCargandoAmigos)
            {
                RectTransform offCard = AddCard("SocialOfflineCard", 96, new Color(1f, 0.94f, 0.86f, 1f));
                CrearColumnaTarjeta(offCard, 22, 16, 6);
                AjustarTarjetaAlContenido(offCard, 96f);
                AddLabel(offCard, cliente.EstaConectando && !_socialFalloAmigos ? "Conectando con el servidor..." : EsperaServidor.Mensaje, 16, TextAnchor.MiddleLeft, GoldenTitle, true, 24);
                RectTransform orow = CrearFilaEnPadre(offCard, "OfflineRetryRow", 44);
                CreateSmallPillButton(orow, "REINTENTAR", () =>
                {
                    cliente.Reintentar();
                    _ = RefrescarAmigosAsync();
                }, WarmAmber, 38f);
            }

            // 1. Mi código + copiar + silenciar avisos + bloqueados
            string miCodigo = cliente.MiPerfil != null && !string.IsNullOrEmpty(cliente.MiPerfil.code)
                ? cliente.MiPerfil.code
                : (_socialCargandoAmigos ? "Cargando..." : "Sin código");
            RectTransform codeCard = AddCard("MyFriendCodeCard", 186, ScreenCreamColor);
            CrearColumnaTarjeta(codeCard, 22, 16, 6);
            AjustarTarjetaAlContenido(codeCard, 186f);
            AddLabel(codeCard, "Tu código de amigo", 15, TextAnchor.MiddleLeft, MutedText, false, 22);
            AddLabel(codeCard, miCodigo, 26, TextAnchor.MiddleLeft, EmeraldGreen, true, 36);

            RectTransform codeActions = CrearFilaEnPadre(codeCard, "CodeActionsRow", 44);
            CreateSmallPillButton(codeActions, "COPIAR", () =>
            {
                if (cliente.MiPerfil == null || string.IsNullOrEmpty(cliente.MiPerfil.code))
                {
                    SetStatus("Todavía estamos cargando tu código.");
                    return;
                }
                GUIUtility.systemCopyBuffer = cliente.MiPerfil.code;
                SetStatus("Código copiado: " + cliente.MiPerfil.code);
            }, EmeraldGreen, 40f);
            CreateSmallPillButton(codeActions, _socialBloqueadosCargados ? $"BLOQUEADOS ({cliente.Bloqueados.Count})" : "BLOQUEADOS", ShowBloqueados, WarmAmber, 40f);

            RectTransform muteRow = CrearFilaEnPadre(codeCard, "MuteNoticesRow", 42);
            bool silenciados = AvisoSocialUI.Silenciados;
            CreateSmallPillButton(muteRow, silenciados ? "Silenciar avisos: Sí" : "Silenciar avisos: No", () =>
            {
                AvisoSocialUI.Silenciados = !AvisoSocialUI.Silenciados;
                SetStatus(AvisoSocialUI.Silenciados ? "Avisos sociales silenciados." : "Avisos sociales activados.");
                ShowAmigos();
            }, silenciados ? MutedText : SageLight, 38f, silenciados);

            // 2. Agregar por código (patrón Banco: campo + fila de botones)
            RectTransform addCard = AddCard("AddFriendCard", 148, CardBgLight);
            CrearColumnaTarjeta(addCard, 22, 16, 6);
            AjustarTarjetaAlContenido(addCard, 148f);
            AddLabel(addCard, "Agregar amigo por código", 16, TextAnchor.MiddleLeft, DarkText, true, 24);

            RectTransform inputHolder = NewUIObject("CodeInputHolder", addCard).GetComponent<RectTransform>();
            LayoutElement ihLe = inputHolder.gameObject.AddComponent<LayoutElement>();
            ihLe.minHeight = ihLe.preferredHeight = 46f;
            InputField codeInput = AddInputField(inputHolder, "Escribe el código de 8 signos");
            ConfigurarCampoTextoSocial(codeInput, 17, 15);
            codeInput.characterLimit = 12;
            if (!string.IsNullOrEmpty(_socialCodigoEntrada)) codeInput.text = _socialCodigoEntrada;
            codeInput.onValueChanged.AddListener(v => _socialCodigoEntrada = v ?? "");
            _socialCodeInput = codeInput;
            if (restaurarFocoCodigo) ProgramarRestauracionFoco(codeInput);

            RectTransform addBtnRow = CrearFilaEnPadre(addCard, "AddFriendBtnRow", 44);
            CreateSmallPillButton(addBtnRow, "AGREGAR", () => _ = EnviarSolicitudDesdeUIAsync(codeInput.text), EmeraldGreen, 40f);
            CreateSmallPillButton(addBtnRow, "ACTUALIZAR", () => { EsperaServidor.Forzar(); _ = RefrescarAmigosAsync(); }, SageLight, 40f);

            // 3. Solicitudes recibidas
            if (cliente.SolicitudesEntrantes.Count > 0)
            {
                AddLabel(AddCard("IncomingHeader", 36, Color.clear), $"Solicitudes recibidas ({cliente.SolicitudesEntrantes.Count})", 16, TextAnchor.MiddleLeft, GoldenTitle, true, 32);
                foreach (SocialFriendRequest req in cliente.SolicitudesEntrantes.ToList())
                {
                    ConstruirTarjetaSolicitudEntrante(req);
                }
            }

            // 4. Solicitudes enviadas pendientes
            if (cliente.SolicitudesSalientes.Count > 0)
            {
                AddLabel(AddCard("OutgoingHeader", 34, Color.clear), $"Solicitudes enviadas ({cliente.SolicitudesSalientes.Count})", 15, TextAnchor.MiddleLeft, MutedText, true, 30);
                foreach (SocialFriendRequest req in cliente.SolicitudesSalientes.ToList())
                {
                    ConstruirTarjetaSolicitudSaliente(req);
                }
            }

            // 5. Lista de amigos
            AddLabel(AddCard("FriendsListHeader", 36, Color.clear), $"Tus amigos ({cliente.Amigos.Count})", 16, TextAnchor.MiddleLeft, DarkText, true, 32);
            if (_socialCargandoAmigos && cliente.Amigos.Count == 0)
            {
                AddInfoText("Cargando tu lista de amigos...", 64);
            }
            else if (cliente.Amigos.Count == 0)
            {
                AddInfoText(cliente.EstaConectado
                    ? "Todavía no tienes amigos agregados. Comparte tu código o agrega a otro chef arriba."
                    : "Sin conexión para cargar tu lista de amigos. Pulsa Reintentar cuando vuelva internet.", 88);
            }
            else
            {
                var ordenados = cliente.Amigos
                    .OrderByDescending(a => a.online)
                    .ThenByDescending(a => a.unread)
                    .ThenBy(a => a.name, StringComparer.CurrentCultureIgnoreCase)
                    .ToList();
                foreach (SocialProfile amigo in ordenados)
                {
                    ConstruirTarjetaAmigo(amigo);
                }
                AddInfoText("Toca un amigo para ELIMINAR AMIGO o BLOQUEAR.", 40);
            }

            ConstruirRecientesSociales(cliente);

            // 6. Borrar mi cuenta del servidor (doble pulsación, sin tocar la partida de este equipo)
            RectTransform deleteCard = AddCard("DeleteAccountCard", 160, new Color(1f, 0.94f, 0.93f, 1f));
            CrearColumnaTarjeta(deleteCard, 22, 16, 6);
            AjustarTarjetaAlContenido(deleteCard, 160f);
            AddLabel(deleteCard, "Cuenta en línea", 16, TextAnchor.MiddleLeft, SocialDangerBg, true, 24);
            Text deleteDesc = AddLabel(deleteCard,
                "Borra tu perfil, amigos, mensajes y lo guardado en el servidor. La partida de este equipo no se toca.",
                14, TextAnchor.UpperLeft, DarkText, false, 52);
            deleteDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
            deleteDesc.verticalOverflow = VerticalWrapMode.Overflow;

            bool confDelete = _socialConfirmacionObjetivoId == -1 && _socialConfirmacionAccion == "delete_account";
            RectTransform deleteBtnRow = CrearFilaEnPadre(deleteCard, "DeleteAccountBtnRow", 46);
            string deleteCaption = _socialBorrandoCuenta
                ? "BORRANDO CUENTA..."
                : (confDelete ? "¿Seguro? Pulsa otra vez: BORRAR MI CUENTA" : "BORRAR MI CUENTA");
            CreateSmallPillButton(deleteBtnRow, deleteCaption, () =>
            {
                if (_socialBorrandoCuenta) return;
                if (!confDelete)
                {
                    ArmarConfirmacionSocial(-1, "delete_account", "Pulsa otra vez para borrar tu cuenta del servidor.");
                    ShowAmigos();
                    return;
                }
                ResetearConfirmacionSocial();
                _ = BorrarCuentaUIAsync();
            }, SocialDangerBg, 42f);

            FinishExpansionsScreen();
        }

        private void ConstruirTarjetaSolicitudEntrante(SocialFriendRequest req)
        {
            if (req == null) return;
            RectTransform card = AddCard("IncomingReq_" + req.id, 112, ScreenCreamColor);
            CrearColumnaTarjeta(card, 22, 16, 6);
            AjustarTarjetaAlContenido(card, 112f);

            RectTransform top = CrearFilaEnPadre(card, "ReqTop", 42);
            top.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            CrearAvatarSocial(top, req.character_id, 38f);
            Text nameTxt = AddUserLabel(top, string.IsNullOrWhiteSpace(req.name) ? "Chef" : req.name, 16, TextAnchor.MiddleLeft, DarkText, true, 34);
            ObtenerOLayoutElement(nameTxt.gameObject).flexibleWidth = 1f;

            RectTransform btns = CrearFilaEnPadre(card, "ReqBtns", 44);
            long reqId = req.id;
            CreateSmallPillButton(btns, "ACEPTAR", () => _ = AceptarSolicitudUIAsync(reqId), EmeraldGreen, 38f);
            CreateSmallPillButton(btns, "RECHAZAR", () => _ = RechazarSolicitudUIAsync(reqId), SocialDangerBg, 38f);
        }

        private void ConstruirTarjetaSolicitudSaliente(SocialFriendRequest req)
        {
            if (req == null) return;
            RectTransform card = AddCard("OutgoingReq_" + req.id, 64, CardBgLight);
            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = 8;
            hlg.padding = new RectOffset(14, 14, 10, 10);
            AjustarTarjetaAlContenido(card, 64f);

            Text nameTxt = AddUserLabel(card, string.IsNullOrWhiteSpace(req.name) ? "Chef" : req.name, 15, TextAnchor.MiddleLeft, DarkText, false, 36);
            ObtenerOLayoutElement(nameTxt.gameObject).flexibleWidth = 1f;

            long reqId = req.id;
            CreateSmallPillButton(card, "CANCELAR", () => _ = RechazarSolicitudUIAsync(reqId), WarmAmber, 38f);
        }

        private void ConstruirTarjetaAmigo(SocialProfile amigo)
        {
            if (amigo == null) return;
            RectTransform card = AddCard("FriendRow_" + amigo.user_id, 96, CardBgLight);
            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = 10;
            hlg.padding = new RectOffset(14, 14, 10, 10);
            AjustarTarjetaAlContenido(card, 96f);

            CrearAvatarConEstado(card, amigo.character_id, amigo.online, 50f);

            RectTransform col = NewUIObject("FriendMeta", card).GetComponent<RectTransform>();
            LayoutElement colLe = col.gameObject.AddComponent<LayoutElement>();
            colLe.flexibleWidth = 1f;
            colLe.minHeight = 72f;
            VerticalLayoutGroup cvlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            cvlg.childAlignment = TextAnchor.MiddleLeft;
            cvlg.childControlWidth = cvlg.childControlHeight = true;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;
            cvlg.spacing = 2;

            string nombre = string.IsNullOrWhiteSpace(amigo.name) ? "Chef" : amigo.name;
            AddUserLabel(col, nombre, 17, TextAnchor.MiddleLeft, DarkText, true, 24);
            AddLabel(col, $"Nivel {Mathf.Max(1, amigo.level)} · {(amigo.online ? "En línea" : "Desconectado")}", 14, TextAnchor.MiddleLeft,
                amigo.online ? EmeraldGreen : MutedText, false, 20);
            string ultimo = amigo.HasLastMessage ? AvisoSocialUI.RecortarTexto(amigo.last_message.text, 34) : "Sin mensajes aún";
            AddUserLabel(col, ultimo, 14, TextAnchor.MiddleLeft, MutedText, false, 22);

            if (amigo.unread > 0)
            {
                RectTransform badge = NewUIObject("UnreadBadge", card).GetComponent<RectTransform>();
                LayoutElement bLe = badge.gameObject.AddComponent<LayoutElement>();
                bLe.minWidth = bLe.preferredWidth = 30f;
                bLe.minHeight = bLe.preferredHeight = 30f;
                Image bImg = badge.gameObject.AddComponent<Image>();
                PaintSurface(bImg, new Color(0.88f, 0.20f, 0.18f, 1f), 15f);
                bImg.raycastTarget = false;
                Text bTxt = AddFullText(badge, amigo.unread > 99 ? "99" : amigo.unread.ToString(), 14, TextAnchor.MiddleCenter, Color.white, true);
                bTxt.raycastTarget = false;
            }

            long friendId = amigo.user_id;
            CreateSmallPillButton(card, "CHAT", () => ShowConversacion(friendId), EmeraldGreen, 40f);

            Button openProfile = card.gameObject.AddComponent<Button>();
            openProfile.targetGraphic = card.GetComponent<Image>();
            ApplyButtonColors(openProfile);
            openProfile.onClick.AddListener(() => ShowAmigoPerfil(friendId));
        }

        private void ConstruirRecientesSociales(SocialClient cliente)
        {
            if (cliente.Recientes.Count == 0) return;
            AddLabel(AddCard("RecentHeader", 36, Color.clear), "RECIENTES", 16, TextAnchor.MiddleLeft, DarkText, true, 32);
            foreach (SocialRecent reciente in cliente.Recientes.ToList())
            {
                long id = reciente.user_id;
                string relacion = cliente.RelacionCon(id);
                RectTransform card = AddCard("Recent_" + id, 112, CardBgLight);
                CrearColumnaTarjeta(card, 22, 16, 6);
                AjustarTarjetaAlContenido(card, 112f);
                string estado = relacion == "amigos" ? " · Ya son amigos" : relacion == "pendiente_enviada" ? " · Solicitud enviada" : "";
                AddUserLabel(card, (string.IsNullOrWhiteSpace(reciente.name) ? "Chef" : reciente.name) + estado, 16, TextAnchor.MiddleLeft, DarkText, true, 26);
                bool confirma = _socialConfirmacionObjetivoId == id && _socialConfirmacionAccion == "block_recent";
                if (confirma) AddLabel(card, DialogoSocial.TextoBloquear, 14, TextAnchor.MiddleLeft, SocialDangerBg, true, 40);
                RectTransform fila = CrearFilaEnPadre(card, "RecentBtns", 44);
                if (relacion == "ninguna" || relacion == "pendiente_recibida")
                    CreateSmallPillButton(fila, relacion == "ninguna" ? "AGREGAR" : "ACEPTAR", () => _ = AgregarRecienteUIAsync(id), EmeraldGreen, 40f);
                CreateSmallPillButton(fila, confirma ? "¿Seguro? BLOQUEAR" : "BLOQUEAR", () =>
                {
                    if (!confirma)
                    {
                        ArmarConfirmacionSocial(id, "block_recent", "Pulsa otra vez para bloquear.");
                        ShowAmigos();
                        return;
                    }
                    ResetearConfirmacionSocial();
                    _ = BloquearUsuarioUIAsync(id);
                }, SocialDangerBg, 40f);
            }
        }

        private async Task AgregarRecienteUIAsync(long userId)
        {
            var res = await SocialClient.Instance.AgregarPorIdAsync(userId);
            if (this == null) return;
            SetStatus(!res.Ok ? res.ErrorDetail : res.Data != null && res.Data.EsAmigoDirecto ? "¡Ahora son amigos!" : "Solicitud enviada.");
            if (opened && currentView == View.Amigos) ShowAmigos();
        }

        // =========================================================================
        // PANTALLA 2: PERFIL DEL AMIGO (nivel, record, escribir, llamar, acciones x2)
        // =========================================================================
        public void ShowAmigoPerfil(long userId)
        {
            if (screenContent == null) EnsureUIBuilt();
            _socialAmigoActivoId = userId;
            if (_socialConfirmacionObjetivoId != userId) ResetearConfirmacionSocial();
            BeginScreen(View.AmigoPerfil, "PERFIL DE AMIGO");
            LimpiarFocoConversacionSocial();

            SocialClient cliente = SocialClient.ExistingInstance;
            SocialProfile amigo = cliente != null ? cliente.Amigos.Find(a => a.user_id == userId) : null;
            if (amigo == null)
            {
                AddInfoText("Este chef ya no aparece en tu lista de amigos.", 72);
                CreateButton("Volver a Amigos", SageLight, ShowAmigos, 46);
                FinishExpansionsScreen();
                return;
            }

            RenderBarraLlamadaActiva();

            // Tarjeta principal del amigo
            RectTransform hero = AddCard("FriendProfileHero", 128, ScreenCreamColor);
            HorizontalLayoutGroup hlg = hero.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = 14;
            hlg.padding = new RectOffset(14, 14, 10, 10);
            AjustarTarjetaAlContenido(hero, 128f);

            CrearAvatarConEstado(hero, amigo.character_id, amigo.online, 74f);

            RectTransform infoCol = NewUIObject("ProfileCol", hero).GetComponent<RectTransform>();
            infoCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup ivlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
            ivlg.childAlignment = TextAnchor.MiddleLeft;
            ivlg.childControlWidth = ivlg.childControlHeight = true;
            ivlg.childForceExpandWidth = true;
            ivlg.childForceExpandHeight = false;
            ivlg.spacing = 4;

            string nombre = string.IsNullOrWhiteSpace(amigo.name) ? "Chef" : amigo.name;
            AddUserLabel(infoCol, nombre, 20, TextAnchor.MiddleLeft, DarkText, true, 28);
            AddLabel(infoCol, $"Nivel {Mathf.Max(1, amigo.level)} · {(amigo.online ? "En línea" : "Desconectado")}", 15, TextAnchor.MiddleLeft,
                amigo.online ? EmeraldGreen : MutedText, false, 22);
            AddLabel(infoCol, $"Ganadas: {amigo.wins}  ·  Perdidas: {amigo.losses}", 15, TextAnchor.MiddleLeft, GoldenTitle, true, 24);

            // Acciones principales: ESCRIBIR y LLAMAR
            RectTransform mainRow = CrearFilaSocial("FriendMainActions", 52);
            CreateSmallPillButton(mainRow, "ESCRIBIR", () => ShowConversacion(userId), EmeraldGreen, 48f);

            bool enLlamadaConEste = cliente.LlamadaActual.PeerUserId == userId &&
                (cliente.LlamadaActual.State == SocialCallState.Llamando || cliente.LlamadaActual.State == SocialCallState.Activa);
            CreateSmallPillButton(mainRow, enLlamadaConEste ? "COLGAR" : "LLAMAR", () =>
            {
                if (enLlamadaConEste)
                {
                    LlamadaVoz.Instance.Colgar();
                    SetStatus("Llamada finalizada.");
                    ShowAmigoPerfil(userId);
                    return;
                }
                if (!LlamadaVoz.Instance.IniciarLlamada(userId, nombre, amigo.character_id, out string err))
                {
                    SetStatus(err);
                }
                else
                {
                    SetStatus("Llamando a " + nombre + "...");
                    ShowAmigoPerfil(userId);
                }
            }, enLlamadaConEste ? SocialDangerBg : SocialCallBg, 48f);

            // Segunda pulsación para confirmar: DEJAR DE SEGUIR y BLOQUEAR
            bool confUnfollow = _socialConfirmacionObjetivoId == userId && _socialConfirmacionAccion == "unfollow";
            if (confUnfollow) AddInfoText(DialogoSocial.TextoEliminar, 48);
            CreateButton(confUnfollow ? "¿Seguro? Pulsa otra vez: ELIMINAR AMIGO" : "ELIMINAR AMIGO",
                confUnfollow ? SocialDangerBg : WarmAmber, () =>
                {
                    if (!confUnfollow)
                    {
                        ArmarConfirmacionSocial(userId, "unfollow", "Pulsa otra vez para eliminar a " + nombre + ".");
                        ShowAmigoPerfil(userId);
                        return;
                    }
                    ResetearConfirmacionSocial();
                    _ = EliminarAmigoUIAsync(userId);
                }, 48);

            bool confBlock = _socialConfirmacionObjetivoId == userId && _socialConfirmacionAccion == "block";
            if (confBlock) AddInfoText(DialogoSocial.TextoBloquear, 48);
            CreateButton(confBlock ? "¿Seguro? Pulsa otra vez: BLOQUEAR" : "BLOQUEAR",
                SocialDangerBg, () =>
                {
                    if (!confBlock)
                    {
                        ArmarConfirmacionSocial(userId, "block", "Pulsa otra vez para bloquear a " + nombre + ".");
                        ShowAmigoPerfil(userId);
                        return;
                    }
                    ResetearConfirmacionSocial();
                    _ = BloquearUsuarioUIAsync(userId);
                }, 48);

            // Motivo de reporte + REPORTAR con doble pulsación
            RectTransform repCard = AddCard("ReportCard", 188, CardBgLight);
            CrearColumnaTarjeta(repCard, 22, 16, 6);
            AjustarTarjetaAlContenido(repCard, 188f);
            AddLabel(repCard, "Reportar conducta", 15, TextAnchor.MiddleLeft, DarkText, true, 22);

            RectTransform rRow1 = CrearFilaEnPadre(repCard, "ReportRow1", 40);
            for (int i = 0; i < 3; i++)
            {
                string code = ReportReasonCodes[i];
                CreateSmallPillButton(rRow1, ReportReasonLabels[i], () =>
                {
                    _socialMotivoReporte = code;
                    ShowAmigoPerfil(userId);
                }, _socialMotivoReporte == code ? EmeraldGreen : SageLight, 36f, _socialMotivoReporte == code);
            }
            RectTransform rRow2 = CrearFilaEnPadre(repCard, "ReportRow2", 40);
            for (int i = 3; i < ReportReasonCodes.Length; i++)
            {
                string code = ReportReasonCodes[i];
                CreateSmallPillButton(rRow2, ReportReasonLabels[i], () =>
                {
                    _socialMotivoReporte = code;
                    ShowAmigoPerfil(userId);
                }, _socialMotivoReporte == code ? EmeraldGreen : SageLight, 36f, _socialMotivoReporte == code);
            }

            bool confReport = _socialConfirmacionObjetivoId == userId && _socialConfirmacionAccion == "report";
            RectTransform rBtnRow = CrearFilaEnPadre(repCard, "ReportConfirmRow", 44);
            CreateSmallPillButton(rBtnRow, confReport ? "¿Confirmar? REPORTAR" : "REPORTAR", () =>
            {
                if (!confReport)
                {
                    ArmarConfirmacionSocial(userId, "report", "Pulsa otra vez para enviar el reporte.");
                    ShowAmigoPerfil(userId);
                    return;
                }
                ResetearConfirmacionSocial();
                _ = ReportarUsuarioUIAsync(userId, _socialMotivoReporte);
            }, SocialDangerBg, 40f);

            FinishExpansionsScreen();
        }

        // =========================================================================
        // PANTALLA 3: CONVERSACIÓN (burbujas, 500 chars, enviar, anteriores, leídos)
        // =========================================================================
        public void ShowConversacion(long userId)
        {
            if (screenContent == null) EnsureUIBuilt();
            bool mismoAmigoEnInput = currentView == View.Conversacion && _socialChatInput != null && _socialChatInputOwnerId == userId;
            bool restaurarFocoChat = mismoAmigoEnInput && TieneFocoInput(_socialChatInput);
            if (_socialChatInput != null && _socialChatInputOwnerId > 0)
            {
                EstablecerBorradorSocial(_socialChatInputOwnerId, _socialChatInput.text ?? "");
            }
            long conversacionPrevia = SocialClient.ExistingInstance != null ? SocialClient.ExistingInstance.ConversacionAbiertaUserId : 0;
            if (currentView != View.Conversacion || _socialAmigoActivoId != userId)
            {
                _socialFalloChat = false;
                EsperaServidor.Forzar();
            }
            if (_socialAmigoActivoId != userId) _socialAmigoRespaldoNombre = "";
            _socialAmigoActivoId = userId;
            BeginScreen(View.Conversacion, "CONVERSACIÓN");
            _socialChatInputOwnerId = 0;

            if (!SocialClient.HayServidorDisponible)
            {
                AddInfoText("No hay servidor disponible para abrir conversaciones.", 72);
                FinishExpansionsScreen();
                return;
            }

            SuscribirEventosSociales();
            SocialClient cliente = SocialClient.Instance;
            cliente.Conectar();
            cliente.ConversacionAbiertaUserId = userId;

            SocialProfile amigo = cliente.Amigos.Find(a => a.user_id == userId);
            string nombre = amigo != null && !string.IsNullOrWhiteSpace(amigo.name)
                ? amigo.name
                : (!string.IsNullOrWhiteSpace(_socialAmigoRespaldoNombre) ? _socialAmigoRespaldoNombre : "Chef amigo");
            string charId = amigo != null ? amigo.character_id : "";
            bool enLinea = amigo != null && amigo.online;

            bool cambioDeAmigo = _socialChatCargadoParaId != userId;
            if (cambioDeAmigo)
            {
                _socialChatMensajes.Clear();
                _socialChatHayMas = false;
                _socialChatCargadoParaId = userId;
                _socialChatInicialOk = false;
                _socialChatPendienteRecarga = false;
                _socialCargandoChat = false;
                _socialChatCargaSeq++;
                _socialScrollAlFinal = true;
                _ = CargarPaginaMensajesAsync(userId, 0, _socialChatCargaSeq);
            }
            else if (!_socialCargandoChat && !_socialFalloChat && (_socialChatPendienteRecarga || (!_socialChatInicialOk && _socialChatMensajes.Count == 0)))
            {
                _socialChatPendienteRecarga = false;
                _socialChatCargaSeq++;
                if (!_socialChatInicialOk) _socialScrollAlFinal = true;
                _ = CargarPaginaMensajesAsync(userId, 0, _socialChatCargaSeq);
            }
            else
            {
                MarcarEntrantesComoLeidosSiCorresponde(userId);
            }

            bool abriendoConversacion = resetScreenScroll || cambioDeAmigo || conversacionPrevia != userId;
            if (abriendoConversacion || _socialScrollAlFinal)
            {
                resetScreenScroll = false;
                scrollScreenToBottom = true;
                _socialScrollAlFinal = false;
            }

            RenderBarraLlamadaActiva();

            // Cabecera del amigo
            RectTransform header = AddCard("SocialChatHeader", 76, ScreenCreamColor);
            HorizontalLayoutGroup hhlg = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            hhlg.childAlignment = TextAnchor.MiddleLeft;
            hhlg.childControlWidth = hhlg.childControlHeight = true;
            hhlg.childForceExpandWidth = false;
            hhlg.childForceExpandHeight = false;
            hhlg.spacing = 10;
            hhlg.padding = new RectOffset(14, 14, 10, 10);
            AjustarTarjetaAlContenido(header, 76f);

            CrearAvatarConEstado(header, charId, enLinea, 48f);
            RectTransform hCol = NewUIObject("ChatHeaderMeta", header).GetComponent<RectTransform>();
            hCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup hvlg = hCol.gameObject.AddComponent<VerticalLayoutGroup>();
            hvlg.childControlWidth = hvlg.childControlHeight = true;
            hvlg.childForceExpandWidth = true;
            hvlg.childForceExpandHeight = false;
            AddUserLabel(hCol, nombre, 17, TextAnchor.MiddleLeft, DarkText, true, 24);
            AddLabel(hCol, enLinea ? "En línea" : "Desconectado", 14, TextAnchor.MiddleLeft, enLinea ? EmeraldGreen : MutedText, false, 20);

            CreateSmallPillButton(header, "PERFIL", () => ShowAmigoPerfil(userId), SageLight, 38f);

            if (!cliente.EstaConectado && !_socialCargandoChat)
            {
                AddInfoText("Sin conexión con el servidor. Tus mensajes se podrán enviar al reconectar.", 64);
            }

            // Cargar anteriores
            if (_socialChatHayMas && _socialChatMensajes.Count > 0)
            {
                long masAntiguo = _socialChatMensajes[0].id;
                CreateButton(_socialCargandoChat ? "Cargando anteriores..." : "Cargar mensajes anteriores", SageLight, () =>
                {
                    if (!_socialCargandoChat)
                    {
                        _socialChatCargaSeq++;
                        _ = CargarPaginaMensajesAsync(userId, masAntiguo, _socialChatCargaSeq);
                    }
                }, 44);
            }

            // Burbujas
            if (_socialCargandoChat && _socialChatMensajes.Count == 0)
            {
                AddInfoText("Cargando mensajes...", 60);
            }
            else if (_socialChatMensajes.Count == 0 && _socialFalloChat)
            {
                AddInfoText(EsperaServidor.Mensaje, 60);
                CreateButton("REINTENTAR", WarmAmber, () =>
                {
                    cliente.Reintentar();
                    _socialFalloChat = false;
                    ShowConversacion(userId);
                }, 44);
            }
            else if (_socialChatMensajes.Count == 0)
            {
                AddInfoText("Todavía no hay mensajes. ¡Envía el primero!", 64);
            }
            else
            {
                long miId = cliente.MiPerfil != null ? cliente.MiPerfil.user_id : 0;
                for (int i = 0; i < _socialChatMensajes.Count; i++)
                {
                    SocialMessage msg = _socialChatMensajes[i];
                    bool esMio = miId > 0 ? msg.@from == miId : msg.to == userId;
                    CrearBurbujaSocial(msg, esMio);
                }
            }

            // Campo de texto (máximo 500) y botón ENVIAR fijos abajo de la pantalla
            OcultarBarraCompositorSocial();
            RectTransform composer = null;
            RectTransform screenArea = contentScroll != null && contentScroll.viewport != null
                ? contentScroll.viewport.parent as RectTransform
                : null;
            if (screenArea != null)
            {
                const float composerHeight = 68f;
                _socialChatComposerBar = NewUIObject("SocialComposer", screenArea).GetComponent<RectTransform>();
                _socialChatComposerBar.anchorMin = new Vector2(0f, 0f);
                _socialChatComposerBar.anchorMax = new Vector2(1f, 0f);
                _socialChatComposerBar.pivot = new Vector2(0.5f, 0f);
                _socialChatComposerBar.anchoredPosition = new Vector2(0f, 12f);
                _socialChatComposerBar.sizeDelta = new Vector2(-24f, composerHeight);
                Image cImg = _socialChatComposerBar.gameObject.AddComponent<Image>();
                ApplySprite(cImg, cardSprite, CardBgLight);
                AfinarMarcoSocial(cImg);
                Transform toastTf = screenArea.Find("StatusToast");
                if (toastTf != null)
                {
                    _socialChatComposerBar.SetSiblingIndex(toastTf.GetSiblingIndex());
                }
                contentScroll.viewport.offsetMin = new Vector2(12f, 12f + composerHeight + 8f);
                composer = _socialChatComposerBar;
            }
            else
            {
                composer = AddCard("SocialComposer", 68, CardBgLight);
            }

            HorizontalLayoutGroup chlg = composer.gameObject.AddComponent<HorizontalLayoutGroup>();
            chlg.childAlignment = TextAnchor.MiddleLeft;
            chlg.childControlWidth = chlg.childControlHeight = true;
            chlg.childForceExpandWidth = false;
            chlg.childForceExpandHeight = false;
            chlg.spacing = 8f;
            chlg.padding = new RectOffset(14, 14, 10, 10);

            RectTransform inputWrap = NewUIObject("ChatInputWrap", composer).GetComponent<RectTransform>();
            LayoutElement iwLe = inputWrap.gameObject.AddComponent<LayoutElement>();
            iwLe.flexibleWidth = 1f;
            iwLe.minHeight = iwLe.preferredHeight = 46f;
            InputField input = AddInputField(inputWrap, "Escribe un mensaje (máx. 500)...");
            ConfigurarCampoTextoSocial(input, 15, 14);
            input.characterLimit = 500;
            string borrador = ObtenerBorradorSocial(userId);
            if (!string.IsNullOrEmpty(borrador)) input.text = borrador;
            long capturedUserId = userId;
            input.onValueChanged.AddListener(v => EstablecerBorradorSocial(capturedUserId, v ?? ""));
            input.onSubmit.AddListener(val =>
            {
                if (!string.IsNullOrWhiteSpace(val) && !_socialEnviandoMensaje)
                {
                    _ = EnviarMensajeChatUIAsync(capturedUserId, val);
                }
            });
            _socialChatInput = input;
            _socialChatInputOwnerId = userId;
            if (restaurarFocoChat) ProgramarRestauracionFoco(input);

            RectTransform sendWrap = NewUIObject("ChatSendWrap", composer).GetComponent<RectTransform>();
            LayoutElement swLe = sendWrap.gameObject.AddComponent<LayoutElement>();
            swLe.minWidth = swLe.preferredWidth = 104f;
            swLe.flexibleWidth = 0f;
            swLe.minHeight = swLe.preferredHeight = 44f;
            HorizontalLayoutGroup swHlg = sendWrap.gameObject.AddComponent<HorizontalLayoutGroup>();
            swHlg.childAlignment = TextAnchor.MiddleCenter;
            swHlg.childControlWidth = swHlg.childControlHeight = true;
            swHlg.childForceExpandWidth = true;
            swHlg.childForceExpandHeight = false;
            swHlg.padding = new RectOffset(2, 2, 2, 2);
            CreateSmallPillButton(sendWrap, _socialEnviandoMensaje ? "ENVIANDO..." : "ENVIAR", () =>
            {
                if (!_socialEnviandoMensaje) _ = EnviarMensajeChatUIAsync(userId, input.text);
            }, EmeraldGreen, 40f);

            FinishExpansionsScreen();
        }

        private void CrearBurbujaSocial(SocialMessage msg, bool esMio)
        {
            if (msg == null) return;
            string texto = msg.text ?? "";
            float anchoPantalla = screenContent != null && screenContent.rect.width > 40f
                ? screenContent.rect.width - 20f
                : 400f;
            float maxAnchoGlobo = Mathf.Max(140f, Mathf.Floor(anchoPantalla * 0.80f));
            float maxAnchoTexto = Mathf.Max(80f, maxAnchoGlobo - 40f);

            RectTransform row = NewUIObject("BubbleRow_" + msg.id, screenContent != null ? (Transform)screenContent : transform).GetComponent<RectTransform>();
            HorizontalLayoutGroup rowHlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            rowHlg.childAlignment = esMio ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
            rowHlg.childControlWidth = rowHlg.childControlHeight = true;
            rowHlg.childForceExpandWidth = false;
            rowHlg.childForceExpandHeight = false;

            RectTransform card = NewUIObject("SocialMsg_" + msg.id, row).GetComponent<RectTransform>();
            Image cardImg = card.gameObject.AddComponent<Image>();
            ApplySprite(cardImg, esMio ? bubbleOutSprite : bubbleInSprite, esMio ? SageLight : ScreenCreamColor);

            VerticalLayoutGroup vlg = CrearColumnaTarjeta(card, 20, 13, 2f);
            vlg.childAlignment = TextAnchor.UpperLeft;

            Text body = AddUserLabel(card, texto, 15, TextAnchor.UpperLeft, DarkText, false, 0f);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            body.verticalOverflow = VerticalWrapMode.Overflow;

            string hora = FormatearHoraMensajeSocial(msg.created_at);
            string metaTexto = esMio
                ? (string.IsNullOrEmpty(hora) ? (msg.read ? "Leído" : "Enviado") : $"{hora} · {(msg.read ? "Leído" : "Enviado")}")
                : hora;
            bool tieneMeta = !string.IsNullOrEmpty(metaTexto);

            float anchoTexto = MedirAnchoTextoUnaLinea(body, texto, maxAnchoTexto);
            Text metaLabel = null;
            if (tieneMeta)
            {
                metaLabel = CrearEtiquetaMetaBurbuja(card, metaTexto, esMio
                    ? (msg.read ? EmeraldGreen : MutedText)
                    : MutedText);
                float anchoMeta = MedirAnchoTextoUnaLinea(metaLabel, metaTexto, maxAnchoTexto);
                anchoTexto = Mathf.Clamp(Mathf.Max(anchoTexto, anchoMeta), 24f, maxAnchoTexto);
            }

            float altoTexto = MedirAltoTextoEnvuelto(body, texto, anchoTexto);
            LayoutElement bodyLe = ObtenerOLayoutElement(body.gameObject);
            bodyLe.minWidth = bodyLe.preferredWidth = anchoTexto;
            bodyLe.minHeight = bodyLe.preferredHeight = altoTexto;

            float altoMeta = 0f;
            if (metaLabel != null)
            {
                altoMeta = 16f;
                LayoutElement metaLe = ObtenerOLayoutElement(metaLabel.gameObject);
                metaLe.minWidth = metaLe.preferredWidth = anchoTexto;
                metaLe.minHeight = metaLe.preferredHeight = altoMeta;
            }

            float anchoBurbuja = anchoTexto + 40f;
            float altoBurbuja = 26f + altoTexto + (tieneMeta ? 2f + altoMeta : 0f);
            LayoutElement cardLe = ObtenerOLayoutElement(card.gameObject);
            cardLe.minWidth = cardLe.preferredWidth = anchoBurbuja;
            cardLe.minHeight = cardLe.preferredHeight = altoBurbuja;
            // El grupo interior pide estirarse; sin esto el globo ocuparía toda la fila.
            cardLe.flexibleWidth = 0f;

            LayoutElement rowLe = row.gameObject.AddComponent<LayoutElement>();
            rowLe.minHeight = rowLe.preferredHeight = altoBurbuja;
            rowLe.flexibleWidth = 1f;
        }

        // =========================================================================
        // PANTALLA 4: BLOQUEADOS
        // =========================================================================
        public void ShowBloqueados()
        {
            if (screenContent == null) EnsureUIBuilt();
            if (currentView != View.Bloqueados)
            {
                _socialFalloBloqueados = false;
                EsperaServidor.Forzar();
            }
            BeginScreen(View.Bloqueados, "BLOQUEADOS");
            LimpiarFocoConversacionSocial();

            if (!SocialClient.HayServidorDisponible)
            {
                AddInfoText("Sin servidor configurado.", 64);
                FinishExpansionsScreen();
                return;
            }

            SuscribirEventosSociales();
            SocialClient cliente = SocialClient.Instance;
            if (!_socialBloqueadosCargados && !_socialCargandoBloqueados && !_socialFalloBloqueados)
            {
                _ = CargarBloqueadosUIAsync();
            }

            if (_socialCargandoBloqueados && cliente.Bloqueados.Count == 0)
            {
                AddInfoText("Cargando bloqueados...", 60);
            }
            else if ((_socialFalloBloqueados || !cliente.EstaConectado) && cliente.Bloqueados.Count == 0)
            {
                AddInfoText(EsperaServidor.Mensaje, 64);
                CreateButton("REINTENTAR", WarmAmber, () =>
                {
                    cliente.Reintentar();
                    _ = CargarBloqueadosUIAsync();
                }, 46);
            }
            else if (cliente.Bloqueados.Count == 0)
            {
                AddInfoText("No tienes ningún chef bloqueado.", 68);
            }
            else
            {
                foreach (SocialBlockEntry entry in cliente.Bloqueados.ToList())
                {
                    if (entry == null) continue;
                    RectTransform row = AddCard("Blocked_" + entry.user_id, 68, CardBgLight);
                    HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hlg.childAlignment = TextAnchor.MiddleLeft;
                    hlg.childControlWidth = hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = false;
                    hlg.childForceExpandHeight = false;
                    hlg.spacing = 10;
                    hlg.padding = new RectOffset(22, 14, 10, 10);
                    AjustarTarjetaAlContenido(row, 68f);

                    Text nameTxt = AddUserLabel(row, string.IsNullOrWhiteSpace(entry.name) ? "Chef" : entry.name, 16, TextAnchor.MiddleLeft, DarkText, true, 36);
                    ObtenerOLayoutElement(nameTxt.gameObject).flexibleWidth = 1f;

                    long blockedId = entry.user_id;
                    CreateSmallPillButton(row, "DESBLOQUEAR", () => _ = DesbloquearUsuarioUIAsync(blockedId), WarmAmber, 40f);
                    row.GetChild(row.childCount - 1).GetComponent<LayoutElement>().minWidth = 150f;
                }
            }

            CreateButton("Volver a Amigos", SageLight, ShowAmigos, 46);
            FinishExpansionsScreen();
        }

        // ---------- Barra de llamada activa ----------

        private void RenderBarraLlamadaActiva()
        {
            SocialClient cliente = SocialClient.ExistingInstance;
            if (cliente == null) return;
            SocialCallInfo call = cliente.LlamadaActual;
            if (call == null || (call.State != SocialCallState.Llamando && call.State != SocialCallState.Activa)) return;

            bool sinMicro = LlamadaVoz.ExistingInstance != null && LlamadaVoz.ExistingInstance.SinMicrofono;
            RectTransform bar = AddCard("ActiveCallBar", sinMicro ? 132 : 108, new Color(0.86f, 0.96f, 0.89f, 1f));
            CrearColumnaTarjeta(bar, 22, 16, 6);
            AjustarTarjetaAlContenido(bar, sinMicro ? 132f : 108f);
            string nombre = string.IsNullOrWhiteSpace(call.PeerName) ? "Chef amigo" : call.PeerName;
            string estado = call.State == SocialCallState.Activa ? "En llamada con " + nombre : "Llamando a " + nombre + "...";
            AddUserLabel(bar, estado, 16, TextAnchor.MiddleLeft, EmeraldGreen, true, 26);
            if (sinMicro)
            {
                AddLabel(bar, LlamadaVoz.MensajeSinMicrofono, 14, TextAnchor.MiddleLeft, GoldenTitle, true, 22);
            }

            RectTransform btns = CrearFilaEnPadre(bar, "CallBarBtns", 44);
            bool silenciado = LlamadaVoz.ExistingInstance != null && LlamadaVoz.ExistingInstance.MicrofonoSilenciado;
            CreateSmallPillButton(btns, silenciado ? "ACTIVAR MIC" : "SILENCIAR", () =>
            {
                LlamadaVoz.Instance.AlternarSilencio();
                RefrescarVistaSocialActual();
            }, silenciado ? WarmAmber : SageLight, 40f);
            CreateSmallPillButton(btns, "COLGAR", () =>
            {
                LlamadaVoz.Instance.Colgar();
                RefrescarVistaSocialActual();
            }, SocialDangerBg, 40f);
        }

        // ---------- Operaciones asíncronas con SocialClient ----------

        private async Task RefrescarAmigosAsync()
        {
            if (_socialCargandoAmigos) return;
            _socialCargandoAmigos = true;
            SocialClient cliente = SocialClient.Instance;
            _socialFalloAmigos = false;
            var tPerfil = cliente.CargarPerfilAsync();
            var tAmigos = cliente.CargarAmigosAsync();
            var ambos = Task.WhenAll(tPerfil, tAmigos);
            if (!await EsperaServidor.EnPlazo(ambos))
            {
                // Pasó el plazo: se avisa ya, y si la respuesta llega después se muestra igual.
                _socialCargandoAmigos = false;
                _socialFalloAmigos = true;
                if (this != null && opened && currentView == View.Amigos) ShowAmigos();
            }
            await ambos;
            _socialCargandoAmigos = false;
            _socialDatosCargados = tPerfil.Result.Ok || tAmigos.Result.Ok;
            _socialFalloAmigos = !_socialDatosCargados;
            if (this == null) return;
            RefreshBadge();
            if (opened && currentView == View.Amigos) ShowAmigos();
            else if (opened && currentView == View.Inicio) ShowHome();

            // Solo con el servidor respondiendo: recientes y la cantidad de bloqueados.
            if (!_socialDatosCargados) return;
            var recientes = cliente.CargarRecientesAsync();
            var bloqueados = cliente.CargarBloqueadosAsync();
            await Task.WhenAll(recientes, bloqueados);
            if (this == null) return;
            if (bloqueados.Result.Ok) _socialBloqueadosCargados = true;
            if ((recientes.Result.Ok || bloqueados.Result.Ok) && opened && currentView == View.Amigos) ShowAmigos();
        }

        private async Task EnviarSolicitudDesdeUIAsync(string codigo)
        {
            string limpio = SocialClient.NormalizarCodigoAmigo(codigo);
            if (limpio.Length < 4)
            {
                SetStatus("Escribe un código de amigo válido.");
                return;
            }
            var res = await SocialClient.Instance.EnviarSolicitudAsync(limpio);
            if (this == null) return;
            if (!res.Ok)
            {
                SetStatus(res.ErrorDetail);
                return;
            }
            _socialCodigoEntrada = "";
            SetStatus(res.Data != null && res.Data.EsAmigoDirecto ? "¡Ahora son amigos!" : "Solicitud enviada.");
            if (opened && currentView == View.Amigos) ShowAmigos();
        }

        private async Task AceptarSolicitudUIAsync(long reqId)
        {
            var res = await SocialClient.Instance.AceptarSolicitudAsync(reqId);
            if (this == null) return;
            SetStatus(res.Ok ? "¡Solicitud aceptada!" : res.ErrorDetail);
            RefreshBadge();
            if (opened && currentView == View.Amigos) ShowAmigos();
        }

        private async Task RechazarSolicitudUIAsync(long reqId)
        {
            var res = await SocialClient.Instance.RechazarOCancelarSolicitudAsync(reqId);
            if (this == null) return;
            SetStatus(res.Ok ? "Solicitud eliminada." : res.ErrorDetail);
            RefreshBadge();
            if (opened && currentView == View.Amigos) ShowAmigos();
        }

        private async Task EliminarAmigoUIAsync(long userId)
        {
            var res = await SocialClient.Instance.EliminarAmigoAsync(userId);
            if (this == null) return;
            SetStatus(res.Ok ? "Amigo eliminado." : res.ErrorDetail);
            if (res.Ok) ShowAmigos();
        }

        private async Task BloquearUsuarioUIAsync(long userId)
        {
            var res = await SocialClient.Instance.BloquearUsuarioAsync(userId);
            if (this == null) return;
            _socialBloqueadosCargados = false;
            SetStatus(res.Ok ? "Chef bloqueado." : res.ErrorDetail);
            if (res.Ok) ShowAmigos();
        }

        private async Task ReportarUsuarioUIAsync(long userId, string reason)
        {
            var res = await SocialClient.Instance.ReportarUsuarioAsync(userId, reason);
            if (this == null) return;
            SetStatus(res.Ok ? "Reporte enviado. Gracias por avisar." : res.ErrorDetail);
            if (opened && currentView == View.AmigoPerfil) ShowAmigoPerfil(userId);
        }

        private async Task CargarBloqueadosUIAsync()
        {
            _socialCargandoBloqueados = true;
            _socialFalloBloqueados = false;
            var pedido = SocialClient.Instance.CargarBloqueadosAsync();
            if (!await EsperaServidor.EnPlazo(pedido))
            {
                _socialCargandoBloqueados = false;
                _socialFalloBloqueados = true;
                if (this != null && opened && currentView == View.Bloqueados) ShowBloqueados();
            }
            var res = await pedido;
            _socialCargandoBloqueados = false;
            _socialFalloBloqueados = !res.Ok;
            _socialBloqueadosCargados = res.Ok;
            if (this == null) return;
            if (opened && currentView == View.Bloqueados) ShowBloqueados();
        }

        private async Task DesbloquearUsuarioUIAsync(long userId)
        {
            var res = await SocialClient.Instance.DesbloquearUsuarioAsync(userId);
            if (this == null) return;
            SetStatus(res.Ok ? "Chef desbloqueado." : res.ErrorDetail);
            if (opened && currentView == View.Bloqueados) ShowBloqueados();
        }

        private async Task CargarPaginaMensajesAsync(long userId, long beforeId, int cargaSeq, bool esReconexion = false)
        {
            _socialCargandoChat = true;
            _socialFalloChat = false;
            var pedido = SocialClient.Instance.CargarMensajesAsync(userId, beforeId);
            if (!await EsperaServidor.EnPlazo(pedido) && this != null &&
                cargaSeq == _socialChatCargaSeq && _socialChatCargadoParaId == userId)
            {
                _socialCargandoChat = false;
                _socialFalloChat = true;
                if (opened && currentView == View.Conversacion && _socialAmigoActivoId == userId) ShowConversacion(userId);
            }
            var res = await pedido;
            if (this == null) return;
            // Descarta respuestas atrasadas de otro amigo o de una carga superada.
            if (cargaSeq != _socialChatCargaSeq || _socialChatCargadoParaId != userId) return;
            _socialCargandoChat = false;
            _socialFalloChat = !res.Ok;

            if (!res.Ok)
            {
                if (!string.IsNullOrEmpty(res.ErrorDetail)) SetStatus(res.ErrorDetail);
                if (opened && currentView == View.Conversacion && _socialAmigoActivoId == userId) ShowConversacion(userId);
                return;
            }

            _socialChatInicialOk = true;
            _socialChatPendienteRecarga = false;
            if (res.Data != null)
            {
                bool habiaMensajesPrevios = _socialChatMensajes.Count > 0;
                SocialMessage[] nuevos = res.Data.messages;
                bool haySolape = false;
                if (beforeId == 0 && habiaMensajesPrevios && nuevos != null && nuevos.Length > 0)
                {
                    for (int i = 0; i < nuevos.Length; i++)
                    {
                        SocialMessage msg = nuevos[i];
                        if (msg != null && _socialChatMensajes.Exists(m => m.id == msg.id))
                        {
                            haySolape = true;
                            break;
                        }
                    }

                    // Si entre lo que había y la página nueva queda un hueco (más de una página),
                    // dejamos solo la página nueva para que "Cargar anteriores" no salte mensajes.
                    if (!haySolape && res.Data.more)
                    {
                        _socialChatMensajes.Clear();
                    }
                }

                if (!habiaMensajesPrevios || beforeId > 0 || !haySolape)
                {
                    _socialChatHayMas = res.Data.more;
                }

                if (nuevos != null)
                {
                    for (int i = 0; i < nuevos.Length; i++)
                    {
                        SocialMessage msg = nuevos[i];
                        if (msg != null && !_socialChatMensajes.Exists(m => m.id == msg.id))
                        {
                            _socialChatMensajes.Add(msg);
                        }
                    }
                    _socialChatMensajes.Sort((a, b) => a.id.CompareTo(b.id));
                }
            }

            if (opened && currentView == View.Conversacion && _socialAmigoActivoId == userId)
            {
                MarcarEntrantesComoLeidosSiCorresponde(userId);
                if (beforeId == 0 && !esReconexion) _socialScrollAlFinal = true;
                ShowConversacion(userId);
            }
        }

        private string ObtenerOReutilizarClientId(long userId, string textoLimpio)
        {
            if (_socialClientIdsPendientes.TryGetValue(userId, out BorradorEnvioPendiente pendiente)
                && string.Equals(pendiente.Texto, textoLimpio, StringComparison.Ordinal)
                && !string.IsNullOrEmpty(pendiente.ClientId))
            {
                return pendiente.ClientId;
            }

            string nuevoId = Guid.NewGuid().ToString("N");
            _socialClientIdsPendientes[userId] = new BorradorEnvioPendiente
            {
                Texto = textoLimpio,
                ClientId = nuevoId
            };
            return nuevoId;
        }

        private async Task EnviarMensajeChatUIAsync(long userId, string texto)
        {
            if (_socialEnviandoMensaje) return;
            string limpio = (texto ?? "").Trim();
            if (limpio.Length == 0) return;
            if (limpio.Length > 500) limpio = limpio.Substring(0, 500);

            string clientId = ObtenerOReutilizarClientId(userId, limpio);
            _socialEnviandoMensaje = true;
            var res = await SocialClient.Instance.EnviarMensajeAsync(userId, limpio, clientId);
            _socialEnviandoMensaje = false;
            if (this == null) return;

            if (!res.Ok)
            {
                SetStatus(res.ErrorDetail);
                if (opened && currentView == View.Conversacion && _socialAmigoActivoId == userId) ShowConversacion(userId);
                return;
            }

            _socialClientIdsPendientes.Remove(userId);
            if (string.Equals(ObtenerBorradorSocial(userId).Trim(), limpio, StringComparison.Ordinal))
            {
                _socialBorradoresChat.Remove(userId);
            }
            if (res.Data != null && _socialChatCargadoParaId == userId && !_socialChatMensajes.Exists(m => m.id == res.Data.id))
            {
                _socialChatMensajes.Add(res.Data);
                _socialChatMensajes.Sort((a, b) => a.id.CompareTo(b.id));
            }
            if (opened && currentView == View.Conversacion && _socialAmigoActivoId == userId)
            {
                _socialScrollAlFinal = true;
                ShowConversacion(userId);
            }
        }

        private async Task BorrarCuentaUIAsync()
        {
            if (_socialBorrandoCuenta) return;
            _socialBorrandoCuenta = true;
            if (opened && currentView == View.Amigos) ShowAmigos();

            var res = await SocialClient.Instance.BorrarCuentaAsync();
            if (this == null)
            {
                _socialBorrandoCuenta = false;
                return;
            }

            if (!res.Ok)
            {
                _socialBorrandoCuenta = false;
                SetStatus(string.IsNullOrEmpty(res.ErrorDetail) ? "No se pudo borrar la cuenta." : res.ErrorDetail);
                if (opened && currentView == View.Amigos) ShowAmigos();
                return;
            }

            _socialDatosCargados = false;
            _socialBloqueadosCargados = false;
            _socialCargandoAmigos = false;
            _socialCargandoBloqueados = false;
            _socialCargandoChat = false;
            _socialChatInicialOk = false;
            _socialChatPendienteRecarga = false;
            _socialTuvoHello = false;
            _socialChatCargaSeq++;
            _socialChatMensajes.Clear();
            _socialChatHayMas = false;
            _socialChatCargadoParaId = 0;
            _socialAmigoActivoId = 0;
            _socialAmigoRespaldoNombre = "";
            _socialChatInputOwnerId = 0;
            _socialCodigoEntrada = "";
            _socialBorradoresChat.Clear();
            _socialClientIdsPendientes.Clear();
            ResetearConfirmacionSocial();
            CancelarRestauracionFocoSocial();
            RefreshBadge();

            if (opened && (currentView == View.Amigos || currentView == View.AmigoPerfil || currentView == View.Conversacion || currentView == View.Bloqueados))
            {
                ShowMultijugador();
            }
            _socialBorrandoCuenta = false;
            SetStatus("Cuenta borrada.");
        }

        private void MarcarEntrantesComoLeidosSiCorresponde(long friendId)
        {
            long maxEntrante = 0;
            for (int i = 0; i < _socialChatMensajes.Count; i++)
            {
                SocialMessage m = _socialChatMensajes[i];
                if (m != null && m.@from == friendId && !m.read && m.id > maxEntrante)
                {
                    maxEntrante = m.id;
                }
            }
            if (maxEntrante > 0)
            {
                for (int i = 0; i < _socialChatMensajes.Count; i++)
                {
                    SocialMessage m = _socialChatMensajes[i];
                    if (m != null && m.@from == friendId && m.id <= maxEntrante) m.read = true;
                }
                SocialClient cliente = SocialClient.ExistingInstance;
                if (cliente != null)
                {
                    cliente.RegistrarLeidoLocal(friendId);
                    _ = cliente.MarcarLeidoAsync(friendId, maxEntrante);
                }
            }
        }

        // ---------- Manejadores de eventos en vivo ----------

        private void AlRecibirMensajeSocial(SocialMessage msg, string nombre)
        {
            if (msg == null) return;
            bool perteneceACargada = _socialChatCargadoParaId > 0 &&
                (msg.@from == _socialChatCargadoParaId || msg.to == _socialChatCargadoParaId);
            if (perteneceACargada && !_socialChatMensajes.Exists(m => m.id == msg.id))
            {
                _socialChatMensajes.Add(msg);
                _socialChatMensajes.Sort((a, b) => a.id.CompareTo(b.id));
            }

            if (opened && currentView == View.Conversacion && (msg.@from == _socialAmigoActivoId || msg.to == _socialAmigoActivoId))
            {
                if (msg.@from == _socialAmigoActivoId)
                {
                    MarcarEntrantesComoLeidosSiCorresponde(_socialAmigoActivoId);
                }
                _socialScrollAlFinal = true;
                ShowConversacion(_socialAmigoActivoId);
            }
            else if (opened && currentView == View.Amigos && !_socialBorrandoCuenta)
            {
                ShowAmigos();
            }
        }

        private void AlRecibirSolicitudSocial(SocialFriendRequest req)
        {
            RefreshBadge();
            if (opened && currentView == View.Amigos && !_socialBorrandoCuenta) ShowAmigos();
        }

        private void AlCambiarAmistadSocial()
        {
            RefreshBadge();
            if (_socialBorrandoCuenta) return;
            if (opened && (currentView == View.Amigos || currentView == View.AmigoPerfil)) RefrescarVistaSocialActual();
            // Si el amigo del chat abierto ya no está (eliminado o bloqueado), se cierra la conversación.
            SocialClient cliente = SocialClient.ExistingInstance;
            if (opened && currentView == View.Conversacion && _socialDatosCargados && cliente != null &&
                !cliente.Amigos.Exists(a => a.user_id == _socialAmigoActivoId)) ShowAmigos();
        }

        private void AlCambiarPresenciaSocial(long userId, bool online)
        {
            if (!opened || _socialBorrandoCuenta) return;
            if (currentView == View.Amigos || ((currentView == View.AmigoPerfil || currentView == View.Conversacion) && _socialAmigoActivoId == userId))
            {
                RefrescarVistaSocialActual();
            }
        }

        private void AlCambiarLlamadaSocial(SocialCallInfo info)
        {
            if (info != null && info.State == SocialCallState.Terminada && !string.IsNullOrEmpty(info.EndReason))
            {
                SetStatus(SocialClient.DescribirFinLlamada(info.EndReason));
            }
            if (opened && !_socialBorrandoCuenta) RefrescarVistaSocialActual();
        }

        private void AlCambiarNoLeidosSocial(int mensajes, int solicitudes)
        {
            RefreshBadge();
            if (_socialBorrandoCuenta) return;
            if (opened && currentView == View.Inicio) ShowHome();
            else if (opened && currentView == View.Multijugador) ShowMultijugador();
        }

        private void AlRecibirLecturaSocial(long peerId, long upToId)
        {
            if (_socialChatCargadoParaId != peerId) return;
            bool cambio = false;
            for (int i = 0; i < _socialChatMensajes.Count; i++)
            {
                SocialMessage m = _socialChatMensajes[i];
                if (m != null && m.to == peerId && m.id <= upToId && !m.read)
                {
                    m.read = true;
                    cambio = true;
                }
            }
            if (cambio && opened && currentView == View.Conversacion && _socialAmigoActivoId == peerId) ShowConversacion(peerId);
        }

        private void AlCambiarConexionSocial()
        {
            if (_socialBorrandoCuenta) return;
            if (opened && (currentView == View.Amigos || currentView == View.Conversacion)) RefrescarVistaSocialActual();
        }

        private void AlRecibirHelloSocial()
        {
            if (_socialBorrandoCuenta) return;

            bool esReconexion = _socialTuvoHello || _socialDatosCargados || _socialChatInicialOk;
            _socialTuvoHello = true;
            if (_socialFalloAmigos && !_socialCargandoAmigos && opened && currentView == View.Amigos)
            {
                _ = RefrescarAmigosAsync();
                return;
            }
            if (!esReconexion) return;

            if (!_socialCargandoAmigos)
            {
                _ = RefrescarAmigosAsync();
            }

            if (_socialChatCargadoParaId > 0 && _socialChatInicialOk)
            {
                bool chatVisible = opened && currentView == View.Conversacion && _socialAmigoActivoId == _socialChatCargadoParaId;
                if (chatVisible)
                {
                    if (!_socialCargandoChat)
                    {
                        _socialChatPendienteRecarga = false;
                        _socialChatCargaSeq++;
                        _ = CargarPaginaMensajesAsync(_socialChatCargadoParaId, 0, _socialChatCargaSeq, esReconexion: true);
                    }
                }
                else
                {
                    _socialChatPendienteRecarga = true;
                }
            }
        }

        // ---------- Preservación de foco en reconstrucciones ----------

        private bool TieneFocoInput(InputField input)
        {
            if (input == null) return false;
            if (_socialFocoFase > 0 && _socialFocoPendiente == input) return true;
            if (input.isFocused) return true;
            return EventSystem.current != null && EventSystem.current.currentSelectedGameObject == input.gameObject;
        }

        private void ProgramarRestauracionFoco(InputField input)
        {
            if (input == null) return;
            _socialFocoPendiente = input;
            _socialFocoFase = 1;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(input.gameObject);
            input.ActivateInputField();
            ColocarCursorAlFinalSinSeleccion(input);
        }

        private void ActualizarFocoSocialEnLateUpdate()
        {
            if (_socialFocoFase <= 0) return;
            if (_socialFocoPendiente == null || !_socialFocoPendiente.gameObject.activeInHierarchy)
            {
                _socialFocoFase = 0;
                _socialFocoPendiente = null;
                return;
            }
            if (_socialFocoFase == 1)
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_socialFocoPendiente.gameObject);
                _socialFocoPendiente.ActivateInputField();
                ColocarCursorAlFinalSinSeleccion(_socialFocoPendiente);
                _socialFocoFase = 2;
                return;
            }
            bool sigueSeleccionado = _socialFocoPendiente.isFocused ||
                (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == _socialFocoPendiente.gameObject);
            if (!sigueSeleccionado)
            {
                _socialFocoFase = 0;
                _socialFocoPendiente = null;
                return;
            }
            ColocarCursorAlFinalSinSeleccion(_socialFocoPendiente);
            if (_socialFocoFase == 2) _socialFocoFase = 3;
            else
            {
                _socialFocoFase = 0;
                _socialFocoPendiente = null;
            }
        }

        private static void ColocarCursorAlFinalSinSeleccion(InputField input)
        {
            if (input == null) return;
            int fin = input.text != null ? input.text.Length : 0;
            input.MoveTextEnd(false);
            input.caretPosition = fin;
            input.selectionAnchorPosition = fin;
            input.selectionFocusPosition = fin;
            input.ForceLabelUpdate();
        }

        private void CancelarRestauracionFocoSocial()
        {
            _socialFocoFase = 0;
            _socialFocoPendiente = null;
        }

        private void AlRecibirFalloSocial(string msg)
        {
            SetStatus(msg);
            if (msg == LlamadaVoz.MensajeSinMicrofono && opened && !_socialBorrandoCuenta)
            {
                RefrescarVistaSocialActual();
            }
        }

        private void RefrescarVistaSocialActual()
        {
            if (!opened) return;
            switch (currentView)
            {
                case View.Amigos: ShowAmigos(); break;
                case View.AmigoPerfil: ShowAmigoPerfil(_socialAmigoActivoId); break;
                case View.Conversacion: ShowConversacion(_socialAmigoActivoId); break;
                case View.Bloqueados: ShowBloqueados(); break;
            }
        }

        // ---------- Primitivas locales de apoyo ----------

        private void ArmarConfirmacionSocial(long userId, string accion, string aviso)
        {
            _socialConfirmacionObjetivoId = userId;
            _socialConfirmacionAccion = accion;
            SetStatus(aviso);
        }

        private void ResetearConfirmacionSocial()
        {
            _socialConfirmacionObjetivoId = 0;
            _socialConfirmacionAccion = "";
        }

        private static LayoutElement ObtenerOLayoutElement(GameObject go)
        {
            LayoutElement le = go.GetComponent<LayoutElement>();
            return le != null ? le : go.AddComponent<LayoutElement>();
        }

        private Text AddUserLabel(RectTransform parent, string content, int size, TextAnchor align, Color color, bool bold = false, float preferredHeight = 0)
        {
            Text txt = AddLabel(parent, content ?? "", Mathf.Max(14, size), align, color, bold, preferredHeight);
            txt.supportRichText = false;
            return txt;
        }

        private static VerticalLayoutGroup CrearColumnaTarjeta(RectTransform card, int padX, int padY, float spacing)
        {
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(padX, padX, padY, padY);
            AfinarMarcoSocial(card.GetComponent<Image>());
            return vlg;
        }

        /// <summary>
        /// El marco 9-slice viene a 32 PPU: en el teléfono su esquina mide 44 unidades y deforma
        /// los globos bajos. A la mitad cabe entero y deja sitio al texto.
        /// </summary>
        private static void AfinarMarcoSocial(Image marco)
        {
            if (marco != null) marco.pixelsPerUnitMultiplier = 2f;
        }

        private RectTransform CrearFilaSocial(string name, float height)
        {
            RectTransform row = AddCard(name, height, Color.clear);
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = hlg.childForceExpandHeight = true;
            hlg.spacing = 8;
            return row;
        }

        private static RectTransform CrearFilaEnPadre(RectTransform parent, string name, float height)
        {
            RectTransform row = NewUIObject(name, parent).GetComponent<RectTransform>();
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = height;
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            hlg.padding = new RectOffset(2, 2, 2, 2);
            hlg.spacing = 8;
            return row;
        }

        private static void AjustarTarjetaAlContenido(RectTransform card, float minHeight = 0f)
        {
            if (card == null) return;
            LayoutElement le = card.GetComponent<LayoutElement>();
            if (le == null) return;
            le.preferredHeight = -1f;
            le.minHeight = minHeight;
            le.layoutPriority = 0;
            AfinarMarcoSocial(card.GetComponent<Image>());
        }

        private static void ConfigurarCampoTextoSocial(InputField input, int textBaseSize, int minSize)
        {
            if (input == null) return;
            RectTransform box = (RectTransform)input.transform;
            box.anchorMin = Vector2.zero;
            box.anchorMax = Vector2.one;
            box.offsetMin = Vector2.zero;
            box.offsetMax = Vector2.zero;

            if (input.textComponent != null)
            {
                input.textComponent.supportRichText = false;
                input.textComponent.fontSize = Mathf.Max(14, UIFontHelper.ScaleFontSize(textBaseSize, minSize));
                input.textComponent.rectTransform.offsetMin = new Vector2(14f, 8f);
                input.textComponent.rectTransform.offsetMax = new Vector2(-14f, -8f);
            }
            if (input.placeholder is Text hint)
            {
                hint.fontSize = Mathf.Max(14, UIFontHelper.ScaleFontSize(14, 14));
                hint.rectTransform.offsetMin = new Vector2(14f, 8f);
                hint.rectTransform.offsetMax = new Vector2(-14f, -8f);
            }
        }

        private Text CrearEtiquetaMetaBurbuja(RectTransform parent, string content, Color color)
        {
            RectTransform tr = NewUIObject("BubbleMeta", parent).GetComponent<RectTransform>();
            Text text = tr.gameObject.AddComponent<Text>();
            text.font = uiFont;
            text.text = content ?? "";
            text.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            UIFontHelper.RegisterScaledText(text, 14, 14);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = color;
            text.fontStyle = FontStyle.Normal;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        private static string FormatearHoraMensajeSocial(string createdAt)
        {
            if (string.IsNullOrWhiteSpace(createdAt)) return "";
            if (DateTimeOffset.TryParse(createdAt, System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind, out DateTimeOffset dto))
            {
                return dto.ToLocalTime().ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            }
            return "";
        }

        private static float MedirAnchoTextoUnaLinea(Text label, string texto, float maxWidth)
        {
            if (label == null || string.IsNullOrEmpty(texto)) return 24f;
            float width = 0f;
            if (label.font != null)
            {
                TextGenerationSettings settings = label.GetGenerationSettings(new Vector2(10000f, 0f));
                width = label.cachedTextGeneratorForLayout.GetPreferredWidth(texto, settings) / Mathf.Max(0.01f, label.pixelsPerUnit);
            }
            if (width <= 0.1f)
            {
                width = texto.Length * (label.fontSize * 0.56f);
            }
            return Mathf.Clamp(Mathf.Ceil(width) + 2f, 24f, maxWidth);
        }

        private static float MedirAltoTextoEnvuelto(Text label, string texto, float width)
        {
            if (label == null) return 22f;
            if (string.IsNullOrEmpty(texto)) return Mathf.Max(20f, label.fontSize + 6f);
            float height = 0f;
            if (label.font != null)
            {
                TextGenerationSettings settings = label.GetGenerationSettings(new Vector2(width, 0f));
                height = label.cachedTextGeneratorForLayout.GetPreferredHeight(texto, settings) / Mathf.Max(0.01f, label.pixelsPerUnit);
            }
            if (height <= 0.1f)
            {
                float charsPerLine = Mathf.Max(1f, width / Mathf.Max(6f, label.fontSize * 0.56f));
                int lines = Mathf.Max(1, Mathf.CeilToInt(texto.Length / charsPerLine));
                height = lines * (label.fontSize + 5f);
            }
            return Mathf.Max(20f, Mathf.Ceil(height));
        }

        private void CrearAvatarSocial(RectTransform parent, string characterId, float size)
        {
            RectTransform rt = NewUIObject("SocialAvatar", parent).GetComponent<RectTransform>();
            LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = size;
            le.minHeight = le.preferredHeight = size;
            Image img = rt.gameObject.AddComponent<Image>();
            ApplyIconSprite(img, ResolverAvatarSocial(characterId));
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private void CrearAvatarConEstado(RectTransform parent, string characterId, bool online, float size)
        {
            RectTransform wrap = NewUIObject("AvatarWrap", parent).GetComponent<RectTransform>();
            LayoutElement le = wrap.gameObject.AddComponent<LayoutElement>();
            le.minWidth = le.preferredWidth = size;
            le.minHeight = le.preferredHeight = size;

            Image avImg = wrap.gameObject.AddComponent<Image>();
            ApplyIconSprite(avImg, ResolverAvatarSocial(characterId));
            avImg.preserveAspect = true;
            avImg.raycastTarget = false;

            RectTransform dot = NewUIObject("OnlineDot", wrap).GetComponent<RectTransform>();
            dot.anchorMin = dot.anchorMax = new Vector2(1f, 0f);
            dot.pivot = new Vector2(1f, 0f);
            dot.anchoredPosition = new Vector2(2f, -2f);
            dot.sizeDelta = new Vector2(16f, 16f);
            Image dotImg = dot.gameObject.AddComponent<Image>();
            PaintSurface(dotImg, online ? SocialOnlineDot : SocialOfflineDot, 8f);
            dotImg.raycastTarget = false;
        }

        private Sprite ResolverAvatarSocial(string characterId)
        {
            if (!string.IsNullOrWhiteSpace(characterId))
            {
                Sprite portrait = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(characterId);
                if (portrait != null) return portrait;
                Sprite res = Resources.Load<Sprite>("UI/Phone/Avatars/" + characterId);
                if (res != null) return res;
            }
            return avatarChef != null ? avatarChef : avatarSofia;
        }
    }
}
