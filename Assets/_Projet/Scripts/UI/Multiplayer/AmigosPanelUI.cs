using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network;
using VillaDelChef.Network.Transport;
using VillaDelChef.Social;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Amigos dentro de la sala del multijugador: conectados, recientes y bloqueados, con tu código arriba.
    /// Vive sobre la ventana de la sala, así que hereda su escala y su área segura.
    /// </summary>
    public sealed class AmigosPanelUI : MonoBehaviour
    {
        public enum Pestana { Amigos, Recientes, Bloqueados }

        public const string SinServidor = "Necesitas conexión con el servidor";

        public static AmigosPanelUI Activo { get; private set; }
        public static bool Abierto => Activo != null;

        public Pestana Actual { get; private set; }

        private static readonly Color Tinta = new Color(0.24f, 0.13f, 0.07f);
        private static readonly Color Crema = new Color(1f, 0.95f, 0.82f);

        private bool _cargando;
        private bool _fallo;
        private bool _suscrito;
        private Text _codigo;
        private Text _aviso;
        private InputField _entrada;
        private RectTransform _lista;
        private readonly Button[] _pestanas = new Button[3];

        public static AmigosPanelUI Abrir(Transform ventana)
        {
            if (Activo != null) Activo.Cerrar();
            var go = new GameObject("AmigosPanel", typeof(RectTransform));
            go.transform.SetParent(ventana, false);
            var panel = go.AddComponent<AmigosPanelUI>();
            Activo = panel;
            panel.Construir();
            EscapeRouter.Register(panel, panel.Cerrar);
            _ = panel.CargarAsync();
            return panel;
        }

        public void Cerrar()
        {
            Desuscribir();
            EscapeRouter.Unregister(this);
            if (Activo == this) Activo = null;
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        private void OnDestroy()
        {
            Desuscribir();
            if (Activo == this) Activo = null;
        }

        private void Update()
        {
            if (!DialogoSocial.Abierto && UIInputFocusGuard.TomarAtras()) Cerrar();
        }

        private void Construir()
        {
            var rt = (RectTransform)transform;
            rt.sizeDelta = new Vector2(1350f, 960f);
            var fondo = Junta3UI.Imagen("Fondo", transform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(1350f, 960f));
            if (fondo.sprite != null) fondo.type = Image.Type.Sliced;
            fondo.raycastTarget = true;
            Junta3UI.Texto("Titulo", transform, "AMIGOS", 48, Crema, new Vector2(0f, 418f), new Vector2(600f, 70f));
            Junta3UI.Boton("CerrarBtn", transform, "X", "danger", new Vector2(610f, 418f), new Vector2(80f, 76f), Cerrar);

            var franja = Hoja("Franja", new Vector2(0f, 326f), new Vector2(1270f, 96f));
            _codigo = Junta3UI.Texto("MiCodigo", franja, "", 28, Tinta, new Vector2(-400f, 0f), new Vector2(430f, 60f));
            Junta3UI.Boton("CopiarBtn", franja, "COPIAR", "success", new Vector2(-98f, 0f), new Vector2(160f, 72f), Copiar);
            _entrada = Campo(franja, new Vector2(190f, 0f), new Vector2(370f, 72f));
            Junta3UI.Boton("AgregarCodigoBtn", franja, "AGREGAR", "primary", new Vector2(500f, 0f), new Vector2(220f, 72f), () => _ = AgregarCodigoAsync());

            for (int i = 0; i < 3; i++)
            {
                var cual = (Pestana)i;
                _pestanas[i] = Junta3UI.Boton("Tab" + cual, transform, "", "secondary", new Vector2(-420f + 420f * i, 232f), new Vector2(400f, 72f), () => Elegir(cual));
            }
            _aviso = Junta3UI.Texto("Aviso", transform, "", 26, Crema, new Vector2(0f, 166f), new Vector2(1250f, 40f));

            var hoja = Hoja("Hoja", new Vector2(0f, -154f), new Vector2(1270f, 590f));
            var vista = Junta3UI.Imagen("Vista", hoja, null, new Color(1f, 1f, 1f, 0f), Vector2.zero, new Vector2(1230f, 550f));
            vista.raycastTarget = true;
            vista.gameObject.AddComponent<RectMask2D>();
            var scroll = vista.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            var contenido = new GameObject("Lista", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contenido.transform.SetParent(vista.transform, false);
            _lista = (RectTransform)contenido.transform;
            _lista.anchorMin = new Vector2(0f, 1f);
            _lista.anchorMax = Vector2.one;
            _lista.pivot = new Vector2(0.5f, 1f);
            _lista.sizeDelta = Vector2.zero;
            var filas = contenido.GetComponent<VerticalLayoutGroup>();
            filas.spacing = 8f;
            filas.childControlHeight = false;
            filas.childForceExpandHeight = false;
            contenido.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = vista.rectTransform;
            scroll.content = _lista;
        }

        private RectTransform Hoja(string nombre, Vector2 lugar, Vector2 medida)
        {
            var hoja = Junta3UI.Imagen(nombre, transform, Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice"), Color.white, lugar, medida);
            if (hoja.sprite != null) hoja.type = Image.Type.Sliced;
            return hoja.rectTransform;
        }

        private static InputField Campo(Transform padre, Vector2 lugar, Vector2 medida)
        {
            var fondo = Junta3UI.Imagen("CampoCodigo", padre, null, new Color(1f, 0.98f, 0.92f), lugar, medida);
            fondo.raycastTarget = true;
            var borde = fondo.gameObject.AddComponent<Outline>();
            borde.effectColor = Tinta;
            borde.effectDistance = new Vector2(3f, -3f);
            var campo = fondo.gameObject.AddComponent<InputField>();
            Vector2 caja = medida - new Vector2(24f, 8f);
            campo.placeholder = Junta3UI.Texto("Ayuda", fondo.rectTransform, "Código de tu amigo", 26, new Color(0.24f, 0.13f, 0.07f, 0.5f), Vector2.zero, caja);
            campo.textComponent = Junta3UI.Texto("Texto", fondo.rectTransform, "", 28, Tinta, Vector2.zero, caja);
            campo.textComponent.supportRichText = false;
            campo.characterLimit = 12;
            return campo;
        }

        public void Elegir(Pestana cual)
        {
            Actual = cual;
            Pintar();
        }

        private void Suscribir(SocialClient cliente)
        {
            if (_suscrito) return;
            cliente.AmistadCambio += Pintar;
            cliente.PresenciaCambio += AlCambiarPresencia;
            cliente.Fallo += Avisar;
            _suscrito = true;
        }

        private void Desuscribir()
        {
            var cliente = SocialClient.ExistingInstance;
            if (!_suscrito || cliente == null) return;
            cliente.AmistadCambio -= Pintar;
            cliente.PresenciaCambio -= AlCambiarPresencia;
            cliente.Fallo -= Avisar;
            _suscrito = false;
        }

        private void AlCambiarPresencia(long userId, bool online) => Pintar();

        private void Avisar(string texto)
        {
            if (_aviso != null) _aviso.text = texto ?? "";
        }

        public async Task CargarAsync()
        {
            if (_cargando) return;
            if (!SocialClient.HayServidorDisponible)
            {
                _fallo = true;
                Pintar();
                return;
            }
            var cliente = SocialClient.Instance;
            Suscribir(cliente);
            EsperaServidor.Forzar();
            cliente.PermitirReconexionTrasBorrado();
            cliente.Conectar();
            if (Application.isPlaying) AvisoSocialUI.EnsureInstalled();
            _cargando = true;
            _fallo = false;
            Pintar();

            var perfil = cliente.CargarPerfilAsync();
            var amigos = cliente.CargarAmigosAsync();
            var ambos = Task.WhenAll(perfil, amigos);
            if (!await EsperaServidor.EnPlazo(ambos))
            {
                // Pasó el plazo: nada se queda cargando; si la respuesta llega después, se muestra.
                _cargando = false;
                _fallo = true;
                if (this != null) Pintar();
            }
            await ambos;
            _cargando = false;
            _fallo = !amigos.Result.Ok;
            if (this == null) return;
            Pintar();
            if (_fallo) return;
            await Task.WhenAll(cliente.CargarRecientesAsync(), cliente.CargarBloqueadosAsync());
            if (this != null) Pintar();
        }

        private void Reintentar()
        {
            EsperaServidor.Forzar();
            if (SocialClient.HayServidorDisponible) SocialClient.Instance.Reintentar();
            _ = CargarAsync();
        }

        public void Pintar()
        {
            if (this == null || _lista == null) return;
            for (int i = _lista.childCount - 1; i >= 0; i--)
            {
                var hijo = _lista.GetChild(i).gameObject;
                hijo.transform.SetParent(null, false);
                if (Application.isPlaying) Destroy(hijo);
                else DestroyImmediate(hijo);
            }

            var cliente = SocialClient.HayServidorDisponible ? SocialClient.Instance : null;
            string codigo = cliente != null && cliente.MiPerfil != null ? cliente.MiPerfil.code : "";
            _codigo.text = string.IsNullOrEmpty(codigo) ? "Tu código: ..." : "Tu código: " + codigo;
            Rotular(Pestana.Amigos, "AMIGOS", cliente != null ? cliente.Amigos.Count : 0);
            Rotular(Pestana.Recientes, "RECIENTES", cliente != null ? cliente.Recientes.Count : 0);
            Rotular(Pestana.Bloqueados, "BLOQUEADOS", cliente != null ? cliente.Bloqueados.Count : 0);

            if (cliente == null || _fallo)
            {
                var fila = Fila("SinServidor", SinServidor, "");
                Boton(fila, "ReintentarBtn", "REINTENTAR", "primary", 0, Reintentar);
                return;
            }
            if (_cargando)
            {
                Fila("Cargando", "Cargando...", "");
                return;
            }
            if (Actual == Pestana.Amigos) PintarAmigos(cliente);
            else if (Actual == Pestana.Recientes) PintarRecientes(cliente);
            else PintarBloqueados(cliente);
        }

        private void Rotular(Pestana cual, string rotulo, int cantidad)
        {
            var boton = _pestanas[(int)cual];
            boton.GetComponentInChildren<Text>().text = cantidad > 0 ? $"{rotulo} ({cantidad})" : rotulo;
            if (boton.targetGraphic is Image fondo)
                fondo.sprite = Resources.Load<Sprite>($"UI/Buttons/ui_button_{(Actual == cual ? "primary" : "secondary")}_9slice");
        }

        /// <summary>Código de la sala propia por internet a la que todavía se puede invitar.</summary>
        private static string SalaParaInvitar(out string modo)
        {
            modo = "";
            var red = MultiplayerManager.Existente;
            if (red == null || !red.EsOnline || red.Role != NetworkRole.Host || red.IsConnected || string.IsNullOrEmpty(red.OnlineCode)) return "";
            modo = red.ActiveMode.ToString();
            return red.OnlineCode;
        }

        private void PintarAmigos(SocialClient cliente)
        {
            foreach (var pedido in cliente.SolicitudesEntrantes.ToList())
            {
                long id = pedido.id;
                var fila = Fila("Solicitud_" + id, Nombre(pedido.name), "Te quiere agregar");
                Boton(fila, "AceptarBtn", "ACEPTAR", "success", 1, () => _ = Hacer(cliente.AceptarSolicitudAsync(id), "¡Ahora son amigos!"));
                Boton(fila, "RechazarBtn", "RECHAZAR", "danger", 0, () => _ = Hacer(cliente.RechazarOCancelarSolicitudAsync(id), "Solicitud rechazada."));
            }

            string sala = SalaParaInvitar(out string modo);
            foreach (var amigo in cliente.Amigos.OrderByDescending(a => a.online).ThenBy(a => a.name, StringComparer.CurrentCultureIgnoreCase).ToList())
            {
                long id = amigo.user_id;
                string nombre = Nombre(amigo.name);
                var fila = Fila("Amigo_" + id, nombre, (amigo.online ? "En línea" : "Desconectado") + " · Nivel " + Mathf.Max(1, amigo.level));
                if (amigo.online && sala.Length > 0)
                    Boton(fila, "InvitarBtn", "INVITAR", "success", 2, () =>
                        Avisar(cliente.Invitar(id, sala, modo) ? "Invitación enviada a " + nombre + "." : SinServidor + "."));
                Boton(fila, "EliminarBtn", "ELIMINAR", "secondary", 1, () => DialogoSocial.Confirmar("¿Eliminar a " + nombre + "?",
                    DialogoSocial.TextoEliminar, "ELIMINAR", () => _ = Hacer(cliente.EliminarAmigoAsync(id), "Amigo eliminado.")));
                BotonBloquear(fila, cliente, id, nombre, 0);
            }
            if (cliente.Amigos.Count == 0 && cliente.SolicitudesEntrantes.Count == 0)
                Fila("Vacio", "Todavía no tienes amigos.", "Comparte tu código o agrega a alguien de Recientes.");
            else if (sala.Length == 0)
                Fila("AyudaInvitar", "Para invitar, crea una sala por internet.", "");
        }

        private void PintarRecientes(SocialClient cliente)
        {
            foreach (var reciente in cliente.Recientes.ToList())
            {
                long id = reciente.user_id;
                string nombre = Nombre(reciente.name);
                string relacion = cliente.RelacionCon(id);
                string estado = relacion == "amigos" ? "Ya son amigos" : relacion == "pendiente_enviada" ? "Solicitud enviada" : "Nivel " + Mathf.Max(1, reciente.level);
                var fila = Fila("Reciente_" + id, nombre, estado);
                if (relacion == "ninguna" || relacion == "pendiente_recibida")
                    Boton(fila, "AgregarBtn", relacion == "ninguna" ? "AGREGAR" : "ACEPTAR", "success", 1,
                        () => _ = Hacer(cliente.AgregarPorIdAsync(id), "Listo, solicitud enviada."));
                BotonBloquear(fila, cliente, id, nombre, 0);
            }
            if (cliente.Recientes.Count == 0) Fila("Vacio", "Todavía no juegas con nadie por internet.", "");
        }

        private void PintarBloqueados(SocialClient cliente)
        {
            foreach (var bloqueado in cliente.Bloqueados.ToList())
            {
                long id = bloqueado.user_id;
                var fila = Fila("Bloqueado_" + id, Nombre(bloqueado.name), "");
                Boton(fila, "DesbloquearBtn", "DESBLOQUEAR", "primary", 0, () => _ = Hacer(cliente.DesbloquearUsuarioAsync(id), "Desbloqueado."));
            }
            if (cliente.Bloqueados.Count == 0) Fila("Vacio", "No tienes a nadie bloqueado.", "");
        }

        private void BotonBloquear(RectTransform fila, SocialClient cliente, long id, string nombre, int puesto) =>
            Boton(fila, "BloquearBtn", "BLOQUEAR", "danger", puesto, () => DialogoSocial.Confirmar("¿Bloquear a " + nombre + "?",
                DialogoSocial.TextoBloquear, "BLOQUEAR", () => _ = Hacer(cliente.BloquearUsuarioAsync(id), "Bloqueado.")));

        private async Task Hacer<T>(Task<SocialHttpResult<T>> pedido, string bien)
        {
            Avisar("Un momento...");
            if (!await EsperaServidor.EnPlazo(pedido) && this != null) Avisar(EsperaServidor.Mensaje + ".");
            var res = await pedido;
            if (this == null) return;
            Avisar(res.Ok ? bien : string.IsNullOrEmpty(res.ErrorDetail) ? SinServidor + "." : res.ErrorDetail);
            Pintar();
        }

        private async Task AgregarCodigoAsync()
        {
            string codigo = SocialClient.NormalizarCodigoAmigo(_entrada.text);
            if (codigo.Length < 4)
            {
                Avisar("Escribe un código de amigo válido.");
                return;
            }
            if (!SocialClient.HayServidorDisponible)
            {
                Avisar(SinServidor + ".");
                return;
            }
            await Hacer(SocialClient.Instance.EnviarSolicitudAsync(codigo), "Listo, solicitud enviada.");
        }

        private void Copiar()
        {
            var cliente = SocialClient.ExistingInstance;
            if (cliente == null || cliente.MiPerfil == null || string.IsNullOrEmpty(cliente.MiPerfil.code))
            {
                Avisar("Todavía estamos cargando tu código.");
                return;
            }
            GUIUtility.systemCopyBuffer = cliente.MiPerfil.code;
            Avisar("Código copiado.");
        }

        private static string Nombre(string nombre) => string.IsNullOrWhiteSpace(nombre) ? "Chef" : nombre;

        private RectTransform Fila(string nombre, string titulo, string detalle)
        {
            var fila = Junta3UI.Imagen(nombre, _lista, null, new Color(1f, 0.98f, 0.92f, 0.85f), Vector2.zero, new Vector2(0f, 92f));
            bool sola = detalle.Length == 0;
            var t = Junta3UI.Texto("Nombre", fila.rectTransform, titulo, 28, Tinta, new Vector2(-300f, sola ? 0f : 17f), new Vector2(590f, 40f));
            t.alignment = TextAnchor.MiddleLeft;
            t.supportRichText = false;
            if (!sola) Junta3UI.Texto("Detalle", fila.rectTransform, detalle, 24, Tinta, new Vector2(-300f, -21f), new Vector2(590f, 34f)).alignment = TextAnchor.MiddleLeft;
            return fila.rectTransform;
        }

        /// <summary><paramref name="puesto"/> cuenta desde la derecha.</summary>
        private static void Boton(RectTransform fila, string nombre, string rotulo, string estilo, int puesto, UnityEngine.Events.UnityAction accion) =>
            Junta3UI.Boton(nombre, fila, rotulo, estilo, new Vector2(490f - 214f * puesto, 0f), new Vector2(204f, 76f), accion);
    }
}
