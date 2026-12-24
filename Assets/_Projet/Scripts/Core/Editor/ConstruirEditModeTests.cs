#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("QA_CONSTRUIR")]
    public sealed class ConstruirEditModeTests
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

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private SaveManager previousSaveInstance;
        private GridManager previousGridInstance;
        private BuildManager previousBuildInstance;
        private EconomyManager previousEconomyInstance;
        private CustomerManager previousCustomerInstance;

        private GridManager grid;
        private BuildManager build;
        private EconomyManager economy;
        private MockSaveManager mockSaveManager;

        private FurnitureSO table2x2SO;
        private FurnitureSO chairSO;
        private FurnitureSO stove2x1SO;
        private FurnitureSO doorSO;
        private FurnitureSO freeZoneTableSO;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousGridInstance = GridManager.Instance;
            previousBuildInstance = BuildManager.Instance;
            previousEconomyInstance = EconomyManager.Instance;
            previousCustomerInstance = CustomerManager.Instance;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", null);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", null);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", null);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", null);
            KitchenRunContinuity.Clear();

            var saveGo = Track(new GameObject("QA_Construir_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var gridGo = Track(new GameObject("QA_Construir_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", grid);
            grid.InitializeGrid();

            // EconomyManager llama DontDestroyOnLoad en Awake: asignar singleton por reflexión e inicializar campos.
            var economyGo = Track(new GameObject("QA_Construir_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", economy);
            SetInstanceField(economy, "coins", 50000);

            var buildGo = Track(new GameObject("QA_Construir_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", build);

            table2x2SO = CreateTestFurnitureSO("table_qa_2x2", 2, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining }, 400, 200);
            table2x2SO.maxDinersCapacity = 4;

            chairSO = CreateTestFurnitureSO("chair_qa_1x1", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining }, 150, 75);

            stove2x1SO = CreateTestFurnitureSO("stove_qa_2x1", 2, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen }, 500, 250);

            doorSO = CreateTestFurnitureSO("door_kitchen_qa", 1, 1, FurnitureCategory.Decoracion, new List<ZoneType>(), 100, 50);

            freeZoneTableSO = CreateTestFurnitureSO("table_qa_free", 2, 2, FurnitureCategory.Mesa, new List<ZoneType>(), 200, 100);
            freeZoneTableSO.maxDinersCapacity = 4;
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (build != null)
                {
                    build.SetBuildMode(false);
                    var snapshot = new List<GridObject>(build.activeFurniture);
                    for (int i = 0; i < snapshot.Count; i++)
                    {
                        if (snapshot[i] != null) Track(snapshot[i].gameObject);
                    }
                }

                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();
            }
            finally
            {
                KitchenRunContinuity.Clear();
                SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
                SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGridInstance);
                SetStaticPropertyBacking(typeof(BuildManager), "Instance", previousBuildInstance);
                SetStaticPropertyBacking(typeof(EconomyManager), "Instance", previousEconomyInstance);
                SetStaticPropertyBacking(typeof(CustomerManager), "Instance", previousCustomerInstance);
            }
        }

        [Test]
        public void Placement_BlocksOutsideFootprint_Walls_AndMainDoorway_AndResetsStaleValidity()
        {
            // Exterior (x=2, y=10)
            build.SelectFurnitureToBuild(freeZoneTableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(2, 10)));
            Assert.IsFalse(build.IsCurrentPosValid, "No debe permitir colocar muebles en Exterior.");
            Assert.IsFalse(build.TryPlaceObject());

            // Market (x=15, y=20)
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(15, 20)));
            Assert.IsFalse(build.IsCurrentPosValid, "No debe permitir colocar muebles en Market.");
            Assert.IsFalse(build.TryPlaceObject());

            // Muro estático izquierdo (x=7, y=10)
            build.SelectFurnitureToBuild(chairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(7, 10)));
            Assert.IsFalse(build.IsCurrentPosValid, "No debe permitir colocar sobre muro estático.");
            Assert.IsFalse(build.TryPlaceObject());

            // Vano de puerta principal (x=15, y=16)
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(15, 16)));
            Assert.IsFalse(build.IsCurrentPosValid, "No debe permitir colocar muebles en el vano de la puerta principal.");
            Assert.IsFalse(build.TryPlaceObject());

            // Verificar que CancelSelection limpia isCurrentPosValid y TryPlaceObject no usa validez obsoleta
            build.SelectFurnitureToBuild(chairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.IsCurrentPosValid);
            Assert.IsTrue(build.TryPlaceObject());
            Assert.IsFalse(build.IsCurrentPosValid, "CancelSelection tras colocar debe resetear isCurrentPosValid.");

            build.SelectFurnitureToBuild(chairSO);
            Assert.IsFalse(build.TryPlaceObject(), "No debe colocar antes de actualizar hover tras nueva selección.");
        }

        [Test]
        public void Placement_BlocksKitchenCorridor_AndInteriorDoorway_AllowsDoorAt13_6()
        {
            // Corredor central de la cocina: filas y = 2, 3, 4
            for (int y = BuildManager.KitchenCorridorMinY; y <= BuildManager.KitchenCorridorMaxY; y++)
            {
                build.SelectFurnitureToBuild(stove2x1SO);
                build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, y)));
                Assert.IsFalse(build.IsCurrentPosValid, $"No debe permitir colocar en corredor central y={y}.");
                Assert.IsFalse(build.TryPlaceObject());
            }

            // Puerta interior (13,6) y pasillo de entrada (13,5) / (13,7)
            Vector2Int[] doorwayCells = { new Vector2Int(13, 5), new Vector2Int(13, 6), new Vector2Int(13, 7) };
            for (int i = 0; i < doorwayCells.Length; i++)
            {
                build.SelectFurnitureToBuild(chairSO);
                build.UpdateHoverPosition(grid.GridToWorld(doorwayCells[i]));
                Assert.IsFalse(build.IsCurrentPosValid, $"No debe permitir muebles bloqueando {doorwayCells[i]}.");
                Assert.IsFalse(build.TryPlaceObject());
            }

            // Una puerta sí puede colocarse en el vano (13,6)
            build.SelectFurnitureToBuild(doorSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(13, 6)));
            Assert.IsTrue(build.IsCurrentPosValid, "Debe permitir colocar una puerta en (13,6).");
            Assert.IsTrue(build.TryPlaceObject());
        }

        [Test]
        public void Rotation_UsesApplyRotationVisuals_NeverRotatesZ_AndSwaps2x1Footprint()
        {
            build.SelectFurnitureToBuild(chairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            GridObject chair = build.activeFurniture[0];

            chair.ApplyRotationVisuals(90);
            Assert.AreEqual(Quaternion.identity, chair.transform.rotation, "Nunca debe rotar el transform en Z (regla 4.7).");
            chair.ApplyRotationVisuals(270);
            Assert.AreEqual(Quaternion.identity, chair.transform.rotation, "Nunca debe rotar el transform en Z en 270°.");
            Assert.IsTrue(chair.GetComponentInChildren<SpriteRenderer>().flipX, "270° debe aplicar flipX cuando reutiliza sprite derecho.");

            // Mueble 2x1 en comedor para rotar 2x1 <-> 1x2
            FurnitureSO bench2x1SO = CreateTestFurnitureSO("bench_qa_2x1", 2, 1, FurnitureCategory.Decoracion, new List<ZoneType> { ZoneType.Dining }, 100, 50);
            build.SelectFurnitureToBuild(bench2x1SO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(14, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            GridObject bench = build.activeFurniture[1];

            Assert.AreEqual(2, bench.CurrentSizeX);
            Assert.AreEqual(1, bench.CurrentSizeY);
            Assert.AreEqual(bench, grid.GetCell(15, 10).occupyingObject);

            Assert.IsTrue(bench.TryRotate(), "Debe rotar 2x1 -> 1x2 en espacio libre.");
            Assert.AreEqual(90, bench.rotationDegrees);
            Assert.AreEqual(1, bench.CurrentSizeX);
            Assert.AreEqual(2, bench.CurrentSizeY);
            Assert.AreEqual(Quaternion.identity, bench.transform.rotation);
            Assert.IsNull(grid.GetCell(15, 10).occupyingObject, "Celda (15,10) debe liberarse al rotar a 1x2.");
            Assert.AreEqual(bench, grid.GetCell(14, 11).occupyingObject, "Celda (14,11) debe quedar ocupada tras rotar a 1x2.");
        }

        [Test]
        public void MoveAndCancel_RestoresOriginalCells_AndHandlesSwitchingMovingTarget()
        {
            build.SelectFurnitureToBuild(table2x2SO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            GridObject table = build.activeFurniture[0];

            build.StartMovingObject(table);
            Assert.IsFalse(table.gameObject.activeSelf);
            Assert.IsNull(grid.GetCell(10, 10).occupyingObject, "Al iniciar movimiento debe liberar celda original.");

            build.RotateSelection();
            build.CancelSelection();

            Assert.IsTrue(table.gameObject.activeSelf, "Al cancelar debe reactivar el mueble.");
            Assert.IsFalse(build.IsMovingExistingObject);
            Assert.AreEqual(table, grid.GetCell(10, 10).occupyingObject, "Al cancelar debe reocupar (10,10).");
            Assert.AreEqual(table, grid.GetCell(11, 11).occupyingObject, "Al cancelar debe reocupar (11,11).");
            Assert.IsFalse(grid.IsWalkable(10, 10));

            // Si se empieza a mover un segundo mueble sin cancelar el primero, el primero debe restaurarse
            build.SelectFurnitureToBuild(chairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(15, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            GridObject chair = build.activeFurniture[1];

            build.StartMovingObject(table);
            build.StartMovingObject(chair);
            Assert.IsTrue(table.gameObject.activeSelf, "El primer mueble debe reactivarse al cambiar de objetivo.");
            Assert.AreEqual(table, grid.GetCell(10, 10).occupyingObject);
            Assert.AreEqual(chair, build.MovingObject);
        }

        [Test]
        public void Sell_RefundsClampedAmount_AndFreesRotatedCells()
        {
            // sellPrice mayor que cost debe clamp-arse a cost
            FurnitureSO overRefundSO = CreateTestFurnitureSO("table_qa_over", 2, 1, FurnitureCategory.Decoracion, new List<ZoneType> { ZoneType.Dining }, 300, 999);
            build.SelectFurnitureToBuild(overRefundSO);
            build.RotateSelection(); // 90° -> 1x2
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(12, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            GridObject obj = build.activeFurniture[0];

            int coinsBeforeSell = economy.Coins;
            Assert.IsTrue(build.SellObject(obj));
            Assert.AreEqual(coinsBeforeSell + 300, economy.Coins, "La venta nunca debe reembolsar más que el costo.");
            Assert.IsNull(grid.GetCell(12, 10).occupyingObject, "Celda (12,10) debe quedar libre tras vender.");
            Assert.IsNull(grid.GetCell(12, 11).occupyingObject, "Celda (12,11) debe quedar libre tras vender.");
            Assert.IsTrue(grid.IsWalkable(12, 10));
            Assert.IsTrue(grid.IsWalkable(12, 11));
        }

        [Test]
        public void MoveTableAndChair_LinksAndUnlinksChairsCorrectly()
        {
            build.SelectFurnitureToBuild(table2x2SO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            Table table = build.activeFurniture[0] as Table;
            Assert.IsNotNull(table);

            build.SelectFurnitureToBuild(chairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(9, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            Chair chair = build.activeFurniture[1] as Chair;
            Assert.IsNotNull(chair);

            Assert.AreEqual(table, chair.attachedTable);
            Assert.Contains(chair, table.chairs);

            // Mover mesa lejos: la silla que queda atrás debe desvincularse
            build.StartMovingObject(table);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(16, 10)));
            Assert.IsTrue(build.TryPlaceObject());

            Assert.IsNull(chair.attachedTable, "La silla que quedó atrás debe desvincularse.");
            Assert.IsFalse(table.chairs.Contains(chair));

            // Mover la silla junto a la nueva posición de la mesa: debe volver a vincularse
            build.StartMovingObject(chair);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(15, 10)));
            Assert.IsTrue(build.TryPlaceObject());

            Assert.AreEqual(table, chair.attachedTable, "La silla movida junto a la mesa debe vincularse.");
            Assert.Contains(chair, table.chairs);
        }

        [Test]
        public void BuildMode_BlockedOutsideRestaurantScene()
        {
            Assert.IsTrue(BuildManager.IsBuildModeAllowedInScene("02_Restaurant"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("05_Vicuna"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("04_ShopInterior"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("01_MainMenu"));
        }

        private FurnitureSO CreateTestFurnitureSO(string id, int sizeX, int sizeY, FurnitureCategory category, List<ZoneType> zones, int cost = 100, int sellPrice = 50)
        {
            FurnitureSO so = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = sizeX;
            so.sizeY = sizeY;
            so.category = category;
            so.allowedZones = zones ?? new List<ZoneType>();
            so.cost = cost;
            so.sellPrice = sellPrice;
            so.unlockLevel = 1;
            so.useKitchenModules = false;

            Texture2D tex = Track(new Texture2D(16, 16));
            Sprite sp = Track(Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f));
            so.shopIcon = sp;
            so.spriteFront = sp;
            so.spriteBack = sp;
            so.spriteSideRight = sp;
            return so;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            FieldInfo fi = FindFieldInHierarchy(type, fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return fi != null ? fi.GetValue(null) as T : null;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo fi = FindFieldInHierarchy(type, fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            fi?.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(Type type, string propName, object value)
        {
            PropertyInfo pi = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (pi != null && pi.SetMethod != null)
            {
                pi.SetValue(null, value);
                return;
            }
            SetStaticField(type, $"<{propName}>k__BackingField", value);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            if (target == null) return;
            FieldInfo fi = FindFieldInHierarchy(target.GetType(), fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            fi?.SetValue(target, value);
        }

        private static FieldInfo FindFieldInHierarchy(Type type, string fieldName, BindingFlags flags)
        {
            while (type != null)
            {
                FieldInfo fi = type.GetField(fieldName, flags);
                if (fi != null) return fi;
                type = type.BaseType;
            }
            return null;
        }
    }
}
#endif
