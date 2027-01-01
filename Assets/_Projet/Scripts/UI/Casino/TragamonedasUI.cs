using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Casino;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.UI.Multiplayer;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VillaDelChef.UI.Casino
{
    /// <summary>
    /// Máquina tragamonedas del casino: 3 rodillos con RectMask2D, palanca, luces animadas,
    /// bono de las ollas, tabla de premios con retorno teórico real y pago seguro sin duplicados.
    /// </summary>
    public sealed class TragamonedasUI : MonoBehaviour
    {
        public static TragamonedasUI Activa { get; private set; }
        public static bool Abierta => Activa != null;

        private const float CeldaAncho = 160f;
        private const float CeldaAlto = 152f;
        private const float EspacioRodillo = 24f;
        private static readonly float[] TiemposFreno = { 0.90f, 1.50f, 2.20f };

        private TragamonedasLogica _logica;
        private bool _celebrando;
        private int _frameGiro = -1;
        private int _indiceApuesta = 0; // 500 por defecto

        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _maquinaRoot;
        private RectTransform[] _tiras = new RectTransform[TragamonedasLogica.Rodillos];
        private Image[,] _iconosTira;
        private const int IconosPorTira = 19;
        private const float VueltaTira = 15f; // casillas: al bajar 15 la tira muestra otra vez el resultado
        private readonly Image[,] _celdasFinales = new Image[TragamonedasLogica.Rodillos, TragamonedasLogica.Filas];
        private readonly Sprite[] _spritesSimbolos = new Sprite[TragamonedasLogica.CantidadSimbolos];

        private RectTransform _palancaRect;
        private Image _palancaImg;
        private Sprite _palancaArriba;
        private Sprite _palancaAbajo;
        private readonly List<Image> _luces = new List<Image>();
        private readonly List<Image> _lineasOverlay = new List<Image>();

        private Text _txtPlata;
        private Text _txtHoy;
        private Text _txtLimite;
        private Text _txtApuesta;
        private Text _txtMensaje;
        private Text _txtContadorPremio;

        private Button _btnMenos;
        private Button _btnMas;
        private Button _btnGirar;
        private Button _btnPremios;
        private Button _btnCerrar;

        private GameObject _panelPremios;
        private GameObject _panelBono;
        private GameObject _panelGranPremio;
        private RectTransform _capaMonedas;

        private bool _girando;
        private bool _saltarGiro;
        private bool _saltarGranPremio;
        private bool _enBono;
        private TragamonedasLogica.ResultadoGiro _resultadoActual;
        private int _premioPendiente;
        private bool _premioAcreditado = true;
        private bool _cerrando;
        private Coroutine _corrutinaGiro;

        public bool EstaGirando => _girando;
        public bool EstaEnBono => _enBono;
        public bool PremiosAbiertos => _panelPremios != null && _panelPremios.activeSelf;
        public Button BotonGirar => _btnGirar;
        public Button BotonPremios => _btnPremios;
        public Button BotonCerrar => _btnCerrar;

        public static TragamonedasUI Abrir()
        {
            if (Activa != null) return Activa;

            var ui = new GameObject("TragamonedasUI_Root").AddComponent<TragamonedasUI>();
            Activa = ui;
            ui.Inicializar();
            return ui;
        }

        private void Inicializar()
        {
            _logica = new TragamonedasLogica(new System.Random(TragamonedasLogica.SemillaCriptografica()));
            CargarSprites();
            ConstruirUI();
            EscapeRouter.Register(this, Cerrar);
            RefrescarBarraSuperior();
            RefrescarApuesta();
        }

        private void CargarSprites()
        {
            for (int i = 0; i < TragamonedasLogica.Simbolos.Length; i++)
            {
                string id = TragamonedasLogica.Simbolos[i].RecetaId;
                var rec = Resources.Load<ScriptableObjects.RecipeSO>("Recipes/" + id);
                _spritesSimbolos[i] = rec == null ? null : (rec.finishedDishSprite != null ? rec.finishedDishSprite : rec.icon);
            }
            _palancaArriba = CasinoUICommon.CargarOpcional("UI/Casino/palanca_arriba");
            _palancaAbajo = CasinoUICommon.CargarOpcional("UI/Casino/palanca_abajo");
        }

        private void ConstruirUI()
        {
            _canvas = CasinoUICommon.CrearCanvasCasino("Tragamonedas_Canvas", out _safeRoot);
            transform.SetParent(_canvas.transform, false);

            // Fondo
            var fondoSp = CasinoUICommon.CargarOpcional("UI/Casino/fondo_casino");
            var fondo = new GameObject("Fondo", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fondo.transform.SetParent(_safeRoot, false);
            Junta3UI.Estirar(fondo.rectTransform);
            if (fondoSp != null) { fondo.sprite = fondoSp; fondo.color = Color.white; }
            else { fondo.sprite = null; fondo.color = new Color(0.11f, 0.06f, 0.05f, 0.94f); }
            fondo.raycastTarget = true; // bloquea clics hacia el mundo

            // Barra superior
            var barra = CasinoUICommon.CrearMarco("BarraSuperior", _safeRoot, "UI/Casino/barra_superior_9slice",
                "UI/Panels/ui_wood_panel_9slice", UIDesignTheme.ColorWoodDark, new Vector2(0f, 468f), new Vector2(1480f, 88f));
            if (!CasinoUICommon.Usa(barra, "UI/Casino/barra_superior_9slice")) barra.pixelsPerUnitMultiplier = 5f;
            _txtPlata = Junta3UI.Texto("Plata", barra.rectTransform, "", 28, UIDesignTheme.ColorTextLight, new Vector2(-460f, 0f), new Vector2(400f, 56f));
            _txtHoy = Junta3UI.Texto("Hoy", barra.rectTransform, "", 26, UIDesignTheme.ColorTextLight, new Vector2(0f, 0f), new Vector2(440f, 56f));
            _txtLimite = Junta3UI.Texto("Limite", barra.rectTransform, "", 24, new Color(1f, 0.88f, 0.62f), new Vector2(450f, 0f), new Vector2(440f, 56f));

            // Máquina principal
            var maqGo = new GameObject("Maquina", typeof(RectTransform));
            maqGo.transform.SetParent(_safeRoot, false);
            _maquinaRoot = maqGo.GetComponent<RectTransform>();
            _maquinaRoot.anchoredPosition = new Vector2(-30f, -18f);
            _maquinaRoot.sizeDelta = new Vector2(960f, 760f);

            var marco = CasinoUICommon.CrearPanel("MarcoMaquina", _maquinaRoot, "UI/Casino/maquina_frente",
                UIDesignTheme.ColorWoodBase, Vector2.zero,
                CasinoUICommon.CargarOpcional("UI/Casino/maquina_frente") != null ? new Vector2(1020f, 870f) : new Vector2(840f, 720f));
            if (CasinoUICommon.CargarOpcional("UI/Casino/maquina_frente") == null)
            {
                var panelMadera = CasinoUICommon.CargarOpcional("UI/Panels/ui_wood_panel_9slice");
                if (panelMadera != null) { marco.sprite = panelMadera; marco.type = Image.Type.Sliced; marco.color = Color.white; }
            }

            Junta3UI.Texto("TituloMaquina", _maquinaRoot, "CASINO EL PESO PERDIDO", 32, new Color(1f, 0.85f, 0.35f), new Vector2(0f, 305f), new Vector2(720f, 50f));

            // Luces alrededor del marco
            CrearLuces(_maquinaRoot);

            // Visor de rodillos
            float anchoVisor = TragamonedasLogica.Rodillos * CeldaAncho + (TragamonedasLogica.Rodillos - 1) * EspacioRodillo + 28f;
            float altoVisor = TragamonedasLogica.Filas * CeldaAlto + 24f;
            // Marco delgado: la máquina ya trae su propio marco y los rodillos llegan casi al borde.
            var visor = CasinoUICommon.CrearMarco("VisorRodillos", _maquinaRoot, "UI/Casino/caja_papel_9slice",
                "UI/Panels/ui_parchment_9slice", UIDesignTheme.ColorParchment, new Vector2(0f, 45f), new Vector2(anchoVisor, altoVisor));

            // 3 columnas con RectMask2D
            _iconosTira = new Image[TragamonedasLogica.Rodillos, IconosPorTira];
            for (int col = 0; col < TragamonedasLogica.Rodillos; col++)
            {
                float x = (col - 1) * (CeldaAncho + EspacioRodillo);
                var colGo = new GameObject("Rodillo_" + col, typeof(RectTransform), typeof(RectMask2D));
                colGo.transform.SetParent(visor.rectTransform, false);
                var colRt = colGo.GetComponent<RectTransform>();
                colRt.anchoredPosition = new Vector2(x, 0f);
                colRt.sizeDelta = new Vector2(CeldaAncho, TragamonedasLogica.Filas * CeldaAlto);

                var tiraGo = new GameObject("Tira", typeof(RectTransform));
                tiraGo.transform.SetParent(colRt, false);
                var tiraRt = tiraGo.GetComponent<RectTransform>();
                tiraRt.anchoredPosition = Vector2.zero;
                tiraRt.sizeDelta = new Vector2(CeldaAncho, CeldaAlto * IconosPorTira);
                _tiras[col] = tiraRt;

                for (int k = 0; k < IconosPorTira; k++)
                {
                    int sym = (col * 2 + k) % TragamonedasLogica.CantidadSimbolos;
                    // las 3 primeras son el resultado; el resto va encima porque la tira baja
                    float y = (k < 3 ? 1 - k : k - 1) * CeldaAlto;
                    var img = Junta3UI.Imagen("Sym_" + k, tiraRt, _spritesSimbolos[sym], Color.white, new Vector2(0f, y), new Vector2(124f, 124f));
                    img.preserveAspect = true;
                    img.enabled = img.sprite != null;
                    _iconosTira[col, k] = img;
                    if (k < 3) _celdasFinales[col, k] = img;
                }
            }

            // Capa de líneas ganadoras encima del visor
            var lineasRoot = new GameObject("LineasGanadoras", typeof(RectTransform));
            lineasRoot.transform.SetParent(visor.rectTransform, false);
            Junta3UI.Estirar(lineasRoot.GetComponent<RectTransform>());
            for (int i = 0; i < TragamonedasLogica.LineasActivas; i++)
            {
                var p0 = PosicionCeldaEnVisor(TragamonedasLogica.Lineas[i][0].col, TragamonedasLogica.Lineas[i][0].fila);
                var p2 = PosicionCeldaEnVisor(TragamonedasLogica.Lineas[i][2].col, TragamonedasLogica.Lineas[i][2].fila);
                Vector2 centro = (p0 + p2) * 0.5f;
                float largo = Vector2.Distance(p0, p2) + 90f;
                var linea = Junta3UI.Imagen("Linea_" + i, lineasRoot.transform, CasinoUICommon.CirculoSuave, new Color(1f, 0.85f, 0.2f, 0.85f), centro, new Vector2(largo, 16f));
                linea.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p2.y - p0.y, p2.x - p0.x) * Mathf.Rad2Deg);
                linea.gameObject.SetActive(false);
                _lineasOverlay.Add(linea);
            }

            // Palanca al costado derecho de la máquina
            var palancaGo = new GameObject("PalancaBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            palancaGo.transform.SetParent(_maquinaRoot, false);
            _palancaRect = palancaGo.GetComponent<RectTransform>();
            _palancaRect.anchoredPosition = new Vector2(465f, 65f);
            _palancaRect.sizeDelta = new Vector2(96f, 220f);
            _palancaImg = palancaGo.GetComponent<Image>();
            if (_palancaArriba != null)
            {
                _palancaImg.sprite = _palancaArriba;
                _palancaImg.preserveAspect = true;
                _palancaImg.color = Color.white;
            }
            else
            {
                _palancaImg.sprite = CasinoUICommon.CirculoSuave;
                _palancaImg.color = new Color(0.75f, 0.22f, 0.16f, 1f);
                Junta3UI.Texto("TxtPalanca", _palancaRect, "JALAR", 18, Color.white, Vector2.zero, new Vector2(84f, 40f));
            }
            _palancaImg.raycastTarget = true;
            var palancaBtn = palancaGo.GetComponent<Button>();
            palancaBtn.targetGraphic = _palancaImg;
            palancaBtn.onClick.AddListener(AlTocarGirar);
            UIFontHelper.SetupButton(palancaBtn, 1.05f, 0.94f, playSound: false);

            // Mensaje / contador de premio
            _txtMensaje = Junta3UI.Texto("Mensaje", _maquinaRoot, "", 28, new Color(1f, 0.95f, 0.80f), new Vector2(0f, -212f), new Vector2(760f, 46f));
            _txtContadorPremio = Junta3UI.Texto("ContadorPremio", _maquinaRoot, "", 42, new Color(1f, 0.86f, 0.28f), new Vector2(0f, 185f), new Vector2(560f, 64f));
            _txtContadorPremio.gameObject.SetActive(false);

            // Controles inferiores
            _btnMenos = Junta3UI.Boton("BtnMenos", _maquinaRoot, "-", "secondary", new Vector2(-305f, -285f), new Vector2(86f, 70f), () => CambiarApuesta(-1));
            _txtApuesta = Junta3UI.Texto("TxtApuesta", _maquinaRoot, "", 28, Color.white, new Vector2(-198f, -285f), new Vector2(130f, 64f));
            _btnMas = Junta3UI.Boton("BtnMas", _maquinaRoot, "+", "secondary", new Vector2(-91f, -285f), new Vector2(86f, 70f), () => CambiarApuesta(1));
            _btnGirar = Junta3UI.Boton("BtnGirar", _maquinaRoot, "GIRAR", "success", new Vector2(65f, -285f), new Vector2(200f, 76f), AlTocarGirar);
            _btnPremios = Junta3UI.Boton("BtnPremios", _maquinaRoot, "PREMIOS", "primary", new Vector2(262f, -285f), new Vector2(170f, 70f), AbrirPremios);

            ConfigurarNavegacionMando();

            // Capa de monedas
            var monedasGo = new GameObject("CapaMonedas", typeof(RectTransform));
            monedasGo.transform.SetParent(_safeRoot, false);
            _capaMonedas = monedasGo.GetComponent<RectTransform>();
            Junta3UI.Estirar(_capaMonedas);

            _btnCerrar = CasinoUICommon.CrearBotonCerrar(_safeRoot, Cerrar);
            if (EventSystem.current != null && _btnGirar != null)
                EventSystem.current.SetSelectedGameObject(_btnGirar.gameObject);
        }

        private void ConfigurarNavegacionMando()
        {
            _btnMenos.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = _btnMas };
            _btnMas.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _btnMenos, selectOnRight = _btnGirar };
            _btnGirar.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _btnMas, selectOnRight = _btnPremios };
            _btnPremios.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = _btnGirar };
        }

        private void CrearLuces(RectTransform padre)
        {
            for (int i = 0; i < 16; i++)
            {
                float t = i / 16f;
                Vector2 pos;
                if (i < 5) pos = new Vector2(-340f + i * 170f, 336f);
                else if (i < 8) pos = new Vector2(394f, 240f - (i - 5) * 170f);
                else if (i < 13) pos = new Vector2(340f - (i - 8) * 170f, -336f);
                else pos = new Vector2(-394f, -100f + (i - 13) * 170f);

                var bulb = Junta3UI.Imagen("Luz_" + i, padre, CasinoUICommon.CirculoSuave, new Color(1f, 0.85f, 0.35f, 0.4f), pos, new Vector2(20f, 20f));
                _luces.Add(bulb);
            }
        }

        private static Vector2 PosicionCeldaEnVisor(int col, int fila)
        {
            float x = (col - 1) * (CeldaAncho + EspacioRodillo);
            float y = (1 - fila) * CeldaAlto;
            return new Vector2(x, y);
        }

        private void Update()
        {
            if (_cerrando) return;
            ActualizarLuces();

            if (!PauseMenuUI.IsPaused && !EscapeRouter.WasConsumedThisFrame && EscapeRouter.IsBackOrEscapePressedThisFrame())
            {
                EscapeRouter.ConsumeEscape();
                if (PremiosAbiertos) { CerrarPremios(); return; }
                if (_panelGranPremio != null && _panelGranPremio.activeSelf) { _saltarGranPremio = true; return; }
                Cerrar();
                return;
            }

            if (PremiosAbiertos || _enBono)
            {
                UIInputFocusGuard.HandleDpadNavigation(gameObject);
                return;
            }

            if (_panelGranPremio != null && _panelGranPremio.activeSelf)
            {
                if (SePulsoConfirmar()) _saltarGranPremio = true;
                return;
            }

            UIInputFocusGuard.HandleDpadNavigation(gameObject);

            // Enter y A ya accionan el botón elegido; aquí solo cuentan si no hay ninguno.
            if (SePulsoEspacio() || (SePulsoConfirmar() && !HayBotonElegido()))
                AlTocarGirar();
        }

        private static bool HayBotonElegido()
        {
            var es = EventSystem.current;
            var elegido = es != null ? es.currentSelectedGameObject : null;
            return elegido != null && elegido.activeInHierarchy && elegido.GetComponent<Selectable>() != null;
        }

        private static bool SePulsoEspacio()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            return kb != null && kb.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        private static bool SePulsoConfirmar()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
                return true;
            var pad = Gamepad.current;
            if (pad != null && pad.buttonSouth.wasPressedThisFrame)
                return true;
            return false;
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0);
#endif
        }

        private void ActualizarLuces()
        {
            float t = Time.unscaledTime;
            bool premio = _resultadoActual != null && _resultadoActual.PremioTotal > _resultadoActual.Apuesta && !_girando;
            for (int i = 0; i < _luces.Count; i++)
            {
                float alfa;
                Color col;
                if (premio)
                {
                    alfa = ((int)(t * 10f) + i) % 2 == 0 ? 1f : 0.25f;
                    col = i % 2 == 0 ? new Color(1f, 0.88f, 0.25f) : new Color(0.35f, 0.95f, 0.45f);
                }
                else if (_girando)
                {
                    int paso = (int)(t * 14f) % _luces.Count;
                    int dist = Mathf.Abs(i - paso);
                    alfa = dist <= 2 ? 1f : 0.2f;
                    col = new Color(1f, 0.72f, 0.22f);
                }
                else
                {
                    alfa = 0.35f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * 2.5f - i * 0.45f));
                    col = new Color(1f, 0.85f, 0.45f);
                }
                _luces[i].color = new Color(col.r, col.g, col.b, alfa);
            }
        }

        private void CambiarApuesta(int delta)
        {
            if (_girando || _enBono) return;
            _indiceApuesta = Mathf.Clamp(_indiceApuesta + delta, 0, TragamonedasLogica.ApuestasValidas.Length - 1);
            RefrescarApuesta();
        }

        private void RefrescarApuesta()
        {
            int ap = TragamonedasLogica.ApuestasValidas[_indiceApuesta];
            if (_txtApuesta != null) _txtApuesta.text = ChileanCurrency.Format(ap);
            if (_btnMenos != null) _btnMenos.interactable = _indiceApuesta > 0;
            if (_btnMas != null) _btnMas.interactable = _indiceApuesta < TragamonedasLogica.ApuestasValidas.Length - 1;
        }

        private void RefrescarBarraSuperior()
        {
            int plata = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            var lim = CasinoLimites.Actual;
            lim.SincronizarDia();
            int neto = lim.NetoHoy;
            int margen = lim.MargenPerdidaDisponible();

            if (_txtPlata != null) _txtPlata.text = "Tu plata: " + ChileanCurrency.Format(plata);
            if (_txtHoy != null)
            {
                _txtHoy.text = "Hoy: " + ChileanCurrency.FormatGain(neto);
                _txtHoy.color = neto >= 0 ? new Color(0.55f, 0.95f, 0.55f) : new Color(1f, 0.55f, 0.50f);
            }
            if (_txtLimite != null)
                _txtLimite.text = $"Te queda para hoy: {ChileanCurrency.Format(margen)}";
        }

        public void AlTocarGirar()
        {
            if (_cerrando || _enBono || PremiosAbiertos || _celebrando || _frameGiro == Time.frameCount) return;
            _frameGiro = Time.frameCount;
            if (_girando)
            {
                _saltarGiro = true;
                return;
            }

            int apuesta = TragamonedasLogica.ApuestasValidas[_indiceApuesta];
            int saldo = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;

            if (!CasinoLimites.Actual.PuedeApostar(apuesta, saldo, out string motivo))
            {
                if (_txtMensaje != null) _txtMensaje.text = motivo;
                CasinoUICommon.TocarSonido(0.6f);
                return;
            }

            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendCoins(apuesta))
            {
                if (_txtMensaje != null) _txtMensaje.text = "No alcanza la plata en caja.";
                return;
            }

            CasinoLimites.Actual.RegistrarApuesta(apuesta);
            _resultadoActual = _logica.Girar(apuesta);
            _premioPendiente = _resultadoActual.PremioLineas;
            _premioAcreditado = _premioPendiente <= 0;

            RefrescarBarraSuperior();
            OcultarLineas();
            if (_txtMensaje != null) _txtMensaje.text = "";
            if (_txtContadorPremio != null) _txtContadorPremio.gameObject.SetActive(false);

            _corrutinaGiro = StartCoroutine(CorrutinaGiro());
        }

        private void OcultarLineas()
        {
            for (int i = 0; i < _lineasOverlay.Count; i++)
                _lineasOverlay[i].gameObject.SetActive(false);
        }

        private IEnumerator CorrutinaGiro()
        {
            _girando = true;
            _saltarGiro = false;
            SetControlesInteractivos(false);

            // Animación palanca abajo
            if (_palancaImg != null && _palancaAbajo != null) _palancaImg.sprite = _palancaAbajo;
            if (_palancaRect != null) _palancaRect.localScale = new Vector3(1f, 0.85f, 1f);
            CasinoUICommon.TocarSonido(0.85f);

            // Cargar la grilla destino en las 3 primeras posiciones de cada tira
            for (int col = 0; col < TragamonedasLogica.Rodillos; col++)
            {
                for (int fila = 0; fila < TragamonedasLogica.Filas; fila++)
                {
                    int sym = _resultadoActual.Grilla[col, fila];
                    _iconosTira[col, fila].sprite = _spritesSimbolos[sym];
                    _iconosTira[col, fila].enabled = _spritesSimbolos[sym] != null;
                    _iconosTira[col, fila].rectTransform.localScale = Vector3.one;
                    // copia del resultado al final de la vuelta, para que el salto no se note
                    _iconosTira[col, 17 - fila].sprite = _spritesSimbolos[sym];
                    _iconosTira[col, 17 - fila].enabled = _spritesSimbolos[sym] != null;
                }
            }

            float elapsed = 0f;
            bool[] frenado = new bool[TragamonedasLogica.Rodillos];
            float alturaBucle = CeldaAlto * VueltaTira;

            while (elapsed < TiemposFreno[2] + 0.03f && !(_saltarGiro && elapsed > 0.2f))
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                elapsed += dt;

                if (elapsed > 0.25f)
                {
                    if (_palancaImg != null && _palancaArriba != null) _palancaImg.sprite = _palancaArriba;
                    if (_palancaRect != null) _palancaRect.localScale = Vector3.one;
                }

                for (int col = 0; col < TragamonedasLogica.Rodillos; col++)
                {
                    if (frenado[col]) continue;
                    if (elapsed >= TiemposFreno[col])
                    {
                        frenado[col] = true;
                        StartCoroutine(ReboteRodillo(col));
                        CasinoUICommon.TocarSonido(0.95f + col * 0.1f);
                        continue;
                    }

                    float ramp = Mathf.Clamp01(elapsed / 0.25f);
                    float y = _tiras[col].anchoredPosition.y - dt * 2100f * ramp;
                    if (y < -alturaBucle) y += alturaBucle;
                    _tiras[col].anchoredPosition = new Vector2(0f, y);
                }
                yield return null;
            }

            // Asegurar que todos los rodillos queden en posición final
            if (_palancaImg != null && _palancaArriba != null) _palancaImg.sprite = _palancaArriba;
            if (_palancaRect != null) _palancaRect.localScale = Vector3.one;

            for (int col = 0; col < TragamonedasLogica.Rodillos; col++)
            {
                if (!frenado[col])
                {
                    StartCoroutine(ReboteRodillo(col));
                    CasinoUICommon.TocarSonido(0.95f + col * 0.1f);
                }
            }
            yield return new WaitForSecondsRealtime(0.36f);

            _celebrando = true;
            _girando = false;
            AcreditarPremioPendiente();

            if (_resultadoActual.ActivaBonoOllas)
            {
                yield return MostrarBonoOllas();
            }

            yield return CelebrarResultado(_resultadoActual);

            _celebrando = false;
            RefrescarBarraSuperior();
            SetControlesInteractivos(true);
            _corrutinaGiro = null;
        }

        private IEnumerator ReboteRodillo(int col)
        {
            var rt = _tiras[col];
            float fin = -CeldaAlto * VueltaTira;
            yield return Junta3UI.Animar(0.20f, t =>
            {
                if (rt != null) rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(fin + CeldaAlto * 2.4f, fin - 18f, 1f - (1f - t) * (1f - t)));
            });
            yield return Junta3UI.Animar(0.12f, t =>
            {
                if (rt != null) rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(fin - 18f, fin, t));
            });
            if (rt != null) rt.anchoredPosition = Vector2.zero;
        }

        private IEnumerator CelebrarResultado(TragamonedasLogica.ResultadoGiro res)
        {
            if (res == null) yield break;

            for (int i = 0; i < res.LineasGanadoras.Count; i++)
            {
                int idx = res.LineasGanadoras[i].IndiceLinea;
                if (idx >= 0 && idx < _lineasOverlay.Count)
                    _lineasOverlay[idx].gameObject.SetActive(true);
            }

            int total = res.PremioTotal;
            if (total <= 0)
                yield break; // sin ganancia: solo se detiene, nada de mensajes que inviten a seguir

            if (total <= res.Apuesta)
            {
                if (_txtMensaje != null) _txtMensaje.text = "Recuperas " + ChileanCurrency.Format(total);
                yield break;
            }

            float mult = total / (float)res.Apuesta;
            CasinoUICommon.TocarMoneda();

            // Saltar iconos ganadores
            StartCoroutine(SaltarGanadores(res));

            // Contador subiendo hasta el premio
            if (_txtContadorPremio != null)
            {
                _txtContadorPremio.gameObject.SetActive(true);
                yield return Junta3UI.Animar(0.55f, t =>
                {
                    int val = Mathf.RoundToInt(Mathf.Lerp(0f, total, t));
                    _txtContadorPremio.text = "+" + ChileanCurrency.Format(val);
                });
            }

            int cuantasMonedas = mult >= 50f ? 28 : mult > 4f ? 18 : 10;
            StartCoroutine(LluviaMonedas(cuantasMonedas));

            if (mult >= 50f)
            {
                yield return MostrarGranPremio(total);
            }
            else if (mult > 4f)
            {
                // Temblor suave
                yield return Junta3UI.Animar(0.35f, t =>
                {
                    if (_maquinaRoot != null)
                        _maquinaRoot.anchoredPosition = new Vector2(-30f, -18f) + UnityEngine.Random.insideUnitCircle * (12f * (1f - t));
                });
                if (_maquinaRoot != null) _maquinaRoot.anchoredPosition = new Vector2(-30f, -18f);
            }
        }

        private IEnumerator SaltarGanadores(TragamonedasLogica.ResultadoGiro res)
        {
            var celdas = new HashSet<(int, int)>();
            foreach (var lg in res.LineasGanadoras)
            {
                foreach (var p in TragamonedasLogica.Lineas[lg.IndiceLinea])
                    celdas.Add(p);
            }
            yield return Junta3UI.Animar(0.5f, t =>
            {
                float s = 1f + 0.22f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f));
                foreach (var (col, fila) in celdas)
                {
                    if (_celdasFinales[col, fila] != null)
                        _celdasFinales[col, fila].rectTransform.localScale = Vector3.one * s;
                }
            });
            foreach (var (col, fila) in celdas)
            {
                if (_celdasFinales[col, fila] != null)
                    _celdasFinales[col, fila].rectTransform.localScale = Vector3.one;
            }
        }

        private IEnumerator LluviaMonedas(int cantidad)
        {
            var monedas = new RectTransform[cantidad];
            var datos = new Vector3[cantidad]; // x, atraso, velY
            for (int i = 0; i < cantidad; i++)
            {
                var img = Junta3UI.Imagen("Moneda", _capaMonedas, CasinoUICommon.IconoMoneda, Color.white, new Vector2(0f, 700f), new Vector2(56f, 56f));
                img.preserveAspect = true;
                monedas[i] = img.rectTransform;
                datos[i] = new Vector3(UnityEngine.Random.Range(-620f, 620f), UnityEngine.Random.Range(0f, 0.5f), UnityEngine.Random.Range(550f, 920f));
            }

            for (float t = 0f; t < 1.8f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < cantidad; i++)
                {
                    if (monedas[i] == null) continue;
                    float dt = Mathf.Max(0f, t - datos[i].y);
                    monedas[i].anchoredPosition = new Vector2(datos[i].x + 18f * Mathf.Sin(dt * 4f + i), 560f - dt * datos[i].z);
                    monedas[i].localScale = new Vector3(Mathf.Cos(dt * 6f), 1f, 1f);
                }
                yield return null;
            }

            for (int i = 0; i < cantidad; i++)
            {
                if (monedas[i] != null) CasinoUICommon.Quitar(monedas[i].gameObject);
            }
        }

        private IEnumerator MostrarBonoOllas()
        {
            _enBono = true;
            var res = _resultadoActual;
            var tapadaSp = CasinoUICommon.CargarOpcional("UI/Casino/olla_tapada");
            var abiertaSp = CasinoUICommon.CargarOpcional("UI/Casino/olla_abierta");

            _panelBono = new GameObject("BonoOllas", typeof(RectTransform), typeof(Image));
            _panelBono.transform.SetParent(_safeRoot, false);
            var bg = _panelBono.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.7f);
            bg.raycastTarget = true;
            Junta3UI.Estirar(bg.rectTransform);

            var caja = CasinoUICommon.CrearPanel("CajaBono", _panelBono.transform, "UI/Panels/ui_wood_panel_9slice",
                UIDesignTheme.ColorWoodBase, Vector2.zero, new Vector2(1020f, 480f));
            Junta3UI.Texto("TituloBono", caja.rectTransform, "¡BONO DE LAS OLLAS!", 42, new Color(1f, 0.85f, 0.30f), new Vector2(0f, 165f), new Vector2(880f, 60f));
            var sub = Junta3UI.Texto("SubBono", caja.rectTransform, "Elige una olla para destapar tu premio", 26, UIDesignTheme.ColorTextLight, new Vector2(0f, 108f), new Vector2(880f, 44f));

            var botones = new Button[5];
            var textos = new Text[5];
            var imgs = new Image[5];
            bool elegida = false;

            for (int i = 0; i < 5; i++)
            {
                int idx = i;
                float x = (i - 2) * 185f;
                var ollaGo = new GameObject("Olla_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                ollaGo.transform.SetParent(caja.rectTransform, false);
                var rt = ollaGo.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(x, -30f);
                rt.sizeDelta = new Vector2(155f, 155f);

                var img = ollaGo.GetComponent<Image>();
                if (tapadaSp != null) { img.sprite = tapadaSp; img.color = Color.white; img.preserveAspect = true; }
                else { img.sprite = CasinoUICommon.CirculoSuave; img.color = new Color(0.68f, 0.34f, 0.16f); }
                img.raycastTarget = true;
                imgs[i] = img;

                textos[i] = Junta3UI.Texto("Mult", rt, "?", 34, Color.white, Vector2.zero, new Vector2(140f, 60f));
                var btn = ollaGo.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() =>
                {
                    if (elegida) return;
                    elegida = true;
                    int premioBono = res.ElegirOlla(idx);
                    _premioPendiente += premioBono;
                    _premioAcreditado = false;
                    AcreditarPremioPendiente();
                    CasinoUICommon.TocarMoneda();

                    for (int j = 0; j < 5; j++)
                    {
                        if (abiertaSp != null) imgs[j].sprite = abiertaSp;
                        else imgs[j].color = j == idx ? new Color(0.90f, 0.65f, 0.20f) : new Color(0.45f, 0.35f, 0.30f);
                        textos[j].text = "x" + res.OllasMultiplicadores[j];
                        textos[j].color = j == idx ? new Color(1f, 0.95f, 0.4f) : new Color(0.85f, 0.85f, 0.85f);
                        botones[j].interactable = false;
                    }
                    sub.text = $"¡Destapaste x{res.OllasMultiplicadores[idx]}! Ganaste {ChileanCurrency.Format(premioBono)}";
                });
                UIFontHelper.SetupButton(btn, 1.06f, 0.94f, playSound: true);
                botones[i] = btn;
            }

            if (EventSystem.current != null && botones[2] != null)
                EventSystem.current.SetSelectedGameObject(botones[2].gameObject);

            while (!elegida && _panelBono != null)
                yield return null;

            yield return new WaitForSecondsRealtime(1.8f);
            if (_panelBono != null) CasinoUICommon.Quitar(_panelBono);
            _panelBono = null;
            _enBono = false;
        }

        private IEnumerator MostrarGranPremio(int total)
        {
            _saltarGranPremio = false;
            _panelGranPremio = new GameObject("GranPremio", typeof(RectTransform), typeof(Image), typeof(Button));
            _panelGranPremio.transform.SetParent(_safeRoot, false);
            var bg = _panelGranPremio.GetComponent<Image>();
            bg.color = new Color(0.12f, 0.04f, 0.02f, 0.82f);
            bg.raycastTarget = true;
            Junta3UI.Estirar(bg.rectTransform);
            _panelGranPremio.GetComponent<Button>().onClick.AddListener(() => _saltarGranPremio = true);

            var caja = CasinoUICommon.CrearPanel("CajaGP", _panelGranPremio.transform, "UI/Panels/ui_wood_panel_9slice",
                UIDesignTheme.ColorWoodBase, Vector2.zero, new Vector2(860f, 380f));
            Junta3UI.Texto("TituloGP", caja.rectTransform, "¡GRAN PREMIO!", 68, new Color(1f, 0.86f, 0.25f), new Vector2(0f, 65f), new Vector2(780f, 100f));
            Junta3UI.Texto("MontoGP", caja.rectTransform, ChileanCurrency.Format(total), 56, Color.white, new Vector2(0f, -35f), new Vector2(780f, 80f));
            Junta3UI.Texto("PieGP", caja.rectTransform, "Toca para continuar", 22, new Color(1f, 0.9f, 0.7f), new Vector2(0f, -125f), new Vector2(500f, 40f));

            float t = 0f;
            while (t < 3f && !_saltarGranPremio && _panelGranPremio != null)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            if (_panelGranPremio != null) CasinoUICommon.Quitar(_panelGranPremio);
            _panelGranPremio = null;
        }

        public void AbrirPremios()
        {
            if (_girando || _enBono) return;
            if (_panelPremios != null)
            {
                _panelPremios.SetActive(true);
                _btnCerrar.transform.SetAsLastSibling();
                return;
            }

            _panelPremios = new GameObject("PanelPremios", typeof(RectTransform), typeof(Image));
            _panelPremios.transform.SetParent(_safeRoot, false);
            var bg = _panelPremios.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.72f);
            bg.raycastTarget = true;
            Junta3UI.Estirar(bg.rectTransform);

            var caja = CasinoUICommon.CrearPanelCremaCasino("CajaPremios", _panelPremios.transform,
                new Vector2(1060f, 820f), new Vector2(1060f, 760f));
            Junta3UI.Texto("TituloPremios", caja.rectTransform, "TABLA DE PREMIOS Y PROBABILIDADES", 34, UIDesignTheme.ColorTextDark, new Vector2(0f, 325f), new Vector2(960f, 54f));

            for (int i = 0; i < TragamonedasLogica.Simbolos.Length; i++)
            {
                var info = TragamonedasLogica.Simbolos[i];
                float y = 240f - i * 68f;
                var ico = Junta3UI.Imagen("Ico_" + i, caja.rectTransform, _spritesSimbolos[i], Color.white, new Vector2(-340f, y), new Vector2(56f, 56f));
                ico.preserveAspect = true;
                ico.enabled = ico.sprite != null;

                double probLineaPct = TragamonedasLogica.ProbabilidadLinea(i) * 100.0;
                string lineaTxt = $"3 iguales en línea: x{info.PremioMultiplicador}   ·   Prob. por línea: {probLineaPct:0.000}%";
                Junta3UI.Texto("Info_" + i, caja.rectTransform, lineaTxt, 24, UIDesignTheme.ColorTextDark, new Vector2(40f, y), new Vector2(680f, 50f));
            }

            double probBonoPct = TragamonedasLogica.ProbabilidadBonoOllas() * 100.0;
            Junta3UI.Texto("BonoInfo", caja.rectTransform,
                $"3 o más completos en cualquier casilla abren el Bono de las Ollas (x1 a x9) · Prob: {probBonoPct:0.00}%",
                21, UIDesignTheme.ColorWoodBase, new Vector2(0f, -245f), new Vector2(960f, 44f));

            int retornoPorMil = Mathf.RoundToInt((float)(TragamonedasLogica.RetornoTeorico() * 1000.0));
            Junta3UI.Texto("RetornoInfo", caja.rectTransform,
                $"De cada $1.000 apostados la máquina devuelve cerca de ${retornoPorMil} a la larga: la casa siempre gana un poco.",
                21, UIDesignTheme.ColorDanger, new Vector2(0f, -290f), new Vector2(960f, 44f));

            Junta3UI.Boton("CerrarPremios", caja.rectTransform, "VOLVER", "secondary", new Vector2(0f, -342f), new Vector2(220f, 58f), CerrarPremios);
            _btnCerrar.transform.SetAsLastSibling();
        }

        public void CerrarPremios()
        {
            if (_panelPremios != null) _panelPremios.SetActive(false);
        }

        private void SetControlesInteractivos(bool activos)
        {
            if (_btnMenos != null) _btnMenos.interactable = activos && _indiceApuesta > 0;
            if (_btnMas != null) _btnMas.interactable = activos && _indiceApuesta < TragamonedasLogica.ApuestasValidas.Length - 1;
            if (_btnPremios != null) _btnPremios.interactable = activos;
        }

        public void AcreditarPremioPendiente()
        {
            if (_premioAcreditado) return;
            _premioAcreditado = true;
            if (_premioPendiente > 0)
            {
                CasinoUICommon.PagarPremioSinDuplicar(_premioPendiente);
            }
            _premioPendiente = 0;
        }

        /// <summary>Al irse: si quedaba un bono sin destapar se abre la primera olla (vienen barajadas) y se paga todo.</summary>
        private void CobrarTodo()
        {
            if (_resultadoActual != null && _resultadoActual.ActivaBonoOllas && _resultadoActual.OllaElegida < 0)
            {
                _premioPendiente += _resultadoActual.ElegirOlla(0);
                _premioAcreditado = false;
            }
            AcreditarPremioPendiente();
        }

        public void Cerrar()
        {
            if (_cerrando || Activa != this) return;
            _cerrando = true;
            Activa = null;
            EscapeRouter.Unregister(this);

            if (_corrutinaGiro != null) StopCoroutine(_corrutinaGiro);
            CobrarTodo();
            CasinoUICommon.MostrarResumenAlCerrarSiJugo();

            if (_canvas != null) CasinoUICommon.Quitar(_canvas.gameObject);
            else CasinoUICommon.Quitar(gameObject);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) AcreditarPremioPendiente();
        }

        private void OnDisable()
        {
            CobrarTodo();
        }

        private void OnDestroy()
        {
            CobrarTodo();
            EscapeRouter.Unregister(this);
            if (Activa == this) Activa = null;
        }
    }
}
