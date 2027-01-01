#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// CIUDAD_233: Mejoras incrementales sobre la ciudad de Vicuña 2026:
    /// 1. Limpieza de calles periféricas (unir <= 6 casillas, podar puntas < 10 casillas sin destino,
    ///    filtrar pasajes de tierra que vuelven a la misma calle, remate limpio o camino de tierra).
    /// 2. Nuevos lugares validados por el dueño: EXT-CAFE (Tienda Escondida del Café en pasaje 3x),
    ///    EXT-ASPAHAY (Hostal Aspahay en Gabriela Mistral 180) y EventoChalla (12x8 libre en la plaza).
    /// 3. Función pura y determinista que extrae los lotes por manzana desde BlockPlan sin alterar
    ///    la geometría actual.
    /// </summary>
    public static partial class PlazaCompositionBuilder
    {
        public enum CiudadVivaStreetSide
        {
            Norte,
            Sur,
            Este,
            Oeste
        }

        public readonly struct CiudadVivaLotInfo
        {
            public readonly RectInt Rect;
            public readonly CiudadVivaStreetSide StreetSide;
            public readonly int FrontageWidth;
            public readonly string PoiId;

            public CiudadVivaLotInfo(RectInt rect, CiudadVivaStreetSide streetSide, int frontageWidth, string poiId)
            {
                Rect = rect;
                StreetSide = streetSide;
                FrontageWidth = frontageWidth;
                PoiId = poiId;
            }
        }

        public sealed class CiudadVivaBlockPlan
        {
            public string BlockId;
            public RectInt BoundingRect;
            public RectInt CenterFreeRect;
            public List<CiudadVivaLotInfo> Lots = new List<CiudadVivaLotInfo>();
        }

        public const string CafeEscondidoId = "EXT-CAFE";
        public const string CafeEscondidoName = "Tienda Escondida del Café";
        public const string HostalAspahayId = "EXT-ASPAHAY";
        public const string HostalAspahayName = "Hostal Aspahay";
        public const string CasinoElPesoPerdidoId = "EXT-CASINO";
        public const string CasinoElPesoPerdidoName = "Casino El Peso Perdido";
        public const string PoolTacoChuecoId = "EXT-POOL";
        public const string PoolTacoChuecoName = "Pool El Taco Chueco";

        // Pasaje peatonal de 3 casillas de ancho (X: 58..60, Y: 176..189) junto a Independencia,
        // a menos de una cuadra del Hospital (EXT-01 en 72, 180).
        private static readonly RectInt CafePassageRect = new RectInt(58, 176, 3, 14);
        private static readonly Vector2 CafeSeedPos = new Vector2(59f, 174f);
        private static readonly Vector2 AspahaySeedPos = new Vector2(-32f, 59f);
        private static readonly Vector2 CasinoSeedPos = new Vector2(97f, -14f);
        private static readonly Vector2 PoolSeedPos = new Vector2(10.5f, 102f);

        private static List<CiudadVivaBlockPlan> _lastComputedBlockPlans = new List<CiudadVivaBlockPlan>();

        /// <summary>
        /// Devuelve los planes de lotes por manzana calculados de forma pura y determinista
        /// a partir de la última ejecución de <see cref="BlockPlan"/> (o reconstruyéndolos desde la trama).
        /// </summary>
        public static IReadOnlyList<CiudadVivaBlockPlan> GetLastCiudadVivaBlockPlans()
        {
            return _lastComputedBlockPlans;
        }

        /// <summary>
        /// Función pura y determinista que calcula por manzana la lista de lotes
        /// (rectángulo en casillas, lado a la calle, ancho de fachada, id de lugar y rectángulo libre central)
        /// directamente desde <see cref="VicunaTramaData"/> sin modificar ninguna escena.
        /// </summary>
        public static List<CiudadVivaBlockPlan> ComputeCiudadVivaBlockPlansPure(VicunaTramaData trama)
        {
            if (trama == null || trama.meta == null)
                return new List<CiudadVivaBlockPlan>();

            int plazaMinX = Mathf.FloorToInt(PlazaV3MinX);
            int plazaMaxX = Mathf.CeilToInt(PlazaV3MaxX);
            int plazaMinY = Mathf.FloorToInt(PlazaV3MinY);
            int plazaMaxY = Mathf.CeilToInt(PlazaV3MaxY);

            List<CleanedRoadSegment> roadSegments = BuildCleanedRoadSegments(
                trama, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY,
                out List<(Vector2 a, Vector2 b)> dirtTrailSegments);

            TramaBounds wb = trama.meta.world_bounds;
            int minX = Mathf.FloorToInt(wb.min_x) - 4;
            int maxX = Mathf.CeilToInt(wb.max_x) + 4;
            int minY = Mathf.FloorToInt(wb.min_y) - 4;
            int maxY = Mathf.CeilToInt(wb.max_y) + 4;

            HashSet<Vector3Int> roadCells = new HashSet<Vector3Int>();
            Dictionary<Vector3Int, int> roadOrientMask = new Dictionary<Vector3Int, int>();
            Dictionary<Vector3Int, bool> yellowCenterIsH = new Dictionary<Vector3Int, bool>();

            for (int i = 0; i < roadSegments.Count; i++)
            {
                RasterizeExactWidthRoadSegment(
                    roadSegments[i], roadCells, roadOrientMask, yellowCenterIsH,
                    minX, maxX, minY, maxY, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
            }

            HashSet<Vector3Int> trailCells = new HashSet<Vector3Int>();
            for (int i = 0; i < dirtTrailSegments.Count; i++)
            {
                RasterizeSingleTileLine(
                    dirtTrailSegments[i].a, dirtTrailSegments[i].b, trailCells,
                    minX, maxX, minY, maxY, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
            }

            HashSet<Vector3Int> waterCells = new HashSet<Vector3Int>();
            if (trama.borders != null)
            {
                for (int b = 0; b < trama.borders.Length; b++)
                {
                    TramaBorder bd = trama.borders[b];
                    if (bd == null || bd.points == null || bd.points.Length < 10) continue;
                    if (!string.Equals(bd.kind, "waterway", StringComparison.OrdinalIgnoreCase)) continue;
                    for (int p = 0; p < bd.points.Length - 1; p++)
                    {
                        Vector2 a = new Vector2(bd.points[p].x, bd.points[p].y);
                        Vector2 c = new Vector2(bd.points[p + 1].x, bd.points[p + 1].y);
                        RasterizeClampedSegmentCells(a, c, 3, waterCells, minX, maxX, minY, maxY,
                            plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
                    }
                }
            }

            HashSet<Vector3Int> sidewalkCells = BuildSidewalkCellsFromRoads(
                roadCells, waterCells, minX, maxX, minY, maxY, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);

            var plan = new BlockPlan(trama, roadCells, sidewalkCells, trailCells, waterCells);
            ReserveCiudadVivaPassages(plan, sidewalkCells);
            LocateCiudadVivaPoisPure(trama, plan);
            return plan.ComputePureBlockPlans();
        }

        private static HashSet<Vector3Int> BuildSidewalkCellsFromRoads(
            HashSet<Vector3Int> roadCells,
            HashSet<Vector3Int> waterCells,
            int minX, int maxX, int minY, int maxY,
            int plazaMinX, int plazaMaxX, int plazaMinY, int plazaMaxY)
        {
            HashSet<Vector3Int> sidewalkCells = new HashSet<Vector3Int>();
            RectInt centro = VillaDelChef.URBAN.CiudadSecciones.LimitesCentro;

            // Primera casilla de vereda (nunca menos de 1) alrededor de todas las calzadas
            foreach (Vector3Int rCell in roadCells)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = rCell.x + dx;
                        int ny = rCell.y + dy;
                        if (nx < minX || nx > maxX || ny < minY || ny > maxY) continue;
                        if (nx >= plazaMinX && nx <= plazaMaxX && ny >= plazaMinY && ny <= plazaMaxY) continue;
                        Vector3Int nb = new Vector3Int(nx, ny, 0);
                        if (!roadCells.Contains(nb) && !waterCells.Contains(nb))
                            sidewalkCells.Add(nb);
                    }
                }
            }

            // Segunda casilla de vereda en las calles del centro cuando hay espacio
            foreach (Vector3Int rCell in roadCells)
            {
                if (rCell.x < centro.xMin || rCell.x >= centro.xMax || rCell.y < centro.yMin || rCell.y >= centro.yMax)
                    continue;

                for (int dx = -2; dx <= 2; dx++)
                {
                    for (int dy = -2; dy <= 2; dy++)
                    {
                        if (Mathf.Abs(dx) <= 1 && Mathf.Abs(dy) <= 1) continue;
                        int nx = rCell.x + dx;
                        int ny = rCell.y + dy;
                        if (nx < minX || nx > maxX || ny < minY || ny > maxY) continue;
                        if (nx >= plazaMinX && nx <= plazaMaxX && ny >= plazaMinY && ny <= plazaMaxY) continue;
                        // Respetar franja comercial de Chacabuco (restaurante, supermercado, etc. llegan hasta Y=-6)
                        if (nx >= 26 && nx <= 83 && ny >= -12 && ny <= -6) continue;
                        Vector3Int nb = new Vector3Int(nx, ny, 0);
                        if (!roadCells.Contains(nb) && !waterCells.Contains(nb))
                            sidewalkCells.Add(nb);
                    }
                }
            }

            // Vereda sur de Chacabuco (Y=-5) y pasaje frente al restaurante (sin invadir RestaurantFacade Y=-12..-6)
            for (int x = 25; x <= 86; x++)
            {
                var c = new Vector3Int(x, -5, 0);
                if (!roadCells.Contains(c) && !waterCells.Contains(c))
                    sidewalkCells.Add(c);
            }

            // Paseo peatonal continuo delante de las fachadas de Chacabuco (Y -16..-13, 4 casillas),
            // desde la vereda este de San Martin (X 25) hasta la vereda oeste de Arturo Prat (X 86),
            // conectado por los dos extremos y con pasaje de 3 casillas libres hacia Chacabuco (X 84..86).
            for (int x = 25; x <= 86; x++)
                for (int y = -16; y <= -13; y++)
                {
                    var c = new Vector3Int(x, y, 0);
                    if (!roadCells.Contains(c) && !waterCells.Contains(c))
                        sidewalkCells.Add(c);
                }
            for (int x = ChacabucoEastPassageRect.xMin; x < ChacabucoEastPassageRect.xMax; x++)
                for (int y = -12; y <= -5; y++)
                {
                    var c = new Vector3Int(x, y, 0);
                    if (!roadCells.Contains(c) && !waterCells.Contains(c))
                        sidewalkCells.Add(c);
                }

            // Paseo peatonal continuo y vereda trasera para la cuadra siguiente al este de Arturo Prat (X 92..112),
            // conectado con Arturo Prat (vereda este X 92..93).
            for (int x = 92; x <= 112; x++)
            {
                for (int y = -16; y <= -13; y++)
                {
                    var c = new Vector3Int(x, y, 0);
                    if (!roadCells.Contains(c) && !waterCells.Contains(c))
                        sidewalkCells.Add(c);
                }
                for (int y = -6; y <= -2; y++)
                {
                    var c = new Vector3Int(x, y, 0);
                    if (!roadCells.Contains(c) && !waterCells.Contains(c))
                        sidewalkCells.Add(c);
                }
            }
            for (int y = -16; y <= -2; y++)
            {
                var c = new Vector3Int(92, y, 0);
                if (!roadCells.Contains(c) && !waterCells.Contains(c))
                    sidewalkCells.Add(c);
            }

            // Franja transitable delante del frente sur de Quesería Sofía (16,11) y Bazar Amelia (16,19)
            for (int x = 14; x <= 19; x++)
            {
                sidewalkCells.Add(new Vector3Int(x, 9, 0));
                sidewalkCells.Add(new Vector3Int(x, 10, 0));
                sidewalkCells.Add(new Vector3Int(x, 17, 0));
                sidewalkCells.Add(new Vector3Int(x, 18, 0));
            }

            return sidewalkCells;
        }

        #region 1. Calles de la orilla

        /// <summary>
        /// Filtra pasajes de tierra menores que inician y terminan sobre la misma calle pavimentada.
        /// </summary>
        internal static bool IsSameStreetDirtLoop(
            TramaStreet st,
            Func<TramaPoint, Vector2> project,
            Dictionary<Vector2, string> pavedNodeStreetKeys)
        {
            if (st == null || st.points == null || st.points.Length < 2)
                return false;

            Vector2 start = project(st.points[0]);
            Vector2 end = project(st.points[st.points.Length - 1]);
            if (!pavedNodeStreetKeys.TryGetValue(start, out string startStreet) ||
                !pavedNodeStreetKeys.TryGetValue(end, out string endStreet))
                return false;

            if (string.IsNullOrEmpty(startStreet) || string.IsNullOrEmpty(endStreet))
                return false;

            return string.Equals(startStreet, endStreet, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Refina las calles periféricas sin mover el damero central:
        /// - Une extremos libres que estén a <= 6 casillas de otra calle.
        /// - Recorta ramales sin destino menores a 10 casillas.
        /// - Devuelve los extremos largos (>= 10 casillas) para remate limpio o camino de tierra.
        /// </summary>
        internal static List<CleanedRoadSegment> RefineOuterRoadSegments(
            List<CleanedRoadSegment> segments,
            TramaBounds centerRingBounds,
            TramaBounds playableBounds,
            int plazaMinX, int plazaMaxX, int plazaMinY, int plazaMaxY,
            out List<(Vector2 tip, Vector2 outwardDir)> longDeadEndTips)
        {
            longDeadEndTips = new List<(Vector2, Vector2)>();
            if (segments == null || segments.Count == 0)
                return new List<CleanedRoadSegment>();

            List<CleanedRoadSegment> cur = new List<CleanedRoadSegment>(segments);

            // A) Unir puntas libres periféricas que estén a <= 6 casillas de otra calle
            const float connectedTol = 1.2f;
            const float maxOuterJoinDist = 6.0f;

            for (int i = 0; i < cur.Count; i++)
            {
                CleanedRoadSegment seg = cur[i];
                if (seg.IsPerimeter) continue;

                if (!IsInsideCenterGrid(seg.A, centerRingBounds))
                {
                    seg.A = TrySnapOuterEndpoint(i, seg.A, (seg.A - seg.B).normalized, cur,
                        connectedTol, maxOuterJoinDist, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
                }
                if (!IsInsideCenterGrid(seg.B, centerRingBounds))
                {
                    seg.B = TrySnapOuterEndpoint(i, seg.B, (seg.B - seg.A).normalized, cur,
                        connectedTol, maxOuterJoinDist, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
                }
                cur[i] = seg;
            }

            // B) Recortar ramales periféricos sin destino cuya longitud total de cadena sea < 10 casillas
            cur = PruneShortDeadEndStubs(cur, centerRingBounds, 10.0f);

            // C) Recolectar puntas largas (>= 10 casillas) dentro de playable_bounds para remate limpio / camino de tierra
            const float touchTol = 1.6f;
            for (int i = 0; i < cur.Count; i++)
            {
                CleanedRoadSegment seg = cur[i];
                if (seg.IsPerimeter) continue;

                bool connA = HasOtherSegmentNear(i, seg.A, cur, touchTol);
                bool connB = HasOtherSegmentNear(i, seg.B, cur, touchTol);

                if (!connA && IsInsideBounds(seg.A, playableBounds))
                    longDeadEndTips.Add((seg.A, (seg.A - seg.B).normalized));
                if (!connB && IsInsideBounds(seg.B, playableBounds))
                    longDeadEndTips.Add((seg.B, (seg.B - seg.A).normalized));
            }

            return cur;
        }

        private static bool IsInsideCenterGrid(Vector2 p, TramaBounds centerRing)
        {
            if (centerRing == null) return false;
            return p.x >= centerRing.min_x && p.x <= centerRing.max_x &&
                   p.y >= centerRing.min_y && p.y <= centerRing.max_y;
        }

        private static bool IsInsideBounds(Vector2 p, TramaBounds b)
        {
            if (b == null) return true;
            return p.x >= b.min_x && p.x <= b.max_x && p.y >= b.min_y && p.y <= b.max_y;
        }

        private static Vector2 TrySnapOuterEndpoint(
            int selfIdx,
            Vector2 pt,
            Vector2 outwardDir,
            List<CleanedRoadSegment> segments,
            float connectedTol,
            float maxSnapDist,
            int plazaMinX, int plazaMaxX, int plazaMinY, int plazaMaxY)
        {
            float bestDist = float.MaxValue;
            Vector2 bestTarget = pt;

            for (int j = 0; j < segments.Count; j++)
            {
                if (j == selfIdx) continue;
                Vector2 closest = ClosestPointOnSegment(pt, segments[j].A, segments[j].B);
                float d = Vector2.Distance(pt, closest);
                if (d <= connectedTol)
                    return pt;
                if (d < bestDist && d <= maxSnapDist)
                {
                    Vector2 stepDir = (closest - pt) / d;
                    if (Vector2.Dot(outwardDir, stepDir) > -0.15f &&
                        !IsPointInsideExpandedPlaza(closest, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY, 0.5f))
                    {
                        bestDist = d;
                        bestTarget = closest;
                    }
                }
            }

            return bestDist <= maxSnapDist ? bestTarget : pt;
        }

        private static bool HasOtherSegmentNear(int selfIdx, Vector2 pt, List<CleanedRoadSegment> segments, float tol)
        {
            for (int j = 0; j < segments.Count; j++)
            {
                if (j == selfIdx) continue;
                if (Vector2.Distance(pt, ClosestPointOnSegment(pt, segments[j].A, segments[j].B)) <= tol)
                    return true;
            }
            return false;
        }

        private static List<CleanedRoadSegment> PruneShortDeadEndStubs(
            List<CleanedRoadSegment> segments,
            TramaBounds centerRingBounds,
            float minDeadEndLength)
        {
            List<CleanedRoadSegment> cur = new List<CleanedRoadSegment>(segments);
            const float touchTol = 1.6f;

            for (int pass = 0; pass < 6; pass++)
            {
                List<CleanedRoadSegment> next = new List<CleanedRoadSegment>(cur.Count);
                int removed = 0;

                for (int i = 0; i < cur.Count; i++)
                {
                    CleanedRoadSegment seg = cur[i];
                    if (seg.IsPerimeter)
                    {
                        next.Add(seg);
                        continue;
                    }

                    bool connA = HasOtherSegmentNear(i, seg.A, cur, touchTol);
                    bool connB = HasOtherSegmentNear(i, seg.B, cur, touchTol);

                    if (connA && connB)
                    {
                        next.Add(seg);
                        continue;
                    }

                    // No tocar el damero central
                    Vector2 freeEnd = !connA ? seg.A : seg.B;
                    if (IsInsideCenterGrid(freeEnd, centerRingBounds))
                    {
                        next.Add(seg);
                        continue;
                    }

                    float chainLen = MeasureDeadEndChainLength(i, !connA, cur, touchTol);
                    if (chainLen < minDeadEndLength)
                    {
                        removed++;
                        continue;
                    }

                    next.Add(seg);
                }

                cur = next;
                if (removed == 0) break;
            }

            return cur;
        }

        private static float MeasureDeadEndChainLength(
            int startIdx,
            bool startAtA,
            List<CleanedRoadSegment> segments,
            float tol)
        {
            float total = segments[startIdx].Length;
            Vector2 cursor = startAtA ? segments[startIdx].B : segments[startIdx].A;
            int prevIdx = startIdx;

            for (int hop = 0; hop < 8; hop++)
            {
                int neighborCount = 0;
                int nextIdx = -1;
                bool nextAtA = false;

                for (int j = 0; j < segments.Count; j++)
                {
                    if (j == prevIdx) continue;
                    if (Vector2.Distance(cursor, ClosestPointOnSegment(cursor, segments[j].A, segments[j].B)) <= tol)
                    {
                        neighborCount++;
                        nextIdx = j;
                        nextAtA = Vector2.Distance(cursor, segments[j].A) <= Vector2.Distance(cursor, segments[j].B);
                    }
                }

                if (neighborCount != 1 || nextIdx < 0 || segments[nextIdx].IsPerimeter)
                    break;

                total += segments[nextIdx].Length;
                cursor = nextAtA ? segments[nextIdx].B : segments[nextIdx].A;
                prevIdx = nextIdx;
            }

            return total;
        }

        /// <summary>
        /// Para cada punta larga (>= 10 casillas) en las afueras, genera un tramo corto de camino de tierra
        /// hacia las parcelas agrícolas (dentro de playable_bounds), o deja el remate de vereda y solera.
        /// </summary>
        private static void AppendOutskirtTrailExtensionsForLongDeadEnds(
            List<(Vector2 tip, Vector2 outwardDir)> longDeadEndTips,
            TramaBounds playableBounds,
            List<(Vector2 a, Vector2 b)> dirtTrailSegments)
        {
            if (longDeadEndTips == null || dirtTrailSegments == null)
                return;

            var urbanCore = new Rect(-100f, -95f, 310f, 289f);
            for (int i = 0; i < longDeadEndTips.Count; i++)
            {
                Vector2 tip = longDeadEndTips[i].tip;
                Vector2 dir = longDeadEndTips[i].outwardDir;
                if (dir.sqrMagnitude < 0.01f) continue;

                // Solo extender camino de tierra en puntas rurales fuera del casco urbano
                if (urbanCore.Contains(tip)) continue;

                Vector2 end = tip + dir.normalized * 8.0f;
                if (playableBounds != null)
                {
                    end.x = Mathf.Clamp(end.x, playableBounds.min_x + 2f, playableBounds.max_x - 2f);
                    end.y = Mathf.Clamp(end.y, playableBounds.min_y + 2f, playableBounds.max_y - 2f);
                }

                if (Vector2.Distance(tip, end) >= 3.0f)
                    dirtTrailSegments.Add((tip + dir.normalized * 2.0f, end));
            }
        }

        #endregion

        #region 2. Lugares nuevos (EXT-CAFE, EXT-ASPAHAY, EventoChalla)

        private static void ReserveCiudadVivaPassages(BlockPlan plan, HashSet<Vector3Int> sidewalkCells)
        {
            if (plan == null) return;
            // Pasaje peatonal de 3 casillas de ancho (X: 58..60, Y: 176..189) conectado a vereda de Independencia
            plan.ReservePublicPassage(CafePassageRect, sidewalkCells);
        }

        private static void LocateCiudadVivaPoisPure(VicunaTramaData trama, BlockPlan plan)
        {
            // Esquina NE de Gabriela Mistral con Arturo Prat (edificio_hoy_locales 5x5)
            Sprite cornerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/SectoresV1/edificio_hoy_locales.png");
            if (cornerSprite != null)
            {
                plan.LocateFixedCornerLot(80, 60, 5, 5, Vector3Int.down, cornerSprite, "ESQUINA_MISTRAL_PRAT");
            }

            // Para cálculo puro de lotes sin instanciar GameObjects: ubicar primero los POIs de trama
            if (trama?.pois != null)
            {
                for (int i = 0; i < trama.pois.Length; i++)
                {
                    TramaPoi poi = trama.pois[i];
                    if (poi == null || string.IsNullOrEmpty(poi.id)) continue;
                    if (string.Equals(poi.category, "borde_no_caminable", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(poi.category, "mirador", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(poi.id, "VIC-001", StringComparison.OrdinalIgnoreCase)) continue;
                    if (FixedChacabucoPoiSpecs.ContainsKey(poi.id)) continue;

                    Vector2 targetPos = AdjustPoiPositionToAvoidConflicts(poi);
                    bool hasDedicated = DedicatedPoiFacadePaths.TryGetValue(poi.id, out string dedicatedPath);
                    int generic = BlockPlan.MixIndex(Mathf.RoundToInt(poi.x), Mathf.RoundToInt(poi.y),
                        GenericSignlessFacadePaths.Length);
                    string spritePath = hasDedicated ? dedicatedPath : GenericSignlessFacadePaths[generic];
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                    if (sprite == null) continue;
                    RectInt lot = plan.Locate(poi, targetPos, sprite, out Vector3Int facing);
                    if (poi.id == "VIC-005" && facing == Vector3Int.down && lot.width == 6)
                    {
                        // Reservar zaguán igual que en escena para paridad exacta
                    }
                }
            }

            string cafePath = "Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_balcon.png";
            string hostalPath = "Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_porton.png";

            Sprite cafeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(cafePath);
            Sprite hostalSprite = AssetDatabase.LoadAssetAtPath<Sprite>(hostalPath);

            if (cafeSprite != null)
            {
                var cafePoi = new TramaPoi
                {
                    id = CafeEscondidoId,
                    name = CafeEscondidoName,
                    category = "comercio",
                    address = "Pasaje Peatonal junto al Hospital",
                    x = CafeSeedPos.x,
                    y = CafeSeedPos.y
                };
                plan.LocateOnPassageOrStreet(cafePoi, CafeSeedPos, cafeSprite, CafePassageRect, out _);
            }

            if (hostalSprite != null)
            {
                var hostalPoi = new TramaPoi
                {
                    id = HostalAspahayId,
                    name = HostalAspahayName,
                    category = "alojamiento",
                    address = "Gabriela Mistral 180",
                    x = AspahaySeedPos.x,
                    y = AspahaySeedPos.y
                };
                plan.Locate(hostalPoi, AspahaySeedPos, hostalSprite, out _);
            }

            string casinoPath = "Assets/_Projet/Art/Exterior/Facades/facade_casino_peso_vicuna.png";
            Sprite casinoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(casinoPath) ?? hostalSprite;
            if (casinoSprite != null)
            {
                var casinoPoi = new TramaPoi
                {
                    id = CasinoElPesoPerdidoId,
                    name = CasinoElPesoPerdidoName,
                    category = "comercio_servicios",
                    address = "Arturo Prat",
                    x = CasinoSeedPos.x,
                    y = CasinoSeedPos.y
                };
                plan.Locate(casinoPoi, CasinoSeedPos, casinoSprite, out _);
            }

            string poolPath = "Assets/_Projet/Art/Exterior/Facades/facade_pool_taco_vicuna.png";
            Sprite poolSprite = AssetDatabase.LoadAssetAtPath<Sprite>(poolPath) ?? hostalSprite;
            if (poolSprite != null)
            {
                var poolPoi = new TramaPoi
                {
                    id = PoolTacoChuecoId,
                    name = PoolTacoChuecoName,
                    category = "comercio_servicios",
                    address = "Yungay casi San Martín",
                    x = PoolSeedPos.x,
                    y = PoolSeedPos.y
                };
                plan.Locate(poolPoi, PoolSeedPos, poolSprite, out _);
            }
        }

        /// <summary>
        /// Construye EXT-CAFE (Tienda Escondida del Café), EXT-ASPAHAY (Hostal Aspahay) y
        /// la zona libre EventoChalla dentro de la Plaza Gabriela Mistral.
        /// Llamado desde BuildVicunaCity2026InScene / BuildVicunaCity2026Batch.
        /// </summary>
        private static void BuildCiudadVivaNewPlaces(
            Scene scene,
            Transform cityRoot,
            Transform chunksRoot,
            Dictionary<Vector2Int, Transform> chunkMap,
            BlockPlan plan)
        {
            // 1. EXT-CAFE: Tienda Escondida del Café en pasaje peatonal de 3 casillas junto al Hospital
            // TODO_ARTE: fachada Tienda Escondida del Café (EXT-CAFE), tamaño final sugerido 64x64 px (4x4 casillas a PPU 16).
            const string cafeFacadePath = "Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_balcon.png";
            Sprite cafeSprite = AssetDatabase.LoadAssetAtPath<Sprite>(cafeFacadePath);
            if (cafeSprite != null)
            {
                var cafePoi = new TramaPoi
                {
                    id = CafeEscondidoId,
                    name = CafeEscondidoName,
                    category = "comercio",
                    address = "Pasaje Peatonal junto al Hospital",
                    x = CafeSeedPos.x,
                    y = CafeSeedPos.y
                };
                RectInt lot = plan.LocateOnPassageOrStreet(cafePoi, CafeSeedPos, cafeSprite, CafePassageRect, out Vector3Int facing);
                SpawnCiudadVivaPoiObject(chunksRoot, chunkMap, cafePoi, lot, facing, cafeSprite, cafeFacadePath, "fachada_ext_cafe");
            }

            // 2. EXT-ASPAHAY: Hostal Aspahay en Gabriela Mistral 180 (oeste de la plaza, antes de Correos 270)
            // TODO_ARTE: fachada Hostal Aspahay (EXT-ASPAHAY), tamaño final sugerido 96x80 px (6x5 casillas a PPU 16).
            const string aspahayFacadePath = "Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_porton.png";
            Sprite aspahaySprite = AssetDatabase.LoadAssetAtPath<Sprite>(aspahayFacadePath);
            if (aspahaySprite != null)
            {
                var aspahayPoi = new TramaPoi
                {
                    id = HostalAspahayId,
                    name = HostalAspahayName,
                    category = "alojamiento",
                    address = "Gabriela Mistral 180",
                    x = AspahaySeedPos.x,
                    y = AspahaySeedPos.y
                };
                RectInt lot = plan.Locate(aspahayPoi, AspahaySeedPos, aspahaySprite, out Vector3Int facing);
                SpawnCiudadVivaPoiObject(chunksRoot, chunkMap, aspahayPoi, lot, facing, aspahaySprite, aspahayFacadePath, "fachada_ext_aspahay");
            }

            // 3. EXT-CASINO: Casino El Peso Perdido en vereda oriente de Arturo Prat frente al terminal
            const string casinoFacadePath = "Assets/_Projet/Art/Exterior/Facades/facade_casino_peso_vicuna.png";
            string resolvedCasinoPath = casinoFacadePath;
            Sprite casinoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(casinoFacadePath);
            if (casinoSprite == null)
            {
                resolvedCasinoPath = aspahayFacadePath;
                casinoSprite = aspahaySprite;
            }
            if (casinoSprite != null)
            {
                var casinoPoi = new TramaPoi
                {
                    id = CasinoElPesoPerdidoId,
                    name = CasinoElPesoPerdidoName,
                    category = "comercio_servicios",
                    address = "Arturo Prat",
                    x = CasinoSeedPos.x,
                    y = CasinoSeedPos.y
                };
                RectInt lot = plan.Locate(casinoPoi, CasinoSeedPos, casinoSprite, out Vector3Int facing);
                SpawnCiudadVivaPoiObject(chunksRoot, chunkMap, casinoPoi, lot, facing, casinoSprite, resolvedCasinoPath,
                    resolvedCasinoPath == casinoFacadePath ? null : "fachada_ext_casino");
            }

            // 4. EXT-POOL: Pool El Taco Chueco en vereda norte de Yungay casi San Martín (al frente de VIC-024)
            const string poolFacadePath = "Assets/_Projet/Art/Exterior/Facades/facade_pool_taco_vicuna.png";
            string resolvedPoolPath = poolFacadePath;
            Sprite poolSprite = AssetDatabase.LoadAssetAtPath<Sprite>(poolFacadePath);
            if (poolSprite == null)
            {
                resolvedPoolPath = aspahayFacadePath;
                poolSprite = aspahaySprite;
            }
            if (poolSprite != null)
            {
                var poolPoi = new TramaPoi
                {
                    id = PoolTacoChuecoId,
                    name = PoolTacoChuecoName,
                    category = "comercio_servicios",
                    address = "Yungay casi San Martín",
                    x = PoolSeedPos.x,
                    y = PoolSeedPos.y
                };
                RectInt lot = plan.Locate(poolPoi, PoolSeedPos, poolSprite, out Vector3Int facing);
                SpawnCiudadVivaPoiObject(chunksRoot, chunkMap, poolPoi, lot, facing, poolSprite, resolvedPoolPath,
                    resolvedPoolPath == poolFacadePath ? null : "fachada_ext_pool");
            }

            // 5. EventoChalla: zona libre de 12x8 casillas dentro de la plaza sin colisionadores
            BuildEventoChallaZone(scene, cityRoot);
        }

        private static void SpawnCiudadVivaPoiObject(
            Transform chunksRoot,
            Dictionary<Vector2Int, Transform> chunkMap,
            TramaPoi poi,
            RectInt lot,
            Vector3Int facing,
            Sprite sprite,
            string spritePath,
            string todoMarkerSuffix)
        {
            string slug = Slugify(poi.id + "_" + poi.name);
            Transform parent = GetOrCreateChunkTransform(chunksRoot, chunkMap, lot.center);

            GameObject go = new GameObject("POI_" + slug);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(lot.center.x, lot.center.y, 0f);
            go.transform.rotation = Quaternion.identity;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            sr.sprite = sprite;
            sr.enabled = true;

            PlaceElevation(sr, lot, facing, true);
            WireTimeOfDayVariants(go, sprite, spritePath);
            if (!string.IsNullOrEmpty(todoMarkerSuffix)) CreateTodoArtMarker(go.transform, todoMarkerSuffix, Vector2.zero);
            BoxCollider2D hostCol = go.GetComponent<BoxCollider2D>();
            Vector2 colOffset = hostCol != null ? hostCol.offset : Vector2.zero;
            EnsurePoiInteriorDoor(go, poi.id, lot.width, lot.height, facing, colOffset);
            EditorUtility.SetDirty(go);
        }

        private static void BuildEventoChallaZone(Scene scene, Transform cityRoot)
        {
            if (cityRoot == null) return;

            // Buscar un rectángulo libre de 12x8 dentro de la Plaza Gabriela Mistral (X: 26..86, Y: 2..52)
            // sin mover ningún objeto de la plaza.
            List<BoxCollider2D> plazaColliders = new List<BoxCollider2D>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null) continue;
                BoxCollider2D[] boxes = roots[r].GetComponentsInChildren<BoxCollider2D>(true);
                for (int i = 0; i < boxes.Length; i++)
                {
                    if (boxes[i] == null || !boxes[i].enabled || boxes[i].isTrigger) continue;
                    Vector2 c = (Vector2)boxes[i].transform.position + boxes[i].offset;
                    if (c.x >= PlazaV3MinX - 4f && c.x <= PlazaV3MaxX + 4f &&
                        c.y >= PlazaV3MinY - 4f && c.y <= PlazaV3MaxY + 4f)
                    {
                        plazaColliders.Add(boxes[i]);
                    }
                }
            }

            Vector2 bestCenter = new Vector2(56f, 42f);
            bool found = false;
            const int width = 12;
            const int height = 8;

            // Candidatos ordenados por cercanía al centro norte/sur/este/oeste de la plaza
            for (int y = Mathf.FloorToInt(PlazaV3MinY) + 4; y <= Mathf.CeilToInt(PlazaV3MaxY) - height - 3 && !found; y++)
            {
                for (int x = Mathf.FloorToInt(PlazaV3MinX) + 4; x <= Mathf.CeilToInt(PlazaV3MaxX) - width - 4 && !found; x++)
                {
                    Rect candidate = new Rect(x, y, width, height);
                    bool overlaps = false;
                    for (int c = 0; c < plazaColliders.Count; c++)
                    {
                        BoxCollider2D col = plazaColliders[c];
                        Vector2 center = (Vector2)col.transform.position + Vector2.Scale(col.offset, col.transform.lossyScale);
                        Vector2 size = Vector2.Scale(col.size, col.transform.lossyScale);
                        Rect colRect = new Rect(center - size * 0.5f, size);
                        if (candidate.Overlaps(colRect))
                        {
                            overlaps = true;
                            break;
                        }
                    }

                    if (!overlaps)
                    {
                        bestCenter = candidate.center;
                        found = true;
                    }
                }
            }

            GameObject challaGo = new GameObject("EventoChalla");
            challaGo.transform.SetParent(cityRoot, false);
            challaGo.transform.position = new Vector3(bestCenter.x, bestCenter.y, 0f);
            challaGo.transform.localScale = new Vector3(width, height, 1f);
        }

        #endregion
    }
}
#endif
