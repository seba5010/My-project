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
        private static readonly Color MapRouteColor = new Color(0.11f, 0.48f, 0.86f, 0.96f);

        [Serializable]
        private class PhoneCityMapJson
        {
            public List<PhoneCityPoiDto> pois = new List<PhoneCityPoiDto>();
            public List<PhoneCityRoadDto> roads = new List<PhoneCityRoadDto>();
        }

        [Serializable]
        private class PhoneCityPoiDto
        {
            public string id;
            public string name;
            public string category;
            public string status;
            public float x;
            public float y;
        }

        [Serializable]
        private class PhoneCityRoadDto
        {
            public string id;
            public string name;
            public string kind;
            public List<PhoneCityRoadSegDto> segments = new List<PhoneCityRoadSegDto>();
        }

        [Serializable]
        private class PhoneCityRoadSegDto
        {
            public PhoneCityVecDto a;
            public PhoneCityVecDto b;
        }

        [Serializable]
        private class PhoneCityVecDto
        {
            public float x;
            public float y;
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

        private static readonly StreetLabelSpec[] MainStreetLabels =
        {
            new StreetLabelSpec("Gabriela Mistral", new Vector2(56f, 55.5f), false, 1),
            new StreetLabelSpec("Chacabuco",        new Vector2(56f, -1.5f), false, 1),
            new StreetLabelSpec("San Martín",       new Vector2(22.5f, 27f), true, 1),
            new StreetLabelSpec("Arturo Prat",      new Vector2(89.5f, 27f), true, 1),
            new StreetLabelSpec("Yungay",           new Vector2(56f, 97f), false, 2),
            new StreetLabelSpec("O'Higgins",        new Vector2(56f, -43f), false, 2),
            new StreetLabelSpec("Infante",          new Vector2(-20f, 27f), true, 3),
            new StreetLabelSpec("Condell",          new Vector2(169f, 27f), true, 3),
            new StreetLabelSpec("Baquedano",        new Vector2(198f, 27f), true, 3),
            new StreetLabelSpec("Freire",           new Vector2(-63f, 27f), true, 3)
        };

        private sealed class MapViewportPinBinding
        {
            public RectTransform Rect;
            public Vector2 NormPos;
            public bool IsSectionLabel;
            public bool IsStreetLabel;
            public int Priority;
        }

        private sealed class MapViewportInputHandler : MonoBehaviour, IBeginDragHandler, IDragHandler, IScrollHandler
        {
            public PhoneUIController Owner;
            private Vector2 _lastPointerPos;

            public void OnBeginDrag(PointerEventData eventData)
            {
                _lastPointerPos = eventData.position;
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (Owner == null) return;
                RectTransform rt = transform as RectTransform;
                if (rt == null) return;

                Vector2 delta = eventData.position - _lastPointerPos;
                _lastPointerPos = eventData.position;

                float w = Mathf.Max(100f, rt.rect.width * Owner._mapZoom);
                float h = Mathf.Max(100f, rt.rect.height * Owner._mapZoom);
                Owner._mapPanNorm -= new Vector2(delta.x / w, delta.y / h);
                Owner.ClampMapPan();
                Owner.UpdateMapViewportLive(false);
            }

            public void OnScroll(PointerEventData eventData)
            {
                if (Owner == null) return;
                float prevZoom = Owner._mapZoom;
                Owner._mapZoom = Mathf.Clamp(Owner._mapZoom + eventData.scrollDelta.y * 0.25f, 1.0f, 4.5f);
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
                        Owner._mapZoom = Mathf.Clamp(Owner._mapZoom + (curDist - prevDist) * 0.008f, 1.0f, 4.5f);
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
                        Owner._mapZoom = Mathf.Clamp(Owner._mapZoom + zoomDelta * 1.4f * Time.unscaledDeltaTime, 1.0f, 4.5f);
                        clusterChanged |= (prevZoom < 2.2f) != (Owner._mapZoom < 2.2f);
                        changed = true;
                    }
                }
#endif
                if (changed) Owner.ClampMapPan();
                Owner.UpdateMapViewportLive(clusterChanged);
            }
        }

        private PhoneCityMapJson _cachedCityMap;
        private string _activeMapCategoryFilter = "todos";
        private string _mapSearchQuery = string.Empty;
        private float _mapZoom = 1.0f;
        private Vector2 _mapPanNorm = new Vector2(0.5f, 0.5f);
        private bool _mapOpenedOnce;
        private string _selectedDestinationId = string.Empty;

        private Sprite _mapSolidSprite;
        private Sprite _mapCircleSprite;
        private Sprite _mapPlayerArrowSprite;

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
            txt.fontSize = 15;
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
                CenterMapOnWorldPoint(playerWorld, 1.85f);
            }

            // Aviso de modo vista previa cuando la ciudad aun esta cerrada
            if (cityLocked)
            {
                RectTransform previewCard = AddCard("MapPreviewBanner", 54, new Color(0.98f, 0.91f, 0.74f, 1f));
                Text previewTxt = AddFullText(previewCard, "Vista previa · La ciudad se abrirá más adelante.", 14, TextAnchor.MiddleCenter, GoldenTitle, true);
                previewTxt.raycastTarget = false;
            }

            // Barra de resumen y ruta activa
            BuildMapSummaryCard(playerWorld);

            // Buscador por nombre
            BuildMapSearchRow();

            // Filtros por categoria en una sola fila deslizable en crema con letra oscura >= 14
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

            // Lienzo Interactivo con RectMask2D, secciones, calles, plaza, pines agrupables, ruta y flecha en vivo
            BuildInteractiveMapViewport(player, playerWorld);

            // Ficha corta del lugar seleccionado con boton "Llevame ahi"
            BuildSelectedDestinationCard(playerWorld, cityLocked);

            // Directorio rapido de tiendas y lugares
            AddLabel(screenContent, "LUGARES Y TIENDAS", 14, TextAnchor.MiddleLeft, DarkText, true, 24);
            BuildDirectoryList(playerWorld, cityLocked);
        }

        private void BuildMapSummaryCard(Vector2 playerWorld)
        {
            RectTransform infoCard = AddCard("MapSummaryCard", 64, ScreenCreamColor);
            VerticalLayoutGroup ivlg = infoCard.gameObject.AddComponent<VerticalLayoutGroup>();
            ivlg.padding = new RectOffset(12, 12, 8, 8);
            ivlg.spacing = 2;
            ivlg.childControlWidth = true;
            ivlg.childControlHeight = true;
            ivlg.childForceExpandWidth = true;
            ivlg.childForceExpandHeight = false;

            if (GuiaCiudad.GuiaActiva && GuiaCiudad.DestinoActual != null)
            {
                float dist = GuiaCiudad.CalcularDistanciaRestante(playerWorld);
                int cuadras = GuiaCiudad.CalcularCuadras(dist);
                string tiempo = GuiaCiudad.FormatearTiempoCaminando(dist);
                AddLabel(infoCard, $"Ruta activa: {GuiaCiudad.DestinoActual.Nombre}", 15, TextAnchor.MiddleLeft, EmeraldGreen, true, 24);
                AddLabel(infoCard, $"{tiempo} · {GuiaCiudad.FormatearCuadras(cuadras)}", 14, TextAnchor.MiddleLeft, DarkText, false, 22);
            }
            else
            {
                CiudadSecciones.SeccionInfo sec = CiudadSecciones.SeccionEn(playerWorld);
                string secNombre = sec != null ? sec.NombreVisible : "Centro de Vicuña";
                int totalPois = _cachedCityMap != null && _cachedCityMap.pois != null ? _cachedCityMap.pois.Count : 0;
                AddLabel(infoCard, $"Estás en: {secNombre}", 15, TextAnchor.MiddleLeft, DarkText, true, 24);
                AddLabel(infoCard, $"{totalPois} lugares del centro · Toca un pin para ver detalles", 14, TextAnchor.MiddleLeft, MutedText, false, 22);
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
            Text txt = AddFullText(inputObj, _mapSearchQuery, 15, TextAnchor.MiddleLeft, DarkText);
            txt.rectTransform.offsetMin = new Vector2(10, 0);
            txt.rectTransform.offsetMax = new Vector2(-10, 0);
            Text hint = AddFullText(inputObj, "Buscar lugar o tienda...", 14, TextAnchor.MiddleLeft, MutedText);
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
            ble.minWidth = ble.preferredWidth = 84f;
            Image bImg = searchBtn.gameObject.AddComponent<Image>();
            bImg.sprite = _mapSolidSprite;
            bImg.color = MapActionOchre;
            Button btn = searchBtn.gameObject.AddComponent<Button>();
            btn.targetGraphic = bImg;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(() =>
            {
                _mapSearchQuery = input.text != null ? input.text.Trim() : string.Empty;
                ShowMapa();
            });
            Text bTxt = AddFullText(searchBtn, "Buscar", 14, TextAnchor.MiddleCenter, Color.white, true);
            bTxt.raycastTarget = false;
        }

        private void BuildInteractiveMapViewport(PlayerController player, Vector2 playerWorld)
        {
            float panelH = panel != null ? panel.rect.height : 0f;
            if (panelH < 200f)
                panelH = MobileTouchControlsUI.IsMobilePlatform() ? MobilePanelHeight : PanelHeight;
            float usableH = Mathf.Max(420f, panelH - 130f);
            int mapHeight = Mathf.Max(360, Mathf.RoundToInt(usableH * 0.54f));

            RectTransform mapCard = AddCard("MapViewportCard", mapHeight, new Color(0.90f, 0.87f, 0.78f, 1f));
            mapCard.gameObject.AddComponent<RectMask2D>();
            Image cardImg = mapCard.GetComponent<Image>();
            if (cardImg.sprite == null) cardImg.sprite = _mapSolidSprite;

            var inputHandler = mapCard.gameObject.AddComponent<MapViewportInputHandler>();
            inputHandler.Owner = this;

            _activeMapViewport = mapCard;
            _activeMapBindings.Clear();

            // 1. Capa de las 16 secciones (resaltando la seccion del jugador)
            CiudadSecciones.SeccionInfo playerSec = CiudadSecciones.SeccionEn(playerWorld);
            for (int i = 0; i < CiudadSecciones.Todas.Count; i++)
            {
                CiudadSecciones.SeccionInfo sec = CiudadSecciones.Todas[i];
                bool isPlayerHere = playerSec != null && string.Equals(playerSec.Id, sec.Id, StringComparison.Ordinal);

                Vector2 minDoc = GuiaCiudad.WorldToDoc(new Vector2(sec.Rect.xMin, sec.Rect.yMin));
                Vector2 maxDoc = GuiaCiudad.WorldToDoc(new Vector2(sec.Rect.xMax, sec.Rect.yMax));
                Vector2 centerDoc = (minDoc + maxDoc) * 0.5f;
                Vector2 normCenter = NormalizeMapCoord(centerDoc.x, centerDoc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);

                GameObject secGo = new GameObject("Sec_" + sec.Id, typeof(RectTransform), typeof(Image));
                secGo.transform.SetParent(mapCard, false);
                RectTransform srt = secGo.GetComponent<RectTransform>();
                Vector2 anchor = NormToViewportAnchor(normCenter, _mapZoom);
                srt.anchorMin = anchor;
                srt.anchorMax = anchor;
                srt.pivot = new Vector2(0.5f, 0.5f);
                srt.sizeDelta = new Vector2(76f, 48f);

                Image sImg = secGo.GetComponent<Image>();
                sImg.sprite = _mapSolidSprite;
                sImg.color = isPlayerHere
                    ? new Color(0.24f, 0.62f, 0.34f, 0.24f)
                    : new Color(0.45f, 0.36f, 0.24f, 0.06f);
                sImg.raycastTarget = false;

                Text sLbl = AddFullText(srt, $"{sec.Id} {sec.NombreVisible}", 14, TextAnchor.MiddleCenter,
                    isPlayerHere ? EmeraldGreen : new Color(0.32f, 0.24f, 0.16f, 0.72f), isPlayerHere);
                sLbl.resizeTextForBestFit = true;
                sLbl.resizeTextMinSize = 14;
                sLbl.resizeTextMaxSize = 14;
                sLbl.gameObject.SetActive(_mapZoom <= 1.85f);
                sLbl.raycastTarget = false;

                _activeMapBindings.Add(new MapViewportPinBinding
                {
                    Rect = srt,
                    NormPos = normCenter,
                    IsSectionLabel = true
                });
            }

            // 2. Plaza Gabriela Mistral destacada
            Vector2 plazaDoc = GuiaCiudad.WorldToDoc(new Vector2(56f, 27f));
            Vector2 plazaNorm = NormalizeMapCoord(plazaDoc.x, plazaDoc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);
            GameObject plazaGo = new GameObject("MapPlazaFill", typeof(RectTransform), typeof(Image));
            plazaGo.transform.SetParent(mapCard, false);
            RectTransform prt = plazaGo.GetComponent<RectTransform>();
            Vector2 pAnchor = NormToViewportAnchor(plazaNorm, _mapZoom);
            prt.anchorMin = pAnchor;
            prt.anchorMax = pAnchor;
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(36f, 28f);
            Image pImg = plazaGo.GetComponent<Image>();
            pImg.sprite = _mapSolidSprite;
            pImg.color = new Color(0.56f, 0.76f, 0.44f, 0.55f);
            pImg.raycastTarget = false;
            _activeMapBindings.Add(new MapViewportPinBinding { Rect = prt, NormPos = plazaNorm });

            // 3. Calles vectoriales + Ruta activa
            GameObject roadsGo = new GameObject("VicunaRoadVector", typeof(RectTransform), typeof(CanvasRenderer), typeof(VicunaRoadVectorGraphic));
            roadsGo.transform.SetParent(mapCard, false);
            RectTransform roadsRt = roadsGo.GetComponent<RectTransform>();
            roadsRt.anchorMin = Vector2.zero;
            roadsRt.anchorMax = Vector2.one;
            roadsRt.offsetMin = new Vector2(8f, 8f);
            roadsRt.offsetMax = new Vector2(-8f, -8f);

            _activeRoadGraphic = roadsGo.GetComponent<VicunaRoadVectorGraphic>();
            _activeRoadGraphic.raycastTarget = false;

            var lineSegments = new List<VicunaRoadVectorGraphic.RoadSegmentLine>(512);
            if (_cachedCityMap != null && _cachedCityMap.roads != null)
            {
                foreach (var road in _cachedCityMap.roads)
                {
                    if (road == null || road.segments == null) continue;
                    Color32 col = ResolveRoadColor(road.kind);
                    float w = ResolveRoadWidth(road.kind);
                    foreach (var seg in road.segments)
                    {
                        if (seg == null || seg.a == null || seg.b == null) continue;
                        lineSegments.Add(new VicunaRoadVectorGraphic.RoadSegmentLine
                        {
                            aNorm = NormalizeMapCoord(seg.a.x, seg.a.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY),
                            bNorm = NormalizeMapCoord(seg.b.x, seg.b.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY),
                            widthPx = w,
                            lineColor = col
                        });
                    }
                }
            }
            MapRenderedRoadSegmentCount = lineSegments.Count;
            _activeRoadGraphic.SetSegments(lineSegments);
            UpdateActiveRouteOnGraphic();
            _activeRoadGraphic.SetViewportTransform(_mapPanNorm, _mapZoom);

            // 4. Nombres de calles principales (sin taparse entre si)
            for (int i = 0; i < MainStreetLabels.Length; i++)
            {
                StreetLabelSpec sl = MainStreetLabels[i];
                Vector2 doc = GuiaCiudad.WorldToDoc(sl.WorldPos);
                Vector2 norm = NormalizeMapCoord(doc.x, doc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);
                GameObject lblGo = new GameObject("StreetLbl_" + sl.Name, typeof(RectTransform), typeof(Text));
                lblGo.transform.SetParent(roadsRt, false);
                RectTransform lrt = lblGo.GetComponent<RectTransform>();
                Vector2 a = NormToViewportAnchor(norm, _mapZoom);
                lrt.anchorMin = a;
                lrt.anchorMax = a;
                lrt.pivot = new Vector2(0.5f, 0.5f);
                lrt.sizeDelta = new Vector2(124f, 20f);
                Text stTxt = lblGo.GetComponent<Text>();
                stTxt.font = uiFont;
                stTxt.text = sl.Name;
                stTxt.fontSize = 14;
                stTxt.fontStyle = FontStyle.Bold;
                stTxt.alignment = TextAnchor.MiddleCenter;
                stTxt.color = new Color(0.24f, 0.18f, 0.12f, 0.78f);
                stTxt.raycastTarget = false;
                lblGo.SetActive(_mapZoom >= 1.35f);
                _activeMapBindings.Add(new MapViewportPinBinding
                {
                    Rect = lrt,
                    NormPos = norm,
                    IsStreetLabel = true,
                    Priority = sl.Priority
                });
            }

            // 5. Pines de todos los POIs del centro (con agrupacion por cercania al alejar)
            List<PhoneCityPoiDto> matchingPois = CollectMatchingPois();
            MapRenderedPoiCount = matchingPois.Count;
            BuildClusteredPoiPins(roadsRt, matchingPois);

            // 6. Pin Restaurante
            Vector2 restDoc = GuiaCiudad.WorldToDoc(new Vector2(56f, -11f));
            Vector2 restNorm = NormalizeMapCoord(restDoc.x, restDoc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);
            CreateFixedLivePin(roadsRt, "Pin_Restaurante", "R", new Color(0.84f, 0.28f, 0.16f), restNorm,
                () => SelectDestinationById(GuiaCiudad.IdRestaurante));

            // 7. Pin destino activo destacado
            if (GuiaCiudad.GuiaActiva && GuiaCiudad.DestinoActual != null)
            {
                Vector2 destDoc = GuiaCiudad.DestinoActual.PosicionMapaDoc;
                Vector2 destNorm = NormalizeMapCoord(destDoc.x, destDoc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);
                CreateFixedLivePin(roadsRt, "Pin_Destino", "★", new Color(0.11f, 0.48f, 0.86f), destNorm, null);
            }

            // 8. Flecha del jugador que gira y se mueve en vivo
            Vector2 playerDoc = GuiaCiudad.WorldToDoc(playerWorld);
            Vector2 playerNorm = NormalizeMapCoord(playerDoc.x, playerDoc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);
            _activePlayerArrowRt = CreatePlayerArrowPin(roadsRt, playerNorm, player != null ? player.FacingDirection : Vector2.down);

            // 9. Botones de control: Ver todo, Donde estoy, +, -
            CreateMapControlsOverlay(mapCard, playerWorld);

            // 10. Evitar que los nombres de calle se encimen segun el acercamiento
            UpdateStreetLabelVisibility();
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
                Vector2 seedNorm = NormalizeMapCoord(seed.x, seed.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);

                if (!useClusters)
                {
                    CreatePoiPin(viewport, seed, seedNorm);
                    continue;
                }

                var cluster = new List<PhoneCityPoiDto> { seed };
                Vector2 sumNorm = seedNorm;
                for (int j = i + 1; j < pois.Count; j++)
                {
                    if (visited[j]) continue;
                    Vector2 otherNorm = NormalizeMapCoord(pois[j].x, pois[j].y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);
                    if (Vector2.Distance(seedNorm, otherNorm) <= clusterRadiusNorm)
                    {
                        visited[j] = true;
                        cluster.Add(pois[j]);
                        sumNorm += otherNorm;
                    }
                }

                if (cluster.Count == 1)
                {
                    CreatePoiPin(viewport, seed, seedNorm);
                }
                else
                {
                    Vector2 avgNorm = sumNorm / cluster.Count;
                    CreateClusterPin(viewport, avgNorm, cluster.Count);
                }
            }
        }

        private void CreateClusterPin(RectTransform viewport, Vector2 norm, int count)
        {
            GameObject go = new GameObject($"Cluster_{count}", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(viewport, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            Vector2 anchor = NormToViewportAnchor(norm, _mapZoom);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(26f, 26f);

            Image img = go.GetComponent<Image>();
            img.sprite = _mapCircleSprite;
            img.color = MapActionOchre;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                _mapPanNorm = norm;
                _mapZoom = Mathf.Clamp(_mapZoom + 1.15f, 1.0f, 4.5f);
                ClampMapPan();
                ShowMapa();
            });

            Text lbl = AddFullText(rt, count.ToString(), 14, TextAnchor.MiddleCenter, Color.white, true);
            lbl.raycastTarget = false;

            _activeMapBindings.Add(new MapViewportPinBinding { Rect = rt, NormPos = norm });
        }

        private void CreatePoiPin(RectTransform viewport, PhoneCityPoiDto poi, Vector2 norm)
        {
            GameObject pinGo = new GameObject($"POI_{poi.id}", typeof(RectTransform), typeof(Image), typeof(Button));
            pinGo.transform.SetParent(viewport, false);
            RectTransform rt = pinGo.GetComponent<RectTransform>();
            Vector2 anchor = NormToViewportAnchor(norm, _mapZoom);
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

            _activeMapBindings.Add(new MapViewportPinBinding { Rect = rt, NormPos = norm });
        }

        private void CreateFixedLivePin(RectTransform viewport, string objName, string tag, Color color,
            Vector2 norm, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(viewport, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            Vector2 anchor = NormToViewportAnchor(norm, _mapZoom);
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

            Text lbl = AddFullText(rt, tag, 14, TextAnchor.MiddleCenter, Color.white, true);
            lbl.raycastTarget = false;

            _activeMapBindings.Add(new MapViewportPinBinding { Rect = rt, NormPos = norm });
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
            // Botones arriba a la izquierda: Ver todo / Donde estoy
            GameObject navStrip = new GameObject("MapNavControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            navStrip.transform.SetParent(mapCard, false);
            RectTransform nrt = navStrip.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0f, 1f);
            nrt.anchorMax = new Vector2(0f, 1f);
            nrt.pivot = new Vector2(0f, 1f);
            nrt.anchoredPosition = new Vector2(8f, -8f);
            nrt.sizeDelta = new Vector2(210f, 34f);

            HorizontalLayoutGroup nhlg = navStrip.GetComponent<HorizontalLayoutGroup>();
            nhlg.spacing = 6f;
            nhlg.childControlWidth = true;
            nhlg.childForceExpandWidth = true;
            nhlg.childControlHeight = true;

            CreateMapOverlayBtn(navStrip.transform, "Ver todo", () =>
            {
                _mapPanNorm = new Vector2(0.5f, 0.5f);
                _mapZoom = 1.0f;
                ShowMapa();
            });
            CreateMapOverlayBtn(navStrip.transform, "Dónde estoy", () =>
            {
                CenterMapOnWorldPoint(playerWorld, 2.25f);
                ShowMapa();
            });

            // Botones abajo a la derecha: + / -
            GameObject zoomStrip = new GameObject("ZoomControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            zoomStrip.transform.SetParent(mapCard, false);
            RectTransform srt = zoomStrip.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(1f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(1f, 0f);
            srt.anchoredPosition = new Vector2(-8f, 8f);
            srt.sizeDelta = new Vector2(96f, 34f);

            HorizontalLayoutGroup zhlg = zoomStrip.GetComponent<HorizontalLayoutGroup>();
            zhlg.spacing = 6f;
            zhlg.childControlWidth = true;
            zhlg.childForceExpandWidth = true;
            zhlg.childControlHeight = true;

            CreateMapOverlayBtn(zoomStrip.transform, "+", () =>
            {
                _mapZoom = Mathf.Clamp(_mapZoom + 0.5f, 1.0f, 4.5f);
                ClampMapPan();
                ShowMapa();
            });
            CreateMapOverlayBtn(zoomStrip.transform, "-", () =>
            {
                _mapZoom = Mathf.Clamp(_mapZoom - 0.5f, 1.0f, 4.5f);
                ClampMapPan();
                ShowMapa();
            });
        }

        private void CreateMapOverlayBtn(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("MapBtn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.sprite = _mapSolidSprite;
            img.color = new Color(0.24f, 0.17f, 0.12f, 0.92f);
            EnsureTouchHeight(img, 34f);

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(onClick);

            Text txt = AddFullText(go.GetComponent<RectTransform>(), label, 14, TextAnchor.MiddleCenter, Color.white, true);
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
                Text hint = AddFullText(emptyCard, "Elige un punto en el mapa o en la lista para ver horario, distancia e ir.", 14, TextAnchor.MiddleCenter, MutedText, false);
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
            AddLabel(card, $"{dest.TipoLegible}{horarioLine}", 14, TextAnchor.MiddleLeft, DarkText, false, 22);
            AddLabel(card, $"Distancia: {distStr} ({GuiaCiudad.FormatearTiempoCaminando(dist)})", 14, TextAnchor.MiddleLeft, MutedText, false, 22);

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
            AddLabel(infoCol, $"{d.TipoLegible} · {GuiaCiudad.FormatearCuadras(cuadras)}", 14, TextAnchor.MiddleLeft, MutedText, false, 20);

            Button rowBtn = card.gameObject.AddComponent<Button>();
            rowBtn.targetGraphic = card.GetComponent<Image>();
            ApplyButtonColors(rowBtn);
            rowBtn.onClick.AddListener(() => SelectDestinationById(d.Id));

            RectTransform btnCol = NewUIObject("BtnRowIr", card).GetComponent<RectTransform>();
            LayoutElement ble = btnCol.gameObject.AddComponent<LayoutElement>();
            ble.minWidth = ble.preferredWidth = 96f;
            ble.minHeight = ble.preferredHeight = 44f;

            Image bImg = btnCol.gameObject.AddComponent<Image>();
            bImg.sprite = _mapSolidSprite;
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

            Text btnTxt = AddFullText(btnCol, guided ? "En ruta" : "Ver / Ir", 14, TextAnchor.MiddleCenter, Color.white, true);
            btnTxt.raycastTarget = false;
        }

        private void SelectDestinationById(string id)
        {
            _selectedDestinationId = id;
            GuiaCiudad.DestinoCiudad dest = GuiaCiudad.BuscarDestino(id);
            if (dest != null)
            {
                CenterMapOnWorldPoint(dest.PosicionMundo, Mathf.Max(_mapZoom, 2.0f));
            }
            ShowMapa();
        }

        private void CenterMapOnWorldPoint(Vector2 worldPos, float zoom)
        {
            _mapZoom = Mathf.Clamp(zoom, 1.0f, 4.5f);
            Vector2 doc = GuiaCiudad.WorldToDoc(worldPos);
            _mapPanNorm = NormalizeMapCoord(doc.x, doc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);
            ClampMapPan();
        }

        private void ClampMapPan()
        {
            _mapPanNorm.x = Mathf.Clamp01(_mapPanNorm.x);
            _mapPanNorm.y = Mathf.Clamp01(_mapPanNorm.y);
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
                    Vector2 pDoc = GuiaCiudad.WorldToDoc(playerWorld);
                    norm = NormalizeMapCoord(pDoc.x, pDoc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY);
                    b.NormPos = norm;
                    ApplyPlayerArrowRotation(_activePlayerArrowRt, player != null ? player.FacingDirection : Vector2.down);
                }

                Vector2 anchor = NormToViewportAnchor(norm, _mapZoom);
                b.Rect.anchorMin = anchor;
                b.Rect.anchorMax = anchor;

                if (b.IsSectionLabel)
                {
                    Text t = b.Rect.GetComponentInChildren<Text>(true);
                    if (t != null) t.gameObject.SetActive(_mapZoom <= 1.85f);
                }
            }
            UpdateStreetLabelVisibility();
        }

        private void UpdateStreetLabelVisibility()
        {
            if (_activeMapViewport == null) return;
            float vw = _activeMapViewport.rect.width > 20f ? _activeMapViewport.rect.width : 420f;
            float vh = _activeMapViewport.rect.height > 20f ? _activeMapViewport.rect.height : 400f;

            var streetLabels = new List<MapViewportPinBinding>(12);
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

                float w = b.Rect.sizeDelta.x + 8f;
                float h = b.Rect.sizeDelta.y + 6f;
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

            var routeSegs = new List<VicunaRoadVectorGraphic.RoadSegmentLine>(GuiaCiudad.RutaActual.Count);
            for (int i = 0; i < GuiaCiudad.RutaActual.Count - 1; i++)
            {
                Vector2 aDoc = GuiaCiudad.WorldToDoc(GuiaCiudad.RutaActual[i]);
                Vector2 bDoc = GuiaCiudad.WorldToDoc(GuiaCiudad.RutaActual[i + 1]);
                routeSegs.Add(new VicunaRoadVectorGraphic.RoadSegmentLine
                {
                    aNorm = NormalizeMapCoord(aDoc.x, aDoc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY),
                    bNorm = NormalizeMapCoord(bDoc.x, bDoc.y, _mapMinX, _mapSpanX, _mapMinY, _mapSpanY),
                    widthPx = 4.6f,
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
            }
            if (_cachedCityMap == null)
            {
                _cachedCityMap = new PhoneCityMapJson();
            }
        }

        private void ComputeCityMapBounds(out float minX, out float maxX, out float minY, out float maxY)
        {
            minX = -310f; maxX = 400f; minY = -115f; maxY = 285f;
            if (_cachedCityMap == null || _cachedCityMap.pois == null || _cachedCityMap.pois.Count == 0) return;

            minX = float.MaxValue; maxX = float.MinValue;
            minY = float.MaxValue; maxY = float.MinValue;
            foreach (var p in _cachedCityMap.pois)
            {
                if (p == null) continue;
                if (p.x < minX) minX = p.x;
                if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y;
                if (p.y > maxY) maxY = p.y;
            }
            minX -= 22f; maxX += 22f; minY -= 20f; maxY += 20f;
        }

        private static Vector2 NormalizeMapCoord(float x, float y, float minX, float spanX, float minY, float spanY)
        {
            return new Vector2((x - minX) / spanX, (y - minY) / spanY);
        }

        private Vector2 NormToViewportAnchor(Vector2 norm, float zoom)
        {
            return (norm - _mapPanNorm) * zoom + new Vector2(0.5f, 0.5f);
        }

        private static Color32 ResolveRoadColor(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return new Color32(120, 114, 102, 220);
            if (kind.Contains("primary") || kind.Contains("secondary")) return new Color32(182, 128, 62, 245);
            if (kind.Contains("pedestrian") || kind.Contains("footway")) return new Color32(106, 152, 92, 220);
            return new Color32(115, 118, 126, 225);
        }

        private static float ResolveRoadWidth(string kind)
        {
            if (string.IsNullOrEmpty(kind)) return 2.2f;
            if (kind.Contains("primary") || kind.Contains("secondary")) return 3.6f;
            if (kind.Contains("pedestrian") || kind.Contains("footway")) return 1.8f;
            return 2.4f;
        }

        private void CreateScrollableMapFilterRow(string rowName, (string id, string label)[] items)
        {
            RectTransform row = AddCard(rowName, 48, new Color(0.95f, 0.91f, 0.82f, 0.95f));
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
                le.minHeight = le.preferredHeight = 38f;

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

                Text txt = AddFullText(bRt, item.label, 14, TextAnchor.MiddleCenter, DarkText, active);
                txt.resizeTextForBestFit = false;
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
