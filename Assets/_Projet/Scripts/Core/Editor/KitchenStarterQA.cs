#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Preservation;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Play Mode UAT for VDC-KITCHEN-STARTER-001. Runs against an isolated save and
    /// the real 02_Restaurant scene, never against the player's persistent save.
    /// </summary>
    [InitializeOnLoad]
    public static class KitchenStarterQA
    {
        internal const string SavePathKey = "VDC.KitchenStarter.SavePath";
        internal const string ModeKey = "VDC.KitchenStarter.Mode";
        private const string WaitingKey = "VDC.KitchenStarter.Waiting";
        private const string RunningKey = "VDC.KitchenStarter.Running";
        private const string ExitKey = "VDC.KitchenStarter.Exit";
        private const string ScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        internal const string OutputFolder = "Assets/_Projet/Documentation/QA/UAT/20261021/kitchen_starter";

        private static readonly List<string> results = new List<string>();
        private static int failures;
        private static double readyAfter;

        static KitchenStarterQA()
        {
            string savedPath = SessionState.GetString(SavePathKey, "");
            if (!string.IsNullOrEmpty(savedPath)) SaveManager.SetSaveFilePathForTests(savedPath);

            EditorApplication.playModeStateChanged += PlayStateChanged;
            EditorApplication.update += BeginWhenReady;
            readyAfter = EditorApplication.timeSinceStartup + 3;
        }

        public static void RunNewGameBatch() => StartBatch("newgame");
        public static void RunLegacyBatch() => StartBatch("legacy");

        private static void StartBatch(string mode)
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("KitchenStarterQA is a batch harness. Use -batchmode -executeMethod.");
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("Gameplay scene not found", ScenePath);

            string folder = Path.GetFullPath(OutputFolder);
            Directory.CreateDirectory(folder);
            string newGameSave = Path.Combine(folder, "newgame_save.json");
            string targetSave = mode == "legacy"
                ? Path.Combine(folder, "legacy_save.json")
                : newGameSave;

            if (mode == "legacy")
            {
                if (!File.Exists(newGameSave))
                    throw new FileNotFoundException("Run RunNewGameBatch first; seed save not found.", newGameSave);
                SeedLegacySave(newGameSave, targetSave);
            }
            else if (File.Exists(targetSave))
            {
                File.Delete(targetSave);
            }

            results.Clear();
            failures = 0;
            SessionState.SetBool(RunningKey, false);
            SessionState.SetBool("VDC.KitchenStarterQA.Active", true);
            SessionState.SetInt(ExitKey, 0);
            Application.logMessageReceived -= RecordError;
            SaveManager.SetSaveFilePathForTests(targetSave);
            SessionState.SetString(SavePathKey, targetSave);
            SessionState.SetString(ModeKey, mode);
            SessionState.SetBool(WaitingKey, true);
            readyAfter = EditorApplication.timeSinceStartup + 3;
            foreach (string suffix in new[] { "", ".bak", ".tmp", ".meta" })
            {
                if ((suffix.Length == 0 || suffix == ".meta") && mode == "legacy") continue;
                string stale = targetSave + suffix;
                if (File.Exists(stale)) File.Delete(stale);
            }
            foreach (string stale in Directory.GetFiles(folder, Path.GetFileName(targetSave) + ".premigration-*.bak"))
                File.Delete(stale);
            Debug.Log($"[KitchenStarterQA] Queued {mode} with isolated save: {targetSave}");
        }

        private static void SeedLegacySave(string source, string target)
        {
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(source));
            if (data == null) throw new InvalidDataException("Could not parse seed save.");
            data.saveVersion = 14;
            data.starterLayoutInitialized = false;
            data.starterLayoutVersion = 0;

            PlacedFurnitureData moved = data.placedFurniture?.FirstOrDefault(e =>
                e != null && e.furnitureID == "kitchen_worktop" && e.gridX == 22 && e.gridY == 1);
            if (moved == null)
                throw new InvalidDataException("Seed save does not contain the expected moved worktop at 22,1.");
            moved.gridX = 23;
            moved.gridY = 5;
            moved.rotationDegrees = 90;
            data.placedFurniture.Add(new PlacedFurnitureData
            {
                instanceID = "legacy-wood-oven", furnitureID = "station_horno", gridX = 17, gridY = 1
            });

            File.WriteAllText(target, JsonUtility.ToJson(data, true));
        }

        private static void BeginWhenReady()
        {
            if (!SessionState.GetBool(WaitingKey, false)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                readyAfter = EditorApplication.timeSinceStartup + 2;
                return;
            }
            if (EditorApplication.timeSinceStartup < readyAfter) return;

            SessionState.SetBool(WaitingKey, false);
            EditorApplication.delayCall += () =>
            {
                // RestaurantSceneSetupEditor runs its own delayCall on editor load. Run this
                // after that callback and pin the QA scene so 00_Boot cannot take over.
                SetPlayModeStartScene();
            };
        }

        private static void SetPlayModeStartScene()
        {
            SceneAsset restaurantScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            EditorSceneManager.playModeStartScene = restaurantScene;
            Debug.Log("[KitchenStarterQA] PlayMode start scene: " + ScenePath);
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            SessionState.SetBool(RunningKey, true);
            EditorApplication.EnterPlaymode();
        }

        private static void PlayStateChanged(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(RunningKey, false)) return;

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                results.Clear();
                failures = 0;
                Application.logMessageReceived += RecordError;
                var driver = new GameObject("KitchenStarterQA_Driver").AddComponent<KitchenStarterQADriver>();
                UnityEngine.Object.DontDestroyOnLoad(driver.gameObject);
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool(RunningKey, false);
                SessionState.SetBool("VDC.KitchenStarterQA.Active", false);
                WriteReport();
                EditorApplication.Exit(SessionState.GetInt(ExitKey, 1));
            }
        }

        private static void RecordError(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                failures++;
                results.Add("FAIL (Unity error): " + message + "\n" + stack);
            }
        }

        internal static void Check(bool condition, string label)
        {
            if (!condition) throw new Exception(label);
            results.Add("PASS: " + label);
            Debug.Log("[KitchenStarterQA] PASS: " + label);
        }

        internal static void AddResult(string text)
        {
            results.Add(text);
        }

        internal static void Finish(Exception error)
        {
            if (error != null)
            {
                failures++;
                results.Add("FAIL: " + error);
                Debug.LogException(error);
            }
            Application.logMessageReceived -= RecordError;
            WriteReport();
            SessionState.SetInt(ExitKey, failures == 0 ? 0 : 1);
            EditorApplication.ExitPlaymode();
        }

        internal static void WriteLayoutSnapshot(string mode, string savePath, BuildManager build, GridManager grid)
        {
            if (build == null) return;
            var snapshot = new LayoutSnapshot
            {
                mode = mode,
                savePath = savePath,
                takenAtUtc = DateTime.UtcNow.ToString("O"),
                furniture = new List<LayoutEntry>()
            };

            foreach (var obj in build.activeFurniture)
            {
                if (obj == null || obj.IsBeingDestroyed || !obj.gameObject.activeInHierarchy) continue;
                snapshot.furniture.Add(new LayoutEntry
                {
                    instanceID = obj.instanceID,
                    furnitureID = obj.furnitureData != null ? obj.furnitureData.furnitureID : "(null)",
                    type = obj.GetType().Name,
                    gridX = obj.gridPosition.x,
                    gridY = obj.gridPosition.y,
                    rotation = obj.rotationDegrees,
                    surfaceHostID = obj.SurfaceHost != null ? obj.SurfaceHost.instanceID : "",
                    surfaceSlot = obj.SurfaceSlot
                });
            }

            string folder = Path.GetFullPath(OutputFolder);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "layout_" + mode + ".json"), JsonUtility.ToJson(snapshot, true));
        }

        private static void WriteReport()
        {
            try
            {
                string folder = Path.GetFullPath(OutputFolder);
                Directory.CreateDirectory(folder);
                string mode = SessionState.GetString(ModeKey, "unknown");
                File.WriteAllLines(Path.Combine(folder, "results_" + mode + ".log"), results.Concat(new[]
                {
                    "Checks: " + results.Count(x => x.StartsWith("PASS:")),
                    "Errors: " + failures,
                    failures == 0 ? "VERDICT: PASS" : "VERDICT: FAIL -- see failures above"
                }));
            }
            catch (Exception ex)
            {
                Debug.LogError("[KitchenStarterQA] Could not write report: " + ex);
            }
        }

        [Serializable]
        private class LayoutSnapshot
        {
            public string mode;
            public string savePath;
            public string takenAtUtc;
            public List<LayoutEntry> furniture;
        }

        [Serializable]
        private class LayoutEntry
        {
            public string instanceID;
            public string furnitureID;
            public string type;
            public int gridX;
            public int gridY;
            public int rotation;
            public string surfaceHostID;
            public int surfaceSlot;
        }
    }

    public sealed class KitchenStarterQADriver : MonoBehaviour
    {
        private string mode;
        private string savePath;
        private GridManager grid;
        private BuildManager build;
        private SaveManager saves;
        private Camera qaCamera;
        private float started;

        private void Start()
        {
            mode = SessionState.GetString(KitchenStarterQA.ModeKey, "newgame");
            savePath = SessionState.GetString(KitchenStarterQA.SavePathKey, "");
            started = Time.realtimeSinceStartup;
            grid = GridManager.Instance;
            build = BuildManager.Instance;
            saves = SaveManager.Instance;

            EnsureQaCamera();
            Capture("before_" + mode);
            StartCoroutine(Guard(Run()));
        }

        private IEnumerator Guard(IEnumerator test)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(test);
            Exception error = null;
            while (stack.Count > 0)
            {
                object next = null;
                bool more;
                try
                {
                    if (Time.realtimeSinceStartup - started > 120) throw new TimeoutException("Kitchen starter UAT exceeded 120s");
                    more = stack.Peek().MoveNext();
                    if (more) next = stack.Peek().Current;
                }
                catch (Exception ex)
                {
                    error = ex;
                    break;
                }

                if (!more) { stack.Pop(); continue; }
                if (next is IEnumerator nested) stack.Push(nested);
                else yield return next;
            }
            KitchenStarterQA.Finish(error);
        }

        private static void Check(bool condition, string label) => KitchenStarterQA.Check(condition, label);

        private IEnumerator Run()
        {
            Check(SceneManager.GetActiveScene().name == "02_Restaurant",
                "QA harness started directly in 02_Restaurant (not Boot/MainMenu)");
            float timeout = started + 30f;
            while (Time.realtimeSinceStartup < timeout)
            {
                grid = GridManager.Instance;
                build = BuildManager.Instance;
                saves = SaveManager.Instance;
                if (grid != null && build != null && saves != null && saves.CurrentSave != null && build.FurnitureLayoutInitialized)
                    break;
                yield return null;
            }

            Check(grid != null, "GridManager available");
            Check(build != null && build.FurnitureLayoutInitialized, "BuildManager completed the one-time layout decision");
            Check(saves != null && saves.CurrentSave != null, "SaveManager has an isolated current save");
            Check(File.Exists(savePath), "Isolated save file exists after startup");
            yield return null;
            yield return null;

            SaveData save = saves.CurrentSave;
            Check(save.starterLayoutInitialized, "Save flags the starter layout as initialized");
            Check(save.saveVersion == SaveManager.CURRENT_SAVE_VERSION, "Save uses current version " + SaveManager.CURRENT_SAVE_VERSION);
            Check(save.hasSavedFurnitureLayout && save.placedFurniture != null && save.placedFurniture.Count > 0,
                "Starter layout registered IDs and produced a furniture snapshot");

            if (mode == "legacy") yield return VerifyLegacy(save);
            else yield return VerifyNewGame(save);
        }

        private IEnumerator VerifyNewGame(SaveData save)
        {
            Check(grid.GetZoneAt(8, 1) == ZoneType.Kitchen && grid.GetZoneAt(23, 6) == ZoneType.Kitchen,
                "Kitchen bounds classify the real interior as Kitchen");
            Check(grid.GetZoneAt(8, 7) == ZoneType.Dining && grid.GetZoneAt(23, 15) == ZoneType.Dining,
                "Dining bounds classify the dining room as Dining");
            Check(grid.GetZoneAt(5, 4) == ZoneType.Exterior
                && grid.GetZoneAt(25, 4) == ZoneType.Exterior
                && grid.GetZoneAt(12, 0) == ZoneType.Exterior,
                "Street, opposite wall and bottom wall are Exterior, not Kitchen");

            var active = ActiveFurniture();
            var starter = active.Where(IsStarterTopLevel).ToList();
            Check(starter.Count == KitchenLayoutPlan.Slots.Length, "One module per starter slot");
            foreach (var slot in KitchenLayoutPlan.Slots)
                Check(starter.Count(o => o.furnitureData.furnitureID == slot.id && o.gridPosition == slot.position) == 1,
                    "Starter slot " + slot.id + "@" + slot.position);
            Check(active.OfType<WashStation>().Count() == 1, "One sink");
            Check(active.OfType<ColdStorageStation>().Count() == 2, "Refrigerator and freezer");
            Check(active.OfType<DeliveryCounter>().Count() == 1, "One pass");
            Check(active.OfType<KitchenWorkSurface>().Count() == 3, "Two worktops and compact support");
            Check(SingleCooking(active, StationType.HornoIndustrial).gridPosition == new Vector2Int(15, 1), "Industrial oven");
            Check(!active.OfType<CookingStation>().Any(s => s.stationType == StationType.Horno), "Wood oven locked");
            Check(active.OfType<CraftingStation>().Count(c => c.SurfaceHost == null) == 3, "Three standalone crafting stations");

            foreach (var obj in starter)
            {
                Check(grid.IsInsideKitchen(obj.gridPosition), "Starter module inside restaurant: " + Id(obj) + "@" + obj.gridPosition);
            }
            foreach (var obj in active.Where(o => o.SurfaceHost == null && IsKitchenFunctional(o)))
            {
                Check(grid.IsInsideKitchen(obj.gridPosition),
                    "Functional kitchen module not outside: " + Id(obj) + "@" + obj.gridPosition);
            }

            var player = FindAnyObjectByType<PlayerController>();
            Check(player != null, "Player avatar exists");
            Check(grid.WorldToGrid(player.transform.position) == KitchenLayoutPlan.AisleProbe,
                "Player starts in the free aisle, not inside a station");

            Check(grid.IsWalkable(12, 3) && grid.IsWalkable(12, 4) && grid.IsWalkable(12, 2),
                "Central kitchen aisle is walkable");
            Check(GridPathfinding.FindPath(new Vector2Int(12, 3), new Vector2Int(13, 5)) != null,
                "Kitchen aisle remains connected to the pass side");
            foreach (var obj in active.Where(o => o.SurfaceHost == null && IsKitchenFunctional(o)))
            {
                Check(GridPathfinding.FindPath(KitchenLayoutPlan.AisleProbe, obj) != null,
                    "Station reachable from kitchen aisle: " + Id(obj) + "@" + obj.gridPosition);
            }

            int checkedCells = 0;
            foreach (var obj in active.Where(o => o.SurfaceHost == null && o.furnitureData != null && o.furnitureData.category != FurnitureCategory.Piso))
            {
                if (!grid.IsInsideKitchen(obj.gridPosition) && !grid.IsInsideDining(obj.gridPosition.x, obj.gridPosition.y)) continue;
                for (int x = obj.gridPosition.x; x < obj.gridPosition.x + obj.CurrentSizeX; x++)
                {
                    for (int y = obj.gridPosition.y; y < obj.gridPosition.y + obj.CurrentSizeY; y++)
                    {
                        if (!grid.IsInsideKitchen(x, y) && !grid.IsInsideDining(x, y)) continue;
                        var cell = grid.GetCell(x, y);
                        if (cell == null) continue;
                        Check(cell.occupyingObject == obj, "Grid ownership is unique for " + Id(obj) + " at " + x + "," + y);
                        checkedCells++;
                    }
                }
            }
            Check(checkedCells > 20, "Starter layout owns its full grid footprint");

            var persisted = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
            Check(persisted != null && persisted.starterLayoutInitialized, "Persisted JSON contains starterLayoutInitialized");
            Check(persisted.placedFurniture.Count(e => e.furnitureID == "kitchen_worktop") == 2, "Two full-size worktops");
            Check(!persisted.placedFurniture.Any(e => e.furnitureID == "station_horno"), "No starter wood oven");

            Capture("after_new_game");
            KitchenStarterQA.WriteLayoutSnapshot("newgame", savePath, build, grid);

            // Player freedom: move a free worktop through the real build-mode path.
            var plain = active.OfType<KitchenWorkSurface>().First(w => w.gridPosition == new Vector2Int(17, 1));
            Check(!plain.HasMounted, "Reserve worktop has no mounted appliance");
            string movedID = plain.instanceID;
            build.StartMovingObject(plain);
            Check(build.MovingObject == plain, "Build mode accepts moving an existing worktop");
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(22, 1)));
            Check(build.IsCurrentPosValid, "Moved worktop target is valid");
            Check(build.TryPlaceObject(), "Build mode places the moved worktop");
            yield return null;

            var moved = build.activeFurniture.OfType<KitchenWorkSurface>().FirstOrDefault(w => w.instanceID == movedID);
            Check(moved != null && moved.gridPosition == new Vector2Int(22, 1), "Moved worktop keeps its identity at 22,1");
            Check(grid.GetCell(22, 1).occupyingObject == moved, "Moved worktop owns its new cells");
            Check(grid.GetCell(17, 1).occupyingObject == null, "Old worktop cells are released");
            Check(GridPathfinding.FindPath(KitchenLayoutPlan.AisleProbe, moved) != null, "Moved worktop remains reachable");

            // The player can customize surfaces and partitions after the starter layout.
            var floorSO = Resources.Load<FurnitureSO>("Furniture/floor_wood_oak");
            var wallSO = Resources.Load<FurnitureSO>("Furniture/wall_kitchen_partition");
            Check(floorSO != null && wallSO != null, "Custom floor and partition definitions resolve");
            VillaDelChef.Economy.EconomyManager.Instance?.AddCoins(200);
            build.SelectFurnitureToBuild(floorSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(12, 5)));
            Check(build.IsCurrentPosValid, "Build mode accepts a custom floor in the kitchen");
            Check(build.TryPlaceObject(), "Build mode places the custom floor");
            yield return null;
            build.SelectFurnitureToBuild(wallSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(8, 5)));
            Check(build.IsCurrentPosValid, "Build mode accepts an interior partition wall");
            Check(build.TryPlaceObject(), "Build mode places the interior partition wall");
            yield return null;
            build.SetBuildMode(false);
            Capture("after_move");

            Check(saves.SaveGame(), "Game saves after the player modification");
            yield return null;
            var savedAfterMove = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
            Check(savedAfterMove.placedFurniture.Any(e => e.instanceID == movedID && e.gridX == 22 && e.gridY == 1),
                "Saved JSON records the player's moved worktop");
            Check(savedAfterMove.placedFurniture.Any(e => e.furnitureID == "floor_wood_oak" && e.gridX == 12 && e.gridY == 5),
                "Saved JSON records the custom floor finish");
            Check(savedAfterMove.placedFurniture.Any(e => e.furnitureID == "wall_kitchen_partition" && e.gridX == 8 && e.gridY == 5),
                "Saved JSON records the custom partition wall");

            build.RestoreFromSave(savedAfterMove);
            yield return null;
            yield return null;

            var restored = build.activeFurniture.OfType<KitchenWorkSurface>().FirstOrDefault(w => w.instanceID == movedID);
            Check(restored != null && restored.gridPosition == new Vector2Int(22, 1), "Continue restores the moved worktop at 22,1");
            Check(build.activeFurniture.OfType<KitchenWorkSurface>().Count() == 3, "Continue does not duplicate worktops");
            Check(SingleCooking(ActiveFurniture(), StationType.HornoIndustrial) != null, "Continue keeps the industrial oven");
            Check(build.activeFurniture.OfType<DeliveryCounter>().Count() == 1 && DeliveryCounter.Instance != null,
                "Continue reconstructs one functional delivery pass");
            Check(build.activeFurniture.OfType<KitchenWorkSurface>().Any(w => w.gridPosition == new Vector2Int(16, 5)),
                "Continue restores the prep worktop");
            Check(build.activeFurniture.Any(o => o.furnitureData != null && o.furnitureData.furnitureID == "floor_wood_oak"
                && o.gridPosition == new Vector2Int(12, 5)), "Continue restores the custom floor finish");
            Check(build.activeFurniture.Any(o => o.furnitureData != null && o.furnitureData.furnitureID == "wall_kitchen_partition"
                && o.gridPosition == new Vector2Int(8, 5)), "Continue restores the custom partition wall");
            Check(build.activeFurniture.All(o => o == null || o.SurfaceHost != null || !IsKitchenFunctional(o) || grid.IsInsideKitchen(o.gridPosition)),
                "Continue never teleports kitchen stations outside the restaurant");

            Capture("after_reload");
            KitchenStarterQA.WriteLayoutSnapshot("continue", savePath, build, grid);
        }

        private IEnumerator VerifyLegacy(SaveData save)
        {
            var active = ActiveFurniture();
            var custom = active.OfType<KitchenWorkSurface>().FirstOrDefault(w => w.gridPosition == new Vector2Int(23, 5));
            Check(custom != null, "Legacy save keeps its custom worktop at 23,5");
            Check(custom.rotationDegrees == 90, "Legacy save keeps the custom worktop rotation");
            Check(!active.OfType<KitchenWorkSurface>().Any(w => w.gridPosition == new Vector2Int(17, 1)),
                "Legacy load never re-runs the starter organizer");
            Check(SingleCooking(active, StationType.Horno).gridPosition == new Vector2Int(17, 1), "Legacy wood oven remains in place");
            Check(active.OfType<WashStation>().Count() == 1 && active.OfType<ColdStorageStation>().Count() == 2,
                "Legacy load keeps the functional wash and cold stations");
            Check(active.OfType<DeliveryCounter>().Count() == 1 && DeliveryCounter.Instance != null,
                "Legacy load keeps one functional delivery pass");
            Check(active.Any(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == "floor_wood_oak"
                && o.gridPosition == new Vector2Int(12, 5)), "Legacy load keeps the custom floor finish");
            Check(active.Any(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == "wall_kitchen_partition"
                && o.gridPosition == new Vector2Int(8, 5)), "Legacy load keeps the custom partition wall");
            Check(save.starterLayoutInitialized, "Legacy save is marked initialized without reorganizing");
            Check(save.saveVersion == SaveManager.CURRENT_SAVE_VERSION, "Legacy save migrated to current version");

            var persisted = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
            Check(persisted.starterLayoutInitialized && persisted.saveVersion == SaveManager.CURRENT_SAVE_VERSION,
                "Migrated legacy JSON persists the adoption flag");
            Check(persisted.placedFurniture.Any(e => e.furnitureID == "kitchen_worktop" && e.gridX == 23 && e.gridY == 5),
                "Migrated legacy JSON keeps the custom worktop position");

            string directory = Path.GetDirectoryName(savePath);
            string prefix = Path.GetFileName(savePath) + ".premigration-v14-";
            string[] preMigration = string.IsNullOrEmpty(directory)
                ? Array.Empty<string>()
                : Directory.GetFiles(directory, prefix + "*.bak");
            Check(preMigration.Length > 0, "Legacy migration creates a pre-migration backup");
            if (preMigration.Length > 0)
            {
                var original = JsonUtility.FromJson<SaveData>(File.ReadAllText(preMigration[0]));
                Check(original != null && original.saveVersion == 14 && !original.starterLayoutInitialized,
                    "Pre-migration backup preserves the original legacy version and adoption state");
                Check(original != null && original.placedFurniture.Any(e =>
                        e.furnitureID == "kitchen_worktop" && e.gridX == 23 && e.gridY == 5 && e.rotationDegrees == 90),
                    "Pre-migration backup preserves the custom worktop layout");
            }

            Capture("after_legacy");
            KitchenStarterQA.WriteLayoutSnapshot("legacy", savePath, build, grid);
            yield return null;
        }

        private List<GridObject> ActiveFurniture()
        {
            return build.activeFurniture
                .Where(o => o != null && !o.IsBeingDestroyed && o.gameObject.activeInHierarchy)
                .ToList();
        }

        private static bool IsStarterTopLevel(GridObject obj)
        {
            if (obj == null || obj.SurfaceHost != null || obj.furnitureData == null) return false;
            string id = obj.furnitureData.furnitureID;
            return KitchenLayoutPlan.Slots.Any(slot => slot.id == id);
        }

        // Standalone kitchen crafting stations (molino, procesador, amasado) are functional
        // kitchen modules inside the restaurant. Mounted CraftingStations (batidora/juguera)
        // are validated separately through their worktop host.
        private static bool IsKitchenFunctional(GridObject obj)
        {
            if (obj == null) return false;
            return obj is CookingStation || obj is WashStation || obj is ColdStorageStation
                || obj is KitchenWorkSurface || obj is DeliveryCounter || obj is CraftingStation;
        }

        private static string Id(GridObject obj)
        {
            return obj.furnitureData != null ? obj.furnitureData.furnitureID : obj.GetType().Name;
        }

        private static Vector2Int CellOf<T>(List<GridObject> items) where T : GridObject
        {
            return items.OfType<T>().Single().gridPosition;
        }

        private static CookingStation SingleCooking(List<GridObject> items, StationType type)
        {
            return items.OfType<CookingStation>().Single(s => s.stationType == type);
        }

        private void EnsureQaCamera()
        {
            var go = new GameObject("QA_KitchenStarterCamera");
            qaCamera = go.AddComponent<Camera>();
            qaCamera.orthographic = true;
            qaCamera.orthographicSize = 4.5f;
            qaCamera.clearFlags = CameraClearFlags.SolidColor;
            qaCamera.backgroundColor = new Color(0.11f, 0.13f, 0.15f);
            qaCamera.depth = 100;
            qaCamera.nearClipPlane = 0.1f;
            qaCamera.farClipPlane = 100f;
            Vector3 center = grid != null
                ? grid.GridToWorld(new Vector2Int(15, 4))
                : new Vector3(0f, -8f, 0f);
            qaCamera.transform.position = center + new Vector3(0f, 0.2f, -10f);
            qaCamera.aspect = 16f / 9f;

            foreach (var camera in FindObjectsByType<Camera>(FindObjectsInactive.Exclude))
            {
                if (camera != qaCamera) camera.enabled = false;
            }
        }

        private void Capture(string name)
        {
            if (!Application.isBatchMode && qaCamera == null) return;
            if (qaCamera == null) EnsureQaCamera();

            const int width = 1920;
            const int height = 1080;
            var target = new RenderTexture(width, height, 24);
            qaCamera.targetTexture = target;
            qaCamera.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            string folder = Path.GetFullPath(KitchenStarterQA.OutputFolder);
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "kitchen_" + name + ".png");
            File.WriteAllBytes(path, pixels.EncodeToPNG());
            RenderTexture.active = previous;
            qaCamera.targetTexture = null;
            Destroy(target);
            Destroy(pixels);

            Check(new FileInfo(path).Length > 10000, "Unity render captured: " + Path.GetFileName(path));
        }
    }
}
#endif
