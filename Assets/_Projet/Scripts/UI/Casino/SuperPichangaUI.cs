using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Casino;
using VillaDelChef.Economy;
using VillaDelChef.UI.Multiplayer;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VillaDelChef.UI.Casino
{
    /// <summary>
    /// Máquina de pinball chilena SÚPER PICHANGA (640x360 escalado x3 a 1920x1080).
    /// Reutiliza CasinoUICommon, cobra al lanzar la primera bolita, resuelve el resultado
    /// al caer en el hoyo (o al cerrar si quedó en juego) y acredita premios una sola vez.
    /// </summary>
    public sealed class SuperPichangaUI : MonoBehaviour
    {
        public static SuperPichangaUI Activa { get; private set; }
        public static bool Abierta => Activa != null;

        private const float Escala = 3f;
        private const float DuracionAnillo = 2.4f;

        private sealed class BotonMultiToque : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public Action<bool> AlCambiarEstado;
            private readonly HashSet<int> _punteros = new HashSet<int>();

            public bool Presionado => _punteros.Count > 0;

            public void OnPointerDown(PointerEventData eventData)
            {
                bool estaba = _punteros.Count > 0;
                _punteros.Add(eventData.pointerId);
                if (!estaba) AlCambiarEstado?.Invoke(true);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                if (_punteros.Remove(eventData.pointerId) && _punteros.Count == 0)
                    AlCambiarEstado?.Invoke(false);
            }

            public void OnPointerExit(PointerEventData eventData)
            {
                if (_punteros.Remove(eventData.pointerId) && _punteros.Count == 0)
                    AlCambiarEstado?.Invoke(false);
            }

            public void Limpiar()
            {
                if (_punteros.Count > 0)
                {
                    _punteros.Clear();
                    AlCambiarEstado?.Invoke(false);
                }
            }
        }

        private PichangaLogica _logica;
        private PichangaFisica _fisica;

        private readonly int[] _creditos = new int[PichangaLogica.CantidadEquipos];
        private readonly int[] _ultimaApuesta = new int[PichangaLogica.CantidadEquipos];
        private bool _tieneUltimaApuesta;
        private int _equipoSeleccionadoMando;

        private bool _modoGratis;
        private bool _partidaEnCurso;
        private bool _esBolaAcumulado;
        private bool _apuestaCobrada;
        private int _apuestaEnCurso;
        private int _kPendiente;
        private int _hoyoRespaldo;
        private int _premioPendiente;
        private bool _premioAcreditado = true;
        private bool _animandoAnillo;
        private bool _celebrando;
        private bool _cerrando;
        private float _cargaSegundos;
        private bool _cargandoLanzamiento;
        private bool _lanzarConBoton;
        private bool _paletaIzqBoton;
        private bool _paletaDerBoton;
        private GameObject _btnEmpujar;
        private Coroutine _corrutinaAnillo;

        private Canvas _canvas;
        private RectTransform _safeRoot;
        private RectTransform _escenaRoot;
        private RectTransform _tableroRoot;
        private RectTransform _mesaRoot;
        private RectTransform _capaMonedas;

        private Image _imgBola;
        private readonly List<Image> _estelaBola = new List<Image>();
        private readonly Queue<Vector2> _posEstela = new Queue<Vector2>();
        private Image _imgPaletaIzq;
        private Image _imgPaletaDer;
        private Image _imgResorte;
        private readonly Image[] _lucesAnillo = new Image[PichangaLogica.CantidadCasillas];
        private readonly Image[,] _fichas = new Image[PichangaLogica.CantidadEquipos, PichangaLogica.MaxCreditosPorEquipo];
        private readonly Button[] _btnsEquipo = new Button[PichangaLogica.CantidadEquipos];
        private readonly Image[] _imgsEquipo = new Image[PichangaLogica.CantidadEquipos];
        private readonly Sprite[] _spBotonEquipo = new Sprite[PichangaLogica.CantidadEquipos];
        private readonly Sprite[] _spBotonEquipoHundido = new Sprite[PichangaLogica.CantidadEquipos];
        private readonly Sprite[] _spFichaEquipo = new Sprite[PichangaLogica.CantidadEquipos];

        private Sprite _spRojo;
        private Sprite _spRojoHundido;
        private Sprite _spAzul;
        private Sprite _spAzulHundido;

        private Image _imgPaletaIzqBtn;
        private Image _imgLanzarBtn;
        private Image _imgPaletaDerBtn;
        private BotonMultiToque _mtPaletaIzq;
        private BotonMultiToque _mtLanzar;
        private BotonMultiToque _mtPaletaDer;

        private Button _btnRepetir;
        private Button _btnBorrar;
        private Button _btnPremios;
        private Button _btnGratis;
        private Text _txtBtnGratis;
        private Button _btnCerrar;

        private Text _txtAcumulado;
        private Text _txtApuesta;
        private Text _txtPremio;
        private Text _txtCredito;
        private Text _txtMensaje;
        private GameObject _panelPremios;

        private readonly List<(Image img, float expira)> _destellos = new List<(Image, float)>();

        public bool EstaEnJuego => _partidaEnCurso;
        public bool EstaCorriendoAnillo => _animandoAnillo;
        public bool ModoGratis => _modoGratis;
        public PichangaFisica Fisica => _fisica;

        public static SuperPichangaUI Abrir()
        {
            if (Activa != null) return Activa;

            var ui = new GameObject("SuperPichangaUI_Root").AddComponent<SuperPichangaUI>();
            Activa = ui;
            ui.Inicializar();
            return ui;
        }

        private void Inicializar()
        {
            _logica = new PichangaLogica(new System.Random(PichangaLogica.SemillaCriptografica()));
            var mesa = PichangaFisica.CargarMesaDesdeResources();
            if (mesa == null) mesa = CrearMesaPorDefecto();
            _fisica = new PichangaFisica(mesa, new System.Random(PichangaLogica.SemillaCriptografica()));

            CargarSprites();
            ConstruirUI();
            EscapeRouter.Register(this, Cerrar);
            RefrescarTablero();
            ActualizarVisualFisica();
        }

        private static PichangaFisica.Mesa CrearMesaPorDefecto()
        {
            var mesa = new PichangaFisica.Mesa
            {
                Ancho = 270f,
                Alto = 300f,
                RadioBola = 5f,
                Salida = new Vector2(245f, 272f),
                DesagueY = 291f,
                TieneCompuerta = true,
                Compuerta = new PichangaFisica.Segmento(new Vector2(234f, 84f), new Vector2(256f, 74f))
            };
            mesa.Muros.Add(new PichangaFisica.Segmento(new Vector2(14f, 286f), new Vector2(14f, 14f)));
            mesa.Muros.Add(new PichangaFisica.Segmento(new Vector2(14f, 14f), new Vector2(256f, 14f)));
            mesa.Muros.Add(new PichangaFisica.Segmento(new Vector2(256f, 14f), new Vector2(256f, 286f)));
            mesa.Muros.Add(new PichangaFisica.Segmento(new Vector2(234f, 286f), new Vector2(234f, 84f)));
            for (int i = 0; i < 20; i++)
                mesa.Hoyos.Add(new PichangaFisica.Hoyo(i + 1, new Vector2(40f + (i % 5) * 44f, 98f + (i / 5) * 28f), 7f));
            return mesa;
        }

        private void CargarSprites()
        {
            for (int t = 0; t < PichangaLogica.CantidadEquipos; t++)
            {
                _spBotonEquipo[t] = CasinoUICommon.CargarOpcional("UI/Casino/pinball_boton_" + t);
                _spBotonEquipoHundido[t] = CasinoUICommon.CargarOpcional("UI/Casino/pinball_boton_" + t + "_hundido");
                _spFichaEquipo[t] = CasinoUICommon.CargarOpcional("UI/Casino/pinball_ficha_" + t);
            }
            _spRojo = CasinoUICommon.CargarOpcional("UI/Casino/pinball_rojo");
            _spRojoHundido = CasinoUICommon.CargarOpcional("UI/Casino/pinball_rojo_hundido");
            _spAzul = CasinoUICommon.CargarOpcional("UI/Casino/pinball_azul");
            _spAzulHundido = CasinoUICommon.CargarOpcional("UI/Casino/pinball_azul_hundido");
        }

        private void ConstruirUI()
        {
            _canvas = CasinoUICommon.CrearCanvasCasino("SuperPichanga_Canvas", out _safeRoot);
            transform.SetParent(_canvas.transform, false);

            var bloqueador = new GameObject("Bloqueador", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bloqueador.transform.SetParent(_safeRoot, false);
            Junta3UI.Estirar(bloqueador.rectTransform);
            bloqueador.color = new Color(0.08f, 0.05f, 0.04f, 0.96f);
            bloqueador.raycastTarget = true;

            var escenaGo = new GameObject("Escena640x360", typeof(RectTransform));
            escenaGo.transform.SetParent(_safeRoot, false);
            _escenaRoot = escenaGo.GetComponent<RectTransform>();
            _escenaRoot.anchorMin = new Vector2(0.5f, 0.5f);
            _escenaRoot.anchorMax = new Vector2(0.5f, 0.5f);
            _escenaRoot.pivot = new Vector2(0.5f, 0.5f);
            _escenaRoot.anchoredPosition = Vector2.zero;
            _escenaRoot.sizeDelta = new Vector2(640f * Escala, 360f * Escala);

            // Fondo 640x360 en 0,0
            CrearSpriteTopLeft("Fondo", _escenaRoot, "UI/Casino/pinball_fondo", 0f, 0f, 640f, 360f);

            // Tablero 300x300 en 14,6
            var imgTablero = CrearSpriteTopLeft("Tablero", _escenaRoot, "UI/Casino/pinball_tablero", 14f, 6f, 300f, 300f);
            _tableroRoot = imgTablero.rectTransform;

            // Visor del acumulado 96,44 de 108x22, números rojos de luz
            _txtAcumulado = CrearTextoTopLeft("Acumulado", _tableroRoot, "$2.000", 96f, 44f, 108f, 22f, 42, new Color(1f, 0.20f, 0.16f));

            // Anillo de 20 casillas: centro 150,182; radio 82; 18*i grados desde arriba en sentido del reloj
            var spLuz = CasinoUICommon.CargarOpcional("UI/Casino/pinball_luz");
            for (int i = 0; i < PichangaLogica.CantidadCasillas; i++)
            {
                float rad = (18f * i) * Mathf.Deg2Rad;
                float cx = 150f + 82f * Mathf.Sin(rad);
                float cy = 182f - 82f * Mathf.Cos(rad);
                var luz = CrearSpriteCentro("LuzAnillo_" + i, _tableroRoot, spLuz, cx, cy, 34f, 34f);
                luz.color = new Color(1f, 0.92f, 0.5f, 0.15f);
                _lucesAnillo[i] = luz;
            }

            // Fichas de apuesta: 0..3 izquierda (97 + k*13), 4..7 derecha (163 + k*13); filas 146, 162, 178, 194
            for (int t = 0; t < PichangaLogica.CantidadEquipos; t++)
            {
                float baseX = t < 4 ? 97f : 163f;
                float cy = 146f + (t % 4) * 16f;
                for (int k = 0; k < PichangaLogica.MaxCreditosPorEquipo; k++)
                {
                    float cx = baseX + k * 13f;
                    var f = CrearSpriteCentro($"Ficha_{t}_{k}", _tableroRoot, _spFichaEquipo[t], cx, cy, 11f, 11f);
                    if (_spFichaEquipo[t] == null) f.enabled = false;
                    else f.color = new Color(1f, 1f, 1f, 0.18f);
                    _fichas[t, k] = f;
                }
            }

            // Tres visores chicos sobre el tablero
            _txtApuesta = CrearTextoTopLeft("VisorApuesta", _tableroRoot, "$0", 90f, 211f, 36f, 12f, 22, new Color(1f, 0.88f, 0.4f));
            _txtPremio = CrearTextoTopLeft("VisorPremio", _tableroRoot, "$0", 132f, 211f, 36f, 12f, 22, new Color(0.55f, 1f, 0.55f));
            _txtCredito = CrearTextoTopLeft("VisorCredito", _tableroRoot, "$0", 174f, 211f, 36f, 12f, 22, Color.white);

            // Mesa 270x300 en 330,6
            var imgMesa = CrearSpriteTopLeft("Mesa", _escenaRoot, "UI/Casino/pinball_mesa", 330f, 6f, 270f, 300f);
            _mesaRoot = imgMesa.rectTransform;

            // Resorte 12x40 en la salida
            var spResorte = CasinoUICommon.CargarOpcional("UI/Casino/pinball_resorte");
            _imgResorte = CrearSpriteCentro("Resorte", _mesaRoot, spResorte, _fisica.DatosMesa.Salida.x, _fisica.DatosMesa.Salida.y + 16f, 12f, 40f);

            // Paletas 30x10, pivote en (4, 5), derecha espejada
            var spPaleta = CasinoUICommon.CargarOpcional("UI/Casino/pinball_paleta");
            for (int i = 0; i < _fisica.DatosMesa.Paletas.Count; i++)
            {
                var pal = _fisica.DatosMesa.Paletas[i];
                var imgP = CrearSpriteCentro("Paleta_" + i, _mesaRoot, spPaleta, pal.Pivote.x, pal.Pivote.y, 30f, 10f);
                imgP.rectTransform.pivot = new Vector2(4f / 30f, 0.5f);
                if (pal.Lado < 0)
                {
                    imgP.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
                    _imgPaletaDer = imgP;
                }
                else
                {
                    _imgPaletaIzq = imgP;
                }
            }

            // Estela y bolita 11x11
            var spBola = CasinoUICommon.CargarOpcional("UI/Casino/pinball_bola");
            for (int i = 0; i < 4; i++)
            {
                var tr = CrearSpriteCentro("Estela_" + i, _mesaRoot, spBola, _fisica.PosBola.x, _fisica.PosBola.y, 11f, 11f);
                if (spBola != null) tr.color = new Color(1f, 1f, 1f, 0.18f * (1f - i * 0.22f));
                _estelaBola.Add(tr);
            }
            _imgBola = CrearSpriteCentro("Bolita", _mesaRoot, spBola, _fisica.PosBola.x, _fisica.PosBola.y, 11f, 11f);

            // Vidrio 270x300 encima de la bolita, en 330,6
            var imgVidrio = CrearSpriteTopLeft("Vidrio", _escenaRoot, "UI/Casino/pinball_vidrio", 330f, 6f, 270f, 300f);
            imgVidrio.raycastTarget = false;

            // Mensaje informativo discreto sobre el tablero inferior
            _txtMensaje = CrearTextoTopLeft("Mensaje", _escenaRoot, "Elige tus equipos (mín. $500) y lanza la bolita.", 14f, 286f, 300f, 20f, 22, new Color(1f, 0.94f, 0.78f));

            // Botones de los 8 equipos: 40x30 en y=312, x = 14 + 44*T
            for (int t = 0; t < PichangaLogica.CantidadEquipos; t++)
            {
                int equipo = t;
                var btn = CrearBotonArcade("BtnEquipo_" + t, _escenaRoot, _spBotonEquipo[t], _spBotonEquipoHundido[t],
                    14f + 44f * t, 312f, 40f, 30f, (t + 1).ToString(), out var imgBtn, out var mt);
                mt.AlCambiarEstado = presionado =>
                {
                    if (imgBtn.enabled && _spBotonEquipo[equipo] != null)
                        imgBtn.sprite = presionado && _spBotonEquipoHundido[equipo] != null ? _spBotonEquipoHundido[equipo] : _spBotonEquipo[equipo];
                    if (presionado) ApostarEquipo(equipo);
                };
                _btnsEquipo[t] = btn;
                _imgsEquipo[t] = imgBtn;
            }

            // Paleta izquierda, Lanzar, Paleta derecha (multi-toque)
            CrearBotonArcade("BtnPaletaIzq", _escenaRoot, _spRojo, _spRojoHundido, 376f, 312f, 40f, 30f, "IZQ", out _imgPaletaIzqBtn, out _mtPaletaIzq);
            _mtPaletaIzq.AlCambiarEstado = p =>
            {
                _paletaIzqBoton = p;
                if (_imgPaletaIzqBtn.enabled && _spRojo != null)
                    _imgPaletaIzqBtn.sprite = p && _spRojoHundido != null ? _spRojoHundido : _spRojo;
            };

            CrearBotonArcade("BtnLanzar", _escenaRoot, _spAzul, _spAzulHundido, 420f, 312f, 40f, 30f, "TIRAR", out _imgLanzarBtn, out _mtLanzar);
            _mtLanzar.AlCambiarEstado = p =>
            {
                _lanzarConBoton = p;
                if (_imgLanzarBtn.enabled && _spAzul != null)
                    _imgLanzarBtn.sprite = p && _spAzulHundido != null ? _spAzulHundido : _spAzul;
                if (p) IniciarCargaLanzamiento();
                else SoltarLanzamiento();
            };

            CrearBotonArcade("BtnPaletaDer", _escenaRoot, _spRojo, _spRojoHundido, 464f, 312f, 40f, 30f, "DER", out _imgPaletaDerBtn, out _mtPaletaDer);
            _mtPaletaDer.AlCambiarEstado = p =>
            {
                _paletaDerBoton = p;
                if (_imgPaletaDerBtn.enabled && _spRojo != null)
                    _imgPaletaDerBtn.sprite = p && _spRojoHundido != null ? _spRojoHundido : _spRojo;
            };

            // Empujar la mesa: solo con el dedo, en la franja libre a la derecha de la mesa (330..600)
            var empujar = CrearBotonArcade("BtnEmpujar", _escenaRoot, _spAzul, _spAzulHundido, 600f, 262f, 40f, 30f, "EMPUJAR", out var imgEmpujar, out var mtEmpujar);
            if (_spAzul != null)
                CrearTextoTopLeft("Lbl", empujar.transform, "EMPUJAR", 0f, 0f, 40f, 30f, 24, Color.white);
            mtEmpujar.AlCambiarEstado = p =>
            {
                if (imgEmpujar.enabled && _spAzul != null)
                    imgEmpujar.sprite = p && _spAzulHundido != null ? _spAzulHundido : _spAzul;
                if (p) _fisica.Empujar(0f);
            };
            _btnEmpujar = empujar.gameObject;
            _btnEmpujar.SetActive(EntradaActual.EsPantalla);

            // Botones del proyecto a la derecha
            _btnRepetir = CrearBotonProyecto("BtnRepetir", _escenaRoot, "REPETIR", "secondary", 512f, 308f, 60f, 22f, RepetirApuesta);
            _btnBorrar = CrearBotonProyecto("BtnBorrar", _escenaRoot, "BORRAR", "secondary", 576f, 308f, 60f, 22f, BorrarApuesta);
            _btnPremios = CrearBotonProyecto("BtnPremios", _escenaRoot, "PREMIOS", "primary", 512f, 334f, 60f, 22f, AbrirPremios);
            _btnGratis = CrearBotonProyecto("BtnGratis", _escenaRoot, "PROBAR GRATIS", "success", 576f, 334f, 60f, 22f, AlternarModoGratis);
            _txtBtnGratis = _btnGratis.GetComponentInChildren<Text>();

            // Capa de monedas/billetes
            var monedasGo = new GameObject("CapaMonedas", typeof(RectTransform));
            monedasGo.transform.SetParent(_safeRoot, false);
            _capaMonedas = monedasGo.GetComponent<RectTransform>();
            Junta3UI.Estirar(_capaMonedas);

            // Cerrar arriba a la derecha, siempre al frente
            _btnCerrar = CasinoUICommon.CrearBotonCerrar(_safeRoot, Cerrar);
        }

        private Image CrearSpriteTopLeft(string nombre, Transform padre, string rutaSprite, float x, float y, float w, float h)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x * Escala, -y * Escala);
            rt.sizeDelta = new Vector2(w * Escala, h * Escala);

            var img = go.GetComponent<Image>();
            var sp = CasinoUICommon.CargarOpcional(rutaSprite);
            img.sprite = sp;
            img.enabled = sp != null;
            img.raycastTarget = false;
            return img;
        }

        private Image CrearSpriteCentro(string nombre, Transform padre, Sprite sp, float cx, float cy, float w, float h)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx * Escala, -cy * Escala);
            rt.sizeDelta = new Vector2(w * Escala, h * Escala);

            var img = go.GetComponent<Image>();
            img.sprite = sp;
            img.enabled = sp != null;
            img.raycastTarget = false;
            return img;
        }

        private Text CrearTextoTopLeft(string nombre, Transform padre, string texto, float x, float y, float w, float h, int size, Color color)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(padre, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x * Escala, -y * Escala);
            rt.sizeDelta = new Vector2(w * Escala, h * Escala);

            var txt = go.GetComponent<Text>();
            txt.text = texto;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 14;
            txt.resizeTextMaxSize = size;
            UIFontHelper.ApplyCozyStyle(txt, size, color, addShadow: true);
            return txt;
        }

        private Button CrearBotonArcade(string nombre, Transform padre, Sprite spNormal, Sprite spHundido,
            float x, float y, float w, float h, string etiquetaSinSprite, out Image img, out BotonMultiToque mt)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button), typeof(BotonMultiToque));
            go.transform.SetParent(padre, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x * Escala, -y * Escala);
            rt.sizeDelta = new Vector2(w * Escala, h * Escala);

            img = go.GetComponent<Image>();
            img.sprite = spNormal;
            img.enabled = spNormal != null;
            img.raycastTarget = spNormal != null;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            if (spNormal == null)
            {
                var lbl = CrearTextoTopLeft("Lbl", rt, etiquetaSinSprite, 0f, 0f, w, h, 24, Color.white);
                lbl.raycastTarget = true;
                btn.targetGraphic = lbl;
            }

            mt = go.GetComponent<BotonMultiToque>();
            return btn;
        }

        private Button CrearBotonProyecto(string nombre, Transform padre, string texto, string estilo,
            float x, float y, float w, float h, UnityEngine.Events.UnityAction onClick)
        {
            float cx = (x + w * 0.5f - 320f) * Escala;
            float cy = (180f - (y + h * 0.5f)) * Escala;
            var btn = Junta3UI.Boton(nombre, padre, texto, estilo, new Vector2(cx, cy), new Vector2(w * Escala, h * Escala), onClick);
            var lbl = btn.GetComponentInChildren<Text>();
            if (lbl != null)
            {
                lbl.resizeTextForBestFit = true;
                lbl.resizeTextMinSize = 14;
                lbl.resizeTextMaxSize = 22;
            }
            return btn;
        }

        public void ActivarModoGratis(bool gratis = true)
        {
            if (_partidaEnCurso || _animandoAnillo) return;
            _modoGratis = gratis;
            RefrescarTablero();
            if (_txtMensaje != null)
                _txtMensaje.text = _modoGratis ? "Modo gratis activo (créditos de mentira)." : "Modo real activo.";
        }

        private void AlternarModoGratis()
        {
            ActivarModoGratis(!_modoGratis);
        }

        public void ApostarEquipo(int equipo)
        {
            if (_cerrando || _partidaEnCurso || _animandoAnillo || _celebrando) return;
            if (equipo < 0 || equipo >= PichangaLogica.CantidadEquipos) return;

            if (_creditos[equipo] >= PichangaLogica.MaxCreditosPorEquipo)
            {
                if (_txtMensaje != null) _txtMensaje.text = $"{PichangaLogica.Equipos[equipo]} ya tiene 4 créditos.";
                CasinoUICommon.TocarSonido(0.7f);
                return;
            }

            _creditos[equipo]++;
            CasinoUICommon.TocarSonido(1.0f + equipo * 0.04f);
            RefrescarTablero();
        }

        public void BorrarApuesta()
        {
            if (_partidaEnCurso || _animandoAnillo || _celebrando) return;
            Array.Clear(_creditos, 0, _creditos.Length);
            CasinoUICommon.TocarSonido(0.8f);
            RefrescarTablero();
        }

        public void RepetirApuesta()
        {
            if (_partidaEnCurso || _animandoAnillo || _celebrando || !_tieneUltimaApuesta) return;
            Array.Copy(_ultimaApuesta, _creditos, PichangaLogica.CantidadEquipos);
            CasinoUICommon.TocarSonido(1.05f);
            RefrescarTablero();
        }

        private void IniciarCargaLanzamiento()
        {
            if (_cerrando || _animandoAnillo || _celebrando) return;
            if (_fisica.EnJuego || !_fisica.EnSalida) return;

            if (!_partidaEnCurso)
            {
                if (!PichangaLogica.EsApuestaValida(_creditos, out string motivoApuesta))
                {
                    if (_txtMensaje != null) _txtMensaje.text = motivoApuesta;
                    CasinoUICommon.TocarSonido(0.6f);
                    return;
                }

                int apuesta = PichangaLogica.CalcularApuestaTotal(_creditos);
                if (!_modoGratis)
                {
                    int saldo = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
                    if (!CasinoLimites.Actual.PuedeApostar(apuesta, saldo, out string motivo))
                    {
                        if (_txtMensaje != null) _txtMensaje.text = motivo;
                        CasinoUICommon.TocarSonido(0.6f);
                        return;
                    }
                }
            }

            _cargandoLanzamiento = true;
            _cargaSegundos = 0f;
        }

        private void SoltarLanzamiento()
        {
            if (!_cargandoLanzamiento) return;
            _cargandoLanzamiento = false;
            EjecutarLanzamiento(_cargaSegundos);
        }

        /// <summary>Permite lanzar desde pruebas/QA con una carga exacta en segundos.</summary>
        public bool LanzarConCargaParaQa(float segundosCarga)
        {
            if (_cerrando || _animandoAnillo || _celebrando || !_fisica.EnSalida) return false;
            return EjecutarLanzamiento(segundosCarga);
        }

        private bool EjecutarLanzamiento(float segundosCarga)
        {
            if (!_partidaEnCurso)
            {
                if (!PichangaLogica.EsApuestaValida(_creditos, out string motivoApuesta))
                {
                    if (_txtMensaje != null) _txtMensaje.text = motivoApuesta;
                    return false;
                }

                int apuesta = PichangaLogica.CalcularApuestaTotal(_creditos);
                if (!_modoGratis)
                {
                    int saldo = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
                    if (!CasinoLimites.Actual.PuedeApostar(apuesta, saldo, out string motivo))
                    {
                        if (_txtMensaje != null) _txtMensaje.text = motivo;
                        return false;
                    }

                    if (EconomyManager.Instance == null || !EconomyManager.Instance.SpendCoins(apuesta))
                    {
                        if (_txtMensaje != null) _txtMensaje.text = "No alcanza la plata en caja.";
                        return false;
                    }

                    CasinoLimites.Actual.RegistrarApuesta(apuesta);
                    CasinoLimites.Actual.AportarPozoPichanga(apuesta);
                    _apuestaCobrada = true;
                }
                else
                {
                    _apuestaCobrada = false;
                }

                Array.Copy(_creditos, _ultimaApuesta, PichangaLogica.CantidadEquipos);
                _tieneUltimaApuesta = true;
                _partidaEnCurso = true;
                _esBolaAcumulado = false;
                _apuestaEnCurso = apuesta;
                _premioPendiente = 0;
                _premioAcreditado = true;
            }

            // Sortear resultado ANTES de lanzar (para que cerrar a mitad resuelva al tiro sin manipular)
            _kPendiente = _logica.SortearK();
            _hoyoRespaldo = _logica.SortearHoyo();

            _fisica.ReiniciarASalida(reiniciarPuntaje: false);
            _fisica.Lanzar(segundosCarga);
            _posEstela.Clear();
            CasinoUICommon.TocarSonido(1.1f);
            if (_txtMensaje != null)
                _txtMensaje.text = _esBolaAcumulado ? "¡Bola extra por el ACUMULADO!" : "¡Bolita en juego!";
            RefrescarTablero();
            return true;
        }

        private void Update()
        {
            if (_cerrando) return;

            if (!PauseMenuUI.IsPaused && !EscapeRouter.WasConsumedThisFrame && EscapeRouter.IsBackOrEscapePressedThisFrame())
            {
                EscapeRouter.ConsumeEscape();
                if (_panelPremios != null && _panelPremios.activeSelf) { CerrarPremios(); return; }
                Cerrar();
                return;
            }

            if (_btnEmpujar != null && _btnEmpujar.activeSelf != EntradaActual.EsPantalla)
                _btnEmpujar.SetActive(EntradaActual.EsPantalla);

            if (_panelPremios != null && _panelPremios.activeSelf) return;

            ProcesarEntrada();

            if (_cargandoLanzamiento)
                _cargaSegundos = Mathf.Min(PichangaFisica.CargaMaximaSegundos, _cargaSegundos + Time.unscaledDeltaTime);

            if (_fisica.EnJuego)
            {
                _fisica.Avanzar(Time.unscaledDeltaTime);
                ProcesarDestellosFisica();

                if (_fisica.Falta && _txtMensaje != null)
                    _txtMensaje.text = "¡FALTA! Se apagaron las paletas.";

                if (_fisica.EnSalida && !_fisica.Terminada)
                {
                    if (_txtMensaje != null) _txtMensaje.text = "Volvió a la salida. Tira otra vez gratis.";
                }
                else if (_fisica.Terminada && !_animandoAnillo)
                {
                    if (!_modoGratis)
                        CasinoLimites.Actual.RegistrarPuntajePichanga(_fisica.Puntaje);
                    AlCaerEnHoyo(_fisica.HoyoCapturado);
                }
            }

            ActualizarVisualFisica();
            ActualizarDestellos();
        }

        private void ProcesarEntrada()
        {
            bool izqTeclado = false, derTeclado = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                for (int t = 0; t < PichangaLogica.CantidadEquipos; t++)
                {
                    var key = Key.Digit1 + t;
                    if (kb[key].wasPressedThisFrame) ApostarEquipo(t);
                }
                izqTeclado = kb.leftArrowKey.isPressed || kb.aKey.isPressed;
                derTeclado = kb.rightArrowKey.isPressed || kb.dKey.isPressed;
                if (kb.upArrowKey.wasPressedThisFrame) _fisica.Empujar(0f);

                if (kb.spaceKey.wasPressedThisFrame) IniciarCargaLanzamiento();
                if (kb.spaceKey.wasReleasedThisFrame && !_lanzarConBoton) SoltarLanzamiento();
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.leftTrigger.isPressed || pad.leftShoulder.isPressed) izqTeclado = true;
                if (pad.rightTrigger.isPressed || pad.rightShoulder.isPressed) derTeclado = true;
                if (pad.dpad.left.wasPressedThisFrame) _equipoSeleccionadoMando = (_equipoSeleccionadoMando + 7) % 8;
                if (pad.dpad.right.wasPressedThisFrame) _equipoSeleccionadoMando = (_equipoSeleccionadoMando + 1) % 8;
                if (pad.dpad.up.wasPressedThisFrame) _fisica.Empujar(0f); // como la flecha arriba
                if (pad.buttonWest.wasPressedThisFrame) ApostarEquipo(_equipoSeleccionadoMando);
                if (pad.buttonSouth.wasPressedThisFrame) IniciarCargaLanzamiento();
                if (pad.buttonSouth.wasReleasedThisFrame && !_lanzarConBoton) SoltarLanzamiento();
                if (pad.buttonEast.wasPressedThisFrame) Cerrar();
            }
