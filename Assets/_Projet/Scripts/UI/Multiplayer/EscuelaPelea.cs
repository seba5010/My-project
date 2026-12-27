using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Escuela de Pelea de Chef VS Chef: 10 lecciones paso a paso con el chef del jugador,
    /// demostración en cámara lenta, secuencias según el control activo y 15 s libres al final.
    /// </summary>
    public sealed class EscuelaPelea : MonoBehaviour
    {
        private static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
        private static readonly Color Dorado = new Color(1f, 0.83f, 0.42f);
        private static readonly Color Tinta = new Color(0.24f, 0.13f, 0.07f);
        private static readonly Color VerdeBien = new Color(0.30f, 0.88f, 0.36f);

        public static EscuelaPelea Activa { get; private set; }
        public static bool Abierta => Activa != null;
        public static bool PreguntaAbierta => _preguntaActual != null;

        /// <summary>Lo activa -qaEscuela para que el chef complete las lecciones solo.</summary>
        internal static bool GuionAutomatico;

        private static GameObject _preguntaActual;

        private Action _alTerminar;
        private float _tiempoAntes;
        private EscuelaPeleaLogica _logica;
        private ArenaPelea _arena;
        private RectTransform _raiz, _mundo, _hud, _filaBotones;
        private Junta3UI.Luchador _yo, _otro;
        private Junta3UI.Anuncio _anuncio;
        private ControlesPelea _controles;
        private Text _numLeccion, _tituloLeccion, _fraseLeccion, _avisoError, _avisoSalir;
        private Image _marcaIzq, _marcaDer;
        private Image _rellenoMarcaIzq, _rellenoMarcaDer;
        private GameObject _vistoMarcaIzq, _vistoMarcaDer;
        private RectTransform _flechaMarcaIzq, _flechaMarcaDer;
        private static Sprite _aroBordeSprite, _aroRellenoSprite;
        private readonly List<Image> _fondosBotones = new List<Image>();
        private TipoEntrada _entradaDibujada = (TipoEntrada)(-1);
        private int _leccionDibujada = -1;

        private float _salirHasta = -9f;
        private float _sinAvanzar;
        private bool _saltandoLeccion;
        private bool _enDemo;
        private bool _enCierre;
        private bool _avisoGolpeDefensa;
        private int _mejorCombo;
        private string _rivalId = "conny";
        private string _yoId = "camilo";
        private MusicaVs _musica;
        private bool _musicaCallada;

        public int LeccionNumero => _logica != null ? _logica.Indice + 1 : 0;
        public bool EnCierre => _enCierre;

        // ---------- Pregunta inicial (una sola vez por partida) ----------

        public static bool DebePreguntar()
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null || save.escuelaPeleaPreguntada) return false;
            var red = MultiplayerManager.Instance;
            if (red != null && (red.IsConnected || red.Role != NetworkRole.None)) return false;
            return true;
        }

        public static void PreguntarSiHaceFalta(Action alSeguir)
        {
            if (!DebePreguntar())
            {
                alSeguir?.Invoke();
                return;
            }
            if (_preguntaActual != null) return;

            var save = SaveManager.Instance.CurrentSave;
            save.escuelaPeleaPreguntada = true;
            SaveManager.Instance.RequestSaveSoon("EscuelaPeleaPreguntada");
            if (!save.hasStartedGame) SaveManager.Instance.MarkDirty();

            var go = new GameObject("EscuelaPregunta_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _preguntaActual = go;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var escala = go.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920f, 1080f);
            escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var raiz = (RectTransform)go.transform;
            var velo = Junta3UI.Imagen("Velo", raiz, null, new Color(0.05f, 0.02f, 0.02f, 0.78f), Vector2.zero, Vector2.zero);
            velo.raycastTarget = true;
            Junta3UI.Estirar(velo.rectTransform);

            var panel = Junta3UI.Imagen("Panel", raiz, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(880f, 460f));
            if (panel.sprite != null) panel.type = Image.Type.Sliced;

            var tit = Junta3UI.Texto("Titulo", panel.rectTransform, "¿ERES NUEVO EN LA PELEA?", 44, Dorado, new Vector2(0f, 132f), new Vector2(800f, 70f));
            Junta3UI.Contorno(tit, 3f);

            var pergamino = Junta3UI.Imagen("Caja", panel.rectTransform, Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice"), Color.white, new Vector2(0f, 18f), new Vector2(760f, 138f));
            if (pergamino.sprite != null) pergamino.type = Image.Type.Sliced;
            var desc = Junta3UI.Texto("Texto", pergamino.rectTransform, "Te enseño a moverte, pegar, defenderte y armar combos. Son 2 minutos.", 28, Tinta, Vector2.zero, new Vector2(700f, 110f));
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;

            void CerrarPregunta()
            {
                if (_preguntaActual == null) return;
                EscapeRouter.Unregister(go);
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
                _preguntaActual = null;
            }

            void ElegirNo()
            {
                CerrarPregunta();
                alSeguir?.Invoke();
            }

            var btnSi = Junta3UI.Boton("EscuelaSi", panel.rectTransform, "SÍ, ENSÉÑAME", "success", new Vector2(-190f, -135f), new Vector2(330f, 84f), () =>
            {
                CerrarPregunta();
                Abrir(alSeguir);
            });
            Junta3UI.Boton("EscuelaNo", panel.rectTransform, "NO, YA SÉ", "secondary", new Vector2(190f, -135f), new Vector2(330f, 84f), ElegirNo);

            go.AddComponent<PreguntaEscape>().AlEscape = ElegirNo;
            EscapeRouter.Register(go, ElegirNo);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(btnSi.gameObject);
        }

        private sealed class PreguntaEscape : MonoBehaviour
        {
            public Action AlEscape;
            private void Update()
            {
                if (!PauseMenuUI.IsPaused && !EscapeRouter.WasConsumedThisFrame && EscapeRouter.IsBackOrEscapePressedThisFrame())
                {
                    EscapeRouter.ConsumeEscape();
                    AlEscape?.Invoke();
                }
            }
        }

        // ---------- Apertura de la Escuela ----------

        public static EscuelaPelea Abrir(Action alTerminar = null)
        {
            if (Activa != null) return Activa;
            var go = new GameObject("EscuelaPelea_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var escala = go.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920f, 1080f);
            escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var escuela = go.AddComponent<EscuelaPelea>();
            Activa = escuela;
            escuela._alTerminar = alTerminar;
            escuela.Iniciar();
            return escuela;
        }

        private void Iniciar()
        {
            _raiz = (RectTransform)transform;
            _tiempoAntes = Time.timeScale;
            Time.timeScale = 0f;
            _logica = new EscuelaPeleaLogica();
            CallarMusica(true);
            _musica = gameObject.AddComponent<MusicaVs>();
            _musica.Escuela();

            var pareja = PeleaDemo.Pareja();
            _yoId = pareja.Yo;
            _rivalId = pareja.Otro;
            int semilla = UnityEngine.Random.Range(1, int.MaxValue);
            _arena = new ArenaPelea(this, semilla, _yoId, _rivalId);

            var fondo = Junta3UI.Imagen("Fondo", _raiz, null, new Color(0.10f, 0.05f, 0.03f), Vector2.zero, Vector2.zero);
            fondo.raycastTarget = true;
            Junta3UI.Estirar(fondo.rectTransform);
            _mundo = Junta3UI.Vacio("Mundo", _raiz);
            _arena.Escenario(_mundo);
            _arena.CrearPantalla(_raiz);

            var sombraYo = Junta3UI.Sombra(_mundo);
            var sombraOtro = Junta3UI.Sombra(_mundo);
            _otro = Junta3UI.CrearLuchador(_mundo, _rivalId, CharacterOutfit.ChefBlack, 1, sombraOtro);
            _yo = Junta3UI.CrearLuchador(_mundo, _yoId, CharacterOutfit.ChefBlack, -1, sombraYo);
            _yo.Dibujo.Transformado = _otro.Dibujo.Transformado = true;

            _marcaIzq = CrearMarcaPiso("MarcaIzquierda", EscuelaPeleaLogica.XMarcaIzquierda, out _rellenoMarcaIzq, out _vistoMarcaIzq, out _flechaMarcaIzq);
            _marcaDer = CrearMarcaPiso("MarcaDerecha", EscuelaPeleaLogica.XMarcaDerecha, out _rellenoMarcaDer, out _vistoMarcaDer, out _flechaMarcaDer);

            _hud = Junta3UI.Vacio("HudEscuela", _raiz);
            _yo.Combo = Junta3UI.CrearCombo(_hud, -1);
            _otro.Combo = Junta3UI.CrearCombo(_hud, 1);
            _anuncio = Junta3UI.CrearAnuncio(_hud);
            _controles = new ControlesPelea(_hud);

            CrearCartelLeccion();
            var saltar = Junta3UI.Boton("EscuelaSaltar", _hud, "SALTAR LECCIÓN", "primary", new Vector2(-780f, 465f), new Vector2(250f, 62f), () => _saltandoLeccion = true);
            saltar.GetComponentInChildren<Text>().fontSize = 20;
            var salir = Junta3UI.Boton("EscuelaSalir", _hud, "SALIR", "danger", new Vector2(635f, 465f), new Vector2(200f, 62f), PedirSalida);
            salir.GetComponentInChildren<Text>().fontSize = 22;

            _avisoSalir = Junta3UI.Texto("AvisoSalir", _hud, "", 26, Dorado, new Vector2(0f, -350f), new Vector2(900f, 50f));
            Junta3UI.Contorno(_avisoSalir, 3f);

            EscapeRouter.Register(this, PedirSalida);
            StartCoroutine(BucleEscuela());
        }

        private static void AsegurarSpritesAro()
        {
            if (_aroBordeSprite != null && _aroRellenoSprite != null) return;
            const int w = 260, h = 84, grosor = 8;
            var texBorde = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var texRelleno = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texBorde.filterMode = FilterMode.Bilinear;
            texRelleno.filterMode = FilterMode.Bilinear;
            float rx = (w - 4) * 0.5f, ry = (h - 4) * 0.5f;
            float rxIn = rx - grosor, ryIn = ry - grosor;
            float cx = (w - 1) * 0.5f, cy = (h - 1) * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float dOut = Mathf.Sqrt((dx * dx) / (rx * rx) + (dy * dy) / (ry * ry));
                    float dIn = Mathf.Sqrt((dx * dx) / (rxIn * rxIn) + (dy * dy) / (ryIn * ryIn));
                    float aOut = Mathf.Clamp01((1f - dOut) * 28f);
                    float aIn = Mathf.Clamp01((1f - dIn) * 28f);
                    texBorde.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(aOut - aIn)));
                    texRelleno.SetPixel(x, y, new Color(1f, 1f, 1f, aIn));
                }
            }
            texBorde.Apply();
            texRelleno.Apply();
            _aroBordeSprite = Sprite.Create(texBorde, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            _aroRellenoSprite = Sprite.Create(texRelleno, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            _aroBordeSprite.hideFlags = HideFlags.DontSave;
            _aroRellenoSprite.hideFlags = HideFlags.DontSave;
        }

        private Image CrearMarcaPiso(string nombre, float xArena, out Image relleno, out GameObject visto, out RectTransform flecha)
        {
            AsegurarSpritesAro();
            var img = Junta3UI.Imagen(nombre, _mundo, _aroBordeSprite, new Color(1f, 0.88f, 0.12f, 1f),
                new Vector2(xArena * Junta3UI.Px, Junta3UI.Suelo), new Vector2(260f, 84f));
            relleno = Junta3UI.Imagen("Relleno", img.rectTransform, _aroRellenoSprite, new Color(1f, 0.92f, 0.25f, 0.35f),
                Vector2.zero, new Vector2(260f, 84f));
            relleno.raycastTarget = false;

            var vistoTxt = Junta3UI.Texto("Visto", img.rectTransform, "✓", 58, VerdeBien, Vector2.zero, new Vector2(80f, 80f));
            Junta3UI.Contorno(vistoTxt, 3f);
            visto = vistoTxt.gameObject;
            visto.SetActive(false);

            var spFlecha = VsPiezas.Una("flecha");
            if (spFlecha != null)
            {
                var arrowImg = Junta3UI.Imagen("FlechaMarca", img.rectTransform, spFlecha, new Color(1f, 0.92f, 0.22f, 1f),
                    new Vector2(0f, 145f), new Vector2(180f, 180f));
                arrowImg.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f);
                var outline = arrowImg.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.98f);
                outline.effectDistance = new Vector2(4f, -4f);
                flecha = arrowImg.rectTransform;
            }
            else
            {
                var arrowTxt = Junta3UI.Texto("FlechaMarca", img.rectTransform, "▼", 120, Dorado, new Vector2(0f, 145f), new Vector2(180f, 180f));
                Junta3UI.Contorno(arrowTxt, 5f);
                flecha = arrowTxt.rectTransform;
            }

            img.gameObject.SetActive(false);
            return img;
        }

        private void CrearCartelLeccion()
        {
            var marco = Junta3UI.Placa("CartelLeccion", _hud, new Color(0.14f, 0.08f, 0.05f, 0.90f), new Vector2(0f, 398f), new Vector2(1020f, 238f));
            _numLeccion = Junta3UI.Texto("Numero", marco.rectTransform, "1 de 10", 24, Dorado, new Vector2(-380f, 86f), new Vector2(180f, 36f));
            _tituloLeccion = Junta3UI.Texto("Titulo", marco.rectTransform, "", 38, Color.white, new Vector2(60f, 86f), new Vector2(720f, 46f));
            Junta3UI.Contorno(_tituloLeccion, 3f);
            _fraseLeccion = Junta3UI.Texto("Frase", marco.rectTransform, "", 30, Crema, new Vector2(0f, 34f), new Vector2(960f, 54f));
            _fraseLeccion.resizeTextForBestFit = true;
            _fraseLeccion.resizeTextMinSize = 22;
            _fraseLeccion.resizeTextMaxSize = 30;

            _filaBotones = Junta3UI.Vacio("SecuenciaBotones", marco.rectTransform);
            _filaBotones.anchorMin = _filaBotones.anchorMax = new Vector2(0.5f, 0.5f);
            _filaBotones.anchoredPosition = new Vector2(0f, -38f);
            _filaBotones.sizeDelta = new Vector2(960f, 96f);

            _avisoError = Junta3UI.Texto("ConsejoError", marco.rectTransform, "", 24, new Color(1f, 0.55f, 0.35f), new Vector2(0f, -98f), new Vector2(920f, 36f));
            Junta3UI.Contorno(_avisoError, 2f);
        }

        // ---------- Bucle principal ----------

        private IEnumerator BucleEscuela()
        {
            while (true)
            {
                _enCierre = false;
                _logica.Reiniciar();
                while (!_logica.Completada)
                {
                    yield return CorrerLeccion(_logica.LeccionActual);
                    if (_logica.LeccionCumplida)
                    {
                        Junta3UI.Efecto("choque", 0.7f);
                        StartCoroutine(Junta3UI.Destellar(_raiz));
                        StartCoroutine(Junta3UI.Anunciar(_anuncio, "¡BIEN!", 0.75f));
                        yield return new WaitForSecondsRealtime(0.8f);
                    }
                    _saltandoLeccion = false;
                    _logica.AvanzarLeccion();
                }
                bool repetir = false;
                yield return CorrerCierre(r => repetir = r);
                if (!repetir) break;
            }
            Cerrar(true);
        }

        private IEnumerator CorrerLeccion(LeccionEscuela leccion)
        {
            ColocarParaLeccion(leccion);
            ActualizarCartel(true);
            _marcaIzq.gameObject.SetActive(leccion == LeccionEscuela.Moverse);
            _marcaDer.gameObject.SetActive(leccion == LeccionEscuela.Moverse);

            if (EscuelaPeleaLogica.EsLeccionDeAtaque(leccion) && !GuionAutomatico)
                yield return Demostracion(leccion);

            _sinAvanzar = 0f;
            _avisoGolpeDefensa = false;
            float sobra = 0f, congelado = 0f, sacudida = 0f;
            float relojDefensa = 0.8f;
            bool avisoDefensaDado = false;
            float guionTimer = 0f;
            int pasoAntes = -1, progAntes = -1;

            while (!_logica.LeccionCumplida && !_saltandoLeccion)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (PauseMenuUI.IsPaused) { yield return null; continue; }

                _sinAvanzar += dt;
                if (_sinAvanzar >= 12f && EscuelaPeleaLogica.EsLeccionDeAtaque(leccion) && !GuionAutomatico)
                {
                    _sinAvanzar = 0f;
                    yield return Demostracion(leccion);
                    ColocarParaLeccion(leccion);
                }

                var control = _controles.Leer();
                if (GuionAutomatico)
                {
                    guionTimer += dt;
                    control = ControlDeGuion(leccion, guionTimer);
                }

                if (congelado > 0f) congelado -= dt;
                else
                {
                    sobra += dt;
                    while (sobra >= Junta3UI.PasoFijo)
                    {
                        sobra -= Junta3UI.PasoFijo;
                        var antes = InstantaneaPeleador.Tomar(_yo.Reglas);
                        _yo.Reglas.Avanzar(Junta3UI.PasoFijo, control, _otro.Reglas.X);
                        _controles.Tomar();
                        control.Saltar = control.Puno = control.Patada = control.Carrera = false;

                        ControlPelea cRival = DecidirRivalPractica(leccion, Junta3UI.PasoFijo, ref relojDefensa, ref avisoDefensaDado);
                        _otro.Reglas.Avanzar(Junta3UI.PasoFijo, cRival, _yo.Reglas.X);
                        if (leccion == LeccionEscuela.Defensa && _avisoGolpeDefensa && !avisoDefensaDado && _otro.Reglas.Estado != EstadoPelea.Puno)
                            _avisoGolpeDefensa = false;

                        bool conectoMio = false;
                        if (_yo.Reglas.Conecta(_otro.Reglas, out var mio))
                        {
                            conectoMio = true;
                            var resOtro = _otro.Reglas.Recibir(mio, _yo.Reglas.Mira);
                            _arena.Impacto(_mundo, _yo, _otro, mio, resOtro, ref congelado, ref sacudida);
                        }

                        ResultadoGolpe resMio = ResultadoGolpe.Nada;
                        if (_otro.Reglas.Conecta(_yo.Reglas, out var suyo))
                        {
                            resMio = _yo.Reglas.Recibir(suyo, _otro.Reglas.Mira);
                            _arena.Impacto(_mundo, _otro, _yo, suyo, resMio, ref congelado, ref sacudida);
                        }

                        // El jugador nunca pierde y el rival rellena su vida.
                        _yo.Reglas.Vida = Peleador.VidaMaxima;
                        _yo.Reglas.Guardia = Peleador.GuardiaMaxima;
                        if (_otro.Reglas.Estado == EstadoPelea.Guardia) _otro.Reglas.Vida = Peleador.VidaMaxima;
                        else _otro.Reglas.Vida = Math.Max(20, _otro.Reglas.Vida);

                        RecolocarSiBorde();

                        var ahora = InstantaneaPeleador.Tomar(_yo.Reglas);
                        float dist = Math.Abs(_yo.Reglas.X - _otro.Reglas.X);
                        _logica.Observar(antes, ahora, conectoMio, _otro.Reglas.EnElAire, control, dist, resMio);
                    }
                }

                if (_logica.Progreso != progAntes || _logica.PasoCombo != pasoAntes)
                {
                    if (_logica.Progreso > progAntes || _logica.PasoCombo > pasoAntes) _sinAvanzar = 0f;
                    progAntes = _logica.Progreso;
                    pasoAntes = _logica.PasoCombo;
                }

                ActualizarMarcasPiso();
                ActualizarCartel(false);
                _arena.Pintar(_mundo, _yo, dt);
                _arena.Pintar(_mundo, _otro, dt);
                _arena.PintarAmbiente(_yo, dt, 10f);
                sacudida = Mathf.Max(0f, sacudida - dt * 2.6f);
                Junta3UI.Encuadrar(_mundo, _yo, _otro, sacudida);
                yield return null;
            }
            _controles.ResaltarTactil("", 0f);
        }

        private IEnumerator Demostracion(LeccionEscuela leccion)
        {
            _enDemo = true;
            ColocarParaLeccion(leccion);
            _avisoError.text = "Mira la demostración…";
            float sobra = 0f, congelado = 0f, sacudida = 0f, tDemo = 0f;
            float duracionDemo = EscuelaPeleaLogica.DuracionDemo(leccion);
            int pasoDemo = 0;
            ControlPelea pendiente = default;

            while (tDemo < duracionDemo && !_saltandoLeccion)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f) * 0.6f; // cámara lenta 0.6x
                tDemo += dt;

                if (congelado > 0f) congelado -= dt;
                else
                {
                    EscuelaPeleaLogica.SiguientePasoDemo(leccion, tDemo, _yo.Reglas, ref pasoDemo, ref pendiente);
                    sobra += dt;
                    while (sobra >= Junta3UI.PasoFijo)
                    {
                        sobra -= Junta3UI.PasoFijo;
                        _yo.Reglas.Avanzar(Junta3UI.PasoFijo, pendiente, _otro.Reglas.X);
                        pendiente = default;
                        _otro.Reglas.Avanzar(Junta3UI.PasoFijo, default, _yo.Reglas.X);
                        if (_yo.Reglas.Conecta(_otro.Reglas, out var g))
                        {
                            var r = _otro.Reglas.Recibir(g, _yo.Reglas.Mira);
                            _arena.Impacto(_mundo, _yo, _otro, g, r, ref congelado, ref sacudida);
                        }
                    }
                }

                PintarBotonesDemo(pasoDemo);
                _arena.Pintar(_mundo, _yo, dt);
                _arena.Pintar(_mundo, _otro, dt);
                _arena.PintarAmbiente(_yo, dt, 10f);
                sacudida = Mathf.Max(0f, sacudida - dt * 2.6f);
                Junta3UI.Encuadrar(_mundo, _yo, _otro, sacudida);
                yield return null;
            }

            _enDemo = false;
            ColocarParaLeccion(leccion);
            _avisoError.text = "";
        }

        private IEnumerator CorrerCierre(Action<bool> elegirRepetir)
        {
            _enCierre = true;
            _marcaIzq.gameObject.SetActive(false);
            _marcaDer.gameObject.SetActive(false);
            _mejorCombo = 0;
            ColocarParaLeccion(LeccionEscuela.Puno);
            _numLeccion.text = "PRÁCTICA";
            _tituloLeccion.text = "¡YA SABES PELEAR!";
            _fraseLeccion.text = "Ahora suéltate (15 s libres)";
            _avisoError.text = "Mejor combo: 0 golpes";
            for (int i = 0; i < _fondosBotones.Count; i++) _fondosBotones[i].gameObject.SetActive(false);

            var ia = new RivalPelea(2026);
            float quedan = 15f, sobra = 0f, congelado = 0f, sacudida = 0f;
            while (quedan > 0f)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (PauseMenuUI.IsPaused) { yield return null; continue; }
                quedan = Mathf.Max(0f, quedan - dt);
                _fraseLeccion.text = $"Ahora suéltate · {Mathf.CeilToInt(quedan)} s";

                var control = _controles.Leer();
                if (congelado > 0f) congelado -= dt;
                else
                {
                    sobra += dt;
                    while (sobra >= Junta3UI.PasoFijo)
                    {
                        sobra -= Junta3UI.PasoFijo;
                        _yo.Reglas.Avanzar(Junta3UI.PasoFijo, control, _otro.Reglas.X);
                        _controles.Tomar();
                        control.Saltar = control.Puno = control.Patada = control.Carrera = false;

                        // Rival a media velocidad (0.5x).
                        var cRival = ia.Decidir(Junta3UI.PasoFijo * 0.5f, _otro.Reglas, _yo.Reglas);
                        _otro.Reglas.Avanzar(Junta3UI.PasoFijo * 0.5f, cRival, _yo.Reglas.X);

                        if (_yo.Reglas.Conecta(_otro.Reglas, out var mio))
                        {
                            var r = _otro.Reglas.Recibir(mio, _yo.Reglas.Mira);
                            _arena.Impacto(_mundo, _yo, _otro, mio, r, ref congelado, ref sacudida);
                            if (_yo.Reglas.Combo > _mejorCombo)
                            {
                                _mejorCombo = _yo.Reglas.Combo;
                                _avisoError.text = $"Mejor combo: {_mejorCombo} golpes";
                            }
                        }
                        if (_otro.Reglas.Conecta(_yo.Reglas, out var suyo))
                        {
                            var r = _yo.Reglas.Recibir(suyo, _otro.Reglas.Mira);
                            _arena.Impacto(_mundo, _otro, _yo, suyo, r, ref congelado, ref sacudida);
                        }
                        _yo.Reglas.Vida = Peleador.VidaMaxima;
                        _otro.Reglas.Vida = Peleador.VidaMaxima;
                        RecolocarSiBorde();
                    }
                }
                _arena.Pintar(_mundo, _yo, dt);
                _arena.Pintar(_mundo, _otro, dt);
                _arena.PintarAmbiente(_yo, dt, 10f);
                sacudida = Mathf.Max(0f, sacudida - dt * 2.6f);
                Junta3UI.Encuadrar(_mundo, _yo, _otro, sacudida);
                yield return null;
            }

            bool? eleccion = null;
            var velo = Junta3UI.Imagen("Cierre", _hud, null, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, Vector2.zero);
            velo.raycastTarget = true;
            Junta3UI.Estirar(velo.rectTransform);
            var cartel = Junta3UI.Imagen("CartelCierre", velo.rectTransform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(820f, 420f));
            if (cartel.sprite != null) cartel.type = Image.Type.Sliced;
            Junta3UI.Contorno(Junta3UI.Texto("Titulo", cartel.rectTransform, "¡YA SABES PELEAR!", 52, Dorado, new Vector2(0f, 122f), new Vector2(740f, 70f)), 4f);
            Junta3UI.Texto("Sub", cartel.rectTransform, $"Mejor combo: {_mejorCombo} golpes", 34, Crema, new Vector2(0f, 20f), new Vector2(700f, 54f));
            var btnListo = Junta3UI.Boton("EscuelaListo", cartel.rectTransform, "LISTO", "success", new Vector2(-170f, -110f), new Vector2(280f, 84f), () => eleccion = false);
            Junta3UI.Boton("EscuelaRepetir", cartel.rectTransform, "REPETIR", "primary", new Vector2(170f, -110f), new Vector2(280f, 84f), () => eleccion = true);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(btnListo.gameObject);

            while (!eleccion.HasValue) yield return null;
            Destroy(velo.gameObject);
            elegirRepetir(eleccion.Value);
        }

        // ---------- Apoyo de escena, rival y botones ----------

        private void ColocarParaLeccion(LeccionEscuela l)
        {
            _yo.Reglas = new Peleador { X = l == LeccionEscuela.Moverse ? 0f : -1.1f, Mira = 1 };
            _otro.Reglas = new Peleador { X = l == LeccionEscuela.Moverse ? 5.2f : 1.0f, Mira = -1 };
            _yo.Dibujo.Rect.anchoredPosition = new Vector2(_yo.Reglas.X * Junta3UI.Px, Junta3UI.CentroEnPiso);
            _otro.Dibujo.Rect.anchoredPosition = new Vector2(_otro.Reglas.X * Junta3UI.Px, Junta3UI.CentroEnPiso);
            Junta3UI.Pisar(_yo);
            Junta3UI.Pisar(_otro);
        }

        private ControlPelea DecidirRivalPractica(LeccionEscuela l, float dt, ref float relojDefensa, ref bool avisoDado)
        {
            ControlPelea c = default;
            float dx = _yo.Reglas.X - _otro.Reglas.X;
            float dist = Mathf.Abs(dx);
            int hacia = dx >= 0f ? 1 : -1;

            if (l == LeccionEscuela.Moverse) return c;
            if (l == LeccionEscuela.Defensa)
            {
                if (dist > 2.1f) { c.Mover = hacia; return c; }
                relojDefensa -= dt;
                if (relojDefensa <= 0.45f && !avisoDado)
                {
                    avisoDado = true;
                    _avisoGolpeDefensa = true;
                }
                if (relojDefensa <= 0f)
                {
                    c.Puno = true;
                    relojDefensa = 1.6f;
                    avisoDado = false;
                }
                return c;
            }

            // En ataque, el rival gira y se para siempre a distancia útil (~2.0).
            if (!_otro.Reglas.EnElAire && _otro.Reglas.Estado != EstadoPelea.Golpeado && _otro.Reglas.Estado != EstadoPelea.Caido)
            {
                if (dist > 2.15f) c.Mover = hacia;
                else if (dist < 1.85f) c.Mover = -hacia;
            }
            return c;
        }

        private void RecolocarSiBorde()
        {
            if (Mathf.Abs(_yo.Reglas.X) > Peleador.Borde - 0.6f && Mathf.Abs(_yo.Reglas.X - _otro.Reglas.X) < 2.3f)
            {
                float dir = -Mathf.Sign(_yo.Reglas.X);
                _yo.Reglas.X += dir * 0.08f;
                _otro.Reglas.X += dir * 0.08f;
            }
        }

        private void ActualizarMarcasPiso()
        {
            if (_logica.LeccionActual != LeccionEscuela.Moverse) return;
            float t = Time.unscaledTime;
            float pulsoRelleno = 0.22f + 0.30f * (0.5f + 0.5f * Mathf.Sin(t * 6f));
            float rebote = Mathf.Abs(Mathf.Sin(t * 5.5f)) * 28f;

            _marcaIzq.color = _logica.MarcaIzquierda ? VerdeBien : new Color(1f, 0.88f, 0.12f, 1f);
            _marcaDer.color = _logica.MarcaDerecha ? VerdeBien : new Color(1f, 0.88f, 0.12f, 1f);
            if (_rellenoMarcaIzq != null)
                _rellenoMarcaIzq.color = _logica.MarcaIzquierda ? new Color(0.24f, 0.88f, 0.34f, 0.32f) : new Color(1f, 0.92f, 0.25f, pulsoRelleno);
            if (_rellenoMarcaDer != null)
                _rellenoMarcaDer.color = _logica.MarcaDerecha ? new Color(0.24f, 0.88f, 0.34f, 0.32f) : new Color(1f, 0.92f, 0.25f, pulsoRelleno);
            if (_vistoMarcaIzq != null && _vistoMarcaIzq.activeSelf != _logica.MarcaIzquierda)
                _vistoMarcaIzq.SetActive(_logica.MarcaIzquierda);
            if (_vistoMarcaDer != null && _vistoMarcaDer.activeSelf != _logica.MarcaDerecha)
                _vistoMarcaDer.SetActive(_logica.MarcaDerecha);

            if (_flechaMarcaIzq != null)
            {
                _flechaMarcaIzq.gameObject.SetActive(!_logica.MarcaIzquierda);
                _flechaMarcaIzq.anchoredPosition = new Vector2(0f, 145f + rebote);
            }
            if (_flechaMarcaDer != null)
            {
                _flechaMarcaDer.gameObject.SetActive(!_logica.MarcaDerecha);
                _flechaMarcaDer.anchoredPosition = new Vector2(0f, 145f + rebote);
            }
        }

        private void ActualizarCartel(bool forzar)
        {
            var tipo = EntradaActual.Tipo;
            if (forzar || tipo != _entradaDibujada || _logica.Indice != _leccionDibujada)
            {
                _entradaDibujada = tipo;
                _leccionDibujada = _logica.Indice;
                ReconstruirFilaBotones();
            }

            _controles.MostrarLineaCombos(_logica.Indice >= 4 || _enCierre);

            _numLeccion.text = $"{_logica.Indice + 1} de {EscuelaPeleaLogica.TotalLecciones}";
            _tituloLeccion.text = EscuelaPeleaLogica.Titulo(_logica.LeccionActual);
            _fraseLeccion.text = (_logica.LeccionActual == LeccionEscuela.Defensa && _avisoGolpeDefensa)
                ? "¡Ahí viene!"
                : EscuelaPeleaLogica.Instruccion(_logica.LeccionActual);
            if (!_enDemo) _avisoError.text = _logica.ConsejoError;

            if (!_enDemo)
            {
                for (int i = 0; i < _fondosBotones.Count; i++)
                {
                    bool verde = _logica.LeccionActual == LeccionEscuela.Moverse
                        ? (i == 0 ? _logica.MarcaIzquierda : _logica.MarcaDerecha)
                        : i < _logica.PasoCombo;
                    _fondosBotones[i].color = verde ? VerdeBien : Crema;
                }
            }

            string tactil = TactilObjetivo(_logica.LeccionActual, _logica.PasoCombo);
            _controles.ResaltarTactil(tactil, Time.unscaledTime);
            if (EntradaActual.EsPantalla && !_enDemo)
            {
                int activo = Mathf.Clamp(_logica.PasoCombo, 0, Math.Max(0, _fondosBotones.Count - 1));
                for (int i = 0; i < _fondosBotones.Count; i++)
                    _fondosBotones[i].transform.localScale = Vector3.one * (i == activo ? 1f + 0.1f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 7f)) : 1f);
            }
        }

        private void PintarBotonesDemo(int paso)
        {
            for (int i = 0; i < _fondosBotones.Count; i++)
                _fondosBotones[i].color = i < paso ? VerdeBien : Crema;
        }

        private void ReconstruirFilaBotones()
        {
            for (int i = _filaBotones.childCount - 1; i >= 0; i--) Destroy(_filaBotones.GetChild(i).gameObject);
            _fondosBotones.Clear();
            string[] seq = EscuelaPeleaLogica.SecuenciaBotones(_logica.LeccionActual, (ModoEntradaEscuela)(int)_entradaDibujada);
            bool tactil = _entradaDibujada == TipoEntrada.Pantalla;
            float paso = tactil ? 158f : 192f;
            float inicio = -(seq.Length - 1) * 0.5f * paso;
            for (int i = 0; i < seq.Length; i++)
            {
                float x = inicio + i * paso;
                if (tactil)
                {
                    var fondo = Junta3UI.Placa("Paso_" + i, _filaBotones, Crema, new Vector2(x, 0f), new Vector2(132f, 95f));
                    CrearIconoTactil(fondo.rectTransform, seq[i]);
                    _fondosBotones.Add(fondo);
                }
                else
                {
                    float ancho = seq[i].Length > 3 ? 172f : 108f;
                    var tecla = Junta3UI.Placa("Paso_" + i, _filaBotones, Crema, new Vector2(x, 0f), new Vector2(ancho, 85f));
                    Junta3UI.Texto("Letra", tecla.rectTransform, seq[i], 35, Tinta, Vector2.zero, new Vector2(ancho - 10f, 72f));
                    _fondosBotones.Add(tecla);
                }
            }
        }

        private static void CrearIconoTactil(RectTransform padre, string clave)
        {
            string[] partes = clave.Split('+');
            float dx = partes.Length > 1 ? -22f : 0f;
            for (int i = 0; i < partes.Length; i++)
            {
                string p = partes[i].Trim();
                Vector2 pos = new Vector2(dx + i * 44f, 0f);
                if (p.StartsWith("flecha_"))
                {
                    var sp = VsPiezas.Una("flecha");
                    if (sp != null)
                    {
                        var img = Junta3UI.Imagen("Flecha", padre, sp, Color.white, pos, Vector2.one * 44f);
                        float rot = p == "flecha_izq" ? 180f : p == "flecha_abajo" ? -90f : 0f;
                        img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rot);
                    }
                    else
                    {
                        string signo = p == "flecha_izq" ? "←" : p == "flecha_abajo" ? "↓" : "→";
                        Junta3UI.Texto("Flecha", padre, signo, 36, Tinta, pos, new Vector2(46f, 50f));
                    }
                }
                else
                {
                    var sp = VsPiezas.Una(p);
                    if (sp != null) Junta3UI.Imagen(p, padre, sp, Color.white, pos, Vector2.one * 54f).preserveAspect = true;
                    else Junta3UI.Texto(p, padre, p, 20, Tinta, pos, new Vector2(70f, 44f));
                }
            }
        }

        private static string TactilObjetivo(LeccionEscuela l, int pasoCombo)
        {
            switch (l)
            {
                case LeccionEscuela.Moverse: return "pad";
                case LeccionEscuela.Saltar: return "boton_salto";
                case LeccionEscuela.Puno:
                case LeccionEscuela.ComboPunos:
                case LeccionEscuela.Gancho: return "boton_puno";
                case LeccionEscuela.Patada:
                case LeccionEscuela.Barrida: return "boton_patada";
                case LeccionEscuela.Remate: return pasoCombo >= 2 ? "boton_patada" : "boton_puno";
                case LeccionEscuela.ComboAereo: return pasoCombo == 0 ? "boton_puno" : pasoCombo == 1 ? "boton_salto" : "boton_patada";
                case LeccionEscuela.Defensa: return "boton_defensa";
                default: return "";
            }
        }

        /// <summary>Guión automático para -qaEscuela usando ControlPelea real.</summary>
        private ControlPelea ControlDeGuion(LeccionEscuela l, float t)
        {
            ControlPelea c = default;
            float dist = Mathf.Abs(_yo.Reglas.X - _otro.Reglas.X);
            int hacia = _otro.Reglas.X >= _yo.Reglas.X ? 1 : -1;
            int fase = (int)(t * 2f) % 4;
            switch (l)
            {
                case LeccionEscuela.Moverse:
                    c.Mover = !_logica.MarcaIzquierda ? -1f : 1f;
                    break;
                case LeccionEscuela.Saltar:
                    if (fase == 0 && !_yo.Reglas.EnElAire) c.Saltar = true;
                    break;
                case LeccionEscuela.Puno:
                    if (dist > 2.1f) c.Mover = hacia;
                    else if (fase == 0 && _yo.Reglas.Estado == EstadoPelea.Guardia) c.Puno = true;
                    break;
                case LeccionEscuela.Patada:
                    if (dist > 2.3f) c.Mover = hacia;
                    else if (fase == 0 && _yo.Reglas.Estado == EstadoPelea.Guardia) c.Patada = true;
                    break;
                case LeccionEscuela.ComboPunos:
                    if (dist > 2.0f) c.Mover = hacia;
                    else if (_yo.Reglas.Estado == EstadoPelea.Guardia || (_yo.Reglas.Estado == EstadoPelea.Puno && _yo.Reglas.YaPego && _yo.Reglas.Cadena < 3))
                        c.Puno = true;
                    break;
                case LeccionEscuela.Remate:
                    if (dist > 2.0f) c.Mover = hacia;
                    else if (_yo.Reglas.Estado == EstadoPelea.Guardia || (_yo.Reglas.Estado == EstadoPelea.Puno && _yo.Reglas.YaPego && _yo.Reglas.Cadena == 1))
                        c.Puno = true;
                    else if (_yo.Reglas.Estado == EstadoPelea.Puno && _yo.Reglas.YaPego && _yo.Reglas.Cadena == 2)
                        c.Patada = true;
                    break;
                case LeccionEscuela.Gancho:
                    if (dist > 2.0f) c.Mover = hacia;
                    else if (_yo.Reglas.Estado == EstadoPelea.Guardia) { c.Abajo = true; c.Puno = true; }
                    break;
                case LeccionEscuela.Barrida:
                    if (dist > 2.2f) c.Mover = hacia;
                    else if (_yo.Reglas.Estado == EstadoPelea.Guardia) { c.Abajo = true; c.Patada = true; }
                    break;
                case LeccionEscuela.ComboAereo:
                    if (dist > 2.0f) c.Mover = hacia;
                    else if (_yo.Reglas.Estado == EstadoPelea.Guardia) { c.Abajo = true; c.Puno = true; }
                    else if (_yo.Reglas.Estado == EstadoPelea.Gancho && _yo.Reglas.YaPego) c.Saltar = true;
                    else if (_yo.Reglas.Estado == EstadoPelea.Salto && _yo.Reglas.Tiempo > 0.12f) c.Patada = true;
                    break;
                case LeccionEscuela.Defensa:
                    c.Defensa = true;
                    break;
            }
            return c;
        }

        // ---------- Salida y limpieza ----------

        private void PedirSalida()
        {
            if (_enCierre || Time.unscaledTime < _salirHasta)
            {
                Cerrar(true);
                return;
            }
            _salirHasta = Time.unscaledTime + 3f;
            _avisoSalir.text = "Toca SALIR o Escape otra vez para salir";
        }

        private void Update()
        {
            if (_avisoSalir != null && _avisoSalir.text.Length > 0 && Time.unscaledTime > _salirHasta)
                _avisoSalir.text = "";
            if (!PauseMenuUI.IsPaused && !EscapeRouter.WasConsumedThisFrame && EscapeRouter.IsBackOrEscapePressedThisFrame())
            {
                EscapeRouter.ConsumeEscape();
                PedirSalida();
            }
        }

        public void Cerrar(bool notificar)
        {
            if (Activa != this) return;
            Activa = null;
            StopAllCoroutines();
            if (_musica != null) _musica.Apagar(0f);
            if (_musicaCallada) CallarMusica(false);
            EscapeRouter.Unregister(this);
            Time.timeScale = _tiempoAntes;
            var cb = notificar ? _alTerminar : null;
            _alTerminar = null;
            Destroy(gameObject);
            cb?.Invoke();
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            if (_musicaCallada) CallarMusica(false);
            if (Activa == this)
            {
                Activa = null;
                Time.timeScale = _tiempoAntes;
            }
        }

        private void CallarMusica(bool callar)
        {
            _musicaCallada = callar;
            var radio = VillaDelChef.Phone.CustomRadioManager.Instance;
            if (radio != null) radio.Silenciar(callar);
            if (AudioManager.ExistingInstance == null) return;
            if (callar) AudioManager.ExistingInstance.PauseMusic();
            else AudioManager.ExistingInstance.ResumeMusic();
        }
    }
}
