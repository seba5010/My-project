using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.URBAN
{
    /// <summary>Geographic reference layer from the Word. Not restaurant navigation or building footprints.</summary>
    public class VicunaDocumentationMap : MonoBehaviour
    {
        [Serializable] public class Point
        {
            public string id, name, category, evidence, status;
            public float x, y;
        }
        [Serializable] public class Segment { public Vector2 a, b; }
        [Serializable] public class Road { public string id, name, kind; public Segment[] segments; }
        [Serializable] public class Polygon { public string id, name, kind; public Vector2[] points; }
        [Serializable] public class MapData
        {
            public int schema;
            public double referenceLat, referenceLon;
            public float metersPerUnit;
            public string attribution, poiSource;
            public string[] warnings;
            public Point[] pois;
            public Road[] roads;
            public Polygon[] polygons;
        }

        public string resourcePath = "Urban/Vicuna2026/city_map";
        public bool buildOnStart = true;
        public Camera mapCamera;
        public MapData Data { get; private set; }
        public Bounds MapBounds { get; private set; }
        public int PointCount => Data == null || Data.pois == null ? 0 : Data.pois.Length;
        public int RoadSegmentCount { get; private set; }
        private Transform generated;
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly List<Renderer> pointLabels = new List<Renderer>();
        private Vector2 scroll;
        private string search = "";
        private Point selected;
        private Vector3 dragStart;
        private Material roadMaterial, outlineMaterial, parkMaterial, footprintMaterial;

        private void Start() { if (buildOnStart) Rebuild(); }

        public void Rebuild()
        {
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null) throw new InvalidOperationException("Missing Word reference map data: " + resourcePath);
            MapData next = JsonUtility.FromJson<MapData>(asset.text);
            if (next == null || next.schema != 1 || next.pois == null || next.roads == null || next.metersPerUnit <= 0)
                throw new InvalidOperationException("Invalid map schema");
            var ids = new HashSet<string>();
            foreach (Point p in next.pois)
                if (string.IsNullOrEmpty(p.id) || !ids.Add(p.id) || !Finite(p.x) || !Finite(p.y))
                    throw new InvalidOperationException("Invalid or repeated Word point");
            ClearGenerated();
            Data = next;
            RoadSegmentCount = 0;
            generated = new GameObject("Word_Map_Reference_Layers").transform;
            generated.SetParent(transform, false);
            roadMaterial = MakeMaterial(new Color(0.99f, 0.98f, 0.95f));
            outlineMaterial = MakeMaterial(new Color(0.64f, 0.62f, 0.56f));
            parkMaterial = MakeMaterial(new Color(0.70f, 0.79f, 0.62f));
            footprintMaterial = MakeMaterial(new Color(0.81f, 0.74f, 0.62f));
            bool first = true;
            foreach (Point p in Data.pois) Encapsulate(new Vector2(p.x, p.y), ref first);
            foreach (Road road in Data.roads)
            {
                if (road.segments == null) continue;
                var outer = new List<Vector3>(); var inner = new List<Vector3>();
                float width = (road.kind == "footway" || road.kind == "path" || road.kind == "steps") ? 1.4f : 4.0f;
                foreach (Segment s in road.segments)
                {
                    if (!Finite(s.a.x) || !Finite(s.a.y) || !Finite(s.b.x) || !Finite(s.b.y))
                        throw new InvalidOperationException("Non-finite road geometry");
                    if ((s.b - s.a).sqrMagnitude < 0.00001f) continue;
                    AddQuad(outer, s.a, s.b, width + 0.65f);
                    AddQuad(inner, s.a, s.b, width);
                    Encapsulate(s.a, ref first); Encapsulate(s.b, ref first);
                    RoadSegmentCount++;
                }
                MakeQuads("OSM_" + road.id + "_" + road.name, outer, outlineMaterial, 0);
                MakeQuads("OSM_" + road.id + "_surface_schematic", inner, roadMaterial, 1);
            }
            if (Data.polygons != null)
                foreach (Polygon polygon in Data.polygons) AddPolygon(polygon);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (Point p in Data.pois)
            {
                GameObject label = new GameObject("WORD_" + p.id + "_" + p.name);
                label.transform.SetParent(generated, false);
                label.transform.localPosition = new Vector3(p.x, p.y, -1);
                TextMesh text = label.AddComponent<TextMesh>();
                text.text = p.id.Replace("VIC-", ""); text.font = font; text.fontSize = 32;
                text.characterSize = 1.5f; text.anchor = TextAnchor.MiddleCenter;
                text.color = p.evidence == "Aproximado" ? new Color(0.62f, 0.28f, 0.1f) : new Color(0.32f, 0.2f, 0.42f);
                MeshRenderer renderer = label.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = font.material; renderer.sortingOrder = 20;
                pointLabels.Add(renderer);
            }
            EnsureCamera(); FrameAll();
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private Material MakeMaterial(Color color)
        {
            Material material = new Material(Shader.Find("Sprites/Default"));
            material.color = color; owned.Add(material); return material;
        }
        private void Encapsulate(Vector2 p, ref bool first)
        {
            Vector3 position = transform.TransformPoint(p);
            if (first) { MapBounds = new Bounds(position, Vector3.zero); first = false; }
            else { Bounds bounds = MapBounds; bounds.Encapsulate(position); MapBounds = bounds; }
        }
        private static void AddQuad(List<Vector3> vertices, Vector2 a, Vector2 b, float width)
        {
            Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized * width * 0.5f;
            vertices.Add(a + normal); vertices.Add(a - normal); vertices.Add(b - normal); vertices.Add(b + normal);
        }
        private void MakeQuads(string name, List<Vector3> vertices, Material material, int sorting)
        {
            if (vertices.Count == 0) return;
            var triangles = new List<int>();
            for (int i = 0; i < vertices.Count; i += 4)
                triangles.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            MakeMesh(name, vertices.ToArray(), triangles.ToArray(), material, sorting);
        }
        private void MakeMesh(string name, Vector3[] vertices, int[] triangles, Material material, int sorting)
        {
            GameObject go = new GameObject(name); go.transform.SetParent(generated, false);
            Mesh mesh = new Mesh { name = name }; mesh.vertices = vertices; mesh.triangles = triangles;
            mesh.RecalculateBounds(); owned.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.sortingOrder = sorting;
        }
        private void AddPolygon(Polygon polygon)
        {
            // Vector outlines are documentary geography, never placeholder buildings or collision geometry.
            if (polygon.points == null || polygon.points.Length < 3) return;
            var edges = new List<Vector3>();
            for (int i = 0; i < polygon.points.Length; i++)
                AddQuad(edges, polygon.points[i], polygon.points[(i + 1) % polygon.points.Length], polygon.kind == "park" ? 1.2f : 0.6f);
            MakeQuads("OSM_polygon_" + polygon.id + "_" + polygon.name, edges,
                polygon.kind == "park" ? parkMaterial : footprintMaterial, -1);
        }
        private void EnsureCamera()
        {
            if (mapCamera == null) mapCamera = GetComponentInChildren<Camera>();
            if (mapCamera == null)
            {
                GameObject go = new GameObject("Documentation_Map_Camera"); go.transform.SetParent(transform, false);
                mapCamera = go.AddComponent<Camera>();
            }
            mapCamera.orthographic = true; mapCamera.clearFlags = CameraClearFlags.SolidColor;
            mapCamera.backgroundColor = new Color(0.965f, 0.952f, 0.918f);
            mapCamera.transform.rotation = Quaternion.identity;
            mapCamera.nearClipPlane = 0.1f; mapCamera.farClipPlane = 500;
            mapCamera.rect = MapViewport();
        }
        private static float SidebarWidth => Mathf.Min(325f, Mathf.Max(140f, Screen.width * 0.35f));
        private static Rect MapViewport()
        {
            float left = Mathf.Clamp01((SidebarWidth + 24f) / Mathf.Max(1, Screen.width));
            return new Rect(left, 0, Mathf.Max(0.05f, 1 - left), 1);
        }
        public void FrameAll()
        {
            if (mapCamera == null) return;
            mapCamera.transform.position = new Vector3(MapBounds.center.x, MapBounds.center.y, transform.position.z - 100);
            mapCamera.orthographicSize = Mathf.Max(10, MapBounds.extents.y + 14,
                (MapBounds.extents.x + 14) / Mathf.Max(0.1f, (float)mapCamera.pixelWidth / Mathf.Max(1, mapCamera.pixelHeight)));
        }
        public void Focus(Point p)
        {
            selected = p;
            Vector3 position = transform.TransformPoint(new Vector3(p.x, p.y, 0));
            mapCamera.transform.position = new Vector3(position.x, position.y, transform.position.z - 100);
            mapCamera.orthographicSize = 35;
        }
        private void Update()
        {
            if (mapCamera == null || Data == null) return;
            Rect viewport = MapViewport();
            if (mapCamera.rect != viewport) { mapCamera.rect = viewport; FrameAll(); }
            if (Input.GetKeyDown(KeyCode.Home)) FrameAll();
            if (!mapCamera.pixelRect.Contains(Input.mousePosition)) return;
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0) mapCamera.orthographicSize = Mathf.Clamp(mapCamera.orthographicSize * Mathf.Pow(0.86f, wheel), 8, 600);
            if (Input.GetMouseButtonDown(1)) dragStart = mapCamera.ScreenToWorldPoint(Input.mousePosition);
            if (Input.GetMouseButton(1)) mapCamera.transform.position += dragStart - mapCamera.ScreenToWorldPoint(Input.mousePosition);
        }
        private void OnGUI()
        {
            if (Data == null) return;
            GUILayout.BeginArea(new Rect(12, 12, SidebarWidth, Mathf.Max(150, Screen.height - 24)), GUI.skin.box);
            GUILayout.Label("Vicuña · referencias del Word");
            GUILayout.Label(PointCount + " lugares · norte arriba");
            GUILayout.Label("Capa documental. No son fachadas ni puertas medidas.");
            if (GUILayout.Button("Ver toda la ciudad")) FrameAll();
            GUILayout.Label("Rueda: zoom · botón derecho: desplazar");
            search = GUILayout.TextField(search);
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (Point p in Data.pois)
                if (string.IsNullOrEmpty(search) || p.name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 || p.id.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
                    if (GUILayout.Button(p.id + " · " + p.name)) Focus(p);
            GUILayout.EndScrollView();
            if (selected != null)
            {
                GUILayout.Label(selected.name);
                GUILayout.Label("Evidencia del Word: " + selected.evidence);
                GUILayout.Label("Ubicación referencial; confirmar antes de construir.");
            }
            GUILayout.Label(Data.attribution);
            GUILayout.EndArea();
        }
        private void ClearGenerated()
        {
            if (generated != null)
            {
                generated.gameObject.SetActive(false); generated.SetParent(null);
                Dispose(generated.gameObject); generated = null;
            }
            foreach (UnityEngine.Object item in owned) if (item != null) Dispose(item);
            owned.Clear(); pointLabels.Clear();
        }
        private static void Dispose(UnityEngine.Object item)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(item); else UnityEngine.Object.DestroyImmediate(item);
        }
        private void OnDestroy() { ClearGenerated(); }
    }
}
