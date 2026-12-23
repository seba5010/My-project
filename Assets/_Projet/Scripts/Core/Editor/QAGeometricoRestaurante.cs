#if UNITY_EDITOR && VDC_QA_GEOMETRICO
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Building;
using VillaDelChef.Restaurant;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// QA geométrico del restaurante 02_Restaurant.
    /// Mide SpriteRenderer reales (bounds + filas/columnas con alfa > 100/255) y reporta:
    /// FLOTANDO, ENCIMADOS, MAS_ANCHO, ORDEN, FUERA y PASILLO.
    /// PPU de referencia: el del propio sprite; 16 cuando no hay sprite (AGENTS.md regla 3).
    /// </summary>
    public static class QAGeometricoRestaurante
    {
        public const string ScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        public const string CsvPath = "Reports/QA_Geometrico/qa_geometrico.csv";
        public const string SummaryPath = "Reports/QA_Geometrico/RESUMEN.md";

        /// <summary>Umbral de alfa (100/255) para considerar visible un píxel.</summary>
        public const float AlphaThreshold = 100f / 255f;

        /// <summary>PPU canónico del proyecto (AGENTS.md regla 3) cuando no hay sprite que medir.</summary>
        public const float DefaultPixelsPerUnit = 16f;

        /// <summary>Tolerancia de contacto entre base visible y soporte: 1 píxel.</summary>
        public const float PixelTolerance = 1f;

        /// <summary>Profundidad máxima (unidades) para buscar un soporte debajo de un sprite.</summary>
        public const float SupportSearchDepthUnits = 2f;

        /// <summary>Separación vertical mínima (unidades) para comparar el orden de dibujo de dos objetos.</summary>
        public const float PairRowThresholdUnits = 0.25f;

        // R15: corredor central de cocina en las filas y=2,3,4 -> worldY de -10 a -7.
        // Rango X de la huella interior del restaurante (R18).
        public static readonly Rect KitchenAisleZone = new Rect(-8.5f, -10f, 17f, 3f);

        // R15: puerta interior de cocina centrada en (-2.5, -5.0).
        public static readonly Rect KitchenDoorZone = new Rect(-3.5f, -6f, 2f, 2f);

        // R37: Entrance_DoubleDoors en la grilla (16,15) -> world (-0.5, 3.5) con el mapeo de R15
        // (worldX = gridX - 16.5; worldY = gridY - 11.5).
        public static readonly Rect EntranceZone = new Rect(-1.5f, 2.5f, 2f, 2f);

        // ------------------------------------------------------------------
        // Lote 1: ejecución sobre la escena del restaurante
        // ------------------------------------------------------------------

        [MenuItem("Villa del Chef/QA Geometrico/Ejecutar Restaurante")]
        public static void EjecutarQA()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[QA Geometrico] No existe la escena " + ScenePath);
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != ScenePath)
            {
                if (!EditorApplication.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            List<QAFinding> findings = new List<QAFinding>();
            Dictionary<SpriteRenderer, Bounds> visibleBoundsCache = new Dictionary<SpriteRenderer, Bounds>();

            SpriteRenderer[] sceneRenderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude);
            List<SpriteRenderer> renderers = new List<SpriteRenderer>();
            for (int i = 0; i < sceneRenderers.Length; i++)
            {
                SpriteRenderer sr = sceneRenderers[i];
                if (sr != null && sr.enabled && sr.gameObject.activeInHierarchy)
                {
                    renderers.Add(sr);
                }
            }

            Bounds cameraBounds;
            bool hasCamera = TryGetCameraBounds(out cameraBounds);

            for (int i = 0; i < renderers.Count; i++)
            {
                SpriteRenderer sr = renderers[i];
                CheckFuera(sr, findings);
                if (hasCamera)
                {
                    CheckFuera(sr, cameraBounds, findings);
                }
                CheckFlotando(sr, renderers, findings, SupportSearchDepthUnits, visibleBoundsCache);
                CheckMasAncho(sr, findings);

                for (int j = i + 1; j < renderers.Count; j++)
                {
                    CheckEncimados(sr, renderers[j], findings);
                    CheckOrden(sr, renderers[j], findings);
                }
            }

            Collider2D[] colliders = Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Exclude);
            CheckPasillo(colliders, findings);

            WriteReports(findings);
            AssetDatabase.Refresh();
            Debug.Log("[QA Geometrico] " + findings.Count + " hallazgos escritos en " + CsvPath);
        }

        /// <summary>Límites en world space de la cámara ortográfica principal, si existe.</summary>
        public static bool TryGetCameraBounds(out Bounds bounds)
        {
            bounds = new Bounds(Vector3.zero, Vector3.zero);
            Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude);
            Camera target = null;
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].orthographic)
                {
                    target = cameras[i];
                    break;
                }
            }
            if (target == null)
            {
                return false;
            }

            float halfHeight = target.orthographicSize;
            float halfWidth = halfHeight * Mathf.Max(0.01f, target.aspect);
            Vector3 center = target.transform.position;
            bounds = new Bounds(
                new Vector3(center.x, center.y, 0f),
                new Vector3(halfWidth * 2f, halfHeight * 2f, 1f));
            return true;
        }

        // ------------------------------------------------------------------
        // Lote 2: mediciones reales sobre un SpriteRenderer
        // ------------------------------------------------------------------

        /// <summary>Obtiene la textura legible y el rectángulo del sprite dentro de ella.</summary>
        public static bool TryGetSpriteTextureRect(SpriteRenderer sr, out Texture2D texture, out Rect textureRect)
        {
            texture = null;
            textureRect = new Rect(0f, 0f, 0f, 0f);
            if (sr == null || sr.sprite == null)
            {
                return false;
            }

            texture = sr.sprite.texture;
            if (texture == null || !texture.isReadable)
            {
                texture = null;
                return false;
            }

            try
            {
                textureRect = sr.sprite.textureRect;
            }
            catch (System.Exception)
            {
                texture = null;
                return false;
            }

            if (textureRect.width <= 0f || textureRect.height <= 0f)
            {
                texture = null;
                return false;
            }
            return true;
        }

        /// <summary>Rectángulo mínimo en píxeles de textura que contiene todos los píxeles con alfa visible.</summary>
        public static bool TryGetVisiblePixelBounds(SpriteRenderer sr, out RectInt visible)
        {
            visible = new RectInt();
            Texture2D texture;
            Rect textureRect;
            if (!TryGetSpriteTextureRect(sr, out texture, out textureRect))
            {
                return false;
            }

            int x0 = Mathf.Clamp(Mathf.FloorToInt(textureRect.x), 0, texture.width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(textureRect.y), 0, texture.height - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(textureRect.x + textureRect.width), 0, texture.width);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(textureRect.y + textureRect.height), 0, texture.height);

            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    if (texture.GetPixel(x, y).a < AlphaThreshold)
                    {
                        continue;
                    }
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < minX || maxY < minY)
            {
                return false;
            }

            visible = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
            return true;
        }

        /// <summary>
        /// Bounds en world space de los píxeles visibles del sprite.
        /// Si la textura no es legible se devuelve el bounds completo del SpriteRenderer.
        /// </summary>
        public static Bounds GetVisibleWorldBounds(SpriteRenderer sr, IDictionary<SpriteRenderer, Bounds> visibleBoundsCache = null)
        {
            if (sr == null)
            {
                return new Bounds(Vector3.zero, Vector3.zero);
            }
            if (sr.sprite == null)
            {
                return new Bounds(sr.transform.position, Vector3.zero);
            }

            if (visibleBoundsCache != null)
            {
                Bounds cached;
                if (visibleBoundsCache.TryGetValue(sr, out cached))
                {
                    return cached;
                }
                Bounds measured = MeasureVisibleWorldBounds(sr);
                visibleBoundsCache[sr] = measured;
                return measured;
            }
            return MeasureVisibleWorldBounds(sr);
        }

        private static Bounds MeasureVisibleWorldBounds(SpriteRenderer sr)
        {
            Bounds full = sr.bounds;
            RectInt visible;
            Rect textureRect;
            if (!TryGetVisiblePixelBounds(sr, out visible) || !TryGetSpriteTextureRect(sr, out _, out textureRect))
            {
                return full;
            }

            float u0 = Mathf.Clamp01((visible.xMin - textureRect.x) / textureRect.width);
            float u1 = Mathf.Clamp01((visible.xMax - textureRect.x) / textureRect.width);
            float v0 = Mathf.Clamp01((visible.yMin - textureRect.y) / textureRect.height);
            float v1 = Mathf.Clamp01((visible.yMax - textureRect.y) / textureRect.height);

            if (sr.flipX)
            {
                float temp = u0;
                u0 = 1f - u1;
                u1 = 1f - temp;
            }
            if (sr.flipY)
            {
                float temp = v0;
                v0 = 1f - v1;
                v1 = 1f - temp;
            }

            Vector3 min = new Vector3(full.min.x + u0 * full.size.x, full.min.y + v0 * full.size.y, full.center.z);
            Vector3 max = new Vector3(full.min.x + u1 * full.size.x, full.min.y + v1 * full.size.y, full.center.z);
            Bounds result = new Bounds();
            result.SetMinMax(min, max);
            return result;
        }

        /// <summary>Ancho visible del sprite en píxeles de sprite (alfa), escalado por el transform.</summary>
        public static float GetVisibleWidthPixels(SpriteRenderer sr)
        {
            if (sr == null || sr.sprite == null)
            {
                return 0f;
            }
            RectInt visible;
            if (!TryGetVisiblePixelBounds(sr, out visible))
            {
                return sr.bounds.size.x * PpuOf(sr);
            }
            return visible.width * Mathf.Abs(sr.transform.lossyScale.x);
        }

        /// <summary>Muestrea el alfa del sprite en un punto del mundo (mapea bounds -> rect de textura).</summary>
        public static bool IsOpaqueAtWorld(SpriteRenderer sr, Vector2 worldPoint)
        {
            Texture2D texture;
            Rect textureRect;
            if (!TryGetSpriteTextureRect(sr, out texture, out textureRect))
            {
                return false;
            }

            Bounds bounds = sr.bounds;
            if (bounds.size.x <= 0f || bounds.size.y <= 0f)
            {
                return false;
            }

            float u = Mathf.InverseLerp(bounds.min.x, bounds.max.x, worldPoint.x);
            float v = Mathf.InverseLerp(bounds.min.y, bounds.max.y, worldPoint.y);
            if (sr.flipX) u = 1f - u;
            if (sr.flipY) v = 1f - v;

            int px = Mathf.FloorToInt(textureRect.x + u * textureRect.width);
            int py = Mathf.FloorToInt(textureRect.y + v * textureRect.height);
            if (px < 0 || py < 0 || px >= texture.width || py >= texture.height)
            {
                return false;
            }
            return texture.GetPixel(px, py).a >= AlphaThreshold;
        }

        /// <summary>
        /// Verifica si dos sprites comparten píxeles visibles. Devuelve el ancho (px) de la
        /// franja de solape en la que ambos tienen alfa. Sin texturas legibles cae a bounds.
        /// </summary>
        public static bool HasOpaqueOverlap(SpriteRenderer a, SpriteRenderer b, out float overlapWidthPx)
        {
            overlapWidthPx = 0f;
            if (a == null || b == null || a.sprite == null || b.sprite == null)
            {
                return false;
            }

            Bounds boundsA = a.bounds;
            Bounds boundsB = b.bounds;
            float x0 = Mathf.Max(boundsA.min.x, boundsB.min.x);
            float x1 = Mathf.Min(boundsA.max.x, boundsB.max.x);
            float y0 = Mathf.Max(boundsA.min.y, boundsB.min.y);
            float y1 = Mathf.Min(boundsA.max.y, boundsB.max.y);
            if (x1 <= x0 || y1 <= y0)
            {
                return false;
            }

            float ppu = PpuOf(a);
            if (!TryGetSpriteTextureRect(a, out _, out _) || !TryGetSpriteTextureRect(b, out _, out _))
            {
                overlapWidthPx = (x1 - x0) * ppu;
                return true;
            }

            int samplesX = Mathf.Clamp(Mathf.RoundToInt((x1 - x0) * ppu), 1, 64);
            int samplesY = Mathf.Clamp(Mathf.RoundToInt((y1 - y0) * ppu), 1, 64);
            int sharedColumns = 0;
            for (int ix = 0; ix < samplesX; ix++)
            {
                float wx = Mathf.Lerp(x0, x1, (ix + 0.5f) / samplesX);
                for (int iy = 0; iy < samplesY; iy++)
                {
                    float wy = Mathf.Lerp(y0, y1, (iy + 0.5f) / samplesY);
                    Vector2 point = new Vector2(wx, wy);
                    if (!IsOpaqueAtWorld(a, point) || !IsOpaqueAtWorld(b, point))
                    {
                        continue;
                    }
                    sharedColumns++;
                    break;
                }
            }

            overlapWidthPx = (x1 - x0) * ppu * sharedColumns / samplesX;
            return sharedColumns > 0;
        }

        /// <summary>PPU del sprite, o el canónico del proyecto si no hay sprite.</summary>
        public static float PpuOf(SpriteRenderer sr)
        {
            if (sr != null && sr.sprite != null && sr.sprite.pixelsPerUnit > 0f)
            {
                return sr.sprite.pixelsPerUnit;
            }
            return DefaultPixelsPerUnit;
        }

        /// <summary>Pisos y muros documentados en R18 (sortingOrder -30 y -20 o menor).</summary>
        public static bool IsBackgroundLayer(SpriteRenderer sr)
        {
            return sr != null && sr.sortingOrder <= -20;
        }

        /// <summary>El objeto (o un padre) declara ser superficie de apoyo.</summary>
        public static bool IsDeclaredSurface(SpriteRenderer sr)
        {
            if (sr == null)
            {
                return false;
            }
            return sr.GetComponentInParent<FurnitureSocketHost>() != null ||
                   sr.GetComponentInParent<KitchenSurfaceAnchor>() != null;
        }

        // ------------------------------------------------------------------
        // Lote 3: reglas
        // ------------------------------------------------------------------

        /// <summary>
        /// FLOTANDO: la base visible del sprite (fila más baja con alfa) no toca el objeto
        /// de apoyo más alto que quede debajo, con tolerancia de 1 píxel.
        /// </summary>
        public static void CheckFlotando(
            SpriteRenderer sr,
            IList<SpriteRenderer> supportCandidates,
            List<QAFinding> findings,
            float searchDepthUnits = SupportSearchDepthUnits,
            IDictionary<SpriteRenderer, Bounds> visibleBoundsCache = null)
        {
            if (sr == null || sr.sprite == null || findings == null)
            {
                return;
            }
            if (IsBackgroundLayer(sr))
            {
                return;
            }

            Bounds visible = GetVisibleWorldBounds(sr, visibleBoundsCache);
            Bounds full = sr.bounds;
            float ppu = PpuOf(sr);
            float tolerance = PixelTolerance / ppu;

            float bestTop = float.NegativeInfinity;
            string bestSupportName = null;
            if (supportCandidates != null)
            {
                for (int i = 0; i < supportCandidates.Count; i++)
                {
                    SpriteRenderer other = supportCandidates[i];
                    if (other == null || other == sr || other.sprite == null)
                    {
                        continue;
                    }
                    if (!other.enabled || !other.gameObject.activeInHierarchy)
                    {
                        continue;
                    }

                    Bounds otherVisible = GetVisibleWorldBounds(other, visibleBoundsCache);
                    if (otherVisible.max.x <= full.min.x + 0.001f || otherVisible.min.x >= full.max.x - 0.001f)
                    {
                        continue;
                    }

                    float top = otherVisible.max.y;
                    if (top > visible.min.y + tolerance)
                    {
                        continue;
                    }
                    if (top < visible.min.y - searchDepthUnits)
                    {
                        continue;
                    }
                    if (top > bestTop)
                    {
                        bestTop = top;
                        bestSupportName = other.gameObject.name;
                    }
                }
            }

            if (bestSupportName == null)
            {
                return;
            }

            float gapUnits = visible.min.y - bestTop;
            if (gapUnits <= tolerance)
            {
                return;
            }

            float gapPx = gapUnits * ppu;
            AddFinding(
                findings,
                sr,
                "FLOTANDO",
                gapPx,
                "ALTA - Base visible a " + FormatPx(gapPx) + " px del soporte '" + bestSupportName + "'");
        }

        /// <summary>
        /// ENCIMADOS: dos siluetas visibles se solapan y ninguna es objeto-sobre-superficie
        /// declarado (FurnitureSocketHost / KitchenSurfaceAnchor) ni hijo de la otra.
        /// </summary>
        public static void CheckEncimados(SpriteRenderer a, SpriteRenderer b, List<QAFinding> findings)
        {
            if (a == null || b == null || a == b || findings == null)
            {
                return;
            }
            if (a.sprite == null || b.sprite == null || !a.enabled || !b.enabled)
            {
                return;
            }
            if (IsBackgroundLayer(a) || IsBackgroundLayer(b))
            {
                return;
            }
            if (a.transform.IsChildOf(b.transform) || b.transform.IsChildOf(a.transform))
            {
                return;
            }
            if (IsDeclaredSurface(a) || IsDeclaredSurface(b))
            {
                return;
            }
            if (!a.bounds.Intersects(b.bounds))
            {
                return;
            }

            float overlapWidthPx;
            if (!HasOpaqueOverlap(a, b, out overlapWidthPx) || overlapWidthPx < 1f)
            {
                return;
            }

            AddFinding(
                findings,
                a,
                "ENCIMADOS",
                overlapWidthPx,
                "MEDIA - Solapamiento alfa con '" + b.gameObject.name + "' sin FurnitureSocketHost/KitchenSurfaceAnchor");
        }

        /// <summary>
        /// MAS_ANCHO: ancho visible del sprite mayor que las casillas que ocupa en la grilla
        /// (GridObject.CurrentSizeX) por el PPU del sprite.
        /// </summary>
        public static void CheckMasAncho(SpriteRenderer sr, List<QAFinding> findings)
        {
            if (sr == null || sr.sprite == null || findings == null)
            {
                return;
            }

            GridObject gridObject = sr.GetComponentInParent<GridObject>();
            if (gridObject == null)
            {
                return;
            }

            int cells = Mathf.Max(1, gridObject.CurrentSizeX);
            float ppu = PpuOf(sr);
            float expectedPx = cells * ppu;
            float visiblePx = GetVisibleWidthPixels(sr);
            if (visiblePx <= expectedPx + 0.5f)
            {
                return;
            }

            AddFinding(
                findings,
                sr,
                "MAS_ANCHO",
                visiblePx - expectedPx,
                "MEDIA - Ancho visible " + FormatPx(visiblePx) + " px > " + cells + " casilla(s) = " + FormatPx(expectedPx) + " px");
        }

        /// <summary>
        /// ORDEN: el objeto más abajo en pantalla se dibuja detrás (sortingOrder menor) de otro
        /// con el que se solapa. Exentos pisos y muros (R18) y capas de sorting distintas.
        /// </summary>
        public static void CheckOrden(SpriteRenderer a, SpriteRenderer b, List<QAFinding> findings)
        {
            if (a == null || b == null || a == b || findings == null)
            {
                return;
            }
            if (a.sprite == null || b.sprite == null)
            {
                return;
            }
            if (a.sortingLayerName != b.sortingLayerName)
            {
                return;
            }
            if (IsBackgroundLayer(a) || IsBackgroundLayer(b))
            {
                return;
            }
            if (!a.bounds.Intersects(b.bounds))
            {
                return;
            }
            if (Mathf.Abs(a.bounds.center.y - b.bounds.center.y) < PairRowThresholdUnits)
            {
                return;
            }

            SpriteRenderer lower = a.bounds.center.y < b.bounds.center.y ? a : b;
            SpriteRenderer upper = lower == a ? b : a;
            if (lower.sortingOrder >= upper.sortingOrder)
            {
                return;
            }

            float overlapHeightPx =
                (Mathf.Min(a.bounds.max.y, b.bounds.max.y) - Mathf.Max(a.bounds.min.y, b.bounds.min.y)) * PpuOf(lower);
            AddFinding(
                findings,
                lower,
                "ORDEN",
                overlapHeightPx,
                "MEDIA - Objeto inferior dibujado detrás de '" + upper.gameObject.name +
                "' (order " + lower.sortingOrder + " < " + upper.sortingOrder + ")");
        }

        /// <summary>FUERA: sprite nulo.</summary>
        public static void CheckFuera(SpriteRenderer sr, List<QAFinding> findings)
        {
            if (sr == null || findings == null || sr.sprite != null)
            {
                return;
            }
            AddFinding(findings, sr, "FUERA", 0f, "MEDIA - SpriteRenderer sin sprite");
        }

        /// <summary>FUERA: bounds visibles completamente fuera de los límites de cámara.</summary>
        public static void CheckFuera(SpriteRenderer sr, Bounds cameraBounds, List<QAFinding> findings)
        {
            if (sr == null || findings == null)
            {
                return;
            }
            if (sr.sprite == null)
            {
                AddFinding(findings, sr, "FUERA", 0f, "MEDIA - SpriteRenderer sin sprite");
                return;
            }

            Bounds visible = GetVisibleWorldBounds(sr);
            bool outside = visible.max.x < cameraBounds.min.x ||
                           visible.min.x > cameraBounds.max.x ||
                           visible.max.y < cameraBounds.min.y ||
                           visible.min.y > cameraBounds.max.y;
            if (!outside)
            {
                return;
            }

            float dx = Mathf.Max(cameraBounds.min.x - visible.max.x, visible.min.x - cameraBounds.max.x, 0f);
            float dy = Mathf.Max(cameraBounds.min.y - visible.max.y, visible.min.y - cameraBounds.max.y, 0f);
            float distancePx = Mathf.Sqrt(dx * dx + dy * dy) * PpuOf(sr);
            AddFinding(findings, sr, "FUERA", distancePx, "MEDIA - Fuera de los límites de cámara");
        }

        /// <summary>
        /// PASILLO: collider sólido en el corredor central de cocina (R15) o en las zonas de
        /// puerta interior / Entrance_DoubleDoors. Las puertas mismas quedan exceptuadas.
        /// </summary>
        public static void CheckPasillo(IEnumerable<Collider2D> colliders, List<QAFinding> findings)
        {
            if (colliders == null || findings == null)
            {
                return;
            }

            foreach (Collider2D collider in colliders)
            {
                if (collider == null || !collider.enabled || collider.isTrigger)
                {
                    continue;
                }
                if (!collider.gameObject.activeInHierarchy)
                {
                    continue;
                }
                if (IsDoorCollider(collider))
                {
                    continue;
                }

                Bounds bounds = collider.bounds;
                CheckZoneCollision(collider, bounds, KitchenAisleZone,
                    "ALTA - Collider en el corredor central de la cocina (R15)", findings);
                CheckZoneCollision(collider, bounds, KitchenDoorZone,
                    "ALTA - Collider en la puerta interior de cocina (R15)", findings);
                CheckZoneCollision(collider, bounds, EntranceZone,
                    "ALTA - Collider en Entrance_DoubleDoors (R37)", findings);
            }
        }

        private static bool IsDoorCollider(Collider2D collider)
        {
            string name = collider.gameObject.name;
            return name.IndexOf("Door", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Puerta", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void CheckZoneCollision(
            Collider2D collider,
            Bounds bounds,
            Rect zone,
            string gravedad,
            List<QAFinding> findings)
        {
            float x0 = Mathf.Max(bounds.min.x, zone.xMin);
            float x1 = Mathf.Min(bounds.max.x, zone.xMax);
            float y0 = Mathf.Max(bounds.min.y, zone.yMin);
            float y1 = Mathf.Min(bounds.max.y, zone.yMax);
            if (x1 <= x0 || y1 <= y0)
            {
                return;
            }
            AddFinding(findings, collider, "PASILLO", (x1 - x0) * DefaultPixelsPerUnit, gravedad);
        }

        // ------------------------------------------------------------------
        // Lote 4: reportes
        // ------------------------------------------------------------------

        public static void WriteReports(List<QAFinding> findings)
        {
            if (findings == null)
            {
                findings = new List<QAFinding>();
            }

            EnsureDirectory(CsvPath);
            EnsureDirectory(SummaryPath);

            StringBuilder csv = new StringBuilder();
            csv.AppendLine("objeto,ruta_jerarquica,posicion_x,posicion_y,posicion_z,regla,medida_px,gravedad");
            for (int i = 0; i < findings.Count; i++)
            {
                QAFinding finding = findings[i];
                csv.Append(CsvField(finding.objeto)).Append(',')
                   .Append(CsvField(finding.ruta)).Append(',')
                   .Append(FormatNumber(finding.posX)).Append(',')
                   .Append(FormatNumber(finding.posY)).Append(',')
                   .Append(FormatNumber(finding.posZ)).Append(',')
                   .Append(CsvField(finding.regla)).Append(',')
                   .Append(FormatNumber(finding.medidaPx)).Append(',')
                   .Append(CsvField(finding.gravedad)).AppendLine();
            }
            File.WriteAllText(CsvPath, csv.ToString(), new UTF8Encoding(false));

            StringBuilder summary = new StringBuilder();
            summary.AppendLine("# QA Geometrico - Restaurante 02_Restaurant");
            summary.AppendLine("Fecha: " + System.DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            summary.AppendLine("Metodo: medicion sobre SpriteRenderer (bounds + fila/columna con alfa > 100/255, PPU del sprite).");
            summary.AppendLine("Total hallazgos: " + findings.Count);
            summary.AppendLine();
            summary.AppendLine("## Por regla");
            string[] rules = { "FLOTANDO", "ENCIMADOS", "MAS_ANCHO", "ORDEN", "FUERA", "PASILLO" };
            for (int i = 0; i < rules.Length; i++)
            {
                summary.AppendLine("- " + rules[i] + ": " + CountRule(findings, rules[i]));
            }
            summary.AppendLine();
            summary.AppendLine("## Hallazgos");
            for (int i = 0; i < findings.Count; i++)
            {
                QAFinding finding = findings[i];
                summary.AppendLine("- [" + finding.gravedad + "] " + finding.objeto + " (" + finding.regla + "): " + FormatPx(finding.medidaPx) + " px");
            }
            File.WriteAllText(SummaryPath, summary.ToString(), new UTF8Encoding(false));
        }

        private static int CountRule(List<QAFinding> findings, string rule)
        {
            int count = 0;
            for (int i = 0; i < findings.Count; i++)
            {
                if (findings[i].regla == rule)
                {
                    count++;
                }
            }
            return count;
        }

        private static string CsvField(string value)
        {
            string text = value ?? string.Empty;
            bool needsQuotes = text.IndexOf(',') >= 0 || text.IndexOf('"') >= 0 ||
                               text.IndexOf('\n') >= 0 || text.IndexOf('\r') >= 0;
            text = text.Replace("\"", "\"\"");
            return needsQuotes ? "\"" + text + "\"" : text;
        }

        private static string FormatNumber(float value)
        {
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private static string FormatPx(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static void EnsureDirectory(string filePath)
        {
            string directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }

        // ------------------------------------------------------------------
        // Lote 5: utilidades
        // ------------------------------------------------------------------

        private static void AddFinding(List<QAFinding> findings, SpriteRenderer sr, string regla, float medidaPx, string gravedad)
        {
            if (findings == null || sr == null)
            {
                return;
            }
            Vector3 position = sr.transform.position;
            findings.Add(new QAFinding
            {
                objeto = sr.gameObject.name,
                ruta = GetHierarchyPath(sr.transform),
                posX = position.x,
                posY = position.y,
                posZ = position.z,
                regla = regla,
                medidaPx = Mathf.Round(medidaPx * 100f) / 100f,
                gravedad = gravedad
            });
        }

        private static void AddFinding(List<QAFinding> findings, Collider2D collider, string regla, float medidaPx, string gravedad)
        {
            if (findings == null || collider == null)
            {
                return;
            }
            Vector3 position = collider.transform.position;
            findings.Add(new QAFinding
            {
                objeto = collider.gameObject.name,
                ruta = GetHierarchyPath(collider.transform),
                posX = position.x,
                posY = position.y,
                posZ = position.z,
                regla = regla,
                medidaPx = Mathf.Round(medidaPx * 100f) / 100f,
                gravedad = gravedad
            });
        }

        private static string GetHierarchyPath(Transform transform)
        {
            if (transform == null)
            {
                return string.Empty;
            }
            string path = transform.name;
            Transform current = transform;
            while (current.parent != null)
            {
                current = current.parent;
                path = current.name + "/" + path;
            }
            return path;
        }
    }

    /// <summary>Hallazgo individual del QA geométrico.</summary>
    public class QAFinding
    {
        public string objeto;
        public string ruta;
        public float posX;
        public float posY;
        public float posZ;
        public string regla;
        public float medidaPx;
        public string gravedad;
    }
}
#endif
