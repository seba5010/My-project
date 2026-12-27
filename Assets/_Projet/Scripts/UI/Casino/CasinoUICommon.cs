using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Casino;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.UI.Casino
{
    /// <summary>
    /// Utilidades compartidas para las pantallas del casino: canvas 1920x1080 con SafeArea,
    /// sprites opcionales sin cuadros blancos, pago seguro sin repetir y aviso al cerrar.
    /// </summary>
    public static class CasinoUICommon
    {
        private static Sprite _circulo;
        private static Sprite _moneda;

        public static Sprite CirculoSuave
        {
            get
            {
                if (_circulo != null) return _circulo;
                const int lado = 32;
                var tex = new Texture2D(lado, lado, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.DontSave
                };
                for (int y = 0; y < lado; y++)
                {
                    for (int x = 0; x < lado; x++)
                    {
                        float dx = (x + 0.5f) / lado * 2f - 1f;
                        float dy = (y + 0.5f) / lado * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01((1f - d) * 4f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
                _circulo = Sprite.Create(tex, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                _circulo.hideFlags = HideFlags.DontSave;
                return _circulo;
            }
        }

        public static Sprite IconoMoneda
        {
            get
            {
                if (_moneda != null) return _moneda;
                _moneda = Resources.Load<Sprite>("UI/Icons/ui_icon_coin_3d")
                    ?? Resources.Load<Sprite>("UI/Icons/ui_icon_star_3d")
                    ?? CirculoSuave;
                return _moneda;
            }
        }

        public static Sprite CargarOpcional(string rutaResources)
        {
            return string.IsNullOrEmpty(rutaResources) ? null : Resources.Load<Sprite>(rutaResources);
        }

        public static Canvas CrearCanvasCasino(string nombre, out RectTransform safeRoot)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(SafeAreaFitter));
            safeGo.transform.SetParent(go.transform, false);
            safeRoot = safeGo.GetComponent<RectTransform>();
            safeRoot.anchorMin = Vector2.zero;
            safeRoot.anchorMax = Vector2.one;
            safeRoot.offsetMin = Vector2.zero;
            safeRoot.offsetMax = Vector2.zero;

            return canvas;
        }

        public static Image CrearPanel(string nombre, Transform padre, string spriteRuta, Color colorFallback, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            var img = go.GetComponent<Image>();
            var sp = CargarOpcional(spriteRuta);
            if (sp != null)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.sprite = CirculoSuave;
                img.type = Image.Type.Sliced;
                img.color = colorFallback;
            }
            img.raycastTarget = false;
            return img;
        }

        public static Button CrearBotonCerrar(Transform padre, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-24f, -24f);
            rt.sizeDelta = new Vector2(68f, 68f);

            var img = go.GetComponent<Image>();
            var sp = CargarOpcional("UI/Buttons/ui_button_danger_9slice");
            if (sp != null)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.sprite = CirculoSuave;
                img.color = UIDesignTheme.ColorDanger;
            }
            img.raycastTarget = true;

            var lblGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGo.transform.SetParent(rt, false);
            var lblRt = (RectTransform)lblGo.transform;
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = Vector2.zero;
            lblRt.offsetMax = Vector2.zero;

            var txt = lblGo.GetComponent<Text>();
            txt.text = "X";
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            UIFontHelper.ApplyCozyStyle(txt, 28, UIDesignTheme.ColorTextLight, addShadow: true);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(onClick);
            UIFontHelper.SetupButton(btn, 1.06f, 0.94f, playSound: true);
            go.transform.SetAsLastSibling();
            return btn;
        }

        public static void PagarPremioSinDuplicar(int premio)
        {
            if (premio <= 0) return;
            CasinoLimites.Actual.RegistrarPremio(premio);
            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.SettleDeferredIncome(premio);
            }
        }

        public static void MostrarResumenAlCerrarSiJugo()
        {
            var lim = CasinoLimites.Actual;
            if (lim.GastadoHoy <= 0) return;
            string gastado = ChileanCurrency.Format(lim.GastadoHoy);
            string ganado = ChileanCurrency.Format(lim.GanadoHoy);
            InteriorLocalInteraccion.MostrarGloboExterno($"Hoy gastaste {gastado} y ganaste {ganado}", 4.5f);
        }

        public static void TocarSonido(float tono = 1f)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayTouchPop(0.55f, tono);
        }

        public static void TocarMoneda()
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayCoin();
        }
    }
}
