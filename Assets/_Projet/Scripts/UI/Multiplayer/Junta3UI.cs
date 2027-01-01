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
using VillaDelChef.Network.Contenido;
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
            var rumbo = Rumbo(d);
            AlDeslizar?.Invoke(Celda, new Celda(Celda.X + rumbo.x, Celda.Y + rumbo.y));
        }

        /// <summary>Hacia dónde va el dedo. A lo derecho se le da un poco más de margen que a las esquinas.</summary>
        public static Vector2Int Rumbo(Vector2 d)
        {
            float x = Mathf.Abs(d.x), y = Mathf.Abs(d.y);
            return new Vector2Int(x > y * 0.5f ? (int)Mathf.Sign(d.x) : 0, y > x * 0.5f ? (int)Mathf.Sign(d.y) : 0);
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
            "rec_completo_italiano", "rec_mote_huesillos", "rec_te", "rec_ensalada_chilena", "rec_leche_asada", "rec_humitas", "rec_fries"
        };

        /// <summary>Dibujo del platillo de cada tipo de ficha.</summary>
        internal static Sprite DibujoDe(int tipo)
        {
            var receta = Resources.Load<RecipeSO>("Recipes/" + Recetas[tipo]);
            return receta == null ? null : receta.finishedDishSprite != null ? receta.finishedDishSprite : receta.icon;
        }

        private const int Lado = Junta3Logica.Lado;
        private const float Paso = 114f;
        private const float PasoRival = 54f;
        private const float PausaEntreRondas = 5f;
        private static readonly Vector2 LugarChefYo = new Vector2(-845f, -290f);
        private static readonly Vector2 LugarChefRival = new Vector2(845f, -330f);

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
        private EscenarioVs _escenario;
        private bool _esDeDia;
        private EscenarioExtra _extra; // escenario descargado; null = uno de los 7
        private Sprite _fondoExtra;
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
        private GameObject _sombraYo;
        private GameObject _sombraRival;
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
        private bool _jugoRonda4;
        private bool _empatePorAcuerdo;
        private ResultadoAsalto? _resultadoRonda3;
        private bool _enRonda4Tablero;
        private bool _ronda4EnMarcha;
        private float _tiempoRonda4;
        private int _ventasRonda4Local;
        private int _ventasRonda4Rival;
        private bool _terminoRonda4Local;
        private bool _terminoRonda4Rival;
        private ChefVsChefPayload _scoreRonda4Temprano;
        private string _record = "";
        private Text _textoRecord;
        private int _ultimoSegundo = -1;
        private MultiplayerManager _red;
        private float _avisoHasta;
        private float _salirHasta;
        private float _tiempoAntes;
        private bool _segundoPlanoAntes;
        private static readonly Color FondoFrase = new Color(1f, 0.97f, 0.88f);
        private AudioSource _suspenso;
        private bool _musicaCallada;
        private MusicaVs _musica;
        private int _cancionDuelo = 1;
        private bool _suspensoIniciado;
        private GameObject _botonSalir;

        // Rival de práctica
        private System.Random _azar;
        private float _proximaJugada;
        private int _ventasMaquina;
        private int _platosMaquina;

        private static bool EnMarcha => Activa != null && Activa._vs != null &&
            ((Activa._vs.State == ChefVsChefState.InMatch && Activa._vs.Arranque <= 0f) || (Activa._enRonda4Tablero && Activa._ronda4EnMarcha));

        /// <summary>Partida contra la máquina.</summary>
        public static Junta3UI Practicar(ModoVs modo = ModoVs.Completo) => PracticaLocal(modo, null);
        public static Junta3UI PracticarRing(int dificultad) => PracticaLocal(ModoVs.SoloPelea, dificultad);

        /// <summary>Pelea local de historia contra un rival fijo. No requiere multijugador ni nivel.</summary>
        public static Junta3UI PelearContra(string personaje, string nombre, int dificultad, Action<bool> alTerminar)
        {
            var vs = Controlador();
            vs.Initialize(null);
            vs.Modo = ModoVs.SoloPelea;
            vs.StartMatch(); // es parte de la historia: no espera al nivel del multijugador

            int semilla = UnityEngine.Random.Range(1, int.MaxValue);
            var rival = new Rival { Traje = CharacterOutfit.Normal, Personaje = string.IsNullOrEmpty(personaje) ? "camilo" : personaje, Nombre = string.IsNullOrEmpty(nombre) ? "Rival" : nombre };
            var ui = Abrir(vs, semilla, true, rival, false, nivel: dificultad);
            if (ui != null)
            {
                ui._alTerminarHistoria = alTerminar;
                ui._avisoHistoriaEnviado = false;
                ui._esHistoria = true;
            }
            return ui;
        }

        private int? nivelRing;
        private Action<bool> _alTerminarHistoria;
        private bool _avisoHistoriaEnviado;
        private bool _esHistoria;
        private static Junta3UI PracticaLocal(ModoVs modo, int? nivel)
        {
            if (nivel.HasValue && VsPiezas.Una("fondo_ring") == null) return null;
            if (!ChefVsChefController.IsVsModeUnlocked) return null;
            var vs = Controlador();
            vs.Initialize(null);
            vs.Modo = modo;
            if (!vs.TryStartMatch(out _)) return null;

            int semilla = UnityEngine.Random.Range(1, int.MaxValue);
            var chefs = CharacterCatalog.GetIds(CharacterFilter.Helper);
            string yo = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave?.selectedPlayerCharacterID : null;
            chefs.Remove(yo);
            string rival = ChefsDePrueba?.Length > 1 ? ChefsDePrueba[1] : chefs.Count > 0 ? chefs[semilla % chefs.Count] : "camilo";
            var maquina = new Rival { Personaje = rival };
            if (ChefsDePrueba?.Length > 1) maquina.Nombre = CharacterCatalog.Load(rival)?.displayName ?? rival;
            return Abrir(vs, semilla, true, maquina, false, nivel: nivel);
        }

        /// <summary>Partida contra otra persona. La partida ya debe estar iniciada en el controlador.</summary>
        public static Junta3UI AbrirConRival(ChefVsChefController vs, int semilla, bool soyAnfitrion, Rival rival, int apuesta = 0, ModoVs modo = ModoVs.Completo,
            string[] escenarios = null)
        {
            if (vs != null && vs.Modo != modo) vs.Modo = modo;
            return Abrir(vs, semilla, soyAnfitrion, rival, true, apuesta, escenarios);
        }

        private static ChefVsChefController Controlador()
        {
            if (ChefVsChefController.Instance != null) return ChefVsChefController.Instance;
            return new GameObject("ChefVsChefController").AddComponent<ChefVsChefController>();
        }

        private static Junta3UI Abrir(ChefVsChefController vs, int semilla, bool soyAnfitrion, Rival rival, bool conRival, int apuesta = 0, string[] escenarios = null, int? nivel = null)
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
            ui.nivelRing = nivel;
            ui.Preparar(vs, semilla, soyAnfitrion, rival, conRival, apuesta, escenarios);
            return ui;
        }

        private void Preparar(ChefVsChefController vs, int semilla, bool soyAnfitrion, Rival rival, bool conRival, int apuesta, string[] escenarios)
        {
            _votacionEmpate.Limpiar();
            _scoreRonda4Temprano = null;
            _resultadoRonda3 = null;
            _vs = vs;
            _semilla = semilla;
            _esDeDia = CieloDePrueba ?? EscenarioPelea.EsDeDia(_semilla);
            // Contra la máquina valen todos los descargados; entre dos personas, solo los que tienen ambos.
            ElegirEscenario(conRival ? escenarios ?? Array.Empty<string>() : ContenidoRemoto.ClavesEscenarios());
            _soyAnfitrion = soyAnfitrion;
            _rival = rival ?? new Rival();
            _conRival = conRival;
            Apostar(apuesta);
            _azar = new System.Random(semilla ^ 0x2545F491);
            _proximaJugada = 3f;

            _tiempoAntes = Time.timeScale;
            Time.timeScale = 0f;
            _segundoPlanoAntes = Application.runInBackground;
            Application.runInBackground = true; // al cambiar de ventana el rival sigue jugando

            _raiz = (RectTransform)transform;
            CallarMusica(true);
            _musica = gameObject.AddComponent<MusicaVs>();
            _suspensoIniciado = false;
            LeerDatosPropios();

            if (_vs.Modo != ModoVs.SoloPelea)
            {
                NuevosTableros();
                for (int i = 0; i < Recetas.Length; i++)
                {
                    var receta = Resources.Load<RecipeSO>("Recipes/" + Recetas[i]);
                    if (receta == null) { Debug.LogError("[Junta3UI] Falta la receta " + Recetas[i]); continue; }
                    _dibujos[i] = DibujoDe(i);
                    _precios[i] = receta.sellPrice;
                }
                Dibujar();
            }

            _vs.OnScoresUpdated += PintarVentas;
            _vs.OnRoundEnded += AlTerminarRonda;
            _vs.OnMatchEnded += AlTerminar;
            _red = _conRival ? MultiplayerManager.Instance : null;
            if (_red != null) _red.OnOnlineRecordConEmpates += AlRecibirRecordConEmpates;
            PintarVentas(0, 0);
            PintarMarcador();
            if (_vs.Modo == ModoVs.SoloPelea)
            {
                _musica.PrepararPelea();
                if (Application.isPlaying) StartCoroutine(IniciarSoloPelea());
                return;
            }
            _musica.PrecargarTableros(_vs.Modo == ModoVs.SoloConecta3 ? 3 : ChefVsChefController.RondasDeTablero);
            _musica.Tablero(_vs.Ronda);
            Avisar("Junta 3 platillos iguales, también en diagonal.\n¡Quien venda más gana la ronda!", 5f + VsPresentacion.Duracion);
            // El reloj espera la presentación; los dos equipos muestran la misma.
            _vs.EsperarInicio(VsPresentacion.Duracion);
            StartCoroutine(VsPresentacion.Mostrar(_raiz, LadoYo, LadoRival, TituloPresentacion(), PiePresentacion()));
        }

        private void LeerDatosPropios()
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (!string.IsNullOrEmpty(save?.selectedPlayerCharacterID)) _miPersonaje = save.selectedPlayerCharacterID;
            if (ChefsDePrueba?.Length > 0) _miPersonaje = ChefsDePrueba[0];
            if (!string.IsNullOrEmpty(save?.playerName)) _miNombre = save.playerName;
            _miTraje = TrajeDeChef(PlayerController.ResolveSavedOutfit(save));
        }

        private IEnumerator IniciarSoloPelea()
        {
            var armada = ArmarEscenaPelea(true);
            _musica?.Entrada(1, MusicaVs.SegundosEntradaSoloPelea);
            yield return VsPresentacion.Mostrar(_raiz, LadoYo, LadoRival, TituloPresentacion(), PiePresentacion());
            if (_rivalSeFue)
            {
                _musica?.Apagar(MusicaVs.CorteNocaut);
                Destroy(armada.Escena.gameObject);
                _peleando = false;
                _abandono = true;
                CerrarApuestaSegunResultado();
                MostrarResultado(false);
                yield break;
            }
            yield return Pelear(armada);
            if (_vs.HayEmpateDePartida && !_rivalSeFue)
            {
                yield return MostrarEmpateYDecidir();
                if (_jugoRonda4 && !_rivalSeFue)
                    yield return PelearRonda4();
            }
            MostrarResultado(true);
        }

        private string TituloPresentacion()
        {
            switch (_vs.Modo)
            {
                case ModoVs.SoloConecta3: return "SOLO CONECTA 3";
                case ModoVs.SoloPelea: return "PURA PELEA";
                default: return "CHEF VS CHEF";
            }
        }

        private string PiePresentacion()
        {
            if (_bolsa.Monto > 0)
            {
                switch (_vs.Modo)
                {
                    case ModoVs.SoloConecta3: return TextoPozo + " · al mejor de 3 rondas";
                    case ModoVs.SoloPelea: return TextoPozo + " · al mejor de 3 asaltos";
                    default: return TextoPozo + " · el que gana se lo lleva todo";
                }
            }
            switch (_vs.Modo)
            {
                case ModoVs.SoloConecta3: return "Al mejor de 3 rondas · ¡sin pelea!";
                case ModoVs.SoloPelea: return "Al mejor de 3 asaltos · ¡directo a los combos!";
                default: return "2 rondas de conectar 3 · si empatan, ¡pelea!";
            }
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

            _luzYo = Realce(new Vector2(-300f, -78f), Lado * Paso + 56f, RojoVs, out _sombraYo);
            _luzRival = Realce(new Vector2(520f, -30f), Lado * PasoRival + 44f, AzulVs, out _sombraRival);
            _mesa = Panel("MiMesa", new Vector2(-300f, -78f), Lado * Paso + 56f);
            _mesaRival = Panel("MesaRival", new Vector2(520f, -30f), Lado * PasoRival + 44f);
            var cintaRival = Placa("CintaRival", _raiz, AzulVs, new Vector2(520f, 228f), new Vector2(380f, 58f));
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
                    _fichas[x, y] = CrearFicha(_mesa, _tablero != null ? _tablero[c] : 0, Lugar(c), Paso * 0.86f);
                    _fichasRival[x, y] = CrearFicha(_mesaRival, _tableroRival != null ? _tableroRival[c] : 0, LugarRival(c), PasoRival * 0.86f);
                }

            _marca = Placa("Elegida", _mesa, new Color(1f, 0.70f, 0.12f, 0.85f), Vector2.zero, Vector2.one * (Paso + 2f)).rectTransform;
            _marca.gameObject.SetActive(false);

            _chefYo = Junta3Chef.Crear(_raiz, _miPersonaje, _miTraje, Vector2.down, 350f);
            _chefRival = Junta3Chef.Crear(_raiz, _rival.Personaje, TrajeDeChef(_rival.Traje), Vector2.down, 350f);
            RestaurarChefs();

            Cartel("Yo", -1, _miNombre, _miPersonaje, _miTraje, out _ventasYo);
            Cartel("Rival", 1, _rival.Nombre, _rival.Personaje, TrajeDeChef(_rival.Traje), out _ventasRival);
            // Barra de tira y afloja: el color que avanza es el que va ganando la ronda.
            _adornos.Add(Placa("MarcoPulso", _raiz, Dorado, new Vector2(0f, 392f), new Vector2(820f, 40f)).gameObject);
            _adornos.Add(Imagen("PulsoRival", _raiz, null, AzulVs, new Vector2(0f, 392f), new Vector2(800f, 24f)).gameObject);
            _pulso = Franja(_raiz, 1, RojoVs, 800f, 24f, 392f);
            _adornos.Add(_pulso.gameObject);
            _estrella = Imagen("Estrella", _raiz, Resources.Load<Sprite>("UI/Icons/ui_icon_star_3d"), Color.white, new Vector2(0f, 392f), new Vector2(58f, 58f)).rectTransform;
            _adornos.Add(_estrella.gameObject);
            _reloj = Texto("Reloj", _raiz, "", 58, Dorado, new Vector2(0f, 488f), new Vector2(260f, 70f));
            _adornos.Add(_reloj.gameObject);
            _marcador = Texto("Marcador", _raiz, "", 26, Crema, new Vector2(0f, 436f), new Vector2(510f, 40f));
            _marcador.resizeTextForBestFit = true; _marcador.resizeTextMinSize = 14; _marcador.resizeTextMaxSize = 26;
            _adornos.Add(_marcador.gameObject);
            _aviso = Texto("Aviso", _raiz, "", 26, Crema, new Vector2(520f, -300f), new Vector2(620f, 90f));
            var salir = Boton("Salir", _raiz, "SALIR", "danger", new Vector2(520f, -480f), new Vector2(220f, 66f), PedirSalida);
            salir.navigation = new Navigation { mode = Navigation.Mode.None };
            _botonSalir = salir.gameObject;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_casillas[Lado / 2, Lado / 2].gameObject);
        }

        internal static CharacterOutfit TrajeDeChef(CharacterOutfit traje) =>
            traje == CharacterOutfit.Normal || traje == CharacterOutfit.ChefBlack
                ? traje : CharacterOutfit.ChefWhite;

        private RectTransform Panel(string nombre, Vector2 lugar, float lado)
        {
            var marco = Imagen(nombre, _raiz, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, lugar, Vector2.one * lado);
            if (marco.sprite != null) marco.type = Image.Type.Sliced;
            return marco.rectTransform;
        }

        /// <summary>Sombra y filo de color detrás de un tablero; el filo late cuando ese chef va ganando.</summary>
        private Image Realce(Vector2 lugar, float lado, Color color, out GameObject sombra)
        {
            sombra = Placa("SombraMesa", _raiz, new Color(0f, 0f, 0f, 0.5f), lugar + new Vector2(12f, -16f), Vector2.one * (lado + 26f)).gameObject;
            _adornos.Add(sombra);
            var filo = Placa("Filo", _raiz, color, lugar, Vector2.one * (lado + 24f));
            _adornos.Add(filo.gameObject);
            return filo;
        }

        private void PintarPulso()
        {
            int yo = _enRonda4Tablero ? _ventasRonda4Local : _vs.LocalSalesCoins;
            int rival = _enRonda4Tablero ? _ventasRonda4Rival : _vs.OpponentSalesCoins;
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
            _adornos.Add(Placa("Fondo" + nombre, _raiz, lado < 0 ? RojoVs : AzulVs, lugar, new Vector2(436f, 122f)).gameObject);
            _adornos.Add(Retrato(_raiz, lado, id, traje, new Vector2(lado * 330f, 474f), 122f));
            var cartel = Imagen("Cartel" + nombre, _raiz, Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice"), Color.white, lugar, new Vector2(414f, 100f));
            if (cartel.sprite != null) cartel.type = Image.Type.Sliced;
            _adornos.Add(cartel.gameObject);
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
            if (_ventasYo != null) _ventasYo.text = ChileanCurrency.Format(yo);
            if (_ventasRival != null) _ventasRival.text = ChileanCurrency.Format(rival);
        }

        private void PintarMarcador()
        {
            if (_marcador == null) return;
            string pozo = _bolsa.Monto > 0 ? " · " + TextoPozo : "";
            if (_vs.Modo == ModoVs.SoloPelea)
            {
                _marcador.text = $"Pura Pelea · {_asaltosLocal} a {_asaltosRival}{pozo}";
                return;
            }
            int total = _vs.Modo == ModoVs.SoloConecta3 ? _vs.TotalRondas : ChefVsChefController.RondasDeTablero + 1;
            _marcador.text = $"Ronda {_vs.Ronda} de {total} · {_vs.RondasLocal} a {_vs.RondasRival}{pozo}";
        }

        private void Avisar(string texto, float segundos = 2f)
        {
            if (_aviso == null) return;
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

            if (_aviso != null && _aviso.text.Length > 0 && Time.unscaledTime > _avisoHasta) _aviso.text = "";
            Suspenso(_enRonda4Tablero ? (_ronda4EnMarcha ? _tiempoRonda4 : 0f) : EnMarcha ? _vs.RemainingTime : _tiempoPelea);
            if (!_peleando && _pulso != null) PintarPulso();
            if (_enRonda4Tablero || !EnMarcha) return;
            int quedan = Mathf.CeilToInt(_vs.RemainingTime);
            if (quedan != _ultimoSegundo)
            {
                _ultimoSegundo = quedan;
                _reloj.text = $"{quedan / 60}:{quedan % 60:00}";
            }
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
            if (_marca != null) _marca.gameObject.SetActive(c.HasValue);
            if (c.HasValue && _marca != null) _marca.anchoredPosition = Lugar(c.Value);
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
                bool cuenta = EnMarcha && (_enRonda4Tablero ? _tiempoRonda4 > 0f : _vs.RemainingTime > 0f);
                if (_enRonda4Tablero)
                {
                    if (cuenta)
                    {
                        _ventasRonda4Local += Mathf.Max(0, venta) + Mathf.Max(0, propina);
                        PintarVentas(_ventasRonda4Local, _ventasRonda4Rival);
                        EnviarScoreRonda4(false);
                    }
                }
                else
                {
                    _vs.RecordLocalDishSale(venta, propina, 1f);
                }
                Vector2 centro = Vector2.zero;
                foreach (var c in g.Celdas)
                {
                    centro += Lugar(c) / g.Celdas.Count;
                    quitadas.Add(_fichas[c.X, c.Y]);
                    _fichas[c.X, c.Y] = null;
                }
                foreach (var c in g.Celdas) StartCoroutine(Chispa(_mesa, Lugar(c), 130f, Color.white));
                Unir(g);
                StartCoroutine(Onda(_mesa, centro, 220f + 60f * g.Celdas.Count));
                if (cuenta) StartCoroutine(Flotar(centro, ChileanCurrency.FormatGain(venta + propina), cadena));
            }
            Sonido(0.9f + 0.12f * cadena);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
            StartCoroutine(Saltito(_chefYo.Rect));
            yield return Animar(0.16f, t => { foreach (var f in quitadas) f.rectTransform.localScale = Vector3.one * (t < 0.3f ? 1f + t * 0.6f : 1.18f * (1f - t)); });
            foreach (var f in quitadas) Destroy(f.gameObject);
        }

        /// <summary>Raya de luz por encima de cada fila de iguales, para que se note también la diagonal.</summary>
        private void Unir(Junta3Logica.Grupo g)
        {
            foreach (var a in g.Celdas)
                foreach (var b in g.Celdas)
                {
                    int dx = b.X - a.X, dy = b.Y - a.Y;
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != 2 || dx % 2 != 0 || dy % 2 != 0 || dx < 0 || (dx == 0 && dy < 0)) continue;
                    if (!g.Celdas.Contains(new Celda(a.X + dx / 2, a.Y + dy / 2))) continue;
                    Vector2 desde = Lugar(a), hasta = Lugar(b);
                    var raya = Imagen("Union", _mesa, VsEfectos.Brillo, Dorado, (desde + hasta) * 0.5f, new Vector2((hasta - desde).magnitude + Paso * 1.3f, 54f));
                    raya.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                    StartCoroutine(Apagar(raya, 0.3f));
                }
        }

        private static IEnumerator Apagar(Image dibujo, float segundos)
        {
            Color color = dibujo.color;
            yield return Animar(segundos, t => { if (dibujo != null) dibujo.color = new Color(color.r, color.g, color.b, color.a * (1f - t)); });
            if (dibujo != null) Destroy(dibujo.gameObject);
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
                return;
            }
            if (!_suspensoIniciado)
            {
                _suspensoIniciado = true;
                _musica?.Apagar(MusicaVs.ApagadoSuspenso);
            }
            if (_suspenso == null)
            {
                _suspenso = gameObject.AddComponent<AudioSource>();
                _suspenso.playOnAwake = false;
                _suspenso.spatialBlend = 0f;
                _suspenso.clip = Resources.Load<AudioClip>("Music/VS/ultimos_segundos");
            }
            if (_suspenso.clip == null) return;
            AudioSource musica = AudioManager.ExistingInstance != null ? AudioManager.ExistingInstance.musicSource : null;
            float volumenMusica = musica != null ? musica.volume : 0f;
            bool bloqueada = AudioManager.MusicBlocked || (musica != null && musica.mute);
            _suspenso.volume = bloqueada ? 0f : volumenMusica; // respeta el volumen de música que eligió el jugador
            _suspenso.mute = bloqueada;
            float lugar = SegundosSuspenso - quedan;
            if (!_suspenso.isPlaying)
            {
                _suspenso.Play();
                _suspenso.time = lugar;
            }
            else if (Mathf.Abs(_suspenso.time - lugar) > 0.3f) _suspenso.time = lugar;
            if (!_mostroResultado && (!_musicaCallada || (musica != null && musica.isPlaying))) CallarMusica(true);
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
        /// <summary>La revisión automática puede fijar el escenario de pelea.</summary>
        internal static EscenarioVs? EscenarioDePrueba;
        /// <summary>La revisión automática puede fijar si el Cerro se juega de día (true) o de noche (false).</summary>
        internal static bool? CieloDePrueba;

        internal static Sprite SpriteEscenario(EscenarioVs escenario)
        {
            var sprite = VsPiezas.Una(EscenarioPelea.Dibujo(escenario));
            return sprite != null ? sprite : VsPiezas.Una(EscenarioPelea.Dibujo(EscenarioVs.Cocina));
        }

        private void ElegirEscenario(string[] extras)
        {
            LiberarEscenarioExtra();
            if (nivelRing.HasValue) { _escenario = EscenarioVs.Ring; return; }
            if (EscenarioDePrueba.HasValue) { _escenario = EscenarioDePrueba.Value; return; }
            int i = EscenarioPelea.ElegirIndice(_semilla, extras.Length);
            _escenario = i < 7 ? (EscenarioVs)i : EscenarioVs.Cocina;
            if (i < 7) return;
            var extra = ContenidoRemoto.Escenario(extras[i - 7]);
            if (extra == null) return;
            _fondoExtra = ContenidoRemoto.CargarSprite(!_esDeDia && extra.RutaNoche != null ? extra.RutaNoche : extra.RutaDia);
            if (_fondoExtra != null) _extra = extra; // si el dibujo no se puede leer, queda la cocina
        }

        private Sprite FondoEscenario() => _fondoExtra != null ? _fondoExtra : SpriteEscenario(_escenario);

        private string NombreEscenario() => _extra != null ? _extra.Nombre : EscenarioPelea.Nombre(_escenario);

        private void LiberarEscenarioExtra()
        {
            ContenidoRemoto.Liberar(_fondoExtra);
            _fondoExtra = null;
            _extra = null;
        }

        private void JugarMaquina()
        {
            if (EmpateForzado && !_enRonda4Tablero)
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
            int ganado = AplicarEnRival(jugada.Key, jugada.Value);
            if (_enRonda4Tablero)
            {
                _ventasRonda4Rival += ganado;
                PintarVentas(_ventasRonda4Local, _ventasRonda4Rival);
                return;
            }
            _ventasMaquina += ganado;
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
            int ultimoSegundo = -1;
            float hasta = Time.realtimeSinceStartup + PausaEntreRondas;
            while (Time.realtimeSinceStartup < hasta || _ocupado)
            {
                int seg = Mathf.Max(1, Mathf.CeilToInt(hasta - Time.realtimeSinceStartup));
                if (seg != ultimoSegundo)
                {
                    ultimoSegundo = seg;
                    cuenta.text = $"La ronda {_vs.Ronda + 1} empieza en {seg}";
                }
                yield return null;
            }
            Destroy(velo.gameObject);
            if (_vs.State != ChefVsChefState.RoundEnded) yield break; // el rival se fue
            _vs.SiguienteRonda();
            _suspensoIniciado = false;
            _musica?.Tablero(_vs.Ronda);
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
            if (_vs.Modo == ModoVs.SoloPelea) { Elegir(null); return; }
            if (!_vs.HayDesempate && !_vs.HayEmpateDePartida) CerrarApuestaSegunResultado();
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
            if (_rivalSeFue) _musica?.Apagar(MusicaVs.CorteNocaut);
            bool peleo = _vs.HayDesempate;
            if (peleo)
            {
                yield return Pelear();
                if (_vs.HayEmpateDePartida && !_rivalSeFue)
                {
                    yield return MostrarEmpateYDecidir();
                    if (_jugoRonda4 && !_rivalSeFue)
                        yield return PelearRonda4();
                }
            }
            else if (_vs.HayEmpateDePartida)
            {
                yield return MostrarEmpateYDecidir();
                if (_jugoRonda4 && !_rivalSeFue)
                    yield return JugarRonda4Tablero();
            }
            else
            {
                Reportar();
            }
            MostrarResultado(peleo || (_jugoRonda4 && _vs.Modo != ModoVs.SoloConecta3));
        }

        /// <summary>Se avisa apenas se sabe quién ganó, antes de que alguien pueda cerrar la partida.</summary>
        private void Reportar()
        {
            CerrarApuestaSegunResultado();
            if (_red == null || _abandono) return;
            bool empate = _vs.WinnerId == "Empate";
            bool gane = _vs.IsLocalWinner && !empate;
            if (_vs.Modo == ModoVs.SoloPelea)
                _red.ReportarResultadoVs(new[] { _asaltosAntesRonda4Local }, new[] { _asaltosAntesRonda4Rival }, gane, empate, _vs.Modo);
            else
                _red.ReportarResultadoVs(_vs.VentasPorRondaLocal, _vs.VentasPorRondaRival, gane, empate, _vs.Modo);
        }

        private void AlRecibirRecordConEmpates(int ganadas, int perdidas, int empatadas)
        {
            _record = $"Tus partidas por internet: {ganadas} ganadas · {perdidas} perdidas · {empatadas} empatadas";
            if (_textoRecord != null) _textoRecord.text = _record;
        }

        public void SincronizarRonda4(ChefVsChefPayload payload)
        {
            if (payload == null || payload.round != 4) return;
            if (!_enRonda4Tablero)
            {
                if (_scoreRonda4Temprano == null) _scoreRonda4Temprano = payload;
                return;
            }
            _ventasRonda4Rival = payload.totalSalesCoins > 0 ? payload.totalSalesCoins : payload.score;
            PintarVentas(_ventasRonda4Local, _ventasRonda4Rival);
            if (payload.isMatchOver) _terminoRonda4Rival = true;
        }

        private void EnviarScoreRonda4(bool final)
        {
            if (!_conRival) return;
            Enviar(NetworkPacketType.ChefVsChefScoreSync, new ChefVsChefPayload
            {
                round = 4,
                remainingTimeSeconds = _tiempoRonda4,
                score = _ventasRonda4Local,
                totalSalesCoins = _ventasRonda4Local,
                isMatchOver = final,
                winnerId = _vs != null ? _vs.WinnerId : ""
            });
        }

        private IEnumerator JugarRonda4Tablero()
        {
            _enRonda4Tablero = true;
            _ronda4EnMarcha = false;
            _ventasRonda4Local = _ventasRonda4Rival = 0;
            _terminoRonda4Local = _terminoRonda4Rival = false;
            _suspensoIniciado = false;
            _ultimoSegundo = -1;

            _musica?.PrecargarDesempate();
            _musica?.EntradaDesempate(MusicaVs.SegundosEntradaDuelo);
            yield return VsPresentacion.Mostrar(_raiz, LadoYo, LadoRival, "RONDA 4 · DESEMPATE FINAL", "Aquí se define todo");
            if (_rivalSeFue)
            {
                _enRonda4Tablero = false;
                _abandono = true;
                yield break;
            }
            if (_empatePorAcuerdo)
            {
                _enRonda4Tablero = false;
                _vs.ResolverResultadoFinal(ResultadoAsalto.Empate);
                Reportar();
                yield break;
            }

            int semillaR4 = DesempateVs.SemillaRonda4(_semilla);
            _tablero = new Junta3Logica(semillaR4);
            _tableroRival = new Junta3Logica(semillaR4);
            for (int x = 0; x < Lado; x++)
                for (int y = 0; y < Lado; y++)
                {
                    _fichas[x, y].sprite = _dibujos[_tablero[x, y]];
                    _fichasRival[x, y].sprite = _dibujos[_tableroRival[x, y]];
                }
            PintarVentas(0, 0);
            if (_scoreRonda4Temprano != null)
            {
                var temprano = _scoreRonda4Temprano;
                _scoreRonda4Temprano = null;
                SincronizarRonda4(temprano);
            }
            if (_marcador != null)
            {
                string pozo = _bolsa.Monto > 0 ? " · " + TextoPozo : "";
                _marcador.text = $"RONDA 4 · DESEMPATE FINAL{pozo}";
            }
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_casillas[Lado / 2, Lado / 2].gameObject);

            _tiempoRonda4 = DesempateVs.DuracionRonda4Tablero;
            _ronda4EnMarcha = true;
            _musica?.Desempate();
            Avisar("¡Ronda 4 · Desempate Final! Quien venda más en 60 s gana.", 4f);

            float ultimaSync = 0f;
            while (_tiempoRonda4 > 0f && !_rivalSeFue)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.25f);
                if (PauseMenuUI.IsPaused && !_conRival) { yield return null; continue; }

                _tiempoRonda4 = Mathf.Max(0f, _tiempoRonda4 - dt);
                int quedan = Mathf.CeilToInt(_tiempoRonda4);
                if (quedan != _ultimoSegundo)
                {
                    _ultimoSegundo = quedan;
                    _reloj.text = $"{quedan / 60}:{quedan % 60:00}";
                }
                bool apuro = _tiempoRonda4 <= SegundosSuspenso;
                _reloj.color = apuro ? new Color(1f, 0.45f, 0.35f) : Dorado;
                _reloj.rectTransform.localScale = Vector3.one * (apuro ? 1f + 0.35f * Mathf.Pow(1f - (quedan - _tiempoRonda4), 4f) : 1f);

                if (_conRival && Time.unscaledTime - ultimaSync > 0.8f)
                {
                    ultimaSync = Time.unscaledTime;
                    EnviarScoreRonda4(false);
                }
                if (!_conRival && quedan > 0) JugarMaquina();
                yield return null;
            }

            _ronda4EnMarcha = false;
            Elegir(null);
            _reloj.text = "0:00";
            while (_ocupado) yield return null;

            if (_conRival && !_rivalSeFue)
            {
                _terminoRonda4Local = true;
                EnviarScoreRonda4(true);
                float espera = 4f;
                while (!_terminoRonda4Rival && !_rivalSeFue && espera > 0f)
                {
                    espera -= Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            if (_rivalSeFue)
            {
                _enRonda4Tablero = false;
                _abandono = true;
                yield break;
            }

            ResultadoAsalto resR4 = _ventasRonda4Local > _ventasRonda4Rival ? ResultadoAsalto.GanaLocal
                : _ventasRonda4Rival > _ventasRonda4Local ? ResultadoAsalto.GanaRival
                : ResultadoAsalto.Empate;
            _vs.ResolverResultadoFinal(resR4);
            _enRonda4Tablero = false;
            Reportar();
        }

        private static int Sumar(int[] ventas)
        {
            int total = 0;
            foreach (int v in ventas) total += v;
            return total;
        }

        /// <summary>
        /// Construye el texto de detalle del resultado final según el modo, las rondas o asaltos jugados y un eventual desempate en Ronda 4.
        /// </summary>
        public static string ArmarDetalleResultado(
            ModoVs modo,
            string miNombre,
            string rivalNombre,
            int[] ventasPorRondaLocal,
            int[] ventasPorRondaRival,
            int rondasLocal,
            int rondasRival,
            int asaltosLocal,
            int asaltosRival,
            bool peleo,
            ResultadoAsalto? resultadoRonda3,
            bool jugoRonda4,
            bool empatePorAcuerdo,
            bool abandono,
            string winnerId)
        {
            string yo = string.IsNullOrEmpty(miNombre) ? "Tú" : miNombre;
            string rival = string.IsNullOrEmpty(rivalNombre) ? "Rival" : rivalNombre;
            var lineas = new List<string>();

            if (modo == ModoVs.SoloPelea)
            {
                lineas.Add($"Asaltos: {asaltosLocal} a {asaltosRival}");
                if (abandono)
                    lineas.Add("El otro chef dejó la partida");
                else if (jugoRonda4)
                    lineas.Add(LineaRonda4(winnerId, yo, rival));
                else if (empatePorAcuerdo)
                    lineas.Add("Quedaron empatados por acuerdo");
                return string.Join("\n", lineas);
            }

            if (ventasPorRondaLocal != null && ventasPorRondaRival != null)
            {
                int rondas = Mathf.Min(ventasPorRondaLocal.Length, ventasPorRondaRival.Length);
                for (int i = 0; i < rondas; i++)
                    lineas.Add($"Ronda {i + 1}: {ChileanCurrency.Format(ventasPorRondaLocal[i])} contra {ChileanCurrency.Format(ventasPorRondaRival[i])}");
            }

            if (modo == ModoVs.Completo)
            {
                if (peleo)
                {
                    if (abandono && !jugoRonda4)
                    {
                        lineas.Add("El otro chef dejó la partida");
                    }
                    else
                    {
                        ResultadoAsalto resR3 = resultadoRonda3 ?? (jugoRonda4 || empatePorAcuerdo || winnerId == "Empate"
                            ? ResultadoAsalto.Empate
                            : winnerId == "Local" ? ResultadoAsalto.GanaLocal : ResultadoAsalto.GanaRival);
                        lineas.Add(resR3 == ResultadoAsalto.Empate
                            ? "Ronda 3: pelea, empate"
                            : $"Ronda 3: pelea, ganó {(resR3 == ResultadoAsalto.GanaLocal ? yo : rival)}");

                        if (abandono)
                            lineas.Add("El otro chef dejó la partida");
                        else if (jugoRonda4)
                            lineas.Add(LineaRonda4(winnerId, yo, rival));
                        else if (empatePorAcuerdo)
                            lineas.Add("Quedaron empatados por acuerdo");
                    }
                }
                else if (abandono)
                {
                    lineas.Add("El otro chef dejó la partida");
                }
            }
            else
            {
                if (abandono)
                    lineas.Add("El otro chef dejó la partida");
                else if (jugoRonda4)
                    lineas.Add(LineaRonda4(winnerId, yo, rival));
                else if (empatePorAcuerdo)
                    lineas.Add("Quedaron empatados por acuerdo");
                else if (rondasLocal == rondasRival && winnerId != "Empate")
                    lineas.Add("Empate en rondas: ganó quien vendió más en total");
            }

            return string.Join("\n", lineas);
        }

        private static string LineaRonda4(string winnerId, string miNombre, string rivalNombre)
        {
            if (winnerId == "Local") return $"Ronda 4: desempate, ganó {miNombre}";
            if (winnerId == "Opponent") return $"Ronda 4: desempate, ganó {rivalNombre}";
            return "Ronda 4: desempate, empate";
        }

        private void AvisarHistoria(bool gano)
        {
            if (_avisoHistoriaEnviado || _alTerminarHistoria == null) return;
            _avisoHistoriaEnviado = true;
            var cb = _alTerminarHistoria;
            _alTerminarHistoria = null;
            cb(gano);
        }

        private void MostrarResultado(bool peleo)
        {
            _mostroResultado = true;
            if (_alTerminarHistoria != null)
                AvisarHistoria(_vs != null && _vs.IsLocalWinner && !_abandono);
            if (!_conRival && !_abandono && _vs != null && !_esHistoria)
            {
                EstadisticasJugador.RegistrarResultadoVsMaquina(_vs.WinnerId == "Empate", _vs.IsLocalWinner);
            }
            VillaDelChef.Social.EstadisticasClient.ExistingInstance?.NotificarFinDeVs();
            _musica?.Apagar(0f);
            if (_suspenso != null) _suspenso.Stop();
            if (_musicaCallada) CallarMusica(false);
            // En Pura pelea nunca hubo tablero: detrás del resultado va el escenario de la partida.
            if (_vs.Modo == ModoVs.SoloPelea)
            {
                var fondoSprite = FondoEscenario();
                var fondoImg = Imagen("CocinaResultado", _raiz, fondoSprite, fondoSprite != null ? Color.white : Color.clear, new Vector2(0f, -40f), new Vector2(3200f, 1520f));
                if (fondoSprite == null) fondoImg.enabled = false;
            }
            var velo = Imagen("Resultado", _raiz, null, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, Vector2.zero);
            velo.raycastTarget = true;
            Estirar(velo.rectTransform);
            var cartel = Imagen("Cartel", velo.rectTransform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(900f, _bolsa.Monto > 0 ? 600f : 540f));
            if (cartel.sprite != null) cartel.type = Image.Type.Sliced;
            bool gane = _vs.IsLocalWinner;
            string titulo = gane ? "¡GANASTE!" : _vs.WinnerId == "Empate" ? "¡EMPATE!" : "GANÓ " + _rival.Nombre.ToUpperInvariant();
            var t = Texto("Titulo", cartel.rectTransform, titulo, 58, gane ? Verde : Granate, new Vector2(0f, 165f), new Vector2(780f, 90f));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 24; t.resizeTextMaxSize = 60;
            string detalle = ArmarDetalleResultado(
                _vs.Modo,
                _miNombre,
                _rival.Nombre,
                _vs.VentasPorRondaLocal,
                _vs.VentasPorRondaRival,
                _vs.RondasLocal,
                _vs.RondasRival,
                _asaltosAntesRonda4Local,
                _asaltosAntesRonda4Rival,
                peleo,
                _resultadoRonda3,
                _jugoRonda4,
                _empatePorAcuerdo,
                _abandono,
                _vs.WinnerId);
            var txtDetalle = Texto("Detalle", cartel.rectTransform, detalle,
                30, Tinta, new Vector2(0f, _bolsa.Monto > 0 ? 64f : 35f), new Vector2(780f, _bolsa.Monto > 0 ? 124f : 150f));
            txtDetalle.resizeTextForBestFit = true;
            txtDetalle.resizeTextMinSize = 16;
            txtDetalle.resizeTextMaxSize = 30;
            PintarApuesta(cartel.rectTransform, velo.rectTransform);
            if (_chefYo == null) _chefYo = Junta3Chef.Crear(_raiz, _miPersonaje, _miTraje, Vector2.down, 350f);
            if (_chefRival == null) _chefRival = Junta3Chef.Crear(_raiz, _rival.Personaje, TrajeDeChef(_rival.Traje), Vector2.down, 350f);
            RestaurarChefs();
            if (peleo && _vs.WinnerId != "Empate") PosarTrasPelea(gane);
            PintarFrases(velo.rectTransform);
            _textoRecord = Texto("Record", cartel.rectTransform, _record, 24, Granate, new Vector2(0f, -72f), new Vector2(780f, 40f));
            if (_conRival && _red != null) RivalSocialUI.Crear(velo.rectTransform, new Vector2(0f, -370f), _red.UltimoRivalId, _rival.Nombre);
            var volver = Boton("Volver", cartel.rectTransform, "VOLVER AL RESTAURANTE", "success", new Vector2((_conRival || _esHistoria) ? 0f : 195f, -155f), new Vector2(370f, 84f), () => Cerrar(true));
            if (!_conRival && !_esHistoria) Boton("OtraVez", cartel.rectTransform, "OTRA VEZ", "primary", new Vector2(-195f, -155f), new Vector2(370f, 84f), () => { var modo = _vs.Modo; Cerrar(true); Practicar(modo); });
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(volver.gameObject);
            if (gane)
            {
                if (!peleo) _chefYo.Celebrar();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayLevelUp();
            }
        }

        private void RestaurarChefs()
        {
            if (_chefYo != null)
            {
                _chefYo.Rect.anchoredPosition = LugarChefYo;
                _chefYo.Rect.localScale = Vector3.one;
                _chefYo.Rect.localRotation = Quaternion.identity;
            }
            if (_chefRival != null)
            {
                _chefRival.Rect.anchoredPosition = LugarChefRival;
                _chefRival.Rect.localScale = Vector3.one;
                _chefRival.Rect.localRotation = Quaternion.identity;
            }
        }

        /// <summary>Después de la pelea siguen con los dibujos de pelea: uno festeja y el otro quedó en el piso.</summary>
        private void PosarTrasPelea(bool gane)
        {
            _chefYo.Transformado = _chefRival.Transformado = true;
            _chefYo.Mirar(Vector2.right);
            _chefRival.Mirar(Vector2.left);
            _chefYo.Quieto();
            _chefRival.Quieto();
            var gano = gane ? _chefYo : _chefRival;
            if (!gano.TieneHojaPelea) gano.Celebrar();
            gano.Pose(PosePelea.Victoria, 0f);
            (gane ? _chefRival : _chefYo).Pose(PosePelea.Caido, 0f);
        }

        /// <summary>Cada chef comenta el resultado a su manera, parado a su lado del cartel.</summary>
        private void PintarFrases(RectTransform velo)
        {
            if (_vs.WinnerId == "Empate")
            {
                Frase(velo, _chefYo, -1, _miPersonaje, false, _semilla);
                Frase(velo, _chefRival, 1, _rival.Personaje, false, _semilla ^ 1);
                return;
            }
            bool gane = _vs.IsLocalWinner;
            // Si alguien dejó la partida, solo habla quien se quedó.
            if (gane || !_abandono) Frase(velo, _chefYo, -1, _miPersonaje, gane, _semilla);
            if (!gane || !_abandono) Frase(velo, _chefRival, 1, _rival.Personaje, !gane, _semilla);
        }

        private void Frase(RectTransform velo, Junta3Chef chef, int lado, string id, bool gana, int semillaFrase)
        {
            var lugar = new Vector2(lado * 712f, 36f);
            var punta = Placa("PuntaFrase", velo, FondoFrase, lugar + new Vector2(lado * 90f, -92f), new Vector2(44f, 44f));
            punta.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            var globo = Placa("Frase_" + (gana ? "gana" : "pierde"), velo, FondoFrase, lugar, new Vector2(450f, 190f));
            var t = Texto("Texto", globo.rectTransform, FrasesVs.Elegir(id, gana, semillaFrase), 34, Tinta, Vector2.zero, new Vector2(404f, 160f));
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 22; t.resizeTextMaxSize = 34;
            if (chef == null) return;
            chef.Rect.SetAsLastSibling(); // delante del velo, para ver quién habla
            StartCoroutine(Saltito(chef.Rect));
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
            _votacionEmpate.Limpiar();
            _scoreRonda4Temprano = null;
            if (!_bolsa.Cerrada)
            {
                // Se sale a media partida: pierde su apuesta y se le avisa al otro, que se la gana.
                CerrarApuesta(FinApuesta.Perdida);
                Enviar(NetworkPacketType.Disconnect, null);
            }
            // Pelea de historia: abandonar cuenta como perdida y el aviso llega una sola vez.
            if (_alTerminarHistoria != null && !_avisoHistoriaEnviado)
                AvisarHistoria(false);
            StopAllCoroutines();
            _musica?.Apagar(0f);
            if (_suspenso != null) _suspenso.Stop();
            if (_musicaCallada) CallarMusica(false);
            _vs.OnScoresUpdated -= PintarVentas;
            _vs.OnRoundEnded -= AlTerminarRonda;
            _vs.OnMatchEnded -= AlTerminar;
            if (_red != null) _red.OnOnlineRecordConEmpates -= AlRecibirRecordConEmpates;
            _vs.ResetMatch();
            _vs.Modo = ModoVs.Completo;
            Time.timeScale = _tiempoAntes;
            Application.runInBackground = _segundoPlanoAntes;
            Destroy(gameObject);
            Core.LiberadorMemoria.Programar(); // suelta las hojas de pelea cuando la pantalla ya no está
            if (desconectar && _conRival && MultiplayerManager.Instance != null) MultiplayerManager.Instance.DisconnectSession();
        }

        private void OnDestroy()
        {
            if (Activa == this) Cerrar(false); // cambio de escena con la partida abierta
            LiberarEscenarioExtra();
        }
    }
}
