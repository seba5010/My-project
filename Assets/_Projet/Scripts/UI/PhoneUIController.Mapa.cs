using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.PlayerInput;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.UI
{
    public partial class PhoneUIController
    {
        private static readonly Color MapActionOchre = new Color(0.62f, 0.35f, 0.08f);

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

        private struct StoreDirectoryEntry
        {
            public string shopID;
            public string title;
            public string merchant;
            public string specialty;
            public Vector2 worldPos;
            public int reqLevel;
        }

        private static readonly StoreDirectoryEntry[] VicunaStoreDirectory =
        {
            new StoreDirectoryEntry { shopID = "shop_marina",      title = "Pescadería de Marina",       merchant = "Marina",    specialty = "Salmón, Alga Nori",                  worldPos = new Vector2(-18f, 21f), reqLevel = 2 },
            new StoreDirectoryEntry { shopID = "shop_bruno",       title = "Carnicería de Bruno",        merchant = "Bruno",     specialty = "Vacuno, Cerdo, Pollo, Vienesas",     worldPos = new Vector2(-12f, 21f), reqLevel = 1 },
            new StoreDirectoryEntry { shopID = "shop_elena",       title = "Verdulería de Elena",        merchant = "Elena",     specialty = "Frutillas, Limón, Papas, Lechuga",   worldPos = new Vector2(-6f,  21f), reqLevel = 1 },
            new StoreDirectoryEntry { shopID = "shop_tomas",       title = "Panadería de Tomás",         merchant = "Tomás",     specialty = "Harina, Queso, Leche, Pan",          worldPos = new Vector2(0f,   21f), reqLevel = 1 },
            new StoreDirectoryEntry { shopID = "shop_condimentos", title = "Especias del Valle",         merchant = "Don Eliseo", specialty = "Orégano, Comino, Ají, Sal de Mar",   worldPos = new Vector2(6f,   21f), reqLevel = 1 },
            new StoreDirectoryEntry { shopID = "shop_amelia",      title = "Bazar de Amelia",            merchant = "Amelia",    specialty = "Cocinas, Hornos, Freidoras",         worldPos = new Vector2(12f,  21f), reqLevel = 3 },
            new StoreDirectoryEntry { shopID = "shop_sofia",       title = "Paisajismo de Sofía",        merchant = "Sofía",     specialty = "Parcelas de Cultivo y Decoración",   worldPos = new Vector2(18f,  21f), reqLevel = 2 }
        };

        private PhoneCityMapJson _cachedCityMap;
        private string _activeMapCategoryFilter = "todos";
        private float _mapZoom = 1.0f;
        private string _selectedGuidanceShopId = "";
        private string _selectedPoiSummary = "Toca un marcador para ver detalles del punto de Vicuña.";

        public int MapRenderedPoiCount { get; private set; }
        public int MapRenderedRoadSegmentCount { get; private set; }

        private sealed class CityGateTabVisibility : MonoBehaviour
        {
            private void OnEnable()
            {
                if (!VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _))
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

            // En lanzamiento la ciudad no existe: ocultar acceso al mapa (gated igual que otros flujos de ciudad).
            // La pestaña también se auto-oculta si código externo intenta reactivarla mientras la ciudad siga bloqueada.
            mapTab.gameObject.AddComponent<CityGateTabVisibility>();
            mapTab.gameObject.SetActive(!IsBuildModeBlocked && VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _));
        }

        public void ShowMapa()
        {
            if (!VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _))
            {
                // Lanzamiento: ciudad no disponible. Mensaje neutro si se llega a abrir por cualquier ruta.
                MapRenderedPoiCount = 0;
                MapRenderedRoadSegmentCount = 0;
                BeginScreen(View.Mapa, "MAPA");
                RectTransform lockedCard = AddCard("MapLockedCard", 96, ScreenCreamColor);
                VerticalLayoutGroup lockedLayout = lockedCard.gameObject.AddComponent<VerticalLayoutGroup>();
                lockedLayout.padding = new RectOffset(16, 16, 16, 16);
                lockedLayout.childControlWidth = true;
                lockedLayout.childControlHeight = true;
                lockedLayout.childForceExpandWidth = true;
                lockedLayout.childForceExpandHeight = false;
                Text lockedMsg = AddLabel(lockedCard, "El mapa de la ciudad estará disponible próximamente.", 15, TextAnchor.MiddleCenter, DarkText, false, 56);
                lockedMsg.horizontalOverflow = HorizontalWrapMode.Wrap;
                lockedMsg.verticalOverflow = VerticalWrapMode.Overflow;
                return;
            }

            BeginScreen(View.Mapa, "MAPA DE VICUÑA 2026");
            EnsureCityMapLoaded();

            // 1. Resumen / Guía activa
            RectTransform infoCard = AddCard("MapSummaryCard", 84, ScreenCreamColor);
            VerticalLayoutGroup ivlg = infoCard.gameObject.AddComponent<VerticalLayoutGroup>();
            ivlg.padding = new RectOffset(12, 12, 8, 8);
            ivlg.spacing = 4;
            ivlg.childControlWidth = true;
            ivlg.childControlHeight = true;
            ivlg.childForceExpandWidth = true;
            ivlg.childForceExpandHeight = false;

            int totalPois = _cachedCityMap != null && _cachedCityMap.pois != null ? _cachedCityMap.pois.Count : 0;
            int totalRoads = _cachedCityMap != null && _cachedCityMap.roads != null ? _cachedCityMap.roads.Count : 0;
            AddLabel(infoCard, $"Calles: {totalRoads}  |  Puntos de interés: {totalPois}", 15, TextAnchor.MiddleLeft, DarkText, true, 22);
            Text detailLbl = AddLabel(infoCard, _selectedPoiSummary, 13, TextAnchor.UpperLeft, MutedText, false, 34);
            detailLbl.horizontalOverflow = HorizontalWrapMode.Wrap;

            // 2. Filtros por categoría
            CreateMapFilterRow("MapFiltersRow1", new[]
            {
                ("todos", "Todos"),
                ("patrimonio", "Patrimonio"),
                ("gastronomia", "Gastronomía"),
                ("comercio_servicios", "Comercio")
            });
            CreateMapFilterRow("MapFiltersRow2", new[]
            {
                ("alojamiento", "Alojamiento"),
                ("educacion", "Educación"),
                ("equipamiento", "Equipamiento"),
                ("espacio_publico", "Plaza")
            });

            // 3. Lienzo Interactivo con las 132 calles OSM + 45 POIs + Pines en vivo
            RectTransform mapCard = AddCard("MapViewportCard", 280, new Color(0.90f, 0.87f, 0.78f, 1f));
            mapCard.gameObject.AddComponent<RectMask2D>();

            GameObject roadsGo = new GameObject("VicunaRoadVector", typeof(RectTransform), typeof(CanvasRenderer), typeof(VicunaRoadVectorGraphic));
            roadsGo.transform.SetParent(mapCard, false);
            RectTransform roadsRt = roadsGo.GetComponent<RectTransform>();
            roadsRt.anchorMin = Vector2.zero;
            roadsRt.anchorMax = Vector2.one;
            roadsRt.offsetMin = new Vector2(8f, 8f);
            roadsRt.offsetMax = new Vector2(-8f, -8f);

            VicunaRoadVectorGraphic roadGraphic = roadsGo.GetComponent<VicunaRoadVectorGraphic>();
            roadGraphic.raycastTarget = false;

            ComputeCityMapBounds(out float minX, out float maxX, out float minY, out float maxY);
            float spanX = Mathf.Max(1f, maxX - minX);
            float spanY = Mathf.Max(1f, maxY - minY);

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
                            aNorm = NormalizeMapCoord(seg.a.x, seg.a.y, minX, spanX, minY, spanY),
                            bNorm = NormalizeMapCoord(seg.b.x, seg.b.y, minX, spanX, minY, spanY),
                            widthPx = w,
                            lineColor = col
                        });
                    }
                }
            }
            MapRenderedRoadSegmentCount = lineSegments.Count;
            roadGraphic.SetSegments(lineSegments);
            roadGraphic.SetViewportTransform(new Vector2(0.5f, 0.5f), _mapZoom);

            // Marcadores de los 45 POIs filtrables con los sprites marcador_*
            int poiShown = 0;
            if (_cachedCityMap != null && _cachedCityMap.pois != null)
            {
                foreach (var poi in _cachedCityMap.pois)
                {
                    if (poi == null) continue;
                    if (_activeMapCategoryFilter != "todos" &&
                        !string.Equals(poi.category, _activeMapCategoryFilter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    Vector2 norm = NormalizeMapCoord(poi.x, poi.y, minX, spanX, minY, spanY);
                    if (!IsNormVisibleInViewport(norm, _mapZoom)) continue;

                    Vector2 anchorNorm = NormToViewportAnchor(norm, _mapZoom);
                    CreatePoiPin(roadsRt, poi, anchorNorm, detailLbl);
                    poiShown++;
                }
            }
            MapRenderedPoiCount = poiShown;

            // Pines en vivo: Restaurante Villa del Chef y Jugador
            Vector2 restNorm = NormalizeMapCoord(0f, 0f, minX, spanX, minY, spanY);
            if (IsNormVisibleInViewport(restNorm, _mapZoom))
            {
                CreateWorldLivePin(roadsRt, "Pin_Restaurante", "R", new Color(0.84f, 0.28f, 0.16f),
                    NormToViewportAnchor(restNorm, _mapZoom), "Restaurante Villa del Chef (Plaza Centro)");
            }

            PlayerController player = FindAnyObjectByType<PlayerController>();
            Vector2 playerWorld = player != null ? (Vector2)player.transform.position : Vector2.zero;
            // Escala aproximada Vicuña documental (~1.5m/u) respecto a Plaza centro
            Vector2 playerDoc = WorldToMapDocApprox(playerWorld);
            Vector2 playerNorm = NormalizeMapCoord(playerDoc.x, playerDoc.y, minX, spanX, minY, spanY);
            if (IsNormVisibleInViewport(playerNorm, _mapZoom))
            {
                CreateWorldLivePin(roadsRt, "Pin_Jugador", "TU", new Color(0.12f, 0.58f, 0.92f),
                    NormToViewportAnchor(playerNorm, _mapZoom), $"Tu posición actual ({playerWorld.x:0.0}, {playerWorld.y:0.0})");
            }

            // Controles rápidos de Zoom dentro del mapa
            CreateMapZoomStrip(mapCard);

            // 4. Directorio interactivo de los 7 puestos del bulevar comercial
            AddLabel(screenContent != null ? screenContent : mapCard, "DIRECTORIO DE TIENDAS Y NAVEGACIÓN", 14, TextAnchor.MiddleLeft, DarkText, true, 24);
            foreach (StoreDirectoryEntry store in VicunaStoreDirectory)
            {
                AddStoreDirectoryRow(store, playerWorld, detailLbl);
            }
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

        private static Vector2 NormToViewportAnchor(Vector2 norm, float zoom)
        {
            return (norm - new Vector2(0.5f, 0.5f)) * zoom + new Vector2(0.5f, 0.5f);
        }

        private static bool IsNormVisibleInViewport(Vector2 norm, float zoom)
        {
            Vector2 a = NormToViewportAnchor(norm, zoom);
            return a.x >= 0.02f && a.x <= 0.98f && a.y >= 0.02f && a.y <= 0.98f;
        }

        private static Vector2 WorldToMapDocApprox(Vector2 world)
        {
            // Plaza centro en mundo (~42,14) corresponde aprox a documento (0,0) alrededor Torre Bauer (-50,35)
            return new Vector2((world.x - 42f) * 1.5f, (world.y - 14f) * 1.5f);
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

        private void CreateMapFilterRow(string rowName, (string id, string label)[] items)
        {
            RectTransform row = AddCard(rowName, 36);
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6;
            hlg.padding = new RectOffset(4, 4, 2, 2);
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            foreach (var item in items)
            {
                string catId = item.id;
                bool active = string.Equals(_activeMapCategoryFilter, catId, StringComparison.OrdinalIgnoreCase);
                RectTransform bRt = NewUIObject("Filter_" + catId, row).GetComponent<RectTransform>();
                Image img = bRt.gameObject.AddComponent<Image>();
                EnsureTouchHeight(img, row.GetComponent<LayoutElement>().minHeight - hlg.padding.vertical);
                img.sprite = LoadSprite("UI/Buttons/ui_button_secondary_9slice");
                if (img.sprite != null) img.type = Image.Type.Sliced;
                img.color = active ? MapActionOchre : new Color(0.45f, 0.34f, 0.26f);

                Button btn = bRt.gameObject.AddComponent<Button>();
                btn.targetGraphic = img;
                ApplyButtonColors(btn);
                btn.onClick.AddListener(() =>
                {
                    _activeMapCategoryFilter = catId;
                    ShowMapa();
                });

                Text txt = AddFullText(bRt, item.label, 12, TextAnchor.MiddleCenter, Color.white, true);
                txt.raycastTarget = false;
            }
        }

        private void CreatePoiPin(RectTransform viewport, PhoneCityPoiDto poi, Vector2 anchorNorm, Text detailLbl)
        {
            GameObject pinGo = new GameObject($"POI_{poi.id}", typeof(RectTransform), typeof(Image), typeof(Button));
            pinGo.transform.SetParent(viewport, false);
            RectTransform rt = pinGo.GetComponent<RectTransform>();
            rt.anchorMin = anchorNorm;
            rt.anchorMax = anchorNorm;
            rt.pivot = new Vector2(0.5f, 0.2f);
            rt.sizeDelta = new Vector2(18f, 22f);

            Image img = pinGo.GetComponent<Image>();
            string markerName = $"Urban/Vicuna2026/Marcadores/marcador_{poi.category}";
            Sprite sp = (LoadSprite(markerName) is var spriteRef && spriteRef != null ? spriteRef : LoadSprite("Urban/Vicuna2026/Marcadores/marcador_otros"));
            if (sp != null)
            {
                img.sprite = sp;
                img.preserveAspect = true;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.82f, 0.32f, 0.24f, 0.95f);
            }

            Button btn = pinGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                _selectedPoiSummary = $"<b>{poi.name}</b> ({poi.category}) [{poi.x:0.0}, {poi.y:0.0}]";
                if (detailLbl != null) detailLbl.text = _selectedPoiSummary;
            });
        }

        private void CreateWorldLivePin(RectTransform viewport, string name, string tag, Color color,
            Vector2 anchorNorm, string tooltipSummary)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(viewport, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorNorm;
            rt.anchorMax = anchorNorm;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(22f, 22f);

            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;

            Text lbl = AddFullText(rt, tag, 11, TextAnchor.MiddleCenter, Color.white, true);
            lbl.raycastTarget = false;
        }

        private void CreateMapZoomStrip(Transform mapCard)
        {
            GameObject strip = new GameObject("ZoomControls", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            strip.transform.SetParent(mapCard, false);
            RectTransform srt = strip.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(1f, 0f);
            srt.anchorMax = new Vector2(1f, 0f);
            srt.pivot = new Vector2(1f, 0f);
            srt.anchoredPosition = new Vector2(-8f, 8f);
            srt.sizeDelta = new Vector2(108f, 30f);

            HorizontalLayoutGroup hlg = strip.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true;

            CreateZoomBtn(strip.transform, "+", () =>
            {
                _mapZoom = Mathf.Clamp(_mapZoom + 0.35f, 1.0f, 3.1f);
                ShowMapa();
            });
            CreateZoomBtn(strip.transform, "-", () =>
            {
                _mapZoom = Mathf.Clamp(_mapZoom - 0.35f, 1.0f, 3.1f);
                ShowMapa();
            });
        }

        private void CreateZoomBtn(Transform parent, string symbol, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = new GameObject("Zoom_" + symbol, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = new Color(0.25f, 0.19f, 0.14f, 0.92f);
            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            Text txt = AddFullText(go.GetComponent<RectTransform>(), symbol, 16, TextAnchor.MiddleCenter, Color.white, true);
            txt.raycastTarget = false;
        }

        private void AddStoreDirectoryRow(StoreDirectoryEntry store, Vector2 playerWorld, Text detailLbl)
        {
            bool guided = string.Equals(_selectedGuidanceShopId, store.shopID, StringComparison.Ordinal);
            Color rowTint = guided ? new Color(0.84f, 0.94f, 0.78f, 1f) : ScreenCreamColor;
            RectTransform card = AddCard("StoreDir_" + store.shopID, 84, rowTint);

            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 8, 8);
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

            float dist = Vector2.Distance(playerWorld, store.worldPos);
            AddLabel(infoCol, $"{store.title} ({store.merchant})  |  Niv.{store.reqLevel}", 14, TextAnchor.MiddleLeft, DarkText, true, 20);
            AddLabel(infoCol, $"{store.specialty}  ·  ~{dist:0}m | 06:00-20:30", 12, TextAnchor.MiddleLeft, MutedText, false, 20);

            RectTransform btnCol = NewUIObject("GuideBtn", card).GetComponent<RectTransform>();
            LayoutElement ble = btnCol.gameObject.AddComponent<LayoutElement>();
            ble.minWidth = ble.preferredWidth = 86f;
            ble.minHeight = ble.preferredHeight = 36f;

            Image bImg = btnCol.gameObject.AddComponent<Image>();
            EnsureTouchHeight(bImg, ble.minHeight);
            bImg.sprite = LoadSprite("UI/Buttons/ui_button_primary_9slice");
            if (bImg.sprite != null) bImg.type = Image.Type.Sliced;
            bImg.color = guided ? new Color(0.22f, 0.56f, 0.28f) : MapActionOchre;

            Button btn = btnCol.gameObject.AddComponent<Button>();
            btn.targetGraphic = bImg;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(() => GuideToStore(store, detailLbl));

            Text btnTxt = AddFullText(btnCol, guided ? "EN RUTA" : "IR", 13, TextAnchor.MiddleCenter, Color.white, true);
            btnTxt.raycastTarget = false;
        }

        private void GuideToStore(StoreDirectoryEntry store, Text detailLbl)
        {
            _selectedGuidanceShopId = store.shopID;
            _selectedPoiSummary = $"Ruta hacia <b>{store.title}</b> ({store.merchant}) en ({store.worldPos.x:0}, {store.worldPos.y:0}).";
            if (detailLbl != null) detailLbl.text = _selectedPoiSummary;

            VendorBuilding target = null;
            foreach (VendorBuilding vb in FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include))
            {
                if (vb != null && string.Equals(vb.shopID, store.shopID, StringComparison.OrdinalIgnoreCase))
                {
                    target = vb;
                    break;
                }
            }

            if (target != null && CameraController2D.Instance != null)
            {
                CameraController2D.Instance.FocusOn(target.transform.position);
            }
            if (target != null)
            {
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"Destino: {store.title}", target.transform.position + Vector3.up * 2.2f,
                    new Color(1f, 0.92f, 0.45f));
            }
            ShowMapa();
        }
    }
}
