using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Casino;
using VillaDelChef.Economy;
using VillaDelChef.UI.Multiplayer;
using Celda = VillaDelChef.Network.Modes.Junta3Logica.Celda;

namespace VillaDelChef.UI.Casino
{
    /// <summary>
    /// Junta y Gana del casino para una persona: tablero 7x7 de Junta3Logica sin reloj,
    /// 20 jugadas, barra de metas, pista tras 6 segundos y modo pagado o práctica gratis.
    /// </summary>
    public sealed class JuntaYGanaUI : MonoBehaviour
    {
        public static JuntaYGanaUI Activa { get; private set; }
        public static bool Abierta => Activa != null;

        private const int Lado = Network.Modes.Junta3Logica.Lado;
        private const float Paso = 98f;
        private const float SegundosParaPista = 6f;

        private JuntaYGanaLogica _logica;
        private bool _partidaActiva;
        private bool _ocupado;
        private int _yaPagado; // si la app se pausa se paga lo alcanzado y después solo la diferencia
        private bool _cerrando;
        private Celda? _elegida;
        private float _sinMover;
        private Celda? _pistaA;
        private Celda? _pistaB;

        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _mesa;
        private RectTransform _marca;
        private readonly Sprite[] _dibujos = new Sprite[Network.Modes.Junta3Logica.Tipos];
        private readonly Image[,] _fichas = new Image[Lado, Lado];
        private readonly Junta3Casilla[,] _casillas = new Junta3Casilla[Lado, Lado];

        private Text _txtPlata;
        private Text _txtHoy;
        private Text _txtPuntaje;
        private Text _txtJugadas;
        private Text _txtAviso;
        private Image _barraMetas;
        private Button _btnJugar;
        private Text _txtBtnJugar;
        private Button _btnPracticar;
        private Button _btnCerrar;

        public bool EstaOcupado => _ocupado;
        public bool PartidaActiva => _partidaActiva;

        public static JuntaYGanaUI Abrir()
        {
            if (Activa != null) return Activa;

            var ui = new GameObject("JuntaYGanaUI_Root").AddComponent<JuntaYGanaUI>();
            Activa = ui;
            ui.Inicializar();
            return ui;
        }

        private void Inicializar()
        {
            for (int i = 0; i < _dibujos.Length; i++)
                _dibujos[i] = Junta3UI.DibujoDe(i);

            ConstruirUI();
            EscapeRouter.Register(this, Cerrar);
            IniciarPartida(esPractica: true, cobrar: false);
            _partidaActiva = false;
            RefrescarUI();
        }

