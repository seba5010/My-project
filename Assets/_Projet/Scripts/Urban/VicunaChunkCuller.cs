using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Environment;
using VillaDelChef.Managers;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Componente de culling por chunks (32×32 tiles) para rendimiento móvil en 05_Vicuna.unity (R2).
    /// Mantiene activos únicamente los chunks dentro de <see cref="activeRadiusTiles"/> alrededor de
    /// la cámara principal, reduciendo drásticamente los SpriteRenderers activos por cuadro.
    /// </summary>
    public sealed class VicunaChunkCuller : MonoBehaviour
    {
        [Serializable]
        public sealed class ChunkEntry
        {
            public Vector2Int coord;
            public Vector2 center;
            public GameObject root;
        }

        [Tooltip("Tamaño de cada chunk en unidades de mundo / tiles.")]
        public float chunkSize = 32f;

        [Tooltip("Radio en tiles desde la cámara dentro del cual los chunks permanecen activos.")]
        public float activeRadiusTiles = 58f;

        [Serializable]
        public struct PerformanceReport
        {
            public Vector2 focusPoint;
            public int totalChunks;
            public int activeChunks;
            public int activeChunkRenderers;
            public int totalChunkRenderers;
            public int activeChunkColliders;
            public int tilemapCells;
            public long estimatedMemoryBytes;

            public float EstimatedMemoryMB => estimatedMemoryBytes / (1024f * 1024f);

            public string ToSummaryString()
            {
                return "Chunks=" + activeChunks + "/" + totalChunks +
                       ", RenderersActivos=" + activeChunkRenderers + "/" + totalChunkRenderers +
                       ", CollidersActivos=" + activeChunkColliders +
                       ", CeldasTilemap=" + tilemapCells +
                       ", MemAprox=" + EstimatedMemoryMB.ToString("F2") + " MB";
            }
        }

        [Tooltip("Intervalo mínimo entre actualizaciones de culling en segundos.")]
        public float updateInterval = 0.2f;

        [Tooltip("Cantidad total de celdas asignadas en Tilemaps de ciudad (para estimación de memoria).")]
        public int totalTilemapCells;

        [SerializeField]
        private List<ChunkEntry> chunks = new List<ChunkEntry>();

        private float _nextUpdateTime;
        private Vector2 _lastCameraPos = new Vector2(float.NaN, float.NaN);

        public IReadOnlyList<ChunkEntry> Chunks => chunks;

        public int ActiveChunkCount
        {
            get
            {
                int active = 0;
                for (int i = 0; i < chunks.Count; i++)
                {
                    if (chunks[i]?.root != null && chunks[i].root.activeSelf)
                        active++;
                }
                return active;
            }
        }

        public void SetChunks(List<ChunkEntry> entries)
        {
            chunks = entries ?? new List<ChunkEntry>();
            _lastCameraPos = new Vector2(float.NaN, float.NaN);
        }

        private void OnEnable()
        {
            Camera cam = Camera.main;
            if (cam != null)
                UpdateCulling(new Vector2(cam.transform.position.x, cam.transform.position.y));
        }

        [HideInInspector] public GameObject[] frontageLayers;
        [HideInInspector] public GameObject[] patioLayers;
        private int _frontagePhase = -1;
        private int _patioPhase = -1;

        private void UpdateFrontages()
        {
            var clock = WorldClockManager.Instance;
            float hour = clock == null ? 12f : clock.CurrentHour + clock.CurrentMinute / 60f;
            var phase = DayPhaseSchedule.GetPhase(hour);

            if (frontageLayers != null && frontageLayers.Length == 4)
            {
                int next = phase == DayPhase.Dawn ? 1 : phase == DayPhase.Sunset ? 2 :
                    phase == DayPhase.Night || phase == DayPhase.DeepNight ? 3 : 0;
                if (next != _frontagePhase)
                {
                    for (int i = 0; i < frontageLayers.Length; i++)
                        if (frontageLayers[i] != null) frontageLayers[i].SetActive(i == next);
                    _frontagePhase = next;
                }
            }

            if (patioLayers != null && patioLayers.Length == 5)
            {
                int nextPatio = phase == DayPhase.Dawn ? 1 : phase == DayPhase.Sunset ? 2 :
                    phase == DayPhase.Night ? 3 : phase == DayPhase.DeepNight ? 4 : 0;
                if (nextPatio != _patioPhase)
                {
                    for (int i = 0; i < patioLayers.Length; i++)
                        if (patioLayers[i] != null) patioLayers[i].SetActive(i == nextPatio);
                    _patioPhase = nextPatio;
                }
            }
        }

        private void LateUpdate()
        {
            UpdateFrontages();
            if (Time.unscaledTime < _nextUpdateTime)
                return;

            Camera cam = Camera.main;
            if (cam == null)
                return;

            Vector2 camPos = new Vector2(cam.transform.position.x, cam.transform.position.y);
            if (!float.IsNaN(_lastCameraPos.x) && (camPos - _lastCameraPos).sqrMagnitude < 16f)
                return;

            _nextUpdateTime = Time.unscaledTime + Mathf.Max(0.05f, updateInterval);
            UpdateCulling(camPos);
        }

        /// <summary>
        /// Activa los chunks cercanos a <paramref name="focusPoint"/> y desactiva los lejanos.
        /// Retorna la cantidad de chunks activos tras la evaluación.
        /// </summary>
        public int UpdateCulling(Vector2 focusPoint)
        {
            _lastCameraPos = focusPoint;
            float radiusWithHalfChunk = Mathf.Max(chunkSize, activeRadiusTiles) + chunkSize * 0.65f;
            float radiusSq = radiusWithHalfChunk * radiusWithHalfChunk;

            int activeCount = 0;
            for (int i = 0; i < chunks.Count; i++)
            {
                ChunkEntry entry = chunks[i];
                if (entry == null || entry.root == null)
                    continue;

                float sqDist = (entry.center - focusPoint).sqrMagnitude;
                bool shouldBeActive = sqDist <= radiusSq;
                if (entry.root.activeSelf != shouldBeActive)
                    entry.root.SetActive(shouldBeActive);

                if (shouldBeActive)
                    activeCount++;
            }

            return activeCount;
        }

        /// <summary>
        /// Cuenta los <see cref="Renderer"/> actualmente activos en jerarquía dentro de los chunks gestionados.
        /// </summary>
        public int CountActiveRenderers()
        {
            int count = 0;
            for (int i = 0; i < chunks.Count; i++)
            {
                ChunkEntry entry = chunks[i];
                if (entry == null || entry.root == null || !entry.root.activeInHierarchy)
                    continue;

                Renderer[] renderers = entry.root.GetComponentsInChildren<Renderer>(false);
                for (int r = 0; r < renderers.Length; r++)
                {
                    if (renderers[r] != null && renderers[r].enabled)
                        count++;
                }
            }

            return count;
        }

        /// <summary>
        /// Evalúa el culling en <paramref name="focusPoint"/> y genera un reporte de renderers activos
        /// y memoria aproximada (Tilemap + chunks + SpriteRenderers compartiendo atlas) para QA móvil (R2B).
        /// </summary>
        public PerformanceReport BuildPerformanceReport(Vector2 focusPoint, int tilemapCellsOverride = -1)
        {
            int activeChunks = UpdateCulling(focusPoint);
            int activeRenderers = 0;
            int totalRenderers = 0;
            int activeColliders = 0;

            for (int i = 0; i < chunks.Count; i++)
            {
                ChunkEntry entry = chunks[i];
                if (entry == null || entry.root == null)
                    continue;

                Renderer[] renderers = entry.root.GetComponentsInChildren<Renderer>(true);
                int enabledInChunk = 0;
                for (int r = 0; r < renderers.Length; r++)
                {
                    if (renderers[r] != null && renderers[r].enabled)
                        enabledInChunk++;
                }

                totalRenderers += enabledInChunk;
                if (entry.root.activeInHierarchy)
                {
                    activeRenderers += enabledInChunk;
                    Collider2D[] cols = entry.root.GetComponentsInChildren<Collider2D>(false);
                    for (int c = 0; c < cols.Length; c++)
                    {
                        if (cols[c] != null && cols[c].enabled)
                            activeColliders++;
                    }
                }
            }

            int cells = tilemapCellsOverride >= 0 ? tilemapCellsOverride : totalTilemapCells;
            // Estimación conservadora: ~48 B por celda Tilemap + ~1.5 KB por Renderer/Transform + ~512 B por chunk root
            long estimatedBytes = (long)Mathf.Max(0, cells) * 48L +
                                  (long)totalRenderers * 1536L +
                                  (long)chunks.Count * 512L;

            return new PerformanceReport
            {
                focusPoint = focusPoint,
                totalChunks = chunks.Count,
                activeChunks = activeChunks,
                activeChunkRenderers = activeRenderers,
                totalChunkRenderers = totalRenderers,
                activeChunkColliders = activeColliders,
                tilemapCells = cells,
                estimatedMemoryBytes = estimatedBytes
            };
        }
    }
}
