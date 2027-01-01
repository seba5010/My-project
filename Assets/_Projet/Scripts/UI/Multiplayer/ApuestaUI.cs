using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Pantalla para acordar la apuesta antes del VS. Los dos ven el mismo monto; la partida parte cuando los dos aceptan.
    /// </summary>
    [DefaultExecutionOrder(-50)] // está sobre la sala y el teléfono: Atrás es suyo antes que de ellos
    public sealed class ApuestaUI : MonoBehaviour
    {
        private static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
        private static readonly Color Dorado = new Color(1f, 0.83f, 0.42f);
        private static readonly Color Tinta = new Color(0.24f, 0.13f, 0.07f);
        private static readonly Color Verde = new Color(0.62f, 0.95f, 0.50f);

        public static ApuestaUI Activa { get; private set; }

        /// <summary>La revisión automática pone aquí un monto y las dos copias lo acuerdan solas. En -1 decide el jugador.</summary>
        internal static int Automatica = -1;

        private MultiplayerManager _red;
        private ApuestaVs _trato;
        private InputField _campo;
        private Text _pozo, _limite, _estadoYo, _estadoOtro, _rotuloListo, _aviso;
        private RectTransform _cartel;
        private float _desde;
        private int _pozoAntes = -1;

        public static void Abrir(MultiplayerManager red, string miNombre, string miPersonaje, CharacterOutfit miTraje, Junta3UI.Rival rival)
        {
            Cerrar();
            var go = new GameObject("Apuesta_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 895; // sobre la sala y el teléfono, bajo la partida
            var escala = go.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920f, 1080f);
            escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var ui = go.AddComponent<ApuestaUI>();
            Activa = ui;
            ui._red = red;
            ui._desde = Time.unscaledTime;
            int monedas = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            ui._trato = new ApuestaVs(monedas);
            red.OnSessionEnded += Cerrar;
            ui.Dibujar(miNombre, miPersonaje, miTraje, rival);
            ui.Avisar();
        }

        public static void Cerrar()
        {
            if (Activa == null) return;
            var ui = Activa;
            Activa = null;
            if (ui._red != null) ui._red.OnSessionEnded -= Cerrar;
            Destroy(ui.gameObject);
        }

        public bool Vale(int monto) => _trato.Vale(monto);

        public void Recibir(ChefVsChefBetPayload p)
        {
            _trato.Recibir(p);
            Pintar();
            Empezar();
        }

        private void Cambiar(int monto)
        {
            _trato.Cambiar(monto);
            Avisar();
        }

        private void Aceptar()
        {
            if (_trato.Listo) _trato.Cambiar(_trato.Monto); // se arrepintió: puede volver a cambiarla
            else _trato.Aceptar();
            Avisar();
            Empezar();
        }

        private void SinApuesta()
        {
            _trato.Cambiar(0);
            _trato.Aceptar();
            Avisar();
            Empezar();
        }

        private void Avisar()
        {
            _red.SendPacket(new NetworkPacket(NetworkPacketType.ChefVsChefBet, "Local", _trato.Mensaje()));
            Pintar();
        }

        private void Empezar()
        {
            if (_trato.Acordada && _red.Role == NetworkRole.Host) _red.EmpezarVs(_trato.Monto);
        }

        // ---------- Pantalla ----------

        private void Dibujar(string miNombre, string miPersonaje, CharacterOutfit miTraje, Junta3UI.Rival rival)
        {
            var raiz = (RectTransform)transform;
            var fondo = Junta3UI.Imagen("Fondo", raiz, null, new Color(0.10f, 0.05f, 0.03f), Vector2.zero, Vector2.zero);
            fondo.raycastTarget = true;
            Junta3UI.Estirar(fondo.rectTransform);
            Junta3UI.Imagen("Cocina", raiz, VsPiezas.Una("fondo_cocina"), new Color(0.42f, 0.36f, 0.40f), new Vector2(0f, -40f), new Vector2(3200f, 1520f));

            Junta3UI.Contorno(Junta3UI.Texto("Titulo", raiz, "¿CUÁNTO APUESTAN?", 80, Dorado, new Vector2(0f, 456f), new Vector2(1500f, 96f)), 6f);
            string nombreModo = NombreModoVs(_red != null ? _red.ModoVs : ModoVs.Completo);
            Junta3UI.Contorno(Junta3UI.Texto("Modo", raiz, "Modo: " + nombreModo, 34, Crema, new Vector2(0f, 386f), new Vector2(900f, 46f)), 3f);
            _estadoYo = Puesto(raiz, -1, miNombre, miPersonaje, miTraje);
            _estadoOtro = Puesto(raiz, 1, rival.Nombre, rival.Personaje, Junta3UI.TrajeDeChef(rival.Traje));

            _cartel = Junta3UI.Imagen("Pozo", raiz, VsPiezas.Una("cartel_combo"), Color.white, new Vector2(0f, 232f), new Vector2(780f, 306f)).rectTransform;
            var moneda = DineroChileno.Bolsa;
            Junta3UI.Imagen("Moneda", _cartel, moneda, moneda != null ? Color.white : Color.clear, new Vector2(-255f, -42f), new Vector2(110f, 110f)).preserveAspect = true;
            _pozo = Junta3UI.Texto("Monto", _cartel, "", 66, Color.white, new Vector2(45f, -42f), new Vector2(520f, 100f));
            Junta3UI.Contorno(_pozo, 5f);

            Junta3UI.Contorno(Junta3UI.Texto("Rotulo", raiz, "Cada uno pone (escribe el monto que quieras)", 30, Crema, new Vector2(0f, 88f), new Vector2(800f, 44f)), 3f);
            _campo = Campo(raiz, new Vector2(0f, 14f), new Vector2(520f, 96f));
            _campo.onValueChanged.AddListener(t => Cambiar(int.TryParse(t, out int n) ? n : t.Length > 0 ? int.MaxValue : 0));

            int[] sumas = { 1000, 5000, 10000, 50000 };
            for (int i = 0; i < sumas.Length; i++)
            {
                int suma = sumas[i];
                Junta3UI.Boton("Suma" + suma, raiz, "+" + ChileanCurrency.Format(suma), "primary", new Vector2(-400f + i * 200f, -92f), new Vector2(188f, 76f), () => Cambiar(_trato.Monto + suma)).GetComponentInChildren<Text>().fontSize = 32;
            }
            Junta3UI.Boton("Borrar", raiz, "BORRAR", "danger", new Vector2(400f, -92f), new Vector2(188f, 76f), () => Cambiar(0)).GetComponentInChildren<Text>().fontSize = 32;

            _limite = Junta3UI.Texto("Limite", raiz, "", 28, Crema, new Vector2(0f, -166f), new Vector2(1100f, 44f));
            Junta3UI.Contorno(_limite, 3f);

            Junta3UI.Boton("SinApuesta", raiz, "JUGAR SIN APUESTA", "secondary", new Vector2(-230f, -262f), new Vector2(420f, 96f), SinApuesta);
            var listo = Junta3UI.Boton("Listo", raiz, "", "success", new Vector2(230f, -262f), new Vector2(420f, 96f), Aceptar);
            _rotuloListo = listo.GetComponentInChildren<Text>();
            _aviso = Junta3UI.Texto("Aviso", raiz, "El que gana se lleva todo el pozo. Si te sales de la partida, pierdes tu apuesta.", 28, Dorado, new Vector2(0f, -360f), new Vector2(1300f, 44f));
            Junta3UI.Contorno(_aviso, 3f);
            Junta3UI.Boton("Salir", raiz, "SALIR", "danger", new Vector2(0f, -446f), new Vector2(240f, 76f), Salir);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(listo.gameObject);
        }

        private static string NombreModoVs(ModoVs modo)
        {
            switch (modo)
            {
                case ModoVs.SoloConecta3: return "Solo Conecta 3";
                case ModoVs.SoloPelea: return "Pura Pelea";
                default: return "Duelo Completo";
            }
        }

        private static Text Puesto(RectTransform raiz, int lado, string nombre, string id, CharacterOutfit traje)
        {
            var lugar = new Vector2(lado * 690f, 130f);
            var disco = Junta3UI.Imagen("Cara", raiz, VsPiezas.Una("cara_fondo"), lado < 0 ? Junta3UI.RojoVs : Junta3UI.AzulVs, lugar, Vector2.one * 440f);
            disco.gameObject.AddComponent<Mask>();
            var cara = Junta3Chef.Crear(disco.rectTransform, id, traje, new Vector2(-lado, 0f), 710f);
            cara.Rect.anchoredPosition = new Vector2(0f, -142f);
            cara.Pose(PosePelea.Guardia, 0f);
            Junta3UI.Imagen("Aro", raiz, VsPiezas.Una("cara_aro"), Color.white, lugar, Vector2.one * 440f);
            Junta3UI.Contorno(Junta3UI.Texto("Nombre", raiz, nombre, 44, Color.white, lugar + new Vector2(0f, -235f), new Vector2(460f, 60f)), 4f);
            var estado = Junta3UI.Texto("Estado", raiz, "", 36, Crema, lugar + new Vector2(0f, -290f), new Vector2(460f, 54f));
            Junta3UI.Contorno(estado, 4f);
            return estado;
        }

        private static InputField Campo(Transform padre, Vector2 lugar, Vector2 medida)
        {
            var fondo = Junta3UI.Placa("CampoApuesta", padre, Crema, lugar, medida);
            fondo.raycastTarget = true;
            var campo = fondo.gameObject.AddComponent<InputField>();
            campo.contentType = InputField.ContentType.IntegerNumber;
            campo.characterLimit = 9;
            Vector2 caja = medida - new Vector2(30f, 10f);
            campo.placeholder = Junta3UI.Texto("Placeholder", fondo.rectTransform, "$0", 56, new Color(0.24f, 0.13f, 0.07f, 0.45f), Vector2.zero, caja);
            campo.textComponent = Junta3UI.Texto("Text", fondo.rectTransform, "", 56, Tinta, Vector2.zero, caja);
            campo.textComponent.supportRichText = false;
            return campo;
        }

        private void Pintar()
        {
            string texto = _trato.Monto > 0 ? _trato.Monto.ToString() : "";
            if (_campo.text != texto)
            {
                _campo.SetTextWithoutNotify(texto);
                _campo.caretPosition = texto.Length;
            }
            _pozo.text = _trato.Monto > 0 ? "POZO " + ChileanCurrency.Format(_trato.Monto * 2) : "SIN APUESTA";
            _limite.text = _trato.SuTope < 0 ? "Esperando al otro chef..." : $"Máximo {ChileanCurrency.Format(_trato.Limite)}: el 20 % del que tiene menos plata";
            _estadoYo.text = _trato.Listo ? "¡LISTO!" : "Eligiendo...";
            _estadoYo.color = _trato.Listo ? Verde : Crema;
            _estadoOtro.text = _trato.OtroListo ? "¡LISTO!" : "Eligiendo...";
            _estadoOtro.color = _trato.OtroListo ? Verde : Crema;
            _rotuloListo.text = _trato.Listo ? "ESPERANDO... (CAMBIAR)" : _trato.OtroListo ? "¡ACEPTO!" : "¡LISTO!";
            if (_pozoAntes != _trato.Monto && _pozoAntes >= 0 && AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
            if (_pozoAntes != _trato.Monto) _cartel.localScale = Vector3.one * 1.12f;
            _pozoAntes = _trato.Monto;
        }

        private void Salir() => _red.DisconnectSession();

        /// <summary>Atrás es lo mismo que SALIR, salvo que la escuela de pelea esté encima.</summary>
        private void Update()
        {
            if (!EscuelaPelea.Abierta && !EscuelaPelea.PreguntaAbierta && UIInputFocusGuard.TomarAtras())
            {
                Salir();
                return;
            }
            _cartel.localScale = Vector3.MoveTowards(_cartel.localScale, Vector3.one, Time.unscaledDeltaTime * 0.8f);
            if (Automatica < 0) return;
            float t = Time.unscaledTime - _desde;
            bool anfitrion = _red.Role == NetworkRole.Host;
            if (_trato.Listo || t < 3f || _trato.SuTope < 0) return;
            if (anfitrion) { _trato.Cambiar(Automatica); Aceptar(); }
            else if (_trato.OtroListo && t > 6f) Aceptar();
        }

        private void OnDestroy()
        {
            if (_red != null) _red.OnSessionEnded -= Cerrar;
            if (Activa == this) Activa = null;
        }
    }
}
