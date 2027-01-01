using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Social;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Pruebas EditMode del subsistema social (amigos, mensajes, llamadas y avisos).
    /// Usa exclusivamente miembros públicos.
    /// </summary>
    public class SocialEditModeTests
    {
        private GameObject _clienteGo;
        private SocialClient _cliente;
        private GameObject _avisoGo;
        private AvisoSocialUI _aviso;
        private GameObject _phoneGo;
        private GameObject _llamadaGo;
        private GameObject _audioGo;
        private bool _habiaRadioAntes;
        private bool _habiaEventSystemAntes;
        private Func<string> _urlOriginal;
        private bool _teniaClaveSilenciar;
        private int _valorSilenciarOriginal;

        [SetUp]
        public void Preparar()
        {
            _urlOriginal = SocialClient.ResolveUrlBase;
            _teniaClaveSilenciar = PlayerPrefs.HasKey(AvisoSocialUI.ClaveSilenciar);
            _valorSilenciarOriginal = PlayerPrefs.GetInt(AvisoSocialUI.ClaveSilenciar, 0);
            _habiaRadioAntes = CustomRadioManager.Instance != null;
            _habiaEventSystemAntes = UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null;

            _clienteGo = new GameObject("SocialClient_Test");
            _cliente = _clienteGo.AddComponent<SocialClient>();
            // En EditMode no corre Awake: pedir Instance lo busca y lo registra.
            Assert.AreSame(_cliente, SocialClient.Instance);
        }

        [TearDown]
        public void Limpiar()
        {
            SocialClient.ResolveUrlBase = _urlOriginal;

            if (_teniaClaveSilenciar) PlayerPrefs.SetInt(AvisoSocialUI.ClaveSilenciar, _valorSilenciarOriginal);
            else PlayerPrefs.DeleteKey(AvisoSocialUI.ClaveSilenciar);
            PlayerPrefs.Save();

            if (_phoneGo != null) UnityEngine.Object.DestroyImmediate(_phoneGo);
            if (_avisoGo != null) UnityEngine.Object.DestroyImmediate(_avisoGo);
            if (_llamadaGo != null) UnityEngine.Object.DestroyImmediate(_llamadaGo);
            if (_audioGo != null) UnityEngine.Object.DestroyImmediate(_audioGo);
            if (_clienteGo != null) UnityEngine.Object.DestroyImmediate(_clienteGo);

            if (!_habiaRadioAntes && CustomRadioManager.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(CustomRadioManager.Instance.gameObject);
            }
            if (!_habiaEventSystemAntes)
            {
                EventSystem es = UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
                if (es != null) UnityEngine.Object.DestroyImmediate(es.gameObject);
            }
        }

        private PhoneUIController CrearTelefonoPrueba()
        {
            PhoneUIController existente = PhoneUIController.Instance;
            if (existente != null) return existente;
            _phoneGo = new GameObject("PhoneUIController_SocialTest");
            return _phoneGo.AddComponent<PhoneUIController>();
        }

        [Test]
        public void Amigos_ServidorCaido_NoRepiteLaCargaEnBucle()
        {
            SocialClient.ResolveUrlBase = () => "https://prueba.local";
            int pedidos = 0;
            _cliente.EnviarHttpOverride = (metodo, ruta, cuerpo) =>
            {
                pedidos++;
                return Task.FromResult(new SocialHttpResult<string> { Ok = false, ErrorCode = "red" });
            };
            PhoneUIController telefono = CrearTelefonoPrueba();
            _avisoGo = AvisoSocialUI.EnsureInstalled().gameObject;
            typeof(PhoneUIController).GetField("opened",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(telefono, true);

            telefono.ShowAmigos();
            telefono.ShowAmigos(); // repintado: no vuelve a pedir

            Assert.AreEqual(2, pedidos, "Perfil y lista, una sola vez.");
        }

        [Test]
        public void MuLaw_IdaYVuelta_TieneErrorPequeno()
        {
            // Silencio exacto
            byte silencio = CodecMuLaw.CodificarMuestra(0);
            Assert.AreEqual(0xFF, silencio);
            Assert.AreEqual(0, CodecMuLaw.DecodificarMuestra(silencio));

            // Extremos sin desbordamiento
            short minDec = CodecMuLaw.DecodificarMuestra(CodecMuLaw.CodificarMuestra(short.MinValue));
            short maxDec = CodecMuLaw.DecodificarMuestra(CodecMuLaw.CodificarMuestra(short.MaxValue));
            Assert.Less(minDec, -31000);
            Assert.Greater(maxDec, 31000);

            // Trama de 20 ms a 16 kHz (320 muestras) con onda senoidal de 440 Hz
            var entrada = new float[LlamadaVoz.MuestrasPorTrama];
            for (int i = 0; i < entrada.Length; i++)
            {
                entrada[i] = 0.8f * Mathf.Sin(2f * Mathf.PI * 440f * i / LlamadaVoz.FrecuenciaMuestreo);
            }

            byte[] codificado = CodecMuLaw.Codificar(entrada);
            Assert.AreEqual(entrada.Length, codificado.Length);

            float[] decodificado = CodecMuLaw.Decodificar(codificado);
            Assert.AreEqual(entrada.Length, decodificado.Length);

            double sumaCuadrados = 0.0;
            float maxError = 0f;
            for (int i = 0; i < entrada.Length; i++)
            {
                float err = Mathf.Abs(entrada[i] - decodificado[i]);
                if (err > maxError) maxError = err;
                sumaCuadrados += err * err;
            }

            double rms = Math.Sqrt(sumaCuadrados / entrada.Length);
            Assert.Less(maxError, 0.04f, "El error máximo de mu-law debe ser pequeño");
            Assert.Less(rms, 0.02f, "El error RMS de mu-law debe ser pequeño");

            // Búfer circular de voz (~120 ms de prebúfer)
            var bufer = new BuferCircularVoz(LlamadaVoz.CapacidadBufer, 640);
            var salida = new float[320];
            bufer.Escribir(entrada, 320);
            bufer.Leer(salida);
            Assert.AreEqual(0f, salida[10], "Antes del prebúfer entrega silencio");

            bufer.Escribir(entrada, 320);
            bufer.Leer(salida);
            Assert.AreEqual(entrada[10], salida[10], 0.0001f, "Al completar el prebúfer entrega las muestras en orden");
        }

        [Test]
        public void Contrato_LeeTodosLosMensajesHttpYWebSocket()
        {
            // --- Contratos HTTP ---
            var me = JsonUtility.FromJson<SocialProfile>(
                "{\"user_id\":1,\"name\":\"Seba\",\"character_id\":\"seba\",\"level\":5,\"wins\":4,\"losses\":2,\"online\":true,\"unread\":1,\"last_message\":null,\"code\":\"AB23CD45\",\"accept_requests\":true}");
            Assert.AreEqual(1, me.user_id);
            Assert.AreEqual("Seba", me.name);
            Assert.AreEqual("AB23CD45", me.code);
            Assert.IsTrue(me.accept_requests);
            Assert.IsFalse(me.HasLastMessage);

            var overview = JsonUtility.FromJson<SocialFriendsOverview>(
                "{\"friends\":[{\"user_id\":2,\"name\":\"Ana\",\"character_id\":\"conny\",\"level\":3,\"wins\":7,\"losses\":1,\"online\":true,\"unread\":2,\"last_message\":{\"id\":55,\"from\":2,\"to\":1,\"text\":\"Hola chef\",\"created_at\":\"2026-12-25T18:00:00Z\",\"read\":false,\"client_id\":\"c1\"}}]," +
                "\"incoming\":[{\"id\":9,\"user_id\":3,\"name\":\"Luis\",\"character_id\":\"luis\",\"created_at\":\"2026-12-25T17:00:00Z\"}]," +
                "\"outgoing\":[{\"id\":10,\"user_id\":4,\"name\":\"Camila\",\"character_id\":\"camila\",\"created_at\":\"2026-12-25T16:00:00Z\"}]}");
            Assert.AreEqual(1, overview.friends.Length);
            Assert.IsTrue(overview.friends[0].HasLastMessage);
            Assert.AreEqual(2, overview.friends[0].last_message.@from);
            Assert.AreEqual(1, overview.friends[0].last_message.to);
            Assert.AreEqual("Hola chef", overview.friends[0].last_message.text);
            Assert.AreEqual(1, overview.incoming.Length);
            Assert.AreEqual("Luis", overview.incoming[0].name);
            Assert.AreEqual(1, overview.outgoing.Length);

            var reqPendiente = JsonUtility.FromJson<SocialSendRequestResponse>(
                "{\"id\":12,\"user_id\":5,\"name\":\"Diego\",\"character_id\":\"diego_serena\",\"created_at\":\"2026-12-25T18:10:00Z\"}");
            Assert.IsFalse(reqPendiente.EsAmigoDirecto);
            Assert.AreEqual(12, reqPendiente.id);

            var reqMutua = JsonUtility.FromJson<SocialSendRequestResponse>(
                "{\"friend\":{\"user_id\":5,\"name\":\"Diego\",\"character_id\":\"diego_serena\",\"level\":4,\"wins\":2,\"losses\":3,\"online\":false,\"unread\":0,\"last_message\":null}}");
            Assert.IsTrue(reqMutua.EsAmigoDirecto);
            Assert.AreEqual(5, reqMutua.friend.user_id);

            var blocks = JsonUtility.FromJson<SocialBlocksResponse>(
                "{\"blocks\":[{\"user_id\":8,\"name\":\"Bloqueado1\"}]}");
            Assert.AreEqual(1, blocks.blocks.Length);
            Assert.AreEqual(8, blocks.blocks[0].user_id);

            var page = JsonUtility.FromJson<SocialMessagesPage>(
                "{\"messages\":[{\"id\":70,\"from\":2,\"to\":1,\"text\":\"¿Jugamos VS?\",\"created_at\":\"2026-12-25T18:20:00Z\",\"read\":true,\"client_id\":\"cid70\"}],\"more\":true}");
            Assert.IsTrue(page.more);
            Assert.AreEqual(1, page.messages.Length);
            Assert.AreEqual("cid70", page.messages[0].client_id);

            var errDto = JsonUtility.FromJson<SocialErrorDto>(
                "{\"error\":\"codigo_no_existe\",\"detail\":\"No existe ningún chef con ese código.\"}");
            Assert.AreEqual("codigo_no_existe", errDto.error);
            Assert.AreEqual("No existe ningún chef con ese código.", errDto.detail);

            // --- Contratos WebSocket (los 13 tipos del servidor) ---
            int unreadEvt = -1, reqEvtCount = -1, amistadEventos = 0;
            SocialMessage msgRecibido = null;
            string remitenteRecibido = null;
            SocialFriendRequest solRecibida = null;
            long readUser = 0, readUpTo = 0, presUser = 0;
            bool presOnline = false;
            SocialCallInfo ultimaLlamada = null;
            string falloRecibido = null;

            _cliente.NoLeidosCambio += (u, r) => { unreadEvt = u; reqEvtCount = r; };
            _cliente.MensajeRecibido += (m, n) => { msgRecibido = m; remitenteRecibido = n; };
            _cliente.LecturaRecibida += (u, up) => { readUser = u; readUpTo = up; };
            _cliente.SolicitudRecibida += req => solRecibida = req;
            _cliente.AmistadCambio += () => amistadEventos++;
            _cliente.PresenciaCambio += (u, on) => { presUser = u; presOnline = on; };
            _cliente.LlamadaCambio += c => ultimaLlamada = c;
            _cliente.Fallo += f => falloRecibido = f;

            _cliente.ProcesarMensajeWs("{\"t\":\"hello\",\"unread\":3,\"requests\":2}");
            Assert.AreEqual((3, 2), (unreadEvt, reqEvtCount));

            _cliente.ProcesarMensajeWs("{\"t\":\"accepted\",\"friend\":{\"user_id\":2,\"name\":\"Ana\",\"character_id\":\"conny\",\"level\":3,\"wins\":7,\"losses\":1,\"online\":false,\"unread\":0,\"last_message\":null}}");
            Assert.AreEqual(1, amistadEventos);
            Assert.AreEqual(1, _cliente.Amigos.Count);

            _cliente.ProcesarMensajeWs("{\"t\":\"presence\",\"user_id\":2,\"online\":true}");
            Assert.AreEqual((2L, true), (presUser, presOnline));
            Assert.IsTrue(_cliente.Amigos[0].online);

            _cliente.ProcesarMensajeWs("{\"t\":\"message\",\"message\":{\"id\":99,\"from\":2,\"to\":1,\"text\":\"¡Listo el completo!\",\"created_at\":\"2026-12-25T18:30:00Z\",\"read\":false,\"client_id\":\"m99\"},\"name\":\"Ana\"}");
            Assert.IsNotNull(msgRecibido);
            Assert.AreEqual(99, msgRecibido.id);
            Assert.AreEqual(2, msgRecibido.@from);
            Assert.AreEqual("Ana", remitenteRecibido);

            _cliente.ProcesarMensajeWs("{\"t\":\"read\",\"user_id\":2,\"up_to\":99}");
            Assert.AreEqual((2L, 99L), (readUser, readUpTo));

            _cliente.ProcesarMensajeWs("{\"t\":\"request\",\"request\":{\"id\":33,\"user_id\":7,\"name\":\"Mario\",\"character_id\":\"mario\",\"created_at\":\"2026-12-25T18:31:00Z\"}}");
            Assert.IsNotNull(solRecibida);
            Assert.AreEqual(33, solRecibida.id);

            _cliente.ProcesarMensajeWs("{\"t\":\"call.incoming\",\"call\":\"abc123\",\"user_id\":2,\"name\":\"Ana\",\"character_id\":\"conny\"}");
            Assert.AreEqual(SocialCallState.Entrante, ultimaLlamada.State);
            Assert.AreEqual("abc123", ultimaLlamada.CallId);
            Assert.AreEqual("Ana", ultimaLlamada.PeerName);

            _cliente.ProcesarMensajeWs("{\"t\":\"call.accepted\",\"call\":\"abc123\"}");
            Assert.AreEqual(SocialCallState.Activa, ultimaLlamada.State);

            _cliente.ProcesarMensajeWs("{\"t\":\"call.ended\",\"call\":\"abc123\",\"reason\":\"colgada\"}");
            Assert.AreEqual(SocialCallState.Terminada, ultimaLlamada.State);
            Assert.AreEqual("colgada", ultimaLlamada.EndReason);
            Assert.AreEqual(SocialCallState.Inactiva, _cliente.LlamadaActual.State);

            _cliente.EstablecerConectadoParaPruebas(true);
            _cliente.IniciarLlamadaWs(2, "Ana", "conny");
            _cliente.ProcesarMensajeWs("{\"t\":\"call.ringing\",\"call\":\"saliente1\"}");
            Assert.AreEqual(SocialCallState.Llamando, ultimaLlamada.State);
            Assert.AreEqual("saliente1", ultimaLlamada.CallId);
            _cliente.ProcesarMensajeWs("{\"t\":\"call.ended\",\"call\":\"saliente1\",\"reason\":\"colgada\"}");
            _cliente.EstablecerConectadoParaPruebas(false);

            _cliente.ProcesarMensajeWs("{\"t\":\"removed\",\"user_id\":2}");
            Assert.AreEqual(0, _cliente.Amigos.Count);
            Assert.IsNull(falloRecibido, "removed no debe generar aviso ni fallo");

            Assert.DoesNotThrow(() => _cliente.ProcesarMensajeWs("{\"t\":\"pong\"}"));

            _cliente.ProcesarMensajeWs("{\"t\":\"error\",\"err\":\"no_son_amigos\",\"detail\":\"Solo puedes llamar a tus amigos.\"}");
            Assert.AreEqual("Solo puedes llamar a tus amigos.", falloRecibido);

            Assert.DoesNotThrow(() => _cliente.ProcesarMensajeWs("json roto"));
        }

        [Test]
        public void NoLeidos_SeActualizanConMensajesSolicitudesYLectura()
        {
            int eventos = 0;
            _cliente.NoLeidosCambio += (_, __) => eventos++;

            var resumen = JsonUtility.FromJson<SocialFriendsOverview>(
                "{\"friends\":[{\"user_id\":10,\"name\":\"Ana\",\"level\":2,\"unread\":2,\"last_message\":null}]," +
                "\"incoming\":[{\"id\":1,\"user_id\":11,\"name\":\"Luis\",\"created_at\":\"\"}],\"outgoing\":[]}");
            _cliente.AplicarResumenAmigos(resumen);

            Assert.AreEqual(2, _cliente.NoLeidosMensajes);
            Assert.AreEqual(1, _cliente.SolicitudesPendientes);
            Assert.AreEqual(3, _cliente.TotalNoLeidos);

            // Llega un mensaje nuevo del amigo 10 con la conversación cerrada
            _cliente.ProcesarMensajeWs("{\"t\":\"message\",\"message\":{\"id\":200,\"from\":10,\"to\":1,\"text\":\"Hola\",\"created_at\":\"\",\"read\":false,\"client_id\":\"x1\"},\"name\":\"Ana\"}");
            Assert.AreEqual(3, _cliente.NoLeidosMensajes);
            Assert.AreEqual(4, _cliente.TotalNoLeidos);

            // Llega una solicitud nueva
            _cliente.ProcesarMensajeWs("{\"t\":\"request\",\"request\":{\"id\":2,\"user_id\":12,\"name\":\"Camilo\",\"created_at\":\"\"}}");
            Assert.AreEqual(2, _cliente.SolicitudesPendientes);
            Assert.AreEqual(5, _cliente.TotalNoLeidos);

            // Al leer la conversación del amigo 10 se descuentan sus 3 mensajes sin leer
            _cliente.RegistrarLeidoLocal(10);
            Assert.AreEqual(0, _cliente.NoLeidosMensajes);
            Assert.AreEqual(2, _cliente.TotalNoLeidos);
            Assert.GreaterOrEqual(eventos, 4);
        }

        [Test]
        public void AvisoSocial_SeGuardaComoNoLeidoDurantePartidaApuestaOTutorial()
        {
            Assert.IsTrue(AvisoSocialUI.DebeOcultarAviso(true, false, false, false), "Oculto durante Junta3UI");
            Assert.IsTrue(AvisoSocialUI.DebeOcultarAviso(false, true, false, false), "Oculto durante ApuestaUI");
            Assert.IsTrue(AvisoSocialUI.DebeOcultarAviso(false, false, true, false), "Oculto durante tutorial");
            Assert.IsTrue(AvisoSocialUI.DebeOcultarAviso(false, false, false, true), "Oculto si el usuario silenció avisos");
            Assert.IsFalse(AvisoSocialUI.DebeOcultarAviso(false, false, false, false), "Visible en juego normal");

            AvisoSocialUI.Silenciados = false;
            _avisoGo = new GameObject("AvisoSocialUI_Test");
            _aviso = _avisoGo.AddComponent<AvisoSocialUI>();
            _aviso.LimpiarEstadoPruebas();
            _aviso.PrepararParaPruebas();

            var msg = new SocialMessage { id = 501, @from = 42, to = 1, text = "Hola desde la partida de prueba" };

            // Durante una partida (bloqueado): no muestra tarjeta y lo guarda como no leído
            bool mostradoEnPartida = _aviso.RecibirAvisoMensaje(msg, "Conny", forzarOculto: true);
            Assert.IsFalse(mostradoEnPartida);
            Assert.IsFalse(_aviso.AvisoVisible);
            Assert.AreEqual(1, _aviso.AvisosGuardadosComoNoLeidos);
            Assert.AreEqual(42, _aviso.UltimoUsuarioAviso);

            // Recorte de texto largo y preferencia de silenciar en PlayerPrefs
            string largo = new string('a', 100);
            string recortado = AvisoSocialUI.RecortarTexto(largo, 20);
            Assert.AreEqual(20, recortado.Length);
            StringAssert.EndsWith("…", recortado);

            AvisoSocialUI.Silenciados = true;
            Assert.IsTrue(AvisoSocialUI.Silenciados);
            bool mostradoSilenciado = _aviso.RecibirAvisoMensaje(msg, "Conny", forzarOculto: false);
            Assert.IsFalse(mostradoSilenciado);
            Assert.IsFalse(_aviso.AvisoVisible);
            Assert.AreEqual(2, _aviso.AvisosGuardadosComoNoLeidos);
        }

        [Test]
        public void SinServidor_NoCreaConexionNiEscribeErrores()
        {
            SocialClient.ResolveUrlBase = () => "";
            Assert.IsFalse(SocialClient.HayServidorDisponible);

            bool huboFallo = false;
            _cliente.Fallo += _ => huboFallo = true;

            _cliente.Conectar();

            Assert.IsFalse(_cliente.EstaConectado);
            Assert.IsFalse(_cliente.EstaConectando);
            Assert.AreEqual(0, _cliente.IntentosConexion);
            Assert.IsFalse(huboFallo, "Sin servidor no debe disparar fallo ni escribir errores");

            Task<SocialHttpResult<SocialProfile>> tarea = _cliente.CargarPerfilAsync();
            Assert.IsTrue(tarea.IsCompleted);
            Assert.IsFalse(tarea.Result.Ok);
            Assert.AreEqual("sin_servidor", tarea.Result.ErrorCode);
        }

        [Test]
        public void CodigosYUrls_SeNormalizanCorrectamente()
        {
            Assert.AreEqual("AB23CD45", SocialClient.NormalizarCodigoAmigo(" ab23-cd 45 "));
            StringAssert.StartsWith("wss://chef.cl/ws/social/?token=", SocialClient.UrlSocialWs("https://chef.cl", "jwt"));
            StringAssert.StartsWith("ws://127.0.0.1:8000/ws/social/?token=", SocialClient.UrlSocialWs("http://127.0.0.1:8000", "jwt"));
        }

        [Test]
        public void Caso1_MensajeConTelefonoCerrado_SeGuardaYSeMarcaLeidoAlAbrir()
        {
            SocialClient.ResolveUrlBase = () => "https://prueba.local";
            int cargasPagina = 0;
            long ultimoLeidoEnviado = 0;

            _cliente.AplicarResumenAmigos(JsonUtility.FromJson<SocialFriendsOverview>(
                "{\"friends\":[{\"user_id\":10,\"name\":\"Ana\",\"character_id\":\"conny\",\"level\":3,\"unread\":0,\"last_message\":null}],\"incoming\":[],\"outgoing\":[]}"));

            _cliente.EnviarHttpOverride = (metodo, ruta, cuerpo) =>
            {
                if (metodo == "GET" && ruta == "messages/10")
                {
                    cargasPagina++;
                    return Task.FromResult(new SocialHttpResult<string>
                    {
                        Ok = true,
                        StatusCode = 200,
                        Data = "{\"messages\":[{\"id\":1,\"from\":10,\"to\":1,\"text\":\"Primero\",\"created_at\":\"\",\"read\":true,\"client_id\":\"c1\"}],\"more\":false}"
                    });
                }
                if (metodo == "POST" && ruta == "messages/10/read")
                {
                    var dto = JsonUtility.FromJson<SocialMarkReadBody>(cuerpo);
                    if (dto != null) ultimoLeidoEnviado = dto.up_to;
                    return Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 204, Data = "" });
                }
                return Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 200, Data = "{}" });
            };

            PhoneUIController phone = CrearTelefonoPrueba();
            phone.AbrirConversacionSocial(10, "Ana");

            Assert.AreEqual(1, cargasPagina);
            Assert.AreEqual(10, phone.ConversacionSocialCargadaId);
            Assert.AreEqual(1, phone.MensajesConversacionSocial.Count);

            // Cierra el teléfono y recibe un mensaje nuevo del mismo amigo cargado en memoria.
            phone.ForceClosePhone();
            Assert.AreEqual(0, _cliente.ConversacionAbiertaUserId);

            _cliente.ProcesarMensajeWs(
                "{\"t\":\"message\",\"message\":{\"id\":2,\"from\":10,\"to\":1,\"text\":\"Llegó cerrado\",\"created_at\":\"\",\"read\":false,\"client_id\":\"c2\"},\"name\":\"Ana\"}");

            Assert.AreEqual(2, phone.MensajesConversacionSocial.Count, "El mensaje debe guardarse aunque el teléfono esté cerrado");
            Assert.AreEqual(2, phone.MensajesConversacionSocial[1].id);
            Assert.AreEqual("Llegó cerrado", phone.MensajesConversacionSocial[1].text);
            Assert.IsFalse(phone.MensajesConversacionSocial[1].read);
            Assert.AreEqual(1, _cliente.NoLeidosMensajes);
            Assert.AreEqual(0, ultimoLeidoEnviado);

            // Al volver al mismo amigo no recarga la página, muestra el mensaje y marca como leído lo entrante.
            phone.AbrirConversacionSocial(10, "Ana");

            Assert.AreEqual(1, cargasPagina);
            Assert.AreEqual(2, phone.MensajesConversacionSocial.Count);
            Assert.IsTrue(phone.MensajesConversacionSocial[1].read);
            Assert.AreEqual(0, _cliente.NoLeidosMensajes);
            Assert.AreEqual(2, ultimoLeidoEnviado);
        }

        [Test]
        public void Caso2_CambiarDeAmigoMientrasCarga_LimpiaYDescartaRespuestaAtrasada()
        {
            SynchronizationContext contextoPrevio = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);
            try
            {
                SocialClient.ResolveUrlBase = () => "https://prueba.local";
                var tcsA = new TaskCompletionSource<SocialHttpResult<string>>();
                var tcsB = new TaskCompletionSource<SocialHttpResult<string>>();
                int pedidosA = 0;
                int pedidosB = 0;

                _cliente.EnviarHttpOverride = (metodo, ruta, cuerpo) =>
                {
                    if (metodo == "GET" && ruta == "messages/10")
                    {
                        pedidosA++;
                        return tcsA.Task;
                    }
                    if (metodo == "GET" && ruta == "messages/20")
                    {
                        pedidosB++;
                        return tcsB.Task;
                    }
                    return Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 204, Data = "" });
                };

                PhoneUIController phone = CrearTelefonoPrueba();
                phone.AbrirConversacionSocial(10, "Ana");
                Assert.AreEqual(1, pedidosA);
                Assert.AreEqual(10, phone.ConversacionSocialCargadaId);

                // Abre al amigo B mientras la página de A todavía no responde.
                phone.AbrirConversacionSocial(20, "Bruno");
                Assert.AreEqual(1, pedidosB, "Al cambiar de amigo debe pedirse la página de B");
                Assert.AreEqual(20, phone.ConversacionSocialCargadaId);
                Assert.AreEqual(0, phone.MensajesConversacionSocial.Count);

                // Llega atrasada la respuesta de A: debe descartarse sin ensuciar la conversación de B.
                tcsA.SetResult(new SocialHttpResult<string>
                {
                    Ok = true,
                    StatusCode = 200,
                    Data = "{\"messages\":[{\"id\":100,\"from\":10,\"to\":1,\"text\":\"Mensaje de A\",\"created_at\":\"\",\"read\":true,\"client_id\":\"a1\"}],\"more\":false}"
                });

                Assert.AreEqual(20, phone.ConversacionSocialCargadaId);
                Assert.AreEqual(0, phone.MensajesConversacionSocial.Count, "La respuesta atrasada de A debe descartarse");

                // Llega la respuesta de B: se muestran solo los mensajes de B.
                tcsB.SetResult(new SocialHttpResult<string>
                {
                    Ok = true,
                    StatusCode = 200,
                    Data = "{\"messages\":[{\"id\":200,\"from\":20,\"to\":1,\"text\":\"Mensaje de B\",\"created_at\":\"\",\"read\":true,\"client_id\":\"b1\"}],\"more\":false}"
                });

                Assert.AreEqual(1, phone.MensajesConversacionSocial.Count);
                Assert.AreEqual(200, phone.MensajesConversacionSocial[0].id);
                Assert.AreEqual("Mensaje de B", phone.MensajesConversacionSocial[0].text);
            }
            finally
            {
                SynchronizationContext.SetSynchronizationContext(contextoPrevio);
            }
        }

        [Test]
        public void Caso3_BorradorDeChat_SeGuardaPorAmigoYNoSeComparte()
        {
            SocialClient.ResolveUrlBase = () => "https://prueba.local";
            _cliente.EnviarHttpOverride = (_, __, ___) =>
                Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 200, Data = "{\"messages\":[],\"more\":false}" });

            PhoneUIController phone = CrearTelefonoPrueba();
            phone.AbrirConversacionSocial(10, "Ana");
            phone.EstablecerBorradorSocial(10, "Texto solo para Ana");
            phone.ShowConversacion(10);

            Assert.AreEqual("Texto solo para Ana", phone.TextoInputChatActual);

            // Abrir a B no debe mostrar ni copiar el borrador de A.
            phone.AbrirConversacionSocial(20, "Bruno");
            Assert.AreEqual("", phone.ObtenerBorradorSocial(20));
            Assert.AreEqual("Texto solo para Ana", phone.ObtenerBorradorSocial(10));
            Assert.AreEqual("", phone.TextoInputChatActual);

            // Guardar borrador para B y volver a A mantiene ambos independientes.
            phone.EstablecerBorradorSocial(20, "Texto para Bruno");
            phone.ShowConversacion(20);
            Assert.AreEqual("Texto para Bruno", phone.TextoInputChatActual);

            phone.AbrirConversacionSocial(10, "Ana");
            Assert.AreEqual("Texto solo para Ana", phone.ObtenerBorradorSocial(10));
            Assert.AreEqual("Texto para Bruno", phone.ObtenerBorradorSocial(20));
            Assert.AreEqual("Texto solo para Ana", phone.TextoInputChatActual);
        }

        [Test]
        public void Caso6_ReintentarMismoMensaje_ReutilizaClientIdYLoRenuevaTrasExito()
        {
            SocialClient.ResolveUrlBase = () => "https://prueba.local";
            var clientIdsEnviados = new List<string>();
            int intento = 0;

            _cliente.EnviarHttpOverride = (metodo, ruta, cuerpo) =>
            {
                if (metodo == "POST" && ruta == "messages/10")
                {
                    intento++;
                    var body = JsonUtility.FromJson<SocialSendMessageBody>(cuerpo);
                    clientIdsEnviados.Add(body != null ? body.client_id : "");

                    if (intento == 1)
                    {
                        return Task.FromResult(new SocialHttpResult<string>
                        {
                            Ok = false,
                            StatusCode = 0,
                            ErrorCode = "red",
                            ErrorDetail = "Tiempo agotado."
                        });
                    }

                    long idNuevo = 500 + intento;
                    string cid = body != null ? body.client_id : "";
                    return Task.FromResult(new SocialHttpResult<string>
                    {
                        Ok = true,
                        StatusCode = 201,
                        Data = $"{{\"id\":{idNuevo},\"from\":1,\"to\":10,\"text\":\"Hola repetido\",\"created_at\":\"\",\"read\":false,\"client_id\":\"{cid}\"}}"
                    });
                }
                return Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 200, Data = "{\"messages\":[],\"more\":false}" });
            };

            PhoneUIController phone = CrearTelefonoPrueba();

            Task envioFallido = phone.EnviarMensajeSocialAsync(10, "Hola repetido");
            Assert.IsTrue(envioFallido.IsCompleted);

            Task reintento = phone.EnviarMensajeSocialAsync(10, "Hola repetido");
            Assert.IsTrue(reintento.IsCompleted);

            Task envioPosterior = phone.EnviarMensajeSocialAsync(10, "Hola repetido");
            Assert.IsTrue(envioPosterior.IsCompleted);

            Assert.AreEqual(3, clientIdsEnviados.Count);
            Assert.IsFalse(string.IsNullOrEmpty(clientIdsEnviados[0]));
            Assert.AreEqual(clientIdsEnviados[0], clientIdsEnviados[1], "Al reintentar tras un fallo debe reutilizarse el mismo client_id");
            Assert.AreNotEqual(clientIdsEnviados[1], clientIdsEnviados[2], "Después de un envío exitoso se debe generar un nuevo client_id");
        }

        [Test]
        public void Caso7_ErrorEnCallStart_TerminaLlamadaLocalYRestauraMusica()
        {
            AudioManager audio = AudioManager.ExistingInstance;
            if (audio == null)
            {
                _audioGo = new GameObject("AudioManager_SocialTest");
                audio = _audioGo.AddComponent<AudioManager>();
            }
            if (audio.musicSource == null)
            {
                audio.musicSource = audio.gameObject.AddComponent<AudioSource>();
            }

            float volumenOriginal = audio.musicSource.volume;
            try
            {
                audio.musicSource.volume = 0.8f;

                _llamadaGo = new GameObject("LlamadaVoz_SocialTest");
                var llamada = _llamadaGo.AddComponent<LlamadaVoz>();
                llamada.PrepararParaPruebas();

                SocialCallInfo ultimoEvento = null;
                _cliente.LlamadaCambio += info => ultimoEvento = info;

                // Estado Llamando con CallId vacío (previo a call.ringing del servidor).
                _cliente.EstablecerConectadoParaPruebas(true);
                _cliente.IniciarLlamadaWs(2, "Ana", "conny");
                Assert.AreEqual(SocialCallState.Llamando, _cliente.LlamadaActual.State);
                Assert.AreEqual("", _cliente.LlamadaActual.CallId);
                Assert.Less(audio.musicSource.volume, 0.8f, "La música debe atenuarse al iniciar la llamada");

                // El servidor responde error a call.start.
                _cliente.ProcesarMensajeWs("{\"t\":\"error\",\"err\":\"no_conectado\",\"detail\":\"El chef no está conectado.\"}");

                Assert.AreEqual(SocialCallState.Inactiva, _cliente.LlamadaActual.State);
                Assert.IsNotNull(ultimoEvento);
                Assert.AreEqual(SocialCallState.Terminada, ultimoEvento.State);
                Assert.AreEqual(0.8f, audio.musicSource.volume, 0.001f, "La música debe restaurarse al fallar call.start");
            }
            finally
            {
                if (audio != null && audio.musicSource != null) audio.musicSource.volume = volumenOriginal;
            }
        }

        [Test]
        public void Caso8_CallEndedDeOtraLlamada_NoCortaLlamadaActivaYNadaSiInactiva()
        {
            int eventosLlamada = 0;
            _cliente.LlamadaCambio += _ => eventosLlamada++;

            // 1. Con todo inactivo, call.ended no debe emitir nada.
            _cliente.ProcesarMensajeWs("{\"t\":\"call.ended\",\"call\":\"otra_99\",\"reason\":\"colgada\"}");
            Assert.AreEqual(0, eventosLlamada);
            Assert.AreEqual(SocialCallState.Inactiva, _cliente.LlamadaActual.State);

            // 2. Con una llamada activa ("call_A"), call.ended de otra llamada ("call_B") no la corta.
            _cliente.ProcesarMensajeWs("{\"t\":\"call.incoming\",\"call\":\"call_A\",\"user_id\":2,\"name\":\"Ana\",\"character_id\":\"conny\"}");
            _cliente.ProcesarMensajeWs("{\"t\":\"call.accepted\",\"call\":\"call_A\"}");
            eventosLlamada = 0;

            _cliente.ProcesarMensajeWs("{\"t\":\"call.ended\",\"call\":\"call_B\",\"reason\":\"ocupado\"}");
            Assert.AreEqual(0, eventosLlamada);
            Assert.AreEqual(SocialCallState.Activa, _cliente.LlamadaActual.State);
            Assert.AreEqual("call_A", _cliente.LlamadaActual.CallId);

            // 3. Con el mismo id ("call_A"), sí termina la llamada.
            _cliente.ProcesarMensajeWs("{\"t\":\"call.ended\",\"call\":\"call_A\",\"reason\":\"colgada\"}");
            Assert.AreEqual(1, eventosLlamada);
            Assert.AreEqual(SocialCallState.Inactiva, _cliente.LlamadaActual.State);

            // 4. Si estábamos Llamando con CallId vacío, call.ended sí la termina.
            _cliente.EstablecerConectadoParaPruebas(true);
            _cliente.IniciarLlamadaWs(2, "Ana", "conny");
            eventosLlamada = 0;

            _cliente.ProcesarMensajeWs("{\"t\":\"call.ended\",\"call\":\"call_pendiente\",\"reason\":\"no_conectado\"}");
            Assert.AreEqual(1, eventosLlamada);
            Assert.AreEqual(SocialCallState.Inactiva, _cliente.LlamadaActual.State);
        }

        [Test]
        public void Caso9_LlamadaSuprimida_ApareceAlTerminarSupresionYNoSiSilenciada()
        {
            AvisoSocialUI.Silenciados = false;
            _avisoGo = new GameObject("AvisoSocialUI_Test");
            _aviso = _avisoGo.AddComponent<AvisoSocialUI>();
            _aviso.LimpiarEstadoPruebas();
            _aviso.PrepararParaPruebas();

            // Llega llamada entrante mientras la supresión (VS/apuesta/tutorial) está activa.
            _aviso.SupresionTemporalForzada = true;
            _cliente.ProcesarMensajeWs("{\"t\":\"call.incoming\",\"call\":\"call_sup\",\"user_id\":2,\"name\":\"Ana\",\"character_id\":\"conny\"}");
            Assert.IsFalse(_aviso.LlamadaVisible, "No debe mostrarse mientras está suprimida");

            // Termina la supresión y la llamada sigue sonando: debe aparecer la tarjeta.
            _aviso.SupresionTemporalForzada = false;
            _aviso.ActualizarVisibilidadAvisos();
            Assert.IsTrue(_aviso.LlamadaVisible, "Debe mostrarse al terminar la supresión si sigue sonando");

            // Si los avisos están silenciados, no vuelve a mostrarse al quitar la supresión temporal.
            _cliente.ProcesarMensajeWs("{\"t\":\"call.ended\",\"call\":\"call_sup\",\"reason\":\"colgada\"}");
            Assert.IsFalse(_aviso.LlamadaVisible);

            AvisoSocialUI.Silenciados = true;
            _aviso.SupresionTemporalForzada = true;
            _cliente.ProcesarMensajeWs("{\"t\":\"call.incoming\",\"call\":\"call_sil\",\"user_id\":2,\"name\":\"Ana\",\"character_id\":\"conny\"}");
            _aviso.SupresionTemporalForzada = false;
            _aviso.ActualizarVisibilidadAvisos();
            Assert.IsFalse(_aviso.LlamadaVisible, "Con avisos silenciados no debe mostrarse la tarjeta");
        }

        [Test]
        public void ReconexionHello_RecargaUltimaPaginaSinPerderBorrador_YMarcaSiNoEstaVisible()
        {
            SocialClient.ResolveUrlBase = () => "https://prueba.local";
            int pedidosAmigos = 0;
            int pedidosMensajes = 0;
            string respuestaMensajes = "{\"messages\":[{\"id\":1,\"from\":10,\"to\":1,\"text\":\"Uno\",\"created_at\":\"\",\"read\":true,\"client_id\":\"c1\"},{\"id\":2,\"from\":10,\"to\":1,\"text\":\"Dos\",\"created_at\":\"\",\"read\":true,\"client_id\":\"c2\"}],\"more\":false}";

            _cliente.EnviarHttpOverride = (metodo, ruta, cuerpo) =>
            {
                if (metodo == "GET" && ruta == "friends")
                {
                    pedidosAmigos++;
                    return Task.FromResult(new SocialHttpResult<string>
                    {
                        Ok = true,
                        StatusCode = 200,
                        Data = "{\"friends\":[{\"user_id\":10,\"name\":\"Ana\",\"character_id\":\"conny\",\"level\":3,\"unread\":0,\"last_message\":null}],\"incoming\":[],\"outgoing\":[]}"
                    });
                }
                if (metodo == "GET" && ruta == "messages/10")
                {
                    pedidosMensajes++;
                    return Task.FromResult(new SocialHttpResult<string>
                    {
                        Ok = true,
                        StatusCode = 200,
                        Data = respuestaMensajes
                    });
                }
                return Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 204, Data = "" });
            };

            PhoneUIController phone = CrearTelefonoPrueba();
            phone.AbrirConversacionSocial(10, "Ana");
            phone.EstablecerBorradorSocial(10, "Borrador sin perder");
            Assert.AreEqual(1, pedidosMensajes);
            Assert.AreEqual(2, phone.MensajesConversacionSocial.Count);

            // Reconexión con la conversación visible: recarga última página y amigos, mezcla sin duplicar y conserva borrador.
            respuestaMensajes = "{\"messages\":[{\"id\":2,\"from\":10,\"to\":1,\"text\":\"Dos\",\"created_at\":\"\",\"read\":true,\"client_id\":\"c2\"},{\"id\":3,\"from\":10,\"to\":1,\"text\":\"Tres\",\"created_at\":\"\",\"read\":false,\"client_id\":\"c3\"}],\"more\":false}";
            _cliente.ProcesarMensajeWs("{\"t\":\"hello\",\"unread\":1,\"requests\":0}");

            Assert.AreEqual(1, pedidosAmigos);
            Assert.AreEqual(2, pedidosMensajes);
            Assert.AreEqual(3, phone.MensajesConversacionSocial.Count);
            Assert.AreEqual(1, phone.MensajesConversacionSocial[0].id);
            Assert.AreEqual(3, phone.MensajesConversacionSocial[2].id);
            Assert.AreEqual("Borrador sin perder", phone.ObtenerBorradorSocial(10));
            Assert.AreEqual("Borrador sin perder", phone.TextoInputChatActual);

            // Reconexión con la conversación fuera de vista: solo marca para recargar al abrir.
            phone.ShowHome();
            respuestaMensajes = "{\"messages\":[{\"id\":50,\"from\":10,\"to\":1,\"text\":\"Nuevo tras hueco\",\"created_at\":\"\",\"read\":false,\"client_id\":\"c50\"},{\"id\":51,\"from\":10,\"to\":1,\"text\":\"Ultimo\",\"created_at\":\"\",\"read\":false,\"client_id\":\"c51\"}],\"more\":true}";
            _cliente.ProcesarMensajeWs("{\"t\":\"hello\",\"unread\":2,\"requests\":0}");

            Assert.AreEqual(2, pedidosAmigos);
            Assert.AreEqual(2, pedidosMensajes, "No debe pedir mensajes si la conversación no está a la vista");

            // Al volver a abrirla recarga; como quedó un hueco (more=true y sin solape), deja solo la página nueva.
            phone.AbrirConversacionSocial(10, "Ana");
            Assert.AreEqual(3, pedidosMensajes);
            Assert.AreEqual(2, phone.MensajesConversacionSocial.Count);
            Assert.AreEqual(50, phone.MensajesConversacionSocial[0].id);
            Assert.AreEqual(51, phone.MensajesConversacionSocial[1].id);
        }

        [Test]
        public void LlamadaColgadaAntesDeRinging_NoReviveConRingingNiAcceptedYMandaCallEnd()
        {
            var enviados = new List<string>();
            _cliente.EstablecerConectadoParaPruebas(true);
            _cliente.EnviarWsOverride = json =>
            {
                enviados.Add(json);
                return Task.CompletedTask;
            };

            // El jugador inicia llamada y cuelga antes de que llegue call.ringing.
            _cliente.IniciarLlamadaWs(2, "Ana", "conny");
            Assert.AreEqual(SocialCallState.Llamando, _cliente.LlamadaActual.State);
            _cliente.ColgarLlamadaWs("");
            Assert.AreEqual(SocialCallState.Inactiva, _cliente.LlamadaActual.State);
            enviados.Clear();

            // Llega call.ringing atrasado: no revive y manda call.end con ese id.
            _cliente.ProcesarMensajeWs("{\"t\":\"call.ringing\",\"call\":\"call_tarde\"}");
            Assert.AreEqual(SocialCallState.Inactiva, _cliente.LlamadaActual.State);
            Assert.AreEqual(1, enviados.Count);
            StringAssert.Contains("\"t\":\"call.end\"", enviados[0]);
            StringAssert.Contains("\"call\":\"call_tarde\"", enviados[0]);

            // Llega call.accepted estando inactiva: tampoco revive y manda call.end.
            enviados.Clear();
            _cliente.ProcesarMensajeWs("{\"t\":\"call.accepted\",\"call\":\"call_tarde\"}");
            Assert.AreEqual(SocialCallState.Inactiva, _cliente.LlamadaActual.State);
            Assert.AreEqual(1, enviados.Count);
            StringAssert.Contains("\"t\":\"call.end\"", enviados[0]);
            StringAssert.Contains("\"call\":\"call_tarde\"", enviados[0]);

            // Quien contesta está en Entrante: call.accepted solo activa si coincide el id.
            enviados.Clear();
            _cliente.ProcesarMensajeWs("{\"t\":\"call.incoming\",\"call\":\"call_ok\",\"user_id\":2,\"name\":\"Ana\",\"character_id\":\"conny\"}");
            Assert.AreEqual(SocialCallState.Entrante, _cliente.LlamadaActual.State);

            _cliente.ProcesarMensajeWs("{\"t\":\"call.accepted\",\"call\":\"call_otra\"}");
            Assert.AreEqual(SocialCallState.Entrante, _cliente.LlamadaActual.State);
            Assert.AreEqual(1, enviados.Count);
            StringAssert.Contains("\"t\":\"call.end\"", enviados[0]);

            _cliente.ProcesarMensajeWs("{\"t\":\"call.accepted\",\"call\":\"call_ok\"}");
            Assert.AreEqual(SocialCallState.Activa, _cliente.LlamadaActual.State);
            Assert.AreEqual("call_ok", _cliente.LlamadaActual.CallId);
        }

        [Test]
        public void LlamadaEnCurso_BloqueaNuevaLlamadaYRechazaIncomingConDecline()
        {
            var enviados = new List<string>();
            string ultimoFallo = null;
            _cliente.EstablecerConectadoParaPruebas(true);
            _cliente.EnviarWsOverride = json =>
            {
                enviados.Add(json);
                return Task.CompletedTask;
            };
            _cliente.Fallo += msg => ultimoFallo = msg;

            // Llamada en curso con Ana (id 2).
            _cliente.IniciarLlamadaWs(2, "Ana", "conny");
            Assert.AreEqual(SocialCallState.Llamando, _cliente.LlamadaActual.State);
            Assert.AreEqual(2, _cliente.LlamadaActual.PeerUserId);
            Assert.AreEqual(1, enviados.Count);

            // Intentar iniciar otra llamada no debe pisar los datos y debe avisar.
            _cliente.IniciarLlamadaWs(3, "Bruno", "bruno");
            Assert.AreEqual("Ya hay una llamada en curso.", ultimoFallo);
            Assert.AreEqual(2, _cliente.LlamadaActual.PeerUserId);
            Assert.AreEqual("Ana", _cliente.LlamadaActual.PeerName);
            Assert.AreEqual(1, enviados.Count, "No debe enviar un segundo call.start");

            // Si llega call.incoming mientras hay otra llamada, no la pisa y responde call.decline.
            _cliente.ProcesarMensajeWs("{\"t\":\"call.incoming\",\"call\":\"call_entrante_2\",\"user_id\":4,\"name\":\"Camila\",\"character_id\":\"camila\"}");
            Assert.AreEqual(SocialCallState.Llamando, _cliente.LlamadaActual.State);
            Assert.AreEqual(2, _cliente.LlamadaActual.PeerUserId);
            Assert.AreEqual(2, enviados.Count);
            StringAssert.Contains("\"t\":\"call.decline\"", enviados[1]);
            StringAssert.Contains("\"call\":\"call_entrante_2\"", enviados[1]);
        }
    }
}
