using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Network.Modes;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Pad táctil de la pelea: izquierda y derecha para moverse, arriba para saltar y abajo para agacharse.</summary>
    public sealed class PadPelea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        /// <summary>Recorrido de la perilla; crece con el tamaño del pad.</summary>
        public float Radio = 95f;
        public RectTransform Perilla;
        public Vector2 Valor { get; private set; }

        public void OnPointerDown(PointerEventData e) => OnDrag(e);

        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out Vector2 punto)) return;
            Valor = Vector2.ClampMagnitude(punto / Radio, 1f);
            Perilla.anchoredPosition = Valor * Radio;
        }

        public void OnPointerUp(PointerEventData e) => Soltar();
        private void OnDisable() => Soltar();
        private void OnApplicationFocus(bool foco) { if (!foco) Soltar(); }

        private void Soltar()
        {
            Valor = Vector2.zero;
            if (Perilla != null) Perilla.anchoredPosition = Vector2.zero;
        }
    }

    /// <summary>Botón de pelea: responde al apoyar el dedo, no al soltarlo.</summary>
    public sealed class BotonPelea : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool Apretado { get; private set; }
        private bool _recien;

        public void OnPointerDown(PointerEventData e)
        {
            Apretado = _recien = true;
            transform.localScale = Vector3.one * 0.9f;
        }

        public void OnPointerUp(PointerEventData e) => Soltar();
        private void OnDisable() => Soltar();
        private void OnApplicationFocus(bool foco) { if (!foco) Soltar(); }

        public bool TomarPulsacion()
        {
            bool antes = _recien;
            _recien = false;
            return antes;
        }

        private void Soltar()
        {
            Apretado = false;
            transform.localScale = Vector3.one;
        }
    }

    /// <summary>
    /// Controles de la pelea: teclado, mando y pad táctil. Se muestra solo lo que se está usando: el pad y los botones
    /// al tocar la pantalla, la ayuda de teclas con el teclado y la del mando con el mando.
    /// </summary>
    public sealed class ControlesPelea
    {
        /// <summary>La revisión automática lo activa para sacar capturas del pad en el computador.</summary>
        internal static bool MostrarTactil { set => EntradaActual.Fija = value ? TipoEntrada.Pantalla : (TipoEntrada?)null; }
        internal static bool EsTactil => EntradaActual.EsPantalla;

        private PadPelea _pad;
        private BotonPelea _salto, _puno, _patada, _defensa;
        private readonly GameObject _raiz;
        private readonly RectTransform[] _vistas = new RectTransform[3]; // una por tipo de entrada, armada al usarla
        private bool _mostrarCombos = true;
        private RectTransform _seguro;
        private int _versionAplicada;
        private Vector2 _areaAplicada;
        private bool _arribaAntes, _saltar, _pegar, _patear, _correr;
        private int _ladoAntes, _ultimoLado;
        private float _ultimoToque = -9f;

        public ControlesPelea(RectTransform padre)
        {
            _raiz = new GameObject("Controles", typeof(RectTransform));
            _raiz.transform.SetParent(padre, false);
            Junta3UI.Estirar((RectTransform)_raiz.transform);
            MostrarLaQueSeUsa();
        }

        private void MostrarLaQueSeUsa()
        {
            int usa = (int)EntradaActual.Tipo;
            if (_vistas[usa] == null)
            {
                _vistas[usa] = new GameObject(EntradaActual.Tipo.ToString(), typeof(RectTransform)).GetComponent<RectTransform>();
                _vistas[usa].SetParent(_raiz.transform, false);
                Junta3UI.Estirar(_vistas[usa]);
                if (EsTactil) CrearPad(_vistas[usa]);
                else CrearAyuda(_vistas[usa], EntradaActual.Tipo == TipoEntrada.Mando);
            }
            for (int i = 0; i < _vistas.Length; i++)
            {
                if (_vistas[i] == null) continue;
                if (_vistas[i].gameObject.activeSelf != (i == usa)) _vistas[i].gameObject.SetActive(i == usa);
                var combos = _vistas[i].Find("Combos");
                if (combos != null && combos.gameObject.activeSelf != _mostrarCombos) combos.gameObject.SetActive(_mostrarCombos);
            }
        }

        public void Mostrar(bool visible) => _raiz.SetActive(visible);

        /// <summary>Oculta o muestra la línea inferior de combos sin alterar las reglas de pelea normal.</summary>
        public void MostrarLineaCombos(bool visible)
        {
            _mostrarCombos = visible;
            for (int i = 0; i < _vistas.Length; i++)
            {
                if (_vistas[i] == null) continue;
                var combos = _vistas[i].Find("Combos");
                if (combos != null && combos.gameObject.activeSelf != visible) combos.gameObject.SetActive(visible);
            }
        }

        private void CrearPad(RectTransform raiz)
        {
            _seguro = new GameObject("Seguro", typeof(RectTransform)).GetComponent<RectTransform>();
            _seguro.SetParent(raiz, false);
            Junta3UI.Estirar(_seguro);
            _seguro.gameObject.AddComponent<SafeAreaFitter>().ApplySafeArea(Screen.safeArea, Screen.width, Screen.height);

            var baseCanvas = Junta3UI.Imagen("Pad", _seguro, Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_base"), new Color(1f, 1f, 1f, 0.9f), Vector2.zero, new Vector2(310f, 310f));
            baseCanvas.raycastTarget = true;
            _pad = baseCanvas.gameObject.AddComponent<PadPelea>();
            _pad.Perilla = Junta3UI.Imagen("Perilla", baseCanvas.rectTransform, Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_knob"), Color.white, Vector2.zero, new Vector2(140f, 140f)).rectTransform;
            _puno = Redondo(_seguro, "BotonPuno", "PUÑO", "boton_puno", 190f);
            _patada = Redondo(_seguro, "BotonPatada", "PATADA", "boton_patada", 190f);
            _defensa = Redondo(_seguro, "BotonDefensa", "DEFENSA", "boton_defensa", 165f);
            _salto = Redondo(_seguro, "BotonSalto", "SALTO", "boton_salto", 165f);
            var combosPad = CrearCombos(raiz, new Vector2(-40f, 34f), "PUÑO PUÑO PATADA   ·   ABAJO + PUÑO: gancho   ·   ABAJO + PATADA: barrida").rectTransform;
            combosPad.anchorMin = combosPad.anchorMax = new Vector2(0.5f, 0f);
            AplicarDisposicion();
        }

        private static BotonPelea Redondo(RectTransform raiz, string nombre, string rotulo, string dibujo, float medida)
        {
            var fondo = Junta3UI.Imagen(nombre, raiz, VsPiezas.Una(dibujo), Color.white, Vector2.zero, Vector2.one * medida);
            fondo.raycastTarget = true;
            var texto = Junta3UI.Texto("Texto", fondo.rectTransform, rotulo, 22, Color.white, new Vector2(0f, -medida * 0.36f), new Vector2(medida, 40f));
            Junta3UI.Contorno(texto, 3f);
            return fondo.gameObject.AddComponent<BotonPelea>();
        }

        /// <summary>Pone el pad y los botones como se eligió en "MIS CONTROLES".</summary>
        private void AplicarDisposicion()
        {
            Vector2 area = _seguro.rect.size;
            _versionAplicada = DisposicionControles.Version;
            _areaAplicada = area;
            if (area.x < 200f || area.y < 200f) area = new Vector2(1920f, 1080f);

            float lado = Colocar(_pad, IdControl.Pad, area);
            _pad.Radio = 95f * lado / 310f;
            _pad.Perilla.sizeDelta = Vector2.one * (140f * lado / 310f);
            Colocar(_puno, IdControl.Puno, area);
            Colocar(_patada, IdControl.Patada, area);
            Colocar(_defensa, IdControl.Defensa, area);
            Colocar(_salto, IdControl.Salto, area);
        }

        private static float Colocar(Component control, IdControl id, Vector2 area)
        {
            var ajuste = DisposicionControles.Leer(id);
            Rect lugar = DisposicionControles.Resolver(id, ajuste, area);
            var rt = (RectTransform)control.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.anchoredPosition = lugar.center;
            rt.sizeDelta = lugar.size;
            var grupo = control.GetComponent<CanvasGroup>();
            if (grupo == null) grupo = control.gameObject.AddComponent<CanvasGroup>();
            grupo.alpha = ajuste.Alfa;

            var texto = rt.Find("Texto") as RectTransform;
            if (texto != null)
            {
                texto.anchoredPosition = new Vector2(0f, -lugar.height * 0.36f);
                texto.sizeDelta = new Vector2(lugar.width, 40f);
                texto.GetComponent<Text>().fontSize = Mathf.Max(14, Mathf.RoundToInt(22f * lugar.width / DisposicionControles.TamanoBase(id, area)));
            }
            return lugar.width;
        }

        private static void Anclar(RectTransform rt, Vector2 esquina, Vector2 lugar)
        {
            rt.anchorMin = rt.anchorMax = esquina;
            rt.anchoredPosition = lugar;
        }

        private static void CrearAyuda(RectTransform raiz, bool conMando)
        {
            string[] teclas = conMando
                ? new[] { "PALANCA", "Mover", "A", "Saltar", "X", "Puño", "B", "Patada", "ABAJO", "Agacharse", "RB", "Defensa" }
                : new[] { "A  D", "Mover", "W", "Saltar", "S", "Agacharse", "J", "Puño", "K", "Patada", "L", "Defensa" };
            CrearCombos(raiz, new Vector2(0f, -426f), conMando
                ? "COMBOS   X X X   ·   X X B   ·   X X ABAJO+X  A  B   ·   ABAJO+B barrida   ·   dos veces al lado: correr"
                : "COMBOS   J J J   ·   J J K   ·   J J S+J  W  K   ·   S+K barrida   ·   dos veces A o D: correr");
            float x = -(teclas.Length / 2 - 1) * 130f;
            for (int i = 0; i < teclas.Length; i += 2, x += 260f)
            {
                float ancho = teclas[i].Length > 2 ? 40f + teclas[i].Length * 13f : 62f;
                var tecla = Junta3UI.Placa("Tecla", raiz, new Color(1f, 0.95f, 0.82f), new Vector2(x - 62f, -486f), new Vector2(ancho, 58f));
                    Junta3UI.Texto("Letra", tecla.rectTransform, teclas[i], 28, new Color(0.24f, 0.13f, 0.07f), Vector2.zero, new Vector2(ancho, 50f));
                Junta3UI.Contorno(Junta3UI.Texto("Accion", raiz, teclas[i + 1], 28, Color.white, new Vector2(x + ancho * 0.5f + 18f, -486f), new Vector2(170f, 50f)), 3f);
            }
        }

        private static Text CrearCombos(RectTransform raiz, Vector2 lugar, string texto)
        {
            var linea = Junta3UI.Texto("Combos", raiz, texto, 26, new Color(1f, 0.88f, 0.55f), lugar, new Vector2(1500f, 44f));
            Junta3UI.Contorno(linea, 3f);
            return linea;
        }

        /// <summary>Se llama una vez por cuadro. Las pulsaciones quedan guardadas hasta que <see cref="Tomar"/> las use.</summary>
        public ControlPelea Leer()
        {
            MostrarLaQueSeUsa();
            if (_seguro != null && (_versionAplicada != DisposicionControles.Version || _areaAplicada != _seguro.rect.size)) AplicarDisposicion();
            float x = 0f;
            bool arriba = false, abajo = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow), defensa = false;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
            _saltar |= Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space);
            _pegar |= Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Z);
            _patear |= Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.X);
            defensa |= Input.GetKey(KeyCode.L);
