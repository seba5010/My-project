using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.Save
{
    /// <summary>
    /// Pantalla de elección entre la partida local y la de la nube, y avisos cortos
    /// cuando un envío falla. Usa los mismos sprites, fuentes y ayudas que el menú de pausa.
    /// </summary>
    public sealed class CloudSaveConflictUI : MonoBehaviour
    {
        private const float AvisoSegundos = 5f;
        private const int MinFont = 16;

        private static CloudSaveConflictUI _instance;

        private Canvas canvas;
        private GameObject ventana;
        private GameObject avisoRoot;
        private Text avisoTexto;
        private Text localResumen;
        private Text localFecha;
        private Text nubeResumen;
        private Text nubeFecha;
        private float avisoRestante;
        private bool construido;
        private GameObject correoPanel;
        private InputField correoInput;
        private InputField claveInput;
        private Text correoError;
        private bool soloCorreo;

        private Sprite woodSprite;
        private Sprite parchmentSprite;
        private Sprite primarySprite;
        private Sprite successSprite;
        private Sprite secondarySprite;
        private Sprite dangerSprite;

        public static bool EstaAbierta => _instance != null && _instance.ventana != null &&
                                           _instance.ventana.activeInHierarchy;

        private static CloudSaveConflictUI Obtener()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("CloudSaveConflictUI");
            _instance = go.AddComponent<CloudSaveConflictUI>();
            if (Application.isPlaying) DontDestroyOnLoad(go);
            _instance.Construir();
            return _instance;
        }

        public static void Mostrar(CloudSaveConflict conflicto)
        {
            if (conflicto == null) return;
            var ui = Obtener();
            ui.soloCorreo = false;
            ui.localResumen.text = conflicto.Local != null ? conflicto.Local.Resumen : "";
            ui.localFecha.text = "Fecha: " + (conflicto.Local != null ? conflicto.Local.FechaTexto : "");
            ui.nubeResumen.text = conflicto.Nube != null ? conflicto.Nube.Resumen : "";
            ui.nubeFecha.text = "Fecha: " + (conflicto.Nube != null ? conflicto.Nube.FechaTexto : "");
            if (ui.correoPanel != null) ui.correoPanel.SetActive(false);
            if (ui.claveInput != null) ui.claveInput.text = "";
            if (ui.correoError != null) ui.correoError.text = "";
            ui.ventana.SetActive(true);
            EscapeRouter.Register(ui, ui.Posponer);
            AsegurarEventSystem();
            UIInputFocusGuard.EnsureModalSelection(ui.ventana);
        }

        public static void MostrarLoginCorreo()
        {
            var ui = Obtener();
            ui.soloCorreo = true;
            if (ui.correoPanel != null) ui.correoPanel.SetActive(false);
            ui.ventana.SetActive(true);
            EscapeRouter.Register(ui, ui.CerrarCorreo);
            AsegurarEventSystem();
            ui.MostrarCorreo();
        }

        public static void Ocultar()
        {
            if (_instance == null || _instance.ventana == null) return;
            EscapeRouter.Unregister(_instance);
            if (_instance.claveInput != null) _instance.claveInput.text = "";
            if (_instance.correoError != null) _instance.correoError.text = "";
            if (_instance.correoPanel != null) _instance.correoPanel.SetActive(false);
            _instance.ventana.SetActive(false);
        }

        public static void MostrarAviso(string mensaje)
        {
            if (string.IsNullOrEmpty(mensaje)) return;
            var ui = Obtener();
            ui.avisoTexto.text = mensaje;
            ui.avisoRoot.SetActive(true);
            ui.avisoRestante = AvisoSegundos;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            if (avisoRestante > 0f)
            {
                avisoRestante -= Time.unscaledDeltaTime;
                if (avisoRestante <= 0f && avisoRoot != null) avisoRoot.SetActive(false);
            }
            if (ventana == null || !ventana.activeInHierarchy) return;

            if (correoPanel != null && correoPanel.activeInHierarchy)
            {
                if (EscapeRouter.WasConsumedThisFrame) return;
                if (UIInputFocusGuard.HandleEscapeForTextFocus()) return;
                if (EscapeRouter.IsBackOrEscapePressedThisFrame() ||
                    UIInputFocusGuard.IsGamepadBackPressed() || UIInputFocusGuard.IsGamepadStartPressed())
                {
                    EscapeRouter.ConsumeEscape();
                    CerrarCorreo();
                    return;
                }
                UIInputFocusGuard.EnsureModalSelection(correoPanel);
                UIInputFocusGuard.HandleDpadNavigation(correoPanel);
                return;
            }

            if (EscapeRouter.WasConsumedThisFrame) return;
            if (UIInputFocusGuard.HandleEscapeForTextFocus()) return;
            if (EscapeRouter.IsBackOrEscapePressedThisFrame() ||
                UIInputFocusGuard.IsGamepadBackPressed() || UIInputFocusGuard.IsGamepadStartPressed())
            {
                EscapeRouter.ConsumeEscape();
                Posponer();
                return;
            }
            UIInputFocusGuard.EnsureModalSelection(ventana);
            UIInputFocusGuard.HandleDpadNavigation(ventana);
        }

        private static void AsegurarEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            if (Application.isPlaying) DontDestroyOnLoad(go);
        }

        private static Sprite CargarSprite(string principal, string alternativa = null)
        {
            var s = Resources.Load<Sprite>(principal);
            if (s == null && !string.IsNullOrEmpty(alternativa))
                s = Resources.Load<Sprite>(alternativa);
            return s;
        }

        private void Construir()
        {
            if (construido) return;
            construido = true;

            woodSprite = CargarSprite("UI/Panels/ui_wood_panel_9slice", "UI/Panels/ui_panel_kitchen_menu");
            parchmentSprite = CargarSprite("UI/Panels/ui_parchment_9slice", "UI/Panels/ui_panel_parchment");
            primarySprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
            successSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice");
            secondarySprite = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            dangerSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice");

            var canvasGo = new GameObject("CloudCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 7000;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safe = new GameObject("CloudSafeArea", typeof(RectTransform));
            safe.transform.SetParent(canvasGo.transform, false);
            safe.AddComponent<SafeAreaFitter>();

            ventana = new GameObject("CloudConflictModal", typeof(RectTransform), typeof(Image));
            ventana.transform.SetParent(safe.transform, false);
            var modalRect = ventana.GetComponent<RectTransform>();
            modalRect.anchorMin = Vector2.zero;
            modalRect.anchorMax = Vector2.one;
            modalRect.offsetMin = Vector2.zero;
            modalRect.offsetMax = Vector2.zero;
            var blocker = ventana.GetComponent<Image>();
            blocker.color = new Color(0.04f, 0.03f, 0.02f, 0.74f);
            blocker.raycastTarget = true;

            var card = CrearPanel(ventana.transform, "CloudCard", woodSprite,
                UIDesignTheme.ColorWoodBase, new Vector2(980f, 700f), true);
            var inner = CrearPanel(card.transform, "CloudParchment", parchmentSprite,
                UIDesignTheme.ColorParchment, Vector2.zero, true);
            var innerRect = inner.GetComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(18f, 18f);
            innerRect.offsetMax = new Vector2(-18f, -18f);

            var titulo = CrearTexto(inner.transform, "Title", "Dos partidas distintas", 30,
                TextAnchor.MiddleCenter, UIDesignTheme.ColorTextDark);
            ColocarArriba(titulo.rectTransform, 14f, 58f);

            var subtitulo = CrearTexto(inner.transform, "Subtitle",
                "Elige la que quieres usar. La otra queda guardada.", 18,
                TextAnchor.MiddleCenter, new Color(0.44f, 0.28f, 0.16f));
            ColocarArriba(subtitulo.rectTransform, 68f, 40f);

            var fila = new GameObject("Partidas", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            fila.transform.SetParent(inner.transform, false);
            var filaRect = fila.GetComponent<RectTransform>();
            filaRect.anchorMin = Vector2.zero;
            filaRect.anchorMax = Vector2.one;
            filaRect.offsetMin = new Vector2(28f, 100f);
            filaRect.offsetMax = new Vector2(-28f, -120f);
            var hlg = fila.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            CrearTarjeta(fila.transform, "Local", "En este equipo", primarySprite,
                () => Elegir(false), out localResumen, out localFecha);
            CrearTarjeta(fila.transform, "Nube", "En la nube", successSprite,
                () => Elegir(true), out nubeResumen, out nubeFecha);

            var pie = new GameObject("Pie", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            pie.transform.SetParent(inner.transform, false);
            var pieRect = pie.GetComponent<RectTransform>();
            pieRect.anchorMin = new Vector2(0f, 0f);
            pieRect.anchorMax = new Vector2(1f, 0f);
            pieRect.pivot = new Vector2(0.5f, 0f);
            pieRect.offsetMin = new Vector2(28f, 18f);
            pieRect.offsetMax = new Vector2(-28f, 86f);
            var pieLayout = pie.GetComponent<HorizontalLayoutGroup>();
            pieLayout.spacing = 18f;
            pieLayout.childControlWidth = true;
            pieLayout.childControlHeight = true;
            pieLayout.childForceExpandWidth = true;
            pieLayout.childForceExpandHeight = false;
            CrearBoton(pie.transform, "BotonCorreo", "Entrar con correo", secondarySprite, MostrarCorreo);
            CrearBoton(pie.transform, "BotonGoogle", "Entrar con Google", secondarySprite, EntrarConGoogle);
            CrearBoton(pie.transform, "BotonAhoraNo", "Ahora no", dangerSprite, Posponer);

            avisoRoot = CrearPanel(safe.transform, "AvisoNube", woodSprite,
                UIDesignTheme.ColorWoodBase, new Vector2(760f, 76f), false);
            var avisoRect = avisoRoot.GetComponent<RectTransform>();
            avisoRect.anchorMin = new Vector2(0.5f, 0f);
            avisoRect.anchorMax = new Vector2(0.5f, 0f);
            avisoRect.pivot = new Vector2(0.5f, 0f);
            avisoRect.anchoredPosition = new Vector2(0f, 48f);
            avisoRoot.GetComponent<Image>().raycastTarget = false;
            var avisoInterior = CrearPanel(avisoRoot.transform, "AvisoPergamino", parchmentSprite,
                UIDesignTheme.ColorParchment, Vector2.zero, false);
            var avisoIntRect = avisoInterior.GetComponent<RectTransform>();
            avisoIntRect.anchorMin = Vector2.zero;
            avisoIntRect.anchorMax = Vector2.one;
            avisoIntRect.offsetMin = new Vector2(8f, 8f);
            avisoIntRect.offsetMax = new Vector2(-8f, -8f);
            avisoInterior.GetComponent<Image>().raycastTarget = false;
            avisoTexto = CrearTexto(avisoInterior.transform, "AvisoTexto", "", 18,
                TextAnchor.MiddleCenter, UIDesignTheme.ColorDanger);
            var avisoTextRect = avisoTexto.rectTransform;
            avisoTextRect.anchorMin = Vector2.zero;
            avisoTextRect.anchorMax = Vector2.one;
            avisoTextRect.offsetMin = new Vector2(12f, 2f);
            avisoTextRect.offsetMax = new Vector2(-12f, -2f);

            ConstruirCorreoPanel(inner.transform);

            avisoRoot.SetActive(false);
            ventana.SetActive(false);
        }

        private static void ColocarArriba(RectTransform rect, float desplazamientoY, float alto)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, alto);
            rect.anchoredPosition = new Vector2(0f, -desplazamientoY);
        }

        private static GameObject CrearPanel(Transform parent, string nombre, Sprite sprite,
            Color colorFallback, Vector2 tamano, bool raycast)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = tamano;
            rect.anchoredPosition = Vector2.zero;
            var img = go.GetComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = colorFallback;
            }
            img.raycastTarget = raycast;
            return go;
        }

        private void CrearTarjeta(Transform parent, string nombre, string titulo, Sprite sprite,
            UnityEngine.Events.UnityAction alElegir, out Text resumen, out Text fecha)
        {
            var tarjeta = new GameObject(nombre, typeof(RectTransform), typeof(Image),
                typeof(VerticalLayoutGroup), typeof(LayoutElement));
            tarjeta.transform.SetParent(parent, false);
            var le = tarjeta.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minWidth = 320f;
            var img = tarjeta.GetComponent<Image>();
            if (parchmentSprite != null)
            {
                img.sprite = parchmentSprite;
                img.type = Image.Type.Sliced;
                img.color = new Color(0.96f, 0.92f, 0.82f, 1f);
            }
            else img.color = UIDesignTheme.ColorParchment;

            var layout = tarjeta.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(22, 22, 22, 22);
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            CrearTexto(tarjeta.transform, "Titulo", titulo, 22,
                TextAnchor.MiddleCenter, UIDesignTheme.ColorTextDark);
            resumen = CrearTexto(tarjeta.transform, "Resumen", "", 20,
                TextAnchor.MiddleCenter, UIDesignTheme.ColorTextDark);
            fecha = CrearTexto(tarjeta.transform, "Fecha", "", 18,
                TextAnchor.MiddleCenter, new Color(0.42f, 0.28f, 0.16f));
            CrearTexto(tarjeta.transform, "Nota", "La otra se guarda como copia.", MinFont,
                TextAnchor.MiddleCenter, new Color(0.42f, 0.28f, 0.16f));
            CrearBoton(tarjeta.transform, "Usar", "Usar esta", sprite, alElegir);
        }

        private static Text CrearTexto(Transform parent, string nombre, string texto, int tamano,
            TextAnchor alineacion, Color color)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(txt, Mathf.Max(MinFont, tamano), color, true);
            txt.text = texto ?? "";
            txt.alignment = alineacion;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            return txt;
        }

        private static void CrearBoton(Transform parent, string nombre, string rotulo,
            Sprite sprite, UnityEngine.Events.UnityAction alClic)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image),
                typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = Mathf.Max(UIDesignTheme.MinButtonHeight, 56f);
            le.preferredHeight = 56f;
            le.flexibleWidth = 1f;
            var img = go.GetComponent<Image>();
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else img.color = UIDesignTheme.ColorWoodBase;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(alClic);
            UIFontHelper.SetupButton(btn, 1.04f, 0.96f);

            var txt = CrearTexto(go.transform, "Label", rotulo, 20,
                TextAnchor.MiddleCenter, UIDesignTheme.TextOn(sprite));
            var txtRect = txt.rectTransform;
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(8f, 2f);
            txtRect.offsetMax = new Vector2(-8f, -2f);
        }

        private void Elegir(bool usarNube)
        {
            var ctrl = CloudSaveController.ExistingInstance;
            if (ctrl == null) { Ocultar(); return; }
            ctrl.ResolverConflicto(usarNube);
        }

        private void Posponer()
        {
            var ctrl = CloudSaveController.ExistingInstance;
            if (ctrl != null) ctrl.PosponerConflicto();
            Ocultar();
        }

        private void ConstruirCorreoPanel(Transform parent)
        {
            correoPanel = CrearPanel(parent, "CorreoPanel", parchmentSprite,
                UIDesignTheme.ColorParchment, Vector2.zero, true);
            var rect = correoPanel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 12f);
            rect.offsetMax = new Vector2(-12f, -12f);

            var layout = correoPanel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 20, 20);
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var titulo = CrearTexto(correoPanel.transform, "TituloCorreo", "Entrar con correo", 28,
                TextAnchor.MiddleCenter, UIDesignTheme.ColorTextDark);
            titulo.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

            CrearEtiquetaCampo("Correo");
            correoInput = CrearCampoEntrada("CorreoInput", false, "tu@correo.cl");

            CrearEtiquetaCampo("Clave");
            claveInput = CrearCampoEntrada("ClaveInput", true, "Tu clave");

            correoError = CrearTexto(correoPanel.transform, "CorreoError", "", 18,
                TextAnchor.MiddleCenter, UIDesignTheme.ColorDanger);
            correoError.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;

            var nota = CrearTexto(correoPanel.transform, "NotaClave",
                "Anota tu clave: por ahora no se puede recuperar.", 18,
                TextAnchor.MiddleCenter, new Color(0.42f, 0.28f, 0.16f));
            nota.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;

            var fila = new GameObject("CorreoBotones", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            fila.transform.SetParent(correoPanel.transform, false);
            fila.GetComponent<LayoutElement>().preferredHeight = 64f;
            var hlg = fila.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleCenter;

            CrearBoton(fila.transform, "BtnEntrarCorreo", "Entrar", primarySprite, () => EnviarCorreo(false));
            CrearBoton(fila.transform, "BtnCrearCorreo", "Crear cuenta", successSprite, () => EnviarCorreo(true));
            CrearBoton(fila.transform, "BtnVolverCorreo", "Volver", dangerSprite, CerrarCorreo);

            correoPanel.SetActive(false);
        }

        private void CrearEtiquetaCampo(string texto)
        {
            var lbl = CrearTexto(correoPanel.transform, "Lbl" + texto, texto, 18,
                TextAnchor.MiddleLeft, UIDesignTheme.ColorTextDark);
            lbl.gameObject.AddComponent<LayoutElement>().preferredHeight = 24f;
        }

        private InputField CrearCampoEntrada(string nombre, bool clave, string placeholder)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(InputField), typeof(LayoutElement));
            go.transform.SetParent(correoPanel.transform, false);
            go.GetComponent<LayoutElement>().preferredHeight = 56f;
            var img = go.GetComponent<Image>();
            if (secondarySprite != null)
            {
                img.sprite = secondarySprite;
                img.type = Image.Type.Sliced;
                img.color = new Color(0.98f, 0.96f, 0.90f, 1f);
            }
            else
            {
                img.color = new Color(0.96f, 0.93f, 0.86f, 1f);
            }

            var textoGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            textoGo.transform.SetParent(go.transform, false);
            var textoRect = textoGo.GetComponent<RectTransform>();
            textoRect.anchorMin = Vector2.zero;
            textoRect.anchorMax = Vector2.one;
            textoRect.offsetMin = new Vector2(14f, 6f);
            textoRect.offsetMax = new Vector2(-14f, -6f);
            var texto = textoGo.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(texto, 18, UIDesignTheme.ColorTextDark, false);
            texto.alignment = TextAnchor.MiddleLeft;
            texto.horizontalOverflow = HorizontalWrapMode.Overflow;
            texto.verticalOverflow = VerticalWrapMode.Overflow;
            texto.supportRichText = false;

            var phGo = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
            phGo.transform.SetParent(go.transform, false);
            var phRect = phGo.GetComponent<RectTransform>();
            phRect.anchorMin = Vector2.zero;
            phRect.anchorMax = Vector2.one;
            phRect.offsetMin = new Vector2(14f, 6f);
            phRect.offsetMax = new Vector2(-14f, -6f);
            var ph = phGo.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(ph, 18, new Color(0.45f, 0.36f, 0.28f, 0.75f), false);
            ph.text = placeholder;
            ph.alignment = TextAnchor.MiddleLeft;
            ph.horizontalOverflow = HorizontalWrapMode.Overflow;
            ph.verticalOverflow = VerticalWrapMode.Overflow;
            ph.supportRichText = false;

            var input = go.GetComponent<InputField>();
            input.textComponent = texto;
            input.placeholder = ph;
            input.lineType = InputField.LineType.SingleLine;
            input.contentType = clave ? InputField.ContentType.Password : InputField.ContentType.EmailAddress;
            input.keyboardType = clave ? TouchScreenKeyboardType.Default : TouchScreenKeyboardType.EmailAddress;
            input.characterLimit = clave ? 128 : 254;
            return input;
        }

        private void MostrarCorreo()
        {
            if (correoPanel == null) return;
            if (correoError != null) correoError.text = "";
            correoPanel.SetActive(true);
            if (correoInput != null)
            {
                correoInput.text = "";
                correoInput.ActivateInputField();
            }
            if (claveInput != null) claveInput.text = "";
            UIInputFocusGuard.EnsureModalSelection(correoPanel);
        }

        private void CerrarCorreo()
        {
            if (claveInput != null) claveInput.text = "";
            if (correoError != null) correoError.text = "";
            if (correoPanel != null) correoPanel.SetActive(false);
            if (soloCorreo)
            {
                soloCorreo = false;
                Ocultar();
                return;
            }
            if (ventana != null) UIInputFocusGuard.EnsureModalSelection(ventana);
        }

        private void EnviarCorreo(bool crear)
        {
            var ctrl = CloudSaveController.ExistingInstance;
            if (ctrl == null) { if (correoError != null) correoError.text = "No se pudo conectar."; return; }

            string correo = correoInput != null ? (correoInput.text ?? "").Trim() : "";
            string clave = claveInput != null ? (claveInput.text ?? "") : "";
            if (string.IsNullOrEmpty(correo) || string.IsNullOrEmpty(clave))
            {
                if (correoError != null) correoError.text = "Escribe tu correo y tu clave.";
                return;
            }

            string url = CloudSaveClient.ObtenerUrlBase();
            if (!CloudSaveLogic.EsDireccionSeguraParaClave(url))
            {
                if (correoError != null) correoError.text = "Este servidor no es seguro para escribir tu clave.";
                return;
            }

            if (correoError != null) correoError.text = crear ? "Creando cuenta..." : "Entrando...";
            if (claveInput != null) claveInput.text = "";
            _ = EnviarCorreoAsync(ctrl, correo, clave, crear);
        }

        private async System.Threading.Tasks.Task EnviarCorreoAsync(CloudSaveController ctrl, string correo, string clave, bool crear)
        {
            string mensajeError = null;
            System.Action<string> capturar = m => mensajeError = m;
            CloudSaveClient.Aviso += capturar;
            try
            {
                await ctrl.EntrarConCorreoAsync(correo, clave, crear);
                if (correoPanel != null && correoPanel.activeInHierarchy && correoError != null)
                    correoError.text = string.IsNullOrEmpty(mensajeError) ? "No se pudo entrar. Revisa tus datos." : mensajeError;
            }
            catch (System.Exception)
            {
                if (correoPanel != null && correoPanel.activeInHierarchy && correoError != null)
                    correoError.text = "No se pudo entrar. Revisa tu conexión.";
            }
            finally
            {
                CloudSaveClient.Aviso -= capturar;
            }
        }

        private void EntrarConGoogle()
        {
            var ctrl = CloudSaveController.ExistingInstance;
            if (ctrl != null) _ = ctrl.EntrarConGoogleAsync();
        }
    }
}
