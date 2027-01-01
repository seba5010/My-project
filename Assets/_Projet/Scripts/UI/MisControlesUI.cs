using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Pantalla "MIS CONTROLES": los controles en su lugar real sobre el juego oscurecido, para arrastrarlos y cambiarles
    /// el tamaño y la transparencia. Solo existe en el celular. Trabaja sobre una copia hasta apretar GUARDAR.
    /// </summary>
    public sealed class MisControlesUI : MonoBehaviour
    {
        private static MisControlesUI _instancia;
        public static bool Abierta => _instancia != null && _instancia.gameObject.activeSelf;
        public static MisControlesUI Actual => Abierta ? _instancia : null;

        private readonly Dictionary<IdControl, AjusteControl> _borrador = new Dictionary<IdControl, AjusteControl>();
        private readonly Dictionary<IdControl, RectTransform> _vistas = new Dictionary<IdControl, RectTransform>();
        private bool _zurdo, _flotante, _pelea;
        private IdControl _elegido;
        private RectTransform _area;
        private CanvasScaler _escalaControles;
        private Vector2 _areaDibujada;
        private Text _rotuloElegido, _textoTamano, _textoAlfa, _textoZurdo, _textoFlotante, _aviso;
        private Button _guardar, _botonFlotante;
        private Image _pestanaRestaurante, _pestanaPelea;
        private Action _alCerrar;

        public IdControl Elegido => _elegido;
        public bool PuedeGuardar => _guardar != null && _guardar.interactable;
        public AjusteControl Borrador(IdControl id) => _borrador[id];

        /// <summary>En PC no hace nada y devuelve null (R28).</summary>
        public static MisControlesUI Abrir(Action alCerrar = null)
        {
            if (!MobileTouchControlsUI.IsMobilePlatform()) return null;
            if (_instancia == null) _instancia = new GameObject("MisControles").AddComponent<MisControlesUI>();
            _instancia.gameObject.SetActive(true);
            _instancia._alCerrar = alCerrar;
            _instancia.Armar();
            return _instancia;
        }

        public static void Cerrar(bool guardar)
        {
            if (!Abierta) return;
            var ui = _instancia;
            if (guardar)
            {
                if (!ui.PuedeGuardar) return;
                ui.GuardarBorrador();
            }
            ui.gameObject.SetActive(false);
            var despues = ui._alCerrar;
            ui._alCerrar = null;
            despues?.Invoke();
        }

        private void Update()
        {
            if (UIInputFocusGuard.TomarAtras()) { Cerrar(false); return; }
            if (_area != null && (_area.rect.size - _areaDibujada).sqrMagnitude > 1f) Pintar();
        }

        private void Armar()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var hijo = transform.GetChild(i).gameObject;
                hijo.SetActive(false);
                if (Application.isPlaying) Destroy(hijo);
                else DestroyImmediate(hijo);
            }
            _vistas.Clear();
            _borrador.Clear();
            foreach (IdControl id in Enum.GetValues(typeof(IdControl))) _borrador[id] = DisposicionControles.Leer(id);
            _zurdo = PlayerPrefs.GetInt(DisposicionControles.ClaveZurdo, 0) == 1;
            _flotante = PlayerPrefs.GetInt("TouchPad_IsFloating", 0) == 1;
            _pelea = false;
            _elegido = IdControl.Joystick;
            if (EventSystem.current == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            ArmarPanel(NuevoLienzo("Panel", 5200, out _));
            var controles = NuevoLienzo("Controles", 5201, out _escalaControles);
            _area = controles;
            MostrarPestana(false);
        }

        /// <summary>Lienzo propio, con un área segura dentro (que es lo que devuelve).</summary>
        private RectTransform NuevoLienzo(string nombre, int orden, out CanvasScaler escala)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = orden;
            escala = go.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920f, 1080f);
            escala.matchWidthOrHeight = 0.5f;
            if (nombre == "Panel")
            {
                var velo = Junta3UI.Imagen("Velo", go.transform, null, new Color(0.04f, 0.03f, 0.02f, 0.76f), Vector2.zero, Vector2.zero);
                velo.raycastTarget = true;
                Junta3UI.Estirar(velo.rectTransform);
            }
            var segura = new GameObject("Segura", typeof(RectTransform)).GetComponent<RectTransform>();
            segura.SetParent(go.transform, false);
            Junta3UI.Estirar(segura);
            var ajuste = segura.gameObject.AddComponent<SafeAreaFitter>();
            ajuste.ApplySafeArea(Screen.safeArea, Screen.width, Screen.height);
            return segura;
        }

        private void ArmarPanel(RectTransform padre)
        {
            var madera = Junta3UI.Imagen("Cartel", padre, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(1040f, 480f));
            if (madera.sprite != null) madera.type = Image.Type.Sliced;
            var cartel = madera.rectTransform;
            cartel.anchorMin = cartel.anchorMax = cartel.pivot = new Vector2(0.5f, 1f);
            cartel.anchoredPosition = new Vector2(0f, -8f);
            var centro = new GameObject("Contenido", typeof(RectTransform)).GetComponent<RectTransform>();
            centro.SetParent(cartel, false);

            var claro = new Color(1f, 0.93f, 0.75f);
            Junta3UI.Texto("Titulo", centro, "MIS CONTROLES", 34, claro, new Vector2(0f, 198f), new Vector2(700f, 46f));
            _pestanaRestaurante = Boton(centro, "PestanaRestaurante", "RESTAURANTE Y CIUDAD", "secondary", new Vector2(-235f, 136f), new Vector2(450f, 62f), () => MostrarPestana(false));
            _pestanaPelea = Boton(centro, "PestanaPelea", "PELEA", "secondary", new Vector2(235f, 136f), new Vector2(450f, 62f), () => MostrarPestana(true));
            _rotuloElegido = Junta3UI.Texto("Elegido", centro, "", 22, claro, new Vector2(0f, 82f), new Vector2(960f, 34f));

            Junta3UI.Texto("RotuloTamano", centro, "Tamaño", 24, claro, new Vector2(-405f, 26f), new Vector2(140f, 40f));
            Boton(centro, "TamanoMenos", "-", "primary", new Vector2(-290f, 26f), new Vector2(84f, 66f), () => CambiarTamano(-0.1f));
            _textoTamano = Junta3UI.Texto("Tamano", centro, "", 26, Color.white, new Vector2(-200f, 26f), new Vector2(92f, 40f));
            Boton(centro, "TamanoMas", "+", "primary", new Vector2(-110f, 26f), new Vector2(84f, 66f), () => CambiarTamano(0.1f));
            Junta3UI.Texto("RotuloAlfa", centro, "Transparencia", 24, claro, new Vector2(60f, 26f), new Vector2(200f, 40f));
            Boton(centro, "AlfaMenos", "-", "primary", new Vector2(210f, 26f), new Vector2(84f, 66f), () => CambiarAlfa(-0.1f));
            _textoAlfa = Junta3UI.Texto("Alfa", centro, "", 26, Color.white, new Vector2(300f, 26f), new Vector2(92f, 40f));
            Boton(centro, "AlfaMas", "+", "primary", new Vector2(390f, 26f), new Vector2(84f, 66f), () => CambiarAlfa(0.1f));

            Boton(centro, "Chico", "CHICO", "secondary", new Vector2(-400f, -54f), new Vector2(160f, 62f), () => TamanoATodos(DisposicionControles.Chico));
            Boton(centro, "Normal", "NORMAL", "secondary", new Vector2(-228f, -54f), new Vector2(160f, 62f), () => TamanoATodos(DisposicionControles.Normal));
            Boton(centro, "Grande", "GRANDE", "secondary", new Vector2(-56f, -54f), new Vector2(160f, 62f), () => TamanoATodos(DisposicionControles.Grande));
            _textoZurdo = Boton(centro, "Zurdo", "ZURDO", "secondary", new Vector2(116f, -54f), new Vector2(160f, 62f), Espejar).GetComponentInChildren<Text>();
            var flotante = Boton(centro, "Flotante", "PAD FIJO", "secondary", new Vector2(345f, -54f), new Vector2(270f, 62f), () => { _flotante = !_flotante; Pintar(); });
            _botonFlotante = flotante.GetComponent<Button>();
            _textoFlotante = flotante.GetComponentInChildren<Text>();

            Boton(centro, "Restaurar", "RESTAURAR", "secondary", new Vector2(-330f, -136f), new Vector2(280f, 70f), Restaurar);
            Boton(centro, "Cancelar", "CANCELAR", "danger", new Vector2(0f, -136f), new Vector2(280f, 70f), () => Cerrar(false));
            _guardar = Boton(centro, "Guardar", "GUARDAR", "success", new Vector2(330f, -136f), new Vector2(280f, 70f), () => Cerrar(true)).GetComponent<Button>();
            _aviso = Junta3UI.Texto("Aviso", centro, "", 20, claro, new Vector2(0f, -204f), new Vector2(980f, 44f));
        }

        private static Image Boton(Transform padre, string nombre, string rotulo, string estilo, Vector2 lugar, Vector2 medida, Action accion) =>
            Junta3UI.Boton(nombre, padre, rotulo, estilo, lugar, medida, () => accion()).GetComponent<Image>();

        public void MostrarPestana(bool pelea)
        {
            _pelea = pelea;
            var grupo = Grupo;
            if (Array.IndexOf(grupo, _elegido) < 0) _elegido = grupo[0];
            EscalarComoElJuego();
            foreach (var vista in _vistas.Values) vista.gameObject.SetActive(false);
            foreach (IdControl id in grupo)
            {
                if (!_vistas.ContainsKey(id)) _vistas[id] = CrearVista(id);
                _vistas[id].gameObject.SetActive(true);
            }
            Canvas.ForceUpdateCanvases();
            Pintar();
        }

        private IdControl[] Grupo => _pelea ? DisposicionControles.DeLaPelea : DisposicionControles.DelRestaurante;

        /// <summary>El lienzo de los controles usa la misma escala que el del juego: así se ven del tamaño real.</summary>
        private void EscalarComoElJuego()
        {
            if (_pelea)
            {
                _escalaControles.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                _escalaControles.referenceResolution = new Vector2(1920f, 1080f);
                return;
            }
            var real = MobileTouchControlsUI.Instance != null ? MobileTouchControlsUI.Instance.GetComponentInParent<Canvas>(true) : null;
            var escala = real != null ? real.rootCanvas.GetComponent<CanvasScaler>() : null;
            bool sirve = escala != null && escala.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _escalaControles.screenMatchMode = sirve ? escala.screenMatchMode : CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _escalaControles.matchWidthOrHeight = sirve ? escala.matchWidthOrHeight : 0.5f;
            _escalaControles.referenceResolution = sirve ? escala.referenceResolution
                : new Vector2(1920f, 1080f) / MobileTouchControlsUI.EscalaInterfazMovil;
        }

        private RectTransform CrearVista(IdControl id)
        {
            var imagen = Junta3UI.Imagen("Control_" + id, _area, Dibujo(id), Color.white, Vector2.zero, Vector2.one * 100f);
            imagen.raycastTarget = true;
            var rt = imagen.rectTransform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            if (id == IdControl.Joystick || id == IdControl.Pad)
            {
                var perilla = Junta3UI.Imagen("Perilla", rt, Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_knob"), Color.white, Vector2.zero, Vector2.zero).rectTransform;
                perilla.anchorMin = Vector2.one * 0.27f;
                perilla.anchorMax = Vector2.one * 0.73f;
            }
            else if (id != IdControl.Accion)
            {
                var texto = Junta3UI.Texto("Texto", rt, DisposicionControles.Nombre(id).ToUpperInvariant(), 22, Color.white, Vector2.zero, Vector2.zero);
                texto.rectTransform.anchorMin = new Vector2(0f, 0.04f);
                texto.rectTransform.anchorMax = new Vector2(1f, 0.24f);
                Junta3UI.Contorno(texto, 3f);
            }
            imagen.gameObject.AddComponent<ControlArrastrable>().Preparar(this, id);
            return rt;
        }

        private static Sprite Dibujo(IdControl id)
        {
            switch (id)
            {
                case IdControl.Joystick:
                case IdControl.Pad: return Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_base");
                case IdControl.Accion: return Resources.Load<Sprite>("UI/Touch/ui_touch_action_button");
                case IdControl.Puno: return VsPiezas.Una("boton_puno");
                case IdControl.Patada: return VsPiezas.Una("boton_patada");
                case IdControl.Defensa: return VsPiezas.Una("boton_defensa");
                default: return VsPiezas.Una("boton_salto");
            }
        }

        private void Pintar()
        {
            _areaDibujada = _area.rect.size;
            Vector2 area = AreaDe(_pelea);
            foreach (IdControl id in Grupo)
            {
                var vista = _vistas[id];
                Rect lugar = DisposicionControles.Resolver(id, _borrador[id], area);
                vista.sizeDelta = lugar.size;
                vista.anchoredPosition = lugar.center;
                var color = Color.white;
                color.a = _borrador[id].Alfa;
                foreach (var grafico in vista.GetComponentsInChildren<Graphic>(true)) grafico.color = color;
                var borde = vista.GetComponent<Outline>();
                if (borde == null) borde = vista.gameObject.AddComponent<Outline>();
                borde.effectColor = new Color(1f, 0.8f, 0.2f, 1f);
                borde.effectDistance = new Vector2(7f, -7f);
                borde.useGraphicAlpha = false;
                borde.enabled = id == _elegido;
            }

            _rotuloElegido.text = "Elegido: " + DisposicionControles.Nombre(_elegido) + ". Arrástralo donde quieras.";
            _textoTamano.text = DisposicionControles.Porcentaje(_borrador[_elegido].Escala) + "%";
            _textoAlfa.text = DisposicionControles.Porcentaje(_borrador[_elegido].Alfa) + "%";
            _textoZurdo.text = _zurdo ? "DIESTRO" : "ZURDO";
            _botonFlotante.gameObject.SetActive(!_pelea);
            _textoFlotante.text = _flotante ? "PAD SIGUE EL DEDO" : "PAD FIJO";
            _pestanaRestaurante.color = _pelea ? new Color(0.65f, 0.6f, 0.55f) : Color.white;
            _pestanaPelea.color = _pelea ? Color.white : new Color(0.65f, 0.6f, 0.55f);
            Revisar();
        }

        /// <summary>No deja guardar si dos controles se tapan, en ninguna de las dos pestañas.</summary>
        private void Revisar()
        {
            // La otra pestaña se revisa con su propia medida de pantalla.
            bool mal = DisposicionControles.SeTapan(_borrador, Grupo, AreaDe(_pelea), out var uno, out var otro);
            if (!mal) mal = DisposicionControles.SeTapan(_borrador, _pelea ? DisposicionControles.DelRestaurante : DisposicionControles.DeLaPelea,
                AreaDe(!_pelea), out uno, out otro);
            _guardar.interactable = !mal;
            _aviso.text = mal ? $"{DisposicionControles.Nombre(uno)} y {DisposicionControles.Nombre(otro)} se tapan. Sepáralos para guardar." : "";
        }

        /// <summary>Medida del área donde van los controles de una pestaña.</summary>
        public Vector2 AreaDe(bool pelea)
        {
            if (pelea == _pelea && _area != null && _area.rect.width >= 200f && _area.rect.height >= 200f) return _area.rect.size;
            var real = MobileTouchControlsUI.Instance != null ? MobileTouchControlsUI.Instance.transform as RectTransform : null;
            if (!pelea && real != null && real.rect.width >= 200f && real.rect.height >= 200f) return real.rect.size;
            float escala = pelea ? Mathf.Min(Screen.width / 1920f, Screen.height / 1080f)
                : Mathf.Sqrt(Screen.width / 1536f * (Screen.height / 864f));
            Vector2 medida = new Vector2(Screen.safeArea.width, Screen.safeArea.height) / Mathf.Max(0.01f, escala);
            if (medida.x >= 200f && medida.y >= 200f) return medida;
            return pelea ? new Vector2(1920f, 1080f) : new Vector2(1536f, 864f);
        }

        public void Elegir(IdControl id)
        {
            _elegido = id;
            Pintar();
        }

        /// <summary>Deja el centro del control en un punto del área (desde abajo a la izquierda).</summary>
        public void Mover(IdControl id, Vector2 centro)
        {
            var ajuste = _borrador[id];
            Vector2 area = AreaDe(_pelea);
            float tamano = DisposicionControles.Resolver(id, ajuste, area).width;
            ajuste.Movido = true;
            ajuste.Fraccion = DisposicionControles.Fraccion(DisposicionControles.Limitar(centro, tamano, area), area);
            _borrador[id] = ajuste;
            Pintar();
        }

        public void CambiarTamano(float paso)
        {
            var ajuste = _borrador[_elegido];
            ajuste.Escala = Mathf.Clamp(Mathf.Round((ajuste.Escala + paso) * 10f) / 10f, DisposicionControles.EscalaMinima, DisposicionControles.EscalaMaxima);
            _borrador[_elegido] = ajuste;
            Pintar();
        }

        public void CambiarAlfa(float paso)
        {
            var ajuste = _borrador[_elegido];
            ajuste.Alfa = Mathf.Clamp(ajuste.Alfa + paso, DisposicionControles.AlfaMinima, DisposicionControles.AlfaMaxima);
            _borrador[_elegido] = ajuste;
            Pintar();
        }

        public void TamanoATodos(float escala)
        {
            foreach (IdControl id in Enum.GetValues(typeof(IdControl)))
            {
                var ajuste = _borrador[id];
                ajuste.Escala = escala;
                _borrador[id] = ajuste;
            }
            Pintar();
        }

        public void Espejar()
        {
            _zurdo = !_zurdo;
            foreach (IdControl id in DisposicionControles.DelRestaurante) _borrador[id] = DisposicionControles.Espejo(id, _borrador[id], AreaDe(false));
            foreach (IdControl id in DisposicionControles.DeLaPelea) _borrador[id] = DisposicionControles.Espejo(id, _borrador[id], AreaDe(true));
            Pintar();
        }

        public void Restaurar()
        {
            foreach (IdControl id in Enum.GetValues(typeof(IdControl))) _borrador[id] = DisposicionControles.DeFabrica(id);
            _zurdo = _flotante = false;
            Pintar();
        }

        private void GuardarBorrador()
        {
            foreach (var par in _borrador) DisposicionControles.Guardar(par.Key, par.Value);
            PlayerPrefs.SetInt(DisposicionControles.ClaveZurdo, _zurdo ? 1 : 0);
            PlayerPrefs.SetInt("TouchPad_IsFloating", _flotante ? 1 : 0);
            PlayerPrefs.Save();
            if (MobileTouchControlsUI.Instance != null) MobileTouchControlsUI.Instance.LoadPreferences();
        }
    }

    /// <summary>Un control de muestra: tocarlo lo elige y arrastrarlo lo mueve.</summary>
    public sealed class ControlArrastrable : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private MisControlesUI _menu;
        private IdControl _id;
        private Vector2 _agarre;

        public void Preparar(MisControlesUI menu, IdControl id)
        {
            _menu = menu;
            _id = id;
        }

        public void OnPointerDown(PointerEventData e)
        {
            _menu.Elegir(_id);
            if (EnElArea(e, out Vector2 punto)) _agarre = ((RectTransform)transform).anchoredPosition - punto;
        }

        public void OnDrag(PointerEventData e)
        {
            if (EnElArea(e, out Vector2 punto)) _menu.Mover(_id, punto + _agarre);
        }

        private bool EnElArea(PointerEventData e, out Vector2 punto)
        {
            var area = (RectTransform)transform.parent;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out punto)) return false;
            punto -= area.rect.min;
            return true;
        }
    }
}
