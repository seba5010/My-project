using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// R1C / R37: Controla una habitación de expansión pegada a los muros interiores de 02_Restaurant.
    /// - Bloqueada por defecto (muro sólido + ExpansionSign en el interior, sin puerta abierta).
    /// - Al comprar la expansión (o al cargar un save con ella desbloqueada), abre la puerta interior,
    ///   habilita el paso físico en el muro compartido y expande los límites de CameraController2D.
    /// </summary>
    public class ExpansionRoomController : MonoBehaviour
    {
        [Header("Identidad de Expansión")]
        public string expansionId;

        [Header("Geometría de la Habitación")]
        public Rect roomBounds;

        [Header("Referencias de Estado Cerrado / Abierto")]
        public GameObject lockedWallBlocker;
        public GameObject openDoorVisual;
        public GameObject lockedVeilOverlay;

        [Header("Paso en Muro Compartido (Solo Runtime al Desbloquear)")]
        public string sharedWallObjectName;
        public Vector3 doorwayWorldCenter;
        public Vector2 doorwayGapSize = new Vector2(1.4f, 2.0f);
        public bool isVerticalSharedWall = true;

        public bool IsUnlocked { get; private set; }

        private void OnEnable()
        {
            GameEvents.OnExpansionUnlocked += HandleExpansionUnlocked;
        }

        private void OnDisable()
        {
            GameEvents.OnExpansionUnlocked -= HandleExpansionUnlocked;
        }

        private void Start()
        {
            bool unlocked = false;
            if (!string.IsNullOrEmpty(expansionId))
            {
                if (ExpansionManager.Instance != null && ExpansionManager.Instance.IsExpansionUnlocked(expansionId))
                {
                    unlocked = true;
                }
                else
                {
                    var save = Save.SaveManager.ExistingInstance != null ? Save.SaveManager.ExistingInstance.CurrentSave : null;
                    if (save != null && save.unlockedExpansions != null &&
                        save.unlockedExpansions.Exists(id => string.Equals(id, expansionId, StringComparison.OrdinalIgnoreCase)))
                    {
                        unlocked = true;
                    }
                }
            }

            ApplyLockState(unlocked, notifyCamera: true);
        }

        private void HandleExpansionUnlocked(ExpansionSO exp)
        {
            if (exp == null || string.IsNullOrEmpty(expansionId)) return;
            if (!string.Equals(exp.expansionID, expansionId, StringComparison.OrdinalIgnoreCase)) return;

            ApplyLockState(true, notifyCamera: true);
        }

        /// <summary>
        /// Aplica el estado visual y físico de la habitación (cerrada o abierta).
        /// Seguro tanto en EditMode (tests) como en PlayMode.
        /// </summary>
        public void ApplyLockState(bool unlocked, bool notifyCamera = true)
        {
            IsUnlocked = unlocked;

            if (lockedWallBlocker != null)
            {
                lockedWallBlocker.SetActive(!unlocked);
            }

            if (openDoorVisual != null)
            {
                openDoorVisual.SetActive(unlocked);
            }

            if (lockedVeilOverlay != null)
            {
                lockedVeilOverlay.SetActive(!unlocked);
            }

            if (unlocked && Application.isPlaying)
            {
                RebuildSharedWallCollidersFor(sharedWallObjectName);
                UnblockDoorwayGridCells();
            }

            if (notifyCamera && CameraController2D.Instance != null)
            {
                CameraController2D.Instance.RefreshInteriorRoomBounds();
            }
        }

        private void UnblockDoorwayGridCells()
        {
            if (GridManager.Instance == null) return;

            float halfW = doorwayGapSize.x * 0.5f;
            float halfH = doorwayGapSize.y * 0.5f;
            Vector2Int minCell = GridManager.Instance.WorldToGrid(new Vector3(doorwayWorldCenter.x - halfW, doorwayWorldCenter.y - halfH, 0f));
            Vector2Int maxCell = GridManager.Instance.WorldToGrid(new Vector3(doorwayWorldCenter.x + halfW, doorwayWorldCenter.y + halfH, 0f));

            for (int x = minCell.x; x <= maxCell.x; x++)
            {
                for (int y = minCell.y; y <= maxCell.y; y++)
                {
                    GridManager.Instance.UnblockWall(x, y);
                }
            }
        }

        /// <summary>
        /// Divide el collider sólido del muro compartido (ej. Wall_Left, Wall_Right, Wall_Top_Left)
        /// en tiempo de ejecución dejando abiertos los vanos de las habitaciones desbloqueadas.
        /// Nunca modifica la escena guardada ni los sprites R18.
        /// </summary>
        private static void RebuildSharedWallCollidersFor(string wallName)
        {
            if (string.IsNullOrEmpty(wallName)) return;

            GameObject wallGO = GameObject.Find(wallName);
            if (wallGO == null) return;

            BoxCollider2D primaryCollider = wallGO.GetComponent<BoxCollider2D>();
            if (primaryCollider == null) return;

            var allRooms = FindObjectsByType<ExpansionRoomController>(FindObjectsInactive.Include);
            var unlockedOnWall = new List<ExpansionRoomController>();
            for (int i = 0; i < allRooms.Length; i++)
            {
                ExpansionRoomController r = allRooms[i];
                if (r != null && r.IsUnlocked && string.Equals(r.sharedWallObjectName, wallName, StringComparison.Ordinal))
                {
                    unlockedOnWall.Add(r);
                }
            }

            if (unlockedOnWall.Count == 0) return;

            // Deshabilitar el collider monolítico original y regenerar tramos sólidos alrededor de los vanos abiertos
            primaryCollider.enabled = false;

            const string carvedRootName = "_RuntimeDoorwaySegments";
            Transform existingCarved = wallGO.transform.Find(carvedRootName);
            if (existingCarved != null)
            {
                Destroy(existingCarved.gameObject);
            }

            GameObject carvedRoot = new GameObject(carvedRootName);
            carvedRoot.transform.SetParent(wallGO.transform, false);

            bool vertical = unlockedOnWall[0].isVerticalSharedWall;
            Vector3 wallCenter = wallGO.transform.TransformPoint(primaryCollider.offset);
            Vector2 wallSize = new Vector2(
                Mathf.Abs(primaryCollider.size.x * wallGO.transform.lossyScale.x),
                Mathf.Abs(primaryCollider.size.y * wallGO.transform.lossyScale.y));

            float spanMin = vertical ? (wallCenter.y - wallSize.y * 0.5f) : (wallCenter.x - wallSize.x * 0.5f);
            float spanMax = vertical ? (wallCenter.y + wallSize.y * 0.5f) : (wallCenter.x + wallSize.x * 0.5f);

            var gaps = new List<Vector2>();
            for (int i = 0; i < unlockedOnWall.Count; i++)
            {
                ExpansionRoomController r = unlockedOnWall[i];
                float center = vertical ? r.doorwayWorldCenter.y : r.doorwayWorldCenter.x;
                float halfGap = (vertical ? r.doorwayGapSize.y : r.doorwayGapSize.x) * 0.5f;
                gaps.Add(new Vector2(Mathf.Max(spanMin, center - halfGap), Mathf.Min(spanMax, center + halfGap)));
            }
            gaps.Sort((a, b) => a.x.CompareTo(b.x));

            float cursor = spanMin;
            int segIndex = 0;
            for (int i = 0; i < gaps.Count; i++)
            {
                if (gaps[i].x > cursor + 0.05f)
                {
                    CreateSolidSegment(carvedRoot.transform, $"WallSeg_{segIndex++}", vertical, wallCenter, wallSize, cursor, gaps[i].x);
                }
                cursor = Mathf.Max(cursor, gaps[i].y);
            }

            if (spanMax > cursor + 0.05f)
            {
                CreateSolidSegment(carvedRoot.transform, $"WallSeg_{segIndex}", vertical, wallCenter, wallSize, cursor, spanMax);
            }
        }

        private static void CreateSolidSegment(Transform parent, string name, bool vertical, Vector3 wallCenter, Vector2 wallSize, float segMin, float segMax)
        {
            float len = segMax - segMin;
            float mid = (segMin + segMax) * 0.5f;

            GameObject seg = new GameObject(name);
            seg.transform.SetParent(parent, false);
            seg.transform.position = vertical
                ? new Vector3(wallCenter.x, mid, 0f)
                : new Vector3(mid, wallCenter.y, 0f);

            BoxCollider2D col = seg.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = vertical
                ? new Vector2(wallSize.x, len)
                : new Vector2(len, wallSize.y);
            col.offset = Vector2.zero;
        }
    }
}
