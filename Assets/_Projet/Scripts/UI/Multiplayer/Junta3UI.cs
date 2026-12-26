using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using Celda = VillaDelChef.Network.Modes.Junta3Logica.Celda;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Casilla del tablero: tocar, deslizar, o mover el foco con flechas o mando y confirmar.</summary>
    public sealed class Junta3Casilla : Selectable, IDragHandler, ISubmitHandler
    {
        private const float Deslizar = 36f;
        public Celda Celda;
        public Action<Celda> AlTocar;
        public Action<Celda, Celda> AlDeslizar;
        private bool _deslizo;

        public override void OnPointerDown(PointerEventData e)
        {
            base.OnPointerDown(e);
            _deslizo = false;
            AlTocar?.Invoke(Celda);
        }

        public void OnDrag(PointerEventData e)
        {
            Vector2 d = (e.position - e.pressPosition) * (1080f / Mathf.Max(1, Screen.height));
            if (_deslizo || d.magnitude < Deslizar) return;
            _deslizo = true;
            bool horizontal = Mathf.Abs(d.x) > Mathf.Abs(d.y);
            AlDeslizar?.Invoke(Celda, new Celda(
                Celda.X + (horizontal ? (int)Mathf.Sign(d.x) : 0),
                Celda.Y + (horizontal ? 0 : (int)Mathf.Sign(d.y))));
        }

        public void OnSubmit(BaseEventData e) => AlTocar?.Invoke(Celda);
    }

    /// <summary>
    /// Pantalla de Chef VS Chef: tablero de juntar 3 platillos, tablero del rival en vivo y, si quedan iguales, pelea en la tercera ronda.
    /// El restaurante queda en pausa detrás.
    /// </summary>
    public sealed partial class Junta3UI : MonoBehaviour
    {
        public sealed class Rival
        {
            public string Nombre = "La máquina";
            public string Personaje = "";
            public CharacterOutfit Traje = CharacterOutfit.ChefBlack;
        }

        private static readonly string[] Recetas =
        {
            "rec_completo_italiano", "rec_mote_huesillos", "rec_te", "rec_ensalada_chilena", "rec_leche_asada", "rec_humitas"
        };

        private const int Lado = Junta3Logica.Lado;
        private const float Paso = 114f;
        private const float PasoRival = 54f;
        private const float PausaEntreRondas = 5f;

        private static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
        private static readonly Color Dorado = new Color(1f, 0.83f, 0.42f);
        private static readonly Color Tinta = new Color(0.24f, 0.13f, 0.07f);
        private static readonly Color Granate = new Color(0.60f, 0.16f, 0.10f);
        private static readonly Color Verde = new Color(0.16f, 0.42f, 0.16f);

        public static Junta3UI Activa { get; private set; }
        public static bool Abierta => Activa != null;

        private readonly Sprite[] _dibujos = new Sprite[Junta3Logica.Tipos];
        private readonly int[] _precios = new int[Junta3Logica.Tipos];
        private readonly Image[,] _fichas = new Image[Lado, Lado];
        private readonly Image[,] _fichasRival = new Image[Lado, Lado];
        private readonly Junta3Casilla[,] _casillas = new Junta3Casilla[Lado, Lado];
        private readonly List<ChefVsChefSwapPayload> _jugadasAdelantadas = new List<ChefVsChefSwapPayload>();

        private ChefVsChefController _vs;
        private Junta3Logica _tablero;
        private Junta3Logica _tableroRival;
        private Rival _rival;
        private string _miNombre = "Tú";
        private string _miPersonaje = "camilo";
        private CharacterOutfit _miTraje;
        private int _semilla;
        private bool _conRival;
        private bool _soyAnfitrion;
        private bool _rivalSeFue;

        private RectTransform _raiz;
        private RectTransform _mesa;
        private RectTransform _mesaRival;
        private RectTransform _marca;
        private RectTransform _pulso;
        private RectTransform _estrella;
        private Image _luzYo;
        private Image _luzRival;
        private float _parte = 0.5f;
        private readonly List<GameObject> _adornos = new List<GameObject>();
        private Text _reloj;
        private Text _ventasYo;
        private Text _ventasRival;
        private Text _aviso;
        private Text _marcador;
        private Junta3Chef _chefYo;
        private Junta3Chef _chefRival;
        private Celda? _elegida;
        private bool _ocupado;
        private bool _termino;
        private bool _abandono;
        private bool _mostroResultado;
        private string _record = "";
        private Text _textoRecord;
        private MultiplayerManager _red;
        private float _avisoHasta;
        private float _salirHasta;
        private float _tiempoAntes;
        private bool _segundoPlanoAntes;
        private AudioSource _suspenso;
        private bool _musicaCallada;

        // Rival de práctica
        private System.Random _azar;
        private float _proximaJugada;
        private int _ventasMaquina;
        private int _platosMaquina;

        private static bool EnMarcha => Activa != null && Activa._vs != null && Activa._vs.State == ChefVsChefState.InMatch && Activa._vs.Arranque <= 0f;

        /// <summary>Partida contra la máquina.</summary>
        public static Junta3UI Practicar()
        {
            if (!ChefVsChefController.IsVsModeUnlocked) return null;
            var vs = Controlador();
            vs.Initialize(null);
            if (!vs.TryStartMatch(out _)) return null;

            int semilla = UnityEngine.Random.Range(1, int.MaxValue);
            var chefs = CharacterCatalog.GetIds(CharacterFilter.Helper);
            string yo = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave?.selectedPlayerCharacterID : null;
            chefs.Remove(yo);
            string rival = ChefsDePrueba?.Length > 1 ? ChefsDePrueba[1] : chefs.Count > 0 ? chefs[semilla % chefs.Count] : "camilo";
            var maquina = new Rival { Personaje = rival };
            if (ChefsDePrueba?.Length > 1) maquina.Nombre = CharacterCatalog.Load(rival)?.displayName ?? rival;
            return Abrir(vs, semilla, true, maquina, false);
        }

        /// <summary>Partida contra otra persona. La partida ya debe estar iniciada en el controlador.</summary>
        public static Junta3UI AbrirConRival(ChefVsChefController vs, int semilla, bool soyAnfitrion, Rival rival, int apuesta = 0) =>
            Abrir(vs, semilla, soyAnfitrion, rival, true, apuesta);

        private static ChefVsChefController Controlador()
        {
            if (ChefVsChefController.Instance != null) return ChefVsChefController.Instance;
            return new GameObject("ChefVsChefController").AddComponent<ChefVsChefController>();
        }

        private static Junta3UI Abrir(ChefVsChefController vs, int semilla, bool soyAnfitrion, Rival rival, bool conRival, int apuesta = 0)
        {
            if (Activa != null) Activa.Cerrar(false);
            var go = new GameObject("Junta3_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900; // sobre el teléfono (850) y bajo la pausa (5000)
            var escala = go.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920f, 1080f);
            escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var ui = go.AddComponent<Junta3UI>();
            Activa = ui;
            ui.Preparar(vs, semilla, soyAnfitrion, rival, conRival, apuesta);
            return ui;
        }

        private void Preparar(ChefVsChefController vs, int semilla, bool soyAnfitrion, Rival rival, bool conRival, int apuesta)
        {
            _vs = vs;
            _semilla = semilla;
            _soyAnfitrion = soyAnfitrion;
            _rival = rival ?? new Rival();
            _conRival = conRival;
            Apostar(apuesta);
            NuevosTableros();
            _azar = new System.Random(semilla ^ 0x2545F491);
            _proximaJugada = 3f;

            for (int i = 0; i < Recetas.Length; i++)
            {
                var receta = Resources.Load<RecipeSO>("Recipes/" + Recetas[i]);
                if (receta == null) { Debug.LogError("[Junta3UI] Falta la receta " + Recetas[i]); continue; }
                _dibujos[i] = receta.finishedDishSprite != null ? receta.finishedDishSprite : receta.icon;
                _precios[i] = receta.sellPrice;
            }

            _tiempoAntes = Time.timeScale;
            Time.timeScale = 0f;
            _segundoPlanoAntes = Application.runInBackground;
            Application.runInBackground = true; // al cambiar de ventana el rival sigue jugando

            Dibujar();
            _vs.OnScoresUpdated += PintarVentas;
            _vs.OnRoundEnded += AlTerminarRonda;
            _vs.OnMatchEnded += AlTerminar;
            _red = _conRival ? MultiplayerManager.Instance : null;
            if (_red != null) _red.OnOnlineRecord += AlRecibirRecord;
            PintarVentas(0, 0);
            PintarMarcador();
            Avisar("Junta 3 platillos iguales para venderlos. ¡Quien venda más gana la ronda!", 5f + VsPresentacion.Duracion);
            // El reloj espera la presentación; los dos equipos muestran la misma.
            _vs.EsperarInicio(VsPresentacion.Duracion);
            StartCoroutine(VsPresentacion.Mostrar(_raiz, LadoYo, LadoRival, "CHEF VS CHEF", _bolsa.Monto > 0 ? TextoPozo + " · el que gana se lo lleva todo" : "2 rondas de conectar 3 · si empatan, ¡pelea!"));
        }

        private VsPresentacion.Lado LadoYo => new VsPresentacion.Lado(_miNombre, _miPersonaje, _miTraje);
        private VsPresentacion.Lado LadoRival => new VsPresentacion.Lado(_rival.Nombre, _rival.Personaje, TrajeDeChef(_rival.Traje));

        /// <summary>Los dos equipos arman el mismo tablero en cada ronda.</summary>
        private void NuevosTableros()
        {
            int semilla = unchecked(_semilla + (_vs.Ronda - 1) * 7919);
            _tablero = new Junta3Logica(semilla);
            _tableroRival = new Junta3Logica(semilla);
        }

        // ---------- Pantalla ----------

        private void Dibujar()
        {
            _raiz = (RectTransform)transform;
            var fondo = Imagen("Fondo", _raiz, null, new Color(0.16f, 0.10f, 0.07f), Vector2.zero, Vector2.zero);
            fondo.raycastTarget = true;
            Estirar(fondo.rectTransform);
            Imagen("Cocina", fondo.rectTransform, VsPiezas.Una("fondo_cocina"), Color.white, new Vector2(0f, -40f), new Vector2(3200f, 1520f));
            Estirar(Imagen("Penumbra", fondo.rectTransform, null, new Color(0.10f, 0.05f, 0.03f, 0.62f), Vector2.zero, Vector2.zero).rectTransform);

            _luzYo = Realce(new Vector2(-300f, -78f), Lado * Paso + 56f, RojoVs);
            _luzRival = Realce(new Vector2(520f, -30f), Lado * PasoRival + 44f, AzulVs);
            _mesa = Panel("MiMesa", new Vector2(-300f, -78f), Lado * Paso + 56f);
            _mesaRival = Panel("MesaRival", new Vector2(520f, -30f), Lado * PasoRival + 44f);
            var cintaRival = Placa("CintaRival", _raiz, AzulVs, new Vector2(520f, 214f), new Vector2(380f, 58f));
            var deQuien = Texto("Texto", cintaRival.rectTransform, "Cocina de " + _rival.Nombre, 26, Color.white, Vector2.zero, new Vector2(350f, 46f));
            deQuien.resizeTextForBestFit = true; deQuien.resizeTextMinSize = 14; deQuien.resizeTextMaxSize = 26;
            _adornos.Add(cintaRival.gameObject);
            for (int x = 0; x < Lado; x++)
                for (int y = 0; y < Lado; y++)
                {
                    var c = new Celda(x, y);
                    var fondoCelda = Placa("Casilla", _mesa, (x + y) % 2 == 0 ? new Color(1f, 0.92f, 0.74f) : new Color(0.95f, 0.79f, 0.56f), Lugar(c), Vector2.one * (Paso - 6f));
                    fondoCelda.raycastTarget = true;
                    var casilla = fondoCelda.gameObject.AddComponent<Junta3Casilla>();
                    casilla.Celda = c;
                    casilla.AlTocar = Tocar;
                    casilla.AlDeslizar = Intentar;
                    casilla.targetGraphic = fondoCelda;
                    var colores = casilla.colors;
                    colores.selectedColor = colores.highlightedColor = new Color(1f, 0.88f, 0.55f);
                    casilla.colors = colores;
                    _casillas[x, y] = casilla;
                    Placa("CasillaRival", _mesaRival, (x + y) % 2 == 0 ? new Color(1f, 0.92f, 0.74f) : new Color(0.95f, 0.79f, 0.56f), LugarRival(c), Vector2.one * (PasoRival - 3f));
                }
            for (int x = 0; x < Lado; x++)
                for (int y = 0; y < Lado; y++)
                {
                    _casillas[x, y].navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        selectOnLeft = _casillas[(x + Lado - 1) % Lado, y],
                        selectOnRight = _casillas[(x + 1) % Lado, y],
                        selectOnUp = _casillas[x, (y + 1) % Lado],
                        selectOnDown = _casillas[x, (y + Lado - 1) % Lado]
                    };
                    var c = new Celda(x, y);
                    _fichas[x, y] = CrearFicha(_mesa, _tablero[c], Lugar(c), Paso * 0.86f);
                    _fichasRival[x, y] = CrearFicha(_mesaRival, _tableroRival[c], LugarRival(c), PasoRival * 0.86f);
                }

            _marca = Placa("Elegida", _mesa, new Color(1f, 0.70f, 0.12f, 0.85f), Vector2.zero, Vector2.one * (Paso + 2f)).rectTransform;
            _marca.gameObject.SetActive(false);

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (!string.IsNullOrEmpty(save?.selectedPlayerCharacterID)) _miPersonaje = save.selectedPlayerCharacterID;
            if (ChefsDePrueba?.Length > 0) _miPersonaje = ChefsDePrueba[0];
            if (!string.IsNullOrEmpty(save?.playerName)) _miNombre = save.playerName;
            _miTraje = TrajeDeChef(PlayerController.ResolveSavedOutfit(save));
            _chefYo = Junta3Chef.Crear(_raiz, _miPersonaje, _miTraje, Vector2.down, 350f);
            _chefYo.Rect.anchoredPosition = new Vector2(-845f, -290f);
            _chefRival = Junta3Chef.Crear(_raiz, _rival.Personaje, TrajeDeChef(_rival.Traje), Vector2.down, 350f);
            _chefRival.Rect.anchoredPosition = new Vector2(845f, -330f);

            Cartel("Yo", -1, _miNombre, _miPersonaje, _miTraje, out _ventasYo);
            Cartel("Rival", 1, _rival.Nombre, _rival.Personaje, TrajeDeChef(_rival.Traje), out _ventasRival);
            // Barra de tira y afloja: el color que avanza es el que va ganando la ronda.
            Placa("MarcoPulso", _raiz, Dorado, new Vector2(0f, 392f), new Vector2(820f, 40f));
            Imagen("PulsoRival", _raiz, null, AzulVs, new Vector2(0f, 392f), new Vector2(800f, 24f));
            _pulso = Franja(_raiz, 1, RojoVs, 800f, 24f, 392f);
            _estrella = Imagen("Estrella", _raiz, Resources.Load<Sprite>("UI/Icons/ui_icon_star_3d"), Color.white, new Vector2(0f, 392f), new Vector2(58f, 58f)).rectTransform;
            _reloj = Texto("Reloj", _raiz, "", 58, Dorado, new Vector2(0f, 488f), new Vector2(260f, 70f));
            _marcador = Texto("Marcador", _raiz, "", 26, Crema, new Vector2(0f, 436f), new Vector2(620f, 40f));
            _aviso = Texto("Aviso", _raiz, "", 26, Crema, new Vector2(520f, -300f), new Vector2(620f, 90f));
            var salir = Boton("Salir", _raiz, "SALIR", "danger", new Vector2(520f, -480f), new Vector2(220f, 66f), PedirSalida);
            salir.navigation = new Navigation { mode = Navigation.Mode.None };
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_casillas[Lado / 2, Lado / 2].gameObject);
        }

        internal static CharacterOutfit TrajeDeChef(CharacterOutfit traje) =>
            traje == CharacterOutfit.Normal ? CharacterOutfit.ChefWhite : traje;

        private RectTransform Panel(string nombre, Vector2 lugar, float lado)
        {
            var marco = Imagen(nombre, _raiz, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, lugar, Vector2.one * lado);
            if (marco.sprite != null) marco.type = Image.Type.Sliced;
            return marco.rectTransform;
        }

        /// <summary>Sombra y filo de color detrás de un tablero; el filo late cuando ese chef va ganando.</summary>
        private Image Realce(Vector2 lugar, float lado, Color color)
        {
            _adornos.Add(Placa("SombraMesa", _raiz, new Color(0f, 0f, 0f, 0.5f), lugar + new Vector2(12f, -16f), Vector2.one * (lado + 26f)).gameObject);
            var filo = Placa("Filo", _raiz, color, lugar, Vector2.one * (lado + 24f));
            _adornos.Add(filo.gameObject);
            return filo;
        }

        private void PintarPulso()
        {
            int yo = _vs.LocalSalesCoins, rival = _vs.OpponentSalesCoins;
            float parte = yo + rival == 0 ? 0.5f : Mathf.Clamp(yo / (float)(yo + rival), 0.06f, 0.94f);
            _parte = Mathf.Lerp(_parte, parte, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            _pulso.localScale = new Vector3(_parte, 1f, 1f);
            _estrella.anchoredPosition = new Vector2(-400f + 800f * _parte, 392f);
            _estrella.localRotation = Quaternion.Euler(0f, 0f, 12f * Mathf.Sin(Time.unscaledTime * 3f));
            float late = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            _luzYo.color = yo > rival ? Color.Lerp(RojoVs, Dorado, 0.45f + 0.55f * late) : RojoVs;
            _luzRival.color = rival > yo ? Color.Lerp(AzulVs, Dorado, 0.45f + 0.55f * late) : AzulVs;
            if (_elegida.HasValue && !_ocupado && _fichas[_elegida.Value.X, _elegida.Value.Y] is Image ficha && ficha != null)
                ficha.rectTransform.localScale = Vector3.one * (1.06f + 0.06f * Mathf.Sin(Time.unscaledTime * 9f));
        }

        private void Cartel(string nombre, int lado, string titulo, string id, CharacterOutfit traje, out Text ventas)
        {
            Vector2 lugar = new Vector2(lado * 610f, 474f);
            Placa("Fondo" + nombre, _raiz, lado < 0 ? RojoVs : AzulVs, lugar, new Vector2(436f, 122f));
            Retrato(_raiz, lado, id, traje, new Vector2(lado * 330f, 474f), 122f);
            var cartel = Imagen("Cartel" + nombre, _raiz, Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice"), Color.white, lugar, new Vector2(414f, 100f));
            if (cartel.sprite != null) cartel.type = Image.Type.Sliced;
            var t = Texto("Nombre", cartel.rectTransform, titulo, 22, Tinta, new Vector2(0f, 24f), new Vector2(400f, 34f));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 14; t.resizeTextMaxSize = 24;
            ventas = Texto("Ventas", cartel.rectTransform, "", 36, Tinta, new Vector2(0f, -16f), new Vector2(400f, 50f));
        }

        private Image CrearFicha(Transform mesa, int tipo, Vector2 lugar, float medida)
        {
            var ficha = Imagen("Ficha", mesa, _dibujos[tipo], Color.white, lugar, Vector2.one * medida);
            ficha.preserveAspect = true;
            ficha.enabled = ficha.sprite != null;
            return ficha;
        }

        private static Vector2 Lugar(Celda c) => Lugar(c.X, c.Y, Paso);
        private static Vector2 LugarRival(Celda c) => Lugar(c.X, c.Y, PasoRival);
        private static Vector2 Lugar(float x, float y, float paso) => new Vector2((x - (Lado - 1) * 0.5f) * paso, (y - (Lado - 1) * 0.5f) * paso);

        /// <summary>Rectángulo con esquinas redondeadas y canto iluminado.</summary>
        internal static Image Placa(string nombre, Transform padre, Color color, Vector2 lugar, Vector2 medida)
        {
            var placa = Imagen(nombre, padre, VsEfectos.Casilla, color, lugar, medida);
            placa.type = Image.Type.Sliced;
            placa.pixelsPerUnitMultiplier = 31.25f / Mathf.Clamp(Mathf.Min(medida.x, medida.y) * 0.2f, 5f, 22f);
            return placa;
        }

        internal static Image Imagen(string nombre, Transform padre, Sprite sprite, Color color, Vector2 lugar, Vector2 medida)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = lugar;
            rt.sizeDelta = medida;
            var imagen = go.GetComponent<Image>();
            imagen.sprite = sprite;
            imagen.color = color;
            imagen.raycastTarget = false;
            return imagen;
        }

        internal static Text Texto(string nombre, Transform padre, string contenido, int medida, Color color, Vector2 lugar, Vector2 caja)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = lugar;
            rt.sizeDelta = caja;
            var texto = go.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(texto, medida, color);
            texto.alignment = TextAnchor.MiddleCenter;
            texto.text = contenido;
            return texto;
        }

        internal static Button Boton(string nombre, Transform padre, string rotulo, string estilo, Vector2 lugar, Vector2 medida, UnityEngine.Events.UnityAction accion)
        {
            var fondo = Imagen(nombre, padre, Resources.Load<Sprite>($"UI/Buttons/ui_button_{estilo}_9slice"), Color.white, lugar, medida);
            if (fondo.sprite != null) fondo.type = Image.Type.Sliced;
            var boton = fondo.gameObject.AddComponent<Button>();
            boton.targetGraphic = fondo;
            Texto("Texto", fondo.rectTransform, rotulo, 24, Color.white, Vector2.zero, medida - new Vector2(16f, 8f));
            boton.onClick.AddListener(accion);
            UIFontHelper.SetupButton(boton, 1.04f, 0.96f);
            return boton;
        }

        internal static void Estirar(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private void PintarVentas(int yo, int rival)
        {
            _ventasYo.text = ChileanCurrency.Format(yo);
            _ventasRival.text = ChileanCurrency.Format(rival);
        }

        private void PintarMarcador() =>
            _marcador.text = $"Ronda {_vs.Ronda} de {ChefVsChefController.RondasDeTablero + 1} · {_vs.RondasLocal} a {_vs.RondasRival}" + (_bolsa.Monto > 0 ? " · " + TextoPozo : "");

        private void Avisar(string texto, float segundos = 2f)
        {
            _aviso.text = texto;
            _avisoHasta = Time.unscaledTime + segundos;
        }

        private void Update()
        {
            if (_vs == null) return;
            // La pausa devuelve el tiempo a 1 al cerrarse; el restaurante debe seguir quieto.
            if (!PauseMenuUI.IsPaused && Time.timeScale != 0f) Time.timeScale = 0f;
            if (!PauseMenuUI.IsPaused && !EscapeRouter.WasConsumedThisFrame && EscapeRouter.IsBackOrEscapePressedThisFrame())
            {
                EscapeRouter.ConsumeEscape();
                PedirSalida();
            }
            if (!_peleando) UIInputFocusGuard.HandleDpadNavigation(gameObject); // en la pelea la cruceta mueve al chef

            if (_aviso.text.Length > 0 && Time.unscaledTime > _avisoHasta) _aviso.text = "";
            Suspenso(EnMarcha ? _vs.RemainingTime : _tiempoPelea);
            if (!_peleando) PintarPulso();
            if (!EnMarcha) return;
            int quedan = Mathf.CeilToInt(_vs.RemainingTime);
            _reloj.text = $"{quedan / 60}:{quedan % 60:00}";
            bool apuro = _vs.RemainingTime <= SegundosSuspenso;
            _reloj.color = apuro ? new Color(1f, 0.45f, 0.35f) : Dorado;
            // En los últimos segundos el reloj late: se agranda al cambiar cada segundo.
            _reloj.rectTransform.localScale = Vector3.one * (apuro ? 1f + 0.35f * Mathf.Pow(1f - (quedan - _vs.RemainingTime), 4f) : 1f);
            if (!_conRival && quedan > 0) JugarMaquina();
        }

        // ---------- Tablero propio ----------

        private void Tocar(Celda c)
        {
            if (_ocupado || !EnMarcha) return;
            if (_elegida.HasValue && _elegida.Value.EsVecina(c)) { Intentar(_elegida.Value, c); return; }
            Elegir(_elegida.HasValue && _elegida.Value.Equals(c) ? (Celda?)null : c);
            Sonido(1f);
        }

        private void Elegir(Celda? c)
        {
            if (_elegida.HasValue && _fichas[_elegida.Value.X, _elegida.Value.Y] != null)
                _fichas[_elegida.Value.X, _elegida.Value.Y].rectTransform.localScale = Vector3.one;
            _elegida = c;
            _marca.gameObject.SetActive(c.HasValue);
            if (c.HasValue) _marca.anchoredPosition = Lugar(c.Value);
        }

        private void Intentar(Celda a, Celda b)
        {
            if (_ocupado || !EnMarcha || !b.Dentro) return;
            Elegir(null);
            StartCoroutine(Jugar(a, b));
        }

        /// <summary>Hace la primera jugada posible. La usa la revisión automática del ejecutable.</summary>
        internal bool JugarSola()
        {
            if (_ocupado || !EnMarcha || !_tablero.BuscarJugada(out var a, out var b)) return false;
            Intentar(a, b);
            return true;
        }

        private IEnumerator Jugar(Celda a, Celda b)
        {
            _ocupado = true;
            var fa = _fichas[a.X, a.Y].rectTransform;
            var fb = _fichas[b.X, b.Y].rectTransform;
            yield return Animar(0.12f, t => { fa.anchoredPosition = Vector2.Lerp(Lugar(a), Lugar(b), t); fb.anchoredPosition = Vector2.Lerp(Lugar(b), Lugar(a), t); });
            if (!_tablero.Intercambiar(a, b))
            {
                Sonido(0.6f);
                yield return Animar(0.12f, t => { fa.anchoredPosition = Vector2.Lerp(Lugar(b), Lugar(a), t); fb.anchoredPosition = Vector2.Lerp(Lugar(a), Lugar(b), t); });
                _ocupado = false;
                yield break;
            }

            if (_conRival) Enviar(NetworkPacketType.ChefVsChefSwap, new ChefVsChefSwapPayload { round = _vs.Ronda, x1 = a.X, y1 = a.Y, x2 = b.X, y2 = b.Y });
            (_fichas[a.X, a.Y], _fichas[b.X, b.Y]) = (_fichas[b.X, b.Y], _fichas[a.X, a.Y]);

            for (int cadena = 1; ; cadena++)
            {
                var grupos = _tablero.Quitar();
                if (grupos.Count == 0) break;
                yield return Vender(grupos, cadena);
                yield return Caer();
            }
            if (_tablero.MezclarSiHaceFalta())
            {
                Avisar("No quedaban jugadas: se mezclaron los platillos");
                for (int x = 0; x < Lado; x++)
                    for (int y = 0; y < Lado; y++) _fichas[x, y].sprite = _dibujos[_tablero[x, y]];
            }
            _ocupado = false;
        }

        /// <summary>Venta de un grupo: 3 iguales valen un plato, 4 valen dos y así; las cadenas dejan propina.</summary>
        public static int Propina(int venta, int cadena) => Mathf.RoundToInt(venta * 0.15f * (cadena - 1));

        private IEnumerator Vender(List<Junta3Logica.Grupo> grupos, int cadena)
        {
            var quitadas = new List<Image>();
            foreach (var g in grupos)
            {
                int venta = _precios[g.Tipo] * (g.Celdas.Count - 2);
                int propina = Propina(venta, cadena);
                bool cuenta = EnMarcha && _vs.RemainingTime > 0f;
                _vs.RecordLocalDishSale(venta, propina, 1f);
                Vector2 centro = Vector2.zero;
                foreach (var c in g.Celdas)
                {
                    centro += Lugar(c) / g.Celdas.Count;
                    quitadas.Add(_fichas[c.X, c.Y]);
                    _fichas[c.X, c.Y] = null;
                }
                foreach (var c in g.Celdas) StartCoroutine(Chispa(_mesa, Lugar(c), 130f, Color.white));
                StartCoroutine(Onda(_mesa, centro, 220f + 60f * g.Celdas.Count));
                if (cuenta) StartCoroutine(Flotar(centro, ChileanCurrency.FormatGain(venta + propina), cadena));
            }
            Sonido(0.9f + 0.12f * cadena);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
            StartCoroutine(Saltito(_chefYo.Rect));
            yield return Animar(0.16f, t => { foreach (var f in quitadas) f.rectTransform.localScale = Vector3.one * (t < 0.3f ? 1f + t * 0.6f : 1.18f * (1f - t)); });
            foreach (var f in quitadas) Destroy(f.gameObject);
        }

        private IEnumerator Caer()
        {
            var caidas = _tablero.Caer();
            var fichas = new List<RectTransform>();
            foreach (var c in caidas)
            {
                Image ficha;
                if (c.Desde >= Lado) ficha = CrearFicha(_mesa, _tablero[c.X, c.Hasta], Lugar(c.X, c.Desde, Paso), Paso * 0.86f);
                else { ficha = _fichas[c.X, c.Desde]; _fichas[c.X, c.Desde] = null; }
                _fichas[c.X, c.Hasta] = ficha;
                ficha.rectTransform.SetSiblingIndex(_marca.GetSiblingIndex());
                fichas.Add(ficha.rectTransform);
            }
            yield return Animar(0.2f, t =>
            {
                for (int i = 0; i < caidas.Count; i++)
                {
                    float y = Mathf.Lerp(caidas[i].Desde, caidas[i].Hasta, t * t);
                    fichas[i].anchoredPosition = Lugar(caidas[i].X, y, Paso);
                    fichas[i].GetComponent<Image>().enabled = y < Lado - 0.4f; // lo nuevo asoma recién dentro del marco
                }
            });
        }

        private IEnumerator Flotar(Vector2 lugar, string texto, int cadena)
        {
            var t = Texto("Venta", _mesa, cadena > 1 ? $"{texto}\n¡Cadena x{cadena}!" : texto, cadena > 1 ? 40 : 34, Dorado, lugar, new Vector2(360f, 110f));
            var borde = t.gameObject.AddComponent<Outline>();
            borde.effectColor = Tinta;
            borde.effectDistance = new Vector2(2f, -2f);
            yield return Animar(0.8f, k =>
            {
                t.rectTransform.anchoredPosition = lugar + Vector2.up * (70f * k);
                t.color = new Color(Dorado.r, Dorado.g, Dorado.b, 1f - k * k);
            });
            Destroy(t.gameObject);
        }

        private static IEnumerator Saltito(RectTransform rt)
        {
            yield return Animar(0.22f, t => { if (rt != null) rt.localScale = new Vector3(1f, 1f + 0.08f * Mathf.Sin(t * Mathf.PI), 1f); });
        }

        internal static IEnumerator Animar(float segundos, Action<float> pintar)
        {
            for (float t = 0f; t < segundos; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                pintar(t / segundos);
                yield return null;
            }
            pintar(1f);
        }

        private const float SegundosSuspenso = 15f;

        /// <summary>
        /// Música de suspenso de los últimos 15 segundos de la ronda. Va pegada al reloj: el golpe final de la pista
        /// cae cuando el tiempo llega a cero. Mientras suena se callan la música del restaurante y la radio.
        /// </summary>
        private void Suspenso(float quedan)
        {
            if (AudioListener.pause) return;
            bool toca = quedan > 0f && quedan <= SegundosSuspenso;
            if (!toca)
            {
                if (_suspenso != null && _rivalSeFue) _suspenso.Stop();
                if (_musicaCallada && (_suspenso == null || !_suspenso.isPlaying)) CallarMusica(false);
                return;
            }
            if (_suspenso == null)
            {
                _suspenso = gameObject.AddComponent<AudioSource>();
                _suspenso.playOnAwake = false;
                _suspenso.spatialBlend = 0f;
                _suspenso.clip = Resources.Load<AudioClip>("Music/VS/ultimos_segundos");
            }
            if (_suspenso.clip == null) return;
            AudioSource musica = AudioManager.Instance != null ? AudioManager.Instance.musicSource : null;
            if (musica != null)
            {
                _suspenso.volume = musica.volume; // respeta el volumen de música que eligió el jugador
                _suspenso.mute = musica.mute;
            }
            float lugar = SegundosSuspenso - quedan;
            if (!_suspenso.isPlaying)
            {
                _suspenso.Play();
                _suspenso.time = lugar;
            }
            else if (Mathf.Abs(_suspenso.time - lugar) > 0.3f) _suspenso.time = lugar;
            if (!_musicaCallada || (musica != null && musica.isPlaying)) CallarMusica(true);
        }

        private void CallarMusica(bool callar)
        {
            _musicaCallada = callar;
            var radio = VillaDelChef.Phone.CustomRadioManager.Instance;
            if (radio != null) radio.Silenciar(callar);
            if (AudioManager.Instance == null) return;
            if (callar) AudioManager.Instance.PauseMusic();
            else AudioManager.Instance.ResumeMusic();
        }

        internal static void Sonido(float tono)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayTouchPop(0.5f, tono);
        }

        // ---------- Rival ----------

        public void JugadaRival(ChefVsChefSwapPayload p)
        {
            if (p == null) return;
            // Puede llegar antes de que aquí termine la pausa entre rondas.
            if (p.round > _vs.Ronda) { if (_jugadasAdelantadas.Count < 200) _jugadasAdelantadas.Add(p); }
            else if (p.round == 0 || p.round == _vs.Ronda) AplicarEnRival(new Celda(p.x1, p.y1), new Celda(p.x2, p.y2));
        }

        /// <param name="seSalio">Se sabe que el otro abandonó. Si solo se cortó la conexión, la apuesta se devuelve.</param>
        public void RivalSeFue(bool seSalio = false)
        {
            CerrarApuesta(seSalio ? FinApuesta.Ganada : FinApuesta.Devuelta);
            _rivalSeFue = true;
            if (_vs != null) _vs.OpponentLeft();
        }

        private int AplicarEnRival(Celda a, Celda b)
        {
            if (!_tableroRival.Intercambiar(a, b)) return 0;
            int total = 0;
            for (int cadena = 1; ; cadena++)
            {
                var grupos = _tableroRival.Quitar();
                if (grupos.Count == 0) break;
                foreach (var g in grupos)
                {
                    int venta = _precios[g.Tipo] * (g.Celdas.Count - 2);
                    total += venta + Propina(venta, cadena);
                    _platosMaquina++;
                }
                _tableroRival.Caer();
            }
            _tableroRival.MezclarSiHaceFalta();
            for (int x = 0; x < Lado; x++)
                for (int y = 0; y < Lado; y++) _fichasRival[x, y].sprite = _dibujos[_tableroRival[x, y]];
            StartCoroutine(Saltito(_chefRival.Rect));
            return total;
        }

        /// <summary>La revisión automática lo activa para que la práctica termine empatada y haya pelea.</summary>
        internal static bool EmpateForzado;
        /// <summary>La revisión automática elige los dos chefs: el propio y el de la máquina.</summary>
        internal static string[] ChefsDePrueba;

        private void JugarMaquina()
        {
            if (EmpateForzado)
            {
                if (_vs.OpponentSalesCoins != _vs.LocalSalesCoins)
                    _vs.ApplyOpponentScoreSync(new ChefVsChefPayload { score = _vs.LocalSalesCoins, totalSalesCoins = _vs.LocalSalesCoins, dishesCompleted = 1, satisfactionAverage = 1f });
                return;
            }
            _proximaJugada -= Time.unscaledDeltaTime;
            if (_proximaJugada > 0f) return;
            _proximaJugada = 2.4f + (float)_azar.NextDouble() * 2.2f;
            var jugadas = _tableroRival.Jugadas();
            var jugada = jugadas[_azar.Next(jugadas.Count)];
            _ventasMaquina += AplicarEnRival(jugada.Key, jugada.Value);
            _vs.ApplyOpponentScoreSync(new ChefVsChefPayload
            {
                score = _ventasMaquina, totalSalesCoins = _ventasMaquina, dishesCompleted = _platosMaquina, satisfactionAverage = 1f
            });
        }

        private static void Enviar(NetworkPacketType tipo, object datos)
        {
            if (MultiplayerManager.Instance != null) MultiplayerManager.Instance.SendPacket(new NetworkPacket(tipo, "Local", datos));
        }

        // ---------- Final y pelea ----------

        private void AlTerminarRonda(int resultado)
        {
            Elegir(null);
            _reloj.text = "0:00";
            StartCoroutine(EntreRondas(resultado));
        }

        private IEnumerator EntreRondas(int resultado)
        {
            PintarMarcador();
            int mias = _vs.LocalSalesCoins, suyas = _vs.OpponentSalesCoins;
            var velo = Imagen("EntreRondas", _raiz, null, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.zero);
            velo.raycastTarget = true;
            Estirar(velo.rectTransform);
            var cartel = Imagen("Cartel", velo.rectTransform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(860f, 380f));
            if (cartel.sprite != null) cartel.type = Image.Type.Sliced;
            string titulo = resultado > 0 ? "¡GANASTE LA RONDA!" : resultado < 0 ? "RONDA PARA " + _rival.Nombre.ToUpperInvariant() : "¡RONDA PAREJA!";
            var t = Texto("Titulo", cartel.rectTransform, titulo, 50, Granate, new Vector2(0f, 105f), new Vector2(780f, 80f));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 24; t.resizeTextMaxSize = 52;
            Texto("Ventas", cartel.rectTransform, $"Vendiste {ChileanCurrency.Format(mias)}\n{_rival.Nombre} vendió {ChileanCurrency.Format(suyas)}", 30, Tinta, new Vector2(0f, 5f), new Vector2(780f, 100f));
            var cuenta = Texto("Cuenta", cartel.rectTransform, "", 28, Granate, new Vector2(0f, -105f), new Vector2(780f, 50f));
            Sonido(resultado > 0 ? 1.2f : 0.8f);

            // Se espera por reloj para que los dos equipos partan casi juntos.
            float hasta = Time.realtimeSinceStartup + PausaEntreRondas;
            while (Time.realtimeSinceStartup < hasta || _ocupado)
            {
                cuenta.text = $"La ronda {_vs.Ronda + 1} empieza en {Mathf.Max(1, Mathf.CeilToInt(hasta - Time.realtimeSinceStartup))}";
                yield return null;
            }
            Destroy(velo.gameObject);
            if (_vs.State != ChefVsChefState.RoundEnded) yield break; // el rival se fue
            _vs.SiguienteRonda();
            NuevosTableros();
            for (int x = 0; x < Lado; x++)
                for (int y = 0; y < Lado; y++)
                {
                    _fichas[x, y].sprite = _dibujos[_tablero[x, y]];
                    _fichasRival[x, y].sprite = _dibujos[_tableroRival[x, y]];
                }
            _ventasMaquina = _platosMaquina = 0;
            _proximaJugada = 3f;
            PintarMarcador();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_casillas[Lado / 2, Lado / 2].gameObject);
            foreach (var p in _jugadasAdelantadas) JugadaRival(p);
            _jugadasAdelantadas.Clear();
        }

        private void AlTerminar(string titulo, bool gane)
        {
            if (_termino) return;
            _termino = true;
            if (!_vs.HayDesempate) CerrarApuestaSegunResultado();
            Elegir(null);
            _reloj.text = "0:00";
            PintarMarcador();
            StartCoroutine(Final());
        }

        private IEnumerator Final()
        {
            Avisar(_rivalSeFue ? "El otro chef se fue de la partida" : "¡Se acabó el tiempo!", 3f);
            while (_ocupado) yield return null;
            yield return new WaitForSecondsRealtime(1.2f);
            _abandono = _rivalSeFue;
            bool peleo = _vs.HayDesempate;
            if (peleo) yield return Pelear();
            else Reportar();
            MostrarResultado(peleo);
        }

        /// <summary>Se avisa apenas se sabe quién ganó, antes de que alguien pueda cerrar la partida.</summary>
        private void Reportar()
        {
            CerrarApuestaSegunResultado();
            if (_red != null && !_abandono)
                _red.ReportarResultadoVs(_vs.VentasPorRondaLocal, _vs.VentasPorRondaRival, _vs.IsLocalWinner);
        }

        private void AlRecibirRecord(int ganadas, int perdidas)
        {
            _record = $"Tus partidas por internet: {ganadas} ganadas · {perdidas} perdidas";
            if (_textoRecord != null) _textoRecord.text = _record;
        }

        private static int Sumar(int[] ventas)
        {
            int total = 0;
            foreach (int v in ventas) total += v;
            return total;
        }

        private string ResumenRondas()
        {
            int[] mias = _vs.VentasPorRondaLocal, suyas = _vs.VentasPorRondaRival;
            string texto = "";
            for (int i = 0; i < mias.Length; i++)
                texto += $"Ronda {i + 1}: {ChileanCurrency.Format(mias[i])} contra {ChileanCurrency.Format(suyas[i])}\n";
            return texto;
        }

        private void MostrarResultado(bool peleo)
        {
            _mostroResultado = true;
            var velo = Imagen("Resultado", _raiz, null, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, Vector2.zero);
            velo.raycastTarget = true;
            Estirar(velo.rectTransform);
            var cartel = Imagen("Cartel", velo.rectTransform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(900f, _bolsa.Monto > 0 ? 600f : 540f));
            if (cartel.sprite != null) cartel.type = Image.Type.Sliced;
            bool gane = _vs.IsLocalWinner;
            string titulo = gane ? "¡GANASTE!" : _vs.WinnerId == "Empate" ? "¡EMPATE!" : "GANÓ " + _rival.Nombre.ToUpperInvariant();
            var t = Texto("Titulo", cartel.rectTransform, titulo, 58, gane ? Verde : Granate, new Vector2(0f, 165f), new Vector2(780f, 90f));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 24; t.resizeTextMaxSize = 60;
            Texto("Detalle", cartel.rectTransform,
                ResumenRondas() + (_abandono ? "El otro chef dejó la partida" : peleo ? "Ronda 3: se decidió a puños" : ""),
                30, Tinta, new Vector2(0f, _bolsa.Monto > 0 ? 62f : 35f), new Vector2(780f, 150f));
            PintarApuesta(cartel.rectTransform, velo.rectTransform);
            _textoRecord = Texto("Record", cartel.rectTransform, _record, 24, Granate, new Vector2(0f, -72f), new Vector2(780f, 40f));
            var volver = Boton("Volver", cartel.rectTransform, "VOLVER AL RESTAURANTE", "success", new Vector2(_conRival ? 0f : 195f, -155f), new Vector2(370f, 84f), () => Cerrar(true));
            if (!_conRival) Boton("OtraVez", cartel.rectTransform, "OTRA VEZ", "primary", new Vector2(-195f, -155f), new Vector2(370f, 84f), () => { Cerrar(true); Practicar(); });
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(volver.gameObject);
            if (gane)
            {
                _chefYo.Celebrar();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelUp();
            }
        }

        private void PedirSalida()
        {
            if (_mostroResultado || Time.unscaledTime < _salirHasta)
            {
                Cerrar(true);
                return;
            }
            _salirHasta = Time.unscaledTime + 3f;
            Avisar((_bolsa.Cerrada ? "Si sales pierdes la partida." : "Si sales pierdes la partida y tu apuesta.") + " Toca SALIR otra vez para confirmar", 3f);
        }

        public void Cerrar(bool desconectar)
        {
            if (Activa != this) return;
            Activa = null;
            if (!_bolsa.Cerrada)
            {
                // Se sale a media partida: pierde su apuesta y se le avisa al otro, que se la gana.
                CerrarApuesta(FinApuesta.Perdida);
                Enviar(NetworkPacketType.Disconnect, null);
            }
            StopAllCoroutines();
            if (_musicaCallada) CallarMusica(false);
            _vs.OnScoresUpdated -= PintarVentas;
            _vs.OnRoundEnded -= AlTerminarRonda;
            _vs.OnMatchEnded -= AlTerminar;
            if (_red != null) _red.OnOnlineRecord -= AlRecibirRecord;
            _vs.ResetMatch();
            Time.timeScale = _tiempoAntes;
            Application.runInBackground = _segundoPlanoAntes;
            Destroy(gameObject);
            if (desconectar && _conRival && MultiplayerManager.Instance != null) MultiplayerManager.Instance.DisconnectSession();
        }

        private void OnDestroy()
        {
            if (Activa == this) Cerrar(false); // cambio de escena con la partida abierta
        }
    }
}
