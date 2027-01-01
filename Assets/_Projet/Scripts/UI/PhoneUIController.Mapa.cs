using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.URBAN;
using VillaDelChef.UI.MainMenu;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VillaDelChef.UI
{
    public partial class PhoneUIController
    {
        private static readonly Color MapActionOchre = new Color(0.62f, 0.35f, 0.08f);
        private static readonly Color MapRouteColor = new Color(0.11f, 0.70f, 0.86f, 0.96f);
        private static readonly Color MapButtonCream = new Color(0.96f, 0.92f, 0.82f, 0.98f);
        private static readonly Color MapButtonBorder = new Color(0.42f, 0.26f, 0.13f, 1f);
        private static readonly Color MapButtonText = new Color(0.36f, 0.22f, 0.10f, 1f);
        private const float MapMinZoom = 1.0f;
        private const float MapMaxZoom = 8.0f;

        [Serializable]
        public class PhoneCityMapJson
        {
            public List<PhoneCityPoiDto> pois = new List<PhoneCityPoiDto>();
            public List<PhoneCityRoadDto> roads = new List<PhoneCityRoadDto>();
            public List<PhoneCityRiverDto> rivers = new List<PhoneCityRiverDto>();
            public List<PhoneCityHillDto> hills = new List<PhoneCityHillDto>();
            public List<PhoneCityHillDto> cerros = new List<PhoneCityHillDto>();
        }

        [Serializable]
        public class PhoneCityPoiDto
        {
            public string id;
            public string name;
            public string category;
            public string status;
            public float x;
            public float y;
        }

        [Serializable]
        public class PhoneCityRoadDto
        {
            public string id;
            public string name;
            public string kind;
            public List<PhoneCityRoadSegDto> segments = new List<PhoneCityRoadSegDto>();
        }

        [Serializable]
        public class PhoneCityRoadSegDto
        {
            public PhoneCityVecDto a;
            public PhoneCityVecDto b;
        }

        [Serializable]
        public class PhoneCityVecDto
        {
            public float x;
            public float y;
        }

        [Serializable]
        public class PhoneCityRiverDto
        {
            public string name;
            public List<PhoneCityVecDto> points = new List<PhoneCityVecDto>();
        }

        [Serializable]
        public class PhoneCityHillDto
        {
            public string name;
            public float x;
            public float y;
            public float radius;
        }

        private readonly struct StreetLabelSpec
        {
            public readonly string Name;
            public readonly Vector2 WorldPos;
            public readonly bool Vertical;
            public readonly int Priority;

            public StreetLabelSpec(string name, Vector2 worldPos, bool vertical = false, int priority = 2)
            {
                Name = name;
                WorldPos = worldPos;
                Vertical = vertical;
                Priority = priority;
            }
        }

        private sealed class MapViewportPinBinding
        {
            public RectTransform Rect;
            public Vector2 NormPos;
            /// <summary>Superficies (fondo foto): crecen y se mueven con el mapa.</summary>
            public bool EsArea;
            public Vector2 NormMin;
            public Vector2 NormMax;
            public bool IsStreetLabel;
            public int Priority;
            public bool IsEdgeIndicator;
            public Vector2 ActualWorld;
        }

        private sealed class MapViewportInputHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IScrollHandler
        {
            public PhoneUIController Owner;
            private Vector2 _lastPointerPos;
            private Vector2 _viewportSize;

            private void LateUpdate()
            {
                if (Owner == null || Owner._activeMapViewport != transform) return;
                var size = Owner._activeMapViewport.rect.size;
                if (size == _viewportSize || size.x < 10f || size.y < 10f) return;
                _viewportSize = size;
                Owner.ClampMapPan();
                Owner.UpdateMapViewportLive(false);
            }

            public void OnBeginDrag(PointerEventData eventData)
            {
                _lastPointerPos = eventData.position;
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (Owner == null) return;
                RectTransform rt = transform as RectTransform;
                if (rt == null) return;

                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, eventData.position, eventData.pressEventCamera, out var current) ||
                    !RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, _lastPointerPos, eventData.pressEventCamera, out var previous)) return;
                Vector2 delta = current - previous;
                _lastPointerPos = eventData.position;

                Vector2 visible = Owner.GetVisibleNormSize(rt);
                float w = Mathf.Max(40f, rt.rect.width * (1f / Mathf.Max(0.0001f, visible.x)));
                float h = Mathf.Max(40f, rt.rect.height * (1f / Mathf.Max(0.0001f, visible.y)));
                Owner._mapPanNorm -= new Vector2(delta.x / w, delta.y / h);
                Owner.ClampMapPan();
                Owner.UpdateMapViewportLive(false);
            }

            public void OnScroll(PointerEventData eventData)
            {
                if (Owner == null) return;
                float prevZoom = Owner._mapZoom;
                Owner._mapZoom = Mathf.Clamp(Owner._mapZoom + eventData.scrollDelta.y * 0.25f, MapMinZoom, MapMaxZoom);
                Owner.ClampMapPan();
                bool clusterChanged = (prevZoom < 2.2f) != (Owner._mapZoom < 2.2f);
                Owner.UpdateMapViewportLive(clusterChanged);
            }

            private void Update()
            {
                if (Owner == null || !Owner.opened || Owner.currentView != View.Mapa) return;

                bool changed = false;
                bool clusterChanged = false;

                // Pellizco tactil de dos dedos
#if ENABLE_INPUT_SYSTEM
                var ts = Touchscreen.current;
                if (ts != null && ts.touches.Count >= 2 &&
                    ts.touches[0].press.isPressed && ts.touches[1].press.isPressed)
                {
                    Vector2 p0 = ts.touches[0].position.ReadValue();
                    Vector2 p1 = ts.touches[1].position.ReadValue();
                    Vector2 d0 = ts.touches[0].delta.ReadValue();
                    Vector2 d1 = ts.touches[1].delta.ReadValue();
                    float prevDist = Vector2.Distance(p0 - d0, p1 - d1);
                    float curDist = Vector2.Distance(p0, p1);
                    if (Mathf.Abs(curDist - prevDist) > 0.5f)
                    {
                        float prevZoom = Owner._mapZoom;
                        Owner._mapZoom = Mathf.Clamp(Owner._mapZoom + (curDist - prevDist) * 0.008f, MapMinZoom, MapMaxZoom);
                        clusterChanged |= (prevZoom < 2.2f) != (Owner._mapZoom < 2.2f);
                        changed = true;
                    }
                }

                // Mando: stick para mover y gatillos para acercar/alejar
                var pad = Gamepad.current;
                if (pad != null)
                {
                    Vector2 stick = pad.rightStick.ReadValue();
                    if (stick.sqrMagnitude < 0.04f) stick = pad.leftStick.ReadValue();
                    if (stick.sqrMagnitude > 0.04f)
                    {
                        float speed = 0.65f / Mathf.Max(1f, Owner._mapZoom);
                        Owner._mapPanNorm += stick * (speed * Time.unscaledDeltaTime);
                        changed = true;
                    }

                    float zoomDelta = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                    if (Mathf.Abs(zoomDelta) > 0.1f)
                    {
                        float prevZoom = Owner._mapZoom;
                        Owner._mapZoom = Mathf.Clamp(Owner._mapZoom + zoomDelta * 1.4f * Time.unscaledDeltaTime, MapMinZoom, MapMaxZoom);
                        clusterChanged |= (prevZoom < 2.2f) != (Owner._mapZoom < 2.2f);
                        changed = true;
                    }
                }
#endif
                if (changed) Owner.ClampMapPan();
                if (changed || clusterChanged) Owner.UpdateMapViewportLive(clusterChanged);
            }
        }

        private PhoneCityMapJson _cachedCityMap;
        private string _activeMapCategoryFilter = "todos";
        private string _mapSearchQuery = string.Empty;
        private float _mapZoom = 1.0f;
        private Vector2 _mapPanNorm = new Vector2(0.5f, 0.5f);
        private bool _mapOpenedOnce;
        private string _selectedDestinationId = string.Empty;
        private bool _mapExpanded;

        private Sprite _mapSolidSprite;
        private Sprite _mapCircleSprite;
        private Sprite _mapPlayerArrowSprite;
        private Texture2D _mapPhotoTexture;

        private VicunaRoadVectorGraphic _activeRoadGraphic;
        private RectTransform _activeMapViewport;
        private RectTransform _activePlayerArrowRt;
        private readonly List<MapViewportPinBinding> _activeMapBindings = new List<MapViewportPinBinding>(96);
        private float _mapMinX, _mapSpanX, _mapMinY, _mapSpanY;

        public int MapRenderedPoiCount { get; private set; }
        public int MapRenderedRoadSegmentCount { get; private set; }

        private sealed class CityGateTabVisibility : MonoBehaviour
        {
            private void OnEnable()
            {
                if (!CityAccessConfig.IsCityAccessAllowed(out _))
                    gameObject.SetActive(false);
            }
        }

        internal void ResetMapExpanded()
        {
            if (!_mapExpanded) return;
            _mapExpanded = false;
            if (panel != null)
                ApplySafeArea();
        }

        public void SetMapExpanded(bool expanded)
        {
            if (_mapExpanded == expanded) return;
            _mapExpanded = expanded;
            ApplySafeArea();
        }

        private void BuildQuickMapTab()
        {
            if (phoneCanvas == null || mapTab != null) return;
            mapTab = NewUIObject("MapQuickTab", phoneCanvas.transform).GetComponent<RectTransform>();
            bool isMobile = MobileTouchControlsUI.IsMobilePlatform();
            AnchorBottomRight(mapTab, 114f, 40f, new Vector2(isMobile ? -149f : -24f, isMobile ? TabBottom : TabBottom + TabHeight + 8f));

            Image tabImg = mapTab.gameObject.AddComponent<Image>();
            tabImg.sprite = (LoadSprite("UI/HUD/ui_badge_pill_wood") is var spriteRef && spriteRef != null ? spriteRef
                         : LoadSprite("UI/Buttons/ui_button_secondary_9slice"));
            if (tabImg.sprite != null) tabImg.type = Image.Type.Sliced;
            tabImg.color = new Color(0.95f, 0.90f, 0.78f, 0.96f);

            Button tabBtn = mapTab.gameObject.AddComponent<Button>();
            tabBtn.targetGraphic = tabImg;
            ApplyButtonColors(tabBtn);
            tabBtn.onClick.AddListener(() => OpenToView(View.Mapa));

            JuicyButton juice = mapTab.gameObject.AddComponent<JuicyButton>();
            juice.Configure(1.05f, 0.94f, true);

            HorizontalLayoutGroup hlg = mapTab.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 4, 4);
            hlg.spacing = 6;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;

            Sprite icon = (LoadSprite("Urban/Vicuna2026/Marcadores/marcador_espacio_publico") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                       : LoadSprite("UI/Icons/ui_icon_star_3d"));
            if (icon != null)
            {
                RectTransform iRt = NewUIObject("MapIcon", mapTab).GetComponent<RectTransform>();
                iRt.sizeDelta = new Vector2(22f, 22f);
                Image iImg = iRt.gameObject.AddComponent<Image>();
                iImg.sprite = icon;
                iImg.preserveAspect = true;
                iImg.raycastTarget = false;
            }

            RectTransform tRt = NewUIObject("Label", mapTab).GetComponent<RectTransform>();
            tRt.sizeDelta = new Vector2(64f, 28f);
            Text txt = tRt.gameObject.AddComponent<Text>();
            txt.font = uiFont;
            txt.text = "MAPA";
            txt.fontSize = 16;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.22f, 0.14f, 0.08f, 1f);
            txt.raycastTarget = false;

            mapTab.gameObject.AddComponent<CityGateTabVisibility>();
            mapTab.gameObject.SetActive(!IsBuildModeBlocked && CityAccessConfig.IsCityAccessAllowed(out _));
        }

        public void ShowMapa()
        {
            if (screenContent == null) EnsureUIBuilt();
            EnsureMapFallbackSprites();
            EnsureCityMapLoaded();
            GuiaCiudad.AsegurarInicializado();

            bool inCity = CiudadSecciones.EsEscenaCiudad(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            bool cityLocked = !inCity && !CityAccessConfig.IsCityAccessAllowed(out _);
            BeginScreen(View.Mapa, cityLocked ? "MAPA (VISTA PREVIA)" : "MAPA DE VICUÑA");

            PlayerController player = PlayerController.Instance != null
                ? PlayerController.Instance
                : FindAnyObjectByType<PlayerController>();
            Vector2 playerWorld = ResolvePlayerCityWorldPosition(player);

            ComputeCityMapBounds(out _mapMinX, out float maxX, out _mapMinY, out float maxY);
            _mapSpanX = Mathf.Max(1f, maxX - _mapMinX);
            _mapSpanY = Mathf.Max(1f, maxY - _mapMinY);

            if (!_mapOpenedOnce)
            {
                _mapOpenedOnce = true;
                _mapPanNorm = new Vector2(0.5f, 0.5f);
                _mapZoom = 1.0f;
                ClampMapPan();
            }

            if (cityLocked)
            {
                RectTransform previewCard = AddCard("MapPreviewBanner", 54, new Color(0.98f, 0.91f, 0.74f, 1f));
                Text previewTxt = AddFullText(previewCard, "Vista previa · La ciudad se abrirá más adelante.", 16, TextAnchor.MiddleCenter, GoldenTitle, true);
                previewTxt.raycastTarget = false;
            }

            BuildMapSummaryCard(playerWorld);
            BuildMapSearchRow();
            CreateScrollableMapFilterRow("MapFiltersScrollRow", new[]
            {
                ("todos", "Todos"),
                ("patrimonio", "Patrimonio"),
                ("gastronomia", "Comida"),
                ("comercio_servicios", "Comercio"),
                ("alojamiento", "Alojamiento"),
                ("educacion", "Educación"),
                ("equipamiento", "Servicios"),
                ("espacio_publico", "Plaza")
            });

            BuildInteractiveMapViewport(player, playerWorld);
            BuildSelectedDestinationCard(playerWorld, cityLocked);

            AddLabel(screenContent, "LUGARES Y TIENDAS", 16, TextAnchor.MiddleLeft, DarkText, true, 24);
            BuildDirectoryList(playerWorld, cityLocked);
        }

        private void BuildMapSummaryCard(Vector2 playerWorld)
        {
            RectTransform infoCard = AddCard("MapSummaryCard", 78, ScreenCreamColor);
            VerticalLayoutGroup ivlg = infoCard.gameObject.AddComponent<VerticalLayoutGroup>();
            ivlg.padding = new RectOffset(12, 12, 8, 8);
            ivlg.spacing = 2;
            ivlg.childControlWidth = true;
            ivlg.childControlHeight = true;
            ivlg.childForceExpandWidth = true;
            ivlg.childForceExpandHeight = false;
            AjustarTarjetaAlContenido(infoCard, 78f);

            if (GuiaCiudad.GuiaActiva && GuiaCiudad.DestinoActual != null)
            {
                float dist = GuiaCiudad.CalcularDistanciaRestante(playerWorld);
                int cuadras = GuiaCiudad.CalcularCuadras(dist);
                string tiempo = GuiaCiudad.FormatearTiempoCaminando(dist);
                Text l1 = AddLabel(infoCard, $"Ruta activa: {GuiaCiudad.DestinoActual.Nombre}", 16, TextAnchor.MiddleLeft, EmeraldGreen, true, 24);
                l1.horizontalOverflow = HorizontalWrapMode.Wrap;
                l1.verticalOverflow = VerticalWrapMode.Overflow;
                LayoutElement l1Le = l1.GetComponent<LayoutElement>();
                if (l1Le != null) l1Le.preferredHeight = -1f;
                Text l2 = AddLabel(infoCard, $"{tiempo} · {GuiaCiudad.FormatearCuadras(cuadras)}", 16, TextAnchor.MiddleLeft, DarkText, false, 22);
                l2.horizontalOverflow = HorizontalWrapMode.Wrap;
                l2.verticalOverflow = VerticalWrapMode.Overflow;
                LayoutElement l2Le = l2.GetComponent<LayoutElement>();
                if (l2Le != null) l2Le.preferredHeight = -1f;
            }
            else
            {
                CiudadSecciones.SeccionInfo sec = CiudadSecciones.SeccionEn(playerWorld);
                string secNombre = sec != null ? sec.NombreVisible : "Centro de Vicuña";
                int totalPois = _cachedCityMap != null && _cachedCityMap.pois != null ? _cachedCityMap.pois.Count : 0;
                Text l1 = AddLabel(infoCard, $"Estás en: {secNombre}", 16, TextAnchor.MiddleLeft, DarkText, true, 24);
                l1.horizontalOverflow = HorizontalWrapMode.Wrap;
                l1.verticalOverflow = VerticalWrapMode.Overflow;
                LayoutElement l1Le = l1.GetComponent<LayoutElement>();
                if (l1Le != null) l1Le.preferredHeight = -1f;
                Text l2 = AddLabel(infoCard, $"{totalPois} lugares del centro. Toca un pin para ver detalles.", 16, TextAnchor.MiddleLeft, MutedText, false, 22);
                l2.horizontalOverflow = HorizontalWrapMode.Wrap;
                l2.verticalOverflow = VerticalWrapMode.Overflow;
                LayoutElement l2Le = l2.GetComponent<LayoutElement>();
                if (l2Le != null) l2Le.preferredHeight = -1f;
            }
        }

        private void BuildMapSearchRow()
        {
            RectTransform searchCard = AddCard("MapSearchCard", 48, ScreenCreamColor);
            HorizontalLayoutGroup hlg = searchCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 4, 4);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            RectTransform inputObj = NewUIObject("MapSearchInput", searchCard).GetComponent<RectTransform>();
            LayoutElement ile = inputObj.gameObject.AddComponent<LayoutElement>();
            ile.flexibleWidth = 1f;
            Image bg = inputObj.gameObject.AddComponent<Image>();
            bg.sprite = cardSprite != null ? cardSprite : _mapSolidSprite;
            bg.color = Color.white;

            InputField input = inputObj.gameObject.AddComponent<InputField>();
            Text txt = AddFullText(inputObj, _mapSearchQuery, 16, TextAnchor.MiddleLeft, DarkText);
            txt.rectTransform.offsetMin = new Vector2(10, 0);
            txt.rectTransform.offsetMax = new Vector2(-10, 0);
            Text hint = AddFullText(inputObj, "Buscar lugar o tienda...", 16, TextAnchor.MiddleLeft, MutedText);
            hint.rectTransform.offsetMin = new Vector2(10, 0);
            hint.rectTransform.offsetMax = new Vector2(-10, 0);
            input.textComponent = txt;
            input.placeholder = hint;
            input.text = _mapSearchQuery;
            input.onEndEdit.AddListener(val =>
            {
                string next = val != null ? val.Trim() : string.Empty;
                if (!string.Equals(next, _mapSearchQuery, StringComparison.Ordinal))
                {
                    _mapSearchQuery = next;
                    ShowMapa();
                }
            });

            RectTransform searchBtn = NewUIObject("MapSearchBtn", searchCard).GetComponent<RectTransform>();
            LayoutElement ble = searchBtn.gameObject.AddComponent<LayoutElement>();
            ble.minWidth = ble.preferredWidth = 92f;
            ble.minHeight = ble.preferredHeight = 44f;
            Image bImg = searchBtn.gameObject.AddComponent<Image>();
            Sprite searchSprite = buttonSurface != null ? buttonSurface : (cardSprite != null ? cardSprite : _mapSolidSprite);
            bImg.sprite = searchSprite;
            bImg.type = searchSprite == _mapSolidSprite ? Image.Type.Simple : Image.Type.Sliced;
            bImg.color = MapActionOchre;
            Button btn = searchBtn.gameObject.AddComponent<Button>();
            btn.targetGraphic = bImg;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(() =>
            {
                _mapSearchQuery = input.text != null ? input.text.Trim() : string.Empty;
                ShowMapa();
            });
            Text bTxt = AddFullText(searchBtn, "Buscar", 16, TextAnchor.MiddleCenter, Color.white, true);
            bTxt.raycastTarget = false;
        }

        private void BuildInteractiveMapViewport(PlayerController player, Vector2 playerWorld)
        {
            float panelH = panel != null ? panel.rect.height : 0f;
            if (panelH < 200f)
                panelH = MobileTouchControlsUI.IsMobilePlatform() ? MobilePanelHeight : PanelHeight;
            float usableH = Mathf.Max(420f, panelH - 110f);
            int mapHeight = Mathf.Max(420, Mathf.RoundToInt(usableH * (_mapExpanded ? 0.82f : 0.72f)));

            RectTransform mapCard = AddCard("MapViewportCard", mapHeight, new Color(0.93f, 0.90f, 0.80f, 1f));
            mapCard.gameObject.AddComponent<RectMask2D>();
            Image cardImg = mapCard.GetComponent<Image>();
            if (cardImg.sprite == null) cardImg.sprite = _mapSolidSprite;
            cardImg.color = new Color(0.93f, 0.90f, 0.80f, 1f);

            var inputHandler = mapCard.gameObject.AddComponent<MapViewportInputHandler>();
            inputHandler.Owner = this;

            _activeMapViewport = mapCard;
            _activeMapBindings.Clear();

            BuildMapPhotoBackground(mapCard);

            GameObject roadsGo = new GameObject("VicunaRoadVector", typeof(RectTransform), typeof(CanvasRenderer), typeof(VicunaRoadVectorGraphic));
            roadsGo.transform.SetParent(mapCard, false);
            RectTransform roadsRt = roadsGo.GetComponent<RectTransform>();
            roadsRt.anchorMin = Vector2.zero;
            roadsRt.anchorMax = Vector2.one;
            roadsRt.offsetMin = Vector2.zero;
            roadsRt.offsetMax = Vector2.zero;

            _activeRoadGraphic = roadsGo.GetComponent<VicunaRoadVectorGraphic>();
            _activeRoadGraphic.raycastTarget = false;
            _activeRoadGraphic.DrawBorders = false;
            _activeRoadGraphic.SetSegments(new List<VicunaRoadVectorGraphic.RoadSegmentLine>());
            MapRenderedRoadSegmentCount = 0;
            UpdateActiveRouteOnGraphic();
            _activeRoadGraphic.SetViewportTransform(_mapPanNorm, _mapZoom);

            BuildStreetLabels(roadsRt);

            List<PhoneCityPoiDto> matchingPois = CollectMatchingPois();
            MapRenderedPoiCount = matchingPois.Count;
            BuildClusteredPoiPins(roadsRt, matchingPois);

            Vector2 restWorld = new Vector2(56f, -11f);
            CreateFixedLivePin(roadsRt, "Pin_Restaurante", "R", new Color(0.84f, 0.28f, 0.16f), WorldToNorm(restWorld),
                () => SelectDestinationById(GuiaCiudad.IdRestaurante), restWorld);

            if (GuiaCiudad.GuiaActiva && GuiaCiudad.DestinoActual != null)
            {
                Vector2 destWorld = GuiaCiudad.DestinoActual.PuertaMundo;
                CreateFixedLivePin(roadsRt, "Pin_Destino", "★", new Color(0.11f, 0.48f, 0.86f), WorldToNorm(destWorld), null, destWorld);
            }

            Vector2 playerNorm = WorldToNorm(playerWorld);
            _activePlayerArrowRt = CreatePlayerArrowPin(roadsRt, playerNorm, player != null ? player.FacingDirection : Vector2.down);

            CreateMapControlsOverlay(mapCard, playerWorld);
            UpdateStreetLabelVisibility();
        }

        private void BuildMapPhotoBackground(RectTransform mapCard)
        {
            if (_mapPhotoTexture == null)
                _mapPhotoTexture = Resources.Load<Texture2D>("UI/Mapa/ciudad_mapa");

            if (_mapPhotoTexture == null) return;

            GameObject bgGo = new GameObject("MapPhoto", typeof(RectTransform), typeof(RawImage));
            bgGo.transform.SetParent(mapCard, false);
            RawImage raw = bgGo.GetComponent<RawImage>();
            raw.texture = _mapPhotoTexture;
            raw.uvRect = new Rect(0f, 0f, 1f, 1f);
            raw.color = Color.white;
            raw.raycastTarget = false;

            RectTransform rt = bgGo.GetComponent<RectTransform>();
            Vector2 min = WorldToNorm(new Vector2(CiudadSecciones.LimitesCentro.xMin, CiudadSecciones.LimitesCentro.yMin));
            Vector2 max = WorldToNorm(new Vector2(CiudadSecciones.LimitesCentro.xMax, CiudadSecciones.LimitesCentro.yMax));
            RegistrarAreaMapa(rt, min, max);
        }

        private void BuildStreetLabels(RectTransform parent)
        {
            List<StreetLabelSpec> labels = BuildStreetLabelSpecs();
            for (int i = 0; i < labels.Count; i++)
            {
                StreetLabelSpec sl = labels[i];
                Vector2 norm = WorldToNorm(sl.WorldPos);

                GameObject wrap = new GameObject("StreetLblWrap_" + sl.Name, typeof(RectTransform));
                wrap.transform.SetParent(parent, false);
                RectTransform lrt = wrap.GetComponent<RectTransform>();
                Vector2 a = NormToViewportAnchor(norm, _mapZoom);
                lrt.anchorMin = a;
                lrt.anchorMax = a;
                lrt.pivot = new Vector2(0.5f, 0.5f);
                lrt.sizeDelta = new Vector2(132f, 28f);
                lrt.localRotation = sl.Vertical ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.identity;

                GameObject bgGo = new GameObject("Bg", typeof(RectTransform), typeof(Image));
                bgGo.transform.SetParent(wrap.transform, false);
                RectTransform bgRt = bgGo.GetComponent<RectTransform>();
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = Vector2.zero;
                bgRt.offsetMax = Vector2.zero;
                Image bgImg = bgGo.GetComponent<Image>();
                bgImg.sprite = cardSprite != null ? cardSprite : _mapSolidSprite;
                if (bgImg.sprite != null) bgImg.type = Image.Type.Sliced;
                bgImg.color = new Color(0.18f, 0.12f, 0.08f, 0.55f);
                bgImg.raycastTarget = false;

                GameObject lblGo = new GameObject("StreetLbl_" + sl.Name, typeof(RectTransform), typeof(Text), typeof(Outline));
                lblGo.transform.SetParent(wrap.transform, false);
                RectTransform txtRt = lblGo.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(2f, 2f);
                txtRt.offsetMax = new Vector2(-2f, -2f);
                txtRt.localRotation = Quaternion.identity;

                Text stTxt = lblGo.GetComponent<Text>();
                stTxt.font = uiFont;
                stTxt.text = sl.Name;
                stTxt.fontSize = 16;
                stTxt.fontStyle = FontStyle.Bold;
                stTxt.alignment = TextAnchor.MiddleCenter;
                stTxt.color = Color.white;
                stTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
                stTxt.verticalOverflow = VerticalWrapMode.Overflow;
                stTxt.raycastTarget = false;

                Outline outline = lblGo.GetComponent<Outline>();
                outline.effectColor = new Color(0.08f, 0.05f, 0.03f, 0.95f);
                outline.effectDistance = new Vector2(1f, -1f);

                wrap.SetActive(_mapZoom >= 1.15f);
                _activeMapBindings.Add(new MapViewportPinBinding
                {
                    Rect = lrt,
                    NormPos = norm,
                    IsStreetLabel = true,
                    Priority = sl.Priority
                });
            }
        }

        private static List<StreetLabelSpec> BuildStreetLabelSpecs()
        {
            var list = new List<StreetLabelSpec>(16);
            foreach (var kv in RedVialCiudad.CityHorizontalAxes)
            {
                float y = kv.Value;
                list.Add(new StreetLabelSpec(kv.Key, new Vector2(56f, y), false, PriorityForHorizontalStreet(y)));
            }
            foreach (var kv in RedVialCiudad.CityVerticalAxes)
            {
                float x = kv.Value;
                list.Add(new StreetLabelSpec(kv.Key, new Vector2(x, 55f), true, PriorityForVerticalStreet(x)));
            }
            return list;
        }

        private static int PriorityForHorizontalStreet(float y)
        {
            if (Mathf.Abs(y - 55.5f) < 1f) return 1;
            if (Mathf.Abs(y - (-1.5f)) < 1f) return 1;
            if (Mathf.Abs(y - 97f) < 1f) return 2;
            if (Mathf.Abs(y - (-43f)) < 1f) return 2;
            return 3;
        }

        private static int PriorityForVerticalStreet(float x)
        {
            if (Mathf.Abs(x - 22.5f) < 1f) return 1;
            if (Mathf.Abs(x - 89.5f) < 1f) return 1;
            return 3;
        }

        private List<PhoneCityPoiDto> CollectMatchingPois()
        {
            var list = new List<PhoneCityPoiDto>(48);
            if (_cachedCityMap == null || _cachedCityMap.pois == null) return list;

            foreach (var poi in _cachedCityMap.pois)
            {
                if (poi == null) continue;
                if (_activeMapCategoryFilter != "todos" &&
                    !string.Equals(poi.category, _activeMapCategoryFilter, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!string.IsNullOrEmpty(_mapSearchQuery) &&
                    (poi.name == null || !GuiaCiudad.SinTildes(poi.name).Contains(GuiaCiudad.SinTildes(_mapSearchQuery))) &&
                    (poi.id == null || !GuiaCiudad.SinTildes(poi.id).Contains(GuiaCiudad.SinTildes(_mapSearchQuery))))
                    continue;
                list.Add(poi);
            }
            return list;
        }

        private void BuildClusteredPoiPins(RectTransform viewport, List<PhoneCityPoiDto> pois)
        {
            bool useClusters = _mapZoom < 2.2f;
            float clusterRadiusNorm = 0.065f / Mathf.Max(1f, _mapZoom);
            var visited = new bool[pois.Count];

            for (int i = 0; i < pois.Count; i++)
            {
                if (visited[i]) continue;
                visited[i] = true;
                PhoneCityPoiDto seed = pois[i];
                Vector2 seedWorld = ResolvePoiWorld(seed);
                Vector2 seedNorm = WorldToNorm(seedWorld);

                if (!useClusters)
                {
                    CreatePoiPin(viewport, seed, seedNorm, seedWorld);
                    continue;
                }

                var cluster = new List<PhoneCityPoiDto> { seed };
                var clusterWorlds = new List<Vector2> { seedWorld };
                Vector2 sumNorm = seedNorm;
                for (int j = i + 1; j < pois.Count; j++)
                {
                    if (visited[j]) continue;
                    Vector2 otherWorld = ResolvePoiWorld(pois[j]);
                    Vector2 otherNorm = WorldToNorm(otherWorld);
                    if (Vector2.Distance(seedNorm, otherNorm) <= clusterRadiusNorm)
                    {
                        visited[j] = true;
                        cluster.Add(pois[j]);
                        clusterWorlds.Add(otherWorld);
                        sumNorm += otherNorm;
                    }
                }

                if (cluster.Count == 1)
                {
                    CreatePoiPin(viewport, seed, seedNorm, seedWorld);
                }
                else
                {
                    Vector2 avgNorm = sumNorm / cluster.Count;
                    Vector2 avgWorld = Vector2.zero;
                    for (int k = 0; k < clusterWorlds.Count; k++) avgWorld += clusterWorlds[k];
                    avgWorld /= clusterWorlds.Count;
                    CreateClusterPin(viewport, avgNorm, avgWorld, cluster.Count);
                }
            }
        }

        private Vector2 ResolvePoiWorld(PhoneCityPoiDto poi)
        {
            if (poi == null) return Vector2.zero;
            GuiaCiudad.DestinoCiudad dest = GuiaCiudad.BuscarDestino(poi.id);
            if (dest != null) return dest.PuertaMundo;
            return GuiaCiudad.DocToWorld(new Vector2(poi.x, poi.y));
        }

        private void CreateClusterPin(RectTransform viewport, Vector2 norm, Vector2 world, int count)
        {
            bool outside;
            Vector2 clamped = ClampNormToMap(norm, out outside);
            GameObject go = new GameObject($"Cluster_{count}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(viewport, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            Vector2 anchor = NormToViewportAnchor(clamped, _mapZoom);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(28f, 28f);

            Image img = go.GetComponent<Image>();
            img.sprite = _mapCircleSprite;
            img.color = MapActionOchre;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                _mapPanNorm = norm;
                _mapZoom = Mathf.Clamp(_mapZoom + 1.15f, MapMinZoom, MapMaxZoom);
                ClampMapPan();
                ShowMapa();
            });

            Text lbl = AddFullText(rt, count.ToString(), 16, TextAnchor.MiddleCenter, Color.white, true);
            lbl.raycastTarget = false;

            _activeMapBindings.Add(new MapViewportPinBinding { Rect = rt, NormPos = clamped, ActualWorld = world, IsEdgeIndicator = outside });
            if (outside) AddEdgeArrow(rt, norm, clamped);
        }

        private void CreatePoiPin(RectTransform viewport, PhoneCityPoiDto poi, Vector2 norm, Vector2 world)
        {
            bool outside;
            Vector2 clamped = ClampNormToMap(norm, out outside);
            GameObject pinGo = new GameObject($"POI_{poi.id}", typeof(RectTransform), typeof(Image), typeof(Button));
            pinGo.transform.SetParent(viewport, false);
            RectTransform rt = pinGo.GetComponent<RectTransform>();
            Vector2 anchor = NormToViewportAnchor(clamped, _mapZoom);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.2f);
            rt.sizeDelta = new Vector2(20f, 24f);

            Image img = pinGo.GetComponent<Image>();
            string markerName = $"Urban/Vicuna2026/Marcadores/marcador_{poi.category}";
            Sprite sp = (LoadSprite(markerName) is var spriteRef && spriteRef != null ? spriteRef
                       : LoadSprite("Urban/Vicuna2026/Marcadores/marcador_otros"));
            if (sp != null)
            {
                img.sprite = sp;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else
            {
                img.sprite = _mapCircleSprite;
                img.color = new Color(0.82f, 0.32f, 0.24f, 0.95f);
            }

            Button btn = pinGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => SelectDestinationById(poi.id));

            _activeMapBindings.Add(new MapViewportPinBinding { Rect = rt, NormPos = clamped, ActualWorld = world, IsEdgeIndicator = outside });
            if (outside) AddEdgeArrow(rt, norm, clamped);
        }

        private void CreateFixedLivePin(RectTransform viewport, string objName, string tag, Color color,
            Vector2 norm, UnityEngine.Events.UnityAction onClick, Vector2 world)
        {
            bool outside;
            Vector2 clamped = ClampNormToMap(norm, out outside);
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(viewport, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            Vector2 anchor = NormToViewportAnchor(clamped, _mapZoom);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(24f, 24f);

            Image img = go.GetComponent<Image>();
            img.sprite = _mapCircleSprite;
            img.color = color;
            img.raycastTarget = onClick != null;

            if (onClick != null)
            {
                Button btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(onClick);
            }

            Text lbl = AddFullText(rt, tag, 16, TextAnchor.MiddleCenter, Color.white, true);
            lbl.raycastTarget = false;

            _activeMapBindings.Add(new MapViewportPinBinding { Rect = rt, NormPos = clamped, ActualWorld = world, IsEdgeIndicator = outside });
            if (outside) AddEdgeArrow(rt, norm, clamped);
        }

        private void AddEdgeArrow(RectTransform parent, Vector2 realNorm, Vector2 clampedNorm)
        {
            Vector2 dir = (realNorm - clampedNorm);
            if (dir.sqrMagnitude < 0.000001f) dir = Vector2.up;
            dir.Normalize();
            GameObject arrow = new GameObject("EdgeArrow", typeof(RectTransform), typeof(Text), typeof(Outline));
            arrow.transform.SetParent(parent, false);
            RectTransform art = arrow.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0.5f, 0.5f);
            art.anchorMax = new Vector2(0.5f, 0.5f);
            art.pivot = new Vector2(0.5f, 0.5f);
            art.sizeDelta = new Vector2(18f, 18f);
            art.anchoredPosition = dir * 14f;
            Text t = arrow.GetComponent<Text>();
            t.font = uiFont;
            t.text = ">";
            t.fontSize = 16;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0.84f, 0.28f, 0.16f, 1f);
            t.raycastTarget = false;
            Outline o = arrow.GetComponent<Outline>();
            o.effectColor = Color.white;
            o.effectDistance = new Vector2(1f, -1f);
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            art.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private RectTransform CreatePlayerArrowPin(RectTransform viewport, Vector2 norm, Vector2 facingDir)
        {
            GameObject go = new GameObject("Pin_Jugador", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(viewport, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            Vector2 anchor = NormToViewportAnchor(norm, _mapZoom);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(24f, 24f);

            Image img = go.GetComponent<Image>();
            img.sprite = _mapPlayerArrowSprite;
            img.color = new Color(0.10f, 0.55f, 0.94f, 1f);
            img.raycastTarget = false;

            ApplyPlayerArrowRotation(rt, facingDir);
            _activeMapBindings.Add(new MapViewportPinBinding { Rect = rt, NormPos = norm });
            return rt;
        }

        private static void ApplyPlayerArrowRotation(RectTransform arrowRt, Vector2 facingDir)
        {
            if (arrowRt == null) return;
            if (facingDir.sqrMagnitude < 0.01f) facingDir = Vector2.down;
            float angle = Mathf.Atan2(facingDir.y, facingDir.x) * Mathf.Rad2Deg - 90f;
            arrowRt.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void CreateMapControlsOverlay(Transform mapCard, Vector2 playerWorld)
        {
            GameObject navStrip = new GameObject("MapNavControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            navStrip.transform.SetParent(mapCard, false);
            RectTransform nrt = navStrip.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0f, 1f);
            nrt.anchorMax = new Vector2(1f, 1f);
            nrt.pivot = new Vector2(0f, 1f);
            nrt.anchoredPosition = new Vector2(8f, -8f);
            nrt.sizeDelta = new Vector2(-16f, 52f);

            HorizontalLayoutGroup nhlg = navStrip.GetComponent<HorizontalLayoutGroup>();
            nhlg.spacing = 6f;
            nhlg.childControlWidth = true;
            nhlg.childForceExpandWidth = true;
            nhlg.childControlHeight = true;

            CreateMapOverlayBtn(navStrip.transform, "Ver todo", 18, () =>
            {
                _mapPanNorm = new Vector2(0.5f, 0.5f);
                _mapZoom = 1.0f;
                ShowMapa();
            });
            CreateMapOverlayBtn(navStrip.transform, "Dónde estoy", 18, () =>
            {
                CenterMapOnWorldPoint(playerWorld, 2.25f);
                ShowMapa();
            });
            CreateMapOverlayBtn(navStrip.transform, _mapExpanded ? "Achicar" : "Agrandar", 18, () =>
            {
                SetMapExpanded(!_mapExpanded);
                ShowMapa();
            });

            GameObject zoomStrip = new GameObject("ZoomControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            zoomStrip.transform.SetParent(mapCard, false);
            RectTransform srt = zoomStrip.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(1f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(1f, 0f);
            srt.anchoredPosition = new Vector2(-8f, 8f);
            srt.sizeDelta = new Vector2(136f, 52f);

            HorizontalLayoutGroup zhlg = zoomStrip.GetComponent<HorizontalLayoutGroup>();
            zhlg.spacing = 6f;
            zhlg.childControlWidth = true;
            zhlg.childForceExpandWidth = true;
            zhlg.childControlHeight = true;

            CreateMapOverlayBtn(zoomStrip.transform, "+", 26, () =>
            {
                _mapZoom = Mathf.Clamp(_mapZoom + 0.5f, MapMinZoom, MapMaxZoom);
                ClampMapPan();
                ShowMapa();
            });
            CreateMapOverlayBtn(zoomStrip.transform, "-", 26, () =>
            {
                _mapZoom = Mathf.Clamp(_mapZoom - 0.5f, MapMinZoom, MapMaxZoom);
                ClampMapPan();
                ShowMapa();
            });
        }

        private void CreateMapOverlayBtn(Transform parent, string label, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("MapBtn_" + label, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            Sprite sprite = buttonSurface != null ? buttonSurface
                : (cardSprite != null ? cardSprite : LoadSprite("UI/Buttons/ui_button_secondary_9slice"));
            if (sprite == null) sprite = _mapSolidSprite;
            img.sprite = sprite;
            img.type = sprite == _mapSolidSprite ? Image.Type.Simple : Image.Type.Sliced;
            img.color = MapButtonCream;
            EnsureTouchHeight(img, 44f);

            Outline border = go.GetComponent<Outline>();
            border.effectColor = MapButtonBorder;
            border.effectDistance = new Vector2(1.5f, -1.5f);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(onClick);

            Text txt = AddFullText(go.GetComponent<RectTransform>(), label, Mathf.Max(18, fontSize), TextAnchor.MiddleCenter, MapButtonText, true);
            txt.rectTransform.offsetMin = new Vector2(4f, 2f);
            txt.rectTransform.offsetMax = new Vector2(-4f, -2f);
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = 14;
            txt.resizeTextMaxSize = txt.fontSize;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
        }

        private void BuildSelectedDestinationCard(Vector2 playerWorld, bool cityLocked)
        {
            GuiaCiudad.DestinoCiudad dest = !string.IsNullOrEmpty(_selectedDestinationId)
                ? GuiaCiudad.BuscarDestino(_selectedDestinationId)
                : (GuiaCiudad.GuiaActiva ? GuiaCiudad.DestinoActual : null);

            if (dest == null)
            {
                RectTransform emptyCard = AddCard("MapDetailCard", 64, ScreenCreamColor);
                Text hint = AddFullText(emptyCard, "Elige un punto en el mapa o en la lista para ver horario, distancia e ir.", 16, TextAnchor.MiddleCenter, MutedText, false);
                hint.raycastTarget = false;
                return;
            }

            List<Vector2> ruta = GuiaCiudad.CalcularRuta(playerWorld, dest.PuertaMundo);
            float dist = GuiaCiudad.CalcularDistanciaRuta(ruta);
            int cuadras = GuiaCiudad.CalcularCuadras(dist);
            string distStr = GuiaCiudad.FormatearCuadras(cuadras);

            string horarioLine = "";
            if (dest.TieneHorario)
            {
                int mins = WorldClockManager.Instance != null ? WorldClockManager.Instance.CurrentMinutesOfDay : 720;
                bool? abierto = dest.EstaAbiertoAhora(mins);
                string estado = abierto == true ? "Abierto" : "Cerrado";
                horarioLine = $" · {dest.HorarioTexto} ({estado})";
            }

            RectTransform card = AddCard("MapDetailCard", 156, ScreenCreamColor);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 10, 10);
            vlg.spacing = 4;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            AddLabel(card, dest.Nombre, 17, TextAnchor.MiddleLeft, GoldenTitle, true, 24);
            AddLabel(card, $"{dest.TipoLegible}{horarioLine}", 16, TextAnchor.MiddleLeft, DarkText, false, 22);
            AddLabel(card, $"Distancia: {distStr} ({GuiaCiudad.FormatearTiempoCaminando(dist)})", 16, TextAnchor.MiddleLeft, MutedText, false, 22);

            RectTransform btnRt = NewUIObject("BtnLlevameAhi", card).GetComponent<RectTransform>();
            LayoutElement ble = btnRt.gameObject.AddComponent<LayoutElement>();
            ble.minHeight = ble.preferredHeight = 48f;
            Image bImg = btnRt.gameObject.AddComponent<Image>();
            bImg.sprite = buttonSurface != null ? buttonSurface : _mapSolidSprite;
            bImg.color = cityLocked ? new Color(0.55f, 0.52f, 0.48f, 0.85f) : EmeraldGreen;
            EnsureTouchHeight(bImg, 48f);

            Button btn = btnRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bImg;
            ApplyButtonColors(btn);
            btn.interactable = !cityLocked;
            btn.onClick.AddListener(() =>
            {
                if (cityLocked) return;
                GuiaCiudad.ActivarGuia(dest, playerWorld);
                SetStatus($"Guía activa hacia {dest.Nombre}");
                ShowMapa();
            });

            string btnLabel = cityLocked ? "Llévame ahí (ciudad cerrada)" : "Llévame ahí";
            Text bTxt = AddFullText(btnRt, btnLabel, 16, TextAnchor.MiddleCenter, Color.white, true);
            bTxt.raycastTarget = false;
        }

        private void BuildDirectoryList(Vector2 playerWorld, bool cityLocked)
        {
            IReadOnlyList<GuiaCiudad.DestinoCiudad> todos = GuiaCiudad.Destinos;
            int shown = 0;
            for (int i = 0; i < todos.Count; i++)
            {
                GuiaCiudad.DestinoCiudad d = todos[i];
                if (_activeMapCategoryFilter != "todos" &&
                    !string.Equals(d.Categoria, _activeMapCategoryFilter, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (!string.IsNullOrEmpty(_mapSearchQuery) &&
                    !GuiaCiudad.SinTildes(d.Nombre).Contains(GuiaCiudad.SinTildes(_mapSearchQuery)) &&
                    !GuiaCiudad.SinTildes(d.Id).Contains(GuiaCiudad.SinTildes(_mapSearchQuery)))
                    continue;

                AddDirectoryRow(d, playerWorld, cityLocked);
                shown++;
                if (shown >= 18 && string.IsNullOrEmpty(_mapSearchQuery)) break;
            }
        }

        private void AddDirectoryRow(GuiaCiudad.DestinoCiudad d, Vector2 playerWorld, bool cityLocked)
        {
            bool selected = string.Equals(_selectedDestinationId, d.Id, StringComparison.OrdinalIgnoreCase);
            bool guided = GuiaCiudad.GuiaActiva && GuiaCiudad.DestinoActual != null &&
                          string.Equals(GuiaCiudad.DestinoActual.Id, d.Id, StringComparison.OrdinalIgnoreCase);

            Color rowTint = guided ? new Color(0.84f, 0.94f, 0.78f, 1f)
                          : (selected ? new Color(0.98f, 0.93f, 0.80f, 1f) : ScreenCreamColor);

            RectTransform card = AddCard("DirRow_" + d.Id, 74, rowTint);
            AjustarTarjetaAlContenido(card, 74f);
            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 6, 6);
            hlg.spacing = 8;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            RectTransform infoCol = NewUIObject("Info", card).GetComponent<RectTransform>();
            LayoutElement ile = infoCol.gameObject.AddComponent<LayoutElement>();
            ile.flexibleWidth = 1f;
            VerticalLayoutGroup vlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 2f;
            vlg.childControlWidth = true;
            vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true;

            int cuadras = GuiaCiudad.CalcularCuadras(Vector2.Distance(playerWorld, d.PuertaMundo));
            AddLabel(infoCol, d.Nombre, 15, TextAnchor.MiddleLeft, DarkText, true, 22);
            AddLabel(infoCol, $"{d.TipoLegible} · {GuiaCiudad.FormatearCuadras(cuadras)}", 16, TextAnchor.MiddleLeft, MutedText, false, 20);

            Button rowBtn = card.gameObject.AddComponent<Button>();
            rowBtn.targetGraphic = card.GetComponent<Image>();
            ApplyButtonColors(rowBtn);
            rowBtn.onClick.AddListener(() => SelectDestinationById(d.Id));

            RectTransform btnCol = NewUIObject("BtnRowIr", card).GetComponent<RectTransform>();
            LayoutElement ble = btnCol.gameObject.AddComponent<LayoutElement>();
            ble.minWidth = ble.preferredWidth = 96f;
            ble.minHeight = ble.preferredHeight = 44f;

            Image bImg = btnCol.gameObject.AddComponent<Image>();
            Sprite rowBtnSprite = buttonSurface != null ? buttonSurface : (cardSprite != null ? cardSprite : _mapSolidSprite);
            bImg.sprite = rowBtnSprite;
            bImg.type = rowBtnSprite == _mapSolidSprite ? Image.Type.Simple : Image.Type.Sliced;
            bImg.color = cityLocked ? new Color(0.58f, 0.54f, 0.50f, 0.85f)
                       : (guided ? EmeraldGreen : MapActionOchre);

            Button btn = btnCol.gameObject.AddComponent<Button>();
            btn.targetGraphic = bImg;
            ApplyButtonColors(btn);
            btn.interactable = !cityLocked;
            btn.onClick.AddListener(() =>
            {
                if (cityLocked) return;
                _selectedDestinationId = d.Id;
                GuiaCiudad.ActivarGuia(d, playerWorld);
                SetStatus($"Guía activa hacia {d.Nombre}");
                ShowMapa();
            });

            Text btnTxt = AddFullText(btnCol, guided ? "En ruta" : "Ver / Ir", 16, TextAnchor.MiddleCenter, Color.white, true);
            btnTxt.raycastTarget = false;
        }

        private void SelectDestinationById(string id)
        {
            _selectedDestinationId = id;
            GuiaCiudad.DestinoCiudad dest = GuiaCiudad.BuscarDestino(id);
            if (dest != null)
            {
                CenterMapOnWorldPoint(dest.PuertaMundo, Mathf.Max(_mapZoom, 2.0f));
            }
            ShowMapa();
        }

        private void CenterMapOnWorldPoint(Vector2 worldPos, float zoom)
        {
            _mapZoom = Mathf.Clamp(zoom, MapMinZoom, MapMaxZoom);
            _mapPanNorm = WorldToNorm(ClampWorldToMap(worldPos));
            ClampMapPan();
        }

        /// <summary>Acerca el mapa sobre el jugador para las capturas de revisión.</summary>
        public System.Collections.IEnumerator AcercarMapaParaQa(float zoom)
        {
            CenterMapOnWorldPoint(ResolvePlayerCityWorldPosition(PlayerController.Instance), zoom);
            ShowMapa();
            yield return new WaitForSecondsRealtime(0.8f);
        }

        private void ClampMapPan()
        {
            float vw = _activeMapViewport != null && _activeMapViewport.rect.width > 10f ? _activeMapViewport.rect.width : 420f;
            float vh = _activeMapViewport != null && _activeMapViewport.rect.height > 10f ? _activeMapViewport.rect.height : 400f;
            _mapPanNorm = ClampPanForViewport(_mapPanNorm, _mapZoom, vw, vh, _mapSpanX, _mapSpanY);
        }

        private void UpdateMapViewportLive(bool rebuildOnClusterChange)
        {
            if (rebuildOnClusterChange)
            {
                ShowMapa();
                return;
            }

            if (_activeRoadGraphic != null)
            {
                _activeRoadGraphic.SetViewportTransform(_mapPanNorm, _mapZoom);
            }

            PlayerController player = PlayerController.Instance != null
                ? PlayerController.Instance
                : FindAnyObjectByType<PlayerController>();
            Vector2 playerWorld = ResolvePlayerCityWorldPosition(player);

            for (int i = 0; i < _activeMapBindings.Count; i++)
            {
                MapViewportPinBinding b = _activeMapBindings[i];
                if (b == null || b.Rect == null) continue;
                Vector2 norm = b.NormPos;
                if (b.Rect == _activePlayerArrowRt)
                {
                    norm = WorldToNorm(playerWorld);
                    b.NormPos = norm;
                    ApplyPlayerArrowRotation(_activePlayerArrowRt, player != null ? player.FacingDirection : Vector2.down);
                }

                if (b.EsArea)
                {
                    UbicarAreaMapa(b);
                }
                else
                {
                    Vector2 anchor = NormToViewportAnchor(norm, _mapZoom);
                    b.Rect.anchorMin = anchor;
                    b.Rect.anchorMax = anchor;
                }
            }
            UpdateStreetLabelVisibility();
        }

        private void UpdateStreetLabelVisibility()
        {
            if (_activeMapViewport == null) return;
            float vw = _activeMapViewport.rect.width > 20f ? _activeMapViewport.rect.width : 420f;
            float vh = _activeMapViewport.rect.height > 20f ? _activeMapViewport.rect.height : 400f;

            var streetLabels = new List<MapViewportPinBinding>(16);
            for (int i = 0; i < _activeMapBindings.Count; i++)
            {
                var b = _activeMapBindings[i];
                if (b != null && b.IsStreetLabel && b.Rect != null)
                    streetLabels.Add(b);
            }

            streetLabels.Sort((a, b) => a.Priority.CompareTo(b.Priority));
            var placed = new List<Rect>(streetLabels.Count);

            for (int i = 0; i < streetLabels.Count; i++)
            {
                var b = streetLabels[i];
                if (_mapZoom < 1.15f)
                {
                    b.Rect.gameObject.SetActive(false);
                    continue;
                }

                Vector2 anchor = NormToViewportAnchor(b.NormPos, _mapZoom);
                if (anchor.x < 0.04f || anchor.x > 0.96f || anchor.y < 0.04f || anchor.y > 0.96f)
                {
                    b.Rect.gameObject.SetActive(false);
                    continue;
                }

                bool vertical = Mathf.Abs(Mathf.DeltaAngle(b.Rect.localEulerAngles.z, 90f)) < 5f;
                float baseW = b.Rect.sizeDelta.x + 8f;
                float baseH = b.Rect.sizeDelta.y + 6f;
                float w = vertical ? baseH : baseW;
                float h = vertical ? baseW : baseH;
                Rect r = new Rect(anchor.x * vw - w * 0.5f, anchor.y * vh - h * 0.5f, w, h);

                bool overlaps = false;
                for (int p = 0; p < placed.Count; p++)
                {
                    if (placed[p].Overlaps(r))
                    {
                        overlaps = true;
                        break;
                    }
                }

                b.Rect.gameObject.SetActive(!overlaps);
                if (!overlaps) placed.Add(r);
            }
        }

        private void UpdateActiveRouteOnGraphic()
        {
            if (_activeRoadGraphic == null) return;
            if (!GuiaCiudad.GuiaActiva || GuiaCiudad.RutaActual == null || GuiaCiudad.RutaActual.Count < 2)
            {
                _activeRoadGraphic.SetRouteSegments(null);
                return;
            }

            var routeSegs = new List<VicunaRoadVectorGraphic.RoadSegmentLine>((GuiaCiudad.RutaActual.Count - 1) * 2);
            for (int i = 0; i < GuiaCiudad.RutaActual.Count - 1; i++)
            {
                Vector2 aWorld = GuiaCiudad.RutaActual[i];
                Vector2 bWorld = GuiaCiudad.RutaActual[i + 1];
                Vector2 aNorm = WorldToNorm(aWorld);
                Vector2 bNorm = WorldToNorm(bWorld);
                routeSegs.Add(new VicunaRoadVectorGraphic.RoadSegmentLine
                {
                    aNorm = aNorm,
                    bNorm = bNorm,
                    widthPx = 9.5f,
                    lineColor = new Color32(255, 255, 255, 235)
                });
                routeSegs.Add(new VicunaRoadVectorGraphic.RoadSegmentLine
                {
                    aNorm = aNorm,
                    bNorm = bNorm,
                    widthPx = 5.8f,
                    lineColor = MapRouteColor
                });
            }
            _activeRoadGraphic.SetRouteSegments(routeSegs);
        }

        private static Vector2 ResolvePlayerCityWorldPosition(PlayerController player)
        {
            if (player != null)
            {
                string sceneName = player.gameObject.scene.name;
                if (CiudadSecciones.EsEscenaCiudad(sceneName))
                    return player.transform.position;
            }
            return new Vector2(56f, -5.6f);
        }

        private void EnsureCityMapLoaded()
        {
            if (_cachedCityMap != null && _cachedCityMap.pois != null && _cachedCityMap.pois.Count > 0) return;
            TextAsset json = Resources.Load<TextAsset>("Urban/Vicuna2026/city_map");
            if (json != null && !string.IsNullOrEmpty(json.text))
            {
                _cachedCityMap = JsonUtility.FromJson<PhoneCityMapJson>(json.text);
                if (_cachedCityMap != null && _cachedCityMap.pois != null)
                    foreach (var poi in _cachedCityMap.pois)
                    {
                        var destino = poi != null ? GuiaCiudad.BuscarDestino(poi.id) : null;
                        if (destino == null || string.IsNullOrEmpty(destino.InteriorId)) continue;
                        poi.x = destino.PosicionMapaDoc.x;
                        poi.y = destino.PosicionMapaDoc.y;
                    }
            }
            if (_cachedCityMap == null)
            {
                _cachedCityMap = new PhoneCityMapJson();
            }
        }

        private void ComputeCityMapBounds(out float minX, out float maxX, out float minY, out float maxY)
        {
            minX = CiudadSecciones.LimitesCentro.xMin;
            minY = CiudadSecciones.LimitesCentro.yMin;
            maxX = CiudadSecciones.LimitesCentro.xMax;
            maxY = CiudadSecciones.LimitesCentro.yMax;
        }

        internal static Vector2 NormalizeMapCoord(float x, float y, float minX, float spanX, float minY, float spanY)
        {
            return new Vector2((x - minX) / spanX, (y - minY) / spanY);
        }

        public static Vector2 WorldToMapNorm(Vector2 world)
        {
            RectInt lim = CiudadSecciones.LimitesCentro;
            return NormalizeMapCoord(world.x, world.y, lim.xMin, lim.width, lim.yMin, lim.height);
        }

        public static Vector2 MapNormToAnchor(Vector2 norm, Vector2 panNorm, float zoom, float viewportW, float viewportH, float spanX, float spanY)
        {
            float vw = Mathf.Max(10f, viewportW);
            float vh = Mathf.Max(10f, viewportH);
            float fitWorldPerPixel = Mathf.Min(vw / Mathf.Max(1f, spanX), vh / Mathf.Max(1f, spanY));
            float contentW = spanX * fitWorldPerPixel * zoom;
            float contentH = spanY * fitWorldPerPixel * zoom;
            Vector2 contentRatio = new Vector2(contentW / vw, contentH / vh);
            return (norm - panNorm) * contentRatio + new Vector2(0.5f, 0.5f);
        }

        public static Vector2 VisibleNormSizeForViewport(float zoom, float viewportW, float viewportH, float spanX, float spanY)
        {
            float vw = Mathf.Max(10f, viewportW);
            float vh = Mathf.Max(10f, viewportH);
            float fitWorldPerPixel = Mathf.Min(vw / Mathf.Max(1f, spanX), vh / Mathf.Max(1f, spanY));
            float contentW = spanX * fitWorldPerPixel * Mathf.Max(0.001f, zoom);
            float contentH = spanY * fitWorldPerPixel * Mathf.Max(0.001f, zoom);
            return new Vector2(vw / Mathf.Max(1f, contentW), vh / Mathf.Max(1f, contentH));
        }

        public static Vector2 ClampPanForViewport(Vector2 panNorm, float zoom, float viewportW, float viewportH, float spanX, float spanY)
        {
            Vector2 visible = VisibleNormSizeForViewport(zoom, viewportW, viewportH, spanX, spanY);
            float halfW = visible.x * 0.5f;
            float halfH = visible.y * 0.5f;
            float x = halfW >= 0.5f ? 0.5f : Mathf.Clamp(panNorm.x, halfW, 1f - halfW);
            float y = halfH >= 0.5f ? 0.5f : Mathf.Clamp(panNorm.y, halfH, 1f - halfH);
            return new Vector2(x, y);
        }

        private Vector2 WorldToNorm(Vector2 world)
        {
            return NormalizeMapCoord(world.x, world.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);
        }

        private Vector2 NormToWorld(Vector2 norm)
        {
            return new Vector2(_mapMinX + norm.x * _mapSpanX, _mapMinY + norm.y * _mapSpanY);
        }

        private static Vector2 ClampWorldToMap(Vector2 world)
        {
            return new Vector2(
                Mathf.Clamp(world.x, CiudadSecciones.LimitesCentro.xMin, CiudadSecciones.LimitesCentro.xMax),
                Mathf.Clamp(world.y, CiudadSecciones.LimitesCentro.yMin, CiudadSecciones.LimitesCentro.yMax));
        }

        private Vector2 ClampNormToMap(Vector2 norm, out bool wasOutside)
        {
            Vector2 clamped = new Vector2(Mathf.Clamp01(norm.x), Mathf.Clamp01(norm.y));
            wasOutside = (clamped - norm).sqrMagnitude > 0.000001f;
            return clamped;
        }

        private Vector2 GetVisibleNormSize(RectTransform viewport)
        {
            float vw = viewport != null && viewport.rect.width > 10f ? viewport.rect.width : 420f;
            float vh = viewport != null && viewport.rect.height > 10f ? viewport.rect.height : 400f;
            return VisibleNormSizeForViewport(_mapZoom, vw, vh, _mapSpanX, _mapSpanY);
        }

        private Vector2 NormToViewportAnchor(Vector2 norm, float zoom)
        {
            float vw = _activeMapViewport != null && _activeMapViewport.rect.width > 10f ? _activeMapViewport.rect.width : 420f;
            float vh = _activeMapViewport != null && _activeMapViewport.rect.height > 10f ? _activeMapViewport.rect.height : 400f;
            return MapNormToAnchor(norm, _mapPanNorm, zoom, vw, vh, _mapSpanX, _mapSpanY);
        }

        private MapViewportPinBinding RegistrarAreaMapa(RectTransform rt, Vector2 normMin, Vector2 normMax)
        {
            var binding = new MapViewportPinBinding
            {
                Rect = rt,
                EsArea = true,
                NormMin = Vector2.Min(normMin, normMax),
                NormMax = Vector2.Max(normMin, normMax),
                NormPos = (normMin + normMax) * 0.5f
            };
            rt.pivot = new Vector2(0.5f, 0.5f);
            UbicarAreaMapa(binding);
            _activeMapBindings.Add(binding);
            return binding;
        }

        private void UbicarAreaMapa(MapViewportPinBinding area)
        {
            area.Rect.anchorMin = NormToViewportAnchor(area.NormMin, _mapZoom);
            area.Rect.anchorMax = NormToViewportAnchor(area.NormMax, _mapZoom);
            area.Rect.offsetMin = Vector2.zero;
            area.Rect.offsetMax = Vector2.zero;
        }

        private void CreateScrollableMapFilterRow(string rowName, (string id, string label)[] items)
        {
            float rowH = Mathf.Max(48f, UIFontHelper.ScaleFontSize(16, 15) + 30f);
            RectTransform row = AddCard(rowName, rowH, new Color(0.95f, 0.91f, 0.82f, 0.95f));
            row.gameObject.AddComponent<RectMask2D>();
            ScrollRect sr = row.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = true;
            sr.vertical = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 24f;

            RectTransform content = NewUIObject("FilterContent", row).GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 0f);

            HorizontalLayoutGroup hlg = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.padding = new RectOffset(6, 6, 4, 4);
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            ContentSizeFitter csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            sr.content = content;
            sr.viewport = row;

            foreach (var item in items)
            {
                string catId = item.id;
                bool active = string.Equals(_activeMapCategoryFilter, catId, StringComparison.OrdinalIgnoreCase);
                RectTransform bRt = NewUIObject("Filter_" + catId, content).GetComponent<RectTransform>();
                LayoutElement le = bRt.gameObject.AddComponent<LayoutElement>();
                float w = Mathf.Max(84f, item.label.Length * 9.5f + 22f);
                le.minWidth = le.preferredWidth = w;
                le.minHeight = le.preferredHeight = Mathf.Max(38f, rowH - 10f);

                Image img = bRt.gameObject.AddComponent<Image>();
                Sprite btnSp = cardSprite != null ? cardSprite : _mapSolidSprite;
                img.sprite = btnSp;
                if (btnSp != null && btnSp != _mapSolidSprite) img.type = Image.Type.Sliced;
                img.color = active ? new Color(0.92f, 0.80f, 0.50f, 1f) : ScreenCreamColor;

                Button btn = bRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                ApplyButtonColors(btn);
                btn.onClick.AddListener(() =>
                {
                    _activeMapCategoryFilter = catId;
                    ShowMapa();
                });

                Text txt = AddFullText(bRt, item.label, 16, TextAnchor.MiddleCenter, DarkText, active);
                txt.resizeTextForBestFit = true;
                txt.resizeTextMinSize = 14;
                txt.resizeTextMaxSize = txt.fontSize;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.raycastTarget = false;
            }
        }

        private void EnsureMapFallbackSprites()
        {
            if (_mapSolidSprite == null)
            {
                var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false)
                {
                    name = "MapSolidFallbackTex",
                    filterMode = FilterMode.Point
                };
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++)
                        tex.SetPixel(x, y, Color.white);
                tex.Apply(false, true);
                _mapSolidSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 16f);
            }

            if (_mapCircleSprite == null)
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false)
                {
                    name = "MapCircleFallbackTex",
                    filterMode = FilterMode.Bilinear
                };
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(8f, 8f));
                        float a = Mathf.Clamp01(7.4f - d);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply(false, true);
                _mapCircleSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            }

            if (_mapPlayerArrowSprite == null)
            {
                var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false)
                {
                    name = "MapPlayerArrowTex",
                    filterMode = FilterMode.Point
                };
                Color clear = new Color(0f, 0f, 0f, 0f);
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        int dx = Mathf.Abs(x - 7);
                        bool inside = (y >= 3 && y <= 14) && dx <= (14 - y) / 2 + 1;
                        if (y < 6 && dx <= 1) inside = true;
                        tex.SetPixel(x, y, inside ? Color.white : clear);
                    }
                }
                tex.Apply(false, true);
                _mapPlayerArrowSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            }
        }
    }
}