#else
            for (int t = 0; t < PichangaLogica.CantidadEquipos; t++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + t)) ApostarEquipo(t);
            }
            izqTeclado = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            derTeclado = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            if (Input.GetKeyDown(KeyCode.UpArrow)) _fisica.Empujar(0f);
            if (Input.GetKeyDown(KeyCode.Space)) IniciarCargaLanzamiento();
            if (Input.GetKeyUp(KeyCode.Space) && !_lanzarConBoton) SoltarLanzamiento();
#endif
            _fisica.PaletaIzquierdaPresionada = izqTeclado || _paletaIzqBoton;
            _fisica.PaletaDerechaPresionada = derTeclado || _paletaDerBoton;
        }

        private void ProcesarDestellosFisica()
        {
            if (_fisica.GolpesPendientes.Count == 0) return;
            for (int i = 0; i < _fisica.GolpesPendientes.Count; i++)
            {
                var g = _fisica.GolpesPendientes[i];
                CasinoUICommon.TocarSonido(g.EsRebote ? 1.35f : 1.15f);
                var img = CrearSpriteCentro("Destello", _mesaRoot, CasinoUICommon.CirculoSuave,
                    g.Pos.x, g.Pos.y, g.EsRebote ? 24f : 12f, g.EsRebote ? 24f : 12f);
                img.color = g.EsRebote ? new Color(1f, 0.85f, 0.2f, 0.9f) : new Color(0.8f, 0.95f, 1f, 0.85f);
                _destellos.Add((img, Time.unscaledTime + 0.14f));
            }
            _fisica.GolpesPendientes.Clear();
        }

        private void ActualizarDestellos()
        {
            float ahora = Time.unscaledTime;
            for (int i = _destellos.Count - 1; i >= 0; i--)
            {
                if (ahora >= _destellos[i].expira)
                {
                    if (_destellos[i].img != null) CasinoUICommon.Quitar(_destellos[i].img.gameObject);
                    _destellos.RemoveAt(i);
                }
            }
        }

        private void ActualizarVisualFisica()
        {
            if (_imgBola != null)
            {
                _imgBola.rectTransform.anchoredPosition = new Vector2(_fisica.PosBola.x * Escala, -_fisica.PosBola.y * Escala);
                _imgBola.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -_fisica.AnguloGiroBola * Mathf.Rad2Deg);

                if (_fisica.EnJuego)
                {
                    _posEstela.Enqueue(_fisica.PosBola);
                    while (_posEstela.Count > _estelaBola.Count) _posEstela.Dequeue();
                }
                else
                {
                    _posEstela.Clear();
                }

                int idx = 0;
                foreach (var p in _posEstela)
                {
                    if (idx < _estelaBola.Count && _estelaBola[idx] != null)
                    {
                        _estelaBola[idx].rectTransform.anchoredPosition = new Vector2(p.x * Escala, -p.y * Escala);
                        _estelaBola[idx].enabled = _imgBola.enabled;
                    }
                    idx++;
                }
                for (; idx < _estelaBola.Count; idx++)
                {
                    if (_estelaBola[idx] != null) _estelaBola[idx].enabled = false;
                }
            }

            for (int i = 0; i < _fisica.DatosMesa.Paletas.Count; i++)
            {
                var pal = _fisica.DatosMesa.Paletas[i];
                var img = pal.Lado > 0 ? _imgPaletaIzq : _imgPaletaDer;
                if (img == null) continue;
                float deg = pal.Lado > 0
                    ? -pal.AnguloActual * Mathf.Rad2Deg
                    : (180f - pal.AnguloActual * Mathf.Rad2Deg);
                img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, deg);
            }

            if (_imgResorte != null)
            {
                float compresion = _cargandoLanzamiento
                    ? Mathf.Lerp(1f, 0.35f, _cargaSegundos / PichangaFisica.CargaMaximaSegundos)
                    : 1f;
                _imgResorte.rectTransform.localScale = new Vector3(1f, compresion, 1f);
            }
        }

        private void AlCaerEnHoyo(int hoyoN)
        {
            int pozo = _modoGratis ? PichangaLogica.PozoInicial : CasinoLimites.Actual.PozoPichanga;
            var res = _logica.EvaluarBola(_creditos, hoyoN, _kPendiente, pozo, _esBolaAcumulado);
            _corrutinaAnillo = StartCoroutine(CorrutinaAnilloYResultado(res));
        }

        private IEnumerator CorrutinaAnilloYResultado(PichangaLogica.ResultadoBola res)
        {
            _animandoAnillo = true;
            _celebrando = true;

            // Corre 40 + k pasos cada vez más lento durante ~2.4 s
            int totalPasos = res.Pasos;
            float sumaPesos = 0f;
            for (int s = 1; s <= totalPasos; s++)
            {
                float t = s / (float)totalPasos;
                sumaPesos += 0.35f + t * t * 2.2f;
            }

            for (int s = 0; s <= totalPasos; s++)
            {
                int casilla = (res.CasillaInicial + s) % PichangaLogica.CantidadCasillas;
                IluminarAnillo(casilla, s == totalPasos);
                CasinoUICommon.TocarSonido(0.90f + 0.35f * (s / (float)totalPasos));
                if (s == totalPasos) break;

                float t = (s + 1) / (float)totalPasos;
                float espera = DuracionAnillo * ((0.35f + t * t * 2.2f) / sumaPesos);
                yield return new WaitForSecondsRealtime(espera);
            }

            _animandoAnillo = false;
            yield return ResolverResultadoEnPantalla(res);
        }

        private IEnumerator ResolverResultadoEnPantalla(PichangaLogica.ResultadoBola res)
        {
            if (res.DaBolaExtra)
            {
                if (res.SiguienteEsAcumulado)
                {
                    // ACUMULADO: pausa, luces doradas y bolita extra automática lista para lanzar
                    if (_txtMensaje != null) _txtMensaje.text = "¡ACUMULADO! Tira la bola extra por el pozo.";
                    for (int p = 0; p < 6; p++)
                    {
                        for (int i = 0; i < _lucesAnillo.Length; i++)
                            if (_lucesAnillo[i] != null)
                                _lucesAnillo[i].color = p % 2 == 0 ? new Color(1f, 0.88f, 0.25f, 1f) : new Color(1f, 0.88f, 0.25f, 0.2f);
                        yield return new WaitForSecondsRealtime(0.18f);
                    }
                    _esBolaAcumulado = true;
                }
                else
                {
                    if (_txtMensaje != null) _txtMensaje.text = "¡TIRA DE NUEVO! Otra bolita gratis.";
                    yield return new WaitForSecondsRealtime(0.5f);
                }

                _fisica.ReiniciarASalida(reiniciarPuntaje: false);
                _celebrando = false;
                RefrescarTablero();
                yield break;
            }

            // Resultado final de la jugada
            int premio = res.Premio;
            if (res.GanoAcumulado && !_modoGratis)
            {
                premio = CasinoLimites.Actual.CobrarPozoPichanga();
            }

            if (premio > 0 && !_modoGratis)
            {
                _premioPendiente = premio;
                _premioAcreditado = false;
                AcreditarPremioPendiente();
            }

            _partidaEnCurso = false;
            _esBolaAcumulado = false;
            _apuestaCobrada = false;

            if (premio <= 0)
            {
                if (_txtMensaje != null) _txtMensaje.text = PichangaLogica.ObtenerCasilla(res.CasillaFinal).Nombre;
            }
            else if (premio <= _apuestaEnCurso)
            {
                if (_txtMensaje != null) _txtMensaje.text = "Recuperas " + ChileanCurrency.Format(premio);
                if (_txtPremio != null) _txtPremio.text = ChileanCurrency.Format(premio);
            }
            else
            {
                if (_txtMensaje != null)
                    _txtMensaje.text = res.GanoAcumulado ? $"¡POZO ACUMULADO! {ChileanCurrency.Format(premio)}" : $"¡Ganaste {ChileanCurrency.Format(premio)}!";
                CasinoUICommon.TocarMoneda();
                StartCoroutine(ParpadearEquipoGanador(res.Equipo));
                StartCoroutine(LluviaBilletes(res.GanoAcumulado ? 24 : 12));
                if (_txtPremio != null)
                {
                    yield return Junta3UI.Animar(0.5f, t =>
                    {
                        if (_txtPremio != null)
                            _txtPremio.text = ChileanCurrency.Format(Mathf.RoundToInt(Mathf.Lerp(0f, premio, t)));
                    });
                }
            }

            _fisica.ReiniciarASalida(reiniciarPuntaje: true);
            _celebrando = false;
            RefrescarTablero();
        }

        private void IluminarAnillo(int activa, bool final)
        {
            for (int i = 0; i < _lucesAnillo.Length; i++)
            {
                if (_lucesAnillo[i] == null) continue;
                if (i == activa)
                    _lucesAnillo[i].color = final ? new Color(1f, 0.92f, 0.25f, 1f) : new Color(1f, 0.78f, 0.2f, 0.95f);
                else
                    _lucesAnillo[i].color = new Color(1f, 0.92f, 0.5f, 0.14f);
            }
        }

        private IEnumerator ParpadearEquipoGanador(int equipo)
        {
            if (equipo < 0 || equipo >= PichangaLogica.CantidadEquipos) yield break;
            for (int p = 0; p < 6; p++)
            {
                bool on = p % 2 == 0;
                for (int k = 0; k < _creditos[equipo]; k++)
                {
                    if (_fichas[equipo, k] != null)
                        _fichas[equipo, k].color = on ? Color.yellow : Color.white;
                }
                yield return new WaitForSecondsRealtime(0.14f);
            }
            RefrescarTablero();
        }

        private IEnumerator LluviaBilletes(int cantidad)
        {
            var monedas = new RectTransform[cantidad];
            var datos = new Vector3[cantidad];
            for (int i = 0; i < cantidad; i++)
            {
                var img = Junta3UI.Imagen("Moneda", _capaMonedas, CasinoUICommon.IconoMoneda, Color.white, new Vector2(0f, 700f), new Vector2(56f, 56f));
                img.preserveAspect = true;
                monedas[i] = img.rectTransform;
                datos[i] = new Vector3(UnityEngine.Random.Range(-620f, 620f), UnityEngine.Random.Range(0f, 0.5f), UnityEngine.Random.Range(550f, 920f));
            }
            for (float t = 0f; t < 1.6f; t += Time.unscaledDeltaTime)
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
                if (monedas[i] != null) CasinoUICommon.Quitar(monedas[i].gameObject);
        }

        private void RefrescarTablero()
        {
            int pozo = _modoGratis ? PichangaLogica.PozoInicial : CasinoLimites.Actual.PozoPichanga;
            int apuesta = PichangaLogica.CalcularApuestaTotal(_creditos);
            int saldo = _modoGratis ? 999999 : (EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0);

            if (_txtAcumulado != null) _txtAcumulado.text = ChileanCurrency.Format(pozo);
            if (_txtApuesta != null) _txtApuesta.text = ChileanCurrency.Format(apuesta);
            if (_txtCredito != null) _txtCredito.text = _modoGratis ? "GRATIS" : ChileanCurrency.Format(saldo);
            if (_txtBtnGratis != null) _txtBtnGratis.text = _modoGratis ? "MODO REAL" : "PROBAR GRATIS";

            for (int t = 0; t < PichangaLogica.CantidadEquipos; t++)
            {
                for (int k = 0; k < PichangaLogica.MaxCreditosPorEquipo; k++)
                {
                    var f = _fichas[t, k];
                    if (f == null || !f.enabled) continue;
                    f.color = k < _creditos[t] ? Color.white : new Color(1f, 1f, 1f, 0.16f);
                }
            }
        }

        public void AbrirPremios()
        {
            if (_partidaEnCurso || _animandoAnillo) return;
            if (_panelPremios != null)
            {
                _panelPremios.SetActive(true);
                _btnCerrar.transform.SetAsLastSibling();
                return;
            }

            _panelPremios = new GameObject("PanelPremios", typeof(RectTransform), typeof(Image));
            _panelPremios.transform.SetParent(_safeRoot, false);
            var bg = _panelPremios.GetComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.75f);
            bg.raycastTarget = true;
            Junta3UI.Estirar(bg.rectTransform);

            var caja = CasinoUICommon.CrearPanelCremaCasino("CajaPremios", _panelPremios.transform,
                new Vector2(1060f, 740f), new Vector2(1060f, 700f));
            Junta3UI.Texto("TituloPremios", caja.rectTransform, "SÚPER PICHANGA — PREMIOS", 36, UIDesignTheme.ColorTextDark, new Vector2(0f, 285f), new Vector2(960f, 54f));

            string reglas =
                "• Cada equipo tiene 2 casillas de 20 y paga 8 veces lo apostado en ese equipo.\n" +
                "• LA COPA (1 casilla): paga 2 veces tu apuesta total.\n" +
                "• TIRA DE NUEVO (1 casilla): otra bolita gratis con la misma apuesta.\n" +
                "• ACUMULADO (1 casilla): una bolita extra; si vuelve a caer en ACUMULADO ganas el pozo.\n" +
                "• AL PALO (1 casilla): sin premio.\n\n" +
                "Las 20 casillas salen exactamente parejo (5% cada una), sin importar el hoyo.";
            var txtReglas = Junta3UI.Texto("Reglas", caja.rectTransform, reglas, 24, UIDesignTheme.ColorTextDark, new Vector2(0f, 75f), new Vector2(940f, 300f));
            txtReglas.horizontalOverflow = HorizontalWrapMode.Wrap;

            int apuestaRef = Math.Max(PichangaLogica.MinApuestaTotal, PichangaLogica.CalcularApuestaTotal(_creditos));
            int pozoRef = CasinoLimites.Actual.PozoPichanga;
            int retornoPorMil = Mathf.RoundToInt((float)(PichangaLogica.RetornoTeorico(apuestaRef, pozoRef) * 1000.0));
            Junta3UI.Texto("Retorno", caja.rectTransform,
                $"De cada $1.000 apostados (apuesta {ChileanCurrency.Format(apuestaRef)}, pozo {ChileanCurrency.Format(pozoRef)}) la máquina devuelve cerca de ${retornoPorMil}.",
                22, UIDesignTheme.ColorWoodBase, new Vector2(0f, -155f), new Vector2(940f, 64f)).horizontalOverflow = HorizontalWrapMode.Wrap;

            Junta3UI.Texto("AvisoPlata", caja.rectTransform, "Es solo plata del juego.", 24, UIDesignTheme.ColorDanger, new Vector2(0f, -220f), new Vector2(940f, 44f));

            Junta3UI.Boton("CerrarPremios", caja.rectTransform, "VOLVER", "secondary", new Vector2(0f, -295f), new Vector2(220f, 58f), CerrarPremios);
            _btnCerrar.transform.SetAsLastSibling();
        }

        public void CerrarPremios()
        {
            if (_panelPremios != null) _panelPremios.SetActive(false);
        }

        public void AcreditarPremioPendiente()
        {
            if (_premioAcreditado) return;
            _premioAcreditado = true;
            if (_premioPendiente > 0 && !_modoGratis)
                CasinoUICommon.PagarPremioSinDuplicar(_premioPendiente);
            _premioPendiente = 0;
        }

        /// <summary>Si se cierra con una bolita en juego o anillo corriendo, resuelve de inmediato con el resultado ya sorteado.</summary>
        private void ResolverAlCerrarSiPendiente()
        {
            if (!_partidaEnCurso)
            {
                AcreditarPremioPendiente();
                return;
            }

            if (!_apuestaCobrada || _modoGratis)
            {
                _partidaEnCurso = false;
                AcreditarPremioPendiente();
                return;
            }

            // Si aún estaba en mesa, usamos el hoyo ya sorteado al lanzar y _kPendiente
            int hoyo = _fisica.Terminada ? _fisica.HoyoCapturado : _hoyoRespaldo;
            int pozo = CasinoLimites.Actual.PozoPichanga;
            var res = _logica.EvaluarBola(_creditos, hoyo, _kPendiente, pozo, _esBolaAcumulado);

            int seguridad = 0;
            while (res.DaBolaExtra && seguridad++ < 20)
            {
                res = _logica.EvaluarBola(_creditos, _logica.SortearHoyo(), _logica.SortearK(), pozo, res.SiguienteEsAcumulado);
            }

            int premio = res.Premio;
            if (res.GanoAcumulado)
                premio = CasinoLimites.Actual.CobrarPozoPichanga();

            if (premio > 0)
            {
                _premioPendiente = premio;
                _premioAcreditado = false;
                AcreditarPremioPendiente();
            }

            _partidaEnCurso = false;
            _esBolaAcumulado = false;
            _apuestaCobrada = false;
        }

        public void Cerrar()
        {
            if (_cerrando || Activa != this) return;
            _cerrando = true;
            Activa = null;
            EscapeRouter.Unregister(this);

            if (_corrutinaAnillo != null) StopCoroutine(_corrutinaAnillo);
            _mtPaletaIzq?.Limpiar();
            _mtLanzar?.Limpiar();
            _mtPaletaDer?.Limpiar();

            ResolverAlCerrarSiPendiente();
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
            ResolverAlCerrarSiPendiente();
        }

        private void OnDestroy()
        {
            ResolverAlCerrarSiPendiente();
            EscapeRouter.Unregister(this);
            if (Activa == this) Activa = null;
        }
    }
}
