using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.PlayerInput;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Network.Modes
{
    /// <summary>
    /// Zona runtime aislada para partidas Chef VS Chef (Arena VS).
    /// Se instancia fuera de las coordenadas del restaurante (-200, -200),
    /// utiliza inventario sandbox en memoria y jamás modifica villadelchef_save.json.
    /// </summary>
    public class ArenaVsRuntimeZone : MonoBehaviour
    {
        public static ArenaVsRuntimeZone Instance { get; private set; }
        public static bool IsArenaMatchActive => Instance != null && Instance._isActive;

        public static readonly Vector3 ArenaWorldOrigin = new Vector3(-200f, -200f, 0f);

        private GameObject _arenaRoot;
        private readonly Dictionary<string, int> _sandboxStock = new Dictionary<string, int>();
        private bool _isActive;

        private Vector3 _savedPlayerPos;
        private bool _hasSavedPlayerPos;
        private Vector2 _savedCamMin;
        private Vector2 _savedCamMax;
        private bool _savedCamCustomBounds;
        private bool _hasSavedCamBounds;

        public IReadOnlyDictionary<string, int> SandboxStock => _sandboxStock;

        public static ArenaVsRuntimeZone LaunchIsolatedArena()
        {
            if (!ChefVsChefController.IsVsModeUnlocked)
            {
                Debug.LogWarning($"[ArenaVsRuntimeZone] Lanzamiento de arena VS bloqueado (R35): {ChefVsChefController.VsLockedReason}");
                return null;
            }

            if (Instance == null)
            {
                GameObject host = new GameObject("ArenaVsRuntimeZone");
                // El host vive en el origen aislado de la arena (no hay hijos: _arenaRoot es independiente).
                host.transform.position = ArenaWorldOrigin;
                Instance = host.AddComponent<ArenaVsRuntimeZone>();
            }
            Instance.EnterArena();
            return Instance;
        }

        public static void ExitActiveArena()
        {
            if (Instance != null)
            {
                Instance.ExitArena();
            }
        }

        public void EnterArena()
        {
            if (_isActive) return;
            _isActive = true;

            _sandboxStock.Clear();
            foreach (var kv in ArenaVsSandboxInventory.CreateNormalizedStartingInventory())
            {
                _sandboxStock[kv.Key] = kv.Value;
            }

            BuildMirroredArenaWorld();
            TeleportPlayerAndCameraToArena();

            ChefVsChefController vs = (ChefVsChefController.Instance is var chefVsChefControllerRef && chefVsChefControllerRef != null ? chefVsChefControllerRef
                : FindAnyObjectByType<ChefVsChefController>(FindObjectsInactive.Include));
            if (vs == null)
            {
                GameObject ctrlGo = new GameObject("ChefVsChefController");
                vs = ctrlGo.AddComponent<ChefVsChefController>();
            }
            if (ChefVsChefController.IsVsModeUnlocked && vs.State != ChefVsChefState.InMatch)
            {
                vs.TryStartMatch(out _);
            }

            LiveSalesScoreboardUI.ShowScoreboard();
        }

        public void ExitArena()
        {
            if (!_isActive) return;
            _isActive = false;

            if (LiveSalesScoreboardUI.Instance != null)
            {
                LiveSalesScoreboardUI.Instance.Hide();
            }

            RestorePlayerAndCamera();

            if (_arenaRoot != null)
            {
                if (Application.isPlaying) Destroy(_arenaRoot);
                else DestroyImmediate(_arenaRoot);
                _arenaRoot = null;
            }

            _sandboxStock.Clear();
        }

        private void OnDestroy()
        {
            if (_isActive) ExitArena();
            if (Instance == this) Instance = null;
        }

        private void BuildMirroredArenaWorld()
        {
            if (_arenaRoot != null)
            {
                if (Application.isPlaying) Destroy(_arenaRoot);
                else DestroyImmediate(_arenaRoot);
            }

            _arenaRoot = new GameObject("ArenaVs_IsolatedWorld");
            _arenaRoot.transform.position = ArenaWorldOrigin;

            // Suelo aislado 14x14 para toda la arena simétrica
            Sprite floorSprite = (Resources.Load<Sprite>("Floor/floor_kitchen_checker") is var spriteRef && spriteRef != null ? spriteRef
                              : Resources.Load<Sprite>("Floor/floor_cement_vicuna"));
            if (floorSprite != null)
            {
                GameObject floor = new GameObject("Arena_Floor", typeof(SpriteRenderer));
                floor.transform.SetParent(_arenaRoot.transform, false);
                floor.transform.localPosition = new Vector3(ArenaVsLayoutBuilder.ArenaWidth * 0.5f,
                                                            ArenaVsLayoutBuilder.ArenaHeight * 0.5f, 0f);
                SpriteRenderer fsr = floor.GetComponent<SpriteRenderer>();
                fsr.sprite = floorSprite;
                fsr.drawMode = SpriteDrawMode.Tiled;
                fsr.size = new Vector2(ArenaVsLayoutBuilder.ArenaWidth, ArenaVsLayoutBuilder.ArenaHeight);
                fsr.sortingOrder = -30;
            }

            // Divisor central neutral (x=6..7)
            Sprite barrierSprite = Resources.Load<Sprite>("Floor/floor_solera_vicuna");
            if (barrierSprite != null)
            {
                GameObject divider = new GameObject("Arena_NeutralCorridorDivider", typeof(SpriteRenderer), typeof(BoxCollider2D));
                divider.transform.SetParent(_arenaRoot.transform, false);
                divider.transform.localPosition = new Vector3((ArenaVsLayoutBuilder.CenterLaneMinX + ArenaVsLayoutBuilder.CenterLaneMaxX) * 0.5f + 0.5f,
                                                              ArenaVsLayoutBuilder.ArenaHeight * 0.5f, 0f);
                SpriteRenderer dsr = divider.GetComponent<SpriteRenderer>();
                dsr.sprite = barrierSprite;
                dsr.drawMode = SpriteDrawMode.Tiled;
                dsr.size = new Vector2(1.0f, ArenaVsLayoutBuilder.ArenaHeight);
                dsr.color = new Color(0.85f, 0.28f, 0.24f, 0.9f);
                dsr.sortingOrder = -10;
                BoxCollider2D col = divider.GetComponent<BoxCollider2D>();
                col.size = new Vector2(1.0f, ArenaVsLayoutBuilder.ArenaHeight);
            }

            // Instanciar estaciones simétricas desde ArenaVsLayoutBuilder
            var slots = ArenaVsLayoutBuilder.GenerateCanonicalLayout();
            for (int i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                string side = slot.isHostSide ? "Host" : "Guest";
                GameObject go = new GameObject($"ArenaSlot_{side}_{slot.stationId}_{i}",
                    typeof(SpriteRenderer), typeof(BoxCollider2D));
                go.transform.SetParent(_arenaRoot.transform, false);
                go.transform.localPosition = new Vector3(slot.gridPos.x + 0.5f, slot.gridPos.y + 0.5f, 0f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, -slot.rotationDegrees);

                FurnitureSO fso = Resources.Load<FurnitureSO>($"Furniture/{slot.stationId}");
                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                sr.sprite = fso != null ? ((fso.spriteFront != null ? fso.spriteFront : fso.shopIcon)) : null;
                sr.sortingOrder = 5;
                if (sr.sprite != null)
                {
                    float maxDim = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
                    if (maxDim > 1.05f)
                    {
                        float s = 0.95f / maxDim;
                        go.transform.localScale = new Vector3(s, s, 1f);
                    }
                }

                BoxCollider2D col = go.GetComponent<BoxCollider2D>();
                float sx = Mathf.Max(0.1f, Mathf.Abs(go.transform.localScale.x));
                float sy = Mathf.Max(0.1f, Mathf.Abs(go.transform.localScale.y));
                col.size = new Vector2(0.9f / sx, 0.9f / sy);
            }
        }

        private void TeleportPlayerAndCameraToArena()
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                _savedPlayerPos = player.transform.position;
                _hasSavedPlayerPos = true;
                player.transform.position = ArenaWorldOrigin + new Vector3(3f, 6f, 0f);
            }

            CameraController2D cam = (CameraController2D.Instance is var cameraController2DRef && cameraController2DRef != null ? cameraController2DRef : FindAnyObjectByType<CameraController2D>());
            if (cam != null)
            {
                _savedCamMin = cam.minBounds;
                _savedCamMax = cam.maxBounds;
                _savedCamCustomBounds = cam.useCustomBounds;
                _hasSavedCamBounds = true;

                cam.useCustomBounds = true;
                cam.minBounds = new Vector2(ArenaWorldOrigin.x - 4f, ArenaWorldOrigin.y - 4f);
                cam.maxBounds = new Vector2(ArenaWorldOrigin.x + ArenaVsLayoutBuilder.ArenaWidth + 4f,
                                            ArenaWorldOrigin.y + ArenaVsLayoutBuilder.ArenaHeight + 4f);
                cam.SnapToTarget();
            }
        }

        private void RestorePlayerAndCamera()
        {
            PlayerController player = FindAnyObjectByType<PlayerController>();
            if (player != null && _hasSavedPlayerPos)
            {
                player.transform.position = _savedPlayerPos;
                _hasSavedPlayerPos = false;
            }

            CameraController2D cam = (CameraController2D.Instance is var cameraController2DRef && cameraController2DRef != null ? cameraController2DRef : FindAnyObjectByType<CameraController2D>());
            if (cam != null && _hasSavedCamBounds)
            {
                cam.useCustomBounds = _savedCamCustomBounds;
                cam.minBounds = _savedCamMin;
                cam.maxBounds = _savedCamMax;
                _hasSavedCamBounds = false;
                cam.SnapToTarget();
            }
        }
    }
}
