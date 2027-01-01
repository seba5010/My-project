#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Network;
using VillaDelChef.UI.Multiplayer;
using VillaDelChef.Social;
using VillaDelChef.UI;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Recorrido automático de revisión social entre dos copias contra el mismo servidor.
    /// Argumentos: -qaSocial crear|entrar -qaCodigo RUTA -qaDir CARPETA.
    /// </summary>
    public static class QaSocial
    {
        private const float TimeoutCorto = 15f;
        private const float TimeoutMedio = 30f;
        private const float TimeoutLargo = 60f;

        private const string MensajeLargoRespuesta =
            "¡Hola! Recibí tus mensajes perfecto con el teléfono cerrado y también se vio el aviso arriba. " +
            "Aquí te dejo una respuesta larga con tildes, signos de exclamación y varias líneas para comprobar " +
            "que el chat baja solo al final y se lee cómodo en la pantalla de Villa del Chef.";

        public static IEnumerator Ejecutar(string dir)
        {
            if (string.IsNullOrEmpty(dir)) dir = Arg("-qaDir");
            string papel = (Arg("-qaSocial") ?? "").Trim().ToLowerInvariant();
            string archivo = Arg("-qaCodigo") ?? "";
            int fotoIdx = 0;

            void Foto(string nombre)
            {
                if (string.IsNullOrEmpty(dir)) return;
                try
                {
                    Directory.CreateDirectory(dir);
                    QaCaptura.Guardar(Path.Combine(dir, $"social_{papel}_{fotoIdx++:00}_{nombre}.png"));
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[QA social] No se pudo guardar captura {nombre}: {ex.Message}");
                }
            }

            IEnumerator Capturar(string nombre, float espera = 0.45f)
            {
                if (espera > 0f) yield return new WaitForSecondsRealtime(espera);
                Foto(nombre);
                yield return null;
                yield return null;
            }

            try
            {
                yield return new WaitForSecondsRealtime(2.5f);
                if (TutorialManager.Instance != null) TutorialManager.Instance.SkipTutorial();
                yield return new WaitForSecondsRealtime(0.8f);

                if (!SocialClient.HayServidorDisponible)
                {
                    Paso("servidor_disponible", false, "Sin URL de servidor configurada");
                    yield break;
                }

                PhoneUIController phone = PhoneUIController.EnsureInstalled();
                AvisoSocialUI aviso = AvisoSocialUI.EnsureInstalled();
                AvisoSocialUI.Silenciados = false;
                SocialClient cliente = SocialClient.Instance;
                cliente.ReiniciarContadoresAudio();
                _ = LlamadaVoz.Instance;

                if (phone == null)
                {
                    Paso("telefono_instalado", false, "PhoneUIController nulo");
                    yield break;
                }

                if (papel == "crear")
                {
                    yield return FlujoCrear(phone, aviso, cliente, archivo, Capturar);
                    yield return SalasCrear(cliente, archivo, Capturar);
                }
                else if (papel == "entrar")
                {
                    yield return FlujoEntrar(phone, cliente, archivo, Capturar);
                    yield return SalasEntrar(phone, aviso, cliente, archivo, Capturar);
                }
                else
                {
                    Paso("parametro_papel", false, "Valor no reconocido: " + papel);
                }
            }
            finally
            {
                if (LlamadaVoz.ExistingInstance != null && LlamadaVoz.ExistingInstance.EnLlamada)
                {
                    LlamadaVoz.ExistingInstance.Colgar();
                }

                SocialClient c = SocialClient.ExistingInstance;
                int enviadas = c != null ? c.TramasAudioEnviadas : 0;
                int recibidas = c != null ? c.TramasAudioRecibidas : 0;
                bool sinMicro = LlamadaVoz.ExistingInstance != null && LlamadaVoz.ExistingInstance.SinMicrofono;
                Debug.Log($"[QA social] audio ({papel}): tramas enviadas={enviadas}, tramas recibidas={recibidas}, sin_microfono={sinMicro}");
                Debug.Log("[QA social] FIN");
            }
        }

        private static IEnumerator FlujoCrear(
            PhoneUIController phone,
            AvisoSocialUI aviso,
            SocialClient cliente,
            string archivo,
            Func<string, float, IEnumerator> capturar)
        {
            bool mensajeRecibido = false;
            long mensajeDesdeId = 0;
            void AlMensaje(SocialMessage m, string _)
            {
                if (m == null) return;
                long miId = cliente.MiPerfil != null ? cliente.MiPerfil.user_id : 0;
                if (miId > 0 && m.@from == miId) return;
                mensajeRecibido = true;
                mensajeDesdeId = m.@from;
            }

            cliente.MensajeRecibido += AlMensaje;
            try
            {
                // 1. Abre Amigos y espera el perfil
                phone.OpenToView(PhoneUIController.View.Amigos);
                bool perfilOk = false;
                yield return EsperarPerfilYConexion(cliente, true, TimeoutMedio, ok => perfilOk = ok);
                Paso("abrir_amigos_y_perfil", perfilOk, perfilOk ? cliente.MiPerfil.code : "Tiempo agotado esperando perfil");
                if (!perfilOk) yield break;

                // 2. Escribe su código en el archivo
                bool codigoEscrito = false;
                string errArchivo = "";
                try
                {
                    if (string.IsNullOrEmpty(archivo)) throw new InvalidOperationException("Falta argumento -qaCodigo");
                    string carpeta = Path.GetDirectoryName(archivo);
                    if (!string.IsNullOrEmpty(carpeta)) Directory.CreateDirectory(carpeta);
                    File.WriteAllText(archivo, cliente.MiPerfil.code);
                    codigoEscrito = true;
                }
                catch (Exception ex)
                {
                    errArchivo = ex.Message;
                }
                Paso("escribir_codigo", codigoEscrito, codigoEscrito ? archivo : errArchivo);
                if (!codigoEscrito) yield break;

                // 3. Espera la solicitud (hasta 60 s) y saca foto
                bool solicitudLlego = false;
                float proximoRefresco = Time.realtimeSinceStartup + 5f;
                float finSol = Time.realtimeSinceStartup + TimeoutLargo;
                while (Time.realtimeSinceStartup < finSol)
                {
                    if (cliente.SolicitudesEntrantes.Count > 0)
                    {
                        solicitudLlego = true;
                        break;
                    }
                    if (Time.realtimeSinceStartup >= proximoRefresco)
                    {
                        proximoRefresco = Time.realtimeSinceStartup + 5f;
                        _ = cliente.CargarAmigosAsync();
                    }
                    yield return null;
                }
                if (solicitudLlego)
                {
                    phone.ShowAmigos();
                    yield return capturar("solicitud", 0.5f);
                }
                Paso("esperar_solicitud", solicitudLlego);
                if (!solicitudLlego) yield break;

                // 4. Acepta la solicitud y cierra el teléfono
                SocialFriendRequest req = cliente.SolicitudesEntrantes[0];
                long amigoId = req.user_id;
                string amigoNombre = req.name;
                bool aceptadaOk = false;
                yield return EsperarTarea(cliente.AceptarSolicitudAsync(req.id), TimeoutCorto, (done, res) =>
                {
                    aceptadaOk = done && res != null && res.Ok;
                    if (aceptadaOk && res.Data != null && res.Data.friend != null)
                    {
                        amigoId = res.Data.friend.user_id;
                        amigoNombre = res.Data.friend.name;
                    }
                });
                phone.ForceClosePhone();
                Paso("aceptar_solicitud", aceptadaOk);
                if (!aceptadaOk) yield break;

                // 5. Espera un mensaje con el teléfono cerrado y saca foto del aviso
                bool avisoOk = false;
                yield return EsperarHasta(
                    () => mensajeRecibido && aviso != null && aviso.AvisoVisible,
                    TimeoutLargo,
                    ok => avisoOk = ok);
                if (avisoOk)
                {
                    yield return capturar("aviso_mensaje", 0.25f);
                }
                else if (mensajeRecibido)
                {
                    yield return capturar("aviso_mensaje_tardio", 0.2f);
                }
                Paso("esperar_mensaje_y_aviso", avisoOk, mensajeRecibido && !avisoOk ? "Llegó mensaje pero no se vio el aviso" : "");

                if (amigoId <= 0 && mensajeDesdeId > 0) amigoId = mensajeDesdeId;

                // 6. Abre la conversación y saca foto
                phone.AbrirConversacionSocial(amigoId, amigoNombre);
                bool chatCargado = false;
                yield return EsperarHasta(
                    () => phone.ConversacionSocialCargadaId == amigoId && phone.MensajesConversacionSocial.Count > 0,
                    TimeoutCorto,
                    ok => chatCargado = ok);
                yield return capturar("conversacion", 0.5f);
                Paso("abrir_conversacion", chatCargado, $"mensajes={phone.MensajesConversacionSocial.Count}");

                // 7. Responde con un mensaje largo
                bool enviadoOk = false;
                yield return EsperarTarea(phone.EnviarMensajeSocialAsync(amigoId, MensajeLargoRespuesta), TimeoutCorto, (done, _) =>
                {
                    enviadoOk = done && ContieneMensajeTexto(phone, MensajeLargoRespuesta);
                });
                yield return capturar("respuesta_larga", 0.4f);
                Paso("responder_mensaje_largo", enviadoOk);

                // 8. Espera llamada entrante, saca foto de la tarjeta y contesta
                bool llamadaEntrante = false;
                yield return EsperarHasta(
                    () => cliente.LlamadaActual.State == SocialCallState.Entrante && aviso != null && aviso.LlamadaVisible,
                    TimeoutLargo,
                    ok => llamadaEntrante = ok);
                if (llamadaEntrante)
                {
                    yield return capturar("tarjeta_llamada", 0.3f);
                }
                Paso("recibir_llamada_y_foto", llamadaEntrante);
                if (!llamadaEntrante) yield break;

                bool contestada = LlamadaVoz.Instance.ContestarLlamada(out string errContestar);
                bool activaOk = false;
                if (contestada)
                {
                    yield return EsperarHasta(
                        () => cliente.LlamadaActual.State == SocialCallState.Activa,
                        TimeoutCorto,
                        ok => activaOk = ok);
                }
                Paso("contestar_llamada", contestada && activaOk, errContestar);
                if (!activaOk) yield break;

                // 9. Mantiene la llamada hasta que el otro cuelgue (con tiempo límite)
                bool colgadaOk = false;
                yield return EsperarHasta(
                    () => cliente.LlamadaActual.State != SocialCallState.Activa,
                    25f,
                    ok => colgadaOk = ok);
                Paso("esperar_fin_llamada", colgadaOk);
            }
            finally
            {
                cliente.MensajeRecibido -= AlMensaje;
            }
        }

        private static IEnumerator FlujoEntrar(
            PhoneUIController phone,
            SocialClient cliente,
            string archivo,
            Func<string, float, IEnumerator> capturar)
        {
            long amigoId = 0;
            bool respuestaRecibida = false;
            void AlMensaje(SocialMessage m, string _)
            {
                if (m == null) return;
                if (amigoId > 0 && m.@from == amigoId) respuestaRecibida = true;
            }

            cliente.MensajeRecibido += AlMensaje;
            try
            {
                // 1. Espera el archivo con el código de amigo
                string codigo = "";
                bool archivoOk = false;
                float finArch = Time.realtimeSinceStartup + TimeoutLargo;
                while (Time.realtimeSinceStartup < finArch)
                {
                    if (!string.IsNullOrEmpty(archivo) && File.Exists(archivo))
                    {
                        try
                        {
                            string limpio = SocialClient.NormalizarCodigoAmigo(File.ReadAllText(archivo));
                            if (limpio.Length >= 4)
                            {
                                codigo = limpio;
                                archivoOk = true;
                                break;
                            }
                        }
                        catch (IOException) { }
                    }
                    yield return null;
                }
                Paso("esperar_archivo_codigo", archivoOk, archivoOk ? codigo : "No apareció el archivo de código");
                if (!archivoOk) yield break;

                // 2. Abre Amigos, espera conexión y agrega el código
                phone.OpenToView(PhoneUIController.View.Amigos);
                bool conectadoOk = false;
                yield return EsperarPerfilYConexion(cliente, false, TimeoutMedio, ok => conectadoOk = ok);

                bool solicitudEnviada = false;
                string errSolicitud = "";
                if (conectadoOk)
                {
                    yield return EsperarTarea(cliente.EnviarSolicitudAsync(codigo), TimeoutCorto, (done, res) =>
                    {
                        solicitudEnviada = done && res != null && res.Ok;
                        if (!solicitudEnviada && res != null) errSolicitud = res.ErrorDetail;
                    });
                }
                else
                {
                    errSolicitud = "Sin conexión con el servidor";
                }
                Paso("agregar_codigo", solicitudEnviada, errSolicitud);
                if (!solicitudEnviada) yield break;

                // 3. Espera quedar de amigo
                bool amigoOk = false;
                float proximoRefresco = Time.realtimeSinceStartup + 5f;
                float finAmigo = Time.realtimeSinceStartup + TimeoutLargo;
                while (Time.realtimeSinceStartup < finAmigo)
                {
                    if (cliente.Amigos.Count > 0)
                    {
                        amigoOk = true;
                        break;
                    }
                    if (Time.realtimeSinceStartup >= proximoRefresco)
                    {
                        proximoRefresco = Time.realtimeSinceStartup + 5f;
                        _ = cliente.CargarAmigosAsync();
                    }
                    yield return null;
                }
                Paso("esperar_amistad", amigoOk);
                if (!amigoOk) yield break;

                SocialProfile amigo = cliente.Amigos[0];
                amigoId = amigo.user_id;
                string amigoNombre = amigo.name;
                string amigoChar = amigo.character_id;

                // 4. Saca foto de la lista y del perfil
                phone.ShowAmigos();
                yield return capturar("lista_amigos", 0.5f);
                phone.ShowAmigoPerfil(amigoId);
                yield return capturar("perfil_amigo", 0.5f);
                Paso("fotos_lista_y_perfil", true);

                // 5. Abre conversación y manda dos mensajes
                phone.ShowConversacion(amigoId);
                yield return new WaitForSecondsRealtime(0.5f);

                const string msg1 = "¡Hola chef! Probando los mensajes en Villa del Chef.";
                const string msg2 = "¿Te llegó el aviso con el teléfono cerrado?";
                int enviados = 0;
                yield return EsperarTarea(
                    phone.EnviarMensajeSocialAsync(amigoId, msg1),
                    TimeoutCorto,
                    (done, _) => { if (done && ContieneMensajeTexto(phone, msg1)) enviados++; });
                yield return new WaitForSecondsRealtime(1.0f);

                yield return EsperarTarea(
                    phone.EnviarMensajeSocialAsync(amigoId, msg2),
                    TimeoutCorto,
                    (done, _) => { if (done && ContieneMensajeTexto(phone, msg2)) enviados++; });
                Paso("mandar_dos_mensajes", enviados == 2, $"enviados={enviados}");

                // 6. Espera la respuesta y saca foto de la conversación
                bool llegoRespuesta = false;
                yield return EsperarHasta(() => respuestaRecibida, TimeoutLargo, ok => llegoRespuesta = ok);
                yield return capturar("conversacion", 0.5f);
                Paso("esperar_respuesta_y_foto", llegoRespuesta);

                // 7. Llama, espera que contesten y saca foto
                bool inicioLlamada = LlamadaVoz.Instance.IniciarLlamada(amigoId, amigoNombre, amigoChar, out string errCall);
                bool contestadaOk = false;
                if (inicioLlamada)
                {
                    yield return EsperarHasta(
                        () => cliente.LlamadaActual.State == SocialCallState.Activa,
                        45f,
                        ok => contestadaOk = ok);
                }
                if (contestadaOk)
                {
                    phone.ShowAmigoPerfil(amigoId);
                    yield return capturar("llamada_activa", 0.5f);
                }
                Paso("llamar_y_esperar_contesten", inicioLlamada && contestadaOk, errCall);

                // 8. Habla 5 s y cuelga
                if (contestadaOk)
                {
                    yield return new WaitForSecondsRealtime(5f);
                    LlamadaVoz.Instance.Colgar();
                    bool colgoOk = false;
                    yield return EsperarHasta(
                        () => cliente.LlamadaActual.State == SocialCallState.Inactiva,
                        TimeoutCorto,
                        ok => colgoOk = ok);
                    Paso("hablar_5s_y_colgar", colgoOk);
                }
                else
                {
                    LlamadaVoz.Instance.Colgar();
                    Paso("hablar_5s_y_colgar", false, "La llamada no llegó a activarse");
                }

                // 9. Bloquea al amigo y saca foto de Bloqueados
                bool bloqueoOk = false;
                yield return EsperarTarea(cliente.BloquearUsuarioAsync(amigoId), TimeoutCorto, (done, res) =>
                {
                    bloqueoOk = done && res != null && res.Ok;
                });
                if (bloqueoOk)
                {
                    yield return EsperarTarea(cliente.CargarBloqueadosAsync(), TimeoutCorto, (_, __) => { });
                    phone.ShowBloqueados();
                    yield return capturar("bloqueados", 0.5f);
                }
                Paso("bloquear_y_foto_bloqueados", bloqueoOk && cliente.Bloqueados.Count > 0, $"bloqueados={cliente.Bloqueados.Count}");
            }
            finally
            {
                cliente.MensajeRecibido -= AlMensaje;
            }
        }

        // ---------- Amigos desde el multijugador ----------

        private static IEnumerator EsperarArchivo(string ruta, Action<string> resultado)
        {
            string texto = null;
            yield return EsperarHasta(() => File.Exists(ruta) && (texto = File.ReadAllText(ruta).Trim()).Length > 0, TimeoutLargo, _ => { });
            resultado(texto ?? "");
        }

        private static IEnumerator AbrirSala(string archivoSala)
        {
            MultiplayerManager red = MultiplayerManager.Instance;
            red.DisconnectSession();
            red.HostOnline(MultiplayerGameMode.Coop);
            bool lista = false;
            yield return EsperarHasta(() => !string.IsNullOrEmpty(red.OnlineCode), TimeoutMedio, ok => lista = ok);
            if (lista && archivoSala != null) File.WriteAllText(archivoSala, red.OnlineCode);
            Paso("crear_sala", lista);
        }

        private static IEnumerator SalasCrear(SocialClient cliente, string archivo, Func<string, float, IEnumerator> capturar)
        {
            if (string.IsNullOrEmpty(archivo)) yield break;
            foreach (string sufijo in new[] { ".sala", ".sala2", ".rechazado" }) File.Delete(archivo + sufijo);
            Network.Modes.ChefVsChefController.QaPlaytestUnlockEnabled = true;
            MultiplayerManager red = MultiplayerManager.Instance;

            yield return EsperarArchivo(archivo + ".desbloqueado", _ => { });
            File.Delete(archivo + ".desbloqueado");

            // Sala compartida: desde aquí los dos quedan en Recientes.
            yield return AbrirSala(archivo + ".sala");
            yield return EsperarHasta(() => red.UltimoRivalId > 0, TimeoutLargo, ok => Paso("compartir_sala", ok));
            long rival = red.UltimoRivalId;
            yield return EsperarHasta(() => !red.IsConnected, TimeoutMedio, _ => { });

            float refresco = 0f;
            yield return EsperarHasta(() =>
            {
                if (Time.realtimeSinceStartup >= refresco) { refresco = Time.realtimeSinceStartup + 3f; _ = cliente.CargarAmigosAsync(); }
                return cliente.SolicitudesEntrantes.Count > 0;
            }, TimeoutLargo, ok => Paso("solicitud_desde_recientes", ok));
            if (cliente.SolicitudesEntrantes.Count > 0)
                yield return EsperarTarea(cliente.AceptarSolicitudAsync(cliente.SolicitudesEntrantes[0].id), TimeoutCorto, (done, res) => Paso("aceptar_reciente", done && res.Ok));

            yield return AbrirSala(null);
            yield return new WaitForSecondsRealtime(1f);
            Paso("invitar", cliente.Invitar(rival, red.OnlineCode, red.ActiveMode.ToString()));
            yield return EsperarHasta(() => red.IsConnected, TimeoutLargo, ok => Paso("invitado_entra", ok));
            yield return new WaitForSecondsRealtime(1f);
            red.DisconnectSession();

            yield return EsperarTarea(cliente.EliminarAmigoAsync(rival), TimeoutCorto, (done, res) => Paso("eliminar_amigo", done && res.Ok));
            yield return EsperarTarea(cliente.BloquearUsuarioAsync(rival), TimeoutCorto, (done, res) => Paso("bloquear_reciente", done && res.Ok));
            yield return AbrirSala(archivo + ".sala2");
            yield return EsperarArchivo(archivo + ".rechazado", _ => { });
            red.DisconnectSession();

            var lobby = MultiplayerLobbyUI.ShowLobby();
            var panel = AmigosPanelUI.Abrir(lobby.windowTransform);
            yield return new WaitForSecondsRealtime(2f);
            panel.Elegir(AmigosPanelUI.Pestana.Bloqueados);
            yield return capturar("panel_bloqueados", 0.5f);
            yield return EsperarTarea(cliente.DesbloquearUsuarioAsync(rival), TimeoutCorto, (done, res) => Paso("desbloquear", done && res.Ok));
            lobby.Hide();
        }

        private static IEnumerator SalasEntrar(
            PhoneUIController phone,
            AvisoSocialUI aviso,
            SocialClient cliente,
            string archivo,
            Func<string, float, IEnumerator> capturar)
        {
            if (string.IsNullOrEmpty(archivo)) yield break;
            Network.Modes.ChefVsChefController.QaPlaytestUnlockEnabled = true;
            MultiplayerManager red = MultiplayerManager.Instance;
            phone.ForceClosePhone();

            yield return EsperarTarea(cliente.CargarBloqueadosAsync(), TimeoutCorto, (_, __) => { });
            if (cliente.Bloqueados.Count > 0)
                yield return EsperarTarea(cliente.DesbloquearUsuarioAsync(cliente.Bloqueados[0].user_id), TimeoutCorto, (done, res) => Paso("desbloquear_previo", done && res.Ok));
            File.WriteAllText(archivo + ".desbloqueado", "1");

            string sala = "";
            yield return EsperarArchivo(archivo + ".sala", t => sala = t);
            red.JoinOnline(sala);
            yield return EsperarHasta(() => red.UltimoRivalId > 0, TimeoutMedio, ok => Paso("entrar_a_sala", ok));
            long rival = red.UltimoRivalId;
            yield return new WaitForSecondsRealtime(1f);
            red.DisconnectSession();

            var lobby = MultiplayerLobbyUI.ShowLobby();
            var panel = AmigosPanelUI.Abrir(lobby.windowTransform);
            yield return new WaitForSecondsRealtime(2f);
            panel.Elegir(AmigosPanelUI.Pestana.Recientes);
            yield return capturar("panel_recientes", 0.5f);
            yield return EsperarTarea(cliente.AgregarPorIdAsync(rival), TimeoutCorto, (done, res) => Paso("agregar_desde_recientes", done && res.Ok));
            lobby.Hide();

            yield return EsperarHasta(() => aviso.InvitacionVisible, TimeoutLargo, ok => Paso("ver_invitacion", ok));
            yield return capturar("invitacion", 0.3f);
            aviso.AceptarInvitacion();
            yield return EsperarHasta(() => red.IsConnected, TimeoutMedio, ok => Paso("unirse_por_invitacion", ok));
            yield return EsperarHasta(() => !red.IsConnected, TimeoutMedio, _ => { });

            bool rechazada = false;
            void AlError(string _) => rechazada = true;
            yield return EsperarArchivo(archivo + ".sala2", t => sala = t);
            red.OnOnlineError += AlError;
            red.JoinOnline(sala);
            yield return EsperarHasta(() => rechazada, TimeoutMedio, ok => Paso("sala_rechazada", ok));
            red.OnOnlineError -= AlError;
            yield return capturar("sala_rechazada", 0.5f);
            File.WriteAllText(archivo + ".rechazado", "1");
        }

        private static IEnumerator EsperarPerfilYConexion(SocialClient cliente, bool exigirCodigo, float limiteSegundos, Action<bool> resultado)
        {
            float fin = Time.realtimeSinceStartup + limiteSegundos;
            float proximoReintento = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < fin)
            {
                bool listo = cliente != null && cliente.EstaConectado && cliente.MiPerfil != null
                    && (!exigirCodigo || !string.IsNullOrEmpty(cliente.MiPerfil.code));
                if (listo)
                {
                    resultado?.Invoke(true);
                    yield break;
                }
                if (cliente != null && Time.realtimeSinceStartup >= proximoReintento)
                {
                    proximoReintento = Time.realtimeSinceStartup + 5f;
                    if (!cliente.EstaConectado && !cliente.EstaConectando) cliente.Conectar();
                    if (cliente.MiPerfil == null || (exigirCodigo && string.IsNullOrEmpty(cliente.MiPerfil.code)))
                    {
                        _ = cliente.CargarPerfilAsync();
                    }
                }
                yield return null;
            }
            resultado?.Invoke(false);
        }

        private static bool ContieneMensajeTexto(PhoneUIController phone, string texto)
        {
            if (phone == null || string.IsNullOrEmpty(texto)) return false;
            var lista = phone.MensajesConversacionSocial;
            for (int i = 0; i < lista.Count; i++)
            {
                if (lista[i] != null && string.Equals(lista[i].text, texto, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        private static IEnumerator EsperarHasta(Func<bool> condicion, float limiteSegundos, Action<bool> resultado)
        {
            float fin = Time.realtimeSinceStartup + limiteSegundos;
            while (Time.realtimeSinceStartup < fin)
            {
                bool listo = false;
                try { listo = condicion(); }
                catch (Exception) { }
                if (listo)
                {
                    resultado?.Invoke(true);
                    yield break;
                }
                yield return null;
            }
            resultado?.Invoke(false);
        }

        private static IEnumerator EsperarTarea<T>(Task<T> tarea, float limiteSegundos, Action<bool, T> alTerminar)
        {
            float fin = Time.realtimeSinceStartup + limiteSegundos;
            while (tarea != null && !tarea.IsCompleted && Time.realtimeSinceStartup < fin)
            {
                yield return null;
            }
            if (tarea != null && tarea.IsCompleted && !tarea.IsFaulted && !tarea.IsCanceled)
            {
                alTerminar?.Invoke(true, tarea.Result);
            }
            else
            {
                alTerminar?.Invoke(false, default);
            }
        }

        private static IEnumerator EsperarTarea(Task tarea, float limiteSegundos, Action<bool, bool> alTerminar)
        {
            float fin = Time.realtimeSinceStartup + limiteSegundos;
            while (tarea != null && !tarea.IsCompleted && Time.realtimeSinceStartup < fin)
            {
                yield return null;
            }
            bool ok = tarea != null && tarea.IsCompleted && !tarea.IsFaulted && !tarea.IsCanceled;
            alTerminar?.Invoke(ok, ok);
        }

        private static void Paso(string nombre, bool ok, string detalle = "")
        {
            string estado = ok ? "OK" : "FALLA";
            if (string.IsNullOrEmpty(detalle))
                Debug.Log($"[QA social] paso {nombre}: {estado}");
            else
                Debug.Log($"[QA social] paso {nombre}: {estado} ({detalle})");
        }

        private static string Arg(string name)
        {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            return QaLaunchOptions.Arg(name);
#else
            string[] args = System.Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
#endif
        }
    }
}
#endif
