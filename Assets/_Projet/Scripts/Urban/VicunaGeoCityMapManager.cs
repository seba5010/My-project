using UnityEngine;
using System;
using System.Collections.Generic;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Master Manager for the 45 POI complement and OpenStreetMap road network of Vicuña (2026).
    /// Handles loading, deserialization, isolated hierarchy generation, and runtime inspection.
    /// Ensures 0 collision interference with restaurant gameplay.
    /// </summary>
    [ExecuteInEditMode]
    public class VicunaGeoCityMapManager : MonoBehaviour
    {
        public static VicunaGeoCityMapManager Instance { get; private set; }

        private const string ResourcePath = "Urban/Vicuna2026/city_map";

        [System.Serializable]
        public class CityMapData
        {
            public int schema;
            public double referenceLat;
            public double referenceLon;
            public float metersPerUnit;
            public string attribution;
            public string poiSource;
            public List<string> warnings;
            public List<POIData> pois;
            public List<RoadData> roads;
        }

        [System.Serializable]
        public class POIData
        {
            public string id;
            public string name;
            public string category;
            public string evidence;
            public string status;
            public string resource;
            public bool specificAsset;
            public float x;
            public float y;
        }

        [System.Serializable]
        public class RoadData
        {
            public string id;
            public string name;
            public string kind;
            public List<RoadSegment> segments;
        }

        [System.Serializable]
        public class RoadSegment
        {
            public Vector2Point a;
            public Vector2Point b;
        }

        [System.Serializable]
        public class Vector2Point
        {
            public float x;
            public float y;
        }

        [Header("Configuration")]
        public bool buildOnAwake = false;
        public bool instantiateVisualMarkers = true;
        public bool visualizeRoadGizmos = true;
        public bool renderRuntimeRoads = false;
        public float markerScale = 1f;

        [Header("Runtime State")]
        [SerializeField] private int loadedPoiCount = 0;
        [SerializeField] private int loadedRoadCount = 0;

        private CityMapData cachedData = null;

        public CityMapData MapData
        {
            get
            {
                if (cachedData == null) LoadData();
                return cachedData;
            }
        }

        public int TotalPOIs => MapData?.pois != null ? MapData.pois.Count : 0;
        public int TotalRoads => MapData?.roads != null ? MapData.roads.Count : 0;
        public bool IsMapLoaded => TotalPOIs == 45;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this && Application.isPlaying)
            {
                Destroy(gameObject);
                return;
            }

            LoadData();

            if (Application.isPlaying && buildOnAwake)
            {
                BuildMap(transform);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Loads and parses the canonical city_map.json resource.
        /// </summary>
        public bool LoadData()
        {
            TextAsset textAsset = Resources.Load<TextAsset>(ResourcePath);
            if (textAsset == null)
            {
                Debug.LogError($"[VicunaGeoCityMapManager] No se encontró el recurso TextAsset en '{ResourcePath}'.", this);
                return false;
            }

            try
            {
                cachedData = JsonUtility.FromJson<CityMapData>(textAsset.text);
                if (cachedData == null || cachedData.pois == null)
                {
                    Debug.LogError("[VicunaGeoCityMapManager] Error deserializando city_map.json: Estructura nula o inválida.", this);
                    return false;
                }

                loadedPoiCount = cachedData.pois.Count;
                loadedRoadCount = cachedData.roads != null ? cachedData.roads.Count : 0;

                Debug.Log($"[VicunaGeoCityMapManager] city_map.json cargado exitosamente: {loadedPoiCount} POIs, {loadedRoadCount} Ejes Viales OSM.", this);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[VicunaGeoCityMapManager] Excepción al parsear city_map.json: {ex.Message}", this);
                return false;
            }
        }

        /// <summary>
        /// Builds the isolated map hierarchy containing all 45 POIs and road lines.
        /// Guaranteed not to duplicate existing nodes.
        /// </summary>
        public void BuildMap(Transform parentRoot)
        {
            if (parentRoot == null) parentRoot = transform;

            if (cachedData == null && !LoadData()) return;

            ClearMap(parentRoot);

            // 1. Create Sub-containers
            GameObject poiRoot = new GameObject("01_POIs_45_Documentales");
            poiRoot.transform.SetParent(parentRoot, false);

            GameObject roadRoot = new GameObject("02_OSM_Road_Centerlines_132");
            roadRoot.transform.SetParent(parentRoot, false);

            // 2. Instantiate 45 POI Markers
            if (instantiateVisualMarkers && cachedData.pois != null)
            {
                foreach (POIData poi in cachedData.pois)
                {
                    GameObject poiGo = new GameObject($"{poi.id}__{poi.name}");
                    poiGo.transform.SetParent(poiRoot.transform, false);
                    poiGo.transform.localPosition = new Vector3(poi.x, poi.y, 0f);
                    poiGo.transform.localScale = Vector3.one * markerScale;

                    // Add GeoMarker Component
                    VicunaGeoMarker marker = poiGo.AddComponent<VicunaGeoMarker>();
                    marker.markerId = poi.id;
                    marker.poiName = poi.name;
                    marker.category = poi.category;
                    marker.evidence = poi.evidence;
                    marker.status = poi.status;
                    marker.isSpecificAsset = poi.specificAsset;

                    // Add SpriteRenderer with Category Marker
                    Sprite markerSprite = Resources.Load<Sprite>($"Urban/Vicuna2026/Marcadores/marcador_{poi.category}");
                    if (markerSprite != null)
                    {
                        SpriteRenderer sr = poiGo.AddComponent<SpriteRenderer>();
                        sr.sprite = markerSprite;
                        sr.sortingOrder = 2; // Above background, below main gameplay props
                        sr.color = Color.white;
                    }
                }
            }

            if (renderRuntimeRoads && cachedData.roads != null)
            {
                BuildRuntimeRoadLines(roadRoot.transform);
            }

            Debug.Log($"[VicunaGeoCityMapManager] Mapa construido con éxito en '{parentRoot.name}': {cachedData.pois.Count} POIs generados.", this);
        }

        public void BuildRuntimeRoadLines(Transform roadRoot)
        {
            if (roadRoot == null || MapData == null || MapData.roads == null) return;
            Shader spriteShader = Shader.Find("Sprites/Default");
            Material sharedLineMat = spriteShader != null ? new Material(spriteShader) : null;

            foreach (RoadData road in MapData.roads)
            {
                if (road == null || road.segments == null || road.segments.Count == 0) continue;
                GameObject lineGo = new GameObject($"Road_{road.id}_{road.name}", typeof(LineRenderer));
                lineGo.transform.SetParent(roadRoot, false);
                LineRenderer lr = lineGo.GetComponent<LineRenderer>();
                lr.useWorldSpace = false;
                lr.sortingOrder = 1;
                lr.startWidth = lr.endWidth = road.kind != null && road.kind.Contains("primary") ? 0.35f : 0.22f;
                Color c = GetRoadKindColor(road.kind);
                lr.startColor = lr.endColor = c;
                if (sharedLineMat != null) lr.sharedMaterial = sharedLineMat;

                lr.positionCount = road.segments.Count + 1;
                lr.SetPosition(0, new Vector3(road.segments[0].a.x, road.segments[0].a.y, 0f));
                for (int i = 0; i < road.segments.Count; i++)
                {
                    lr.SetPosition(i + 1, new Vector3(road.segments[i].b.x, road.segments[i].b.y, 0f));
                }
            }
        }

        /// <summary>
        /// Clears all map children safely (deferred in play mode, immediate in edit mode).
        /// </summary>
        public void ClearMap(Transform parentRoot)
        {
            if (parentRoot == null) parentRoot = transform;

            for (int i = parentRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = parentRoot.GetChild(i);
                if (Application.isPlaying)
                {
                    child.gameObject.SetActive(false);
                    child.SetParent(null, true);
                    Destroy(child.gameObject);
                }
                else
                {
                    DestroyImmediate(child.gameObject);
                }
            }
        }

        /// <summary>
        /// Retrieves a specific POI by ID (VIC-001 .. VIC-045).
        /// </summary>
        public POIData GetPOI(string id)
        {
            if (MapData == null || MapData.pois == null) return null;
            return MapData.pois.Find(p => string.Equals(p.id, id, StringComparison.OrdinalIgnoreCase));
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            if (!visualizeRoadGizmos || MapData == null || MapData.roads == null) return;

            // Draw OSM Road Centerlines in Editor SceneView
            foreach (RoadData road in MapData.roads)
            {
                Color roadColor = GetRoadKindColor(road.kind);
                Gizmos.color = roadColor;

                if (road.segments != null)
                {
                    foreach (RoadSegment seg in road.segments)
                    {
                        if (seg.a != null && seg.b != null)
                        {
                            Vector3 pA = transform.TransformPoint(new Vector3(seg.a.x, seg.a.y, 0f));
                            Vector3 pB = transform.TransformPoint(new Vector3(seg.b.x, seg.b.y, 0f));
                            Gizmos.DrawLine(pA, pB);
                        }
                    }
                }
            }
        }

        private Color GetRoadKindColor(string kind)
        {
            switch (kind?.ToLowerInvariant())
            {
                case "primary":
                case "secondary":
                    return new Color(1f, 0.6f, 0.1f, 0.65f); // Amber / Highway
                case "pedestrian":
                case "footway":
                    return new Color(0.2f, 0.85f, 0.4f, 0.65f); // Green / Pedestrian
                case "residential":
                default:
                    return new Color(0.4f, 0.65f, 0.85f, 0.5f); // Blue-grey / Residential
            }
        }
#endif
    }
}
