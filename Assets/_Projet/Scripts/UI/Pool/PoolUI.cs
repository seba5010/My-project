using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Network.Transport;
using VillaDelChef.Pool;
using VillaDelChef.Save;
using VillaDelChef.UI.Casino;
using VillaDelChef.UI.Multiplayer;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VillaDelChef.UI.Pool
{
    public enum ModoJuegoPool
    {
        Menu = 0,
        UnJugador = 1,
        Multijugador = 2,
        DosEnAparato = 3,
        Practicar = 4
    }

    /// <summary>
    /// Pantalla principal de Pool El Taco Chueco (640x360 escalado x3 a 1920x1080).
    /// Cobro diario al entrar: Entrada $1.500 + Arriendo de equipo $5.000 (gratis con taco propio).
    /// Pagado el ingreso del día, todos los modos (Un Jugador, Multijugador, Dos en este aparato y Practicar) quedan libres.
    /// </summary>
    public sealed class PoolUI : MonoBehaviour
    {
        public static PoolUI Activa { get; private set; }
        public static bool Abierta => Activa != null;

        private const float Escala = 3f;
        private const float VueltaBolaPx = 50f;
        private const int PortPoolLan = 7777;

        private sealed class ZonaArrastre : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public Action<PointerEventData> AlPresionar;
            public Action<PointerEventData> AlArrastrar;
            public Action<PointerEventData> AlSoltar;

            public void OnPointerDown(PointerEventData eventData) => AlPresionar?.Invoke(eventData);
            public void OnDrag(PointerEventData eventData) => AlArrastrar?.Invoke(eventData);
            public void OnPointerUp(PointerEventData eventData) => AlSoltar?.Invoke(eventData);
        }

        private readonly struct CaidaAnimada
        {
            public readonly int Bola;
            public readonly Vector2 Inicio;
            public readonly Vector2 Tronera;
            public readonly float InicioTiempo;

            public CaidaAnimada(int bola, Vector2 inicio, Vector2 tronera, float inicioTiempo)
            {
                Bola = bola;
                Inicio = inicio;
                Tronera = tronera;
                InicioTiempo = inicioTiempo;
            }
        }

        private PoolFisica _fisica;
        private PoolReglas _reglas;
        private PoolRival _bot;
        private PoolRed _red;
        private ModoJuegoPool _modo = ModoJuegoPool.Menu;
        private NivelBotPool _nivelBot = NivelBotPool.Normal;
        private List<string> _rivalesDisponibles;
        private int _indiceRival;
        private string _idRivalActual = "camilo";
        private string _nombreRivalActual = "Rival";

        private bool _simulandoTiro;
        private bool _resultadoRegistrado;
        private bool _cerrando;
        private bool _pagandoIngreso;
        private readonly Dictionary<string, Sprite> _spritesTacos = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);

        // Apuestas (bot y red)
        private readonly BolsaApuesta _bolsa = new BolsaApuesta();
        private int _apuestaBotElegida;
        private int _ultimoMontoAcordado;
        private ApuestaVs _tratoRed;
        private bool _enAcuerdoRed;
        private int _jugadorQueSacaAcuerdo;
        private bool _partidaIniciadaEnAcuerdo;
        private bool _apuestaActivaEnPartida;

        // Apuntado y controles
        private float _anguloTaco;
        private float _fuerzaCarga; // 0..1
        private float _efectoX;
        private float _efectoY;
        private bool _cargandoFuerza;
        private bool _arrastrandoBlanca;
        private bool _animandoGolpe;
        private float _animGolpeT;
        private float _fuerzaGolpeVisual;

        // Bot timing (1.0 a 2.5 s)
        private bool _botPensando;
        private float _botInicioTiempo;
        private float _botDemoraObjetivo;
        private float _botAnguloVisual;
        private bool _botCalculoListo;
        private PoolRival.TiroElegido _botTiroListo;
        private readonly System.Random _botRng = new System.Random();

        // UI Roots
        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _escenaRoot;
        private RectTransform _mesaRoot;

        // Sprites y elementos de mesa
        private Sprite[,] _spritesBolas;
        private readonly Image[] _imgsBolas = new Image[PoolFisica.CantidadBolas];
        private readonly Image[] _imgsSombras = new Image[PoolFisica.CantidadBolas];
        private Image _imgTaco;
        private Image _imgTiza;
        private Image _lineaApunte;
        private Image _circuloFantasma;
        private Image _lineaSalida;

        // Barra superior (marco 640x34)
        private Image _imgAvatarRival;
        private Text _txtNombreJ0;
        private Text _txtNombreJ1;
        private Text _txtGrupoJ0;
        private Text _txtGrupoJ1;
        private Text _txtEstado;
        private Text _txtPozoMarco;
        private Text _txtRelojTurno;
        private (SucesoPool, int, int, int, bool, int, string)? _claveEstado;
        private long _pozoMostrado = long.MinValue;
        private int _segundosMostrados = int.MinValue;
        private readonly List<Image> _iconosMetidas0 = new List<Image>();
        private readonly List<Image> _iconosMetidas1 = new List<Image>();

        // Controles laterales (Fuerza y Efecto)
        private RectTransform _barraFuerzaRect;
        private Image _rellenoFuerza;
        private RectTransform _panelEfectoRect;
        private RectTransform _puntoEfecto;

        // Paneles modales de menú / red / resultado / desconexión
        private GameObject _panelInicio;
        private Image _imgRivalMenu;
        private Text _txtRivalMenu;
        private Text _txtRivalRecord;
        private Text _txtAvisoMenu;
        private readonly Button[] _btnsNivel = new Button[3];
        private readonly Button[] _btnsApuestaBot = new Button[4];
        private Text _txtApuestaBotHonor;

        private GameObject _panelMulti;
        private Text _txtCodigoSala;
        private Text _txtEstadoMulti;
        private InputField _inputCodigo;
        private Transform _listaWifi;
        private readonly List<GameObject> _itemsWifi = new List<GameObject>();

        private GameObject _panelAcuerdo;
        private Text _txtAcuerdoPozo;
        private Text _txtAcuerdoLimite;
        private Text _txtAcuerdoYo;
        private Text _txtAcuerdoOtro;
        private Text _txtAcuerdoAviso;
        private InputField _inputAcuerdoMonto;
        private Button _btnAcuerdoAceptar;
        private Text _txtAcuerdoAceptar;

        private GameObject _panelResultado;
        private Text _txtTituloResultado;
        private Text _txtDetalleResultado;
        private Button _btnOtraPartida;
        private Text _txtBtnOtra;

        private GameObject _panelDesconexion;
        private Text _txtDescMsg;
        private GameObject _panelConfirmarSalida;
        private Text _txtConfirmarSalida;
        private GameObject _panelPago;
        private Text _txtDetallePago;
        private Text _txtTotalPago;
        private Text _txtAvisoPago;
        private Button _btnCerrar;

        private readonly List<CaidaAnimada> _caidasAnimadas = new List<CaidaAnimada>();
        private bool[] _estabaEnMesa = new bool[PoolFisica.CantidadBolas];

        public PoolReglas Reglas => _reglas;
        public ModoJuegoPool Modo => _modo;
        public bool SimulandoTiro => _simulandoTiro;
        public bool TienePanelPagoAbierto => _panelPago != null && _panelPago.activeSelf;

        public static PoolUI Abrir()
        {
            if (Activa != null) return Activa;
            var ui = new GameObject("PoolUI_Root").AddComponent<PoolUI>();
            Activa = ui;
            ui.Inicializar();
            return ui;
        }

        private void Inicializar()
        {
            _fisica = new PoolFisica();
            _reglas = new PoolReglas(_fisica);
            _bot = new PoolRival();
            _rivalesDisponibles = PoolRival.ObtenerRivalesDisponibles();
            _indiceRival = _rivalesDisponibles.Count > 0 ? UnityEngine.Random.Range(0, _rivalesDisponibles.Count) : 0;
            ActualizarDatosRivalSeleccionado();

            CargarSpritesBolas();
            ConstruirUI();
            SuscribirRed(true);
            EscapeRouter.Register(this, Cerrar);

            var cobro = PoolCuenta.Actual.CalcularCobroIngreso();
            if (cobro.RequierePago)
                MostrarPanelPago(cobro);
            else
                MostrarMenuInicio();
        }

        private void CargarSpritesBolas()
        {
            var tex = Resources.Load<Texture2D>("UI/Pool/pool_bolas");
            if (tex == null || tex.width < 16 * 18 || tex.height < 16 * 18)
                return;

            _spritesBolas = new Sprite[16, 16];
            for (int col = 0; col < 16; col++)
            {
                for (int fila = 0; fila < 16; fila++)
                {
                    int x = col * 18;
                    int y = tex.height - (fila + 1) * 18;
                    var sp = Sprite.Create(tex, new Rect(x, y, 18f, 18f), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                    sp.hideFlags = HideFlags.DontSave;
                    _spritesBolas[col, fila] = sp;
                }
            }
        }

        private void ConstruirUI()
        {
            _canvas = CasinoUICommon.CrearCanvasCasino("Pool_Canvas", out _safeRoot);
            transform.SetParent(_canvas.transform, false);

            var bloqueador = new GameObject("Bloqueador", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bloqueador.transform.SetParent(_safeRoot, false);
            Junta3UI.Estirar(bloqueador.rectTransform);
            bloqueador.color = new Color(0.06f, 0.04f, 0.03f, 0.96f);
            bloqueador.raycastTarget = true;

            var escGo = new GameObject("Escena640x360", typeof(RectTransform));
            escGo.transform.SetParent(_safeRoot, false);
            _escenaRoot = escGo.GetComponent<RectTransform>();
            _escenaRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _escenaRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _escenaRoot.pivot = new Vector2(0.5f, 0.5f);
            _escenaRoot.anchoredPosition = Vector2.zero;
            _escenaRoot.sizeDelta = new Vector2(640f * Escala, 360f * Escala);

            // Fondo 640x360 en (0,0)
            CrearSpriteTopLeft("FondoPool", _escenaRoot, "UI/Pool/pool_fondo", 0f, 0f, 640f, 360f, ocultarSiFalta: true);

            // Mesa 640x320 en (0,30)
            var imgMesa = CrearSpriteTopLeft("MesaPool", _escenaRoot, "UI/Pool/pool_mesa", 0f, 30f, 640f, 320f, ocultarSiFalta: true);
            _mesaRoot = imgMesa.rectTransform;
            imgMesa.raycastTarget = true;
            var zonaMesa = imgMesa.gameObject.AddComponent<ZonaArrastre>();
            zonaMesa.AlPresionar = OnMesaDown;
            zonaMesa.AlArrastrar = OnMesaDrag;
            zonaMesa.AlSoltar = OnMesaUp;

            // Guías de apuntado (debajo de las bolas)
            _lineaApunte = CrearLineaUI("LineaApunte", _mesaRoot, new Color(1f, 1f, 1f, 0.65f));
            _lineaSalida = CrearLineaUI("LineaSalida", _mesaRoot, new Color(1f, 0.85f, 0.3f, 0.75f));
            _circuloFantasma = CrearSpriteCentro("CirculoFantasma", _mesaRoot, CasinoUICommon.CirculoSuave, 0f, 0f, 16f, 16f);
            _circuloFantasma.color = new Color(1f, 1f, 1f, 0.35f);
            _circuloFantasma.enabled = false;

            // Sombras y bolas (0..15)
            var spSombra = CasinoUICommon.CargarOpcional("UI/Pool/pool_sombra");
            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                var som = CrearSpriteCentro("Sombra_" + i, _mesaRoot, spSombra, 0f, 0f, 20f, 12f);
                som.enabled = false;
                _imgsSombras[i] = som;
            }
            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                var spInicial = _spritesBolas != null ? _spritesBolas[i, 0] : null;
                var img = CrearSpriteCentro("Bola_" + i, _mesaRoot, spInicial, 0f, 0f, 18f, 18f);
                img.enabled = false;
                _imgsBolas[i] = img;
            }

            // Taco 220x9 con punta a la derecha, pivote en la punta (1, 0.5)
            var spTaco = ObtenerSpriteTaco(PoolCuenta.Actual.TacoActivoId());
            _imgTaco = CrearSpriteCentro("Taco", _mesaRoot, spTaco, 0f, 0f, 220f, 9f);
            _imgTaco.rectTransform.pivot = new Vector2(1f, 0.5f);
            _imgTaco.enabled = false;

            // Tiza 14x14 en esquina de la mesa
            var spTiza = CasinoUICommon.CargarOpcional("UI/Pool/pool_tiza");
            _imgTiza = CrearSpriteTopLeft("Tiza", _mesaRoot, "UI/Pool/pool_tiza", 20f, 294f, 14f, 14f, ocultarSiFalta: true);
            if (_imgTiza != null && spTiza == null) _imgTiza.enabled = false;

            // Marco superior 640x34 en (0,0)
            var marco = CrearSpriteTopLeft("MarcoSuperior", _escenaRoot, "UI/Pool/pool_marco", 0f, 0f, 640f, 34f, ocultarSiFalta: true);
            ConstruirMarcoSuperior(marco.rectTransform);

            // Controles laterales de Fuerza y Efecto
            ConstruirControlesLaterales();

            // Paneles
            ConstruirPanelInicio();
            ConstruirPanelPago();
            ConstruirPanelMulti();
            ConstruirPanelAcuerdo();
            ConstruirPanelResultado();
            ConstruirPanelDesconexion();
            ConstruirPanelConfirmarSalida();

            _btnCerrar = CasinoUICommon.CrearBotonCerrar(_safeRoot, Cerrar);
        }

        private void ConstruirMarcoSuperior(RectTransform marco)
        {
            _txtNombreJ0 = Junta3UI.Texto("NombreJ0", marco, "Tú", 24, UIDesignTheme.ColorTextLight, new Vector2(-720f, 14f), new Vector2(360f, 36f));
            _txtNombreJ0.alignment = TextAnchor.MiddleLeft;
            _txtGrupoJ0 = Junta3UI.Texto("GrupoJ0", marco, "Sin grupo", 18, new Color(1f, 0.88f, 0.45f), new Vector2(-720f, -18f), new Vector2(360f, 28f));
            _txtGrupoJ0.alignment = TextAnchor.MiddleLeft;

            // El logo ya va pintado al centro del marco: el mensaje cuelga debajo, en su propia placa.
            var placaEstado = CasinoUICommon.CrearMarco("PlacaEstado", marco, "UI/Casino/surco_9slice", "UI/ui_slider_trough",
                new Color(0.12f, 0.08f, 0.05f, 0.9f), new Vector2(0f, -70f), new Vector2(560f, 42f), new Vector2(560f, 40f));
            if (!CasinoUICommon.Usa(placaEstado, "UI/Casino/surco_9slice")) placaEstado.pixelsPerUnitMultiplier = 3f;
            _txtEstado = Junta3UI.Texto("EstadoPool", marco, "Pool El Taco Chueco", 24, UIDesignTheme.ColorTextLight, new Vector2(0f, -69f), new Vector2(540f, 36f));
            _txtPozoMarco = Junta3UI.Texto("PozoMarco", marco, "", 20, new Color(1f, 0.86f, 0.35f), new Vector2(-395f, 14f), new Vector2(220f, 32f));
            _txtRelojTurno = Junta3UI.Texto("RelojTurno", marco, "", 18, new Color(0.9f, 0.95f, 1f), new Vector2(390f, -69f), new Vector2(200f, 28f));

            _txtNombreJ1 = Junta3UI.Texto("NombreJ1", marco, "Rival", 24, UIDesignTheme.ColorTextLight, new Vector2(570f, 14f), new Vector2(360f, 36f));
            _txtNombreJ1.alignment = TextAnchor.MiddleRight;
            _txtGrupoJ1 = Junta3UI.Texto("GrupoJ1", marco, "Sin grupo", 18, new Color(1f, 0.88f, 0.45f), new Vector2(570f, -18f), new Vector2(360f, 28f));
            _txtGrupoJ1.alignment = TextAnchor.MiddleRight;

            _imgAvatarRival = Junta3UI.Imagen("AvatarRival", marco, null, Color.white, new Vector2(806f, 0f), new Vector2(76f, 76f));
            _imgAvatarRival.preserveAspect = true;
            _imgAvatarRival.enabled = false;

            for (int i = 0; i < 7; i++)
            {
                var ic0 = Junta3UI.Imagen("Metida0_" + i, marco, null, Color.white, new Vector2(-460f + i * 28f, -14f), new Vector2(24f, 24f));
                ic0.enabled = false;
                _iconosMetidas0.Add(ic0);

                var ic1 = Junta3UI.Imagen("Metida1_" + i, marco, null, Color.white, new Vector2(460f - i * 28f, -14f), new Vector2(24f, 24f));
                ic1.enabled = false;
                _iconosMetidas1.Add(ic1);
            }
        }

        private void ConstruirControlesLaterales()
        {
            // Barra de fuerza a la derecha
            var fondoBarra = CasinoUICommon.CrearPanel("BarraFuerzaFondo", _escenaRoot, null, new Color(0.12f, 0.08f, 0.05f, 0.85f),
                new Vector2(885f, -45f), new Vector2(58f, 460f));
            _barraFuerzaRect = fondoBarra.rectTransform;
            fondoBarra.raycastTarget = true;

            _rellenoFuerza = Junta3UI.Imagen("RellenoFuerza", _barraFuerzaRect, CasinoUICommon.Liso, new Color(0.92f, 0.42f, 0.14f), Vector2.zero, new Vector2(42f, 440f));
            _rellenoFuerza.type = Image.Type.Filled;
            _rellenoFuerza.fillMethod = Image.FillMethod.Vertical;
            _rellenoFuerza.fillOrigin = (int)Image.OriginVertical.Bottom;
            _rellenoFuerza.fillAmount = 0f;

            Junta3UI.Texto("LblFuerza", _barraFuerzaRect, "FUERZA", 16, UIDesignTheme.ColorTextLight, new Vector2(0f, 255f), new Vector2(120f, 30f));

            var zonaFuerza = fondoBarra.gameObject.AddComponent<ZonaArrastre>();
            zonaFuerza.AlPresionar = OnFuerzaDrag;
            zonaFuerza.AlArrastrar = OnFuerzaDrag;
            zonaFuerza.AlSoltar = OnFuerzaUp;

            // Selector de efecto (bolita blanca chica abajo a la derecha)
            var panelEf = CasinoUICommon.CrearPanel("SelectorEfecto", _escenaRoot, null, new Color(0.95f, 0.94f, 0.90f, 0.95f),
                new Vector2(885f, -360f), new Vector2(110f, 110f));
            panelEf.sprite = CasinoUICommon.CirculoSuave;
            panelEf.raycastTarget = true;
            _panelEfectoRect = panelEf.rectTransform;

            var punto = Junta3UI.Imagen("PuntoEfecto", _panelEfectoRect, CasinoUICommon.CirculoSuave, new Color(0.85f, 0.15f, 0.15f), Vector2.zero, new Vector2(22f, 22f));
            _puntoEfecto = punto.rectTransform;
            Junta3UI.Texto("LblEfecto", _panelEfectoRect, "EFECTO", 16, UIDesignTheme.ColorTextLight, new Vector2(0f, -74f), new Vector2(120f, 28f));

            var zonaEf = panelEf.gameObject.AddComponent<ZonaArrastre>();
            zonaEf.AlPresionar = OnEfectoDrag;
            zonaEf.AlArrastrar = OnEfectoDrag;
        }

        /// <summary>Panel crema del pool (mesa y tienda de tacos) con su marco y copete.</summary>
        internal static Image CrearPanelCrema(string nombre, Transform padre, Vector2 size, float alturaRemate = 18f)
        {
            var panel = CasinoUICommon.CrearMarco(nombre, padre, "UI/Casino/panel_pool_9slice", "UI/Panels/ui_parchment_9slice",
                UIDesignTheme.ColorParchment, Vector2.zero, size);
            if (CasinoUICommon.Usa(panel, "UI/Casino/panel_pool_9slice"))
                CasinoUICommon.PonerRemate(panel, "UI/Casino/remate_panel_pool", alturaRemate);
            return panel;
        }

        private void ConstruirPanelInicio()
        {
            var p = CrearPanelCrema("PanelInicioPool", _safeRoot, new Vector2(960f, 760f), 28f);
            p.raycastTarget = true;
            _panelInicio = p.gameObject;

            Junta3UI.Texto("TituloInicio", p.rectTransform, "POOL EL TACO CHUECO", 42, UIDesignTheme.ColorTextDark, new Vector2(0f, 336f), new Vector2(860f, 56f));

            // Selector de rival y dificultad
            var cajaRival = CasinoUICommon.CrearMarco("CajaRival", p.rectTransform, "UI/Casino/caja_madera_9slice",
                "UI/Panels/ui_wood_panel_9slice", UIDesignTheme.ColorWoodBase, new Vector2(0f, 200f), new Vector2(820f, 186f));
            _imgRivalMenu = Junta3UI.Imagen("RetratoRival", cajaRival.rectTransform, null, Color.white, new Vector2(-270f, 0f), new Vector2(130f, 130f));
            _imgRivalMenu.preserveAspect = true;
            _imgRivalMenu.enabled = false;

            _txtRivalMenu = Junta3UI.Texto("NombreRivalMenu", cajaRival.rectTransform, "Rival", 28, UIDesignTheme.ColorTextLight, new Vector2(20f, 48f), new Vector2(420f, 42f));
            _txtRivalRecord = Junta3UI.Texto("RecordRivalMenu", cajaRival.rectTransform, "Ganadas: 0", 20, new Color(1f, 0.88f, 0.55f), new Vector2(20f, 10f), new Vector2(420f, 34f));

            Junta3UI.Boton("BtnPrevRival", cajaRival.rectTransform, "<", "secondary", new Vector2(-130f, 48f), new Vector2(58f, 50f), () => CambiarRival(-1));
            Junta3UI.Boton("BtnNextRival", cajaRival.rectTransform, ">", "secondary", new Vector2(290f, 48f), new Vector2(58f, 50f), () => CambiarRival(1));

            _btnsNivel[0] = Junta3UI.Boton("BtnFacil", cajaRival.rectTransform, "Fácil", "secondary", new Vector2(-110f, -48f), new Vector2(150f, 48f), () => SeleccionarNivel(NivelBotPool.Facil));
            _btnsNivel[1] = Junta3UI.Boton("BtnNormal", cajaRival.rectTransform, "Normal", "success", new Vector2(60f, -48f), new Vector2(150f, 48f), () => SeleccionarNivel(NivelBotPool.Normal));
            _btnsNivel[2] = Junta3UI.Boton("BtnDificil", cajaRival.rectTransform, "Difícil", "secondary", new Vector2(230f, -48f), new Vector2(150f, 48f), () => SeleccionarNivel(NivelBotPool.Dificil));

            // Fila de apuesta contra el bot
            var cajaApuesta = CasinoUICommon.CrearMarco("CajaApuestaBot", p.rectTransform, "UI/Casino/caja_papel_9slice", null,
                new Color(0.88f, 0.81f, 0.67f, 0.9f), new Vector2(0f, 58f), new Vector2(820f, 84f), new Vector2(820f, 76f));
            var lblAp = Junta3UI.Texto("LblApuestaBot", cajaApuesta.rectTransform, "Apuesta:", 22, UIDesignTheme.ColorTextDark, new Vector2(-340f, 0f), new Vector2(120f, 44f));
            lblAp.alignment = TextAnchor.MiddleLeft;

            for (int i = 0; i < PoolApuestaBot.MontosPermitidos.Length; i++)
            {
                int monto = PoolApuestaBot.MontosPermitidos[i];
                string rotulo = monto == 0 ? "Sin apuesta" : ChileanCurrency.Format(monto);
                _btnsApuestaBot[i] = Junta3UI.Boton("BtnApuestaBot_" + monto, cajaApuesta.rectTransform, rotulo, "secondary",
                    new Vector2(-190f + i * 165f, 0f), new Vector2(152f, 52f), () => SeleccionarApuestaBot(monto));
                var txtBtn = _btnsApuestaBot[i].GetComponentInChildren<Text>();
                if (txtBtn != null) txtBtn.fontSize = 20;
            }
            _txtApuestaBotHonor = Junta3UI.Texto("TxtApuestaBotHonor", cajaApuesta.rectTransform, "En Fácil se juega por honor", 22, UIDesignTheme.ColorWoodBase, new Vector2(60f, 0f), new Vector2(560f, 44f));
            _txtApuestaBotHonor.gameObject.SetActive(false);

            _txtAvisoMenu = Junta3UI.Texto("AvisoMenu", p.rectTransform, "Elige cómo quieres jugar.", 21, UIDesignTheme.ColorDanger, new Vector2(0f, -12f), new Vector2(820f, 42f));
            _txtAvisoMenu.horizontalOverflow = HorizontalWrapMode.Wrap;

            Junta3UI.Boton("BtnUnJugador", p.rectTransform, "UN JUGADOR", "success", new Vector2(-210f, -92f), new Vector2(390f, 78f), IniciarUnJugador);
            Junta3UI.Boton("BtnMulti", p.rectTransform, "MULTIJUGADOR", "primary", new Vector2(210f, -92f), new Vector2(390f, 78f), AbrirMenuMulti);
            Junta3UI.Boton("BtnDosLocal", p.rectTransform, "DOS EN ESTE APARATO", "secondary", new Vector2(-210f, -186f), new Vector2(390f, 74f), IniciarDosEnAparato);
            Junta3UI.Boton("BtnPracticar", p.rectTransform, "PRACTICAR (GRATIS)", "secondary", new Vector2(210f, -186f), new Vector2(390f, 74f), IniciarPractica);

            Junta3UI.Texto("NotaSinApuestas", p.rectTransform, "Se apuesta solo con la plata del juego.", 20, UIDesignTheme.ColorTextDark, new Vector2(0f, -268f), new Vector2(840f, 40f));
        }

        private void ConstruirPanelPago()
        {
            var p = CrearPanelCrema("PanelPagoPool", _safeRoot, new Vector2(780f, 520f));
            p.raycastTarget = true;
            _panelPago = p.gameObject;
            _panelPago.SetActive(false);

            Junta3UI.Texto("TituloPago", p.rectTransform, "POOL EL TACO CHUECO", 40, UIDesignTheme.ColorTextDark, new Vector2(0f, 195f), new Vector2(700f, 56f));
            Junta3UI.Texto("SubtituloPago", p.rectTransform, "Ingreso del día", 24, UIDesignTheme.ColorWoodBase, new Vector2(0f, 145f), new Vector2(680f, 38f));

            _txtDetallePago = Junta3UI.Texto("DetallePago", p.rectTransform, "", 26, UIDesignTheme.ColorTextDark, new Vector2(0f, 50f), new Vector2(680f, 110f));
            _txtDetallePago.horizontalOverflow = HorizontalWrapMode.Wrap;

            _txtTotalPago = Junta3UI.Texto("TotalPago", p.rectTransform, "", 32, UIDesignTheme.ColorTextDark, new Vector2(0f, -35f), new Vector2(680f, 48f));
            _txtAvisoPago = Junta3UI.Texto("AvisoPago", p.rectTransform, "", 22, UIDesignTheme.ColorDanger, new Vector2(0f, -88f), new Vector2(680f, 44f));
            _txtAvisoPago.horizontalOverflow = HorizontalWrapMode.Wrap;

            Junta3UI.Boton("BtnPagarIngreso", p.rectTransform, "PAGAR", "success", new Vector2(-160f, -175f), new Vector2(280f, 76f), OnClickPagarIngreso);
            Junta3UI.Boton("BtnSalirIngreso", p.rectTransform, "SALIR", "danger", new Vector2(160f, -175f), new Vector2(280f, 76f), Cerrar);
        }

        private void MostrarPanelPago(DetalleCobroPool cobro)
        {
            _modo = ModoJuegoPool.Menu;
            _panelInicio.SetActive(false);
            _panelMulti.SetActive(false);
            if (_panelAcuerdo != null) _panelAcuerdo.SetActive(false);
            if (_panelConfirmarSalida != null) _panelConfirmarSalida.SetActive(false);
            _panelResultado.SetActive(false);
            _panelDesconexion.SetActive(false);
            _panelPago.SetActive(true);

            string lineaEntrada = cobro.CostoEntrada > 0
                ? $"Entrada: {ChileanCurrency.Format(cobro.CostoEntrada)}"
                : "Entrada: $0 (ya pagada hoy)";
            string lineaEquipo = cobro.TieneTacoPropio
                ? "Taco propio: $0"
                : (cobro.CostoEquipo > 0
                    ? $"Arriendo de equipo: {ChileanCurrency.Format(cobro.CostoEquipo)}"
                    : "Arriendo de equipo: $0 (ya pagado hoy)");

            if (_txtDetallePago != null)
                _txtDetallePago.text = lineaEntrada + "\n" + lineaEquipo;
            if (_txtTotalPago != null)
                _txtTotalPago.text = $"Total: {ChileanCurrency.Format(cobro.Total)}";
            if (_txtAvisoPago != null)
                _txtAvisoPago.text = "";

            RefrescarVisualMesa();
        }

        private void OnClickPagarIngreso()
        {
            if (_pagandoIngreso) return;
            _pagandoIngreso = true;
            bool ok = PoolCuenta.Actual.IntentarPagarIngreso(EconomyManager.Instance, out string error);
            _pagandoIngreso = false;

            if (!ok)
            {
                if (_txtAvisoPago != null) _txtAvisoPago.text = error;
                CasinoUICommon.TocarSonido(0.6f);
                return;
            }

            CasinoUICommon.TocarMoneda();
            MostrarMenuInicio();
        }

        public bool PagarIngresoParaQa()
        {
            if (!TienePanelPagoAbierto) return true;
            OnClickPagarIngreso();
            return !TienePanelPagoAbierto;
        }

        public void LanzarSaqueParaQa(float fuerza01 = 0.85f)
        {
            if (_modo == ModoJuegoPool.Menu || _simulandoTiro) return;
            DispararConCarga(Mathf.Clamp(fuerza01, 0.2f, 1f));
        }

        private void ConstruirPanelMulti()
        {
            var p = CrearPanelCrema("PanelMultiPool", _safeRoot, new Vector2(940f, 760f));
            p.raycastTarget = true;
            _panelMulti = p.gameObject;
            _panelMulti.SetActive(false);

            Junta3UI.Texto("TituloMulti", p.rectTransform, "POOL MULTIJUGADOR", 40, UIDesignTheme.ColorTextDark, new Vector2(0f, 320f), new Vector2(800f, 56f));
            _txtEstadoMulti = Junta3UI.Texto("EstadoMulti", p.rectTransform, "Crea una sala o entra con código o Wi-Fi.", 22, UIDesignTheme.ColorWoodBase, new Vector2(0f, 260f), new Vector2(820f, 42f));

            // Crear sala internet + Wi-Fi
            Junta3UI.Boton("BtnCrearOnline", p.rectTransform, "CREAR SALA (INTERNET)", "success", new Vector2(-210f, 185f), new Vector2(380f, 68f), CrearSalaOnline);
            Junta3UI.Boton("BtnCrearWifi", p.rectTransform, "CREAR SALA (WI-FI)", "primary", new Vector2(210f, 185f), new Vector2(380f, 68f), CrearSalaWifi);

            _txtCodigoSala = Junta3UI.Texto("CodigoSala", p.rectTransform, "", 54, UIDesignTheme.ColorDanger, new Vector2(0f, 105f), new Vector2(760f, 72f));

            // Entrar con código
            var inpGo = new GameObject("InputCodigo", typeof(RectTransform), typeof(Image), typeof(InputField));
            inpGo.transform.SetParent(p.rectTransform, false);
            var inpRt = inpGo.GetComponent<RectTransform>();
            inpRt.anchoredPosition = new Vector2(-130f, 20f);
            inpRt.sizeDelta = new Vector2(360f, 64f);
            var inpImg = inpGo.GetComponent<Image>();
            inpImg.color = Color.white;
            _inputCodigo = inpGo.GetComponent<InputField>();
            var inpTxt = Junta3UI.Texto("Text", inpRt, "", 28, UIDesignTheme.ColorTextDark, Vector2.zero, new Vector2(330f, 56f));
            var inpPh = Junta3UI.Texto("Placeholder", inpRt, "CÓDIGO DE SALA", 24, new Color(0.5f, 0.5f, 0.5f), Vector2.zero, new Vector2(330f, 56f));
            _inputCodigo.textComponent = inpTxt;
            _inputCodigo.placeholder = inpPh;
            _inputCodigo.characterLimit = 10;

            Junta3UI.Boton("BtnEntrarCodigo", p.rectTransform, "ENTRAR CON CÓDIGO", "success", new Vector2(210f, 20f), new Vector2(290f, 64f), EntrarConCodigo);

            // Lista Wi-Fi
            Junta3UI.Texto("LblWifi", p.rectTransform, "Salas en tu Wi-Fi:", 22, UIDesignTheme.ColorTextDark, new Vector2(-240f, -55f), new Vector2(340f, 36f));
            Junta3UI.Boton("BtnBuscarWifi", p.rectTransform, "BUSCAR WI-FI", "secondary", new Vector2(210f, -55f), new Vector2(260f, 48f), BuscarSalasWifi);

            var cajaWifi = CasinoUICommon.CrearMarco("ListaWifiFondo", p.rectTransform, "UI/Casino/caja_papel_9slice", null,
                new Color(0.90f, 0.84f, 0.72f), new Vector2(0f, -185f), new Vector2(820f, 180f));
            _listaWifi = cajaWifi.rectTransform;

            Junta3UI.Boton("BtnVolverMulti", p.rectTransform, "VOLVER", "danger", new Vector2(0f, -315f), new Vector2(280f, 64f), VolverAlMenuDesdeMulti);
        }

        private void ConstruirPanelResultado()
        {
            var p = CrearPanelCrema("PanelResultadoPool", _safeRoot, new Vector2(680f, 420f));
            p.raycastTarget = true;
            _panelResultado = p.gameObject;
            _panelResultado.SetActive(false);

            _txtTituloResultado = Junta3UI.Texto("TituloRes", p.rectTransform, "¡GANASTE!", 44, UIDesignTheme.ColorTextDark, new Vector2(0f, 125f), new Vector2(600f, 64f));
            _txtDetalleResultado = Junta3UI.Texto("DetalleRes", p.rectTransform, "", 26, UIDesignTheme.ColorWoodBase, new Vector2(0f, 35f), new Vector2(600f, 80f));
            _txtDetalleResultado.horizontalOverflow = HorizontalWrapMode.Wrap;

            _btnOtraPartida = Junta3UI.Boton("BtnOtraPartida", p.rectTransform, "OTRA PARTIDA", "success", new Vector2(-150f, -105f), new Vector2(260f, 76f), OnClickOtraPartida);
            _txtBtnOtra = _btnOtraPartida.GetComponentInChildren<Text>();
            Junta3UI.Boton("BtnSalirRes", p.rectTransform, "SALIR", "danger", new Vector2(150f, -105f), new Vector2(260f, 76f), Cerrar);
        }

        private void ConstruirPanelDesconexion()
        {
            var p = CrearPanelCrema("PanelDesconexionPool", _safeRoot, new Vector2(720f, 400f));
            p.raycastTarget = true;
            _panelDesconexion = p.gameObject;
            _panelDesconexion.SetActive(false);

            Junta3UI.Texto("TituloDesc", p.rectTransform, "SE FUE EL RIVAL", 38, UIDesignTheme.ColorDanger, new Vector2(0f, 118f), new Vector2(640f, 56f));
            _txtDescMsg = Junta3UI.Texto("DescMsg", p.rectTransform, "Se cortó la conexión. ¿Quieres seguir esta misma mesa contra el bot Normal?", 23, UIDesignTheme.ColorTextDark, new Vector2(0f, 22f), new Vector2(620f, 100f));
            _txtDescMsg.horizontalOverflow = HorizontalWrapMode.Wrap;

            Junta3UI.Boton("BtnSeguirBot", p.rectTransform, "SEGUIR CON BOT", "success", new Vector2(-155f, -105f), new Vector2(270f, 74f), SeguirContraBotTrasDesconexion);
            Junta3UI.Boton("BtnSalirDesc", p.rectTransform, "SALIR", "danger", new Vector2(155f, -105f), new Vector2(240f, 74f), Cerrar);
        }

        private void ConstruirPanelAcuerdo()
        {
            var p = CrearPanelCrema("PanelAcuerdoPool", _safeRoot, new Vector2(920f, 720f));
            p.raycastTarget = true;
            _panelAcuerdo = p.gameObject;
            _panelAcuerdo.SetActive(false);

            Junta3UI.Texto("TituloAcuerdo", p.rectTransform, "ACORDAR APUESTA", 40, UIDesignTheme.ColorTextDark, new Vector2(0f, 290f), new Vector2(800f, 56f));
            _txtAcuerdoPozo = Junta3UI.Texto("PozoAcuerdo", p.rectTransform, "SIN APUESTA", 44, UIDesignTheme.ColorWoodBase, new Vector2(0f, 210f), new Vector2(780f, 64f));

            Junta3UI.Boton("BtnMenos10k", p.rectTransform, "-10.000", "secondary", new Vector2(-315f, 110f), new Vector2(138f, 60f), () => CambiarApuestaRed((_tratoRed?.Monto ?? 0) - 10000));
            Junta3UI.Boton("BtnMenos1k", p.rectTransform, "-1.000", "secondary", new Vector2(-168f, 110f), new Vector2(132f, 60f), () => CambiarApuestaRed((_tratoRed?.Monto ?? 0) - 1000));

            var inpGo = new GameObject("InputMontoAcuerdo", typeof(RectTransform), typeof(Image), typeof(InputField));
            inpGo.transform.SetParent(p.rectTransform, false);
            var inpRt = inpGo.GetComponent<RectTransform>();
            inpRt.anchoredPosition = new Vector2(0f, 110f);
            inpRt.sizeDelta = new Vector2(180f, 60f);
            inpGo.GetComponent<Image>().color = Color.white;
            _inputAcuerdoMonto = inpGo.GetComponent<InputField>();
            _inputAcuerdoMonto.contentType = InputField.ContentType.IntegerNumber;
            _inputAcuerdoMonto.characterLimit = 9;
            _inputAcuerdoMonto.textComponent = Junta3UI.Texto("Text", inpRt, "", 28, UIDesignTheme.ColorTextDark, Vector2.zero, new Vector2(160f, 52f));
            _inputAcuerdoMonto.placeholder = Junta3UI.Texto("Placeholder", inpRt, "0", 26, new Color(0.5f, 0.5f, 0.5f), Vector2.zero, new Vector2(160f, 52f));
            _inputAcuerdoMonto.onValueChanged.AddListener(t =>
            {
                if (_tratoRed == null) return;
                int val = int.TryParse(t, out int n) ? n : (t.Length > 0 ? int.MaxValue : 0);
                CambiarApuestaRed(val);
            });

            Junta3UI.Boton("BtnMas1k", p.rectTransform, "+1.000", "primary", new Vector2(168f, 110f), new Vector2(132f, 60f), () => CambiarApuestaRed((_tratoRed?.Monto ?? 0) + 1000));
            Junta3UI.Boton("BtnMas10k", p.rectTransform, "+10.000", "primary", new Vector2(315f, 110f), new Vector2(138f, 60f), () => CambiarApuestaRed((_tratoRed?.Monto ?? 0) + 10000));

            _txtAcuerdoLimite = Junta3UI.Texto("LimiteAcuerdo", p.rectTransform, "", 22, UIDesignTheme.ColorTextDark, new Vector2(0f, 34f), new Vector2(820f, 40f));
            _txtAcuerdoYo = Junta3UI.Texto("EstadoYoAcuerdo", p.rectTransform, "", 26, UIDesignTheme.ColorTextDark, new Vector2(-200f, -32f), new Vector2(360f, 44f));
            _txtAcuerdoOtro = Junta3UI.Texto("EstadoOtroAcuerdo", p.rectTransform, "", 26, UIDesignTheme.ColorTextDark, new Vector2(200f, -32f), new Vector2(360f, 44f));

            _txtAcuerdoAviso = Junta3UI.Texto("AvisoAcuerdo", p.rectTransform, "", 21, UIDesignTheme.ColorDanger, new Vector2(0f, -96f), new Vector2(800f, 44f));
            _txtAcuerdoAviso.horizontalOverflow = HorizontalWrapMode.Wrap;

            _btnAcuerdoAceptar = Junta3UI.Boton("BtnAceptarAcuerdo", p.rectTransform, "ACEPTAR", "success", new Vector2(-165f, -185f), new Vector2(280f, 76f), OnClickAceptarAcuerdo);
            _txtAcuerdoAceptar = _btnAcuerdoAceptar.GetComponentInChildren<Text>();
            Junta3UI.Boton("BtnSalirAcuerdo", p.rectTransform, "SALIR", "danger", new Vector2(165f, -185f), new Vector2(280f, 76f), OnClickSalirAcuerdo);

            Junta3UI.Texto("NotaAcuerdo", p.rectTransform, "0 es Sin apuesta. Si uno cambia el monto, el otro vuelve a aceptar.", 19, UIDesignTheme.ColorTextDark, new Vector2(0f, -275f), new Vector2(820f, 40f));
        }

        private void ConstruirPanelConfirmarSalida()
        {
            var p = CrearPanelCrema("PanelConfirmarSalidaPool", _safeRoot, new Vector2(720f, 380f));
            p.raycastTarget = true;
            _panelConfirmarSalida = p.gameObject;
            _panelConfirmarSalida.SetActive(false);

            Junta3UI.Texto("TituloConfirmar", p.rectTransform, "¿SALIR DE LA MESA?", 36, UIDesignTheme.ColorDanger, new Vector2(0f, 110f), new Vector2(640f, 52f));
            _txtConfirmarSalida = Junta3UI.Texto("MsgConfirmar", p.rectTransform, "", 24, UIDesignTheme.ColorTextDark, new Vector2(0f, 20f), new Vector2(620f, 90f));
            _txtConfirmarSalida.horizontalOverflow = HorizontalWrapMode.Wrap;

            Junta3UI.Boton("BtnSeguirJugando", p.rectTransform, "SEGUIR JUGANDO", "success", new Vector2(-160f, -95f), new Vector2(280f, 74f), () => _panelConfirmarSalida.SetActive(false));
            Junta3UI.Boton("BtnConfirmarIrme", p.rectTransform, "IRME", "danger", new Vector2(160f, -95f), new Vector2(240f, 74f), ConfirmarSalidaConPerdida);
        }

        private void MostrarMenuInicio(string aviso = null)
        {
            _modo = ModoJuegoPool.Menu;
            _enAcuerdoRed = false;
            _partidaIniciadaEnAcuerdo = false;
            if (_panelPago != null) _panelPago.SetActive(false);
            if (_panelAcuerdo != null) _panelAcuerdo.SetActive(false);
            if (_panelConfirmarSalida != null) _panelConfirmarSalida.SetActive(false);
            _panelInicio.SetActive(true);
            _panelMulti.SetActive(false);
            _panelResultado.SetActive(false);
            _panelDesconexion.SetActive(false);
            if (_txtAvisoMenu != null)
                _txtAvisoMenu.text = string.IsNullOrEmpty(aviso) ? "Elige cómo quieres jugar." : aviso;
            RefrescarMenuInicio();
            RefrescarVisualMesa();
        }

        private void RefrescarMenuInicio()
        {
            if (_txtRivalMenu != null)
                _txtRivalMenu.text = $"{_nombreRivalActual} ({PoolRival.NombreNivel(_nivelBot)})";

            if (_txtRivalRecord != null)
            {
                int ganadas = PoolRegistro.Actual.ObtenerGanadas(_idRivalActual);
                _txtRivalRecord.text = $"Ganadas contra {_nombreRivalActual}: {ganadas}";
            }

            if (_imgRivalMenu != null)
            {
                var av = PoolRival.RetratoPersonaje(_idRivalActual);
                _imgRivalMenu.sprite = av;
                _imgRivalMenu.enabled = av != null;
            }

            for (int i = 0; i < 3; i++)
            {
                if (_btnsNivel[i] == null) continue;
                var img = _btnsNivel[i].GetComponent<Image>();
                if (img != null)
                    img.color = (int)_nivelBot == i ? new Color(0.55f, 0.95f, 0.55f) : Color.white;
            }

            bool esFacil = _nivelBot == NivelBotPool.Facil;
            if (_txtApuestaBotHonor != null)
                _txtApuestaBotHonor.gameObject.SetActive(esFacil);

            for (int i = 0; i < _btnsApuestaBot.Length; i++)
            {
                var btn = _btnsApuestaBot[i];
                if (btn == null) continue;
                btn.interactable = !esFacil;
                var img = btn.GetComponent<Image>();
                if (img != null)
                {
                    if (esFacil)
                        img.color = new Color(0.75f, 0.75f, 0.75f, 0.45f);
                    else
                        img.color = PoolApuestaBot.MontosPermitidos[i] == _apuestaBotElegida
                            ? new Color(0.55f, 0.95f, 0.55f)
                            : Color.white;
                }
            }
        }

        private void SeleccionarApuestaBot(int monto)
        {
            if (_nivelBot == NivelBotPool.Facil) return;
            _apuestaBotElegida = monto;
            if (_txtAvisoMenu != null) _txtAvisoMenu.text = "Elige cómo quieres jugar.";
            RefrescarMenuInicio();
            CasinoUICommon.TocarSonido(1.08f);
        }

        public void ElegirApuestaBotParaQa(int monto)
        {
            SeleccionarApuestaBot(monto);
        }

        private void CambiarRival(int delta)
        {
            if (_rivalesDisponibles == null || _rivalesDisponibles.Count == 0) return;
            _indiceRival = (_indiceRival + delta + _rivalesDisponibles.Count) % _rivalesDisponibles.Count;
            ActualizarDatosRivalSeleccionado();
            RefrescarMenuInicio();
            CasinoUICommon.TocarSonido(1f);
        }

        private void ActualizarDatosRivalSeleccionado()
        {
            _idRivalActual = (_rivalesDisponibles != null && _rivalesDisponibles.Count > 0)
                ? _rivalesDisponibles[_indiceRival]
                : "camilo";
            _nombreRivalActual = PoolRival.NombrePersonaje(_idRivalActual);
        }

        private void SeleccionarNivel(NivelBotPool nivel)
        {
            _nivelBot = nivel;
            RefrescarMenuInicio();
            CasinoUICommon.TocarSonido(1.05f);
        }

        public void IniciarUnJugador()
        {
            if (TienePanelPagoAbierto) return;
            int monto = _nivelBot == NivelBotPool.Facil ? 0 : _apuestaBotElegida;
            if (monto > 0)
            {
                int saldo = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
                if (!PoolApuestaBot.Actual.PuedeApostar(monto, _nivelBot, saldo, out string motivo))
                {
                    MostrarMenuInicio(motivo);
                    CasinoUICommon.TocarSonido(0.6f);
                    return;
                }
                if (!_bolsa.Poner(monto))
                {
                    MostrarMenuInicio("No te alcanzó la plata para esa apuesta.");
                    CasinoUICommon.TocarSonido(0.6f);
                    return;
                }
                PoolApuestaBot.Actual.RegistrarPartidaApostada();
                GuardarPartida();
            }
            _apuestaActivaEnPartida = monto > 0;
            ComenzarPartida(ModoJuegoPool.UnJugador, jugadorQueSaca: 0);
        }

        public void IniciarDosEnAparato()
        {
            _apuestaActivaEnPartida = false;
            ComenzarPartida(ModoJuegoPool.DosEnAparato, jugadorQueSaca: 0);
        }

        public void IniciarPractica()
        {
            _apuestaActivaEnPartida = false;
            ComenzarPartida(ModoJuegoPool.Practicar, jugadorQueSaca: 0);
        }

        private static void GuardarPartida()
        {
            if (SaveManager.Instance != null)
                SaveManager.Instance.SaveGame();
        }

        private void ComenzarPartida(ModoJuegoPool modo, int jugadorQueSaca)
        {
            _modo = modo;
            _simulandoTiro = false;
            _resultadoRegistrado = false;
            _botPensando = false;
            _cargandoFuerza = false;
            _fuerzaCarga = 0f;
            _efectoX = 0f;
            _efectoY = 0f;
            _animandoGolpe = false;
            _caidasAnimadas.Clear();

            _panelInicio.SetActive(false);
            _panelMulti.SetActive(false);
            if (_panelAcuerdo != null) _panelAcuerdo.SetActive(false);
            if (_panelConfirmarSalida != null) _panelConfirmarSalida.SetActive(false);
            _panelResultado.SetActive(false);
            _panelDesconexion.SetActive(false);

            _reglas.IniciarPartida(jugadorQueSaca, practicaLibre: modo == ModoJuegoPool.Practicar);
            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
                _estabaEnMesa[i] = _fisica.EnMesa[i];

            if (_imgAvatarRival != null)
            {
                var av = modo == ModoJuegoPool.UnJugador ? PoolRival.RetratoPersonaje(_idRivalActual) : null;
                _imgAvatarRival.sprite = av;
                _imgAvatarRival.enabled = av != null;
            }

            ApuntarHaciaCentro();
            RefrescarVisualMesa();
            RefrescarMarcoSuperior();
        }

        // ---------------- MULTIJUGADOR ----------------

        private void AbrirMenuMulti()
        {
            _panelInicio.SetActive(false);
            _panelMulti.SetActive(true);
            if (_txtCodigoSala != null) _txtCodigoSala.text = "";
            if (_txtEstadoMulti != null) _txtEstadoMulti.text = "Crea una sala o entra con código o Wi-Fi.";
            BuscarSalasWifi();
        }

        private void CrearSalaOnline()
        {
            if (MultiplayerManager.Instance == null) return;
            _txtEstadoMulti.text = "Creando sala por internet...";
            MultiplayerManager.Instance.HostOnline(MultiplayerGameMode.Pool);
        }

        private void CrearSalaWifi()
        {
            if (MultiplayerManager.Instance == null) return;
            string nombre = VillaDelChef.Save.SaveManager.Instance != null && VillaDelChef.Save.SaveManager.Instance.CurrentSave != null
                ? VillaDelChef.Save.SaveManager.Instance.CurrentSave.playerName
                : "Mesa de Pool";
            if (MultiplayerManager.Instance.HostSession(string.IsNullOrEmpty(nombre) ? "Mesa de Pool" : nombre, MultiplayerGameMode.Pool, PortPoolLan))
            {
                _txtEstadoMulti.text = "Sala Wi-Fi abierta. Esperando al otro jugador...";
                _txtCodigoSala.text = "WI-FI LISTO";
            }
            else
            {
                _txtEstadoMulti.text = "No se pudo abrir la sala Wi-Fi.";
            }
        }

        private void EntrarConCodigo()
        {
            if (MultiplayerManager.Instance == null || _inputCodigo == null) return;
            string cod = (_inputCodigo.text ?? "").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(cod))
            {
                _txtEstadoMulti.text = "Escribe el código de la sala.";
                return;
            }
            _txtEstadoMulti.text = "Entrando a la sala " + cod + "...";
            MultiplayerManager.Instance.JoinOnline(cod);
        }

        private void BuscarSalasWifi()
        {
            if (LanDiscoveryBeacon.Instance != null)
                LanDiscoveryBeacon.Instance.StartListening();
        }

        private void RefrescarListaWifi(List<DiscoveredHost> hosts)
        {
            if (_listaWifi == null) return;
            for (int i = 0; i < _itemsWifi.Count; i++)
                CasinoUICommon.Quitar(_itemsWifi[i]);
            _itemsWifi.Clear();

            if (hosts == null) return;
            int yIdx = 0;
            for (int i = 0; i < hosts.Count; i++)
            {
                var h = hosts[i];
                if (h == null || !string.Equals(h.gameMode, MultiplayerGameMode.Pool.ToString(), StringComparison.OrdinalIgnoreCase))
                    continue;
                if (yIdx >= 3) break;

                var btn = Junta3UI.Boton("WifiHost_" + yIdx, _listaWifi,
                    $"{h.hostName} ({h.ipAddress})", "primary",
                    new Vector2(0f, 54f - yIdx * 54f), new Vector2(760f, 46f),
                    () => ConectarWifi(h));
                _itemsWifi.Add(btn.gameObject);
                yIdx++;
            }
        }

        private void ConectarWifi(DiscoveredHost host)
        {
            if (MultiplayerManager.Instance == null || host == null) return;
            _txtEstadoMulti.text = "Conectando a " + host.hostName + "...";
            MultiplayerManager.Instance.JoinSession(host.ipAddress, host.port, MultiplayerGameMode.Pool);
        }

        private void VolverAlMenuDesdeMulti()
        {
            if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsConnected)
                MultiplayerManager.Instance.DisconnectSession();
            MostrarMenuInicio();
        }

        private void SuscribirRed(bool suscribir)
        {
            if (suscribir)
            {
                MultiplayerManager.OnPoolPacketReceived += AlRecibirPaquetePool;
                MultiplayerManager.OnPoolRemoteLeftConMotivo += RivalSeFue;
                if (MultiplayerManager.Instance != null)
                {
                    MultiplayerManager.Instance.OnOnlineRoomCreated += AlCrearSalaOnline;
                    MultiplayerManager.Instance.OnOnlineError += AlErrorOnline;
                    MultiplayerManager.Instance.OnRemotePlayerJoined += AlEntrarRival;
                }
                if (LanDiscoveryBeacon.Instance != null)
                    LanDiscoveryBeacon.Instance.OnHostsUpdated += RefrescarListaWifi;
            }
            else
            {
                MultiplayerManager.OnPoolPacketReceived -= AlRecibirPaquetePool;
                MultiplayerManager.OnPoolRemoteLeftConMotivo -= RivalSeFue;
                if (MultiplayerManager.Instance != null)
                {
                    MultiplayerManager.Instance.OnOnlineRoomCreated -= AlCrearSalaOnline;
                    MultiplayerManager.Instance.OnOnlineError -= AlErrorOnline;
                    MultiplayerManager.Instance.OnRemotePlayerJoined -= AlEntrarRival;
                }
                if (LanDiscoveryBeacon.Instance != null)
                    LanDiscoveryBeacon.Instance.OnHostsUpdated -= RefrescarListaWifi;
            }
        }

        private void AlCrearSalaOnline(string codigo)
        {
            if (_txtCodigoSala != null) _txtCodigoSala.text = codigo;
            if (_txtEstadoMulti != null) _txtEstadoMulti.text = "Comparte este código y espera al otro jugador.";
        }

        private void AlErrorOnline(string error)
        {
            if (_txtEstadoMulti != null) _txtEstadoMulti.text = error;
        }

        private void AlEntrarRival(string rivalNombre)
        {
            if (MultiplayerManager.Instance == null || MultiplayerManager.Instance.ActiveMode != MultiplayerGameMode.Pool)
                return;

            _nombreRivalActual = string.IsNullOrEmpty(rivalNombre) ? "Rival" : rivalNombre;
            _modo = ModoJuegoPool.Multijugador;
            AbrirPanelAcuerdo(0, jugadorQueSaca: 0);
        }

        private void AbrirPanelAcuerdo(int montoInicial, int jugadorQueSaca, string aviso = null)
        {
            _enAcuerdoRed = true;
            _partidaIniciadaEnAcuerdo = false;
            _jugadorQueSacaAcuerdo = jugadorQueSaca;
            int monedas = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            _tratoRed = new ApuestaVs(monedas);
            if (montoInicial > 0)
                _tratoRed.Cambiar(montoInicial);

            _panelInicio.SetActive(false);
            _panelMulti.SetActive(false);
            _panelResultado.SetActive(false);
            _panelDesconexion.SetActive(false);
            if (_panelConfirmarSalida != null) _panelConfirmarSalida.SetActive(false);
            if (_panelAcuerdo != null) _panelAcuerdo.SetActive(true);
            if (_txtAcuerdoAviso != null) _txtAcuerdoAviso.text = aviso ?? "";

            EnviarAcuerdo();
            RefrescarPanelAcuerdo();
            if (_btnAcuerdoAceptar != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_btnAcuerdoAceptar.gameObject);
        }

        private void CambiarApuestaRed(int monto)
        {
            if (!_enAcuerdoRed || _tratoRed == null) return;
            _tratoRed.Cambiar(monto);
            if (_txtAcuerdoAviso != null) _txtAcuerdoAviso.text = "";
            EnviarAcuerdo();
            RefrescarPanelAcuerdo();
        }

        private void OnClickAceptarAcuerdo()
        {
            if (!_enAcuerdoRed || _tratoRed == null) return;
            if (_tratoRed.Listo) _tratoRed.Cambiar(_tratoRed.Monto);
            else _tratoRed.Aceptar();
            EnviarAcuerdo();
            RefrescarPanelAcuerdo();
            IntentarPartirDesdeAcuerdo();
        }

        private void OnClickSalirAcuerdo()
        {
            _enAcuerdoRed = false;
            if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsConnected)
                MultiplayerManager.Instance.DisconnectSession();
            MostrarMenuInicio();
        }

        private void EnviarAcuerdo()
        {
            if (_tratoRed == null || MultiplayerManager.Instance == null) return;
            MultiplayerManager.Instance.SendPacket(new NetworkPacket(NetworkPacketType.PoolApuesta, "Local", _tratoRed.Mensaje()));
        }

        private void RefrescarPanelAcuerdo()
        {
            if (_tratoRed == null) return;
            string txtMonto = _tratoRed.Monto > 0 ? _tratoRed.Monto.ToString() : "";
            if (_inputAcuerdoMonto != null && _inputAcuerdoMonto.text != txtMonto)
            {
                _inputAcuerdoMonto.SetTextWithoutNotify(txtMonto);
                _inputAcuerdoMonto.caretPosition = txtMonto.Length;
            }
            if (_txtAcuerdoPozo != null)
                _txtAcuerdoPozo.text = _tratoRed.Monto > 0 ? "POZO " + ChileanCurrency.Format(_tratoRed.Monto * 2) : "SIN APUESTA";
            if (_txtAcuerdoLimite != null)
                _txtAcuerdoLimite.text = _tratoRed.SuTope < 0
                    ? "Esperando al otro jugador..."
                    : $"Tope: {ChileanCurrency.Format(_tratoRed.Limite)} (20 % del que tiene menos)";
            if (_txtAcuerdoYo != null)
            {
                _txtAcuerdoYo.text = _tratoRed.Listo ? "Tú: ¡LISTO!" : "Tú: Eligiendo...";
                _txtAcuerdoYo.color = _tratoRed.Listo ? new Color(0.15f, 0.52f, 0.18f) : UIDesignTheme.ColorTextDark;
            }
            if (_txtAcuerdoOtro != null)
            {
                _txtAcuerdoOtro.text = _tratoRed.OtroListo ? $"{_nombreRivalActual}: ¡LISTO!" : $"{_nombreRivalActual}: Eligiendo...";
                _txtAcuerdoOtro.color = _tratoRed.OtroListo ? new Color(0.15f, 0.52f, 0.18f) : UIDesignTheme.ColorTextDark;
            }
            if (_txtAcuerdoAceptar != null)
                _txtAcuerdoAceptar.text = _tratoRed.Listo ? "ESPERANDO..." : "ACEPTAR";
        }

        private void IntentarPartirDesdeAcuerdo()
        {
            if (!_enAcuerdoRed || _tratoRed == null || !_tratoRed.Acordada || _partidaIniciadaEnAcuerdo) return;
            if (MultiplayerManager.Instance == null || MultiplayerManager.Instance.Role != NetworkRole.Host) return;

            int monto = _tratoRed.Monto;
            if (monto > 0)
            {
                int saldo = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
                if (saldo < monto || !_bolsa.Poner(monto))
                {
                    AbrirPanelAcuerdo(0, _jugadorQueSacaAcuerdo, "No te alcanza la plata para esa apuesta.");
                    return;
                }
                GuardarPartida();
            }

            _partidaIniciadaEnAcuerdo = true;
            MultiplayerManager.Instance.SendPacket(new NetworkPacket(NetworkPacketType.PoolParte, "Local", new PoolPartePayload
            {
                monto = monto,
                jugadorQueSaca = _jugadorQueSacaAcuerdo,
                sinPlata = false
            }));
            ComenzarPartidaRed(monto, _jugadorQueSacaAcuerdo);
        }

        private void ComenzarPartidaRed(int montoAcordado, int jugadorQueSaca)
        {
            _enAcuerdoRed = false;
            _ultimoMontoAcordado = montoAcordado;
            _apuestaActivaEnPartida = montoAcordado > 0;
            bool soyAnfitrion = MultiplayerManager.Instance != null && MultiplayerManager.Instance.Role == NetworkRole.Host;

            ComenzarPartida(ModoJuegoPool.Multijugador, jugadorQueSaca);
            _red = new PoolRed(_reglas, soyAnfitrion, pkt => MultiplayerManager.Instance.SendPacket(pkt));
            _red.TiroRemotoRecibido += _ =>
            {
                _simulandoTiro = true;
                _animandoGolpe = true;
                _animGolpeT = 0f;
            };
            _red.RevanchaLista += quienSaca =>
            {
                _resultadoRegistrado = false;
                _panelResultado.SetActive(false);
                AbrirPanelAcuerdo(_ultimoMontoAcordado, quienSaca);
            };
        }

        private void AlRecibirPaquetePool(NetworkPacket pkt)
        {
            if (pkt == null || _modo != ModoJuegoPool.Multijugador) return;

            if (pkt.Type == NetworkPacketType.PoolApuesta)
            {
                if (!_enAcuerdoRed || _tratoRed == null) return;
                _tratoRed.Recibir(pkt.GetPayload<ChefVsChefBetPayload>());
                RefrescarPanelAcuerdo();
                IntentarPartirDesdeAcuerdo();
                return;
            }

            if (pkt.Type == NetworkPacketType.PoolParte)
            {
                var p = pkt.GetPayload<PoolPartePayload>();
                if (p == null) return;

                if (p.sinPlata)
                {
                    if (_bolsa.Monto > 0 && !_bolsa.Cerrada)
                    {
                        _bolsa.Cerrar(FinApuesta.Devuelta, _nombreRivalActual);
                        GuardarPartida();
                    }
                    AbrirPanelAcuerdo(0, _jugadorQueSacaAcuerdo, "Al otro jugador no le alcanzó la plata.");
                    return;
                }

                if (_partidaIniciadaEnAcuerdo) return; // PoolParte repetido no cobra dos veces
                if (!_enAcuerdoRed || _tratoRed == null) return;

                if (!_tratoRed.Vale(p.monto))
                {
                    _enAcuerdoRed = false;
                    if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsConnected)
                        MultiplayerManager.Instance.DisconnectSession();
                    MostrarMenuInicio("No se pusieron de acuerdo en la apuesta.");
                    return;
                }

                if (p.monto > 0)
                {
                    int saldo = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
                    if (saldo < p.monto || !_bolsa.Poner(p.monto))
                    {
                        MultiplayerManager.Instance?.SendPacket(new NetworkPacket(NetworkPacketType.PoolParte, "Local", new PoolPartePayload
                        {
                            monto = p.monto,
                            jugadorQueSaca = p.jugadorQueSaca,
                            sinPlata = true
                        }));
                        AbrirPanelAcuerdo(0, _jugadorQueSacaAcuerdo, "No te alcanza la plata para esa apuesta.");
                        return;
                    }
                    GuardarPartida();
                }

                _partidaIniciadaEnAcuerdo = true;
                ComenzarPartidaRed(p.monto, p.jugadorQueSaca);
                return;
            }

            if (_red == null) return;
            _red.RecibirPaquete(pkt, simularEnMemoria: false);
        }

        public void RivalSeFue() => RivalSeFue(false);

        public void RivalSeFue(bool seSalio)
        {
            if (_modo != ModoJuegoPool.Multijugador || _cerrando) return;

            if (_enAcuerdoRed)
            {
                _enAcuerdoRed = false;
                MostrarMenuInicio(seSalio ? "El rival salió de la sala." : "Se cortó la conexión.");
                return;
            }

            if (_red != null && _red.RivalDesconectado) return; // el aviso de salida ya explicó qué pasó con la plata

            int montoAntes = _bolsa.Monto;
            int pozoAntes = _bolsa.Pozo;
            bool habiaApuesta = montoAntes > 0 && !_bolsa.Cerrada;
            if (habiaApuesta)
            {
                _bolsa.Cerrar(seSalio ? FinApuesta.Ganada : FinApuesta.Devuelta, _nombreRivalActual);
                GuardarPartida();
            }

            _red?.MarcarRivalDesconectado();
            if (_txtDescMsg != null)
            {
                if (habiaApuesta)
                {
                    _txtDescMsg.text = seSalio
                        ? $"Ganaste el pozo de {ChileanCurrency.Format(pozoAntes)} porque tu rival se fue.\n¿Quieres seguir contra el bot Normal?"
                        : $"Se cortó la conexión: recuperas tus {ChileanCurrency.Format(montoAntes)}.\n¿Quieres seguir contra el bot Normal?";
                }
                else
                {
                    _txtDescMsg.text = "Se cortó la conexión. ¿Quieres seguir esta misma mesa contra el bot Normal?";
                }
            }
            if (_panelDesconexion != null)
                _panelDesconexion.SetActive(true);
        }

        private void SeguirContraBotTrasDesconexion()
        {
            if (_panelDesconexion != null) _panelDesconexion.SetActive(false);
            if (MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsConnected)
                MultiplayerManager.Instance.DisconnectSession();

            _red = null;
            _modo = ModoJuegoPool.UnJugador;
            _nivelBot = NivelBotPool.Normal;
            _nombreRivalActual = "Bot Normal";
            RefrescarMarcoSuperior();
        }

        // ---------------- UPDATE & SIMULACION ----------------

        private void Update()
        {
            if (_cerrando) return;

            if (!PauseMenuUI.IsPaused && !EscapeRouter.WasConsumedThisFrame && EscapeRouter.IsBackOrEscapePressedThisFrame())
            {
                EscapeRouter.ConsumeEscape();
                Cerrar();
                return;
            }

            if (_modo == ModoJuegoPool.Menu) return;

            float dt = Time.unscaledDeltaTime;

            if (_animandoGolpe)
            {
                _animGolpeT += dt * 7f;
                if (_animGolpeT >= 1f) _animandoGolpe = false;
            }

            if (_simulandoTiro)
            {
                _fisica.AvanzarTiempo(dt, registrarAudio: true);
                ProcesarGolpesAudio();
                DetectarCaidasParaAnimar();

                if (!_fisica.HayBolasEnMovimiento())
                {
                    _simulandoTiro = false;
                    if (_modo == ModoJuegoPool.Multijugador && _red != null)
                    {
                        _red.NotificarBolasDetenidas();
                    }
                    else
                    {
                        _reglas.EvaluarFinDeTiro();
                    }
                    VerificarFinPartida();
                    RefrescarMarcoSuperior();
                }
            }
            else if (_reglas.Estado == EstadoPartidaPool.Jugando)
            {
                if (_modo == ModoJuegoPool.Multijugador && _red != null)
                {
                    _red.ActualizarTiempo(dt, false);
                    if (_red.EsMiTurno)
                    {
                        ProcesarEntradaJugador(dt);
                        _red.EnviarApuntado(_anguloTaco, _efectoX, _efectoY, _fisica.Posiciones[0], _reglas.BolaEnMano, dt, PoolCuenta.Actual.TacoActivoId());
                    }
                    else
                    {
                        _anguloTaco = _red.AnguloRemoto;
                        _efectoX = _red.EfectoXRemoto;
                        _efectoY = _red.EfectoYRemoto;
                    }
                }
                else if (_modo == ModoJuegoPool.UnJugador && _reglas.TurnoActual == 1)
                {
                    ActualizarBot(dt);
                }
                else
                {
                    ProcesarEntradaJugador(dt);
                }
            }

            ActualizarCorreccionSuaveRed(dt);
            if (_modo == ModoJuegoPool.Multijugador && _reglas.Estado == EstadoPartidaPool.Terminada && !_resultadoRegistrado)
                VerificarFinPartida();
            RefrescarVisualMesa();
            RefrescarMarcoSuperior();
        }

        private void ActualizarCorreccionSuaveRed(float dt)
        {
            if (_red == null || !_red.HayCorreccionSuave || _simulandoTiro) return;
            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                _fisica.Posiciones[i] = Vector2.Lerp(_fisica.Posiciones[i], _red.PosicionesObjetivoCorreccion[i], Mathf.Clamp01(dt * 12f));
            }
        }

        private void ActualizarBot(float dt)
        {
            if (!_botPensando)
            {
                _botPensando = true;
                _botCalculoListo = false;
                _botInicioTiempo = Time.unscaledTime;
                _botDemoraObjetivo = UnityEngine.Random.Range(1.0f, 2.5f);
                _bot.IniciarCalculo(_reglas, _nivelBot, _botRng);
            }

            if (!_botCalculoListo)
            {
                _botCalculoListo = _bot.AvanzarCalculo(3.2);
                if (_botCalculoListo)
                    _botTiroListo = _bot.ObtenerResultado();
            }

            float targetAng = _botCalculoListo ? _botTiroListo.AnguloRad : _bot.AnguloActualVista;
            _botAnguloVisual = Mathf.LerpAngle(_botAnguloVisual * Mathf.Rad2Deg, targetAng * Mathf.Rad2Deg, Mathf.Clamp01(dt * 5f)) * Mathf.Deg2Rad;
            _anguloTaco = _botAnguloVisual;

            if (_botCalculoListo && Time.unscaledTime - _botInicioTiempo >= _botDemoraObjetivo)
            {
                _botPensando = false;
                if (_botTiroListo.ColocoBlanca)
                    _reglas.ColocarBlanca(_botTiroListo.PosicionBlanca);
                EjecutarTiroEnPantalla(_botTiroListo.AnguloRad, _botTiroListo.Fuerza, _botTiroListo.EfectoX, _botTiroListo.EfectoY);
            }
        }

        private void ProcesarEntradaJugador(float dt)
        {
            float giro = 0f;
            bool fino = false;
            bool pulsoDisparo = false;
            bool soltoDisparo = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.leftArrowKey.isPressed || kb.aKey.isPressed) giro -= 1f;
                if (kb.rightArrowKey.isPressed || kb.dKey.isPressed) giro += 1f;
                fino = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                if (kb.spaceKey.isPressed) pulsoDisparo = true;
                if (kb.spaceKey.wasReleasedThisFrame) soltoDisparo = true;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                float lx = pad.leftStick.x.ReadValue();
                if (Mathf.Abs(lx) > 0.15f) giro += lx;
                Vector2 rs = pad.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.05f)
                {
                    _efectoX = Mathf.Clamp(rs.x, -1f, 1f);
                    _efectoY = Mathf.Clamp(rs.y, -1f, 1f);
                    ActualizarPuntoEfectoVisual();
                }
                if (pad.buttonSouth.isPressed) pulsoDisparo = true;
                if (pad.buttonSouth.wasReleasedThisFrame) soltoDisparo = true;
                if (pad.buttonEast.wasPressedThisFrame)
                {
                    if (_cargandoFuerza) { _cargandoFuerza = false; _fuerzaCarga = 0f; }
                    else Cerrar();
                }
            }
