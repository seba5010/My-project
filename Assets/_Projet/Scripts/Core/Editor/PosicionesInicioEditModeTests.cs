#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_POSICIONES_INICIO: verificación EditMode de posiciones iniciales,
    /// reubicación segura ante muebles movidos, rutas de clientes (R37),
    /// transitabilidad del corredor y puerta de cocina (R15) y no-spawn de ayudante (4.5).
    /// </summary>
    [TestFixture]
    [Category("L4_12_QA_POSICIONES_INICIO")]
    public sealed class PosicionesInicioEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();

            public override SaveData CurrentSave
            {
                get => data;
                set => data = value;
            }

            public override SaveData SaveData => data;
            public override bool SaveGame() => true;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly Dictionary<FieldInfo, object> previousStatics = new Dictionary<FieldInfo, object>();

        private MockSaveManager mockSave;
        private GridManager gridManager;
        private BuildManager buildManager;
        private WorkerManager workerManager;
        private CustomerManager customerManager;
        private string tempSavePath;

        [SetUp]
        public void SetUp()
        {
            string tempDir = string.IsNullOrEmpty(Application.temporaryCachePath)
                ? Path.GetTempPath()
                : Application.temporaryCachePath;
            tempSavePath = Path.Combine(tempDir, "L4_12_qa_posiciones_inicio_test_save.json");
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".bak");
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            Capture(typeof(RuntimeLifecycle), "quitting");
            Capture(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles));
            Capture(typeof(SaveManager), "_instance");
            Capture(typeof(GridManager), "<Instance>k__BackingField");
            Capture(typeof(BuildManager), "<Instance>k__BackingField");
            Capture(typeof(WorkerManager), "<Instance>k__BackingField");
            Capture(typeof(CustomerManager), "<Instance>k__BackingField");
            Capture(typeof(PlayerController), "<Instance>k__BackingField");

            SetStatic(typeof(RuntimeLifecycle), "quitting", false);
            SetStatic(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles), false);

            mockSave = Track(new GameObject("QA_PosInicio_SaveManager")).AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "",
                selectedHelperCharacterID = "",
                hasSavedFurnitureLayout = false,
                starterLayoutInitialized = false
            };
            SetStatic(typeof(SaveManager), "_instance", mockSave);

            gridManager = Track(new GameObject("QA_PosInicio_GridManager")).AddComponent<GridManager>();
            gridManager.InitializeGrid();
            SetStatic(typeof(GridManager), "<Instance>k__BackingField", gridManager);

            buildManager = Track(new GameObject("QA_PosInicio_BuildManager")).AddComponent<BuildManager>();
            SetStatic(typeof(BuildManager), "<Instance>k__BackingField", buildManager);

            workerManager = Track(new GameObject("QA_PosInicio_WorkerManager")).AddComponent<WorkerManager>();
            SetStatic(typeof(WorkerManager), "<Instance>k__BackingField", workerManager);

            customerManager = Track(new GameObject("QA_PosInicio_CustomerManager")).AddComponent<CustomerManager>();
            SetStatic(typeof(CustomerManager), "<Instance>k__BackingField", customerManager);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (workerManager != null)
                {
                    for (int i = workerManager.activeWorkers.Count - 1; i >= 0; i--)
                    {
                        var worker = workerManager.activeWorkers[i];
                        if (worker != null) UnityEngine.Object.DestroyImmediate(worker.gameObject);
                    }
                    workerManager.activeWorkers.Clear();
                }

                if (buildManager != null && buildManager.activeFurniture != null)
                {
                    for (int i = buildManager.activeFurniture.Count - 1; i >= 0; i--)
                    {
                        var furn = buildManager.activeFurniture[i];
                        if (furn != null) UnityEngine.Object.DestroyImmediate(furn.gameObject);
                    }
                    buildManager.activeFurniture.Clear();
                }

                for (int i = created.Count - 1; i >= 0; i--)
                {
                    if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
                }
                created.Clear();
            }
            finally
            {
                foreach (var entry in previousStatics)
                {
                    entry.Key.SetValue(null, entry.Value);
                }
                previousStatics.Clear();

                TryDeleteFile(tempSavePath);
                TryDeleteFile(tempSavePath + ".bak");
            }
        }

        [Test]
        public void Player_BlockedInWallOrExterior_RelocatesToNearestFreeInteriorCell()
        {
            var playerGo = Track(new GameObject("PlayerAvatar_Chef"));
            var rb = playerGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            // Muro oeste en (7, 5)
            Vector3 wallWorld = gridManager.GridToWorld(new Vector2Int(7, 5));
            playerGo.transform.position = wallWorld;
            rb.position = wallWorld;

            bool movedFromWall = gridManager.EnsureActorOnFreeCell(playerGo.transform);
            Assert.IsTrue(movedFromWall);
            Vector2Int afterWallCell = gridManager.WorldToGrid(playerGo.transform.position);
            Assert.IsTrue(gridManager.IsCellFreeForCharacter(afterWallCell.x, afterWallCell.y, requireInterior: true));
            Assert.AreEqual(new Vector2Int(8, 5), afterWallCell);
            Assert.AreEqual((Vector2)playerGo.transform.position, rb.position);

            // Exterior negro en (2, 2)
            playerGo.transform.position = gridManager.GridToWorld(new Vector2Int(2, 2));
            bool movedFromExterior = gridManager.EnsureActorOnFreeCell(playerGo.transform);
            Assert.IsTrue(movedFromExterior);
            Vector2Int afterExtCell = gridManager.WorldToGrid(playerGo.transform.position);
            Assert.IsTrue(gridManager.IsCellFreeForCharacter(afterExtCell.x, afterExtCell.y, requireInterior: true));
        }

        [Test]
        public void Player_NewGameStarterLayout_NeverSpawnsInsideFurnitureOrWall()
        {
            var playerGo = Track(new GameObject("PlayerAvatar_Chef"));
            playerGo.transform.position = Vector3.zero; // (16, 12) en comedor

            buildManager.InitializeFurnitureLayout();

            Vector2Int cell = gridManager.WorldToGrid(playerGo.transform.position);
            Assert.IsTrue(gridManager.IsCellFreeForCharacter(cell.x, cell.y, requireInterior: true),
                $"Jugador en nueva partida quedó en celda bloqueada {cell}");
        }

        [Test]
        public void Player_LoadGameWithMovedFurnitureOnSavedSpot_RelocatesToNearestFreeCell()
        {
            var playerGo = Track(new GameObject("PlayerAvatar_Chef"));
            Vector2Int occupiedTarget = new Vector2Int(12, 10);
            playerGo.transform.position = gridManager.GridToWorld(occupiedTarget);

            var save = mockSave.CurrentSave;
            save.hasSavedFurnitureLayout = true;
            save.starterLayoutInitialized = true;
            save.placedFurniture = new List<PlacedFurnitureData>
            {
                new PlacedFurnitureData
                {
                    instanceID = "table_moved_qa",
                    furnitureID = "table_wood",
                    gridX = occupiedTarget.x,
                    gridY = occupiedTarget.y,
                    rotationDegrees = 0,
                    surfaceSlot = -1
                }
            };

            buildManager.RestoreFromSave(save);

            Vector2Int finalCell = gridManager.WorldToGrid(playerGo.transform.position);
            Assert.AreNotEqual(occupiedTarget, finalCell);
            Assert.IsTrue(gridManager.IsCellFreeForCharacter(finalCell.x, finalCell.y, requireInterior: true),
                $"Jugador tras cargar partida quedó en celda bloqueada {finalCell}");
        }

        [Test]
        public void Customers_EntranceAndExitAreDoubleDoorsThreshold_AndNarrowPassageIsNavigable()
        {
            Assert.AreEqual(new Vector2Int(16, 15), customerManager.entranceGridPos);
            Assert.AreEqual(new Vector2Int(16, 15), customerManager.exitGridPos);

            // Estrechar el paso dejando un corredor de 1 casilla en x = 16 hacia la mesa en (16, 10)
            var blockerSO = ScriptableObject.CreateInstance<FurnitureSO>();
            created.Add(blockerSO);
            blockerSO.furnitureID = "qa_blocker";
            blockerSO.category = FurnitureCategory.Decoracion;
            blockerSO.sizeX = 1;
            blockerSO.sizeY = 1;

            for (int x = 8; x <= 23; x++)
            {
                if (x == 16) continue; // pasillo de 1 casilla
                var go = Track(new GameObject($"Blocker_{x}_12"));
                var obj = go.AddComponent<GridObject>();
                obj.Setup(blockerSO, new Vector2Int(x, 12), 0);
            }

            var tableSO = ScriptableObject.CreateInstance<FurnitureSO>();
            created.Add(tableSO);
            tableSO.furnitureID = "qa_table";
            tableSO.category = FurnitureCategory.Mesa;
            tableSO.sizeX = 2;
            tableSO.sizeY = 2;

            var tableGo = Track(new GameObject("QA_Table"));
            var tableObj = tableGo.AddComponent<GridObject>();
            tableObj.Setup(tableSO, new Vector2Int(15, 9), 0);

            List<Vector2Int> path = GridPathfinding.FindPath(customerManager.entranceGridPos, tableObj);
            Assert.IsNotNull(path, "Debe existir ruta por el pasillo estrecho de 1 casilla.");
            Assert.Greater(path.Count, 0);

            // Si ahora bloqueamos la única casilla libre (16, 12), FindPath retorna null sin colgarse
            var plugGo = Track(new GameObject("Blocker_16_12"));
            var plugObj = plugGo.AddComponent<GridObject>();
            plugObj.Setup(blockerSO, new Vector2Int(16, 12), 0);

            List<Vector2Int> blockedPath = GridPathfinding.FindPath(customerManager.entranceGridPos, tableObj);
            Assert.IsNull(blockedPath, "Sin ruta disponible debe retornar null de forma limpia.");
        }

        [Test]
        public void Kitchen_CentralCorridorAndDoor_RemainWalkableForHelper_R15()
        {
            for (int x = 8; x <= 23; x++)
            {
                for (int y = 2; y <= 4; y++)
                {
                    Assert.IsTrue(gridManager.IsWalkable(x, y), $"Corredor ({x},{y}) debe ser transitable (R15).");
                    Assert.IsTrue(buildManager.BlocksRestrictedPassage(x, y, 1, 1),
                        $"No se debe permitir colocar muebles en corredor ({x},{y}) (R15).");
                }
            }

            Assert.IsTrue(gridManager.IsWalkable(13, 5), "Acceso puerta (13,5) debe ser transitable (R15).");
            Assert.IsTrue(gridManager.IsWalkable(13, 6), "Puerta (13,6) debe ser transitable (R15).");
            Assert.IsTrue(gridManager.IsWalkable(13, 7), "Lado comedor puerta (13,7) debe ser transitable (R15).");
            Assert.IsTrue(buildManager.BlocksRestrictedPassage(13, 5, 1, 1), "Puerta (13,5) protegida.");
            Assert.IsTrue(buildManager.BlocksRestrictedPassage(13, 6, 1, 1), "Puerta (13,6) protegida.");

            List<Vector2Int> pathToDoor = GridPathfinding.FindPath(workerManager.initialWorkerGrid, new Vector2Int(13, 7));
            Assert.IsNotNull(pathToDoor, "El ayudante debe poder cruzar por (13,5)->(13,6)->(13,7).");
        }

        [Test]
        public void Helper_DoesNotSpawn_WhenNotHired_Section45()
        {
            mockSave.CurrentSave.selectedHelperCharacterID = "";
            workerManager.ReconcileHelper(mockSave.CurrentSave);

            Assert.AreEqual(0, workerManager.activeWorkers.Count);
            Assert.IsNull(workerManager.GetActiveHelper(mockSave.CurrentSave));
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) created.Add(obj);
            return obj;
        }

        private void Capture(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, StaticFlags);
            Assert.IsNotNull(field, $"No se encontró campo estático {type.Name}.{fieldName}");
            if (!previousStatics.ContainsKey(field))
            {
                previousStatics[field] = field.GetValue(null);
            }
        }

        private static void SetStatic(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, StaticFlags);
            Assert.IsNotNull(field, $"No se encontró campo estático {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }

        private static void TryDeleteFile(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
#endif
