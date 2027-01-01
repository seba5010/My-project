using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Environment;
using VillaDelChef.Interaction;
using VillaDelChef.UI;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Puntos oficiales de taxis amarillos y colectivos negros junto a la vereda de la Plaza
    /// Gabriela Mistral, siempre en la calzada circundante y nunca dentro de la plaza (R24):
    /// - Taxis: calle Gabriela Mistral, pista pegada a la plaza, alrededor de x = 79.
    /// - Colectivos: calle Arturo Prat, pista pegada a la plaza, alrededor de y = 14.
    /// </summary>
    public sealed class ParaderosCiudad : MonoBehaviour
    {
        public static ParaderosCiudad Instance { get; private set; }

        // Rectángulo protegido de la Plaza Gabriela Mistral (R24)
        public const float PlazaMinX = 26f;
        public const float PlazaMaxX = 86f;
        public const float PlazaMinY = 2f;
        public const float PlazaMaxY = 52f;

        // Punto de taxis en Gabriela Mistral (pista sur pegada a la plaza, Y = 55.5 - 1.25 = 54.25)
        public static readonly Vector2 PuntoTaxisPosicion = new Vector2(79f, 54.25f);
        public static readonly Vector2[] TaxisEstacionadosPosiciones =
        {
            new Vector2(79f, 54.25f),
            new Vector2(75f, 54.25f),
            new Vector2(71f, 54.25f)
        };
        public static readonly Vector2 LetreroTaxisPosicion = new Vector2(79f, 52.4f);

        // Punto de colectivos en Arturo Prat (pista oeste pegada a la plaza, X = 89.5 - 1.25 = 88.25)
        public static readonly Vector2 PuntoColectivosPosicion = new Vector2(88.25f, 14f);
        public static readonly Vector2[] ColectivosEstacionadosPosiciones =
        {
            new Vector2(88.25f, 14f), // Línea 1
            new Vector2(88.25f, 18f)  // Línea 2
        };
        public static readonly Vector2 LetreroColectivosPosicion = new Vector2(86.4f, 14f);

        private readonly List<VehiculoCiudad> _vehiculosEstacionados = new List<VehiculoCiudad>(6);

        // Menú de destino directo para el primer taxi de la fila
        private Canvas _taxiMenuCanvas;
        private GameObject _taxiMenuPanel;
        private RectTransform _taxiMenuList;
        private InputField _taxiSearchInput;
        private string _taxiSearchQuery = string.Empty;
        private bool _taxiMenuAbierto;

        public bool MenuTaxiAbierto => _taxiMenuAbierto && _taxiMenuPanel != null && _taxiMenuPanel.activeInHierarchy;

        private void Update() => ProcesarAtras();

        /// <summary>Atrás cierra la lista de destinos, salvo que el teléfono esté encima.</summary>
        public bool ProcesarAtras(bool? pulsado = null)
        {
            if (!MenuTaxiAbierto || UIInputFocusGuard.IsPhoneBlockingWorld || !UIInputFocusGuard.TomarAtras(pulsado)) return false;
            CerrarMenuTaxiDirecto();
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
            SceneManager.sceneLoaded += OnStaticSceneLoaded;
        }

        public static bool DebeInstalarEnEscena(string nombreEscena)
        {
            return CiudadSecciones.EsEscenaCiudad(nombreEscena);
        }

        private static void OnStaticSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (DebeInstalarEnEscena(scene.name))
                EnsureInstalledInScene(scene);
        }

        public static ParaderosCiudad EnsureInstalled()
        {
            Scene target = ResolverEscenaCiudadCargada();
            return EnsureInstalledInScene(target);
        }

        private static Scene ResolverEscenaCiudadCargada()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s.isLoaded && DebeInstalarEnEscena(s.name))
                    return s;
            }
            return SceneManager.GetActiveScene();
        }

        private static ParaderosCiudad EnsureInstalledInScene(Scene targetScene)
        {
            if (Instance != null)
            {
                MoverAEscenaCiudad(Instance.gameObject, targetScene);
                return Instance;
            }

            var existing = FindAnyObjectByType<ParaderosCiudad>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                MoverAEscenaCiudad(existing.gameObject, targetScene);
                return existing;
            }

            var go = new GameObject("[ParaderosCiudad]");
            MoverAEscenaCiudad(go, targetScene);
            Instance = go.AddComponent<ParaderosCiudad>();
            return Instance;
        }

        private static void MoverAEscenaCiudad(GameObject go, Scene targetScene)
        {
            if (go == null || !targetScene.IsValid() || !targetScene.isLoaded) return;
            if (DebeInstalarEnEscena(targetScene.name) && go.scene != targetScene)
                SceneManager.MoveGameObjectToScene(go, targetScene);
        }

        public static bool EstaEnPlaza(Vector2 pos)
        {
            return pos.x >= PlazaMinX && pos.x <= PlazaMaxX && pos.y >= PlazaMinY && pos.y <= PlazaMaxY;
        }

        /// <summary>
        /// Devuelve true si la posición cae en la franja reservada para los taxis o colectivos estacionados.
        /// </summary>
        public static bool EstaEnZonaParadero(Vector2 pos)
        {
            bool enTaxis = pos.x >= 69.5f && pos.x <= 81.5f && pos.y >= 53.0f && pos.y <= 55.5f;
            bool enColectivos = pos.x >= 87.0f && pos.x <= 89.5f && pos.y >= 12.5f && pos.y <= 20.0f;
            return enTaxis || enColectivos;
        }

        /// <summary>
        /// Desplazamiento lateral suave para que el tráfico esquive la fila estacionada sin atascarse.
        /// </summary>
        public static Vector2 DesvioLateralSiEnParadero(Vector2 pos, Vector2 dir)
        {
            if (pos.x >= 67.5f && pos.x <= 83.0f && pos.y >= 53.0f && pos.y <= 55.2f && dir.x > 0.2f)
                return new Vector2(0f, 1.5f);

            if (pos.x >= 87.2f && pos.x <= 89.4f && pos.y >= 10.5f && pos.y <= 21.5f && dir.y < -0.2f)
                return new Vector2(1.5f, 0f);

            return Vector2.zero;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ConstruirPuntosYLetreros();
            ConstruirMenuTaxiDirecto();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            EscapeRouter.Unregister(this);
        }

        private void ConstruirPuntosYLetreros()
        {
            // 1. Letreros (solo visibles si existe el sprite en Resources/Vehiculos)
            CrearLetrero("Letrero_Taxis", "Vehiculos/letrero_taxis", LetreroTaxisPosicion);
            CrearLetrero("Letrero_Colectivos", "Vehiculos/letrero_colectivos", LetreroColectivosPosicion);

            // 2. Fila de 3 taxis amarillos en Gabriela Mistral (el primero es interactuable sin llamar)
            for (int i = 0; i < TaxisEstacionadosPosiciones.Length; i++)
            {
                Vector2 pos = TaxisEstacionadosPosiciones[i];
                var veh = CrearVehiculoEstacionado($"Taxi_Plaza_{i + 1}", "taxi", pos, Vector2.right);
                if (i == 0)
                {
                    var inter = veh.gameObject.AddComponent<ParaderoVehiculoInteractable>();
                    inter.ConfigurarTaxi(this);
                }
            }

            // 3. Fila de 2 colectivos negros en Arturo Prat (uno por línea)
            for (int i = 0; i < ColectivosEstacionadosPosiciones.Length; i++)
            {
                int linea = i + 1;
                Vector2 pos = ColectivosEstacionadosPosiciones[i];
                var veh = CrearVehiculoEstacionado($"Colectivo_Plaza_L{linea}", "colectivo", pos, Vector2.down);
                veh.LineaColectivo = linea;
                var inter = veh.gameObject.AddComponent<ParaderoVehiculoInteractable>();
                inter.ConfigurarColectivo(this, linea);
            }
        }

        private void CrearLetrero(string nombre, string resourcePath, Vector2 pos)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            Sprite sp = Resources.Load<Sprite>(resourcePath);
            if (sp != null)
            {
                sr.sprite = sp;
                sr.enabled = true;
                sr.sortingOrder = PlayerController.GetDepthSortingOrder(pos.y);
            }
            else
            {
                sr.enabled = false;
            }
        }

        private VehiculoCiudad CrearVehiculoEstacionado(string nombre, string id, Vector2 pos, Vector2 dir)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform, false);
            var veh = go.AddComponent<VehiculoCiudad>();
            veh.EstablecerEstacionadoEnParadero(true);
            veh.Configurar(id, new[] { pos }, 1f);
            veh.ForzarDireccionVisual(dir);
            _vehiculosEstacionados.Add(veh);
            return veh;
        }

        public void AbrirMenuTaxiDirecto()
        {
            if (ViajeCiudad.ViajeEnCurso) return;
            if (!FastTravelStop.IsUnlockedByTutorial())
            {
                if (HUDController.Instance != null)
                    HUDController.Instance.ShowNotification(FastTravelStop.TutorialLockedMessage, 3f);
                return;
            }

            if (EconomyManager.Instance != null && !EconomyManager.Instance.HasCoins(ChileEconomyPrices.TarifaTaxiClp))
            {
                if (HUDController.Instance != null)
                    HUDController.Instance.ShowNotification($"Necesitas {ChileanCurrency.Format(ChileEconomyPrices.TarifaTaxiClp)} CLP para tomar el taxi.", 3f);
                return;
            }

            if (_taxiMenuPanel == null) return;
            _taxiMenuAbierto = true;
            _taxiSearchQuery = string.Empty;
            if (_taxiSearchInput != null)
                _taxiSearchInput.SetTextWithoutNotify(string.Empty);
            RefrescarListaDestinosTaxi();
            _taxiMenuPanel.SetActive(true);
            EscapeRouter.Register(this, CerrarMenuTaxiDirecto);
            UIInputFocusGuard.EnsureModalSelection(_taxiMenuPanel);
        }

        public void AbrirMenuColectivoDirecto(int linea)
        {
            TraficoCiudad trafico = TraficoCiudad.EnsureInstalled();
            if (trafico != null)
                trafico.AbrirMenuColectivoParaLinea(linea);
        }

        public void CerrarMenuTaxiDirecto()
        {
            if (!_taxiMenuAbierto) return;
            _taxiMenuAbierto = false;
            EscapeRouter.Unregister(this);
            if (_taxiMenuPanel != null)
                _taxiMenuPanel.SetActive(false);
        }

        private void RefrescarListaDestinosTaxi()
        {
            if (_taxiMenuList == null) return;
            for (int i = _taxiMenuList.childCount - 1; i >= 0; i--)
                Destroy(_taxiMenuList.GetChild(i).gameObject);

            GuiaCiudad.AsegurarInicializado();
            string q = GuiaCiudad.SinTildes(_taxiSearchQuery);
            var destinos = GuiaCiudad.Destinos;
            int mostrados = 0;

            for (int i = 0; i < destinos.Count && mostrados < 25; i++)
            {
                GuiaCiudad.DestinoCiudad d = destinos[i];
                if (!TraficoCiudad.EsDestinoDentroDeCiudad(d)) continue;
                if (!string.IsNullOrEmpty(q) &&
                    !GuiaCiudad.SinTildes(d.Nombre).Contains(q) &&
                    !GuiaCiudad.SinTildes(d.TipoLegible).Contains(q))
                    continue;

                mostrados++;
                GuiaCiudad.DestinoCiudad capturado = d;
                CrearBoton(_taxiMenuList, $"{d.Nombre} ({d.TipoLegible})", new Color(0.16f, 0.45f, 0.25f, 1f), () =>
                {
                    CerrarMenuTaxiDirecto();
                    ViajeCiudad.IniciarViaje(capturado.Nombre, capturado.PuertaMundo, ChileEconomyPrices.TarifaTaxiClp);
                }, Color.white);
            }
        }

        private void ConstruirMenuTaxiDirecto()
        {
            var canvasGo = new GameObject("ParaderoTaxiMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _taxiMenuCanvas = canvasGo.GetComponent<Canvas>();
            _taxiMenuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _taxiMenuCanvas.sortingOrder = 125;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Sprite parchment = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice")
                ?? Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice");
            Sprite woodFrame = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice")
                ?? Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice");
            Sprite cardSp = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice") ?? parchment;

            _taxiMenuPanel = new GameObject("TaxiParaderoPanel", typeof(RectTransform), typeof(Image));
            _taxiMenuPanel.transform.SetParent(canvasGo.transform, false);
            var rt = _taxiMenuPanel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(480f, 540f);
            var pImg = _taxiMenuPanel.GetComponent<Image>();
            if (parchment != null)
            {
                pImg.sprite = parchment;
                pImg.type = Image.Type.Sliced;
            }
            pImg.color = new Color(0.98f, 0.95f, 0.86f, 0.99f);

            if (woodFrame != null)
            {
                var borderObj = new GameObject("WoodBorder", typeof(RectTransform), typeof(Image));
                borderObj.transform.SetParent(_taxiMenuPanel.transform, false);
                borderObj.AddComponent<LayoutElement>().ignoreLayout = true;
                var brt = borderObj.GetComponent<RectTransform>();
                brt.anchorMin = Vector2.zero;
                brt.anchorMax = Vector2.one;
                brt.offsetMin = new Vector2(-3f, -3f);
                brt.offsetMax = new Vector2(3f, 3f);
                var bImg = borderObj.GetComponent<Image>();
                bImg.sprite = woodFrame;
                bImg.type = Image.Type.Sliced;
                bImg.fillCenter = false;
                bImg.pixelsPerUnitMultiplier = 2.5f;
                bImg.color = new Color(0.55f, 0.34f, 0.16f, 0.98f);
                bImg.raycastTarget = false;
                borderObj.transform.SetAsFirstSibling();
            }

            var vlg = _taxiMenuPanel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 20, 18);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(_taxiMenuPanel.transform, false);
            titleGo.AddComponent<LayoutElement>().minHeight = 36f;
            var title = titleGo.GetComponent<Text>();
            title.font = UIFontHelper.GetCozyFont();
            title.fontSize = 20;
            title.fontStyle = FontStyle.Bold;
            title.color = new Color(0.14f, 0.09f, 0.04f, 1f);
            title.alignment = TextAnchor.MiddleCenter;
            title.text = $"Taxi en la Plaza · {ChileanCurrency.Format(ChileEconomyPrices.TarifaTaxiClp)}";
            title.raycastTarget = false;

            // Buscador
            var searchGo = new GameObject("SearchRow", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            searchGo.transform.SetParent(_taxiMenuPanel.transform, false);
            searchGo.GetComponent<LayoutElement>().minHeight = 46f;
            var sImg = searchGo.GetComponent<Image>();
            if (cardSp != null)
            {
                sImg.sprite = cardSp;
                sImg.type = Image.Type.Sliced;
            }
            sImg.color = Color.white;
            _taxiSearchInput = searchGo.AddComponent<InputField>();

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(searchGo.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 4f);
            trt.offsetMax = new Vector2(-12f, -4f);
            var txt = txtGo.GetComponent<Text>();
            txt.font = UIFontHelper.GetCozyFont();
            txt.fontSize = 18;
            txt.color = new Color(0.14f, 0.09f, 0.04f, 1f);
            txt.alignment = TextAnchor.MiddleLeft;
            txt.raycastTarget = false;

            var phGo = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
            phGo.transform.SetParent(searchGo.transform, false);
            var prt = phGo.GetComponent<RectTransform>();
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(12f, 4f);
            prt.offsetMax = new Vector2(-12f, -4f);
            var ph = phGo.GetComponent<Text>();
            ph.font = UIFontHelper.GetCozyFont();
            ph.fontSize = 18;
            ph.color = new Color(0.45f, 0.38f, 0.30f, 0.85f);
            ph.alignment = TextAnchor.MiddleLeft;
            ph.text = "Buscar destino...";
            ph.raycastTarget = false;

            _taxiSearchInput.textComponent = txt;
            _taxiSearchInput.placeholder = ph;
            _taxiSearchInput.onValueChanged.AddListener(v =>
            {
                string next = v != null ? v.Trim() : string.Empty;
                if (!string.Equals(next, _taxiSearchQuery, StringComparison.Ordinal))
                {
                    _taxiSearchQuery = next;
                    RefrescarListaDestinosTaxi();
                }
            });

            // ScrollRect para la lista
            var scrollGo = new GameObject("Scroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask), typeof(LayoutElement));
            scrollGo.transform.SetParent(_taxiMenuPanel.transform, false);
            scrollGo.GetComponent<LayoutElement>().flexibleHeight = 1f;
            scrollGo.GetComponent<LayoutElement>().minHeight = 280f;
            var scImg = scrollGo.GetComponent<Image>();
            if (cardSp != null)
            {
                scImg.sprite = cardSp;
                scImg.type = Image.Type.Sliced;
            }
            scImg.color = new Color(0.95f, 0.91f, 0.82f, 0.75f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = true;

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(scrollGo.transform, false);
            _taxiMenuList = contentGo.GetComponent<RectTransform>();
            _taxiMenuList.anchorMin = new Vector2(0f, 1f);
            _taxiMenuList.anchorMax = new Vector2(1f, 1f);
            _taxiMenuList.pivot = new Vector2(0.5f, 1f);
            var clg = contentGo.AddComponent<VerticalLayoutGroup>();
            clg.spacing = 6f;
            clg.padding = new RectOffset(6, 6, 6, 6);
            clg.childControlWidth = true;
            clg.childControlHeight = true;
            clg.childForceExpandWidth = true;
            clg.childForceExpandHeight = false;
            contentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var sr = scrollGo.GetComponent<ScrollRect>();
            sr.content = _taxiMenuList;
            sr.horizontal = false;
            sr.vertical = true;
            sr.scrollSensitivity = 25f;

            // Botón cerrar visible arriba a la derecha
            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            closeGo.transform.SetParent(_taxiMenuPanel.transform, false);
            closeGo.GetComponent<LayoutElement>().ignoreLayout = true;
            var crt = closeGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.sizeDelta = new Vector2(44f, 44f);
            crt.anchoredPosition = new Vector2(-10f, -10f);
            var cImg = closeGo.GetComponent<Image>();
            Sprite danger = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice")
                ?? Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger");
            if (danger != null)
            {
                cImg.sprite = danger;
                cImg.type = Image.Type.Sliced;
            }
            cImg.color = new Color(0.88f, 0.24f, 0.20f, 1f);
            var cBtn = closeGo.GetComponent<Button>();
            cBtn.targetGraphic = cImg;
            cBtn.onClick.AddListener(CerrarMenuTaxiDirecto);
            var cxGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            cxGo.transform.SetParent(closeGo.transform, false);
            var cxRt = cxGo.GetComponent<RectTransform>();
            cxRt.anchorMin = Vector2.zero;
            cxRt.anchorMax = Vector2.one;
            cxRt.offsetMin = Vector2.zero;
            cxRt.offsetMax = Vector2.zero;
            var cxTxt = cxGo.GetComponent<Text>();
            cxTxt.font = UIFontHelper.GetCozyFont();
            cxTxt.text = "✕";
            cxTxt.fontSize = 20;
            cxTxt.fontStyle = FontStyle.Bold;
            cxTxt.color = Color.white;
            cxTxt.alignment = TextAnchor.MiddleCenter;
            cxTxt.raycastTarget = false;
            closeGo.transform.SetAsLastSibling();

            _taxiMenuPanel.SetActive(false);
        }

        private static void CrearBoton(Transform parent, string label, Color bg, Action onClick, Color? textColor = null)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = 44f;
            le.preferredHeight = 44f;

            var img = go.GetComponent<Image>();
            Sprite btnSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice")
                ?? Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
            }
            img.color = bg;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 4f);
            trt.offsetMax = new Vector2(-12f, -4f);

            var txt = txtGo.GetComponent<Text>();
            txt.font = UIFontHelper.GetCozyFont();
            txt.fontSize = 18;
            txt.fontStyle = FontStyle.Bold;
            txt.color = textColor ?? new Color(0.14f, 0.09f, 0.04f, 1f);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;
            txt.raycastTarget = false;
        }
    }

    /// <summary>
    /// Componente de interacción para el primer taxi y los colectivos estacionados en la plaza.
    /// </summary>
    public sealed class ParaderoVehiculoInteractable : MonoBehaviour, IInteractable
    {
        private ParaderosCiudad _owner;
        private bool _esTaxi;
        private int _lineaColectivo;

        public string InteractionPrompt => _esTaxi
            ? $"Tomar taxi ({ChileanCurrency.Format(ChileEconomyPrices.TarifaTaxiClp)})"
            : $"Tomar coleto Línea {_lineaColectivo} ({ChileanCurrency.Format(ChileEconomyPrices.TarifaColectivoClp)})";

        public bool CanInteract => isActiveAndEnabled && !ViajeCiudad.ViajeEnCurso;

        public void ConfigurarTaxi(ParaderosCiudad owner)
        {
            _owner = owner;
            _esTaxi = true;
            _lineaColectivo = 0;
        }

        public void ConfigurarColectivo(ParaderosCiudad owner, int linea)
        {
            _owner = owner;
            _esTaxi = false;
            _lineaColectivo = linea;
        }

        public void Interact()
        {
            if (_owner == null || !CanInteract) return;
            if (_esTaxi)
                _owner.AbrirMenuTaxiDirecto();
            else
                _owner.AbrirMenuColectivoDirecto(_lineaColectivo);
        }

        private void OnMouseDown()
        {
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera) return;
            PlayerController player = PlayerController.Instance;
            if (player != null && Vector2.Distance(player.transform.position, transform.position) <= 6f)
                Interact();
        }
    }
}