        private void ConstruirUI()
        {
            _canvas = CasinoUICommon.CrearCanvasCasino("JuntaYGana_Canvas", out _safeRoot);
            transform.SetParent(_canvas.transform, false);

            var fondoSp = CasinoUICommon.CargarOpcional("UI/Casino/fondo_casino");
            var fondo = new GameObject("Fondo", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fondo.transform.SetParent(_safeRoot, false);
            Junta3UI.Estirar(fondo.rectTransform);
            if (fondoSp != null) { fondo.sprite = fondoSp; fondo.color = Color.white; }
            else { fondo.sprite = null; fondo.color = new Color(0.11f, 0.06f, 0.05f, 0.94f); }
            fondo.raycastTarget = true;

            // Barra superior
            var barra = CasinoUICommon.CrearMarco("BarraSuperior", _safeRoot, "UI/Casino/barra_superior_9slice",
                "UI/Panels/ui_wood_panel_9slice", UIDesignTheme.ColorWoodDark, new Vector2(0f, 468f), new Vector2(1480f, 84f));
            if (!CasinoUICommon.Usa(barra, "UI/Casino/barra_superior_9slice")) barra.pixelsPerUnitMultiplier = 5f;
            _txtPlata = Junta3UI.Texto("Plata", barra.rectTransform, "", 28, UIDesignTheme.ColorTextLight, new Vector2(-420f, 0f), new Vector2(420f, 52f));
            _txtHoy = Junta3UI.Texto("Hoy", barra.rectTransform, "", 26, UIDesignTheme.ColorTextLight, new Vector2(60f, 0f), new Vector2(440f, 52f));

            // Tablero a la izquierda
            float ladoMesa = Lado * Paso + 48f;

            // El tallado va en una imagen aparte, más grande, para que las casillas no lo tapen.
            var marcoTallado = CasinoUICommon.CargarOpcional("UI/Casino/marco_tablero_9slice") != null
                ? CasinoUICommon.CrearMarco("MarcoTablero", _safeRoot, "UI/Casino/marco_tablero_9slice", null,
                    UIDesignTheme.ColorWoodBase, new Vector2(-280f, -34f), new Vector2(828f, 828f))
                : null;
            if (marcoTallado != null)
                CasinoUICommon.PonerRemate(marcoTallado, "UI/Casino/remate_tablero", 6f);

            var marco = CasinoUICommon.CrearPanel("Mesa", _safeRoot, "UI/Panels/ui_wood_panel_9slice",
                UIDesignTheme.ColorWoodBase, new Vector2(-280f, -34f), new Vector2(ladoMesa, ladoMesa));
            _mesa = marco.rectTransform;
            marco.enabled = marcoTallado == null; // con el marco nuevo, "Mesa" solo ordena las casillas
            var dibujoCasilla = CasinoUICommon.CargarOpcional("UI/Casino/casilla_junta");

            for (int x = 0; x < Lado; x++)
            {
                for (int y = 0; y < Lado; y++)
                {
                    var c = new Celda(x, y);
                    var colorCasilla = (x + y) % 2 == 0 ? new Color(1f, 0.92f, 0.74f) : new Color(0.95f, 0.79f, 0.56f);
                    var fondoCasilla = dibujoCasilla != null
                        ? Junta3UI.Imagen("Casilla", _mesa, dibujoCasilla, colorCasilla, Lugar(c), Vector2.one * (Paso - 6f))
                        : Junta3UI.Placa("Casilla", _mesa, colorCasilla, Lugar(c), Vector2.one * (Paso - 6f));
                    fondoCasilla.raycastTarget = true;
                    var casilla = fondoCasilla.gameObject.AddComponent<Junta3Casilla>();
                    casilla.Celda = c;
                    casilla.AlTocar = Tocar;
                    casilla.AlDeslizar = Intentar;
                    casilla.targetGraphic = fondoCasilla;
                    _casillas[x, y] = casilla;

                    var ficha = Junta3UI.Imagen("Ficha", _mesa, null, Color.white, Lugar(c), Vector2.one * (Paso * 0.86f));
                    ficha.preserveAspect = true;
                    ficha.enabled = false;
                    _fichas[x, y] = ficha;
                }
            }

            for (int x = 0; x < Lado; x++)
            {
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
                }
            }

            _marca = Junta3UI.Placa("Elegida", _mesa, new Color(1f, 0.70f, 0.12f, 0.85f), Vector2.zero, Vector2.one * (Paso + 2f)).rectTransform;
            _marca.gameObject.SetActive(false);

            // Panel derecho: marcador, metas y botones
            bool marcoInfo = CasinoUICommon.CargarOpcional("UI/Casino/panel_casino_9slice") != null;
            var panelDer = CasinoUICommon.CrearMarco("PanelInfo", _safeRoot, "UI/Casino/panel_casino_9slice",
                "UI/Panels/ui_parchment_9slice", UIDesignTheme.ColorParchment,
                new Vector2(460f, marcoInfo ? -46f : -34f), marcoInfo ? new Vector2(640f, 800f) : new Vector2(620f, 730f));
            float sube = marcoInfo ? 12f : 0f; // el centro bajó 12: textos y botones quedan donde estaban
            if (marcoInfo) CasinoUICommon.PonerRemate(panelDer, "UI/Casino/remate_panel_casino", 15f);

            Junta3UI.Texto("Titulo", panelDer.rectTransform, "JUNTA Y GANA", 38, UIDesignTheme.ColorTextDark, new Vector2(0f, 305f + sube), new Vector2(540f, 56f));
            _txtPuntaje = Junta3UI.Texto("Puntaje", panelDer.rectTransform, "Puntos: 0", 36, UIDesignTheme.ColorWoodBase, new Vector2(0f, 235f + sube), new Vector2(540f, 50f));
            _txtJugadas = Junta3UI.Texto("Jugadas", panelDer.rectTransform, "Jugadas: 20", 28, UIDesignTheme.ColorTextDark, new Vector2(0f, 185f + sube), new Vector2(540f, 44f));

            // Barra de metas
            var marcoBarra = CasinoUICommon.CrearMarco("MarcoBarra", panelDer.rectTransform, "UI/Casino/surco_9slice", "UI/ui_slider_trough",
                UIDesignTheme.ColorWoodDark, new Vector2(0f, 115f + sube), new Vector2(520f, 42f), new Vector2(520f, 36f));
            if (!CasinoUICommon.Usa(marcoBarra, "UI/Casino/surco_9slice")) marcoBarra.pixelsPerUnitMultiplier = 3f;
            _barraMetas = Junta3UI.Imagen("RellenoBarra", marcoBarra.rectTransform, CasinoUICommon.Liso, new Color(0.28f, 0.68f, 0.25f), Vector2.zero, new Vector2(500f, 16f));
            _barraMetas.type = Image.Type.Filled;
            _barraMetas.fillMethod = Image.FillMethod.Horizontal;
            _barraMetas.fillAmount = 0f;

            for (int i = 0; i < JuntaYGanaMetas.MetasPuntos.Length; i++)
            {
                int pts = JuntaYGanaMetas.MetasPuntos[i];
                int premio = JuntaYGanaMetas.PremiosPesos[i];
                float y = 48f + sube - i * 42f;
                Junta3UI.Texto("Meta_" + i, panelDer.rectTransform,
                    $"{pts} pts  ->  {ChileanCurrency.Format(premio)}",
                    24, UIDesignTheme.ColorTextDark, new Vector2(0f, y), new Vector2(500f, 38f));
            }

            _txtAviso = Junta3UI.Texto("Aviso", panelDer.rectTransform, "Elige JUGAR o PRACTICAR GRATIS.", 22, UIDesignTheme.ColorDanger, new Vector2(0f, -135f + sube), new Vector2(540f, 56f));
            _txtAviso.horizontalOverflow = HorizontalWrapMode.Wrap;

            _btnJugar = Junta3UI.Boton("BtnJugar", panelDer.rectTransform, "", "success", new Vector2(0f, -225f + sube), new Vector2(420f, 74f), IniciarPagada);
            _txtBtnJugar = _btnJugar.GetComponentInChildren<Text>();
            _btnPracticar = Junta3UI.Boton("BtnPracticar", panelDer.rectTransform, "PRACTICAR GRATIS", "primary", new Vector2(0f, -310f + sube), new Vector2(420f, 68f), IniciarPractica);

            _btnCerrar = CasinoUICommon.CrearBotonCerrar(_safeRoot, Cerrar);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_btnJugar.gameObject);
        }

