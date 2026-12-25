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

    /// <summary>Muestra en la interfaz a un personaje con sus animaciones del juego.</summary>
    public sealed class Junta3Chef : MonoBehaviour
    {
        private static int _creados;
        private Image _imagen;
        private SpriteRenderer _origen;
        private Animator _animator;
        private Vector2 _mirada;

        public RectTransform Rect => (RectTransform)transform;
        public Image Imagen => _imagen;

        public static Junta3Chef Crear(Transform padre, string id, CharacterOutfit traje, Vector2 mirada, float medida)
        {
            var go = new GameObject("Chef_" + id, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var chef = go.AddComponent<Junta3Chef>();
            chef._imagen = go.GetComponent<Image>();
            chef._imagen.preserveAspect = true;
            chef._imagen.raycastTarget = false;
            chef._imagen.enabled = false;
            chef.Rect.sizeDelta = new Vector2(medida, medida);
            chef._mirada = mirada;

            // El Animator solo sabe mover un SpriteRenderer: se anima lejos de la cámara y se copia el dibujo.
            var fuente = new GameObject("Junta3_FuenteAnimacion", typeof(SpriteRenderer), typeof(Animator), typeof(CharacterAppearanceController));
            fuente.transform.position = new Vector3(-900f - 20f * (_creados++ % 8), -900f, 0f);
            chef._origen = fuente.GetComponent<SpriteRenderer>();
            chef._animator = fuente.GetComponent<Animator>();
            chef._animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            chef._animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var so = CharacterCatalog.Load(id);
            if (so == null) so = CharacterCatalog.Load("camilo");
            if (so != null) fuente.GetComponent<CharacterAppearanceController>().ApplyCharacter(so, traje);
            chef.Quieto();
            return chef;
        }

        public void Quieto() => Poner(0f, false);
        public void Correr() => Poner(1f, false);
        public void Golpear() => Poner(0f, true);

        public void Celebrar()
        {
            Quieto();
            if (Listo) _animator.SetTrigger("Celebrate");
        }

        private bool Listo => _animator != null && _animator.runtimeAnimatorController != null;

        private void Poner(float velocidad, bool manos)
        {
            if (!Listo) return;
            _animator.SetFloat("MoveX", _mirada.x);
            _animator.SetFloat("MoveY", _mirada.y);
            _animator.SetFloat("Speed", velocidad);
            _animator.SetBool("IsCooking", manos);
        }

        private void LateUpdate()
        {
            if (_origen == null) return;
            _imagen.sprite = _origen.sprite;
            _imagen.enabled = _imagen.sprite != null;
        }

        private void OnDestroy()
        {
            if (_origen != null) Destroy(_origen.gameObject);
        }
    }

    /// <summary>
    /// Pantalla de Chef VS Chef: tablero de juntar 3 platillos, tablero del rival en vivo y pelea si quedan empatados.
    /// El restaurante queda en pausa detrás.
    /// </summary>
    public sealed class Junta3UI : MonoBehaviour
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
        private const float SegundosPorGolpe = 6f;
        private const float EsperaRival = 15f;

        private static readonly Color Crema = new Color(1f, 0.95f, 0.82f);
        private static readonly Color Dorado = new Color(1f, 0.83f, 0.42f);
        private static readonly Color Tinta = new Color(0.24f, 0.13f, 0.07f);

        public static Junta3UI Activa { get; private set; }
        public static bool Abierta => Activa != null;

        private readonly Sprite[] _dibujos = new Sprite[Junta3Logica.Tipos];
        private readonly int[] _precios = new int[Junta3Logica.Tipos];
        private readonly Image[,] _fichas = new Image[Lado, Lado];
        private readonly Image[,] _fichasRival = new Image[Lado, Lado];
        private readonly Junta3Casilla[,] _casillas = new Junta3Casilla[Lado, Lado];
        private readonly Dictionary<int, GolpePelea> _golpesRival = new Dictionary<int, GolpePelea>();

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
        private Text _reloj;
        private Text _ventasYo;
        private Text _ventasRival;
        private Text _aviso;
        private Junta3Chef _chefYo;
        private Junta3Chef _chefRival;
        private Celda? _elegida;
        private GolpePelea? _miGolpe;
        private bool _ocupado;
        private bool _termino;
        private bool _abandono;
        private bool _mostroResultado;
        private float _avisoHasta;
        private float _salirHasta;
        private float _tiempoAntes;
        private bool _segundoPlanoAntes;

        // Rival de práctica
        private System.Random _azar;
        private float _proximaJugada;
        private int _ventasMaquina;
        private int _platosMaquina;

        private static bool EnMarcha => Activa != null && Activa._vs != null && Activa._vs.State == ChefVsChefState.InMatch;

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
            return Abrir(vs, semilla, true, new Rival { Personaje = chefs.Count > 0 ? chefs[semilla % chefs.Count] : "camilo" }, false);
        }

        /// <summary>Partida contra otra persona. La partida ya debe estar iniciada en el controlador.</summary>
        public static Junta3UI AbrirConRival(ChefVsChefController vs, int semilla, bool soyAnfitrion, Rival rival) =>
            Abrir(vs, semilla, soyAnfitrion, rival, true);

        private static ChefVsChefController Controlador()
        {
            if (ChefVsChefController.Instance != null) return ChefVsChefController.Instance;
            return new GameObject("ChefVsChefController").AddComponent<ChefVsChefController>();
        }

        private static Junta3UI Abrir(ChefVsChefController vs, int semilla, bool soyAnfitrion, Rival rival, bool conRival)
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
            ui.Preparar(vs, semilla, soyAnfitrion, rival, conRival);
            return ui;
        }

        private void Preparar(ChefVsChefController vs, int semilla, bool soyAnfitrion, Rival rival, bool conRival)
        {
            _vs = vs;
            _semilla = semilla;
            _soyAnfitrion = soyAnfitrion;
            _rival = rival ?? new Rival();
            _conRival = conRival;
            _tablero = new Junta3Logica(semilla);
            _tableroRival = new Junta3Logica(semilla);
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
            _vs.OnMatchEnded += AlTerminar;
            PintarVentas(0, 0);
            Avisar("Junta 3 platillos iguales para venderlos. ¡El que venda más gana!", 5f);
        }

        // ---------- Pantalla ----------

        private void Dibujar()
        {
            _raiz = (RectTransform)transform;
            var fondo = Imagen("Fondo", _raiz, null, new Color(0.16f, 0.10f, 0.07f), Vector2.zero, Vector2.zero);
            fondo.raycastTarget = true;
            Estirar(fondo.rectTransform);

            _mesa = Panel("MiMesa", new Vector2(-300f, -78f), Lado * Paso + 56f);
            _mesaRival = Panel("MesaRival", new Vector2(520f, -10f), Lado * PasoRival + 44f);
            for (int x = 0; x < Lado; x++)
                for (int y = 0; y < Lado; y++)
                {
                    var c = new Celda(x, y);
                    var fondoCelda = Imagen("Casilla", _mesa, null, (x + y) % 2 == 0 ? new Color(0.93f, 0.82f, 0.62f) : new Color(0.87f, 0.73f, 0.52f), Lugar(c), Vector2.one * (Paso - 4f));
                    fondoCelda.raycastTarget = true;
                    var casilla = fondoCelda.gameObject.AddComponent<Junta3Casilla>();
                    casilla.Celda = c;
                    casilla.AlTocar = Tocar;
                    casilla.AlDeslizar = Intentar;
                    casilla.targetGraphic = fondoCelda;
                    var colores = casilla.colors;
                    colores.selectedColor = colores.highlightedColor = new Color(1f, 0.93f, 0.7f);
                    casilla.colors = colores;
                    _casillas[x, y] = casilla;
                    Imagen("CasillaRival", _mesaRival, null, (x + y) % 2 == 0 ? new Color(0.93f, 0.82f, 0.62f) : new Color(0.87f, 0.73f, 0.52f), LugarRival(c), Vector2.one * (PasoRival - 2f));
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

            _marca = Imagen("Elegida", _mesa, null, new Color(1f, 0.78f, 0.2f, 0.55f), Vector2.zero, Vector2.one * Paso).rectTransform;
            _marca.gameObject.SetActive(false);

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (!string.IsNullOrEmpty(save?.selectedPlayerCharacterID)) _miPersonaje = save.selectedPlayerCharacterID;
            if (!string.IsNullOrEmpty(save?.playerName)) _miNombre = save.playerName;
            _miTraje = TrajeDeChef(PlayerController.ResolveSavedOutfit(save));
            _chefYo = Junta3Chef.Crear(_raiz, _miPersonaje, _miTraje, Vector2.down, 230f);
            _chefYo.Rect.anchoredPosition = new Vector2(-845f, -250f);
            _chefRival = Junta3Chef.Crear(_raiz, _rival.Personaje, TrajeDeChef(_rival.Traje), Vector2.down, 230f);
            _chefRival.Rect.anchoredPosition = new Vector2(845f, -330f);

            Cartel("Yo", new Vector2(-620f, 474f), _miNombre, out _ventasYo);
            Cartel("Rival", new Vector2(620f, 474f), _rival.Nombre, out _ventasRival);
            _reloj = Texto("Reloj", _raiz, "", 58, Dorado, new Vector2(0f, 476f), new Vector2(260f, 80f));
            _aviso = Texto("Aviso", _raiz, "", 26, Crema, new Vector2(520f, -300f), new Vector2(620f, 90f));
            var salir = Boton("Salir", _raiz, "SALIR", "danger", new Vector2(520f, -480f), new Vector2(220f, 66f), PedirSalida);
            salir.navigation = new Navigation { mode = Navigation.Mode.None };
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_casillas[Lado / 2, Lado / 2].gameObject);
        }

        private static CharacterOutfit TrajeDeChef(CharacterOutfit traje) =>
            traje == CharacterOutfit.Normal ? CharacterOutfit.ChefWhite : traje;

        private RectTransform Panel(string nombre, Vector2 lugar, float lado)
        {
            var marco = Imagen(nombre, _raiz, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, lugar, Vector2.one * lado);
            if (marco.sprite != null) marco.type = Image.Type.Sliced;
            return marco.rectTransform;
        }

        private void Cartel(string nombre, Vector2 lugar, string titulo, out Text ventas)
        {
            var cartel = Imagen("Cartel" + nombre, _raiz, Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice"), Color.white, lugar, new Vector2(440f, 104f));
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

        private static Image Imagen(string nombre, Transform padre, Sprite sprite, Color color, Vector2 lugar, Vector2 medida)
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

        private static Text Texto(string nombre, Transform padre, string contenido, int medida, Color color, Vector2 lugar, Vector2 caja)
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

        private static Button Boton(string nombre, Transform padre, string rotulo, string estilo, Vector2 lugar, Vector2 medida, UnityEngine.Events.UnityAction accion)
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

        private static void Estirar(RectTransform rt)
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
            UIInputFocusGuard.HandleDpadNavigation(gameObject);

            if (_aviso.text.Length > 0 && Time.unscaledTime > _avisoHasta) _aviso.text = "";
            if (!EnMarcha) return;
            int quedan = Mathf.CeilToInt(_vs.RemainingTime);
            _reloj.text = $"{quedan / 60}:{quedan % 60:00}";
            _reloj.color = quedan <= 10 ? new Color(1f, 0.45f, 0.35f) : Dorado;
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

            if (_conRival) Enviar(NetworkPacketType.ChefVsChefSwap, new ChefVsChefSwapPayload { x1 = a.X, y1 = a.Y, x2 = b.X, y2 = b.Y });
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

        private static IEnumerator Animar(float segundos, Action<float> pintar)
        {
            for (float t = 0f; t < segundos; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                pintar(t / segundos);
                yield return null;
            }
            pintar(1f);
        }

        private static void Sonido(float tono)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayTouchPop(0.5f, tono);
        }

        // ---------- Rival ----------

        public void JugadaRival(ChefVsChefSwapPayload p)
        {
            if (p != null) AplicarEnRival(new Celda(p.x1, p.y1), new Celda(p.x2, p.y2));
        }

        public void GolpeRival(ChefVsChefPunchPayload p)
        {
            if (p != null && p.move >= 0 && p.move <= 3 && !_golpesRival.ContainsKey(p.round)) _golpesRival[p.round] = (GolpePelea)p.move;
        }

        public void RivalSeFue()
        {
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

        private void JugarMaquina()
        {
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

        private void AlTerminar(string titulo, bool gane)
        {
            if (_termino) return;
            _termino = true;
            Elegir(null);
            _reloj.text = "0:00";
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
            MostrarResultado(peleo);
        }

        private IEnumerator Pelear()
        {
            var pelea = new PeleaLogica();
            var escena = Imagen("Pelea", _raiz, null, new Color(0.14f, 0.08f, 0.06f), Vector2.zero, Vector2.zero);
            escena.raycastTarget = true;
            Estirar(escena.rectTransform);
            var suelo = Imagen("Suelo", escena.rectTransform, null, new Color(0.36f, 0.22f, 0.13f), new Vector2(0f, -330f), new Vector2(3000f, 420f));
            suelo.transform.SetAsFirstSibling();

            var titulo = Texto("Titulo", escena.rectTransform, "¡EMPATE!", 84, Dorado, new Vector2(0f, 430f), new Vector2(1500f, 130f));
            var detalle = Texto("Detalle", escena.rectTransform, "Esto se arregla a puños", 34, Crema, new Vector2(0f, 340f), new Vector2(1500f, 60f));

            var yo = Junta3Chef.Crear(escena.rectTransform, _miPersonaje, _miTraje, Vector2.right, 470f);
            var otro = Junta3Chef.Crear(escena.rectTransform, _rival.Personaje, TrajeDeChef(_rival.Traje), Vector2.left, 470f);
            Vector2 lugarYo = new Vector2(-250f, -60f), lugarOtro = new Vector2(250f, -60f);
            var vidasYo = Vidas(escena.rectTransform, -620f);
            var vidasOtro = Vidas(escena.rectTransform, 620f);
            Texto("NombreYo", escena.rectTransform, _miNombre, 28, Crema, new Vector2(-620f, 190f), new Vector2(420f, 44f));
            Texto("NombreRival", escena.rectTransform, _rival.Nombre, 28, Crema, new Vector2(620f, 190f), new Vector2(420f, 44f));

            // Los dos chefs cargan desde los costados.
            yo.Correr();
            otro.Correr();
            yield return Animar(1.1f, t =>
            {
                yo.Rect.anchoredPosition = Vector2.Lerp(new Vector2(-1200f, lugarYo.y), lugarYo, t);
                otro.Rect.anchoredPosition = Vector2.Lerp(new Vector2(1200f, lugarOtro.y), lugarOtro, t);
            });
            yo.Quieto();
            otro.Quieto();
            Nube(escena.rectTransform, new Vector2(0f, -80f));
            Sonido(0.5f);

            var botones = new[]
            {
                Boton("Rapido", escena.rectTransform, "1 · RÁPIDO\ngana a fuerte", "primary", new Vector2(-380f, -440f), new Vector2(350f, 110f), () => _miGolpe = GolpePelea.Rapido),
                Boton("Fuerte", escena.rectTransform, "2 · FUERTE\ngana a cubrirse", "danger", new Vector2(0f, -440f), new Vector2(350f, 110f), () => _miGolpe = GolpePelea.Fuerte),
                Boton("Cubrirse", escena.rectTransform, "3 · CUBRIRSE\ngana a rápido", "success", new Vector2(380f, -440f), new Vector2(350f, 110f), () => _miGolpe = GolpePelea.Cubrirse)
            };
            for (int i = 0; i < 3; i++)
                botones[i].navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = botones[(i + 2) % 3], selectOnRight = botones[(i + 1) % 3] };

            while (!pelea.Terminada && !_rivalSeFue)
            {
                int ronda = pelea.Ronda;
                titulo.text = "ELIGE TU GOLPE";
                _miGolpe = null;
                foreach (var b in botones) b.interactable = true;
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(botones[0].gameObject);
                for (float queda = SegundosPorGolpe; queda > 0f && !_miGolpe.HasValue && !_rivalSeFue; queda -= Time.unscaledDeltaTime)
                {
                    detalle.text = Mathf.CeilToInt(queda).ToString();
                    if (Input.GetKeyDown(KeyCode.Alpha1)) _miGolpe = GolpePelea.Rapido;
                    else if (Input.GetKeyDown(KeyCode.Alpha2)) _miGolpe = GolpePelea.Fuerte;
                    else if (Input.GetKeyDown(KeyCode.Alpha3)) _miGolpe = GolpePelea.Cubrirse;
                    yield return null;
                }
                foreach (var b in botones) b.interactable = false;
                var mio = _miGolpe ?? GolpePelea.Ninguno;

                if (_conRival)
                {
                    Enviar(NetworkPacketType.ChefVsChefPunch, new ChefVsChefPunchPayload { round = ronda, move = (int)mio });
                    detalle.text = "Esperando al otro chef…";
                    for (float espera = 0f; !_golpesRival.ContainsKey(ronda) && !_rivalSeFue; espera += Time.unscaledDeltaTime)
                    {
                        if (espera > EsperaRival) _rivalSeFue = true;
                        yield return null;
                    }
                    if (_rivalSeFue) break;
                }
                else _golpesRival[ronda] = (GolpePelea)(1 + _azar.Next(3));

                var suyo = _golpesRival[ronda];
                int resultado = pelea.Jugar(mio, suyo);
                titulo.text = resultado > 0 ? "¡LE DISTE!" : resultado < 0 ? "¡TE DIO!" : "¡PAREJOS!";
                detalle.text = $"{NombreGolpe(mio)} contra {NombreGolpe(suyo)}";
                yield return Golpes(escena.rectTransform, yo, otro, lugarYo, lugarOtro, mio, suyo, resultado);
                for (int i = 0; i < PeleaLogica.VidaInicial; i++)
                {
                    vidasYo[i].color = i < pelea.VidaLocal ? Color.white : new Color(0.2f, 0.12f, 0.1f, 0.7f);
                    vidasOtro[i].color = i < pelea.VidaRival ? Color.white : new Color(0.2f, 0.12f, 0.1f, 0.7f);
                }
                yield return new WaitForSecondsRealtime(0.7f);
            }

            _abandono = !pelea.Terminada;
            bool gane = _abandono || pelea.GanaLocal(_vs.LocalSalesCoins, _vs.OpponentSalesCoins, _semilla, _soyAnfitrion);
            _vs.ResolverDesempate(gane);
            foreach (var b in botones) b.gameObject.SetActive(false);
            var caido = gane ? otro : yo;
            titulo.text = "¡NOCAUT!";
            detalle.text = _abandono ? "El otro chef se fue" : "";
            (gane ? yo : otro).Celebrar();
            Vector2 desde = caido.Rect.anchoredPosition;
            float giro = gane ? -90f : 90f;
            yield return Animar(0.45f, t =>
            {
                caido.Rect.localRotation = Quaternion.Euler(0f, 0f, giro * t);
                caido.Rect.anchoredPosition = desde + new Vector2(gane ? 90f : -90f, -110f) * t;
            });
            Nube(escena.rectTransform, caido.Rect.anchoredPosition);
            Sonido(0.45f);
            yield return new WaitForSecondsRealtime(1.6f);
            Destroy(escena.gameObject);
        }

        private static string NombreGolpe(GolpePelea g) =>
            g == GolpePelea.Rapido ? "Rápido" : g == GolpePelea.Fuerte ? "Fuerte" : g == GolpePelea.Cubrirse ? "Cubrirse" : "Nada";

        private IEnumerator Golpes(RectTransform escena, Junta3Chef yo, Junta3Chef otro, Vector2 lugarYo, Vector2 lugarOtro, GolpePelea mio, GolpePelea suyo, int resultado)
        {
            bool atacaYo = mio == GolpePelea.Rapido || mio == GolpePelea.Fuerte;
            bool atacaOtro = suyo == GolpePelea.Rapido || suyo == GolpePelea.Fuerte;
            // El fuerte toma impulso hacia atrás antes de salir.
            yield return Animar(0.18f, t =>
            {
                yo.Rect.anchoredPosition = lugarYo + Vector2.left * (mio == GolpePelea.Fuerte ? 110f * t : 25f * t);
                otro.Rect.anchoredPosition = lugarOtro + Vector2.right * (suyo == GolpePelea.Fuerte ? 110f * t : 25f * t);
            });
            Vector2 salidaYo = yo.Rect.anchoredPosition, salidaOtro = otro.Rect.anchoredPosition;
            if (atacaYo) yo.Golpear();
            if (atacaOtro) otro.Golpear();
            yield return Animar(0.12f, t =>
            {
                if (atacaYo) yo.Rect.anchoredPosition = Vector2.Lerp(salidaYo, lugarYo + Vector2.right * 130f, t);
                if (atacaOtro) otro.Rect.anchoredPosition = Vector2.Lerp(salidaOtro, lugarOtro + Vector2.left * 130f, t);
            });

            var golpeado = resultado > 0 ? otro : resultado < 0 ? yo : null;
            Nube(escena, golpeado != null ? golpeado.Rect.anchoredPosition + new Vector2(resultado > 0 ? -90f : 90f, 60f) : new Vector2(0f, 0f));
            Sonido(golpeado != null ? 0.5f : 0.8f);
            Vector2 impactoYo = yo.Rect.anchoredPosition, impactoOtro = otro.Rect.anchoredPosition;
            yield return Animar(0.4f, t =>
            {
                float rebote = Mathf.Sin(t * Mathf.PI) * 90f;
                yo.Rect.anchoredPosition = Vector2.Lerp(impactoYo, lugarYo, t) + Vector2.left * (golpeado == yo ? rebote : 0f);
                otro.Rect.anchoredPosition = Vector2.Lerp(impactoOtro, lugarOtro, t) + Vector2.right * (golpeado == otro ? rebote : 0f);
                if (golpeado != null) golpeado.Imagen.color = Color.Lerp(new Color(1f, 0.45f, 0.4f), Color.white, t);
                escena.anchoredPosition = golpeado != null ? UnityEngine.Random.insideUnitCircle * (14f * (1f - t)) : Vector2.zero;
            });
            escena.anchoredPosition = Vector2.zero;
            yo.Quieto();
            otro.Quieto();
        }

        /// <summary>Nube de harina con estrellas.</summary>
        private void Nube(RectTransform escena, Vector2 lugar)
        {
            var humo = Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial");
            var estrella = Resources.Load<Sprite>("UI/Icons/ui_icon_star_3d");
            for (int i = 0; i < 11; i++)
            {
                bool esEstrella = i % 3 == 0;
                var trozo = Imagen("Nube", escena, esEstrella ? estrella : humo, esEstrella ? Color.white : Crema, lugar, Vector2.one * (esEstrella ? 60f : UnityEngine.Random.Range(130f, 220f)));
                if (trozo.sprite == null) { Destroy(trozo.gameObject); continue; }
                Vector2 rumbo = Quaternion.Euler(0f, 0f, i * 360f / 11f) * Vector2.right * UnityEngine.Random.Range(90f, 190f);
                StartCoroutine(Esparcir(trozo, lugar, rumbo));
            }
        }

        private static IEnumerator Esparcir(Image trozo, Vector2 desde, Vector2 rumbo)
        {
            Color color = trozo.color;
            yield return Animar(0.55f, t =>
            {
                if (trozo == null) return;
                trozo.rectTransform.anchoredPosition = desde + rumbo * Mathf.Sqrt(t);
                trozo.color = new Color(color.r, color.g, color.b, 1f - t);
            });
            if (trozo != null) Destroy(trozo.gameObject);
        }

        private static Image[] Vidas(RectTransform escena, float x)
        {
            var corazon = Resources.Load<Sprite>("UI/Icons/ui_icon_heart_3d");
            var vidas = new Image[PeleaLogica.VidaInicial];
            for (int i = 0; i < vidas.Length; i++)
                vidas[i] = Imagen("Vida", escena, corazon, Color.white, new Vector2(x + (i - 1) * 84f, 260f), Vector2.one * 72f);
            return vidas;
        }

        private void MostrarResultado(bool peleo)
        {
            _mostroResultado = true;
            var velo = Imagen("Resultado", _raiz, null, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, Vector2.zero);
            velo.raycastTarget = true;
            Estirar(velo.rectTransform);
            var cartel = Imagen("Cartel", velo.rectTransform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(860f, 480f));
            if (cartel.sprite != null) cartel.type = Image.Type.Sliced;
            bool gane = _vs.IsLocalWinner;
            string titulo = gane ? "¡GANASTE!" : _vs.WinnerId == "Empate" ? "¡EMPATE!" : "GANÓ " + _rival.Nombre.ToUpperInvariant();
            var t = Texto("Titulo", cartel.rectTransform, titulo, 58, Dorado, new Vector2(0f, 150f), new Vector2(780f, 90f));
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 24; t.resizeTextMaxSize = 60;
            Texto("Detalle", cartel.rectTransform,
                $"Vendiste {ChileanCurrency.Format(_vs.LocalSalesCoins)}\n{_rival.Nombre} vendió {ChileanCurrency.Format(_vs.OpponentSalesCoins)}" +
                (_abandono ? "\nEl otro chef dejó la partida" : peleo ? "\nEl empate se decidió a puños" : ""),
                30, Crema, new Vector2(0f, 20f), new Vector2(780f, 150f));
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
            Avisar("Si sales pierdes la partida. Toca SALIR otra vez para confirmar", 3f);
        }

        public void Cerrar(bool desconectar)
        {
            if (Activa != this) return;
            Activa = null;
            StopAllCoroutines();
            _vs.OnScoresUpdated -= PintarVentas;
            _vs.OnMatchEnded -= AlTerminar;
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