#if ENABLE_INPUT_SYSTEM
            var mando = UnityEngine.InputSystem.Gamepad.current;
            if (mando != null)
            {
                Vector2 palanca = mando.leftStick.ReadValue() + mando.dpad.ReadValue();
                if (Mathf.Abs(palanca.x) > 0.3f) x += palanca.x;
                arriba |= palanca.y > 0.65f;
                abajo |= palanca.y < -0.55f;
                defensa |= mando.rightShoulder.isPressed || mando.leftShoulder.isPressed || mando.rightTrigger.isPressed;
                _saltar |= mando.buttonSouth.wasPressedThisFrame;
                _pegar |= mando.buttonWest.wasPressedThisFrame;
                _patear |= mando.buttonEast.wasPressedThisFrame || mando.buttonNorth.wasPressedThisFrame;
            }
#endif
            if (_pad != null)
            {
                x += _pad.Valor.x;
                arriba |= _pad.Valor.y > 0.65f;
                abajo |= _pad.Valor.y < -0.55f;
                defensa |= _defensa.Apretado;
                _saltar |= _salto.TomarPulsacion();
                _pegar |= _puno.TomarPulsacion();
                _patear |= _patada.TomarPulsacion();
            }
            if (arriba && !_arribaAntes) _saltar = true;
            _arribaAntes = arriba;
            // Dos toques seguidos al mismo lado: correr.
            int lado = x > 0.5f ? 1 : x < -0.5f ? -1 : 0;
            if (lado != _ladoAntes && lado != 0)
            {
                _correr |= lado == _ultimoLado && Time.unscaledTime - _ultimoToque < 0.28f;
                _ultimoLado = lado;
                _ultimoToque = Time.unscaledTime;
            }
            _ladoAntes = lado;
            return new ControlPelea { Mover = Mathf.Clamp(x, -1f, 1f), Saltar = _saltar, Puno = _pegar, Patada = _patear, Carrera = _correr, Abajo = abajo, Defensa = defensa };
        }

        /// <summary>El paso de la pelea ya usó las pulsaciones guardadas.</summary>
        public void Tomar() => _saltar = _pegar = _patear = _correr = false;

        /// <summary>Hace latir y brillar el botón táctil que corresponde a la lección actual.</summary>
        internal void ResaltarTactil(string objetivo, float tiempo)
        {
            if (!EsTactil) return;
            float pulso = 1f + 0.13f * Mathf.Abs(Mathf.Sin(tiempo * 7f));
            Color brillo = Color.Lerp(Color.white, new Color(1f, 0.92f, 0.42f), 0.5f + 0.5f * Mathf.Sin(tiempo * 7f));
            MarcarBoton(_puno, objetivo == "boton_puno", pulso, brillo);
            MarcarBoton(_patada, objetivo == "boton_patada", pulso, brillo);
            MarcarBoton(_salto, objetivo == "boton_salto", pulso, brillo);
            MarcarBoton(_defensa, objetivo == "boton_defensa", pulso, brillo);
            if (_pad != null)
            {
                var img = _pad.GetComponent<Image>();
                bool activo = objetivo == "pad";
                if (img != null) img.color = activo ? brillo : new Color(1f, 1f, 1f, 0.9f);
                _pad.transform.localScale = Vector3.one * (activo ? 1f + 0.06f * Mathf.Abs(Mathf.Sin(tiempo * 7f)) : 1f);
            }
        }

        private static void MarcarBoton(BotonPelea b, bool activo, float pulso, Color brillo)
        {
            if (b == null) return;
            var img = b.GetComponent<Image>();
            if (img != null) img.color = activo ? brillo : Color.white;
            if (!b.Apretado) b.transform.localScale = Vector3.one * (activo ? pulso : 1f);
        }
    }
}