#else
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) giro -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) giro += 1f;
            fino = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKey(KeyCode.Space)) pulsoDisparo = true;
            if (Input.GetKeyUp(KeyCode.Space)) soltoDisparo = true;
#endif

            if (Mathf.Abs(giro) > 0.01f)
            {
                float vel = fino ? 0.55f : 1.9f;
                _anguloTaco += giro * vel * dt;
            }

            if (pulsoDisparo)
            {
                _cargandoFuerza = true;
                _fuerzaCarga = Mathf.Clamp01(_fuerzaCarga + dt * 0.85f);
            }
            else if (soltoDisparo && _cargandoFuerza)
            {
                _cargandoFuerza = false;
                if (_fuerzaCarga > 0.04f)
                    DispararConCarga(_fuerzaCarga);
                _fuerzaCarga = 0f;
            }
        }

        private void DispararConCarga(float carga01)
        {
            float fuerza = Mathf.Lerp(115f, PoolFisica.FuerzaMaxima, Mathf.Pow(Mathf.Clamp01(carga01), 1.15f));
            if (_modo == ModoJuegoPool.Multijugador && _red != null)
            {
                if (_red.EnviarTiroLocal(_anguloTaco, fuerza, _efectoX, _efectoY, _fisica.Posiciones[0], _reglas.BolaEnMano))
                {
                    _simulandoTiro = true;
                    _animandoGolpe = true;
                    _animGolpeT = 0f;
                    _fuerzaGolpeVisual = carga01;
                }
                return;
            }

            EjecutarTiroEnPantalla(_anguloTaco, fuerza, _efectoX, _efectoY);
        }

        private void EjecutarTiroEnPantalla(float angulo, float fuerza, float ex, float ey)
        {
            _reglas.PrepararTiro(angulo, fuerza, ex, ey);
            _simulandoTiro = true;
            _animandoGolpe = true;
            _animGolpeT = 0f;
            _fuerzaGolpeVisual = Mathf.Clamp01(fuerza / PoolFisica.FuerzaMaxima);
        }

        private void ProcesarGolpesAudio()
        {
            if (_fisica.GolpesPendientes.Count == 0) return;
            for (int i = 0; i < _fisica.GolpesPendientes.Count; i++)
            {
                var g = _fisica.GolpesPendientes[i];
                if (AudioManager.Instance != null)
                {
                    float vol = Mathf.Lerp(0.18f, 0.85f, g.Intensidad);
                    float tono = g.EsBanda ? 0.78f : Mathf.Lerp(0.95f, 1.30f, g.Intensidad);
                    AudioManager.Instance.PlayTouchPop(vol, tono);
                }
            }
            _fisica.GolpesPendientes.Clear();
        }

        private void DetectarCaidasParaAnimar()
        {
            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                if (_estabaEnMesa[i] && !_fisica.EnMesa[i])
                {
                    Vector2 p = _fisica.Posiciones[i];
                    Vector2 tr = TroneraMasCercana(p);
                    _caidasAnimadas.Add(new CaidaAnimada(i, p, tr, Time.unscaledTime));
                }
                _estabaEnMesa[i] = _fisica.EnMesa[i];
            }
        }

        private Vector2 TroneraMasCercana(Vector2 p)
        {
            Vector2 mejor = _fisica.DatosMesa.Troneras[0];
            float dMin = float.MaxValue;
            for (int t = 0; t < _fisica.DatosMesa.Troneras.Length; t++)
            {
                float d = (p - _fisica.DatosMesa.Troneras[t]).sqrMagnitude;
                if (d < dMin) { dMin = d; mejor = _fisica.DatosMesa.Troneras[t]; }
            }
            return mejor;
        }

        private void VerificarFinPartida()
        {
            if (_reglas.Estado != EstadoPartidaPool.Terminada || _resultadoRegistrado) return;
            _resultadoRegistrado = true;

            bool gane = _modo == ModoJuegoPool.Multijugador && _red != null
                ? _reglas.Ganador == _red.MiIndiceJugador
                : _reglas.Ganador == 0;

            if (_modo == ModoJuegoPool.UnJugador)
                PoolRegistro.Actual.RegistrarResultado(_idRivalActual, gane);

            string textoApuesta = "";
            if (_apuestaActivaEnPartida && _bolsa.Monto > 0 && !_bolsa.Cerrada)
            {
                var fin = gane ? FinApuesta.Ganada : FinApuesta.Perdida;
                if (_bolsa.Cerrar(fin, _nombreRivalActual))
                    GuardarPartida();

                textoApuesta = gane
                    ? $"\nTe llevas el pozo: +{ChileanCurrency.Format(_bolsa.Pozo)}"
                    : $"\nPerdiste la apuesta: -{ChileanCurrency.Format(_bolsa.Monto)}";
            }

            if (_panelResultado != null)
            {
                _panelResultado.SetActive(true);
                if (_txtTituloResultado != null)
                {
                    if (_modo == ModoJuegoPool.DosEnAparato)
                        _txtTituloResultado.text = _reglas.Ganador == 0 ? "¡GANÓ JUGADOR 1!" : "¡GANÓ JUGADOR 2!";
                    else
                        _txtTituloResultado.text = gane ? "¡GANASTE!" : "PERDISTE";
                }
                if (_txtDetalleResultado != null)
                    _txtDetalleResultado.text = FormatearMensajeActual() + textoApuesta;
                if (_txtBtnOtra != null)
                    _txtBtnOtra.text = "OTRA PARTIDA";
                if (_modo == ModoJuegoPool.Multijugador && MultiplayerManager.Instance != null)
                    RivalSocialUI.Crear(_panelResultado.transform, new Vector2(0f, -262f), MultiplayerManager.Instance.UltimoRivalId, _nombreRivalActual);
            }
        }

        private void OnClickOtraPartida()
        {
            if (_modo == ModoJuegoPool.Multijugador && _red != null)
            {
                _red.SolicitarRevancha();
                if (_txtBtnOtra != null) _txtBtnOtra.text = "ESPERANDO...";
                return;
            }
            if (_modo == ModoJuegoPool.UnJugador)
            {
                if (_panelResultado != null) _panelResultado.SetActive(false);
                IniciarUnJugador();
                return;
            }
            ComenzarPartida(_modo, 0);
        }

        // ---------------- EVENTOS DE PUNTERO EN MESA / FUERZA / EFECTO ----------------

        private Vector2 PantallaAMesa(Vector2 screenPos)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_mesaRoot, screenPos, null, out Vector2 local);
            // _mesaRoot tiene pivot (0.5, 0.5) o TopLeft: nuestros helpers crean TopLeft con anchoredPosition en top-left,
            // pero su rectTransform tiene pivot (0.5, 0.5) -> local.x in [-320*3, 320*3], local.y in [-160*3, 160*3]
            float mx = (local.x / Escala) + _fisica.DatosMesa.Ancho * 0.5f;
            float my = _fisica.DatosMesa.Alto * 0.5f - (local.y / Escala);
            return new Vector2(mx, my);
        }

        private bool PuedeInteractuarConMesa()
        {
            if (_simulandoTiro || _reglas.Estado != EstadoPartidaPool.Jugando) return false;
            if (_modo == ModoJuegoPool.UnJugador && _reglas.TurnoActual == 1) return false;
            if (_modo == ModoJuegoPool.Multijugador && (_red == null || !_red.EsMiTurno)) return false;
            return true;
        }

        private void OnMesaDown(PointerEventData e)
        {
            if (!PuedeInteractuarConMesa()) return;
            Vector2 p = PantallaAMesa(e.position);
            if (_reglas.BolaEnMano && Vector2.Distance(p, _fisica.Posiciones[0]) <= _fisica.DatosMesa.RadioBola * 2.5f)
            {
                _arrastrandoBlanca = true;
                return;
            }
            ApuntarHaciaPunto(p);
        }

        private void OnMesaDrag(PointerEventData e)
        {
            if (!PuedeInteractuarConMesa()) return;
            Vector2 p = PantallaAMesa(e.position);
            if (_arrastrandoBlanca)
            {
                _reglas.ColocarBlanca(p);
                return;
            }
            ApuntarHaciaPunto(p);
        }

        private void OnMesaUp(PointerEventData e) => _arrastrandoBlanca = false;

        private void ApuntarHaciaPunto(Vector2 p)
        {
            Vector2 b = _fisica.Posiciones[0];
            if ((p - b).sqrMagnitude < 4f) return;
            _anguloTaco = Mathf.Atan2(p.y - b.y, p.x - b.x);
        }

        private void ApuntarHaciaCentro()
        {
            Vector2 b = _fisica.Posiciones[0];
            Vector2 pie = new Vector2(_fisica.DatosMesa.PieX, _fisica.DatosMesa.CentroY);
            _anguloTaco = Mathf.Atan2(pie.y - b.y, pie.x - b.x);
        }

        private void OnFuerzaDrag(PointerEventData e)
        {
            if (!PuedeInteractuarConMesa()) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_barraFuerzaRect, e.position, null, out Vector2 local);
            float h = _barraFuerzaRect.rect.height;
            float norm = Mathf.Clamp01((local.y + h * 0.5f) / Mathf.Max(1f, h));
            _cargandoFuerza = true;
            _fuerzaCarga = norm;
        }

        private void OnFuerzaUp(PointerEventData e)
        {
            if (!PuedeInteractuarConMesa() || !_cargandoFuerza) return;
            _cargandoFuerza = false;
            if (_fuerzaCarga > 0.04f)
                DispararConCarga(_fuerzaCarga);
            _fuerzaCarga = 0f;
        }

        private void OnEfectoDrag(PointerEventData e)
        {
            if (!PuedeInteractuarConMesa()) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_panelEfectoRect, e.position, null, out Vector2 local);
            float r = _panelEfectoRect.rect.width * 0.42f;
            Vector2 norm = local / Mathf.Max(1f, r);
            if (norm.magnitude > 1f) norm.Normalize();
            _efectoX = norm.x;
            _efectoY = norm.y;
            ActualizarPuntoEfectoVisual();
        }

        private void ActualizarPuntoEfectoVisual()
        {
            if (_puntoEfecto != null && _panelEfectoRect != null)
            {
                float r = _panelEfectoRect.rect.width * 0.36f;
                _puntoEfecto.anchoredPosition = new Vector2(_efectoX * r, _efectoY * r);
            }
        }

        // ---------------- VISUALES ----------------

        private void RefrescarVisualMesa()
        {
            float wHalf = _fisica.DatosMesa.Ancho * 0.5f;
            float hHalf = _fisica.DatosMesa.Alto * 0.5f;

            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                bool activa = _fisica.EnMesa[i];
                var img = _imgsBolas[i];
                var som = _imgsSombras[i];
                if (img == null) continue;

                if (activa)
                {
                    Vector2 pos = _fisica.Posiciones[i];
                    Vector2 uiPos = new Vector2((pos.x - wHalf) * Escala, (hHalf - pos.y) * Escala);
                    img.rectTransform.anchoredPosition = uiPos;
                    img.rectTransform.localScale = Vector3.one;

                    if (_spritesBolas != null)
                    {
                        Vector2 av = _fisica.UltimoAvance[i];
                        bool vertical = Mathf.Abs(av.y) > Mathf.Abs(av.x);
                        int fase = Mathf.FloorToInt((_fisica.DistanciaRecorrida[i] % VueltaBolaPx) / VueltaBolaPx * 8f) & 7;
                        int fila = (vertical ? 8 : 0) + fase;
                        img.sprite = _spritesBolas[i, fila];
                        img.enabled = img.sprite != null;
                    }
                    else
                    {
                        img.enabled = false;
                    }

                    if (som != null)
                    {
                        som.rectTransform.anchoredPosition = uiPos + new Vector2(2f * Escala, -2f * Escala);
                        som.enabled = som.sprite != null;
                    }
                }
                else
                {
                    img.enabled = false;
                    if (som != null) som.enabled = false;
                }
            }

            // Bolas cayendo achicándose en tronera
            float ahora = Time.unscaledTime;
            for (int c = _caidasAnimadas.Count - 1; c >= 0; c--)
            {
                var caida = _caidasAnimadas[c];
                float t = (ahora - caida.InicioTiempo) / 0.22f;
                if (t >= 1f)
                {
                    _caidasAnimadas.RemoveAt(c);
                    continue;
                }
                var img = _imgsBolas[caida.Bola];
                if (img != null && _spritesBolas != null)
                {
                    Vector2 p = Vector2.Lerp(caida.Inicio, caida.Tronera, t);
                    img.rectTransform.anchoredPosition = new Vector2((p.x - wHalf) * Escala, (hHalf - p.y) * Escala);
                    img.rectTransform.localScale = Vector3.one * (1f - t);
                    img.enabled = img.sprite != null;
                }
            }

            // Taco y guías de apuntado
            bool mostrarTaco = _modo != ModoJuegoPool.Menu && !_simulandoTiro && _reglas.Estado == EstadoPartidaPool.Jugando && _fisica.EnMesa[0];
            if (_imgTaco != null)
            {
                string idTacoVisible = (_modo == ModoJuegoPool.Multijugador && _red != null && !_red.EsMiTurno)
                    ? _red.TacoRemotoId
                    : PoolCuenta.Actual.TacoActivoId();
                _imgTaco.sprite = ObtenerSpriteTaco(idTacoVisible);

                if (mostrarTaco && _imgTaco.sprite != null)
                {
                    Vector2 b = _fisica.Posiciones[0];
                    float retroceso = _cargandoFuerza ? _fuerzaCarga * 28f : (_animandoGolpe ? Mathf.Sin(_animGolpeT * Mathf.PI) * -10f : 0f);
                    float distPunta = _fisica.DatosMesa.RadioBola + 4f + retroceso;
                    Vector2 dir = new Vector2(Mathf.Cos(_anguloTaco), Mathf.Sin(_anguloTaco));
                    Vector2 punta = b - dir * distPunta;
                    _imgTaco.rectTransform.anchoredPosition = new Vector2((punta.x - wHalf) * Escala, (hHalf - punta.y) * Escala);
                    _imgTaco.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -_anguloTaco * Mathf.Rad2Deg);
                    _imgTaco.enabled = true;
                }
                else
                {
                    _imgTaco.enabled = false;
                }
            }

            ActualizarGuiasApunte(mostrarTaco, wHalf, hHalf);
            if (_rellenoFuerza != null) _rellenoFuerza.fillAmount = _cargandoFuerza ? _fuerzaCarga : 0f;
        }

        private void ActualizarGuiasApunte(bool visible, float wHalf, float hHalf)
        {
            if (_lineaApunte == null || _circuloFantasma == null || _lineaSalida == null) return;
            if (!visible || (_modo == ModoJuegoPool.UnJugador && _reglas.TurnoActual == 1))
            {
                _lineaApunte.enabled = false;
                _circuloFantasma.enabled = false;
                _lineaSalida.enabled = false;
                return;
            }

            Vector2 origen = _fisica.Posiciones[0];
            Vector2 dir = new Vector2(Mathf.Cos(_anguloTaco), Mathf.Sin(_anguloTaco));
            float r = _fisica.DatosMesa.RadioBola;

            // Raycast analítico contra bandas y bolas
            var ayuda = _modo == ModoJuegoPool.Multijugador ? NivelBotPool.Normal
                : _modo == ModoJuegoPool.UnJugador ? _nivelBot : NivelBotPool.Facil;
            float mejorT = ayuda == NivelBotPool.Facil ? 600f : ayuda == NivelBotPool.Normal ? 145f : 54f;
            int bolaGolpeada = -1;

            if (dir.x > 1e-4f) mejorT = Mathf.Min(mejorT, (_fisica.DatosMesa.X1 - r - origen.x) / dir.x);
            else if (dir.x < -1e-4f) mejorT = Mathf.Min(mejorT, (_fisica.DatosMesa.X0 + r - origen.x) / dir.x);
            if (dir.y > 1e-4f) mejorT = Mathf.Min(mejorT, (_fisica.DatosMesa.Y1 - r - origen.y) / dir.y);
            else if (dir.y < -1e-4f) mejorT = Mathf.Min(mejorT, (_fisica.DatosMesa.Y0 + r - origen.y) / dir.y);

            float rr = (2f * r) * (2f * r);
            for (int i = 1; i < PoolFisica.CantidadBolas; i++)
            {
                if (!_fisica.EnMesa[i]) continue;
                Vector2 oc = _fisica.Posiciones[i] - origen;
                float proj = Vector2.Dot(oc, dir);
                if (proj <= 0f) continue;
                float d2 = oc.sqrMagnitude - proj * proj;
                if (d2 >= rr) continue;
                float tHit = proj - Mathf.Sqrt(rr - d2);
                if (tHit > 0f && tHit < mejorT)
                {
                    mejorT = tHit;
                    bolaGolpeada = i;
                }
            }

            Vector2 impacto = origen + dir * Mathf.Max(0f, mejorT);
            DibujarSegmentoUI(_lineaApunte, origen, impacto, wHalf, hHalf, 2f);
            _lineaApunte.enabled = true;

            _circuloFantasma.rectTransform.anchoredPosition = new Vector2((impacto.x - wHalf) * Escala, (hHalf - impacto.y) * Escala);
            _circuloFantasma.enabled = bolaGolpeada > 0 && ayuda != NivelBotPool.Dificil;

            if (_circuloFantasma.enabled)
            {
                Vector2 pBola = _fisica.Posiciones[bolaGolpeada];
                Vector2 dirSalida = (pBola - impacto).normalized;
                float largoSalida = ayuda == NivelBotPool.Normal ? 24f : 52f;
                DibujarSegmentoUI(_lineaSalida, pBola, pBola + dirSalida * largoSalida, wHalf, hHalf, 2f);
                _lineaSalida.enabled = true;
            }
            else
            {
                _lineaSalida.enabled = false;
            }
        }

        private static void DibujarSegmentoUI(Image img, Vector2 a, Vector2 b, float wHalf, float hHalf, float grosor)
        {
            Vector2 ua = new Vector2((a.x - wHalf) * Escala, (hHalf - a.y) * Escala);
            Vector2 ub = new Vector2((b.x - wHalf) * Escala, (hHalf - b.y) * Escala);
            Vector2 d = ub - ua;
            img.rectTransform.anchoredPosition = (ua + ub) * 0.5f;
            img.rectTransform.sizeDelta = new Vector2(d.magnitude, grosor * Escala);
            img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }

        private void RefrescarMarcoSuperior()
        {
            if (_txtNombreJ0 != null) _txtNombreJ0.text = _modo == ModoJuegoPool.DosEnAparato ? "Jugador 1" : "Tú";
            if (_txtNombreJ1 != null) _txtNombreJ1.text = _modo == ModoJuegoPool.DosEnAparato ? "Jugador 2" : (_modo == ModoJuegoPool.Practicar ? "Práctica" : _nombreRivalActual);
            if (_txtGrupoJ0 != null) _txtGrupoJ0.text = NombreGrupo(_reglas.Grupos[0]);
            if (_txtGrupoJ1 != null) _txtGrupoJ1.text = NombreGrupo(_reglas.Grupos[1]);
            // Los textos se arman solo cuando cambia lo que muestran: esto corre en cada cuadro.
            if (_txtEstado != null)
            {
                var clave = (_reglas.UltimoSuceso, _reglas.ActorUltimoSuceso, _reglas.TurnoActual, _reglas.Ganador,
                    _modo == ModoJuegoPool.DosEnAparato,
                    (_modo == ModoJuegoPool.Multijugador && _red != null) ? _red.MiIndiceJugador : 0, _nombreRivalActual);
                if (!clave.Equals(_claveEstado))
                {
                    _claveEstado = clave;
                    _txtEstado.text = FormatearMensajeActual();
                }
            }
            if (_txtPozoMarco != null)
            {
                bool hayPozo = _modo != ModoJuegoPool.Menu && _apuestaActivaEnPartida && _bolsa.Monto > 0 && (!_bolsa.Cerrada || _reglas.Estado == EstadoPartidaPool.Terminada);
                long pozo = hayPozo ? _bolsa.Pozo : -1;
                if (pozo != _pozoMostrado)
                {
                    _pozoMostrado = pozo;
                    _txtPozoMarco.text = hayPozo ? "POZO " + ChileanCurrency.Format(_bolsa.Pozo) : "";
                }
            }

            if (_txtRelojTurno != null)
            {
                int segundos = _modo == ModoJuegoPool.Multijugador && _red != null && _reglas.Estado == EstadoPartidaPool.Jugando
                    ? Mathf.CeilToInt(_red.TiempoRestanteTurno) : -1;
                if (segundos != _segundosMostrados)
                {
                    _segundosMostrados = segundos;
                    _txtRelojTurno.text = segundos >= 0 ? $"Tiempo: {segundos} s" : "";
                }
            }

            ActualizarIconosMetidas(_iconosMetidas0, _reglas.MetidasJugador0);
            ActualizarIconosMetidas(_iconosMetidas1, _reglas.MetidasJugador1);
        }

        private void ActualizarIconosMetidas(List<Image> iconos, List<int> metidas)
        {
            for (int i = 0; i < iconos.Count; i++)
            {
                if (iconos[i] == null) continue;
                if (i < metidas.Count && _spritesBolas != null)
                {
                    int b = Mathf.Clamp(metidas[i], 0, 15);
                    iconos[i].sprite = _spritesBolas[b, 0];
                    iconos[i].enabled = iconos[i].sprite != null;
                }
                else
                {
                    iconos[i].enabled = false;
                }
            }
        }

        private string FormatearMensajeActual()
        {
            if (_reglas == null) return "";
            int miIndice = (_modo == ModoJuegoPool.Multijugador && _red != null) ? _red.MiIndiceJugador : 0;
            return _reglas.FormatearEstado(_modo == ModoJuegoPool.DosEnAparato, miIndice, _nombreRivalActual);
        }

        private Sprite ObtenerSpriteTaco(string tacoId)
        {
            string id = string.IsNullOrWhiteSpace(tacoId) ? PoolCuenta.TacoArrendadoId : tacoId.Trim();
            if (_spritesTacos.TryGetValue(id, out var cached) && cached != null)
                return cached;

            var sp = CasinoUICommon.CargarOpcional("UI/Pool/" + id)
                     ?? CasinoUICommon.CargarOpcional("UI/Pool/" + PoolCuenta.TacoArrendadoId);
            if (sp != null)
                _spritesTacos[id] = sp;
            return sp;
        }

        private static string NombreGrupo(GrupoPool g) => g switch
        {
            GrupoPool.Lisas => "Lisas (1-7)",
            GrupoPool.Rayadas => "Rayadas (9-15)",
            _ => "Sin grupo"
        };

        private static Image CrearSpriteTopLeft(string nombre, Transform padre, string ruta, float x, float y, float w, float h, bool ocultarSiFalta)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var rt = go.GetComponent<RectTransform>();
            var parentRt = (RectTransform)padre;
            float pw = parentRt.sizeDelta.x;
            float ph = parentRt.sizeDelta.y;
            rt.anchoredPosition = new Vector2((x + w * 0.5f) * Escala - pw * 0.5f, ph * 0.5f - (y + h * 0.5f) * Escala);
            rt.sizeDelta = new Vector2(w * Escala, h * Escala);

            var img = go.GetComponent<Image>();
            var sp = CasinoUICommon.CargarOpcional(ruta);
            img.sprite = sp;
            img.color = Color.white;
            img.enabled = sp != null || !ocultarSiFalta;
            img.raycastTarget = false;
            return img;
        }

        private static Image CrearSpriteCentro(string nombre, Transform padre, Sprite sp, float cx, float cy, float w, float h)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(cx, cy);
            rt.sizeDelta = new Vector2(w * Escala, h * Escala);
            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.color = Color.white;
            img.enabled = sp != null;
            img.raycastTarget = false;
            return img;
        }

        private static Image CrearLineaUI(string nombre, Transform padre, Color color)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.enabled = false;
            img.raycastTarget = false;
            return img;
        }

        private bool DebeConfirmarSalida()
        {
            if (_cerrando) return false;
            if (_modo != ModoJuegoPool.UnJugador && _modo != ModoJuegoPool.Multijugador) return false;
            return _apuestaActivaEnPartida && _bolsa.Monto > 0 && !_bolsa.Cerrada && _reglas.Estado == EstadoPartidaPool.Jugando;
        }

        private void ConfirmarSalidaConPerdida()
        {
            if (_bolsa.Monto > 0 && !_bolsa.Cerrada)
            {
                _bolsa.Cerrar(FinApuesta.Perdida, _nombreRivalActual);
                GuardarPartida();
            }
            if (_modo == ModoJuegoPool.Multijugador && MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsConnected)
                MultiplayerManager.Instance.SendPacket(new NetworkPacket(NetworkPacketType.Disconnect, "Local"));
            CerrarDirecto();
        }

        public void Cerrar()
        {
            if (_cerrando) return;
            if (_panelConfirmarSalida != null && _panelConfirmarSalida.activeSelf)
            {
                _panelConfirmarSalida.SetActive(false);
                return;
            }
            if (DebeConfirmarSalida() && _panelConfirmarSalida != null)
            {
                if (_txtConfirmarSalida != null)
                    _txtConfirmarSalida.text = $"Si te vas ahora pierdes los {ChileanCurrency.Format(_bolsa.Monto)} que apostaste.";
                _panelConfirmarSalida.SetActive(true);
                return;
            }
            CerrarDirecto();
        }

        private void CerrarDirecto()
        {
            if (_cerrando) return;
            _cerrando = true;
            EscapeRouter.Unregister(this);
            SuscribirRed(false);

            if (_modo == ModoJuegoPool.Multijugador && MultiplayerManager.Instance != null && MultiplayerManager.Instance.IsConnected)
                MultiplayerManager.Instance.DisconnectSession();

            if (Activa == this) Activa = null;
            if (_canvas != null) CasinoUICommon.Quitar(_canvas.gameObject);
            else CasinoUICommon.Quitar(gameObject);
        }

        private void OnDestroy()
        {
            SuscribirRed(false);
            if (Activa == this) Activa = null;
            EscapeRouter.Unregister(this);
        }
    }
}
