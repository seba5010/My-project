using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Network.Modes;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Menú para elegir entre Duelo Completo, Solo Conecta 3 o Pura Pelea antes de empezar o abrir sala.
    /// Cada tarjeta muestra su modo jugándose de verdad en una ventana.
    /// </summary>
    public sealed class ElegirModoVsUI : MonoBehaviour
    {
        private static readonly Color Dorado = new Color(1f, 0.83f, 0.42f);
        private static readonly Color Tinta = new Color(0.24f, 0.13f, 0.07f);
        private static readonly Vector2 MedidaTarjeta = new Vector2(500f, 690f), MedidaVentana = new Vector2(430f, 270f);

        public static ElegirModoVsUI Activa { get; private set; }

        private sealed class Tarjeta
        {
            public RectTransform Rect;
            public Image Brillo, Filo, Sombra;
            public Button Jugar;
            public string Consejo;
            public float X, Crece;
        }

        private readonly List<Tarjeta> _tarjetas = new List<Tarjeta>();
        private Action<ModoVs> _alElegir;
        private RectTransform _titulo;
        private Text _consejo;
        private int _elegida;
        private float _edad;

        public static ElegirModoVsUI Abrir(string titulo, Action<ModoVs> alElegir)
        {
            if (Activa != null) return Activa;

            var go = new GameObject("ElegirModoVs_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 890;
            var escala = go.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920f, 1080f);
            escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var ui = go.AddComponent<ElegirModoVsUI>();
            Activa = ui;
            ui._alElegir = alElegir;
            ui.Dibujar(string.IsNullOrEmpty(titulo) ? "¿CÓMO QUIERES JUGAR?" : titulo);
            EscapeRouter.Register(ui, ui.Cerrar);
            return ui;
        }

        private void Dibujar(string titulo)
        {
            var raiz = (RectTransform)transform;
            FondoVs.Crear(raiz, 0.62f).GetComponent<Image>().raycastTarget = true;

            var cartel = Junta3UI.Imagen("CartelTitulo", raiz, VsPiezas.Una("cartel_anuncio"), Color.white, new Vector2(0f, 442f), new Vector2(1240f, 170f));
            _titulo = cartel.rectTransform;
            var enc = Junta3UI.Texto("Titulo", _titulo, titulo, 62, Dorado, new Vector2(0f, 4f), new Vector2(1000f, 90f));
            enc.resizeTextForBestFit = true;
            enc.resizeTextMinSize = 34;
            enc.resizeTextMaxSize = 62;
            Junta3UI.Contorno(enc, 4f);

            var pareja = PeleaDemo.Pareja();
            var v = Agregar(-560f, ModoVs.Completo, "DUELO COMPLETO", new Color(0.80f, 0.42f, 0.06f), "primary", "2 rondas de tablero y,\nsi empatan, ¡a los golpes!",
                new[] { "3 rondas", "4 minutos", "Ranking" }, "Vende más que el rival en las 2 rondas. Si quedan iguales, rompen los tableros y pelean.");
            TableroDemo.Crear(v, new Vector2(-150f, 0f), 54f, 11);
            // La mitad de la pelea va cortada en diagonal por encima del tablero.
            var corte = Junta3UI.Imagen("Corte", v, null, Color.white, new Vector2(180f, 0f), new Vector2(330f, 520f));
            corte.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            corte.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var derecho = new GameObject("Derecho", typeof(RectTransform)).GetComponent<RectTransform>();
            derecho.SetParent(corte.transform, false);
            derecho.localRotation = Quaternion.Euler(0f, 0f, 12f);
            Junta3UI.Imagen("Cocina", derecho, VsPiezas.Una("fondo_cocina"), Color.white, new Vector2(-60f, 45f), new Vector2(842f, 400f));
            PeleaDemo.Crear(derecho, new Vector2(-32f, -30f), 165f, 60f, pareja);
            var filo = Junta3UI.Imagen("FiloCorte", v, null, Dorado, new Vector2(17f, 0f), new Vector2(9f, 520f));
            filo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            Junta3UI.Contorno(Junta3UI.Texto("VS", v, "VS", 78, Dorado, new Vector2(17f, 82f), new Vector2(220f, 110f)), 5f);

            v = Agregar(0f, ModoVs.SoloConecta3, "SOLO CONECTA 3", new Color(0.17f, 0.47f, 0.20f), "success", "Junta platillos iguales, también\nen diagonal, y véndelos.",
                new[] { "3 rondas", "90 s cada una", "Sin pelea" }, "Al mejor de 3 rondas. Mientras más juntes de una vez, más vendes; las cadenas dejan propina.");
            TableroDemo.Crear(v, Vector2.zero, 66f, 29);

            v = Agregar(560f, ModoVs.SoloPelea, "PURA PELEA", new Color(0.68f, 0.14f, 0.10f), "danger", "Directo a los combos,\nsin tableros.",
                new[] { "3 asaltos", "60 s cada uno", "Combos" }, "Al mejor de 3 asaltos. Puño, patada, salto y defensa: encadénalos para armar combos.");
            Junta3UI.Imagen("Cocina", v, VsPiezas.Una("fondo_cocina"), Color.white, new Vector2(0f, 62f), new Vector2(1010f, 480f));
            PeleaDemo.Crear(v, new Vector2(0f, -28f), 205f, 105f, pareja);

            var pie = Junta3UI.Placa("Consejo", raiz, new Color(0.10f, 0.05f, 0.04f, 0.88f), new Vector2(-30f, -472f), new Vector2(1100f, 76f));
            _consejo = Junta3UI.Texto("Texto", pie.rectTransform, "", 28, new Color(1f, 0.95f, 0.82f), Vector2.zero, new Vector2(1050f, 60f));
            _consejo.resizeTextForBestFit = true;
            _consejo.resizeTextMinSize = 20;
            _consejo.resizeTextMaxSize = 28;
            var volver = Junta3UI.Boton("Volver", raiz, "VOLVER", "secondary", new Vector2(-735f, -472f), new Vector2(260f, 84f), Cerrar);
            volver.GetComponentInChildren<Text>().fontSize = 28;
            var escuela = Junta3UI.Boton("EscuelaBtn", raiz, "APRENDER A PELEAR", "primary", new Vector2(705f, -472f), new Vector2(320f, 84f), () => EscuelaPelea.Abrir());
            var rotEscuela = escuela.GetComponentInChildren<Text>();
            rotEscuela.resizeTextForBestFit = true;
            rotEscuela.resizeTextMinSize = 18;
            rotEscuela.resizeTextMaxSize = 26;

            Destacar(0);
            Colocar();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(_tarjetas[0].Jugar.gameObject);
        }

        /// <summary>Arma la tarjeta y devuelve la ventana donde se dibuja su escena.</summary>
        private RectTransform Agregar(float x, ModoVs modo, string nombre, Color color, string estilo, string desc, string[] fichas, string consejo)
        {
            int indice = _tarjetas.Count;
            var t = new Tarjeta { X = x, Consejo = consejo };
            t.Rect = new GameObject("Tarjeta_" + modo, typeof(RectTransform)).GetComponent<RectTransform>();
            t.Rect.SetParent(transform, false);
            t.Rect.sizeDelta = MedidaTarjeta;
            t.Brillo = Junta3UI.Imagen("Brillo", t.Rect, VsEfectos.Brillo, Color.clear, Vector2.zero, MedidaTarjeta * 1.55f);
            t.Sombra = Junta3UI.Placa("Sombra", t.Rect, new Color(0f, 0f, 0f, 0.5f), new Vector2(12f, -16f), MedidaTarjeta);
            t.Filo = Junta3UI.Placa("Filo", t.Rect, Dorado, Vector2.zero, MedidaTarjeta + Vector2.one * 14f);
            var panel = Junta3UI.Imagen("Panel", t.Rect, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, MedidaTarjeta);
            if (panel.sprite != null) panel.type = Image.Type.Sliced;
            panel.raycastTarget = true;
            panel.gameObject.AddComponent<Apuntado>().Al = () => Destacar(indice);

            var cinta = Junta3UI.Placa("Cinta", t.Rect, color, new Vector2(0f, 286f), new Vector2(462f, 84f));
            Junta3UI.Imagen("Luz", cinta.rectTransform, null, new Color(1f, 1f, 1f, 0.16f), new Vector2(0f, 19f), new Vector2(436f, 30f));
            var tNombre = Junta3UI.Texto("Nombre", cinta.rectTransform, nombre, 42, Color.white, new Vector2(0f, 1f), new Vector2(430f, 66f));
            tNombre.resizeTextForBestFit = true;
            tNombre.resizeTextMinSize = 24;
            tNombre.resizeTextMaxSize = 42;
            Junta3UI.Contorno(tNombre, 3f);

            Junta3UI.Placa("MarcoVentana", t.Rect, Tinta, new Vector2(0f, 98f), MedidaVentana + Vector2.one * 20f);
            Junta3UI.Placa("CantoVentana", t.Rect, Dorado, new Vector2(0f, 98f), MedidaVentana + Vector2.one * 10f);
            var ventana = Junta3UI.Imagen("Ventana", t.Rect, null, new Color(0.16f, 0.10f, 0.07f), new Vector2(0f, 98f), MedidaVentana);
            ventana.gameObject.AddComponent<RectMask2D>();

            var tDesc = Junta3UI.Texto("Desc", t.Rect, desc, 28, Tinta, new Vector2(0f, -92f), new Vector2(430f, 78f));
            tDesc.resizeTextForBestFit = true;
            tDesc.resizeTextMinSize = 20;
            tDesc.resizeTextMaxSize = 28;

            for (int i = 0; i < fichas.Length; i++)
            {
                var ficha = Junta3UI.Placa("Dato", t.Rect, Color.Lerp(color, Color.black, 0.25f), new Vector2((i - 1) * 146f, -166f), new Vector2(140f, 48f));
                var texto = Junta3UI.Texto("Texto", ficha.rectTransform, fichas[i], 21, Color.white, Vector2.zero, new Vector2(130f, 40f));
                texto.resizeTextForBestFit = true;
                texto.resizeTextMinSize = 15;
                texto.resizeTextMaxSize = 21;
            }

            t.Jugar = Junta3UI.Boton("Jugar_" + modo, t.Rect, "JUGAR", estilo, new Vector2(0f, -255f), new Vector2(400f, 100f), () => Elegir(modo));
            var rotulo = t.Jugar.GetComponentInChildren<Text>();
            rotulo.fontSize = 40;
            Junta3UI.Contorno(rotulo, 3f);
            t.Jugar.gameObject.AddComponent<Apuntado>().Al = () => Destacar(indice);
            _tarjetas.Add(t);
            return ventana.rectTransform;
        }

        /// <summary>Avisa cuando el puntero, el teclado o el mando llegan a este elemento.</summary>
        private sealed class Apuntado : MonoBehaviour, IPointerEnterHandler, ISelectHandler
        {
            public Action Al;
            public void OnPointerEnter(PointerEventData e) => Al?.Invoke();
            public void OnSelect(BaseEventData e) => Al?.Invoke();
        }

        private void Destacar(int indice)
        {
            if (indice >= _tarjetas.Count || (_elegida == indice && _consejo.text.Length > 0)) return;
            _elegida = indice;
            _consejo.text = _tarjetas[indice].Consejo;
            _tarjetas[indice].Rect.SetAsLastSibling();
        }

        /// <summary>Las tarjetas entran de a una desde abajo; la elegida crece y brilla.</summary>
        private void Colocar()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), ahora = Time.unscaledTime;
            float baja = 1f - Mathf.Pow(1f - Mathf.Clamp01(_edad / 0.35f), 3f);
            _titulo.anchoredPosition = new Vector2(0f, Mathf.Lerp(680f, 442f, baja));
            for (int i = 0; i < _tarjetas.Count; i++)
            {
                var t = _tarjetas[i];
                bool elegida = i == _elegida;
                float llega = Mathf.Clamp01((_edad - 0.08f * i) / 0.42f), rebote = 1f + 2.2f * Mathf.Pow(llega - 1f, 3f) + 1.2f * Mathf.Pow(llega - 1f, 2f);
                t.Crece = Mathf.MoveTowards(t.Crece, elegida ? 1f : 0f, dt * 6f);
                t.Rect.anchoredPosition = new Vector2(t.X, Mathf.LerpUnclamped(-1150f, -28f, rebote) + 8f * t.Crece);
                t.Rect.localScale = Vector3.one * Mathf.Lerp(0.95f, 1.04f, Mathf.SmoothStep(0f, 1f, t.Crece));
                float late = 0.8f + 0.2f * Mathf.Sin(ahora * 5f);
                t.Brillo.color = new Color(1f, 0.78f, 0.30f, 0.75f * t.Crece * late);
                t.Filo.color = Color.Lerp(new Color(0.42f, 0.25f, 0.13f), Color.Lerp(Dorado, Color.white, 0.4f * late), t.Crece);
            }
        }

        private void Elegir(ModoVs modo)
        {
            Junta3UI.Efecto("choque", 0.6f);
            var cb = _alElegir;
            Cerrar();
            if (modo == ModoVs.SoloConecta3) cb?.Invoke(modo);
            else EscuelaPelea.PreguntarSiHaceFalta(() => cb?.Invoke(modo));
        }

        private void Cerrar()
        {
            if (Activa != this) return;
            Activa = null;
            EscapeRouter.Unregister(this);
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        private void Update()
        {
            if (EscuelaPelea.Abierta || EscuelaPelea.PreguntaAbierta) return;
            if (!PauseMenuUI.IsPaused && !EscapeRouter.WasConsumedThisFrame && EscapeRouter.IsBackOrEscapePressedThisFrame())
            {
                EscapeRouter.ConsumeEscape();
                Cerrar();
                return;
            }
            _edad += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Colocar();
            UIInputFocusGuard.HandleDpadNavigation(gameObject);
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            if (Activa == this) Activa = null;
        }
    }
}