        private static Vector2 Lugar(Celda c) =>
            new Vector2((c.X - (Lado - 1) * 0.5f) * Paso, (c.Y - (Lado - 1) * 0.5f) * Paso);

        public void IniciarPagada()
        {
            if (_ocupado) return;
            int costo = JuntaYGanaMetas.CostoEntrada;
            int saldo = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;

            if (!CasinoLimites.Actual.PuedeApostar(costo, saldo, out string motivo, esJuntaPagada: true))
            {
                if (_txtAviso != null) _txtAviso.text = motivo;
                CasinoUICommon.TocarSonido(0.6f);
                return;
            }

            if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendCoins(costo))
            {
                if (_txtAviso != null) _txtAviso.text = "No alcanza la plata en caja.";
                return;
            }

            CasinoLimites.Actual.RegistrarApuesta(costo, esJuntaPagada: true);
            IniciarPartida(esPractica: false, cobrar: true);
        }

        public void IniciarPractica()
        {
            if (_ocupado) return;
            IniciarPartida(esPractica: true, cobrar: false);
        }

        private void IniciarPartida(bool esPractica, bool cobrar)
        {
            AcreditarPremioPendiente();
            int semilla = TragamonedasLogica.SemillaCriptografica();
            _logica = new JuntaYGanaLogica(semilla, esPractica);
            _partidaActiva = true;
            _yaPagado = 0;
            _elegida = null;
            _sinMover = 0f;
            _pistaA = _pistaB = null;
            if (_marca != null) _marca.gameObject.SetActive(false);

            SincronizarDibujosTablero();
            if (_txtAviso != null)
                _txtAviso.text = esPractica ? "Modo práctica gratis (sin premio)." : "Partida pagada: ¡junta platillos para ganar!";
            RefrescarUI();

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_casillas[Lado / 2, Lado / 2].gameObject);
        }

        private void SincronizarDibujosTablero()
        {
            for (int x = 0; x < Lado; x++)
            {
                for (int y = 0; y < Lado; y++)
                {
                    var img = _fichas[x, y];
                    img.sprite = _dibujos[_logica.Tablero[x, y]];
                    img.enabled = img.sprite != null;
                    img.rectTransform.anchoredPosition = Lugar(new Celda(x, y));
                    img.rectTransform.localScale = Vector3.one;
                }
            }
        }

        private void Update()
        {
            if (_cerrando) return;

            if (!PauseMenuUI.IsPaused && !EscapeRouter.WasConsumedThisFrame && EscapeRouter.IsBackOrEscapePressedThisFrame())
            {
                EscapeRouter.ConsumeEscape();
                Cerrar();
                return;
            }

            if (_partidaActiva && !_ocupado && !_logica.Terminada)
            {
                _sinMover += Time.unscaledDeltaTime;
                if (_sinMover >= SegundosParaPista)
                {
                    if (!_pistaA.HasValue && _logica.Tablero.BuscarJugada(out var pa, out var pb))
                    {
                        _pistaA = pa;
                        _pistaB = pb;
                    }
                    if (_pistaA.HasValue && _pistaB.HasValue)
                    {
                        float s = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 7f);
                        _fichas[_pistaA.Value.X, _pistaA.Value.Y].rectTransform.localScale = Vector3.one * s;
                        _fichas[_pistaB.Value.X, _pistaB.Value.Y].rectTransform.localScale = Vector3.one * s;
                    }
                }
            }
        }

        private void Tocar(Celda c)
        {
            if (!_partidaActiva || _ocupado || _logica.Terminada) return;
            if (_elegida.HasValue && _elegida.Value.EsVecina(c))
            {
                Intentar(_elegida.Value, c);
                return;
            }
            Elegir(_elegida.HasValue && _elegida.Value.Equals(c) ? (Celda?)null : c);
            CasinoUICommon.TocarSonido(1f);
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
            if (!_partidaActiva || _ocupado || _logica.Terminada || !b.Dentro) return;
            Elegir(null);
            LimpiarPista();
            StartCoroutine(Jugar(a, b));
        }

        /// <summary>Ejecuta la primera jugada válida (para pruebas automáticas QA).</summary>
        public bool JugarUnaPorQa()
        {
            if (!_partidaActiva || _ocupado || _logica.Terminada) return false;
            if (!_logica.Tablero.BuscarJugada(out var a, out var b)) return false;
            Intentar(a, b);
            return true;
        }

        private void LimpiarPista()
        {
            _sinMover = 0f;
            if (_pistaA.HasValue) _fichas[_pistaA.Value.X, _pistaA.Value.Y].rectTransform.localScale = Vector3.one;
            if (_pistaB.HasValue) _fichas[_pistaB.Value.X, _pistaB.Value.Y].rectTransform.localScale = Vector3.one;
            _pistaA = _pistaB = null;
        }

        private IEnumerator Jugar(Celda a, Celda b)
        {
            _ocupado = true;
            var fa = _fichas[a.X, a.Y].rectTransform;
            var fb = _fichas[b.X, b.Y].rectTransform;
            yield return Junta3UI.Animar(0.12f, t =>
            {
                fa.anchoredPosition = Vector2.Lerp(Lugar(a), Lugar(b), t);
                fb.anchoredPosition = Vector2.Lerp(Lugar(b), Lugar(a), t);
            });

            if (!_logica.IntentarIntercambio(a, b))
            {
                CasinoUICommon.TocarSonido(0.6f);
                yield return Junta3UI.Animar(0.12f, t =>
                {
                    fa.anchoredPosition = Vector2.Lerp(Lugar(b), Lugar(a), t);
                    fb.anchoredPosition = Vector2.Lerp(Lugar(a), Lugar(b), t);
                });
                _ocupado = false;
                yield break;
            }

            (_fichas[a.X, a.Y], _fichas[b.X, b.Y]) = (_fichas[b.X, b.Y], _fichas[a.X, a.Y]);
            RefrescarUI();

            for (int cadena = 1; ; cadena++)
            {
                var grupos = _logica.Tablero.Quitar();
                if (grupos.Count == 0) break;

                int puntosPaso = JuntaYGanaLogica.CalcularPuntosPaso(grupos, cadena);
                _logica.SumarPuntos(puntosPaso);
                RefrescarUI();

                yield return EstallarGrupos(grupos, puntosPaso, cadena);
                yield return Caer();
            }

            if (_logica.Tablero.MezclarSiHaceFalta())
            {
                SincronizarDibujosTablero();
            }

            _ocupado = false;
            if (_logica.Terminada)
            {
                FinalizarPartida();
            }
        }

        private IEnumerator EstallarGrupos(List<Network.Modes.Junta3Logica.Grupo> grupos, int puntosPaso, int cadena)
        {
            var quitadas = new List<Image>();
            Vector2 centroTotal = Vector2.zero;
            int totalCeldas = 0;

            foreach (var g in grupos)
            {
                foreach (var c in g.Celdas)
                {
                    centroTotal += Lugar(c);
                    totalCeldas++;
                    quitadas.Add(_fichas[c.X, c.Y]);
                    _fichas[c.X, c.Y] = null;
                }
            }

            if (totalCeldas > 0)
            {
                Vector2 centro = centroTotal / totalCeldas;
                StartCoroutine(FlotarPuntos(centro, $"+{puntosPaso}" + (cadena > 1 ? $" x{Mathf.Min(cadena, JuntaYGanaMetas.TopeMultiplicadorCadena)}" : "")));
            }

            CasinoUICommon.TocarSonido(0.9f + 0.12f * cadena);
            yield return Junta3UI.Animar(0.16f, t =>
            {
                foreach (var f in quitadas)
                    f.rectTransform.localScale = Vector3.one * (t < 0.3f ? 1f + t * 0.5f : 1.15f * (1f - t));
            });
            foreach (var f in quitadas) CasinoUICommon.Quitar(f.gameObject);
        }

        private IEnumerator Caer()
        {
            var caidas = _logica.Tablero.Caer();
            var fichas = new List<RectTransform>();
            foreach (var c in caidas)
            {
                Image ficha;
                if (c.Desde >= Lado)
                {
                    var img = Junta3UI.Imagen("Ficha", _mesa, _dibujos[_logica.Tablero[c.X, c.Hasta]], Color.white, Lugar(new Celda(c.X, c.Desde)), Vector2.one * (Paso * 0.86f));
                    img.preserveAspect = true;
                    img.enabled = false;
                    ficha = img;
                }
                else
                {
                    ficha = _fichas[c.X, c.Desde];
                    _fichas[c.X, c.Desde] = null;
                }
                _fichas[c.X, c.Hasta] = ficha;
                ficha.rectTransform.SetSiblingIndex(_marca.GetSiblingIndex());
                fichas.Add(ficha.rectTransform);
            }

            yield return Junta3UI.Animar(0.20f, t =>
            {
                for (int i = 0; i < caidas.Count; i++)
                {
                    float y = Mathf.Lerp(caidas[i].Desde, caidas[i].Hasta, t * t);
                    fichas[i].anchoredPosition = new Vector2((caidas[i].X - (Lado - 1) * 0.5f) * Paso, (y - (Lado - 1) * 0.5f) * Paso);
                    fichas[i].GetComponent<Image>().enabled = y < Lado - 0.4f && _dibujos[_logica.Tablero[caidas[i].X, caidas[i].Hasta]] != null;
                }
            });
        }

        private IEnumerator FlotarPuntos(Vector2 lugar, string texto)
        {
            var t = Junta3UI.Texto("PtsFlotante", _mesa, texto, 32, new Color(1f, 0.88f, 0.30f), lugar, new Vector2(260f, 70f));
            yield return Junta3UI.Animar(0.7f, k =>
            {
                if (t == null) return;
                t.rectTransform.anchoredPosition = lugar + Vector2.up * (60f * k);
                t.color = new Color(1f, 0.88f, 0.30f, 1f - k * k);
            });
            if (t != null) CasinoUICommon.Quitar(t.gameObject);
        }

        private void FinalizarPartida()
        {
            _partidaActiva = false;
            CasinoLimites.Actual.RegistrarPuntajeJunta(_logica.Puntaje);
            int premio = _logica.PremioActual;
            AcreditarPremioPendiente();

            if (!_logica.EsPractica)
            {
                if (premio > 0)
                {
                    CasinoUICommon.TocarMoneda();
                    if (_txtAviso != null) _txtAviso.text = $"¡Terminaste! Hiciste {_logica.Puntaje} pts y ganaste {ChileanCurrency.Format(premio)}.";
                }
                else
                {
                    if (_txtAviso != null) _txtAviso.text = $"Terminaste con {_logica.Puntaje} pts.";
                }
            }
            else
            {
                if (_txtAviso != null) _txtAviso.text = $"Práctica terminada: {_logica.Puntaje} puntos.";
            }

            RefrescarUI();
        }

        private void RefrescarUI()
        {
            int plata = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            var lim = CasinoLimites.Actual;
            lim.SincronizarDia();
            int neto = lim.NetoHoy;

            if (_txtPlata != null) _txtPlata.text = "Tu plata: " + ChileanCurrency.Format(plata);
            if (_txtHoy != null)
            {
                _txtHoy.text = "Hoy: " + ChileanCurrency.FormatGain(neto);
                _txtHoy.color = neto >= 0 ? new Color(0.55f, 0.95f, 0.55f) : new Color(1f, 0.55f, 0.50f);
            }

            if (_logica != null)
            {
                if (_txtPuntaje != null) _txtPuntaje.text = "Puntos: " + _logica.Puntaje;
                if (_txtJugadas != null) _txtJugadas.text = "Jugadas: " + _logica.JugadasRestantes;
                if (_barraMetas != null)
                {
                    float maxMeta = JuntaYGanaMetas.MetasPuntos[JuntaYGanaMetas.MetasPuntos.Length - 1];
                    _barraMetas.fillAmount = Mathf.Clamp01(_logica.Puntaje / maxMeta);
                }
            }

            if (_txtBtnJugar != null)
                _txtBtnJugar.text = $"JUGAR {ChileanCurrency.Format(JuntaYGanaMetas.CostoEntrada)} ({lim.PartidasRestantesHoy} hoy)";

            bool puedeEmpezar = !_ocupado && (!_partidaActiva || (_logica != null && _logica.Terminada));
            if (_btnJugar != null) _btnJugar.interactable = puedeEmpezar && lim.PartidasRestantesHoy > 0;
            if (_btnPracticar != null) _btnPracticar.interactable = puedeEmpezar;
        }

        public void AcreditarPremioPendiente()
        {
            if (_logica == null) return;
            int falta = _logica.PremioActual - _yaPagado;
            if (falta <= 0) return;
            _yaPagado += falta;
            CasinoUICommon.PagarPremioSinDuplicar(falta);
        }

        public void Cerrar()
        {
            if (_cerrando || Activa != this) return;
            _cerrando = true;
            Activa = null;
            EscapeRouter.Unregister(this);

            StopAllCoroutines();
            AcreditarPremioPendiente();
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
            AcreditarPremioPendiente();
        }

        private void OnDestroy()
        {
            AcreditarPremioPendiente();
            EscapeRouter.Unregister(this);
            if (Activa == this) Activa = null;
        }
    }
}
