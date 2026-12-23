#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L4-10: Tests EditMode para la grilla visible en modo construcción y la validación
    /// del objeto fantasma sobre el corredor central de cocina (y=2..4, R15) y puertas del comedor.
    /// Usa mock polimórfico de <see cref="SaveManager"/> en memoria según regla R19.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_10_BUILD_GRID_VALIDATION")]
    public sealed class BuildGridAndPassageValidationEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<Object> createdObjects = new List<Object>();
        private SaveManager previousSaveInstance;
        private GridManager previousGridInstance;
        private BuildManager previousBuildInstance;
        private EconomyManager previousEconomyInstance;

        private GridManager grid;
        private BuildManager build;
        private EconomyManager economy;
        private MockSaveManager mockSaveManager;

        private FurnitureSO kitchenStationSO;
        private FurnitureSO diningChairSO;
        private FurnitureSO diningTableSO;
        private FurnitureSO floorTileSO;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousGridInstance = GridManager.Instance;
            previousBuildInstance = BuildManager.Instance;
            previousEconomyInstance = EconomyManager.Instance;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", null);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", null);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", null);

            var saveGo = Track(new GameObject("L410_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var gridGo = Track(new GameObject("L410_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            var economyGo = Track(new GameObject("L410_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, 50000);

            var buildGo = Track(new GameObject("L410_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");

            kitchenStationSO = CreateTestFurnitureSO("station_freidora", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            diningChairSO = CreateTestFurnitureSO("chair_wood", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining });
            diningTableSO = CreateTestFurnitureSO("table_wood", 2, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining });
            floorTileSO = CreateTestFurnitureSO("floor_checker_retro", 1, 1, FurnitureCategory.Piso, new List<ZoneType> { ZoneType.Kitchen, ZoneType.Dining });
        }

        [TearDown]
        public void TearDown()
        {
            if (build != null)
            {
                build.SetBuildMode(false);
                InvokeLifecycle(build, "OnDestroy");
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGridInstance);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", previousBuildInstance);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", previousEconomyInstance);
        }

        [TestCase(19, 12)]
        [TestCase(19, 9)]
        [TestCase(11, 12)]
        [TestCase(11, 9)]
        public void ServiceRoute_AfterFurnitureRestore_CrossesOnlyTheKitchenDoor(int x, int y)
        {
            void Partition(int startX, int width, bool trigger)
            {
                var wall = Track(new GameObject("Wall_Kitchen_Partition_Test" + startX));
                wall.transform.position = grid.GridToWorld(new Vector2Int(startX, 6), width, 1);
                var box = wall.AddComponent<BoxCollider2D>();
                box.size = new Vector2(width, 1);
                box.isTrigger = trigger;
            }
            Partition(8, 5, false);
            Partition(13, 1, true);
            Partition(14, 10, false);
            Physics2D.SyncTransforms();
            InvokeLifecycle(grid, "Start");
            // La restauración libera ocupaciones antiguas antes de registrar las nuevas.
            grid.ClearOccupancyForObject(8, 6, 16, 1, null);
            Assert.IsFalse(grid.IsWalkable(12, 6));
            Assert.IsFalse(grid.IsWalkable(23, 6));
            Assert.IsTrue(grid.IsWalkable(13, 6));
            grid.SetOccupancy(9, 5, 3, 1, null);
            grid.SetOccupancy(14, 5, 9, 1, null);
            foreach (var table in DiningLayoutPlan.Tables)
                grid.SetOccupancy(table.origin.x, table.origin.y, table.size.x, table.size.y, null);
            foreach (var chair in DiningLayoutPlan.Chairs)
                grid.SetOccupancy(chair.cell.x, chair.cell.y, 1, 1, null);
            var path = VillaDelChef.Utilities.GridPathfinding.FindPath(
                new Vector2Int(20, 2), new Vector2Int(x, y), 2, 2);
            Assert.IsNotNull(path);
            CollectionAssert.AreEqual(new[] { DiningLayoutPlan.KitchenDoorCell }, path.FindAll(p => p.y == 6));
        }

        [Test]
        public void BuildGrid_IsVisibleOnlyInBuildMode_WithSemiTransparentLinesAboveFloorAndBelowFurniture()
        {
            Assert.IsFalse(build.isBuildMode);
            Assert.IsFalse(build.IsBuildGridVisible, "La grilla no debe estar visible fuera del modo construcción.");

            build.SetBuildMode(true);

            Assert.IsTrue(build.IsBuildGridVisible, "La grilla debe hacerse visible al activar modo construcción.");
            Assert.IsNotNull(build.BuildGridOverlay, "Debe existir el contenedor BuildGridOverlay.");

            LineRenderer[] lines = build.BuildGridOverlay.GetComponentsInChildren<LineRenderer>(true);
            int expectedLineCount = (grid.gridWidth + 1) + (grid.gridHeight + 1);
            Assert.AreEqual(expectedLineCount, lines.Length, "Debe dibujar líneas verticales y horizontales completas para la grilla.");

            foreach (LineRenderer lr in lines)
            {
                Assert.Greater(lr.sortingOrder, -25, "La grilla debe quedar por encima de los pisos (-30 / -25).");
                Assert.Less(lr.sortingOrder, 0, "La grilla debe quedar por debajo del mobiliario (>= 0).");
                Assert.Greater(lr.startWidth, 0f, "Las líneas de grilla deben tener grosor positivo.");
                Assert.LessOrEqual(lr.startWidth, 0.1f, "Las líneas de grilla deben ser finas.");
                Assert.Greater(lr.startColor.a, 0f, "Las líneas deben ser visibles.");
                Assert.Less(lr.startColor.a, 1f, "Las líneas deben ser semitransparentes.");
            }

            build.SetBuildMode(false);

            Assert.IsFalse(build.IsBuildGridVisible, "La grilla debe ocultarse inmediatamente al salir del modo construcción.");
        }

        [Test]
        public void KitchenCentralCorridor_Y2ThroughY4_MarksGhostRedAndRejectsPlacement()
        {
            build.SelectFurnitureToBuild(kitchenStationSO);

            for (int y = BuildManager.KitchenCorridorMinY; y <= BuildManager.KitchenCorridorMaxY; y++)
            {
                build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(12, y)));

                Assert.IsFalse(build.IsCurrentPosValid, $"La celda de corredor ({12}, {y}) debe ser inválida según R15.");
                AssertGhostTint(BuildManager.InvalidGhostTint);
                Assert.IsFalse(build.TryPlaceObject(), $"No debe permitirse colocar mobiliario en el corredor ({12}, {y}).");
            }

            // Celda válida de cocina fuera del corredor (y=5, lejos de la puerta interior en x=13)
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(14, 5)));
            Assert.IsTrue(build.IsCurrentPosValid, "Una celda libre de cocina fuera del corredor y puertas debe ser válida.");
            AssertGhostTint(BuildManager.ValidGhostTint);
            Assert.IsTrue(build.TryPlaceObject(), "Debe permitirse colocar mobiliario en celda válida de cocina.");
        }

        [Test]
        public void DiningDoorways_InteriorAndMainEntrance_MarkGhostRedAndRejectPlacement()
        {
            // Puerta interior cocina <-> comedor (lado comedor: (13, 7)) y entrada principal comedor ((15, 15))
            build.SelectFurnitureToBuild(diningChairSO);

            Vector2Int[] diningDoorCells =
            {
                new Vector2Int(13, 7),
                new Vector2Int(14, 15),
                new Vector2Int(15, 15),
                new Vector2Int(16, 15),
                new Vector2Int(17, 15)
            };

            foreach (Vector2Int cell in diningDoorCells)
            {
                build.UpdateHoverPosition(grid.GridToWorld(cell));

                Assert.IsFalse(build.IsCurrentPosValid, $"La celda de puerta del comedor {cell} debe marcarse inválida.");
                AssertGhostTint(BuildManager.InvalidGhostTint);
                Assert.IsFalse(build.TryPlaceObject(), $"No debe permitirse bloquear la puerta del comedor en {cell}.");
            }

            // Puerta interior lado cocina ((13, 5) y (13, 6))
            build.SelectFurnitureToBuild(kitchenStationSO);
            foreach (Vector2Int cell in new[] { new Vector2Int(13, 5), new Vector2Int(13, 6) })
            {
                build.UpdateHoverPosition(grid.GridToWorld(cell));

                Assert.IsFalse(build.IsCurrentPosValid, $"La entrada interior de cocina en {cell} debe marcarse inválida.");
                AssertGhostTint(BuildManager.InvalidGhostTint);
                Assert.IsFalse(build.TryPlaceObject(), $"No debe permitirse bloquear la puerta interior en {cell}.");
            }
        }

        [Test]
        public void FloorTiles_AreAllowedOnKitchenCentralCorridor_WithoutBlockingWalkability()
        {
            build.SelectFurnitureToBuild(floorTileSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(12, 3)));

            Assert.IsTrue(build.IsCurrentPosValid, "Los pisos decorativos deben poder colocarse en el corredor central.");
            AssertGhostTint(BuildManager.ValidGhostTint);
            Assert.IsTrue(build.TryPlaceObject());
            Assert.IsTrue(grid.IsWalkable(12, 3), "El piso no debe bloquear la transitabilidad del corredor.");
        }

        [Test]
        public void ExistingOccupancy_MarksGhostRedAndRejectsPlacement()
        {
            build.SelectFurnitureToBuild(diningTableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.IsCurrentPosValid);
            AssertGhostTint(BuildManager.ValidGhostTint);
            Assert.IsTrue(build.TryPlaceObject());

            build.SelectFurnitureToBuild(diningTableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsFalse(build.IsCurrentPosValid, "Una celda ya ocupada debe marcarse inválida.");
            AssertGhostTint(BuildManager.InvalidGhostTint);
            Assert.IsFalse(build.TryPlaceObject());
        }

        private void AssertGhostTint(Color expected)
        {
            Assert.IsNotNull(build.ghostPreviewInstance, "Debe existir el objeto fantasma activo.");
            SpriteRenderer sr = build.ghostPreviewInstance.GetComponentInChildren<SpriteRenderer>();
            Assert.IsNotNull(sr, "El objeto fantasma debe tener SpriteRenderer.");
            Assert.AreEqual(expected.r, sr.color.r, 0.01f);
            Assert.AreEqual(expected.g, sr.color.g, 0.01f);
            Assert.AreEqual(expected.b, sr.color.b, 0.01f);
            Assert.AreEqual(expected.a, sr.color.a, 0.01f);
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private FurnitureSO CreateTestFurnitureSO(string id, int w, int h, FurnitureCategory category, List<ZoneType> zones)
        {
            var so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = w;
            so.sizeY = h;
            so.category = category;
            so.allowedZones = zones;
            so.cost = 100;
            so.sellPrice = 50;
            so.shopIcon = CreateTestSprite();
            so.spriteFront = so.shopIcon;
            so.spriteBack = so.shopIcon;
            so.spriteSideRight = so.shopIcon;
            return Track(so);
        }

        private Sprite CreateTestSprite()
        {
            var tex = new Texture2D(16, 16);
            tex.hideFlags = HideFlags.DontSave;
            Track(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            return Track(sprite);
        }

        private static void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            MethodInfo m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, $"{mb.GetType().Name}.{method} method not found");
            m.Invoke(mb, null);
        }

        private static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            return field.GetValue(null) as T;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            field.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(System.Type type, string propertyName, object value)
        {
            FieldInfo backing = type.GetField($"<{propertyName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null)
            {
                backing.SetValue(null, value);
                return;
            }
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(prop, $"{type.Name}.{propertyName} property not found");
            prop.SetValue(null, value);
        }
    }
}
#endif
