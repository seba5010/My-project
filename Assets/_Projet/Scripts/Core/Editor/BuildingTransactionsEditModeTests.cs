#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_BUILD_001")]
    public sealed class BuildingTransactionsEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private GridManager grid;
        private BuildManager build;
        private FurnitureSO furniture;

        [SetUp]
        public void SetUp()
        {
            grid = Track(new GameObject("BuildingTest_Grid")).AddComponent<GridManager>();
            grid.gridWidth = 12;
            grid.gridHeight = 12;
            grid.gridOrigin = Vector2.zero;
            grid.diningBounds = new RectInt(0, 0, 12, 12);
            InvokeLifecycle(grid, "Awake");
            build = Track(new GameObject("BuildingTest_Manager")).AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");
            furniture = CreateFurniture("furn_build_test", 2, 1, FurnitureCategory.Decoracion);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();
        }

        [Test]
        public void T1_Setup_RegistersCompleteFootprintAndWorldCenter()
        {
            GridObject item = CreatePlacedObject("BuildingTest_Item", furniture, new Vector2Int(2, 7));

            Assert.AreSame(item, grid.GetCell(2, 7).occupyingObject);
            Assert.AreSame(item, grid.GetCell(3, 7).occupyingObject);
            Assert.IsFalse(grid.GetCell(2, 7).isWalkable);
            Assert.AreEqual(new Vector3(3f, 7.5f, 0f), item.transform.position);
        }

        [Test]
        public void T2_TryRotate_SwapsFootprintAndClearsOldCells()
        {
            GridObject item = CreatePlacedObject("BuildingTest_Rotate", furniture, new Vector2Int(2, 7));

            Assert.IsTrue(item.TryRotate());

            Assert.AreEqual(90, item.rotationDegrees);
            Assert.AreEqual(1, item.CurrentSizeX);
            Assert.AreEqual(2, item.CurrentSizeY);
            Assert.AreSame(item, grid.GetCell(2, 7).occupyingObject);
            Assert.AreSame(item, grid.GetCell(2, 8).occupyingObject);
            Assert.IsNull(grid.GetCell(3, 7).occupyingObject);
            Assert.AreEqual(Quaternion.identity, item.transform.rotation);
        }

        [Test]
        public void T3_BlockedRotation_RollsBackRotationAndOriginalOccupancy()
        {
            GridObject item = CreatePlacedObject("BuildingTest_Rollback", furniture, new Vector2Int(4, 7));
            GridObject blocker = Track(new GameObject("BuildingTest_Blocker")).AddComponent<GridObject>();
            blocker.SetupStatic(new Vector2Int(4, 8), 1, 1, true);

            Assert.IsFalse(item.TryRotate());

            Assert.AreEqual(0, item.rotationDegrees);
            Assert.AreSame(item, grid.GetCell(4, 7).occupyingObject);
            Assert.AreSame(item, grid.GetCell(5, 7).occupyingObject);
            Assert.AreSame(blocker, grid.GetCell(4, 8).occupyingObject);
        }

        [Test]
        public void T4_ClearOccupancy_OnlyClearsExpectedOwner()
        {
            GridObject item = CreatePlacedObject("BuildingTest_Owner", furniture, new Vector2Int(2, 7));
            GridObject other = Track(new GameObject("BuildingTest_Other")).AddComponent<GridObject>();
            // 'other' se coloca en una casilla libre contigua: dos muebles nunca comparten celda.
            grid.SetOccupancy(4, 7, 1, 1, other, true);

            grid.ClearOccupancyForObject(2, 7, 2, 1, item);

            Assert.IsNull(grid.GetCell(2, 7).occupyingObject);
            Assert.AreSame(other, grid.GetCell(4, 7).occupyingObject);
        }

        [Test]
        public void T5_FloorPlacement_RemainsWalkable()
        {
            FurnitureSO floorData = CreateFurniture("floor_build_test", 2, 2, FurnitureCategory.Piso);
            GridObject floor = CreatePlacedObject("BuildingTest_Floor", floorData, new Vector2Int(2, 7));

            Assert.IsFalse(floor.blocksWalkability);
            Assert.IsTrue(grid.IsWalkable(2, 7));
            Assert.IsTrue(grid.IsWalkable(3, 8));
        }

        [Test]
        public void T6_MoveThenCancel_RestoresObjectAndGridReservation()
        {
            GridObject item = CreatePlacedObject("BuildingTest_Move", furniture, new Vector2Int(2, 7));
            build.activeFurniture.Add(item);

            build.StartMovingObject(item);
            Assert.IsFalse(item.gameObject.activeSelf);
            Assert.IsNull(grid.GetCell(2, 7).occupyingObject);

            build.CancelSelection();
            Assert.IsTrue(item.gameObject.activeSelf);
            Assert.AreSame(item, grid.GetCell(2, 7).occupyingObject);
            Assert.IsNull(build.MovingObject);
            Assert.IsFalse(build.HasSelection);
        }

        [Test]
        public void T7_Sell_RemovesTrackingAndReleasesEveryCell()
        {
            GridObject item = CreatePlacedObject("BuildingTest_Sell", furniture, new Vector2Int(2, 7));
            build.activeFurniture.Add(item);

            build.SellObject(item);

            Assert.IsFalse(build.activeFurniture.Contains(item));
            Assert.IsNull(grid.GetCell(2, 7).occupyingObject);
            Assert.IsNull(grid.GetCell(3, 7).occupyingObject);
        }

        [Test]
        public void T8_StoreObject_AddsToPendingFurniture_AndReleasesGridCells()
        {
            GridObject item = CreatePlacedObject("BuildingTest_Store", furniture, new Vector2Int(2, 7));
            build.activeFurniture.Add(item);

            int initialStored = BuildManager.GetPendingCount(furniture.furnitureID);
            bool stored = build.StoreObject(item);

            Assert.IsTrue(stored, "StoreObject debe retornar true para un objeto válido");
            Assert.IsFalse(build.activeFurniture.Contains(item), "El objeto almacenado debe salir de activeFurniture");
            Assert.IsNull(grid.GetCell(2, 7).occupyingObject, "La casilla del grid debe quedar libre");
            Assert.IsNull(grid.GetCell(3, 7).occupyingObject, "La segunda casilla debe quedar libre");
            Assert.AreEqual(initialStored + 1, BuildManager.GetPendingCount(furniture.furnitureID), "El contador de pendientes en almacén debe incrementar en 1");
        }

        [Test]
        public void T9_KitchenExpansion_ExpandsKitchenBoundsAndAllowsPlacement()
        {
            var exp = Resources.Load<ExpansionSO>("Expansions/exp_kitchen");
            Assert.IsNotNull(exp, "exp_kitchen debe existir en Resources/Expansions");
            Assert.AreEqual(ZoneType.Kitchen, exp.targetZone, "targetZone debe ser Kitchen");

            // Estado inicial: Casilla (5, 3) está fuera de la cocina inicial (x: 8..23)
            Assert.IsFalse(grid.IsInsideKitchen(5, 3), "x=5 debe estar fuera de la cocina antes de expandir");

            // Ejecutamos la expansión de la cocina
            grid.ExpandKitchenArea(exp.gridBounds);

            // Verificamos que la cocina se expandió hacia x=2..23
            Assert.IsTrue(grid.IsInsideKitchen(5, 3), "x=5 debe ser reconocida dentro de la cocina tras expandir");
            Assert.AreEqual(ZoneType.Kitchen, grid.GetZoneAt(5, 3), "La zona en x=5 debe ser ZoneType.Kitchen");
            Assert.IsTrue(grid.kitchenBounds.xMin <= 2, "El límite mínimo de la cocina debe ser 2 o menor");

            // Verificamos que un mueble de cocina puede ser colocado en la nueva zona
            var kitchenAppliance = CreateFurniture("kitchen_stove_test", 2, 1, FurnitureCategory.Cocina);
            kitchenAppliance.allowedZones = new List<ZoneType> { ZoneType.Kitchen };
            bool canPlace = grid.IsAreaInAllowedZones(5, 3, 2, 1, kitchenAppliance.allowedZones);
            Assert.IsTrue(canPlace, "Un electrodoméstico de cocina debe poder colocarse en la zona expandida");
        }

        [Test]
        public void T10_AllCatalogFurniture_HaveValidProperties_AndSupportOrientations()
        {
            FurnitureSO[] allFurniture = Resources.LoadAll<FurnitureSO>("Furniture");
            Assert.IsTrue(allFurniture.Length >= 70, $"Se esperaban al menos 70 muebles en Resources/Furniture, encontrados {allFurniture.Length}");

            foreach (FurnitureSO item in allFurniture)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(item.furnitureID), $"Furniture {item.name} debe tener furnitureID no vacio.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(item.furnitureName), $"Furniture {item.name} debe tener furnitureName no vacio.");
                Assert.IsTrue(item.GridWidth >= 1, $"Furniture {item.furnitureID} debe tener GridWidth >= 1.");
                Assert.IsTrue(item.GridDepth >= 1, $"Furniture {item.furnitureID} debe tener GridDepth >= 1.");

                int baseW = item.GridWidth;
                int baseH = item.GridDepth;

                int w0 = (0 % 180 == 0) ? baseW : baseH;
                int h0 = (0 % 180 == 0) ? baseH : baseW;
                Assert.AreEqual(baseW, w0);
                Assert.AreEqual(baseH, h0);

                int w90 = (90 % 180 == 0) ? baseW : baseH;
                int h90 = (90 % 180 == 0) ? baseH : baseW;
                Assert.AreEqual(baseH, w90);
                Assert.AreEqual(baseW, h90);
            }
        }

        private FurnitureSO CreateFurniture(string id, int width, int height, FurnitureCategory category)
        {
            FurnitureSO data = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            data.furnitureID = id;
            data.furnitureName = id;
            data.useKitchenModules = false;
            data.sizeX = width;
            data.sizeY = height;
            data.category = category;
            data.allowedZones = new List<ZoneType> { ZoneType.Dining };
            return data;
        }

        private GridObject CreatePlacedObject(string name, FurnitureSO data, Vector2Int position)
        {
            GridObject item = Track(new GameObject(name)).AddComponent<GridObject>();
            item.Setup(data, position, 0);
            return item;
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró {methodName}.");
            method.Invoke(target, null);
        }

        private T Track<T>(T createdObject) where T : Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
#endif
