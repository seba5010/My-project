using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Autoridad espacial del prototipo Vicuña 2026.
    ///
    /// Convierte el mapa documental (city_map.json) a espacio Unity y concentra las
    /// anclas urbanas. No construye arte, no modifica escenas y no reemplaza al mapa
    /// documental: sólo evita que cada generador invente su propio origen o escala.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VicunaWorldCoordinateSystem : MonoBehaviour
    {
        public enum AnchorId
        {
            PlazaCenter,
            PlazaNorthBoundary,
            PlazaSouthBoundary,
            PlazaWestBoundary,
            PlazaEastBoundary,
            TorreBauer,
            Iglesia,
            Memorial,
            CulturalStage,
            RestaurantEntrance,
            SanMartinCrosswalk
        }

        public enum Fidelity
        {
            VerifiedA,
            ApproximateB,
            AdaptedC,
            PendingD
        }

        [Serializable]
        public struct AnchorDefinition
        {
            public AnchorId id;
            public Vector2 documentPosition;
            public Fidelity fidelity;
            [TextArea] public string evidence;

            public AnchorDefinition(AnchorId id, Vector2 documentPosition, Fidelity fidelity, string evidence)
            {
                this.id = id;
                this.documentPosition = documentPosition;
                this.fidelity = fidelity;
                this.evidence = evidence;
            }
        }

        public const float DocumentedMetersPerUnit = 1.5f;
        public const float PrototypeStreetAxisSpan = 84f;
        public const float PrototypePlazaInteriorSpan = 72f;

        [Header("Transformación documental → Unity")]
        [Tooltip("Centro documental elegido como origen local del prototipo.")]
        public Vector2 documentOrigin = Vector2.zero;

        [Min(0.01f)]
        [Tooltip("Escala declarada por city_map.json.")]
        public float documentMetersPerUnit = DocumentedMetersPerUnit;

        [Min(0.01f)]
        [Tooltip("Escala jugable del prototipo. 1,5 conserva inicialmente una unidad documental por unidad Unity.")]
        public float metersPerUnityUnit = DocumentedMetersPerUnit;

        [Header("Geometría de calibración P0")]
        [Min(1f)] public float streetAxisSpan = PrototypeStreetAxisSpan;
        [Min(1f)] public float plazaInteriorSpan = PrototypePlazaInteriorSpan;
        [Min(0f)] public float worldMargin = 18f;

        [Header("Anclas canónicas")]
        [SerializeField] private List<AnchorDefinition> anchors = new List<AnchorDefinition>();

        public IReadOnlyList<AnchorDefinition> Anchors => anchors;
        public float DocumentToUnityScale => documentMetersPerUnit / Mathf.Max(0.01f, metersPerUnityUnit);

        public Rect PlazaStreetAxisRect
        {
            get
            {
                float half = streetAxisSpan * 0.5f;
                return Rect.MinMaxRect(-half, -half, half, half);
            }
        }

        public Rect PlazaInteriorRect
        {
            get
            {
                float half = plazaInteriorSpan * 0.5f;
                return Rect.MinMaxRect(-half, -half, half, half);
            }
        }

        public Rect PlayableLocalRect
        {
            get
            {
                float half = streetAxisSpan * 0.5f + worldMargin;
                return Rect.MinMaxRect(-half, -half, half, half);
            }
        }

        private void Reset()
        {
            documentOrigin = Vector2.zero;
            documentMetersPerUnit = DocumentedMetersPerUnit;
            metersPerUnityUnit = DocumentedMetersPerUnit;
            streetAxisSpan = PrototypeStreetAxisSpan;
            plazaInteriorSpan = PrototypePlazaInteriorSpan;
            worldMargin = 18f;
            RestorePrototypeAnchors();
        }

        private void Awake()
        {
            EnsureAnchors();
        }

        private void OnValidate()
        {
            documentMetersPerUnit = Mathf.Max(0.01f, documentMetersPerUnit);
            metersPerUnityUnit = Mathf.Max(0.01f, metersPerUnityUnit);
            streetAxisSpan = Mathf.Max(1f, streetAxisSpan);
            plazaInteriorSpan = Mathf.Clamp(plazaInteriorSpan, 1f, streetAxisSpan);
            worldMargin = Mathf.Max(0f, worldMargin);
            EnsureAnchors();
        }

        public Vector3 DocumentToWorld(Vector2 documentPosition)
        {
            Vector2 local = (documentPosition - documentOrigin) * DocumentToUnityScale;
            return transform.TransformPoint(new Vector3(local.x, local.y, 0f));
        }

        public Vector2 WorldToDocument(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            return documentOrigin + new Vector2(local.x, local.y) / DocumentToUnityScale;
        }

        public bool TryGetAnchor(AnchorId id, out AnchorDefinition definition)
        {
            EnsureAnchors();
            for (int i = 0; i < anchors.Count; i++)
            {
                if (anchors[i].id != id) continue;
                definition = anchors[i];
                return true;
            }

            definition = default;
            return false;
        }

        public Vector3 GetWorldAnchor(AnchorId id)
        {
            if (!TryGetAnchor(id, out AnchorDefinition definition))
                throw new KeyNotFoundException($"No existe el ancla urbana {id}.");
            return DocumentToWorld(definition.documentPosition);
        }

        /// <summary>
        /// Materializa únicamente transforms de diagnóstico. No crea sprites, colliders
        /// ni geometría y puede ejecutarse repetidamente sin duplicar anclas.
        /// </summary>
        public void SyncAnchorTransforms(Transform parent)
        {
            if (parent == null) throw new ArgumentNullException(nameof(parent));
            EnsureAnchors();

            var expectedNames = new HashSet<string>();
            foreach (AnchorDefinition definition in anchors)
            {
                string anchorName = GetAnchorObjectName(definition.id);
                expectedNames.Add(anchorName);
                Transform anchor = parent.Find(anchorName);
                if (anchor == null)
                {
                    var go = new GameObject(anchorName);
                    anchor = go.transform;
                    anchor.SetParent(parent, false);
                }

                anchor.position = DocumentToWorld(definition.documentPosition);
                VicunaWorldAnchor marker = anchor.GetComponent<VicunaWorldAnchor>();
                if (marker == null) marker = anchor.gameObject.AddComponent<VicunaWorldAnchor>();
                marker.id = definition.id;
                marker.fidelity = definition.fidelity;
                marker.evidence = definition.evidence;
            }

            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.GetComponent<VicunaWorldAnchor>() != null && !expectedNames.Contains(child.name))
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }
        }

        public Bounds GetPlayableWorldBounds()
        {
            Rect rect = PlayableLocalRect;
            Vector3 a = transform.TransformPoint(new Vector3(rect.xMin, rect.yMin, 0f));
            Vector3 b = transform.TransformPoint(new Vector3(rect.xMax, rect.yMax, 0f));
            Bounds bounds = new Bounds(a, Vector3.zero);
            bounds.Encapsulate(b);
            return bounds;
        }

        public void RestorePrototypeAnchors()
        {
            float axisHalf = streetAxisSpan * 0.5f;
            anchors = new List<AnchorDefinition>
            {
                new AnchorDefinition(AnchorId.PlazaCenter, Vector2.zero, Fidelity.VerifiedA,
                    "Centro relativo de la manzana de Plaza Gabriela Mistral."),
                new AnchorDefinition(AnchorId.PlazaNorthBoundary, new Vector2(0f, axisHalf), Fidelity.VerifiedA,
                    "Eje norte: calle Gabriela Mistral."),
                new AnchorDefinition(AnchorId.PlazaSouthBoundary, new Vector2(0f, -axisHalf), Fidelity.VerifiedA,
                    "Eje sur: calle Chacabuco."),
                new AnchorDefinition(AnchorId.PlazaWestBoundary, new Vector2(-axisHalf, 0f), Fidelity.VerifiedA,
                    "Eje oeste: calle San Martín."),
                new AnchorDefinition(AnchorId.PlazaEastBoundary, new Vector2(axisHalf, 0f), Fidelity.VerifiedA,
                    "Eje este: calle Arturo Prat."),
                new AnchorDefinition(AnchorId.TorreBauer, new Vector2(-49f, 49f), Fidelity.ApproximateB,
                    "Fuera de la plaza, entorno San Martín/Gabriela Mistral; ajustar con huella fotográfica."),
                new AnchorDefinition(AnchorId.Iglesia, new Vector2(-24f, 52f), Fidelity.ApproximateB,
                    "Frente al sector noroccidental; hito independiente de Torre Bauer."),
                new AnchorDefinition(AnchorId.Memorial, Vector2.zero, Fidelity.ApproximateB,
                    "Zona central. El sprite protegido v5 no se modifica."),
                new AnchorDefinition(AnchorId.CulturalStage, new Vector2(17f, -10f), Fidelity.PendingD,
                    "Posición provisional: requiere contraste fotográfico antes de aprobación visual."),
                new AnchorDefinition(AnchorId.RestaurantEntrance, new Vector2(0f, -50f), Fidelity.AdaptedC,
                    "Conexión jugable provisional con el restaurante existente."),
                new AnchorDefinition(AnchorId.SanMartinCrosswalk, new Vector2(-42f, -18f), Fidelity.AdaptedC,
                    "Cruce jugable provisional sobre San Martín; validar con trazado final.")
            };
        }

        private void EnsureAnchors()
        {
            if (anchors == null || anchors.Count != Enum.GetValues(typeof(AnchorId)).Length)
                RestorePrototypeAnchors();
        }

        private void OnDrawGizmosSelected()
        {
            DrawRect(PlazaStreetAxisRect, new Color(0.95f, 0.65f, 0.15f, 1f));
            DrawRect(PlazaInteriorRect, new Color(0.25f, 0.85f, 0.45f, 1f));
            DrawRect(PlayableLocalRect, new Color(0.2f, 0.7f, 1f, 1f));
        }

        private void DrawRect(Rect rect, Color color)
        {
            Gizmos.color = color;
            Vector3 center = transform.TransformPoint(new Vector3(rect.center.x, rect.center.y, 0f));
            Vector3 size = transform.TransformVector(new Vector3(rect.width, rect.height, 0f));
            Gizmos.DrawWireCube(center, size);
        }

        public static string GetAnchorObjectName(AnchorId id)
        {
            switch (id)
            {
                case AnchorId.PlazaCenter: return "Plaza_Center";
                case AnchorId.PlazaNorthBoundary: return "Plaza_NorthBoundary";
                case AnchorId.PlazaSouthBoundary: return "Plaza_SouthBoundary";
                case AnchorId.PlazaWestBoundary: return "Plaza_WestBoundary";
                case AnchorId.PlazaEastBoundary: return "Plaza_EastBoundary";
                case AnchorId.TorreBauer: return "TorreBauer_Anchor";
                case AnchorId.Iglesia: return "Iglesia_Anchor";
                case AnchorId.Memorial: return "Memorial_Anchor";
                case AnchorId.CulturalStage: return "CulturalStage_Anchor";
                case AnchorId.RestaurantEntrance: return "Restaurant_Entrance_Anchor";
                case AnchorId.SanMartinCrosswalk: return "SanMartin_Crosswalk_Anchor";
                default: return id + "_Anchor";
            }
        }
    }

    [DisallowMultipleComponent]
    public sealed class VicunaWorldAnchor : MonoBehaviour
    {
        public VicunaWorldCoordinateSystem.AnchorId id;
        public VicunaWorldCoordinateSystem.Fidelity fidelity;
        [TextArea] public string evidence;
    }
}
